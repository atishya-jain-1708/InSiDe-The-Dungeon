// Assets/Scripts/Boss/Core/BossMotor.cs
// Moves the Hollow King smoothly and keeps him alive between frames:
//   - hovering bob, so he is never perfectly still
//   - glides with ease-in/ease-out instead of only teleporting
//   - squash & stretch, lean, and recoil, applied to the "Visual" child (the root stays where his feet are)

using System.Collections;
using UnityEngine;

public class BossMotor : MonoBehaviour
{
    [SerializeField] private Transform visual;           // child holding the body + flash sprites
    [SerializeField] private float amplitude = 0.12f;
    [SerializeField] private float period = 2.2f;
    [SerializeField] private float settle = 10f;         // how fast squash / lean / recoil return to normal

    public bool Hover { get; set; } = true;
    public bool Moving { get; private set; }
    public Transform Visual => visual;

    private Vector3 scale = Vector3.one, scaleTarget = Vector3.one;
    private float lean, leanTarget;
    private Vector2 kick;
    private float hoverT;

    public void SetHover(float amp, float seconds)
    {
        amplitude = amp;
        period = Mathf.Max(0.2f, seconds);
    }

    private void LateUpdate()
    {
        float dt = Time.deltaTime;
        hoverT += dt;
        float bob = Hover ? Mathf.Sin(hoverT / period * Mathf.PI * 2f) * amplitude : 0f;
        float k = 1f - Mathf.Exp(-settle * dt);
        scale = Vector3.Lerp(scale, scaleTarget, k);
        scaleTarget = Vector3.Lerp(scaleTarget, Vector3.one, k);
        lean = Mathf.Lerp(lean, leanTarget, k);
        leanTarget = Mathf.Lerp(leanTarget, 0f, k * 0.5f);
        kick = Vector2.Lerp(kick, Vector2.zero, k);
        if (visual == null) return;
        visual.localPosition = new Vector3(kick.x, bob + kick.y, 0f);
        visual.localScale = scale;
        visual.localRotation = Quaternion.Euler(0f, 0f, lean);
    }

    /// Squash (x > 1, y < 1) or stretch (x < 1, y > 1); eases back to normal by itself.
    public void Squash(float x, float y)
    {
        scale = new Vector3(x, y, 1f);
        scaleTarget = scale;
    }

    /// Tilt in degrees (positive = counter-clockwise); eases back to upright.
    public void Lean(float degrees) => leanTarget = degrees;

    /// Small knock in a direction (e.g. away from the player when hit).
    public void Recoil(Vector2 dir, float distance = 0.18f) => kick = dir.normalized * distance;

    /// Glides to a point with ease-in/ease-out. Leans into the movement.
    public IEnumerator GlideTo(Vector2 target, float speed)
    {
        Vector2 start = transform.position;
        float dist = Vector2.Distance(start, target);
        if (dist < 0.05f) yield break;
        float time = Mathf.Clamp(dist / Mathf.Max(0.1f, speed), 0.25f, 2.5f);
        Moving = true;
        for (float t = 0f; t < time; t += Time.deltaTime)
        {
            float u = t / time;
            float e = u * u * (3f - 2f * u);
            transform.position = Vector2.Lerp(start, target, e);
            float vx = (target.x - start.x) / time * 6f * u * (1f - u);   // speed curve of the ease
            leanTarget = Mathf.Clamp(-vx * 1.2f, -10f, 10f);
            yield return null;
        }
        transform.position = target;
        Moving = false;
    }

    /// Moves in a straight line in a fixed time with a chosen ease (used by the slam).
    public IEnumerator MoveTo(Vector2 target, float time, bool accelerate)
    {
        Vector2 start = transform.position;
        Moving = true;
        for (float t = 0f; t < time; t += Time.deltaTime)
        {
            float u = t / time;
            float e = accelerate ? u * u : 1f - (1f - u) * (1f - u);
            transform.position = Vector2.Lerp(start, target, e);
            yield return null;
        }
        transform.position = target;
        Moving = false;
    }
}
