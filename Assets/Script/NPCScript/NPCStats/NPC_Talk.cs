using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// NPC 对话/交互等待状态：
///   1. 启用时立即停止 NPC 移动并播放 Idle 动画，朝向玩家等待交互
///   2. 玩家按下交互键（默认 InputManager 中的 Interact / E 键）时触发交互事件
///   3. 禁用时自动隐藏交互提示并重置对话状态，供 NPC 状态管理器切回巡逻或漫游
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class NPC_Talk : MonoBehaviour
{
    private const string IdleAnimationState = "Idle";
    private const string PlayerInRangeParam = "playerInRange";

    [Header("对话数据")]
    [Tooltip("默认/保底对话（当 conversations 为空或均未满足条件时使用）")]
    public DialogueSOs dialogueSO;
    [Tooltip("条件对话列表（按阶段顺序排列，优先触发最后一个满足条件的对话）")]
    public List<DialogueSOs> conversations = new List<DialogueSOs>();

    [Header("交互设置")]
    [Tooltip("Input Manager 中的交互按键名称（与 ShopKeeper 一致，默认为 Interact / E）")]
    public string interactButtonName = "Interact";
    [Tooltip("等待交互与对话期间是否自动面向玩家")]
    public bool facePlayerWhileTalking = true;
    [Tooltip("处于对话状态（等待交互及对话中）时冻结 NPC 物理位置，防止被玩家推动")]
    public bool preventPushWhileTalking = true;

    [Header("交互提示（可选）")]
    public Animator interactAnim;
    public GameObject interactPromptObject;

    [Header("交互事件")]
    public UnityEvent onInteract;

    public event Action<NPC_Talk> OnInteractRequested;

    private Rigidbody2D rb;
    private Animator anim;
    private SpriteRenderer spriteRenderer;
    private NPC npcManager;
    private Transform playerTarget;
    private bool isTalking;
    private RigidbodyConstraints2D savedConstraints = RigidbodyConstraints2D.FreezeRotation;
    private bool isPositionLocked;

    public bool IsTalking => isTalking;
    public Transform PlayerTarget => playerTarget;
    public bool CanInteractNow
    {
        get
        {
            if (!isActiveAndEnabled)
            {
                return false;
            }

            if (npcManager != null)
            {
                return npcManager.IsPlayerInRange && npcManager.currentState == NPC.NPCState.Talk;
            }

            return playerTarget != null;
        }
    }

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        npcManager = GetComponent<NPC>();
        Transform spriteTransform = transform.Find("Sprite");
        anim = spriteTransform != null ? spriteTransform.GetComponent<Animator>() : GetComponentInChildren<Animator>();
        spriteRenderer = spriteTransform != null ? spriteTransform.GetComponent<SpriteRenderer>() : GetComponentInChildren<SpriteRenderer>();

        if (interactAnim == null)
        {
            Transform iconTransform = transform.Find("对话Icon") ?? transform.Find("InteractIcon");
            if (iconTransform != null)
            {
                interactAnim = iconTransform.GetComponent<Animator>();
            }
        }

        if (rb != null)
        {
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            savedConstraints = rb.constraints;
        }
    }

    private void OnEnable()
    {
        if (preventPushWhileTalking)
        {
            SetPositionLocked(true);
        }
        else
        {
            StopMovement();
        }

        if (anim != null)
        {
            anim.Play(IdleAnimationState);
        }

        FacePlayer();
        SetPromptVisible(true);
        SyncTalkTargetRegistration();
    }

    private void OnDisable()
    {
        DialogueManager manager = ResolveDialogueManager();
        if (manager != null)
        {
            manager.UnregisterTalkTarget(this);
        }

        SetPositionLocked(false);
        isTalking = false;
        SetPromptVisible(false);
    }

    private void FixedUpdate()
    {
        // 等待交互与对话期间保持静止并锁定物理位移，防止滑行或被玩家推动
        if (preventPushWhileTalking && !isPositionLocked)
        {
            SetPositionLocked(true);
        }
        else if (!preventPushWhileTalking && isPositionLocked)
        {
            SetPositionLocked(false);
        }

        StopMovement();
    }

    private void Update()
    {
        if (Time.timeScale == 0f)
        {
            return;
        }

        if (facePlayerWhileTalking)
        {
            FacePlayer();
        }

        // 当场景中存在 DialogueManager 时，由 DialogueManager 统一处理 Interact（E）按键，避免同帧双触发；
        // 仅在无 DialogueManager 的独立测试场景中由本组件回退监听。
        if (DialogueManager.Instance == null &&
            !string.IsNullOrEmpty(interactButtonName) &&
            Input.GetButtonDown(interactButtonName))
        {
            Interact();
        }
    }

    public DialogueSOs GetDialogueToPlay()
    {
        if (conversations != null && conversations.Count > 0)
        {
            for (int i = conversations.Count - 1; i >= 0; i--)
            {
                DialogueSOs candidate = conversations[i];
                if (candidate != null && candidate.IsConditionMet())
                {
                    return candidate;
                }
            }
        }

        if (dialogueSO != null && dialogueSO.IsConditionMet())
        {
            return dialogueSO;
        }

        return dialogueSO;
    }

    public void SetInteractTarget(Transform target)
    {
        playerTarget = target;
        if (enabled && facePlayerWhileTalking)
        {
            FacePlayer();
        }

        SyncTalkTargetRegistration();
    }

    public void ClearInteractTarget()
    {
        playerTarget = null;
        isTalking = false;
        SyncTalkTargetRegistration();
    }

    public void NotifyDialogueStarted()
    {
        StopMovement();
        FacePlayer();
        isTalking = true;
        onInteract?.Invoke();
        OnInteractRequested?.Invoke(this);
    }

    public void Interact()
    {
        StopMovement();
        FacePlayer();

        DialogueManager manager = ResolveDialogueManager();
        if (manager != null)
        {
            manager.InteractFromTalkTarget(this);
            isTalking = manager.IsDialogueActive;
            return;
        }

        isTalking = true;
        if (onInteract == null || onInteract.GetPersistentEventCount() == 0)
        {
            Debug.Log($"[NPC_Talk] 与 '{name}' 触发交互（尚未分配 DialogueSOs 或场景中缺少 DialogueManager）。", this);
        }

        onInteract?.Invoke();
        OnInteractRequested?.Invoke(this);
    }

    private void SyncTalkTargetRegistration()
    {
        DialogueManager manager = ResolveDialogueManager();
        if (manager == null)
        {
            return;
        }

        if (CanInteractNow)
        {
            manager.RegisterTalkTarget(this);
        }
        else
        {
            manager.UnregisterTalkTarget(this);
        }
    }

    private static DialogueManager ResolveDialogueManager()
    {
        if (DialogueManager.Instance != null)
        {
            return DialogueManager.Instance;
        }

        return FindFirstObjectByType<DialogueManager>(FindObjectsInactive.Include);
    }

    public void EndTalk()
    {
        isTalking = false;
    }

    private void SetPositionLocked(bool locked)
    {
        if (rb == null)
        {
            return;
        }

        if (locked)
        {
            if (!isPositionLocked)
            {
                savedConstraints = (rb.constraints & ~(RigidbodyConstraints2D.FreezePositionX | RigidbodyConstraints2D.FreezePositionY))
                    | RigidbodyConstraints2D.FreezeRotation;
                isPositionLocked = true;
            }

            StopMovement();
            rb.constraints = RigidbodyConstraints2D.FreezeAll;
        }
        else if (isPositionLocked)
        {
            isPositionLocked = false;
            rb.constraints = savedConstraints;
            StopMovement();
        }
    }

    private void StopMovement()
    {
        if (rb != null)
        {
            rb.velocity = Vector2.zero;
            rb.angularVelocity = 0f;
        }
    }

    private void FacePlayer()
    {
        if (playerTarget == null)
        {
            return;
        }

        float deltaX = playerTarget.position.x - transform.position.x;
        if (Mathf.Abs(deltaX) < 0.01f)
        {
            return;
        }

        if (spriteRenderer != null)
        {
            spriteRenderer.flipX = deltaX < 0f;
            return;
        }

        Vector3 scale = transform.localScale;
        scale.x = Mathf.Abs(scale.x) * (deltaX < 0f ? -1f : 1f);
        transform.localScale = scale;
    }

    private void SetPromptVisible(bool visible)
    {
        if (interactPromptObject != null)
        {
            interactPromptObject.SetActive(visible);
        }

        if (interactAnim != null)
        {
            interactAnim.SetBool(PlayerInRangeParam, visible);
        }
    }
}
