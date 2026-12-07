using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace SoulMercenaries
{
    // 파티 설정 (PopupType.SoulParty), opened from the guild and the dispatch: where a party goes and how it looks after
    // itself down there — how careful it is, when it drinks and camps (SoulPartyOrders) — as three cards of rules, and
    // under them each
    // member's 행동 방침: the members down the left (a card picks one), its 전투 스타일 beside them (StyleBoard, the
    // same cards as its style window). The aim waits until the party is home; the orders and styles reach a party down
    // there at once. A section's tooltip says what its line does.
    public sealed class SoulPartyPopup : SoulBuildingPopup
    {
        protected override SoulBuildingKind Kind => SoulBuildingKind.Guild; // unused: a window has no building
        protected override bool Windowed => true;

        const float RulesHeight = 410, MembersWidth = 300, MemberHeight = 104, Face = 84, ChoiceHeight = 64;
        static readonly float[] PotionSteps = { .2f, .3f, .4f, .5f, .6f };
        static readonly int[] WoundSteps = { 1, 2, 3 };

        SoulParty party;
        int member; // whose 행동 방침 is shown

        public static void Open(SoulParty party)
        {
            if (PopupManager.Instance == null || SoulCampaign.Current == null || party == null) return;
            PopupManager.Instance.Open<SoulPartyPopup>(PopupType.SoulParty)?.Bind(party);
        }

        void Bind(SoulParty chosen)
        {
            party = chosen;
            member = 0;
            Message = null;
            Restart();
        }

        protected override void BuildBody(RectTransform body, int tab)
        {
            if (party == null || !Campaign.Parties.Contains(party)) { if (IsOpen) Close(); return; }
            Heading(body);
            float top = HeadingHeight, each = (body.rect.width - CardGap * 2) / 3;
            var aim = RuleCard(body, 0, each, top);
            var health = RuleCard(body, each + CardGap, each, top);
            var rest = RuleCard(body, (each + CardGap) * 2, each, top);

            bool home = !Campaign.IsAway(party);
            Choices(aim, "목표 층", new[] { "여기까지 내려가고, 더 깊이는 가지 않습니다." }, Floors(), party.TargetFloor,
                floor => $"{floor}층", floor => Campaign.SetTarget(party, floor, party.TargetMode), home);
            Choices(aim, "목표 층 도달 후", new[] { "사냥: 몬스터를 찾아 싸웁니다.", "탐험: 보스·상자·숨겨진 방을 찾습니다." }, new[] { SoulExploreMode.Hunt, SoulExploreMode.Farm }, party.TargetMode,
                SoulParty.ModeName, mode => Campaign.SetTarget(party, party.TargetFloor, mode), home);
            var orders = party.Orders;
            Choices(aim, "탐색 전략", new[]
                {
                    "신중: 위기를 일찍 판단하고, 다치지 않았어도 불리한 싸움에서 물러납니다. 부상 하나 덜 쌓여도 돌아오고, 동료가 쓰러지면 탐험을 끝냅니다.",
                    "균형: 기본 판단입니다.",
                    "과감: 위기를 늦게 판단하고 불리한 싸움도 더 버팁니다.",
                }, new[] { SoulPartyStrategy.Careful, SoulPartyStrategy.Balanced, SoulPartyStrategy.Bold }, orders.Strategy,
                SoulPartyOrders.StrategyName, value => Order(o => o.Strategy = value));

            Choices(health, "회복 포션 사용 · HP", new[] { "HP가 이 아래로 떨어지면 마십니다. 상급 회복 포션은 5% 더 아래에서 마십니다." }, PotionSteps, orders.PotionHealth, Percent, value => Order(o => o.PotionHealth = value));
            Choices(health, "포션으로 부상 치료", new[] { "전투 밖에서 깊은 부상을 치료하려고 회복 포션을 마십니다." }, new[] { true, false }, orders.PotionForWounds,
                on => on ? "사용" : "안 함", value => Order(o => o.PotionForWounds = value));
            Choices(rest, "야영 기준 · 피로", new[] { "누군가 이 상태가 되면 안전한 곳에서 야영 도구를 씁니다." }, SoulPartyOrders.CampLines, orders.CampFatigue, SoulFatigue.Name, value => Order(o => o.CampFatigue = value),
                tip: FatigueTip);
            Choices(rest, "야영 기준 · 부상", new[] { "누군가 이만큼 다치면 안전한 곳에서 야영 도구를 씁니다." }, WoundSteps, orders.CampWounds, value => $"부상 {value}", value => Order(o => o.CampWounds = value));

            Conduct(body, top + RulesHeight + CardGap);
        }

        // A card of rules at a fixed height, so the three line up.
        static RectTransform RuleCard(RectTransform body, float left, float width, float top)
        {
            var card = Card(body);
            SoulUi.Place(card, new Vector2(0, 1), new Vector2(0, 1), new Vector2(left, -top - RulesHeight), new Vector2(left + width, -top));
            return card;
        }

        // 행동 방침: the members as cards down the left (one picked), the picked one's style axes beside them.
        void Conduct(RectTransform body, float top)
        {
            var members = party.Members;
            if (members.Count == 0) return;
            member = Mathf.Clamp(member, 0, members.Count - 1);
            var title = SoulUi.Rect("Conduct", body);
            SoulUi.Place(title, new Vector2(0, 1), Vector2.one, new Vector2(4, -top - 52), new Vector2(0, -top));
            SoulUi.Vertical(title.gameObject, 0);
            SoulKit.Section(title, "행동 방침");
            top += 52;

            var list = ScrollColumn(body, 0, MembersWidth, top);
            for (int i = 0; i < members.Count; i++)
            {
                int index = i;
                MemberCard(list, members[i], i == member, () => { member = index; Refresh(); });
            }

            var hero = members[member];
            StyleBoard(body, MembersWidth + CardGap, top, hero, Campaign.InCompany(hero));
        }

        // A member to pick: face (wounds and 컨디션 at its foot), name, job and level; the picked one framed blue.
        void MemberCard(Transform parent, SoulMercenary hero, bool picked, UnityEngine.Events.UnityAction pick)
        {
            var card = SoulUi.Framed("Member", parent, picked ? SoulUi.SelectedBg : SoulUi.SlotBg, picked ? SoulUi.TabActive : SoulUi.PanelBorder, picked ? 3 : 2);
            SoulUi.Layout(card.gameObject, -1, MemberHeight);
            var face = SoulUi.Portrait(card, SoulPortraits.For(hero), Face, SoulIconSet.Ui("race"), 2.4f, .34f);
            SoulUi.Place(face, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(10, -Face / 2), new Vector2(10 + Face, Face / 2));
            HeroVitals(face, hero);
            SoulKit.JobBadge(face, hero, 28);
            var name = SoulUi.Name(card, $"<b>{hero.Name}</b>", Color.white, TextAlignmentOptions.BottomLeft);
            SoulUi.Place(name.rectTransform, new Vector2(0, .5f), Vector2.one, new Vector2(Face + 22, 0), new Vector2(-10, -10));
            var about = SoulUi.Text(card, $"{hero.Job} · {hero.LevelText}", 24, SoulUi.SubText, TextAlignmentOptions.TopLeft);
            about.fontSize = 24;
            SoulUi.FitLine(about, 20);
            SoulUi.Place(about.rectTransform, Vector2.zero, new Vector2(1, .5f), new Vector2(Face + 22, 10), new Vector2(-10, -4));
            if (picked) return;
            card.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;
            SoulUi.Clickable(card.gameObject).onClick.AddListener(pick);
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
            var floors = new int[SoulCampaign.Current?.FinalFloor ?? SoulDungeonSession.BaseFloors];
            for (int i = 0; i < floors.Length; i++) floors[i] = i + 1;
            return floors;
        }

        static string Percent(float share) => $"{share * 100:0}%";

        void Order(System.Action<SoulPartyOrders> change) => Campaign.ChangeOrders(party, change);

        // The party's name and strength on one line (the close button keeps the right end).
        void Heading(RectTransform body)
        {
            HeadingHeight = 96;
            var name = SoulUi.Text(body, $"<b>{party.Name} 설정</b>   <size=26>{SoulUi.Colored($"전투력 {party.Power}", SoulUi.SubText)}</size>", 34, SoulUi.Accent, TextAlignmentOptions.MidlineLeft);
            name.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Place(name.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(8, -80), new Vector2(-120, 0));
        }

        // A line of choices under its title, all on one line (`allowed`: the ones on offer, the others stay in the line,
        // closed).
        void Choices<T>(Transform column, string title, string[] help, IList<T> values, T chosen, System.Func<T, string> label, System.Action<T> pick, bool open = true, System.Func<T, bool> allowed = null,
            System.Func<T, (string title, SoulLine[] lines)> tip = null)
        {
            var head = SoulKit.Section(column, title);
            SoulTooltip.Attach(head, SoulIconSet.Ui("party"), title, () => System.Array.ConvertAll(help, line => new SoulLine(null, line)));
            var grid = SoulKit.FitGrid(column, 60, ChoiceHeight, 8, values.Count);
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
