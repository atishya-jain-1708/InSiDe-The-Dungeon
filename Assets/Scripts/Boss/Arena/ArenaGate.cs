// Assets/Scripts/Boss/Arena/ArenaGate.cs
// Iron gate: the bars slide down to close and up (out of sight) to open.

using System.Collections;
using UnityEngine;

public class ArenaGate : MonoBehaviour
{
    [SerializeField] private Transform bars;          // sprite child that moves
    [SerializeField] private Collider2D blocker;
    [SerializeField] private float openHeight = 4f;
    [SerializeField] private float speed = 16f;

    private SpriteRenderer barsRenderer;
    private Coroutine moveRoutine;

    private void Awake()
    {
        if (bars != null) barsRenderer = bars.GetComponent<SpriteRenderer>();
    }

    public void SetOpen(bool open, bool instant = false)
    {
        if (blocker != null) blocker.enabled = !open;
        if (bars == null) return;
        if (barsRenderer == null) barsRenderer = bars.GetComponent<SpriteRenderer>();
        Vector3 target = new Vector3(0f, open ? openHeight : 0f, 0f);
        if (moveRoutine != null) StopCoroutine(moveRoutine);
        moveRoutine = null;
        if (instant || !isActiveAndEnabled)
        {
            bars.localPosition = target;
            if (barsRenderer != null) barsRenderer.enabled = !open;
            return;
        }
        if (barsRenderer != null) barsRenderer.enabled = true;
        moveRoutine = StartCoroutine(Move(target, open));
    }

    private IEnumerator Move(Vector3 target, bool hideAtEnd)
    {
        while ((bars.localPosition - target).sqrMagnitude > 0.0001f)
        {
            bars.localPosition = Vector3.MoveTowards(bars.localPosition, target, speed * Time.deltaTime);
            yield return null;
        }
        if (hideAtEnd && barsRenderer != null) barsRenderer.enabled = false;
        moveRoutine = null;
    }
}
