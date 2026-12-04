using System.Collections;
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
