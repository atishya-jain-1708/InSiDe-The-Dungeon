// Assets/Scripts/Editor/Boss/HollowKingAnimTable.cs
// GENERATED with the boss art - do not edit by hand.
// How every boss texture is sliced, how long each frame of the Hollow King is shown (key poses are held,
// in-betweens are quick), which frames fire gameplay events, and how frames are grouped into clips.

using UnityEngine;

public static class HollowKingAnimTable
{
    public struct SheetInfo
    {
        public string file; public int w, h; public Vector2 pivot; public float[] seconds; public string[] events;
        public SheetInfo(string file, int w, int h, Vector2 pivot, float[] seconds = null, string[] events = null)
        { this.file = file; this.w = w; this.h = h; this.pivot = pivot; this.seconds = seconds; this.events = events; }
    }

    public struct ClipInfo
    {
        public string name, phase1Sheet, phase2Sheet; public int first, count; public bool loop;
        public ClipInfo(string name, string p1, string p2, int first, int count, bool loop)
        { this.name = name; phase1Sheet = p1; phase2Sheet = p2; this.first = first; this.count = count; this.loop = loop; }
    }

    // count = -1 means "to the end of the sheet"
    public static readonly ClipInfo[] Clips =
    {
        new ClipInfo("Idle", "hollowking_idle", "hollowking_phase2_idle", 0, -1, true),
        new ClipInfo("Glide", "hollowking_glide", "hollowking_p2_glide", 0, -1, true),
        new ClipInfo("Cast", "hollowking_cast", "hollowking_p2_cast", 0, -1, false),
        new ClipInfo("FireWindup", null, "hollowking_p2_fire", 0, 5, false),
        new ClipInfo("FireChannel", null, "hollowking_p2_fire", 5, 2, true),
        new ClipInfo("FireRecover", null, "hollowking_p2_fire", 7, 4, false),
        new ClipInfo("Summon", "hollowking_summon", "hollowking_p2_summon", 0, -1, false),
        new ClipInfo("TeleportOut", "hollowking_teleport_out", "hollowking_p2_teleport_out", 0, -1, false),
        new ClipInfo("TeleportIn", "hollowking_teleport_in", "hollowking_p2_teleport_in", 0, -1, false),
        new ClipInfo("SlamRise", "hollowking_slam", "hollowking_p2_slam", 0, 3, false),
        new ClipInfo("SlamHover", "hollowking_slam", "hollowking_p2_slam", 3, 2, true),
        new ClipInfo("SlamFall", "hollowking_slam", "hollowking_p2_slam", 5, 2, true),
        new ClipInfo("SlamImpact", "hollowking_slam", "hollowking_p2_slam", 7, 2, false),
        new ClipInfo("SlamRecover", "hollowking_slam", "hollowking_p2_slam", 9, 6, false),
        new ClipInfo("Sweep", null, "hollowking_p2_sweep", 0, -1, false),
        new ClipInfo("Hurt", "hollowking_hurt", "hollowking_p2_hurt", 0, -1, false),
        new ClipInfo("Transform", "hollowking_phase2_transform", null, 0, -1, false),
        new ClipInfo("Death", "hollowking_death", null, 0, -1, false),
    };

