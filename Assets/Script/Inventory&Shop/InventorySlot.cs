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

    [Header("Icon Visual Normalization")]
    public Vector2 iconTargetVisualSize = new Vector2(56f, 56f);
    public Vector2 iconCenterOffset = Vector2.zero;

    private InventoryManager inventoryManager;
    private ShopManager activeShop;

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

    private void OnEnable()
    {
        ShopManager.OnShopStateChanged += HandleShopStateChanged;
    }

    private void OnDisable()
    {
        ShopManager.OnShopStateChanged -= HandleShopStateChanged;
    }

    private void HandleShopStateChanged(ShopManager shopManager, bool isOpen)
    {
        if (isOpen)
        {
            activeShop = shopManager;
        }
        else if (activeShop == shopManager)
        {
            activeShop = null;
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
            if (activeShop != null)
            {
                if (activeShop.SellItem(itemSO))
                {
                    quantity--;
                    UpdateUI();
                    inventoryManager.NotifyInventoryChanged();
                }
            }
            else
            {
                StatsManager stats = StatsManager.Instance;
                if (stats == null || (itemSO.HealsOnly && stats.currentHealth >= stats.maxHealth))
                {
                    return;
                }

                inventoryManager.useItem(this);
            }
        }
        else if (eventData.button == PointerEventData.InputButton.Right)
        {
            inventoryManager.DropItem(this);
        }
    }

    public void UpdateUI()
    {
        if (quantity <= 0)
        {
            quantity = 0;
            itemSO = null;
        }

        bool hasItem = itemSO != null && quantity > 0;

        if (itemImage != null)
        {
            ItemIconUtility.ApplyFittedSprite(itemImage, hasItem ? itemSO.Icon : null, iconTargetVisualSize, iconCenterOffset);
        }

        if (quantityText != null)
        {
            quantityText.text = hasItem ? quantity.ToString() : string.Empty;
        }
    }
}
