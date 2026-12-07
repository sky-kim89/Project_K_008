using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SoulMercenaries
{
    // ── 깃발대 ──────────────────────────────────────────────────
    // The building at the north end of the village. Its level is the number of open stands (the header's 강화 opens
    // the next one). 깃발대: the five stands across the top — each flag on its stand swaying, its name and effect under
    // it, a shut stand shows the guild level it waits for — and the company's flags under them. 깃발 도감: every flag
    // in one grid (the company's first, then by grade), the ones not won dimmed. Tap selects (a stand or a flag); the side panel's button acts.
    public sealed class SoulFlagStandPopup : SoulBuildingPopup
    {
        protected override SoulBuildingKind Kind => SoulBuildingKind.FlagStand;
        protected override string[] Tabs => new[] { "깃발대", "깃발 도감" };
        protected override string TitleNote => "용병 전체 적용";
        const float SideWidth = 520, StandMin = 210, StandHeight = 376, PictureHeight = 230, TileSize = 132, HeadPicture = 150, ButtonHeight = 64;
        int pickedStand, tab;
        string pickedFlag;
        bool flagPicked; // the side panel shows the flag (else the stand)

        protected override void TabChosen(int index) { tab = index; flagPicked = false; }

        protected override void BuildBody(RectTransform body, int tab)
        {
            this.tab = tab;
            var (mainArea, sideArea) = SoulKit.Split(body, SideWidth);
            var main = SoulKit.Scroll(mainArea);
            if (pickedStand >= SoulCampaign.FlagSlots) pickedStand = 0;
            if (tab == 0) Stands(main);
            else Codex(main);

            var side = SoulKit.Side(sideArea, ButtonHeight, out var foot);
            var picked = flagPicked ? SoulFlags.Get(pickedFlag) : null;
            if (picked == null && tab == 1) picked = SoulFlags.All[0];
            if (picked != null) FlagDetail(side, foot, picked);
            else StandDetail(side, foot, pickedStand);
        }

        void PickStand(int slot) { pickedStand = slot; flagPicked = false; Message = null; Refresh(); }
        void PickFlag(SoulFlagDef def) { pickedFlag = def.Id; flagPicked = true; Message = null; Refresh(); }

        // ── 깃발대 ──

        void Stands(Transform main)
        {
            var c = Campaign;
            int raised = 0;
            foreach (var id in c.FlagsRaised) if (id != null) raised++;
            SoulKit.Section(main, "깃발대", $"{raised}/{c.FlagSlotsOpen}");
            var stands = SoulKit.FitGrid(main, StandMin, StandHeight, 12, SoulCampaign.FlagSlots);
            for (int i = 0; i < SoulCampaign.FlagSlots; i++) Stand(stands, i);

            var owned = new List<SoulFlagDef>();
            foreach (var id in c.FlagsOwned) { var def = SoulFlags.Get(id); if (def != null) owned.Add(def); }
            SoulKit.Section(main, "보유 깃발", $"{owned.Count}/{SoulFlags.All.Length}");
            if (owned.Count == 0) return;
            var grid = SoulKit.TileGrid(main, TileSize, 10);
            foreach (var def in owned)
            {
                int at = System.Array.IndexOf(c.FlagsRaised, def.Id);
                FlagTile(grid, def, at >= 0 ? $"{at + 1}번" : null);
            }
        }

        // One stand: its flag swaying with its name and effect under it; empty; or shut (the guild level it waits for).
        void Stand(Transform grid, int slot)
        {
            var c = Campaign;
            bool open = slot < c.FlagSlotsOpen, chosen = !flagPicked && pickedStand == slot;
            var def = open ? SoulFlags.Get(c.FlagsRaised[slot]) : null;
            var border = chosen ? SoulUi.Accent : def != null ? SoulFlags.GradeColor(def) : SoulUi.PanelBorder;
            var card = SoulUi.Framed("Stand", grid, open ? SoulKit.CardBg : SoulUi.Inset, border, chosen ? 3 : 2);
            SoulUi.Clickable(card.gameObject).onClick.AddListener(() => PickStand(slot));

            var number = SoulUi.Text(card, $"{slot + 1}", 22, chosen ? SoulUi.Accent : SoulUi.SubText, TextAlignmentOptions.TopLeft);
            number.fontStyle = FontStyles.Bold;
            SoulUi.Place(number.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(14, -44), new Vector2(64, -10));

            var stage = SoulUi.Rect("Stage", card);
            SoulUi.Place(stage, new Vector2(0, 1), Vector2.one, new Vector2(10, -12 - PictureHeight), new Vector2(-10, -12));
            var words = SoulUi.Rect("Words", card);
            SoulUi.Place(words, Vector2.zero, Vector2.one, new Vector2(12, 10), new Vector2(-12, -PictureHeight - 18));

            if (def != null)
            {
                SoulFlagArt.FitBanner(stage, def, new Vector2(StandMin - 20, PictureHeight), true);
                SoulFlagArt.StatChip(card, def, 44, Vector2.one, 8);
                var name = SoulUi.Text(words, def.Name, 22, SoulFlags.GradeColor(def), TextAlignmentOptions.Top);
                name.fontStyle = FontStyles.Bold;
                SoulUi.FitLine(name, 17);
                SoulUi.Place(name.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(0, -32), Vector2.zero);
                var effect = SoulUi.Text(words, SoulFlags.EffectText(def, c.Rules), 17, SoulUi.SubText, TextAlignmentOptions.Top);
                SoulUi.Place(effect.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(0, -36));
                if (!Application.isMobilePlatform) SoulTooltip.Attach(card, SoulFlagArt.Emblem(def), def.Name, () => SoulFlagArt.Lines(def, c));
                return;
            }
            if (open)
            {
                var empty = SoulUi.Text(words, "빈 자리", 20, SoulUi.SubText, TextAlignmentOptions.Top);
                SoulUi.Stretch(empty.rectTransform);
                return;
            }
            var shut = SoulUi.Icon(stage, SoulIconSet.Ui("lock"), 72);
            shut.rectTransform.anchorMin = shut.rectTransform.anchorMax = new Vector2(.5f, .5f);
            shut.color = new Color(1, 1, 1, .55f);
            int need = SoulCampaign.FlagSlotGuildLevel(slot);
            var level = SoulUi.Text(words, $"길드 Lv.{need}", 20, c.GuildLevel >= need ? SoulUi.Good : SoulUi.Bad, TextAlignmentOptions.Top);
            level.fontStyle = FontStyles.Bold;
            SoulUi.Stretch(level.rectTransform);
        }

        void FlagTile(Transform grid, SoulFlagDef def, string badge, bool dim = false)
        {
            var c = Campaign;
            var tile = SoulFlagArt.Tile(grid, def, TileSize, flagPicked && pickedFlag == def.Id, dim, () => PickFlag(def), badge);
            if (!Application.isMobilePlatform) SoulTooltip.Attach(tile, SoulFlagArt.Emblem(def), def.Name, () => SoulFlagArt.Lines(def, c));
        }

        // ── 깃발 도감 ──

        void Codex(Transform main)
        {
            // one list (where a flag comes from does not matter to the player): the company's first, then by grade
            var c = Campaign;
            var all = new List<SoulFlagDef>(SoulFlags.All);
            all.Sort((a, b) =>
            {
                int owned = c.HasFlag(b.Id).CompareTo(c.HasFlag(a.Id));
                return owned != 0 ? owned : b.Grade.CompareTo(a.Grade);
            });
            SoulKit.Section(main, "전체 깃발", $"{c.FlagsOwned.Count}/{all.Count}");
            var grid = SoulKit.TileGrid(main, TileSize, 10);
            foreach (var def in all)
            {
                int at = System.Array.IndexOf(c.FlagsRaised, def.Id);
                FlagTile(grid, def, at >= 0 ? $"{at + 1}번" : null, !c.HasFlag(def.Id));
            }
        }

        // ── the side panel ──

        // The picture (the flag swaying, in its grade's frame), the name and what it is.
        void Head(Transform side, SoulFlagDef def, string title, string subtitle, Color frame, Sprite icon = null)
        {
            var box = SoulUi.Framed("Picture", side, SoulUi.Inset, frame, 2);
            SoulUi.Layout(box.gameObject, HeadPicture, HeadPicture);
            if (def != null) SoulFlagArt.FitBanner(box, def, new Vector2(HeadPicture - 16, HeadPicture - 16), true, !Campaign.HasFlag(def.Id));
            else if (icon != null)
            {
                var image = SoulUi.Icon(box, icon, HeadPicture * .45f);
                image.rectTransform.anchorMin = image.rectTransform.anchorMax = new Vector2(.5f, .5f);
                image.color = new Color(1, 1, 1, .55f);
            }
            SoulKit.Header(side, box, title, subtitle);
        }

        // A flag: what it does, how it is won; 세우기 (into the picked stand, or the first free one) / 교체 / 내리기.
        void FlagDetail(Transform side, Transform foot, SoulFlagDef def)
        {
            var c = Campaign;
            bool owned = c.HasFlag(def.Id), raised = c.IsRaised(def.Id);
            int at = System.Array.IndexOf(c.FlagsRaised, def.Id);
            string state = raised ? SoulUi.Colored($"{at + 1}번 칸에 세움", SoulUi.Accent) : owned ? SoulUi.Colored("보유", SoulUi.Good) : SoulUi.Colored("미획득", SoulUi.SubText);
            Head(side, def, def.Name, $"{SoulFlagArt.Subtitle(def)}\n{state}", SoulFlags.GradeColor(def));
            SoulKit.Lines(side, SoulFlagArt.Lines(def, c));
            if (!owned)
            {
                Wide(SoulKit.Action(foot, "미획득", SoulUi.TabInactive, false, null, ButtonHeight, SoulIconSet.Ui("lock")));
                return;
            }
            if (raised)
            {
                Wide(SoulKit.Action(foot, "내리기", SoulUi.TabInactive, true, () =>
                {
                    if (c.LowerFlag(at)) { pickedStand = at; flagPicked = false; }
                    Refresh();
                }, ButtonHeight));
                return;
            }
            int slot = pickedStand < c.FlagSlotsOpen ? pickedStand : c.FreeFlagSlot();
            if (slot >= 0 && c.FlagsRaised[slot] != null && c.FreeFlagSlot() >= 0 && flagPicked && tab == 1) slot = c.FreeFlagSlot(); // from the codex: a free stand first
            string block = slot < 0 ? "열린 칸이 없습니다" : c.RaiseBlock(def.Id, slot);
            string word = slot < 0 ? "세우기" : c.FlagsRaised[slot] != null ? $"{slot + 1}번 칸과 교체" : $"{slot + 1}번 칸에 세우기";
            Wide(SoulKit.Action(foot, word, SoulUi.TabActive, block == null, () =>
            {
                if (c.RaiseFlag(def.Id, slot)) { pickedStand = slot; flagPicked = false; Message = null; }
                else Message = c.RaiseBlock(def.Id, slot);
                Refresh();
            }, ButtonHeight));
        }

        // A stand: the flag on it, or what it is waiting for.
        void StandDetail(Transform side, Transform foot, int slot)
        {
            var c = Campaign;
            if (slot < c.FlagSlotsOpen)
            {
                var def = SoulFlags.Get(c.FlagsRaised[slot]);
                if (def != null) { FlagDetail(side, foot, def); return; }
                Head(side, null, $"{slot + 1}번 칸", SoulUi.Colored("빈 자리", SoulUi.SubText), SoulUi.PanelBorder);
                // the flags that could go up here: tap one, then its button
                var idle = c.FlagsOwned.FindAll(id => !c.IsRaised(id));
                if (idle.Count == 0) return;
                SoulKit.Section(side, "보유 깃발", $"{idle.Count}");
                var grid = SoulKit.TileGrid(side, 104, 8);
                foreach (var id in idle) { var flag = SoulFlags.Get(id); if (flag != null) FlagTile(grid, flag, null); }
                return;
            }
            int need = SoulCampaign.FlagSlotGuildLevel(slot);
            Head(side, null, $"{slot + 1}번 칸", SoulUi.Colored("잠김", SoulUi.SubText), SoulUi.PanelBorder, SoulIconSet.Ui("lock"));
            SoulSheetKit.Line(side, SoulIconSet.Get("guild:renown"), $"길드 Lv.{need}", c.GuildLevel >= need ? SoulUi.Good : SoulUi.Bad);
            SoulSheetKit.Line(side, SoulIconSet.Ui("level"), $"깃발대 Lv.{slot + 1}", c.FlagSlotsOpen == slot ? SoulUi.Accent : SoulUi.SubText);
        }

        static void Wide(Button button) => SoulUi.Layout(button.gameObject, -1, ButtonHeight, 1);
    }
}
