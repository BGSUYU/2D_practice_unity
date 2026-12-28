using System;
using TMPro;
using UnityEngine;

public class InventoryManager : MonoBehaviour
{
    public static InventoryManager Instance { get; private set; }

    public int Gold;
    public TMP_Text GoldText;
    public InventorySlot[] itemSlots;
    public GameObject lootPrefab;
    public Transform player;

    public event Action OnInventoryChanged;

    private readonly UseItem itemEffects = new UseItem();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            return;
        }

        Instance = this;
        EnsureSlots();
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

    public void UpdateGoldUI()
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
        OnInventoryChanged?.Invoke();
    }

    public int GetItemCount(ItemSO itemSO)
    {
        if (itemSO == null)
        {
            return 0;
        }

        if (itemSO.isgold)
        {
            return Gold;
        }

        EnsureSlots();
        if (itemSlots == null)
        {
            return 0;
        }

        int total = 0;
        foreach (InventorySlot slot in itemSlots)
        {
            if (slot != null && slot.itemSO == itemSO && slot.quantity > 0)
            {
                total += slot.quantity;
            }
        }

        return total;
    }

    public bool HasItem(ItemSO itemSO, int requiredQuantity = 1)
    {
        if (itemSO == null)
        {
            return false;
        }

        return GetItemCount(itemSO) >= Mathf.Max(1, requiredQuantity);
    }

    public bool RemoveItem(ItemSO itemSO, int quantity)
    {
        if (itemSO == null || quantity <= 0)
        {
            return false;
        }

        if (GetItemCount(itemSO) < quantity)
        {
            return false;
        }

        if (itemSO.isgold)
        {
            Gold -= quantity;
            UpdateGoldUI();
            OnInventoryChanged?.Invoke();
            return true;
        }

        EnsureSlots();
        int remaining = quantity;

        // 从后往前扣除，优先消耗尾部槽位，保持前排堆叠整洁。
        for (int i = itemSlots.Length - 1; i >= 0 && remaining > 0; i--)
        {
            InventorySlot slot = itemSlots[i];
            if (slot == null || slot.itemSO != itemSO || slot.quantity <= 0)
            {
                continue;
            }

            int taken = Mathf.Min(remaining, slot.quantity);
            slot.quantity -= taken;
            remaining -= taken;

            if (slot.quantity <= 0)
            {
                slot.quantity = 0;
                slot.itemSO = null;
            }

            slot.UpdateUI();
        }

        OnInventoryChanged?.Invoke();
        return remaining == 0;
    }

    public void NotifyInventoryChanged()
    {
        OnInventoryChanged?.Invoke();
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
            OnInventoryChanged?.Invoke();

            return;
        }

        EnsureSlots();
        int stackSize = Mathf.Max(1, itemSO.StackSize);
        bool changed = false;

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
            changed = true;
            slot.UpdateUI();

            if (quantity == 0)
            {
                OnInventoryChanged?.Invoke();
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
            changed = true;
            slot.UpdateUI();

            if (quantity == 0)
            {
                OnInventoryChanged?.Invoke();
                return;
            }
        }

        if (changed)
        {
            OnInventoryChanged?.Invoke();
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
        OnInventoryChanged?.Invoke();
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
