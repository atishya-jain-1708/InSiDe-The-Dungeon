// Assets/Scripts/Boss/Attacks/BossBarrier.cs
// Soul barrier (up from the start of the fight, returns a while after it breaks). Only Fire damage (an object with DamageSource type = Fire) breaks it.
// It is a separate object that follows the boss, so sword hits on it never reach the boss's Health,
// and while it is up the boss's own hurtbox is switched off.

using System;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class BossBarrier : MonoBehaviour
{
    [SerializeField] private Transform follow;
    [SerializeField] private Vector2 offset = new Vector2(0f, 3.4f);
    [SerializeField] private GameObject visual;
    [SerializeField] private int fireHitsToBreak = 1;

    public bool IsUp { get; private set; }
    public event Action OnBroken;

    private Collider2D col;
    private int hitsLeft;

    private void Awake()
    {
        col = GetComponent<Collider2D>();
        col.isTrigger = true;
        SetParts(false);
    }

    private void LateUpdate()
    {
        if (follow != null) transform.position = (Vector2)follow.position + offset;
    }

    public void Raise()
    {
        IsUp = true;
        hitsLeft = fireHitsToBreak;
        SetParts(true);
    }

    public void Drop()
    {
        IsUp = false;
        SetParts(false);
    }

    private void SetParts(bool on)
    {
        if (col != null) col.enabled = on;
        if (visual != null) visual.SetActive(on);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!IsUp) return;
        DamageSource source = other.GetComponentInParent<DamageSource>();
        if (source == null) return;
        source.Block();                                   // fireballs/arrows stop at the barrier
        if (source.type != DamageType.Fire) return;       // the sword does nothing
        hitsLeft--;
        if (hitsLeft > 0) return;
        Drop();
        OnBroken?.Invoke();
    }
}
