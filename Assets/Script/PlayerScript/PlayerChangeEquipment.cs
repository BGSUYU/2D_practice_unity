using UnityEngine;

[RequireComponent(typeof(PlayerCombat), typeof(PlayerBow))]
public class PlayerChangeEquipment : MonoBehaviour
{
    private PlayerCombat playerCombat;
    private PlayerBow playerBow;

    private void Awake()
    {
        playerCombat = GetComponent<PlayerCombat>();
        playerBow = GetComponent<PlayerBow>();

        bool startWithBow = playerBow.enabled && !playerCombat.enabled;
        SetActiveEquipment(startWithBow);
    }

    private void Update()
    {
        if (Input.GetButtonDown("ToggleChange"))
        {
            SetActiveEquipment(playerCombat.enabled);
        }
    }

    private void SetActiveEquipment(bool useBow)
    {
        if (useBow && playerCombat != null && playerCombat.IsAttacking)
        {
            playerCombat.FinishAttack();
        }

        playerCombat.enabled = !useBow;
        playerBow.enabled = useBow;
    }
}
