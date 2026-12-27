using System.Collections;
using UnityEngine;

/// <summary>
/// 控制 NPC 按预设巡逻点循环巡逻：
///   1. 使用 Rigidbody2D 朝当前目标巡逻点移动并播放 Walk 动画
///   2. 根据水平移动方向自动翻转子物体 Sprite 的左右朝向
///   3. 到达巡逻点后停下并播放 Idle 动画，等待 pauseDuration 后切换至下一个巡逻点
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class NPC_Patrol : MonoBehaviour
{
    private const string IdleAnimationState = "Idle";
    private const string WalkAnimationState = "Walk";

    [Header("巡逻点设置")]
    [Tooltip("按顺序循环移动的世界坐标巡逻点")]
    public Vector2[] patrolPoints;

    [Header("移动参数")]
    [Min(0f)] public float speed = 2f;
    [Min(0f)] public float pauseDuration = 1.5f;
    [Min(0.01f)] public float arrivalThreshold = 0.1f;

    private Rigidbody2D rb;
    private Animator anim;
    private SpriteRenderer spriteRenderer;

    private int currentPatrolIndex;
    private Vector2 target;
    private bool isPaused;
    private bool reachedSinglePoint;
    private string currentAnimState;
    private Coroutine pauseRoutine;

    public int CurrentPatrolIndex => currentPatrolIndex;
    public Vector2 CurrentTarget => target;
    public bool IsPaused => isPaused;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        Transform spriteTransform = transform.Find("Sprite");
        anim = spriteTransform != null ? spriteTransform.GetComponent<Animator>() : GetComponentInChildren<Animator>();
        spriteRenderer = spriteTransform != null ? spriteTransform.GetComponent<SpriteRenderer>() : GetComponentInChildren<SpriteRenderer>();

        if (rb != null)
        {
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
        }
    }

    private void OnEnable()
    {
        if (rb != null)
        {
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        }

        StopPauseRoutine();
        isPaused = false;
        reachedSinglePoint = false;
        currentAnimState = null;

        if (!HasValidPatrolPoints())
        {
            StopMovement();
            PlayAnimation(IdleAnimationState);
            return;
        }

        currentPatrolIndex = Mathf.Clamp(currentPatrolIndex, 0, patrolPoints.Length - 1);
        target = patrolPoints[currentPatrolIndex];
        PlayAnimation(WalkAnimationState);
    }

    private void OnDisable()
    {
        StopPauseRoutine();
        isPaused = false;
        currentAnimState = null;
        StopMovement();
    }

    private void FixedUpdate()
    {
        if (rb == null || isPaused || reachedSinglePoint || !HasValidPatrolPoints())
        {
            StopMovement();
            return;
        }

        Vector2 toTarget = target - rb.position;
        float distance = toTarget.magnitude;
        float effectiveThreshold = Mathf.Max(arrivalThreshold, speed * Time.fixedDeltaTime);

        if (distance <= effectiveThreshold)
        {
            StopMovement();

            if (patrolPoints.Length == 1)
            {
                reachedSinglePoint = true;
                PlayAnimation(IdleAnimationState);
                return;
            }

            pauseRoutine = StartCoroutine(SetPatrolPoint());
            return;
        }

        Vector2 direction = toTarget / distance;
        UpdateFacing(direction.x);
        rb.velocity = direction * speed;
        PlayAnimation(WalkAnimationState);
    }

    private IEnumerator SetPatrolPoint()
    {
        isPaused = true;
        StopMovement();
        PlayAnimation(IdleAnimationState);

        if (pauseDuration > 0f)
        {
            yield return new WaitForSeconds(pauseDuration);
        }

        if (HasValidPatrolPoints())
        {
            currentPatrolIndex = (currentPatrolIndex + 1) % patrolPoints.Length;
            target = patrolPoints[currentPatrolIndex];
        }

        isPaused = false;
        pauseRoutine = null;
        PlayAnimation(WalkAnimationState);
    }

    private bool HasValidPatrolPoints()
    {
        return patrolPoints != null && patrolPoints.Length > 0;
    }

    private void StopMovement()
    {
        if (rb != null)
        {
            rb.velocity = Vector2.zero;
        }
    }

    private void StopPauseRoutine()
    {
        if (pauseRoutine != null)
        {
            StopCoroutine(pauseRoutine);
            pauseRoutine = null;
        }
    }

    private void UpdateFacing(float directionX)
    {
        if (Mathf.Abs(directionX) < 0.01f)
        {
            return;
        }

        if (spriteRenderer != null)
        {
            spriteRenderer.flipX = directionX < 0f;
            return;
        }

        Vector3 scale = transform.localScale;
        scale.x = Mathf.Abs(scale.x) * (directionX < 0f ? -1f : 1f);
        transform.localScale = scale;
    }

    private void PlayAnimation(string stateName)
    {
        if (anim == null)
        {
            return;
        }

        if (currentAnimState == stateName && anim.GetCurrentAnimatorStateInfo(0).IsName(stateName))
        {
            return;
        }

        anim.Play(stateName);
        currentAnimState = stateName;
    }

    private void OnDrawGizmosSelected()
    {
        if (!HasValidPatrolPoints())
        {
            return;
        }

        Color previousColor = Gizmos.color;

        for (int i = 0; i < patrolPoints.Length; i++)
        {
            Vector3 point = new Vector3(patrolPoints[i].x, patrolPoints[i].y, transform.position.z);
            Gizmos.color = Color.yellow;
            Gizmos.DrawSphere(point, 0.18f);

            if (patrolPoints.Length > 1)
            {
                Vector2 next = patrolPoints[(i + 1) % patrolPoints.Length];
                Vector3 nextPoint = new Vector3(next.x, next.y, transform.position.z);
                Gizmos.color = Color.cyan;
                Gizmos.DrawLine(point, nextPoint);
            }
        }

        Gizmos.color = previousColor;
    }
}
