using UnityEngine;

namespace ChainStrike
{
    /// <summary>
    /// A rope or chain that holds a payload. One hit breaks it: the chain disappears and the payload's
    /// Rigidbody is handed to gravity.
    /// </summary>
    public class BreakableRope : MonoBehaviour, IShootable
    {
        [Tooltip("The heavy object hanging from this rope. Kept kinematic until the rope breaks.")]
        public Rigidbody payload;

        bool broken;

        void Awake()
        {
            if (payload != null && payload.GetComponent<IReleasable>() == null) payload.isKinematic = true;
        }

        public void OnShot(Vector3 point, Vector3 direction) => Break();

        public void Break()
        {
            if (broken) return;
            broken = true;
            Sfx.ChainSnap(transform.position);

            if (payload != null)
            {
                var releasable = payload.GetComponent<IReleasable>();
                if (releasable != null) releasable.Release(); // e.g. a pendulum keeps its swing speed
                else
                {
                    payload.isKinematic = false;
                    payload.WakeUp();
                }
            }

            SpawnLinks();
            Destroy(gameObject);
        }

        // A few loose links tumble down where the chain was, so the break reads clearly.
        void SpawnLinks()
        {
            var renderer = GetComponentInChildren<Renderer>();
            if (renderer == null) return;
            var bounds = renderer.bounds;
            for (int i = 0; i < 4; i++)
            {
                var link = GameObject.CreatePrimitive(PrimitiveType.Cube);
                link.name = "Zincir halkasi";
                link.transform.position = Vector3.Lerp(bounds.min, bounds.max, (i + 0.5f) / 4f);
                link.transform.localScale = new Vector3(0.06f, 0.12f, 0.03f);
                link.transform.rotation = Random.rotation;
                link.GetComponent<Renderer>().sharedMaterial = renderer.sharedMaterial;
                link.AddComponent<Debris>();
                var body = link.AddComponent<Rigidbody>();
                body.mass = 0.2f;
                body.linearVelocity = Random.insideUnitSphere * 1.5f;
                Destroy(link, 4f);
            }
        }
    }
}
