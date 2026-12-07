using System;
using UnityEngine;

namespace SoulMercenaries
{
    // Something a skill leaves on the ground (SoulActiveSkillData.Field). New kinds go at the end.
    // Spirit: a summoned spirit at its caller's side (소환사) — every SpiritInterval seconds it strikes the nearest foe in
    // reach (Radius), or, a healing spirit (Heal, no Damage), mends the most hurt ally in reach.
    public enum SoulFieldKind { None, Trap, Sanctuary, Aura, Hazard, Spirit }

    // The body when a skill goes off. Auto: from the skill (a bow skill shoots, a spell is cast, a blow swings).
    public enum SoulSkillAnim { Auto, Slash, Jab, Shot, Push, Cast, Heal, Roll }
    // The impact on the caster the moment a skill starts, before it lands (멀티샷: a flash, then the arrows fly).
    public enum SoulStartFx { None, Flash, Charge, Circle, Burst, Souls }
    // The impact where the skill lands (SoulSkillFx draws it). Auto: from what the skill does.
    public enum SoulFxLook { Auto, Slash, Spin, Nova, Blast, Pillar, Bolt, Beam, Arrow, Cone, Vortex, Sigil, Puff, Rain, Meteor, Shout, Ward, Heal, Drain, Leap, Tongue, Field, Throw, Shot, Thrust, Claw, Smash, Bite, Missile, Spikes, Thunder, Hex, Shield, Fury, Gust, Enchant, Summon, Shadow, Focus, Taunt, Flurry, Storm, Wave, Whirl, Grasp, Fissure, Quake, Net, Parry, Tornado, Flash, Wisp, SpiritHand, Wraith, Hammer, Thorns, Uppercut, Lance, Plunge, Siphon, SoulGuard, Chains, SoulRip, SoulStorm }

