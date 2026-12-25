using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class StatsUI : MonoBehaviour
{
    [Header("Stats Slots")]
    [Tooltip("Index 0 displays damage, index 1 speed, index 2 max health, index 3 knockback duration, and index 4 weapon range. Other slots stay empty.")]
    public List<GameObject> StatsSlots = new List<GameObject>();

    [Header("Stats Canvas")]
    public CanvasGroup statsCanvas;

    private GraphicRaycaster statsRaycaster;
    private bool statsOpen;
    private float timeScaleBeforeOpening = 1f;

    public bool IsOpen => statsOpen;

    private void Awake()
    {
        statsRaycaster = GetComponentInParent<GraphicRaycaster>();
    }

    private void Start()
    {
        if (statsCanvas != null)
        {
            // Keep the panel visible while editing, but start gameplay with it closed.
            SetOpen(false);
        }

        UpdateStatsAll();
    }

    private void Update()
    {
        if (Input.GetButtonDown("ToggleStats"))
        {
            ToggleStats();
        }
    }

    public void ToggleStats()
    {
        if (statsCanvas == null)
        {
            return;
        }

        SetOpen(statsCanvas.alpha != 1f);
        UpdateStatsAll();
    }

    private void SetOpen(bool open)
    {
        if (open)
        {
            if (!statsOpen)
            {
                if (!SkillTreeManager.TryAcquireMenu(this))
                {
                    return;
                }

                timeScaleBeforeOpening = Time.timeScale;
                Time.timeScale = 0f;
            }

            statsOpen = true;
        }
        else
        {
            if (statsOpen)
            {
                SkillTreeManager.ReleaseMenu(this);
                Time.timeScale = timeScaleBeforeOpening;
            }

            statsOpen = false;
        }

        if (statsCanvas != null)
        {
            statsCanvas.alpha = open ? 1f : 0f;
            statsCanvas.interactable = open;
            statsCanvas.blocksRaycasts = open;
        }

        if (statsRaycaster != null)
        {
            statsRaycaster.enabled = open;
        }
    }

    private void OnDisable()
    {
        if (statsOpen)
        {
            SetOpen(false);
        }
    }

    public void UpdateStatsAll()
    {
        ClearStatsSlots();
        UpdateDamage();
        UpdateSpeed();
        UpdateMaxHealth();
        UpdateKnockback();
        UpdateWeaponRange();
    }

    public void UpdateDamage()
    {
        StatsManager stats = StatsManager.Instance;
        if (stats != null)
        {
            SetSlotText(0, "Damage: " + stats.damage);
        }
    }

    public void UpdateSpeed()
    {
        StatsManager stats = StatsManager.Instance;
        if (stats != null)
        {
            SetSlotText(1, "Speed: " + stats.moveSpeed);
        }
    }

    public void UpdateMaxHealth()
    {
        StatsManager stats = StatsManager.Instance;
        if (stats != null)
        {
            SetSlotText(2, "MaxHealth: " + stats.maxHealth);
        }
    }

    public void UpdateKnockback()
    {
        StatsManager stats = StatsManager.Instance;
        if (stats != null)
        {
            SetSlotText(3, $"Knockback: {stats.KnockbackDuration:0.##}s");
        }
    }

    public void UpdateWeaponRange()
    {
        StatsManager stats = StatsManager.Instance;
        if (stats != null)
        {
            SetSlotText(4, "Weapon_Range: " + stats.weaponRange);
        }
    }

    private void ClearStatsSlots()
    {
        if (StatsSlots == null)
        {
            return;
        }

        for (int i = 0; i < StatsSlots.Count; i++)
        {
            SetSlotText(i, string.Empty);
        }
    }

    private void SetSlotText(int slotIndex, string value)
    {
        if (StatsSlots == null || slotIndex < 0 || slotIndex >= StatsSlots.Count || StatsSlots[slotIndex] == null)
        {
            return;
        }

        TMP_Text label = StatsSlots[slotIndex].GetComponentInChildren<TMP_Text>(true);
        if (label != null)
        {
            label.text = value;
        }
    }
}
