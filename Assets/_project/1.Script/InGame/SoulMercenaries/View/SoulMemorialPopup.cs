using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SoulMercenaries
{
    // ── 추모비: everyone who served this company, and their 연대기 ──────
    // Left: (최상, where the dungeon kills for good) the tablet with the names of the fallen, then a card for each mercenary
    // who ever served. Right: the one picked as a plaque — drawn on a lit pedestal, its standing and honours, then its
    // 연대기 down a thread (SoulMercenaryRecord.Chronicle: joined, floors broken, levels, waves held, falls, records, wins).
    // The user (2026-12-04) folded the 명예의 전당 in here: the two were the same idea.
    public sealed class SoulMemorialPopup : SoulBuildingPopup
    {
        protected override SoulBuildingKind Kind => SoulBuildingKind.Memorial;
        static readonly Color Stone = new Color(.42f, .41f, .46f), StoneDark = new Color(.3f, .29f, .34f), Carved = new Color(.9f, .88f, .8f);
        static readonly Color Gold = SoulUi.Accent, GoldDim = new Color(SoulUi.Accent.r * .55f, SoulUi.Accent.g * .55f, SoulUi.Accent.b * .55f),
            PlaqueBg = new Color(.13f, .12f, .11f, 1f), FallenEdge = new Color(.5f, .2f, .22f);
        const float SideWidth = 760, FigureHeight = 300;

        string picked;

        protected override void BuildBody(RectTransform body, int tab)
        {
            var fallen = Campaign.Records.FindAll(r => r.Status == SoulRecordStatus.Fallen);
            var records = new List<SoulMercenaryRecord>(Campaign.Records);
            records.Sort((a, b) => a.Status == b.Status ? b.Level.CompareTo(a.Level) : a.Status.CompareTo(b.Status));
            var shown = records.Find(r => r.Id == picked) ?? (records.Count > 0 ? records[0] : null);
            picked = shown?.Id;

            var (left, side) = SoulKit.Split(body, SideWidth);
            var main = SoulKit.Scroll(left);
            if (Campaign.Permadeath) Tablet(main, fallen);
            SoulKit.Section(main, "용병 기록", Campaign.Permadeath ? $"{records.Count}명 · 전사 {fallen.Count}" : $"{records.Count}명");
            var cards = SoulKit.FitGrid(main, 220, 280, 12);
            foreach (var record in records) RecordCard(cards, record, record == shown);
            if (shown != null) Plaque(side, shown);
        }

        // ── the tablet of the fallen (최상) ──

        void Tablet(Transform main, List<SoulMercenaryRecord> fallen)
        {
            int rows = Mathf.Max(1, Mathf.CeilToInt(fallen.Count / 4f));
            float height = 150 + rows * 60;
            var holder = SoulUi.Rect("TabletRow", main);
            SoulUi.Layout(holder.gameObject, -1, height + 10);
            var tablet = SoulUi.Framed("Tablet", holder, Stone, StoneDark, 6);
            SoulUi.Place(tablet, new Vector2(0, 1), Vector2.one, new Vector2(20, -height), new Vector2(-20, 0));
            var title = SoulUi.Text(tablet, "여기, 돌아오지 못한 이들을 기억한다", 26, Carved, TextAlignmentOptions.Top);
            title.fontStyle = FontStyles.Bold;
            SoulUi.Place(title.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(0, -60), new Vector2(0, -20));
            var rule = SoulUi.Panel("Rule", tablet, StoneDark);
            SoulUi.Place(rule.rectTransform, new Vector2(.2f, 1), new Vector2(.8f, 1), new Vector2(0, -68), new Vector2(0, -64));
            var names = SoulUi.Rect("Names", tablet);
            SoulUi.Place(names, Vector2.zero, Vector2.one, new Vector2(60, 40), new Vector2(-60, -80));
            var grid = names.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(220, 52);
            grid.spacing = new Vector2(12, 8);
            grid.childAlignment = TextAnchor.UpperCenter;
            if (fallen.Count == 0) SoulUi.Text(names, "—", 30, Carved, TextAlignmentOptions.Center);
            foreach (var record in fallen)
            {
                var plate = SoulUi.Text(names, $"<b>{record.Name}</b>\n<size=24>{record.Job} · {SoulMercenary.LevelLabel(record.Level, record.Trained)} · {record.FellOnFloor}층</size>", 20, Carved, TextAlignmentOptions.Center);
                plate.raycastTarget = true;
                string id = record.Id;
                SoulUi.Clickable(plate.gameObject).onClick.AddListener(() => { picked = id; Refresh(); });
            }
            foreach (float x in new[] { .04f, .96f }) Candle(tablet, x);
        }

        static void Candle(RectTransform tablet, float x)
        {
            var wax = SoulUi.Panel("Candle", tablet, new Color(.95f, .92f, .82f));
            SoulUi.Place(wax.rectTransform, new Vector2(x, 0), new Vector2(x, 0), new Vector2(-7, 20), new Vector2(7, 60));
            var flame = SoulUi.Panel("Flame", tablet, new Color(1f, .8f, .35f), true);
            SoulUi.Place(flame.rectTransform, new Vector2(x, 0), new Vector2(x, 0), new Vector2(-5, 62), new Vector2(5, 80));
        }

        // ── a card for each who served (a tap shows its plaque) ──

        void RecordCard(Transform parent, SoulMercenaryRecord record, bool chosen)
        {
            bool dead = record.Status == SoulRecordStatus.Fallen;
            var live = Campaign.FindHero(record.Id); // at home or away
            var edge = chosen ? Color.white : dead ? FallenEdge : record.Status == SoulRecordStatus.Serving ? SoulUi.PanelBorder : SoulKit.Empty;
            var card = SoulUi.Framed("Record", parent, chosen ? SoulUi.TabActive : SoulKit.CardBg, edge, chosen ? 3 : 2);
            var sprite = live != null ? SoulPortraits.For(live) : SoulPortraits.For(record.Id, record.Look);
            var face = SoulUi.Portrait(card, sprite, 118, SoulIconSet.Ui("race"), 2.4f, .34f);
            face.anchorMin = face.anchorMax = face.pivot = new Vector2(.5f, 1);
            face.anchoredPosition = new Vector2(0, -8);
            face.sizeDelta = new Vector2(118, 118);
            if (dead) foreach (var image in face.GetComponentsInChildren<Image>()) if (image.name == "Face") image.color = new Color(.55f, .55f, .6f);
            var name = SoulUi.Name(card, $"<b>{record.Name}</b>", Color.white, TextAlignmentOptions.Top);
            SoulUi.Place(name.rectTransform, Vector2.zero, new Vector2(1, 0), new Vector2(4, 96), new Vector2(-4, 148));
            var sub = Label(card, $"{SoulMercenary.LevelLabel(record.Level, record.Trained)} {record.Job}", 20, SoulUi.SubText, TextAlignmentOptions.Top);
            SoulUi.Place(sub.rectTransform, Vector2.zero, new Vector2(1, 0), new Vector2(4, 56), new Vector2(-4, 94));
            var pill = SoulUi.Panel("Stamp", card, StatusColor(record), true);
            SoulUi.Place(pill.rectTransform, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(-82, 8), new Vector2(82, 48));
            var stamp = Label(pill.transform, StatusText(record), 18, Color.black, TextAlignmentOptions.Center);
            stamp.fontStyle = FontStyles.Bold;
            SoulUi.Stretch(stamp.rectTransform);
            var frame = card.GetComponent<Image>();
            if (frame != null) frame.raycastTarget = true;
            string id = record.Id;
            SoulUi.Clickable(card.gameObject).onClick.AddListener(() => { picked = id; Refresh(); });
        }

        static string StatusText(SoulMercenaryRecord record)
            => record.Status == SoulRecordStatus.Fallen ? $"{record.FellOnFloor}층 전사" : record.Status == SoulRecordStatus.Serving ? "활동 중" : "해고";

        static Color StatusColor(SoulMercenaryRecord record)
            => record.Status == SoulRecordStatus.Fallen ? SoulUi.Bad : record.Status == SoulRecordStatus.Serving ? SoulUi.Good : SoulUi.SubText;

        // ── the plaque: the mercenary on a lit pedestal, its honours, its 연대기 ──

        void Plaque(RectTransform side, SoulMercenaryRecord record)
        {
            bool dead = record.Status == SoulRecordStatus.Fallen;
            var plaque = SoulUi.Framed("Plaque", side, PlaqueBg, dead ? FallenEdge : Gold, 3);
            SoulUi.Stretch(plaque);
            var inner = SoulUi.Framed("Inner", plaque, PlaqueBg, GoldDim, 1);
            SoulUi.Stretch(inner, 9);

            // the figure on its pedestal, the job's badge at its corner
            const float figureWidth = 250;
            var stage = SoulUi.Framed("Stage", inner, new Color(.08f, .075f, .07f, 1f), GoldDim, 2);
            SoulUi.Place(stage, new Vector2(0, 1), new Vector2(0, 1), new Vector2(16, -16 - FigureHeight), new Vector2(16 + figureWidth, -16));
            var light = SoulUi.Panel("Light", stage, new Color(1f, .85f, .5f, .07f), true);
            light.raycastTarget = false;
            SoulUi.Place(light.rectTransform, new Vector2(.1f, 0), new Vector2(.9f, 1), new Vector2(0, 40), new Vector2(0, -6));
            var pedestal = SoulUi.Panel("Pedestal", stage, GoldDim, true);
            pedestal.raycastTarget = false;
            SoulUi.Place(pedestal.rectTransform, new Vector2(.12f, 0), new Vector2(.88f, 0), new Vector2(0, 26), new Vector2(0, 42));
            var figureBox = SoulUi.Rect("Figure", stage);
            SoulUi.Place(figureBox, Vector2.zero, Vector2.one, new Vector2(4, 36), new Vector2(-4, -4));
            var live = Campaign.FindHero(record.Id);
            Figure(figureBox, live != null ? SoulPortraits.For(live) : SoulPortraits.For(record.Id, record.Look), FigureHeight - 60, dead);
            var job = SoulIconSet.Job(record.Job);
            if (job != null)
            {
                var badge = SoulUi.Icon(stage, job, 40, "Job");
                badge.rectTransform.anchorMin = badge.rectTransform.anchorMax = badge.rectTransform.pivot = new Vector2(0, 1);
                badge.rectTransform.anchoredPosition = new Vector2(6, -6);
                badge.rectTransform.sizeDelta = new Vector2(40, 40);
            }

            // name, what it is, its standing and honours, its numbers
            float left = 16 + figureWidth + 22;
            string title = string.IsNullOrEmpty(record.Title) ? "" : $" <size=72%>{SoulUi.Colored(record.Title, Gold)}</size>";
            var name = SoulUi.Name(inner, $"<b>{record.Name}</b>{title}", Carved, TextAlignmentOptions.MidlineLeft, 36);
            SoulUi.Place(name.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(left, -66), new Vector2(-16, -16));
            var about = Label(inner, $"{record.Race} {record.Job} · {SoulMercenary.LevelLabel(record.Level, record.Trained)}", 24, SoulUi.SubText, TextAlignmentOptions.MidlineLeft);
            about.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Place(about.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(left, -102), new Vector2(-16, -68));

            var honors = SoulUi.Rect("Honors", inner);
            SoulUi.Place(honors, new Vector2(0, 1), Vector2.one, new Vector2(left, -152), new Vector2(-16, -112));
            var row = SoulUi.Horizontal(honors.gameObject, 8);
            row.childAlignment = TextAnchor.MiddleLeft;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = true;
            Pill(honors, StatusText(record), StatusColor(record));
            foreach (string honor in Honors(record)) Pill(honors, honor, Gold);

            var numbers = Label(inner, $"처치 {SoulUi.Colored($"{record.Kills:N0}", Carved)}   출정 {SoulUi.Colored($"{record.Expeditions:N0}", Carved)}", 24, SoulUi.SubText, TextAlignmentOptions.MidlineLeft);
            numbers.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Place(numbers.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(left, -198), new Vector2(-16, -162));

            // 연대기: the whole story, oldest first, down a thread
            var head = Label(inner, "연대기", 24, Gold, TextAlignmentOptions.BottomLeft);
            head.fontStyle = FontStyles.Bold;
            SoulUi.Place(head.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(18, -FigureHeight - 64), new Vector2(-16, -FigureHeight - 28));
            var area = SoulUi.Rect("Chronicle", inner);
            SoulUi.Place(area, Vector2.zero, Vector2.one, new Vector2(10, 10), new Vector2(-10, -FigureHeight - 72));
            var list = SoulKit.Scroll(area, 8);
            list.GetComponent<VerticalLayoutGroup>().spacing = 0;
            var lines = record.Chronicle ?? new List<string>();
            if (lines.Count == 0) Label(list, "—", 24, SoulUi.SubText, TextAlignmentOptions.MidlineLeft);
            for (int i = 0; i < lines.Count; i++) ChronicleLine(list, lines[i], i == 0, i == lines.Count - 1);
        }

        // A company's win or a tournament won: worn on the plaque as well as told in the 연대기.
        static bool Honour(string text) => (text.EndsWith("정복") && !text.Contains("훈련소")) || text.StartsWith("토너먼트 우승");

        static List<string> Honors(SoulMercenaryRecord record)
        {
            var honors = new List<string>();
            if (record.Chronicle == null) return honors;
            foreach (string line in record.Chronicle)
            {
                string told = Undated(line);
                if (Honour(told) && !honors.Contains(told)) honors.Add(told);
            }
            return honors;
        }

        // One line of the 연대기: its dot on the thread (gold for an honour or a record, red for a fall), the day, what happened.
        static void ChronicleLine(Transform list, string line, bool first, bool last)
        {
            const float height = 44, dotX = 18;
            var row = SoulUi.Rect("Line", list);
            SoulUi.Layout(row.gameObject, -1, height);
            var thread = SoulUi.Panel("Thread", row, GoldDim);
            thread.raycastTarget = false;
            if (first && last) thread.gameObject.SetActive(false);
            else SoulUi.Place(thread.rectTransform, new Vector2(0, last ? .5f : 0), new Vector2(0, first ? .5f : 1), new Vector2(dotX - 1, 0), new Vector2(dotX + 1, 0));
            string told = Undated(line);
            bool bright = Honour(told) || told.StartsWith("기록");
            bool hurt = told.EndsWith("전사") || told.EndsWith("쓰러짐");
            var dot = SoulUi.Panel("Dot", row, bright ? Gold : hurt ? SoulUi.Bad : GoldDim, true);
            dot.raycastTarget = false;
            SoulUi.Place(dot.rectTransform, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(dotX - 8, -8), new Vector2(dotX + 8, 8));
            int cut = line.IndexOf(" · ");
            string day = cut > 0 ? line.Substring(0, cut) : "";
            var label = Label(row, (day.Length > 0 ? $"<size=80%>{SoulUi.Colored(day, Gold)}</size>   " : "") + told, 24,
                bright ? Gold : hurt ? new Color(.95f, .6f, .6f) : Carved, TextAlignmentOptions.MidlineLeft);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            SoulUi.Place(label.rectTransform, Vector2.zero, Vector2.one, new Vector2(dotX + 24, 0), new Vector2(-6, 0));
        }

        // "12일차 · 3층 돌파" → "3층 돌파"
        static string Undated(string line)
        {
            int cut = line.IndexOf(" · ");
            return cut > 0 ? line.Substring(cut + 3) : line;
        }

        // The whole body standing in the box, feet on the pedestal (a fallen one greyed).
        static void Figure(RectTransform box, Sprite sprite, float height, bool grey)
        {
            if (sprite == null) return;
            var mask = SoulUi.Rect("Mask", box);
            SoulUi.Stretch(mask, 2);
            mask.gameObject.AddComponent<RectMask2D>();
            var figure = SoulUi.Icon(mask, sprite, 10, "Face");
            figure.raycastTarget = false;
            var rect = figure.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, 0);
            rect.sizeDelta = new Vector2(height * 2.2f, height * 2.2f); // the 64 px frame: the body stands low in it
            SoulPortraits.Place(rect, SoulPortraits.ShapeOf(sprite), -height * .08f, height);
            if (grey) figure.color = new Color(.55f, .55f, .6f);
        }

        static void Pill(Transform row, string text, Color color)
        {
            var pill = SoulUi.Panel("Honor", row, color, true);
            pill.raycastTarget = false;
            var label = Label(pill.transform, $"<b>{text}</b>", 20, Color.black, TextAlignmentOptions.Center);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Stretch(label.rectTransform);
            SoulUi.Layout(pill.gameObject, Mathf.Ceil(label.GetPreferredValues(SoulUi.Shown(label.text)).x) + 28, 38); // as shown (translated)
        }

        // Text at exactly this size (SoulUi.Text lifts small text to a phone's reading size).
        static TextMeshProUGUI Label(Transform parent, string text, float size, Color color, TextAlignmentOptions align)
        {
            var label = SoulUi.Text(parent, text, size, color, align);
            label.fontSize = size;
            return label;
        }
    }
}
