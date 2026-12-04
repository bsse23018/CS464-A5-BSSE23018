using System.Collections.Generic;
using UnityEngine;

namespace Lab07
{
    /// <summary>Made once, moved after: pickups are rented from a free stack and returned, never destroyed.</summary>
    public class PickupPool : MonoBehaviour
    {
        public Pickup prefab;
        public int prewarm = 12;
        readonly Stack<Pickup> free = new Stack<Pickup>();

        void Awake()
        {
            for (int i = 0; i < prewarm; i++) Return(Make());
        }

        Pickup Make()
        {
            var item = Instantiate(prefab, transform);
            return item;
        }

        public Pickup Rent(Vector3 position, float phase)
        {
            Pickup item = free.Count > 0 ? free.Pop() : Make();
            item.transform.position = position;
            item.bobPhase = phase;
            item.gameObject.SetActive(true);
            return item;
        }

        public void Return(Pickup item)
        {
            item.gameObject.SetActive(false);
            free.Push(item);
        }
    }
}
