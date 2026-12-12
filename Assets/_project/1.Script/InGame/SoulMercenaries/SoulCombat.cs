using System;
using System.Collections.Generic;
using UnityEngine;

namespace SoulMercenaries
{
    public struct SoulHit
    {
        public SoulDamageSchool School;
        public SoulDamageKind Kind;
        public float Raw, Pierce, Knockback;
        public float KnockDown, KnockDownTime; // 넘어뜨리기: chance and seconds on the ground (SoulCombat.KnockDown)
        public float ArmorIgnore; // share of the target's armor ignored (막고 찌르기)
        public float CritBonus;   // added to the attacker's 치명타 확률 for this blow (a blow into an opening: 교전)
        public bool Melee;
        public bool Unseen;       // the target did not react to it: no block (SoulDungeonSession.LandBlow)
        public SoulStatus Status, Extra;
        public float StatusChance, StatusDuration, StatusDps, ExtraChance, ExtraDuration, ExtraDps;
        public int StatusGrade, ExtraGrade;
        public string Source; // 전투 통계: the pattern or skill it came from

        // Status values are evaluated once from the attacker's stats when the hit is created. The first call
        // fills the pattern's own slot, the second the extra slot (a status coated on by 독 바르기).
        public void SetStatus(SoulStatusApply apply, UnitStat stats)
        {
            if (apply == null || apply.Kind == SoulStatus.None) return;
            SetStatus(apply.Kind, apply.Chance.Evaluate(stats), apply.Duration.Evaluate(stats), apply.DamagePerSecond.Evaluate(stats), apply.GradeFor(stats));
        }

        public void SetStatus(SoulStatus kind, float chance, float duration, float dps, int grade)
        {
            if (kind == SoulStatus.None) return;
            if (Status == SoulStatus.None) { Status = kind; StatusChance = chance; StatusDuration = duration; StatusDps = dps; StatusGrade = grade; }
            else { Extra = kind; ExtraChance = chance; ExtraDuration = duration; ExtraDps = dps; ExtraGrade = grade; }
        }

        // A spell's status (curse, burn): longer, harder and a grade higher with the caster's spell power.
        public void Empower(float power)
        {
            if (Status == SoulStatus.None || power <= 1) return;
            StatusDuration *= SoulSkillUsePolicy.DurationScale(power);
            StatusDps *= power;
            StatusGrade = Mathf.Min(3, StatusGrade + SoulSkillUsePolicy.GradeBonus(power));
        }
    }

    public struct SoulHitResult
    {
        public float Damage, Knockback, CounterDamage;
        public bool Dodged, Guarded, Killed, Countered, Evaded; // Evaded: a dodge pattern sidestepped in place
        public bool KnockedDown; // 넘어뜨리기: the blow put it on the ground
        public bool Critical; // 치명타: CritChance rolled, ×(CritMultiplier + CritDamage)
        public float RollDistance; // > 0: a roll pattern avoided the hit and the body rolls this far away
        public SoulStatus Applied;
        public string Source; // the hit's (전투 통계)
    }

    public sealed class SoulStatusState
    {
        public SoulStatus Kind;
        public float Remaining, DamagePerSecond;
        public int Stacks = 1;
        public int Grade = 1;
        public float Elapsed; // time under this status in one go (poison worsens the longer it lasts)
        public SoulCombatant By; // 전투 통계: who put it on (its ticks are theirs), with what
        public string Source;
    }

    // Both AI selection and execution use this policy. A pattern used by a skill is charged once.
    public static class SoulSkillUsePolicy
    {
        // Job, talent and weapon (healing is for priests, 활쏘기 needs 궁술 and a bow). Monsters carry only their own.
        public static string Blocked(SoulCombatant owner, SoulActiveSkillData skill)
        {
            if (owner is SoulMercenary hero) return hero.SkillBlock(skill);
            if (skill.JobOnly) return $"{skill.JobNames}만 사용";
            return null;
        }

        // The skill preview's forced cast (SoulSkillPreview): range does not stop a skill or a blow while it is set.
        public static bool AnyRange;

        public static bool CanUse(SoulCombatant owner, SoulActiveSkillData skill, SoulCombatant target)
        {
            if (owner == null || !owner.Alive || owner.Disabled || skill == null) return false;
            if (Blocked(owner, skill) != null) return false;
            if (owner.Grade(SoulStatus.Fear) >= 2) return false; // fear grade 2+: too shaken for any skill
            if (owner.Has(SoulStatus.Silence)) return false; // 봉인: no skill at all
            if (skill.Cleanse && skill.Trigger != SoulTrigger.AllyHurt && owner.Statuses.Count == 0) return false; // 탈피: only with something to shed
            if (skill.HpCost > 0 && owner.Hp <= 1) return false;
            if (owner.SkillCooldowns.TryGetValue(Id(skill), out float cooldown) && cooldown > 0) return false;
            if (skill.Trigger == SoulTrigger.LowHealth && owner.Hp > owner.Stats.Total(StatType.MaxHp) * .35f) return false;
            if ((skill.Trigger == SoulTrigger.InRange || skill.Trigger == SoulTrigger.Cast) && (target == null || !target.Alive || !AnyRange && Vector2.Distance(owner.Position, target.Position) > Range(owner, skill))) return false;
            if (NeedsTarget(skill) && (target == null || !target.Alive)) return false;
            if (skill.ExecuteBelow > 0 && (target == null || target.Hp > target.Stats.Total(StatType.MaxHp) * skill.ExecuteBelow)) return false; // 처형
            Costs(owner, skill, out float stamina, out float mana);
            return owner.Stamina >= stamina && owner.Mp >= mana;
        }

        static readonly System.Random echoRoll = new System.Random(11);

        public static bool TryCommit(SoulCombatant owner, SoulActiveSkillData skill, SoulCombatant target)
        {
            if (!CanUse(owner, skill, target)) return false;
            Costs(owner, skill, out float stamina, out float mana);
            // 메아리의 (special option): now and then a skill costs nothing
            float echo = owner.Stats.Total(StatType.FreeSkillChance);
            if (echo <= 0 || echoRoll.NextDouble() >= echo)
            {
                owner.Stamina -= stamina;
                owner.Mp -= mana;
            }
            // 주문 집중: an attack spell takes every stack gathered while it could not be cast
            if (Magical(skill) && skill.Damage != null && skill.Damage.Evaluate(owner.Stats.Combat) > 0)
            {
                owner.FocusPower = 1 + SoulDungeonSession.FocusPerStack * owner.Focus;
                owner.Focus = 0;
            }
            var boost = owner.Boost(skill);
            owner.SkillCooldowns[Id(skill)] = skill.Cooldown * (1 - Mathf.Clamp(owner.Stats.Total(StatType.SkillCooldownReduce), 0, .6f)) * boost.CooldownScale;
            if (skill.Cooldown > 0 && SoulCareer.QuickRecast(owner, echoRoll)) owner.SkillCooldowns[Id(skill)] = 0; // 전술가 마스터
            owner.Cooldown = ActionTime(skill) / (SoulCombat.ActionSpeed(owner) * boost.SpeedScale);
            if (skill.HpCost > 0) owner.Hp = Mathf.Max(1, owner.Hp * (1 - skill.HpCost)); // 희생, 악마의 계약: paid in blood
            return true;
        }

        public static float ActionTime(SoulActiveSkillData skill)
            => skill.CastTime > 0 ? skill.CastTime : skill.Motion != null ? skill.Motion.ActionTime : 1f;

        // Wounds, the skill's level and its talent make it cheaper or dearer.
        public static void Costs(SoulCombatant owner, SoulActiveSkillData skill, out float stamina, out float mana)
        {
            stamina = mana = 0;
            float scale = SoulCombat.WoundCostScale(owner) * CostScale(owner, skill) * owner.Boost(skill).CostScale;
            foreach (var cost in skill.Costs)
                if (cost.Resource == SoulResource.Stamina) stamina += cost.Amount * scale;
                else mana += cost.Amount * scale;
        }

