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
        protected const float HeadingHeight = 240;

        // ── opening the mercenary popups ─────────────────────────

        // The rough look first (its 자세히 보기 opens everything); actions: buttons at the right end of its heading.
        protected void OpenSheet(SoulMercenary hero, System.Action<Transform, SoulMercenary> actions = null) => SoulHeroPopup.Open(hero, actions);

        // ── the heading ──────────────────────────────────────────

        // Portrait, name (its rarity's colour), title · race job · level · nature · 자질, experience · 컨디션 · load · fatigue, the
        // concept; buttons at the right end (left of the window's 닫기).
        protected void HeroHeading(RectTransform parent, SoulMercenary hero, System.Action<Transform> actions)
        {
            var row = SoulUi.Rect("Heading", parent);
            SoulUi.Place(row, new Vector2(0, 1), Vector2.one, new Vector2(0, -HeadingHeight), Vector2.zero);
            var shade = SoulHireStyles.RarityColor(hero.Rarity);
            var face = SoulUi.Portrait(row, SoulPortraits.For(hero), 136, SoulIconSet.Ui("race"), 2.6f, .38f);
            SoulUi.Place(face, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -136), new Vector2(136, 0));
            SoulKit.JobBadge(face, hero, 44, new Vector2(1, 0));
            var texts = SoulUi.Rect("Identity", row);
            SoulUi.Place(texts, new Vector2(0, 1), Vector2.one, new Vector2(160, -144), new Vector2(-200, 0));
            SoulUi.Vertical(texts.gameObject, 6);
            var name = SoulUi.Text(texts, hero.Name + (hero.Recruit != null && !string.IsNullOrEmpty(hero.Recruit.Title) ? $"  <size=28>{hero.Recruit.Title}</size>" : ""), 38, shade);
            name.fontStyle = FontStyles.Bold;
            SoulUi.Text(texts, $"{hero.Race.Id} · {hero.Job} · {hero.LevelText} · {SoulTemper.Name(hero.Nature)} · {SoulDescribe.AptitudeText(hero)}", 28, SoulUi.SubText);
            string state = ConditionText(hero) + "  ·  " + LoadText(hero);
            if (hero.ExperienceToNext > 0) state += $"  ·  경험치 {hero.Experience}/{hero.ExperienceToNext}";
            if (SoulFatigue.Tier(hero.Fatigue) > 0) state += SoulUi.Colored($"  ·  피로 {hero.Fatigue:0}", SoulUi.Bad);
            SoulUi.Text(texts, state, 26, SoulUi.SubText);
            SoulTooltip.Attach(face, SoulIconSet.Stat(StatType.Will), "성향 · " + SoulTemper.Name(hero.Nature), () =>
            {
                var lines = SoulDescribe.NatureLines(hero, Campaign.PartyOf(hero)?.Members);
                if (hero.Recruit != null && !string.IsNullOrEmpty(hero.Recruit.Concept)) lines.Insert(0, new SoulLine(null, hero.Recruit.Concept));
                return lines;
            });
            var buttons = SoulUi.Rect("Actions", row);
            SoulUi.Place(buttons, Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, 84));
            var group = SoulUi.Horizontal(buttons.gameObject, 14);
            group.childAlignment = TextAnchor.MiddleLeft;
            actions?.Invoke(buttons);
        }

        protected static string ConditionText(SoulMercenary hero)
        {
            string text = $"컨디션 {hero.Condition:0} {SoulCondition.Name(hero.Condition)}";
            return SoulCondition.Slumping(hero) ? SoulUi.Colored(text, SoulUi.Bad) : text;
        }

        // A column under the heading: from left (width 0: to the right edge).
        protected static RectTransform HeroColumn(RectTransform parent, float left, float width)
        {
            var column = SoulUi.Rect("Column", parent);
            SoulUi.Place(column, Vector2.zero, width > 0 ? new Vector2(0, 1) : Vector2.one,
                new Vector2(left, 0), new Vector2(width > 0 ? left + width : 0, -HeadingHeight - 16));
            return SoulKit.Scroll(column);
        }

        // ── gear ─────────────────────────────────────────────────

        // The paper doll (a slot: its swap instead), 자동 장착 in the doll; wounds and the potion under it.
        protected void HeroGear(Transform column, SoulMercenary hero)
        {
            bool owned = Campaign.Roster.Contains(hero);
            if (owned && slotOpen) { SlotSwap(column, hero); return; }
            GearDoll(column, hero, (slot, index) => false, (slot, index) => { if (!owned) return; gearSlot = slot; gearAccessory = index; pending = null; slotOpen = true; Refresh(); });
            HeroWounds(column, hero, owned);
        }

        // 장비 and the paper doll; 자동 장착 in the doll when the mercenary is ours.
        protected void GearDoll(Transform column, SoulMercenary hero, System.Func<SoulEquipSlot, int, bool> chosen, System.Action<SoulEquipSlot, int> pick)
        {
            bool owned = Campaign.Roster.Contains(hero);
            SoulKit.Section(column, "장비", $"{hero.Equipment.Count}");
            var doll = Paperdoll(column, hero, chosen, (slot, index, shown) => pick(slot, index));
            if (owned)
            {
                // 자동 장착 — beside the head, above the off hand
                var autoRect = (RectTransform)AutoEquipButton(doll, hero).transform;
                autoRect.anchorMin = autoRect.anchorMax = new Vector2(.2f, .87f);
                autoRect.sizeDelta = new Vector2(180, 80);
                autoRect.anchoredPosition = Vector2.zero;
            }
        }

        // 자동 장착: the storehouse's best for this one, after a question; greyed out when nothing is better.
        protected Button AutoEquipButton(Transform parent, SoulMercenary hero)
        {
            bool better = Campaign.NextUpgrade(hero, out _) != null;
            var auto = SoulUi.Button(parent, "자동 장착", better ? new Color(.2f, .45f, .6f) : SoulUi.TabInactive,
                () => Confirm("autoequip", $"창고에서 더 나은 장비를 장착할까요?\n<size=24><color=#{SoulUi.Hex(SoulUi.Accent)}>{hero.Name}</color> · 교체되는 장비는 창고로 돌아갑니다</size>",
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

        static readonly StatType[] UpperStats =
        {
            StatType.Strength, StatType.Vitality, StatType.Agility, StatType.Magic, StatType.Will, StatType.Luck,
            StatType.Regeneration, StatType.Durability, StatType.AntiMagic, StatType.Recovery,
        };
        static readonly (string, StatType[])[] StatGroups =
        {
            ("전투", new[] { StatType.Attack, StatType.SpellPower, StatType.Accuracy, StatType.ActionSpeed, StatType.CritChance, StatType.CritDamage,
                             StatType.Armor, StatType.Evasion, StatType.MoveSpeed }),
            ("HP · 스태미나 · MP", new[] { StatType.MaxHp, StatType.MaxStamina, StatType.MaxMp, StatType.HpRegen, StatType.StaminaRegen, StatType.MpRegen }),
            ("내성", new[] { StatType.PhysicalResist, StatType.MagicResist, StatType.BleedResist, StatType.PoisonResist, StatType.BurnResist,
                             StatType.ChillResist, StatType.FearResist, StatType.StunResist, StatType.PetrifyResist }),
        };

        // Every stat as a line: icon, name, value (hover: where it comes from).
        protected void HeroAllStats(Transform column, SoulMercenary hero)
        {
            var rules = Campaign.Rules;
            var cell = new Vector2(340, 64);
            SoulKit.Section(column, "주 스탯");
            var upper = SoulKit.Grid(column, cell, 8);
            foreach (var stat in UpperStats)
            {
                var id = stat;
                var line = StatLine(upper, stat, SoulDescribe.StatName(rules, stat), $"{hero.Stats.Total(stat):0.#}", SoulDescribe.StatColor(rules, stat));
                SoulTooltip.Attach(line, SoulIconSet.Stat(id), SoulDescribe.StatName(rules, id), () => SoulDescribe.UpperTooltip(hero, id, rules));
            }
            foreach (var (title, group) in StatGroups)
            {
                SoulKit.Section(column, title);
                var grid = SoulKit.Grid(column, cell, 8);
                foreach (var stat in group)
                {
                    var id = stat;
                    var line = StatLine(grid, stat, SoulStatRules.CombatName(stat), SoulDescribe.Value(stat, SoulDescribe.CombatValue(hero, stat)), Color.white);
                    SoulTooltip.Attach(line, SoulIconSet.Stat(id), SoulStatRules.CombatName(id), () => SoulDescribe.CombatTooltip(hero, id, rules));
                }
            }
        }

        static RectTransform StatLine(Transform parent, StatType stat, string name, string value, Color color)
        {
            var line = SoulUi.Panel("Stat", parent, SoulUi.SlotBg, true);
            line.raycastTarget = true;
            var icon = SoulUi.Icon(line.transform, SoulIconSet.Stat(stat), 24);
            SoulUi.Place(icon.rectTransform, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(6, -12), new Vector2(30, 12));
            var label = SoulUi.Text(line.transform, name, 16, SoulUi.SubText, TextAlignmentOptions.MidlineLeft);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Place(label.rectTransform, Vector2.zero, Vector2.one, new Vector2(44, 0), new Vector2(-116, 0));
            var number = SoulUi.Text(line.transform, $"<b>{value}</b>", 18, color, TextAlignmentOptions.MidlineRight);
            number.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Place(number.rectTransform, Vector2.zero, Vector2.one, new Vector2(36, 0), new Vector2(-10, 0));
            return line.rectTransform;
        }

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

        // ── patterns, skills, passives, souls ────────────────────

        protected static readonly Vector2 KitCell = new Vector2(300, 88);

        // Named chips: as many as fit at KitCell; `columns` to the line in a narrow side panel, as square tiles.
        protected static RectTransform KitGrid(Transform column, int columns)
            => columns > 0 ? SoulKit.FitGrid(column, 100, 110, 6, columns) : SoulKit.Grid(column, KitCell, 8);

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
            var text = SoulUi.Text(box, $"<b>{SoulUi.Colored(title, shade)}</b>\n<size=24>{body}</size>", 18, Color.white, TextAlignmentOptions.MidlineLeft);
            SoulUi.Place(text.rectTransform, Vector2.zero, Vector2.one, new Vector2(64, 4), new Vector2(-8, -4));
            return box;
        }

        // Its 고유 특성 first, as one of them.
        protected void HeroTalents(Transform column, SoulMercenary hero, bool named, int columns = 0)
        {
            var rules = Campaign.Rules;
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

        // Skills by name, the stats each grows with as small icons at the chip's right end.
        protected void HeroSkills(Transform column, SoulMercenary hero, int columns = 0)
        {
            var rules = Campaign.Rules;
            var skills = hero.AllActiveSkills();
            SoulKit.Section(column, "스킬", $"{skills.Count}");
            var grid = KitGrid(column, columns);
            foreach (var skill in skills)
            {
                var known = skill;
                var icon = skill.Icon != null ? skill.Icon : SoulIconSet.Ui("skill");
                int level = hero.SkillLevel(skill);
                var scaling = columns > 0 ? new List<StatType>() : SoulDescribe.SkillStats(skill); // (no room for them in a side panel)
                bool blocked = hero.SkillBlock(skill) != null;
                var chip = KitEntry(grid, icon, skill.SkillName, blocked, columns, level > 1 ? level : 0, scaling.Count * 17);
                for (int i = 0; i < scaling.Count; i++)
                {
                    var mark = SoulUi.Icon(chip, SoulIconSet.Stat(scaling[i]), 16, "Scale");
                    mark.rectTransform.anchorMin = mark.rectTransform.anchorMax = mark.rectTransform.pivot = new Vector2(1, .5f);
                    mark.rectTransform.sizeDelta = new Vector2(16, 16);
                    mark.rectTransform.anchoredPosition = new Vector2(-6 - (scaling.Count - 1 - i) * 17, 0);
                }
                SoulTooltip.Attach(chip, icon, SoulDescribe.SkillTitle(hero, known), () => SoulDescribe.SkillLines(hero, known, rules));
            }
        }

        protected void HeroPassives(Transform column, SoulMercenary hero, int columns = 0)
        {
            var rules = Campaign.Rules;
            var passives = hero.ShownPassives();
            if (columns > 0 && passives.Count == 0) return;
            SoulKit.Section(column, "패시브", $"{passives.Count}");
            var grid = KitGrid(column, columns);
            foreach (var passive in passives)
            {
                var held = passive;
                var icon = passive.Icon != null ? passive.Icon : SoulIconSet.Ui("passive");
                var chip = KitEntry(grid, icon, passive.SkillName, false, columns);
                SoulTooltip.Attach(chip, icon, SoulDescribe.PassiveTitle(held), () => SoulDescribe.PassiveLines(hero, held, rules));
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
                else if (named) chip = MonsterChip(grid, soul.Source, $"{soul.OriginMonster} <size=24>{soul.Grade}등급</size>", SoulUi.Soul);
                else chip = SoulKit.SoulTile(grid, soul, 64, SoulUi.Soul, $"{soul.Grade}");
                SoulTooltip.Attach(chip, SoulKit.SoulIcon(kept), $"{kept.OriginMonster}의 영혼", () => SoulLinesFor(kept));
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
            SoulUi.FitLine(label, 18);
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
            label.overflowMode = TextOverflowModes.Ellipsis;
            SoulUi.Place(label.rectTransform, Vector2.zero, new Vector2(1, 0), new Vector2(2, 0), new Vector2(-2, 32));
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
        protected static void HeroVitals(RectTransform face, SoulMercenary hero)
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

        // The level in a portrait's top corner, where the figure leaves room (gold: a pick is waiting).
        protected static void LevelBadge(RectTransform face, SoulMercenary hero)
        {
            var level = SoulUi.Panel("Level", face, new Color(0, 0, 0, .78f), true);
            level.raycastTarget = false;
            SoulUi.Place(level.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(4, -42), new Vector2(hero.Trained > 0 ? 106 : 86, -4));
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
            var rules = Campaign.Rules;
            var rarity = hero.Rarity;
            bool graded = rarity != SoulStyleRarity.Normal;
            var shade = SoulHireStyles.RarityColor(rarity);
            var card = SoulUi.Framed("Card", parent, selected ? new Color(.12f, .14f, .23f, 1f) : SoulKit.CardBg,
                selected ? SoulUi.Good : graded ? shade : SoulUi.PanelBorder, selected ? 4 : graded ? 3 : 2); // green: gold is 전설's frame

            float faceSize = 144;
            if (graded)
            {
                var glow = SoulUi.Panel("Glow", card, new Color(shade.r, shade.g, shade.b, rarity == SoulStyleRarity.Rare ? .42f : .26f), true);
                glow.raycastTarget = false;
                SoulUi.Place(glow.rectTransform, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(6, -faceSize / 2 - 4), new Vector2(14 + faceSize, faceSize / 2 + 4));
            }
            var face = SoulUi.Portrait(card, SoulPortraits.For(hero), faceSize, SoulIconSet.Ui("race"), 2.4f, .34f);
            face.anchorMin = face.anchorMax = face.pivot = new Vector2(0, .5f);
            face.anchoredPosition = new Vector2(10, 0);
            face.sizeDelta = new Vector2(faceSize, faceSize);
            if (graded) face.GetComponent<Image>().color = shade;
            SoulKit.JobBadge(face, hero, 32, Vector2.one);
            HeroVitals(face, hero);
            LevelBadge(face, hero);

            float left = faceSize + 24, tagWidth = tag != null ? 18 + tag.Length * 28 : 0;
            var name = SoulUi.Text(card, $"<b>{hero.Name}</b>  <size=80%><color=#{SoulUi.Hex(SoulUi.SubText)}>{hero.Job}</color></size>", 22, graded ? shade : Color.white, TextAlignmentOptions.MidlineLeft);
            SoulUi.FitLine(name, 18);
            name.overflowMode = TextOverflowModes.Ellipsis;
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
                SoulUi.Place(pill.rectTransform, Vector2.one, Vector2.one, new Vector2(-8 - tagWidth, -46), new Vector2(-8, -8));
                var text = SoulUi.Text(pill.transform, tag, 14, Color.black, TextAlignmentOptions.Center);
                text.fontStyle = FontStyles.Bold;
                text.textWrappingMode = TextWrappingModes.NoWrap;
                SoulUi.Stretch(text.rectTransform);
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
            => () => SoulCampaign.Current != null && SoulCampaign.Current.Roster.Contains(hero) ? hero : null;

        protected void Bind(System.Func<SoulMercenary> source, System.Action<Transform, SoulMercenary> actions)
        {
            this.source = source;
            Actions = actions;
            pending = pendingReplace = null;
            slotOpen = false;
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
}
