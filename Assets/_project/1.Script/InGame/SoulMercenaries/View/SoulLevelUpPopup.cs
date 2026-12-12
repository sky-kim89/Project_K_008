using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SoulMercenaries
{
    // A level-up's pick (PopupType.SoulLevelUp), opened by itself when a mercenary comes home with a new level
    // (SoulVillageView), or from the rough look and the guild's roster: the village dimmed, three cards in the
    // middle of the screen, 스탯 blue, 재능 purple, 스킬 orange. A click on a card is the pick; with more picks waiting
    // the next three follow, the last one closes it. 나중에 선택 leaves the pick for later.
    // A card is read at a glance, so it says little and says it large: what it is and what it adds. The rest is in the
    // tooltips of the mercenary's sheet.
    public sealed class SoulLevelUpPopup : PopupBase
    {
        const float CardWidth = 520, CardHeight = 700, CardGap = 26, BandHeight = 148, PlateSize = 112, IconSize = 88;
        const float InfoTop = BandHeight + 150, InfoMargin = 22, InfoGap = 7, LineGap = 8;
        const float CardsY = -30, TitleY = 474, HeroY = 402, FootY = -470;
        const float AboutPadX = 14, AboutPadY = 11;
        const int StatLines = 4;
        static readonly Color StatColor = new Color(.36f, .68f, 1f), TalentColor = new Color(.74f, .5f, 1f), SkillColor = new Color(1f, .6f, .24f);

        SoulMercenary hero;
        RectTransform stage;
        string shown;
        SoulCampaign Campaign => SoulCampaign.Current;

        public static void Open(SoulMercenary hero, System.Action onClose = null)
        {
            if (PopupManager.Instance == null || SoulCampaign.Current == null) return;
            PopupManager.Instance.Open<SoulLevelUpPopup>(PopupType.SoulLevelUp, onClose)?.Bind(hero);
        }

        void Bind(SoulMercenary mercenary)
        {
            hero = mercenary;
            shown = null;
            if (stage == null)
            {
                SoulUi.Fullscreen((RectTransform)transform);
                var dim = SoulUi.Panel("Dim", transform, new Color(.02f, .03f, .06f, .9f));
                SoulUi.Stretch(dim.rectTransform);
                dim.raycastTarget = true;
                stage = SoulUi.Rect("Stage", transform);
                SoulUi.Stretch(stage);
            }
            Show();
        }

        void Leave() { hero = null; Close(); }

        // The cards are built anew only when they changed (a trip coming home must not redraw them under the cursor).
        void Update() { if (IsOpen && hero != null) Show(); }

        void Show()
        {
            var offer = Campaign?.LevelOffer(hero);
            if (offer == null) { Leave(); return; }
            string now = $"{hero.PendingLevels}|{hero.LevelRerolls}|{Campaign.RerollBlock(hero) == null}";
            foreach (var option in offer) now += "|" + option.Key;
            if (now == shown) return;
            shown = now;
            SoulUi.Clear(stage);
            Heading();
            float step = CardWidth + CardGap;
            for (int i = 0; i < offer.Count; i++) Card(offer[i], (i - (offer.Count - 1) / 2f) * step, i * .07f);
            Foot();
        }

        void Heading()
        {
            var title = SoulUi.Text(stage, "레벨업", 42, SoulUi.Accent, TextAlignmentOptions.Center);
            title.fontStyle = FontStyles.Bold;
            Centered(title.rectTransform, 300, 56, 0, TitleY);
            foreach (int side in new[] { -1, 1 })
            {
                var line = SoulUi.Panel("Rule", stage, new Color(SoulUi.Accent.r, SoulUi.Accent.g, SoulUi.Accent.b, .45f));
                line.raycastTarget = false;
                Centered(line.rectTransform, 260, 2, side * 250, TitleY);
            }
            var row = SoulUi.Rect("Hero", stage);
            Centered(row, 900, 64, 0, HeroY);
            var layout = SoulUi.Horizontal(row.gameObject, 14);
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childForceExpandHeight = false;
            var face = SoulUi.Portrait(row, SoulPortraits.For(hero), 60, SoulIconSet.Ui("race"), 2.6f, .38f);
            SoulUi.Layout(face.gameObject, 60, 60);
            string left = hero.PendingLevels > 1 ? $"  ·  남은 선택 {hero.PendingLevels}" : "";
            var name = SoulUi.Text(row, $"<b>{hero.Name}</b>  <size=28><color=#{SoulUi.Hex(SoulUi.SubText)}>{hero.Job} · {hero.LevelText}{left}</color></size>", 28, Color.white);
            name.textWrappingMode = TextWrappingModes.NoWrap;
        }

        void Card(SoulLevelOption option, float x, float delay)
        {
            Describe(option, out var icon, out string kind, out string title, out string sub, out string about, out var shade, out var frame, out var lines);
            var card = SoulUi.Framed("Card", stage, Tint(shade, .13f), frame, 3);
            Centered(card, CardWidth, CardHeight, x, CardsY);
            card.GetComponent<Image>().raycastTarget = true;
            SoulUi.Clickable(card.gameObject).onClick.AddListener(() => Campaign.ChooseLevel(hero, option));

            var band = SoulUi.Panel("Band", card, Tint(shade, .32f));
            band.raycastTarget = false;
            SoulUi.Place(band.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(3, -BandHeight), new Vector2(-3, -3));
            var plate = SoulUi.Framed("Plate", band.transform, Tint(shade, .12f), frame, 2);
            plate.anchorMin = plate.anchorMax = new Vector2(.5f, .5f);
            plate.sizeDelta = new Vector2(PlateSize, PlateSize);
            plate.anchoredPosition = new Vector2(0, 2);
            var picture = SoulUi.Icon(plate, icon, IconSize);
            picture.rectTransform.anchorMin = picture.rectTransform.anchorMax = new Vector2(.5f, .5f);
            picture.rectTransform.anchoredPosition = Vector2.zero;

            var ribbon = SoulUi.Panel("Kind", card, shade, true);
            ribbon.raycastTarget = false;
            var label = SoulUi.Text(ribbon.transform, kind, 17, new Color(.05f, .05f, .08f), TextAlignmentOptions.Center);
            label.fontStyle = FontStyles.Bold;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Stretch(label.rectTransform);
            float ribbonWidth = SoulUi.PillWidth(label, kind, 48, 48 + kind.Length * 28, card.rect.width > 10 ? card.rect.width - 24 : 9999);
            SoulUi.Place(ribbon.rectTransform, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(-ribbonWidth / 2, -BandHeight - 24), new Vector2(ribbonWidth / 2, -BandHeight + 24));

            var name = SoulUi.Text(card, title, 27, Color.white, TextAlignmentOptions.Center);
            name.fontStyle = FontStyles.Bold;
            name.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Place(name.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(12, -BandHeight - 88), new Vector2(-12, -BandHeight - 36));
            var under = SoulUi.Text(card, sub, 18, SoulUi.SubText, TextAlignmentOptions.Center);
            SoulUi.Place(under.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(12, -BandHeight - 132), new Vector2(-12, -BandHeight - 88));
            var divider = SoulUi.Panel("Divider", card, new Color(shade.r, shade.g, shade.b, .4f));
            divider.raycastTarget = false;
            SoulUi.Place(divider.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(InfoMargin, -InfoTop + 8), new Vector2(-InfoMargin, -InfoTop + 9));

            var info = SoulUi.Rect("Info", card);
            SoulUi.Place(info, Vector2.zero, Vector2.one, new Vector2(InfoMargin, 16), new Vector2(-InfoMargin, -InfoTop));
            var content = SoulKit.Scroll(info, 0);
            content.GetComponent<VerticalLayoutGroup>().spacing = InfoGap;
            float width = CardWidth - InfoMargin * 2 - 8;
            float fit = SoulUi.ReadableSize(28);
            if (!string.IsNullOrEmpty(about))
            {
                var box = SoulUi.Panel("About", content, new Color(0, 0, 0, .3f), true);
                box.raycastTarget = false;
                SoulUi.Layout(box.gameObject, -1, AboutHeight(under, about, fit, width) - InfoGap);
                var text = SoulUi.Text(box.transform, AboutText(under, about, fit, width), 28, Color.white, TextAlignmentOptions.Center);
                SoulUi.Place(text.rectTransform, Vector2.zero, Vector2.one, new Vector2(AboutPadX, AboutPadY), new Vector2(-AboutPadX, -AboutPadY));
            }
            foreach (var line in lines) Line(content, under, line, fit, width);
            if (option.Skill != null && option.Kind != SoulLevelPick.Passive) Boosters(content, option.Skill, fit);
            under.fontSize = SoulUi.ReadableSize(26);

            card.gameObject.AddComponent<SoulCardMotion>().Begin(new Vector2(x, CardsY), delay, band, Tint(shade, .32f), Tint(shade, .48f));
        }

        // The description as it is drawn: broken between words, a little air between its lines.
        static string AboutText(TextMeshProUGUI measure, string about, float size, float width)
        {
            measure.fontSize = size;
            return $"<line-height=125%>{Wrap(measure, about, width - AboutPadX * 2)}</line-height>";
        }

        static float AboutHeight(TextMeshProUGUI measure, string about, float size, float width)
            => string.IsNullOrEmpty(about) ? 0 : measure.GetPreferredValues(AboutText(measure, about, size, width), width, 0).y + AboutPadY * 2 + InfoGap;

        // Hangul would break anywhere, even inside a word ("받아칩니/다"): the breaks are put between words here.
        static string Wrap(TextMeshProUGUI measure, string text, float width)
        {
            var wrapped = new StringBuilder();
            string line = "";
            foreach (string word in text.Split(' '))
            {
                string longer = line.Length == 0 ? word : line + " " + word;
                if (line.Length > 0 && measure.GetPreferredValues(longer).x > width)
                {
                    wrapped.Append(line).Append('\n');
                    line = word;
                }
                else line = longer;
            }
            return wrapped.Append(line).ToString();
        }

        // How tall the lines stand in a size: the card takes the largest size that fits. Each line's height is measured
        // here and given to it (a recycled text would report the height of what it showed before).
        static float Height(TextMeshProUGUI measure, List<SoulLine> lines, float size, float width)
        {
            float total = 0;
            foreach (var line in lines) total += LineHeight(measure, line, size, width) + InfoGap;
            return total;
        }

        static float LineHeight(TextMeshProUGUI measure, SoulLine line, float size, float width)
        {
            measure.fontSize = size;
            float icon = line.Icon != null ? size + 6 : 0;
            float room = width - (line.Icon != null ? icon + LineGap : 0);
            return Mathf.Max(icon, measure.GetPreferredValues(Wrap(measure, line.Text, room), room, 0).y);
        }

        static void Line(Transform parent, TextMeshProUGUI measure, SoulLine line, float size, float width)
        {
            float height = LineHeight(measure, line, size, width);
            var row = SoulUi.Rect("Line", parent);
            SoulUi.Layout(row.gameObject, -1, height);
            float left = 0;
            if (line.Icon != null)
            {
                float icon = size + 6;
                var image = SoulUi.Icon(row, line.Icon, icon);
                image.rectTransform.anchorMin = image.rectTransform.anchorMax = image.rectTransform.pivot = new Vector2(0, 1);
                image.rectTransform.anchoredPosition = Vector2.zero;
                left = icon + LineGap;
            }
            var text = SoulUi.Text(row, Wrap(measure, line.Text, width - left), size / 1.15f, line.Icon == null ? SoulUi.SubText : Color.white, TextAlignmentOptions.TopLeft);
            SoulUi.Place(text.rectTransform, Vector2.zero, Vector2.one, new Vector2(left, 0), Vector2.zero);
        }

        // The talents that change this skill, as their icons (the tooltip's 재능 line, spelled out, filled the card).
        void Boosters(Transform parent, SoulActiveSkillData skill, float size)
        {
            var talents = new List<KeyValuePair<SoulTalentData, int>>();
            foreach (var entry in hero.EffectiveTalents())
            {
                var boost = SoulTalentBoost.None;
                entry.Key.AddBoost(entry.Value, skill, ref boost);
                if (SoulDescribe.BoostText(boost) != null) talents.Add(entry);
            }
            if (talents.Count == 0) return;
            float tile = size + 22;
            var row = SoulUi.Rect("Talents", parent);
            SoulUi.Layout(row.gameObject, -1, tile);
            var layout = SoulUi.Horizontal(row.gameObject, 8);
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            var label = SoulUi.Text(row, "재능", size / 1.15f, SoulUi.SubText);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Layout(label.gameObject, size * 2.2f, tile);
            foreach (var entry in talents)
                SoulUi.Layout(SoulSheetKit.TalentTile(row, hero, entry.Key, entry.Value, false, Campaign.Rules).gameObject, tile, tile);
        }

        void Foot()
        {
            var row = SoulUi.Rect("Foot", stage);
            Centered(row, 760, 80, 0, FootY);
            var layout = SoulUi.Horizontal(row.gameObject, 16);
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childForceExpandHeight = false;
            var reroll = SoulKit.Action(row, $"다시 뽑기  {Campaign.RerollCost(hero)}", SoulUi.TabActive, Campaign.RerollBlock(hero) == null,
                () => Campaign.RerollLevel(hero), 56, SoulIconSet.Ui("gold"));
            SoulUi.Layout(reroll.gameObject, 400, 80);
            var later = SoulKit.Action(row, "나중에 선택", SoulUi.TabInactive, true, Leave, 56);
            SoulUi.Layout(later.gameObject, 260, 80);
        }

        // What a card says: a stat what it raises, a talent what its next tier adds, a new skill what it is and does,
        // a skill's level what the level adds.
        // shade: the kind's own colour (the card, its ribbon); frame: the thing's own (its border).
        void Describe(SoulLevelOption option, out Sprite icon, out string kind, out string title, out string sub, out string about, out Color shade, out Color frame, out List<SoulLine> lines)
        {
            var rules = Campaign.Rules;
            lines = new List<SoulLine>();
            about = null;
            switch (option.Kind)
            {
                case SoulLevelPick.Stat:
                    float now = hero.Stats.Total(option.Stat);
                    icon = SoulIconSet.Stat(option.Stat);
                    kind = "스탯";
                    title = Campaign.OptionName(hero, option);
                    sub = $"{now:0.#} → {now + Campaign.StatCard:0.#}";
                    shade = StatColor;
                    frame = SoulDescribe.StatColor(rules, option.Stat);
                    foreach (var rule in SoulStatRules.Effective(rules))
                        if (rule.Formula != null && lines.Count < StatLines)
                            foreach (var term in rule.Formula.Terms)
                                if (term.Stat == option.Stat)
                                    lines.Add(new SoulLine(SoulIconSet.Stat(rule.Output), $"{SoulStatRules.CombatName(rule.Output)} "
                                        + SoulUi.Colored(SoulDescribe.FineSigned(rule.Output, term.Factor * Campaign.StatCard), SoulUi.Good)));
                    if (lines.Count == 0) lines.Add(new SoulLine(null, rules.Info(option.Stat).Description));
                    break;
                case SoulLevelPick.Talent:
                    int tier = hero.OwnTalentTier(option.Talent);
                    icon = SoulDescribe.TalentIcon(option.Talent);
                    kind = "재능";
                    title = option.Talent.Name;
                    sub = $"Lv.{tier} → {tier + 1}" + (tier + 1 == option.Talent.MaxTier ? "  " + SoulUi.Colored("마스터", SoulUi.Accent) : "");
                    shade = TalentColor;
                    frame = SoulDescribe.TalentColor(option.Talent.Kind);
                    about = option.Talent.Description;
                    var before =SoulDescribe.TalentEffects(hero, option.Talent, tier, rules).ConvertAll(line => line.Text);
                    lines.AddRange(SoulDescribe.TalentEffects(hero, option.Talent, tier + 1, rules).FindAll(line => !before.Contains(line.Text)));
                    break;
                case SoulLevelPick.Passive:
                    icon = option.Passive.Icon != null ? option.Passive.Icon : SoulIconSet.Ui("passive");
                    kind = "새 패시브";
                    title = option.Passive.SkillName;
                    shade = SkillColor;
                    frame = SoulUi.Good;
                    about = option.Passive.Description;
                    sub = option.Passive.GradeName;
                    Warn(lines, hero.SkillBlock(option.Passive));
                    lines.AddRange(Brief(SoulDescribe.PassiveLines(hero, option.Passive, rules)));
                    break;
                default:
                    bool known = option.Kind == SoulLevelPick.SkillLevel;
                    int level = SoulCampaign.HeroSkillLevel(hero, option.Skill);
                    icon = option.Skill.Icon != null ? option.Skill.Icon : SoulIconSet.Ui("skill");
                    kind = known ? "스킬 강화" : "새 스킬";
                    title = option.Skill.SkillName;
                    shade = SkillColor;
                    frame = SoulUi.Accent;
                    about = option.Skill.Description;
                    sub = known ? $"Lv.{level} → {level + 1}" : option.Skill.GradeName;
                    Warn(lines, hero.SkillBlock(option.Skill));
                    var brief = Brief(SoulDescribe.SkillLines(hero, option.Skill, rules));
                    brief.RemoveAll(line => line.Icon == SoulIconSet.Ui("level") && line.Text.StartsWith("재능 ")); // drawn as icons (Boosters)
                    if (known)
                    {
                        bool strikes = option.Skill.Motion == null || option.Skill.Motion.Category == SoulPatternCategory.Attack;
                        // a spell: harder and dearer (MP +20% a level) · anything else: harder and cheaper
                        bool spell = SoulSkillUsePolicy.Magical(option.Skill);
                        string gain = (strikes ? $"위력 +{SoulSkillUsePolicy.LevelStep(option.Skill, !SoulSkillUsePolicy.NeedsTarget(option.Skill)) * 100:0}% · " : "")
                            + (spell ? $"MP 소모 +{SoulSkillUsePolicy.SpellCostPerLevel * 100:0}%" : $"소모 −{SoulSkillUsePolicy.CostCutPerLevel * 100:0}%");
                        lines.Add(new SoulLine(SoulIconSet.Ui("level"), SoulUi.Colored(gain, SoulUi.Good)));
                    }
                    lines.AddRange(brief);
                    break;
            }
        }

        // A tooltip's lines cut down to what a card keeps: what using it takes and what it does (no shapes and ranges, no
        // conditions, no formulas, no asides).
        static List<SoulLine> Brief(List<SoulLine> all)
        {
            var cut = new HashSet<Sprite> { SoulIconSet.Ui("range"), SoulIconSet.Ui("knockback"), SoulIconSet.Ui("trigger"), SoulIconSet.Ui("equipment"), SoulIconSet.Ui("skill"),
                SoulIconSet.Ui("passive"), SoulIconSet.Ui("map"), SoulIconSet.Ui("pierce"), SoulIconSet.Category(SoulPatternCategory.Attack) };
            var kept = new List<SoulLine>();
            foreach (var line in all)
            {
                if (line.Header || line.Icon == null || cut.Contains(line.Icon) || line.Text.StartsWith("필요 재능") || line.Text.StartsWith("MP를 쓰는 물리 스킬")) continue; // (no icon: the description, which has its own box)
                var shorter = line;
                shorter.Text = Regex.Replace(line.Text, "<size[^>]*>.*?</size>", "").Replace("대상에게 ", "").Trim();
                if (shorter.Text.Length > 0) kept.Add(shorter);
            }
            return kept;
        }

        static void Warn(List<SoulLine> lines, string block)
        {
            if (block != null) lines.Add(new SoulLine(SoulIconSet.Ui("lock"), SoulUi.Colored(block, SoulUi.Bad)));
        }

        static Color Tint(Color shade, float share) => new Color(shade.r * share, shade.g * share, shade.b * share, 1);

        static void Centered(RectTransform rect, float width, float height, float x, float y)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(x, y);
        }

        // A card comes up into place one after the other, and rises a little under the cursor.
        sealed class SoulCardMotion : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
        {
            const float Rise = .22f, Lift = 12, Grow = .03f, Drop = 28, From = .92f;
            RectTransform rect;
            CanvasGroup group;
            Image band;
            Color bandAt, bandLit;
            Vector2 home;
            float delay, clock, hover;
            bool over;

            public void Begin(Vector2 place, float wait, Image lit, Color rest, Color bright)
            {
                rect = (RectTransform)transform;
                group = gameObject.AddComponent<CanvasGroup>();
                home = place; delay = wait; band = lit; bandAt = rest; bandLit = bright;
                group.alpha = 0;
            }

            public void OnPointerEnter(PointerEventData eventData) => over = true;
            public void OnPointerExit(PointerEventData eventData) => over = false;

            void Update()
            {
                if (rect == null) return;
                clock += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01((clock - delay) / Rise);
                float eased = 1 - (1 - t) * (1 - t) * (1 - t);
                hover = Mathf.MoveTowards(hover, over ? 1 : 0, Time.unscaledDeltaTime * 8);
                group.alpha = eased;
                rect.localScale = Vector3.one * (Mathf.Lerp(From, 1, eased) * (1 + Grow * hover));
                rect.anchoredPosition = home + Vector2.up * (Mathf.Lerp(-Drop, 0, eased) + Lift * hover);
                band.color = Color.Lerp(bandAt, bandLit, hover);
            }
        }
    }
}
