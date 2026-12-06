using UnityEngine;
using UnityEngine.InputSystem;

namespace ChainStrike
{
    /// <summary>
    /// The player's view from the fixed position: Infima first-person arms holding the pistol chosen on the weapon
    /// screen, animated with the Infima handgun clips.
    ///  - Level start: the pistol is drawn and loaded (reload animation); the ammo counter fills as the magazine
    ///    goes in. Shooting is blocked until then.
    ///  - Aiming: hold the right mouse button (or toggle the on-screen NİŞAN button). The camera turns to where the
    ///    pointer was, zooms in (more with an optic) and can be panned with the mouse / a finger; shots go to the
    ///    screen centre. Releasing returns to the fixed view.
    ///  - Firing plays the fire animation, a muzzle flash and the shot sound.
    /// </summary>
    public class FirstPersonWeapon : MonoBehaviour
    {
        public WeaponCatalog catalog;
        public Camera cam;
        [Tooltip("Where the pistol's centre sits relative to the gun bone, in view space (metres).")]
        public Vector3 gripOffset = new Vector3(0f, 0.025f, 0.02f);
        [Tooltip("Rig position relative to the camera (view space).")]
        public Vector3 rigOffset = new Vector3(0.02f, -0.04f, 0.06f);
        [Tooltip("Rig position while aiming: the rig's own eye point, so the sights line up with the view.")]
        public Vector3 aimRigOffset = Vector3.zero;
        [Tooltip("Field of view of the separate camera that draws the arms and pistol (does not zoom with aiming).")]
        public float viewModelFov = 58f;
        public float aimViewModelFov = 48f;

        /// <summary>Layer the arms and pistol are drawn on by the view-model camera only.</summary>
        public const int ViewModelLayer = 30;
        /// <summary>Length the pistols are scaled to (metres); the pack's models are up to 0.37 m.</summary>
        public const float PistolLength = 0.22f;
        public float panSensitivity = 0.08f;
        [Tooltip("Without aiming, the arms turn the pistol towards the point under the pointer, up to these angles.")]
        public Vector2 pointTurnLimit = new Vector2(38f, 26f);
        public Vector2 panLimit = new Vector2(30f, 20f);

        public static FirstPersonWeapon Instance { get; private set; }
        public static bool IsAiming => Instance != null && Instance.aiming;

        /// <summary>The draw-and-load animation at level start is playing.</summary>
        public bool IntroPlaying { get; private set; }
        /// <summary>Bullets shown as loaded on the ammo counter (counts up during the intro).</summary>
        public int LoadedShown { get; private set; }

        /// <summary>
        /// Where shots start, in the world camera's space: the muzzle is drawn by the wider view-model camera, so its
        /// screen position is carried over to the world camera (otherwise tracers would start beside the pistol).
        /// </summary>
        public Vector3 MuzzlePosition
        {
            get
            {
                if (weapon == null || weapon.muzzle == null) return cam.transform.TransformPoint(0f, -0.15f, 0.4f);
                Vector3 m = weapon.muzzle.position;
                if (viewCam == null) return m;
                Vector3 v = viewCam.WorldToViewportPoint(m);
                v.z = Mathf.Max(v.z, cam.nearClipPlane + 0.2f);
                return cam.ViewportToWorldPoint(v);
            }
        }

        GameObject arms;
        Animator animator;
        WeaponAssembler.Result weapon;
        WeaponLoadout loadout;
        AudioSource audioSource;
        Light flash;
        Camera viewCam;
        Vector3 restOffset;   // arms position before pointing (lerps between hip and aim offsets)
        Vector3 pivotFromRig; // the pistol's centre relative to the arms origin: the arms turn around it

        bool aiming, aimToggle, introStarted, ammoFilled, snapToTarget;
        float baseFov, yaw, pitch, introTimeout, flashUntil, loadTick;
        Quaternion baseRot;
        int totalAmmo;

        void Awake() => Instance = this;
        void OnDestroy() { if (Instance == this) Instance = null; }

        void Start()
        {
            if (cam == null) cam = Camera.main;
            loadout = WeaponLoadout.Load().Clamped(catalog);
            Build();
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.spatialBlend = 0f;
            totalAmmo = LevelManager.Instance != null ? LevelManager.Instance.ammo : 0;
            IntroPlaying = true; // until the draw-and-load animation has run
        }

        // ---- building the view model ----------------------------------------------------------------------

