using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ExpManager : MonoBehaviour
{
    public static event Action<int> LevelUpCompleted;

    [Header("Experience")]
    [Min(1)] public int level = 1;
    [Min(0)] public int currentExp;
    [Min(1)] public int expToLevel = 10;
    [Min(1f)] public float expGrowthMultiplier = 1.5f;

    [Header("Experience UI")]
    public Slider expSlider;
    public TMP_Text levelText;

    private void OnEnable()
    {
        EnemyHealth.EnemyDied += GainExperience;
    }

    private void OnDisable()
    {
        EnemyHealth.EnemyDied -= GainExperience;
    }

    private void Start()
    {
        UpdateUI();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Return))
        {
            GainExperience(2);
        }
    }

    public void GainExperience(int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        currentExp += amount;
        while (currentExp >= expToLevel)
        {
            LevelUp();
        }

        UpdateUI();
    }

    private void LevelUp()
    {
        currentExp -= expToLevel;
        level++;
        expToLevel = Mathf.Max(1, Mathf.CeilToInt(expToLevel * expGrowthMultiplier));
        LevelUpCompleted?.Invoke(level);
    }

    public void UpdateUI()
    {
        if (expSlider != null)
        {
            expSlider.minValue = 0;
            expSlider.maxValue = Mathf.Max(1, expToLevel);
            expSlider.value = currentExp;
        }

        if (levelText != null)
        {
            levelText.text = "Level :" + level;
        }
    }
}
