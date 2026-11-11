using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SoulMercenaries
{
    // The tournament (토너먼트) on the village square, three tabs: 출전 — the parties to send; 대진표 — today's draw as it
    // is being fought (empty before the company enters); 상점 — what tokens buy today (새로고침 for gold). The league is
    // its badge (TierIcon) in the header, never its name in text.
    public sealed class SoulTournamentPanel
    {
        const float HeaderHeight = 104, FooterHeight = 104, CardHeight = 244, Face = 96;
        static readonly Color Go = new Color(.2f, .5f, .28f);
        public static readonly Color Gold = new Color(1f, .82f, .35f);

        // ── the leagues' badges (ui_tier_<key>): shown instead of the league's name, the name in the tooltip ──
        static readonly string[] TierKeys = { "bronze", "silver", "gold", "platinum", "master", "champion" };
        public static Sprite TierSprite(int tier) => SoulIconSet.Ui("tier_" + TierKeys[Mathf.Clamp(tier, 0, TierKeys.Length - 1)]);

        public static Image TierIcon(Transform parent, int tier, float size)
        {
            var icon = SoulUi.Icon(parent, TierSprite(tier), size, "Tier");
            icon.enabled = true; // (a badge not drawn yet still keeps its place)
            icon.raycastTarget = true;
            AttachTier(icon, () => tier);
            return icon;
        }

        static void AttachTier(Image icon, Func<int> tier)
            => SoulTooltip.Attach(icon, () => TierSprite(tier()), () => $"{SoulCampaign.TierName(tier())} 등급", () =>
            {
                var c = SoulCampaign.Current;
                int at = tier();
                return new[] { new SoulLine(null, at >= SoulCampaign.TopTier ? "최고 등급" : $"승급 승점 {SoulCampaign.PromoteAt(at)}" + (c != null && c.TournamentTier == at ? $"  ·  현재 {c.TournamentPoints}" : "")) };
            });

        // A badge and a short line beside it, centred in `parent` (a row of its own).
        public static RectTransform TierLine(Transform parent, int tier, string text, float size, Color color, float iconSize)
        {
            var row = SoulUi.Rect("TierLine", parent);
            var layout = SoulUi.Horizontal(row.gameObject, 10);
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childForceExpandHeight = false;
            TierIcon(row, tier, iconSize);
            var label = SoulUi.Text(row, text, size, color, TextAlignmentOptions.MidlineLeft);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Layout(label.gameObject, label.GetPreferredValues(text).x + 4, iconSize);
            return row;
        }

        enum Tab { Entry, Bracket, Shop }

        readonly RectTransform shade, body, footer;
        readonly TextMeshProUGUI title, subtitle, tokens, gold, summary;
        readonly Image crest;
        readonly Button entryTab, bracketTab, shopTab, watchButton, refreshButton;
        readonly Action<SoulExpedition> watch;
        Tab tab;
        bool shopping => tab == Tab.Shop;
        string shownKey;

        SoulCampaign Campaign => SoulCampaign.Current;
        public bool Visible => shade.gameObject.activeSelf;

        public SoulTournamentPanel(Transform root, Action<SoulExpedition> watch)
        {
            this.watch = watch;
            var dim = SoulUi.Panel("Tournament", root, new Color(0, 0, 0, .72f));
            dim.raycastTarget = true;
            shade = dim.rectTransform;
            SoulUi.Stretch(shade);
            var box = SoulUi.Framed("Box", shade, SoulUi.PanelBg, SoulUi.Accent, 3);
            SoulUi.Stretch(box);
            var solid = SoulUi.Panel("Body", box, new Color(.045f, .05f, .09f, 1f), true);
            solid.raycastTarget = false;
            SoulUi.Stretch(solid.rectTransform, 3);

            var header = SoulUi.Panel("Header", box, SoulUi.HeaderBg, true).rectTransform;
            SoulUi.Place(header, new Vector2(0, 1), Vector2.one, new Vector2(6, -HeaderHeight), new Vector2(-6, -6));
            crest = SoulUi.Icon(header, TierSprite(0), 84, "Crest"); // the league's badge
            crest.enabled = true;
            crest.raycastTarget = true;
            AttachTier(crest, () => Campaign != null ? Campaign.TournamentTier : 0);
            SoulUi.Place(crest.rectTransform, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(14, -42), new Vector2(98, 42));
            title = SoulUi.Text(header, "토너먼트", 36, SoulUi.Accent, TextAlignmentOptions.BottomLeft);
            title.fontStyle = FontStyles.Bold;
            SoulUi.Place(title.rectTransform, new Vector2(0, .5f), new Vector2(.34f, 1), new Vector2(112, -2), new Vector2(0, -8));
            subtitle = SoulUi.Text(header, "", 19, SoulUi.SubText, TextAlignmentOptions.TopLeft);
            SoulUi.FitLine(subtitle, 14);
            SoulUi.Place(subtitle.rectTransform, Vector2.zero, new Vector2(.34f, .5f), new Vector2(114, 8), new Vector2(0, -4));
            var right = SoulUi.Row(header, 72, 10);
            SoulUi.Place(right, new Vector2(.34f, 0), Vector2.one, new Vector2(0, 14), new Vector2(-16, -14));
            right.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleRight;
            tokens = Chip(right, SoulIconSet.Ui("leader"), "토너먼트 토큰", () => $"보유 토큰 {Campaign.Tokens}");
            gold = Chip(right, SoulIconSet.Ui("gold"), "금화", () => $"보유 금화 {Campaign.Gold}");
            entryTab = SoulUi.Button(right, "출전", SoulUi.TabActive, () => { tab = Tab.Entry; Refresh(); }, 22, SoulIconSet.Ui("party"));
            SoulUi.Layout(entryTab.gameObject, 150, 72);
            bracketTab = SoulUi.Button(right, "대진표", SoulUi.TabInactive, () => { tab = Tab.Bracket; Refresh(); }, 22, SoulIconSet.Ui("map"));
            SoulUi.Layout(bracketTab.gameObject, 170, 72);
            shopTab = SoulUi.Button(right, "상점", SoulUi.TabInactive, () => { tab = Tab.Shop; Refresh(); }, 22, SoulIconSet.Ui("gold"));
            SoulUi.Layout(shopTab.gameObject, 150, 72);
            var close = SoulUi.Button(right, "닫기", SoulUi.TabInactive, Hide, 22);
            SoulUi.Layout(close.gameObject, 120, 72);

            body = SoulUi.Rect("Pane", box);
            SoulUi.Place(body, Vector2.zero, Vector2.one, new Vector2(20, FooterHeight), new Vector2(-20, -HeaderHeight - 14));
            footer = SoulUi.Row(box, 62, 12);
            SoulUi.Place(footer, Vector2.zero, new Vector2(1, 0), new Vector2(24, 18), new Vector2(-24, 86));
            summary = SoulUi.Text(footer, "", 22, Color.white);
            SoulUi.FitLine(summary, 16);
            SoulUi.Layout(summary.gameObject, -1, -1, 1);
            refreshButton = SoulUi.Button(footer, "새로고침", SoulUi.TabInactive, () => { Campaign.RefreshShop(); Refresh(); }, 22, SoulIconSet.Ui("cooldown"));
            SoulUi.Layout(refreshButton.gameObject, 300, 62);
            watchButton = SoulUi.Button(footer, "관전", Go, () => { if (Campaign.Tournament != null) { Hide(); watch(Campaign.Tournament.Trip); } }, 24, SoulIconSet.Ui("look"));
            SoulUi.Layout(watchButton.gameObject, 220, 62);
            shade.gameObject.SetActive(false);
        }

        static TextMeshProUGUI Chip(Transform parent, Sprite icon, string name, Func<string> describe)
        {
            var chip = SoulUi.Chip(parent, icon, "", Color.white, 64);
            SoulUi.Layout(chip.gameObject, 190, 64);
            SoulTooltip.Attach(chip, icon, name, () => new[] { new SoulLine(null, describe()) });
            return chip.GetComponentInChildren<TextMeshProUGUI>();
        }

        public void Show(bool shop = false)
        {
            var t = Campaign?.Tournament;
            tab = shop ? Tab.Shop : t != null && t.Day == SoulClock.Day(Campaign.Clock) ? Tab.Bracket : Tab.Entry;
            shade.gameObject.SetActive(true);
            shade.SetAsLastSibling();
            Refresh();
        }

        public void Hide() => shade.gameObject.SetActive(false);

        // Every frame while open: the clock of the match being fought, and the draw again once a match is settled.
        public void Tick()
        {
            if (!Visible || Campaign == null) return;
            if (Key() != shownKey) Refresh();
            else Header();
        }

        string Key()
        {
            var t = Campaign.Tournament;
            var key = new StringBuilder(tab.ToString()).Append(Campaign.Revision);
            if (t != null) { key.Append('|').Append(t.Round).Append(t.Waiting); foreach (var round in t.Bracket) foreach (var match in round) key.Append(match.Over ? 'x' : 'o'); }
            return key.ToString();
        }

        public void Refresh()
        {
            if (!Visible || Campaign == null) return;
            shownKey = Key();
            SoulUi.Clear(body);
            entryTab.GetComponent<Image>().color = tab == Tab.Entry ? SoulUi.TabActive : SoulUi.TabInactive;
            bracketTab.GetComponent<Image>().color = tab == Tab.Bracket ? SoulUi.TabActive : SoulUi.TabInactive;
            shopTab.GetComponent<Image>().color = tab == Tab.Shop ? SoulUi.TabActive : SoulUi.TabInactive;
            var t = Campaign.Tournament;
            if (tab == Tab.Shop) Shop();
            else if (tab == Tab.Bracket) Bracket(t != null && (t.Day == SoulClock.Day(Campaign.Clock) || Campaign.TournamentRunning) ? t : null);
            else Entry();
            refreshButton.gameObject.SetActive(shopping);
            if (shopping)
            {
                string block = Campaign.ShopRefreshBlock;
                SoulUi.SetLabel(refreshButton, $"새로고침 · {Campaign.ShopRefreshCost} 금화");
                refreshButton.interactable = block == null;
            }
            watchButton.gameObject.SetActive(!shopping && t != null && !t.Trip.Settled && t.Trip.Session != null);
            Header();
        }

        void Header()
        {
            var c = Campaign;
            var t = c.Tournament;
            tokens.text = $"{c.Tokens}";
            gold.text = $"{c.Gold}";
            int tier = t != null && c.TournamentRunning ? t.Tier : c.TournamentTier;
            crest.sprite = TierSprite(tier);
            title.text = "토너먼트";
            string league = c.TournamentTier >= SoulCampaign.TopTier ? "최고 등급" : $"승점 {c.TournamentPoints}/{SoulCampaign.PromoteAt(c.TournamentTier)}";
            subtitle.text = $"{SoulClock.Text(c.Clock)}   ·   {league}";
            summary.text = shopping ? $"토큰 {c.Tokens}" : Status(t);
        }

        // Where the tournament is: the round being fought and its clock, the break, the company's finish.
        string Status(SoulTournament t)
        {
            var c = Campaign;
            if (t == null) return c.TournamentLock ?? (c.TournamentDay == SoulClock.Day(c.Clock) ? "오늘은 이미 출전했습니다" : "");
            var parts = new List<string>();
            if (t.Settled)
                parts.Add(SoulUi.Colored($"{SoulTournament.PlaceName(t.Place)} · 승점 +{t.PointsWon} · 토큰 {t.TokensWon}개", SoulUi.Accent) + (t.Promoted ? "   " + SoulUi.Colored("등급 승급!", SoulUi.Good) : ""));
            if (t.Over) parts.Add($"우승 {t.Champion.Name}");
            else if (t.Waiting) parts.Add($"{SoulTournament.RoundName(t.Round)} 대기 중");
            else
            {
                var mine = t.Current?.Find(match => match.Has(t.PlayerTeam));
                parts.Add($"{SoulTournament.RoundName(t.Round)} 진행 중" + (mine != null && !mine.Over ? $" · 남은 시간 {Clock(mine.Left)}" : ""));
            }
            return string.Join("   ·   ", parts);
        }

        static string Clock(float seconds) { int s = Mathf.CeilToInt(seconds); return $"{s / 60}:{s % 60:00}"; }

        // ── 출전: a card a party, its faces and 출전 ──

        void Entry()
        {
            var scroll = SoulKit.Scroll(body);
            scroll.GetComponent<VerticalLayoutGroup>().spacing = 10;
            var grid = SoulKit.FitGrid(scroll, 520, CardHeight, 10, 2);
            foreach (var party in Campaign.Parties) PartyCard(grid, party);
        }

        void PartyCard(Transform grid, SoulParty party)
        {
            string block = Campaign.TournamentBlock(party);
            var card = SoulUi.Framed("Party", grid, SoulKit.CardBg, block == null ? SoulUi.Accent : SoulUi.PanelBorder, block == null ? 3 : 2);
            var name = SoulUi.Text(card, $"<b>{party.Name}</b>   <size=24>{SoulUi.Colored($"전투력 {party.Power}", SoulUi.SubText)}</size>", 30, Color.white, TextAlignmentOptions.MidlineLeft);
            SoulUi.FitLine(name, 18);
            SoulUi.Place(name.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(14, -58), new Vector2(-180, -8));
            if (block != null && party.Members.Count > 0)
            {
                var why = SoulUi.Text(card, block, 20, SoulUi.Bad, TextAlignmentOptions.MidlineLeft);
                SoulUi.FitLine(why, 14);
                SoulUi.Place(why.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(14, -92), new Vector2(-180, -58));
            }
            var faces = SoulUi.Rect("Faces", card);
            SoulUi.Place(faces, Vector2.zero, Vector2.one, new Vector2(10, 8), new Vector2(-10, -98));
            SoulKit.Fit(faces.gameObject, Face, Face + 2 + SoulUi.NameHeight, 6, SoulTournament.TeamSize);
            foreach (var hero in party.Members) Member(faces, hero);
            if (party.Members.Count == 0) return;
            var enter = SoulUi.Button(card, block == null ? "출전" : "출전 불가", block == null ? Go : SoulUi.TabInactive, () => Roster(party), 24, block == null ? SoulIconSet.Ui("exit") : null);
            SoulUi.Place((RectTransform)enter.transform, Vector2.one, Vector2.one, new Vector2(-170, -60), new Vector2(-10, -8));
            enter.interactable = block == null;
        }

        // 출전: today's draw first (참가자 명단); 참가 enters it and puts the first match on screen at once.
        void Roster(SoulParty party)
        {
            var draw = Campaign.DrawTournament(party);
            if (draw == null) { Refresh(); return; }
            SoulTournamentRoster.Show(shade.parent, draw, () =>
            {
                if (!Campaign.EnterTournament(draw)) { Refresh(); return; }
                Hide();
                watch(draw.Trip);
            });
        }

        static void Member(Transform faces, SoulMercenary hero)
        {
            var column = SoulUi.Rect("Member", faces);
            var face = SoulUi.Portrait(column, SoulPortraits.For(hero), Face, SoulIconSet.Ui("race"), 2.4f, .34f);
            face.anchorMin = face.anchorMax = face.pivot = new Vector2(.5f, 1);
            face.anchoredPosition = Vector2.zero;
            face.sizeDelta = new Vector2(Face, Face);
            SoulKit.JobBadge(face, hero, 28, Vector2.one);
            var name = SoulUi.Name(column, $"{hero.Name} <size=75%>{SoulUi.Colored(hero.LevelText, SoulUi.Accent)}</size>", Color.white);
            SoulUi.Place(name.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(-4, -Face - 2 - SoulUi.NameHeight), new Vector2(4, -Face - 2));
        }

        // ── 대진표: SoulTournamentBracket, every result as it is ──

        void Bracket(SoulTournament t) => SoulTournamentBracket.Draw(body, t, false); // (none today: the empty draw)

        // ── 상점: the two draws first, then the day's goods ──

        void Shop()
        {
            var scroll = SoulKit.Scroll(body);
            scroll.GetComponent<VerticalLayoutGroup>().spacing = 10;
            var lockText = Campaign.TournamentLock;
            if (lockText != null) { SoulKit.Section(scroll, lockText); return; }
            var grid = SoulKit.FitGrid(scroll, 420, 150, 10);
            foreach (var offer in Campaign.Shop) Goods(grid, offer);
        }

        void Goods(Transform grid, SoulTournamentOffer offer)
        {
            string block = Campaign.BuyBlock(offer);
            var frame = offer.Item != null ? offer.Item.GradeColor : offer.Draw ? Gold : SoulUi.PanelBorder;
            var card = SoulUi.Framed("Goods", grid, SoulKit.CardBg, offer.Sold ? SoulUi.PanelBorder : frame, 2);
            card.GetComponent<Image>().raycastTarget = true;
            var tile = SoulUi.Rect("Picture", card);
            SoulUi.Place(tile, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(12, -60), new Vector2(132, 60));
            Picture(tile, offer);
            var name = SoulUi.Text(card, offer.Item != null ? SoulDescribe.ItemName(offer.Item) : offer.Name, 22, offer.Sold ? SoulUi.SubText : Color.white, TextAlignmentOptions.TopLeft);
            SoulUi.FitLine(name, 15);
            name.overflowMode = TextOverflowModes.Ellipsis;
            SoulUi.Place(name.rectTransform, new Vector2(0, .5f), Vector2.one, new Vector2(146, 0), new Vector2(-12, -14));
            var price = SoulUi.Text(card, $"토큰 {offer.Price}", 20, Campaign.Tokens >= offer.Price ? Gold : SoulUi.Bad, TextAlignmentOptions.MidlineLeft);
            SoulUi.Place(price.rectTransform, Vector2.zero, new Vector2(.5f, .5f), new Vector2(146, 14), new Vector2(0, -4));
            var buy = SoulUi.Button(card, offer.Sold ? "품절" : offer.Draw ? "뽑기" : "구매", block == null ? Go : SoulUi.TabInactive, () =>
                ConfirmPopup.Ask("buy_tournament", $"{offer.Name}을(를) 사시겠습니까?\n<size=24>토큰 {offer.Price}</size>", () => { Campaign.BuyFromTournament(offer); Refresh(); }), 20);
            SoulUi.Place((RectTransform)buy.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-150, 12), new Vector2(-12, 68));
            buy.interactable = block == null;
            SoulTooltip.Attach(card, offer.Kind == SoulTournamentWare.Gear && offer.Item != null ? SoulDescribe.ItemIcon(offer.Item) : SoulIconSet.Ui(offer.Draw ? "leader" : "equipment"), offer.Name, () => Lines(offer, block));
        }

        static void Picture(RectTransform tile, SoulTournamentOffer offer)
        {
            switch (offer.Kind)
            {
                case SoulTournamentWare.Mercenary:
                {
                    var hero = offer.Hire.Preview(SoulCampaign.Current.Rules);
                    var face = SoulUi.Portrait(tile, SoulPortraits.For(hero), 120, SoulIconSet.Ui("race"), 2.4f, .34f);
                    SoulUi.Stretch(face);
                    SoulKit.JobBadge(face, hero, 30, Vector2.one);
                    return;
                }
                case SoulTournamentWare.Gear:
                    SoulUi.Stretch(SoulKit.Tile(tile, SoulDescribe.ItemIcon(offer.Item), 120, offer.Item.GradeColor));
                    return;
                case SoulTournamentWare.Book:
                    SoulUi.Stretch(SoulKit.Tile(tile, offer.Book.Icon != null ? offer.Book.Icon : SoulIconSet.Ui("skill"), 120, SoulUi.PanelBorder));
                    return;
                case SoulTournamentWare.GearBox:
                    SoulUi.Stretch(SoulKit.Tile(tile, SoulIconSet.Ui("equipment"), 120, Gold));
                    return;
                case SoulTournamentWare.SpellBox:
                    SoulUi.Stretch(SoulKit.Tile(tile, SoulIconSet.Ui("skill"), 120, Gold));
                    return;
                default:
                    SoulUi.Stretch(SoulKit.Tile(tile, SoulIconSet.Ui("preserve"), 120, SoulUi.Soul));
                    return;
            }
        }

        static IEnumerable<SoulLine> Lines(SoulTournamentOffer offer, string block)
        {
            var c = SoulCampaign.Current;
            var lines = new List<SoulLine>();
            if (block != null && !offer.Sold) lines.Add(new SoulLine(SoulIconSet.Ui("lock"), SoulUi.Colored(block, SoulUi.Bad)));
            switch (offer.Kind)
            {
                case SoulTournamentWare.Gear: lines.AddRange(SoulDescribe.EquipmentLines(offer.Item, c.Rules, null)); break;
                case SoulTournamentWare.Book: lines.Add(new SoulLine(null, offer.Book.Description ?? "")); break;
                case SoulTournamentWare.Mercenary:
                {
                    var hero = offer.Hire.Preview(c.Rules);
                    lines.Add(new SoulLine(SoulIconSet.Ui("race"), $"{hero.Race.Id} {hero.Job}  {hero.LevelText}"));
                    break;
                }
            }
            return lines;
        }
    }
}
