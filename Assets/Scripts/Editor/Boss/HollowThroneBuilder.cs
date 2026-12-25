// Assets/Scripts/Editor/Boss/HollowThroneBuilder.cs
// Menu: Tools > Inside The Dungeon > Boss > 2. Build Boss Scene (open scene)
// Builds the Hollow Throne arena + the Hollow King into the OPEN scene. No prefab files: everything is in the
// scene, and spawned things (orbs, waves, eruptions...) are copied from hidden "Templates" objects.
// Summon slots are left EMPTY for the enemy team. Run "1. Import Boss Art" first.

using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using I = HollowKingArtImporter;

public static class HollowThroneBuilder
{
    internal const string Art = "Assets/Art/Boss/";
    private const int BossMaxHealth = 40;

    // ------------------------------------------------ arena v5 layout (units; 1 unit = 32 px) - matches the art
    // Floor-first: 18 units of open floor in the middle, 4 jump-through platforms at the walls.
    // Every climb is at most 2.25 units up and 2 across (one normal jump).
    private static readonly Rect[] Solid =
    {
        new Rect(0, 0, 2, 2), new Rect(0, 6, 2, 20),          // left wall, entry doorway at floor level (y 2..6)
        new Rect(44, 0, 2, 2), new Rect(44, 6, 2, 20),        // right wall, exit doorway (y 2..6)
        new Rect(2, 0, 42, 2),                                // floor (top 2)
        new Rect(2, 25, 42, 1),                               // ceiling
        new Rect(2, 23, 5, 2), new Rect(39, 23, 5, 2), new Rect(7, 24, 4, 1), new Rect(35, 24, 4, 1),
    };
    private static readonly Vector3[] OneWay =                 // x, top, width
    {
        new Vector3(2f, 4.25f, 4f), new Vector3(40f, 4.25f, 4f),   // wall balconies
        new Vector3(8f, 6.5f, 6f), new Vector3(32f, 6.5f, 6f),     // bone bridges
    };
    private static readonly Vector2[] Graves = { new Vector2(7.5f, 2f), new Vector2(16f, 2f), new Vector2(30f, 2f), new Vector2(38.5f, 2f) };
    private static readonly Vector2[] Alcoves = { new Vector2(11f, 6.5f), new Vector2(35f, 6.5f) };
    private static readonly string[] AnchorNames = { "Throne", "LeftFloor", "RightFloor", "LeftHigh", "RightHigh", "Crown" };
    private static readonly Vector2[] Anchors =
        { new Vector2(23f, 2.5f), new Vector2(16.5f, 2.5f), new Vector2(29.5f, 2.5f), new Vector2(8f, 10f), new Vector2(38f, 10f), new Vector2(23f, 12f) };
    public static readonly Vector2 EntryDoor = new Vector2(1f, 2f);
    public static readonly Vector2 ExitDoor = new Vector2(45f, 2f);
    public const float FloorY = 2f;

    public class BuildResult
    {
        public GameObject root;
        public BossArena arena;
        public HollowKingBoss boss;
        public BossSummoner summoner;
        public Transform templates;
        public int ground, enemy;
    }

    [MenuItem("Tools/Inside The Dungeon/Boss/2. Build Boss Scene (open scene)", priority = 2)]
    public static void BuildBossScene()
    {
        BuildResult r = BuildCore();
        if (r == null) return;
        SetupCamera();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Selection.activeGameObject = r.root;
        Debug.Log("[Boss] Boss scene built (summon slots empty, no player). Save it (Ctrl+S).");
    }

