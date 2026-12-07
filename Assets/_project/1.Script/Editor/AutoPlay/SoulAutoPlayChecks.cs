using System;
using System.Linq;
using System.Reflection;
using SoulMercenaries;
using UnityEditor;
using UnityEngine;

namespace SoulAutoPlay
{
    // Isolated campaigns only: -executeMethod SoulAutoPlay.SoulAutoPlayChecks.Run
    public static class SoulAutoPlayChecks
    {
        static SoulVillageData village;

        public static void Run()
        {
            int code = 0;
            try
            {
                village = AssetDatabase.LoadAssetAtPath<SoulVillageData>(SoulAutoPlayMenu.VillagePath);
                AutoPlayGame.SeedGameDice(71);
                CheckExperience();
                CheckDepthAndLegacy();
                CheckEconomy();
                CheckTraining();
                CheckHiring();
                CheckFormationAndReturn();
                CheckWavePreparation();
                CheckProvisions();
                CheckFinalFloorMode();
                Debug.Log("AUTOPLAY CHECKS PASSED: experience, economy, training budget, hiring roles/value, home/away formation, fallen reports, wave preparation, mandatory provisions, final-floor exploration");
            }
            catch (Exception e) { Debug.LogException(e); code = 1; }
            EditorApplication.Exit(code);
        }

        static void Require(bool ok, string message)
        {
            if (!ok) throw new Exception("AUTOPLAY CHECK: " + message);
        }

        static SoulCampaign Campaign(int parties = 1, int gold = 20000)
        {
            var c = new SoulCampaign(village, 71, new ItemData());
            foreach (var party in c.Parties) party.Members.Clear();
            c.Roster.Clear();
            c.Levels[SoulBuildingKind.Guild] = 5;
            c.Levels[SoulBuildingKind.Training] = 3;
            c.Perks[SoulPerk.PartySize] = 2;
            c.Perks[SoulPerk.PartyCount] = parties - 1;
            c.SyncParties();
            c.SetAmount(eItem.Gold, gold);
            c.Offers.Clear();
            return c;
        }

        static SoulMercenary Add(SoulCampaign c, AutoPlayBot.Role role)
        {
            var data = village.HireTemplates.Concat(village.PriestTemplates).First(t => AutoPlayBot.RoleOf(t.Job) == role);
            var hero = SoulDungeonSession.RecruitOne(data, c.Rules, "check_" + c.HeadCount);
            c.Roster.Add(hero);
            c.Record(hero);
            return hero;
        }

        static AutoPlayBot Bot(SoulCampaign c, out AutoPlayRecorder rec)
        {
            rec = new AutoPlayRecorder(c, "check");
            return new AutoPlayBot(c, new AutoPlayProfile(), rec, 71);
        }

        static void Call(AutoPlayBot bot, string method, params object[] args)
            => typeof(AutoPlayBot).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(bot, args);

        static SoulHireOffer Offer(SoulCampaign c, AutoPlayBot.Role role, int price, int level = 1, bool rare = false)
        {
            var recruit = village.Recruits.First(r => AutoPlayBot.RoleOf(r.Job) == role && (r.Rarity == SoulStyleRarity.Rare) == rare);
            var offer = SoulHireOffer.Of(recruit, price, 2);
            offer.Level = level;
            offer.Campaign = c;
            offer.Seed = 71;
            return offer;
        }

