using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum QuestLogTab
{
    Active = 0,
    Completed = 1
}

[Serializable]
public struct QuestListItemView
{
    public string questId;
    public string title;
    public string statusLabel;
    public bool isTracked;
    public bool isReadyToTurnIn;
    public bool isCompleted;
}

[Serializable]
public struct QuestObjectiveView
{
    public string description;
    public int currentAmount;
    public int requiredAmount;
    public bool isComplete;
    public string customProgressText;
}

[Serializable]
public struct QuestRewardView
{
    public Sprite icon;
    public string label;
}

[Serializable]
public struct QuestDetailView
{
    public string questId;
    public string title;
    public string giverName;
    public string stateLabel;
    public string description;
    public bool isTracked;
    public bool canTrack;
    public bool canClaimReward;
    public bool canAbandon;
    public List<QuestObjectiveView> objectives;
    public List<QuestRewardView> rewards;
}

/// <summary>
/// 任务系统 UI 控制器（挂载于 QuestCanvas）：
///   1. 管理任务日志弹窗（QuestLogPanel）的开关、快捷键、模态互斥锁（GameManager.TryAcquireMenu）与标签切换
///   2. 渲染左侧任务列表、右侧任务详情（标题/发布者/描述/目标进度/奖励）与操作按钮（追踪/领取/放弃）
///   3. 管理右上角轻量化任务追踪 HUD（QuestTrackerHUD）
/// </summary>
public class QuestUI : MonoBehaviour
{
    public static QuestUI Instance { get; private set; }

    [Header("Controls")]
    public KeyCode toggleQuestKey = KeyCode.Tab;
    public bool closeOnEscape = true;
    public bool pauseGameWhenOpen = true;

    [Header("Quest Log Window")]
    public CanvasGroup questLogCanvasGroup;
    public Button closeButton;
    public Button activeTabButton;
    public Button completedTabButton;
    public Image activeTabImage;
    public Image completedTabImage;
    public Sprite tabNormalSprite;
    public Sprite tabSelectedSprite;

    [Header("Quest List")]
    public Transform questListContent;
    public QuestLogSlotUI questSlotPrefab;
    public TMP_Text emptyListText;

    [Header("Quest Details")]
    public GameObject detailContent;
    public GameObject noSelectionPanel;
    public TMP_Text questTitleText;
    public TMP_Text questGiverText;
    public Image questStateBadgeImage;
    public TMP_Text questStateText;
    public TMP_Text questDescriptionText;
    public Sprite activeStateBadgeSprite;
    public Sprite readyStateBadgeSprite;
    public Sprite completedStateBadgeSprite;

    [Header("Objectives & Rewards")]
    public Transform objectivesContainer;
    public QuestObjectiveRowUI objectiveRowPrefab;
    public Transform rewardsContainer;
    public QuestRewardSlotUI rewardSlotPrefab;

    [Header("Action Buttons")]
    public Button trackButton;
    public TMP_Text trackButtonText;
    public Button claimButton;
    public Button abandonButton;

    [Header("Quest Tracker HUD")]
    public CanvasGroup trackerCanvasGroup;
    public TMP_Text trackerTitleText;
    public TMP_Text trackerObjectivesText;

    public event Action<bool> OnOpenStateChanged;
    public event Action<QuestLogTab> OnTabChanged;
    public event Action<string> OnQuestSelected;
    public event Action<string> OnTrackButtonClicked;
    public event Action<string> OnClaimButtonClicked;
    public event Action<string> OnAbandonButtonClicked;

    private readonly List<QuestLogSlotUI> spawnedSlots = new List<QuestLogSlotUI>();
    private readonly List<QuestObjectiveRowUI> spawnedObjectives = new List<QuestObjectiveRowUI>();
    private readonly List<QuestRewardSlotUI> spawnedRewards = new List<QuestRewardSlotUI>();

    private GraphicRaycaster rootRaycaster;
    private bool isOpen;
    private bool hasTrackedQuest;
    private QuestLogTab currentTab = QuestLogTab.Active;
    private string selectedQuestId;

