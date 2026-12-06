using System.Collections.Generic;
using UnityEngine;

namespace ChainStrike
{
    /// <summary>
    /// One blast: everything whose collider reaches into the radius is affected once.
    /// Red/blue dummies are destroyed, fragile floors break, ropes snap, other barrels go off after a short
    /// delay, and loose rigidbodies are pushed away (stronger near the centre).
    /// </summary>
    public static class Explosion
    {
        public const float TriggerDelay = 0.2f;

        public static void Detonate(Vector3 center, float radius, float push, GameObject source)
        {
            SpawnFlash(center, radius);
            Sfx.Explosion(center);

            var handled = new HashSet<Object>();
            foreach (var col in Physics.OverlapSphere(center, radius, ~0, QueryTriggerInteraction.Ignore))
            {
                if (source != null && col.transform.IsChildOf(source.transform)) continue;

                var dummy = col.GetComponentInParent<TargetDummy>();
                if (dummy != null) { if (handled.Add(dummy)) dummy.Kill(); continue; }

                var floor = col.GetComponentInParent<FragileFloor>();
                if (floor != null) { if (handled.Add(floor)) floor.Break(); continue; }

                var rope = col.GetComponentInParent<BreakableRope>();
                if (rope != null) { if (handled.Add(rope)) rope.Break(); continue; }

                var barrel = col.GetComponentInParent<ExplosiveBarrel>();
                if (barrel != null && handled.Add(barrel)) barrel.Trigger(TriggerDelay);

                var body = col.attachedRigidbody;
                if (body != null && !body.isKinematic && handled.Add(body))
                {
                    Vector3 offset = body.worldCenterOfMass - center;
                    float distance = offset.magnitude;
                    Vector3 dir = distance > 0.01f ? offset / distance : Vector3.up;
                    dir = (dir + Vector3.up * 0.3f).normalized;
                    float strength = push * (1f - 0.5f * Mathf.Clamp01(distance / radius));
                    body.AddForce(dir * strength, ForceMode.VelocityChange);
                }
            }
        }

        static void SpawnFlash(Vector3 center, float radius)
        {
            var flash = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            flash.name = "Patlama";
            Object.Destroy(flash.GetComponent<Collider>());
            flash.transform.position = center;
            var renderer = flash.GetComponent<Renderer>();
            var shader = Shader.Find("Unlit/Color") ?? Shader.Find("Standard");
            renderer.material = new Material(shader) { color = new Color(1f, 0.55f, 0.1f) };
            flash.AddComponent<ExplosionFlash>().maxScale = radius * 2f;

            var light = new GameObject("Patlama Isigi").AddComponent<Light>();
            light.transform.position = center;
            light.type = LightType.Point;
            light.range = radius * 3f;
            light.intensity = 6f;
            light.color = new Color(1f, 0.6f, 0.25f);
            Object.Destroy(light.gameObject, 0.35f);
        }
    }

    /// <summary>The short-lived fireball sphere of an explosion.</summary>
    public class ExplosionFlash : MonoBehaviour
    {
        public float maxScale = 10f;
        const float Duration = 0.35f;
        float start;

        void Start() => start = Time.time;

        void Update()
        {
            float t = (Time.time - start) / Duration;
            if (t >= 1f) { Destroy(gameObject); return; }
            transform.localScale = Vector3.one * Mathf.Lerp(0.5f, maxScale, Mathf.Sqrt(t));
        }
    }
}
