using System;
using System.Collections.Generic;
using UnityEngine;

namespace SoulMercenaries
{
    // The elements an effect can be made of (skills pick one from their damage kind; statuses have their own).
    public enum SoulFxPalette { Fire, Ice, Lightning, Arcane, Holy, Dark, Poison, Water, Stone, Blood, Steel, Wind, Beast, Smoke, Soul }

    // Pixel-art effect frames, painted once in code and cached: explosions, rings, slashes, pillars, bolts, beams,
    // breaths, vortices, sigils, smoke, pools, particles — and the status overlays (ice, stone, flames …).
    // Everything is drawn in four shades of its palette, point-filtered, so it sits with the 16-PPU characters.
    public static class SoulFxArt
    {
        public const float Ppu = 32f; // effect pixels are half a character pixel: finer, still pixel art

        static readonly Dictionary<SoulFxPalette, Color[]> Palettes = new Dictionary<SoulFxPalette, Color[]>
        {
            { SoulFxPalette.Fire, Hex("FFF6C0", "FFB030", "F05010", "7A1C10") },
            { SoulFxPalette.Ice, Hex("FFFFFF", "B8F2FF", "58B4F0", "2452A0") },
            { SoulFxPalette.Lightning, Hex("FFFFFF", "FFF590", "A8D4FF", "4060C8") },
            { SoulFxPalette.Arcane, Hex("FFE8FF", "E488FF", "9444E0", "3E1C80") },
            { SoulFxPalette.Holy, Hex("FFFFFF", "FFF2A8", "F4C448", "A07018") },
            { SoulFxPalette.Dark, Hex("D8B0FF", "8844C8", "44146A", "140822") },
            { SoulFxPalette.Poison, Hex("E8FFB8", "98E444", "44A424", "145218") },
            { SoulFxPalette.Water, Hex("F2FFFF", "88D4FF", "3486E4", "123E84") },
            { SoulFxPalette.Stone, Hex("F2EAD4", "B4A484", "746452", "3E3830") },
            { SoulFxPalette.Blood, Hex("FFC8C8", "F44848", "A41424", "4E0812") },
            { SoulFxPalette.Steel, Hex("FFFFFF", "D8E6F4", "8C9CB8", "424C64") },
            { SoulFxPalette.Wind, Hex("FFFFFF", "E6F4FF", "A8C8E8", "6484A8") },
            { SoulFxPalette.Beast, Hex("FFF2D4", "E8A864", "A86430", "52300E") },
            { SoulFxPalette.Smoke, Hex("EEEEF0", "AAAAB2", "66666E", "303036") },
            { SoulFxPalette.Soul, Hex("FAFCFF", "CFE0FF", "8A9EEA", "3A2C6E") },   // 영혼술사: ghost-white going to violet — no green (poison), no purple (mages)
        };

        public static Color[] Colors(SoulFxPalette palette) => Palettes[palette];
        public static Color Main(SoulFxPalette palette) => Palettes[palette][1];

        static Color[] Hex(params string[] codes)
        {
            var colors = new Color[codes.Length];
            for (int i = 0; i < codes.Length; i++) ColorUtility.TryParseHtmlString("#" + codes[i], out colors[i]);
            return colors;
        }

        // A value 0..1 → one of the four shades (or nothing): the pixel-art look.
        static Color Shade(Color[] pal, float v, float alpha = 1)
        {
            if (v > .82f) return WithAlpha(pal[0], alpha);
            if (v > .6f) return WithAlpha(pal[1], alpha);
            if (v > .36f) return WithAlpha(pal[2], alpha);
            if (v > .16f) return WithAlpha(pal[3], alpha * .9f);
            return Color.clear;
        }

        static Color WithAlpha(Color c, float a) { c.a *= Mathf.Clamp01(a); return c; }

