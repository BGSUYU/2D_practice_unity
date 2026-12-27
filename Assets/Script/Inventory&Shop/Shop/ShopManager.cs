using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class ShopManager : MonoBehaviour
{
    public static ShopManager Instance { get; private set; }
    public static event Action<ShopManager, bool> OnShopStateChanged;

    public List<ShopItems> shopItems = new List<ShopItems>();
    public ShopSlot[] shopSlots;
    public InventoryManager inventoryManager;
    public Animator shopkeeperUIAnimator;

    private CanvasGroup shopCanvasGroup;
    private GraphicRaycaster shopRaycaster;
    private ShopInfo shopInfo;

    private void Awake()
    {
        if (Instance == null || Instance == this)
        {
            Instance = this;
        }

        shopCanvasGroup = GetComponent<CanvasGroup>();
        shopRaycaster = GetComponent<GraphicRaycaster>();
        shopInfo = GetComponentInChildren<ShopInfo>(true);
        if (shopkeeperUIAnimator == null)
        {
            Transform portraitTransform = transform.Find("ShopkeeperUI");
            if (portraitTransform != null)
            {
                shopkeeperUIAnimator = portraitTransform.GetComponent<Animator>();
            }
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void EnsureSlots()
    {
        if (shopSlots == null || shopSlots.Length == 0)
        {
            shopSlots = GetComponentsInChildren<ShopSlot>(true);
        }
    }

    private void Start()
    {
        PopulateShopItems();
        SetShopUIVisible(false);
    }

    public void SetShopUIVisible(bool visible)
    {
        if (shopCanvasGroup == null)
        {
            shopCanvasGroup = GetComponent<CanvasGroup>();
        }

        if (shopRaycaster == null)
        {
            shopRaycaster = GetComponent<GraphicRaycaster>();
        }

        if (shopInfo == null)
        {
            shopInfo = GetComponentInChildren<ShopInfo>(true);
        }

        if (!visible && shopInfo != null)
        {
            shopInfo.HideItemInfo();
        }

        if (shopCanvasGroup != null)
        {
            shopCanvasGroup.alpha = visible ? 1f : 0f;
            shopCanvasGroup.interactable = visible;
            shopCanvasGroup.blocksRaycasts = visible;
        }

        if (shopRaycaster != null)
        {
            shopRaycaster.enabled = visible;
        }

        OnShopStateChanged?.Invoke(this, visible);
    }

    public void OpenItemTab()
    {
        if (ShopKeeper.CurrentShopKeeper != null)
        {
            ShopKeeper.CurrentShopKeeper.OpenItemShop();
        }
    }

    public void OpenWeaponTab()
    {
        if (ShopKeeper.CurrentShopKeeper != null)
        {
            ShopKeeper.CurrentShopKeeper.OpenWeaponShop();
        }
    }

    public void OpenArmourTab()
    {
        if (ShopKeeper.CurrentShopKeeper != null)
        {
            ShopKeeper.CurrentShopKeeper.OpenArmourShop();
        }
    }

    public void SetShopkeeperPortrait(RuntimeAnimatorController controller)
    {
        if (controller == null)
        {
            return;
        }

        if (shopkeeperUIAnimator == null)
        {
            Transform portraitTransform = transform.Find("ShopkeeperUI");
            if (portraitTransform != null)
            {
                shopkeeperUIAnimator = portraitTransform.GetComponent<Animator>();
            }
        }

        if (shopkeeperUIAnimator != null)
        {
            shopkeeperUIAnimator.runtimeAnimatorController = controller;
            shopkeeperUIAnimator.updateMode = AnimatorUpdateMode.UnscaledTime;
            shopkeeperUIAnimator.Rebind();
            shopkeeperUIAnimator.Update(0f);
        }
    }

    public void PopulateShopItems(List<ShopItems> items)
    {
        shopItems = items != null ? new List<ShopItems>(items) : new List<ShopItems>();
        PopulateShopItems();
    }

    public void PopulateShopItems()
    {
        EnsureSlots();
        if (shopSlots == null)
        {
            return;
        }

        for (int i = 0; i < shopSlots.Length; i++)
        {
            ShopSlot slot = shopSlots[i];
            if (slot == null)
            {
                continue;
            }

            if (shopItems != null && i < shopItems.Count && shopItems[i] != null && shopItems[i].itemSO != null)
            {
                slot.Initialize(shopItems[i].itemSO, shopItems[i].price);
                slot.gameObject.SetActive(true);
            }
            else
            {
                slot.gameObject.SetActive(false);
            }
        }
    }

    public void TryBuyItem(ItemSO itemSO, int price)
    {
        if (itemSO == null || price < 0 || inventoryManager == null)
        {
            return;
        }

        if (inventoryManager.Gold >= price && HasSpaceForItem(itemSO))
        {
            inventoryManager.Gold -= price;
            inventoryManager.UpdateGoldUI();
            inventoryManager.AddItem(itemSO, 1);
        }
    }

    private bool HasSpaceForItem(ItemSO itemSO)
    {
        if (itemSO == null || inventoryManager == null)
        {
            return false;
        }

        if (itemSO.isgold)
        {
            return true;
        }

        if (inventoryManager.itemSlots == null)
        {
            return false;
        }

        int stackSize = Mathf.Max(1, itemSO.StackSize);
        foreach (InventorySlot slot in inventoryManager.itemSlots)
        {
            if (slot == null)
            {
                continue;
            }

            if (slot.itemSO == null || slot.quantity <= 0)
            {
                return true;
            }

            if (slot.itemSO == itemSO && slot.quantity < stackSize)
            {
                return true;
            }
        }

        return false;
    }

    public bool SellItem(ItemSO itemSO)
    {
        if (itemSO == null || inventoryManager == null || shopItems == null)
        {
            return false;
        }

        foreach (ShopItems shopItem in shopItems)
        {
            if (shopItem != null && shopItem.itemSO == itemSO)
            {
                int sellPrice = Mathf.Max(0, shopItem.price - 1);
                inventoryManager.Gold += sellPrice;
                inventoryManager.UpdateGoldUI();
                return true;
            }
        }

        return false;
    }
}

[Serializable]
public class ShopItems
{
    public ItemSO itemSO;
    public int price;
}
