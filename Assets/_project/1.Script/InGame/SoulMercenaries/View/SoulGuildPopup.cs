using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SoulMercenaries
{
    // Separate workspaces for formation, the company, recruitment and guild management.
    public sealed class SoulGuildPopup : SoulBuildingPopup
    {
        protected override SoulBuildingKind Kind => SoulBuildingKind.Guild;
        protected override bool CompactHeader => true;
        protected override string[] Tabs => new[] { "파티 편성", "용병 명부", "용병 고용", "길드 관리" };

        protected override void BuildBody(RectTransform body, int tab)
        {
            if (tab == 0) Parties(body);
            else if (tab == 1) Company(body);
            else if (tab == 2) Hiring(body);
            else Management(body);
        }

        // ── parties ──────────────────────────────────────────────

        // The company in party order (1파티 … then the rest), taken when the guild opens or 파티 is picked and kept
        // while editing, so a card does not jump away when it is clicked.
        readonly List<SoulMercenary> partyOrder = new List<SoulMercenary>();

        protected override void OnBeforeOpen() { base.OnBeforeOpen(); partyOrder.Clear(); }
        protected override void TabChosen(int index) { if (index == 0) partyOrder.Clear(); }

        List<SoulMercenary> InPartyOrder()
        {
            if (partyOrder.Count == 0)
            {
                foreach (var each in Campaign.Parties) partyOrder.AddRange(each.Members.FindAll(Campaign.Roster.Contains));
                partyOrder.AddRange(Campaign.Roster.FindAll(hero => Campaign.PartyOf(hero) == null));
            }
            var list = partyOrder.FindAll(Campaign.Roster.Contains);
            list.AddRange(Campaign.Roster.FindAll(hero => !partyOrder.Contains(hero))); // hired since
            return list;
        }

        // Every mercenary tab is one screen: the list, and beside it the one picked from it.
        const float Gap = 12, RailWidth = 256, PartyTabHeight = 120, PartyBarHeight = 248, SeatFace = 96, CardMinWidth = 440;
        SoulMercenary picked;
        SoulHireOffer pickedOffer;
        int rosterFilter = 1; // 미편성 first: who is free to join

        SoulMercenary Picked(List<SoulMercenary> list)
        {
            if (picked == null || Campaign.FindHero(picked.Id) == null) picked = list.Count > 0 ? list[0] : null;
            return picked;
        }

        void Pick(SoulMercenary hero) { picked = hero; Message = null; Refresh(); }

        // Whoever it is, wherever it is (a party down in the dungeon still shows its members).
        void ShowHero(SoulMercenary hero) => SoulHeroPopup.Open(() => Campaign.FindHero(hero.Id), HeroActions, true);

        // The parties down the left edge, always the same size; the chosen one's seats and aim on top of the list.
        void Parties(RectTransform body)
        {
            var (work, sideArea) = SoulKit.Split(body, SummaryWidth, Gap);
            var rail = SoulUi.Rect("PartyRail", work);
            SoulUi.Place(rail, Vector2.zero, new Vector2(0, 1), Vector2.zero, new Vector2(RailWidth, 0));
            var tabs = SoulKit.Scroll(rail);
            foreach (var each in Campaign.Parties) PartyTab(tabs, each);

            var party = EditedParty;
            var center = SoulUi.Rect("Center", work);
            SoulUi.Place(center, Vector2.zero, Vector2.one, new Vector2(RailWidth + Gap, 0), Vector2.zero);
            var bar = SoulUi.Framed("PartyBar", center, SoulKit.CardBg, SoulUi.Accent, 3);
            SoulUi.Place(bar, new Vector2(0, 1), Vector2.one, new Vector2(0, -PartyBarHeight), Vector2.zero);
            var order = InPartyOrder();
            var hero = Picked(order);
            PartyEditor(bar, party);

            var rosterArea = SoulUi.Rect("Roster", center);
            SoulUi.Place(rosterArea, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(0, -PartyBarHeight - Gap));
            var main = SoulKit.Scroll(rosterArea);
            var head = SoulKit.Section(main, "용병", $"{Campaign.HeadCount}/{Campaign.RosterLimit}");
            var filters = new[] { "전체", "미편성" };
            for (int i = 0; i < filters.Length; i++)
            {
                int selected = i;
                var button = SoulUi.Button(head, filters[i], rosterFilter == i ? SoulUi.TabActive : SoulUi.TabInactive,
                    () => { rosterFilter = selected; Restart(); }, 20);
                SoulUi.Layout(button.gameObject, 140, 80);
            }
            var cards = SoulKit.FitGrid(main, RailWidth, 150, 10);
            foreach (var one in order)
            {
                var home = Campaign.PartyOf(one);
                if (rosterFilter == 1 && home != null) continue;
                FormationCard(cards, one, home, party);
            }

            var side = SoulKit.Side(sideArea);
            if (hero != null) HeroSummary(side, hero, row => PartyAction(row, hero, party), () => ShowHero(hero));
        }

        void PartyTab(Transform rail, SoulParty party)
        {
            string state = Campaign.IsAway(party) ? "원정 중" : $"{party.Members.Count}/{Campaign.PartySize} · {party.TargetFloor}층";
            var button = SoulUi.Button(rail, $"<b>{party.Name}</b>\n<size=24>{state}</size>", party == EditedParty ? SoulUi.TabActive : SoulUi.TabInactive,
                () => { partyIndex = Campaign.Parties.IndexOf(party); Message = null; Restart(); }, 22);
            SoulUi.Layout(button.gameObject, -1, PartyTabHeight);
            SoulTooltip.Attach(button, SoulIconSet.Ui("party"), party.Name, () => PartyLines(party));
        }

        // The party's name, strength and aim, then all five seats: taken, free, or not yet open.
        void PartyEditor(RectTransform bar, SoulParty party)
        {
            var top = SoulUi.Rect("Top", bar);
            SoulUi.Place(top, new Vector2(0, 1), Vector2.one, new Vector2(16, -96), new Vector2(-16, -12));
            SoulUi.Horizontal(top.gameObject, 14).childAlignment = TextAnchor.MiddleLeft;
            var name = SoulUi.Text(top, party.Name, 32, SoulUi.Accent);
            name.fontStyle = FontStyles.Bold;
            name.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Layout(name.gameObject, -1, -1);
            var info = SoulUi.Text(top, $"{party.Members.Count}/{Campaign.PartySize} · 전투력 {party.Power}", 22, SoulUi.SubText);
            info.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Layout(info.gameObject, -1, -1, 1);
            var settings = SoulUi.Button(top, "파티 설정", SoulUi.TabInactive, () => SoulPartyPopup.Open(party), 22, SoulIconSet.Ui("gear"));
            SoulUi.Layout(settings.gameObject, 220, 80);

            var seats = SoulUi.Rect("Seats", bar);
            SoulUi.Place(seats, Vector2.zero, Vector2.one, new Vector2(16, 12), new Vector2(-16, -104));
            SoulKit.Fit(seats.gameObject, 100, 128, 8, SoulCampaign.MaxParty);
            for (int i = 0; i < SoulCampaign.MaxParty; i++)
            {
                if (i < party.Members.Count) Seat(seats, party.Members[i]);
                else EmptySeat(seats, SoulIconSet.Ui(i < Campaign.PartySize ? "party" : "lock"));
            }
        }

        void Seat(Transform parent, SoulMercenary hero)
        {
            bool on = hero == picked;
            var seat = SoulUi.Framed("Seat", parent, on ? new Color(.12f, .14f, .23f, 1f) : new Color(.04f, .045f, .07f, .9f), on ? SoulUi.Accent : SoulUi.PanelBorder, on ? 4 : 2);
            seat.GetComponent<Image>().raycastTarget = true;
            SoulUi.Clickable(seat.gameObject).onClick.AddListener(() => Pick(hero));
            var face = SoulUi.Portrait(seat, SoulPortraits.For(hero), SeatFace, SoulIconSet.Ui("race"), 2.4f, .34f);
            face.anchorMin = face.anchorMax = face.pivot = new Vector2(0, .5f);
            face.anchoredPosition = new Vector2(8, 0);
            face.sizeDelta = new Vector2(SeatFace, SeatFace);
            HeroVitals(face, hero);
            SoulKit.JobBadge(face, hero, 34, Vector2.one);
            var name = SoulUi.Name(seat, hero.Name, Color.white, TextAlignmentOptions.MidlineLeft);
            name.fontStyle = FontStyles.Bold;
            SoulUi.Place(name.rectTransform, new Vector2(0, .5f), new Vector2(1, 1), new Vector2(SeatFace + 14, 2), new Vector2(-6, -8));
            var level = SoulUi.Text(seat, hero.LevelText, 20, SoulUi.Accent);
            SoulUi.FitLine(level, 18);
            SoulUi.Place(level.rectTransform, Vector2.zero, new Vector2(1, .5f), new Vector2(SeatFace + 14, 8), new Vector2(-6, -2));
        }

        // The side panel's one button: in, out, or across from another party.
        void PartyAction(Transform row, SoulMercenary hero, SoulParty party)
        {
            var from = Campaign.PartyOf(hero);
            bool member = from == party, away = Campaign.IsAway(hero) || Campaign.IsAway(party), full = party.Members.Count >= Campaign.PartySize;
            string label = away ? "원정 중" : member ? $"{party.Name}에서 빼기" : full ? $"{party.Name} 인원 초과" : from != null ? $"{from.Name} → {party.Name}" : $"{party.Name}에 편성";
            var button = SoulUi.Button(row, label, member ? new Color(.45f, .16f, .16f) : new Color(.2f, .5f, .28f), () => ToggleMember(hero, party), 20);
            button.interactable = !away && (member || !full);
        }

        void ToggleMember(SoulMercenary hero, SoulParty party)
        {
            if (party.Members.Contains(hero)) Campaign.Assign(hero, null);
            else if (!Campaign.Assign(hero, party)) { Message = $"{party.Name} 인원 초과"; Refresh(); return; }
            Message = null;
        }

        // Who it is and where it stands; a click picks it (its stats are in the side panel).
        void FormationCard(Transform parent, SoulMercenary hero, SoulParty home, SoulParty selected)
        {
            bool member = home == selected, on = hero == picked;
            var card = SoulUi.Framed("FormationCard", parent, member ? new Color(.10f, .19f, .20f) : SoulKit.CardBg,
                on ? SoulUi.Accent : member ? SoulUi.Good : SoulUi.PanelBorder, on ? 4 : member ? 3 : 2);
            card.GetComponent<Image>().raycastTarget = true;
            SoulUi.Clickable(card.gameObject).onClick.AddListener(() => Pick(hero));
            const float size = 126;
            var face = SoulUi.Portrait(card, SoulPortraits.For(hero), size, SoulIconSet.Ui("race"), 2.4f, .34f);
            face.anchorMin = face.anchorMax = face.pivot = new Vector2(0, .5f);
            face.anchoredPosition = new Vector2(10, 0);
            face.sizeDelta = new Vector2(size, size);
            HeroVitals(face, hero);
            LevelBadge(face, hero);
            var name = SoulUi.Name(card, hero.Name, Color.white, TextAlignmentOptions.MidlineLeft);
            name.fontStyle = FontStyles.Bold;
            SoulUi.Place(name.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(size + 18, -54), new Vector2(-8, -12));
            var job = SoulUi.Text(card, hero.Job, 20, SoulUi.SubText);
            SoulUi.FitLine(job, 18);
            SoulUi.Place(job.rectTransform, new Vector2(0, .5f), new Vector2(1, .5f), new Vector2(size + 18, -21), new Vector2(-8, 21));
            string status = Campaign.IsAway(hero) ? "원정 중" : home?.Name ?? "미편성";
            var tag = SoulUi.Text(card, status, 20, member ? SoulUi.Good : home == null ? SoulUi.SubText : SoulUi.Accent);
            SoulUi.FitLine(tag, 18);
            SoulUi.Place(tag.rectTransform, Vector2.zero, new Vector2(1, 0), new Vector2(size + 18, 12), new Vector2(-8, 54));
        }

        List<SoulLine> PartyLines(SoulParty party)
        {
            var lines = new List<SoulLine> { new SoulLine(null, $"{party.Members.Count}/{Campaign.PartySize}명 · 전투력 {party.Power}"),
                new SoulLine(null, $"{party.TargetFloor}층 · {SoulParty.ModeName(party.TargetMode)}") };
            foreach (var entry in party.Carry)
            {
                var def = SoulSupplies.Get(entry.Id);
                if (def != null) lines.Add(new SoulLine(SoulIconSet.Ui(def.Icon), $"{def.Name} ×{entry.Count}"));
            }
            return lines;
        }

        // ── guild management: three lines — 운영 · 성장 (points) and 건물 (the buildings, raised with gold) ──

        const float ManageHeadHeight = 112, TreeGap = 14, TreeFoot = 64, TreePad = 12, BadgeHeight = 36;
        const string PointIcon = "guild:point";
        SoulPerk? pickedPerk;
        SoulBuildingKind? pickedBuilding;

        // In SoulPerkTree order: 운영 · 성장 · 건물.
        static readonly (Color fill, Color border, Color glow, string emblem)[] TreeLooks =
        {
            (new Color(.06f, .14f, .07f, 1f), new Color(.3f, .6f, .3f), new Color(.55f, .95f, .5f), "guild:tree_operation"),
            (new Color(.11f, .07f, .17f, 1f), new Color(.5f, .35f, .75f), new Color(.8f, .6f, 1f), "guild:tree_growth"),
            (new Color(.15f, .11f, .05f, 1f), new Color(.62f, .48f, .22f), new Color(1f, .82f, .4f), "guild:tree_building"),
        };

        void Management(RectTransform body)
        {
            ManagementHead(body);
            var area = SoulUi.Rect("Manage", body);
            SoulUi.Place(area, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(0, -ManageHeadHeight - Gap));
            var (main, sideArea) = SoulKit.Split(area, SummaryWidth, Gap);
            if (pickedPerk == null && pickedBuilding == null) PickFirst(); // before the nodes, so the picked one is drawn picked

            // one node size for all three lines, small enough in its cell that the lines between rows show
            float width = body.rect.width - SummaryWidth - Gap, height = body.rect.height - ManageHeadHeight - Gap;
            float cellWidth = ((width - 2 * TreeGap) / 3 - 2 * TreePad) / SoulCampaign.TreeColumns;
            float cellHeight = (height - TreeFoot - 2 * TreePad) / SoulCampaign.TreeRows;
            float node = width > 0 && height > 0 ? Mathf.Clamp(Mathf.Min(cellWidth * .62f, cellHeight * .58f), 48, 104) : 84;
            for (int t = 0; t < SoulCampaign.TreeNames.Length; t++)
            {
                var panel = SoulUi.Rect("Tree", main);
                SoulUi.Place(panel, new Vector2(t / 3f, 0), new Vector2((t + 1) / 3f, 1), new Vector2(t * TreeGap / 3f, 0), new Vector2((t - 2) * TreeGap / 3f, 0));
                Tree(panel, (SoulPerkTree)t, node, Mathf.Min(width / 3, height));
            }

            var side = SoulKit.Side(sideArea);
            if (pickedBuilding is SoulBuildingKind kind) BuildingDetail(side, kind);
            else if (pickedPerk is SoulPerk perk) PerkDetail(side, SoulCampaign.PerkDef(perk));
        }

        void PickFirst()
        {
            var open = System.Array.Find(SoulCampaign.PerkDefs, d => Campaign.PerkBlock(d.Perk) == null);
            pickedPerk = (open ?? SoulCampaign.PerkDefs[0]).Perk;
        }

        // The points (where they come from on hover), the gold, 초기화 (the guild's level is in the popup's title).
        void ManagementHead(RectTransform body)
        {
            var head = SoulUi.Panel("BuildingManagement", body, SoulUi.HeaderBg, true).rectTransform;
            SoulUi.Place(head, new Vector2(0, 1), Vector2.one, new Vector2(0, -ManageHeadHeight), Vector2.zero);
            var row = SoulUi.Horizontal(head.gameObject, 14);
            row.padding = new RectOffset(24, 16, 12, 12);
            row.childAlignment = TextAnchor.MiddleRight;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = false;

            var points = SoulUi.Chip(head, SoulIconSet.Get(PointIcon), $"{Campaign.PerkPointsLeft}/{Campaign.PerkPoints}", Campaign.PerkPointsLeft > 0 ? SoulUi.Good : SoulUi.SubText, 64);
            points.GetComponent<Image>().raycastTarget = true;
            SoulTooltip.Attach(points, SoulIconSet.Get(PointIcon), "길드 포인트", PointLines);
            var gold = SoulUi.Chip(head, SoulIconSet.Ui("gold"), $"{Campaign.Gold}", SoulUi.Accent, 64);
            gold.GetComponent<Image>().raycastTarget = false;
            var reset = SoulKit.Action(head, "초기화", new Color(.45f, .16f, .16f), Campaign.ResettablePoints > 0,
                () => Confirm("perkreset", "길드 특성을 초기화하시겠습니까?\n<size=24>파티 정원·파티 편성을 뺀 포인트가 모두 돌아옵니다</size>", () => Campaign.ResetPerks()), 72);
            SoulUi.Layout(reset.gameObject, 160, 72);
        }

        List<SoulLine> PointLines()
        {
            int guild = Campaign.Level(Kind), waves = Campaign.WavesCleared, bosses = Campaign.ChallengeCleared.Count;
            return new List<SoulLine>
            {
                new SoulLine(SoulIconSet.Ui("level"), $"길드 Lv.{guild}  +{guild * SoulCampaign.PointsPerGuildLevel}"),
                new SoulLine(SoulIconSet.Ui("exit"), $"웨이브 {waves}회  +{waves * SoulCampaign.PointsPerWave}"),
                new SoulLine(SoulIconSet.Ui("kills"), $"보스 도전 {bosses}회  +{bosses * SoulCampaign.PointsPerChallenge}"),
            };
        }

        // One line: a tinted panel with its emblem faint behind, the tech lines, the nodes on a 4×6 grid (건물: the
        // buildings), and at its foot its name and the points spent in it.
        void Tree(RectTransform panel, SoulPerkTree tree, float node, float emblemSize)
        {
            var look = TreeLooks[(int)tree];
            var frame = SoulUi.Framed("TreePanel", panel, look.fill, look.border, 3);
            SoulUi.Stretch(frame);

            var emblem = SoulUi.Icon(frame, SoulIconSet.Get(look.emblem), emblemSize * .7f, "Emblem");
            emblem.color = new Color(look.glow.r, look.glow.g, look.glow.b, .08f);
            var rect = emblem.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = new Vector2(0, TreeFoot / 2);

            bool buildings = tree == SoulPerkTree.Building;
            int points = Campaign.TreePoints(tree);
            string name = buildings ? SoulCampaign.TreeNames[(int)tree] : $"{SoulCampaign.TreeNames[(int)tree]}: {points}";
            var foot = SoulUi.Text(frame, name, 30, points > 0 || buildings ? look.glow : SoulUi.SubText, TextAlignmentOptions.MidlineLeft);
            foot.fontStyle = FontStyles.Bold;
            foot.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Place(foot.rectTransform, Vector2.zero, new Vector2(1, 0), new Vector2(24, 6), new Vector2(-24, TreeFoot));

            var grid = SoulUi.Rect("Grid", frame);
            SoulUi.Place(grid, Vector2.zero, Vector2.one, new Vector2(TreePad, TreeFoot), new Vector2(-TreePad, -TreePad));
            if (buildings)
            {
                foreach (var slot in SoulCampaign.BuildingSlots)
                    if (Campaign.InVillage(slot.kind)) Place(BuildingTile(grid, slot.kind, node * 1.25f, look.glow), Cell(slot.row, slot.column), node * 1.25f);
                return;
            }
            var defs = System.Array.FindAll(SoulCampaign.PerkDefs, d => d.Tree == tree);
            foreach (var def in defs)
                if (def.Requires is SoulPerk need)
                {
                    var above = SoulCampaign.PerkDef(need);
                    TechLine(grid, Cell(above.Row, above.Column), Cell(def.Row, def.Column), node, Campaign.PerkLevel(need) >= above.MaxLevel ? look.glow : DimLine);
                }
            foreach (var def in defs) Place(PerkTile(grid, def, node, look.glow), Cell(def.Row, def.Column), node);
        }

        static readonly Color DimLine = new Color(.62f, .64f, .72f, 1f), LineEdge = new Color(0, 0, 0, .75f);
        static Vector2 Cell(float row, float column) => new Vector2((column + .5f) / SoulCampaign.TreeColumns, 1 - (row + .5f) / SoulCampaign.TreeRows);

        static void Place(RectTransform tile, Vector2 at, float size)
        {
            tile.anchorMin = tile.anchorMax = at;
            tile.pivot = new Vector2(.5f, .5f); // centred on its cell (the line runs through the middle)
            tile.anchoredPosition = new Vector2(0, BadgeHeight / 4);
            tile.sizeDelta = new Vector2(size, size);
        }

        // A tech line: straight down from the node it wants to the one it opens, a thick bar on a dark edge with a
        // diamond where it reaches the lower node — grey until the upper node is at full rank, then the line's colour.
        static void TechLine(RectTransform grid, Vector2 top, Vector2 bottom, float node, Color color)
        {
            float from = -node / 2 - BadgeHeight / 4 + 2, to = node / 2 + BadgeHeight / 4 + 6; // the upper node's badge, the lower node's top
            var edge = SoulUi.Panel("LineEdge", grid, LineEdge);
            edge.raycastTarget = false;
            SoulUi.Place(edge.rectTransform, new Vector2(top.x, bottom.y), new Vector2(top.x, top.y), new Vector2(-8, to - 2), new Vector2(8, from));
            var bar = SoulUi.Panel("Line", grid, color);
            bar.raycastTarget = false;
            SoulUi.Place(bar.rectTransform, new Vector2(top.x, bottom.y), new Vector2(top.x, top.y), new Vector2(-5, to), new Vector2(5, from));
            var tip = SoulUi.Panel("LineTip", grid, color);
            tip.raycastTarget = false;
            var r = tip.rectTransform;
            r.anchorMin = r.anchorMax = bottom;
            r.pivot = new Vector2(.5f, .5f);
            r.sizeDelta = new Vector2(20, 20);
            r.anchoredPosition = new Vector2(0, to + 2);
            r.localRotation = Quaternion.Euler(0, 0, 45);
        }

        // A node: a frame, the picture, the badge under it. A click shows it in the side panel; on PC hovering shows
        // what it gives now and next.
        RectTransform NodeFrame(Transform parent, Sprite picture, float size, Color border, bool chosen, Color iconColor, string badgeText, Color badgeColor, UnityEngine.Events.UnityAction pick, float pad = 8)
        {
            var tile = SoulUi.Framed("Perk", parent, new Color(.04f, .045f, .07f, 1f), border, chosen ? 5 : 3);
            tile.GetComponent<Image>().raycastTarget = true;
            SoulUi.Clickable(tile.gameObject).onClick.AddListener(pick);
            var icon = SoulUi.Icon(tile, picture, size - 2 * pad);
            SoulUi.Stretch(icon.rectTransform, pad);
            icon.color = iconColor;
            var badge = SoulUi.Panel("Rank", tile, new Color(0, 0, 0, .88f), true);
            badge.raycastTarget = false;
            float badgeWidth = Mathf.Min(size + 12, 92);
            SoulUi.Place(badge.rectTransform, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(-badgeWidth / 2, -BadgeHeight / 2), new Vector2(badgeWidth / 2, BadgeHeight / 2));
            var rank = SoulUi.Text(badge.transform, badgeText, 20, badgeColor, TextAlignmentOptions.Center);
            rank.fontStyle = FontStyles.Bold;
            rank.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Stretch(rank.rectTransform);
            return tile;
        }

        RectTransform PerkTile(Transform parent, SoulPerkDef def, float size, Color glow)
        {
            int level = Campaign.PerkLevel(def.Perk);
            bool maxed = level >= def.MaxLevel, chosen = pickedPerk == def.Perk;
            string block = Campaign.PerkBlock(def.Perk);
            bool open = !maxed && (block == null || block == "길드 포인트 부족");
            Color border = chosen ? Color.white : maxed ? SoulUi.Accent : level > 0 ? SoulUi.Good : open ? glow : new Color(.26f, .27f, .33f);
            Color tint = level > 0 ? Color.white : open ? new Color(.62f, .64f, .7f) : new Color(.3f, .31f, .35f);
            var perk = def.Perk;
            var tile = NodeFrame(parent, SoulIconSet.Get(def.Icon), size, border, chosen, tint, $"{level}/{def.MaxLevel}",
                maxed ? SoulUi.Accent : level > 0 ? SoulUi.Good : SoulUi.SubText, () => { pickedPerk = perk; pickedBuilding = null; Message = null; Refresh(); });
            if (!Application.isMobilePlatform) SoulTooltip.Attach(tile, SoulIconSet.Get(def.Icon), def.Name, () => PerkLines(def));
            return tile;
        }

        // A building's node: its picture at its level, Lv. on the badge; bright when it can be raised now.
        RectTransform BuildingTile(Transform parent, SoulBuildingKind kind, float size, Color glow)
        {
            var building = Campaign.Building(kind);
            int level = Campaign.Level(kind), max = Campaign.MaxLevelOf(kind), cost = Campaign.UpgradeCost(kind);
            bool can = cost >= 0 && Campaign.Gold >= cost && Campaign.UpgradeBlock(kind) == null, chosen = pickedBuilding == kind;
            Color border = chosen ? Color.white : can ? glow : level >= max ? SoulUi.Accent : level > 0 ? SoulUi.Good : new Color(.26f, .27f, .33f);
            var tile = NodeFrame(parent, BuildingPicture(building, level), size, border, chosen, level > 0 ? Color.white : new Color(.45f, .45f, .5f),
                level > 0 ? $"Lv.{level}" : "미건설", level >= max ? SoulUi.Accent : level > 0 ? Color.white : SoulUi.SubText,
                () => { pickedBuilding = kind; pickedPerk = null; Message = null; Refresh(); }, 4);
            if (!Application.isMobilePlatform) SoulTooltip.Attach(tile, BuildingPicture(building, level), building.Name, () => BuildingLines(kind));
            return tile;
        }

        static Sprite BuildingPicture(SoulBuildingDef building, int level)
            => building.Sprites != null && building.Sprites.Length > 0 ? building.Sprites[Mathf.Clamp(Mathf.Max(1, level), 0, building.Sprites.Length - 1)] : null;

        // ── now and next: all a tooltip or the side panel says ──

        // (what it gives now, what the next rank gives — null when there is none)
        static (string now, string next) NowNext(SoulPerkDef def, int level)
            => (level > 0 ? def.Effects[level - 1] : null, level < def.MaxLevel ? def.Effects[level] : null);

        (string now, string next) NowNext(SoulBuildingKind kind)
        {
            var notes = Campaign.Building(kind).LevelNotes;
            int level = Campaign.Level(kind);
            string Note(int at) => notes != null && at >= 1 && at <= notes.Length ? notes[at - 1] : null;
            return (level > 0 ? Note(level) : null, Campaign.UpgradeCost(kind) >= 0 ? Note(level + 1) : null);
        }

        static List<SoulLine> NowNextLines(string now, string next, string nextLabel)
        {
            var lines = new List<SoulLine>();
            if (now != null) lines.Add(new SoulLine(null, $"{SoulUi.Colored("현재", SoulUi.Good)}  {now}"));
            if (next != null) lines.Add(new SoulLine(null, $"{SoulUi.Colored(nextLabel, SoulUi.Accent)}  {SoulUi.Colored(next, Color.white)}"));
            return lines;
        }

        List<SoulLine> PerkLines(SoulPerkDef def)
        {
            int level = Campaign.PerkLevel(def.Perk);
            var (now, next) = NowNext(def, level);
            var lines = new List<SoulLine> { new SoulLine(SoulIconSet.Get(PointIcon), "") { Price = next != null ? "1" : "", Times = $"{level}/{def.MaxLevel}" } };
            lines.AddRange(NowNextLines(now, next, "다음"));
            string block = Campaign.PerkBlock(def.Perk);
            if (block != null && next != null && block != "길드 포인트 부족") lines.Add(new SoulLine(null, SoulUi.Colored(block, SoulUi.Bad)));
            return lines;
        }

        List<SoulLine> BuildingLines(SoulBuildingKind kind)
        {
            int level = Campaign.Level(kind), cost = Campaign.UpgradeCost(kind);
            var (now, next) = NowNext(kind);
            var lines = new List<SoulLine> { new SoulLine(SoulIconSet.Ui("gold"), "") { Price = cost >= 0 ? $"{cost}" : "", Times = level > 0 ? $"Lv.{level}/{Campaign.MaxLevelOf(kind)}" : "미건설" } };
            lines.AddRange(NowNextLines(now, next, $"Lv.{level + 1}"));
            return lines;
        }

        // ── the side panel: the picked node, now and next, why not yet, and the button ──

        void NowNextRows(Transform side, string now, string next, string nextLabel)
        {
            void Row(string label, Color color, string text, Color textColor)
            {
                var row = SoulUi.Rect("NowNext", side);
                var layout = SoulUi.Horizontal(row.gameObject, 12);
                layout.childAlignment = TextAnchor.UpperLeft;
                layout.childForceExpandWidth = false;
                layout.childForceExpandHeight = false;
                var tag = SoulUi.Text(row, label, 18, color, TextAlignmentOptions.TopLeft);
                tag.fontStyle = FontStyles.Bold;
                tag.textWrappingMode = TextWrappingModes.NoWrap;
                SoulUi.Layout(tag.gameObject, 84, -1);
                var body = SoulUi.Text(row, text, 20, textColor, TextAlignmentOptions.TopLeft);
                SoulUi.Layout(body.gameObject, -1, -1, 1);
            }
            if (now != null) Row("현재", SoulUi.Good, now, SoulUi.SubText);
            if (next != null) Row(nextLabel, SoulUi.Accent, next, Color.white);
        }

        void PerkDetail(Transform side, SoulPerkDef def)
        {
            int level = Campaign.PerkLevel(def.Perk);
            bool maxed = level >= def.MaxLevel;
            var look = TreeLooks[(int)def.Tree];
            var picture = SoulKit.Tile(side, SoulIconSet.Get(def.Icon), 120, level > 0 ? SoulUi.Accent : look.border, pad: 6);
            SoulKit.Header(side, picture, def.Name, $"{SoulCampaign.TreeNames[(int)def.Tree]} · {level}/{def.MaxLevel}");
            var (now, next) = NowNext(def, level);
            NowNextRows(side, now, next, "다음");
            string block = Campaign.PerkBlock(def.Perk);
            if (block != null && !maxed) SoulSheetKit.Line(side, SoulIconSet.Ui("lock"), block, SoulUi.Bad);
            var perk = def.Perk;
            SoulKit.Action(side, maxed ? "MAX" : "배우기  1", new Color(.2f, .5f, .28f), block == null,
                () => { Message = Campaign.BuyPerk(perk) ? null : Campaign.PerkBlock(perk); Refresh(); }, 72, maxed ? null : SoulIconSet.Get(PointIcon));
        }

        void BuildingDetail(Transform side, SoulBuildingKind kind)
        {
            var building = Campaign.Building(kind);
            int level = Campaign.Level(kind), max = Campaign.MaxLevelOf(kind), cost = Campaign.UpgradeCost(kind);
            var picture = SoulKit.Tile(side, BuildingPicture(building, level), 120, level > 0 ? SoulUi.Accent : TreeLooks[(int)SoulPerkTree.Building].border, pad: 4);
            SoulKit.Header(side, picture, building.Name, level > 0 ? $"Lv.{level}/{max}" : "미건설");
            var (now, next) = NowNext(kind);
            NowNextRows(side, now, next, $"Lv.{level + 1}");
            string block = Campaign.UpgradeBlock(kind);
            if (block != null && cost >= 0) SoulSheetKit.Line(side, SoulIconSet.Ui("lock"), block, SoulUi.Bad);
            bool can = cost >= 0 && Campaign.Gold >= cost && block == null;
            string label = cost < 0 ? "최고 레벨" : level <= 0 ? $"건설  {cost}" : $"강화  {cost}";
            SoulKit.Action(side, label, SoulUi.TabActive, can,
                () => { Message = Campaign.UpgradeBlock(kind) ?? (Campaign.Upgrade(kind) ? null : "금화가 부족합니다"); Refresh(); }, 72, cost >= 0 ? SoulIconSet.Ui("gold") : null);
        }

        // ── the company ──────────────────────────────────────────

        // The company by party (1파티 … then 미편성), parties down in the dungeon too, one party to a row of cards. A click
        // on a card opens its sheet; on the card its 전투 스타일 (top right) and, under the name, 레벨업 when a pick
        // waits, else how far the next level is. Away: picks and style only (gear and souls wait for home).
        void Company(RectTransform body)
        {
            var main = SoulKit.Scroll(body);
            var shown = new HashSet<SoulMercenary>();
            bool first = true;
            // a party to a row: as many columns as seats when they fit, so the row reaches the right edge
            int fit = Mathf.FloorToInt((body.rect.width - 4 + 12) / (CompanyMinWidth + 12));
            companyColumns = fit > 0 ? Mathf.Min(fit, Campaign.PartySize) : 0;
            foreach (var party in Campaign.Parties)
            {
                var members = party.Members.FindAll(Campaign.InCompany);
                if (members.Count == 0) continue;
                var trip = Campaign.TripOf(party);
                string state = trip != null ? SoulUi.Colored($"원정 중 · {trip.Status}", SoulUi.Accent) : "대기";
                CompanyGroup(main, party.Name, $"{members.Count}/{Campaign.PartySize} · {state}", members, ref first);
                shown.UnionWith(members);
            }
            var rest = Campaign.Roster.FindAll(hero => !shown.Contains(hero));
            foreach (var trip in Campaign.Away) rest.AddRange(trip.Party.FindAll(hero => !shown.Contains(hero) && !rest.Contains(hero)));
            if (rest.Count > 0) CompanyGroup(main, "미편성", $"{rest.Count}명", rest, ref first);
        }

        const float CompanyMinWidth = 340, CompanyHeight = 250, CompanyFace = 128, CompanyPad = 10, CompanyTop = 52;
        int companyColumns;

        void CompanyGroup(Transform main, string title, string note, List<SoulMercenary> heroes, ref bool first)
        {
            var head = SoulKit.Section(main, title, note);
            if (first)
            {
                var total = SoulUi.Text(head, $"용병단 {Campaign.HeadCount}/{Campaign.RosterLimit}", 18, SoulUi.SubText, TextAlignmentOptions.BottomRight);
                total.textWrappingMode = TextWrappingModes.NoWrap;
                SoulUi.Layout(total.gameObject, -1, -1);
                first = false;
            }
            var cards = SoulKit.FitGrid(main, CompanyMinWidth, CompanyHeight, 12, companyColumns);
            foreach (var hero in heroes) CompanyCard(cards, hero);
        }

        static readonly StatType[] CompanyStats = { StatType.Strength, StatType.Vitality, StatType.Agility, StatType.Magic, StatType.Will, StatType.Luck };

        void CompanyCard(Transform parent, SoulMercenary hero)
        {
            bool pick = Campaign.LevelOffer(hero) != null;
            var card = SoulUi.Framed("Member", parent, SoulKit.CardBg, pick ? SoulUi.Accent : SoulUi.PanelBorder, pick ? 3 : 2);
            card.GetComponent<Image>().raycastTarget = true;
            SoulUi.Clickable(card.gameObject).onClick.AddListener(() => ShowHero(hero));

            var face = SoulUi.Portrait(card, SoulPortraits.For(hero), CompanyFace, SoulIconSet.Ui("race"), 2.4f, .34f);
            face.anchorMin = face.anchorMax = face.pivot = new Vector2(0, 1);
            face.anchoredPosition = new Vector2(CompanyPad, -CompanyPad);
            face.sizeDelta = new Vector2(CompanyFace, CompanyFace);
            SoulKit.JobBadge(face, hero, 32, Vector2.one);
            HeroVitals(face, hero);
            LevelBadge(face, hero);

            float left = CompanyPad + CompanyFace + 12, faceBottom = -CompanyPad - CompanyFace;
            var style = SoulUi.Button(card, null, SoulUi.TabInactive, () => SoulHeroStylePopup.Open(hero), 22, SoulIconSet.Stat(StatType.Will));
            SoulUi.Place((RectTransform)style.transform, Vector2.one, Vector2.one, new Vector2(-CompanyPad - CompanyTop, -CompanyPad - CompanyTop), new Vector2(-CompanyPad, -CompanyPad));
            var name = SoulUi.Name(card, $"<b>{hero.Name}</b>", Color.white, TextAlignmentOptions.MidlineLeft);
            SoulUi.Place(name.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(left, -CompanyPad - SoulUi.NameHeight), new Vector2(-CompanyPad - CompanyTop - 6, -CompanyPad));
            var job = SoulUi.Text(card, hero.Job, 20, SoulUi.SubText, TextAlignmentOptions.MidlineLeft);
            SoulUi.FitLine(job, 18);
            SoulUi.Place(job.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(left, -CompanyPad - SoulUi.NameHeight - 28), new Vector2(-CompanyPad - CompanyTop - 6, -CompanyPad - SoulUi.NameHeight));

            // under the name, level with the portrait's foot: the pick waiting, or the way to the next level
            var slot = SoulUi.Rect("Level", card);
            SoulUi.Place(slot, new Vector2(0, 1), Vector2.one, new Vector2(left, faceBottom), new Vector2(-CompanyPad, faceBottom + 54));
            if (pick)
            {
                var level = SoulUi.Button(slot, $"레벨업 {hero.PendingLevels}", new Color(.62f, .44f, .1f), () => SoulLevelUpPopup.Open(hero), 22, SoulIconSet.Ui("level"));
                SoulUi.Stretch((RectTransform)level.transform);
            }
            else ExperienceBar(slot, hero);

            var stats = SoulUi.Rect("Stats", card);
            SoulUi.Place(stats, Vector2.zero, Vector2.one, new Vector2(CompanyPad, CompanyPad), new Vector2(-CompanyPad, faceBottom - 8));
            SoulKit.Fit(stats.gameObject, 80, 44, 6, 3);
            var rules = Campaign.Rules;
            foreach (var stat in CompanyStats)
            {
                var box = StatBox(stats, SoulIconSet.Stat(stat), $"{hero.Stats.Total(stat):0.#}", SoulDescribe.StatColor(rules, stat), 44);
                box.GetComponent<Image>().raycastTarget = false; // the whole card is one button
            }
        }

        // 경험치 as a thin bar with its share above it (최고 레벨: full).
        static void ExperienceBar(RectTransform slot, SoulMercenary hero)
        {
            bool max = hero.Level >= SoulMercenary.MaxLevel;
            float share = max ? 1 : Mathf.Clamp01(hero.Experience / (float)Mathf.Max(1, hero.ExperienceToNext));
            var label = SoulUi.Text(slot, max ? "최고 레벨" : $"경험치 {share * 100:0}%", 18, SoulUi.SubText, TextAlignmentOptions.BottomLeft);
            SoulUi.FitLine(label, 16);
            SoulUi.Place(label.rectTransform, Vector2.zero, Vector2.one, new Vector2(0, 16), Vector2.zero);
            var back = SoulUi.Panel("ExpBack", slot, new Color(.26f, .27f, .32f));
            back.raycastTarget = false;
            SoulUi.Place(back.rectTransform, Vector2.zero, new Vector2(1, 0), new Vector2(0, 2), new Vector2(0, 12));
            var bar = SoulUi.Panel("Exp", back.transform, max ? SoulUi.Accent : SoulUi.ManaColor);
            bar.raycastTarget = false;
            SoulUi.Place(bar.rectTransform, Vector2.zero, new Vector2(share, 1), Vector2.zero, Vector2.zero);
        }

        // ── hiring ───────────────────────────────────────────────

        void Hiring(RectTransform body)
        {
            var (mainArea, sideArea) = SoulKit.Split(body, SummaryWidth, Gap);
            var main = SoulKit.Scroll(mainArea);
            var head = SoulKit.Section(main, "고용 후보", $"용병단 {Campaign.HeadCount}/{Campaign.RosterLimit}");
            var reroll = SoulUi.Button(head, $"새로고침  {SoulCampaign.OfferRerollCost}", SoulUi.TabInactive, () =>
            {
                Message = Campaign.RerollOffers() ? null : "금화가 부족합니다";
                Refresh();
            }, 18, SoulIconSet.Ui("gold"));
            foreach (var label in reroll.GetComponentsInChildren<TMP_Text>()) label.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Layout(reroll.gameObject, 250, 34);
            reroll.interactable = Campaign.Gold >= SoulCampaign.OfferRerollCost;
            if (!Campaign.Offers.Contains(pickedOffer)) pickedOffer = Campaign.Offers.Count > 0 ? Campaign.Offers[0] : null;
            var cards = SoulKit.FitGrid(main, CardMinWidth, RosterCardSize.y, 12);
            foreach (var offer in Campaign.Offers)
            {
                var chosen = offer;
                RosterCard(cards, offer.Preview(Campaign.Rules), offer == pickedOffer, () => { pickedOffer = chosen; Message = null; Refresh(); }, $"{offer.Price}", SoulUi.Accent);
            }
            var side = SoulKit.Side(sideArea);
            if (pickedOffer == null) return;
            var shown = pickedOffer;
            var hero = shown.Preview(Campaign.Rules);
            HeroSummary(side, hero, row => HeroActions(row, hero),
                () => SoulHeroPopup.Open(() => Campaign.Offers.Contains(shown) ? shown.Preview(Campaign.Rules) : null, HeroActions));
        }

        // The mercenary popup's buttons: 고용 for a candidate (해고 is the sheet's own, ShowHero).
        void HeroActions(Transform row, SoulMercenary hero)
        {
            var offer = Campaign.Offers.Find(each => each.Preview(Campaign.Rules) == hero);
            if (offer != null)
            {
                bool full = Campaign.HeadCount >= Campaign.RosterLimit, poor = Campaign.Gold < offer.Price;
                string shown = SoulUi.Colored(hero.Name, SoulUi.Accent);
                var hire = SoulUi.Button(row, full ? "정원 초과" : poor ? "금화 부족" : $"고용 {offer.Price}", full || poor ? SoulUi.TabInactive : new Color(.2f, .5f, .28f),
                    () => Confirm("hire", $"정말 고용하시겠습니까?\n<size=24>{shown} · {offer.Price} 금화</size>", () => Message = Campaign.Hire(offer) ? null : "고용할 수 없습니다"),
                    20, SoulIconSet.Ui("gold"));
                hire.interactable = !full && !poor;
                SoulUi.Layout(hire.gameObject, 160, 50);
            }
        }
    }
}
