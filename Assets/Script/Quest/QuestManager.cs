using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 全局任务管理器（QuestManager）：
///   1. 管理任务全生命周期（NotStarted -> Active -> ReadyToTurnIn -> Completed）及接取等级限制判定
///   2. 监听击杀敌人、背包变更、NPC 对话/地点探索历史、玩家升级事件，实时同步任务进度
///   3. 完善多系统奖励发放逻辑（Gold + Item -> InventoryManager、EXP -> ExpManager、SkillPoints -> SkillTreeManager、Stats -> StatsManager）
///   4. 驱动 QuestUI 与 QuestTrackerHUD 显示并处理追踪、领奖与放弃操作
/// </summary>
public class QuestManager : MonoBehaviour
{
    public static QuestManager Instance { get; private set; }

    [Header("UI Reference")]
    public QuestUI questUI;

    [Header("Reward Display Icons")]
    public Sprite goldRewardIcon;
    public Sprite expRewardIcon;
    public Sprite skillPointRewardIcon;
    public Sprite statDamageIcon;
    public Sprite statHealthIcon;
    public Sprite statSpeedIcon;

    [Header("Runtime Debug View (Read Only)")]
    [SerializeField] private List<string> activeQuestIdsDebug = new List<string>();
    [SerializeField] private List<string> completedQuestIdsDebug = new List<string>();
    [SerializeField] private string trackedQuestId;

    public event Action<QuestSO> OnQuestAccepted;
    public event Action<QuestSO> OnQuestUpdated;
    public event Action<QuestSO> OnQuestCompleted;
    public event Action<QuestSO> OnQuestAbandoned;
    public event Action<QuestSO> OnQuestRewardsGranted;

    private class QuestRuntimeState
    {
        public QuestSO quest;
        public QuestState state;
        public int[] progress;
    }

    private readonly Dictionary<string, QuestRuntimeState> runtimeStates = new Dictionary<string, QuestRuntimeState>(StringComparer.Ordinal);
    private readonly List<QuestRuntimeState> orderedQuests = new List<QuestRuntimeState>();

    private InventoryManager subscribedInventory;
    private DialogueHistoryTracker subscribedHistory;
    private string selectedQuestId;

