using UnityEngine;

[RequireComponent(typeof(Animator), typeof(PlayerCombat), typeof(PlayerBow))]
public class PlayerChangeEquipment : MonoBehaviour
{
    private Animator animator;
    private int archerLayer;
    private PlayerCombat playerCombat;
    private PlayerBow playerBow;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        playerCombat = GetComponent<PlayerCombat>();
        playerBow = GetComponent<PlayerBow>();

        if (animator == null || playerCombat == null || playerBow == null)
        {
            enabled = false;
            return;
        }

        archerLayer = animator.GetLayerIndex("ArcherLayer");

        bool startWithBow = playerBow.enabled && !playerCombat.enabled;
        SetActiveEquipment(startWithBow);
    }

    private void Update()
    {
        if (GameManager.IsPaused || GameManager.IsTransitioningScene)
        {
            return;
        }

        if (playerCombat != null && playerBow != null && Input.GetButtonDown("ToggleChange"))
        {
            SetActiveEquipment(playerCombat.enabled);
        }
    }

    private void SetActiveEquipment(bool useBow)
    {
        if (useBow && playerCombat.IsAttacking)
        {
            playerCombat.FinishAttack();
        }

        playerCombat.enabled = !useBow;
        playerBow.enabled = useBow;

        // ArcherLayer 与 WarriorLayer 共用状态机，权重决定使用哪套动画。
        if (archerLayer >= 0)
        {
            animator.SetLayerWeight(archerLayer, useBow ? 1f : 0f);
        }

        if (useBow)
        {
            animator.Play("WarriorLayer.Idle", 0, 0f);
        }
    }
}
