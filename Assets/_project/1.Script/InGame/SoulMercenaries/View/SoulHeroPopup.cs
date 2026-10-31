using UnityEngine;

namespace SoulMercenaries
{
    // The rough look at a mercenary (PopupType.SoulHero), the first thing a click on a mercenary opens: the heading
    // with 자세히 보기 (SoulHeroDetailPopup) and the opener's buttons, the six main stats and the key combat numbers
    // as big icons, the gear it wears (a slot opens SoulHeroEquipPopup); on the right its talents (icons), skills,
    // passives and souls. 레벨업 opens the level-up's cards (SoulLevelUpPopup).
    public sealed class SoulHeroPopup : SoulHeroWindow
    {
        const float LeftWidth = 720;

        static readonly StatType[] MainStats = { StatType.Strength, StatType.Vitality, StatType.Agility, StatType.Magic, StatType.Will, StatType.Luck };
        static readonly StatType[] KeyStats = { StatType.MaxHp, StatType.MaxStamina, StatType.MaxMp, StatType.Attack, StatType.Armor, StatType.Evasion, StatType.Accuracy, StatType.ActionSpeed };

        public static void Open(SoulMercenary hero, System.Action<Transform, SoulMercenary> actions = null) => Open(InRoster(hero), actions);

        public static void Open(System.Func<SoulMercenary> source, System.Action<Transform, SoulMercenary> actions = null)
        {
            if (PopupManager.Instance == null || SoulCampaign.Current == null) return;
            PopupManager.Instance.Open<SoulHeroPopup>(PopupType.SoulHero)?.Bind(source, actions);
        }

        protected override void BuildHero(RectTransform body, SoulMercenary hero)
        {
            var rules = Campaign.Rules;
            HeroHeading(body, hero, row =>
            {
                var more = SoulUi.Button(row, "자세히 보기", SoulUi.TabActive, () => SoulHeroDetailPopup.Open(Source, Actions), 20, SoulIconSet.Ui("expand"));
                SoulUi.Layout(more.gameObject, 190, 50);
                var style = SoulUi.Button(row, "전투 스타일", SoulUi.TabInactive, () => SoulHeroStylePopup.Open(Source), 20, SoulIconSet.Stat(StatType.Will));
                SoulUi.Layout(style.gameObject, 190, 50);
                if (Campaign.LevelOffer(hero) != null)
                {
                    // the sheet makes way for the cards and comes back after them
                    var (source, actions) = (Source, Actions);
                    var level = SoulUi.Button(row, $"레벨업 {hero.PendingLevels}", SoulUi.Accent, () =>
                    {
                        Close();
                        SoulLevelUpPopup.Open(hero, () => Open(source, actions));
                    }, 20, SoulIconSet.Ui("level"));
                    SoulUi.Layout(level.gameObject, 160, 50);
                }
                Actions?.Invoke(row, hero);
            });

            var left = HeroColumn(body, 0, LeftWidth);
            SoulKit.Section(left, "주 스탯");
            var main = SoulKit.Grid(left, new Vector2(220, 80), 10);
            foreach (var stat in MainStats)
            {
                var id = stat;
                var box = StatBox(main, SoulIconSet.Stat(stat), $"{hero.Stats.Total(stat):0.#}", SoulDescribe.StatColor(rules, stat), 52);
                SoulTooltip.Attach(box, SoulIconSet.Stat(id), SoulDescribe.StatName(rules, id), () => SoulDescribe.UpperTooltip(hero, id, rules));
            }
            SoulKit.Section(left, "전투");
            var key = SoulKit.Grid(left, new Vector2(164, 64), 8);
            foreach (var stat in KeyStats)
            {
                var id = stat;
                var box = StatBox(key, SoulIconSet.Stat(stat), SoulDescribe.Value(stat, SoulDescribe.CombatValue(hero, stat)), Color.white, 42);
                SoulTooltip.Attach(box, SoulIconSet.Stat(id), SoulStatRules.CombatName(id), () => SoulDescribe.CombatTooltip(hero, id, rules));
            }
            var gearRow = SoulKit.Section(left, "장비", $"{hero.Equipment.Count}");
            bool owned = Campaign.Roster.Contains(hero);
            if (owned) SoulUi.Layout(AutoEquipButton(gearRow, hero).gameObject, 120, 34);
            var gear = SoulKit.Grid(left, new Vector2(96, 96), 8);
            foreach (var (slot, index, _) in DollSlots)
            {
                var (at, place) = (slot, index);
                UnityEngine.Events.UnityAction equip = owned ? () => SoulHeroEquipPopup.Open(hero, at, place) : (UnityEngine.Events.UnityAction)null;
                var item = SlotItem(hero, slot, index);
                if (item != null) ItemTile(gear, item, 96, false, equip, hero);
                else SoulKit.Tile(gear, SlotIcon(slot), 96, SoulKit.Empty, null, null, false, true, equip);
            }
            HeroWounds(left, hero, owned);

            var right = HeroColumn(body, LeftWidth + 24, 0);
            HeroTalents(right, hero, false);
            HeroSkills(right, hero);
            HeroPassives(right, hero);
            HeroSouls(right, hero, false);
        }
    }
}
