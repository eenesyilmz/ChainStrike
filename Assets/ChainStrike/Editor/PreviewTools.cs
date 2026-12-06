using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ChainStrike.EditorTools
{
    /// <summary>
    /// Development helpers that render pictures from batch mode so the result can be checked without opening
    /// the editor: -executeMethod ChainStrike.EditorTools.PreviewTools.&lt;Method&gt;. Output goes to
    /// the folder in the CHAINSTRIKE_PREVIEW environment variable (default /opt/unity/previews).
    /// </summary>
    public static class PreviewTools
    {
        const string Pistols = "Assets/Low Poly Pistol Weapon Pack 1/Prefabs/";
        static string OutDir => System.Environment.GetEnvironmentVariable("CHAINSTRIKE_PREVIEW") ?? "/opt/unity/previews";

        /// <summary>Pistols with one optic, muzzle and laser each, all at the prefab origin, seen from the side.</summary>
        public static void RenderPistolAttachments()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Light();
            string[] weapons = { "A", "B", "C", "D", "E" };
            foreach (var w in weapons)
            {
                var root = new GameObject("Pistol " + w);
                Add(root, Pistols + $"Weapons/Pistol_{w}.prefab");
                Add(root, Pistols + "Attachments/Optics/Optic_Pistol_A.prefab");
                Add(root, Pistols + "Attachments/Muzzles/Muzzle_Pistol_Suppressor_A.prefab");
                Add(root, Pistols + "Attachments/Accessories/Tatical Lasers/Laser_Pistol_A.prefab");
                var b = Bounds(root);
                Debug.Log($"[Preview] Pistol_{w} bounds center={b.center:F3} size={b.size:F3}");
                Snap(root, $"pistol_{w}_side.png", new Vector3(1f, 0f, 0f), b);
                Snap(root, $"pistol_{w}_top.png", new Vector3(0f, 1f, 0.001f), b);
                Object.DestroyImmediate(root);
            }
            foreach (var path in AssetDatabase.FindAssets("t:Prefab", new[] { Pistols }).Select(AssetDatabase.GUIDToAssetPath))
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
                var b = Bounds(go);
                Debug.Log($"[Preview] {Path.GetFileNameWithoutExtension(path)} center={b.center:F3} size={b.size:F3}");
                Object.DestroyImmediate(go);
            }
        }

        /// <summary>Runs the asset setup, then renders a few assembled loadouts from the side.</summary>
        public static void RenderLoadouts()
        {
            AssetSetup.Run();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Light();
            var cat = AssetDatabase.LoadAssetAtPath<WeaponCatalog>(AssetSetup.CatalogPath);
            var loadouts = new (string file, WeaponLoadout l)[]
            {
                ("loadout_A_plain.png", new WeaponLoadout { pistol = 0, optic = -1, muzzle = -1, accessory = -1, color = 0 }),
                ("loadout_A_full.png", new WeaponLoadout { pistol = 0, optic = 1, muzzle = 2, accessory = 0, color = 1 }),
                ("loadout_B_full.png", new WeaponLoadout { pistol = 1, optic = 0, muzzle = 3, accessory = 1, color = 2 }),
                ("loadout_C_full.png", new WeaponLoadout { pistol = 2, optic = 2, muzzle = 0, accessory = 0, color = 3 }),
                ("loadout_D_full.png", new WeaponLoadout { pistol = 3, optic = 1, muzzle = 1, accessory = 1, color = 4 }),
                ("loadout_E_full.png", new WeaponLoadout { pistol = 4, optic = 0, muzzle = 2, accessory = 0, color = 5 }),
            };
            foreach (var (file, l) in loadouts)
            {
                var holder = new GameObject("holder");
                var r = WeaponAssembler.Build(cat, l, holder.transform);
                var b = Bounds(holder);
                Snap(holder, file, new Vector3(1f, 0.15f, -0.25f), b);
                Object.DestroyImmediate(holder);
            }
        }

        /// <summary>The first-person arms in the handgun idle pose with Infima's handgun on ik_hand_gun: logs bones, renders views.</summary>
        public static void RenderArmsRig()
        {
            AssetSetup.Run();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Light();
            var cat = AssetDatabase.LoadAssetAtPath<WeaponCatalog>(AssetSetup.CatalogPath);
            var arms = (GameObject)Object.Instantiate(cat.armsPrefab);
            arms.transform.position = Vector3.zero;
            var idle = AssetDatabase.LoadAllAssetsAtPath("Assets/Infima Games/Low Poly Shooter Pack - Free Sample/Art/Animations/Character/Handguns/A_FP_PCH_Handgun_Idle_Pose.fbx")
                .OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview__"));
            idle.SampleAnimation(arms, 0f);

            foreach (var n in new[] { "root", "pelvis", "head", "neck_01", "hand_r", "hand_l", "ik_hand_gun", "ik_hand_root" })
            {
                var t = arms.GetComponentsInChildren<Transform>().FirstOrDefault(x => x.name == n);
                if (t != null) Debug.Log($"[Preview] bone {n} pos={t.position:F3} fwd={t.forward:F2} up={t.up:F2}");
            }
            var renderers = arms.GetComponentsInChildren<Renderer>();
            Debug.Log("[Preview] arms renderers: " + string.Join(", ", renderers.Select(r => r.name + " " + r.bounds.center.ToString("F2") + " " + r.bounds.size.ToString("F2"))));

            var gun = arms.GetComponentsInChildren<Transform>().First(x => x.name == "ik_hand_gun");
            var infimaGun = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Infima Games/Low Poly Shooter Pack - Free Sample/Prefabs/Weapons/P_LPSP_WEP_Handgun_03.prefab"), gun, false);
            foreach (var mb in infimaGun.GetComponentsInChildren<MonoBehaviour>()) Object.DestroyImmediate(mb);
            var gb = Bounds(infimaGun);
            Debug.Log($"[Preview] infima handgun world center={gb.center:F3} size={gb.size:F3}  local bounds in ik_hand_gun: " +
                      $"{gun.InverseTransformPoint(gb.min):F3} .. {gun.InverseTransformPoint(gb.max):F3}");

            var all = Bounds(arms);
            Snap(arms, "arms_side.png", Vector3.right, all);
            Snap(arms, "arms_front.png", Vector3.forward, all);
            Snap(arms, "arms_top.png", Vector3.up + Vector3.forward * 0.001f, all);
        }

        /// <summary>Level 1 seen through the game camera with the first-person pistol: idle, aiming, mid-reload.</summary>
        public static void RenderFirstPerson()
        {
            AssetSetup.Run();
            var cat = AssetDatabase.LoadAssetAtPath<WeaponCatalog>(AssetSetup.CatalogPath);
            string anims = "Assets/Infima Games/Low Poly Shooter Pack - Free Sample/Art/Animations/Character/Handguns/";
            AnimationClip Clip(string n) => AssetDatabase.LoadAllAssetsAtPath(anims + n + ".fbx").OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview__"));

            var shots = new (string file, string clip, float t, float fov, WeaponLoadout l)[]
            {
                ("fp_idle.png", "A_FP_PCH_Handgun_Idle_Pose", 0f, 0f, new WeaponLoadout { pistol = 2, optic = -1, muzzle = -1, accessory = -1, color = 0 }),
                ("fp_idle_full.png", "A_FP_PCH_Handgun_Idle_Pose", 0f, 0f, new WeaponLoadout { pistol = 3, optic = 1, muzzle = 2, accessory = 0, color = 4 }),
                ("fp_aim.png", "A_FP_PCH_Handgun_Aim_Pose", 0f, 24f, new WeaponLoadout { pistol = 3, optic = 1, muzzle = 2, accessory = 0, color = 4 }),
                ("fp_reload.png", "A_FP_PCH_Handgun_Reload_Empty", 0.45f, 0f, new WeaponLoadout { pistol = 2, optic = 0, muzzle = -1, accessory = -1, color = 2 }),
            };
            foreach (var (file, clipName, t, fov, l) in shots)
            {
                EditorSceneManager.OpenScene("Assets/ChainStrike/Scenes/Level_01.unity");
                var cam = Camera.main;
                var fpw = Object.FindAnyObjectByType<FirstPersonWeapon>();
                Vector3 grip = fpw != null ? fpw.gripOffset : new Vector3(0f, 0.025f, 0.02f);
                Vector3 rig = fpw != null ? fpw.rigOffset : new Vector3(0f, -0.02f, 0f);
                var clip = Clip(clipName);
                bool aim = fov > 0f;
                var defaults = new GameObject("defaults").AddComponent<FirstPersonWeapon>();
                Vector3 rigPos = aim ? (fpw != null ? fpw.aimRigOffset : defaults.aimRigOffset) : (fpw != null ? fpw.rigOffset : defaults.rigOffset);
                float vmFov = aim ? (fpw != null ? fpw.aimViewModelFov : defaults.aimViewModelFov) : (fpw != null ? fpw.viewModelFov : defaults.viewModelFov);
                grip = fpw != null ? fpw.gripOffset : defaults.gripOffset;
                Object.DestroyImmediate(defaults.gameObject);
                var viewCam = FirstPersonWeapon.CreateViewModelCamera(cam, vmFov);
                var (arms, _) = FirstPersonWeapon.Assemble(cat, l, cam.transform, rigPos, grip, Clip("A_FP_PCH_Handgun_Idle_Pose"));
                clip.SampleAnimation(arms, clip.length * t);
                arms.transform.localPosition = rigPos;
                if (aim) cam.fieldOfView = fov;
                RenderCameras(file, cam, viewCam);
            }
        }

        /// <summary>Every level through its game camera with a pistol in hand, plus the weapon screen.</summary>
        /// <summary>
        /// For every level: lets physics run for two seconds, then logs each dummy's lowest visible point against the
        /// surface below it ([Feet] lines; negative gap = sunk into the surface) and renders the settled level.
        /// </summary>
        public static void CheckFeet()
        {
            var old = Physics.simulationMode;
            Physics.simulationMode = SimulationMode.Script;
            for (int i = 1; i <= 10; i++)
            {
                EditorSceneManager.OpenScene($"Assets/ChainStrike/Scenes/Level_{i:00}.unity");
                var dummies = Object.FindObjectsByType<TargetDummy>(FindObjectsSortMode.None);
                void Report(string when)
                {
                    foreach (var d in dummies)
                    {
                        Bounds b = default; bool any = false;
                        foreach (var r in d.GetComponentsInChildren<Renderer>())
                            if (r.enabled) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
                        var own = d.GetComponentsInChildren<Collider>();
                        foreach (var c in own) c.enabled = false;
                        string under = "-"; float gap = float.NaN;
                        if (Physics.Raycast(d.transform.position + Vector3.up * 1f, Vector3.down, out var hit, 5f, ~0, QueryTriggerInteraction.Ignore))
                        { under = hit.collider.name; gap = b.min.y - hit.point.y; }
                        foreach (var c in own) c.enabled = true;
                        Debug.Log($"[Feet] L{i} {when} {d.name} root={d.transform.position.y:0.000} visMin={b.min.y:0.000} under={under} gap={gap:0.000}");
                    }
                }
                Report("start");
                for (int s = 0; s < 100; s++) Physics.Simulate(0.02f);
                Report("2s");
            }
            Physics.simulationMode = old;
        }

        /// <summary>
        /// Layout audit of every level, logged as [Audit] lines:
        ///  - FRAME: a puzzle object is (partly) outside the camera view, or sits behind the first-person pistol;
        ///  - PEN: two colliders overlap (something stuck inside something else);
        ///  - DECOR: a decoration overlaps a puzzle object or another decoration;
        ///  - SETTLE: a loose physics object moves more than 5 cm in its first two seconds (floating / wedged).
        /// </summary>
        public static void AuditLevels()
        {
            var old = Physics.simulationMode;
            Physics.simulationMode = SimulationMode.Script;
            for (int i = 1; i <= 10; i++)
            {
                EditorSceneManager.OpenScene($"Assets/ChainStrike/Scenes/Level_{i:00}.unity");
                var cam = Camera.main;
                cam.aspect = 16f / 9f; // batch mode has no screen: use the game's aspect
                var puzzle = GameObject.Find("Bulmaca").transform;
                string Path(Transform t) => t.parent == null || t.parent == puzzle ? t.name : Path(t.parent) + "/" + t.name;
                Transform Top(Transform t) { while (t.parent != null && t.parent != puzzle && t.parent.parent != null) t = t.parent; return t; }

                // Screen area covered by the first-person arms and pistol (drawn by the view-model camera).
                var fpw = Object.FindAnyObjectByType<FirstPersonWeapon>();
                var viewCam = FirstPersonWeapon.CreateViewModelCamera(cam, fpw.viewModelFov);
                viewCam.aspect = cam.aspect;
                var (armsGo, _) = FirstPersonWeapon.Assemble(fpw.catalog, new WeaponLoadout { pistol = 2, optic = 0, muzzle = -1, accessory = -1, color = 0 },
                    cam.transform, fpw.rigOffset, fpw.gripOffset, AssetDatabase.LoadAllAssetsAtPath("Assets/Infima Games/Low Poly Shooter Pack - Free Sample/Art/Animations/Character/Handguns/A_FP_PCH_Handgun_Idle_Pose.fbx")
                        .OfType<AnimationClip>().First(x => !x.name.StartsWith("__preview__")));
                armsGo.transform.localPosition = fpw.rigOffset;
                float gx0 = 9, gy0 = 9, gx1 = -9, gy1 = -9;
                foreach (var r in armsGo.GetComponentsInChildren<Renderer>())
                {
                    if (r is LineRenderer) continue;
                    var rb0 = r.bounds;
                    for (int k = 0; k < 8; k++)
                    {
                        var p = viewCam.WorldToViewportPoint(new Vector3(k % 2 == 0 ? rb0.min.x : rb0.max.x, (k / 2) % 2 == 0 ? rb0.min.y : rb0.max.y, k / 4 == 0 ? rb0.min.z : rb0.max.z));
                        if (p.z <= 0f) continue;
                        gx0 = Mathf.Min(gx0, p.x); gx1 = Mathf.Max(gx1, p.x); gy0 = Mathf.Min(gy0, p.y); gy1 = Mathf.Max(gy1, p.y);
                    }
                }
                foreach (var c in armsGo.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
                if (i == 1) Debug.Log($"[Audit] pistol covers viewport x {gx0:0.00}..{gx1:0.00} y {gy0:0.00}..{gy1:0.00}");

                // FRAME
                for (int c = 0; c < puzzle.childCount; c++)
                {
                    var t = puzzle.GetChild(c);
                    var rs = t.GetComponentsInChildren<Renderer>().Where(r => r.enabled && !(r is LineRenderer) && !(r is ParticleSystemRenderer)).ToArray();
                    if (rs.Length == 0) continue;
                    Bounds b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                    float minX = 9, minY = 9, maxX = -9, maxY = -9;
                    for (int k = 0; k < 8; k++)
                    {
                        var p = cam.WorldToViewportPoint(new Vector3(k % 2 == 0 ? b.min.x : b.max.x, (k / 2) % 2 == 0 ? b.min.y : b.max.y, k / 4 == 0 ? b.min.z : b.max.z));
                        minX = Mathf.Min(minX, p.x); maxX = Mathf.Max(maxX, p.x); minY = Mathf.Min(minY, p.y); maxY = Mathf.Max(maxY, p.y);
                    }
                    if (minX < 0.01f || maxX > 0.99f || minY < 0.01f || maxY > 0.99f)
                        Debug.Log($"[Audit] L{i} FRAME {t.name} viewport x {minX:0.00}..{maxX:0.00} y {minY:0.00}..{maxY:0.00}");
                    float ox = Mathf.Max(0f, Mathf.Min(maxX, gx1) - Mathf.Max(minX, gx0)), oy = Mathf.Max(0f, Mathf.Min(maxY, gy1) - Mathf.Max(minY, gy0));
                    float area = Mathf.Max((maxX - minX) * (maxY - minY), 1e-4f);
                    if (ox * oy / area > 0.25f) Debug.Log($"[Audit] L{i} FRAME {t.name} mostly behind the pistol ({ox * oy / area:P0})");
                }

                // PEN
                var cols = Object.FindObjectsByType<Collider>(FindObjectsSortMode.None).Where(c => c.enabled && !c.isTrigger).ToArray();
                for (int a = 0; a < cols.Length; a++)
                    for (int c = a + 1; c < cols.Length; c++)
                    {
                        var A = cols[a]; var B = cols[c];
                        if (!A.bounds.Intersects(B.bounds)) continue;
                        if (A.transform.root == B.transform.root && A.transform.root.name == "Depo") continue; // room walls meet on purpose
                        if (Top(A.transform) == Top(B.transform)) continue;
                        if (A.attachedRigidbody != null && A.attachedRigidbody == B.attachedRigidbody) continue;
                        if (Physics.ComputePenetration(A, A.transform.position, A.transform.rotation, B, B.transform.position, B.transform.rotation, out _, out float d) && d > 0.03f)
                            Debug.Log($"[Audit] L{i} PEN {Path(A.transform)} <> {Path(B.transform)} depth={d:0.00}");
                    }

                // DECOR
                var decor = GameObject.Find("Dekor");
                if (decor != null)
                {
                    var items = new List<(string name, Bounds b)>();
                    for (int c = 0; c < decor.transform.childCount; c++)
                    {
                        var t = decor.transform.GetChild(c);
                        var rs = t.GetComponentsInChildren<Renderer>();
                        if (rs.Length == 0) continue;
                        Bounds b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                        b.Expand(-0.04f);
                        items.Add((t.name, b));
                    }
                    for (int a = 0; a < items.Count; a++)
                    {
                        for (int c = a + 1; c < items.Count; c++)
                            if (items[a].b.Intersects(items[c].b)) Debug.Log($"[Audit] L{i} DECOR {items[a].name} <> {items[c].name}");
                        foreach (var col in cols)
                            if (col.transform.root.name != "Depo" && col.bounds.Intersects(items[a].b))
                                Debug.Log($"[Audit] L{i} DECOR {items[a].name} <> {Path(col.transform)}");
                    }
                }

                // FIT: the drawn model of barrels and dummies against their physics body (feet / base on the ground).
                foreach (var t in Object.FindObjectsByType<ExplosiveBarrel>(FindObjectsSortMode.None).Select(x => x.transform)
                             .Concat(Object.FindObjectsByType<TargetDummy>(FindObjectsSortMode.None).Select(x => x.transform)))
                {
                    var rs = t.GetComponentsInChildren<Renderer>().Where(r => r.enabled && !(r is LineRenderer)).ToArray();
                    var cs = t.GetComponentsInChildren<Collider>().Where(c => c.enabled).ToArray();
                    if (rs.Length == 0 || cs.Length == 0) continue;
                    Bounds vb = rs[0].bounds; foreach (var r in rs) vb.Encapsulate(r.bounds);
                    Bounds cb = cs[0].bounds; foreach (var c in cs) cb.Encapsulate(c.bounds);
                    float dy = vb.min.y - cb.min.y, dTop = vb.max.y - cb.max.y;
                    float wRatio = Mathf.Max(vb.size.x, vb.size.z) / Mathf.Max(cb.size.x, cb.size.z, 0.01f);
                    string flag = Mathf.Abs(dy) > 0.03f || Mathf.Abs(dTop) > 0.15f || wRatio < 0.7f || wRatio > 1.4f ? " !!" : "";
                    Debug.Log($"[Audit] L{i} FIT {t.name} base {dy:+0.00;-0.00} top {dTop:+0.00;-0.00} width x{wRatio:0.00}{flag}");
                }

                // SETTLE
                var bodies = Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None).Where(r => !r.isKinematic).ToArray();
                var start = bodies.Select(r => r.position).ToArray();
                for (int s = 0; s < 100; s++) Physics.Simulate(0.02f);
                for (int k = 0; k < bodies.Length; k++)
                {
                    float moved = Vector3.Distance(start[k], bodies[k].position);
                    if (moved > 0.05f) Debug.Log($"[Audit] L{i} SETTLE {Path(bodies[k].transform)} moved {moved:0.00} m to y={bodies[k].position.y:0.00}");
                }
                Debug.Log($"[Audit] L{i} done ({cols.Length} colliders, {bodies.Length} loose bodies)");
            }
            Physics.simulationMode = old;
        }

        /// <summary>Debug: in the level given by CS_LEVEL, breaks CS_BREAK (comma list) and logs CS_TRACK's path for 5 s.</summary>
        public static void DebugRoll()
        {
            int lvl = int.Parse(System.Environment.GetEnvironmentVariable("CS_LEVEL") ?? "8");
            EditorSceneManager.OpenScene($"Assets/ChainStrike/Scenes/Level_{lvl:00}.unity");
            var old = Physics.simulationMode;
            Physics.simulationMode = SimulationMode.Script;
            for (int k = 0; k < 30; k++) Physics.Simulate(0.02f);
            foreach (var n in (System.Environment.GetEnvironmentVariable("CS_BREAK") ?? "").Split(','))
            {
                var go = GameObject.Find(n);
                if (go == null) { Debug.Log("[Roll] missing " + n); continue; }
                foreach (var c in go.GetComponentsInChildren<Collider>()) c.enabled = false;
                Debug.Log("[Roll] removed " + n);
            }
            var t = GameObject.Find(System.Environment.GetEnvironmentVariable("CS_TRACK") ?? "Yakit Varili");
            var rb = t.GetComponent<Rigidbody>();
            rb.isKinematic = false;
            for (int k = 0; k < 250; k++)
            {
                Physics.Simulate(0.02f);
                if (k % 10 == 0) Debug.Log($"[Roll] t={k * 0.02f:0.00} pos={rb.position} v={rb.linearVelocity.magnitude:0.00} kin={rb.isKinematic}");
            }
            Physics.simulationMode = old;
        }

        /// <summary>Level 4 with the pistol turned towards two off-centre points (red line = shot path).</summary>
        public static void RenderPointing()
        {
            var cat = AssetDatabase.LoadAssetAtPath<WeaponCatalog>(AssetSetup.CatalogPath);
            var idle = AssetDatabase.LoadAllAssetsAtPath("Assets/Infima Games/Low Poly Shooter Pack - Free Sample/Art/Animations/Character/Handguns/A_FP_PCH_Handgun_Idle_Pose.fbx")
                .OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview__"));
            var loadout = new WeaponLoadout { pistol = 2, optic = 0, muzzle = -1, accessory = -1, color = 0 };
            var views = new[] { new Vector2(0.2f, 0.75f), new Vector2(0.85f, 0.2f), new Vector2(0.5f, 0.5f) };
            for (int v = 0; v < views.Length; v++)
            {
                EditorSceneManager.OpenScene("Assets/ChainStrike/Scenes/Level_04.unity");
                var cam = Camera.main;
                var fpw = Object.FindAnyObjectByType<FirstPersonWeapon>();
                var viewCam = FirstPersonWeapon.CreateViewModelCamera(cam, fpw.viewModelFov);
                var (arms, weapon) = FirstPersonWeapon.Assemble(cat, loadout, cam.transform, fpw.rigOffset, fpw.gripOffset, idle);
                arms.transform.localPosition = fpw.rigOffset;
                var ray = cam.ViewportPointToRay(new Vector3(views[v].x, views[v].y, 0f));
                Vector3 point = Physics.Raycast(ray, out var hit, 100f) ? hit.point : ray.GetPoint(30f);
                var pivot = FirstPersonWeapon.PivotFromRig(arms.transform, weapon);
                var rot = FirstPersonWeapon.PointRotation(cam, viewCam, cam.transform.TransformPoint(fpw.rigOffset + pivot), point, fpw.pointTurnLimit);
                FirstPersonWeapon.Place(arms.transform, fpw.rigOffset, pivot, rot);
                Vector3 vp = viewCam.WorldToViewportPoint(weapon.muzzle.position);
                vp.z = Mathf.Max(vp.z, cam.nearClipPlane + 0.2f);
                var line = new GameObject("shot").AddComponent<LineRenderer>();
                line.positionCount = 2;
                line.SetPositions(new[] { cam.ViewportToWorldPoint(vp), point });
                line.startWidth = line.endWidth = 0.03f;
                line.sharedMaterial = new Material(Shader.Find("Unlit/Color")) { color = Color.red };
                RenderCameras($"pointing_{v}.png", cam, viewCam);
            }
        }

        public static void RenderLevels()
        {
            var cat = AssetDatabase.LoadAssetAtPath<WeaponCatalog>(AssetSetup.CatalogPath);
            var idle = AssetDatabase.LoadAllAssetsAtPath("Assets/Infima Games/Low Poly Shooter Pack - Free Sample/Art/Animations/Character/Handguns/A_FP_PCH_Handgun_Idle_Pose.fbx")
                .OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview__"));
            var loadout = new WeaponLoadout { pistol = 2, optic = 0, muzzle = -1, accessory = -1, color = 0 };
            for (int i = 1; i <= 10; i++)
            {
                EditorSceneManager.OpenScene($"Assets/ChainStrike/Scenes/Level_{i:00}.unity");
                var cam = Camera.main;
                var fpw = Object.FindAnyObjectByType<FirstPersonWeapon>();
                // CS_RIG="x,y,z" and CS_VMFOV override the scene's values (to try view-model placements quickly).
                Vector3 rig = fpw.rigOffset; float vmFov = fpw.viewModelFov;
                var envRig = System.Environment.GetEnvironmentVariable("CS_RIG");
                if (!string.IsNullOrEmpty(envRig)) { var v = envRig.Split(',').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray(); rig = new Vector3(v[0], v[1], v[2]); }
                var envFov = System.Environment.GetEnvironmentVariable("CS_VMFOV");
                if (!string.IsNullOrEmpty(envFov)) vmFov = float.Parse(envFov, System.Globalization.CultureInfo.InvariantCulture);
                var viewCam = FirstPersonWeapon.CreateViewModelCamera(cam, vmFov);
                var (arms, _) = FirstPersonWeapon.Assemble(cat, loadout, cam.transform, rig, fpw.gripOffset, idle);
                arms.transform.localPosition = rig;
                RenderCameras($"level_{i:00}.png", cam, viewCam);
            }

            EditorSceneManager.OpenScene("Assets/ChainStrike/Scenes/WeaponSelect.unity");
            var screen = Object.FindAnyObjectByType<WeaponSelectScreen>();
            var r = WeaponAssembler.Build(cat, new WeaponLoadout { pistol = 3, optic = 1, muzzle = 3, accessory = 1, color = 5 }, screen.stand);
            var b = Bounds(r.root);
            r.root.transform.localScale = Vector3.one * (screen.displayLength / Mathf.Max(b.size.x, b.size.z));
            b = Bounds(r.root);
            r.root.transform.position += screen.stand.position - b.center;
            screen.stand.rotation = Quaternion.Euler(0f, 60f, 0f);
            RenderCameras("weapon_select_3d.png", Camera.main);
        }

        // ---- helpers -----------------------------------------------------------------------------------

        public static void Light()
        {
            var l = new GameObject("Key").AddComponent<Light>();
            l.type = LightType.Directional;
            l.intensity = 1.2f;
            l.transform.rotation = Quaternion.Euler(40f, 30f, 0f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.5f, 0.5f, 0.55f);
        }

        static void Add(GameObject parent, string path)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) { Debug.LogError("[Preview] missing " + path); return; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.transform.SetParent(parent.transform, false);
        }

        public static Bounds Bounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.one);
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        /// <summary>Renders the object from the given direction, framed to its bounds, into a PNG.</summary>
        public static void Snap(GameObject target, string file, Vector3 fromDirection, Bounds b, int width = 900, int height = 600)
        {
            var camGo = new GameObject("Preview Camera");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.2f, 0.22f, 0.25f);
            cam.orthographic = true;
            cam.orthographicSize = Mathf.Max(b.size.y, b.size.magnitude * 0.45f) * 0.6f;
            cam.nearClipPlane = 0.01f;
            cam.farClipPlane = 100f;
            camGo.transform.position = b.center + fromDirection.normalized * (b.size.magnitude * 3f + 1f);
            camGo.transform.LookAt(b.center);
            RenderCamera(cam, file, width, height);
            Object.DestroyImmediate(camGo);
        }

        /// <summary>The Insurgent Lite prefabs side by side, from the front (sizes and hierarchy logged).</summary>
        public static void RenderInsurgent()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Light();
            const string dir = "Assets/ArtStore3D/Insurgent Lite(LITE)/Prefab/";
            float x = 0f;
            var all = new List<GameObject>();
            foreach (var n in new[] { "Insurgent_Lite", "Insurgent_Pose", "Ak47" })
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(dir + n + ".prefab"));
                go.transform.position = new Vector3(x, 0f, 0f);
                var b = Bounds(go);
                Debug.Log($"[Insurgent] {n} size={b.size} min={b.min} renderers={go.GetComponentsInChildren<Renderer>().Length} animator={go.GetComponentInChildren<Animator>() != null}");
                foreach (var r in go.GetComponentsInChildren<Renderer>())
                    Debug.Log($"[Insurgent]   {r.name} {r.GetType().Name} mats={string.Join(",", r.sharedMaterials.Select(m => m ? m.name + "/" + m.shader.name : "null"))}");
                x += Mathf.Max(b.size.x, 0.8f) + 0.6f;
                all.Add(go);
            }
            Bounds total = Bounds(all[0]); foreach (var g in all) total.Encapsulate(Bounds(g));
            Snap(all[0], "insurgent_front.png", new Vector3(0f, 0.15f, -1f), total, 1200, 700);
            Snap(all[0], "insurgent_side.png", new Vector3(1f, 0.15f, -0.3f), total, 1200, 700);
        }

        /// <summary>Each intro stand as the showcase camera sees it (intro_NN.png).</summary>
        public static void RenderIntro()
        {
            EditorSceneManager.OpenScene("Assets/ChainStrike/Scenes/Intro.unity");
            var show = Object.FindAnyObjectByType<IntroShowcase>();
            show.cam.aspect = 16f / 9f;
            for (int i = 0; i < show.cards.Length; i++)
            {
                var c = show.cards[i];
                Vector3 f = c.focus.position;
                show.cam.transform.position = new Vector3(f.x, c.height, f.z - c.distance);
                show.cam.transform.LookAt(f + Vector3.up * 0.3f);
                RenderCameras($"intro_{i + 1:00}.png", show.cam);
            }
        }

        /// <summary>Renders several cameras into one image, in order (e.g. world, then view model).</summary>
        public static void RenderCameras(string file, params Camera[] cams)
        {
            const int width = 1280, height = 720;
            Directory.CreateDirectory(OutDir);
            var rt = new RenderTexture(width, height, 24);
            foreach (var c in cams) { c.targetTexture = rt; c.Render(); c.targetTexture = null; }
            RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(OutDir, file), tex.EncodeToPNG());
            RenderTexture.active = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            Debug.Log("[Preview] wrote " + Path.Combine(OutDir, file));
        }

        public static void RenderCamera(Camera cam, string file, int width = 1280, int height = 720)
        {
            Directory.CreateDirectory(OutDir);
            var rt = new RenderTexture(width, height, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(OutDir, file), tex.EncodeToPNG());
            RenderTexture.active = null;
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            Debug.Log("[Preview] wrote " + Path.Combine(OutDir, file));
        }
    }
}
