// Assets/Scripts/Boss/Arena/BossArena.cs
// The Hollow Throne. Starts the fight when the player walks in, locks the gates,
// switches on the phase-2 soul-fire grates, and opens everything when the boss dies.
// Hook camera locking and music to the events below.

using System.Collections;
using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(Collider2D))]
public class BossArena : MonoBehaviour
{
    [SerializeField] private HollowKingBoss boss;
    [SerializeField] private Transform throne;               // where he first rises
    [SerializeField] private Transform[] appearPoints;       // where he can teleport to
    [SerializeField] private ArenaGate entryGate;
    [SerializeField] private ArenaGate exitGate;
    [SerializeField] private SoulFireGrate[] grates;
    [SerializeField] private CrumblingPlatform[] crumblingPlatforms;
    [SerializeField] private BossHealthBarUI healthBar;
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private float resetDelayAfterPlayerDeath = 2.5f;

    [Header("Hooks (camera lock, music...)")]
    public UnityEvent onFightStarted;
    public UnityEvent onBossDefeated;
    public UnityEvent onFightReset;

    public Transform[] AppearPoints => appearPoints;
    public HollowKingBoss Boss => boss;
    public bool FightActive { get; private set; }

    private bool completed;
    private Health playerHealth;

    private void Reset() => GetComponent<Collider2D>().isTrigger = true;

    private void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
        if (boss != null) boss.gameObject.SetActive(false);
        if (entryGate != null) entryGate.SetOpen(true, true);
        if (exitGate != null) exitGate.SetOpen(false, true);
        SetGrates(false);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (FightActive || completed || boss == null) return;
        Transform root = other.attachedRigidbody != null ? other.attachedRigidbody.transform : other.transform;
        if (!root.CompareTag(playerTag)) return;
        StartFight(root);
    }

    private void StartFight(Transform player)
    {
        FightActive = true;
        if (entryGate != null) entryGate.SetOpen(false);
        playerHealth = player.GetComponent<Health>();
        if (playerHealth != null) playerHealth.onDied.AddListener(OnPlayerDied);
        if (throne != null) boss.transform.position = throne.position;
        boss.gameObject.SetActive(true);
        boss.StartFight(this, player);
        if (healthBar != null) healthBar.Show(boss.Health);
        onFightStarted.Invoke();
    }

    public void EnterPhase2()
    {
        SetGrates(true);
        if (healthBar != null) healthBar.SetPhase2(true);
    }

    public void OnBossDefeated()
    {
        FightActive = false;
        completed = true;
        SetGrates(false);
        if (entryGate != null) entryGate.SetOpen(true);
        if (exitGate != null) exitGate.SetOpen(true);
        if (healthBar != null) healthBar.Hide();
        Unsubscribe();
        onBossDefeated.Invoke();
    }

    private void OnPlayerDied()
    {
        if (FightActive) StartCoroutine(ResetAfterDelay());
    }

    private IEnumerator ResetAfterDelay()
    {
        yield return new WaitForSeconds(resetDelayAfterPlayerDeath);
        ResetArena();
    }

    /// Puts the fight back to the start. The checkpoint/respawn system can call this too.
    /// Keep the respawn point OUTSIDE the arena so walking back in starts the fight again.
    public void ResetArena()
    {
        if (completed) return;
        FightActive = false;
        Unsubscribe();
        if (boss.gameObject.activeSelf) boss.ResetBoss();
        boss.gameObject.SetActive(false);
        SetGrates(false);
        if (crumblingPlatforms != null)
            foreach (CrumblingPlatform c in crumblingPlatforms) if (c != null) c.Restore();
        if (entryGate != null) entryGate.SetOpen(true);
        if (healthBar != null) { healthBar.SetPhase2(false); healthBar.Hide(); }
        onFightReset.Invoke();
    }

    private void SetGrates(bool on)
    {
        if (grates == null) return;
        for (int i = 0; i < grates.Length; i++)
            if (grates[i] != null) grates[i].SetActive(on, i * 2.5f);   // staggered so both never erupt together
    }

    private void Unsubscribe()
    {
        if (playerHealth != null) playerHealth.onDied.RemoveListener(OnPlayerDied);
        playerHealth = null;
    }
}
