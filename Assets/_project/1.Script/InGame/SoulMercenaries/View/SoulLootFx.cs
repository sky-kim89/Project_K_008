using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SoulMercenaries
{
    // Found gear and souls on screen: a find lying on the floor is a light (SoulLootLight) — its grade in its colour,
    // its size, a pillar from 평범한 on, sparkles from 정교한, rays from 명장의; the moment it falls a burst
    // (SoulLootFx.Burst) that grows with the grade; picked up, it flies to the card of the one who put it on, or to the
    // bag (SoulUiFlight). Souls get the same burst by their grade.
    public static class SoulLootFx
    {
        // 0 … 1 by grade: gear 1 조잡한 … 6 전설의, souls 1 … 8 (the floor they come from)
        public static float GearPower(int grade) => Mathf.Clamp01((grade - 1) / 5f);
        public static float SoulPower(int grade) => Mathf.Clamp01((grade - 1) / 7f);

        public const float RingAt = .35f, SparkAt = .55f, BeamAt = .75f, CrownAt = .95f;

        // The moment something falls or is torn loose: a flash, then by power a ring, a shower of sparks, a pillar of
        // light and a shake, a second ring at the very top. Returns the shake it asked for (0: none).
        public static float Burst(Transform parent, Vector3 at, Color color, float power)
        {
            SoulLootFlash.Spawn(parent, at, SoulFxArt.Glow, color, .9f + 1.6f * power, .45f + .25f * power, 870);
            SoulLootFlash.Spawn(parent, at, SoulFxArt.Glow, Color.white, .45f + .7f * power, .25f, 871);
            if (power >= RingAt) SoulRingFx.Spawn(parent, at, .9f + 1.4f * power);
            if (power >= CrownAt) SoulRingFx.Spawn(parent, at, 3.4f);
            if (power >= SparkAt)
            {
                int sparks = 6 + Mathf.RoundToInt(10 * power);
                for (int i = 0; i < sparks; i++) SoulLootSpark.Spawn(parent, at, color, i * Mathf.PI * 2 / sparks, 1.4f + 1.8f * power);
            }
            if (power < BeamAt) return 0;
            var pillar = SoulLootFlash.Spawn(parent, at + Vector3.down * .2f, SoulLootArt.Beam, color, 1, .9f, 869);
            pillar.Stretch(new Vector3(1.1f + power, 5f + 4f * power, 1));
            float shake = .2f + .35f * (power - BeamAt) / (1 - BeamAt);
            CameraShaker.Impulse(shake, at);
            return shake;
        }
    }

    // Pictures made here (white, tinted by the player) and the bag.
    public static class SoulLootArt
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        static Sprite Make(string key, int width, int height, Vector2 pivot, float ppu, Func<int, int, Color> paint, bool smooth = false)
        {
            if (cache.TryGetValue(key, out var hit)) return hit;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            { filterMode = smooth ? FilterMode.Bilinear : FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontUnloadUnusedAsset };
            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++) for (int x = 0; x < width; x++) pixels[y * width + x] = paint(x, y);
            texture.SetPixels(pixels);
            texture.Apply();
            var sprite = Sprite.Create(texture, new Rect(0, 0, width, height), pivot, ppu, 0, SpriteMeshType.FullRect);
            sprite.hideFlags = HideFlags.DontUnloadUnusedAsset;
            return cache[key] = sprite;
        }

        // A pillar of light standing on its foot: bright down the middle, fading to the sides and upwards (1 × 1 world unit).
        public static Sprite Beam => Make("loot_beam", 16, 16, new Vector2(.5f, 0), 16, (x, y) =>
        {
            float side = 1 - Mathf.Abs(x + .5f - 8) / 8f;
            float up = 1 - y / 15f;
            return new Color(1, 1, 1, Mathf.Pow(side, 1.6f) * up * up);
        }, true);

        // Thin rays out of a point (명장의 · 전설의), turned slowly.
        public static Sprite Rays => Make("loot_rays", 48, 48, new Vector2(.5f, .5f), 32, (x, y) =>
        {
            var d = new Vector2(x + .5f - 24, y + .5f - 24);
            float r = d.magnitude / 24f;
            if (r > 1) return Color.clear;
            float angle = Mathf.Atan2(d.y, d.x);
            float ray = Mathf.Pow(Mathf.Abs(Mathf.Cos(angle * 4)), 18) + .6f * Mathf.Pow(Mathf.Abs(Mathf.Cos(angle * 4 + Mathf.PI / 4)), 30);
            return new Color(1, 1, 1, Mathf.Clamp01(ray) * (1 - r) * (1 - r));
        }, true);

        // The bag (in-game HUD).
        static readonly string[] BagRows =
        {
            "......####......",
            ".....#oooo#.....",
            "....#o#..#o#....",
            "....#o#..#o#....",
            "...##########...",
            "..#llllllllll#..",
            ".#bbbbbbbbbbbb#.",
            ".#bbbbyyyybbbb#.",
            "#bbbbbyddybbbbb#",
            "#bbbbbyyyybbbbb#",
            "#bbbbbbbbbbbbbb#",
            "#bbbbbbbbbbbbbb#",
            "#dbbbbbbbbbbbbd#",
            ".#dbbbbbbbbbbd#.",
            "..#dddddddddd#..",
            "...##########...",
        };

        public static Sprite Bag => Make("loot_bag", 16, 16, new Vector2(.5f, .5f), 16, (x, y) =>
        {
            switch (BagRows[15 - y][x])
            {
                case '#': return new Color(.18f, .1f, .05f);
                case 'o': return new Color(.55f, .34f, .16f);
                case 'l': return new Color(.86f, .6f, .32f);
                case 'b': return new Color(.7f, .45f, .2f);
                case 'd': return new Color(.5f, .3f, .13f);
                case 'y': return new Color(1f, .84f, .35f);
                default: return Color.clear;
            }
        });
    }

    // A find lying on the floor, as light. The party's session owns the find (SoulGroundLoot); the world view keeps
    // one of these a find and lets it go when it is picked up.
    public sealed class SoulLootLight : MonoBehaviour
    {
        const float Hop = .4f, HopHeight = .9f, FadeTime = .25f;
        const float HoverScale = 1.25f;

        static readonly float[] GlowSize = { .75f, .85f, 1.05f, 1.25f, 1.5f, 1.85f };
        static readonly float[] BeamHeight = { 0, .9f, 1.6f, 2.4f, 3.3f, 4.4f };
        static readonly float[] BeamWidth = { 0, .3f, .36f, .44f, .52f, .62f };
        static readonly int[] Motes = { 0, 0, 1, 3, 5, 8 };

        const float LabelSize = 3.2f, LabelDrop = -.28f;

        SpriteRenderer glow, core, beam, rays;
        TMPro.TextMeshPro label; // the piece's name under the light, in its grade's colour
        readonly List<(SpriteRenderer mote, float phase, float speed, float radius)> motes = new List<(SpriteRenderer, float, float, float)>();
        Color color;
        int tier;
        float age, fading = -1, seed;
        bool hovered;
        float hoverScale = 1;

        public static SoulLootLight Spawn(Transform parent, Vector3 at, int grade, string name = null)
        {
            var root = new GameObject("Loot");
            root.transform.SetParent(parent, false);
            root.transform.position = at;
            var light = root.AddComponent<SoulLootLight>();
            light.Build(grade);
            if (!string.IsNullOrEmpty(name))
            {
                light.label = SoulSprites.WorldText("Name", root.transform, name, LabelSize, Color.Lerp(light.color, Color.white, .2f), 906);
                light.label.fontStyle = TMPro.FontStyles.Bold;
                light.label.outlineWidth = .35f;
                light.label.transform.localPosition = new Vector3(0, LabelDrop, 0);
            }
            return light;
        }

        void Build(int grade)
        {
            tier = Mathf.Clamp(grade, 1, SoulItemRules.MaxGrade) - 1;
            color = SoulItemRules.GradeColor(grade);
            seed = UnityEngine.Random.value * 10;
            glow = SoulSprites.Renderer("Glow", transform, SoulFxArt.Glow, Faded(color, .55f), 101);
            glow.transform.localScale = new Vector3(2.2f, 1.1f, 1) * GlowSize[tier];
            if (BeamHeight[tier] > 0)
            {
                beam = SoulSprites.Renderer("Beam", transform, SoulLootArt.Beam, Faded(color, .5f), 102);
                beam.transform.localScale = new Vector3(BeamWidth[tier], BeamHeight[tier], 1);
            }
            if (tier >= 4)
            {
                rays = SoulSprites.Renderer("Rays", transform, SoulLootArt.Rays, Faded(color, .7f), 103);
                rays.transform.localScale = Vector3.one * (1.2f + .4f * (tier - 4));
            }
            core = SoulSprites.Renderer("Core", transform, SoulFxArt.Glow, Color.Lerp(color, Color.white, .55f), 104);
            core.transform.localScale = Vector3.one * (.45f + .08f * tier);
            for (int i = 0; i < Motes[tier]; i++)
            {
                var mote = SoulSprites.Renderer("Mote", transform, SoulFxArt.Mote, color, 105);
                mote.transform.localScale = Vector3.one * .9f;
                motes.Add((mote, UnityEngine.Random.value, .5f + UnityEngine.Random.value * .5f, .2f + UnityEngine.Random.value * (.25f + .05f * tier)));
            }
        }

        static Color Faded(Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);

        public void Show(bool shown)
        {
            if (gameObject.activeSelf != shown) gameObject.SetActive(shown);
            if (!shown) { hovered = false; hoverScale = 1; }
        }

        public void SetHovered(bool value) => hovered = value;

        // Picked up: it shrinks into nothing (the flight to the card takes it from here).
        public void Vanish()
        {
            if (fading >= 0) return;
            hovered = false;
            fading = 0;
            gameObject.SetActive(true);
        }

        void Update()
        {
            age += Time.deltaTime;
            hoverScale = Mathf.Lerp(hoverScale, hovered ? HoverScale : 1, 1 - Mathf.Exp(-18 * Time.unscaledDeltaTime));
            float scale = 1;
            if (fading >= 0)
            {
                fading += Time.deltaTime;
                scale = 1 - fading / FadeTime;
                if (scale <= 0) { Destroy(gameObject); return; }
            }
            // it pops up where it fell and settles
            float hop = age < Hop ? Mathf.Sin(age / Hop * Mathf.PI) * HopHeight : 0;
            float pulse = .5f + .5f * Mathf.Sin((age + seed) * (2.6f + .3f * tier));
            float settle = Mathf.Clamp01(age / Hop);
            core.transform.localPosition = new Vector3(0, .22f + hop + .05f * pulse, 0);
            core.transform.localScale = Vector3.one * (.45f + .08f * tier) * (.9f + .2f * pulse) * scale * hoverScale;
            glow.transform.localScale = new Vector3(2.2f, 1.1f, 1) * GlowSize[tier] * (.85f + .25f * pulse) * settle * scale * hoverScale;
            if (beam != null)
            {
                beam.transform.localScale = new Vector3(BeamWidth[tier] * (.85f + .3f * pulse) * scale, BeamHeight[tier] * settle * scale, 1);
                beam.color = Faded(color, (.35f + .25f * pulse) * settle);
            }
            if (rays != null)
            {
                rays.transform.localPosition = core.transform.localPosition;
                rays.transform.localRotation = Quaternion.Euler(0, 0, (age + seed) * 25f);
                rays.transform.localScale = Vector3.one * (1.2f + .4f * (tier - 4)) * (.85f + .25f * pulse) * settle * scale * hoverScale;
            }
            if (label != null)
            {
                label.enabled = BattleSettingsData.ShowLootNames; // 설정: 이름 표시 끔
                // as big on screen whatever the zoom (like the floating words), fading in as it lands
                label.transform.localScale = Vector3.one * (SoulFloatingText.Zoom * scale);
                label.alpha = settle;
            }
            foreach (var (mote, phase, speed, radius) in motes)
            {
                float t = Mathf.Repeat(age * speed + phase, 1);
                float angle = (phase * 7 + age * .8f) * Mathf.PI * 2;
                mote.transform.localPosition = new Vector3(Mathf.Cos(angle) * radius, .1f + t * (.8f + .25f * tier), 0);
                mote.color = Faded(Color.Lerp(color, Color.white, .4f), Mathf.Sin(t * Mathf.PI) * settle * scale);
            }
        }
    }

    // A flash that swells and fades (a glow, a pillar).
    public sealed class SoulLootFlash : MonoBehaviour
    {
        SpriteRenderer image;
        Color color;
        Vector3 size;
        float age, life;

        public static SoulLootFlash Spawn(Transform parent, Vector3 at, Sprite sprite, Color color, float size, float life, int order)
        {
            var renderer = SoulSprites.Renderer("Flash", parent, sprite, color, order);
            renderer.transform.position = at;
            var flash = renderer.gameObject.AddComponent<SoulLootFlash>();
            flash.image = renderer;
            flash.color = color;
            flash.size = Vector3.one * size;
            flash.life = life;
            flash.Update();
            return flash;
        }

        public void Stretch(Vector3 scale) { size = scale; Update(); }

        void Update()
        {
            age += Time.deltaTime;
            float t = Mathf.Clamp01(age / life);
            float grow = 1 - (1 - t) * (1 - t);
            transform.localScale = size.y > size.x * 2 ? new Vector3(size.x * (1 - .6f * t), size.y * (.6f + .4f * grow), 1) : size * (.4f + .8f * grow);
            image.color = new Color(color.r, color.g, color.b, color.a * (1 - t));
            if (age >= life) Destroy(gameObject);
        }
    }

    // A spark thrown out of a burst, falling back.
    public sealed class SoulLootSpark : MonoBehaviour
    {
        const float Life = .7f, Gravity = 7f;
        SpriteRenderer image;
        Vector3 velocity;
        Color color;
        float age;

        public static void Spawn(Transform parent, Vector3 at, Color color, float angle, float speed)
        {
            var renderer = SoulSprites.Renderer("Spark", parent, SoulFxArt.Spark, color, 872);
            renderer.transform.position = at;
            var spark = renderer.gameObject.AddComponent<SoulLootSpark>();
            spark.image = renderer;
            spark.color = Color.Lerp(color, Color.white, .35f);
            float jitter = .7f + .6f * UnityEngine.Random.value;
            spark.velocity = new Vector3(Mathf.Cos(angle) * speed * jitter, Mathf.Abs(Mathf.Sin(angle)) * speed * .6f + speed * .8f, 0);
        }

        void Update()
        {
            age += Time.deltaTime;
            velocity.y -= Gravity * Time.deltaTime;
            transform.position += velocity * Time.deltaTime;
            float t = Mathf.Clamp01(age / Life);
            image.color = new Color(color.r, color.g, color.b, 1 - t * t);
            if (age >= Life) Destroy(gameObject);
        }
    }

    // A find flying across the HUD: from where it lay (screen point) to a card or the bag, a glow behind it and a short
    // trail; on arrival a pop there and `arrived` (the card lights up).
    public sealed class SoulUiFlight : MonoBehaviour
    {
        const float Duration = .7f, TrailEvery = .03f, TrailLife = .3f;

        RectTransform target, rect;
        Image glow, icon;
        Vector3 from, control;
        Color color;
        float age = -1, delay, power, trailAt;
        Action arrived;
        Transform root;

        public static void Launch(Transform root, Vector3 fromScreen, RectTransform target, Sprite sprite, Color color, float power, float delay, Action arrived)
        {
            if (root == null || target == null) return;
            var go = new GameObject("Flight", typeof(RectTransform));
            go.transform.SetParent(root, false);
            go.transform.SetAsLastSibling();
            var flight = go.AddComponent<SoulUiFlight>();
            flight.root = root;
            flight.rect = (RectTransform)go.transform;
            flight.rect.sizeDelta = Vector2.zero;
            flight.target = target;
            flight.color = color;
            flight.power = power;
            flight.delay = delay;
            flight.arrived = arrived;
            flight.from = fromScreen;
            flight.glow = MakeImage("Glow", flight.rect, SoulFxArt.Glow, new Color(color.r, color.g, color.b, .9f), 110 + 70 * power);
            flight.icon = MakeImage("Icon", flight.rect, sprite, Color.white, 64);
            flight.icon.enabled = sprite != null;
            flight.rect.position = fromScreen;
            go.SetActive(true);
            flight.Hide(delay > 0);
        }

        static Image MakeImage(string name, Transform parent, Sprite sprite, Color color, float size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.preserveAspect = true;
            image.raycastTarget = false;
            ((RectTransform)go.transform).sizeDelta = new Vector2(size, size);
            return image;
        }

        void Hide(bool hidden)
        {
            glow.enabled = !hidden;
            icon.enabled = !hidden && icon.sprite != null;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (delay > 0) { delay -= dt; if (delay > 0) return; Hide(false); }
            if (target == null) { Destroy(gameObject); return; }
            if (age < 0)
            {
                age = 0;
                var to0 = target.position;
                control = from + Vector3.up * (220 + 120 * power) + (to0 - from) * .15f;
            }
            age += dt;
            float t = Mathf.Clamp01(age / Duration);
            float e = t * t * (3 - 2 * t);
            var to = target.position;
            var a = Vector3.Lerp(from, control, e);
            var b = Vector3.Lerp(control, to, e);
            rect.position = Vector3.Lerp(a, b, e);
            float scale = t < .15f ? Mathf.Lerp(.5f, 1.3f, t / .15f) : Mathf.Lerp(1.3f, .7f, (t - .15f) / .85f);
            rect.localScale = Vector3.one * scale;
            glow.rectTransform.localRotation = Quaternion.Euler(0, 0, age * 220);
            trailAt -= dt;
            if (trailAt <= 0)
            {
                trailAt = TrailEvery;
                SoulUiPop.Spawn(root, rect.position, color, 40 + 30 * power, 1.2f, TrailLife, .55f);
            }
            if (t < 1) return;
            SoulUiPop.Spawn(root, to, color, 120 + 80 * power, 2.4f, .4f, .95f);
            SoulUiPop.Spawn(root, to, Color.white, 60 + 30 * power, 1.8f, .25f, .9f);
            arrived?.Invoke();
            Destroy(gameObject);
        }
    }

    // A glow in the HUD that swells by `grow` and fades over `life`.
    public sealed class SoulUiPop : MonoBehaviour
    {
        Image image;
        Color color;
        float age, life, grow, alpha;

        public static void Spawn(Transform root, Vector3 at, Color color, float size, float grow, float life, float alpha)
        {
            var go = new GameObject("Pop", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(root, false);
            go.transform.SetAsLastSibling();
            var image = go.GetComponent<Image>();
            image.sprite = SoulFxArt.Glow;
            image.raycastTarget = false;
            ((RectTransform)go.transform).sizeDelta = new Vector2(size, size);
            go.transform.position = at;
            var pop = go.AddComponent<SoulUiPop>();
            pop.image = image;
            pop.color = color;
            pop.life = life;
            pop.grow = grow;
            pop.alpha = alpha;
            pop.Update();
        }

        void Update()
        {
            age += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(age / life);
            transform.localScale = Vector3.one * Mathf.Lerp(1, grow, 1 - (1 - t) * (1 - t));
            image.color = new Color(color.r, color.g, color.b, alpha * (1 - t));
            if (age >= life) Destroy(gameObject);
        }
    }
}
