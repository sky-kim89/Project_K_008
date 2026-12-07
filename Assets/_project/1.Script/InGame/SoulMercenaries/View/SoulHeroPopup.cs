using System.Collections.Generic;
using UnityEngine;

namespace SoulMercenaries
{
    // The rough look at a mercenary (PopupType.SoulHero), the first thing a click on a mercenary opens: the heading
    // with 세부 스탯 (SoulHeroDetailPopup) and the opener's buttons on its info line (해고 apart at the line's right end), the six main stats as big tiles and the key combat numbers
    // as rows (the dungeon popup's look), the gear it wears (a slot opens the storehouse's 장비 on it); on the right its talents (icons), skills,
    // passives, souls and 숙련 (each kind of monster it knows). 레벨업 opens the level-up's cards (SoulLevelUpPopup).
    public sealed class SoulHeroPopup : SoulHeroWindow
    {
        const float LeftWidth = 760; // three stat rows to a line ("최대 스태미나" and its number)

        // the dungeon popup's 주요 스탯, with HP · stamina · MP in front (no bars here)
        static readonly StatType[] KeyStats =
        {
            StatType.MaxHp, StatType.MaxStamina, StatType.MaxMp, StatType.Attack, StatType.Armor, StatType.ActionSpeed,
            StatType.MoveSpeed, StatType.Accuracy, StatType.Evasion, StatType.PhysicalResist, StatType.MagicResist, StatType.SpellPower,
            StatType.CritChance, StatType.CritDamage,
        };

        bool dismissable; // the guild's roster: 해고 at the info line's right end, away from the other buttons

        public static void Open(SoulMercenary hero, System.Action<Transform, SoulMercenary> actions = null, bool dismissable = false) => Open(InRoster(hero), actions, dismissable);

        public static void Open(System.Func<SoulMercenary> source, System.Action<Transform, SoulMercenary> actions = null, bool dismissable = false)
        {
            if (PopupManager.Instance == null || SoulCampaign.Current == null) return;
            var popup = PopupManager.Instance.Open<SoulHeroPopup>(PopupType.SoulHero);
            if (popup == null) return;
            popup.Bind(source, actions);
            popup.dismissable = dismissable;
        }

        protected override void BuildHero(RectTransform body, SoulMercenary hero)
        {
            var rules = Campaign.Rules;
            HeroHeading(body, hero, row =>
            {
                var more = SoulUi.Button(row, "세부 스탯", SoulUi.TabActive, () => SoulHeroDetailPopup.Open(Source), 20, SoulIconSet.Ui("expand"));
                SoulUi.Layout(more.gameObject, 190, 50);
                var style = SoulUi.Button(row, "전투 스타일", SoulUi.TabInactive, () => SoulHeroStylePopup.Open(Source), 20, SoulIconSet.Stat(StatType.Will));
                SoulUi.Layout(style.gameObject, 190, 50);
                if (Campaign.LevelOffer(hero) != null)
                {
                    // the sheet makes way for the cards and comes back after them
                    var (source, actions, dismiss) = (Source, Actions, dismissable);
                    var level = SoulUi.Button(row, $"레벨업 {hero.PendingLevels}", SoulUi.Accent, () =>
                    {
                        Close();
                        SoulLevelUpPopup.Open(hero, () => Open(source, actions, dismiss));
                    }, 20, SoulIconSet.Ui("level"));
                    SoulUi.Layout(level.gameObject, 160, 50);
                }
                Actions?.Invoke(row, hero);
                if (dismissable && Campaign.Roster.Contains(hero) && Campaign.Roster.Count > 1)
                {
                    SoulUi.Layout(SoulUi.Rect("Gap", row).gameObject, 0, -1, 1); // 해고 apart at the line's right end
                    var dismiss = SoulUi.Button(row, "해고", new Color(.45f, .16f, .16f),
                        () => Confirm("dismiss", $"정말 해고하시겠습니까?\n<size=24><color=#{SoulUi.Hex(SoulUi.Accent)}>{hero.Name}</color> · 장착한 장비도 함께 떠납니다</size>", () => Campaign.Dismiss(hero)),
                        20, SoulIconSet.Ui("exit"));
                    SoulUi.Layout(dismiss.gameObject, 150, 50);
                }
            });

            // laid out like the dungeon's mercenary popup: big main-stat tiles, stat rows, icon tiles on the right.
            // The left side fits without scrolling (≈725 tall, the column is ≥ 735 even on a 21:9 phone): main stats 3×2,
            // key stats 3×4, gear one row; wounds go to the right.
            var left = HeroColumn(body, 0, LeftWidth, true);
            SoulSheetKit.Section(left, "기본 스탯", null);
            var main = SoulKit.FitGrid(left, 200, 84, 12, 3);
            foreach (var stat in SoulSheetKit.MainStats) SoulSheetKit.StatTile(main, hero, stat, rules);
            SoulSheetKit.Section(left, "주요 스탯", null);
            var key = SoulKit.FitGrid(left, 200, 56, 8, 3);
            foreach (var stat in KeyStats) SoulSheetKit.StatRow(key, hero, stat, rules);
            var gearRow = SoulSheetKit.Section(left, $"장비 {hero.Equipment.Count}", Campaign.IsAway(hero) ? "원정 중" : null); // gear waits for home
            SoulUi.Layout(SoulUi.Rect("Gap", gearRow).gameObject, -1, -1, 1);
            bool owned = Campaign.Roster.Contains(hero);
            if (owned) SoulUi.Layout(AutoEquipButton(gearRow, hero).gameObject, 120, 34);
            var gear = SoulKit.TileGrid(left, 96, 8, DollSlots.Length);
            foreach (var (slot, index, _) in DollSlots)
            {
                var (at, place) = (slot, index);
                UnityEngine.Events.UnityAction equip = owned ? () => SoulStoragePopup.OpenGear(hero, at, place) : (UnityEngine.Events.UnityAction)null;
                var item = SlotItem(hero, slot, index);
                if (item != null) ItemTile(gear, item, 96, false, equip, hero);
                else SoulKit.Tile(gear, SlotIcon(slot), 96, SoulKit.Empty, null, null, false, true, equip);
            }
            var right = HeroColumn(body, LeftWidth + 24, 0);
            HeroWounds(right, hero, owned);
            SoulSheetKit.Abilities(right, hero, rules, Refresh);
            SoulSheetKit.Section(right, $"영혼 {hero.Souls.Count}/{hero.SoulSlots}", hero.Souls.Count == 0 ? "없음" : null);
            var souls = SoulUi.Flow(right, new Vector2(SoulSheetKit.AbilityTile, SoulSheetKit.AbilityTile), 10);
            foreach (var soul in hero.Souls)
            {
                var kept = soul;
                var tile = SoulSheetKit.MonsterTile(souls, soul.Source, SoulSheetKit.AbilityTile, $"Lv.{hero.SoulLevel(soul)}");
                SoulTooltip.Attach(tile, SoulKit.SoulIcon(kept), $"{kept.OriginMonster}의 영혼  <size=24>{kept.Grade}등급</size>", () => SoulLinesFor(kept, hero.SoulLevel(kept)));
            }
            Mastery(right, hero);
        }

