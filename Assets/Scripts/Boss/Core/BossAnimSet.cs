// Assets/Scripts/Boss/Core/BossAnimSet.cs
// The Hollow King's animations as data: for every clip, its sprites, how long EACH frame is shown,
// and named events on frames (e.g. "release" = the orb leaves his hand).
// Built automatically by Tools > Inside The Dungeon > Boss > 1. Import Boss Art (Assets/Data/Boss/HollowKingAnimSet).

using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class BossClip
{
    public string name;
    public Sprite[] frames;
    public float[] durations;     // seconds per frame - key poses are held longer than in-betweens
    public string[] events;       // event name on each frame ("" = none)
    public bool loop;

    public float Length
    {
        get
        {
            float t = 0f;
            if (durations != null) foreach (float d in durations) t += d;
            return t;
        }
    }
}

[CreateAssetMenu(menuName = "Inside The Dungeon/Boss Anim Set", fileName = "HollowKingAnimSet")]
public class BossAnimSet : ScriptableObject
{
    public List<BossClip> phase1 = new List<BossClip>();
    public List<BossClip> phase2 = new List<BossClip>();

    // Points on the art, in units from his feet, for the LEFT-facing sprites.
    public Vector2 orbRelease = new Vector2(-2.77f, 4.08f);
    public Vector2 fireOrigin = new Vector2(0.33f, 6.68f);
    public Vector2 chest = new Vector2(0f, 3.63f);
    public Vector2 slamImpact = new Vector2(-2.63f, 1.02f);
    public Vector2 sweepOrigin = new Vector2(-2.95f, 3.62f);

    /// Phase-2 version if there is one, otherwise the phase-1 clip (and the other way round).
    public BossClip Get(string clipName, bool phase2Look)
    {
        BossClip c = Find(phase2Look ? phase2 : phase1, clipName);
        return c ?? Find(phase2Look ? phase1 : phase2, clipName);
    }

    private static BossClip Find(List<BossClip> list, string clipName)
    {
        if (list == null) return null;
        foreach (BossClip c in list)
            if (c != null && c.name == clipName) return c;
        return null;
    }
}