    public static readonly SheetInfo[] Sheets =
    {
        new SheetInfo("hollowking_idle", 184, 240, new Vector2(0.5f, 0.0f),
            new[] { 0.105f, 0.105f, 0.105f, 0.105f, 0.105f, 0.105f, 0.105f, 0.105f, 0.105f, 0.105f, 0.105f, 0.105f },
            new[] { "", "", "", "", "", "", "", "", "", "", "", "" }),
        new SheetInfo("hollowking_phase2_idle", 184, 240, new Vector2(0.5f, 0.0f),
            new[] { 0.095f, 0.095f, 0.095f, 0.095f, 0.095f, 0.095f, 0.095f, 0.095f, 0.095f, 0.095f, 0.095f, 0.095f },
            new[] { "", "", "", "", "", "", "", "", "", "", "", "" }),
        new SheetInfo("hollowking_glide", 184, 240, new Vector2(0.5f, 0.0f),
            new[] { 0.085f, 0.085f, 0.085f, 0.085f, 0.085f, 0.085f },
            new[] { "", "", "", "", "", "" }),
        new SheetInfo("hollowking_p2_glide", 184, 240, new Vector2(0.5f, 0.0f),
            new[] { 0.085f, 0.085f, 0.085f, 0.085f, 0.085f, 0.085f },
            new[] { "", "", "", "", "", "" }),
        new SheetInfo("hollowking_cast", 184, 240, new Vector2(0.5f, 0.0f),
            new[] { 0.07f, 0.065f, 0.065f, 0.23f, 0.13f, 0.045f, 0.105f, 0.17f, 0.09f, 0.09f },
            new[] { "", "", "", "", "", "release", "", "", "", "" }),
        new SheetInfo("hollowking_p2_cast", 184, 240, new Vector2(0.5f, 0.0f),
            new[] { 0.063f, 0.058f, 0.058f, 0.207f, 0.117f, 0.04f, 0.094f, 0.153f, 0.081f, 0.081f },
            new[] { "", "", "", "", "", "release", "", "", "", "" }),
        new SheetInfo("hollowking_p2_fire", 184, 240, new Vector2(0.5f, 0.0f),
            new[] { 0.07f, 0.08f, 0.08f, 0.26f, 0.06f, 0.09f, 0.09f, 0.095f, 0.095f, 0.095f, 0.08f },
            new[] { "", "", "", "", "release", "", "", "", "", "", "" }),
        new SheetInfo("hollowking_summon", 184, 240, new Vector2(0.5f, 0.0f),
            new[] { 0.075f, 0.075f, 0.075f, 0.21f, 0.065f, 0.065f, 0.065f, 0.065f, 0.065f, 0.065f, 0.065f, 0.07f, 0.17f, 0.09f, 0.09f, 0.09f },
            new[] { "", "", "", "", "souls", "", "", "", "", "", "", "slam", "", "", "", "" }),
        new SheetInfo("hollowking_p2_summon", 184, 240, new Vector2(0.5f, 0.0f),
            new[] { 0.067f, 0.067f, 0.067f, 0.189f, 0.058f, 0.058f, 0.058f, 0.058f, 0.058f, 0.058f, 0.058f, 0.063f, 0.153f, 0.081f, 0.081f, 0.081f },
            new[] { "", "", "", "", "souls", "", "", "", "", "", "", "slam", "", "", "", "" }),
        new SheetInfo("hollowking_teleport_out", 184, 240, new Vector2(0.5f, 0.0f),
            new[] { 0.06f, 0.06f, 0.11f, 0.045f, 0.045f, 0.045f, 0.045f, 0.05f },
            new[] { "", "", "", "", "", "", "", "gone" }),
        new SheetInfo("hollowking_teleport_in", 184, 240, new Vector2(0.5f, 0.0f),
            new[] { 0.045f, 0.045f, 0.045f, 0.045f, 0.05f, 0.06f, 0.09f, 0.15f },
            new[] { "", "", "", "", "", "", "", "arrived" }),
        new SheetInfo("hollowking_p2_teleport_out", 184, 240, new Vector2(0.5f, 0.0f),
            new[] { 0.054f, 0.054f, 0.099f, 0.04f, 0.04f, 0.04f, 0.04f, 0.045f },
            new[] { "", "", "", "", "", "", "", "gone" }),
        new SheetInfo("hollowking_p2_teleport_in", 184, 240, new Vector2(0.5f, 0.0f),
            new[] { 0.04f, 0.04f, 0.04f, 0.04f, 0.045f, 0.054f, 0.081f, 0.135f },
            new[] { "", "", "", "", "", "", "", "arrived" }),
        new SheetInfo("hollowking_slam", 184, 240, new Vector2(0.5f, 0.0f),
            new[] { 0.07f, 0.075f, 0.075f, 0.15f, 0.15f, 0.06f, 0.06f, 0.075f, 0.12f, 0.21f, 0.21f, 0.21f, 0.21f, 0.1f, 0.1f },
            new[] { "", "", "", "", "", "", "", "impact", "", "", "", "", "", "", "" }),
        new SheetInfo("hollowking_p2_slam", 184, 240, new Vector2(0.5f, 0.0f),
            new[] { 0.063f, 0.067f, 0.067f, 0.135f, 0.135f, 0.054f, 0.054f, 0.067f, 0.108f, 0.189f, 0.189f, 0.189f, 0.189f, 0.09f, 0.09f },
            new[] { "", "", "", "", "", "", "", "impact", "", "", "", "", "", "", "" }),
        new SheetInfo("hollowking_p2_sweep", 184, 240, new Vector2(0.5f, 0.0f),
            new[] { 0.06f, 0.08f, 0.08f, 0.24f, 0.045f, 0.09f, 0.18f, 0.095f, 0.095f, 0.095f },
            new[] { "", "", "", "", "swing", "", "", "", "", "" }),
        new SheetInfo("hollowking_hurt", 184, 240, new Vector2(0.5f, 0.0f),
            new[] { 0.055f, 0.055f, 0.09f, 0.09f, 0.08f, 0.08f },
            new[] { "", "", "", "", "", "" }),
        new SheetInfo("hollowking_p2_hurt", 184, 240, new Vector2(0.5f, 0.0f),
            new[] { 0.055f, 0.055f, 0.09f, 0.09f, 0.08f, 0.08f },
            new[] { "", "", "", "", "", "" }),
        new SheetInfo("hollowking_phase2_transform", 184, 240, new Vector2(0.5f, 0.0f),
            new[] { 0.08f, 0.08f, 0.08f, 0.22f, 0.07f, 0.07f, 0.07f, 0.07f, 0.07f, 0.06f, 0.09f, 0.11f, 0.12f, 0.12f, 0.12f, 0.12f, 0.09f, 0.09f, 0.09f, 0.09f },
            new[] { "", "", "", "", "", "", "", "", "", "flash", "", "", "", "", "", "", "", "", "", "" }),
        new SheetInfo("hollowking_death", 184, 240, new Vector2(0.5f, 0.0f),
            new[] { 0.07f, 0.09f, 0.11f, 0.08f, 0.08f, 0.08f, 0.08f, 0.08f, 0.08f, 0.08f, 0.1f, 0.1f, 0.1f, 0.1f, 0.11f, 0.11f, 0.11f, 0.11f, 0.11f, 0.11f, 0.11f, 0.11f },
            new[] { "", "", "", "", "", "", "", "", "", "", "", "", "", "", "", "", "", "", "", "", "", "fallen" }),
        new SheetInfo("fx_barrier", 192, 224, new Vector2(0.5f, 0.5f)),
        new SheetInfo("fx_soul_orb", 32, 32, new Vector2(0.5f, 0.5f)),
        new SheetInfo("fx_boss_fireball", 16, 16, new Vector2(0.5f, 0.5f)),
        new SheetInfo("fx_summon_soul", 24, 28, new Vector2(0.5f, 0.5f)),
        new SheetInfo("fx_rune_marker", 180, 24, new Vector2(0.5f, 0.5f)),
        new SheetInfo("fx_shockwave", 48, 40, new Vector2(0.5f, 0.0f)),
        new SheetInfo("fx_scythe_wave", 64, 56, new Vector2(0.5f, 0.0f)),
        new SheetInfo("fx_eruption", 64, 192, new Vector2(0.5f, 0.0f)),
        new SheetInfo("fx_eruption_warning", 64, 20, new Vector2(0.5f, 0.0f)),
        new SheetInfo("fx_dust", 96, 32, new Vector2(0.5f, 0.0f)),
    };

    // single sprites and their pivots (anything not listed: centre)
    public static readonly string[] SingleNames = { "arena_background", "arena_gate", "fx_grave_glow", "fx_arrow", "playtest_corridor", "playtest_hall", "playtest_ledge", "playtest_skeleton_sword", "playtest_skeleton_bow" };
    public static readonly Vector2[] SinglePivots = { new Vector2(0.0f, 0.0f), new Vector2(0.5f, 0.0f), new Vector2(0.5f, 0.0f), new Vector2(0.5f, 0.5f), new Vector2(0.0f, 0.0f), new Vector2(0.0f, 0.0f), new Vector2(0.0f, 0.0f), new Vector2(0.5f, 0.0f), new Vector2(0.5f, 0.0f) };

    public static readonly Vector2 OrbRelease = new Vector2(-2.769f, 4.077f);
    public static readonly Vector2 FireOrigin = new Vector2(0.332f, 6.68f);
    public static readonly Vector2 Chest = new Vector2(0.0f, 3.625f);
    public static readonly Vector2 SlamImpact = new Vector2(-2.626f, 1.019f);
    public static readonly Vector2 SweepOrigin = new Vector2(-2.948f, 3.615f);
}
