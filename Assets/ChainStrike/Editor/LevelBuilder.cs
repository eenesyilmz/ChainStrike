using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Step = ChainStrike.LevelSolution.Step;
using Timing = ChainStrike.LevelSolution.Timing;

namespace ChainStrike.EditorTools
{
    /// <summary>
    /// Builds the menu and all 7 Chain Strike levels from code (layout follows the design doc), so they can be
    /// rebuilt any time: menu "Chain Strike > Tüm Bölümleri Kur", or batch mode
    /// -executeMethod ChainStrike.EditorTools.LevelBuilder.BuildAll
    /// Placeholder art (primitives + the models from ChainStrikeAssets) is used until the final assets arrive; every
    /// object gets a stable name so assets can be swapped and the automatic test can find its targets.
    /// Coordinates: X right, Y up, the camera looks along +Z; puzzles sit on the Z = 0 plane.
    /// </summary>
    [InitializeOnLoad]
    public static class LevelBuilder
    {
        const string Root = "Assets/ChainStrike/";
        const string Scenes = Root + "Scenes/";
        // Only the models that came in ChainStrikeAssets.unitypackage (their materials are remapped to MAIN_MATERIAL).
        const string DeepSea = "Assets/Daniel Mistage/STYLIZED Fantasy Deep Sea Hunter's Station/Models/";
        const string DeepSeaTexture = "Assets/Daniel Mistage/STYLIZED Fantasy Deep Sea Hunter's Station/Textures/TEXTURE.png";

        // Bump when any level layout changes: the open editor then rebuilds every scene by itself once.
        const int LayoutVersion = 27;
        const string VersionKey = "ChainStrike.Layout.BuiltVersion";

        static readonly string[] LevelPaths = Enumerable.Range(1, 10).Select(i => $"{Scenes}Level_{i:00}.unity").ToArray();
        const string MenuPath = Scenes + "Menu.unity";
        const string WeaponSelectPath = Scenes + "WeaponSelect.unity";
        const string IntroPath = Scenes + "Intro.unity";
        const string Garage = "Assets/AssetsStore/Garage_props/Assets/Prefabs/";
        const string DoorPack = "Assets/AN Interactive Physical Door Pack/Prefabs/";

        static LevelBuilder()
        {
            EditorApplication.delayCall += OnEditorReady;
            EditorApplication.playModeStateChanged += s =>
            {
                if (s == PlayModeStateChange.EnteredEditMode) EditorApplication.delayCall += OnEditorReady;
            };
        }

        static void OnEditorReady()
        {
            if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;

            if (EditorPrefs.GetInt(VersionKey, 0) != LayoutVersion)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                BuildAll();
                EditorSceneManager.OpenScene(MenuPath);
                UseMenuAsPlayStart();
                return;
            }

