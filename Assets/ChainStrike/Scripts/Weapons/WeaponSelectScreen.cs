using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace ChainStrike
{
    /// <summary>
    /// Weapon select and customisation screen. The chosen pistol turns on a stand in the middle (drag to rotate);
    /// the left column picks the pistol, the right column the optic, muzzle, accessory and colour. Every change is
    /// shown at once and saved; the pistol is then used in every level.
    /// </summary>
    public class WeaponSelectScreen : MonoBehaviour
    {
        public WeaponCatalog catalog;
        public Transform stand;
        public float displayLength = 0.9f; // the preview pistol is scaled to this length

        WeaponLoadout loadout;
        GameObject preview;
        float spin;
        float dragVelocity;

        GUIStyle title, header, item, itemOn, small, button, info;
        Texture2D panel;

        void Start()
        {
            loadout = WeaponLoadout.Load().Clamped(catalog);
            Rebuild();
        }

        void Rebuild()
        {
            if (preview != null) Destroy(preview);
            var r = WeaponAssembler.Build(catalog, loadout, stand);
            preview = r.root;
            if (r.laser != null) r.laser.enabled = false;

            // Scale to the display size and centre it on the stand.
            var rs = preview.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return;
            Bounds b = rs[0].bounds;
            foreach (var x in rs) if (!(x is LineRenderer)) b.Encapsulate(x.bounds);
            float length = Mathf.Max(b.size.x, b.size.z, 0.01f);
            preview.transform.localScale = Vector3.one * (displayLength / length);
            rs = preview.GetComponentsInChildren<Renderer>();
            b = rs[0].bounds;
            foreach (var x in rs) if (!(x is LineRenderer)) b.Encapsulate(x.bounds);
            preview.transform.position += stand.position - b.center;
            loadout.Save();
        }

        void Update()
        {
            var pointer = Pointer.current;
            if (pointer != null && pointer.press.isPressed)
            {
                var pos = pointer.position.ReadValue();
                bool overPanels = pos.x < Screen.width * 0.28f || pos.x > Screen.width * 0.72f;
                if (!overPanels) dragVelocity = -pointer.delta.ReadValue().x * 0.3f / Mathf.Max(Time.deltaTime, 0.001f) * 0.02f;
            }
            dragVelocity = Mathf.Lerp(dragVelocity, 0f, 1f - Mathf.Exp(-3f * Time.deltaTime));
            spin += (20f + dragVelocity * 60f) * Time.deltaTime;
            stand.rotation = Quaternion.Euler(0f, spin, 0f);
        }

        // ---- UI ------------------------------------------------------------------------------------------

        void BuildStyles(float s)
        {
            title = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(64 * s), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            title.normal.textColor = new Color(1f, 0.82f, 0.3f);
            header = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(30 * s), fontStyle = FontStyle.Bold };
            header.normal.textColor = new Color(0.85f, 0.87f, 0.9f);
            item = new GUIStyle(GUI.skin.button) { fontSize = Mathf.RoundToInt(28 * s), alignment = TextAnchor.MiddleLeft, padding = new RectOffset(18, 8, 4, 4) };
            itemOn = new GUIStyle(item);
            itemOn.normal.textColor = itemOn.hover.textColor = new Color(1f, 0.82f, 0.3f);
            itemOn.fontStyle = FontStyle.Bold;
            small = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(24 * s), alignment = TextAnchor.MiddleCenter };
            small.normal.textColor = new Color(0.8f, 0.82f, 0.86f);
            button = new GUIStyle(GUI.skin.button) { fontSize = Mathf.RoundToInt(32 * s), fontStyle = FontStyle.Bold };
            info = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(26 * s), alignment = TextAnchor.MiddleCenter, wordWrap = true };
            info.normal.textColor = Color.white;
            panel = new Texture2D(1, 1);
            panel.SetPixel(0, 0, new Color(0.08f, 0.09f, 0.11f, 0.85f));
            panel.Apply();
        }

        void OnGUI()
        {
            float s = Screen.height / 1080f;
            if (title == null || Mathf.Abs(title.fontSize - 64 * s) > 1f) BuildStyles(s);

            GUI.Label(new Rect(0, 20 * s, Screen.width, 90 * s), "SİLAH VE KİŞİSELLEŞTİRME", title);

            // Left: pistols.
            var left = new Rect(30 * s, 140 * s, Screen.width * 0.25f, Screen.height - 300 * s);
            GUI.DrawTexture(left, panel);
            GUILayout.BeginArea(new Rect(left.x + 20 * s, left.y + 15 * s, left.width - 40 * s, left.height - 30 * s));
            GUILayout.Label("TABANCA", header);
            for (int i = 0; i < catalog.pistols.Length; i++)
                if (GUILayout.Button(catalog.pistols[i].name, i == loadout.pistol ? itemOn : item, GUILayout.Height(70 * s)))
                { loadout.pistol = i; Rebuild(); }
            GUILayout.EndArea();

            // Right: attachments and colour.
            var right = new Rect(Screen.width * 0.75f - 30 * s, 140 * s, Screen.width * 0.25f, Screen.height - 300 * s);
            GUI.DrawTexture(right, panel);
            GUILayout.BeginArea(new Rect(right.x + 20 * s, right.y + 15 * s, right.width - 40 * s, right.height - 30 * s));
            Row("DÜRBÜN", ref loadout.optic, catalog.optics, s);
            Row("NAMLU / SUSTURUCU", ref loadout.muzzle, catalog.muzzles, s);
            Row("AKSESUAR", ref loadout.accessory, catalog.accessories, s);
            GUILayout.Space(10 * s);
            GUILayout.Label("RENK", header);
            GUILayout.BeginHorizontal();
            for (int i = 0; i < catalog.colors.Length; i++)
            {
                var old = GUI.backgroundColor;
                GUI.backgroundColor = catalog.colors[i];
                if (GUILayout.Button(i == loadout.color ? "✓" : "", button, GUILayout.Height(60 * s), GUILayout.Width(60 * s)))
                { loadout.color = i; Rebuild(); }
                GUI.backgroundColor = old;
            }
            GUILayout.EndHorizontal();
            GUILayout.Label(catalog.colorNames[loadout.color], small);
            GUILayout.EndArea();

            // Bottom: zoom info and buttons.
            float zoom = 50f / catalog.AimFov(loadout.optic);
            GUI.Label(new Rect(Screen.width * 0.3f, Screen.height - 230 * s, Screen.width * 0.4f, 60 * s),
                $"Nişan yakınlaşması: {zoom:0.0}x   •   Silah görünümü değiştirir, bulmacalar aynı kalır", info);
            if (GUI.Button(new Rect(Screen.width / 2f - 420 * s, Screen.height - 140 * s, 400 * s, 100 * s), "Varsayılana Dön", button))
            { loadout = new WeaponLoadout { pistol = 0, optic = -1, muzzle = -1, accessory = -1, color = 0 }; Rebuild(); }
            if (GUI.Button(new Rect(Screen.width / 2f + 20 * s, Screen.height - 140 * s, 400 * s, 100 * s), "Kaydet ve Dön", button))
            { loadout.Save(); SceneTransition.Load(SceneTransition.ReturnScene); }
        }

        void Row(string label, ref int value, WeaponCatalog.Attachment[] options, float s)
        {
            GUILayout.Label(label, header);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("◀", button, GUILayout.Width(60 * s), GUILayout.Height(60 * s)))
            { value = value <= -1 ? options.Length - 1 : value - 1; Rebuild(); }
            GUILayout.Label(value < 0 ? "Yok" : options[value].name, small, GUILayout.Height(60 * s));
            if (GUILayout.Button("▶", button, GUILayout.Width(60 * s), GUILayout.Height(60 * s)))
            { value = value >= options.Length - 1 ? -1 : value + 1; Rebuild(); }
            GUILayout.EndHorizontal();
            GUILayout.Space(8 * s);
        }
    }
}
