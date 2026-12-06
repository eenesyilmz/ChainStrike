using System;
using UnityEngine;

namespace ChainStrike
{
    /// <summary>
    /// Everything the player can pick on the weapon screen: the five pistols of the Low Poly Pistol pack, their
    /// attachments and paint colours. Mount points are in each pistol's own space and are measured by the editor
    /// setup from the pistol's parts (barrel tip, top of the slide, rail under the barrel).
    /// Weapons only change looks and the aiming zoom; the puzzles stay the same.
    /// </summary>
    [CreateAssetMenu(menuName = "Chain Strike/Weapon Catalog")]
    public class WeaponCatalog : ScriptableObject
    {
        [Serializable]
        public class Pistol
        {
            public string name;
            public GameObject prefab;
            public Vector3 opticMount;
            public Vector3 muzzleMount;
            public Vector3 railMount;
        }

        [Serializable]
        public class Attachment
        {
            public string name;
            public GameObject prefab;
            [Tooltip("Optics only: camera field of view while aiming down this sight.")]
            public float aimFov = 30f;
        }

        public Pistol[] pistols;
        public Attachment[] optics;
        public Attachment[] muzzles;
        public Attachment[] accessories; // 0 = laser, 1 = flashlight
        public string[] colorNames;
        public Color[] colors;

        [Tooltip("Base material of the pistols (tinted per colour choice).")]
        public Material weaponMaterial;
        public Material lensMaterial;

        [Tooltip("Field of view while aiming without an optic.")]
        public float ironSightFov = 34f;

        [Header("First-person view")]
        public GameObject armsPrefab;
        public RuntimeAnimatorController armsController;
        public AudioClip fireSound, emptySound, reloadSound, unholsterSound, aimSound;

        public float AimFov(int optic) => optic >= 0 && optic < optics.Length ? optics[optic].aimFov : ironSightFov;
    }
}
