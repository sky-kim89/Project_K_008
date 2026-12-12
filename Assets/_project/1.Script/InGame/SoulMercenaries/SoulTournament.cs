using System.Collections.Generic;
using UnityEngine;

namespace SoulMercenaries
{
    // One of the sixteen teams of a tournament: five mercenaries (the company's party as it is, fewer if it has fewer).
    public sealed class SoulTournamentTeam
    {
        public string Name;
        public bool Player;
        public bool Seeded;       // one of the four strong ones (the company's counts as one): one to each quarter of the draw
        public SoulParty Party;   // the company's party (Player)
        // As the team entered: copies, so nothing that happens in the arena touches the real ones.
        public readonly List<SoulMercenary> Members = new List<SoulMercenary>();
        public int Power { get { int power = 0; foreach (var hero in Members) power += SoulParty.PowerOf(hero); return power; } }
    }

    // How a match was settled: a team wiped out, or on time (판정) — the living, then the health left, then the damage dealt.
    public enum SoulVerdict { None, Knockout, Alive, Health, Damage, Coin }

    public sealed class SoulTournamentMatch
    {
        public int Round, Index;
        public SoulTournamentTeam A, B;
        public SoulTournamentTeam Winner;
        public SoulVerdict By;
        // Each team is a session of mercenaries on one shared arena floor (their own AI on both sides): Session the home
        // team's (the company's when it plays: that one is watched), Away the other's.
        public bool HeroesAreA; // the home team is A
        public SoulDungeonSession Session, Away;
        public float Elapsed, Backlog;
        internal bool Flip;
        public int AliveA, AliveB;
        public float HealthA, HealthB, DamageA, DamageB; // health: the living's HP %, added up
        public bool Seen; // its result was shown to the player
        // The company's match waits for the arena's opening (SoulTournamentStage: the banner and the count) before it is
        // fought; Wait: the seconds it has waited (a screen that never says go does not hold it for ever).
        public bool Started;
        internal float Wait;
        internal readonly List<ScriptableObject> Made = new List<ScriptableObject>(); // the arena's data, destroyed after

        public bool Over => Winner != null;
        public bool OnPoints => By != SoulVerdict.None && By != SoulVerdict.Knockout;
        public bool Has(SoulTournamentTeam team) => team != null && (A == team || B == team);
        // the 작전 a team went in with (only a match that is fought has one)
        public SoulDuelPlan? PlanOf(SoulTournamentTeam team)
        {
            var side = team == (HeroesAreA ? A : B) ? Session : Away;
            return side?.DuelPlan;
        }
        public SoulTournamentTeam Other(SoulTournamentTeam team) => A == team ? B : A;
        public float Left => Mathf.Max(0, SoulTournament.TimeLimit - Elapsed);
    }

    // ── the tournament (토너먼트) ──
    // Open once floor 2 is cleared and wave 2 held; once a day. Sixteen teams of five, one of them the company's (one of
    // its parties); the draw is random but the four strong teams — three that could hold the second wave, and the
    // company's — go one to each quarter, so the further a team gets the stronger who it meets. The draw is shown first
    // (참가자 명단: SoulTournamentRoster); entering puts the company's match on screen at once. Only the company's match is
    // fought (on the village's own time: a minute of fighting is a minute of the day, a real second); the others of the
    // round are settled by a weighted coin the moment it ends. Then the round waits for the player (승리 연출, 대진표 →
    // 다음 경기); once the company is out, or has won, the rest of the tournament is settled at once. TimeLimit of fighting
    // decides it on points. Every match the company wins pays a token (토너먼트 상점). The fights are on copies: nobody
    // is hurt, tired or paid in experience. Both teams fight with the mercenaries' own AI (two sessions on one arena
    // floor: SoulDungeonSession.Duel). No way out of the arena, no orders: the player watches.
    public sealed class SoulTournament
    {
        public const int Teams = 16, TeamSize = 5, Rounds = 4;
        public const float TimeLimit = 300f; // fight seconds: 5 real minutes, 5 hours of the village
        public const float StartWait = 60f;  // fight seconds the company's match waits for the arena's go at most (a fallback)
        public static readonly string[] RoundNames = { "16강", "8강", "4강", "결승" };

