// Assets/Scripts/Boss/Arena/BossCamera.cs
// During the fight this frames the player AND the boss together: zooms in when they are close, out when they
// are apart, never shows outside the arena. Also screen shake. If the main camera has a Cinemachine brain
// (the team's normal camera), it is paused during the fight and switched back on afterwards.

using UnityEngine;

public class BossCamera : MonoBehaviour
{
    [SerializeField] private Rect bounds = new Rect(0f, 0f, 46f, 26f);   // arena outer edges, local to the arena
    [SerializeField] private float minSize = 9.5f;
    [SerializeField] private float maxSize = 13f;
    [SerializeField] private float margin = 5f;
    [SerializeField] private float playerWeight = 0.62f;                   // framing leans toward the player
    [SerializeField] private float smoothTime = 0.25f;

    public static bool Active { get; private set; }

    private Camera cam;
    private Transform player, boss;
    private Behaviour brain;
    private Vector3 basePos, vel;
    private float size, sizeVel;
    private float shakeAmp, shakeTime, shakeLeft;

    public void Begin(Transform followPlayer, Transform followBoss)
    {
        cam = Camera.main;
        if (cam == null) return;
        player = followPlayer;
        boss = followBoss;
        brain = null;
        foreach (Behaviour b in cam.GetComponents<Behaviour>())
            if (b != null && b.GetType().Name == "CinemachineBrain") { brain = b; b.enabled = false; }
        cam.orthographic = true;
        basePos = cam.transform.position;
        size = cam.orthographicSize;
        vel = Vector3.zero;
        sizeVel = 0f;
        Active = true;
    }

    public void End()
    {
        if (brain != null) brain.enabled = true;
        brain = null;
        Active = false;
    }

    public void Shake(float amplitude, float seconds)
    {
        if (amplitude < shakeAmp * (shakeLeft / Mathf.Max(0.01f, shakeTime))) return;
        shakeAmp = amplitude;
        shakeTime = shakeLeft = Mathf.Max(0.01f, seconds);
    }

    private void OnDisable() => End();

    private void LateUpdate()
    {
        if (!Active || cam == null || player == null) return;
        float dt = Time.unscaledDeltaTime;
        Vector2 p = player.position + Vector3.up * 1f;
        Vector2 b = boss != null ? boss.position + Vector3.up * 3f : (Vector3)p;
        Vector2 mid = Vector2.Lerp(b, p, playerWeight);
        float aspect = Mathf.Max(0.5f, cam.aspect);
        float needW = (Mathf.Max(Mathf.Abs(p.x - mid.x), Mathf.Abs(b.x - mid.x)) + margin) / aspect;
        float needH = Mathf.Max(Mathf.Abs(p.y - mid.y), Mathf.Abs(b.y - mid.y)) + margin * 0.8f;
        float wantSize = Mathf.Clamp(Mathf.Max(needW, needH), minSize, maxSize);
        size = Mathf.SmoothDamp(size, wantSize, ref sizeVel, smoothTime * 1.5f, Mathf.Infinity, dt);

        Rect r = new Rect(bounds.position + (Vector2)transform.position, bounds.size);
        float halfH = size, halfW = size * aspect;
        Vector3 want = new Vector3(
            r.width <= halfW * 2f ? r.center.x : Mathf.Clamp(mid.x, r.xMin + halfW, r.xMax - halfW),
            r.height <= halfH * 2f ? r.center.y : Mathf.Clamp(mid.y, r.yMin + halfH, r.yMax - halfH),
            cam.transform.position.z);
        basePos = Vector3.SmoothDamp(basePos, want, ref vel, smoothTime, Mathf.Infinity, dt);

        Vector3 shake = Vector3.zero;
        if (shakeLeft > 0f)
        {
            shakeLeft -= dt;
            shake = (Vector3)(Random.insideUnitCircle * shakeAmp * Mathf.Clamp01(shakeLeft / shakeTime));
        }
        cam.orthographicSize = size;
        cam.transform.position = new Vector3(basePos.x + shake.x, basePos.y + shake.y, want.z);
    }
}
