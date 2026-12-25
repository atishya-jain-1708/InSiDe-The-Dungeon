using UnityEngine;
using System.Collections;

public class Skeleton1DamageEffect : MonoBehaviour
{
    [Header("Damage Feedback")]
    public float flashDuration = 0.15f;
    public float knockbackForce = 5f;

    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;

    private Color originalColor;
    private Coroutine flashCoroutine;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();

        if (spriteRenderer != null)
            originalColor = spriteRenderer.color;
        else
            Debug.LogError("Skeleton1 SpriteRenderer not found!");
    }

    public void HandleDamage(Transform attacker)
    {
        Debug.Log("Skeleton1 Damage Effect Called!");

        if (spriteRenderer != null)
        {
            if (flashCoroutine != null)
                StopCoroutine(flashCoroutine);

            flashCoroutine = StartCoroutine(DamageFlash());
        }

        ApplyKnockback(attacker);
    }

    private IEnumerator DamageFlash()
    {
        spriteRenderer.color = Color.red;

        yield return new WaitForSeconds(flashDuration);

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

    public void StopFlash()
    {
        if (flashCoroutine != null)
        {
            StopCoroutine(flashCoroutine);
            flashCoroutine = null;
        }

        if (spriteRenderer != null)
            spriteRenderer.color = originalColor;
    }
}