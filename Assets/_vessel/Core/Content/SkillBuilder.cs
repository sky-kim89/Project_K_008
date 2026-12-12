using System;
using Vessel.Core.Skills;

namespace Vessel.Core.Content
{
    /// <summary>
    /// 스킬 정의를 코드로 쓰는 도우미(틱 경로 아님 — 처음 한 번만 만듦).
    /// 단계는 "앞 단계 복사 → 바꿀 것만" 으로 쓰고, 피해 = Lv.1 피해 × 단계 배율(1 + 0.15(n−1)) × dmgScale,
    /// 색 단계 = Lv.1~2: 0, Lv.3~4: 1(밝은 핵), Lv.5: 2(완성) 을 자동으로 채운다(기획서 4.3·4.5).
    /// </summary>
    public static class SkillBuilder
    {
        public static SkillParams L1(Action<SkillParams> set)
        {
            var p = new SkillParams();
            set(p);
            p.ColorTier = 0;
            return p;
        }

        public static SkillParams Next(SkillParams l1, SkillParams from, int level, Action<SkillParams> change, float dmgScale = 1f)
        {
            var p = from.Copy();
            change(p);
            p.Damage = l1.Damage * SkillResolver.StageMultiplier(level) * dmgScale;
            p.ColorTier = level >= 5 ? 2 : (level >= 3 ? 1 : 0);
            return p;
        }

        public static SkillDef Def(string id, string name, string icon, string sfx, string job, bool basic, bool movement, string[] tags, string[] texts)
        {
            return new SkillDef
            {
                Id = id, Name = name, NameKey = "skill." + id, IconKey = icon, SfxKey = sfx, Job = job,
                IsBasic = basic, IsMovement = movement, Tags = tags, StageText = texts,
                StageTextKeys = new[] { "skill." + id + ".1", "skill." + id + ".2", "skill." + id + ".3a", "skill." + id + ".3b",
                                        "skill." + id + ".4a", "skill." + id + ".4b", "skill." + id + ".5a", "skill." + id + ".5b" },
            };
        }
    }
}
