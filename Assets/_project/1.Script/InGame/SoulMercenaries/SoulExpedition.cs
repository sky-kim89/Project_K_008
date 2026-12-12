using System.Collections.Generic;
using UnityEngine;

namespace SoulMercenaries
{
    // A party down in the dungeon. Its session runs whether anyone watches it or not (SoulExpeditionRunner):
    // unwatched it goes on at eight times the pace of the village, deciding everything by itself.
    public sealed class SoulExpedition
    {
        public int Number;                  // its party's number
        public string Name => $"{Number}파티";
        public int Wave;                    // > 0: defending the village against that wave (SoulCampaignWave)
        public SoulParty Squad;             // the party at home it belongs to
        public readonly List<SoulMercenary> Party = new List<SoulMercenary>();
        public readonly Dictionary<SoulMercenary, SoulTripStart> Start = new Dictionary<SoulMercenary, SoulTripStart>(); // as they left (the report)
        public SoulDungeonSession Session;
        public float ReturnAt;              // village clock: out of the dungeon then, whatever happens
        public float Backlog;               // dungeon seconds not simulated yet
        public int Seed;                    // the day's dungeon it went into
        public bool Settled;                // back in the village (reported)
        public bool Challenge;              // through the boss portal
        public int ChallengeDay = -1;      // the departure day identifies all parties in the same boss run
        public bool Tournament;             // the company's team in the tournament (SoulTournament): its match on screen, never in Away
        // Put out by the dungeon (22:00, its time up): watched, that end is shown (SoulTripEndStage).
        public string ThrownOut, ThrownNote;
        public const string DayOver = "하루가 지났습니다";

        public bool Over => Session.Finished || Session.Defeated || Session.Recalled;
        // The last floor is cleared: the party waits below until it is thrown out.
        public bool Waiting => Session.Finished && !Session.HasNextFloor;
        public int Alive => Session.Mercenaries.FindAll(hero => hero.Alive).Count;

        public string Status
        {
            get
            {
                var session = Session;
                string floor = Wave > 0 ? $"{Wave}차 웨이브" : Challenge ? $"보스 훈련소 {session.Floor}층" : $"{session.Floor}층";
                if (session.Defeated) return "전멸";
                if (session.Recalled) return Wave > 0 ? "탈출" : "귀환";
                if (Wave > 0) return session.Finished ? $"{floor} 격퇴" : session.EscapeOrdered ? $"{floor} · 탈출 중" : session.Plan == SoulPartyPlan.Fallback ? $"{floor} · 후퇴 중" : $"{floor} · 방어 중";
                if (Waiting) return Challenge ? $"보스 훈련소 {session.Floor}층 도전 완료" : "최종층 돌파 — 귀환 대기";
                if (session.Finished) return $"{floor} 돌파";
                if (session.Plan == SoulPartyPlan.Stranded) return $"{floor} · 탐색 불가";
                if (session.RecallLeft > 0 || session.Plan == SoulPartyPlan.Escape || session.Plan == SoulPartyPlan.Retreat) return $"{floor} · 탈출 중";
                if (session.Plan == SoulPartyPlan.Fallback) return $"{floor} · 후퇴 중";
                if (session.Camping > 0) return $"{floor} · 휴식 중";
                return session.InCombat ? $"{floor} · 전투 중" : $"{floor} · 탐험 중";
            }
        }
    }

    // Expeditions and the village clock (SoulClock): every open party can be down at once (six at most). A party leaves the
        // roster while it is away (nothing in the village can touch it) and comes back by 22:00 — earlier if it
    // escapes or falls.
    public sealed partial class SoulCampaign
    {
        public const int MaxExpeditions = 6;
        // Fixed step for parties nobody watches; how far one may fall behind the clock (dungeon seconds).
        public const float Step = .05f, MaxBacklog = 10f;
        // The party watched: at least one tick a frame, more only while the frame has spent less than WatchBudgetMs on
        // it; what is left over carries to the next frame up to MaxWatchBacklog (dungeon seconds), the rest is let go.
        // A heavy fight then plays a little slower instead of each long frame asking for more ticks the next (the
        // spiral a big wave on a phone fell into).
        public const float WatchBudgetMs = 10f, MaxWatchBacklog = .25f;

