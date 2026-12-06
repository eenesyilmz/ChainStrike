using UnityEngine;
using UnityEngine.InputSystem;

namespace ChainStrike
{
    /// <summary>
    /// One-tap shooting: a tap (or click) sends a ray from the fixed camera; one bullet is spent and a tracer
    /// flies from the muzzle to the hit point, where the hit is applied to whatever <see cref="IShootable"/> is there.
    /// <see cref="ShootAt"/> does the same for a world point (used by the automatic level test).
    /// </summary>
    public class ShotController : MonoBehaviour
    {
        public Camera cam;
        public Material bulletMaterial;
        [Tooltip("Where bullets start, relative to the camera (below and in front of the view).")]
        public Vector3 muzzleOffset = new Vector3(0f, -0.6f, 0.8f);
        public float cooldown = 0.5f;
        public float maxDistance = 100f;

        public const float BulletSpeed = 60f;

        float nextShot;

        void Awake()
        {
            if (cam == null) cam = Camera.main;
        }

        void Update()
        {
            var pointer = Pointer.current;
            if (pointer == null || !pointer.press.wasPressedThisFrame) return;

            Vector2 screen = pointer.position.ReadValue();
            if (IsOverUi(screen) || FirstPersonWeapon.IsOverAimButton(screen)) return;
            // While aiming down the sights the shot goes to the centre of the view.
            Fire(FirstPersonWeapon.IsAiming ? cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f)) : cam.ScreenPointToRay(screen));
        }

        /// <summary>Shoots at a world point exactly as a tap on that point would.</summary>
        public bool ShootAt(Vector3 worldPoint)
        {
            Vector3 origin = cam.transform.position;
            return Fire(new Ray(origin, (worldPoint - origin).normalized));
        }

        /// <summary>Seconds a bullet needs to reach the given point.</summary>
        public float TravelTime(Vector3 worldPoint) =>
            Vector3.Distance(cam.transform.TransformPoint(muzzleOffset), worldPoint) / BulletSpeed;

        bool Fire(Ray ray)
        {
            var lm = LevelManager.Instance;
            if (lm == null || !lm.CanShoot || Time.time < nextShot) return false;

            nextShot = Time.time + cooldown;
            lm.ReportShot();
            var fpw = FirstPersonWeapon.Instance;
            bool hasHit = RaycastIgnoringDebris(ray, out RaycastHit hit);
            // Turn the pistol onto the target first, so the bullet leaves the muzzle towards it.
            fpw?.PointAt(hasHit ? hit.point : ray.GetPoint(maxDistance * 0.5f));
            Vector3 muzzle = fpw != null ? fpw.MuzzlePosition : cam.transform.TransformPoint(muzzleOffset);
            fpw?.OnFired();

            if (hasHit)
            {
                var shootable = hit.collider.GetComponentInParent<IShootable>();
                Vector3 point = hit.point, dir = ray.direction;
                Tracer.Fire(muzzle, point, bulletMaterial, () => shootable?.OnShot(point, dir));
            }
            else
            {
                Tracer.Fire(muzzle, ray.GetPoint(maxDistance * 0.5f), bulletMaterial, null);
            }
            return true;
        }

        // Flying shards, chain links and banknotes are cosmetic: bullets pass through them.
        bool RaycastIgnoringDebris(Ray ray, out RaycastHit hit)
        {
            var hits = Physics.RaycastAll(ray, maxDistance, ~0, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var h in hits)
            {
                if (h.collider.GetComponentInParent<Debris>() != null) continue;
                hit = h;
                return true;
            }
            hit = default;
            return false;
        }

        // The Menu and Restart buttons in the top-right corner must not also fire a shot.
        static bool IsOverUi(Vector2 screen)
        {
            float s = Screen.height / 1080f;
            return screen.x > Screen.width - 460 * s && screen.y > Screen.height - 110 * s;
        }
    }
}
