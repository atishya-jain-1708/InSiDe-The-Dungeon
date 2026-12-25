// Assets/Scripts/Editor/Boss/HollowKingArtImporter.cs
// Menu: Tools > Inside The Dungeon > Boss > 1. Import Boss Art
//   - pixel-art import settings (32 pixels per unit, Point filter, no compression) for everything in Assets/Art/Boss
//   - slices the sprite sheets into frames (keeps existing slices when they are already right, so IDs stay stable)
//   - builds Assets/Data/Boss/HollowKingAnimSet (the boss's clips with per-frame timing and events)
//   - creates Assets/Data/Boss/HollowKingConfig the first time (never overwrites your tuning)
// Safe to run again at any time.

using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

public static class HollowKingArtImporter
{
    public const int PPU = 32;
    public const string ArtRoot = "Assets/Art/Boss";
    public const string DataDir = "Assets/Data/Boss";
    public const string AnimSetPath = DataDir + "/HollowKingAnimSet.asset";
    public const string ConfigPath = DataDir + "/HollowKingConfig.asset";
    private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

    /// Extra sheets registered by other editor scripts (e.g. the playtest tools for their own art),
    /// so playtest-only art never needs changes to the committed table.
    public static readonly List<HollowKingAnimTable.SheetInfo> ExtraSheets = new List<HollowKingAnimTable.SheetInfo>();

    [MenuItem("Tools/Inside The Dungeon/Boss/1. Import Boss Art", priority = 1)]
    public static void Run()
    {
        var sheets = HollowKingAnimTable.Sheets.ToDictionary(s => s.file);
        foreach (HollowKingAnimTable.SheetInfo extra in ExtraSheets) sheets[extra.file] = extra;
        var singles = new Dictionary<string, Vector2>();
        for (int i = 0; i < HollowKingAnimTable.SingleNames.Length; i++)
            singles[HollowKingAnimTable.SingleNames[i]] = HollowKingAnimTable.SinglePivots[i];

        int count = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { ArtRoot }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            string name = Path.GetFileNameWithoutExtension(path);
            if (sheets.TryGetValue(name, out HollowKingAnimTable.SheetInfo sheet)) Slice(path, sheet);
            else ImportSingle(path, singles.TryGetValue(name, out Vector2 p) ? p : Center);
            count++;
        }
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        BuildAnimSet();
        Config();
        Debug.Log($"[Boss] Imported {count} textures and built the boss animations. Next: open an empty scene and build the boss scene.");
    }

    // ================================================================ data assets

    /// Builds (or checks) Assets/Data/Boss/HollowKingAnimSet. The file is only rewritten when something
    /// actually changed, so running this on a fresh checkout leaves the committed file untouched.
    public static BossAnimSet BuildAnimSet()
    {
        EnsureFolder(DataDir);
        var set = AssetDatabase.LoadAssetAtPath<BossAnimSet>(AnimSetPath);
        bool created = false;
        if (set == null)
        {
            set = ScriptableObject.CreateInstance<BossAnimSet>();
            AssetDatabase.CreateAsset(set, AnimSetPath);
            created = true;
        }
        var phase1 = new List<BossClip>();
        var phase2 = new List<BossClip>();
        var sheets = HollowKingAnimTable.Sheets.ToDictionary(s => s.file);
        foreach (HollowKingAnimTable.ClipInfo c in HollowKingAnimTable.Clips)
        {
            if (c.phase1Sheet != null) phase1.Add(MakeClip(c, c.phase1Sheet, sheets));
            if (c.phase2Sheet != null) phase2.Add(MakeClip(c, c.phase2Sheet, sheets));
        }
        bool same = !created && SameClips(set.phase1, phase1) && SameClips(set.phase2, phase2)
                    && set.orbRelease == HollowKingAnimTable.OrbRelease && set.fireOrigin == HollowKingAnimTable.FireOrigin
                    && set.chest == HollowKingAnimTable.Chest && set.slamImpact == HollowKingAnimTable.SlamImpact
                    && set.sweepOrigin == HollowKingAnimTable.SweepOrigin;
        if (same) return set;
        set.phase1 = phase1;
        set.phase2 = phase2;
        set.orbRelease = HollowKingAnimTable.OrbRelease;
        set.fireOrigin = HollowKingAnimTable.FireOrigin;
        set.chest = HollowKingAnimTable.Chest;
        set.slamImpact = HollowKingAnimTable.SlamImpact;
        set.sweepOrigin = HollowKingAnimTable.SweepOrigin;
        EditorUtility.SetDirty(set);
        AssetDatabase.SaveAssets();
        Debug.Log("[Boss] Updated the boss animation data (Assets/Data/Boss/HollowKingAnimSet).");
        return set;
    }

    private static bool SameClips(List<BossClip> a, List<BossClip> b)
    {
        if (a == null || b == null || a.Count != b.Count) return false;
        for (int i = 0; i < a.Count; i++)
        {
            BossClip x = a[i], y = b[i];
            if (x == null || y == null || x.name != y.name || x.loop != y.loop) return false;
            if (x.frames == null || x.durations == null || x.events == null) return false;
            if (!x.frames.SequenceEqual(y.frames) || !x.durations.SequenceEqual(y.durations)) return false;
            if (!x.events.Select(e => e ?? "").SequenceEqual(y.events.Select(e => e ?? ""))) return false;
        }
        return true;
    }

    private static BossClip MakeClip(HollowKingAnimTable.ClipInfo c, string sheetName, Dictionary<string, HollowKingAnimTable.SheetInfo> sheets)
    {
        Sprite[] all = Frames($"{ArtRoot}/HollowKing/{sheetName}.png");
        sheets.TryGetValue(sheetName, out HollowKingAnimTable.SheetInfo info);
        int first = Mathf.Clamp(c.first, 0, Mathf.Max(0, all.Length - 1));
        int n = c.count < 0 ? all.Length - first : Mathf.Min(c.count, all.Length - first);
        var clip = new BossClip { name = c.name, loop = c.loop, frames = new Sprite[n], durations = new float[n], events = new string[n] };
        for (int i = 0; i < n; i++)
        {
            int k = first + i;
            clip.frames[i] = all[k];
            clip.durations[i] = info.seconds != null && k < info.seconds.Length ? info.seconds[k] : 0.1f;
            clip.events[i] = info.events != null && k < info.events.Length ? info.events[k] : "";
        }
        if (n == 0) Debug.LogWarning($"[Boss] No frames for clip {c.name} in {sheetName} - is the art in {ArtRoot}/HollowKing?");
        return clip;
    }

    public static HollowKingConfig Config()
    {
        EnsureFolder(DataDir);
        var cfg = AssetDatabase.LoadAssetAtPath<HollowKingConfig>(ConfigPath);
        if (cfg == null)
        {
            cfg = ScriptableObject.CreateInstance<HollowKingConfig>();
            AssetDatabase.CreateAsset(cfg, ConfigPath);
            AssetDatabase.SaveAssets();
        }
        return cfg;
    }

    public static Sprite[] Frames(string path) =>
        AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s => s.rect.x).ToArray();

    // ================================================================ import settings + slicing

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

    private static void Slice(string path, HollowKingAnimTable.SheetInfo sheet)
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

    public static void EnsureFolder(string path)
    {
        string[] parts = path.Split('/');
        string cur = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = cur + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(cur, parts[i]);
            cur = next;
        }
    }
}
