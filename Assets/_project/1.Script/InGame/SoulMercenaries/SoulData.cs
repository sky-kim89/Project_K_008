using System;
using UnityEngine;

namespace SoulMercenaries
{
    [CreateAssetMenu(menuName = "Soul Mercenaries/Soul")]
    public sealed class SoulData : ScriptableObject
    {
        public string Id;
        public string OriginMonster;
        public SoulMonsterData Source;
        public int Grade = 1;
        public SoulStatBonus[] CharacteristicStats = Array.Empty<SoulStatBonus>();
        public SoulActiveSkillData[] ActiveSkills = Array.Empty<SoulActiveSkillData>();
        public SoulPassiveSkillData[] Passives = Array.Empty<SoulPassiveSkillData>();
        [Tooltip("Talents it carries while absorbed.")]
        public SoulTalentGrant[] Talents = Array.Empty<SoulTalentGrant>();
        public SoulAppearancePatch Appearance;
        public float HeightMultiplier = 1f, WeightMultiplier = 1f;
        [Tooltip("The soul's core skill. If the mercenary's race can never have the talent it needs, the whole soul cannot be absorbed (흡수 불가).")]
        public SoulActiveSkillData CoreSkill;
        // Absorbed again, the soul goes up a level (its skills and passives with it): SoulSkillLevels.
        public int MaxLevel => SoulSkillLevels.Master(this);

        void OnValidate()
        {
            if (CharacteristicStats == null || CharacteristicStats.Length == 0)
                Debug.LogError($"Soul {name} must provide at least one characteristic upper stat.", this);
        }
    }
}
