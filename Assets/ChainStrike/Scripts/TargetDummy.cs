using UnityEngine;

namespace ChainStrike
{
    /// <summary>
    /// A red guard dummy (or a blue civilian when <see cref="isCivilian"/> is set). A physics body, so it falls when
    /// the floor under it breaks. Bullets do nothing to it (armour). It is destroyed when:
    /// a moving object hits it at <see cref="crushSpeed"/> or more, it lands on the world at <see cref="fallKillSpeed"/>
    /// or more (a fall of about 1.3 m), it is caught in an explosion (<see cref="Kill"/>), or it falls below
    /// <see cref="killHeight"/>.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class TargetDummy : MonoBehaviour, IShootable
    {
        public bool isCivilian;
        public float crushSpeed = 3f;
        public float fallKillSpeed = 5f;
        public float killHeight = -2f;

        public bool IsDead { get; private set; }

        void Update()
        {
            if (!IsDead && transform.position.y < killHeight) Kill();
        }

        void OnCollisionEnter(Collision collision)
        {
            if (IsDead) return;
            float speed = collision.relativeVelocity.magnitude;
            var other = collision.rigidbody;

            if (other == null || other.isKinematic)
            {
                // Landing on the floor, a wall or a platform after a fall.
                if (speed >= fallKillSpeed) Kill();
                return;
            }

            if (other.GetComponent<TargetDummy>() != null) return; // dummies do not crush each other
            if (other.GetComponent<Debris>() != null) return;      // nor do cosmetic shards and links
            if (speed >= crushSpeed) Kill();
        }

        public void OnShot(Vector3 point, Vector3 direction)
        {
            Sfx.BulletImpact(point); // the bullet bounces off the armour
            LevelManager.Instance?.ReportIneffectiveShot(point);
        }

        public void Kill()
        {
            if (IsDead) return;
            IsDead = true;
            Sfx.HeavyImpact(transform.position + Vector3.up * 0.9f);
            Shatter();
            LevelManager.Instance?.ReportDummyDestroyed(this);
            gameObject.SetActive(false);
        }

        void Shatter()
        {
            var renderer = GetComponentInChildren<Renderer>();
            var material = renderer != null ? renderer.sharedMaterial : null;
            var center = transform.position + Vector3.up * 0.9f;
            for (int i = 0; i < 10; i++)
            {
                var piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
                piece.name = "Maket parcasi";
                piece.transform.position = center + Random.insideUnitSphere * 0.4f;
                piece.transform.rotation = Random.rotation;
                piece.transform.localScale = Vector3.one * Random.Range(0.12f, 0.25f);
                if (material != null) piece.GetComponent<Renderer>().sharedMaterial = material;
                piece.AddComponent<Debris>();
                var body = piece.AddComponent<Rigidbody>();
                body.mass = 0.5f;
                body.linearVelocity = (Random.insideUnitSphere + Vector3.up) * 3f;
                Destroy(piece, 3f);
            }
        }
    }
}
