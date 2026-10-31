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
            var (mainArea, sideArea) = SoulKit.Split(body, SummaryWidth);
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
            var cards = SoulKit.FitGrid(main, 200, 256, 12);
            for (int i = 0; i < Campaign.Roster.Count; i++)
            {
                int index = i;
                var who = Campaign.Roster[i];
                bool drilling = Campaign.IsTraining(who);
                bool unfit = who.Wounds > 0 || Campaign.InTreatment(who); // no drill while wounded (a paused one waits)
                var card = HeroCard(cards, who, i == selected, () => { selected = index; Refresh(); }, drilling ? "훈련" : null, SoulUi.Accent, unfit);
                if (drilling && !unfit) SoulAttackLoop.Attach(card, who);
            }

            var side = SoulKit.Side(sideArea);
            var header = HeroSummary(side, hero, row =>
            {
                string block = Campaign.TrainBlock(hero);
                var train = SoulUi.Button(row, block ?? $"훈련 +{hero.Trained + 1} · {Remaining(Campaign.TrainingMinutes(hero))} · {Campaign.TrainingCost(hero)} 금화", block == null ? new Color(.2f, .42f, .7f) : SoulUi.TabInactive,
                    () => { Campaign.Train(hero); Message = null; }, 20);
                train.interactable = block == null;
            }, () => OpenSheet(hero));
            if (Campaign.IsTraining(hero)) SoulAttackLoop.Attach(header, hero);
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
            var skip = SoulUi.Button(card, "스킵", new Color(.2f, .42f, .7f), () => Confirm("skip_training", $"훈련을 바로 끝낼까요?\n<size=24><color=#{SoulUi.Hex(SoulUi.Accent)}>{hero.Name}</color> · {Campaign.SkipCost(hero)} 금화</size>", () => Campaign.SkipTraining(hero)), 16);
            SoulUi.Place((RectTransform)skip.transform, Vector2.zero, new Vector2(1, 0), new Vector2(150, 10), new Vector2(-10, 54));
            var price = skip.GetComponentInChildren<TMP_Text>();
            price.textWrappingMode = TextWrappingModes.NoWrap;
            SoulLiveText.Bind(price, () =>
            {
                string block = Campaign.SkipBlock(hero);
                skip.interactable = block == null;
                return drill.IsPaused ? block : $"스킵 {Campaign.SkipCost(hero)} 금화";
            });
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
            maxFloor = Mathf.Min(maxFloor, SoulDungeonSession.FinalFloor);
            sparFloor = Mathf.Clamp(sparFloor, 1, maxFloor);

            SoulKit.Section(main, "층", $"적 ×{SoulDungeonSession.MonsterPower(sparFloor):0.#}");
            var floors = SoulKit.Grid(main, new Vector2(64, 52), 8);
            for (int floor = 1; floor <= maxFloor; floor++)
            {
                int f = floor;
                var button = SoulUi.Button(floors, $"{f}층", f == sparFloor ? SoulUi.TabActive : SoulUi.TabInactive, () => { sparFloor = f; Refresh(); }, 18);
            }
            SoulKit.Section(main, "상대");
            var opponents = SoulKit.Grid(main, new Vector2(260, 180), 16);
            foreach (SoulSparOpponent kind in System.Enum.GetValues(typeof(SoulSparOpponent)))
            {
                var opponent = kind;
                var card = SoulUi.Framed("Opponent", opponents, SoulKit.CardBg, kind == SoulSparOpponent.Boss ? SoulUi.Soul : kind == SoulSparOpponent.Elite ? SoulUi.Bad : SoulUi.PanelBorder, 2);
                var icon = SoulUi.Icon(card, SoulIconSet.Ui(kind == SoulSparOpponent.Boss ? "vault" : kind == SoulSparOpponent.Elite ? "kills" : "party"), 64);
                icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(.5f, 1);
                icon.rectTransform.anchoredPosition = new Vector2(0, -48);
                var name = SoulUi.Text(card, SoulSparring.OpponentName(Campaign.Data.Dungeon, kind, sparFloor), 22, Color.white, TextAlignmentOptions.Center);
                name.fontStyle = FontStyles.Bold;
                SoulUi.Place(name.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 58), new Vector2(0, 92));
                var start = SoulUi.Button(card, "대련", new Color(.2f, .42f, .7f),
                    () => spar = SoulSparring.Run(Campaign, SparParty, opponent, sparFloor, System.Environment.TickCount & int.MaxValue), 18, SoulIconSet.Ui("kills"));
                start.interactable = SparParty.Count > 0;
                SoulUi.Place((RectTransform)start.transform, Vector2.zero, new Vector2(1, 0), new Vector2(14, 10), new Vector2(-14, 50));
            }

            var side = SoulKit.Side(sideArea);
            if (spar == null) { SoulKit.Section(side, "결과"); return; }
            SoulKit.Section(side, spar.Won ? "승리" : spar.Seconds >= SoulSparring.MaxSeconds ? "시간 초과" : "패배", $"{spar.Opponent} · {spar.Seconds:0.0}초");
            float most = 1;
            foreach (var line in spar.Lines) most = Mathf.Max(most, Mathf.Max(line.Dealt, Mathf.Max(line.Taken, line.Meter.Total(SoulMeterKind.Heal))));
            foreach (var line in spar.Lines) ResultRow(side, line, most);
            if (!SoulMeterView.Any(spar.Lines.ConvertAll(l => l.Meter))) return;
            SoulKit.Section(side, "전투 통계");
            SoulMeterView.Show(side, spar.Lines.ConvertAll(l =>
            {
                var who = Campaign.Roster.Find(h => h.Name == l.Name);
                return new SoulMeterView.Member { Name = l.Name, Face = who != null ? SoulPortraits.For(who) : null, Hero = who, Meter = l.Meter };
            }));
        }

        // One mercenary's fight: portrait, dealt / taken / healed as bars, evasion and guard counts, what it used most.
        void ResultRow(Transform side, SoulSparLine line, float most)
        {
            var who = Campaign.Roster.Find(h => h.Name == line.Name);
            var row = SoulUi.Panel("Result", side, line.Downed > 0 ? new Color(.2f, .08f, .1f) : SoulKit.CardBg, true).rectTransform;
            SoulUi.Layout(row.gameObject, -1, 104);
            var face = SoulUi.Portrait(row, who != null ? SoulPortraits.For(who) : null, 84, SoulIconSet.Ui("race"));
            face.anchorMin = face.anchorMax = new Vector2(0, .5f);
            face.anchoredPosition = new Vector2(52, 0);
            var name = SoulUi.Text(row, line.Name, 18, Color.white, TextAlignmentOptions.TopLeft);
            name.fontStyle = FontStyles.Bold;
            SoulUi.Place(name.rectTransform, new Vector2(0, 1), new Vector2(.4f, 1), new Vector2(104, -30), new Vector2(0, -6));
            float healed = line.Meter.Total(SoulMeterKind.Heal);
            BarLine(row, SoulIconSet.Stat(StatType.Attack), line.Dealt / most, SoulUi.Accent, $"{line.Dealt:0}", -36);
            BarLine(row, SoulIconSet.Stat(StatType.MaxHp), line.Taken / most, SoulUi.HpColor, $"{line.Taken:0}", -55);
            BarLine(row, SoulIconSet.Stat(StatType.HpRegen), healed / most, SoulUi.Good, $"{healed:0}", -74);
            var counts = SoulUi.Text(row, $"회피 {line.Evasions} · 막기 {line.Guards}", 15, SoulUi.SubText, TextAlignmentOptions.TopLeft);
            SoulUi.Place(counts.rectTransform, new Vector2(0, 1), new Vector2(.6f, 1), new Vector2(104, -102), new Vector2(0, -84));
            // most used moves as icons
            var used = new List<KeyValuePair<string, int>>(line.Used);
            used.Sort((a, b) => b.Value.CompareTo(a.Value));
            var moves = SoulUi.Rect("Moves", row);
            SoulUi.Place(moves, new Vector2(.62f, 0), Vector2.one, new Vector2(0, 8), new Vector2(-8, -8));
            var grid = SoulKit.Grid(moves, new Vector2(40, 40), 4);
            SoulUi.Stretch(grid);
            for (int i = 0; i < Mathf.Min(6, used.Count); i++)
            {
                string key = used[i].Key;
                Sprite icon = SoulIconSet.Ui("skill");
                var skill = who?.AllActiveSkills().Find(s => s.SkillName == key);
                if (skill != null && skill.Icon != null) icon = skill.Icon;
                var tile = SoulKit.Tile(grid, icon, 40, SoulUi.PanelBorder, $"{used[i].Value}", pad: 2);
                SoulTooltip.Attach(tile, icon, key, () => new List<SoulLine> { new SoulLine(null, $"{used.Find(u => u.Key == key).Value}회 사용") });
            }
        }

        static void BarLine(RectTransform row, Sprite icon, float ratio, Color color, string value, float y)
        {
            var image = SoulUi.Icon(row, icon, 20);
            image.rectTransform.anchorMin = image.rectTransform.anchorMax = new Vector2(0, 1);
            image.rectTransform.anchoredPosition = new Vector2(116, y);
            var fill = SoulUi.Bar(row, color, 10);
            var back = (RectTransform)fill.parent;
            SoulUi.Place(back, new Vector2(0, 1), new Vector2(.5f, 1), new Vector2(132, y - 5), new Vector2(0, y + 5));
            SoulUi.SetRatio(fill, Mathf.Clamp01(ratio));
            var text = SoulUi.Text(row, value, 15, Color.white, TextAlignmentOptions.MidlineLeft);
            SoulUi.Place(text.rectTransform, new Vector2(.5f, 1), new Vector2(.62f, 1), new Vector2(6, y - 10), new Vector2(0, y + 10));
        }

        // Game minutes left as h:mm.
        static string Remaining(float minutes)
        {
            int left = Mathf.CeilToInt(minutes);
            return $"{left / 60}:{left % 60:00}";
        }
    }
}
