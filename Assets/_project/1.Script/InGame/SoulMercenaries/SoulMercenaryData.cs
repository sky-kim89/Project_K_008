using System;
using UnityEngine;

namespace SoulMercenaries
{
    [CreateAssetMenu(menuName = "Soul Mercenaries/Mercenary")]
    public sealed class SoulMercenaryData : ScriptableObject
    {
        public static bool IsMageJob(string job)
            => job == "마법사" || job == "화염마법사" || job == "빙결마법사" || job == "저주술사";
        public string Id, DisplayName;
        public SoulRaceData Race;
        public SoulStatBonus[] BaseStats = Array.Empty<SoulStatBonus>();
        public SoulEquipmentData[] StartingEquipment = Array.Empty<SoulEquipmentData>();
        public SoulAppearancePatch Look;
        [Tooltip("Job shown in the UI (검사, 수호자, 마법사, 길잡이 …).")]
        public string Job;
        public SoulRole Role;
        [Tooltip("Starting passive skills (learned: 몸에 익은 무기, 명상 …).")]
        public SoulPassiveSkillData[] Passives = Array.Empty<SoulPassiveSkillData>();
        [Tooltip("The job's talents at the start (검사: 검술 1). Job effects live here (길잡이: 탐색술).")]
        public SoulTalentGrant[] Talents = Array.Empty<SoulTalentGrant>();
        [Tooltip("Talents a level-up offers this job more often.")]
        public SoulTalentData[] FavoredTalents = Array.Empty<SoulTalentData>();
        [Tooltip("Job tendency for automatic level-up stats, on top of the race weights.")]
        public SoulStatBonus[] GrowthWeights = Array.Empty<SoulStatBonus>();
        [Tooltip("비성향: stats this job never grows in by level (whatever the race leans to).")]
        public StatType[] WeakGrowth = Array.Empty<StatType>();
        public SoulActiveSkillData[] ActiveSkills = Array.Empty<SoulActiveSkillData>();
    }
}
