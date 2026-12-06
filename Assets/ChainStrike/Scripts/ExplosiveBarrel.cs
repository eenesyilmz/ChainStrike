using UnityEngine;

namespace ChainStrike
{
    /// <summary>
    /// An explosive barrel (or sea mine). Goes off when shot, when caught in another explosion (after a short
    /// delay), or — if <see cref="explodeOnImpact"/> — when it hits something hard after being set free
    /// (a hanging barrel landing, a rolling mine reaching the dummies).
    /// </summary>
    public class ExplosiveBarrel : MonoBehaviour, IShootable
    {
        public float radius = 5f;
        public float push = 8f;

        [Header("Impact (hanging barrels, rolling mines)")]
        public bool explodeOnImpact;
        [Tooltip("Hitting a dummy, a barrel, a vault or a moving object at this speed sets it off.")]
        public float impactSpeed = 2f;
        [Tooltip("Hitting the static world (floor, walls) at this speed sets it off; lower bumps such as rolling do not.")]
        public float hardImpactSpeed = 6f;

        bool triggered;
        string cause = "zincirleme";

        public void OnShot(Vector3 point, Vector3 direction)
        {
            cause = "mermi";
            Trigger(0f);
        }

        public void Trigger(float delay)
        {
            if (triggered) return;
            triggered = true;
            if (delay <= 0f) Explode();
            else Invoke(nameof(Explode), delay);
        }

        [Tooltip("A heavy moving object (at least this mass) smashing into the barrel sets it off, even on the ground.")]
        public float heavyHitMass = 20f;
        public float heavyHitSpeed = 3f;

        void OnCollisionEnter(Collision collision)
        {
            if (triggered) return;
            // Cosmetic pieces (chain links, shards, banknotes) never set a barrel off.
            if (collision.collider.GetComponentInParent<Debris>() != null) return;

            // Any barrel: a heavy rolling ball or falling block smashing into it.
            var hitter = collision.rigidbody;
            if (hitter != null && !hitter.isKinematic && hitter.mass >= heavyHitMass && hitter.GetComponent<Debris>() == null
                && hitter.GetComponent<TargetDummy>() == null && collision.relativeVelocity.magnitude >= heavyHitSpeed)
            {
                cause = $"agir-carpma {collision.collider.name} v={collision.relativeVelocity.magnitude:F1}";
                Trigger(0f);
                return;
            }

            if (!explodeOnImpact) return;
            var self = GetComponent<Rigidbody>();
            if (self == null || self.isKinematic) return; // still hanging / not released

            float speed = collision.relativeVelocity.magnitude;
            var other = collision.rigidbody;
            bool special = collision.collider.GetComponentInParent<TargetDummy>() != null
                           || collision.collider.GetComponentInParent<ExplosiveBarrel>() != null
                           || collision.collider.GetComponentInParent<BonusVault>() != null
                           || (other != null && !other.isKinematic && other.GetComponent<Debris>() == null);

            if ((special && speed >= impactSpeed) || speed >= hardImpactSpeed)
            {
                cause = $"carpma {collision.collider.name} v={speed:F1} ozel={special}";
                Trigger(0f);
            }
        }

        void Explode()
        {
            var center = GetComponentInChildren<Renderer>() is Renderer r ? r.bounds.center : transform.position;
            Debug.Log($"[Explosion] {name} at {center} r={radius} neden={cause}");
            gameObject.SetActive(false);
            Explosion.Detonate(center, radius, push, gameObject);
            Destroy(gameObject);
        }
    }
}
