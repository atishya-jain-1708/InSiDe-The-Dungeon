// Assets/Scripts/Boss/Arena/OneWayPlatform.cs
// Bone bridge. Unity's PlatformEffector2D lets the player jump up through it from below.
// Standing on it and pressing Down (S or Down arrow) drops through it.

using System.Collections;
using UnityEngine;

[RequireComponent(typeof(PlatformEffector2D))]
public class OneWayPlatform : MonoBehaviour
{
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private float dropTime = 0.35f;

    private Collider2D col;
    private bool dropping;

    private void Awake()
    {
        col = GetComponent<Collider2D>();
        col.usedByEffector = true;
        PlatformEffector2D effector = GetComponent<PlatformEffector2D>();
        effector.useOneWay = true;
        effector.surfaceArc = 160f;
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        if (dropping) return;
        GameObject who = collision.rigidbody != null ? collision.rigidbody.gameObject : collision.gameObject;
        if (!who.CompareTag(playerTag)) return;
        if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow))
            StartCoroutine(Drop(collision.collider));
    }

    private IEnumerator Drop(Collider2D playerCollider)
    {
        dropping = true;
        Physics2D.IgnoreCollision(col, playerCollider, true);
        yield return new WaitForSeconds(dropTime);
        if (playerCollider != null) Physics2D.IgnoreCollision(col, playerCollider, false);
        dropping = false;
    }
}
