using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SoulMercenaries
{
    // ── 떠돌이 상인: 수레 위의 물건 ──────────────────────────────
    // The cart always has the same eight places in four columns (SoulCampaign.MerchantSlots): what is bought stays in
    // its place as 품절, so nothing moves. One place is today's bargain (특가); 단골 takes a little off everything.
    // A tap picks; the side panel shows the pick with the button.

    public sealed class SoulMerchantPopup : SoulBuildingPopup
    {
        protected override SoulBuildingKind Kind => SoulBuildingKind.Merchant;
        const int Columns = 4;
        SoulMerchantOffer selected;

        protected override void BuildBody(RectTransform body, int tab)
        {
            var stock = Campaign.MerchantStock;
            if (selected != null && !stock.Contains(selected)) selected = null;
            if (selected == null) selected = stock.Find(o => !o.Sold) ?? (stock.Count > 0 ? stock[0] : null);
            var (mainArea, sideArea) = SoulKit.Split(body, 520);
            var main = SoulKit.Scroll(mainArea);
            if (!Campaign.MerchantHere) { SoulKit.Section(main, "수레", "떠났습니다"); return; }

            int left = stock.FindAll(o => !o.Sold).Count, patron = Campaign.MerchantPatron;
            string note = $"{left}/{stock.Count}";
            if (patron > 0) note += "   " + SoulUi.Colored($"단골 Lv.{patron} · {Mathf.RoundToInt(SoulCampaign.PatronCut * patron * 100)}% 할인", SoulUi.Good);
            SoulKit.Section(main, "수레", note);
            var goods = SoulKit.FitGrid(main, OfferWidth, OfferHeight, 12, Columns);
            foreach (var offer in stock)
            {
                var chosen = offer;
                OfferCard(goods, offer, selected == offer, () => { selected = chosen; Refresh(); }, Campaign.MerchantPrice(offer),
                    offer.Deal ? $"특가 -{Mathf.RoundToInt(SoulCampaign.MerchantDealCut * 100)}%" : null);
            }

            if (selected != null) Detail(SoulKit.Side(sideArea), selected);
        }

        void Detail(Transform side, SoulMerchantOffer offer)
        {
            var cuts = new List<string>();
            if (offer.Deal) cuts.Add($"특가 -{Mathf.RoundToInt(SoulCampaign.MerchantDealCut * 100)}%");
            if (Campaign.MerchantPatron > 0) cuts.Add($"단골 -{Mathf.RoundToInt(SoulCampaign.PatronCut * Campaign.MerchantPatron * 100)}%");
            var bought = offer;
            OfferDetail(side, offer, Campaign.MerchantPrice(offer), cuts, () => Campaign.BuyFromMerchant(bought));
        }
    }
}
