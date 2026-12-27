using System.Collections;
using UnityEngine;

/// <summary>
/// 控制 NPC 在指定范围（矩形或圆形）内自由随机漫游：
///   1. 在设定的矩形或圆形区域内随机选取目标点，通过 Rigidbody2D 移动并播放 Walk 动画
///   2. 根据水平移动方向自动翻转子物体 Sprite 的左右朝向
///   3. 到达目标点或碰到障碍物后停顿并播放 Idle 动画，随后重新选取新的随机目标点
///   4. 在 Scene 视图中绘制矩形或圆形 Gizmo 表示漫游范围
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class NPC_Wander : MonoBehaviour
{
    public enum WanderAreaShape
    {
        Rectangle,
        Circle
    }

    private const string IdleAnimationState = "Idle";
    private const string WalkAnimationState = "Walk";
    private const int CircleGizmoSegments = 48;

    [Header("漫游范围设置")]
    [Tooltip("选择矩形或圆形作为漫游范围")]
    public WanderAreaShape areaShape = WanderAreaShape.Rectangle;
    [Tooltip("漫游区域中心相对初始位置的偏移")]
    public Vector2 areaOffset = Vector2.zero;
    [Tooltip("矩形漫游范围的宽与高")]
    public Vector2 rectangleSize = new Vector2(6f, 4f);
    [Tooltip("圆形漫游范围的半径")]
    [Min(0.1f)] public float circleRadius = 3f;

    [Header("移动参数")]
    [Min(0f)] public float speed = 2f;
    [Min(0f)] public float pauseDuration = 1.5f;
    [Min(0.01f)] public float arrivalThreshold = 0.1f;
    [Tooltip("尽量避免选取过近的目标点")]
    [Min(0f)] public float minMoveDistance = 0.75f;

    [Header("范围显示")]
    [Tooltip("勾选后即使未选中 NPC 也会在 Scene 视图持续显示漫游范围")]
    public bool alwaysDrawGizmos = false;
    public Color gizmoColor = new Color(0.2f, 0.9f, 0.4f, 0.95f);

    private Rigidbody2D rb;
    private Animator anim;
    private SpriteRenderer spriteRenderer;

    private Vector2 originPosition;
    private bool hasOrigin;
    private Vector2 target;
    private bool isPaused;
    private string currentAnimState;
    private Coroutine pauseRoutine;

    public Vector2 AreaCenter => hasOrigin ? originPosition : (Vector2)transform.position + areaOffset;
    public Vector2 CurrentTarget => target;
    public bool IsPaused => isPaused;

    private void OnValidate()
    {
        rectangleSize.x = Mathf.Max(0.1f, rectangleSize.x);
        rectangleSize.y = Mathf.Max(0.1f, rectangleSize.y);
        circleRadius = Mathf.Max(0.1f, circleRadius);
    }

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        Transform spriteTransform = transform.Find("Sprite");
        anim = spriteTransform != null ? spriteTransform.GetComponent<Animator>() : GetComponentInChildren<Animator>();
        spriteRenderer = spriteTransform != null ? spriteTransform.GetComponent<SpriteRenderer>() : GetComponentInChildren<SpriteRenderer>();

        originPosition = (Vector2)transform.position + areaOffset;
        hasOrigin = true;

        if (rb != null)
        {
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
        }
    }

    private void OnEnable()
    {
        if (!hasOrigin)
        {
            originPosition = (Vector2)transform.position + areaOffset;
            hasOrigin = true;
        }

        if (rb != null)
        {
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        }

        StopPauseRoutine();
        isPaused = false;
        currentAnimState = null;
        target = GetRandomTarget();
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
        if (rb == null || isPaused)
        {
            StopMovement();
            return;
        }

        Vector2 toTarget = target - rb.position;
        float distance = toTarget.magnitude;
        float effectiveThreshold = Mathf.Max(arrivalThreshold, speed * Time.fixedDeltaTime);

        if (distance <= effectiveThreshold)
        {
            StartPauseAndPickNext();
            return;
        }

        Vector2 direction = toTarget / distance;
        UpdateFacing(direction.x);
        rb.velocity = direction * speed;
        PlayAnimation(WalkAnimationState);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (!enabled || isPaused)
        {
            return;
        }

        StartPauseAndPickNext();
    }

    private void StartPauseAndPickNext()
    {
        if (pauseRoutine != null)
        {
            return;
        }

        pauseRoutine = StartCoroutine(PauseAndPickNewTarget());
    }

    private IEnumerator PauseAndPickNewTarget()
    {
        isPaused = true;
        StopMovement();
        PlayAnimation(IdleAnimationState);

        if (pauseDuration > 0f)
        {
            yield return new WaitForSeconds(pauseDuration);
        }

        target = GetRandomTarget();
        isPaused = false;
        pauseRoutine = null;
        PlayAnimation(WalkAnimationState);
    }

    public Vector2 GetRandomTarget()
    {
        Vector2 center = AreaCenter;
        Vector2 currentPos = rb != null ? rb.position : (Vector2)transform.position;
        Vector2 bestCandidate = center;
        float bestDistance = -1f;

        const int maxAttempts = 8;
        for (int attempt = 0; attempt < maxAttempts; attempt++)
        {
            Vector2 candidate;
            if (areaShape == WanderAreaShape.Circle)
            {
                candidate = center + Random.insideUnitCircle * circleRadius;
            }
            else
            {
                float halfWidth = rectangleSize.x * 0.5f;
                float halfHeight = rectangleSize.y * 0.5f;
                candidate = new Vector2(
                    Random.Range(center.x - halfWidth, center.x + halfWidth),
                    Random.Range(center.y - halfHeight, center.y + halfHeight));
            }

            float dist = Vector2.Distance(currentPos, candidate);
            if (dist >= minMoveDistance)
            {
                return candidate;
            }

            if (dist > bestDistance)
            {
                bestDistance = dist;
                bestCandidate = candidate;
            }
        }

        return bestCandidate;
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

    private void OnDrawGizmos()
    {
        if (alwaysDrawGizmos)
        {
            DrawWanderAreaGizmos();
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (!alwaysDrawGizmos)
        {
            DrawWanderAreaGizmos();
        }
    }

    private void DrawWanderAreaGizmos()
    {
        Color previousColor = Gizmos.color;
        Vector2 center2D = Application.isPlaying && hasOrigin
            ? originPosition
            : (Vector2)transform.position + areaOffset;
        Vector3 center3D = new Vector3(center2D.x, center2D.y, transform.position.z);

        Gizmos.color = enabled ? gizmoColor : new Color(gizmoColor.r, gizmoColor.g, gizmoColor.b, 0.35f);

        if (areaShape == WanderAreaShape.Circle)
        {
            DrawWireCircle2D(center3D, circleRadius);
        }
        else
        {
            Gizmos.DrawWireCube(center3D, new Vector3(rectangleSize.x, rectangleSize.y, 0f));
        }

        if (Application.isPlaying && enabled)
        {
            Vector3 target3D = new Vector3(target.x, target.y, transform.position.z);
            Gizmos.color = Color.yellow;
            Gizmos.DrawSphere(target3D, 0.14f);
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(transform.position, target3D);
        }

        Gizmos.color = previousColor;
    }

    private static void DrawWireCircle2D(Vector3 center, float radius)
    {
        float step = Mathf.PI * 2f / CircleGizmoSegments;
        Vector3 prevPoint = center + new Vector3(radius, 0f, 0f);

        for (int i = 1; i <= CircleGizmoSegments; i++)
        {
            float angle = i * step;
            Vector3 nextPoint = center + new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0f);
            Gizmos.DrawLine(prevPoint, nextPoint);
            prevPoint = nextPoint;
        }
    }
}
