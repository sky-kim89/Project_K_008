#if UNITY_EDITOR || SOUL_AUTOPLAY // test tool only: the editor and the auto-play build, never the game
using System.Collections.Generic;
using System.Linq;
using SoulMercenaries;
using UnityEngine;

namespace SoulAutoPlay
{
    // The player: looks at the village every few minutes and does what a sensible player would, through the same
    // public calls the game's buttons use. One method a game feature; each try goes through the recorder (money,
    // coverage). Stage 1: founding, hiring, parties, level-ups, healing, the village plan, gear, potions, trips, waves.
    public sealed partial class AutoPlayBot
    {
        readonly SoulCampaign c;
        readonly AutoPlayProfile p;
        readonly AutoPlayRecorder rec;
        readonly System.Random rng;

        public readonly Dictionary<SoulExpedition, AutoPlayTripStart> Starts = new Dictionary<SoulExpedition, AutoPlayTripStart>();
        bool formationDirty = true, gearDirty = true;
        int rerollDay = -1;

        // the dungeon plan of each party (by number): trips farmed on its current depth, failures in a row
        readonly Dictionary<int, int> farmed = new Dictionary<int, int>(), failures = new Dictionary<int, int>(), depthSeen = new Dictionary<int, int>();

        // waves
        int waveTrips;               // dungeon trips since the next wave opened (or since the last one was lost)
        bool lastWaveLost;
        readonly Dictionary<int, int> waveAttempts = new Dictionary<int, int>();
        public float WaveStartClock;
        public int WaveNumber, WaveDefenders, WaveMonsters;
        public float WaveLevelAvg;
        public int WaveLevelMax;

        public AutoPlayBot(SoulCampaign campaign, AutoPlayProfile profile, AutoPlayRecorder recorder, int seed)
        {
            c = campaign;
            p = profile;
            rec = recorder;
            rng = new System.Random(seed ^ 0x5a17);
        }

        // ── roles (by job) ──
        public enum Role { Tank, Healer, Guide, Damage }
        public static Role RoleOf(string job)
        {
            switch (job)
            {
                case "성직자": return Role.Healer;
                case "수호자": case "창기사": case "투사": case "성기사": return Role.Tank;
                case "길잡이": return Role.Guide;
                default: return Role.Damage;
            }
        }

        static int GradeValue(SoulStyleRarity rarity) => rarity == SoulStyleRarity.Rare ? 2 : rarity == SoulStyleRarity.Special ? 1 : 0;

        // ── 창단 ──
        const int FoundingSwaps = 3;
        public void Found()
        {
            if (!c.Founding) return;
            // the die is free and unlimited for a player; the tester keeps its old three swaps so runs stay comparable
            for (int swaps = 0; swaps < FoundingSwaps; swaps++)
            {
                // Keep a three-person core instead of rerolling its only tank or healer for rarity.
                var replace = c.Candidates.Select((offer, slot) => new { offer, slot })
                    .Where(x => RoleOf(x.offer.Template.Job) == Role.Guide
                        || c.Candidates.Count(o => RoleOf(o.Template.Job) == RoleOf(x.offer.Template.Job)) > 1)
                    .OrderBy(x => GradeValue(x.offer.Rarity)).ThenBy(x => HireValue(x.offer)).FirstOrDefault();
                if (replace == null) break;
                if (!rec.Do(null, "창단 주사위", $"{replace.offer.Name}({replace.offer.Template.Job})", () => c.RerollCandidate(replace.slot))) break;
            }
            var grades = c.Candidates.ToDictionary(o => o.Recruit.Id, o => AutoPlayRecorder.GradeName(o.Rarity));
            rec.Do(null, "창단", string.Join(", ", c.Candidates.Select(o => $"{o.Name}({o.Template.Job}/{AutoPlayRecorder.GradeName(o.Rarity)})")), () => c.Found("자동 플레이"));
            foreach (var hero in c.Roster)
            {
                rec.Grades[hero.Id] = grades.TryGetValue(hero.Id, out var g) ? g : "일반";
                rec.JoinedDay[hero.Id] = 1;
            }
        }

        // ── one look at the village ──
        public void Act()
        {
            if (c.DayResultPending != null) { c.ConfirmDayResult(); return; }
            LevelUps();
            Heal();
            Essentials(); // provisions come before optional investment and instant training
            Invest();
            Hire();
            Formation();
            Essentials(); // a newly staffed party needs its own provisions too
            Train();
            LevelUps(); // an instant training's pick is applied before the party leaves
            Gear();
            Flags();
            Supplies();
            Elixirs();
            Library();
            Altar();
            Merchant();
            ShopGoods();
            WatchQuests();
            Quests();
            TokenShop();
            Formation(); // token hires must be placed before a wave or departure too
            Essentials();
            Forge(); // last of the spending: what is left over after everything a party needs
            ApplyOrders();
            if (TryWave()) return;
            Tournament();
            BossPortal();
            Depart();
        }

        // ── level-ups: the best scored of the three cards (a little noise), at home ──
        void LevelUps()
        {
            foreach (var hero in c.Roster.ToArray())
                for (int guard = 0; hero.PendingLevels > 0 && guard < 25; guard++)
                {
                    var offer = c.LevelOffer(hero);
                    if (offer == null || offer.Count == 0) break;
                    // every card a stat: a reroll (free, or paid while gold is plenty)
                    if (offer.All(o => o.Kind == SoulLevelPick.Stat) && c.RerollBlock(hero) == null && (c.RerollCost(hero) == 0 || c.Gold - c.RerollCost(hero) >= p.GoldReserve * 4))
                    {
                        rec.Do("레벨업 리롤", "레벨업 리롤", hero.Name, () => c.RerollLevel(hero));
                        offer = c.LevelOffer(hero);
                        if (offer == null || offer.Count == 0) break;
                    }
                    var pick = offer.OrderByDescending(o => Score(hero, o) + p.PickNoise * 3 * rng.NextDouble()).First();
                    int level = hero.Level - hero.PendingLevels + 1;
                    string offered = string.Join(" | ", offer.Select(o => c.OptionName(hero, o)));
                    string name = c.OptionName(hero, pick);
                    if (!rec.Do("레벨업", "레벨업 선택", $"{hero.Name} Lv.{level}: {name}", () => c.ChooseLevel(hero, pick))) break;
                    rec.LevelUps.Add(rec.Day, hero.Name, hero.Job, level, pick.Kind.ToString(), name, offered);
                }
        }

