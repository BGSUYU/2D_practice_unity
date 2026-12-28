using System;
using UnityEngine;

public class EnemyHealth : MonoBehaviour
{
    public delegate void EnemyDeathRewardHandler(int experienceAmount);
    public static event EnemyDeathRewardHandler EnemyDied;
    public static event Action<EnemyHealth> EnemyDefeated;

    private const int ExperienceReward = 3;

    [Header("Quest Tracking")]
    [Tooltip("用于任务系统击杀目标匹配的敌人标识（留空则回退使用 GameObject 名称）")]
    public string enemyId = "TorchGoblin";

    public int maxHealth = 3;
    public int currentHealth = 3;

    private bool hasDied;

    public string ResolvedEnemyId => string.IsNullOrWhiteSpace(enemyId) ? gameObject.name : enemyId.Trim();

    public void ChangeHealth(int amount)
    {
        if (hasDied)
        {
            return;
        }

        currentHealth = Mathf.Clamp(currentHealth + amount, 0, maxHealth);
        if (currentHealth <= 0)
        {
            hasDied = true;
            EnemyDied?.Invoke(ExperienceReward);
            EnemyDefeated?.Invoke(this);
            gameObject.SetActive(false);
        }
    }
}
