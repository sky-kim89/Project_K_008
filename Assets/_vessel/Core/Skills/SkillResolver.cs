using System.Collections.Generic;
using Vessel.Core.Content;
using Vessel.Core.Growth;
using Vessel.Core.Util;

namespace Vessel.Core.Skills
{
    /// <summary>
    /// 해석 순서(계획 2장): Stage(level, branch) → 복사 → 재능·패시브·영혼·각인 수정치 → 상한(개수 12, 넘는 몫은 피해 +10%/개) → 결과.
    /// 레벨업·재능·영혼·합성 때만 부름(틱 경로 아님). 바꾼 뒤엔 SkillRuntime.Version++ (궤도·상시 장판을 다시 깔게).
    /// </summary>
    public static class SkillResolver
    {
        public static SkillParams Resolve(SkillDef def, int level, Branch branch, int countBonus = 0)
        {
            SkillParams p = def.Stage(level, branch).Copy();
            AddCount(p, countBonus);
            Cap(p);
            return p;
        }

        /// <summary>수정치 목록을 얹어 해석. 목록에서 def에 걸리는 것만 합쳐 씀.</summary>
        public static SkillParams Resolve(SkillDef def, int level, Branch branch, IList<Modifier> mods)
        {
            SkillParams p = def.Stage(level, branch).Copy();
            if (mods != null && mods.Count > 0) Apply(p, def, mods);
            Cap(p);
            return p;
        }

        static void Apply(SkillParams p, SkillDef def, IList<Modifier> mods)
        {
            AddCount(p, MathX.RoundToInt(Modifier.SumFor(mods, ModStat.Count, def)));

            int pierce = MathX.RoundToInt(Modifier.SumFor(mods, ModStat.Pierce, def));
            if (pierce != 0 && p.Pierce >= 0) p.Pierce += pierce;

            p.Bounce += MathX.RoundToInt(Modifier.SumFor(mods, ModStat.Bounce, def));

            float size = Modifier.SumFor(mods, ModStat.Size, def);
            if (size != 0f) p.Size *= 1f + size;

            float area = Modifier.SumFor(mods, ModStat.Area, def);
            if (area != 0f)
            {
                float m = 1f + area;
                p.Radius *= m;
                p.LingerRadius *= m;
                p.PulseRadius *= m;
                p.ExpandTo *= m;
            }

            float dur = Modifier.SumFor(mods, ModStat.Duration, def);
            if (dur != 0f)
            {
                float m = 1f + dur;
                p.LingerSeconds *= m;
                p.CrackSeconds *= m;
                if (p.Emit == Emit.DensestArea || p.Emit == Emit.FollowArea) p.Duration *= m; // 분신·회전의 Duration은 이동 시간이라 안 건드림
            }

            float cd = Modifier.SumFor(mods, ModStat.Cooldown, def);
            if (cd != 0f) p.Cooldown *= MathX.Max(Balance.MinCooldownShare, 1f - cd);

            float dmg = Modifier.SumFor(mods, ModStat.Damage, def);
            if (dmg != 0f) p.Damage *= 1f + dmg;

            float range = Modifier.SumFor(mods, ModStat.Range, def);
            if (range != 0f) p.Range *= 1f + range;

            float knock = Modifier.SumFor(mods, ModStat.Knockback, def);
            if (knock != 0f) p.Knockback *= 1f + knock;

            p.Aftershocks += MathX.RoundToInt(Modifier.SumFor(mods, ModStat.Aftershock, def));
            p.EchoChance += Modifier.SumFor(mods, ModStat.Echo, def);

            int clones = MathX.RoundToInt(Modifier.SumFor(mods, ModStat.CloneCount, def));
            if (clones != 0)
            {
                if (p.Emit == Emit.CloneDash) p.Count += clones;
                else if (p.Emit == Emit.CloneLeap) p.ExtraClonesOnLast += clones;
            }
        }

        static void AddCount(SkillParams p, int countBonus)
        {
            if (countBonus == 0) return;
            if (p.Emit == Emit.Orbit) p.OrbitCount += countBonus;
            else p.Count += countBonus;
        }

        static void Cap(SkillParams p)
        {
            int over = 0;
            if (p.Count > Balance.SkillCountCap) { over += p.Count - Balance.SkillCountCap; p.Count = Balance.SkillCountCap; }
            if (p.OrbitCount > Balance.SkillCountCap) { over += p.OrbitCount - Balance.SkillCountCap; p.OrbitCount = Balance.SkillCountCap; }
            if (over > 0) p.Damage *= 1f + Balance.SkillOverCapDamage * over;
        }

        /// <summary>단계 배율 Lv.n = 1 + 0.15 × (n − 1) (기획서 4.3).</summary>
        public static float StageMultiplier(int level)
        {
            return 1f + Balance.SkillStageDamageStep * (level - 1);
        }
    }
}