        // Attack magic lands as a circle on the target (1.2 cells when the skill sets no radius).
        public const float DefaultSpellRadius = 1.2f;
        public static float SpellRadius(SoulCombatant owner, SoulActiveSkillData skill)
        {
            float radius = Radius(owner, skill);
            return radius > 0 ? radius : DefaultSpellRadius * owner.Boost(skill).AreaScale;
        }

        // The skill's radius, duration and push after its talents (범위 증가, 지속 증가 …).
        public static float Radius(SoulCombatant owner, SoulActiveSkillData skill)
            => skill.Radius != null ? skill.Radius.Evaluate(owner.Stats.Combat) * owner.Boost(skill).AreaScale : 0;
        public static float Duration(SoulCombatant owner, SoulActiveSkillData skill)
            => skill.Duration != null ? skill.Duration.Evaluate(owner.Stats.Combat) * owner.Boost(skill).DurationScale : 0;
        public static float Knockback(SoulCombatant owner, SoulActiveSkillData skill) => skill.Knockback * owner.Boost(skill).KnockbackScale;

        // The statuses a skill's blow carries, their chance and length after its talents.
        public static void SetStatuses(SoulCombatant owner, SoulActiveSkillData skill, ref SoulHit hit)
        {
            hit.SetStatus(skill.Status, owner.Stats.Combat);
            hit.SetStatus(skill.Extra, owner.Stats.Combat);
            var boost = owner.Boost(skill);
            hit.StatusChance *= boost.StatusScale; hit.ExtraChance *= boost.StatusScale;
            hit.StatusDuration *= boost.DurationScale; hit.ExtraDuration *= boost.DurationScale;
        }

        public static float Range(SoulCombatant owner, SoulActiveSkillData skill)
            => (skill.Range > 0 ? skill.Range : skill.Motion != null ? skill.Motion.Range : 2.5f) + owner.Boost(skill).Range;

        public static string Id(SoulActiveSkillData skill) => string.IsNullOrEmpty(skill.SoulId) ? skill.name : skill.SoulId;

        // Skill level (library): +20% effect and −10% cost a level above 1. Monsters stay at 1.
        // A spell (paid with MP) goes the other way (user 2026-11-19): its damage +35% a level, its MP +20% a level —
        // a high level is one heavy blow the MP runs short for, high 마력 (a deep, quick pool) is many lighter casts.
        // Its heals, barriers and blessings keep +20% a level. Its talent adds its own share on top (검술 5단계: 검 스킬 피해 +30% …).
        public const float PowerPerLevel = .2f, CostCutPerLevel = .1f, SpellPowerPerLevel = .35f, SpellCostPerLevel = .2f;
        public static int Level(SoulCombatant owner, SoulActiveSkillData skill) => owner is SoulMercenary hero ? hero.SkillLevel(skill) : 1;
        // What its level multiplies — the base and every stat factor of its numbers alike (Lv.2: ×120%, a spell's blow ×135%).
        public static float LevelScale(SoulCombatant owner, SoulActiveSkillData skill, bool support = false)
            => 1 + LevelStep(skill, support) * (Level(owner, skill) - 1);
        public static float LevelStep(SoulActiveSkillData skill, bool support = false) => !support && Magical(skill) ? SpellPowerPerLevel : PowerPerLevel;
        // Power: what it deals · SupportPower: its heals, barriers, revives and buffs (talent 치유·강화 효과, not 피해).
        public static float Power(SoulCombatant owner, SoulActiveSkillData skill) => BasePower(owner, skill, false) * owner.Boost(skill).DamageScale
            * (skill.LeapToTarget || skill.AirTime > 0 ? 1 + Mathf.Max(0, owner.Stats.Total(StatType.LeapDamage)) : 1); // 하늘의 지배자
        public static float SupportPower(SoulCombatant owner, SoulActiveSkillData skill) => BasePower(owner, skill, true) * owner.Boost(skill).SupportScale;
        static float BasePower(SoulCombatant owner, SoulActiveSkillData skill, bool support)
            => LevelScale(owner, skill, support) * (Magical(skill) ? SpellPower(owner) : 1)
               * (Magical(skill) && owner.FocusPower > 1 && skill.Damage != null && skill.Damage.Evaluate(owner.Stats.Combat) > 0 ? owner.FocusPower : 1)
               * (skill.DamageKind == SoulDamageKind.Fire || skill.DamageKind == SoulDamageKind.Burn ? 1 + Mathf.Max(0, owner.Stats.Total(StatType.FireFocus)) : 1);

        // ── magic ──
        // A skill paid with MP is magic: its damage, healing, buffs and statuses scale with the caster's spell power -
        // 1 + SpellPower (traits, passives, guild, gear — no longer 마력 itself: user 2026-11-19, 마력 already sits in every
        // spell's own numbers, so it counted twice) - times its focus: a staff, a wand or a holy symbol in hand is full power,
        // empty hands 80%, any other weapon (a bow, a sword...) half.
        public const float BareHandsFocus = .8f, OtherWeaponFocus = .5f;
        static readonly string[] FocusTags = { "staff", "wand", "holy" };

        public static bool Magical(SoulActiveSkillData skill)
        {
            if (skill == null || skill.Technique) return false; // a technique pays MP but is no spell
            foreach (var cost in skill.Costs) if (cost.Resource == SoulResource.Mana && cost.Amount > 0) return true;
            return false;
        }

        public static float Focus(SoulCombatant owner)
        {
            if (!(owner is SoulMercenary hero)) return 1f;
            var weapon = hero.Equipped(SoulEquipSlot.MainHand);
            float battle = Mathf.Max(0, owner.Stats.Total(StatType.BattleCaster)); // 검과 주문
            if (weapon == null) return Mathf.Min(1f, BareHandsFocus + battle);
            if (System.Array.IndexOf(FocusTags, weapon.Data.WeaponTag) >= 0) return 1f;
            // 마법사·성직자·소환사 (지팡이의 마력): StaffBound off with any other weapon; anyone else the old half
            float bound = Mathf.Clamp01(owner.Stats.Total(StatType.StaffBound));
            return Mathf.Min(1f, (bound > 0 ? 1 - bound : OtherWeaponFocus) + battle);
        }

        public static float SpellPower(SoulCombatant owner) => Mathf.Max(.1f, 1 + owner.Stats.Total(StatType.SpellPower)) * Focus(owner);

        // Durations grow half as fast as the power; a status gains a grade at x1.6 and another at x2.2.
        public static float DurationScale(float power) => 1 + .5f * (power - 1);
        public static int GradeBonus(float power) => power >= 2.2f ? 2 : power >= 1.6f ? 1 : 0;
        public static float CostScale(SoulCombatant owner, SoulActiveSkillData skill)
            => Magical(skill) ? 1 + SpellCostPerLevel * (Level(owner, skill) - 1) : 1 - CostCutPerLevel * (Level(owner, skill) - 1);

        public static bool NeedsTarget(SoulActiveSkillData skill)
            => skill.Advance > 0 || skill.Damage != null && (skill.Damage.Flat > 0 || skill.Damage.Terms.Length > 0);
    }

    public static class SoulCombat
    {
        public const float MinionStaminaDrain = .08f, MinionSlowChance = .35f;
        public const float MaxPatternCostReduce = .3f, MaxKnockbackResist = .9f, ControlImmunity = 2f, ChillSlow = .7f;
        public const int MaxBleedStacks = 5, MaxGrade = 3;
        // Poison eats a share of max HP each second by grade; the longer it lasts the more it takes away.
        public const float PoisonWeakenAfter = 4f, PoisonWitherAfter = 8f;
        public static float PoisonShare(int grade) => .005f + .005f * grade; // 1% / 1.5% / 2% of max HP a second
        // Bleed and burn: flat damage per second scaled by grade.
        public static float DotScale(int grade) => 1f + .3f * (grade - 1);
        public const string StatusBuffId = "status";

        public const int MaxRepeatStacks = 3;
        public const float LowHealth = .35f, MaxTotalCostReduce = .8f;

