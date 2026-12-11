// Assets/Scripts/Editor/Boss/HollowKingArtImporter.cs
// Menu: Tools > Inside The Dungeon > Boss > 1. Import + Slice Boss Art
// Pixel-art import settings (32 pixels per unit, Point filter, no compression) for everything in
// Assets/Art/Boss, and slices the sprite sheets into frames. Safe to run again.

using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

public static class HollowKingArtImporter
{
    public const int PPU = 32;
    private const string Root = "Assets/Art/Boss";

    private struct Sheet
    {
        public string file; public int w, h; public Vector2 pivot;
        public Sheet(string file, int w, int h, Vector2 pivot) { this.file = file; this.w = w; this.h = h; this.pivot = pivot; }
    }

    private static readonly Vector2 Bottom = new Vector2(0.5f, 0f);
    private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

    // Sheets that get sliced (file name -> frame size + pivot)
    private static readonly Sheet[] Sheets =
    {
        new Sheet("hollowking_idle", 232, 256, Bottom),
        new Sheet("hollowking_cast", 232, 256, Bottom),
        new Sheet("hollowking_summon", 232, 256, Bottom),
        new Sheet("hollowking_teleport_out", 232, 256, Bottom),
        new Sheet("hollowking_teleport_in", 232, 256, Bottom),
        new Sheet("hollowking_hurt", 232, 256, Bottom),
        new Sheet("hollowking_phase2_transform", 232, 256, Bottom),
        new Sheet("hollowking_phase2_idle", 232, 256, Bottom),
        new Sheet("hollowking_death", 232, 256, Bottom),
        new Sheet("hollowking_p2_cast", 232, 256, Bottom),
        new Sheet("hollowking_p2_summon", 232, 256, Bottom),
        new Sheet("hollowking_p2_teleport_out", 232, 256, Bottom),
        new Sheet("hollowking_p2_teleport_in", 232, 256, Bottom),
        new Sheet("hollowking_p2_hurt", 232, 256, Bottom),
        new Sheet("arena_grate_fire", 112, 150, Bottom),
        new Sheet("fx_barrier", 240, 280, Center),
        new Sheet("fx_soul_orb", 32, 32, Center),
        new Sheet("fx_boss_fireball", 16, 16, Center),
        new Sheet("fx_player_fireball", 16, 16, Center),
        new Sheet("fx_summon_soul", 24, 28, Center),
        new Sheet("fx_rune_marker", 224, 28, Center),
        new Sheet("fx_slash", 48, 48, Center),
    };

    // Single sprites and their pivots (anything not listed gets a centre pivot)
    private static readonly Dictionary<string, Vector2> SinglePivots = new Dictionary<string, Vector2>
    {
        { "arena_background", Vector2.zero },
        { "playtest_corridor", Vector2.zero },
        { "arena_gate", Bottom },
        { "arena_grate_warning", Bottom },
        { "fx_grave_glow", Bottom },
        { "playtest_skeleton_sword", Bottom },
        { "playtest_skeleton_bow", Bottom },
    };

    [MenuItem("Tools/Inside The Dungeon/Boss/1. Import + Slice Boss Art", priority = 1)]
    public static void Run()
    {
        var sheetByName = new Dictionary<string, Sheet>();
        foreach (Sheet s in Sheets) sheetByName[s.file] = s;

        int count = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Root }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            string name = Path.GetFileNameWithoutExtension(path);
            if (sheetByName.TryGetValue(name, out Sheet sheet)) Slice(path, sheet);
            else ImportSingle(path, SinglePivots.TryGetValue(name, out Vector2 p) ? p : Center);
            count++;
        }
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[Boss] Imported {count} textures. Next: open an empty scene and run step 2.");
    }

    private static TextureImporter Common(string path)
    {
        var ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null) return null;
        ti.textureType = TextureImporterType.Sprite;
        ti.spritePixelsPerUnit = PPU;
        ti.filterMode = FilterMode.Point;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.mipmapEnabled = false;
        ti.alphaIsTransparency = true;
        ti.wrapMode = TextureWrapMode.Clamp;
        ti.maxTextureSize = 8192;
        return ti;
    }

    private static void ImportSingle(string path, Vector2 pivot)
    {
        TextureImporter ti = Common(path);
        if (ti == null) return;
        ti.spriteImportMode = SpriteImportMode.Single;
        var settings = new TextureImporterSettings();
        ti.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        settings.spriteAlignment = (int)SpriteAlignment.Custom;
        settings.spritePivot = pivot;
        ti.SetTextureSettings(settings);
        ti.SaveAndReimport();
    }

    private static void Slice(string path, Sheet sheet)
    {
        TextureImporter ti = Common(path);
        if (ti == null) return;
        ti.spriteImportMode = SpriteImportMode.Multiple;
        ti.SaveAndReimport();

        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        int frames = Mathf.Max(1, tex.width / sheet.w);

        var factory = new SpriteDataProviderFactories();
        factory.Init();
        ISpriteEditorDataProvider provider = factory.GetSpriteEditorDataProviderFromObject(ti);
        provider.InitSpriteEditorDataProvider();
        SpriteRect[] existing = provider.GetSpriteRects();
        if (existing.Length == frames && Mathf.Approximately(existing[0].rect.width, sheet.w) && Mathf.Approximately(existing[0].rect.height, sheet.h))
            return;                                                    // already sliced at this size: keep sprite IDs stable

        var rects = new List<SpriteRect>();
        var ids = new List<SpriteNameFileIdPair>();
        for (int i = 0; i < frames; i++)
        {
            var r = new SpriteRect
            {
                name = $"{sheet.file}_{i}",
                rect = new Rect(i * sheet.w, 0, sheet.w, sheet.h),
                alignment = SpriteAlignment.Custom,
                pivot = sheet.pivot,
                spriteID = GUID.Generate()
            };
            rects.Add(r);
            ids.Add(new SpriteNameFileIdPair(r.name, r.spriteID));
        }
        provider.SetSpriteRects(rects.ToArray());
        var idProvider = provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
        if (idProvider != null) idProvider.SetNameFileIdPairs(ids);
        provider.Apply();
        ti.SaveAndReimport();
    }
}
