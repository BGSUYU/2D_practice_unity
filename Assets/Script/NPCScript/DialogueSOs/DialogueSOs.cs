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
    [Tooltip("需要已解锁的剧情标记（可选）")]
    public string[] requiredFlags;

    [Header("完成后解锁的标记（可选）")]
    public string[] grantFlagsOnComplete;

    public bool IsConditionMet()
    {
        DialogueHistoryTracker tracker = DialogueHistoryTracker.Instance;

        if (requiredNPCs != null && requiredNPCs.Length > 0)
        {
            if (tracker == null)
            {
                return false;
            }

            for (int i = 0; i < requiredNPCs.Length; i++)
            {
                if (requiredNPCs[i] != null && !tracker.HasSpokenWith(requiredNPCs[i]))
                {
                    return false;
                }
            }
        }

        if (requiredDialogues != null && requiredDialogues.Length > 0)
        {
            if (tracker == null)
            {
                return false;
            }

            for (int i = 0; i < requiredDialogues.Length; i++)
            {
                if (requiredDialogues[i] != null && !tracker.HasCompletedDialogue(requiredDialogues[i]))
                {
                    return false;
                }
            }
        }

        if (forbiddenDialogues != null && forbiddenDialogues.Length > 0 && tracker != null)
        {
            for (int i = 0; i < forbiddenDialogues.Length; i++)
            {
                if (forbiddenDialogues[i] != null && tracker.HasCompletedDialogue(forbiddenDialogues[i]))
                {
                    return false;
                }
            }
        }

        if (requiredFlags != null && requiredFlags.Length > 0)
        {
            if (tracker == null)
            {
                return false;
            }

            for (int i = 0; i < requiredFlags.Length; i++)
            {
                if (!string.IsNullOrEmpty(requiredFlags[i]) && !tracker.HasFlag(requiredFlags[i]))
                {
                    return false;
                }
            }
        }

        return true;
    }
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