        // ── noise ──
        static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263 + seed * 1442695041;
                h = (h ^ (h >> 13)) * 1274126177;
                return ((h ^ (h >> 16)) & 0xffff) / 65535f;
            }
        }

        static float Noise(float x, float y, int seed)
        {
            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
            float fx = x - ix, fy = y - iy;
            fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
            float a = Hash(ix, iy, seed), b = Hash(ix + 1, iy, seed), c = Hash(ix, iy + 1, seed), d = Hash(ix + 1, iy + 1, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        static float Fbm(float x, float y, int seed) => Noise(x, y, seed) * .65f + Noise(x * 2.1f, y * 2.1f, seed + 7) * .35f;

        // ── cache ──
        static readonly Dictionary<string, Sprite[]> cache = new Dictionary<string, Sprite[]>();
        static SoulConeFlowArt flowArt;
        static SoulConeFlowArt FlowArt
        {
            get
            {
                if (flowArt == null) flowArt = Resources.Load<SoulConeFlowArt>("SoulConeFlowArt");
                return flowArt;
            }
        }

        public static Rect ConeFlowRegion(Sprite sprite)
        {
            var art = FlowArt;
            if (art != null)
            {
                int index = Array.IndexOf(art.Fire, sprite);
                if (index >= 0 && index < art.FireRegions.Length) return art.FireRegions[index];
                index = Array.IndexOf(art.Dust, sprite);
                if (index >= 0 && index < art.DustRegions.Length) return art.DustRegions[index];
                index = Array.IndexOf(art.Water, sprite);
                if (index >= 0 && index < art.WaterRegions.Length) return art.WaterRegions[index];
            }
            return new Rect(0, 0, 1, 1);
        }

        static Sprite[] Frames(string key, int width, int height, int frames, Vector2 pivot, Func<int, int, int, Color> paint, bool repeat = false)
        {
            if (cache.TryGetValue(key, out var hit)) return hit;
            var result = new Sprite[frames];
            for (int f = 0; f < frames; f++)
            {
                var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
                {
                    filterMode = FilterMode.Point, wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp, hideFlags = HideFlags.DontUnloadUnusedAsset,
                };
                var pixels = new Color[width * height];
                for (int y = 0; y < height; y++) for (int x = 0; x < width; x++) pixels[y * width + x] = paint(x, y, f);
                texture.SetPixels(pixels);
                texture.Apply();
                result[f] = Sprite.Create(texture, new Rect(0, 0, width, height), pivot, Ppu, 0, SpriteMeshType.FullRect);
                result[f].hideFlags = HideFlags.DontUnloadUnusedAsset;
            }
            cache[key] = result;
            return result;
        }

        static readonly Vector2 Mid = new Vector2(.5f, .5f);
        static float Ease(float t) => 1 - (1 - t) * (1 - t);

        // ── explosions ──
        // A ball of the element: a white flash, a noisy fireball that swells, then breaks into holes and is gone.
        public static Sprite[] Blast(SoulFxPalette palette)
        {
            var pal = Colors(palette);
            const int n = 96, frames = 10;
            var smoke = Colors(SoulFxPalette.Smoke);
            return Frames("blast" + palette, n, n, frames, Mid, (x, y, f) =>
            {
                float t = f / (float)(frames - 1);
                float dx = (x - 47.5f) / 47.5f, dy = (y - 47.5f) / 47.5f, r = Mathf.Sqrt(dx * dx + dy * dy);
                float noise = Fbm(x * .11f + f * .55f, y * .11f - f * .4f, 11);
                float hot = Noise(x * .23f - f * .9f, y * .23f + f * .6f, 29);          // bright knots inside
                float radius = .2f + .74f * Ease(Mathf.Min(1, t * 1.35f));
                float v = (1 - r / radius) * 1.3f + (noise - .5f) * .75f;
                v *= 1.15f - t * .7f;
                v += (hot - .55f) * .5f * (1 - t);
                if (t < .3f) v += Mathf.Clamp01(1 - r / (.38f * (1 - t))) * (1 - t * 3); // the first white flash
                if (t > .45f && noise < (t - .45f) * 1.5f) v *= .2f;                      // it breaks up
                float alpha = 1 - Mathf.Max(0, t - .72f) * 2.8f;
                var c = Shade(pal, v, alpha);
                // a curl of smoke round the fire as it spends itself
                if (c.a <= 0 && t > .25f)
                {
                    float rim = 1 - Mathf.Abs(r - radius * .95f) / (.12f + t * .1f) + (noise - .5f) * .6f;
                    if (rim > .45f) return WithAlpha(smoke[rim > .75f ? 2 : 3], (.55f + .2f * rim) * alpha);
                }
                return c;
            });
        }

        // A ring that runs outward on the ground (drawn round; the ground squashes it).
        public static Sprite[] Nova(SoulFxPalette palette)
        {
            var pal = Colors(palette);
            const int n = 64, frames = 8;
            return Frames("nova" + palette, n, n, frames, Mid, (x, y, f) =>
            {
                float t = f / (float)(frames - 1);
                float dx = (x - 31.5f) / 31.5f, dy = (y - 31.5f) / 31.5f, r = Mathf.Sqrt(dx * dx + dy * dy);
                float angle = Mathf.Atan2(dy, dx);
                float radius = .18f + .8f * Ease(t), width = .2f * (1 - t) + .05f;
                float jag = (Noise(angle * 5 + 20, f * .8f, 3) - .5f) * .12f;
                float v = 1 - Mathf.Abs(r - radius + jag) / width;
                if (r < radius) v = Mathf.Max(v, (1 - t) * .5f * (r / radius) - .05f);
                return Shade(pal, v * (1.1f - t * .5f));
            });
        }

        // ── blades ──
        // A crescent swept from one end to the other, bright at its head, the tail fading; it points right.
        public static Sprite[] Slash(SoulFxPalette palette)
        {
            var pal = Colors(palette);
            const int n = 64, frames = 7;
            return Frames("slash" + palette, n, n, frames, Mid, (x, y, f) =>
            {
                float t = f / (float)(frames - 1);
                float dx = x - 20f, dy = y - 31.5f, r = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg; // -75 … 75 is the arc
                if (a < -80 || a > 80) return Color.clear;
                float head = -75 + 150 * Mathf.Min(1, t * 1.8f);
                if (a > head) return Color.clear;
                float along = Mathf.Clamp01(1 - (head - a) / 150f);
                float thick = 7.5f * Mathf.Sqrt(Mathf.Clamp01(1 - Mathf.Abs(a) / 78f)) * (1 - Mathf.Max(0, t - .55f) * 1.8f);
                float v = 1 - Mathf.Abs(r - 30f) / Mathf.Max(.5f, thick);
                v = v * (.45f + .7f * along) + (r > 30 ? .15f : 0);
                return Shade(pal, v);
            });
        }

        // A full turn of the blade around the body.
        public static Sprite[] Spin(SoulFxPalette palette)
        {
            var pal = Colors(palette);
            const int n = 64, frames = 8;
            return Frames("spin" + palette, n, n, frames, Mid, (x, y, f) =>
            {
                float t = f / (float)(frames - 1);
                float dx = x - 31.5f, dy = y - 31.5f, r = Mathf.Sqrt(dx * dx + dy * dy);
                float a = (Mathf.Atan2(dy, dx) * Mathf.Rad2Deg + 360) % 360;
                float head = 360 * Mathf.Min(1, t * 1.5f);
                float behind = (head - a + 360) % 360;
                if (behind > 300) return Color.clear;
                float along = 1 - behind / 300f;
                float thick = 6f * (.4f + .6f * along) * (1 - Mathf.Max(0, t - .6f) * 2f);
                float v = 1 - Mathf.Abs(r - 26f) / Mathf.Max(.5f, thick);
                return Shade(pal, v * (.4f + .75f * along));
            });
        }

        // ── columns and bolts ──
        public static Sprite[] Pillar(SoulFxPalette palette)
        {
            var pal = Colors(palette);
            const int w = 32, h = 112, frames = 8;
            return Frames("pillar" + palette, w, h, frames, new Vector2(.5f, .06f), (x, y, f) =>
            {
                float t = f / (float)(frames - 1);
                float width = 2 + 11 * Mathf.Sin(Mathf.PI * Mathf.Min(1, t * 1.2f));
                float streak = Noise(x * .7f, y * .06f - f * 1.3f, 5);
                float v = 1 - Mathf.Abs(x - 15.5f) / width + (streak - .5f) * .6f;
                v *= Mathf.Clamp01(1.25f - y / (float)h);                                   // thins toward the top
                float ground = 1 - new Vector2((x - 15.5f) / 15.5f, (y - 6f) / 5f).magnitude; // flare where it hits
                v = Mathf.Max(v, ground * (1.3f - t));
                return Shade(pal, v, 1 - Mathf.Max(0, t - .75f) * 3f);
            });
        }

        // A jagged bolt from left to right (three shapes), stretched between two points by the player.
        public static Sprite[] Bolt()
        {
            var pal = Colors(SoulFxPalette.Lightning);
            const int w = 128, h = 32, frames = 3;
            var paths = new float[frames][];
            var rng = new System.Random(7);
            for (int f = 0; f < frames; f++)
            {
                paths[f] = new float[w];
                float yv = 16, target = 16;
                for (int x = 0; x < w; x++)
                {
                    if (x % 9 == 0) target = 16 + (float)(rng.NextDouble() - .5) * (x < 6 || x > w - 8 ? 2 : 20);
                    yv = Mathf.Lerp(yv, target, .45f);
                    paths[f][x] = yv;
                }
            }
            return Frames("bolt", w, h, frames, new Vector2(0, .5f), (x, y, f) =>
            {
                float d = Mathf.Abs(y - paths[f][x]);
                if (d < .8f) return pal[0];
                if (d < 1.8f) return pal[1];
                if (d < 3.2f) return WithAlpha(pal[2], .8f);
                if (d < 5f) return WithAlpha(pal[3], .45f);
                return Color.clear;
            });
        }

        // A straight streak with a bright head at the right (arrows, spears, bolts of force, a wave).
        public static Sprite[] Beam(SoulFxPalette palette)
        {
            var pal = Colors(palette);
            const int w = 96, h = 20, frames = 6;
            return Frames("beam" + palette, w, h, frames, new Vector2(0, .5f), (x, y, f) =>
            {
                float t = f / (float)(frames - 1);
                float thick = 6.5f * (1 - t) + 1.2f;
                float streak = Noise(x * .12f - f * 1.7f, y * .5f, 9);
                float v = 1 - Mathf.Abs(y - 9.5f) / thick + (streak - .5f) * .5f;
                v *= .55f + .6f * (x / (float)w);                        // brighter toward the head
                if (x > w - 10) v += (1 - Mathf.Abs(y - 9.5f) / 4f) * .6f; // the head
                return Shade(pal, v, 1 - Mathf.Max(0, t - .6f) * 2.5f);
            });
        }

        // A rectangular flow field: the renderer maps its full width/height to distance/angle.
        public static Sprite[] ConeFlow(SoulFxPalette palette)
        {
            var art = FlowArt;
            if (art != null)
            {
                var authored = palette == SoulFxPalette.Fire ? art.Fire : palette == SoulFxPalette.Stone ? art.Dust : palette == SoulFxPalette.Water ? art.Water : null;
                if (authored != null && authored.Length > 0) return authored;
            }
            var pal = Colors(palette);
            const int w = 128, h = 64, frames = 8;
            return Frames("cone_flow" + palette, w, h, frames, new Vector2(0, .5f), (x, y, f) =>
            {
                float along = (x + .5f) / w, across = (y + .5f) / h * 2 - 1;
                float cloud = Fbm(along * 13 - f * .85f, across * 5 + f * .12f, 13);
                float tongues = Mathf.Sin(along * 25 - f * 1.5f + across * 9 + cloud * 4) * .5f + .5f;
                float core = Mathf.Exp(-across * across * 5) * (1 - along * .45f);
                float density = .27f + cloud * .5f + core * .35f + tongues * .16f;
                float ragged = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.12f, .42f, cloud + core * .2f));
                float fade = f < 5 ? .85f : Mathf.Lerp(.85f, .12f, (f - 4) / 3f);
                return Shade(pal, density, ragged * fade);
            });
        }

        // Arms spiralling in (whirlpools, rifts, confusion).
        public static Sprite[] Vortex(SoulFxPalette palette)
        {
            var pal = Colors(palette);
            const int n = 64, frames = 8;
            return Frames("vortex" + palette, n, n, frames, Mid, (x, y, f) =>
            {
                float dx = (x - 31.5f) / 31.5f, dy = (y - 31.5f) / 31.5f, r = Mathf.Sqrt(dx * dx + dy * dy);
                if (r > 1) return Color.clear;
                float angle = Mathf.Atan2(dy, dx);
                float arm = Mathf.Sin(3 * angle + r * 9 - f * (Mathf.PI * 2 / frames) * 2);
                float v = (arm * .5f + .5f) * (1 - r) * 1.5f + (1 - r * 3) * .6f;
                return Shade(pal, v);
            });
        }

        // A magic circle: two rings, runes, a star; it turns (drawn round, laid on the ground).
        public static Sprite[] Sigil(SoulFxPalette palette)
        {
            var pal = Colors(palette);
            const int n = 64, frames = 6;
            return Frames("sigil" + palette, n, n, frames, Mid, (x, y, f) =>
            {
                float dx = x - 31.5f, dy = y - 31.5f, r = Mathf.Sqrt(dx * dx + dy * dy);
                float angle = Mathf.Atan2(dy, dx) + f * (Mathf.PI / 3f / frames);
                float v = 0;
                if (Mathf.Abs(r - 29) < 1.3f) v = .9f;
                else if (Mathf.Abs(r - 22) < .9f) v = .7f;
                else if (r > 22.5f && r < 28.5f)
                {
                    float rune = Mathf.Repeat(angle * 16 / (Mathf.PI * 2), 1);
                    if (rune < .35f && Hash(Mathf.FloorToInt(angle * 16 / (Mathf.PI * 2) + 64), Mathf.FloorToInt(r), 3) > .45f) v = .65f;
                }
                else if (r < 21.5f)
                {
                    // a five-pointed star, turning with the rings: distance to its five chords
                    var local = Rotate(new Vector2(dx, dy), -f * (Mathf.PI / 3f / frames));
                    for (int k = 0; k < 5; k++)
                    {
                        float a1 = Mathf.PI / 2 + k * Mathf.PI * 2 / 5, a2 = a1 + Mathf.PI * 4 / 5;
                        var p1 = new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * 21; var p2 = new Vector2(Mathf.Cos(a2), Mathf.Sin(a2)) * 21;
                        if (DistanceToSegment(local, p1, p2) < .9f) v = Mathf.Max(v, .62f);
                    }
                }
                float pulse = .85f + .15f * Mathf.Sin(f * Mathf.PI * 2 / frames);
                return Shade(pal, v * pulse);
            });
        }

        static Vector2 Rotate(Vector2 v, float a) => new Vector2(v.x * Mathf.Cos(a) - v.y * Mathf.Sin(a), v.x * Mathf.Sin(a) + v.y * Mathf.Cos(a));

        static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude));
            return Vector2.Distance(p, a + ab * t);
        }

        // Billows of smoke that swell and thin out.
        public static Sprite[] Puff(SoulFxPalette palette)
        {
            var pal = Colors(palette);
            const int n = 64, frames = 8;
            return Frames("puff" + palette, n, n, frames, Mid, (x, y, f) =>
            {
                float t = f / (float)(frames - 1);
                float v = 0;
                for (int k = 0; k < 6; k++)
                {
                    float a = k * 1.05f + .4f, spread = 6 + 16 * Ease(t);
                    float cx = 31.5f + Mathf.Cos(a) * spread, cy = 31.5f + Mathf.Sin(a) * spread * .8f + t * 6;
                    float rad = 9 + 6 * Ease(t);
                    float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                    v = Mathf.Max(v, 1 - d / rad);
                }
                float noise = Fbm(x * .2f, y * .2f + f * .4f, 21);
                v = v * 1.2f + (noise - .5f) * .6f - t * .55f;
                return Shade(pal, v, 1 - Mathf.Max(0, t - .6f) * 2.2f);
            });
        }

        // A pool on the ground (flat oval) that bubbles (loops).
        public static Sprite[] Pool(SoulFxPalette palette)
        {
            var pal = Colors(palette);
            const int w = 64, h = 32, frames = 6;
            return Frames("pool" + palette, w, h, frames, Mid, (x, y, f) =>
            {
                float dx = (x - 31.5f) / 31.5f, dy = (y - 15.5f) / 15.5f, r = Mathf.Sqrt(dx * dx + dy * dy);
                float edge = Fbm(Mathf.Atan2(dy, dx) * 2 + 10, 3, 17) * .18f;
                if (r > .92f - edge) return Color.clear;
                float swirl = Fbm(x * .12f + f * .35f, y * .24f - f * .2f, 31);
                float v = .35f + swirl * .45f + (r > .78f - edge ? .25f : 0);
                // bubbles: a few spots that rise and pop in turn
                for (int k = 0; k < 5; k++)
                {
                    int phase = (f + k * 2) % frames;
                    float bx = 10 + Hash(k, 1, 5) * 44, by = 6 + Hash(k, 2, 5) * 18;
                    float br = phase < 3 ? 1 + phase : 0;
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(bx, by));
                    if (br > 0 && Mathf.Abs(d - br) < .7f) v = .95f;
                }
                return Shade(pal, v, .92f);
            });
        }

        // ── blows by weapon kind ──
        // A thrust: a narrow streak that shoots forward to a point and flares there in a four-pointed star (points right).
        public static Sprite[] Pierce(SoulFxPalette palette)
        {
            var pal = Colors(palette);
            const int w = 64, h = 24, frames = 7;
            return Frames("pierce" + palette, w, h, frames, Mid, (x, y, f) =>
            {
                float t = f / (float)(frames - 1);
                float head = 12 + 44 * Ease(Mathf.Min(1, t * 2.4f));
                float dy = Mathf.Abs(y - 11.5f), v = 0;
                if (x <= head)
                {
                    float along = x / head;
                    float thick = .7f + 3.2f * along * (1 - t * .5f);
                    v = (1 - dy / thick) * (.3f + .8f * along) - t * .3f;
                    float back = head - x; // the point: a wedge just behind the head
                    if (back < 8) v = Mathf.Max(v, 1.1f - dy / (back * .45f + .5f) - t * .2f);
                }
                if (t > .25f) // it arrives: a star where the point went in
                {
                    float flash = (1.15f - t) * 7, fx = Mathf.Abs(x - head);
                    float star = Mathf.Max(1 - (fx * .22f + dy * 1.1f) / flash * 1.6f, 1 - (fx * 1.1f + dy * .35f) / flash * 1.6f);
                    v = Mathf.Max(v, star * 1.2f);
                }
                return Shade(pal, v, 1 - Mathf.Max(0, t - .7f) * 3f);
            });
        }

        // A blunt blow: a jagged starburst that slams out, then breaks open from the middle.
        public static Sprite[] Impact(SoulFxPalette palette)
        {
            var pal = Colors(palette);
            const int n = 64, frames = 7;
            return Frames("impact" + palette, n, n, frames, Mid, (x, y, f) =>
            {
                float t = f / (float)(frames - 1);
                float dx = x - 31.5f, dy = y - 31.5f, r = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Atan2(dy, dx) + Mathf.PI;
                int spike = Mathf.FloorToInt(a / (Mathf.PI * 2) * 9);
                float local = Mathf.Repeat(a / (Mathf.PI * 2) * 9, 1);
                float point = Mathf.Pow(1 - Mathf.Abs(local - .5f) * 2, 2.2f) * (.55f + .45f * Hash(spike, 1, 61));
                float reach = 30 * Ease(Mathf.Min(1, t * 2.6f)) * (.42f + .58f * point);
                float v = (1 - r / Mathf.Max(1, reach)) * 1.5f;
                if (r < 9 * (1 - t)) v = 1.2f;                                        // a white heart
                float hollow = 30 * Mathf.Max(0, t - .35f) * 1.5f;
                if (r < hollow) v *= .15f;                                           // it breaks open
                return Shade(pal, v, 1 - Mathf.Max(0, t - .7f) * 3f);
            });
        }

        // Cracks running out from a blow on the ground (drawn round; the ground squashes it).
        public static Sprite[] Crack(SoulFxPalette palette)
        {
            var pal = Colors(palette);
            const int n = 64, frames = 7;
            return Frames("crack" + palette, n, n, frames, Mid, (x, y, f) =>
            {
                float t = f / (float)(frames - 1);
                float dx = x - 31.5f, dy = y - 31.5f, r = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Atan2(dy, dx);
                float v = 0;
                for (int k = 0; k < 7; k++)
                {
                    float ak = k * Mathf.PI * 2 / 7 + Hash(k, 3, 67) * .6f + (Noise(r * .12f, k * 3, 71) - .5f) * .35f;
                    float length = 30 * Ease(Mathf.Min(1, t * 3)) * (.55f + .45f * Hash(k, 5, 67));
                    if (r > length) continue;
                    float turn = Mathf.DeltaAngle(a * Mathf.Rad2Deg, ak * Mathf.Rad2Deg) * Mathf.Deg2Rad;
                    if (Mathf.Cos(turn) <= 0) continue;                                   // its own side only
                    float off = r * Mathf.Abs(Mathf.Sin(turn));
                    float thick = 2.2f * (1 - r / Mathf.Max(1, length)) + .5f;
                    v = Mathf.Max(v, 1 - off / thick);
                }
                if (r < 5) v = Mathf.Max(v, .7f);
                if (v <= 0) return Color.clear;
                // dark cracks with a bright edge where they glow (a fire or a holy palette) — read from the darker shades
                return WithAlpha(v > .6f ? pal[3] : pal[2], (v > .6f ? .95f : .7f) * (1 - Mathf.Max(0, t - .5f) * 2f));
            });
        }

        // Three claw gashes torn in turn from top right to bottom left.
        public static Sprite[] Claw(SoulFxPalette palette)
        {
            var pal = Colors(palette);
            const int n = 64, frames = 8;
            var down = new Vector2(-.6f, -.8f).normalized;
            var across = new Vector2(.8f, -.6f);
            return Frames("claw" + palette, n, n, frames, Mid, (x, y, f) =>
            {
                float t = f / (float)(frames - 1);
                var q = new Vector2(x - 31.5f, y - 31.5f);
                float v = 0;
                for (int i = 0; i < 3; i++)
                {
                    float along = Vector2.Dot(q, down) / 27f;                         // -1 … 1 from the top
                    if (along < -1 || along > 1) continue;
                    float progress = Mathf.Clamp01((t - i * .09f) * 3f);
                    if ((along + 1) * .5f > progress) continue;
                    float side = Vector2.Dot(q, across) - (i - 1) * 11 - (1 - along * along) * 4;
                    float thick = 3.4f * Mathf.Sqrt(Mathf.Max(0, 1 - along * along)) * (1 - Mathf.Max(0, t - .55f) * 2f);
                    float head = 1 - Mathf.Abs((along + 1) * .5f - progress) * 3;
                    v = Mathf.Max(v, (1 - Mathf.Abs(side) / Mathf.Max(.4f, thick)) * (.75f + .4f * Mathf.Clamp01(head)));
                }
                return Shade(pal, v);
            });
        }

        // Two rows of fangs that snap shut on the middle, then let go.
        public static Sprite[] Bite(SoulFxPalette palette)
        {
            var pal = Colors(palette);
            const int n = 64, frames = 9;
            return Frames("bite" + palette, n, n, frames, Mid, (x, y, f) =>
            {
                float t = f / (float)(frames - 1);
                float shut = t < .45f ? Ease(t / .45f) : 1 - Mathf.Max(0, t - .7f) * 1.5f;
                float gap = 26 - 25 * shut;
                float dx = x - 31.5f;
                if (Mathf.Abs(dx) > 27) return Color.clear;
                float side = dx / 28f;
                float alpha = 1 - Mathf.Max(0, t - .72f) * 3.5f;
                for (int jaw = -1; jaw <= 1; jaw += 2)
                {
                    float gum = 31.5f + jaw * (gap * (1 - side * side) + 2);            // an open mouth: wide in the middle, shut at the corners
                    float into = (gum - y) * jaw;                                      // >0: toward the middle
                    if (into < -3 || into > 13) continue;
                    if (into < 0) return WithAlpha(pal[2], alpha);                     // the jaw
                    float slot = Mathf.Repeat(dx + (jaw > 0 ? 0 : 4.5f), 9) - 4.5f;
                    bool canine = Mathf.Abs(dx) > 9 && Mathf.Abs(dx) < 18;
                    float length = (canine ? 12 : 8) * (1 - side * side * .6f);
                    float edge = 1 - into / length;
                    if (Mathf.Abs(slot) <= 4.2f * edge) return WithAlpha(slot < 0 ? pal[0] : pal[1], alpha);
                }
                // the snap: a flash across the middle as they meet
                if (t > .38f && t < .62f && Mathf.Abs(y - 31.5f) < 3 - Mathf.Abs(dx) * .08f) return WithAlpha(pal[0], .9f);
                return Color.clear;
            });
        }

        // ── things that fly ──
        // A bolt in flight (points right; it loops): a comet of its element, or a crystal shard for ice, bone and stone.
        public static Sprite[] Missile(SoulFxPalette palette)
        {
            var pal = Colors(palette);
            const int w = 40, h = 16, frames = 4;
            bool shard = palette == SoulFxPalette.Ice || palette == SoulFxPalette.Steel || palette == SoulFxPalette.Stone;
            return Frames("missile" + palette, w, h, frames, new Vector2(.75f, .5f), (x, y, f) =>
            {
                float dy = y - 7.5f;
                if (shard)
                {
                    float half = x < 10 ? 0 : x < 27 ? (x - 10) / 17f * 5.2f : (38 - x) / 11f * 5.2f;
                    if (x >= 10 && x <= 38 && Mathf.Abs(dy) <= half)
                        return dy > 0 ? (Mathf.Abs(dy) > half - 1 ? pal[0] : pal[1]) : (Mathf.Abs(dy) > half - 1 ? pal[3] : pal[2]);
                    // glints left behind
                    if (x < 10 && Mathf.Abs(dy) < 1 && Hash(x, f, 73) > .55f) return WithAlpha(pal[1], .8f);
                    return Color.clear;
                }
                float hx = x - 30, r = Mathf.Sqrt(hx * hx + dy * dy);
                float v = 1.25f - r / 5.5f;                                            // the head
                if (x < 30)
                {
                    float width = 5.2f * (x / 30f) + .4f;
                    float flicker = Noise(x * .35f + f * 2.3f, y * .5f, 79);
                    v = Mathf.Max(v, (1 - Mathf.Abs(dy) / width) * (.35f + .6f * x / 30f) + (flicker - .5f) * .6f);
                }
                return Shade(pal, v);
            });
        }

        // Spikes bursting up out of the ground (ice, rock, bone), then crumbling (pivot at their base).
        public static Sprite[] Spikes(SoulFxPalette palette)
        {
            var pal = Colors(palette);
            const int w = 64, h = 48, frames = 9;
            float[] at = { 8, 17, 24, 32, 40, 47, 56 }, tall = { 14, 26, 19, 40, 23, 29, 12 }, wide = { 4, 6, 5, 8, 5, 6, 4 }, lean = { -.25f, -.12f, -.05f, 0, .06f, .14f, .26f };
            return Frames("spikes" + palette, w, h, frames, new Vector2(.5f, .12f), (x, y, f) =>
            {
                float t = f / (float)(frames - 1);
                float grow = Ease(Mathf.Min(1, t * 3.2f));
                if (t > .6f && Hash(x, y, 83) < (t - .6f) * 2.6f) return Color.clear; // it crumbles
                float alpha = 1 - Mathf.Max(0, t - .8f) * 4;
                for (int i = 3, k = 0; k < at.Length; k++, i = (i + 4) % at.Length)  // the tall middle one in front
                {
                    float height = tall[i] * (.85f + .3f * Hash(i, 2, 89)) * grow;
                    float up = y - 5;
                    if (up < 0 || up > height) continue;
                    float half = wide[i] * (1 - up / Mathf.Max(1, height));
                    float off = x - at[i] - lean[i] * up;
                    if (Mathf.Abs(off) > half) continue;
                    if (off < -half + 1.2f) return WithAlpha(pal[0], alpha);            // the lit edge
                    if (up < 2) return WithAlpha(pal[3], alpha);
                    return WithAlpha(off < half * .2f ? pal[1] : pal[2], alpha);
                }
                return Color.clear;
            });
        }

        // A bolt of lightning straight down from the sky, branching on the way (pivot at the ground; three shapes).
        public static Sprite[] SkyBolt()
        {
            var pal = Colors(SoulFxPalette.Lightning);
            const int w = 40, h = 160, frames = 3;
            // each shape: a zigzag of straight strokes from the top to the ground, and a fork off one of its kinks
            var trunks = new Vector2[frames][];
            var forks = new Vector2[frames][];
            var rng = new System.Random(19);
            for (int f = 0; f < frames; f++)
            {
                var points = new List<Vector2>();
                for (int y = h + 4, i = 0; y > 0; y -= 12 + rng.Next(10), i++)
                    points.Add(new Vector2(20 + (i % 2 == 0 ? -1 : 1) * (2 + (float)rng.NextDouble() * 6), y));
                points.Add(new Vector2(20, 2));
                trunks[f] = points.ToArray();
                var from = trunks[f][Mathf.Min(3 + f, trunks[f].Length - 2)];
                float way = f % 2 == 0 ? 1 : -1;
                forks[f] = new[] { from, from + new Vector2(way * 7, -12), from + new Vector2(way * 5, -22), from + new Vector2(way * 13, -34) };
            }
            float Near(Vector2[] line, Vector2 p)
            {
                float best = 99;
                for (int i = 0; i + 1 < line.Length; i++) best = Mathf.Min(best, DistanceToSegment(p, line[i], line[i + 1]));
                return best;
            }
            return Frames("skybolt", w, h, frames, new Vector2(.5f, .02f), (x, y, f) =>
            {
                var p = new Vector2(x + .5f, y + .5f);
                float d = Mathf.Min(Near(trunks[f], p), Near(forks[f], p) + 1.2f); // the fork is thinner
                if (d < .9f) return pal[0];
                if (d < 2f) return pal[1];
                if (d < 3.4f) return WithAlpha(pal[2], .8f);
                if (d < 5.5f) return WithAlpha(pal[3], .4f);
                return Color.clear;
            });
        }

        // An arrow left standing in the ground (head buried).
        public static Sprite StuckArrow => Bitmap("p_stuck", new[]
        {
            "#.#",
            ".#.",
            "#.#",
            ".#.",
            ".#.",
            ".#.",
            ".#.",
            ".#.",
        });

        // ── buffs ──
        // A bubble of force that flashes up round a body: its rim, a lattice inside, then a shimmer as it fades.
        public static Sprite[] Shield(SoulFxPalette palette)
        {
            var pal = Colors(palette);
            const int n = 64, frames = 9;
            var normals = new[] { new Vector2(1, 0), new Vector2(.5f, .866f), new Vector2(-.5f, .866f) };
            return Frames("shield" + palette, n, n, frames, Mid, (x, y, f) =>
            {
                float t = f / (float)(frames - 1);
                var q = new Vector2(x - 31.5f, y - 31.5f);
                float r = q.magnitude, radius = 29 * Ease(Mathf.Min(1, t * 3.5f));
                if (r > radius + 1.5f) return Color.clear;
                float alpha = 1 - Mathf.Max(0, t - .55f) * 2.2f;
                if (Mathf.Abs(r - radius) < 1.6f)
                {
                    bool lit = Vector2.Dot(q / Mathf.Max(1, r), new Vector2(-.6f, .8f)) > .55f;  // light catches the top left
                    return WithAlpha(lit ? pal[0] : pal[1], alpha);
                }
                // a sweep of light across it as it settles
                float sweep = Mathf.Abs(q.x + q.y * .5f - Mathf.Lerp(-40, 40, t));
                if (sweep < 3) return WithAlpha(pal[0], alpha * .6f);
                foreach (var normal in normals)
                {
                    float d = Mathf.Abs(Mathf.Repeat(Vector2.Dot(q, normal) / 12f + .5f, 1) - .5f) * 12;
                    if (d < .55f) return WithAlpha(pal[1], alpha * (.2f + .45f * r / Mathf.Max(1, radius)));
                }
                return WithAlpha(pal[1], alpha * .1f * r / Mathf.Max(1, radius));     // brighter toward the rim, as a bubble
            });
        }

        // Tongues of power licking up round a body, the middle left open for it (loops; pivot at the feet).
        public static Sprite[] Fury(SoulFxPalette palette)
        {
            var pal = Colors(palette);
            const int w = 40, h = 56, frames = 6;
            return Frames("fury" + palette, w, h, frames, new Vector2(.5f, .06f), (x, y, f) =>
            {
                float dx = (x - 19.5f) / 19.5f, ty = y / (float)h;
                float height = (.45f + .55f * Noise(x * .32f, f * 1.1f, 97)) * (1 - dx * dx * .7f);
                if (ty > height) return Color.clear;
                float v = (1 - ty / Mathf.Max(.05f, height)) * 1.1f + (Noise(x * .5f, y * .3f - f * 1.7f, 101) - .5f) * .8f;
                float body = 1 - Mathf.Abs(dx) / .42f;                                // the body stays clear
                if (body > 0 && ty < .78f) v -= body * 1.6f;
                return Shade(pal, v, .9f);
            });
        }

        // Streaks of wind sweeping past (they run right to left: the body runs right).
        public static Sprite[] Gust(SoulFxPalette palette)
        {
            var pal = Colors(palette);
            const int w = 64, h = 24, frames = 7;
            return Frames("gust" + palette, w, h, frames, Mid, (x, y, f) =>
            {
                float t = f / (float)(frames - 1);
                float v = 0;
                for (int i = 0; i < 3; i++)
                {
                    float row = 5 + i * 7 + Mathf.Sin(x * .12f + i * 2) * 1.6f;
                    float head = 70 - (t * 1.25f + i * .12f) * 80, length = 26 + i * 6;
                    float along = (x - head) / length;                                 // 0 at the head … 1 at the tail
                    if (along < 0 || along > 1) continue;
                    float thick = 1.4f * (1 - along) + .3f;
                    v = Mathf.Max(v, (1 - Mathf.Abs(y - row) / thick) * (1 - along * .7f));
                }
                return Shade(pal, v);
            });
        }

        // Three lights circling a body at the waist on a faint ring (an enchanted weapon, a gathered spell; loops).
        public static Sprite[] Orbit(SoulFxPalette palette)
        {
            var pal = Colors(palette);
            const int w = 64, h = 32, frames = 8;
            return Frames("orbit" + palette, w, h, frames, Mid, (x, y, f) =>
            {
                float ex = (x - 31.5f) / 29f, ey = (y - 15.5f) / 12f, e = Mathf.Sqrt(ex * ex + ey * ey);
                if (Mathf.Abs(e - 1) > .14f) return Color.clear;
                float phi = Mathf.Atan2(ey, ex), v = 0;
                for (int k = 0; k < 3; k++)
                {
                    float head = f * Mathf.PI * 2 / frames + k * Mathf.PI * 2 / 3;
                    float behind = Mathf.Repeat(head - phi, Mathf.PI * 2);
                    if (behind < 1.3f) v = Mathf.Max(v, 1.1f - behind / 1.3f);
                }
                float far = ey > 0 ? .55f : 1;                                        // the far half behind the body, dimmer
                v *= 1 - Mathf.Abs(e - 1) / .14f * (v > .7f ? .2f : .8f);
                if (v <= .16f) return Mathf.Abs(e - 1) < .05f ? WithAlpha(pal[2], .3f * far) : Color.clear; // the faint ring itself
                return Shade(pal, v, far);
            });
        }

        // A rift torn in the ground, glowing from below, that opens and closes (drawn round; the ground squashes it).
        public static Sprite[] Rift(SoulFxPalette palette)
        {
            var pal = Colors(palette);
            const int n = 64, frames = 10;
            return Frames("rift" + palette, n, n, frames, Mid, (x, y, f) =>
            {
                float t = f / (float)(frames - 1);
                float open = t < .3f ? Ease(t / .3f) : t > .75f ? 1 - (t - .75f) / .25f : 1;
                float dx = (x - 31.5f) / 31.5f, dy = (y - 31.5f) / 31.5f, r = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Atan2(dy, dx);
                float edge = .82f * open + (Noise(a * 3 + 10, f * .3f, 103) - .5f) * .22f * open;
                if (r > edge + .08f) return Color.clear;
                if (r > edge - .06f) return pal[1];                                   // the torn rim
                float swirl = Noise(dx * 5 + Mathf.Sin(a * 2 + f * .6f), dy * 5 - f * .4f, 107);
                return swirl > .62f ? WithAlpha(pal[2], .95f) : WithAlpha(pal[3], .95f);
            });
        }

        // ── roster expansion (2026-11-11) ──
        // A blade of air in flight (검기 날리기): a thin crescent bulging forward (points right), its tips tapering, a
        // shimmer running along it (loops while it flies).
        public static Sprite[] Wave(SoulFxPalette palette)
        {
            var pal = Colors(palette);
            const int n = 48, frames = 4;
            return Frames("wave" + palette, n, n, frames, Mid, (x, y, f) =>
            {
                float dx = x - 16f, dy = y - 23.5f, r = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
                if (a < -72 || a > 72) return Color.clear;
                float tip = Mathf.Clamp01(1 - Mathf.Abs(a) / 72f);
                float thick = .8f + 3.6f * Mathf.Sqrt(tip);
                float v = 1 - Mathf.Abs(r - 20f) / thick;                                   // the edge itself
                float haze = 1 - Mathf.Abs(r - 16.5f) / (thick * 1.6f);                      // a fainter wake behind it
                v = Mathf.Max(v, haze * .55f);
                v += (Noise(a * .12f + f * 2.3f, r * .25f, 131) - .5f) * .3f;
                return Shade(pal, v * (.55f + .55f * tip) + (r > 20 ? .12f : 0));
            });
        }

        // A whirlwind (정령왕의 폭풍): a funnel narrow at the ground and wide at the top, bands of wind winding up it,
        // dust caught in it (loops; pivot at the foot).
        public static Sprite[] Tornado(SoulFxPalette palette)
        {
            var pal = Colors(palette);
            var dust = Colors(SoulFxPalette.Stone);
            const int w = 48, h = 80, frames = 6;
            return Frames("tornado" + palette, w, h, frames, new Vector2(.5f, .04f), (x, y, f) =>
            {
                float t = y / (float)h;
                float width = 2.5f + 16f * Mathf.Pow(t, 1.15f);
                float centre = 23.5f + Mathf.Sin(t * 5.5f + f * 1.05f) * 2.5f * t;
                float side = (x - centre) / width;                                           // -1 … 1 across the funnel
                if (Mathf.Abs(side) > 1.05f) return Color.clear;
                float body = 1 - Mathf.Abs(side);
                float band = Mathf.Sin(y * .42f - f * (Mathf.PI / 3) * 2 + Mathf.Asin(Mathf.Clamp(side, -1, 1)) * 2.2f);
                float v = body * .55f + band * .3f + (Noise(x * .2f, y * .1f - f * 1.3f, 137) - .5f) * .4f;
                if (Mathf.Abs(side) > .78f) v += .25f;                                      // the bright rim of the funnel
                if (Hash(x, y + f * 13, 139) > .975f && body > .1f) return WithAlpha(dust[Hash(x, y, 141) > .5f ? 2 : 3], .95f);
                return Shade(pal, v, Mathf.Clamp01(.95f - Mathf.Max(0, t - .85f) * 4f));
            });
        }

        // A hand of rock out of the ground (대지의 손아귀): it rises, the fingers close, it crumbles (pivot at the foot).
        public static Sprite[] Grasp(SoulFxPalette palette)
        {
            var pal = Colors(palette);
            const int w = 40, h = 48, frames = 9;
            bool Inside(int x, int y, int f) => Hand(x, y, f / (float)(frames - 1), true);
            return Frames("grasp" + palette, w, h, frames, new Vector2(.5f, .04f), (x, y, f) =>
            {
                if (!Inside(x, y, f))
                    return Inside(x - 1, y, f) || Inside(x + 1, y, f) || Inside(x, y - 1, f) || Inside(x, y + 1, f) ? pal[3] : Color.clear;
                float rock = Fbm(x * .3f, y * .3f, 157);
                float lit = Inside(x - 1, y, f) && Inside(x, y + 1, f) ? 0 : .25f;          // light from the top left
                return Shade(pal, .42f + rock * .38f + lit);
            });
        }

        // A hand coming up out of the ground and closing (40×48, t 0..1): the palm, four fingers leaning in, the thumb.
        // crumble: it falls apart into the ground at the end.
        static bool Hand(float x, float y, float t, bool crumble)
        {
            float rise = Ease(Mathf.Min(1, t * 2.2f)), close = Mathf.Clamp01((t - .35f) / .3f);
            float fall = crumble ? Mathf.Clamp01((t - .78f) / .22f) : 0;
            if (fall > 0 && Hash(Mathf.RoundToInt(x), Mathf.RoundToInt(y), 151) < fall * 1.1f) return false;
            float top = 2 + 17 * rise;
            if (x >= 11 && x <= 28 && y <= top) return true;                                 // the palm
            for (int i = 0; i < 4; i++)                                                      // the fingers lean in as they close
            {
                float baseX = 11.5f + i * 5f, length = (17 + (i == 1 || i == 2 ? 4 : 0)) * rise * (1 - .25f * close);
                float lean = (19.5f - baseX) * .3f * close;
                float u = (y - top) / Mathf.Max(1, length);
                if (u < 0 || u > 1) continue;
                float cx = baseX + lean * u * u + (i < 2 ? 1 : -1) * 2.2f * close * u * u * u;   // the tips curl in like claws
                if (Mathf.Abs(x - cx) <= 1.6f - u * .5f) return true;
            }
            {                                                                                // the thumb, out to the left
                float u = (y - top * .55f) / Mathf.Max(1, 12 * rise);
                float cx = 10 - 6 * u + 9 * close * u * u;
                if (u >= 0 && u <= 1 && Mathf.Abs(x - cx) <= 1.9f) return true;
            }
            return false;
        }

        // A crack running out along the ground (대지 가르기): it races from the left edge to the right, glowing where it
        // is freshest, little branches off it (pivot at the left end, where it starts).
        public static Sprite[] Fissure(SoulFxPalette palette)
        {
            var pal = Colors(palette);
            const int w = 112, h = 24, frames = 8;
            return Frames("fissure" + palette, w, h, frames, new Vector2(0, .5f), (x, y, f) =>
            {
                float t = f / (float)(frames - 1);
                float reach = w * Ease(Mathf.Min(1, t * 2.2f));
                if (x > reach) return Color.clear;
                float centre = 11.5f + (Noise(x * .11f, 0, 161) - .5f) * 9f;
                float thick = 4f * (1 - x / (float)w) + 1.8f;
                float v = 1 - Mathf.Abs(y - centre) / thick;
                for (int k = 0; k < 6; k++)                                                  // short branches
                {
                    float bx = 10 + k * 17 + Hash(k, 1, 163) * 6;
                    if (x < bx || x > bx + 7 || bx > reach) continue;
                    float side = Hash(k, 2, 163) > .5f ? 1 : -1;
                    float by = centre + side * (x - bx) * .8f;
                    v = Mathf.Max(v, (1 - Mathf.Abs(y - by) / .9f) * .8f);
                }
                if (v <= 0) return Color.clear;
                float fresh = Mathf.Clamp01(1 - (reach - x) / 40f);                          // the newest part glows
                float alpha = 1 - Mathf.Max(0, t - .6f) * 2.4f;
                if (v > .45f && fresh > .15f) return WithAlpha(pal[fresh > .55f ? 0 : 1], alpha);
                if (v > .7f) return WithAlpha(pal[3], alpha);                                // the dark gap
                return WithAlpha(v > .35f ? pal[1] : pal[2], alpha * .9f);                  // its broken lighter lips
            });
        }

        // A thrown net (그물 던지기): rope mesh opening out from a bundle, a heavier rope round its rim.
        public static Sprite[] Net(SoulFxPalette palette)
        {
            var pal = Colors(palette);
            const int n = 48, frames = 6;
            return Frames("net" + palette, n, n, frames, Mid, (x, y, f) =>
            {
                float t = f / (float)(frames - 1);
                float dx = x - 23.5f, dy = y - 23.5f, r = Mathf.Sqrt(dx * dx + dy * dy);
                float radius = 5 + 17 * Ease(t);
                float wobble = (Noise(Mathf.Atan2(dy, dx) * 2 + 5, f * .7f, 167) - .5f) * 3 * t;
                if (r > radius + wobble + 1.2f) return Color.clear;
                if (r > radius + wobble - 1.2f) return pal[r > radius + wobble ? 3 : 2];   // the rim rope
                float cell = 4 + 2 * t;
                float p = Mathf.Repeat(dx + dy, cell), q = Mathf.Repeat(dx - dy, cell);
                bool rope = p < 1.1f || q < 1.1f;
                if (!rope) return Color.clear;
                bool knot = p < 1.1f && q < 1.1f;
                return knot ? pal[1] : pal[(x + y) % 3 == 0 ? 3 : 2];
            });
        }

        // A blade turned aside (반격 태세): a slanted bright edge drawn across, then a star of light where it caught.
        public static Sprite[] Guard(SoulFxPalette palette)
        {
            var pal = Colors(palette);
            const int n = 48, frames = 8;
            return Frames("guard" + palette, n, n, frames, Mid, (x, y, f) =>
            {
                float t = f / (float)(frames - 1);
                float alpha = 1 - Mathf.Max(0, t - .6f) * 2.5f;
                float u = (x + y) / 94f;                                                     // 0 … 1 along the blade (bottom left → top right)
                float off = Mathf.Abs(x - y) / 1.414f;
                float drawn = Ease(Mathf.Min(1, t * 3f));
                float v = 0;
                if (u < drawn && u > .08f && u < .92f) v = 1 - off / (1.8f - Mathf.Abs(u - .5f) * 1.6f);
                // the catch: a four-pointed flare at the middle, then four more between
                float dx = x - 23.5f, dy = y - 23.5f, r = Mathf.Sqrt(dx * dx + dy * dy), a = Mathf.Atan2(dy, dx);
                float flare = Mathf.Clamp01((t - .2f) * 3f) * (1 - Mathf.Max(0, t - .5f) * 2f);
                float spikes = Mathf.Pow(Mathf.Abs(Mathf.Cos(a * 2)), 10) * 20 + Mathf.Pow(Mathf.Abs(Mathf.Cos(a * 2 + Mathf.PI / 2)), 14) * 10;
                v = Mathf.Max(v, (1 - r / Mathf.Max(1, spikes * flare + 4 * flare)) * flare * 1.2f);
                return Shade(pal, v, alpha);
            });
        }

        // A blinding flash (섬광탄): a star of rays bursting out and gone.
        public static Sprite[] Rays(SoulFxPalette palette)
        {
            var pal = Colors(palette);
            const int n = 64, frames = 7;
            return Frames("rays" + palette, n, n, frames, Mid, (x, y, f) =>
            {
                float t = f / (float)(frames - 1);
                float dx = x - 31.5f, dy = y - 31.5f, r = Mathf.Sqrt(dx * dx + dy * dy), a = Mathf.Atan2(dy, dx);
                float length = 6 + 26 * Ease(Mathf.Min(1, t * 2.5f));
                float ray = Mathf.Pow(Mathf.Abs(Mathf.Cos(a * 6 + .3f)), 12) * (.65f + .35f * Hash(Mathf.RoundToInt((a + Mathf.PI) * 6 / Mathf.PI), 1, 171));
                float v = (1 - r / length) * (ray * 1.5f + .15f);
                v = Mathf.Max(v, 1 - r / (11 * (1 - t * .8f)));                              // the white core
                return Shade(pal, v * 1.2f, 1 - Mathf.Max(0, t - .45f) * 1.8f);
            });
        }

        // ── new jobs (2026-12-04): 성기사·용기사·영혼술사 ──
        // A soul in flight (영혼 화살): a pale head with two hollow eyes looking ahead (right), a ragged tail waving
        // behind it (loops while it flies).
        public static Sprite[] SoulWisp(SoulFxPalette palette)
        {
            var pal = Colors(palette);
            const int w = 40, h = 20, frames = 6;
            return Frames("soulwisp" + palette, w, h, frames, new Vector2(.75f, .5f), (x, y, f) =>
            {
                float phase = f * Mathf.PI * 2 / frames;
                float hx = x - 29, hy = y - 9.5f, r = Mathf.Sqrt(hx * hx + hy * hy);
                float edge = 5.6f + (Noise(Mathf.Atan2(hy, hx) * 2 + f, 3, 211) - .5f) * 1.4f;
                if (r < edge)
                {
                    if (Mathf.Abs(hx - 1.6f) < 1.1f && Mathf.Abs(Mathf.Abs(hy) - 2) < 1.1f) return pal[3]; // the eyes
                    return Shade(pal, 1.15f - r / edge * .6f);
                }
                if (x > 27) return Color.clear;
                float u = x / 27f;                                                           // 0 the tail's end, 1 the head
                float cy = 9.5f + Mathf.Sin(x * .38f - phase) * 2.6f * (1 - u);
                float width = 1 + 4.2f * u;
                float v = (1 - Mathf.Abs(y - cy) / width) * (.3f + .7f * u) + (Noise(x * .3f - f * 1.5f, y * .4f, 213) - .5f) * .35f;
                return Shade(pal, v * 1.15f, .5f + .5f * u);
            });
        }

        // Hands of the dead (영혼 결속): the same hand as Grasp but made of mist — a bright rim, a hollow glow inside,
        // wavering as it rises; it does not crumble but thins away upward.
        public static Sprite[] SpiritHand(SoulFxPalette palette)
        {
            var pal = Colors(palette);
            const int w = 40, h = 48, frames = 9;
            return Frames("spirithand" + palette, w, h, frames, new Vector2(.5f, .04f), (x, y, f) =>
            {
                float t = f / (float)(frames - 1);
                float sx = x + Mathf.Sin(y * .35f + f * 1.4f) * 1.2f;                         // the mist wavers
                bool In(float ax, float ay) => Hand(ax, ay, t, false);
                float fade = 1 - Mathf.Clamp01((t - .7f) / .3f) * Mathf.Clamp01(.4f + y / 48f);  // the fingers go first
                if (!In(sx, y)) return In(sx - 1, y) || In(sx + 1, y) || In(sx, y + 1) ? WithAlpha(pal[2], .45f * fade) : Color.clear;
                bool rim = !In(sx - 1, y) || !In(sx + 1, y) || !In(sx, y + 1) || !In(sx, y - 1);
                if (rim) return WithAlpha(pal[0], fade);
                float swirl = Noise(x * .3f, y * .25f - f * .8f, 217);
                return Shade(pal, .4f + swirl * .45f, .75f * fade);
            });
        }

        // Wraiths torn loose (원혼 폭발): a dark flash, then six screaming souls flying out every way, their tails
        // toward the middle, thinning away as they go.
        public static Sprite[] Wraith(SoulFxPalette palette)
        {
            var pal = Colors(palette);
            const int n = 64, frames = 10;
            return Frames("wraith" + palette, n, n, frames, Mid, (x, y, f) =>
            {
                float t = f / (float)(frames - 1);
                float dx = x - 31.5f, dy = y - 31.5f, r = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = 1 - Mathf.Clamp01((t - .55f) / .45f);
                float flash = 1 - r / (16 * (1 - t / .35f));                                  // the burst at the middle
                Color best = t < .35f && flash > 0 ? Shade(pal, .5f + flash * .6f, .9f) : Color.clear;
                float dist = 5 + 22 * Ease(t);
                for (int k = 0; k < 6; k++)
                {
                    float a = (k * 60 + 15 + (k % 2) * 12) * Mathf.Deg2Rad;
                    float ox = Mathf.Cos(a), oy = Mathf.Sin(a);
                    float px = dx - ox * dist, py = dy - oy * dist;
                    float u = px * ox + py * oy, v = -px * oy + py * ox;                       // along its flight, across it
                    float hr = Mathf.Sqrt(u * u + v * v);
                    if (hr < 4.4f)
                    {
                        if (u > .6f && u < 2.6f && Mathf.Abs(Mathf.Abs(v) - 1.7f) < .9f) return WithAlpha(pal[3], alpha); // the eyes
                        if (u < -.4f && u > -2.4f && Mathf.Abs(v) < .8f) return WithAlpha(pal[3], alpha);              // the open mouth
                        return Shade(pal, 1.1f - hr / 4.4f * .5f, alpha);
                    }
                    if (u < 0 && u > -11)
                    {
                        float c = Mathf.Sin(u * .9f + f * 1.3f + k) * 1.2f;
                        float wide = 4.2f * (1 + u / 11f);
                        float value = (1 - Mathf.Abs(v - c) / Mathf.Max(.5f, wide)) * (.45f + .5f * (1 + u / 11f));
                        if (value > .16f) return Shade(pal, value + .2f, alpha * .8f);
                    }
                }
                return best;
            });
        }

        // A hammer of light turning over in flight (정의의 망치): a square head and a short haft, outlined dark.
        public static Sprite[] Hammer(SoulFxPalette palette)
        {
            var pal = Colors(palette);
            const int n = 28, frames = 8;
            return Frames("hammer" + palette, n, n, frames, Mid, (x, y, f) =>
            {
                float a = -f * Mathf.PI * 2 / frames, ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                float dx = x - 13.5f, dy = y - 13.5f;
                float u = dx * ca - dy * sa, v = dx * sa + dy * ca;                         // the hammer's own frame
                bool head = Mathf.Abs(u - 6) <= 3.6f && Mathf.Abs(v) <= 6.2f;
                bool haft = u >= -10 && u < 3 && Mathf.Abs(v) <= 1.3f;
                if (head) return Mathf.Abs(u - 6) > 2.6f || Mathf.Abs(v) > 5.2f ? pal[2] : Mathf.Abs(v) < 1.4f ? pal[0] : pal[1];
                if (haft) return u < -8.5f ? pal[1] : pal[2];
                bool near = Mathf.Abs(u - 6) <= 4.6f && Mathf.Abs(v) <= 7.2f || u >= -11 && u < 3 && Mathf.Abs(v) <= 2.3f;
                return near ? WithAlpha(pal[3], .9f) : Color.clear;
            });
        }

        // A ring of thorns of light round one's feet (응징의 오라): the thorns grow outward, stand a moment, fade (drawn
        // round; the ground squashes it).
        public static Sprite[] Thorns(SoulFxPalette palette)
        {
            var pal = Colors(palette);
            const int n = 64, frames = 10;
            return Frames("thorns" + palette, n, n, frames, Mid, (x, y, f) =>
            {
                float t = f / (float)(frames - 1);
                float dx = (x - 31.5f) / 31.5f, dy = (y - 31.5f) / 31.5f, r = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = 1 - Mathf.Clamp01((t - .6f) / .4f);
                const float ring = .5f;
                float grow = .42f * Ease(Mathf.Min(1, t * 2.4f));
                if (Mathf.Abs(r - ring) < .045f) return WithAlpha(Mathf.Abs(r - ring) < .02f ? pal[0] : pal[2], alpha);
                if (r < ring || r > ring + grow) return Color.clear;
                float a = Mathf.Atan2(dy, dx);
                float local = Mathf.Repeat(a * 12 / (Mathf.PI * 2) + .25f, 1) - .5f;
                float u = (r - ring) / Mathf.Max(.01f, grow);                                // 0 the root, 1 the point
                float half = .42f * (1 - u);
                if (Mathf.Abs(local) > half) return Color.clear;
                return Shade(pal, Mathf.Abs(local) > half - .08f ? .5f : .75f + u * .3f, alpha);
            });
        }

        // The spear swung up from below (올려 찌르기): a bright arc sweeping from low to high, its trail fading behind it
        // (pivot at the foot).
        public static Sprite[] Uppercut(SoulFxPalette palette)
        {
            var pal = Colors(palette);
            const int w = 40, h = 56, frames = 7;
            return Frames("uppercut" + palette, w, h, frames, new Vector2(.5f, .06f), (x, y, f) =>
            {
                float t = f / (float)(frames - 1);
                float dx = x - 4f, dy = y - 27f, r = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;                              // -70 below … +75 above
                float headAngle = -70 + 145 * Ease(Mathf.Min(1, t * 1.8f));
                float behind = headAngle - a;
                if (behind < 0 || behind > 95 || a < -70) return Color.clear;
                float tip = 1 - behind / 95f;
                float thick = .8f + 3.4f * tip;
                float v = 1 - Mathf.Abs(r - 25f) / thick;
                v = v * (.45f + .7f * tip) + (Noise(a * .1f, r * .3f + f, 223) - .5f) * .25f;
                return Shade(pal, v + (r > 25 ? .15f : 0), 1 - Mathf.Clamp01((t - .55f) / .45f));
            });
        }

        // A spear thrust wrapped in wind (천룡창): a hard line of light with a spearhead racing to its end, two bands of
        // wind winding round it (pivot at the start; stretched to the line's length).
        public static Sprite[] Lance(SoulFxPalette palette)
        {
            var pal = Colors(palette);
            const int w = 96, h = 24, frames = 7;
            return Frames("lance" + palette, w, h, frames, new Vector2(0, .5f), (x, y, f) =>
            {
                float t = f / (float)(frames - 1);
                float reach = 12 + 84 * Ease(Mathf.Min(1, t * 2.6f));
                float alpha = 1 - Mathf.Clamp01((t - .55f) / .45f);
                if (x > reach) return Color.clear;
                float dy = y - 11.5f, along = x / reach;
                if (x > reach - 9 && Mathf.Abs(dy) <= (reach - x) / 9f * 3.4f) return WithAlpha(Mathf.Abs(dy) < 1 ? pal[0] : pal[1], alpha); // the head
                if (Mathf.Abs(dy) < 1.1f) return Shade(pal, .7f + along * .35f, alpha);   // the core
                float best = 0;
                for (int k = 0; k < 2; k++)
                {
                    float phase = x * .23f - f * 1.7f + k * Mathf.PI;
                    float band = Mathf.Sin(phase) * 6.5f * (.4f + .6f * along);
                    float d = Mathf.Abs(dy - band);
                    float front = Mathf.Cos(phase) > 0 ? 1 : .55f;                              // the near side of the coil brighter
                    if (d < 1.4f) best = Mathf.Max(best, (1 - d / 1.4f) * front * (.4f + .6f * along) + .25f);
                }
                return best > 0 ? Shade(pal, best, alpha) : Color.clear;
            });
        }

        // ── 용기사's leap and 영혼술사 (2026-12-04, second pass) ──
        // A speed streak (pivot at its foot; stretched to any height): bright and wide at the foot, thinning to a thread,
        // gone in three frames — the launch's column of air, the plunge's trail, the spike where the point goes in.
        public static Sprite[] Streak(SoulFxPalette palette)
        {
            var pal = Colors(palette);
            const int w = 12, h = 48, frames = 3;
            return Frames("streak" + palette, w, h, frames, new Vector2(.5f, 0), (x, y, f) =>
            {
                float u = y / (float)(h - 1);                                                // 0 the foot, 1 the tip
                float half = (5.2f - f * 1.3f) * (1 - u) + .4f;
                float d = Mathf.Abs(x - 5.5f);
                if (d > half) return Color.clear;
                float v = (1 - d / half) * (1.1f - u * .7f) + (Noise(x * .5f, y * .2f + f * 3, 227) - .5f) * .3f;
                return Shade(pal, v + .15f, 1 - f * .3f);
            });
        }

        // Where 용기사 will come down (drawn round; the ground squashes it): a dashed ring turning, three claws closing in
        // on the middle as the frames go (pick the frame by how near the landing is), a mark at the middle at the end.
        public static Sprite[] LeapMark(SoulFxPalette palette)
        {
            var pal = Colors(palette);
            const int n = 64, frames = 8;
            return Frames("leapmark" + palette, n, n, frames, Mid, (x, y, f) =>
            {
                float c = f / (float)(frames - 1);
                float dx = (x - 31.5f) / 31.5f, dy = (y - 31.5f) / 31.5f, r = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Atan2(dy, dx);
                if (Mathf.Abs(r - .92f) < .045f && Mathf.Repeat((a + c * .8f) * 16 / (Mathf.PI * 2), 1) < .6f) return pal[1];
                if (Mathf.Abs(r - .92f) < .075f && Mathf.Repeat((a + c * .8f) * 16 / (Mathf.PI * 2), 1) < .6f) return WithAlpha(pal[3], .8f);
                float apex = .78f - .4f * c;
                for (int k = 0; k < 3; k++)
                {
                    float ax = k * Mathf.PI * 2 / 3 + Mathf.PI / 2 - c * .9f;
                    float u = dx * Mathf.Cos(ax) + dy * Mathf.Sin(ax), v = -dx * Mathf.Sin(ax) + dy * Mathf.Cos(ax);
                    float along = u - apex;
                    if (along < 0 || along > .2f) continue;
                    float off = Mathf.Abs(along - Mathf.Abs(v) * 1.1f);
                    if (off < .045f) return pal[0];
                    if (off < .08f) return pal[2];
                }
                if (c > .6f && r < .1f * (c - .5f) * 2) return pal[c > .85f ? 0 : 1];       // the point it falls on
                return Color.clear;
            });
        }

        // Souls circling one body (영혼의 가호): an ellipse round it with three souls on it, each a head with a tail, the
        // far side dimmer (loops; drawn over the body).
        public static Sprite[] SoulOrbit(SoulFxPalette palette)
        {
            var pal = Colors(palette);
            const int w = 64, h = 36, frames = 10;
            return Frames("soulorbit" + palette, w, h, frames, Mid, (x, y, f) =>
            {
                float ex = (x - 31.5f) / 28f, ey = (y - 17.5f) / 13f;
                Color best = Color.clear; float bestV = 0;
                for (int k = 0; k < 3; k++)
                {
                    float head = f * Mathf.PI * 2 / frames + k * Mathf.PI * 2 / 3;
                    for (int s = 0; s < 12; s++)                                             // the head, then the tail behind it
                    {
                        float at = head - s * .075f;
                        float px = Mathf.Cos(at), py = Mathf.Sin(at);
                        float size = s == 0 ? 3.4f : 2.4f * (1 - s / 13f) + .4f;              // in pixels
                        float d = Mathf.Sqrt((ex - px) * (ex - px) * 784 + (ey - py) * (ey - py) * 169);
                        if (d > size) continue;
                        float far = py > 0 ? .55f : 1;                                        // the far side, behind the body
                        if (s == 0 && Mathf.Abs((ey - py) * 13) < .9f && Mathf.Abs(Mathf.Abs((ex - px) * 28) - 1.3f) < .8f) return WithAlpha(pal[3], far); // the eyes
                        float v = (1 - d / size) * .6f + (s == 0 ? .65f : .55f - s * .03f);
                        if (v > bestV) { bestV = v; best = Shade(pal, v, far); }
                    }
                }
                return best;
            });
        }

        // Chains of spirit closing round one body (영혼 족쇄): two crossed loops of links that pull tight, then hold.
        public static Sprite[] SoulChains(SoulFxPalette palette)
        {
            var pal = Colors(palette);
            const int n = 48, frames = 8;
            return Frames("soulchains" + palette, n, n, frames, Mid, (x, y, f) =>
            {
                float t = f / (float)(frames - 1);
                float tight = 1 - .3f * Ease(Mathf.Min(1, t * 1.6f));
                float px = x - 23.5f, py = y - 23.5f;
                Color best = Color.clear; float bestV = -1;
                for (int k = 0; k < 2; k++)
                {
                    float tilt = (k == 0 ? 22 : -22) * Mathf.Deg2Rad, ct = Mathf.Cos(tilt), st = Mathf.Sin(tilt);
                    float ra = 20.5f * tight, rb = 8.5f * tight;
                    for (int i = 0; i < 14; i++)                                             // one link at a time, along the loop
                    {
                        float th = i * Mathf.PI * 2 / 14 + t * .5f + k * .2f;
                        float ex = Mathf.Cos(th) * ra, ey = Mathf.Sin(th) * rb;
                        float cx = ex * ct - ey * st, cy = ex * st + ey * ct;
                        float tx = -Mathf.Sin(th) * ra, ty = Mathf.Cos(th) * rb;             // the way the loop runs here
                        float rx = tx * ct - ty * st, ry = tx * st + ty * ct, len = Mathf.Sqrt(rx * rx + ry * ry);
                        rx /= len; ry /= len;
                        float lu = (px - cx) * rx + (py - cy) * ry, lv = -(px - cx) * ry + (py - cy) * rx;
                        bool back = Mathf.Sin(th) > 0;                                       // the half behind the body
                        float alpha = back ? .55f : 1;
                        float v;
                        if (i % 2 == 0)
                        {
                            float o = (lu * lu) / (3.3f * 3.3f) + (lv * lv) / (2.2f * 2.2f);      // a link seen flat: a ring
                            float hole = (lu * lu) / (1.7f * 1.7f) + (lv * lv) / (.8f * .8f);
                            if (o > 1 || hole < 1) continue;
                            v = o > .6f ? .55f : .95f;
                        }
                        else
                        {
                            if (Mathf.Abs(lu) > 3.1f || Mathf.Abs(lv) > .9f) continue;           // a link seen edge-on: a bar
                            v = Mathf.Abs(lv) < .4f ? .9f : .6f;
                        }
                        if (!back) v += .1f;
                        if (v > bestV) { bestV = v; best = Shade(pal, v, alpha); }
                    }
                }
                return best;
            });
        }

        // A storm of souls (영혼 폭풍): a dozen souls racing round a spiral, the inner ones faster, faces showing, a dark
        // eye in the middle (loops; drawn round, laid over the ground).
        public static Sprite[] SoulSwarm(SoulFxPalette palette)
        {
            var pal = Colors(palette);
            const int n = 72, frames = 12;
            return Frames("soulswarm" + palette, n, n, frames, Mid, (x, y, f) =>
            {
                float dx = (x - 35.5f) / 35.5f, dy = (y - 35.5f) / 35.5f, r = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Atan2(dy, dx);
                Color best = Color.clear; float bestV = 0;
                for (int k = 0; k < 12; k++)
                {
                    float ring = .3f + .055f * k;
                    float speed = 2 - k * .12f;                                               // laps over the loop
                    float head = Mathf.Repeat(f * Mathf.PI * 2 * Mathf.Round(speed) / frames + k * 2.4f, Mathf.PI * 2);
                    float behind = Mathf.Repeat(head - a, Mathf.PI * 2);
                    float d = Mathf.Abs(r - ring) * 35.5f;
                    if (behind < .12f && d < 2.6f)
                    {
                        if (behind < .05f && d < 1) return pal[3];                            // a face in the head
                        float v = 1.2f - d / 2.6f * .6f;
                        if (v > bestV) { bestV = v; best = Shade(pal, v); }
                    }
                    else if (behind < 1.1f && d < 1.6f * (1 - behind / 1.1f) + .4f)
                    {
                        float v = (1 - behind / 1.1f) * .8f + .2f;
                        if (v > bestV) { bestV = v; best = Shade(pal, v, .85f); }
                    }
                }
                return best; // no dark eye in the middle: a blot there reads as a pool
            });
        }

        // ── glyphs (white: tinted by the player) over a cursed head ──
        public static Sprite GlyphSkull => Bitmap("g_skull", new[]
        {
            "..#######..",
            ".#########.",
            "###########",
            "##...#...##",
            "##...#...##",
            "###########",
            ".####.####.",
            "..#######..",
            "..#.#.#.#..",
            "..#######..",
        });
        public static Sprite GlyphEye => Bitmap("g_eye", new[]
        {
            "....#####....",
            "..##.....##..",
            ".#...###...#.",
            "#...##.##...#",
            ".#...###...#.",
            "..##.....##..",
            "....#####....",
        });
        public static Sprite GlyphThorn => Bitmap("g_thorn", new[]
        {
            ".....#.....",
            "....###....",
            ".#..###..#.",
            "..#.###.#..",
            "...#####...",
            "###########",
            "...#####...",
            "..#.###.#..",
            ".#..###..#.",
            "....###....",
            ".....#.....",
        });
        public static Sprite GlyphDoll => Bitmap("g_doll", new[]
        {
            "#..........",
            ".#..###....",
            "..######...",
            "...#.#.#...",
            "...#####...",
            ".#...#.#...",
            "..#######..",
            "....###.#..",
            "....###..#.",
            "...#...#...",
            "..#.....#..",
        });

        // A small picture from rows of '#' (row 0 at the top).
        static Sprite Bitmap(string key, string[] rows)
            => Frames(key, rows[0].Length, rows.Length, 1, Mid, (x, y, f) => rows[rows.Length - 1 - y][x] == '#' ? Color.white : Color.clear)[0];

        // A soft round glow (not quantized) for auras and flashes.
        public static Sprite Glow => Frames("glow", 32, 32, 1, Mid, (x, y, f) =>
        {
            float r = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(16, 16)) / 16f;
            float v = Mathf.Clamp01(1 - r);
            return new Color(1, 1, 1, v * v);
        })[0];

        // ── particles (white: tinted by the player) ──
        public static Sprite Spark => Frames("p_spark", 5, 5, 1, Mid, (x, y, f) => (x == 2 || y == 2) ? new Color(1, 1, 1, x == 2 && y == 2 ? 1 : .7f) : Color.clear)[0];
        public static Sprite Mote => Frames("p_mote", 4, 4, 1, Mid, (x, y, f) => new Color(1, 1, 1, (x == 0 || x == 3) && (y == 0 || y == 3) ? 0 : (x is 1 or 2) && (y is 1 or 2) ? 1 : .55f))[0];
        public static Sprite Ember => Frames("p_ember", 2, 2, 1, Mid, (x, y, f) => Color.white)[0];
        public static Sprite Flake => Frames("p_flake", 7, 7, 1, Mid, (x, y, f) =>
            (x == 3 || y == 3 || x == y || x == 6 - y) && !(x == 3 && y == 3 && false) ? new Color(1, 1, 1, (x == 3 && y == 3) ? 1 : .8f) : Color.clear)[0];
        public static Sprite Bubble => Frames("p_bubble", 6, 6, 1, Mid, (x, y, f) =>
        {
            float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(3, 3));
            return d > 2.1f && d < 3f ? Color.white : (x == 2 && y == 3 ? Color.white : Color.clear);
        })[0];
        public static Sprite Drop => Frames("p_drop", 3, 6, 1, Mid, (x, y, f) =>
            (y <= 2 && (x != 1 ? y >= 1 : true)) || (x == 1 && y <= 4) ? Color.white : Color.clear)[0];
        public static Sprite Star => Frames("p_star", 9, 9, 1, Mid, (x, y, f) =>
        {
            int dx = Mathf.Abs(x - 4), dy = Mathf.Abs(y - 4);
            return (dx == 0 && dy <= 4) || (dy == 0 && dx <= 4) || (dx == dy && dx <= 2) ? new Color(1, 1, 1, dx + dy <= 1 ? 1 : .85f) : Color.clear;
        })[0];
        public static Sprite Shard => Frames("p_shard", 5, 9, 1, Mid, (x, y, f) =>
            Mathf.Abs(x - 2) <= 2 - Mathf.Abs(y - 4) / 2 ? new Color(1, 1, 1, x == 2 ? 1 : .7f) : Color.clear)[0];
        public static Sprite Arrow => Frames("p_arrow", 11, 5, 1, Mid, (x, y, f) =>
            (y == 2 && x <= 8) || (x >= 8 && Mathf.Abs(y - 2) <= 10 - x) || (x <= 1 && (y == 1 || y == 3)) ? Color.white : Color.clear)[0];
        public static Sprite Rock => Frames("p_rock", 6, 6, 1, Mid, (x, y, f) =>
            Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(3, 3)) < 2.8f ? new Color(1, 1, 1, Hash(x, y, 4) > .3f ? 1 : .8f) : Color.clear)[0];
        public static Sprite Bat => Frames("p_bat", 9, 5, 1, Mid, (x, y, f) =>
            (y == 2 && x >= 3 && x <= 5) || (y == 3 && (x == 1 || x == 2 || x == 6 || x == 7)) || (y == 4 && (x == 0 || x == 8)) || (y == 1 && x == 4) ? Color.white : Color.clear)[0];
        public static Sprite Fang => Frames("p_fang", 5, 7, 1, Mid, (x, y, f) => Mathf.Abs(x - 2) <= y / 3 ? Color.white : Color.clear)[0];

        // ── status overlays ──
        // A block of ice a body stands in: faceted, see-through, a rim of white where the light catches it.
        public static Sprite IceBlock => Frames("s_iceblock", 36, 48, 1, new Vector2(.5f, 0), (x, y, f) =>
        {
            int w = 36, h = 48;
            bool rim = x == 0 || x == w - 1 || y == 0 || y == h - 1 || (x < 3 && y > h - 4) || (x > w - 4 && y > h - 4);
            if ((x < 2 || x > w - 3) && (y > h - 3)) return Color.clear; // bevelled corners
            float facet = ((x * 3 + y * 2) / 17) % 2 == 0 ? .1f : 0;
            bool shine = (x + y) % 23 == 0 || (x + y) % 23 == 1;
            if (rim) return new Color(.85f, .97f, 1f, .9f);
            if (shine && y > 8) return new Color(1, 1, 1, .75f);
            if (x == w / 2 + (y / 7) % 3 - 1 && y % 5 != 0) return new Color(.6f, .85f, 1f, .45f); // a crack
            return new Color(.55f + facet, .82f + facet, 1f, .34f + facet);
        })[0];

        // Tiling textures laid over the body's own silhouette (the unit's sprite mask).
        public static Sprite IceSkin => Frames("s_iceskin", 16, 16, 1, Mid, (x, y, f) =>
        {
            float n = Fbm(x * .35f, y * .35f, 41);
            bool line = Mathf.Abs((x - y * .6f) % 7) < .6f || Mathf.Abs((x + y * .8f + 3) % 9) < .5f;
            return line ? new Color(1, 1, 1, .8f) : new Color(.62f + n * .3f, .88f, 1f, .62f);
        }, true)[0];

        public static Sprite StoneSkin => Frames("s_stoneskin", 16, 16, 1, Mid, (x, y, f) =>
        {
            float n = Fbm(x * .45f, y * .45f, 43);
            bool crack = Mathf.Abs(Noise(x * .3f, y * .3f, 47) - .5f) < .045f;
            float g = .42f + n * .32f;
            return crack ? new Color(.18f, .16f, .14f, .95f) : new Color(g, g * .96f, g * .9f, .9f);
        }, true)[0];

        public static Sprite FrostSkin => Frames("s_frostskin", 16, 16, 1, Mid, (x, y, f) =>
            Hash(x, y, 49) > .82f ? new Color(1, 1, 1, .85f) : new Color(.7f, .9f, 1f, .25f), true)[0];

        public static Sprite Tint => Frames("s_tint", 4, 4, 1, Mid, (x, y, f) => Color.white, true)[0];

        // Little flames (loop) that lick up from a burning body.
        public static Sprite[] Flame(SoulFxPalette palette)
        {
            var pal = Colors(palette);
            const int w = 10, h = 16, frames = 4;
            return Frames("s_flame" + palette, w, h, frames, new Vector2(.5f, 0), (x, y, f) =>
            {
                float dx = (x - 4.5f) / 4.5f, ty = y / (float)h;
                float width = (1 - ty) * (1 - ty * .3f);
                float wobble = (Noise(y * .4f - f * 1.4f, f, 51) - .5f) * .5f;
                float v = 1 - Mathf.Abs(dx - wobble * ty) / Mathf.Max(.05f, width);
                v = v * (1.1f - ty * .6f) + (Noise(x * .6f, y * .5f - f, 53) - .5f) * .3f;
                return Shade(pal, v);
            });
        }

        // A free-floating soul: a closed round base, a wavering tip, and transparent margins on every side.
        public static Sprite[] FloatingWisp(SoulFxPalette palette)
        {
            var pal = Colors(palette);
            const int w = 16, h = 24, frames = 6;
            return Frames("floatingwisp" + palette, w, h, frames, Mid, (x, y, f) =>
            {
                if (x < 2 || x >= w - 2 || y < 2 || y >= h - 2) return Color.clear;
                float phase = f * Mathf.PI * 2 / frames;
                float dx = x - 7.5f, dy = y - 7.5f;
                float body = 1 - Mathf.Sqrt(dx * dx / (4.8f * 4.8f) + dy * dy / (5.2f * 5.2f));
                float rise = Mathf.Clamp01(dy / 13.5f);
                float bend = Mathf.Sin(y * .38f - phase) * 1.8f * rise;
                float tail = dy >= 0 ? (1 - Mathf.Abs(dx - bend) / Mathf.Max(.4f, 4.2f * (1 - rise))) * (1 - rise) : 0;
                return Shade(pal, Mathf.Max(body * 1.4f, tail));
            });
        }

        // A spiral (confusion) and a chain seal (silence), both small, over the head.
        public static Sprite[] Swirl => Frames("s_swirl", 16, 16, 4, Mid, (x, y, f) =>
        {
            float dx = x - 7.5f, dy = y - 7.5f, r = Mathf.Sqrt(dx * dx + dy * dy);
            float a = Mathf.Atan2(dy, dx) + f * Mathf.PI / 2;
            float spiral = Mathf.Repeat(a / (Mathf.PI * 2) * 3.5f - r * .45f, 1);
            return r < 7.5f && spiral < .28f ? new Color(1, 1, 1, 1 - r / 9) : Color.clear;
        });

        public static Sprite Seal => Frames("s_seal", 15, 15, 1, Mid, (x, y, f) =>
        {
            float d = Vector2.Distance(new Vector2(x, y), new Vector2(7, 7));
            bool ring = Mathf.Abs(d - 6.3f) < .8f;
            bool cross = (Mathf.Abs(x - y) <= 0 || Mathf.Abs(x + y - 14) <= 0) && d < 6;
            bool link = cross && (x + y) % 3 != 0;
            return ring ? Color.white : link ? new Color(1, 1, 1, .9f) : Color.clear;
        })[0];

        public static Sprite DownArrow => Frames("s_down", 7, 8, 1, Mid, (x, y, f) =>
            (x == 3 && y >= 3) || (y <= 3 && Mathf.Abs(x - 3) <= y) ? Color.white : Color.clear)[0];

        // A shackle ring laid on the ground (둔화).
        public static Sprite Shackle => Frames("s_shackle", 32, 32, 1, Mid, (x, y, f) =>
        {
            float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(16, 16));
            bool ring = Mathf.Abs(d - 13) < 1.6f;
            bool link = ring && Mathf.Repeat(Mathf.Atan2(y - 16, x - 16) * 12 / (Mathf.PI * 2), 1) < .6f;
            return link ? Color.white : ring ? new Color(1, 1, 1, .45f) : Color.clear;
        })[0];

        // A wisp of dread (공포): a small purple flame that wavers.
        public static Sprite[] Wisp => Flame(SoulFxPalette.Dark);
    }
}
