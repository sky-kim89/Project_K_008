using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SoulMercenaries
{
    // A party back: what it came home with, at a glance (opened from its dispatch card's 결과 확인). A band in the colour
    // of how it ended (무사 귀환 green, 귀환 gold, 전멸 red) with the title between gold rules; four tiles — how deep, the
    // gold (counted up), the kills, the finds; a card a mercenary (face, name, level, a 레벨업 ribbon); the finds as
    // tiles, 장비 / 영혼 / 기타. Everything comes in one after another (Tick). 전투 통계 opens the full report
    // (SoulReportPanel) over it; 확인 closes it, and the party's level-ups follow (SoulVillageView).
    public sealed class SoulReturnPanel
    {
        const float Width = 1440, Height = 980, BandHeight = 178, FooterHeight = 128;
        const float StatHeight = 112, CardHeight = 286, Face = 128, TileSize = 104;
        const float RibbonMax = 210; // a member card is a fifth of the width (about 260)
        static readonly Color Body = new Color(.045f, .05f, .09f, 1f), CardFill = new Color(.08f, .09f, .15f, 1f);
        static readonly Color Gold = new Color(1f, .82f, .36f), Kill = new Color(1f, .5f, .42f), Found = new Color(.55f, .78f, 1f);
        static readonly Color Confirm = new Color(.72f, .52f, .16f);

        readonly RectTransform shade, window, body;
        readonly CanvasGroup fade;
        readonly Image band, bandGlow;
        readonly TextMeshProUGUI title, subtitle;
        readonly List<Image> rules = new List<Image>();
        // each side's rule and gems, moved out to clear the title as it is shown (a translation runs longer than "무사 귀환")
        readonly List<(int side, RectTransform rule, RectTransform outer, RectTransform inner)> rails = new List<(int, RectTransform, RectTransform, RectTransform)>();
        const float TitleHalf = Width / 2 - 30 - 274 - 28; // the widest the title may be, the rules still inside the window
        readonly List<(CanvasGroup group, float delay)> reveal = new List<(CanvasGroup, float)>();
        TextMeshProUGUI goldText;
        float openedAt;
        SoulTripReport shown;
        Action<SoulTripReport> stats, done;

        SoulCampaign Campaign => SoulCampaign.Current;
        public bool Visible => shade.gameObject.activeSelf;
        // A summary came up (the first one gets a short tutorial); the report it shows.
        public static event Action<SoulTripReport> Opened;
        // Seconds since it opened (the tutorial waits for everything to come in first).
        public float ShownFor => Visible ? Time.unscaledTime - openedAt : 0;

        public SoulReturnPanel(Transform root)
        {
            var dim = SoulUi.Panel("Return", root, new Color(0, 0, 0, .82f));
            dim.raycastTarget = true;
            shade = dim.rectTransform;
            SoulUi.Stretch(shade);

            window = SoulUi.Framed("Window", shade, Body, SoulUi.Accent, 3);
            window.anchorMin = window.anchorMax = new Vector2(.5f, .5f);
            window.sizeDelta = new Vector2(Width, Height);
            fade = window.gameObject.AddComponent<CanvasGroup>();
            Outline(window, 10, new Color(SoulUi.Accent.r, SoulUi.Accent.g, SoulUi.Accent.b, .3f), 2);
            foreach (var corner in new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one }) Gem(window, corner, new Vector2(corner.x > 0 ? -10 : 10, corner.y > 0 ? -10 : 10), 18);

            // the band: how it ended
            band = SoulUi.Panel("Band", window, Color.clear);
            band.raycastTarget = false;
            SoulUi.Place(band.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(14, -BandHeight), new Vector2(-14, -14));
            bandGlow = SoulUi.Panel("Edge", window, Color.clear);
            bandGlow.raycastTarget = false;
            SoulUi.Place(bandGlow.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(14, -20), new Vector2(-14, -14));
            var underline = SoulUi.Panel("Underline", window, new Color(SoulUi.Accent.r, SoulUi.Accent.g, SoulUi.Accent.b, .55f));
            underline.raycastTarget = false;
            SoulUi.Place(underline.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(14, -BandHeight - 2), new Vector2(-14, -BandHeight));

            title = SoulUi.Text(window, "", 68, SoulUi.Good, TextAlignmentOptions.Center);
            title.fontStyle = FontStyles.Bold;
            SoulUi.FitLine(title, 44); // a long translation shrinks rather than run past the rules
            SoulUi.Place(title.rectTransform, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(-TitleHalf, -118), new Vector2(TitleHalf, -26));
            foreach (int side in new[] { -1, 1 })
            {
                var rule = SoulUi.Panel("Rule", window, Color.white);
                rule.raycastTarget = false;
                var rect = rule.rectTransform;
                rect.anchorMin = rect.anchorMax = new Vector2(.5f, 1);
                rect.sizeDelta = new Vector2(250, 3);
                rect.anchoredPosition = new Vector2(side * 330, -72);
                rules.Add(rule);
                var outer = Gem(window, new Vector2(.5f, 1), new Vector2(side * 470, -72), 14);
                var inner = Gem(window, new Vector2(.5f, 1), new Vector2(side * 196, -72), 10);
                rules.Add(outer);
                rules.Add(inner);
                rails.Add((side, rect, outer.rectTransform, inner.rectTransform));
            }
            subtitle = SoulUi.Text(window, "", 26, SoulUi.SubText, TextAlignmentOptions.Center);
            subtitle.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Place(subtitle.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(30, -166), new Vector2(-30, -120));

            var area = SoulUi.Rect("Content", window);
            SoulUi.Place(area, Vector2.zero, Vector2.one, new Vector2(30, FooterHeight), new Vector2(-30, -BandHeight - 14));
            body = SoulKit.Scroll(area);
            body.GetComponent<VerticalLayoutGroup>().spacing = 14;

            var foot = SoulUi.Panel("FootLine", window, new Color(SoulUi.Accent.r, SoulUi.Accent.g, SoulUi.Accent.b, .35f));
            foot.raycastTarget = false;
            SoulUi.Place(foot.rectTransform, Vector2.zero, new Vector2(1, 0), new Vector2(40, FooterHeight - 8), new Vector2(-40, FooterHeight - 6));
            var footer = SoulUi.Row(window, 84, 24);
            footer.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            SoulUi.Place(footer, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(-420, 22), new Vector2(420, 106));
            var more = SoulUi.Button(footer, "전투 통계", SoulUi.TabInactive, () => stats?.Invoke(shown), 26, SoulIconSet.Ui("map"));
            SoulUi.Layout(more.gameObject, 360, 84);
            var ok = SoulUi.Button(footer, "확인", Confirm, Close, 30);
            SoulUi.Layout(ok.gameObject, 400, 84);
            SoulTutorialTargets.Mark("return.more", (RectTransform)more.transform);
            SoulTutorialTargets.Mark("return.ok", (RectTransform)ok.transform);
            shade.gameObject.SetActive(false);
        }

        // Read from here on (the party may go down again).
        public void Show(SoulTripReport report, Action<SoulTripReport> onStats, Action<SoulTripReport> onDone)
        {
            if (report == null || Campaign == null) return;
            shown = report;
            stats = onStats;
            done = onDone;
            if (!report.Seen) { report.Seen = true; Campaign.Touch(); }
            shade.gameObject.SetActive(true);
            shade.SetAsLastSibling();
            openedAt = Time.unscaledTime;
            Build();
            Tick();
            Opened?.Invoke(report);
        }

        // A portrait finished drawing: built again, shown at once (no second entrance).
        public void Refresh() { if (Visible) { Build(); Tick(); } }

        void Close()
        {
            shade.gameObject.SetActive(false);
            var report = shown;
            shown = null;
            done?.Invoke(report);
        }

        static float Ease(float t) { t = Mathf.Clamp01(t); return 1 - (1 - t) * (1 - t) * (1 - t); }

        // Every frame while open: the window comes up, then its parts one after another; the gold counts up.
        public void Tick()
        {
            if (!Visible || shown == null) return;
            float t = Time.unscaledTime - openedAt, k = Ease(t / .25f);
            window.localScale = Vector3.one * Mathf.Lerp(.9f, 1f, k);
            fade.alpha = k;
            foreach (var (group, delay) in reveal)
            {
                if (group == null) continue;
                float a = Mathf.Clamp01((t - delay) / .22f);
                group.alpha = a;
                group.transform.localScale = Vector3.one * Mathf.Lerp(.82f, 1f, Ease(a));
            }
            if (goldText != null) goldText.text = $"+{Mathf.RoundToInt(shown.Gold * Ease((t - .2f) / .9f)):N0}";
        }

        void Reveal(Component part, float delay)
        {
            var group = part.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0;
            reveal.Add((group, delay));
        }

        void Build()
        {
            var report = shown;
            int fallen = report.Heroes.FindAll(h => !h.Alive).Count;
            bool wiped = report.Outcome == "전멸", wave = report.Wave > 0;
            string head = wiped ? "전멸" : wave ? (report.Outcome.Contains("격퇴") ? "방어 성공" : "탈출") : fallen > 0 ? "귀환" : "무사 귀환";
            var tone = wiped ? SoulUi.Bad : fallen > 0 || head == "탈출" ? SoulUi.Accent : SoulUi.Good;
            title.text = head;
            title.color = tone;
            float half = Mathf.Clamp(title.GetPreferredValues(SoulUi.Shown(head)).x / 2, 0, TitleHalf) + 28;
            half = Mathf.Max(196, half);
            foreach (var (side, rule, outer, inner) in rails)
            {
                inner.anchoredPosition = new Vector2(side * half, -72);
                rule.anchoredPosition = new Vector2(side * (half + 134), -72);
                outer.anchoredPosition = new Vector2(side * (half + 274), -72);
            }
            band.color = new Color(tone.r * .16f + .03f, tone.g * .16f + .035f, tone.b * .16f + .06f, 1f);
            bandGlow.color = new Color(tone.r, tone.g, tone.b, .7f);
            foreach (var rule in rules) rule.color = new Color(tone.r, tone.g, tone.b, .8f);
            string where = wave ? $"{report.Wave}차 웨이브" : report.Challenge ? "보스 훈련소" : "던전";
            subtitle.text = $"<b>{report.Party}파티</b>  ·  {report.Day}일차  ·  {where}"
                + $"  ·  생존 {SoulUi.Colored($"{report.Heroes.Count - fallen}/{report.Heroes.Count}", fallen > 0 ? SoulUi.Bad : SoulUi.Good)}";

            SoulUi.Clear(body);
            reveal.Clear();
            goldText = null;

            int kills = 0;
            foreach (var hero in report.Heroes) kills += hero.Kills;
            var sums = SoulKit.FitGrid(body, 300, StatHeight, 14, 4);
            SoulTutorialTargets.Mark("return.sums", (RectTransform)sums.transform);
            Reveal(Stat(sums, SoulIconSet.Ui("map"), wave ? "웨이브" : "도달", wave ? $"{report.Wave}차" : $"{report.Floor}층", Color.white), .12f);
            Reveal(Stat(sums, SoulIconSet.Ui("gold"), "금화", $"+{report.Gold:N0}", Gold, true), .18f);
            Reveal(Stat(sums, SoulIconSet.Ui("kills"), "처치", $"{kills:N0}", Kill), .24f);
            Reveal(Stat(sums, SoulIconSet.Ui("equipment"), "획득", $"{report.Found.Count}", Found), .3f);

            int grew = report.Heroes.FindAll(h => h.Alive && h.LevelTo > h.LevelFrom).Count;
            Heading("용병", grew > 0 ? $"레벨업 {grew}명" : null, SoulUi.Good);
            // always five to a row (a full party), a smaller party centred: the cards never grow to fill the width
            var members = SoulKit.FitGrid(body, 220, CardHeight, 14, 5);
            members.GetComponent<SoulFitGrid>().childAlignment = TextAnchor.UpperCenter;
            SoulTutorialTargets.Mark("return.members", (RectTransform)members.transform);
            for (int i = 0; i < report.Heroes.Count; i++) Reveal(Member(members, report.Heroes[i]), .38f + i * .08f);

            float delay = .5f + report.Heroes.Count * .08f;
            var gear = report.Found.FindAll(f => f.Kind == SoulFindKind.Item);
            gear.Sort((a, b) => b.Grade.CompareTo(a.Grade));
            Loot("장비", gear, SoulUi.Accent, ref delay);
            if (report.SoldCount > 0) // the storehouse was full: say so, so it gets emptied
                Heading("무기고 가득", report.Dumped ? $"{report.SoldCount}개 버림" : $"{report.SoldCount}개 자동 판매 +{report.SoldGold:N0}", SoulUi.Bad);
            Loot("영혼", report.Found.FindAll(f => f.Kind == SoulFindKind.Soul), SoulUi.Soul, ref delay);
            Loot("기타", report.Found.FindAll(f => f.Kind == SoulFindKind.Book || f.Kind == SoulFindKind.Supply), SoulUi.SubText, ref delay);
        }

        // ── parts ──

        // Four thin bars `inset` inside the box.
        static Image Outline(RectTransform box, float inset, Color color, float width)
        {
            Image first = null;
            foreach (var (min, max, from, to) in new[]
            {
                (new Vector2(0, 1), Vector2.one, new Vector2(inset, -inset - width), new Vector2(-inset, -inset)),
                (Vector2.zero, new Vector2(1, 0), new Vector2(inset, inset), new Vector2(-inset, inset + width)),
                (Vector2.zero, new Vector2(0, 1), new Vector2(inset, inset), new Vector2(inset + width, -inset)),
                (new Vector2(1, 0), Vector2.one, new Vector2(-inset - width, inset), new Vector2(-inset, -inset)),
            })
            {
                var bar = SoulUi.Panel("Outline", box, color);
                bar.raycastTarget = false;
                SoulUi.Place(bar.rectTransform, min, max, from, to);
                first = first ?? bar;
            }
            return first;
        }

        // A small gold diamond at `anchor` + `at`.
        static Image Gem(RectTransform parent, Vector2 anchor, Vector2 at, float size)
        {
            var gem = SoulUi.Panel("Gem", parent, SoulUi.Accent);
            gem.raycastTarget = false;
            var rect = gem.rectTransform;
            rect.anchorMin = rect.anchorMax = anchor;
            rect.sizeDelta = new Vector2(size, size);
            rect.anchoredPosition = at;
            rect.localRotation = Quaternion.Euler(0, 0, 45);
            return gem;
        }

        // An icon on a tinted plate, what it is, the number large.
        RectTransform Stat(Transform grid, Sprite icon, string label, string value, Color color, bool counted = false)
        {
            var box = SoulUi.Framed("Stat", grid, CardFill, new Color(color.r * .45f, color.g * .45f, color.b * .5f, 1f), 2);
            var plate = SoulUi.Framed("Plate", box, new Color(color.r * .18f, color.g * .18f, color.b * .2f, 1f), new Color(color.r, color.g, color.b, .6f), 2);
            SoulUi.Place(plate, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(14, -38), new Vector2(90, 38));
            var picture = SoulUi.Icon(plate, icon, 56);
            SoulUi.Stretch(picture.rectTransform, 10);
            var name = SoulUi.Text(box, label, 22, SoulUi.SubText, TextAlignmentOptions.BottomLeft);
            name.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Place(name.rectTransform, new Vector2(0, .5f), Vector2.one, new Vector2(106, 8), new Vector2(-12, -10));
            var number = SoulUi.Text(box, $"<b>{value}</b>", 40, color, TextAlignmentOptions.TopLeft);
            SoulUi.FitLine(number, 26);
            SoulUi.Place(number.rectTransform, Vector2.zero, new Vector2(1, .5f), new Vector2(106, 6), new Vector2(-12, 6));
            if (counted) goldText = number;
            return box;
        }

        // A section title, an optional pill beside it, and a rule to the right edge.
        void Heading(string text, string pill, Color pillColor)
        {
            var row = SoulUi.Rect("Heading", body);
            SoulUi.Layout(row.gameObject, -1, 46);
            var label = SoulUi.Text(row, text, 26, SoulUi.SectionLbl, TextAlignmentOptions.MidlineLeft);
            label.fontStyle = FontStyles.Bold;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            float x = 6 + label.GetPreferredValues(SoulUi.Shown(text)).x; // as shown: "Mercenaire" is wider than 용병
            SoulUi.Place(label.rectTransform, Vector2.zero, new Vector2(0, 1), new Vector2(6, 0), new Vector2(x + 4, 0));
            x += 16;
            if (pill != null)
            {
                var chip = SoulUi.Panel("Pill", row, new Color(pillColor.r * .3f, pillColor.g * .3f, pillColor.b * .3f, 1f), true);
                chip.raycastTarget = false;
                var words = SoulUi.Text(chip.transform, pill, 22, pillColor, TextAlignmentOptions.Center);
                words.fontStyle = FontStyles.Bold;
                words.textWrappingMode = TextWrappingModes.NoWrap;
                SoulUi.Stretch(words.rectTransform);
                float width = SoulUi.PillWidth(words, pill, 28, 28 + pill.Length * 22);
                SoulUi.Place(chip.rectTransform, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(x, -18), new Vector2(x + width, 18));
                x += width + 16;
            }
            var line = SoulUi.Panel("Rule", row, new Color(SoulUi.PanelBorder.r, SoulUi.PanelBorder.g, SoulUi.PanelBorder.b, .7f));
            line.raycastTarget = false;
            SoulUi.Place(line.rectTransform, new Vector2(0, .5f), new Vector2(1, .5f), new Vector2(x, -1), new Vector2(-6, 1));
        }

        // A mercenary: its face (grey and red when it fell), a 레벨업 ribbon over the face's foot, name, level, kills.
        RectTransform Member(Transform grid, SoulTripHero hero)
        {
            bool grew = hero.Alive && hero.LevelTo > hero.LevelFrom;
            bool revived = hero.Alive && !string.IsNullOrEmpty(hero.Revived);
            bool marked = grew || revived || !hero.Alive;
            var tone = !hero.Alive ? SoulUi.Bad : revived ? SoulUi.Accent : grew ? SoulUi.Good : SoulUi.PanelBorder;
            var card = SoulUi.Framed("Member", grid, CardFill, marked ? tone : SoulUi.PanelBorder, grew || revived ? 3 : 2);
            if (marked)
            {
                var wash = SoulUi.Panel("Tint", card, new Color(tone.r, tone.g, tone.b, .07f), true);
                wash.raycastTarget = false;
                SoulUi.Stretch(wash.rectTransform, 3);
                var strip = SoulUi.Panel("Strip", card, tone);
                strip.raycastTarget = false;
                SoulUi.Place(strip.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(10, -9), new Vector2(-10, -4));
            }

            var face = SoulUi.Portrait(card, SoulReportPanel.Face(hero), Face, SoulIconSet.Ui("race"), 2.4f, .34f);
            face.anchorMin = face.anchorMax = face.pivot = new Vector2(.5f, 1);
            face.anchoredPosition = new Vector2(0, -16);
            face.sizeDelta = new Vector2(Face, Face);
            if (!hero.Alive)
            {
                face.gameObject.AddComponent<CanvasGroup>().alpha = .45f;
                var wash = SoulUi.Panel("Fallen", face, new Color(SoulUi.Bad.r, SoulUi.Bad.g, SoulUi.Bad.b, .3f), true);
                wash.raycastTarget = false;
                SoulUi.Stretch(wash.rectTransform);
            }
            if (marked)
            {
                string up = hero.LevelTo - hero.LevelFrom > 1 ? $"레벨업 +{hero.LevelTo - hero.LevelFrom}" : "레벨업";
                string tag = !hero.Alive ? Campaign.FallTag(hero.Id) : revived ? (grew ? $"{hero.Revived} · {up}" : hero.Revived) : up;
                var ribbon = SoulUi.Panel("Ribbon", card, tone, true);
                ribbon.raycastTarget = false;
                var words = SoulUi.Text(ribbon.transform, tag, 22, new Color(.05f, .06f, .08f), TextAlignmentOptions.Center);
                words.fontStyle = FontStyles.Bold;
                words.textWrappingMode = TextWrappingModes.NoWrap;
                SoulUi.Stretch(words.rectTransform);
                float width = SoulUi.PillWidth(words, tag, 36, 36 + tag.Length * 22, RibbonMax); // (the card's own width is not laid out yet here)
                SoulUi.Place(ribbon.rectTransform, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(-width / 2, -16 - Face - 16), new Vector2(width / 2, -16 - Face + 18));
            }
            float top = 16 + Face + 22;
            var name = SoulUi.Name(card, $"<b>{hero.Name}</b>", hero.Alive ? Color.white : SoulUi.Bad);
            SoulUi.Place(name.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(8, -top - SoulUi.NameHeight), new Vector2(-8, -top));
            top += SoulUi.NameHeight;
            string level = SoulMercenary.LevelLabel(hero.LevelTo, hero.Trained);
            var lv = SoulUi.Name(card, grew ? SoulUi.Colored($"<b>{level}</b>", SoulUi.Good) : level, SoulUi.SubText, TextAlignmentOptions.Center, 26);
            SoulUi.Place(lv.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(8, -top - 34), new Vector2(-8, -top));
            var tally = SoulUi.Text(card, $"처치 {hero.Kills}", 22, SoulUi.SubText, TextAlignmentOptions.Center);
            tally.fontSize = 22;
            tally.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Place(tally.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(8, -top - 66), new Vector2(-8, -top - 34));
            return card;
        }

        // One kind of find: its heading and its tiles, coming in one after another.
        void Loot(string kind, List<SoulTripFind> finds, Color color, ref float delay)
        {
            if (finds.Count == 0) return;
            Heading(kind, $"{finds.Count}", color);
            var tiles = SoulKit.TileGrid(body, TileSize, 10);
            foreach (var find in finds)
            {
                Reveal(SoulReportPanel.FindTile(tiles, find, TileSize), delay);
                delay += .035f;
            }
            delay += .08f;
        }
    }
}
