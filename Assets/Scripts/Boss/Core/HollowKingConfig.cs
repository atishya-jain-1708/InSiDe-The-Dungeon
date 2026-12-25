// Assets/Scripts/Boss/Core/HollowKingConfig.cs
// Every tuning number for the Hollow King in one asset (Assets/Data/Boss/HollowKingConfig).
// Click the asset and change values in the Inspector - no code needed. Changes made during Play mode stay.

using UnityEngine;

[CreateAssetMenu(menuName = "Inside The Dungeon/Hollow King Config", fileName = "HollowKingConfig")]
public class HollowKingConfig : ScriptableObject
{
    [Header("Phases")]
    [Range(0f, 1f)] public float phase2At = 0.5f;          // fraction of HP where phase 2 starts
    public float introDelay = 0.8f;

    [Header("Rhythm")]
    public float restPhase1 = 0.6f;                         // idle pause after each move's recovery
    public float restPhase2 = 0.4f;
    [Range(0f, 1f)] public float teleportChance = 0.3f;    // otherwise he glides; never two teleports in a row
    public float nearMin = 5f;                              // where he likes to be after repositioning,
    public float nearMaxPhase1 = 9f;                        //   measured from the player (one dash = 6 units)
    public float nearMaxPhase2 = 12f;
    public float glideSpeed = 7f;
    public float runeLeadTime = 0.35f;                      // rune circle shows this long before he appears
    [Tooltip("Phase 1 always opens with these moves in this order, so players can learn him. Names of the move components.")]
    public string[] phase1Opening = { "BossSoulOrbAttack", "BossGraveSlam", "BossSummoner" };

    [Header("Move weights (0 = never)")]
    public float orbWeight1 = 3f, orbWeight2 = 2f;
    public float slamWeight1 = 3f, slamWeight2 = 3f;
    public float summonWeight1 = 2f, summonWeight2 = 2f;
    public float fireWeight1 = 0f, fireWeight2 = 3f;
    public float sweepWeight1 = 0f, sweepWeight2 = 3f;

    [Header("Soul orb")]
    public float orbSpeed = 7f;
    public float orbHomingTime = 1.1f;
    public float orbTurnRate = 70f;
    public int orbDamage = 1;
    public int phase2OrbCount = 3;
    public float phase2OrbSpread = 18f;
    public float orbRecovery = 0.5f;

    [Header("Fire barrage (phase 2)")]
    public float fireballSpeed = 8f;
    public int fireballDamage = 1;
    public int radialCount = 10;
    public int volleys = 3;
    public int volleyCount = 3;
    public float volleySpread = 16f;
    public float volleyInterval = 0.4f;
    public int spiralShots = 16;
    public float spiralStep = 26f;
    public float spiralInterval = 0.09f;
    public float fireRecovery = 0.6f;

    [Header("Grave slam")]
    public float slamHeight = 7f;                 // how far above the player he hovers before slamming
    public float slamRiseTime = 0.45f;
    public float slamTrackTimePhase1 = 0.7f;      // follows the player's x for this long...
    public float slamTrackTimePhase2 = 0.5f;
    public float slamLockTime = 0.3f;             // ...then stops dead for this long (the tell)
    public float slamFallSpeed = 30f;
    public int slamCountPhase2 = 2;               // slams in a row in phase 2
    public float slamWaveSpeed = 9f;
    public int slamWaveDamage = 1;
    public float slamRecoverExtra = 0.25f;        // extra time slumped after the last slam (punish window)

    [Header("Scythe sweep (phase 2)")]
    public float sweepDistanceMin = 4f;
    public float sweepDistanceMax = 8f;
    public float sweepWaveSpeed = 11f;
    public int sweepWaveDamage = 1;
    public float sweepRecovery = 0.5f;

    [Header("Barrier")]
    public float barrierRegenTime = 8f;
    public float barrierStagger = 1.0f;           // he is stunned this long when the barrier breaks

    [Header("Summons")]
    public int maxAlive = 3;
    public int perSummon = 2;
    public float summonMinPlayerDistance = 6f;
    public float soulFlightTime = 0.9f;
    public float riseDelay = 0.9f;

    [Header("Soul-fire eruptions (phase 2)")]
    public float eruptionInterval = 6f;
    public float eruptionWarning = 1.0f;
    public float eruptionBurn = 0.8f;
    public int eruptionDamage = 1;
    public int eruptionsPerWave = 2;

    [Header("Feel")]
    public float hitStop = 0.05f;                 // tiny freeze when the player hits him
    public float hitShake = 0.08f;
    public float slamShake = 0.35f;
    public float transformShake = 0.5f;
    public float hoverAmplitude = 0.12f;
    public float hoverPeriod = 2.2f;

    public float Rest(int phase) => phase >= 2 ? restPhase2 : restPhase1;
    public float NearMax(int phase) => phase >= 2 ? nearMaxPhase2 : nearMaxPhase1;

    public float Weight(string move, int phase)
    {
        bool p2 = phase >= 2;
        switch (move)
        {
            case "BossSoulOrbAttack": return p2 ? orbWeight2 : orbWeight1;
            case "BossGraveSlam": return p2 ? slamWeight2 : slamWeight1;
            case "BossSummoner": return p2 ? summonWeight2 : summonWeight1;
            case "BossFirePatterns": return p2 ? fireWeight2 : fireWeight1;
            case "BossScytheSweep": return p2 ? sweepWeight2 : sweepWeight1;
            default: return 1f;
        }
    }
}