        public float Clock = SoulClock.Start;
        public readonly List<SoulExpedition> Away = new List<SoulExpedition>();
        // The party on screen: the village slows to its pace while it is watched.
        public SoulExpedition Watching;
        public bool InExpedition => Away.Count > 0;
        // The day's dungeon: every party that goes down the same day finds the same floors.
        public int WorldSeed;
        public int DaySeed => WorldSeed + SoulClock.Day(Clock) * 7919;
        // Today's dungeon: every party going down today shares its floors (a new one every morning).
        public SoulDungeonDay Today { get; private set; }
        // Everyone the company has, home or away (the guild's roster limit counts both).
        public int HeadCount { get { int count = Roster.Count; foreach (var trip in Away) count += trip.Party.Count; return count; } }
        int turn; // who ticks first when the frame budget runs out

        // Why this party cannot go down now (null: it can).
        public string DepartBlock(SoulParty party) => GateBlock(party) ?? (TurnBack(party).Count > 0 ? "부상이 깊어 출정할 수 없습니다" : null);

        // Who would send the party straight back up: it turns round at once (SoulDungeonSession.FollowPlan) while anyone
        // has RetreatWounds wounds or more after all it can mend, as it would mend them there: mending scrolls, then camps,
        // then healing potions on the worst wound (if its orders spend them on wounds) — and the fewer potions left, the
        // fewer wounds it takes.
        public List<SoulMercenary> TurnBack(SoulParty party)
        {
            var stuck = new List<SoulMercenary>();
            if (!party.Members.Exists(hero => hero.Wounds > 0)) return stuck;
            var wounds = party.Members.ConvertAll(hero => hero.Wounds);
            int scrolls = Carried(party, SoulSupplies.MendScroll), kits = Carried(party, SoulSupplies.CampKit), camp = ExpeditionPerks().CampWounds;
            int small = party.Orders.PotionForWounds ? Carried(party, SoulSupplies.HealPotion) : 0, great = party.Orders.PotionForWounds ? Carried(party, "potion_greater") : 0;
            void Mend(int count) { for (int i = 0; i < wounds.Count; i++) wounds[i] = Mathf.Max(0, wounds[i] - count); }
            int limit = SoulDungeonSession.RetreatWoundsFor(wounds.Count, small + great, party.Orders.Strategy);
            while (wounds.Exists(count => count >= limit) && scrolls + kits + small + great > 0)
            {
                if (scrolls > 0) { scrolls--; Mend(1); }
                else if (kits > 0) { kits--; Mend(camp); }
                else
                {
                    int worst = wounds.IndexOf(Mathf.Max(wounds.ToArray()));
                    wounds[worst] = Mathf.Max(0, wounds[worst] - (great > 0 ? 2 : 1));
                    if (great > 0) great--; else small--;
                }
                limit = SoulDungeonSession.RetreatWoundsFor(wounds.Count, small + great, party.Orders.Strategy);
            }
            for (int i = 0; i < wounds.Count; i++) if (wounds[i] >= limit) stuck.Add(party.Members[i]);
            return stuck;
        }

        string GateBlock(SoulParty party)
        {
            if (DayResultPending != null) return "하루 정산을 확인해 주세요";
            if (SoulClock.TimeOfDay(Clock) < SoulClock.Start || SoulClock.TimeOfDay(Clock) >= SoulClock.End) return "출정 시간은 08:00–22:00입니다";
            if (party.Members.Count == 0) return "파티원이 없습니다";
            if (party.Members.Exists(InTournament)) return "토너먼트 출전 중";
            if (WaveActive) return "웨이브 방어 중";
            if (IsAway(party)) return "원정 중입니다";
            if (party.Members.Exists(InTreatment)) return "치료 중인 용병";
            if (Data.Dungeon == null) return "던전이 없습니다";
            return null;
        }

        public bool CanDepart => Parties.Exists(party => DepartBlock(party) == null);

        // Every party ready to go, through the portal together.
        public List<SoulExpedition> DepartAll()
        {
            var sent = new List<SoulExpedition>();
            foreach (var party in Parties)
                if (DepartBlock(party) == null) { var trip = Depart(party, DaySeed); if (trip != null) sent.Add(trip); }
            return sent;
        }

