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
    // (SoulDungeonGenerator.WaveBoss) together, as many for a wave whoever defends. Everyone at home (not in the church, nor
    // in a party kept back) defends, party by party, on one field; whoever is down in the dungeon cannot. A party can leave
    // the field at the player's word (탈출, SoulExpedition), a wound each. The kills pay as in the dungeon (experience, gold, loot); the
    // boss always leaves its soul (kept without a stone). A wave lost can be tried again. Every wave held raises what the
    // village may build (UpgradeBlock); eight held: the company has won.
    public sealed partial class SoulCampaign
    {
        public int WaveCount => FinalFloor;
        // The horde besides the boss: fixed for each wave — WaveBase + WavePerWave a wave's number (× the difficulty), never
        // more for more defenders (user 2026-12-05: a wave is the same whoever stands in its way).
        public const int WaveBase = 10, WaveCap = 120;
        public const float WavePerWave = 3f;
        public const int FleeWounds = 1;                             // what running from a wave costs each who runs

        public int WavesCleared;                                     // saved
        public int FloorsCleared;                                    // saved: the deepest floor the company has cleared
        public bool Victory => WavesCleared >= WaveCount;
        public int NextWave => WavesCleared + 1;
        public bool WaveActive => Away.Exists(trip => trip.Wave > 0);
        // Set when a wave starts / the last one is held (the village view takes them: it watches the fight, shows the win).
        public bool WaveAlarm, WonNow;
        // The ending (SoulEndingPanel): shown once a company has won (saved), with what the win opened for the next one.
        public bool EndingSeen;
        public string EndingNote = "";
        readonly List<SoulExpedition> waveTrips = new List<SoulExpedition>();

        // 깃발대: not in the village (nor in 길드 관리) until the first wave is held — then it stands at Lv.1 by itself.
        public bool FlagStandShown => WavesCleared > 0 || Level(SoulBuildingKind.FlagStand) > 0;
        public void OpenFlagStand()
        {
            if (WavesCleared > 0 && Level(SoulBuildingKind.FlagStand) < 1) Levels[SoulBuildingKind.FlagStand] = 1;
        }

        // Why the next wave cannot be called now (null: it can).
        public string WaveBlock()
        {
            if (Victory) return "모든 웨이브 격퇴";
            if (WaveActive) return "웨이브 방어 중";
            if (FloorsCleared < NextWave) return NextWave >= FinalFloor ? $"{NextWave}층 보스 처치 필요" : $"{NextWave}층 돌파 필요";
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
        public static float WaveCountScale(SoulDifficulty difficulty) => difficulty == SoulDifficulty.Extreme ? 1.5f : difficulty == SoulDifficulty.Hard ? 1.25f : 1f;
        public static float WavePowerScale(SoulDifficulty difficulty) => difficulty == SoulDifficulty.Extreme ? 1.3f : difficulty == SoulDifficulty.Hard ? 1.15f : 1f;

        public SoulWavePlan PlanWave(int wave) => new SoulWavePlan
        {
            Number = Mathf.Clamp(wave, 1, WaveCount),
            Monsters = Mathf.Min(WaveCap, Mathf.RoundToInt((WaveBase + WavePerWave * Mathf.Clamp(wave, 1, WaveCount)) * WaveCountScale(Difficulty))),
            Power = WavePowerScale(Difficulty),
        };

        // Who would defend right now: the company's parties, those at home and not in the church (nor the tournament's
        // team), but not a party the player has kept back (WaveBench). Mercenaries in no party stay behind.
        public List<SoulMercenary> Defenders => Roster.FindAll(hero => PartyOf(hero) is SoulParty party && !WaveBench.Contains(party.Number) && !InTreatment(hero) && !InTournament(hero));

        // Parties kept out of the next wave (the wave window's 대기), by number. Not saved: a choice for the wave at hand.
        public readonly HashSet<int> WaveBench = new HashSet<int>();
        public void ToggleWaveBench(SoulParty party)
        {
            if (party == null || WaveActive) return;
            if (!WaveBench.Remove(party.Number)) WaveBench.Add(party.Number);
            Changed();
        }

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
            var plan = PlanWave(wave);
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
            var defenders = new List<SoulMercenary>();
            foreach (var squad in waveTrips) foreach (var hero in squad.Party) if (!defenders.Contains(hero)) defenders.Add(hero);
            waveTrips.Clear();
            if (!held)
            {
                Changed($"{trip.Wave}차 웨이브 실패 — 군단이 물러나지 않았습니다");
                return;
            }
            WavesCleared = Mathf.Max(WavesCleared, trip.Wave);
            OpenFlagStand();
            WaveBench.Clear(); // a new wave: everyone stands again unless kept back anew
            foreach (var hero in defenders) if (Roster.Contains(hero)) Chronicle(hero, $"{trip.Wave}차 웨이브 방어");
            SoulHall.WaveHeld(this);
            if (!Victory) { Changed($"{trip.Wave}차 웨이브 격퇴!"); return; }
            WonNow = true;
            var company = new List<SoulMercenary>(Roster);
            foreach (var away in Away) foreach (var hero in away.Party) if (!company.Contains(hero)) company.Add(hero);
            SoulHall.Victory(this, company);
            string opened = Current == this ? SoulLegacy.RecordClear(Difficulty) : "";
            EndingNote = opened;
            Changed($"{trip.Wave}차 웨이브 격퇴 — 마을을 끝까지 지켜냈습니다!" + (opened.Length > 0 ? "\n" + opened : ""));
        }
    }
}
