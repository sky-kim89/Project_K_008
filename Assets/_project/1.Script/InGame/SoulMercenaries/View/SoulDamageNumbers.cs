using System.Collections.Generic;
using UnityEngine;

namespace SoulMercenaries
{
    // Damage and heal numbers in a code-drawn pixel font (2026-12-12, taken over from Project_K_001's DamageNumbers and
    // fitted to this game).
    //
    // ■ What changed against K_001
    //   - Our colours: a hit we deal is white, what our mercenaries take is red, a critical hit is gold to orange (red to
    //     pink when it lands on us), HP given back is a green +N. Same meanings SoulFloatingText used.
    //   - Both sides are shown (K_001 showed only enemy hits): a party is a handful of mercenaries, not dozens of soldiers.
    //   - One renderer per effects parent (each world view: village, dungeon, arena, practice), so a hidden view hides
    //     its numbers too. Positions are local to that renderer.
    //   - Sizes follow the camera like the words do (SoulFloatingText.Zoom): zoomed out they stay as big on screen.
    //   - A 1-texel drop shadow under the outline and a + glyph for heals.
    //   - Time is the frame time (Time.deltaTime): game speed does not hurry the numbers (it runs the session, not the
    //     clock) and a paused practice (timeScale 0) freezes them.
    //
    // ■ Drawing: every number of a view is one mesh and one draw call. The font is the 5×7 table below, 2 texels thick,
    //   16 texels to a unit like the characters. Shader Sprites/Default (Always Included).
    //   To change a glyph edit its '#' rows; a new glyph also needs GlyphChars and an Idx constant.
    //
    // ■ The look leads: the callout words and the ! ? marks (SoulFloatingText) borrow OutlineColor/ShadowColor, the
    //   shading and the slam, and the marks are this font's own glyphs (GlyphSprite). Restyle here first.
    //
    // ■ Pool: Max slots per view. When full, new numbers are simply not shown (crits too). At most PlainPerFrame
    //   non-critical numbers start in one frame.
    public enum SoulNumberKind : byte { Hit, Taken, Heal, Crit, CritTaken }

    public sealed class SoulDamageNumbers : MonoBehaviour
    {
        const int Max = 200, PlainPerFrame = 10, SortingOrder = 905;
        const float JitterX = .25f;

        struct Style
        {
            public float Texel, Life, Hop, Gravity, SideMin, SideMax;
            public Color Top, Bottom, Glow;
        }

        // index = SoulNumberKind. Peak height = Hop² / (2 × Gravity), peak time = Hop / Gravity.
        static readonly Style[] Styles =
        {
            new Style { Texel = .0625f, Life = .60f, Hop = 4.6f, Gravity = 15f, SideMin = .4f, SideMax = .9f,
                        Top = new Color(1f, .97f, .9f), Bottom = new Color(.86f, .82f, .76f) },                 // Hit
            new Style { Texel = .0625f, Life = .60f, Hop = 4.2f, Gravity = 15f, SideMin = .3f, SideMax = .7f,
                        Top = new Color(1f, .48f, .4f), Bottom = new Color(.9f, .22f, .2f) },                   // Taken
            new Style { Texel = .0625f, Life = .75f, Hop = 3.0f, Gravity = 9f, SideMin = .05f, SideMax = .2f,
                        Top = new Color(.6f, 1f, .62f), Bottom = new Color(.25f, .82f, .35f) },                 // Heal: floats up
            new Style { Texel = .095f, Life = .90f, Hop = 3.6f, Gravity = 12f, SideMin = .1f, SideMax = .3f,
                        Top = new Color(1f, .95f, .35f), Bottom = new Color(1f, .5f, .1f), Glow = new Color(1f, .45f, .08f, .7f) },   // Crit
            new Style { Texel = .095f, Life = .90f, Hop = 3.6f, Gravity = 12f, SideMin = .1f, SideMax = .3f,
                        Top = new Color(1f, .35f, .55f), Bottom = new Color(1f, .2f, .22f), Glow = new Color(.9f, .1f, .25f, .7f) },  // CritTaken
        };

