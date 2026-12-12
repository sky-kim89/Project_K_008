using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SoulMercenaries
{
    // The village through the day (08:00–22:00, SoulClock): a cool morning, plain noon, a golden evening, a blue night.
    // - The sky: the map's pictures use Resources/SoulVillageDayTint (its colour and the darkened screen edges are
    //   globals set here); name plates and the top bar are left as they are, so they read the same at any hour.
    // - Lights from the evening on (and a little at dawn): the windows found in each building's picture (a bright pane
    //   inside a dark frame, WindowArt) lit with a soft glow around them, a pool of light at each building's foot, the
    //   gates glowing in their colour, a lantern in each walker's hand.
    // - Air: ground mist in the morning (and a little late at night), chimney smoke at breakfast and supper, fireflies
    //   at night.
    // Built by SoulVillageView as it lays the map out, ticked from its Update.
    public sealed class SoulVillageLights
    {
        // Cheat (SoulCheatWindow): a time of day in minutes shown instead of the clock's (< 0: the clock's).
        public static float Preview = -1;

        static readonly int TintId = Shader.PropertyToID("_SoulDayTint"), OnId = Shader.PropertyToID("_SoulDayOn"), VignetteId = Shader.PropertyToID("_SoulVignette");
        static Material tintMaterial, glowMaterial;
        static bool looked;

        static void Load()
        {
            if (looked) return;
            looked = true;
            tintMaterial = Resources.Load<Material>("SoulVillageDayTint");
            glowMaterial = Resources.Load<Material>("SoulFxAdditive");
        }

        static readonly Color Warm = new Color(1f, .72f, .38f), WindowGlow = new Color(1f, .78f, .42f), SoulGlow = new Color(.72f, .4f, 1f);
        static readonly Color FireFly = new Color(.82f, 1f, .45f), Smoke = new Color(.82f, .82f, .86f), Mist = new Color(.92f, .95f, 1f);

        // ── the hour ──

        // the sky's colour and how dark the edges get, through the day (minutes since midnight)
        static readonly (float at, Color tint, float edge)[] Sky =
        {
            (8 * 60, new Color(.84f, .89f, 1f), .30f),
            (9 * 60 + 20, new Color(.97f, .97f, .99f), .14f),
            (10 * 60 + 30, Color.white, .10f),
            (16 * 60, Color.white, .10f),
            (17 * 60 + 10, new Color(1f, .9f, .76f), .18f),
            (18 * 60 + 10, new Color(1f, .8f, .64f), .28f),
            (19 * 60, new Color(.78f, .66f, .84f), .40f),
            (20 * 60, new Color(.56f, .6f, .84f), .50f),
            (22 * 60, new Color(.5f, .54f, .8f), .56f),
        };

        static void SkyAt(float minutes, out Color tint, out float edge)
        {
            if (minutes <= Sky[0].at) { tint = Sky[0].tint; edge = Sky[0].edge; return; }
            for (int i = 1; i < Sky.Length; i++)
            {
                if (minutes > Sky[i].at) continue;
                float k = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Sky[i - 1].at, Sky[i].at, minutes));
                tint = Color.Lerp(Sky[i - 1].tint, Sky[i].tint, k);
                edge = Mathf.Lerp(Sky[i - 1].edge, Sky[i].edge, k);
                return;
            }
            tint = Sky[Sky.Length - 1].tint;
            edge = Sky[Sky.Length - 1].edge;
        }

        // 0 … 1: the lamps (a few still lit at 08:00, all lit by half past seven in the evening)
        static float LampsAt(float m) => m < 9 * 60 ? Mathf.Lerp(.55f, 0, Mathf.InverseLerp(8 * 60, 8 * 60 + 40, m))
            : Mathf.SmoothStep(0, 1, Mathf.InverseLerp(17 * 60 + 30, 19 * 60 + 30, m));
        static float MistAt(float m) => m < 12 * 60 ? 1 - Mathf.InverseLerp(8 * 60, 10 * 60, m) : .5f * Mathf.InverseLerp(21 * 60, 22 * 60, m);
        static float SmokeAt(float m) => m < 12 * 60 ? 1 - Mathf.InverseLerp(9 * 60, 9 * 60 + 40, m) : Mathf.InverseLerp(17 * 60, 17 * 60 + 40, m);
        static float FliesAt(float m) => Mathf.InverseLerp(19 * 60, 20 * 60, m);

        // ── the parts ──

        readonly RectTransform map;
        RectTransform mist, air;
        readonly List<BuildingLight> buildings = new List<BuildingLight>();
        readonly List<GateLight> gates = new List<GateLight>();
        readonly List<WalkerLight> walkers = new List<WalkerLight>();
        readonly List<Mote> mists = new List<Mote>(), flies = new List<Mote>();
        readonly List<Chimney> chimneys = new List<Chimney>();
        Color tint = Color.white;
        float lamps;

        public SoulVillageLights(RectTransform map)
        {
            this.map = map;
            Load();
        }

        // A picture under the sky's light.
        public void Tint(Image image)
        {
            if (image != null && tintMaterial != null) image.material = tintMaterial;
        }

        // The ground mist, laid just over the ground (under the walkers and the buildings).
        public void MistLayer()
        {
            mist = Layer("Mist");
            var size = map.sizeDelta;
            for (int i = 0; i < 8; i++)
            {
                var image = NewImage("Mist", mist, SoulTournamentFx.SoftDisc, null);
                float width = Random.Range(520f, 820f);
                image.rectTransform.sizeDelta = new Vector2(width, width * Random.Range(.3f, .42f));
                mists.Add(new Mote
                {
                    Image = image,
                    Position = new Vector2(Random.Range(0, size.x), -Random.Range(.1f, .95f) * size.y),
                    Velocity = new Vector2(Random.Range(7f, 15f) * (i % 2 == 0 ? 1 : -1), 0),
                    Phase = Random.Range(0, 10f),
                    Strength = Random.Range(.6f, 1f),
                });
            }
        }

        // Smoke and fireflies, over everything on the map.
        public void AirLayer()
        {
            air = Layer("Air");
            var size = map.sizeDelta;
            for (int i = 0; i < 18; i++)
            {
                var image = NewImage("Firefly", air, SoulTournamentFx.SoftDisc, glowMaterial);
                float d = Random.Range(10f, 16f);
                image.rectTransform.sizeDelta = new Vector2(d, d);
                flies.Add(new Mote
                {
                    Image = image,
                    Position = new Vector2(Random.Range(0, size.x), -Random.Range(0, size.y)),
                    Velocity = Random.insideUnitCircle.normalized * Random.Range(10f, 22f),
                    Phase = Random.Range(0, 10f),
                    Strength = Random.Range(.6f, 1f),
                });
            }
        }

        RectTransform Layer(string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = map.gameObject.layer;
            var rect = (RectTransform)go.transform;
            rect.SetParent(map, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            go.AddComponent<Canvas>(); // its own batch: the motes move every frame without rebuilding the map's
            return rect;
        }

        static Image NewImage(string name, Transform parent, Sprite sprite, Material material)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.layer = parent.gameObject.layer;
            var image = go.GetComponent<Image>();
            image.rectTransform.SetParent(parent, false);
            image.rectTransform.anchorMin = image.rectTransform.anchorMax = new Vector2(0, 1);
            image.rectTransform.pivot = new Vector2(.5f, .5f);
            image.sprite = sprite;
            image.material = material;
            image.raycastTarget = false;
            image.color = Color.clear;
            image.enabled = false;
            return image;
        }

        // An image's colour, set (and shown) only when it changes: the canvas rebuilds nothing at a steady hour.
        static void Show(Image image, Color colour)
        {
            bool on = colour.a > .004f;
            if (image.enabled != on) image.enabled = on;
            if (on && image.color != colour) image.color = colour;
        }

        static Color Alpha(Color colour, float alpha) => new Color(colour.r, colour.g, colour.b, alpha);

        // ── buildings: lit windows, a pool of light at the door ──

        sealed class BuildingLight
        {
            public SoulBuildingKind Kind;
            public RectTransform Holder;
            public Image Picture, Panes, Pool, Soul;
            public Sprite Shown;
            public readonly List<Image> Halos = new List<Image>();
            public float Seed;
        }

        // the windows of these are not windows (notes on the board, flowers by the stone …)
        static bool Windowless(SoulBuildingKind kind) => kind == SoulBuildingKind.Board || kind == SoulBuildingKind.FlagStand
            || kind == SoulBuildingKind.SoulAltar || kind == SoulBuildingKind.Memorial;

        // Right after its picture is made (the plate comes after: it stays over the light).
        public void AddBuilding(SoulBuildingKind kind, RectTransform holder, Image picture)
        {
            Tint(picture);
            var light = new BuildingLight { Kind = kind, Holder = holder, Picture = picture, Seed = Random.Range(0, 100f) };
            // the pool on the ground, behind the picture
            light.Pool = NewImage("LightPool", holder, SoulTournamentFx.SoftDisc, glowMaterial);
            light.Pool.transform.SetSiblingIndex(picture.transform.GetSiblingIndex());
            float width = Mathf.Clamp(holder.sizeDelta.x * .95f, 170, 320);
            var pool = light.Pool.rectTransform;
            pool.anchorMin = pool.anchorMax = new Vector2(.5f, 0);
            pool.sizeDelta = new Vector2(width, width * .42f);
            pool.anchoredPosition = new Vector2(0, 4);
            if (kind == SoulBuildingKind.SoulAltar)
            {
                // the altar's crystal: the soul's light, not a lamp's
                light.Soul = NewImage("SoulGlow", holder, SoulTournamentFx.SoftDisc, glowMaterial);
                var soul = light.Soul.rectTransform;
                soul.anchorMin = soul.anchorMax = new Vector2(.5f, .55f);
                soul.sizeDelta = Vector2.one * holder.sizeDelta.x * .9f;
            }
            if (!Windowless(kind))
            {
                light.Panes = NewImage("Windows", holder, null, null);
                var panes = light.Panes.rectTransform;
                panes.anchorMin = Vector2.zero;
                panes.anchorMax = Vector2.one;
                panes.offsetMin = panes.offsetMax = Vector2.zero;
            }
            buildings.Add(light);
        }

        // Its picture changed (built, upgraded): the windows found again.
        void Rebuild(BuildingLight light)
        {
            light.Shown = light.Picture.sprite;
            foreach (var halo in light.Halos) Object.Destroy(halo.gameObject);
            light.Halos.Clear();
            if (light.Panes == null) return;
            var art = light.Shown != null ? WindowArt.Of(light.Shown) : null;
            light.Panes.sprite = art?.Panes;
            if (art == null || art.Panes == null) return;
            var size = light.Holder.sizeDelta;
            var unit = new Vector2(size.x / light.Shown.rect.width, size.y / light.Shown.rect.height); // map units an art pixel
            foreach (var window in art.Windows)
            {
                var halo = NewImage("WindowGlow", light.Holder, SoulTournamentFx.SoftDisc, glowMaterial);
                halo.transform.SetSiblingIndex(light.Panes.transform.GetSiblingIndex() + 1);
                halo.rectTransform.anchorMin = halo.rectTransform.anchorMax = Vector2.zero;
                halo.rectTransform.anchoredPosition = Vector2.Scale(window.center, unit);
                halo.rectTransform.sizeDelta = Vector2.one * Mathf.Max(window.width * unit.x, window.height * unit.y) * 4.2f;
                light.Halos.Add(halo);
            }
        }

        // ── gates: a glow in their colour while open ──

        sealed class GateLight
        {
            public Image Frame, Glow;
            public Color Colour;
        }

        // Right after its pictures are made. The swirl keeps its own light (it is magic); the stone frame is lit by the sky.
        public void AddGate(RectTransform holder, Image frame, Color colour)
        {
            Tint(frame);
            var glow = NewImage("GateGlow", holder, SoulTournamentFx.SoftDisc, glowMaterial);
            glow.transform.SetAsFirstSibling();
            glow.rectTransform.anchorMin = glow.rectTransform.anchorMax = new Vector2(.5f, .5f);
            glow.rectTransform.sizeDelta = holder.sizeDelta * 2.1f;
            gates.Add(new GateLight { Frame = frame, Glow = glow, Colour = colour });
        }

        // ── walkers: a lantern ──

        sealed class WalkerLight
        {
            public SoulVillageWalker Walker;
            public Image Lantern, Glow;
            public float Seed;
        }

        public void AddWalker(SoulVillageWalker walker)
        {
            var image = walker.GetComponent<Image>();
            Tint(image);
            var light = new WalkerLight { Walker = walker, Seed = Random.Range(0, 100f) };
            // at the hand's height, on the side it faces (the walker is mirrored to face left)
            light.Glow = NewImage("LanternGlow", walker.transform, SoulTournamentFx.SoftDisc, glowMaterial);
            Pin(light.Glow.rectTransform, new Vector2(26, 34), new Vector2(150, 150));
            light.Lantern = NewImage("Lantern", walker.transform, LanternSprite, null);
            Pin(light.Lantern.rectTransform, new Vector2(30, 32), new Vector2(15, 21));
            walkers.Add(light);
        }

        // At the walker's feet (its pivot), offset by `at`.
        static void Pin(RectTransform rect, Vector2 at, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .1f);
            rect.anchoredPosition = at;
            rect.sizeDelta = size;
        }

        static Sprite lantern;

        // A small pixel lantern: dark frame, warm glass, bright flame.
        static Sprite LanternSprite
        {
            get
            {
                if (lantern != null) return lantern;
                string[] rows = { "..#..", ".###.", "#ooo#", "#oyo#", "#oyo#", "#ooo#", ".###." };
                int w = rows[0].Length, h = rows.Length;
                var texture = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "SoulVillageLantern" };
                var pixels = new Color32[w * h];
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        char c = rows[h - 1 - y][x];
                        pixels[y * w + x] = c == '#' ? new Color32(48, 34, 28, 255) : c == 'o' ? new Color32(255, 186, 78, 255) : c == 'y' ? new Color32(255, 244, 180, 255) : new Color32(0, 0, 0, 0);
                    }
                texture.SetPixels32(pixels);
                texture.Apply();
                return lantern = Sprite.Create(texture, new Rect(0, 0, w, h), new Vector2(.5f, .5f), 100);
            }
        }

        // ── smoke ──

        sealed class Chimney
        {
            public RectTransform Holder;
            public Image Picture;
            public Vector2 Top; // in the holder, from its top-left (0 … 1)
            public readonly List<Mote> Puffs = new List<Mote>();
            public float Next;
        }

        // The alchemy workshop's chimney (where its picture has it, every level).
        public void AddChimney(RectTransform holder, Image picture, Vector2 top)
        {
            if (air == null) return;
            var chimney = new Chimney { Holder = holder, Picture = picture, Top = top };
            for (int i = 0; i < 12; i++) chimney.Puffs.Add(new Mote { Image = NewImage("Smoke", air, SoulTournamentFx.SoftDisc, null), Life = -1 });
            chimneys.Add(chimney);
        }

        sealed class Mote
        {
            public Image Image;
            public Vector2 Position, Velocity;
            public float Phase, Strength, Age, Life;
        }

        // ── each frame ──

        // `minutes`: the time of day (SoulClock.TimeOfDay).
        public void Tick(float minutes)
        {
            float m = Preview >= 0 ? Preview : minutes;
            SkyAt(m, out tint, out float edge);
            // a global colour reaches the shader as given: in linear rendering it is made linear here (the keys are picked in gamma)
            Shader.SetGlobalColor(TintId, QualitySettings.activeColorSpace == ColorSpace.Linear ? tint.linear : tint);
            Shader.SetGlobalFloat(VignetteId, edge);
            Shader.SetGlobalFloat(OnId, 1);
            lamps = LampsAt(m);
            float time = Time.unscaledTime, dt = Mathf.Min(Time.unscaledDeltaTime, .1f);

            foreach (var light in buildings)
            {
                if (light.Picture.sprite != light.Shown) Rebuild(light);
                bool built = light.Shown != null && light.Picture.color.a > 0;
                float flicker = .9f + .1f * Mathf.PerlinNoise(light.Seed, time * 1.3f);
                float on = built ? lamps * flicker : 0;
                var poolColour = light.Kind == SoulBuildingKind.SoulAltar ? SoulGlow : Warm;
                Show(light.Pool, Alpha(poolColour, .5f * on));
                if (light.Soul != null) Show(light.Soul, Alpha(SoulGlow, built ? .25f + .35f * lamps : 0));
                if (light.Panes != null) Show(light.Panes, Alpha(Color.white, light.Panes.sprite != null ? on : 0)); // no window found: nothing (a sprite-less image is a white box)
                foreach (var halo in light.Halos) Show(halo, Alpha(WindowGlow, .55f * on));
            }

            foreach (var gate in gates)
            {
                bool open = gate.Frame.color.maxColorComponent > .8f;
                float pulse = .85f + .15f * Mathf.Sin(time * 2.2f);
                Show(gate.Glow, Alpha(gate.Colour, open ? (.12f + .45f * lamps) * pulse : 0));
            }

            for (int i = walkers.Count - 1; i >= 0; i--)
            {
                var light = walkers[i];
                if (light.Walker == null) { walkers.RemoveAt(i); continue; }
                float flicker = .85f + .15f * Mathf.PerlinNoise(light.Seed, time * 3f);
                Show(light.Lantern, Alpha(Color.white, Mathf.Clamp01(lamps * 1.6f)));
                Show(light.Glow, Alpha(Warm, .5f * lamps * flicker));
            }

            var size = map.sizeDelta;
            float mistLevel = MistAt(m);
            foreach (var mote in mists)
            {
                mote.Position += mote.Velocity * dt;
                float half = mote.Image.rectTransform.sizeDelta.x * .5f;
                if (mote.Position.x > size.x + half) mote.Position.x = -half;
                if (mote.Position.x < -half) mote.Position.x = size.x + half;
                mote.Image.rectTransform.anchoredPosition = mote.Position + new Vector2(0, Mathf.Sin(time * .3f + mote.Phase) * 12);
                // the mist takes the sky's colour (it is drawn without the sky material)
                Show(mote.Image, Alpha(Mist * tint, .2f * mistLevel * mote.Strength));
            }

            float smoke = SmokeAt(m);
            foreach (var chimney in chimneys)
            {
                bool there = chimney.Holder.gameObject.activeInHierarchy && chimney.Picture.sprite != null;
                var holderSize = chimney.Holder.sizeDelta;
                var from = chimney.Holder.anchoredPosition + new Vector2(chimney.Top.x * holderSize.x, -chimney.Top.y * holderSize.y);
                chimney.Next -= dt;
                if (there && smoke > .05f && chimney.Next <= 0)
                {
                    chimney.Next = Random.Range(.35f, .55f);
                    var puff = chimney.Puffs.Find(p => p.Life < 0 || p.Age >= p.Life);
                    if (puff != null)
                    {
                        puff.Position = from + new Vector2(Random.Range(-3f, 3f), 0);
                        puff.Velocity = new Vector2(Random.Range(4f, 9f), Random.Range(20f, 28f));
                        puff.Age = 0;
                        puff.Life = Random.Range(3.2f, 4.2f);
                        puff.Phase = Random.Range(0, 10f);
                    }
                }
                foreach (var puff in chimney.Puffs)
                {
                    if (puff.Life < 0 || puff.Age >= puff.Life) { Show(puff.Image, Color.clear); continue; }
                    puff.Age += dt;
                    float k = puff.Age / puff.Life;
                    puff.Position += puff.Velocity * dt;
                    puff.Image.rectTransform.anchoredPosition = puff.Position + new Vector2(Mathf.Sin(puff.Age * 1.6f + puff.Phase) * 5 * k, 0);
                    puff.Image.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(16, 52, k);
                    float alpha = .42f * smoke * Mathf.Clamp01(k * 6) * (1 - k);
                    Show(puff.Image, Alpha(Smoke * tint, alpha));
                }
            }

            float fliesLevel = FliesAt(m);
            foreach (var fly in flies)
            {
                if (fliesLevel <= 0) { Show(fly.Image, Color.clear); continue; }
                float turn = (Mathf.PerlinNoise(fly.Phase, time * .4f) - .5f) * 3f * dt;
                fly.Velocity = (Vector2)(Quaternion.Euler(0, 0, turn * Mathf.Rad2Deg) * fly.Velocity);
                fly.Position += fly.Velocity * dt;
                if (fly.Position.x < 0) fly.Position.x += size.x;
                if (fly.Position.x > size.x) fly.Position.x -= size.x;
                if (fly.Position.y > 0) fly.Position.y -= size.y;
                if (fly.Position.y < -size.y) fly.Position.y += size.y;
                fly.Image.rectTransform.anchoredPosition = fly.Position;
                float blink = Mathf.Pow(.5f + .5f * Mathf.Sin(time * (1.4f + fly.Strength) + fly.Phase * 3), 2);
                Show(fly.Image, Alpha(FireFly, fliesLevel * fly.Strength * blink));
            }
        }

        // ── windows found in a picture ──

        // A window: a small bright, pale pane closed all round by a dark frame (the village art draws every window so).
        // Found once per picture; its panes are drawn again in lamp light over the picture (Panes), the glows go on
        // their centres (Windows, in art pixels from the bottom-left).
        sealed class WindowArt
        {
            public Sprite Panes;
            public readonly List<Rect> Windows = new List<Rect>();

            static readonly Dictionary<Sprite, WindowArt> found = new Dictionary<Sprite, WindowArt>();

            public static WindowArt Of(Sprite sprite)
            {
                if (found.TryGetValue(sprite, out var art)) return art;
                art = new WindowArt();
                try { art.Find(sprite); }
                catch (System.Exception error) { Debug.LogWarning($"[VillageLights] windows of {sprite.name}: {error.Message}"); }
                return found[sprite] = art;
            }

            static float Luma(Color32 c) => .299f * c.r + .587f * c.g + .114f * c.b;
            static bool Opaque(Color32 c) => c.a > 200;
            static bool Dark(Color32 c) => c.a > 200 && Luma(c) < 70;

            void Find(Sprite sprite)
            {
                var pixels = Pixels(sprite, out int w, out int h);
                if (pixels == null) return;
                var seen = new bool[w * h];
                var lit = new Color32[w * h];
                var stack = new Stack<int>();
                var part = new List<int>();
                bool any = false;
                for (int start = 0; start < pixels.Length; start++)
                {
                    if (seen[start] || !Opaque(pixels[start]) || Dark(pixels[start])) continue;
                    part.Clear();
                    stack.Push(start);
                    seen[start] = true;
                    bool open = false;
                    while (stack.Count > 0)
                    {
                        int at = stack.Pop();
                        part.Add(at);
                        int x = at % w, y = at / w;
                        for (int n = 0; n < 4; n++)
                        {
                            int nx = x + (n == 0 ? 1 : n == 1 ? -1 : 0), ny = y + (n == 2 ? 1 : n == 3 ? -1 : 0);
                            if (nx < 0 || ny < 0 || nx >= w || ny >= h) { open = true; continue; }
                            int next = ny * w + nx;
                            if (!Opaque(pixels[next])) { open = true; continue; }
                            if (seen[next] || Dark(pixels[next])) continue;
                            seen[next] = true;
                            stack.Push(next);
                        }
                    }
                    if (open || part.Count < 4 || part.Count > 50) continue;
                    int minX = w, minY = h, maxX = 0, maxY = 0;
                    float luma = 0, saturation = 0;
                    int bright = 0;
                    foreach (int at in part)
                    {
                        int x = at % w, y = at / w;
                        minX = Mathf.Min(minX, x); maxX = Mathf.Max(maxX, x);
                        minY = Mathf.Min(minY, y); maxY = Mathf.Max(maxY, y);
                        var c = pixels[at];
                        float l = Luma(c);
                        luma += l;
                        if (l >= 200) bright++;
                        int high = Mathf.Max(c.r, Mathf.Max(c.g, c.b)), low = Mathf.Min(c.r, Mathf.Min(c.g, c.b));
                        saturation += (high - low) / (float)Mathf.Max(1, high);
                    }
                    int width = maxX - minX + 1, height = maxY - minY + 1;
                    if (width < 2 || height < 2 || width > 8 || height > 9) continue;
                    if (luma / part.Count < 185 || bright < part.Count * .5f || saturation / part.Count > .5f) continue;
                    any = true;
                    Windows.Add(new Rect(minX, minY, width, height));
                    foreach (int at in part)
                        lit[at] = Luma(pixels[at]) >= 230 ? new Color32(255, 242, 196, 255) : new Color32(255, 214, 132, 255);
                }
                if (!any) return;
                var texture = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = sprite.name + "_windows" };
                texture.SetPixels32(lit);
                texture.Apply();
                Panes = Sprite.Create(texture, new Rect(0, 0, w, h), new Vector2(.5f, .5f), sprite.pixelsPerUnit);
            }

            // The picture's pixels (row 0 at the bottom). The village art is not readable from scripts: copied through
            // the GPU.
            static Color32[] Pixels(Sprite sprite, out int w, out int h)
            {
                var r = sprite.rect;
                w = Mathf.RoundToInt(r.width);
                h = Mathf.RoundToInt(r.height);
                var texture = sprite.texture;
                if (texture == null || w <= 0 || h <= 0) return null;
                if (texture.isReadable)
                {
                    var colours = texture.GetPixels(Mathf.RoundToInt(r.x), Mathf.RoundToInt(r.y), w, h);
                    var result = new Color32[colours.Length];
                    for (int i = 0; i < colours.Length; i++) result[i] = colours[i];
                    return result;
                }
                if (!SystemInfo.supportsRenderTextures || SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return null;
                var target = RenderTexture.GetTemporary(texture.width, texture.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                var before = RenderTexture.active;
                Graphics.Blit(texture, target);
                RenderTexture.active = target;
                var copy = new Texture2D(w, h, TextureFormat.RGBA32, false, false);
                copy.ReadPixels(new Rect(r.x, r.y, w, h), 0, 0, false);
                copy.Apply(false);
                RenderTexture.active = before;
                RenderTexture.ReleaseTemporary(target);
                var read = copy.GetPixels32();
                Object.Destroy(copy);
                return read;
            }
        }
    }
}
