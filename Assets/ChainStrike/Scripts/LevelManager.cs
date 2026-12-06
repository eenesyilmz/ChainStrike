using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ChainStrike
{
    /// <summary>
    /// Runs one level: ammo, win/lose, waiting for the chain reaction to settle, stars and the on-screen UI.
    /// Rules (see the design doc): all red dummies destroyed = win; a civilian destroyed, or out of ammo with
    /// red dummies left once the physics has been still for <see cref="settleSeconds"/> = lose.
    /// Stars: 1 = win, 2 = win with at least one bullet left, 3 = 2 plus the level's cash chest opened
    /// (levels without a vault give 3 for the 2-star condition).
    /// </summary>
    public class LevelManager : MonoBehaviour
    {
        public static LevelManager Instance { get; private set; }

        [Header("Level")]
        public int levelNumber = 1;
        public string levelName = "İlk Kopuş";
        [TextArea] public string hint = "Hedefi değil, onu yok edecek şeyi vur.";
        [Tooltip("Usta Remzi's one-line radio briefing shown at the start (levels 2-7). Empty = none.")]
        [TextArea] public string briefing = "";
        public float briefingSeconds = 4f;
        public int ammo = 2;
        public bool hasBonusVault;

        [Header("Feedback")]
        [Tooltip("Objects that flash when the player shoots a dummy directly (the right thing to shoot).")]
        public HintBlink[] hintTargets;
        public float settleSeconds = 3f;

        public enum State { Playing, Won, Lost }
        State state = State.Playing;

        // Read by the automatic level test.
        public State CurrentState => state;
        public int Stars => stars;
        public bool BonusOpened => bonusOpened;
        public string LoseReason => loseReason;

        int shotsFired;
        bool bonusOpened;
        int stars;
        string loseReason;
        float stillTime;
        float messageUntil;
        string message;
        float resultAt;

        float briefingUntil;

        public int AmmoLeft => ammo - shotsFired;
        public bool BriefingShowing => Time.time < briefingUntil;
        /// <summary>The story intro or the radio briefing is on screen.</summary>
        public bool InputBlocked => StoryPanels.BlocksInput || BriefingShowing || SceneTransition.Active ||
                                    (FirstPersonWeapon.Instance != null && FirstPersonWeapon.Instance.IntroPlaying);
        public bool CanShoot => state == State.Playing && AmmoLeft > 0 && !InputBlocked;

        void Awake() => Instance = this;

        /// <summary>Closes the radio briefing right away (used by the automatic test).</summary>
        public void DismissBriefing() => briefingUntil = 0f;

        void Start()
        {
            if (!string.IsNullOrEmpty(briefing)) briefingUntil = Time.time + briefingSeconds;
        }
        void OnDestroy() { if (Instance == this) Instance = null; }

        // ---- called by gameplay scripts ----------------------------------------------------------------

        public void ReportShot() => shotsFired++;

        public void ReportIneffectiveShot(Vector3 point)
        {
            ShowMessage("Etkisiz! Çevreyi kullan.");
            foreach (var h in hintTargets)
                if (h != null) h.Blink(2f);
        }

        public void ReportBonusOpened()
        {
            bonusOpened = true;
            ShowMessage("Bonus kasa açıldı!");

            // The vault can open a moment after the last dummy falls (often the same impact): still count it.
            if (state == State.Won && stars == 2 && hasBonusVault)
            {
                stars = 3;
                string key = "ChainStrike.Stars.Level" + levelNumber;
                PlayerPrefs.SetInt(key, Mathf.Max(PlayerPrefs.GetInt(key, 0), stars));
                PlayerPrefs.Save();
            }
        }

        public void ReportDummyDestroyed(TargetDummy dummy)
        {
            if (state != State.Playing) return;

            if (dummy.isCivilian)
            {
                Lose("Sivil maket zarar gördü.");
                return;
            }

            bool anyRedLeft = FindObjectsByType<TargetDummy>(FindObjectsSortMode.None)
                .Any(d => !d.isCivilian && !d.IsDead && d.gameObject.activeInHierarchy);
            if (!anyRedLeft) Win();
        }

        // ---- state ---------------------------------------------------------------------------------------

        void Update()
        {
            if (state != State.Playing || AmmoLeft > 0 || InputBlocked) { stillTime = 0f; return; }

            // Out of ammo: wait until nothing is moving any more, then the level is lost.
            bool moving = FindObjectsByType<Rigidbody>(FindObjectsSortMode.None)
                .Any(b => !b.isKinematic && !b.IsSleeping() && b.GetComponent<Debris>() == null);
            bool bulletsInFlight = FindObjectsByType<Tracer>(FindObjectsSortMode.None).Any(t => t.enabled);
            stillTime = moving || bulletsInFlight ? 0f : stillTime + Time.deltaTime;
            if (stillTime >= settleSeconds) Lose("Mermi bitti, hedefler hâlâ ayakta.");
        }

        void Win()
        {
            state = State.Won;
            stars = 1;
            if (AmmoLeft >= 1) stars = 2;
            if (stars == 2 && (bonusOpened || !hasBonusVault)) stars = 3;

            string key = "ChainStrike.Stars.Level" + levelNumber;
            PlayerPrefs.SetInt(key, Mathf.Max(PlayerPrefs.GetInt(key, 0), stars));
            PlayerPrefs.Save();
            resultAt = Time.time + 1.2f; // let the destruction play out before the panel
        }

        void Lose(string reason)
        {
            state = State.Lost;
            loseReason = reason;
            resultAt = Time.time + 1f;
        }

        void ShowMessage(string text)
        {
            message = text;
            messageUntil = Time.time + 1.8f;
        }

        /// <summary>Opens the weapon screen; saving there comes back to this level (restarted with the new pistol).</summary>
        public static void OpenWeaponScreen()
        {
            SceneTransition.ReturnScene = SceneManager.GetActiveScene().buildIndex;
            SceneTransition.Load("WeaponSelect");
        }

        public static void Restart() => SceneTransition.Load(SceneManager.GetActiveScene().buildIndex);

        static bool HasNextLevel
        {
            get
            {
                int next = SceneManager.GetActiveScene().buildIndex + 1;
                return next < SceneManager.sceneCountInBuildSettings &&
                       System.IO.Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(next)).StartsWith("Level_");
            }
        }

        // ---- UI (IMGUI, scales with screen height so it works on phones) ---------------------------------

        GUIStyle big, normal, small, button, starOn, starOff;
        Texture2D panel, dim;

        void BuildStyles(float s)
        {
            big = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(56 * s), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            normal = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(34 * s), alignment = TextAnchor.MiddleCenter, wordWrap = true };
            small = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(30 * s), fontStyle = FontStyle.Bold };
            button = new GUIStyle(GUI.skin.button) { fontSize = Mathf.RoundToInt(34 * s), fontStyle = FontStyle.Bold };
            starOn = new GUIStyle(big) { fontSize = Mathf.RoundToInt(96 * s) };
            starOn.normal.textColor = new Color(1f, 0.82f, 0.2f);
            starOff = new GUIStyle(starOn);
            starOff.normal.textColor = new Color(0.35f, 0.35f, 0.38f);
            foreach (var st in new[] { big, normal, small }) st.normal.textColor = Color.white;
            panel = Solid(new Color(0.08f, 0.09f, 0.11f, 0.94f));
            dim = Solid(new Color(0f, 0f, 0f, 0.55f));
        }

        static Texture2D Solid(Color c)
        {
            var t = new Texture2D(1, 1);
            t.SetPixel(0, 0, c);
            t.Apply();
            return t;
        }

        void OnGUI()
        {
            if (StoryPanels.IsActive) return; // the story draws its own screen
            float s = Screen.height / 1080f;
            if (big == null || Mathf.Abs(big.fontSize - 56 * s) > 1f) BuildStyles(s);

            // Radio briefing (levels 2-7): a tap or a few seconds closes it.
            if (BriefingShowing)
            {
                var b = new Rect(Screen.width * 0.12f, Screen.height * 0.36f, Screen.width * 0.76f, 230 * s);
                GUI.DrawTexture(b, panel);
                GUI.Label(new Rect(b.x + 30 * s, b.y + 15 * s, b.width - 60 * s, 50 * s), "Usta Remzi (telsiz):", small);
                GUI.Label(new Rect(b.x + 30 * s, b.y + 70 * s, b.width - 60 * s, 140 * s), "\"" + briefing + "\"", normal);
                if (Event.current.type == EventType.MouseDown) briefingUntil = 0f;
                return;
            }

            // Top bar: level name, ammo, restart.
            GUI.Label(new Rect(30 * s, 20 * s, 900 * s, 50 * s), $"Bölüm {levelNumber} – {levelName}", small);
            var fpw = FirstPersonWeapon.Instance;
            int loaded = fpw != null && fpw.IntroPlaying ? fpw.LoadedShown : AmmoLeft;
            GUI.Label(new Rect(30 * s, 70 * s, 900 * s, 50 * s), "Mermi: " + new string('●', Mathf.Max(0, loaded)) + new string('○', Mathf.Max(0, ammo - loaded)), small);
            if (fpw != null && fpw.IntroPlaying && !BriefingShowing)
                GUI.Label(new Rect(0, Screen.height * 0.75f, Screen.width, 60 * s), "Şarjör dolduruluyor…", normal);
            if (GUI.Button(new Rect(Screen.width - 230 * s, 20 * s, 200 * s, 80 * s), "Yeniden", button)) Restart();
            if (GUI.Button(new Rect(Screen.width - 450 * s, 20 * s, 200 * s, 80 * s), "Menü", button)) SceneTransition.Load(0);
            if (GUI.Button(new Rect(Screen.width - 670 * s, 20 * s, 200 * s, 80 * s), "Silah", button)) OpenWeaponScreen();

            // Hint until the first shot.
            if (shotsFired == 0 && state == State.Playing)
                GUI.Label(new Rect(Screen.width * 0.15f, Screen.height - 150 * s, Screen.width * 0.7f, 100 * s), hint, normal);

            // Short feedback message.
            if (Time.time < messageUntil)
                GUI.Label(new Rect(0, Screen.height * 0.32f, Screen.width, 90 * s), message, big);

            if (state == State.Playing || Time.time < resultAt) return;

            // Result panel.
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), dim);
            float w = 760 * s, h = 560 * s;
            var r = new Rect((Screen.width - w) / 2f, (Screen.height - h) / 2f, w, h);
            GUI.DrawTexture(r, panel);

            if (state == State.Won)
            {
                GUI.Label(new Rect(r.x, r.y + 30 * s, w, 80 * s), "Bölüm Tamamlandı!", big);
                for (int i = 0; i < 3; i++)
                    GUI.Label(new Rect(r.x + w / 2f + (i - 1) * 150 * s - 60 * s, r.y + 130 * s, 120 * s, 130 * s), "★", i < stars ? starOn : starOff);
                GUI.Label(new Rect(r.x + 40 * s, r.y + 270 * s, w - 80 * s, 80 * s),
                    !HasNextLevel ? "Kara Kanca çetesi dağıtıldı. Demirkıyı Tersanesi yeniden işçilerin!"
                    : stars == 3 ? "Kusursuz çözüm!" : stars == 2 ? "En kısa çözüm! Bonus kasayı da dene." : "Daha az mermiyle de çözülebilir.", normal);
                if (GUI.Button(new Rect(r.x + 50 * s, r.y + h - 130 * s, 310 * s, 90 * s), "Tekrar Oyna", button)) Restart();
                if (GUI.Button(new Rect(r.x + w - 360 * s, r.y + h - 130 * s, 310 * s, 90 * s), HasNextLevel ? "Sonraki Bölüm" : "Menüye Dön", button))
                    SceneTransition.Load(HasNextLevel ? SceneManager.GetActiveScene().buildIndex + 1 : 0);
            }
            else
            {
                GUI.Label(new Rect(r.x, r.y + 60 * s, w, 80 * s), "Başarısız", big);
                GUI.Label(new Rect(r.x + 40 * s, r.y + 190 * s, w - 80 * s, 120 * s), loseReason, normal);
                if (GUI.Button(new Rect(r.x + (w - 360 * s) / 2f, r.y + h - 150 * s, 360 * s, 100 * s), "Tekrar Dene", button)) Restart();
            }
        }
    }
}
