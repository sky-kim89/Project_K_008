using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SoulMercenaries
{
    // 업적 (PopupType.SoulHall), from the title screen: two tabs over what SoulHall keeps across companies — 업적 (each
    // one's medal, done with the guild and day, or how far along) and 기록 (the best ever, the biggest blow on top, each
    // with the one who set it drawn as they were). The mercenaries' 연대기 is in each company's 추모비 (SoulMemorialPopup).
    public sealed class SoulHallPopup : SoulBuildingPopup
    {
        public enum Tab { Achievements, Records }

        protected override SoulBuildingKind Kind => SoulBuildingKind.Guild; // unused: a window has no building
        protected override bool Windowed => true;
        protected override bool NeedsCampaign => false; // the title has no company

        const float TabHeight = 82, TabWidth = 300, CardGap = 12;
        static readonly Color Gold = SoulUi.Accent, GoldDim = new Color(SoulUi.Accent.r * .55f, SoulUi.Accent.g * .55f, SoulUi.Accent.b * .55f);

        Tab shownTab;

        public static void Open(Tab tab = Tab.Achievements)
        {
            if (PopupManager.Instance == null) return;
            PopupManager.Instance.Open<SoulHallPopup>(PopupType.SoulHall)?.Pick(tab);
        }

        void Pick(Tab chosen)
        {
            shownTab = chosen;
            Message = null;
            Restart();
        }

        protected override void BuildBody(RectTransform body, int _)
        {
            var data = SoulHall.Data;
            TabRow(body, data);
            var area = SoulUi.Rect("Area", body);
            SoulUi.Place(area, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(0, -TabHeight - 16));
            if (data == null) return;
            var list = SoulKit.Scroll(area, 6);
            list.GetComponent<VerticalLayoutGroup>().spacing = 14;
            switch (shownTab)
            {
                case Tab.Achievements: Achievements(list, data); break;
                default: Records(list, data); break;
            }
        }

        void TabRow(RectTransform body, SoulHallData data)
        {
            var row = SoulUi.Rect("Tabs", body);
            SoulUi.Place(row, new Vector2(0, 1), Vector2.one, new Vector2(0, -TabHeight), new Vector2(-100, 0));
            var layout = SoulUi.Horizontal(row.gameObject, 10);
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childForceExpandWidth = false;
            AddTab(row, Tab.Achievements, "업적", "trophy");
            AddTab(row, Tab.Records, "기록", "skill");
            if (data == null || shownTab != Tab.Achievements) return;
            var room = SoulUi.Rect("Room", row);
            SoulUi.Layout(room.gameObject, -1, TabHeight, 1);
            int done = 0;
            foreach (var achievement in SoulAchievements.All) if (data.UnlockOf(achievement.Id) != null) done++;
            var count = Label(row, $"{SoulUi.Colored($"{done}", Gold)} / {SoulAchievements.All.Length}", 30, Color.white, TextAlignmentOptions.MidlineRight);
            count.fontStyle = FontStyles.Bold;
            SoulUi.Layout(count.gameObject, 200, TabHeight);
        }

        void AddTab(Transform row, Tab which, string name, string icon)
        {
            var button = SoulUi.Button(row, name, which == shownTab ? SoulUi.TabActive : SoulUi.TabInactive, () => Pick(which), 24, SoulIconSet.Ui(icon));
            SoulUi.Layout(button.gameObject, TabWidth, TabHeight);
        }

        // ── 업적 ─────────────────────────────────────────────────

        void Achievements(Transform list, SoulHallData data)
        {
            foreach (string group in SoulAchievements.Groups)
            {
                var members = System.Array.FindAll(SoulAchievements.All, a => a.Group == group);
                if (members.Length == 0) continue;
                int done = System.Array.FindAll(members, a => data.UnlockOf(a.Id) != null).Length;
                SoulKit.Section(list, group, $"{done}/{members.Length}");
                var grid = SoulKit.FitGrid(list, 420, 132, CardGap);
                foreach (var achievement in members) AchievementCard(grid, achievement, data);
            }
        }

        static void AchievementCard(Transform grid, SoulAchievement achievement, SoulHallData data)
        {
            var unlock = data.UnlockOf(achievement.Id);
            bool done = unlock != null;
            var card = SoulUi.Framed("Achievement", grid, done ? SoulKit.CardBg : SoulUi.Inset, done ? GoldDim : SoulUi.PanelBorder, 2);
            var medal = SoulUi.Framed("Medal", card, SoulUi.Inset, done ? Gold : SoulKit.Empty, 2);
            SoulUi.Place(medal, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(14, -50), new Vector2(114, 50));
            var icon = SoulUi.Icon(medal, SoulIconSet.Ui(achievement.Icon) ?? SoulIconSet.Ui("trophy"), 70);
            SoulUi.Stretch(icon.rectTransform, 12);
            if (!done) icon.color = new Color(1, 1, 1, .28f);
            var name = Label(card, $"<b>{achievement.Name}</b>", 28, done ? Color.white : SoulUi.SubText, TextAlignmentOptions.TopLeft);
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.fontSizeMax = name.fontSize;
            name.fontSizeMin = 13; // a long translated title shrinks to fit the card rather than ending in "…"
            name.enableAutoSizing = true;
            name.overflowMode = TextOverflowModes.Ellipsis;
            SoulUi.Place(name.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(130, -50), new Vector2(-12, -12));
            var about = Label(card, achievement.About, 22, SoulUi.SubText, TextAlignmentOptions.TopLeft);
            // a long translated line folds onto a second, smaller one rather than ending in "…"
            about.textWrappingMode = TextWrappingModes.Normal;
            about.maxVisibleLines = 2;
            about.lineSpacing = -24;
            about.fontSizeMax = about.fontSize;
            about.fontSizeMin = 14;
            about.enableAutoSizing = true;
            about.overflowMode = TextOverflowModes.Ellipsis;
            SoulUi.Place(about.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(130, -86), new Vector2(-12, -48));
            if (done)
            {
                string where = string.IsNullOrEmpty(unlock.Guild) ? $"{unlock.Day}일차" : $"{unlock.Guild} · {unlock.Day}일차";
                var stamp = Label(card, SoulUi.Colored("달성", SoulUi.Good) + $"  <color=#{SoulUi.Hex(SoulUi.SubText)}>{where}</color>", 20, Color.white, TextAlignmentOptions.BottomLeft);
                stamp.textWrappingMode = TextWrappingModes.NoWrap;
                stamp.overflowMode = TextOverflowModes.Ellipsis;
                SoulUi.Place(stamp.rectTransform, Vector2.zero, new Vector2(1, 0), new Vector2(130, 12), new Vector2(-12, 42));
                return;
            }
            long have = data.Count(achievement.Counter);
            var fill = SoulUi.Bar(card, Gold, 12);
            SoulUi.Place((RectTransform)fill.parent, Vector2.zero, new Vector2(1, 0), new Vector2(130, 18), new Vector2(-130, 30));
            SoulUi.SetRatio(fill, achievement.Goal > 0 ? (float)have / achievement.Goal : 0);
            var count = Label(card, $"{System.Math.Min(have, achievement.Goal):N0}/{achievement.Goal:N0}", 20, SoulUi.SubText, TextAlignmentOptions.MidlineRight);
            count.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Place(count.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-124, 8), new Vector2(-12, 40));
        }

        // ── 기록 ─────────────────────────────────────────────────

        static readonly SoulRecordKind[] RecordOrder =
        {
            SoulRecordKind.TripDamage, SoulRecordKind.TripKills, SoulRecordKind.TripHeal, SoulRecordKind.TripGuard, SoulRecordKind.TripTaken,
            SoulRecordKind.TripGold, SoulRecordKind.Level, SoulRecordKind.Veteran, SoulRecordKind.CareerKills, SoulRecordKind.FastestWin,
        };

        void Records(Transform list, SoulHallData data)
        {
            // the biggest blow, across the whole width
            var top = SoulKit.FitGrid(list, 900, 270, CardGap, 1);
            RecordCard(top, SoulRecordKind.Hit, data.RecordOf(SoulRecordKind.Hit), true);
            var grid = SoulKit.FitGrid(list, 600, 240, CardGap);
            foreach (var kind in RecordOrder) RecordCard(grid, kind, data.RecordOf(kind), false);
        }

        static void RecordCard(Transform grid, SoulRecordKind kind, SoulHallRecord record, bool feature)
        {
            var card = SoulUi.Framed("Record", grid, record != null ? SoulKit.CardBg : SoulUi.Inset, feature && record != null ? Gold : record != null ? GoldDim : SoulUi.PanelBorder, feature ? 3 : 2);
            float face = feature ? 238 : 208;
            var portraitBox = SoulUi.Framed("Figure", card, SoulUi.Inset, SoulUi.PanelBorder, 2);
            SoulUi.Place(portraitBox, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(16, -face / 2), new Vector2(16 + face * .8f, face / 2));
            Figure(portraitBox, record != null ? SoulPortraits.For("hall:" + record.Key, record.Look) : null, face);
            float left = 16 + face * .8f + 20;

            var head = SoulUi.Rect("Head", card);
            SoulUi.Place(head, new Vector2(0, 1), Vector2.one, new Vector2(left, -54), new Vector2(-16, -14));
            var headIcon = SoulUi.Icon(head, SoulIconSet.Ui(SoulHall.RecordIcon(kind)), 34);
            SoulUi.Place(headIcon.rectTransform, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(0, -17), new Vector2(34, 17));
            var title = Label(head, $"<b>{SoulHall.RecordName(kind)}</b>", 24, SoulUi.SectionLbl, TextAlignmentOptions.MidlineLeft);
            SoulUi.Place(title.rectTransform, Vector2.zero, Vector2.one, new Vector2(44, 0), Vector2.zero);
            if (record == null)
            {
                var none = Label(card, "—", 48, SoulKit.Empty, TextAlignmentOptions.MidlineLeft);
                SoulUi.Place(none.rectTransform, new Vector2(0, 0), new Vector2(1, 1), new Vector2(left, 20), new Vector2(-16, -60));
                return;
            }

            var value = Label(card, $"<b>{SoulHall.RecordValue(record)}</b>", feature ? 64 : 46, Gold, TextAlignmentOptions.MidlineLeft);
            value.textWrappingMode = TextWrappingModes.NoWrap;
            float valueTop = feature ? -56 : -54, valueHeight = feature ? 78 : 60;
            SoulUi.Place(value.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(left, valueTop - valueHeight), new Vector2(-16, valueTop));

            float y = valueTop - valueHeight - 4;
            var who = SoulUi.Name(card, $"<b>{record.Name}</b>" + (string.IsNullOrEmpty(record.Title) ? "" : $" <size=75%>{SoulUi.Colored(record.Title, Gold)}</size>"), Color.white, TextAlignmentOptions.MidlineLeft);
            SoulUi.Place(who.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(left, y - SoulUi.NameHeight), new Vector2(-16, y));
            y -= SoulUi.NameHeight;
            string detail = Detail(record);
            if (!string.IsNullOrEmpty(detail))
            {
                var line = Label(card, detail, 22, Color.white, TextAlignmentOptions.MidlineLeft);
                line.textWrappingMode = TextWrappingModes.NoWrap;
                line.overflowMode = TextOverflowModes.Ellipsis;
                SoulUi.Place(line.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(left, y - 32), new Vector2(-16, y));
            }
            var foot = Label(card, $"{record.Guild} · {SoulCampaign.DifficultyName((SoulDifficulty)record.Difficulty)} · {record.Day}일차", 20, SoulUi.SubText, TextAlignmentOptions.BottomLeft);
            foot.textWrappingMode = TextWrappingModes.NoWrap;
            foot.overflowMode = TextOverflowModes.Ellipsis;
            SoulUi.Place(foot.rectTransform, Vector2.zero, new Vector2(1, 0), new Vector2(left, 12), new Vector2(-16, 42));
            SoulTooltip.Attach(card, SoulIconSet.Ui(SoulHall.RecordIcon(kind)), SoulHall.RecordName(kind), () => new List<SoulLine>
            {
                new SoulLine(SoulIconSet.Ui("race"), $"{record.Name} · {record.Race} {record.Job} · Lv.{record.Level}"),
                new SoulLine(SoulIconSet.Ui("party"), $"{record.Guild} · {SoulCampaign.DifficultyName((SoulDifficulty)record.Difficulty)} · {record.Day}일차 ({record.Date})"),
            });
        }

        // What the number was made of: the blow's skill and target, the floor of the trip.
        static string Detail(SoulHallRecord record)
        {
            string job = $"<color=#{SoulUi.Hex(SoulUi.SubText)}>{record.Race} {record.Job}</color>";
            switch (record.Kind)
            {
                case SoulRecordKind.Hit:
                    return $"{SoulUi.Colored(record.Skill ?? "공격", SoulUi.Soul)}" + (string.IsNullOrEmpty(record.Target) ? "" : $" → {record.Target}") + (record.Floor > 0 ? $" · {record.Floor}층" : "") + $"   {job}";
                case SoulRecordKind.TripGold:
                    return record.Floor > 0 ? $"{record.Floor}층 원정" : "";
                case SoulRecordKind.Level: case SoulRecordKind.Veteran: case SoulRecordKind.CareerKills:
                    return job;
                case SoulRecordKind.FastestWin:
                    return "";
                default:
                    return (record.Floor > 0 ? $"{record.Floor}층 원정   " : "") + job;
            }
        }

        // A standing figure in a tall box (the record holder), drawn from the kept look.
        static void Figure(RectTransform box, Sprite sprite, float height)
        {
            if (sprite == null)
            {
                var none = SoulUi.Icon(box, SoulIconSet.Ui("race"), 10);
                none.color = new Color(1, 1, 1, .15f);
                none.rectTransform.anchorMin = none.rectTransform.anchorMax = new Vector2(.5f, .5f);
                none.rectTransform.sizeDelta = new Vector2(height * .4f, height * .4f);
                return;
            }
            var mask = SoulUi.Rect("Mask", box);
            SoulUi.Stretch(mask, 2);
            mask.gameObject.AddComponent<RectMask2D>();
            var figure = SoulUi.Icon(mask, sprite, 10, "Face");
            figure.raycastTarget = false;
            var rect = figure.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, 0);
            rect.sizeDelta = new Vector2(height * 2.2f, height * 2.2f); // the whole body (the 64 px frame: it stands low in it)
            SoulPortraits.Place(rect, SoulPortraits.ShapeOf(sprite), -height * .08f, height);
        }

        // Text at exactly this size (SoulUi.Text lifts everything to a phone's reading size; small tags set it back).
        static TextMeshProUGUI Label(Transform parent, string text, float size, Color color, TextAlignmentOptions align)
        {
            var label = SoulUi.Text(parent, text, size, color, align);
            label.fontSize = size;
            return label;
        }
    }
}
