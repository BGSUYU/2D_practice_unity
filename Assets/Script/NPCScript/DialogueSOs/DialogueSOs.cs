using UnityEngine;

[CreateAssetMenu(fileName = "New Dialogue", menuName = "Dialogue/DialogueNode")]
public class DialogueSOs : ScriptableObject
{
    public DialogueLine[] lines;
    public DialogueOption[] options;

    [Header("触发条件（全部满足时才可选中此对话）")]
    [Tooltip("需要先与之对话过的角色（ActorSOs）列表")]
    public ActorSOs[] requiredNPCs;
    [Tooltip("需要先完成的对话节点（DialogueSOs）列表")]
    public DialogueSOs[] requiredDialogues;
    [Tooltip("不可已完成的对话节点（可选，用于仅播放一次的节点）")]
    public DialogueSOs[] forbiddenDialogues;
    [Tooltip("需要曾经到达过的位置区域（LocationSOs）列表")]
    public LocationSOs[] requiredLocations;
    [Tooltip("不可已到达过的位置区域（可选）")]
    public LocationSOs[] forbiddenLocations;
    [Tooltip("需要背包中持有的物品及最低数量（ItemSO + 数量）列表")]
    public DialogueItemRequirement[] requiredItems;
    [Tooltip("不可在背包中持有达到指定数量的物品列表（可选）")]
    public DialogueItemRequirement[] forbiddenItems;
    [Tooltip("需要已解锁的剧情标记（可选）")]
    public string[] requiredFlags;

    [Header("等级与任务条件（可选）")]
    [Tooltip("要求玩家等级 >= 此值（0 表示无限制）")]
    [Min(0)] public int requiredMinLevel = 0;
    [Tooltip("要求玩家等级 <= 此值（0 表示无限制）")]
    [Min(0)] public int requiredMaxLevel = 0;
    [Tooltip("要求该任务当前满足接取条件（未接取且满足等级与前置要求）")]
    public QuestSO requiredAcceptableQuest;
    [Tooltip("要求该任务处于未接取状态（不检查等级，可用于提示等级不足）")]
    public QuestSO requiredNotStartedQuest;
    [Tooltip("要求该任务处于进行中状态（尚未完成所有目标）")]
    public QuestSO requiredActiveQuest;
    [Tooltip("要求该任务已满足所有目标、可提交状态")]
    public QuestSO requiredReadyToTurnInQuest;
    [Tooltip("要求该任务已完成")]
    public QuestSO requiredCompletedQuest;

    [Header("完成后效果（可选）")]
    [Tooltip("对话节点完成后解锁的剧情标记")]
    public string[] grantFlagsOnComplete;
    [Tooltip("对话节点完成后从背包扣除的物品列表（可选）")]
    public DialogueItemRequirement[] consumeItemsOnComplete;
    [Tooltip("对话节点完成后自动接取的任务（可选）")]
    public QuestSO acceptQuestOnComplete;
    [Tooltip("对话节点完成后自动提交并结算奖励的任务（可选）")]
    public QuestSO completeQuestOnComplete;

    public bool IsConditionMet()
    {
        DialogueHistoryTracker tracker = GameManager.GetDialogueHistory();
        InventoryManager inventory = GameManager.GetInventory();
        QuestManager questManager = GameManager.GetQuestManager();
        ExpManager expManager = GameManager.GetExp();

        return AreAllNPCsSpoken(requiredNPCs, tracker)
            && AreAllDialoguesCompleted(requiredDialogues, tracker)
            && !HasAnyDialogueCompleted(forbiddenDialogues, tracker)
            && AreAllLocationsVisited(requiredLocations, tracker)
            && !HasAnyLocationVisited(forbiddenLocations, tracker)
            && AreAllItemsOwned(requiredItems, inventory)
            && !HasAnyItemOwned(forbiddenItems, inventory)
            && AreAllFlagsUnlocked(requiredFlags, tracker)
            && IsLevelConditionMet(requiredMinLevel, requiredMaxLevel, expManager)
            && IsQuestConditionMet(questManager);
    }

    private static bool AreAllNPCsSpoken(ActorSOs[] npcs, DialogueHistoryTracker tracker)
    {
        if (npcs == null || npcs.Length == 0)
        {
            return true;
        }

        for (int i = 0; i < npcs.Length; i++)
        {
            if (npcs[i] != null && (tracker == null || !tracker.HasSpokenWith(npcs[i])))
            {
                return false;
            }
        }

        return true;
    }

    private static bool AreAllDialoguesCompleted(DialogueSOs[] dialogues, DialogueHistoryTracker tracker)
    {
        if (dialogues == null || dialogues.Length == 0)
        {
            return true;
        }

        for (int i = 0; i < dialogues.Length; i++)
        {
            if (dialogues[i] != null && (tracker == null || !tracker.HasCompletedDialogue(dialogues[i])))
            {
                return false;
            }
        }

        return true;
    }