        public static void PatternCost(SoulCombatant actor, SoulPatternData pattern, out float stamina, out float mana)
        {
            float reduce = Mathf.Clamp(actor.Stats.Total(StatType.PatternCostReduce), 0, MaxPatternCostReduce);
            // 몸에 익은 무기: the same attack again, cheaper each time (up to 3 stacks)
            if (pattern.Category == SoulPatternCategory.Attack && pattern == actor.LastAttack)
                reduce += Mathf.Min(actor.AttackStreak, MaxRepeatStacks) * actor.Stats.Total(StatType.RepeatCostReduce);
            // 아드레날린: cheaper when close to falling
            if (actor.Hp < actor.Stats.Total(StatType.MaxHp) * LowHealth) reduce += actor.Stats.Total(StatType.LowHpCostReduce);
            float talent = actor.Boost(pattern).CostScale; // the skill's talent (궁술 → 활쏘기)
            stamina = (pattern.StaminaCost + MagicBreath(actor, pattern)) * (1 - Mathf.Clamp(reduce, 0, MaxTotalCostReduce)) * WoundCostScale(actor)
                * SoulItemRules.LoadCostScale(actor.Stats.Total(StatType.LoadRatio)) * FatigueCostScale(actor) * talent;
            mana = pattern.ManaCost * WoundCostScale(actor) * talent;
        }

        // A spell costs MP only. The magic-minded actions that are no spell — 마력 호흡, 주문 집중, 자연 교감, 기도:
        // magic-school support paid with stamina — take a mercenary twice their stamina, and drawing MP back in costs
        // more on top (마력 호흡: 10% MP → +12; 3 → 18). User 2026-11-14: so mages, priests and summoners mind it too.
        public const float MagicActionStamina = 2f, ManaDrawStamina = 120f;
        public static float MagicBreath(SoulCombatant actor, SoulPatternData pattern)
        {
            if (!(actor is SoulMercenary) || pattern == null || pattern.Category != SoulPatternCategory.Support
                || pattern.DamageSchool != SoulDamageSchool.Magic || pattern.ManaCost > 0) return 0;
            return pattern.StaminaCost * (MagicActionStamina - 1) + Mathf.Round(pattern.ManaRatio * ManaDrawStamina);
        }

        // Wounds: +15% stamina and MP per wound; from the fourth wound a pattern fails 7% a wound (4: 7%, 5: 14%).
        public const float WoundCostStep = .15f, WoundFailStep = .07f;
        public const int WoundFailFrom = 4;
        public static int Wounds(SoulCombatant unit) => unit is SoulMercenary hero ? hero.Wounds : 0;
        public static float WoundCostScale(SoulCombatant unit) => 1 + WoundCostStep * Wounds(unit);
        public static float WoundFailChance(SoulCombatant unit) => Mathf.Max(0, Wounds(unit) - (WoundFailFrom - 1)) * WoundFailStep;

        public static bool CanPay(SoulCombatant actor, SoulPatternData pattern)
        {
            PatternCost(actor, pattern, out float stamina, out float mana);
            return actor.Stamina >= stamina && actor.Mp >= mana;
        }

        // 무념 동작: a pattern now and then costs nothing (FreePatternChance). A fixed seed keeps runs repeatable.
        static readonly System.Random freeRoll = new System.Random(7);

        public static void Pay(SoulCombatant actor, SoulPatternData pattern)
        {
            float free = actor.Stats.Total(StatType.FreePatternChance);
            if (free > 0 && freeRoll.NextDouble() < Mathf.Clamp01(free)) return;
            PatternCost(actor, pattern, out float stamina, out float mana);
            actor.Stamina -= stamina;
            actor.Mp -= mana;
        }

        // How far an attack action reaches, a talent's range on top (궁술: 활 사거리 +1).
        public static float Reach(SoulCombatant actor, SoulPatternData pattern) => pattern.Range + actor.Boost(pattern).Range;

        public static float ActionSpeed(SoulCombatant actor)
            => Mathf.Clamp(actor.Stats.Total(StatType.ActionSpeed), .5f, 2f) * (actor.Has(SoulStatus.Chill) ? ChillSlow : 1f) * Tempo(actor);

        // 보스 템포 — 개발자가 정해서 출시하는 밸런스 값 (플레이어 설정 아님). 보스의 기본 공격·스킬·패턴(예고·공격·회복·
        // 패턴 사이 휴식)이 모두 이 배율로 진행된다: .9 = 느긋, 1.1 = 빠름. 이동 속도·상태이상 시간, 보스 아닌 쪽은 1.
        // 난이도마다 일부러 더 빠르다 (BossTempoFor: 보통 1 · 어려움 1.05 · 극한 1.1). BossTempo 는 그 위에 곱하는 기준값.
        // 출시 값은 여기 숫자를 고친다. 에디터에서는 치트 창(던전 탭) 슬라이더로 잠깐 바꿔 볼 수 있다 (저장 안 됨).
        public static float BossTempo = 1f;
        public const float MinBossTempo = .5f, MaxBossTempo = 1.5f;

        public static float BossTempoFor(SoulDifficulty difficulty)
            => difficulty == SoulDifficulty.Extreme ? 1.1f : difficulty == SoulDifficulty.Hard ? 1.05f : 1f;

        public static float Tempo(SoulCombatant actor)
            => actor is SoulMonster { Data: { Guardian: true } }
                ? Mathf.Clamp(BossTempo * BossTempoFor(SoulCampaign.Current?.Difficulty ?? SoulDifficulty.Normal), MinBossTempo, MaxBossTempo) : 1f;

        public static float MoveSpeed(SoulCombatant actor)
            => actor.Stats.Total(StatType.MoveSpeed) * (actor.Has(SoulStatus.Chill) ? ChillSlow : 1f);

        // Down: a mercenary with this many wounds, hit while its stamina is at this share or less, lies there a while —
        // unless its will holds it up (다운 저항: that share of the falls it stands through, the rest shorter by half of it).
        public const int DownWounds = 2;
        public const float DownStamina = .1f, DownDuration = 2.5f, MaxDownResist = .75f;
        public static float DownResist(SoulCombatant unit) => Mathf.Clamp(unit.Stats.Total(StatType.DownResist), 0, MaxDownResist);

        // 넘어뜨리기: a heavy blow or a shockwave puts the target on the ground (DownTime: no action, no dodge) — 다운 저항
        // lowers the chance and shortens the fall. A big body (보스, 거구) and a passive that keeps its feet (수호자의 의지,
        // 드워프의 강인한 육체) never fall, not even out of breath.
        public const float BigBodyWeight = 200f, DefaultKnockDownTime = 1.6f;
        public static bool Unshaken(SoulCombatant unit)
        {
            if (unit is SoulMonster monster && monster.Data.Weight >= BigBodyWeight) return true;
            foreach (var passive in unit.Passives()) if (passive != null && passive.Unshaken) return true;
            return false;
        }
        public static bool KnockDown(SoulCombatant target, float chance, float duration, System.Random random)
        {
            if (chance <= 0 || !target.Alive || target.Invulnerable || Unshaken(target)) return false;
            float steady = DownResist(target);
            if (random.NextDouble() >= chance * (1 - steady)) return false;
            target.DownTime = Mathf.Max(target.DownTime, (duration > 0 ? duration : DefaultKnockDownTime) * (1 - steady * .5f));
            return true;
        }

