using UnityEngine;

namespace SoulMercenaries
{
    // Levels (Lv.1–5) of skills and passives. Each goes up to its own master level: what it has to raise decides —
    // nothing (a pure utility, an immunity) masters at Lv.1, one kind of effect at Lv.3, more at Lv.5; an asset's
    // MasterLevel overrides. A skill is raised by books and level-up picks; a soul's skills and passives by absorbing
    // the same soul again (its level, SoulMercenary.SoulLevel). Every level above 1 adds PerLevel to what it does
    // (an active: SoulSkillUsePolicy.PowerPerLevel on its power, a cost cut too; a passive: its bonuses, damage,
    // healing and stamina). No skill turns into another form any more (상위 스킬, 정제 are gone).
    public static class SoulSkillLevels
    {
        public const int Cap = 5;
        public const float PassivePerLevel = .2f; // a passive's level weighs as much as an active's

        static bool Has(SoulValue value) => value != null && (value.Flat > 0 || (value.Terms != null && value.Terms.Length > 0));
        static bool Has(SoulStatusApply status) => status != null && status.Kind != SoulStatus.None;
        static int ByKinds(int kinds) => kinds <= 0 ? 1 : kinds == 1 ? 3 : Cap;

        public static int Master(SoulActiveSkillData skill)
        {
            if (skill == null) return 1;
            if (skill.MasterLevel > 0) return Mathf.Clamp(skill.MasterLevel, 1, Cap);
            int kinds = 0;
            if (Has(skill.Damage)) kinds++;
            if (Has(skill.Heal) || skill.ReviveRatio > 0) kinds++;
            if (skill.SelfBuffs != null && skill.SelfBuffs.Length > 0) kinds++;
            if (Has(skill.Status) || Has(skill.Extra) || Has(skill.Imbue)) kinds++;
            if (Has(skill.Barrier)) kinds++;
            if (skill.Minions != null && skill.Minions.Length > 0) kinds++; // raised skeletons grow with its power (해골 소환)
            if (skill.Untouchable > 0) kinds++;                              // 신의 가호: its seconds grow too
            var motion = skill.Motion; // an action skill: what its action does
            if (motion != null)
            {
                if (Has(motion.Damage)) kinds++;
                if (motion.Heals || motion.ManaRatio > 0 || motion.StaminaRatio > 0) kinds++;
                if (motion.Buffs != null && motion.Buffs.Length > 0) kinds++;
                if (Has(motion.Status) || Has(motion.Imbue)) kinds++;
            }
            return ByKinds(kinds);
        }

        public static int Master(SoulPassiveSkillData passive)
        {
            if (passive == null) return 1;
            if (passive.MasterLevel > 0) return Mathf.Clamp(passive.MasterLevel, 1, Cap);
            int kinds = passive.AlwaysBonuses != null ? Mathf.Min(2, passive.AlwaysBonuses.Length) : 0;
            if (Has(passive.Damage)) kinds++;
            if (Has(passive.Heal)) kinds++;
            if (passive.Stamina > 0) kinds++;
            return ByKinds(kinds);
        }

        // A soul goes as high as the highest of what it brings (a soul of stats alone stays at Lv.1).
        public static int Master(SoulData soul)
        {
            if (soul == null) return 1;
            int master = 1;
            if (soul.ActiveSkills != null) foreach (var skill in soul.ActiveSkills) if (skill != null) master = Mathf.Max(master, skill.MaxLevel);
            if (soul.Passives != null) foreach (var passive in soul.Passives) if (passive != null) master = Mathf.Max(master, passive.MaxLevel);
            return master;
        }

        // How strong a passive is at its owner's level of it (1 at Lv.1).
        public static float PassiveScale(SoulCombatant owner, SoulPassiveSkillData passive)
            => 1 + PassivePerLevel * (owner.PassiveLevel(passive) - 1);
    }
}
