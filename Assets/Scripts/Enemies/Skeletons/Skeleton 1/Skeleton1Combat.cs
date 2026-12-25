
using UnityEngine;

public class Skeleton1Combat : MonoBehaviour
{
    [Header("Contact Damage Settings")]
    public int contactDamage = 1;
    public float damageCooldown = 1.5f;

    private float nextDamageTime;

    private void OnTriggerStay2D(Collider2D other)
    {
        if (Time.time < nextDamageTime)
            return;

        Health playerHealth =
            other.GetComponentInParent<Health>();

        if (playerHealth == null)
            return;

        playerHealth.TakeDamage(contactDamage, transform);

        nextDamageTime = Time.time + damageCooldown;
    }
}
