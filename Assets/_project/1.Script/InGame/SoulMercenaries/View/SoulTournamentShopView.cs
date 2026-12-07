using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SoulMercenaries
{
    // 토너먼트 상점 (the tournament panel's 상점 tab): the two draws as big chests on top, the day's goods as cards under
    // them, the one picked in the side panel — everything about it (a draw's grade odds or what can come out of it, the
    // mercenary's stats and skills, the piece's options, the book's skill, the souls a stone may hold) and its price with
    // the button. A tap picks; only the button buys (mobile). Each card also has its tooltip on hover. What was bought
    // comes out in a reveal (SoulTournamentReveal): a draw's chest shakes and bursts open first.
    public static class SoulTournamentShopView
    {
        const float SideWidth = 620;
        static readonly Color Go = new Color(.2f, .5f, .28f);
        static readonly Color Picked = new Color(.13f, .14f, .24f, 1f);
        static readonly Color Parchment = new Color(.78f, .62f, .38f);
        static Color Gold => SoulTournamentPanel.Gold;
        static SoulCampaign Campaign => SoulCampaign.Current;

        // Draws the shop into `body`; returns the offer shown in the side panel (the picked one, else the first on sale).
        public static SoulTournamentOffer Draw(RectTransform body, Transform overlay, SoulTournamentOffer picked, Action<SoulTournamentOffer> pick, Action changed)
        {
            var c = Campaign;
            if (c.TournamentLock != null)
            {
                var locked = SoulKit.Scroll(body);
                SoulKit.Section(locked, c.TournamentLock);
                return null;
            }
            var shop = c.Shop;
            if (picked == null || !shop.Contains(picked)) picked = shop.Find(offer => !offer.Sold && !offer.Draw) ?? (shop.Count > 0 ? shop[0] : null);

            var (mainArea, sideArea) = SoulKit.Split(body, SideWidth);
            var main = SoulKit.Scroll(mainArea);
            main.GetComponent<VerticalLayoutGroup>().spacing = 10;
            SoulKit.Section(main, "뽑기");
            var draws = SoulKit.FitGrid(main, 420, 196, 12, 2);
            foreach (var offer in shop) if (offer.Draw) DrawCard(draws, offer, offer == picked, pick);
            var goods = shop.FindAll(offer => !offer.Draw);
            var goodsRow = SoulKit.Section(main, "오늘의 상품", $"{goods.FindAll(offer => !offer.Sold).Count}/{goods.Count}");
            RefreshButton(goodsRow, changed);
            var grid = SoulKit.FitGrid(main, 250, 316, 12);
            foreach (var offer in goods) GoodsCard(grid, offer, offer == picked, pick);

            if (picked != null)
            {
                var side = SoulKit.Side(sideArea, 72, out var foot);
                Detail(side, foot, overlay, picked, changed);
            }
            return picked;
        }

        // 새로고침: the day's goods anew, for gold — on the goods' title row, the cost as the gold coin and the number.
        static void RefreshButton(Transform row, Action changed)
        {
            var c = Campaign;
            bool can = c.ShopRefreshBlock == null;
            var button = SoulUi.Button(row, "새로고침", SoulUi.TabInactive, () => { if (c.RefreshShop()) changed(); }, 20, SoulIconSet.Ui("cooldown"));
            var content = button.transform.Find("Content");
            SoulUi.Icon(content, SoulIconSet.Ui("gold"), 30, "Gold");
            var cost = SoulUi.Text(content, $"{c.ShopRefreshCost}", 20, c.Gold >= c.ShopRefreshCost ? Gold : SoulUi.Bad, TextAlignmentOptions.MidlineLeft, "Cost");
            cost.fontStyle = FontStyles.Bold;
            cost.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Layout(button.gameObject, 250, 52);
            button.interactable = can;
        }

        // ── the cards ──

        // A draw: its chest in a breathing glow, its name and what it holds, the price in tokens.
        static void DrawCard(Transform grid, SoulTournamentOffer offer, bool selected, Action<SoulTournamentOffer> pick)
        {
            var card = SoulUi.Framed("Draw", grid, selected ? Picked : SoulKit.CardBg, selected ? SoulUi.Accent : Gold, selected ? 4 : 3);
            card.GetComponent<Image>().raycastTarget = true;
            SoulUi.Clickable(card.gameObject).onClick.AddListener(() => pick(offer));

            var stage = SoulUi.Rect("Picture", card);
            SoulUi.Place(stage, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(14, -84), new Vector2(182, 84));
            SoulTournamentFx.Glow(stage, Vector2.zero, Gold, 170, .28f);
            var chest = SoulUi.Icon(stage, Picture(offer), 140, "Chest");
            chest.rectTransform.anchorMin = chest.rectTransform.anchorMax = new Vector2(.5f, .5f);
            chest.rectTransform.sizeDelta = new Vector2(140, 140);
            SoulTournamentFx.Bob(chest.rectTransform, 5, 2.2f);

            var name = SoulUi.Text(card, $"<b>{offer.Name}</b>", 30, Color.white, TextAlignmentOptions.BottomLeft);
            SoulUi.FitLine(name, 22);
            SoulUi.Place(name.rectTransform, new Vector2(0, .55f), Vector2.one, new Vector2(196, 0), new Vector2(-16, -14));
            var holds = SoulUi.Text(card, Holds(offer), 20, SoulUi.SubText, TextAlignmentOptions.TopLeft);
            SoulUi.FitLine(holds, 16);
            SoulUi.Place(holds.rectTransform, new Vector2(0, .3f), new Vector2(1, .55f), new Vector2(196, 0), new Vector2(-16, -4));
            Price(card, offer, new Vector2(1, 0), new Vector2(-16, 14));
            SoulTooltip.Attach(card, Picture(offer), offer.Name, () => Lines(offer));
        }

        // A piece of the day's goods: its kind on a tag, its picture big, its name in its grade colour, the price.
        static void GoodsCard(Transform grid, SoulTournamentOffer offer, bool selected, Action<SoulTournamentOffer> pick)
        {
            var frame = offer.Sold ? SoulUi.PanelBorder : selected ? SoulUi.Accent : Frame(offer);
            var card = SoulUi.Framed("Goods", grid, selected ? Picked : SoulKit.CardBg, frame, selected ? 4 : 2);
            card.GetComponent<Image>().raycastTarget = true;
            SoulUi.Clickable(card.gameObject).onClick.AddListener(() => pick(offer));

            var holder = SoulUi.Rect("Picture", card);
            SoulUi.Place(holder, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(-80, -192), new Vector2(80, -32));
            if (!offer.Sold) SoulTournamentFx.Glow(holder, Vector2.zero, Frame(offer), 190, .16f);
            BigPicture(holder, offer, 160);

            var tag = SoulUi.Panel("Kind", card, new Color(0, 0, 0, .7f), true);
            tag.raycastTarget = false;
            SoulUi.Place(tag.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(8, -40), new Vector2(98, -8));
            var kind = SoulUi.Text(tag.transform, offer.KindName, 18, Frame(offer), TextAlignmentOptions.Center);
            kind.fontSize = 20;
            kind.fontStyle = FontStyles.Bold;
            kind.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Stretch(kind.rectTransform);

            var name = SoulUi.Text(card, Title(offer), 24, offer.Sold ? SoulUi.SubText : Color.white, TextAlignmentOptions.Center);
            SoulUi.FitLine(name, 18);
            name.overflowMode = TextOverflowModes.Ellipsis;
            SoulUi.Place(name.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(10, 64), new Vector2(-10, 112));
            Price(card, offer, new Vector2(.5f, 0), new Vector2(0, 12));

            if (offer.Sold) SoulKit.SoldStamp(card);
            SoulTooltip.Attach(card, Icon(offer), Title(offer), () => Lines(offer));
        }

        // The price: the token and the number on a dark pill (red when the company has too few).
        static void Price(RectTransform card, SoulTournamentOffer offer, Vector2 anchor, Vector2 at)
        {
            bool afford = Campaign.Tokens >= offer.Price;
            var pill = SoulUi.Panel("Price", card, new Color(0, 0, 0, .6f), true);
            pill.raycastTarget = false;
            var rect = pill.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.sizeDelta = new Vector2(130, 46);
            rect.anchoredPosition = at;
            var coin = SoulUi.Icon(pill.transform, SoulTournamentFx.Token, 36, "Token");
            SoulUi.Place(coin.rectTransform, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(10, -18), new Vector2(46, 18));
            var number = SoulUi.Text(pill.transform, $"{offer.Price}", 28, offer.Sold ? SoulUi.SubText : afford ? Gold : SoulUi.Bad, TextAlignmentOptions.MidlineRight);
            number.fontSize = 30;
            number.fontStyle = FontStyles.Bold;
            SoulUi.Place(number.rectTransform, Vector2.zero, Vector2.one, new Vector2(48, 0), new Vector2(-14, 0));
        }

        // ── the side panel ──

        static void Detail(Transform side, RectTransform foot, Transform overlay, SoulTournamentOffer offer, Action changed)
        {
            var c = Campaign;
            var rules = c.Rules;
            var picture = SoulUi.Rect("Picture", side);
            SoulUi.Layout(picture.gameObject, 132, 132);
            BigPicture(picture, offer, 132);
            SoulKit.Header(side, picture, Title(offer), Subtitle(offer));

            switch (offer.Kind)
            {
                case SoulTournamentWare.GearBox:
                    SoulKit.Section(side, "등급 확률", $"{c.GoodsFloor}층");
                    Odds(side, c.GearDrawOdds);
                    break;
                case SoulTournamentWare.SpellBox:
                {
                    var pool = c.SpellDrawPool;
                    SoulKit.Section(side, "나오는 스킬북", $"{pool.Count}");
                    var grid = SoulKit.TileGrid(side, 84, 8);
                    foreach (var book in pool)
                    {
                        var one = book;
                        var tile = SoulKit.Tile(grid, BookIcon(book), 84, Parchment, pad: 4);
                        SoulTooltip.Attach(tile, BookIcon(one), $"스킬북 '{one.SkillName}'", () => BookLines(one));
                    }
                    break;
                }
                case SoulTournamentWare.Mercenary:
                {
                    var hero = offer.Hire.Preview(rules);
                    var stats = SoulKit.FitGrid(side, 250, 92, 8, 2);
                    foreach (var stat in SoulSheetKit.MainStats) SoulSheetKit.StatTile(stats, hero, stat, rules);
                    SoulSheetKit.Abilities(side, hero, rules, null, 76);
                    SoulKit.Action(side, "상세 정보", SoulUi.TabActive, true, () => SoulHeroPopup.Open(() => hero, null, true), 64, SoulIconSet.Ui("look"));
                    break;
                }
                case SoulTournamentWare.Gear:
                    SoulKit.Lines(side, SoulDescribe.EquipmentLines(offer.Item, rules, null));
                    break;
                case SoulTournamentWare.Book:
                    SoulKit.Lines(side, BookLines(offer.Book));
                    break;
                case SoulTournamentWare.Flag:
                    SoulKit.Lines(side, SoulFlagArt.Lines(offer.Flag, c));
                    break;
                default:
                {
                    var pool = c.SoulStonePool;
                    SoulKit.Section(side, "담길 수 있는 영혼", $"{pool.Count}");
                    var grid = SoulKit.TileGrid(side, 84, 8);
                    foreach (var soul in pool)
                    {
                        var kept = soul;
                        var tile = SoulKit.SoulTile(grid, soul, 84, SoulUi.Soul);
                        SoulKit.GradeTag(tile, soul.Grade);
                        SoulTooltip.Attach(tile, SoulKit.SoulIcon(kept), $"{kept.OriginMonster}의 영혼", () => SoulBuildingPopup.SoulLines(kept));
                    }
                    break;
                }
            }

            // the price and the button, pinned under the scroll (they stay put whatever the offer shows above)
            SoulUi.Icon(foot, SoulTournamentFx.Token, 48, "Token");
            bool afford = c.Tokens >= offer.Price;
            var price = SoulUi.Text(foot, $"<b>{offer.Price}</b>  <size=70%>{SoulUi.Colored($"보유 {c.Tokens}", SoulUi.SubText)}</size>", 34, afford ? Gold : SoulUi.Bad, TextAlignmentOptions.MidlineLeft);
            price.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Layout(price.gameObject, -1, -1, 1);
            string block = c.BuyBlock(offer);
            var button = SoulUi.Button(foot, block ?? (offer.Draw ? "뽑기" : "구매"), block == null ? Go : SoulUi.TabInactive, () =>
                ConfirmPopup.Ask("buy_tournament", $"{offer.Name}을(를) 사시겠습니까?\n<size=24>토큰 {offer.Price}</size>", () =>
                {
                    if (c.BuyFromTournament(offer) == null) { changed(); return; }
                    var prize = c.LastPrize;
                    changed();
                    SoulTournamentReveal.Show(overlay, offer, prize);
                }), 28, block == null ? SoulTournamentFx.Token : SoulIconSet.Ui("lock"));
            SoulUi.Layout(button.gameObject, 260, 72);
            button.interactable = block == null;
        }

        // A bar a grade: its name in its colour, the chance filled, the percent.
        static void Odds(Transform side, float[] odds)
        {
            for (int i = 0; i < odds.Length; i++)
            {
                if (odds[i] <= 0) continue;
                int grade = i + 1;
                var color = SoulItemRules.GradeColor(grade);
                var row = SoulUi.Row(side, 44, 12);
                var name = SoulUi.Text(row, SoulItemRules.GradeName(grade), 22, color, TextAlignmentOptions.MidlineLeft);
                name.fontStyle = FontStyles.Bold;
                name.textWrappingMode = TextWrappingModes.NoWrap;
                SoulUi.Layout(name.gameObject, 110, 44);
                var back = SoulUi.Panel("Bar", row, new Color(0, 0, 0, .55f), true);
                back.raycastTarget = false;
                SoulUi.Layout(back.gameObject, -1, 22, 1);
                var fill = SoulUi.Panel("Fill", back.transform, color, true);
                fill.raycastTarget = false;
                SoulUi.Place(fill.rectTransform, Vector2.zero, new Vector2(Mathf.Max(.02f, odds[i]), 1), new Vector2(2, 2), new Vector2(-2, -2));
                var percent = SoulUi.Text(row, odds[i] >= .1f ? $"{odds[i] * 100:0}%" : $"{odds[i] * 100:0.0}%", 22, Color.white, TextAlignmentOptions.MidlineRight);
                percent.textWrappingMode = TextWrappingModes.NoWrap;
                SoulUi.Layout(percent.gameObject, 100, 44);
            }
        }

        // ── words and pictures ──

        static Color Frame(SoulTournamentOffer offer)
        {
            switch (offer.Kind)
            {
                case SoulTournamentWare.Gear: return offer.Item != null ? offer.Item.GradeColor : SoulUi.PanelBorder;
                case SoulTournamentWare.Mercenary: return HireColor(offer.Hire);
                case SoulTournamentWare.Book: return Parchment;
                case SoulTournamentWare.Soul: return SoulUi.Soul;
                case SoulTournamentWare.Flag: return offer.Flag != null ? SoulFlags.GradeColor(offer.Flag) : Gold;
                default: return Gold;
            }
        }

        static Color HireColor(SoulHireOffer hire)
        {
            var rarity = hire != null && hire.Recruit != null ? hire.Recruit.Rarity : SoulStyleRarity.Normal;
            return rarity == SoulStyleRarity.Rare ? Gold : rarity == SoulStyleRarity.Special ? new Color(.55f, .75f, 1f) : SoulUi.SubText;
        }

        static string Title(SoulTournamentOffer offer)
        {
            switch (offer.Kind)
            {
                case SoulTournamentWare.Gear: return offer.Item != null ? SoulUi.Colored(SoulDescribe.ItemName(offer.Item), offer.Item.GradeColor) : offer.Name;
                case SoulTournamentWare.Book: return offer.Book != null ? offer.Book.SkillName : offer.Name;
                default: return offer.Name;
            }
        }

        static string Subtitle(SoulTournamentOffer offer)
        {
            var c = Campaign;
            switch (offer.Kind)
            {
                case SoulTournamentWare.GearBox: return $"{c.GoodsFloor}층 장비 1개";
                case SoulTournamentWare.SpellBox: return "주문 스킬북 1권";
                case SoulTournamentWare.Mercenary:
                {
                    var hero = offer.Hire.Preview(c.Rules);
                    return $"{hero.Race.Id} {hero.Job}  {hero.LevelText}";
                }
                case SoulTournamentWare.Gear: return offer.Item != null ? $"{offer.Item.GradeName} 장비" : "장비";
                case SoulTournamentWare.Book: return offer.Book != null ? $"스킬북 · {offer.Book.GradeName}" : "스킬북";
                case SoulTournamentWare.Flag: return offer.Flag != null ? SoulFlagArt.Subtitle(offer.Flag) : "깃발";
                default: return $"{Mathf.Max(1, c.GoodsFloor - 2)}~{c.GoodsFloor}층 영혼 1개";
            }
        }

        // What a draw holds, short (its card).
        static string Holds(SoulTournamentOffer offer)
        {
            var c = Campaign;
            if (offer.Kind == SoulTournamentWare.GearBox)
            {
                var odds = c.GearDrawOdds;
                int best = 0;
                for (int i = 0; i < odds.Length; i++) if (odds[i] > 0) best = i + 1;
                return $"{c.GoodsFloor}층 장비 · 최고 {SoulUi.Colored(SoulItemRules.GradeName(best), SoulItemRules.GradeColor(best))}";
            }
            return $"주문 스킬북 {c.SpellDrawPool.Count}종";
        }

        static Sprite BookIcon(SoulActiveSkillData book) => book != null && book.Icon != null ? book.Icon : SoulIconSet.Ui("skill");

        public static Sprite Picture(SoulTournamentOffer offer)
        {
            switch (offer.Kind)
            {
                case SoulTournamentWare.GearBox: return SoulTournamentFx.GearBox;
                case SoulTournamentWare.SpellBox: return SoulTournamentFx.SpellBox;
                case SoulTournamentWare.Soul: return SoulTournamentFx.SoulStone;
                case SoulTournamentWare.Flag: return SoulFlagArt.Emblem(offer.Flag);
                default: return Icon(offer);
            }
        }

        static Sprite Icon(SoulTournamentOffer offer)
        {
            switch (offer.Kind)
            {
                case SoulTournamentWare.Gear: return offer.Item != null ? SoulDescribe.ItemIcon(offer.Item) : SoulIconSet.Ui("equipment");
                case SoulTournamentWare.Book: return BookIcon(offer.Book);
                case SoulTournamentWare.Mercenary: return SoulPortraits.For(offer.Hire.Preview(Campaign.Rules)) ?? SoulIconSet.Ui("race");
                default: return Picture(offer);
            }
        }

        // The offer's picture filling `holder` (a square `size` across).
        static void BigPicture(RectTransform holder, SoulTournamentOffer offer, float size)
        {
            switch (offer.Kind)
            {
                case SoulTournamentWare.Mercenary:
                {
                    var hero = offer.Hire.Preview(Campaign.Rules);
                    var face = SoulUi.Portrait(holder, SoulPortraits.For(hero), size, SoulIconSet.Ui("race"), 2.4f, .34f);
                    face.anchorMin = face.anchorMax = new Vector2(.5f, .5f);
                    face.sizeDelta = new Vector2(size, size);
                    face.GetComponent<Image>().color = HireColor(offer.Hire);
                    SoulKit.JobBadge(face, hero, size * .24f);
                    if (offer.Sold) Dim(face);
                    return;
                }
                case SoulTournamentWare.Gear:
                {
                    var tile = SoulKit.Tile(holder, Icon(offer), size, offer.Item.GradeColor, dim: offer.Sold);
                    tile.anchorMin = tile.anchorMax = new Vector2(.5f, .5f);
                    tile.sizeDelta = new Vector2(size, size);
                    return;
                }
                case SoulTournamentWare.Flag:
                {
                    var tile = SoulFlagArt.Tile(holder, offer.Flag, size, dim: offer.Sold);
                    tile.anchorMin = tile.anchorMax = new Vector2(.5f, .5f);
                    tile.sizeDelta = new Vector2(size, size);
                    return;
                }
                case SoulTournamentWare.Book:
                {
                    var tile = SoulKit.Tile(holder, Icon(offer), size, Parchment, dim: offer.Sold, pad: 6);
                    tile.anchorMin = tile.anchorMax = new Vector2(.5f, .5f);
                    tile.sizeDelta = new Vector2(size, size);
                    return;
                }
                default:
                {
                    var icon = SoulUi.Icon(holder, Picture(offer), size * .9f);
                    icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(.5f, .5f);
                    icon.rectTransform.sizeDelta = new Vector2(size * .9f, size * .9f);
                    if (offer.Sold) icon.color = new Color(1, 1, 1, .3f);
                    else SoulTournamentFx.Bob(icon.rectTransform, 4, 2);
                    return;
                }
            }
        }

        static void Dim(RectTransform picture)
        {
            foreach (var image in picture.GetComponentsInChildren<Image>()) image.color *= new Color(.5f, .5f, .55f, 1);
        }

        // The tooltip (and, for books, the side panel's lines).
        public static List<SoulLine> Lines(SoulTournamentOffer offer)
        {
            var c = Campaign;
            var lines = new List<SoulLine>();
            string block = c.BuyBlock(offer);
            if (block != null && !offer.Sold) lines.Add(new SoulLine(SoulIconSet.Ui("lock"), SoulUi.Colored(block, SoulUi.Bad)));
            switch (offer.Kind)
            {
                case SoulTournamentWare.GearBox:
                {
                    var odds = c.GearDrawOdds;
                    lines.Add(new SoulLine(SoulIconSet.Ui("equipment"), Subtitle(offer)));
                    for (int i = 0; i < odds.Length; i++)
                        if (odds[i] > 0) lines.Add(new SoulLine(null, $"{SoulUi.Colored(SoulItemRules.GradeName(i + 1), SoulItemRules.GradeColor(i + 1))}  {odds[i] * 100:0.#}%"));
                    break;
                }
                case SoulTournamentWare.SpellBox:
                {
                    var names = new List<string>();
                    foreach (var book in c.SpellDrawPool) names.Add(book.SkillName);
                    lines.Add(new SoulLine(SoulIconSet.Ui("skill"), Subtitle(offer)));
                    lines.Add(new SoulLine(null, string.Join(", ", names)));
                    break;
                }
                case SoulTournamentWare.Gear: lines.AddRange(SoulDescribe.EquipmentLines(offer.Item, c.Rules, null)); break;
                case SoulTournamentWare.Book: lines.AddRange(BookLines(offer.Book)); break;
                case SoulTournamentWare.Flag: lines.AddRange(SoulFlagArt.Lines(offer.Flag, c)); break;
                case SoulTournamentWare.Mercenary:
                {
                    var hero = offer.Hire.Preview(c.Rules);
                    lines.Add(new SoulLine(SoulIconSet.Ui("race"), Subtitle(offer)));
                    var stats = new List<string>();
                    foreach (var stat in SoulSheetKit.MainStats) stats.Add($"{SoulDescribe.Colored(c.Rules, stat)} {hero.Stats.Total(stat):0}");
                    lines.Add(new SoulLine(null, string.Join("  ", stats)));
                    var skills = new List<string>();
                    foreach (var skill in hero.AllActiveSkills()) if (!skill.Basic) skills.Add(skill.SkillName);
                    if (skills.Count > 0) lines.Add(new SoulLine(SoulIconSet.Ui("skill"), string.Join(", ", skills)));
                    break;
                }
                default:
                {
                    var names = new List<string>();
                    foreach (var soul in c.SoulStonePool) names.Add(soul.OriginMonster);
                    lines.Add(new SoulLine(SoulIconSet.Ui("soul"), Subtitle(offer)));
                    if (names.Count > 0) lines.Add(new SoulLine(null, string.Join(", ", names)));
                    break;
                }
            }
            return lines;
        }

        // A book's skill as one of the company would have it (one who could learn it, else anyone).
        static List<SoulLine> BookLines(SoulActiveSkillData book)
        {
            var c = Campaign;
            SoulMercenary reader = null;
            foreach (var hero in c.Roster)
                if (c.BookBlock(hero, book, out _) == null) { reader = hero; break; }
            if (reader == null && c.Roster.Count > 0) reader = c.Roster[0];
            if (reader == null) return new List<SoulLine> { new SoulLine(null, book.Description ?? "") };
            return SoulDescribe.SkillLines(reader, book, c.Rules);
        }
    }

    // What a purchase gave, brought out: a draw's chest shakes and bursts in light first; then the prize pops up in its
    // colour with its name. A tap (or 확인) closes it.
    public sealed class SoulTournamentReveal : MonoBehaviour
    {
        RectTransform layer, chest, prize;
        TextMeshProUGUI head, name;
        Button ok;
        Color color;
        bool draw;
        float time;
        bool opened;

        public static void Show(Transform overlay, SoulTournamentOffer offer, object got)
        {
            if (overlay == null) return;
            var shade = SoulUi.Panel("Reveal", overlay, new Color(0, 0, 0, .93f));
            shade.raycastTarget = true;
            SoulUi.Stretch(shade.rectTransform);
            shade.transform.SetAsLastSibling();
            var reveal = shade.gameObject.AddComponent<SoulTournamentReveal>();
            reveal.Build(shade.rectTransform, offer, got);
        }

        void Build(RectTransform layer, SoulTournamentOffer offer, object got)
        {
            this.layer = layer;
            draw = offer.Draw;
            color = ColorOf(got);
            var stage = SoulUi.Rect("Stage", layer);
            stage.anchorMin = stage.anchorMax = new Vector2(.5f, .5f);
            stage.sizeDelta = new Vector2(10, 10);
            stage.anchoredPosition = new Vector2(0, 60);

            if (draw)
            {
                var box = SoulUi.Icon(stage, SoulTournamentShopView.Picture(offer), 240, "Chest");
                chest = box.rectTransform;
                chest.anchorMin = chest.anchorMax = new Vector2(.5f, .5f);
                chest.sizeDelta = new Vector2(240, 240);
                SoulTournamentFx.Glow(stage, Vector2.zero, SoulTournamentPanel.Gold, 340, .25f);
                chest.SetAsLastSibling();
            }

            prize = SoulUi.Rect("Prize", stage);
            prize.anchorMin = prize.anchorMax = new Vector2(.5f, .5f);
            prize.sizeDelta = new Vector2(200, 200);
            Picture(prize, got is SoulMercenary && offer.Hire != null ? offer.Hire.Preview(SoulCampaign.Current.Rules) : got);
            prize.gameObject.SetActive(false);

            head = SoulUi.Text(layer, "획득!", 64, SoulTournamentPanel.Gold, TextAlignmentOptions.Center);
            head.fontStyle = FontStyles.Bold;
            head.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Place(head.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(-600, 210), new Vector2(600, 300));
            head.gameObject.SetActive(false);
            name = SoulUi.Text(layer, NameOf(got, offer), 40, color, TextAlignmentOptions.Center);
            name.fontStyle = FontStyles.Bold;
            SoulUi.FitLine(name, 26);
            SoulUi.Place(name.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(-700, -120), new Vector2(700, -60));
            name.gameObject.SetActive(false);

            ok = SoulUi.Button(layer, "확인", SoulUi.TabActive, Close, 26);
            SoulUi.Place((RectTransform)ok.transform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(-150, -260), new Vector2(150, -180));
            ok.gameObject.SetActive(false);
            SoulUi.Clickable(layer.gameObject).onClick.AddListener(() => { if (opened && time > (draw ? 1.6f : .6f)) Close(); });
            AudioManager.Instance?.Play(draw ? SfxKey.UI_Popup_Open : SfxKey.SKILL_TargetHeal);
            if (!draw) Open();
        }

        void Update()
        {
            time += Time.unscaledDeltaTime;
            if (draw && !opened)
            {
                // the chest shakes harder and harder, then bursts
                float k = Mathf.Clamp01(time / .9f);
                if (chest != null)
                {
                    chest.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(time * 40) * 14 * k);
                    chest.localScale = Vector3.one * (1 + .12f * k);
                }
                if (k >= 1) Open();
            }
            if (opened && prize != null) prize.localRotation = Quaternion.Euler(0, 0, 2 * Mathf.Sin(time * 2));
            if (opened && !ok.gameObject.activeSelf && time > (draw ? 1.4f : .5f))
            {
                ok.gameObject.SetActive(true);
                SoulTournamentFx.PopIn((RectTransform)ok.transform, 0);
            }
        }

        void Open()
        {
            opened = true;
            if (chest != null) chest.gameObject.SetActive(false);
            var at = new Vector2(0, 60);
            SoulTournamentFx.Flash(layer, new Color(1, 1, 1, draw ? .7f : .35f), .45f);
            SoulTournamentFx.Glow(layer, at, color, 380, .22f).transform.SetSiblingIndex(0); // behind the prize
            SoulTournamentFx.Rays(layer, at, color, 16, .035f, 16, 1300).SetSiblingIndex(0);
            SoulTournamentFx.Shockwave(layer, at, new Color(color.r, color.g, color.b, .9f), 200, .6f);
            SoulTournamentFx.Burst(layer, at, color, draw ? 28 : 18, draw ? 620 : 420);
            prize.gameObject.SetActive(true);
            SoulTournamentFx.PopIn(prize, 0, .45f);
            head.gameObject.SetActive(true);
            SoulTournamentFx.PopIn(head.rectTransform, .1f, .35f);
            name.gameObject.SetActive(true);
            SoulTournamentFx.PopIn(name.rectTransform, .25f, .35f);
            AudioManager.Instance?.Play(SfxKey.SKILL_WarBanner);
        }

        void Close()
        {
            if (layer != null) Destroy(layer.gameObject);
        }

        static Color ColorOf(object got)
        {
            switch (got)
            {
                case SoulItem item: return item.GradeColor;
                case SoulActiveSkillData book: return book.Grade >= 3 ? SoulTournamentPanel.Gold : book.Grade == 2 ? new Color(.55f, .75f, 1f) : new Color(.85f, .72f, .5f);
                case SoulData _: return SoulUi.Soul;
                case SoulFlagDef flag: return SoulFlags.GradeColor(flag);
                default: return SoulTournamentPanel.Gold;
            }
        }

        static string NameOf(object got, SoulTournamentOffer offer)
        {
            switch (got)
            {
                case SoulItem item: return SoulDescribe.ItemName(item);
                case SoulActiveSkillData book: return $"스킬북 '{book.SkillName}'";
                case SoulMercenary hero: return $"{hero.Name}  <size=70%>{hero.Job} {hero.LevelText}</size>";
                case SoulData soul: return $"{soul.OriginMonster}의 영혼  <size=70%>{soul.Grade}등급</size>";
                case SoulFlagDef flag: return $"{flag.Name}  <size=70%>{SoulFlags.GradeName(flag)}</size>";
                default: return offer.Name;
            }
        }

        static void Picture(RectTransform holder, object got)
        {
            RectTransform shown;
            switch (got)
            {
                case SoulItem item:
                    shown = SoulKit.Tile(holder, SoulDescribe.ItemIcon(item), 200, item.GradeColor);
                    SoulTooltip.Attach(shown, SoulDescribe.ItemIcon(item), item.Name, () => SoulDescribe.EquipmentLines(item, SoulCampaign.Current.Rules, null));
                    break;
                case SoulActiveSkillData book:
                    shown = SoulKit.Tile(holder, book.Icon != null ? book.Icon : SoulIconSet.Ui("skill"), 200, ColorOf(book), pad: 8);
                    break;
                case SoulMercenary hero:
                    shown = SoulUi.Portrait(holder, SoulPortraits.For(hero), 200, SoulIconSet.Ui("race"), 2.4f, .34f);
                    shown.GetComponent<Image>().color = SoulTournamentPanel.Gold;
                    SoulKit.JobBadge(shown, hero, 48);
                    break;
                case SoulData soul:
                    shown = SoulKit.SoulTile(holder, soul, 200, SoulUi.Soul);
                    SoulKit.GradeTag(shown, soul.Grade);
                    break;
                case SoulFlagDef flag:
                    shown = SoulFlagArt.Tile(holder, flag, 200);
                    SoulTooltip.Attach(shown, SoulFlagArt.Emblem(flag), flag.Name, () => SoulFlagArt.Lines(flag, SoulCampaign.Current));
                    break;
                default:
                    shown = SoulKit.Tile(holder, SoulTournamentFx.Token, 200, SoulTournamentPanel.Gold);
                    break;
            }
            shown.anchorMin = shown.anchorMax = new Vector2(.5f, .5f);
            shown.sizeDelta = new Vector2(200, 200);
            shown.anchoredPosition = Vector2.zero;
        }
    }
}
