
using UnityEngine;

public class PoisonCloud : MonoBehaviour
{
    [Header("Effect Settings")]
    [SerializeField] private float lifeTime = 2f;
    [SerializeField] private float startSize = 0.3f;
    [SerializeField] private float endSize = 1.5f;

    private SpriteRenderer sr;
    private float timer;

    private Color originalColor;

    void Start()
    {
        sr = GetComponent<SpriteRenderer>();

        if (sr != null)
            originalColor = sr.color;

        transform.localScale = Vector3.one * startSize;
    }

    void Update()
    {
        timer += Time.deltaTime;

        float progress = Mathf.Clamp01(timer / lifeTime);

        // Expand poison cloud
        float size = Mathf.Lerp(startSize, endSize, progress);
        transform.localScale = Vector3.one * size;

        // Fade poison cloud
        if (sr != null)
        {
            Color color = originalColor;
            color.a = Mathf.Lerp(originalColor.a, 0f, progress);
            sr.color = color;
        }

        // Destroy after lifetime
        if (timer >= lifeTime)
        {
            Destroy(gameObject);
        }
    }
}

