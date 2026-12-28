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

    [Header("完成后效果（可选）")]
    [Tooltip("对话节点完成后解锁的剧情标记")]
    public string[] grantFlagsOnComplete;
    [Tooltip("对话节点完成后从背包扣除的物品列表（可选）")]
    public DialogueItemRequirement[] consumeItemsOnComplete;

    public bool IsConditionMet()
    {
        DialogueHistoryTracker tracker = GameManager.GetDialogueHistory();
        InventoryManager inventory = GameManager.GetInventory();

        return AreAllNPCsSpoken(requiredNPCs, tracker)
            && AreAllDialoguesCompleted(requiredDialogues, tracker)
            && !HasAnyDialogueCompleted(forbiddenDialogues, tracker)
            && AreAllLocationsVisited(requiredLocations, tracker)
            && !HasAnyLocationVisited(forbiddenLocations, tracker)
            && AreAllItemsOwned(requiredItems, inventory)
            && !HasAnyItemOwned(forbiddenItems, inventory)
            && AreAllFlagsUnlocked(requiredFlags, tracker);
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
