using UnityEngine;

namespace SalmonHome
{
    public static class Palette
    {
        public static Color Ink = Hex("102B35"), Deep = Hex("184958"), River = Hex("347C81"),
            Mist = Hex("9CBEAC"), Moss = Hex("638665"), Cream = Hex("F6E4BC"),
            Coral = Hex("E97864"), Gold = Hex("EACB86");
        public static Color Hex(string value) { ColorUtility.TryParseHtmlString("#" + value, out var c); return c; }
        public static Color Shade(Color a, float t) => Color.Lerp(a, Ink, t);
        public static Color Light(Color a, float t) => Color.Lerp(a, Cream, t);
        public static Color Alpha(Color a, float alpha) { a.a = alpha; return a; }
    }
}
