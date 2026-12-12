using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SoulMercenaries
{
    // 원정 기록: each party's last expedition (one a party), picked by the party tabs in the header — a party back
    // since the panel was last opened is marked 귀환. The report: how it ended; 딜 / 힐 / 탱 for the whole party, one
    // share bar a mercenary and, right under the picked one, what it came from (SoulMeterView); what was found, as
    // icons (hover: the piece and its options).
    public sealed class SoulReportPanel
    {
        const float HeaderHeight = 96, FaceSize = 80, NameWidth = 300, TileSize = 96;

        readonly RectTransform shade, tabs, detail;
        readonly HashSet<SoulTripReport> fresh = new HashSet<SoulTripReport>(); // back since the last opening
        SoulTripReport shown;

        SoulCampaign Campaign => SoulCampaign.Current;

        // A thin gold rule across the box, `y` from its top.
        static void Line(RectTransform box, float y)
        {
            var line = SoulUi.Panel("Rule", box, new Color(1f, .78f, .3f, .35f));
            line.raycastTarget = false;
            SoulUi.Place(line.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(24, y - 1), new Vector2(-24, y + 1));
        }
        public bool Visible => shade.gameObject.activeSelf;

        public SoulReportPanel(Transform root)
        {
            var dim = SoulUi.Panel("Reports", root, new Color(0, 0, 0, .72f));
            dim.raycastTarget = true;
            shade = dim.rectTransform;
            SoulUi.Stretch(shade);
            var box = SoulUi.Framed("Box", shade, SoulUi.PanelBg, SoulUi.Accent, 3);
            SoulUi.Stretch(box);
            var body = SoulUi.Panel("Body", box, new Color(.045f, .05f, .09f, 1f), true); // solid: the frame's gold does not show through
            body.raycastTarget = false;
            SoulUi.Stretch(body.rectTransform, 3);
            Line(box, -HeaderHeight - 7);

            var header = SoulUi.Panel("Header", box, SoulUi.HeaderBg, true).rectTransform;
            SoulUi.Place(header, new Vector2(0, 1), Vector2.one, new Vector2(6, -HeaderHeight), new Vector2(-6, -6));
            var mark = SoulUi.Icon(header, SoulIconSet.Ui("map"), 60);
            SoulUi.Place(mark.rectTransform, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(22, -30), new Vector2(82, 30));
            var title = SoulUi.Text(header, "전투 통계", 36, SoulUi.Accent);
            title.fontStyle = FontStyles.Bold;
            title.textWrappingMode = TextWrappingModes.NoWrap;
            // the party tabs start where the title as shown ends ("Statistiques de combat" is wider than 전투 통계)
            float titleEnd = 100 + Mathf.Clamp(Mathf.Ceil(title.GetPreferredValues(SoulUi.Shown(title.text)).x) + 8, 200, 560);
            SoulUi.Place(title.rectTransform, Vector2.zero, new Vector2(0, 1), new Vector2(100, 0), new Vector2(titleEnd, 0));
            tabs = SoulUi.Rect("Parties", header);
            SoulUi.Place(tabs, Vector2.zero, Vector2.one, new Vector2(titleEnd + 10, 10), new Vector2(-200, -10));
            var layout = SoulUi.Horizontal(tabs.gameObject, 10);
            layout.childAlignment = TextAnchor.MiddleLeft;
            var close = SoulUi.Button(header, "닫기", SoulUi.TabInactive, Hide, 22);
            SoulUi.Place((RectTransform)close.transform, new Vector2(1, .5f), new Vector2(1, .5f), new Vector2(-180, -40), new Vector2(-18, 40));

            var area = SoulUi.Rect("Detail", box);
            SoulUi.Place(area, Vector2.zero, Vector2.one, new Vector2(20, 20), new Vector2(-20, -HeaderHeight - 16));
            detail = SoulKit.Side(area);
            shade.gameObject.SetActive(false);
        }

        // 전투 통계: opens on `focus` (or the first unread, or the newest). A report is read only through its return summary
        // (SoulReturnPanel); those still unread are marked 귀환.
        public void Show(SoulTripReport focus = null)
        {
            if (Campaign == null) return;
            shown = focus ?? Campaign.Reports.Find(r => !r.Seen) ?? (Campaign.Reports.Count > 0 ? Campaign.Reports[0] : null);
            fresh.Clear();
            foreach (var report in Campaign.Reports) if (!report.Seen) fresh.Add(report);
            shade.gameObject.SetActive(true);
            shade.SetAsLastSibling();
            Refresh();
        }

        public void Hide() => shade.gameObject.SetActive(false);

        public void Refresh()
        {
            if (!Visible || Campaign == null) return;
            var reports = new List<SoulTripReport>(Campaign.Reports);
            reports.Sort((a, b) => a.Party.CompareTo(b.Party));
            if (shown == null || !reports.Contains(shown)) shown = Campaign.Reports.Count > 0 ? Campaign.Reports[0] : null;
            SoulUi.Clear(tabs);
            foreach (var report in reports) Tab(report);
            SoulUi.Clear(detail);
            if (shown != null) Detail(shown);
        }

        // A party: its number; 귀환 when it is back since the last opening.
        void Tab(SoulTripReport report)
        {
            string label = $"{report.Party}파티" + (fresh.Contains(report) ? "  " + SoulUi.Colored("귀환", SoulUi.Good) : "");
            var tab = SoulUi.Button(tabs, label, report == shown ? SoulUi.TabActive : SoulUi.TabInactive, () => { shown = report; Refresh(); }, 22);
            // as wide as its label as shown ("Groupe 1" is wider than 1파티), never wrapping onto two lines
            float width = fresh.Contains(report) ? 170 : 110;
            var words = tab.GetComponentInChildren<TMPro.TMP_Text>();
            if (words != null) width = Mathf.Max(width, Mathf.Ceil(words.GetPreferredValues(SoulUi.Shown(words.text)).x) + 40);
            SoulUi.Layout(tab.gameObject, width, 64);
        }

        static Color OutcomeColor(SoulTripReport report)
            => report.Outcome == "전멸" ? SoulUi.Bad : report.Heroes.Exists(h => !h.Alive) ? SoulUi.Accent : SoulUi.Good;

        void Detail(SoulTripReport report)
        {
            string where = report.Wave > 0 ? $"{report.Wave}차 웨이브" : $"{report.Floor}층";
            var title = SoulUi.Text(detail, $"<b>{report.Party}파티</b>   {SoulUi.Colored(report.Outcome, OutcomeColor(report))}"
                + $"   <size=24><color=#{SoulUi.Hex(SoulUi.SubText)}>{report.Day}일차 · {where} · 금화 +{report.Gold}</color></size>", 30, Color.white);
            SoulUi.Layout(title.gameObject, -1, 48);

            SoulKit.Section(detail, "용병", $"{report.Heroes.FindAll(h => h.Alive).Count}/{report.Heroes.Count}");
            var members = SoulMeterView.Any(report.Heroes.ConvertAll(h => h.Meter))
                ? report.Heroes.ConvertAll(h => new SoulMeterView.Member { Name = h.Name, Face = Face(h), Hero = Campaign.FindHero(h.Id), Meter = h.Meter })
                : null;
            var meter = members != null ? new SoulMeterView(members) : null;
            meter?.Tabs(detail);
            for (int i = 0; i < report.Heroes.Count; i++) Hero(report.Heroes[i], members?[i], meter);

            if (report.Found.Count == 0) return;
            SoulKit.Section(detail, "전리품", $"{report.Found.Count}");
            var found = SoulKit.TileGrid(detail, TileSize);
            foreach (var find in report.Found) Find(found, find);
        }

        // A mercenary: portrait, name and level, its share of the picked kind; picked, what that share came from under it.
        void Hero(SoulTripHero hero, SoulMeterView.Member member, SoulMeterView meter)
        {
            var card = SoulUi.Framed("Hero", detail, SoulKit.CardBg, SoulUi.PanelBorder, 2);
            SoulUi.Layout(card.GetChild(0).gameObject, -1, -1).ignoreLayout = true; // the fill stays stretched
            SoulUi.Vertical(card.gameObject, 8, 10);
            var top = SoulUi.Row(card, FaceSize, 16);

            var face = SoulUi.Portrait(top, Face(hero), FaceSize, SoulIconSet.Ui("race"));
            SoulUi.Layout(face.gameObject, FaceSize, FaceSize);
            if (!hero.Alive) face.gameObject.AddComponent<CanvasGroup>().alpha = .45f;

            string level = hero.LevelTo > hero.LevelFrom ? $"{SoulMercenary.LevelLabel(hero.LevelFrom, hero.Trained)} → {SoulUi.Colored(SoulMercenary.LevelLabel(hero.LevelTo, hero.Trained), SoulUi.Good)}" : SoulMercenary.LevelLabel(hero.LevelTo, hero.Trained);
            string job = JobOf(hero.Id);
            if (!string.IsNullOrEmpty(job)) level += $" · {SoulUi.Colored(job, SoulUi.SubText)}";
            var name = SoulUi.Text(top, $"<b>{hero.Name}</b>\n<size=20>{level}</size>" + (hero.Alive ? string.IsNullOrEmpty(hero.Revived) ? "" : "   " + SoulUi.Colored(hero.Revived, SoulUi.Accent) : "   " + SoulUi.Colored(Campaign.FallTag(hero.Id), SoulUi.Bad)), 23, Color.white, TextAlignmentOptions.MidlineLeft);
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.overflowMode = TextOverflowModes.Ellipsis;
            SoulUi.Layout(name.gameObject, NameWidth, FaceSize);

            if (member == null) return;
            var frame = card.GetComponent<Image>();
            meter.Bar(top, member, frame);
            meter.Detail(card, member);
            frame.raycastTarget = true;
            SoulUi.Clickable(card.gameObject).onClick.AddListener(() => meter.Pick(member));
        }

        // The mercenary at home or away again; gone, the look its record kept.
        public static Sprite Face(SoulTripHero hero) => Face(hero.Id);

        static Sprite Face(string id)
        {
            var campaign = SoulCampaign.Current;
            var member = campaign.FindHero(id);
            if (member != null) return SoulPortraits.For(member);
            var record = campaign.Records.Find(r => r.Id == id);
            return record != null ? SoulPortraits.For(record.Id, record.Look) : null;
        }

        static string NameOf(string id)
        {
            var campaign = SoulCampaign.Current;
            return campaign.FindHero(id)?.Name ?? campaign.Records.Find(r => r.Id == id)?.Name ?? "";
        }

        static string JobOf(string id)
        {
            var campaign = SoulCampaign.Current;
            return campaign.FindHero(id)?.Job ?? campaign.Records.Find(r => r.Id == id)?.Job ?? "";
        }

        static readonly string[] FindIcons = { "equipment", "skill", "soul", "potion" };
        static readonly Color Parchment = new Color(.85f, .75f, .5f);

        void Find(Transform parent, SoulTripFind find) => FindTile(parent, find, TileSize);

        // A find as a tile: gear as its picture in the grade frame with its option marks (special options top-right,
        // 장착 top-left); a skill book as the skill's own icon with a little book in the corner; a soul as its monster's
        // picture, and in the corner who took it in (their face) or the soul stone that holds it. The rest by kind.
        public static RectTransform FindTile(Transform parent, SoulTripFind find, float size)
        {
            if (find.Kind == SoulFindKind.Item && find.Item != null)
            {
                var item = find.Item;
                var tile = SoulKit.Tile(parent, SoulDescribe.ItemIcon(item), size, item.GradeColor);
                SoulBuildingPopup.OptionMarks(tile, item, size);
                SoulBuildingPopup.SpecialMarks(tile, item, size);
                if (find.Sold) CornerTag(tile, "판매", SoulUi.Bad);
                else if (find.Worn) CornerTag(tile, "장착");
                SoulTooltip.Attach(tile, SoulDescribe.ItemIcon(item), item.Name, () => SoulDescribe.EquipmentLines(item, SoulCampaign.Current.Rules, null));
                return tile;
            }
            float mark = Mathf.Clamp(size * .36f, 26, 40);
            if (find.Kind == SoulFindKind.Book && find.Book != null)
            {
                var skill = find.Book;
                var icon = skill.Icon != null ? skill.Icon : SoulIconSet.Ui("skill");
                var tile = SoulKit.Tile(parent, icon, size, Parchment, pad: size * .13f);
                CornerIcon(tile, SoulIconSet.Ui("skill"), mark, Parchment, new Color(.17f, .13f, .06f, .95f));
                SoulTooltip.Attach(tile, icon, $"스킬북 '{skill.SkillName}'", () => new List<SoulLine> { new SoulLine(null, skill.Description ?? "") });
                return tile;
            }
            if (find.Kind == SoulFindKind.Soul && find.Soul != null)
            {
                var soul = find.Soul;
                bool absorbed = !string.IsNullOrEmpty(find.Hero);
                var tile = SoulKit.SoulTile(parent, soul, size, SoulUi.Soul);
                if (absorbed)
                {
                    var face = SoulUi.Portrait(tile, Face(find.Hero), mark, SoulIconSet.Ui("race"), 2.6f, .38f);
                    face.anchorMin = face.anchorMax = face.pivot = new Vector2(1, 0);
                    face.anchoredPosition = new Vector2(-3, 3);
                    face.sizeDelta = new Vector2(mark, mark);
                    face.GetComponent<Image>().color = SoulUi.Soul;
                }
                else CornerIcon(tile, SoulIconSet.Ui("preserve"), mark, SoulUi.Soul, new Color(.12f, .06f, .2f, .95f));
                string who = absorbed ? $"{NameOf(find.Hero)}에게 흡수" : "영혼석에 담아 옴";
                SoulTooltip.Attach(tile, SoulKit.SoulIcon(soul), $"{soul.OriginMonster}의 영혼", () =>
                {
                    var lines = new List<SoulLine> { new SoulLine(SoulIconSet.Ui(absorbed ? "soul" : "preserve"), SoulUi.Colored(who, SoulUi.Soul)) };
                    lines.AddRange(SoulBuildingPopup.SoulLines(soul));
                    return lines;
                });
                return tile;
            }
            var other = SoulIconSet.Ui(FindIcons[(int)find.Kind]);
            if (find.Kind == SoulFindKind.Supply)
                foreach (var supply in SoulSupplies.All) if (supply.Name == find.Name) { other = SoulIconSet.Ui(supply.Icon) ?? other; break; }
            var color = find.Kind == SoulFindKind.Item ? SoulItemRules.GradeColor(find.Grade) : find.Kind == SoulFindKind.Soul ? SoulUi.Soul : SoulUi.PanelBorder;
            var plain = SoulKit.Tile(parent, other, size, color);
            string title = find.Kind == SoulFindKind.Book ? $"스킬북 '{find.Name}'" : find.Name;
            SoulTooltip.Attach(plain, other, title, () => new List<SoulLine>());
            return plain;
        }

        // A small framed icon in a tile's bottom-right corner (what kind of find it is).
        static void CornerIcon(RectTransform tile, Sprite sprite, float size, Color border, Color fill)
        {
            var box = SoulUi.Framed("Corner", tile, fill, border, 2);
            box.GetComponent<Image>().raycastTarget = false;
            box.anchorMin = box.anchorMax = box.pivot = new Vector2(1, 0);
            box.sizeDelta = new Vector2(size, size);
            box.anchoredPosition = new Vector2(-3, 3);
            var icon = SoulUi.Icon(box, sprite, size - 6);
            icon.raycastTarget = false;
            SoulUi.Stretch(icon.rectTransform, 3);
        }

        // A small worded tag in a tile's top-left corner (장착).
        static void CornerTag(RectTransform tile, string text, Color? color = null)
        {
            var pill = SoulUi.Panel("Tag", tile, new Color(0, 0, 0, .78f), true);
            pill.raycastTarget = false;
            var label = SoulUi.Text(pill.transform, text, 15, color ?? SoulUi.SubText, TextAlignmentOptions.Center);
            label.fontSize = 17;
            label.fontStyle = FontStyles.Bold;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Stretch(label.rectTransform);
            float width = SoulUi.PillWidth(label, text, 12, 6 + text.Length * 18, tile.rect.width > 10 ? tile.rect.width - 6 : 9999);
            SoulUi.Place(pill.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(3, -27), new Vector2(3 + width, -3));
        }
    }
}
