using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(EnemyMovement))]
public class EnemyKnockback : MonoBehaviour
{
    [Header("Knockback")]
    [Min(0f)] public float knockbackForce = 5f;
    [Min(0f)] public float knockbackTime = 0.2f;
    [Min(0f)] public float StunTime = 0.5f;

    private Rigidbody2D rb;
    private EnemyMovement enemyMovement;
    private Coroutine knockbackRoutine;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        enemyMovement = GetComponent<EnemyMovement>();
    }

    public void ApplyKnockback(Transform attacker)
    {
        ApplyKnockback(attacker, knockbackForce);
    }

    public void ApplyKnockback(Transform attacker, float force)
    {
        if (!isActiveAndEnabled || attacker == null || enemyMovement == null)
        {
            return;
        }

        if (knockbackRoutine != null)
        {
            StopCoroutine(knockbackRoutine);
        }

        enemyMovement.ChangeState(EnemyMovement.EnemyState.Knockback);

        Vector2 direction = rb.position - (Vector2)attacker.position;
        if (direction.sqrMagnitude <= Mathf.Epsilon)
        {
            direction = transform.right;
        }

        rb.velocity = direction.normalized * Mathf.Max(0f, force);
        knockbackRoutine = StartCoroutine(RecoverFromKnockback());
    }

    private IEnumerator RecoverFromKnockback()
    {
        yield return new WaitForSeconds(knockbackTime);
        rb.velocity = Vector2.zero;

        yield return new WaitForSeconds(StunTime);
        enemyMovement.ChangeState(EnemyMovement.EnemyState.Idle);
        knockbackRoutine = null;
    }

    private void OnDisable()
    {
        if (knockbackRoutine != null)
        {
            StopCoroutine(knockbackRoutine);
            knockbackRoutine = null;
        }

        if (rb != null)
        {
            rb.velocity = Vector2.zero;
        }

        if (enemyMovement != null)
        {
            enemyMovement.ChangeState(EnemyMovement.EnemyState.Idle);
        }
    }
}
