using UnityEngine;

namespace ChainStrike
{
    /// <summary>
    /// Builds a pistol with the chosen attachments and paint, in the pistol's own space (barrel along +Z).
    /// Used by the weapon screen preview and by the first-person view.
    /// </summary>
    public static class WeaponAssembler
    {
        public class Result
        {
            public GameObject root;
            public Transform muzzle;     // tip of the barrel (or of the muzzle attachment)
            public LineRenderer laser;   // null unless the laser is fitted
            public Light flashlight;     // null unless the flashlight is fitted
        }

        public static Result Build(WeaponCatalog catalog, WeaponLoadout loadout, Transform parent)
        {
            loadout = loadout.Clamped(catalog);
            var p = catalog.pistols[loadout.pistol];
            var result = new Result { root = new GameObject("Silah: " + p.name) };
            var root = result.root.transform;
            root.SetParent(parent, false);

            var paint = new Material(catalog.weaponMaterial) { color = catalog.colors[loadout.color] };
            Spawn(p.prefab, root, Vector3.zero, paint, catalog);

            Vector3 tip = p.muzzleMount;
            if (loadout.muzzle >= 0)
            {
                var m = Spawn(catalog.muzzles[loadout.muzzle].prefab, root, p.muzzleMount, paint, catalog);
                tip = new Vector3(p.muzzleMount.x, p.muzzleMount.y, LocalMaxZ(m, root));
            }
            if (loadout.optic >= 0)
                Spawn(catalog.optics[loadout.optic].prefab, root, p.opticMount, paint, catalog);

            if (loadout.accessory >= 0)
            {
                var acc = Spawn(catalog.accessories[loadout.accessory].prefab, root, p.railMount, paint, catalog);
                Vector3 front = new Vector3(p.railMount.x, p.railMount.y - 0.015f, LocalMaxZ(acc, root));
                if (loadout.accessory == 0) result.laser = AddLaser(root, front);
                else result.flashlight = AddFlashlight(root, front);
            }

            var muzzle = new GameObject("Namlu Ucu").transform;
            muzzle.SetParent(root, false);
            muzzle.localPosition = tip;
            result.muzzle = muzzle;

            foreach (var c in result.root.GetComponentsInChildren<Collider>())
            {
                if (Application.isPlaying) Object.Destroy(c);
                else Object.DestroyImmediate(c);
            }
            return result;
        }

        static GameObject Spawn(GameObject prefab, Transform parent, Vector3 localPos, Material paint, WeaponCatalog catalog)
        {
            var go = Object.Instantiate(prefab, parent);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.identity;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                    mats[i] = mats[i] != null && mats[i].name.Contains("Lens") ? catalog.lensMaterial : paint;
                r.sharedMaterials = mats;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            return go;
        }

        static float LocalMaxZ(GameObject go, Transform space)
        {
            float max = float.MinValue;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var b = r.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var c = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
                    max = Mathf.Max(max, space.InverseTransformPoint(c).z);
                }
            }
            return max == float.MinValue ? 0f : max;
        }

        static LineRenderer AddLaser(Transform root, Vector3 localFront)
        {
            var go = new GameObject("Lazer");
            go.transform.SetParent(root, false);
            go.transform.localPosition = localFront;
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.positionCount = 2;
            lr.startWidth = 0.004f;
            lr.endWidth = 0.004f;
            var shader = Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Color");
            lr.material = new Material(shader) { color = new Color(1f, 0.1f, 0.1f, 0.8f) };
            lr.startColor = lr.endColor = new Color(1f, 0.15f, 0.1f, 0.8f);
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return lr;
        }

        static Light AddFlashlight(Transform root, Vector3 localFront)
        {
            var go = new GameObject("Fener");
            go.transform.SetParent(root, false);
            go.transform.localPosition = localFront;
            var l = go.AddComponent<Light>();
            l.type = LightType.Spot;
            l.spotAngle = 35f;
            l.range = 25f;
            l.intensity = 2.5f;
            l.color = new Color(1f, 0.97f, 0.88f);
            return l;
        }
    }
}
