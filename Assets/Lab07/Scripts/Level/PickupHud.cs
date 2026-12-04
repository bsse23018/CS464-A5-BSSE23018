using TMPro;
using UnityEngine;

namespace Lab07
{
    /// <summary>The coin counter on the HUD.</summary>
    public class PickupHud : MonoBehaviour
    {
        public TMP_Text label;
        public PickupRow row;

        void Update()
        {
            label.text = "COINS " + row.Collected + " / " + row.Total;
        }
    }
}