        // 회차 (2026-11-19): floors and waves by difficulty, unlocks by the best win, job bundles on the hire list.
        static void CheckDepthAndLegacy()
        {
            Require(SoulCampaign.FloorsOf(SoulDifficulty.Normal) == 8 && SoulCampaign.FloorsOf(SoulDifficulty.Hard) == 9 && SoulCampaign.FloorsOf(SoulDifficulty.Extreme) == 10, "floors by difficulty");
            var hard = Campaign(); hard.Difficulty = SoulDifficulty.Hard;
            Require(hard.FinalFloor == 9 && hard.WaveCount == 9, "a 9-floor company holds nine waves");
            hard.WavesCleared = 8;
            Require(!hard.Victory, "eight waves do not win 어려움");
            hard.WavesCleared = 7; hard.FloorsCleared = 8;
            Require(hard.WaveBlock() == null || !hard.WaveBlock().Contains("층"), "wave 8 opens once floor 8 is cleared");
            hard.FloorsCleared = 8; hard.WavesCleared = 8;
            Require(hard.WaveBlock() == "9층 보스 처치 필요", "the last wave waits for the deepest boss");
            Require(Mathf.Approximately(SoulDungeonSession.FloorPower(9), SoulDungeonSession.FloorPower(8) * SoulDungeonSession.DeepFloorPower), "floor 9 is stronger than floor 8");
            Require(village.Dungeon.Roster(9).Boss == village.Dungeon.Roster(8).Boss && village.Dungeon.Roster(10).Boss != null, "floors 9-10 borrow floor 8's monsters");

            Require(!SoulLegacy.DifficultyOpen(SoulDifficulty.Hard, -1) && SoulLegacy.DifficultyOpen(SoulDifficulty.Hard, 0) && !SoulLegacy.DifficultyOpen(SoulDifficulty.Extreme, 0) && SoulLegacy.DifficultyOpen(SoulDifficulty.Extreme, 1), "a win opens the next difficulty");
            Require(SoulLegacy.BundlesFor(-1) == 1 && SoulLegacy.BundlesFor(0) == 2 && SoulLegacy.BundlesFor(1) == 3 && SoulLegacy.BundlesFor(2) == 4, "a win opens the next job bundle (최상: the ★5 jobs)");
            string opened = SoulLegacy.OpenedText(-1, 0);
            Require(opened.Contains("어려움(9층)") && opened.Contains("화염마법사") && !opened.Contains("사령술사"), "the ending names what opened");
            Require(SoulLegacy.OpenedText(2, 2) == "", "a repeat win opens nothing");
            int jobs = 0; foreach (var bundle in SoulLegacy.JobBundles) jobs += bundle.Length;
            Require(jobs == 18, "every job sits in one bundle");

            var first = new SoulCampaign(village, 73, new ItemData(), founding: true, jobBundles: 1);
            first.Levels[SoulBuildingKind.Guild] = 5;
            first.Levels[SoulBuildingKind.Church] = 1;
            first.RefreshOffers();
            Require(first.Candidates.All(o => SoulLegacy.BundleOf(o.Template.Job) == 1) && first.Offers.All(o => SoulLegacy.BundleOf(o.Template.Job) == 1), "a first company meets only the first bundle");
            Require(new SoulCampaign(village, 73, new ItemData()).JobBundles == SoulLegacy.BundleCount, "a company made outside a new game meets every job");
        }

        static void CheckExperience()
        {
            var c = Campaign(); var h = Add(c, AutoPlayBot.Role.Damage);
            Require(h.AddExperience(899, c.Rules) == 0 && h.Level == 1, "early rewards no longer skip the first level");
            Require(h.AddExperience(1, c.Rules) == 1 && h.Level == 2 && h.PendingLevels == 1, "level boundary leaves one choice");
            var next = Add(c, AutoPlayBot.Role.Damage);
            Require(next.AddExperience(8300, c.Rules) == 4 && next.Level == 5 && next.Experience == 0 && next.SoulSlots == 2, "Lv5 boundary and soul milestone");
            Require(Enumerable.Range(1, 9).Sum(SoulMercenary.ExperienceFor) == 49400, "early cumulative pacing");
            Require(SoulMercenary.ExperienceFor(10) == 13000 && SoulMercenary.ExperienceFor(19) == 142000, "late costs unchanged");
            for (int level = 2; level < SoulMercenary.MaxLevel; level++)
                Require(SoulMercenary.ExperienceFor(level) > SoulMercenary.ExperienceFor(level - 1), "smoothly increasing costs");

            // Past Lv.20: a pick a level, nothing grows.
            var top = Add(c, AutoPlayBot.Role.Damage);
            top.AddExperience(605400, c.Rules);
            int picks = top.PendingLevels;
            float strength = top.Stats.Total(StatType.Strength);
            int slots = top.SoulSlots;
            Require(top.Level == SoulMercenary.MaxLevel && top.ExperienceToNext == SoulMercenary.BeyondExperienceFor(0), "Lv20 reached, next level costs the beyond amount");
            Require(top.AddExperience(SoulMercenary.BeyondExperienceFor(0) - 1, c.Rules) == 0 && top.ShownLevel == 20, "beyond level needs the whole amount");
            Require(top.AddExperience(1 + SoulMercenary.BeyondExperienceFor(1), c.Rules) == 2 && top.ShownLevel == 22 && top.Level == SoulMercenary.MaxLevel, "beyond levels count up");
            Require(top.PendingLevels == picks + 2 && top.SoulSlots == slots && Mathf.Approximately(top.Stats.Total(StatType.Strength), strength), "beyond levels leave picks only");
            Require(top.LevelText == "Lv.22" && SoulMercenary.BeyondExperienceFor(1) > SoulMercenary.BeyondExperienceFor(0), "shown level and rising costs");
        }

