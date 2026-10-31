using System.Collections.Generic;
using UnityEngine;

namespace SoulMercenaries
{
    // A mercenary's way of fighting (PopupType.SoulHeroStyle), opened from the rough look: its 성향 and what it does
    // now on the left; the three style axes (방어 · 공격 · 포지션) as chips to pick — marked 추천 (the job's), 선호 (its
    // nature's), 능숙 or how far its practice has come, and 몰입 when it acts without hesitating — and its 숙련
    // against each kind of monster on the right. Built from the sheet's shared pieces (FeatureBox, KitChip, MonsterChip).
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
            SoulKit.Section(left, "현재 행동");
            SoulKit.Lines(left, SoulTemper.Behaviors(hero).ConvertAll(line => new SoulLine(null, line)));

            var right = HeroColumn(body, LeftWidth + 24, 0);
            bool owned = Campaign.Roster.Contains(hero);
            foreach (SoulStyleAxis axis in System.Enum.GetValues(typeof(SoulStyleAxis)))
            {
                SoulKit.Section(right, SoulTemper.AxisName(axis), SoulTemper.Fits(hero, axis) ? SoulUi.Colored("<b>몰입</b>", SoulUi.Good) : null);
                var grid = SoulKit.Grid(right, KitCell, 8);
                for (int value = 0; value < SoulTemper.OptionCounts[(int)axis]; value++) Option(grid, hero, axis, value, owned);
            }
            Mastery(right, hero);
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

        // 숙련: every kind of monster it has fought down or been hit by, the best known first.
        void Mastery(Transform column, SoulMercenary hero)
        {
            var kinds = new List<SoulMonsterData>();
            foreach (var entry in hero.Codex.Values) if (entry.Monster != null) kinds.Add(entry.Monster);
            foreach (var monster in hero.HitsTaken.Keys) if (monster != null && !kinds.Contains(monster)) kinds.Add(monster);
            kinds.Sort((a, b) => SoulTemper.Experience(hero, b).CompareTo(SoulTemper.Experience(hero, a)));
            SoulKit.Section(column, "숙련", $"{kinds.Count}종");
            var grid = SoulKit.Grid(column, KitCell, 8);
            for (int i = 0; i < kinds.Count && i < 15; i++)
            {
                var monster = kinds[i];
                int tier = SoulTemper.Mastery(hero, monster);
                var chip = MonsterChip(grid, monster, $"{monster.Name} <size=24>{SoulUi.Colored(SoulTemper.MasteryName(tier), tier > 0 ? SoulUi.Good : SoulUi.SubText)} {SoulTemper.Experience(hero, monster)}</size>",
                    tier > 0 ? SoulUi.Good : SoulUi.PanelBorder);
                SoulTooltip.Attach(chip, SoulIconSet.Ui("kills"), $"{monster.Name} · {SoulTemper.MasteryName(tier)}", () => MasteryLines(hero, monster));
            }
        }

        static List<SoulLine> MasteryLines(SoulMercenary hero, SoulMonsterData monster)
        {
            int tier = SoulTemper.Mastery(hero, monster);
            hero.Codex.TryGetValue(monster.Id, out var entry);
            hero.HitsTaken.TryGetValue(monster, out int hits);
            var lines = new List<SoulLine>
            {
                new SoulLine(SoulIconSet.Ui("kills"), $"쓰러뜨림 {(entry != null ? entry.Defeated : 0)} · 맞아본 경험 {hits}"),
                new SoulLine(null, tier > 0 ? "공격의 무게를 알고 판단 (위험하면 피하고, 가벼우면 버팀)" : "공격의 무게를 아직 모름 (방어 스타일대로 판단)"),
            };
            if (tier > 0)
                lines.Add(new SoulLine(null, $"주는 피해 +{SoulTemper.MasteryDamage * 100 * tier:0}% · 받는 피해 -{SoulTemper.MasteryDamage * 100 * tier:0}% · 공격을 {SoulTemper.MasteryRead * tier:0.00}초 빨리 읽음"));
            if (tier < SoulTemper.MasteryPoints.Length)
                lines.Add(new SoulLine(null, SoulUi.Colored($"{SoulTemper.MasteryName(tier + 1)}까지 {SoulTemper.MasteryPoints[tier] - SoulTemper.Experience(hero, monster)}", SoulUi.SubText)));
            return lines;
        }
    }
}
