
using UnityEngine;

public class PoisonBottle : MonoBehaviour
{
    [Header("Damage")]
    [SerializeField] private int damage = 1;

    [Header("Poison Effect")]
    [SerializeField] private GameObject poisonCloud;

    [Header("Lifetime")]
    [SerializeField] private float lifeTime = 5f;

    private bool hasBroken;

    private Collider2D bottleCollider;
    private Collider2D witchCollider;

    void Start()
    {
        bottleCollider = GetComponent<Collider2D>();

        GameObject witch = GameObject.Find("Witch");

        if (witch != null)
            witchCollider = witch.GetComponent<Collider2D>();

        // Ignore collision with Witch
        if (bottleCollider != null && witchCollider != null)
        {
            Physics2D.IgnoreCollision(
                bottleCollider,
                witchCollider
            );
        }

        Destroy(gameObject, lifeTime);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (hasBroken)
            return;

        if (collision.gameObject.name == "Witch")
            return;

        hasBroken = true;

        // Find Player Health
        Health playerHealth =
            collision.gameObject.GetComponentInParent<Health>();

        // Get exact collision position
        Vector2 hitPosition = collision.GetContact(0).point;

        if (playerHealth != null &&
            playerHealth.gameObject.CompareTag("Player"))
        {
            // Damage Player
            playerHealth.TakeDamage(damage, transform);

            // Poison appears exactly where bottle hits
            SpawnPoison(hitPosition);
        }
        else
        {
            // Bottle hits ground or another solid object
            SpawnPoison(hitPosition);
        }

        // Destroy bottle
        Destroy(gameObject);
    }

    private void SpawnPoison(Vector2 position)
    {
        if (poisonCloud == null)
            return;

        Instantiate(
            poisonCloud,
            position,
            Quaternion.identity
        );
    }
}
