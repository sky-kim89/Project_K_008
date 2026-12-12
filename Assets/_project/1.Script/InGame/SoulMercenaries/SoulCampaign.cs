using System;
using System.Collections.Generic;
using UnityEngine;

namespace SoulMercenaries
{
    public sealed class SoulHireOffer
    {
        public SoulRecruitData Recruit;  // who (null: a plain one of `Template`, named `Name`)
        public SoulMercenaryData Template;
        public string Name;
        public int Price;
        public int GearGrade = 2;    // the gear the hire brings (rolled with the offer, so the preview is the hire)
        public int Level = 1;        // the level it comes at (grade, guild, its own luck: SoulCampaign.HireLevel), every pick already made
        public SoulCampaign Campaign; // who makes those picks (the cards it draws)
        public int Seed;           // the company's: makes this one its own (SoulMercenary.Vary; 0: as the data says)
        // 경력 용병 (SoulCareer, guild Lv.10 on): a career talent at a level, and passives known on top of its picks
        // (which ones: drawn from its seed, so the preview is the hire). Both are in the price.
        public SoulTalentData Career;
        public int CareerTier, Extras;
        // 숨은 재능 (전승, SoulCampaign.RollHidden): a talent its job never has, at Lv.1 — very rare, never in the price.
        public SoulTalentData Hidden;
        SoulMercenary preview;

        public SoulStyleRarity Rarity => Recruit != null ? Recruit.Rarity : SoulStyleRarity.Normal;

        public static SoulHireOffer Of(SoulRecruitData recruit, int price, int gearGrade)
            => new SoulHireOffer { Recruit = recruit, Template = recruit.Template, Name = recruit.DisplayName, Price = price, GearGrade = gearGrade };

        // The mercenary this offer would be, for the guild's detail view (not on the roster).
        public SoulMercenary Preview(SoulStatRules rules) => preview ?? (preview = Make(rules, Template.Id + "_offer_" + Name));

        public SoulMercenary Make(SoulStatRules rules, string id)
        {
            int top = Recruit != null && Recruit.Rarity == SoulStyleRarity.Rare ? 4 : 3;
            var hero = SoulDungeonSession.RecruitOne(Template, rules, id, Name, Mathf.Clamp(GearGrade, 1, top), Recruit != null ? Recruit.Race : null);
            if (Level > 1) hero.RestoreProgress(Level, 0, Level - 1, 0, 0);
            SoulHireStyles.Apply(hero, Recruit, rules);
            if (Seed != 0) hero.Vary(Seed ^ SoulMercenary.Hash(Name), rules);
            if (Career != null && CareerTier > 0) hero.GrantTalent(Career, CareerTier);
            if (Hidden != null) { hero.GrantTalent(Hidden, 1); hero.Rebuild(rules); }
            if (Extras > 0 && Campaign != null) Campaign.GrantExtraPassives(hero, Extras, new System.Random(Seed ^ SoulMercenary.Hash(Name) ^ 0x3c9e));
            // the levels it comes with, picked already: the same cards each time, so the one on the list is the one hired
            if (Campaign != null && hero.PendingLevels > 0) Campaign.AutoPick(hero, new System.Random(Seed ^ SoulMercenary.Hash(Name) ^ 0x7a1d));
            return hero;
        }
    }

    public enum SoulDifficulty { Normal, Hard, Extreme }

    public sealed class SoulBlessing
    {
        public string Id, Name, Description;
        public int Cost, ChurchLevel;
        public SoulStatBonus[] Bonuses;
    }

    // A mercenary in a slot of the training ground: paid up front, one more pick when the time is up. Going down to the
    // dungeon pauses it (Paused: the minutes left; the slot stays taken) and it goes on when the mercenary is back.
    public sealed class SoulDrill
    {
        public float EndsAt;
        public float Paused = -1;
        public bool IsPaused => Paused >= 0;
        public float Left(float clock) => IsPaused ? Paused : UnityEngine.Mathf.Max(0, EndsAt - clock);
    }

    // The campaign between dungeons: gold, the roster and who goes down, what the party owns, the village buildings.
    // Lives across scene loads (Current); the dungeon takes the party from here and hands it back (Depart / Return).
    public sealed partial class SoulCampaign
    {
        public static SoulCampaign Current;

        // Seats in a party: PartySize (by the guild's level, SoulGuildPerks); MaxParty is the most it can ever be.
        public const int MaxParty = 5;
        // A company made outside 창단 (tests, the village opened with no save) has the first two of the village's
        // starting roster; a new game draws FoundingSize at the 창단 table. Everyone else is hired at the guild.
        public const int StartingMercenaries = 2;
        // Mercenaries lost in the dungeon (for the village log) — only at 최상; below it the fallen come home hurt.
        public readonly List<string> Fallen = new List<string>();

        // Chosen when the company starts (새로 시작), kept for the whole game. Only 최상 lets the dungeon kill for good:
        // below it one who falls down there is carried home with FallenWounds wounds.
        public SoulDifficulty Difficulty = SoulDifficulty.Normal;
        public bool Permadeath => Difficulty == SoulDifficulty.Extreme;
        // The dungeon's depth and the waves to hold by difficulty: 보통 8, 어려움 9, 최상 10 (wave N opens once floor N is
        // cleared, the last one once the deepest floor's boss is down).
        public static int FloorsOf(SoulDifficulty difficulty) => SoulDungeonSession.BaseFloors + Mathf.Clamp((int)difficulty, 0, SoulDungeonSession.MaxFloors - SoulDungeonSession.BaseFloors);
        public int FinalFloor => FloorsOf(Difficulty);
        // The job bundles this company meets (SoulLegacy.JobBundles), fixed when it was founded: every bundle for a
        // company made outside a new game (tests, sparring).
        public int JobBundles = SoulLegacy.BundleCount;
        public bool JobOpen(string job) => SoulLegacy.BundleOf(job) <= JobBundles;
        public bool BookOpen(SoulActiveSkillData book) => SoulLegacy.BookOpen(book, JobBundles);
        // 전승: the difficulties cleared before this company was founded (0–3, SoulLegacy.MaxLegacy) — one past the
        // job bundles' first for a new game; nothing for a company made outside one (tests, studies keep the base game).
        public int Legacy;
        // For views: does falling in the dungeon kill for good in the game being played (a sandbox run: yes)?
        public static bool DeathIsFinal => Current == null || Current.Permadeath;
        // The boss portal is a training hall (user 2026-12-05): nobody dies there, at 최상 too — the fallen come home hurt.
        public bool Kills(bool challenge) => Permadeath && !challenge;
        public static bool DeathIsFinalIn(bool challenge) => !challenge && DeathIsFinal;
        // A report's tag for one who fell: 사망 when it is gone from the company (최상, not the boss portal), else 쓰러짐.
        public string FallTag(string id) => Permadeath && FindHero(id) == null ? "사망" : "쓰러짐";
        // A building this game has: all of them. The 추모비 once stood only where the dungeon kills for good (최상); since it
        // keeps every mercenary's 연대기 (user 2026-12-04) it stands in every game — its tablet of the fallen only at 최상.
        public bool HasBuilding(SoulBuildingKind kind) => true;
        public static string FallenText(string name, bool challenge = false)
            => DeathIsFinalIn(challenge) ?$"{name} 사망 — 다시 돌아오지 않습니다" : $"{name} 쓰러짐 — 부상 {FallenWounds}로 마을에 실려 갑니다";
        public const int FallenWounds = 5;
        public static string DifficultyName(SoulDifficulty difficulty)
            => difficulty == SoulDifficulty.Extreme ? "최상" : difficulty == SoulDifficulty.Hard ? "어려움" : "보통";
        public readonly SoulVillageData Data;
        public SoulStatRules Rules => Data.StatRules;
        // Gold, soul stones and supplies are counted in ItemData (the game's currency store): the live campaign
        // uses the saved one, a test or sparring campaign its own.
        public readonly ItemData Wallet;
        public int Gold => Wallet.Get(eItem.Gold);
        public int Stones => Wallet.Get(eItem.SoulStone);

