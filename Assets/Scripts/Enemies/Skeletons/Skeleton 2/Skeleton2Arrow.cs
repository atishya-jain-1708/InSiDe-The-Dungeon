using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class Skeleton2Arrow : MonoBehaviour
{
    [Header("Arrow Settings")]
    public float speed = 12f;
    public float lifeTime = 5f;
    public float maxTravelDistance = 20f;

    [Header("Damage Settings")]
    public int damage = 1;

    private Rigidbody2D rb;
    private Vector2 startPosition;

    private bool launched;
    private bool hasHit;

    private Transform owner;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    private void Start()
    {
        startPosition = transform.position;
        Destroy(gameObject, lifeTime);
    }

    public void SetOwner(Transform skeleton)
    {
        owner = skeleton;
    }

    public void Launch(Vector2 direction)
    {
        if (launched)
            return;

        launched = true;
        rb.linearVelocity = direction.normalized * speed;
    }

    private void FixedUpdate()
    {
        if (!launched || hasHit)
            return;

        if (Vector2.Distance(startPosition, rb.position) >= maxTravelDistance)
        {
            Destroy(gameObject);
            return;
        }

        if (rb.linearVelocity.sqrMagnitude > 0.01f)
        {
            float angle = Mathf.Atan2(
                rb.linearVelocity.y,
                rb.linearVelocity.x
            ) * Mathf.Rad2Deg;

            rb.rotation = angle;
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (hasHit)
            return;

        // Ignore the Skeleton2 that fired this arrow
        if (owner != null &&
            (collision.transform == owner ||
             collision.transform.IsChildOf(owner)))
        {
            return;
        }

        hasHit = true;

        Health targetHealth =
            collision.collider.GetComponentInParent<Health>();

        if (targetHealth != null)
        {
            // Player hit: deal damage and disappear
            targetHealth.TakeDamage(damage);
            Destroy(gameObject);
            return;
        }

        // Ground, walls and other solid objects:
        // Stop the arrow and leave it stuck there.
        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;
        rb.bodyType = RigidbodyType2D.Kinematic;

        rb.simulated = false;
    }
}