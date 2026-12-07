using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SoulMercenaries
{
    // 연금술 공방's pixel art: the drawn iron cauldron and the procedural brew's surface
    // (grey shades, tinted by the elixir's grade colour), plus the small UI movers its show uses —
    // frame players, a shake, rising bubbles and a delayed call.
    public static class SoulAlchemyArt
    {
        public const int Scale = 4;                                 // one art pixel = 4 UI units
        public const int PotWidth = 64, PotHeight = 52;
        public static readonly Vector2 MouthOffset = new Vector2(0, 11 * Scale); // the mouth's centre from the pot's centre
        public const int MouthWidth = 42 * Scale;
        public const int BrewWidth = 48, BrewHeight = 10;

        static readonly Dictionary<string, Sprite[]> cache = new Dictionary<string, Sprite[]>();

        static Sprite[] Paint(string key, int width, int height, int frames, Func<int, int, int, Color> paint)
        {
            if (cache.TryGetValue(key, out var hit) && hit[0] != null) return hit;
            var result = new Sprite[frames];
            for (int f = 0; f < frames; f++)
            {
                var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
                {
                    filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontUnloadUnusedAsset, name = "SoulAlchemy_" + key,
                };
                var pixels = new Color[width * height];
                for (int y = 0; y < height; y++) for (int x = 0; x < width; x++) pixels[y * width + x] = paint(x, y, f);
                texture.SetPixels(pixels);
                texture.Apply();
                result[f] = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect);
                result[f].hideFlags = HideFlags.DontUnloadUnusedAsset;
            }
            cache[key] = result;
            return result;
        }

        static readonly Color Outline = Hex("101016"), Dark = Hex("23232C"), Mid = Hex("383A48"), Light = Hex("565A6E"), Shine = Hex("9096B0"),
            Inside = Hex("07070A"), Brass = Hex("B08A3C"), BrassDark = Hex("6E5220");

        static Color Hex(string code) { ColorUtility.TryParseHtmlString("#" + code, out var c); return c; }

        // The drawn cauldron; the code picture stands in if its resource is missing.
        public static Sprite Cauldron => Resources.Load<Sprite>("SoulAlchemy/cauldron") ?? Paint("cauldron", PotWidth, PotHeight, 1, (x, y, f) =>
        {
            float px = x + .5f, py = y + .5f;
            // rim (an oval ring) and its mouth
            float rx = (px - 32) / 29f, ry = (py - 37) / 6.5f, rim = rx * rx + ry * ry;
            float mx = (px - 32) / 24f, my = (py - 37.5f) / 4.2f, mouth = mx * mx + my * my;
            if (mouth <= 1) return my > .35f ? Dark : Inside;
            if (rim <= 1)
            {
                if (rim > .86f) return Outline;
                return py > 38.5f ? (px < 26 ? Shine : Light) : Mid;
            }
            // belly
            float bx = (px - 32) / 27f, by = (py - 22) / 19f, belly = bx * bx + by * by;
            if (belly <= 1 && py < 35)
            {
                if (belly > .9f) return Outline;
                if (py > 28.5f && py < 31) return py > 30 ? Brass : BrassDark;          // the band
                float light = -bx * .7f + by * .5f;                                     // lit from the top left
                if (light > .55f && bx < -.25f && bx > -.62f) return Shine;
                return light > .2f ? Light : light > -.35f ? Mid : Dark;
            }
            // handles: small rings on either side
            foreach (float hx in new[] { 4.5f, 59.5f })
            {
                float d = Vector2.Distance(new Vector2(px, py), new Vector2(hx, 30));
                if (d < 4.2f && d > 2.2f) return d > 3.5f ? Outline : Mid;
            }
            // legs
            foreach (float lx in new[] { 15f, 32f, 49f })
            {
                if (Mathf.Abs(px - lx) < 3.5f && py < 7 && py > 0)
                    return Mathf.Abs(px - lx) > 2.6f || py < 1.2f ? Outline : px < lx ? Light : Dark;
            }
            return Color.clear;
        })[0];

        // The brew's surface (looping): pale grey so the Image's colour tints it, a darker edge, swells and popping
        // bubbles.
        public static Sprite[] Brew => Paint("brew", BrewWidth, BrewHeight, 8, (x, y, f) =>
        {
            float px = x + .5f, py = y + .5f;
            float ex = (px - 24) / 23.5f, ey = (py - 5) / 4.6f, d = ex * ex + ey * ey;
            if (d > 1) return Color.clear;
            if (d > .78f) return new Color(.55f, .55f, .55f, 1);
            float wave = Mathf.Sin(px * .5f + f * .8f) * .5f + Mathf.Sin(px * .23f - f * 1.3f + py) * .5f;
            float v = .78f + wave * .1f + (ey > .2f ? .08f : 0);
            // bubbles: each at its own place, swelling for a few frames then gone
            for (int b = 0; b < 4; b++)
            {
                int born = (b * 3 + 1) % 8, age = (f - born + 8) % 8;
                if (age > 3) continue;
                float bxp = 8 + b * 10.5f + (b % 2) * 3, byp = 4 + (b % 3);
                float r = .8f + age * .7f, dist = Vector2.Distance(new Vector2(px, py), new Vector2(bxp, byp));
                if (dist < r && dist > r - 1f) return Color.white;
                if (dist <= r - 1f) v = Mathf.Max(v, .9f);
            }
            float shade = Mathf.Round(v * 6) / 6f;
            return new Color(shade, shade, shade, 1);
        });

        // 영약 병: one shape per grade (1 조잡한 vial … 6 전설의 winged crystal), 16×20 art pixels. Legend: . clear, o outline,
        // e empty glass, w shine, L/l/h liquid (mid/dark/light — painted in the liquid colour), k crack, c cork, r/R wax,
        // m/M silver, G/D gold, s sparkle. Stand-ins used only when the drawn bottles (Resources/SoulAlchemy) are missing.
        static readonly string[][] Bottles =
        {
            new[]
            {
                "................",
                "................",
                ".......cc.......",
                "......cccc......",
                "......occo......",
                "......oeeo......",
                "......owoo......",
                "......oweo......",
                "......oLLo......",
                "......ohLo......",
                "......ohLo......",
                "......oLLo......",
                "......oLko......",
                "......oLlo......",
                "......oLlo......",
                "......ollo......",
                ".......oo.......",
                "................",
                "................",
                "................",
            },
            new[]
            {
                "................",
                "......cccc......",
                "......cccc......",
                ".....oooooo.....",
                "......oeeo......",
                "......oweo......",
                "......oeeo......",
                ".....oeeeeo.....",
                "....oweeeeeo....",
                "...owLLLLLLLo...",
                "...ohLLLLLLLo...",
                "..ohLLLLLLLLLo..",
                "..ohLLLLLLLLLo..",
                "..oLLLLLLLLLlo..",
                "..oLLLLLLLLllo..",
                "...oLLLLLLllo...",
                "...olLLLLlllo...",
                "....ollllllo....",
                ".....oooooo.....",
                "................",
            },
            new[]
            {
                "................",
                "......rrrr......",
                ".....rrRrrr.....",
                "......cccc......",
                ".....mmmmmm.....",
                "......oweo......",
                "......oeeo......",
                ".....oweeeo.....",
                "....oweeeeeo....",
                "...oweLLLLLLo...",
                "...ohLLLLLLLo...",
                "..ohLLLLLLLLLo..",
                "..ohLLLLLLLLLo..",
                "..oLLLLLLLLLlo..",
                "..oLLLLLLLLllo..",
                "..oLLLLLLLLllo..",
                "...oLLLLLLllo...",
                "...mmmmmmmmmm...",
                "....MMMMMMMM....",
                "................",
            },
            new[]
            {
                ".......mm.......",
                "......mwmm......",
                "......mmmm......",
                ".....mmmmmm.....",
                "......oeeo......",
                "......oweo......",
                ".....oweeeo.....",
                "....oweeeeeo....",
                "...oweLLLLLLo...",
                "..ohLLLLLLLLLo..",
                ".ohLLLLwLLLLLlo.",
                "ohLLLLLwLLLLLllo",
                ".oLLLLLwLLLLllo.",
                "..oLLLLLLLLllo..",
                "...oLLLLLLllo...",
                "....oLLLLllo....",
                ".....oLLllo.....",
                "......olllo.....",
                ".......ooo......",
                "................",
            },
            new[]
            {
                ".......GG.......",
                "......GwGG......",
                ".....GGGGGG.....",
                "......oeeo......",
                "......oweo......",
                ".....GGGGGG.....",
                "....oweeeeeo....",
                "...oweLLLLLLo...",
                "...ohLLLLLLLo...",
                "...ohLLLLLLLo...",
                "...GGGGGGGGGG...",
                "...ohLLLLLLLo...",
                "...oLLLLLLLlo...",
                "...oLLLLLLLlo...",
                "...oLLLLLLllo...",
                "...oLLLLLLllo...",
                "...olLLLLlllo...",
                "..GGGGGGGGGGGG..",
                "..DDDDDDDDDDDD..",
                "................",
            },
            new[]
            {
                "s......GG......s",
                "......GwGG......",
                ".....GGGGGG.....",
                ".......oo.......",
                "......oweo......",
                "GG...GGGGGG...GG",
                "GGG.oweeeeeo.GGG",
                ".GGowLLLLLLLoGG.",
                ".GohLLLLLLLLLoG.",
                "..ohLLLLLLLLLo..",
                ".ohLLLLwLLLLLlo.",
                ".ohLLLwwwLLLLlo.",
                ".oLLLLLwLLLLLlo.",
                "..oLLLLLLLLLlo..",
                "...oLLLLLLLllo..",
                "....oLLLLLllo...",
                ".....olLLllo....",
                "....GGolllloGG..",
                "...GDDGooooGDDG.",
                "s...............",
            },
        };

        // The liquid of an elixir by its strongest stat: six colours apart from each other (the UI's stat colours put
        // 정신력 and 운 both in yellow). 근력 red, 체력 green, 민첩 sky blue, 마력 violet, 정신력 deep blue, 운 gold.
        public static Color Liquid(StatType stat)
        {
            switch (stat)
            {
                case StatType.Strength: return new Color(.9f, .27f, .22f);
                case StatType.Vitality: return new Color(.35f, .82f, .3f);
                case StatType.Agility: return new Color(.4f, .82f, .95f);
                case StatType.Magic: return new Color(.68f, .38f, .95f);
                case StatType.Will: return new Color(.27f, .38f, .92f);
                case StatType.Luck: return new Color(1f, .78f, .2f);
                default: return new Color(.55f, .6f, .75f);
            }
        }

        static readonly Dictionary<string, Sprite> potions = new Dictionary<string, Sprite>();

        // The bottle of a grade filled with `liquid` (the elixir's strongest stat's colour), as one sprite.
        public static Sprite Potion(int grade, Color liquid)
        {
            grade = Mathf.Clamp(grade, 1, Bottles.Length);
            string key = grade + ColorUtility.ToHtmlStringRGB(liquid);
            if (potions.TryGetValue(key, out var hit) && hit != null) return hit;
            var drawn = Drawn(grade, liquid);
            if (drawn != null) return potions[key] = drawn;
            var rows = Bottles[grade - 1];
            Color dark = Color.Lerp(liquid, Color.black, .4f), light = Color.Lerp(liquid, Color.white, .35f);
            var sprite = Paint("potion" + key, rows[0].Length, rows.Length, 1, (x, y, f) =>
            {
                switch (rows[rows.Length - 1 - y][x])
                {
                    case 'o': return Hex("14121E");
                    case 'e': return new Color(.67f, .78f, .86f, .35f);
                    case 'w': return new Color(1, 1, 1, .9f);
                    case 'L': return liquid;
                    case 'l': return dark;
                    case 'h': return light;
                    case 'k': return Hex("1E191E");
                    case 'c': return Hex("966437");
                    case 'r': return Hex("AA1E28");
                    case 'R': return Hex("E65050");
                    case 'm': return Hex("AAB2C3");
                    case 'M': return Hex("646A7A");
                    case 'G': return Hex("EBB93C");
                    case 'D': return Hex("96691E");
                    case 's': return Hex("FFFAC8");
                    default: return Color.clear;
                }
            })[0];
            potions[key] = sprite;
            return sprite;
        }

        // The drawn bottle (Resources/SoulAlchemy: elixir_bottle_N over elixir_liquid_N, the grey liquid times `liquid`),
        // flattened into one sprite so a tooltip's single icon can show it too. Null when the art is missing or unreadable
        // (its import keeps Read/Write on): the code bottle stands in.
        static Sprite Drawn(int grade, Color liquid)
        {
            var bottle = Resources.Load<Texture2D>($"SoulAlchemy/elixir_bottle_{grade}");
            var fill = Resources.Load<Texture2D>($"SoulAlchemy/elixir_liquid_{grade}");
            if (bottle == null || fill == null || !bottle.isReadable || !fill.isReadable || bottle.width != fill.width || bottle.height != fill.height) return null;
            var top = bottle.GetPixels32();
            var under = fill.GetPixels32();
            var pixels = new Color32[top.Length];
            for (int i = 0; i < top.Length; i++)
            {
                Color c = under[i];
                c = new Color(c.r * liquid.r, c.g * liquid.g, c.b * liquid.b, c.a);
                Color t = top[i];
                // the bottle over the liquid
                float a = t.a + c.a * (1 - t.a);
                pixels[i] = a <= 0 ? new Color32(0, 0, 0, 0) : (Color32)new Color((t.r * t.a + c.r * c.a * (1 - t.a)) / a, (t.g * t.a + c.g * c.a * (1 - t.a)) / a, (t.b * t.a + c.b * c.a * (1 - t.a)) / a, a);
            }
            var texture = new Texture2D(bottle.width, bottle.height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontUnloadUnusedAsset, name = $"SoulAlchemy_potion{grade}",
            };
            texture.SetPixels32(pixels);
            texture.Apply();
            var sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect);
            sprite.hideFlags = HideFlags.DontUnloadUnusedAsset;
            return sprite;
        }

        // The fire under the pot (looping): tongues of flame, hot at the root, licking up unevenly.
        public static Sprite[] Flames => Paint("flames", 40, 24, 6, (x, y, f) =>
        {
            var pal = SoulFxArt.Colors(SoulFxPalette.Fire);
            float px = x + .5f, cx = (px - 20) / 20f;
            float tongues = Mathf.Sin(px * .9f + f * 1.9f) * .5f + Mathf.Sin(px * .37f - f * 1.3f + 1.7f) * .5f;
            float height = (1 - cx * cx) * 19 + tongues * 4.5f + 2;
            if (y + .5f > height) return Color.clear;
            float v = 1 - (y + .5f) / height;
            if (v * (1 - Mathf.Abs(cx)) > .55f) return pal[0];
            if (v > .5f) return pal[1];
            if (v > .22f) return pal[2];
            return new Color(pal[3].r, pal[3].g, pal[3].b, .85f);
        });

        // An elixir grade's FX palette (1 조잡한 … 6 전설의).
        public static SoulFxPalette Palette(int grade)
        {
            switch (Mathf.Clamp(grade, 1, 6))
            {
                case 1: return SoulFxPalette.Smoke;
                case 2: return SoulFxPalette.Steel;
                case 3: return SoulFxPalette.Poison;
                case 4: return SoulFxPalette.Water;
                case 5: return SoulFxPalette.Arcane;
                default: return SoulFxPalette.Holy;
            }
        }

        // ── movers ──

        // Frames played on an Image placed at `at` from `parent`'s centre (size: UI units across); once, or looping.
        public static Image Play(Transform parent, Sprite[] frames, Vector2 at, float size, float fps = 14, bool loop = false, Color? tint = null, float delay = 0)
        {
            var image = SoulUi.Icon(parent, frames[0], size, "Fx");
            image.color = tint ?? Color.white;
            var rect = image.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
            rect.anchoredPosition = at;
            rect.sizeDelta = new Vector2(size, size * frames[0].rect.height / frames[0].rect.width);
            var player = image.gameObject.AddComponent<SoulUiFrames>();
            player.Frames = frames;
            player.Fps = fps;
            player.Loop = loop;
            player.Delay = delay;
            if (delay > 0) image.enabled = false;
            return image;
        }

        public static void Shake(RectTransform rect, float power, float time, bool grow = false)
        {
            var shake = rect.gameObject.AddComponent<SoulUiShake>();
            shake.Power = power;
            shake.Time = time;
            shake.Grow = grow;
        }

        // A word floating up from `at` and fading ("+6 근력").
        public static void Float(RectTransform parent, string text, Color color, Vector2 at, float size = 40, float rise = 130, float time = 1.1f, float delay = 0)
        {
            var label = SoulUi.Text(parent, text, 16, color, TMPro.TextAlignmentOptions.Center, "Float");
            label.fontSize = size;
            label.fontStyle = TMPro.FontStyles.Bold;
            label.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            label.outlineWidth = 0;
            var rect = label.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
            rect.sizeDelta = new Vector2(400, size * 1.4f);
            rect.anchoredPosition = at;
            var lift = label.gameObject.AddComponent<SoulUiFloat>();
            lift.Rise = rise;
            lift.Time = time;
            lift.Delay = delay;
            if (delay > 0) label.alpha = 0;
        }

        // A bounce of scale: up past full and back (squash: wider and lower, a slump).
        public static void Punch(RectTransform rect, float amount, float time = .35f, bool squash = false)
        {
            var punch = rect.gameObject.AddComponent<SoulUiPunch>();
            punch.Amount = amount;
            punch.Time = time;
            punch.Squash = squash;
        }

        public static void After(GameObject host, float delay, Action then)
        {
            var wait = host.AddComponent<SoulUiDelay>();
            wait.Delay = delay;
            wait.Then = then;
        }

        // Bubbles and motes rising from a band (width, at `at` from `parent`'s centre): `rate` a second.
        public static SoulUiBubbles Bubbles(RectTransform parent, Vector2 at, float width, Color color, float rate, float rise = 150)
        {
            var bubbles = parent.gameObject.AddComponent<SoulUiBubbles>();
            bubbles.At = at;
            bubbles.Width = width;
            bubbles.Color = color;
            bubbles.Rate = rate;
            bubbles.Rise = rise;
            return bubbles;
        }
    }

    // Steps an Image through its frames (unscaled time); a one-shot hides at the end.
    public sealed class SoulUiFrames : MonoBehaviour
    {
        public Sprite[] Frames;
        public float Fps = 14, Delay;
        public bool Loop;
        Image image;
        float time;

        void Update()
        {
            if (image == null) image = GetComponent<Image>();
            if (image == null || Frames == null || Frames.Length == 0) return;
            time += Time.unscaledDeltaTime;
            float t = time - Delay;
            if (t < 0) return;
            int frame = Mathf.FloorToInt(t * Fps);
            if (!Loop && frame >= Frames.Length) { image.enabled = false; Destroy(this); return; }
            image.enabled = true;
            image.sprite = Frames[Loop ? frame % Frames.Length : frame];
        }
    }

    // Jitters a RectTransform about where it stood, dying away (or building up, Grow) over Time.
    public sealed class SoulUiShake : MonoBehaviour
    {
        public float Power = 10, Time = .3f;
        public bool Grow;
        RectTransform rect;
        Vector2 home;
        float time;

        void Start() { rect = (RectTransform)transform; home = rect.anchoredPosition; }

        void Update()
        {
            if (rect == null) return;
            time += UnityEngine.Time.unscaledDeltaTime;
            float k = time / Time;
            if (k >= 1) { rect.anchoredPosition = home; Destroy(this); return; }
            float power = Power * (Grow ? k * k : (1 - k) * (1 - k));
            rect.anchoredPosition = home + new Vector2(UnityEngine.Random.Range(-1f, 1f), UnityEngine.Random.Range(-1f, 1f)) * power;
        }

        void OnDestroy() { if (rect != null) rect.anchoredPosition = home; }
    }

    public sealed class SoulUiFloat : MonoBehaviour
    {
        public float Rise = 130, Time = 1.1f, Delay;
        TMPro.TMP_Text text;
        Vector2 home;
        float time;
        bool started;

        void Update()
        {
            if (!started) { started = true; text = GetComponent<TMPro.TMP_Text>(); home = ((RectTransform)transform).anchoredPosition; }
            time += UnityEngine.Time.unscaledDeltaTime;
            float k = (time - Delay) / Time;
            if (k < 0) return;
            if (k >= 1) { if (text != null) text.alpha = 0; Destroy(this); return; }
            float ease = 1 - (1 - k) * (1 - k);
            ((RectTransform)transform).anchoredPosition = home + new Vector2(0, Rise * ease);
            transform.localScale = Vector3.one * (k < .15f ? Mathf.Lerp(.5f, 1.15f, k / .15f) : Mathf.Lerp(1.15f, 1f, Mathf.Min(1, (k - .15f) / .2f)));
            if (text != null) text.alpha = k < .6f ? 1 : 1 - (k - .6f) / .4f;
        }
    }

    public sealed class SoulUiPunch : MonoBehaviour
    {
        public float Amount = .15f, Time = .35f;
        public bool Squash;
        float time;

        void Update()
        {
            time += UnityEngine.Time.unscaledDeltaTime;
            float k = time / Time;
            if (k >= 1) { transform.localScale = Vector3.one; Destroy(this); return; }
            float wave = Mathf.Sin(k * Mathf.PI) * (1 - k * .5f) * Amount;
            transform.localScale = Squash ? new Vector3(1 + wave, 1 - wave, 1) : new Vector3(1 + wave, 1 + wave, 1);
        }

        void OnDestroy() => transform.localScale = Vector3.one;
    }

    public sealed class SoulUiDelay : MonoBehaviour
    {
        public float Delay;
        public Action Then;
        float time;

        void Update()
        {
            time += Time.unscaledDeltaTime;
            if (time < Delay) return;
            var then = Then;
            Destroy(this);
            then?.Invoke();
        }
    }

    // Bubbles (pooled Images) rising off a band and fading.
    public sealed class SoulUiBubbles : MonoBehaviour
    {
        public Vector2 At;
        public float Width = 160, Rate = 4, Rise = 150;
        public Color Color = Color.white;
        readonly List<(RectTransform rect, Image image, float age, float life, float drift)> live = new List<(RectTransform, Image, float, float, float)>();
        float owed;

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            owed += Rate * dt;
            while (owed >= 1)
            {
                owed -= 1;
                bool mote = UnityEngine.Random.value < .35f;
                var image = SoulUi.Icon(transform, mote ? SoulFxArt.Mote : SoulFxArt.Bubble, 1, "Bubble");
                var rect = image.rectTransform;
                rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
                float size = UnityEngine.Random.Range(12f, mote ? 16f : 28f);
                rect.sizeDelta = new Vector2(size, size);
                rect.anchoredPosition = At + new Vector2(UnityEngine.Random.Range(-Width / 2, Width / 2), 0);
                live.Add((rect, image, 0, UnityEngine.Random.Range(.7f, 1.3f), UnityEngine.Random.Range(-30f, 30f)));
            }
            for (int i = live.Count - 1; i >= 0; i--)
            {
                var (rect, image, age, life, drift) = live[i];
                age += dt;
                if (rect == null || image == null || age >= life)
                {
                    if (rect != null) SoulUiPool.Release(rect.gameObject);
                    live.RemoveAt(i);
                    continue;
                }
                float k = age / life;
                rect.anchoredPosition += new Vector2(drift * dt, Rise / life * dt);
                image.color = new Color(Color.r, Color.g, Color.b, Color.a * (k < .2f ? k / .2f : 1 - (k - .2f) / .8f));
                live[i] = (rect, image, age, life, drift);
            }
        }

        void OnDestroy()
        {
            foreach (var (rect, _, _, _, _) in live) if (rect != null && rect.parent == transform) SoulUiPool.Release(rect.gameObject);
            live.Clear();
        }
    }
}
