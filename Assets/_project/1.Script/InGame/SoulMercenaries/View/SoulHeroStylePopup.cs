using System.Collections.Generic;
using UnityEngine;

namespace SoulMercenaries
{
    // A mercenary's way of fighting (PopupType.SoulHeroStyle), opened from the rough look: its 성향 and what it does
    // now on the left; the style axes (방어 · 공격 · 진입 | 포지션 · 교전) as chips to pick — marked 추천 (the job's),
    // 선호 (its nature's), 능숙 or how far its practice has come, and 몰입 when it acts without hesitating. Its 숙련
    // against monsters is on the rough look (SoulHeroPopup). Built from the sheet's shared pieces (FeatureBox, KitChip).
    public sealed class SoulHeroStylePopup : SoulHeroWindow
    {
        const float LeftWidth = 470;
        static readonly Color ChosenFill = new Color(.12f, .2f, .32f, 1f);

        public static void Open(SoulMercenary hero) => Open(InRoster(hero));

        public static void Open(System.Func<SoulMercenary> source)
        {
            if (PopupManager.Instance == null || SoulCampaign.Current == null) return;
            PopupManager.Instance.Open<SoulHeroStylePopup>(PopupType.SoulHeroStyle)?.Bind(source, null);
        }

        protected override void BuildHero(RectTransform body, SoulMercenary hero)
        {
            HeroHeading(body, hero, null);
            var left = HeroColumn(body, 0, LeftWidth);
            SoulKit.Section(left, "성향");
            var nature = hero.Nature;
            var prefer = new List<string>();
            foreach (SoulStyleAxis axis in System.Enum.GetValues(typeof(SoulStyleAxis))) prefer.Add(SoulTemper.OptionName(axis, SoulTemper.Preferred(nature, axis)));
            var box = FeatureBox(left, SoulIconSet.Stat(StatType.Will), SoulTemper.Name(nature),
                $"{SoulTemper.Effect(nature)}\n<color=#{SoulUi.Hex(SoulUi.SubText)}>선호  {string.Join(" · ", prefer)}</color>", SoulKit.NatureColor, 96);
            SoulTooltip.Attach(box, SoulIconSet.Stat(StatType.Will), "성향 · " + SoulTemper.Name(nature), () => SoulDescribe.NatureLines(hero, Campaign.PartyOf(hero)?.Members));
            SoulKit.Section(left, "반응", $"{SoulTemper.ReactChance(hero) * 100:0}%");
            SoulKit.Lines(left, new List<SoulLine> { new SoulLine(null, $"레벨 {SoulTemper.ReactLevel(hero) * 100:0}% · 훈련 +{SoulTemper.ReactTraining(hero) * 100:0}% · 방어 스타일 +{SoulTemper.ReactStyle(hero) * 100:0}%") });
            SoulKit.Section(left, "현재 행동");
            SoulKit.Lines(left, SoulTemper.Behaviors(hero).ConvertAll(line => new SoulLine(null, line)));

            // the shorter axes, the longer ones beside them
            float each = (body.rect.width - LeftWidth - 24 - 16) / 2;
            var middle = HeroColumn(body, LeftWidth + 24, each);
            var right = HeroColumn(body, LeftWidth + 24 + each + 16, 0);
            bool owned = Campaign.InCompany(hero); // a style can change down in the dungeon too
            void Axis(Transform column, SoulStyleAxis axis)
            {
                SoulKit.Section(column, SoulTemper.AxisName(axis), SoulTemper.Fits(hero, axis) ? SoulUi.Colored("<b>몰입</b>", SoulUi.Good) : null);
                var grid = SoulKit.FitGrid(column, 300, KitCell.y, 8, 2);
                for (int value = 0; value < SoulTemper.OptionCounts[(int)axis]; value++) Option(grid, hero, axis, value, owned);
            }
            Axis(middle, SoulStyleAxis.Defense);
            Axis(middle, SoulStyleAxis.Attack);
            Axis(middle, SoulStyleAxis.Entry);
            Axis(right, SoulStyleAxis.Position);
            Axis(right, SoulStyleAxis.Engage);
        }

        // One option as a kit chip: its name, and 추천 / 선호 / 능숙 (or how far along) under it; the chosen one filled.
        void Option(Transform grid, SoulMercenary hero, SoulStyleAxis axis, int value, bool owned)
        {
            bool chosen = SoulTemper.Chosen(hero, axis) == value;
            bool allowed = SoulTemper.Allowed(hero, axis, value);
            var marks = new List<string>();
            if (SoulTemper.Recommended(hero, axis) == value) marks.Add(SoulUi.Colored("추천", SoulUi.Accent));
            float practice = SoulTemper.Practice(hero, axis, value);
            if (SoulTemper.Preferred(hero.Nature, axis) == value) marks.Add(SoulUi.Colored("선호", SoulKit.NatureColor));
            else if (practice >= 1) marks.Add(SoulUi.Colored("능숙", SoulUi.Good));
            else marks.Add($"{practice * 100:0}%");
            var chip = KitChip(grid, SoulDescribe.StyleIcon(axis, value), $"<b>{SoulTemper.OptionName(axis, value)}</b>\n<size=24>{string.Join(" · ", marks)}</size>",
                chosen ? SoulUi.Good : SoulUi.PanelBorder, !allowed, 0, chosen ? ChosenFill : (Color?)null);
            SoulTooltip.Attach(chip, SoulDescribe.StyleIcon(axis, value), $"{SoulTemper.AxisName(axis)} · {SoulTemper.OptionName(axis, value)}", () => SoulDescribe.StyleLines(hero, axis, value));
            if (owned && allowed && !chosen)
                SoulUi.Clickable(chip.gameObject).onClick.AddListener(() => Campaign.SetStyle(hero, axis, value));
        }
    }
}
