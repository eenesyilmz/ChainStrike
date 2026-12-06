using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace ChainStrike
{
    /// <summary>
    /// "Nasıl Oynanır?" showcase shown before the first level: the camera glides along a row of stands, one per
    /// game piece (guard, worker, chain, barrels, glass, wood, ball, mine, pendulum, platform, cash chest, pistol).
    /// At each stand a card slides in with what the piece is and what happens when it is shot, then the piece is
    /// shot for real (tracer and all) so the player sees the result. Cards advance on their own or with the buttons.
    /// </summary>
    public class IntroShowcase : MonoBehaviour
    {
        public const string SeenKey = "ChainStrike.IntroSeen";

        [Serializable]
        public struct Shot
        {
            public GameObject target;
            public float delay; // seconds after the card arrives
        }

        [Serializable]
        public class Card
        {
            public string title;
            [TextArea] public string body;
            [TextArea] public string onShot;
            public Color accent = new Color(1f, 0.72f, 0.18f);
            public Transform focus;
            public float distance = 7f;
            public float height = 2.6f;
            public Shot[] shots = new Shot[0];
        }

        public Camera cam;
        public Material bulletMaterial;
        public Card[] cards = new Card[0];
        public Transform[] spinners = new Transform[0];
        public float cardSeconds = 8f;

        // Automatic check (player started with -chainstrike-introtest): open the intro, play every card, log
        // what each demonstration did, then quit.
        const string TestFlag = "-chainstrike-introtest";
        static bool Testing => Array.IndexOf(Environment.GetCommandLineArgs(), TestFlag) >= 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void StartTest()
        {
            if (Testing && SceneManager.GetActiveScene().name != "Intro") SceneManager.LoadScene("Intro");
        }

        int index = -1;
        float cardTime;
        bool[] fired = new bool[0];
        bool paused;
        GUIStyle titleStyle, bodyStyle, tagStyle, shotStyle, button, small;
        Texture2D panel, white;

        void Start()
        {
            Go(0);
            if (cam != null && cards.Length > 0) cam.transform.position = TargetPosition(cards[0]) + new Vector3(-6f, 1.5f, -2f);
        }

        void Go(int i)
        {
            index = Mathf.Clamp(i, 0, cards.Length - 1);
            cardTime = 0f;
            fired = new bool[cards[index].shots.Length];
        }

        Vector3 TargetPosition(Card c)
        {
            Vector3 f = c.focus != null ? c.focus.position : Vector3.zero;
            float sway = Mathf.Sin(Time.time * 0.35f) * 0.6f; // a slow drift so the scene never stands still
            return new Vector3(f.x + sway, c.height, f.z - c.distance);
        }

        void Update()
        {
            if (cards.Length == 0 || cam == null) return;
            var card = cards[index];
            cardTime += Time.deltaTime;

            // Camera glides to the stand and keeps looking at the piece.
            Vector3 focus = card.focus != null ? card.focus.position : Vector3.zero;
            float k = 1f - Mathf.Exp(-2.2f * Time.deltaTime);
            cam.transform.position = Vector3.Lerp(cam.transform.position, TargetPosition(card), k);
            var look = Quaternion.LookRotation(focus + Vector3.up * 0.3f - cam.transform.position);
            cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation, look, k);

            foreach (var s in spinners) if (s != null) s.Rotate(0f, 40f * Time.deltaTime, 0f, Space.World);

            // The demonstration shots.
            for (int i = 0; i < card.shots.Length; i++)
            {
                if (fired[i] || cardTime < card.shots[i].delay) continue;
                fired[i] = true;
                var target = card.shots[i].target;
                if (target == null || !target.activeInHierarchy) continue;
                var col = target.GetComponentInChildren<Collider>();
                Vector3 point = col != null ? col.bounds.center : target.transform.position;
                Vector3 from = cam.transform.TransformPoint(new Vector3(0.25f, -0.25f, 0.6f));
                var shootable = target.GetComponentInParent<IShootable>() ?? target.GetComponentInChildren<IShootable>();
                Tracer.Fire(from, point, bulletMaterial, () => shootable?.OnShot(point, (point - from).normalized));
            }

            if (Testing && cardTime >= cardSeconds)
            {
                int alive = 0; foreach (var d in FindObjectsByType<TargetDummy>(FindObjectsSortMode.None)) if (!d.IsDead && !d.isCivilian) alive++;
                var vault = FindAnyObjectByType<BonusVault>();
                Debug.Log($"[Intro] kart {index + 1} '{card.title}' bitti: ayakta muhafiz={alive} kasa={(vault != null && vault.Opened ? "acik" : "kapali")}");
                if (index == cards.Length - 1) { Application.Quit(); return; }
            }
            if (!paused && cardTime >= cardSeconds && index < cards.Length - 1) Go(index + 1);

            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.rightArrowKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame) Next();
                if (kb.leftArrowKey.wasPressedThisFrame) Go(index - 1);
                if (kb.escapeKey.wasPressedThisFrame) Finish();
            }
        }

        void Next()
        {
            if (index < cards.Length - 1) Go(index + 1);
            else Finish();
        }

        void Finish()
        {
            PlayerPrefs.SetInt(SeenKey, 1);
            PlayerPrefs.Save();
            SceneTransition.Load(0);
        }

        /// <summary>Plays the whole showcase again from a fresh scene (the demonstrations use the pieces up).</summary>
        void Restart() => SceneTransition.Load(SceneManager.GetActiveScene().buildIndex);

        // ---- card UI -------------------------------------------------------------------------------------

        void Styles(float s)
        {
            titleStyle = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(54 * s), fontStyle = FontStyle.Bold, wordWrap = true };
            titleStyle.normal.textColor = Color.white;
            bodyStyle = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(30 * s), wordWrap = true };
            bodyStyle.normal.textColor = new Color(0.86f, 0.88f, 0.92f);
            tagStyle = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(24 * s), fontStyle = FontStyle.Bold };
            shotStyle = new GUIStyle(bodyStyle) { fontStyle = FontStyle.Bold };
            shotStyle.normal.textColor = new Color(1f, 0.85f, 0.45f);
            button = new GUIStyle(GUI.skin.button) { fontSize = Mathf.RoundToInt(30 * s), fontStyle = FontStyle.Bold };
            small = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(24 * s), alignment = TextAnchor.MiddleCenter };
            small.normal.textColor = new Color(0.75f, 0.77f, 0.82f);
            panel = new Texture2D(1, 1); panel.SetPixel(0, 0, new Color(0.06f, 0.07f, 0.09f, 0.86f)); panel.Apply();
            white = Texture2D.whiteTexture;
        }

        static float Ease(float x) { x = Mathf.Clamp01(x); return 1f - Mathf.Pow(1f - x, 3f); }

        void OnGUI()
        {
            if (cards.Length == 0) return;
            float s = Screen.height / 1080f;
            if (titleStyle == null || Mathf.Abs(titleStyle.fontSize - 54 * s) > 1f) Styles(s);
            var card = cards[index];

            GUI.Label(new Rect(0, 18 * s, Screen.width, 50 * s), "NASIL OYNANIR?   •   " + (index + 1) + " / " + cards.Length, small);

            // Card slides in from the left; the "when shot" line types itself out.
            float slide = Ease(cardTime / 0.6f);
            float w = 760 * s, h = 470 * s;
            var r = new Rect(-w + slide * (w + 60 * s), Screen.height * 0.5f - h / 2f, w, h);
            GUI.DrawTexture(r, panel);
            var old = GUI.color;
            GUI.color = card.accent;
            GUI.DrawTexture(new Rect(r.x, r.y, 14 * s, h), white);
            tagStyle.normal.textColor = card.accent;
            GUI.color = old;
            GUI.Label(new Rect(r.x + 50 * s, r.y + 30 * s, w - 80 * s, 40 * s), "ASSET " + (index + 1), tagStyle);
            GUI.Label(new Rect(r.x + 50 * s, r.y + 65 * s, w - 80 * s, 80 * s), card.title, titleStyle);
            GUI.Label(new Rect(r.x + 50 * s, r.y + 150 * s, w - 80 * s, 150 * s), card.body, bodyStyle);
            if (!string.IsNullOrEmpty(card.onShot))
            {
                int chars = Mathf.Clamp(Mathf.FloorToInt((cardTime - 0.8f) * 45f), 0, card.onShot.Length);
                GUI.Label(new Rect(r.x + 50 * s, r.y + 305 * s, w - 80 * s, 150 * s), "Vurursan: " + card.onShot.Substring(0, chars), shotStyle);
            }

            // Progress bar for the auto-advance.
            GUI.color = new Color(1f, 1f, 1f, 0.25f);
            GUI.DrawTexture(new Rect(r.x, r.yMax - 6 * s, w, 6 * s), white);
            GUI.color = card.accent;
            GUI.DrawTexture(new Rect(r.x, r.yMax - 6 * s, w * (paused ? 1f : Mathf.Clamp01(cardTime / cardSeconds)), 6 * s), white);
            GUI.color = old;

            // Buttons.
            float by = Screen.height - 130 * s, bw = 260 * s, bh = 90 * s;
            if (GUI.Button(new Rect(40 * s, by, bw, bh), "◀ Geri", button)) Go(index - 1);
            if (GUI.Button(new Rect(40 * s + bw + 20 * s, by, bw, bh), paused ? "▶ Devam" : "❚❚ Duraklat", button)) paused = !paused;
            if (GUI.Button(new Rect(40 * s + 2 * (bw + 20 * s), by, bw, bh), "↺ Baştan", button)) Restart();
            bool last = index == cards.Length - 1;
            if (GUI.Button(new Rect(Screen.width - 40 * s - 2 * bw - 20 * s, by, bw, bh), "Atla", button)) Finish();
            if (GUI.Button(new Rect(Screen.width - 40 * s - bw, by, bw, bh), last ? "Oyuna Başla" : "İleri ▶", button)) Next();
        }
    }
}