        public static void TickResources(SoulCombatant actor, float dt)
        {
            if (!actor.Alive) return;
            if (actor.DownTime > 0) actor.DownTime = Mathf.Max(0, actor.DownTime - dt);
            if (actor.Untouchable > 0) actor.Untouchable = Mathf.Max(0, actor.Untouchable - dt);
            actor.Cooldown = Mathf.Max(0, actor.Cooldown - dt);
            actor.MoveTime = Mathf.Max(0, actor.MoveTime - dt);
            if (!(actor is SoulMercenary torn) || torn.Regenerates)
            {
                float before = actor.Hp;
                actor.Hp = Mathf.Min(actor.Stats.Total(StatType.MaxHp), actor.Hp + actor.Stats.Total(StatType.HpRegen) * dt);
                CreditRegen(actor, actor.Hp - before);
            }
            else if (torn.Wounds >= SoulMercenary.BleedingWounds && actor.Hp > 1)
                actor.Hp = Mathf.Max(1, actor.Hp - actor.Stats.Total(StatType.MaxHp) * SoulMercenary.WoundBleed * dt);
            actor.Mp = Mathf.Min(actor.Stats.Total(StatType.MaxMp), actor.Mp + actor.Stats.Total(StatType.MpRegen) * actor.ManaRegenScale
                * (1 + Mathf.Max(0, actor.Stats.Total(StatType.ManaRegenRate))) * dt); // 명상: faster, always
            actor.Stamina = Mathf.Min(actor.Stats.Total(StatType.MaxStamina), actor.Stamina + actor.Stats.Total(StatType.StaminaRegen) * actor.StaminaRegenScale * dt);
            actor.TickTimedBuffs(dt);
            if (actor.SkillCooldowns.Count > 0)
            {
                cooldownKeys.Clear(); cooldownKeys.AddRange(actor.SkillCooldowns.Keys);
                foreach (string id in cooldownKeys) actor.SkillCooldowns[id] = Mathf.Max(0, actor.SkillCooldowns[id] - dt);
            }

            if (actor.ImbueRemaining > 0) actor.ImbueRemaining = Mathf.Max(0, actor.ImbueRemaining - dt);
            if (actor.FollowupRemaining > 0) actor.FollowupRemaining = Mathf.Max(0, actor.FollowupRemaining - dt);
            for (int i = actor.Statuses.Count - 1; i >= 0; i--)
            {
                var status = actor.Statuses[i];
                float dps = status.DamagePerSecond * status.Stacks;
                if (status.Kind == SoulStatus.Poison) dps += actor.Stats.Total(StatType.MaxHp) * PoisonShare(status.Grade);
                else if (IsDamageOverTime(status.Kind)) dps *= DotScale(status.Grade);
                dps *= 1 - DamageMath.ReductionRate(actor.Stats.Total(StatType.Armor)); // 방어력: every kind of damage
                if (dps > 0)
                {
                    SoulMeter.Hurt(status.By, actor, dps * dt, status.Source ?? StatusName(status.Kind));
                    if (actor is SoulMercenary wounded) wounded.TakeWoundDamage(dps * dt);
                    Defy(actor);
                }
                status.Elapsed += dt;
                status.Remaining -= dt;
                if (status.Remaining > 0) continue;
                actor.Statuses.RemoveAt(i);
                if (IsControl(status.Kind)) actor.StatusImmunity[status.Kind] = ControlImmunity;
            }
            if (actor.StatusImmunity.Count > 0)
            {
                immunityKeys.Clear(); immunityKeys.AddRange(actor.StatusImmunity.Keys);
                foreach (var kind in immunityKeys) actor.StatusImmunity[kind] = Mathf.Max(0, actor.StatusImmunity[kind] - dt);
            }
            RefreshStatusEffects(actor);
        }

        // TickResources runs for every unit every tick: the keys go through these instead of a new list each time.
        static readonly List<string> cooldownKeys = new List<string>();
        static readonly List<SoulStatus> immunityKeys = new List<SoulStatus>();

        // 전투 통계: what a timed buff's HP 재생 healed goes to whoever laid it (재생의 서약, 숲의 숨결, a scroll); the
        // unit's own regeneration is not counted.
        static void CreditRegen(SoulCombatant unit, float healed)
        {
            if (SoulMeter.Feed == null || healed <= 0 || unit.TimedBuffs.Count == 0) return;
            float total = unit.Stats.Total(StatType.HpRegen);
            if (total <= 0) return;
            foreach (var buff in unit.TimedBuffs)
            {
                if (buff.Source == null) continue;
                float regen = 0;
                foreach (var bonus in buff.Bonuses) if (bonus.Stat == StatType.HpRegen) regen += bonus.Value;
                if (regen > 0) SoulMeter.Record(SoulEventKind.Heal, buff.By ?? unit, unit, healed * Mathf.Min(1, regen / total), buff.Source);
            }
        }

        // ── status grades ────────────────────────────────────────

        static readonly StatType[] FearStats = { StatType.Attack, StatType.Armor, StatType.Accuracy, StatType.Evasion, StatType.MoveSpeed, StatType.ActionSpeed };

        // What a status does to the numbers at a grade, as shares of the current value (-.2 = 20% lower).
        public static List<(StatType stat, float share)> StatusShares(SoulStatus kind, int grade, float elapsed)
        {
            var shares = new List<(StatType, float)>();
            switch (kind)
            {
                case SoulStatus.Slow:
                    shares.Add((StatType.MoveSpeed, -(.05f + .1f * grade)));          // 15 / 25 / 35%
                    if (grade >= 3) shares.Add((StatType.ActionSpeed, -.1f));
                    break;
                case SoulStatus.Fear:
                    foreach (var stat in FearStats) shares.Add((stat, -.1f * grade)); // 10 / 20 / 30%, every stat
                    break;
                case SoulStatus.Confuse:
                    shares.Add((StatType.Accuracy, -(.05f + .05f * grade)));         // 10 / 15 / 20%
                    break;
                case SoulStatus.Weaken:
                    shares.Add((StatType.Attack, -(.05f + .05f * grade)));
                    shares.Add((StatType.Armor, -(.05f + .05f * grade)));
                    break;
                case SoulStatus.Poison:
                    if (elapsed >= PoisonWeakenAfter) { shares.Add((StatType.Attack, -(.05f + .05f * grade))); shares.Add((StatType.Armor, -(.05f + .05f * grade))); }
                    if (elapsed >= PoisonWitherAfter) { shares.Add((StatType.HpRegen, -1f)); shares.Add((StatType.StaminaRegen, -.5f)); }
                    break;
            }
            return shares;
        }

        // Confusion: chance per action to stumble instead of acting.
        public static float StumbleChance(int grade) => grade <= 0 ? 0 : .15f * grade;

        // Status stat changes live on one timed-buff layer ("status"), recomputed only when a status, its grade
        // or its poison stage changes — so they survive stat rebuilds like any timed buff.
        static readonly System.Text.StringBuilder signatureBuilder = new System.Text.StringBuilder();

        static bool Same(System.Text.StringBuilder built, string text)
        {
            if (text == null || built.Length != text.Length) return false;
            for (int i = 0; i < text.Length; i++) if (built[i] != text[i]) return false;
            return true;
        }

        public static void RefreshStatusEffects(SoulCombatant unit)
        {
            // nothing on it and nothing was: no work (most units, most ticks)
            if (unit.Statuses.Count == 0 && unit.StatusSignature == "") return;
            var key = signatureBuilder;
            key.Clear();
            foreach (var status in unit.Statuses)
            {
                key.Append((int)status.Kind).Append(':').Append(status.Grade);
                if (status.Kind == SoulStatus.Poison) key.Append(status.Elapsed >= PoisonWitherAfter ? 'w' : status.Elapsed >= PoisonWeakenAfter ? 'k' : '-');
                key.Append('|');
            }
            if (Same(key, unit.StatusSignature)) return; // (compared in place: no string a tick)
            string signature = key.ToString();
            unit.StatusSignature = signature;
            var totals = new Dictionary<StatType, float>();
            foreach (var status in unit.Statuses)
                foreach (var (stat, share) in StatusShares(status.Kind, status.Grade, status.Elapsed))
                    totals[stat] = (totals.TryGetValue(stat, out float sum) ? sum : 0) + share;
            var bonuses = new List<SoulStatBonus>();
            foreach (var entry in totals)
            {
                float current = unit.Stats.Combat.Get(entry.Key) - unit.Stats.Combat.GetLayer("timed:" + StatusBuffId, entry.Key);
                float value = current * Mathf.Max(-1f, entry.Value);
                if (value != 0) bonuses.Add(new SoulStatBonus { Stat = entry.Key, Value = value });
            }
            unit.AddTimedBuff(StatusBuffId, bonuses.ToArray(), bonuses.Count > 0 ? float.MaxValue : 0);
        }

