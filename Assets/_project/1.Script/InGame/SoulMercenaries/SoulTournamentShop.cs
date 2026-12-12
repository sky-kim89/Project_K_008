using System.Collections.Generic;
using UnityEngine;

namespace SoulMercenaries
{
    // What the tournament shop sells. The two draws (뽑기) are always there; the rest is the day's.
    public enum SoulTournamentWare { GearBox, SpellBox, Mercenary, Gear, Book, Soul, Flag }

    public sealed class SoulTournamentOffer
    {
        public SoulTournamentWare Kind;
        public int Price;                 // tokens
        public SoulItem Item;             // Gear: the piece itself, its options as rolled
        public SoulActiveSkillData Book;  // Book
        public SoulHireOffer Hire;        // Mercenary: who it is (its preview is the hire)
        public SoulFlagDef Flag;          // Flag: 길드 깃발 (sold only here)
        public bool Sold;
        public bool Draw => Kind == SoulTournamentWare.GearBox || Kind == SoulTournamentWare.SpellBox;

        // A short word for its kind (the tag on its card).
        public string KindName
        {
            get
            {
                switch (Kind)
                {
                    case SoulTournamentWare.GearBox:
                    case SoulTournamentWare.SpellBox: return "뽑기";
                    case SoulTournamentWare.Mercenary: return "용병";
                    case SoulTournamentWare.Gear: return "장비";
                    case SoulTournamentWare.Book: return "스킬북";
                    case SoulTournamentWare.Flag: return "깃발";
                    default: return "영혼석";
                }
            }
        }

        public string Name
        {
            get
            {
                switch (Kind)
                {
                    case SoulTournamentWare.GearBox: return "장비 뽑기";
                    case SoulTournamentWare.SpellBox: return "주문 스킬 뽑기";
                    case SoulTournamentWare.Mercenary: return Hire != null ? Hire.Name : "용병";
                    case SoulTournamentWare.Gear: return Item != null ? Item.Name : "장비";
                    case SoulTournamentWare.Book: return Book != null ? $"스킬북 '{Book.SkillName}'" : "스킬북";
                    case SoulTournamentWare.Flag: return Flag != null ? Flag.Name : "깃발";
                    default: return "무작위 영혼석";
                }
            }
        }
    }

    // ── the tournament shop (토너먼트 상점) ──
    // Tokens buy: an equipment draw and a spell-book draw (always), and the day's goods — a mercenary, a piece of gear with
    // its options as they are, a skill book, a soul stone with a soul of the floors the company knows inside. New goods
    // every day; gold brings new ones sooner (dearer each time that day).
    public sealed partial class SoulCampaign
    {
        public const int ShopGoods = 4, GearDrawPrice = 1, SpellDrawPrice = 2, SoulStonePrice = 3, ShopRefreshBase = 200;
        public readonly List<SoulTournamentOffer> TournamentShop = new List<SoulTournamentOffer>();
        public int ShopDay = -1, ShopRefreshes; // saved
        public int ShopRefreshCost => ShopRefreshBase * (1 + ShopRefreshes);
        int ShopFloor => Mathf.Clamp(FloorsCleared, 1, SoulDungeonSession.BaseFloors);
        // The league lifts the goods: gear and souls of floors further down, higher book tiers, 정예 (실버) and 전설 (플래티넘)
        // mercenaries, more goods on the shelf.
        public int GoodsFloor => Mathf.Clamp(ShopFloor + TournamentTier, 1, SoulDungeonSession.BaseFloors);
        int GoodsCount => ShopGoods + TournamentTier / 2;

        // Today's goods (a new day: new ones, and the refresh is cheap again).
        public List<SoulTournamentOffer> Shop
        {
            get
            {
                int day = SoulClock.Day(Clock);
                if (ShopDay != day) { ShopDay = day; ShopRefreshes = 0; StockShop(); }
                return TournamentShop;
            }
        }

        public string ShopRefreshBlock => TournamentLock ?? (Gold < ShopRefreshCost ? "금화 부족" : null);

        public bool RefreshShop()
        {
            var _ = Shop;
            if (ShopRefreshBlock != null || !Spend(ShopRefreshCost)) return false;
            ShopRefreshes++;
            StockShop();
            Changed("토너먼트 상점의 물건이 바뀌었습니다");
            return true;
        }

