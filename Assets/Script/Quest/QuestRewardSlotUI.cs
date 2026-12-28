using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 任务详情中的单个奖励槽位 UI（支持金币、经验、背包物品、属性加成等展示）。
/// </summary>
public class QuestRewardSlotUI : MonoBehaviour
{
    [Header("UI References")]
    public Image backgroundImage;
    public Image rewardIcon;
    public TMP_Text rewardText;

    [Header("Icon Normalization")]
    public Vector2 iconTargetVisualSize = new Vector2(40f, 40f);
    public Vector2 iconCenterOffset = new Vector2(30f, 0f);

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

        if (rewardIcon == null)
        {
            Transform t = transform.Find("RewardIcon");
            if (t != null) rewardIcon = t.GetComponent<Image>();
        }

        if (rewardText == null)
        {
            Transform t = transform.Find("RewardText");
            if (t != null) rewardText = t.GetComponent<TMP_Text>();
        }
    }

    public void Setup(Sprite icon, string label)
    {
        AutoResolveReferences();

        if (rewardIcon != null)
        {
            if (icon != null)
            {
                ItemIconUtility.ApplyFittedSprite(rewardIcon, icon, iconTargetVisualSize, iconCenterOffset);
            }
            else
            {
                rewardIcon.sprite = null;
                rewardIcon.enabled = false;
            }
        }

        if (rewardText != null)
        {
            rewardText.text = label ?? string.Empty;
        }
    }
}