        public int Day;
        public int Tier;         // the league it is held in (SoulCampaign.TierNames)
        // The company's finish, settled the moment it is out (or has won): where it placed, the league points and the
        // bonus tokens that pays, and whether that took it up a league.
        public bool Settled, Promoted;
        public int Place = -1, PointsWon, BonusTokens; // Place: 0 우승, 1 준우승, 2 4강, 3 8강, 4 16강
        public int PointsBefore = -1; // the league points before this one's were added (-1: they did not count)
        public readonly List<SoulTournamentTeam> Slots = new List<SoulTournamentTeam>(); // the draw, in bracket order
        public readonly List<List<SoulTournamentMatch>> Bracket = new List<List<SoulTournamentMatch>>();
        public int Round;    // the round being fought (Rounds: over)
        public bool Waiting; // the round is over and the company goes on: the next starts when the player says (NextTournamentRound)
        public int ShownRound; // rounds whose results the 대진표 has already shown moving up (the rest it animates)
        public SoulTournamentTeam Champion, PlayerTeam;
        public readonly HashSet<string> Entered = new HashSet<string>(); // the real mercenaries of the company's team
        public SoulExpedition Trip; // the company's team as a trip: its match on screen (SoulGameplayController)
        public int TokensWon;
        public bool Over => Champion != null;

        public List<SoulTournamentMatch> Current => Round < Bracket.Count ? Bracket[Round] : null;
        // The company's match: of the round being fought, or the last one it played.
        public SoulTournamentMatch PlayerMatch
        {
            get
            {
                for (int r = Bracket.Count - 1; r >= 0; r--)
                    foreach (var match in Bracket[r]) if (match.Has(PlayerTeam)) return match;
                return null;
            }
        }
        public bool PlayerOut => PlayerMatch is SoulTournamentMatch last && last.Over && last.Winner != PlayerTeam || Over;
        // Rounds every match of which is settled.
        public int RoundsDone { get { int done = 0; foreach (var round in Bracket) if (round.TrueForAll(match => match.Over)) done++; else break; return done; } }
        // The team the company meets next (the winner of the match beside its last one), once known.
        public SoulTournamentTeam NextFoe
        {
            get
            {
                var last = PlayerMatch;
                if (last == null || !last.Over || last.Winner != PlayerTeam || last.Round + 1 >= Rounds) return null;
                if (last.Round + 1 < Bracket.Count) return Bracket[last.Round + 1].Find(match => match.Has(PlayerTeam))?.Other(PlayerTeam);
                return Bracket[last.Round].Find(match => match.Index == (last.Index ^ 1))?.Winner;
            }
        }
        public static string RoundName(int round) => RoundNames[Mathf.Clamp(round, 0, RoundNames.Length - 1)];
        public static readonly string[] PlaceNames = { "우승", "준우승", "4강", "8강", "16강" };
        public static string PlaceName(int place) => PlaceNames[Mathf.Clamp(place, 0, PlaceNames.Length - 1)];
    }

    public sealed partial class SoulCampaign
    {
        public const int TournamentFloor = 2, TournamentWave = 2;
        // The strong teams' level (and gear grade), the others' level range: for the first tournament, to be tuned by tests.
        public const int StrongLevel = 9, StrongGear = 3, WeakLevelMin = 3, WeakLevelMax = 6, WeakGear = 2, StrongTeams = 3;
        public const int TierLevels = 2; // every league up: this many levels more for every rival

