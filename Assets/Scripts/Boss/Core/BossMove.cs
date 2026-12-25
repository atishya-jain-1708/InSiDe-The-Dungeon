// Assets/Scripts/Boss/Core/BossMove.cs
// Base class for one of the Hollow King's moves. Each move is its own component on the boss and owns
// its whole rhythm: TELL (wind-up the player can read) -> ATTACK -> RECOVERY (he stays put and can be hit).
// HollowKingBoss picks the next move using the weights in HollowKingConfig.

using System.Collections;
using UnityEngine;

public abstract class BossMove : MonoBehaviour
{
    /// The name used in HollowKingConfig (weights, phase-1 opening order).
    public string Id => GetType().Name;

    /// Can this move be used right now? (e.g. the summoner needs free summon slots)
    public virtual bool Usable(HollowKingBoss boss) => true;

    /// Runs the whole move, including its recovery window.
    public abstract IEnumerator Run(HollowKingBoss boss);

    /// Called if the fight ends or resets in the middle of this move: clean up anything left behind.
    public virtual void Cancel() { }
}
