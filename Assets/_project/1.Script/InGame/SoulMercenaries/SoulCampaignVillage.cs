using System.Collections.Generic;
using UnityEngine;

namespace SoulMercenaries
{
    // One line of the mercenary codex (추모비): everyone who ever served, the fallen kept with where they fell.
    [System.Serializable]
    public sealed class SoulMercenaryRecord
    {
        public string Id, Name, Race, Job;
        public int Level = 1, Trained, Grade = 9, Kills, Expeditions, JoinedAt, FellOnFloor;
        public SoulRecordStatus Status;
        public string Look; // appearance (JSON) as last seen: the codex draws the fallen from it
        public string Title; // 칭호, as last seen
        public int BestFloor; // the deepest floor it had cleared when last home (its 연대기 notes each new one)
        public List<string> Chronicle = new List<string>(); // 연대기: "N일차 · what happened", oldest first (추모비)
    }

    public enum SoulRecordStatus { Serving, Fallen, Dismissed }

    public enum SoulVillageEvent { None, Festival, Plague, Pilgrim }

    // One place on the merchant's cart. The cart always has the same places (SoulCampaign.MerchantSlots); what is bought
    // stays on it as sold, so the cart never shifts. Price is the list price; Deal: today's bargain (SoulCampaign.MerchantPrice).
    public sealed class SoulMerchantOffer
    {
        public SoulItem Item;
        public string Supply;
        public SoulActiveSkillData Book;
        public SoulData Soul;
        public SoulFlagDef Flag; // 길드 깃발 (sold only here)
        public int Price;
        public bool Sold, Deal;
        public string Name => Item != null ? Item.Name : Book != null ? $"스킬북 '{Book.SkillName}'" : Soul != null ? $"{Soul.OriginMonster}의 영혼" : Flag != null ? Flag.Name : SoulSupplies.Get(Supply)?.Name ?? Supply;
    }

    // Village life beyond the buildings' own services: what the waves held open, the codex of mercenaries, the soul
    // altar, the wandering merchant and what happens from day to day.
    public sealed partial class SoulCampaign
    {
        // ── what the waves held open ─────────────────────────────

        // Quest rewards: −30% for the next return after the company was wiped out.
        public bool Disgraced;
        public float QuestScale => Disgraced ? .7f : 1f;
        // A notice's gold: its own, then 평판 and the board's level (+) and the disgrace (−30%); 던전 탐사 pays as written.
        // paid gold is always a round hundred (user 2026-12-12)
        public int QuestReward(SoulQuest quest) => Mathf.Max(1, Mathf.RoundToInt((quest.Kind == SoulQuestKind.Explore ? quest.Reward : quest.Reward * QuestPay) * GoldRate / 100f)) * 100;

        // Word of a village that holds gets around: every second wave held, a step up for what the merchant brings.
        public int WaveTier => Mathf.Min(WavesCleared / 2, 3);

        // ── 길드 레벨: the company's mercenary levels added up ──────
        // The best GuildLevelHeroes mercenaries (six parties of five), each counted up to Lv.20, so Lv.20 of the guild
        // is every one of them at Lv.20 (600). Quick steps first, slow ones late. It never goes down: a fallen
        // mercenary takes its levels from the sum, not the guild's level (GuildLevelBest, saved).
        public const int MaxGuildLevel = 20, GuildLevelHeroes = 30;
        public static readonly int[] GuildLevelSums = { 0, 10, 20, 35, 50, 70, 95, 120, 150, 180, 215, 250, 290, 330, 370, 415, 460, 505, 550, 600 }; // index: level − 1
        public int GuildLevelBest = 1;

        public int GuildLevelSum
        {
            get
            {
                var levels = new List<int>();
                foreach (var hero in Roster) levels.Add(Mathf.Min(hero.ShownLevel, SoulMercenary.MaxLevel));
                foreach (var trip in Away) foreach (var hero in trip.Party) if (hero.Alive) levels.Add(Mathf.Min(hero.ShownLevel, SoulMercenary.MaxLevel));
                levels.Sort((a, b) => b.CompareTo(a));
                int sum = 0;
                for (int i = 0; i < levels.Count && i < GuildLevelHeroes; i++) sum += levels[i];
                return sum;
            }
        }

