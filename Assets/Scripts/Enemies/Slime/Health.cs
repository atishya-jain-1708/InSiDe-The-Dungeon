using UnityEngine;
using UnityEngine.Events;

public class Health : MonoBehaviour
{
    [Header("Health")]
    [SerializeField] private int maxHealth = 3;

    [Header("Damage Rules")]
    [SerializeField] private float invincibilityTime = 0f;  // seconds of immunity after a hit (use ~1 for the player, 0 for enemies)
    [SerializeField] private bool destroyOnDeath = true;    // untick for the player, so you can handle death yourself

    [Header("Events")]
    public UnityEvent onDamaged;   // hook up hurt animation, sound, health bar, etc. in the Inspector
    public UnityEvent onDied;      // hook up death animation, loot, game over, etc.

    private int currentHealth;
    private bool isDead;
    private float invincibleUntil;

    // Read-only access for other scripts (for example a health bar)
    public int CurrentHealth => currentHealth;
    public int MaxHealth => maxHealth;
    public bool IsDead => isDead;

    void Awake()
    {
        currentHealth = maxHealth;
    }

    public void TakeDamage(int amount)
    {
        // Ignore hits on something already dead or still in its invincibility window
        if (isDead || Time.time < invincibleUntil) return;

        currentHealth = Mathf.Max(0, currentHealth - amount);
        invincibleUntil = Time.time + invincibilityTime;

        onDamaged.Invoke();

        if (currentHealth == 0)
            Die();
    }

    public void Heal(int amount)
    {
        if (isDead) return;

        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
    }

    private void Die()
    {
        isDead = true;
        onDied.Invoke();

        if (destroyOnDeath)
            Destroy(gameObject);
    }

    // Testing helper: in Play mode, click the three dots on this component and choose "Test Damage"
    [ContextMenu("Test Damage")]
    private void TestDamage()
    {
        TakeDamage(1);
    }
}