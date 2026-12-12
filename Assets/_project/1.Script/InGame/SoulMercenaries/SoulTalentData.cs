using System;
using UnityEngine;

namespace SoulMercenaries
{
    // Weapon: 검술, 궁술 … (the weapons it masters) · Magic: 원소 마법, 신성 마법 … · Body: 곡예, 방패술 … ·
    // Race / Job: what a race or a job is born with (적응력, 탐색술) — given, never offered as a new talent ·
    // Special: carried by something (an item, a soul) for as long as it is worn or held, never learned ·
    // Career: 경력 재능 — a hire may come with one (SoulCareer); never found otherwise, raised by level-ups like any other.
    public enum SoulTalentKind { Weapon, Magic, Body, Race, Job, Special, Career }

    // What a modifier changes on a skill. Shares (.2 = +20%) except Range (cells, added).
    //  Damage — the damage it deals · CastSpeed — shorter action / cast time ·
    //  Cooldown / Cost — shorter, cheaper · Range — reach in cells · Area — radius of bursts, fields and spell
    //  circles · Duration — fields, buffs, enchants, statuses it lays · Knockback · StatusChance — chance of its statuses ·
    //  Support — its heals, barriers, revives and buffs (치유·강화 효과).
    public enum SoulSkillStat { Damage, CastSpeed, Cooldown, Cost, Range, Area, Duration, Knockback, StatusChance, Support }

    // Which skills a modifier works on.
    //  Talent — the skills that need the talent carrying it (검술 → 검 스킬) · All — every skill ·
    //  Weapon — skills done with that weapon (Weapon tag) · Kind — skills of that damage kind ·
    //  School — physical or magic · Magic — skills paid with MP (spells) · Basic — 일반 공격 · Skill — one skill.
    public enum SoulSkillScope { Talent, All, Weapon, Kind, School, Magic, Basic, Skill }

    [Serializable]
    public sealed class SoulSkillModifier
    {
        public SoulSkillStat Stat;
        public float Value;
        public SoulSkillScope Scope;
        [Tooltip("Scope Weapon: the weapon tag (sword, bow …).")]
        public string Weapon;
        [Tooltip("Scope Kind.")]
        public SoulDamageKind Kind;
        [Tooltip("Scope School.")]
        public SoulDamageSchool School;
        [Tooltip("Scope Skill.")]
        public SoulActiveSkillData Skill;

        public SoulSkillModifier() { }
        public SoulSkillModifier(SoulSkillStat stat, float value, SoulSkillScope scope = SoulSkillScope.Talent) { Stat = stat; Value = value; Scope = scope; }

        // owner: the talent carrying it (Scope Talent).
        public bool Applies(SoulTalentData owner, SoulActiveSkillData skill)
        {
            if (skill == null) return false;
            switch (Scope)
            {
                case SoulSkillScope.Talent: return owner != null && skill.RequiredTalent == owner;
                case SoulSkillScope.All: return true;
                case SoulSkillScope.Weapon:
                    return !string.IsNullOrEmpty(Weapon) && (Array.IndexOf(skill.Weapons ?? Array.Empty<string>(), Weapon) >= 0
                        || (skill.RequiredTalent != null && Array.IndexOf(skill.RequiredTalent.WeaponTags ?? Array.Empty<string>(), Weapon) >= 0));
                case SoulSkillScope.Kind: return KindOf(skill) == Kind;
                case SoulSkillScope.School: return SchoolOf(skill) == School;
                case SoulSkillScope.Magic: return SoulSkillUsePolicy.Magical(skill);
                case SoulSkillScope.Basic: return skill.Basic;
                case SoulSkillScope.Skill: return Skill == skill;
            }
            return false;
        }

        // An action skill (베기) is what its action does.
        static SoulDamageKind KindOf(SoulActiveSkillData skill) => skill.Motion != null ? skill.Motion.DamageKind : skill.DamageKind;
        static SoulDamageSchool SchoolOf(SoulActiveSkillData skill) => skill.Motion != null ? skill.Motion.DamageSchool : skill.DamageSchool;
    }

    // One step of a talent. What a tier gives adds to the tiers below it (tier 3 = tiers 1 + 2 + 3).
    [Serializable]
    public sealed class SoulTalentTier
    {
        [Tooltip("Always on while the talent is at this tier or higher.")]
        public SoulStatBonus[] Bonuses = Array.Empty<SoulStatBonus>();
        [Tooltip("What it does to skills: 검 스킬 피해 +20%, 시전 속도, 재사용 대기, 사거리, 범위 …")]
        public SoulSkillModifier[] Modifiers = Array.Empty<SoulSkillModifier>();
        [Tooltip("System actions the body learns (방패 막기, 회피, 구르기, 거리 유지 …) — no skills, the way it fights.")]
        public SoulPatternData[] Motions = Array.Empty<SoulPatternData>();
        [Tooltip("Skills that come with the tier (the talent's basic attack at tier 1).")]
        public SoulActiveSkillData[] Skills = Array.Empty<SoulActiveSkillData>();
        [Tooltip("Passive effects the talent carries (a race's instinct, a pathfinder's eye) — part of the talent, not skills.")]
        public SoulPassiveSkillData[] Effects = Array.Empty<SoulPassiveSkillData>();
    }

