using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// NPC 状态管理器（Manager）：
///   统一管理 NPC 的 Patrol（巡逻）、Wander（漫游）、Talk（交互等待/对话）与 Idle（待机）状态。
///   当玩家进入触发范围时自动切换为 Talk 状态并停下等待交互；离开范围/退出对话后经冷却时间再恢复默认移动状态。
/// </summary>
[DefaultExecutionOrder(-10)]
public class NPC : MonoBehaviour
{
    public enum NPCState
    {
        Default,
        Idle,
        Patrol,
        Wander,
        Talk
    }

    private const string IdleAnimationState = "Idle";

    [Header("状态配置")]
    [Tooltip("默认行为状态（玩家离开交互范围后会自动恢复到此状态）")]
    public NPCState defaultState = NPCState.Wander;
    [Tooltip("当前激活状态")]
    public NPCState currentState = NPCState.Wander;

    [Header("状态组件")]
    public NPC_Patrol patrol;
    public NPC_Wander wander;
    public NPC_Talk talk;

    [Header("交互检测")]
    public string playerTag = "Player";

    [Header("对话后移动冷却")]
    [Tooltip("角色退出对话或离开交互范围后，NPC 等待该时长（秒）再继续移动")]
    [Min(0f)] public float postDialogueMoveCooldown = 0.5f;

    public event Action<NPCState, NPCState> OnStateChanged;

    private Rigidbody2D rb;
    private Animator anim;
    private bool playerInRange;
    private Coroutine resumeMoveCooldownRoutine;

    public bool IsPlayerInRange => playerInRange;
    public bool IsMoveCooldownActive => resumeMoveCooldownRoutine != null;

    private void Reset()
    {
        CacheComponents();
    }

    private void Awake()
    {
        CacheComponents();
    }

    private void Start()
    {
        SwitchState(ResolveDefaultState());
    }

    private void OnDisable()
    {
        StopResumeMoveCooldown();
    }

    private void FixedUpdate()
    {
        // 退出对话后的冷却待机期间保持零速，避免无阻力滑行（保留可被推动的物理效果）
        if (resumeMoveCooldownRoutine != null && currentState == NPCState.Idle && rb != null)
        {
            rb.velocity = Vector2.zero;
        }
    }

    private void CacheComponents()
    {
        if (patrol == null) patrol = GetComponent<NPC_Patrol>();
        if (wander == null) wander = GetComponent<NPC_Wander>();
        if (talk == null) talk = GetComponent<NPC_Talk>();
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        if (anim == null)
        {
            Transform spriteTransform = transform.Find("Sprite");
            anim = spriteTransform != null ? spriteTransform.GetComponent<Animator>() : GetComponentInChildren<Animator>();
        }
    }

    public void SwitchState(NPCState newState)
    {
        StopResumeMoveCooldown();

        NPCState resolvedState = newState == NPCState.Default
            ? ResolveDefaultState()
            : newState;

        // 如果目标状态缺少对应组件，则安全回退到 Idle
        if ((resolvedState == NPCState.Patrol && patrol == null) ||
            (resolvedState == NPCState.Wander && wander == null) ||
            (resolvedState == NPCState.Talk && talk == null))
        {
            resolvedState = NPCState.Idle;
        }

        NPCState previousState = currentState;
        currentState = resolvedState;

        // 先禁用非目标状态，再启用目标状态，避免旧状态的 OnDisable 覆盖新状态的动画或速度
        if (patrol != null && resolvedState != NPCState.Patrol) patrol.enabled = false;
        if (wander != null && resolvedState != NPCState.Wander) wander.enabled = false;
        if (talk != null && resolvedState != NPCState.Talk) talk.enabled = false;

        if (patrol != null && resolvedState == NPCState.Patrol) patrol.enabled = true;
        if (wander != null && resolvedState == NPCState.Wander) wander.enabled = true;
        if (talk != null && resolvedState == NPCState.Talk) talk.enabled = true;

        if (resolvedState == NPCState.Idle)
        {
            if (rb != null)
            {
                rb.velocity = Vector2.zero;
            }

            if (anim != null)
            {
                anim.Play(IdleAnimationState);
            }
        }

        if (previousState != resolvedState)
        {
            OnStateChanged?.Invoke(previousState, resolvedState);
        }
    }

    public void SwitchToDefaultState()
    {
        SwitchState(ResolveDefaultState());
    }

    public void ResumeDefaultStateWithCooldown()
    {
        NPCState targetState = ResolveDefaultState();
        if (postDialogueMoveCooldown <= 0f || targetState == NPCState.Idle || !isActiveAndEnabled)
        {
            SwitchState(targetState);
            return;
        }

        // 先切换至 Idle（立即结束 Talk 并隐藏提示/关闭对话），冷却结束后再恢复漫游或巡逻
        SwitchState(NPCState.Idle);
        resumeMoveCooldownRoutine = StartCoroutine(ResumeMoveAfterCooldownRoutine(targetState));
    }

    private IEnumerator ResumeMoveAfterCooldownRoutine(NPCState targetState)
    {
        yield return new WaitForSeconds(postDialogueMoveCooldown);
        resumeMoveCooldownRoutine = null;

        if (!playerInRange && currentState == NPCState.Idle)
        {
            SwitchState(targetState);
        }
    }

    private void StopResumeMoveCooldown()
    {
        if (resumeMoveCooldownRoutine != null)
        {
            StopCoroutine(resumeMoveCooldownRoutine);
            resumeMoveCooldownRoutine = null;
        }
    }

    private NPCState ResolveDefaultState()
    {
        if (defaultState == NPCState.Patrol && patrol != null) return NPCState.Patrol;
        if (defaultState == NPCState.Wander && wander != null) return NPCState.Wander;
        if (defaultState == NPCState.Idle) return NPCState.Idle;

        if (wander != null) return NPCState.Wander;
        if (patrol != null) return NPCState.Patrol;
        return NPCState.Idle;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision == null || !collision.CompareTag(playerTag))
        {
            return;
        }

        playerInRange = true;
        if (talk != null)
        {
            talk.SetInteractTarget(collision.transform);
        }

        SwitchState(NPCState.Talk);
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision == null || !collision.CompareTag(playerTag))
        {
            return;
        }

        playerInRange = false;
        if (talk != null)
        {
            talk.ClearInteractTarget();
        }

        ResumeDefaultStateWithCooldown();
    }
}