        public void SetAmount(eItem item, int value)
        {
            int now = Wallet.Get(item);
            if (value > now) Wallet.Add(item, value - now);
            else if (value < now) Wallet.Spend(item, now - value);
        }
        public readonly List<SoulMercenary> Roster = new List<SoulMercenary>();
        public readonly List<SoulItem> Inventory = new List<SoulItem>();
        public readonly List<SoulData> Vault = new List<SoulData>();
        public readonly Dictionary<SoulBuildingKind, int> Levels = new Dictionary<SoulBuildingKind, int>();
        public readonly List<SoulHireOffer> Offers = new List<SoulHireOffer>();
        public readonly List<string> Log = new List<string>();
        public SoulBlessing Blessing;
        public int Expeditions;
        public int Revision { get; private set; } // bumps on every change: views rebuild on it
        readonly System.Random random;
        int hired;
        public int HiredCount { get => hired; set => hired = value; }

        // A campaign with nothing in it yet (SoulSave fills it from a save).
        SoulCampaign(SoulVillageData data, ItemData wallet, int seed)
        {
            Data = data ?? throw new ArgumentNullException(nameof(data));
            random = new System.Random(seed);
            Wallet = wallet ?? new ItemData();
            SyncParties();
            BeginDayResult();
        }

        public static SoulCampaign Empty(SoulVillageData data, ItemData wallet = null) => new SoulCampaign(data, wallet, System.Environment.TickCount & int.MaxValue);

        // founding: the starting mercenaries are drawn at the 창단 table (SoulCampaignFounding) instead of the founders.
        // tutorial (said yes on 새 게임): a sound first table (TutorialTable) and the 던전 탐사 notice taken; without it the
        // company starts with no notice taken.
        public SoulCampaign(SoulVillageData data, int seed, ItemData wallet = null, bool founding = false, int jobBundles = 0, bool tutorial = false)
        {
            Data = data ?? throw new ArgumentNullException(nameof(data));
            if (jobBundles > 0) { JobBundles = Mathf.Clamp(jobBundles, 1, SoulLegacy.BundleCount); Legacy = Mathf.Clamp(JobBundles - 1, 0, SoulLegacy.MaxLegacy); }
            random = new System.Random(seed);
            WorldSeed = seed;
            Wallet = wallet ?? new ItemData();
            SyncParties();
            SetAmount(eItem.Gold, data.StartingGold);
            SetAmount(eItem.SoulStone, data.StartingStones);
            foreach (var supply in SoulSupplies.All) SetAmount(supply.Item, 0);
            Potions = data.StartingPotions;
            foreach (var start in StartingSupplies) SetAmount(SoulSupplies.Get(start.id).Item, start.count);
            foreach (var building in data.Buildings) Levels[building.Kind] = building.Kind == SoulBuildingKind.FlagStand ? 0 : building.StartLevel; // 깃발대: after the first wave (OpenFlagStand)
            var (front, back) = SoulGuildNames.Roll(new System.Random(seed ^ 0x6d1f));
            GuildName = SoulGuildNames.Of(front, back);
            if (founding)
            {
                BeginFounding();
                if (tutorial) TutorialTable();
            }
            else
            {
                // no founding table (tests, a village opened without a save): the first of the starting jobs
                for (int i = 0; i < data.StartingRoster.Length && Roster.Count < StartingMercenaries; i++)
                    if (data.StartingRoster[i] != null) Roster.Add(SoulDungeonSession.RecruitOne(data.StartingRoster[i], Rules));
                SeatStarters();
            }
            RefreshOffers();
            RefreshBoard();
            RollShopGoods();
            if (tutorial) Active.Add(StarterQuest());
            BeginDayResult();
        }

        void Changed(string message = null)
        {
            RepackLast();
            Revision++;
            string guild = NoteGuildLevel();
            if (guild != null) { Log.Insert(0, guild); if (Log.Count > 12) Log.RemoveAt(12); }
            var flags = NoteFlags();
            if (flags != null) foreach (var news in flags) { Log.Insert(0, news); if (Log.Count > 12) Log.RemoveAt(12); }
            if (string.IsNullOrEmpty(message)) return;
            Log.Insert(0, message);
            if (Log.Count > 12) Log.RemoveAt(12);
        }

        // A change made from outside (the cheat window): views rebuild, the message goes to the log.
        public void Touch(string message = null) => Changed(message);

        bool Spend(int cost)
        {
            return cost >= 0 && Wallet.Spend(eItem.Gold, cost);
        }

        // ── buildings ────────────────────────────────────────────

        public int Level(SoulBuildingKind kind) => Levels.TryGetValue(kind, out int level) ? level : 0;

        public SoulBuildingDef Building(SoulBuildingKind kind)
        {
            foreach (var building in Data.Buildings) if (building.Kind == kind) return building;
            return default;
        }

        // The top level of a building: one per entry of its cost list (the guild 5, most others 3).
        public int MaxLevelOf(SoulBuildingKind kind) => Building(kind).UpgradeCosts?.Length ?? 0;

        // Gold for the next level, or -1 when already at the top.
        public int UpgradeCost(SoulBuildingKind kind)
        {
            int level = Level(kind);
            var costs = Building(kind).UpgradeCosts;
            return costs == null || level >= costs.Length ? -1 : costs[level];
        }

        public bool Upgrade(SoulBuildingKind kind)
        {
            int cost = UpgradeCost(kind);
            if (cost < 0 || UpgradeBlock(kind) != null || !Spend(cost)) return false;
            Levels[kind] = Level(kind) + 1;
            if (kind == SoulBuildingKind.Guild) { SyncParties(); RefreshOffers(); }
            if (kind == SoulBuildingKind.Board) RefreshBoard();
            if (kind == SoulBuildingKind.Shop) FillShopGoods();
            if (kind == SoulBuildingKind.Church && Level(kind) == 1) RefreshOffers();
            SoulHall.Built(this);
            Changed(Level(kind) == 1 ? $"{Building(kind).Name} 건설 완료" : $"{Building(kind).Name} Lv.{Level(kind)}로 강화");
            return true;
        }

        // ── guild: roster, hiring, quests ────────────────────────

        // The company's size by guild level (8 → 50), never below every party the guild can field plus two on the bench.
        public const int MaxRoster = 50;
        static readonly int[] RosterByGuild = { 6, 8, 14, 22, 34, 50 };
        public int RosterLimit => Mathf.Min(MaxRoster, Mathf.Max(RosterByGuild[Mathf.Clamp(Level(SoulBuildingKind.Guild), 0, RosterByGuild.Length - 1)], PartyLimit * PartySize + 2));

