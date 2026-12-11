// Assets/Scripts/Boss/Attacks/BossFirePatterns.cs
// Phase-2 bullet patterns fired from his orb: a ring burst, aimed volleys, or a spiral.

using System.Collections;
using UnityEngine;

public class BossFirePatterns : MonoBehaviour
{
    [SerializeField] private BossProjectile fireballTemplate;                // hidden scene object
    [SerializeField] private Vector2 originPoint = new Vector2(-2.0f, 6.9f); // the orb above his claw (left-facing art)

    public IEnumerator Run(HollowKingBoss boss, Transform player)
    {
        if (fireballTemplate == null) yield break;
        HollowKingConfig cfg = boss.Config;
        if (player != null) boss.Anim.Face(player.position);
        boss.Anim.Play("Cast");
        yield return new WaitForSeconds(cfg.castReleaseTime);

        switch (Random.Range(0, 3))
        {
            case 0: Radial(boss, cfg, Random.Range(0f, 360f)); break;
            case 1: yield return Volleys(boss, player, cfg); break;
            default: yield return Spiral(boss, cfg); break;
        }

        yield return new WaitForSeconds(0.3f);
        boss.Anim.PlayIdle();
    }

    private Vector3 Origin(HollowKingBoss boss) => boss.Anim.Point(originPoint);

    private void Radial(HollowKingBoss boss, HollowKingConfig cfg, float offset)
    {
        for (int i = 0; i < cfg.radialCount; i++)
            Shoot(Origin(boss), Quaternion.Euler(0f, 0f, offset + i * 360f / cfg.radialCount) * Vector2.right, cfg);
    }

    private IEnumerator Volleys(HollowKingBoss boss, Transform player, HollowKingConfig cfg)
    {
        for (int v = 0; v < cfg.volleys; v++)
        {
            Vector3 o = Origin(boss);
            Vector2 aim = player != null ? (Vector2)(player.position + Vector3.up * 0.7f - o) : Vector2.down;
            float start = -cfg.volleySpread * (cfg.volleyCount - 1) / 2f;
            for (int i = 0; i < cfg.volleyCount; i++)
                Shoot(o, Quaternion.Euler(0f, 0f, start + i * cfg.volleySpread) * aim, cfg);
            yield return new WaitForSeconds(cfg.volleyInterval);
        }
    }

    private IEnumerator Spiral(HollowKingBoss boss, HollowKingConfig cfg)
    {
        float a = Random.Range(0f, 360f);
        for (int i = 0; i < cfg.spiralShots; i++)
        {
            Shoot(Origin(boss), Quaternion.Euler(0f, 0f, a) * Vector2.right, cfg);
            a += cfg.spiralStep;
            yield return new WaitForSeconds(cfg.spiralInterval);
        }
    }

    private void Shoot(Vector3 origin, Vector2 dir, HollowKingConfig cfg)
    {
        BossProjectile p = Instantiate(fireballTemplate, origin, Quaternion.identity);
        p.gameObject.SetActive(true);
        p.Launch(dir, cfg.fireballSpeed, cfg.fireballDamage);
    }
}