        // Starts an attack: the cost and the action time are paid now, the hit lands when the telegraphed area
        // resolves (SoulDungeonSession). basicAttack: weapon fallback — scaled damage, no pierce/status/knockback.
        public static bool TryBeginAttack(SoulCombatant attacker, SoulCombatant target, SoulPatternData pattern, out SoulHit hit,
            float damageScale = 1f, bool basicAttack = false, bool free = false)
        {
            hit = default;
            if (!attacker.Alive || target == null || !target.Alive || attacker.Cooldown > 0 || attacker.Disabled) return false;
            if (pattern == null || pattern.Category != SoulPatternCategory.Attack) return false;
            if (!free && !CanPay(attacker, pattern)) return false;
            if (!SoulSkillUsePolicy.AnyRange && Vector2.Distance(attacker.Position, target.Position) > Reach(attacker, pattern) + target.Stats.Radius) return false;
            if (!free) Pay(attacker, pattern);
            if (pattern == attacker.LastAttack) attacker.AttackStreak++;
            else { attacker.LastAttack = pattern; attacker.AttackStreak = 1; }
            var boost = basicAttack ? SoulTalentBoost.None : attacker.Boost(pattern);
            attacker.Cooldown = pattern.ActionTime / (ActionSpeed(attacker) * boost.SpeedScale);
            hit = new SoulHit
            {
                School = pattern.DamageSchool,
                Kind = pattern.DamageKind,
                Raw = pattern.Damage.Evaluate(attacker.Stats.Combat) * damageScale * boost.DamageScale,
                Melee = pattern.Range < 2.5f,
                Pierce = basicAttack ? 0 : pattern.Pierce.Evaluate(attacker.Stats.Combat),
                Knockback = basicAttack ? 0 : pattern.Knockback * boost.KnockbackScale
            };
            if (!basicAttack)
            {
                hit.SetStatus(pattern.Status, attacker.Stats.Combat);
                hit.StatusChance *= boost.StatusScale; hit.StatusDuration *= boost.DurationScale;
            }
            if (attacker.ImbueRemaining > 0 && attacker.Imbue != null) hit.SetStatus(attacker.Imbue.Kind, attacker.ImbueChance, attacker.ImbueDuration, attacker.ImbueDps, attacker.ImbueGrade);
            FirePassives(attacker, SoulTrigger.OnAttack, target);
            return true;
        }

        public static bool TrySkill(SoulCombatant caster, SoulCombatant target, SoulActiveSkillData skill, System.Random random, out SoulHitResult result)
        {
            result = default;
            if (caster.Cooldown > 0 || !SoulSkillUsePolicy.TryCommit(caster, skill, target)) return false;
            if (skill.Damage != null && target != null && target.Alive && skill.Damage.Evaluate(caster.Stats.Combat) > 0)
            {
                var hit = new SoulHit
                {
                    School = skill.DamageSchool, Kind = skill.DamageKind,
                    Raw = skill.Damage.Evaluate(caster.Stats.Combat) * SoulSkillUsePolicy.Power(caster, skill),
                    Melee = SoulSkillUsePolicy.Range(caster, skill) < 2.5f,
                    Knockback = SoulSkillUsePolicy.Knockback(caster, skill), Source = skill.SkillName
                };
                SoulSkillUsePolicy.SetStatuses(caster, skill, ref hit);
                if (SoulSkillUsePolicy.Magical(skill)) hit.Empower(SoulSkillUsePolicy.SpellPower(caster));
                result = Resolve(caster, target, hit, random);
                if (!result.Dodged) FirePassives(caster, SoulTrigger.OnAttackLanded, target);
                if (result.Killed) FirePassives(caster, SoulTrigger.OnKill, target);
            }
            else if (skill.Status != null && skill.Status.Kind != SoulStatus.None && target != null && target.Alive)
            {
                // a mark or a trick with no blow (사냥감 표식, 모래 뿌리기): only the status
                var stats = caster.Stats.Combat;
                if (ApplyStatus(target, skill.Status.Kind, skill.Status.Chance.Evaluate(stats), skill.Status.Duration.Evaluate(stats),
                    skill.Status.DamagePerSecond.Evaluate(stats), random, Mathf.Min(MaxGrade, skill.Status.GradeFor(stats) + Mathf.FloorToInt(caster.Stats.Total(StatType.StatusGrade))), caster, skill.SkillName))
                    result.Applied = skill.Status.Kind;
            }
            if (skill.Cleanse && skill.Trigger != SoulTrigger.AllyHurt) caster.Statuses.Clear(); // 탈피
            ApplySelfBuffs(caster, skill);
            if (skill.Heal != null) SoulMeter.Mend(caster, caster, skill.Heal.Evaluate(caster.Stats.Combat) * SoulSkillUsePolicy.SupportPower(caster, skill), skill.SkillName);
            return true;
        }

        // Dodging and rolling are no longer a die roll inside the hit: a unit that owns one of those patterns
        // physically leaves the telegraphed area before it resolves (SoulDungeonSession.TryEvade). What is left
        // here is what still applies once the area does catch the body — blocking and countering.
        public static bool Evasive(SoulPatternData pattern)
            => pattern != null && (pattern.DefenseMode == SoulDefenseMode.Dodge || pattern.DefenseMode == SoulDefenseMode.Roll) && pattern.Category == SoulPatternCategory.Defense;

        // 치명타: a blow or a spell lands for CritMultiplier (+ 치명타 피해) × at 치명타 확률 (none without it).
        public const float CritMultiplier = 1.5f;
        public static float CritScale(SoulCombatant attacker) => CritMultiplier + Mathf.Max(0, attacker.Stats.Total(StatType.CritDamage));

