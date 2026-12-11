// Assets/Scripts/Boss/Attacks/BossProjectile.cs
// Soul orbs, phase-2 fireballs and skeleton arrows. Hurts the player through the team's Health script,
// and breaks on walls, floors and platforms (so platforms work as cover).

using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class BossProjectile : MonoBehaviour
{
    [SerializeField] private float lifetime = 7f;
    [SerializeField] private string targetTag = "Player";
    [SerializeField] private bool rotateToVelocity = true;

    private Rigidbody2D rb;
    private int damage = 1;
    private float speed;
    private Transform homingTarget;
    private float homingUntil;
    private float turnRate;
    private int groundLayer;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        GetComponent<Collider2D>().isTrigger = true;
        groundLayer = LayerMask.NameToLayer("Ground");
    }

    public void Launch(Vector2 direction, float projectileSpeed, int projectileDamage,
                       Transform homeOn = null, float homingTime = 0f, float turnDegreesPerSecond = 0f)
    {
        speed = projectileSpeed;
        damage = projectileDamage;
        homingTarget = homeOn;
        homingUntil = Time.time + homingTime;
        turnRate = turnDegreesPerSecond;
        rb.linearVelocity = direction.normalized * speed;
        FaceVelocity();
        Destroy(gameObject, lifetime);
    }

    private void FixedUpdate()
    {
        if (homingTarget == null || Time.time > homingUntil) return;
        Vector2 want = ((Vector2)homingTarget.position + Vector2.up * 0.7f - rb.position).normalized;
        Vector2 now = rb.linearVelocity.normalized;
        Vector2 next = Vector3.RotateTowards(now, want, turnRate * Mathf.Deg2Rad * Time.fixedDeltaTime, 0f);
        rb.linearVelocity = next * speed;
        FaceVelocity();
    }

    private void FaceVelocity()
    {
        if (rotateToVelocity && rb.linearVelocity.sqrMagnitude > 0.01f)
            transform.right = rb.linearVelocity;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        GameObject who = other.attachedRigidbody != null ? other.attachedRigidbody.gameObject : other.gameObject;
        if (who.CompareTag(targetTag))
        {
            if (who.TryGetComponent(out Health health)) health.TakeDamage(damage, transform);
            Destroy(gameObject);
        }
        else if (other.gameObject.layer == groundLayer && !other.isTrigger)
        {
            Destroy(gameObject);
        }
    }
}
