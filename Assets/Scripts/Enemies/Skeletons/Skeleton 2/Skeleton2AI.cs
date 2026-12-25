
using UnityEngine;

public class Skeleton2AI : MonoBehaviour
{
    [Header("Player Detection")]
    public Transform player;
    public float detectionRange = 10f;

    [SerializeField] private bool playerInRange;

    public bool PlayerInRange => playerInRange;

    private void Start()
    {
        FindPlayer();
    }

    private void Update()
    {
        DetectPlayer();
    }

    private void FindPlayer()
    {
        if (player == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");

            if (playerObject != null)
                player = playerObject.transform;
        }
    }

    private void DetectPlayer()
    {
        if (player == null)
        {
            FindPlayer();
            playerInRange = false;
            return;
        }

        float distance = Vector2.Distance(
            transform.position,
            player.position
        );

        playerInRange = distance <= detectionRange;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRange);
    }
}
