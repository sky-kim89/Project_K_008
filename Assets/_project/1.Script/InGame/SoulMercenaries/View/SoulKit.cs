using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SoulMercenaries
{
    // Building blocks of the village screens: pictures first, words on hover. A body splits into the main area
    // (grids of tiles and cards that fill the width) and a side panel (what is selected, and what to do with it).
    public static class SoulKit
    {
        public static readonly Color PaneDark = new Color(.066f, .075f, .094f, .93f);
        public static readonly Color CardBg = new Color(.118f, .133f, .165f, 1f); // opaque: a frame colour behind would tint it (linear blending)
        public static readonly Color Empty = new Color(.24f, .26f, .30f);
        public static readonly Color NatureColor = new Color(.55f, .85f, .95f); // 성향 (SoulTemper)

        // main (flexible) | side (fixed width, right)
        public static (RectTransform main, RectTransform side) Split(RectTransform body, float sideWidth = 640, float gap = 16)
        {
            var main = SoulUi.Rect("Main", body);
            SoulUi.Place(main, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-sideWidth - gap, 0));
            var side = SoulUi.Rect("Side", body);
            SoulUi.Place(side, new Vector2(1, 0), Vector2.one, new Vector2(-sideWidth, 0), Vector2.zero);
            return (main, side);
        }

        // A scrolling column filling the area; returns where content goes.
        public static RectTransform Scroll(RectTransform area, float padding = 4)
        {
            var content = SoulUi.Scroll(area, out var scroll);
            SoulUi.Stretch((RectTransform)scroll.transform);
            var layout = content.GetComponent<VerticalLayoutGroup>();
            if (layout != null) layout.padding = new RectOffset((int)padding, (int)padding + 8, (int)padding, (int)padding);
            return content;
        }

        // A row that slides sideways (drag it, or turn the wheel): fixed-size cards side by side filling the area's
        // height. Returns where the cards go.
        public static RectTransform Slider(RectTransform area, float spacing, out ScrollRect scroll)
        {
            var root = SoulUi.Rect("Slider", area);
            SoulUi.Stretch(root);
            scroll = root.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = true;
            scroll.vertical = false; // the wheel then slides it sideways
            scroll.scrollSensitivity = 40;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            var viewport = SoulUi.Rect("Viewport", root);
            SoulUi.Stretch(viewport);
            viewport.gameObject.AddComponent<RectMask2D>();
            viewport.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0); // receives drag/scroll
            var content = SoulUi.Rect("Content", viewport);
            content.anchorMin = Vector2.zero;
            content.anchorMax = new Vector2(0, 1);
            content.pivot = new Vector2(0, .5f);
            content.offsetMin = content.offsetMax = Vector2.zero;
            SoulUi.Horizontal(content.gameObject, spacing).childAlignment = TextAnchor.MiddleLeft;
            content.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewport;
            scroll.content = content;
            return content;
        }

        // The side panel: a dark card with its own scroll.
        public static RectTransform Side(RectTransform side)
        {
            var panel = SoulUi.Panel("Panel", side, SoulUi.PanelBg, true).rectTransform;
            SoulUi.Stretch(panel);
            var content = Scroll(panel, 14);
            content.GetComponent<VerticalLayoutGroup>().spacing = 10;
            return content;
        }

        // The side panel with a row pinned under its scroll (the panel's action buttons stay in view). No height: no row.
        public static RectTransform Side(RectTransform side, float footHeight, out RectTransform foot)
        {
            foot = null;
            if (footHeight <= 0) return Side(side);
            var panel = SoulUi.Panel("Panel", side, SoulUi.PanelBg, true).rectTransform;
            SoulUi.Stretch(panel);
            var area = SoulUi.Rect("Area", panel);
            SoulUi.Place(area, Vector2.zero, Vector2.one, new Vector2(0, footHeight + 24), Vector2.zero);
            var content = Scroll(area, 14);
            content.GetComponent<VerticalLayoutGroup>().spacing = 10;
            foot = SoulUi.Row(panel, footHeight, 10);
            SoulUi.Place(foot, Vector2.zero, new Vector2(1, 0), new Vector2(18, 14), new Vector2(-18, 14 + footHeight));
            return content;
        }

        // A short title with an optional count beside it — no explanations. Returns the row (room for a button).
        public static RectTransform Section(Transform parent, string title, string count = null)
        {
            var row = SoulUi.Row(parent, 52, 14);
            var label = SoulUi.Text(row, title, 23, SoulUi.SectionLbl, TextAlignmentOptions.BottomLeft); // the dungeon popup's title colour
            label.fontStyle = FontStyles.Bold;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Layout(label.gameObject, -1, -1);
            if (count != null)
            {
                var small = SoulUi.Text(row, count, 18, SoulUi.SubText, TextAlignmentOptions.BottomLeft);
                small.textWrappingMode = TextWrappingModes.NoWrap;
                SoulUi.Layout(small.gameObject, -1, -1, 1);
            }
            return row;
        }

        public static RectTransform Grid(Transform parent, Vector2 cell, float spacing = 8)
        {
            cell = new Vector2(Mathf.Max(80, cell.x), Mathf.Max(cell.x == cell.y ? 80 : 72, cell.y));
            var grid = SoulUi.Flow(parent, cell, spacing);
            return grid;
        }

        // Cells that fill the width: as many columns as fit at minWidth (or just `columns`), no gap left at the end.
        public static RectTransform FitGrid(Transform parent, float minWidth, float height, float spacing = 8, int columns = 0)
        {
            var flow = SoulUi.Rect("Flow", parent);
            Fit(flow.gameObject, minWidth, height, spacing, columns);
            return flow;
        }

        // Square tiles that fill the width the same way.
        public static RectTransform TileGrid(Transform parent, float minSize, float spacing = 8, int columns = 0)
        {
            var flow = FitGrid(parent, minSize, minSize, spacing, columns);
            flow.GetComponent<SoulFitGrid>().Square = true;
            return flow;
        }

        public static SoulFitGrid Fit(GameObject target, float minWidth, float height, float spacing = 8, int columns = 0)
        {
            var grid = target.AddComponent<SoulFitGrid>();
            grid.MinWidth = minWidth;
            grid.Columns = columns;
            grid.cellSize = new Vector2(minWidth, height);
            grid.spacing = new Vector2(spacing, spacing);
            return grid;
        }

        // A square tile: icon in a frame (grade colour), an optional badge (count, price, level) in the corner.
        public static RectTransform Tile(Transform parent, Sprite icon, float size, Color frame, string badge = null, Color? badgeColor = null,
            bool selected = false, bool dim = false, UnityAction onClick = null, float pad = 7)
        {
            size = Mathf.Max(80, size);
            var box = SoulUi.Framed("Tile", parent, SoulUi.Inset, frame, selected ? 3 : 2);
            SoulUi.Layout(box.gameObject, size, size);
            var image = SoulUi.Icon(box, icon, size - 2 * pad);
            SoulUi.Stretch(image.rectTransform, pad); // pad: the icon's margin inside the frame (detailed art: small)
            if (dim)
            {
                // unusable: a dark veil over the whole tile, frame included, so it never reads as dark art
                var veil = SoulUi.Panel("Dim", box, new Color(0, 0, 0, .62f), true);
                veil.raycastTarget = false;
                SoulUi.Stretch(veil.rectTransform);
            }
            if (selected)
            {
                // chosen: an accent outline (four thin bars) inside the (grade) frame, so the grade still shows
                const float inset = 4, width = 3;
                foreach (var (min, max, from, to) in new[]
                {
                    (new Vector2(0, 1), new Vector2(1, 1), new Vector2(inset, -inset - width), new Vector2(-inset, -inset)),
                    (new Vector2(0, 0), new Vector2(1, 0), new Vector2(inset, inset), new Vector2(-inset, inset + width)),
                    (new Vector2(0, 0), new Vector2(0, 1), new Vector2(inset, inset), new Vector2(inset + width, -inset)),
                    (new Vector2(1, 0), new Vector2(1, 1), new Vector2(-inset - width, inset), new Vector2(-inset, -inset)),
                })
                {
                    var bar = SoulUi.Panel("Chosen", box, SoulUi.Accent, true);
                    bar.raycastTarget = false;
                    SoulUi.Place(bar.rectTransform, min, max, from, to);
                }
            }
            image.color = new Color(1, 1, 1, dim ? .5f : 1f);
            if (badge != null && badge.Length > 2 && badge.StartsWith("Lv") && int.TryParse(badge.Substring(2), out int level))
                SoulSheetKit.LevelPill(box, level, 0, 26, badgeColor); // a level: the same snug pill as every other tile's
            else if (!string.IsNullOrEmpty(badge))
            {
                var pill = SoulUi.Panel("Badge", box, new Color(0, 0, 0, .78f), true);
                pill.raycastTarget = false;
                var text = SoulUi.Text(pill.transform, badge, 16, badgeColor ?? Color.white, TextAlignmentOptions.Center);
                text.fontStyle = FontStyles.Bold;
                text.textWrappingMode = TextWrappingModes.NoWrap;
                SoulUi.Stretch(text.rectTransform);
                float width = SoulUi.PillWidth(text, badge, 14, 26, box.rect.width > 10 ? box.rect.width - 6 : 9999);
                SoulUi.Place(pill.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-3 - width, 3), new Vector2(-3, 40));
            }
            if (onClick != null)
            {
                var button = SoulUi.Clickable(box.gameObject);
                var colors = button.colors;
                colors.highlightedColor = new Color(1.2f, 1.2f, 1.2f);
                button.colors = colors;
                button.onClick.AddListener(onClick);
            }
            return box;
        }

        // Icon + number (the name is in the tooltip).
        public static RectTransform IconValue(Transform parent, Sprite icon, string value, Color color, float height = 36)
        {
            var chip = SoulUi.Chip(parent, icon, value, color, height);
            chip.GetComponent<Image>().raycastTarget = true;
            return chip;
        }

        public static Button Action(Transform parent, string label, Color color, bool enabled, UnityAction onClick, float height = 52, Sprite icon = null)
        {
            var button = SoulUi.Button(parent, label, enabled ? color : SoulUi.TabInactive, onClick, 20, icon);
            button.interactable = enabled;
            SoulUi.Layout(button.gameObject, -1, height);
            return button;
        }

        // The monster's baked picture (SoulMonsterData.Portrait, one sheet for all): sprite-library monsters are cut
        // to their body and drawn whole; part-built ones (goblins) are a full frame, zoomed onto the body like the
        // mercenary portraits. No picture: the soul orb.
        public static void MonsterPicture(RectTransform box, SoulMonsterData monster, float size)
        {
            var sprite = monster != null ? monster.Portrait : null;
            if (sprite != null && !monster.UseMonsterSprite)
            {
                box.gameObject.AddComponent<RectMask2D>();
                var face = SoulUi.Icon(box, sprite, 10, "Sprite");
                face.rectTransform.anchorMin = face.rectTransform.anchorMax = new Vector2(.5f, 0);
                face.rectTransform.pivot = new Vector2(.5f, 0);
                // the body is about 22 of the frame's 64 pixels, its feet 7 up: that much fills the box, feet at the bottom
                float frame = size * 64f / 22f;
                face.rectTransform.sizeDelta = new Vector2(frame, frame);
                face.rectTransform.anchoredPosition = new Vector2(0, -frame * 7f / 64f + size * .04f);
                return;
            }
            var icon = SoulUi.Icon(box, sprite ?? SoulIconSet.Ui("soul"), 10);
            SoulUi.Stretch(icon.rectTransform, 3);
        }

        // The monster as big as it stands in the world, one scale for every kind (user 2026-12-04: the 도감 drew a slime
        // as big as a golem): `pixel` UI points a sprite pixel, sized by its height and build as SoulUnitView draws it,
        // a boss by its WorldWidth; only what would not fit in `room` shrinks (the bosses). Feet on the box's bottom.
        public static void MonsterFigure(RectTransform box, SoulMonsterData monster, float pixel, Vector2 room)
        {
            var sprite = monster != null ? monster.Portrait : null;
            if (sprite == null) { MonsterPicture(box, monster, Mathf.Min(room.x, room.y)); return; }
            box.gameObject.AddComponent<RectMask2D>();
            var rect = sprite.rect;
            var shape = SoulUnitView.BodyShape(monster.Height, monster.Weight);
            Vector2 drawn, body;
            float feet = 0;
            if (monster.BossVisual != null)
            {
                // the world width spans the whole frame; the baked picture is cut to the body, about four fifths of it
                float width = monster.BossVisual.WorldWidth * .8f * 16f / SoulUnitView.BaseScale * pixel;
                drawn = body = new Vector2(width, width * rect.height / Mathf.Max(1, rect.width));
            }
            else if (monster.UseMonsterSprite)
                drawn = body = new Vector2(rect.width * shape.x * shape.y, rect.height * shape.x) * pixel;
            else
            {
                // a whole 64-pixel frame: the body about 34 wide and 26 tall of it, the feet 7 up
                drawn = new Vector2(64 * shape.x * shape.y, 64 * shape.x) * pixel;
                body = new Vector2(34 * shape.x * shape.y, 26 * shape.x) * pixel;
                feet = 7 * shape.x * pixel;
            }
            float fit = Mathf.Min(1f, room.x / body.x, room.y / body.y);
            var image = SoulUi.Icon(box, sprite, 10, "Sprite");
            image.preserveAspect = false;
            var figure = image.rectTransform;
            figure.anchorMin = figure.anchorMax = figure.pivot = new Vector2(.5f, 0);
            figure.sizeDelta = drawn * fit;
            figure.anchoredPosition = new Vector2(0, 4 - feet * fit);
        }

        // Something that can be done now (a guild node to raise …): a round red dot on the top-right corner.
        public static Image NoticeDot(RectTransform parent, float size, float inset = 4)
        {
            var dot = SoulUi.Panel("NoticeDot", parent, new Color(.92f, .2f, .18f, 1f), true);
            SoulUi.Round(dot, 20f / size); // radius = half the size: a circle
            dot.raycastTarget = false;
            var r = dot.rectTransform;
            r.anchorMin = r.anchorMax = r.pivot = Vector2.one;
            r.sizeDelta = new Vector2(size, size);
            r.anchoredPosition = new Vector2(size / 2 - inset, size / 2 - inset);
            r.SetAsLastSibling();
            return dot;
        }

        // The mercenary's job as a small badge in its portrait's top-left corner, the same on every popup (corner: only
        // the battle HUD's cards, whose top-left holds the leader's crown).
        public static Image JobBadge(RectTransform portrait, SoulMercenary hero, float size, Vector2? at = null)
        {
            var corner = at ?? new Vector2(0, 1);
            var sprite = hero != null ? SoulIconSet.Job(hero.Job) : null;
            if (sprite == null) return null;
            var badge = SoulUi.Icon(portrait, sprite, size, "Job");
            var rect = badge.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = corner;
            rect.anchoredPosition = new Vector2(corner.x < .5f ? 2 : -2, corner.y < .5f ? 2 : -2);
            rect.sizeDelta = new Vector2(size, size);
            var layout = badge.GetComponent<LayoutElement>();
            if (layout != null) layout.ignoreLayout = true;
            return badge;
        }

        // A small picture of a soul for icons in lines and tooltip titles (the baked portrait, else the orb).
        public static Sprite SoulIcon(SoulData soul) => soul != null && soul.Source != null && soul.Source.Portrait != null ? soul.Source.Portrait : SoulIconSet.Ui("soul");

        // A soul as a tile: its monster's picture in the frame (badge, selection and dimming as any tile).
        public static RectTransform SoulTile(Transform parent, SoulData soul, float size, Color frame, string badge = null, Color? badgeColor = null,
            bool selected = false, bool dim = false, UnityAction onClick = null)
        {
            var tile = Tile(parent, null, size, frame, badge, badgeColor, selected, dim, onClick);
            var picture = SoulUi.Rect("Picture", tile);
            SoulUi.Stretch(picture, 5);
            var icon = tile.Find("Icon");
            picture.SetSiblingIndex(icon != null ? icon.GetSiblingIndex() + 1 : 1); // under the badge and the selection bars
            MonsterPicture(picture, soul != null ? soul.Source : null, size - 10);
            if (dim) foreach (var image in picture.GetComponentsInChildren<Image>()) image.color = new Color(1, 1, 1, .3f);
            return tile;
        }

        // Sold: a dark veil over the card and a slanted red 품절 stamp (shops keep sold goods in their place).
        public static void SoldStamp(RectTransform card)
        {
            var shade = SoulUi.Panel("Sold", card, new Color(0, 0, 0, .55f), true);
            shade.raycastTarget = false;
            SoulUi.Stretch(shade.rectTransform, 2);
            var stamp = SoulUi.Framed("Stamp", card, new Color(.16f, .04f, .04f, .92f), SoulUi.Bad, 4);
            stamp.anchorMin = stamp.anchorMax = new Vector2(.5f, .55f);
            stamp.sizeDelta = new Vector2(150, 64);
            stamp.localRotation = Quaternion.Euler(0, 0, 14);
            var word = SoulUi.Text(stamp, "품절", 30, SoulUi.Bad, TextAlignmentOptions.Center);
            word.fontStyle = FontStyles.Bold;
            SoulUi.Stretch(word.rectTransform);
        }

        // A soul's grade, top-left, worded ("3등급") so it never reads as the bottom-right count badge.
        public static void GradeTag(RectTransform tile, int grade)
        {
            var pill = SoulUi.Panel("Grade", tile, new Color(0, 0, 0, .78f), true);
            pill.raycastTarget = false;
            var text = SoulUi.Text(pill.transform, $"{grade}등급", 15, SoulUi.Soul, TextAlignmentOptions.Center);
            text.fontSize = 17; // (Text lifts anything under 28: this one must fit its pill)
            text.fontStyle = FontStyles.Bold;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Stretch(text.rectTransform);
            // as wide as the word as shown ("Grade 8"), within the tile
            float width = SoulUi.PillWidth(text, $"{grade}등급", 12, 54, tile.rect.width > 10 ? tile.rect.width - 6 : 120);
            SoulUi.Place(pill.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(3, -27), new Vector2(3 + width, -3));
        }

        // Filled / empty dots (wounds, levels).
        public static void Pips(Transform parent, int filled, int max, Color on, Color off, float size = 12)
        {
            var row = SoulUi.Row(parent, size, 3);
            for (int i = 0; i < max; i++)
            {
                var dot = SoulUi.Panel("Pip", row, i < filled ? on : off, true);
                dot.raycastTarget = false;
                SoulUi.Layout(dot.gameObject, size, size);
            }
        }

        // Tooltip-style lines, drawn inline in a panel (the side panel's details).
        public static void Lines(Transform parent, IEnumerable<SoulLine> lines)
        {
            foreach (var line in lines)
            {
                if (line.Header)
                {
                    var header = SoulUi.Text(parent, line.Text, 18, SoulUi.Accent, TextAlignmentOptions.BottomLeft);
                    header.fontStyle = FontStyles.Bold;
                    SoulUi.Layout(header.gameObject, -1, 44);
                    continue;
                }
                var row = SoulUi.Rect("Line", parent);
                var layout = SoulUi.Horizontal(row.gameObject, 8);
                layout.childAlignment = TextAnchor.UpperLeft;
                layout.childForceExpandHeight = false;
                if (line.Icon != null) SoulUi.Icon(row, line.Icon, 36);
                var text = SoulUi.Text(row, line.Text, 18, line.Icon == null ? SoulUi.SubText : Color.white, TextAlignmentOptions.TopLeft);
                SoulUi.Layout(text.gameObject, -1, -1, 1);
                if (string.IsNullOrEmpty(line.Right)) continue;
                var note = SoulUi.Text(row, line.Right, 18, Color.white, TextAlignmentOptions.TopRight); // a comparison against the right edge (▲3)
                note.fontStyle = FontStyles.Bold;
                note.textWrappingMode = TextWrappingModes.NoWrap;
                SoulUi.Layout(note.gameObject, 150, -1);
            }
        }

        // A big header for the side panel: icon or portrait on the left, title and a subtitle.
        public static RectTransform Header(Transform parent, RectTransform picture, string title, string subtitle)
        {
            var row = SoulUi.Row(parent, 144, 18);
            if (picture != null) picture.SetParent(row, false);
            var texts = SoulUi.Rect("Texts", row);
            SoulUi.Vertical(texts.gameObject, 2);
            SoulUi.Layout(texts.gameObject, -1, -1, 1);
            var name = SoulUi.Text(texts, title, 26, Color.white, TextAlignmentOptions.BottomLeft);
            name.fontStyle = FontStyles.Bold;
            // a long name (translated gear: "Armure de chevalier lourd de bronze …") takes two lines, a little smaller
            name.fontSizeMax = name.fontSize;
            name.fontSizeMin = 20;
            name.enableAutoSizing = true;
            name.maxVisibleLines = 2;
            name.lineSpacing = -16;
            name.overflowMode = TextOverflowModes.Ellipsis;
            SoulUi.Layout(name.gameObject, -1, 58);
            var sub = SoulUi.Text(texts, subtitle, 17, SoulUi.SubText, TextAlignmentOptions.TopLeft);
            // a long subtitle (gear: kind · weight · every stat, longer translated) shrinks to its three lines'
            //   room instead of running into what is under the header
            sub.fontSizeMax = sub.fontSize;
            sub.fontSizeMin = 16;
            sub.enableAutoSizing = true;
            sub.overflowMode = TextOverflowModes.Ellipsis;
            SoulUi.Layout(sub.gameObject, -1, 80);
            return row;
        }

        // ── drag & drop ──────────────────────────────────────────

        public static void Draggable(Component target, string payload, Sprite icon, Action droppedOutside = null)
        {
            var source = target.gameObject.AddComponent<SoulDragSource>();
            source.Payload = payload;
            source.Icon = icon;
            source.DroppedOutside = droppedOutside;
        }

        public static void DropZone(Component target, Func<string, bool> accept)
        {
            var graphic = target.GetComponent<Graphic>();
            if (graphic != null) graphic.raycastTarget = true;
            target.gameObject.AddComponent<SoulDropTarget>().Accept = accept;
        }
    }

    // Drag a tile: a ghost of its icon follows the pointer; letting go over a drop zone hands the payload over.
    public sealed class SoulDragSource : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public string Payload;
        public Sprite Icon;
        public Action DroppedOutside;
        static Canvas layer;
        Image ghost;

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (layer == null) layer = SoulUi.OverlayCanvas("SoulDragLayer", 400);
            ghost = SoulUi.Icon(layer.transform, Icon, 72, "Ghost");
            ghost.color = new Color(1, 1, 1, .85f);
            ghost.raycastTarget = false;
            SoulTooltip.Hide();
            Move(eventData);
        }

        public void OnDrag(PointerEventData eventData) => Move(eventData);

        void Move(PointerEventData eventData)
        {
            if (ghost == null) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)layer.transform, eventData.position, null, out var local);
            ghost.rectTransform.anchoredPosition = local;
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (ghost != null) Destroy(ghost.gameObject);
            var hit = eventData.pointerCurrentRaycast.gameObject;
            var zone = hit != null ? hit.GetComponentInParent<SoulDropTarget>() : null;
            if (zone != null && zone.Accept != null && zone.Accept(Payload)) return;
            DroppedOutside?.Invoke();
        }
    }

    public sealed class SoulFitGrid : GridLayoutGroup
    {
        public float MinWidth;
        public int Columns; // 0: as many as fit
        public bool Square; // as tall as wide

        public override void SetLayoutHorizontal()
        {
            float room = rectTransform.rect.width - padding.horizontal, gap = spacing.x;
            int columns = Columns > 0 ? Columns : Mathf.Max(1, Mathf.FloorToInt((room + gap) / (MinWidth + gap)));
            if (room > 0) m_CellSize.x = (room - gap * (columns - 1)) / columns - .01f; // (the base counts whole columns)
            if (room > 0 && Square) m_CellSize.y = m_CellSize.x;
            base.SetLayoutHorizontal();
        }
    }

    public sealed class SoulDropTarget : MonoBehaviour
    {
        public Func<string, bool> Accept;
    }

    // The pieces of the dungeon's mercenary popup (SoulMercenaryPopup), the layout the user finds easiest to read:
    // the six main stats as big tiles (icon, coloured name, number), other stats as icon · name · value rows,
    // talents / skills / passives / souls as icon tiles (the name and the rest on hover), and every stat in four
    // grouped columns. The village's mercenary sheets are built from the same pieces.
    public static class SoulSheetKit
    {
        public static readonly StatType[] MainStats = { StatType.Strength, StatType.Vitality, StatType.Agility, StatType.Magic, StatType.Will, StatType.Luck };
        public static readonly StatType[] KeyStats = { StatType.Attack, StatType.Armor, StatType.ActionSpeed, StatType.MoveSpeed, StatType.Accuracy, StatType.Evasion, StatType.PhysicalResist, StatType.MagicResist, StatType.SpellPower, StatType.MpRegen, StatType.CritChance, StatType.CritDamage };
        static readonly StatType[] OtherUpperStats = { StatType.Durability, StatType.AntiMagic, StatType.Regeneration, StatType.Recovery };
        static readonly StatType[] ResourceStats = { StatType.MaxHp, StatType.MaxStamina, StatType.MaxMp, StatType.HpRegen, StatType.StaminaRegen, StatType.MpRegen, StatType.ManaRegenRate };
        static readonly StatType[] OffenseStats = { StatType.Attack, StatType.SpellPower, StatType.Accuracy, StatType.ActionSpeed, StatType.CritChance, StatType.CritDamage, StatType.PatternCostReduce, StatType.FreePatternChance, StatType.ExecuteBonus };
        static readonly StatType[] DefenseStats = { StatType.Armor, StatType.PhysicalResist, StatType.MagicResist, StatType.Evasion, StatType.KnockbackResist, StatType.Threat };
        static readonly StatType[] BodyStats = { StatType.MoveSpeed, StatType.BodyWeight };
        static readonly StatType[] ResistStats = { StatType.BleedResist, StatType.PoisonResist, StatType.BurnResist, StatType.ChillResist, StatType.FearResist, StatType.StunResist, StatType.PetrifyResist, StatType.DownResist };
        static readonly StatType[] ElementAttackStats = { StatType.FireAttack, StatType.ColdAttack, StatType.LightningAttack, StatType.EarthAttack, StatType.WindAttack, StatType.ToxicAttack };
        static readonly StatType[] ElementResistStats = { StatType.FireResist, StatType.ColdResist, StatType.LightningResist, StatType.EarthResist, StatType.WindResist, StatType.ToxicResist };

        public static readonly Vector2 StatTileSize = new Vector2(304, 96), StatRowSize = new Vector2(304, 64);
        public const float AbilityTile = 84;
        static readonly Color NoteColor = new Color(.55f, .58f, .64f);

        // ── stats ────────────────────────────────────────────────

        // hero: asked when the tooltip opens (a sheet built once and pointed at another mercenary later)
        public static void AttachStat(Component target, Func<SoulMercenary> hero, StatType stat, SoulStatRules rules)
            => SoulTooltip.Attach(target, () => StatIcon(stat),
                () => $"{SoulDescribe.StatName(rules, stat)} {SoulDescribe.Value(stat, SoulDescribe.CombatValue(hero(), stat))}",
                () => HeroStatPipeline.IsUpper(stat) ? SoulDescribe.UpperTooltip(hero(), stat, rules) : SoulDescribe.CombatTooltip(hero(), stat, rules));

        // A main stat: big icon, its name in its colour, the number under it.
        public static RectTransform StatTile(Transform parent, SoulMercenary hero, StatType stat, SoulStatRules rules)
        {
            var tile = SoulUi.Panel("Stat", parent, SoulUi.SlotBg, true);
            tile.raycastTarget = true;
            var icon = SoulUi.Icon(tile.transform, SoulIconSet.Stat(stat), 56);
            SoulUi.Place(icon.rectTransform, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(12, -28), new Vector2(68, 28));
            var label = SoulUi.Text(tile.transform, SoulDescribe.StatName(rules, stat), 20, SoulDescribe.StatColor(rules, stat), TextAlignmentOptions.BottomLeft);
            SoulUi.Place(label.rectTransform, new Vector2(0, .5f), Vector2.one, new Vector2(80, 0), new Vector2(-8, -8));
            var number = SoulUi.Text(tile.transform, $"{hero.Stats.Total(stat):0.#}", 32, Color.white, TextAlignmentOptions.TopLeft);
            number.fontStyle = FontStyles.Bold;
            SoulUi.FitLine(number, 24); // 21.6 on a narrow tile: smaller, never broken over two lines
            SoulUi.Place(number.rectTransform, Vector2.zero, new Vector2(1, .5f), new Vector2(80, 4), new Vector2(-8, 0));
            AttachStat(tile, () => hero, stat, rules);
            return tile.rectTransform;
        }

        // icon · name · value in one row, the calculation on hover. large: the 상세 스탯 grid (read and tapped on a phone)
        public static RectTransform StatRow(Transform parent, SoulMercenary hero, StatType stat, SoulStatRules rules, bool large = false)
        {
            float amount = SoulDescribe.CombatValue(hero, stat);
            var row = SoulUi.Panel("Row", parent, SoulUi.SlotBg, true);
            row.raycastTarget = true;
            var layout = SoulUi.Horizontal(row.gameObject, large ? 10 : 8);
            layout.padding = large ? new RectOffset(8, 14, 4, 4) : new RectOffset(6, 12, 3, 3);
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childForceExpandHeight = false;
            SoulUi.Icon(row.transform, StatIcon(stat), large ? 36 : 28);
            var name = SoulUi.Text(row.transform, SoulDescribe.StatName(rules, stat), large ? 22 : 18, HeroStatPipeline.IsUpper(stat) ? SoulDescribe.StatColor(rules, stat) : SoulUi.SubText);
            // a long translated name ("Atténuation physique") folds onto a second line, a little smaller if it must, instead of "…"
            name.textWrappingMode = TextWrappingModes.Normal;
            name.maxVisibleLines = 2;
            name.lineSpacing = -18;
            name.fontSizeMax = name.fontSize;
            name.fontSizeMin = large ? 16 : 14;
            name.enableAutoSizing = true;
            SoulUi.Layout(name.gameObject, -1, -1, 1);
            var value = SoulUi.Text(row.transform, SoulDescribe.Value(stat, amount), large ? 25 : 20, Mathf.Approximately(amount, 0) ? new Color(.42f, .45f, .50f) : Color.white, TextAlignmentOptions.MidlineRight);
            value.fontStyle = FontStyles.Bold;
            value.textWrappingMode = TextWrappingModes.NoWrap;
            // the number keeps its width; the name gets the rest (two lines, then "…" as the last resort)
            SoulUi.Layout(value.gameObject, Mathf.Ceil(value.GetPreferredValues(value.text).x) + 2, -1, 0);
            name.overflowMode = TextOverflowModes.Ellipsis;
            // ellipsis also hides a line taller than its box (the Hangul fallback font stands taller than its size):
            // the text area reaches a little past the row's padding
            name.margin = new Vector4(0, -4, 0, -4);
            AttachStat(row, () => hero, stat, rules);
            return row.rectTransform;
        }

        // Not every detail stat has its own icon; borrow the closest one so rows stay aligned and readable.
        public static Sprite StatIcon(StatType stat)
        {
            var icon = SoulIconSet.Stat(stat);
            if (icon != null) return icon;
            switch (stat)
            {
                case StatType.HpRegen: return SoulIconSet.Stat(StatType.MaxHp);
                case StatType.StaminaRegen: return SoulIconSet.Stat(StatType.MaxStamina);
                case StatType.MpRegen: return SoulIconSet.Stat(StatType.MaxMp);
                case StatType.BleedResist: return SoulIconSet.Status(SoulStatus.Bleed);
                case StatType.PoisonResist: return SoulIconSet.Status(SoulStatus.Poison);
                case StatType.BurnResist: return SoulIconSet.Status(SoulStatus.Burn);
                case StatType.ChillResist: return SoulIconSet.Status(SoulStatus.Chill);
                case StatType.FearResist: return SoulIconSet.Status(SoulStatus.Fear);
                case StatType.StunResist: return SoulIconSet.Status(SoulStatus.Stun);
                case StatType.PetrifyResist: return SoulIconSet.Status(SoulStatus.Petrify);
                default: return SoulIconSet.Ui("base");
            }
        }

        const float DetailCell = 330, DetailRow = 54; // a 상세 스탯 row: as many a line as fit at this width

        // Every stat, grouped by what it is for (the 상세 스탯 view) — added to a scroll list. Each group runs across the
        // whole width, its rows in a grid that fills it: big enough to read and tap on a phone, read left to right.
        public static void Details(Transform list, SoulMercenary hero, SoulStatRules rules)
        {
            Group(list, hero, rules, "기본 스탯", Join(MainStats, OtherUpperStats));
            Group(list, hero, rules, "자원 · 신체", Join(ResourceStats, BodyStats));
            Group(list, hero, rules, "공격", OffenseStats);
            Group(list, hero, rules, "방어", DefenseStats);
            Group(list, hero, rules, "속성 공격", ElementAttackStats);
            Group(list, hero, rules, "속성 저항", ElementResistStats);
            Group(list, hero, rules, "상태이상 내성", ResistStats);
            // everything else it has (traits, passives, gear options, elements): only what is not zero
            var special = new List<StatType>();
            foreach (StatType stat in Enum.GetValues(typeof(StatType)))
            {
                if ((int)stat < (int)StatType.MaxMp || stat == StatType.LoadRatio || Listed(stat)) continue;
                if (stat == StatType.StaffBound && SoulSkillUsePolicy.Focus(hero) >= 1) continue; // holding a staff: no cut
                if (Mathf.Abs(SoulDescribe.CombatValue(hero, stat)) > .0005f) special.Add(stat);
            }
            if (special.Count > 0) Group(list, hero, rules, "특수 효과", special.ToArray());

            // the growth cells ("근력 ▲▲") need their name: a quiet grey title, not the old yellow one
            Section(list, "성장 성향", null, CompactTitle, CompactSize);
            var growth = SoulKit.FitGrid(list, DetailCell, DetailRow, 8);
            var tendency = new Dictionary<StatType, float>();
            foreach (var bonus in hero.Race.GrowthWeights) tendency[bonus.Stat] = (tendency.TryGetValue(bonus.Stat, out float a) ? a : 0) + bonus.Value;
            foreach (var bonus in hero.GrowthWeights) tendency[bonus.Stat] = (tendency.TryGetValue(bonus.Stat, out float b) ? b : 0) + bonus.Value;
            if (tendency.Count == 0) TextCell(growth, SoulIconSet.Ui("race"), "고른 성장", SoulUi.SubText);
            // 비성향 (the job's): never grows — unless its own tendency asks (then it shows above instead)
            foreach (var stat in hero.WeakGrowth) if (!Array.Exists(hero.GrowthWeights, g => g.Stat == stat && g.Value > 0)) tendency.Remove(stat);
            foreach (var entry in tendency)
                TextCell(growth, SoulIconSet.Stat(entry.Key), $"{SoulDescribe.Colored(rules, entry.Key)}  {SoulUi.Colored(new string('▲', Mathf.Clamp(Mathf.RoundToInt(entry.Value), 1, 4)), SoulUi.Good)}", Color.white);
            foreach (var stat in hero.WeakGrowth)
                if (!tendency.ContainsKey(stat))
                    TextCell(growth, SoulIconSet.Stat(stat), $"{SoulDescribe.Colored(rules, stat)}  {SoulUi.Colored("▼ 비성향", SoulUi.Bad)}", Color.white);
        }

        static StatType[] Join(StatType[] first, StatType[] second)
        {
            var all = new StatType[first.Length + second.Length];
            first.CopyTo(all, 0);
            second.CopyTo(all, first.Length);
            return all;
        }

        // A 상세 스탯 cell that is not a stat (성장 성향): same look and size as the stat rows around it.
        static void TextCell(Transform grid, Sprite icon, string text, Color color)
        {
            var cell = SoulUi.Panel("Row", grid, SoulUi.SlotBg, true);
            var layout = SoulUi.Horizontal(cell.gameObject, 10);
            layout.padding = new RectOffset(8, 14, 4, 4);
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childForceExpandHeight = false;
            if (icon != null) SoulUi.Icon(cell.transform, icon, 36);
            var label = SoulUi.Text(cell.transform, text, 22, color, TextAlignmentOptions.MidlineLeft);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Layout(label.gameObject, -1, -1, 1);
        }

        static bool Listed(StatType stat)
            => Array.IndexOf(ResourceStats, stat) >= 0 || Array.IndexOf(OffenseStats, stat) >= 0 || Array.IndexOf(DefenseStats, stat) >= 0
            || Array.IndexOf(BodyStats, stat) >= 0 || Array.IndexOf(ResistStats, stat) >= 0
            || Array.IndexOf(ElementAttackStats, stat) >= 0 || Array.IndexOf(ElementResistStats, stat) >= 0;

        static void Group(Transform list, SoulMercenary hero, SoulStatRules rules, string title, StatType[] stats)
        {
            GroupTitle(list, title);
            var grid = SoulKit.FitGrid(list, DetailCell, DetailRow, 8);
            foreach (var stat in stats) StatRow(grid, hero, stat, rules, true);
        }

        // no title over each group (the icons and names say enough): only a small gap between groups
        static void GroupTitle(Transform list, string title)
        {
            if (list.childCount == 0) return;
            SoulUi.Layout(SoulUi.Rect("Gap", list).gameObject, -1, 10);
        }

        // ── talents, skills, passives, souls ─────────────────────

        // A talent: its icon and its tier in the corner; the tooltip lists every tier.
        public static RectTransform TalentTile(Transform parent, SoulMercenary hero, SoulTalentData talent, int tier, bool dim, SoulStatRules rules)
        {
            var tile = SoulUi.Panel("Talent", parent, SoulUi.SlotBg, true);
            tile.raycastTarget = true;
            var image = SoulUi.Icon(tile.transform, SoulDescribe.TalentIcon(talent), 10);
            SoulUi.Stretch(image.rectTransform, 3);
            if (dim) image.color = new Color(1, 1, 1, .3f);
            if (talent.Tiered) TileLevel(tile.rectTransform, tier);
            SoulTooltip.Attach(tile, SoulDescribe.TalentIcon(talent), SoulDescribe.TalentTitle(hero, talent), () => SoulDescribe.TalentLines(hero, talent, rules));
            return tile.rectTransform;
        }

        // Icon only; name and full description on hover (mouse) or tap (touch). Unusable ones are dimmed. A lockable
        // (an active or a passive) carries a lock in the corner: locked, the mercenary keeps it but never uses it.
        public static RectTransform IconTile(Transform parent, SoulMercenary hero, Sprite icon, string title, bool dim, Func<IEnumerable<SoulLine>> lines,
            UnityEngine.Object lockable = null, Action locked = null)
        {
            bool isLocked = hero.IsLocked(lockable);
            var tile = SoulUi.Panel("Ability", parent, SoulUi.SlotBg, true);
            tile.raycastTarget = true;
            var image = SoulUi.Icon(tile.transform, icon, 10);
            SoulUi.Stretch(image.rectTransform, 3); // detailed art: as big as the tile allows
            if (dim || isLocked) image.color = new Color(1, 1, 1, .3f);
            SoulTooltip.Attach(tile, icon, title, () =>
            {
                var shown = new List<SoulLine>(lines());
                if (isLocked) shown.Insert(0, new SoulLine(SoulIconSet.Ui("lock"), SoulUi.Colored("잠김 — 전투에서 사용하지 않습니다", SoulUi.Bad)));
                return shown;
            });
            if (lockable == null || locked == null) return tile.rectTransform;
            var button = SoulUi.Panel("Lock", tile.transform, isLocked ? SoulUi.Bad : new Color(0, 0, 0, .55f), true);
            button.raycastTarget = true;
            SoulUi.Place(button.rectTransform, Vector2.one, Vector2.one, new Vector2(-32, -32), new Vector2(-2, -2));
            var mark = SoulUi.Icon(button.transform, SoulIconSet.Ui("lock"), 10);
            SoulUi.Stretch(mark.rectTransform, 3);
            mark.color = isLocked ? Color.white : new Color(1, 1, 1, .45f);
            SoulUi.Clickable(button.gameObject).onClick.AddListener(() =>
            {
                hero.ToggleLock(lockable);
                SoulTooltip.Hide();
                locked();
            });
            return tile.rectTransform;
        }

        // A monster drawn in a square (a soul): a small dark pill in a corner for its level or grade.
        public static RectTransform MonsterTile(Transform parent, SoulMonsterData monster, float size, string badge = null, Color? back = null)
        {
            var tile = SoulUi.Panel("Soul", parent, back ?? SoulUi.SlotBg, true);
            tile.raycastTarget = true;
            var picture = SoulUi.Rect("Picture", tile.transform);
            SoulUi.Stretch(picture, 3);
            SoulKit.MonsterPicture(picture, monster, size - 6);
            if (!string.IsNullOrEmpty(badge)) Pill(tile.transform, badge, new Vector2(1, 0));
            return tile.rectTransform;
        }

        // Talents, active skills and passives, each under its own title as icon tiles. locked: after a lock changed;
        // tile: smaller where three sheets share a screen (the 창단 table); compact: smaller titles there too.
        public static void Abilities(Transform list, SoulMercenary hero, SoulStatRules rules, Action locked, float tile = AbilityTile, bool compact = false)
        {
            float titleHeight = compact ? CompactTitle : 40, titleSize = compact ? CompactSize : 23;
            var talents = new List<KeyValuePair<SoulTalentData, int>>(hero.EffectiveTalents());
            var trait = hero.Trait;
            Section(list, $"재능 {talents.Count + (trait != null ? 1 : 0)}", null, titleHeight, titleSize);
            var talentGrid = SoulUi.Flow(list, new Vector2(tile, tile), 10);
            if (trait != null) IconTile(talentGrid, hero, trait.Icon, trait.SkillName, false, () => SoulDescribe.TraitLines(trait));
            string weapon = hero.Equipped(SoulEquipSlot.MainHand)?.WeaponTag;
            foreach (var entry in talents) TalentTile(talentGrid, hero, entry.Key, entry.Value, !entry.Key.Allows(weapon), rules);

            var actives = hero.AllActiveSkills();
            Section(list, $"액티브 스킬 {actives.Count}", actives.Count == 0 ? "없음" : null, titleHeight, titleSize);
            var activeGrid = SoulUi.Flow(list, new Vector2(tile, tile), 10);
            foreach (var skill in actives)
            {
                var known = skill;
                bool ready = SoulSkillUsePolicy.Blocked(hero, skill) == null;
                var at = IconTile(activeGrid, hero, skill.Icon != null ? skill.Icon : SoulIconSet.Ui("skill"), SoulDescribe.SkillTitle(hero, skill), !ready,
                    () => SoulDescribe.SkillLines(hero, known, rules), skill, locked);
                TileLevel(at, hero.SkillLevel(skill));
            }

            var passives = hero.ShownPassives();
            Section(list, $"패시브 스킬 {passives.Count}", passives.Count == 0 ? "없음" : null, titleHeight, titleSize);
            var passiveGrid = SoulUi.Flow(list, new Vector2(tile, tile), 10);
            foreach (var passive in passives)
            {
                var held = passive;
                var at = IconTile(passiveGrid, hero, passive.Icon != null ? passive.Icon : SoulIconSet.Ui("passive"), SoulDescribe.PassiveTitle(hero, passive), hero.SkillBlock(passive) != null,
                    () => SoulDescribe.PassiveLines(hero, held, rules), passive, locked);
                TileLevel(at, SoulDescribe.PassiveShownLevel(hero, passive));
            }
        }

        // ── titles, lines, badges ────────────────────────────────

        // compact titles (the 창단 cards, 성장 성향): their exact size and height — SoulUi.Text would raise any size to 28
        //   and SoulUi.Row any height to 44
        public const float CompactTitle = 30, CompactSize = 21;

        public static RectTransform Section(Transform parent, string title, string note, float height = 40, float size = 23)
        {
            bool compact = height < 44;
            RectTransform row;
            if (compact)
            {
                row = SoulUi.Rect("Row", parent);
                SoulUi.Horizontal(row.gameObject, 10).childAlignment = TextAnchor.MiddleLeft;
                SoulUi.Layout(row.gameObject, -1, height).flexibleHeight = 0;
            }
            else row = SoulUi.Row(parent, height, 10);
            var label = SoulUi.Text(row, title, size, SoulUi.SectionLbl, TextAlignmentOptions.BottomLeft);
            if (compact) label.fontSize = size;
            label.fontStyle = FontStyles.Bold;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            if (!string.IsNullOrEmpty(note))
            {
                var hint = SoulUi.Text(row, note, 17, NoteColor, TextAlignmentOptions.BottomLeft);
                if (compact) hint.fontSize = size - 2;
                hint.textWrappingMode = TextWrappingModes.NoWrap;
                SoulUi.Layout(hint.gameObject, -1, -1, 1);
            }
            return row;
        }

        // Icon + text that wraps: the row grows with the text instead of clipping it.
        public static void Line(Transform parent, Sprite icon, string text, Color color)
        {
            var row = SoulUi.Rect("Line", parent);
            var layout = SoulUi.Horizontal(row.gameObject, 10);
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childForceExpandHeight = false;
            SoulUi.Layout(row.gameObject, -1, -1).minHeight = 34;
            if (icon != null) SoulUi.Icon(row, icon, 32);
            var label = SoulUi.Text(row, text, 20, color, TextAlignmentOptions.TopLeft);
            SoulUi.Layout(label.gameObject, -1, -1, 1);
        }

        // "Lv5" on a dark pill in the bottom-right corner (a portrait, a talent or skill tile); training levels as a small
        // green +N. height: the pill's (the text follows it).
        public static void LevelPill(RectTransform target, int level, int plus, float height, Color? color = null)
        {
            string extra = plus > 0 ? $"+{plus}" : "";
            var pill = SoulUi.Panel("Level", target, new Color(0, 0, 0, .8f), true);
            pill.raycastTarget = false;
            var rect = pill.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1, 0);
            rect.anchoredPosition = new Vector2(-2, 2);
            float font = height * .72f, small = height * .53f;
            string text = $"<size={small:0}><color=#{SoulUi.Hex(SoulUi.SubText)}>Lv</color></size>{level}"
                + (extra.Length > 0 ? $"<size={small:0}><color=#{SoulUi.Hex(SoulUi.Good)}>{extra}</color></size>" : "");
            var label = SoulUi.Text(pill.transform, text, font, color ?? Color.white, TextAlignmentOptions.Center);
            label.fontSize = font;
            label.fontStyle = FontStyles.Bold;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.raycastTarget = false;
            SoulUi.Stretch(label.rectTransform);
            // as wide as the text measures, a little room each side (a guess per letter ran wide: "Lv" is the small size)
            rect.sizeDelta = new Vector2(Mathf.Ceil(label.GetPreferredValues(text).x + height * .36f), height);
        }

        // A level on a talent or skill tile: the same pill as a portrait's level, sized to the tile.
        public static void TileLevel(RectTransform tile, int level) => LevelPill(tile, level, 0, 26);

        // A short word on a dark pill in a corner (corner: (0,0) bottom-left … (1,1) top-right).
        public static void Pill(Transform tile, string text, Vector2 corner)
        {
            var pill = SoulUi.Panel("Badge", tile, new Color(0, 0, 0, .78f), true);
            pill.raycastTarget = false;
            var rect = pill.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = corner;
            rect.anchoredPosition = new Vector2(corner.x > .5f ? -3 : 3, corner.y > .5f ? -3 : 3);
            var label = SoulUi.Text(pill.transform, text, 16, Color.white, TextAlignmentOptions.Center);
            label.fontStyle = FontStyles.Bold;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.raycastTarget = false;
            SoulUi.Stretch(label.rectTransform);
            var area = tile as RectTransform;
            rect.sizeDelta = new Vector2(SoulUi.PillWidth(label, text, 14, 28, area != null && area.rect.width > 10 ? area.rect.width - 6 : 9999), 28);
        }
    }
}
