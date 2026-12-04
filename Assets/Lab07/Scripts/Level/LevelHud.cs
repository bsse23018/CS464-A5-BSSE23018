using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Lab07
{
    /// <summary>The level's HUD: title, controls, a way back to the menu. FrameStats and the coin counter sit beside it.</summary>
    public class LevelHud : MonoBehaviour
    {
        public TMP_Text title;
        public Button back;
        public int level;

        void Start()
        {
            var hint = transform.Find("Hint");
            if (hint) hint.GetComponent<TMP_Text>().text = "WASD move  |  hold right mouse to look  |  Space jump  |  Q / R turn  |  E door  |  N / P skip level  |  Esc menu";
            title.fontSize = 30;
            ((RectTransform)title.transform).sizeDelta = new Vector2(1400, 90);
            var coins = transform.Find("Coins");
            if (coins) ((RectTransform)coins).anchoredPosition = new Vector2(40, -130);
            title.SetText("LEVEL {0}  -  " + Looks.Row(level).mood.ToUpperInvariant() + "\nCollect all 12 coins. Some hang high: jump.", level);
            if (back) back.onClick.AddListener(() => { var app = App.I; if (app) app.levels.Exit(); });
        }
    }
}
