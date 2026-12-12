using System.Collections.Generic;
using Vessel.Core.Content;
using Vessel.Core.Sim;

namespace Vessel.Core.Meta
{
    /// <summary>판 하나를 끝낸 보상 내역(결과 화면 S13의 "줄줄이 더해지는 연출"용 항목 포함).</summary>
    public sealed class RewardSummary
    {
        public float FromKills, FromMinutes, FromBoss, ZoneMul, WinMul, EmberMul;
        public int Embers;                 // 최종 혼불
        public int StageBefore, StageAfter;
        public int MasteryAfter;
        public readonly List<string> NewUnlocks = new List<string>();
    }

    /// <summary>
    /// 보상 (기획서 8.5): 혼불 = (처치 ÷ 20 + 생존 분 × 5 + 보스 100) × (1 + 0.25 × (구역 − 1)) × (승리 1.5) × (혼불 냄새).
    /// 반올림. 그 밖에 윤회 경험치 1, 직업 숙달(보스 처치 +1), 도감·기록, 해금 판정 (기획서 5.1 "매번 얻음").
    /// 중도 포기도 그때까지의 혼불 100% (기획서 3.2).
    /// </summary>
    public static class Rewards
    {
        public static RewardSummary Compute(RunResult r, MetaState m)
        {
            var sum = new RewardSummary();
            sum.FromKills = r.Kills * Balance.EmberPerKill;
            sum.FromMinutes = r.Minutes * Balance.EmberPerMinute;
            sum.FromBoss = r.BossKilled ? Balance.EmberBoss : 0f;
            sum.ZoneMul = 1f + Balance.EmberZoneStep * (r.Zone - 1);
            sum.WinMul = r.Victory ? Balance.EmberWinMul : 1f;
            sum.EmberMul = m != null ? Imprints.EmberMul(m) : 1f;
            sum.Embers = Util.MathX.RoundToInt((sum.FromKills + sum.FromMinutes + sum.FromBoss) * sum.ZoneMul * sum.WinMul * sum.EmberMul);
            return sum;
        }

        /// <summary>판 도중 "이번 판 혼불"(HUD·강제 종료 대비 기록용): 지금 끝나면 받을 양. 할당 없음.</summary>
        public static int Preview(RunState s, MetaState m)
        {
            float zoneMul = 1f + Balance.EmberZoneStep * (s.Config.ZoneIndex - 1);
            float mul = m != null ? Imprints.EmberMul(m) : 1f;
            return Util.MathX.RoundToInt((s.Kills * Balance.EmberPerKill + s.Minutes * Balance.EmberPerMinute) * zoneMul * mul);
        }

        /// <summary>판 결과를 저장 상태에 반영(환생 1회). 저장 파일 쓰기는 호출한 쪽(View)이 함.</summary>
        public static RewardSummary Apply(MetaState m, RunResult r)
        {
            RewardSummary sum = Compute(r, m);
            m.Reincarnations++;
            m.Embers += sum.Embers;
            m.TotalEmbersEarned += sum.Embers;
            sum.StageBefore = m.RebirthStage;
            Reincarnation.AddXp(m, 1);
            sum.StageAfter = m.RebirthStage;

            if (r.BossKilled)
            {
                m.ZonesCleared.Add(r.Zone);
                m.JobMastery[r.JobId] = m.Mastery(r.JobId) + 1;
            }
            sum.MasteryAfter = m.Mastery(r.JobId);

            // 누적·최대 기록 (해금 조건에도 씀)
            m.Add("runs", 1);
            if (r.Victory) m.Add("wins", 1);
            if (r.EndReason == RunEndReason.Died) m.Add("deaths", 1);
            m.Add("kills", r.Kills);
            m.Add("elite_kills", r.EliteKills);
            m.Add("clone_kills", r.CloneKills);
            m.Max("max_kills_run", r.Kills);
            m.Max("max_level_run", r.Level);
            m.Max("max_orbs_run", r.OrbsTaken);
            m.Max("max_fusions_run", r.Fusions.Count);
            float best;
            if (!m.BestSurvival.TryGetValue(r.Zone, out best) || r.SurvivalSeconds > best) m.BestSurvival[r.Zone] = r.SurvivalSeconds;

            // 도감
            for (int i = 0; i < r.SeenStages.Count; i++) m.SeenSkillStages.Add(r.SeenStages[i]);
            for (int i = 0; i < r.Fusions.Count; i++) m.SeenFusions.Add(r.Fusions[i]);
            for (int i = 0; i < r.Souls.Count; i++) m.SeenSouls.Add(r.Souls[i]);
            m.Counters["soul_kinds"] = m.SeenSouls.Count;
            for (int t = 0; t < r.KillsByType.Length; t++)
            {
                if (r.KillsByType[t] == 0) continue;
                string id = Enemies.Get(t).Id;
                int had;
                m.EnemyKills.TryGetValue(id, out had);
                m.EnemyKills[id] = had + r.KillsByType[t];
            }

            m.LastJob = r.JobId;
            m.LastZone = r.Zone;
            sum.NewUnlocks.AddRange(Unlocks.Evaluate(m));
            return sum;
        }

        /// <summary>저장 상태로 다음 판 설정을 만듦(각인·윤회·해금 재능 반영).</summary>
        public static RunConfig MakeConfig(MetaState m, string job, int zone, ulong seed)
        {
            return new RunConfig
            {
                Seed = seed,
                JobId = job,
                ZoneIndex = zone,
                MetaBonuses = Imprints.ToBonuses(m),
                UnlockedTalents = Unlocks.Talents(m),
            };
        }
    }
}
