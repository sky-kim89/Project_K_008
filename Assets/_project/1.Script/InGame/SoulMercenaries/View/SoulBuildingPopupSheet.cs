using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace SoulMercenaries
{
    // Mercenary pieces shared by the buildings and the two mercenary popups (SoulHeroPopup: the rough look,
    // SoulHeroDetailPopup: everything): the heading, the gear column, every stat by name, patterns / skills /
    // passives / souls as named chips, and the roster card the guild lists mercenaries with.
    public abstract partial class SoulBuildingPopup
    {
        protected float HeadingHeight = 152;

        // ── opening the mercenary popups ─────────────────────────

        // The rough look first (its 자세히 보기 opens everything); actions: buttons at the right end of its heading.
        protected void OpenSheet(SoulMercenary hero, System.Action<Transform, SoulMercenary> actions = null) => SoulHeroPopup.Open(hero, actions);

        // ── the heading ──────────────────────────────────────────

        // Portrait, name, title · race job · level · nature · 자질, experience · 컨디션 · load · fatigue, the
        // concept; buttons on the race · job · level line, right after its text.
        protected void HeroHeading(RectTransform parent, SoulMercenary hero, System.Action<Transform> actions)
        {
            HeadingHeight = 152;
            var row = SoulUi.Rect("Heading", parent);
            SoulUi.Place(row, new Vector2(0, 1), Vector2.one, new Vector2(0, -HeadingHeight), Vector2.zero);
            var face = SoulUi.Portrait(row, SoulPortraits.For(hero), 136, SoulIconSet.Ui("race"), 2.6f, .38f);
            SoulUi.Place(face, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -136), new Vector2(136, 0));
            SoulKit.JobBadge(face, hero, 44);
            var texts = SoulUi.Rect("Identity", row);
            SoulUi.Place(texts, new Vector2(0, 1), Vector2.one, new Vector2(160, -HeadingHeight + 8), new Vector2(-200, 0));
            SoulUi.Vertical(texts.gameObject, 6);
            var name = SoulUi.Text(texts, hero.Name + (hero.Recruit != null && !string.IsNullOrEmpty(hero.Recruit.Title) ? $"  <size=28>{hero.Recruit.Title}</size>" : ""), 38, Color.white);
            name.fontStyle = FontStyles.Bold;
            var about = SoulUi.Text(texts, $"{hero.Race.Id} · {hero.Job} · {hero.LevelText} · {SoulTemper.Name(hero.Nature)} · {SoulDescribe.AptitudeText(hero)}", 28, SoulUi.SubText);
            if (actions != null)
            {
                // the buttons float on their own layer beside this line (a child of the text, out of the column's layout),
                // so their touch size never spreads the three lines apart
                SoulUi.FitLine(about, 18); // one line; shrinks (with SoulBesideText's margin) when a translation runs long
                var line = SoulUi.Rect("Actions", about.transform);
                SoulUi.Place(line, new Vector2(0, .5f), new Vector2(1, .5f), new Vector2(about.preferredWidth + 24, -40), new Vector2(0, 40));
                SoulUi.Horizontal(line.gameObject, 14).childAlignment = TextAnchor.MiddleLeft;
                actions(line);
                line.gameObject.AddComponent<SoulBesideText>().Text = about;
            }
            string state = ConditionText(hero) + "  ·  " + LoadText(hero);
            if (hero.ExperienceToNext > 0) state += $"  ·  경험치 {hero.Experience}/{hero.ExperienceToNext}";
            if (SoulFatigue.Tier(hero.Fatigue) > 0) state += SoulUi.Colored($"  ·  피로 {hero.Fatigue:0}", SoulUi.Bad);
            SoulUi.Text(texts, state, 26, SoulUi.SubText);
            SoulTooltip.Attach(face, SoulIconSet.Stat(StatType.Will), "성향 · " + SoulTemper.Name(hero.Nature), () =>
            {
                var lines = SoulDescribe.NatureLines(hero, Campaign.PartyOf(hero)?.Members);
                if (hero.Recruit != null && !string.IsNullOrEmpty(hero.Recruit.Synopsis)) lines.Insert(0, new SoulLine(null, hero.Recruit.Synopsis));
                if (hero.Recruit != null && !string.IsNullOrEmpty(hero.Recruit.Concept)) lines.Insert(0, new SoulLine(null, hero.Recruit.Concept));
                return lines;
            });
        }

        public static string ConditionText(SoulMercenary hero)
        {
            string text = $"컨디션 {hero.Condition:0} {SoulCondition.Name(hero.Condition)}";
            return SoulCondition.Slumping(hero) ? SoulUi.Colored(text, SoulUi.Bad) : text;
        }

        // A column under the heading: from left (width 0: to the right edge). fixed: no scroll, laid out to fit.
        protected RectTransform HeroColumn(RectTransform parent, float left, float width, bool fixedHeight = false)
        {
            var column = SoulUi.Rect("Column", parent);
            SoulUi.Place(column, Vector2.zero, width > 0 ? new Vector2(0, 1) : Vector2.one,
                new Vector2(left, 0), new Vector2(width > 0 ? left + width : 0, -HeadingHeight - 16));
            if (!fixedHeight) return SoulKit.Scroll(column);
            SoulUi.Vertical(column.gameObject, 10).padding = new RectOffset(4, 12, 4, 4); // the scroll list's spacing and padding
            return column;
        }

        // ── gear ─────────────────────────────────────────────────

        // 자동 장착: the storehouse's best for this one, after a question; greyed out when nothing is better.
        protected Button AutoEquipButton(Transform parent, SoulMercenary hero)
        {
            bool better = Campaign.NextUpgrade(hero, out _) != null;
            var auto = SoulUi.Button(parent, "자동 장착", better ? SoulUi.TabActive : SoulUi.TabInactive,
                () => Confirm("autoequip", $"무기고에서 더 나은 장비를 장착할까요?\n<size=24><color=#{SoulUi.Hex(SoulUi.Accent)}>{hero.Name}</color> · 교체되는 장비는 무기고로 돌아갑니다</size>",
                    () => { var worn = Campaign.AutoEquip(hero); Message = worn.Count > 0 ? null : "더 나은 장비가 없습니다"; }), 18);
            auto.interactable = better;
            return auto;
        }

        protected void HeroWounds(Transform column, SoulMercenary hero, bool potion)
        {
            if (hero.Wounds <= 0) return;
            SoulKit.Section(column, "부상", $"{hero.Wounds}/{SoulMercenary.MaxWounds}");
            var wounds = SoulUi.Row(column, 36, 8);
            SoulUi.Icon(wounds, SoulIconSet.Status(SoulStatus.Bleed), 30);
            SoulKit.Pips(wounds, hero.Wounds, SoulMercenary.MaxWounds, SoulUi.Bad, new Color(.25f, .2f, .22f), 16);
            if (potion && Campaign.Potions > 0)
            {
                var use = SoulKit.Action(wounds, $"포션 ({Campaign.Potions})", SoulUi.TabInactive, true, () => Campaign.UsePotion(hero), 36, SoulIconSet.Ui("potion"));
                SoulUi.Layout(use.gameObject, 150, 36);
            }
            SoulTooltip.Attach(wounds, SoulIconSet.Status(SoulStatus.Bleed), "부상", () => WoundLines(hero));
        }

        // ── stats ────────────────────────────────────────────────

        // A big icon and its number (the name in the tooltip).
        protected static RectTransform StatBox(Transform parent, Sprite icon, string value, Color color, float height)
        {
            var box = SoulUi.Panel("Stat", parent, SoulUi.SlotBg, true);
            box.raycastTarget = true;
            float size = height - 10;
            var image = SoulUi.Icon(box.transform, icon, size);
            SoulUi.Place(image.rectTransform, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(5, -size / 2), new Vector2(5 + size, size / 2));
            var number = SoulUi.Text(box.transform, $"<b>{value}</b>", height * .5f, color, TextAlignmentOptions.MidlineLeft);
            number.textWrappingMode = TextWrappingModes.NoWrap;
            number.enableAutoSizing = true;
            number.fontSizeMin = 20;
            number.fontSizeMax = SoulUi.ReadableSize(height * .5f);
            SoulUi.Place(number.rectTransform, Vector2.zero, Vector2.one, new Vector2(size + 10, 0), new Vector2(-4, 0));
            return box.rectTransform;
        }

        // The numbers 무기고 and 영혼 제단 compare: the six main stats, then these combat numbers, three to a line.
        protected static readonly StatType[] CompareStats = { StatType.MaxHp, StatType.MaxStamina, StatType.MaxMp, StatType.Attack, StatType.Armor, StatType.SpellPower,
                                                              StatType.Accuracy, StatType.Evasion, StatType.ActionSpeed };
        protected const float CompareHeight = 52;

        // The boxes, numbers left out: ShowStatChange writes them.
        protected List<(StatType stat, TextMeshProUGUI text, Image box)> CompareBoxes(Transform column, SoulMercenary hero, float minWidth = 180)
        {
            var rules = StatRules;
            var numbers = new List<(StatType, TextMeshProUGUI, Image)>();
            var main = SoulKit.FitGrid(column, minWidth, CompareHeight, 8, 3);
            foreach (var stat in SoulSheetKit.MainStats)
            {
                var id = stat;
                var box = StatBox(main, SoulIconSet.Stat(stat), "", SoulDescribe.StatColor(rules, stat), CompareHeight);
                numbers.Add((stat, box.GetComponentInChildren<TextMeshProUGUI>(), box.GetComponent<Image>()));
                SoulTooltip.Attach(box, SoulIconSet.Stat(id), SoulDescribe.StatName(rules, id), () => SoulDescribe.UpperTooltip(hero, id, rules));
            }
            var combat = SoulKit.FitGrid(column, minWidth, CompareHeight, 8, 3);
            foreach (var stat in CompareStats)
            {
                var id = stat;
                var box = StatBox(combat, SoulIconSet.Stat(stat), "", Color.white, CompareHeight);
                numbers.Add((stat, box.GetComponentInChildren<TextMeshProUGUI>(), box.GetComponent<Image>()));
                SoulTooltip.Attach(box, SoulIconSet.Stat(id), SoulStatRules.CombatName(id), () => SoulDescribe.CombatTooltip(hero, id, rules));
            }
            return numbers;
        }

        // The numbers as they are — or, given the two copies, as they would be: the change beside them and the box tinted.
        protected static void ShowStatChange(List<(StatType stat, TextMeshProUGUI text, Image box)> numbers, SoulMercenary hero, SoulMercenary before, SoulMercenary after)
        {
            foreach (var (stat, text, box) in numbers)
            {
                if (text == null) continue;
                float moved = before != null && after != null ? SoulDescribe.CombatValue(after, stat) - SoulDescribe.CombatValue(before, stat) : 0;
                if (!SoulDescribe.Visible(stat, moved)) moved = 0;
                float value = SoulDescribe.CombatValue(hero, stat) + moved; // the value it would become
                string line = $"<b>{SoulDescribe.Value(stat, value)}</b>";
                if (moved != 0) line += " " + SoulUi.Colored($"<b>{SoulDescribe.Signed(stat, moved)}</b>", SoulDescribe.DeltaColor(stat, moved));
                text.text = line;
                if (box != null) box.color = moved != 0 ? Color.Lerp(SoulUi.SlotBg, SoulDescribe.DeltaColor(stat, moved), .3f) : SoulUi.SlotBg;
            }
        }

        // ── patterns, skills, passives, souls ────────────────────

        protected static readonly Vector2 KitCell = new Vector2(270, 88);

        // Named chips: as many as fit at KitCell; `columns` to the line in a narrow side panel, as square tiles.
        protected static RectTransform KitGrid(Transform column, int columns)
            => columns > 0 ? SoulKit.FitGrid(column, 100, 110, 6, columns) : SoulKit.FitGrid(column, KitCell.x, KitCell.y);

        // A talent or a skill: a chip, or the square tile a side panel uses (level: its Lv., 0 for none). No outline: the
        // art is its own frame.
        protected static RectTransform KitEntry(Transform parent, Sprite icon, string name, bool dim, int columns, int level = 0, float room = 0)
            => columns > 0 ? KitTile(parent, icon, name, dim, level)
                : KitChip(parent, icon, level > 0 ? $"{name} <size=24>Lv.{level}</size>" : name, Color.clear, dim, room, null, 76);

        // A framed box in its colour: a big icon, the title in that colour and what it is under it (성향).
        protected static RectTransform FeatureBox(Transform column, Sprite icon, string title, string body, Color shade, float height = 128)
        {
            height = Mathf.Max(168, height);
            var box = SoulUi.Framed("Feature", column, new Color(shade.r * .18f, shade.g * .18f, shade.b * .18f, .95f), shade, 2);
            box.GetComponent<Image>().raycastTarget = true;
            SoulUi.Layout(box.gameObject, -1, height);
            var image = SoulUi.Icon(box, icon, 44);
            SoulUi.Place(image.rectTransform, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(10, -22), new Vector2(54, 22));
            var text = SoulUi.Text(box, $"<b>{SoulUi.Colored(title, shade)}</b>\n<size=85%>{body}</size>", 18, Color.white, TextAlignmentOptions.MidlineLeft);
            // title and body shrink together until they fit the box (a translation runs longer than the Korean)
            text.textWrappingMode = TextWrappingModes.Normal;
            text.fontSizeMax = text.fontSize;
            text.fontSizeMin = 13;
            text.enableAutoSizing = true;
            SoulUi.Place(text.rectTransform, Vector2.zero, Vector2.one, new Vector2(64, 6), new Vector2(-8, -6));
            return box;
        }

        // ── cards and columns ────────────────────────────────────

        protected const float CardGap = 16;
        const float CardPadding = 16, CardFrame = 2;
        static readonly Color CardFill = new Color(SoulKit.PaneDark.r, SoulKit.PaneDark.g, SoulKit.PaneDark.b, 1);

        // A framed box whose children stack as a column: inside a scroll column it grows with what it holds (at least
        // `least` tall, so cards side by side end on one line); placed by anchors it keeps its size, its content at the top.
        protected static RectTransform Card(Transform parent, float least = 0)
        {
            var card = SoulUi.Framed("Card", parent, CardFill, SoulUi.PanelBorder, CardFrame);
            SoulUi.Layout(card.GetChild(0).gameObject, -1, -1).ignoreLayout = true; // the fill stays stretched under the column
            var layout = SoulUi.Vertical(card.gameObject, 6);
            layout.padding = new RectOffset((int)CardPadding, (int)CardPadding, 4, (int)CardPadding);
            // min only: taller content still grows it. The pooled object's own element (pool objects keep one; a second
            // added here would ride along to whatever the object becomes next)
            if (least > 0) SoulUi.Layout(card.gameObject, -1, -1).minHeight = least;
            return card;
        }

        // The room a card leaves its content inside a scroll column `width` wide (the scroll's padding, the card's).
        protected static float CardInner(float width) => width - 16 - CardPadding * 2 - CardFrame * 2;

        // How tall a card fills a scroll column from `top` to the parent's foot (the scroll's padding left out).
        protected static float CardHeight(RectTransform parent, float top) => parent.rect.height - top - 8;

        // A scrolling column from `left` (width 0: to the right edge), `top` to `bottom` down from the parent's top (0: its foot).
        protected static RectTransform ScrollColumn(RectTransform parent, float left, float width, float top, float bottom = 0)
        {
            var area = SoulUi.Rect("Column", parent);
            SoulUi.Place(area, new Vector2(0, bottom > 0 ? 1 : 0), new Vector2(width > 0 ? 0 : 1, 1),
                new Vector2(left, bottom > 0 ? -bottom : 0), new Vector2(width > 0 ? left + width : 0, -top));
            return SoulKit.Scroll(area);
        }

        // ── 전투 스타일 ──────────────────────────────────────────

        static readonly Color StyleChosenFill = SoulUi.SelectedBg;
        const float StyleChipMin = 175;
        static readonly SoulStyleAxis[] StyleFirst = { SoulStyleAxis.Defense, SoulStyleAxis.Attack, SoulStyleAxis.Entry };
        static readonly SoulStyleAxis[] StyleSecond = { SoulStyleAxis.Position, SoulStyleAxis.Engage };

        // Every style axis as two cards side by side, from `left` to the parent's right edge and `top` down: 방어 · 공격 ·
        // 진입 | 포지션 · 교전. The style window and 파티 설정 share it.
        protected void StyleBoard(RectTransform parent, float left, float top, SoulMercenary hero, bool owned)
        {
            float each = (parent.rect.width - left - CardGap) / 2;
            var first = Card(ScrollColumn(parent, left, each, top), CardHeight(parent, top));
            var second = Card(ScrollColumn(parent, left + each + CardGap, 0, top), CardHeight(parent, top));
            foreach (var axis in StyleFirst) StyleAxis(first, hero, axis, owned, CardInner(each));
            foreach (var axis in StyleSecond) StyleAxis(second, hero, axis, owned, CardInner(each));
        }

        // A style axis under its title, 몰입 beside it when the mercenary acts without hesitating, and its options as chips
        // to pick (owned: it may change, down in the dungeon too): one line when they fit `width`, else even lines.
        protected void StyleAxis(Transform column, SoulMercenary hero, SoulStyleAxis axis, bool owned, float width)
        {
            SoulKit.Section(column, SoulTemper.AxisName(axis), SoulTemper.Fits(hero, axis) ? SoulUi.Colored("<b>몰입</b>", SoulUi.Good) : null);
            int count = SoulTemper.OptionCounts[(int)axis];
            var grid = SoulKit.FitGrid(column, StyleChipMin, KitCell.y, 8, EvenColumns(count, width, StyleChipMin, 8));
            for (int value = 0; value < count; value++) StyleOption(grid, hero, axis, value, owned);
        }

        // As many to a line as fit at `min`, spread so every line holds the same (6 → 3 + 3, never 4 + 2).
        protected static int EvenColumns(int count, float width, float min, float spacing)
        {
            for (int rows = 1; ; rows++)
            {
                int columns = Mathf.CeilToInt(count / (float)rows);
                if (columns <= 1 || (width - spacing * (columns - 1)) / columns >= min) return columns;
            }
        }

        // One option as a kit chip: its name, and 추천 / 선호 / 능숙 (or how far along) under it; the chosen one filled.
        void StyleOption(Transform grid, SoulMercenary hero, SoulStyleAxis axis, int value, bool owned)
        {
            bool chosen = SoulTemper.Chosen(hero, axis) == value;
            bool allowed = SoulTemper.Allowed(hero, axis, value);
            var marks = new List<string>();
            if (SoulTemper.Recommended(hero, axis) == value) marks.Add(SoulUi.Colored("추천", SoulUi.Accent));
            float practice = SoulTemper.Practice(hero, axis, value);
            if (SoulTemper.Preferred(hero.Nature, axis) == value) marks.Add(SoulUi.Colored("선호", SoulKit.NatureColor));
            else if (practice >= 1) marks.Add(SoulUi.Colored("능숙", SoulUi.Good));
            else marks.Add($"{practice * 100:0}%");
            var chip = KitChip(grid, SoulDescribe.StyleIcon(axis, value), $"<b>{SoulTemper.OptionName(axis, value)}</b>\n<size=80%>{string.Join(" · ", marks)}</size>",
                chosen ? SoulUi.TabActive : SoulUi.PanelBorder, !allowed, 0, chosen ? StyleChosenFill : (Color?)null);
            SoulTooltip.Attach(chip, SoulDescribe.StyleIcon(axis, value), $"{SoulTemper.AxisName(axis)} · {SoulTemper.OptionName(axis, value)}", () => SoulDescribe.StyleLines(hero, axis, value));
            if (owned && allowed && !chosen)
                SoulUi.Clickable(chip.gameObject).onClick.AddListener(() => Campaign.SetStyle(hero, axis, value));
        }

        // Its 고유 특성 first, as one of them.
        protected void HeroTalents(Transform column, SoulMercenary hero, bool named, int columns = 0)
        {
            var rules = StatRules;
            var talents = hero.EffectiveTalents();
            var trait = hero.Trait;
            SoulKit.Section(column, "재능", $"{talents.Count + (trait != null ? 1 : 0)}");
            var grid = named ? KitGrid(column, columns) : SoulKit.Grid(column, new Vector2(AbilityTile, AbilityTile), 6);
            if (trait != null)
            {
                var chip = named ? KitEntry(grid, trait.Icon, trait.SkillName, false, columns) : SoulKit.Tile(grid, trait.Icon, AbilityTile, Color.clear, pad: 0);
                SoulTooltip.Attach(chip, trait.Icon, trait.SkillName, () => SoulDescribe.TraitLines(trait));
            }
            foreach (var entry in talents)
            {
                var talent = entry.Key;
                var chip = named ? KitEntry(grid, SoulDescribe.TalentIcon(talent), talent.Name, false, columns, talent.Tiered ? entry.Value : 0)
                    : SoulKit.Tile(grid, SoulDescribe.TalentIcon(talent), AbilityTile, Color.clear, talent.Tiered ? $"{entry.Value}" : null, pad: 0);
                SoulTooltip.Attach(chip, SoulDescribe.TalentIcon(talent), SoulDescribe.TalentTitle(hero, talent), () => SoulDescribe.TalentLines(hero, talent, rules));
            }
        }

        const float ScaleIcon = 28;

        // Skills by name; on a chip (not a side panel's tile) what it deals under the name, and the stats it grows
        // with as icons beside that number.
        protected void HeroSkills(Transform column, SoulMercenary hero, int columns = 0)
        {
            var rules = StatRules;
            var skills = hero.AllActiveSkills();
            SoulKit.Section(column, "스킬", $"{skills.Count}");
            var grid = columns > 0 ? KitGrid(column, columns) : SoulKit.FitGrid(column, 330, KitCell.y); // (room for the number and its stats)
            foreach (var skill in skills)
            {
                var known = skill;
                var icon = skill.Icon != null ? skill.Icon : SoulIconSet.Ui("skill");
                int level = hero.SkillLevel(skill);
                bool blocked = hero.SkillBlock(skill) != null;
                var chip = columns > 0 ? KitEntry(grid, icon, skill.SkillName, blocked, columns, level > 1 ? level : 0) : SkillChip(grid, hero, skill, icon, level, blocked);
                SoulTooltip.Attach(chip, icon, SoulDescribe.SkillTitle(hero, known), () => SoulDescribe.SkillLines(hero, known, rules));
            }
        }

        // A skill as a chip: its art, the name (Lv. beside it) on top, under it the number it lands with and the stats
        // that make it.
        static RectTransform SkillChip(Transform parent, SoulMercenary hero, SoulActiveSkillData skill, Sprite icon, int level, bool dim)
        {
            const float art = 76;
            var chip = KitChip(parent, icon, level > 1 ? $"{skill.SkillName} <size=80%>Lv.{level}</size>" : skill.SkillName, Color.clear, dim, 0, null, art);
            var name = chip.Find("Text") as RectTransform;
            if (name != null) SoulUi.Place(name, new Vector2(0, .5f), Vector2.one, new Vector2(art + 8, -2), new Vector2(-6, -4));
            var row = SoulUi.Rect("Amount", chip);
            SoulUi.Place(row, Vector2.zero, new Vector2(1, .5f), new Vector2(art + 8, 4), new Vector2(-6, 0));
            var layout = SoulUi.Horizontal(row.gameObject, 4);
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            string amount = SoulDescribe.SkillAmount(hero, skill);
            if (amount != null)
            {
                var number = SoulUi.Text(row, $"<b>{amount}</b>", 20, dim ? SoulUi.SubText : SoulUi.Accent);
                number.textWrappingMode = TextWrappingModes.NoWrap;
                SoulUi.Layout(number.gameObject, number.GetPreferredValues(number.text).x + 4, ScaleIcon);
            }
            foreach (var stat in SoulDescribe.SkillStats(skill)) SoulUi.Icon(row, SoulIconSet.Stat(stat), ScaleIcon, "Scale");
            if (row.childCount == 0 && name != null) SoulUi.Place(name, Vector2.zero, Vector2.one, new Vector2(art + 8, 0), new Vector2(-6, 0)); // nothing under it: the name in the middle
            return chip;
        }

        protected void HeroPassives(Transform column, SoulMercenary hero, int columns = 0)
        {
            var rules = StatRules;
            var passives = hero.ShownPassives();
            if (columns > 0 && passives.Count == 0) return;
            SoulKit.Section(column, "패시브", $"{passives.Count}");
            var grid = KitGrid(column, columns);
            foreach (var passive in passives)
            {
                var held = passive;
                var icon = passive.Icon != null ? passive.Icon : SoulIconSet.Ui("passive");
                var chip = KitEntry(grid, icon, passive.SkillName, false, columns);
                SoulTooltip.Attach(chip, icon, SoulDescribe.PassiveTitle(hero, held), () => SoulDescribe.PassiveLines(hero, held, rules));
            }
        }

        // Souls by name, the monster drawn as the soul tiles draw it (a part-built goblin zoomed onto its body).
        protected void HeroSouls(Transform column, SoulMercenary hero, bool named, int columns = 0)
        {
            if (columns > 0 && hero.Souls.Count == 0) return;
            SoulKit.Section(column, "영혼", $"{hero.Souls.Count}/{hero.SoulSlots}");
            var grid = named ? KitGrid(column, columns) : SoulKit.Grid(column, new Vector2(64, 64), 6);
            foreach (var soul in hero.Souls)
            {
                var kept = soul;
                RectTransform chip;
                if (columns > 0) chip = MonsterTile(grid, soul.Source, soul.OriginMonster, soul.Grade);
                else if (named) chip = MonsterChip(grid, soul.Source, $"{soul.OriginMonster} <size=24>Lv.{hero.SoulLevel(soul)} · {soul.Grade}등급</size>", SoulUi.Soul);
                else chip = SoulKit.SoulTile(grid, soul, 64, SoulUi.Soul, $"Lv{hero.SoulLevel(soul)}");
                SoulTooltip.Attach(chip, SoulKit.SoulIcon(kept), $"{kept.OriginMonster}의 영혼", () => SoulLinesFor(kept, hero.SoulLevel(kept)));
            }
        }

        // An icon in a frame of its colour and the name beside it (room: kept free at the right end; fill: a chosen
        // one's background).
        protected static RectTransform KitChip(Transform parent, Sprite icon, string name, Color frame, bool dim, float room = 0, Color? fill = null, float art = 50)
        {
            var chip = SoulUi.Framed("Kit", parent, fill ?? SoulUi.SlotBg, frame, 2);
            chip.GetComponent<Image>().raycastTarget = true;
            if (icon != null)
            {
                var image = SoulUi.Icon(chip, icon, art);
                SoulUi.Place(image.rectTransform, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(3, -art / 2), new Vector2(3 + art, art / 2));
                image.color = new Color(1, 1, 1, dim ? .35f : 1f);
            }
            var label = SoulUi.Text(chip, name, 16, dim ? SoulUi.SubText : Color.white, TextAlignmentOptions.MidlineLeft);
            // a long translated name ("Axé compétences" / "Recommandé · Préféré") folds within the chip, up to three
            //   lines and a little smaller, instead of ending in "…"; Korean stays on its own lines at full size
            label.textWrappingMode = TextWrappingModes.Normal;
            label.maxVisibleLines = 3;
            label.lineSpacing = -12;
            label.fontSizeMax = label.fontSize;
            label.fontSizeMin = 15;
            label.enableAutoSizing = true;
            label.overflowMode = TextOverflowModes.Ellipsis;
            SoulUi.Place(label.rectTransform, Vector2.zero, Vector2.one, new Vector2(art + 8, 0), new Vector2(-6 - room, 0));
            return chip;
        }

        const float TileIcon = 76;

        // An icon with the name under it in a square, its level in the corner.
        protected static RectTransform KitTile(Transform parent, Sprite icon, string name, bool dim, int level = 0)
        {
            var back = SoulUi.Panel("KitTile", parent, SoulUi.SlotBg, true);
            back.raycastTarget = true;
            var tile = back.rectTransform;
            if (icon != null)
            {
                var image = SoulUi.Icon(tile, icon, TileIcon);
                SoulUi.Place(image.rectTransform, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(-TileIcon / 2, -TileIcon - 2), new Vector2(TileIcon / 2, -2));
                image.color = new Color(1, 1, 1, dim ? .35f : 1f);
            }
            var label = SoulUi.Text(tile, name, 16, dim ? SoulUi.SubText : Color.white, TextAlignmentOptions.Center);
            label.fontSize = 26;
            SoulUi.FitLine(label, 18);
            // a long translated name ("Concentration martiale") folds onto a second, smaller line rather than ending in "…"
            label.textWrappingMode = TextWrappingModes.Normal;
            label.maxVisibleLines = 2;
            label.lineSpacing = -22;
            label.fontSizeMin = 14;
            label.overflowMode = TextOverflowModes.Ellipsis;
            SoulUi.Place(label.rectTransform, Vector2.zero, new Vector2(1, 0), new Vector2(2, 0), new Vector2(-2, 34));
            if (level > 0)
            {
                var pill = SoulUi.Panel("Level", tile, new Color(0, 0, 0, .78f), true);
                pill.raycastTarget = false;
                SoulUi.Place(pill.rectTransform, Vector2.one, Vector2.one, new Vector2(-29, -29), new Vector2(-3, -3));
                var text = SoulUi.Text(pill.transform, $"{level}", 16, Color.white, TextAlignmentOptions.Center);
                text.fontSize = 20;
                text.fontStyle = FontStyles.Bold;
                SoulUi.Stretch(text.rectTransform);
            }
            return tile;
        }

        // A kit tile with the monster drawn in place of an icon.
        protected static RectTransform MonsterTile(Transform parent, SoulMonsterData monster, string name, int level)
        {
            var tile = KitTile(parent, null, name, false, level);
            var picture = SoulUi.Rect("Picture", tile);
            SoulUi.Place(picture, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(-TileIcon / 2, -TileIcon - 2), new Vector2(TileIcon / 2, -2));
            picture.SetAsFirstSibling();
            SoulKit.MonsterPicture(picture, monster, TileIcon);
            return tile;
        }

        // A kit chip with the monster drawn in place of an icon (a soul, a kind of monster it knows).
        protected static RectTransform MonsterChip(Transform parent, SoulMonsterData monster, string name, Color frame)
        {
            var chip = KitChip(parent, null, name, frame, false);
            var picture = SoulUi.Rect("Picture", chip);
            SoulUi.Place(picture, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(3, -25), new Vector2(53, 25));
            SoulKit.MonsterPicture(picture, monster, 50);
            return chip;
        }

        // ── the roster card ──────────────────────────────────────

        protected static readonly Vector2 RosterCardSize = new Vector2(520, 184);
        static readonly StatType[] CardStats = { StatType.Strength, StatType.Vitality, StatType.Agility, StatType.Magic, StatType.Will, StatType.Luck };

        const float VitalsHeight = 21;

        // Along a portrait's foot: a cell for each wound it can take (red: taken), under them 컨디션 as a bar (red: slumping).
        public static void HeroVitals(RectTransform face, SoulMercenary hero)
        {
            var strip = SoulUi.Panel("Vitals", face, new Color(0, 0, 0, .85f), true).rectTransform;
            strip.GetComponent<Image>().raycastTarget = false;
            SoulUi.Place(strip, Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, VitalsHeight));
            for (int i = 0; i < SoulMercenary.MaxWounds; i++)
            {
                var cell = SoulUi.Panel("Wound", strip, i < hero.Wounds ? SoulUi.Bad : new Color(.26f, .27f, .32f));
                cell.raycastTarget = false;
                SoulUi.Place(cell.rectTransform, new Vector2(i / (float)SoulMercenary.MaxWounds, 1), new Vector2((i + 1f) / SoulMercenary.MaxWounds, 1), new Vector2(3, -10), new Vector2(-1, -3));
            }
            var back = SoulUi.Panel("ConditionBack", strip, new Color(.26f, .27f, .32f));
            back.raycastTarget = false;
            SoulUi.Place(back.rectTransform, Vector2.zero, new Vector2(1, 0), new Vector2(3, 3), new Vector2(-2, 10));
            var bar = SoulUi.Panel("Condition", back.transform, SoulCondition.Slumping(hero) ? SoulUi.Bad : SoulUi.Good);
            bar.raycastTarget = false;
            SoulUi.Place(bar.rectTransform, Vector2.zero, new Vector2(Mathf.Clamp01(hero.Condition / SoulCondition.Max), 1), Vector2.zero, Vector2.zero);
        }

        // The level in a portrait's top-right corner, where the figure leaves room (gold: a pick is waiting).
        protected static void LevelBadge(RectTransform face, SoulMercenary hero)
        {
            var level = SoulUi.Panel("Level", face, new Color(0, 0, 0, .78f), true);
            level.raycastTarget = false;
            SoulUi.Place(level.rectTransform, Vector2.one, Vector2.one, new Vector2(hero.Trained > 0 ? -106 : -86, -42), new Vector2(-4, -4)); // top right: the job has the top left
            var text = SoulUi.Text(level.transform, hero.LevelText, 16, hero.PendingLevels > 0 ? SoulUi.Accent : Color.white, TextAlignmentOptions.Center);
            text.fontStyle = FontStyles.Bold;
            SoulUi.FitLine(text, 18);
            SoulUi.Stretch(text.rectTransform);
        }

        // Portrait (its grade's colour on the frame; level and job on top, wounds and 컨디션 at its foot), name and job,
        // the six main stats as big icon + number; a tag top right (its party, a price); the magnifier opens the popup
        // when a click on the card does something else; veiled: grey over it all.
        protected RectTransform RosterCard(Transform parent, SoulMercenary hero, bool selected, UnityAction onClick, string tag = null, Color? tagColor = null,
            UnityAction onDetail = null, bool veiled = false)
        {
            var rules = StatRules;
            var card = SoulUi.Framed("Card", parent, selected ? SoulUi.SelectedBg : SoulKit.CardBg,
                selected ? SoulUi.TabActive : SoulUi.PanelBorder, selected ? 3 : 2);

            float faceSize = 144;
            var face = SoulUi.Portrait(card, SoulPortraits.For(hero), faceSize, SoulIconSet.Ui("race"), 2.4f, .34f);
            face.anchorMin = face.anchorMax = face.pivot = new Vector2(0, .5f);
            face.anchoredPosition = new Vector2(10, 0);
            face.sizeDelta = new Vector2(faceSize, faceSize);
            SoulKit.JobBadge(face, hero, 32);
            HeroVitals(face, hero);
            LevelBadge(face, hero);

            float left = faceSize + 24, tagWidth = tag != null ? 18 + tag.Length * 28 : 0;
            var name = SoulUi.Name(card, $"<b>{hero.Name}</b>  <size=80%><color=#{SoulUi.Hex(SoulUi.SubText)}>{hero.Job}</color></size>", Color.white, TextAlignmentOptions.MidlineLeft);
            SoulUi.Place(name.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(left, -46), new Vector2(-14 - tagWidth, -8));

            var stats = SoulUi.Rect("Stats", card);
            SoulUi.Place(stats, Vector2.zero, Vector2.one, new Vector2(left, 10), new Vector2(-8, -52));
            SoulKit.Fit(stats.gameObject, 80, 56, 8, 3);
            // no tooltips here: a tooltip takes the click (touch), and the whole card is one button
            foreach (var stat in CardStats)
            {
                var box = StatBox(stats, SoulIconSet.Stat(stat), $"{hero.Stats.Total(stat):0.#}", SoulDescribe.StatColor(rules, stat), 40);
                box.GetComponent<Image>().raycastTarget = false;
            }

            if (tag != null)
            {
                var pill = SoulUi.Panel("Tag", card, tagColor ?? SoulUi.Good, true);
                pill.raycastTarget = false;
                var text = SoulUi.Text(pill.transform, tag, 14, Color.black, TextAlignmentOptions.Center);
                text.fontStyle = FontStyles.Bold;
                text.textWrappingMode = TextWrappingModes.NoWrap;
                SoulUi.Stretch(text.rectTransform);
                // a translation is often longer than the Korean the width was guessed from: the pill grows, the name gives way
                float shown = text.GetPreferredValues(SoulUi.Shown(tag)).x + 18;
                if (shown > tagWidth)
                {
                    tagWidth = shown;
                    SoulUi.Place(name.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(left, -46), new Vector2(-14 - tagWidth, -8));
                }
                SoulUi.Place(pill.rectTransform, Vector2.one, Vector2.one, new Vector2(-8 - tagWidth, -46), new Vector2(-8, -8));
            }
            if (veiled)
            {
                var veil = SoulUi.Panel("Veil", card, new Color(.16f, .17f, .2f, .55f), true);
                veil.raycastTarget = false;
                SoulUi.Stretch(veil.rectTransform);
            }
            if (onDetail != null)
            {
                SoulUi.Clickable(face.gameObject).onClick.AddListener(onDetail);
                var more = SoulUi.Icon(face, SoulIconSet.Ui("expand"), 32, "Detail");
                SoulUi.Place(more.rectTransform, Vector2.one, Vector2.one, new Vector2(-36, -36), new Vector2(-4, -4));
            }
            if (onClick != null)
            {
                card.GetComponent<Image>().raycastTarget = true;
                SoulUi.Clickable(card.gameObject).onClick.AddListener(onClick);
            }
            return card;
        }
    }

    // The two mercenary popups share this: a window (not a building's screen) showing one mercenary, who comes from
    // a source asked on every rebuild — it closes itself when the source has no one (dismissed, hired, gone down).
    // Actions put the opener's buttons (해고, 고용) at the right end of the heading.
    public abstract class SoulHeroWindow : SoulBuildingPopup
    {
        protected override SoulBuildingKind Kind => SoulBuildingKind.Guild; // unused: a window has no building
        protected override bool Windowed => true;

        System.Func<SoulMercenary> source;
        protected System.Action<Transform, SoulMercenary> Actions { get; private set; }
        protected System.Func<SoulMercenary> Source => source;

        protected static System.Func<SoulMercenary> InRoster(SoulMercenary hero)
            => () => SoulCampaign.Current != null && SoulCampaign.Current.InCompany(hero) ? hero : null; // away too: gear and souls check Roster

        protected void Bind(System.Func<SoulMercenary> source, System.Action<Transform, SoulMercenary> actions)
        {
            this.source = source;
            Actions = actions;
            Message = null;
            Restart();
        }

        protected override void BuildBody(RectTransform body, int tab)
        {
            var hero = source?.Invoke();
            if (hero == null) { if (IsOpen) Close(); return; }
            BuildHero(body, hero);
        }

        protected abstract void BuildHero(RectTransform body, SoulMercenary hero);
    }

    // Buttons right after a one-line text, measured as it is shown: a translation is often longer than the Korean
    // the line was built with, so the text gives up the buttons' width (shrinking into the rest) and they follow its end.
    sealed class SoulBesideText : MonoBehaviour
    {
        public TMP_Text Text;
        const float Gap = 24;

        void LateUpdate()
        {
            if (Text == null) return;
            var line = (RectTransform)transform;
            float reserve = LayoutUtility.GetPreferredWidth(line) + Gap;
            if (!Mathf.Approximately(Text.margin.z, reserve)) Text.margin = new Vector4(0, 0, reserve, 0);
            var box = Text.rectTransform.rect;
            float end = string.IsNullOrEmpty(Text.text) ? 0 : Text.textBounds.max.x - box.xMin;
            float x = Mathf.Clamp(end, 0, Mathf.Max(0, box.width - reserve)) + Gap;
            if (!Mathf.Approximately(line.offsetMin.x, x)) line.offsetMin = new Vector2(x, line.offsetMin.y);
        }
    }
}
