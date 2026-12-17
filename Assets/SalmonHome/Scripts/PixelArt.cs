using System;
using System.Collections.Generic;
using UnityEngine;

namespace SalmonHome
{
    // All imagery is original. Integer drawing preserves a consistent pixel grid.
    public static class PixelArt
    {
        public const int PPU = 32;
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        public class Canvas
        {
            public readonly int w, h;
            public readonly Color32[] data;
            public Canvas(int width, int height) { w = width; h = height; data = new Color32[w * h]; }
            public void Dot(int x, int y, Color c) { if (x >= 0 && y >= 0 && x < w && y < h) data[y * w + x] = c; }
            public void Box(int x, int y, int width, int height, Color c)
            { for (int j = Mathf.Max(0, y); j < Mathf.Min(h, y + height); j++) for (int i = Mathf.Max(0, x); i < Mathf.Min(w, x + width); i++) data[j * w + i] = c; }
            public void Ellipse(int x, int y, int rx, int ry, Color c)
            { for (int j = -ry; j <= ry; j++) for (int i = -rx; i <= rx; i++) if (i * i / (float)(rx * rx) + j * j / (float)(ry * ry) <= 1) Dot(x + i, y + j, c); }
            public void Line(int x, int y, int tx, int ty, Color c, int thickness = 1)
            { int n = Mathf.Max(Mathf.Abs(tx - x), Mathf.Abs(ty - y)); for (int i = 0; i <= n; i++) Box(Mathf.RoundToInt(Mathf.Lerp(x, tx, n == 0 ? 0 : (float)i / n)), Mathf.RoundToInt(Mathf.Lerp(y, ty, n == 0 ? 0 : (float)i / n)), thickness, thickness, c); }
            public void Poly(Color c, params Vector2Int[] p)
            {
                int min = h, max = 0;
                foreach (var v in p) { min = Mathf.Min(min, v.y); max = Mathf.Max(max, v.y); }
                var crossings = new List<int>();
                for (int y = Mathf.Max(0, min); y <= Mathf.Min(h - 1, max); y++)
                {
                    crossings.Clear();
                    for (int i = 0; i < p.Length; i++) { var a = p[i]; var b = p[(i + 1) % p.Length]; if ((a.y <= y && b.y > y) || (b.y <= y && a.y > y)) crossings.Add(Mathf.RoundToInt(a.x + (float)(y - a.y) * (b.x - a.x) / (b.y - a.y))); }
                    crossings.Sort(); for (int i = 0; i + 1 < crossings.Count; i += 2) Box(crossings[i], y, crossings[i + 1] - crossings[i] + 1, 1, c);
                }
            }
            public Sprite Sprite(string name, Vector2? pivot = null)
            {
                var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                t.SetPixels32(data); t.Apply(false, false);
                var s = UnityEngine.Sprite.Create(t, new Rect(0, 0, w, h), pivot ?? new Vector2(.5f, .5f), PPU, 0, SpriteMeshType.FullRect); s.name = name; return s;
            }
        }
        static Vector2Int V(int x, int y) => new Vector2Int(x, y);
        public static Sprite Get(string key)
        {
            if (cache.TryGetValue(key, out var found) && found) return found;
            var authored = Resources.Load<Sprite>("SalmonArt/" + key);
            if (authored) { cache[key] = authored; return authored; }
            Sprite s;
            if (key.StartsWith("Fish")) s = Fish(int.Parse(key.Substring(4)));
            else if (key.StartsWith("Rock")) s = Rock(int.Parse(key.Substring(4)));
            else if (key.StartsWith("Pine")) s = Pine(int.Parse(key.Substring(4)));
            else if (key == "Sky") s = Sky();
            else if (key == "Mountain") s = Mountain();
            else if (key == "Water") s = Water();
            else if (key == "Fall") s = Fall();
            else if (key == "Bed") s = Bed();
            else if (key == "Reed") s = Reed();
            else if (key == "Log") s = Log();
            else if (key == "Bird") s = Bird();
            else if (key == "Wave") s = Wave();
            else { var c = new Canvas(2, 2); c.Box(0, 0, 2, 2, Palette.Cream); s = c.Sprite(key); }
            cache[key] = s; return s;
        }
        static Sprite Fish(int frame)
        {
            var c = new Canvas(72, 36); int sway = new[] { -2, 0, 2, 0 }[frame % 4];
            c.Poly(Palette.Ink, V(20, 17), V(3, 28 + sway), V(5, 18 + sway), V(2, 6 + sway), V(22, 13));
            c.Poly(Palette.Shade(Palette.Coral, .25f), V(20, 17), V(5, 26 + sway), V(8, 18 + sway), V(5, 8 + sway), V(23, 14));
            c.Line(6, 23 + sway, 19, 17, Palette.Coral); c.Line(5, 10 + sway, 20, 16, Palette.Coral);
            c.Poly(Palette.Ink, V(27, 24), V(32, 32), V(43, 30), V(47, 24));
            c.Poly(Palette.Shade(Palette.Coral, .3f), V(30, 25), V(34, 30), V(42, 28), V(44, 24));
            c.Ellipse(37, 18, 23, 10, Palette.Ink); c.Ellipse(37, 18, 22, 8, Palette.Coral);
            c.Ellipse(33, 22, 15, 4, Palette.Light(Palette.Coral, .24f));
            c.Ellipse(38, 12, 18, 3, Palette.Shade(Palette.Coral, .28f));
            c.Line(22, 13, 48, 13, Palette.Light(Palette.Coral, .34f));
            c.Poly(Palette.Ink, V(48, 26), V(58, 26), V(68, 21), V(70, 17), V(64, 16), V(68, 12), V(58, 9), V(47, 12));
            c.Poly(Palette.Moss, V(49, 24), V(58, 24), V(66, 20), V(68, 18), V(60, 16), V(65, 13), V(57, 11), V(49, 14));
            c.Ellipse(56, 21, 5, 3, Palette.Light(Palette.Moss, .2f));
            c.Line(49, 23, 51, 14, Palette.Shade(Palette.Moss, .4f));
            c.Line(60, 16, 68, 17, Palette.Ink); c.Line(61, 13, 65, 14, Palette.Light(Palette.Moss, .5f));
            c.Ellipse(61, 21, 3, 3, Palette.Ink); c.Ellipse(61, 21, 2, 2, Palette.Gold); c.Box(62, 20, 1, 2, Palette.Ink); c.Dot(61, 22, Palette.Cream);
            c.Poly(Palette.Ink, V(38, 16), V(47, 14), V(41, 7), V(36, 8));
            c.Poly(Palette.Shade(Palette.Coral, .3f), V(39, 15), V(45, 14), V(41, 9), V(38, 9));
            c.Poly(Palette.Shade(Palette.Coral, .4f), V(23, 11), V(28, 5), V(33, 10));
            return c.Sprite("SockeyeSwim" + frame);
        }
        static Sprite Rock(int seed)
        {
            var r = new System.Random(80 + seed); var c = new Canvas(96, 80);
            c.Poly(Palette.Ink, V(4, 0), V(0, 24), V(12, 53), V(36, 70), V(68, 73), V(86, 54), V(95, 18), V(89, 0));
            c.Poly(Palette.Shade(Palette.Mist, .53f), V(6, 0), V(3, 24), V(15, 51), V(36, 67), V(67, 70), V(83, 52), V(92, 18), V(87, 0));
            c.Poly(Palette.Shade(Palette.Mist, .28f), V(8, 25), V(17, 50), V(37, 64), V(61, 67), V(55, 50), V(32, 35));
            c.Poly(Palette.Shade(Palette.Mist, .65f), V(58, 0), V(53, 32), V(65, 58), V(81, 49), V(90, 16), V(86, 0));
            c.Line(13, 50, 35, 65, Palette.Light(Palette.Mist, .14f), 2); c.Line(35, 65, 62, 67, Palette.Mist, 2);
            c.Line(31, 9, 27, 30, Palette.Ink); c.Line(27, 30, 35, 40, Palette.Ink);
            for (int i = 0; i < 120; i++) { int x = r.Next(10, 82), y = r.Next(4, 56); if (c.data[y * c.w + x].a > 0) c.Box(x, y, r.Next(1, 5), 1, Palette.Shade(Palette.Mist, .35f + (float)r.NextDouble() * .4f)); }
            for (int i = 0; i < 18; i++) { int x = 16 + i * 4; int y = 53 + (int)(Math.Sin(i * .18) * 12); c.Box(x, y, 6, r.Next(3, 8), Palette.Shade(Palette.Moss, .17f)); c.Box(x, y + 3, 5, 2, Palette.Light(Palette.Moss, .2f)); }
            return c.Sprite("MossyRock" + seed, new Vector2(.5f, 0));
        }
        static Sprite Pine(int seed)
        {
            var c = new Canvas(112, 240); var r = new System.Random(seed + 500);
            c.Box(52, 0, 9, 208, Palette.Shade(Palette.Moss, .67f)); c.Box(53, 0, 2, 207, Palette.Shade(Palette.Moss, .37f));
            for (int n = 0; n < 15; n++)
            { int y = 27 + n * 13, half = 48 - n * 3, h = 46 - n; var shade = Palette.Shade(Palette.Moss, .17f + (n % 3) * .13f);
                c.Poly(Palette.Ink, V(54, y + h + 9), V(53 - half, y + 3), V(56 + half, y));
                c.Poly(shade, V(54, y + h + 7), V(56 - half, y + 5), V(52 + half, y + 3));
                c.Line(55 - half + 4, y + 8, 54, y + h, Palette.Light(shade, .08f), 2);
                for (int j = 0; j < 10; j++) c.Box(54 + r.Next(-half + 3, half - 2), y + r.Next(3, 14), 3, 2, Palette.Shade(shade, .14f));
            }
            return c.Sprite("Cedar" + seed, new Vector2(.5f, 0));
        }
        static Sprite Sky()
        {
            var c = new Canvas(32, 256);
            for (int y = 0; y < 256; y++) { var v = Color.Lerp(Palette.Mist, Palette.Light(Palette.Mist, .65f), y / 255f); c.Box(0, y, 32, 1, v); }
            return c.Sprite("DawnSky");
        }
        static Sprite Mountain()
        {
            var c = new Canvas(640, 224); var r = new System.Random(33);
            for (int x = 0; x < 640; x++) { int top = 55 + (int)(Math.Sin(x * .011) * 38 + Math.Sin(x * .026) * 18 + Math.Sin(x * .063) * 4); c.Box(x, 0, 1, top + 55, Palette.Light(Palette.River, .4f)); }
            for (int x = 0; x < 640; x += r.Next(11, 23)) { int y = 60 + r.Next(-20, 10); int h = r.Next(28, 78); c.Poly(Palette.Light(Palette.River, .23f), V(x, y + h), V(x - 14, y), V(x + 13, y)); c.Box(x - 1, 0, 2, y + 5, Palette.Light(Palette.River, .23f)); }
            return c.Sprite("MistRidge", new Vector2(.5f, 0));
        }
        static Sprite Water()
        {
            var c = new Canvas(64, 128);
            for (int y = 0; y < 128; y++) c.Box(0, y, 64, 1, Palette.Alpha(Color.Lerp(Palette.Deep, Palette.River, y / 127f), .92f));
            return c.Sprite("RiverWater");
        }
        static Sprite Fall()
        {
            var c = new Canvas(48, 96); var r = new System.Random(44);
            c.Box(0, 0, 48, 96, Palette.River);
            for (int i = 0; i < 45; i++) c.Box(r.Next(0, 48), r.Next(0, 96), r.Next(1, 4), r.Next(8, 36), Palette.Light(Palette.River, .25f + (float)r.NextDouble() * .55f));
            c.Box(1, 0, 2, 96, Palette.Mist); c.Box(44, 0, 2, 96, Palette.Mist); return c.Sprite("Waterfall");
        }
        static Sprite Bed()
        {
            var c = new Canvas(256, 96); var r = new System.Random(17); c.Box(0, 0, 256, 96, Palette.Ink);
            for (int i = 0; i < 300; i++) { int x = r.Next(256), y = r.Next(96), rx = r.Next(3, 11), ry = r.Next(2, 6); var col = Palette.Shade(Palette.Mist, .35f + (float)r.NextDouble() * .45f); c.Ellipse(x, y, rx, ry, Palette.Shade(col, .3f)); c.Ellipse(x, y + 1, rx - 1, ry - 1, col); c.Line(x - rx + 2, y + ry - 1, x + 2, y + ry, Palette.Light(col, .08f)); }
            return c.Sprite("Riverbed", new Vector2(.5f, 1));
        }
        static Sprite Reed()
        {
            var c = new Canvas(40, 56);
            for (int i = 0; i < 8; i++) { int x = 8 + i * 3; int top = 26 + (i * 13 % 28); c.Line(20, 0, x, top, Palette.Moss, 2); c.Line(20, 6, x - 7, top - 8, Palette.Shade(Palette.Moss, .25f)); c.Box(x, top - 8, 3, 9, Palette.Shade(Palette.Gold, .28f)); }
            return c.Sprite("RiverReeds", new Vector2(.5f, 0));
        }
        static Sprite Log()
        {
            var c = new Canvas(144, 40); c.Box(2, 10, 138, 20, Palette.Ink); c.Box(4, 12, 135, 16, Palette.Shade(Palette.Gold, .6f));
            c.Line(7, 25, 138, 25, Palette.Shade(Palette.Gold, .22f), 2); c.Line(12, 16, 130, 16, Palette.Ink);
            c.Ellipse(136, 20, 7, 9, Palette.Gold); c.Ellipse(136, 20, 5, 6, Palette.Shade(Palette.Gold, .35f)); c.Ellipse(136, 20, 2, 3, Palette.Gold);
            c.Poly(Palette.Shade(Palette.Gold, .5f), V(50, 28), V(57, 39), V(62, 37), V(58, 27));
            c.Box(15, 28, 78, 3, Palette.Moss); c.Box(20, 30, 22, 2, Palette.Light(Palette.Moss, .2f)); return c.Sprite("FallenCedar");
        }
        static Sprite Bird()
        { var c = new Canvas(80, 40); c.Poly(Palette.Ink, V(38, 17), V(9, 35), V(0, 32), V(22, 22), V(36, 11), V(42, 12), V(56, 26), V(79, 31), V(71, 35), V(44, 20)); c.Box(35, 12, 9, 10, Palette.Shade(Palette.Gold, .4f)); c.Box(40, 19, 8, 5, Palette.Cream); c.Box(47, 19, 4, 2, Palette.Gold); return c.Sprite("RiverEagle"); }
        static Sprite Wave()
        { var c = new Canvas(128, 8); for (int x = 0; x < 128; x++) { int y = 3 + Mathf.RoundToInt(Mathf.Sin(x * Mathf.PI / 32) * 1.3f); c.Box(x, y, 1, 2, Palette.Mist); if (x % 24 < 12) c.Dot(x, y + 2, Palette.Cream); } return c.Sprite("SurfaceRipple"); }
    }
}
