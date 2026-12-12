using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SoulMercenaries
{
    // 창단 (a new company, over the village before anything runs): the three drawn mercenaries with a die under each
    // to swap that one (as often as wanted), 결정; then the guild's name, typed (a die fills in a recommendation), 창단.
    // A click on a card opens the mercenary sheet.
    public sealed class SoulFoundingPanel
    {
        static readonly Color Confirm = SoulUi.Confirm;
        const float Pad = 28, Gap = 18;

        readonly SoulCampaign campaign;
        readonly Action done;
        readonly Image shade;
        RectTransform window;
        string name = "";

        bool picking;

        // The table on screen (the tutorial walks it: SoulFoundingTour), and the moment it shows.
        public static SoulFoundingPanel Current { get; private set; }
        public static event Action Opened;
        public bool Visible => shade != null;

        public static SoulFoundingPanel Show(Transform root, SoulCampaign campaign, Action done)
        {
            var panel = new SoulFoundingPanel(root, campaign, done);
            panel.Pick();
            Current = panel;
            Opened?.Invoke();
            return panel;
        }

        // A portrait finished drawing: the cards show it.
        public void Refresh()
        {
            if (shade != null && picking) Pick();
        }

        SoulFoundingPanel(Transform root, SoulCampaign campaign, Action done)
        {
            this.campaign = campaign;
            this.done = done;
            shade = SoulUi.Panel("Founding", root, SoulUi.Inset); // the title's backdrop: the village waits behind it
            SoulUi.Stretch(shade.rectTransform);
            shade.raycastTarget = true;
        }

        RectTransform Window(string title, Vector2 size)
        {
            if (window != null) { SoulUi.Clear(window); UnityEngine.Object.Destroy(window.gameObject); }
            window = SoulUi.Framed("Window", shade.transform, SoulUi.PanelBg, SoulUi.PanelBorder, 2);
            window.anchorMin = window.anchorMax = new Vector2(.5f, .5f);
            window.sizeDelta = size;
            var head = SoulUi.Text(window, title, 30, Color.white, TextAlignmentOptions.Center);
            head.fontStyle = FontStyles.Bold;
            SoulUi.Place(head.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(0, -78), new Vector2(0, -14));
            return window;
        }

        // ── 1. the three ──

        static readonly StatType[] CardStats = { StatType.MaxHp, StatType.MaxMp, StatType.Attack, StatType.SpellPower, StatType.Armor, StatType.ActionSpeed };
        const float Top = 84, Bottom = Pad + 80 + 16, Face = 128;
        const float SwapWidth = 132, SwapRoom = SwapWidth + 6; // the swap button, and the room the lines beside it leave

        // The icon size is worked out beforehand (SizeAbilities); the built cards are then measured, and if one still runs
        //   past its frame (a title or row taller than reckoned) the icons shrink by what is missing and it is built again.
        void Pick()
        {
            tileTrim = 0;
            for (int tries = 0; tries < 4; tries++)
            {
                float over = BuildPick();
                if (over <= 1) break;
                tileTrim += Mathf.Ceil((over + 1) / Mathf.Max(1, abilityLines));
            }
        }

        float tileTrim;
        int abilityLines = 3;
        readonly System.Collections.Generic.List<RectTransform> cardLists = new();

        float BuildPick()
        {
            picking = true;
            cardLists.Clear();
            var body = Window("용병 선택", new Vector2(1840, 1020));
            SizeAbilities();
            abilityTile = Mathf.Max(40, abilityTile - tileTrim);

            int n = campaign.Candidates.Count;
            for (int i = 0; i < n; i++)
            {
                int slot = i;
                var offer = campaign.Candidates[i];
                var column = SoulUi.Rect("Column", body);
                SoulUi.Place(column, new Vector2(i / (float)n, 0), new Vector2((i + 1f) / n, 1),
                    new Vector2(i == 0 ? Pad : Gap / 2, Bottom), new Vector2(i == n - 1 ? -Pad : -Gap / 2, -Top));
                Card(column, offer);
                SoulTutorialTargets.Mark("found.card." + i, column);
                // the swap, top right of its card (over the name line's empty end)
                var reroll = SoulUi.Button(column, "교체", SoulUi.TabActive, () => Reroll(slot), 20, Dice);
                SoulUi.Place((RectTransform)reroll.transform, Vector2.one, Vector2.one, new Vector2(-10 - SwapWidth, -10 - 56), new Vector2(-10, -10));
                SoulTutorialTargets.Mark("found.swap." + i, reroll);
            }

            var next = SoulUi.Button(body, "결정", Confirm, Naming, 26);
            SoulUi.Place((RectTransform)next.transform, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(-180, Pad), new Vector2(180, Pad + SoulUi.TouchSize));
            SoulTutorialTargets.Mark("found.next", next);

            float over = 0;
            Canvas.ForceUpdateCanvases();
            foreach (var list in cardLists)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(list);
                var view = (RectTransform)list.parent;
                over = Mathf.Max(over, LayoutUtility.GetPreferredHeight(list) - view.rect.height);
            }
            return over;
        }

        int rerolledAt = -1;

        void Reroll(int slot)
        {
            if (Time.frameCount == rerolledAt) return; // one swap a press
            rerolledAt = Time.frameCount;
            if (campaign.RerollCandidate(slot)) { SoulSave.Save(campaign, true); Pick(); }
        }

        // One candidate, as the mercenary sheet shows it (SoulSheetKit): who it is, the six main stats, the numbers
        // that matter in a fight, its talents, skills and passives (each with its tooltip). The portrait opens the sheet.
        void Card(RectTransform area, SoulHireOffer offer)
        {
            var rules = campaign.Rules;
            var hero = offer.Preview(rules);
            var frame = SoulUi.Framed("Frame", area, SoulKit.CardBg, SoulUi.PanelBorder, 2);
            SoulUi.Stretch(frame);
            var inner = SoulUi.Rect("Inner", frame);
            SoulUi.Stretch(inner, 8);
            var list = SoulKit.Scroll(inner);
            cardLists.Add(list);
            list.GetComponent<VerticalLayoutGroup>().spacing = ListGap; // titles sit close to their icons

            var head = SoulUi.Row(list, Face, 14);
            var face = SoulUi.Portrait(head, SoulPortraits.For(hero), Face, SoulIconSet.Ui("race"), 2.6f, .38f);
            SoulUi.Layout(face.gameObject, Face, Face);
            SoulKit.JobBadge(face, hero, 36);
            SoulUi.Clickable(face.gameObject).onClick.AddListener(() =>
                SoulHeroPopup.Open(() => campaign.Founding && campaign.Candidates.Contains(offer) ? offer.Preview(rules) : null));
            var more = SoulUi.Icon(face, SoulIconSet.Ui("expand"), 32, "Detail");
            SoulUi.Place(more.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-36, 4), new Vector2(-4, 36));

            var texts = SoulUi.Rect("Texts", head);
            SoulUi.Vertical(texts.gameObject, 2);
            SoulUi.Layout(texts.gameObject, -1, -1, 1);
            var name = SoulUi.Name(texts, hero.Name, Color.white, TextAlignmentOptions.MidlineLeft);
            name.fontStyle = FontStyles.Bold;
            SoulUi.Layout(name.gameObject, -1, SoulUi.NameHeight);
            // the swap button floats over the card's top right: the two lines beside it stop short of it (a long
            // translation shrinks instead of running under the button)
            name.margin = new Vector4(0, 0, SwapRoom, 0);
            bool besideSwap = true;
            string title = hero.Recruit != null && !string.IsNullOrEmpty(hero.Recruit.Title) ? hero.Recruit.Title + " · " : "";
            string aptitude = SoulDescribe.AptitudeText(hero);
            foreach (string line in new[] { $"{title}{hero.Race.Id} {hero.Job}", SoulTemper.Name(hero.Nature), aptitude })
            {
                // the three grades are one long line in Latin languages ("Blessures … · Fatigue … · Croissance …"): it shrinks further
                bool grades = ReferenceEquals(line, aptitude);
                var sub = SoulUi.Text(texts, line, 18, SoulUi.SubText);
                SoulUi.FitLine(sub, grades ? 13 : 16);
                if (besideSwap)
                {
                    // beside the swap button the room is short: a long translation ("Désamorceur de pièges · Humain
                    //   Éclaireur") folds onto two small lines in the same height instead of ending in "…"
                    sub.margin = new Vector4(0, 0, SwapRoom, 0);
                    sub.textWrappingMode = TextWrappingModes.Normal;
                    sub.maxVisibleLines = 2;
                    sub.lineSpacing = -26;
                    sub.fontSizeMin = 11;
                    sub.overflowMode = TextOverflowModes.Ellipsis;
                    besideSwap = false;
                }
                SoulUi.Layout(sub.gameObject, -1, 28);
            }

            var stats = SoulKit.FitGrid(list, 150, 64, 6, 3);
            foreach (var stat in SoulSheetKit.MainStats) SoulSheetKit.StatTile(stats, hero, stat, rules);
            // the six fight numbers on two lines of three, icon and number only (the name on hover / tap)
            var chips = SoulKit.FitGrid(list, 120, ChipHeight, ChipGap, 3);
            foreach (var stat in CardStats) StatChip(chips, hero, stat, rules);
            SoulSheetKit.Abilities(list, hero, rules, null, abilityTile, true);
        }

        static void StatChip(Transform parent, SoulMercenary hero, StatType stat, SoulStatRules rules)
        {
            float amount = SoulDescribe.CombatValue(hero, stat);
            var chip = SoulUi.Panel("Stat", parent, SoulUi.SlotBg, true);
            chip.raycastTarget = true;
            var icon = SoulUi.Icon(chip.transform, SoulSheetKit.StatIcon(stat), 26);
            SoulUi.Place(icon.rectTransform, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(6, -13), new Vector2(32, 13));
            var value = SoulUi.Text(chip.transform, SoulDescribe.Value(stat, amount), 20,
                Mathf.Approximately(amount, 0) ? new Color(.42f, .45f, .50f) : Color.white, TextAlignmentOptions.MidlineRight);
            value.fontStyle = FontStyles.Bold;
            value.textWrappingMode = TextWrappingModes.NoWrap; // one size for all six (no shrinking 177%)
            SoulUi.Place(value.rectTransform, Vector2.zero, Vector2.one, new Vector2(34, 0), new Vector2(-7, 0));
            SoulSheetKit.AttachStat(chip, () => hero, stat, rules);
        }

        // ── the ability icons: as big as the card's height allows ──
        //   The card's column holds, without scrolling: the face and its lines, the main stat tiles, the number chips and
        //   three titled icon grids. What is left goes to the icons, the same size on all three cards: 6 a line while every
        //   list fits a line, else 7 or 8 a line so the extra lines still fit (a long list of skills, the 8th active).
        const float ChipHeight = 36, ChipGap = 6, AbilityGap = 10, ListGap = 6, ListPad = 8, SectionHeight = SoulSheetKit.CompactTitle;
        float abilityTile = 64;

        void SizeAbilities()
        {
            float column = (1020 - Top - Bottom) - 16 - ListPad;                       // the card's list, inside its frame
            float width = 1840f / 3 - Pad - Gap / 2 - 16 - 16;                        // the narrower (outer) card's list
            float fixedHeight = Face + (64 * 2 + 8) + (ChipHeight * 2 + ChipGap) + SectionHeight * 3 + ListGap * 8;
            float room = column - fixedHeight;
            var counts = new System.Collections.Generic.List<int[]>();
            foreach (var offer in campaign.Candidates)
            {
                var hero = offer.Preview(campaign.Rules);
                int talents = 0;
                foreach (var _ in hero.EffectiveTalents()) talents++;
                if (hero.Trait != null) talents++;
                counts.Add(new[] { talents, hero.AllActiveSkills().Count, hero.ShownPassives().Count });
            }
            for (int per = 6; per <= 8; per++)
            {
                float tile = Mathf.Floor((width - AbilityGap * (per - 1)) / per);
                int lines = 0;
                foreach (var hero in counts)
                {
                    int those = 0;
                    foreach (int n in hero) those += Mathf.Max(1, Mathf.CeilToInt(n / (float)per));
                    lines = Mathf.Max(lines, those);
                }
                abilityTile = tile;
                abilityLines = lines;
                if (lines * tile + (lines - 3) * AbilityGap <= room) return;
            }
        }

        // ── 2. the guild's name: typed, or a recommendation from the die (SoulGuildNames) ──

        void Naming()
        {
            picking = false;
            var body = Window("길드 이름", new Vector2(1160, 96 + SoulUi.TouchSize + 44 + SoulUi.TouchSize + Pad));

            var field = TMP_DefaultControls.CreateInputField(new TMP_DefaultControls.Resources());
            field.name = "Name";
            field.transform.SetParent(body, false);
            field.GetComponent<Image>().color = SoulUi.SlotBg;
            var input = field.GetComponent<TMP_InputField>();
            input.characterLimit = NameLimit;
            input.lineType = TMP_InputField.LineType.SingleLine;
            input.textComponent.fontSize = 36;
            input.textComponent.color = Color.white;
            input.textComponent.alignment = TextAlignmentOptions.Center;
            if (input.placeholder is TMP_Text hint) hint.text = "";
            if (!Named) name = RandomName(); // a rolled name to start with; tap the field to change it
            input.text = name;
            input.onFocusSelectAll = true;
            SoulUi.Place((RectTransform)field.transform, new Vector2(0, 1), Vector2.one, new Vector2(Pad, -96 - SoulUi.TouchSize), new Vector2(-Pad - SoulUi.TouchSize - Gap, -96));

            var found = SoulUi.Button(body, "창단", Confirm, Found, 26);
            found.interactable = Named;
            SoulUi.Place((RectTransform)found.transform, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(10, Pad), new Vector2(370, Pad + SoulUi.TouchSize));
            SoulTutorialTargets.Mark("found.go", found);
            SoulTutorialTargets.Mark("found.name", (RectTransform)field.transform);
            input.onValueChanged.AddListener(value => { name = value; found.interactable = Named; });

            var roll = SoulUi.Button(body, "", SoulUi.TabActive, () => input.text = RandomName(), 22, Dice); // onValueChanged keeps the name
            SoulUi.Place((RectTransform)roll.transform, Vector2.one, Vector2.one, new Vector2(-Pad - SoulUi.TouchSize, -96 - SoulUi.TouchSize), new Vector2(-Pad, -96));
            SoulTutorialTargets.Mark("found.roll", roll);

            var previous = SoulUi.Button(body, "이전", SoulUi.TabInactive, Pick, 26);
            SoulUi.Place((RectTransform)previous.transform, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(-370, Pad), new Vector2(-10, Pad + SoulUi.TouchSize));
        }

        // 16 letters in Korean (and the CJK languages); a Latin-letter name in the language played runs longer ("Unauslöschlicher Wächter")
        static int NameLimit
        {
            get
            {
                var language = LocalizationManager.Instance != null ? LocalizationManager.Instance.CurrentLanguage : GameLanguage.Korean;
                return language is GameLanguage.Korean or GameLanguage.Japanese or GameLanguage.ChineseSimplified or GameLanguage.ChineseTraditional ? 16 : 30;
            }
        }
        bool Named => !string.IsNullOrWhiteSpace(name);

        static string RandomName()
        {
            var (front, back) = SoulGuildNames.Roll(new System.Random());
            var manager = LocalizationManager.Instance;
            var language = manager != null ? manager.CurrentLanguage : GameLanguage.Korean;
            if (language == GameLanguage.Korean) return SoulGuildNames.Of(front, back);
            // in the language played, word by word, in its own order: the adjective after the noun in es/pt/fr/id
            // ("Faucon Noir"), no space in Japanese and Chinese ("黒き鷹")
            string adjective = manager.LocalizeText(SoulGuildNames.Front[front]), noun = manager.LocalizeText(SoulGuildNames.Back[back]);
            switch (language)
            {
                case GameLanguage.SpanishLatinAmerica: case GameLanguage.PortugueseBrazil: case GameLanguage.French: case GameLanguage.Indonesian:
                    return noun + " " + adjective;
                case GameLanguage.Japanese: case GameLanguage.ChineseSimplified: case GameLanguage.ChineseTraditional:
                    return adjective + noun;
                default: return adjective + " " + noun;
            }
        }

        void Found()
        {
            if (!Named || !campaign.Found(name)) return;
            SoulSave.Save(campaign, true);
            SoulUi.Clear(shade.transform);
            UnityEngine.Object.Destroy(shade.gameObject);
            if (Current == this) Current = null;
            done?.Invoke();
        }

        // ── the die (drawn here: no icon of its own yet) ──

        static Sprite dice;
        static Sprite Dice
        {
            get
            {
                if (dice != null) return dice;
                const int n = 21;
                var texture = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                var pixels = new Color32[n * n];
                var edge = new Color32(36, 32, 44, 255);
                var face = new Color32(242, 236, 224, 255);
                var shadow = new Color32(204, 196, 182, 255);
                var pip = new Color32(176, 38, 42, 255);
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        bool outerX = x == 0 || x == n - 1, outerY = y == 0 || y == n - 1;
                        bool innerX = x == 1 || x == n - 2, innerY = y == 1 || y == n - 2;
                        Color32 c;
                        if (outerX && outerY) c = new Color32(0, 0, 0, 0);
                        else if (outerX || outerY || innerX && innerY) c = edge;
                        else c = y <= 2 ? shadow : face;
                        pixels[y * n + x] = c;
                    }
                // five: four corners and the middle, 3 × 3 each
                foreach (var (cx, cy) in new[] { (5, 5), (15, 5), (10, 10), (5, 15), (15, 15) })
                    for (int y = cy - 1; y <= cy + 1; y++)
                        for (int x = cx - 1; x <= cx + 1; x++)
                            pixels[y * n + x] = pip;
                texture.SetPixels32(pixels);
                texture.Apply();
                return dice = Sprite.Create(texture, new Rect(0, 0, n, n), new Vector2(.5f, .5f), 100);
            }
        }
    }
}