        // The day's candidates from the roster (Data.Recruits, founders aside): (2 + the guild's level) × 2 of them (OffersPer), never one
        // who is in the company (home or away) or has fallen, 정예 and 전설 only once the guild is big enough; priests
        // only once the church stands, and then one of them for sure. Each is always the same person and asks the same
        // price (more for a higher grade).
        public void RefreshOffers()
        {
            Offers.Clear();
            var taken = new HashSet<string>(Fallen);
            foreach (var hero in Roster) taken.Add(hero.Name);
            foreach (var trip in Away) foreach (var hero in trip.Party) taken.Add(hero.Name);
            bool church = Level(SoulBuildingKind.Church) > 0;
            var pool = new List<SoulRecruitData>();
            foreach (var entry in Data.Recruits)
                if (entry != null && entry.Template != null && !taken.Contains(entry.DisplayName) && (church || !IsPriest(entry)) && HireOpen(entry) && JobOpen(entry.Job)) pool.Add(entry);
            if (Legacy > 0)
            {
                // 전승: 정예·전설 a little likelier to come first (each draws a time to arrive; a higher weight, sooner)
                var arrives = new Dictionary<SoulRecruitData, double>();
                foreach (var entry in pool) arrives[entry] = -Math.Log(1 - random.NextDouble()) / SoulLegacy.HireWeight(entry.Rarity, Legacy);
                pool.Sort((a, b) => arrives[a].CompareTo(arrives[b]));
            }
            else
                for (int i = pool.Count - 1; i > 0; i--) { int j = random.Next(i + 1); var t = pool[i]; pool[i] = pool[j]; pool[j] = t; }
            int wanted = (2 + Level(SoulBuildingKind.Guild)) * OffersPer + ExtraOffers;
            int count = Mathf.Min(pool.Count, wanted);
            // a mix of jobs: one of each (in the shuffled order) comes first, then whoever else
            var mixed = new List<SoulRecruitData>();
            var jobs = new HashSet<string>();
            foreach (var entry in pool) if (jobs.Add(entry.Job)) mixed.Add(entry);
            foreach (var entry in pool) if (!mixed.Contains(entry)) mixed.Add(entry);
            var chosen = mixed.GetRange(0, count);
            // healers are church-trained: once the church stands, one priest is always among them
            if (church && !chosen.Exists(IsPriest))
            {
                var priest = pool.Find(IsPriest);
                if (priest != null) { if (chosen.Count >= count && chosen.Count > 0) chosen[chosen.Count - 1] = priest; else chosen.Add(priest); }
            }
            foreach (var entry in chosen) Offers.Add(OfferFor(entry));
            FillWithPlainHires(wanted - Offers.Count, church, taken);
            Changed();
        }

        // The named table runs dry (at 최상 the dead never come back): plain 일반 mercenaries of the open jobs — the jobs
        // missing from the list first — fill the rest, each with a name nobody in the table or the company has.
        void FillWithPlainHires(int missing, bool church, HashSet<string> taken)
        {
            if (missing <= 0 || Data.Recruits == null) return;
            var jobs = new List<SoulMercenaryData>();
            var names = new HashSet<string>(taken);
            foreach (var entry in Data.Recruits)
            {
                if (entry == null || entry.Template == null) continue;
                names.Add(entry.DisplayName);
                if (entry.Rarity != SoulStyleRarity.Normal || !JobOpen(entry.Job) || (!church && IsPriest(entry)) || jobs.Contains(entry.Template)) continue;
                jobs.Add(entry.Template);
            }
            foreach (var offer in Offers) names.Add(offer.Name);
            if (jobs.Count == 0) return;
            jobs.Sort((a, b) => Offers.FindAll(o => o.Template == a).Count.CompareTo(Offers.FindAll(o => o.Template == b).Count));
            for (int i = 0; i < missing; i++)
            {
                var template = jobs[i % jobs.Count];
                string name = SoulPlainNames.Pick(random, names);
                if (name == null) return;
                names.Add(name);
                bool priest = System.Array.IndexOf(Data.PriestTemplates, template) >= 0;
                float swing = 1 + PriceSwing * (float)(new System.Random(WorldSeed ^ SoulMercenary.Hash(name) ^ 0x2f6b).NextDouble() * 2 - 1);
                int luck = new System.Random(WorldSeed ^ SoulMercenary.Hash(name) ^ 0x51c3).Next(2);
                Offers.Add(new SoulHireOffer
                {
                    Template = template, Name = name, Seed = WorldSeed, Campaign = this,
                    Price = Mathf.Max(50, Mathf.RoundToInt((Data.HirePrice + (priest ? 100 : 0)) * swing / 10f) * 10),
                    GearGrade = Mathf.Clamp(Level(SoulBuildingKind.Guild), 1, 3),
                    Level = Mathf.Clamp(1 + Mathf.Max(0, Level(SoulBuildingKind.Guild) - 1) / 2 + luck, 1, SoulMercenary.MaxLevel),
                });
                RollCareer(Offers[Offers.Count - 1]);
                RollHidden(Offers[Offers.Count - 1]);
            }
        }

        // 숨은 재능 (전승, from the first clear): very rarely a person is born with a weapon, magic or body talent that
        // neither its job nor its own kit has (검사 with 원소 마법) — the common skills of it open to it then. Always the
        // same for that person in this company (its seed), so the save keeps nothing.
        public void RollHidden(SoulHireOffer offer)
        {
            offer.Hidden = null;
            float chance = SoulLegacy.HiddenTalentChance(Legacy);
            if (chance <= 0 || Data.AllTalents == null || offer.Template == null) return;
            var dice = new System.Random(WorldSeed ^ SoulMercenary.Hash(offer.Name) ^ 0x1d7f);
            if (dice.NextDouble() >= chance) return;
            var race = offer.Recruit != null && offer.Recruit.Race != null ? offer.Recruit.Race : offer.Template.Race;
            bool Has(SoulTalentGrant[] grants, SoulTalentData talent) => grants != null && Array.Exists(grants, g => g.Talent == talent);
            var open = new List<SoulTalentData>();
            foreach (var talent in Data.AllTalents)
            {
                if (talent == null || talent.Innate || talent.MaxTier == 0 || talent.Kind > SoulTalentKind.Body
                    || !string.IsNullOrEmpty(talent.JobOnly) || !string.IsNullOrEmpty(talent.RaceOnly)) continue;
                if (Has(offer.Template.Talents, talent) || Array.IndexOf(offer.Template.FavoredTalents ?? Array.Empty<SoulTalentData>(), talent) >= 0
                    || (offer.Recruit != null && Has(offer.Recruit.Talents, talent))) continue;
                if (race != null && (Has(race.Talents, talent) || Array.IndexOf(race.ForbiddenTalents ?? Array.Empty<SoulTalentData>(), talent) >= 0)) continue;
                open.Add(talent);
            }
            if (open.Count > 0) offer.Hidden = open[dice.Next(open.Count)];
        }

        // 경력 용병: from guild Lv.10 on (the company's level, SoulCareer.GuildLevelFrom), some candidates come with a career
        // talent (Lv.1–3) and 0–3 passives on top, at a price for each. Always the same for that person in this company.
        public void RollCareer(SoulHireOffer offer)
        {
            offer.Career = null; offer.CareerTier = 0; offer.Extras = 0;
            if (GuildLevel < SoulCareer.GuildLevelFrom || Data.AllTalents == null) return;
            var careers = new List<SoulTalentData>();
            foreach (var talent in Data.AllTalents) if (talent != null && talent.Kind == SoulTalentKind.Career) careers.Add(talent);
            if (careers.Count == 0) return;
            var dice = new System.Random(WorldSeed ^ SoulMercenary.Hash(offer.Name) ^ 0x6ca1);
            if (dice.NextDouble() >= SoulCareer.Chance) return;
            offer.Career = careers[dice.Next(careers.Count)];
            offer.CareerTier = Mathf.Min(offer.Career.MaxTier, 1 + SoulCareer.Pick(dice, SoulCareer.TierWeights));
            offer.Extras = SoulCareer.Pick(dice, SoulCareer.ExtraWeights);
            offer.Price += SoulCareer.Price(offer.CareerTier, offer.Extras);
        }

        // Passives a hire already knows besides its picks (경력 용병): of those its level-ups could offer (its job's and the
        // common ones), drawn by `dice`; fewer when not that many are open to it.
        public void GrantExtraPassives(SoulMercenary hero, int count, System.Random dice)
        {
            var open = new List<SoulPassiveSkillData>();
            foreach (var passive in Data.TrainingPassives)
                if (CanLearn(hero, passive) && LevelSkill(hero, passive)) open.Add(passive);
            for (int i = 0; i < count && open.Count > 0; i++)
            {
                int at = dice.Next(open.Count);
                hero.LearnPassive(open[at]);
                open.RemoveAt(at);
            }
        }

