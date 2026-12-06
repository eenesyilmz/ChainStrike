using UnityEngine;
using UnityEngine.SceneManagement;

namespace ChainStrike
{
    /// <summary>
    /// Title screen and level select. A level unlocks once the previous one is passed with at least one star.
    /// Build index 0 is this menu; levels are at build indices 1..N.
    /// </summary>
    public class MainMenu : MonoBehaviour
    {
        GUIStyle title, sub, button, locked, stars;
        Texture2D bg;

        void Start()
        {
            // First launch: show the "Nasıl Oynanır?" introduction before any level (not in the automatic test).
            var args = System.Environment.GetCommandLineArgs();
            bool autotest = System.Array.IndexOf(args, "-chainstrike-autotest") >= 0 || System.Array.IndexOf(args, "-chainstrike-introtest") >= 0;
            if (!autotest && !Application.isBatchMode && PlayerPrefs.GetInt(IntroShowcase.SeenKey, 0) == 0)
                SceneTransition.Load("Intro");
        }

        static int StarsOf(int level) => PlayerPrefs.GetInt("ChainStrike.Stars.Level" + level, 0);

        static int LevelCount()
        {
            int n = 0;
            for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
                if (System.IO.Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(i)).StartsWith("Level_")) n++;
            return n;
        }

        void BuildStyles(float s)
        {
            title = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(110 * s), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            title.normal.textColor = new Color(1f, 0.82f, 0.3f);
            sub = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(32 * s), alignment = TextAnchor.MiddleCenter };
            sub.normal.textColor = new Color(0.8f, 0.82f, 0.86f);
            button = new GUIStyle(GUI.skin.button) { fontSize = Mathf.RoundToInt(40 * s), fontStyle = FontStyle.Bold };
            locked = new GUIStyle(button);
            locked.normal.textColor = locked.hover.textColor = new Color(0.45f, 0.45f, 0.48f);
            stars = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(34 * s), alignment = TextAnchor.MiddleCenter };
            stars.normal.textColor = new Color(1f, 0.82f, 0.2f);
            bg = new Texture2D(1, 1);
            bg.SetPixel(0, 0, new Color(0.07f, 0.08f, 0.1f));
            bg.Apply();
        }

        void OnGUI()
        {
            float s = Screen.height / 1080f;
            if (title == null || Mathf.Abs(title.fontSize - 110 * s) > 1f) BuildStyles(s);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), bg);

            GUI.Label(new Rect(0, 60 * s, Screen.width, 140 * s), "CHAIN STRIKE", title);
            int total = 0, levels = LevelCount();
            for (int i = 1; i <= levels; i++) total += StarsOf(i);
            GUI.Label(new Rect(0, 200 * s, Screen.width, 50 * s), $"Demirkıyı Tersanesi   •   ★ {total}/{levels * 3}", sub);

            const int perRow = 5;
            float bw = 280 * s, bh = 170 * s, gap = 40 * s;
            float rowWidth = perRow * bw + (perRow - 1) * gap;
            for (int i = 1; i <= levels; i++)
            {
                int row = (i - 1) / perRow, col = (i - 1) % perRow;
                int inRow = Mathf.Min(perRow, levels - row * perRow);
                float startX = (Screen.width - (inRow * bw + (inRow - 1) * gap)) / 2f;
                var r = new Rect(startX + col * (bw + gap), 320 * s + row * (bh + gap + 50 * s), bw, bh);

                bool unlocked = i == 1 || StarsOf(i - 1) >= 1;
                GUI.enabled = unlocked;
                if (GUI.Button(r, unlocked ? $"Bölüm {i}" : $"Bölüm {i}\n(kilitli)", unlocked ? button : locked))
                    SceneTransition.Load(i);
                GUI.enabled = true;
                int st = StarsOf(i);
                GUI.Label(new Rect(r.x, r.yMax + 5 * s, r.width, 45 * s), new string('★', st) + new string('☆', 3 - st), stars);
            }

            if (GUI.Button(new Rect(Screen.width - 520 * s, Screen.height - 120 * s, 480 * s, 80 * s), "Silah ve Kişiselleştirme", button))
            { SceneTransition.ReturnScene = 0; SceneTransition.Load("WeaponSelect"); }

            if (GUI.Button(new Rect(Screen.width / 2f - 230 * s, Screen.height - 120 * s, 460 * s, 80 * s), "Nasıl Oynanır?", button))
                SceneTransition.Load("Intro");

            if (GUI.Button(new Rect(40 * s, Screen.height - 120 * s, 360 * s, 80 * s), "Hikayeyi İzle", button))
            {
                PlayerPrefs.DeleteKey("ChainStrike.Story.Intro");
                SceneTransition.Load(1);
            }
        }
    }
}
