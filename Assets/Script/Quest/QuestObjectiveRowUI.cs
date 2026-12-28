using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 任务详情中的单条目标进度行 UI（QuestObjectiveRowUI）。
/// </summary>
public class QuestObjectiveRowUI : MonoBehaviour
{
    [Header("UI References")]
    public Image backgroundImage;
    public TMP_Text checkText;
    public TMP_Text descriptionText;
    public TMP_Text progressText;

    [Header("Colors")]
    public Color incompleteTextColor = new Color(0.125f, 0.125f, 0.125f, 1f);
    public Color completeTextColor = new Color(0.16f, 0.44f, 0.19f, 1f);
    public Color incompleteProgressColor = new Color(0.15f, 0.35f, 0.55f, 1f);
    public Color completeProgressColor = new Color(0.16f, 0.44f, 0.19f, 1f);

    private void Awake()
    {
        AutoResolveReferences();
    }

    private void AutoResolveReferences()
    {
        if (backgroundImage == null)
        {
            backgroundImage = GetComponent<Image>();
        }

        if (checkText == null)
        {
            Transform t = transform.Find("CheckText");
            if (t != null) checkText = t.GetComponent<TMP_Text>();
        }

        if (descriptionText == null)
        {
            Transform t = transform.Find("DescriptionText");
            if (t != null) descriptionText = t.GetComponent<TMP_Text>();
        }

        if (progressText == null)
        {
            Transform t = transform.Find("ProgressText");
            if (t != null) progressText = t.GetComponent<TMP_Text>();
        }
    }

    public void Setup(string description, int currentAmount, int requiredAmount, bool isComplete)
    {
        int clampedRequired = Mathf.Max(1, requiredAmount);
        int clampedCurrent = Mathf.Clamp(currentAmount, 0, clampedRequired);
        string formattedProgress = isComplete
            ? $"{clampedRequired} / {clampedRequired}"
            : $"{clampedCurrent} / {clampedRequired}";

        Setup(description, formattedProgress, isComplete);
    }

    public void Setup(string description, string progressLabel, bool isComplete)
    {
        AutoResolveReferences();

        if (checkText != null)
        {
            checkText.text = isComplete ? "[V]" : "[ ]";
            checkText.color = isComplete ? completeTextColor : incompleteTextColor;
        }

        if (descriptionText != null)
        {
            descriptionText.text = description ?? string.Empty;
            descriptionText.color = isComplete ? completeTextColor : incompleteTextColor;
        }

        if (progressText != null)
        {
            progressText.text = progressLabel ?? string.Empty;
            progressText.color = isComplete ? completeProgressColor : incompleteProgressColor;
        }
    }
}
