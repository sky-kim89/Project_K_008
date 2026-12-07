using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SoulMercenaries
{
    // The portal's dispatch (출정). Left: every party as a card, two to a line — a click looks at one, its 출정 button sends it down at
    // once; one already down shows how it goes (SoulTripCard) with 관전 and 탈출. Right: the provisions (준비물) of the
    // one looked at, a line a kind: what is given leaves the store at once, and whatever the party brings back up goes
    // back on the shelf. 전체 출정 sends every party that can go. The boss portal: the parties picked (선택) go in together (도전).
    public sealed class SoulDispatchPanel
    {
        const float SideWidth = 540, HeaderHeight = 104, FooterHeight = 120;
        const float CardHeight = 290, SeatsTop = 98, MemberFace = 110, DepartWidth = 150, RushWidth = 220, ReportWidth = 170, KindHeight = 84;
        static readonly Color Go = new Color(.2f, .5f, .28f), ReportColor = new Color(.25f, .4f, .72f);

        readonly RectTransform shade, parties, provisions;
        readonly TextMeshProUGUI title, subtitle, summary;
        bool challenge; // the boss portal: the parties picked, together, floor by floor against the bosses
        readonly HashSet<SoulParty> picked = new HashSet<SoulParty>();
        readonly Button allButton, settings;
        readonly Action<List<SoulExpedition>> onSent;
        readonly Action<SoulExpedition> watch;
        readonly Action<SoulTripReport> openReports, openResult;
        readonly List<SoulTripCard> trips = new List<SoulTripCard>();
        SoulParty focus;

        SoulCampaign Campaign => SoulCampaign.Current;

        // A thin gold rule across the box, `y` from its top.
        static void Line(RectTransform box, float y)
        {
            var line = SoulUi.Panel("Rule", box, new Color(1f, .78f, .3f, .35f));
            line.raycastTarget = false;
            SoulUi.Place(line.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(24, y - 1), new Vector2(-24, y + 1));
        }
        public bool Visible => shade.gameObject.activeSelf;

        // What the first-trip tutorial (SoulTutorial) points at: the 출정 button of the first party able to go.
        public RectTransform FirstDepart { get; private set; }

        public SoulDispatchPanel(Transform root, Action<List<SoulExpedition>> onSent, Action<SoulTripReport> openReports, Action<SoulTripReport> openResult, Action<SoulExpedition> watch)
        {
            this.onSent = onSent;
            this.watch = watch;
            this.openReports = openReports;
            this.openResult = openResult;
            var dim = SoulUi.Panel("Dispatch", root, new Color(0, 0, 0, .72f));
            dim.raycastTarget = true;
            shade = dim.rectTransform;
            SoulUi.Stretch(shade);
            var box = SoulUi.Framed("Box", shade, SoulUi.PanelBg, SoulUi.Accent, 3);
            SoulUi.Stretch(box);
            var body = SoulUi.Panel("Body", box, new Color(.045f, .05f, .09f, 1f), true); // solid: the frame's gold does not show through
            body.raycastTarget = false;
            SoulUi.Stretch(body.rectTransform, 3);
            Line(box, -HeaderHeight - 7);

            // header: the gate, the title, when a party sent now comes back; close on the right (as every panel)
            var header = SoulUi.Panel("Header", box, SoulUi.HeaderBg, true).rectTransform;
            SoulUi.Place(header, new Vector2(0, 1), Vector2.one, new Vector2(6, -HeaderHeight), new Vector2(-6, -6));
            var glow = SoulUi.Panel("Glow", header, new Color(.55f, .35f, .95f, .18f), true);
            glow.raycastTarget = false;
            SoulUi.Place(glow.rectTransform, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(14, -42), new Vector2(98, 42));
            var gate = SoulUi.Icon(header, SoulSprites.Object(SoulObjectKind.Escape), 80, "Gate");
            SoulUi.Place(gate.rectTransform, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(16, -40), new Vector2(96, 40));
            title = SoulUi.Text(header, "출정", 38, SoulUi.Accent, TextAlignmentOptions.BottomLeft);
            title.fontStyle = FontStyles.Bold;
            SoulUi.Place(title.rectTransform, new Vector2(0, .5f), new Vector2(.6f, 1), new Vector2(114, -2), new Vector2(0, -8));
            subtitle = SoulUi.Text(header, "", 19, SoulUi.SubText, TextAlignmentOptions.TopLeft);
            SoulUi.FitLine(subtitle, 18);
            SoulUi.Place(subtitle.rectTransform, Vector2.zero, new Vector2(1, .5f), new Vector2(116, 8), new Vector2(-480, -4));
            var close = SoulUi.Button(header, "닫기", SoulUi.TabInactive, Hide, 22);
            SoulUi.Place((RectTransform)close.transform, new Vector2(1, .5f), new Vector2(1, .5f), new Vector2(-180, -40), new Vector2(-18, 40));
            // 파티 설정 of the party looked at, beside 닫기 (the side keeps its height for the provisions)
            settings = SoulUi.Button(header, "파티 설정", SoulUi.TabActive, () => { if (focus != null) SoulPartyPopup.Open(focus); }, 22, SoulIconSet.Ui("gear"));
            SoulUi.Place((RectTransform)settings.transform, new Vector2(1, .5f), new Vector2(1, .5f), new Vector2(-460, -40), new Vector2(-196, 40));

            // body: the parties | the provisions of the one looked at
            var left = SoulUi.Rect("Parties", box);
            SoulUi.Place(left, Vector2.zero, Vector2.one, new Vector2(20, FooterHeight), new Vector2(-SideWidth - 36, -HeaderHeight - 14));
            parties = SoulKit.Scroll(left);
            parties.GetComponent<VerticalLayoutGroup>().spacing = 10;
            var right = SoulUi.Rect("Provisions", box);
            SoulUi.Place(right, new Vector2(1, 0), Vector2.one, new Vector2(-SideWidth - 20, FooterHeight), new Vector2(-20, -HeaderHeight - 14));
            provisions = SoulKit.Side(right);

            // footer: how many can go and how many are down, the records, every party at once
            var footer = SoulUi.Row(box, 62, 12);
            SoulUi.Place(footer, Vector2.zero, new Vector2(1, 0), new Vector2(24, 18), new Vector2(-24, 104));
            summary = SoulUi.Text(footer, "", 22, Color.white);
            SoulUi.Layout(summary.gameObject, -1, -1, 1);
            var records = SoulUi.Button(footer, "전투 통계", SoulUi.TabInactive, () => openReports(null), 20, SoulIconSet.Ui("map"));
            SoulUi.Layout(records.gameObject, 220, 62);
            allButton = SoulUi.Button(footer, "전체 출정", Go, SendAll, 24, SoulIconSet.Ui("exit"));
            SoulUi.Layout(allButton.gameObject, 260, 62);
            shade.gameObject.SetActive(false);
        }

        public void Show(bool challenge = false)
        {
            this.challenge = challenge;
            title.text = challenge ? "보스 훈련소" : "출정";
            focus = null;
            picked.Clear();
            shade.gameObject.SetActive(true);
            shade.SetAsLastSibling();
            Refresh();
        }

        public void Hide() => shade.gameObject.SetActive(false);

        public void Refresh()
        {
            if (!Visible || Campaign == null) return;
            if (focus == null || !Campaign.Parties.Contains(focus))
                focus = Campaign.Parties.Find(party => Block(party) == null) ?? Campaign.Parties[0];
            picked.RemoveWhere(party => !Campaign.Parties.Contains(party) || party.Members.Count == 0 || Block(party) != null);
            Subtitle();
            SoulUi.SetLabel(settings, $"파티 설정 · {focus.Name}");
            SoulUi.Clear(parties);
            trips.Clear();
            FirstDepart = null;
            var grid = SoulKit.FitGrid(parties, 520, CardHeight, 10, 2);
            foreach (var party in Campaign.Parties) Card(grid, party);
            SoulUi.Clear(provisions);
            Provisions(focus);
            int ready = Campaign.Parties.FindAll(party => Block(party) == null).Count, away = Campaign.Away.Count;
            var parts = new List<string>();
            if (ready > 0) parts.Add($"출정 가능 <b>{ready}파티</b>");
            if (away > 0) parts.Add($"원정 중 <b>{away}파티</b>");
            summary.text = string.Join("   ·   ", parts);
            if (challenge) SoulUi.SetLabel(allButton, picked.Count > 0 ? $"도전 {picked.Count}파티" : "도전");
            else SoulUi.SetLabel(allButton, ready > 0 ? $"전체 출정 {ready}" : "전체 출정");
            allButton.interactable = challenge ? picked.Count > 0 : ready > 0;
        }

        // Every frame while open: the clock and the parties down there.
        public void Tick()
        {
            Subtitle();
            foreach (var trip in trips) trip.Refresh(Campaign);
        }

        void Subtitle()
        {
            float clock = Campaign.Clock, back = SoulClock.ReturnTime(clock);
            subtitle.text = challenge ? Campaign.ChallengeFloorLimit == 0 ? "1차 웨이브 격퇴 후 해금됩니다"
                : $"1–{Campaign.ChallengeFloorLimit}층 · 보스 ×{SoulDungeonSession.ChallengePower:0.#} · 특수 장비 최초 확정/이후 {SoulDungeonSession.ChallengeDropChance * 100:0}% · 영혼 ×{SoulDungeonSession.ChallengeSoulBoost:0.#}"
                : $"{SoulClock.Text(clock)} · {SoulClock.HourMinute(back)} 귀환 · 탐험 1시간당 컨디션 −{SoulCondition.PerDungeonHour:0.#} (던전 시간)";
        }

        // A party whose last trip's result is still unread stays home until it is looked at (결과 확인).
        SoulTripReport Unread(SoulParty party) => Campaign.Reports.Find(r => r.Party == party.Number && !r.Seen);

        string Block(SoulParty party) => Unread(party) != null ? "결과 확인 전" : challenge ? Campaign.ChallengeBlock(party) : Campaign.DepartBlock(party);

        // Down there: how it goes. Otherwise who it is and what it takes along, a seat for each mercenary it can hold, 출정.
        void Card(Transform grid, SoulParty party)
        {
            bool looked = party == focus, chosen = picked.Contains(party);
            var border = chosen ? Go : looked ? SoulUi.Accent : SoulUi.PanelBorder;
            float thickness = looked || chosen ? 4 : 2;
            var trip = Campaign.TripOf(party);
            if (trip != null)
            {
                var line = new SoulTripCard(grid, trip, watch, border, thickness, Campaign.PartySize);
                Look(line.Card, party);
                line.Refresh(Campaign);
                trips.Add(line);
                return;
            }
            var card = SoulUi.Framed("Party", grid, SoulKit.CardBg, border, thickness);
            Look(card, party);
            bool empty = party.Members.Count == 0;
            var report = Unread(party);
            string block = empty || report != null ? null : Block(party);
            var rush = block != null ? Campaign.RushList(party, challenge) : new List<SoulMercenary>();
            Info(card, party, block, report != null ? ReportWidth : rush.Count > 0 ? RushWidth : DepartWidth);
            var seats = SoulUi.Rect("Seats", card);
            SoulUi.Place(seats, Vector2.zero, Vector2.one, new Vector2(10, 8), new Vector2(-10, -SeatsTop));
            SoulKit.Fit(seats.gameObject, 90, CardHeight - SeatsTop - 16, 6, Campaign.PartySize);
            var stuck = challenge || report != null ? new List<SoulMercenary>() : Campaign.TurnBack(party);
            foreach (var member in party.Members) Member(seats, member, party, stuck.Contains(member));
            for (int i = party.Members.Count; i < Campaign.PartySize; i++) EmptySeat(seats);
            // back and not looked at yet: its result first, where 출정 would stand
            if (report != null) { ReportButton(card, report); return; }
            if (empty) return;
            if (rush.Count > 0) { Rush(card, party, rush); return; }
            if (challenge && block == null) { Pick(card, party, chosen); return; }

            var depart = SoulUi.Button(card, (challenge ? "도전" : "출정") + (block == null ? "" : " 불가"), block == null ? Go : SoulUi.TabInactive, () => Send(party), 24, block == null ? SoulIconSet.Ui("exit") : null);
            SoulUi.Place((RectTransform)depart.transform, Vector2.one, Vector2.one, new Vector2(-DepartWidth - 10, -60), new Vector2(-10, -8));
            depart.interactable = block == null;
            if (block == null && FirstDepart == null) FirstDepart = (RectTransform)depart.transform;
        }

        // A party back from a trip: its return summary (SoulReturnPanel), then its level-ups; only then can it go again.
        void ReportButton(RectTransform card, SoulTripReport report)
        {
            var button = SoulUi.Button(card, "결과 확인", ReportColor, () => openResult(report), 22, SoulIconSet.Ui("map"));
            SoulUi.Place((RectTransform)button.transform, Vector2.one, Vector2.one, new Vector2(-ReportWidth - 10, -60), new Vector2(-10, -8));
        }

        // The boss portal: picked or not (the footer's 도전 sends every party picked, together).
        void Pick(RectTransform card, SoulParty party, bool chosen)
        {
            var button = SoulUi.Button(card, chosen ? "선택됨" : "선택", chosen ? Go : SoulUi.TabInactive, () =>
            {
                if (!picked.Remove(party)) picked.Add(party);
                focus = party;
                Refresh();
            }, 24);
            SoulUi.Place((RectTransform)button.transform, Vector2.one, Vector2.one, new Vector2(-DepartWidth - 10, -60), new Vector2(-10, -8));
            if (FirstDepart == null) FirstDepart = (RectTransform)button.transform;
        }

        // Only wounds keep this party home: where 출정 would stand, the way to clear them.
        void Rush(RectTransform card, SoulParty party, List<SoulMercenary> heroes)
        {
            int cost = Campaign.RushCost(heroes);
            var button = SoulUi.Button(card, $"즉시 치료 {cost}", new Color(.75f, .65f, .3f), () => ConfirmPopup.Ask("rush_party",
                $"{string.Join(", ", heroes.ConvertAll(hero => hero.Name))}을(를) 즉시 치료하시겠습니까?\n<size=24>{cost} 금화</size>", () => { Campaign.Rush(heroes, party.Name); Refresh(); }), 22, SoulIconSet.Stat(StatType.MaxHp));
            SoulUi.Place((RectTransform)button.transform, Vector2.one, Vector2.one, new Vector2(-RushWidth - 10, -60), new Vector2(-10, -8));
            button.interactable = Campaign.Gold >= cost;
        }

        static void EmptySeat(Transform seats)
        {
            var seat = SoulUi.Rect("Seat", seats);
            var frame = SoulUi.Framed("Empty", seat, new Color(.04f, .045f, .08f, 1f), SoulUi.PanelBorder, 2);
            frame.GetComponent<Image>().raycastTarget = false;
            SoulUi.Place(frame, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(-MemberFace / 2, -MemberFace), new Vector2(MemberFace / 2, 0));
        }

        // A click on the card looks at that party.
        void Look(RectTransform card, SoulParty party)
        {
            card.GetComponent<Image>().raycastTarget = true;
            SoulUi.Clickable(card.gameObject).onClick.AddListener(() => { focus = party; Refresh(); });
        }

        static TextMeshProUGUI Fitted(RectTransform parent, string text, float size, Color color, float top, float bottom, float right)
        {
            var line = SoulUi.Text(parent, text, 16, color, TextAlignmentOptions.MidlineLeft);
            line.fontSize = size;
            SoulUi.FitLine(line, 18);
            line.overflowMode = TextOverflowModes.Ellipsis;
            SoulUi.Place(line.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(14, -bottom), new Vector2(-right, -top));
            return line;
        }

        // Its name, aim and 전투력; why it cannot go or what is wrong with it; what it takes along at the right end.
        void Info(RectTransform card, SoulParty party, string block, float buttonWidth)
        {
            string aim = party.Members.Count == 0 ? "빈 파티" : challenge ? $"전투력 {party.Power}" : $"{party.TargetFloor}층 {SoulParty.ModeName(party.TargetMode)} · 전투력 {party.Power}";
            Fitted(card, $"<b>{party.Name}</b>   <size=24>{SoulUi.Colored(aim, SoulUi.SubText)}</size>", 32, Color.white, 8, 58, buttonWidth + 18);
            int wounded = party.Members.FindAll(hero => hero.Wounds > 0).Count, slumping = party.Members.FindAll(SoulCondition.Slumping).Count;
            var warnings = new List<string>();
            if (wounded > 0) warnings.Add($"부상 {wounded}명");
            if (slumping > 0) warnings.Add($"컨디션 나쁨 {slumping}명");
            string warning = block ?? string.Join(" · ", warnings);
            float kitWidth = party.Carry.Count * 68;
            if (warning.Length > 0) Fitted(card, warning, 22, SoulUi.Bad, 58, 94, kitWidth + 14);
            var kit = SoulUi.Rect("Kit", card);
            SoulUi.Place(kit, Vector2.one, Vector2.one, new Vector2(-kitWidth - 10, -94), new Vector2(-10, -58));
            var row = SoulUi.Horizontal(kit.gameObject, 2);
            row.childAlignment = TextAnchor.MiddleRight;
            row.childForceExpandWidth = false;
            foreach (var entry in party.Carry)
            {
                var def = SoulSupplies.Get(entry.Id);
                if (def == null) continue;
                SoulUi.Layout(SoulUi.Icon(kit, SoulIconSet.Ui(def.Icon), 34).gameObject, 34, 34);
                var count = SoulUi.Text(kit, $"{entry.Count}", 16, Color.white);
                count.fontSize = 22;
                SoulUi.Layout(count.gameObject, 28, 34);
            }
        }

        // A mercenary: its face with wounds and 컨디션 at the foot, its job, name and 컨디션 (hover: all of it). stuck: it would
        // send the party straight back, all in red.
        void Member(Transform faces, SoulMercenary hero, SoulParty party, bool stuck)
        {
            var column = SoulUi.Rect("Member", faces);
            var face = SoulUi.Portrait(column, SoulPortraits.For(hero), MemberFace, SoulIconSet.Ui("race"), 2.4f, .34f);
            face.anchorMin = face.anchorMax = face.pivot = new Vector2(.5f, 1);
            face.anchoredPosition = Vector2.zero;
            face.sizeDelta = new Vector2(MemberFace, MemberFace);
            if (stuck)
            {
                face.GetComponent<Image>().color = SoulUi.Bad;
                var wash = SoulUi.Panel("Stuck", face, new Color(SoulUi.Bad.r, SoulUi.Bad.g, SoulUi.Bad.b, .35f), true);
                wash.raycastTarget = false;
                SoulUi.Stretch(wash.rectTransform);
            }
            SoulBuildingPopup.HeroVitals(face, hero);
            SoulKit.JobBadge(face, hero, 30);
            var name = SoulUi.Name(column, hero.Name, stuck ? SoulUi.Bad : Color.white);
            SoulUi.Place(name.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(-4, -MemberFace - 2 - SoulUi.NameHeight), new Vector2(4, -MemberFace - 2));
            bool slumping = SoulCondition.Slumping(hero);
            var condition = SoulUi.Text(column, stuck ? $"부상 {hero.Wounds}" : $"컨디션 {hero.Condition:0}", 16, stuck || slumping ? SoulUi.Bad : SoulUi.SubText, TextAlignmentOptions.Center);
            condition.fontSize = 22;
            SoulUi.FitLine(condition, 18);
            SoulUi.Place(condition.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(0, -MemberFace - 70), new Vector2(0, -MemberFace - 2 - SoulUi.NameHeight));
            SoulTooltip.Attach(column, SoulIconSet.Stat(StatType.MaxHp), hero.Name, () =>
            {
                var lines = new List<SoulLine> { new SoulLine(SoulIconSet.Stat(StatType.Will), SoulBuildingPopup.ConditionText(hero)) };
                if (stuck) lines.Insert(0, new SoulLine(SoulIconSet.Ui("lock"), SoulUi.Colored("부상이 깊어 출정할 수 없습니다", SoulUi.Bad)));
                if (hero.Wounds > 0) lines.AddRange(SoulBuildingPopup.WoundLines(hero));
                return lines;
            });
            SoulUi.Clickable(column.gameObject).onClick.AddListener(() => { focus = party; Refresh(); });
        }

        // Potions first, then the scrolls and tools; each with what is in the store and what the party holds.
        void Provisions(SoulParty party)
        {
            bool away = Campaign.IsAway(party);
            SoulKit.Section(provisions, $"준비물 · {party.Name}", $"{party.LastCarry.Count}/{Campaign.CarryKinds}종 고정 · 보유/설정 수량");
            var kinds = new List<SoulSupply>();
            foreach (var def in SoulSupplies.All)
                if (SoulSupplies.Packed(def.Id) && (Campaign.Supply(def.Id) > 0 || Campaign.Carried(party, def.Id) > 0 || Campaign.CarryWanted(party, def.Id) > 0)) kinds.Add(def);
            kinds.Sort((a, b) => a.Kind != b.Kind ? a.Kind.CompareTo(b.Kind) : a.Priority.CompareTo(b.Priority));
            foreach (var def in kinds) Kind(party, def, away);
            var recipes = Campaign.FinishedRecipes;
            if (Campaign.AlchemyLevel <= 0 || recipes.Count == 0) return;
            SoulKit.Section(provisions, $"영약 · {party.Name}", "1병 = 파티 전원");
            foreach (var recipe in recipes) Elixir(party, recipe, away);
        }

        // An elixir: the party's or not (one bottle going down, every member gets its stats; it ends back in the village).
        void Elixir(SoulParty party, SoulElixirRecipe recipe, bool away)
        {
            bool chosen = party.Elixir == recipe.Serial;
            var cell = SoulUi.Framed("Elixir", provisions, SoulKit.CardBg, chosen ? SoulUi.Accent : SoulUi.PanelBorder, chosen ? 3 : 2);
            SoulUi.Layout(cell.gameObject, -1, KindHeight);
            cell.GetComponent<Image>().raycastTarget = true;
            var icon = SoulUi.Icon(cell, SoulAlchemyPopup.PotionOf(recipe), 64);
            SoulUi.Place(icon.rectTransform, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(8, -32), new Vector2(72, 32));
            var name = SoulUi.Text(cell, recipe.Name, 16, recipe.GradeColor, TextAlignmentOptions.BottomLeft);
            name.fontSize = 24;
            SoulUi.FitLine(name, 18);
            name.overflowMode = TextOverflowModes.Ellipsis;
            SoulUi.Place(name.rectTransform, new Vector2(0, .5f), new Vector2(1, 1), new Vector2(80, 0), new Vector2(-140, -6));
            var store = SoulUi.Text(cell, $"보유 {recipe.Stock}", 16, recipe.Stock <= 0 ? SoulUi.Bad : SoulUi.SubText, TextAlignmentOptions.TopLeft);
            store.fontSize = 20;
            SoulUi.Place(store.rectTransform, Vector2.zero, new Vector2(1, .5f), new Vector2(80, 6), new Vector2(-140, 0));
            SoulTooltip.Attach(cell, SoulAlchemyPopup.PotionOf(recipe), SoulAlchemyPopup.Title(recipe), () => SoulAlchemyPopup.ElixirLines(Campaign, recipe));
            var toggle = SoulUi.Button(cell, chosen ? "해제" : "선택", chosen ? SoulUi.TabActive : SoulUi.TabInactive, () => Campaign.PickElixir(party, recipe.Serial), 22);
            SoulUi.Place((RectTransform)toggle.transform, new Vector2(1, .5f), new Vector2(1, .5f), new Vector2(-128, -30), new Vector2(-8, 30));
            toggle.interactable = !away;
        }

        void Kind(SoulParty party, SoulSupply def, bool away)
        {
            int held = Campaign.Carried(party, def.Id), wanted = Campaign.CarryWanted(party, def.Id), stock = Campaign.Supply(def.Id);
            var cell = SoulUi.Framed("Provision", provisions, SoulKit.CardBg, wanted > 0 ? SoulUi.Accent : SoulUi.PanelBorder, wanted > 0 ? 3 : 2);
            SoulUi.Layout(cell.gameObject, -1, KindHeight);
            cell.GetComponent<Image>().raycastTarget = true;
            var icon = SoulUi.Icon(cell, SoulIconSet.Ui(def.Icon), 64);
            SoulUi.Place(icon.rectTransform, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(8, -32), new Vector2(72, 32));
            var name = SoulUi.Text(cell, def.Name, 16, Color.white, TextAlignmentOptions.BottomLeft);
            name.fontSize = 24;
            SoulUi.FitLine(name, 18);
            name.overflowMode = TextOverflowModes.Ellipsis;
            SoulUi.Place(name.rectTransform, new Vector2(0, .5f), new Vector2(1, 1), new Vector2(80, 0), new Vector2(-204, -6));
            var store = SoulUi.Text(cell, $"보유 {stock}", 16, stock > 0 ? SoulUi.SubText : SoulUi.Bad, TextAlignmentOptions.TopLeft);
            store.fontSize = 20;
            SoulUi.Place(store.rectTransform, Vector2.zero, new Vector2(1, .5f), new Vector2(80, 6), new Vector2(-204, 0));
            SoulTooltip.Attach(cell, SoulIconSet.Ui(def.Icon), def.Name, () => new List<SoulLine> { new SoulLine(null, def.Description) });

            bool room = wanted > 0 || party.LastCarry.Count < Campaign.CarryKinds;
            var minus = SoulUi.Button(cell, "−", SoulUi.TabInactive, () => Campaign.SetCarryCount(party, def.Id, wanted - 1), 22);
            SoulUi.Place((RectTransform)minus.transform, new Vector2(1, .5f), new Vector2(1, .5f), new Vector2(-196, -30), new Vector2(-136, 30));
            minus.interactable = !away && wanted > 0;
            var count = SoulUi.Text(cell, $"{held}/{wanted}", 22, held < wanted ? SoulUi.Bad : wanted > 0 ? SoulUi.Accent : SoulUi.SubText, TextAlignmentOptions.Center);
            count.fontStyle = FontStyles.Bold;
            SoulUi.Place(count.rectTransform, new Vector2(1, .5f), new Vector2(1, .5f), new Vector2(-132, -30), new Vector2(-72, 30));
            var plus = SoulUi.Button(cell, "+", SoulUi.TabInactive, () => Campaign.SetCarryCount(party, def.Id, wanted + 1), 22);
            SoulUi.Place((RectTransform)plus.transform, new Vector2(1, .5f), new Vector2(1, .5f), new Vector2(-68, -30), new Vector2(-8, 30));
            plus.interactable = !away && room && wanted < Campaign.CarryLimit;
        }

        SoulExpedition Depart(SoulParty party) => challenge ? Campaign.DepartChallenge(party) : Campaign.Depart(party, Campaign.DaySeed);

        // One party down at once. The panel stays for the others; with nobody left to send, the village follows it down.
        void Send(SoulParty party)
        {
            var trip = Block(party) == null ? Depart(party) : null;
            if (trip == null) return;
            focus = party;
            if (Campaign.Parties.Exists(other => Block(other) == null)) { Refresh(); return; }
            Hide();
            onSent(new List<SoulExpedition> { trip });
        }

        void SendAll()
        {
            if (challenge)
            {
                var together = Campaign.DepartChallenge(Campaign.Parties.FindAll(picked.Contains));
                picked.Clear();
                if (together.Count == 0) return;
                Hide();
                onSent(together);
                return;
            }
            var sent = new List<SoulExpedition>();
            foreach (var party in Campaign.Parties)
                if (Block(party) == null)
                {
                    var trip = Depart(party);
                    if (trip != null) sent.Add(trip);
                }
            Hide();
            onSent(sent);
        }
    }
}