        static readonly StatType[] MainStats = { StatType.Strength, StatType.Agility, StatType.Magic, StatType.Vitality, StatType.Will, StatType.Luck };

        static float Score(SoulMercenary hero, SoulLevelOption option)
        {
            switch (option.Kind)
            {
                case SoulLevelPick.Skill: return 5f;
                case SoulLevelPick.Passive: return 4f;
                case SoulLevelPick.Talent: return 3.6f;
                case SoulLevelPick.SkillLevel: return 3.2f;
                default:
                    var best = MainStats.OrderByDescending(s => hero.Stats.Total(s)).First();
                    return option.Stat == best ? 3f : 2f;
            }
        }

        // ── healing: the church for two wounds or more (or what keeps a party home), 컨디션 when low ──
        void Heal()
        {
            bool church = c.Level(SoulBuildingKind.Church) > 0;
            foreach (var hero in c.Roster.ToArray())
            {
                if (hero.Wounds <= 0 || c.InTreatment(hero)) continue;
                var party = c.PartyOf(hero);
                bool keepsHome = party != null && c.TurnBack(party).Contains(hero);
                if (hero.Wounds < 2 && !keepsHome) continue; // one wound mends at home within the hour
                if (church)
                {
                    string block = c.HealBlock(hero);
                    if (block == null && c.Gold - c.HealCost(hero) < p.GoldReserve / 2) block = "예비금 유지";
                    if (block != null) { rec.Blocked("성당 치료", block); continue; }
                    rec.Do("성당 치료", "성당 치료", $"{hero.Name} 부상 {hero.Wounds}", () => c.HealAtChurch(hero));
                }
                else if (hero.Wounds >= 3 && c.Potions > 0)
                    rec.Do("회복 포션(마을)", "회복 포션 사용", $"{hero.Name} 부상 {hero.Wounds}", () => c.UsePotion(hero));
            }
            if (!church || !p.BuyCondition) return;
            foreach (var party in c.Parties)
            {
                if (party.Members.Count == 0 || c.IsAway(party)) continue;
                if (party.Members.Average(h => h.Condition) >= p.MinCondition) continue;
                foreach (var hero in party.Members.Where(h => h.Condition < 60 && c.Roster.Contains(h)).ToArray())
                {
                    string block = c.RestoreBlock(hero);
                    if (block == null && c.Gold - c.RestoreCost(hero) < p.GoldReserve) block = "예비금 유지";
                    if (block != null) { rec.Blocked("컨디션 회복", block); continue; }
                    rec.Do("컨디션 회복", "컨디션 회복", $"{hero.Name} {hero.Condition:0}", () => c.RestoreCondition(hero));
                }
            }
        }

        // ── the village plan: the first step not done; saves for it when it is only gold that is missing ──
        int savingFor; // the gold the village plan is putting aside (the forge and the shop counter leave it alone)

        void Invest()
        {
            savingFor = 0;
            foreach (var step in p.Invest)
            {
                int now = step.IsPerk ? c.PerkLevel(step.PerkId) : c.Level(step.Building);
                if (now >= step.Level) continue;
                if (now < step.Level - 1) continue; // an earlier rank of it comes first in the list
                int cost = step.IsPerk ? c.NextPerkCost(step.PerkId) : c.UpgradeCost(step.Building);
                if (cost < 0) continue;
                string block = step.IsPerk ? c.PerkBlock(step.PerkId) : c.UpgradeBlock(step.Building);
                if (block == SoulCampaign.GoldShort) block = null;
                string action = step.IsPerk ? "길드 특성" : "건물 강화";
                if (block != null) { rec.Blocked(action, block); continue; } // gated (waves, guild level): the next step
                if (c.Gold - cost < p.GoldReserve) { savingFor = cost; rec.Blocked(action, "금화 모으는 중"); return; } // save for it
                bool ok = step.IsPerk
                    ? rec.Do("길드 특성", action, step.Label, () => c.BuyPerk(step.PerkId))
                    : rec.Do("건물", action, step.Label, () => c.Upgrade(step.Building));
                if (ok) formationDirty = true;
                return; // one a look
            }
            // the plan done (or gated): the cheapest open guild ability or building, while the gold lasts
            int best = int.MaxValue;
            System.Func<bool> buy = null;
            string label = null, category = null;
            foreach (var def in SoulCampaign.PerkDefs)
            {
                string block = c.PerkBlock(def.Perk);
                int cost = c.NextPerkCost(def.Perk);
                if (cost < 0 || block != null && block != SoulCampaign.GoldShort || cost >= best) continue;
                var perk = def.Perk;
                best = cost; buy = () => c.BuyPerk(perk); label = $"특성:{def.Name} {c.PerkLevel(perk) + 1}"; category = "길드 특성";
            }
            foreach (SoulBuildingKind kind in System.Enum.GetValues(typeof(SoulBuildingKind)))
            {
                if (kind == SoulBuildingKind.Memorial || !c.HasBuilding(kind) || c.Building(kind).UpgradeCosts == null) continue;
                int cost = c.UpgradeCost(kind);
                if (cost < 0 || c.UpgradeBlock(kind) != null || cost >= best) continue;
                var k = kind;
                best = cost; buy = () => c.Upgrade(k); label = $"건물:{c.Building(kind).Name} Lv.{c.Level(kind) + 1}"; category = "건물";
            }
            if (buy == null) return;
            if (c.Gold - best < p.GoldReserve * 2) { rec.Blocked("자유 투자", "금화 모으는 중"); return; }
            if (rec.Do(category, category == "건물" ? "건물 강화" : "길드 특성", label, buy)) formationDirty = true;
        }

