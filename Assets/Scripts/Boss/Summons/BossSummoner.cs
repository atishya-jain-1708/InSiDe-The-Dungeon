// Assets/Scripts/Boss/Summons/BossSummoner.cs
// Raises skeletons at the arena's graves and alcoves.
//
// FOR THE ENEMY TEAM: the skeletons themselves are yours. Drag your sword skeleton and bow skeleton
// objects into the two slots below. While both slots are empty the boss simply never summons.
// Requirements for your skeletons: team Health component, find the player by the "Player" tag,
// and work when created in the middle of the fight at a spawn point.
//
// Rules: at most maxAlive alive at once (he stops summoning at the cap), never spawns within
// summonMinPlayerDistance of the player, phase 1 uses graves only, phase 2 adds the alcoves.
// Each spawn is telegraphed: a soul flies to the point, the point glows, then the skeleton rises.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BossSummoner : MonoBehaviour
{
    [Header("Made by the enemy team (leave empty until ready)")]
    [SerializeField] private GameObject swordSkeleton;   // rises from the graves (floor)
    [SerializeField] private GameObject bowSkeleton;     // appears in the alcoves (ledges, phase 2)

    [Header("Arena")]
    [SerializeField] private SummonPoint[] points;
    [SerializeField] private SummonSoul soulTemplate;                     // hidden scene object
    [SerializeField] private Vector2 soulOrigin = new Vector2(0f, 4.5f);  // his ribcage (units from his feet)

    private readonly List<GameObject> alive = new List<GameObject>();
    private readonly List<GameObject> souls = new List<GameObject>();

    public int AliveCount
    {
        get { alive.RemoveAll(a => a == null); return alive.Count; }
    }

    public bool CanSummon(int phase, Transform player)
    {
        HollowKingConfig cfg = GetComponent<HollowKingBoss>().Config;
        if (soulTemplate == null) return false;
        if (AliveCount + PendingCount() >= cfg.maxAlive) return false;
        return PickPoint(phase, player, cfg) != null;
    }

    public IEnumerator Run(HollowKingBoss boss, Transform player)
    {
        HollowKingConfig cfg = boss.Config;
        if (player != null) boss.Anim.Face(player.position);
        boss.Anim.Play("Summon");
        float release = cfg.summonSlamTime * 0.5f;
        yield return new WaitForSeconds(release);

        int count = Mathf.Min(cfg.perSummon, cfg.maxAlive - AliveCount - PendingCount());
        for (int i = 0; i < count; i++)
        {
            SummonPoint p = PickPoint(boss.Phase, player, cfg);
            if (p == null) break;
            p.Busy = true;
            StartCoroutine(SummonAt(boss, p, cfg));
            yield return new WaitForSeconds(0.15f);
        }

        yield return new WaitForSeconds(Mathf.Max(0f, cfg.summonTotalTime - release - 0.15f * count));
        boss.Anim.PlayIdle();
    }

    private IEnumerator SummonAt(HollowKingBoss boss, SummonPoint point, HollowKingConfig cfg)
    {
        GameObject skeleton = SkeletonFor(point.kind);
        SummonSoul soul = Instantiate(soulTemplate);
        soul.gameObject.SetActive(true);
        souls.Add(soul.gameObject);

        bool arrived = false;
        soul.Fly(boss.Anim.Point(soulOrigin), point.transform.position + Vector3.up * 0.6f, cfg.soulFlightTime, () => arrived = true);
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
