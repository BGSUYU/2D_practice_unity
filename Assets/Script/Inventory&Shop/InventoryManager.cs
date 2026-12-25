using TMPro;
using UnityEngine;

public class InventoryManager : MonoBehaviour
{
    public int Gold;
    public TMP_Text GoldText;
    public InventorySlot[] itemSlots;

    private readonly UseItem itemEffects = new UseItem();

    private void EnsureSlots()
    {
        if (itemSlots == null || itemSlots.Length == 0)
        {
            itemSlots = GetComponentsInChildren<InventorySlot>(true);
        }
    }

    private void Start()
    {
        Gold = 0;
        UpdateGoldUI();
        EnsureSlots();

        foreach (InventorySlot slot in itemSlots)
        {
            if (slot != null)
            {
                slot.UpdateUI();
            }
        }
    }

    private void UpdateGoldUI()
    {
        if (GoldText != null)
        {
            GoldText.text = Gold.ToString();
        }
    }

    private void OnEnable()
    {
        Loot.OnItemLooted += AddItem;
    }

    private void OnDisable()
    {
        Loot.OnItemLooted -= AddItem;
    }

    public void useItem(InventorySlot slot)
    {
        if (slot == null || slot.itemSO == null || slot.quantity <= 0)
        {
            return;
        }

        if (!itemEffects.ApplyItemEffects(slot.itemSO))
        {
            return;
        }

        slot.quantity--;
        if (slot.quantity == 0)
        {
            slot.itemSO = null;
        }

        slot.UpdateUI();
    }

    public void AddItem(ItemSO itemSO, int quantity)
    {
        if (itemSO == null || quantity <= 0)
        {
            return;
        }

        if (itemSO.isgold)
        {
            Gold += quantity;
            UpdateGoldUI();

            return;
        }

        EnsureSlots();
        if (itemSlots == null || itemSlots.Length == 0)
        {
            return;
        }

        foreach (InventorySlot slot in itemSlots)
        {
            if (slot != null && slot.itemSO == itemSO)
            {
                slot.quantity += quantity;
                slot.UpdateUI();
                return;
            }
        }

        foreach (InventorySlot slot in itemSlots)
        {
            if (slot != null && slot.itemSO == null)
            {
                slot.itemSO = itemSO;
                slot.quantity = quantity;
                slot.UpdateUI();
                return;
            }
        }
    }
}