        static void CheckEconomy()
        {
            var c = Campaign(gold: 100000);
            var buildings = new[]
            {
                (SoulBuildingKind.Guild, new[] { 0, 800, 2500, 6000, 14000 }),
                (SoulBuildingKind.Shop, new[] { 0, 250, 600 }),
                (SoulBuildingKind.Church, new[] { 200, 350, 700 }),
                (SoulBuildingKind.Training, new[] { 250, 400, 800 }),
                (SoulBuildingKind.Storage, new[] { 0, 250, 550 }),
                (SoulBuildingKind.Library, new[] { 250, 600, 1200 }),
                (SoulBuildingKind.SoulAltar, new[] { 300, 600, 1000 }),
                (SoulBuildingKind.Board, new[] { 0, 300, 700 }),
            };
            foreach (var (kind, costs) in buildings)
                Require(c.Building(kind).UpgradeCosts.SequenceEqual(costs), $"{kind} cost curve in the shipped village");
            c.Levels[SoulBuildingKind.Training] = 2;
            c.GuildLevelBest = SoulCampaign.MaxGuildLevel;
            Require(c.UpgradeCost(SoulBuildingKind.Training) == 800 && c.Upgrade(SoulBuildingKind.Training) && c.Gold == 99200,
                "building purchase charges its displayed midgame price");

            var rows = new[] { 300, 500, 800, 1300, 2000, 3000 };
            foreach (var def in SoulCampaign.PerkDefs.Where(d => d.Costs == null))
                for (int rank = 0; rank < def.MaxLevel; rank++)
                    Require(SoulCampaign.PerkCost(def, rank) == Mathf.RoundToInt(rows[def.Row] * (1 + 1.5f * rank) / 50f) * 50,
                        "guild row and rank prices");
            Require(SoulCampaign.PerkDef(SoulPerk.PartyCount).Costs.SequenceEqual(new[] { 800, 3500, 7000, 12000, 20000 }),
                "later party expansion prices");

            var hero = Add(c, AutoPlayBot.Role.Damage);
            var training = new[] { 100, 250, 450, 700, 1000, 1350, 1750, 2200, 2700, 3250 };
            for (int n = 0; n < training.Length; n++)
            {
                hero.Trained = n;
                Require(c.TrainingCost(hero) == training[n], "training price curve");
            }
            c.Perks[SoulPerk.TrainingCost] = 3;
            int price = c.TrainingCost(hero), before = c.Gold;
            Require(price < 3250 && c.Train(hero) && c.SkipCost(hero) == price && c.SkipTraining(hero) && c.Gold == before - price * 2,
                "late training discount and instant completion charge the same price");

            Require(village.HirePrice == 150 && SoulHireStyles.Premium(SoulStyleRarity.Normal) == 0
                && SoulHireStyles.Premium(SoulStyleRarity.Special) == 150 && SoulHireStyles.Premium(SoulStyleRarity.Rare) == 450,
                "base hire prices are 150, 300 and 600 before individual adjustments");
            var gold = new[] { 1f, 1.08f, 1.16f, 1.16f, 1.16f, 1.16f, 1.16f, 1.16f };
            for (int floor = 1; floor <= SoulDungeonSession.BaseFloors; floor++)
            {
                var session = new SoulDungeonSession(village.Dungeon, c.Rules, new[] { hero }, 71, floor);
                Require(Mathf.Approximately(session.FloorGold, gold[floor - 1] * SoulCampaign.GoldRate), "early gold and later floor scaling");
            }
        }

