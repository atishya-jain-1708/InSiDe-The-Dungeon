// Assets/Scripts/Boss/Core/HollowKingBoss.cs
// The Hollow King's brain: runs the two phases, picks the next action and tells the separate
// attack scripts to perform it. Hit points come from the team's Health script on this object.
//
// How he can be hit: the trigger collider on this object (the "hurtbox") is what player attacks find.
// It switches off while he is teleporting, transforming, dead, or shielded by the barrier.

using System.Collections;
using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(Health))]
public class HollowKingBoss : MonoBehaviour
{
    [SerializeField] private HollowKingConfig config;
    [SerializeField] private BossAnimator anim;
    [SerializeField] private Collider2D hurtbox;
    [SerializeField] private GameObject contactHitbox;      // child with the team's ContactDamage
    [SerializeField] private LayerMask groundMask;          // where his remains fall to on death

    [Header("Attack sections")]
    [SerializeField] private BossTeleport teleport;
    [SerializeField] private BossSoulOrbAttack soulOrb;
    [SerializeField] private BossFirePatterns firePatterns;
    [SerializeField] private BossBarrier barrier;
    [SerializeField] private BossSummoner summoner;

    [Header("Events")]
    public UnityEvent onPhase2;
    public UnityEvent onDefeated;

    public BossAnimator Anim => anim;
    public Health Health => health;
    public HollowKingConfig Config => config;
    public int Phase { get; private set; } = 1;
    public bool Fighting { get; private set; }
    public bool BarrierUp => barrier != null && barrier.IsUp;
    public int SummonCount => summoner != null ? summoner.AliveCount : 0;

    private Health health;
    private BossArena arena;
    private Transform player;
    private bool vanished, transforming, dead;
    private Coroutine loop, regen;
    private string lastAction;
    private int repeatCount;

    private void Awake()
    {
        health = GetComponent<Health>();
        health.onDamaged.AddListener(OnDamaged);
        health.onHealthChanged.AddListener(OnHealthChanged);
        health.onDied.AddListener(OnDied);
        if (barrier != null) barrier.OnBroken += OnBarrierBroken;
    }

    private void OnDestroy()
    {
        if (health != null)
        {
            health.onDamaged.RemoveListener(OnDamaged);
            health.onHealthChanged.RemoveListener(OnHealthChanged);
            health.onDied.RemoveListener(OnDied);
        }
        if (barrier != null) barrier.OnBroken -= OnBarrierBroken;
    }

    // ================================================================ called by BossArena

    public void StartFight(BossArena fightArena, Transform target)
    {
        if (Fighting || dead) return;
        arena = fightArena;
        player = target;
        Fighting = true;
        Phase = 1;
        anim.Phase2 = false;
        UpdateVulnerability();
        loop = StartCoroutine(FightLoop(true));
    }

    public void ResetBoss()
    {
        StopAllCoroutines();
        loop = null; regen = null;
        Fighting = false; transforming = false; vanished = false;
        if (summoner != null) summoner.ClearAll();
        if (barrier != null) barrier.Drop();
        if (!health.IsDead) health.Heal(health.MaxHealth);
        Phase = 1;
        anim.Phase2 = false;
        anim.SetVisible(true);
        UpdateVulnerability();
        anim.PlayIdle();
    }

    // ================================================================ main loop

    private IEnumerator FightLoop(bool intro)
    {
        if (intro)
        {
            anim.Play("TeleportIn");                       // rises out of the throne
            yield return new WaitForSeconds(config.teleportInTime);
            anim.PlayIdle();
            if (player != null) anim.Face(player.position);
            yield return new WaitForSeconds(config.introDelay);
        }

        while (Fighting)
        {
            if (teleport != null && arena != null && Random.value < config.teleportChance)
                yield return teleport.Run(this, arena.AppearPoints, player);

            switch (ChooseAction())
            {
                case "summon": yield return summoner.Run(this, player); break;
                case "patterns": yield return firePatterns.Run(this, player); break;
                default: yield return soulOrb.Run(this, player); break;
            }

            yield return new WaitForSeconds(Phase >= 2 ? config.restPhase2 : config.restPhase1);
        }
    }