    private static bool HasAnyDialogueCompleted(DialogueSOs[] dialogues, DialogueHistoryTracker tracker)
    {
        if (dialogues == null || dialogues.Length == 0 || tracker == null)
        {
            return false;
        }

        for (int i = 0; i < dialogues.Length; i++)
        {
            if (dialogues[i] != null && tracker.HasCompletedDialogue(dialogues[i]))
            {
                return true;
            }
        }

        return false;
    }

    private static bool AreAllLocationsVisited(LocationSOs[] locations, DialogueHistoryTracker tracker)
    {
        if (locations == null || locations.Length == 0)
        {
            return true;
        }

        for (int i = 0; i < locations.Length; i++)
        {
            if (locations[i] != null && (tracker == null || !tracker.HasVisitedLocation(locations[i])))
            {
                return false;
            }
        }

        return true;
    }

    private static bool HasAnyLocationVisited(LocationSOs[] locations, DialogueHistoryTracker tracker)
    {
        if (locations == null || locations.Length == 0 || tracker == null)
        {
            return false;
        }

        for (int i = 0; i < locations.Length; i++)
        {
            if (locations[i] != null && tracker.HasVisitedLocation(locations[i]))
            {
                return true;
            }
        }

        return false;
    }

    private static bool AreAllItemsOwned(DialogueItemRequirement[] requirements, InventoryManager inventory)
    {
        if (requirements == null || requirements.Length == 0)
        {
            return true;
        }

        for (int i = 0; i < requirements.Length; i++)
        {
            DialogueItemRequirement req = requirements[i];
            if (req == null || req.item == null)
            {
                continue;
            }

            if (inventory == null || !inventory.HasItem(req.item, Mathf.Max(1, req.requiredQuantity)))
            {
                return false;
            }
        }

        return true;
    }

    private static bool HasAnyItemOwned(DialogueItemRequirement[] requirements, InventoryManager inventory)
    {
        if (requirements == null || requirements.Length == 0 || inventory == null)
        {
            return false;
        }

        for (int i = 0; i < requirements.Length; i++)
        {
            DialogueItemRequirement req = requirements[i];
            if (req != null && req.item != null && inventory.HasItem(req.item, Mathf.Max(1, req.requiredQuantity)))
            {
                return true;
            }
        }

        return false;
    }

    private static bool AreAllFlagsUnlocked(string[] flags, DialogueHistoryTracker tracker)
    {
        if (flags == null || flags.Length == 0)
        {
            return true;
        }

        for (int i = 0; i < flags.Length; i++)
        {
            if (!string.IsNullOrEmpty(flags[i]) && (tracker == null || !tracker.HasFlag(flags[i])))
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsLevelConditionMet(int minLevel, int maxLevel, ExpManager expManager)
    {
        if (minLevel <= 0 && maxLevel <= 0)
        {
            return true;
        }

        int currentLevel = expManager != null ? Mathf.Max(1, expManager.level) : 1;
        if (minLevel > 0 && currentLevel < minLevel)
        {
            return false;
        }

        if (maxLevel > 0 && currentLevel > maxLevel)
        {
            return false;
        }

        return true;
    }

    private bool IsQuestConditionMet(QuestManager questManager)
    {
        bool needsQuestManager = requiredAcceptableQuest != null ||
                                 requiredNotStartedQuest != null ||
                                 requiredActiveQuest != null ||
                                 requiredReadyToTurnInQuest != null ||
                                 requiredCompletedQuest != null;

        if (!needsQuestManager)
        {
            return true;
        }

        if (questManager == null)
        {
            return false;
        }

        if (requiredAcceptableQuest != null && !questManager.CanAcceptQuest(requiredAcceptableQuest))
        {
            return false;
        }

        if (requiredNotStartedQuest != null && !questManager.IsQuestNotStarted(requiredNotStartedQuest))
        {
            return false;
        }

        if (requiredActiveQuest != null && !questManager.IsQuestActive(requiredActiveQuest))
        {
            return false;
        }

        if (requiredReadyToTurnInQuest != null && !questManager.IsQuestReadyToTurnIn(requiredReadyToTurnInQuest))
        {
            return false;
        }

        if (requiredCompletedQuest != null && !questManager.IsQuestCompleted(requiredCompletedQuest))
        {
            return false;
        }

        return true;
    }
}

[System.Serializable]
public class DialogueItemRequirement
{
    public ItemSO item;
    [Min(1)] public int requiredQuantity = 1;
}

[System.Serializable]
public class DialogueLine
{
    public ActorSOs speaker;
    [TextArea(3, 5)] public string text;
}

[System.Serializable]
public class DialogueOption
{
    public string optionText;
    public DialogueSOs nextDialogue;
}
