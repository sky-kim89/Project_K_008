using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SoulMercenaries
{
    // ── 훈련소: 훈련 슬롯, 대련장 ────────────────────────────────

    public sealed class SoulTrainingPopup : SoulBuildingPopup
    {
        protected override SoulBuildingKind Kind => SoulBuildingKind.Training;
        protected override string[] Tabs => new[] { "훈련", "대련장" };
        int selected, sparFloor = 1;
        SoulSparResult spar;

        protected override void BuildBody(RectTransform body, int tab)
        {
            if (tab == 1) { Sparring(body); return; }
            var (mainArea, sideArea) = SoulKit.Split(body, 780);
            var main = SoulKit.Scroll(mainArea);

            SoulKit.Section(main, "훈련 슬롯", $"{Campaign.Drills.Count}/{Campaign.TrainingSlots}");
            var slots = SoulKit.FitGrid(main, 340, 150, 12, Campaign.MaxLevelOf(Kind));
            var training = new List<string>(Campaign.Drills.Keys);
            for (int i = 0; i < Campaign.MaxLevelOf(Kind); i++)
            {
                if (i < training.Count) Slot(slots, training[i]);
                else if (i < Campaign.TrainingSlots) EmptySeat(slots, SoulIconSet.Ui("level"));
                else LockedSlot(slots, i + 1);
            }

            if (Campaign.Roster.Count == 0) return;
            selected = Mathf.Clamp(selected, 0, Campaign.Roster.Count - 1);
            var hero = Campaign.Roster[selected];

            SoulKit.Section(main, "용병");
            var cards = SoulKit.FitGrid(main, HeroCardWidth, HeroCardHeight, 10);
            for (int i = 0; i < Campaign.Roster.Count; i++)
            {
                int index = i;
                var who = Campaign.Roster[i];
                bool drilling = Campaign.IsTraining(who);
                bool unfit = who.Wounds > 0 || Campaign.InTreatment(who); // no drill while wounded (a paused one waits)
                var card = HeroCard(cards, who, i == selected, () => { selected = index; Refresh(); }, drilling ? "훈련" : null, SoulUi.Accent, unfit);
                if (drilling && !unfit) SoulAttackLoop.Attach(card, who);
            }

            // laid out like 서고 / 영혼 제단: who it is and the way to its sheet, the six main stats, the trainings done;
            // the button pinned under the scroll — 훈련, and once it is training the same button is 스킵
            var side = SoulKit.Side(sideArea, 52, out var foot);
            var title = HeroTitleLine(side, hero);
            if (Campaign.IsTraining(hero) && Campaign.DrillOf(hero) is { IsPaused: false }) SoulAttackLoop.Attach(title, hero);
            var more = SoulUi.Button(title, "자세히 보기", SoulUi.TabInactive, () => OpenSheet(hero), 20, SoulIconSet.Ui("expand"));
            SoulUi.Layout(more.gameObject, 190, 44);

            var mainStats = SoulKit.FitGrid(side, 220, 72, 8, 3);
            foreach (var stat in SoulSheetKit.MainStats) SoulSheetKit.StatTile(mainStats, hero, stat, Campaign.Rules);

            SoulKit.Section(side, "훈련", $"{hero.Trained}/{SoulCampaign.MaxTrainings}");
            var pips = SoulKit.FitGrid(side, 56, 24, 6, SoulCampaign.MaxTrainings);
            for (int i = 0; i < SoulCampaign.MaxTrainings; i++)
            {
                var color = i < hero.Trained ? SoulUi.Accent : i == hero.Trained && Campaign.IsTraining(hero) ? TrainBlue : SoulUi.SlotBg;
                SoulUi.Framed("Pip", pips, color, SoulUi.PanelBorder, 2);
            }

            if (Campaign.IsTraining(hero)) SkipButton(foot, hero, true);
            else TrainButton(foot, hero);
            foreach (Transform button in foot) SoulUi.Layout(button.gameObject, -1, 52, 1);
        }

        static readonly Color TrainBlue = new Color(.2f, .42f, .7f);

        // 훈련 3/10 · 1분 (coin) 250 — or why it cannot start (MAX, wounds, no free slot).
        void TrainButton(Transform parent, SoulMercenary hero)
        {
            string block = Campaign.TrainBlock(hero);
            int cost = Campaign.TrainingCost(hero);
            bool poor = block == "금화 부족";
            bool open = block == null;
            if (!open && !poor)
            {
                SoulKit.Action(parent, block, TrainBlue, false, null);
                return;
            }
            var train = PriceButton(parent, $"훈련 {hero.Trained + 1}/{SoulCampaign.MaxTrainings} · {Hours(Campaign.TrainingMinutes(hero))}", cost, !poor,
                open ? TrainBlue : SoulUi.TabInactive, () => { Campaign.Train(hero); Message = null; Refresh(); }, 22, out _, out _, out _);
            train.interactable = open;
        }

        // 스킵 · 0:42 (coin) 37 — the time left and its price follow the clock; a paused drill (wounds, away) shows why it waits.
        Button SkipButton(Transform parent, SoulMercenary hero, bool withTime, float size = 22)
        {
            var skip = PriceButton(parent, "스킵", Campaign.SkipCost(hero), true, TrainBlue,
                () => Confirm("skip_training", $"훈련을 바로 끝낼까요?\n<size=24><color=#{SoulUi.Hex(SoulUi.Accent)}>{hero.Name}</color> · {Campaign.SkipCost(hero)} 금화</size>",
                    () => Campaign.SkipTraining(hero)), size, out var label, out var coin, out var amount);
            SoulLiveText.Bind(label, () =>
            {
                var drill = Campaign.DrillOf(hero);
                if (drill == null) return "스킵";
                return drill.IsPaused ? Campaign.SkipBlock(hero) : withTime ? $"스킵 · {Remaining(drill.Left(Campaign.Clock))}" : "스킵";
            });
            SoulLiveText.Bind(amount, () =>
            {
                var drill = Campaign.DrillOf(hero);
                string block = Campaign.SkipBlock(hero);
                bool paused = drill == null || drill.IsPaused;
                skip.interactable = block == null;
                if (coin.gameObject.activeSelf == paused) coin.gameObject.SetActive(!paused);
                amount.color = block == "금화 부족" ? SoulUi.Bad : SoulUi.Accent;
                return paused ? "" : $"<b>{Campaign.SkipCost(hero):N0}</b>";
            });
            return skip;
        }

        // A slot in use: who is in it, the time left, and the gold that ends it now.
        void Slot(Transform parent, string id)
        {
            var hero = Campaign.FindHero(id);
            var drill = Campaign.Drills[id];
            if (hero == null) { EmptySeat(parent, SoulIconSet.Ui("level")); return; }
            var card = SoulUi.Framed("Slot", parent, SoulKit.CardBg, SoulUi.PanelBorder, 2);
            var face = SoulUi.Portrait(card, SoulPortraits.For(hero), 126, SoulIconSet.Ui("race"), 2.4f, .34f);
            face.anchorMin = face.anchorMax = face.pivot = new Vector2(0, .5f);
            face.anchoredPosition = new Vector2(12, 0);
            face.sizeDelta = new Vector2(126, 126);
            if (!drill.IsPaused) SoulAttackLoop.Attach(face, hero);
            var name = SoulUi.Text(card, $"<b>{hero.Name}</b>  <size=24><color=#{SoulUi.Hex(SoulUi.SubText)}>{hero.LevelText}</color></size>", 20, Color.white, TextAlignmentOptions.TopLeft);
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.overflowMode = TextOverflowModes.Ellipsis;
            SoulUi.Place(name.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(150, -44), new Vector2(-10, -10));
            var left = SoulUi.Text(card, "", 26, SoulUi.Accent, TextAlignmentOptions.MidlineLeft);
            left.fontStyle = FontStyles.Bold;
            SoulUi.Place(left.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(150, -86), new Vector2(-10, -46));
            SoulLiveText.Bind(left, () => Remaining(drill.Left(Campaign.Clock)));
            var skip = SkipButton(card, hero, false, 16);
            SoulUi.Place((RectTransform)skip.transform, Vector2.zero, new Vector2(1, 0), new Vector2(150, 10), new Vector2(-10, 54));
        }

        // A slot the training ground has not grown to yet.
        static void LockedSlot(Transform parent, int level)
        {
            var seat = EmptySeat(parent, SoulIconSet.Ui("lock"));
            var note = SoulUi.Text(seat, $"훈련소 Lv.{level}", 17, SoulUi.SubText, TextAlignmentOptions.Center);
            SoulUi.Place(note.rectTransform, Vector2.zero, new Vector2(1, 0), new Vector2(0, 10), new Vector2(0, 44));
        }

        // The first party at home (none: nobody to spar with); with the guild's 합동 대련, the first two together.
        List<SoulMercenary> SparParty
        {
            get
            {
                var list = new List<SoulMercenary>();
                int parties = Campaign.PerkLevel(SoulPerk.JointSparring) > 0 ? 2 : 1;
                foreach (var party in Campaign.Parties)
                {
                    if (parties == 0) break;
                    if (party.Members.Count == 0 || Campaign.IsAway(party)) continue;
                    list.AddRange(party.Members); parties--;
                }
                return list;
            }
        }

        // 대련장 (3단계): the party fights a chosen opponent on copies of itself — no wounds, no deaths, no pay.
        void Sparring(RectTransform body)
        {
            var (mainArea, sideArea) = SoulKit.Split(body, 720);
            var main = SoulKit.Scroll(mainArea);
            if (Campaign.Level(SoulBuildingKind.Training) < 3) { SoulKit.Section(main, "대련장", "훈련소 Lv.3"); return; }
            int maxFloor = 1;
            foreach (var hero in SparParty) maxFloor = Mathf.Max(maxFloor, hero.HighestFloorCleared + 1);
            maxFloor = Mathf.Min(maxFloor, Campaign.FinalFloor);
            sparFloor = Mathf.Clamp(sparFloor, 1, maxFloor);

            SoulKit.Section(main, "층");
            var floors = SoulKit.FitGrid(main, 64, 52, 8, Campaign.FinalFloor);
            for (int floor = 1; floor <= Campaign.FinalFloor; floor++)
            {
                int f = floor;
                var button = SoulUi.Button(floors, $"{f}층", f == sparFloor ? SoulUi.TabActive : SoulUi.TabInactive, () => { sparFloor = f; Refresh(); }, 18);
                button.interactable = f <= maxFloor;
            }

            // the floor's first pack, its elite, its guardian — drawn as they look in the dungeon
            SoulKit.Section(main, "상대");
            var party = SparParty;
            var opponents = SoulKit.FitGrid(main, 260, 300, 16, System.Enum.GetValues(typeof(SoulSparOpponent)).Length);
            foreach (SoulSparOpponent kind in System.Enum.GetValues(typeof(SoulSparOpponent)))
                OpponentCard(opponents, kind, party.Count > 0);

            // who fights: the first party at home (two with 합동 대련)
            SoulKit.Section(main, "출전", $"{party.Count}");
            var cards = SoulKit.FitGrid(main, HeroCardWidth, HeroCardHeight, 10);
            foreach (var who in party) { var one = who; HeroCard(cards, who, false, () => OpenSheet(one)); }

            var side = SoulKit.Side(sideArea);
            if (spar == null) { SoulKit.Section(side, "결과"); return; }
            SoulKit.Section(side, spar.Won ? "승리" : spar.Seconds >= SoulSparring.MaxSeconds ? "시간 초과" : "패배", $"{spar.Opponent} · {spar.Seconds:0.0}초");
            var members = SoulMeterView.Any(spar.Lines.ConvertAll(l => l.Meter))
                ? spar.Lines.ConvertAll(l =>
                {
                    var who = Campaign.Roster.Find(h => h.Name == l.Name);
                    return new SoulMeterView.Member { Name = l.Name, Face = who != null ? SoulPortraits.For(who) : null, Hero = who, Meter = l.Meter };
                })
                : null;
            var meter = members != null ? new SoulMeterView(members) : null;
            meter?.Tabs(side);
            for (int i = 0; i < spar.Lines.Count; i++) ResultRow(side, spar.Lines[i], members?[i], meter);
        }

        // One opponent: its picture (a pack shows its kinds side by side), its name, 대련.
        void OpponentCard(Transform parent, SoulSparOpponent kind, bool ready)
        {
            var card = SoulUi.Framed("Opponent", parent, SoulKit.CardBg, kind == SoulSparOpponent.Boss ? SoulUi.Soul : kind == SoulSparOpponent.Elite ? SoulUi.Bad : SoulUi.PanelBorder, 2);
            var kinds = new List<SoulMonsterData>();
            foreach (var monster in SoulSparring.Opponents(Campaign.Data.Dungeon, kind, sparFloor))
                if (monster != null && !kinds.Contains(monster) && kinds.Count < 3) kinds.Add(monster);
            var stage = SoulUi.Rect("Pictures", card);
            SoulUi.Place(stage, new Vector2(0, 1), Vector2.one, new Vector2(12, -180), new Vector2(-12, -12));
            float size = kinds.Count <= 1 ? 160 : kinds.Count == 2 ? 120 : 96;
            for (int i = 0; i < kinds.Count; i++)
            {
                var box = SoulUi.Rect("Picture", stage);
                float x = (i - (kinds.Count - 1) / 2f) * (size + 8);
                SoulUi.Place(box, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(x - size / 2, 0), new Vector2(x + size / 2, size));
                SoulKit.MonsterPicture(box, kinds[i], size);
                var one = kinds[i];
                SoulTooltip.Attach(box, one.Portrait, one.Name, () => new List<SoulLine>());
            }
            var name = SoulUi.Text(card, SoulSparring.OpponentName(Campaign.Data.Dungeon, kind, sparFloor), 22, Color.white, TextAlignmentOptions.Center);
            name.fontStyle = FontStyles.Bold;
            name.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.FitLine(name, 20);
            SoulUi.Place(name.rectTransform, Vector2.zero, new Vector2(1, 0), new Vector2(8, 72), new Vector2(-8, 112));
            var opponent = kind;
            var start = SoulUi.Button(card, "대련", TrainBlue,
                () => { spar = SoulSparring.Run(Campaign, SparParty, opponent, sparFloor, System.Environment.TickCount & int.MaxValue); Refresh(); }, 20, SoulIconSet.Ui("kills"));
            start.interactable = ready;
            SoulUi.Place((RectTransform)start.transform, Vector2.zero, new Vector2(1, 0), new Vector2(14, 12), new Vector2(-14, 64));
        }

        // One mercenary's fight: portrait, damage taken, evasion and guard counts, what it used most; under it its
        // share of the picked 딜 / 힐 / 탱 (SoulMeterView); a click opens what it came from right under it.
        void ResultRow(Transform side, SoulSparLine line, SoulMeterView.Member member, SoulMeterView meter)
        {
            var who = Campaign.Roster.Find(h => h.Name == line.Name);
            var box = SoulUi.Panel("Result", side, line.Downed > 0 ? new Color(.2f, .08f, .1f) : SoulKit.CardBg, true).rectTransform;
            SoulUi.Vertical(box.gameObject, 6, 8);
            var row = SoulUi.Rect("Head", box);
            SoulUi.Layout(row.gameObject, -1, 104);
            var face = SoulUi.Portrait(row, who != null ? SoulPortraits.For(who) : null, 84, SoulIconSet.Ui("race"), 2.6f, .38f);
            face.anchorMin = face.anchorMax = new Vector2(0, .5f);
            face.anchoredPosition = new Vector2(44, 0);
            var name = SoulUi.Text(row, line.Name, 18, Color.white, TextAlignmentOptions.TopLeft);
            name.fontStyle = FontStyles.Bold;
            SoulUi.Place(name.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(108, -34), new Vector2(0, 0));
            var taken = SoulUi.Text(row, $"받은 피해 {line.Taken:N0}", 15, SoulUi.SubText, TextAlignmentOptions.TopLeft);
            SoulUi.Place(taken.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(108, -68), new Vector2(0, -36));
            var counts = SoulUi.Text(row, $"회피 {line.Evasions} · 막기 {line.Guards}", 15, SoulUi.SubText, TextAlignmentOptions.TopLeft);
            SoulUi.Place(counts.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(108, -102), new Vector2(0, -70));
            if (member != null)
            {
                var share = SoulUi.Rect("Share", box);
                SoulUi.Layout(share.gameObject, -1, 44);
                SoulUi.Horizontal(share.gameObject, 0);
                meter.Bar(share, member);
                meter.Detail(box, member);
                box.GetComponent<Image>().raycastTarget = true;
                SoulUi.Clickable(box.gameObject).onClick.AddListener(() => meter.Pick(member));
            }
            // most used moves as icons, on their own line under the name (they used to spill over the bar)
            var used = new List<KeyValuePair<string, int>>(line.Used);
            used.Sort((a, b) => b.Value.CompareTo(a.Value));
            if (used.Count == 0) return;
            var grid = SoulUi.Row(box, 80, 6);
            grid.SetSiblingIndex(1);
            for (int i = 0; i < Mathf.Min(7, used.Count); i++)
            {
                string key = used[i].Key;
                Sprite icon = SoulIconSet.Ui("skill");
                var skill = who?.AllActiveSkills().Find(s => s.SkillName == key);
                if (skill != null && skill.Icon != null) icon = skill.Icon;
                var tile = SoulKit.Tile(grid, icon, 80, SoulUi.PanelBorder, $"{used[i].Value}", pad: 4);
                SoulTooltip.Attach(tile, icon, key, () => new List<SoulLine> { new SoulLine(null, $"{used.Find(u => u.Key == key).Value}회 사용") });
            }
        }

        // A drill's length in real time (one village minute is one real second, SoulClock): 1분, 1분 30초, 45초.
        static string Hours(float minutes)
        {
            int total = Mathf.CeilToInt(minutes / SoulClock.MinutesPerSecond);
            int whole = total / 60, rest = total % 60;
            return whole == 0 ? $"{rest}초" : rest == 0 ? $"{whole}분" : $"{whole}분 {rest}초";
        }

        // Game minutes left, in real time as m:ss.
        static string Remaining(float minutes)
        {
            int left = Mathf.CeilToInt(minutes / SoulClock.MinutesPerSecond);
            return $"{left / 60}:{left % 60:00}";
        }
    }
}
