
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
    private Transform currentPlayer;

    private void Update()
    {
        if (skeletonAI == null)
            return;

        // Detect Player reference changes
        if (currentPlayer != skeletonAI.player)
        {
            currentPlayer = skeletonAI.player;

            playerRb = currentPlayer != null
                ? currentPlayer.GetComponent<Rigidbody2D>()
                : null;

            // Automatically find the new Player's AimPoint
            aimPoint = currentPlayer != null
                ? FindAimPoint(currentPlayer)
                : null;
        }

        if (!skeletonAI.PlayerInRange || aimPoint == null)
            return;

        AimAtPredictedPosition();
    }

    private Transform FindAimPoint(Transform playerTransform)
    {
        Transform[] children =
            playerTransform.GetComponentsInChildren<Transform>(true);

        foreach (Transform child in children)
        {
            if (child.name == "AimPoint")
                return child;
        }

        Debug.LogWarning(
            "AimPoint not found under Player!",
            playerTransform
        );

        return null;
    }

    public Vector2 GetAimDirection()
    {
        if (skeletonAI == null || aimPoint == null)
            return transform.right;

        if (arrowPrefab == null)
            return ((Vector2)aimPoint.position -
                (Vector2)transform.position).normalized;

        if (arrowRb == null)
            arrowRb = arrowPrefab.GetComponent<Rigidbody2D>();

        if (arrowRb == null)
            return ((Vector2)aimPoint.position -
                (Vector2)transform.position).normalized;

        Vector2 playerPosition = aimPoint.position;
        Vector2 playerVelocity = Vector2.zero;

        if (playerRb != null)
            playerVelocity = playerRb.linearVelocity;

        Skeleton2Arrow arrow =
            arrowPrefab.GetComponent<Skeleton2Arrow>();

        if (arrow == null || arrow.speed <= 0f)
            return (playerPosition -
                (Vector2)transform.position).normalized;

        float arrowSpeed = arrow.speed;

        Vector2 gravity =
            Physics2D.gravity * arrowRb.gravityScale;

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

            flightTime =
                requiredDisplacement.magnitude / arrowSpeed;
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

        transform.rotation =
            Quaternion.Euler(0f, 0f, angle);
    }
}
