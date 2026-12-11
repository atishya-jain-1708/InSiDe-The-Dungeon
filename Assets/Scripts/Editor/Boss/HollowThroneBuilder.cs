// Assets/Scripts/Editor/Boss/HollowThroneBuilder.cs
// Builds the Hollow King fight into the OPEN scene. No prefab files are created: everything lives
// in the scene, and the things that get spawned (orbs, fireballs, souls, skeletons) are copied
// from hidden "template" objects in that same scene.
//
//   Tools > Inside The Dungeon > Boss > 1. Import + Slice Boss Art      (HollowKingArtImporter)
//   Tools > Inside The Dungeon > Boss > 2. Build PLAYTEST Scene          (HollowThronePlaytestBuilder - playtest only, not committed)
//   Tools > Inside The Dungeon > Boss > 3. Build Boss Scene (for GitHub) arena + boss only, summon slots left EMPTY
//
// It also creates: Assets/Animations/Boss/HollowKing.controller (+ clips) and
// Assets/Data/Boss/HollowKingConfig.asset (created once, never overwritten - your tuning is kept).

using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class HollowThroneBuilder
{
    internal const string Art = "Assets/Art/Boss/";
    private const string AnimDir = "Assets/Animations/Boss";
    private const string ClipDir = "Assets/Animations/Boss/HollowKing";
    private const string DataDir = "Assets/Data/Boss";
    private const int BossMaxHealth = 40;

    // ------------------------------------------------ layout (units; 1 unit = 32 px) - matches the design images
    // Arena v4 "forgiving": every climb is at most 2.25 units high and 2 units across (one normal jump),
    // and every raised platform is jump-through.
    private static readonly Rect[] Solid =
    {
        new Rect(0, 0, 2, 8.75f), new Rect(0, 12.75f, 2, 13.25f),   // left wall (entry doorway y 8.75..12.75)
        new Rect(44, 0, 2, 2), new Rect(44, 6, 2, 20),              // right wall (exit doorway y 2..6)
        new Rect(2, 0, 42, 2),                                      // floor (top 2)
        new Rect(19.5f, 2, 7, 1), new Rect(21, 3, 4, 1),            // throne dais, two 1-unit steps (top 4)
        new Rect(2, 25, 42, 1),                                     // ceiling
        new Rect(2, 23, 5, 2), new Rect(39, 23, 5, 2), new Rect(7, 24, 4, 1), new Rect(35, 24, 4, 1),
    };
    private static readonly Vector3[] OneWay =      // x, top, width
    {
        new Vector3(3.5f, 4.25f, 5.5f), new Vector3(37f, 4.25f, 5.5f),   // low bridges
        new Vector3(10f, 6.5f, 5.5f), new Vector3(30.5f, 6.5f, 5.5f),    // mid bridges
        new Vector3(2f, 8.75f, 6f), new Vector3(38f, 8.75f, 6f),         // balconies (entry + archer alcoves)
        new Vector3(16.5f, 8.75f, 3f), new Vector3(26.5f, 8.75f, 3f),    // steps up to the hung bridge
    };
    private static readonly Vector3[] Hung = { new Vector3(19f, 11f, 8f) };   // chain-hung bridge over the throne (jump-through)
    private static readonly Vector3[] Crumble = { new Vector3(15f, 13.25f, 3.5f), new Vector3(27.5f, 13.25f, 3.5f) };
    private static readonly Vector2[] Grates = { new Vector2(15.75f, 3.5f), new Vector2(26.75f, 3.5f) };   // x, width
    private static readonly Vector2[] Graves = { new Vector2(6.25f, 2f), new Vector2(12.75f, 2f), new Vector2(33.25f, 2f), new Vector2(39.75f, 2f) };
    private static readonly Vector2[] Alcoves = { new Vector2(4.5f, 8.75f), new Vector2(41.5f, 8.75f) };
    private static readonly string[] AnchorNames = { "Throne", "LeftBridge", "RightBridge", "Crown", "LeftHigh", "RightHigh" };
    private static readonly Vector2[] Anchors = { new Vector2(23, 4), new Vector2(12.75f, 6.5f), new Vector2(33.25f, 6.5f), new Vector2(23, 11), new Vector2(7.5f, 13.5f), new Vector2(38.5f, 13.5f) };
    public static readonly Vector2 EntryDoor = new Vector2(1f, 8.75f);
    private const float FeetOffset = -0.19f;   // the sprite's smoke reaches a little below his "feet"

    // ================================================================ menu items

    public class BuildResult
    {
        public GameObject root;
        public BossArena arena;
        public BossSummoner summoner;
        public Transform templates;
        public int ground, enemy;
    }

    [MenuItem("Tools/Inside The Dungeon/Boss/3. Build Boss Scene for GitHub (open scene)", priority = 3)]
    public static void BuildForGitHub()
    {
        BuildResult r = BuildCore(false);
        if (r == null) return;
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Selection.activeGameObject = r.root;
        Debug.Log("[Boss] Boss scene built (summon slots empty, no player). Save it (Ctrl+S).");
    }

    /// Builds the arena + boss into the open scene. Returns null if something is missing.
    public static BuildResult BuildCore(bool playtest)
    {
        if (!CheckArt()) return null;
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

        HollowKingConfig config = Config();
        RuntimeAnimatorController controller = BuildAnimator();

        // ---------------------------------------------------------------- arena
        var root = new GameObject("HollowThrone");
        root.layer = 2;   // Ignore Raycast - it's just the big fight trigger
        var trigger = root.AddComponent<BoxCollider2D>();
        trigger.isTrigger = true;
        trigger.offset = new Vector2(23f, 12.5f);
        trigger.size = new Vector2(40f, 21f);
        var arena = root.AddComponent<BossArena>();

        var bg = new GameObject("Background").AddComponent<SpriteRenderer>();
        bg.transform.SetParent(root.transform, false);
        bg.sprite = One(Art + "Arena/arena_background.png");
        bg.sortingOrder = -20;

        Transform solids = Child("Colliders", root.transform, Vector2.zero);
        for (int i = 0; i < Solid.Length; i++) Box($"Solid_{i}", solids, Solid[i], ground);
        Transform bridges = Child("BoneBridges (jump-through)", root.transform, Vector2.zero);
        foreach (Vector3 b in OneWay.Concat(Hung))
        {
            GameObject bridge = Box("BoneBridge", bridges, new Rect(b.x, b.y - 0.25f, b.z, 0.25f), ground);
            MakeOneWay(bridge);
        }

        Transform crumbleParent = Child("CrumblingLedges", root.transform, Vector2.zero);
        var crumbling = new CrumblingPlatform[Crumble.Length];
        for (int i = 0; i < Crumble.Length; i++)
        {
            Vector3 c = Crumble[i];
            GameObject ledge = Box($"Crumbling_{i}", crumbleParent, new Rect(c.x, c.y - 0.45f, c.z, 0.45f), ground);
            Transform vis = Child("Visual", ledge.transform, new Vector2(0f, -0.475f));
            var vsr = vis.gameObject.AddComponent<SpriteRenderer>();
            vsr.sprite = One(Art + "Arena/arena_crumble.png");
            vsr.sortingOrder = -4;
            MakeOneWay(ledge);                        // jump up through it, it only crumbles once you land on top
            crumbling[i] = ledge.AddComponent<CrumblingPlatform>();
            Set(crumbling[i], "solid", ledge.GetComponent<BoxCollider2D>());
            Set(crumbling[i], "visual", vsr);
        }

        Transform grateParent = Child("SoulFireGrates (phase 2)", root.transform, Vector2.zero);
        var grates = new SoulFireGrate[Grates.Length];
        Sprite[] fireFrames = Frames(Art + "Arena/arena_grate_fire.png");
        for (int i = 0; i < Grates.Length; i++)
        {
            Transform g = Child($"Grate_{i}", grateParent, new Vector2(Grates[i].x + Grates[i].y / 2f, 2f));
            var zone = g.gameObject.AddComponent<BoxCollider2D>();
            zone.isTrigger = true;
            zone.offset = new Vector2(0f, 2.2f);
            zone.size = new Vector2(Grates[i].y - 0.3f, 4.2f);
            Transform warn = Child("Warning", g, Vector2.zero);
            var wsr = warn.gameObject.AddComponent<SpriteRenderer>();
            wsr.sprite = One(Art + "Arena/arena_grate_warning.png");
            wsr.sortingOrder = 1;
            Transform fire = Child("Fire", g, Vector2.zero);
            AnimatedSprite(fire.gameObject, fireFrames, 12f, true, 6);
            fire.gameObject.SetActive(false);
            grates[i] = g.gameObject.AddComponent<SoulFireGrate>();
            Set(grates[i], "warning", wsr);
            Set(grates[i], "fire", fire.gameObject);
            Set(grates[i], "damageZone", zone);
        }

        ArenaGate entry = Gate("EntryGate", root.transform, EntryDoor, ground);
        ArenaGate exit = Gate("ExitGate", root.transform, new Vector2(45f, 2f), ground);

        Transform anchorParent = Child("AppearPoints", root.transform, Vector2.zero);
        Transform[] anchors = Anchors.Select((a, i) => Child(AnchorNames[i], anchorParent, a + new Vector2(0f, FeetOffset))).ToArray();

        Transform summonParent = Child("SummonPoints", root.transform, Vector2.zero);
        var points = new SummonPoint[Graves.Length + Alcoves.Length];
        for (int i = 0; i < points.Length; i++)
        {
            bool grave = i < Graves.Length;
            Vector2 pos = grave ? Graves[i] : Alcoves[i - Graves.Length];
            Transform pt = Child(grave ? $"Grave_{i + 1}" : $"Alcove_{i - Graves.Length + 1}", summonParent, pos);
            Transform glow = Child("Glow", pt, Vector2.zero);
            var gsr = glow.gameObject.AddComponent<SpriteRenderer>();
            gsr.sprite = One(Art + "FX/fx_grave_glow.png");
            gsr.sortingOrder = -5;
            points[i] = pt.gameObject.AddComponent<SummonPoint>();
            points[i].kind = grave ? SummonPoint.Kind.Grave : SummonPoint.Kind.Alcove;
            Set(points[i], "glow", gsr);
        }

        // ---------------------------------------------------------------- templates (hidden, copied at runtime)
        Transform templates = Child("Templates (hidden, copied at runtime)", root.transform, new Vector2(-50f, -50f));
        GameObject rune = new GameObject("RuneMarker");
        rune.transform.SetParent(templates, false);
        AnimatedSprite(rune, Frames(Art + "FX/fx_rune_marker.png"), 6f, true, -6);
        rune.SetActive(false);

        BossProjectile orb = Projectile("SoulOrb", templates, Frames(Art + "FX/fx_soul_orb.png"), 0.35f, 8);
        BossProjectile fireball = Projectile("Fireball", templates, Frames(Art + "FX/fx_boss_fireball.png"), 0.2f, 8);

        GameObject soulGo = new GameObject("SummonSoul");
        soulGo.transform.SetParent(templates, false);
        soulGo.layer = enemy;
        AnimatedSprite(soulGo, Frames(Art + "FX/fx_summon_soul.png"), 10f, true, 7);
        var soulRb = soulGo.AddComponent<Rigidbody2D>();
        soulRb.bodyType = RigidbodyType2D.Kinematic;
        var soulCol = soulGo.AddComponent<CircleCollider2D>();
        soulCol.isTrigger = true;
        soulCol.radius = 0.45f;
        HealthSetup(soulGo.AddComponent<Health>(), 1, 0f, true);
        SummonSoul soul = soulGo.AddComponent<SummonSoul>();
        soulGo.SetActive(false);

        // ---------------------------------------------------------------- the boss
        GameObject bossGo = new GameObject("HollowKing");
        bossGo.transform.SetParent(root.transform, false);
        bossGo.transform.position = anchors[0].position;
        bossGo.layer = enemy;
        var body = bossGo.AddComponent<SpriteRenderer>();
        body.sprite = Frames(Art + "HollowKing/hollowking_idle.png").FirstOrDefault();
        body.sortingOrder = -3;
        var animator = bossGo.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;
        var rb = bossGo.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        var hurtbox = bossGo.AddComponent<CapsuleCollider2D>();
        hurtbox.isTrigger = true;
        hurtbox.offset = new Vector2(0f, 4.8f);
        hurtbox.size = new Vector2(2.6f, 5.0f);
        Health bossHealth = bossGo.AddComponent<Health>();
        HealthSetup(bossHealth, BossMaxHealth, 0f, false);

        GameObject contact = new GameObject("ContactHitbox");
        contact.transform.SetParent(bossGo.transform, false);
        contact.layer = enemy;
        var cbox = contact.AddComponent<BoxCollider2D>();
        cbox.isTrigger = true;
        cbox.offset = new Vector2(0f, 4.2f);
        cbox.size = new Vector2(1.8f, 4.2f);
        contact.AddComponent<ContactDamage>();

        var bossAnim = bossGo.AddComponent<BossAnimator>();
        Set(bossAnim, "animator", animator);
        Set(bossAnim, "body", body);

        var teleport = bossGo.AddComponent<BossTeleport>();
        Set(teleport, "runeTemplate", rune);
        var soulOrb = bossGo.AddComponent<BossSoulOrbAttack>();
        Set(soulOrb, "orbTemplate", orb);
        var patterns = bossGo.AddComponent<BossFirePatterns>();
        Set(patterns, "fireballTemplate", fireball);
        var summoner = bossGo.AddComponent<BossSummoner>();
        Set(summoner, "soulTemplate", soul);
        SetArray(summoner, "points", points);

        GameObject barrierGo = new GameObject("HollowKing_Barrier");
        barrierGo.transform.SetParent(root.transform, false);
        barrierGo.layer = enemy;
        var brb = barrierGo.AddComponent<Rigidbody2D>();
        brb.bodyType = RigidbodyType2D.Kinematic;
        var bcap = barrierGo.AddComponent<CapsuleCollider2D>();
        bcap.isTrigger = true;
        bcap.size = new Vector2(6.6f, 8.2f);
        GameObject bvis = new GameObject("Visual");
        bvis.transform.SetParent(barrierGo.transform, false);
        AnimatedSprite(bvis, Frames(Art + "FX/fx_barrier.png"), 8f, true, -2);
        var barrier = barrierGo.AddComponent<BossBarrier>();
        Set(barrier, "follow", bossGo.transform);
        Set(barrier, "visual", bvis);

        var boss = bossGo.AddComponent<HollowKingBoss>();
        Set(boss, "config", config);
        Set(boss, "anim", bossAnim);
        Set(boss, "hurtbox", hurtbox);
        Set(boss, "contactHitbox", contact);
        SetMask(boss, "groundMask", 1 << ground);
        Set(boss, "teleport", teleport);
        Set(boss, "soulOrb", soulOrb);
        Set(boss, "firePatterns", patterns);
        Set(boss, "barrier", barrier);
        Set(boss, "summoner", summoner);

        // ---------------------------------------------------------------- UI + arena wiring
        var ui = new GameObject("BossUI").AddComponent<BossHealthBarUI>();
        ui.transform.SetParent(root.transform, false);

        Set(arena, "boss", boss);
        Set(arena, "throne", anchors[0]);
        SetArray(arena, "appearPoints", anchors);
        Set(arena, "entryGate", entry);
        Set(arena, "exitGate", exit);
        SetArray(arena, "grates", grates);
        SetArray(arena, "crumblingPlatforms", crumbling);
        Set(arena, "healthBar", ui);

        SetupCamera(playtest);

        return new BuildResult { root = root, arena = arena, summoner = summoner, templates = templates, ground = ground, enemy = enemy };
    }

    // ================================================================ camera

    private static void SetupCamera(bool playtest)
    {
        Camera cam = Camera.main;
        if (cam == null)
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            cam = go.AddComponent<Camera>();
            go.AddComponent<AudioListener>();
        }
        cam.orthographic = true;
        cam.orthographicSize = playtest ? 14.5f : 13.4f;     // the whole room on one screen (camera locked)
        cam.transform.position = new Vector3(playtest ? 20f : 23f, 13f, -10f);
        cam.backgroundColor = new Color(0.04f, 0.03f, 0.06f);
        cam.clearFlags = CameraClearFlags.SolidColor;
    }

    // ================================================================ animation

    private static RuntimeAnimatorController BuildAnimator()
    {
        EnsureFolder(ClipDir);
        (string state, string sheet, float fps, bool loop)[] states =
        {
            ("Idle", "hollowking_idle", 9f, true),
            ("Cast", "hollowking_cast", 12f, false),
            ("Summon", "hollowking_summon", 11f, false),
            ("TeleportOut", "hollowking_teleport_out", 14f, false),
            ("TeleportIn", "hollowking_teleport_in", 14f, false),
            ("Hurt", "hollowking_hurt", 14f, false),
            ("Phase2Transform", "hollowking_phase2_transform", 11f, false),
            ("Death", "hollowking_death", 10f, false),
            ("P2_Idle", "hollowking_phase2_idle", 11f, true),
            ("P2_Cast", "hollowking_p2_cast", 12f, false),
            ("P2_Summon", "hollowking_p2_summon", 11f, false),
            ("P2_TeleportOut", "hollowking_p2_teleport_out", 14f, false),
            ("P2_TeleportIn", "hollowking_p2_teleport_in", 14f, false),
            ("P2_Hurt", "hollowking_p2_hurt", 14f, false),
        };
        string ctrlPath = AnimDir + "/HollowKing.controller";
        AssetDatabase.DeleteAsset(ctrlPath);
        AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
        foreach (var s in states)
        {
            AnimationClip clip = Clip($"HollowKing_{s.state}", Frames(Art + $"HollowKing/{s.sheet}.png"), s.fps, s.loop);
            sm.AddState(s.state).motion = clip;
        }
        sm.defaultState = sm.states.First(x => x.state.name == "Idle").state;
        AssetDatabase.SaveAssets();
        return ctrl;
    }

    private static AnimationClip Clip(string name, Sprite[] frames, float fps, bool loop)
    {
        var clip = new AnimationClip { frameRate = fps };
        if (frames.Length > 0)
        {
            var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
            var keys = new ObjectReferenceKeyframe[frames.Length + 1];
            for (int i = 0; i < frames.Length; i++) keys[i] = new ObjectReferenceKeyframe { time = i / fps, value = frames[i] };
            keys[frames.Length] = new ObjectReferenceKeyframe { time = frames.Length / fps, value = frames[frames.Length - 1] };
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
        }
        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        string path = $"{ClipDir}/{name}.anim";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(clip, path);
        return clip;
    }

    // ================================================================ small builders

    private static void MakeOneWay(GameObject go)
    {
        go.GetComponent<BoxCollider2D>().usedByEffector = true;
        PlatformEffector2D effector = go.AddComponent<PlatformEffector2D>();
        effector.useOneWay = true;
        effector.surfaceArc = 160f;
        go.AddComponent<OneWayPlatform>();
    }

    internal static GameObject Box(string name, Transform parent, Rect r, int layer)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(r.x + r.width / 2f, r.y + r.height / 2f, 0f);
        go.layer = layer;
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
        Transform bars = Child("Bars", g, Vector2.zero);
        var sr = bars.gameObject.AddComponent<SpriteRenderer>();
        sr.sprite = One(Art + "Arena/arena_gate.png");
        sr.sortingOrder = 2;
        var gate = g.gameObject.AddComponent<ArenaGate>();
        Set(gate, "bars", bars);
        Set(gate, "blocker", blocker);
        return gate;
    }

    internal static BossProjectile Projectile(string name, Transform parent, Sprite[] frames, float radius, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        AnimatedSprite(go, frames, 12f, true, order);
        var rb = go.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        var col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = radius;
        BossProjectile p = go.AddComponent<BossProjectile>();
        go.SetActive(false);
        return p;
    }

    internal static SpriteFrameAnimator AnimatedSprite(GameObject go, Sprite[] frames, float fps, bool loop, int order)
    {
        if (!go.TryGetComponent(out SpriteRenderer sr)) sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = frames.FirstOrDefault();
        sr.sortingOrder = order;
        var a = go.AddComponent<SpriteFrameAnimator>();
        a.frames = frames;
        a.fps = fps;
        a.loop = loop;
        return a;
    }

    internal static void HealthSetup(Health h, int max, float invincibility, bool destroyOnDeath)
    {
        var so = new SerializedObject(h);
        SetProp(so, "maxHealth", p => p.intValue = max);
        SetProp(so, "invincibilityTime", p => p.floatValue = invincibility);
        SetProp(so, "destroyOnDeath", p => p.boolValue = destroyOnDeath);
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    internal static Transform Child(string name, Transform parent, Vector2 localPos)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        return go.transform;
    }

    private static HollowKingConfig Config()
    {
        EnsureFolder(DataDir);
        string path = DataDir + "/HollowKingConfig.asset";
        var cfg = AssetDatabase.LoadAssetAtPath<HollowKingConfig>(path);
        if (cfg == null)
        {
            cfg = ScriptableObject.CreateInstance<HollowKingConfig>();
            AssetDatabase.CreateAsset(cfg, path);
        }
        return cfg;
    }

    internal static Sprite[] Frames(string path) =>
        AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s => s.rect.x).ToArray();

    internal static Sprite One(string path)
    {
        Sprite s = Frames(path).FirstOrDefault();
        if (s == null) Debug.LogWarning($"[Boss] Missing sprite: {path}");
        return s;
    }

    private static bool CheckArt()
    {
        if (Frames(Art + "HollowKing/hollowking_idle.png").Length >= 12) return true;
        EditorUtility.DisplayDialog("Hollow King", "The boss art isn't imported yet.\n\nRun Tools > Inside The Dungeon > Boss > 1. Import + Slice Boss Art first.", "OK");
        return false;
    }

    private static void EnsureFolder(string path)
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
