using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class InventoryManager : MonoBehaviour
{

    public int Gold;
    public TMP_Text GoldText;

    private void OnEnable()
    {
        Loot.OnItemLooted += AddItem;
    }

    private void OnDisable()
    {
        Loot.OnItemLooted -= AddItem;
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
            if (GoldText != null)
            {
                GoldText.text = Gold.ToString();
            }

            return;
        }

    }
}
