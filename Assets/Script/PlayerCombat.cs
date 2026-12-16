using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Animator))]
public class PlayerCombat : MonoBehaviour
{
    [Min(0f)] public float cooldown = 2f;
    public Transform AttackPoint;
    [Min(0f)] public float WeaponRange = 1f;
    public LayerMask EnemyLayer;
    [Min(0)] public int damage = 1;

    private static readonly int IsAttacking = Animator.StringToHash("isAttacking");
    private Animator animator;
    private float Timer;

    private void Start()
    {
        animator = GetComponent<Animator>();
    }

    private void Update()
    {
        Timer = Mathf.Max(0f, Timer - Time.deltaTime);
    }

    public void Attack()
    {
        if (Timer > 0f || animator.GetBool(IsAttacking))
        {
            return;
        }

        animator.SetBool(IsAttacking, true);
        Timer = cooldown;
    }

    public void FinishAttack()
    {
        animator.SetBool(IsAttacking, false);
    }

    public void DealDamage()
    {
        if (AttackPoint == null)
        {
            return;
        }

        Collider2D[] enemies = Physics2D.OverlapCircleAll(AttackPoint.position, WeaponRange, EnemyLayer);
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

                health.ChangeHealth(-damage);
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

        Color previousColor = Gizmos.color;
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(AttackPoint.position, WeaponRange);
        Gizmos.color = previousColor;
    }
}
