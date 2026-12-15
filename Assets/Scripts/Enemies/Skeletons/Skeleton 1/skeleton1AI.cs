using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class Skeleton1AI : MonoBehaviour
{
    [Header("Player")]
    public Transform player;
    public float detectionRange = 8f;

    [Header("Movement")]
    public float moveSpeed = 2f;

    [Header("Platform Detection")]
    public Transform groundCheck;
    public LayerMask groundLayer;
    public float groundCheckDistance = 0.3f;
    public float edgeCheckDistance = 0.5f;

    [Header("Combat")]
    public float attackRange = 1.5f;
    private Skeleton1Combat combat;

    private Rigidbody2D rb;
    private Collider2D playerCollider;

    private bool canMove = true;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        combat = GetComponent<Skeleton1Combat>();
    }

    private void Start()
    {
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");

        if (playerObject != null)
        {
            player = playerObject.transform;
            playerCollider = playerObject.GetComponent<Collider2D>();
        }
        else
        {
            Debug.LogError("Player with tag 'Player' was not found!");
        }
    }

    private void FixedUpdate()
    {
        if (player == null || playerCollider == null)
            return;

        if (!canMove || (combat != null && combat.IsAttacking))
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            return;
        }

        float distance = Vector2.Distance(transform.position, player.position);

        if (distance > detectionRange)
        {
            StopMovement();
            return;
        }

        Collider2D enemyPlatform = GetPlatformBelow(groundCheck.position);

        Collider2D playerPlatform = GetPlatformBelow(
            new Vector2(playerCollider.bounds.center.x,
                        playerCollider.bounds.center.y)
        );

        if (enemyPlatform == null || playerPlatform != enemyPlatform)
        {
            StopMovement();
            return;
        }

        float horizontalDistance = Mathf.Abs(
            player.position.x - transform.position.x
        );

        if (horizontalDistance <= attackRange)
        {
            StopMovement();
            if (combat != null)
            {
                combat.TryAttack();
            }
            return;
        }

        ChasePlayer();
    }

    private Collider2D GetPlatformBelow(Vector2 origin)
    {
        RaycastHit2D hit = Physics2D.Raycast(
            origin,
            Vector2.down,
            20f,
            groundLayer
        );

        return hit.collider;
    }

    private void ChasePlayer()
    {
        float direction = Mathf.Sign(
            player.position.x - transform.position.x
        );

        Vector2 frontPosition = groundCheck.position +
                                Vector3.right * direction * edgeCheckDistance;

        RaycastHit2D edgeHit = Physics2D.Raycast(
            frontPosition,
            Vector2.down,
            groundCheckDistance,
            groundLayer
        );

        if (edgeHit.collider == null)
        {
            StopMovement();
            return;
        }

        rb.linearVelocity = new Vector2(
            direction * moveSpeed,
            rb.linearVelocity.y
        );

        // Face the direction of movement.
        Vector3 scale = transform.localScale;
        scale.x = Mathf.Abs(scale.x) * direction;
        transform.localScale = scale;
    }

    private void StopMovement()
    {
        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
    }

    public void ActivateSkeleton()
    {
        canMove = true;
    }

    public void DeactivateSkeleton()
    {
        canMove = false;
        StopMovement();
    }

    private void OnDrawGizmosSelected()
    {
        if (groundCheck == null)
            return;

        Gizmos.color = Color.green;
        Gizmos.DrawLine(
            groundCheck.position,
            groundCheck.position + Vector3.down * 20f
        );

        Gizmos.color = Color.red;
        Gizmos.DrawLine(
            groundCheck.position + Vector3.right * edgeCheckDistance,
            groundCheck.position + Vector3.right * edgeCheckDistance
                + Vector3.down * groundCheckDistance
        );

        Gizmos.color = Color.yellow;

        if (player != null)
            Gizmos.DrawWireSphere(transform.position, detectionRange);
    }
}
