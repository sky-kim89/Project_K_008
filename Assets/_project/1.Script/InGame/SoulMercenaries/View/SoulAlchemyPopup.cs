﻿using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SoulMercenaries
{
    // ── 연금술 공방 ──────────────────────────────────────────────
    // Top: the cauldron. Left, the pot itself (SoulAlchemyArt) brewing in the elixir's grade colour with its grade under
    // it; right, the attempts (a pip each), the last result, the six main stats, a bottle's price, the odds, and
    // 시도 (gold) / 완성 / 버리기. An attempt is a show: the pot boils and shakes for a moment (HoldTime) while the
    // outcome is hidden, then it bursts — gold blast and sparks on a 대성공, a green ring on a 성공, smoke on a 실패 —
    // and a grade going up rings out. Under it the finished elixirs; the one picked in the side panel with its bottles.

    public sealed class SoulAlchemyPopup : SoulBuildingPopup
    {
        protected override SoulBuildingKind Kind => SoulBuildingKind.Alchemy;
        const float CardWidth = 400, CardHeight = 156, CauldronHeight = 470, EmptyHeight = 300, ShowcaseHeight = 400, StageWidth = 340, Pip = 48, SmallPip = 40, HoldTime = .9f;
        static readonly Color FailColor = new Color(.5f, .52f, .58f);
        static readonly Vector2 PotAt = new Vector2(0, 40);
        int selectedSerial, shownSerial = -1, shownTries = -1, shownGrade, finishedSerial;
        int showcaseSerial; // the elixir just finished: it stands over the empty pot till a new one starts
        bool holding;      // an attempt made, its outcome not shown yet
        float holdUntil;

        protected override void BuildBody(RectTransform body, int tab)
        {
            var (mainArea, sideArea) = SoulKit.Split(body, 520);
            var main = SoulKit.Scroll(mainArea);
            var brewing = Campaign.Brewing;
            if (brewing == null) holding = false;

            SoulKit.Section(main, "새 영약", brewing != null ? $"시도 {brewing.Tries}/{Campaign.MaxTries}" : $"시도 최대 {Campaign.MaxTries}회");
            if (brewing != null) Cauldron(main, brewing);
            else NewElixir(main);

            var finished = Campaign.FinishedRecipes;
            SoulKit.Section(main, "영약", $"{finished.Count}/{Campaign.RecipeRoom}");
            if (Campaign.Recipe(selectedSerial)?.Done != true) selectedSerial = finished.Count > 0 ? finished[0].Serial : 0;
            if (finished.Count > 0)
            {
                var cards = SoulKit.FitGrid(main, CardWidth, CardHeight, 12);
                foreach (var recipe in finished) Card(cards, recipe);
            }

            var side = SoulKit.Side(sideArea);
            var picked = Campaign.Recipe(selectedSerial);
            if (picked != null) Detail(side, picked);
            finishedSerial = 0; // its entrance played once
        }

        // ── the pot ──

        // The cauldron, its glow and (filled) the brew bubbling in `tint`. boil: the hidden moment of an attempt.
        RectTransform Stage(RectTransform pot, Color tint, bool filled, bool boil, int grade, Color? glow = null)
        {
            var stage = SoulUi.Rect("Stage", pot);
            SoulUi.Place(stage, Vector2.zero, new Vector2(0, 1), new Vector2(8, 8), new Vector2(StageWidth, -8));
            SoulTournamentFx.Glow(stage, PotAt + new Vector2(0, 30), glow ?? tint, boil ? 380 : 320, filled ? boil ? .55f : .3f : .08f);
            if (filled && grade >= 5 && !boil) SoulTournamentFx.Rays(stage, PotAt + new Vector2(0, 60), glow ?? tint, 10, .07f, 8, 380);
            if (filled)
            {
                // the fire under it (stoked while it boils) and its warm light on the floor
                SoulTournamentFx.Glow(stage, PotAt + new Vector2(0, -96), new Color(1f, .55f, .2f), boil ? 320 : 230, boil ? .5f : .28f);
                SoulAlchemyArt.Play(stage, SoulAlchemyArt.Flames, PotAt + new Vector2(0, -70), boil ? 240 : 180, boil ? 18 : 9, true);
                if (boil) SoulTournamentFx.Rays(stage, PotAt + new Vector2(0, 60), glow ?? tint, 12, .1f, 90, 420);
            }
            var cauldron = SoulUi.Icon(stage, SoulAlchemyArt.Cauldron, 1, "Cauldron");
            var rect = cauldron.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
            rect.anchoredPosition = PotAt;
            rect.sizeDelta = new Vector2(SoulAlchemyArt.PotWidth, SoulAlchemyArt.PotHeight) * SoulAlchemyArt.Scale;
            if (!filled) { cauldron.color = new Color(.75f, .75f, .8f); return stage; }
            SoulAlchemyArt.Play(rect, SoulAlchemyArt.Brew, SoulAlchemyArt.MouthOffset, SoulAlchemyArt.MouthWidth, boil ? 18 : 7, true, tint);
            if (!boil) SoulAlchemyArt.Play(rect, SoulFxArt.Puff(SoulFxPalette.Smoke), SoulAlchemyArt.MouthOffset + new Vector2(0, 70), 150, 5, true, new Color(1, 1, 1, .22f));
            SoulAlchemyArt.Bubbles(rect, SoulAlchemyArt.MouthOffset + new Vector2(0, 8), 150, Color.Lerp(tint, Color.white, .4f), boil ? 22 : 3, boil ? 230 : 120);
            if (boil)
            {
                SoulAlchemyArt.Play(rect, SoulFxArt.Vortex(SoulAlchemyArt.Palette(grade)), SoulAlchemyArt.MouthOffset + new Vector2(0, 56), 200, 16, true, new Color(1, 1, 1, .85f));
                SoulAlchemyArt.Shake(rect, 9, HoldTime + .1f, true);
            }
            return stage;
        }

        // The grade under the pot: its name in its colour, the bonuses it will give.
        void GradeLabel(RectTransform stage, int grade, bool rose)
        {
            var color = SoulItemRules.GradeColor(grade);
            var name = SoulUi.Text(stage, SoulItemRules.GradeName(grade), 16, color, TextAlignmentOptions.Center);
            name.fontSize = 32;
            name.fontStyle = FontStyles.Bold;
            SoulUi.Place(name.rectTransform, Vector2.zero, new Vector2(1, 0), new Vector2(0, 50), new Vector2(0, 92));
            var extras = SoulUi.Text(stage, grade >= SoulBrewing.LegendGrade ? SoulUi.Colored("★ 전설 옵션", color) : $"옵션 수치 ×{SoulBrewing.ExtraScale(grade):0.##}",
                16, SoulUi.SubText, TextAlignmentOptions.Center);
            extras.fontSize = 20;
            SoulUi.Place(extras.rectTransform, Vector2.zero, new Vector2(1, 0), new Vector2(0, 16), new Vector2(0, 48));
            if (!rose) return;
            SoulTournamentFx.PopIn(name.rectTransform, .15f, .45f);
            var at = new Vector2(0, -CauldronHeight / 2 + 71);
            SoulTournamentFx.Shockwave(stage, at, color, 300, .7f);
            SoulTournamentFx.Burst(stage, at, color, 30, 420);
        }

        // ── the gamble ──

        void NewElixir(Transform main)
        {
            var made = Campaign.Recipe(showcaseSerial);
            bool showcase = made != null && made.Done;
            var pot = SoulUi.Framed("Cauldron", main, SoulKit.CardBg, showcase ? made.GradeColor : SoulUi.PanelBorder, showcase ? 3 : 2);
            SoulUi.Layout(pot.gameObject, -1, showcase ? ShowcaseHeight : EmptyHeight);
            var stage = Stage(pot, SoulUi.SubText, false, false, 1);
            ((RectTransform)stage.Find("Cauldron")).anchoredPosition = new Vector2(0, 0);
            var area = SoulUi.Rect("Start", pot);
            SoulUi.Place(area, Vector2.zero, Vector2.one, new Vector2(StageWidth + 24, 0), new Vector2(-24, 0));
            var column = SoulUi.Vertical(area.gameObject, 12);
            column.childAlignment = TextAnchor.MiddleLeft;
            column.childForceExpandHeight = false;
            column.childControlHeight = true;
            column.childControlWidth = true;
            column.childForceExpandWidth = false;

            if (showcase) Showcase(pot, stage, area, made, made.Serial == finishedSerial);

            string block = Campaign.NewRecipeBlock();
            var start = PriceButton(area, "새 영약 만들기", SoulCampaign.NewRecipeCost, Campaign.Gold >= SoulCampaign.NewRecipeCost, block == null ? SoulUi.TabActive : SoulUi.TabInactive,
                () => { if (Campaign.StartRecipe() != null) showcaseSerial = 0; Refresh(); }, 28, out _, out _, out _);
            start.interactable = block == null;
            SoulUi.Layout(start.gameObject, 440, 80);
            if (block != null && block != "금화 부족")
            {
                var why = SoulUi.Text(area, block, 16, SoulUi.Bad, TextAlignmentOptions.MidlineLeft);
                why.fontSize = 22;
                SoulUi.Layout(why.gameObject, -1, 40);
            }
        }

        // The elixir just finished, risen out of the pot: its bottle glowing in its grade's colour, and beside it 완성!, its
        // name and its option. fresh: the moment it was made (burst, ring, pop).
        void Showcase(RectTransform pot, RectTransform stage, RectTransform area, SoulElixirRecipe made, bool fresh)
        {
            var color = made.GradeColor;
            var at = new Vector2(0, 10);
            SoulTournamentFx.Rays(stage, at, color, 12, made.Grade >= 5 ? .12f : .07f, 14, 360);
            SoulTournamentFx.Glow(stage, at, color, 300, .4f);
            var potion = SoulUi.Icon(stage, PotionOf(made), 1, "Potion");
            var rect = potion.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
            rect.anchoredPosition = at;
            rect.sizeDelta = new Vector2(180, 180);
            SoulTournamentFx.Bob(rect, 8, 2);

            var done = SoulUi.Text(area, "완성!", 34, SoulUi.Accent, TextAlignmentOptions.MidlineLeft);
            done.fontStyle = FontStyles.Bold;
            SoulUi.Layout(done.gameObject, -1, 44);
            var name = SoulUi.Text(area, made.Name, 28, color, TextAlignmentOptions.MidlineLeft);
            name.fontStyle = FontStyles.Bold;
            SoulUi.FitLine(name, 20);
            SoulUi.Layout(name.gameObject, -1, 38);
            var legend = made.LegendOption;
            var plain = made.PlainExtras;
            string option = legend != null ? SoulUi.Colored($"★ {legend.Name}", color) + $"  {legend.Text}" : plain.Count > 0 ? SoulBrewing.ExtraText(plain[0]) : null;
            var line = SoulUi.Text(area, $"{made.StatText()}{(option != null ? "\n" + option : "")}", 22, Color.white, TextAlignmentOptions.TopLeft);
            SoulUi.Layout(line.gameObject, -1, option != null ? 64 : 34);
            SoulUi.Layout(SoulUi.Rect("Gap", area).gameObject, -1, 6);
            if (!fresh) return;
            SoulTournamentFx.PopIn(rect, .1f, .5f);
            SoulTournamentFx.PopIn(done.rectTransform, .3f, .35f);
            SoulTournamentFx.Flash(pot, new Color(color.r, color.g, color.b, .3f), .5f);
            SoulTournamentFx.Shockwave(stage, at, color, 460, .7f);
            SoulTournamentFx.Burst(stage, at, color, 30 + 10 * made.Grade, 650);
            if (made.Grade >= SoulBrewing.LegendGrade) SoulAlchemyArt.Play(stage, SoulFxArt.Pillar(SoulFxPalette.Holy), at + new Vector2(0, 80), 220, 14);
        }

        void Attempt(SoulElixirRecipe recipe)
        {
            if (holding) return;
            shownGrade = recipe.Grade;
            if (Campaign.TryBrew(recipe) != null)
            {
                holding = true;
                holdUntil = Time.unscaledTime + HoldTime;
            }
            Refresh();
        }

        void Cauldron(Transform main, SoulElixirRecipe recipe)
        {
            if (recipe.Serial != shownSerial) { shownSerial = recipe.Serial; shownTries = recipe.Tries; shownGrade = recipe.Grade; holding = false; }
            bool fresh = !holding && recipe.Tries > shownTries;
            int seen = holding ? recipe.Tries - 1 : recipe.Tries;    // the hidden attempt is not shown yet
            int grade = holding ? shownGrade : recipe.Grade;
            bool rose = fresh && recipe.Grade > shownGrade;
            if (!holding) { shownTries = recipe.Tries; shownGrade = recipe.Grade; }
            int max = Campaign.MaxTries;
            var last = !holding ? recipe.Last : null;
            // the brew takes the colour of its strongest stat so far; the glow round the pot is the grade's
            var top = SoulBrewing.Stats[0];
            int topValue = 0;
            foreach (var stat in SoulBrewing.Stats)
            {
                int value = 0;
                for (int i = 0; i < seen; i++) if (recipe.Rolls[i].Stat == stat) value += SoulBrewing.Gain(recipe.Rolls[i].Outcome);
                if (value > topValue) { top = stat; topValue = value; }
            }
            var tint = topValue > 0 ? SoulAlchemyArt.Liquid(top) : new Color(.55f, .6f, .75f);

            var pot = SoulUi.Framed("Cauldron", main, SoulKit.CardBg, last != null ? SoulBrewing.OutcomeColor(last.Outcome) : SoulUi.PanelBorder, 3);
            SoulUi.Layout(pot.gameObject, -1, CauldronHeight);
            var stage = Stage(pot, tint, true, holding, grade, seen > 0 ? SoulItemRules.GradeColor(grade) : tint);
            GradeLabel(stage, grade, rose);
            if (holding) SoulAlchemyArt.After(pot.gameObject, Mathf.Max(.05f, holdUntil - Time.unscaledTime), () => { holding = false; Refresh(); });

            var area = SoulUi.Rect("Area", pot);
            SoulUi.Place(area, Vector2.zero, Vector2.one, new Vector2(StageWidth + 8, 0), Vector2.zero);

            // one pip an attempt: gold 대성공, green 성공, grey 실패; the next one outlined (the hidden one glowing)
            var pips = SoulUi.Rect("Pips", area);
            SoulUi.Place(pips, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(-(max * (Pip + 8)) / 2f, -16 - Pip), new Vector2((max * (Pip + 8)) / 2f, -16));
            for (int i = 0; i < max; i++)
            {
                bool hidden = holding && i == seen;
                var pip = PipMark(pips, i < seen ? recipe.Rolls[i] : null, Pip, i == seen && !holding || hidden);
                SoulUi.Place(pip, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(i * (Pip + 8) + 4, -Pip / 2), new Vector2(i * (Pip + 8) + 4 + Pip, Pip / 2));
                if (hidden) SoulAlchemyArt.Shake(pip, 4, HoldTime, true);
                if (fresh && i == seen - 1) SoulTournamentFx.PopIn(pip, .05f, .3f);
            }

            // the last result, big (and a grade going up under it)
            var banner = SoulUi.Rect("Result", area);
            SoulUi.Place(banner, new Vector2(0, 1), Vector2.one, new Vector2(20, -164), new Vector2(-20, -74));
            if (last != null)
            {
                string line = $"<b>{SoulBrewing.OutcomeName(last.Outcome)}{(last.Outcome == SoulBrewOutcome.Fail ? "" : "!")}</b>   {SoulDescribe.StatName(StatRules, last.Stat)} +{SoulBrewing.Gain(last.Outcome)}";
                if (rose) line += $"\n<size=60%>{SoulUi.Colored($"▲ {SoulItemRules.GradeName(recipe.Grade)}", SoulItemRules.GradeColor(recipe.Grade))}</size>";
                var text = SoulUi.Text(banner, line, 16, SoulBrewing.OutcomeColor(last.Outcome), TextAlignmentOptions.Center);
                text.fontSize = last.Outcome == SoulBrewOutcome.Great ? 52 : 42;
                text.lineSpacing = -20;
                SoulUi.Stretch(text.rectTransform);
                if (fresh) SoulTournamentFx.PopIn(banner, .05f, last.Outcome == SoulBrewOutcome.Great ? .45f : .28f);
            }

            // the six main stats as they stand (the one just raised outlined in its outcome's colour)
            var stats = SoulUi.Rect("Stats", area);
            SoulUi.Place(stats, new Vector2(0, 1), Vector2.one, new Vector2(20, -276), new Vector2(-20, -176));
            var layout = SoulUi.Horizontal(stats.gameObject, 10);
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;
            foreach (var stat in SoulBrewing.Stats)
            {
                int value = 0;
                for (int i = 0; i < seen; i++) if (recipe.Rolls[i].Stat == stat) value += SoulBrewing.Gain(recipe.Rolls[i].Outcome);
                bool lit = last != null && last.Stat == stat;
                var tile = StatTile(stats, stat, value, lit ? SoulBrewing.OutcomeColor(last.Outcome) : (Color?)null, lit && fresh ? value - SoulBrewing.Gain(last.Outcome) : -1);
                if (lit && fresh) SoulTournamentFx.PopIn(tile, .1f, .35f);
            }

            // a bottle's price as it stands, and the odds of the next attempt
            var info = SoulUi.Rect("Info", area);
            SoulUi.Place(info, new Vector2(0, 1), Vector2.one, new Vector2(20, -354), new Vector2(-20, -292));
            var row = SoulUi.Horizontal(info.gameObject, 10);
            row.childAlignment = TextAnchor.MiddleLeft;
            Bottle(info, Campaign.BottleCost(recipe));
            SoulUi.Layout(SoulUi.Rect("Gap", info).gameObject, -1, -1, 1);
            Odds(info, SoulBrewOutcome.Great, Campaign.GreatChance);
            Odds(info, SoulBrewOutcome.Success, SoulBrewing.SuccessChance);
            Odds(info, SoulBrewOutcome.Fail, Campaign.FailChance);

            // 시도 (gold) · 완성 · 버리기
            var buttons = SoulUi.Rect("Buttons", area);
            SoulUi.Place(buttons, Vector2.zero, new Vector2(1, 0), new Vector2(20, 18), new Vector2(-20, 92));
            var bar = SoulUi.Horizontal(buttons.gameObject, 12);
            bar.childForceExpandWidth = false;
            bar.childForceExpandHeight = true;
            string tryBlock = Campaign.TryBlock(recipe);
            bool capped = recipe.Tries >= max;
            int price = Campaign.TryCost(recipe);
            var attempt = capped
                ? SoulUi.Button(buttons, $"시도 {max}/{max}", SoulUi.TabInactive, null, 28)
                : PriceButton(buttons, $"시도 {recipe.Tries + 1}/{max}", price, Campaign.Gold >= price, tryBlock == null ? SoulUi.TabActive : SoulUi.TabInactive,
                    () => Attempt(recipe), 28, out _, out _, out _);
            attempt.interactable = tryBlock == null && !holding;
            SoulUi.Layout(attempt.gameObject, -1, 74, 2);
            var finish = SoulUi.Button(buttons, "완성", recipe.Tries > 0 ? SoulUi.Confirm : SoulUi.TabInactive, () =>
            {
                if (holding) return;
                if (Campaign.FinishRecipe(recipe)) selectedSerial = finishedSerial = showcaseSerial = recipe.Serial;
                Refresh();
            }, 28);
            finish.interactable = recipe.Tries > 0 && !holding;
            SoulUi.Layout(finish.gameObject, -1, 74, 1);
            var discard = SoulUi.Button(buttons, "버리기", SoulUi.TabInactive, () => Confirm("elixir_discard", "만들던 영약을 버리시겠습니까?", () => Campaign.DiscardRecipe(recipe)), 22);
            discard.interactable = !holding;
            SoulUi.Layout(discard.gameObject, 150, 74);

            if (fresh && last != null) Outcome(pot, stage, last.Outcome, $"+{SoulBrewing.Gain(last.Outcome)} {SoulDescribe.StatName(StatRules, last.Stat)}");
        }

        // The burst as an attempt's outcome shows.
        static void Outcome(RectTransform pot, RectTransform stage, SoulBrewOutcome outcome, string gain)
        {
            var cauldron = (RectTransform)stage.Find("Cauldron");
            var mouth = PotAt + SoulAlchemyArt.MouthOffset;
            // what it added rises out of the pot; the pot jumps (a 실패 slumps)
            SoulAlchemyArt.Float(stage, gain, SoulBrewing.OutcomeColor(outcome), mouth + new Vector2(0, 40), outcome == SoulBrewOutcome.Great ? 50 : 38,
                outcome == SoulBrewOutcome.Fail ? 70 : 150, outcome == SoulBrewOutcome.Great ? 1.4f : 1.1f, .08f);
            SoulAlchemyArt.Punch(cauldron, outcome == SoulBrewOutcome.Great ? .22f : outcome == SoulBrewOutcome.Success ? .12f : .1f, outcome == SoulBrewOutcome.Great ? .45f : .32f,
                outcome == SoulBrewOutcome.Fail);
            switch (outcome)
            {
                case SoulBrewOutcome.Great:
                    SoulTournamentFx.Flash(pot, new Color(1f, .85f, .35f, .4f), .55f);
                    SoulAlchemyArt.Play(stage, SoulFxArt.Blast(SoulFxPalette.Holy), mouth + new Vector2(0, 40), 420, 16);
                    SoulAlchemyArt.Play(stage, SoulFxArt.Pillar(SoulFxPalette.Holy), mouth + new Vector2(0, 120), 200, 14);
                    SoulTournamentFx.Shockwave(stage, mouth, SoulUi.Accent, 560, .7f);
                    SoulTournamentFx.Burst(stage, mouth, SoulUi.Accent, 60, 760);
                    SoulTournamentFx.Burst(pot, Vector2.zero, new Color(1f, .95f, .7f), 30, 900);
                    SoulAlchemyArt.Shake(pot, 16, .5f);
                    break;
                case SoulBrewOutcome.Success:
                    SoulAlchemyArt.Play(stage, SoulFxArt.Nova(SoulFxPalette.Poison), mouth, 320, 16);
                    SoulAlchemyArt.Play(stage, SoulFxArt.Rays(SoulFxPalette.Poison), mouth + new Vector2(0, 50), 200, 14);
                    SoulTournamentFx.Burst(stage, mouth, SoulUi.Good, 26, 480);
                    SoulAlchemyArt.Shake(cauldron, 8, .3f);
                    break;
                default:
                    SoulAlchemyArt.Play(stage, SoulFxArt.Puff(SoulFxPalette.Smoke), mouth + new Vector2(0, 50), 260, 12);
                    SoulAlchemyArt.Shake(cauldron, 5, .25f);
                    break;
            }
        }

        // One attempt's pip: its outcome's colour with the stat's icon; empty (the next one outlined in white).
        static RectTransform PipMark(Transform parent, SoulBrewRoll roll, float size, bool next = false)
        {
            var color = roll == null ? SoulUi.Inset : roll.Outcome == SoulBrewOutcome.Fail ? FailColor : SoulBrewing.OutcomeColor(roll.Outcome);
            var pip = SoulUi.Framed("Pip", parent, color, next ? Color.white : new Color(0, 0, 0, .8f), next ? 3 : 2);
            pip.GetComponent<Image>().raycastTarget = false;
            if (roll == null) return pip;
            var mark = SoulUi.Icon(pip, SoulIconSet.Stat(roll.Stat), size - 12);
            SoulUi.Stretch(mark.rectTransform, 6);
            mark.raycastTarget = false;
            return pip;
        }

        // "(potion) 1병 (coin) 230": what one party's dose costs as the elixir stands.
        static void Bottle(Transform parent, int cost)
        {
            var chip = SoulUi.Panel("Bottle", parent, SoulUi.Inset, true);
            chip.raycastTarget = false;
            var row = SoulUi.Horizontal(chip.gameObject, 8);
            row.padding = new RectOffset(10, 16, 6, 6);
            row.childAlignment = TextAnchor.MiddleLeft;
            row.childForceExpandHeight = false;
            SoulUi.Icon(chip.transform, SoulIconSet.Ui("potion_mana"), 40);
            var word = SoulUi.Text(chip.transform, "1병", 22, SoulUi.SubText);
            word.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Icon(chip.transform, SoulIconSet.Ui("gold"), 32);
            var amount = SoulUi.Text(chip.transform, $"<b>{cost:N0}</b>", 28, SoulUi.Accent);
            amount.textWrappingMode = TextWrappingModes.NoWrap;
        }

        // "대성공 12% +6" in the outcome's colour.
        static void Odds(Transform parent, SoulBrewOutcome outcome, float chance)
        {
            var chip = SoulUi.Panel("Odds", parent, SoulUi.Inset, true);
            chip.raycastTarget = false;
            var row = SoulUi.Horizontal(chip.gameObject, 6);
            row.padding = new RectOffset(12, 12, 6, 6);
            row.childAlignment = TextAnchor.MiddleCenter;
            row.childForceExpandHeight = false;
            var text = SoulUi.Text(chip.transform, $"<b>{SoulBrewing.OutcomeName(outcome)}</b> {chance * 100:0}%  {SoulUi.Colored($"+{SoulBrewing.Gain(outcome)}", Color.white)}",
                20, SoulBrewing.OutcomeColor(outcome));
            text.textWrappingMode = TextWrappingModes.NoWrap;
        }

        // A main stat: icon, its name in its colour, the amount (dim at 0). lit: outlined (the stat just raised).
        // from ≥ 0: the amount counts up from it (the stat an attempt just raised).
        RectTransform StatTile(Transform parent, StatType stat, int value, Color? lit, int from = -1)
        {
            var tile = SoulUi.Framed("Stat", parent, SoulUi.Inset, lit ?? SoulUi.PanelBorder, lit != null ? 3 : 2);
            tile.GetComponent<Image>().raycastTarget = false;
            var icon = SoulUi.Icon(tile, SoulIconSet.Stat(stat), 42);
            SoulUi.Place(icon.rectTransform, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(8, -21), new Vector2(50, 21));
            icon.color = new Color(1, 1, 1, value > 0 ? 1 : .35f);
            var name = SoulUi.Text(tile, SoulDescribe.StatName(StatRules, stat), 16, value > 0 ? SoulDescribe.StatColor(StatRules, stat) : SoulUi.SubText, TextAlignmentOptions.BottomLeft);
            name.fontSize = 20;
            SoulUi.FitLine(name, 16);
            SoulUi.Place(name.rectTransform, new Vector2(0, .5f), Vector2.one, new Vector2(56, 0), new Vector2(-4, -6));
            var amount = SoulUi.Text(tile, value > 0 ? $"+{value}" : "0", 16, value > 0 ? Color.white : SoulUi.SubText, TextAlignmentOptions.TopLeft);
            amount.fontSize = 30;
            amount.fontStyle = FontStyles.Bold;
            SoulUi.Place(amount.rectTransform, Vector2.zero, new Vector2(1, .5f), new Vector2(56, 4), new Vector2(-4, 0));
            if (from >= 0 && from < value) SoulTournamentFx.Count(amount, from, value, .35f, .45f, "+{0}");
            return tile;
        }

        // ── finished elixirs ──

        void Card(Transform parent, SoulElixirRecipe recipe)
        {
            bool chosen = selectedSerial == recipe.Serial;
            var grade = recipe.GradeColor;
            var card = SoulUi.Framed("Elixir", parent, chosen ? SoulUi.SelectedBg : SoulKit.CardBg, chosen ? SoulUi.TabActive : grade, chosen ? 3 : 2);
            card.GetComponent<Image>().raycastTarget = true;
            SoulUi.Clickable(card.gameObject).onClick.AddListener(() => { selectedSerial = recipe.Serial; Message = null; Refresh(); });
            var well = SoulUi.Framed("Picture", card, SoulUi.Inset, grade, 2);
            well.GetComponent<Image>().raycastTarget = false;
            SoulUi.Place(well, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(12, -54), new Vector2(120, 54));
            var icon = SoulUi.Icon(well, PotionOf(recipe), 84);
            SoulUi.Stretch(icon.rectTransform, 12);
            var stock = SoulUi.Text(well, $"{recipe.Stock}병", 16, recipe.Stock > 0 ? Color.white : SoulUi.Bad, TextAlignmentOptions.BottomRight);
            stock.fontSize = 22;
            stock.fontStyle = FontStyles.Bold;
            SoulUi.Stretch(stock.rectTransform, 6);

            var name = SoulUi.Text(card, recipe.Name, 16, grade, TextAlignmentOptions.MidlineLeft);
            name.fontSize = 24;
            name.fontStyle = FontStyles.Bold;
            SoulUi.FitLine(name, 18);
            SoulUi.Place(name.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(134, -50), new Vector2(-12, -10));

            // its stats as icon · amount, strongest first, then its grade bonuses as icons
            var stats = SoulUi.Rect("Stats", card);
            SoulUi.Place(stats, new Vector2(0, .5f), new Vector2(1, .5f), new Vector2(134, -24), new Vector2(-12, 18));
            var row = SoulUi.Horizontal(stats.gameObject, 6);
            row.childAlignment = TextAnchor.MiddleLeft;
            row.childForceExpandHeight = false;
            var bonuses = new List<SoulStatBonus>();
            foreach (var stat in SoulBrewing.Stats) if (recipe.StatOf(stat) > 0) bonuses.Add(new SoulStatBonus { Stat = stat, Value = recipe.StatOf(stat) });
            bonuses.Sort((a, b) => b.Value.CompareTo(a.Value));
            int shown = recipe.Extras != null && recipe.Extras.Count > 0 ? 2 : 3;
            for (int i = 0; i < bonuses.Count && i < shown; i++)
            {
                SoulUi.Icon(stats, SoulIconSet.Stat(bonuses[i].Stat), 30);
                var amount = SoulUi.Text(stats, $"+{bonuses[i].Value:0}", 22, SoulUi.Good);
                amount.fontStyle = FontStyles.Bold;
                amount.textWrappingMode = TextWrappingModes.NoWrap;
                SoulUi.Layout(amount.gameObject, 48, 36);
            }
            var legend = recipe.LegendOption;
            if (legend != null)
            {
                var star = SoulUi.Text(stats, "★", 26, SoulItemRules.GradeColor(SoulBrewing.LegendGrade));
                star.textWrappingMode = TextWrappingModes.NoWrap;
            }
            foreach (var extra in recipe.PlainExtras) SoulUi.Icon(stats, SoulSheetKit.StatIcon(extra.Stat), 30);

            var price = SoulUi.Text(card, $"{Campaign.BottleCost(recipe):N0}", 16, SoulUi.Accent, TextAlignmentOptions.BottomRight);
            price.fontSize = 24;
            price.fontStyle = FontStyles.Bold;
            SoulUi.Place(price.rectTransform, new Vector2(.5f, 0), new Vector2(1, 0), new Vector2(0, 10), new Vector2(-48, 44));
            var coin = SoulUi.Icon(card, SoulIconSet.Ui("gold"), 28);
            SoulUi.Place(coin.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-42, 12), new Vector2(-12, 42));
            var takers = Campaign.Parties.FindAll(party => party.Elixir == recipe.Serial);
            if (takers.Count > 0)
            {
                var drunk = SoulUi.Text(card, string.Join(" · ", takers.ConvertAll(party => party.Name)), 16, recipe.Stock < takers.Count ? SoulUi.Bad : SoulUi.SubText, TextAlignmentOptions.BottomLeft);
                drunk.fontSize = 20;
                SoulUi.FitLine(drunk, 16);
                SoulUi.Place(drunk.rectTransform, new Vector2(0, 0), new Vector2(.6f, 0), new Vector2(134, 10), new Vector2(0, 44));
            }

            if (recipe.Serial != finishedSerial) return;
            // just finished: it drops in with a burst in its grade's colour
            SoulTournamentFx.PopIn(card, .05f, .45f);
            SoulTournamentFx.Burst(card, Vector2.zero, grade, 20 + 8 * recipe.Grade, 500);
            if (recipe.Grade >= 5) SoulTournamentFx.Shockwave(card, Vector2.zero, grade, 520, .8f);
        }

        void Detail(Transform side, SoulElixirRecipe recipe)
        {
            bool entrance = recipe.Serial == finishedSerial;
            var color = recipe.GradeColor;
            var picked = SoulKit.Tile(side, PotionOf(recipe), 88, color);
            SoulKit.Header(side, picked, SoulUi.Colored(recipe.Name, color), $"{SoulUi.Colored(recipe.GradeName, color)} · 보유 {recipe.Stock}병");
            if (entrance)
            {
                SoulTournamentFx.PopIn(picked, .1f, .45f);
                SoulAlchemyArt.Play(picked, SoulFxArt.Nova(SoulAlchemyArt.Palette(recipe.Grade)), Vector2.zero, 200, 14);
            }

            SoulKit.Section(side, "효과", "파티 전원");
            var grid = SoulKit.FitGrid(side, 140, 76, 8, 3);
            foreach (var stat in SoulBrewing.Stats)
                if (recipe.StatOf(stat) > 0) StatTile(grid, stat, recipe.StatOf(stat), null);

            var legend = recipe.LegendOption;
            var plain = recipe.PlainExtras;
            if (legend != null || plain.Count > 0) SoulKit.Section(side, "등급 보너스", SoulUi.Colored(recipe.GradeName, color));
            if (legend != null)
            {
                // 전설 전용: a gold card of its own, name and what it does
                var card = SoulUi.Framed("Legend", side, new Color(.16f, .12f, .05f, 1f), color, 3);
                card.GetComponent<Image>().raycastTarget = false;
                SoulUi.Layout(card.gameObject, -1, 96);
                var name = SoulUi.Text(card, $"★ {legend.Name}", 26, color, TextAlignmentOptions.TopLeft);
                name.fontStyle = FontStyles.Bold;
                SoulUi.Place(name.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(14, -44), new Vector2(-14, -8));
                var does = SoulUi.Text(card, legend.Text, 20, Color.white, TextAlignmentOptions.TopLeft);
                SoulUi.Place(does.rectTransform, Vector2.zero, Vector2.one, new Vector2(14, 8), new Vector2(-14, -46));
                if (entrance)
                {
                    SoulTournamentFx.PopIn(card, .3f, .5f);
                    SoulTournamentFx.Burst(card, Vector2.zero, color, 40, 600);
                }
            }
            {
                for (int i = 0; i < plain.Count; i++)
                {
                    var extra = plain[i];
                    var line = SoulUi.Framed("Extra", side, SoulUi.Inset, color, 2);
                    line.GetComponent<Image>().raycastTarget = false;
                    SoulUi.Layout(line.gameObject, -1, 56);
                    var icon = SoulUi.Icon(line, SoulSheetKit.StatIcon(extra.Stat), 40);
                    SoulUi.Place(icon.rectTransform, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(10, -20), new Vector2(50, 20));
                    var text = SoulUi.Text(line, SoulBrewing.ExtraText(extra), 22, Color.white, TextAlignmentOptions.MidlineLeft);
                    SoulUi.Place(text.rectTransform, Vector2.zero, Vector2.one, new Vector2(62, 0), new Vector2(-10, 0));
                    if (entrance) SoulTournamentFx.PopIn(line, (legend != null ? .6f : .35f) + .22f * i, .35f);
                }
            }

            SoulKit.Section(side, "제조 기록", $"{Count(recipe, SoulBrewOutcome.Great)} · {Count(recipe, SoulBrewOutcome.Success)} · {Count(recipe, SoulBrewOutcome.Fail)}");
            var pips = SoulUi.Row(side, SmallPip, 6);
            pips.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = false;
            foreach (var roll in recipe.Rolls) SoulUi.Layout(PipMark(pips, roll, SmallPip).gameObject, SmallPip, SmallPip);

            var takers = Campaign.Parties.FindAll(party => party.Elixir == recipe.Serial);
            if (takers.Count > 0)
                SoulKit.Lines(side, new[] { new SoulLine(SoulIconSet.Ui("party"), SoulUi.Colored(string.Join(" · ", takers.ConvertAll(party => party.Name)), recipe.Stock < takers.Count ? SoulUi.Bad : Color.white)) });

            SoulKit.Section(side, "제조");
            foreach (int amount in new[] { 1, 3 })
            {
                int n = amount, cost = Campaign.BottleCost(recipe) * n;
                var brew = PriceButton(side, $"{n}병 제조", cost, Campaign.Gold >= cost, Campaign.BottleBlock(recipe, n) == null ? SoulUi.TabActive : SoulUi.TabInactive,
                    () => Confirm("brew", $"영약을 제조하시겠습니까?\n<size=24>{recipe.Name} ×{n} · {cost} 금화</size>", () => Campaign.BrewBottles(recipe, n)), 24, out _, out _, out _);
                brew.interactable = Campaign.BottleBlock(recipe, n) == null;
                SoulUi.Layout(brew.gameObject, -1, 60);
            }
            SoulKit.Action(side, "버리기", SoulUi.TabInactive, true,
                () => Confirm("elixir_discard", $"영약을 버리시겠습니까?\n<size=24>{recipe.Name}{(recipe.Stock > 0 ? $" · 보유 {recipe.Stock}병도 사라집니다" : "")}</size>", () => Campaign.DiscardRecipe(recipe)), 52);
        }

        // ── the elixir's tooltip (출정 화면, cards) ──

        public static string Title(SoulElixirRecipe recipe) => SoulUi.Colored(recipe.Name, recipe.GradeColor);

        // Its bottle: the grade's shape, filled in the colour of its strongest stat.
        public static Sprite PotionOf(SoulElixirRecipe recipe)
        {
            return SoulAlchemyArt.Potion(recipe.Grade, recipe.TotalStats > 0 ? SoulAlchemyArt.Liquid(recipe.TopStat) : new Color(.55f, .6f, .75f));
        }

        // Header: a bottle's price and the bottles held. Body: its stats (strongest first), its grade bonuses, how it was
        // made, who drinks it.
        public static List<SoulLine> ElixirLines(SoulCampaign campaign, SoulElixirRecipe recipe)
        {
            var rules = campaign?.Rules;
            var lines = new List<SoulLine>
            {
                new SoulLine(SoulIconSet.Ui("gold"), "") { Price = campaign != null ? $"{campaign.BottleCost(recipe):N0}" : "", Times = $"보유 {recipe.Stock}병" },
                SoulLine.Title("효과 · 파티 전원"),
            };
            var bonuses = new List<SoulStatBonus>();
            foreach (var stat in SoulBrewing.Stats) if (recipe.StatOf(stat) > 0) bonuses.Add(new SoulStatBonus { Stat = stat, Value = recipe.StatOf(stat) });
            bonuses.Sort((a, b) => b.Value.CompareTo(a.Value));
            foreach (var bonus in bonuses)
                lines.Add(new SoulLine(SoulIconSet.Stat(bonus.Stat), SoulDescribe.Colored(rules, bonus.Stat)) { Right = SoulUi.Colored($"+{bonus.Value:0}", SoulUi.Good) });
            var legend = recipe.LegendOption;
            var plain = recipe.PlainExtras;
            if (legend != null || plain.Count > 0)
            {
                lines.Add(SoulLine.Title($"등급 보너스 · {SoulUi.Colored(recipe.GradeName, recipe.GradeColor)}"));
                if (legend != null)
                    lines.Add(new SoulLine(SoulSheetKit.StatIcon(legend.Stats[0].Stat), $"{SoulUi.Colored($"<b>★ {legend.Name}</b>", recipe.GradeColor)}  {legend.Text}"));
                foreach (var extra in plain) lines.Add(new SoulLine(SoulSheetKit.StatIcon(extra.Stat), SoulBrewing.ExtraText(extra)));
            }
            lines.Add(new SoulLine(null, $"시도 {recipe.Tries}회 · {Count(recipe, SoulBrewOutcome.Great)} · {Count(recipe, SoulBrewOutcome.Success)} · {Count(recipe, SoulBrewOutcome.Fail)}"));
            var takers = campaign?.Parties.FindAll(party => party.Elixir == recipe.Serial);
            if (takers != null && takers.Count > 0)
                lines.Add(new SoulLine(SoulIconSet.Ui("party"), SoulUi.Colored(string.Join(" · ", takers.ConvertAll(party => party.Name)), recipe.Stock < takers.Count ? SoulUi.Bad : Color.white)));
            lines.Add(new SoulLine(null, "출정할 때 1병 · 귀환하면 사라짐"));
            return lines;
        }

        static string Count(SoulElixirRecipe recipe, SoulBrewOutcome outcome)
            => SoulUi.Colored($"{SoulBrewing.OutcomeName(outcome)} {recipe.Count(outcome)}", SoulBrewing.OutcomeColor(outcome));
    }
}
