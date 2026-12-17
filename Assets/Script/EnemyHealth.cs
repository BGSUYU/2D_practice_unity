using UnityEngine;

public class EnemyHealth : MonoBehaviour
{
    public delegate void EnemyDeathRewardHandler(int experienceAmount);
    public static event EnemyDeathRewardHandler EnemyDied;

    private const int ExperienceReward = 3;

    public int maxHealth = 3;
    public int currentHealth = 3;

    private bool hasDied;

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
            gameObject.SetActive(false);
        }
    }
}
