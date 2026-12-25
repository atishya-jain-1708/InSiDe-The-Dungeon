// Assets/Scripts/Boss/Attacks/BossSoulOrbAttack.cs
// TELL: he draws his hand back and the orb swells (held pose). ATTACK: on the "release" frame the orb flies,
// homing for a moment (phase 2: a fan of 3, only the middle one homes). RECOVERY: arm extended, a short pause.

using System.Collections;
using UnityEngine;

public class BossSoulOrbAttack : BossMove
{
    [SerializeField] private BossProjectile orbTemplate;    // inactive template in the scene

    public override IEnumerator Run(HollowKingBoss boss)
    {
        HollowKingConfig c = boss.Config;
        if (boss.Player != null)
        {
            float d = Vector2.Distance(boss.transform.position, boss.Player.position);
            if (d < c.nearMin || d > c.NearMax(boss.Phase)) yield return boss.Reposition();
        }
        boss.FacePlayer();
        yield return boss.Anim.PlayAndWait("Cast", e => { if (e == "release") Fire(boss); });
        boss.Anim.PlayIdle();
        yield return new WaitForSeconds(c.orbRecovery);
    }

    private void Fire(HollowKingBoss boss)
    {
        if (orbTemplate == null || boss.Player == null) return;
        HollowKingConfig c = boss.Config;
        Vector2 from = boss.Anim.Point(boss.Anim.Set.orbRelease);
        Vector2 aim = ((Vector2)boss.Player.position + Vector2.up * 0.7f - from).normalized;
        int n = boss.Phase >= 2 ? Mathf.Max(1, c.phase2OrbCount) : 1;
        for (int i = 0; i < n; i++)
        {
            float angle = (i - (n - 1) * 0.5f) * c.phase2OrbSpread;
            Vector2 dir = Quaternion.Euler(0f, 0f, angle) * aim;
            BossProjectile orb = Instantiate(orbTemplate, from, Quaternion.identity);
            orb.gameObject.SetActive(true);
            bool homes = i == n / 2;
            orb.Launch(dir, c.orbSpeed, c.orbDamage, homes ? boss.Player : null, homes ? c.orbHomingTime : 0f, c.orbTurnRate);
        }
        boss.Motor.Recoil(-aim, 0.15f);
        boss.Motor.Lean(boss.Anim.FacingRight ? -4f : 4f);
    }
}
