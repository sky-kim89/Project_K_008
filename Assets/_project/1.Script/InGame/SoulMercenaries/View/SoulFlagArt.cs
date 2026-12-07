using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace SoulMercenaries
{
    // 길드 깃발 pictures: the drawn art in Resources/SoulFlags — flag_<id> (the cloth with its emblem, 32×40 art pixels
    // drawn ×4) hanging from flag_rod_<grade> (40×8). A banner is the rod over the cloth's top edge; on the 깃발대 the
    // cloth sways (SoulFlagCloth). Missing art: a cloth drawn in code in the grade's colour with a stat icon on it.
    public static class SoulFlagArt
    {
        public const int ClothWidth = 32, ClothHeight = 40, RodWidth = 40, RodHeight = 8, Hang = 4; // art pixels; the cloth hangs from the rod's middle
        public const int BannerWidth = RodWidth, BannerHeight = Hang + ClothHeight;

        // The 깃발대 building's poles (flagstand_N.png, 160×96): each stand's pole centre and the rod's middle line, in art
        // pixels from the picture's top-left. Stand 1 is the middle (tallest) pole, then the inner pair, then the outer.
        // Neighbouring flags almost touch: they are drawn back to front (PoleOrder), the middle last.
        public const int StandWidth = 160, StandHeight = 96;
        public static readonly Vector2Int[] Poles = { new Vector2Int(80, 8), new Vector2Int(50, 13), new Vector2Int(110, 13), new Vector2Int(20, 18), new Vector2Int(140, 18) };
        public static readonly int[] PoleOrder = { 3, 4, 1, 2, 0 };

        static readonly Dictionary<string, Sprite> loaded = new Dictionary<string, Sprite>();

        static Sprite Load(string name)
        {
            if (!loaded.TryGetValue(name, out var sprite)) loaded[name] = sprite = Resources.Load<Sprite>("SoulFlags/" + name);
            return sprite;
        }

        public static Sprite ClothOf(SoulFlagDef def) => def != null ? Load("flag_" + def.Id) : null;
        public static Sprite RodOf(SoulFlagDef def) => Load("flag_rod_" + Mathf.Clamp(def != null ? def.Grade : 0, 0, 3));

        // The flag as one picture (tooltips, the shops' big pictures): its cloth, or the stand-in's stat icon.
        public static Sprite Emblem(SoulFlagDef def) => def == null ? null : ClothOf(def) ?? SoulIconSet.Get(def.Icon) ?? SoulIconSet.Ui("trophy");

        // What the flag raises, as one icon (its first stat's; for the rest the icon it names).
        public static Sprite StatIcon(SoulFlagDef def)
        {
            if (def == null) return null;
            if (def.Stats.Length == 1) return SoulSheetKit.StatIcon(def.Stats[0].Stat) ?? SoulIconSet.Get(def.Icon);
            return SoulIconSet.Get(def.Icon) ?? (def.Stats.Length > 0 ? SoulSheetKit.StatIcon(def.Stats[0].Stat) : null) ?? SoulIconSet.Ui("trophy");
        }

        // Each effect line with its icon: a stat's own; 모든 주요 능력치, 반응, 피로, 컨디션 the flag's.
        public static List<(Sprite icon, string text)> Effects(SoulFlagDef def, SoulStatRules rules)
        {
            var texts = SoulFlags.EffectLines(def, rules);
            bool allMain = def.Stats.Length > 1 && texts.Count > 0 && texts.Count < def.Stats.Length + (def.React > 0 ? 1 : 0) + (def.Fatigue > 0 ? 1 : 0) + (def.ConditionCut > 0 ? 1 : 0);
            var list = new List<(Sprite, string)>();
            for (int i = 0; i < texts.Count; i++)
            {
                var icon = !allMain && i < def.Stats.Length ? SoulSheetKit.StatIcon(def.Stats[i].Stat) : null;
                list.Add((icon ?? SoulIconSet.Get(def.Icon) ?? StatIcon(def), texts[i]));
            }
            return list;
        }

        // The stat icon on a dark chip in a corner of a tile or card (corner: its anchor, (0,1) top-left).
        public static Image StatChip(RectTransform parent, SoulFlagDef def, float size, Vector2 corner, float inset = 5)
        {
            var chip = SoulUi.Panel("Stat", parent, new Color(0, 0, 0, .72f), true);
            chip.raycastTarget = false;
            var rect = chip.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = corner;
            rect.sizeDelta = new Vector2(size, size);
            rect.anchoredPosition = new Vector2(corner.x > .5f ? -inset : inset, corner.y > .5f ? -inset : inset);
            var icon = SoulUi.Icon(chip.transform, StatIcon(def), size - 8);
            SoulUi.Stretch(icon.rectTransform, 4);
            return chip;
        }

        // ── the banner ──

        // Rod over cloth in a box `scale` UI units an art pixel (BannerWidth × BannerHeight art pixels), anchored by its top
        // centre. wave: the cloth sways. Stand-in art when the drawn one is missing.
        public static RectTransform Banner(Transform parent, SoulFlagDef def, float scale, bool wave, bool dim = false)
        {
            var box = SoulUi.Rect("Banner", parent);
            box.anchorMin = box.anchorMax = box.pivot = new Vector2(.5f, 1);
            box.sizeDelta = new Vector2(BannerWidth, BannerHeight) * scale;
            var tint = new Color(1, 1, 1, dim ? .45f : 1);
            var cloth = ClothOf(def);
            // a GameObject of its own, not the UI pool's: a graphic added to a pooled rect outlives its renderer when the
            // pool takes the rect back (MissingComponentException: no CanvasRenderer on "Cloth"). Unpooled, it is
            // destroyed with the banner.
            var clothArea = (RectTransform)new GameObject("Cloth", typeof(RectTransform), typeof(CanvasRenderer)).transform;
            clothArea.SetParent(box, false);
            clothArea.anchorMin = clothArea.anchorMax = clothArea.pivot = new Vector2(.5f, 1);
            clothArea.anchoredPosition = new Vector2(0, -Hang * scale);
            clothArea.sizeDelta = new Vector2(ClothWidth, ClothHeight) * scale;
            if (cloth == null) StandIn(clothArea, def, ClothWidth * scale, dim);
            else if (wave)
            {
                var graphic = clothArea.gameObject.AddComponent<SoulFlagCloth>();
                graphic.Sprite = cloth;
                graphic.color = tint;
            }
            else
            {
                var image = clothArea.gameObject.AddComponent<Image>();
                image.sprite = cloth;
                image.color = tint;
                image.raycastTarget = false;
            }
            var rod = SoulUi.Icon(box, RodOf(def), 10, "Rod");
            rod.preserveAspect = false;
            rod.raycastTarget = false;
            rod.color = tint;
            rod.enabled = rod.sprite != null;
            var rect = rod.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, 1);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(RodWidth, RodHeight) * scale;
            return box;
        }

        // A banner fitted into a box (centred, whole art pixels when it can be).
        public static RectTransform FitBanner(RectTransform box, SoulFlagDef def, bool wave, bool dim = false, float room = 1)
        {
            var size = box.rect.size;
            return FitBanner(box, def, size, wave, dim, room);
        }

        public static RectTransform FitBanner(Transform box, SoulFlagDef def, Vector2 size, bool wave, bool dim = false, float room = 1)
        {
            float scale = Mathf.Min(size.x / BannerWidth, size.y / BannerHeight) * room;
            if (scale >= 1) scale = Mathf.Floor(scale * 2) / 2; // keeps the pixels even
            var banner = Banner(box, def, scale, wave, dim);
            banner.anchorMin = banner.anchorMax = banner.pivot = new Vector2(.5f, .5f);
            banner.anchoredPosition = Vector2.zero;
            return banner;
        }

        // A tile with the flag on it (grade frame); dim: not won yet.
        public static RectTransform Tile(Transform parent, SoulFlagDef def, float size, bool selected = false, bool dim = false, UnityAction onClick = null, string badge = null)
        {
            var tile = SoulKit.Tile(parent, null, size, SoulFlags.GradeColor(def), badge, selected: selected, dim: false, onClick: onClick);
            var holder = SoulUi.Rect("Flag", tile);
            SoulUi.Stretch(holder, Mathf.Max(6, size * .07f));
            float inner = Mathf.Max(80, size) - 2 * Mathf.Max(6, size * .07f);
            FitBanner(holder, def, new Vector2(inner, inner), false, dim);
            holder.SetSiblingIndex(1); // over the (empty) icon, under the outline and the badge
            var chip = StatChip(tile, def, Mathf.Max(30, Mathf.Max(80, size) * .3f), new Vector2(0, 1));
            if (dim) chip.color = new Color(0, 0, 0, .5f);
            return tile;
        }

        // ── the stand-in (no drawn art) ──

        const int Width = 64, Height = 80;
        static Sprite cloth;

        // A plain cloth with a swallowtail, its sides a little shaded (white: tinted in the grade's colour).
        static Sprite Cloth
        {
            get
            {
                if (cloth != null) return cloth;
                var texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                var pixels = new Color32[Width * Height];
                for (int y = 0; y < Height; y++)
                    for (int x = 0; x < Width; x++)
                    {
                        byte v = 0, a = 0;
                        float notch = (20 - y) * 1.3f; // the swallowtail
                        if (!(y < 20 && Mathf.Abs(x + .5f - Width / 2f) < notch))
                        {
                            float edge = Mathf.Min(x, Width - 1 - x);
                            v = (byte)(edge < 3 ? 190 : 255);
                            a = 255;
                        }
                        pixels[y * Width + x] = new Color32(v, v, v, a);
                    }
                texture.SetPixels32(pixels);
                texture.Apply();
                cloth = Sprite.Create(texture, new Rect(0, 0, Width, Height), new Vector2(.5f, .5f), 100);
                cloth.name = "FlagCloth";
                return cloth;
            }
        }

        static void StandIn(RectTransform area, SoulFlagDef def, float width, bool dim)
        {
            var color = def != null ? SoulFlags.GradeColor(def) : SoulUi.PanelBorder;
            var image = area.gameObject.AddComponent<Image>();
            image.sprite = Cloth;
            image.raycastTarget = false;
            image.color = new Color(color.r * .8f, color.g * .8f, color.b * .8f, dim ? .45f : 1f);
            if (def == null) return;
            var emblem = SoulUi.Icon(area, SoulIconSet.Get(def.Icon) ?? SoulIconSet.Ui("trophy"), width * .55f, "Emblem");
            var rect = emblem.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .6f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(width * .55f, width * .55f);
            emblem.color = new Color(.08f, .07f, .1f, dim ? .45f : .9f);
            emblem.raycastTarget = false;
        }

        // ── words ──

        // What a flag tells in a tooltip or a side panel: what it does, how it is won (or where it is sold).
        public static List<SoulLine> Lines(SoulFlagDef def, SoulCampaign c)
        {
            var lines = new List<SoulLine>();
            foreach (var (icon, effect) in Effects(def, c.Rules)) lines.Add(new SoulLine(icon, SoulUi.Colored(effect, Color.white)));
            string how = SoulFlags.Sold(def) ? $"{def.Condition}에서만 판매" : def.Condition;
            lines.Add(new SoulLine(null, SoulUi.Colored(how, SoulUi.SubText)));
            return lines;
        }

        public static string Subtitle(SoulFlagDef def) => $"{SoulUi.Colored(SoulFlags.GradeName(def), SoulFlags.GradeColor(def))} 깃발";
    }
}