        // stretch and squash with the vertical speed; a pop when it appears
        const float StretchY = .30f, SquashX = .20f, SpawnPop = 1.45f, PopT = .07f;
        // a crit slams in (big → under → settle), shakes, holds, then hops
        const float SlamFrom = 2.2f, SlamUnder = .86f, SlamT = .09f, SettleT = .18f;
        const float ShakeT = .22f, ShakeAmp = .07f, CritHold = .20f, FlashT = .06f;
        // more digits, smaller glyphs: up to LenFull digits full size, LenMin and more LenMinScale
        const int LenFull = 2, LenMin = 5;
        const float LenMinScale = .7f;

        // ── font ─────────────────────────────────────────────
        // Atlas cells leave Pad texels round the face. Row 0: white face + dark outline + a shadow one texel lower.
        // Row 1: the face blown up to Pad texels (laid behind crits in their glow colour).
        const int GlyphH = 7, Pad = 3, CellW = 6 + Pad * 2, CellH = GlyphH + Pad * 2, MaxGlyphs = 9;   // "+9999.9M!"
        const string GlyphChars = "0123456789KM.!+?";
        static readonly string[][] Glyphs =
        {
            new[] { ".###.", "##.##", "##.##", "##.##", "##.##", "##.##", ".###." },   // 0
            new[] { ".##", "###", ".##", ".##", ".##", ".##", "###" },                 // 1
            new[] { ".###.", "##.##", "...##", "..##.", ".##..", "##...", "#####" },   // 2
            new[] { "####.", "...##", "...##", ".###.", "...##", "...##", "####." },   // 3
            new[] { "...##", "..###", ".####", "##.##", "#####", "...##", "...##" },   // 4
            new[] { "#####", "##...", "####.", "...##", "...##", "##.##", ".###." },   // 5
            new[] { ".###.", "##...", "##...", "####.", "##.##", "##.##", ".###." },   // 6
            new[] { "#####", "...##", "..##.", "..##.", ".##..", ".##..", ".##.." },   // 7
            new[] { ".###.", "##.##", "##.##", ".###.", "##.##", "##.##", ".###." },   // 8
            new[] { ".###.", "##.##", "##.##", ".####", "...##", "...##", ".###." },   // 9
            new[] { "##.##", "##.##", "####.", "###..", "####.", "##.##", "##.##" },   // K
            new[] { "#...#", "##.##", "#####", "#.#.#", "#...#", "#...#", "#...#" },   // M
            new[] { "..", "..", "..", "..", "..", "##", "##" },                         // .
            new[] { "##", "##", "##", "##", "##", "..", "##" },                         // !
            new[] { "......", "..##..", "..##..", "######", "######", "..##..", "..##.." },   // +
            new[] { ".###.", "##.##", "...##", "..##.", ".##..", ".....", ".##.." },   // ? (the reaction mark only)
        };
        const int IdxK = 10, IdxM = 11, IdxDot = 12, IdxBang = 13, IdxPlus = 14;
        // shared with the callout words and the ! ? marks (SoulFloatingText), so all three read as one family
        public static readonly Color32 OutlineColor = new Color32(14, 10, 18, 255), ShadowColor = new Color32(14, 10, 18, 200);

        static Texture2D atlas;
        static Material material;
        static readonly Vector2[] FaceUvMin = new Vector2[GlyphChars.Length], GlowUvMin = new Vector2[GlyphChars.Length];
        static readonly int[] FaceWidth = new int[GlyphChars.Length];
        static Vector2 cellUv;

        static readonly Dictionary<Transform, SoulDamageNumbers> byParent = new Dictionary<Transform, SoulDamageNumbers>();

        // ── state ────────────────────────────────────────────
        struct Entry
        {
            public byte[] Glyph;
            public int Count, WidthTexels;
            public Vector3 Origin, Pos;
            public float ScaleX, ScaleY, Rot, Alpha, LenScale, Zoom;
            public float Age, Life, Vx, Vy, Gravity;
            public SoulNumberKind Kind;
            public bool Alive, White;
            public bool Crit => Kind == SoulNumberKind.Crit || Kind == SoulNumberKind.CritTaken;
        }

        readonly Entry[] entries = new Entry[Max];
        readonly int[] free = new int[Max];
        int freeCount, aliveCount, startedThisFrame, frame = -1;

