using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ChainStrike
{
    /// <summary>
    /// A short comic-style story sequence told with camera shots of the level itself: each panel moves the camera
    /// to a framing and shows one sentence in a caption box between letterbox bars. A tap goes to the next panel;
    /// "Atla" skips. After the last panel the camera glides back to the level's fixed view and play begins.
    /// Shown once per player (remembered in PlayerPrefs); "Chain Strike > Hikaye Kaydını Sıfırla" shows it again.
    /// </summary>
    public class StoryPanels : MonoBehaviour
    {
        [Serializable]
        public struct Panel
        {
            public Vector3 cameraPosition;
            public Vector3 lookAt;
            [TextArea] public string text;
        }

        public Camera cam;
        public Panel[] panels;
        [Tooltip("PlayerPrefs key that remembers the sequence was seen.")]
        public string seenKey = "ChainStrike.Story.Intro";
        public float moveSeconds = 1.1f;
        public float returnSeconds = 1.6f;

        /// <summary>True while the story is on screen; gameplay input is blocked.</summary>
        public static bool IsActive { get; private set; }
        static int lastActiveFrame = -10;

        /// <summary>True for the frame the story ended too, so the closing tap does not also fire a shot.</summary>
        public static bool BlocksInput => IsActive || Time.frameCount - lastActiveFrame < 2;

        int index = -1;
        Vector3 fromPos, toPos, finalPos;
        Quaternion fromRot, toRot, finalRot;
        float moveStart, moveDuration;
        bool returning;

        GUIStyle caption, prompt, skip;
        Texture2D black, box;

        void Start()
        {
            if (cam == null) cam = Camera.main;
            if (panels == null || panels.Length == 0 || PlayerPrefs.GetInt(seenKey, 0) == 1)
            {
                enabled = false;
                return;
            }

            finalPos = cam.transform.position;
            finalRot = cam.transform.rotation;
            IsActive = true;
            lastActiveFrame = Time.frameCount;
            ShowPanel(0, instant: true);
        }

        void OnDisable()
        {
            if (IsActive) lastActiveFrame = Time.frameCount;
            IsActive = false;
        }

        void ShowPanel(int i, bool instant = false)
        {
            index = i;
            var p = panels[i];
            MoveCamera(p.cameraPosition, Quaternion.LookRotation(p.lookAt - p.cameraPosition), instant ? 0f : moveSeconds);
        }

        void MoveCamera(Vector3 pos, Quaternion rot, float seconds)
        {
            fromPos = cam.transform.position;
            fromRot = cam.transform.rotation;
            toPos = pos;
            toRot = rot;
            moveStart = Time.time;
            moveDuration = seconds;
            if (seconds <= 0f) cam.transform.SetPositionAndRotation(pos, rot);
        }

        void Update()
        {
            if (!IsActive) return;
            lastActiveFrame = Time.frameCount;

            if (moveDuration > 0f)
            {
                float t = Mathf.Clamp01((Time.time - moveStart) / moveDuration);
                t = t * t * (3f - 2f * t); // ease in-out
                cam.transform.SetPositionAndRotation(Vector3.Lerp(fromPos, toPos, t), Quaternion.Slerp(fromRot, toRot, t));
                if (t >= 1f && returning) Finish();
            }
            else if (returning)
            {
                Finish();
            }

            var pointer = Pointer.current;
            if (returning || pointer == null || !pointer.press.wasPressedThisFrame) return;
            if (IsOverSkip(pointer.position.ReadValue())) { Skip(); return; }

            if (index + 1 < panels.Length) ShowPanel(index + 1);
            else ReturnToLevel();
        }

        void ReturnToLevel()
        {
            returning = true;
            MoveCamera(finalPos, finalRot, returnSeconds);
        }

        void Skip()
        {
            returning = true;
            MoveCamera(finalPos, finalRot, 0f);
            Finish();
        }

        void Finish()
        {
            cam.transform.SetPositionAndRotation(finalPos, finalRot);
            PlayerPrefs.SetInt(seenKey, 1);
            PlayerPrefs.Save();
            IsActive = false;
            lastActiveFrame = Time.frameCount;
            enabled = false;
        }

        // ---- UI ------------------------------------------------------------------------------------------

        Rect SkipRect(float s) => new Rect(Screen.width - 230 * s, 30 * s, 200 * s, 80 * s);

        bool IsOverSkip(Vector2 screenPos)
        {
            float s = Screen.height / 1080f;
            var r = SkipRect(s);
            // Pointer positions start at the bottom-left, GUI rects at the top-left.
            return r.Contains(new Vector2(screenPos.x, Screen.height - screenPos.y));
        }

        void BuildStyles(float s)
        {
            caption = new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.RoundToInt(42 * s), fontStyle = FontStyle.Italic, alignment = TextAnchor.MiddleCenter, wordWrap = true
            };
            caption.normal.textColor = Color.white;
            prompt = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(26 * s), alignment = TextAnchor.MiddleRight };
            prompt.normal.textColor = new Color(1f, 0.82f, 0.3f);
            skip = new GUIStyle(GUI.skin.button) { fontSize = Mathf.RoundToInt(32 * s), fontStyle = FontStyle.Bold };
            black = Solid(Color.black);
            box = Solid(new Color(0.05f, 0.05f, 0.07f, 0.85f));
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
            if (!IsActive || index < 0) return;
            float s = Screen.height / 1080f;
            if (caption == null || Mathf.Abs(caption.fontSize - 42 * s) > 1f) BuildStyles(s);

            float bar = Screen.height * 0.11f;
            GUI.DrawTexture(new Rect(0, 0, Screen.width, bar), black);
            GUI.DrawTexture(new Rect(0, Screen.height - bar, Screen.width, bar), black);
            if (returning) return;

            var r = new Rect(Screen.width * 0.12f, Screen.height - bar - 190 * s, Screen.width * 0.76f, 160 * s);
            GUI.DrawTexture(r, box);
            GUI.Label(new Rect(r.x + 30 * s, r.y + 10 * s, r.width - 60 * s, r.height - 40 * s), panels[index].text, caption);
            string next = index + 1 < panels.Length ? "Dokun ▸" : "Başla ▸";
            GUI.Label(new Rect(r.x, r.yMax - 45 * s, r.width - 25 * s, 40 * s), $"{index + 1}/{panels.Length}   {next}", prompt);

            if (GUI.Button(SkipRect(s), "Atla", skip)) Skip();
        }
    }
}
