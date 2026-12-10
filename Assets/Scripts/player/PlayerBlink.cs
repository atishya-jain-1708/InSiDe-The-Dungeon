using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Health))]
public class PlayerBlink : MonoBehaviour
{
    [SerializeField] private float blinkInterval = 0.1f;   // seconds the sprite stays visible/hidden each time

    private Health health;
    private SpriteRenderer spriteRenderer;
    private Coroutine blinkRoutine;

    void Awake()
    {
        health = GetComponent<Health>();
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
    }

    // Subscribe to the damage event in code, so no Inspector hookup is needed
    void OnEnable()
    {
        health.onDamaged.AddListener(OnDamaged);
    }

    void OnDisable()
    {
        health.onDamaged.RemoveListener(OnDamaged);

        if (blinkRoutine != null)
            StopCoroutine(blinkRoutine);

        if (spriteRenderer != null)
            spriteRenderer.enabled = true;   // never leave the player invisible
    }

    private void OnDamaged(Transform attacker)
    {
        // No invincibility means nothing to show
        if (health.InvincibilityTime <= 0f || health.IsDead) return;

        if (blinkRoutine != null)
            StopCoroutine(blinkRoutine);

        blinkRoutine = StartCoroutine(BlinkRoutine());
    }

    private IEnumerator BlinkRoutine()
    {
        // Uses the same clock as Health's invincibility, so the blink ends exactly when it does
        float endTime = Time.time + health.InvincibilityTime;

        while (Time.time < endTime)
        {
            spriteRenderer.enabled = !spriteRenderer.enabled;
            yield return new WaitForSeconds(blinkInterval);
        }

        spriteRenderer.enabled = true;
        blinkRoutine = null;
    }
}