    public bool IsOpen => isOpen;
    public QuestLogTab CurrentTab => currentTab;
    public string SelectedQuestId => selectedQuestId;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            return;
        }

        Instance = this;
        rootRaycaster = GetComponent<GraphicRaycaster>();
        AutoResolveReferences();
        BindButtons();
    }

    private void Start()
    {
        // 编辑模式下保留界面与预览项方便调整，进入游戏时自动收起并清空预览占位。
        ClearEditorPreviewChildren();
        SetTabVisuals(currentTab);
        ClearDetails();
        UpdateEmptyListState(0);
        SetOpen(false);
        SetTrackerVisible(hasTrackedQuest);
    }

    private void Update()
    {
        if (isOpen && closeOnEscape && Input.GetKeyDown(KeyCode.Escape))
        {
            Close();
            return;
        }

        if (toggleQuestKey != KeyCode.None && Input.GetKeyDown(toggleQuestKey))
        {
            Toggle();
        }
    }

    private void OnDisable()
    {
        if (isOpen)
        {
            SetOpen(false);
        }
    }

    private void OnDestroy()
    {
        UnbindButtons();
        if (isOpen)
        {
            GameManager.ReleaseMenu(this);
            isOpen = false;
        }

        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void Toggle()
    {
        SetOpen(!isOpen);
    }

    public void Open()
    {
        SetOpen(true);
    }

    public void Close()
    {
        if (isOpen)
        {
            SetOpen(false);
        }
    }

    public void SetOpen(bool open)
    {
        if (open)
        {
            if (!isOpen && !GameManager.TryAcquireMenu(this, pauseGameWhenOpen))
            {
                return;
            }

            isOpen = true;
        }
        else
        {
            if (isOpen)
            {
                GameManager.ReleaseMenu(this);
            }

            isOpen = false;
        }

        if (questLogCanvasGroup != null)
        {
            questLogCanvasGroup.alpha = isOpen ? 1f : 0f;
            questLogCanvasGroup.interactable = isOpen;
            questLogCanvasGroup.blocksRaycasts = isOpen;
        }

        if (rootRaycaster != null)
        {
            rootRaycaster.enabled = isOpen;
        }

        SetTrackerVisible(hasTrackedQuest && !isOpen);
        OnOpenStateChanged?.Invoke(isOpen);
    }

    public void SelectTab(QuestLogTab tab)
    {
        if (currentTab == tab)
        {
            SetTabVisuals(tab);
            return;
        }

        currentTab = tab;
        SetTabVisuals(tab);
        OnTabChanged?.Invoke(currentTab);
    }

    public void SetQuestEntries(IReadOnlyList<QuestListItemView> entries, string activeSelectedQuestId = null)
    {
        ClearSpawnedSlots();
        selectedQuestId = activeSelectedQuestId;

        int count = entries != null ? entries.Count : 0;
        if (count > 0 && questListContent != null && questSlotPrefab != null)
        {
            for (int i = 0; i < count; i++)
            {
                QuestListItemView item = entries[i];
                QuestLogSlotUI slot = Instantiate(questSlotPrefab, questListContent);
                slot.name = $"QuestSlot_{i + 1}";
                slot.gameObject.SetActive(true);

                bool selected = !string.IsNullOrEmpty(selectedQuestId) &&
                                string.Equals(item.questId, selectedQuestId, StringComparison.Ordinal);

                slot.Setup(
                    item.questId,
                    item.title,
                    item.statusLabel,
                    selected,
                    item.isTracked,
                    item.isReadyToTurnIn,
                    item.isCompleted,
                    HandleSlotSelected);

                spawnedSlots.Add(slot);
            }
        }

        UpdateEmptyListState(spawnedSlots.Count);
    }

    public void ShowQuestDetails(QuestDetailView detail)
    {
        selectedQuestId = detail.questId;
        UpdateSlotSelectionVisuals(selectedQuestId);

        if (detailContent != null)
        {
            detailContent.SetActive(true);
        }

        if (noSelectionPanel != null)
        {
            noSelectionPanel.SetActive(false);
        }

        if (questTitleText != null)
        {
            questTitleText.text = string.IsNullOrEmpty(detail.title) ? "Untitled Quest" : detail.title;
        }

        if (questGiverText != null)
        {
            questGiverText.text = string.IsNullOrEmpty(detail.giverName)
                ? string.Empty
                : $"Giver: {detail.giverName}";
        }

        if (questStateText != null)
        {
            questStateText.text = detail.stateLabel ?? string.Empty;
        }

        if (questStateBadgeImage != null)
        {
            bool showBadge = !string.IsNullOrEmpty(detail.stateLabel);
            questStateBadgeImage.gameObject.SetActive(showBadge);
            if (showBadge)
            {
                if (detail.canClaimReward && readyStateBadgeSprite != null)
                {
                    questStateBadgeImage.sprite = readyStateBadgeSprite;
                }
                else if (!detail.canTrack && !detail.canAbandon && completedStateBadgeSprite != null)
                {
                    questStateBadgeImage.sprite = completedStateBadgeSprite;
                }
                else if (activeStateBadgeSprite != null)
                {
                    questStateBadgeImage.sprite = activeStateBadgeSprite;
                }
            }
        }

        if (questDescriptionText != null)
        {
            questDescriptionText.text = detail.description ?? string.Empty;
        }

        PopulateObjectives(detail.objectives);
        PopulateRewards(detail.rewards);

        if (trackButton != null)
        {
            trackButton.gameObject.SetActive(detail.canTrack);
            if (trackButtonText != null)
            {
                trackButtonText.text = detail.isTracked ? "UNTRACK" : "TRACK";
            }
        }

        if (claimButton != null)
        {
            claimButton.gameObject.SetActive(detail.canClaimReward);
        }

        if (abandonButton != null)
        {
            abandonButton.gameObject.SetActive(detail.canAbandon);
        }
    }

    public void ClearDetails()
    {
        selectedQuestId = null;
        UpdateSlotSelectionVisuals(null);
        ClearSpawnedObjectives();
        ClearSpawnedRewards();

        if (detailContent != null)
        {
            detailContent.SetActive(false);
        }

        if (noSelectionPanel != null)
        {
            noSelectionPanel.SetActive(true);
        }
    }

    public void UpdateTrackerHUD(string questTitle, string objectivesSummary)
    {
        hasTrackedQuest = !string.IsNullOrEmpty(questTitle);

        if (trackerTitleText != null)
        {
            trackerTitleText.text = questTitle ?? string.Empty;
        }

        if (trackerObjectivesText != null)
        {
            trackerObjectivesText.text = objectivesSummary ?? string.Empty;
        }

        SetTrackerVisible(hasTrackedQuest && !isOpen);
    }

    public void ClearTrackerHUD()
    {
        hasTrackedQuest = false;
        SetTrackerVisible(false);
    }

    private void SetTrackerVisible(bool visible)
    {
        if (trackerCanvasGroup == null)
        {
            return;
        }

        trackerCanvasGroup.alpha = visible ? 1f : 0f;
        trackerCanvasGroup.interactable = false;
        trackerCanvasGroup.blocksRaycasts = false;
    }

    private void PopulateObjectives(List<QuestObjectiveView> objectives)
    {
        ClearSpawnedObjectives();

        if (objectives == null || objectivesContainer == null || objectiveRowPrefab == null)
        {
            return;
        }

        for (int i = 0; i < objectives.Count; i++)
        {
            QuestObjectiveView obj = objectives[i];
            QuestObjectiveRowUI row = Instantiate(objectiveRowPrefab, objectivesContainer);
            row.name = $"Objective_{i + 1}";
            row.gameObject.SetActive(true);

            if (!string.IsNullOrEmpty(obj.customProgressText))
            {
                row.Setup(obj.description, obj.customProgressText, obj.isComplete);
            }
            else
            {
                row.Setup(obj.description, obj.currentAmount, obj.requiredAmount, obj.isComplete);
            }

            spawnedObjectives.Add(row);
        }

        ResetParentScrollToTop(objectivesContainer);
    }

    private void PopulateRewards(List<QuestRewardView> rewards)
    {
        ClearSpawnedRewards();

        if (rewards == null || rewardsContainer == null || rewardSlotPrefab == null)
        {
            return;
        }

        for (int i = 0; i < rewards.Count; i++)
        {
            QuestRewardView reward = rewards[i];
            QuestRewardSlotUI slot = Instantiate(rewardSlotPrefab, rewardsContainer);
            slot.name = $"Reward_{i + 1}";
            slot.gameObject.SetActive(true);
            slot.Setup(reward.icon, reward.label);
            spawnedRewards.Add(slot);
        }

        ResetParentScrollToTop(rewardsContainer);
    }

    private static void ResetParentScrollToTop(Transform contentTransform)
    {
        if (contentTransform == null)
        {
            return;
        }

        RectTransform contentRect = contentTransform as RectTransform;
        if (contentRect != null)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(contentRect);
        }

        ScrollRect scrollRect = contentTransform.GetComponentInParent<ScrollRect>();
        if (scrollRect != null)
        {
            scrollRect.verticalNormalizedPosition = 1f;
        }
    }

    private void UpdateEmptyListState(int count)
    {
        if (emptyListText == null)
        {
            return;
        }

        bool isEmpty = count <= 0;
        emptyListText.gameObject.SetActive(isEmpty);
        if (isEmpty)
        {
            emptyListText.text = currentTab == QuestLogTab.Active
                ? "No active quests."
                : "No completed quests.";
        }
    }

    private void SetTabVisuals(QuestLogTab tab)
    {
        if (activeTabImage != null)
        {
            Sprite target = tab == QuestLogTab.Active ? tabSelectedSprite : tabNormalSprite;
            if (target != null) activeTabImage.sprite = target;
        }

        if (completedTabImage != null)
        {
            Sprite target = tab == QuestLogTab.Completed ? tabSelectedSprite : tabNormalSprite;
            if (target != null) completedTabImage.sprite = target;
        }
    }

    private void UpdateSlotSelectionVisuals(string activeId)
    {
        for (int i = 0; i < spawnedSlots.Count; i++)
        {
            QuestLogSlotUI slot = spawnedSlots[i];
            if (slot != null)
            {
                bool match = !string.IsNullOrEmpty(activeId) &&
                             string.Equals(slot.QuestId, activeId, StringComparison.Ordinal);
                slot.SetSelected(match);
            }
        }
    }

    private void ClearEditorPreviewChildren()
    {
        ClearContainerPreviewChildren(questListContent, questSlotPrefab != null ? questSlotPrefab.transform : null);
        ClearContainerPreviewChildren(objectivesContainer, objectiveRowPrefab != null ? objectiveRowPrefab.transform : null);
        ClearContainerPreviewChildren(rewardsContainer, rewardSlotPrefab != null ? rewardSlotPrefab.transform : null);
    }

    private static void ClearContainerPreviewChildren(Transform container, Transform templateTransform)
    {
        if (container == null)
        {
            return;
        }

        for (int i = container.childCount - 1; i >= 0; i--)
        {
            Transform child = container.GetChild(i);
            if (child == null)
            {
                continue;
            }

            if (templateTransform != null && child == templateTransform)
            {
                child.gameObject.SetActive(false);
            }
            else
            {
                Destroy(child.gameObject);
            }
        }
    }

    private void ClearSpawnedSlots()
    {
        for (int i = 0; i < spawnedSlots.Count; i++)
        {
            if (spawnedSlots[i] != null)
            {
                Destroy(spawnedSlots[i].gameObject);
            }
        }

        spawnedSlots.Clear();
    }

    private void ClearSpawnedObjectives()
    {
        for (int i = 0; i < spawnedObjectives.Count; i++)
        {
            if (spawnedObjectives[i] != null)
            {
                Destroy(spawnedObjectives[i].gameObject);
            }
        }

        spawnedObjectives.Clear();
    }

    private void ClearSpawnedRewards()
    {
        for (int i = 0; i < spawnedRewards.Count; i++)
        {
            if (spawnedRewards[i] != null)
            {
                Destroy(spawnedRewards[i].gameObject);
            }
        }

        spawnedRewards.Clear();
    }

    private void HandleSlotSelected(string questId)
    {
        selectedQuestId = questId;
        UpdateSlotSelectionVisuals(questId);
        OnQuestSelected?.Invoke(questId);
    }

    private void HandleActiveTabClicked() => SelectTab(QuestLogTab.Active);
    private void HandleCompletedTabClicked() => SelectTab(QuestLogTab.Completed);
    private void HandleTrackClicked() => OnTrackButtonClicked?.Invoke(selectedQuestId);
    private void HandleClaimClicked() => OnClaimButtonClicked?.Invoke(selectedQuestId);
    private void HandleAbandonClicked() => OnAbandonButtonClicked?.Invoke(selectedQuestId);

    private void BindButtons()
    {
        if (closeButton != null)
        {
            closeButton.onClick.RemoveListener(Close);
            closeButton.onClick.AddListener(Close);
        }

        if (activeTabButton != null)
        {
            activeTabButton.onClick.RemoveListener(HandleActiveTabClicked);
            activeTabButton.onClick.AddListener(HandleActiveTabClicked);
        }

        if (completedTabButton != null)
        {
            completedTabButton.onClick.RemoveListener(HandleCompletedTabClicked);
            completedTabButton.onClick.AddListener(HandleCompletedTabClicked);
        }

        if (trackButton != null)
        {
            trackButton.onClick.RemoveListener(HandleTrackClicked);
            trackButton.onClick.AddListener(HandleTrackClicked);
        }

        if (claimButton != null)
        {
            claimButton.onClick.RemoveListener(HandleClaimClicked);
            claimButton.onClick.AddListener(HandleClaimClicked);
        }

        if (abandonButton != null)
        {
            abandonButton.onClick.RemoveListener(HandleAbandonClicked);
            abandonButton.onClick.AddListener(HandleAbandonClicked);
        }
    }

    private void UnbindButtons()
    {
        if (closeButton != null) closeButton.onClick.RemoveListener(Close);
        if (activeTabButton != null) activeTabButton.onClick.RemoveListener(HandleActiveTabClicked);
        if (completedTabButton != null) completedTabButton.onClick.RemoveListener(HandleCompletedTabClicked);
        if (trackButton != null) trackButton.onClick.RemoveListener(HandleTrackClicked);
        if (claimButton != null) claimButton.onClick.RemoveListener(HandleClaimClicked);
        if (abandonButton != null) abandonButton.onClick.RemoveListener(HandleAbandonClicked);
    }

    private void AutoResolveReferences()
    {
        if (questLogCanvasGroup == null)
        {
            Transform t = transform.Find("QuestLogPanel");
            if (t != null) questLogCanvasGroup = t.GetComponent<CanvasGroup>();
        }

        Transform frame = transform.Find("QuestLogPanel/WindowFrame");
        if (frame != null)
        {
            if (closeButton == null) closeButton = FindComponent<Button>(frame, "CloseButton");
            if (activeTabButton == null) activeTabButton = FindComponent<Button>(frame, "ContentArea/QuestListColumn/TabBar/ActiveTabButton");
            if (completedTabButton == null) completedTabButton = FindComponent<Button>(frame, "ContentArea/QuestListColumn/TabBar/CompletedTabButton");
            if (activeTabImage == null && activeTabButton != null) activeTabImage = activeTabButton.GetComponent<Image>();
            if (completedTabImage == null && completedTabButton != null) completedTabImage = completedTabButton.GetComponent<Image>();

            if (questListContent == null) questListContent = frame.Find("ContentArea/QuestListColumn/QuestListPanel/QuestListScrollView/Viewport/QuestListContent");
            if (emptyListText == null) emptyListText = FindComponent<TMP_Text>(frame, "ContentArea/QuestListColumn/QuestListPanel/EmptyListText");

            Transform detailCol = frame.Find("ContentArea/QuestDetailColumn");
            if (detailCol != null)
            {
                if (detailContent == null)
                {
                    Transform dc = detailCol.Find("DetailContent");
                    if (dc != null) detailContent = dc.gameObject;
                }

                if (noSelectionPanel == null)
                {
                    Transform ns = detailCol.Find("NoSelectionPanel");
                    if (ns != null) noSelectionPanel = ns.gameObject;
                }

                if (questTitleText == null) questTitleText = FindComponent<TMP_Text>(detailCol, "DetailContent/DetailHeader/QuestTitleText");
                if (questGiverText == null) questGiverText = FindComponent<TMP_Text>(detailCol, "DetailContent/DetailHeader/QuestGiverText");
                if (questStateBadgeImage == null) questStateBadgeImage = FindComponent<Image>(detailCol, "DetailContent/DetailHeader/QuestStateBadge");
                if (questStateText == null) questStateText = FindComponent<TMP_Text>(detailCol, "DetailContent/DetailHeader/QuestStateBadge/QuestStateText");
                if (questDescriptionText == null) questDescriptionText = FindComponent<TMP_Text>(detailCol, "DetailContent/DescriptionBox/QuestDescriptionText");
                if (objectivesContainer == null) objectivesContainer = detailCol.Find("DetailContent/ObjectivesSection/ObjectivesScrollView/Viewport/ObjectivesContainer");
                if (rewardsContainer == null)
                {
                    rewardsContainer = detailCol.Find("DetailContent/RewardsSection/RewardsScrollView/Viewport/RewardsContainer")
                        ?? detailCol.Find("DetailContent/RewardsSection/RewardsContainer");
                }
                if (trackButton == null) trackButton = FindComponent<Button>(detailCol, "DetailContent/ActionBar/TrackButton");
                if (trackButtonText == null && trackButton != null) trackButtonText = trackButton.GetComponentInChildren<TMP_Text>(true);
                if (claimButton == null) claimButton = FindComponent<Button>(detailCol, "DetailContent/ActionBar/ClaimButton");
                if (abandonButton == null) abandonButton = FindComponent<Button>(detailCol, "DetailContent/ActionBar/AbandonButton");
            }
        }

        Transform tracker = transform.Find("QuestTrackerHUD");
        if (tracker != null)
        {
            if (trackerCanvasGroup == null) trackerCanvasGroup = tracker.GetComponent<CanvasGroup>();
            if (trackerTitleText == null) trackerTitleText = FindComponent<TMP_Text>(tracker, "TrackerHeader/TrackerTitleText");
            if (trackerObjectivesText == null) trackerObjectivesText = FindComponent<TMP_Text>(tracker, "TrackerObjectivesText");
        }
    }

    private static T FindComponent<T>(Transform root, string relativePath) where T : Component
    {
        Transform t = root.Find(relativePath);
        return t != null ? t.GetComponent<T>() : null;
    }
}