        // ── training: catch up the least trained; spare gold pays for completion before departure ──
        void Train()
        {
            if (c.TrainingSlots <= 0) return;
            int reserve = p.GoldReserve * Mathf.Max(4, c.Parties.Count * 2);
            foreach (var hero in c.Roster.Where(h => !c.InTreatment(h) && !c.InTournament(h) && h.Wounds == 0)
                .OrderBy(h => h.Trained).ThenByDescending(SoulParty.PowerOf).ToArray())
            {
                if (!c.IsTraining(hero))
                {
                    string block = c.TrainBlock(hero);
                    if (block == "훈련 MAX" || block == "빈 슬롯 없음") continue;
                    if (block == null && c.Gold - c.TrainingCost(hero) < reserve) block = "예비금 유지";
                    if (block != null) { rec.Blocked("훈련", block); continue; }
                    if (!rec.Do("훈련", "훈련", $"{hero.Name} {hero.Trained + 1}회차", () => c.Train(hero))) continue;
                }
                string skipBlock = c.SkipBlock(hero);
                if (skipBlock == null && c.Gold - c.SkipCost(hero) < reserve) skipBlock = "예비금 유지";
                if (skipBlock != null) { rec.Blocked("훈련 즉시 완료", skipBlock); continue; }
                if (rec.Do("훈련 즉시 완료", "훈련 즉시 완료", $"{hero.Name} {hero.Trained + 1}회차", () => c.SkipTraining(hero)))
                    formationDirty = true;
            }
        }

        // A future party needs a tank, a healer, a guide at four seats, then damage dealers.
        int RoleNeed(Role role)
        {
            var everyone = rec.Everyone();
            int parties = Mathf.Min(c.PartyLimit, Mathf.CeilToInt((everyone.Count + 1) / (float)c.PartySize));
            int perParty = role == Role.Damage ? c.PartySize - 2 - (c.PartySize >= 4 ? 1 : 0)
                : role == Role.Guide && c.PartySize < 4 ? 0 : 1;
            if (everyone.Count(h => RoleOf(h.Job) == role) >= parties * perParty) return 0;
            return role == Role.Tank || role == Role.Healer ? 3 : role == Role.Guide ? 2 : 1;
        }

        int HireNeed(SoulHireOffer offer) => RoleNeed(RoleOf(offer.Template.Job));

        // 전투력 for the price; a rich company minds the price less (경력 용병 cost thousands more), and a career talent
        // new to the company is worth a share more (CareerWorth).
        float HireValue(SoulHireOffer offer)
            => SoulParty.PowerOf(offer.Preview(c.Rules)) * CareerWorth(offer) / (1 + Mathf.Max(0, offer.Price) / Mathf.Max(300f, c.Gold / 20f));

        static string CareerText(SoulHireOffer offer)
            => offer.Career == null || offer.CareerTier <= 0 ? "" : $" · 경력 {offer.Career.Name} Lv.{offer.CareerTier}" + (offer.Extras > 0 ? $" +패시브 {offer.Extras}" : "");

        // ── 파티 설정: the profile's 탐색 전략 on every party ──
        void ApplyOrders()
        {
            foreach (var party in c.Parties)
                if (party.Orders.Strategy != p.Strategy)
                    c.ChangeOrders(party, o => o.Strategy = p.Strategy);
        }

        // Rich enough to be choosy: rerolls, spare hands, replacements.
        bool Rich => c.Gold >= p.GoldReserve * 10 + c.Data.HirePrice * 2;
        int rerollsToday;

        bool RerollOffers()
        {
            if (rerollDay != rec.Day) { rerollDay = rec.Day; rerollsToday = 0; }
            int allowed = Rich ? p.OfferRerollsPerDay : 1;
            if (rerollsToday >= allowed || c.Gold - SoulCampaign.OfferRerollCost < p.GoldReserve + c.Data.HirePrice) return false;
            rerollsToday++;
            return rec.Do("고용 후보 새로고침", "고용 후보 새로고침", null, () => c.RerollOffers());
        }

        // ── hiring: empty seats, the best value for the role the company lacks (any role when none of it is offered);
        // where death is final, ReserveHires spare hands on the bench while rich; a full roster lets its weakest go for a
        // much better candidate ──
        void Hire()
        {
            int seats = c.Parties.Where(party => !c.IsAway(party)).Sum(party => c.PartySize - party.Members.Count) - c.Unassigned.Count;
            int reserve = c.Permadeath && Rich ? p.ReserveHires - c.Unassigned.Count : 0;
            for (int guard = 0; guard < 8; guard++)
            {
                bool roleNeed = new[] { Role.Tank, Role.Healer, Role.Guide, Role.Damage }.Any(role => RoleNeed(role) > 0);
                // A surplus founder may stay on the bench when a missing core role is hired.
                if (seats <= 0 && reserve <= 0 && !roleNeed) return;
                if (c.HeadCount >= c.RosterLimit) { Replace(); return; }
                var wanted = c.Offers.Where(o => HireNeed(o) > 0).ToList();
                if (wanted.Count == 0 && roleNeed && RerollOffers()) continue;
                if (wanted.Count == 0 && (seats > 0 || reserve > 0)) wanted = c.Offers.ToList(); // nobody of the role missing: the best of the rest
                if (wanted.Count == 0)
                {
                    rec.Blocked("용병 고용", c.Offers.Count == 0 ? "고용 후보 없음" : "부족한 역할의 후보 없음");
                    return;
                }
                var affordable = wanted.Where(o => c.Gold - o.Price >= p.GoldReserve).ToList();
                if (affordable.Count == 0) { rec.Blocked("용병 고용", "금화 부족"); return; }
                var best = affordable.OrderByDescending(HireNeed).ThenByDescending(HireValue)
                    .ThenByDescending(o => GradeValue(o.Rarity)).ThenBy(o => o.Name, System.StringComparer.Ordinal).First();
                var ids = new HashSet<string>(c.Roster.Select(h => h.Id));
                if (!rec.Do("고용", "용병 고용", $"{best.Name}({best.Template.Job}/{AutoPlayRecorder.GradeName(best.Rarity)}/Lv{best.Level}) {best.Price} · 부족 역할 {RoleOf(best.Template.Job)} · 가치 {HireValue(best):0.0}{CareerText(best)}", () => c.Hire(best))) return;
                if (best.Career != null) rec.CareerHires++;
                foreach (var hero in c.Roster.Where(h => !ids.Contains(h.Id)))
                {
                    rec.Grades[hero.Id] = AutoPlayRecorder.GradeName(best.Rarity);
                    rec.JoinedDay[hero.Id] = rec.Day;
                }
                if (seats > 0) seats--; else reserve--;
                formationDirty = true;
            }
        }

