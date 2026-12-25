// Assets/Scripts/Boss/Core/BossFeel.cs
// "Game feel" helpers: hit-stop (a tiny freeze that makes hits feel heavy) and spawning one-shot effects.

using System.Collections;
using UnityEngine;

public static class BossFeel
{
    private static float stopUntil;
    private static MonoBehaviour runner;

    /// Freezes the game for a moment (real time). Overlapping calls extend it instead of stacking.
    public static void HitStop(MonoBehaviour host, float seconds)
    {
        if (seconds <= 0f || host == null || !host.isActiveAndEnabled) return;
        float until = Time.unscaledTime + seconds;
        if (until <= stopUntil) return;
        bool running = stopUntil > Time.unscaledTime && runner != null;
        stopUntil = until;
        if (!running)
        {
            runner = host;
            host.StartCoroutine(StopRoutine());
        }
    }

    private static IEnumerator StopRoutine()
    {
        Time.timeScale = 0.05f;
        while (Time.unscaledTime < stopUntil) yield return null;
        if (Time.timeScale > 0f) Time.timeScale = 1f;     // leave a 0 from another system (pause) alone
        runner = null;
    }

    /// Copies an inactive template (dust, sparks...) at a position and switches it on.
    public static GameObject Spawn(GameObject template, Vector2 position, bool flipX = false)
    {
        if (template == null) return null;
        GameObject go = Object.Instantiate(template, position, Quaternion.identity);
        if (flipX && go.TryGetComponent(out SpriteRenderer sr)) sr.flipX = true;
        go.SetActive(true);
        return go;
    }
}