        // ── leagues (등급) ──
        // A finish pays league points (승점) and bonus tokens by place; enough points take the company up a league (the
        // points start over there). The higher the league, the stronger who enters, the more tokens and the better the shop.
        public static readonly string[] TierNames = { "브론즈", "실버", "골드", "플래티넘", "마스터", "챔피언" };
        public static readonly int[] PlacePoints = { 10, 6, 3, 1, 0 };       // 우승, 준우승, 4강, 8강, 16강
        public static readonly int[] PlaceTokens = { 5, 3, 2, 1, 0 };        // bonus tokens at 브론즈 (x TierTokenScale)
        public static readonly int[] PromotePoints = { 15, 20, 25, 30, 40 }; // to leave each league (챔피언: the top)
        public static int TopTier => TierNames.Length - 1;
        public static string TierName(int tier) => TierNames[Mathf.Clamp(tier, 0, TopTier)];
        public static float TierTokenScale(int tier) => 1 + .5f * Mathf.Clamp(tier, 0, TopTier);
        public static int WinTokens(int tier) => 1 + Mathf.Clamp(tier, 0, TopTier) / 2; // each match won
        public static int PromoteAt(int tier) => tier >= TopTier ? 0 : PromotePoints[Mathf.Clamp(tier, 0, PromotePoints.Length - 1)];

        public int TournamentTier, TournamentPoints; // saved

        public SoulTournament Tournament;  // today's (not saved: a reload in the middle of one ends it)
        public int TournamentDay = -1;     // saved: the day the company last entered
        public int Tokens => Wallet.Get(eItem.TournamentToken);

        public string TournamentLock => FloorsCleared >= TournamentFloor && WavesCleared >= TournamentWave ? null : $"{TournamentFloor}층 돌파 · {TournamentWave}차 웨이브 격퇴 필요";
        public bool TournamentRunning => Tournament != null && !Tournament.Over;
        // One of the other team in the company's match (the arena draws it as an enemy).
        public static bool TournamentFoe(SoulCombatant unit)
            => unit is SoulMercenary hero && Current?.Tournament?.PlayerMatch is SoulTournamentMatch match && match.Away != null && match.Away.Mercenaries.Contains(hero);
        // One of the company's own in its match (the arena marks it 아군).
        public static bool TournamentAlly(SoulCombatant unit)
            => unit is SoulMercenary hero && Current?.Tournament?.PlayerMatch is SoulTournamentMatch match && match.Session != null && match.Session.Mercenaries.Contains(hero);
        public bool InTournament(SoulMercenary hero) => hero != null && TournamentRunning && !Tournament.PlayerOut && Tournament.Entered.Contains(hero.Id);

        // Why this party cannot enter now (null: it can).
        public string TournamentBlock(SoulParty party)
        {
            if (TournamentLock != null) return TournamentLock;
            if (TournamentRunning) return "토너먼트 진행 중";
            if (TournamentDay == SoulClock.Day(Clock)) return "오늘은 이미 출전했습니다";
            if (party == null || party.Members.Count == 0) return "파티원이 없습니다";
            if (IsAway(party)) return "원정 중입니다";
            if (WaveActive) return "웨이브 방어 중";
            if (party.Members.Exists(InTreatment)) return "치료 중인 용병";
            return null;
        }

        // Today's draw for this party, not entered yet: the 참가자 명단 shows it, EnterTournament(draw) enters it.
        public SoulTournament DrawTournament(SoulParty party)
        {
            if (TournamentBlock(party) != null) return null;
            int day = SoulClock.Day(Clock);
            var dice = new System.Random(WorldSeed ^ day * 7349 ^ random.Next());
            var tournament = new SoulTournament { Day = day, Tier = TournamentTier };
            var player = new SoulTournamentTeam { Name = "우리 용병단", Player = true, Seeded = true, Party = party };
            player.Members.AddRange(Copies(party.Members));
            foreach (var hero in party.Members) tournament.Entered.Add(hero.Id);
            tournament.PlayerTeam = player;

            var names = new List<string>(TeamNames);
            Shuffle(names, dice);
            var seeds = new List<SoulTournamentTeam> { player };
            var others = new List<SoulTournamentTeam>();
            for (int i = 0; i < SoulTournament.Teams - 1; i++)
            {
                var team = RivalTeam(names[i % names.Count], i < StrongTeams, tournament.Tier, dice);
                (team.Seeded ? seeds : others).Add(team);
            }
            // the draw: a strong team in each quarter, at a random place in it; the rest anywhere else
            Shuffle(seeds, dice);
            Shuffle(others, dice);
            var slots = new SoulTournamentTeam[SoulTournament.Teams];
            int quarter = SoulTournament.Teams / 4;
            for (int q = 0; q < 4; q++) slots[q * quarter + dice.Next(quarter)] = seeds[q];
            for (int i = 0, next = 0; i < slots.Length; i++) if (slots[i] == null) slots[i] = others[next++];
            tournament.Slots.AddRange(slots);
            tournament.Trip = new SoulExpedition { Number = party.Number, Squad = party, Tournament = true, ReturnAt = float.MaxValue };
            return tournament;
        }

