using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(SpriteRenderer), typeof(Animator))]
public class EnemyMovement : MonoBehaviour
{
    [Header("Public Variables")]
    public float speed;
    public float PlayerDetectRange = 4f;
    public float AttackRange = 2f;
    public float AttackCooldown = 1f;

    [Header("Private Inspector Variables")]
    [SerializeField] private Transform detectionPoint;
    [SerializeField] private LayerMask playerLayer;

    #region Private Runtime Variables

    public enum EnemyState
    {
        Idle,
        Chasing,
        Attacking,
        Knockback
    }

    private static readonly int IsIdle = Animator.StringToHash("isIdle");
    private static readonly int IsChasing = Animator.StringToHash("isChasing");
    private static readonly int IsAttacking = Animator.StringToHash("isAttacking");
    private static readonly int AttackingAnimation = Animator.StringToHash("Attacking");
    private Rigidbody2D rb;
    private Animator animator;
    private Transform player;
    private EnemyState enemystate;
    private float nextAttackTime;
    private bool playerDetected;

    #endregion

    private void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        if (detectionPoint == null)
        {
            detectionPoint = transform;
        }
        ChangeState(EnemyState.Idle);
    }

    private void Update()
    {
        if (enemystate == EnemyState.Knockback)
        {
            return;
        }

        CheckForPlayer();
        if (enemystate == EnemyState.Chasing)
        {
            Chase();
        }
        else if (enemystate == EnemyState.Attacking)
        {
            Attack();
        }
    }

    private void CheckForPlayer()
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(detectionPoint.position, PlayerDetectRange, playerLayer);
        EnemyState nextState = EnemyState.Idle;

        playerDetected = hits.Length > 0;
        if (playerDetected)
        {
            player = hits[0].transform;
        }

        // Keep the attack state and its Animator parameters until the attack clip finishes.
        if (enemystate == EnemyState.Attacking)
        {
            return;
        }

        if (playerDetected)
        {
            float distance = Vector2.Distance(player.position, transform.position);
            if (distance >= AttackRange)
            {
                nextState = EnemyState.Chasing;
            }
            else if (Time.time >= nextAttackTime)
            {
                nextState = EnemyState.Attacking;
            }
        }

        if (nextState != enemystate)
        {
            ChangeState(nextState);
        }
    }

    private void Chase()
    {
        Vector2 direction = player.position - transform.position;
        Flip(direction.x);
        rb.velocity = direction.normalized * speed;
    }

    private void Attack()
    {
        rb.velocity = Vector2.zero;

        if (animator.IsInTransition(0))
        {
            return;
        }

        AnimatorStateInfo animationState = animator.GetCurrentAnimatorStateInfo(0);
        if (animationState.shortNameHash != AttackingAnimation || animationState.normalizedTime < 1f)
        {
            return;
        }

        nextAttackTime = Time.time + AttackCooldown;

        EnemyState nextState = EnemyState.Idle;
        if (playerDetected && Vector2.Distance(player.position, transform.position) >= AttackRange)
        {
            nextState = EnemyState.Chasing;
        }

        ChangeState(nextState);
    }

    private void Flip(float directionX)
    {
        Vector3 scale = transform.localScale;
        if (directionX == 0f || Mathf.Sign(scale.x) == Mathf.Sign(directionX))
        {
            return;
        }
        scale.x = Mathf.Abs(scale.x) * Mathf.Sign(directionX);
        transform.localScale = scale;
    }

    public void ChangeState(EnemyState nextState)
    {
        enemystate = nextState;
        if (enemystate != EnemyState.Chasing && enemystate != EnemyState.Knockback)
        {
            rb.velocity = Vector2.zero;
        }

        animator.SetBool(IsIdle, enemystate == EnemyState.Idle || enemystate == EnemyState.Knockback);
        animator.SetBool(IsChasing, enemystate == EnemyState.Chasing);
        animator.SetBool(IsAttacking, enemystate == EnemyState.Attacking);
    }

    private void OnDrawGizmosSelected()
    {
        if (detectionPoint == null)
        {
            return;
        }

        Color previousColor = Gizmos.color;
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(detectionPoint.position, PlayerDetectRange);
        Gizmos.color = previousColor;
    }
}
