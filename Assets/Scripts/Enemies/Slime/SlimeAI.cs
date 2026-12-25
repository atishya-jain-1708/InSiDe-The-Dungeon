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
    [SerializeField] private Collider2D bodyCollider;          // optional: the solid body collider (found automatically if empty)
    [SerializeField] private LayerMask groundLayer;            // ground and walls (the Slime itself must NOT be on this layer)
    [SerializeField] private float wallCheckDistance = 0.1f;   // how close a wall must be to count as touching
    [SerializeField] private float climbTriggerHeight = 1f;    // the target (player or home) must be at least this much higher before the Slime climbs
    [SerializeField] private float ledgeClearance = 0.2f;      // after the wall ends, keeps climbing this much further so the Slime is fully above the edge
    [SerializeField] private float ledgeVaultTime = 0.3f;      // walks forward this long after reaching the top, to get onto the platform

    [Header("Returning Home")]
    [Tooltip("The Slime counts as home once it is inside the patrol range and no more than this far below its starting height")]
    [SerializeField] private float homeHeightTolerance = 1f;

    [Header("Debug (shows what the Slime is doing while the game runs)")]
    [SerializeField] private string debugStatus;

    private const float StopDistance = 0.1f;   // closer than this to the player (on X), the Slime stops moving
    private const float WallStickSpeed = 1f;   // small push into the wall so the Slime stays against it

    private Rigidbody2D rb;
    private Collider2D col;
    private SpriteRenderer sr;
    private Transform player;

    private float defaultGravity;
    private float startX;
    private float startY;
    private bool homeHeightSet;
    private float leftPoint;
    private float rightPoint;

    private State state = State.Patrol;
    private float patrolDirection = 1f;

    private bool isClimbing;
    private float wallDir;
    private float climbGraceTimer;
    private float vaultTimer;
    private float vaultDir;
    private float topOutTimer = -1f;   // counts down the extra climbing after the wall ends (-1 = wall still there)

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
        defaultGravity = rb.gravityScale;

        // Use the assigned body collider, or the first collider that isn't a trigger
        col = bodyCollider;
        if (col == null)
        {
            foreach (Collider2D c in GetComponents<Collider2D>())
            {
                if (!c.isTrigger)
                {
                    col = c;
                    break;
                }
            }
        }
        if (col == null)
            col = GetComponent<Collider2D>();

        // Home position and patrol points come from the spawn position,
        // so every Slime patrols around where you placed it
        startX = rb.position.x;
        startY = rb.position.y;
        leftPoint = startX - leftDistance;
        rightPoint = startX + rightDistance;

        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject != null)
            player = playerObject.transform;
    }

    void OnValidate()
    {
        leashMargin = Mathf.Max(leashMargin, aggroMargin);

        // Otherwise there would be a height where the Slime is "not home" but also "not far enough below to climb"
        homeHeightTolerance = Mathf.Max(homeHeightTolerance, climbTriggerHeight);
    }

    void FixedUpdate()
    {
        // The home height is where the Slime first stands on the ground, not where it was placed in the scene.
        // Otherwise a Slime placed a bit above (or inside) the floor would count as "below home" forever.
        if (!homeHeightSet && IsGrounded())
        {
            startY = rb.position.y;
            homeHeightSet = true;
        }

        UpdateState();

#if UNITY_EDITOR
        debugStatus = state + (isClimbing ? " + climbing" : "") + (vaultTimer > 0f ? " + stepping onto ledge" : "")
            + " | vel " + rb.linearVelocity.x.ToString("F1") + ", " + rb.linearVelocity.y.ToString("F1")
            + " | x " + rb.position.x.ToString("F1") + " (patrol " + leftPoint.ToString("F1") + " to " + rightPoint.ToString("F1") + ")"
            + " | y " + rb.position.y.ToString("F1") + " (home " + startY.ToString("F1") + ")"
            + " | collider offset " + (col.bounds.center.x - rb.position.x).ToString("F1") + ", " + (col.bounds.center.y - rb.position.y).ToString("F1");
#endif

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

        // Climbing works both when chasing the player and when heading home
        if (state != State.Patrol && vaultTimer <= 0f)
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
        float y = rb.position.y;

        switch (state)
        {
            case State.Patrol:
                if (inAggro) state = State.Chase;
                break;

            case State.Chase:
                if (!inLeash) state = State.Return;
                break;

            case State.Return:
                if (inAggro)
                {
                    state = State.Chase;
                }
                else if (!isClimbing && x >= leftPoint && x <= rightPoint && y >= startY - homeHeightTolerance)
                {
                    // Back inside the patrol range, at home height or higher
                    state = State.Patrol;
                }
                break;
        }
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
                // Remember the inward direction as well, otherwise the stale direction pushes the Slime
                // back out as soon as it enters the range, and it jitters on the edge forever
                if (x < leftPoint) { patrolDirection = 1f; return 1f; }
                if (x > rightPoint) { patrolDirection = -1f; return -1f; }

                // Inside the patrol range but still below home: walk back and forth
                // so the Slime runs into a wall it can climb (so it must NOT turn at walls here)
                return GetPatrolDirection(false);

            default: // Patrol
                return GetPatrolDirection(true);
        }
    }

    private float GetPatrolDirection(bool turnAtWalls)
    {
        float x = rb.position.x;

        if (x >= rightPoint)
            patrolDirection = -1f;
        else if (x <= leftPoint)
            patrolDirection = 1f;
        else if (turnAtWalls && WallRay(col.bounds.center.y, patrolDirection))
            patrolDirection = -patrolDirection;   // a wall inside the patrol range: turn around instead of pushing against it forever

        return patrolDirection;
    }

    // The height the Slime is trying to reach: the player while chasing, its home otherwise
    private float GetTargetY()
    {
        if (state == State.Chase && player != null)
            return player.position.y;

        return startY;
    }

    // ---------- Climbing ----------

    private void TryStartClimb(float moveDir)
    {
        if (moveDir == 0f) return;
        if (!IsGrounded()) return;

        // Only climb when the target is clearly higher up and a wall is in the way
        if (GetTargetY() - rb.position.y < climbTriggerHeight) return;
        if (!WallRay(col.bounds.center.y, moveDir)) return;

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
        topOutTimer = -1f;

        rb.gravityScale = 0f;

        // +90 on a right wall, -90 on a left wall: belly against the wall, head pointing up
        RotateAroundColliderCenter(wallDir * 90f, new Vector2(wallDir * shift, shift));

        if (sr != null)
            sr.flipX = wallDir < 0f;
    }

    private void HandleClimbing()
    {
        // The target is now well below the Slime (for example the player dropped down): let go
        if (GetTargetY() < rb.position.y - climbTriggerHeight)
        {
            StopClimbing();
            return;
        }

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

            if (touchingWall)
            {
                topOutTimer = -1f;   // still on the wall
            }
            else
            {
                // Every point is clear of the wall, but the Slime's lower edge is only just above the top.
                // Climb a little further so it is fully above the edge before turning upright,
                // otherwise it rotates into the corner and slides back down
                if (topOutTimer < 0f)
                    topOutTimer = ledgeClearance / climbSpeed;

                topOutTimer -= Time.fixedDeltaTime;

                if (topOutTimer <= 0f)
                {
                    FinishClimb();
                    return;
                }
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
        RotateAroundColliderCenter(0f, Vector2.zero);
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0f);
    }

    // Rotates the Slime to the given angle while keeping the middle of its collider where it is.
    // Rotating around the transform pivot would swing the collider sideways whenever the sprite's pivot
    // is not at the center of the body (for example at its feet), pulling it away from the wall.
    private void RotateAroundColliderCenter(float newAngle, Vector2 extraShift)
    {
        Vector2 center = col.bounds.center;
        Vector2 offsetFromCenter = rb.position - center;
        Vector2 rotatedOffset = Quaternion.Euler(0f, 0f, newAngle - rb.rotation) * offsetFromCenter;

        rb.position = center + rotatedOffset + extraShift;
        rb.rotation = newAngle;
    }

    // ---------- Checks ----------

    // True if there is ground or wall beside the Slime at the given height
    private bool WallRay(float y, float dir)
    {
        Bounds b = col.bounds;
        Vector2 origin = new Vector2(b.center.x, y);
        float distance = b.extents.x + wallCheckDistance;

#if UNITY_EDITOR
        Debug.DrawRay(origin, new Vector2(dir, 0f) * distance, Color.cyan);   // visible in the Scene view while playing
#endif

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