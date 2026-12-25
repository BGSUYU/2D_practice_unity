using System.Collections.Generic;
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SkillTreeManager : MonoBehaviour
{
    public static SkillTreeManager Instance { get; private set; }

    private static object openMenuOwner;

    [Header("Skill Points")]
    [Min(0)] public int skillPoints = 10;
    public TMP_Text skillPointText;

    [Header("Skill Canvas")]
    public CanvasGroup skillCanvasGroup;
    public KeyCode toggleSkillTreeKey = KeyCode.F;

    private readonly List<SkillSlot> skillSlots = new List<SkillSlot>();
    private GraphicRaycaster skillRaycaster;
    private bool skillTreeOpen;
    private float timeScaleBeforeOpening = 1f;

    public bool IsOpen => skillTreeOpen;

    public static bool TryAcquireMenu(object requester)
    {
        if (openMenuOwner != null && !ReferenceEquals(openMenuOwner, requester))
        {
            return false;
        }

        openMenuOwner = requester;
        return true;
    }

    public static void ReleaseMenu(object requester)
    {
        if (ReferenceEquals(openMenuOwner, requester))
        {
            openMenuOwner = null;
        }
    }

    private void Awake()
    {
        if (Instance == null || Instance == this)
        {
            Instance = this;
        }

        skillRaycaster = GetComponentInParent<GraphicRaycaster>();
        if (skillCanvasGroup == null)
        {
            Canvas skillCanvas = GetComponentInParent<Canvas>();
            skillCanvasGroup = skillCanvas != null
                ? skillCanvas.GetComponent<CanvasGroup>()
                : GetComponent<CanvasGroup>();

            if (skillCanvasGroup == null)
            {
                skillCanvasGroup = GetComponent<CanvasGroup>();
            }
        }

        skillSlots.Clear();
        skillSlots.AddRange(GetComponentsInChildren<SkillSlot>(true));

        for (int i = 0; i < skillSlots.Count; i++)
        {
            SkillSlot slot = skillSlots[i];
            if (slot == null)
            {
                continue;
            }

            slot.Initialize(this);
            if (slot.prerequisiteSlot == null)
            {
                slot.Unlock();
            }
            else
            {
                slot.Lock();
            }
        }

        if (skillPointText == null)
        {
            FindSkillPointText();
        }

        UpdateSkillPointUI();
    }

    private void OnEnable()
    {
        ExpManager.LevelUpCompleted += HandlePlayerLeveledUp;
    }

    private void Start()
    {
        SetSkillTreeOpen(false);
    }

    private void Update()
    {
        if (Input.GetKeyDown(toggleSkillTreeKey))
        {
            SetSkillTreeOpen(!skillTreeOpen);
        }
    }

    public void SetSkillTreeOpen(bool open)
    {
        if (open)
        {
            if (!skillTreeOpen)
            {
                if (!TryAcquireMenu(this))
                {
                    return;
                }

                timeScaleBeforeOpening = Time.timeScale;
                Time.timeScale = 0f;
            }

            skillTreeOpen = true;
        }
        else
        {
            if (skillTreeOpen)
            {
                ReleaseMenu(this);
                Time.timeScale = timeScaleBeforeOpening;
            }

            skillTreeOpen = false;
        }

        if (skillRaycaster != null)
        {
            skillRaycaster.enabled = open;
        }

        if (skillCanvasGroup == null)
        {
            return;
        }

        skillCanvasGroup.alpha = open ? 1f : 0f;
        skillCanvasGroup.interactable = open;
        skillCanvasGroup.blocksRaycasts = open;
    }

    public void TryUpgrade(SkillSlot slot)
    {
        if (slot == null || slot.skillData == null || slot.IsMaxed)
        {
            return;
        }

        int cost = Mathf.Max(1, slot.skillData.skillPointCost);
        if (skillPoints < cost)
        {
            return;
        }

        if (!slot.IsUnlocked)
        {
            if (!slot.MeetsPrerequisite())
            {
                return;
            }

            slot.Unlock();
        }

        if (!slot.AddUpgrade())
        {
            return;
        }

        skillPoints -= cost;
        if (IsHealthSkill(slot.skillData))
        {
            IncreaseMaximumHealth(1);
        }

        UpdateSkillPointUI();
        UnlockAvailableSlots();
    }

    public bool IsSkillPurchased(string skillName)
    {
        if (string.IsNullOrEmpty(skillName))
        {
            return false;
        }

        for (int i = 0; i < skillSlots.Count; i++)
        {
            SkillSlot slot = skillSlots[i];
            if (slot != null && slot.skillData != null && slot.CurrentUpgradeCount > 0 &&
                string.Equals(slot.skillData.skillName, skillName, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    public void AddSkillPoints(int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        skillPoints += amount;
        UpdateSkillPointUI();
    }

    public void ResetAllSkills()
    {
        int refundedPoints = 0;
        int healthUpgradesToRemove = 0;
        for (int i = 0; i < skillSlots.Count; i++)
        {
            SkillSlot slot = skillSlots[i];
            if (slot != null)
            {
                if (slot.skillData != null && IsHealthSkill(slot.skillData))
                {
                    healthUpgradesToRemove += slot.CurrentUpgradeCount;
                }

                refundedPoints += slot.Lock();
            }
        }

        IncreaseMaximumHealth(-healthUpgradesToRemove);
        UnlockAvailableSlots();
        skillPoints += refundedPoints;
        UpdateSkillPointUI();
    }

    private void UnlockAvailableSlots()
    {
        for (int i = 0; i < skillSlots.Count; i++)
        {
            SkillSlot slot = skillSlots[i];
            if (slot != null && !slot.IsUnlocked && slot.MeetsPrerequisite())
            {
                slot.Unlock();
            }
        }
    }

    private void OnDisable()
    {
        ExpManager.LevelUpCompleted -= HandlePlayerLeveledUp;

        if (skillTreeOpen)
        {
            SetSkillTreeOpen(false);
        }

        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void HandlePlayerLeveledUp(int newLevel)
    {
        AddSkillPoints(1);
    }

    private static bool IsHealthSkill(SkillSO skillData)
    {
        return skillData != null && !string.IsNullOrEmpty(skillData.skillName) &&
               skillData.skillName.StartsWith("Health", StringComparison.OrdinalIgnoreCase);
    }

    private static void IncreaseMaximumHealth(int amount)
    {
        StatsManager stats = StatsManager.Instance;
        if (stats == null || amount == 0)
        {
            return;
        }

        stats.AdjustMaxHealth(amount);
    }

    private void FindSkillPointText()
    {
        Transform searchRoot = transform.parent != null ? transform.parent : transform;
        TMP_Text[] labels = searchRoot.GetComponentsInChildren<TMP_Text>(true);

        for (int i = 0; i < labels.Length; i++)
        {
            if (labels[i].gameObject.name == "SkillPoint Text")
            {
                skillPointText = labels[i];
                return;
            }
        }
    }

    private void UpdateSkillPointUI()
    {
        if (skillPointText != null)
        {
            skillPointText.text = "Skill Point : " + skillPoints;
        }
    }
}
