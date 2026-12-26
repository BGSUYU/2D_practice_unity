using UnityEngine;

[CreateAssetMenu(fileName = "New Item", menuName = "Inventory/Item")]
public class ItemSO : ScriptableObject
{
    public string itemName;
    public string itemDescription;
    public Sprite Icon;
    public bool isgold;
    [Min(1)] public int StackSize = 10;

    [Header("Stats")]
    public float speed;
    public int maxHealth;
    public int currentHealth;
    public int damage;

    [Header("For Temporary Item")]
    public float duration;

    public bool HealsOnly => currentHealth > 0 && maxHealth == 0 && speed == 0f && damage == 0;
}