        const int MaxQuads = Max * MaxGlyphs * 2;
        Mesh mesh;
        Vector3[] verts;
        Vector2[] uvs;
        Color32[] colors;
        int[] indices;
        int quads;
        bool meshEmpty = true;

        // ── API ──────────────────────────────────────────────
        public static void Show(Transform parent, Vector3 worldPosition, float amount, SoulNumberKind kind)
        {
            if (parent == null || amount < .5f) return;
            if (!byParent.TryGetValue(parent, out var numbers) || numbers == null) byParent[parent] = numbers = Make(parent);
            numbers.Spawn(worldPosition, amount, kind);
        }

        static SoulDamageNumbers Make(Transform parent)
        {
            var go = new GameObject("DamageNumbers");
            go.transform.SetParent(parent, false);
            var numbers = go.AddComponent<SoulDamageNumbers>();
            numbers.Build();
            return numbers;
        }

        void Build()
        {
            if (atlas == null) atlas = BuildAtlas();
            if (material == null)
                material = new Material(Shader.Find("Sprites/Default")) { name = "SoulDamageNumbers", mainTexture = atlas, hideFlags = HideFlags.DontUnloadUnusedAsset };

            mesh = new Mesh { name = "SoulDamageNumbers" };
            mesh.MarkDynamic();
            verts = new Vector3[MaxQuads * 4];
            uvs = new Vector2[MaxQuads * 4];
            colors = new Color32[MaxQuads * 4];
            indices = new int[MaxQuads * 6];
            for (int q = 0; q < MaxQuads; q++)
            {
                int v = q * 4, i = q * 6;
                indices[i] = v; indices[i + 1] = v + 1; indices[i + 2] = v + 2;
                indices[i + 3] = v; indices[i + 4] = v + 2; indices[i + 5] = v + 3;
            }

            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = gameObject.AddComponent<MeshRenderer>();
            mr.sharedMaterial = material;
            mr.sortingOrder = SortingOrder;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;

            for (int i = 0; i < Max; i++)
            {
                entries[i] = new Entry { Glyph = new byte[MaxGlyphs] };
                free[i] = Max - 1 - i;
            }
            freeCount = Max;
        }