        public static int GuildLevelFor(int sum)
        {
            int level = 1;
            while (level < MaxGuildLevel && sum >= GuildLevelSums[level]) level++;
            return level;
        }

        public int GuildLevel => Mathf.Max(GuildLevelBest, GuildLevelFor(GuildLevelSum));
        // The sum the next level wants (-1 at the top).
        public int GuildLevelNext => GuildLevel < MaxGuildLevel ? GuildLevelSums[GuildLevel] : -1;

        // Keeps the best level reached; the news when it rose (null when not). Changed and Return call it.
        string NoteGuildLevel()
        {
            int now = GuildLevel, before = GuildLevelBest;
            if (now <= before) return null;
            GuildLevelBest = now;
            string text = $"길드 Lv.{now} 달성";
            // what the new level opened: plots that may now be built, buildings that may now be raised
            var built = new List<string>();
            var raised = new List<string>();
            foreach (var def in Data.Buildings)
            {
                int level = Level(def.Kind), need = GuildLevelToReach(def.Kind, level + 1);
                if (level >= MaxLevelOf(def.Kind) || need <= before || need > now) continue;
                (level == 0 ? built : raised).Add(def.Name);
            }
            if (built.Count > 0) text += $" — {string.Join(", ", built)} 건설 가능";
            if (raised.Count > 0) text += $" — {string.Join(", ", raised)} 강화 가능";
            return text;
        }

        // The guild's level each building wants, by building (index: the level reached; 1 = built on its empty plot,
        // 0 = gold alone). Light early (day one opens most second levels), the late places and top levels slow. The alchemy workshop: AlchemyGuildLevels.
        static readonly Dictionary<SoulBuildingKind, int[]> GuildLevelForBuilding = new Dictionary<SoulBuildingKind, int[]>
        {
            [SoulBuildingKind.Guild] = new[] { 0, 0, 3, 6, 10, 14 },
            [SoulBuildingKind.Shop] = new[] { 0, 0, 2, 5 },
            [SoulBuildingKind.Storage] = new[] { 0, 0, 3, 7 },
            [SoulBuildingKind.Church] = new[] { 0, 0, 3, 7 },
            [SoulBuildingKind.Board] = new[] { 0, 0, 4, 8 },
            [SoulBuildingKind.Training] = new[] { 0, 2, 5, 8 },
            [SoulBuildingKind.SoulAltar] = new[] { 0, 3, 4, 10 }, // its Lv.2 early: soul Lv.3
            [SoulBuildingKind.Library] = new[] { 0, 4, 7, 11 },
            [SoulBuildingKind.FlagStand] = new[] { 0, 0, 5, 10, 15, 20 }, // its level = open stands (길드 깃발)
        };

        public static int GuildLevelToReach(SoulBuildingKind kind, int level)
        {
            var table = kind == SoulBuildingKind.Alchemy ? AlchemyGuildLevels : GuildLevelForBuilding.TryGetValue(kind, out var own) ? own : null;
            if (table == null) return 0; // (the memorial, the merchant)
            return table[Mathf.Clamp(level, 0, table.Length - 1)];
        }

        public string UpgradeBlock(SoulBuildingKind kind)
        {
            if (kind == SoulBuildingKind.FlagStand && !FlagStandShown) return "1차 웨이브 격퇴 필요";
            int need = GuildLevelToReach(kind, Level(kind) + 1);
            return GuildLevel < need ? $"길드 Lv.{need} 필요" : null;
        }

        // ── mercenary codex (추모비) ──────────────────────────────

        public readonly List<SoulMercenaryRecord> Records = new List<SoulMercenaryRecord>();

