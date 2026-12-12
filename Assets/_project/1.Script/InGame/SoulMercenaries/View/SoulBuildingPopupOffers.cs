using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace SoulMercenaries
{
    // ── goods cards (SoulMerchantOffer) ──────────────────────────
    // One look for a place on a counter: the merchant's cart and the shop's 오늘의 물건. A picture, the kind top-left,
    // an optional tag top-right (특가), the name, the price pill; 품절 stamped in place once bought. The side panel
    // shows the pick with its buy button.
    public abstract partial class SoulBuildingPopup
    {
        protected const float OfferWidth = 200, OfferHeight = 280, OfferPicture = 132;
        static readonly Color Parchment = new Color(.85f, .75f, .5f);

        protected void OfferCard(Transform grid, SoulMerchantOffer offer, bool picked, UnityAction pick, int price, string tag = null)
        {
            var frame = offer.Sold ? SoulUi.PanelBorder : picked ? SoulUi.TabActive : OfferFrame(offer);
            var card = SoulUi.Framed("Goods", grid, picked ? SoulUi.SelectedBg : SoulKit.CardBg, frame, picked ? 3 : 2);
            card.GetComponent<Image>().raycastTarget = true;
            SoulUi.Clickable(card.gameObject).onClick.AddListener(pick);

            var holder = SoulUi.Rect("Picture", card);
            SoulUi.Place(holder, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(-OfferPicture / 2, -42 - OfferPicture), new Vector2(OfferPicture / 2, -42));
            var tile = OfferPictureTile(holder, offer, OfferPicture, offer.Sold);
            tile.anchorMin = tile.anchorMax = new Vector2(.5f, .5f);
            tile.anchoredPosition = Vector2.zero;
            tile.sizeDelta = new Vector2(OfferPicture, OfferPicture);

            // two tags share the card's top: each keeps to its half; one alone may take the whole width
            bool both = tag != null && !offer.Sold;
            float width = CardWidth(grid);
            float room = both ? (width - 24) / 2 : width - 16;
            OfferTag(card, OfferKindName(offer), OfferFrame(offer), new Vector2(0, 1), new Vector2(8, -8), room);
            if (both) OfferTag(card, tag, SoulUi.Good, new Vector2(1, 1), new Vector2(-8, -8), room);

            var name = SoulUi.Text(card, OfferTitle(offer), 22, offer.Sold ? SoulUi.SubText : Color.white, TextAlignmentOptions.Center);
            SoulUi.FitLine(name, 16);
            // a long gear name ("Armure de chevalier bleu de bronze de belle facture") takes two smaller lines, not "…"
            name.textWrappingMode = TextWrappingModes.Normal;
            name.maxVisibleLines = 2;
            name.lineSpacing = -24;
            name.fontSizeMin = 13;
            name.overflowMode = TextOverflowModes.Ellipsis;
            SoulUi.Place(name.rectTransform, Vector2.zero, new Vector2(1, 0), new Vector2(6, 56), new Vector2(-6, 100));
            OfferPrice(card, offer, price);

            if (offer.Sold) SoulKit.SoldStamp(card);
            SoulTooltip.Attach(card, OfferIcon(offer), offer.Name, () => OfferLines(offer));
        }

        // A card's width before layout has run: the grid's host width shared by its columns (OfferWidth when unknown).
        static float CardWidth(Transform grid)
        {
            var fit = grid.GetComponent<SoulFitGrid>();
            var host = grid.parent as RectTransform;
            if (fit == null || host == null || host.rect.width < 10) return OfferWidth;
            float space = host.rect.width - 16 - 8, gap = fit.spacing.x; // the list's padding, and a little slack
            int columns = fit.Columns > 0 ? fit.Columns : Mathf.Max(1, Mathf.FloorToInt((space + gap) / (fit.MinWidth + gap)));
            return Mathf.Max(OfferWidth, (space - gap * (columns - 1)) / columns);
        }

        // A small dark tag in a corner (the kind top-left, 특가 top-right).
        static void OfferTag(RectTransform card, string text, Color color, Vector2 corner, Vector2 at, float room)
        {
            var tag = SoulUi.Panel("Tag", card, new Color(0, 0, 0, .72f), true);
            tag.raycastTarget = false;
            var rect = tag.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = corner;
            rect.anchoredPosition = at;
            var label = SoulUi.Text(tag.transform, text, 18, color, TextAlignmentOptions.Center);
            label.fontSize = 18;
            label.fontStyle = FontStyles.Bold;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.margin = new Vector4(6, 0, 6, 0);
            SoulUi.Stretch(label.rectTransform);
            rect.sizeDelta = new Vector2(SoulUi.PillWidth(label, text, 20, 60, room), 30);
        }

        // The price on a dark pill: the coin and what it costs today (red when the company has too little); the list
        // price struck out above it when there is a cut.
        void OfferPrice(RectTransform card, SoulMerchantOffer offer, int price)
        {
            var pill = SoulUi.Panel("Price", card, new Color(0, 0, 0, .6f), true);
            pill.raycastTarget = false;
            var rect = pill.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, 0);
            rect.sizeDelta = new Vector2(150, 44);
            rect.anchoredPosition = new Vector2(0, 10);
            var coin = SoulUi.Icon(pill.transform, SoulIconSet.Ui("gold"), 32, "Gold");
            SoulUi.Place(coin.rectTransform, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(10, -16), new Vector2(42, 16));
            var color = offer.Sold ? SoulUi.SubText : Campaign.Gold >= price ? SoulUi.Accent : SoulUi.Bad;
            string text = price < offer.Price ? $"<size=60%><s>{offer.Price}</s></size> {price}" : $"{price}";
            var number = SoulUi.Text(pill.transform, text, 26, color, TextAlignmentOptions.MidlineRight);
            number.fontSize = 26;
            number.fontStyle = FontStyles.Bold;
            number.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Place(number.rectTransform, Vector2.zero, Vector2.one, new Vector2(44, 0), new Vector2(-12, 0));
        }

        // The side panel: the pick, its lines, the cuts (when any) and the buy button.
        protected void OfferDetail(Transform side, SoulMerchantOffer offer, int price, List<string> cuts, UnityAction buy)
        {
            var picture = SoulUi.Rect("Picture", side);
            SoulUi.Layout(picture.gameObject, 132, 132);
            var tile = OfferPictureTile(picture, offer, 132, false);
            SoulUi.Stretch(tile);
            SoulKit.Header(side, picture, OfferTitle(offer), OfferSubtitle(offer));
            SoulKit.Lines(side, OfferLines(offer));

            if (cuts != null && cuts.Count > 0 && !offer.Sold)
                SoulKit.Lines(side, new[] { new SoulLine(SoulIconSet.Ui("gold"), $"{SoulUi.Colored($"<s>{offer.Price}</s>", SoulUi.SubText)} → {SoulUi.Colored($"{price}", SoulUi.Accent)}  {SoulUi.Colored(string.Join(" · ", cuts), SoulUi.Good)}") });

            if (offer.Sold) { SoulKit.Action(side, "품절", SoulUi.TabInactive, false, () => { }, 52, SoulIconSet.Ui("lock")); return; }
            SoulKit.Action(side, $"구매 — {price} 금화", new Color(.2f, .5f, .28f), Campaign.Gold >= price,
                () => Confirm("buy", BuyQuestion(OfferPlain(offer), price), buy), 52, SoulIconSet.Ui("gold"));
        }

        // ── words and pictures ──

        RectTransform OfferPictureTile(Transform parent, SoulMerchantOffer offer, float size, bool dim)
        {
            if (offer.Soul != null)
            {
                var soul = SoulKit.SoulTile(parent, offer.Soul, size, SoulUi.Soul, dim: dim);
                SoulKit.GradeTag(soul, offer.Soul.Grade);
                return soul;
            }
            if (offer.Flag != null) return SoulFlagArt.Tile(parent, offer.Flag, size, dim: dim);
            if (offer.Item != null)
            {
                var gear = SoulKit.Tile(parent, ItemIcon(offer.Item), size, offer.Item.GradeColor, dim: dim);
                OptionMarks(gear, offer.Item, size);
                return gear;
            }
            return SoulKit.Tile(parent, OfferIcon(offer), size, OfferFrame(offer), dim: dim, pad: offer.Book != null ? 6 : 10);
        }

        static Color OfferFrame(SoulMerchantOffer offer)
        {
            if (offer.Item != null) return offer.Item.GradeColor;
            if (offer.Book != null) return Parchment;
            if (offer.Soul != null) return SoulUi.Soul;
            if (offer.Flag != null) return SoulFlags.GradeColor(offer.Flag);
            var supply = SoulSupplies.Get(offer.Supply);
            return supply != null && supply.Rare ? SoulUi.Accent : SoulUi.PanelBorder;
        }

        static string OfferKindName(SoulMerchantOffer offer)
            => offer.Item != null ? "장비" : offer.Book != null ? "스킬북" : offer.Soul != null ? "영혼" : offer.Flag != null ? "깃발" : "소모품";

        static Sprite OfferIcon(SoulMerchantOffer offer)
        {
            if (offer.Item != null) return ItemIcon(offer.Item);
            if (offer.Book != null) return offer.Book.Icon != null ? offer.Book.Icon : SoulIconSet.Ui("skill");
            if (offer.Soul != null) return SoulKit.SoulIcon(offer.Soul);
            if (offer.Flag != null) return SoulFlagArt.Emblem(offer.Flag);
            return SoulIconSet.Ui(SoulSupplies.Get(offer.Supply).Icon);
        }

        static string OfferPlain(SoulMerchantOffer offer)
            => offer.Item != null ? SoulDescribe.ItemName(offer.Item) : offer.Book != null ? $"스킬북 '{offer.Book.SkillName}'" : offer.Name;

        static string OfferTitle(SoulMerchantOffer offer)
            => offer.Item != null ? SoulUi.Colored(SoulDescribe.ItemName(offer.Item), offer.Item.GradeColor) : offer.Book != null ? offer.Book.SkillName : offer.Name;

        string OfferSubtitle(SoulMerchantOffer offer)
        {
            if (offer.Item != null) return SoulDescribe.ItemSummary(offer.Item, Campaign.Rules);
            if (offer.Book != null) return $"{offer.Book.BookTier}급 스킬북";
            if (offer.Soul != null) return $"{offer.Soul.Grade}등급 영혼 · 보관 {Campaign.Vault.FindAll(s => s == offer.Soul).Count}";
            if (offer.Flag != null) return SoulFlagArt.Subtitle(offer.Flag);
            return $"보유 {Campaign.Supply(offer.Supply)}";
        }

        List<SoulLine> OfferLines(SoulMerchantOffer offer)
        {
            if (offer.Item != null) return SoulDescribe.EquipmentLines(offer.Item, Campaign.Rules, null);
            if (offer.Soul != null) return SoulLines(offer.Soul);
            if (offer.Book != null) return new List<SoulLine> { new SoulLine(null, offer.Book.Description ?? "") };
            if (offer.Flag != null) return SoulFlagArt.Lines(offer.Flag, Campaign);
            return new List<SoulLine> { new SoulLine(null, SoulSupplies.Get(offer.Supply).Description) };
        }
    }
}
