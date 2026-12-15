using UnityEngine;
using System.Collections;

public class Skeleton1Spawner : MonoBehaviour
{
    [Header("Skeleton Settings")]
    public GameObject skeletonPrefab;

    [Header("Spawn Settings")]
    public Transform spawnPoint;
    public float emergenceDistance = 1.5f;
    public float emergenceDuration = 1.2f;

    [Header("Testing")]
    public KeyCode spawnKey = KeyCode.K;

    private void Update()
    {
        // Temporary keyboard control for testing.
        if (Input.GetKeyDown(spawnKey))
        {
            SpawnSkeleton();
        }
    }

    public void SpawnSkeleton()
    {
        if (skeletonPrefab == null || spawnPoint == null)
        {
            Debug.LogError("Skeleton prefab or Spawn Point is missing!");
            return;
        }

        GameObject skeleton = Instantiate(
            skeletonPrefab,
            spawnPoint.position,
            Quaternion.identity
        );

        StartCoroutine(EmergeFromGround(skeleton));
    }

    private IEnumerator EmergeFromGround(GameObject skeleton)
    {
        Skeleton1AI ai = skeleton.GetComponent<Skeleton1AI>();
        Rigidbody2D rb = skeleton.GetComponent<Rigidbody2D>();
        Collider2D col = skeleton.GetComponent<Collider2D>();

        if (ai == null || rb == null || col == null)
        {
            Debug.LogError("Skeleton is missing a required component!");
            Destroy(skeleton);
            yield break;
        }

        // Disable AI and physics collisions during emergence.
        ai.DeactivateSkeleton();
        col.enabled = false;

        rb.bodyType = RigidbodyType2D.Kinematic;

        Vector3 finalPosition = spawnPoint.position;

        Vector3 startPosition = finalPosition +
                                Vector3.down * emergenceDistance;

        skeleton.transform.position = startPosition;

        float elapsedTime = 0f;

        while (elapsedTime < emergenceDuration)
        {
            elapsedTime += Time.deltaTime;

            float progress = Mathf.Clamp01(
                elapsedTime / emergenceDuration
            );

            skeleton.transform.position = Vector3.Lerp(
                startPosition,
                finalPosition,
                progress
            );

            yield return null;
        }

        skeleton.transform.position = finalPosition;

        // Restore physics.
        rb.bodyType = RigidbodyType2D.Dynamic;
        col.enabled = true;

        // Activate enemy AI.
        ai.ActivateSkeleton();

        Debug.Log("Skeleton1 emergence completed!");
    }
}