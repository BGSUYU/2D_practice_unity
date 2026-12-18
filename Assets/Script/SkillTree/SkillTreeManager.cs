using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class SkillTreeManager : MonoBehaviour
{
    [Header("Skill Points")]
    [Min(0)] public int skillPoints = 10;
    public TMP_Text skillPointText;

    [Header("Skill Canvas")]
    public CanvasGroup skillCanvasGroup;
    public KeyCode toggleSkillTreeKey = KeyCode.F;

    private readonly List<SkillSlot> skillSlots = new List<SkillSlot>();
    private bool skillTreeOpen;
    private float timeScaleBeforeOpening = 1f;

    private void Awake()
    {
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
        if (open && !skillTreeOpen)
        {
            timeScaleBeforeOpening = Time.timeScale;
            Time.timeScale = 0f;
        }
        else if (!open && skillTreeOpen)
        {
            Time.timeScale = timeScaleBeforeOpening;
        }

        skillTreeOpen = open;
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
        UpdateSkillPointUI();
        UnlockAvailableSlots();
    }

    public void ResetAllSkills()
    {
        int refundedPoints = 0;
        for (int i = 0; i < skillSlots.Count; i++)
        {
            if (skillSlots[i] != null)
            {
                refundedPoints += skillSlots[i].Lock();
            }
        }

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
        if (skillTreeOpen)
        {
            SetSkillTreeOpen(false);
        }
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