        void StockShop()
        {
            TournamentShop.Clear();
            TournamentShop.Add(new SoulTournamentOffer { Kind = SoulTournamentWare.GearBox, Price = GearDrawPrice });
            TournamentShop.Add(new SoulTournamentOffer { Kind = SoulTournamentWare.SpellBox, Price = SpellDrawPrice });
            var kinds = new List<SoulTournamentWare> { SoulTournamentWare.Mercenary, SoulTournamentWare.Gear, SoulTournamentWare.Book, SoulTournamentWare.Soul };
            for (int i = 0; i < GoodsCount; i++)
            {
                var offer = Goods(kinds[random.Next(kinds.Count)]);
                if (offer != null) TournamentShop.Add(offer);
            }
            var flag = ShopFlag(); // 길드 깃발, now and then
            if (flag != null) TournamentShop.Add(flag);
        }

        SoulTournamentOffer Goods(SoulTournamentWare kind)
        {
            switch (kind)
            {
                case SoulTournamentWare.Mercenary:
                {
                    var taken = new HashSet<string>(Fallen);
                    foreach (var hero in Roster) taken.Add(hero.Name);
                    foreach (var trip in Away) foreach (var hero in trip.Party) taken.Add(hero.Name);
                    foreach (var offer in TournamentShop) if (offer.Hire != null) taken.Add(offer.Hire.Name);
                    var pool = new List<SoulRecruitData>();
                    foreach (var entry in Data.Recruits)
                        if (entry != null && entry.Template != null && !taken.Contains(entry.DisplayName)
                            && (entry.Rarity == SoulStyleRarity.Normal || entry.Rarity == SoulStyleRarity.Special && TournamentTier >= 1 || TournamentTier >= 3)) pool.Add(entry);
                    if (pool.Count == 0) return Goods(SoulTournamentWare.Gear);
                    var recruit = pool[random.Next(pool.Count)];
                    var hire = OfferFor(recruit);
                    hire.Career = null; hire.CareerTier = hire.Extras = 0; // 경력 용병 come from the guild only
                    int price = recruit.Rarity == SoulStyleRarity.Rare ? 8 : recruit.Rarity == SoulStyleRarity.Special ? 6 : 4;
                    return new SoulTournamentOffer { Kind = kind, Hire = hire, Price = price };
                }
                case SoulTournamentWare.Gear:
                {
                    var item = RollGear(SoulDropSource.HiddenChest);
                    return item != null ? new SoulTournamentOffer { Kind = kind, Item = item, Price = Mathf.Max(2, item.Grade) } : null;
                }
                case SoulTournamentWare.Book:
                {
                    var books = ShopBooks(false);
                    if (books.Count == 0) return null;
                    var book = books[random.Next(books.Count)];
                    return new SoulTournamentOffer { Kind = kind, Book = book, Price = 2 * book.BookTier };
                }
                default:
                    return new SoulTournamentOffer { Kind = SoulTournamentWare.Soul, Price = SoulStonePrice };
            }
        }

        // What the draws and the soul stone can give (the shop shows them): the equipment draw's grade odds, the spell
        // books in the spell draw, the souls a stone may hold.
        public float[] GearDrawOdds => SoulItemRules.GradeOdds(GoodsFloor, SoulDropSource.Elite, 5 * TournamentTier);
        public List<SoulActiveSkillData> SpellDrawPool => ShopBooks(true);
        public List<SoulData> SoulStonePool
        {
            get
            {
                var souls = new List<SoulData>();
                if (Data.Dungeon != null)
                    for (int floor = Mathf.Max(1, GoodsFloor - 2); floor <= GoodsFloor; floor++)
                        foreach (var monster in Data.Dungeon.Roster(floor).All())
                            if (monster.DroppedSoul != null && !souls.Contains(monster.DroppedSoul)) souls.Add(monster.DroppedSoul);
                return souls;
            }
        }

        // What the last purchase gave (SoulItem, SoulActiveSkillData, SoulMercenary or SoulData): the shop's reveal.
        public object LastPrize;

        // Found-like gear of the deepest floor the company has cleared (options rolled as in the dungeon).
        SoulItem RollGear(SoulDropSource source)
        {
            var pool = Data.Dungeon != null ? Data.Dungeon.LootTable : null;
            return pool != null && pool.Length > 0 ? SoulItemRules.Roll(pool, GoodsFloor, source, 5 * TournamentTier, random) : null;
        }

