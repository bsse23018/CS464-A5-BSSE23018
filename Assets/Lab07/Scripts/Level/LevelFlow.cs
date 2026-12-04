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
        AudioListener menuListener;

        public void Initialize(App owner) { app = owner; }

        public static string PathFor(int n) => "Assets/Lab07/Scenes/Level" + n + ".unity";

        public void Begin(int n)
        {
            if (Active || app.nav.Busy || app.flight.Loading) return;
            if (!Application.CanStreamedLevelBeLoaded(PathFor(n))) { app.nav.Toast("Level " + n + " is missing from Build Profiles", false); return; }
            StartCoroutine(Load(n));
        }

        IEnumerator Load(int n)
        {
            Active = true;
            var op = SceneManager.LoadSceneAsync(PathFor(n), LoadSceneMode.Additive);
            yield return op;
            level = SceneManager.GetSceneByPath(PathFor(n));
            SceneManager.SetActiveScene(level);      // its Environment settings now apply
            menuListener = app.cam.GetComponent<AudioListener>();
            if (menuListener) menuListener.enabled = false;
            app.cam.enabled = false;
            app.canvas.enabled = false;
            GameAudio.Instance?.Music(true);
        }

        void Update()
        {
            if (Active && level.isLoaded && Input.GetKeyDown(KeyCode.Escape)) Exit();
        }

        public void Exit()
        {
            if (!Active) return;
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
