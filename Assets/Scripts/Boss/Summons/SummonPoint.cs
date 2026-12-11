// Assets/Scripts/Boss/Summons/SummonPoint.cs
// A place where the boss can raise a skeleton.
// Graves are on the floor (sword skeletons). Alcoves are on the high ledges (bow skeletons, phase 2 only).

using UnityEngine;

public class SummonPoint : MonoBehaviour
{
    public enum Kind { Grave, Alcove }

    public Kind kind = Kind.Grave;
    [SerializeField] private SpriteRenderer glow;      // pulses while a skeleton is about to rise

    public bool Busy { get; set; }

    private float glowUntil;

    private void Awake()
    {
        if (glow != null) glow.enabled = false;
    }

    public void Telegraph(float seconds)
    {
        glowUntil = Time.time + seconds;
        if (glow != null) glow.enabled = true;
    }

    public void StopTelegraph()
    {
        glowUntil = 0f;
        if (glow != null) glow.enabled = false;
    }

    private void Update()
    {
        if (glow == null || !glow.enabled) return;
        if (Time.time > glowUntil) { glow.enabled = false; return; }
        Color c = glow.color;
        c.a = 0.55f + 0.45f * Mathf.Sin(Time.time * 18f);
        glow.color = c;
    }
}