        // 숙련: every kind of monster it has fought down or been hit by, the best known first; the grade on the tile
        // once it knows the kind (익숙 and up), the rest in the tooltip.
        static void Mastery(Transform column, SoulMercenary hero)
        {
            var kinds = new List<SoulMonsterData>();
            foreach (var entry in hero.Codex.Values) if (entry.Monster != null) kinds.Add(entry.Monster);
            foreach (var monster in hero.HitsTaken.Keys) if (monster != null && !kinds.Contains(monster)) kinds.Add(monster);
            kinds.Sort((a, b) => SoulTemper.Experience(hero, b).CompareTo(SoulTemper.Experience(hero, a)));
            SoulSheetKit.Section(column, $"몬스터 숙련 {kinds.Count}종", kinds.Count == 0 ? "없음" : null);
            var grid = SoulUi.Flow(column, new Vector2(SoulSheetKit.AbilityTile, SoulSheetKit.AbilityTile), 10);
            foreach (var monster in kinds)
            {
                int tier = SoulTemper.Mastery(hero, monster);
                var tile = SoulSheetKit.MonsterTile(grid, monster, SoulSheetKit.AbilityTile, tier > 0 ? SoulTemper.MasteryName(tier) : null);
                SoulTooltip.Attach(tile, SoulIconSet.Ui("kills"), $"{monster.Name}  <size=24>{SoulTemper.MasteryName(tier)}</size>", () => MasteryLines(hero, monster));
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
                lines.Add(new SoulLine(null, $"주는 피해 +{SoulTemper.MasteryDamage * 100 * tier:0}% · 받는 피해 -{SoulTemper.MasteryDamage * 100 * tier:0}% · 공격을 {SoulTemper.MasteryRead * tier:0.00}초 빨리 읽음 · 반응 +{SoulTemper.ReactMastery(hero, monster) * 100:0}%"));
            if (tier < SoulTemper.MasteryPoints.Length)
                lines.Add(new SoulLine(null, SoulUi.Colored($"{SoulTemper.MasteryName(tier + 1)}까지 {SoulTemper.MasteryPoints[tier] - SoulTemper.Experience(hero, monster)}", SoulUi.SubText)));
            return lines;
        }
    }
}
