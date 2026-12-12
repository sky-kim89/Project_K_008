using System;
using System.Collections.Generic;
using UnityEngine;
using SoulMercenaries;

namespace SoulMercenaries
{
    [Serializable]
    public struct SoulStatConversion
    {
        public StatType Output;
        public SoulValue Formula;
    }

    [Serializable]
    public struct SoulStatInfo
    {
        public StatType Id;
        public string DisplayName, Description;
        public Sprite Icon;
        public Color Color;
    }

    [CreateAssetMenu(menuName = "Soul Mercenaries/Stat Rules")]
    public sealed class SoulStatRules : ScriptableObject
    {
        public SoulStatConversion[] Conversions = Array.Empty<SoulStatConversion>();
        public SoulStatInfo[] UpperStatInfo = Array.Empty<SoulStatInfo>();
        public static SoulStatConversion[] Effective(SoulStatRules rules)
            => rules != null && rules.Conversions != null && rules.Conversions.Length > 0 ? rules.Conversions : Defaults;

        public static string CombatName(StatType id)
        {
            switch (id)
            {
                case StatType.MaxHp: return "최대 HP";
                case StatType.MaxStamina: return "최대 스태미나";
                case StatType.MaxMp: return "최대 MP";
                case StatType.Attack: return "공격력";
                case StatType.Armor: return "방어력";
                case StatType.PhysicalResist: return "물리 내성";
                case StatType.MagicResist: return "마법 내성";
                case StatType.SpellPower: return "마법 위력";
                case StatType.HpRegen: return "HP 재생";
                case StatType.MpRegen: return "MP 재생";
                case StatType.StaminaRegen: return "스태미나 재생";
                case StatType.ActionSpeed: return "행동 속도";
                case StatType.MoveSpeed: return "이동 속도";
                case StatType.Accuracy: return "명중";
                case StatType.CritChance: return "치명타 확률";
                case StatType.CritDamage: return "치명타 피해";
                case StatType.Evasion: return "회피";
                case StatType.BleedResist: return "출혈 내성";
                case StatType.PoisonResist: return "중독 내성";
                case StatType.BurnResist: return "화상 내성";
                case StatType.ChillResist: return "냉기 내성";
                case StatType.FearResist: return "공포 내성";
                case StatType.StunResist: return "스턴 내성";
                case StatType.DownResist: return "다운 저항";
                case StatType.ManaShield: return "마나 보호막";
                case StatType.SpellReflect: return "마법 반사";
                case StatType.DuelFocus: return "결투 집중";
                case StatType.CrowdFury: return "난전의 흥분";
                case StatType.DarkSight: return "어둠 시야";
                case StatType.FearAura: return "공포 오라";
                case StatType.RegenAura: return "재생 오라";
                case StatType.GuardAura: return "수호 오라";
                case StatType.DefyRage: return "불사의 분노";
                case StatType.BookDiscount: return "스킬북 보존";
                case StatType.FireFocus: return "화염 집중";
                case StatType.ChainBonus: return "연쇄 추가";
                case StatType.BattleCaster: return "전투 시전";
                case StatType.PotionPower: return "포션 효과";
                case StatType.HolyBane: return "퇴마";
                case StatType.StatusGrade: return "상태이상 강화";
                case StatType.KillMana: return "처치 시 MP";
                case StatType.LowHpDamage: return "위기의 일격";
                case StatType.WoundMend: return "추가 부상 치료";
                case StatType.BuffDuration: return "버프 지속시간";
                case StatType.ManaRegenRate: return "MP 회복 속도";
                case StatType.StaffBound: return "마법 효과";
                case StatType.AfflictedDamage: return "상태이상 대상 피해";
                case StatType.CritFrenzy: return "치명타 후 치명타 확률";
                case StatType.LeapDamage: return "도약 공격 피해";
                case StatType.SummonMastery: return "소환 숙련";
                case StatType.PetrifyResist: return "석화 내성";
                case StatType.KnockbackResist: return "넉백 저항";
                case StatType.PatternCostReduce: return "스태미나 소모";
                case StatType.Threat: return "위협도";
                case StatType.BodyWeight: return "몸무게";
                case StatType.ExecuteBonus: return "저체력 적 추가 피해";
                case StatType.FreePatternChance: return "무소모 확률";
                case StatType.RepeatCostReduce: return "연속 사용 소모";
                case StatType.TirelessWalk: return "지친 걸음 속도";
                case StatType.LowHpCostReduce: return "위기 시 소모";
                case StatType.FireAttack: return "화염 공격";
                case StatType.ColdAttack: return "냉기 공격";
                case StatType.LightningAttack: return "번개 공격";
                case StatType.EarthAttack: return "대지 공격";
                case StatType.WindAttack: return "바람 공격";
                case StatType.ToxicAttack: return "독 공격";
                case StatType.FireResist: return "화염 저항";
                case StatType.ColdResist: return "냉기 저항";
                case StatType.LightningResist: return "번개 저항";
                case StatType.EarthResist: return "대지 저항";
                case StatType.WindResist: return "바람 저항";
                case StatType.ToxicResist: return "독 저항";
                case StatType.LoadRatio: return "무게 비율";
                case StatType.LifeSteal: return "흡혈";
                case StatType.KillStamina: return "처치 시 스태미나";
                case StatType.EliteDamage: return "엘리트·보스 피해";
                case StatType.DoubleHit: return "연격 확률";
                case StatType.ArmorShred: return "방어 무시";
                case StatType.FreeSkillChance: return "스킬 무소모 확률";
                case StatType.Thorns: return "가시 반사";
                case StatType.DeathDefy: return "쓰러짐 방지 (층당 1회)";
                case StatType.WoundResist: return "부상 저항";
                case StatType.GoldFind: return "금화 획득";
                case StatType.LootFind: return "장비 드롭";
                case StatType.SoulFind: return "영혼 드롭";
                case StatType.CursedHp: return "저주 (최대 HP)";
                case StatType.ExpGainBonus: return "경험치 획득";
                case StatType.SkillCooldownReduce: return "재사용 대기 감소";
                case StatType.PartyExp: return "파티(자신 포함) 경험치·숙련";
                case StatType.PartyWound: return "파티(자신 포함) 부상 저항";
                case StatType.PartyFatigue: return "파티(자신 포함) 피로 감소";
                case StatType.PartyRegen: return "파티(자신 포함) HP 재생";
                case StatType.PartyCooldown: return "파티(자신 포함) 재사용 대기 감소";
                case StatType.PartyDamage: return "파티(자신 포함) 피해";
                case StatType.PartyReact: return "파티(자신 포함) 반응 확률";
                case StatType.PartyLoot: return "파티(자신 포함) 장비 드롭";
                default: return id.ToString();
            }
        }

