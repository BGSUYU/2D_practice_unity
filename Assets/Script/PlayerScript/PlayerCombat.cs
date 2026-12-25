using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Animator))]
public class PlayerCombat : MonoBehaviour
{
    public Transform AttackPoint;
    public LayerMask EnemyLayer;

    private static readonly int IsAttackingHash = Animator.StringToHash("isAttacking");
    private Animator animator;
    private float Timer;

    public bool IsAttacking => isActiveAndEnabled &&
                               animator != null &&
                               animator.GetBool(IsAttackingHash);

    private void Awake()
    {
        animator = GetComponent<Animator>();
    }

    private void Update()
    {
        Timer = Mathf.Max(0f, Timer - Time.deltaTime);
    }

    public void Attack()
    {
        StatsManager stats = StatsManager.Instance;
        if (!isActiveAndEnabled || animator == null || stats == null)
        {
            return;
        }

        SkillTreeManager skillTreeManager = SkillTreeManager.Instance;
        if (skillTreeManager == null || !skillTreeManager.IsSkillPurchased("Damage1"))
        {
            return;
        }

        if (Timer > 0f || animator.GetBool(IsAttackingHash))
        {
            return;
        }

        animator.SetBool(IsAttackingHash, true);
        Timer = stats.attackCooldown;
    }

    public void FinishAttack()
    {
        if (animator != null)
        {
            animator.SetBool(IsAttackingHash, false);
        }
    }

    public void DealDamage()
    {
        StatsManager stats = StatsManager.Instance;
        if (!isActiveAndEnabled || AttackPoint == null || stats == null)
        {
            return;
        }

        Collider2D[] enemies = Physics2D.OverlapCircleAll(AttackPoint.position, stats.weaponRange, EnemyLayer);
        var damagedEnemies = new HashSet<EnemyHealth>();
        foreach (Collider2D enemy in enemies)
        {
            EnemyHealth health = enemy.GetComponentInParent<EnemyHealth>();
            if (health != null && damagedEnemies.Add(health))
            {
                EnemyKnockback knockback = health.GetComponent<EnemyKnockback>();
                if (knockback != null)
                {
                    knockback.ApplyKnockback(transform);
                }

                health.ChangeHealth(-stats.damage);
            }
        }
    }

    public void FaceAttackPoint(float facing)
    {
        if (AttackPoint == null)
        {
            return;
        }

        Vector3 position = AttackPoint.localPosition;
        position.x = Mathf.Abs(position.x) * facing;
        AttackPoint.localPosition = position;
    }

    private void OnDrawGizmosSelected()
    {
        if (AttackPoint == null)
        {
            return;
        }

        StatsManager stats = StatsManager.Instance;
        if (!Application.isPlaying)
        {
            // 编辑模式下单例尚未注册，忽略已禁用的旧组件。
            stats = System.Array.Find(FindObjectsByType<StatsManager>(FindObjectsSortMode.None),
                manager => manager.isActiveAndEnabled);
        }

        if (stats == null)
        {
            return;
        }

        Color previousColor = Gizmos.color;
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(AttackPoint.position, stats.weaponRange);
        Gizmos.color = previousColor;
    }
}