        // ── the boss portal (도전) ──
        // Once a day the parties chosen go through the boss portal together, into one hall: floor 1's boss first, then
        // one floor down after each boss they beat, as far as they can. Its bosses are made for several parties at once.
        public int ChallengedOn = -1;                                        // the day the boss portal was last used
        public readonly HashSet<int> ChallengeCleared = new HashSet<int>(); // floors whose boss the company has beaten
        public bool ChallengedToday => ChallengedOn == SoulClock.Day(Clock);
        public int ChallengeFloorLimit => Mathf.Clamp(WavesCleared, 0, FinalFloor);

        public string ChallengeBlock(SoulParty party)
        {
            if (Data.Dungeon == null || Data.Dungeon.ChallengeBosses == null || Data.Dungeon.ChallengeBosses.Length == 0) return "보스 훈련소가 닫혀 있습니다";
            if (ChallengeFloorLimit == 0) return "1차 웨이브 격퇴 후 도전할 수 있습니다";
            if (ChallengedToday) return "오늘은 이미 도전했습니다";
            return GateBlock(party); // no turning back from a boss: no wound stops it
        }

        public SoulExpedition DepartChallenge(SoulParty party) => DepartChallenge(new List<SoulParty> { party }).Find(trip => trip.Squad == party);

        // The parties chosen, through the boss portal at once: they share every hall on the way (one day of their own).
        public List<SoulExpedition> DepartChallenge(List<SoulParty> parties)
        {
            var sent = new List<SoulExpedition>();
            var going = parties.FindAll(party => party != null && ChallengeBlock(party) == null);
            if (going.Count == 0) return sent;
            ChallengeResults.Clear();
            var hall = new SoulDungeonDay();
            foreach (var party in going)
            {
                var trip = Depart(party, DaySeed ^ 0xB055, challenge: true, day: hall);
                if (trip != null) sent.Add(trip);
            }
            if (sent.Count > 0) ChallengedOn = SoulClock.Day(Clock);
            return sent;
        }

        // The party goes down with its provisions from owned stock and its soul stones. The
        // church's blessing goes with every party that leaves that day (Launch). challenge: through the boss portal instead (`day`:
        // the halls it shares with the parties that went in with it).
        public SoulExpedition Depart(SoulParty party, int seed, SoulDungeonData dungeon = null, bool challenge = false, SoulDungeonDay day = null)
        {
            dungeon = dungeon != null ? dungeon : Data.Dungeon;
            if (party == null || IsAway(party) || party.Members.Count == 0 || dungeon == null) return null;
            if (challenge && ChallengeBlock(party) != null) return null;
            DoseElixirs(party); // 연금술 공방: each member drinks the party's elixirs on the way down
            var expedition = Launch(party, party.Members, seed, dungeon, challenge, null, day ?? (challenge ? new SoulDungeonDay() : Today ?? (Today = new SoulDungeonDay())));
            Changed(challenge ? $"{expedition.Name} 보스 훈련소 도전! — {SoulClock.HourMinute(expedition.ReturnAt)} 귀환"
                : $"{expedition.Name} 출정! — 목표 {party.TargetFloor}층 {SoulParty.ModeName(party.TargetMode)} · 던전 시간 {SoulClock.DungeonHoursLeft(Clock, expedition.ReturnAt):0}시간, {SoulClock.HourMinute(expedition.ReturnAt)} 귀환");
            return expedition;
        }

