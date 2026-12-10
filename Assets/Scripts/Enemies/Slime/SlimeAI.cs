using UnityEngine;

public class SlimeAI : MonoBehaviour
{
    private enum State { Patrol, Chase, Return }

    [Header("Patrol (distance from where the Slime starts)")]
    [SerializeField] private float leftDistance = 2f;
    [SerializeField] private float rightDistance = 2f;

    [Header("Chase Zones (X axis only, measured outside the patrol range)")]
    [Tooltip("x: when the player comes this close to the patrol range, the Slime starts chasing")]
    [SerializeField] private float aggroMargin = 3f;
    [Tooltip("y: if the player goes beyond this, the Slime gives up and returns. Keep it larger than Aggro Margin")]
    [SerializeField] private float leashMargin = 6f;

    [Header("Speeds")]
    [SerializeField] private float patrolSpeed = 2f;   // used for patrolling and for returning
    [SerializeField] private float chaseSpeed = 3.5f;
    [SerializeField] private float climbSpeed = 2.5f;

    [Header("Climbing")]
    [SerializeField] private LayerMask groundLayer;            // ground and walls (the Slime itself must NOT be on this layer)
    [SerializeField] private float wallCheckDistance = 0.1f;   // how close a wall must be to count as touching
    [SerializeField] private float climbTriggerHeight = 1f;    // the player must be at least this much higher before the Slime climbs
    [SerializeField] private float ledgeVaultTime = 0.3f;      // walks forward this long after reaching the top, to get onto the platform

    private const float StopDistance = 0.1f;   // closer than this to the player (on X), the Slime stops moving
    private const float WallStickSpeed = 1f;   // small push into the wall so the Slime stays against it

    private Rigidbody2D rb;
    private Collider2D col;
    [SerializeField] private Collider2D bodyCollider;
    private SpriteRenderer sr;
    private Transform player;

    private float defaultGravity;
    private float startX;
    private float leftPoint;
    private float rightPoint;

    private State state = State.Patrol;
    private float patrolDirection = 1f;

    private bool isClimbing;
    private float wallDir;
    private float climbGraceTimer;
    private float vaultTimer;
    private float vaultDir;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        col = bodyCollider;
        sr = GetComponent<SpriteRenderer>();
        defaultGravity = rb.gravityScale;