        static void CheckTraining()
        {
            var c = Campaign();
            for (int i = 0; i < 5; i++) Add(c, AutoPlayBot.Role.Damage);
            var bot = Bot(c, out var rec);
            Call(bot, "Train");
            Require(c.Roster.All(h => h.Trained == 1) && c.Drills.Count == 0 && c.Gold == 19000, "instant completion releases slots and pays both costs");
            Call(bot, "LevelUps");
            Require(c.Roster.All(h => h.PendingLevels == 0), "training choices applied before departure");
            Require(rec.Actions.Rows.Count(r => r[3] == "훈련 즉시 완료" && r[5] == "1") == 5, "instant spending is recorded separately");

            var poor = Campaign(gold: 799); var h = Add(poor, AutoPlayBot.Role.Damage);
            Call(Bot(poor, out _), "Train");
            Require(h.Trained == 0 && poor.IsTraining(h) && poor.Gold == 699, "instant completion preserves the 600-gold reserve");
            var trip = poor.Depart(poor.Parties[0], poor.DaySeed); // unassigned: cannot depart
            Require(trip == null, "unassigned mercenary stays home");
            poor.Assign(h, poor.Parties[0]);
            trip = poor.Depart(poor.Parties[0], poor.DaySeed);
            Require(trip != null && poor.DrillOf(h).IsPaused, "departure pauses training");
            poor.SetAmount(eItem.Gold, 20000);
            Call(Bot(poor, out _), "Train");
            Require(h.Trained == 0 && poor.Gold == 20000, "away mercenaries cannot be rushed");
        }

        static void CheckHiring()
        {
            var c = Campaign();
            Add(c, AutoPlayBot.Role.Healer); Add(c, AutoPlayBot.Role.Guide);
            Add(c, AutoPlayBot.Role.Damage); Add(c, AutoPlayBot.Role.Damage);
            var tank = Offer(c, AutoPlayBot.Role.Tank, 150);
            c.Offers.Add(Offer(c, AutoPlayBot.Role.Damage, 100, 8, rare: true));
            c.Offers.Add(tank);
            Call(Bot(c, out _), "Hire");
            Require(c.Roster.Count == 5 && c.Roster.Last().Recruit == tank.Recruit, "missing tank beats a cheap legendary damage dealer");

            var value = Campaign();
            Add(value, AutoPlayBot.Role.Tank); Add(value, AutoPlayBot.Role.Healer); Add(value, AutoPlayBot.Role.Guide);
            var low = Offer(value, AutoPlayBot.Role.Damage, 200);
            var high = Offer(value, AutoPlayBot.Role.Damage, 200, 8);
            value.Offers.Add(low); value.Offers.Add(high);
            Call(Bot(value, out _), "Hire");
            Require(value.Roster[3].Level == 8, "same-role, same-price offers use actual preview strength");
        }

