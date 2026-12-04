using TMPro;
using UnityEngine;

namespace Lab07
{
    /// <summary>The coin counter and level timer. The text is rebuilt only when the count or the second changes, and SetText formats without allocating.</summary>
    public class PickupHud : MonoBehaviour
    {
        public TMP_Text label;
        public PickupRow row;
        int shownCoins = -1, shownSecond = -1;

        void Update()
        {
            int second = (int)row.Elapsed;
            if (row.Collected == shownCoins && second == shownSecond) return;
            shownCoins = row.Collected;
            shownSecond = second;
            label.SetText("COINS {0} / {1}    {2}s", shownCoins, row.Total, shownSecond);
        }
    }
}
