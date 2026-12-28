using System;
using System.Collections.Generic;
using UnityEngine;

public enum QuestObjectiveType
{
    KillEnemy = 0,
    CollectItem = 1,
    TalkToNPC = 2,
    VisitLocation = 3,
    ReachLevel = 4
}

public enum QuestState
{
    NotStarted = 0,
    Active = 1,
    ReadyToTurnIn = 2,
    Completed = 3
}

[Serializable]
public class QuestObjectiveData
{
    public QuestObjectiveType objectiveType = QuestObjectiveType.KillEnemy;
    public string description;
    [Min(1)] public int requiredAmount = 1;

    [Header("Target Settings")]
    [Tooltip("KillEnemy 目标敌人 ID 或名称关键字（留空表示任意敌人）")]
    public string targetEnemyId;

    [Tooltip("CollectItem 目标物品")]
    public ItemSO targetItem;

    [Tooltip("任务完成时是否从背包扣除该目标物品")]
    public bool consumeItemOnComplete;

    [Tooltip("TalkToNPC 目标角色")]
    public ActorSOs targetActor;

    [Tooltip("VisitLocation 目标地点")]
    public LocationSOs targetLocation;
}

[Serializable]
public class QuestItemReward
{
    public ItemSO item;
    [Min(1)] public int quantity = 1;
}

[Serializable]
public class QuestStatReward
{
    public int bonusMaxHealth;
    public int healHealth;
    public int bonusDamage;
    public float bonusMoveSpeed;

    public bool HasAnyStatBonus =>
        bonusMaxHealth != 0 ||
        healHealth != 0 ||
        bonusDamage != 0 ||
        !Mathf.Approximately(bonusMoveSpeed, 0f);
}

[Serializable]
public class QuestRewardData
{
    [Min(0)] public int goldReward;
    [Min(0)] public int expReward;
    [Min(0)] public int skillPointReward;
    public List<QuestItemReward> itemRewards = new List<QuestItemReward>();
    public QuestStatReward statReward = new QuestStatReward();
}

/// <summary>
/// 任务配置数据（ScriptableObject）：
///   支持等级限制、前置任务/对话要求、多类型任务目标（击杀/收集/对话/探索/等级）以及完整多系统奖励（金币/经验/技能点/背包物品/角色属性）。
/// </summary>
[CreateAssetMenu(fileName = "New Quest", menuName = "Quest/Quest Data")]
public class QuestSO : ScriptableObject
{
    [Header("Basic Info")]
    public string questId;
    public string questTitle;
    [TextArea(3, 5)] public string description;
    public ActorSOs questGiver;

    [Header("Requirements")]
    [Tooltip("接取任务所需的最低玩家等级（例如 1 表示 1Lv 及以上可接取）")]
    [Min(1)] public int requiredLevel = 1;
    public QuestSO[] prerequisiteQuests;
    public DialogueSOs[] requiredDialogues;

    [Header("Behavior")]
    public bool canAbandon = true;
    public bool autoTrackOnAccept = true;
    [Tooltip("允许在任务日志 UI 中直接点击 Claim Reward 领奖（同时仍支持回 NPC 对话提交）")]
    public bool allowDirectClaimInUI = true;

    [Header("Objectives")]
    public List<QuestObjectiveData> objectives = new List<QuestObjectiveData>();

    [Header("Rewards")]
    public QuestRewardData rewards = new QuestRewardData();

    public string ResolvedId => string.IsNullOrWhiteSpace(questId) ? name : questId.Trim();
}