        // The roster is full: the weakest one at home (no party away, no tournament) goes for a candidate ReplaceRatio
        // times as strong, once a look.
        void Replace()
        {
            if (!Rich) { rec.Blocked("용병 고용", "정원 가득"); return; }
            var weakest = c.Roster.Where(h => !c.InTournament(h) && !c.InTreatment(h) && !(c.PartyOf(h) is SoulParty party && c.IsAway(party)))
                .OrderBy(SoulParty.PowerOf).FirstOrDefault();
            var best = c.Offers.Where(o => c.Gold - o.Price >= p.GoldReserve).OrderByDescending(o => SoulParty.PowerOf(o.Preview(c.Rules))).FirstOrDefault();
            if (weakest == null || best == null || SoulParty.PowerOf(best.Preview(c.Rules)) < SoulParty.PowerOf(weakest) * p.ReplaceRatio)
            {
                rec.Blocked("용병 고용", "정원 가득");
                return;
            }
            if (!rec.Do(null, "용병 해고", $"{weakest.Name}({weakest.Job}/Lv{weakest.Level}) → {best.Name}", () => c.Dismiss(weakest))) return;
            formationDirty = true;
            var ids = new HashSet<string>(c.Roster.Select(h => h.Id));
            if (!rec.Do("고용", "용병 고용", $"{best.Name}({best.Template.Job}/{AutoPlayRecorder.GradeName(best.Rarity)}/Lv{best.Level}) {best.Price} · 교체{CareerText(best)}", () => c.Hire(best))) return;
            if (best.Career != null) rec.CareerHires++;
            foreach (var hero in c.Roster.Where(h => !ids.Contains(h.Id)))
            {
                rec.Grades[hero.Id] = AutoPlayRecorder.GradeName(best.Rarity);
                rec.JoinedDay[hero.Id] = rec.Day;
            }
        }

        // ── parties: reserve each home party's roles before filling damage seats; away teams stay intact ──
        void Formation()
        {
            if (!formationDirty || c.WaveActive) return;
            var home = c.Parties.Where(pt => !c.IsAway(pt) && !pt.Members.Any(c.InTournament)).ToList();
            if (home.Count == 0) return;
            formationDirty = false;
            var pool = c.Roster.Where(h => !c.InTournament(h)).ToList();
            int size = c.PartySize;
            int k = Mathf.Min(home.Count, Mathf.CeilToInt(pool.Count / (float)size));
            while (k > 1 && pool.Count - (k - 1) * size < 3) k--; // the last party at least three
            var before = home.Select(party => string.Join(",", party.Members.Select(h => h.Id))).ToList();
            foreach (var party in home) foreach (var hero in party.Members.ToArray()) c.Assign(hero, null);
            var teams = home.Take(k).ToList();
            var left = pool.OrderByDescending(SoulParty.PowerOf).ToList();
            var roles = size >= 4 ? new[] { Role.Tank, Role.Healer, Role.Guide } : new[] { Role.Tank, Role.Healer };
            foreach (var role in roles)
                foreach (var party in teams.OrderBy(pt => pt.Power).ToList())
                {
                    var hero = left.FirstOrDefault(h => RoleOf(h.Job) == role);
                    if (hero == null) break;
                    if (!c.Assign(hero, party)) continue;
                    left.Remove(hero);
                }
            foreach (var hero in left.OrderBy(h => RoleOf(h.Job) == Role.Damage ? 0 : 1).ThenByDescending(SoulParty.PowerOf))
            {
                var party = teams.Where(pt => pt.Members.Count < size).OrderBy(pt => pt.Members.Count).ThenBy(pt => pt.Power).FirstOrDefault();
                if (party == null) break;
                c.Assign(hero, party);
            }
            var after = home.Select(party => string.Join(",", party.Members.Select(h => h.Id))).ToList();
            if (!before.SequenceEqual(after))
                rec.Do(null, "파티 편성", string.Join(" / ", c.Parties.Where(pt => pt.Members.Count > 0).Select(pt => $"{pt.Name}: " + string.Join(",", pt.Members.Select(h => $"{h.Name}({h.Job})")))), () => true);
        }

        // ── gear: whatever is better goes on, what nobody wants is sold ──
        void Gear()
        {
            if (!gearDirty) return;
            gearDirty = false;
            foreach (var hero in c.Roster.ToArray())
                if (c.NextUpgrade(hero, out _) != null) rec.Do(null, "장비 교체", hero.Name, () => c.AutoEquip(hero).Count > 0);
            if (c.Level(SoulBuildingKind.Shop) <= 0) return;
            var surplus = c.Inventory.Where(c.Surplus).ToList();
            if (surplus.Count > 0) rec.Do("장비 판매", "장비 판매", $"{surplus.Count}개", () => c.SellMany(surplus) > 0);
        }