        // The company's first opponent in a draw (its neighbour in the bracket).
        public static SoulTournamentTeam FirstFoe(SoulTournament draw)
        {
            int at = draw.Slots.IndexOf(draw.PlayerTeam);
            return at < 0 ? null : draw.Slots[at ^ 1];
        }

        public bool EnterTournament(SoulTournament draw)
        {
            var party = draw?.PlayerTeam?.Party;
            if (party == null || TournamentBlock(party) != null || draw.Day != SoulClock.Day(Clock)) return false;
            // the party as it is now (the 명단 was drawn a moment ago)
            draw.PlayerTeam.Members.Clear();
            draw.PlayerTeam.Members.AddRange(Copies(party.Members));
            draw.Entered.Clear();
            foreach (var hero in party.Members) draw.Entered.Add(hero.Id);
            Tournament = draw;
            TournamentDay = draw.Day;
            StartRound(draw);
            Changed();
            return true;
        }

        static readonly string[] TeamNames =
        {
            "붉은 늑대단", "강철 방패단", "검은 까마귀단", "새벽 사냥꾼", "은빛 창기병", "폭풍 수호대", "황혼 결사", "철갑 곰 형제단",
            "푸른 매 용병단", "잿빛 망토단", "황금 사자단", "서리 송곳니", "불꽃 맹세단", "그림자 발톱", "바위 거인단", "녹색 화살단",
            "밤까마귀 조합", "백야 기사단", "독수리 날개단", "모래폭풍 무리",
        };
        static readonly string[] RivalNames =
        {
            "카일", "브랜", "레오", "마르크", "세린", "이스카", "도윈", "헬가", "로완", "티베", "에단", "미라", "칼렌", "루스", "베일",
            "오스카", "나디아", "구스타", "펠릭스", "아이라", "토르벤", "잉그리드", "라엘", "시안", "모르간", "에리스", "하켄", "벨라", "조린", "케이든",
        };

        static void Shuffle<T>(List<T> list, System.Random dice)
        {
            for (int i = list.Count - 1; i > 0; i--) { int j = dice.Next(i + 1); var t = list[i]; list[i] = list[j]; list[j] = t; }
        }

