using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace SoulMercenaries
{
    // Saving the campaign: the village, the company and its gear go into the SoulCampaignData section of
    // UserDataManager (saved with every other section); gold, soul stones and supplies are ItemData's. Assets are
    // written by their asset name and found again through the village data's content index. An expedition in
    // progress is not saved: loading a game that was quit with parties away brings them home empty-handed
    // (they are saved on the roster; what they took down is gone). The village clock is saved.
    public static class SoulSave
    {
        public const int Version = 1;
        static SoulCampaignData Section => UserDataManager.Instance.Get<SoulCampaignData>();
        public static ItemData Wallet => UserDataManager.Instance.Get<ItemData>();
        // Before the save sections the campaign was a JSON file; it is read once, moved in, and renamed.
        static string LegacyPath => System.IO.Path.Combine(Application.persistentDataPath, "soul_mercenaries_save.json");

        [Serializable] public sealed class Pair { public string Key; public float Value; }
        [Serializable] public sealed class Item { public string Data; public int Grade; public bool Dropped; public List<SoulEnchant> Enchants = new List<SoulEnchant>(); /* read only: old saves' enchants */ public List<string> Specials = new List<string>();
            public int Material = -1; public string Part, Paint; public List<SoulEnchant> Rolled = new List<SoulEnchant>(); public int Plus, PlusFails; } // (Material -1: a piece from before it could be rolled)
        [Serializable] public sealed class Codex { public string Monster; public int Defeated, Kills, FirstFloor; }
        [Serializable]
        public sealed class Hero
        {
            public string Id, Name, Race, Job, Style;
            public bool ShowHelmet;
            public int Role, Level, Experience, HighestFloorCleared, Wounds;
            public int PatternPicks; // legacy: saves from before talents (a pattern pick every 10 levels)
            public int TalentPicks = -1; // legacy: talent picks of the 50-level growth
            public int Growth;           // 0: levels of 50, rolled level stats · 1: 20 levels · 2: each its own stats (GrowthRates) · 3: 자질
            public List<Pair> GrowthRates = new List<Pair>();
            public List<int> Aptitude = new List<int>();
            public int AptitudeBonus;
            public int Pending;          // level-ups whose pick is still to be made
            public List<string> LevelOffer = new List<string>(); // the cards drawn for the next pick (SoulLevelOption.Key)
            public int LevelRerolls;
            public int Trained;          // trainings finished
            public int Beyond;           // levels past Lv.20 (picks only)
            public float Condition = -1; // -1: a save from before 컨디션
            public float WoundDamage;
            public SoulAppearancePatch Look;
            public List<Pair> BaseStats = new List<Pair>(), LevelStats = new List<Pair>(), TrainedStats = new List<Pair>(), MentalStats = new List<Pair>(), GrowthWeights = new List<Pair>();
            public List<string> Experiences = new List<string>(), Souls = new List<string>();
            public List<string> LearnedPatterns = new List<string>(), StartingPatterns = new List<string>(); // legacy: become the skills they are now
            public List<string> StartingActives = new List<string>(), LearnedActives = new List<string>(), StartingPassives = new List<string>(), LearnedPassives = new List<string>(), Locked = new List<string>();
            public List<Pair> Talents = new List<Pair>(); // talent asset → its own tier
            public List<string> WeakGrowth = new List<string>();
            public List<Pair> SkillLevels = new List<Pair>(); // its own level of each skill (the library's books raise them)
            public List<Pair> SoulLevels = new List<Pair>();  // the level of each soul it holds (the same soul absorbed again)
            public List<Item> Equipment = new List<Item>();
            public List<Codex> Codex = new List<Codex>();
            public int Nature = -1; // -1: a save from before natures (drawn on load)
            public List<int> Styles = new List<int>(); // 전투 스타일 an axis, -1: the job's recommendation
            public List<Pair> StyleUse = new List<Pair>();
            public List<Pair> HitsTaken = new List<Pair>(); // monster → how hard that kind has hit it (숙련)
            public List<Pair> JobGrowth = new List<Pair>(); // 영구 성장 (SoulJobGrowth): growth kind → stacks
        }
        [Serializable] public sealed class Offer { public string Template, Name, Recruit, Career; public int Price, GearGrade, Level = 1, CareerTier, Extras; }
        [Serializable] public sealed class Quest { public int Kind; public string Title, TargetId; public int Goal, Progress, Reward, Grade, Floor, Bonus, BonusCount, Deadline; public string BonusId; public bool Urgent; }
        [Serializable] public sealed class Merchant { public Item Item; public string Supply, Book, Soul, Flag; public int Price; public bool Sold, Deal; }
        [Serializable] public sealed class Ware { public int Kind, Price, GearGrade, Level = 1; public bool Sold; public Item Item; public string Book, Recruit, Name, Flag; } // 토너먼트 상점
        [Serializable]
        public sealed class Squad
        {
            public List<string> Members = new List<string>(), Belt = new List<string>(), Pouch = new List<string>(); // Belt / Pouch: legacy sockets
            public List<SoulCarry> Carry = new List<SoulCarry>(), Last = new List<SoulCarry>(); // Last: fixed provisions, including missing stock
            public bool CarryFixed; // older saves remembered only what the last trip actually carried
            public int Target = 2, Mode = (int)SoulExploreMode.Hunt;
            public SoulPartyOrders Orders = new SoulPartyOrders(); // 파티 설정 (the defaults in an older save)
            public int Elixir; // 영약: the recipe the party drinks going down (0: none)
        }
        [Serializable]
        public sealed class Game
        {
            public int Version, Expeditions, Event, Hired;
            public int ChallengedOn = -1; // the day the boss portal was last used
            public int WavesCleared;      // waves the village has held (SoulCampaignWave)
            public int FloorsCleared;     // the deepest floor the company has cleared (0 in an older save: read off the mercenaries)
            public int GuildLevel;        // the best 길드 레벨 reached (it never goes down)
            public List<string> FlagsOwned = new List<string>(), FlagsRaised = new List<string>(); // 길드 깃발 (raised: one a stand, "" empty)
            public List<Pair> Feats = new List<Pair>();
            public List<int> BossFloors = new List<int>(), LeaguesWon = new List<int>();
            public List<int> ChallengeCleared = new List<int>(); // boss-portal floors whose boss the company has beaten
            public int Gold, Stones; // legacy file only — now in ItemData
            public bool Disgraced, InExpedition;
            public float Clock;
            public SoulDaySummary TodayResult, DayResultPending;
            public int WorldSeed;
            public string Blessing;
            public List<Pair> Levels = new List<Pair>(), Library = new List<Pair>();
            public List<Pair> Drills = new List<Pair>(); // heroId → the clock it ends at ("heroId|p": paused, the minutes left)
            public List<Pair> Treatments = new List<Pair>(); // heroId → the clock its church treatment ends at
            public List<Pair> Perks = new List<Pair>();  // guild abilities: name → level
            public List<Pair> Supplies = new List<Pair>(); // legacy file only — now in ItemData
            public List<string> Vault = new List<string>();
            public List<string> BeltPlan = new List<string>(), PouchPlan = new List<string>(), Party = new List<string>(); // legacy: one party
            public List<Squad> Parties = new List<Squad>();
            public List<string> Books = new List<string>(), Log = new List<string>(), Fallen = new List<string>();
            public int Difficulty; // SoulDifficulty (0 보통 — saves from before had no choice)
            public string GuildName;
            public int JobBundles;  // SoulCampaign.JobBundles (0: every bundle)
            public int Legacy;      // SoulCampaign.Legacy
            public bool EndingSeen; public string EndingNote;
            public bool Founding; public List<string> Candidates = new List<string>(); // 창단: still at the table
            public List<Item> Inventory = new List<Item>();
            public List<Hero> Roster = new List<Hero>();
            public List<Offer> Offers = new List<Offer>();
            public List<Quest> Board = new List<Quest>(), Active = new List<Quest>();
            public int BoardFame; // 의뢰 평판
            public List<SoulMercenaryRecord> Records = new List<SoulMercenaryRecord>();
            public List<Merchant> Merchant = new List<Merchant>();
            public List<Merchant> ShopCounter = new List<Merchant>(); // 상점 오늘의 물건
            public int MerchantPurchases; // 떠돌이 상인 단골
            public int StorageExpansions; // 무기고 칸 확장
            public List<SoulElixirRecipe> Recipes = new List<SoulElixirRecipe>(); public int RecipeSerial; // 연금술 공방
            public int TournamentDay = -1, ShopDay = -1, ShopRefreshes, TournamentTier, TournamentPoints; // 토너먼트: the day last entered; its shop's day and refreshes
            public List<Ware> Shop = new List<Ware>();
            public bool CarryTaken; // parties' provisions are out of the store (an older save kept them as a plan)
            public List<SoulTripReport> Reports = new List<SoulTripReport>();
            public List<SoulTripReport> ChallengeResults = new List<SoulTripReport>();
        }

        // ── write ────────────────────────────────────────────────

        static string Key(UnityEngine.Object asset) => asset != null ? asset.name : "";
        static List<string> Keys<T>(IEnumerable<T> assets) where T : UnityEngine.Object { var list = new List<string>(); foreach (var a in assets) if (a != null) list.Add(a.name); return list; }
        static List<Pair> LevelPairs(IDictionary<string, int> levels) { var list = new List<Pair>(); foreach (var e in levels) list.Add(new Pair { Key = e.Key, Value = e.Value }); return list; }
        static List<Pair> Pairs(IDictionary<StatType, float> stats) { var list = new List<Pair>(); foreach (var e in stats) list.Add(new Pair { Key = e.Key.ToString(), Value = e.Value }); return list; }

        public static Item Write(SoulItem item)
        {
            var dto = new Item { Data = Key(item.Data), Grade = item.Grade, Dropped = item.Dropped, Material = (int)item.Material, Part = item.Part, Paint = item.Paint, Rolled = new List<SoulEnchant>(item.Rolled), Plus = item.Plus, PlusFails = item.PlusFails };
            dto.Specials.AddRange(item.Specials);
            return dto;
        }

        public static Hero Write(SoulMercenary hero)
        {
            var dto = new Hero
            {
                Id = hero.Id, Name = hero.Name, Race = Key(hero.Race), Job = hero.Job, Role = (int)hero.Role, Look = hero.Look, Style = hero.Style, ShowHelmet = hero.ShowHelmet,
                Level = hero.Level, Experience = hero.Experience, Growth = 3, GrowthRates = Pairs(hero.GrowthRates), Aptitude = new List<int>(hero.Aptitude), AptitudeBonus = hero.AptitudeBonus, Pending = hero.PendingLevels, Beyond = hero.Beyond, LevelRerolls = hero.LevelRerolls, Trained = hero.Trained, Condition = hero.Condition,
                HighestFloorCleared = hero.HighestFloorCleared,
                Wounds = hero.Wounds, WoundDamage = hero.WoundDamage,
                BaseStats = Pairs(hero.BaseStats), LevelStats = Pairs(hero.LevelStats), TrainedStats = Pairs(hero.TrainedStats), MentalStats = Pairs(hero.MentalStats),
                SkillLevels = LevelPairs(hero.SkillLevels),
                SoulLevels = LevelPairs(hero.SoulLevels),
                Souls = Keys(hero.Souls),
                StartingActives = Keys(hero.StartingActives), LearnedActives = Keys(hero.LearnedActives), StartingPassives = Keys(hero.StartingPassives),
                LearnedPassives = Keys(hero.LearnedPassives),
            };
            foreach (var t in hero.Talents) if (t.Key != null) dto.Talents.Add(new Pair { Key = t.Key.name, Value = t.Value });
            foreach (var option in hero.LevelOffer) dto.LevelOffer.Add(option.Key);
            foreach (var g in hero.GrowthWeights) dto.GrowthWeights.Add(new Pair { Key = g.Stat.ToString(), Value = g.Value });
            foreach (var stat in hero.WeakGrowth) dto.WeakGrowth.Add(stat.ToString());
            dto.Experiences.AddRange(hero.Experiences);
            foreach (var locked in hero.Locked) if (locked != null) dto.Locked.Add(locked.name);
            foreach (var item in hero.Equipment) dto.Equipment.Add(Write(item));
            foreach (var entry in hero.Codex.Values) dto.Codex.Add(new Codex { Monster = Key(entry.Monster), Defeated = entry.Defeated, Kills = entry.Kills, FirstFloor = entry.FirstFloor });
            dto.Nature = (int)hero.Nature;
            dto.Styles.AddRange(hero.StyleChoice);
            foreach (var use in hero.StyleUse) dto.StyleUse.Add(new Pair { Key = use.Key, Value = use.Value });
            foreach (var hits in hero.HitsTaken) if (hits.Key != null) dto.HitsTaken.Add(new Pair { Key = Key(hits.Key), Value = hits.Value });
            foreach (var growth in hero.GrowthStacks) if (growth.Value > 0) dto.JobGrowth.Add(new Pair { Key = growth.Key.ToString(), Value = growth.Value });
            return dto;
        }

        public static Game Write(SoulCampaign campaign)
        {
            var game = new Game
            {
                Version = Version, Expeditions = campaign.Expeditions, Difficulty = (int)campaign.Difficulty,
                GuildName = campaign.GuildName, JobBundles = campaign.JobBundles, Legacy = campaign.Legacy, EndingSeen = campaign.EndingSeen, EndingNote = campaign.EndingNote, Founding = campaign.Founding,
                Candidates = campaign.Candidates.ConvertAll(offer => offer.Recruit.Id),
                Event = (int)campaign.Event, Hired = campaign.HiredCount, Disgraced = campaign.Disgraced, InExpedition = campaign.InExpedition, Clock = campaign.Clock, WorldSeed = campaign.WorldSeed,
                Blessing = campaign.Blessing?.Id,
                Vault = Keys(campaign.Vault), Books = Keys(campaign.Books), Log = new List<string>(campaign.Log), Fallen = new List<string>(campaign.Fallen),
                Records = new List<SoulMercenaryRecord>(campaign.Records),
                CarryTaken = true, Reports = new List<SoulTripReport>(campaign.Reports),
                TodayResult = campaign.TodayResult, DayResultPending = campaign.DayResultPending,
                ChallengeResults = new List<SoulTripReport>(campaign.ChallengeResults),
            };
            foreach (var e in campaign.Levels) game.Levels.Add(new Pair { Key = e.Key.ToString(), Value = e.Value });
            foreach (var e in campaign.Library) game.Library.Add(new Pair { Key = Key(e.Key), Value = e.Value });
            game.ChallengedOn = campaign.ChallengedOn;
            game.WavesCleared = campaign.WavesCleared;
            game.FloorsCleared = campaign.FloorsCleared;
            game.GuildLevel = campaign.GuildLevelBest;
            game.FlagsOwned.AddRange(campaign.FlagsOwned);
            foreach (var id in campaign.FlagsRaised) game.FlagsRaised.Add(id ?? "");
            foreach (var e in campaign.Feats) game.Feats.Add(new Pair { Key = e.Key, Value = e.Value });
            game.BossFloors.AddRange(campaign.BossFloors);
            game.LeaguesWon.AddRange(campaign.LeaguesWon);
            game.ChallengeCleared.AddRange(campaign.ChallengeCleared);
            foreach (var e in campaign.Perks) game.Perks.Add(new Pair { Key = e.Key.ToString(), Value = e.Value });
            foreach (var e in campaign.Treatments) game.Treatments.Add(new Pair { Key = e.Key, Value = e.Value });
            foreach (var e in campaign.Drills)
                game.Drills.Add(e.Value.IsPaused ? new Pair { Key = e.Key + "|p", Value = e.Value.Paused } : new Pair { Key = e.Key, Value = e.Value.EndsAt });
            foreach (var item in campaign.Inventory) game.Inventory.Add(Write(item));
            foreach (var hero in campaign.Roster) game.Roster.Add(Write(hero));
            // Exploration already consumed condition as it ran; only an unfinished wave keeps its defence cost.
            foreach (var trip in campaign.Away)
                foreach (var hero in trip.Party)
                {
                    var dto = Write(hero);
                    if (trip.Wave > 0) dto.Condition = Mathf.Max(0, hero.Condition - SoulCondition.WaveCost * campaign.ConditionSpendScale);
                    game.Roster.Add(dto);
                }
            foreach (var party in campaign.Parties)
                game.Parties.Add(new Squad
                {
                    Members = party.Members.ConvertAll(hero => hero.Id), Carry = party.Carry.ConvertAll(c => new SoulCarry { Id = c.Id, Count = c.Count }),
                    Last = party.LastCarry.ConvertAll(c => new SoulCarry { Id = c.Id, Count = c.Count }), CarryFixed = true,
                    Target = party.TargetFloor, Mode = (int)party.TargetMode, Orders = party.Orders, Elixir = party.Elixir,
                });
            foreach (var offer in campaign.Offers) game.Offers.Add(new Offer { Template = Key(offer.Template), Name = offer.Name, Recruit = offer.Recruit != null ? offer.Recruit.Id : null, Price = offer.Price, GearGrade = offer.GearGrade, Level = offer.Level,
                Career = offer.Career != null ? offer.Career.name : null, CareerTier = offer.CareerTier, Extras = offer.Extras });
            game.BoardFame = campaign.BoardFame;
            foreach (var quest in campaign.Board) game.Board.Add(Write(quest));
            foreach (var quest in campaign.Active) game.Active.Add(Write(quest));
            foreach (var offer in campaign.MerchantStock) game.Merchant.Add(WriteOffer(offer));
            foreach (var offer in campaign.ShopCounter) game.ShopCounter.Add(WriteOffer(offer));
            game.MerchantPurchases = campaign.MerchantPurchases;
            game.StorageExpansions = campaign.StorageExpansions;
            game.Recipes = new List<SoulElixirRecipe>(campaign.Recipes);
            game.RecipeSerial = campaign.RecipeSerial;
            game.TournamentDay = campaign.TournamentDay;
            game.TournamentTier = campaign.TournamentTier;
            game.TournamentPoints = campaign.TournamentPoints;
            game.ShopDay = campaign.ShopDay;
            game.ShopRefreshes = campaign.ShopRefreshes;
            foreach (var offer in campaign.TournamentShop)
                game.Shop.Add(new Ware
                {
                    Kind = (int)offer.Kind, Price = offer.Price, Sold = offer.Sold, Item = offer.Item != null ? Write(offer.Item) : new Item(), Book = Key(offer.Book),
                    Recruit = offer.Hire?.Recruit != null ? offer.Hire.Recruit.Id : null, Name = offer.Hire?.Name, GearGrade = offer.Hire?.GearGrade ?? 0, Level = offer.Hire?.Level ?? 1, Flag = offer.Flag?.Id,
                });
            return game;
        }

        static Quest Write(SoulQuest quest)
            => new Quest { Kind = (int)quest.Kind, Title = quest.Title, TargetId = quest.TargetId, Goal = quest.Goal, Progress = quest.Progress, Reward = quest.Reward,
                Grade = quest.Grade, Floor = quest.Floor, Bonus = (int)quest.Bonus, BonusId = quest.BonusId, BonusCount = quest.BonusCount, Urgent = quest.Urgent, Deadline = quest.Deadline };

        // immediate: written now, not next frame (the app is going to the background or quitting)
        public static bool Save(SoulCampaign campaign, bool immediate = false)
        {
            if (campaign == null) return false;
            Section.Json = JsonUtility.ToJson(Write(campaign));
            if (immediate) UserDataManager.Instance.SaveAll();
            else UserDataManager.Instance.RequestSave();
            return true;
        }

        // A company to go on with (the title's 이어하기).
        public static bool HasSave => !string.IsNullOrEmpty(Section.Json);

        public static void Delete()
        {
            Section.Json = null;
            UserDataManager.Instance.RequestSave();
        }

        // ── read ─────────────────────────────────────────────────

        sealed class Index
        {
            readonly Dictionary<string, UnityEngine.Object> byName = new Dictionary<string, UnityEngine.Object>();
            public Index(SoulVillageData data)
            {
                void Add<T>(IEnumerable<T> assets) where T : UnityEngine.Object { if (assets == null) return; foreach (var a in assets) if (a != null) byName[typeof(T).Name + ":" + a.name] = a; }
                Add(data.AllEquipment); Add(data.AllSkills); Add(data.AllPatterns); Add(data.AllPassives); Add(data.AllSouls); Add(data.AllTalents);
                Add(data.AllRaces); Add(data.AllMercenaries); Add(data.AllMonsters);
                // whatever the village refers to directly counts too
                Add(data.ShopEquipment); Add(data.HireTemplates); Add(data.PriestTemplates); Add(data.StartingRoster); Add(data.TrainingActives); Add(data.TrainingPassives);
                if (data.Dungeon != null) { Add(data.Dungeon.LootTable); Add(data.Dungeon.BossLoot); Add(data.Dungeon.SkillBooks); Add(data.Dungeon.TalentPool); }
                Skills = data.AllSkills ?? Array.Empty<SoulActiveSkillData>();
                PassiveSkills = data.AllPassives ?? Array.Empty<SoulPassiveSkillData>();
            }
            public readonly SoulActiveSkillData[] Skills;
            public readonly SoulPassiveSkillData[] PassiveSkills;

            // A saved pattern (from before talents) is the skill it is now: an active whose action it is, or a
            // passive that carries it. A talent's own action (막기, 거리 유지) is no skill: null.
            public UnityEngine.Object SkillOf(SoulPatternData pattern)
            {
                if (pattern == null) return null;
                foreach (var skill in Skills) if (skill != null && skill.Motion == pattern) return skill;
                foreach (var passive in PassiveSkills) if (passive != null && passive.Motions != null && Array.IndexOf(passive.Motions, pattern) >= 0) return passive;
                return null;
            }

            public T Get<T>(string name) where T : UnityEngine.Object
                => !string.IsNullOrEmpty(name) && byName.TryGetValue(typeof(T).Name + ":" + name, out var asset) ? asset as T : null;
            public List<T> All<T>(IEnumerable<string> names) where T : UnityEngine.Object
            {
                var list = new List<T>();
                if (names != null) foreach (string name in names) { var asset = Get<T>(name); if (asset != null) list.Add(asset); }
                return list;
            }
        }

        static Merchant WriteOffer(SoulMerchantOffer offer)
            => new Merchant { Item = offer.Item != null ? Write(offer.Item) : new Item(), Supply = offer.Supply, Book = Key(offer.Book), Soul = Key(offer.Soul), Flag = offer.Flag?.Id, Price = offer.Price, Sold = offer.Sold, Deal = offer.Deal };

        static SoulMerchantOffer ReadOffer(Merchant dto, Index index)
            => new SoulMerchantOffer { Item = Read(dto.Item, index), Supply = string.IsNullOrEmpty(dto.Supply) ? null : dto.Supply, Book = index.Get<SoulActiveSkillData>(dto.Book), Soul = index.Get<SoulData>(dto.Soul), Flag = SoulFlags.Get(dto.Flag), Price = dto.Price, Sold = dto.Sold, Deal = dto.Deal };

        static SoulItem Read(Item dto, Index index)
        {
            var data = index.Get<SoulEquipmentData>(dto?.Data);
            if (data == null) return null;
            var item = new SoulItem(data, dto.Grade) { Dropped = dto.Dropped, Plus = Mathf.Clamp(dto.Plus, 0, SoulCampaign.MaxPlus), PlusFails = Mathf.Max(0, dto.PlusFails) };
            if (dto.Material >= 0)
            {
                item.Material = (SoulMaterial)dto.Material;
                item.Part = dto.Part;
                item.Paint = string.IsNullOrEmpty(dto.Paint) ? null : dto.Paint; // (JsonUtility reads no colour back as "")
                if (dto.Rolled != null) item.Rolled.AddRange(dto.Rolled);
            }
            // the smith's enchants of a save from before 마법 부여 was removed: kept, as random options
            if (dto.Enchants != null)
                foreach (var e in dto.Enchants)
                    if (SoulItemRules.Enchant(e.Option) != null && !item.Rolled.Exists(r => r.Option == e.Option)) item.Rolled.Add(new SoulEnchant { Option = e.Option, Tier = Mathf.Clamp(e.Tier, 0, 3) });
            foreach (string id in dto.Specials) if (SoulItemRules.Special(id) != null) item.Specials.Add(id);
            return item;
        }

        static Dictionary<StatType, float> Stats(List<Pair> pairs)
        {
            var stats = new Dictionary<StatType, float>();
            foreach (var pair in pairs) if (Enum.TryParse(pair.Key, out StatType stat)) stats[stat] = pair.Value;
            return stats;
        }

        static SoulMercenary Read(Hero dto, Index index, SoulStatRules rules)
        {
            var race = index.Get<SoulRaceData>(dto.Race);
            if (race == null) return null;
            var hero = new SoulMercenary(dto.Id, dto.Name, race, Stats(dto.BaseStats), rules) { Look = dto.Look, Job = dto.Job, Role = (SoulRole)dto.Role, Style = string.IsNullOrEmpty(dto.Style) ? null : dto.Style, ShowHelmet = dto.ShowHelmet };
            foreach (var e in Stats(dto.LevelStats)) hero.LevelStats[e.Key] = e.Value;
            foreach (var e in Stats(dto.TrainedStats)) hero.TrainedStats[e.Key] = e.Value;
            if (dto.SkillLevels != null) foreach (var pair in dto.SkillLevels) if (!string.IsNullOrEmpty(pair.Key)) hero.SkillLevels[pair.Key] = Mathf.Clamp((int)pair.Value, 1, SoulSkillLevels.Cap);
            if (dto.SoulLevels != null) foreach (var pair in dto.SoulLevels) if (!string.IsNullOrEmpty(pair.Key)) hero.SoulLevels[pair.Key] = Mathf.Clamp((int)pair.Value, 1, SoulSkillLevels.Cap);
            foreach (var e in Stats(dto.MentalStats)) hero.MentalStats[e.Key] = e.Value;
            var growth = new List<SoulStatBonus>();
            foreach (var e in Stats(dto.GrowthWeights)) growth.Add(new SoulStatBonus { Stat = e.Key, Value = e.Value });
            hero.GrowthWeights = growth.ToArray();
            var weak = new List<StatType>();
            foreach (string name in dto.WeakGrowth) if (Enum.TryParse(name, out StatType stat)) weak.Add(stat);
            hero.WeakGrowth = weak.ToArray();
            foreach (string e in dto.Experiences) hero.Experiences.Add(e);
            hero.Souls.AddRange(index.All<SoulData>(dto.Souls));
            hero.StartingActives.AddRange(index.All<SoulActiveSkillData>(dto.StartingActives));
            hero.LearnedActives.AddRange(index.All<SoulActiveSkillData>(dto.LearnedActives));
            hero.StartingPassives.AddRange(index.All<SoulPassiveSkillData>(dto.StartingPassives));
            if (dto.LearnedPassives != null) hero.LearnedPassives.AddRange(index.All<SoulPassiveSkillData>(dto.LearnedPassives));
            // patterns of a save from before talents: the skill each one is now (a talent's own action needs nothing)
            var legacy = index.All<SoulPatternData>(dto.StartingPatterns);
            legacy.AddRange(index.All<SoulPatternData>(dto.LearnedPatterns));
            foreach (var pattern in legacy)
            {
                var skill = index.SkillOf(pattern);
                if (skill is SoulActiveSkillData active && !hero.AllActiveSkills().Contains(active)) hero.LearnedActives.Add(active);
                else if (skill is SoulPassiveSkillData passive && !hero.OwnedPassives().Contains(passive)) hero.LearnedPassives.Add(passive);
            }
            if (dto.Talents != null)
                foreach (var pair in dto.Talents) { var talent = index.Get<SoulTalentData>(pair.Key); if (talent != null) hero.GrantTalent(talent, (int)pair.Value); }
            foreach (var item in dto.Equipment) { var loaded = Read(item, index); if (loaded != null) hero.Equipment.Add(loaded); }
            foreach (string name in dto.Locked)
            {
                UnityEngine.Object locked = index.Get<SoulActiveSkillData>(name);
                if (locked == null) locked = index.Get<SoulPassiveSkillData>(name);
                if (locked == null) locked = index.SkillOf(index.Get<SoulPatternData>(name)); // a locked pattern: its skill
                if (locked != null) hero.Locked.Add(locked);
            }
            foreach (var entry in dto.Codex)
            {
                var monster = index.Get<SoulMonsterData>(entry.Monster);
                if (monster != null) hero.Codex[monster.Id] = new SoulCodexEntry { Monster = monster, Defeated = entry.Defeated, Kills = entry.Kills, FirstFloor = entry.FirstFloor };
            }
            hero.Trained = Mathf.Clamp(dto.Trained, 0, SoulCampaign.MaxTrainings);
            if (dto.Growth >= 1) hero.RestoreProgress(dto.Level, dto.Experience, dto.Pending, dto.Wounds, dto.WoundDamage, dto.Beyond);
            else
            {
                // a save from the 50-level growth: its level on the 20-level scale, the rolled level points gone — and a
                // pick waiting for every level it has
                int level = 1 + Mathf.RoundToInt((Mathf.Clamp(dto.Level, 1, 50) - 1) * (SoulMercenary.MaxLevel - 1) / 49f);
                hero.LevelStats.Clear();
                hero.RestoreProgress(level, 0, level - 1, dto.Wounds, dto.WoundDamage);
            }
            foreach (var e in Stats(dto.GrowthRates)) hero.GrowthRates[e.Key] = e.Value;
            if (dto.Growth < 2) hero.Vary(SoulMercenary.Hash(hero.Id), rules); // from before: it becomes its own now
            else if (dto.Growth < 3) SoulAptitude.Roll(hero, new System.Random(SoulMercenary.Hash(hero.Id))); // 자질 came later
            else
            {
                for (int i = 0; i < Mathf.Min(dto.Aptitude.Count, hero.Aptitude.Length); i++) hero.Aptitude[i] = Mathf.Clamp(dto.Aptitude[i], 0, SoulAptitude.Top);
                hero.AptitudeBonus = dto.AptitudeBonus;
            }
            hero.LevelRerolls = Mathf.Max(0, dto.LevelRerolls);
            if (dto.LevelOffer != null)
                foreach (string key in dto.LevelOffer) { var option = ReadOption(key, index); if (option != null) hero.LevelOffer.Add(option); }
            // Removed cards invalidate the offer: opening it again must still give three choices.
            if (hero.PendingLevels == 0 || dto.LevelOffer != null && hero.LevelOffer.Count != dto.LevelOffer.Count) hero.LevelOffer.Clear();
            hero.Condition = dto.Condition >= 0 ? Mathf.Min(dto.Condition, SoulCondition.Max) : SoulCondition.Max;
            hero.HighestFloorCleared = dto.HighestFloorCleared;
            hero.NatureId = dto.Nature >= 0 && dto.Nature < Enum.GetValues(typeof(SoulNature)).Length ? dto.Nature : (int)SoulTemper.Roll(hero);
            if (dto.Styles != null) for (int i = 0; i < Mathf.Min(dto.Styles.Count, hero.StyleChoice.Length); i++) hero.StyleChoice[i] = dto.Styles[i];
            if (dto.StyleUse != null) foreach (var use in dto.StyleUse) if (!string.IsNullOrEmpty(use.Key)) hero.StyleUse[use.Key] = use.Value;
            if (dto.HitsTaken != null)
                foreach (var hits in dto.HitsTaken) { var monster = index.Get<SoulMonsterData>(hits.Key); if (monster != null) hero.HitsTaken[monster] = (int)hits.Value; }
            if (dto.JobGrowth != null)
                foreach (var stacked in dto.JobGrowth) if (Enum.TryParse(stacked.Key, out SoulGrowthKind kind) && kind != SoulGrowthKind.None) hero.GrowthStacks[kind] = Mathf.Max(0, (int)stacked.Value);
            hero.Rebuild(rules);
            hero.Hp = hero.Stats.Total(StatType.MaxHp);
            hero.Mp = hero.Stats.Total(StatType.MaxMp);
            hero.Stamina = hero.Stats.Total(StatType.MaxStamina);
            return hero;
        }

        static SoulLevelOption ReadOption(string key, Index index)
        {
            if (string.IsNullOrEmpty(key) || key.Length < 3 || key[1] != ':') return null;
            string name = key.Substring(2);
            switch (key[0])
            {
                case 'S': return Enum.TryParse(name, out StatType stat) ? new SoulLevelOption { Kind = SoulLevelPick.Stat, Stat = stat } : null;
                case 'T': { var talent = index.Get<SoulTalentData>(name); return talent != null ? new SoulLevelOption { Kind = SoulLevelPick.Talent, Talent = talent } : null; }
                case 'A': { var skill = index.Get<SoulActiveSkillData>(name); return skill != null ? new SoulLevelOption { Kind = SoulLevelPick.Skill, Skill = skill } : null; }
                case 'P': { var passive = index.Get<SoulPassiveSkillData>(name); return passive != null ? new SoulLevelOption { Kind = SoulLevelPick.Passive, Passive = passive } : null; }
                case 'L': { var skill = index.Get<SoulActiveSkillData>(name); return skill != null ? new SoulLevelOption { Kind = SoulLevelPick.SkillLevel, Skill = skill } : null; }
                default: return null;
            }
        }

        static SoulQuest Read(Quest dto)
            => new SoulQuest { Kind = (SoulQuestKind)dto.Kind, Title = dto.Title, TargetId = dto.TargetId, Goal = dto.Goal, Progress = dto.Progress, Reward = dto.Reward,
                Grade = Mathf.Max(1, dto.Grade), Floor = Mathf.Max(1, dto.Floor), Bonus = (SoulQuestBonus)dto.Bonus, BonusId = dto.BonusId, BonusCount = dto.BonusCount, Urgent = dto.Urgent, Deadline = dto.Deadline };

        public static SoulCampaign Load(SoulVillageData data)
        {
            if (data == null) return null;
            string json = Section.Json;
            bool legacy = string.IsNullOrEmpty(json) && File.Exists(LegacyPath);
            try
            {
                if (legacy) json = File.ReadAllText(LegacyPath);
                if (string.IsNullOrEmpty(json)) return null;
                var game = JsonUtility.FromJson<Game>(json);
                if (game == null || game.Version != Version) return null;
                var campaign = Read(game, data, Wallet, legacy);
                if (legacy)
                {
                    Save(campaign);
                    File.Move(LegacyPath, LegacyPath + ".migrated");
                }
                return campaign;
            }
            catch (Exception e) { Debug.LogWarning("Soul Mercenaries load failed: " + e.Message); return null; }
        }

        // legacy: an old file, whose gold / stones / supplies still have to go into the wallet
        public static SoulCampaign Read(Game game, SoulVillageData data, ItemData wallet = null, bool legacy = false)
        {
            var index = new Index(data);
            var campaign = SoulCampaign.Empty(data, wallet);
            if (legacy || wallet == null)
            {
                campaign.SetAmount(eItem.Gold, game.Gold);
                foreach (var supply in SoulSupplies.All) campaign.SetAmount(supply.Item, 0);
                campaign.SetAmount(eItem.SoulStone, game.Stones); // a supply now: after the reset
                foreach (var pair in game.Supplies) { var def = SoulSupplies.Get(pair.Key); if (def != null) campaign.SetAmount(def.Item, (int)pair.Value); }
            }
            campaign.Expeditions = game.Expeditions;
            campaign.Difficulty = (SoulDifficulty)Mathf.Clamp(game.Difficulty, 0, (int)SoulDifficulty.Extreme);
            campaign.Clock = game.Clock > 0 ? game.Clock : SoulClock.Start;
            campaign.TodayResult = game.TodayResult ?? new SoulDaySummary { Day = SoulClock.Day(campaign.Clock), GoldFrom = campaign.Gold, WavesFrom = game.WavesCleared };
            campaign.DayResultPending = game.DayResultPending;
            campaign.WorldSeed = game.WorldSeed != 0 ? game.WorldSeed : System.Environment.TickCount & int.MaxValue;
            campaign.Event = (SoulVillageEvent)game.Event; campaign.Disgraced = game.Disgraced; campaign.HiredCount = game.Hired;
            campaign.Blessing = Array.Find(SoulCampaign.Blessings, b => b.Id == game.Blessing);
            foreach (var pair in game.Levels) if (Enum.TryParse(pair.Key, out SoulBuildingKind kind)) campaign.Levels[kind] = (int)pair.Value;
            // a building the village now starts with (the church) stands in an older save too
            foreach (var building in data.Buildings)
                if (building.Kind != SoulBuildingKind.FlagStand && (!campaign.Levels.TryGetValue(building.Kind, out int had) || had < building.StartLevel)) campaign.Levels[building.Kind] = building.StartLevel;
            campaign.GuildName = game.GuildName ?? "";
            campaign.EndingSeen = game.EndingSeen;
            campaign.EndingNote = game.EndingNote ?? "";
            campaign.JobBundles = game.JobBundles > 0 ? Mathf.Clamp(game.JobBundles, 1, SoulLegacy.BundleCount) : SoulLegacy.BundleCount;
            campaign.Legacy = Mathf.Clamp(game.Legacy, 0, SoulLegacy.MaxLegacy);
            if (game.Founding) campaign.RestoreFounding(game.Candidates ?? new List<string>());
            campaign.ChallengedOn = game.ChallengedOn;
            campaign.WavesCleared = Mathf.Clamp(game.WavesCleared, 0, campaign.WaveCount);
            campaign.FloorsCleared = Mathf.Max(game.FloorsCleared, campaign.WavesCleared);
            if (campaign.WavesCleared > 0) campaign.OpenFlagStand();
            campaign.GuildLevelBest = Mathf.Clamp(game.GuildLevel, 1, SoulCampaign.MaxGuildLevel);
            if (game.FlagsOwned != null) foreach (var id in game.FlagsOwned) if (SoulFlags.Get(id) != null && !campaign.FlagsOwned.Contains(id)) campaign.FlagsOwned.Add(id);
            if (game.FlagsRaised != null)
                for (int i = 0; i < game.FlagsRaised.Count && i < campaign.FlagSlotsOpen; i++)
                    if (campaign.HasFlag(game.FlagsRaised[i]) && !campaign.IsRaised(game.FlagsRaised[i])) campaign.FlagsRaised[i] = game.FlagsRaised[i];
            if (game.Feats != null) foreach (var pair in game.Feats) campaign.Feats[pair.Key] = (long)pair.Value;
            if (game.BossFloors != null) campaign.BossFloors.UnionWith(game.BossFloors);
            if (game.LeaguesWon != null) campaign.LeaguesWon.UnionWith(game.LeaguesWon);
            if (game.ChallengeCleared != null) foreach (int floor in game.ChallengeCleared) campaign.ChallengeCleared.Add(floor);
            foreach (var pair in game.Perks)
                if (Enum.TryParse(pair.Key, out SoulPerk perk) && SoulCampaign.PerkDef(perk) != null) campaign.Perks[perk] = Mathf.Clamp((int)pair.Value, 0, campaign.PerkMax(SoulCampaign.PerkDef(perk)));
            if (game.Treatments != null) foreach (var pair in game.Treatments) campaign.Treatments[pair.Key] = pair.Value;
            foreach (var pair in game.Drills)
            {
                var parts = pair.Key.Split('|');
                if (parts.Length == 1) campaign.Drills[parts[0]] = new SoulDrill { EndsAt = pair.Value };
                else if (parts.Length == 2 && parts[1] == "p") campaign.Drills[parts[0]] = new SoulDrill { Paused = pair.Value };
                // (anything else: a stat drill of the old training ground)
            }
            foreach (var pair in game.Library) { var skill = index.Get<SoulActiveSkillData>(pair.Key); if (skill != null) campaign.Library[skill] = (int)pair.Value; }
            campaign.Vault.AddRange(index.All<SoulData>(game.Vault));
            campaign.Books.AddRange(index.All<SoulActiveSkillData>(game.Books));
            campaign.Log.AddRange(game.Log); campaign.Fallen.AddRange(game.Fallen); campaign.Records.AddRange(game.Records);
            foreach (var dto in game.Inventory) { var item = Read(dto, index); if (item != null) campaign.Inventory.Add(item); }
            foreach (var dto in game.Roster) { var hero = Read(dto, index, data.StatRules); if (hero != null) campaign.Roster.Add(hero); }
            foreach (var hero in campaign.Roster) campaign.FloorsCleared = Mathf.Max(campaign.FloorsCleared, hero.HighestFloorCleared);
            foreach (var hero in campaign.Roster)
            {
                // who it is on the roster (an older save kept a concept id: found again by name and job)
                hero.Recruit = FindRecruit(data, hero.Style, hero.Name, hero.Job);
                hero.Style = hero.Recruit != null ? hero.Recruit.Id : null;
                CatchUpSkills(hero, data);
                hero.Rebuild(data.StatRules); // what its recruit makes of it (전투 사제: 탱커 뒤) counts from here
            }
            // parties (an older save had one party and one belt / pouch: they become party 1); only the open ones —
            // members of a party the guild has not opened (an older save had five) wait unassigned
            campaign.SyncParties();
            var squads = game.Parties.Count > 0 ? game.Parties : new List<Squad> { new Squad { Members = game.Party, Belt = game.BeltPlan, Pouch = game.PouchPlan } };
            for (int i = 0; i < squads.Count && i < campaign.Parties.Count; i++)
            {
                var party = campaign.Parties[i];
                party.TargetFloor = Mathf.Clamp(squads[i].Target, 1, campaign.FinalFloor);
                party.TargetMode = squads[i].Mode == (int)SoulExploreMode.Farm ? SoulExploreMode.Farm : SoulExploreMode.Hunt;
                if (squads[i].Orders != null) party.Orders = squads[i].Orders;
                party.Elixir = squads[i].Elixir; // (checked against the recipes once they are read)
                // provisions; an older save had sockets (a full stack each: JsonUtility keeps an empty one as "")
                var carry = new List<SoulCarry>(squads[i].Carry);
                foreach (string id in squads[i].Belt) Socket(carry, id);
                foreach (string id in squads[i].Pouch) Socket(carry, id);
                var plan = !squads[i].CarryFixed && carry.Count > 0 ? carry : squads[i].Last;
                if (plan != null) party.LastCarry.AddRange(plan.ConvertAll(c => new SoulCarry { Id = c.Id, Count = c.Count }));
                if (game.CarryTaken) party.Carry.AddRange(carry);
                else campaign.SetCarry(party, carry); // an older plan: out of the store now (what there is)
                foreach (string id in squads[i].Members)
                {
                    var hero = campaign.Roster.Find(h => h.Id == id);
                    if (hero != null && campaign.PartyOf(hero) == null && party.Members.Count < campaign.PartySize) party.Members.Add(hero);
                }
            }
            foreach (var dto in game.Offers)
            {
                var template = index.Get<SoulMercenaryData>(dto.Template);
                if (template == null) continue;
                var recruit = FindRecruit(data, dto.Recruit, dto.Name, template.Job);
                var offered = recruit != null ? SoulHireOffer.Of(recruit, dto.Price, Mathf.Clamp(dto.GearGrade, 1, 4))
                    : new SoulHireOffer { Template = template, Name = dto.Name, Price = dto.Price, GearGrade = Mathf.Clamp(dto.GearGrade, 1, 3) };
                offered.Seed = campaign.WorldSeed;
                offered.Level = Mathf.Clamp(dto.Level, 1, SoulMercenary.MaxLevel);
                offered.Career = string.IsNullOrEmpty(dto.Career) ? null : index.Get<SoulTalentData>(dto.Career);
                offered.CareerTier = offered.Career != null ? dto.CareerTier : 0;
                campaign.RollHidden(offered); // (from its seed: nothing saved)
                offered.Extras = dto.Extras;
                offered.Campaign = campaign;
                campaign.Offers.Add(offered);
            }
            campaign.BoardFame = game.BoardFame;
            foreach (var dto in game.Board) campaign.Board.Add(Read(dto));
            foreach (var dto in game.Active) campaign.Active.Add(Read(dto));
            foreach (var dto in game.Merchant) campaign.MerchantStock.Add(ReadOffer(dto, index));
            campaign.MerchantStock.RemoveAll(o => o.Item == null && o.Book == null && o.Soul == null && o.Flag == null && o.Supply == null);
            campaign.ShopCounter.Clear();
            if (game.ShopCounter != null) foreach (var dto in game.ShopCounter) campaign.ShopCounter.Add(ReadOffer(dto, index));
            campaign.ShopCounter.RemoveAll(o => o.Item == null && o.Book == null && o.Soul == null && o.Supply == null);
            campaign.MerchantPurchases = Mathf.Max(0, game.MerchantPurchases);
            campaign.StorageExpansions = Mathf.Clamp(game.StorageExpansions, 0, SoulCampaign.MaxStorageExpansions);
            if (game.Recipes != null) campaign.Recipes.AddRange(game.Recipes.FindAll(r => r != null && r.Rolls != null));
            campaign.RecipeSerial = game.RecipeSerial;
            foreach (var recipe in campaign.Recipes) campaign.RecipeSerial = Mathf.Max(campaign.RecipeSerial, recipe.Serial);
            foreach (var party in campaign.Parties) if (campaign.Recipe(party.Elixir)?.Done != true) party.Elixir = 0;
            campaign.TournamentDay = game.TournamentDay;
            campaign.TournamentTier = Mathf.Clamp(game.TournamentTier, 0, SoulCampaign.TopTier);
            campaign.TournamentPoints = Mathf.Max(0, game.TournamentPoints);
            campaign.ShopDay = game.ShopDay;
            campaign.ShopRefreshes = game.ShopRefreshes;
            if (game.Shop != null)
                foreach (var dto in game.Shop)
                {
                    var offer = new SoulTournamentOffer { Kind = (SoulTournamentWare)dto.Kind, Price = dto.Price, Sold = dto.Sold };
                    if (offer.Kind == SoulTournamentWare.Gear && (offer.Item = Read(dto.Item, index)) == null) continue;
                    if (offer.Kind == SoulTournamentWare.Book && (offer.Book = index.Get<SoulActiveSkillData>(dto.Book)) == null) continue;
                    if (offer.Kind == SoulTournamentWare.Flag && (offer.Flag = SoulFlags.Get(dto.Flag)) == null) continue;
                    if (offer.Kind == SoulTournamentWare.Mercenary)
                    {
                        var recruit = Array.Find(data.Recruits, r => r != null && r.Id == dto.Recruit);
                        if (recruit == null || recruit.Template == null) continue;
                        offer.Hire = SoulHireOffer.Of(recruit, 0, Mathf.Clamp(dto.GearGrade, 1, 4));
                        offer.Hire.Seed = campaign.WorldSeed;
                        offer.Hire.Level = Mathf.Clamp(dto.Level, 1, SoulMercenary.MaxLevel);
                        offer.Hire.Campaign = campaign;
                    }
                    campaign.TournamentShop.Add(offer);
                }
            campaign.MoveShelfOntoMercenaries(); // an older save's shared shelf levels onto the mercenaries
            campaign.ApplyGuildStats();
            // older saves left every socket "automatic" (all empty)
            if (!game.CarryTaken && !campaign.Parties.Exists(p => p.Carry.Count > 0)) campaign.AutoFill(campaign.Parties[0]);
            // a list from when more was allowed: trimmed to the kinds and counts a party may take now (the rest back to the store)
            foreach (var party in campaign.Parties)
                if (!campaign.IsAway(party) && (party.LastCarry.Count > campaign.CarryKinds || party.LastCarry.Exists(c => c.Count > campaign.CarryLimit)))
                    campaign.SetCarry(party, new List<SoulCarry>(party.LastCarry));
            void RestoreFinds(SoulTripReport report)
            {
                foreach (var find in report.Found)
                {
                    if (find.Kind == SoulFindKind.Item) find.Item = Read(find.Gear, index);
                    else if (find.Kind == SoulFindKind.Book) find.Book = index.Get<SoulActiveSkillData>(find.Key);
                    else if (find.Kind == SoulFindKind.Soul) find.Soul = index.Get<SoulData>(find.Key);
                }
            }
            foreach (var report in game.Reports)
            {
                if (campaign.Reports.Exists(r => r.Party == report.Party)) continue; // one a party (newest first)
                RestoreFinds(report);
                campaign.Reports.Add(report);
            }
            if (game.ChallengeResults != null)
                foreach (var report in game.ChallengeResults)
                {
                    var latest = campaign.Reports.Find(r => r.Party == report.Party && r.Challenge && r.ChallengeDay == report.ChallengeDay);
                    if (latest != null) campaign.ChallengeResults.Add(latest);
                    else { RestoreFinds(report); campaign.ChallengeResults.Add(report); }
                }
            // quit in the dungeon: nobody dies, but what was taken down (and anything found) is gone
            if (game.InExpedition) campaign.Log.Insert(0, "지난 출정은 끝까지 기록되지 않았습니다 — 가져간 소모품은 잃었습니다");
            campaign.ResumeDaytime();
            // 이어하기: straight into the village, no day summary on the way in (one left unconfirmed in the save, or a
            // day closed just now by ResumeDaytime) — the morning's news is in the log all the same
            campaign.DayResultPending = null;
            campaign.Touch(); // fill remembered provisions from remaining stock after loading
            return campaign;
        }

        // A skill a job's template gained since the save (the mage's attack magic, given back) joins those who have
        // the job; nothing is taken away.
        static SoulRecruitData FindRecruit(SoulVillageData data, string id, string name, string job)
        {
            if (data.Recruits == null) return null;
            if (!string.IsNullOrEmpty(id))
                foreach (var recruit in data.Recruits) if (recruit != null && recruit.Id == id) return recruit;
            foreach (var recruit in data.Recruits) if (recruit != null && recruit.DisplayName == name && recruit.Job == job) return recruit;
            return null;
        }

        static void CatchUpSkills(SoulMercenary hero, SoulVillageData data)
        {
            // the race's own talents (a save from before talents, or a talent the race was given since)
            bool born = false;
            foreach (var grant in hero.Race.Talents ?? Array.Empty<SoulTalentGrant>())
                if (grant.Talent != null && hero.OwnTalentTier(grant.Talent) < grant.Tier) { hero.GrantTalent(grant.Talent, grant.Tier); born = true; }
            if (born) hero.Rebuild(data.StatRules);
            if (SoulHireStyles.CatchUp(hero)) hero.Rebuild(data.StatRules); // a trait its recruit has now
            SoulMercenaryData template = null;
            foreach (var list in new[] { data.HireTemplates, data.StartingRoster, data.PriestTemplates })
                if (template == null && list != null) template = System.Array.Find(list, t => t != null && t.Job == hero.Job);
            if (template == null) return;
            if (hero.WeakGrowth.Length == 0 && template.WeakGrowth != null) hero.WeakGrowth = (StatType[])template.WeakGrowth.Clone(); // 비성향 came later
            // the job's own talents and passives given since (검사: 검술, 길잡이: 탐색술 …)
            bool gained = false;
            if (template.FavoredTalents != null) hero.FavoredTalents = template.FavoredTalents;
            foreach (var grant in template.Talents ?? Array.Empty<SoulTalentGrant>())
                if (grant.Talent != null && hero.OwnTalentTier(grant.Talent) < grant.Tier) { hero.GrantTalent(grant.Talent, grant.Tier); gained = true; }
            if (template.Passives != null)
                foreach (var passive in template.Passives)
                    if (passive != null && !hero.StartingPassives.Contains(passive)) { hero.StartingPassives.Add(passive); gained = true; }
            if (gained) hero.Rebuild(data.StatRules);
            if (hero.Recruit != null || template.ActiveSkills == null) return; // someone on the roster has its own kit
            bool added = false;
            foreach (var skill in template.ActiveSkills)
                if (skill != null && !hero.StartingActives.Contains(skill) && !hero.AllActiveSkills().Contains(skill)) { hero.StartingActives.Add(skill); added = true; }
            if (added) hero.Rebuild(data.StatRules);
        }

        static void Socket(List<SoulCarry> carry, string id)
        {
            var def = SoulSupplies.Get(id);
            if (def == null || !SoulSupplies.Packed(id)) return;
            var entry = carry.Find(c => c.Id == id);
            if (entry == null) carry.Add(new SoulCarry { Id = id, Count = Mathf.Min(def.MaxStack, SoulCampaign.CarryPerKind) });
            else entry.Count = Mathf.Min(SoulCampaign.CarryPerKind, entry.Count + def.MaxStack);
        }

        // A deep copy of a mercenary (sparring fights on copies, never on the real company).
        public static SoulMercenary Clone(SoulMercenary hero, SoulVillageData data)
        {
            var copy = Read(Write(hero), new Index(data), data.StatRules);
            if (copy == null) return null;
            foreach (var entry in hero.SkillLevels) copy.SkillLevels[entry.Key] = entry.Value;
            foreach (var entry in hero.SoulLevels) copy.SoulLevels[entry.Key] = entry.Value;
            return copy;
        }
    }
}
