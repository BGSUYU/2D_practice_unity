using UnityEngine;

public class EnemyCombat : MonoBehaviour
{
    [Header("Public Variables")]
    public Transform AttackPoint;
    public float WeaponRange;
    public LayerMask PlayerLayer;
    public int damage = 1;
    public float knockbackForce = 5f;

    #region Public Methods

    public void Attack()
    {
        if (AttackPoint == null)
        {
            return;
        }

        Collider2D[] hits = Physics2D.OverlapCircleAll(AttackPoint.position, WeaponRange, PlayerLayer);
        foreach (Collider2D hit in hits)
        {
            PlayerHealth playerHealth = hit.GetComponentInParent<PlayerHealth>();
            if (playerHealth == null || !playerHealth.CompareTag("Player"))
            {
                continue;
            }

            playerHealth.ChangeHealth(-damage);

            PlayerMovement playerMovement = hit.GetComponent<PlayerMovement>();
            if (playerMovement != null && playerMovement.isActiveAndEnabled)
            {
                playerMovement.Knockback(transform, knockbackForce);
            }

            break;
        }
    }

    #endregion

    private void OnDrawGizmosSelected()
    {
        if (AttackPoint == null)
        {
            return;
        }

        Color previousColor = Gizmos.color;
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(AttackPoint.position, WeaponRange);
        Gizmos.color = previousColor;
    }
}