        public SoulMercenaryRecord Record(SoulMercenary hero)
        {
            var record = Records.Find(r => r.Id == hero.Id);
            if (record != null) return record;
            record = new SoulMercenaryRecord { Id = hero.Id, Name = hero.Name, Race = hero.Race.Id, Job = hero.Job, JoinedAt = Expeditions, Level = hero.ShownLevel, BestFloor = hero.HighestFloorCleared };
            Records.Add(record);
            Chronicle(hero, string.IsNullOrEmpty(GuildName) ? "용병단 합류" : $"{GuildName} 합류");
            UpdateRecord(hero);
            return record;
        }

        public const int ChronicleLimit = 40;

        // A line of the mercenary's 연대기, dated by the village's day (the oldest go past ChronicleLimit).
        public void Chronicle(SoulMercenary hero, string text)
        {
            var record = hero != null && !string.IsNullOrEmpty(text) ? Records.Find(r => r.Id == hero.Id) : null;
            if (record == null) return; // (a tournament's stand-in, a study's mercenary)
            record.Chronicle.Add($"{SoulClock.Day(Clock)}일차 · {text}");
            while (record.Chronicle.Count > ChronicleLimit) record.Chronicle.RemoveAt(0);
        }

        void UpdateRecord(SoulMercenary hero)
        {
            var record = Records.Find(r => r.Id == hero.Id);
            if (record == null) return;
            for (int milestone = 5; milestone <= hero.ShownLevel; milestone += 5)
                if (milestone > record.Level) Chronicle(hero, $"Lv.{milestone} 달성");
            record.Level = hero.ShownLevel;
            record.Trained = hero.Trained;
            record.Grade = hero.Grade;
            record.Look = JsonUtility.ToJson(hero.Stats.Appearance);
            record.Title = hero.Recruit != null ? hero.Recruit.Title : "";
        }

        // ── soul altar (영혼 제단) ─────────────────────────────────

        public int AltarLevel => Level(SoulBuildingKind.SoulAltar);
        // Taking a soul back out: 150 a grade.
        public int ReleaseCost(SoulData soul) => 150 * Mathf.Max(1, soul.Grade);

        // How high a soul may climb (absorbing it again), by the altar's level (user 2026-12-07): Lv.1 → 1, Lv.2 → 3, Lv.3 → 5.
        // In the dungeon too (SoulDungeonSession.SoulCap, set at launch).
        static readonly int[] SoulLevelCaps = { 1, 1, 3, 5 };
        public int SoulCap => SoulLevelCaps[Mathf.Clamp(AltarLevel, 0, SoulLevelCaps.Length - 1)];
        // The altar level that lifts a cap of this height.
        public static int AltarLevelFor(int soulLevel) => System.Array.FindIndex(SoulLevelCaps, cap => cap >= soulLevel);

        // The same soul it already has: a level up, no slot (SoulMercenary.SoulLevel).
        public string AbsorbBlock(SoulMercenary hero, SoulData soul)
        {
            if (AltarLevel <= 0) return "영혼 제단을 지어야 합니다";
            if (!Roster.Contains(hero)) return "원정 중입니다";
            if (!Vault.Contains(soul)) return "보관 중인 영혼이 아닙니다";
            if (hero.Holds(soul)) return hero.SoulLevelBlock(soul, SoulCap);
            if (!hero.HasFreeSoulSlot) return $"영혼 슬롯이 없습니다 ({SoulMercenary.MilestoneLevels}레벨마다 +1)";
            if (hero.CoreBlocked(soul)) return "종족이 핵심 스킬을 쓸 수 없습니다";
            return null;
        }

        public bool AbsorbAtAltar(SoulMercenary hero, SoulData soul)
        {
            bool again = hero.Holds(soul);
            if (AbsorbBlock(hero, soul) != null || !hero.Absorb(soul, Rules, SoulCap)) return false;
            Vault.Remove(soul);
            Changed(again ? $"{hero.Name}: {soul.OriginMonster}의 영혼 Lv.{hero.SoulLevel(soul)}" : $"{hero.Name}: {soul.OriginMonster}의 영혼 흡수");
            return true;
        }