    [CreateAssetMenu(menuName = "Soul Mercenaries/Active Skill")]
    public sealed class SoulActiveSkillData : ScriptableObject
    {
        public string SkillName;
        [TextArea(2, 4)] public string Description;
        [Min(0f)] public float Cooldown = 15f;
        public string SoulId;
        public SoulTrigger Trigger = SoulTrigger.InRange;
        [Header("Skill")]
        [Tooltip("Skill grade (등급) 1–5.")]
        [Range(1, 5)] public int Grade = 1;
        [Tooltip("필살기 (user 2026-12-04): the job's one ultimate. Learned only by a level-up pick from Lv.21 (the first level past Lv.20), offered on every pick until taken; never from books or training.")]
        public bool Ultimate;
        [Tooltip("필요 재능: only a mercenary with this talent (at TalentTier or higher) can use it. Empty: anyone.")]
        public SoulTalentData RequiredTalent;
        [Range(1, 5)] public int TalentTier = 1;
        [Tooltip("주력 무기: weapon tags, one of them in the main hand (sword, bow …). Empty: any weapon.")]
        public string[] Weapons = Array.Empty<string>();
        [Tooltip("일반 공격: used whenever nothing better is ready, no cooldown of its own.")]
        public bool Basic;
        [Tooltip("The action this skill is (베기, 기도, 위협 …): the action engine runs it; the skill's own numbers below stay unused.")]
        public SoulPatternData Motion;
        [Header("Presentation")]
        public SoulSkillAnim Animation;
        [Tooltip("캐릭터 전체에 합성하는 표시용 트윈. 신규 스킬도 Auto로 기본 연출이 연결됩니다.")]
        public SoulCastTween CastTween = new SoulCastTween();
        public SoulStartFx StartFx;
        public SoulFxLook ImpactFx;
        public SoulResourceCost[] Costs = Array.Empty<SoulResourceCost>();
        public SoulDamageSchool DamageSchool;
        public SoulDamageKind DamageKind;
        public SoulValue Damage = new SoulValue();
        public SoulValue Heal = new SoulValue();
        [Tooltip("The heal also closes one wound (AllyHurt heals the ally, otherwise the caster).")]
        public bool HealsWounds;
        [Tooltip("AllyHurt: a shield on one ally (신성한 방패) that takes this much damage before its HP does, for Duration.")]
        public SoulValue Barrier = new SoulValue();
        [Tooltip("Spirit: the spirit's picture (Resources/SoulSpirits: fire, frost, wind, light) and how often it acts.")]
        public string SpiritLook;
        [Tooltip("Raised at the caster's side as allies (사령술사의 해골): monsters that follow it, fight what is near and crumble after Duration.")]
        public SoulMonsterData[] Minions = Array.Empty<SoulMonsterData>();
        public float SpiritInterval = 1.2f;
        [Tooltip("HealsWounds as a roll: this chance (0–1, from the caster's stats — 치유의 빛: 마력) closes the wounds. Empty: always.")]
        public SoulValue WoundChance = new SoulValue();
        public bool WoundRoll => WoundChance != null && (WoundChance.Flat > 0 || WoundChance.Terms != null && WoundChance.Terms.Length > 0);
        [Tooltip("Only a mercenary with this job can use it (e.g. 성직자 for healing). Empty = anyone.")]
        public string RequiredJob;
        [Tooltip("스킬의 원형 직업. 하급기는 타 직업도 책·수련으로 배우지만 레벨업은 원형 직업만 가능합니다.")]
        public string OriginJob;
        public string GradeName => Ultimate ? "필살기" : Grade <= 1 ? "하급" : Grade == 2 ? "중급" : "고급";
        [Tooltip("AllySupport: SelfBuffs and Imbue go to every ally within Radius (the caster included) for Duration.")]
        public SoulStatusApply Imbue = new SoulStatusApply();
        [Tooltip("AllyFallen: share of max HP the revived ally comes back with.")]
        [Range(0, 1)] public float ReviveRatio;
        [Header("Library")]
        [Tooltip("Skill book tier: 1 anywhere, 2 from floor 3, 3 (the highest skills) only from bosses on floor 7 and deeper.")]
        [Range(1, 3)] public int BookTier = 1;
        [Header("Level")]
        [Tooltip("마스터 레벨 (1–5). 0: by what it has to raise — nothing 1, one kind of effect 3, more 5 (SoulSkillLevels).")]
        [Range(0, 5)] public int MasterLevel;
        public int MaxLevel => SoulSkillLevels.Master(this);
        public SoulValue Chance = new SoulValue();
        public SoulValue Radius = new SoulValue();
        public SoulValue Duration = new SoulValue();
        [Min(0)] public float Knockback;
        [Tooltip("넘어뜨리기: chance (0–1) that a hit puts the target on the ground (a heavy blow, a shockwave). 다운 저항 lowers it; bosses, big monsters and dwarves never fall.")]
        [Range(0, 1)] public float KnockDown;
        [Tooltip("Seconds on the ground (0: SoulCombat.DefaultKnockDownTime).")]
        [Min(0)] public float KnockDownTime;
        [Tooltip("0 = the motion's range (or 2.5 without one).")]
        [Min(0)] public float Range;
        [Tooltip("타격 직전에 대상 쪽으로 실제 전진하는 최대 거리. 벽과 살아 있는 유닛 앞에서 멈추고 도착 위치에 남습니다.")]
        [Min(0)] public float Advance;
        [Tooltip("0: 기존 공격. 양수: 이 속도로 직진하며 벽이나 처음 닿은 적에서 멈추는 단일 투사체.")]
        [Min(0)] public float ProjectileSpeed;
        [Min(.01f)] public float ProjectileRadius = .12f;
        [Tooltip("Seconds the caster is busy (before action speed). 0 = the motion's action time, or 1.")]
        [Min(0)] public float CastTime;
        public SoulStatusApply Status = new SoulStatusApply();
        public Sprite Icon;
        [Tooltip("Buffs on the caster for Duration seconds (e.g. taunt: threat and armor).")]
        public SoulBuffEffect[] SelfBuffs = Array.Empty<SoulBuffEffect>();
        [Tooltip("While its self buff lasts, a connected enemy hit applies this status to its attacker.")]
        public SoulStatusApply RetaliationStatus = new SoulStatusApply();
        [Header("Technique")]
        [Tooltip("기술: paid with MP but not magic — no spell power, no weapon focus (일섬, 천검 …).")]
        public bool Technique;
        [Tooltip("Only on a target at this share of its HP or less (처형). 0: any.")]
        [Range(0, 1)] public float ExecuteBelow;
        [Tooltip("Spends every MP left: the damage grows by the MP spent over the listed cost (비전 폭발).")]
        public bool DrainMana;
        [Header("Special")]
        [Tooltip("Hits everyone on the line from the caster through the target, up to Range (관통 사격).")]
        public bool Line;
        [Tooltip("After the target the hit jumps to this many more foes nearby, a quarter weaker each time (연쇄 번개).")]
        [Min(0)] public int Chain;
        [Tooltip("Left on the ground for Duration within Radius: a trap (springs on the first foe), a sanctuary (heals allies every second) or an aura that follows the caster (hits foes every second).")]
        public SoulFieldKind Field;
        [Tooltip("AllySupport: while the buff lasts, this share of each ally's damage taken goes to the caster instead (대신 맞기).")]
        [Range(0, 1)] public float GuardShare;
        [Tooltip("AllyHurt: lifts every status from the most afflicted ally instead of healing the most hurt (정화).")]
        public bool Cleanse;
        [Tooltip("Costs this share of the caster's current HP (희생); never on the caster.")]
        [Range(0, 1)] public float HpCost;
        [Tooltip("While retreating, once a floor: the party steps out next to the way out (지름길).")]
        public bool Shortcut;
        [Tooltip("A mercenary uses it at once, with no warning circle. A monster always winds up (예고) whatever this says.")]
        public bool Instant;
        [Header("Monster-like (souls)")]
        [Tooltip("The burst or the field is centred on the target, not on the caster (화살비, 용암 웅덩이).")]
        public bool AtTarget;
        [Tooltip("Width of a Line (0: 0.5). A wide one is a breath (용의 숨결).")]
        [Min(0)] public float Width;
        [Tooltip("Pulls each foe hit this far toward the centre (혀 휘감기, 소용돌이).")]
        [Min(0)] public float Pull;
        [Tooltip("The caster heals this share of the damage it deals (체액 흡수, 생명 흡수).")]
        [Range(0, 2)] public float Drain;
        [Tooltip("Takes this share of each foe's MP and stamina for the caster (영혼 착취).")]
        [Range(0, 1)] public float Sap;
        [Tooltip("Gold the party gets for each blow that lands (소매치기).")]
        [Min(0)] public int Steal;
        [Tooltip("Strips every buff from each foe hit (공허).")]
        public bool Dispel;
        [Tooltip("A leap lands behind the target instead of before it (그림자 습격).")]
        public bool Behind;
        [Tooltip("After the skill the caster steps this far away from the target (박쥐 변신).")]
        [Min(0)] public float Retreat;
        [Tooltip("A second status on the same blow (삼키기: stun and poison).")]
        public SoulStatusApply Extra = new SoulStatusApply();
        [Header("Area")]
        [Tooltip("A burst around the caster: every foe within Radius is hit (damage, status, knockback) — 칼날 폭풍, 포효 …")]
        public bool Burst;
        [Tooltip("AllyFallen: every fallen ally within Range comes back, and every living one there is healed by Heal.")]
        public bool Mass;
        [Tooltip("Once a floor, whatever the cooldown (기적).")]
        public bool OncePerFloor;
        [Header("Leap")]
        [Tooltip("Jump next to the target first. The damage (area = Radius) only happens when BodyWeight >= WeightThreshold.")]
        public bool LeapToTarget;
        [Min(0)] public float WeightThreshold;
        [Tooltip("A leap that goes up first (용기사): the caster is in the air this many seconds — nothing reaches it — and lands on the target.")]
        [Min(0)] public float AirTime;
        [Header("Shared, sanctity")]
        [Tooltip("Other jobs that may use this 직업 전용 skill too (성직자의 신성한 방패 → 성기사).")]
        public string[] SharedJobs = Array.Empty<string>();
        [Tooltip("AllyHurt: the ally it goes on takes no harm at all for this many seconds (신의 가호).")]
        [Min(0)] public float Untouchable;

