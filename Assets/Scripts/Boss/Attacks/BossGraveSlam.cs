// Assets/Scripts/Boss/Attacks/BossGraveSlam.cs
// Brings him TO the player (like Hollow Knight's Soul Master).
// TELL: he rises above the player with his staff overhead and follows them for a moment, a rune marks the
// floor under him, then he stops dead (the lock). ATTACK: he drops, shockwaves roll both ways along the
// floor - jump over them. Phase 2 slams twice. RECOVERY: he slumps beside the player - the big punish window.

using System.Collections;
using UnityEngine;

public class BossGraveSlam : BossMove
{
    [SerializeField] private FloorWave waveTemplate;        // inactive templates in the scene
    [SerializeField] private GameObject markerTemplate;
    [SerializeField] private GameObject dustTemplate;
    [SerializeField] private float trackSpeed = 9f;

    private GameObject marker;

    public override bool Usable(HollowKingBoss boss) => boss.Player != null && boss.Arena != null;

    public override IEnumerator Run(HollowKingBoss boss)
    {
        HollowKingConfig c = boss.Config;
        int count = boss.Phase >= 2 ? Mathf.Max(1, c.slamCountPhase2) : 1;
        float ground = boss.Arena.FloorY;
        for (int s = 0; s < count; s++)
        {
            // ---- rise above the player
            float playerGround = boss.GroundBelow(boss.Player.position, boss.Arena.FloorY);
            float x = ClampX(boss, boss.Player.position.x);
            float top = Mathf.Min(boss.Arena.MaxStandY, playerGround + c.slamHeight);
            boss.FacePlayer();
            boss.Motor.Hover = false;
            boss.Anim.Play("SlamRise");
            boss.Motor.Squash(0.9f, 1.12f);
            yield return boss.Motor.MoveTo(new Vector2(x, top), s == 0 ? c.slamRiseTime : c.slamRiseTime * 0.8f, false);
            boss.Anim.Play("SlamHover");
            Clear();
            marker = BossFeel.Spawn(markerTemplate, new Vector2(x, playerGround));

            // ---- follow the player, then lock (the tell)
            float track = boss.Phase >= 2 ? c.slamTrackTimePhase2 : c.slamTrackTimePhase1;
            for (float t = 0f; t < track; t += Time.deltaTime)
            {
                if (boss.Player == null) break;
                x = Mathf.MoveTowards(boss.transform.position.x, ClampX(boss, boss.Player.position.x), trackSpeed * Time.deltaTime);
                boss.transform.position = new Vector2(x, top);
                ground = boss.GroundBelow(new Vector2(x, top - 6.5f), boss.Arena.FloorY);
                if (marker != null) marker.transform.position = new Vector2(x, ground);
                boss.FacePlayer();
                yield return null;
            }
            ground = boss.GroundBelow(new Vector2(x, top - 6.5f), boss.Arena.FloorY);
            yield return new WaitForSeconds(c.slamLockTime);

            // ---- drop
            boss.Anim.Play("SlamFall");
            boss.SetContact(true);
            boss.Motor.Squash(0.82f, 1.2f);
            float fallTime = Mathf.Max(0.08f, (top - ground) / Mathf.Max(1f, c.slamFallSpeed));
            yield return boss.Motor.MoveTo(new Vector2(x, ground), fallTime, true);
            Clear();
            yield return boss.Anim.PlayAndWait("SlamImpact", e => { if (e == "impact") Impact(boss, x, ground); });
            boss.SetContact(false);
            if (s < count - 1) yield return new WaitForSeconds(0.2f);
        }

        // ---- recovery: slumped right next to the player
        yield return boss.Anim.PlayAndWait("SlamRecover");
        yield return new WaitForSeconds(c.slamRecoverExtra);
        boss.Motor.Hover = true;
        yield return boss.Glide(new Vector2(boss.transform.position.x, ground + 0.5f));
    }

    public override void Cancel() => Clear();

    private void Impact(HollowKingBoss boss, float x, float ground)
    {
        HollowKingConfig c = boss.Config;
        boss.Motor.Squash(1.28f, 0.78f);
        if (boss.Arena.Cam != null) boss.Arena.Cam.Shake(c.slamShake, 0.3f);
        BossFeel.Spawn(dustTemplate, new Vector2(x, ground));
        if (waveTemplate == null) return;
        for (int side = -1; side <= 1; side += 2)
        {
            FloorWave w = Instantiate(waveTemplate, new Vector2(x + side * 0.8f, ground), Quaternion.identity);
            w.gameObject.SetActive(true);
            w.Launch(side, c.slamWaveSpeed, c.slamWaveDamage, boss.GroundMask);
        }
    }

    private static float ClampX(HollowKingBoss boss, float x) => Mathf.Clamp(x, boss.Arena.MinX + 1.5f, boss.Arena.MaxX - 1.5f);

    private void Clear()
    {
        if (marker != null) Destroy(marker);
        marker = null;
    }
}
