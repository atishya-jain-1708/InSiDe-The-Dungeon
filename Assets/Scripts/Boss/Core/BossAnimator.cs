// Assets/Scripts/Boss/Core/BossAnimator.cs
// Plays the Hollow King's clips from a BossAnimSet. Unlike a normal Animator, every frame has its own
// duration (key poses are held, in-betweens are quick) and frames can fire named events, so the game
// reacts on the exact frame the art shows (the orb leaves the hand on the "release" frame, etc.).
// Also: facing, points on the art, and a white hit-flash.

using System;
using System.Collections;
using UnityEngine;

public class BossAnimator : MonoBehaviour
{
    [SerializeField] private BossAnimSet animSet;
    [SerializeField] private SpriteRenderer body;      // child "Visual/Body"
    [SerializeField] private SpriteRenderer flash;     // child "Visual/Flash" - white silhouette for hit-flash
    [SerializeField] private float flashTime = 0.08f;

    public bool Phase2 { get; set; }
    public bool FacingRight { get; private set; }
    public string Current => clip != null ? clip.name : "";
    public bool Finished { get; private set; } = true;
    public BossAnimSet Set => animSet;

    private BossClip clip;
    private int frame;
    private float timer;
    private Action<string> onEvent;
    private float flashLeft;

    private void Awake()
    {
        if (flash != null)
        {
            Shader solid = Shader.Find("GUI/Text Shader");
            if (solid != null && solid.isSupported) flash.material = new Material(solid);
            else flash = null;                           // no flash shader: the hit tint below is used instead
        }
        if (flash != null) flash.color = new Color(1f, 1f, 1f, 0f);
    }

    /// Starts a clip. onEvent is called with the event name when a frame with an event is reached.
    public void Play(string clipName, Action<string> eventHandler = null)
    {
        BossClip next = animSet != null ? animSet.Get(clipName, Phase2) : null;
        if (next == null || next.frames == null || next.frames.Length == 0)
        {
            Debug.LogWarning($"[HollowKing] Missing clip '{clipName}' - run Tools > Inside The Dungeon > Boss > 1. Import Boss Art.");
            Finished = true;
            return;
        }
        clip = next;
        onEvent = eventHandler;
        frame = 0;
        timer = 0f;
        Finished = false;
        ShowFrame();
    }

    /// Plays a (non-looping) clip and waits until its last frame has been shown for its full time.
    public IEnumerator PlayAndWait(string clipName, Action<string> eventHandler = null)
    {
        Play(clipName, eventHandler);
        while (!Finished) yield return null;
    }

    public void PlayIdle() => Play("Idle");

    private void Update()
    {
        if (clip != null && !Finished)
        {
            timer += Time.deltaTime;
            float d = Duration(frame);
            while (timer >= d && !Finished)
            {
                timer -= d;
                if (frame + 1 < clip.frames.Length) { frame++; ShowFrame(); }
                else if (clip.loop) { frame = 0; ShowFrame(); }
                else { Finished = true; timer = 0f; }
                d = Duration(frame);
            }
        }
        UpdateFlash();
    }

    private float Duration(int i)
    {
        if (clip.durations == null || i >= clip.durations.Length) return 0.1f;
        return Mathf.Max(0.01f, clip.durations[i]);
    }

    private void ShowFrame()
    {
        body.sprite = clip.frames[frame];
        if (clip.events != null && frame < clip.events.Length && !string.IsNullOrEmpty(clip.events[frame]))
            onEvent?.Invoke(clip.events[frame]);
    }

    // ---------------------------------------------------------------- facing + points on the art

    public void Face(Vector2 target)
    {
        if (Mathf.Abs(target.x - transform.position.x) < 0.05f) return;
        SetFacing(target.x > transform.position.x);
    }

    public void SetFacing(bool right)
    {
        FacingRight = right;
        body.flipX = right;                              // the art faces LEFT
        if (flash != null) flash.flipX = right;
    }

    /// World position of a point on the art (given in units from his feet, for the left-facing art).
    public Vector2 Point(Vector2 artPoint)
    {
        if (FacingRight) artPoint.x = -artPoint.x;
        return (Vector2)body.transform.position + artPoint;
    }

    public void SetVisible(bool on)
    {
        body.enabled = on;
        if (flash != null) flash.enabled = on;
    }

    // ---------------------------------------------------------------- hit flash

    public void Flash()
    {
        flashLeft = flashTime;
    }

    private void UpdateFlash()
    {
        if (flashLeft > 0f) flashLeft -= Time.unscaledDeltaTime;
        float a = Mathf.Clamp01(flashLeft / Mathf.Max(0.001f, flashTime));
        if (flash != null)
        {
            flash.sprite = body.sprite;
            flash.color = new Color(1f, 1f, 1f, a * 0.85f);
        }
        else
        {
            body.color = Color.Lerp(Color.white, new Color(1f, 0.55f, 0.75f), a);
        }
    }
}
