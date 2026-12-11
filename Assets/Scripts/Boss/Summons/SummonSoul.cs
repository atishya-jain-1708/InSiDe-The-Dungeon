// Assets/Scripts/Boss/Summons/SummonSoul.cs
// The soul that arcs from the boss's ribcage to a grave before a skeleton rises.
// It carries the team's Health (1 HP): hitting it in flight destroys it and cancels that summon.

using System;
using UnityEngine;

[RequireComponent(typeof(Health))]
public class SummonSoul : MonoBehaviour
{
    private Vector3 start, control, end;
    private float duration, t;
    private Action onArrived;
    private bool flying;

    public void Fly(Vector3 from, Vector3 to, float seconds, Action arrived)
    {
        start = from;
        end = to;
        duration = Mathf.Max(0.05f, seconds);
        control = (from + to) / 2f + Vector3.up * (3f + Vector3.Distance(from, to) * 0.25f);
        onArrived = arrived;
        t = 0f;
        flying = true;
        transform.position = from;
    }

    private void Update()
    {
        if (!flying) return;
        t += Time.deltaTime / duration;
        float u = Mathf.Clamp01(t);
        transform.position = (1 - u) * (1 - u) * start + 2 * (1 - u) * u * control + u * u * end;
        if (u >= 1f)
        {
            flying = false;
            onArrived?.Invoke();
            Destroy(gameObject);
        }
    }
}
