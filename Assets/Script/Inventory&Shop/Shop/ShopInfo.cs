using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class ShopInfo : MonoBehaviour
{
    public CanvasGroup infoPanel;
    public TMP_Text itemNameText;
    public TMP_Text itemDescriptionText;
    public TMP_Text itemStatsText;

    private RectTransform infoPanelRect;

    private void Awake()
    {
        infoPanelRect = GetComponent<RectTransform>();

        if (infoPanel == null)
        {
            infoPanel = GetComponent<CanvasGroup>();
        }

        if (itemNameText == null)
        {
            Transform nameTransform = transform.Find("Namebacking/NameText");
            if (nameTransform != null)
            {
                itemNameText = nameTransform.GetComponent<TMP_Text>();
            }
        }

        if (itemDescriptionText == null)
        {
            Transform descTransform = transform.Find("Description/DescriptionText");
            if (descTransform != null)
            {
                itemDescriptionText = descTransform.GetComponent<TMP_Text>();
            }
        }

        if (itemStatsText == null)
        {
            Transform statsTransform = transform.Find("Stats/StatsText");
            if (statsTransform != null)
            {
                itemStatsText = statsTransform.GetComponent<TMP_Text>();
            }
        }

        HideItemInfo();
    }

    public void ShowItemInfo(ItemSO itemSO)
    {
        if (itemSO == null)
        {
            HideItemInfo();
            return;
        }

        if (infoPanel != null)
        {
            infoPanel.alpha = 1f;
            infoPanel.interactable = false;
            infoPanel.blocksRaycasts = false;
        }

        if (itemNameText != null)
        {
            itemNameText.text = itemSO.itemName;
        }

        if (itemDescriptionText != null)
        {
            itemDescriptionText.text = itemSO.itemDescription;
        }

        if (itemStatsText != null)
        {
            List<string> stats = new List<string>();
            if (itemSO.currentHealth != 0)
            {
                stats.Add($"Health: {FormatSigned(itemSO.currentHealth)}");
            }
            if (itemSO.maxHealth != 0)
            {
                stats.Add($"Max Health: {FormatSigned(itemSO.maxHealth)}");
            }
            if (itemSO.damage != 0)
            {
                stats.Add($"Damage: {FormatSigned(itemSO.damage)}");
            }
            if (!Mathf.Approximately(itemSO.speed, 0f))
            {
                stats.Add($"Speed: {FormatSigned(itemSO.speed)}");
            }
            if (itemSO.duration > 0f)
            {
                stats.Add($"Duration: {itemSO.duration:0.#}s");
            }

            itemStatsText.text = stats.Count > 0 ? string.Join("\n", stats) : string.Empty;
        }

        FollowMouse();
    }

    public void HideItemInfo()
    {
        if (infoPanel != null)
        {
            infoPanel.alpha = 0f;
            infoPanel.interactable = false;
            infoPanel.blocksRaycasts = false;
        }
    }

    public void FollowMouse()
    {
        if (infoPanelRect == null)
        {
            infoPanelRect = GetComponent<RectTransform>();
        }

        Vector3 mousePosition = Input.mousePosition;
        Vector3 offset = new Vector3(12f, -12f, 0f);
        infoPanelRect.position = mousePosition + offset;
    }

    private static string FormatSigned(int value)
    {
        return value > 0 ? $"+{value}" : value.ToString();
    }

    private static string FormatSigned(float value)
    {
        return value > 0f ? $"+{value:0.#}" : $"{value:0.#}";
    }
}