        // One of each essential for every home party before buying the second and third.
        void Essentials()
        {
            var home = c.Parties.Where(pt => pt.Members.Count > 0 && !c.IsAway(pt) && !pt.Members.Any(c.InTournament)).ToList();
            // 부활의 두루마리 first: what every party bound for ReviveScrollFloor or deeper (or the wave there) must carry
            // (then one 부활 포션 a party bound there: it goes first, the scroll is kept for a wipe)
            if (ReviveSold)
            {
                int wave = WantsWave() ? c.NextWave : 0;
                foreach (var (id, wanted) in new (string, System.Func<int, int>)[] { (SoulSupplies.ReviveScroll, RevivesFor), (SoulSupplies.RevivePotion, PotionRevivesFor) })
                {
                    var supply = SoulSupplies.Get(id);
                    if (!c.Buyable(id)) continue;
                    int target = home.Sum(pt => Mathf.Max(0, wanted(Mathf.Max(wave, Target(pt))) - c.Carried(pt, id)));
                    while (c.Supply(id) < target)
                    {
                        if (c.Gold - c.SupplyPrice(supply) < p.GoldReserve) { rec.Blocked("필수 보급 구매", "예비금 유지"); break; }
                        if (!rec.Do("상점 구매", "필수 보급 구매", supply.Name, () => c.BuySupply(supply))) break;
                    }
                }
            }
            for (int count = 1; count <= SoulCampaign.CarryPerKind; count++)
                foreach (var id in new[] { SoulSupplies.HealPotion, SoulSupplies.CampKit })
                {
                    if (id == SoulSupplies.HealPotion && count > Mathf.Clamp(p.PotionStockPerParty, 1, SoulCampaign.CarryPerKind)) continue;
                    var supply = SoulSupplies.Get(id);
                    if (!c.SupplyStock().Contains(supply)) continue;
                    int target = home.Sum(pt => Mathf.Max(0, count - c.Carried(pt, id)));
                    while (c.Supply(id) < target)
                    {
                        if (c.Gold - c.SupplyPrice(supply) < p.GoldReserve) { rec.Blocked("필수 보급 구매", "예비금 유지"); return; }
                        if (!rec.Do("상점 구매", "필수 보급 구매", supply.Name, () => c.BuySupply(supply))) return;
                    }
                }
        }

        // Replaces old potion-only lists as well as empty ones; the two essential slots cannot be crowded out.
        void PackSupplies(SoulParty party, int depth)
        {
            var carry = new List<SoulCarry>();
            foreach (var id in new[] { SoulSupplies.HealPotion, SoulSupplies.ReviveScroll, SoulSupplies.CampKit, SoulSupplies.RevivePotion, "potion_stamina", "potion_mana" })
            {
                if (carry.Count >= c.CarryKinds) break;
                int count = c.CarryMax(party, id);
                if (id == SoulSupplies.HealPotion) count = Mathf.Min(count, Mathf.Max(1, p.PotionStockPerParty));
                if (id == SoulSupplies.ReviveScroll) count = Mathf.Min(count, RevivesFor(depth));
                if (id == SoulSupplies.RevivePotion) count = Mathf.Min(count, PotionRevivesFor(depth));
                if (count > 0) carry.Add(new SoulCarry { Id = id, Count = count });
            }
            if (party.Carry.Select(x => x.Id + ":" + x.Count).SequenceEqual(carry.Select(x => x.Id + ":" + x.Count))) return;
            rec.Do("준비물 휴대", "필수 준비물 채우기", party.Name, () => c.SetCarry(party, carry));
        }

        // 부활의 두루마리: on sale (최상, shop Lv.2) — then a must at ReviveScrollFloor and deeper.
        bool ReviveSold => c.Buyable(SoulSupplies.ReviveScroll);
        int RevivesFor(int depth) => !ReviveSold || depth < p.ReviveScrollFloor ? 0 : depth >= p.ReviveScrollFloor + 2 ? 2 : 1;
        int PotionRevivesFor(int depth) => c.Buyable(SoulSupplies.RevivePotion) && depth >= p.ReviveScrollFloor ? 1 : 0;

        // ── waves (지휘 판단): called once the parties have had their trips since it opened and the defence's 전투력 is
        // what the wave needs; everyone home, healed and rested first ──
        public bool WantsWave()
        {
            if (c.Victory || c.WaveActive || c.FloorsCleared < c.NextWave) return false;
            int parties = Mathf.Max(1, c.Parties.Count(party => party.Members.Count > 0));
            if (lastWaveLost ? waveTrips < p.TripsAfterFailedWave * parties : waveTrips < p.TripsBeforeWave * parties) return false;
            return !p.Command || PrepCapped || DefencePower() >= WaveNeed(c.NextWave);
        }

        // After WaveRetryTripsMax trips a party the wave is called whatever the numbers say (a defence that has stopped
        // growing would wait for ever).
        bool PrepCapped => waveTrips >= p.WaveRetryTripsMax * Mathf.Max(1, c.Parties.Count(party => party.Members.Count > 0));

        // What would stand in the wave now (after the bench), in 전투력 (SoulParty.PowerOf).
        int DefencePower()
        {
            PlanBench();
            return c.Defenders.Sum(SoulParty.PowerOf);
        }

        // What a wave needs: the power it was lost with × WaveMargin; and the power the last wave held with, scaled by how
        // much stronger this horde is (its floor's monster power, the square root of its numbers) and by how much of the
        // defence that wave cost (half fallen: half again). The larger of the two; 0 when neither is known (wave 1).
        float WaveNeed(int wave)
        {
            float need = 0;
            if (lostPower.TryGetValue(wave, out int lost)) need = lost * p.WaveMargin;
            if (held.TryGetValue(wave - 1, out var last)) need = Mathf.Max(need, last.power * HordeRatio(wave - 1, wave) * (1 + last.fallenShare));
            return need;
        }

