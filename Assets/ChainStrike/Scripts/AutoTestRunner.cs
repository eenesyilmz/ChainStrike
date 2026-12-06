using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ChainStrike
{
    /// <summary>
    /// Plays every level by itself and writes a report, when the game is started with
    ///   -chainstrike-autotest &lt;report file&gt;
    /// For each level it checks: (1) shooting a dummy directly does nothing, (2) the intended solution wins with
    /// the expected stars, (3) the known wrong path fails (or wins with fewer stars). Then it quits.
    /// </summary>
    public class AutoTestRunner : MonoBehaviour
    {
        const string Flag = "-chainstrike-autotest";
        const float LevelTimeout = 30f;

        string reportPath;
        readonly List<string> lines = new List<string>();
        int failures;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            var args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, Flag);
            if (i < 0) return;

            var go = new GameObject("Auto Test Runner");
            DontDestroyOnLoad(go);
            var runner = go.AddComponent<AutoTestRunner>();
            runner.reportPath = i + 1 < args.Length ? args[i + 1] : "chainstrike-autotest.txt";
        }

        IEnumerator Start()
        {
            PlayerPrefs.SetInt("ChainStrike.Story.Intro", 1); // skip the intro story
            Time.timeScale = 3f;                              // physics steps stay the same, just faster
            Time.maximumDeltaTime = 0.1f;

            int count = SceneManager.sceneCountInBuildSettings;
            for (int index = 0; index < count; index++)
            {
                string path = SceneUtility.GetScenePathByBuildIndex(index);
                if (!Path.GetFileNameWithoutExtension(path).StartsWith("Level_")) continue;

                yield return Run(index, "dogrudan-atis", null);
                yield return Run(index, "cozum", s => s.solution);
                yield return Run(index, "yanlis-yol", s => s.wrongPath);
            }

            Log(failures == 0 ? "SONUC: TUM TESTLER GECTI" : $"SONUC: {failures} TEST BASARISIZ");
            File.WriteAllLines(reportPath, lines);
            yield return null;
            Application.Quit(failures == 0 ? 0 : 1);
        }

        IEnumerator Run(int sceneIndex, string scenario, System.Func<LevelSolution, LevelSolution.Step[]> pick)
        {
            SceneManager.LoadScene(sceneIndex);
            yield return null;
            yield return new WaitForSeconds(0.6f); // let dummies and props settle

            var lm = LevelManager.Instance;
            var shooter = FindAnyObjectByType<ShotController>();
            var solution = FindAnyObjectByType<LevelSolution>();
            string name = $"Bolum {lm?.levelNumber} [{scenario}]";
            if (lm == null || shooter == null) { Fail(name, "LevelManager veya ShotController yok"); yield break; }
            lm.DismissBriefing(); // the radio briefing blocks shooting while it is on screen
            FirstPersonWeapon.Instance?.SkipIntro(); // and so does the draw-and-load animation
            yield return null;

            int redBefore = AliveRed();

            if (pick == null)
            {
                // Shooting a red dummy directly must not hurt it.
                // Pick a red dummy the camera can see directly (nothing like a glass floor in front of it).
                var camPos = shooter.cam.transform.position;
                var dummy = FindObjectsByType<TargetDummy>(FindObjectsSortMode.None).FirstOrDefault(d =>
                    !d.isCivilian &&
                    Physics.Raycast(camPos, Center(d.gameObject) - camPos, out var hit, 200f, ~0, QueryTriggerInteraction.Ignore) &&
                    hit.collider.GetComponentInParent<TargetDummy>() == d);
                if (dummy == null) { Fail(name, "kameradan dogrudan gorunen kirmizi maket yok"); yield break; }
                shooter.ShootAt(Center(dummy.gameObject));
                yield return new WaitForSeconds(1.5f);
                if (!dummy.IsDead && AliveRed() == redBefore && lm.AmmoLeft == lm.ammo - 1) Pass(name, "maket zarar gormedi, mermi harcandi");
                else Fail(name, $"maket olu={dummy.IsDead} mermi={lm.AmmoLeft}");
                yield break;
            }

            if (solution == null) { Fail(name, "LevelSolution yok"); yield break; }
            var steps = pick(solution);
            if (steps == null || steps.Length == 0) { Pass(name, "tanimli adim yok, atlandi"); yield break; }

            foreach (var step in steps)
            {
                var target = GameObject.Find(step.target);
                if (target == null) { Fail(name, $"hedef bulunamadi: {step.target}"); yield break; }
                yield return WaitForTiming(step, target, shooter);
                if (lm.CurrentState != LevelManager.State.Playing) break;
                target = GameObject.Find(step.target);
                if (target == null) { Fail(name, $"hedef atistan once yok oldu: {step.target}"); yield break; }
                if (!shooter.ShootAt(Center(target))) { Fail(name, $"atis yapilamadi: {step.target}"); yield break; }
            }

            float until = Time.time + LevelTimeout;
            while (lm != null && lm.CurrentState == LevelManager.State.Playing && Time.time < until) yield return null;
            yield return new WaitForSeconds(0.3f);

            string detail = $"durum={lm.CurrentState} yildiz={lm.Stars} kasa={(lm.BonusOpened ? "acildi" : "kapali")} " +
                            $"mermi={lm.AmmoLeft}/{lm.ammo} kalan-hedef={AliveRed()}/{redBefore}" +
                            (lm.CurrentState == LevelManager.State.Lost ? $" neden=\"{lm.LoseReason}\"" : "") +
                            (AliveRed() > 0 ? " ayakta=[" + string.Join(", ", FindObjectsByType<TargetDummy>(FindObjectsSortMode.None)
                                .Where(d => !d.isCivilian && !d.IsDead).Select(d => d.name)) + "]" : "");

            if (scenario == "cozum")
            {
                bool ok = lm.CurrentState == LevelManager.State.Won && lm.Stars >= solution.expectedStars;
                if (ok) Pass(name, detail); else Fail(name, $"{detail} (beklenen: kazanma, {solution.expectedStars} yildiz)");
            }
            else
            {
                bool ok = lm.CurrentState == solution.wrongPathResult &&
                          (lm.CurrentState != LevelManager.State.Won || lm.Stars <= solution.wrongPathMaxStars);
                if (ok) Pass(name, detail); else Fail(name, $"{detail} (beklenen: {solution.wrongPathResult})");
            }
        }

        IEnumerator WaitForTiming(LevelSolution.Step step, GameObject target, ShotController shooter)
        {
            switch (step.timing)
            {
                case LevelSolution.Timing.Delay:
                    yield return new WaitForSeconds(step.seconds);
                    break;

                case LevelSolution.Timing.PendulumBottomMovingLeft:
                case LevelSolution.Timing.PendulumBottomMovingRight:
                {
                    var pendulum = FindAnyObjectByType<Pendulum>();
                    int dir = step.timing == LevelSolution.Timing.PendulumBottomMovingLeft ? -1 : 1;
                    yield return new WaitForSeconds(0.6f);
                    while (pendulum != null && pendulum.SecondsUntilBottom(dir) > shooter.TravelTime(Center(target)) + 0.01f)
                        yield return new WaitForFixedUpdate();
                    break;
                }

                case LevelSolution.Timing.PlatformCenteredAtA:
                {
                    var platform = FindAnyObjectByType<MovingPlatform>();
                    yield return new WaitForSeconds(0.6f);
                    float lead = step.seconds + shooter.TravelTime(Center(target));
                    while (platform != null && Mathf.Abs(platform.SecondsUntilCenteredAtA() - lead) > 0.03f)
                        yield return new WaitForFixedUpdate();
                    break;
                }
            }
        }

        static Vector3 Center(GameObject go)
        {
            var col = go.GetComponentInChildren<Collider>();
            if (col != null) return col.bounds.center;
            var r = go.GetComponentInChildren<Renderer>();
            return r != null ? r.bounds.center : go.transform.position;
        }

        static int AliveRed() => FindObjectsByType<TargetDummy>(FindObjectsSortMode.None).Count(d => !d.isCivilian && !d.IsDead);

        void Pass(string name, string detail) => Log($"GECTI  {name}: {detail}");

        void Fail(string name, string detail)
        {
            failures++;
            Log($"KALDI  {name}: {detail}");
        }

        void Log(string line)
        {
            lines.Add(line);
            Debug.Log("[AutoTest] " + line);
            File.WriteAllLines(reportPath, lines); // keep the report current even if the run is cut short
        }
    }
}