        // Books of the tiers the village has word of (WaveTier); spells only: those cast (주문).
        List<SoulActiveSkillData> ShopBooks(bool spells)
        {
            var list = new List<SoulActiveSkillData>();
            if (Data.Dungeon == null) return list;
            foreach (var book in Data.Dungeon.SkillBooks)
                if (BookOpen(book) && book.BookTier <=Mathf.Min(3, 1 + WaveTier + TournamentTier / 2) && (!spells || book.Trigger == SoulTrigger.Cast)) list.Add(book);
            if (spells && list.Count == 0) return ShopBooks(false);
            return list;
        }

        // A soul of the floors the company has been down to (its stone kept it): to the altar's vault.
        SoulData RollSoul()
        {
            var souls = new List<SoulData>();
            if (Data.Dungeon != null)
                for (int floor = Mathf.Max(1, GoodsFloor - 2); floor <= GoodsFloor; floor++)
                    foreach (var monster in Data.Dungeon.Roster(floor).All())
                        if (monster.DroppedSoul != null) souls.Add(monster.DroppedSoul);
            return souls.Count > 0 ? souls[random.Next(souls.Count)] : null;
        }

        public string BuyBlock(SoulTournamentOffer offer)
        {
            if (TournamentLock != null) return TournamentLock;
            if (offer == null || !TournamentShop.Contains(offer) || offer.Sold) return "품절";
            if (offer.Kind == SoulTournamentWare.Flag && (offer.Flag == null || HasFlag(offer.Flag.Id))) return "이미 가진 깃발";
            if (Tokens < offer.Price) return "토큰 부족";
            if (offer.Kind == SoulTournamentWare.Mercenary)
            {
                if (Level(SoulBuildingKind.Guild) <= 0) return "길드를 지어야 합니다";
                if (HeadCount >= RosterLimit) return "용병단 정원이 찼습니다";
            }
            return null;
        }

        // What was bought (its name), or null.
        public string BuyFromTournament(SoulTournamentOffer offer)
        {
            if (BuyBlock(offer) != null) return null;
            string got;
            LastPrize = null;
            switch (offer.Kind)
            {
                case SoulTournamentWare.GearBox:
                {
                    var item = RollGear(SoulDropSource.Elite);
                    if (item == null) return null;
                    Inventory.Add(item);
                    got = item.Name;
                    LastPrize = item;
                    break;
                }
                case SoulTournamentWare.SpellBox:
                {
                    var books = ShopBooks(true);
                    if (books.Count == 0) return null;
                    var book = books[random.Next(books.Count)];
                    Books.Add(book);
                    got = $"스킬북 '{book.SkillName}'";
                    LastPrize = book;
                    break;
                }
                case SoulTournamentWare.Mercenary:
                {
                    var hire = offer.Hire;
                    var hero = hire.Make(Rules, hire.Template.Id + "_hire" + (++hired));
                    hero.NatureId = hire.Preview(Rules).NatureId;
                    hero.Rebuild(Rules);
                    Roster.Add(hero);
                    SeatFor()?.Members.Add(hero);
                    ApplyGuildStats();
                    Record(hero);
                    got = hire.Name;
                    LastPrize = hero;
                    break;
                }
                case SoulTournamentWare.Gear:
                    Inventory.Add(offer.Item);
                    got = offer.Item.Name;
                    LastPrize = offer.Item;
                    break;
                case SoulTournamentWare.Book:
                    Books.Add(offer.Book);
                    got = $"스킬북 '{offer.Book.SkillName}'";
                    LastPrize = offer.Book;
                    break;
                case SoulTournamentWare.Flag:
                    BuyFlag(offer.Flag);
                    got = offer.Flag.Name;
                    LastPrize = offer.Flag;
                    break;
                default:
                {
                    var soul = RollSoul();
                    if (soul == null) return null;
                    Vault.Add(soul);
                    got = $"{soul.OriginMonster}의 영혼";
                    LastPrize = soul;
                    break;
                }
            }
            Wallet.Spend(eItem.TournamentToken, offer.Price);
            if (!offer.Draw) offer.Sold = true;
            Changed(); // (no toast: the shop's reveal shows what came out — SoulTournamentReveal)
            return got;
        }
    }
}
