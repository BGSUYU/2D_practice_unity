using System;
using System.Collections.Generic;
using UnityEngine;

public class ShopManager : MonoBehaviour
{
    public static event Action<ShopManager, bool> OnShopStateChanged;

    public List<ShopItems> shopItems = new List<ShopItems>();
    public ShopSlot[] shopSlots;
    public InventoryManager inventoryManager;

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
        OnShopStateChanged?.Invoke(this, true);
    }

    public void PopulateShopItems(List<ShopItems> items)
    {
        shopItems = items ?? new List<ShopItems>();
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