        // 새로고침 (길드): other candidates now, for gold.
        public const int OfferRerollCost = 100;
        public const int OffersPer = 2; // candidates for each step of the guild (and of 인맥)
        public bool RerollOffers()
        {
            if (Level(SoulBuildingKind.Guild) <= 0 || !Spend(OfferRerollCost)) return false;
            RefreshOffers();
            Changed($"새 고용 후보가 왔습니다 (-{OfferRerollCost})");
            return true;
        }

        // What the guild asks for someone: the base, a priest's church fee, the grade, then each one's own asking (PriceSwing
        // either way, the same for that person in this company, to 10 gold); 전설 bring a grade better gear.
        public const float PriceSwing = .2f;
        public SoulHireOffer OfferFor(SoulRecruitData entry)
        {
            float asked = Data.HirePrice + (IsPriest(entry) ? 100 : 0) + SoulHireStyles.Premium(entry.Rarity) + entry.PriceShift;
            float swing = 1 + PriceSwing * (float)(new System.Random(WorldSeed ^ SoulMercenary.Hash(entry.DisplayName) ^ 0x2f6b).NextDouble() * 2 - 1);
            var offer = SoulHireOffer.Of(entry, Mathf.Max(50, Mathf.RoundToInt(asked * swing / 10f) * 10),
                Mathf.Clamp(Level(SoulBuildingKind.Guild), 1, 3) + SoulHireStyles.GearBonus(entry.Rarity));
            offer.Seed = WorldSeed;
            offer.Level = HireLevel(entry);
            offer.Campaign = this;
            RollCareer(offer);
            RollHidden(offer);
            return offer;
        }

        // The level a hire comes at: 1, the grade's (일반 +0, 정예 +1, 전설 +2), one more for each two guild levels past
        // the first, and its own luck (+0–1, the same for that person in this company).
        public int HireLevel(SoulRecruitData entry)
        {
            int guild = Mathf.Max(0, Level(SoulBuildingKind.Guild) - 1) / 2;
            int luck = new System.Random(WorldSeed ^ SoulMercenary.Hash(entry.DisplayName) ^ 0x51c3).Next(2);
            return Mathf.Clamp(1 + SoulHireStyles.LevelBonus(entry.Rarity) + guild + luck, 1, SoulMercenary.MaxLevel);
        }

        bool IsPriest(SoulRecruitData entry) => System.Array.IndexOf(Data.PriestTemplates, entry.Template) >= 0;

        // Who comes to the guild grows with it: 정예 from guild level 2, 전설 from level 3.
        public const int SpecialGuildLevel = 2, RareGuildLevel = 4; // 정예 from guild level 2, 전설 from 4
        public bool HireOpen(SoulRecruitData entry)
            => entry.Rarity == SoulStyleRarity.Normal || HireGuildLevel >= (entry.Rarity == SoulStyleRarity.Rare ? RareGuildLevel : SpecialGuildLevel); // 명성: a level early

        public bool Hire(SoulHireOffer offer)
        {
            if (!Offers.Contains(offer) || HeadCount >= RosterLimit || Level(SoulBuildingKind.Guild) <= 0 || !Spend(offer.Price)) return false;
            // a hire brings the gear the template lists, worn and bound: 조잡한–평범한 early, better with the guild
            var hero = offer.Make(Rules, offer.Template.Id + "_hire" + (++hired));
            hero.NatureId = offer.Preview(Rules).NatureId; // the one met on the hire list, nature and all
            hero.Rebuild(Rules);
            Roster.Add(hero);
            SeatFor()?.Members.Add(hero);
            ApplyGuildStats();
            Offers.Remove(offer);
            Record(hero);
            SoulHall.Hired(this, hero);
            Changed(offer.Recruit != null && offer.Rarity != SoulStyleRarity.Normal
                ? $"{offer.Name}({offer.Recruit.ShownTitle}) 합류"
                : $"{offer.Name}({offer.Template.Job}) 고용");
            return true;
        }

        public bool Dismiss(SoulMercenary hero)
        {
            if (!Roster.Contains(hero) || Roster.Count <= 1) return false;
            Roster.Remove(hero); PartyOf(hero)?.Members.Remove(hero);
            Record(hero).Status = SoulRecordStatus.Dismissed;
            // bound gear leaves with its wearer (design: equipment cannot be taken back)
            Changed($"{hero.Name} 해고 — 장비도 함께 떠났습니다");
            return true;
        }

        // ── equipment (guild roster) ─────────────────────────────
        // Six slots: main hand, off hand, body, head, two accessories. What goes on is bound for good — it cannot
        // be taken off, and whatever it replaces is destroyed (DESIGN_EQUIPMENT_MERCENARIES.md §4).

        public const int AccessorySlots = 2;

        // A bow takes both hands, but its quiver hangs beside it.
        public static bool Quivered(SoulItem main, SoulItem off) => main != null && off != null && main.WeaponTag == "bow" && off.Data.Kind == "화살통";

        public static string EquipBlock(SoulMercenary hero, SoulItem item)
        {
            if (item.Slot == SoulEquipSlot.OffHand)
            {
                var main = hero.Equipped(SoulEquipSlot.MainHand);
                if (main != null && main.TwoHanded && !Quivered(main, item)) return $"양손 무기({main.Name})를 들고 있습니다";
            }
            return null;
        }

        // A weapon a weapon talent masters (활 → 궁술) in the hands of one who has none of those talents: its skills stay
        // shut and it only swings untrained. Null when the weapon needs no talent, or the mercenary (or the piece) has one.
        public static SoulTalentData MissingWeaponTalent(SoulMercenary hero, SoulItem item)
        {
            if (hero == null || item == null || item.Slot != SoulEquipSlot.MainHand || string.IsNullOrEmpty(item.WeaponTag)) return null;
            var all = Current?.Data != null ? Current.Data.AllTalents : null;
            if (all == null) return null;
            SoulTalentData need = null;
            foreach (var talent in all)
            {
                if (talent == null || talent.Kind != SoulTalentKind.Weapon || talent.WeaponTags == null || System.Array.IndexOf(talent.WeaponTags, item.WeaponTag) < 0) continue;
                if (hero.TalentTier(talent) > 0) return null;
                foreach (var grant in item.Data.Talents ?? System.Array.Empty<SoulTalentGrant>()) if (grant.Talent == talent) return null;
                if (need == null) need = talent;
            }
            return need;
        }

        // What equipping this destroys. Accessories fill a free slot first; with both taken, `replace` (or the
        // first one) goes. A two-handed weapon takes the off hand with it.
        public static List<SoulItem> Replaced(SoulMercenary hero, SoulItem item, SoulItem replace = null)
        {
            var lost = new List<SoulItem>();
            if (item.Slot == SoulEquipSlot.Accessory)
            {
                var worn = hero.Equipment.FindAll(e => e.Slot == SoulEquipSlot.Accessory);
                if (worn.Count >= AccessorySlots) lost.Add(replace != null && worn.Contains(replace) ? replace : worn[0]);
                return lost;
            }
            var same = hero.Equipped(item.Slot);
            if (same != null) lost.Add(same);
            if (item.Slot == SoulEquipSlot.MainHand && item.TwoHanded)
            {
                var off = hero.Equipped(SoulEquipSlot.OffHand);
                if (off != null && !Quivered(item, off)) lost.Add(off);
            }
            return lost;
        }