        public const float BaseStamina = 100f;
        // A mercenary's walking pace (user 2026-12-12): 3.3, then its job and race, then a little of its own from the 민첩 it was
        // hired with (±0.02 a point around 12, at most ±0.2). Growth, training and gear 민첩 never speed it up; only %-bonuses do.
        public const float MercenaryMoveSpeed = 3.3f, PersonalPace = .02f, PersonalPaceCap = .2f, PersonalPaceCentre = 12f;
        public const float MonsterMoveSpeed = 1.9f, MonsterMoveAgility = .1f;

        public static float JobPace(string job)
        {
            switch (job)
            {
                case "암살자": return .6f;
                case "길잡이": return .5f;
                case "궁수": return .4f;
                case "검사": case "투사": case "창기사": case "마검사": return .1f;
                case "용기사": return 0f;
                case "수호자": case "성기사": return -.4f;
                case "마법사": case "화염마법사": case "빙결마법사": case "저주술사": case "사령술사": case "소환사": case "영혼술사": case "성직자": return -.2f;
                default: return 0f;
            }
        }

        public static float RacePace(string race)
        {
            switch (race)
            {
                case "수인": return .2f;
                case "엘프": return .15f;
                case "드워프": return -.2f;
                default: return 0f;
            }
        }

        // What a mercenary adds to the flat MercenaryMoveSpeed.
        public static float MercenaryPace(string job, string race, float hiredAgility)
            => JobPace(job) + RacePace(race) + Mathf.Clamp(PersonalPace * (hiredAgility - PersonalPaceCentre), -PersonalPaceCap, PersonalPaceCap);

        // A monster's walking speed as before 2026-12-12: 1.9 + 0.1 a point of 민첩 (its kinds are tuned to it).
        public static float MonsterMoveShift(float agility) => MonsterMoveSpeed + MonsterMoveAgility * agility - MercenaryMoveSpeed;

