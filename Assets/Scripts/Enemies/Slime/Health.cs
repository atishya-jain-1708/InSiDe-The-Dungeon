using UnityEngine;
using UnityEngine.Events;

public class Health : MonoBehaviour
{
    [Header("Health")]
    [SerializeField] private int maxHealth = 3;

    [Header("Damage Rules")]
    [SerializeField] private float invincibilityTime = 0f;
    [SerializeField] private bool destroyOnDeath = true;

    [Header("Events")]
    public UnityEvent<Transform> onDamaged; // Passes the attacker's Transform (or null)
    public UnityEvent onDied;

    private int currentHealth;
    private bool isDead;
    private float invincibleUntil;
    public float InvincibilityTime => invincibilityTime;
    public UnityEvent onHealthChanged;

    public int CurrentHealth => currentHealth;
    public int MaxHealth => maxHealth;
    public bool IsDead => isDead;

    void Awake()
    {
        currentHealth = maxHealth;
    }

    // Overload for damage sources without a physical attacker (e.g. poison, fall damage)
    public void TakeDamage(int amount)
    {
        TakeDamage(amount, null);
    }

    // Main damage method that passes the attacker's Transform
    public void TakeDamage(int amount, Transform attacker)
    {
        if (isDead || Time.time < invincibleUntil) return;

        currentHealth = Mathf.Max(0, currentHealth - amount);
        onHealthChanged.Invoke();
        invincibleUntil = Time.time + invincibilityTime;

        onDamaged.Invoke(attacker);

        if (currentHealth == 0)
            Die();
    }

    public void Heal(int amount)
    {
        if (isDead) return;

        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
        onHealthChanged.Invoke();
    }

    private void Die()
    {
        isDead = true;
        onDied.Invoke();

        if (destroyOnDeath)
            Destroy(gameObject);
    }

    [ContextMenu("Test Damage")]
    private void TestDamage()
    {
        TakeDamage(1);
    }
}