        static void CheckFormationAndReturn()
        {
            var c = Campaign(2);
            foreach (var role in new[] { AutoPlayBot.Role.Tank, AutoPlayBot.Role.Healer, AutoPlayBot.Role.Guide, AutoPlayBot.Role.Damage, AutoPlayBot.Role.Damage })
                for (int i = 0; i < 2; i++) Add(c, role);
            Add(c, AutoPlayBot.Role.Tank).AddExperience(605400, c.Rules);
            var bot = Bot(c, out var rec);
            Call(bot, "Formation");
            Require(c.Parties.All(pt => pt.Members.Count == 5), "both parties filled");
            Require(c.Parties.All(pt => pt.Members.Count(h => AutoPlayBot.RoleOf(h.Job) == AutoPlayBot.Role.Damage) == 2), "surplus tanks do not take the damage seats");
            foreach (var role in new[] { AutoPlayBot.Role.Tank, AutoPlayBot.Role.Healer, AutoPlayBot.Role.Guide })
                Require(c.Parties.All(pt => pt.Members.Count(h => AutoPlayBot.RoleOf(h.Job) == role) == 1), "core roles reserved for both parties: " + role);

            var trip = c.Depart(c.Parties[0], c.DaySeed);
            Require(trip != null, "first party departs");
            var ids = trip.Party.Select(h => h.Id).ToArray();
            foreach (var hero in c.Parties[1].Members.ToArray()) c.Assign(hero, null);
            bot.MarkFormation(); Call(bot, "Formation");
            Require(c.Parties[1].Members.Count == 5 && trip.Party.Select(h => h.Id).SequenceEqual(ids), "home party rebuilt without touching the away team");
            foreach (var hero in trip.Party) hero.Hp = 0;
            c.Return(trip);
            Require(trip.Party.All(h => h.Alive) && rec.Fallen(trip) == 5, "return restores heroes but reported casualties remain five");
        }

        static void CheckWavePreparation()
        {
            var c = Campaign();
            Add(c, AutoPlayBot.Role.Tank); Add(c, AutoPlayBot.Role.Healer); Add(c, AutoPlayBot.Role.Damage);
            var bot = Bot(c, out _); Call(bot, "Formation");
            var trip = c.Depart(c.Parties[0], c.DaySeed);
            Require(trip != null, "unlocking trip departs");
            bot.Starts[trip] = new AutoPlayTripStart { FloorsCleared = 0, Target = 2 };
            c.FloorsCleared = 1;
            c.Return(trip); bot.OnTrip(trip);
            Require(!bot.WantsWave(), "unlocking a wave does not count as preparing after it opened");
            var farm = c.Depart(c.Parties[0], c.DaySeed);
            Require(farm != null, "preparation trip departs");
            bot.Starts[farm] = new AutoPlayTripStart { FloorsCleared = 1, Target = 1 };
            c.Return(farm); bot.OnTrip(farm);
            Require(bot.WantsWave(), "a full preparation trip permits the wave");
        }