    private string ChooseAction()
    {
        bool canSummon = summoner != null && summoner.CanSummon(Phase, player);
        for (int tries = 0; tries < 8; tries++)
        {
            float r = Random.value;
            string a;
            if (Phase < 2) a = (canSummon && r < 0.35f) ? "summon" : "orb";
            else a = (canSummon && r < 0.25f) ? "summon" : (r < 0.7f ? "patterns" : "orb");
            if (a == "patterns" && firePatterns == null) a = "orb";
            if (a == "orb" && soulOrb == null) a = "patterns";
            if (a == lastAction && repeatCount >= 2) continue;   // never the same action three times in a row
            repeatCount = a == lastAction ? repeatCount + 1 : 1;
            lastAction = a;
            return a;
        }
        lastAction = "orb"; repeatCount = 1;
        return "orb";
    }

    // ================================================================ damage, phase 2, death

    private void OnDamaged(Transform attacker) => anim.Flash();

    private void OnHealthChanged()
    {
        if (!Fighting || transforming || Phase >= 2 || health.IsDead) return;
        if (health.CurrentHealth <= health.MaxHealth * config.phase2At)
            StartCoroutine(TransformToPhase2());
    }

    private IEnumerator TransformToPhase2()
    {
        transforming = true;
        if (loop != null) StopCoroutine(loop);
        loop = null;
        vanished = false;
        anim.SetVisible(true);
        UpdateVulnerability();

        anim.Phase2 = false;
        anim.Play("Phase2Transform");
        yield return new WaitForSeconds(config.transformFlashTime);
        Phase = 2;
        anim.Phase2 = true;                                  // the white flash frame
        onPhase2.Invoke();
        if (arena != null) arena.EnterPhase2();
        yield return new WaitForSeconds(config.transformTotalTime - config.transformFlashTime);

        anim.PlayIdle();
        if (barrier != null) barrier.Raise();
        transforming = false;
        UpdateVulnerability();
        loop = StartCoroutine(FightLoop(false));
    }

    private void OnBarrierBroken()
    {
        anim.Flash();
        UpdateVulnerability();
        if (regen != null) StopCoroutine(regen);
        regen = StartCoroutine(RegenBarrier());
    }

    private IEnumerator RegenBarrier()
    {
        yield return new WaitForSeconds(config.barrierRegenTime);
        regen = null;
        if (Fighting && Phase >= 2 && barrier != null)
        {
            barrier.Raise();
            UpdateVulnerability();
        }
    }

    private void OnDied()
    {
        dead = true;
        Fighting = false;
        StopAllCoroutines();
        if (summoner != null) summoner.ClearAll();
        if (barrier != null) barrier.Drop();
        vanished = false;
        anim.SetVisible(true);
        UpdateVulnerability();
        StartCoroutine(DeathRoutine());
    }

    private IEnumerator DeathRoutine()
    {
        anim.Phase2 = true;
        anim.Play("Death");
        // His remains are drawn at the bottom of the frame - sink to the ground first if he died in the air.
        Vector3 start = transform.position;
        RaycastHit2D hit = Physics2D.Raycast(start + Vector3.up * 0.5f, Vector2.down, 40f, groundMask);
        Vector3 end = hit.collider != null ? new Vector3(start.x, hit.point.y, start.z) : start;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.9f)
        {
            transform.position = Vector3.Lerp(start, end, t * t);
            yield return null;
        }
        transform.position = end;
        yield return new WaitForSeconds(Mathf.Max(0f, config.deathTime - 0.9f));
        onDefeated.Invoke();
        if (arena != null) arena.OnBossDefeated();
    }

    // ================================================================ helpers

    public void SetVanished(bool v)
    {
        vanished = v;
        anim.SetVisible(!v);
        UpdateVulnerability();
    }

    private void UpdateVulnerability()
    {
        bool canBeHit = Fighting && !dead && !vanished && !transforming && !BarrierUp;
        if (hurtbox != null) hurtbox.enabled = canBeHit;
        if (contactHitbox != null) contactHitbox.SetActive(Fighting && !dead && !vanished);
    }
}