        // A skill that does something: a blow or a heal (flat or from a stat), a status, an enchant, a revival, buffs
        // (fixed or scaled — 전장의 집중 is a flat +10%), or one of the special effects (a field, a pull, a theft,
        // a cleansing, the way out …). Only one that does none of it is a mistake in the data.
        static bool Has(SoulValue value) => value != null && (value.Flat != 0 || (value.Terms != null && value.Terms.Length > 0));
        public bool HasEffect()
            => Motion != null || Basic || Has(Damage) || Has(Heal) || Has(Barrier) || ReviveRatio > 0
               || (Status != null && Status.Kind != SoulStatus.None) || (Extra != null && Extra.Kind != SoulStatus.None) || (Imbue != null && Imbue.Kind != SoulStatus.None)
               || (SelfBuffs != null && SelfBuffs.Length > 0)
               || (Minions != null && Minions.Length > 0)
               || Field != SoulFieldKind.None || Shortcut || Cleanse || GuardShare > 0 || Pull > 0 || Dispel || Sap > 0 || Steal > 0 || Retreat > 0 || Advance > 0 || LeapToTarget || Untouchable > 0;

        public bool NeedsWeapon(string tag) => Weapons == null || Weapons.Length == 0 || (!string.IsNullOrEmpty(tag) && Array.IndexOf(Weapons, tag) >= 0);
        // 공통 스킬: anyone with the talent may learn it; 직업 전용: only RequiredJob.
        public bool JobOnly => !string.IsNullOrEmpty(RequiredJob);
        // Who may use it: anyone (공통), its job, or a job it is shared with (SharedJobs).
        public bool AllowsJob(string job) => !JobOnly || RequiredJob == job || (SharedJobs != null && Array.IndexOf(SharedJobs, job) >= 0);
        public string JobNames => SharedJobs != null && SharedJobs.Length > 0 ? RequiredJob + "·" + string.Join("·", SharedJobs) : RequiredJob;

        void OnValidate()
        {
            if (!HasEffect()) Debug.LogError($"Active skill {name} does nothing: give it a blow, a heal, a status, a buff or a special effect.", this);
        }
    }
}
