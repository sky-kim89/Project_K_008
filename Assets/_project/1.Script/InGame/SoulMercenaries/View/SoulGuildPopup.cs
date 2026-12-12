using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SoulMercenaries
{
    // Separate workspaces for formation, the company, recruitment and guild management.
    public sealed partial class SoulGuildPopup : SoulBuildingPopup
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
        protected override bool TabDot(int index) => index == 3 && AnyRaisable();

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

        // Every mercenary tab is one screen: the list, and beside it the one picked from it (780 wide, as in 서고 · 영혼 제단 · 훈련소).
        const float Gap = 12, SideWidth = 780, RailWidth = 220, PartyTabHeight = 104, PartyTop = 86, DividerGap = 28, PartyBarHeight = PartyTop + HeroCardHeight + 32;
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
        void ShowHero(SoulMercenary hero) => SoulHeroPopup.Open(() => Campaign.FindHero(hero.Id), null, true);

        // The parties down the left edge, always the same size; the chosen one's seats and aim on top of the list.
        void Parties(RectTransform body)
        {
            var (work, sideArea) = SoulKit.Split(body, SideWidth, Gap);
            var rail = SoulUi.Rect("PartyRail", work);
            SoulUi.Place(rail, Vector2.zero, new Vector2(0, 1), Vector2.zero, new Vector2(RailWidth, 0));
            var tabs = SoulKit.Scroll(rail);
            foreach (var each in Campaign.Parties) PartyTab(tabs, each);

            var party = EditedParty;
            var center = SoulUi.Rect("Center", work);
            SoulUi.Place(center, Vector2.zero, Vector2.one, new Vector2(RailWidth + Gap, 0), Vector2.zero);
            var bar = SoulUi.Framed("PartyBar", center, SoulKit.CardBg, SoulUi.Accent, 3);
            SoulUi.Place(bar, new Vector2(0, 1), Vector2.one, new Vector2(0, -PartyBarHeight), Vector2.zero);
            SoulTutorialTargets.Mark("guild.party.bar", bar);
            var order = InPartyOrder();
            var hero = Picked(order);
            PartyEditor(bar, party);

            // a line between the party and the roster under it
            var divider = SoulUi.Panel("Divider", center, new Color(SoulUi.SubText.r, SoulUi.SubText.g, SoulUi.SubText.b, .45f)); // light enough to read over the room
            SoulUi.Place(divider.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(8, -PartyBarHeight - DividerGap / 2 - 1), new Vector2(-8, -PartyBarHeight - DividerGap / 2 + 1));
            var rosterArea = SoulUi.Rect("Roster", center);
            SoulUi.Place(rosterArea, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(0, -PartyBarHeight - DividerGap));
            SoulTutorialTargets.Mark("guild.party.roster", rosterArea);
            var main = SoulKit.Scroll(rosterArea);
            var head = SoulKit.Section(main, "용병", $"{Campaign.HeadCount}/{Campaign.RosterLimit}");
            var filters = new[] { "전체", "미편성" };
            for (int i = 0; i < filters.Length; i++)
            {
                int selected = i;
                var button = SoulUi.Button(head, filters[i], rosterFilter == i ? SoulUi.TabActive : SoulUi.TabInactive,
                    () => { rosterFilter = selected; Restart(); }, 20);
                SoulUi.Layout(button.gameObject, 120, 52);
            }
            var cards = SoulKit.FitGrid(main, HeroCardWidth, HeroCardHeight, 10);
            foreach (var one in order)
            {
                var home = Campaign.PartyOf(one);
                if (rosterFilter == 1 && home != null) continue;
                var who = one;
                // the party it is in as the card's tag (green: the party being edited)
                string tag = Campaign.IsAway(one) ? "원정" : home?.Name;
                HeroCard(cards, one, one == picked, () => Pick(who), tag, home == party ? SoulUi.Good : SoulUi.Accent);
            }

            if (hero == null) { SoulKit.Side(sideArea); return; }
            HeroPanel(SoulKit.Side(sideArea), hero);
        }

        // The picked one as 서고 · 영혼 제단 · 훈련소 show it: one line for who it is with the way to its sheet, its 컨디션
        // and wounds, the six main stats, the numbers a party leans on, then its talents · skills · passives as icon tiles.
        void HeroPanel(Transform side, SoulMercenary hero)
        {
            var rules = Campaign.Rules;
            var title = HeroTitleLine(side, hero);
            var more = SoulUi.Button(title, "자세히 보기", SoulUi.TabInactive, () => ShowHero(hero), 20, SoulIconSet.Ui("expand"));
            SoulUi.Layout(more.gameObject, 190, 44);
            string health = ConditionText(hero) + (hero.Wounds > 0 ? "   " + SoulUi.Colored($"부상 {hero.Wounds}", SoulUi.Bad) : "");
            var home = Campaign.PartyOf(hero);
            string where = Campaign.IsAway(hero) ? SoulUi.Colored("원정 중", SoulUi.Accent) : home != null ? SoulUi.Colored(home.Name, SoulUi.Accent) : "미편성";
            var state = SoulUi.Text(side, $"{where}   ·   {health}", 22, SoulUi.SubText, TextAlignmentOptions.MidlineLeft);
            state.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Layout(state.gameObject, -1, 36);

            var mainStats = SoulKit.FitGrid(side, 220, 72, 8, 3);
            foreach (var stat in SoulSheetKit.MainStats) SoulSheetKit.StatTile(mainStats, hero, stat, rules);
            var keys = SoulKit.FitGrid(side, 220, 46, 6, 3); // room for a name on two lines
            foreach (var stat in PartyKeyStats) SoulSheetKit.StatRow(keys, hero, stat, rules);
            SoulSheetKit.Abilities(side, hero, rules, null);
        }

        static readonly StatType[] PartyKeyStats = { StatType.MaxHp, StatType.Attack, StatType.Armor, StatType.SpellPower, StatType.ActionSpeed, StatType.MoveSpeed };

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
            SoulUi.Place(top, new Vector2(0, 1), Vector2.one, new Vector2(16, -PartyTop), new Vector2(-12, -10));
            var line = SoulUi.Horizontal(top.gameObject, 14);
            line.childAlignment = TextAnchor.MiddleLeft;
            line.childForceExpandHeight = false;
            var name = SoulUi.Text(top, party.Name, 32, SoulUi.Accent);
            name.fontStyle = FontStyles.Bold;
            name.textWrappingMode = TextWrappingModes.NoWrap;
            // its width as shown ("Groupe 1" is wider than 파티 1): the line after it starts past it, not under it
            SoulUi.Layout(name.gameObject, Mathf.Ceil(name.GetPreferredValues(SoulUi.Shown(name.text)).x) + 4, -1);
            string state = Campaign.IsAway(party) ? SoulUi.Colored("원정 중", SoulUi.Accent) : $"{party.TargetFloor}층 · {SoulParty.ModeName(party.TargetMode)}";
            var info = SoulUi.Text(top, $"{party.Members.Count}/{Campaign.PartySize}   ·   전투력 {party.Power}   ·   {state}", 22, SoulUi.SubText);
            SoulUi.FitLine(info, 14); // smaller before "…" when translated
            // a long translation folds onto a second line instead of ending in "…"
            info.textWrappingMode = TextWrappingModes.Normal;
            info.maxVisibleLines = 2;
            info.lineSpacing = -20;
            info.fontSizeMin = 13;
            info.overflowMode = TextOverflowModes.Ellipsis;
            SoulUi.Layout(info.gameObject, -1, -1, 1);
            // the picked one in or out, then 파티 설정 (both a little shorter than the row, not filling it)
            var hero = Picked(InPartyOrder());
            if (hero != null) PartyAction(top, hero, party);
            var settings = SoulUi.Button(top, "파티 설정", SoulUi.TabInactive, () => SoulPartyPopup.Open(party), 20, SoulIconSet.Ui("gear"));
            ShortButton(settings, 180);
            SoulTutorialTargets.Mark("guild.party.settings", (RectTransform)settings.transform);

            // all five seats, the same card as the list below: taken, free, or not open yet
            var seats = SoulUi.Rect("Seats", bar);
            SoulUi.Place(seats, Vector2.zero, Vector2.one, new Vector2(12, 12), new Vector2(-12, -PartyTop - 8));
            SoulKit.Fit(seats.gameObject, 120, HeroCardHeight, 10, SoulCampaign.MaxParty);
            for (int i = 0; i < SoulCampaign.MaxParty; i++)
            {
                if (i < party.Members.Count)
                {
                    var member = party.Members[i];
                    HeroCard(seats, member, member == picked, () => Pick(member));
                }
                else
                {
                    bool open = i < Campaign.PartySize;
                    var seat = EmptySeat(seats, SoulIconSet.Ui(open ? "party" : "lock"));
                    if (open) SeatClick(seat, party);
                }
            }
        }

        const float PartyButton = 50;

        // A button on the party's top line, shorter than the line so it has room above and below (SoulUi.Layout would lift
        // it to the touch size, the whole line).
        static void ShortButton(Button button, float width)
        {
            var size = SoulUi.Layout(button.gameObject, width, PartyButton);
            size.minHeight = size.preferredHeight = PartyButton;
        }

        // The picked one in, out, or across from another party: beside 파티 설정 on the party's top line.
        void PartyAction(Transform row, SoulMercenary hero, SoulParty party)
        {
            var from = Campaign.PartyOf(hero);
            bool member = from == party, away = Campaign.IsAway(hero) || Campaign.IsAway(party), full = party.Members.Count >= Campaign.PartySize;
            string label = away ? "원정 중" : member ? $"{party.Name}에서 빼기" : full ? $"{party.Name} 인원 초과" : from != null ? $"{from.Name} → {party.Name}" : $"{party.Name}에 편성";
            var button = SoulKit.Action(row, label, member ? new Color(.45f, .16f, .16f) : new Color(.2f, .5f, .28f), !away && (member || !full),
                () => ToggleMember(hero, party), PartyButton, SoulIconSet.Ui("party"));
            ShortButton(button, 230);
        }

        // A free seat: a click seats the picked mercenary there (when it is not in this party already).
        void SeatClick(RectTransform seat, SoulParty party)
        {
            seat.GetComponent<Image>().raycastTarget = true;
            SoulUi.Clickable(seat.gameObject).onClick.AddListener(() =>
            {
                var hero = picked != null ? Campaign.FindHero(picked.Id) : null;
                if (hero == null || party.Members.Contains(hero) || Campaign.IsAway(hero) || Campaign.IsAway(party)) return;
                ToggleMember(hero, party);
                Refresh();
            });
        }

        void ToggleMember(SoulMercenary hero, SoulParty party)
        {
            if (party.Members.Contains(hero)) Campaign.Assign(hero, null);
            else if (!Campaign.Assign(hero, party)) { Message = $"{party.Name} 인원 초과"; Refresh(); return; }
            Message = null;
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

        // ── guild management: three lines — 운영 · 성장 and 건물 (the buildings), all raised with gold ──

        const float ManageHeadHeight = 76, ManageSide = 520, TreeGap = 14, TreeFoot = 64, TreePad = 12, BadgeHeight = 36;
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
            // the three lines take the whole height; the gold sits on top of the side panel
            var (main, sideArea) = SoulKit.Split(body, ManageSide, Gap);
            if (pickedPerk == null && pickedBuilding == null) PickFirst(); // before the nodes, so the picked one is drawn picked

            // each line as wide as its columns (운영 has five), so every cell — and the one node size for all three
            // lines, small enough in its cell that the lines between rows show — is the same
            int trees = SoulCampaign.TreeNames.Length, columns = 0;
            for (int t = 0; t < trees; t++) columns += SoulCampaign.ColumnsOf((SoulPerkTree)t);
            float width = body.rect.width - ManageSide - Gap, height = body.rect.height;
            float cellWidth = (width - (trees - 1) * TreeGap - trees * 2 * TreePad) / columns;
            float cellHeight = (height - TreeFoot - 2 * TreePad) / SoulCampaign.TreeRows;
            float node = width > 0 && height > 0 ? Mathf.Clamp(Mathf.Min(cellWidth * .62f, cellHeight * .58f), 48, 104) : 84;
            float share = (width - (trees - 1) * TreeGap - trees * 2 * TreePad) / Mathf.Max(1, width); // the cells' part of the width
            float left = 0;
            for (int t = 0; t < trees; t++)
            {
                // a line's part: its pads and its gap shares, then its cells
                float part = (2 * TreePad + (trees - 1) * TreeGap / (float)trees) / Mathf.Max(1, width) + share * SoulCampaign.ColumnsOf((SoulPerkTree)t) / columns;
                var panel = SoulUi.Rect("Tree", main);
                SoulUi.Place(panel, new Vector2(left, 0), new Vector2(left + part, 1), new Vector2(t * TreeGap / (float)trees, 0), new Vector2((t + 1 - trees) * TreeGap / (float)trees, 0));
                left += part;
                Tree(panel, (SoulPerkTree)t, node, Mathf.Min(width / trees, height));
            }

            SoulTutorialTargets.Mark("guild.trees", main);
            // 배우기 / 강화 pinned under the panel's scroll, as in 서고 · 영혼 제단 · 훈련소
            var wallet = SoulUi.Rect("Wallet", sideArea);
            SoulUi.Place(wallet, new Vector2(0, 1), Vector2.one, new Vector2(0, -ManageHeadHeight), Vector2.zero);
            ManagementHead(wallet);
            var detail = SoulUi.Rect("Detail", sideArea);
            SoulUi.Place(detail, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(0, -ManageHeadHeight - Gap));
            var side = SoulKit.Side(detail, 64, out var foot);
            if (pickedBuilding is SoulBuildingKind kind) BuildingDetail(side, foot, kind);
            else if (pickedPerk is SoulPerk perk) PerkDetail(side, foot, SoulCampaign.PerkDef(perk));
        }

        // Something in 길드 관리 that can be raised right now (the same nodes that carry a red dot).
        bool AnyRaisable()
        {
            foreach (var def in SoulCampaign.PerkDefs)
                if (PerkShown(def) && Campaign.PerkBlock(def.Perk) == null) return true;
            foreach (var slot in SoulCampaign.BuildingSlots)
                if (Campaign.InVillage(slot.kind) && (slot.kind != SoulBuildingKind.Alchemy || Campaign.AlchemyShown) && CanRaise(slot.kind)) return true;
            return false;
        }

        bool PerkShown(SoulPerkDef def) => def.NeedLevels == null || def.Building != SoulBuildingKind.Alchemy || Campaign.AlchemyShown;

        bool CanRaise(SoulBuildingKind kind)
        {
            int cost = Campaign.UpgradeCost(kind);
            return cost >= 0 && Campaign.Gold >= cost && Campaign.UpgradeBlock(kind) == null;
        }

        void PickFirst()
        {
            var open = System.Array.Find(SoulCampaign.PerkDefs, d => Campaign.PerkBlock(d.Perk) == null);
            pickedPerk = (open ?? SoulCampaign.PerkDefs[0]).Perk;
        }

        // The gold (the guild's level is in the popup's title).
        void ManagementHead(RectTransform area)
        {
            var head = SoulUi.Panel("BuildingManagement", area, SoulUi.HeaderBg, true).rectTransform;
            SoulUi.Stretch(head);
            var row = SoulUi.Horizontal(head.gameObject, 10);
            row.padding = new RectOffset(10, 10, 8, 8);
            row.childAlignment = TextAnchor.MiddleLeft;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = false;

            var gold = SoulUi.Chip(head, SoulIconSet.Ui("gold"), $"{Campaign.Gold:N0}", SoulUi.Accent, 56);
            SoulUi.Layout(gold.gameObject, -1, 56, 1);
            gold.GetComponent<Image>().raycastTarget = false;
        }

        // One line: a tinted panel with its emblem faint behind, the tech lines, the nodes on a 4×6 grid (건물: the
        // buildings), and at its foot its name.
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
            var foot = SoulUi.Text(frame, SoulCampaign.TreeNames[(int)tree], 30, look.glow, TextAlignmentOptions.MidlineLeft);
            foot.fontStyle = FontStyles.Bold;
            foot.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Place(foot.rectTransform, Vector2.zero, new Vector2(1, 0), new Vector2(24, 6), new Vector2(-24, TreeFoot));

            var grid = SoulUi.Rect("Grid", frame);
            SoulUi.Place(grid, Vector2.zero, Vector2.one, new Vector2(TreePad, TreeFoot), new Vector2(-TreePad, -TreePad));
            if (buildings)
            {
                foreach (var slot in SoulCampaign.BuildingSlots)
                {
                    // 연금술 공방 before it opens: there, locked (it says what opens it), not missing
                    bool locked = slot.kind == SoulBuildingKind.Alchemy && !Campaign.AlchemyShown && Campaign.HasBuilding(slot.kind);
                    if (Campaign.InVillage(slot.kind) || locked) Place(BuildingTile(grid, slot.kind, node * 1.25f, look.glow, locked), Cell(slot.row, slot.column), node * 1.25f);
                }
                return;
            }
            // (연금술 공방's nodes only once the workshop opens, as the building itself)
            var defs = System.Array.FindAll(SoulCampaign.PerkDefs, d => d.Tree == tree && PerkShown(d));
            int columns = SoulCampaign.ColumnsOf(tree);
            foreach (var def in defs)
                if (def.Requires is SoulPerk need)
                {
                    var above = SoulCampaign.PerkDef(need);
                    TechLine(grid, Cell(above.Row, above.Column, columns), Cell(def.Row, def.Column, columns), node, Campaign.PerkLevel(need) >= SoulCampaign.FullRank(above) ? look.glow : DimLine);
                }
            foreach (var def in defs) Place(SoulTutorialTargets.Mark("guild.perk." + def.Perk, PerkTile(grid, def, node, look.glow)), Cell(def.Row, def.Column, columns), node);
        }

        static readonly Color DimLine = new Color(.62f, .64f, .72f, 1f), LineEdge = new Color(0, 0, 0, .75f);
        static Vector2 Cell(float row, float column, int columns = SoulCampaign.TreeColumns) => new Vector2((column + .5f) / columns, 1 - (row + .5f) / SoulCampaign.TreeRows);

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
            bool maxed = level >= Campaign.PerkMax(def), chosen = pickedPerk == def.Perk;
            string block = Campaign.PerkBlock(def.Perk);
            bool open = !maxed && (block == null || block == SoulCampaign.GoldShort);
            Color border = chosen ? Color.white : maxed ? SoulUi.Accent : level > 0 ? SoulUi.Good : open ? glow : new Color(.26f, .27f, .33f);
            Color tint = level > 0 ? Color.white : open ? new Color(.62f, .64f, .7f) : new Color(.3f, .31f, .35f);
            var perk = def.Perk;
            var tile = NodeFrame(parent, SoulIconSet.Get(def.Icon), size, border, chosen, tint, $"{level}/{Campaign.PerkMax(def)}",
                maxed ? SoulUi.Accent : level > 0 ? SoulUi.Good : SoulUi.SubText, () => { pickedPerk = perk; pickedBuilding = null; Message = null; Refresh(); });
            if (block == null) SoulKit.NoticeDot(tile, Mathf.Clamp(size * .26f, 16, 26));
            if (!Application.isMobilePlatform) SoulTooltip.Attach(tile, SoulIconSet.Get(def.Icon), def.Name, () => PerkLines(def));
            return tile;
        }

        // A building's node: its picture at its level, Lv. on the badge; bright when it can be raised now.
        RectTransform BuildingTile(Transform parent, SoulBuildingKind kind, float size, Color glow, bool locked = false)
        {
            var building = Campaign.Building(kind);
            int level = Campaign.Level(kind), max = Campaign.MaxLevelOf(kind);
            bool can = !locked && CanRaise(kind), chosen = pickedBuilding == kind;
            Color border = chosen ? Color.white : can ? glow : level >= max ? SoulUi.Accent : level > 0 ? SoulUi.Good : new Color(.26f, .27f, .33f);
            var tile = NodeFrame(parent, BuildingPicture(building, level), size, border, chosen, level > 0 ? Color.white : new Color(.45f, .45f, .5f),
                locked ? "잠김" : level > 0 ? $"Lv.{level}" : "미건설", level >= max ? SoulUi.Accent : level > 0 ? Color.white : SoulUi.SubText,
                () => { pickedBuilding = kind; pickedPerk = null; Message = null; Refresh(); }, 4);
            if (can) SoulKit.NoticeDot(tile, Mathf.Clamp(size * .22f, 16, 26));
            if (!Application.isMobilePlatform) SoulTooltip.Attach(tile, BuildingPicture(building, level), building.Name, () => BuildingLines(kind));
            return tile;
        }

        static Sprite BuildingPicture(SoulBuildingDef building, int level)
            => building.Sprites != null && building.Sprites.Length > 0 ? building.Sprites[Mathf.Clamp(Mathf.Max(1, level), 0, building.Sprites.Length - 1)] : null;

        // ── now and next: all a tooltip or the side panel says ──

        // (what it gives now, what the next rank gives — null when there is none)
        (string now, string next) NowNext(SoulPerkDef def, int level)
            => (level > 0 ? def.Effects[level - 1] : null, level < Campaign.PerkMax(def) ? def.Effects[level] : null);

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
            int cost = Campaign.NextPerkCost(def.Perk);
            var lines = new List<SoulLine> { new SoulLine(SoulIconSet.Ui("gold"), "") { Price = cost >= 0 ? $"{cost}" : "", Times = $"{level}/{Campaign.PerkMax(def)}" } };
            lines.AddRange(NowNextLines(now, next, "다음"));
            string block = Campaign.PerkBlock(def.Perk);
            if (block != null && next != null && block != SoulCampaign.GoldShort) lines.Add(new SoulLine(null, SoulUi.Colored(block, SoulUi.Bad)));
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
                var tag = SoulUi.Text(row, label, 22, color, TextAlignmentOptions.TopLeft);
                tag.fontStyle = FontStyles.Bold;
                tag.textWrappingMode = TextWrappingModes.NoWrap;
                SoulUi.Layout(tag.gameObject, 96, -1);
                var body = SoulUi.Text(row, text, 24, textColor, TextAlignmentOptions.TopLeft);
                SoulUi.Layout(body.gameObject, -1, -1, 1);
            }
            if (now != null) Row("현재", SoulUi.Good, now, SoulUi.SubText);
            if (next != null) Row(nextLabel, SoulUi.Accent, next, Color.white);
        }

        void PerkDetail(Transform side, Transform foot, SoulPerkDef def)
        {
            int level = Campaign.PerkLevel(def.Perk);
            bool maxed = level >= Campaign.PerkMax(def);
            var look = TreeLooks[(int)def.Tree];
            DetailHead(side, SoulIconSet.Get(def.Icon), 8, level > 0 ? SoulUi.Accent : look.border, def.Name,
                SoulUi.Colored(SoulCampaign.TreeNames[(int)def.Tree], look.glow), $"{level}/{Campaign.PerkMax(def)}", maxed ? SoulUi.Accent : level > 0 ? SoulUi.Good : SoulUi.SubText);
            var (now, next) = NowNext(def, level);
            NowNextRows(side, now, next, "다음");
            string block = Campaign.PerkBlock(def.Perk);
            if (block != null && !maxed && block != SoulCampaign.GoldShort) SoulSheetKit.Line(side, SoulIconSet.Ui("lock"), block, SoulUi.Bad);
            var perk = def.Perk;
            int cost = Campaign.NextPerkCost(perk);
            var buy = maxed
                ? SoulKit.Action(foot, "MAX", SoulUi.TabInactive, false, null, 64)
                : PriceButton(foot, "배우기", cost, Campaign.Gold >= cost, block == null ? SoulUi.TabActive : SoulUi.TabInactive,
                    () => { Message = Campaign.BuyPerk(perk) ? null : Campaign.PerkBlock(perk); Refresh(); }, 24, out _, out _, out _);
            buy.interactable = block == null;
            SoulUi.Layout(buy.gameObject, -1, 64, 1);
            SoulTutorialTargets.Mark("guild.buy." + perk, buy); // (the picked node's: the tutorial waits for 파티 정원's)
        }

        void BuildingDetail(Transform side, Transform foot, SoulBuildingKind kind)
        {
            var building = Campaign.Building(kind);
            int level = Campaign.Level(kind), max = Campaign.MaxLevelOf(kind), cost = Campaign.UpgradeCost(kind);
            var look = TreeLooks[(int)SoulPerkTree.Building];
            DetailHead(side, BuildingPicture(building, level), 4, level > 0 ? SoulUi.Accent : look.border, building.Name,
                SoulUi.Colored(SoulCampaign.TreeNames[(int)SoulPerkTree.Building], look.glow), level > 0 ? $"Lv.{level}/{max}" : "미건설",
                level >= max ? SoulUi.Accent : level > 0 ? Color.white : SoulUi.SubText);
            var (now, next) = NowNext(kind);
            NowNextRows(side, now, next, $"Lv.{level + 1}");
            string block = Campaign.UpgradeBlock(kind);
            if (block != null && cost >= 0) SoulSheetKit.Line(side, SoulIconSet.Ui("lock"), block, SoulUi.Bad);
            bool can = cost >= 0 && Campaign.Gold >= cost && block == null;
            string word = cost < 0 ? "최고 레벨" : level <= 0 ? "건설" : $"Lv.{level + 1} 강화";
            var upgrade = cost < 0
                ? SoulKit.Action(foot, word, SoulUi.TabInactive, false, null, 64)
                : PriceButton(foot, word, cost, Campaign.Gold >= cost, can ? SoulUi.TabActive : SoulUi.TabInactive,
                    () => { Message = Campaign.UpgradeBlock(kind) ?? (Campaign.Upgrade(kind) ? null : "금화가 부족합니다"); Refresh(); }, 24, out _, out _, out _);
            upgrade.interactable = can;
            SoulUi.Layout(upgrade.gameObject, -1, 64, 1);
        }

        // The picked node at the panel's top: its picture, the name big, under it the line it sits in and its rank.
        static void DetailHead(Transform side, Sprite picture, float pad, Color frame, string name, string line, string rank, Color rankColor)
        {
            const float size = 112;
            var head = SoulUi.Row(side, size, 16);
            var tile = SoulKit.Tile(head, picture, size, frame, pad: pad);
            SoulUi.Layout(tile.gameObject, size, size);
            var texts = SoulUi.Rect("Texts", head);
            SoulUi.Vertical(texts.gameObject, 4).childAlignment = TextAnchor.MiddleLeft;
            SoulUi.Layout(texts.gameObject, -1, size, 1);
            var title = SoulUi.Text(texts, $"<b>{name}</b>", 32, Color.white, TextAlignmentOptions.MidlineLeft);
            SoulUi.FitLine(title, 26);
            SoulUi.Layout(title.gameObject, -1, 46);
            var sub = SoulUi.Text(texts, $"{line}   {SoulUi.Colored($"<b>{rank}</b>", rankColor)}", 22, SoulUi.SubText, TextAlignmentOptions.MidlineLeft);
            sub.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Layout(sub.gameObject, -1, 36);
            SoulUi.Layout(SoulUi.Rect("Gap", side).gameObject, -1, 6);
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
            // a party to a row: five columns (a full party) from the start, when they fit
            int fit = Mathf.FloorToInt((body.rect.width - 4 + 12) / (CompanyMinWidth + 12));
            companyColumns = fit > 0 ? Mathf.Min(fit, SoulCampaign.MaxParty) : 0;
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
            var card = SoulUi.Framed("Member", parent, SoulKit.CardBg, pick ? SoulUi.TabActive : SoulUi.PanelBorder, pick ? 3 : 2);
            card.GetComponent<Image>().raycastTarget = true;
            SoulUi.Clickable(card.gameObject).onClick.AddListener(() => ShowHero(hero));

            var face = SoulUi.Portrait(card, SoulPortraits.For(hero), CompanyFace, SoulIconSet.Ui("race"), 2.4f, .34f);
            face.anchorMin = face.anchorMax = face.pivot = new Vector2(0, 1);
            face.anchoredPosition = new Vector2(CompanyPad, -CompanyPad);
            face.sizeDelta = new Vector2(CompanyFace, CompanyFace);
            SoulKit.JobBadge(face, hero, 32);
            HeroVitals(face, hero);

            float left = CompanyPad + CompanyFace + 12, faceBottom = -CompanyPad - CompanyFace;
            var style = SoulUi.Button(card, null, SoulUi.TabInactive, () => SoulHeroStylePopup.Open(hero), 22, SoulIconSet.Stat(StatType.Will));
            SoulUi.Place((RectTransform)style.transform, Vector2.one, Vector2.one, new Vector2(-CompanyPad - CompanyTop, -CompanyPad - CompanyTop), new Vector2(-CompanyPad, -CompanyPad));
            var name = SoulUi.Name(card, $"<b>{hero.Name}</b>", Color.white, TextAlignmentOptions.MidlineLeft);
            SoulUi.Place(name.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(left, -CompanyPad - SoulUi.NameHeight), new Vector2(-CompanyPad - CompanyTop - 6, -CompanyPad));
            // the level beside the job (on the portrait it ran into the job badge); gold while a pick waits
            var job = SoulUi.Text(card, $"{hero.Job} · {SoulUi.Colored(hero.LevelText, hero.PendingLevels > 0 ? SoulUi.Accent : Color.white)}", 20, SoulUi.SubText, TextAlignmentOptions.MidlineLeft);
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
                var box = StatBox(stats, SoulIconSet.Stat(stat), $"{hero.Stats.Total(stat):0}", SoulDescribe.StatColor(rules, stat), 44);
                box.GetComponent<Image>().raycastTarget = false; // the whole card is one button
            }
        }

        // 경험치 as a thin bar with its share above it (최고 레벨: full).
        static void ExperienceBar(RectTransform slot, SoulMercenary hero)
        {
            bool max = hero.ExperienceToNext <= 0;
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

        // Left: the candidates one to a line, a shop's list with its tags (추천 first), under a bar (고용 후보 N · 용병단 head count · 새로고침), a tap only picks one.
        // Right: the picked one as its sheet shows it (SoulSheetKit): who it is, its story, the six main stats across,
        // the key numbers and the gear it brings | talents · skills · passives; 고용 with its price and 세부 스탯 at the
        // heading's right end.
        const float HireListWidth = 870, HireBar = 80, CandidateHeight = 132, CandidateFace = 108, CandidatePad = 12, CandidateStat = 36, CandidatePrice = 170;
        const float HirePad = 18, HireHead = 172, HireFace = 160, HireButtons = 270, HireGap = 12, HireSplit = .6f;
        static readonly Color HireColor = new Color(.2f, .5f, .28f);

        static readonly StatType[] HireKeyStats =
        {
            StatType.MaxHp, StatType.MaxStamina, StatType.MaxMp, StatType.Attack, StatType.Armor, StatType.ActionSpeed,
            StatType.MoveSpeed, StatType.Accuracy, StatType.Evasion, StatType.PhysicalResist, StatType.MagicResist, StatType.SpellPower,
            StatType.CritChance, StatType.CritDamage,
        };

        void Hiring(RectTransform body)
        {
            if (!Campaign.Offers.Contains(pickedOffer)) pickedOffer = Campaign.Offers.Count > 0 ? Campaign.Offers[0] : null;

            var bar = SoulUi.Rect("Bar", body);
            SoulUi.Place(bar, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -HireBar), new Vector2(HireListWidth, 0));
            HiringBar(bar);
            var area = SoulUi.Rect("Candidates", body);
            SoulUi.Place(area, Vector2.zero, new Vector2(0, 1), Vector2.zero, new Vector2(HireListWidth, -HireBar - 8));
            var cards = SoulKit.FitGrid(SoulKit.Scroll(area), 600, CandidateHeight, 12, 1);
            SoulTutorialTargets.Mark("guild.hire.list", area);
            foreach (var (offer, tags) in TaggedOffers()) CandidateRow(cards, offer, tags);

            var pane = SoulUi.Framed("Sheet", body, SoulKit.CardBg, SoulUi.PanelBorder, 2);
            SoulUi.Place(pane, Vector2.zero, Vector2.one, new Vector2(HireListWidth + Gap, 0), Vector2.zero);
            if (pickedOffer != null) CandidateSheet(pane, pickedOffer);
        }

        void HiringBar(RectTransform bar)
        {
            var row = SoulUi.Horizontal(bar.gameObject, 12);
            row.childAlignment = TextAnchor.MiddleLeft;
            row.childForceExpandHeight = false;
            row.padding = new RectOffset(6, 12, 0, 0);
            var title = SoulUi.Text(bar, $"<b>고용 후보</b>  <color=#{SoulUi.Hex(SoulUi.SubText)}>{Campaign.Offers.Count}</color>", 23, SoulUi.SectionLbl);
            title.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Layout(title.gameObject, -1, -1, 1);
            bool full = Campaign.HeadCount >= Campaign.RosterLimit;
            SoulUi.Chip(bar, SoulIconSet.Ui("party"), $"용병단 {Campaign.HeadCount}/{Campaign.RosterLimit}", full ? SoulUi.Bad : Color.white, 56);
            var reroll = SoulUi.Button(bar, $"새로고침  {SoulCampaign.OfferRerollCost}", SoulUi.TabActive, () =>
            {
                Message = Campaign.RerollOffers() ? null : "금화가 부족합니다";
                Refresh();
            }, 20, SoulIconSet.Ui("gold"));
            foreach (var label in reroll.GetComponentsInChildren<TMP_Text>()) label.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Layout(reroll.gameObject, 250, SoulUi.TouchSize);
            reroll.interactable = Campaign.Gold >= SoulCampaign.OfferRerollCost;
        }

        // ── the shop's tags ──
        // 추천: the most stats for the price (the six main stats added up, over the price), one — two in a list of 8 or
        // more — and listed first; 최고 능력: the most stats whatever the price; 새 직업: a job nobody in the company has.
        static readonly Color ValueTag = SoulUi.Accent, StrongTag = new Color(.96f, .52f, .44f), NewJobTag = new Color(.5f, .76f, 1f);

        static float HirePower(SoulMercenary hero)
        {
            float sum = 0;
            foreach (var stat in SoulSheetKit.MainStats) sum += hero.Stats.Total(stat);
            return sum;
        }

        float HireValue(SoulHireOffer offer) => HirePower(offer.Preview(Campaign.Rules)) / Mathf.Max(1, offer.Price);

        // The offers in the order shown (추천 first) with each one's tags.
        List<(SoulHireOffer offer, List<(string text, Color color)> tags)> TaggedOffers()
        {
            var offers = Campaign.Offers;
            var tags = new Dictionary<SoulHireOffer, List<(string text, Color color)>>();
            foreach (var offer in offers) tags[offer] = new List<(string text, Color color)>();
            var byValue = new List<SoulHireOffer>(offers);
            byValue.Sort((a, b) => HireValue(b).CompareTo(HireValue(a)));
            var picks = byValue.GetRange(0, Mathf.Min(byValue.Count, offers.Count >= 8 ? 2 : 1));
            foreach (var offer in picks) tags[offer].Add(("추천", ValueTag));
            SoulHireOffer strongest = null;
            float most = float.MinValue;
            foreach (var offer in offers)
            {
                float power = HirePower(offer.Preview(Campaign.Rules));
                if (power > most) { most = power; strongest = offer; }
            }
            if (strongest != null) tags[strongest].Add(("최고 능력", StrongTag));
            var jobs = new HashSet<string>();
            foreach (var hero in Campaign.Roster) jobs.Add(hero.Job);
            foreach (var trip in Campaign.Away) foreach (var hero in trip.Party) jobs.Add(hero.Job);
            foreach (var offer in offers) if (!jobs.Contains(offer.Preview(Campaign.Rules).Job)) tags[offer].Add(("새 직업", NewJobTag));
            // 경력 용병: its career talent by name
            foreach (var offer in offers) if (offer.Career != null) tags[offer].Add((offer.Career.Name, SoulDescribe.TalentColor(SoulTalentKind.Career)));
            // 숨은 재능: the talent its job never has, by name
            foreach (var offer in offers) if (offer.Hidden != null) tags[offer].Add((offer.Hidden.Name, SoulDescribe.TalentColor(offer.Hidden.Kind)));

            var shown = new List<(SoulHireOffer offer, List<(string text, Color color)> tags)>();
            foreach (var offer in picks) shown.Add((offer, tags[offer]));
            foreach (var offer in offers) if (!picks.Contains(offer)) shown.Add((offer, tags[offer]));
            return shown;
        }

        // A short word on a coloured pill (dark letters).
        static void TagPill(Transform row, string text, Color color)
        {
            var pill = SoulUi.Panel("Tag", row, color, true);
            pill.raycastTarget = false;
            var label = SoulUi.Text(pill.transform, $"<b>{text}</b>", 16, new Color(.09f, .07f, .05f), TextAlignmentOptions.Center);
            label.fontSize = 20;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Stretch(label.rectTransform);
            SoulUi.Layout(pill.gameObject, label.GetPreferredValues(SoulUi.Shown(label.text)).x + 24, 32);
        }

        // A candidate on its own line, like a shop's goods: portrait | the name and its tags, race · job · level, the six
        // main stats | the price (red: more than the gold). A tap picks it; nothing is bought from the list.
        void CandidateRow(Transform parent, SoulHireOffer offer, List<(string text, Color color)> tags)
        {
            var rules = Campaign.Rules;
            var hero = offer.Preview(rules);
            bool selected = offer == pickedOffer, pick = tags.Exists(tag => tag.color == ValueTag);
            var card = SoulUi.Framed("Candidate", parent, selected ? SoulUi.SelectedBg : SoulKit.CardBg,
                selected ? SoulUi.TabActive : pick ? new Color(.55f, .45f, .22f) : SoulUi.PanelBorder, selected ? 3 : 2);
            card.GetComponent<Image>().raycastTarget = true;
            SoulUi.Clickable(card.gameObject).onClick.AddListener(() => { pickedOffer = offer; Message = null; Refresh(); });

            var face = SoulUi.Portrait(card, SoulPortraits.For(hero), CandidateFace, SoulIconSet.Ui("race"), 2.4f, .34f);
            face.anchorMin = face.anchorMax = face.pivot = new Vector2(0, .5f);
            face.anchoredPosition = new Vector2(CandidatePad, 0);
            face.sizeDelta = new Vector2(CandidateFace, CandidateFace);
            SoulKit.JobBadge(face, hero, 30);

            // the price is plain words beside the name (no box: nothing is bought from the list); the line below and
            // the stats take the whole width
            float left = CandidatePad + CandidateFace + 16, right = -CandidatePad - CandidatePrice - 12;
            // the name and its tags
            var head = SoulUi.Rect("Head", card);
            SoulUi.Place(head, new Vector2(0, 1), Vector2.one, new Vector2(left, -CandidatePad - SoulUi.NameHeight), new Vector2(right, -CandidatePad));
            var line = SoulUi.Horizontal(head.gameObject, 10);
            line.childAlignment = TextAnchor.MiddleLeft;
            line.childForceExpandHeight = false;
            var name = SoulUi.Name(head, $"<b>{hero.Name}</b>", Color.white, TextAlignmentOptions.MidlineLeft);
            SoulUi.Layout(name.gameObject, -1, SoulUi.NameHeight);
            foreach (var (text, color) in tags) TagPill(head, text, color);

            var about = SoulUi.Text(card, $"{hero.Race.Id} {hero.Job} · {hero.LevelText}", 18, SoulUi.SubText, TextAlignmentOptions.MidlineLeft);
            about.fontSize = 24;
            SoulUi.FitLine(about, 20);
            about.overflowMode = TextOverflowModes.Ellipsis;
            float below = CandidatePad + SoulUi.NameHeight + 2;
            SoulUi.Place(about.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(left, -below - 32), new Vector2(-CandidatePad, -below));

            var stats = SoulUi.Rect("Stats", card);
            SoulUi.Place(stats, Vector2.zero, new Vector2(1, 0), new Vector2(left, CandidatePad), new Vector2(-CandidatePad, CandidatePad + CandidateStat));
            SoulKit.Fit(stats.gameObject, 64, CandidateStat, 8, SoulSheetKit.MainStats.Length);
            // no tooltips: the whole line is one button (a tooltip would take the touch); whole numbers (the sheet has the rest)
            foreach (var stat in SoulSheetKit.MainStats)
                StatBox(stats, SoulIconSet.Stat(stat), $"{hero.Stats.Total(stat):0}", SoulDescribe.StatColor(rules, stat), CandidateStat).GetComponent<Image>().raycastTarget = false;

            // the price, top right on the name's line
            var price = SoulUi.Rect("Price", card);
            SoulUi.Place(price, Vector2.one, Vector2.one, new Vector2(-CandidatePad - CandidatePrice, -CandidatePad - SoulUi.NameHeight), new Vector2(-CandidatePad, -CandidatePad));
            var row = SoulUi.Horizontal(price.gameObject, 6);
            row.childAlignment = TextAnchor.MiddleRight;
            row.childForceExpandHeight = false;
            SoulUi.Icon(price, SoulIconSet.Ui("gold"), 32);
            var amount = SoulUi.Text(price, $"<b>{offer.Price:N0}</b>", 28, Campaign.Gold >= offer.Price ? SoulUi.Accent : SoulUi.Bad);
            amount.fontSize = 28;
            amount.textWrappingMode = TextWrappingModes.NoWrap;
        }

        // The picked candidate, laid out like the mercenary sheet; every tile keeps its tooltip.
        void CandidateSheet(RectTransform pane, SoulHireOffer offer)
        {
            var rules = Campaign.Rules;
            var hero = offer.Preview(rules);
            var recruit = hero.Recruit;
            var inner = SoulUi.Rect("Inner", pane);
            SoulUi.Stretch(inner, HirePad);
            float width = inner.rect.width;

            // who it is (the portrait's tooltip: its nature)
            var face = SoulUi.Portrait(inner, SoulPortraits.For(hero), HireFace, SoulIconSet.Ui("race"), 2.6f, .38f);
            SoulUi.Place(face, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -HireFace), new Vector2(HireFace, 0));
            SoulKit.JobBadge(face, hero, 44);
            SoulTooltip.Attach(face, SoulIconSet.Stat(StatType.Will), "성향 · " + SoulTemper.Name(hero.Nature), () => SoulDescribe.NatureLines(hero, null));

            var texts = SoulUi.Rect("Identity", inner);
            SoulUi.Place(texts, new Vector2(0, 1), Vector2.one, new Vector2(HireFace + 22, -HireHead), new Vector2(-HireButtons - 20, 0));
            SoulUi.Vertical(texts.gameObject, 2);
            string title = recruit != null && !string.IsNullOrEmpty(recruit.Title) ? $"  <size=70%>{SoulUi.Colored(recruit.Title, SoulUi.Accent)}</size>" : "";
            var name = SoulUi.Text(texts, $"<b>{hero.Name}</b>{title}", 36, Color.white);
            SoulUi.FitLine(name, 30);
            var lines = new List<(string text, Color color)>
            {
                ($"{hero.Race.Id} · {hero.Job} · {hero.LevelText} · {SoulTemper.Name(hero.Nature)}", SoulUi.SubText),
                (SoulDescribe.AptitudeText(hero), SoulUi.SubText),
            };
            if (recruit != null && !string.IsNullOrEmpty(recruit.Concept)) lines.Add((recruit.Concept, SoulKit.NatureColor));
            foreach (var (text, color) in lines)
            {
                var line = SoulUi.Text(texts, text, 22, color);
                // the grades line runs long translated ("Blessures … · Fatigue … · Croissance …"): it shrinks to fit
                //   rather than ending in "…" ("…" stays the last resort)
                SoulUi.FitLine(line, 14);
                line.overflowMode = TextOverflowModes.Ellipsis;
            }

            // 고용 (the gold icon and its price, red when short, or 정원 초과, under the word) over 세부 스탯
            bool full = Campaign.HeadCount >= Campaign.RosterLimit, poor = Campaign.Gold < offer.Price;
            bool blocked = full || poor;
            string shown = SoulUi.Colored(hero.Name, SoulUi.Accent);
            var hire = SoulUi.Button(inner, null, blocked ? SoulUi.TabInactive : HireColor,
                () => Confirm("hire", $"정말 고용하시겠습니까?\n<size=24>{shown} · {offer.Price:N0} 금화</size>", () => Message = Campaign.Hire(offer) ? null : "고용할 수 없습니다"), 26);
            hire.interactable = !blocked;
            SoulTutorialTargets.Mark("guild.hire.button", hire);
            var stack = SoulUi.Rect("Stack", hire.transform.Find("Content"));
            SoulUi.Vertical(stack.gameObject, 0, 0, false).childAlignment = TextAnchor.MiddleCenter;
            var word = SoulUi.Text(stack, "<b>고용</b>", 30, Color.white, TextAlignmentOptions.Center);
            word.textWrappingMode = TextWrappingModes.NoWrap;
            var cost = SoulUi.Rect("Cost", stack);
            var costRow = SoulUi.Horizontal(cost.gameObject, 6);
            costRow.childAlignment = TextAnchor.MiddleCenter;
            costRow.childForceExpandHeight = false;
            if (!full) SoulUi.Icon(cost, SoulIconSet.Ui("gold"), 28);
            var costText = SoulUi.Text(cost, full ? "정원 초과" : $"<b>{offer.Price:N0}</b>", 24, full || poor ? SoulUi.Bad : SoulUi.Accent, TextAlignmentOptions.Center);
            costText.fontSize = 24;
            costText.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Place((RectTransform)hire.transform, Vector2.one, Vector2.one, new Vector2(-HireButtons, -HireHead + SoulUi.TouchSize + 8), Vector2.zero);
            var more = SoulUi.Button(inner, "세부 스탯", SoulUi.TabInactive,
                () => SoulHeroDetailPopup.Open(() => Campaign.Offers.Contains(offer) ? offer.Preview(Campaign.Rules) : null), 20, SoulIconSet.Ui("expand"));
            SoulUi.Place((RectTransform)more.transform, Vector2.one, Vector2.one, new Vector2(-HireButtons, -HireHead), new Vector2(0, -HireHead + SoulUi.TouchSize));

            float y = HireHead + HireGap;
            // its story across the sheet
            if (recruit != null && !string.IsNullOrEmpty(recruit.Synopsis))
            {
                var story = SoulUi.Text(inner, recruit.Synopsis, 20, new Color(.78f, .8f, .9f), TextAlignmentOptions.TopLeft);
                story.fontSize = 24;
                story.lineSpacing = -4;
                float height = Mathf.Ceil(story.GetPreferredValues(recruit.Synopsis, width, 0).y) + 4;
                SoulUi.Place(story.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(0, -y - height), new Vector2(0, -y));
                y += height + HireGap;
            }

            // the six main stats across
            var main = SoulUi.Rect("MainStats", inner);
            SoulUi.Place(main, new Vector2(0, 1), Vector2.one, new Vector2(0, -y - SoulSheetKit.StatTileSize.y), new Vector2(0, -y));
            SoulKit.Fit(main.gameObject, 140, SoulSheetKit.StatTileSize.y, 10, SoulSheetKit.MainStats.Length);
            foreach (var stat in SoulSheetKit.MainStats) SoulSheetKit.StatTile(main, hero, stat, rules);
            y += SoulSheetKit.StatTileSize.y + HireGap;

            // the key numbers and the gear it brings | talents, skills, passives
            var leftArea = SoulUi.Rect("Numbers", inner);
            SoulUi.Place(leftArea, Vector2.zero, new Vector2(HireSplit, 1), Vector2.zero, new Vector2(-HireGap, -y));
            var left = SoulKit.Scroll(leftArea, 0);
            SoulSheetKit.Section(left, "주요 스탯", null);
            var key = SoulKit.FitGrid(left, 220, 52, 6, 2);
            foreach (var stat in HireKeyStats) SoulSheetKit.StatRow(key, hero, stat, rules);
            SoulSheetKit.Section(left, $"장비 {hero.Equipment.Count}", hero.Equipment.Count == 0 ? "없음" : null);
            var gear = SoulUi.Flow(left, new Vector2(SoulSheetKit.AbilityTile, SoulSheetKit.AbilityTile), 10);
            foreach (var item in Sorted(hero.Equipment)) AttachItem(ItemTile(gear, item, SoulSheetKit.AbilityTile, false, null, hint: false), item, hero);

            var rightArea = SoulUi.Rect("Abilities", inner);
            SoulUi.Place(rightArea, new Vector2(HireSplit, 0), Vector2.one, new Vector2(HireGap, 0), new Vector2(0, -y));
            SoulSheetKit.Abilities(SoulKit.Scroll(rightArea, 0), hero, rules, null);
        }
    }
}
