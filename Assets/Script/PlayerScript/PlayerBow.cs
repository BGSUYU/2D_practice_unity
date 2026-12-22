using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// 管理玩家弓箭输入、发射点、射击方向和箭矢命中伤害。
/// </summary>
public class PlayerBow : MonoBehaviour
{
    [Header("Arrow")]
    [SerializeField] private Arrow arrowPrefab;
    [FormerlySerializedAs("attackPoint")]
    [SerializeField] private Transform shootPoint;
    [SerializeField, Min(0f)] private float shootCooldown = 0.5f;
    [SerializeField, Min(0)] private int damage = 1;
    [SerializeField] private LayerMask enemyLayer;
    [SerializeField] private LayerMask obstacleLayer;

    private PlayerMovement playerMovement;
    private float nextShootTime;

    private void Awake()
    {
        playerMovement = GetComponent<PlayerMovement>();

        if (enemyLayer.value == 0)
        {
            enemyLayer = LayerMask.GetMask("Enemy");
        }

        if (obstacleLayer.value == 0)
        {
            obstacleLayer = LayerMask.GetMask("Obstacle");
        }

    }

    private void Update()
    {
        if (Time.timeScale == 0f ||
            (playerMovement != null && playerMovement.IsKnockback) ||
            !Input.GetButtonDown("Shoot"))
        {
            return;
        }

        if (Time.time < nextShootTime || arrowPrefab == null || shootPoint == null)
        {
            return;
        }

        ShootArrow();
        nextShootTime = Time.time + shootCooldown;
    }

    private void ShootArrow()
    {
        Vector2 shootDirection = GetShootDirection();
        Vector2 worldShootDirection = transform.TransformDirection(shootDirection).normalized;

        float angle = Mathf.Atan2(worldShootDirection.y, worldShootDirection.x) * Mathf.Rad2Deg;
        Quaternion rotation = Quaternion.Euler(0f, 0f, angle);
        Arrow arrow = Instantiate(arrowPrefab, shootPoint.position, rotation);
        arrow.Launch(worldShootDirection, this);
    }

    private Vector2 GetShootDirection()
    {
        Vector2 inputDirection = new Vector2(
            Input.GetAxis("Horizontal"),
            Input.GetAxis("Vertical"));

        if (inputDirection.sqrMagnitude >= 0.0001f)
        {
            return inputDirection.normalized;
        }

        Vector2 lastMoveDirection = playerMovement != null
            ? playerMovement.MoveDirection
            : Vector2.right;
        return lastMoveDirection.sqrMagnitude >= 0.0001f
            ? lastMoveDirection.normalized
            : Vector2.right;
    }

    public bool CanArrowHit(Collider2D hitCollider, Transform arrowTransform)
    {
        if (hitCollider == null || arrowTransform == null)
        {
            return false;
        }

        Transform hitTransform = hitCollider.transform;
        if (hitTransform == transform || hitTransform.IsChildOf(transform))
        {
            return false;
        }

        return IsInLayerHierarchy(hitTransform, enemyLayer) ||
               IsInLayerHierarchy(hitTransform, obstacleLayer);
    }

    public void DealArrowDamage(Collider2D hitCollider, Transform arrowTransform)
    {
        if (hitCollider == null || arrowTransform == null)
        {
            return;
        }

        EnemyHealth enemyHealth = hitCollider.GetComponentInParent<EnemyHealth>();
        if (enemyHealth == null || !IsInLayerHierarchy(enemyHealth.transform, enemyLayer))
        {
            return;
        }

        EnemyKnockback enemyKnockback = enemyHealth.GetComponent<EnemyKnockback>();
        if (enemyKnockback != null)
        {
            enemyKnockback.ApplyKnockback(arrowTransform);
        }

        enemyHealth.ChangeHealth(-damage);
    }

    private static bool IsInLayerHierarchy(Transform target, LayerMask layers)
    {
        while (target != null)
        {
            if ((layers.value & (1 << target.gameObject.layer)) != 0)
            {
                return true;
            }

            target = target.parent;
        }

        return false;
    }
}
