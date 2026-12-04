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
            title.text = "LEVEL " + level + " · " + Looks.Row(level).mood.ToUpperInvariant();
            if (back) back.onClick.AddListener(() => { var app = App.I; if (app) app.levels.Exit(); });
        }
    }
}
