// Assets/Scripts/Boss/Core/HollowKingBoss.cs
// The Hollow King's brain. Uses the team's Health component for HP.
// Fight rhythm: pick a move -> the move runs TELL / ATTACK / RECOVERY -> short rest -> next move.
// Phase 1 opens with a fixed order (config.phase1Opening) so players can learn him, then picks by weight,
// never the same move twice in a row. Between moves he glides; only sometimes teleports (never twice in a row).

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(Health), typeof(BossAnimator), typeof(BossMotor))]
public class HollowKingBoss : MonoBehaviour
{
    [SerializeField] private HollowKingConfig config;
    [SerializeField] private Collider2D hurtbox;            // trigger on this object, holds the Health
    [SerializeField] private GameObject contactHitbox;      // child with ContactDamage (touching him hurts)
    [SerializeField] private BossBarrier barrier;
    [SerializeField] private BossTeleport teleport;
    [SerializeField] private BossSummoner summoner;
    [SerializeField] private LayerMask groundMask;

    public UnityEvent onPhase2;
    public UnityEvent onDefeated;

    public HollowKingConfig Config => config;
    public BossAnimator Anim { get; private set; }
    public BossMotor Motor { get; private set; }
    public Health Health { get; private set; }
    public BossArena Arena { get; private set; }
    public Transform Player { get; private set; }
    public int Phase { get; private set; } = 1;
    public bool Fighting { get; private set; }
    public bool IsDead => Health != null && Health.IsDead;
    public bool BarrierUp => barrier != null && barrier.IsUp;
    public int SummonCount => summoner != null ? summoner.AliveCount : 0;
    public LayerMask GroundMask => groundMask;
    public string CurrentMove { get; private set; } = "";

    private readonly List<BossMove> moves = new List<BossMove>();
    private bool vanished, transforming, phase2Pending, staggerPending, lastWasTeleport;
    private Coroutine loop, regen;
    private int opening;
    private string lastMove;
    private Vector3 homePosition;

    private void Awake()
    {
        Anim = GetComponent<BossAnimator>();
        Motor = GetComponent<BossMotor>();
        Health = GetComponent<Health>();
        moves.AddRange(GetComponents<BossMove>());
        homePosition = transform.position;
        Health.onDamaged.AddListener(OnDamaged);
        Health.onDied.AddListener(OnDied);
        if (barrier != null) barrier.OnBroken += OnBarrierBroken;
        if (config != null) Motor.SetHover(config.hoverAmplitude, config.hoverPeriod);
        SetContact(false);
        SetVanished(true);                                    // waits unseen on his throne until the fight starts
    }

    private void OnDisable() => Time.timeScale = Time.timeScale > 0f ? 1f : 0f;

    // ================================================================ fight start / reset

    public void StartFight(BossArena arena, Transform player)
    {
        if (Fighting || IsDead) return;
        Arena = arena;
        Player = player;
        Fighting = true;
        loop = StartCoroutine(FightLoop());
    }

    public void ResetBoss()
    {
        StopEverything();
        Fighting = false;
        Phase = 1;
        Anim.Phase2 = false;
        phase2Pending = staggerPending = lastWasTeleport = false;
        transform.position = homePosition;
        if (Health.CurrentHealth < Health.MaxHealth) Health.Heal(Health.MaxHealth);
        SetVanished(true);
        transforming = false;
        if (barrier != null) barrier.Drop();
        Anim.PlayIdle();
        UpdateVulnerability();
    }

    private void StopEverything()
    {
        StopAllCoroutines();
        loop = regen = null;
        foreach (BossMove m in moves) if (m != null) m.Cancel();
        if (teleport != null) teleport.Cancel();
        if (summoner != null) summoner.ClearAll();
        SetContact(false);
        Motor.Hover = true;
        CurrentMove = "";
    }

    // ================================================================ main loop