        // `members` of `party` out of the village: down the dungeon (its floor 1), through the boss portal, or onto a
        // wave's field (`wave`; every squad of it on the same `day`, and no return time — it ends when the fight does).
        SoulExpedition Launch(SoulParty party, List<SoulMercenary> members, int seed, SoulDungeonData dungeon, bool challenge, SoulWavePlan wave, SoulDungeonDay day)
        {
            if (dungeon == null || members.Count == 0) return null;
            SoulCareer.Apply(members, Rules); // 경력 재능: what each member's career gives the whole party
            foreach (var hero in members)
            {
                // the church's blessing: on everyone who leaves on the day it was given, dungeon, portal or wave (user 2026-12-12)
                if (Blessing != null) hero.Buffs[BlessingKey] = BlessingBonuses(Blessing);
                hero.Rebuild(Rules);
                if (hero.Wounds > 0) SoulFatigue.Add(hero, SoulFatigue.PerWound * hero.Wounds);
            }
            var expedition = new SoulExpedition
            {
                Number = party.Number, Squad = party, Seed = seed, Challenge = challenge, ChallengeDay = challenge ? SoulClock.Day(Clock) : -1, Wave = wave?.Number ?? 0,
                ReturnAt = wave != null ? float.MaxValue : SoulClock.ReturnTime(Clock),
            };
            expedition.Party.AddRange(members);
            foreach (var hero in members) expedition.Start[hero] = SoulTripStart.Of(hero);
            // the company's first trip: the hand-drawn floor the dungeon tour walks (SoulFirstMap), the player at the controls
            bool firstMap = wave == null && !challenge && SoulFirstMap.Wanted(this);
            var session = new SoulDungeonSession(dungeon, Rules, expedition.Party, seed + 101, wave?.Number ?? 1, 0, day, challenge, wave, firstMap ? SoulFirstMap.Build(dungeon) : null)
            {
                Orders = party.Orders,
                ChallengeLimit = challenge ? ChallengeFloorLimit : FinalFloor,
                FinalFloor = FinalFloor,
                JobBundles = JobBundles,
                SoulCap = SoulCap,
                TargetFloor = challenge ? ChallengeFloorLimit : party.TargetFloor, TargetMode = challenge || wave != null ? SoulExploreMode.Hunt : party.TargetMode,
                ExploreMode = wave != null ? SoulExploreMode.Hunt : SoulExploreMode.Advance, // on the way down: straight for the portal (a pathfinder knows it)
            };
            if (challenge)
                for (int floor = 1; floor <= ChallengeFloorLimit; floor++) if (!ChallengeCleared.Contains(floor)) session.ChallengeFirsts.Add(floor);
            expedition.Session = session;
            if (wave == null) session.AutoExplore = !firstMap && BattleSettingsData.AutoExplore;
            session.Perks = ExpeditionPerks();
            Away.Add(expedition);
            Pack(party, session);
            session.AddFreeStones(session.Perks.FreeStones); // 영혼석 보급
            session.AddFreeKits(session.Perks.FreeKits);     // 야영 보급
            foreach (var hero in members) { PauseDrill(hero); Roster.Remove(hero); } // a drill waits until it is back
            Changed();
            return expedition;
        }

        // The clock and every expedition, for `realSeconds` of play. Unwatched parties tick in fixed steps while
        // the frame budget lasts; the watched one every frame (smooth), at the village's slowed pace.
        public void Advance(float realSeconds, float budgetMs = 8f)
        {
            if (DayResultPending != null) return;
            bool watching = Watching != null && !Watching.Settled;
            // (a tournament match runs on the village's own time: watching it does not slow the village)
            float minutes = Mathf.Min(Mathf.Max(0, realSeconds) * (watching && !Watching.Tournament ? SoulClock.WatchRate : 1f), Mathf.Max(0, SoulClock.DayEnd(Clock) - Clock));
            int hour = Mathf.FloorToInt(Clock / 60);
            Clock += minutes;
            MendAtHome(Mathf.FloorToInt(Clock / 60) - hour);
            RestAtHome(minutes / 60f);
            FinishDrills();
            FinishTreatments();
            var budget = System.Diagnostics.Stopwatch.StartNew();
            TickTournament(minutes, budget, budgetMs);
            if (Away.Count == 0) { if (Clock >= SoulClock.DayEnd(Clock)) CloseDay(); return; }
            var parties = Away.ToArray();
            turn = (turn + 1) % parties.Length;
            for (int i = 0; i < parties.Length; i++)
            {
                var trip = parties[(turn + i) % parties.Length];
                if (HoldWave(trip) || HoldBoss(trip)) continue; // the boss's entrance first: the field stands still
                Run(trip, minutes * SoulClock.DungeonRate, trip == Watching, budget, budgetMs);
            }
            // Move the whole hall only after all parties' last combat events have been counted.
            foreach (var trip in parties)
                if (!trip.Settled && trip.Challenge && trip.Session.Finished)
                {
                    if (trip.Session.HasNextFloor) NextFloor(trip);
                    else
                    {
                        var shared = trip.Session.Shared;
                        foreach (var ally in Away.ToArray())
                            if (ally.Challenge && ally.Session.Shared == shared && ally.Session.Finished) Return(ally);
                    }
                }
            if (Clock >= SoulClock.DayEnd(Clock)) CloseDay();
        }

