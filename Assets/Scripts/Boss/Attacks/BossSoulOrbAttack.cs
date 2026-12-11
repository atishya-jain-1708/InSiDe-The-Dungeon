// Assets/Scripts/Boss/Attacks/BossSoulOrbAttack.cs
// Main attack: raises a soul orb and hurls it at the player; it homes in for a moment.
// In phase 2 he throws a fan of orbs (only the middle one homes).

using System.Collections;
using UnityEngine;

public class BossSoulOrbAttack : MonoBehaviour
{
    [SerializeField] private BossProjectile orbTemplate;                      // hidden scene object
    [SerializeField] private Vector2 releasePoint = new Vector2(-3.2f, 5.0f); // where the orb leaves his claw (left-facing art)

    public IEnumerator Run(HollowKingBoss boss, Transform player)
    {
        HollowKingConfig cfg = boss.Config;
        if (player != null) boss.Anim.Face(player.position);
        boss.Anim.Play("Cast");
        yield return new WaitForSeconds(cfg.castReleaseTime);

        if (orbTemplate != null)
        {
            Vector3 origin = boss.Anim.Point(releasePoint);
            Vector2 aim = player != null
                ? (Vector2)(player.position + Vector3.up * 0.7f - origin)
                : (boss.Anim.FacingRight ? Vector2.right : Vector2.left);
            int n = boss.Phase >= 2 ? Mathf.Max(1, cfg.phase2OrbCount) : 1;
            float start = -cfg.phase2OrbSpread * (n - 1) / 2f;
            for (int i = 0; i < n; i++)
            {
                Vector2 dir = Quaternion.Euler(0f, 0f, start + i * cfg.phase2OrbSpread) * aim;
                BossProjectile orb = Instantiate(orbTemplate, origin, Quaternion.identity);
                orb.gameObject.SetActive(true);
                bool homes = i == n / 2;
                orb.Launch(dir, cfg.orbSpeed, cfg.orbDamage, homes ? player : null, homes ? cfg.orbHomingTime : 0f, cfg.orbTurnRate);
            }
        }

        yield return new WaitForSeconds(Mathf.Max(0f, cfg.castTotalTime - cfg.castReleaseTime));
        boss.Anim.PlayIdle();
    }
}
