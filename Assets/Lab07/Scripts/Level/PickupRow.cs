using UnityEngine;

namespace Lab07
{
    /// <summary>A row of pickups on slots: each one is out of step (bobPhase 0, 1.1, 2.2 ... radians). Collected ones go back to the pool and return later.</summary>
    public class PickupRow : MonoBehaviour
    {
        public PickupPool pool;
        public Transform[] slots;
        public Transform player;
        public float phaseStep = 1.1f, collectRadius = 1.1f, respawnSeconds = 5f;

        Pickup[] live;
        float[] returnAt;
        public int Collected { get; private set; }
        public int Total => slots.Length;

        void Start()
        {
            live = new Pickup[slots.Length];
            returnAt = new float[slots.Length];
            for (int i = 0; i < slots.Length; i++) Place(i);
        }

        void Place(int i)
        {
            live[i] = pool.Rent(slots[i].position, i * phaseStep);
        }

        void Update()
        {
            if (!player) return;
            float radius2 = collectRadius * collectRadius;
            for (int i = 0; i < live.Length; i++)
            {
                if (live[i])
                {
                    Vector3 d = live[i].transform.position - player.position;
                    d.y = 0f;
                    if (d.sqrMagnitude > radius2) continue;
                    pool.Return(live[i]);
                    live[i] = null;
                    returnAt[i] = Time.time + respawnSeconds;
                    Collected++;
                }
                else if (Time.time >= returnAt[i]) Place(i);
            }
        }
    }
}
