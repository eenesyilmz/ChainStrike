using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ChainStrike
{
    /// <summary>
    /// Animated change between scenes: two steel shutters slide in from the sides with a chain-link stripe and the
    /// name of the next scene, the scene loads behind them, then the shutters slide open again.
    /// Use <see cref="Load(int)"/> / <see cref="Load(string)"/> instead of SceneManager.LoadScene.
    /// </summary>
    public class SceneTransition : MonoBehaviour
    {
        const float CloseTime = 0.45f, HoldTime = 0.25f, OpenTime = 0.5f;

        static SceneTransition instance;

        /// <summary>True while the shutters are moving or closed (input should be ignored).</summary>
        public static bool Active => instance != null && instance.running;

        /// <summary>The scene the weapon screen returns to (the menu if it was opened from there).</summary>
        public static int ReturnScene { get; set; }

        bool running;
        float closed; // 0 = open, 1 = shutters closed
        string title = "";
        Texture2D steel, stripe;
        GUIStyle titleStyle;

        public static void Load(int buildIndex) => Begin(() => SceneManager.LoadSceneAsync(buildIndex), TitleFor(buildIndex));

        public static void Load(string sceneName)
        {
            int index = SceneUtility.GetBuildIndexByScenePath(sceneName);
            if (index < 0)
                for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
                    if (System.IO.Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(i)) == sceneName) index = i;
            if (index >= 0) Load(index);
            else SceneManager.LoadScene(sceneName);
        }

        static string TitleFor(int buildIndex)
        {
            string name = System.IO.Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(buildIndex));
            if (name.StartsWith("Level_") && int.TryParse(name.Substring(6), out int n)) return $"BÖLÜM {n}";
            if (name == "WeaponSelect") return "SİLAH ODASI";
            return "CHAIN STRIKE";
        }

        static void Begin(System.Func<AsyncOperation> load, string title)
        {
            if (Active) return;
            if (instance == null)
            {
                var go = new GameObject("Sahne Gecisi");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<SceneTransition>();
            }
            instance.title = title;
            instance.StartCoroutine(instance.Run(load));
        }

        IEnumerator Run(System.Func<AsyncOperation> load)
        {
            running = true;
            for (float t = 0f; t < CloseTime; t += Time.unscaledDeltaTime) { closed = Ease(t / CloseTime); yield return null; }
            closed = 1f;
            var op = load();
            float hold = 0f;
            while (op != null && !op.isDone) { hold += Time.unscaledDeltaTime; yield return null; }
            for (; hold < HoldTime; hold += Time.unscaledDeltaTime) yield return null;
            for (float t = 0f; t < OpenTime; t += Time.unscaledDeltaTime) { closed = 1f - Ease(t / OpenTime); yield return null; }
            closed = 0f;
            running = false;
        }

        static float Ease(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

        void OnGUI()
        {
            if (closed <= 0f) return;
            if (steel == null)
            {
                steel = new Texture2D(1, 1); steel.SetPixel(0, 0, new Color(0.11f, 0.12f, 0.14f)); steel.Apply();
                stripe = new Texture2D(1, 1); stripe.SetPixel(0, 0, new Color(1f, 0.72f, 0.18f)); stripe.Apply();
            }
            GUI.depth = -1000;
            float s = Screen.height / 1080f, half = Screen.width / 2f, w = half * closed;
            GUI.DrawTexture(new Rect(0, 0, w, Screen.height), steel);
            GUI.DrawTexture(new Rect(Screen.width - w, 0, w, Screen.height), steel);
            // Hazard stripes on the leading edges of the shutters.
            GUI.DrawTexture(new Rect(w - 14 * s, 0, 14 * s, Screen.height), stripe);
            GUI.DrawTexture(new Rect(Screen.width - w, 0, 14 * s, Screen.height), stripe);

            if (closed > 0.85f)
            {
                titleStyle ??= new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                titleStyle.fontSize = Mathf.RoundToInt(84 * s);
                var c = GUI.color;
                GUI.color = new Color(1f, 0.82f, 0.3f, (closed - 0.85f) / 0.15f);
                GUI.Label(new Rect(0, Screen.height / 2f - 70 * s, Screen.width, 140 * s), title, titleStyle);
                // A row of chain links under the title.
                for (int i = -6; i <= 6; i++)
                    GUI.DrawTexture(new Rect(Screen.width / 2f + i * 44 * s - 16 * s, Screen.height / 2f + 80 * s + (i % 2 == 0 ? 0 : 6 * s), 32 * s, 12 * s), stripe);
                GUI.color = c;
            }
        }
    }
}