        public static readonly SoulStatConversion[] Defaults =
        {
            Rule(StatType.MaxHp, 38, StatType.Vitality, 7),
            // A fixed 100 for everyone (user 2026-11-14: vitality made it too deep late on; it now feeds regen only): skill and action costs are
            // read against it, so a cost of 8 is 8% of the pool. Only talents, passives, gear and blessings raise it.
            new SoulStatConversion { Output = StatType.MaxStamina, Formula = new SoulValue { Flat = BaseStamina } },
            // Magic is scarce: a deep pool from magic, a slow trickle back (0.1 a second + a little from recovery and
            // magic; five times that out of combat) — a mage picks its moments. 마력 no longer feeds 마법 위력 (+4% a point until
            // 2026-11-19): every spell already carries 마력 in its own numbers, so it counted twice.
            Rule(StatType.MaxMp, 10, StatType.Magic, 6),
            Rule(StatType.Attack, 3, StatType.Strength, 1.6f),
            Rule(StatType.Armor, 1, StatType.Durability, 1.3f),
            Rule(StatType.PhysicalResist, 0, StatType.Durability, .005f),
            Rule(StatType.MagicResist, 0, StatType.AntiMagic, .007f),
            Rule(StatType.HpRegen, 0, StatType.Regeneration, .2f),
            // Recovery is MP only; regeneration carries HP and stamina regen; vitality adds a little stamina regen (user 2026-11-14:
            // a mage's high recovery made stamina refill far too fast).
            Rule(StatType.MpRegen, .15f, StatType.Recovery, .045f, StatType.Magic, .01f),
            Rule(StatType.StaminaRegen, 2f, StatType.Regeneration, .5f, StatType.Vitality, .2f),
            Rule(StatType.ActionSpeed, 1, StatType.Agility, .045f),
            // 이동 속도 no longer grows with 민첩 (user 2026-12-12: agility made late mercenaries fly around). Only the flat here; a
            // mercenary adds its job, race and hired 민첩 (MercenaryPace), a monster its own 민첩 (MonsterMoveShift), each in its build.
            new SoulStatConversion { Output = StatType.MoveSpeed, Formula = new SoulValue { Flat = MercenaryMoveSpeed } },
            Rule(StatType.Accuracy, .75f, StatType.Agility, .015f),
            Rule(StatType.Evasion, 0, StatType.Agility, .01f),
            // 민첩: a quick hand finds the gap — 치명타 확률 +0.2% and 치명타 피해 +0.8% a point (user 2026-11-19: the agile dealers
            // get their damage from their own stat, not borrowed 공격력).
            // 운: +0.3% a point on top (user 2026-12-04: luck is an exploration stat; crit is its only combat effect).
            // 민첩 cut to 0.2% a point the same day (user 2026-12-04).
            Rule(StatType.CritChance, 0, StatType.Agility, .002f, StatType.Luck, .003f),
            Rule(StatType.CritDamage, 0, StatType.Agility, .008f),
            Rule(StatType.BleedResist, 0, StatType.Vitality, .005f),
            Rule(StatType.PoisonResist, 0, StatType.Vitality, .005f),
            Rule(StatType.BurnResist, 0, StatType.Vitality, .005f),
            Rule(StatType.ChillResist, 0, StatType.Vitality, .005f),
            Rule(StatType.FearResist, 0, StatType.Will, .012f),
            Rule(StatType.StunResist, 0, StatType.Will, .01f),
            Rule(StatType.PetrifyResist, 0, StatType.Will, .012f),
            Rule(StatType.DownResist, 0, StatType.Will, .015f),
            Rule(StatType.Threat, 1, StatType.Durability, .02f),
        };

        static SoulStatConversion Rule(StatType output, float flat, StatType input, float factor)
            => new SoulStatConversion { Output = output, Formula = new SoulValue
            { Flat = flat, Terms = new[] { new SoulStatTerm { Stat = input, Factor = factor } } } };

        static SoulStatConversion Rule(StatType output, float flat, StatType input, float factor, StatType second, float secondFactor)
            => new SoulStatConversion { Output = output, Formula = new SoulValue
            { Flat = flat, Terms = new[] { new SoulStatTerm { Stat = input, Factor = factor }, new SoulStatTerm { Stat = second, Factor = secondFactor } } } };

        public SoulStatInfo Info(StatType id)
        {
            foreach (var info in UpperStatInfo) if (info.Id == id) return info;
            return new SoulStatInfo { Id = id, DisplayName = id.ToString(), Description = id.ToString(), Color = Color.white };
        }
    }
}