        // What a find is worth to this one (0: nothing for it): an upgrade of the same kind (한손검, 판금 갑옷 …) as what
        // it wears in that slot, or an empty slot it suits — armour or a helmet it can carry without being weighed
        // down, a shield for one who fights in front, a 마도서 for a mage, a 화살통 for a bow, a 성물 for a priest — or
        // an accessory for a free (or less useful) slot. Compare useful bonuses, including material and enchants,
        // rather than price. What it replaces goes back to the storehouse (the bag, down there).
        public static int UpgradeGain(SoulMercenary hero, SoulItem item, out SoulItem replace)
        {
            replace = null;
            if (EquipBlock(hero, item) != null || MissingWeaponTalent(hero, item) != null) return 0;
            float value = Usefulness(hero, item);
            if (value <= 0) return 0;
            if (item.Slot == SoulEquipSlot.Accessory)
            {
                var worn = hero.Equipment.FindAll(e => e.Slot == SoulEquipSlot.Accessory);
                if (worn.Count < AccessorySlots) return Mathf.Max(1, Mathf.RoundToInt(value * 100));
                worn.Sort((a, b) => Usefulness(hero, a).CompareTo(Usefulness(hero, b)));
                replace = worn[0];
                return Mathf.RoundToInt((value - Usefulness(hero, replace)) * 100);
            }
            var current = hero.Equipped(item.Slot);
            if (Burdened(hero, item, current)) return 0;
            if (current == null) return Suits(hero, item) ? Mathf.Max(1, Mathf.RoundToInt(value * 100)) : 0;
            if (current.Data.Kind != item.Data.Kind || current.TwoHanded != item.TwoHanded) return 0;
            float lost = 0;
            foreach (var old in Replaced(hero, item)) lost += Usefulness(hero, old);
            return Mathf.RoundToInt((value - lost) * 100);
        }

        // What an item's bonuses are worth to this one: each bonus in units of the best enchant of its stat, times
        // how much the stat matters to it (StatWorth).
        public static float Usefulness(SoulMercenary hero, SoulItem item)
        {
            float total = 0;
            foreach (var bonus in item.Bonuses) total += StatWorth(hero, bonus.Stat) * bonus.Value / StatUnit(bonus.Stat);
            return total;
        }

        // One unit of a stat: the best enchant of it (1 when no enchant rolls it).
        public static float StatUnit(StatType stat)
        {
            float unit = 0;
            foreach (var option in SoulItemRules.Enchants) if (option.Stat == stat && option.Values.Length > 0) unit = Mathf.Max(unit, option.Values[option.Values.Length - 1]);
            return unit > 0 ? unit : 1;
        }

        // 운 helps only the 길잡이 (its sense, its finds); 마력, MP and spell power only those who cast; a main stat in
        // its tendencies fully, in its weak ones not at all, others a little; HP, armour, resistances … anyone.
        public static float StatWorth(SoulMercenary hero, StatType stat)
        {
            bool caster = SoulMercenaryData.IsMageJob(hero.Job) || hero.Job == "성직자" || hero.Job == "소환사" || hero.Job == "사령술사" || hero.Job == "성기사" || hero.Job == "마검사" || hero.Job == "영혼술사";
            if (stat == StatType.Luck) return hero.Job == "길잡이" ? 1f : 0f;
            if (stat == StatType.Magic || stat == StatType.MaxMp || stat == StatType.MpRegen || stat == StatType.SpellPower || stat == StatType.ManaRegenRate) return caster ? 1f : 0f;
            if (!HeroStatPipeline.IsUpper(stat)) return .6f;
            if (System.Array.IndexOf(hero.WeakGrowth, stat) >= 0) return 0f;
            foreach (var weight in hero.GrowthWeights) if (weight.Stat == stat && weight.Value > 0) return 1f;
            return .4f;
        }

        // An empty slot this find belongs in.
        static bool Suits(SoulMercenary hero, SoulItem item)
        {
            switch (item.Slot)
            {
                case SoulEquipSlot.Body: case SoulEquipSlot.Head: return true;
                case SoulEquipSlot.OffHand:
                    var main = hero.Equipped(SoulEquipSlot.MainHand);
                    string kind = item.Data.Kind ?? "";
                    if (kind == "마도서") return SoulMercenaryData.IsMageJob(hero.Job);
                    if (kind == "성물") return hero.Job == "성직자";
                    if (kind == "화살통") return main != null && main.WeaponTag == "bow";
                    bool shield = kind.Contains("방패") || kind.Contains("버클러");
                    return shield && (hero.Role == SoulRole.Tank || hero.Role == SoulRole.Melee) && !SoulDungeonSession.Backliner(hero);
                default: return false; // a weapon only ever replaces one of its kind
            }
        }

        // Worn instead of `current`, this would weigh it down (load over 100%: 무거움).
        static bool Burdened(SoulMercenary hero, SoulItem item, SoulItem current)
            => (hero.GearWeight - (current != null ? current.Weight : 0) + item.Weight) / SoulItemRules.CarryLimit(hero.Stats.Total(StatType.Strength)) > 1f;

        // The one of these a find is worth most to, and what it would replace (null: nobody needs it).
        public static SoulMercenary BestTaker(IEnumerable<SoulMercenary> heroes, SoulItem item, out SoulItem replace)
        {
            SoulMercenary best = null;
            replace = null;
            int bestGain = 0;
            foreach (var hero in heroes)
            {
                if (hero == null) continue;
                int gain = UpgradeGain(hero, item, out var old);
                if (gain > bestGain) { best = hero; bestGain = gain; replace = old; }
            }
            return best;
        }

        // Puts it on; returns what it replaced (the caller puts that back in the storehouse / the bag).
        public static List<SoulItem> Wear(SoulMercenary hero, SoulItem item, SoulItem replace, SoulStatRules rules)
        {
            var lost = Replaced(hero, item, replace);
            foreach (var old in lost) hero.Equipment.Remove(old);
            hero.Equipment.Add(item);
            float hp = hero.Hp;
            hero.Rebuild(rules);
            hero.Hp = Mathf.Min(hp, hero.Stats.Total(StatType.MaxHp));
            return lost;
        }

        // 자동 장착 (guild): the storehouse's best for this one, slot by slot, as long as something is an upgrade
        // (UpgradeGain — the same judgement as in the dungeon). What it replaces goes back to the storehouse.
        public SoulItem NextUpgrade(SoulMercenary hero, out SoulItem replace)
        {
            replace = null;
            SoulItem best = null;
            int bestGain = 0;
            foreach (var item in Inventory)
            {
                int gain = UpgradeGain(hero, item, out var old);
                if (gain > bestGain) { best = item; bestGain = gain; replace = old; }
            }
            return best;
        }

        public List<SoulItem> AutoEquip(SoulMercenary hero)
        {
            var worn = new List<SoulItem>();
            if (hero == null || !Roster.Contains(hero)) return worn;
            for (int guard = 0; guard < 12; guard++)
            {
                var item = NextUpgrade(hero, out var replace);
                if (item == null || !Equip(hero, item, replace)) break;
                worn.Add(item);
            }
            return worn;
        }

        // What a swap would change on this one, stat by stat (0 left out): two copies made the same way — as it is and
        // with the swap — so only the swap tells between them (a copy lacks what the village lays on top: the guild's
        // abilities, a blessing …); add the change to the mercenary's own numbers.
        public Dictionary<StatType, float> SwapChanges(SoulMercenary hero, SoulItem item, SoulItem replace = null)
        {
            var changes = new Dictionary<StatType, float>();
            var (before, after) = SwapCopies(hero, item, replace);
            if (before == null || after == null) return changes;
            foreach (StatType stat in System.Enum.GetValues(typeof(StatType)))
            {
                float change = after.Stats.Total(stat) - before.Stats.Total(stat);
                if (Mathf.Abs(change) >= .005f) changes[stat] = change;
            }
            return changes;
        }

