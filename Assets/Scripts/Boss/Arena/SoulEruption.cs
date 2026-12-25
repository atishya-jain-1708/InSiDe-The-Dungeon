// Assets/Scripts/Boss/Arena/SoulEruption.cs
// One soul-fire eruption (phase 2): a glowing warning on the floor, then a pillar of fire that hurts.
// Spawned by SoulEruptions; removes itself when done.

using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class SoulEruption : MonoBehaviour
{
    [SerializeField] private GameObject warning;      // child: floor glow
    [SerializeField] private GameObject pillar;       // child: fire column
    [SerializeField] private string playerTag = "Player";

    private Collider2D zone;
    private int damage;

    private void Awake()
    {
        zone = GetComponent<Collider2D>();
        zone.isTrigger = true;
        zone.enabled = false;
    }

    public void Begin(float warnTime, float burnTime, int dmg)
    {
        damage = dmg;
        StartCoroutine(Run(warnTime, burnTime));
    }

    private IEnumerator Run(float warnTime, float burnTime)
    {
        if (warning != null) warning.SetActive(true);
        if (pillar != null) pillar.SetActive(false);
        yield return new WaitForSeconds(warnTime);
        if (warning != null) warning.SetActive(false);
        if (pillar != null) pillar.SetActive(true);
        zone.enabled = true;
        yield return new WaitForSeconds(burnTime);
        Destroy(gameObject);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        GameObject who = other.attachedRigidbody != null ? other.attachedRigidbody.gameObject : other.gameObject;
        if (!who.CompareTag(playerTag)) return;
        if (who.TryGetComponent(out Health health) && !health.IsDead) health.TakeDamage(damage, transform);
    }
}