    // A talent (재능): what a mercenary is able to do. A skill that needs a talent is usable only with it (활쏘기 → 궁술).
    // Talents are learned and raised by levelling alone; race and job give their own at the start, and an item or a
    // soul can carry one (Special) for as long as it is worn.
    [CreateAssetMenu(menuName = "Soul Mercenaries/Talent")]
    public sealed class SoulTalentData : ScriptableObject
    {
        public string Id;
        public string TalentName;
        [TextArea(2, 4)] public string Description;
        public Sprite Icon;
        public SoulTalentKind Kind;
        [Tooltip("The weapons it masters: its motions only work with one of them in hand. Empty: any.")]
        public string[] WeaponTags = Array.Empty<string>();
        [Tooltip("Only this race can have it (empty: any).")]
        public string RaceOnly;
        [Tooltip("Only this job can have it (empty: any).")]
        public string JobOnly;
        public SoulTalentTier[] Tiers = Array.Empty<SoulTalentTier>();

        public int MaxTier => Tiers != null ? Tiers.Length : 0;
        // Not every talent has steps: one with a single tier is simply had, and shows no tier.
        public bool Tiered => MaxTier > 1;
        public string Name => string.IsNullOrEmpty(TalentName) ? Id : TalentName;
        // Race, job and special talents are given, not found: a level-up only raises race and job ones.
        public bool Innate => Kind == SoulTalentKind.Race || Kind == SoulTalentKind.Job || Kind == SoulTalentKind.Special || Kind == SoulTalentKind.Career;

        public bool Allows(string weaponTag)
        {
            if (WeaponTags == null || WeaponTags.Length == 0) return true;
            return !string.IsNullOrEmpty(weaponTag) && Array.IndexOf(WeaponTags, weaponTag) >= 0;
        }

        // What tiers 1..tier do to this skill, all together (added to `boost`).
        public void AddBoost(int tier, SoulActiveSkillData skill, ref SoulTalentBoost boost)
        {
            for (int i = 0; i < Mathf.Min(tier, MaxTier); i++)
            {
                var t = Tiers[i];
                if (t?.Modifiers == null) continue;
                foreach (var modifier in t.Modifiers)
                    if (modifier != null && modifier.Applies(this, skill)) boost.Add(modifier.Stat, modifier.Value);
            }
        }

        void OnValidate()
        {
            if (MaxTier == 0) Debug.LogError($"Talent {name} has no tier.", this);
        }
    }

    [Serializable]
    public struct SoulTalentGrant
    {
        public SoulTalentData Talent;
        [Range(1, 5)] public int Tier;
        public SoulTalentGrant(SoulTalentData talent, int tier = 1) { Talent = talent; Tier = tier; }
    }

    // What talents add to one skill: shares (Range in cells), 0 = nothing.
    public struct SoulTalentBoost
    {
        public float Damage, Speed, Cooldown, Cost, Range, Area, Duration, Knockback, StatusChance, Support;
        public static SoulTalentBoost None => default;
        public float DamageScale => Mathf.Max(0, 1 + Damage);
        public float SupportScale => Mathf.Max(0, 1 + Support);
        public float SpeedScale => Mathf.Max(.2f, 1 + Speed);
        public float CooldownScale => 1 - Mathf.Clamp(Cooldown, -1, .6f);
        public float CostScale => 1 - Mathf.Clamp(Cost, -1, .6f);
        public float AreaScale => Mathf.Max(.2f, 1 + Area);
        public float DurationScale => Mathf.Max(.2f, 1 + Duration);
        public float KnockbackScale => Mathf.Max(0, 1 + Knockback);
        public float StatusScale => Mathf.Max(0, 1 + StatusChance);

        public void Add(SoulSkillStat stat, float value)
        {
            switch (stat)
            {
                case SoulSkillStat.Damage: Damage += value; break;
                case SoulSkillStat.CastSpeed: Speed += value; break;
                case SoulSkillStat.Cooldown: Cooldown += value; break;
                case SoulSkillStat.Cost: Cost += value; break;
                case SoulSkillStat.Range: Range += value; break;
                case SoulSkillStat.Area: Area += value; break;
                case SoulSkillStat.Duration: Duration += value; break;
                case SoulSkillStat.Knockback: Knockback += value; break;
                case SoulSkillStat.StatusChance: StatusChance += value; break;
                case SoulSkillStat.Support: Support += value; break;
            }
        }
    }
}
