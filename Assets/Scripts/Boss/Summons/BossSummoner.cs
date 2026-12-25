// Assets/Scripts/Boss/Summons/BossSummoner.cs
// One of the Hollow King's moves: raises skeletons at the arena's graves (and, in phase 2, on the bridges).
//
// FOR THE ENEMY TEAM: the skeletons themselves are yours. Drag your sword skeleton and bow skeleton
// prefabs into the two slots below. While both slots are empty the boss simply never summons.
// Requirements for your skeletons: destroy the object when it dies (the boss counts it as alive until then),
// find the player by the "Player" tag, and work when created in the middle of the fight.
// You do NOT need a feet pivot or a rise animation: the summoner stands the skeleton on the spawn point
// (using its collider) and raises it out of the ground, frozen and harmless, before it starts.
//
// TELL: he raises his staff and souls fly from his ribcage to the graves ("souls" frame), the graves glow.
// ATTACK: the skeletons rise. Hit a soul while it flies to cancel that skeleton.
// Rules: at most maxAlive alive at once, never spawns within summonMinPlayerDistance of the player.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BossSummoner : BossMove
{
    [Header("Made by the enemy team (leave empty until ready)")]
    [SerializeField] private GameObject swordSkeleton;   // rises from the graves (floor)
    [SerializeField] private GameObject bowSkeleton;     // appears in the alcoves (ledges, phase 2)

    [Header("Arena")]
    [SerializeField] private SummonPoint[] points;
    [SerializeField] private SummonSoul soulTemplate;                     // hidden scene object
        [SerializeField] private float riseTime = 0.8f;                       // skeleton grows up out of the ground

    private readonly List<GameObject> alive = new List<GameObject>();
    private readonly List<GameObject> souls = new List<GameObject>();

    public int AliveCount
    {
        get { alive.RemoveAll(a => a == null); return alive.Count; }
    }

    public override bool Usable(HollowKingBoss boss)
    {
        HollowKingConfig cfg = boss.Config;
        if (soulTemplate == null) return false;
        if (AliveCount + PendingCount() >= cfg.maxAlive) return false;
        return PickPoint(boss.Phase, boss.Player, cfg) != null;
    }

    public override IEnumerator Run(HollowKingBoss boss)
    {
        HollowKingConfig cfg = boss.Config;
        Transform player = boss.Player;
        boss.FacePlayer();
        yield return boss.Anim.PlayAndWait("Summon", e =>
        {
            if (e == "souls")
            {
                int count = Mathf.Min(cfg.perSummon, cfg.maxAlive - AliveCount - PendingCount());
                for (int i = 0; i < count; i++)
                {
                    SummonPoint p = PickPoint(boss.Phase, player, cfg);
                    if (p == null) break;
                    p.Busy = true;
                    StartCoroutine(SummonAt(boss, p, cfg, i * 0.15f));
                }
            }
            else if (e == "slam")
            {
                boss.Motor.Squash(1.1f, 0.92f);
                if (boss.Arena != null && boss.Arena.Cam != null) boss.Arena.Cam.Shake(0.12f, 0.15f);
            }
        });
        boss.Anim.PlayIdle();
    }

    public override void Cancel() => ClearAll();

    private IEnumerator SummonAt(HollowKingBoss boss, SummonPoint point, HollowKingConfig cfg, float delay)
    {
        if (delay > 0f) yield return new WaitForSeconds(delay);
        GameObject skeleton = SkeletonFor(point.kind);
        SummonSoul soul = Instantiate(soulTemplate);
        soul.gameObject.SetActive(true);
        souls.Add(soul.gameObject);

        bool arrived = false;
        soul.Fly(boss.Anim.Point(boss.Anim.Set.chest), point.transform.position + Vector3.up * 0.6f, cfg.soulFlightTime, () => arrived = true);
        while (!arrived && soul != null) yield return null;
        if (!arrived) { point.Busy = false; yield break; }          // the player destroyed the soul in flight

        point.Telegraph(cfg.riseDelay);
        yield return new WaitForSeconds(cfg.riseDelay);
        point.StopTelegraph();
        point.Busy = false;
        if (!boss.Fighting || skeleton == null) yield break;

        GameObject minion = Instantiate(skeleton, point.transform.position, Quaternion.identity);
        minion.SetActive(true);
        alive.Add(minion);
        yield return RiseFromGround(minion, point.transform.position.y);
    }

    // Stands the minion on the ground by its collider (works whatever its pivot is), then grows it up out of
    // the ground with its physics and scripts paused, so it can't move, attack or be hit while rising.
    private IEnumerator RiseFromGround(GameObject minion, float groundY)
    {
        Physics2D.SyncTransforms();
        float feet = FeetOffset(minion);
        Vector3 pos = minion.transform.position;
        pos.y = groundY + feet + 0.02f;
        minion.transform.position = pos;

        Rigidbody2D[] bodies = minion.GetComponentsInChildren<Rigidbody2D>();
        var paused = new List<Behaviour>();
        foreach (Rigidbody2D rb in bodies) rb.simulated = false;
        foreach (MonoBehaviour b in minion.GetComponentsInChildren<MonoBehaviour>())
            if (b.enabled) { b.enabled = false; paused.Add(b); }

        Vector3 fullScale = minion.transform.localScale;
        for (float t = 0f; t < riseTime && minion != null; t += Time.deltaTime)
        {
            float k = Mathf.Lerp(0.1f, 1f, Mathf.SmoothStep(0f, 1f, t / riseTime));
            minion.transform.localScale = new Vector3(fullScale.x, fullScale.y * k, fullScale.z);
            minion.transform.position = new Vector3(pos.x, groundY + (feet + 0.02f) * k, pos.z);
            yield return null;
        }
        if (minion == null) yield break;
        minion.transform.localScale = fullScale;
        minion.transform.position = pos;
        foreach (Rigidbody2D rb in bodies) if (rb != null) rb.simulated = true;
        foreach (Behaviour b in paused) if (b != null) b.enabled = true;
    }

    // Distance from the minion's pivot down to the bottom of its solid collider.
    private static float FeetOffset(GameObject minion)
    {
        float bottom = float.MaxValue;
        foreach (Collider2D c in minion.GetComponentsInChildren<Collider2D>())
            if (!c.isTrigger && c.enabled) bottom = Mathf.Min(bottom, c.bounds.min.y);
        if (bottom == float.MaxValue)
            foreach (Renderer r in minion.GetComponentsInChildren<Renderer>()) bottom = Mathf.Min(bottom, r.bounds.min.y);
        return bottom == float.MaxValue ? 0f : minion.transform.position.y - bottom;
    }

    public void ClearAll()
    {
        StopAllCoroutines();
        foreach (GameObject a in alive) if (a != null) Destroy(a);
        foreach (GameObject s in souls) if (s != null) Destroy(s);
        alive.Clear();
        souls.Clear();
        if (points == null) return;
        foreach (SummonPoint p in points)
        {
            if (p == null) continue;
            p.Busy = false;
            p.StopTelegraph();
        }
    }

    private int PendingCount()
    {
        int n = 0;
        if (points != null) foreach (SummonPoint p in points) if (p != null && p.Busy) n++;
        return n;
    }

    private GameObject SkeletonFor(SummonPoint.Kind kind) => kind == SummonPoint.Kind.Grave ? swordSkeleton : bowSkeleton;

    private SummonPoint PickPoint(int phase, Transform player, HollowKingConfig cfg)
    {
        if (points == null) return null;
        var options = new List<SummonPoint>();
        foreach (SummonPoint p in points)
        {
            if (p == null || p.Busy || SkeletonFor(p.kind) == null) continue;
            if (p.kind == SummonPoint.Kind.Alcove && phase < 2) continue;
            if (player != null && Vector2.Distance(p.transform.position, player.position) < cfg.summonMinPlayerDistance) continue;
            options.Add(p);
        }
        return options.Count > 0 ? options[Random.Range(0, options.Count)] : null;
    }
}
