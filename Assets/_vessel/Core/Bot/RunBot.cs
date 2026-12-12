using System.Collections.Generic;
using Vessel.Core.Meta;
using Vessel.Core.Sim;

namespace Vessel.Core.Bot
{
    /// <summary>분별 기록(minutes.csv 한 줄).</summary>
    public struct MinuteRow
    {
        public int Minute;
        public int EnemiesAlive, Kills;
        public float DamageTaken, DamageDealt;
        public int Level;
    }

    /// <summary>
    /// 판 안 봇 (계획 M4): 이동·회피·카드·영혼·합성은 SimpleBot(밀집 반대 + 구슬 + 붉은 장판·적의 탄 피하기,
    /// 정책 Random / FocusBasic / Spread, 영혼은 항상 담기, 합성은 항상 실행)에 맡기고,
    /// 판 하나를 끝까지 돌려 RunResult + 분별 기록 + 기본 스킬 Lv.3/5 시각을 남김.
    /// </summary>
    public sealed class RunBot
    {
        public readonly SimpleBot Inner;
        public float BasicL3 = -1f, BasicL5 = -1f;
        public int VesselTalents;
        /// <summary>판 안 동시 적 최대(M6 밸런스 표) · 12:00에 도달한 레벨(-1 = 못 감) · 12:00 직전 동시 적 수.</summary>
        public int PeakEnemies, Level12 = -1, Enemies12 = -1;
        public readonly List<MinuteRow> Minutes = new List<MinuteRow>();

        public RunBot(ulong seed, CardPolicy policy)
        {
            Inner = new SimpleBot(seed) { Policy = policy };
        }

        public RunResult Play(RunSim sim)
        {
            RunState s = sim.State;
            BasicL3 = BasicL5 = -1f;
            PeakEnemies = 0; Level12 = -1; Enemies12 = -1;
            Minutes.Clear();
            int lastKills = 0;
            float lastTaken = 0f, lastDealt = 0f;
            int nextMinuteTick = 60 * Content.Balance.TicksPerSecond;
            while (s.Phase != RunPhase.Ended)
            {
                if (Inner.Resolve(sim)) continue;
                sim.Step(Inner.Decide(s));
                var basic = s.Slots[0];
                if (BasicL3 < 0f && basic.Level >= 3) BasicL3 = s.TimeSeconds;
                if (BasicL5 < 0f && basic.Level >= 5) BasicL5 = s.TimeSeconds;
                if (s.Enemies.Count > PeakEnemies) PeakEnemies = s.Enemies.Count;
                if (Level12 < 0 && s.TimeSeconds >= Content.Balance.RunDurationSeconds - 1e-3f) { Level12 = s.Level; Enemies12 = s.Enemies.Count; }
                if (s.Tick >= nextMinuteTick || s.Phase == RunPhase.Ended)
                {
                    Minutes.Add(new MinuteRow
                    {
                        Minute = (s.Tick + Content.Balance.TicksPerSecond * 60 - 1) / (Content.Balance.TicksPerSecond * 60),
                        EnemiesAlive = s.Enemies.Count, Kills = s.Kills - lastKills,
                        DamageTaken = s.DamageTaken - lastTaken, DamageDealt = s.DamageDealt - lastDealt, Level = s.Level,
                    });
                    lastKills = s.Kills; lastTaken = s.DamageTaken; lastDealt = s.DamageDealt;
                    nextMinuteTick += 60 * Content.Balance.TicksPerSecond;
                }
            }
            VesselTalents = Growth.Talents.VesselCount(s);
            return RunResult.From(s);
        }
    }
}