        // A team of five from the guild's register: a shield, a healer, a blade, a bow or a staff, and one more — strong
        // (StrongLevel, 정예 among them) or ordinary (WeakLevelMin–WeakLevelMax); every league up stronger (TierLevels, better
        // gear, 정예 for everyone from 골드, 전설 for the strong from 플래티넘).
        SoulTournamentTeam RivalTeam(string name, bool strong, int tier, System.Random dice)
        {
            var team = new SoulTournamentTeam { Name = name, Seeded = strong };
            var best = strong ? (tier >= 3 ? SoulStyleRarity.Rare : SoulStyleRarity.Special) : tier >= 2 ? SoulStyleRarity.Special : SoulStyleRarity.Normal;
            var pool = new List<SoulRecruitData>();
            foreach (var entry in Data.Recruits)
                if (entry != null && entry.Template != null && entry.Rarity <= best) pool.Add(entry);
            if (pool.Count == 0) return team;
            int level = Mathf.Min(SoulMercenary.MaxLevel, (strong ? StrongLevel : dice.Next(WeakLevelMin, WeakLevelMax + 1)) + tier * TierLevels);
            int gear = Mathf.Min(5, (strong ? StrongGear : WeakGear) + tier / 2);
            var wanted = new SoulRole?[] { SoulRole.Tank, SoulRole.Support, SoulRole.Melee, SoulRole.Ranged, null };
            var names = new List<string>(RivalNames);
            Shuffle(names, dice);
            for (int i = 0; i < SoulTournament.TeamSize; i++)
            {
                var role = wanted[i];
                var fits = role == null ? pool : pool.FindAll(entry => entry.Template.Role == role);
                if (fits.Count == 0) fits = pool;
                var recruit = fits[dice.Next(fits.Count)];
                var offer = SoulHireOffer.Of(recruit, 0, gear);
                offer.Name = names[i % names.Count];
                offer.Seed = dice.Next(1, int.MaxValue);
                var hero = offer.Make(Rules, $"rival_{name}_{i}");
                hero.Recruit = recruit;
                Grow(hero, level);
                team.Members.Add(hero);
            }
            return team;
        }

        // Levels up to `level`, every pick taken at once: a new skill first, then a skill's level, a passive, a talent, a stat.
        void Grow(SoulMercenary hero, int level)
        {
            while (hero.Level < level && hero.ExperienceToNext > 0) hero.AddExperience(hero.ExperienceToNext, Rules);
            AutoPick(hero);
        }

        // Copies to fight with (SoulSave.Clone), with the guild's stats and blessings they have.
        List<SoulMercenary> Copies(IEnumerable<SoulMercenary> heroes)
        {
            var copies = new List<SoulMercenary>();
            foreach (var hero in heroes)
            {
                var copy = SoulSave.Clone(hero, Data);
                if (copy == null) continue;
                foreach (var buff in hero.Buffs) copy.Buffs[buff.Key] = buff.Value;
                copy.Recruit = hero.Recruit;
                copy.Rebuild(Rules);
                RestoreAll(copy);
                copies.Add(copy);
            }
            SoulCareer.Apply(copies, Rules); // 경력 재능 work in the arena too
            foreach (var copy in copies) RestoreAll(copy);
            return copies;
        }

        // The round's matches: the draw in pairs, then the winners of each two matches before.
        void StartRound(SoulTournament tournament)
        {
            int round = tournament.Round;
            var teams = new List<SoulTournamentTeam>();
            if (round == 0) teams.AddRange(tournament.Slots);
            else foreach (var match in tournament.Bracket[round - 1]) teams.Add(match.Winner);
            var matches = new List<SoulTournamentMatch>();
            for (int i = 0; i + 1 < teams.Count; i += 2)
            {
                var match = new SoulTournamentMatch { Round = round, Index = i / 2, A = teams[i], B = teams[i + 1] };
                match.HeroesAreA = match.A.Player || !match.B.Player && random.Next(2) == 0;
                // only the company's match is fought; the others are settled when it ends (Toss)
                if (match.Has(tournament.PlayerTeam)) Stage(match, WorldSeed ^ (tournament.Day * 31 + round) * 977 ^ i);
                matches.Add(match);
            }
            tournament.Bracket.Add(matches);
            var mine = matches.Find(match => match.Has(tournament.PlayerTeam));
            if (mine != null)
            {
                tournament.Trip.Session = mine.Session;
                tournament.Trip.Party.Clear();
                tournament.Trip.Party.AddRange(mine.Session.Mercenaries);
            }
            else tournament.Trip.Settled = true; // out: nothing more of its to watch
        }

        // The arena: a walled yard, one team at each end facing the other.
        public const int ArenaWidth = 34, ArenaHeight = 20;

