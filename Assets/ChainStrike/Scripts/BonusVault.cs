using UnityEngine;

namespace ChainStrike
{
    /// <summary>
    /// The gang's cash chest. Only opens as part of a chain reaction: something falling, rolling or thrown
    /// by a blast must hit it. Bullets do nothing. Opening it spills banknotes and earns the bonus star.
    /// </summary>
    public class BonusVault : MonoBehaviour, IShootable
    {
        public float openSpeed = 2f;
        public GameObject[] banknotePrefabs;

        bool opened;

        public bool Opened => opened;

        public void OnShot(Vector3 point, Vector3 direction) => Sfx.BulletImpact(point);

        void OnCollisionEnter(Collision collision)
        {
            if (opened || collision.rigidbody == null || collision.rigidbody.isKinematic) return;
            if (collision.rigidbody.GetComponent<Debris>() != null) return;
            if (collision.relativeVelocity.magnitude >= openSpeed) Open();
        }

        public void Open()
        {
            if (opened) return;
            opened = true;
            Sfx.VaultOpen(transform.position);
            SpillBanknotes();
            LevelManager.Instance?.ReportBonusOpened();
        }

        void SpillBanknotes()
        {
            var renderer = GetComponentInChildren<Renderer>();
            Vector3 top = renderer != null ? new Vector3(renderer.bounds.center.x, renderer.bounds.max.y, renderer.bounds.center.z) : transform.position;
            for (int i = 0; i < 18; i++)
            {
                GameObject note;
                if (banknotePrefabs != null && banknotePrefabs.Length > 0 && banknotePrefabs[i % banknotePrefabs.Length] != null)
                    note = Instantiate(banknotePrefabs[i % banknotePrefabs.Length]);
                else
                {
                    note = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    note.transform.localScale = new Vector3(0.3f, 0.01f, 0.15f);
                    note.GetComponent<Renderer>().material.color = new Color(0.3f, 0.75f, 0.35f);
                }
                note.name = "Banknot";
                foreach (var c in note.GetComponentsInChildren<Collider>()) Destroy(c);
                note.AddComponent<BoxCollider>().size = Vector3.one;
                note.transform.position = top + Random.insideUnitSphere * 0.3f + Vector3.up * 0.3f;
                note.transform.rotation = Random.rotation;
                note.AddComponent<Debris>();
                var body = note.AddComponent<Rigidbody>();
                body.mass = 0.02f;
                body.linearDamping = 2f;
                body.linearVelocity = (Random.insideUnitSphere + Vector3.up * 1.5f) * 2.5f;
                Destroy(note, 5f);
            }
        }
    }
}