        public static SoulHitResult Resolve(SoulCombatant attacker, SoulCombatant target, SoulHit hit, System.Random random)
        {
            // No die roll: every blow is an area, and a body inside it when it lands is hit (getting out is movement —
            // SoulDungeonSession.TryEvade). 명중 makes an attack harder to read, 회피 makes the dash out faster.
            var result = new SoulHitResult();

            if (target.Invulnerable) { result.Dodged = true; return result; }

            // A disabled target (stun/freeze/petrify) cannot react with a defense pattern, nor can one that missed the blow.
            float guard = 1f;
            SoulPatternData guardedBy = null; // 전투 통계: the block's credit
            var defenses = new List<SoulPatternData>();
            if (!target.Disabled && !hit.Unseen)
                foreach (var pattern in target.Patterns()) if (!Evasive(pattern)) defenses.Add(pattern);
            if (!target.Disabled)
                foreach (var pattern in defenses)
                {
                    if (pattern == null || pattern.Category != SoulPatternCategory.Defense || !CanPay(target, pattern)) continue;
                    if (pattern.DefenseMode == SoulDefenseMode.Guard)
                    {
                        // 막기 먼저 not yet at home: now and then the block comes up too late
                        if (random.NextDouble() < SoulTemper.Slip(target, SoulStyleAxis.Defense)) { target.Action = "실수: 막기 늦음"; break; }
                        Pay(target, pattern);
                        guard = Mathf.Clamp01(pattern.GuardMultiplier) * SoulTemper.GuardScale(target);
                        guardedBy = pattern;
                        result.Guarded = true;
                        var riposte = ChainPattern(target, SoulChainTrigger.Guard); // 막고 찌르기
                        if (riposte != null) OpenFollowup(target, riposte);
                    }
                    else if (pattern.DefenseMode == SoulDefenseMode.Counter)
                    {
                        // 받아치기: only against melee; partial block plus an immediate strike back.
                        if (!hit.Melee) continue;
                        Pay(target, pattern);
                        guard = Mathf.Clamp01(pattern.GuardMultiplier);
                        guardedBy = pattern;
                        float counter = DamageMath.AfterArmor(pattern.Damage.Evaluate(target.Stats.Combat), attacker.Stats.Total(StatType.Armor) * .5f);
                        SoulMeter.Hurt(target, attacker, counter, pattern.Id);
                        result.Countered = true;
                        result.CounterDamage = counter;
                    }
                    else continue; // Cover works through interception (session), not here
                    break;
                }

            float raw = Mathf.Max(0, hit.Raw) * ExecuteScale(attacker, target, hit.Melee);
            // 숙련: a kind of monster fought often is hit harder and hurts less
            raw *= SoulTemper.VersusScale(attacker, target);
            // 사냥꾼의: more against elites and bosses
            if (target is SoulMonster big && (big.Data.Elite || big.Data.Guardian)) raw *= 1 + attacker.Stats.Total(StatType.EliteDamage);
            // 퇴마: the dead go back harder
            if (target is SoulMonster dead && dead.Data.Undead) raw *= 1 + Mathf.Max(0, attacker.Stats.Total(StatType.HolyBane));
            // 위기의 일격: the lower the attacker's HP, the harder it hits
            float desperate = attacker.Stats.Total(StatType.LowHpDamage);
            if (desperate > 0) raw *= 1 + desperate * (1 - Mathf.Clamp01(attacker.Hp / Mathf.Max(1, attacker.Stats.Total(StatType.MaxHp))));
            // 약점 사격·산산조각: a foe already under a status (burning, frozen, slowed …) is hit harder — not by the status's own ticking
            float afflicted = attacker.Stats.Total(StatType.AfflictedDamage);
            if (afflicted > 0 && hit.School != SoulDamageSchool.Other && target.Statuses.Count > 0) raw *= 1 + afflicted;
            // 선봉장 (경력 재능): the party hits harder, more once a comrade has fallen this fight
            raw *= SoulCareer.DamageScale(attacker);
            // 치명타 (blows and spells, not a status's ticking)
            float crit = Mathf.Clamp01(attacker.Stats.Total(StatType.CritChance) + hit.CritBonus);
            if (crit > 0 && hit.School != SoulDamageSchool.Other && random.NextDouble() < crit)
            {
                raw *= CritScale(attacker); result.Critical = true;
                // 피 냄새: a critical blow makes the next ones likelier for a while
                float frenzy = attacker.Stats.Total(StatType.CritFrenzy);
                if (frenzy > 0) attacker.AddTimedBuff(CritFrenzyKey, new[] { new SoulStatBonus { Stat = StatType.CritChance, Value = frenzy } }, CritFrenzyTime);
            }
            // 방어력: every kind of damage (user 2026-12-12), as a score (DamageMath.ReductionRate); then the school's own 내성
            float ignore = Mathf.Clamp01(Mathf.Max(hit.ArmorIgnore, attacker.Stats.Total(StatType.ArmorShred))); // 파쇄의
            raw = DamageMath.AfterArmor(raw, target.Stats.Total(StatType.Armor) * (1 - ignore) - hit.Pierce);
            float resist;
            if (hit.School == SoulDamageSchool.Physical) resist = target.Stats.Total(StatType.PhysicalResist);
            else if (hit.School == SoulDamageSchool.Magic) resist = target.Stats.Total(StatType.MagicResist);
            else resist = StatusResist(target, hit.Kind);
            result.Source = hit.Source;
            float element = 1 - ElementResist(target, hit.Kind);
            result.Damage = DamageMath.AfterDefense(raw * guard, Mathf.Clamp(resist, 0, .85f), 0, .65f, .25f, .85f) * element;
            if (guardedBy != null && guard < 1)
                SoulMeter.Record(SoulEventKind.Prevent, target, target,
                    DamageMath.AfterDefense(raw, Mathf.Clamp(resist, 0, .85f), 0, .65f, .25f, .85f) * element - result.Damage, guardedBy.Id);
            // 연격의: the blow lands twice
            float twice = attacker.Stats.Total(StatType.DoubleHit);
            if (twice > 0 && hit.School == SoulDamageSchool.Physical && random.NextDouble() < twice) result.Damage *= 2;
            // weapon elements (equipment): extra damage of each element the attacker's weapon carries
            float knock = hit.Knockback;
            if (hit.School == SoulDamageSchool.Physical) result.Damage += ElementDamage(attacker, target, random, ref knock);
            result.Damage = Absorb(attacker, target, result.Damage, hit.Source);
            target.Hp = Mathf.Max(0, target.Hp - result.Damage);
            if (target is SoulMercenary wounded)
            {
                wounded.TakeWoundDamage(result.Damage);
                // wounded (2+) and out of breath (stamina 10% or less): the blow puts it on the ground
                if (wounded.Alive && result.Damage > 0 && wounded.DownTime <= 0 && wounded.Wounds >= DownWounds
                    && wounded.Stamina <= wounded.Stats.Total(StatType.MaxStamina) * DownStamina && !Unshaken(wounded))
                {
                    float steady = DownResist(wounded);
                    if (random.NextDouble() >= steady) wounded.DownTime = DownDuration * (1 - steady * .5f);
                }
            }
            Defy(target);
            // a boss's minion wears the party down: stamina for the next dodge, a stumble in the step
            if (attacker is SoulMonster minion && minion.Summoned && target is SoulMercenary worn && worn.Alive && result.Damage > 0)
            {
                worn.Stamina = Mathf.Max(0, worn.Stamina - worn.Stats.Total(StatType.MaxStamina) * MinionStaminaDrain);
                ApplyStatus(worn, SoulStatus.Slow, MinionSlowChance, 1.5f, 0, random);
            }
            // 흡혈의
            float steal = attacker.Stats.Total(StatType.LifeSteal);
            if (steal > 0 && attacker.Alive) SoulMeter.Mend(attacker, attacker, result.Damage * steal, "흡혈");
            // 가시의: a melee blow bites back
            float thorns = target.Stats.Total(StatType.Thorns);
            if (thorns > 0 && hit.Melee && attacker.Alive) { SoulMeter.Hurt(target, attacker, result.Damage * thorns, "가시 반사"); Defy(attacker); }
            // 결정 반사: magic bounces back
            float reflect = Mathf.Clamp(target.Stats.Total(StatType.SpellReflect), 0, MaxSpellReflect);
            if (reflect > 0 && hit.School == SoulDamageSchool.Magic && attacker.Alive && attacker != target) { SoulMeter.Hurt(target, attacker, result.Damage * reflect, "마법 반사"); Defy(attacker); }
            result.Killed = !target.Alive;
            if (result.Killed)
            {
                // 숨결의: a kill gives breath back
                float breath = attacker.Stats.Total(StatType.KillStamina);
                if (breath > 0) attacker.Stamina = Mathf.Min(attacker.Stats.Total(StatType.MaxStamina), attacker.Stamina + attacker.Stats.Total(StatType.MaxStamina) * breath);
                float harvest = attacker.Stats.Total(StatType.KillMana); // 죽음의 수확
                if (harvest > 0) attacker.Mp = Mathf.Min(attacker.Stats.Total(StatType.MaxMp), attacker.Mp + attacker.Stats.Total(StatType.MaxMp) * harvest);
            }
            else
            {
                int deeper = Mathf.FloorToInt(attacker.Stats.Total(StatType.StatusGrade)); // 깊은 저주, 독손톱 …
                if (ApplyStatus(target, hit.Status, hit.StatusChance, hit.StatusDuration, hit.StatusDps, random, Mathf.Min(MaxGrade, hit.StatusGrade + deeper), attacker, hit.Source)) result.Applied = hit.Status;
                if (ApplyStatus(target, hit.Extra, hit.ExtraChance, hit.ExtraDuration, hit.ExtraDps, random, Mathf.Min(MaxGrade, hit.ExtraGrade + deeper), attacker, hit.Source) && result.Applied == SoulStatus.None) result.Applied = hit.Extra;
                if (knock > 0) result.Knockback = KnockbackDistance(attacker, target, knock);
                if (result.Damage > 0 && hit.KnockDown > 0) result.KnockedDown = KnockDown(target, hit.KnockDown, hit.KnockDownTime, random);
            }
            FirePassives(target, SoulTrigger.OnHit, attacker);
            return result;
        }