    private IEnumerator FightLoop()
    {
        SetVanished(false);
        Motor.Squash(0.8f, 1.2f);
        yield return Anim.PlayAndWait("TeleportIn");                  // he rises out of the throne
        FacePlayer();
        Anim.PlayIdle();
        yield return new WaitForSeconds(config.introDelay);
        if (barrier != null) barrier.Raise();
        UpdateVulnerability();

        opening = 0;
        lastMove = null;
        while (Fighting && !IsDead)
        {
            if (phase2Pending) { yield return TransformToPhase2(); continue; }
            if (staggerPending) yield return Stagger();

            BossMove move = Choose();
            if (move == null) { yield return null; continue; }
            lastMove = move.Id;
            CurrentMove = move.Id;
            yield return move.Run(this);
            CurrentMove = "";
            SetContact(false);
            Motor.Hover = true;
            FacePlayer();
            Anim.PlayIdle();
            if (staggerPending) yield return Stagger();
            yield return new WaitForSeconds(config.Rest(Phase));
        }
    }

    private BossMove Choose()
    {
        string last = lastMove;
        if (Phase == 1 && config.phase1Opening != null)
        {
            while (opening < config.phase1Opening.Length)
            {
                string scriptedId = config.phase1Opening[opening];
                BossMove scripted = moves.Find(m => m.Id == scriptedId);
                opening++;
                if (scripted != null && scripted.Usable(this)) return scripted;
            }
        }
        float total = 0f;
        var pool = new List<BossMove>();
        foreach (BossMove m in moves)
        {
            if (m.Id == last || !m.Usable(this)) continue;
            if (config.Weight(m.Id, Phase) <= 0f) continue;
            pool.Add(m);
            total += config.Weight(m.Id, Phase);
        }
        if (pool.Count == 0)                                   // only the last move is usable: allow a repeat
            return moves.Find(m => m.Usable(this) && config.Weight(m.Id, Phase) > 0f);
        float r = Random.value * total;
        foreach (BossMove m in pool)
        {
            r -= config.Weight(m.Id, Phase);
            if (r <= 0f) return m;
        }
        return pool[pool.Count - 1];
    }

    // ================================================================ repositioning (used by moves)

    /// Glides (or sometimes teleports) to a spot. With no spot given he picks one near the player.
    public IEnumerator Reposition(Vector2? wanted = null, bool allowTeleport = true)
    {
        Vector2 target = wanted ?? PickSpotNearPlayer();
        bool tele = allowTeleport && teleport != null && !lastWasTeleport && Random.value < config.teleportChance;
        lastWasTeleport = tele;
        if (tele) yield return teleport.Run(this, target);
        else yield return Glide(target);
        FacePlayer();
    }

    public IEnumerator Glide(Vector2 target)
    {
        if (Vector2.Distance(transform.position, target) < 0.3f) yield break;
        FacePlayer();
        Anim.Play("Glide");
        yield return Motor.GlideTo(target, config.glideSpeed);
        Anim.PlayIdle();
    }

    /// A spot 5-9 units from the player (5-12 in phase 2): a floor spot beside them or one of the arena's points.
    public Vector2 PickSpotNearPlayer()
    {
        Vector2 p = Player != null ? (Vector2)Player.position : (Vector2)transform.position;
        float min = config.nearMin, max = config.NearMax(Phase);
        var spots = new List<Vector2>();
        if (Arena != null)
        {
            foreach (Transform a in Arena.AppearPoints) if (a != null) spots.Add(a.position);
            for (int i = 0; i < 6; i++)
            {
                float side = (i % 2 == 0) ? 1f : -1f;
                float x = p.x + side * Random.Range(min, max);
                if (x > Arena.MinX && x < Arena.MaxX) spots.Add(new Vector2(x, Arena.FloorStandY));
            }
        }
        var good = spots.FindAll(s => { float d = Vector2.Distance(s, p); return d >= min && d <= max && Vector2.Distance(s, transform.position) > 1.5f; });
        if (good.Count > 0) return good[Random.Range(0, good.Count)];
        Vector2 best = transform.position;
        float bestScore = float.MaxValue;
        foreach (Vector2 s in spots)
        {
            float score = Mathf.Abs(Vector2.Distance(s, p) - (min + max) * 0.5f);
            if (score < bestScore) { bestScore = score; best = s; }
        }
        return best;
    }

    /// Height of the ground (or bridge) below a point.
    public float GroundBelow(Vector2 from, float fallback)
    {
        RaycastHit2D hit = Physics2D.Raycast(from + Vector2.up * 0.5f, Vector2.down, 40f, groundMask);
        return hit.collider != null ? hit.point.y : fallback;
    }

