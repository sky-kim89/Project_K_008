using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SoulMercenaries
{
    // ── 게시판: the 평판 bar, the notices taken (their free places as empty frames), then the board ──

    public sealed class SoulBoardPopup : SoulBuildingPopup
    {
        protected override SoulBuildingKind Kind => SoulBuildingKind.Board;
        protected override string[] Tabs => new[] { "의뢰" };

        const float CardWidth = 540, CardHeight = 252, Picture = 120, Pad = 16, Right = Pad + Picture + 20, ButtonHeight = 56;
        static readonly Color UrgentColor = new Color(1f, .56f, .24f);
        static readonly Color[] GradeColors =
        {
            new Color(.55f, .55f, .55f), new Color(.3f, .62f, .32f), new Color(.25f, .45f, .8f), new Color(.6f, .32f, .78f), new Color(.9f, .66f, .12f),
        };

        protected override void BuildBody(RectTransform body, int tab)
        {
            var main = SoulKit.Scroll(body);
            FameBar(main);

            SoulKit.Section(main, "진행 중", $"{Campaign.Active.Count}/{Campaign.QuestSlots}");
            var taken = SoulKit.FitGrid(main, CardWidth, CardHeight, 14);
            foreach (var quest in Campaign.Active.ToArray()) Card(taken, quest, true);
            for (int i = Campaign.Active.Count; i < Campaign.QuestSlots; i++)
                SoulUi.Framed("Empty", taken, SoulUi.Inset, SoulUi.PanelBorder, 2);

            var head = SoulKit.Section(main, "게시판", Campaign.Board.Count.ToString());
            int price = Campaign.BoardRerollPrice;
            var reroll = SoulUi.Button(head, price > 0 ? $"새로고침  {price}" : "새로고침", SoulUi.TabInactive, () =>
            {
                Message = Campaign.RerollBoard() ? null : "금화가 부족합니다";
                Refresh();
            }, 18, price > 0 ? SoulIconSet.Ui("gold") : null);
            SoulUi.Layout(reroll.gameObject, 200, 48);
            reroll.interactable = Campaign.Gold >= price;
            if (Campaign.Board.Count == 0) return;
            var board = SoulKit.FitGrid(main, CardWidth, CardHeight, 14);
            foreach (var quest in Campaign.Board.ToArray()) Card(board, quest, false);
        }

        // ── 평판: level, the way to the next one, and what every notice pays on top ──

        void FameBar(Transform parent)
        {
            var bar = SoulUi.Framed("Fame", parent, SoulKit.CardBg, SoulUi.PanelBorder, 2);
            SoulUi.Layout(bar.gameObject, -1, 108);
            bar.GetComponent<Image>().raycastTarget = true;

            var icon = SoulUi.Icon(bar, SoulIconSet.Ui("trophy"), 68);
            SoulUi.Place(icon.rectTransform, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(20, -34), new Vector2(88, 34));

            int level = Campaign.FameLevel;
            var title = SoulUi.Text(bar, $"평판 Lv.{level}", 28, Color.white, TextAlignmentOptions.BottomLeft);
            title.fontStyle = FontStyles.Bold;
            title.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Place(title.rectTransform, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(104, 0), new Vector2(480, 46));

            var (have, need) = Campaign.FameProgress;
            var gauge = SoulUi.Bar(bar, SoulUi.Accent, 14);
            SoulUi.Place((RectTransform)gauge.parent, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(106, -30), new Vector2(520, -16));
            SoulUi.SetRatio(gauge, need > 0 ? have / (float)need : 1);
            var count = SoulUi.Text(bar, need > 0 ? $"{have}/{need}" : "최고", 22, SoulUi.SubText, TextAlignmentOptions.MidlineLeft);
            count.fontSize = 22;
            count.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Place(count.rectTransform, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(534, -42), new Vector2(700, -4));

            int percent = Mathf.RoundToInt((Campaign.QuestPay - 1) * 100);
            var pay = SoulUi.Text(bar, $"보수 {(percent >= 0 ? "+" : "")}{percent}%", 30, percent >= 0 ? SoulUi.Accent : SoulUi.Bad, TextAlignmentOptions.MidlineRight);
            pay.fontStyle = FontStyles.Bold;
            pay.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Place(pay.rectTransform, new Vector2(1, 0), new Vector2(1, 1), new Vector2(-420, 0), new Vector2(-28, 0));

            SoulTooltip.Attach(bar, SoulIconSet.Ui("trophy"), $"평판 Lv.{level}", PayLines);
        }

        IEnumerable<SoulLine> PayLines()
        {
            yield return new SoulLine(SoulIconSet.Ui("trophy"), $"평판 Lv.{Campaign.FameLevel}  {SoulUi.Colored($"+{Mathf.RoundToInt(Campaign.FamePay * 100)}%", SoulUi.Accent)}");
            yield return new SoulLine(SoulIconSet.Ui("map"), $"게시판 Lv.{Campaign.BoardLevel}  {SoulUi.Colored($"+{Mathf.RoundToInt(Campaign.BoardPay * 100)}%", SoulUi.Accent)}");
            if (Campaign.Disgraced) yield return new SoulLine(null, SoulUi.Colored("전멸  −30%", SoulUi.Bad));
        }

        // ── a notice: picture and grade on the left; title, floor, reward on the right; progress and the button below ──

        void Card(Transform grid, SoulQuest quest, bool taken)
        {
            bool done = taken && quest.Done;
            var grade = GradeColors[Mathf.Clamp(quest.Grade, 1, 5) - 1];
            var border = done ? SoulUi.Good : quest.Urgent ? UrgentColor : SoulUi.PanelBorder;
            var card = SoulUi.Framed("Quest", grid, SoulKit.CardBg, border, done || quest.Urgent ? 3 : 2);

            // the target's picture, the grade stamped on its corner, the floor under it
            var holder = SoulUi.Rect("Picture", card);
            SoulUi.Place(holder, new Vector2(0, 1), new Vector2(0, 1), new Vector2(Pad, -Pad - Picture), new Vector2(Pad + Picture, -Pad));
            var monster = Campaign.QuestMonster(quest);
            var tile = monster != null ? SoulSheetKit.MonsterTile(holder, monster, Picture) : SoulKit.Tile(holder, SoulCampaign.KindIcon(quest.Kind), Picture, SoulUi.PanelBorder, pad: 24);
            SoulUi.Stretch(tile);
            var stamp = SoulUi.Panel("Grade", holder, grade, true);
            stamp.raycastTarget = false;
            SoulUi.Place(stamp.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(-6, -40), new Vector2(40, 6));
            var letter = SoulUi.Text(stamp.transform, quest.GradeName, 28, Color.white, TextAlignmentOptions.Center);
            letter.fontSize = 28;
            letter.fontStyle = FontStyles.Bold;
            SoulUi.Stretch(letter.rectTransform);
            var floor = SoulUi.Text(card, $"{quest.Floor}층", 22, SoulUi.SubText, TextAlignmentOptions.Center);
            floor.fontSize = 22;
            SoulUi.Place(floor.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(Pad, -Pad - Picture - 36), new Vector2(Pad + Picture, -Pad - Picture - 2));

            // title and the floor's name; 긴급 in the top-right corner
            float urgent = quest.Urgent ? UrgentTag(card, quest) + 26 : Pad;
            var title = SoulUi.Text(card, quest.Title, 26, Color.white, TextAlignmentOptions.MidlineLeft);
            title.fontSize = 26;
            title.fontStyle = FontStyles.Bold;
            SoulUi.FitLine(title, 20);
            // beside the 긴급 tag a long translated title takes two smaller lines instead of "…"
            title.textWrappingMode = TextWrappingModes.Normal;
            title.maxVisibleLines = 2;
            title.lineSpacing = -22;
            title.fontSizeMin = 14;
            title.overflowMode = TextOverflowModes.Ellipsis;
            SoulUi.Place(title.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(Right, -60), new Vector2(-urgent, -10));
            var place = SoulUi.Text(card, SoulFloorTheme.For(quest.Floor).Name, 21, SoulUi.SubText, TextAlignmentOptions.MidlineLeft);
            place.fontSize = 21;
            place.textWrappingMode = TextWrappingModes.NoWrap;
            place.overflowMode = TextOverflowModes.Ellipsis;
            SoulUi.Place(place.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(Right, -90), new Vector2(-Pad, -58));

            // reward: the coin and its gold, then the extra with its picture
            var reward = SoulUi.Row(card, 52, 10);
            SoulUi.Place(reward, new Vector2(0, 1), new Vector2(1, 1), new Vector2(Right, -156), new Vector2(-Pad, -100));
            SoulUi.Icon(reward, SoulIconSet.Ui("gold"), 36);
            var gold = SoulUi.Text(reward, $"{Campaign.QuestReward(quest)}", 30, SoulUi.Accent);
            gold.fontSize = 30;
            gold.fontStyle = FontStyles.Bold;
            gold.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Layout(gold.gameObject, -1, -1);
            string bonus = Campaign.BonusName(quest);
            if (bonus != null)
            {
                SoulUi.Layout(SoulUi.Rect("Gap", reward).gameObject, 8, 10);
                var extra = SoulUi.Framed("Extra", reward, SoulUi.Inset, quest.Bonus == SoulQuestBonus.Soul ? SoulUi.Soul : SoulUi.PanelBorder, 2);
                SoulUi.Layout(extra.gameObject, 52, 52);
                var picture = SoulUi.Icon(extra, Campaign.BonusIcon(quest), 42);
                picture.rectTransform.anchorMin = picture.rectTransform.anchorMax = new Vector2(.5f, .5f);
                picture.rectTransform.anchoredPosition = Vector2.zero;
                var name = SoulUi.Text(reward, bonus, 22, Color.white);
                name.fontSize = 22;
                // a long translated bonus ("Livre de compétence « … »") takes two smaller lines instead of "…"
                name.textWrappingMode = TextWrappingModes.Normal;
                name.maxVisibleLines = 2;
                name.lineSpacing = -20;
                name.fontSizeMax = 22;
                name.fontSizeMin = 13;
                name.enableAutoSizing = true;
                name.overflowMode = TextOverflowModes.Ellipsis;
                SoulUi.Layout(name.gameObject, 10, -1, 1);
            }

            // below: progress (taken) or the 평판 it brings (board), and the button
            var button = (RectTransform)null;
            if (!taken)
            {
                FameGain(card, quest);
                var accepted = quest;
                bool room = Campaign.Active.Count < Campaign.QuestSlots;
                button = (RectTransform)SoulKit.Action(card, "수락", SoulUi.TabActive, room, () => { Campaign.Accept(accepted); Refresh(); }, ButtonHeight).transform;
                if (Campaign.Board.Count > 0 && Campaign.Board[0] == quest) // (the first notice: the tutorial's)
                {
                    SoulTutorialTargets.Mark("board.accept.first", button);
                    SoulTutorialTargets.Mark("board.card.first", card);
                }
            }
            else
            {
                Progress(card, quest, done);
                var picked = quest;
                if (done) button = SoulTutorialTargets.Mark("board.claim." + quest.Kind, (RectTransform)SoulKit.Action(card, "보상 받기", SoulUi.Confirm, true, () => { Campaign.Claim(picked); Refresh(); }, ButtonHeight, SoulIconSet.Ui("gold")).transform);
                else if (quest.Kind != SoulQuestKind.Explore)
                    button = (RectTransform)SoulKit.Action(card, "포기", SoulUi.TabInactive, true,
                        () => Confirm("quest_abandon", $"'{picked.Title}' 의뢰를 포기할까요?", () => Campaign.Abandon(picked)), ButtonHeight).transform;
            }
            if (button != null)
            {
                float width = done ? 230 : 170;
                SoulUi.Place(button, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-Pad - width, Pad), new Vector2(-Pad, Pad + ButtonHeight));
            }
        }

        // returns how far it reaches in from the card's right edge (the title stops short of it)
        static float UrgentTag(RectTransform card, SoulQuest quest)
        {
            int left = SoulCampaign.Current != null ? SoulCampaign.Current.DaysLeft(quest) : 1;
            var tag = SoulUi.Panel("Urgent", card, new Color(0, 0, 0, .72f), true);
            tag.raycastTarget = false;
            string text = left <= 0 ? "긴급 · 오늘까지" : "긴급 · 내일까지";
            var label = SoulUi.Text(tag.transform, text, 18, UrgentColor, TextAlignmentOptions.Center);
            label.fontSize = 19;
            label.fontStyle = FontStyles.Bold;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Stretch(label.rectTransform);
            float width = SoulUi.PillWidth(label, text, 20, 160, 260);
            SoulUi.Place(tag.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-Pad - width, -Pad - 36), new Vector2(-Pad, -Pad));
            return Pad + width;
        }

        // What a notice on the board adds to the 평판 when it is claimed.
        static void FameGain(RectTransform card, SoulQuest quest)
        {
            var row = SoulUi.Row(card, 44, 6);
            SoulUi.Place(row, new Vector2(0, 0), new Vector2(1, 0), new Vector2(Pad + 4, Pad + 6), new Vector2(-Pad - 190, Pad + 50));
            SoulUi.Icon(row, SoulIconSet.Ui("trophy"), 30);
            var text = SoulUi.Text(row, $"평판 +{SoulCampaign.QuestFame(quest)}", 22, SoulUi.SubText);
            text.fontSize = 22;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Layout(text.gameObject, -1, -1);
        }

        // A taken notice: how far along it is (counted when a party comes home).
        static void Progress(RectTransform card, SoulQuest quest, bool done)
        {
            var count = SoulUi.Text(card, done ? "완료" : $"{quest.Progress}/{quest.Goal}", 22, done ? SoulUi.Good : Color.white, TextAlignmentOptions.BottomLeft);
            count.fontSize = 22;
            count.fontStyle = FontStyles.Bold;
            count.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Place(count.rectTransform, Vector2.zero, new Vector2(1, 0), new Vector2(Pad + 2, Pad + 22), new Vector2(-Pad - 250, Pad + 56));
            var bar = SoulUi.Bar(card, done ? SoulUi.Good : SoulUi.TabActive, 12);
            SoulUi.Place((RectTransform)bar.parent, Vector2.zero, new Vector2(1, 0), new Vector2(Pad, Pad + 4), new Vector2(-Pad - 250, Pad + 16));
            SoulUi.SetRatio(bar, quest.Progress / (float)Mathf.Max(1, quest.Goal));
        }
    }
}