        // 마나 보호막: MP pays for part of the blow · 대신 맞기: a guardian close by takes its share.
        public const float MaxManaShield = .8f, GuardReach = 6f, MaxSpellReflect = .6f;
        public const string BarrierKey = "holy_shield";
        // 전투 통계: each share kept off the target is its keeper's (the barrier's caster, the shield, the guardian).
        static float Absorb(SoulCombatant attacker, SoulCombatant target, float damage, string source)
        {
            // 신성한 방패 first
            if (target.Shield > 0)
            {
                float taken = Mathf.Min(damage, target.Barrier);
                target.Barrier -= taken;
                damage -= taken;
                // 전투 통계: what the barrier soaked is damage its caster kept off (탱, user 2026-12-13; was 힐)
                SoulMeter.Record(SoulEventKind.Prevent, target.BarrierBy ?? target, target, taken, target.BarrierSource ?? "신성한 방패");
            }
            float shield = Mathf.Clamp(target.Stats.Total(StatType.ManaShield), 0, MaxManaShield);
            if (shield > 0 && target.Mp > 0)
            {
                float paid = Mathf.Min(damage * shield, target.Mp);
                target.Mp -= paid;
                damage -= paid;
                SoulMeter.Record(SoulEventKind.Prevent, target, target, paid, "마나 보호막");
            }
            var guardian = target.Guardian;
            if (guardian != null && guardian != target && guardian.Alive && target.GuardShare > 0 && target.TimedBuffs.Exists(b => b.Id == target.GuardBuff)
                && Vector2.Distance(guardian.Position, target.Position) <= GuardReach)
            {
                float taken = damage * target.GuardShare;
                SoulMeter.Hurt(attacker, guardian, taken, source); // a wound of the guardian's, the blow's damage
                SoulMeter.Record(SoulEventKind.Prevent, guardian, target, taken, target.GuardSource ?? "대신 맞기");
                Defy(guardian);
                damage -= taken;
            }
            return damage;
        }

        // ── elements ─────────────────────────────────────────────

        static readonly (StatType attack, SoulDamageKind kind)[] WeaponElements =
        {
            (StatType.FireAttack, SoulDamageKind.Fire), (StatType.ColdAttack, SoulDamageKind.Cold),
            (StatType.LightningAttack, SoulDamageKind.Lightning), (StatType.EarthAttack, SoulDamageKind.Stone),
            (StatType.WindAttack, SoulDamageKind.Wind), (StatType.ToxicAttack, SoulDamageKind.Poison),
        };

        public const float MaxElementResist = .75f;

        // The share of an element's damage the target shrugs off (0 for the plain physical kinds).
        public static float ElementResist(SoulCombatant target, SoulDamageKind kind)
        {
            StatType stat;
            switch (kind)
            {
                case SoulDamageKind.Fire: case SoulDamageKind.Burn: stat = StatType.FireResist; break;
                case SoulDamageKind.Cold: case SoulDamageKind.Frostbite: stat = StatType.ColdResist; break;
                case SoulDamageKind.Lightning: stat = StatType.LightningResist; break;
                case SoulDamageKind.Stone: stat = StatType.EarthResist; break;
                case SoulDamageKind.Wind: stat = StatType.WindResist; break;
                case SoulDamageKind.Poison: stat = StatType.ToxicResist; break;
                default: return 0;
            }
            return Mathf.Clamp(target.Stats.Total(stat), 0, MaxElementResist);
        }

        // Each element on the weapon adds its value as damage (less the target's resist to it) and may bring its
        // status: fire burns, cold chills, lightning stuns briefly, earth slows, poison poisons, wind pushes.
        // The status chance is 2% a point (a 최상급 +12 enchant: 24%); wind pushes at twice that.
        // The statuses are the attacker's (By) so their ticking counts as its damage in the battle report.
        public const float ElementStatusPerPoint = .02f, ElementBurnShare = .5f, ElementWindPush = .3f;
        public const float ElementBurnTime = 4, ElementChillTime = 3, ElementStunTime = .6f, ElementSlowTime = 3, ElementPoisonTime = 5;

        static float ElementDamage(SoulCombatant attacker, SoulCombatant target, System.Random random, ref float knockback)
        {
            float total = 0;
            foreach (var (stat, kind) in WeaponElements)
            {
                float value = attacker.Stats.Total(stat);
                if (value <= 0) continue;
                total += value * (1 - ElementResist(target, kind));
                float chance = value * ElementStatusPerPoint;
                string source = SoulStatRules.CombatName(stat);
                switch (kind)
                {
                    case SoulDamageKind.Fire: ApplyStatus(target, SoulStatus.Burn, chance, ElementBurnTime, value * ElementBurnShare, random, 1, attacker, source); break;
                    case SoulDamageKind.Cold: ApplyStatus(target, SoulStatus.Chill, chance, ElementChillTime, 0, random, 1, attacker, source); break;
                    case SoulDamageKind.Lightning: ApplyStatus(target, SoulStatus.Stun, chance, ElementStunTime, 0, random, 1, attacker, source); break;
                    case SoulDamageKind.Stone: ApplyStatus(target, SoulStatus.Slow, chance, ElementSlowTime, 0, random, 1, attacker, source); break;
                    case SoulDamageKind.Poison: ApplyStatus(target, SoulStatus.Poison, chance, ElementPoisonTime, 0, random, 1, attacker, source); break;
                    case SoulDamageKind.Wind: if (random.NextDouble() < chance * 2) knockback += ElementWindPush; break;
                }
            }
            return total;
        }

        // 거부의 (special option): once a floor, a mercenary felled by a blow keeps 1 HP instead.
        public static void Defy(SoulCombatant unit)
        {
            if (unit is SoulMercenary tended) SoulCareer.AfterBlow(tended); // 백전노장 · 군의관 마스터
            if (unit.Alive || !(unit is SoulMercenary hero) || hero.DefyUsed || hero.Stats.Total(StatType.DeathDefy) <= 0) return;
            hero.DefyUsed = true;
            hero.Hp = 1;
            hero.Action = "거부 — 버텨냈다";
            float rage = hero.Stats.Total(StatType.DefyRage); // 불사: back up, and furious
            if (rage > 0) hero.AddTimedBuff("trait_defy_rage", new[] { new SoulStatBonus { Stat = StatType.ActionSpeed, Value = .3f }, new SoulStatBonus { Stat = StatType.LifeSteal, Value = .15f } }, rage);
        }

        // Tired mercenaries pay more for every pattern (SoulFatigue).
        public static float FatigueCostScale(SoulCombatant unit) => unit is SoulMercenary hero ? 1 + (SoulFatigue.CostScale(hero.Fatigue) - 1) * SoulCareer.FatigueEase(hero) : 1f;

        public const float ExecuteThreshold = .35f;
        public const string CritFrenzyKey = "trait_crit_frenzy";
        public const float CritFrenzyTime = 3f;

        // 사냥 본능 (beastkin): melee hits on targets under 35% HP gain ExecuteBonus.
        public static float ExecuteScale(SoulCombatant attacker, SoulCombatant target, bool melee)
        {
            if (target == null || !melee) return 1f;
            float bonus = attacker.Stats.Total(StatType.ExecuteBonus);
            return bonus > 0 && target.Hp < target.Stats.Total(StatType.MaxHp) * ExecuteThreshold ? 1f + bonus : 1f;
        }

        public static void ApplySelfBuffs(SoulCombatant caster, SoulActiveSkillData skill)
        {
            if (skill.SelfBuffs == null || skill.SelfBuffs.Length == 0) return;
            var bonuses = new SoulStatBonus[skill.SelfBuffs.Length];
            for (int i = 0; i < bonuses.Length; i++)
                bonuses[i] = new SoulStatBonus { Stat = skill.SelfBuffs[i].Stat, Value = skill.SelfBuffs[i].Amount.Evaluate(caster.Stats.Combat) * SoulSkillUsePolicy.SupportPower(caster, skill) };
            float power = SoulSkillUsePolicy.Magical(skill) ? SoulSkillUsePolicy.SpellPower(caster) : 1f;
            string key = string.IsNullOrEmpty(skill.SoulId) ? skill.name : skill.SoulId;
            caster.AddTimedBuff(key, bonuses, SoulSkillUsePolicy.Duration(caster, skill) * SoulSkillUsePolicy.DurationScale(power));
            var applied = caster.TimedBuffs.Find(b => b.Id == key);
            if (applied != null) applied.RetaliationSkill = skill.RetaliationStatus != null && skill.RetaliationStatus.Kind != SoulStatus.None ? skill : null;
        }

