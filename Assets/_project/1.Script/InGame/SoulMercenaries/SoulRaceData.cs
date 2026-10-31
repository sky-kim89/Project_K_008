using System;
using UnityEngine;

namespace SoulMercenaries
{
    [CreateAssetMenu(menuName = "Soul Mercenaries/Race")]
    public sealed class SoulRaceData : ScriptableObject
    {
        public string Id;
        public SoulStatBonus[] Bonuses = Array.Empty<SoulStatBonus>();
        [Tooltip("Born with: the race's own talent (적응력, 사냥꾼 본능 …) — its way of moving and defending, its instincts.")]
        public SoulTalentGrant[] Talents = Array.Empty<SoulTalentGrant>();
        [Tooltip("Talents this race can never have (드워프: 궁술).")]
        public SoulTalentData[] ForbiddenTalents = Array.Empty<SoulTalentData>();
        [Tooltip("Talents a level-up offers this race more often.")]
        public SoulTalentData[] FavoredTalents = Array.Empty<SoulTalentData>();
        [Tooltip("Level-up stat tendency: relative weight per upper stat (added to the mercenary's own weights).")]
        public SoulStatBonus[] GrowthWeights = Array.Empty<SoulStatBonus>();
        public float Height = 1.7f, Weight = 70f;
        public UnitAppearanceData Appearance = new UnitAppearanceData();
    }
}
