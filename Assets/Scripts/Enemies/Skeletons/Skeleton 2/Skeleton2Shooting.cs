using UnityEngine;

public class Skeleton2Shooting : MonoBehaviour
{
    [Header("References")]
    public Skeleton2AI skeletonAI;
    public Skeleton2Bow skeletonBow;
    public GameObject arrowPrefab;
    public Transform firePoint;

    [Header("Shooting Settings")]
    public float shootCooldown = 2f;

    [Header("Accuracy Settings")]
    [Range(0f, 30f)]
    public float aimingError = 5f;

    private float nextShootTime;

    private void Update()
    {
        if (skeletonAI == null || skeletonBow == null)
            return;

        if (!skeletonAI.PlayerInRange)
            return;

        if (Time.time < nextShootTime)
            return;

        ShootArrow();

        nextShootTime = Time.time + shootCooldown;
    }

    private void ShootArrow()
    {
        if (arrowPrefab == null || firePoint == null)
            return;

        GameObject arrowObject = Instantiate(
            arrowPrefab,
            firePoint.position,
            firePoint.rotation
        );

        Skeleton2Arrow arrow =
            arrowObject.GetComponent<Skeleton2Arrow>();

        if (arrow == null)
        {
            Debug.LogError("Skeleton2Arrow component missing!");
            Destroy(arrowObject);
            return;
        }

        // Identify the Skeleton2 that fired this arrow
        arrow.SetOwner(transform);

        // Get predicted shooting direction
        Vector2 shootDirection = skeletonBow.GetAimDirection();

        // Apply adjustable aiming error
        float randomError = Random.Range(-aimingError, aimingError);

        shootDirection = Quaternion.Euler(0f, 0f, randomError)
            * shootDirection;

        // Launch arrow
        arrow.Launch(shootDirection);
    }
}