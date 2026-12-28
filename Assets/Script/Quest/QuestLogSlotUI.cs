using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 任务日志左侧列表中的单个任务条目 UI（QuestLogSlotUI）。
/// </summary>
public class QuestLogSlotUI : MonoBehaviour
{
    [Header("UI References")]
    public Button button;
    public Image backgroundImage;
    public Image trackIcon;
    public TMP_Text questNameText;
    public TMP_Text questStatusText;

    [Header("Visual Style")]
    public Sprite normalSprite;
    public Sprite selectedSprite;
    public Color activeStatusColor = new Color(0.12f, 0.31f, 0.47f, 1f);
    public Color readyStatusColor = new Color(0.13f, 0.47f, 0.22f, 1f);
    public Color completedStatusColor = new Color(0.38f, 0.32f, 0.26f, 1f);

    private string questId;
    private Action<string> onClickCallback;
    private bool isSelected;

    public string QuestId => questId;
    public bool IsSelected => isSelected;

    private void Awake()
    {
        AutoResolveReferences();
        if (button != null)
        {
            button.onClick.RemoveListener(HandleClicked);
            button.onClick.AddListener(HandleClicked);
        }
    }

    private void OnDestroy()
    {
        if (button != null)
        {
            button.onClick.RemoveListener(HandleClicked);
        }
    }

    private void AutoResolveReferences()
    {
        if (button == null)
        {
            button = GetComponent<Button>();
        }

        if (backgroundImage == null)
        {
            backgroundImage = GetComponent<Image>();
        }

        if (trackIcon == null)
        {
            Transform t = transform.Find("TrackIcon");
            if (t != null) trackIcon = t.GetComponent<Image>();
        }

        if (questNameText == null)
        {
            Transform t = transform.Find("QuestNameText");
            if (t != null) questNameText = t.GetComponent<TMP_Text>();
        }

        if (questStatusText == null)
        {
            Transform t = transform.Find("QuestStatusText");
            if (t != null) questStatusText = t.GetComponent<TMP_Text>();
        }
    }

    public void Setup(
        string id,
        string title,
        string statusLabel,
        bool selected,
        bool tracked,
        bool readyToTurnIn,
        bool completed,
        Action<string> onClicked)
    {
        AutoResolveReferences();

        questId = id;
        onClickCallback = onClicked;

        if (questNameText != null)
        {
            questNameText.text = string.IsNullOrEmpty(title) ? "Untitled Quest" : title;
        }

        if (questStatusText != null)
        {
            questStatusText.text = statusLabel ?? string.Empty;
            if (completed)
            {
                questStatusText.color = completedStatusColor;
            }
            else if (readyToTurnIn)
            {
                questStatusText.color = readyStatusColor;
            }
            else
            {
                questStatusText.color = activeStatusColor;
            }
        }

        if (trackIcon != null)
        {
            trackIcon.enabled = tracked;
        }

        SetSelected(selected);
    }

    public void SetSelected(bool selected)
    {
        isSelected = selected;

        if (backgroundImage == null)
        {
            return;
        }

        if (selected && selectedSprite != null)
        {
            backgroundImage.sprite = selectedSprite;
        }
        else if (!selected && normalSprite != null)
        {
            backgroundImage.sprite = normalSprite;
        }
    }

    private void HandleClicked()
    {
        onClickCallback?.Invoke(questId);
    }
}
