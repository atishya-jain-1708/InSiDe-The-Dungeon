// Assets/Scripts/Boss/Arena/SoulEruptions.cs
// Phase 2 pressure without taking away floor space: every few seconds the floor glows under the player
// (and at one more random spot), then soul fire erupts there 1 second later. Keep moving.

using System.Collections;
using UnityEngine;

public class SoulEruptions : MonoBehaviour
{
    [SerializeField] private SoulEruption template;      // inactive template in the scene
    [SerializeField] private float minX = 3.5f;
    [SerializeField] private float maxX = 42.5f;
    [SerializeField] private float floorY = 2f;
    [SerializeField] private LayerMask groundMask;

    private Coroutine run;

    public void Begin(Transform player, HollowKingBoss boss)
    {
        Stop();
        run = StartCoroutine(Loop(player, boss));
    }

    public void Stop()
    {
        if (run != null) StopCoroutine(run);
        run = null;
        foreach (SoulEruption e in GetComponentsInChildren<SoulEruption>()) Destroy(e.gameObject);
    }

    private IEnumerator Loop(Transform player, HollowKingBoss boss)
    {
        yield return new WaitForSeconds(2f);
        while (player != null && boss != null && !boss.IsDead)
        {
            HollowKingConfig c = boss.Config;
            float first = Mathf.Clamp(player.position.x, minX, maxX);
            Spawn(first, Ground(new Vector2(first, player.position.y)), c);
            for (int i = 1; i < c.eruptionsPerWave; i++)
            {
                float x = first;
                for (int tries = 0; tries < 8 && Mathf.Abs(x - first) < 4f; tries++) x = Random.Range(minX, maxX);
                Spawn(x, floorY, c);
            }
            yield return new WaitForSeconds(c.eruptionInterval);
        }
        run = null;
    }

    private float Ground(Vector2 at)
    {
        RaycastHit2D hit = Physics2D.Raycast(at + Vector2.up * 0.5f, Vector2.down, 30f, groundMask);
        return hit.collider != null ? hit.point.y : floorY;
    }

    private void Spawn(float x, float y, HollowKingConfig c)
    {
        if (template == null) return;
        SoulEruption e = Instantiate(template, new Vector2(x, y), Quaternion.identity, transform);
        e.gameObject.SetActive(true);
        e.Begin(c.eruptionWarning, c.eruptionBurn, c.eruptionDamage);
    }
}
