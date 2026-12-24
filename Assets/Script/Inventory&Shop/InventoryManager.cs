using TMPro;
using UnityEngine;

public class InventoryManager : MonoBehaviour
{
    public int Gold;
    public TMP_Text GoldText;
    public InventorySlot[] itemSlots;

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

        Debug.Log("Trying use" + slot.itemSO.itemName);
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

        InventorySlot firstEmptySlot = null;
        foreach (InventorySlot slot in itemSlots)
        {
            if (slot == null)
            {
                continue;
            }

            if (slot.itemSO == itemSO)
            {
                slot.quantity += quantity;
                slot.UpdateUI();
                return;
            }

            if (firstEmptySlot == null && slot.itemSO == null)
            {
                firstEmptySlot = slot;
            }
        }

        if (firstEmptySlot != null)
        {
            firstEmptySlot.itemSO = itemSO;
            firstEmptySlot.quantity = quantity;
            firstEmptySlot.UpdateUI();
        }
    }
}