        float HordeRatio(int from, int to)
            => SoulDungeonSession.MonsterPower(to) / SoulDungeonSession.MonsterPower(from)
               * Mathf.Sqrt(c.PlanWave(to).Monsters / (float)Mathf.Max(1, c.PlanWave(from).Monsters));

        readonly Dictionary<int, int> lostPower = new Dictionary<int, int>();
        readonly Dictionary<int, (int power, float fallenShare)> held = new Dictionary<int, (int, float)>();
        public int WavePower; // the defence's 전투력 when the wave was called

        // Who stays back (대기): a party far under the best (WaveBenchGap levels) or under MinPartySize — while what is left
        // still meets the wave's need (weakest first); with no need known, all of them. Never everyone.
        void PlanBench()
        {
            if (!p.Command || c.WaveActive) return;
            var home = c.Parties.Where(pt => pt.Members.Count > 0 && !c.IsAway(pt) && !pt.Members.Any(c.InTournament)).ToList();
            if (home.Count == 0) return;
            float best = home.Max(pt => (float)pt.Members.Average(h => h.Level));
            var weak = home.Where(pt => pt.Members.Count < p.MinPartySize || pt.Members.Average(h => h.Level) <= best - p.WaveBenchGap)
                .OrderBy(pt => pt.Power).ToList();
            float need = WaveNeed(c.NextWave);
            int standing = home.Sum(pt => pt.Members.Where(h => !c.InTreatment(h)).Sum(SoulParty.PowerOf));
            var bench = new HashSet<SoulParty>();
            foreach (var party in weak)
            {
                if (bench.Count + 1 >= home.Count) break;
                int power = party.Members.Where(h => !c.InTreatment(h)).Sum(SoulParty.PowerOf);
                if (need > 0 && standing - power < need) continue;
                bench.Add(party);
                standing -= power;
            }
            foreach (var party in home)
                if (bench.Contains(party) != c.WaveBench.Contains(party.Number)) c.ToggleWaveBench(party);
        }

        public string WaveStatus()
        {
            if (c.Victory) return $"{c.WaveCount}차 격퇴 완료";
            if (c.WaveActive) return $"{WaveNumber}차 방어 중 (시도 {WaveAttempt})";
            if (c.FloorsCleared < c.NextWave) return c.WaveBlock();
            int parties = Mathf.Max(1, c.Parties.Count(party => party.Members.Count > 0));
            int needed = (lastWaveLost ? p.TripsAfterFailedWave : p.TripsBeforeWave) * parties;
            if (waveTrips < needed) return $"{c.NextWave}차 준비 출정 {waveTrips}/{needed}";
            if (p.Command && !PrepCapped)
            {
                int power = DefencePower();
                float need = WaveNeed(c.NextWave);
                if (power < need) return $"{c.NextWave}차 · 전력 {power} / 필요 {need:0} (출정 {waveTrips}/{p.WaveRetryTripsMax * parties})";
            }
            if (c.Away.Count > 0) return $"{c.NextWave}차 · 원정 귀환 대기";
            if (c.Roster.Any(c.InTreatment)) return $"{c.NextWave}차 · 치료 완료 대기";
            if (p.Command && c.Defenders.Any(h => h.Wounds > 0)) return $"{c.NextWave}차 · 부상 회복 대기";
            return c.WaveBlock() ?? $"{c.NextWave}차 도전 가능";
        }

        bool TryWave()
        {
            if (!WantsWave()) return false;
            if (c.Away.Count > 0) return true;                      // wait for everyone
            if (c.Roster.Any(c.InTreatment)) return true;            // wait for the church
            PlanBench();
            if (p.Command && c.Defenders.Any(h => h.Wounds > 0)) { rec.Blocked("웨이브 시작", "부상 회복 대기"); return true; }
            string block = c.WaveBlock();
            if (block != null) { rec.Blocked("웨이브 시작", block); return true; }
            int wave = c.NextWave;
            var defenders = c.Defenders;
            WaveNumber = wave;
            WaveDefenders = defenders.Count;
            WaveMonsters = c.PlanWave(wave).Monsters;
            WaveLevelAvg = defenders.Count > 0 ? (float)defenders.Average(h => h.Level) : 0;
            WaveLevelMax = defenders.Count > 0 ? defenders.Max(h => h.Level) : 0;
            WavePower = defenders.Sum(SoulParty.PowerOf);
            WaveStartClock = c.Clock;
            waveFled = false;
            waveAttempts[wave] = (waveAttempts.TryGetValue(wave, out int n) ? n : 0) + 1;
            foreach (var party in c.Parties.Where(pt => pt.Members.Any(defenders.Contains))) PackSupplies(party, wave);
            int benched = c.Parties.Count(pt => c.WaveBench.Contains(pt.Number) && pt.Members.Count > 0);
            float need = WaveNeed(wave);
            string why = !p.Command ? "" : PrepCapped && WavePower < need ? $" · 준비 상한 (전력 {WavePower}/{need:0})" : need > 0 ? $" · 전력 {WavePower}/{need:0}" : $" · 전력 {WavePower}";
            if (!rec.Do("웨이브", "웨이브 시작", $"{wave}차 · 방어 {defenders.Count}명" + (benched > 0 ? $" · 대기 {benched}파티" : "") + why, () => c.StartWave())) return true;
            foreach (var trip in c.Away.Where(t => t.Wave > 0))
                Starts[trip] = new AutoPlayTripStart { Clock = c.Clock, Target = wave, Mode = "웨이브", FloorsCleared = c.FloorsCleared, Levels = trip.Party.Select(h => h.Level).ToList() };
            return true;
        }

