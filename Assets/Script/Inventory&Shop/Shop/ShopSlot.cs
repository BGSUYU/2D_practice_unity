using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class ShopSlot : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerMoveHandler
{
    public ItemSO itemSO;
    public TMP_Text itemNameText;
    public TMP_Text priceText;
    public Image itemImage;
    public ShopManager shopManager;
    public ShopInfo shopInfo;

    [Header("Icon Visual Normalization")]
    public Vector2 iconTargetVisualSize = new Vector2(110f, 100f);
    public Vector2 iconCenterOffset = new Vector2(0f, -4f);

    [HideInInspector] public int price;

    private void Awake()
    {
        if (shopManager == null)
        {
            shopManager = GetComponentInParent<ShopManager>();
        }

        if (shopInfo == null)
        {
            shopInfo = FindShopInfo();
        }

        if (itemImage == null)
        {
            Transform iconTransform = transform.Find("ItemIcon");
            if (iconTransform != null)
            {
                itemImage = iconTransform.GetComponent<Image>();
            }
        }

        if (itemNameText == null)
        {
            Transform nameTransform = transform.Find("Banner/ItemName");
            if (nameTransform != null)
            {
                itemNameText = nameTransform.GetComponent<TMP_Text>();
            }
        }

        if (priceText == null)
        {
            Transform priceTransform = transform.Find("cost/Price");
            if (priceTransform != null)
            {
                priceText = priceTransform.GetComponent<TMP_Text>();
            }
        }
    }

    public void Initialize(ItemSO newItemSO, int price)
    {
        itemSO = newItemSO;
        this.price = price;

        bool hasItem = itemSO != null;

        if (itemImage != null)
        {
            ItemIconUtility.ApplyFittedSprite(itemImage, hasItem ? itemSO.Icon : null, iconTargetVisualSize, iconCenterOffset);
        }

        if (itemNameText != null)
        {
            itemNameText.text = hasItem ? itemSO.itemName : string.Empty;
        }

        if (priceText != null)
        {
            priceText.text = hasItem ? price.ToString() : string.Empty;
        }
    }

    public void OnBuyButtonClicked()
    {
        if (shopManager == null)
        {
            shopManager = GetComponentInParent<ShopManager>();
        }

        if (shopManager == null || itemSO == null)
        {
            return;
        }

        shopManager.TryBuyItem(itemSO, price);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (shopInfo == null)
        {
            shopInfo = FindShopInfo();
        }

        if (itemSO != null && shopInfo != null)
        {
            shopInfo.ShowItemInfo(itemSO);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (shopInfo != null)
        {
            shopInfo.HideItemInfo();
        }
    }

    public void OnPointerMove(PointerEventData eventData)
    {
        if (itemSO != null && shopInfo != null)
        {
            shopInfo.FollowMouse();
        }
    }

    private void OnDisable()
    {
        if (shopInfo != null)
        {
            shopInfo.HideItemInfo();
        }
    }

    private ShopInfo FindShopInfo()
    {
        if (shopManager != null)
        {
            return shopManager.GetComponentInChildren<ShopInfo>(true);
        }

        Canvas parentCanvas = GetComponentInParent<Canvas>();
        return parentCanvas != null ? parentCanvas.GetComponentInChildren<ShopInfo>(true) : null;
    }
}
