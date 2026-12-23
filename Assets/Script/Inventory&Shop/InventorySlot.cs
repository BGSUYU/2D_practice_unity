using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InventorySlot : MonoBehaviour
{
    public ItemSO itemSO;
    public int quantity;
    
    public Image itemImage;
    public TMP_Text quantityText;

    private void Awake()
    {
        if (itemImage == null)
        {
            Transform iconTransform = transform.Find("IconItem");
            if (iconTransform != null)
            {
                itemImage = iconTransform.GetComponent<Image>();
            }
        }

        if (quantityText == null)
        {
            Transform quantityTransform = transform.Find("QuantityText");
            if (quantityTransform != null)
            {
                quantityText = quantityTransform.GetComponent<TMP_Text>();
            }
        }
    }

    public void UpdateUI()
    {
        bool hasItem = itemSO != null && quantity > 0;

        if (itemImage != null)
        {
            itemImage.sprite = hasItem ? itemSO.Icon : null;
            itemImage.enabled = hasItem;
        }

        if (quantityText != null)
        {
            quantityText.text = hasItem ? quantity.ToString() : string.Empty;
        }
    }
}