        // 보스 등장 on screen (SoulBossStage): the watched party has just met a boss (in the dungeon, through the boss
        // portal) — its floor, every party and monster on it, stands still until the show is over (ReleaseBoss).
        // Unwatched parties meet theirs without a stop. Not saved.
        public SoulMonster BossEntrance { get; private set; }
        SoulDungeonSession.SharedFloor bossFloor;
        float bossHeldAt;
        public const float MaxBossHold = 12f; // real seconds: a show nobody takes up lets the floor go by itself
        public bool BossHeldOn(SoulDungeonSession session) => BossEntrance != null && session != null && session.Shared == bossFloor;
        public void KeepBoss() => bossHeldAt = Time.realtimeSinceStartup; // the show has begun: the clock from there
        public void ReleaseBoss() { BossEntrance = null; bossFloor = null; }

        bool HoldBoss(SoulExpedition trip)
        {
            if (BossEntrance == null) return false;
            if (Watching == null || Watching.Settled || Watching.Session.Shared != bossFloor || Time.realtimeSinceStartup - bossHeldAt > MaxBossHold)
            {
                ReleaseBoss();
                return false;
            }
            return trip.Session.Shared == bossFloor;
        }

        void Run(SoulExpedition trip, float seconds, bool watched, System.Diagnostics.Stopwatch budget, float budgetMs)
        {
            var session = trip.Session;
            session.Unattended = !watched;
            session.AskOnWipe = watched;
            trip.Backlog = trip.Over ? 0 : Mathf.Min(trip.Backlog + seconds, MaxBacklog);
            double watchFrom = budget.Elapsed.TotalMilliseconds;
            int ticks = 0;
            while (!trip.Over && trip.Backlog > (watched ? 0 : Step - 1e-4f)
                && (watched ? ticks++ == 0 || budget.Elapsed.TotalMilliseconds - watchFrom < WatchBudgetMs : budget.Elapsed.TotalMilliseconds < budgetMs))
            {
                if (session.MeetBoss() is SoulMonster met && watched)
                {
                    BossEntrance = met; bossFloor = session.Shared; bossHeldAt = Time.realtimeSinceStartup; // the show first
                    trip.Backlog = 0;
                    break;
                }
                float dt = Mathf.Min(trip.Backlog, Step);
                float explored = session.DungeonMinutes;
                session.Tick(dt);
                if (!session.Wave) TodayResult.DungeonMinutes += session.DungeonMinutes - explored;
                trip.Backlog -= dt;
            }
            if (watched && trip.Backlog > MaxWatchBacklog) trip.Backlog = MaxWatchBacklog;
            // Under automatic control the party goes down by itself (it only reaches the exit when fit to fight).
            // A retreating party goes home through the portal it reached instead of down.
            if (trip.Wave > 0) { if (trip.Over) Settle(trip); return; } // a wave: over when the fight is, or it has run from it
            if (trip.Challenge && session.Finished) return; // the entire hall moves together after this frame's simulation
            if (session.Finished && session.Plan == SoulPartyPlan.Retreat) Escape(trip);
            else if (session.HasNextFloor && session.AutoControl) NextFloor(trip);
            else if (session.Defeated || session.Recalled) Settle(trip);
            if (!trip.Settled && Clock >= trip.ReturnAt)
            {
                trip.Session.LeaveDungeon("던전의 시간이 다 되었습니다 — 던전 밖으로 튕겨 나갑니다");
                trip.ThrownOut = Clock >= SoulClock.DayEnd(Clock) ? SoulExpedition.DayOver : "원정 시간이 끝났습니다";
                trip.ThrownNote = "던전 밖으로 나왔습니다";
                Settle(trip);
            }
        }

        // Rest at home mends: a wound every hour on the clock for whoever is in the village and not in the church (the
        // church is the quick way). Nobody is left wounded for good for want of gold.
        void MendAtHome(int hours)
        {
            if (hours <= 0) return;
            foreach (var hero in Roster)
                if (hero.Wounds > 0 && !InTreatment(hero)) hero.HealWounds(hours);
        }