        // Heavier attackers push lighter targets further; the target's knockback resist cuts the distance.
        public static float KnockbackDistance(SoulCombatant attacker, SoulCombatant target, float force)
            => force * Mathf.Clamp(attacker.Stats.Weight / Mathf.Max(1f, target.Stats.Weight), .5f, 2f)
                     * (1 - Mathf.Clamp(target.Stats.Total(StatType.KnockbackResist), 0, MaxKnockbackResist));

        // One resist value lowers the apply chance fully, the duration by half and the grade in proportion
        // (grade × (1 - resist), rounded, at least 1). DoT damage itself is not reduced again. Control states
        // cannot be extended while active (a higher grade still replaces a lower one) and grant a short
        // immunity when they end, so repeated stuns cannot lock a unit forever.
        public static bool ApplyStatus(SoulCombatant target, SoulStatus kind, float chance, float duration, float dps, System.Random random, int grade = 1,
            SoulCombatant by = null, string source = null)
        {
            if (kind == SoulStatus.None || !target.Alive || target.Invulnerable || duration <= 0) return false;
            if (target.StatusImmunity.TryGetValue(kind, out float immune) && immune > 0) return false;
            float resist = Mathf.Clamp(StatusResist(target, kind), 0, .9f);
            if (random.NextDouble() >= Mathf.Clamp01(chance) * (1 - resist)) return false;
            duration *= 1 - resist * .5f;
            if (IsControl(kind)) duration *= target.ControlTaken;
            dps = Mathf.Max(0, dps);
            grade = Mathf.Clamp(Mathf.RoundToInt(Mathf.Max(1, grade) * (1 - resist)), 1, MaxGrade);

            var current = target.Statuses.Find(status => status.Kind == kind);
            if (current == null)
            {
                target.Statuses.Add(new SoulStatusState { Kind = kind, Remaining = duration, Grade = grade, DamagePerSecond = IsDamageOverTime(kind) ? dps : 0, By = by, Source = source });
                RefreshStatusEffects(target);
                return true;
            }
            if (IsControl(kind))
            {
                if (grade <= current.Grade) return false;
                current.Grade = grade;
                RefreshStatusEffects(target);
                return true;
            }
            current.Grade = Mathf.Max(current.Grade, grade);
            if (kind == SoulStatus.Bleed) current.Stacks = Mathf.Min(MaxBleedStacks, current.Stacks + 1);
            current.Remaining = Mathf.Max(current.Remaining, duration);
            if (IsDamageOverTime(kind)) current.DamagePerSecond = Mathf.Max(current.DamagePerSecond, dps);
            if (by != null) { current.By = by; current.Source = source; } // the latest to renew it
            RefreshStatusEffects(target);
            return true;
        }

        // ── chains (연계) ──────────────────────────────────────────

        public static SoulPatternData ChainPattern(SoulCombatant unit, SoulChainTrigger trigger)
        {
            foreach (var pattern in unit.Patterns())
                if (pattern != null && pattern.Category == SoulPatternCategory.Chain && pattern.ChainTrigger == trigger) return pattern;
            return null;
        }

        // The next attack within the window is free and stronger; an instant chain cuts the running action short.
        public static void OpenFollowup(SoulCombatant unit, SoulPatternData chain)
        {
            unit.FollowupRemaining = chain.FollowupWindow;
            unit.FollowupMultiplier = chain.FollowupMultiplier;
            unit.FollowupArmorIgnore = chain.FollowupArmorIgnore;
            if (chain.FollowupInstant) unit.Cooldown = 0;
        }

        public static bool IsControl(SoulStatus kind)
            => kind == SoulStatus.Freeze || kind == SoulStatus.Stun || kind == SoulStatus.Fear || kind == SoulStatus.Petrify;

        public static bool IsDamageOverTime(SoulStatus kind)
            => kind == SoulStatus.Bleed || kind == SoulStatus.Poison || kind == SoulStatus.Burn;

        public static string StatusName(SoulStatus kind)
        {
            switch (kind)
            {
                case SoulStatus.Bleed: return "출혈";
                case SoulStatus.Poison: return "중독";
                case SoulStatus.Burn: return "화상";
                case SoulStatus.Chill: return "냉기";
                case SoulStatus.Freeze: return "빙결";
                case SoulStatus.Stun: return "스턴";
                case SoulStatus.Fear: return "공포";
                case SoulStatus.Petrify: return "석화";
                case SoulStatus.Slow: return "둔화";
                case SoulStatus.Confuse: return "혼란";
                case SoulStatus.Weaken: return "쇠약";
                case SoulStatus.Silence: return "침묵";
                default: return "";
            }
        }

        static float StatusResist(SoulCombatant target, SoulStatus kind)
        {
            switch (kind)
            {
                case SoulStatus.Bleed: return target.Stats.Total(StatType.BleedResist);
                case SoulStatus.Poison: return target.Stats.Total(StatType.PoisonResist);
                case SoulStatus.Burn: return target.Stats.Total(StatType.BurnResist);
                case SoulStatus.Chill: return target.Stats.Total(StatType.ChillResist);
                // Freeze is a control state: will (via stun resist) assists the chill resist.
                case SoulStatus.Freeze: return target.Stats.Total(StatType.ChillResist) + target.Stats.Total(StatType.StunResist) * .5f;
                case SoulStatus.Stun: return target.Stats.Total(StatType.StunResist);
                case SoulStatus.Fear: return target.Stats.Total(StatType.FearResist);
                case SoulStatus.Petrify: return target.Stats.Total(StatType.PetrifyResist);
                // new kinds read the stat that fights them: legs (agility), nerve (will), body (poison resist)
                case SoulStatus.Slow: return target.Stats.Total(StatType.Agility) * .01f;
                case SoulStatus.Confuse: return target.Stats.Total(StatType.FearResist);
                case SoulStatus.Weaken: return target.Stats.Total(StatType.PoisonResist);
                case SoulStatus.Silence: return target.Stats.Total(StatType.StunResist);
                default: return 0;
            }
        }

        static float StatusResist(SoulCombatant target, SoulDamageKind kind)
        {
            switch (kind)
            {
                case SoulDamageKind.Bleed: return target.Stats.Total(StatType.BleedResist);
                case SoulDamageKind.Poison: return target.Stats.Total(StatType.PoisonResist);
                case SoulDamageKind.Burn: return target.Stats.Total(StatType.BurnResist);
                case SoulDamageKind.Frostbite: return target.Stats.Total(StatType.ChillResist);
                default: return 0;
            }
        }

        public static void FirePassives(SoulCombatant owner, SoulTrigger trigger, SoulCombatant target)
        {
            foreach (var passive in owner.Passives())
            {
                if (passive == null || passive.SoulEvent != trigger) continue;
                string key = passive.SoulId + ":" + (target == null ? "none" : target.CombatId);
                int count = owner.PassiveCounters.TryGetValue(key, out int previous) ? previous + 1 : 1;
                owner.PassiveCounters[key] = count;
                if (count % Mathf.Max(1, passive.Every) != 0) continue;
                float scale = SoulSkillLevels.PassiveScale(owner, passive); // its level
                float heal = passive.Heal.Evaluate(owner.Stats.Combat) * scale;
                if (heal > 0) SoulMeter.Mend(owner, owner, heal, passive.SkillName);
                if (passive.Stamina > 0) owner.Stamina = Mathf.Min(owner.Stats.Total(StatType.MaxStamina), owner.Stamina + passive.Stamina * scale);
                float damage = passive.Damage.Evaluate(owner.Stats.Combat) * scale;
                if (damage > 0 && target != null && target.Alive)
                    SoulMeter.Hurt(owner, target, DamageMath.AfterArmor(damage, target.Stats.Total(StatType.Armor)), passive.SkillName);
            }
        }
    }
}