        // The two copies SwapChanges compares, rebuilt (null when the mercenary cannot be copied): for numbers that are
        // worked out from the stats (action speed, move speed …), compare these with SoulDescribe.CombatValue.
        public (SoulMercenary before, SoulMercenary after) SwapCopies(SoulMercenary hero, SoulItem item, SoulItem replace = null)
        {
            var before = SoulSave.Clone(hero, Data);
            var after = SoulSave.Clone(hero, Data);
            if (before == null || after == null) return (null, null);
            var gone = new List<int>();
            foreach (var old in Replaced(hero, item, replace)) { int at = hero.Equipment.IndexOf(old); if (at >= 0) gone.Add(at); }
            gone.Sort(); gone.Reverse();
            foreach (int at in gone) if (at < after.Equipment.Count) after.Equipment.RemoveAt(at);
            after.Equipment.Add(item);
            before.Rebuild(Rules);
            after.Rebuild(Rules);
            return (before, after);
        }

        // The helmet's look on or off (like a pattern's lock): its stats count either way.
        public void ToggleHelmet(SoulMercenary hero)
        {
            if (hero == null) return;
            hero.ShowHelmet = !hero.ShowHelmet;
            hero.Rebuild(Rules);
            Changed();
        }

        // 전투 스타일: the guild's call on one axis (the job's recommendation: back to following it).
        public void SetStyle(SoulMercenary hero, SoulStyleAxis axis, int value)
        {
            if (hero == null || !InCompany(hero) || !SoulTemper.Allowed(hero, axis, value)) return;
            KeepRatios(hero, () => hero.SetStyle(axis, value, Rules));
            Changed();
        }

        public bool Equip(SoulMercenary hero, SoulItem item, SoulItem replace = null)
        {
            if (!Inventory.Contains(item) || !Roster.Contains(hero) || EquipBlock(hero, item) != null) return false;
            var lost = Replaced(hero, item, replace);
            foreach (var old in lost) hero.Equipment.Remove(old);
            Inventory.Remove(item);
            Inventory.AddRange(lost); // replaced, not destroyed: back to the storehouse
            hero.Equipment.Add(item);
            hero.Rebuild(Rules);
            Changed($"{hero.Name}: {item.Name} 장착" + (lost.Count > 0 ? $" — {string.Join(", ", lost.ConvertAll(e => e.Name))} 무기고로" : ""));
            return true;
        }

        // ── shop ─────────────────────────────────────────────────

        // 금화 수급 배율 — 에디터에서만 테스트용 10배, 빌드는 1 (밸런스 값).
        // 던전에서 줍는 금화(SoulDungeonSession.FloorGold), 의뢰 보상, 장비·스킬북 판매가에 곱한다 (사는 값은 그대로).
        // 에디터에서는 치트 창(재화 탭)이 바꾸고 기억한다 — SoulCheatWindow.
#if UNITY_EDITOR
        public static float GoldRate = 10f;
#else
        public static float GoldRate = 1f;
#endif

        public static int SellPrice(SoulItem item) => Mathf.RoundToInt(item.SellPrice * GoldRate);

        // 일괄 판매 (무기고): all at once, one line in the log. What sells: what is in the storehouse.
        public int SellMany(IEnumerable<SoulItem> items)
        {
            if (Level(SoulBuildingKind.Shop) <= 0) return 0;
            int gold = 0, count = 0;
            foreach (var item in new List<SoulItem>(items))
            {
                if (!Inventory.Remove(item)) continue;
                gold += SellPrice(item); count++;
            }
            if (count == 0) return 0;
            Wallet.Add(eItem.Gold, gold);
            Changed($"장비 {count}개 판매 (+{gold})");
            return gold;
        }

        // Nobody in the company would put it on (UpgradeGain), and nothing makes it worth keeping for itself (a
        // unique piece, special options): what 일괄 판매 picks by itself.
        public bool Surplus(SoulItem item)
            => !item.Data.Unique && item.Specials.Count == 0 && item.Plus == 0 && Roster.TrueForAll(hero => UpgradeGain(hero, item, out _) <= 0);

        public bool Sell(SoulItem item)
        {
            if (Level(SoulBuildingKind.Shop) <= 0 || !Inventory.Remove(item)) return false;
            Wallet.Add(eItem.Gold, SellPrice(item));
            Changed($"{item.Name} 판매 (+{SellPrice(item)})");
            return true;
        }

        public bool UsePotion(SoulMercenary hero)
        {
            if (Potions <= 0 || hero.Wounds <= 0) return false;
            Potions--;
            hero.HealWounds(1);
            Changed($"{hero.Name}: 회복 포션 — 부상 {hero.Wounds}");
            return true;
        }

        // ── church ───────────────────────────────────────────────

        // A plague doubles the church's prices; its level no longer cuts them (user 2026-12-07: healing is cheap, the cut meant
        // nothing) — it shortens treatment and strengthens the blessings instead (ChurchTimeScale, BlessingScale).
        float ChurchPrice => (Event == SoulVillageEvent.Plague ? 2 : 1) * ChurchDiscount;

        // Per church level above 1: treatment 25% shorter (Lv.3 half), blessings 25% stronger (Lv.3 ×1.5).
        public const float ChurchTimeCut = .25f, BlessingStep = .25f;
        int ChurchStep => Mathf.Max(0, Level(SoulBuildingKind.Church) - 1);
        public float ChurchTimeScale => Mathf.Max(.1f, 1 - ChurchTimeCut * ChurchStep);
        public float BlessingScale => 1 + BlessingStep * ChurchStep;

        public int HealCost(SoulMercenary hero) => Mathf.RoundToInt(25 * hero.Wounds * ChurchPrice * LevelPrice(hero));

        // The church asks more for a veteran (late gold, user 2026-12-05) — but only past Lv.10: early prices stay
        // as they were (user 2026-12-06: the start is slow enough already). +9.5% a level after that (Lv.20 ×1.95).
        public const int ChurchPriceFrom = 10;
        public const float ChurchPerLevel = .095f;
        static float LevelPrice(SoulMercenary hero) => 1 + ChurchPerLevel * Mathf.Max(0, hero.Level - ChurchPriceFrom);

        // Treatment takes village time, the longer the deeper the wounds — short beside a trip (six hours): 2 wounds
        // 20 minutes, one carried home fallen (5) an hour. The mercenary stays in the church meanwhile (no trip; no
        // drill either, as with any wound); the wounds go when it is over.
        static readonly float[] HealMinutesByWounds = { 0, 10, 20, 30, 45, 60 };
        public static float HealMinutes(int wounds) => HealMinutesByWounds[Mathf.Clamp(wounds, 0, HealMinutesByWounds.Length - 1)];
        // At this church: shorter the higher it stands.
        public float HealTime(int wounds) => HealMinutes(wounds) * ChurchTimeScale;

        // Mercenary id → the clock its treatment ends at.
        public readonly Dictionary<string, float> Treatments = new Dictionary<string, float>();
        public bool InTreatment(SoulMercenary hero) => hero != null && Treatments.ContainsKey(hero.Id);
        public float TreatmentLeft(SoulMercenary hero) => hero != null && Treatments.TryGetValue(hero.Id, out float end) ? Mathf.Max(0, end - Clock) : 0;

        // Why this one cannot be treated now (null: it can).
        public string HealBlock(SoulMercenary hero)
        {
            if (Level(SoulBuildingKind.Church) <= 0) return "성당이 없습니다";
            if (hero.Wounds <= 0) return "부상 없음";
            if (InTreatment(hero)) return "치료 중";
            if (Gold < HealCost(hero)) return "금화 부족";
            return null;
        }

