using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace ChainStrike.EditorTools
{
    /// <summary>
    /// Prepares the imported assets for Chain Strike (runs as the first step of LevelBuilder.BuildAll):
    /// converts URP materials to the Built-in Standard shader, builds the first-person arms animator from the
    /// Infima handgun clips, and fills the weapon catalog (measuring attachment mount points on each pistol).
    /// </summary>
    public static class AssetSetup
    {
        public const string CatalogPath = "Assets/ChainStrike/WeaponCatalog.asset";
        const string ArmsControllerPath = "Assets/ChainStrike/Animation/AC_Arms.controller";
        const string PistolPack = "Assets/Low Poly Pistol Weapon Pack 1/";
        const string Infima = "Assets/Infima Games/Low Poly Shooter Pack - Free Sample/";
        const string HandgunAnims = Infima + "Art/Animations/Character/Handguns/";

        static readonly string[] ConvertFolders =
        {
            "Assets/Low Poly Pistol Weapon Pack 1", "Assets/AssetsStore", "Assets/NOT_Lonely", "Assets/wheel",
            "Assets/AN Interactive Physical Door Pack", "Assets/Decimate",
        };

        [MenuItem("Chain Strike/Assetleri Hazırla")]
        public static void Run()
        {
            ConvertMaterials();
            BuildArmsController();
            BuildCatalog();
            BuildSfxBank();
            AssetDatabase.SaveAssets();
        }

        // ---- sound effects -----------------------------------------------------------------------------

        const string SfxBankPath = "Assets/ChainStrike/Resources/SfxBank.asset";

        /// <summary>Fills Resources/SfxBank.asset with the Infima pack's explosion, debris, impact and target sounds.</summary>
        static void BuildSfxBank()
        {
            string sfx = Infima + "Audio/SFX/";
            AudioClip One(string path) => AssetDatabase.LoadAssetAtPath<AudioClip>(sfx + path);
            AudioClip[] Many(string folder, string prefix) => AssetDatabase.FindAssets("t:AudioClip", new[] { sfx.TrimEnd('/') + "/" + folder })
                .Select(AssetDatabase.GUIDToAssetPath).Where(p => System.IO.Path.GetFileName(p).StartsWith(prefix)).OrderBy(p => p)
                .Select(AssetDatabase.LoadAssetAtPath<AudioClip>).ToArray();

            if (!AssetDatabase.IsValidFolder("Assets/ChainStrike/Resources")) AssetDatabase.CreateFolder("Assets/ChainStrike", "Resources");
            var bank = AssetDatabase.LoadAssetAtPath<SfxBank>(SfxBankPath);
            if (bank == null) { bank = ScriptableObject.CreateInstance<SfxBank>(); AssetDatabase.CreateAsset(bank, SfxBankPath); }
            bank.explosion = Many("Explosives", "S_Explosion_");
            bank.chainSnap = Many("Debris", "S_Debris_Metal_");
            bank.glassBreak = bank.chainSnap;
            bank.woodCrack = One("Impacts/S_Thud.wav");
            bank.bulletImpact = Many("Impacts", "S_WEP_Impact_Bullet_");
            bank.heavyImpact = One("Impacts/S_Tank_Impact.wav");
            bank.vaultOpen = One("Target/S_TargetGoUp.wav");
            bank.platformClick = One("Target/S_TargetGoDown.wav");
            EditorUtility.SetDirty(bank);
            Debug.Log($"AssetSetup: SfxBank explosion={bank.explosion.Length} debris={bank.chainSnap.Length} bullet={bank.bulletImpact.Length} " +
                      $"thud={bank.woodCrack != null} tank={bank.heavyImpact != null} up={bank.vaultOpen != null} down={bank.platformClick != null}");
        }

        // ---- materials ---------------------------------------------------------------------------------

        static void ConvertMaterials()
        {
            var standard = Shader.Find("Standard");
            int n = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Material", ConvertFolders.Where(AssetDatabase.IsValidFolder).ToArray()))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null || mat.shader == standard) continue;
                if (mat.shader != null && mat.shader.isSupported && !mat.shader.name.Contains("Universal") && mat.shader.name != "Hidden/InternalErrorShader") continue;

                var so = new SerializedObject(mat);
                var baseMap = SavedTexture(so, "_BaseMap") ?? SavedTexture(so, "_MainTex");
                var normal = SavedTexture(so, "_BumpMap");
                var metal = SavedTexture(so, "_MetallicGlossMap");
                var occlusion = SavedTexture(so, "_OcclusionMap");
                Color color = SavedColor(so, "_BaseColor") ?? SavedColor(so, "_Color") ?? Color.white;
                float metallic = SavedFloat(so, "_Metallic") ?? 0f;
                float smooth = SavedFloat(so, "_Smoothness") ?? SavedFloat(so, "_Glossiness") ?? 0.4f;

                mat.shader = standard;
                mat.SetTexture("_MainTex", baseMap);
                mat.color = color;
                if (normal != null) { mat.SetTexture("_BumpMap", normal); mat.EnableKeyword("_NORMALMAP"); }
                if (metal != null) { mat.SetTexture("_MetallicGlossMap", metal); mat.EnableKeyword("_METALLICGLOSSMAP"); }
                if (occlusion != null) mat.SetTexture("_OcclusionMap", occlusion);
                mat.SetFloat("_Metallic", metallic);
                mat.SetFloat("_Glossiness", smooth);

                if (path.Contains("Lens"))
                {
                    mat.color = new Color(0.3f, 0.9f, 0.6f, 0.45f);
                    mat.SetFloat("_Mode", 3f);
                    mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
                    mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    mat.SetInt("_ZWrite", 0);
                    mat.EnableKeyword("_ALPHAPREMULTIPLY_ON");
                    mat.renderQueue = 3000;
                }
                EditorUtility.SetDirty(mat);
                n++;
            }
            Debug.Log($"AssetSetup: converted {n} materials to Standard");
        }

        static SerializedProperty Saved(SerializedObject so, string list, string name)
        {
            var arr = so.FindProperty("m_SavedProperties." + list);
            if (arr == null) return null;
            for (int i = 0; i < arr.arraySize; i++)
            {
                var e = arr.GetArrayElementAtIndex(i);
                if (e.FindPropertyRelative("first").stringValue == name) return e.FindPropertyRelative("second");
            }
            return null;
        }

        static Texture SavedTexture(SerializedObject so, string name) =>
            Saved(so, "m_TexEnvs", name)?.FindPropertyRelative("m_Texture").objectReferenceValue as Texture;

        static Color? SavedColor(SerializedObject so, string name) => Saved(so, "m_Colors", name)?.colorValue;
        static float? SavedFloat(SerializedObject so, string name) => Saved(so, "m_Floats", name)?.floatValue;

        // ---- first-person arms animator ------------------------------------------------------------------

        static AnimationClip Clip(string fbxName)
        {
            return AssetDatabase.LoadAllAssetsAtPath(HandgunAnims + fbxName + ".fbx").OfType<AnimationClip>()
                .FirstOrDefault(c => !c.name.StartsWith("__preview__"));
        }

        static void BuildArmsController()
        {
            System.IO.Directory.CreateDirectory("Assets/ChainStrike/Animation");
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ArmsControllerPath) != null)
                AssetDatabase.DeleteAsset(ArmsControllerPath);
            var ac = AnimatorController.CreateAnimatorControllerAtPath(ArmsControllerPath);
            var sm = ac.layers[0].stateMachine;

            AnimatorState Add(string name, string clip, bool loop = false)
            {
                var s = sm.AddState(name);
                s.motion = Clip(clip);
                if (s.motion == null) Debug.LogError("AssetSetup: missing clip " + clip);
                return s;
            }

            var idle = Add("Idle", "A_FP_PCH_Handgun_Idle_Pose", true);
            var aim = Add("Aim", "A_FP_PCH_Handgun_Aim_Pose", true);
            var reload = Add("Reload", "A_FP_PCH_Handgun_Reload_Empty");
            var fire = Add("Fire", "A_FP_PCH_Handgun_Fire");
            var aimFire = Add("AimFire", "A_FP_PCH_Handgun_Aim_Fire");
            var unholster = Add("Unholster", "A_FP_PCH_Handgun_Unholster");
            sm.defaultState = idle;

            void Back(AnimatorState from, AnimatorState to)
            {
                var t = from.AddTransition(to);
                t.hasExitTime = true;
                t.exitTime = 0.95f;
                t.duration = 0.1f;
            }
            Back(reload, idle);
            Back(fire, idle);
            Back(aimFire, aim);
            Back(unholster, reload);
            EditorUtility.SetDirty(ac);
        }

        // ---- weapon catalog ---------------------------------------------------------------------------

        static void BuildCatalog()
        {
            var cat = AssetDatabase.LoadAssetAtPath<WeaponCatalog>(CatalogPath);
            if (cat == null)
            {
                cat = ScriptableObject.CreateInstance<WeaponCatalog>();
                AssetDatabase.CreateAsset(cat, CatalogPath);
            }

            string[] letters = { "A", "B", "C", "D", "E" };
            string[] names = { "Liman 9", "Usta", "Vinççi", "Fırtına", "Demirkıyı" };
            cat.pistols = letters.Select((l, i) => MeasurePistol(names[i], PistolPack + $"Prefabs/Weapons/Pistol_{l}.prefab")).ToArray();

            cat.optics = new[]
            {
                Att("Kırmızı Nokta", "Attachments/Optics/Optic_Pistol_A", 28f),
                Att("Holografik", "Attachments/Optics/Optic_Pistol_B", 24f),
                Att("Mini Dürbün", "Attachments/Optics/Optic_Pistol_C", 16f),
            };
            cat.muzzles = new[]
            {
                Att("Namlu Freni", "Attachments/Muzzles/Muzzle_Pistol_Brake_A"),
                Att("Alev Gizleyici", "Attachments/Muzzles/Muzzle_Pistol_Flash Hider_A"),
                Att("Kısa Susturucu", "Attachments/Muzzles/Muzzle_Pistol_Suppressor_A"),
                Att("Uzun Susturucu", "Attachments/Muzzles/Muzzle_Pistol_Suppressor_B"),
            };
            cat.accessories = new[]
            {
                Att("Lazer", "Attachments/Accessories/Tatical Lasers/Laser_Pistol_A"),
                Att("Fener", "Attachments/Accessories/Tatical Lights/Light_Pistol_A"),
            };
            cat.colorNames = new[] { "Doğal", "Gece Siyahı", "Çöl", "Haki", "Liman Mavisi", "Altın" };
            cat.colors = new[]
            {
                Color.white, new Color(0.35f, 0.35f, 0.38f), new Color(0.93f, 0.8f, 0.6f),
                new Color(0.6f, 0.7f, 0.45f), new Color(0.5f, 0.68f, 0.95f), new Color(1f, 0.82f, 0.35f),
            };
            cat.weaponMaterial = AssetDatabase.LoadAssetAtPath<Material>(PistolPack + "Materials/Low Poly Weapon.mat");
            cat.lensMaterial = AssetDatabase.LoadAssetAtPath<Material>(PistolPack + "Materials/Low Poly Lens.mat");
            cat.ironSightFov = 34f;

            cat.armsPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Infima + "Art/Meshes/Character/SK_FP_CH_Default_Cubic.fbx");
            cat.armsController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ArmsControllerPath);
            string sfx = Infima + "Audio/SFX/Weapons/";
            cat.fireSound = AssetDatabase.LoadAssetAtPath<AudioClip>(sfx + "Fire/S_WEP_Fire_002.wav");
            cat.emptySound = AssetDatabase.LoadAssetAtPath<AudioClip>(sfx + "Fire/S_WEP_Fire_Empty.wav");
            cat.unholsterSound = AssetDatabase.LoadAssetAtPath<AudioClip>(sfx + "Holstering/S_WEP_Unholster.wav");
            cat.aimSound = AssetDatabase.LoadAssetAtPath<AudioClip>(sfx + "Aiming/S_WEP_Aim_In.wav");
            cat.reloadSound = AssetDatabase.FindAssets("t:AudioClip", new[] { sfx })
                .Select(AssetDatabase.GUIDToAssetPath).Where(p => p.Contains("Reload") && p.Contains("Handgun"))
                .Select(AssetDatabase.LoadAssetAtPath<AudioClip>).FirstOrDefault()
                ?? AssetDatabase.FindAssets("t:AudioClip", new[] { sfx }).Select(AssetDatabase.GUIDToAssetPath)
                    .Where(p => p.Contains("Reload")).Select(AssetDatabase.LoadAssetAtPath<AudioClip>).FirstOrDefault();
            EditorUtility.SetDirty(cat);
            Debug.Log("AssetSetup: catalog " + string.Join(", ", cat.pistols.Select(p =>
                $"{p.name} optic={p.opticMount:F3} muzzle={p.muzzleMount:F3} rail={p.railMount:F3}")));
        }

        static WeaponCatalog.Attachment Att(string name, string rel, float fov = 30f) => new WeaponCatalog.Attachment
        {
            name = name,
            prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PistolPack + "Prefabs/" + rel + ".prefab"),
            aimFov = fov,
        };

        /// <summary>Mount points from the pistol's parts: barrel tip, top of the slide (Bolt), rail under the barrel.</summary>
        static WeaponCatalog.Pistol MeasurePistol(string name, string path)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.transform.position = Vector3.zero;
            go.transform.rotation = Quaternion.identity;
            Bounds? Part(string suffix)
            {
                var r = go.GetComponentsInChildren<Renderer>().FirstOrDefault(x => x.name.EndsWith(suffix));
                return r != null ? r.bounds : (Bounds?)null;
            }
            var all = AllBounds(go);
            var barrel = Part("_Barrel") ?? all;
            var bolt = Part("_Bolt") ?? all;       // Pistol_B has no separate slide
            var guard = Part("_BarrelGuard");       // Pistol_D has no rail part
            Object.DestroyImmediate(go);

            Vector3 rail = guard.HasValue
                ? new Vector3(guard.Value.center.x, guard.Value.min.y - 0.003f, guard.Value.center.z + guard.Value.size.z * 0.1f)
                : new Vector3(barrel.center.x, barrel.min.y - 0.012f, barrel.center.z);
            return new WeaponCatalog.Pistol
            {
                name = name,
                prefab = prefab,
                muzzleMount = new Vector3(barrel.center.x, barrel.center.y, barrel.max.z - 0.004f),
                opticMount = new Vector3(bolt.center.x, bolt.max.y - 0.002f, bolt.center.z - bolt.size.z * 0.05f),
                railMount = rail,
            };
        }

        static Bounds AllBounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }
    }
}
