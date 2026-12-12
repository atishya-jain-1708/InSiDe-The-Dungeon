using UnityEngine;

public class WitchAI : MonoBehaviour
{
    [Header("Detection")]
    [SerializeField] private float detectionRange = 15f;

    [Header("Attack")]
    [SerializeField] private GameObject poisonBottle;
    [SerializeField] private Transform throwPoint;
    [SerializeField] private float attackCooldown = 2f;

    [Header("Throw Movement")]
    [SerializeField] private float minSpeed = 7f;
    [SerializeField] private float maxSpeed = 15f;
    [SerializeField] private float minAngle = 20f;
    [SerializeField] private float maxAngle = 45f;

    [Header("Facing")]
    [SerializeField] private float throwPointOffset = 0.5f;

    private Transform player;
    private SpriteRenderer sr;
    private float nextAttackTime;

    void Start()
    {
        sr = GetComponent<SpriteRenderer>();

        GameObject playerObject =
            GameObject.FindGameObjectWithTag("Player");

        if (playerObject != null)
            player = playerObject.transform;
    }

    void Update()
    {
        if (player == null || poisonBottle == null ||
            throwPoint == null)
            return;

        float distance =
            Vector2.Distance(transform.position, player.position);

        if (distance <= detectionRange)
        {
            FacePlayer();

            if (Time.time >= nextAttackTime)
            {
                ThrowBottle();
                nextAttackTime = Time.time + attackCooldown;
            }
        }
    }

    private void FacePlayer()
    {
        bool playerOnRight =
            player.position.x > transform.position.x;

        if (sr != null)
            sr.flipX = !playerOnRight;

        Vector3 localPosition = throwPoint.localPosition;

        localPosition.x = playerOnRight
            ? throwPointOffset
            : -throwPointOffset;

        throwPoint.localPosition = localPosition;
    }

    private void ThrowBottle()
    {
        GameObject bottle = Instantiate(
            poisonBottle,
            throwPoint.position,
            Quaternion.identity
        );

        Rigidbody2D bottleRb =
            bottle.GetComponent<Rigidbody2D>();

        if (bottleRb == null)
            return;

        float gravity =
            Physics2D.gravity.magnitude *
            bottleRb.gravityScale;

        Vector2 difference =
            (Vector2)player.position -
            (Vector2)throwPoint.position;

        float horizontalDistance = Mathf.Abs(difference.x);
        float verticalDistance = difference.y;

        // Choose angle and speed based on distance
        float distancePercent =
            Mathf.Clamp01(horizontalDistance / detectionRange);

        float angle = Mathf.Lerp(
            minAngle,
            maxAngle,
            distancePercent
        );

        float speed = Mathf.Lerp(
            minSpeed,
            maxSpeed,
            distancePercent
        );

        float angleRad = angle * Mathf.Deg2Rad;

        float horizontalSpeed =
            speed * Mathf.Cos(angleRad);

        float verticalSpeed =
            speed * Mathf.Sin(angleRad);

        // Adjust vertical speed to account for Player height
        float flightTime =
            horizontalDistance / horizontalSpeed;

        verticalSpeed =
            (verticalDistance +
            0.5f * gravity * flightTime * flightTime) /
            flightTime;

        float directionX =
            player.position.x > throwPoint.position.x ? 1f : -1f;

        Vector2 launchVelocity = new Vector2(
            directionX * horizontalSpeed,
            verticalSpeed
        );

        bottleRb.linearVelocity = launchVelocity;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, detectionRange);
    }
}

