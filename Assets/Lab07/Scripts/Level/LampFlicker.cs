using UnityEngine;

namespace Lab07
{
    /// <summary>A lamp that breathes: Perlin noise is smooth and repeatable, Random.value jitters.</summary>
    public class LampFlicker : MonoBehaviour
    {
        public Light lamp;
        public float baseIntensity = 3f, amount = .25f, speed = 2.2f, seed;

        void Update()
        {
            float noise = Mathf.PerlinNoise(seed, Time.time * speed) * 2f - 1f;
            lamp.intensity = baseIntensity * (1f + noise * amount);
        }
    }
}
