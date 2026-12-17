using UnityEngine;
using TMPro;

[RequireComponent(typeof(StatsManager))]
public class PlayerHealth : MonoBehaviour
{
    public TMP_Text healthText;
    public Animator healthTextAnim;

    private void Start()
    {
        UpdateHealthText();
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
            healthText.text = $"HP:{stats.currentHealth}/{stats.maxHealth}";
        }
    }
}
