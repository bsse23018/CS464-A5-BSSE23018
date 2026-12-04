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
            if (hint && App.I) hint.GetComponent<TMP_Text>().text = "WASD move  ·  hold right mouse to look  ·  Q / R turn  ·  E door  ·  N / P next / previous level  ·  Esc menu";
            title.text = "LEVEL " + level + " Â· " + Looks.Row(level).mood.ToUpperInvariant();
            if (back) back.onClick.AddListener(() => { var app = App.I; if (app) app.levels.Exit(); });
        }
    }
}
