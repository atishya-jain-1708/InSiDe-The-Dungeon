// Assets/Scripts/Shared/DamageSource.cs
// Put this on anything that deals damage (sword hitbox, fireball, arrow...).
// Systems like the boss barrier read it to know WHAT hit them. Only Fire breaks the barrier.
// Damage itself still goes through the team's Health.TakeDamage(amount, attacker).

using UnityEngine;

public enum DamageType { Physical, Fire }

public class DamageSource : MonoBehaviour
{
    public DamageType type = DamageType.Physical;

    [Tooltip("Destroy this object when something blocks it (e.g. a fireball hitting the boss barrier). " +
             "Turn this OFF for a sword hitbox.")]
    public bool destroyWhenBlocked = true;

    public void Block()
    {
        if (destroyWhenBlocked) Destroy(gameObject);
    }
}
