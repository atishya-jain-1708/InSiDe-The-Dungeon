// Assets/Scripts/Boss/Attacks/BossScytheSweep.cs
// Phase 2 only. He comes down to the floor a few units from the player.
// TELL: staff pulled far back, held. ATTACK: on the "swing" frame a crescent of soul fire skims the floor
// toward the player - jump over it. RECOVERY: follow-through pose held, then a short pause.

using System.Collections;
using UnityEngine;

public class BossScytheSweep : BossMove
{
    [SerializeField] private FloorWave waveTemplate;     // inactive template in the scene

    public override bool Usable(HollowKingBoss boss) => boss.Phase >= 2 && boss.Player != null && boss.Arena != null;

    public override IEnumerator Run(HollowKingBoss boss)
    {
        HollowKingConfig c = boss.Config;
        float side = Mathf.Sign(boss.transform.position.x - boss.Player.position.x);
        if (side == 0f) side = 1f;
        float x = boss.Player.position.x + side * Random.Range(c.sweepDistanceMin, c.sweepDistanceMax);
        if (x < boss.Arena.MinX + 1.5f || x > boss.Arena.MaxX - 1.5f)
            x = boss.Player.position.x - side * Random.Range(c.sweepDistanceMin, c.sweepDistanceMax);
        x = Mathf.Clamp(x, boss.Arena.MinX + 1.5f, boss.Arena.MaxX - 1.5f);
        yield return boss.Reposition(new Vector2(x, boss.Arena.FloorStandY));
        boss.FacePlayer();
        yield return boss.Anim.PlayAndWait("Sweep", e => { if (e == "swing") Swing(boss); });
        boss.Anim.PlayIdle();
        yield return new WaitForSeconds(c.sweepRecovery);
    }

    private void Swing(HollowKingBoss boss)
    {
        float dir = boss.Anim.FacingRight ? 1f : -1f;
        boss.Motor.Lean(-dir * 7f);
        boss.Motor.Squash(1.12f, 0.92f);
        if (boss.Arena.Cam != null) boss.Arena.Cam.Shake(0.15f, 0.15f);
        if (waveTemplate == null) return;
        FloorWave w = Instantiate(waveTemplate, new Vector2(boss.transform.position.x + dir * 1.4f, boss.Arena.FloorY), Quaternion.identity);
        w.gameObject.SetActive(true);
        w.Launch(dir, boss.Config.sweepWaveSpeed, boss.Config.sweepWaveDamage, boss.GroundMask);
    }
}
