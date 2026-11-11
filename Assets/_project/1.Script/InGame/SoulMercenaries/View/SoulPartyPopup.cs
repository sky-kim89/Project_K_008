using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace SoulMercenaries
{
    // 파티 설정 (PopupType.SoulParty), opened from the guild and the dispatch: where a party goes and how it looks after
    // itself down there — when it drinks and camps (SoulPartyOrders). The aim waits until
    // the party is home; the orders reach a party down there at once. A section's tooltip says what its line does.
    public sealed class SoulPartyPopup : SoulBuildingPopup
    {
        protected override SoulBuildingKind Kind => SoulBuildingKind.Guild; // unused: a window has no building
        protected override bool Windowed => true;

        const float ColumnGap = 24, Face = 96;
        static readonly float[] PotionSteps = { .2f, .3f, .4f, .5f, .6f };
        static readonly int[] WoundSteps = { 1, 2, 3 };

        SoulParty party;

        public static void Open(SoulParty party)
        {
            if (PopupManager.Instance == null || SoulCampaign.Current == null || party == null) return;
            PopupManager.Instance.Open<SoulPartyPopup>(PopupType.SoulParty)?.Bind(party);
        }

        void Bind(SoulParty chosen)
        {
            party = chosen;
            Message = null;
            Restart();
        }

        protected override void BuildBody(RectTransform body, int tab)
        {
            if (party == null || !Campaign.Parties.Contains(party)) { if (IsOpen) Close(); return; }
            Heading(body);
            float each = (body.rect.width - ColumnGap * 2) / 3;
            var aim = HeroColumn(body, 0, each);
            var health = HeroColumn(body, each + ColumnGap, each);
            var rest = HeroColumn(body, (each + ColumnGap) * 2, 0);

            bool home = !Campaign.IsAway(party);
            Choices(aim, "목표 층", new[] { "여기까지 내려가고, 더 깊이는 가지 않습니다." }, Floors(), party.TargetFloor,
                floor => $"{floor}층", floor => Campaign.SetTarget(party, floor, party.TargetMode), home, 4);
            Choices(aim, "목표 층 도달 후", new[] { "사냥: 몬스터를 찾아 싸웁니다.", "탐험: 보스·상자·숨겨진 방을 찾습니다." }, new[] { SoulExploreMode.Hunt, SoulExploreMode.Farm }, party.TargetMode,
                SoulParty.ModeName, mode => Campaign.SetTarget(party, party.TargetFloor, mode), home);

            var orders = party.Orders;
            Choices(health, "회복 포션 사용", new[] { "HP가 이 아래로 떨어지면 마십니다. 상급 회복 포션은 5% 더 아래에서 마십니다." }, PotionSteps, orders.PotionHealth, Percent, value => Order(o => o.PotionHealth = value));
            Choices(health, "포션으로 부상 치료", new[] { "전투 밖에서 깊은 부상을 치료하려고 회복 포션을 마십니다." }, new[] { true, false }, orders.PotionForWounds,
                on => on ? "사용" : "안 함", value => Order(o => o.PotionForWounds = value));

            Choices(rest, "야영 기준 · 피로", new[] { "누군가 이 상태가 되면 안전한 곳에서 야영 도구를 씁니다." }, SoulPartyOrders.CampLines, orders.CampFatigue, SoulFatigue.Name, value => Order(o => o.CampFatigue = value),
                tip: FatigueTip);
            Choices(rest, "야영 기준 · 부상", new[] { "누군가 이만큼 다치면 안전한 곳에서 야영 도구를 씁니다." }, WoundSteps, orders.CampWounds, value => $"부상 {value}", value => Order(o => o.CampWounds = value));
        }

        // A fatigue tier's button: from what fatigue it starts, and what it does to a mercenary.
        static (string title, SoulLine[] lines) FatigueTip(float line)
        {
            int tier = SoulFatigue.Tier(line);
            var effects = SoulFatigue.Effect(tier).Split(new[] { " · " }, System.StringSplitOptions.None);
            var lines = new SoulLine[effects.Length + 1];
            lines[0] = SoulLine.Title("디버프");
            for (int i = 0; i < effects.Length; i++) lines[i + 1] = new SoulLine(null, SoulUi.Colored(effects[i], SoulUi.Bad));
            return ($"{SoulFatigue.Name(line)} · 피로 {line:0} 이상", lines);
        }

        static int[] Floors()
        {
            var floors = new int[SoulDungeonSession.FinalFloor];
            for (int i = 0; i < floors.Length; i++) floors[i] = i + 1;
            return floors;
        }

        static string Percent(float share) => $"HP {share * 100:0}%";

        void Order(System.Action<SoulPartyOrders> change) => Campaign.ChangeOrders(party, change);

        // The party's name and strength, its faces (the close button keeps the right end).
        void Heading(RectTransform body)
        {
            HeadingHeight = Face + 16;
            var row = SoulUi.Rect("Heading", body);
            SoulUi.Place(row, new Vector2(0, 1), Vector2.one, new Vector2(0, -HeadingHeight), new Vector2(-190, 0));
            var name = SoulUi.Text(row, $"<b>{party.Name} 설정</b>\n<size=24>{SoulUi.Colored($"전투력 {party.Power}", SoulUi.SubText)}</size>", 34, SoulUi.Accent, TextAlignmentOptions.MidlineLeft);
            SoulUi.Place(name.rectTransform, Vector2.zero, new Vector2(0, 1), new Vector2(8, 0), new Vector2(330, 0));
            var faces = SoulUi.Rect("Faces", row);
            SoulUi.Place(faces, Vector2.zero, Vector2.one, new Vector2(340, 8), Vector2.zero);
            SoulUi.Horizontal(faces.gameObject, 10).childAlignment = TextAnchor.MiddleLeft;
            foreach (var hero in party.Members)
            {
                var slot = SoulUi.Rect("Member", faces);
                SoulUi.Layout(slot.gameObject, Face, Face);
                var face = SoulUi.Portrait(slot, SoulPortraits.For(hero), Face, SoulIconSet.Ui("race"), 2.4f, .34f);
                SoulUi.Stretch(face);
                HeroVitals(face, hero);
                SoulKit.JobBadge(face, hero, 30, Vector2.one);
            }
        }

        // A line of choices under its title, as many to the line as they are (`columns`: at most that many; `allowed`: the
        // ones on offer, the others stay in the line, closed).
        void Choices<T>(Transform column, string title, string[] help, IList<T> values, T chosen, System.Func<T, string> label, System.Action<T> pick, bool open = true, int columns = 0, System.Func<T, bool> allowed = null,
            System.Func<T, (string title, SoulLine[] lines)> tip = null)
        {
            var head = SoulKit.Section(column, title);
            SoulTooltip.Attach(head, SoulIconSet.Ui("party"), title, () => System.Array.ConvertAll(help, line => new SoulLine(null, line)));
            var grid = SoulKit.FitGrid(column, 96, 64, 8, columns > 0 ? columns : values.Count);
            foreach (var value in values)
            {
                bool now = EqualityComparer<T>.Default.Equals(value, chosen);
                var button = SoulUi.Button(grid, label(value), now ? SoulUi.TabActive : SoulUi.TabInactive, () => pick(value), 20);
                button.interactable = open && !now && (allowed == null || allowed(value));
                if (now) { var colors = button.colors; colors.disabledColor = open ? Color.white : colors.disabledColor; button.colors = colors; }
                if (tip != null) { var (name, lines) = tip(value); SoulTooltip.Attach(button, SoulIconSet.Status(SoulStatus.Weaken), name, () => lines); }
            }
        }
    }
}
