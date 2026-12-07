using System.Collections.Generic;
using UnityEngine;

namespace SoulMercenaries
{
    // ── 상점: 오늘의 물건 ────────────────────────────────────────
    // A few random goods on the shop's counter, new every morning (user 2026-12-07: "떠돌이 상인과 비슷하지만 조금 더 안 좋은").
    // Same cards as the merchant's cart (SoulMerchantOffer, 품절 in place), a step worse: gear a grade lower, early books,
    // souls of floors already behind, supplies the shop does not stock yet at a mark-up; no bargain, no 단골, no flags.
    // The shop's level gives the counter more places (ShopGoodsByLevel) — its upgrade shows as a number.
    public sealed partial class SoulCampaign
    {
        enum ShopGoodKind { Gear, Book, Supply, Soul }

        public static readonly int[] ShopGoodsByLevel = { 0, 4, 6, 8 };
        // The counter's places in a fixed order, the first N by the shop's level.
        static readonly ShopGoodKind[] ShopGoodsOrder =
            { ShopGoodKind.Gear, ShopGoodKind.Gear, ShopGoodKind.Book, ShopGoodKind.Supply, ShopGoodKind.Soul, ShopGoodKind.Gear, ShopGoodKind.Supply, ShopGoodKind.Book };

        public readonly List<SoulMerchantOffer> ShopCounter = new List<SoulMerchantOffer>();
        public int ShopGoodsSlots => ShopGoodsByLevel[Mathf.Clamp(Level(SoulBuildingKind.Shop), 0, ShopGoodsByLevel.Length - 1)];

        // Every morning: a new counter.
        public void RollShopGoods()
        {
            ShopCounter.Clear();
            FillShopGoods();
        }

        // Up to the shop's places (a shop raised mid-day fills the new places at once).
        public void FillShopGoods()
        {
            while (ShopCounter.Count < ShopGoodsSlots)
            {
                var kind = ShopGoodsOrder[ShopCounter.Count % ShopGoodsOrder.Length];
                var offer = ShopGood(kind) ?? ShopGood(ShopGoodKind.Gear) ?? ShopSupplyGood(true);
                if (offer == null) break;
                ShopCounter.Add(offer);
            }
        }

        SoulMerchantOffer ShopGood(ShopGoodKind kind)
        {
            switch (kind)
            {
                case ShopGoodKind.Gear: return ShopGearGood();
                case ShopGoodKind.Book: return ShopBookGood();
                case ShopGoodKind.Soul: return ShopSoulGood();
                default: return ShopSupplyGood(false);
            }
        }

        // Gear a grade under the merchant's (2, sometimes 3, +1 a shop level), options as a floor behind would give.
        SoulMerchantOffer ShopGearGood()
        {
            if (Data.Dungeon == null || Data.Dungeon.LootTable.Length == 0) return null;
            var data = Data.Dungeon.LootTable[random.Next(Data.Dungeon.LootTable.Length)];
            var item = new SoulItem(data, Mathf.Min((random.NextDouble() < .35 ? 3 : 2) + ShopTier, SoulItemRules.MaxGrade));
            SoulItemRules.Randomize(item, Mathf.Max(1, ShopFloor - 1 + ShopTier));
            return new SoulMerchantOffer { Item = item, Price = Mathf.RoundToInt(item.Price * 2f) }; // dear: the counter's gear is good (user 2026-12-07)
        }

        // Books a tier under the merchant's best, dearer than the merchant's.
        SoulMerchantOffer ShopBookGood()
        {
            var books = new List<SoulActiveSkillData>();
            if (Data.Dungeon != null)
                foreach (var book in Data.Dungeon.SkillBooks)
                    if (BookOpen(book) && book.BookTier <= Mathf.Max(1, MerchantBookTier - 1) && !ShopCounter.Exists(o => o.Book == book)) books.Add(book);
            if (books.Count == 0) return null;
            var picked = books[random.Next(books.Count)];
            return new SoulMerchantOffer { Book = picked, Price = 300 * picked.BookTier };
        }

        // A soul of the floors a step behind the merchant's, dearer than the merchant's.
        SoulMerchantOffer ShopSoulGood()
        {
            var souls = new List<SoulData>();
            if (Data.Dungeon != null)
                for (int floor = Mathf.Max(1, MerchantSoulFloors.from - 1); floor <= Mathf.Max(1, MerchantSoulFloors.to - 1); floor++)
                    foreach (var monster in Data.Dungeon.Roster(floor).All())
                        if (monster.DroppedSoul != null && !souls.Contains(monster.DroppedSoul)) souls.Add(monster.DroppedSoul);
            if (souls.Count == 0) return null;
            var soul = souls[random.Next(souls.Count)];
            return new SoulMerchantOffer { Soul = soul, Price = 500 * Mathf.Max(1, soul.Grade) };
        }

        // A supply the shelves do not hold yet at this level, at a mark-up (any: one off the shelves, dearer still).
        SoulMerchantOffer ShopSupplyGood(bool any)
        {
            var pool = new List<SoulSupply>();
            foreach (var supply in SoulSupplies.All)
            {
                if (supply.ShopLevel <= 0 || supply.ExtremeOnly && Difficulty != SoulDifficulty.Extreme) continue;
                if (!any && InShop(supply)) continue;
                if (ShopCounter.Exists(o => o.Supply == supply.Id)) continue;
                pool.Add(supply);
            }
            if (pool.Count == 0) return null;
            var picked = pool[random.Next(pool.Count)];
            return new SoulMerchantOffer { Supply = picked.Id, Price = Mathf.RoundToInt(picked.Price * 1.5f) };
        }

        // The counter's goods sell at their own price: no festival, no 상점 할인 (a struck-out price looked cheap, user 2026-12-07).
        public int ShopGoodPrice(SoulMerchantOffer offer) => offer.Price;

        public bool BuyShopGood(SoulMerchantOffer offer)
        {
            if (offer == null || offer.Sold || !ShopCounter.Contains(offer) || Level(SoulBuildingKind.Shop) <= 0) return false;
            int price = ShopGoodPrice(offer);
            if (!Spend(price)) return false;
            offer.Sold = true;
            if (offer.Item != null) Inventory.Add(offer.Item);
            else if (offer.Book != null) Books.Add(offer.Book);
            else if (offer.Soul != null) Vault.Add(offer.Soul);
            else AddSupply(offer.Supply, 1);
            Changed($"상점: {offer.Name} 구매 (-{price})");
            return true;
        }
    }
}
