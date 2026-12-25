
using UnityEngine;

public class BatAI : MonoBehaviour
{
    private enum State { Hang, Chase, Return }

    [Header("Detection")]
    [SerializeField] private float detectionRange = 8f;

    [Header("Movement")]
    [SerializeField] private float chaseSpeed = 3f;
    [SerializeField] private float returnSpeed = 2f;
    [SerializeField] private float playerHeightOffset = 0.6f;

    private Rigidbody2D rb;
    private SpriteRenderer sr;
    private Transform player;

    private Vector2 ceilingPosition;

    private State state = State.Hang;

    private const float StopDistance = 0.1f;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();

        // Save the starting position of the Bat
        ceilingPosition = rb.position;

        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");

        if (playerObject != null)
            player = playerObject.transform;
    }

    void FixedUpdate()
    {
        UpdateState();

        Vector2 targetPosition;
        float moveSpeed;

        switch (state)
        {
            case State.Chase:
                targetPosition = (Vector2)player.position +
                                 Vector2.up * playerHeightOffset;

                moveSpeed = chaseSpeed;
                break;

            case State.Return:
                targetPosition = ceilingPosition;
                moveSpeed = returnSpeed;
                break;

            default:
                rb.MovePosition(ceilingPosition);
                return;
        }

        Vector2 direction = targetPosition - rb.position;

        if (direction.magnitude < StopDistance)
        {
            if (state == State.Return)
                state = State.Hang;

            return;
        }

        Vector2 newPosition = Vector2.MoveTowards(
            rb.position,
            targetPosition,
            moveSpeed * Time.fixedDeltaTime
        );

        rb.MovePosition(newPosition);

        if (sr != null && direction.x != 0f)
            sr.flipX = direction.x < 0f;
    }

    // ---------- State logic ----------

    private void UpdateState()
    {
        if (player == null)
        {
            state = State.Return;
            return;
        }

        // Check distance from the original hanging position
        float distance = Vector2.Distance(
            ceilingPosition,
            player.position
        );

        switch (state)
        {
            case State.Hang:
                if (distance <= detectionRange)
                    state = State.Chase;
                break;

            case State.Chase:
                if (distance > detectionRange)
                    state = State.Return;
                break;

            case State.Return:
                if (distance <= detectionRange)
                    state = State.Chase;
                break;
        }
    }

    // ---------- Debug drawing ----------

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;

        Vector3 center = Application.isPlaying
            ? (Vector3)ceilingPosition
            : transform.position;

        Gizmos.DrawWireSphere(center, detectionRange);
    }
}