        // (a wounded mercenary never drills: its drill waits, paused, until the wounds are gone)
        List<SoulMercenary> Treatable => Roster.FindAll(hero => hero.Wounds > 0 && !InTreatment(hero));

        // Everyone at home who can go in, at once: the sum of their costs.
        public int HealAllCost()
        {
            int cost = 0;
            foreach (var hero in Treatable) cost += HealCost(hero);
            return cost;
        }

        public int HealAllCount => Treatable.Count;

        public bool HealAllAtChurch()
        {
            var hurt = Treatable;
            if (Level(SoulBuildingKind.Church) <= 0 || hurt.Count == 0 || !Spend(HealAllCost())) return false;
            foreach (var hero in hurt) Treatments[hero.Id] = Clock + HealTime(hero.Wounds);
            Changed($"성당에서 {hurt.Count}명 치료 시작");
            return true;
        }

        public bool HealAtChurch(SoulMercenary hero)
        {
            if (HealBlock(hero) != null || !Spend(HealCost(hero))) return false;
            Treatments[hero.Id] = Clock + HealTime(hero.Wounds);
            Changed($"{hero.Name}: 성당에서 치료 시작");
            return true;
        }

        // Treatments whose time is up (or whose wounds a potion already took) end (called as the village clock runs).
        void FinishTreatments()
        {
            if (Treatments.Count == 0) return;
            foreach (var pair in new List<KeyValuePair<string, float>>(Treatments))
            {
                var hero = Roster.Find(h => h.Id == pair.Key);
                if (hero == null) { Treatments.Remove(pair.Key); continue; } // dismissed
                if (Clock < pair.Value && hero.Wounds > 0) continue;
                Treatments.Remove(pair.Key);
                hero.HealWounds(SoulMercenary.MaxWounds);
                Changed($"{hero.Name}: 성당 치료를 마쳤습니다");
            }
        }

        // Wounds gone at once, for gold on top, as a drill is skipped: by the wounds, for the share of the treatment still to run, the whole of it when none is under way. Never for everyone at once: in the church a
        // treatment under way is cut short, at the portal the mercenaries who keep their party home are healed on its card.
        public const int RushCostPerWound = 150;

        public int RushCost(SoulMercenary hero)
        {
            float share = InTreatment(hero) ? Mathf.Clamp01(TreatmentLeft(hero) / Mathf.Max(1, HealTime(hero.Wounds))) : 1;
            return Mathf.CeilToInt(hero.Wounds * RushCostPerWound * ChurchPrice * LevelPrice(hero) * share);
        }

        public int RushCost(List<SoulMercenary> heroes)
        {
            int cost = 0;
            foreach (var hero in heroes) cost += RushCost(hero);
            return cost;
        }

        // Who keeps this party at home and could be healed now (none: it is not wounds that hold it back).
        public List<SoulMercenary> RushList(SoulParty party, bool challenge)
        {
            var list = new List<SoulMercenary>();
            if (Level(SoulBuildingKind.Church) <= 0 || WaveActive || IsAway(party) || challenge && ChallengedToday) return list;
            list.AddRange(party.Members.FindAll(InTreatment));
            if (!challenge) foreach (var hero in TurnBack(party)) if (!list.Contains(hero)) list.Add(hero);
            return list;
        }

        public bool Rush(List<SoulMercenary> heroes, string who)
        {
            if (Level(SoulBuildingKind.Church) <= 0 || heroes.Count == 0 || !Spend(RushCost(heroes))) return false;
            foreach (var hero in heroes)
            {
                Treatments.Remove(hero.Id);
                hero.HealWounds(SoulMercenary.MaxWounds);
            }
            Changed($"{who}: 즉시 치료");
            return true;
        }

        // 컨디션 back at once for gold, by the points missing: a trip's worth (25) costs 100 at a level-1 church.
        public const int RestoreCostPerPoint = 4;
        public int RestoreCost(SoulMercenary hero) => Mathf.CeilToInt((SoulCondition.Max - hero.Condition) * RestoreCostPerPoint * ChurchPrice * LevelPrice(hero));

        List<SoulMercenary> Restorable => Roster.FindAll(hero => hero.Condition < SoulCondition.Max);
        public int RestoreAllCount => Restorable.Count;

        public int RestoreAllCost()
        {
            int cost = 0;
            foreach (var hero in Restorable) cost += RestoreCost(hero);
            return cost;
        }

        // Why this one's 컨디션 cannot be restored now (null: it can).
        public string RestoreBlock(SoulMercenary hero)
        {
            if (Level(SoulBuildingKind.Church) <= 0) return "성당이 없습니다";
            if (hero.Condition >= SoulCondition.Max) return "컨디션 최상";
            if (Gold < RestoreCost(hero)) return "금화 부족";
            return null;
        }

        public bool RestoreCondition(SoulMercenary hero)
        {
            if (RestoreBlock(hero) != null || !Spend(RestoreCost(hero))) return false;
            hero.Condition = SoulCondition.Max;
            Changed($"{hero.Name}: 성당에서 컨디션 회복");
            return true;
        }

        public bool RestoreAllConditions()
        {
            var tired = Restorable;
            if (Level(SoulBuildingKind.Church) <= 0 || tired.Count == 0 || !Spend(RestoreAllCost())) return false;
            foreach (var hero in tired) hero.Condition = SoulCondition.Max;
            Changed($"성당에서 {tired.Count}명 컨디션 회복");
            return true;
        }

        public static readonly SoulBlessing[] Blessings =
        {
            // One blessing a day, on every party that leaves that day (user 2026-12-12: was the next party only), so it costs more (×2.5, then ×1.5 more the same day).
            new SoulBlessing { Id = "life", Name = "생명의 가호", Description = "오늘 출정하는 모든 파티: 최대 HP +20", Cost = 300, ChurchLevel = 1,
                Bonuses = new[] { new SoulStatBonus { Stat = StatType.MaxHp, Value = 20 } } },
            new SoulBlessing { Id = "breath", Name = "숨결의 가호", Description = "오늘 출정하는 모든 파티: 최대 스태미나 +20, 스태미나 재생 +1", Cost = 375, ChurchLevel = 2,
                Bonuses = new[] { new SoulStatBonus { Stat = StatType.MaxStamina, Value = 20 }, new SoulStatBonus { Stat = StatType.StaminaRegen, Value = 1 } } },
            // 이동 속도 (user 2026-12-12): walking pace no longer grows with 민첩, so the church sells a little for one trip (≈ +9%).
            new SoulBlessing { Id = "swift", Name = "신속의 가호", Description = "오늘 출정하는 모든 파티: 이동 속도 +0.3", Cost = 450, ChurchLevel = 2,
                Bonuses = new[] { new SoulStatBonus { Stat = StatType.MoveSpeed, Value = .3f } } },
            new SoulBlessing { Id = "courage", Name = "용기의 가호", Description = "오늘 출정하는 모든 파티: 정신력 +5 (공포에 강해짐)", Cost = 525, ChurchLevel = 3,
                Bonuses = new[] { new SoulStatBonus { Stat = StatType.Will, Value = 5 } } },
        };

        // A blessing as this church gives it: its bonuses × BlessingScale (read when the party leaves).
        public SoulStatBonus[] BlessingBonuses(SoulBlessing blessing)
        {
            if (blessing?.Bonuses == null) return new SoulStatBonus[0];
            float scale = BlessingScale;
            return System.Array.ConvertAll(blessing.Bonuses, b => new SoulStatBonus { Stat = b.Stat, Value = b.Value * scale });
        }

        // "최대 HP +25 · …" at this church's level.
        public string BlessingText(SoulBlessing blessing)
            => string.Join(" · ", System.Array.ConvertAll(BlessingBonuses(blessing), b => $"{SoulDescribe.StatName(Rules, b.Stat)} {SoulDescribe.FineSigned(b.Stat, b.Value)}"));

