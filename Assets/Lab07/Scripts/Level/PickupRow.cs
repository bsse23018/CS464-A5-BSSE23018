using System;
using UnityEngine;

namespace Lab07
{
    /// <summary>
    /// A row of pickups on slots, each out of step (bobPhase 0, 1.1, 2.2 ... radians). Every third coin hangs high enough that you have to jump.
    /// Collect them all to clear the level.
    /// </summary>
    public class PickupRow : MonoBehaviour
    {
        public PickupPool pool;
        public Transform[] slots;
        public Transform player;
        public float phaseStep = 1.1f, collectRadius = 1.1f, collectHeight = .9f, highOffset = 1.4f;
        public bool respawn;               // off in the levels: a collected coin stays collected
        public float respawnSeconds = 5f;

        public event Action Completed;

        Pickup[] live;
        float[] returnAt;
        float startTime;
        public int Collected { get; private set; }
        public int Total => slots.Length;
        public bool Done { get; private set; }
        public float Elapsed { get; private set; }

        void Start()
        {
            live = new Pickup[slots.Length];
            returnAt = new float[slots.Length];
            startTime = Time.time;
            for (int i = 0; i < slots.Length; i++) Place(i);
        }

        Vector3 SlotPosition(int i) => slots[i].position + Vector3.up * (i % 3 == 1 ? highOffset : 0f);

        void Place(int i)
        {
            live[i] = pool.Rent(SlotPosition(i), i * phaseStep);
        }

        void Update()
        {
            if (!player) return;
            if (!Done) Elapsed = Time.time - startTime;
            float radius2 = collectRadius * collectRadius;
            float chest = player.position.y + 1f;                  // roughly the middle of the player
            for (int i = 0; i < live.Length; i++)
            {
                if (live[i])
                {
                    Vector3 d = live[i].transform.position - player.position;
                    float dy = live[i].transform.position.y - chest;
                    d.y = 0f;
                    if (d.sqrMagnitude > radius2 || Mathf.Abs(dy) > collectHeight) continue;
                    pool.Return(live[i]);
                    live[i] = null;
                    returnAt[i] = Time.time + respawnSeconds;
                    Collected++;
                    if (!Done && Collected >= Total) { Done = true; Completed?.Invoke(); }
                }
                else if (respawn && Time.time >= returnAt[i]) Place(i);
            }
        }
    }
}
