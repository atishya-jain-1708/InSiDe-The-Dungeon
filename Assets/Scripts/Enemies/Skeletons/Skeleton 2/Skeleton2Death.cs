
using UnityEngine;
using System.Collections;

[RequireComponent(typeof(Rigidbody2D))]
public class Skeleton2Death : MonoBehaviour
{
    [Header("Knockback")]
    public float knockbackForce = 5f;
    public float upwardForce = 3f;

    [Header("Death")]
    public float destroyDelay = 4f;

    private Rigidbody2D rb;
    private Skeleton2AI ai;
    private Skeleton2Shooting shooting;
    private Collider2D skeletonCollider;
    private bool isDead;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        ai = GetComponentInChildren<Skeleton2AI>();
        shooting = GetComponentInChildren<Skeleton2Shooting>();
        skeletonCollider = GetComponent<Collider2D>();
    }

    public void Die()
    {
        if (isDead) return;
        isDead = true;

        if (ai != null)
            ai.enabled = false;

        if (shooting != null)
            shooting.enabled = false;

        // Disable collision
        if (skeletonCollider != null)
            skeletonCollider.enabled = false;

        // Enable falling
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = 1f;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;

        // Knockback away from player
        GameObject player = GameObject.FindGameObjectWithTag("Player");

        float direction = 1f;

        if (player != null)
        {
            direction = Mathf.Sign(
                transform.position.x - player.transform.position.x
            );

            if (direction == 0)
                direction = 1f;
        }

        rb.linearVelocity = Vector2.zero;

        rb.AddForce(
            new Vector2(direction * knockbackForce, upwardForce),
            ForceMode2D.Impulse
        );

        StartCoroutine(DestroyAfterDelay());
    }

    private IEnumerator DestroyAfterDelay()
    {
        yield return new WaitForSeconds(destroyDelay);
        Destroy(gameObject);
    }
}
