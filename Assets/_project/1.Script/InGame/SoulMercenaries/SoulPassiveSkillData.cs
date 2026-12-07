using System;
using UnityEngine;

namespace SoulMercenaries
{
    [CreateAssetMenu(menuName = "Soul Mercenaries/Passive Skill")]
    public sealed class SoulPassiveSkillData : ScriptableObject
    {
        public string SkillName;
        [TextArea(2, 4)] public string Description;
        public Sprite Icon;
        public string SoulId;
        public SoulTrigger SoulEvent = SoulTrigger.Always;
        [Min(1)] public int Every = 1;
        public SoulStatBonus[] AlwaysBonuses = Array.Empty<SoulStatBonus>();
        public SoulValue Damage = new SoulValue();
        public SoulValue Heal = new SoulValue();
        [Tooltip("Stamina restored when the passive fires (e.g. on a kill).")]
        [Min(0)] public float Stamina;
        public SoulMapTrait MapTraits;
        [Header("Control")]
        [Tooltip("Share of a stun / freeze / fear / petrify's time that holds on its owner (1: all of it).")]
        [Range(0, 1)] public float ControlTaken = 1;
        [Tooltip("Statuses that never take hold on its owner.")]
        public SoulStatus[] Immune = Array.Empty<SoulStatus>();
        [Tooltip("넘어지지 않음: no blow, shockwave or exhaustion puts its owner on the ground.")]
        public bool Unshaken;
        [Header("Skill")]
        [Tooltip("Skill grade (등급) 1–5.")]
        [Range(1, 5)] public int Grade = 1;
        [Tooltip("필요 재능: it works only with this talent (at TalentTier or higher). Empty: anyone.")]
        public SoulTalentData RequiredTalent;
        [Range(1, 5)] public int TalentTier = 1;
        [Tooltip("Only this job can learn it (empty: a common skill).")]
        public string RequiredJob;
        [Tooltip("스킬의 원형 직업. 타 직업의 하급기는 레벨업 후보에 나오지 않습니다.")]
        public string OriginJob;
        public string GradeName => Grade <= 1 ? "하급" : Grade == 2 ? "중급" : "고급";
        [Header("Level")]
        [Tooltip("마스터 레벨 (1–5). 0: by what it has to raise — nothing 1, one kind of effect 3, more 5 (SoulSkillLevels).")]
        [Range(0, 5)] public int MasterLevel;
        public int MaxLevel => SoulSkillLevels.Master(this);
        [Tooltip("Actions it adds to the way its owner fights (회피 반격, 치고 빠지기, 받아치기 …).")]
        public SoulPatternData[] Motions = Array.Empty<SoulPatternData>();
        [Tooltip("영구 성장: stacks this passive keeps piling up (SoulJobGrowth — 영혼 포식, 용혈); its stats come from them.")]
        public SoulGrowthKind Growth;
    }
}
