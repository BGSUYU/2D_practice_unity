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

    private Rigidbody2D rb;
    private Collider2D arrowCollider;
    private Vector2 direction;
    private float currentSpeed;
    private PlayerBow shooter;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        arrowCollider = GetComponent<Collider2D>();
        rb.gravityScale = 0f;
    }

    public void Launch(Vector2 launchDirection, PlayerBow arrowShooter)
    {
        direction = launchDirection.sqrMagnitude < 0.0001f
            ? Vector2.right
            : launchDirection.normalized;
        currentSpeed = Mathf.Min(initialSpeed, maxSpeed);
        shooter = arrowShooter;
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.angularVelocity = 0f;
        rb.rotation = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        if (arrowCollider != null)
        {
            arrowCollider.enabled = true;
        }

        Destroy(gameObject, disappearTime);
    }

    private void FixedUpdate()
    {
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
        if (collision == null)
        {
            return;
        }

        Vector2 impactPoint = collision.ClosestPoint(rb.position);
        TryEmbed(collision, impactPoint);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision == null || collision.collider == null)
        {
            return;
        }

        Vector2 impactPoint = collision.contactCount > 0
            ? collision.GetContact(0).point
            : collision.collider.ClosestPoint(rb.position);
        TryEmbed(collision.collider, impactPoint);
    }

    private void TryEmbed(Collider2D hitCollider, Vector2 impactPoint)
    {
        PlayerBow currentShooter = shooter;
        if (currentShooter == null || !currentShooter.CanArrowHit(hitCollider, transform))
        {
            return;
        }

        StickIntoCollider(hitCollider, impactPoint);
        currentShooter.DealArrowDamage(hitCollider, transform);
    }

    private void StickIntoCollider(Collider2D hitCollider, Vector2 impactPoint)
    {
        rb.velocity = Vector2.zero;
        rb.angularVelocity = 0f;
        rb.bodyType = RigidbodyType2D.Kinematic;
        transform.SetPositionAndRotation(
            new Vector3(impactPoint.x, impactPoint.y, transform.position.z),
            Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg));
        transform.SetParent(hitCollider.transform, true);

        if (arrowCollider != null)
        {
            arrowCollider.enabled = false;
        }

        enabled = false;
    }
}
