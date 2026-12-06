using System;
using UnityEngine;

namespace ChainStrike
{
    /// <summary>
    /// The visible bullet. The hit is decided by a raycast at the moment of the tap; the tracer only flies
    /// to that point and applies the hit when it arrives, so thin targets such as chains are easy to hit on mobile.
    /// </summary>
    public class Tracer : MonoBehaviour
    {
        const float Speed = ShotController.BulletSpeed;

        Vector3 target;
        Action onArrive;

        public static void Fire(Vector3 from, Vector3 to, Material material, Action onArrive)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Mermi";
            Destroy(go.GetComponent<Collider>());
            go.transform.position = from;
            go.transform.localScale = Vector3.one * 0.08f;
            go.GetComponent<Renderer>().sharedMaterial = material;

            var trail = go.AddComponent<TrailRenderer>();
            trail.time = 0.12f;
            trail.startWidth = 0.06f;
            trail.endWidth = 0f;
            trail.sharedMaterial = material;

            var tracer = go.AddComponent<Tracer>();
            tracer.target = to;
            tracer.onArrive = onArrive;
        }

        void Update()
        {
            transform.position = Vector3.MoveTowards(transform.position, target, Speed * Time.deltaTime);
            if ((transform.position - target).sqrMagnitude > 0.0001f) return;

            onArrive?.Invoke();
            onArrive = null;
            Destroy(gameObject, 0.15f); // let the trail fade out
            enabled = false;
        }
    }
}
