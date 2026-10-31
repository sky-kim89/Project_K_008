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
        int rosterFilter;
        static readonly string[] FloorOptions = { "1층", "2층", "3층", "4층", "5층", "6층", "7층", "8층" };
        static readonly string[] ModeOptions = { "사냥", "탐험" };

        SoulMercenary Picked(List<SoulMercenary> list)
        {
            if (picked == null || Campaign.FindHero(picked.Id) == null) picked = list.Count > 0 ? list[0] : null;
            return picked;
        }

        void Pick(SoulMercenary hero) { picked = hero; Message = null; Refresh(); }

        // Whoever it is, wherever it is (a party down in the dungeon still shows its members).
        void ShowHero(SoulMercenary hero) => SoulHeroPopup.Open(() => Campaign.FindHero(hero.Id), HeroActions);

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
            var floor = SoulUi.Dropdown(top, FloorOptions, party.TargetFloor - 1, value => Campaign.SetTarget(party, value + 1, party.TargetMode));
            SoulUi.Layout(floor.gameObject, 170, 80);
            floor.interactable = !Campaign.IsAway(party);
            var mode = SoulUi.Dropdown(top, ModeOptions, party.TargetMode == SoulExploreMode.Farm ? 1 : 0,
                value => Campaign.SetTarget(party, party.TargetFloor, value == 1 ? SoulExploreMode.Farm : SoulExploreMode.Hunt));
            SoulUi.Layout(mode.gameObject, 170, 80);
            mode.interactable = !Campaign.IsAway(party);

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
            var name = SoulUi.Text(seat, hero.Name, 24, hero.Rarity != SoulStyleRarity.Normal ? SoulHireStyles.RarityColor(hero.Rarity) : Color.white);
            name.fontStyle = FontStyles.Bold;
            SoulUi.FitLine(name, 18);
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
            var name = SoulUi.Text(card, hero.Name, 24, hero.Rarity != SoulStyleRarity.Normal ? SoulHireStyles.RarityColor(hero.Rarity) : Color.white);
            name.fontStyle = FontStyles.Bold;
            SoulUi.FitLine(name, 18);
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

        void Management(RectTransform body)
        {
            var building = Campaign.Building(Kind);
            int level = Campaign.Level(Kind), cost = Campaign.UpgradeCost(Kind);
            var head = SoulUi.Panel("BuildingManagement", body, SoulUi.HeaderBg, true).rectTransform;
            SoulUi.Place(head, new Vector2(0, 1), Vector2.one, new Vector2(0, -180), Vector2.zero);
            var name = SoulUi.Text(head, $"길드 건물 · Lv.{level}  <size=28>금화 {Campaign.Gold}</size>", 32, SoulUi.Accent);
            SoulUi.Place(name.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(24, -64), new Vector2(-420, -16));
            string next = building.LevelNotes != null && level < building.LevelNotes.Length && cost >= 0 ? building.LevelNotes[level] : "최고 레벨입니다.";
            var info = SoulUi.Text(head, next, 26, SoulUi.SubText);
            SoulUi.Place(info.rectTransform, Vector2.zero, Vector2.one, new Vector2(24, 16), new Vector2(-420, -72));
            string block = Campaign.UpgradeBlock(Kind);
            var upgrade = SoulUi.Button(head, cost < 0 ? "최고 레벨" : block ?? $"Lv.{level + 1}로 강화 · {cost} 금화", SoulUi.TabActive,
                () => { Message = Campaign.UpgradeBlock(Kind) ?? (Campaign.Upgrade(Kind) ? null : "금화가 부족합니다"); Refresh(); }, 28, SoulIconSet.Ui("level"));
            upgrade.interactable = cost >= 0 && Campaign.Gold >= cost && block == null;
            SoulUi.Place((RectTransform)upgrade.transform, new Vector2(1, .5f), new Vector2(1, .5f), new Vector2(-396, -48), new Vector2(-16, 48));
            var abilities = SoulUi.Rect("GuildAbilities", body);
            SoulUi.Place(abilities, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(0, -196));
            Abilities(abilities);
        }

        // ── the company ──────────────────────────────────────────

        void Company(RectTransform body)
        {
            var (mainArea, sideArea) = SoulKit.Split(body, SummaryWidth, Gap);
            var main = SoulKit.Scroll(mainArea);
            SoulKit.Section(main, "용병단", $"{Campaign.HeadCount}/{Campaign.RosterLimit}");
            var hero = Picked(Campaign.Roster);
            var cards = SoulKit.FitGrid(main, CardMinWidth, RosterCardSize.y, 12);
            foreach (var each in Campaign.Roster)
            {
                var one = each;
                RosterCard(cards, each, each == hero, () => Pick(one), Campaign.PartyOf(each)?.Name, SoulUi.SubText);
            }
            var side = SoulKit.Side(sideArea);
            if (hero != null) HeroSummary(side, hero, null, () => ShowHero(hero));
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

        // The mercenary popup's buttons: 고용 for a candidate, 해고 for one of the company.
        void HeroActions(Transform row, SoulMercenary hero)
        {
            var offer = Campaign.Offers.Find(each => each.Preview(Campaign.Rules) == hero);
            if (offer != null)
            {
                bool full = Campaign.HeadCount >= Campaign.RosterLimit, poor = Campaign.Gold < offer.Price;
                string shown = offer.Rarity != SoulStyleRarity.Normal ? SoulUi.Colored(hero.Name, SoulHireStyles.RarityColor(offer.Rarity)) : SoulUi.Colored(hero.Name, SoulUi.Accent);
                var hire = SoulUi.Button(row, full ? "정원 초과" : poor ? "금화 부족" : $"고용 {offer.Price}", full || poor ? SoulUi.TabInactive : new Color(.2f, .5f, .28f),
                    () => Confirm("hire", $"정말 고용하시겠습니까?\n<size=24>{shown} · {offer.Price} 금화</size>", () => Message = Campaign.Hire(offer) ? null : "고용할 수 없습니다"),
                    20, SoulIconSet.Ui("gold"));
                hire.interactable = !full && !poor;
                SoulUi.Layout(hire.gameObject, 160, 50);
                return;
            }
            if (!Campaign.Roster.Contains(hero) || Campaign.Roster.Count <= 1) return;
            var dismiss = SoulUi.Button(row, "해고", new Color(.45f, .16f, .16f),
                () => Confirm("dismiss", $"정말 해고하시겠습니까?\n<size=24><color=#{SoulUi.Hex(SoulUi.Accent)}>{hero.Name}</color> · 장착한 장비도 함께 떠납니다</size>", () => Campaign.Dismiss(hero)),
                20, SoulIconSet.Ui("exit"));
            SoulUi.Layout(dismiss.gameObject, 120, 50);
        }

        // ── guild abilities (길드 능력): gold for company-wide upgrades, by group ──

        void Abilities(RectTransform body)
        {
            var main = SoulKit.Scroll(body);
            int guild = Campaign.Level(SoulBuildingKind.Guild);
            // an ability not started whose first level wants a bigger guild is not shown yet
            bool Shown(SoulPerkDef def) => Campaign.PerkLevel(def.Perk) > 0 || guild >= def.GuildLevels[0];
            for (int group = 0; group < SoulCampaign.GroupNames.Length; group++)
            {
                var defs = System.Array.FindAll(SoulCampaign.PerkDefs, def => (int)def.Group == group && Shown(def));
                if (defs.Length == 0) continue;
                SoulKit.Section(main, SoulCampaign.GroupNames[group]);
                var grid = SoulKit.FitGrid(main, 380, 280, 12);
                foreach (var def in defs) AbilityCard(grid, def);
            }
        }

        void AbilityCard(Transform parent, SoulPerkDef def)
        {
            int level = Campaign.PerkLevel(def.Perk);
            bool maxed = level >= def.MaxLevel;
            string block = Campaign.PerkBlock(def.Perk);
            var card = SoulUi.Framed("Ability", parent, SoulKit.CardBg, level > 0 ? SoulUi.Accent : SoulUi.PanelBorder, 2);
            var icon = SoulUi.Icon(card, SoulIconSet.Get(def.Icon), 44);
            icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0, 1);
            icon.rectTransform.anchoredPosition = new Vector2(32, -32);
            var name = SoulUi.Text(card, $"<b>{def.Name}</b>  <size=24><color=#{SoulUi.Hex(SoulUi.Accent)}>{level}/{def.MaxLevel}</color></size>", 19, Color.white, TextAlignmentOptions.MidlineLeft);
            SoulUi.Place(name.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(62, -56), new Vector2(-12, -8));
            string summary = maxed ? def.Effects[level - 1] : SoulUi.Colored("다음 · " + def.Effects[level], SoulUi.Good);
            var effect = SoulUi.Text(card, summary, 16, SoulUi.SubText, TextAlignmentOptions.TopLeft);
            SoulUi.Place(effect.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(16, -168), new Vector2(-16, -64));
            var perk = def.Perk;
            // the next level wants a bigger guild: said on the button, in red
            bool needsGuild = !maxed && Campaign.Level(SoulBuildingKind.Guild) < def.GuildLevels[level];
            var button = SoulUi.Button(card, maxed ? "MAX" : needsGuild ? $"길드 Lv.{def.GuildLevels[level]} 필요" : $"{def.Costs[level]} 금화", new Color(.2f, .42f, .7f), () => { Campaign.BuyPerk(perk); Message = null; }, 17);
            button.interactable = block == null;
            if (needsGuild) foreach (var label in button.GetComponentsInChildren<TMPro.TMP_Text>()) label.color = SoulUi.Bad;
            SoulUi.Place((RectTransform)button.transform, Vector2.zero, new Vector2(1, 0), new Vector2(12, 12), new Vector2(-12, 92));
            SoulTooltip.Attach(card, SoulIconSet.Get(def.Icon), def.Name, () => AbilityLines(def));
        }

        List<SoulLine> AbilityLines(SoulPerkDef def)
        {
            var lines = new List<SoulLine>();
            int level = Campaign.PerkLevel(def.Perk);
            for (int i = 0; i < def.MaxLevel; i++)
            {
                string need = (def.GuildLevels[i] > 1 ? $" · 길드 {def.GuildLevels[i]}" : "") + (def.RenownTiers[i] > 0 ? $" · 명성 {SoulCampaign.RenownNameOf(def.RenownTiers[i])}" : "");
                string text = $"Lv.{i + 1}  {def.Effects[i]}  <size=24><color=#{SoulUi.Hex(SoulUi.SubText)}>{def.Costs[i]} 금화{need}</color></size>";
                lines.Add(new SoulLine(null, i < level ? SoulUi.Colored(text, SoulUi.Good) : text));
            }
            string block = Campaign.PerkBlock(def.Perk);
            if (block != null && level < def.MaxLevel) lines.Add(new SoulLine(SoulIconSet.Ui("lock"), block));
            return lines;
        }
    }
}
