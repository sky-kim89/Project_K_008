using System.Collections.Generic;
using Vessel.Core.Content;
using Vessel.Core.Sim;
using Vessel.Core.Skills;

namespace Vessel.Core.Meta
{
    /// <summary>스킬 하나의 판 결과(결과 화면 "가장 많이 피해를 준 스킬 3개").</summary>
    public struct SkillResult
    {
        public string Id, Name;
        public int Level;
        public Branch Branch;
        public float Damage;
    }

    /// <summary>
    /// 판 결과 (계획 M4, 기획서 12.3 S13): 승패, 생존 시간, 레벨, 처치, 스킬별 피해, 영혼·합성, 구역.
    /// 보스가 아직 없음(M6) → **승리 = 12:00 생존**으로 임시 처리, 보스 처치(BossKilled)도 승리와 같게 둠.
    /// </summary>
    public sealed class RunResult
    {
        public string JobId;
        public int Zone;
        public bool Victory;
        public bool BossKilled;
        public RunEndReason EndReason;
        public float SurvivalSeconds;
        public int Level, Kills, EliteKills, CloneKills, OrbsTaken;
        public float DamageDealt, DamageTaken;
        public readonly List<SkillResult> Skills = new List<SkillResult>();
        public readonly List<string> Souls = new List<string>();     // 담은 영혼 id(재흡수 포함 순서대로)
        public readonly List<string> Fusions = new List<string>();   // 한 합성 id
        public readonly List<string> SeenStages = new List<string>(); // "fire_bolt:5B" — 이번 판에 본 단계(도감)
        public readonly int[] KillsByType = new int[Enemies.Count];

        public float Minutes { get { return SurvivalSeconds / 60f; } }

        public static RunResult From(RunState s)
        {
            var r = new RunResult();
            r.JobId = s.Job.Id;
            r.Zone = s.Config.ZoneIndex;
            r.EndReason = s.EndReason;
            r.Victory = s.EndReason == RunEndReason.TimeUp && s.TimeSeconds >= Balance.RunDurationSeconds - 1e-3f; // 임시: 12:00 생존
            r.BossKilled = r.Victory;                                                                          // 임시(M6에서 보스 처치로)
            r.SurvivalSeconds = s.TimeSeconds;
            r.Level = s.Level;
            r.Kills = s.Kills;
            r.EliteKills = s.EliteKills;
            r.CloneKills = s.CloneKills;
            r.OrbsTaken = s.OrbsTaken;
            r.DamageDealt = s.DamageDealt;
            r.DamageTaken = s.DamageTaken;
            for (int i = 0; i < s.Slots.Length; i++)
            {
                SkillRuntime rt = s.Slots[i];
                if (rt.IsEmpty) continue;
                r.Skills.Add(new SkillResult { Id = rt.Def.Id, Name = rt.Def.Name, Level = rt.Level, Branch = rt.Branch, Damage = rt.DamageDealt });
                AddStages(r, rt.Def.IsFusion ? rt.Def.FusedFrom : rt.Def, rt.Level, rt.Branch);
            }
            if (!s.Ultimate.IsEmpty)
                r.Skills.Add(new SkillResult { Id = s.Ultimate.Def.Id, Name = s.Ultimate.Def.Name, Level = 1, Damage = s.Ultimate.DamageDealt });
            r.Skills.Sort((a, b) => b.Damage.CompareTo(a.Damage));
            for (int i = 0; i < s.SoulsTaken.Count; i++) r.Souls.Add(s.SoulsTaken[i]);
            for (int i = 0; i < s.FusionsDone.Count; i++) r.Fusions.Add(s.FusionsDone[i].Id);
            for (int i = 0; i < r.KillsByType.Length && i < s.KillsByType.Length; i++) r.KillsByType[i] = s.KillsByType[i];
            return r;
        }

        /// <summary>마지막 단계까지 지나온 단계를 도감 키로: Lv.5 B면 1, 2, 3B, 4B, 5B.</summary>
        static void AddStages(RunResult r, SkillDef d, int level, Branch b)
        {
            for (int lv = 1; lv <= level; lv++)
                r.SeenStages.Add(StageKey(d.Id, lv, b));
        }

        public static string StageKey(string skillId, int level, Branch b)
        {
            return skillId + ":" + level + (level >= 3 ? (b == Branch.B ? "B" : "A") : "");
        }
    }
}
