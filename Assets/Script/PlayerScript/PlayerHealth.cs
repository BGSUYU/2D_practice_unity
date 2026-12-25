using UnityEngine;
using TMPro;

public class PlayerHealth : MonoBehaviour
{
    public TMP_Text healthText;
    public Animator healthTextAnim;

    private StatsManager subscribedStats;

    private void OnEnable()
    {
        subscribedStats = StatsManager.Instance;
        if (subscribedStats != null)
        {
            subscribedStats.HealthChanged += UpdateHealthText;
            UpdateHealthText();
        }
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
        if (stats == null)
        {
            return;
        }

        stats.UpdateHealth(amount);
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
        if (healthText != null && subscribedStats != null)
        {
            healthText.text = $"HP:{subscribedStats.currentHealth}/{subscribedStats.maxHealth}";
        }
    }
}