        static Texture2D BuildAtlas()
        {
            int n = GlyphChars.Length;
            int tw = Mathf.NextPowerOfTwo(n * CellW), th = Mathf.NextPowerOfTwo(CellH * 2);
            var px = new Color32[tw * th];

            for (int g = 0; g < n; g++)
            {
                string[] rows = Glyphs[g];
                int w = rows[0].Length, ox = g * CellW;
                FaceWidth[g] = w;

                for (int cy = 0; cy < CellH; cy++)
                    for (int cx = 0; cx < CellW; cx++)
                    {
                        int d = Dist(rows, cx, cy);
                        int at = cy * tw + ox + cx;
                        if (d == 0) px[at] = new Color32(255, 255, 255, 255);
                        else if (d == 1) px[at] = OutlineColor;
                        else if (Dist(rows, cx, cy + 1) <= 1) px[at] = ShadowColor; // the outline one texel lower
                        if (d <= Pad)
                            px[(cy + CellH) * tw + ox + cx] = new Color32(255, 255, 255, (byte)(255 * (d == 0 ? 1f : 1f - d / (Pad + 1f))));
                    }

                FaceUvMin[g] = new Vector2((float)ox / tw, 0);
                GlowUvMin[g] = new Vector2((float)ox / tw, (float)CellH / th);
            }
            cellUv = new Vector2((float)CellW / tw, (float)CellH / th);

            var tex = new Texture2D(tw, th, TextureFormat.RGBA32, false)
            {
                name = "SoulDamageNumberAtlas", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontUnloadUnusedAsset,
            };
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        static bool Face(string[] rows, int cx, int cy) // cell coordinates, bottom = 0
        {
            int gx = cx - Pad, gy = GlyphH - 1 - (cy - Pad);
            return gx >= 0 && gx < rows[0].Length && gy >= 0 && gy < GlyphH && rows[gy][gx] == '#';
        }

        static int Dist(string[] rows, int cx, int cy) // Chebyshev distance to the face (Pad + 1 past Pad)
        {
            for (int d = 0; d <= Pad; d++)
                for (int dy = -d; dy <= d; dy++)
                    for (int dx = -d; dx <= d; dx++)
                        if (Face(rows, cx + dx, cy + dy)) return d;
            return Pad + 1;
        }

        // ── one glyph as a sprite: the ! and ? over heads (SoulFloatingText.Mark) ──
        // The same face, outline and shadow as the numbers, 16 texels to a unit. The face is baked white at the top to
        // MarkFoot at the bottom, so the renderer's tint gives the numbers' light-top/deep-foot shading: yellow turns
        // to orange like a crit, red to deep red like a hit taken.
        static readonly Color MarkFoot = new Color(1f, .6f, .38f);
        static readonly Dictionary<char, Sprite> glyphSprites = new Dictionary<char, Sprite>();

        public static Sprite GlyphSprite(char c)
        {
            if (glyphSprites.TryGetValue(c, out var made) && made != null) return made;
            int g = GlyphChars.IndexOf(c);
            if (g < 0) g = IdxBang;
            string[] rows = Glyphs[g];
            int cw = rows[0].Length + Pad * 2;
            var px = new Color32[cw * CellH];
            for (int cy = 0; cy < CellH; cy++)
                for (int cx = 0; cx < cw; cx++)
                {
                    int d = Dist(rows, cx, cy);
                    if (d == 0) px[cy * cw + cx] = Color.Lerp(MarkFoot, Color.white, (cy - Pad) / (GlyphH - 1f));
                    else if (d == 1) px[cy * cw + cx] = OutlineColor;
                    else if (Dist(rows, cx, cy + 1) <= 1) px[cy * cw + cx] = ShadowColor;
                }
            var tex = new Texture2D(cw, CellH, TextureFormat.RGBA32, false)
            {
                name = "SoulGlyph_" + c, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontUnloadUnusedAsset,
            };
            tex.SetPixels32(px);
            tex.Apply(false, true);
            made = Sprite.Create(tex, new Rect(0, 0, cw, CellH), new Vector2(.5f, .5f), 16, 0, SpriteMeshType.FullRect);
            made.hideFlags = HideFlags.DontUnloadUnusedAsset;
            return glyphSprites[c] = made;
        }

        // ── spawning ─────────────────────────────────────────
        void Spawn(Vector3 position, float amount, SoulNumberKind kind)
        {
            bool crit = kind == SoulNumberKind.Crit || kind == SoulNumberKind.CritTaken;
            if (frame != Time.frameCount) { frame = Time.frameCount; startedThisFrame = 0; }
            if (!crit && startedThisFrame >= PlainPerFrame) return;
            if (freeCount == 0) return;
            int slot = free[--freeCount];
            startedThisFrame++;
            aliveCount++;

            ref var e = ref entries[slot];
            var st = Styles[(int)kind];
            float zoom = SoulFloatingText.Zoom;
            e.Kind = kind;
            e.Zoom = zoom;
            e.Age = 0;
            e.Life = st.Life;
            e.Vy = st.Hop;
            e.Gravity = st.Gravity;
            e.Vx = Random.Range(st.SideMin, st.SideMax) * (Random.value < .5f ? -1 : 1);
            e.Origin = transform.InverseTransformPoint(position) + new Vector3(Random.Range(-JitterX, JitterX) * zoom, 0, 0);
            e.Pos = e.Origin;
            e.Rot = crit ? Random.Range(-7f, 7f) : 0;
            e.ScaleX = e.ScaleY = crit ? SlamFrom : SpawnPop;
            e.Alpha = 1;
            e.White = crit;
            e.Alive = true;

            // damage rounds up (a scratch still reads 1), heals round down like before
            float shown = kind == SoulNumberKind.Heal ? Mathf.Floor(amount) : Mathf.Ceil(amount);
            WriteAmount(ref e, Mathf.Max(1, shown), kind == SoulNumberKind.Heal, crit);
        }

        // 12345 → "12345", 123456 → "123.5K", 1234567 → "1.2M"; + in front of heals, ! after crits. No strings made.
        static void WriteAmount(ref Entry e, float v, bool heal, bool crit)
        {
            e.Count = 0;
            if (heal) Put(ref e, IdxPlus);
            int digitsFrom = e.Count;
            v = Mathf.Min(v, 9_999_900_000f);
            if (v >= 1_000_000f) { WriteTenths(ref e, Mathf.RoundToInt(v / 100_000f)); Put(ref e, IdxM); }
            else if (v >= 100_000f) { WriteTenths(ref e, Mathf.RoundToInt(v / 100f)); Put(ref e, IdxK); }
            else WriteInt(ref e, Mathf.RoundToInt(v));
            e.LenScale = Mathf.Lerp(1, LenMinScale, Mathf.InverseLerp(LenFull, LenMin, e.Count - digitsFrom));
            if (crit) Put(ref e, IdxBang);

            int w = 0;
            for (int i = 0; i < e.Count; i++) w += FaceWidth[e.Glyph[i]] + (i > 0 ? 1 : 0);
            e.WidthTexels = w;
        }

        static void WriteTenths(ref Entry e, int tenths)
        {
            WriteInt(ref e, tenths / 10);
            Put(ref e, IdxDot);
            Put(ref e, tenths % 10);
        }

        static void WriteInt(ref Entry e, int n)
        {
            int start = e.Count;
            do { Put(ref e, n % 10); n /= 10; } while (n > 0);
            System.Array.Reverse(e.Glyph, start, e.Count - start);
        }

        static void Put(ref Entry e, int glyph) => e.Glyph[e.Count++] = (byte)glyph;

        // ── motion + mesh ────────────────────────────────────
        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0 || (aliveCount == 0 && meshEmpty)) return;