        // The wave under way, a look every village minute:
        //  · 지휘 판단: WaveFleeShare of the defence down while the horde still stands (its boss, or a third of it) — the
        //    player calls everyone out (탈출, a wound each) rather than lose the rest;
        //  · a wave that will not end (what is left can neither win nor fall: it keeps drawing back to the gate): 탈출 for
        //    every squad still out, and straight out if that has not worked within as long again.
        bool waveFled;
        public void WatchWave()
        {
            var squads = c.Away.Where(t => t.Wave > 0 && !t.Settled).ToList();
            if (squads.Count == 0) return;
            float elapsed = SoulClock.ActiveElapsed(WaveStartClock, c.Clock);
            if (p.Command && !waveFled)
            {
                int total = squads.Sum(t => t.Party.Count), down = squads.Sum(t => t.Party.Count(h => !h.Alive));
                var field = squads[0].Session;
                int left = field.Monsters.Count(m => m.Alive);
                bool standing = field.BossAlive || left * 3 >= WaveMonsters;
                if (total > 0 && down >= total * p.WaveFleeShare && standing && !squads.All(t => t.Session.Finished))
                {
                    waveFled = true;
                    foreach (var trip in squads.Where(t => !t.Session.EscapeOrdered && !t.Session.Finished))
                        rec.Do("지휘", "웨이브 전원 후퇴", $"{WaveNumber}차 {trip.Name} · 쓰러짐 {down}/{total} · 남은 적 {left}{(field.BossAlive ? " + 보스" : "")} ({elapsed:0}분)", () => { c.ToggleEscape(trip); return true; });
                    return;
                }
            }
            if (elapsed < p.WaveGiveUpMinutes) return;
            foreach (var trip in squads)
            {
                if (!trip.Session.EscapeOrdered)
                    rec.Do("웨이브", "웨이브 탈출", $"{WaveNumber}차 {trip.Name} ({elapsed:0}분 경과)", () => { c.ToggleEscape(trip); return true; });
                else if (elapsed >= p.WaveGiveUpMinutes * 2)
                    rec.Do("웨이브", "웨이브 강제 귀환", $"{WaveNumber}차 {trip.Name} ({elapsed:0}분 경과)", () => { c.Escape(trip); return true; });
            }
        }

        public int WaveAttempt => waveAttempts.TryGetValue(WaveNumber, out int n) ? n : 0;

        public void OnWaveEnd(bool won, int fallen)
        {
            lastWaveLost = !won;
            float share = WaveDefenders > 0 ? fallen / (float)WaveDefenders : 0;
            if (won) held[WaveNumber] = (WavePower, share);
            else lostPower[WaveNumber] = Mathf.Max(WavePower, lostPower.TryGetValue(WaveNumber, out int was) ? was : 0);
            waveTrips = 0;
            formationDirty = gearDirty = true;
        }

        // ── 지휘 판단 down in the dungeon: the player's 탈출 (the same call as the HUD's), a look every minute. The game's
        // own crisis rule (SoulSessionPlan) only falls back and goes on; the player pulls the party out when:
        //  · a comrade has fallen where death is final (최상) and no 소생/기적 can bring it back soon (a reviver standing
        //    with the skill ready or nearly: up to ReviveWaitMinutes for it), or fewer than MinPartySize are standing;
        //  · the survivors' average HP is under EscapeHealth in a fight (under EscapeHealth − 10% with heal potions left);
        //  · someone is under EscapeLowHp with no heal potion left and no healer standing.
        // Not the boss portal (no death there, and no way out while its boss stands), not a party already heading out.
        public void WatchTrips()
        {
            if (!p.Command) return;
            foreach (var gone in reviveWait.Keys.Where(t => t.Settled).ToList()) reviveWait.Remove(gone);
            foreach (var trip in c.Away)
            {
                if (trip.Settled || trip.Wave > 0 || trip.Challenge) continue;
                var s = trip.Session;
                if (s.Finished || s.Recalled || s.EscapeOrdered || !s.EscapeAllowed) continue;
                if (s.Plan == SoulPartyPlan.Escape || s.Plan == SoulPartyPlan.Retreat) continue;
                var living = trip.Party.Where(h => h.Alive).ToList();
                if (living.Count == 0) continue;
                int fallen = trip.Party.Count - living.Count;
                int potions = (s.Belt.TryGetValue(SoulSupplies.HealPotion, out int a) ? a : 0) + (s.Belt.TryGetValue("potion_greater", out int b) ? b : 0);
                float avg = living.Average(h => h.Hp / Mathf.Max(1f, h.Stats.Total(StatType.MaxHp)));
                var low = living.OrderBy(h => h.Hp / Mathf.Max(1f, h.Stats.Total(StatType.MaxHp))).First();
                float lowHp = low.Hp / Mathf.Max(1f, low.Stats.Total(StatType.MaxHp));
                bool healer = living.Any(h => RoleOf(h.Job) == Role.Healer);
                string why = null;
                if (fallen == 0) reviveWait.Remove(trip);
                if (fallen > 0 && c.Kills(false) && WaitForRevive(trip, living, SoulDungeonSession.Count(s.Pouch, SoulSupplies.ReviveScroll) + SoulDungeonSession.Count(s.Belt, SoulSupplies.RevivePotion) > 0)) continue;
                if (fallen > 0 && c.Kills(false)) why = $"동료 사망 {fallen}명";
                else if (fallen > 0 && living.Count < p.MinPartySize) why = $"생존 {living.Count}명";
                else if (s.InCombat && avg < p.EscapeHealth - (potions > 0 ? .1f : 0)) why = $"전투 중 평균 HP {avg * 100:0}% · 포션 {potions}";
                else if (lowHp < p.EscapeLowHp && potions == 0 && !healer) why = $"{low.Name} HP {lowHp * 100:0}% · 포션·치유사 없음";
                if (why == null) continue;
                var t = trip;
                rec.Do("지휘", "탈출 지시", $"{trip.Name} {s.Floor}층 · {why}", () => { c.ToggleEscape(t); return true; });
            }
        }

