using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// 管理玩家弓箭输入、发射点、射击方向和箭矢命中伤害。
/// </summary>
[RequireComponent(typeof(Animator))]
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

    private static readonly int AimXHash = Animator.StringToHash("aimX");
    private static readonly int AimYHash = Animator.StringToHash("aimY");
    private static readonly int IsShootingHash = Animator.StringToHash("isShooting");
    private static readonly int ShootingStateHash = Animator.StringToHash("WarriorLayer.Shooting");
    private static readonly int IdleStateHash = Animator.StringToHash("WarriorLayer.Idle");

    private Animator animator;
    private PlayerMovement playerMovement;
    private float nextShootTime;
    private Vector2 pendingWorldShootDirection;
    private bool hasPendingArrow;
    private bool isShooting;

    public bool IsShooting => isShooting;
    private bool InShootingState => animator.GetCurrentAnimatorStateInfo(0).fullPathHash == ShootingStateHash;

    private void Awake()
    {
        animator = GetComponent<Animator>();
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
        if (isShooting && InShootingState)
        {
            // 保留内部射击状态来锁定移动，同时让 Animator 在动画结束时退出。
            if (animator.GetBool(IsShootingHash))
            {
                animator.SetBool(IsShootingHash, false);
            }

            AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
            if (state.normalizedTime >= 1f && !animator.IsInTransition(0))
            {
                FinishShooting();
            }
        }
        else if (isShooting && !animator.GetBool(IsShootingHash) &&
                 !animator.IsInTransition(0) && !InShootingState)
        {
            // 防止动画资源没有 Animation Event 时一直锁住玩家。
            FinishShooting();
        }

        if (GameManager.IsPaused ||
            GameManager.IsTransitioningScene ||
            isShooting ||
            (playerMovement != null && playerMovement.IsKnockback) ||
            !Input.GetButtonDown("Shoot"))
        {
            return;
        }

        if (Time.time < nextShootTime || arrowPrefab == null || shootPoint == null)
        {
            return;
        }

        BeginShooting();
        nextShootTime = Time.time + shootCooldown;
    }

    private void BeginShooting()
    {
        Vector2 shootDirection = GetShootDirection();
        pendingWorldShootDirection = transform.TransformDirection(shootDirection).normalized;
        hasPendingArrow = true;
        isShooting = true;
        PlayShootAnimation(shootDirection);
    }

    /// <summary>由射击动画倒数第二帧的 Animation Event 调用。</summary>
    public void FireArrow()
    {
        if (!isShooting || !hasPendingArrow || arrowPrefab == null || shootPoint == null)
        {
            return;
        }

        float angle = Mathf.Atan2(
            pendingWorldShootDirection.y,
            pendingWorldShootDirection.x) * Mathf.Rad2Deg;
        Quaternion rotation = Quaternion.Euler(0f, 0f, angle);
        Arrow arrow = Instantiate(arrowPrefab, shootPoint.position, rotation);
        arrow.Launch(pendingWorldShootDirection, this);
        hasPendingArrow = false;
    }

    /// <summary>由射击动画最后一帧的 Animation Event 调用。</summary>
    public void FinishShooting()
    {
        isShooting = false;
        hasPendingArrow = false;
        if (animator != null)
        {
            animator.SetBool(IsShootingHash, false);
        }
    }

    private void PlayShootAnimation(Vector2 direction)
    {
        // 左向射击复用右向动画，PlayerMovement 负责翻转贴图。
        animator.SetFloat(AimXHash, Mathf.Abs(direction.x));
        animator.SetFloat(AimYHash, direction.y);
        animator.SetBool(IsShootingHash, true);

        if (InShootingState)
        {
            animator.Play(ShootingStateHash, 0, 0f);
        }
    }

    private void OnDisable()
    {
        isShooting = false;
        hasPendingArrow = false;

        if (animator == null || !animator.isActiveAndEnabled || !animator.isInitialized)
        {
            return;
        }

        animator.SetBool(IsShootingHash, false);
        if (InShootingState)
        {
            animator.Play(IdleStateHash, 0, 0f);
        }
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
