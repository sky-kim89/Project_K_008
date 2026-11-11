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
    // Clearing a floor opens the wave of the same number: its horde waits until the player calls it out (no clock runs
    // down to it). They come over the fields at the village (the guild): the floor's monsters and its remade boss
    // (SoulDungeonGenerator.WaveBoss) together, more of them the more mercenaries stand in the way. Everyone at home (not in the church)
    // defends, party by party, on one field; whoever is down in the dungeon cannot. A party can leave the field at the
    // player's word (탈출, SoulExpedition), a wound each. The kills pay as in the dungeon (experience, gold, loot); the
    // boss always leaves its soul (kept without a stone). A wave lost can be tried again. Every wave held raises what the
    // village may build (UpgradeBlock); eight held: the company has won.
    public sealed partial class SoulCampaign
    {
        public const int WaveCount = 8;
        // The horde besides the boss: WaveBase + WavePerDefender a defender (× the difficulty), WaveCap at most.
        public const int WaveBase = 6, WaveCap = 120;
        public const float WavePerDefender = 1.5f;
        public const int FleeWounds = 1;                             // what running from a wave costs each who runs

        public int WavesCleared;                                     // saved
        public int FloorsCleared;                                    // saved: the deepest floor the company has cleared
        public bool Victory => WavesCleared >= WaveCount;
        public int NextWave => WavesCleared + 1;
        public bool WaveActive => Away.Exists(trip => trip.Wave > 0);
        // Set when a wave starts / the last one is held (the village view takes them: it watches the fight, shows the win).
        public bool WaveAlarm, WonNow;
        readonly List<SoulExpedition> waveTrips = new List<SoulExpedition>();

        // Why the next wave cannot be called now (null: it can).
        public string WaveBlock()
        {
            if (Victory) return "모든 웨이브 격퇴";
            if (WaveActive) return "웨이브 방어 중";
            if (FloorsCleared < NextWave) return $"{NextWave}층 돌파 필요";
            if (Defenders.Count == 0) return "출전할 파티가 없습니다";
            return null;
        }

        // The boss's entrance on screen (SoulWaveStage) before the horde moves: nothing on the field runs meanwhile.
        // The stage ends it when its show is over (ReleaseWave); nobody watching the wave, it ends at once.
        public bool WaveHeld;                                        // not saved
        public void ReleaseWave() => WaveHeld = false;
        bool HoldWave(SoulExpedition trip)
        {
            if (!WaveHeld || trip.Wave <= 0) return false;
            if (Watching == null || Watching.Wave <= 0 || Watching.Settled) { WaveHeld = false; return false; }
            return true;
        }

        // The wave's last result, to open in the village at once (set when the wave ends on screen; not saved).
        public int WaveResultPending;
        // Every report of the wave just fought (one a party that stood in it), party order.
        public List<SoulTripReport> WaveReports(int wave)
        {
            var list = Reports.FindAll(r => r.Wave == wave && !r.Seen);
            if (list.Count == 0) list = Reports.FindAll(r => r.Wave == wave);
            list.Sort((a, b) => a.Party.CompareTo(b.Party));
            return list;
        }

        // A wave's size and strength by the difficulty chosen at the start.
        static float WaveCountScale(SoulDifficulty difficulty) => difficulty == SoulDifficulty.Extreme ? 1.5f : difficulty == SoulDifficulty.Hard ? 1.25f : 1f;
        static float WavePowerScale(SoulDifficulty difficulty) => difficulty == SoulDifficulty.Extreme ? 1.3f : difficulty == SoulDifficulty.Hard ? 1.15f : 1f;

        public SoulWavePlan PlanWave(int wave, int defenders) => new SoulWavePlan
        {
            Number = Mathf.Clamp(wave, 1, WaveCount),
            Monsters = Mathf.Min(WaveCap, Mathf.RoundToInt((WaveBase + WavePerDefender * defenders) * WaveCountScale(Difficulty))),
            Power = WavePowerScale(Difficulty),
        };

        // Who would defend right now: the company's parties, those at home and not in the church (nor the tournament's
        // team). Mercenaries in no party stay behind.
        public List<SoulMercenary> Defenders => Roster.FindAll(hero => PartyOf(hero) != null && !InTreatment(hero) && !InTournament(hero));

        // `hold`: the horde waits for the boss's entrance on screen (WaveHeld).
        public bool StartWave(bool hold = false)
        {
            if (WaveBlock() != null) return false;
            int wave = NextWave;
            var defenders = Defenders;
            var squads = new List<(SoulParty party, List<SoulMercenary> members)>();
            foreach (var party in Parties)
            {
                var members = party.Members.FindAll(defenders.Contains);
                if (members.Count > 0) squads.Add((party, members));
            }
            WaveHeld = hold;
            WaveResultPending = 0;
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
            return true;
        }

        // A wave's squad came back (Return): when the last one is in, the wave is held — or it stands, to be tried again.
        void AfterWave(SoulExpedition trip)
        {
            if (trip.Wave <= 0 || WaveActive) return;
            bool held = waveTrips.Exists(t => t.Session.Finished);
            waveTrips.Clear();
            if (!held)
            {
                Changed($"{trip.Wave}차 웨이브 실패 — 군단이 물러나지 않았습니다");
                return;
            }
            WavesCleared = Mathf.Max(WavesCleared, trip.Wave);
            if (Victory) WonNow = true;
            Changed(Victory ? $"{trip.Wave}차 웨이브 격퇴 — 마을을 끝까지 지켜냈습니다!" : $"{trip.Wave}차 웨이브 격퇴!");
        }
    }
}
