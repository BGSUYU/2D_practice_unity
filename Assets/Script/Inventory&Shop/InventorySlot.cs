using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class InventorySlot : MonoBehaviour, IPointerClickHandler
{
    public ItemSO itemSO;
    public int quantity;
    
    public Image itemImage;
    public TMP_Text quantityText;

    private InventoryManager inventoryManager;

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

    private void Start()
    {
        inventoryManager = GetComponentInParent<InventoryManager>();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (inventoryManager == null || itemSO == null || quantity <= 0)
        {
            return;
        }

        if (eventData.button == PointerEventData.InputButton.Left)
        {
            StatsManager stats = StatsManager.Instance;
            if (stats == null || (itemSO.HealsOnly && stats.currentHealth >= stats.maxHealth))
            {
                return;
            }

            inventoryManager.useItem(this);
        }
        else if (eventData.button == PointerEventData.InputButton.Right)
        {
            inventoryManager.DropItem(this);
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
