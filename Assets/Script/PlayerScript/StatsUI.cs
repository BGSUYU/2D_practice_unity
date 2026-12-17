using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class StatsUI : MonoBehaviour
{
    [Header("Stats Slots")]
    [Tooltip("Index 0 displays damage. Index 1 displays movement speed.")]
    public List<GameObject> StatsSlots = new List<GameObject>();

    [Header("Stats Canvas")]
    public CanvasGroup statsCanvas;

    private bool statsOpen;
    private float timeScaleBeforeOpening = 1f;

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
        if (open && !statsOpen)
        {
            timeScaleBeforeOpening = Time.timeScale;
            Time.timeScale = 0f;
        }
        else if (!open && statsOpen)
        {
            Time.timeScale = timeScaleBeforeOpening;
        }

        statsOpen = open;
        if (statsCanvas != null)
        {
            statsCanvas.alpha = open ? 1f : 0f;
            statsCanvas.interactable = open;
            statsCanvas.blocksRaycasts = open;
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
        UpdateDamage();
        UpdateSpeed();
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

    private void SetSlotText(int slotIndex, string value)
    {
        if (StatsSlots == null || slotIndex >= StatsSlots.Count || StatsSlots[slotIndex] == null)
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