        // 영혼 포식 at the altar: a kept soul fed to a 영혼술사 — gone from the vault, its grade in stacks (SoulJobGrowth).
        public string FeastBlock(SoulMercenary hero, SoulData soul)
        {
            if (AltarLevel <= 0) return "영혼 제단을 지어야 합니다";
            if (!Roster.Contains(hero)) return "원정 중입니다";
            if (!Vault.Contains(soul)) return "보관 중인 영혼이 아닙니다";
            if (!SoulJobGrowth.Has(hero, SoulGrowthKind.SoulFeast)) return "영혼 포식이 없습니다";
            return null;
        }

        public bool FeastAtAltar(SoulMercenary hero, SoulData soul)
        {
            if (FeastBlock(hero, soul) != null) return false;
            Vault.Remove(soul);
            int stacks = SoulJobGrowth.FeastStacks(soul);
            SoulJobGrowth.Add(hero, SoulGrowthKind.SoulFeast, stacks, Rules);
            Changed($"{hero.Name}: {soul.OriginMonster}의 영혼 포식 (+{stacks})");
            return true;
        }

        // The two copies the altar compares (as it is, and with the soul absorbed or taken out); nulls when it cannot be done.
        public (SoulMercenary before, SoulMercenary after) AltarCopies(SoulMercenary hero, SoulData soul, bool release)
        {
            var before = SoulSave.Clone(hero, Data);
            var after = SoulSave.Clone(hero, Data);
            if (before == null || after == null) return (null, null);
            if (!(release ? after.ReleaseAtChurch(soul, Rules) : after.Absorb(soul, Rules))) return (null, null);
            before.Rebuild(Rules);
            return (before, after);
        }

        public bool Release(SoulMercenary hero, SoulData soul)
        {
            if (AltarLevel <= 0 || !Roster.Contains(hero) || !hero.Souls.Contains(soul) || ReleaseCost(soul) > 0 && !Spend(ReleaseCost(soul))) return false;
            int level = hero.SoulLevel(soul); // every soul it took goes back
            hero.ReleaseAtChurch(soul, Rules);
            for (int i = 0; i < level; i++) Vault.Add(soul);
            Changed($"{hero.Name}: {soul.OriginMonster}의 영혼을 떼어 보관");
            return true;
        }

        // ── the wandering merchant and village events ────────────

        public readonly List<SoulMerchantOffer> MerchantStock = new List<SoulMerchantOffer>();
        public bool MerchantHere => MerchantStock.Count > 0;
        public SoulVillageEvent Event;
        public float PriceScale => Event == SoulVillageEvent.Festival ? .8f : 1f;
        public int ItemPrice(SoulItem item) => Mathf.RoundToInt(item.Price * PriceScale);

        public string EventText
        {
            get
            {
                switch (Event)
                {
                    case SoulVillageEvent.Festival: return "수확 축제 — 상점 20% 할인";
                    case SoulVillageEvent.Plague: return "역병 — 성당 치료비 2배 (만능약 1개를 나눠 받았습니다)";
                    case SoulVillageEvent.Pilgrim: return "순례자 — 오늘 하루 생명의 가호를 무료로 받았습니다";
                    default: return null;
                }
            }
        }

        // A new day: the guild's hires and board, maybe the merchant, maybe an event.
        void NewDay()
        {
            ClearDungeon();
            ClearTournament(); // an ongoing match can continue the next day
            var report = new List<string>();
            VillageTurn(report);
            RefreshOffers();
            ExpireQuests(report);
            RefreshBoard(); // new notices every morning
            RollShopGoods(); // and new goods on the shop's counter
            RecoverMorningCondition();
            if (DayResultPending != null) DayResultPending.Morning = new List<string>(report);
            Note(report);
            Changed($"{SoulClock.Day(Clock)}일차가 밝았습니다");
        }

