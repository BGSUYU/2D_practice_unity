using UnityEngine;
using TMPro;

[RequireComponent(typeof(StatsManager))]
public class PlayerHealth : MonoBehaviour
{
    public TMP_Text healthText;
    public Animator healthTextAnim;

    private StatsManager subscribedStats;

    private void OnEnable()
    {
        SubscribeToHealthChanges();
    }

    private void Start()
    {
        SubscribeToHealthChanges();
        UpdateHealthText();
    }

    private void OnDisable()
    {
        if (subscribedStats != null)
        {
            subscribedStats.HealthChanged -= UpdateHealthText;
            subscribedStats = null;
        }
    }

    public void ChangeHealth(int amount)
    {
        StatsManager stats = StatsManager.Instance;
        stats.currentHealth += amount;

        UpdateHealthText();
        if (healthTextAnim != null)
        {
            healthTextAnim.Play("Health_Text_Update");
        }
        if (stats.currentHealth <= 0)
        {
            gameObject.SetActive(false);
        }
    }

    private void UpdateHealthText()
    {
        if (healthText != null)
        {
            StatsManager stats = StatsManager.Instance;
            if (stats != null)
            {
                healthText.text = $"HP:{stats.currentHealth}/{stats.maxHealth}";
            }
        }
    }

    private void SubscribeToHealthChanges()
    {
        StatsManager stats = StatsManager.Instance;
        if (stats == subscribedStats)
        {
            return;
        }

        if (subscribedStats != null)
        {
            subscribedStats.HealthChanged -= UpdateHealthText;
        }

        subscribedStats = stats;
        if (subscribedStats != null)
        {
            subscribedStats.HealthChanged += UpdateHealthText;
        }
    }
}
