using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Lab07
{
    /// <summary>Loads one of the five lit levels on top of the menu, hands the screen to it, and gives it back on exit.</summary>
    public class LevelFlow : MonoBehaviour
    {
        public const int Count = 5;
        public static bool Active { get; private set; }

        App app;
        Scene level;
        int current;
        bool busy;
        AudioListener menuListener;

        public void Initialize(App owner) { app = owner; }

        public static string PathFor(int n) => "Assets/Lab07/Scenes/Level" + n + ".unity";

        public void Begin(int n)
        {
            if (Active || app.nav.Busy || app.flight.Loading) return;
            if (!Application.CanStreamedLevelBeLoaded(PathFor(n))) { app.nav.Toast("Level " + n + " is missing from Build Profiles", false); return; }
            StartCoroutine(Load(n));
        }

        /// <summary>N / P while playing: jump to the next or previous level (1 to 5, wrapping).</summary>
        public void Skip(int step)
        {
            if (busy) return;
            int n = (current - 1 + step + Count) % Count + 1;
            StartCoroutine(Swap(n));
        }

        IEnumerator Swap(int n)
        {
            busy = true;
            yield return SceneManager.UnloadSceneAsync(level);
            yield return Load(n, false);
            busy = false;
        }

        IEnumerator Load(int n, bool first = true)
        {
            Active = true;
            current = n;
            var op = SceneManager.LoadSceneAsync(PathFor(n), LoadSceneMode.Additive);
            yield return op;
            level = SceneManager.GetSceneByPath(PathFor(n));
            SceneManager.SetActiveScene(level);      // its Environment settings now apply
            menuListener = app.cam.GetComponent<AudioListener>();
            if (menuListener) menuListener.enabled = false;
            app.cam.enabled = false;
            app.canvas.enabled = false;
            if (first) GameAudio.Instance?.Music(true);
            row = null;
            foreach (var root in level.GetRootGameObjects())
                if (!row) row = root.GetComponentInChildren<PickupRow>(true);
            if (row) row.Completed += OnCleared;
        }

        PickupRow row;

        /// <summary>All coins collected: save the stars to the campaign, show the result, then move to the next level.</summary>
        void OnCleared()
        {
            int stars = row.Elapsed <= 45f ? 3 : row.Elapsed <= 80f ? 2 : 1;
            int score = row.Total * 100 + Mathf.Max(0, 120 - (int)row.Elapsed) * 10;
            GS.Submit(current, stars, score);
            GameAudio.Instance?.Flight(FlightCue.Win);
            string next = current < Count ? "next level in 3 s  (N to skip)" : "all five rooms lit  -  back to the menu in 3 s";
            var title = level.GetRootGameObjects();
            foreach (var root in title)
            {
                var hud = root.GetComponentInChildren<LevelHud>(true);
                if (hud) hud.title.SetText("LEVEL {0} CLEARED  -  {1} of 3 stars  -  {2}s\n" + next, current, stars, (int)row.Elapsed);
            }
            StartCoroutine(Advance());
        }

        IEnumerator Advance()
        {
            yield return new WaitForSeconds(3f);
            if (!Active || busy) yield break;
            if (current < Count) Skip(1); else Exit();
        }

        void Update()
        {
            if (!Active || busy || !level.isLoaded) return;
            if (Input.GetKeyDown(KeyCode.Escape)) Exit();
            else if (Input.GetKeyDown(KeyCode.N)) Skip(1);
            else if (Input.GetKeyDown(KeyCode.P)) Skip(-1);
        }

        public void Exit()
        {
            if (!Active || busy) return;
            StartCoroutine(Unload());
        }

        IEnumerator Unload()
        {
            yield return SceneManager.UnloadSceneAsync(level);
            SceneManager.SetActiveScene(gameObject.scene);
            app.menuLight.Apply();                   // row 0 again: the menu is a room with the lights on
            app.cam.enabled = true;
            app.canvas.enabled = true;
            if (menuListener) menuListener.enabled = true;
            GameAudio.Instance?.Music(false);
            Active = false;
        }
    }
}