    /// Builds the arena + boss into the open scene. Returns null if something is missing.
    public static BuildResult BuildCore()
    {
        if (I.Frames(Art + "HollowKing/hollowking_idle.png").Length < 12)
        {
            EditorUtility.DisplayDialog("Hollow King", "The boss art isn't imported yet.\n\nRun Tools > Inside The Dungeon > Boss > 1. Import Boss Art first.", "OK");
            return null;
        }
        Scene scene = SceneManager.GetActiveScene();
        if (scene.name == "SampleScene")
        {
            EditorUtility.DisplayDialog("Hollow King", "Don't build the boss into SampleScene.\n\nMake a new empty scene first (File > New Scene) and save it.", "OK");
            return null;
        }
        if (Object.FindFirstObjectByType<BossArena>() != null)
        {
            EditorUtility.DisplayDialog("Hollow King", "This scene already has the arena. Delete the 'HollowThrone' object first to rebuild.", "OK");
            return null;
        }
        int ground = LayerMask.NameToLayer("Ground");
        int enemy = LayerMask.NameToLayer("Enemy");
        if (ground < 0 || enemy < 0)
        {
            EditorUtility.DisplayDialog("Hollow King", "The project needs the 'Ground' and 'Enemy' layers (Atishay's setup has them). Pull the latest main first.", "OK");
            return null;
        }
        BossAnimSet animSet = I.BuildAnimSet();
        HollowKingConfig config = I.Config();
        LayerMask groundMask = 1 << ground;

        // ---------------------------------------------------------------- arena
        var root = new GameObject("HollowThrone") { layer = 2 };      // Ignore Raycast: it is only the big fight trigger
        var trigger = root.AddComponent<BoxCollider2D>();
        trigger.isTrigger = true;
        trigger.offset = new Vector2(23f, 12.5f);
        trigger.size = new Vector2(40f, 21f);
        var arena = root.AddComponent<BossArena>();
        var bossCam = root.AddComponent<BossCamera>();

        SpriteChild(root.transform, "Background", One(Art + "Arena/arena_background.png"), Vector2.zero, -20);

        Transform solids = Child("Colliders", root.transform, Vector2.zero);
        for (int i = 0; i < Solid.Length; i++) Box($"Solid_{i}", solids, Solid[i], ground);
        Transform bridges = Child("BoneBridges (jump-through)", root.transform, Vector2.zero);
        foreach (Vector3 b in OneWay)
        {
            GameObject bridge = Box("BoneBridge", bridges, new Rect(b.x, b.y - 0.25f, b.z, 0.25f), ground);
            bridge.GetComponent<BoxCollider2D>().usedByEffector = true;
            PlatformEffector2D eff = bridge.AddComponent<PlatformEffector2D>();
            eff.useOneWay = true;
            eff.surfaceArc = 160f;
            bridge.AddComponent<OneWayPlatform>();
        }

        ArenaGate entry = Gate("EntryGate", root.transform, EntryDoor, ground);
        ArenaGate exit = Gate("ExitGate", root.transform, ExitDoor, ground);

        Transform anchorParent = Child("AppearPoints", root.transform, Vector2.zero);
        Transform[] anchors = Anchors.Select((a, i) => Child(AnchorNames[i], anchorParent, a)).ToArray();

        Transform summonParent = Child("SummonPoints", root.transform, Vector2.zero);
        var points = new SummonPoint[Graves.Length + Alcoves.Length];
        for (int i = 0; i < points.Length; i++)
        {
            bool grave = i < Graves.Length;
            Vector2 pos = grave ? Graves[i] : Alcoves[i - Graves.Length];
            Transform pt = Child(grave ? $"Grave_{i + 1}" : $"Bridge_{i - Graves.Length + 1}", summonParent, pos);
            SpriteRenderer glow = SpriteChild(pt, "Glow", One(Art + "FX/fx_grave_glow.png"), Vector2.zero, -5);
            points[i] = pt.gameObject.AddComponent<SummonPoint>();
            points[i].kind = grave ? SummonPoint.Kind.Grave : SummonPoint.Kind.Alcove;
            Set(points[i], "glow", glow);
        }

        // ---------------------------------------------------------------- templates (hidden, copied at runtime)
        Transform templates = Child("Templates (hidden, copied at runtime)", root.transform, new Vector2(-60f, -60f));
        GameObject rune = Animated("RuneMarker", templates, Art + "FX/fx_rune_marker.png", 6f, true, -6);
        rune.SetActive(false);
        BossProjectile orb = Projectile("SoulOrb", templates, Art + "FX/fx_soul_orb.png", 0.35f, 8);
        BossProjectile fireball = Projectile("Fireball", templates, Art + "FX/fx_boss_fireball.png", 0.2f, 8);
        FloorWave shock = Wave("ShockWave", templates, Art + "FX/fx_shockwave.png", new Vector2(1.1f, 1.0f), 6);
        FloorWave scythe = Wave("ScytheWave", templates, Art + "FX/fx_scythe_wave.png", new Vector2(1.5f, 1.4f), 6);
        GameObject dust = Animated("Dust", templates, Art + "FX/fx_dust.png", 14f, false, 4);
        dust.GetComponent<SpriteFrameAnimator>().destroyWhenDone = true;
        dust.SetActive(false);

        GameObject soulGo = Animated("SummonSoul", templates, Art + "FX/fx_summon_soul.png", 10f, true, 7);
        soulGo.layer = enemy;
        Body(soulGo);
        var soulCol = soulGo.AddComponent<CircleCollider2D>();
        soulCol.isTrigger = true;
        soulCol.radius = 0.45f;
        HealthSetup(soulGo.AddComponent<Health>(), 1, 0f, true);
        SummonSoul soul = soulGo.AddComponent<SummonSoul>();
        soulGo.SetActive(false);

        var eruptGo = new GameObject("Eruption");
        eruptGo.transform.SetParent(templates, false);
        Body(eruptGo);
        var zone = eruptGo.AddComponent<BoxCollider2D>();
        zone.isTrigger = true;
        zone.offset = new Vector2(0f, 2.75f);
        zone.size = new Vector2(1.5f, 5.5f);
        GameObject warn = Animated("Warning", eruptGo.transform, Art + "FX/fx_eruption_warning.png", 8f, true, 3);
        GameObject pillar = Animated("Pillar", eruptGo.transform, Art + "FX/fx_eruption.png", 14f, true, 5);
        pillar.SetActive(false);
        var eruption = eruptGo.AddComponent<SoulEruption>();
        Set(eruption, "warning", warn);
        Set(eruption, "pillar", pillar);
        eruptGo.SetActive(false);

        var eruptions = Child("SoulEruptions (phase 2)", root.transform, Vector2.zero).gameObject.AddComponent<SoulEruptions>();
        Set(eruptions, "template", eruption);
        SetMask(eruptions, "groundMask", groundMask);

        // ---------------------------------------------------------------- the boss
        var bossGo = new GameObject("HollowKing") { layer = enemy };
        bossGo.transform.SetParent(root.transform, false);
        bossGo.transform.position = anchors[0].position;
        Body(bossGo);
        var hurtbox = bossGo.AddComponent<CapsuleCollider2D>();
        hurtbox.isTrigger = true;
        hurtbox.offset = new Vector2(0f, 3.4f);
        hurtbox.size = new Vector2(2.4f, 4.4f);
        Health bossHealth = bossGo.AddComponent<Health>();
        HealthSetup(bossHealth, BossMaxHealth, 0f, false);

        Transform visual = Child("Visual", bossGo.transform, Vector2.zero);
        SpriteRenderer body = SpriteChild(visual, "Body", I.Frames(Art + "HollowKing/hollowking_idle.png").FirstOrDefault(), Vector2.zero, -4);
        SpriteRenderer flash = SpriteChild(visual, "Flash", null, Vector2.zero, -3);

        var contact = new GameObject("ContactHitbox") { layer = enemy };
        contact.transform.SetParent(bossGo.transform, false);
        var cbox = contact.AddComponent<BoxCollider2D>();
        cbox.isTrigger = true;
        cbox.offset = new Vector2(0f, 3.2f);
        cbox.size = new Vector2(1.4f, 3.2f);
        contact.AddComponent<ContactDamage>();

        var anim = bossGo.AddComponent<BossAnimator>();
        Set(anim, "animSet", animSet);
        Set(anim, "body", body);
        Set(anim, "flash", flash);
        var motor = bossGo.AddComponent<BossMotor>();
        Set(motor, "visual", visual);
        var teleport = bossGo.AddComponent<BossTeleport>();
        Set(teleport, "runeTemplate", rune);
        Set(bossGo.AddComponent<BossSoulOrbAttack>(), "orbTemplate", orb);
        Set(bossGo.AddComponent<BossFirePatterns>(), "fireballTemplate", fireball);
        var slam = bossGo.AddComponent<BossGraveSlam>();
        Set(slam, "waveTemplate", shock);
        Set(slam, "markerTemplate", rune);
        Set(slam, "dustTemplate", dust);
        Set(bossGo.AddComponent<BossScytheSweep>(), "waveTemplate", scythe);
        var summoner = bossGo.AddComponent<BossSummoner>();
        Set(summoner, "soulTemplate", soul);
        SetArray(summoner, "points", points);

        var barrierGo = new GameObject("HollowKing_Barrier") { layer = enemy };
        barrierGo.transform.SetParent(root.transform, false);
        Body(barrierGo);
        var bcap = barrierGo.AddComponent<CapsuleCollider2D>();
        bcap.isTrigger = true;
        bcap.size = new Vector2(5.6f, 6.6f);
        GameObject bvis = Animated("Visual", barrierGo.transform, Art + "FX/fx_barrier.png", 8f, true, -2);
        var barrier = barrierGo.AddComponent<BossBarrier>();
        Set(barrier, "follow", bossGo.transform);
        Set(barrier, "visual", bvis);

        var boss = bossGo.AddComponent<HollowKingBoss>();
        Set(boss, "config", config);
        Set(boss, "hurtbox", hurtbox);
        Set(boss, "contactHitbox", contact);
        Set(boss, "barrier", barrier);
        Set(boss, "teleport", teleport);
        Set(boss, "summoner", summoner);
        SetMask(boss, "groundMask", groundMask);

        // ---------------------------------------------------------------- UI + arena wiring
        var ui = new GameObject("BossUI").AddComponent<BossHealthBarUI>();
        ui.transform.SetParent(root.transform, false);

        Set(arena, "boss", boss);
        Set(arena, "throne", anchors[0]);
        Set(arena, "crown", anchors[5]);
        SetArray(arena, "appearPoints", anchors);
        Set(arena, "entryGate", entry);
        Set(arena, "exitGate", exit);
        Set(arena, "eruptions", eruptions);
        Set(arena, "healthBar", ui);
        Set(arena, "bossCamera", bossCam);

        return new BuildResult { root = root, arena = arena, boss = boss, summoner = summoner, templates = templates, ground = ground, enemy = enemy };
    }

