using System;
using UnityEngine;

namespace ChainStrike
{
    /// <summary>
    /// The level's intended solution and one known wrong path, as data. The automatic test plays them; nothing in
    /// normal play reads this.
    /// </summary>
    public class LevelSolution : MonoBehaviour
    {
        public enum Timing
        {
            Delay,                     // wait <seconds> after the previous shot
            PendulumBottomMovingLeft,  // fire so the bullet arrives as the pendulum passes its lowest point moving -X
            PendulumBottomMovingRight, // ... moving +X
            PlatformCenteredAtA,       // fire so that <seconds> after the bullet arrives the platform is centred at A
        }

        [Serializable]
        public struct Step
        {
            [Tooltip("Name of the object to shoot (its collider's centre is aimed at).")]
            public string target;
            public Timing timing;
            public float seconds;
        }

        public Step[] solution;
        public int expectedStars = 3;

        [Header("Wrong path (should not reach the solution's result)")]
        public Step[] wrongPath;
        public LevelManager.State wrongPathResult = LevelManager.State.Lost;
        [Tooltip("When the wrong path still wins, the most stars it may give.")]
        public int wrongPathMaxStars = 1;
    }
}
