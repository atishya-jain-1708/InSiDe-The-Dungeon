using UnityEngine;

public class Skeleton1Death : MonoBehaviour
{
    [Header("Death Settings")]
    public float destroyAfterDeath = 0.2f;

    private Skeleton1AI skeletonAI;
    private Skeleton1Combat skeletonCombat;
    private BoneBreakingEffect boneBreakingEffect;
    private Skeleton1DamageEffect damageEffect;

    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private Collider2D enemyCollider;

    private bool isDead;

    private void Awake()
    {
        skeletonAI = GetComponent<Skeleton1AI>();
        skeletonCombat = GetComponent<Skeleton1Combat>();
        boneBreakingEffect = GetComponent<BoneBreakingEffect>();
        damageEffect = GetComponent<Skeleton1DamageEffect>();

        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        enemyCollider = GetComponent<Collider2D>();
    }

    public void HandleDeath()
    {
        if (isDead)
            return;

        isDead = true;

        Debug.Log("Skeleton1 has been defeated!");

        if (damageEffect != null)
            damageEffect.StopFlash();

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
            spriteRenderer.enabled = false;

        if (enemyCollider != null)
            enemyCollider.enabled = false;

        Destroy(gameObject, destroyAfterDeath);
    }
}