        public bool Bless(SoulBlessing blessing)
        {
            if (Level(SoulBuildingKind.Church) < blessing.ChurchLevel || Blessing != null || !Spend(blessing.Cost)) return false;
            Blessing = blessing;
            Changed($"{blessing.Name}를 받았습니다 — 오늘 출정하는 모든 파티에 적용");
            return true;
        }

        // ── training ground ──────────────────────────────────────

        // Every level of the training ground is one more slot. Training has no subject: it is one more pick, as a level
        // leaves (SoulLevelOption), MaxTrainings times in a mercenary's life.
        public const int MaxTrainings = 10, TrainingBaseCost = 100;
        public const float TrainingBaseMinutes = 60; // village minutes (1 real second = 1 minute)
        public int TrainingSlots => Level(SoulBuildingKind.Training);

        // Hero id → its training (one at a time), each in a slot.
        public readonly Dictionary<string, SoulDrill> Drills = new Dictionary<string, SoulDrill>();
        public SoulDrill DrillOf(SoulMercenary hero) => hero != null && Drills.TryGetValue(hero.Id, out var drill) ? drill : null;
        public bool IsTraining(SoulMercenary hero) => DrillOf(hero) != null;

        // Dearer the more it was done: base × (1 + n) × (1 + n/4) — 1, 2.5, 4.5, 7, 10 … times the base.
        public int TrainingCost(SoulMercenary hero)
        {
            int n = hero.Trained;
            return Mathf.RoundToInt(TrainingBaseCost * (1 + n) * (1 + n * .25f) * TrainingCostScale);
        }

        // Longer the more it was done: an hour more each time (1 h, 2 h … 10 h).
        public float TrainingMinutes(SoulMercenary hero) => TrainingBaseMinutes * (1 + hero.Trained) * TrainingTimeScale;

        // Skipping is paid on top: what this training cost, for the share of its time still left.
        public int SkipCost(SoulMercenary hero)
        {
            var drill = DrillOf(hero);
            return drill == null ? 0 : Mathf.CeilToInt(TrainingCost(hero) * Mathf.Clamp01(drill.Left(Clock) / TrainingMinutes(hero)));
        }

        // A skill the mercenary could learn: from the pool, its job's (or common), a talent it has (the weapon may come
        // later), not owned yet.
        public static bool CanLearn(SoulMercenary hero, SoulActiveSkillData skill)
            => skill != null && skill.AllowsJob(hero.Job) && (!skill.Ultimate || hero.ShownLevel >= UltimateLevel)
               && (skill.RequiredTalent == null || hero.TalentTier(skill.RequiredTalent) >= skill.TalentTier) && !hero.AllActiveSkills().Contains(skill);
        public static bool CanLearn(SoulMercenary hero, SoulPassiveSkillData passive)
            => passive != null && (string.IsNullOrEmpty(passive.RequiredJob) || passive.RequiredJob == hero.Job)
               && (passive.RequiredTalent == null || hero.TalentTier(passive.RequiredTalent) >= passive.TalentTier) && !hero.OwnedPassives().Contains(passive);

        List<ScriptableObject> Learnable(SoulMercenary hero)
        {
            var result = new List<ScriptableObject>();
            foreach (var skill in Data.TrainingActives) if (CanLearn(hero, skill)) result.Add(skill);
            foreach (var passive in Data.TrainingPassives) if (CanLearn(hero, passive)) result.Add(passive);
            return result;
        }

        public string TrainBlock(SoulMercenary hero)
        {
            if (IsTraining(hero)) return "훈련 중";
            if (hero.Trained >= MaxTrainings) return "훈련 MAX";
            if (InTreatment(hero)) return "치료 중";
            if (hero.Wounds > 0) return "부상 중";
            if (Drills.Count >= TrainingSlots) return "빈 슬롯 없음";
            if (Gold < TrainingCost(hero)) return "금화 부족";
            return null;
        }

        public bool Train(SoulMercenary hero)
        {
            if (TrainBlock(hero) != null || !Spend(TrainingCost(hero))) return false;
            Drills[hero.Id] = new SoulDrill { EndsAt = Clock + TrainingMinutes(hero) };
            Changed(); // (no message: its banner would cover the slots)
            return true;
        }

        public string SkipBlock(SoulMercenary hero)
        {
            var drill = DrillOf(hero);
            if (drill == null) return "훈련 중이 아닙니다";
            if (drill.IsPaused) return Roster.Contains(hero) ? "부상 중" : "원정 중";
            if (Gold < SkipCost(hero)) return "금화 부족";
            return null;
        }

        public bool SkipTraining(SoulMercenary hero)
        {
            if (SkipBlock(hero) != null || !Spend(SkipCost(hero))) return false;
            Drills.Remove(hero.Id);
            Complete(hero);
            return true;
        }

        // Down to the dungeon: the drill stops where it is; back home, it goes on.
        void PauseDrill(SoulMercenary hero)
        {
            var drill = DrillOf(hero);
            if (drill != null && !drill.IsPaused) drill.Paused = drill.Left(Clock);
        }

        // (back wounded: it waits until the wounds are gone — FinishDrills picks it up then)
        void ResumeDrill(SoulMercenary hero)
        {
            var drill = DrillOf(hero);
            if (drill == null || !drill.IsPaused || hero.Wounds > 0) return;
            drill.EndsAt = Clock + drill.Paused;
            drill.Paused = -1;
        }

        // Trainings whose time is up end (called as the village clock runs); a mercenary gone for good frees its slot.
        void FinishDrills()
        {
            if (Drills.Count == 0) return;
            foreach (var pair in new List<KeyValuePair<string, SoulDrill>>(Drills))
            {
                if (FindHero(pair.Key) == null) { Drills.Remove(pair.Key); continue; }
                var home = Roster.Find(h => h.Id == pair.Key);
                if (pair.Value.IsPaused)
                {
                    if (home != null && home.Wounds <= 0) ResumeDrill(home); // home and healed, it goes on
                    continue;
                }
                if (Clock < pair.Value.EndsAt) continue;
                Drills.Remove(pair.Key);
                if (home != null) Complete(home);
            }
        }

        void Complete(SoulMercenary hero)
        {
            hero.GainTraining();
            Changed($"{hero.Name}: 훈련 완료");
        }

        // ── expeditions ──────────────────────────────────────────

        public const string BlessingKey = "blessing";

        public bool Wiped => Roster.Count == 0 && Away.Count == 0; // nobody left: hire at the guild to go on

        // A change to a mercenary down in the dungeon: health, mana and stamina keep their share of the new maximum.
        static void KeepRatios(SoulMercenary hero, System.Action change)
        {
            float hp = hero.Hp / Mathf.Max(1, hero.Stats.Total(StatType.MaxHp));
            float mp = hero.Mp / Mathf.Max(1, hero.Stats.Total(StatType.MaxMp));
            float stamina = hero.Stamina / Mathf.Max(1, hero.Stats.Total(StatType.MaxStamina));
            change();
            if (hero.Hp <= 0) return; // fallen: stays down
            hero.Hp = hp * hero.Stats.Total(StatType.MaxHp);
            hero.Mp = mp * hero.Stats.Total(StatType.MaxMp);
            hero.Stamina = stamina * hero.Stats.Total(StatType.MaxStamina);
        }

        // In the village everyone is rested (wounds are not: they need a healer).
        static void RestoreAll(SoulMercenary hero)
        {
            hero.Hp = hero.Stats.Total(StatType.MaxHp);
            hero.Mp = hero.Stats.Total(StatType.MaxMp);
            hero.Stamina = hero.Stats.Total(StatType.MaxStamina);
        }
    }
}
