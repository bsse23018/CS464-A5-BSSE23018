using UnityEngine;

namespace Lab07
{
    /// <summary>
    /// A busy level for the benchmark scenes: a pickup comes and goes 25 times a second.
    /// With usePool off it Instantiates and Destroys each one; with it on it rents and returns.
    /// </summary>
    public class PickupStress : MonoBehaviour
    {
        public bool usePool;
        public Pickup prefab;
        public PickupPool pool;
        public float perSecond = 25f, lifetime = 1f, radius = 6f;

        struct Entry { public Pickup item; public float expires; }
        readonly Entry[] ring = new Entry[64];
        int head, tail;
        float credit;

        void Update()
        {
            credit += perSecond * Time.deltaTime;
            while (credit >= 1f) { credit -= 1f; Spawn(); }

            while (tail != head && Time.time >= ring[tail].expires)
            {
                pool.Return(ring[tail].item);
                tail = (tail + 1) % ring.Length;
            }
        }

        void Spawn()
        {
            Vector3 position = transform.position + Random.insideUnitSphere * radius;
            if (!usePool)
            {
                var item = Instantiate(prefab, position, Quaternion.identity);
                Destroy(item.gameObject, lifetime);
                return;
            }
            ring[head] = new Entry { item = pool.Rent(position, Random.value * 6f), expires = Time.time + lifetime };
            head = (head + 1) % ring.Length;
        }
    }
}