    public static void SetupCamera()
    {
        Camera cam = Camera.main;
        if (cam == null)
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            cam = go.AddComponent<Camera>();
            go.AddComponent<AudioListener>();
        }
        cam.orthographic = true;
        cam.orthographicSize = 13f;
        cam.transform.position = new Vector3(23f, 13f, -10f);
        cam.backgroundColor = new Color(0.04f, 0.03f, 0.06f);
        cam.clearFlags = CameraClearFlags.SolidColor;
    }

    // ================================================================ small builders (also used by the playtest builder)

    internal static GameObject Box(string name, Transform parent, Rect r, int layer)
    {
        var go = new GameObject(name) { layer = layer };
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(r.x + r.width / 2f, r.y + r.height / 2f, 0f);
        go.AddComponent<BoxCollider2D>().size = new Vector2(r.width, r.height);
        return go;
    }

    private static ArenaGate Gate(string name, Transform parent, Vector2 bottomCentre, int ground)
    {
        Transform g = Child(name, parent, bottomCentre);
        g.gameObject.layer = ground;
        var blocker = g.gameObject.AddComponent<BoxCollider2D>();
        blocker.offset = new Vector2(0f, 2f);
        blocker.size = new Vector2(2f, 4f);
        SpriteRenderer bars = SpriteChild(g, "Bars", One(Art + "Arena/arena_gate.png"), Vector2.zero, 2);
        var gate = g.gameObject.AddComponent<ArenaGate>();
        Set(gate, "bars", bars.transform);
        Set(gate, "blocker", blocker);
        return gate;
    }

    private static BossProjectile Projectile(string name, Transform parent, string sheet, float radius, int order)
    {
        GameObject go = Animated(name, parent, sheet, 12f, true, order);
        Body(go, true);
        var col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = radius;
        BossProjectile p = go.AddComponent<BossProjectile>();
        go.SetActive(false);
        return p;
    }

    private static FloorWave Wave(string name, Transform parent, string sheet, Vector2 size, int order)
    {
        GameObject go = Animated(name, parent, sheet, 14f, true, order);
        Body(go);
        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = size;
        col.offset = new Vector2(0f, size.y * 0.5f);
        FloorWave w = go.AddComponent<FloorWave>();
        go.SetActive(false);
        return w;
    }

    /// Kinematic body (or zero-gravity dynamic for projectiles) so triggers report contacts.
    internal static Rigidbody2D Body(GameObject go, bool dynamicNoGravity = false)
    {
        var rb = go.AddComponent<Rigidbody2D>();
        if (dynamicNoGravity)
        {
            rb.gravityScale = 0f;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        }
        else rb.bodyType = RigidbodyType2D.Kinematic;
        return rb;
    }

    internal static GameObject Animated(string name, Transform parent, string sheet, float fps, bool loop, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        Sprite[] frames = I.Frames(sheet);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = frames.FirstOrDefault();
        sr.sortingOrder = order;
        var a = go.AddComponent<SpriteFrameAnimator>();
        a.frames = frames;
        a.fps = fps;
        a.loop = loop;
        a.randomStart = loop;
        if (frames.Length == 0) Debug.LogWarning($"[Boss] Missing sprite sheet: {sheet}");
        return go;
    }

    internal static SpriteRenderer SpriteChild(Transform parent, string name, Sprite sprite, Vector2 localPos, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = order;
        return sr;
    }

    internal static Transform Child(string name, Transform parent, Vector2 localPos)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        return go.transform;
    }

    internal static Sprite One(string path)
    {
        Sprite s = I.Frames(path).FirstOrDefault();
        if (s == null) Debug.LogWarning($"[Boss] Missing sprite: {path}");
        return s;
    }

    internal static void HealthSetup(Health h, int max, float invincibility, bool destroyOnDeath)
    {
        var so = new SerializedObject(h);
        SetProp(so, "maxHealth", p => p.intValue = max);
        SetProp(so, "invincibilityTime", p => p.floatValue = invincibility);
        SetProp(so, "destroyOnDeath", p => p.boolValue = destroyOnDeath);
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ------------------------------------------------ serialized-field helpers (for private [SerializeField] fields)
    private static void SetProp(SerializedObject so, string field, Action<SerializedProperty> apply)
    {
        SerializedProperty p = so.FindProperty(field);
        if (p == null) { Debug.LogError($"[Boss] {so.targetObject.GetType().Name} has no field '{field}'"); return; }
        apply(p);
    }

    internal static void Set(Object target, string field, Object value)
    {
        var so = new SerializedObject(target);
        SetProp(so, field, p => p.objectReferenceValue = value);
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    internal static void SetMask(Object target, string field, int mask)
    {
        var so = new SerializedObject(target);
        SetProp(so, field, p => p.intValue = mask);
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    internal static void SetEnum(Object target, string field, int index)
    {
        var so = new SerializedObject(target);
        SetProp(so, field, p => p.enumValueIndex = index);
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    internal static void SetArray(Object target, string field, Object[] values)
    {
        var so = new SerializedObject(target);
        SetProp(so, field, p =>
        {
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        });
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