            for (int i = 0; i < Max; i++)
            {
                ref var e = ref entries[i];
                if (!e.Alive) continue;
                e.Age += dt;
                if (e.Age >= e.Life) { Kill(i); continue; }
                if (e.Crit) AnimateCrit(ref e);
                else AnimatePlain(ref e);
            }

            // later quads draw on top: plain numbers → crit glow → crit glyphs
            quads = 0;
            for (int i = 0; i < Max; i++) if (entries[i].Alive && !entries[i].Crit) Emit(ref entries[i], false);
            for (int i = 0; i < Max; i++) if (entries[i].Alive && entries[i].Crit) Emit(ref entries[i], true);
            for (int i = 0; i < Max; i++) if (entries[i].Alive && entries[i].Crit) Emit(ref entries[i], false);
            Upload();
        }

        void Upload()
        {
            mesh.Clear(true);
            meshEmpty = quads == 0;
            if (meshEmpty) return;
            int v = quads * 4;
            mesh.SetVertices(verts, 0, v);
            mesh.SetUVs(0, uvs, 0, v);
            mesh.SetColors(colors, 0, v);
            mesh.SetIndices(indices, 0, quads * 6, MeshTopology.Triangles, 0, false);
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(100000, 100000, 100)); // never culled
        }

        void Emit(ref Entry e, bool glow)
        {
            var st = Styles[(int)e.Kind];
            float ts = st.Texel * e.LenScale * e.Zoom;
            Color top, bottom;
            if (glow) top = bottom = st.Glow;
            else if (e.White) top = bottom = Color.white;
            else { top = st.Top; bottom = st.Bottom; }
            Color32 cTop = WithAlpha(top, e.Alpha), cBottom = WithAlpha(bottom, e.Alpha);

            float rad = e.Rot * Mathf.Deg2Rad, cos = Mathf.Cos(rad), sin = Mathf.Sin(rad);
            var ax = new Vector2(cos * ts * e.ScaleX, sin * ts * e.ScaleX);
            var ay = new Vector2(-sin * ts * e.ScaleY, cos * ts * e.ScaleY);
            float pen = -e.WidthTexels * .5f, yBase = -GlyphH * .5f - Pad;

            for (int i = 0; i < e.Count; i++)
            {
                int g = e.Glyph[i];
                float x0 = pen - Pad, x1 = x0 + CellW, y0 = yBase, y1 = y0 + CellH;
                int v = quads * 4;
                verts[v] = Corner(e.Pos, ax, ay, x0, y0);
                verts[v + 1] = Corner(e.Pos, ax, ay, x0, y1);
                verts[v + 2] = Corner(e.Pos, ax, ay, x1, y1);
                verts[v + 3] = Corner(e.Pos, ax, ay, x1, y0);
                var uv = glow ? GlowUvMin[g] : FaceUvMin[g];
                uvs[v] = uv;
                uvs[v + 1] = new Vector2(uv.x, uv.y + cellUv.y);
                uvs[v + 2] = new Vector2(uv.x + cellUv.x, uv.y + cellUv.y);
                uvs[v + 3] = new Vector2(uv.x + cellUv.x, uv.y);
                colors[v] = colors[v + 3] = cBottom;
                colors[v + 1] = colors[v + 2] = cTop;
                quads++;
                pen += FaceWidth[g] + 1;
            }
        }

        static Vector3 Corner(Vector3 o, Vector2 ax, Vector2 ay, float x, float y)
            => new Vector3(o.x + ax.x * x + ay.x * y, o.y + ax.y * x + ay.y * y, o.z);

        static Color32 WithAlpha(Color c, float a)
            => new Color32((byte)(c.r * 255), (byte)(c.g * 255), (byte)(c.b * 255), (byte)(Mathf.Clamp01(c.a * a) * 255));

        static void AnimatePlain(ref Entry e)
        {
            float a = e.Age;
            e.Pos = e.Origin + Hop(e, a);
            float pop = a < PopT ? Mathf.Lerp(SpawnPop, 1, a / PopT) : 1;
            Squash(e, a, out float sx, out float sy);
            e.ScaleX = sx * pop;
            e.ScaleY = sy * pop;
            e.Rot = -e.Vx * 9 * Speed01(e, a); // leans the way it flies
            e.Alpha = FadeOut(a / e.Life, .6f);
        }

        static void AnimateCrit(ref Entry e)
        {
            float a = e.Age, scale;
            if (a < SlamT) scale = Mathf.Lerp(SlamFrom, SlamUnder, (a / SlamT) * (a / SlamT));
            else if (a < SettleT) scale = Mathf.Lerp(SlamUnder, 1, (a - SlamT) / (SettleT - SlamT));
            else scale = 1 + .04f * Mathf.Sin((a - SettleT) * 18) * Mathf.Max(0, 1 - (a - SettleT) * 4);
            e.ScaleX = e.ScaleY = scale;

            float shake = a < ShakeT ? Mathf.Sin(a * 90) * ShakeAmp * (1 - a / ShakeT) : 0;
            float hopA = Mathf.Max(0, a - CritHold);
            e.Pos = e.Origin + new Vector3(shake * e.Zoom, 0, 0) + Hop(e, hopA);
            if (a >= CritHold) Squash(e, hopA, out e.ScaleX, out e.ScaleY);
            e.White = a < FlashT;
            e.Alpha = FadeOut(a / e.Life, .7f);
        }

        static Vector3 Hop(in Entry e, float a) => new Vector3(e.Vx * a, e.Vy * a - .5f * e.Gravity * a * a, 0) * e.Zoom;

        static float Speed01(in Entry e, float a) => Mathf.Clamp01(Mathf.Abs(e.Vy - e.Gravity * a) / e.Vy);

        static void Squash(in Entry e, float a, out float sx, out float sy)
        {
            float s = Speed01(e, a);
            sx = 1 + SquashX * (.5f - s);
            sy = 1 + StretchY * (s - .4f);
        }

        static float FadeOut(float t, float from) => t < from ? 1 : 1 - (t - from) / (1 - from);

        void Kill(int i)
        {
            ref var e = ref entries[i];
            if (!e.Alive) return;
            e.Alive = false;
            aliveCount--;
            free[freeCount++] = i;
        }

        void OnDestroy()
        {
            Transform key = null; // the parent may be gone already (destroyed with it): find the entry by value
            foreach (var entry in byParent) if (entry.Value == this) { key = entry.Key; break; }
            if (!ReferenceEquals(key, null)) byParent.Remove(key);
            if (mesh != null) Destroy(mesh);
        }
    }
}
