using System.Collections;
using UnityEngine;

/// <summary>
/// 控制 NPC 按预设巡逻点循环巡逻：
///   1. 使用 Rigidbody2D 朝当前目标巡逻点移动并播放 Walk 动画
///   2. 根据水平移动方向自动翻转子物体 Sprite 的左右朝向
///   3. 到达巡逻点后停下并播放 Idle 动画，等待 pauseDuration 后切换至下一个巡逻点
/// </summary>
public class NPC_Patrol : NPCStateBehaviour
{
    [Header("巡逻点设置")]
    [Tooltip("按顺序循环移动的世界坐标巡逻点")]
    public Vector2[] patrolPoints;

    [Header("移动参数")]
    [Min(0f)] public float speed = 2f;
    [Min(0f)] public float pauseDuration = 1.5f;
    [Min(0.01f)] public float arrivalThreshold = 0.1f;

    private int currentPatrolIndex;
    private Vector2 target;
    private bool isPaused;
    private bool reachedSinglePoint;
    private Coroutine pauseRoutine;

    public int CurrentPatrolIndex => currentPatrolIndex;
    public Vector2 CurrentTarget => target;
    public bool IsPaused => isPaused;

    private void OnEnable()
    {
        if (rb != null)
        {
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        }

        StopPauseRoutine();
        isPaused = false;
        reachedSinglePoint = false;
        ResetAnimationStateCache();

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
        ResetAnimationStateCache();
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

    private void StopPauseRoutine()
    {
        if (pauseRoutine != null)
        {
            StopCoroutine(pauseRoutine);
            pauseRoutine = null;
        }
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
