using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 对话历史记录器（DialogueHistoryTracker）：
///   挂载于跨场景持久化的 DialogueCanvas（或由 DialogueManager 自动挂载），
///   记录玩家已对话过的角色（ActorSOs）、已完成的对话节点（DialogueSOs）及已解锁的剧情标记，
///   供 DialogueSOs.IsConditionMet() 判定条件对话。
/// </summary>
public class DialogueHistoryTracker : MonoBehaviour
{
    public static DialogueHistoryTracker Instance { get; private set; }

    [Header("运行态记录（仅供 Inspector 调试查看）")]
    [SerializeField] private List<ActorSOs> spokenNPCList = new List<ActorSOs>();
    [SerializeField] private List<DialogueSOs> completedDialogueList = new List<DialogueSOs>();
    [SerializeField] private List<LocationSOs> visitedLocationList = new List<LocationSOs>();
    [SerializeField] private List<string> unlockedFlagList = new List<string>();

    private readonly HashSet<ActorSOs> spokenNPCs = new HashSet<ActorSOs>();
    private readonly HashSet<DialogueSOs> completedDialogues = new HashSet<DialogueSOs>();
    private readonly HashSet<LocationSOs> visitedLocations = new HashSet<LocationSOs>();
    private readonly HashSet<string> unlockedFlags = new HashSet<string>();

    public event Action OnHistoryUpdated;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            return;
        }

        Instance = this;
        RebuildSetsFromDebugLists();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void RebuildSetsFromDebugLists()
    {
        spokenNPCs.Clear();
        for (int i = 0; i < spokenNPCList.Count; i++)
        {
            if (spokenNPCList[i] != null) spokenNPCs.Add(spokenNPCList[i]);
        }

        completedDialogues.Clear();
        for (int i = 0; i < completedDialogueList.Count; i++)
        {
            if (completedDialogueList[i] != null) completedDialogues.Add(completedDialogueList[i]);
        }

        visitedLocations.Clear();
        for (int i = 0; i < visitedLocationList.Count; i++)
        {
            if (visitedLocationList[i] != null) visitedLocations.Add(visitedLocationList[i]);
        }

        unlockedFlags.Clear();
        for (int i = 0; i < unlockedFlagList.Count; i++)
        {
            if (!string.IsNullOrEmpty(unlockedFlagList[i])) unlockedFlags.Add(unlockedFlagList[i]);
        }
    }

    public void RecordNPC(ActorSOs actorSO)
    {
        if (actorSO == null || !spokenNPCs.Add(actorSO))
        {
            return;
        }

        spokenNPCList.Add(actorSO);
        OnHistoryUpdated?.Invoke();
    }

    public void RecordDialogue(DialogueSOs dialogueSO)
    {
        if (dialogueSO == null || !completedDialogues.Add(dialogueSO))
        {
            return;
        }

        completedDialogueList.Add(dialogueSO);
        OnHistoryUpdated?.Invoke();
    }

    public void RecordLocation(LocationSOs locationSO)
    {
        if (locationSO == null || !visitedLocations.Add(locationSO))
        {
            return;
        }

        visitedLocationList.Add(locationSO);
        OnHistoryUpdated?.Invoke();
    }

    public void SetFlag(string flag)
    {
        if (string.IsNullOrEmpty(flag) || !unlockedFlags.Add(flag))
        {
            return;
        }

        unlockedFlagList.Add(flag);
        OnHistoryUpdated?.Invoke();
    }

    public bool HasSpokenWith(ActorSOs actorSO)
    {
        return actorSO != null && spokenNPCs.Contains(actorSO);
    }

    public bool HasCompletedDialogue(DialogueSOs dialogueSO)
    {
        return dialogueSO != null && completedDialogues.Contains(dialogueSO);
    }

    public bool HasVisitedLocation(LocationSOs locationSO)
    {
        return locationSO != null && visitedLocations.Contains(locationSO);
    }

    public bool HasFlag(string flag)
    {
        return !string.IsNullOrEmpty(flag) && unlockedFlags.Contains(flag);
    }

    public void ResetHistory()
    {
        spokenNPCs.Clear();
        completedDialogues.Clear();
        visitedLocations.Clear();
        unlockedFlags.Clear();
        spokenNPCList.Clear();
        completedDialogueList.Clear();
        visitedLocationList.Clear();
        unlockedFlagList.Clear();
        OnHistoryUpdated?.Invoke();
    }
}
