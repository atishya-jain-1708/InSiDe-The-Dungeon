// Assets/Scripts/Boss/Arena/SoulFireGrate.cs
// Phase-2 floor hazard: glows as a warning, erupts in soul-fire, cools down, repeats.
// Damages the player through the team's Health (the player's invincibility time stops repeat hits).

using System.Collections;
using UnityEngine;

public class SoulFireGrate : MonoBehaviour
{
    [SerializeField] private SpriteRenderer warning;
    [SerializeField] private GameObject fire;          // animated fire sprite
    [SerializeField] private Collider2D damageZone;    // trigger on this object
    [SerializeField] private int damage = 1;
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private float warnTime = 1.5f;
    [SerializeField] private float burnTime = 3f;
    [SerializeField] private float coolTime = 5.5f;

    private Coroutine cycle;
    private bool burning;

    private void Awake() => SetParts(false, false);

    public void SetActive(bool on, float startDelay = 0f)
    {
        if (cycle != null) StopCoroutine(cycle);
        cycle = null;
        SetParts(false, false);
        if (on && isActiveAndEnabled) cycle = StartCoroutine(Cycle(startDelay));
    }

    private IEnumerator Cycle(float delay)
    {
        yield return new WaitForSeconds(1f + delay);
        while (true)
        {
            SetParts(true, false);
            for (float t = 0f; t < warnTime; t += Time.deltaTime)
            {
                if (warning != null)
                {
                    Color c = warning.color;
                    c.a = 0.35f + 0.65f * Mathf.Abs(Mathf.Sin(t * 9f));
                    warning.color = c;
                }
                yield return null;
            }
            SetParts(false, true);
            yield return new WaitForSeconds(burnTime);
            SetParts(false, false);
            yield return new WaitForSeconds(coolTime);
        }
    }

    private void SetParts(bool warn, bool burn)
    {
        burning = burn;
        if (warning != null) warning.enabled = warn;
        if (fire != null) fire.SetActive(burn);
        if (damageZone != null) damageZone.enabled = burn;
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (!burning) return;
        GameObject who = other.attachedRigidbody != null ? other.attachedRigidbody.gameObject : other.gameObject;
        if (who.CompareTag(playerTag) && who.TryGetComponent(out Health health))
            health.TakeDamage(damage, transform);
    }
}