        void Stage(SoulTournamentMatch match, int seed)
        {
            var home = match.HeroesAreA ? match.A : match.B;
            var away = match.HeroesAreA ? match.B : match.A;
            var dice = new System.Random(seed);
            var arena = ScriptableObject.CreateInstance<SoulDungeonData>();
            arena.name = "TournamentArena";
            var cells = ArenaLayout(dice.Next(ArenaLayouts));
            var rows = new System.Text.StringBuilder();
            for (int y = 0; y < ArenaHeight; y++)
            {
                for (int x = 0; x < ArenaWidth; x++) rows.Append(x == 0 || y == 0 || x == ArenaWidth - 1 || y == ArenaHeight - 1 || cells.Contains(new Vector2Int(x, y)) ? '#' : '.');
                if (y < ArenaHeight - 1) rows.Append('\n');
            }
            arena.MapRows = rows.ToString();
            arena.PartyStart = new Vector2Int(8, ArenaHeight / 2);
            arena.Exit = new Vector2Int(ArenaWidth / 2, 1);
            arena.BossGatesExit = false;
            match.Made.Add(arena);
            // one floor, two parties on it: each sees the other's mercenaries as its foes (SoulDungeonSession.Duel)
            var floor = new SoulDungeonDay();
            var first = new SoulDungeonSession(arena, Rules, Copies(home.Members), seed, 1, 0, floor) { AutoExplore = false };
            var second = new SoulDungeonSession(arena, Rules, Copies(away.Members), seed ^ 0x5D17, 1, 0, floor) { AutoExplore = false };
            if (home.Player) first.Orders = home.Party.Orders;
            // each team's 작전, never the same for both (SoulDuelPlans): the plan decides the opening and the line-up
            first.DuelPlan = SoulDuelPlans.Draw(first.Mercenaries, second.Mercenaries, dice);
            second.DuelPlan = SoulDuelPlans.Draw(second.Mercenaries, first.Mercenaries, dice, first.DuelPlan);
            first.BeginDuel(second, false);
            second.BeginDuel(first, true);
            Line(first, 8, Vector2.right, dice);
            Line(second, ArenaWidth - 9, Vector2.left, dice);
            match.Session = first;
            match.Away = second;
        }

        static void Line(SoulDungeonSession side, int x, Vector2 facing, System.Random dice)
        {
            int dir = facing.x > 0 ? 1 : -1;
            for (int i = 0; i < side.Mercenaries.Count; i++)
            {
                var hero = side.Mercenaries[i];
                var cell = SoulDuelPlans.Slot(side, i, x, dir, ArenaHeight, dice);
                cell.x = Mathf.Clamp(cell.x, 2, ArenaWidth - 3);
                hero.Position = side.Map.Center(cell);
                hero.Facing = facing;
                side.SetDestination(hero, hero.Position, out Vector2 _, playerOrder: false);
            }
        }

        // The arena's ground, drawn for each match: open, four pillars, a rock in the middle, two staggered walls, or
        // scattered stones. Every layout looks the same from either end (point-symmetric), and the ends where the
        // teams line up (x <= 11 and x >= 22) stay open.
        public const int ArenaLayouts = 5;

        static HashSet<Vector2Int> ArenaLayout(int layout)
        {
            var cells = new HashSet<Vector2Int>();
            void Block(int x0, int y0, int x1, int y1)
            {
                for (int x = x0; x <= x1; x++)
                    for (int y = y0; y <= y1; y++)
                    {
                        cells.Add(new Vector2Int(x, y));
                        cells.Add(new Vector2Int(ArenaWidth - 1 - x, ArenaHeight - 1 - y));
                    }
            }
            switch (layout)
            {
                case 1: Block(12, 5, 13, 6); Block(12, 13, 13, 14); break; // four pillars
                case 2: Block(15, 8, 16, 11); break;                       // a rock in the middle (with its mirror: 4x4)
                case 3: Block(14, 3, 14, 7); break;                        // two staggered walls
                case 4: Block(12, 9, 12, 9); Block(16, 4, 16, 4); Block(15, 14, 15, 14); Block(13, 16, 13, 16); break; // stones
            }
            return cells;
        }

        // ── the clock: every match of the round, then the break, then the next round ──

        public const float TournamentStep = .05f, TournamentBacklog = 10f;

