using System;
using UnityEngine;

[DefaultExecutionOrder(-100)]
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

    public StatsUI statsUI;

    private void OnEnable()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
    }

    private void OnDisable()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void UpdateHealth(int amount)
    {
        int newHealth = (int)Math.Clamp((long)currentHealth + amount, 0, maxHealth);
        if (newHealth == currentHealth)
        {
            return;
        }

        currentHealth = newHealth;
        HealthChanged?.Invoke();
    }

    public void UpdateSpeed(float amount)
    {
        moveSpeed = Mathf.Max(0f, moveSpeed + amount);
        RefreshStatsUI();
    }

    public void UpdateDamage(int amount)
    {
        damage = Mathf.Max(0, damage + amount);
        RefreshStatsUI();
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
        RefreshStatsUI();
    }

    private void RefreshStatsUI()
    {
        if (statsUI == null)
        {
            statsUI = FindFirstObjectByType<StatsUI>(FindObjectsInactive.Include);
        }

        if (statsUI != null)
        {
            statsUI.UpdateStatsAll();
        }
    }
}