            // The editor sometimes starts on an empty "Untitled" scene: open the menu instead.
            var active = EditorSceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(active.path) && !active.isDirty && System.IO.File.Exists(MenuPath))
                EditorSceneManager.OpenScene(MenuPath);
            UseMenuAsPlayStart();
        }

        /// <summary>Play in the editor always starts at the main menu, whichever scene is open for editing (like the built game).</summary>
        static void UseMenuAsPlayStart()
        {
            var menu = AssetDatabase.LoadAssetAtPath<SceneAsset>(MenuPath);
            if (menu != null && EditorSceneManager.playModeStartScene != menu) EditorSceneManager.playModeStartScene = menu;
        }

        [MenuItem("Chain Strike/Hikaye Kaydını Sıfırla")]
        public static void ResetStorySeen()
        {
            PlayerPrefs.DeleteKey("ChainStrike.Story.Intro");
            PlayerPrefs.Save();
            Debug.Log("Chain Strike: the intro story will play again next time Level 1 starts.");
        }

        [MenuItem("Chain Strike/Yıldız ve Kilitleri Sıfırla")]
        public static void ResetProgress()
        {
            for (int i = 1; i <= 7; i++) PlayerPrefs.DeleteKey("ChainStrike.Stars.Level" + i);
            PlayerPrefs.Save();
        }

        [MenuItem("Chain Strike/Tüm Bölümleri Kur")]
        public static void BuildAll()
        {
            AssetSetup.Run();
            EnsureViewModelLayer();
            BuildMenu();
            BuildWeaponSelect();
            BuildLevel01();
            BuildLevel02();
            BuildLevel03();
            BuildLevel04();
            BuildLevel05();
            BuildLevel06();
            BuildLevel07();
            BuildLevel08();
            BuildLevel09();
            BuildLevel10();
            BuildIntro();
            // Level n must stay at build index n (the menu and "next level" rely on it); extra scenes go last.
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(MenuPath, true) }
                .Concat(LevelPaths.Select(p => new EditorBuildSettingsScene(p, true)))
                .Concat(new[] { new EditorBuildSettingsScene(WeaponSelectPath, true), new EditorBuildSettingsScene(IntroPath, true) }).ToArray();
            AssetDatabase.SaveAssets();
            EditorPrefs.SetInt(VersionKey, LayoutVersion);
            Debug.Log("LevelBuilder: menu + 10 levels + intro built");
        }

        /// <summary>Batch mode: build all scenes, then a Linux player for the automatic test.</summary>
        public static void BuildForTest()
        {
            BuildAll();
            string output = System.Environment.GetEnvironmentVariable("CHAINSTRIKE_BUILD") ?? "/opt/unity/build/ChainStrike/ChainStrike.x86_64";
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Select(s => s.path).ToArray(),
                locationPathName = output,
                target = BuildTarget.StandaloneLinux64,
                options = BuildOptions.None,
            });
            Debug.Log($"LevelBuilder: player build {report.summary.result} -> {output}");
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(1);
        }

        // =================================================================================================
        // Menu
        // =================================================================================================

        static void BuildMenu()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cam = new GameObject("Main Camera").AddComponent<Camera>();
            cam.tag = "MainCamera";
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.07f, 0.08f, 0.1f);
            new GameObject("Menu").AddComponent<MainMenu>();
            EditorSceneManager.SaveScene(scene, MenuPath);
        }

        // =================================================================================================
        // Level 1 – İlk Kopuş: chain holds a crate right above one dummy.
        // =================================================================================================

        public static void BuildLevel01()
        {
            var ctx = Begin(16f, 7f);

            var hook = Box(ctx.room, "Kanca", new Vector3(0f, 5.85f, 0f), new Vector3(0.7f, 0.4f, 0.7f), ctx.mats.steel);
            var crate = HangOnChain("Zincir", new Vector3(0f, MeshBounds(hook).min.y + 0.12f, 0f), 1.6f,
                MakeCrate(ctx, "Agir Sandik", Vector3.zero, new Vector3(0.8f, 0.75f, 0.8f), 150f, useModel: true));
            Dummy(ctx, "Hedef Maket", new Vector3(0f, 0f, 0f));

            var lm = Finish(ctx, 1, "İlk Kopuş", 2, false, frameWidth: 14f, frameHeight: 7.2f, centerY: 3f,
                hint: "Hedefi değil, onu yok edecek şeyi vur.", briefing: "",
                blink: new[] { "Zincir" });

            var story = lm.gameObject.AddComponent<StoryPanels>();
            story.cam = ctx.cam;
            story.seenKey = "ChainStrike.Story.Intro";
            Vector3 crateTop = new Vector3(0f, MeshBounds(crate).max.y, 0f);
            story.panels = new[]
            {
                new StoryPanels.Panel { cameraPosition = new Vector3(-6.5f, 6.2f, -9.5f), lookAt = new Vector3(0f, 2f, 2f),
                    text = "Demirkıyı Tersanesi, bir gece Kara Kanca çetesinin eline geçti." },
                new StoryPanels.Panel { cameraPosition = new Vector3(1.4f, 1.6f, -2.2f), lookAt = new Vector3(0f, 1.2f, 0f),
                    text = "Çete her yere zırhlı muhafızlar dikti. Mermi onlara işlemiyor." },
                new StoryPanels.Panel { cameraPosition = new Vector3(0f, 1.5f, -10f), lookAt = new Vector3(0f, 2.4f, 0f),
                    text = "Ama tersaneyi en iyi tanıyan kişi, eski vinç ustası Deniz'di." },
                new StoryPanels.Panel { cameraPosition = new Vector3(1.8f, crateTop.y - 0.2f, -2.6f), lookAt = crateTop + Vector3.up * 0.3f,
                    text = "Elinde iki mermi var. Ve tavanda, bir muhafızın tam üstünde, zincire asılı bir sandık…" },
            };

            Solution(lm, 3,
                new[] { S("Zincir", 0.5f) },
                new[] { S("Hedef Maket", 0.5f), S("Hedef Maket", 1f) }, LevelManager.State.Lost);
            Save(ctx, 1);
        }

        // =================================================================================================
        // Level 2 – Çatlak Zemin: two dummies on glass (1 hit), one on wood (2 hits) above the cash box.
        // =================================================================================================

        public static void BuildLevel02()
        {
            var ctx = Begin(16f, 7f);

            Fragile(ctx, "Cam Platform", FragileFloor.Kind.Glass, centerX: -3.5f, topY: 3.0f, width: 3.2f);
            Dummy(ctx, "Maket Cam 1", new Vector3(-4.2f, 3.0f, 0f));
            Dummy(ctx, "Maket Cam 2", new Vector3(-2.8f, 3.0f, 0f));

            Fragile(ctx, "Ahsap Platform", FragileFloor.Kind.Wood, centerX: 3.5f, topY: 4.0f, width: 3.2f);
            Dummy(ctx, "Maket Ahsap", new Vector3(3.5f, 4.0f, 0f));
            Vault(ctx, "Haraç Kasasi", new Vector3(3.5f, 0f, 0f), 180f);

            var lm = Finish(ctx, 2, "Çatlak Zemin", 4, true, 14f, 6.8f, 3.2f,
                hint: "Cam tek atışta, ahşap iki atışta kırılır.",
                briefing: "İskele çürük, Deniz. Cam paneller tek darbede gider, ahşap biraz direnir.",
                blink: new[] { "Cam Platform", "Ahsap Platform" });
            Solution(lm, 3,
                new[] { S("Cam Platform", 0.3f), S("Ahsap Platform", 1.5f), S("Ahsap Platform", 0.8f) },
                new[] { S("Cam Platform", 0.3f), S("Ahsap Platform", 1.5f), S("Maket Ahsap", 0.8f), S("Maket Ahsap", 0.8f) },
                LevelManager.State.Lost);
            Save(ctx, 2);
        }

        // =================================================================================================
        // Level 3 – İlk Patlama: one barrel, three dummies around it, one more on a glass bridge whose end
        // reaches into the blast; a crate next to the cash box gets thrown into it.
        // =================================================================================================

        public static void BuildLevel03()
        {
            var ctx = Begin(18f, 7f);

            Barrel(ctx, "Varil", new Vector3(0f, 0f, 0f));
            Dummy(ctx, "Maket 1", new Vector3(-1.8f, 0f, 0f));
            Dummy(ctx, "Maket 2", new Vector3(1.8f, 0f, 0f));
            Dummy(ctx, "Maket 3", new Vector3(3.4f, 0f, 0f));

            Fragile(ctx, "Cam Kopru", FragileFloor.Kind.Glass, centerX: -4.95f, topY: 4.0f, width: 5.1f, posts: false);
            Box(ctx.room, "Kopru Direk", new Vector3(-7.45f, 1.95f, 0f), new Vector3(0.2f, 3.9f, 0.2f), ctx.mats.steel);
            Dummy(ctx, "Maket Kopru", new Vector3(-6.0f, 4.0f, 0f));

            MakeCrate(ctx, "Sandik", new Vector3(4.9f, 0f, 0f), new Vector3(0.8f, 0.8f, 0.8f), 60f, useModel: false, kinematic: false);
            Vault(ctx, "Haraç Kasasi", new Vector3(6.25f, 0f, 0f), 180f);

            var lm = Finish(ctx, 3, "İlk Patlama", 2, true, 16f, 6.8f, 3f,
                hint: "Varilin etki alanı, köprünün ucuna kadar uzanıyor.",
                briefing: "Hangarda yakıt varilleri var. Biri patlarsa çevresinde ayakta kalan olmaz.",
                blink: new[] { "Varil" });
            Solution(lm, 3,
                new[] { S("Varil", 0.3f) },
                new[] { S("Cam Kopru", 0.3f), S("Varil", 2f) }, LevelManager.State.Won, wrongMaxStars: 1);
            Save(ctx, 3);
        }

        // =================================================================================================
        // Level 4 – Düşen Yük: a hanging barrel high above two dummies; when its chain is cut it lands, explodes
        // and sets off a ground barrel next to two more. A rope holds a heavy anchor over the last dummy.
        // Shooting the hanging barrel itself makes it explode in the air, out of reach of everything.
        // =================================================================================================

        public static void BuildLevel04()
        {
            var ctx = Begin(18f, 11f);

            var hanging = Barrel(ctx, "Asili Varil", Vector3.zero, hanging: true);
            HangOnChain("Varil Zinciri", new Vector3(-5.0f, ctx.beamBottom, 0f), 1.6f, hanging);
            Dummy(ctx, "Maket Sol 1", new Vector3(-5.8f, 0f, 0f));
            Dummy(ctx, "Maket Sol 2", new Vector3(-6.6f, 0f, 0f));

            Barrel(ctx, "Yer Varili", new Vector3(-0.2f, 0f, 0f));
            Dummy(ctx, "Maket Orta 1", new Vector3(0.8f, 0f, 0f));
            Dummy(ctx, "Maket Orta 2", new Vector3(1.8f, 0f, 0f));

            MakeCrate(ctx, "Sandik", new Vector3(3.6f, 0f, 0f), new Vector3(0.8f, 0.8f, 0.8f), 60f, useModel: false, kinematic: false);
            Vault(ctx, "Haraç Kasasi", new Vector3(4.75f, 0f, 0f), 180f);

            var anchor = MakeCrate(ctx, "Capa", Vector3.zero, new Vector3(1f, 1f, 1f), 200f, useModel: false);
            HangOnChain("Capa Ipi", new Vector3(7.2f, ctx.beamBottom, 0f), 1.6f, anchor);
            Dummy(ctx, "Maket Sag", new Vector3(7.2f, 0f, 0f));

            var lm = Finish(ctx, 4, "Düşen Yük", 3, true, 17f, 10.6f, 5.2f,
                hint: "Neyi vurduğun kadar, nerede patlayacağı da önemli.",
                briefing: "Depodaki variller havada asılı. Neyi vurduğun kadar, nereye düştükleri de önemli.",
                blink: new[] { "Varil Zinciri", "Capa Ipi" });
            Solution(lm, 3,
                new[] { S("Varil Zinciri", 0.3f), S("Capa Ipi", 3f) },
                new[] { S("Asili Varil", 0.3f), S("Yer Varili", 2f), S("Capa Ipi", 2f) }, LevelManager.State.Lost);
            Save(ctx, 4);
        }

        // =================================================================================================
        // Level 5 – Sarkaç: a swinging weight; cut at the bottom while moving left it smashes the wooden tower
        // with three dummies, moving right it hits the civilian. A fourth dummy stands on a glass shelf in front.
        // =================================================================================================

        public static void BuildLevel05()
        {
            var ctx = Begin(18f, 11f);

            MakePendulum(ctx, pivot: new Vector3(0f, 10.0f, 0f), length: 5.5f, period: 5f); // slow swing, easy to time

            Fragile(ctx, "Ahsap Kule", FragileFloor.Kind.Wood, centerX: -4.5f, topY: 2.8f, width: 2.4f); // the released weight hits this plank
            Dummy(ctx, "Maket Kule 1", new Vector3(-3.9f, 2.8f, 0f));
            Dummy(ctx, "Maket Kule 2", new Vector3(-4.5f, 2.8f, 0f));
            Dummy(ctx, "Maket Kule 3", new Vector3(-5.1f, 2.8f, 0f));
            Vault(ctx, "Haraç Kasasi", new Vector3(-2.6f, 0f, 0f), 180f); // the weight drops onto it after smashing the tower

            Dummy(ctx, "Sivil", new Vector3(4.3f, 0f, 0f), civilian: true); // where the weight lands if cut moving right

            // Left of the civilian so the shelf does not hide them from the camera.
            Fragile(ctx, "Cam Raf", FragileFloor.Kind.Glass, centerX: 1.6f, topY: 2.6f, width: 1.6f, depth: 1.2f, z: -1.6f);
            Dummy(ctx, "Maket Raf", new Vector3(1.6f, 2.6f, -1.6f));

            var lm = Finish(ctx, 5, "Sarkaç", 3, true, 17f, 10.6f, 5f,
                hint: "Mavi maketi koru. Doğru anı bekle.",
                briefing: "Kaptanın odasındaki sarkaç hiç durmuyor. Dikkat et, içeride işçilerimizden biri var.",
                blink: new[] { "Sarkac Ipi" });
            Solution(lm, 2,
                new[] { S("Sarkac Ipi", 0f, Timing.PendulumBottomMovingLeft), S("Cam Raf", 2.5f) },
                new[] { S("Sarkac Ipi", 0f, Timing.PendulumBottomMovingRight) }, LevelManager.State.Lost);
            Save(ctx, 5);
        }

        // =================================================================================================
        // Level 6 – Rampa: a sea mine on a rope at the top of a ramp. Released at the right moment it rolls over
        // the moving platform that bridges the gap and explodes among three dummies; too early or late it falls
        // into the gap and goes off next to the civilian. Two more dummies stand on a glass ledge.
        // =================================================================================================

        public static void BuildLevel06()
        {
            var ctx = Begin(20f, 9f);

            // Upper deck and an 18° ramp: the mine reaches the gap at about 4.3 m/s, slow enough that without the
            // platform it drops into the 5 m gap instead of flying across it.
            Box(ctx.room, "Ust Iskele", new Vector3(-8.25f, 4.85f, 0f), new Vector3(2.5f, 0.3f, 2.4f), ctx.mats.steel);
            Box(ctx.room, "Ust Iskele Direk", new Vector3(-8.25f, 2.35f, 0.9f), new Vector3(0.3f, 4.7f, 0.3f), ctx.mats.steel);
            Ramp(ctx, "Rampa", new Vector2(-7.0f, 5.0f), new Vector2(-2.5f, 3.5f), 2.4f);

            // Target deck beyond the gap (x 2.5 .. 9.8).
            Box(ctx.room, "Hedef Iskele", new Vector3(6.15f, 3.35f, 0f), new Vector3(7.3f, 0.3f, 2.4f), ctx.mats.steel);
            Box(ctx.room, "Hedef Direk 1", new Vector3(3.0f, 1.6f, 0.9f), new Vector3(0.3f, 3.2f, 0.3f), ctx.mats.steel);
            Box(ctx.room, "Hedef Direk 2", new Vector3(9.3f, 1.6f, 0.9f), new Vector3(0.3f, 3.2f, 0.3f), ctx.mats.steel);
            Dummy(ctx, "Maket Iskele 1", new Vector3(3.3f, 3.5f, 0f));
            Dummy(ctx, "Maket Iskele 2", new Vector3(4.1f, 3.5f, 0f));
            Dummy(ctx, "Maket Iskele 3", new Vector3(4.9f, 3.5f, 0f));
            MakeCrate(ctx, "Sandik", new Vector3(5.9f, 3.5f, 0f), new Vector3(0.7f, 0.7f, 0.7f), 50f, useModel: false, kinematic: false);
            Vault(ctx, "Haraç Kasasi", new Vector3(7.0f, 3.5f, 0f), 180f);

            // Low enough that the dummies' heads stay clear of the ceiling beam (bottom at 8.0 m).
            Fragile(ctx, "Cam Cikinti", FragileFloor.Kind.Glass, centerX: 8.7f, topY: 6.0f, width: 1.8f, posts: false);
            Box(ctx.room, "Cikinti Kolu", new Vector3(9.75f, 5.85f, 0f), new Vector3(0.3f, 0.2f, 1.6f), ctx.mats.steel);
            Dummy(ctx, "Maket Cikinti 1", new Vector3(8.2f, 6.0f, 0f));
            Dummy(ctx, "Maket Cikinti 2", new Vector3(9.2f, 6.0f, 0f));

            // The civilian stands in the gap, below the platform's path.
            Dummy(ctx, "Sivil", new Vector3(-1.0f, 0f, 0f), civilian: true);

            var platform = Box(ctx.room, "Hareketli Platform", new Vector3(0f, 3.35f, 0f), new Vector3(5f, 0.3f, 2.4f), ctx.mats.wood);
            platform.isStatic = false;
            platform.AddComponent<Rigidbody>().isKinematic = true;
            var mp = platform.AddComponent<MovingPlatform>();
            mp.pointA = new Vector3(0f, 3.35f, 0f);  // bridging the gap
            mp.pointB = new Vector3(0f, 3.35f, 3.6f); // pulled back towards the wall
            mp.speed = 1.5f;
            mp.waitAtEnds = 1f;

            // Mine resting on the upper part of the ramp, held by a chain.
            const float rampAngle = 18.43f;
            float rampY = 5.0f - (0.5f / 4.5f) * 1.5f; // ramp surface height at x = -6.5
            var mine = Ball(ctx, "Mayin", new Vector3(-6.5f, rampY + 0.45f / Mathf.Cos(rampAngle * Mathf.Deg2Rad) + 0.05f, 0f), 0.45f, 100f, ctx.mats.explosive);
            var mineBarrel = mine.AddComponent<ExplosiveBarrel>();
            mineBarrel.explodeOnImpact = true;
            mineBarrel.radius = 3f; // a sea mine: smaller blast than a fuel barrel
            HangOnChain("Mayin Zinciri", new Vector3(-6.5f, ctx.beamBottom, 0f), ctx.beamBottom - (mine.transform.position.y + 0.45f), mine, alignPayload: false);

            var lm = Finish(ctx, 6, "Rampa", 3, true, 21f, 8.8f, 4f,
                hint: "Platform boşluğu kapatırken mayın oradan geçmeli.",
                briefing: "Şantiyede rampa da yük platformu da çalışıyor. Zamanlamayı tutturursan tek mayın yeter.",
                blink: new[] { "Mayin Zinciri" });
            Solution(lm, 2,
                new[] { S("Mayin Zinciri", 2.55f, Timing.PlatformCenteredAtA), S("Cam Cikinti", 3f) },
                new[] { S("Mayin Zinciri", 5.95f, Timing.PlatformCenteredAtA) }, LevelManager.State.Lost);
            Save(ctx, 6);
        }

        // =================================================================================================
        // Level 7 – Büyük Zincir: an iron ball rolls down a ramp into barrel A (two dummies beside it, two on the
        // glass floor above), A sets off the hanging barrel C over two more; the pendulum, cut moving left,
        // knocks the last two off a wooden shelf. Barrel B next to a civilian must not go off.
        // =================================================================================================

        public static void BuildLevel07()
        {
            var ctx = Begin(22f, 11f);

            Ramp(ctx, "Rampa", new Vector2(-10.2f, 3.6f), new Vector2(-5.4f, 0f), 2.4f);
            float rampY = 3.6f - (0.6f / 4.8f) * 3.6f; // ramp surface at x = -9.6
            var ball = Ball(ctx, "Celik Gulle", new Vector3(-9.6f, rampY + 0.45f / Mathf.Cos(36.9f * Mathf.Deg2Rad) + 0.05f, 0f), 0.45f, 150f, ctx.mats.steel);
            HangOnChain("Gulle Ipi", new Vector3(-9.6f, ctx.beamBottom, 0f), ctx.beamBottom - (ball.transform.position.y + 0.45f), ball, alignPayload: false);

            Barrel(ctx, "Varil A", new Vector3(-4.6f, 0f, 0f));
            Dummy(ctx, "Maket A1", new Vector3(-3.6f, 0f, 0f));
            Dummy(ctx, "Maket A2", new Vector3(-2.8f, 0f, 0f));
            Fragile(ctx, "Cam Zemin", FragileFloor.Kind.Glass, centerX: -4.3f, topY: 3.0f, width: 4.2f);
            Dummy(ctx, "Maket Cam 1", new Vector3(-5.4f, 3.0f, 0f));
            Dummy(ctx, "Maket Cam 2", new Vector3(-3.6f, 3.0f, 0f));

            var c = Barrel(ctx, "Varil C", Vector3.zero, hanging: true);
            HangOnChain("Varil C Zinciri", new Vector3(-1.6f, ctx.beamBottom, 0f), ctx.beamBottom - 4.1f, c);
            Dummy(ctx, "Maket C1", new Vector3(-1.2f, 0f, 0f));
            Dummy(ctx, "Maket C2", new Vector3(-0.4f, 0f, 0f));

            Fragile(ctx, "Ahsap Raf", FragileFloor.Kind.Wood, centerX: 4.6f, topY: 4.0f, width: 2.0f);
            Dummy(ctx, "Maket Raf 1", new Vector3(4.2f, 4.0f, 0f));
            Dummy(ctx, "Maket Raf 2", new Vector3(5.0f, 4.0f, 0f));
            Vault(ctx, "Haraç Kasasi", new Vector3(4.6f, 0f, 0f), 180f);

            Barrel(ctx, "Varil B", new Vector3(7.6f, 0f, 0f));
            Dummy(ctx, "Sivil 1", new Vector3(8.6f, 0f, 0f), civilian: true);
            Box(ctx.room, "Celik Cikinti", new Vector3(10.2f, 1.8f, 0f), new Vector3(1.2f, 3.6f, 1.2f), ctx.mats.steel);
            Dummy(ctx, "Sivil 2", new Vector3(10.2f, 3.6f, 0f), civilian: true);

            MakePendulum(ctx, pivot: new Vector3(8.0f, 9.8f, 0f), length: 4.2f);

            var lm = Finish(ctx, 7, "Büyük Zincir", 3, true, 23f, 10.6f, 5f,
                hint: "Tek atış, beş adımlık bir zincirleme başlatabilir.",
                briefing: "Ana tersane bu. Çetenin muhafızları ve iki işçimiz içeride. Her şey tek bir zincirlemeye bağlı, Deniz.",
                blink: new[] { "Gulle Ipi", "Sarkac Ipi" });
            Solution(lm, 2,
                new[] { S("Gulle Ipi", 0.3f), S("Sarkac Ipi", 0f, Timing.PendulumBottomMovingLeft) },
                new[] { S("Varil B", 0.3f) }, LevelManager.State.Lost);
            Save(ctx, 7);
        }

        // =================================================================================================
        // Level 8 – Yakıt İskelesi: a fuel barrel lies on a ramp, held by a wooden chock (two shots). Released, it
        // rolls into three guards and goes off. Two more stand on a glass ledge. Shooting the barrel itself sets it
        // off next to the worker on the upper deck.
        // =================================================================================================

        public static void BuildLevel08()
        {
            var ctx = Begin(20f, 9f);

            Box(ctx.room, "Ust Iskele", new Vector3(-8.5f, 2.85f, 0f), new Vector3(3f, 0.3f, 2.4f), ctx.mats.steel);
            Box(ctx.room, "Ust Iskele Direk", new Vector3(-8.5f, 1.35f, 0.9f), new Vector3(0.3f, 2.7f, 0.3f), ctx.mats.steel);
            Vector2 a = new Vector2(-7.0f, 3.0f), b = new Vector2(-2.0f, 0f);
            Ramp(ctx, "Rampa", a, b, 2.4f);
            RollingBarrel(ctx, "Yakit Varili", a, b, 0.75f);
            Chock(ctx, "Ahsap Takoz", a, b, 0.75f);
            Dummy(ctx, "Sivil", new Vector3(-9.2f, 3.0f, 0f), civilian: true);

            Dummy(ctx, "Maket Iskele 1", new Vector3(1.0f, 0f, 0f));
            Dummy(ctx, "Maket Iskele 2", new Vector3(1.8f, 0f, 0f));
            Dummy(ctx, "Maket Iskele 3", new Vector3(2.6f, 0f, 0f));

            Fragile(ctx, "Cam Balkon", FragileFloor.Kind.Glass, centerX: 7.4f, topY: 4.0f, width: 2.4f);
            Dummy(ctx, "Maket Balkon 1", new Vector3(6.9f, 4.0f, 0f));
            Dummy(ctx, "Maket Balkon 2", new Vector3(7.9f, 4.0f, 0f));
            Vault(ctx, "Haraç Kasasi", new Vector3(7.4f, 0f, 0f), 180f); // the balcony guards land on it

            var lm = Finish(ctx, 8, "Yakıt İskelesi", 4, true, 21f, 8.8f, 3.8f,
                hint: "Takoz iki atışta kırılır. Varili vurursan işçimiz yanar.",
                briefing: "Kara Kanca'nın adamları yakıt iskelesine kaçtı. Rampadaki varili tutan tek şey ahşap bir takoz.",
                blink: new[] { "Ahsap Takoz" });
            Solution(lm, 3,
                new[] { S("Ahsap Takoz", 0.3f), S("Ahsap Takoz", 0.7f), S("Cam Balkon", 3.5f) },
                new[] { S("Yakit Varili", 0.3f) }, LevelManager.State.Lost);
            Save(ctx, 8);
        }

        // =================================================================================================
        // Level 9 – Dökümhane: an iron ball comes down in three stages. The chain drops it on the top ramp, where it
        // stops at a glass gate; the gate lets it on to the next ledge and a second gate; the last ramp sends it
        // into a fuel barrel beside four guards. The gates must be opened in order.
        // =================================================================================================

        public static void BuildLevel09()
        {
            var ctx = Begin(22f, 11f);

            // Stage 1: chain -> ramp A -> ledge A -> gate 1.
            Vector2 a1 = new Vector2(-10.4f, 8.0f), a2 = new Vector2(-7.0f, 6.2f), a3 = new Vector2(-4.5f, 6.1f);
            Ramp(ctx, "Rampa A", a1, a2, 2.4f);
            Ramp(ctx, "Raf A", a2, a3, 2.4f);
            Box(ctx.room, "Raf A Direk", new Vector3(-5.0f, 3.0f, 0.9f), new Vector3(0.3f, 6.0f, 0.3f), ctx.mats.steel);
            var ball = Ball(ctx, "Dokum Gullesi", OnRamp(a1, a2, 0.7f, 0.5f), 0.45f, 150f, ctx.mats.steel);
            HangOnChain("Gulle Zinciri", new Vector3(ball.transform.position.x, ctx.beamBottom, 0f), ctx.beamBottom - (ball.transform.position.y + 0.45f), ball, alignPayload: false);
            GlassGate(ctx, "Cam Kapak 1", new Vector2(a3.x + 0.06f, a3.y), 1.2f);

            // Stage 2: ramp B -> ledge B -> gate 2.
            Vector2 b1 = new Vector2(-4.4f, 6.1f), b2 = new Vector2(-1.4f, 4.0f), b3 = new Vector2(0.6f, 3.92f);
            Ramp(ctx, "Rampa B", b1, b2, 2.4f);
            Ramp(ctx, "Raf B", b2, b3, 2.4f);
            Box(ctx.room, "Raf B Direk", new Vector3(0.1f, 1.95f, 0.9f), new Vector3(0.3f, 3.9f, 0.3f), ctx.mats.steel);
            GlassGate(ctx, "Cam Kapak 2", new Vector2(b3.x + 0.06f, b3.y), 1.2f);

            // Stage 3: ramp C down to the floor, two guards, the fuel barrel, two guards on a shelf above it.
            Ramp(ctx, "Rampa C", new Vector2(0.7f, 3.92f), new Vector2(5.0f, 0f), 2.4f);
            // The ball meets the barrel at full speed at the foot of the ramp; its blast reaches all four guards.
            Barrel(ctx, "Dokum Varili", new Vector3(6.0f, 0f, 0f));
            // The blast throws this crate into the cash chest beside it.
            MakeCrate(ctx, "Sandik", new Vector3(6.85f, 0f, 0f), new Vector3(0.6f, 0.6f, 0.6f), 50f, useModel: false, kinematic: false);
            Vault(ctx, "Haraç Kasasi", new Vector3(8.0f, 0f, 0f), 180f);
            Dummy(ctx, "Maket Zemin 1", new Vector3(9.3f, 0f, 0f));
            Dummy(ctx, "Maket Zemin 2", new Vector3(10.1f, 0f, 0f));
            Fragile(ctx, "Ahsap Raf", FragileFloor.Kind.Wood, centerX: 8.4f, topY: 2.6f, width: 2.6f);
            Dummy(ctx, "Maket Raf 1", new Vector3(7.5f, 2.6f, 0f));
            Dummy(ctx, "Maket Raf 2", new Vector3(9.3f, 2.6f, 0f));

            Dummy(ctx, "Sivil", new Vector3(-8.8f, 0f, 0f), civilian: true);

            var lm = Finish(ctx, 9, "Dökümhane", 4, true, 23f, 10.6f, 5f,
                hint: "Gülle her kapakta durur. Kapakları doğru sırayla aç.",
                briefing: "Çete eski dökümhaneye çekildi. Dev gülle üç aşamada iner; her kapak için bir mermin olsun.",
                blink: new[] { "Gulle Zinciri", "Cam Kapak 1", "Cam Kapak 2" });
            Solution(lm, 3,
                new[] { S("Gulle Zinciri", 0.3f), S("Cam Kapak 1", 3.0f), S("Cam Kapak 2", 3.5f) },
                new[] { S("Gulle Zinciri", 0.3f), S("Cam Kapak 2", 3.0f), S("Maket Zemin 1", 0.5f), S("Maket Zemin 2", 0.5f) },
                LevelManager.State.Lost);
            Save(ctx, 9);
        }

        // =================================================================================================
        // Level 10 – Kara Kanca: the finale. Left, a fuel barrel held by a chock (two shots) rolls into the guards
        // on the quay. Right, an iron ball on a chain rolls down onto the gang leader's deck. A second barrel stands
        // beside a worker: leave it alone.
        // =================================================================================================

        public static void BuildLevel10()
        {
            var ctx = Begin(22f, 11f);

            // Left: deck with a worker, ramp, barrel and chock; guards on the quay.
            Box(ctx.room, "Sol Iskele", new Vector3(-9.8f, 2.85f, 0f), new Vector3(2.8f, 0.3f, 2.4f), ctx.mats.steel);
            Box(ctx.room, "Sol Iskele Direk", new Vector3(-9.8f, 1.35f, 0.9f), new Vector3(0.3f, 2.7f, 0.3f), ctx.mats.steel);
            Vector2 a = new Vector2(-8.4f, 3.0f), b = new Vector2(-3.4f, 0f);
            Ramp(ctx, "Sol Rampa", a, b, 2.4f);
            RollingBarrel(ctx, "Yakit Varili", a, b, 0.75f);
            Chock(ctx, "Ahsap Takoz", a, b, 0.75f);
            Dummy(ctx, "Sivil 1", new Vector3(-10.3f, 3.0f, 0f), civilian: true);
            Vault(ctx, "Haraç Kasasi", new Vector3(-2.2f, 0f, 0f), 180f); // the barrel rolls into it and goes off
            Dummy(ctx, "Maket Rihtim 1", new Vector3(-1.0f, 0f, 0f));
            Dummy(ctx, "Maket Rihtim 2", new Vector3(-0.2f, 0f, 0f));

            // Right: the leader's deck and the ball ramp above it (the ramp rises to the right).
            Box(ctx.room, "Reis Iskelesi", new Vector3(3.45f, 2.85f, 0f), new Vector3(3.9f, 0.3f, 2.4f), ctx.mats.steel);
            Box(ctx.room, "Reis Iskelesi Direk", new Vector3(2.0f, 1.35f, 0.9f), new Vector3(0.3f, 2.7f, 0.3f), ctx.mats.steel);
            Vector2 r1 = new Vector2(5.4f, 3.0f), r2 = new Vector2(10.4f, 7.0f);
            Ramp(ctx, "Sag Rampa", r1, r2, 2.4f);
            var ball = Ball(ctx, "Celik Gulle", OnRamp(r1, r2, (r2 - r1).magnitude - 0.6f, 0.5f), 0.45f, 150f, ctx.mats.steel);
            HangOnChain("Gulle Zinciri", new Vector3(ball.transform.position.x, ctx.beamBottom, 0f), ctx.beamBottom - (ball.transform.position.y + 0.45f), ball, alignPayload: false);
            Dummy(ctx, "Kara Kanca", new Vector3(4.4f, 3.0f, 0f));
            Dummy(ctx, "Maket Reis Korumasi", new Vector3(3.5f, 3.0f, 0f));

            Barrel(ctx, "Varil B", new Vector3(7.4f, 0f, 0f));
            Dummy(ctx, "Sivil 2", new Vector3(8.8f, 0f, 0f), civilian: true);

            var lm = Finish(ctx, 10, "Kara Kanca", 4, true, 23f, 10.6f, 5f,
                hint: "Takoz iki atış ister. İşçilerin yanındaki varillere dokunma.",
                briefing: "Kara Kanca iskelede, gemisine binmek üzere. Son muhafızlar, bir yakıt varili ve bir gülle… Tersaneyi geri al, Deniz.",
                blink: new[] { "Ahsap Takoz", "Gulle Zinciri" });
            Solution(lm, 3,
                new[] { S("Ahsap Takoz", 0.3f), S("Ahsap Takoz", 0.7f), S("Gulle Zinciri", 3.0f) },
                new[] { S("Varil B", 0.3f) }, LevelManager.State.Lost);
            Save(ctx, 10);
        }

        // =================================================================================================
        // Intro – "Nasıl Oynanır?": one stand per game piece along a long hall; the camera visits each in turn and
        // the piece is shot for real so the player sees what it does.
        // =================================================================================================

        public static void BuildIntro()
        {
            const int count = 14;
            const float spacing = 11f; // explosions (5 m) never reach the next stand
            var ctx = Begin(count * spacing + 10f, 7f);
            float X(int i) => -(count - 1) * spacing / 2f + i * spacing;
            var cards = new List<IntroShowcase.Card>();
            var spinners = new List<Transform>();
            Color red = new Color(0.95f, 0.3f, 0.2f), blue = new Color(0.3f, 0.6f, 1f), gold = new Color(1f, 0.72f, 0.18f),
                  glass = new Color(0.6f, 0.9f, 1f), wood = new Color(0.8f, 0.55f, 0.3f), steel = new Color(0.75f, 0.78f, 0.82f);

            Transform Focus(int i, float y)
            {
                var t = new GameObject("Odak " + (i + 1)).transform;
                t.position = new Vector3(X(i), y, 0f);
                var lamp = new GameObject("Stant Isigi " + (i + 1)).AddComponent<Light>();
                lamp.type = LightType.Point;
                lamp.range = 9f;
                lamp.intensity = 1.6f;
                lamp.color = new Color(1f, 0.93f, 0.82f);
                lamp.transform.position = new Vector3(X(i), 4.8f, -2.5f);
                return t;
            }
            IntroShowcase.Card Card(int i, string title, string body, string onShot, Color accent, float focusY, float distance, params (GameObject, float)[] shots)
            {
                var c = new IntroShowcase.Card { title = title, body = body, onShot = onShot, accent = accent, focus = Focus(i, focusY), distance = distance, height = focusY + 0.9f,
                    shots = shots.Select(x => new IntroShowcase.Shot { target = x.Item1, delay = x.Item2 }).ToArray() };
                cards.Add(c);
                return c;
            }
            GameObject Chain(string name, float x, float bottomY, GameObject payload) =>
                HangOnChain(name, new Vector3(x, ctx.beamBottom, 0f), ctx.beamBottom - bottomY, payload);

            // 1 – guard
            int n = 0; float x0 = X(n);
            var guard = Dummy(ctx, "Tanitim Muhafiz", new Vector3(x0, 0f, 0f));
            Card(n, "Kara Kanca Muhafızı",
                "Çetenin silahlı adamları. Bölümü geçmek için hepsini etkisiz hale getirmelisin.",
                "Hiçbir şey olmaz: zırhları mermiyi durdurur. Onları ancak düşen, ezen ya da patlayan bir şey yok eder.",
                red, 1.2f, 5.5f, (guard, 1.4f));

            // 2 – worker
            n = 1; x0 = X(n);
            Dummy(ctx, "Tanitim Isci", new Vector3(x0, 0f, 0f), civilian: true);
            Card(n, "Tersane İşçisi",
                "Turuncu yelekli işçiler bizim insanlarımız. Bir işçiye zarar gelirse bölüm biter.",
                "Asla vurma. Patlamaların ve düşen yüklerin menzilinden de uzak tut.",
                blue, 1.2f, 5.5f);

            // 3 – chain and hanging load
            n = 2; x0 = X(n);
            Dummy(ctx, "Tanitim Muhafiz 2", new Vector3(x0, 0f, 0f));
            var crate = MakeCrate(ctx, "Tanitim Sandik", Vector3.zero, new Vector3(0.8f, 0.75f, 0.8f), 150f, useModel: true);
            Chain("Tanitim Zincir", x0, 3.2f, crate);
            var chain = GameObject.Find("Tanitim Zincir");
            Card(n, "Zincir ve Asılı Yük",
                "Tavana asılı zincirler sandık, örs ya da varil taşır. Bulmacaların çoğu bir zincirle başlar.",
                "Zincir kopar, yük düşer ve altındaki muhafızı ezer.",
                steel, 2.6f, 7.5f, (chain, 1.8f));

            // 4 – explosive barrel
            n = 3; x0 = X(n);
            var barrel = Barrel(ctx, "Tanitim Varil", new Vector3(x0 - 0.8f, 0f, 0f));
            Dummy(ctx, "Tanitim Muhafiz 3", new Vector3(x0 + 0.6f, 0f, 0f));
            Dummy(ctx, "Tanitim Muhafiz 4", new Vector3(x0 + 1.5f, 0f, 0f));
            Card(n, "Patlayıcı Varil",
                "Kırmızı variller yakıt dolu. Patlaması 5 metre içindeki her şeyi etkiler.",
                "Patlar: menzildeki muhafızlar (ve işçiler!) yok olur, camlar kırılır, zincirler kopar, öteki variller de patlar.",
                red, 1.2f, 6.5f, (barrel, 2.0f));

            // 5 – hanging barrel
            n = 4; x0 = X(n);
            var hb = Barrel(ctx, "Tanitim Asili Varil", Vector3.zero, hanging: true);
            Chain("Tanitim Varil Zinciri", x0, 3.4f, hb);
            var hbChain = GameObject.Find("Tanitim Varil Zinciri");
            Dummy(ctx, "Tanitim Muhafiz 5", new Vector3(x0 + 1.2f, 0f, 0f));
            Card(n, "Asılı Varil",
                "Zincire asılı yakıt varili. Nereye düşeceği, ne yapacağını belirler.",
                "Zincir kopar; varil yere ya da bir muhafıza çarptığı anda patlar.",
                red, 2.6f, 7.5f, (hbChain, 1.8f));

            // 6 – glass floor
            n = 5; x0 = X(n);
            var glassFloor = Fragile(ctx, "Tanitim Cam", FragileFloor.Kind.Glass, centerX: x0, topY: 2.6f, width: 2.2f);
            Dummy(ctx, "Tanitim Muhafiz 6", new Vector3(x0, 2.6f, 0f));
            Card(n, "Cam Zemin",
                "İnce cam platformlar ve raflar. Üstünde duran muhafızlar güvende sanır kendini.",
                "Tek atışta kırılır; üstündeki düşer. Yüksekten düşen muhafız yok olur.",
                glass, 2.2f, 7f, (glassFloor, 1.8f));

            // 7 – wooden floor
            n = 6; x0 = X(n);
            var woodFloor = Fragile(ctx, "Tanitim Ahsap", FragileFloor.Kind.Wood, centerX: x0, topY: 2.6f, width: 2.2f);
            Dummy(ctx, "Tanitim Muhafiz 7", new Vector3(x0, 2.6f, 0f));
            Card(n, "Ahşap Zemin",
                "Ahşap platformlar camdan dayanıklıdır.",
                "İki atışta kırılır: ilk atış yalnızca çatlatır, ikincisi düşürür.",
                wood, 2.2f, 7f, (woodFloor, 1.8f), (woodFloor, 3.0f));

            // 8 – rolling barrel and chock
            n = 7; x0 = X(n);
            Vector2 ra = new Vector2(x0 - 4.0f, 2.4f), rb = new Vector2(x0, 0f);
            Ramp(ctx, "Tanitim Rampa", ra, rb, 2.4f);
            Box(ctx.room, "Tanitim Rampa Kaide", new Vector3(x0 - 4.6f, 1.12f, 0f), new Vector3(1.2f, 2.24f, 2.4f), ctx.mats.steel);
            RollingBarrel(ctx, "Tanitim Yatik Varil", ra, rb, 0.6f);
            var chock = Chock(ctx, "Tanitim Takoz", ra, rb, 0.6f);
            Dummy(ctx, "Tanitim Muhafiz 8", new Vector3(x0 + 1.6f, 0f, 0f));
            Card(n, "Yatık Varil ve Takoz",
                "Rampada yan yatmış bir yakıt varilini ahşap bir takoz tutuyor.",
                "Takoz iki atışta kırılır; varil yuvarlanır ve çarptığı yerde patlar. Varili vurursan olduğu yerde patlar.",
                wood, 1.4f, 8f, (chock, 1.8f), (chock, 2.7f));

            // 9 – iron ball and glass gate
            n = 8; x0 = X(n);
            Vector2 ga = new Vector2(x0 - 4.2f, 3.4f), gb = new Vector2(x0 + 0.8f, 0f);
            Ramp(ctx, "Tanitim Gulle Rampasi", ga, gb, 2.4f);
            Box(ctx.room, "Tanitim Gulle Kaide", new Vector3(x0 - 4.8f, 1.62f, 0f), new Vector3(1.2f, 3.24f, 2.4f), ctx.mats.steel);
            var ball = Ball(ctx, "Tanitim Gulle", OnRamp(ga, gb, 0.7f, 0.5f), 0.45f, 150f, ctx.mats.steel);
            HangOnChain("Tanitim Gulle Zinciri", new Vector3(ball.transform.position.x, ctx.beamBottom, 0f), ctx.beamBottom - (ball.transform.position.y + 0.45f), ball, alignPayload: false);
            var ballChain = GameObject.Find("Tanitim Gulle Zinciri");
            Vector3 gp = OnRamp(ga, gb, 2.9f, 0f);
            var gate = GlassGate(ctx, "Tanitim Cam Kapak", new Vector2(gp.x, gp.y - 0.05f), 1.2f);
            Dummy(ctx, "Tanitim Muhafiz 9", new Vector3(x0 + 2.2f, 0f, 0f));
            Box(ctx.room, "Tanitim Gulle Durdurucu", new Vector3(x0 + 4.2f, 0.5f, 0f), new Vector3(0.5f, 1.0f, 2.4f), ctx.mats.steel); // keeps the ball off the next stand
            Card(n, "Çelik Gülle ve Cam Kapak",
                "Ağır demir gülle yuvarlanır, ezer ve çarptığı varili patlatır. Cam kapaklar onu yolda durdurur.",
                "Zinciri kesersen gülle yuvarlanır ve kapakta durur. Kapağı vurunca yoluna devam eder.",
                steel, 1.8f, 8.5f, (ballChain, 1.4f), (gate, 4.2f));

            // 10 – sea mine
            n = 9; x0 = X(n);
            var mine = Ball(ctx, "Tanitim Mayin", Vector3.zero, 0.45f, 100f, ctx.mats.explosive);
            var mineBarrel = mine.AddComponent<ExplosiveBarrel>();
            mineBarrel.explodeOnImpact = true;
            mineBarrel.radius = 3f;
            Chain("Tanitim Mayin Zinciri", x0, 3.2f, mine);
            var mineChain = GameObject.Find("Tanitim Mayin Zinciri");
            Dummy(ctx, "Tanitim Muhafiz 10", new Vector3(x0 + 1.1f, 0f, 0f));
            Card(n, "Deniz Mayını",
                "Zincirli deniz mayını. Varilden küçük ama çok hassas.",
                "Zincir kopunca düşer; neye çarparsa çarpsın patlar. Etki alanı 3 metre.",
                red, 2.4f, 7f, (mineChain, 1.8f));

            // 11 – pendulum
            n = 10; x0 = X(n);
            MakePendulum(ctx, pivot: new Vector3(x0, 5.6f, 0f), length: 3.4f, period: 3f);
            var rope = GameObject.Find("Sarkac Ipi");
            Card(n, "Sarkaç",
                "Durmadan sallanan ağır bir gülle.",
                "İpini kestiğin an hangi yöne gidiyorsa oraya uçar. Doğru anı bekle.",
                steel, 3.0f, 8f, (rope, 3.2f));

            // 12 – moving platform
            n = 11; x0 = X(n);
            var platform = Box(ctx.room, "Tanitim Platform", new Vector3(x0, 1.6f, 0f), new Vector3(2.6f, 0.3f, 2.0f), ctx.mats.wood);
            platform.isStatic = false;
            platform.AddComponent<Rigidbody>().isKinematic = true;
            var mp = platform.AddComponent<MovingPlatform>();
            mp.pointA = new Vector3(x0 - 1.8f, 1.6f, 0f);
            mp.pointB = new Vector3(x0 + 1.8f, 1.6f, 0f);
            mp.speed = 1.5f;
            mp.waitAtEnds = 0.6f;
            Card(n, "Hareketli Platform",
                "Raylar üzerinde gidip gelen bir yük platformu.",
                "Mermi işlemez. Boşluğu kapattığı anı kolla ve bir şeyi üstünden geçir.",
                wood, 1.6f, 6.5f);

            // 13 – cash chest
            n = 12; x0 = X(n);
            Vault(ctx, "Tanitim Kasa", new Vector3(x0, 0f, 0f), 180f);
            var drop = MakeCrate(ctx, "Tanitim Kasa Sandigi", Vector3.zero, new Vector3(0.7f, 0.7f, 0.7f), 80f, useModel: true);
            Chain("Tanitim Kasa Zinciri", x0, 3.6f, drop);
            var vaultChain = GameObject.Find("Tanitim Kasa Zinciri");
            Card(n, "Haraç Kasası",
                "Çetenin para kasası. Mermi işlemez.",
                "Açmak için zincirleme sırasında üstüne bir şey düşmeli ya da çarpmalı. Açarsan üçüncü yıldız senin.",
                gold, 2.2f, 7.5f, (vaultChain, 1.8f));

            // 14 – the pistol
            n = 13; x0 = X(n);
            var pedestal = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pedestal.name = "Tanitim Kaide";
            pedestal.transform.position = new Vector3(x0, 0.5f, 0f);
            pedestal.transform.localScale = new Vector3(1.0f, 0.5f, 1.0f);
            pedestal.GetComponent<Renderer>().sharedMaterial = ctx.mats.steel;
            var stand = new GameObject("Tanitim Silah Standi").transform;
            stand.position = new Vector3(x0, 1.6f, 0f);
            var catalog = AssetDatabase.LoadAssetAtPath<WeaponCatalog>(AssetSetup.CatalogPath);
            if (catalog != null)
            {
                var gun = WeaponAssembler.Build(catalog, new WeaponLoadout { pistol = 2, optic = 0, muzzle = 0, accessory = -1, color = 0 }.Clamped(catalog), stand);
                if (gun.laser != null) gun.laser.enabled = false;
                var gb2 = MeshBounds(gun.root);
                gun.root.transform.localScale *= 1.1f / Mathf.Max(gb2.size.x, gb2.size.z, 0.01f);
                gb2 = MeshBounds(gun.root);
                gun.root.transform.position += stand.position - gb2.center;
            }
            spinners.Add(stand);
            Card(n, "Tabancan",
                "Sağ tık: nişan al. Mermin sınırlı, her atışı düşün. Az mermiyle bitirirsen daha çok yıldız alırsın.",
                "Silah odasında tabanca, dürbün, susturucu ve renk seçebilirsin. Görünüm değişir, bulmacalar aynı kalır.",
                gold, 1.6f, 4.5f);

            // Camera and the showcase driver.
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 50f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.12f, 0.13f, 0.16f);
            camGo.AddComponent<AudioListener>();
            camGo.transform.position = new Vector3(X(0) - 6f, 3f, -8f);
            camGo.transform.LookAt(new Vector3(X(0), 1.2f, 0f));

            var show = new GameObject("Tanitim").AddComponent<IntroShowcase>();
            show.cam = cam;
            show.bulletMaterial = ctx.mats.bullet;
            show.cards = cards.ToArray();
            show.spinners = spinners.ToArray();
            EditorSceneManager.SaveScene(ctx.scene, IntroPath);
        }

        // ---- rolling pieces ----------------------------------------------------------------------------

        /// <summary>A point <paramref name="along"/> metres down a ramp's surface from <paramref name="a"/> (towards <paramref name="b"/>), raised <paramref name="up"/> along its normal.</summary>
        static Vector3 OnRamp(Vector2 a, Vector2 b, float along, float up)
        {
            Vector2 dir = (b - a).normalized;
            Vector2 normal = new Vector2(-dir.y, dir.x);
            if (normal.y < 0f) normal = -normal;
            Vector2 p = a + dir * along + normal * up;
            return new Vector3(p.x, p.y, 0f);
        }

        /// <summary>A fuel barrel lying on its side on a ramp (axis along Z, so it rolls down the slope), loose and set off by impacts.</summary>
        static GameObject RollingBarrel(Ctx ctx, string name, Vector2 a, Vector2 b, float along)
        {
            var go = Barrel(ctx, name, Vector3.zero);
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            go.transform.position = OnRamp(a, b, along, 0.36f);
            var rb = go.GetComponent<Rigidbody>();
            rb.isKinematic = false;
            rb.angularDamping = 0.05f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            // Rolls straight down the slope: no drifting sideways, turning only about its own axis.
            rb.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ; // rotation axes are local: local Y is the roll axis
            go.GetComponent<ExplosiveBarrel>().explodeOnImpact = true;
            return go;
        }

        /// <summary>A wooden chock on a ramp just downhill of a rolling barrel at <paramref name="barrelAlong"/>; two shots break it.</summary>
        static GameObject Chock(Ctx ctx, string name, Vector2 a, Vector2 b, float barrelAlong)
        {
            Vector2 d = b - a;
            float angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            var go = Box(ctx.props, name, OnRamp(a, b, barrelAlong + 0.36f + 0.16f, 0.22f), new Vector3(0.3f, 0.44f, 1.4f), ctx.mats.wood);
            go.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            go.isStatic = false;
            var f = go.AddComponent<FragileFloor>();
            f.kind = FragileFloor.Kind.Wood;
            f.impactBreakSpeed = 99f; // only bullets break it
            return go;
        }

        /// <summary>An upright glass gate whose bottom centre is at <paramref name="bottom"/>: a ball rolling into it stops; one shot breaks it.</summary>
        static GameObject GlassGate(Ctx ctx, string name, Vector2 bottom, float height)
        {
            var go = Box(ctx.props, name, new Vector3(bottom.x, bottom.y + height / 2f, 0f), new Vector3(0.12f, height, 2.4f), ctx.mats.glass);
            go.isStatic = false;
            var f = go.AddComponent<FragileFloor>();
            f.kind = FragileFloor.Kind.Glass;
            f.impactBreakSpeed = 99f; // the ball stops against it; only a bullet breaks it
            return go;
        }

        // =================================================================================================
        // Shared pieces
        // =================================================================================================

        class Ctx
        {
            public UnityEngine.SceneManagement.Scene scene;
            public Materials mats;
            public GameObject room, props;
            public Camera cam;
            public float width, height, beamBottom;
        }

        static Ctx Begin(float width, float height)
        {
            var ctx = new Ctx
            {
                scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single),
                mats = new Materials(),
                width = width,
                height = height,
                beamBottom = height - 1f,
            };
            ctx.room = BuildRoom(ctx);
            ctx.props = new GameObject("Bulmaca");
            return ctx;
        }

        static LevelManager Finish(Ctx ctx, int number, string name, int ammo, bool vault,
                                   float frameWidth, float frameHeight, float centerY, string hint, string briefing, string[] blink)
        {
            // Fixed camera framing the given area of the Z = 0 plane (16:9, vertical FOV 50°).
            const float vfov = 50f;
            float tanV = Mathf.Tan(vfov * 0.5f * Mathf.Deg2Rad);
            float tanH = tanV * 16f / 9f;
            float distance = Mathf.Max(frameHeight / 2f / tanV, frameWidth / 2f / tanH) + 0.3f;

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = vfov;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.12f, 0.13f, 0.16f);
            camGo.AddComponent<AudioListener>();
            camGo.transform.position = new Vector3(0f, centerY + 0.4f, -distance);
            camGo.transform.LookAt(new Vector3(0f, centerY, 0f));
            ctx.cam = cam;

            var managerGo = new GameObject("Level Manager");
            var lm = managerGo.AddComponent<LevelManager>();
            lm.levelNumber = number;
            lm.levelName = name;
            lm.hint = hint;
            lm.briefing = briefing;
            lm.ammo = ammo;
            lm.hasBonusVault = vault;
            lm.hintTargets = blink.Select(n => GameObject.Find(n)).Where(g => g != null)
                .Select(g => g.GetComponent<HintBlink>() ?? g.AddComponent<HintBlink>()).ToArray();

            var shooter = managerGo.AddComponent<ShotController>();
            shooter.cam = cam;
            shooter.bulletMaterial = ctx.mats.bullet;

            var fpw = managerGo.AddComponent<FirstPersonWeapon>();
            fpw.catalog = AssetDatabase.LoadAssetAtPath<WeaponCatalog>(AssetSetup.CatalogPath);
            fpw.cam = cam;
            return lm;
        }

        static void Save(Ctx ctx, int number)
        {
            EditorSceneManager.SaveScene(ctx.scene, LevelPaths[number - 1]);
        }

        static Step S(string target, float seconds, Timing timing = Timing.Delay) =>
            new Step { target = target, seconds = seconds, timing = timing };

        static void Solution(LevelManager lm, int stars, Step[] solution, Step[] wrong, LevelManager.State wrongResult, int wrongMaxStars = 1)
        {
            var s = lm.gameObject.AddComponent<LevelSolution>();
            s.solution = solution;
            s.expectedStars = stars;
            s.wrongPath = wrong;
            s.wrongPathResult = wrongResult;
            s.wrongPathMaxStars = wrongMaxStars;
        }

        // ---- room ----------------------------------------------------------------------------------------

        static GameObject BuildRoom(Ctx ctx)
        {
            var m = ctx.mats;
            float w = ctx.width, h = ctx.height;
            var room = new GameObject("Depo");
            Box(room, "Zemin", new Vector3(0f, -0.1f, 1f), new Vector3(w, 0.2f, 12f), m.floor);
            Box(room, "Arka Duvar", new Vector3(0f, h / 2f, 5.2f), new Vector3(w, h + 0.2f, 0.2f), m.wall);
            Box(room, "Sol Duvar", new Vector3(-w / 2f, h / 2f, 1f), new Vector3(0.2f, h + 0.2f, 12f), m.wall);
            Box(room, "Sag Duvar", new Vector3(w / 2f, h / 2f, 1f), new Vector3(0.2f, h + 0.2f, 12f), m.wall);
            Box(room, "Tavan Kirisi", new Vector3(0f, h - 0.8f, 0f), new Vector3(w, 0.4f, 0.4f), m.beam);
            Box(room, "Arka Kiris", new Vector3(0f, h - 0.8f, 4.8f), new Vector3(w, 0.4f, 0.4f), m.beam);

            var sun = new GameObject("Directional Light").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 0.9f;
            sun.shadows = LightShadows.Soft;
            // Small biases keep shadows attached to feet and barrel bases (no gap under small objects).
            sun.shadowBias = 0.02f;
            sun.shadowNormalBias = 0.15f;
            sun.shadowStrength = 0.85f;
            sun.shadowResolution = UnityEngine.Rendering.LightShadowResolution.VeryHigh;
            sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            sun.transform.SetParent(room.transform);

            for (int i = -1; i <= 1; i++)
            {
                var lamp = new GameObject("Lamba").AddComponent<Light>();
                lamp.type = LightType.Point;
                lamp.range = h + 4f;
                lamp.intensity = 1.2f;
                lamp.color = new Color(1f, 0.9f, 0.75f);
                lamp.transform.position = new Vector3(i * w / 3f, h - 1.5f, -2f);
                lamp.transform.SetParent(room.transform);
            }

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.35f, 0.37f, 0.42f);
            AddDecor(ctx, room);
            return room;
        }

        // ---- materials -----------------------------------------------------------------------------------

        class Materials
        {
            public readonly Material floor, wall, beam, steel, wood, glass, target, civilian, bullet, explosive, crate, rope;
            public readonly Material skin, hair, jeans, shirt, vest, helmet, shoe, armor, armorDark, visor, grid, barrel;

            public Materials()
            {
                floor = Make("M_Floor", new Color(0.42f, 0.43f, 0.45f));
                wall = Make("M_Wall", new Color(0.30f, 0.33f, 0.37f));
                beam = Make("M_Beam", new Color(0.16f, 0.15f, 0.14f), 0.6f);
                steel = Make("M_Steel", new Color(0.33f, 0.35f, 0.38f), 0.8f, 0.5f);
                wood = Make("M_Wood", new Color(0.55f, 0.36f, 0.2f));
                glass = Make("M_Glass", new Color(0.6f, 0.85f, 1f, 0.45f), 0f, 0.9f, transparent: true);
                target = Make("M_Target", new Color(0.85f, 0.15f, 0.12f));
                civilian = Make("M_Civilian", new Color(0.15f, 0.45f, 0.9f));
                explosive = Make("M_Explosive", new Color(0.9f, 0.3f, 0.08f), 0.2f, 0.4f);
                crate = Make("M_Crate", new Color(0.45f, 0.32f, 0.2f));
                rope = Make("M_Rope", new Color(0.35f, 0.27f, 0.18f));
                skin = Make("M_Skin", new Color(0.88f, 0.68f, 0.52f));
                hair = Make("M_Hair", new Color(0.22f, 0.15f, 0.1f));
                jeans = Make("M_Jeans", new Color(0.18f, 0.24f, 0.38f));
                shirt = Make("M_WorkerShirt", new Color(0.2f, 0.45f, 0.85f));
                vest = Make("M_HiVis", new Color(1f, 0.78f, 0.1f));
                helmet = Make("M_HardHat", new Color(1f, 0.85f, 0.15f), 0f, 0.6f);
                shoe = Make("M_Shoe", new Color(0.12f, 0.1f, 0.09f));
                armor = Make("M_GuardArmor", new Color(0.75f, 0.12f, 0.1f), 0.5f, 0.55f);
                armorDark = Make("M_GuardMetal", new Color(0.18f, 0.18f, 0.2f), 0.8f, 0.5f);
                visor = Make("M_GuardVisor", new Color(1f, 0.8f, 0.2f), 0f, 0.9f);
                visor.EnableKeyword("_EMISSION");
                visor.SetColor("_EmissionColor", new Color(1f, 0.6f, 0.1f) * 2f);
                grid = Make("M_Grid", Color.white, 0.2f, 0.3f);
                // Explosive barrels: the package's barrel model and texture, tinted red so they read as dangerous.
                barrel = Make("M_BarrelRed", new Color(1f, 0.22f, 0.16f), 0.1f, 0.35f);
                barrel.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(DeepSeaTexture);
                EditorUtility.SetDirty(barrel);
                grid.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Decimate/Grid Master/Textures/GM-Grid-01.png");
                grid.mainTextureScale = new Vector2(3f, 1f);
                bullet = Make("M_Bullet", new Color(1f, 0.85f, 0.3f));
                bullet.EnableKeyword("_EMISSION");
                bullet.SetColor("_EmissionColor", new Color(1f, 0.7f, 0.2f) * 2f);
            }

            static Material Make(string name, Color color, float metallic = 0f, float smooth = 0.25f, bool transparent = false)
            {
                string path = Root + "Materials/" + name + ".mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null)
                {
                    m = new Material(Shader.Find("Standard"));
                    AssetDatabase.CreateAsset(m, path);
                }
                m.color = color;
                m.SetFloat("_Metallic", metallic);
                m.SetFloat("_Glossiness", smooth);
                if (transparent)
                {
                    m.SetFloat("_Mode", 3f);
                    m.SetInt("_SrcBlend", (int)BlendMode.One);
                    m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                    m.SetInt("_ZWrite", 0);
                    m.DisableKeyword("_ALPHATEST_ON");
                    m.DisableKeyword("_ALPHABLEND_ON");
                    m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
                    m.renderQueue = 3000;
                }
                EditorUtility.SetDirty(m);
                return m;
            }
        }

        // ---- gameplay pieces ------------------------------------------------------------------------------

        static GameObject Box(GameObject parent, string name, Vector3 pos, Vector3 size, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            if (parent != null) go.transform.SetParent(parent.transform);
            go.transform.position = pos;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            go.isStatic = true;
            return go;
        }

        static GameObject Dummy(Ctx ctx, string name, Vector3 feet, bool civilian = false)
        {
            var mat = civilian ? ctx.mats.civilian : ctx.mats.target;
            var root = new GameObject(name);
            root.transform.SetParent(ctx.props.transform);
            root.transform.position = feet + Vector3.up * 0.01f;

            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Govde";
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.75f, 0f);
            body.transform.localScale = new Vector3(0.6f, 0.75f, 0.6f);
            body.GetComponent<Renderer>().sharedMaterial = mat;

            var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.name = "Kafa";
            head.transform.SetParent(root.transform, false);
            head.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            head.transform.localScale = Vector3.one * 0.4f;
            head.GetComponent<Renderer>().sharedMaterial = mat;

            var rb = root.AddComponent<Rigidbody>();
            rb.mass = 80f;
            rb.constraints = RigidbodyConstraints.FreezeRotation; // stands upright, falls straight down
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            root.AddComponent<TargetDummy>().isCivilian = civilian;

            // The capsule and sphere stay as the (tested) colliders; a person or a guard robot is drawn instead.
            body.GetComponent<Renderer>().enabled = false;
            head.GetComponent<Renderer>().enabled = false;
            if (civilian) BuildWorker(ctx, root.transform);
            else BuildGuard(ctx, root.transform);
            return root;
        }

        /// <summary>A glass or wooden floor slab whose top surface is at <paramref name="topY"/>.</summary>
        static GameObject Fragile(Ctx ctx, string name, FragileFloor.Kind kind, float centerX, float topY, float width,
                                  float depth = 1.6f, float z = 0f, bool posts = true)
        {
            float thickness = kind == FragileFloor.Kind.Glass ? 0.12f : 0.25f;
            var slab = Box(ctx.props, name, new Vector3(centerX, topY - thickness / 2f, z), new Vector3(width, thickness, depth),
                kind == FragileFloor.Kind.Glass ? ctx.mats.glass : ctx.mats.wood);
            slab.isStatic = false;
            slab.AddComponent<FragileFloor>().kind = kind;

            if (posts) // thin steel posts at the back corners, out of the way of falling dummies
            {
                float h = topY - thickness;
                foreach (float dx in new[] { -width / 2f + 0.1f, width / 2f - 0.1f })
                    Box(ctx.room, name + " Direk", new Vector3(centerX + dx, h / 2f, z + depth / 2f - 0.1f), new Vector3(0.12f, h, 0.12f), ctx.mats.steel);
            }
            return slab;
        }

        /// <summary>An explosive barrel standing on the floor at <paramref name="floorPos"/> (or hanging, positioned later).</summary>
        static GameObject Barrel(Ctx ctx, string name, Vector3 floorPos, bool hanging = false)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(ctx.props.transform);
            go.transform.localScale = new Vector3(0.7f, 0.5f, 0.7f); // 1 m tall, 0.35 m radius
            go.transform.position = floorPos + Vector3.up * 0.5f;
            go.GetComponent<Renderer>().sharedMaterial = ctx.mats.explosive;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.AddComponent<CapsuleCollider>().height = 2f; // in local units (cylinder mesh is 2 tall)
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 40f;
            rb.isKinematic = true; // ground barrels stay put; hanging ones are released by their chain
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            var barrel = go.AddComponent<ExplosiveBarrel>();
            barrel.explodeOnImpact = hanging;
            var visual = AttachVisual(go, DeepSea + "Barrel_001.fbx", 1.0f, fitHeight: true);
            if (visual != null)
            {
                foreach (var r in visual.GetComponentsInChildren<Renderer>())
                    r.sharedMaterials = Enumerable.Repeat(ctx.mats.barrel, r.sharedMaterials.Length).ToArray();
                // Same width as the physics body, so the drawn barrel never pokes into what it touches.
                var vb = MeshBounds(visual);
                float ratio = 0.7f / Mathf.Max(vb.size.x, vb.size.z, 0.01f);
                visual.transform.localScale = Vector3.Scale(visual.transform.localScale, new Vector3(ratio, 1f, ratio));
                var vb2 = MeshBounds(visual);
                visual.transform.position += new Vector3(go.transform.position.x - vb2.center.x, 0f, go.transform.position.z - vb2.center.z);
            }
            return go;
        }

        static GameObject MakeCrate(Ctx ctx, string name, Vector3 floorPos, Vector3 size, float mass, bool useModel, bool kinematic = true)
        {
            GameObject go;
            if (useModel && (go = PlacePrefab(DeepSea + "Box_001.fbx", name)) != null)
            {
                Unpack(go);
                foreach (var c in go.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
                var b = MeshBounds(go);
                var box = go.AddComponent<BoxCollider>();
                box.center = go.transform.InverseTransformPoint(b.center);
                box.size = b.size;
            }
            else
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = name;
                go.transform.localScale = size;
                go.GetComponent<Renderer>().sharedMaterial = ctx.mats.crate;
                if (name == "Capa") AttachVisual(go, "Assets/NOT_Lonely/Anvil/Anvil.prefab", Mathf.Max(size.x, size.z), fitHeight: false);
                else AttachVisual(go, DeepSea + "Box_001.fbx", size.y, fitHeight: true);
            }
            go.transform.SetParent(ctx.props.transform);
            var bounds = MeshBounds(go);
            go.transform.position += new Vector3(floorPos.x - bounds.center.x, floorPos.y - bounds.min.y + 0.01f, floorPos.z - bounds.center.z);
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = mass;
            rb.isKinematic = kinematic;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            return go;
        }

        static GameObject Ball(Ctx ctx, string name, Vector3 center, float radius, float mass, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            go.transform.SetParent(ctx.props.transform);
            go.transform.position = center;
            go.transform.localScale = Vector3.one * radius * 2f;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = mass;
            rb.isKinematic = true;
            rb.angularDamping = 0.05f;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            if (name.EndsWith("Mayin")) AttachVisual(go, DeepSea + "Naval_Mine_001.fbx", radius * 2.1f, fitHeight: false, center: true);
            return go;
        }

        /// <summary>A static ramp whose top surface runs from <paramref name="top"/> to <paramref name="bottom"/> (X, Y).</summary>
        static GameObject Ramp(Ctx ctx, string name, Vector2 top, Vector2 bottom, float depth)
        {
            Vector2 d = bottom - top;
            float length = d.magnitude;
            float angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            const float thickness = 0.3f;
            var go = Box(ctx.room, name, Vector3.zero, new Vector3(length, thickness, depth), ctx.mats.grid);
            go.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            Vector2 mid = (top + bottom) / 2f;
            Vector3 down = go.transform.up * (-thickness / 2f);
            go.transform.position = new Vector3(mid.x, mid.y, 0f) + down;
            return go;
        }

        /// <summary>
        /// Hangs <paramref name="payload"/> from a chain whose top is at <paramref name="top"/>. The chain gets a
        /// BreakableRope (one hit releases the payload) and a chunky collider that is easy to tap on a phone.
        /// </summary>
        static GameObject HangOnChain(string name, Vector3 top, float length, GameObject payload, bool alignPayload = true)
        {
            var chain = PlacePrefab(DeepSea + "Chain_002.fbx", name);
            Unpack(chain);
            var b0 = MeshBounds(chain);
            chain.transform.localScale = Vector3.Scale(chain.transform.localScale, new Vector3(1f, length / b0.size.y, 1f));
            AlignTop(chain, top);
            foreach (var c in chain.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            var b = MeshBounds(chain);
            var box = chain.AddComponent<BoxCollider>();
            box.center = chain.transform.InverseTransformPoint(b.center);
            var ls = chain.transform.lossyScale;
            box.size = new Vector3(Mathf.Max(b.size.x, 0.35f) / ls.x, b.size.y / ls.y, Mathf.Max(b.size.z, 0.35f) / ls.z);

            if (alignPayload)
            {
                var pb = MeshBounds(payload);
                payload.transform.position += new Vector3(top.x - pb.center.x, b.min.y + 0.05f - pb.max.y, top.z - pb.center.z);
            }

            var rope = chain.AddComponent<BreakableRope>();
            rope.payload = payload.GetComponent<Rigidbody>();
            var props = GameObject.Find("Bulmaca");
            if (props != null) chain.transform.SetParent(props.transform, true);
            return payload;
        }

        static void MakePendulum(Ctx ctx, Vector3 pivot, float length, float period = 2.5f)
        {
            Box(ctx.room, "Sarkac Rayi", pivot + Vector3.up * 0.2f, new Vector3(1.2f, 0.3f, 0.6f), ctx.mats.beam);

            var weight = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            weight.name = "Sarkac Agirligi";
            weight.transform.SetParent(ctx.props.transform);
            weight.transform.localScale = Vector3.one;
            weight.transform.position = pivot + Vector3.down * length;
            weight.GetComponent<Renderer>().sharedMaterial = ctx.mats.steel;
            var rb = weight.AddComponent<Rigidbody>();
            rb.mass = 150f;
            rb.isKinematic = true;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            var rope = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            rope.name = "Sarkac Ipi";
            rope.transform.SetParent(ctx.props.transform);
            rope.transform.localScale = new Vector3(0.08f, length / 2f, 0.08f);
            rope.GetComponent<Renderer>().sharedMaterial = ctx.mats.rope;
            Object.DestroyImmediate(rope.GetComponent<Collider>());
            var col = rope.AddComponent<CapsuleCollider>();
            col.radius = 7.5f; // ~0.6 m in world: the moving rope is easy to tap
            col.height = 2f;
            col.isTrigger = false;
            var kin = rope.AddComponent<Rigidbody>();
            kin.isKinematic = true; // moved every frame by the pendulum
            rope.AddComponent<BreakableRope>().payload = rb;

            var p = weight.AddComponent<Pendulum>();
            p.pivot = pivot;
            p.length = length;
            p.amplitude = 45f;
            p.period = period;
            p.rope = rope.transform;
            rope.transform.position = (pivot + weight.transform.position) / 2f;
        }

        static GameObject Vault(Ctx ctx, string name, Vector3 floorPos, float yaw)
        {
            // The gang's cash chest: the package's iron-bound box, scaled up.
            var go = PlacePrefab(DeepSea + "Box_001.fbx", name);
            if (go == null) return null;
            Unpack(go);
            go.transform.SetParent(ctx.props.transform);
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f) * go.transform.rotation;
            var b = MeshBounds(go);
            go.transform.localScale *= 1.3f / b.size.y;
            b = MeshBounds(go);
            go.transform.position += new Vector3(floorPos.x - b.center.x, floorPos.y - b.min.y, floorPos.z - b.center.z);
            foreach (var c in go.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            b = MeshBounds(go);
            var box = go.AddComponent<BoxCollider>();
            box.center = go.transform.InverseTransformPoint(b.center);
            var ls = go.transform.lossyScale;
            var local = go.transform.InverseTransformVector(b.size);
            box.size = new Vector3(Mathf.Abs(local.x), Mathf.Abs(local.y), Mathf.Abs(local.z));
            var vault = go.AddComponent<BonusVault>();
            go.isStatic = true;
            return go;
        }

        // ---- visuals (no colliders, physics untouched) ---------------------------------------------------

        /// <summary>
        /// Draws <paramref name="prefabPath"/> in place of the physics object's own (primitive) renderer, scaled to
        /// <paramref name="size"/> (its height, or its largest side) and sitting on the same spot. Colliders and scripts
        /// of the model are removed; the physics object keeps its tested collider and mass.
        /// </summary>
        static GameObject AttachVisual(GameObject phys, string prefabPath, float size, bool fitHeight, bool center = false)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            var own = phys.GetComponent<Renderer>();
            if (prefab == null || own == null) { Debug.LogWarning("LevelBuilder: visual missing " + prefabPath); return null; }
            var pb = own.bounds;

            var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            Unpack(model);
            model.name = "Gorsel";
            StripToVisual(model);
            var mb = MeshBounds(model);
            float current = fitHeight ? mb.size.y : Mathf.Max(mb.size.x, mb.size.y, mb.size.z);
            if (current > 0.0001f) model.transform.localScale *= size / current;
            model.transform.SetParent(phys.transform, true);
            mb = MeshBounds(model);
            float y = center ? pb.center.y - mb.center.y : pb.min.y - mb.min.y;
            model.transform.position += new Vector3(pb.center.x - mb.center.x, y, pb.center.z - mb.center.z);
            own.enabled = false;
            return model;
        }

        static void StripToVisual(GameObject go)
        {
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            foreach (var m in go.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(m);
            foreach (var r in go.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(r);
            foreach (var a in go.GetComponentsInChildren<Animator>(true)) Object.DestroyImmediate(a);
            go.isStatic = false;
        }

        /// <summary>A visual-only primitive part (no collider) under <paramref name="parent"/>.</summary>
        static Transform Part(Transform parent, PrimitiveType type, string name, Vector3 pos, Vector3 scale, Material mat, float rotZ = 0f)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0f, 0f, rotZ);
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go.transform;
        }

        /// <summary>A dock worker held by the gang: hard hat, hi-vis vest over a blue shirt, hands up. Faces the camera (-Z).</summary>
        static void BuildWorker(Ctx ctx, Transform root)
        {
            var m = ctx.mats;
            var v = new GameObject("Gorsel Isci").transform;
            v.SetParent(root, false);
            foreach (float x in new[] { -0.1f, 0.1f })
            {
                Part(v, PrimitiveType.Capsule, "Bacak", new Vector3(x, 0.44f, 0f), new Vector3(0.17f, 0.42f, 0.17f), m.jeans);
                Part(v, PrimitiveType.Cube, "Ayakkabi", new Vector3(x, 0.05f, -0.03f), new Vector3(0.16f, 0.1f, 0.27f), m.shoe);
            }
            Part(v, PrimitiveType.Cube, "Kemer", new Vector3(0f, 0.86f, 0f), new Vector3(0.45f, 0.07f, 0.25f), m.shoe);
            Part(v, PrimitiveType.Cube, "Gomlek", new Vector3(0f, 1.13f, 0f), new Vector3(0.44f, 0.54f, 0.24f), m.shirt);
            Part(v, PrimitiveType.Cube, "Yelek", new Vector3(0f, 1.15f, 0f), new Vector3(0.46f, 0.42f, 0.26f), m.vest);
            foreach (float y in new[] { 1.06f, 1.22f })
                Part(v, PrimitiveType.Cube, "Serit", new Vector3(0f, y, 0f), new Vector3(0.47f, 0.035f, 0.27f), m.steel);
            Part(v, PrimitiveType.Cylinder, "Boyun", new Vector3(0f, 1.43f, 0f), new Vector3(0.11f, 0.05f, 0.11f), m.skin);
            Part(v, PrimitiveType.Sphere, "Bas", new Vector3(0f, 1.58f, 0f), new Vector3(0.25f, 0.27f, 0.25f), m.skin);
            Part(v, PrimitiveType.Sphere, "Sac", new Vector3(0f, 1.62f, 0.03f), new Vector3(0.26f, 0.22f, 0.24f), m.hair);
            Part(v, PrimitiveType.Sphere, "Baret", new Vector3(0f, 1.67f, 0f), new Vector3(0.29f, 0.17f, 0.31f), m.helmet);
            Part(v, PrimitiveType.Cylinder, "Baret Siperi", new Vector3(0f, 1.635f, -0.02f), new Vector3(0.36f, 0.008f, 0.38f), m.helmet);
            foreach (float x in new[] { -0.055f, 0.055f })
                Part(v, PrimitiveType.Sphere, "Goz", new Vector3(x, 1.6f, -0.115f), Vector3.one * 0.035f, m.shoe);
            // Hands up: arms raised from the shoulders.
            foreach (float side in new[] { -1f, 1f })
            {
                Part(v, PrimitiveType.Capsule, "Kol", new Vector3(side * 0.31f, 1.62f, 0f), new Vector3(0.12f, 0.3f, 0.12f), m.shirt, side * 15f);
                Part(v, PrimitiveType.Sphere, "El", new Vector3(side * 0.37f, 1.93f, 0f), Vector3.one * 0.11f, m.skin);
            }
        }

        /// <summary>One of the gang's armoured mechanical guards (bullets bounce off): red armour, glowing visor.</summary>
        const string InsurgentPose = "Assets/ArtStore3D/Insurgent Lite(LITE)/Prefab/Insurgent_Pose.prefab";

        /// <summary>
        /// Gang guard: the Insurgent Lite character holding an AK-47 (one copy from the posed prefab, which keeps
        /// its three detail levels side by side), facing the camera, feet on the dummy's feet, 1.8 m tall.
        /// Falls back to the blocky procedural guard if the pack is missing.
        /// </summary>
        static void BuildGuard(Ctx ctx, Transform root)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(InsurgentPose);
            if (prefab == null) { BuildGuardProcedural(ctx, root); return; }
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            Unpack(inst);
            var renderers = inst.GetComponentsInChildren<Renderer>();
            var keep = renderers.FirstOrDefault(r => r.name.EndsWith("0")) ?? renderers.FirstOrDefault();
            if (keep == null) { Object.DestroyImmediate(inst); BuildGuardProcedural(ctx, root); return; }

            var v = new GameObject("Gorsel Muhafiz").transform;
            v.SetParent(root, false);
            keep.transform.SetParent(v, true);
            Object.DestroyImmediate(inst);
            keep.name = "Insurgent";
            foreach (var c in keep.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            keep.shadowCastingMode = ShadowCastingMode.On;

            // Face the camera (the model looks along +Z, the camera looks along +Z from the front).
            v.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var b = keep.bounds;
            float scale = 1.8f / Mathf.Max(b.size.y, 0.01f);
            keep.transform.localScale *= scale;
            b = keep.bounds;
            // Centre the legs (not the rifle held out in front) over the dummy's feet.
            Vector3 legs = b.center;
            var mf = keep.GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != null) // meshes stay readable in the editor
            {
                var pts = mf.sharedMesh.vertices.Select(x => keep.transform.TransformPoint(x)).Where(x => x.y < b.min.y + b.size.y * 0.35f).ToArray();
                if (pts.Length > 0) legs = new Vector3(pts.Average(x => x.x), 0f, pts.Average(x => x.z));
            }
            Vector3 feet = root.position;
            keep.transform.position += new Vector3(feet.x - legs.x, feet.y - b.min.y, feet.z - legs.z);
        }

        static void BuildGuardProcedural(Ctx ctx, Transform root)
        {
            var m = ctx.mats;
            var v = new GameObject("Gorsel Muhafiz").transform;
            v.SetParent(root, false);
            foreach (float x in new[] { -0.11f, 0.11f })
            {
                Part(v, PrimitiveType.Cube, "Bacak", new Vector3(x, 0.42f, 0f), new Vector3(0.17f, 0.78f, 0.2f), m.armorDark);
                Part(v, PrimitiveType.Cube, "Ayak", new Vector3(x, 0.05f, -0.04f), new Vector3(0.19f, 0.1f, 0.3f), m.armorDark);
                Part(v, PrimitiveType.Cube, "Diz", new Vector3(x, 0.5f, -0.1f), new Vector3(0.18f, 0.14f, 0.06f), m.armor);
            }
            Part(v, PrimitiveType.Cube, "Govde", new Vector3(0f, 1.1f, 0f), new Vector3(0.5f, 0.56f, 0.3f), m.armor);
            Part(v, PrimitiveType.Cube, "Gogus", new Vector3(0f, 1.15f, -0.16f), new Vector3(0.34f, 0.3f, 0.05f), m.armorDark);
            Part(v, PrimitiveType.Cube, "Bel", new Vector3(0f, 0.83f, 0f), new Vector3(0.42f, 0.1f, 0.26f), m.armorDark);
            foreach (float side in new[] { -1f, 1f })
            {
                Part(v, PrimitiveType.Cube, "Omuz", new Vector3(side * 0.33f, 1.36f, 0f), new Vector3(0.2f, 0.14f, 0.32f), m.armor);
                Part(v, PrimitiveType.Cube, "Kol", new Vector3(side * 0.34f, 1.03f, 0f), new Vector3(0.13f, 0.52f, 0.15f), m.armorDark);
                Part(v, PrimitiveType.Cube, "Yumruk", new Vector3(side * 0.34f, 0.74f, 0f), new Vector3(0.14f, 0.12f, 0.16f), m.armor);
            }
            Part(v, PrimitiveType.Cube, "Boyun", new Vector3(0f, 1.42f, 0f), new Vector3(0.14f, 0.08f, 0.14f), m.armorDark);
            Part(v, PrimitiveType.Cube, "Kafa", new Vector3(0f, 1.58f, 0f), new Vector3(0.3f, 0.27f, 0.3f), m.armor);
            Part(v, PrimitiveType.Cube, "Vizor", new Vector3(0f, 1.6f, -0.155f), new Vector3(0.24f, 0.07f, 0.03f), m.visor);
            Part(v, PrimitiveType.Cylinder, "Anten", new Vector3(0.1f, 1.8f, 0f), new Vector3(0.02f, 0.08f, 0.02f), m.armorDark);
        }

        /// <summary>Props from the packs along the back wall of every room (visual only).</summary>
        static void AddDecor(Ctx ctx, GameObject room)
        {
            float w = ctx.width, h = ctx.height;
            var decor = new GameObject("Dekor");
            decor.transform.SetParent(room.transform);
            Prop(decor, Garage + "rack2.prefab", new Vector3(-w / 2f + 1.3f, 0f, 4.4f), 2.2f, 0f, fitHeight: true);
            Prop(decor, Garage + "Barrels_Old/cylinder_1.prefab", new Vector3(-w / 2f + 2.9f, 0f, 4.5f), 1.3f, 20f, fitHeight: true);
            Prop(decor, Garage + "Barrels_Old/cylinder_2.prefab", new Vector3(-w / 2f + 3.9f, 0f, 4.6f), 1.3f, -10f, fitHeight: true);
            Prop(decor, Garage + "Barrels_Old/tank.prefab", new Vector3(w / 2f - 1.4f, 0f, 4.3f), 1.8f, 90f, fitHeight: true);
            Prop(decor, Garage + "Barrels_Old/barrel.prefab", new Vector3(w / 2f - 2.9f, 0f, 4.6f), 1.0f, 0f, fitHeight: true);
            Prop(decor, "Assets/wheel/Prefabs/wheel_12.prefab", new Vector3(w / 2f - 4.0f, 0f, 4.75f), 1.0f, 0f, fitHeight: true);
            Prop(decor, DoorPack + "Lever_Prefab.prefab", new Vector3(-w / 2f + 5.4f, 1.3f, 5.0f), 0.6f, 180f, fitHeight: false, onWall: true);
            Prop(decor, DoorPack + "Valve_Prefab.prefab", new Vector3(w / 4f, 1.6f, 5.0f), 0.5f, 180f, fitHeight: false, onWall: true);
            foreach (float x in new[] { -w / 4f, w / 4f })
                Prop(decor, DeepSea + "Lamp_002.fbx", new Vector3(x, h - 1.0f, 4.6f), 0.6f, 0f, fitHeight: true, hang: true);
        }

        static void Prop(GameObject parent, string path, Vector3 floorPos, float size, float yaw, bool fitHeight, bool onWall = false, bool hang = false)
        {
            var go = PlacePrefab(path, null);
            if (go == null) return;
            Unpack(go);
            StripToVisual(go);
            go.transform.SetParent(parent.transform, true);
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f) * go.transform.rotation;
            var b = MeshBounds(go);
            float current = fitHeight ? b.size.y : Mathf.Max(b.size.x, b.size.y, b.size.z);
            if (current > 0.0001f) go.transform.localScale *= size / current;
            b = MeshBounds(go);
            float y = hang ? floorPos.y - b.max.y : onWall ? floorPos.y - b.center.y : floorPos.y - b.min.y;
            float z = onWall ? floorPos.z - b.max.z : floorPos.z - b.center.z;
            go.transform.position += new Vector3(floorPos.x - b.center.x, y, z);
            go.isStatic = true;
        }

        // ---- weapon screen -------------------------------------------------------------------------------

        static void EnsureViewModelLayer()
        {
            var asset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset").FirstOrDefault();
            if (asset == null) return;
            var so = new SerializedObject(asset);
            var layers = so.FindProperty("layers");
            var slot = layers.GetArrayElementAtIndex(FirstPersonWeapon.ViewModelLayer);
            if (slot.stringValue != "ViewModel") { slot.stringValue = "ViewModel"; so.ApplyModifiedPropertiesWithoutUndo(); }
        }

        static void BuildWeaponSelect()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var mats = new Materials();
            var cam = new GameObject("Main Camera").AddComponent<Camera>();
            cam.tag = "MainCamera";
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.1f, 0.11f, 0.14f);
            cam.fieldOfView = 35f;
            cam.nearClipPlane = 0.05f;
            cam.transform.position = new Vector3(0f, 1.25f, -2.6f);
            cam.transform.LookAt(new Vector3(0f, 1.0f, 0f));

            Box(null, "Zemin", new Vector3(0f, -0.05f, 2f), new Vector3(12f, 0.1f, 12f), mats.floor);
            Box(null, "Arka Duvar", new Vector3(0f, 3f, 3f), new Vector3(12f, 6f, 0.2f), mats.wall);
            var pedestal = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pedestal.name = "Kaide";
            pedestal.transform.position = new Vector3(0f, 0.35f, 0f);
            pedestal.transform.localScale = new Vector3(0.9f, 0.35f, 0.9f);
            pedestal.GetComponent<Renderer>().sharedMaterial = mats.steel;

            var stand = new GameObject("Stand").transform;
            stand.position = new Vector3(0f, 1.0f, 0f);

            var key = new GameObject("Isik").AddComponent<Light>();
            key.type = LightType.Directional;
            key.intensity = 1.1f;
            key.transform.rotation = Quaternion.Euler(35f, -25f, 0f);
            var spot = new GameObject("Spot").AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.range = 6f;
            spot.spotAngle = 40f;
            spot.intensity = 3f;
            spot.color = new Color(1f, 0.92f, 0.8f);
            spot.transform.position = new Vector3(0f, 3.2f, -0.8f);
            spot.transform.LookAt(stand.position);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.35f, 0.37f, 0.42f);

            var screen = new GameObject("Silah Ekrani").AddComponent<WeaponSelectScreen>();
            screen.catalog = AssetDatabase.LoadAssetAtPath<WeaponCatalog>(AssetSetup.CatalogPath);
            screen.stand = stand;
            EditorSceneManager.SaveScene(scene, WeaponSelectPath);
        }

        // ---- prefab helpers --------------------------------------------------------------------------

        static GameObject PlacePrefab(string path, string name)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) { Debug.LogError("LevelBuilder: missing prefab " + path); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            if (name != null) go.name = name;
            return go;
        }

        static void Unpack(GameObject go)
        {
            if (PrefabUtility.IsPartOfPrefabInstance(go))
                PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        }

        static Bounds MeshBounds(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>().Where(r => r is MeshRenderer).ToArray();
            var b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            return b;
        }

        static void AlignTop(GameObject go, Vector3 topCenter)
        {
            var b = MeshBounds(go);
            go.transform.position += new Vector3(topCenter.x - b.center.x, topCenter.y - b.max.y, topCenter.z - b.center.z);
        }
    }
}
