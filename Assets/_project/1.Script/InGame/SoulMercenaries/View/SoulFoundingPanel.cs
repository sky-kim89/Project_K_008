using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SoulMercenaries
{
    // 창단 (a new company, over the village before anything runs): the three drawn mercenaries with a die under each
    // to swap that one (SoulCampaign.DiceLeft), 결정; then the guild's name, typed (a die fills in a recommendation), 창단.
    // A click on a card opens the mercenary sheet.
    public sealed class SoulFoundingPanel
    {
        static readonly Color Confirm = new Color(.2f, .5f, .28f);
        const float Pad = 28, Gap = 18;

        readonly SoulCampaign campaign;
        readonly Action done;
        readonly Image shade;
        RectTransform window;
        string name = "";

        bool picking;

        public static SoulFoundingPanel Show(Transform root, SoulCampaign campaign, Action done)
        {
            var panel = new SoulFoundingPanel(root, campaign, done);
            panel.Pick();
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
            shade = SoulUi.Panel("Founding", root, new Color(.035f, .04f, .07f)); // the title's backdrop: the village waits behind it
            SoulUi.Stretch(shade.rectTransform);
            shade.raycastTarget = true;
        }

        RectTransform Window(string title, Vector2 size)
        {
            if (window != null) { SoulUi.Clear(window); UnityEngine.Object.Destroy(window.gameObject); }
            window = SoulUi.Framed("Window", shade.transform, SoulUi.PanelBg, SoulUi.Accent, 3);
            window.anchorMin = window.anchorMax = new Vector2(.5f, .5f);
            window.sizeDelta = size;
            var head = SoulUi.Text(window, title, 30, SoulUi.Accent, TextAlignmentOptions.Center);
            head.fontStyle = FontStyles.Bold;
            SoulUi.Place(head.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(0, -78), new Vector2(0, -14));
            return window;
        }

        // ── 1. the three ──

        static readonly StatType[] CardStats = { StatType.MaxHp, StatType.MaxMp, StatType.Attack, StatType.SpellPower, StatType.Armor, StatType.ActionSpeed };
        const float Top = 84, Bottom = Pad + 80 + 16, Face = 128;

        void Pick()
        {
            picking = true;
            var body = Window("용병 선택", new Vector2(1840, 1020));

            // the dice left, top right
            var count = SoulUi.Chip(body, Dice, $"{campaign.DiceLeft}", campaign.DiceLeft > 0 ? Color.white : SoulUi.SubText, 56);
            SoulUi.Place(count, Vector2.one, Vector2.one, new Vector2(-Pad - 120, -74), new Vector2(-Pad, -18));

            int n = campaign.Candidates.Count;
            for (int i = 0; i < n; i++)
            {
                int slot = i;
                var offer = campaign.Candidates[i];
                var column = SoulUi.Rect("Column", body);
                SoulUi.Place(column, new Vector2(i / (float)n, 0), new Vector2((i + 1f) / n, 1),
                    new Vector2(i == 0 ? Pad : Gap / 2, Bottom), new Vector2(i == n - 1 ? -Pad : -Gap / 2, -Top));
                Card(column, offer);
                // the swap, top right of its card (over the name line's empty end)
                var reroll = SoulUi.Button(column, "교체", campaign.DiceLeft > 0 ? SoulUi.TabActive : SoulUi.TabInactive, () => Reroll(slot), 20, Dice);
                reroll.interactable = campaign.DiceLeft > 0;
                SoulUi.Place((RectTransform)reroll.transform, Vector2.one, Vector2.one, new Vector2(-10 - 132, -10 - 56), new Vector2(-10, -10));
            }

            var next = SoulUi.Button(body, "결정", Confirm, Naming, 26);
            SoulUi.Place((RectTransform)next.transform, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(-180, Pad), new Vector2(180, Pad + SoulUi.TouchSize));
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

            var head = SoulUi.Row(list, Face, 14);
            var face = SoulUi.Portrait(head, SoulPortraits.For(hero), Face, SoulIconSet.Ui("race"), 2.6f, .38f);
            SoulUi.Layout(face.gameObject, Face, Face);
            SoulKit.JobBadge(face, hero, 36, Vector2.one);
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
            string title = hero.Recruit != null && !string.IsNullOrEmpty(hero.Recruit.Title) ? hero.Recruit.Title + " · " : "";
            foreach (string line in new[] { $"{title}{hero.Race.Id} {hero.Job}", SoulTemper.Name(hero.Nature), SoulDescribe.AptitudeText(hero) })
            {
                var sub = SoulUi.Text(texts, line, 18, SoulUi.SubText);
                SoulUi.FitLine(sub, 16);
                SoulUi.Layout(sub.gameObject, -1, 28);
            }

            var stats = SoulKit.FitGrid(list, 150, 64, 6, 3);
            foreach (var stat in SoulSheetKit.MainStats) SoulSheetKit.StatTile(stats, hero, stat, rules);
            var rows = SoulKit.FitGrid(list, 200, 36, 4, 2);
            foreach (var stat in CardStats) SoulSheetKit.StatRow(rows, hero, stat, rules);
            SoulSheetKit.Abilities(list, hero, rules, null, 64);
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
            input.text = name;
            SoulUi.Place((RectTransform)field.transform, new Vector2(0, 1), Vector2.one, new Vector2(Pad, -96 - SoulUi.TouchSize), new Vector2(-Pad - SoulUi.TouchSize - Gap, -96));

            var found = SoulUi.Button(body, "창단", Confirm, Found, 26);
            found.interactable = Named;
            SoulUi.Place((RectTransform)found.transform, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(10, Pad), new Vector2(370, Pad + SoulUi.TouchSize));
            input.onValueChanged.AddListener(value => { name = value; found.interactable = Named; });

            var roll = SoulUi.Button(body, "", SoulUi.TabActive, () =>
            {
                var (front, back) = SoulGuildNames.Roll(new System.Random());
                input.text = SoulGuildNames.Of(front, back); // onValueChanged keeps the name
            }, 22, Dice);
            SoulUi.Place((RectTransform)roll.transform, Vector2.one, Vector2.one, new Vector2(-Pad - SoulUi.TouchSize, -96 - SoulUi.TouchSize), new Vector2(-Pad, -96));

            var previous = SoulUi.Button(body, "이전", SoulUi.TabInactive, Pick, 26);
            SoulUi.Place((RectTransform)previous.transform, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(-370, Pad), new Vector2(-10, Pad + SoulUi.TouchSize));
        }

        const int NameLimit = 16;
        bool Named => !string.IsNullOrWhiteSpace(name);

        void Found()
        {
            if (!Named || !campaign.Found(name)) return;
            SoulSave.Save(campaign, true);
            SoulUi.Clear(shade.transform);
            UnityEngine.Object.Destroy(shade.gameObject);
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