        // 컨디션 comes back by the minute at home: in full in bed at the church, half of it for one drilling (a drill on
        // hold is no work).
        void RestAtHome(float hours)
        {
            if (hours <= 0) return;
            foreach (var hero in Roster)
            {
                var drill = DrillOf(hero);
                SoulCondition.Rest(hero, (drill != null && !drill.IsPaused ? hours * SoulCondition.DrillShare : hours) * ConditionRestScale); // 휴양 관리
            }
        }

        // 22:00: every dungeon expedition comes home before the night is skipped.
        void ClearDungeon()
        {
            foreach (var trip in Away.ToArray())
            {
                if (trip.Wave > 0) continue; // the village's own fight goes on
                trip.Session.LeaveDungeon("22:00 — 오늘의 던전 탐험을 마쳤습니다");
                trip.ThrownOut = SoulExpedition.DayOver;
                trip.ThrownNote = "던전이 새로 바뀌어 밖으로 나왔습니다";
                Settle(trip);
            }
            Today = null;
        }

        public void NextFloor(SoulExpedition trip)
        {
            var old = trip.Session;
            if (trip.Settled || !old.HasNextFloor) return;
            var going = trip.Challenge ? Away.FindAll(ally => ally.Challenge && ally.Session.Shared == old.Shared && ally.Session.HasNextFloor)
                : new List<SoulExpedition> { trip };
            foreach (var ally in going)
            {
                ally.Session = ally.Session.NextFloor(ally.Seed + (old.Floor + 1) * 101);
                ally.Backlog = 0;
            }
        }

        // The village's 탈출: the party is told to head for the way out, on its feet (again: it carries on). Nothing
        // left to walk (its floors are done, it only waits): straight home. On a wave's field the way out is the guild.
        public void ToggleEscape(SoulExpedition trip)
        {
            if (trip.Settled) return;
            var session = trip.Session;
            if (session.Finished) Escape(trip);
            else if (session.EscapeOrdered) session.CancelRetreat();
            else session.OrderEscape();
        }

        // Out now with what the party carries (the player chose to stop after a floor).
        public void Escape(SoulExpedition trip)
        {
            if (trip.Settled) return;
            trip.Session.LeaveDungeon("탈출: 전리품을 들고 마을로 돌아갑니다");
            Settle(trip);
        }

        void Settle(SoulExpedition trip)
        {
            if (trip.Settled) return;
            Return(trip);
        }

