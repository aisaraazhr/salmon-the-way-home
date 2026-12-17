using System.Collections.Generic;
using UnityEngine;

namespace SalmonHome
{
    // Native sprite regions keep the scanned paint intact and remove empty import margins.
    public static class PaintedArt
    {
        [System.Serializable]
        public class Profile
        {
            public int x, y, width, height;
            public Vector2 pivot;
            public float[] surface;
        }
        static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        public static Profile GetProfile(string key)
        {
            var text = Resources.Load<TextAsset>("PaintedArt/" + key + "Profile");
            return text ? JsonUtility.FromJson<Profile>(text.text) : null;
        }
        public static Sprite Get(string key)
        {
            if (sprites.TryGetValue(key, out var found) && found) return found;
            var profile = GetProfile(key); var texture = Resources.Load<Texture2D>("PaintedArt/" + key);
            if (!texture || profile == null) return null;
            var sprite = Sprite.Create(texture, new Rect(profile.x, profile.y, profile.width, profile.height),
                profile.pivot, 100, 0, SpriteMeshType.FullRect);
            sprite.name = "Painted" + key; sprites[key] = sprite; return sprite;
        }
        public static Sprite Surface()
        {
            if (sprites.TryGetValue("WaterSurface", out var found) && found) return found;
            var water = Get("Water"); if (!water) return null;
            const float fraction = .18f;
            var rect = water.rect; rect.y += rect.height * (1 - fraction); rect.height *= fraction;
            float pivot = (water.pivot.y / water.rect.height - (1 - fraction)) / fraction;
            var sprite = Sprite.Create(water.texture, rect, new Vector2(.5f, Mathf.Clamp01(pivot)), 100, 0, SpriteMeshType.FullRect);
            sprite.name = "PaintedWaterSurface"; sprites["WaterSurface"] = sprite; return sprite;
        }
        public static SpriteRenderer Draw(string name, Sprite sprite, Vector2 position, Vector2 size,
            int order, Color? color = null, Transform parent = null, bool preserveAspect = true)
        {
            Vector2 scale = new Vector2(size.x / sprite.bounds.size.x, size.y / sprite.bounds.size.y);
            if (preserveAspect) scale = Vector2.one * Mathf.Min(scale.x, scale.y);
            return RiverWorld.Draw(name, sprite, position, scale, order, color, parent);
        }
        public static Sprite HorizontalSlice(string key, float fraction)
        {
            var source = Get(key); if (fraction >= .999f) return source;
            string cacheKey = key + "Slice" + fraction.ToString("F3", System.Globalization.CultureInfo.InvariantCulture);
            if (sprites.TryGetValue(cacheKey, out var found) && found) return found;
            var rect = source.rect; rect.width *= fraction;
            var sprite = Sprite.Create(source.texture, rect, new Vector2(.5f, source.pivot.y / source.rect.height), 100, 0, SpriteMeshType.FullRect);
            sprite.name = "Painted" + cacheKey; sprites[cacheKey] = sprite; return sprite;
        }
        public static void WaterReach(float start, float end, float surface, Transform parent)
        {
            // Keep the user's painted water, softened enough to see the riverbed.
            var profile = GetProfile("Water");
            for (float x = start; x < end - .01f; x += 8)
            {
                float width = Mathf.Min(8, end - x); var sprite = HorizontalSlice("Water", width / 8);
                var position = new Vector2(x + width / 2, surface);
                var size = new Vector2(width, 4 / profile.pivot.y);
                Draw("DeepRiver", sprite, position, size, -15, new Color(1, 1, 1, .3f), parent, false);
                Draw("WaterVeil", sprite, position, size, 21, new Color(1, 1, 1, .07f), parent, false);
            }
        }
        public static Sprite Flat()
        {
            if (sprites.TryGetValue("Flat", out var found) && found) return found;
            var canvas = new PixelArt.Canvas(2, 2); canvas.Box(0, 0, 2, 2, Color.white);
            var sprite = canvas.Sprite("PlainColor"); sprites["Flat"] = sprite; return sprite;
        }
        public static float GroundSurface(float x, float start, float tileWidth, float top, float soilDepth)
        {
            var profile = GetProfile("Ground"); if (profile == null) return top;
            float sample = Mathf.Repeat(x - start, tileWidth) / tileWidth * (profile.surface.Length - 1);
            int left = Mathf.FloorToInt(sample), right = Mathf.Min(left + 1, profile.surface.Length - 1);
            float edge = Mathf.Lerp(profile.surface[left], profile.surface[right], sample - left);
            return top + (edge - profile.pivot.y) * soilDepth / profile.pivot.y;
        }
        public static float BedY(float x)
        {
            foreach (var reach in RiverWorld.Reaches)
                if (x < reach.end) return GroundSurface(x, reach.start, 8, reach.level - 3.5f, 2.3f);
            return RiverWorld.Surface(x) - 3.5f;
        }
    }
}
