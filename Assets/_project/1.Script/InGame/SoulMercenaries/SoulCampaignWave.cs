using System.Collections.Generic;
using UnityEngine;

namespace SoulMercenaries
{
    // What one wave brings: the floor its monsters come from (= its number), how many besides the boss, how strong.
    public sealed class SoulWavePlan
    {
        public int Number;
        public int Monsters;
        public float Power = 1f;
    }

    // ── waves (웨이브) ──
    // Every evening a horde from the dungeon comes out over the fields at the village (the guild): the first from floor 1,
    // the eighth from floor 8 — the floor's
    // monsters and the boss of its boss portal together, more of them the more mercenaries stand in the way. Everyone
    // at home (not in the church) defends, party by party, on one field; whoever is down in the dungeon cannot. The
    // kills pay as in the dungeon (experience, gold, loot); the boss always leaves its soul (kept without a stone).
    // If every defender falls the village is lost: the game is over. Eight waves held: the company has won.
    public sealed partial class SoulCampaign
    {
        public const int WaveCount = 8, FirstWaveDay = 1;           // a wave every day from the first …
        public const float WaveHour = 20 * 60;                       // … at 20:00
        // The horde besides the boss: WaveBase + WavePerDefender a defender (× the difficulty), WaveCap at most.
        public const int WaveBase = 6, WaveCap = 120;
        public const float WavePerDefender = 1.5f;

        public int WavesCleared;                                     // saved
        public bool GameOver { get; private set; }
        public string GameOverReason { get; private set; }
        public bool Victory => WavesCleared >= WaveCount;
        public int NextWave => WavesCleared + 1;
        public bool WaveActive => Away.Exists(trip => trip.Wave > 0);
        // Set when a wave starts / the last one is held (the village view takes them: it watches the fight, shows the win).
        public bool WaveAlarm, WonNow;
        readonly List<SoulExpedition> waveTrips = new List<SoulExpedition>();

        public static float WaveTime(int wave) => (FirstWaveDay + wave - 2) * SoulClock.DayMinutes + WaveHour;
        public float UntilWave => Victory ? float.MaxValue : WaveTime(NextWave) - Clock;

        // A wave's size and strength by the difficulty chosen at the start.
        static float WaveCountScale(SoulDifficulty difficulty) => difficulty == SoulDifficulty.Extreme ? 1.5f : difficulty == SoulDifficulty.Hard ? 1.25f : 1f;
        static float WavePowerScale(SoulDifficulty difficulty) => difficulty == SoulDifficulty.Extreme ? 1.3f : difficulty == SoulDifficulty.Hard ? 1.15f : 1f;

        public SoulWavePlan PlanWave(int wave, int defenders) => new SoulWavePlan
        {
            Number = Mathf.Clamp(wave, 1, WaveCount),
            Monsters = Mathf.Min(WaveCap, Mathf.RoundToInt((WaveBase + WavePerDefender * defenders) * WaveCountScale(Difficulty))),
            Power = WavePowerScale(Difficulty),
        };

        // Who would defend right now: everyone at home but those in the church.
        public List<SoulMercenary> Defenders => Roster.FindAll(hero => !InTreatment(hero));

        // (called as the clock runs)
        void CheckWave()
        {
            if (GameOver || Victory || WaveActive || Clock < WaveTime(NextWave)) return;
            StartWave();
        }

        void StartWave()
        {
            int wave = NextWave;
            var defenders = Defenders;
            if (defenders.Count == 0)
            {
                EndGame($"{wave}차 웨이브 — 마을을 지킬 용병이 없었습니다");
                return;
            }
            // party by party; those in no party as one more squad (or more, MaxParty to a squad)
            var squads = new List<(SoulParty party, List<SoulMercenary> members)>();
            foreach (var party in Parties)
            {
                var members = party.Members.FindAll(defenders.Contains);
                if (members.Count > 0) squads.Add((party, members));
            }
            var bench = defenders.FindAll(hero => PartyOf(hero) == null);
            for (int i = 0; i < bench.Count; i += MaxParty)
                squads.Add((new SoulParty { Number = Parties.Count + 1 + i / MaxParty }, bench.GetRange(i, Mathf.Min(MaxParty, bench.Count - i))));
            var plan = PlanWave(wave, defenders.Count);
            var field = new SoulDungeonDay();
            int seed = WorldSeed ^ (wave * 104729);
            waveTrips.Clear();
            foreach (var (party, members) in squads)
            {
                var trip = Launch(party, members, seed, Data.Dungeon, false, plan, field);
                if (trip != null) waveTrips.Add(trip);
            }
            WaveAlarm = true;
            Changed($"{wave}차 웨이브 — {wave}층의 군단이 마을로 쳐들어옵니다!");
        }

        // A wave's squad came back (Return): when the last one is in, the wave is held — or the village is lost.
        void AfterWave(SoulExpedition trip)
        {
            if (trip.Wave <= 0 || WaveActive) return;
            bool held = waveTrips.Exists(t => t.Session.Finished);
            waveTrips.Clear();
            if (!held)
            {
                EndGame($"{trip.Wave}차 웨이브 — 용병단이 전멸했습니다");
                return;
            }
            WavesCleared = Mathf.Max(WavesCleared, trip.Wave);
            if (Victory) WonNow = true;
            Changed(Victory ? $"{trip.Wave}차 웨이브 격퇴 — 마을을 끝까지 지켜냈습니다!" : $"{trip.Wave}차 웨이브 격퇴!");
        }

        void EndGame(string reason)
        {
            GameOver = true;
            GameOverReason = reason;
            Watching = null;
            Changed(reason); // (its save is wiped by the runner: SoulExpeditionRunner)
        }
    }
}
