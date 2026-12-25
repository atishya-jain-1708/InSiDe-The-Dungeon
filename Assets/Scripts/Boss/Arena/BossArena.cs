// Assets/Scripts/Boss/Arena/BossArena.cs
// The Hollow Throne. Starts the fight when the player walks in (this object's trigger), closes the gates,
// shows the health bar, hands the camera to BossCamera, turns on the phase-2 eruptions, and opens the exit
// when he dies. If the player dies, the fight resets after a delay (ready for when the game has respawning).
// To place the boss room in a level: move this whole object; everything inside moves with it.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(Collider2D))]
public class BossArena : MonoBehaviour
{
    [SerializeField] private HollowKingBoss boss;
    [SerializeField] private Transform throne;               // his home point (centre of the floor)
    [SerializeField] private Transform crown;                // high point above the open floor (fire barrage)
    [SerializeField] private Transform[] appearPoints;       // where he likes to stand / hover
    [SerializeField] private ArenaGate entryGate;
    [SerializeField] private ArenaGate exitGate;
    [SerializeField] private SoulEruptions eruptions;
    [SerializeField] private BossHealthBarUI healthBar;
    [SerializeField] private BossCamera bossCamera;
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private float resetDelay = 2.5f;
    [Header("Arena space (local to this object)")]
    [SerializeField] private float minX = 2.5f;
    [SerializeField] private float maxX = 43.5f;
    [SerializeField] private float floorY = 2f;
    [SerializeField] private float maxStandY = 16f;          // highest he goes

    public UnityEvent onFightStarted;
    public UnityEvent onBossDefeated;
    public UnityEvent onFightReset;

    public HollowKingBoss Boss => boss;
    public bool FightActive { get; private set; }
    public IEnumerable<Transform> AppearPoints => appearPoints;
    public BossCamera Cam => bossCamera;
    public float MinX => transform.position.x + minX;
    public float MaxX => transform.position.x + maxX;
    public float FloorY => transform.position.y + floorY;
    public float FloorStandY => FloorY + 0.5f;               // he hovers half a unit above the floor
    public float MaxStandY => transform.position.y + maxStandY;
    public Vector2 ThronePosition => throne != null ? (Vector2)throne.position : new Vector2((MinX + MaxX) * 0.5f, FloorStandY);
    public Vector2 CrownPosition => crown != null ? (Vector2)crown.position : ThronePosition + Vector2.up * 9.5f;

    private Transform player;
    private Health playerHealth;
    private bool defeated;

    private void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void Start()
    {
        if (entryGate != null) entryGate.SetOpen(true, true);
        if (exitGate != null) exitGate.SetOpen(false, true);
        if (healthBar != null) healthBar.Hide();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (FightActive || defeated || boss == null) return;
        GameObject who = other.attachedRigidbody != null ? other.attachedRigidbody.gameObject : other.gameObject;
        if (!who.CompareTag(playerTag)) return;
        StartFight(who.transform);
    }

    private void StartFight(Transform who)
    {
        player = who;
        FightActive = true;
        if (entryGate != null) entryGate.SetOpen(false);
        if (exitGate != null) exitGate.SetOpen(false);
        if (healthBar != null) healthBar.Show(boss.Health);
        if (bossCamera != null) bossCamera.Begin(player, boss.transform);
        playerHealth = player.GetComponent<Health>();
        if (playerHealth != null) playerHealth.onDied.AddListener(OnPlayerDied);
        boss.StartFight(this, player);
        onFightStarted?.Invoke();
    }

    public void EnterPhase2()
    {
        if (eruptions != null && player != null) eruptions.Begin(player, boss);
        if (healthBar != null) healthBar.SetPhase2(true);
    }

    public void OnBossDefeated()
    {
        defeated = true;
        FightActive = false;
        if (eruptions != null) eruptions.Stop();
        if (exitGate != null) exitGate.SetOpen(true);
        if (entryGate != null) entryGate.SetOpen(true);
        if (bossCamera != null) bossCamera.End();
        StopListening();
        StartCoroutine(HideBarLater());
        onBossDefeated?.Invoke();
    }

    private IEnumerator HideBarLater()
    {
        yield return new WaitForSeconds(2f);
        if (healthBar != null) healthBar.Hide();
    }

    private void OnPlayerDied()
    {
        if (!FightActive) return;
        StartCoroutine(ResetLater());
    }

    private IEnumerator ResetLater()
    {
        yield return new WaitForSeconds(resetDelay);
        ResetArena();
    }

    /// Puts everything back to how it was before the fight (boss healed, gates open, hazards off).
    public void ResetArena()
    {
        FightActive = false;
        defeated = false;
        StopListening();
        if (boss != null) boss.ResetBoss();
        if (eruptions != null) eruptions.Stop();
        if (entryGate != null) entryGate.SetOpen(true, true);
        if (exitGate != null) exitGate.SetOpen(false, true);
        if (healthBar != null) { healthBar.SetPhase2(false); healthBar.Hide(); }
        if (bossCamera != null) bossCamera.End();
        foreach (BossProjectile p in FindObjectsByType<BossProjectile>(FindObjectsSortMode.None)) if (p.gameObject.activeInHierarchy) Destroy(p.gameObject);
        foreach (FloorWave w in FindObjectsByType<FloorWave>(FindObjectsSortMode.None)) if (w.gameObject.activeInHierarchy) Destroy(w.gameObject);
        onFightReset?.Invoke();
    }

    private void StopListening()
    {
        if (playerHealth != null) playerHealth.onDied.RemoveListener(OnPlayerDied);
        playerHealth = null;
    }
}