        // Every day: maybe the merchant, maybe an event (one at a time).
        void VillageTurn(List<string> report)
        {
            MerchantStock.Clear();
            if (random.NextDouble() < .35 + .05 * WaveTier + .03 * MerchantPatron) RollMerchant();
            if (MerchantHere) report.Add("떠돌이 상인이 광장에 왔습니다");
            Event = SoulVillageEvent.None;
            Blessing = null; // the church's blessing lasts the day it was given
            double roll = random.NextDouble();
            if (roll < .15) Event = SoulVillageEvent.Festival;
            else if (roll < .25) Event = SoulVillageEvent.Plague;
            else if (roll < .35) Event = SoulVillageEvent.Pilgrim;
            switch (Event)
            {
                case SoulVillageEvent.Plague: AddSupply("panacea", 1); break;
                case SoulVillageEvent.Pilgrim: Blessing = Blessings[0]; break;
            }
            if (EventText != null) report.Add(EventText);
        }

        // The cart: always eight places in the same order — three pieces of gear (the last a master's piece), a skill book,
        // a soul, three rare supplies (the last maybe the return scroll). One of them is today's bargain.
        public const int MerchantSlots = 8;
        public const float MerchantDealCut = .4f, PatronCut = .04f;
        public const int PatronMax = 5, PatronStep = 3;

        // 단골: every three purchases from the merchant, a level (up to 5): 4% off everything and a little likelier to come.
        public int MerchantPurchases; // saved
        public int MerchantPatron => Mathf.Min(PatronMax, MerchantPurchases / PatronStep);

        public int MerchantPrice(SoulMerchantOffer offer)
            => Mathf.Max(1, Mathf.RoundToInt(offer.Price * (offer.Deal ? 1 - MerchantDealCut : 1) * (1 - PatronCut * MerchantPatron)));

        // The shop's level lifts what comes in, the merchant's cart as well as the shop's counter: 0, 1, 2 for shop Lv.1–3.
        public int ShopTier => Mathf.Clamp(Level(SoulBuildingKind.Shop) - 1, 0, 2);
        int MerchantBookTier => Mathf.Min(3, 1 + WaveTier + ShopTier);
        // The floors its souls come from: the last three cleared, moving up with the shop (at Lv.3 the next floor's too).
        (int from, int to) MerchantSoulFloors
        {
            get
            {
                int to = Mathf.Min(ShopFloor + (ShopTier >= 2 ? 1 : 0), SoulDungeonSession.BaseFloors);
                return (Mathf.Min(to, Mathf.Max(1, ShopFloor - 2 + ShopTier)), to);
            }
        }

        public void RollMerchant()
        {
            MerchantStock.Clear();
            for (int i = 0; i < 3; i++) MerchantStock.Add(MerchantGear(i == 2) ?? MerchantSupply());
            MerchantStock.Add(MerchantBook() ?? MerchantSupply());
            MerchantStock.Add(MerchantSoul() ?? MerchantSupply());
            MerchantStock.Add(MerchantFlag() ?? MerchantSupply()); // a flag, now and then, once the guild is big enough
            MerchantStock.Add(MerchantSupply());
            // the return scroll: now and then, and dear
            MerchantStock.Add(random.NextDouble() < .25
                ? new SoulMerchantOffer { Supply = SoulSupplies.ReturnScroll, Price = SoulSupplies.Get(SoulSupplies.ReturnScroll).Price }
                : MerchantSupply());
            MerchantStock[random.Next(MerchantStock.Count)].Deal = true;
        }

        SoulMerchantOffer MerchantSupply()
        {
            var rare = new List<string> { "panacea", "potion_greater", "scroll_purify", "scroll_gale" };
            foreach (var offer in MerchantStock) if (offer.Supply != null && rare.Count > 1) rare.Remove(offer.Supply);
            var supply = SoulSupplies.Get(rare[random.Next(rare.Count)]);
            return new SoulMerchantOffer { Supply = supply.Id, Price = Mathf.RoundToInt(supply.Price * 1.3f) };
        }

