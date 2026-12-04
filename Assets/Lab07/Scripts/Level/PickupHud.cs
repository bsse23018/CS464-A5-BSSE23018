using TMPro;
using UnityEngine;

namespace Lab07
{
    /// <summary>The coin counter on the HUD. The text is rebuilt only when the count changes, and SetText formats without allocating.</summary>
    public class PickupHud : MonoBehaviour
    {
        public TMP_Text label;
        public PickupRow row;
        int shown = -1;

        void Update()
        {
            if (row.Collected == shown) return;
            shown = row.Collected;
            label.SetText("COINS {0} / {1}", shown, row.Total);
        }
    }
}