        void TickTournament(float minutes, System.Diagnostics.Stopwatch budget, float budgetMs)
        {
            var tournament = Tournament;
            if (tournament == null || tournament.Over || minutes <= 0) return;
            bool watching = Watching != null && Watching == tournament.Trip && !tournament.Trip.Settled;
            if (tournament.Waiting)
            {
                if (!watching) NextTournamentRound(); // nobody watching (the village): on at once
                return;
            }
            var mine = tournament.Current?.Find(match => match.Session != null && !match.Over);
            if (mine == null) return;
            if (!mine.Started)
            {
                mine.Wait += minutes;
                if (watching && mine.Wait < SoulTournament.StartWait) return; // the arena's opening first
                mine.Started = true;
            }
            Fight(tournament, mine, minutes, watching, budget, budgetMs);
        }

        // The player's go after the 대진표: the next round, its match on screen (the scene reloads on the new session).
        public void NextTournamentRound()
        {
            var tournament = Tournament;
            if (tournament == null || !tournament.Waiting) return;
            tournament.Waiting = false;
            StartRound(tournament);
            Changed();
        }

        // A match nobody fought: a coin weighted by the teams' strength (power squared: the stronger usually goes on).
        void Toss(SoulTournamentMatch match)
        {
            if (match.Over) return;
            double a = System.Math.Pow(Mathf.Max(1, match.A.Power), 2), b = System.Math.Pow(Mathf.Max(1, match.B.Power), 2);
            match.Winner = random.NextDouble() * (a + b) < a ? match.A : match.B;
            match.By = SoulVerdict.Knockout;
        }

        // A minute of the village is a second of fighting (as unwatched dungeons do, in fixed steps while the frame lasts).
        void Fight(SoulTournament tournament, SoulTournamentMatch match, float seconds, bool watched, System.Diagnostics.Stopwatch budget, float budgetMs)
        {
            var session = match.Session;
            session.Unattended = !watched;
            match.Away.Unattended = true;
            match.Backlog = Mathf.Min(match.Backlog + seconds, TournamentBacklog);
            while (!match.Over && match.Backlog > (watched ? 0 : TournamentStep - 1e-4f) && (watched || budget.Elapsed.TotalMilliseconds < budgetMs))
            {
                float dt = Mathf.Min(match.Backlog, TournamentStep);
                // the two teams take turns at moving first, step by step (whoever always went first would strike first)
                match.Flip = !match.Flip;
                if (match.Flip) { session.Tick(dt); match.Away.Tick(dt); }
                else { match.Away.Tick(dt); session.Tick(dt); }
                match.Backlog -= dt;
                match.Elapsed += dt;
                Judge(tournament, match);
            }
        }

        void Judge(SoulTournament tournament, SoulTournamentMatch match)
        {
            var session = match.Session;
            bool heroes = session.Mercenaries.Exists(hero => hero.Alive), foes = match.Away.Mercenaries.Exists(hero => hero.Alive);
            if (heroes && foes && match.Elapsed < SoulTournament.TimeLimit) return;
            Score(match);
            if (heroes != foes)
            {
                match.By = SoulVerdict.Knockout;
                match.Winner = heroes == match.HeroesAreA ? match.A : match.B;
            }
            else
            {
                int call = match.AliveA.CompareTo(match.AliveB);
                match.By = SoulVerdict.Alive;
                if (call == 0) { call = Mathf.Round(match.HealthA * 10).CompareTo(Mathf.Round(match.HealthB * 10)); match.By = SoulVerdict.Health; }
                if (call == 0) { call = Mathf.Round(match.DamageA).CompareTo(Mathf.Round(match.DamageB)); match.By = SoulVerdict.Damage; }
                if (call == 0) { call = random.Next(2) == 0 ? 1 : -1; match.By = SoulVerdict.Coin; }
                match.Winner = call > 0 ? match.A : match.B;
            }
            match.Backlog = 0; // (its arena stays as it ended, on screen; ClearTournament takes it away)
            if (!match.Has(tournament.PlayerTeam)) return;
            if (match.Winner == tournament.PlayerTeam)
            {
                int tokens = WinTokens(tournament.Tier);
                Wallet.Add(eItem.TournamentToken, tokens);
                tournament.TokensWon += tokens;
                if (match.Round >= SoulTournament.Rounds - 1) SettleFinish(tournament, 0);
            }
            else SettleFinish(tournament, SoulTournament.Rounds - match.Round); // lost the final: 1 (준우승) ... the first round: 4 (16강)
            // the rest of the round by the coin; out (or champion): every round after it too
            foreach (var other in tournament.Bracket[match.Round]) Toss(other);
            EndRound(tournament);
            while (tournament.Settled && !tournament.Over)
            {
                tournament.Waiting = false;
                StartRound(tournament);
                foreach (var other in tournament.Current) Toss(other);
                EndRound(tournament);
            }
            Changed();
        }

