// Assets/Scripts/Boss/Core/HollowKingConfig.cs
// Every tuning number for the fight, in one asset (Assets/Data/Boss/HollowKingConfig.asset).
// Balance the fight here - no code changes needed. Boss HP is on the boss's Health component.

using UnityEngine;

[CreateAssetMenu(menuName = "Inside The Dungeon/Hollow King Config", fileName = "HollowKingConfig")]
public class HollowKingConfig : ScriptableObject
{
    [Header("Phases")]
    [Range(0f, 1f)] public float phase2At = 0.5f;          // fraction of HP where phase 2 starts

    [Header("Pacing")]
    public float introDelay = 1.2f;
    public float restPhase1 = 1.3f;
    public float restPhase2 = 0.8f;
    [Range(0f, 1f)] public float teleportChance = 0.7f;   // chance he teleports before each attack

    [Header("Animation timings (seconds) - match the sprite sheets")]
    public float teleportOutTime = 0.71f;   // 10 frames at 14 fps
    public float teleportInTime = 0.71f;
    public float castReleaseTime = 0.58f;   // frame 7 of 14 at 12 fps (orb leaves his hand)
    public float castTotalTime = 1.17f;
    public float summonSlamTime = 1.0f;     // frame 11 of 16 at 11 fps
    public float summonTotalTime = 1.45f;
    public float transformFlashTime = 0.82f; // frame 9 of 20 at 11 fps (switch to phase 2)
    public float transformTotalTime = 1.82f;
    public float deathTime = 2.2f;

    [Header("Teleport")]
    public float minDistanceFromPlayer = 6f;
    public float runeLeadTime = 0.35f;      // rune circle shows this long before he appears

    [Header("Soul orb (main attack)")]
    public float orbSpeed = 7f;
    public float orbHomingTime = 1.1f;
    public float orbTurnRate = 70f;         // degrees per second while homing
    public int orbDamage = 1;
    public int phase2OrbCount = 3;
    public float phase2OrbSpread = 18f;

    [Header("Fire patterns (phase 2)")]
    public float fireballSpeed = 8f;
    public int fireballDamage = 1;
    public int radialCount = 14;
    public int volleys = 3;
    public int volleyCount = 3;
    public float volleySpread = 14f;
    public float volleyInterval = 0.35f;
    public int spiralShots = 26;
    public float spiralStep = 21f;
    public float spiralInterval = 0.07f;

    [Header("Barrier (phase 2, only fire breaks it)")]
    public float barrierRegenTime = 8f;

    [Header("Summons")]
    public int maxAlive = 3;
    public int perSummon = 2;
    public float summonMinPlayerDistance = 6f;
    public float soulFlightTime = 0.9f;     // soul flies from his ribcage to the grave
    public float riseDelay = 0.9f;          // grave glows this long before the skeleton rises
}
