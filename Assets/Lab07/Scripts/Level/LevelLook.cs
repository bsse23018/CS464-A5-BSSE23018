using UnityEngine;

namespace Lab07
{
    /// <summary>One row of the lighting table. Row 0 is the menu, rows 1-5 are the levels.</summary>
    public struct Look
    {
        public string name, mood, lampMode;
        public Color sun, ambient, fog;
        public float intensity, fogDensity;
        public float[] lampRanges;
    }

    public static class Looks
    {
        static Color Hex(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out var c); return c; }

        public static readonly Look[] Rows =
        {
            new Look { name = "Menu",         mood = "a room with the lights on", sun = Hex("FFFFFF"), intensity = .60f, ambient = Hex("4A5568"), fog = Hex("000000"), fogDensity = 0f,    lampRanges = new float[0],        lampMode = "-" },
            new Look { name = "Morning",      mood = "morning",         sun = Hex("FFE9C8"), intensity = 1.10f, ambient = Hex("6E86A8"), fog = Hex("9AA9BE"), fogDensity = 0f,    lampRanges = new[] { 6f },       lampMode = "baked" },
            new Look { name = "Afternoon",    mood = "late afternoon",  sun = Hex("FFC178"), intensity = .95f,  ambient = Hex("5A6B8C"), fog = Hex("C0B49E"), fogDensity = .004f, lampRanges = new[] { 5f, 4f },   lampMode = "mixed" },
            new Look { name = "Night fire",   mood = "night, by the fire", sun = Hex("4A5A78"), intensity = .28f, ambient = Hex("232C44"), fog = Hex("0E131C"), fogDensity = .010f, lampRanges = new[] { 9f },       lampMode = "realtime" },
            new Look { name = "Ice cavern",   mood = "ice cavern",      sun = Hex("BFE6FF"), intensity = .55f,  ambient = Hex("3E5C78"), fog = Hex("16324A"), fogDensity = .020f, lampRanges = new[] { 7f },       lampMode = "baked" },
            new Look { name = "The storm",    mood = "the storm",       sun = Hex("C8CFDC"), intensity = .50f,  ambient = Hex("55606E"), fog = Hex("3A4048"), fogDensity = .030f, lampRanges = new[] { 12f },      lampMode = "realtime" },
        };

        public static Look Row(int level) => Rows[Mathf.Clamp(level, 0, Rows.Length - 1)];
    }
}