    public void FacePlayer()
    {
        if (Player != null) Anim.Face(Player.position);
    }

    // ================================================================ phase 2, stagger, barrier

    private IEnumerator TransformToPhase2()
    {
        phase2Pending = false;
        transforming = true;
        UpdateVulnerability();
        if (Arena != null && Vector2.Distance(transform.position, Arena.ThronePosition) > 0.5f)
            yield return Glide(Arena.ThronePosition);
        FacePlayer();
        yield return Anim.PlayAndWait("Transform", e =>
        {
            if (e != "flash") return;
            Phase = 2;
            Anim.Phase2 = true;
            if (Arena != null) Arena.EnterPhase2();
            if (Arena != null && Arena.Cam != null) Arena.Cam.Shake(config.transformShake, 0.6f);
            Motor.Squash(1.15f, 0.9f);
            onPhase2?.Invoke();
        });
        Anim.PlayIdle();
        transforming = false;
        if (barrier != null && !barrier.IsUp) barrier.Raise();
        UpdateVulnerability();
        yield return new WaitForSeconds(0.4f);
    }

    private IEnumerator Stagger()
    {
        staggerPending = false;
        Anim.Play("Hurt");
        Motor.Squash(0.9f, 1.1f);
        yield return new WaitForSeconds(config.barrierStagger);
        Anim.PlayIdle();
    }

    private void OnBarrierBroken()
    {
        staggerPending = true;
        Anim.Flash();
        if (Arena != null && Arena.Cam != null) Arena.Cam.Shake(0.25f, 0.25f);
        UpdateVulnerability();
        if (regen != null) StopCoroutine(regen);
        regen = StartCoroutine(RegenBarrier());
    }

    private IEnumerator RegenBarrier()
    {
        yield return new WaitForSeconds(config.barrierRegenTime);
        while (transforming || vanished) yield return null;
        if (Fighting && !IsDead && barrier != null) barrier.Raise();
        UpdateVulnerability();
        regen = null;
    }

    // ================================================================ damage + death

    private void OnDamaged(Transform attacker)
    {
        Anim.Flash();
        Vector2 away = attacker != null ? (Vector2)(transform.position - attacker.position) : Vector2.right;
        Motor.Recoil(new Vector2(Mathf.Sign(away.x), 0.3f));
        BossFeel.HitStop(this, config.hitStop);
        if (Arena != null && Arena.Cam != null) Arena.Cam.Shake(config.hitShake, 0.1f);
        if (Phase == 1 && !phase2Pending && !IsDead && Health.CurrentHealth <= Mathf.CeilToInt(Health.MaxHealth * config.phase2At))
            phase2Pending = true;
    }

    private void OnDied()
    {
        StopEverything();
        Fighting = false;
        SetVanished(false);
        if (barrier != null) barrier.Drop();
        UpdateVulnerability();
        StartCoroutine(DeathRoutine());
    }

    private IEnumerator DeathRoutine()
    {
        Motor.Hover = false;
        if (Arena != null && Arena.Cam != null) Arena.Cam.Shake(0.4f, 0.5f);
        float ground = GroundBelow(transform.position, transform.position.y);
        Anim.Play("Death");
        yield return Motor.MoveTo(new Vector2(transform.position.x, ground), 0.8f, false);
        while (!Anim.Finished) yield return null;                     // last frame (his remains) stays
        if (Arena != null) Arena.OnBossDefeated();
        onDefeated?.Invoke();
    }

    // ================================================================ helpers used by moves

    public void SetVanished(bool on)
    {
        vanished = on;
        Anim.SetVisible(!on);
        UpdateVulnerability();
    }

    /// Body contact damage - only switched on during moves that throw him at the player (the slam).
    public void SetContact(bool on)
    {
        if (contactHitbox != null) contactHitbox.SetActive(on);
    }

    public void UpdateVulnerability()
    {
        bool canBeHit = Fighting && !IsDead && !vanished && !transforming && !BarrierUp;
        if (hurtbox != null) hurtbox.enabled = canBeHit;
    }
}
