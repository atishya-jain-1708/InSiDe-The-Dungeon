// Assets/Scripts/Shared/SpriteFrameAnimator.cs
// Plays a list of sprites on this object's SpriteRenderer at a fixed frame rate.
// Used for small effects (orbs, barrier, shockwaves, dust...). Can remove its object after one play.

using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class SpriteFrameAnimator : MonoBehaviour
{
    public Sprite[] frames;
    public float fps = 12f;
    public bool loop = true;
    public bool randomStart = true;
    [Tooltip("For one-shot effects: destroy this object after the last frame.")]
    public bool destroyWhenDone;

    private SpriteRenderer sr;
    private float t;

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
    }

    private void OnEnable()
    {
        t = (randomStart && loop && frames != null && frames.Length > 0) ? Random.Range(0f, frames.Length / Mathf.Max(0.01f, fps)) : 0f;
        if (frames != null && frames.Length > 0 && sr != null) sr.sprite = frames[0];
    }

    private void Update()
    {
        if (frames == null || frames.Length == 0) return;
        t += Time.deltaTime;
        int i = Mathf.FloorToInt(t * fps);
        if (!loop && i >= frames.Length && destroyWhenDone)
        {
            Destroy(gameObject);
            return;
        }
        i = loop ? i % frames.Length : Mathf.Min(i, frames.Length - 1);
        sr.sprite = frames[i];
    }
}
