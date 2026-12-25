using UnityEngine;
using System.Collections;

public class Skeleton1Health : MonoBehaviour
{
    [Header("Health Settings")]
    public int maxHealth = 100;

    [Header("Damage Feedback")]
    public float flashDuration = 0.1f;
    public float knockbackForce = 5f;

    [Header("Death Settings")]
    public float destroyAfterDeath = 0.2f;

    private int currentHealth;
    private bool isDead = false;

    private Skeleton1AI skeletonAI;
    private Skeleton1Combat skeletonCombat;
    private BoneBreakingEffect boneBreakingEffect;

    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private Collider2D enemyCollider;

    private Color originalColor;
    private Coroutine flashCoroutine;

    private void Awake()
    {
        currentHealth = maxHealth;

        skeletonAI = GetComponent<Skeleton1AI>();
        skeletonCombat = GetComponent<Skeleton1Combat>();
        boneBreakingEffect = GetComponent<BoneBreakingEffect>();

        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        enemyCollider = GetComponent<Collider2D>();

        if (spriteRenderer != null)
            originalColor = spriteRenderer.color;
    }

    public void TakeDamage(int damage, Transform attacker)
    {
        if (isDead || damage <= 0)
            return;

        currentHealth -= damage;
        currentHealth = Mathf.Max(currentHealth, 0);

        Debug.Log("Skeleton1 Health: " + currentHealth);

        if (currentHealth <= 0)
        {
            Die();
            return;
        }

        if (flashCoroutine != null)
            StopCoroutine(flashCoroutine);

        flashCoroutine = StartCoroutine(DamageFlash());

        ApplyKnockback(attacker);
    }

    public void TakeDamage(int damage)
    {
        TakeDamage(damage, null);
    }

    private IEnumerator DamageFlash()
    {
        if (spriteRenderer == null)
            yield break;

        spriteRenderer.color = Color.red;

        yield return new WaitForSeconds(flashDuration);

        if (spriteRenderer != null)
            spriteRenderer.color = originalColor;

        flashCoroutine = null;
    }

    private void ApplyKnockback(Transform attacker)
    {
        if (rb == null || attacker == null)
            return;

        float direction = Mathf.Sign(
            transform.position.x - attacker.position.x
        );

        if (direction == 0)
            direction = 1;

        rb.linearVelocity = new Vector2(
            direction * knockbackForce,
            rb.linearVelocity.y
        );
    }

    private void Die()
    {
        if (isDead)
            return;

        isDead = true;

        Debug.Log("Skeleton1 has been defeated!");

        if (flashCoroutine != null)
            StopCoroutine(flashCoroutine);

        if (skeletonAI != null)
            skeletonAI.DeactivateSkeleton();

        if (skeletonCombat != null)
            skeletonCombat.enabled = false;

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
            rb.simulated = false;
        }

        if (boneBreakingEffect != null)
            boneBreakingEffect.PlayEffect();

        if (spriteRenderer != null)
        {
            spriteRenderer.color = originalColor;
            spriteRenderer.enabled = false;
        }

        if (enemyCollider != null)
            enemyCollider.enabled = false;

        Destroy(gameObject, destroyAfterDeath);
    }

    public bool IsDead => isDead;
    public int CurrentHealth => currentHealth;

    [ContextMenu("Test Damage (25)")]
    private void TestDamage()
    {
        TakeDamage(25);
    }
}