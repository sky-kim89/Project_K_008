using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SoulMercenaries
{
    // ── 상점: 구매 | 보관품 ───────────────────────────────────────
    // 구매: goods as tiles with their price in the corner; the selected one is shown in the side panel with the button.
    // Under them 오늘의 물건: a few random goods a day on the merchant's cards (SoulCampaign.ShopCounter), more by the shop's level.
    // 보관품: the supplies in stock and the kept souls.
    // Gear is sold in the armoury (무기고 → 일괄 판매); a shop has to stand for that.

    public sealed class SoulShopPopup : SoulBuildingPopup
    {
        protected override SoulBuildingKind Kind => SoulBuildingKind.Shop;
        protected override string[] Tabs => new[] { "구매", "보관품" };
        SoulSupply selectedSupply;
        SoulMerchantOffer selectedGood; // a pick on the counter (else the supply)

        protected override void BuildBody(RectTransform body, int tab)
        {
            if (tab == 1) { Keep(body); return; }
            var (mainArea, sideArea) = SoulKit.Split(body, 520);
            Buy(SoulKit.Scroll(mainArea), SoulKit.Side(sideArea));
        }

        void Buy(Transform main, Transform side)
        {
            var stock = Campaign.SupplyStock();
            if (selectedSupply == null || !stock.Contains(selectedSupply)) selectedSupply = stock.Count > 0 ? stock[0] : null;
            if (selectedGood != null && !Campaign.ShopCounter.Contains(selectedGood)) selectedGood = null;

            SoulKit.Section(main, "소모품", Campaign.Event == SoulVillageEvent.Festival ? SoulUi.Colored("축제 20% 할인", SoulUi.Good) : null);
            var supplies = SoulKit.FitGrid(main, GoodsWidth, GoodsHeight, 10);
            foreach (var supply in stock)
            {
                var def = supply;
                var tile = GoodsCard(supplies, SoulIconSet.Ui(supply.Icon), supply.Name, Campaign.SupplyPrice(supply), SoulUi.PanelBorder, selectedGood == null && selectedSupply == supply,
                    () => { selectedSupply = def; selectedGood = null; Refresh(); });
                SoulTooltip.Attach(tile, SoulIconSet.Ui(def.Icon), def.Name, () => new List<SoulLine> { new SoulLine(null, def.Description), new SoulLine(null, $"보유 {Campaign.Supply(def.Id)}") });
            }

            var counter = Campaign.ShopCounter;
            if (counter.Count > 0)
            {
                SoulKit.Section(main, "오늘의 물건", $"{counter.FindAll(o => !o.Sold).Count}/{counter.Count}");
                var goods = SoulKit.FitGrid(main, OfferWidth, OfferHeight, 12);
                foreach (var offer in counter)
                {
                    var good = offer;
                    OfferCard(goods, offer, selectedGood == offer, () => { selectedGood = good; Refresh(); }, Campaign.ShopGoodPrice(offer));
                }
            }

            if (selectedGood != null)
            {
                var bought = selectedGood;
                OfferDetail(side, bought, Campaign.ShopGoodPrice(bought), null, () => Campaign.BuyShopGood(bought));
                return;
            }
            if (selectedSupply == null) return;
            var chosen = selectedSupply;
            var picked = SoulKit.Tile(side, SoulIconSet.Ui(chosen.Icon), 88, SoulUi.PanelBorder);
            SoulKit.Header(side, picked, chosen.Name, $"보유 {Campaign.Supply(chosen.Id)}");
            SoulKit.Lines(side, new[] { new SoulLine(null, chosen.Description) });
            int price = Campaign.SupplyPrice(chosen);
            foreach (int amount in new[] { 1, 5 })
            {
                int n = amount;
                SoulKit.Action(side, $"{n}개 구매 — {price * n} 금화", new Color(.2f, .5f, .28f), Campaign.Gold >= price * n,
                    () => Confirm("buy", BuyQuestion($"{chosen.Name} ×{n}", price * n), () => { for (int i = 0; i < n; i++) Campaign.BuySupply(chosen); }), 48, SoulIconSet.Ui("gold"));
            }
        }

        // ── 보관품 ───────────────────────────────────────────────

        void Keep(RectTransform body)
        {
            var main = SoulKit.Scroll(body);
            SoulKit.Section(main, "소모품");
            var supplies = SoulKit.TileGrid(main, 88, 10);
            foreach (var supply in SoulSupplies.All)
            {
                int count = Campaign.Supply(supply.Id);
                if (count <= 0) continue;
                var def = supply;
                var tile = SoulKit.Tile(supplies, SoulIconSet.Ui(supply.Icon), 92, supply.Rare ? SoulUi.Accent : SoulUi.PanelBorder, $"{count}", null, false, false);
                SoulTooltip.Attach(tile, SoulIconSet.Ui(def.Icon), def.Name, () => new List<SoulLine> { new SoulLine(null, def.Description), new SoulLine(null, $"보유 {Campaign.Supply(def.Id)}") });
            }
            if (Campaign.Vault.Count == 0) return;
            SoulKit.Section(main, "영혼", $"{Campaign.Vault.Count}");
            var souls = SoulKit.TileGrid(main, 88, 10);
            foreach (var soul in Campaign.Vault)
            {
                var kept = soul;
                var tile = SoulKit.SoulTile(souls, soul, 92, SoulUi.Soul);
                SoulKit.GradeTag(tile, soul.Grade);
                SoulTooltip.Attach(tile, SoulKit.SoulIcon(kept), $"{kept.OriginMonster}의 영혼", () => SoulLinesFor(kept));
            }
        }
    }
}
