using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SoulMercenaries
{
    // ── 영혼 제단: 보관한 영혼(구슬)과 용병, 흡수·분리 ─────────────
    // Left: the kept souls and the company. Right, laid out like 서고: the chosen mercenary's numbers (what the picked soul would change, like 무기고), its
    // soul slots, then the soul picked (kept or carried) with its stats and what it carries as icon tiles; 자세히 보기 for the rest.
    // 흡수 / Lv 업 / 분리 sit pinned under the panel's scroll.

    public sealed class SoulAltarPopup : SoulBuildingPopup
    {
        protected override SoulBuildingKind Kind => SoulBuildingKind.SoulAltar;
        int selectedHero;
        SoulData kept, carried; // a soul from the vault, or one the selected mercenary carries

        static readonly Color AltarPurple = new Color(.45f, .3f, .6f);
        const float Ability = 80, SoulFace = 96;

        protected override void BuildBody(RectTransform body, int tab)
        {
            if (kept != null && !Campaign.Vault.Contains(kept)) kept = null;
            if (Campaign.Roster.Count == 0) return;
            selectedHero = Mathf.Clamp(selectedHero, 0, Campaign.Roster.Count - 1);
            var hero = Campaign.Roster[selectedHero];
            if (carried != null && !hero.Souls.Contains(carried)) carried = null;
            var (mainArea, sideArea) = SoulKit.Split(body, 780);
            var main = SoulKit.Scroll(mainArea);

            SoulKit.Section(main, "보관한 영혼", $"{Campaign.Vault.Count}");
            var orbs = SoulKit.TileGrid(main, 92, 10);
            var kinds = new List<SoulData>();
            foreach (var soul in Campaign.Vault) if (!kinds.Contains(soul)) kinds.Add(soul);
            foreach (var soul in kinds)
            {
                var one = soul;
                int count = Campaign.Vault.FindAll(s => s == soul).Count;
                var tile = SoulKit.SoulTile(orbs, soul, 96, SoulUi.Soul, count > 1 ? $"×{count}" : null, null, kept == soul, false,
                    () => { kept = one; carried = null; Refresh(); });
                SoulKit.GradeTag(tile, soul.Grade);
                SoulTooltip.Attach(tile, SoulKit.SoulIcon(one), $"{one.OriginMonster}의 영혼", () => SoulLinesFor(one));
            }

            SoulKit.Section(main, "용병");
            var cards = SoulKit.FitGrid(main, HeroCardWidth, HeroCardHeight, 10);
            for (int i = 0; i < Campaign.Roster.Count; i++)
            {
                int index = i;
                var who = Campaign.Roster[i];
                HeroCard(cards, who, i == selectedHero, () => { selectedHero = index; carried = null; Refresh(); }, $"{who.Souls.Count}/{who.SoulSlots}", SoulUi.Soul);
            }

            var picked = carried ?? kept;
            var side = SoulKit.Side(sideArea, picked != null ? 52 : 0, out var foot);
            // who it is, the way to its sheet (skills, passives, talents live there)
            var title = HeroTitleLine(side, hero);
            var more = SoulUi.Button(title, "자세히 보기", SoulUi.TabInactive, () => OpenSheet(hero), 20, SoulIconSet.Ui("expand"));
            SoulUi.Layout(more.gameObject, 190, 44);

            // the six main stats as 서고 shows them, and what absorbing (or taking out) the picked soul would do to them — like 무기고
            var numbers = new List<(StatType stat, TextMeshProUGUI text, Image box)>();
            var mainStats = SoulKit.FitGrid(side, 220, 72, 8, 3);
            foreach (var stat in SoulSheetKit.MainStats)
            {
                var tile = SoulSheetKit.StatTile(mainStats, hero, stat, Campaign.Rules);
                numbers.Add((stat, tile.GetComponentsInChildren<TextMeshProUGUI>()[1], tile.GetComponent<Image>())); // (the name, then the number)
            }
            SoulMercenary was = null, would = null;
            if (carried != null) (was, would) = Campaign.AltarCopies(hero, carried, true);
            else if (kept != null && Campaign.AbsorbBlock(hero, kept) == null) (was, would) = Campaign.AltarCopies(hero, kept, false);
            ShowStatChange(numbers, hero, was, would);

            SoulUi.Layout(SoulKit.Section(side, "영혼 슬롯", $"{hero.Souls.Count}/{hero.SoulSlots}").gameObject, -1, 40);
            var slots = SoulKit.Grid(side, new Vector2(84, 84), 8);
            for (int i = 0; i < hero.SoulSlots; i++)
            {
                if (i >= hero.Souls.Count) { EmptySeat(slots, SoulIconSet.Ui("soul")); continue; }
                var soul = hero.Souls[i];
                var tile = SoulKit.SoulTile(slots, soul, 84, SoulUi.Soul, $"Lv{hero.SoulLevel(soul)}", null, carried == soul, false, () => { carried = soul; kept = null; Refresh(); });
                SoulTooltip.Attach(tile, SoulKit.SoulIcon(soul), $"{soul.OriginMonster}의 영혼", () => SoulLinesFor(soul, hero.SoulLevel(soul)));
            }

            if (carried != null)
            {
                var soul = carried;
                int held = hero.SoulLevel(soul);
                SoulDetail(side, hero, soul, held, $"{soul.Grade}등급 · Lv.{held}/{soul.MaxLevel}");
                int cost = Campaign.ReleaseCost(soul);
                // every soul it took goes back to the vault
                string price = cost > 0 ? $" — {cost} 금화" : "";
                var release = SoulKit.Action(foot, (held > 1 ? $"분리 (영혼 {held}개)" : "분리") + price, AltarPurple, Campaign.Gold >= cost,
                    () => { Campaign.Release(hero, soul); carried = null; }, 52, SoulIconSet.Ui("soul"));
                SoulUi.Layout(release.gameObject, -1, 52, 1);
                return;
            }
            if (kept == null) return;
            var chosen = kept;
            string absorbBlock = Campaign.AbsorbBlock(hero, chosen);
            int now = hero.SoulLevel(chosen); // the same soul again: its level goes up
            int after = now > 0 && absorbBlock == null ? now + 1 : Mathf.Max(1, now); // what it would be after absorbing
            string levels = now == 0 ? $"최대 Lv.{chosen.MaxLevel}" : after > now ? $"Lv.{now} → {after}/{chosen.MaxLevel}" : $"Lv.{now}/{chosen.MaxLevel}";
            SoulDetail(side, hero, chosen, after, $"{chosen.Grade}등급 · {levels}");
            var absorb = SoulKit.Action(foot, absorbBlock ?? (now > 0 ? $"{hero.Name}: 영혼 Lv.{now} → {now + 1}" : $"{hero.Name}에게 흡수"), AltarPurple, absorbBlock == null,
                () => { Campaign.AbsorbAtAltar(hero, chosen); kept = null; }, 52, SoulIconSet.Ui("soul"));
            SoulUi.Layout(absorb.gameObject, -1, 52, 1);
            // 영혼술사: the soul eaten instead, for 영혼 포식 (its grade in stacks)
            if (!SoulJobGrowth.Has(hero, SoulGrowthKind.SoulFeast)) return;
            var feast = SoulKit.Action(foot, $"포식 (+{SoulJobGrowth.FeastStacks(chosen)})", SoulUi.Bad, Campaign.FeastBlock(hero, chosen) == null,
                () => { Campaign.FeastAtAltar(hero, chosen); kept = null; }, 52, SoulIconSet.Ui("soul"));
            SoulUi.Layout(feast.gameObject, -1, 52, 1);
        }

        // The soul picked: its picture, name and grade, its stats at the level shown beside them; under it, what it carries
        // — talents, skills and passives as tiles (Lv: what the soul gives).
        void SoulDetail(Transform side, SoulMercenary hero, SoulData soul, int level, string note)
        {
            var rules = Campaign.Rules;
            SoulUi.Layout(SoulUi.Rect("Gap", side).gameObject, -1, 20); // set apart from the slots above
            var head = SoulUi.Row(side, SoulFace, 14);
            var face = SoulKit.SoulTile(head, soul, SoulFace, SoulUi.Soul, null, null, true);
            SoulKit.GradeTag(face, soul.Grade);
            SoulTooltip.Attach(face, SoulKit.SoulIcon(soul), $"{soul.OriginMonster}의 영혼", () => SoulLinesFor(soul, level));
            var texts = SoulUi.Rect("Texts", head);
            SoulUi.Vertical(texts.gameObject, 6).childAlignment = TextAnchor.MiddleLeft;
            SoulUi.Layout(texts.gameObject, -1, SoulFace, 1);
            var name = SoulUi.Name(texts, $"<b>{soul.OriginMonster}의 영혼</b>  <size=75%>{SoulUi.Colored(note, SoulUi.SubText)}</size>", SoulUi.Soul, TextAlignmentOptions.MidlineLeft, 30);
            name.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Layout(name.gameObject, -1, 40);
            var stats = SoulKit.FitGrid(texts, 180, 40, 6);
            foreach (var bonus in soul.CharacteristicStats)
            {
                var id = bonus.Stat;
                var chip = SoulUi.Chip(stats, SoulIconSet.Stat(id), $"{SoulDescribe.StatName(rules, id)} {SoulUi.Colored($"+{bonus.Value * HeroStatPipeline.SoulScaleFor(hero, soul, level):0}", SoulUi.Good)}",
                    SoulDescribe.StatColor(rules, id), 40);
                SoulTooltip.Attach(chip, SoulIconSet.Stat(id), SoulDescribe.StatName(rules, id), () => SoulDescribe.UpperTooltip(hero, id, rules));
            }

            bool carries = System.Array.Exists(soul.Talents, g => g.Talent != null) || System.Array.Exists(soul.ActiveSkills, s => s != null) || System.Array.Exists(soul.Passives, p => p != null);
            if (!carries) return;
            var grid = SoulUi.Row(side, Ability, 8);
            foreach (var grant in soul.Talents)
            {
                if (grant.Talent == null) continue;
                var talent = grant.Talent;
                var tile = SoulKit.Tile(grid, SoulDescribe.TalentIcon(talent), Ability, Color.clear, $"Lv{grant.Tier}", null, false, false, null, 4);
                SoulTooltip.Attach(tile, SoulDescribe.TalentIcon(talent), SoulDescribe.TalentTitle(hero, talent), () => SoulDescribe.TalentLines(hero, talent, rules));
            }
            foreach (var skill in soul.ActiveSkills)
            {
                if (skill == null) continue;
                var one = skill;
                int shown = Mathf.Clamp(level, 1, skill.MaxLevel);
                var tile = SoulKit.Tile(grid, SkillIcon(skill), Ability, Color.clear, $"Lv{shown}", shown >= skill.MaxLevel ? SoulUi.Accent : Color.white,
                    false, hero.SkillBlock(skill) != null, null, 4);
                SoulTooltip.Attach(tile, SkillIcon(one), SoulDescribe.SkillTitle(hero, one), () => SoulDescribe.SkillLines(hero, one, rules));
            }
            foreach (var passive in soul.Passives)
            {
                if (passive == null) continue;
                var one = passive;
                var tile = SoulKit.Tile(grid, PassiveIcon(passive), Ability, Color.clear, $"Lv{level}", null, false, false, null, 4);
                SoulTooltip.Attach(tile, PassiveIcon(one), SoulDescribe.PassiveTitle(hero, one), () => SoulDescribe.PassiveLines(hero, one, rules));
            }
        }

        static Sprite SkillIcon(SoulActiveSkillData skill) => skill.Icon != null ? skill.Icon : SoulIconSet.Ui("skill");
        static Sprite PassiveIcon(SoulPassiveSkillData passive) => passive.Icon != null ? passive.Icon : SoulIconSet.Ui("passive");
    }
}
