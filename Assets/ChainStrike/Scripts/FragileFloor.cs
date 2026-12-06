using UnityEngine;

namespace ChainStrike
{
    /// <summary>
    /// Glass (1 hit) or wooden (2 hits, cracks on the first) floor. Breaks when shot enough times, when caught in
    /// an explosion, or when something heavy slams into it. Whatever stood on it falls.
    /// </summary>
    public class FragileFloor : MonoBehaviour, IShootable
    {
        public enum Kind { Glass, Wood }

        public Kind kind = Kind.Glass;
        [Tooltip("A moving object hitting the floor at this speed breaks it too.")]
        public float impactBreakSpeed = 4f;

        int hits;
        bool broken;

        int HitsToBreak => kind == Kind.Glass ? 1 : 2;

        public void OnShot(Vector3 point, Vector3 direction)
        {
            if (broken) return;
            hits++;
            if (hits >= HitsToBreak) Break();
            else { ShowCrack(); Sfx.WoodCrack(point); }
        }

        void OnCollisionEnter(Collision collision)
        {
            if (broken || collision.rigidbody == null) return;
            if (collision.rigidbody.GetComponent<Debris>() != null) return;
            if (collision.rigidbody.GetComponent<TargetDummy>() != null) return; // a dummy landing on it does not
            if (collision.relativeVelocity.magnitude >= impactBreakSpeed) Break();
        }

        void ShowCrack()
        {
            foreach (var r in GetComponentsInChildren<Renderer>())
                r.material.color = r.material.color * 0.6f; // darker = cracked
        }

        public void Break()
        {
            if (broken) return;
            broken = true;
            if (kind == Kind.Glass) Sfx.GlassBreak(transform.position); else Sfx.WoodCrack(transform.position);

            var renderer = GetComponentInChildren<Renderer>();
            var bounds = renderer != null ? renderer.bounds : new Bounds(transform.position, Vector3.one);
            var material = renderer != null ? renderer.sharedMaterial : null;

            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
            foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = false;

            // Wake whatever rests on top so it starts falling at once.
            var above = new Vector3(bounds.size.x / 2f, 1f, bounds.size.z / 2f);
            foreach (var col in Physics.OverlapBox(bounds.center + Vector3.up, above))
                if (col.attachedRigidbody != null) col.attachedRigidbody.WakeUp();

            SpawnShards(bounds, material);
            Destroy(gameObject, 0.1f);
        }

        void SpawnShards(Bounds bounds, Material material)
        {
            int count = kind == Kind.Glass ? 14 : 8;
            for (int i = 0; i < count; i++)
            {
                var shard = GameObject.CreatePrimitive(PrimitiveType.Cube);
                shard.name = kind == Kind.Glass ? "Cam parcasi" : "Tahta parcasi";
                shard.transform.position = new Vector3(
                    Random.Range(bounds.min.x, bounds.max.x), bounds.center.y, Random.Range(bounds.min.z, bounds.max.z));
                shard.transform.rotation = Random.rotation;
                shard.transform.localScale = kind == Kind.Glass
                    ? new Vector3(Random.Range(0.2f, 0.5f), 0.04f, Random.Range(0.2f, 0.5f))
                    : new Vector3(Random.Range(0.6f, 1.2f), 0.15f, 0.25f);
                if (material != null) shard.GetComponent<Renderer>().sharedMaterial = material;
                shard.AddComponent<Debris>();
                var body = shard.AddComponent<Rigidbody>();
                body.mass = 0.5f;
                body.linearVelocity = Random.insideUnitSphere * 1.5f;
                Destroy(shard, 4f);
            }
        }
    }
}
