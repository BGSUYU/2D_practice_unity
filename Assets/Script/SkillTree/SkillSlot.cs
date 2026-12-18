using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SkillSlot : MonoBehaviour
{
    [Header("Skill Data")]
    public SkillSO skillData;
    public SkillSlot prerequisiteSlot;

    [Header("UI References")]
    public Button button;
    public Image buttonImage;
    public Image iconImage;
    public TMP_Text levelText;

    private SkillTreeManager skillTreeManager;
    private int currentUpgradeCount;
    private bool isUnlocked;

    public bool IsUnlocked => isUnlocked;
    public bool IsMaxed => skillData != null && currentUpgradeCount >= skillData.maxUpgradeCount;
    public int CurrentUpgradeCount => currentUpgradeCount;

    public void Initialize(SkillTreeManager manager)
    {
        skillTreeManager = manager;

        if (button == null)
        {
            button = GetComponent<Button>();
        }

        if (buttonImage == null && button != null)
        {
            buttonImage = button.image;
        }

        if (iconImage == null)
        {
            Transform iconTransform = transform.Find("Skillicon");
            if (iconTransform != null)
            {
                iconImage = iconTransform.GetComponent<Image>();
            }
        }

        if (levelText == null)
        {
            levelText = GetComponentInChildren<TMP_Text>(true);
        }

        if (button != null)
        {
            button.onClick.RemoveListener(HandleButtonClick);
            button.onClick.AddListener(HandleButtonClick);
            button.transition = Selectable.Transition.None;
        }

        if (skillData != null && iconImage != null)
        {
            iconImage.sprite = skillData.icon;
        }

        RefreshVisuals();
    }

    public bool MeetsPrerequisite()
    {
        return prerequisiteSlot == null ||
               (prerequisiteSlot.IsUnlocked && prerequisiteSlot.IsMaxed);
    }

    public void Unlock()
    {
        isUnlocked = true;
        RefreshVisuals();
    }

    public bool AddUpgrade()
    {
        if (!isUnlocked || skillData == null || IsMaxed)
        {
            return false;
        }

        currentUpgradeCount++;
        RefreshVisuals();
        return true;
    }

    public int Lock()
    {
        int refund = currentUpgradeCount * (skillData != null ? Mathf.Max(1, skillData.skillPointCost) : 1);
        currentUpgradeCount = 0;
        isUnlocked = false;
        RefreshVisuals();
        return refund;
    }

    public void RefreshVisuals()
    {
        if (button != null)
        {
            button.interactable = isUnlocked;
        }

        if (buttonImage != null)
        {
            buttonImage.color = isUnlocked
                ? Color.white
                : new Color(0.5f, 0.5f, 0.5f, 0.6f);
        }

        if (iconImage != null)
        {
            iconImage.color = isUnlocked ? Color.white : Color.gray;
        }

        if (levelText != null)
        {
            if (!isUnlocked)
            {
                levelText.text = "Locked";
            }
            else
            {
                int maxCount = skillData != null ? Mathf.Max(1, skillData.maxUpgradeCount) : 1;
                levelText.text = currentUpgradeCount + "/" + maxCount;
            }
        }
    }

    private void HandleButtonClick()
    {
        if (skillTreeManager != null)
        {
            skillTreeManager.TryUpgrade(this);
        }
    }

    private void OnDestroy()
    {
        if (button != null)
        {
            button.onClick.RemoveListener(HandleButtonClick);
        }
    }
}
