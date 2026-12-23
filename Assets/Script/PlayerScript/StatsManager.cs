using System;
using UnityEngine;

[DisallowMultipleComponent]
public class StatsManager : MonoBehaviour
{
    public static StatsManager Instance { get; private set; }

    public event Action HealthChanged;

    [Header("Health")]
    [Min(1)] public int maxHealth = 20;
    [Min(0)] public int currentHealth = 20;

    [Header("Movement")]
    [Min(0f)] public float moveSpeed = 5f;
    [Min(0f)] public float acceleration = 60f;
    [Min(0f)] public float deceleration = 80f;
    public bool disableGravity = true;
    public bool normalizeDiagonal = true;
    [Min(0f)] public float knockbackDuration = 0.25f;
    public float KnockbackDuration => knockbackDuration;

    [Header("Combat")]
    [Min(0f)] public float attackCooldown = 2f;
    [Min(0f)] public float weaponRange = 1f;
    [Min(0)] public int damage = 1;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void OnEnable()
    {
        if (Instance == null)
        {
            Instance = this;
        }
    }

    private void OnDisable()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void AdjustMaxHealth(int amount)
    {
        if (amount == 0)
        {
            return;
        }

        maxHealth = Mathf.Max(1, maxHealth + amount);
        currentHealth = Mathf.Min(currentHealth, maxHealth);
        HealthChanged?.Invoke();
    }

}
