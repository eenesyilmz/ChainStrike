using UnityEngine;

namespace ChainStrike
{
    /// <summary>Makes an object flash for a moment, used to point the player at the right thing to shoot.</summary>
    public class HintBlink : MonoBehaviour
    {
        float until;
        Renderer[] renderers;

        void Awake() => renderers = GetComponentsInChildren<Renderer>();

        public void Blink(float seconds) => until = Time.time + seconds;

        void Update()
        {
            bool blinking = Time.time < until;
            bool visible = !blinking || Mathf.FloorToInt(Time.time * 8f) % 2 == 0;
            foreach (var r in renderers)
                if (r != null) r.enabled = visible;
        }
    }
}
