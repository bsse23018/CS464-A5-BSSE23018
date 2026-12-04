using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace Lab07
{
    /// <summary>
    /// One script writes the look, in Awake, from the row for this scene's level.
    /// Then, in Start, the sun comes up and the door opens on coroutines while the player can move.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class LevelLighting : MonoBehaviour
    {
        public int level;
        public Light sun;
        public Light[] lamps;
        public Door door;
        public bool playIntro = true;
        public float sunRiseSeconds = 1.5f, doorAtSeconds = .9f;

        Look look;

        void Awake()
        {
            look = Looks.Row(level);
            Apply();
        }

        /// <summary>Writes this level's row into the scene's Environment settings and the sun.</summary>
        public void Apply()
        {
            RenderSettings.ambientMode = AmbientMode.Flat;   // first: with a Skybox source the ambient colour is ignored
            RenderSettings.ambientLight = look.ambient;
            RenderSettings.fog = look.fogDensity > 0f;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = look.fog;
            RenderSettings.fogDensity = look.fogDensity;

            sun.color = look.sun;
            sun.intensity = playIntro && level > 0 ? 0f : look.intensity;
        }

        void Start()
        {
            if (!playIntro || level == 0) return;
            StartCoroutine(SunRise());
            if (door) StartCoroutine(DoorOpens());
        }

        IEnumerator SunRise()
        {
            for (float t = 0f; t < sunRiseSeconds; t += Time.deltaTime)
            {
                sun.intensity = look.intensity * Mathf.SmoothStep(0f, 1f, t / sunRiseSeconds);
                yield return null;
            }
            sun.intensity = look.intensity;
        }

        IEnumerator DoorOpens()
        {
            yield return new WaitForSeconds(doorAtSeconds);
            door.SetOpen(true);
        }
    }
}
