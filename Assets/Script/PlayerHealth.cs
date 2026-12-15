using UnityEngine;
using TMPro;

public class PlayerHealth : MonoBehaviour
{
    public int currentHealth;
    public int maxHealth;
    public TMP_Text healthText;
    public Animator healthTextAnim;

    private void Start()
    {
        healthText.text = "HP:" + currentHealth + "/" + maxHealth;
    }

    public void ChangeHealth(int amount)
    {
        currentHealth += amount;
        healthText.text = "HP:" + currentHealth + "/" + maxHealth;
        healthTextAnim.Play("Health_Text_Update");

        if (currentHealth <= 0)
        {
            gameObject.SetActive(false);
        }
    }
}