        void Build()
        {
            viewCam = CreateViewModelCamera(cam, viewModelFov);
            var result = Assemble(catalog, loadout, cam.transform, rigOffset, gripOffset, null);
            arms = result.arms;
            weapon = result.weapon;
            animator = arms.GetComponent<Animator>();
            arms.AddComponent<ArmsAnimationEvents>().owner = this;
            restOffset = rigOffset;
            pivotFromRig = PivotFromRig(arms.transform, weapon);

            flash = new GameObject("Namlu Alevi").AddComponent<Light>();
            flash.transform.SetParent(weapon.muzzle, false);
            flash.type = LightType.Point;
            flash.range = 4f;
            flash.intensity = 0f;
            flash.color = new Color(1f, 0.75f, 0.35f);
            SetLayer(arms.transform, ViewModelLayer);
            if (weapon.laser != null) weapon.laser.gameObject.layer = 0; // the beam reaches into the world: world camera draws it
        }

        /// <summary>
        /// A second camera at the same spot that draws only the view-model layer on top of the world, with its own
        /// field of view and a near clip plane close enough for the arms. The world camera stops drawing that layer.
        /// </summary>
        public static Camera CreateViewModelCamera(Camera world, float fov)
        {
            world.cullingMask &= ~(1 << ViewModelLayer);
            var go = new GameObject("Silah Kamerasi");
            go.transform.SetParent(world.transform, false);
            var vc = go.AddComponent<Camera>();
            vc.clearFlags = CameraClearFlags.Depth;
            vc.cullingMask = 1 << ViewModelLayer;
            vc.depth = world.depth + 1;
            vc.fieldOfView = fov;
            vc.nearClipPlane = 0.01f;
            vc.farClipPlane = 5f;
            return vc;
        }

        public static void SetLayer(Transform t, int layer)
        {
            t.gameObject.layer = layer;
            foreach (Transform c in t) SetLayer(c, layer);
        }

        /// <summary>
        /// Creates the arms (posed with <paramref name="poseClip"/> in the editor, or the animator's idle state at
        /// runtime) and attaches the assembled pistol to the gun bone so its barrel points along the view.
        /// </summary>
        public static (GameObject arms, WeaponAssembler.Result weapon) Assemble(WeaponCatalog catalog, WeaponLoadout loadout,
            Transform view, Vector3 rigOffset, Vector3 gripOffset, AnimationClip poseClip)
        {
            var arms = Instantiate(catalog.armsPrefab, view);
            arms.name = "Kollar";
            arms.transform.localPosition = rigOffset;
            arms.transform.localRotation = Quaternion.identity;
            foreach (var r in arms.GetComponentsInChildren<Renderer>())
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = true;
            }

            var animator = arms.GetComponent<Animator>() ?? arms.AddComponent<Animator>();
            animator.runtimeAnimatorController = catalog.armsController;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.applyRootMotion = false;

            if (poseClip != null) poseClip.SampleAnimation(arms, 0f);
            else { animator.Play("Idle", 0, 0f); animator.Update(0f); }

            Transform gunBone = null;
            foreach (var t in arms.GetComponentsInChildren<Transform>())
                if (t.name == "ik_hand_gun") { gunBone = t; break; }
            if (gunBone == null) gunBone = arms.transform;

            // Build the pistol facing along the view, put its centre at the gun bone, then parent it to the bone
            // keeping that pose, so it follows the hands through every animation.
            var holder = new GameObject("tmp").transform;
            holder.SetPositionAndRotation(view.position, view.rotation);
            var weapon = WeaponAssembler.Build(catalog, loadout, holder);
            float length = LocalLength(weapon.root);
            if (length > 0.01f) weapon.root.transform.localScale = Vector3.one * (PistolLength / length);
            Vector3 centerLocal = Vector3.Scale(LocalCenter(weapon.root, weapon.root.transform), weapon.root.transform.localScale);
            weapon.root.transform.rotation = view.rotation;
            weapon.root.transform.position = gunBone.position + view.rotation * gripOffset - view.rotation * centerLocal;
            weapon.root.transform.SetParent(gunBone, true);
            if (Application.isPlaying) Destroy(holder.gameObject); else DestroyImmediate(holder.gameObject);
            SetLayer(arms.transform, ViewModelLayer);
            return (arms, weapon);
        }

