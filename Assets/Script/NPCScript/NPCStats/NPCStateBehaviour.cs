using UnityEngine;

/// <summary>
/// NPC 状态组件公共基类（NPCStateBehaviour）：
///   统一封装 NPC_Patrol、NPC_Wander、NPC_Talk 共享的刚体初始化、子物体 Sprite/Animator 缓存、
///   停止移动、水平朝向翻转与动画去重播放逻辑，消除各状态脚本间的重复代码。
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public abstract class NPCStateBehaviour : MonoBehaviour
{
    protected const string IdleAnimationState = "Idle";
    protected const string WalkAnimationState = "Walk";

    protected Rigidbody2D rb;
    protected Animator anim;
    protected SpriteRenderer spriteRenderer;

    private string currentAnimState;

    protected virtual void Awake()
    {
        CacheCommonComponents();
    }

    protected void CacheCommonComponents()
    {
        rb = GetComponent<Rigidbody2D>();
        Transform spriteTransform = transform.Find("Sprite");
        anim = spriteTransform != null
            ? spriteTransform.GetComponent<Animator>()
            : GetComponentInChildren<Animator>();
        spriteRenderer = spriteTransform != null
            ? spriteTransform.GetComponent<SpriteRenderer>()
            : GetComponentInChildren<SpriteRenderer>();

        if (rb != null)
        {
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
        }
    }

    protected void StopMovement()
    {
        if (rb != null)
        {
            rb.velocity = Vector2.zero;
            rb.angularVelocity = 0f;
        }
    }

    protected void UpdateFacing(float directionX)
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

    protected void PlayAnimation(string stateName, bool forceReplay = false)
    {
        if (anim == null || string.IsNullOrEmpty(stateName))
        {
            return;
        }

        if (!forceReplay &&
            currentAnimState == stateName &&
            anim.GetCurrentAnimatorStateInfo(0).IsName(stateName))
        {
            return;
        }

        anim.Play(stateName);
        currentAnimState = stateName;
    }

    protected void ResetAnimationStateCache()
    {
        currentAnimState = null;
    }
}
