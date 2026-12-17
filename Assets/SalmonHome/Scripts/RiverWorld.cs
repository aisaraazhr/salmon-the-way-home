using System.Collections.Generic;
using UnityEngine;

namespace SalmonHome
{
    public class RiverWorld : MonoBehaviour
    {
        public struct Reach { public float start, end, level; public Reach(float s, float e, float l) { start = s; end = e; level = l; } }
        public static readonly Reach[] Reaches = { new Reach(-28, 32, .5f), new Reach(32, 64, 2.7f), new Reach(64, 96, 5f), new Reach(96, 150, 6.8f) };
        public static readonly float[] RestSpots = { 20, 49, 81, 111 };
        public const float Goal = 124;
        readonly List<Transform> parallax = new List<Transform>();
        readonly List<float> parallaxFactors = new List<float>();
        readonly List<SpriteRenderer> waves = new List<SpriteRenderer>();
        readonly List<SpriteRenderer> currentLines = new List<SpriteRenderer>();
        readonly List<SpriteRenderer> sparks = new List<SpriteRenderer>();
        readonly List<Vector3> sparkOrigins = new List<Vector3>();
        readonly List<Transform> falls = new List<Transform>();
        readonly List<Vector3> fallScales = new List<Vector3>();
        Transform bird;
        PaintedBackdrop paintedBackdrop;
        public Vector2 BirdPosition => bird ? (Vector2)bird.position : new Vector2(-100, -100);
        public static float Surface(float x) { for (int i = 0; i < Reaches.Length; i++) if (x < Reaches[i].end) return Reaches[i].level; return Reaches[3].level; }
        public static bool InRest(float x) { foreach (float spot in RestSpots) if (Mathf.Abs(x - spot) < 2.1f) return true; return x >= 122; }
        public static float CurrentStrength(float x, float time)
        {
            if (InRest(x)) return .12f;
            float strength = x < 32 ? 2.2f : x < 64 ? 2.6f : x < 96 ? 3f : 3.5f;
            // The final rapids surge, then ease: still always slower than upstream swimming.
            if (x >= 114 && x < 122) strength += .6f * (.5f + .5f * Mathf.Sin(time * 1.8f));
            return strength;
        }
        public static SpriteRenderer Draw(string name, Sprite sprite, Vector2 position, Vector2 scale, int order, Color? tint = null, Transform parent = null)
        {
            var o = new GameObject(name); o.transform.SetParent(parent); o.transform.position = position; o.transform.localScale = new Vector3(scale.x, scale.y, 1);
            var sr = o.AddComponent<SpriteRenderer>(); sr.sprite = sprite; sr.sortingOrder = order;
            var material = Resources.Load<Material>("SalmonSprite"); if (material) sr.sharedMaterial = material;
            if (tint.HasValue) sr.color = tint.Value;
            return sr;
        }
        public static void Solid(Vector2 center, Vector2 size, Transform parent, bool hurts = false)
        {
            var o = new GameObject(hurts ? "SolidObstacle" : "RiverBoundary"); o.transform.SetParent(parent); o.transform.position = center; o.AddComponent<BoxCollider2D>().size = size;
        }
        public void Build()
        {
            var rng = new System.Random(982);
            if (Resources.Load<Sprite>("PaintedArt/Sky"))
            {
                paintedBackdrop = new GameObject("PaintedLandscape").AddComponent<PaintedBackdrop>();
                paintedBackdrop.transform.SetParent(transform, false); paintedBackdrop.Initialize();
                // Preserve the obstacle and decoration random sequence from the original forest.
                for (int i = 0; i < 3 * 71 * 2; i++) rng.NextDouble();
            }
            else
            {
            var sky = Draw("DawnSky", PixelArt.Get("Sky"), new Vector2(0, 4), new Vector2(80, 5), -100, parent: transform);
            sky.transform.SetParent(MakeParallax("SkyLayer", 0));
            var sunParent = MakeParallax("Sunlight", .05f);
            var disc = new PixelArt.Canvas(112, 112); disc.Ellipse(56, 56, 55, 55, Palette.Alpha(Palette.Cream, .1f)); disc.Ellipse(56, 56, 43, 43, Palette.Alpha(Palette.Cream, .15f)); disc.Ellipse(56, 56, 29, 29, Palette.Gold);
            Draw("AutumnSun", disc.Sprite("AutumnSun"), new Vector2(9, 5.7f), Vector2.one, -95, parent: sunParent);
            var ridge = MakeParallax("FarRidge", .13f);
            for (int i = -2; i < 3; i++) Draw("MistyMountains", PixelArt.Get("Mountain"), new Vector2(i * 20, -.5f), new Vector2(1, 1.2f), -90, parent: ridge);
            for (int layer = 0; layer < 3; layer++)
            {
                var root = MakeParallax("ForestDepth" + layer, .2f + layer * .18f);
                for (int i = -6; i < 65; i++)
                {
                    float x = i * (layer == 2 ? 3.5f : 2.8f) + (float)rng.NextDouble() * 2;
                    float s = .52f + layer * .16f + (float)rng.NextDouble() * .32f;
                    var tint = Color.Lerp(Palette.Light(Palette.River, .45f), Palette.Deep, layer / 3f);
                    Draw("CedarSilhouette", PixelArt.Get("Pine" + (i & 3)), new Vector2(x, -.25f - layer * .3f), new Vector2(s, s), -80 + layer * 10, tint, root);
                }
            }
            }
            var waterTint = Color.white;
            if (Resources.Load<Sprite>("PaintedArt/Bank")) waterTint.a = .72f;
            var paintedWater = PaintedArt.Get("Water");
            var ground = PaintedArt.Get("Ground");
            var grass = PaintedArt.Get("Grass");
            var surfacePaint = PaintedArt.Surface();
            foreach (var reach in Reaches)
            {
                float len = reach.end - reach.start;
                if (paintedWater) PaintedArt.WaterReach(reach.start, reach.end, reach.level, transform);
                else Draw("DeepRiver", PixelArt.Get("Water"), new Vector2((reach.start + reach.end) / 2, reach.level - 2), new Vector2(len / 2, 1), -15, waterTint, transform);
                Solid(new Vector2((reach.start + reach.end) / 2, reach.level - 4.3f), new Vector2(len, 1.4f), transform);
                for (float x = reach.start; x < reach.end; x += 8)
                {
                    if (ground)
                    {
                        float width = Mathf.Min(8, reach.end - x);
                        PaintedArt.Draw("GravelBed", PaintedArt.HorizontalSlice("Ground", width / 8), new Vector2(x + width / 2, reach.level - 3.5f),
                            new Vector2(width, 2.3f / PaintedArt.GetProfile("Ground").pivot.y), 14,
                            new Color(.55f, .72f, .76f), transform, false);
                    }
                    else Draw("GravelBed", PixelArt.Get("Bed"), new Vector2(x + 4, reach.level - 3.5f), Vector2.one, 14, parent: transform);
                    if (x > 0)
                    {
                        if (grass) PaintedArt.Draw("SubmergedReeds", grass, new Vector2(x + 1.6f, PaintedArt.BedY(x + 1.6f) - .05f),
                            new Vector2(.95f, 1.3f), 15, new Color(.62f, .82f, .8f), transform);
                        else Draw("SubmergedReeds", PixelArt.Get("Reed"), new Vector2(x + 1.6f, reach.level - 3.55f), new Vector2(.7f, .7f), 15, Palette.Shade(Palette.Moss, .15f), transform);
                    }
                }
                for (float x = reach.start; x < reach.end - 1; x += 4)
                    waves.Add(surfacePaint ? PaintedArt.Draw("SurfaceRipple", surfacePaint, new Vector2(x + 2, reach.level),
                        new Vector2(4, .22f), 25, new Color(1, 1, 1, .9f), transform, false)
                        : Draw("SurfaceRipple", PixelArt.Get("Wave"), new Vector2(x + 2, reach.level), Vector2.one, 25, parent: transform));
                // Preserve random placement of later decorations without drawing current streaks.
                for (int i = 0; i < 45 * 3; i++) rng.NextDouble();
            }
            for (int i = 1; i < Reaches.Length; i++)
            {
                float x = Reaches[i].start, top = Reaches[i].level, low = Reaches[i - 1].level;
                var ledgeRock = PaintedArt.Get(i % 2 == 0 ? "Rock2" : "Rock1");
                if (ledgeRock) PaintedArt.Draw("MossyFallLedge", ledgeRock, new Vector2(x + .75f, top - 5.2f), new Vector2(3, 5.5f), 7, Color.white, transform, false);
                else Draw("MossyFallLedge", PixelArt.Get("Rock" + i), new Vector2(x + .75f, top - 5.2f), new Vector2(1.0f, 2.2f), 7, parent: transform);
                Solid(new Vector2(x + .6f, top - 3.6f), new Vector2(1.35f, 6.65f), transform);
                var fallPaint = PaintedArt.Get("Waterfall");
                var fall = fallPaint ? PaintedArt.Draw("LivingWaterfall", fallPaint,
                    new Vector2(x - .26f, (top + low) / 2 - .12f), new Vector2(1.6f, top - low + .65f),
                    18, new Color(1, 1, 1, .92f), transform, false)
                    : Draw("LivingWaterfall", PixelArt.Get("Fall"), new Vector2(x - .26f, (top + low) / 2), new Vector2(.58f, (top - low + .1f) / 3), 18, parent: transform);
                falls.Add(fall.transform); fallScales.Add(fall.transform.localScale);
                if (!fallPaint) Draw("FallFoam", PixelArt.Get("Wave"), new Vector2(x - .5f, low + .03f), new Vector2(.5f, 2), 26, parent: transform);
            }
            Obstacle(12, .65f, false); Obstacle(25, .32f, true); Obstacle(43, .8f, false); Obstacle(57, .45f, true);
            Obstacle(73, .85f, false); Obstacle(90, .4f, true); Obstacle(105, .7f, false);
            Obstacle(16, .3f, true); Obstacle(28, .7f, false);
            Obstacle(39, .35f, true); Obstacle(53, .8f, false);
            Obstacle(71, .35f, true); Obstacle(86, .85f, false);
            // Two tighter obstacle groups frame the last resting eddy before the spawning gravel.
            Obstacle(103, .4f, true); Obstacle(108, .85f, false);
            Obstacle(115, .5f, true); Obstacle(120, .9f, false);
            foreach (float x in RestSpots)
            {
                var s = Surface(x);
                if (grass) PaintedArt.Draw("EddyMarker", grass, new Vector2(x + 1.6f, s - .15f), new Vector2(1.0f, 1.6f), 17, Color.white, transform);
                else Draw("EddyMarker", PixelArt.Get("Reed"), new Vector2(x + 1.6f, s - .15f), new Vector2(.9f, .9f), 17, parent: transform);
            }
            for (int i = 0; i < 9; i++)
            {
                float x = 118 + i * 1.4f; var rock = PaintedArt.Get(i % 2 == 0 ? "Rock1" : "Rock2");
                if (rock) PaintedArt.Draw("SpawningGravel", rock, new Vector2(x, PaintedArt.BedY(x) - .08f), new Vector2(1.0f, .6f), 16, new Color(.8f, .9f, .88f), transform);
                else Draw("SpawningGravel", PixelArt.Get("Rock" + (i % 4)), new Vector2(x, 4.1f), new Vector2(.5f, .55f), 4, Palette.Light(Palette.Gold, .05f), transform);
            }
            BuildEggNests();
            var eagle = PaintedArt.Get("Eagle");
            var eagleRenderer = eagle ? PaintedArt.Draw("FishingEagle", eagle, new Vector2(85, 9), new Vector2(2.5f, 2.5f), 35, Color.white, transform)
                : Draw("FishingEagle", PixelArt.Get("Bird"), new Vector2(85, 9), Vector2.one, 35, parent: transform);
            eagleRenderer.flipX = eagle; bird = eagleRenderer.transform;
            for (int i = 0; i < 20; i++)
            {
                var pos = new Vector2((float)rng.NextDouble() * 156 - 10, (float)rng.NextDouble() * 8 + Surface(i * 1.7f) - 2);
                var sr = Draw("DriftingPollen", PixelArt.Get("Pixel"), pos, new Vector2(.4f, .4f), 32, Palette.Alpha(Palette.Mist, .15f), transform); sparks.Add(sr); sparkOrigins.Add(pos);
            }
            // Close foreground details establish depth without obstructing the route.
            for (int i = 0; i < 18; i++)
            {
                float x = i * 9f - 4; var rock = PaintedArt.Get(i % 2 == 0 ? "Rock1" : "Rock2");
                if (rock) PaintedArt.Draw("NearBankStone", rock, new Vector2(x, Surface(x) - 4.3f), new Vector2(4, 1.5f), 40, new Color(.34f, .5f, .48f), transform);
                else Draw("NearBankStone", PixelArt.Get("Rock" + (i % 4)), new Vector2(x, Surface(x) - 4.3f), new Vector2(1.4f, .6f), 40, Palette.Shade(Palette.Moss, .4f), transform);
            }
            Solid(new Vector2(-3, -1), new Vector2(1, 30), transform);
            Solid(new Vector2(135, 5), new Vector2(1, 30), transform);
        }
        Transform MakeParallax(string name, float factor)
        { var t = new GameObject(name).transform; t.SetParent(transform); parallax.Add(t); parallaxFactors.Add(factor); return t; }
        void BuildEggNests()
        {
            var egg = PaintedArt.Get("Egg"); if (!egg) return;
            var rng = new System.Random(881);
            for (int nest = 0; nest < 3; nest++)
                for (int row = 0; row < 3; row++)
                    for (int column = 0; column < 8; column++)
                    {
                        float x = 123.8f + nest * 2.65f + (column - 3.5f) * .27f + (row % 2) * .12f + ((float)rng.NextDouble() - .5f) * .05f;
                        float size = .22f + (float)rng.NextDouble() * .1f;
                        float y = PaintedArt.BedY(x) + size / 2 + row * .19f;
                        var sr = PaintedArt.Draw("SalmonEggNest", egg, new Vector2(x, y), Vector2.one * size,
                            17 + row, Color.white, transform);
                        sr.flipX = rng.NextDouble() > .5;
                        sr.transform.rotation = Quaternion.Euler(0, 0, ((float)rng.NextDouble() - .5f) * 25);
                    }
        }
        void Obstacle(float x, float height, bool log)
        {
            float s = Surface(x);
            if (log)
            {
                var wood = PaintedArt.Get("Wood");
                var sr = wood ? PaintedArt.Draw("FallenCedar", wood, new Vector2(x, s + .04f), new Vector2(2.65f, 1.1f), 16, Color.white, transform, false)
                    : Draw("FallenCedar", PixelArt.Get("Log"), new Vector2(x, s + .04f), new Vector2(.58f, .8f), 16, parent: transform);
                // Compensate for the scan's diagonal trunk so it rests level on the water.
                sr.transform.rotation = Quaternion.Euler(0, 0, wood ? 8 : 0);
                Solid(new Vector2(x, s + .04f), new Vector2(2.2f, .45f), transform, true);
            }
            else
            {
                var rock = PaintedArt.Get((int)x % 2 == 0 ? "Rock1" : "Rock2");
                if (rock) PaintedArt.Draw("Boulder", rock, new Vector2(x, s - 1.15f), new Vector2(2.1f, 1.75f), 16, Color.white, transform, false);
                else Draw("Boulder", PixelArt.Get("Rock" + ((int)x % 4)), new Vector2(x, s - 1.15f), new Vector2(.7f, .85f), 16, parent: transform);
                var go = new GameObject("BoulderCollision"); go.transform.SetParent(transform); go.transform.position = new Vector2(x, s - .38f); var c = go.AddComponent<CircleCollider2D>(); c.radius = .8f;
            }
        }
        public void Animate(Camera camera)
        {
            float t = Time.unscaledTime;
            if (paintedBackdrop) paintedBackdrop.Follow(camera);
            for (int i = 0; i < parallax.Count; i++) parallax[i].position = new Vector3(camera.transform.position.x * (1 - parallaxFactors[i]), camera.transform.position.y - 1.3f, 0);
            for (int i = 0; i < waves.Count; i++) { var sr = waves[i]; var p = sr.transform.position; p.y = Surface(p.x) + Mathf.Sin(t * 2 + i * .6f) * .025f; sr.transform.position = p; }
            foreach (var sr in currentLines)
            {
                var p = sr.transform.position; int reach = p.x < 32 ? 0 : p.x < 64 ? 1 : p.x < 96 ? 2 : 3;
                p.x -= Time.deltaTime * CurrentStrength(p.x, Time.time) * 1.5f; if (p.x < Reaches[reach].start) p.x = Reaches[reach].end - .02f; sr.transform.position = p;
            }
            for (int i = 0; i < sparks.Count; i++) { var p = sparkOrigins[i]; sparks[i].transform.position = p + new Vector3(Mathf.Sin(t * .18f + i) * .6f, Mathf.Sin(t * .45f + i) * .22f); }
            for (int i = 0; i < falls.Count; i++) { var s = fallScales[i]; s.x *= 1 + Mathf.Sin(t * 19 + i) * .035f; falls[i].localScale = s; }
            if (bird) bird.position = new Vector3(85 + Mathf.Sin(t * .4f) * 3, 7.6f + Mathf.Cos(t * 1.3f) * 2, 0);
        }
    }
}
