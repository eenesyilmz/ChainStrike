using UnityEngine;

namespace ChainStrike
{
    /// <summary>
    /// A platform shuttling between <see cref="pointA"/> and <see cref="pointB"/> at a constant speed, waiting at
    /// each end. Kinematic, so what rides or rolls over it is carried properly.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class MovingPlatform : MonoBehaviour
    {
        public Vector3 pointA;
        public Vector3 pointB;
        public float speed = 1.5f;
        public float waitAtEnds = 1f;

        Rigidbody body;
        float startTime;

        float Travel => Vector3.Distance(pointA, pointB) / speed;
        float Cycle => 2f * (Travel + waitAtEnds);

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            body.isKinematic = true;
            startTime = Time.time;
            transform.position = pointA;
        }

        // Cycle: wait at A, travel A->B, wait at B, travel B->A.
        Vector3 PositionAt(float t)
        {
            t %= Cycle;
            if (t < waitAtEnds) return pointA;
            t -= waitAtEnds;
            if (t < Travel) return Vector3.Lerp(pointA, pointB, t / Travel);
            t -= Travel;
            if (t < waitAtEnds) return pointB;
            t -= waitAtEnds;
            return Vector3.Lerp(pointB, pointA, t / Travel);
        }

        float lastPhase = -1f;

        void FixedUpdate()
        {
            float elapsed = Time.time - startTime;
            body.MovePosition(PositionAt(elapsed));
            // A soft mechanical click each time the platform reaches an end.
            float phase = elapsed % Cycle, arriveB = waitAtEnds + Travel;
            if (lastPhase >= 0f && ((lastPhase < arriveB && phase >= arriveB) || phase < lastPhase)) Sfx.PlatformClick(body.position);
            lastPhase = phase;
        }

        /// <summary>Seconds until the platform is next in the middle of its wait at point A.</summary>
        public float SecondsUntilCenteredAtA()
        {
            float t = (Time.time - startTime) % Cycle;
            float center = waitAtEnds / 2f;
            float d = center - t;
            if (d < 0f) d += Cycle;
            return d;
        }
    }
}