        // The party comes back up: loot, gold, stones and potions left, quest progress. Whoever fell down there is
        // carried home with FallenWounds wounds (everything it had kept) — at 최상 it is dead, gone for good with
        // everything it carried (equipment, absorbed souls), unless it fell in the boss portal (Kills).
        public List<string> Return(SoulExpedition trip)
        {
            var session = trip.Session;
            var report = new List<string>();
            Away.Remove(trip);
            trip.Settled = true;
            Expeditions++;
            var tripReport = MakeReport(trip);
            Today?.ForgetFirstMap(); // (the tutorial's floor is never seen again)
            TodayResult.Trips++;
            TodayResult.Gear += session.Tally.Items.Count;
            TodayResult.Souls += session.Vault.Count + session.Tally.Absorbed.Count + session.Stash.FindAll(drop => drop.Preserved).Count;
            foreach (var member in tripReport.Heroes) TodayResult.Kills += member.Kills;
            foreach (int floor in session.ChallengeWins) ChallengeCleared.Add(floor);
            Wallet.Add(eItem.Gold, session.Gold);
            // what the party found and nobody wore yet: one last look for who needs it (those who fell too, unless at
            // 최상); the rest goes to the storehouse
            bool kills = Kills(trip.Challenge);
            var takers = trip.Party.FindAll(hero => session.Mercenaries.Contains(hero) && hero.Alive || !kills);
            for (int i = session.Inventory.Count - 1; i >= 0; i--)
            {
                var item = session.Inventory[i];
                var taker = BestTaker(takers, item, out var replace);
                if (taker == null) continue;
                session.Inventory.RemoveAt(i);
                Inventory.AddRange(Wear(taker, item, replace, Rules)); // what it replaced: to the storehouse
                report.Add($"{taker.Name}: {item.Name} 장착");
            }
            Inventory.AddRange(session.Inventory);
            session.FeastOnLeftovers(); // 영혼 포식: a 영혼술사 still standing eats the loose souls
            foreach (var drop in session.Stash) if (drop.Preserved) session.Vault.Add(drop.Soul); // (a stone holds its soul even when the party fell)
            session.Stash.Clear();
            Vault.AddRange(session.Vault);
            Wallet.Add(eItem.SoulStone, session.StonesLeft);
            Unpack(session);
            ShareLessons(session);
            report.Add($"금화 +{session.Gold} · 장비 {session.Inventory.Count}개 · 영혼 {session.Vault.Count}개");
            CountQuests(session, report);
            bool fled = trip.Wave > 0 && session.Recalled;
            foreach (var hero in trip.Party)
            {
                hero.ForgetFloor(); // (home: the floor and its sessions can go)
                FloorsCleared = Mathf.Max(FloorsCleared, hero.HighestFloorCleared);
                ClearElixirs(hero); // out of the dungeon: the elixirs wear off
                SoulCareer.Clear(hero); // and the party's careers with them (rebuilt below)
                if (trip.Wave > 0) SoulCondition.SpendWave(hero, ConditionSpendScale);
                if (session.Mercenaries.Contains(hero) && hero.Alive)
                {
                    Roster.Add(hero); // still in its party: ready to go again together
                    if (fled) hero.AddWounds(FleeWounds);
                    ResumeDrill(hero);
                    hero.Buffs.Remove(BlessingKey);
                    hero.Fatigue = 0; // a night in the village
                    hero.TickTimedBuffs(float.MaxValue);
                    hero.Rebuild(Rules);
                    RestoreAll(hero);
                    continue;
                }
                if (!kills)
                {
                    Roster.Add(hero); // carried out: back in the village, badly hurt
                    hero.Buffs.Remove(BlessingKey);
                    hero.Statuses.Clear();
                    hero.DownTime = 0;
                    hero.Fatigue = 0;
                    hero.TickTimedBuffs(float.MaxValue);
                    hero.AddWounds(FallenWounds);
                    ResumeDrill(hero); // (wounded: it waits)
                    hero.Rebuild(Rules);
                    RestoreAll(hero);
                    report.Add($"{hero.Name} 쓰러짐 — 부상 {hero.Wounds}로 실려 왔습니다");
                    Chronicle(hero, trip.Wave > 0 ? $"{trip.Wave}차 웨이브에서 쓰러짐" : $"{session.Floor}층에서 쓰러짐");
                    continue;
                }
                trip.Squad?.Members.Remove(hero);
                Fallen.Add(hero.Name);
                Chronicle(hero, trip.Wave > 0 ? $"{trip.Wave}차 웨이브에서 전사" : $"{session.Floor}층에서 전사");
                Record(hero).Status = SoulRecordStatus.Fallen; // also those who fell on a floor above the last
                report.Add($"{hero.Name} 사망 — 동료를 잃었습니다");
            }
            if (fled) report.Add($"{trip.Name} 웨이브에서 탈출 — 전원 부상 +{FleeWounds}");
            // back in their old places: the roster keeps the order people joined in (the codex's order)
            Roster.Sort((a, b) => Records.FindIndex(r => r.Id == a.Id).CompareTo(Records.FindIndex(r => r.Id == b.Id)));
            ClearOverflow(report, tripReport); // (the party is home: what it would wear is kept)
            AfterReturn(session, report);
            SoulHall.Trip(this, trip, tripReport);
            string guild = NoteGuildLevel();
            if (guild != null) report.Add(SoulUi.Colored(guild, SoulUi.Good));
            CountFeats(trip, tripReport);
            var flags = NoteFlags();
            if (flags != null) foreach (var news in flags) report.Add(SoulUi.Colored(news, SoulUi.Accent));

            Note(report);
            Changed(report.Exists(line => line.Contains("사망")) ? $"{trip.Name} 귀환 — 잃은 동료가 있습니다" : $"{trip.Name} 귀환");
            AfterWave(trip);
            return report;
        }

        // Log lines in reading order (the newest entry is on top).
        void Note(List<string> lines)
        {
            for (int i = lines.Count - 1; i >= 0; i--) Log.Insert(0, lines[i]);
            while (Log.Count > 12) Log.RemoveAt(Log.Count - 1);
        }
    }
}
