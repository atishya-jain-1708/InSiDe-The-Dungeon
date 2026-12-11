// Assets/Scripts/Boss/Arena/CrumblingPlatform.cs
// Shakes and breaks shortly after the player lands on it, then reforms.
// Also has a OneWayPlatform, so you can jump up through it from below.

using System.Collections;
using UnityEngine;

public class CrumblingPlatform : MonoBehaviour
{
    [SerializeField] private Collider2D solid;
    [SerializeField] private SpriteRenderer visual;
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private float breakDelay = 0.9f;
    [SerializeField] private float returnDelay = 3f;

    private bool breaking;
    private Vector3 visualHome;

    private void Awake()
    {
        if (visual != null) visualHome = visual.transform.localPosition;
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (breaking || solid == null) return;
        GameObject who = collision.rigidbody != null ? collision.rigidbody.gameObject : collision.gameObject;
        if (!who.CompareTag(playerTag)) return;
        // only when the player lands on top, not when bumping it from below or the side
        if (collision.collider.bounds.min.y >= solid.bounds.max.y - 0.15f)
            StartCoroutine(Crumble());
    }

    private IEnumerator Crumble()
    {
        breaking = true;
        for (float t = 0f; t < breakDelay; t += Time.deltaTime)
        {
            if (visual != null) visual.transform.localPosition = visualHome + (Vector3)(Random.insideUnitCircle * 0.06f);
            yield return null;
        }
        if (visual != null) { visual.transform.localPosition = visualHome; visual.enabled = false; }
        if (solid != null) solid.enabled = false;
        yield return new WaitForSeconds(returnDelay);
        Restore();
    }

    public void Restore()
    {
        StopAllCoroutines();
        breaking = false;
        if (visual != null) { visual.enabled = true; visual.transform.localPosition = visualHome; }
        if (solid != null) solid.enabled = true;
    }
}
