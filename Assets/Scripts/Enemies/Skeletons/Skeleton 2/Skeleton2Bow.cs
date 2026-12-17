using UnityEngine;

public class Skeleton2Bow : MonoBehaviour
{
    [Header("References")]
    public Transform aimPoint;
    public Skeleton2AI skeletonAI;
    public GameObject arrowPrefab;

    [Header("Prediction Settings")]
    [Range(1, 5)]
    public int predictionIterations = 3;

    private Rigidbody2D playerRb;
    private Rigidbody2D arrowRb;

    private void Start()
    {
        if (skeletonAI != null && skeletonAI.player != null)
        {
            playerRb = skeletonAI.player.GetComponent<Rigidbody2D>();
        }

        if (arrowPrefab != null)
        {
            arrowRb = arrowPrefab.GetComponent<Rigidbody2D>();
        }
    }

    private void Update()
    {
        if (skeletonAI == null || !skeletonAI.PlayerInRange)
            return;

        AimAtPredictedPosition();
    }

    public Vector2 GetAimDirection()
    {
        if (skeletonAI == null || aimPoint == null)
            return transform.right;

        if (arrowRb == null)
            return ((Vector2)aimPoint.position -
                (Vector2)transform.position).normalized;

        Vector2 playerPosition = aimPoint.position;

        Vector2 playerVelocity = Vector2.zero;

        if (playerRb != null)
            playerVelocity = playerRb.linearVelocity;

        float arrowSpeed =
            arrowPrefab.GetComponent<Skeleton2Arrow>().speed;

        Vector2 gravity = Physics2D.gravity * arrowRb.gravityScale;

        float flightTime = Vector2.Distance(
            transform.position,
            playerPosition
        ) / arrowSpeed;

        Vector2 predictedPosition = playerPosition;

        for (int i = 0; i < predictionIterations; i++)
        {
            predictedPosition =
                playerPosition + playerVelocity * flightTime;

            Vector2 requiredDisplacement =
                predictedPosition - (Vector2)transform.position
                - 0.5f * gravity * flightTime * flightTime;

            flightTime = requiredDisplacement.magnitude / arrowSpeed;
        }

        Vector2 finalDisplacement =
            predictedPosition - (Vector2)transform.position
            - 0.5f * gravity * flightTime * flightTime;

        return finalDisplacement.normalized;
    }

    private void AimAtPredictedPosition()
    {
        Vector2 direction = GetAimDirection();

        float angle = Mathf.Atan2(
            direction.y,
            direction.x
        ) * Mathf.Rad2Deg;

        transform.rotation = Quaternion.Euler(0f, 0f, angle);
    }
}