        static void CheckProvisions()
        {
            var c = Campaign(2);
            c.Levels[SoulBuildingKind.Shop] = 3;
            foreach (var supply in SoulSupplies.All) c.SetAmount(supply.Item, 0);
            foreach (var party in c.Parties)
                foreach (var role in new[] { AutoPlayBot.Role.Tank, AutoPlayBot.Role.Healer, AutoPlayBot.Role.Damage })
                    c.Assign(Add(c, role), party);
            foreach (var id in new[] { SoulSupplies.HealPotion, "potion_greater", "potion_stamina", "potion_mana" }) c.AddSupply(id, 30);
            foreach (var party in c.Parties) c.AutoFill(party);
            Require(c.Parties.All(pt => c.Carried(pt, SoulSupplies.CampKit) == 0), "legacy potion lists have no camp slot");
            var bot = Bot(c, out _);
            Call(bot, "Essentials");
            Require(c.Supply(SoulSupplies.CampKit) == 6, "buy enough camp kits for both parties");
            foreach (var party in c.Parties) Call(bot, "PackSupplies", party);
            Require(c.Parties.All(pt => pt.Carry.Count == 2 && c.Carried(pt, SoulSupplies.HealPotion) == 3 && c.Carried(pt, SoulSupplies.CampKit) == 3),
                "two slots always hold healing and camping, replacing old potion-only lists");
            int gold = c.Gold;
            Call(bot, "Essentials"); Call(bot, "Supplies");
            Require(c.Gold == gold && c.Supply(SoulSupplies.CampKit) == 0, "packed stock is counted; two-slot parties buy no optional potions");
            c.Perks[SoulPerk.CarryKinds] = 2;
            foreach (var party in c.Parties) Call(bot, "PackSupplies", party);
            Require(c.Parties.All(pt => pt.Carry.Count == 4 && c.Carried(pt, "potion_stamina") == 3 && c.Carried(pt, "potion_mana") == 3),
                "extra slots carry stamina and mana without losing the essentials");
            Call(bot, "Depart");
            Require(c.Away.Count == 2 && c.Away.All(t => SoulDungeonSession.Count(t.Session.Belt, SoulSupplies.HealPotion) == 3
                && SoulDungeonSession.Count(t.Session.Pouch, SoulSupplies.CampKit) == 3), "normal departures actually take the paid provisions");

            var poor = Campaign(gold: 300);
            foreach (var supply in SoulSupplies.All) poor.SetAmount(supply.Item, 0);
            poor.Levels[SoulBuildingKind.Shop] = 1;
            poor.Assign(Add(poor, AutoPlayBot.Role.Tank), poor.Parties[0]);
            var cautious = Bot(poor, out _);
            Call(cautious, "Essentials"); Call(cautious, "PackSupplies", poor.Parties[0]);
            Require(poor.Gold >= 150 && poor.Carried(poor.Parties[0], SoulSupplies.HealPotion) >= 1
                && poor.Carried(poor.Parties[0], SoulSupplies.CampKit) >= 1, "limited gold buys both essentials before full stacks, preserving the reserve");

            var portal = Campaign(); portal.Levels[SoulBuildingKind.Shop] = 1; portal.WavesCleared = 1;
            portal.Assign(Add(portal, AutoPlayBot.Role.Tank), portal.Parties[0]);
            var challenger = Bot(portal, out _); Call(challenger, "Essentials"); Call(challenger, "BossPortal");
            Require(portal.Away.Count == 1 && portal.Away[0].Challenge
                && SoulDungeonSession.Count(portal.Away[0].Session.Belt, SoulSupplies.HealPotion) == 3
                && SoulDungeonSession.Count(portal.Away[0].Session.Pouch, SoulSupplies.CampKit) == 3, "boss portal packs essentials too");

            var wave = Campaign(); wave.Levels[SoulBuildingKind.Shop] = 1; wave.FloorsCleared = 1;
            wave.Assign(Add(wave, AutoPlayBot.Role.Tank), wave.Parties[0]);
            var defence = new AutoPlayBot(wave, new AutoPlayProfile { TripsBeforeWave = 0 }, new AutoPlayRecorder(wave, "wave supplies"), 71);
            Call(defence, "Essentials"); Call(defence, "TryWave");
            Require(wave.WaveActive && SoulDungeonSession.Count(wave.Away[0].Session.Belt, SoulSupplies.HealPotion) == 3
                && SoulDungeonSession.Count(wave.Away[0].Session.Pouch, SoulSupplies.CampKit) == 3, "wave defence packs essentials too");
        }

        static void CheckFinalFloorMode()
        {
            foreach (int depth in new[] { 5, 7 })
            {
                var c = Campaign(); var hero = Add(c, AutoPlayBot.Role.Tank);
                hero.HighestFloorCleared = depth;
                c.Assign(hero, c.Parties[0]);
                var bot = new AutoPlayBot(c, new AutoPlayProfile { FarmTripsPerFloor = 0 }, new AutoPlayRecorder(c, "mode"), 71);
                Call(bot, "Essentials"); Call(bot, "Depart");
                var trip = c.Away.Single();
                if (depth == 5) Require(trip.Session.TargetFloor == 7 && trip.Session.TargetMode == SoulExploreMode.Hunt, "lower floors keep the profile's hunting mode");
                else
                {
                    Require(trip.Session.TargetFloor == 8 && trip.Session.TargetMode == SoulExploreMode.Farm, "an eighth-floor target selects boss-focused exploration");
                    var lastFloor = new SoulDungeonSession(c.Data.Dungeon, c.Rules, trip.Party, 71, 8)
                        { TargetFloor = trip.Session.TargetFloor, TargetMode = trip.Session.TargetMode };
                    Require(lastFloor.EffectiveMode == SoulExploreMode.Farm, "exploration is effective on arrival at floor eight");
                }
            }
        }
    }
}
