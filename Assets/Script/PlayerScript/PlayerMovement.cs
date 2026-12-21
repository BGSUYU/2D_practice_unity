using UnityEngine;

/// <summary>
/// 玩家角色移动脚本（俯视 2D 四方向移动）
///
/// 玩家移动与受击行为：
///   1. 读键盘输入，让角色朝四个方向移动
///   2. 把输入方向（Horizontal / Vertical）告诉 Animator，
///      由 Animator 里的过渡规则决定播放「待机」还是「跑步」动画
///   3. 受击时暂时锁定输入，沿远离敌人的方向移动
///
/// 操作：
///   方向键 / W A S D  四方向移动
/// </summary>
[RequireComponent(typeof(Rigidbody2D), typeof(PlayerCombat), typeof(StatsManager))]
public class PlayerMovement : MonoBehaviour
{
    #region Inspector 参数

    [Header("动画")]
    [Tooltip("动画控制器，播放待机 / 跑步动画；默认取同物体上的组件")]
    public Animator animator;

    [Header("弓箭")]
    [SerializeField] private Arrow arrowPrefab;
    [SerializeField] private Transform arrowSpawnPoint;

    #endregion

    private Rigidbody2D body;
    private SpriteRenderer spriteRenderer;
    private PlayerCombat playerCombat;
    private bool isknockback;
    private Coroutine knockbackRoutine;

    private float facing = 1f;      // 左右朝向：1 朝右，-1 朝左
    private Vector2 moveDirection;  // 最近一次的有效移动方向

    /// <summary>当前左右朝向：1 向右，-1 向左</summary>
    public float FacingDirection => facing;

    /// <summary>最近一次有效移动方向（单位向量）</summary>
    public Vector2 MoveDirection => moveDirection;

    /// <summary>当前速度（供其他脚本读取）</summary>
    public Vector2 Velocity => body != null ? body.velocity : Vector2.zero;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        playerCombat = GetComponent<PlayerCombat>();
        if (animator == null)
        {
            animator = GetComponent<Animator>();
        }

        // 2D 角色不需要旋转，避免刚体被撞歪
        body.freezeRotation = true;
    }

    private void Start()
    {
        if (StatsManager.Instance.disableGravity)
        {
            body.gravityScale = 0f;
        }
    }

    private void Reset()
    {
        // 在编辑器里刚挂载脚本时自动补全引用
        body = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
    }

    private void Update()
    {
        if (Time.timeScale == 0f)
        {
            return;
        }

        if (!isknockback && Input.GetButtonDown("Shoot"))
        {
            ShootArrow();
        }

        if (!isknockback && Input.GetButtonDown("Slash"))
        {
            playerCombat.Attack();
            if (playerCombat.IsAttacking)
            {
                body.velocity = Vector2.zero;
            }
        }
    }

    private void ShootArrow()
    {
        if (arrowPrefab == null)
        {
            return;
        }

        Vector3 spawnPosition = arrowSpawnPoint != null
            ? arrowSpawnPoint.position
            : transform.position;

        Arrow arrow = Instantiate(arrowPrefab, spawnPosition, Quaternion.identity);
        arrow.Launch(new Vector2(facing, 0f));
    }

    private void FixedUpdate()
    {
        if (isknockback)
        {
            return;
        }

        if (playerCombat != null && playerCombat.IsAttacking)
        {
            body.velocity = Vector2.zero;
            if (animator != null)
            {
                animator.SetFloat("Horizontal", 0f);
                animator.SetFloat("Vertical", 0f);
            }

            return;
        }

        float dt = Time.fixedDeltaTime;
        StatsManager stats = StatsManager.Instance;

        // ---- 第 1 步：读四方向输入 ----
        // Horizontal 是左右（A/D、←/→），Vertical 是上下（W/S、↑/↓）
        Vector2 input = new Vector2(
            Input.GetAxis("Horizontal"),
            Input.GetAxis("Vertical"));

        // 同时按住两个方向时做归一化，保证斜向不比直向快
        if (input.sqrMagnitude > 1f && stats.normalizeDiagonal)
        {
            input = input.normalized;
        }

        // ---- 第 2 步：用加速度 / 减速度推动角色 ----
        bool hasInput = input.sqrMagnitude > 0.0001f;
        float currentAcceleration = hasInput ? stats.acceleration : stats.deceleration;

        Vector2 targetVelocity = input * stats.moveSpeed;
        Vector2 velocity = Vector2.MoveTowards(body.velocity, targetVelocity, currentAcceleration * dt);
        body.velocity = velocity;

        if (hasInput)
        {
            moveDirection = input;
        }

        // ---- 第 3 步：把方向告诉 Animator，由它决定播待机还是跑步 ----
        // Animator 里有两个 float 参数：Horizontal 和 Vertical。
        // 过渡规则（在 Animator 窗口里设置）：
        //   任意一个方向大于 0.001  → 播跑步动画
        //   两个方向都小于 0.001     → 播待机动画
        if (animator != null)
        {
            animator.SetFloat("Horizontal", Mathf.Abs(input.x));
            animator.SetFloat("Vertical", Mathf.Abs(input.y));
        }

        // ---- 第 4 步：左右移动时翻转贴图 ----
        UpdateFacing(input);
    }

    public void Knockback(Transform enemy, float force)
    {
        if (enemy == null)
        {
            return;
        }

        if (knockbackRoutine != null)
        {
            StopCoroutine(knockbackRoutine);
        }

        Vector2 knockbackDirection = (Vector2)(transform.position - enemy.position);
        knockbackDirection = knockbackDirection.normalized;
        isknockback = true;
        body.velocity = knockbackDirection * force;

        if (animator != null)
        {
            animator.SetFloat("Horizontal", 0f);
            animator.SetFloat("Vertical", 0f);
        }

        knockbackRoutine = StartCoroutine(RecoverFromKnockback());
    }

    private System.Collections.IEnumerator RecoverFromKnockback()
    {
        yield return new WaitForSeconds(StatsManager.Instance.knockbackDuration);
        body.velocity = Vector2.zero;
        isknockback = false;
        knockbackRoutine = null;
    }

    private void OnDisable()
    {
        if (isknockback)
        {
            StopCoroutine(knockbackRoutine);
            knockbackRoutine = null;
            isknockback = false;
            body.velocity = Vector2.zero;
        }
    }

    /// <summary>根据输入方向更新朝向与贴图翻转（上下移动时保持原有左右朝向）</summary>
    private void UpdateFacing(Vector2 input)
    {
        if (Mathf.Abs(input.x) < 0.01f)
        {
            return;
        }

        facing = input.x > 0f ? 1f : -1f;
        playerCombat.FaceAttackPoint(facing);
        if (spriteRenderer != null)
        {
            spriteRenderer.flipX = facing < 0f;
        }
    }
}