        // Patrol points come from the spawn position, so every Slime patrols around where you placed it
        startX = rb.position.x;
        leftPoint = startX - leftDistance;
        rightPoint = startX + rightDistance;

        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject != null)
            player = playerObject.transform;
    }

    void OnValidate()
    {
        leashMargin = Mathf.Max(leashMargin, aggroMargin);
    }

    void FixedUpdate()
    {
        UpdateState();

        if (isClimbing)
        {
            HandleClimbing();
            return;
        }

        float moveDir = GetMoveDirection();
        float speed = state == State.Chase ? chaseSpeed : patrolSpeed;

        // Right after climbing over a ledge, keep walking forward so the Slime lands on the platform
        if (vaultTimer > 0f)
        {
            vaultTimer -= Time.fixedDeltaTime;
            moveDir = vaultDir;
            speed = chaseSpeed;
        }

        rb.linearVelocity = new Vector2(moveDir * speed, rb.linearVelocity.y);

        if (moveDir != 0f && sr != null)
            sr.flipX = moveDir < 0f;

        if (state == State.Chase && vaultTimer <= 0f)
            TryStartClimb(moveDir);
    }

    // ---------- State logic ----------

    private void UpdateState()
    {
        bool hasPlayer = player != null;
        float playerX = hasPlayer ? player.position.x : 0f;

        // Aggro zone (x): patrol range plus Aggro Margin on both sides
        bool inAggro = hasPlayer && playerX >= leftPoint - aggroMargin && playerX <= rightPoint + aggroMargin;

        // Leash zone (y): patrol range plus Leash Margin on both sides
        bool inLeash = hasPlayer && playerX >= leftPoint - leashMargin && playerX <= rightPoint + leashMargin;

        float x = rb.position.x;

        switch (state)
        {
            case State.Patrol:
                if (inAggro) state = State.Chase;
                break;

            case State.Chase:
                if (!inLeash) state = State.Return;
                break;

            case State.Return:
                if (inAggro) state = State.Chase;
                else if (x >= leftPoint && x <= rightPoint) state = State.Patrol;
                break;
        }

        // If the Slime gives up while on a wall, it lets go and falls
        if (state != State.Chase && isClimbing)
            StopClimbing();
    }

    private float GetMoveDirection()
    {
        float x = rb.position.x;

        switch (state)
        {
            case State.Chase:
                if (player == null) return 0f;
                float dx = player.position.x - x;
                return Mathf.Abs(dx) < StopDistance ? 0f : Mathf.Sign(dx);

            case State.Return:
                if (x < leftPoint) return 1f;
                if (x > rightPoint) return -1f;
                return patrolDirection;

            default: // Patrol
                if (x >= rightPoint) patrolDirection = -1f;
                else if (x <= leftPoint) patrolDirection = 1f;
                return patrolDirection;
        }
    }

    // ---------- Climbing ----------

    private void TryStartClimb(float moveDir)
    {
        if (moveDir == 0f) { Debug.Log("Climb: not moving"); return; }
        if (player == null) { Debug.Log("Climb: no player found"); return; }
        if (!IsGrounded()) { Debug.Log("Climb: not grounded"); return; }
        if (player.position.y - rb.position.y < climbTriggerHeight) { Debug.Log("Climb: player not high enough"); return; }
        if (!WallRay(col.bounds.center.y, moveDir)) { Debug.Log("Climb: no wall detected"); return; }

    Debug.Log("Climb: starting");
    StartClimb(moveDir);
    }

    private void StartClimb(float dir)
    {
        Bounds b = col.bounds;

        // Turning a wide Slime onto its side would sink it into the floor and the wall,
        // so move it up and toward the wall by the amount its half-width shrinks
        float shift = Mathf.Max(0f, (b.size.x - b.size.y) * 0.5f);

        isClimbing = true;
        wallDir = dir;
        climbGraceTimer = 0.15f;   // the collider bounds need a moment to update after rotating

        rb.gravityScale = 0f;
        rb.position += new Vector2(wallDir * shift, shift);
        rb.rotation = wallDir * 90f;   // +90 on a right wall, -90 on a left wall: belly against the wall, head pointing up

        if (sr != null)
            sr.flipX = wallDir < 0f;
    }

    private void HandleClimbing()
    {
        if (climbGraceTimer > 0f)
        {
            climbGraceTimer -= Time.fixedDeltaTime;
        }
        else
        {
            Bounds b = col.bounds;
            bool touchingWall =
                WallRay(b.center.y, wallDir) ||
                WallRay(b.max.y - 0.05f, wallDir) ||
                WallRay(b.min.y + 0.05f, wallDir);

            // Every point is clear of the wall, so the Slime is above its top edge
            if (!touchingWall)
            {
                FinishClimb();
                return;
            }
        }

        rb.linearVelocity = new Vector2(wallDir * WallStickSpeed, climbSpeed);
    }

    private void FinishClimb()
    {
        vaultDir = wallDir;
        vaultTimer = ledgeVaultTime;
        StopClimbing();
    }

    private void StopClimbing()
    {
        isClimbing = false;
        rb.gravityScale = defaultGravity;
        rb.rotation = 0f;
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0f);
    }

    // ---------- Checks ----------

    // True if there is ground or wall beside the Slime at the given height
    private bool WallRay(float y, float dir)
    {
        Bounds b = col.bounds;
        Debug.DrawRay(b.center, Vector2.down * (b.extents.y + 0.1f), Color.magenta);
        Vector2 origin = new Vector2(b.center.x, y);
        float distance = b.extents.x + wallCheckDistance;
        return Physics2D.Raycast(origin, new Vector2(dir, 0f), distance, groundLayer);
    }

    private bool IsGrounded()
    {
        Bounds b = col.bounds;
        return Physics2D.Raycast(b.center, Vector2.down, b.extents.y + 0.1f, groundLayer);
    }

    // ---------- Debug drawing ----------

    // Green = patrol range, yellow = aggro zone (x), red = leash zone (y)
    void OnDrawGizmosSelected()
    {
        float centerX = Application.isPlaying ? startX : transform.position.x;
        float y = transform.position.y;
        float left = centerX - leftDistance;
        float right = centerX + rightDistance;

        DrawRange(left, right, y, 0.5f, Color.green);
        DrawRange(left - aggroMargin, right + aggroMargin, y, 1f, Color.yellow);
        DrawRange(left - leashMargin, right + leashMargin, y, 1.5f, Color.red);
    }

    private void DrawRange(float left, float right, float y, float height, Color color)
    {
        Gizmos.color = color;
        Gizmos.DrawLine(new Vector3(left, y - height, 0f), new Vector3(left, y + height, 0f));
        Gizmos.DrawLine(new Vector3(right, y - height, 0f), new Vector3(right, y + height, 0f));
        Gizmos.DrawLine(new Vector3(left, y + height, 0f), new Vector3(right, y + height, 0f));
    }
}