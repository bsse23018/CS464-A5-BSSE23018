using System.Collections.Generic;
using UnityEngine;

namespace Lab07
{
    /// <summary>A pickup that animates with arithmetic: spin, bob and a phase. No clip, no Animator.</summary>
    public class Pickup : MonoBehaviour
    {
        public Transform visual;
        public float degreesPerSecond = 90f, bobSpeed = 1.5f, bobHeight = .12f, bobPhase;
        public int slot = -1;
        float baseY;

        void Awake() { baseY = visual.localPosition.y; }

        void Update()
        {
            visual.Rotate(0f, degreesPerSecond * Time.deltaTime, 0f, Space.Self);
            float bob = Mathf.Sin(Time.time * bobSpeed * 2f * Mathf.PI + bobPhase) * bobHeight;
            visual.localPosition = new Vector3(0f, baseY + bob, 0f);
        }
    }
}
