
using System.Collections;
using UnityEngine;

public class Skeleton2SpawnEffect : MonoBehaviour
{
    [Header("Blink Settings")]
    public float blinkDuration = 1.5f;
    public float blinkInterval = 0.15f;

    private SpriteRenderer spriteRenderer;
    private Skeleton2AI ai;
    private Skeleton2Shooting shooting;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        ai = GetComponentInChildren<Skeleton2AI>();
        shooting = GetComponentInChildren<Skeleton2Shooting>();
    }

    private void Start()
    {
        StartCoroutine(BlinkEffect());
    }

    private IEnumerator BlinkEffect()
    {
        if (ai != null)
            ai.enabled = false;

        if (shooting != null)
            shooting.enabled = false;

        float elapsed = 0f;

        while (elapsed < blinkDuration)
        {
            spriteRenderer.enabled = !spriteRenderer.enabled;

            yield return new WaitForSeconds(blinkInterval);

            elapsed += blinkInterval;
        }

        spriteRenderer.enabled = true;

        if (ai != null)
            ai.enabled = true;

        if (shooting != null)
            shooting.enabled = true;
    }
}
