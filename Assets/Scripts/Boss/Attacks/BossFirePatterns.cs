// Assets/Scripts/Boss/Attacks/BossFirePatterns.cs
// Phase 2 only. He rises to the crown point above the open floor. TELL: staff raised overhead, crown ablaze
// (held). ATTACK: one of three bullet patterns (ring / aimed volleys / spiral) while he channels.
// RECOVERY: staff comes down, a pause up high (reach him with the fireball, or wait).

using System.Collections;
using UnityEngine;

public class BossFirePatterns : BossMove
{
    [SerializeField] private BossProjectile fireballTemplate;   // inactive template in the scene

    private Coroutine pattern;

    public override bool Usable(HollowKingBoss boss) => boss.Phase >= 2 && boss.Arena != null;

    public override IEnumerator Run(HollowKingBoss boss)
    {
        HollowKingConfig c = boss.Config;
        yield return boss.Reposition(boss.Arena.CrownPosition);
        boss.FacePlayer();
        int kind = Random.Range(0, 3);
        pattern = null;
        yield return boss.Anim.PlayAndWait("FireWindup", e =>
        {
            if (e == "release") pattern = StartCoroutine(Pattern(boss, kind));
        });
        boss.Anim.Play("FireChannel");
        while (pattern != null) yield return null;
        yield return boss.Anim.PlayAndWait("FireRecover");
        boss.Anim.PlayIdle();
        yield return new WaitForSeconds(c.fireRecovery);
    }

    public override void Cancel()
    {
        StopAllCoroutines();
        pattern = null;
    }

    private IEnumerator Pattern(HollowKingBoss boss, int kind)
    {
        HollowKingConfig c = boss.Config;
        if (kind == 0)                                   // two staggered rings
        {
            for (int ring = 0; ring < 2; ring++)
            {
                float offset = ring * 180f / Mathf.Max(1, c.radialCount);
                for (int i = 0; i < c.radialCount; i++)
                    Shoot(boss, Quaternion.Euler(0f, 0f, offset + i * 360f / c.radialCount) * Vector2.right);
                boss.Motor.Squash(1.08f, 0.94f);
                yield return new WaitForSeconds(0.55f);
            }
        }
        else if (kind == 1)                              // aimed volleys with gaps
        {
            for (int v = 0; v < c.volleys; v++)
            {
                if (boss.Player == null) break;
                Vector2 aim = ((Vector2)boss.Player.position + Vector2.up * 0.7f - Origin(boss)).normalized;
                for (int i = 0; i < c.volleyCount; i++)
                    Shoot(boss, Quaternion.Euler(0f, 0f, (i - (c.volleyCount - 1) * 0.5f) * c.volleySpread) * aim);
                boss.Motor.Recoil(-aim, 0.1f);
                yield return new WaitForSeconds(c.volleyInterval);
            }
        }
        else                                             // slow spiral
        {
            float a = Random.Range(0f, 360f);
            for (int i = 0; i < c.spiralShots; i++)
            {
                Shoot(boss, Quaternion.Euler(0f, 0f, a) * Vector2.right);
                a += c.spiralStep;
                yield return new WaitForSeconds(c.spiralInterval);
            }
        }
        yield return new WaitForSeconds(0.2f);
        pattern = null;
    }

    private Vector2 Origin(HollowKingBoss boss) => boss.Anim.Point(boss.Anim.Set.fireOrigin);

    private void Shoot(HollowKingBoss boss, Vector2 dir)
    {
        if (fireballTemplate == null) return;
        BossProjectile f = Instantiate(fireballTemplate, Origin(boss), Quaternion.identity);
        f.gameObject.SetActive(true);
        f.Launch(dir, boss.Config.fireballSpeed, boss.Config.fireballDamage);
    }
}
