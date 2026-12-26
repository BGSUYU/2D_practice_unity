using TMPro;
using UnityEngine;

public class InventoryManager : MonoBehaviour
{
    public int Gold;
    public TMP_Text GoldText;
    public InventorySlot[] itemSlots;
    public GameObject lootPrefab;
    public Transform player;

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
        int stackSize = Mathf.Max(1, itemSO.StackSize);

        // 先补满同类物品，即使前面有空槽也优先合并。
        foreach (InventorySlot slot in itemSlots)
        {
            if (slot == null || slot.itemSO != itemSO || slot.quantity <= 0 || slot.quantity >= stackSize)
            {
                continue;
            }

            int added = Mathf.Min(quantity, stackSize - slot.quantity);
            slot.quantity += added;
            quantity -= added;
            slot.UpdateUI();

            if (quantity == 0)
            {
                return;
            }
        }

        // 剩余数量按堆叠上限依次放入空槽。
        foreach (InventorySlot slot in itemSlots)
        {
            if (slot == null || (slot.itemSO != null && slot.quantity > 0))
            {
                continue;
            }

            slot.itemSO = itemSO;
            slot.quantity = Mathf.Min(quantity, stackSize);
            quantity -= slot.quantity;
            slot.UpdateUI();

            if (quantity == 0)
            {
                return;
            }
        }

        if (quantity > 0)
        {
            DropLoot(itemSO, quantity);
        }
    }

    public void DropItem(InventorySlot slot)
    {
        if (slot == null || slot.itemSO == null || slot.quantity <= 0 || lootPrefab == null || player == null)
        {
            return;
        }

        DropLoot(slot.itemSO, 1);
        slot.quantity--;
        if (slot.quantity <= 0)
        {
            slot.quantity = 0;
            slot.itemSO = null;
        }

        slot.UpdateUI();
    }

    public void DropLoot(ItemSO itemSO, int quantity)
    {
        if (lootPrefab == null || player == null || itemSO == null || quantity <= 0)
        {
            return;
        }

        Loot loot = Instantiate(lootPrefab, player.position, Quaternion.identity).GetComponent<Loot>();
        if (loot != null)
        {
            loot.Initialize(itemSO, quantity);
        }
    }
}
