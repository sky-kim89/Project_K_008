using System;
using TMPro;
using UnityEngine;

namespace SoulMercenaries
{
    // Small procedural pixel sprites for the dungeon view (walls, markers, bars). 16 PPU like PixelHeroes.
    public static class SoulSprites
    {
        static Sprite pixel, disc, ring, diamond;
        static readonly Sprite[] rocks = new Sprite[4];

        static Sprite lava, door, chest, chestOpen;
        static readonly System.Collections.Generic.Dictionary<int, Sprite> floorGrounds = new System.Collections.Generic.Dictionary<int, Sprite>();
        static readonly System.Collections.Generic.Dictionary<int, Sprite[]> floorWalls = new System.Collections.Generic.Dictionary<int, Sprite[]>();
        static readonly System.Collections.Generic.Dictionary<int, Sprite[]> floorGroundVariants = new System.Collections.Generic.Dictionary<int, Sprite[]>();
        static readonly System.Collections.Generic.Dictionary<int, Sprite[]> floorDecorations = new System.Collections.Generic.Dictionary<int, Sprite[]>();

        // Texture references and pixel density live in Resources/SoulFloorArt.
        public static Sprite FloorGround(int floor)
        {
            if (floorGrounds.TryGetValue(floor, out var sprite)) return sprite;
            var art = SoulFloorArt.For(floor);
            var texture = art?.Ground;
            if (texture != null) texture.wrapMode = TextureWrapMode.Repeat;
            sprite = texture != null ? Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, .5f), art.GroundPixelsPerUnit, 0, SpriteMeshType.FullRect) : null;
            return floorGrounds[floor] = sprite;
        }

        public static Sprite[] FloorGroundVariants(int floor)
        {
            if (floorGroundVariants.TryGetValue(floor, out var sprites)) return sprites;
            var art = SoulFloorArt.For(floor);
            var loaded = new System.Collections.Generic.List<Sprite>();
            if (art?.GroundVariants != null)
                foreach (var texture in art.GroundVariants)
                    if (texture != null)
                        loaded.Add(Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, .5f), art.GroundPixelsPerUnit, 0, SpriteMeshType.FullRect));
            return floorGroundVariants[floor] = loaded.ToArray();
        }

        public static Sprite[] FloorDecorations(int floor)
        {
            if (floorDecorations.TryGetValue(floor, out var sprites)) return sprites;
            var art = SoulFloorArt.For(floor);
            var texture = art?.Decorations;
            sprites = Array.Empty<Sprite>();
            if (texture != null && art.DecorationTileSize > 0)
            {
                int size = art.DecorationTileSize, columns = texture.width / size;
                sprites = new Sprite[columns * (texture.height / size)];
                for (int i = 0; i < sprites.Length; i++)
                    sprites[i] = Sprite.Create(texture, new Rect(i % columns * size, texture.height - (i / columns + 1) * size, size, size), new Vector2(.5f, .5f), art.GroundPixelsPerUnit, 0, SpriteMeshType.FullRect);
            }
            return floorDecorations[floor] = sprites;
        }

        // ── 8-direction walls (47-tile blob autotile) ──
        // A wall cell's look comes from which of its 8 neighbours are rock too (bits: N 1, NE 2, E 4, SE 8, S 16,
        // SW 32, W 64, NW 128). A corner only counts when both sides next to it are rock, which leaves 47 shapes.
        // Each atlas (top row first) holds the 47 in ascending
        // mask order, then again for each further variant.
        public const int WallN = 1, WallNE = 2, WallE = 4, WallSE = 8, WallS = 16, WallSW = 32, WallW = 64, WallNW = 128, WallShapes = 47;
        static int[] blobIndex;

        public static int ReduceWallMask(int mask)
        {
            int reduced = mask & (WallN | WallE | WallS | WallW);
            if ((mask & WallN) != 0 && (mask & WallE) != 0) reduced |= mask & WallNE;
            if ((mask & WallS) != 0 && (mask & WallE) != 0) reduced |= mask & WallSE;
            if ((mask & WallS) != 0 && (mask & WallW) != 0) reduced |= mask & WallSW;
            if ((mask & WallN) != 0 && (mask & WallW) != 0) reduced |= mask & WallNW;
            return reduced;
        }

        static int BlobIndex(int mask)
        {
            if (blobIndex == null)
            {
                var shapes = new System.Collections.Generic.SortedSet<int>();
                for (int m = 0; m < 256; m++) shapes.Add(ReduceWallMask(m));
                var order = new System.Collections.Generic.List<int>(shapes);
                blobIndex = new int[256];
                for (int m = 0; m < 256; m++) blobIndex[m] = order.IndexOf(ReduceWallMask(m));
            }
            return blobIndex[mask & 255];
        }

        // The floor's wall piece for this neighbour mask; null when the floor has no wall art.
        public static Sprite FloorWall(int floor, int mask, int variant)
        {
            if (!floorWalls.TryGetValue(floor, out var sprites))
            {
                var art = SoulFloorArt.For(floor);
                var texture = art?.Walls;
                sprites = null;
                if (texture != null)
                {
                    int size = art.WallTileSize;
                    int columns = texture.width / size, count = columns * (texture.height / size);
                    count -= count % WallShapes;
                    sprites = new Sprite[count];
                    for (int i = 0; i < count; i++)
                        sprites[i] = Sprite.Create(texture, new Rect(i % columns * size, texture.height - (i / columns + 1) * size, size, size), new Vector2(.5f, .5f), size, 0, SpriteMeshType.FullRect);
                }
                floorWalls[floor] = sprites;
            }
            if (sprites == null || sprites.Length == 0) return null;
            int variants = sprites.Length / WallShapes;
            return sprites[BlobIndex(mask) + WallShapes * (Mathf.Abs(variant) % variants)];
        }
        static readonly System.Collections.Generic.Dictionary<int, Sprite> cones = new System.Collections.Generic.Dictionary<int, Sprite>();

        // Wedge of `angle` degrees pointing +x, radius 1 unit, pivot at the apex (telegraphed cone attacks).
        public static Sprite Cone(float angle)
        {
            int key = Mathf.Clamp(Mathf.RoundToInt(angle), 1, 360);
            if (cones.TryGetValue(key, out var sprite) && sprite != null) return sprite;
            const int size = 128;
            float half = key / 2f;
            sprite = Make(size, size, (x, y) =>
            {
                float dx = x + .5f - size / 2f, dy = y + .5f - size / 2f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                if (d > size / 2f) return Color.clear;
                return Mathf.Abs(Mathf.Atan2(dy, dx) * Mathf.Rad2Deg) <= half ? Color.white : Color.clear;
            }, new Vector2(.5f, .5f), size / 2f);
            cones[key] = sprite;
            return sprite;
        }

        // Treasure chest dropped by a boss: wooden box, gold bands and lock; the open one shows a dark inside.
        public static Sprite Chest => chest != null ? chest : chest = MakeChest(false);
        static readonly System.Collections.Generic.Dictionary<SoulObjectKind, Sprite> objects = new System.Collections.Generic.Dictionary<SoulObjectKind, Sprite>();
        static Sprite trap, trapSprung;

        // Usable dungeon objects, 16 px, pivot near the bottom so they sort with units.
        public static Sprite Object(SoulObjectKind kind)
        {
            if (objects.TryGetValue(kind, out var sprite) && sprite != null) return sprite;
            Color stone = new Color(.42f, .41f, .44f), dark = new Color(.16f, .15f, .17f);
            Func<int, int, Color> paint;
            switch (kind)
            {
                case SoulObjectKind.Spring: // stone rim, blue water, a sparkle
                    paint = (x, y) =>
                    {
                        float dx = x - 7.5f, dy = (y - 5f) * 1.6f, d = Mathf.Sqrt(dx * dx + dy * dy);
                        if (d > 7.5f) return Color.clear;
                        if (d > 5.8f) return stone;
                        return x == 5 && y == 6 ? Color.white : Color.Lerp(new Color(.35f, .75f, 1f), new Color(.1f, .35f, .8f), d / 6f);
                    };
                    break;
                case SoulObjectKind.Campfire: // two logs, a flame
                    paint = (x, y) =>
                    {
                        if (y <= 3 && Mathf.Abs((x - 7.5f) - (y - 1.5f) * 2) < 1.6f) return new Color(.45f, .27f, .12f);
                        if (y <= 3 && Mathf.Abs((x - 7.5f) + (y - 1.5f) * 2) < 1.6f) return new Color(.38f, .22f, .1f);
                        float w = (13 - y) * .45f;
                        if (y >= 3 && y <= 13 && Mathf.Abs(x - 7.5f) < w) return y < 7 || Mathf.Abs(x - 7.5f) < w * .5f ? new Color(1f, .85f, .3f) : new Color(1f, .45f, .1f);
                        return Color.clear;
                    };
                    break;
                case SoulObjectKind.Blessing: // pedestal, golden diamond
                    paint = (x, y) =>
                    {
                        if (y <= 4 && x >= 4 && x <= 11) return y == 4 ? stone * 1.2f : stone;
                        float d = Mathf.Abs(x - 7.5f) + Mathf.Abs(y - 10f);
                        return d <= 5 ? Color.Lerp(Color.white, new Color(1f, .78f, .25f), d / 5f) : Color.clear;
                    };
                    break;
                case SoulObjectKind.Altar: // dark stone block, violet glow
                    paint = (x, y) =>
                    {
                        if (y <= 7 && x >= 2 && x <= 13) return y == 7 ? new Color(.75f, .45f, 1f) : x == 2 || x == 13 ? dark : new Color(.27f, .22f, .32f);
                        float d = Mathf.Abs(x - 7.5f) * .8f + Mathf.Abs(y - 11f);
                        return d < 4 ? new Color(.8f, .5f, 1f, 1 - d / 4f) : Color.clear;
                    };
                    break;
                case SoulObjectKind.Warp: // swirling cyan ring
                    paint = (x, y) =>
                    {
                        float dx = x - 7.5f, dy = (y - 6f) * 1.5f, d = Mathf.Sqrt(dx * dx + dy * dy);
                        if (d > 7.5f) return Color.clear;
                        float swirl = Mathf.Sin(Mathf.Atan2(dy, dx) * 3 + d * 1.3f);
                        return d > 5.5f ? new Color(.2f, .9f, 1f) : swirl > .3f ? new Color(.5f, 1f, 1f, .9f) : new Color(.05f, .2f, .35f, .9f);
                    };
                    break;
                case SoulObjectKind.Watchtower: // wooden tower
                    paint = (x, y) =>
                    {
                        if (y >= 11 && y <= 13 && x >= 3 && x <= 12) return new Color(.55f, .36f, .18f);
                        if (y == 14 && x >= 5 && x <= 10) return new Color(.8f, .2f, .15f);
                        if (y < 11 && (x == 4 || x == 11 || (x + y) % 5 == 0 && x > 4 && x < 11)) return new Color(.45f, .28f, .13f);
                        return Color.clear;
                    };
                    break;
                case SoulObjectKind.Suspicious: // a chest with a crooked lid and a red eye in the keyhole
                    paint = (x, y) =>
                    {
                        if (x < 1 || x > 14 || y < 1 || y > 12) return Color.clear;
                        if (x == 1 || x == 14 || y == 1 || y == 12 || y == 8) return new Color(.18f, .1f, .2f);
                        if ((x == 7 || x == 8) && y == 7) return new Color(1f, .2f, .2f);
                        return y > 8 ? new Color(.45f, .28f, .42f) : new Color(.38f, .22f, .34f);
                    };
                    break;
                case SoulObjectKind.Escape: // a violet gate on a stone step: the way home
                    paint = (x, y) =>
                    {
                        if (y <= 1 && x >= 1 && x <= 14) return stone;
                        float dx = x - 7.5f, dy = (y - 8f) * .85f, d = Mathf.Sqrt(dx * dx + dy * dy);
                        if (d > 7f || y < 2) return Color.clear;
                        if (d > 5.6f) return new Color(.55f, .45f, .75f);
                        float swirl = Mathf.Sin(Mathf.Atan2(dy, dx) * 2 - d * 1.1f);
                        return swirl > .2f ? new Color(.85f, .7f, 1f, .95f) : new Color(.25f, .12f, .45f, .95f);
                    };
                    break;
                default: // fortune idol: golden head on a stone base
                    paint = (x, y) =>
                    {
                        if (y <= 3 && x >= 4 && x <= 11) return stone;
                        if (y >= 4 && y <= 8 && x >= 6 && x <= 9) return new Color(.85f, .65f, .2f);
                        float dx = x - 7.5f, dy = y - 11.5f;
                        return dx * dx + dy * dy <= 10 ? (x == 6 && y == 12 ? dark : new Color(1f, .8f, .3f)) : Color.clear;
                    };
                    break;
            }
            sprite = Make(16, 16, paint, new Vector2(.5f, .25f), 16);
            objects[kind] = sprite;
            return sprite;
        }

        // A floor trap: grey spikes on a plate; a sprung one stained red.
        public static Sprite Trap(bool sprung)
        {
            if (sprung ? trapSprung != null : trap != null) return sprung ? trapSprung : trap;
            var made = Make(16, 16, (x, y) =>
            {
                if (y < 3 || y > 12 || x < 2 || x > 13) return Color.clear;
                bool spike = (x % 4 == 1 || x % 4 == 2) && (y % 4 == 1 || y % 4 == 2);
                return spike ? (sprung ? new Color(.7f, .15f, .12f) : new Color(.75f, .75f, .78f)) : new Color(.2f, .19f, .21f, .8f);
            }, new Vector2(.5f, .5f), 16);
            if (sprung) trapSprung = made; else trap = made;
            return made;
        }
        public static Sprite ChestOpen => chestOpen != null ? chestOpen : chestOpen = MakeChest(true);

        static Sprite MakeChest(bool open) => Make(16, 16, (x, y) =>
        {
            if (x < 1 || x > 14 || y < 1 || y > (open ? 13 : 12)) return y == 0 && x > 1 && x < 14 ? new Color(0, 0, 0, .35f) : Color.clear;
            bool edge = x == 1 || x == 14 || y == 1 || y == (open ? 13 : 12);
            if (edge) return new Color(.2f, .12f, .06f);
            if (open && y >= 9) return y == 9 ? new Color(.95f, .78f, .3f) : new Color(.12f, .08f, .05f);
            if (!open && y == 8) return new Color(.2f, .12f, .06f);
            if (x == 4 || x == 11) return new Color(.95f, .78f, .3f);
            if (!open && (x == 7 || x == 8) && (y == 7 || y == 8 || y == 9)) return new Color(1f, .9f, .45f);
            return y > 8 ? new Color(.62f, .38f, .18f) : new Color(.5f, .3f, .14f);
        }, new Vector2(.5f, .3f), 16);

        // Molten tile: dark crust with glowing cracks (walk ✗, sight ✓).
        public static Sprite Lava => lava != null ? lava : lava = Make(16, 16, (x, y) =>
        {
            float wave = Mathf.Sin(x * .9f + y * .45f) + Mathf.Sin(y * 1.3f - x * .35f);
            if (wave > 1.2f) return new Color(1f, .85f, .35f);
            if (wave > .5f) return new Color(.95f, .45f, .12f);
            return new Color(.45f, .12f, .06f);
        }, new Vector2(.5f, .5f), 16);

        // Found hidden door: a wooden door set in the rock (walk ✓, sight ✗).
        public static Sprite Door => door != null ? door : door = Make(16, 16, (x, y) =>
        {
            if (x < 2 || x > 13 || y > 14) return new Color(.3f, .29f, .28f);
            if (x == 2 || x == 13 || y == 14) return new Color(.18f, .12f, .08f);
            if (x == 10 && y == 7) return new Color(1f, .85f, .4f);
            return (x % 4 == 0) ? new Color(.35f, .22f, .12f) : new Color(.52f, .34f, .18f);
        }, new Vector2(.5f, .5f), 16);

        public static Sprite Pixel => pixel != null ? pixel : pixel = Make(1, 1, (x, y) => Color.white, new Vector2(.5f, .5f), 1);
        public static Sprite Disc => disc != null ? disc : disc = Make(32, 32, (x, y) => Circle(x, y, 32, 0, 1), new Vector2(.5f, .5f), 32);
        public static Sprite Ring => ring != null ? ring : ring = Make(32, 32, (x, y) => Circle(x, y, 32, 3, 1), new Vector2(.5f, .5f), 32);
        static readonly System.Collections.Generic.Dictionary<int, Sprite> annuli = new System.Collections.Generic.Dictionary<int, Sprite>();
        const int AnnulusSteps = 64;

        public static Sprite Annulus(float inner)
        {
            // in steps of one pixel of its 64-pixel radius: a ring's inside is never finer than that, and the cache (kept
            // for good) stays at 65 sprites at most instead of one for every thousandth a boss's ring might come to
            int key = Mathf.RoundToInt(Mathf.Clamp01(inner) * AnnulusSteps);
            if (!annuli.TryGetValue(key, out var sprite))
            {
                sprite = Make(128, 128, (x, y) => {
                    float radius = new Vector2(x - 63.5f, y - 63.5f).magnitude / 63.5f;
                    return radius <= 1 && radius >= key / (float)AnnulusSteps ? Color.white : Color.clear;
                }, new Vector2(.5f, .5f), 128);
                annuli[key] = sprite;
            }
            return sprite;
        }
        public static Sprite Diamond => diamond != null ? diamond : diamond = Make(16, 16, (x, y) =>
        {
            float d = Mathf.Abs(x - 7.5f) + Mathf.Abs(y - 7.5f);
            if (d > 7.5f) return Color.clear;
            return d > 6f ? new Color(.45f, .3f, .05f) : Color.Lerp(Color.white, new Color(1, .8f, .25f), d / 6f);
        }, new Vector2(.5f, .5f), 16);

        // A boulder filling one map cell, shaded from the top-left with a dark outline.
        public static Sprite Rock(int variant)
        {
            variant = Mathf.Abs(variant) % rocks.Length;
            if (rocks[variant] != null) return rocks[variant];
            var seed = new System.Random(variant * 7919 + 17);
            float rx = 7.2f + (float)seed.NextDouble() * .7f, ry = 6.6f + (float)seed.NextDouble() * .9f;
            var noise = new float[16 * 16];
            for (int i = 0; i < noise.Length; i++) noise[i] = (float)seed.NextDouble();
            Color light = new Color(.62f, .60f, .56f), mid = new Color(.44f, .42f, .40f), dark = new Color(.25f, .24f, .24f);
            rocks[variant] = Make(16, 16, (x, y) =>
            {
                float nx = (x - 7.5f) / rx, ny = (y - 7.8f) / ry;
                float d = nx * nx + ny * ny;
                if (d > 1f) return y < 3 && d < 1.35f ? new Color(0, 0, 0, .35f) : Color.clear; // contact shadow
                if (d > .78f) return new Color(.14f, .13f, .13f);
                float shade = Mathf.Clamp01(.55f + (ny - nx) * .45f) + (noise[y * 16 + x] - .5f) * .18f;
                return shade > .72f ? light : shade > .42f ? mid : dark;
            }, new Vector2(.5f, .5f), 16);
            return rocks[variant];
        }

        static Color Circle(int x, int y, int size, float thickness, float alpha)
        {
            float r = size / 2f, d = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(r, r));
            float outer = Mathf.Clamp01(r - d);
            float inner = thickness > 0 ? Mathf.Clamp01(d - (r - thickness)) : 1;
            return new Color(1, 1, 1, outer * inner * alpha);
        }

        static Sprite Make(int width, int height, Func<int, int, Color> paint, Vector2 pivot, float ppu)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontUnloadUnusedAsset };
            for (int y = 0; y < height; y++) for (int x = 0; x < width; x++) texture.SetPixel(x, y, paint(x, y));
            texture.Apply();
            var sprite = Sprite.Create(texture, new Rect(0, 0, width, height), pivot, ppu, 0, SpriteMeshType.FullRect);
            sprite.hideFlags = HideFlags.DontUnloadUnusedAsset;
            return sprite;
        }

        public static SpriteRenderer Renderer(string name, Transform parent, Sprite sprite, Color color, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingOrder = order;
            return renderer;
        }

        public static TextMeshPro WorldText(string name, Transform parent, string text, float size, Color color, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.rectTransform.sizeDelta = new Vector2(4, 1);
            tmp.sortingOrder = order;
            tmp.outlineWidth = .25f;
            tmp.outlineColor = new Color32(0, 0, 0, 220);
            return tmp;
        }

        // ── callout words: a skill's name, 막기, a status … (2026-12-12) ──
        // Styled after the pixel damage numbers (SoulDamageNumbers), which lead: their purple-black outline, the same
        // outline again one step lower as a shadow, and the colour shaded light at the top to deeper at the foot.
        // What stays their own: the smooth bold letters (Korean has no pixel font here) and a straight rise.
        // One shared material per font (outline + underlay, the OUTLINE_ON UNDERLAY_ON variant the TMP Drop Shadow
        // preset keeps in builds); the colour is the vertex gradient, so fading only touches the vertex alpha.
        const float CalloutOutline = .36f, CalloutShadowDrop = .75f;
        static readonly System.Collections.Generic.Dictionary<TMP_FontAsset, Material> calloutMaterials = new System.Collections.Generic.Dictionary<TMP_FontAsset, Material>();

        public static TextMeshPro CalloutText(string name, Transform parent, string text, float size, Color color, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var tmp = go.AddComponent<TextMeshPro>();
            var material = CalloutMaterial(tmp.font);
            if (material != null) tmp.fontSharedMaterial = material;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.rectTransform.sizeDelta = new Vector2(4, 1);
            tmp.sortingOrder = order;
            Shade(tmp, color);
            return tmp;
        }

        // the numbers' shading: a little lighter at the top, a little deeper at the foot
        public static void Shade(TextMeshPro tmp, Color color)
        {
            Color top = Color.Lerp(color, Color.white, .3f), foot = Color.Lerp(color, Color.black, .2f);
            top.a = foot.a = 1;
            tmp.color = Color.white;
            tmp.enableVertexGradient = true;
            tmp.colorGradient = new VertexGradient(top, top, foot, foot);
        }

        static Material CalloutMaterial(TMP_FontAsset font)
        {
            if (font == null || font.material == null) return null;
            if (calloutMaterials.TryGetValue(font, out var made) && made != null) return made;
            ShaderUtilities.GetShaderPropertyIDs();
            made = new Material(font.material) { name = font.name + " Callout", hideFlags = HideFlags.DontUnloadUnusedAsset };
            made.EnableKeyword(ShaderUtilities.Keyword_Outline);
            made.EnableKeyword(ShaderUtilities.Keyword_Underlay);
            made.SetColor(ShaderUtilities.ID_OutlineColor, (Color)SoulDamageNumbers.OutlineColor);
            made.SetFloat(ShaderUtilities.ID_OutlineWidth, CalloutOutline);
            made.SetFloat(ShaderUtilities.ID_OutlineSoftness, 0);
            made.SetColor(ShaderUtilities.ID_UnderlayColor, (Color)SoulDamageNumbers.ShadowColor);
            made.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0);
            made.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -CalloutShadowDrop);
            made.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0);
            // the shadow is the outlined shape: underlay dilate is scaled by ratio C, the outline by ratio A
            made.SetFloat(ShaderUtilities.ID_UnderlayDilate, CalloutOutline);
            for (int i = 0; i < 2; i++)
            {
                ShaderUtilities.UpdateShaderRatios(made);
                float a = made.GetFloat(ShaderUtilities.ID_ScaleRatio_A), c = made.GetFloat(ShaderUtilities.ID_ScaleRatio_C);
                if (c > 0) made.SetFloat(ShaderUtilities.ID_UnderlayDilate, Mathf.Min(1, CalloutOutline * a / c));
            }
            ShaderUtilities.UpdateShaderRatios(made);
            return calloutMaterials[font] = made;
        }
    }

    // Visual-only projectile: the hit is already resolved by the session, this just shows where it came from.
    public sealed class SoulProjectileFx : MonoBehaviour
    {
        SoulSkillProjectile tracked;
        Vector3 from, to;
        float duration, age, trail;
        bool spell;
        SoulFxPalette palette;
        float burst; // how big it bursts where it lands (a spell bolt)
        Sprite[] frames; // a bolt drawn as its own animation (영혼 화살: a soul in flight), not the orb
        SpriteRenderer body;
        float frameAge;

        public static void Spawn(Transform parent, Sprite sprite, Vector3 from, Vector3 to, float speed = 14f)
        {
            if (sprite == null) return;
            var renderer = SoulSprites.Renderer("Projectile", parent, sprite, Color.white, 850);
            var fx = renderer.gameObject.AddComponent<SoulProjectileFx>();
            fx.from = from; fx.to = to;
            fx.duration = Mathf.Max(.08f, Vector3.Distance(from, to) / speed);
            Vector3 direction = to - from;
            renderer.transform.SetPositionAndRotation(from, Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg));
        }

        // A mage's bolt: a glowing orb of its element with a trail behind it, bursting where it lands.
        public static void Spell(Transform parent, Sprite sprite, Vector3 from, Vector3 to, SoulFxPalette palette, float speed = 13f)
        {
            if (sprite == null) return;
            var fx = Orb(parent, sprite, palette, from, to - from, .8f);
            fx.from = from; fx.to = to;
            fx.duration = Mathf.Max(.1f, Vector3.Distance(from, to) / speed);
        }

        static SoulProjectileFx Orb(Transform parent, Sprite sprite, SoulFxPalette palette, Vector3 at, Vector3 direction, float burst)
        {
            var colors = SoulFxArt.Colors(palette);
            var renderer = SoulSprites.Renderer("SpellBolt", parent, sprite, Color.Lerp(colors[0], Color.white, .35f), 851);
            renderer.transform.localScale = Vector3.one * 1.3f;
            var halo = SoulFx.Renderer("Halo", renderer.transform, SoulFxArt.Glow, new Color(colors[1].r, colors[1].g, colors[1].b, .85f), 850, true);
            halo.transform.localScale = Vector3.one * (.55f / Mathf.Max(.01f, SoulFxArt.Glow.bounds.size.x * 1.3f));
            var fx = renderer.gameObject.AddComponent<SoulProjectileFx>();
            fx.spell = true; fx.palette = palette; fx.burst = burst;
            renderer.transform.SetPositionAndRotation(at, Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg));
            return fx;
        }

        void Update()
        {
            if (frames != null && body != null)
            {
                frameAge += Time.deltaTime;
                body.sprite = frames[(int)(frameAge * 14) % frames.Length];
            }
            if (spell && (trail -= Time.deltaTime) <= 0)
            {
                trail = .025f;
                var colors = SoulFxArt.Colors(palette);
                SoulFx.Particles(transform.parent, palette == SoulFxPalette.Ice ? SoulFxArt.Flake : SoulFxArt.Mote, transform.position, 2, .35f, colors[0], colors[2], .3f, 0, .1f);
            }
            if (tracked != null)
            {
                transform.position = SoulWorldView.ToWorld(tracked.Position) + Vector3.up * .35f;
                if (tracked.Finished) Land();
                return;
            }
            age += Time.deltaTime;
            transform.position = Vector3.Lerp(from, to, age / duration);
            if (age >= duration) Land();
        }

        void Land()
        {
            if (spell && frames == null && transform.parent != null)
            {
                var colors = SoulFxArt.Colors(palette);
                SoulFx.Anim(transform.parent, SoulFxArt.Blast(palette), transform.position, burst, 24, SoulFx.High, null, true);
                SoulFx.Anim(transform.parent, new[] { SoulFxArt.Glow }, transform.position, burst * .9f, 8, SoulFx.High, new Color(1, 1, 1, .7f), true, false, 0, .05f);
                SoulFx.Particles(transform.parent, palette == SoulFxPalette.Ice ? SoulFxArt.Shard : SoulFxArt.Ember, transform.position, 10, 2.8f, colors[0], colors[3], .4f, 1.5f, .1f);
            }
            Destroy(gameObject);
        }

        public static void Spawn(Transform parent, Sprite sprite, SoulSkillProjectile shot)
        {
            if (sprite == null || shot.Finished) return;
            var direction = new Vector3(shot.Direction.x, -shot.Direction.y, 0);
            var palette = SoulSkillFx.PaletteOf(shot.Skill);
            var at = SoulWorldView.ToWorld(shot.Position) + Vector3.up * .35f;
            if (SoulSkillFx.For(shot.Skill).Look == SoulSkillFx.Look.Wisp)
            {
                // a soul flies, it is no orb: its own frames, no burst where it lands (the skill's landing draws that)
                var frames = SoulFxArt.SoulWisp(palette);
                var renderer = SoulFx.Renderer("SoulBolt", parent, frames[0], Color.white, 851, true);
                renderer.transform.localScale = Vector3.one * (.9f / Mathf.Max(.01f, frames[0].bounds.size.x));
                renderer.transform.SetPositionAndRotation(at, Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg));
                var wisp = renderer.gameObject.AddComponent<SoulProjectileFx>();
                wisp.spell = true; wisp.palette = palette; wisp.frames = frames; wisp.body = renderer;
                wisp.tracked = shot;
                return;
            }
            var fx = Orb(parent, sprite, palette, at, direction, 1.2f);
            fx.tracked = shot;
        }
    }

    // Expanding ring for area hits (leap shockwave).
    // A heal landing on someone: a green glow swells over the body and small + marks rise around it.
    public sealed class SoulHealFx : MonoBehaviour
    {
        const float Life = .9f;
        static readonly Color Green = new Color(.35f, 1f, .45f);
        SpriteRenderer glow;
        readonly System.Collections.Generic.List<(TextMeshPro mark, Vector3 from, float delay)> marks = new System.Collections.Generic.List<(TextMeshPro, Vector3, float)>();
        float age, size;

        // size: how big a heal it was (0 small … 1 a large share of max HP)
        public static void Spawn(Transform parent, Vector3 feet, float height, float size)
        {
            var root = new GameObject("Heal");
            root.transform.SetParent(parent, false);
            root.transform.position = feet;
            var fx = root.AddComponent<SoulHealFx>();
            fx.size = Mathf.Clamp01(size);
            fx.glow = SoulSprites.Renderer("Glow", root.transform, SoulFxArt.Glow, new Color(Green.r, Green.g, Green.b, .7f), 860);
            fx.glow.transform.localPosition = new Vector3(0, height * .45f, 0);
            int count = 5 + Mathf.RoundToInt(4 * fx.size);
            for (int i = 0; i < count; i++)
            {
                var mark = SoulSprites.WorldText("Plus", root.transform, "+", 4.2f + 1.5f * fx.size, Green, 880);
                mark.fontStyle = FontStyles.Bold;
                mark.outlineWidth = .3f;
                mark.outlineColor = new Color32(0, 50, 15, 220);
                var from = new Vector3(UnityEngine.Random.Range(-.42f, .42f), UnityEngine.Random.Range(0, height * .7f), 0);
                mark.transform.localPosition = from;
                fx.marks.Add((mark, from, i * .06f));
            }
        }

        void Update()
        {
            age += Time.deltaTime;
            float t = Mathf.Clamp01(age / Life);
            float zoom = SoulFloatingText.Zoom;
            glow.transform.localScale = new Vector3(1.6f, 2.2f, 1) * (.8f + .5f * size) * Mathf.Lerp(.5f, 1.15f, Mathf.Sqrt(t));
            glow.color = new Color(Green.r, Green.g, Green.b, .7f * (1 - t));
            foreach (var (mark, from, delay) in marks)
            {
                float m = Mathf.Clamp01((age - delay) / (Life - delay));
                mark.transform.localPosition = from + Vector3.up * (1.1f * m);
                mark.transform.localScale = Vector3.one * zoom * (m <= 0 ? 0 : 1);
                mark.alpha = Mathf.Sin(m * Mathf.PI);
            }
            if (age >= Life) Destroy(gameObject);
        }
    }

    public sealed class SoulRingFx : MonoBehaviour
    {
        const float Life = .45f;
        SpriteRenderer ring;
        float radius, age;

        public static void Spawn(Transform parent, Vector3 position, float radius)
        {
            var renderer = SoulSprites.Renderer("Shockwave", parent, SoulSprites.Ring, new Color(1f, .85f, .5f, .9f), 850);
            renderer.transform.position = position;
            var fx = renderer.gameObject.AddComponent<SoulRingFx>();
            fx.ring = renderer;
            fx.radius = radius;
        }

        void Update()
        {
            age += Time.deltaTime;
            float t = Mathf.Clamp01(age / Life);
            transform.localScale = new Vector3(2, 1, 1) * radius * Mathf.Lerp(.2f, 1f, 1 - (1 - t) * (1 - t));
            ring.color = new Color(1f, .85f, .5f, .9f * (1 - t));
            if (age >= Life) Destroy(gameObject);
        }
    }

    // Damage numbers and short callouts that rise and fade.
    // The summoned spirits' frames (Resources/SoulSpirits: "fire_0", "fire_1", …), by look.
    public static class SoulSpiritArt
    {
        static System.Collections.Generic.Dictionary<string, Sprite[]> frames;
        public static Sprite[] Frames(string look)
        {
            if (frames == null)
            {
                var found = new System.Collections.Generic.Dictionary<string, System.Collections.Generic.SortedDictionary<string, Sprite>>();
                foreach (var sprite in Resources.LoadAll<Sprite>("SoulSpirits"))
                {
                    int cut = sprite.name.LastIndexOf('_');
                    string key = cut > 0 ? sprite.name.Substring(0, cut) : sprite.name;
                    if (!found.TryGetValue(key, out var list)) found[key] = list = new System.Collections.Generic.SortedDictionary<string, Sprite>();
                    list[sprite.name] = sprite;
                }
                frames = new System.Collections.Generic.Dictionary<string, Sprite[]>();
                foreach (var entry in found) frames[entry.Key] = new System.Collections.Generic.List<Sprite>(entry.Value.Values).ToArray();
            }
            if (look != null && frames.TryGetValue(look, out var shown)) return shown;
            foreach (var any in frames.Values) return any;
            return new[] { SoulFxArt.Glow };
        }
    }

    public sealed class SoulFloatingText : MonoBehaviour
    {
        // One family with the pixel damage numbers (SoulDamageNumbers), which lead (2026-12-12):
        //   - words (skill names, 막기, statuses …) take their outline colour, their drop shadow and their light-top /
        //     deep-foot shading (SoulSprites.CalloutText), but keep smooth letters and rise straight up;
        //   - the ! ? marks are glyphs of the numbers' own pixel font (SoulDamageNumbers.GlyphSprite), standing still
        //     over the head instead of hopping.
        // Both come in like the numbers do: a quick slam (big → a touch under → settle).
        const float NumberLife = .9f, WordLife = 1.5f, MarkLife = 1.1f;
        const float NumberSize = 1.15f, WordSize = 1.45f, MarkScale = 1.75f, MarkLift = .85f;
        const float SlamTime = .09f, SettleTime = .18f, WordUnder = .93f, MarkUnder = .86f;
        // a ! that came to nothing: it shakes, reddening, then drops
        const float ShakeTime = .32f, ShakeRate = 11f, ShakeWidth = .16f, ShakeTilt = 14f, DropTime = .5f, DropPull = 14f, DropTilt = 50f;
        static readonly Color Noticed = new Color(1f, .93f, .3f), Unaware = new Color(1f, .42f, .36f);

        // Zoomed out the camera sees more, the words stay as big on screen (kept by SoulWorldView).
        public static float Zoom = 1;

        TextMeshPro text;     // a word
        SpriteRenderer glyph; // a ! or ?
        Color color;
        SoulUnitView over; // a reaction mark stays over its unit
        float age, life, pop, under, size = 1, failing = -1;
        Vector3 spot;

        public bool Alert => color == Noticed; // a ! (a ? has nothing to lose)

        static SoulFloatingText Make(Transform parent, string message, Color color, float size, float life, float pop)
        {
            var tmp = SoulSprites.CalloutText("Float", parent, message, size, color, 900);
            var floating = tmp.gameObject.AddComponent<SoulFloatingText>();
            floating.text = tmp;
            floating.color = color;
            floating.life = life;
            floating.pop = pop;
            floating.under = WordUnder;
            floating.Scale();
            return floating;
        }

        // life: how long it stays (0: a number's or a word's usual time).
        public static void Spawn(Transform parent, Vector3 position, string message, Color color, float size = 4f, float life = 0)
        {
            if (string.IsNullOrEmpty(message)) return;
            bool number = char.IsDigit(message[0]); // a word (a skill's name, 막기 …) has to be read: larger, brighter and it stays longer
            var floating = number ? Make(parent, message, color, size * NumberSize, life > 0 ? life : NumberLife, 1.3f)
                : Make(parent, message, color, size * WordSize, life > 0 ? life : WordLife, 1.45f);
            floating.transform.position = position + new Vector3(UnityEngine.Random.Range(-.15f, .15f), 0, 0);
        }

        // Damage and heal numbers are pixel-font numbers (SoulDamageNumbers, one mesh per view): a hit we deal white,
        // what our mercenaries take red, a crit slams in big in gold to orange (red to pink on us) with a !, heals a green +N.
        public static readonly Color HealColor = new Color(.35f, 1f, .45f);
        public static void Heal(Transform parent, Vector3 position, float amount)
        {
            if (!BattleSettingsData.ShowHealNumbers || amount < 1) return; // 설정: 회복 숫자 끔
            SoulDamageNumbers.Show(parent, position + Vector3.up * .1f, amount, SoulNumberKind.Heal);
        }

        public static void Damage(Transform parent, Vector3 position, float amount, bool critical, bool taken)
        {
            if (!BattleSettingsData.ShowDamageNumbers) return; // 설정: 피해 숫자 끔
            var kind = critical ? (taken ? SoulNumberKind.CritTaken : SoulNumberKind.Crit) : (taken ? SoulNumberKind.Taken : SoulNumberKind.Hit);
            SoulDamageNumbers.Show(parent, position + Vector3.up * (critical ? .2f : 0), amount, kind);
        }

        // ! it saw the attack coming · ? it did not. Stands above the head, over the words that rise there.
        public static SoulFloatingText Mark(Transform parent, SoulUnitView unit, bool noticed)
        {
            var go = new GameObject("Mark");
            go.transform.SetParent(parent, false);
            var floating = go.AddComponent<SoulFloatingText>();
            floating.glyph = go.AddComponent<SpriteRenderer>();
            floating.glyph.sprite = SoulDamageNumbers.GlyphSprite(noticed ? '!' : '?');
            floating.glyph.sortingOrder = 900;
            floating.color = noticed ? Noticed : Unaware;
            floating.glyph.color = floating.color;
            floating.life = MarkLife;
            floating.pop = 2.1f;
            floating.under = MarkUnder;
            floating.size = MarkScale;
            floating.over = unit;
            floating.transform.position = unit.HeadPosition + Vector3.up * (MarkLift * Zoom);
            floating.Scale();
            return floating;
        }

        void Scale()
        {
            float s;
            if (age < SlamTime) { float t = age / SlamTime; s = Mathf.Lerp(pop, under, t * t); }
            else if (age < SettleTime) s = Mathf.Lerp(under, 1, (age - SlamTime) / (SettleTime - SlamTime));
            else s = 1;
            transform.localScale = Vector3.one * (Zoom * size * s);
        }

        void Paint(Color c, float alpha)
        {
            if (glyph != null) glyph.color = new Color(c.r, c.g, c.b, alpha);
            else if (text != null) text.color = new Color(1, 1, 1, alpha); // the hue is in its gradient
        }

        // A ? that reads the attack after all turns into ! (and pops again).
        public void Notice()
        {
            if (glyph != null) glyph.sprite = SoulDamageNumbers.GlyphSprite('!');
            color = Noticed;
            age = 0;
        }

        // The blow caught it after all.
        public void Fail()
        {
            failing = 0;
            spot = transform.position;
        }

        void Failing()
        {
            if (failing < ShakeTime)
            {
                if (over != null) spot = over.HeadPosition + Vector3.up * ((MarkLift + over.CastLift) * Zoom);
                float fading = 1 - failing / ShakeTime, swing = Mathf.Sin(failing * ShakeRate * Mathf.PI * 2) * fading;
                transform.position = spot + Vector3.right * (swing * ShakeWidth * Zoom);
                transform.rotation = Quaternion.Euler(0, 0, -swing * ShakeTilt);
                Paint(Color.Lerp(Noticed, Unaware, 1 - fading), 1);
                return;
            }
            float fall = failing - ShakeTime;
            transform.position = spot + Vector3.down * (.5f * DropPull * fall * fall * Zoom);
            transform.rotation = Quaternion.Euler(0, 0, -DropTilt * fall / DropTime);
            Paint(Unaware, Mathf.Clamp01(2 * (1 - fall / DropTime)));
            if (fall >= DropTime && Application.isPlaying) Destroy(gameObject);
        }

        void Update()
        {
            age += Time.deltaTime;
            Scale();
            if (failing >= 0)
            {
                failing += Time.deltaTime;
                Failing();
                return;
            }
            if (over != null) transform.position = over.HeadPosition + Vector3.up * ((MarkLift + over.CastLift) * Zoom);
            else transform.position += Vector3.up * (1.1f * Zoom * Time.deltaTime * (1 - age / life));
            Paint(color, Mathf.Clamp01(2.5f * (1 - age / life)));
            if (age >= life) Destroy(gameObject);
        }
    }
}