    public string TrackedQuestId => trackedQuestId;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            return;
        }

        Instance = this;
        if (questUI == null)
        {
            questUI = GetComponent<QuestUI>();
        }
    }

    private void OnEnable()
    {
        EnemyHealth.EnemyDefeated += HandleEnemyDefeated;
        ExpManager.LevelUpCompleted += HandleLevelUp;
        GameManager.OnSceneLoaded += HandleSceneLoaded;
        BindQuestUIEvents();
    }

    private void Start()
    {
        BindExternalSystemEvents();
        RefreshUI();
    }

    private void OnDisable()
    {
        EnemyHealth.EnemyDefeated -= HandleEnemyDefeated;
        ExpManager.LevelUpCompleted -= HandleLevelUp;
        GameManager.OnSceneLoaded -= HandleSceneLoaded;
        UnbindQuestUIEvents();
        UnbindExternalSystemEvents();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    #region Queries & Requirements

    public int GetPlayerLevel()
    {
        ExpManager exp = GameManager.GetExp();
        return exp != null ? Mathf.Max(1, exp.level) : 1;
    }

    public bool MeetsLevelRequirement(QuestSO quest)
    {
        if (quest == null)
        {
            return false;
        }

        return GetPlayerLevel() >= Mathf.Max(1, quest.requiredLevel);
    }

    public QuestState GetQuestState(QuestSO quest)
    {
        if (quest == null)
        {
            return QuestState.NotStarted;
        }

        return runtimeStates.TryGetValue(quest.ResolvedId, out QuestRuntimeState state)
            ? state.state
            : QuestState.NotStarted;
    }

    public bool IsQuestNotStarted(QuestSO quest) => GetQuestState(quest) == QuestState.NotStarted;
    public bool IsQuestActive(QuestSO quest) => GetQuestState(quest) == QuestState.Active;
    public bool IsQuestReadyToTurnIn(QuestSO quest) => GetQuestState(quest) == QuestState.ReadyToTurnIn;
    public bool IsQuestCompleted(QuestSO quest) => GetQuestState(quest) == QuestState.Completed;

    public bool CanAcceptQuest(QuestSO quest)
    {
        if (quest == null)
        {
            return false;
        }

        if (GetQuestState(quest) != QuestState.NotStarted)
        {
            return false;
        }

        if (!MeetsLevelRequirement(quest))
        {
            return false;
        }

        if (quest.prerequisiteQuests != null)
        {
            for (int i = 0; i < quest.prerequisiteQuests.Length; i++)
            {
                QuestSO prereq = quest.prerequisiteQuests[i];
                if (prereq != null && !IsQuestCompleted(prereq))
                {
                    return false;
                }
            }
        }

        if (quest.requiredDialogues != null && quest.requiredDialogues.Length > 0)
        {
            DialogueHistoryTracker tracker = GameManager.GetDialogueHistory();
            for (int i = 0; i < quest.requiredDialogues.Length; i++)
            {
                DialogueSOs requiredDialogue = quest.requiredDialogues[i];
                if (requiredDialogue != null && (tracker == null || !tracker.HasCompletedDialogue(requiredDialogue)))
                {
                    return false;
                }
            }
        }

        return true;
    }

    #endregion

    #region Quest Lifecycle

    public bool AcceptQuest(QuestSO quest)
    {
        if (!CanAcceptQuest(quest))
        {
            if (quest != null && GetQuestState(quest) == QuestState.NotStarted && !MeetsLevelRequirement(quest))
            {
                Debug.Log($"[QuestManager] 玩家当前 Lv.{GetPlayerLevel()} 未达到任务 '{quest.questTitle}' 的接取等级要求 Lv.{quest.requiredLevel}。", this);
            }

            return false;
        }

        BindExternalSystemEvents();

        int objectiveCount = quest.objectives != null ? quest.objectives.Count : 0;
        QuestRuntimeState runtime = new QuestRuntimeState
        {
            quest = quest,
            state = QuestState.Active,
            progress = new int[objectiveCount]
        };

        string id = quest.ResolvedId;
        runtimeStates[id] = runtime;
        orderedQuests.Add(runtime);

        EvaluateDynamicObjectives(runtime);
        UpdateReadyState(runtime);

        if (quest.autoTrackOnAccept || string.IsNullOrEmpty(trackedQuestId))
        {
            trackedQuestId = id;
        }

        selectedQuestId = id;
        SyncDebugLists();
        RefreshUI();

        Debug.Log($"[QuestManager] 已接取任务: {quest.questTitle} (Req Lv.{quest.requiredLevel})", this);
        OnQuestAccepted?.Invoke(quest);
        OnQuestUpdated?.Invoke(quest);
        return true;
    }

    public bool CompleteQuest(QuestSO quest)
    {
        if (quest == null)
        {
            return false;
        }

        return CompleteQuestById(quest.ResolvedId);
    }

    public bool CompleteQuestById(string questId)
    {
        if (string.IsNullOrEmpty(questId) || !runtimeStates.TryGetValue(questId, out QuestRuntimeState runtime))
        {
            return false;
        }

        if (runtime.state == QuestState.Completed || runtime.state == QuestState.NotStarted)
        {
            return false;
        }

        EvaluateDynamicObjectives(runtime);
        UpdateReadyState(runtime);

        if (runtime.state != QuestState.ReadyToTurnIn)
        {
            return false;
        }

        if (!TryConsumeRequiredItems(runtime.quest))
        {
            EvaluateDynamicObjectives(runtime);
            UpdateReadyState(runtime);
            RefreshUI();
            return false;
        }

        runtime.state = QuestState.Completed;
        GrantRewards(runtime.quest);

        if (string.Equals(trackedQuestId, questId, StringComparison.Ordinal))
        {
            trackedQuestId = FindNextTrackableQuestId();
        }

        SyncDebugLists();
        RefreshUI();

        Debug.Log($"[QuestManager] 已完成任务: {runtime.quest.questTitle}", this);
        OnQuestCompleted?.Invoke(runtime.quest);
        OnQuestUpdated?.Invoke(runtime.quest);
        return true;
    }

    public bool AbandonQuest(QuestSO quest)
    {
        if (quest == null)
        {
            return false;
        }

        return AbandonQuestById(quest.ResolvedId);
    }

    public bool AbandonQuestById(string questId)
    {
        if (string.IsNullOrEmpty(questId) || !runtimeStates.TryGetValue(questId, out QuestRuntimeState runtime))
        {
            return false;
        }

        if (runtime.state == QuestState.Completed || !runtime.quest.canAbandon)
        {
            return false;
        }

        QuestSO abandonedQuest = runtime.quest;
        runtimeStates.Remove(questId);
        orderedQuests.Remove(runtime);

        if (string.Equals(trackedQuestId, questId, StringComparison.Ordinal))
        {
            trackedQuestId = FindNextTrackableQuestId();
        }

        if (string.Equals(selectedQuestId, questId, StringComparison.Ordinal))
        {
            selectedQuestId = null;
        }

        SyncDebugLists();
        RefreshUI();

        Debug.Log($"[QuestManager] 已放弃任务: {abandonedQuest.questTitle}", this);
        OnQuestAbandoned?.Invoke(abandonedQuest);
        return true;
    }

    public void ResetAllQuests()
    {
        runtimeStates.Clear();
        orderedQuests.Clear();
        trackedQuestId = null;
        selectedQuestId = null;
        SyncDebugLists();
        RefreshUI();
    }

    #endregion

    #region Reward Execution

    private bool TryConsumeRequiredItems(QuestSO quest)
    {
        if (quest == null || quest.objectives == null)
        {
            return true;
        }

        // 先整体校验所有需提交的物品数量，防止部分扣除后失败。
        InventoryManager inventory = GameManager.GetInventory();
        Dictionary<ItemSO, int> totalToConsume = null;

        for (int i = 0; i < quest.objectives.Count; i++)
        {
            QuestObjectiveData obj = quest.objectives[i];
            if (obj == null ||
                obj.objectiveType != QuestObjectiveType.CollectItem ||
                !obj.consumeItemOnComplete ||
                obj.targetItem == null)
            {
                continue;
            }

            if (totalToConsume == null)
            {
                totalToConsume = new Dictionary<ItemSO, int>();
            }

            int amount = Mathf.Max(1, obj.requiredAmount);
            totalToConsume.TryGetValue(obj.targetItem, out int existing);
            totalToConsume[obj.targetItem] = existing + amount;
        }

        if (totalToConsume == null || totalToConsume.Count == 0)
        {
            return true;
        }

        if (inventory == null)
        {
            return false;
        }

        foreach (KeyValuePair<ItemSO, int> pair in totalToConsume)
        {
            if (!inventory.HasItem(pair.Key, pair.Value))
            {
                return false;
            }
        }

        foreach (KeyValuePair<ItemSO, int> pair in totalToConsume)
        {
            inventory.RemoveItem(pair.Key, pair.Value);
        }

        return true;
    }

    private void GrantRewards(QuestSO quest)
    {
        if (quest == null || quest.rewards == null)
        {
            return;
        }

        QuestRewardData rewards = quest.rewards;
        List<string> grantedSummary = new List<string>();

        InventoryManager inventory = GameManager.GetInventory();
        if (rewards.goldReward > 0 && inventory != null)
        {
            inventory.Gold += rewards.goldReward;
            inventory.UpdateGoldUI();
            inventory.NotifyInventoryChanged();
            grantedSummary.Add($"+{rewards.goldReward} Gold");
        }

        if (rewards.itemRewards != null && inventory != null)
        {
            for (int i = 0; i < rewards.itemRewards.Count; i++)
            {
                QuestItemReward itemReward = rewards.itemRewards[i];
                if (itemReward == null || itemReward.item == null || itemReward.quantity <= 0)
                {
                    continue;
                }

                inventory.AddItem(itemReward.item, itemReward.quantity);
                grantedSummary.Add($"{itemReward.item.itemName} x{itemReward.quantity}");
            }
        }

        if (rewards.expReward > 0)
        {
            ExpManager exp = GameManager.GetExp();
            if (exp != null)
            {
                exp.GainExperience(rewards.expReward);
                grantedSummary.Add($"+{rewards.expReward} EXP");
            }
        }

        if (rewards.skillPointReward > 0)
        {
            SkillTreeManager skillTree = GameManager.GetSkillTree();
            if (skillTree != null)
            {
                skillTree.AddSkillPoints(rewards.skillPointReward);
                grantedSummary.Add($"+{rewards.skillPointReward} Skill Point");
            }
        }

        if (rewards.statReward != null && rewards.statReward.HasAnyStatBonus)
        {
            StatsManager stats = GameManager.GetStats();
            if (stats != null)
            {
                if (rewards.statReward.bonusMaxHealth != 0)
                {
                    stats.AdjustMaxHealth(rewards.statReward.bonusMaxHealth);
                    grantedSummary.Add($"+{rewards.statReward.bonusMaxHealth} MaxHP");
                }

                if (rewards.statReward.healHealth != 0)
                {
                    stats.UpdateHealth(rewards.statReward.healHealth);
                    grantedSummary.Add($"+{rewards.statReward.healHealth} Heal");
                }

                if (rewards.statReward.bonusDamage != 0)
                {
                    stats.UpdateDamage(rewards.statReward.bonusDamage);
                    grantedSummary.Add($"+{rewards.statReward.bonusDamage} DMG");
                }

                if (!Mathf.Approximately(rewards.statReward.bonusMoveSpeed, 0f))
                {
                    stats.UpdateSpeed(rewards.statReward.bonusMoveSpeed);
                    grantedSummary.Add($"+{rewards.statReward.bonusMoveSpeed:0.##} SPD");
                }
            }
        }

        if (grantedSummary.Count > 0)
        {
            Debug.Log($"[QuestManager] 发放任务 '{quest.questTitle}' 奖励: {string.Join(", ", grantedSummary)}", this);
        }

        OnQuestRewardsGranted?.Invoke(quest);
    }

    #endregion

    #region Objective Tracking Events

    private void HandleEnemyDefeated(EnemyHealth enemy)
    {
        if (enemy == null)
        {
            return;
        }

        bool anyChanged = false;
        for (int i = 0; i < orderedQuests.Count; i++)
        {
            QuestRuntimeState runtime = orderedQuests[i];
            if (runtime.state != QuestState.Active && runtime.state != QuestState.ReadyToTurnIn)
            {
                continue;
            }

            List<QuestObjectiveData> objectives = runtime.quest.objectives;
            if (objectives == null)
            {
                continue;
            }

            bool questChanged = false;
            for (int j = 0; j < objectives.Count; j++)
            {
                QuestObjectiveData obj = objectives[j];
                if (obj == null || obj.objectiveType != QuestObjectiveType.KillEnemy)
                {
                    continue;
                }

                int required = Mathf.Max(1, obj.requiredAmount);
                if (runtime.progress[j] >= required)
                {
                    continue;
                }

                if (MatchesEnemy(enemy, obj.targetEnemyId))
                {
                    runtime.progress[j] = Mathf.Min(required, runtime.progress[j] + 1);
                    questChanged = true;
                }
            }

            if (questChanged)
            {
                UpdateReadyState(runtime);
                anyChanged = true;
                OnQuestUpdated?.Invoke(runtime.quest);
            }
        }

        if (anyChanged)
        {
            RefreshUI();
        }
    }

    private void HandleInventoryChanged()
    {
        ReevaluateAllActiveQuests();
    }

    private void HandleHistoryUpdated()
    {
        ReevaluateAllActiveQuests();
    }

    private void HandleLevelUp(int newLevel)
    {
        ReevaluateAllActiveQuests();
    }

    private void HandleSceneLoaded(Scene scene)
    {
        BindExternalSystemEvents();
        ReevaluateAllActiveQuests();
    }

    public void ReevaluateAllActiveQuests()
    {
        bool anyChanged = false;
        for (int i = 0; i < orderedQuests.Count; i++)
        {
            QuestRuntimeState runtime = orderedQuests[i];
            if (runtime.state != QuestState.Active && runtime.state != QuestState.ReadyToTurnIn)
            {
                continue;
            }

            QuestState previousState = runtime.state;
            bool progressChanged = EvaluateDynamicObjectives(runtime);
            UpdateReadyState(runtime);

            if (progressChanged || runtime.state != previousState)
            {
                anyChanged = true;
                OnQuestUpdated?.Invoke(runtime.quest);
            }
        }

        if (anyChanged)
        {
            RefreshUI();
        }
    }

    private bool EvaluateDynamicObjectives(QuestRuntimeState runtime)
    {
        List<QuestObjectiveData> objectives = runtime.quest.objectives;
        if (objectives == null || objectives.Count == 0)
        {
            return false;
        }

        InventoryManager inventory = GameManager.GetInventory();
        DialogueHistoryTracker tracker = GameManager.GetDialogueHistory();
        int playerLevel = GetPlayerLevel();

        bool changed = false;
        for (int i = 0; i < objectives.Count; i++)
        {
            QuestObjectiveData obj = objectives[i];
            if (obj == null)
            {
                continue;
            }

            int required = Mathf.Max(1, obj.requiredAmount);
            int newValue = runtime.progress[i];

            switch (obj.objectiveType)
            {
                case QuestObjectiveType.CollectItem:
                    int owned = inventory != null && obj.targetItem != null
                        ? inventory.GetItemCount(obj.targetItem)
                        : 0;
                    newValue = Mathf.Clamp(owned, 0, required);
                    break;

                case QuestObjectiveType.TalkToNPC:
                    bool spoken = tracker != null && obj.targetActor != null && tracker.HasSpokenWith(obj.targetActor);
                    newValue = spoken ? required : 0;
                    break;

                case QuestObjectiveType.VisitLocation:
                    bool visited = tracker != null && obj.targetLocation != null && tracker.HasVisitedLocation(obj.targetLocation);
                    newValue = visited ? required : 0;
                    break;

                case QuestObjectiveType.ReachLevel:
                    newValue = Mathf.Clamp(playerLevel, 0, required);
                    break;
            }

            if (newValue != runtime.progress[i])
            {
                runtime.progress[i] = newValue;
                changed = true;
            }
        }

        return changed;
    }

    private static void UpdateReadyState(QuestRuntimeState runtime)
    {
        if (runtime.state == QuestState.Completed || runtime.state == QuestState.NotStarted)
        {
            return;
        }

        bool allComplete = true;
        List<QuestObjectiveData> objectives = runtime.quest.objectives;
        if (objectives != null)
        {
            for (int i = 0; i < objectives.Count; i++)
            {
                QuestObjectiveData obj = objectives[i];
                if (obj == null)
                {
                    continue;
                }

                int required = Mathf.Max(1, obj.requiredAmount);
                if (runtime.progress[i] < required)
                {
                    allComplete = false;
                    break;
                }
            }
        }

        runtime.state = allComplete ? QuestState.ReadyToTurnIn : QuestState.Active;
    }

    private static bool MatchesEnemy(EnemyHealth enemy, string targetEnemyId)
    {
        if (string.IsNullOrWhiteSpace(targetEnemyId))
        {
            return true;
        }

        string needle = targetEnemyId.Trim();
        if (!string.IsNullOrEmpty(enemy.enemyId) &&
            enemy.enemyId.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0)
        {
            return true;
        }

        return enemy.gameObject.name.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    #endregion

    #region UI Presentation Bridge

    public void RefreshUI()
    {
        if (questUI == null)
        {
            questUI = GetComponent<QuestUI>() ?? GameManager.GetQuestUI();
        }

        if (questUI == null)
        {
            return;
        }

        QuestLogTab tab = questUI.CurrentTab;
        List<QuestListItemView> listViews = new List<QuestListItemView>();
        QuestRuntimeState selectedRuntime = null;

        for (int i = 0; i < orderedQuests.Count; i++)
        {
            QuestRuntimeState runtime = orderedQuests[i];
            bool belongsToTab = tab == QuestLogTab.Completed
                ? runtime.state == QuestState.Completed
                : runtime.state == QuestState.Active || runtime.state == QuestState.ReadyToTurnIn;

            if (!belongsToTab)
            {
                continue;
            }

            string id = runtime.quest.ResolvedId;
            listViews.Add(new QuestListItemView
            {
                questId = id,
                title = runtime.quest.questTitle,
                statusLabel = FormatShortStatus(runtime.state),
                isTracked = string.Equals(trackedQuestId, id, StringComparison.Ordinal),
                isReadyToTurnIn = runtime.state == QuestState.ReadyToTurnIn,
                isCompleted = runtime.state == QuestState.Completed
            });

            if (selectedRuntime == null && string.Equals(selectedQuestId, id, StringComparison.Ordinal))
            {
                selectedRuntime = runtime;
            }
        }

        if (selectedRuntime == null && listViews.Count > 0)
        {
            selectedQuestId = listViews[0].questId;
            runtimeStates.TryGetValue(selectedQuestId, out selectedRuntime);
        }

        questUI.SetQuestEntries(listViews, selectedRuntime != null ? selectedRuntime.quest.ResolvedId : null);

        if (selectedRuntime != null)
        {
            questUI.ShowQuestDetails(BuildDetailView(selectedRuntime));
        }
        else
        {
            questUI.ClearDetails();
        }

        UpdateTrackerHUD();
    }

    private void UpdateTrackerHUD()
    {
        if (questUI == null)
        {
            return;
        }

        if (string.IsNullOrEmpty(trackedQuestId) ||
            !runtimeStates.TryGetValue(trackedQuestId, out QuestRuntimeState tracked) ||
            tracked.state == QuestState.Completed)
        {
            questUI.ClearTrackerHUD();
            return;
        }

        StringBuilder sb = new StringBuilder();
        List<QuestObjectiveData> objectives = tracked.quest.objectives;
        if (objectives != null)
        {
            for (int i = 0; i < objectives.Count; i++)
            {
                QuestObjectiveData obj = objectives[i];
                if (obj == null)
                {
                    continue;
                }

                int required = Mathf.Max(1, obj.requiredAmount);
                int current = Mathf.Clamp(tracked.progress[i], 0, required);
                string prefix = current >= required ? "[V] " : "- ";
                if (sb.Length > 0) sb.Append('\n');
                sb.Append(prefix).Append(obj.description).Append(" (").Append(current).Append('/').Append(required).Append(')');
            }
        }

        if (tracked.state == QuestState.ReadyToTurnIn)
        {
            if (sb.Length > 0) sb.Append('\n');
            string giver = tracked.quest.questGiver != null ? tracked.quest.questGiver.actorName : "Quest Giver";
            sb.Append("Ready! Return to ").Append(giver).Append(" or Claim.");
        }

        questUI.UpdateTrackerHUD(tracked.quest.questTitle, sb.ToString());
    }

    private QuestDetailView BuildDetailView(QuestRuntimeState runtime)
    {
        QuestSO quest = runtime.quest;
        string id = quest.ResolvedId;
        string giverName = quest.questGiver != null ? quest.questGiver.actorName : "Unknown";
        string giverLine = $"{giverName}  |  Req. Lv.{Mathf.Max(1, quest.requiredLevel)}";

        List<QuestObjectiveView> objectiveViews = new List<QuestObjectiveView>();
        if (quest.objectives != null)
        {
            for (int i = 0; i < quest.objectives.Count; i++)
            {
                QuestObjectiveData obj = quest.objectives[i];
                if (obj == null)
                {
                    continue;
                }

                int required = Mathf.Max(1, obj.requiredAmount);
                int current = runtime.state == QuestState.Completed
                    ? required
                    : Mathf.Clamp(runtime.progress[i], 0, required);

                objectiveViews.Add(new QuestObjectiveView
                {
                    description = obj.description,
                    currentAmount = current,
                    requiredAmount = required,
                    isComplete = current >= required
                });
            }
        }

        List<QuestRewardView> rewardViews = BuildRewardViews(quest.rewards);

        return new QuestDetailView
        {
            questId = id,
            title = quest.questTitle,
            giverName = giverLine,
            stateLabel = FormatBadgeStatus(runtime.state),
            description = quest.description,
            isTracked = string.Equals(trackedQuestId, id, StringComparison.Ordinal),
            canTrack = runtime.state == QuestState.Active || runtime.state == QuestState.ReadyToTurnIn,
            canClaimReward = runtime.state == QuestState.ReadyToTurnIn && quest.allowDirectClaimInUI,
            canAbandon = (runtime.state == QuestState.Active || runtime.state == QuestState.ReadyToTurnIn) && quest.canAbandon,
            objectives = objectiveViews,
            rewards = rewardViews
        };
    }

    private List<QuestRewardView> BuildRewardViews(QuestRewardData rewards)
    {
        List<QuestRewardView> views = new List<QuestRewardView>();
        if (rewards == null)
        {
            return views;
        }

        if (rewards.goldReward > 0)
        {
            views.Add(new QuestRewardView
            {
                icon = goldRewardIcon,
                label = $"+{rewards.goldReward} Gold"
            });
        }

        if (rewards.expReward > 0)
        {
            views.Add(new QuestRewardView
            {
                icon = expRewardIcon,
                label = $"+{rewards.expReward} EXP"
            });
        }

        if (rewards.skillPointReward > 0)
        {
            views.Add(new QuestRewardView
            {
                icon = skillPointRewardIcon != null ? skillPointRewardIcon : expRewardIcon,
                label = $"+{rewards.skillPointReward} SP"
            });
        }

        if (rewards.itemRewards != null)
        {
            for (int i = 0; i < rewards.itemRewards.Count; i++)
            {
                QuestItemReward itemReward = rewards.itemRewards[i];
                if (itemReward == null || itemReward.item == null || itemReward.quantity <= 0)
                {
                    continue;
                }

                views.Add(new QuestRewardView
                {
                    icon = itemReward.item.Icon,
                    label = $"{itemReward.item.itemName} x{itemReward.quantity}"
                });
            }
        }

        if (rewards.statReward != null && rewards.statReward.HasAnyStatBonus)
        {
            if (rewards.statReward.bonusDamage != 0)
            {
                views.Add(new QuestRewardView
                {
                    icon = statDamageIcon,
                    label = $"+{rewards.statReward.bonusDamage} DMG"
                });
            }

            if (rewards.statReward.bonusMaxHealth != 0)
            {
                views.Add(new QuestRewardView
                {
                    icon = statHealthIcon,
                    label = $"+{rewards.statReward.bonusMaxHealth} MaxHP"
                });
            }

            if (!Mathf.Approximately(rewards.statReward.bonusMoveSpeed, 0f))
            {
                views.Add(new QuestRewardView
                {
                    icon = statSpeedIcon != null ? statSpeedIcon : statDamageIcon,
                    label = $"+{rewards.statReward.bonusMoveSpeed:0.##} SPD"
                });
            }
        }

        return views;
    }

    private static string FormatShortStatus(QuestState state)
    {
        switch (state)
        {
            case QuestState.ReadyToTurnIn: return "READY";
            case QuestState.Completed: return "DONE";
            default: return "ACTIVE";
        }
    }

    private static string FormatBadgeStatus(QuestState state)
    {
        switch (state)
        {
            case QuestState.ReadyToTurnIn: return "READY";
            case QuestState.Completed: return "COMPLETED";
            default: return "IN PROGRESS";
        }
    }

    private string FindNextTrackableQuestId()
    {
        for (int i = 0; i < orderedQuests.Count; i++)
        {
            QuestRuntimeState runtime = orderedQuests[i];
            if (runtime.state == QuestState.Active || runtime.state == QuestState.ReadyToTurnIn)
            {
                return runtime.quest.ResolvedId;
            }
        }

        return null;
    }

    private void SyncDebugLists()
    {
        activeQuestIdsDebug.Clear();
        completedQuestIdsDebug.Clear();

        for (int i = 0; i < orderedQuests.Count; i++)
        {
            QuestRuntimeState runtime = orderedQuests[i];
            if (runtime.state == QuestState.Completed)
            {
                completedQuestIdsDebug.Add(runtime.quest.ResolvedId);
            }
            else if (runtime.state == QuestState.Active || runtime.state == QuestState.ReadyToTurnIn)
            {
                activeQuestIdsDebug.Add(runtime.quest.ResolvedId);
            }
        }
    }

    #endregion

    #region Event Wiring

    private void BindQuestUIEvents()
    {
        if (questUI == null)
        {
            questUI = GetComponent<QuestUI>();
        }

        if (questUI == null)
        {
            return;
        }

        questUI.OnOpenStateChanged -= HandleQuestUIOpenChanged;
        questUI.OnTabChanged -= HandleQuestUITabChanged;
        questUI.OnQuestSelected -= HandleQuestUISelected;
        questUI.OnTrackButtonClicked -= HandleQuestUITrackClicked;
        questUI.OnClaimButtonClicked -= HandleQuestUIClaimClicked;
        questUI.OnAbandonButtonClicked -= HandleQuestUIAbandonClicked;

        questUI.OnOpenStateChanged += HandleQuestUIOpenChanged;
        questUI.OnTabChanged += HandleQuestUITabChanged;
        questUI.OnQuestSelected += HandleQuestUISelected;
        questUI.OnTrackButtonClicked += HandleQuestUITrackClicked;
        questUI.OnClaimButtonClicked += HandleQuestUIClaimClicked;
        questUI.OnAbandonButtonClicked += HandleQuestUIAbandonClicked;
    }

    private void UnbindQuestUIEvents()
    {
        if (questUI == null)
        {
            return;
        }

        questUI.OnOpenStateChanged -= HandleQuestUIOpenChanged;
        questUI.OnTabChanged -= HandleQuestUITabChanged;
        questUI.OnQuestSelected -= HandleQuestUISelected;
        questUI.OnTrackButtonClicked -= HandleQuestUITrackClicked;
        questUI.OnClaimButtonClicked -= HandleQuestUIClaimClicked;
        questUI.OnAbandonButtonClicked -= HandleQuestUIAbandonClicked;
    }

    private void BindExternalSystemEvents()
    {
        InventoryManager inventory = GameManager.GetInventory();
        if (subscribedInventory != inventory)
        {
            if (subscribedInventory != null)
            {
                subscribedInventory.OnInventoryChanged -= HandleInventoryChanged;
            }

            subscribedInventory = inventory;
            if (subscribedInventory != null)
            {
                subscribedInventory.OnInventoryChanged += HandleInventoryChanged;
            }
        }

        DialogueHistoryTracker history = GameManager.GetDialogueHistory();
        if (subscribedHistory != history)
        {
            if (subscribedHistory != null)
            {
                subscribedHistory.OnHistoryUpdated -= HandleHistoryUpdated;
            }

            subscribedHistory = history;
            if (subscribedHistory != null)
            {
                subscribedHistory.OnHistoryUpdated += HandleHistoryUpdated;
            }
        }
    }

    private void UnbindExternalSystemEvents()
    {
        if (subscribedInventory != null)
        {
            subscribedInventory.OnInventoryChanged -= HandleInventoryChanged;
            subscribedInventory = null;
        }

        if (subscribedHistory != null)
        {
            subscribedHistory.OnHistoryUpdated -= HandleHistoryUpdated;
            subscribedHistory = null;
        }
    }

    private void HandleQuestUIOpenChanged(bool open)
    {
        if (open)
        {
            ReevaluateAllActiveQuests();
            RefreshUI();
        }
    }

    private void HandleQuestUITabChanged(QuestLogTab tab)
    {
        selectedQuestId = null;
        RefreshUI();
    }

    private void HandleQuestUISelected(string questId)
    {
        selectedQuestId = questId;
        if (!string.IsNullOrEmpty(questId) && runtimeStates.TryGetValue(questId, out QuestRuntimeState runtime))
        {
            questUI.ShowQuestDetails(BuildDetailView(runtime));
        }
    }

    private void HandleQuestUITrackClicked(string questId)
    {
        if (string.IsNullOrEmpty(questId))
        {
            return;
        }

        trackedQuestId = string.Equals(trackedQuestId, questId, StringComparison.Ordinal)
            ? null
            : questId;

        RefreshUI();
    }

    private void HandleQuestUIClaimClicked(string questId)
    {
        CompleteQuestById(questId);
    }

    private void HandleQuestUIAbandonClicked(string questId)
    {
        AbandonQuestById(questId);
    }

    #endregion
}
