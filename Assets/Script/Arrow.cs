using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class Arrow : MonoBehaviour
{
    [Header("Arrow Movement")]
    [SerializeField, Min(0f)] private float initialSpeed = 5f;
    [SerializeField, Min(0f)] private float acceleration = 20f;
    [SerializeField, Min(0f)] private float maxSpeed = 12f;
    [SerializeField, Min(0f)] private float rotationSpeed = 720f;
    [SerializeField, Min(0f)] private float disappearTime = 5f;

    [Header("Hit")]
    [SerializeField, Min(0)] private int damage = 1;
    [SerializeField, Min(0f)] private float knockbackForce = 5f;
    [SerializeField] private LayerMask enemyLayer = ~0;

    [Header("Shooter")]
    [SerializeField] private PlayerMovement playerMovement;

    private Rigidbody2D rb;
    private Vector2 direction;
    private float currentSpeed;
    private bool hasHit;
    private bool hasLaunched;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
    }

    private void Start()
    {
        if (!hasLaunched)
        {
            if (playerMovement == null)
            {
                playerMovement = FindObjectOfType<PlayerMovement>();
            }

            Vector2 initialDirection = playerMovement != null
                ? new Vector2(playerMovement.FacingDirection, 0f)
                : (Vector2)transform.right;

            Launch(initialDirection);
        }
    }

    public void Launch(Vector2 launchDirection)
    {
        if (hasLaunched)
        {
            return;
        }

        direction = launchDirection.sqrMagnitude < 0.0001f
            ? Vector2.right
            : launchDirection.normalized;
        currentSpeed = Mathf.Min(initialSpeed, maxSpeed);
        hasLaunched = true;
        Destroy(gameObject, disappearTime);
    }

    private void FixedUpdate()
    {
        if (!hasLaunched)
        {
            return;
        }

        currentSpeed = Mathf.MoveTowards(
            currentSpeed,
            maxSpeed,
            acceleration * Time.fixedDeltaTime);

        rb.velocity = direction * currentSpeed;

        float targetAngle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        float nextAngle = Mathf.MoveTowardsAngle(
            rb.rotation,
            targetAngle,
            rotationSpeed * Time.fixedDeltaTime);

        rb.MoveRotation(nextAngle);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        TryHitEnemy(collision.gameObject);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        TryHitEnemy(collision.gameObject);
    }

    private void TryHitEnemy(GameObject hitObject)
    {
        if (hasHit || hitObject == null)
        {
            return;
        }

        EnemyHealth enemyHealth = hitObject.GetComponentInParent<EnemyHealth>();
        if (enemyHealth == null || !IsInEnemyLayer(enemyHealth.gameObject.layer))
        {
            return;
        }

        hasHit = true;

        EnemyKnockback enemyKnockback = enemyHealth.GetComponent<EnemyKnockback>();
        if (enemyKnockback != null)
        {
            enemyKnockback.ApplyKnockback(transform, knockbackForce);
        }

        enemyHealth.ChangeHealth(-damage);
        Destroy(gameObject);
    }

    private bool IsInEnemyLayer(int layer)
    {
        return enemyLayer.value == 0 || (enemyLayer.value & (1 << layer)) != 0;
    }
}
