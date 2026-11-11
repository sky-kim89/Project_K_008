using System;
using UnityEngine;

namespace SoulMercenaries
{
    [CreateAssetMenu(menuName = "Soul Mercenaries/Monster")]
    public sealed class SoulMonsterData : ScriptableObject
    {
        public string Id;
        public SoulStatBonus[] Stats = Array.Empty<SoulStatBonus>();
        public SoulPatternData[] Patterns = Array.Empty<SoulPatternData>();
        public SoulActiveSkillData[] ActiveSkills = Array.Empty<SoulActiveSkillData>();
        public SoulPassiveSkillData[] Passives = Array.Empty<SoulPassiveSkillData>();
        public float Height = 1.7f, Weight = 75f;
        public int Experience = 8, Gold = 5;
        public SoulData DroppedSoul; // how often: SoulDungeonSession.BaseSoulChance
        [Tooltip("Dungeon guardian: the exit opens once every guardian is down.")]
        public bool Guardian;
        [Tooltip("Elite: stands alone or leads a horde; shown larger.")]
        public bool Elite;
        [Tooltip("회피 본능: only such a monster evades at all — dodge and roll patterns, disengaging steps, walking out of a warned area, and its evasion rating.")]
        public bool Evasive;
        [Tooltip("언데드: 퇴마 (HolyBane) hits it harder.")]
        public bool Undead;
        [Tooltip("Telegraphed patterns (red area, then the hit), used in this order, one after another.")]
        public SoulTelegraphData[] Telegraphs = Array.Empty<SoulTelegraphData>();
        [Header("Enrage (광폭화)")]
        [Tooltip("At half health the rotation becomes this one: a new pattern, a stronger form of an old one. Empty: never enrages.")]
        public SoulTelegraphData[] EnrageTelegraphs = Array.Empty<SoulTelegraphData>();
        [Tooltip("Enraged for good: each stat grows by this share of its total (.25 = +25%).")]
        public SoulStatBonus[] EnrageBuff = Array.Empty<SoulStatBonus>();
        public bool CanEnrage => EnrageTelegraphs != null && EnrageTelegraphs.Length > 0;
        [Header("Shedding")]
        [Tooltip("Struck hard enough, a piece breaks off its body and rises as one of these (the tomb giant's bones become skeletons). Empty: never.")]
        public SoulMonsterData[] ShedMinions = Array.Empty<SoulMonsterData>();
        [Tooltip("Share of its max HP lost for each piece it sheds.")]
        [Range(0, 1)] public float ShedEvery = .12f;
        [Tooltip("Only for its look: the skill whose effect shows the piece flying off (SoulBossEffects).")]
        public SoulActiveSkillData ShedFx;
        public string DisplayName;
        public string Name => string.IsNullOrEmpty(DisplayName) ? Id : DisplayName;

        [Header("Look")]
        public SoulBossVisualData BossVisual;
        [Tooltip("Use a complete monster sprite library (EnemyMonsterCatalog) instead of CharacterBuilder parts.")]
        public bool UseMonsterSprite = true;
        public EnemyRace MonsterRace = EnemyRace.Hog;
        public UnitAppearanceData Appearance = new UnitAppearanceData();
        public Color Tint = Color.white;
        [Tooltip("Baked idle frame (a CharacterBuilder monster), for its picture where none is on screen — a soul's card.")]
        public Sprite Portrait;
    }
}
