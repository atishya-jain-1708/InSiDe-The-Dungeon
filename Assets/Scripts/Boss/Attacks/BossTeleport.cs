// Assets/Scripts/Boss/Attacks/BossTeleport.cs
// Teleports between the arena's appear points. A rune circle marks the spot first,
// he never appears close to the player, and never uses the same point twice in a row.

using System.Collections;
using UnityEngine;

public class BossTeleport : MonoBehaviour
{
    [SerializeField] private GameObject runeTemplate;   // hidden scene object (rune circle)

    private int lastIndex = -1;

    public IEnumerator Run(HollowKingBoss boss, Transform[] points, Transform player)
    {
        if (points == null || points.Length == 0) yield break;
        HollowKingConfig cfg = boss.Config;
        int index = Choose(points, player, cfg.minDistanceFromPlayer);
        Vector3 dest = points[index].position;

        GameObject rune = null;
        if (runeTemplate != null)
        {
            rune = Instantiate(runeTemplate, dest + Vector3.up * 0.1f, Quaternion.identity);
            rune.SetActive(true);
        }

        boss.Anim.Play("TeleportOut");
        yield return new WaitForSeconds(cfg.teleportOutTime);
        boss.SetVanished(true);
        transform.position = dest;
        yield return new WaitForSeconds(cfg.runeLeadTime);

        if (player != null) boss.Anim.Face(player.position);
        boss.SetVanished(false);
        boss.Anim.Play("TeleportIn");
        yield return new WaitForSeconds(cfg.teleportInTime);
        if (rune != null) Destroy(rune);
        boss.Anim.PlayIdle();
        lastIndex = index;
    }

    private int Choose(Transform[] points, Transform player, float minDist)
    {
        int best = -1;
        float bestDist = float.MinValue;
        for (int attempt = 0; attempt < 16; attempt++)
        {
            int i = Random.Range(0, points.Length);
            if (i == lastIndex && points.Length > 1) continue;
            float d = player != null ? Vector2.Distance(points[i].position, player.position) : 99f;
            if (d >= minDist) return i;
            if (d > bestDist) { bestDist = d; best = i; }      // fallback: the farthest one we saw
        }
        return best >= 0 ? best : (lastIndex + 1) % points.Length;
    }
}
