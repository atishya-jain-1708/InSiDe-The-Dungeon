// Assets/Scripts/Boss/Attacks/BossTeleport.cs
// Repositioning by teleport (used by HollowKingBoss.Reposition - at most 30% of the time, never twice in a row).
// A rune circle appears at the destination as he starts to vanish, so the player always sees where he will be.

using System.Collections;
using UnityEngine;

public class BossTeleport : MonoBehaviour
{
    [SerializeField] private GameObject runeTemplate;     // inactive template in the scene

    private GameObject rune;

    public IEnumerator Run(HollowKingBoss boss, Vector2 target)
    {
        Clear();
        rune = BossFeel.Spawn(runeTemplate, target);
        yield return boss.Anim.PlayAndWait("TeleportOut");
        boss.SetVanished(true);
        boss.transform.position = target;
        yield return new WaitForSeconds(boss.Config.runeLeadTime);
        boss.FacePlayer();
        boss.SetVanished(false);
        boss.Motor.Squash(0.8f, 1.2f);
        yield return boss.Anim.PlayAndWait("TeleportIn");
        Clear();
        boss.Anim.PlayIdle();
    }

    public void Cancel() => Clear();

    private void Clear()
    {
        if (rune != null) Destroy(rune);
        rune = null;
    }
}
