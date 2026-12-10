using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 7f;
    [SerializeField] private Vector2 knockbackForce = new Vector2(8f, 10f);
    [SerializeField] private float knockbackDuration = 0.2f;
    private float knockbackCounter;

    [Header("Jump")]
    [SerializeField] private float jumpForce = 14f;
    [SerializeField] private float coyoteTime = 0.1f;
    [SerializeField] private float jumpBufferTime = 0.1f;
    [SerializeField] [Range(0f, 1f)] private float jumpCutMultiplier = 0.5f;

    [Header("Double Jump")]
    [SerializeField] private float airJumpForce = 12f;     // usually a bit weaker than the ground jump
    [SerializeField] private float landingBufferDistance = 0.25f; // near the ground, a press waits for landing instead of using the air jump
    [SerializeField] private GameObject doubleJumpDustPrefab;

    [Header("Dash")]
    [SerializeField] private float dashExitTime = 0.1f;
    [SerializeField] private GameObject airDashWindPrefab;
    [SerializeField] private Transform dashWindPoint;
    [SerializeField] private float dashSpeed = 20f;        // speed during the dash
    [SerializeField] private float dashDuration = 0.15f;   // how long the dash lasts (speed x duration = distance)
    [SerializeField] private float dashCooldown = 0.5f;    // wait time before the next dash can start
    [SerializeField] private float dashBufferTime = 0.1f;  // a Shift press just before the dash is ready still counts

    [Header("Gravity")]
    [SerializeField] private float fallGravityScale = 5f;
    [SerializeField] private float maxFallSpeed = 20f;

    [Header("Ground Check")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private Vector2 groundBoxSize = new Vector2(0.5f, 0.1f);
    [SerializeField] private LayerMask groundLayer;

    private Rigidbody2D rb;
    private Animator anim;
    private float defaultGravityScale;
    private float dashExitCounter;
    private float moveInput;
    private bool isGrounded;
    private float coyoteCounter;
    private float jumpBufferCounter;
    private bool jumpReleased;
    private bool airJumpAvailable;

    private int facingDirection = 1;   // 1 = right, -1 = left (last direction the player moved)
    private int dashDirection;
    private bool isDashing;
    private bool dashAvailable;
    private float dashTimer;
    private float dashCooldownCounter;
    private float dashBufferCounter;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        rb.freezeRotation = true;
        defaultGravityScale = rb.gravityScale;
        airJumpAvailable = true;
        dashAvailable = true;
    }

    void Update()
    {
        moveInput = Input.GetAxisRaw("Horizontal");
        anim.SetFloat("Speed", Mathf.Abs(rb.linearVelocity.x));

        anim.SetBool("isGrounded", isGrounded);
        anim.SetFloat("yVelocity", rb.linearVelocity.y);

        Vector3 scale = transform.localScale;

        if (moveInput > 0) // Facing right
        {
            scale.x = Mathf.Abs(scale.x);
        }
        else if (moveInput < 0) // Facing left
        {
            scale.x = -Mathf.Abs(scale.x);
        }

        transform.localScale = scale;

        // Remember which way the player last moved, so a dash with no key held still has a direction
        if (moveInput != 0f)
            facingDirection = moveInput > 0f ? 1 : -1;

        if (Input.GetKeyDown(KeyCode.Space))
            jumpBufferCounter = jumpBufferTime;

        if (Input.GetKeyUp(KeyCode.Space))
            jumpReleased = true;

        if (Input.GetKeyDown(KeyCode.LeftShift))
            dashBufferCounter = dashBufferTime;
    }

    // Apply physics in sync with Unity's physics step
    void FixedUpdate()
    {
        // 1. Ground check (box under the feet)
        isGrounded = Physics2D.OverlapBox(groundCheck.position, groundBoxSize, 0f, groundLayer);

        // "Settled" = on the ground and not rising. This stops the frames right after
        // takeoff (when the box still touches the ground) from refilling jumps.
        bool settled = isGrounded && rb.linearVelocity.y <= 0.01f;

        // 2. Coyote time, air jump refill and dash refill
        if (settled && !isDashing)
        {
            coyoteCounter = coyoteTime;
            airJumpAvailable = true;
            dashAvailable = true;
            transform.rotation = Quaternion.identity;
        }
        else
        {
            coyoteCounter -= Time.fixedDeltaTime;
        }

        // 3. Timers
        jumpBufferCounter -= Time.fixedDeltaTime;
        dashBufferCounter -= Time.fixedDeltaTime;
        dashCooldownCounter -= Time.fixedDeltaTime;

        if (knockbackCounter > 0f)
        {
            knockbackCounter -= Time.fixedDeltaTime;
            return;
        }

        // 4. Start a dash
        if (!isDashing && dashBufferCounter > 0f && dashAvailable && dashCooldownCounter <= 0f)
        {
            StartDash();
        }

        // 5. While dashing: ignore everything else and fly straight
        if (isDashing)
        {
            dashTimer -= Time.fixedDeltaTime;

            if (dashTimer > 0f)
            {
                rb.linearVelocity = new Vector2(dashDirection * dashSpeed, 0f);
                jumpReleased = false; // don't let a release during the dash cut the next jump
                return;
            }

            EndDash();
        }

        // 6. Horizontal movement
        rb.linearVelocity = new Vector2(moveInput * moveSpeed, rb.linearVelocity.y);
        
        if (dashExitCounter > 0f)
            dashExitCounter -= Time.fixedDeltaTime;   // keep the dash momentum for a moment
        else
            rb.linearVelocity = new Vector2(moveInput * moveSpeed, rb.linearVelocity.y);

        // 7. Jumping
        if (jumpBufferCounter > 0f)
        {
            if (coyoteCounter > 0f)
            {
                // Normal jump (also works shortly after walking off a ledge)
                Jump(jumpForce);
                coyoteCounter = 0f;
                jumpBufferCounter = 0f;
                anim.SetBool("hasDoubleJumped", false);
            }
            else if (airJumpAvailable && !IsLandingSoon())
            {
                // Air jump (double jump)
                Jump(airJumpForce);
                airJumpAvailable = false;
                jumpBufferCounter = 0f;

                anim.SetTrigger("DoubleJump");
                anim.SetBool("hasDoubleJumped", true);

                if (isGrounded)
                {
                    anim.SetBool("hasDoubleJumped", false);
                }
                if (doubleJumpDustPrefab != null)
                {
                    Instantiate(doubleJumpDustPrefab, groundCheck.position, Quaternion.identity);
                }
            }
            // Otherwise the press stays buffered and fires on landing
        }

        // 8. Variable jump height: releasing Space early cuts the jump short
        if (jumpReleased && rb.linearVelocity.y > 0f)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, rb.linearVelocity.y * jumpCutMultiplier);
        }
        jumpReleased = false;

        // 9. Faster falling, with a speed cap
        rb.gravityScale = rb.linearVelocity.y < 0f ? fallGravityScale : defaultGravityScale;

        if (rb.linearVelocity.y < -maxFallSpeed)
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, -maxFallSpeed);
    }

    private void StartDash()
    {
        isDashing = true;
        dashAvailable = false;
        dashTimer = dashDuration;
        dashCooldownCounter = dashCooldown;
        dashBufferCounter = 0f;
        dashDirection = facingDirection;

        anim.SetBool("isDashing", true);

    // Spawn wind-burst behind the character when air-dashing
        if (airDashWindPrefab != null)
        {
        Vector3 spawnPos = dashWindPoint != null ? dashWindPoint.position : transform.position;
        GameObject wind = Instantiate(airDashWindPrefab, spawnPos, Quaternion.identity);
        Vector3 windScale = wind.transform.localScale;
        windScale.x = Mathf.Abs(windScale.x) * dashDirection;
        wind.transform.localScale = windScale;
        }

        rb.gravityScale = 0f; // no falling during the dash, so it travels in a straight line
        rb.linearVelocity = new Vector2(dashDirection * dashSpeed, 0f);
    }

    private void EndDash()
    {
        dashExitCounter = dashExitTime;
        isDashing = false;
        anim.SetBool("isDashing", false);

        // Stop cleanly: keep walking speed if a direction is held, and start with no vertical speed
        float exitSpeed = Mathf.Max(Mathf.Abs(moveInput * moveSpeed), dashSpeed * 0.45f);
        rb.linearVelocity = new Vector2(dashDirection * exitSpeed, 0f);
    }

    public void ApplyKnockback(float direction)
    {
        rb.gravityScale = defaultGravityScale;
        dashExitCounter = 0f;
        jumpReleased = false;
        isDashing = false;
        anim.SetBool("isDashing", false);
        knockbackCounter = knockbackDuration;
        rb.linearVelocity = Vector2.zero;
        rb.linearVelocity = new Vector2(direction * knockbackForce.x, knockbackForce.y);
    }

    // Setting the velocity directly (instead of adding force) cancels any downward speed,
    // so an air jump always feels the same, even in the middle of a fast fall.
    private void Jump(float force)
    {
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, force);
    }

    // True when falling and the ground is just below. In that case a Space press
    // is kept in the buffer so it becomes a normal jump on landing, not a wasted air jump.
    private bool IsLandingSoon()
    {
        if (rb.linearVelocity.y >= 0f) return false;

        Vector2 center = (Vector2)groundCheck.position + Vector2.down * (landingBufferDistance * 0.5f);
        Vector2 size = new Vector2(groundBoxSize.x, groundBoxSize.y + landingBufferDistance);
        return Physics2D.OverlapBox(center, size, 0f, groundLayer);
    }

    // Draws the ground check (green) and the landing buffer area (yellow) in the Scene view
    void OnDrawGizmosSelected()
    {
        if (groundCheck == null) return;

        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(groundCheck.position, groundBoxSize);

        Gizmos.color = Color.yellow;
        Vector3 center = groundCheck.position + Vector3.down * (landingBufferDistance * 0.5f);
        Gizmos.DrawWireCube(center, new Vector3(groundBoxSize.x, groundBoxSize.y + landingBufferDistance, 0f));
    }
}