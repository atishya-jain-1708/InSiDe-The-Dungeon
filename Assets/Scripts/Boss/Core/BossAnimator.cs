// Assets/Scripts/Boss/Core/BossAnimator.cs
// Plays the Hollow King's animations and handles facing, hiding and the hit flash.
// The art faces LEFT; flipX turns him to face right.

using System.Collections;
using UnityEngine;

public class BossAnimator : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private SpriteRenderer body;
    [SerializeField] private Color flashColor = new Color(1f, 0.45f, 0.55f, 1f);

    // These states have a phase-2 colour version called "P2_" + name in the Animator Controller.
    private static readonly string[] Phase2Variants = { "Idle", "Cast", "Summon", "TeleportOut", "TeleportIn", "Hurt" };

    public bool Phase2 { get; set; }
    public bool FacingRight => body != null && body.flipX;

    private Coroutine flashRoutine;

    public void Play(string state)
    {
        if (animator == null || !animator.isActiveAndEnabled) return;
        string s = (Phase2 && System.Array.IndexOf(Phase2Variants, state) >= 0) ? "P2_" + state : state;
        animator.Play(s, 0, 0f);
    }

    public void PlayIdle() => Play("Idle");

    public void Face(Vector3 target)
    {
        if (body != null) body.flipX = target.x > transform.position.x;
    }

    public void SetVisible(bool visible)
    {
        if (body != null) body.enabled = visible;
    }

    /// A point on the art, given for the left-facing sprite (units from his feet). Mirrored when he faces right.
    public Vector3 Point(Vector2 localForLeftFacing)
    {
        float x = FacingRight ? -localForLeftFacing.x : localForLeftFacing.x;
        return transform.position + new Vector3(x, localForLeftFacing.y, 0f);
    }

    public void Flash()
    {
        if (body == null || !isActiveAndEnabled) return;
        if (flashRoutine != null) StopCoroutine(flashRoutine);
        flashRoutine = StartCoroutine(FlashRoutine());
    }

    private IEnumerator FlashRoutine()
    {
        body.color = flashColor;
        yield return new WaitForSeconds(0.08f);
        body.color = Color.white;
        flashRoutine = null;
    }
}
