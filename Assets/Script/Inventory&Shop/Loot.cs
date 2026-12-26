using System;
using UnityEngine;

public class Loot : MonoBehaviour
{
    private const float PickUpDestroyDelay = 0.5f;

    public static event Action<ItemSO, int> OnItemLooted;

    public int quantity;
    public SpriteRenderer sr;
    public Animator anim;
    public ItemSO ItemSO;

    private bool isPickedUp;
    private bool canBePickedUp = true;

    private void OnValidate()
    {
        if (ItemSO == null)
        {
            return;
        }

        UpdateAppearance();
    }

    public void Initialize(ItemSO itemSO, int quantity)
    {
        this.ItemSO = itemSO;
        this.quantity = quantity;
        isPickedUp = false;
        canBePickedUp = false;
        UpdateAppearance();
    }

    private void UpdateAppearance()
    {
        if (sr != null && ItemSO != null)
        {
            sr.sprite = ItemSO.Icon;
            this.name = ItemSO.itemName;
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!canBePickedUp || isPickedUp || collision == null || !collision.CompareTag("Player"))
        {
            return;
        }

        isPickedUp = true;
        OnItemLooted?.Invoke(ItemSO, quantity);

        if (anim != null)
        {
            anim.Play("LootPickUp", 0, 0f);
        }

        Destroy(gameObject, PickUpDestroyDelay);
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision != null && collision.CompareTag("Player"))
        {
            canBePickedUp = true;
        }
    }
}
