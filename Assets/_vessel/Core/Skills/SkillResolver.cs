using Vessel.Core.Content;

namespace Vessel.Core.Skills
{
    /// <summary>
    /// 해석 순서(계획 2장): Stage(level, branch) → 복사 → 재능 수정치(M3에서 연결, 지금은 countBonus 자리만)
    /// → 상한(개수 12, 넘는 몫은 피해 +10%/개) → 결과.
    /// 레벨업 때만 부름(틱 경로 아님).
    /// </summary>
    public static class SkillResolver
    {
        public static SkillParams Resolve(SkillDef def, int level, Branch branch, int countBonus = 0)
        {
            SkillParams p = def.Stage(level, branch).Copy();
            if (countBonus != 0)
            {
                if (p.Emit == Emit.Orbit) p.OrbitCount += countBonus;
                else p.Count += countBonus;
            }
            int over = 0;
            if (p.Count > Balance.SkillCountCap) { over += p.Count - Balance.SkillCountCap; p.Count = Balance.SkillCountCap; }
            if (p.OrbitCount > Balance.SkillCountCap) { over += p.OrbitCount - Balance.SkillCountCap; p.OrbitCount = Balance.SkillCountCap; }
            if (over > 0) p.Damage *= 1f + Balance.SkillOverCapDamage * over;
            return p;
        }

        /// <summary>단계 배율 Lv.n = 1 + 0.15 × (n − 1) (기획서 4.3).</summary>
        public static float StageMultiplier(int level)
        {
            return 1f + Balance.SkillStageDamageStep * (level - 1);
        }
    }
}