        /// <summary>Length of the pistol itself along its barrel (the first child = the pistol model).</summary>
        static float LocalLength(GameObject root)
        {
            var pistol = root.transform.childCount > 0 ? root.transform.GetChild(0) : root.transform;
            float min = float.MaxValue, max = float.MinValue;
            foreach (var r in pistol.GetComponentsInChildren<Renderer>())
            {
                var b = r.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var c = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
                    float z = root.transform.InverseTransformPoint(c).z;
                    min = Mathf.Min(min, z); max = Mathf.Max(max, z);
                }
            }
            return max > min ? max - min : 0f;
        }

        static Vector3 LocalCenter(GameObject go, Transform space)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return Vector3.zero;
            var b = rs[0].bounds;
            foreach (var r in rs) if (!(r is LineRenderer)) b.Encapsulate(r.bounds);
            return space.InverseTransformPoint(b.center);
        }

        // ---- per frame ------------------------------------------------------------------------------------

        void Update()
        {
            bool story = StoryPanels.IsActive;
            if (arms.activeSelf == story) arms.SetActive(!story); // keep the arms out of the story's camera shots
            if (story) return;

            UpdateIntro();
            if (!IntroPlaying) UpdateAim();
            UpdatePointing();
            UpdateLaser();
            if (flash != null) flash.intensity = Time.time < flashUntil ? 6f : 0f;
        }

        void UpdateIntro()
        {
            if (!IntroPlaying) return;
            var lm = LevelManager.Instance;
            if (lm != null && lm.BriefingShowing) return; // load after the radio briefing

            if (!introStarted)
            {
                introStarted = true;
                baseRot = cam.transform.rotation;
                baseFov = cam.fieldOfView;
                animator.Play("Unholster", 0, 0f); // transitions into Reload on its own
                Play(catalog.unholsterSound);
                introTimeout = Time.time + 6f;
                return;
            }

            if (ammoFilled && LoadedShown < totalAmmo && Time.time >= loadTick)
            {
                LoadedShown++;
                loadTick = Time.time + 0.12f;
            }
            if ((ammoFilled && LoadedShown >= totalAmmo && animatorInIdle()) || Time.time > introTimeout)
                FinishIntro();
        }

        bool animatorInIdle() => animator.GetCurrentAnimatorStateInfo(0).IsName("Idle");

        void FinishIntro()
        {
            IntroPlaying = false;
            LoadedShown = totalAmmo;
            ammoFilled = true;
        }

        /// <summary>Ends the draw-and-load animation at once (used by the automatic test).</summary>
        public void SkipIntro()
        {
            if (!introStarted)
            {
                introStarted = true;
                baseRot = cam.transform.rotation;
                baseFov = cam.fieldOfView;
            }
            animator.Play("Idle", 0, 0f);
            FinishIntro();
        }

        // Animation events from the Infima clips (forwarded by ArmsAnimationEvents).
        public void OnAmmunitionFill()
        {
            ammoFilled = true;
            Play(catalog.reloadSound, 0.6f);
        }

        public void OnReloadEnded() { if (!ammoFilled) ammoFilled = true; }

        void UpdateAim()
        {
            var mouse = Mouse.current;
            bool wantAim = aimToggle || (mouse != null && mouse.rightButton.isPressed);
            var lm = LevelManager.Instance;
            if (lm != null && (lm.CurrentState != LevelManager.State.Playing)) wantAim = false;

            if (wantAim && !aiming)
            {
                aiming = true;
                // Turn towards the point under the pointer.
                var pointer = Pointer.current;
                Vector3 dir = pointer != null ? cam.ScreenPointToRay(pointer.position.ReadValue()).direction : cam.transform.forward;
                Vector3 local = Quaternion.Inverse(baseRot) * dir;
                yaw = Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, -panLimit.x, panLimit.x);
                pitch = Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(local.y, -1f, 1f)) * Mathf.Rad2Deg, -panLimit.y, panLimit.y);
                animator.CrossFade("Aim", 0.12f, 0);
                Play(catalog.aimSound, 0.5f);
                if (mouse != null && mouse.rightButton.isPressed) Cursor.lockState = CursorLockMode.Locked;
            }
            else if (!wantAim && aiming)
            {
                aiming = false;
                animator.CrossFade("Idle", 0.12f, 0);
                Cursor.lockState = CursorLockMode.None;
            }

            if (aiming)
            {
                Vector2 delta = mouse != null && Cursor.lockState == CursorLockMode.Locked ? mouse.delta.ReadValue() : Vector2.zero;
                var touch = Touchscreen.current;
                if (touch != null && touch.primaryTouch.press.isPressed && !IsOverAimButton(touch.primaryTouch.position.ReadValue()))
                    delta += touch.primaryTouch.delta.ReadValue() * 0.5f;
                yaw = Mathf.Clamp(yaw + delta.x * panSensitivity, -panLimit.x, panLimit.x);
                pitch = Mathf.Clamp(pitch - delta.y * panSensitivity, -panLimit.y, panLimit.y);
            }

            float targetFov = aiming ? catalog.AimFov(loadout.optic) : baseFov;
            if (viewCam != null) viewCam.fieldOfView = Mathf.Lerp(viewCam.fieldOfView, aiming ? aimViewModelFov : viewModelFov, 1f - Mathf.Exp(-12f * Time.deltaTime));
            restOffset = Vector3.Lerp(restOffset, aiming ? aimRigOffset : rigOffset, 1f - Mathf.Exp(-12f * Time.deltaTime));
            Quaternion targetRot = aiming ? baseRot * Quaternion.Euler(pitch, yaw, 0f) : baseRot;
            float k = 1f - Mathf.Exp(-12f * Time.deltaTime);
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, targetFov, k);
            cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation, targetRot, k);
        }

        /// <summary>
        /// Turns the arms (and with them the pistol) so the barrel points at the spot under the pointer, within
        /// <see cref="pointTurnLimit"/>. While aiming down the sights the arms stay straight (the camera turns instead).
        /// A shot snaps the barrel onto its target so the tracer leaves the muzzle in the right direction.
        /// </summary>
        void UpdatePointing()
        {
            Quaternion target = Quaternion.identity;
            if (!aiming && !IntroPlaying && !StoryPanels.IsActive)
            {
                Ray ray = AimRay();
                Vector3 point = Physics.Raycast(ray, out var hit, 100f, ~0, QueryTriggerInteraction.Ignore) ? hit.point : ray.GetPoint(30f);
                target = PointRotation(cam, viewCam, cam.transform.TransformPoint(restOffset + pivotFromRig), point, pointTurnLimit);
            }
            float k = snapToTarget ? 1f : 1f - Mathf.Exp(-14f * Time.deltaTime);
            Quaternion rot = Quaternion.Slerp(arms.transform.localRotation, target, k);
            Place(arms.transform, restOffset, pivotFromRig, rot);
            snapToTarget = false;
        }

        /// <summary>Points the barrel at <paramref name="worldPoint"/> right away (before a shot leaves the muzzle).</summary>
        public void PointAt(Vector3 worldPoint)
        {
            if (aiming || arms == null) return;
            var rot = PointRotation(cam, viewCam, cam.transform.TransformPoint(restOffset + pivotFromRig), worldPoint, pointTurnLimit);
            Place(arms.transform, restOffset, pivotFromRig, rot);
            snapToTarget = true;
        }

        /// <summary>The pistol's centre relative to the arms origin, in the camera's axes (arms must be at rest).</summary>
        public static Vector3 PivotFromRig(Transform arms, WeaponAssembler.Result weapon)
        {
            var rs = weapon.root.GetComponentsInChildren<Renderer>();
            Vector3 c = weapon.root.transform.position;
            if (rs.Length > 0)
            {
                Bounds b = rs[0].bounds;
                foreach (var r in rs) if (!(r is LineRenderer)) b.Encapsulate(r.bounds);
                c = b.center;
            }
            return arms.parent.InverseTransformPoint(c) - arms.localPosition;
        }

        /// <summary>Turns the arms by <paramref name="rot"/> around the pistol, so the pistol stays where it is on screen.</summary>
        public static void Place(Transform arms, Vector3 restOffset, Vector3 pivotFromRig, Quaternion rot)
        {
            arms.localRotation = rot;
            arms.localPosition = restOffset + pivotFromRig - rot * pivotFromRig;
        }

        /// <summary>
        /// Local rotation (relative to the camera) that turns the barrel at <paramref name="pivot"/> towards
        /// <paramref name="point"/>, clamped. The arms are drawn by the wider view-model camera, so the barrel is aimed
        /// at the spot where the target appears on screen.
        /// </summary>
        public static Quaternion PointRotation(Camera cam, Camera viewCam, Vector3 pivot, Vector3 point, Vector2 limit)
        {
            if (viewCam != null)
            {
                Vector3 v = cam.WorldToViewportPoint(point);
                if (v.z > 0.05f) point = viewCam.ViewportToWorldPoint(v);
            }
            Vector3 local = Quaternion.Inverse(cam.transform.rotation) * (point - pivot);
            float yawAngle = Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, -limit.x, limit.x);
            float pitchAngle = Mathf.Clamp(-Mathf.Atan2(local.y, new Vector2(local.x, local.z).magnitude) * Mathf.Rad2Deg, -limit.y, limit.y);
            return Quaternion.Euler(pitchAngle, yawAngle, 0f);
        }

        void UpdateLaser()
        {
            if (weapon?.laser == null) return;
            var from = weapon.laser.transform.position;
            Ray ray = AimRay();
            Vector3 to = Physics.Raycast(ray, out var hit, 100f, ~0, QueryTriggerInteraction.Ignore) ? hit.point : ray.GetPoint(60f);
            weapon.laser.SetPosition(0, from);
            weapon.laser.SetPosition(1, to);
            weapon.laser.enabled = !IntroPlaying;
        }

        /// <summary>The ray a shot would take right now: the screen centre while aiming, else the pointer.</summary>
        public Ray AimRay()
        {
            if (aiming) return cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            var pointer = Pointer.current;
            return pointer != null ? cam.ScreenPointToRay(pointer.position.ReadValue()) : cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        }

        /// <summary>Called by the ShotController after a bullet is fired.</summary>
        public void OnFired()
        {
            animator.CrossFade(aiming ? "AimFire" : "Fire", 0.02f, 0, 0f);
            Play(loadout.muzzle >= 2 ? catalog.fireSound : catalog.fireSound, loadout.muzzle >= 2 ? 0.35f : 0.9f); // suppressors are quieter
            flashUntil = Time.time + 0.05f;
            if (aiming) pitch -= 0.6f; // small kick
        }

        void Play(AudioClip clip, float volume = 0.8f)
        {
            if (clip != null && audioSource != null) audioSource.PlayOneShot(clip, volume);
        }

        // ---- on-screen aim button and crosshair -----------------------------------------------------------

        static Rect AimButtonRect(float s) => new Rect(Screen.width - 260 * s, Screen.height - 190 * s, 220 * s, 150 * s);

        /// <summary>True if a screen position (bottom-left origin) is over the aim button.</summary>
        public static bool IsOverAimButton(Vector2 screenPos)
        {
            float s = Screen.height / 1080f;
            return AimButtonRect(s).Contains(new Vector2(screenPos.x, Screen.height - screenPos.y));
        }

        GUIStyle aimStyle;

        void OnGUI()
        {
            if (StoryPanels.IsActive || IntroPlaying) return;
            var lm = LevelManager.Instance;
            if (lm != null && lm.CurrentState != LevelManager.State.Playing) return;
            float s = Screen.height / 1080f;

            aimStyle ??= new GUIStyle(GUI.skin.button) { fontStyle = FontStyle.Bold };
            aimStyle.fontSize = Mathf.RoundToInt(36 * s);
            if (GUI.Button(AimButtonRect(s), aimToggle ? "NİŞANI\nBIRAK" : "NİŞAN", aimStyle)) aimToggle = !aimToggle;

            // Crosshair: at the screen centre while aiming, at the pointer otherwise.
            Vector2 c;
            if (aiming) c = new Vector2(Screen.width / 2f, Screen.height / 2f);
            else
            {
                var pointer = Pointer.current;
                if (pointer == null) return;
                var p = pointer.position.ReadValue();
                c = new Vector2(p.x, Screen.height - p.y);
            }
            float len = (aiming ? 18f : 12f) * s, gap = (aiming ? 6f : 5f) * s, w = 3f * s;
            var color = aiming && loadout.optic >= 0 ? new Color(1f, 0.2f, 0.2f) : Color.white;
            var old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(new Rect(c.x - gap - len, c.y - w / 2f, len, w), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(c.x + gap, c.y - w / 2f, len, w), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(c.x - w / 2f, c.y - gap - len, w, len), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(c.x - w / 2f, c.y + gap, w, len), Texture2D.whiteTexture);
            if (aiming && loadout.optic >= 0) GUI.DrawTexture(new Rect(c.x - 3 * s, c.y - 3 * s, 6 * s, 6 * s), Texture2D.whiteTexture);
            GUI.color = old;
        }
    }

    /// <summary>Receives the animation events baked into the Infima handgun clips.</summary>
    public class ArmsAnimationEvents : MonoBehaviour
    {
        public FirstPersonWeapon owner;
        public void OnAmmunitionFill() => owner?.OnAmmunitionFill();
        public void OnAnimationEndedReload() => owner?.OnReloadEnded();
        public void OnEjectCasing() { }
        public void OnSlideBack() { }
        public void OnAnimationEndedHolster() { }
        public void OnAnimationEndedInspect() { }
    }
}