        // A comrade down: a 부활의 두루마리 in the pouch (it reads itself), or someone standing has a revive (소생, 기적 …)
        // ready or ready within ReviveSoonSeconds — the
        // player waits for it, ReviveWaitMinutes at most since the fall was seen (the body may be out of its reach).
        readonly Dictionary<SoulExpedition, float> reviveWait = new Dictionary<SoulExpedition, float>();
        const float ReviveSoonSeconds = 20f;
        bool WaitForRevive(SoulExpedition trip, List<SoulMercenary> living, bool scroll)
        {
            bool soon = scroll || living.Any(h => h.ActiveSkills().Any(skill => skill != null && skill.Trigger == SoulTrigger.AllyFallen && skill.ReviveRatio > 0
                && (SoulSkillUsePolicy.CanUse(h, skill, null) || h.SkillCooldowns.TryGetValue(SoulSkillUsePolicy.Id(skill), out float left) && left <= ReviveSoonSeconds)));
            if (!soon) return false;
            if (!reviveWait.TryGetValue(trip, out float since)) reviveWait[trip] = since = c.Clock;
            return c.Clock - since < p.ReviveWaitMinutes;
        }

        // ── trips ──
        // A party at its target floor hunts there and never takes the exit, so a floor counts as cleared only on the way
        // past it. The party aims PushDepth floors under its depth (the median of its members' deepest): it walks
        // straight through what it has cleared, clears what it can on the way and hunts where it stops — and turns back
        // by itself when the fight is lost (the game's own retreat). A bad trip (wiped, half fallen) aims one shallower.
        int Target(SoulParty party)
        {
            var depths = party.Members.Select(h => h.HighestFloorCleared).OrderBy(d => d).ToList();
            int deepest = depths[(depths.Count - 1) / 2];
            if (!depthSeen.TryGetValue(party.Number, out int seen) || seen != deepest) { depthSeen[party.Number] = deepest; farmed[party.Number] = 0; }
            int target = deepest + p.PushDepth;
            if (deepest >= 1 && (farmed.TryGetValue(party.Number, out int f) ? f : 0) < p.FarmTripsPerFloor) target = deepest; // grow on what it has cleared first
            target -= failures.TryGetValue(party.Number, out int fail) ? fail : 0;
            return Mathf.Clamp(target, Mathf.Max(1, deepest), c.FinalFloor);
        }

        void Depart()
        {
            foreach (var party in c.Parties)
            {
                if (party.Members.Count == 0 || c.IsAway(party)) continue;
                string block = c.DepartBlock(party);
                if (block == null && SoulClock.ReturnTime(c.Clock) - c.Clock < p.MinTripMinutes) block = "22시 마감 임박 (대기)";
                if (block == null && party.Members.Average(h => h.Condition) < p.MinCondition) block = "컨디션 낮음 (휴식)";
                if (block == null && party.Members.Any(h => h.Wounds >= 2)) block = "부상 (회복 대기)";
                // 지휘 판단: a party of one or two does not go down while the company has the people for a real one (it is
                // re-formed); a company that has no more goes, but only to hunt floor 1
                bool few = p.Command && party.Members.Count < p.MinPartySize;
                if (block == null && few && c.Roster.Count(h => !c.InTournament(h) && !c.InTreatment(h) && !(c.PartyOf(h) is SoulParty other && c.IsAway(other))) >= p.MinPartySize)
                {
                    formationDirty = true;
                    block = "소수 파티 (재편성)";
                }
                if (block != null) { rec.Blocked("던전 출정", block); continue; }
                int target = few ? 1 : Target(party);
                // 부활의 두루마리 is a must from ReviveScrollFloor down: none to carry — no deeper than the floor above
                if (RevivesFor(target) > 0 && c.CarryMax(party, SoulSupplies.ReviveScroll) <= 0)
                {
                    rec.Blocked("던전 출정", $"부활의 두루마리 없음 ({target}층 → {p.ReviveScrollFloor - 1}층)");
                    target = Mathf.Max(1, Mathf.Min(target, p.ReviveScrollFloor - 1));
                }
                c.SetTarget(party, target, few ? SoulExploreMode.Hunt : target == c.FinalFloor ? SoulExploreMode.Farm : p.Mode);
                PackSupplies(party, target);
                var start = new AutoPlayTripStart { Clock = c.Clock, Target = target, Mode = SoulParty.ModeName(party.TargetMode), FloorsCleared = c.FloorsCleared, Levels = party.Members.Select(h => h.Level).ToList() };
                SoulExpedition trip = null;
                if (rec.Do("출정", "던전 출정", $"{party.Name} 목표 {target}층 · " + string.Join(",", party.Members.Select(h => $"{h.Name}{h.Level}")), () => (trip = c.Depart(party, c.DaySeed)) != null))
                    Starts[trip] = start;
            }
        }

        // A party is home: its next aim, the wave count.
        public void OnTrip(SoulExpedition trip)
        {
            formationDirty = gearDirty = true;
            if (trip.Wave > 0) return;
            if (!Starts.TryGetValue(trip, out var start)) return;
            int number = trip.Number;
            int fallen = rec.Fallen(trip);
            bool bad = trip.Session.Defeated || fallen * 2 >= trip.Party.Count;
            if (bad) failures[number] = (failures.TryGetValue(number, out int f) ? f : 0) + 1;
            else if (fallen == 0 && failures.TryGetValue(number, out int g) && g > 0) failures[number] = g - 1;
            int seen = depthSeen.TryGetValue(number, out int was) ? was : 0;
            if (!bad && start.Target <= seen) farmed[number] = (farmed.TryGetValue(number, out int n) ? n : 0) + 1;
            if (start.FloorsCleared >= c.NextWave) waveTrips++; // the trip that unlocked it is not preparation after it
        }

        public void MarkFormation() => formationDirty = true;
    }
}
#endif
