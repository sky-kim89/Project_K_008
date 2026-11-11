using System;
using UnityEngine;

namespace SoulMercenaries
{
    public enum SoulAreaShape { Circle, Cone, Box, Ring }

    //  Self    — around the caster (radial): circle / box centered on it, cone from it
    //  Forward — in front of the caster, the way it faces when the cast starts
    //  Target  — circle on the target's spot at cast start; cone / box aimed from the caster at it
    public enum SoulAreaAnchor { Self, Forward, Target }

    // Auto: the shape comes from the pattern's range and damage kind (see SoulPatternData.Area).
    public enum SoulAreaSizing { Auto, Explicit }

    // 기여도: what raises a pattern's worth beyond the bodies its area would catch right now.
    //  Close  — each mercenary within reach of the boss's body (melee hugging it)
    //  Far    — each mercenary keeping its distance (ranged)
    //  Spread — the party scattered rather than bunched
    //  Downed — each mercenary on the ground its areas would catch, twice (a finishing blow)
    public enum SoulPatternFavor { None, Close, Far, Spread, Downed }

    // A telegraphed attack (boss / elite pattern): a red area shows for WindUp seconds, then everything
    // inside is hit. The area is fixed when the cast starts, so stepping out of it avoids the hit.
    [CreateAssetMenu(menuName = "Soul Mercenaries/Telegraph")]
    public sealed class SoulTelegraphData : ScriptableObject
    {
        public string Id;
        public string SkillName;
        [Tooltip("Optional authored full-body skill. Empty preserves the ordinary telegraph behaviour.")]
        public SoulBossActionData Action;
        public SoulAreaShape Shape;
        public SoulAreaAnchor Anchor;
        [Tooltip("Circle: radius. Cone / box: length.")]
        [Min(.1f)] public float Size = 3;
        [Tooltip("Cone: angle in degrees. Box: width.")]
        [Min(.1f)] public float Width = 2;
        [Tooltip("Seconds the red area shows before the hit.")]
        [Min(.1f)] public float WindUp = 1.2f;
        [Tooltip("After the hit: seconds before the next pattern may start (basic attacks in between).")]
        [Min(0)] public float Rest = 2;
        [Tooltip("The pattern starts once the target is this close.")]
        [Min(0)] public float TriggerRange = 4;
        [Header("Choice (기여도)")]
        [Tooltip("0: the boss goes through its list in order. Above 0 on its list's patterns: it picks the pattern and target worth most where the party stands now; this is the pattern's weight (the first of the list still opens).")]
        [Min(0)] public float Worth;
        [Tooltip("What raises its worth beyond the bodies its area would catch.")]
        public SoulPatternFavor Favor;
        [Tooltip("Above 0: used at the latest after this many other patterns (a signature, a guaranteed opening).")]
        [Min(0)] public int MaxGap;
        public SoulDamageSchool DamageSchool = SoulDamageSchool.Physical;
        public SoulDamageKind DamageKind = SoulDamageKind.Impact;
        public SoulValue Damage = new SoulValue();
        [Min(0)] public float Knockback;
        [Tooltip("넘어뜨리기: chance (0–1) that the hit puts the target on the ground. 다운 저항 lowers it.")]
        [Range(0, 1)] public float KnockDown;
        [Tooltip("Seconds on the ground (0: SoulCombat.DefaultKnockDownTime).")]
        [Min(0)] public float KnockDownTime;
        public SoulStatusApply Status = new SoulStatusApply();
        [Tooltip("A second status on the same hit (a bog: slowed and poisoned).")]
        public SoulStatusApply ExtraStatus = new SoulStatusApply();
        [Tooltip("Strikes on each body inside; with more than one each deals 60% (a barrage of small blows).")]
        [Min(1)] public int Hits = 1;
        [Tooltip("Circles only: this many areas at once — on the target, on the others of its party, then scattered around it.")]
        [Min(1)] public int Zones = 1;
        [Tooltip("On the hit: this many of these (empty: the floor's lone monsters) rise around the caster.")]
        public SoulMonsterData[] Summons = Array.Empty<SoulMonsterData>();
        [Min(0)] public int SummonCount;
    }
}
