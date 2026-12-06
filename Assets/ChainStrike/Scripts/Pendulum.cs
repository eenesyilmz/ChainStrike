using UnityEngine;

namespace ChainStrike
{
    /// <summary>Something a rope holds that wants to handle its own release (e.g. keep its swing speed).</summary>
    public interface IReleasable
    {
        void Release();
    }

    /// <summary>
    /// A weight swinging on a rope in the X-Y plane, driven by script so the swing is identical every time
    /// (angle = amplitude * sin(2πt / period)). The rope's <see cref="BreakableRope"/> releases it; the weight then
    /// flies off with exactly the speed it had at that moment.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Pendulum : MonoBehaviour, IReleasable
    {
        public Vector3 pivot;
        public float length = 5f;
        [Tooltip("Swing amplitude in degrees either side of straight down.")]
        public float amplitude = 45f;
        public float period = 2.5f;
        [Tooltip("The visible rope; stretched from the pivot to the weight every frame.")]
        public Transform rope;

        Rigidbody body;
        bool released;
        float startTime;

        public bool Released => released;

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            body.isKinematic = true;
            startTime = Time.time;
            Apply(0f);
        }

        float Angle(float t) => amplitude * Mathf.Deg2Rad * Mathf.Sin(2f * Mathf.PI * t / period);
        float AngularSpeed(float t) => amplitude * Mathf.Deg2Rad * (2f * Mathf.PI / period) * Mathf.Cos(2f * Mathf.PI * t / period);

        Vector3 PositionAt(float t)
        {
            float a = Angle(t);
            return pivot + new Vector3(Mathf.Sin(a), -Mathf.Cos(a), 0f) * length;
        }

        Vector3 VelocityAt(float t)
        {
            float a = Angle(t), w = AngularSpeed(t);
            return new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * (length * w);
        }

        void FixedUpdate()
        {
            if (released) return;
            Apply(Time.time - startTime);
        }

        void Apply(float t)
        {
            var p = PositionAt(t);
            if (body.isKinematic && Application.isPlaying) body.MovePosition(p);
            else transform.position = p;
            UpdateRope(p);
        }

        void Update()
        {
            if (!released) UpdateRope(transform.position);
        }

        void UpdateRope(Vector3 weight)
        {
            if (rope == null) return;
            Vector3 mid = (pivot + weight) / 2f;
            Vector3 dir = pivot - weight;
            rope.position = mid;
            rope.up = dir.normalized;
            var s = rope.localScale;
            rope.localScale = new Vector3(s.x, dir.magnitude / 2f, s.z); // cylinder height = 2 * scale.y
        }

        public void Release()
        {
            if (released) return;
            released = true;
            float t = Time.time - startTime;
            body.isKinematic = false;
            body.linearVelocity = VelocityAt(t);
            body.WakeUp();
        }

        /// <summary>Seconds until the weight next passes the lowest point while moving in the given X direction.</summary>
        public float SecondsUntilBottom(int directionX)
        {
            // Lowest point at t = k * period / 2; moving +X when cos(...) > 0 (k even), -X when k odd.
            float t = Time.time - startTime;
            float half = period / 2f;
            int k = Mathf.CeilToInt(t / half);
            for (int i = 0; i < 4; i++, k++)
            {
                bool movingPositive = k % 2 == 0;
                if ((directionX > 0) == movingPositive && k * half >= t) return k * half - t;
            }
            return period;
        }
    }
}