        // The company is out (or has won): its place pays league points and bonus tokens; enough points, a league up.
        void SettleFinish(SoulTournament tournament, int place)
        {
            if (tournament.Settled) return;
            tournament.Settled = true;
            tournament.Place = place;
            tournament.PointsWon = PlacePoints[place];
            tournament.BonusTokens = Mathf.RoundToInt(PlaceTokens[place] * TierTokenScale(tournament.Tier));
            if (tournament.BonusTokens > 0) Wallet.Add(eItem.TournamentToken, tournament.BonusTokens);
            tournament.TokensWon += tournament.BonusTokens;
            if (TournamentTier == tournament.Tier && TournamentTier < TopTier)
            {
                tournament.PointsBefore = TournamentPoints;
                TournamentPoints += tournament.PointsWon;
                if (TournamentPoints >= PromoteAt(TournamentTier)) { TournamentTier++; TournamentPoints = 0; tournament.Promoted = true; }
            }
            if (place == 0) LeaguesWon.Add(tournament.Tier); // 길드 깃발
            SoulHall.Tournament(this, place, tournament.Tier, tournament.Trip);
        }

        // Where both sides stand: the living, the health they have left (HP %, added up), the damage each side dealt.
        static void Score(SoulTournamentMatch match)
        {
            var session = match.Session;
            int heroes = 0, foes = 0;
            float heroHealth = 0, foeHealth = 0;
            foreach (var hero in session.Mercenaries) if (hero.Alive) { heroes++; heroHealth += 100 * hero.Hp / Mathf.Max(1, hero.Stats.Total(StatType.MaxHp)); }
            foreach (var foe in match.Away.Mercenaries) if (foe.Alive) { foes++; foeHealth += 100 * foe.Hp / Mathf.Max(1, foe.Stats.Total(StatType.MaxHp)); }
            if (match.HeroesAreA)
            {
                match.AliveA = heroes; match.AliveB = foes; match.HealthA = heroHealth; match.HealthB = foeHealth;
                match.DamageA = session.DuelDealt; match.DamageB = match.Away.DuelDealt;
            }
            else
            {
                match.AliveA = foes; match.AliveB = heroes; match.HealthA = foeHealth; match.HealthB = heroHealth;
                match.DamageA = match.Away.DuelDealt; match.DamageB = session.DuelDealt;
            }
        }

        void EndRound(SoulTournament tournament)
        {
            if (tournament.Round >= SoulTournament.Rounds - 1)
            {
                tournament.Champion = tournament.Bracket[tournament.Round][0].Winner;
                tournament.Round = SoulTournament.Rounds;
                tournament.Trip.Settled = true;
                return;
            }
            tournament.Round++;
            tournament.Waiting = true;
        }

        // The tournament leaves with the day it was held on (or a new game): the arenas' data goes with it.
        void ClearTournament()
        {
            if (Tournament == null || TournamentRunning) return;
            foreach (var round in Tournament.Bracket)
                foreach (var match in round)
                    foreach (var made in match.Made) if (made != null) Object.Destroy(made);
            if (Watching == Tournament.Trip) Watching = null;
            Tournament = null;
        }
    }
}
