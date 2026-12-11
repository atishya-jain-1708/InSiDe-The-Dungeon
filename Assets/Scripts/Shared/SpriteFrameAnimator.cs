// Assets/Scripts/Shared/SpriteFrameAnimator.cs
// Plays a list of sprites. Used for projectiles and effects so they don't each need an Animator Controller.

using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class SpriteFrameAnimator : MonoBehaviour
{
    public Sprite[] frames;
    public float fps = 12f;
    public bool loop = true;
    public bool randomStart = true;

    private SpriteRenderer sr;
    private float t;

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
    }

    private void OnEnable()
    {
        t = (randomStart && frames != null && frames.Length > 0) ? Random.Range(0f, frames.Length / Mathf.Max(0.01f, fps)) : 0f;
    }

    private void Update()
    {
        if (frames == null || frames.Length == 0) return;
        t += Time.deltaTime;
        int i = Mathf.FloorToInt(t * fps);
        i = loop ? i % frames.Length : Mathf.Min(i, frames.Length - 1);
        sr.sprite = frames[i];
    }
}