        // Gear made, not found: no special options. A master's piece (명품) is a grade better, sometimes 명장의.
        SoulMerchantOffer MerchantGear(bool masterwork)
        {
            if (Data.Dungeon == null || Data.Dungeon.LootTable.Length == 0) return null;
            var data = Data.Dungeon.LootTable[random.Next(Data.Dungeon.LootTable.Length)];
            int grade = (masterwork ? (random.NextDouble() < .2 + .1 * WaveTier ? 5 : 4) : random.NextDouble() < .3 ? 4 : 3) + ShopTier; // the shop's level lifts the cart too
            var item = new SoulItem(data, Mathf.Min(grade, SoulItemRules.MaxGrade));
            SoulItemRules.Randomize(item, 1 + WaveTier + ShopTier);
            return new SoulMerchantOffer { Item = item, Price = Mathf.RoundToInt(item.Price * 1.2f) };
        }

        SoulMerchantOffer MerchantBook()
        {
            var books = new List<SoulActiveSkillData>();
            if (Data.Dungeon != null) foreach (var book in Data.Dungeon.SkillBooks) if (BookOpen(book) && book.BookTier <= MerchantBookTier) books.Add(book);
            if (books.Count == 0) return null;
            var picked = books[random.Next(books.Count)];
            return new SoulMerchantOffer { Book = picked, Price = 250 * picked.BookTier };
        }

        // A soul of the floors the company has cleared, shown as it is (no stone to guess at).
        SoulMerchantOffer MerchantSoul()
        {
            var souls = new List<SoulData>();
            if (Data.Dungeon != null)
                for (int floor = MerchantSoulFloors.from; floor <= MerchantSoulFloors.to; floor++)
                    foreach (var monster in Data.Dungeon.Roster(floor).All())
                        if (monster.DroppedSoul != null && !souls.Contains(monster.DroppedSoul)) souls.Add(monster.DroppedSoul);
            if (souls.Count == 0) return null;
            var soul = souls[random.Next(souls.Count)];
            return new SoulMerchantOffer { Soul = soul, Price = 400 * Mathf.Max(1, soul.Grade) };
        }

        public bool BuyFromMerchant(SoulMerchantOffer offer)
        {
            if (offer == null || offer.Sold || !MerchantStock.Contains(offer)) return false;
            if (offer.Flag != null && HasFlag(offer.Flag.Id)) return false;
            int price = MerchantPrice(offer);
            if (!Spend(price)) return false;
            offer.Sold = true;
            if (offer.Item != null) Inventory.Add(offer.Item);
            else if (offer.Book != null) Books.Add(offer.Book);
            else if (offer.Soul != null) Vault.Add(offer.Soul);
            else if (offer.Flag != null) BuyFlag(offer.Flag);
            else AddSupply(offer.Supply, 1);
            int patron = MerchantPatron;
            MerchantPurchases++;
            if (MerchantPatron > patron) Note(new List<string> { $"떠돌이 상인의 단골이 되었습니다 — 단골 Lv.{MerchantPatron} ({Mathf.RoundToInt(PatronCut * MerchantPatron * 100)}% 할인)" });
            Changed($"떠돌이 상인: {offer.Name} 구매 (-{price})");
            return true;
        }

        // ── the return: what the village makes of an expedition ──

        void AfterReturn(SoulDungeonSession session, List<string> report)
        {
            Books.AddRange(session.FoundBooks);
            if (session.FoundBooks.Count > 0) report.Add($"스킬북 {session.FoundBooks.Count}권 — 서고에서 쓸 수 있습니다");
            foreach (var hero in session.Mercenaries)
            {
                var record = Record(hero);
                session.Kills.TryGetValue(hero, out int kills);
                record.Kills += kills;
                record.Expeditions++;
                if (hero.HighestFloorCleared > record.BestFloor) { Chronicle(hero, $"{hero.HighestFloorCleared}층 돌파"); record.BestFloor = hero.HighestFloorCleared; }
                foreach (int floor in session.ChallengeWins) Chronicle(hero, $"{floor}층 보스 훈련소 정복");
                UpdateRecord(hero);
                if (!hero.Alive && Kills(session.Challenge)) { record.Status = SoulRecordStatus.Fallen; record.FellOnFloor = session.Floor; }
            }
            bool wiped = session.Defeated;
            Disgraced = wiped;
            if (wiped) report.Add(SoulUi.Colored("전멸한 용병단 — 다음 의뢰 보상 −30%", SoulUi.Bad));
        }
    }
}
