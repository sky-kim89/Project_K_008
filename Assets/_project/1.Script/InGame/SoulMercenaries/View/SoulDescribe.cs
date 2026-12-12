using System.Collections.Generic;
using UnityEngine;

namespace SoulMercenaries
{
    public struct SoulLine
    {
        public Sprite Icon;
        public string Text;
        public bool Header; // a small section title inside a tooltip ("구성", "효과")
        public string Price, Times; // Times set: a tooltip shows these at the header's right end (the icon beside Price) instead of the line
        public string Right; // a short note against the line's right edge (a gear comparison: ▲3)
        public bool Face; // Icon is a mercenary portrait (SoulPortraits): framed on the face like SoulUi.Portrait
        public SoulLine(Sprite icon, string text) { Icon = icon; Text = text; Header = false; Price = Times = Right = null; Face = false; }
        public static SoulLine Title(string text) => new SoulLine(null, text) { Header = true };
    }

    // Names, colors, descriptions and formula chips shared by the HUD, popups and tooltips.
    // Numbers always come from the same SoulValue/UnitStat the combat uses (design 11.2: one definition).
    public static class SoulDescribe
    {
        public static string StatName(SoulStatRules rules, StatType stat)
            => HeroStatPipeline.IsUpper(stat) && rules != null ? rules.Info(stat).DisplayName : SoulStatRules.CombatName(stat);

        public static Color StatColor(SoulStatRules rules, StatType stat)
            => HeroStatPipeline.IsUpper(stat) && rules != null ? rules.Info(stat).Color : SoulUi.SubText;

        public static string Colored(SoulStatRules rules, StatType stat) => SoulUi.Colored(StatName(rules, stat), StatColor(rules, stat));

        public static bool IsRatio(StatType id)
        {
            switch (id)
            {
                case StatType.PhysicalResist: case StatType.MagicResist: case StatType.Accuracy: case StatType.Evasion:
                case StatType.CritChance: case StatType.CritDamage:
                case StatType.BleedResist: case StatType.PoisonResist: case StatType.BurnResist: case StatType.ChillResist:
                case StatType.FearResist: case StatType.StunResist: case StatType.PetrifyResist:
                case StatType.KnockbackResist: case StatType.PatternCostReduce: case StatType.ExecuteBonus: case StatType.FreePatternChance:
                case StatType.RepeatCostReduce: case StatType.TirelessWalk: case StatType.LowHpCostReduce:
                case StatType.SpellPower: case StatType.DownResist: case StatType.ManaShield: case StatType.SpellReflect:
                case StatType.DuelFocus: case StatType.CrowdFury: case StatType.FearAura: case StatType.GuardAura: case StatType.BookDiscount: case StatType.FireFocus: case StatType.BattleCaster: case StatType.PotionPower: case StatType.HolyBane: case StatType.KillMana: case StatType.LowHpDamage: case StatType.BuffDuration: case StatType.ManaRegenRate: case StatType.StaffBound:
                case StatType.AfflictedDamage: case StatType.CritFrenzy: case StatType.LeapDamage: case StatType.SummonMastery:
                case StatType.ExpGainBonus: case StatType.SkillCooldownReduce:
                case StatType.PartyExp: case StatType.PartyWound: case StatType.PartyFatigue: case StatType.PartyCooldown:
                case StatType.PartyDamage: case StatType.PartyReact: case StatType.PartyLoot:
                    return true;
                default:
                    return SoulItemRules.IsRatio(id);
            }
        }

        // Stats kept as a positive cut (0.05 = 5% less) but read as a minus: 패턴 비용 -5%, 마법 효과 -40%.
        public static bool IsCut(StatType id)
            => id == StatType.PatternCostReduce || id == StatType.RepeatCostReduce || id == StatType.LowHpCostReduce
            || id == StatType.StaffBound || id == StatType.CursedHp;

        // A timed effect that only takes away (a curse): shown as a debuff, in red.
        public static bool IsDebuff(SoulTimedBuff buff)
        {
            bool harm = false, help = false;
            foreach (var bonus in buff.Bonuses)
            {
                bool worse = IsPenalty(bonus.Stat) ? bonus.Value > 0 : bonus.Value < 0;
                if (worse) harm = true; else help = true;
            }
            return harm && !help;
        }

        // Effects that last until something else ends them (피로, kept as float.MaxValue) show no time.
        public static bool Lasting(SoulTimedBuff buff) => buff.Remaining > 1e6f;

        // Its name: the skill, pattern, passive or scroll that laid it (BuffSource), else 버프 / 약화.
        public static string BuffName(SoulTimedBuff buff, SoulCombatant owner = null)
        {
            if (buff.Id == SoulFatigue.BuffId) return "피로";
            var (_, name) = BuffSource(buff, owner);
            return !string.IsNullOrEmpty(name) ? name : IsDebuff(buff) ? "약화" : "버프";
        }

        // " (12.3초)", or nothing for a lasting effect.
        public static string BuffTime(SoulTimedBuff buff) => Lasting(buff) ? "" : $" ({buff.Remaining:0.0}초)";

        // Its picture: the icon of the skill (pattern, passive, scroll) that laid it, else the plain buff / debuff mark.
        public static Sprite BuffIcon(SoulTimedBuff buff, SoulCombatant owner = null)
        {
            var (icon, _) = BuffSource(buff, owner);
            return icon != null ? icon : IsDebuff(buff) ? SoulIconSet.Status(SoulStatus.Weaken) : SoulIconSet.Ui("buff");
        }

        // What laid a buff, found by its id: a skill's key (SoulId or asset name), a pattern's id, a scroll's id, or an
        // aura of a passive (trait_*: the passive carrying that stat, on the one it is on or the one who spreads it).
        // Skill / pattern / scroll finds are kept by id (ids are unique); the auras depend on whose passive it is.
        static readonly Dictionary<string, (Sprite icon, string name)> buffSources = new Dictionary<string, (Sprite, string)>();
        static (Sprite icon, string name) BuffSource(SoulTimedBuff buff, SoulCombatant owner)
        {
            string id = buff?.Id;
            if (string.IsNullOrEmpty(id) || id == SoulCombat.StatusBuffId || id == SoulFatigue.BuffId) return (null, null);
            if (id.StartsWith("trait_", System.StringComparison.Ordinal)) return TraitSource(buff, owner);
            if (buffSources.TryGetValue(id, out var kept)) return kept;
            var found = FindBuffSource(id, owner, buff.By);
            if (found.icon != null || found.name != null) buffSources[id] = found;
            return found;
        }

        static string SkillKey(SoulActiveSkillData skill) => string.IsNullOrEmpty(skill.SoulId) ? skill.name : skill.SoulId;

        static (Sprite icon, string name) FindBuffSource(string id, SoulCombatant owner, SoulCombatant by)
        {
            var supply = SoulSupplies.Get(id);
            if (supply != null) return (SoulIconSet.Ui(supply.Icon), supply.Name);
            if (id == "dungeon_blessing") return (SoulIconSet.Ui("buff"), "던전의 축복");
            foreach (var unit in new[] { by, owner })
            {
                if (unit == null) continue;
                foreach (var skill in unit.ActiveSkills())
                    if (skill != null && SkillKey(skill) == id) return (skill.Icon != null ? skill.Icon : SoulIconSet.Ui("skill"), skill.SkillName);
                foreach (var pattern in unit.Patterns())
                    if (pattern != null && pattern.Id == id) return (PatternIcon(pattern), pattern.Id);
            }
            var data = SoulCampaign.Current?.Data;
            if (data != null)
            {
                foreach (var skill in data.AllSkills)
                    if (skill != null && SkillKey(skill) == id) return (skill.Icon != null ? skill.Icon : SoulIconSet.Ui("skill"), skill.SkillName);
                foreach (var pattern in data.AllPatterns)
                    if (pattern != null && pattern.Id == id) return (PatternIcon(pattern), pattern.Id);
            }
            return (null, null);
        }


        // trait_* auras: the passive that carries the aura's stat — on the one who spreads it (By, the Guardian) or the
        // one it is on.
        static (Sprite icon, string name) TraitSource(SoulTimedBuff buff, SoulCombatant owner)
        {
            string id = buff.Id;
            StatType[] stats = id.StartsWith("trait_fury") ? new[] { StatType.DuelFocus, StatType.CrowdFury }
                : id.StartsWith("trait_dark") ? new[] { StatType.DarkSight }
                : id.StartsWith("trait_regen") ? new[] { StatType.RegenAura }
                : id.StartsWith("trait_aegis") ? new[] { StatType.GuardAura }
                : id.StartsWith("trait_defy") ? new[] { StatType.DefyRage, StatType.DeathDefy }
                : System.Array.Empty<StatType>();
            var spreader = buff.By ?? (id.StartsWith("trait_aegis") ? owner?.Guardian : null);
            foreach (var unit in new[] { spreader, owner })
            {
                if (unit == null) continue;
                foreach (var passive in unit.Passives())
                {
                    if (passive == null || passive.AlwaysBonuses == null) continue;
                    foreach (var bonus in passive.AlwaysBonuses)
                        if (bonus.Value > 0 && System.Array.IndexOf(stats, bonus.Stat) >= 0)
                            return (passive.Icon != null ? passive.Icon : SoulIconSet.Ui("passive"), passive.SkillName);
                }
            }
            return (null, buff.Source);
        }

        // More of it is worse (마법 효과 -40%, 저주, 무게 부하).
        public static bool IsPenalty(StatType id) => id == StatType.StaffBound || id == StatType.CursedHp || id == StatType.LoadRatio;

        // Stat numbers are whole numbers on screen (no decimals in the UI): shares as whole percents, and 행동 속도 —
        // a 0.5~2× multiplier — as one too (1.54 → 154%).
        static bool AsShare(StatType id) => IsRatio(id) || id == StatType.ActionSpeed;
        static float Whole(StatType id, float value) => Mathf.Round(AsShare(id) ? value * 100 : value);

        public static string Value(StatType id, float value)
        {
            if (IsCut(id) && value > 0) return Signed(id, value);
            float shown = Whole(id, value);
            return AsShare(id) ? $"{shown:0}%" : id == StatType.BodyWeight ? $"{shown:0}kg" : $"{shown:0}";
        }

        // A piece's stat as a list shows it (grade, material and quality leave long tails: whole numbers hide them).
        public static string Tidy(StatType id, float value) => Signed(id, value);

        public static string Signed(StatType id, float value)
        {
            if (IsCut(id)) value = -value;
            float shown = Whole(id, value);
            string text = shown == 0 ? "0" : shown.ToString("+0;-0");
            return AsShare(id) ? text + "%" : text;
        }

        // Tooltips keep the fine digits — up to two, trailing zeros dropped (1당 0.25%, 영혼 +12.5, 368): the reason a
        // number moves must not read as 0 there. Cards and lists stay whole (Value/Signed).
        static float Fine(StatType id, float value) => (float)System.Math.Round(AsShare(id) ? value * 100 : value, 2);

        public static string FineValue(StatType id, float value)
        {
            if (IsCut(id) && value > 0) return FineSigned(id, value);
            string text = Fine(id, value).ToString("0.##");
            return AsShare(id) ? text + "%" : id == StatType.BodyWeight ? text + "kg" : text;
        }

        public static string FineSigned(StatType id, float value)
        {
            if (IsCut(id)) value = -value;
            float shown = Fine(id, value);
            string text = shown == 0 ? "0" : shown.ToString("+0.##;-0.##");
            return AsShare(id) ? text + "%" : text;
        }

        // A change big enough to show a digit.
        public static bool Visible(StatType id, float change) => Whole(id, change) != 0;

        public static string Category(SoulPatternCategory category)
        {
            switch (category)
            {
                case SoulPatternCategory.Attack: return "공격";
                case SoulPatternCategory.Defense: return "방어";
                case SoulPatternCategory.Movement: return "이동";
                case SoulPatternCategory.Support: return "보조";
                case SoulPatternCategory.Chain: return "연계";
                default: return "조우";
            }
        }

        public static string Trigger(SoulTrigger trigger)
        {
            switch (trigger)
            {
                case SoulTrigger.Always: return "상시";
                case SoulTrigger.BattleStart: return "전투 시작";
                case SoulTrigger.Encounter: return "적 발견 시";
                case SoulTrigger.InRange: return "사거리 안";
                case SoulTrigger.LowHealth: return "HP 35% 이하";
                case SoulTrigger.OnHit: return "피격 시";
                case SoulTrigger.OnAttack: return "공격 시";
                case SoulTrigger.OnAttackLanded: return "명중 시";
                case SoulTrigger.OnKill: return "처치 시";
                case SoulTrigger.AllyHurt: return "아군 위기";
                case SoulTrigger.AllySupport: return "전투 중 아군 지원";
                case SoulTrigger.AllyFallen: return "아군 사망";
                default: return "마법 시전";
            }
        }

        public static string UpperDescription(StatType stat)
        {
            switch (stat)
            {
                case StatType.Strength: return "물리 공격력과 밀치기 강도, 무거운 무기의 효율을 올립니다.";
                case StatType.Vitality: return "최대 HP, 신체 상태이상 저항을 올리고 스태미나 재생을 조금 올립니다.";
                case StatType.Agility: return "행동 속도, 명중과 회피, 치명타 확률과 치명타 피해를 올립니다. 둔화에 버팁니다.";
                case StatType.Magic: return "마법 피해와 최대 MP, 마법 효과량을 올립니다.";
                case StatType.Will: return "공포·혼란·스턴·석화에 버티고 그 등급을 낮춥니다. 지쳐 쓰러지는 다운에도 버팁니다. 높을수록 강한 적의 위압감에 겁먹지 않습니다. 동료의 죽음이나 많은 처치를 겪으면 전투 후 성장합니다.";
                case StatType.Luck: return "치명타 확률을 조금 올립니다. 뭔가 좋은 게 나올지도...?";
                case StatType.Regeneration: return "HP와 스태미나 재생을 올립니다.";
                case StatType.Durability: return "방어력과 물리 내성, 위협도를 올립니다.";
                case StatType.AntiMagic: return "마법 내성을 올려 마법 피해를 줄입니다.";
                case StatType.Recovery: return "MP 회복 속도를 크게 올립니다.";
                default: return "";
            }
        }

        public static string LowerDescription(StatType stat)
        {
            switch (stat)
            {
                case StatType.DownResist: return "부상 2 이상에서 스태미나가 바닥났을 때 맞아도 넘어지지 않을 확률입니다. 넘어져도 그만큼 빨리 일어납니다. 정신력 1당 +1.5% (최대 75%).";
                case StatType.SpellPower: return "MP를 쓰는 스킬(공격 마법, 저주, 부여, 치유)의 효과에 곱해집니다. 특성·패시브·길드·장비로 오릅니다(마력은 스킬마다 수치에 이미 들어 있습니다). 지팡이·완드·성구는 그대로, 맨손은 80%, 다른 무기는 50%.";
                case StatType.MaxHp: return "0이 되면 쓰러집니다.";
                case StatType.MaxStamina: return "모든 행동(공격·방어·이동)이 소모합니다. 부족하면 회복을 기다립니다. HP가 넉넉한데 스태미나가 적으면 회피하지 않고 맞습니다.";
                case StatType.StaminaRegen: return $"초당 회복량입니다. 전투 중에는 {SoulDungeonSession.CombatStaminaRegen * 100:0}%, 휴식·야영 중에는 {SoulDungeonSession.RestStaminaRegen * 100:0}%만큼 회복됩니다.";
                case StatType.MpRegen: return "초당 MP 회복량입니다.";
                case StatType.HpRegen: return "초당 HP 회복량입니다.";
                case StatType.MaxMp: return "마법 시전과 일부 스킬이 소모합니다.";
                case StatType.Attack: return "물리 공격의 기본 피해에 더해집니다.";
                case StatType.Armor: return "받는 데미지를 % 감소시킵니다.";
                case StatType.ActionSpeed: return "공격·이동의 동작 시간을 줄입니다 (0.5~2배).";
                case StatType.MoveSpeed: return "초당 이동 칸 수입니다.";
                case StatType.Accuracy: return "공격을 상대가 늦게 알아챕니다. 기본 0.75를 넘는 만큼 상대의 반응이 늦어져 피하기 어렵습니다.";
                case StatType.Evasion: return "회피·구르기로 범위를 빠져나가는 속도가 빨라집니다.";
                case StatType.CritChance: return "공격과 마법이 치명타로 들어갈 확률입니다 (0~100%). 상태이상의 지속 피해는 치명타가 없습니다.";
                case StatType.CritDamage: return $"치명타가 들어갔을 때의 피해 배율입니다. 기본 {SoulCombat.CritMultiplier * 100:0}%에 보너스가 더해집니다.";
                case StatType.PhysicalResist: return "물리 피해를 비율로 줄입니다.";
                case StatType.MagicResist: return "마법 피해를 비율로 줄입니다.";
                case StatType.Threat: return "몬스터는 거리 ÷ 위협도가 가장 작은 용병을 노립니다. 위협·도발로 올릴 수 있습니다. 위협도가 높은 몬스터를 처음 보면 정신력이 모자란 용병은 공포에 빠집니다.";
                case StatType.BodyWeight: return "넉백 거리와 도약 충격파 발동 조건에 쓰입니다.";
                case StatType.KnockbackResist: return "밀려나는 거리를 줄입니다.";
                case StatType.PatternCostReduce: return "모든 행동의 스태미나 소모를 줄입니다 (최대 30%).";
                case StatType.ExecuteBonus: return "HP 35% 미만 적에게 근접 피해가 늘어납니다.";
                case StatType.FreePatternChance: return "행동할 때 이 확률로 스태미나를 쓰지 않습니다.";
                case StatType.RepeatCostReduce: return $"같은 공격을 연속으로 쓸 때마다 스태미나 소모가 이만큼 줄어듭니다 (최대 {SoulCombat.MaxRepeatStacks}회 누적).";
                case StatType.TirelessWalk: return "스태미나가 바닥났을 때 걷는 속도가 기본 50%에서 이만큼 더해집니다.";
                case StatType.LowHpCostReduce: return $"HP가 {SoulCombat.LowHealth * 100:0}% 아래일 때 스태미나 소모가 이만큼 줄어듭니다.";
                case StatType.FireAttack: return ElementAttackText("화염", $"1당 {Pct(1)} 확률로 화상을 입힙니다 ({SoulCombat.ElementBurnTime:0.#}초 동안 초당 이 수치의 {SoulCombat.ElementBurnShare * 100:0}%).");
                case StatType.ColdAttack: return ElementAttackText("냉기", $"1당 {Pct(1)} 확률로 냉기를 걸어 {SoulCombat.ElementChillTime:0.#}초 동안 행동과 이동이 느려집니다.");
                case StatType.LightningAttack: return ElementAttackText("번개", $"1당 {Pct(1)} 확률로 {SoulCombat.ElementStunTime:0.#}초 동안 기절시킵니다.");
                case StatType.EarthAttack: return ElementAttackText("대지", $"1당 {Pct(1)} 확률로 {SoulCombat.ElementSlowTime:0.#}초 동안 둔화를 겁니다.");
                case StatType.WindAttack: return ElementAttackText("바람", $"1당 {Pct(2)} 확률로 적을 {SoulCombat.ElementWindPush:0.#}칸 더 밀어냅니다.");
                case StatType.ToxicAttack: return ElementAttackText("독", $"1당 {Pct(1)} 확률로 {SoulCombat.ElementPoisonTime:0.#}초 동안 중독시킵니다.");
                case StatType.FireResist: return ElementResistText("화염");
                case StatType.ColdResist: return ElementResistText("냉기");
                case StatType.LightningResist: return ElementResistText("번개");
                case StatType.EarthResist: return ElementResistText("대지");
                case StatType.WindResist: return ElementResistText("바람");
                case StatType.ToxicResist: return ElementResistText("독");
                default: return "";
            }
        }

        static string Pct(int scale) => $"{SoulCombat.ElementStatusPerPoint * scale * 100:0.#}%";

        static string ElementAttackText(string element, string status)
            => $"물리 공격이 맞을 때마다 이 수치만큼 {element} 피해를 더합니다. 방어력에 깎이지 않고 치명타로 커지지도 않으며, 대상의 {element} 저항만큼 줄어듭니다. 마법 공격에는 붙지 않습니다. {status}";

        static string ElementResistText(string element)
            => $"{element} 피해를 비율로 줄입니다 (최대 {SoulCombat.MaxElementResist * 100:0}%). 무기의 {element} 공격과 {element} 스킬 모두 해당합니다.";

        // 속성 공격 at its current value: the added damage and the status it may bring.
        static void ElementEffectLines(List<SoulLine> lines, SoulCombatant unit, StatType stat)
        {
            if (stat != StatType.FireAttack && stat != StatType.ColdAttack && stat != StatType.LightningAttack
                && stat != StatType.EarthAttack && stat != StatType.WindAttack && stat != StatType.ToxicAttack) return;
            float value = unit.Stats.Total(stat);
            if (value <= 0) return;
            float chance = Mathf.Min(1, value * SoulCombat.ElementStatusPerPoint);
            string pct = $"{chance * 100:0.#}%";
            lines.Add(SoulLine.Title("효과"));
            lines.Add(new SoulLine(SoulSheetKit.StatIcon(stat), $"맞을 때마다 피해 {SoulUi.Colored($"+{value:0.##}", SoulUi.Good)}"));
            switch (stat)
            {
                case StatType.FireAttack:
                    lines.Add(new SoulLine(SoulIconSet.Status(SoulStatus.Burn), $"화상 확률 {pct} · {SoulCombat.ElementBurnTime:0.#}초 동안 초당 {value * SoulCombat.ElementBurnShare:0.##}")); break;
                case StatType.ColdAttack:
                    lines.Add(new SoulLine(SoulIconSet.Status(SoulStatus.Chill), $"냉기 확률 {pct} · {SoulCombat.ElementChillTime:0.#}초")); break;
                case StatType.LightningAttack:
                    lines.Add(new SoulLine(SoulIconSet.Status(SoulStatus.Stun), $"기절 확률 {pct} · {SoulCombat.ElementStunTime:0.#}초")); break;
                case StatType.EarthAttack:
                    lines.Add(new SoulLine(SoulIconSet.Status(SoulStatus.Slow), $"둔화 확률 {pct} · {SoulCombat.ElementSlowTime:0.#}초")); break;
                case StatType.ToxicAttack:
                    lines.Add(new SoulLine(SoulIconSet.Status(SoulStatus.Poison), $"중독 확률 {pct} · {SoulCombat.ElementPoisonTime:0.#}초 · 초당 최대 HP의 {SoulCombat.PoisonShare(1) * 100:0.#}%")); break;
                case StatType.WindAttack:
                    lines.Add(new SoulLine(SoulIconSet.Ui("knockback"), $"밀쳐내기 확률 {Mathf.Min(1, chance * 2) * 100:0.#}% · {SoulCombat.ElementWindPush:0.#}칸 더")); break;
            }
            lines.Add(new SoulLine(null, Small("상태이상은 대상의 내성만큼 확률과 시간이 줄어듭니다.")));
        }

        public static string SourceName(SoulMercenary hero, string key)
        {
            if (key == "mercenary:base") return "기본";
            if (key == "mercenary:growth") return "레벨 성장";
            if (key == "mercenary:level") return "레벨업 선택";
            if (key == "mercenary:mental") return "경험(정신력)";
            if (key == "timed:" + SoulCombat.StatusBuffId) return "상태이상";
            if (key == "mercenary:training") return "훈련";
            if (key == "mercenary:aptitude") return "자질";
            if (key == "buff:" + SoulCampaign.BlessingKey) return "성당의 축복";
            if (key == "buff:" + SoulCareer.LayerKey) return "파티의 경력 재능";
            if (key.StartsWith("buff:" + SoulCampaign.ElixirKey))
                return int.TryParse(key.Substring(5 + SoulCampaign.ElixirKey.Length), out int serial) && SoulCampaign.Current?.Recipe(serial) is SoulElixirRecipe recipe ? recipe.Name : "영약";
            if (key.StartsWith("race:")) return "종족";
            if (key.StartsWith("talent:"))
            {
                string id = key.Substring(7);
                foreach (var talent in hero.EffectiveTalents().Keys) if (talent != null && talent.Id == id) return "재능 · " + talent.Name;
                return "재능";
            }
            if (key.StartsWith("equipment:") && int.TryParse(key.Substring(10), out int e) && e < hero.Equipment.Count) return hero.Equipment[e].Name;
            if (key == "load") return "무게 비율";
            if (key == "cursed") return "저주";
            if (key == "timed:" + SoulFatigue.BuffId) return "피로";
            if (key.StartsWith("soul:") && int.TryParse(key.Substring(5), out int s) && s < hero.Souls.Count) return hero.Souls[s].OriginMonster + " 영혼";
            if (key.StartsWith("passive:"))
            {
                string id = key.Substring(8);
                foreach (var passive in hero.Passives()) if (passive.SoulId == id) return passive.SkillName;
                return id;
            }
            if (key.StartsWith("timed:")) return "버프 " + key.Substring(6);
            if (key == "buff:" + SoulCampaign.GuildStatsKey) return "길드 특성";
            if (key == "buff:" + SoulCampaign.FlagsKey) return "길드 깃발";
            if (key.StartsWith("buff:")) return "버프 " + key.Substring(5);
            if (key == "nature") return "성향 · " + SoulTemper.Name(hero.Nature);
            return key;
        }

        // 성향: what it does, the styles it prefers, the natures it gets on (or not) with — and with whom in its party.
        public static List<SoulLine> NatureLines(SoulMercenary hero, IEnumerable<SoulMercenary> party)
        {
            var nature = hero.Nature;
            var lines = new List<SoulLine> { new SoulLine(null, SoulTemper.Effect(nature)), SoulLine.Title("선호") };
            foreach (SoulStyleAxis axis in System.Enum.GetValues(typeof(SoulStyleAxis)))
                lines.Add(new SoulLine(StyleIcon(axis, SoulTemper.Preferred(nature, axis)), $"{SoulTemper.AxisName(axis)} · {SoulTemper.OptionName(axis, SoulTemper.Preferred(nature, axis))}"));
            lines.Add(SoulLine.Title("전투 버릇"));
            lines.Add(new SoulLine(null, SoulTemper.HabitText(nature)));
            var friends = SoulTemper.Bonds(nature, 1).ConvertAll(SoulTemper.Name);
            var rivals = SoulTemper.Bonds(nature, -1).ConvertAll(SoulTemper.Name);
            if (friends.Count + rivals.Count > 0) lines.Add(SoulLine.Title("궁합"));
            if (friends.Count > 0) lines.Add(new SoulLine(null, SoulUi.Colored("잘 맞음 ", SoulUi.Good) + string.Join(", ", friends)));
            if (rivals.Count > 0) lines.Add(new SoulLine(null, SoulUi.Colored("안 맞음 ", SoulUi.Bad) + string.Join(", ", rivals)));
            if (party != null)
                foreach (var other in party)
                {
                    if (other == hero) continue;
                    int bond = SoulTemper.Bond(nature, other.Nature);
                    if (bond != 0) lines.Add(new SoulLine(SoulIconSet.Ui("party"), $"{other.Name} ({SoulTemper.Name(other.Nature)}) " + SoulUi.Colored(bond > 0 ? "결의 +" : "결의 -", bond > 0 ? SoulUi.Good : SoulUi.Bad)));
                }
            return lines;
        }

        // 자질 in a line: 부상 최상 · 피로 하 · 성장성 중, the grades off the middle in green or red, 중 in white.
        public static string AptitudeText(SoulMercenary hero)
        {
            var parts = new List<string>();
            foreach (SoulAptitudeKind kind in System.Enum.GetValues(typeof(SoulAptitudeKind)))
            {
                int grade = hero.Aptitude[(int)kind];
                string name = SoulAptitude.GradeName(hero, kind);
                var color = grade == SoulAptitude.Middle ? Color.white : grade > SoulAptitude.Middle ? SoulUi.Good : SoulUi.Bad;
                parts.Add($"{SoulAptitude.KindName(kind)} {SoulUi.Colored(name, color)}");
            }
            return string.Join(" · ", parts);
        }

        public static Sprite StyleIcon(SoulStyleAxis axis, int value)
        {
            switch (axis)
            {
                case SoulStyleAxis.Defense: return SoulIconSet.Stat((SoulDefenseStyle)value == SoulDefenseStyle.Guard ? StatType.Armor : StatType.Evasion);
                case SoulStyleAxis.Attack: return (SoulAttackStyle)value == SoulAttackStyle.Skill ? SoulIconSet.Ui("skill") : (SoulAttackStyle)value == SoulAttackStyle.Basic ? SoulIconSet.Stat(StatType.Attack) : SoulIconSet.Ui("trigger");
                case SoulStyleAxis.Entry:
                    return (SoulEntryStyle)value == SoulEntryStyle.Rush ? SoulIconSet.Stat(StatType.MoveSpeed)
                        : (SoulEntryStyle)value == SoulEntryStyle.Probe ? SoulIconSet.Ui("trigger") : SoulIconSet.Ui("follow");
                case SoulStyleAxis.Engage:
                    switch ((SoulEngageStyle)value)
                    {
                        case SoulEngageStyle.HitAndRun: return SoulIconSet.Ui("cooldown");
                        case SoulEngageStyle.Counter: return SoulIconSet.Ui("pierce");
                        case SoulEngageStyle.Harass: return SoulIconSet.Ui("look");
                        default: return SoulIconSet.Ui("knockback");
                    }
                default:
                    switch ((SoulStance)value)
                    {
                        case SoulStance.Front: return SoulIconSet.Ui("leader");
                        case SoulStance.Flank: return SoulIconSet.Ui("leap");
                        case SoulStance.Middle: return SoulIconSet.Ui("party");
                        case SoulStance.Back: return SoulIconSet.Ui("range");
                        case SoulStance.Escort: return SoulIconSet.Stat(StatType.Armor);
                        default: return SoulIconSet.Ui("follow");
                    }
            }
        }

        // What a style does, and how quickly this mercenary decides in it (몰입: at once; else 머뭇거림 and mistakes).
        public static List<SoulLine> StyleLines(SoulMercenary hero, SoulStyleAxis axis, int value)
        {
            var lines = new List<SoulLine>();
            string does, pause;
            switch (axis)
            {
                case SoulStyleAxis.Defense:
                    bool guard = (SoulDefenseStyle)value == SoulDefenseStyle.Guard;
                    does = guard ? $"모르는 몬스터의 공격은 막고 버팀 (남은 HP의 {SoulTemper.BraveBlow * 100:0}% 미만)" : $"모르는 몬스터의 공격은 최대 HP의 {SoulTemper.UnknownBlow * 100:0}%만 넘어도 피함";
                    pause = "공격을 늦게 알아챔";
                    break;
                case SoulStyleAxis.Attack:
                    var attack = (SoulAttackStyle)value;
                    does = attack == SoulAttackStyle.Skill ? "스킬을 먼저 · MP를 아끼지 않음" : attack == SoulAttackStyle.Basic ? "평타를 먼저 · MP를 아낌" : "스킬과 평타를 고루";
                    pause = "공격마다 머뭇거림";
                    break;
                case SoulStyleAxis.Engage:
                    var habit = SoulTemper.Habit(hero);
                    switch ((SoulEngageStyle)value)
                    {
                        case SoulEngageStyle.HitAndRun:
                            does = $"{habit.Burst}번 치고 적의 사거리 밖으로 빠져 주시"; break;
                        case SoulEngageStyle.Counter:
                            does = $"사거리 끝에서 적의 공격을 기다렸다 피하고 빈틈에 {habit.Burst}번 반격"; break;
                        case SoulEngageStyle.Harass:
                            does = "주위를 돌다 적이 등을 보이거나 다른 이와 싸우면 공격"; break;
                        default: does = "붙어서 쉬지 않고 공격"; break;
                    }
                    if ((SoulEngageStyle)value != SoulEngageStyle.Press)
                    {
                        does += $"\n{SoulUi.Colored("버릇: " + habit.Text, SoulKit.NatureColor)}";
                        if (habit.Punish > 0) does += $"\n{SoulUi.Colored($"성향: 노린 공격 치명타 확률 +{habit.Punish * 100:0}%", SoulKit.NatureColor)}";
                    }
                    pause = "다시 들어갈 때마다 머뭇거림";
                    break;
                case SoulStyleAxis.Entry:
                    switch ((SoulEntryStyle)value)
                    {
                        case SoulEntryStyle.Rush:
                            does = $"{SoulDungeonSession.RushReach:0}칸 밖에서 이동 스킬(돌진·도약)로 파고듦 · 없으면 대시 (재사용 {SoulDungeonSession.RushCooldown:0}초)\n이동 스킬은 진입할 때를 위해 아낌"; break;
                        case SoulEntryStyle.Probe:
                            does = "적의 사거리 끝에서 멈춰 들어가는 척을 반복\n적이 헛손질하거나 등을 보이면 파고듦 · 다시 들어갈 땐 짧게"; break;
                        default: does = "그대로 걸어 들어감"; break;
                    }
                    if ((SoulEntryStyle)value == SoulEntryStyle.Probe)
                        does += $"\n{SoulUi.Colored("버릇: " + SoulTemper.Habit(hero).Text, SoulKit.NatureColor)}";
                    pause = "들어가기 전마다 머뭇거림";
                    break;
                default:
                    switch ((SoulStance)value)
                    {
                        case SoulStance.Front: does = "가장 먼저 적에게 붙음"; break;
                        case SoulStance.BehindTank: does = "전방이 붙을 때까지 뒤에서 대기"; break;
                        case SoulStance.Flank: does = "적의 측면으로 돌아 들어감"; break;
                        case SoulStance.Middle: does = "전열과 후열 사이 · 원거리면 가까이서 사격"; break;
                        case SoulStance.Back: does = "원거리면 거리 유지 · 근접이면 후방 경계"; break;
                        default: does = "위협받는 후열 아군 앞을 막음"; break;
                    }
                    pause = "자리를 옮길 때마다 머뭇거림";
                    break;
            }
            lines.Add(new SoulLine(null, does));
            if (axis == SoulStyleAxis.Defense) lines.Add(new SoulLine(null, $"반응 +{SoulTemper.ReactStyle(hero, value) * 100:0}%"));
            float practice = SoulTemper.Practice(hero, axis, value), hesitation = SoulTemper.Hesitation(hero, axis, value), slip = SoulTemper.SlipChance(hero, axis, value);
            if (practice >= 1)
            {
                lines.Add(SoulLine.Title(value == SoulTemper.Preferred(hero.Nature, axis) ? "몰입 · 선호" : "몰입 · 능숙"));
                lines.Add(new SoulLine(null, "망설임 없이 바로 판단"));
            }
            else
            {
                lines.Add(SoulLine.Title($"숙련 {practice * 100:0}%"));
                lines.Add(new SoulLine(null, $"{pause} {hesitation:0.00}초"));
                if (slip > 0) lines.Add(new SoulLine(null, (axis == SoulStyleAxis.Defense ? "막기 늦음 " : "헛손질 ") + $"{slip * 100:0}%"));
                lines.Add(new SoulLine(null, SoulUi.Colored($"전투 {SoulTemper.ProficientTime * (1 - practice) / SoulAptitude.GrowthScale(hero) / 60:0}분 더 쓰면 능숙", SoulUi.SubText)));
            }
            if (axis == SoulStyleAxis.Defense && (SoulDefenseStyle)value == SoulDefenseStyle.Guard && !SoulTemper.CanGuard(hero))
                lines.Add(new SoulLine(SoulIconSet.Ui("lock"), SoulUi.Colored("막기 기술 없음", SoulUi.Bad)));
            return lines;
        }

        // The stat tooltip's short 구성: sources folded into a handful of groups.
        static string SourceGroup(string key)
        {
            if (key == "mercenary:base" || key == "mercenary:aptitude" || key.StartsWith("race:") || key == "nature") return "기본";
            if (key == "mercenary:growth" || key == "mercenary:level") return "레벨";
            if (key == "mercenary:training") return "훈련";
            if (key.StartsWith("equipment:")) return "장비";
            if (key.StartsWith("soul:")) return "영혼";
            if (key == "buff:" + SoulCampaign.GuildStatsKey) return "길드";
            if (key == "buff:" + SoulCampaign.FlagsKey) return "깃발";
            if (key == "buff:" + SoulCareer.LayerKey) return "경력";
            if (key.StartsWith("passive:")) return "패시브";
            if (key.StartsWith("talent:")) return "재능";
            return "기타";
        }

        static Sprite SourceIcon(string key)
        {
            if (key.StartsWith("soul:")) return SoulIconSet.Ui("soul");
            if (key.StartsWith("equipment:")) return SoulIconSet.Ui("equipment");
            if (key.StartsWith("race:")) return SoulIconSet.Ui("race");
            if (key == "mercenary:level" || key == "mercenary:growth") return SoulIconSet.Ui("level");
            if (key == "mercenary:mental") return SoulIconSet.Stat(StatType.Will);
            if (key.StartsWith("passive:") || key.StartsWith("timed:")) return SoulIconSet.Ui("passive");
            return SoulIconSet.Ui("base");
        }

        // Upper stat tooltip in three separate blocks so "where the number comes from" never mixes with
        // "what the number does": 구성 (sources that add up to the total) · 오르는 상세 스탯 · 쓰는 기술.
        public static List<SoulLine> UpperTooltip(SoulMercenary hero, StatType stat, SoulStatRules rules)
        {
            string name = StatName(rules, stat);
            float total = hero.Stats.Total(stat);
            var lines = new List<SoulLine> { new SoulLine(null, UpperDescription(stat)) };

            // where it comes from, folded into a few groups on one line: 기본 10 · 레벨 +18 · 장비 +1 · 영혼 +12.5
            var groups = new List<(string Name, float Amount)>();
            foreach (string key in hero.Stats.Upper.GetKeys())
            {
                float amount = hero.Stats.Upper.GetLayer(key, stat);
                if (amount == 0) continue;
                string group = SourceGroup(key);
                int at = groups.FindIndex(g => g.Name == group);
                if (at < 0) groups.Add((group, amount));
                else groups[at] = (group, groups[at].Amount + amount);
            }
            var parts = new List<string>();
            for (int i = 0; i < groups.Count; i++)
                parts.Add($"{groups[i].Name} {SoulUi.Colored(i == 0 ? $"{groups[i].Amount:0.#}" : $"{groups[i].Amount:+0.#;-0.#}", Color.white)}");
            if (parts.Count > 0) lines.Add(new SoulLine(null, Small(string.Join(" · ", parts))));

            lines.Add(SoulLine.Title($"{name} {total:0.#}로 오르는 상세 스탯"));
            int effects = 0;
            foreach (var conversion in SoulStatRules.Effective(rules))
            {
                if (conversion.Formula == null) continue;
                foreach (var term in conversion.Formula.Terms)
                {
                    if (term.Stat != stat || term.Factor == 0) continue;
                    effects++;
                    lines.Add(new SoulLine(SoulIconSet.Stat(conversion.Output),
                        $"{SoulStatRules.CombatName(conversion.Output)} {SoulUi.Colored(FineSigned(conversion.Output, total * term.Factor), SoulUi.Good)}" +
                        Small($"  (1당 {FineSigned(conversion.Output, term.Factor)})")));
                }
            }
            if (effects == 0) lines.Add(new SoulLine(null, "직접 올리는 상세 스탯은 없습니다. 아래 스킬의 계산식에 쓰입니다."));

            var users = SkillsUsing(hero, stat);
            if (users.Count > 0)
            {
                lines.Add(SoulLine.Title($"{name}을(를) 쓰는 스킬"));
                lines.Add(new SoulLine(null, string.Join(", ", users)));
            }
            return lines;
        }

        // Patterns and skills whose formulas read this stat — the reason to raise it beyond the derived stats.
        static List<string> SkillsUsing(SoulMercenary hero, StatType stat)
        {
            var names = new List<string>();
            foreach (var pattern in hero.Patterns())
                if (Uses(pattern.Damage, stat) || Uses(pattern.Pierce, stat) || (pattern.Status != null && (Uses(pattern.Status.Chance, stat) || Uses(pattern.Status.Duration, stat))))
                    names.Add(pattern.Id);
            foreach (var skill in hero.ActiveSkills())
                if (Uses(skill.Damage, stat) || Uses(skill.Heal, stat) || Uses(skill.Radius, stat) || Uses(skill.Duration, stat) || System.Array.Exists(skill.SelfBuffs, buff => Uses(buff.Amount, stat)))
                    names.Add(skill.SkillName);
            foreach (var passive in hero.Passives())
                if (Uses(passive.Damage, stat) || Uses(passive.Heal, stat)) names.Add(passive.SkillName);
            return names;
        }

        static bool Uses(SoulValue value, StatType stat)
            => value != null && value.Terms != null && System.Array.Exists(value.Terms, term => term.Stat == stat && term.Factor != 0);

        // The number the combat actually uses (speeds are clamped and slowed by chill).
        // 마법 위력 shows as the whole multiplier with the weapon in hand (136% · with a bow 68%).
        public static float CombatValue(SoulCombatant unit, StatType stat)
            => stat == StatType.ActionSpeed ? SoulCombat.ActionSpeed(unit) : stat == StatType.MoveSpeed ? SoulCombat.MoveSpeed(unit)
                : stat == StatType.SpellPower ? SoulSkillUsePolicy.SpellPower(unit)
                : stat == StatType.CritChance ? Mathf.Clamp01(unit.Stats.Total(stat))
                : stat == StatType.CritDamage ? SoulCombat.CritScale(unit) : unit.Stats.Total(stat); // 치명타 피해: the whole multiplier (150% + bonus)

        static string CombatSource(SoulCombatant unit, string key)
        {
            switch (key)
            {
                case "wounds": return unit is SoulMercenary hurt ? $"부상 {hurt.Wounds}개 (개당 −{SoulMercenary.WoundHpLock * 100:0}%)" : "부상";
                case "cursed": return "저주";
                case "load": return "짐 무게";
                case "floor": return "층 보정";
                case "enrage": return "광폭화";
                case "monster:stamina": return "몬스터 보정";
                default: return unit is SoulMercenary hero ? SourceName(hero, key) : key;
            }
        }

        // Detail stat tooltip: description, then the calculation line by line, then the result.
        public static List<SoulLine> CombatTooltip(SoulCombatant unit, StatType stat, SoulStatRules rules)
        {
            var lines = new List<SoulLine>();
            string description = LowerDescription(stat);
            if (!string.IsNullOrEmpty(description)) lines.Add(new SoulLine(null, description));
            lines.Add(SoulLine.Title("계산"));
            if (stat == StatType.CritDamage) lines.Add(new SoulLine(SoulIconSet.Ui("base"), $"기본  {FineValue(stat, SoulCombat.CritMultiplier)}"));
            // the base as the build holds it: the formula's flat part plus the mercenary HP bonus folded into it (×1.25, +1.5% a level)
            float baseValue = unit.Stats.Combat.GetLayer("conversion:base", stat);
            if (Mathf.Abs(baseValue) >= .001f) lines.Add(new SoulLine(SoulIconSet.Ui("base"), $"기본  {FineSigned(stat, baseValue)}"));
            foreach (var conversion in SoulStatRules.Effective(rules))
            {
                if (conversion.Output != stat || conversion.Formula == null) continue;
                foreach (var term in conversion.Formula.Terms)
                {
                    if (term.Factor == 0) continue;
                    float upper = unit.Stats.Total(term.Stat);
                    lines.Add(new SoulLine(SoulIconSet.Stat(term.Stat), $"{Colored(rules, term.Stat)} {upper:0.#}  → {SoulUi.Colored(FineSigned(stat, upper * term.Factor), SoulUi.Good)}"));
                }
            }
            // bonuses that name this stat directly (race, equipment, souls, passives)
            foreach (string key in unit.Stats.Upper.GetKeys())
            {
                float amount = unit.Stats.Upper.GetLayer(key, stat);
                if (amount == 0) continue;
                string source = unit is SoulMercenary hero ? SourceName(hero, key) : key;
                lines.Add(new SoulLine(SourceIcon(key), $"{source}  {SoulUi.Colored(FineSigned(stat, amount), SoulUi.Good)}"));
            }
            // what only the combat layer changes: wounds locking HP, a curse, the load, a boss's floor and rage
            var upperKeys = new HashSet<string>(unit.Stats.Upper.GetKeys());
            foreach (string key in unit.Stats.Combat.GetKeys())
            {
                if (upperKeys.Contains(key) || key.StartsWith("conversion:") || key.StartsWith("timed:") || key == "body") continue;
                float amount = unit.Stats.Combat.GetLayer(key, stat);
                if (Mathf.Abs(amount) < .001f) continue;
                lines.Add(new SoulLine(SoulIconSet.Ui("buff"), $"{CombatSource(unit, key)}  {SoulUi.Colored(FineSigned(stat, amount), amount < 0 ? SoulUi.Bad : SoulUi.Good)}"));
            }
            if (stat == StatType.BodyWeight) lines.Add(new SoulLine(SoulIconSet.Ui("race"), "종족 몸무게 × 영혼의 몸무게 배율"));
            if (stat == StatType.SpellPower)
            {
                float focus = SoulSkillUsePolicy.Focus(unit);
                string hand = focus >= 1 ? "마법 도구" : focus >= SoulSkillUsePolicy.BareHandsFocus ? "맨손" : "다른 무기";
                lines.Add(new SoulLine(SoulIconSet.Ui("equipment"), $"손에 든 것: {hand}  ×{focus * 100:0}%" + (focus < 1 ? "  " + SoulUi.Colored("(지팡이·완드·성구가 아니면 마법이 약해집니다)", SoulUi.Bad) : "")));
            }
            foreach (var buff in unit.TimedBuffs)
                foreach (var bonus in buff.Bonuses)
                    if (bonus.Stat == stat)
                        lines.Add(buff.Id == SoulCombat.StatusBuffId
                            ? new SoulLine(SoulIconSet.Ui("buff"), $"상태이상  {SoulUi.Colored(FineSigned(stat, bonus.Value), SoulUi.Bad)}")
                            : IsDebuff(buff) ? new SoulLine(BuffIcon(buff, unit), $"{BuffName(buff, unit)}  {SoulUi.Colored(FineSigned(stat, bonus.Value), SoulUi.Bad)}{BuffTime(buff)}")
                            : new SoulLine(BuffIcon(buff, unit), $"{BuffName(buff, unit)}  {SoulUi.Colored(FineSigned(stat, bonus.Value), SoulUi.Good)}{BuffTime(buff)}"));
            if ((stat == StatType.ActionSpeed || stat == StatType.MoveSpeed) && unit.Has(SoulStatus.Chill))
                lines.Add(new SoulLine(SoulIconSet.Status(SoulStatus.Chill), $"냉기  {(SoulCombat.ChillSlow - 1) * 100:0}%"));
            if (stat == StatType.ActionSpeed) lines.Add(new SoulLine(null, "0.5 ~ 2 사이로 제한됩니다."));
            if (stat == StatType.CritChance) lines.Add(new SoulLine(null, "0 ~ 100% 사이로 제한됩니다."));
            lines.Add(new SoulLine(null, $"최종  {SoulUi.Colored(FineValue(stat, CombatValue(unit, stat)), SoulUi.Accent)}"));
            ElementEffectLines(lines, unit, stat);
            return lines;
        }

        // ── skills ───────────────────────────────────────────────

        public static string School(SoulDamageSchool school)
            => school == SoulDamageSchool.Physical ? "물리" : school == SoulDamageSchool.Magic ? "마법" : "고정";

        public static string Kind(SoulDamageKind kind)
        {
            switch (kind)
            {
                case SoulDamageKind.Slash: return "베기";
                case SoulDamageKind.Impact: return "충격";
                case SoulDamageKind.Pierce: return "찌르기";
                case SoulDamageKind.Wind: return "바람";
                case SoulDamageKind.Stone: return "대지";
                case SoulDamageKind.Fire: return "화염";
                case SoulDamageKind.Lightning: return "번개";
                case SoulDamageKind.Cold: return "냉기";
                case SoulDamageKind.Arcane: return "비전";
                case SoulDamageKind.Bleed: return "출혈";
                case SoulDamageKind.Poison: return "독";
                case SoulDamageKind.Burn: return "화상";
                default: return "동상";
            }
        }

        public static bool Has(SoulValue value) => value != null && (value.Flat != 0 || (value.Terms != null && value.Terms.Length > 0));

        // "15.2 (3 + 근력×160%)": the evaluated number first, the formula after it in small print.
        public static string Formula(SoulValue value, SoulStatRules rules, UnitStat stats, string suffix = "")
        {
            var parts = new List<string>();
            if (value.Flat != 0 || value.Terms.Length == 0) parts.Add($"{value.Flat:0.##}");
            foreach (var term in value.Terms)
                parts.Add(SoulUi.Colored($"{StatName(rules, term.Stat)}×{term.Factor * 100:0.#}%", StatColor(rules, term.Stat)));
            string result = Big($"{value.Evaluate(stats):0.#}{suffix}");
            return value.Terms.Length == 0 ? result : result + Small($"  ({string.Join(" + ", parts)})");
        }

        // What a value is made of: "2 + 공격력×80%" (stat names in their colours). scale: a skill level's share, on the base and every factor.
        public static string FormulaParts(SoulValue value, SoulStatRules rules, float scale = 1)
        {
            var parts = new List<string>();
            if (value.Flat != 0 || value.Terms.Length == 0) parts.Add($"{value.Flat * scale:0.##}");
            foreach (var term in value.Terms)
                parts.Add(SoulUi.Colored($"{StatName(rules, term.Stat)}×{term.Factor * scale * 100:0.#}%", StatColor(rules, term.Stat)));
            return string.Join(" + ", parts);
        }

        // A 0–1 chance and how it is made: "37%  (25% + 마력×1%)".
        public static string PercentFormula(SoulValue value, SoulStatRules rules, UnitStat stats)
        {
            var parts = new List<string>();
            if (value.Flat != 0 || value.Terms.Length == 0) parts.Add($"{value.Flat * 100:0.#}%");
            foreach (var term in value.Terms)
                parts.Add(SoulUi.Colored($"{StatName(rules, term.Stat)}×{term.Factor * 100:0.#}%", StatColor(rules, term.Stat)));
            string result = SoulUi.Colored(stats != null ? $"{Mathf.Clamp01(value.Evaluate(stats)) * 100:0.#}%" : "", Color.white);
            return value.Terms.Length == 0 ? result : result + Small($"  ({string.Join(" + ", parts)})");
        }

        public static string Small(string text) => $"<size=26><color=#{SoulUi.Hex(SoulUi.SubText)}>{text}</color></size>";

        // The number a line is about (damage, healing), bold and a size up.
        public static string Big(string text) => $"<b><size=120%>{text}</size></b>";

        // What using it takes: its price (the first resource shown as the line's icon), 동작 (how long it keeps the user
        // busy before the next action, wind-up included) and 재사용 (until it can be used again). One line on a card;
        // in a tooltip the price over the times, opposite the name.
        public static SoulLine UseLine(float stamina, float mana, float hpShare, float action, float cooldown)
        {
            var price = new List<string>();
            if (stamina > 0) price.Add($"{stamina:0.#}");
            if (mana > 0) price.Add(stamina > 0 ? $"MP {mana:0.#}" : $"{mana:0.#}");
            if (hpShare > 0) price.Add(stamina > 0 || mana > 0 ? $"HP {hpShare * 100:0}%" : $"{hpShare * 100:0}%");
            var times = new List<string> { $"동작 {action:0.##}초" };
            if (cooldown > 0) times.Add($"재사용 {cooldown:0.#}초");
            var icon = stamina > 0 ? SoulIconSet.Stat(StatType.MaxStamina) : mana > 0 ? SoulIconSet.Stat(StatType.MaxMp)
                : hpShare > 0 ? SoulIconSet.Stat(StatType.MaxHp) : SoulIconSet.Ui("cooldown");
            var all = new List<string>(price);
            all.AddRange(times);
            return new SoulLine(icon, string.Join(" · ", all)) { Price = string.Join(" · ", price), Times = string.Join(" · ", times) };
        }

        public static SoulLine SkillUse(SoulCombatant unit, SoulActiveSkillData skill)
        {
            SoulSkillUsePolicy.Costs(unit, skill, out float stamina, out float mana);
            var boost = unit.Boost(skill);
            return UseLine(stamina, mana, skill.HpCost, SoulSkillUsePolicy.ActionTime(skill) / (SoulCombat.ActionSpeed(unit) * boost.SpeedScale),
                skill.Cooldown * (1 - Mathf.Clamp(unit.Stats.Total(StatType.SkillCooldownReduce), 0, .6f)) * boost.CooldownScale);
        }

        public static string SkillTitle(SoulCombatant unit, SoulActiveSkillData skill) => $"{skill.SkillName}  <size=24>Lv.{SoulSkillUsePolicy.Level(unit, skill)} · {skill.GradeName} · {SkillKind(skill)}</size>";

        // What a skill counts as for gear options: 일반 공격 (연마의), 마법 (비전의, MP spells) or 스킬.
        public static string SkillKind(SoulActiveSkillData skill) => skill.Basic ? "일반 공격" : SoulSkillUsePolicy.Magical(skill) ? "마법" : "스킬";
        public static string PassiveTitle(SoulPassiveSkillData passive) => $"{passive.SkillName}  <size=24>{passive.GradeName}</size>";
        // With its owner's level of it (a soul passive rises with the soul).
        public static string PassiveTitle(SoulCombatant unit, SoulPassiveSkillData passive)
            => unit == null ? PassiveTitle(passive) : $"{passive.SkillName}  <size=24>Lv.{PassiveShownLevel(unit, passive)} · {passive.GradeName}</size>";
        // A growth passive (영혼 포식, 용혈) shows the level its stacks built; any other its own level.
        public static int PassiveShownLevel(SoulCombatant unit, SoulPassiveSkillData passive)
            => passive.Growth != SoulGrowthKind.None && unit is SoulMercenary hero ? SoulJobGrowth.Level(hero, passive.Growth) : unit.PassiveLevel(passive);
        public static string PatternTitle(SoulPatternData pattern) => $"{pattern.Id}  <size=24>{Category(pattern.Category)}</size>";

        // A skill's number as it lands — the formula times the skill's power (its level, spell power for a spell,
        // 화염 집중 for fire) — and what it is made of: "18.2  (3 + 근력×160%) × 120% Lv.2·마법 위력". stat: a buff on
        // that stat, shown signed (a share as %).
        static string SkillValue(SoulCombatant unit, SoulActiveSkillData skill, SoulValue value, SoulStatRules rules, UnitStat stats, StatType? stat = null)
        {
            bool support = value != skill.Damage; // heals, barriers, buffs: 치유·강화 효과
            float power = support ? SoulSkillUsePolicy.SupportPower(unit, skill) : SoulSkillUsePolicy.Power(unit, skill);
            float amount = value.Evaluate(stats) * power;
            bool ratio = stat.HasValue && IsRatio(stat.Value);
            string shown = stat.HasValue ? SoulUi.Colored(FineSigned(stat.Value, amount), SoulUi.Good) : Big($"{amount:0.#}");
            var tail = new List<string>();
            // the skill's level raises the base and every stat factor alike: shown inside the formula, the rest after it
            float level = SoulSkillUsePolicy.LevelScale(unit, skill, support), rest = power / level;
            if (value.Terms.Length > 0) tail.Add($"({Terms(value, rules, ratio, level)})");
            if (Mathf.Abs(rest - 1) >= .005f) tail.Add($"× {rest * 100:0}% {PowerReasons(unit, skill, rules, support)}");
            return tail.Count == 0 ? shown : shown + Small("  " + string.Join(" ", tail));
        }

        // A buff's length: a spell's lasts longer with spell power (half as fast as the power grows).
        static string BuffDuration(SoulCombatant unit, SoulActiveSkillData skill, SoulStatRules rules, UnitStat stats)
        {
            float scale = SoulSkillUsePolicy.Magical(skill) ? SoulSkillUsePolicy.DurationScale(SoulSkillUsePolicy.SpellPower(unit)) : 1;
            string shown = SoulUi.Colored($"{skill.Duration.Evaluate(stats) * scale:0.#}초", Color.white);
            var tail = new List<string>();
            if (skill.Duration.Terms.Length > 0) tail.Add($"({Terms(skill.Duration, rules, false)})");
            if (Mathf.Abs(scale - 1) >= .005f) tail.Add($"× {scale * 100:0}% {SoulUi.Colored("마법 위력", StatColor(rules, StatType.Magic))}");
            return tail.Count == 0 ? shown : shown + Small("  " + string.Join(" ", tail));
        }

        static string Terms(SoulValue value, SoulStatRules rules, bool ratio, float scale = 1)
        {
            var parts = new List<string>();
            if (value.Flat != 0 || value.Terms.Length == 0) parts.Add(ratio ? $"{value.Flat * scale * 100:0.#}%" : $"{value.Flat * scale:0.##}");
            foreach (var term in value.Terms)
                parts.Add(SoulUi.Colored($"{StatName(rules, term.Stat)}×{term.Factor * scale * 100:0.##}%", StatColor(rules, term.Stat)));
            return string.Join(" + ", parts);
        }

        static string PowerReasons(SoulCombatant unit, SoulActiveSkillData skill, SoulStatRules rules, bool support)
        {
            var why = new List<string>(); // (its level is in the formula itself)
            var boost = unit.Boost(skill);
            if (Mathf.Abs((support ? boost.Support : boost.Damage)) >= .005f) why.Add("재능");
            if (SoulSkillUsePolicy.Magical(skill)) why.Add(SoulUi.Colored("마법 위력", StatColor(rules, StatType.Magic)));
            if ((skill.DamageKind == SoulDamageKind.Fire || skill.DamageKind == SoulDamageKind.Burn) && unit.Stats.Total(StatType.FireFocus) > 0) why.Add("화염 집중");
            return string.Join("·", why);
        }

        // The stats a skill grows with: those in its numbers (damage, healing, barrier, buffs, duration), 마력 first
        // for a spell (spell power); three at most.
        public static List<StatType> SkillStats(SoulActiveSkillData skill)
        {
            var list = new List<StatType>();
            if (SoulSkillUsePolicy.Magical(skill)) list.Add(StatType.Magic);
            void Add(SoulValue value)
            {
                if (value == null || value.Terms == null) return;
                foreach (var term in value.Terms) if (!list.Contains(term.Stat)) list.Add(term.Stat);
            }
            Add(skill.Damage);
            Add(skill.Heal);
            Add(skill.Barrier);
            if (skill.SelfBuffs != null) foreach (var buff in skill.SelfBuffs) Add(buff.Amount);
            Add(skill.Duration);
            if (skill.Motion != null) // an action skill (베기, 독화살 …): its action's numbers (공격력 most of the time)
            {
                Add(skill.Motion.Damage);
                Add(skill.Motion.Heal);
                if (skill.Motion.Buffs != null) foreach (var buff in skill.Motion.Buffs) Add(buff.Amount);
            }
            if (list.Count > 3) list.RemoveRange(3, list.Count - 3);
            return list;
        }

        // The one number a skill is about, as it lands for this unit: "피해 10.2", "회복 12", "보호막 30" (null: none).
        public static string SkillAmount(SoulCombatant unit, SoulActiveSkillData skill)
        {
            var stats = unit.Stats.Combat;
            var motion = skill.Motion;
            if (motion == null && skill.Basic && unit is SoulMercenary wielder) motion = wielder.Equipped(SoulEquipSlot.MainHand)?.BasicAttack;
            if (motion != null)
            {
                float scale = skill.Motion == null ? SoulDungeonSession.BasicAttackScale : unit.Boost(motion).DamageScale;
                if (Has(motion.Damage)) return $"피해 {motion.Damage.Evaluate(stats) * scale:0.#}";
                if (motion.Heals && motion.HealRatio <= 0) return $"회복 {motion.Heal.Evaluate(stats):0.#}";
                return null;
            }
            float power = SoulSkillUsePolicy.Power(unit, skill), support = SoulSkillUsePolicy.SupportPower(unit, skill);
            if (Has(skill.Damage)) return $"피해 {skill.Damage.Evaluate(stats) * power:0.#}";
            if (Has(skill.Heal)) return $"회복 {skill.Heal.Evaluate(stats) * support:0.#}";
            if (Has(skill.Barrier)) return $"보호막 {skill.Barrier.Evaluate(stats) * support:0.#}";
            return null;
        }

        // Every line a player needs to understand an active skill: its price (title), what it is (the description with
        // its shape in a few words), what it does. No 발동 conditions, no wind-ups or widths: those are the AI's business.
        public static List<SoulLine> SkillLines(SoulCombatant unit, SoulActiveSkillData skill, SoulStatRules rules)
        {
            var stats = unit.Stats.Combat;
            var lines = new List<SoulLine>();
            // an action skill (베기, 기도 …): what the action does — an untrained swing is the weapon's own, weaker
            var motion = skill.Motion;
            if (motion == null && skill.Basic && unit is SoulMercenary wielder) motion = wielder.Equipped(SoulEquipSlot.MainHand)?.BasicAttack;
            string shape = motion != null ? PatternShape(motion) : SkillShape(unit, skill, stats);
            string about = (skill.Description ?? "") + (shape != null ? $"  {SoulUi.Colored($"[{shape}]", SoulUi.Accent)}" : "");
            if (about.Trim().Length > 0) lines.Add(new SoulLine(null, about.Trim()));
            lines.AddRange(SkillInfoLines(unit, skill));
            if (motion != null && unit is SoulMercenary doer)
            {
                if (skill.Motion == null) lines.Add(new SoulLine(SoulIconSet.Stat(StatType.Attack), $"위력 {SoulDungeonSession.BasicAttackScale * 100:0}%"));
                lines.AddRange(SoulMercenaryPopup.PatternTooltip(doer, motion, rules, false, skill.Motion != null ? SoulSkillUsePolicy.LevelScale(unit, skill) : 1));
                AddBoostLine(lines, unit, skill);
                return lines;
            }

            lines.Add(SkillUse(unit, skill));
            lines.Add(SoulLine.Title("효과"));
            if (skill.LeapToTarget && unit.Stats.Weight < skill.WeightThreshold)
                lines.Add(new SoulLine(SoulIconSet.Stat(StatType.BodyWeight), SoulUi.Colored($"몸무게 {skill.WeightThreshold:0}kg부터 충격파 (현재 {unit.Stats.Weight:0.#}kg)", SoulUi.Bad)));
            if (skill.Chain > 0)
                lines.Add(new SoulLine(SoulIconSet.Ui("range"), $"{skill.Chain}번 튕김 · 튕길 때마다 {(1 - SoulDungeonSession.ChainFalloff) * 100:0}% 약해짐"));
            if (Has(skill.Damage))
                lines.Add(new SoulLine(SoulIconSet.Stat(StatType.Attack), $"{School(skill.DamageSchool)}·{Kind(skill.DamageKind)} 피해 {SkillValue(unit, skill, skill.Damage, rules, stats)}"
                    + (skill.Field != SoulFieldKind.None && skill.Field != SoulFieldKind.Trap && skill.Field != SoulFieldKind.Spirit ? Small(" (1초마다)") : "")));
            if (skill.Knockback > 0) lines.Add(new SoulLine(SoulIconSet.Ui("knockback"), $"넉백 {skill.Knockback:0.#}칸"));
            if (skill.KnockDown > 0) lines.Add(new SoulLine(SoulIconSet.Ui("knockback"),
                $"넘어뜨림 {skill.KnockDown * 100:0}% · {(skill.KnockDownTime > 0 ? skill.KnockDownTime : SoulCombat.DefaultKnockDownTime):0.#}초"));
            if (skill.Trigger == SoulTrigger.AllySupport && skill.Imbue != null && skill.Imbue.Kind != SoulStatus.None)
            {
                lines.Add(new SoulLine(SoulIconSet.Ui("buff"), $"주변 아군의 공격에 {Formula(skill.Duration, rules, stats, "초")} 동안 속성 부여"));
                lines.Add(StatusLine(skill.Imbue, stats));
            }
            if (skill.Minions != null && skill.Minions.Length > 0)
            {
                var names = new List<string>();
                foreach (var raised in skill.Minions) if (raised != null) names.Add(raised.DisplayName);
                lines.Add(new SoulLine(SoulIconSet.Ui("party"), $"{string.Join(" · ", names)} 소환 · {Formula(skill.Duration, rules, stats, "초")} 동안 곁에서 싸웁니다"));
            }
            if (skill.ReviveRatio > 0) lines.Add(new SoulLine(SoulIconSet.Stat(StatType.MaxHp), $"{(skill.Mass ? "쓰러진 아군 모두를" : "쓰러진 아군을")} 최대 HP {skill.ReviveRatio * 100:0}%로 되살립니다"));
            if (skill.OncePerFloor) lines.Add(new SoulLine(SoulIconSet.Ui("cooldown"), "한 층에 한 번만 쓸 수 있습니다"));
            if (skill.DrainMana) lines.Add(new SoulLine(SoulIconSet.Stat(StatType.MaxMp), "남은 MP를 모두 쏟아붓습니다 — 더 쓴 MP만큼 피해가 커집니다"));
            if (skill.GuardShare > 0) lines.Add(new SoulLine(SoulIconSet.Stat(StatType.Armor), $"효과가 있는 동안 주변 아군이 받는 피해의 {skill.GuardShare * 100:0}%를 대신 받습니다"));
            if (skill.Cleanse) lines.Add(new SoulLine(SoulIconSet.Status(SoulStatus.Poison), "대상의 상태이상을 모두 없앱니다"));
            if (skill.Shortcut) lines.Add(new SoulLine(SoulIconSet.Ui("map"), "살아 있는 파티 전원이 가장 가까운 나가는 곳 옆으로 이동합니다"));
            if (skill.Extra != null && skill.Extra.Kind != SoulStatus.None) lines.Add(StatusLine(skill.Extra, stats));
            if (skill.Pull > 0) lines.Add(new SoulLine(SoulIconSet.Ui("knockback"), $"맞은 적을 {skill.Pull:0.#}칸 끌어당깁니다"));
            if (skill.Drain > 0) lines.Add(new SoulLine(SoulIconSet.Stat(StatType.LifeSteal), $"준 피해의 {skill.Drain * 100:0}%만큼 HP 회복"));
            if (skill.Sap > 0) lines.Add(new SoulLine(SoulIconSet.Stat(StatType.MaxMp), $"맞은 적의 MP·스태미나 {skill.Sap * 100:0}%를 빼앗습니다"));
            if (skill.Steal > 0) lines.Add(new SoulLine(SoulIconSet.Ui("gold"), $"맞힐 때마다 금화 +{skill.Steal}"));
            if (skill.Dispel) lines.Add(new SoulLine(SoulIconSet.Ui("buff"), "맞은 적의 강화 효과를 모두 지웁니다"));
            if (skill.Behind) lines.Add(new SoulLine(SoulIconSet.Ui("leap"), "대상의 등 뒤로 뛰어듭니다"));
            if (skill.Retreat > 0) lines.Add(new SoulLine(SoulIconSet.Ui("leap"), $"쓰고 나서 {skill.Retreat:0.#}칸 물러납니다"));
            if (skill.Cleanse && skill.Trigger != SoulTrigger.AllyHurt) lines.Add(new SoulLine(SoulIconSet.Status(SoulStatus.Poison), "자신의 상태이상을 모두 없앱니다"));
            if (skill.Status != null && skill.Status.Kind != SoulStatus.None) lines.Add(StatusLine(skill.Status, stats));
            if (Has(skill.Heal))
            {
                string who = skill.Field == SoulFieldKind.Sanctuary ? "성역 안 아군 (1초마다)" : skill.Trigger == SoulTrigger.AllyHurt ? "대상 아군" : skill.Trigger == SoulTrigger.AllySupport ? "주변 아군" : skill.Mass ? "주변의 살아 있는 아군" : "자신";
                lines.Add(new SoulLine(SoulIconSet.Stat(StatType.MaxHp), $"{who}의 HP 회복 {SkillValue(unit, skill, skill.Heal, rules, stats)}"));
            }
            if (Has(skill.Barrier))
                lines.Add(new SoulLine(SoulIconSet.Stat(StatType.Armor), $"대상 아군에게 피해 흡수 보호막 {SkillValue(unit, skill, skill.Barrier, rules, stats)} ({Formula(skill.Duration, rules, stats, "초")} 유지)"));
            if (skill.HealsWounds)
                lines.Add(new SoulLine(SoulIconSet.Status(SoulStatus.Bleed), !skill.WoundRoll ? "부상 1 치료" : $"부상 1 치료 확률 {PercentFormula(skill.WoundChance, rules, stats)}"));
            if (skill.SelfBuffs.Length > 0)
            {
                foreach (var buff in skill.SelfBuffs)
                    lines.Add(new SoulLine(SoulIconSet.Stat(buff.Stat), $"{(skill.Trigger == SoulTrigger.AllySupport ? "주변 아군" : skill.Trigger == SoulTrigger.AllyHurt ? "대상 아군" : "자신")}의 {SoulStatRules.CombatName(buff.Stat)} {SkillValue(unit, skill, buff.Amount, rules, stats, buff.Stat)}"));
                lines.Add(new SoulLine(SoulIconSet.Ui("buff"), "지속 " + (Has(skill.Duration) ? BuffDuration(unit, skill, rules, stats) : "0초")));
            }

            string block = SoulSkillUsePolicy.Blocked(unit, skill);
            if (block != null) lines.Add(new SoulLine(SoulIconSet.Ui("lock"), SoulUi.Colored(block, SoulUi.Bad)));
            AddBoostLine(lines, unit, skill);
            return lines;
        }

        // What its talents add to it, at the very bottom of the tooltip.
        static void AddBoostLine(List<SoulLine> lines, SoulCombatant unit, SoulActiveSkillData skill)
        {
            string boost = BoostText(unit.Boost(skill));
            if (boost != null) lines.Add(new SoulLine(SoulIconSet.Ui("level"), "재능 " + SoulUi.Colored(boost, SoulUi.Good)));
        }

        // A skill's shape in a few words, for the end of its description: "직선 5칸", "대상 지점 반경 1.3칸", "덫 반경 2칸 · 8초".
        static string SkillShape(SoulCombatant unit, SoulActiveSkillData skill, UnitStat stats)
        {
            float range = SoulSkillUsePolicy.Range(unit, skill), radius = Mathf.Max(.5f, skill.Radius.Evaluate(stats));
            string reach = range > 2.5f ? $" · 사거리 {range:0.#}칸" : "";
            string lasts = Has(skill.Duration) ? $" · {skill.Duration.Evaluate(stats):0.#}초" : "";
            if (skill.Shortcut) return null;
            if (skill.LeapToTarget) return $"도약 · 착지 반경 {radius:0.#}칸";
            if (skill.Field == SoulFieldKind.Spirit) return $"정령 소환 · 최대 {SoulDungeonSession.SpiritCap}마리" + lasts;
            if (skill.Field == SoulFieldKind.Trap) return $"덫 반경 {radius:0.#}칸" + lasts;
            if (skill.Field == SoulFieldKind.Sanctuary) return $"성역 반경 {radius:0.#}칸" + lasts;
            if (skill.Field == SoulFieldKind.Hazard) return (skill.Line ? $"장판 직선 {range:0.#}칸" : $"장판 반경 {radius:0.#}칸") + lasts;
            if (skill.Field != SoulFieldKind.None) return $"주변 반경 {radius:0.#}칸" + lasts;
            if (skill.Line) return $"관통 직선 {range:0.#}칸";
            if (skill.Chain > 0) return $"연쇄 {skill.Chain}회" + reach;
            if (skill.Burst) return (skill.AtTarget ? "대상 지점" : "주변") + $" 반경 {radius:0.#}칸";
            if (skill.ProjectileSpeed > 0) return "투사체" + reach;
            if (skill.Trigger == SoulTrigger.Cast && (Has(skill.Damage) || (skill.Status != null && skill.Status.Kind != SoulStatus.None)))
                return $"원 반경 {SoulSkillUsePolicy.SpellRadius(unit, skill):0.#}칸" + reach;
            if (skill.Trigger == SoulTrigger.AllySupport) return "주변 아군" + (Has(skill.Radius) ? $" 반경 {radius:0.#}칸" : "");
            if (skill.Trigger == SoulTrigger.AllyHurt || skill.Trigger == SoulTrigger.AllyFallen) return "아군 1명" + reach;
            if (Has(skill.Damage)) return range > 2.5f ? $"단일 대상{reach}" : "근접 단일 대상";
            return null;
        }

        // An action's shape in a few words: "부채꼴 1.4칸", "직선 5칸", "주변 반경 2칸 · 3연타".
        public static string PatternShape(SoulPatternData pattern)
        {
            if (pattern.Category != SoulPatternCategory.Attack) return null;
            pattern.Area(out var shape, out var anchor, out float size, out float width);
            string area = shape == SoulAreaShape.Circle ? (anchor == SoulAreaAnchor.Self ? "주변" : "대상 지점") + $" 반경 {size:0.#}칸"
                : shape == SoulAreaShape.Cone ? $"부채꼴 {size:0.#}칸" : $"직선 {size:0.#}칸";
            return area + (pattern.Hits > 1 ? $" · {pattern.Hits}연타" : "");
        }

        // 필요 재능 · 사용 무기 (what its talents add goes at the tooltip's bottom: AddBoostLine).
        public static List<SoulLine> SkillInfoLines(SoulCombatant unit, SoulActiveSkillData skill)
        {
            var hero = unit as SoulMercenary;
            var lines = new List<SoulLine>();
            if (skill.RequiredTalent != null)
                lines.Add(new SoulLine(TalentIcon(skill.RequiredTalent), $"필요 재능 {skill.RequiredTalent.Name}" + (skill.TalentTier > 1 ? $" Lv.{skill.TalentTier}" : "")
                    + (hero == null ? "" : hero.TalentTier(skill.RequiredTalent) >= skill.TalentTier ? "  " + SoulUi.Colored("보유", SoulUi.Good) : "  " + SoulUi.Colored("없음", SoulUi.Bad))));
            if (skill.Weapons != null && skill.Weapons.Length > 0)
                lines.Add(new SoulLine(SoulIconSet.Ui("equipment"), "사용 무기 " + SoulItemRules.WeaponNames(skill.Weapons)));
            return lines;
        }

        // What talents add to a skill, short: "피해 +20% · 재사용 −10%" (null: nothing).
        public static string BoostText(SoulTalentBoost boost)
        {
            var parts = new List<string>();
            void Part(SoulSkillStat stat, float value) { if (Mathf.Abs(value) > .001f) parts.Add(ModifierValue(stat, value)); }
            Part(SoulSkillStat.Damage, boost.Damage); Part(SoulSkillStat.CastSpeed, boost.Speed); Part(SoulSkillStat.Cooldown, boost.Cooldown);
            Part(SoulSkillStat.Cost, boost.Cost); Part(SoulSkillStat.Range, boost.Range); Part(SoulSkillStat.Area, boost.Area);
            Part(SoulSkillStat.Duration, boost.Duration); Part(SoulSkillStat.Knockback, boost.Knockback); Part(SoulSkillStat.StatusChance, boost.StatusChance); Part(SoulSkillStat.Support, boost.Support);
            return parts.Count == 0 ? null : string.Join(" · ", parts);
        }

        public static string ModifierValue(SoulSkillStat stat, float value)
        {
            switch (stat)
            {
                case SoulSkillStat.Damage: return $"피해 {Percent(value)}";
                case SoulSkillStat.CastSpeed: return $"시전 속도 {Percent(value)}";
                case SoulSkillStat.Cooldown: return $"재사용 대기 {Percent(-value)}";
                case SoulSkillStat.Cost: return $"소모 {Percent(-value)}";
                case SoulSkillStat.Range: return $"사거리 {(value >= 0 ? "+" : "−")}{Mathf.Abs(value):0.#}칸";
                case SoulSkillStat.Area: return $"범위 {Percent(value)}";
                case SoulSkillStat.Duration: return $"지속 시간 {Percent(value)}";
                case SoulSkillStat.Knockback: return $"넉백 {Percent(value)}";
                case SoulSkillStat.StatusChance: return $"상태이상 확률 {Percent(value)}";
                case SoulSkillStat.Support: return $"치유·강화 효과 {Percent(value)}";
            }
            return "";
        }

        // A skill stat's icon (talent modifiers, special options).
        public static Sprite SkillStatIcon(SoulSkillStat stat)
        {
            switch (stat)
            {
                case SoulSkillStat.Damage: return SoulIconSet.Stat(StatType.Attack);
                case SoulSkillStat.CastSpeed: return SoulIconSet.Stat(StatType.ActionSpeed);
                case SoulSkillStat.Cooldown: return SoulIconSet.Ui("cooldown");
                case SoulSkillStat.Cost: return SoulIconSet.Stat(StatType.PatternCostReduce);
                case SoulSkillStat.Range: return SoulIconSet.Ui("range");
                case SoulSkillStat.Area: return SoulIconSet.Ui("expand");
                case SoulSkillStat.Duration: return SoulIconSet.Stat(StatType.BuffDuration);
                case SoulSkillStat.Knockback: return SoulIconSet.Ui("knockback");
                case SoulSkillStat.StatusChance: return SoulIconSet.Stat(StatType.StatusGrade);
                case SoulSkillStat.Support: return SoulIconSet.Stat(StatType.RegenAura);
            }
            return SoulIconSet.Ui("skill");
        }

        public static Sprite EnchantIcon(SoulEnchant enchant)
        {
            var option = SoulItemRules.Enchant(enchant.Option);
            return option != null ? SoulIconSet.Stat(option.Stat) : null;
        }

        // A special option on its piece: icon and "숙련의 — 검 스킬 피해 +18%".
        public static (Sprite icon, string text) SpecialLine(SoulItem item, SoulSpecialOption special)
        {
            var modifier = SoulItemRules.SpecialModifier(item, special);
            return (SkillStatIcon(modifier.Stat), $"{SoulUi.Colored(special.Prefix, SoulItemRules.SpecialColor)} — {ModifierScope(null, modifier)} {SoulUi.Colored(ModifierValue(modifier.Stat, modifier.Value), SoulUi.Good)}");
        }

        static string Percent(float value) => $"{(value >= 0 ? "+" : "−")}{Mathf.Abs(value) * 100:0}%";

        public static string ModifierScope(SoulTalentData owner, SoulSkillModifier modifier)
        {
            switch (modifier.Scope)
            {
                case SoulSkillScope.Talent: return owner != null ? $"{owner.Name} 스킬" : "스킬";
                case SoulSkillScope.All: return "모든 스킬";
                case SoulSkillScope.Weapon: return $"{SoulItemRules.WeaponName(modifier.Weapon)} 스킬";
                case SoulSkillScope.Kind: return $"{Kind(modifier.Kind)} 스킬";
                case SoulSkillScope.School: return $"{School(modifier.School)} 스킬";
                case SoulSkillScope.Magic: return "마법";
                case SoulSkillScope.Basic: return "일반 공격";
                case SoulSkillScope.Skill: return modifier.Skill != null ? modifier.Skill.SkillName : "스킬";
            }
            return "스킬";
        }

        public static Color TalentColor(SoulTalentKind kind)
        {
            switch (kind)
            {
                case SoulTalentKind.Weapon: return new Color(.9f, .45f, .35f);
                case SoulTalentKind.Magic: return new Color(.7f, .5f, .95f);
                case SoulTalentKind.Body: return new Color(.45f, .85f, .6f);
                case SoulTalentKind.Race: return new Color(.95f, .8f, .4f);
                case SoulTalentKind.Job: return new Color(.4f, .6f, .95f);
                case SoulTalentKind.Career: return new Color(.95f, .62f, .3f);
            }
            return SoulUi.Soul;
        }

        public static List<SoulLine> TraitLines(SoulPassiveSkillData trait) => new List<SoulLine> { new SoulLine(null, trait.Description) };
        public static Sprite TalentIcon(SoulTalentData talent) => talent != null && talent.Icon != null ? talent.Icon : SoulIconSet.Ui("level");
        public static string TalentTitle(SoulMercenary hero, SoulTalentData talent)
            => talent.Tiered ? $"{talent.Name}  <size=24>Lv.{(hero != null ? hero.TalentTier(talent) : 0)}</size>" : talent.Name;

        // A talent as it stands at its tier: what tiers 1..tier give, summed (no list of tiers).
        public static List<SoulLine> TalentLines(SoulMercenary hero, SoulTalentData talent, SoulStatRules rules)
        {
            int tier = hero != null ? hero.TalentTier(talent) : 0;
            var lines = new List<SoulLine>();
            if (!string.IsNullOrEmpty(talent.Description)) lines.Add(new SoulLine(null, talent.Description));
            if (talent.WeaponTags != null && talent.WeaponTags.Length > 0) lines.Add(new SoulLine(SoulIconSet.Ui("equipment"), "무기 " + SoulItemRules.WeaponNames(talent.WeaponTags)));
            if (hero != null && tier > hero.OwnTalentTier(talent)) lines.Add(new SoulLine(SoulIconSet.Ui("equipment"), SoulUi.Colored("장비·영혼 효과 포함", SoulUi.SubText)));
            lines.AddRange(TalentEffects(hero, talent, tier, rules));
            return lines;
        }

        // What a talent gives at a tier, every option once with its tiers added up.
        public static List<SoulLine> TalentEffects(SoulMercenary hero, SoulTalentData talent, int tier, SoulStatRules rules)
        {
            var bonuses = new List<StatType>(); var bonusSum = new Dictionary<StatType, float>();
            var modifiers = new List<SoulSkillModifier>(); var modifierSum = new Dictionary<string, float>();
            var skills = new List<SoulActiveSkillData>(); var motions = new List<SoulPatternData>(); var effects = new List<SoulPassiveSkillData>();
            string Key(SoulSkillModifier m) => $"{m.Stat}|{m.Scope}|{m.Weapon}|{m.Kind}|{m.School}|{(m.Skill != null ? m.Skill.name : "")}";
            for (int i = 0; i < Mathf.Min(tier, talent.MaxTier); i++)
            {
                var t = talent.Tiers[i];
                if (t == null) continue;
                foreach (var bonus in t.Bonuses)
                {
                    if (!bonusSum.ContainsKey(bonus.Stat)) { bonuses.Add(bonus.Stat); bonusSum[bonus.Stat] = 0; }
                    bonusSum[bonus.Stat] += bonus.Value;
                }
                foreach (var modifier in t.Modifiers)
                {
                    if (modifier == null) continue;
                    string key = Key(modifier);
                    if (!modifierSum.ContainsKey(key)) { modifiers.Add(modifier); modifierSum[key] = 0; }
                    modifierSum[key] += modifier.Value;
                }
                foreach (var skill in t.Skills) if (skill != null && !skills.Contains(skill)) skills.Add(skill);
                foreach (var motion in t.Motions) if (motion != null && !motions.Contains(motion)) motions.Add(motion);
                foreach (var effect in t.Effects) if (effect != null && !effects.Contains(effect)) effects.Add(effect);
            }
            var lines = new List<SoulLine>();
            foreach (var stat in bonuses)
            {
                if (stat == StatType.StaffBound)
                {
                    // 지팡이의 마력: nothing to say while a staff is in hand; otherwise a warning, not a bonus
                    if (hero != null && SoulSkillUsePolicy.Focus(hero) >= 1) continue;
                    lines.Add(new SoulLine(SoulIconSet.Ui("lock"), SoulUi.Colored($"{(hero != null ? "지팡이 아님" : "지팡이 외 무기")}: 마법 위력 −{bonusSum[stat] * 100:0}%", SoulUi.Bad)));
                    continue;
                }
                lines.Add(new SoulLine(SoulIconSet.Stat(stat), $"{StatName(rules, stat)} {SoulUi.Colored(FineSigned(stat, bonusSum[stat]), IsPenalty(stat) == bonusSum[stat] > 0 ? SoulUi.Bad : SoulUi.Good)}"));
            }
            foreach (var modifier in modifiers)
                lines.Add(new SoulLine(SkillStatIcon(modifier.Stat), $"{ModifierScope(talent, modifier)} {SoulUi.Colored(ModifierValue(modifier.Stat, modifierSum[Key(modifier)]), SoulUi.Good)}"));
            foreach (var skill in skills) lines.Add(new SoulLine(skill.Icon != null ? skill.Icon : SoulIconSet.Ui("skill"), $"스킬 {skill.SkillName}"));
            foreach (var motion in motions) lines.Add(new SoulLine(PatternIcon(motion), motion.Id));
            foreach (var effect in effects)
                lines.Add(new SoulLine(effect.Icon != null ? effect.Icon : SoulIconSet.Ui("passive"), Mastery(talent, effect)
                    ? SoulUi.Colored($"마스터 · {effect.SkillName}", SoulUi.Accent) + "  " + Small(effect.Description)
                    : $"{effect.SkillName}  " + Small(PassiveSummary(hero, effect, rules))));
            return lines;
        }

        // A talent's mastery (마스터 효과): a passive on its top tier, said by its description.
        public static bool Mastery(SoulTalentData talent, SoulPassiveSkillData effect)
            => talent.Tiered && effect != null && !string.IsNullOrEmpty(effect.Description) && talent.Tiers[talent.MaxTier - 1] != null
               && System.Array.IndexOf(talent.Tiers[talent.MaxTier - 1].Effects ?? new SoulPassiveSkillData[0], effect) >= 0;

        public static SoulLine StatusLine(SoulStatusApply status, UnitStat stats)
        {
            int grade = status.GradeFor(stats);
            string text = $"{SoulCombat.StatusName(status.Kind)} Lv.{grade} · 확률 {status.Chance.Evaluate(stats) * 100:0}% · {status.Duration.Evaluate(stats):0.#}초";
            if (Has(status.DamagePerSecond)) text += $" · 초당 피해 {status.DamagePerSecond.Evaluate(stats):0.#}";
            return new SoulLine(SoulIconSet.Status(status.Kind), text + Small($"  {StatusEffect(status.Kind, grade)}"));
        }

        public static Sprite PatternIcon(SoulPatternData pattern) => pattern.Icon != null ? pattern.Icon : SoulIconSet.Category(pattern.Category);

        // The upper stat that fights a status (through its resist).
        public static string ResistStat(SoulStatus kind)
        {
            switch (kind)
            {
                case SoulStatus.Fear: case SoulStatus.Confuse: case SoulStatus.Stun: case SoulStatus.Petrify: case SoulStatus.Silence: return "정신력";
                case SoulStatus.Slow: return "민첩";
                default: return "체력";
            }
        }

        // What a status does at a grade, in words (numbers from SoulCombat, the same ones the fight uses).
        public static string StatusEffect(SoulStatus kind, int grade)
        {
            var parts = new List<string>();
            if (kind == SoulStatus.Fear) parts.Add($"모든 능력치 -{grade * 10}%");
            else if (kind != SoulStatus.Poison)
                foreach (var (stat, share) in SoulCombat.StatusShares(kind, grade, 0)) parts.Add($"{SoulStatRules.CombatName(stat)} {share * 100:0}%");
            switch (kind)
            {
                case SoulStatus.Fear:
                    if (grade >= 2) parts.Add("스킬 사용 불가");
                    break;
                case SoulStatus.Confuse: parts.Add($"행동의 {SoulCombat.StumbleChance(grade) * 100:0}%가 헛손질"); break;
                case SoulStatus.Silence: parts.Add("스킬 사용 불가"); break;
                case SoulStatus.Poison:
                    parts.Add($"초당 최대 HP의 {SoulCombat.PoisonShare(grade) * 100:0.#}%");
                    parts.Add($"{SoulCombat.PoisonWeakenAfter:0}초 넘으면 공격력·방어력 -{(5 + 5 * grade)}%");
                    parts.Add($"{SoulCombat.PoisonWitherAfter:0}초 넘으면 HP 재생 정지·스태미나 재생 -50%");
                    break;
                case SoulStatus.Bleed: parts.Add($"지속 피해 ×{SoulCombat.DotScale(grade):0.#} · 최대 {SoulCombat.MaxBleedStacks}중첩"); break;
                case SoulStatus.Burn: parts.Add($"지속 피해 ×{SoulCombat.DotScale(grade):0.#}"); break;
                case SoulStatus.Chill: parts.Add($"행동·이동 속도 ×{SoulCombat.ChillSlow:0.#}"); break;
                case SoulStatus.Stun: case SoulStatus.Freeze: case SoulStatus.Petrify: parts.Add("행동 불가"); break;
            }
            return string.Join(" · ", parts);
        }

        // Tooltip for a status the unit is under right now.
        public static List<SoulLine> StatusLines(SoulStatusState status)
        {
            var lines = new List<SoulLine> { new SoulLine(SoulIconSet.Status(status.Kind), StatusEffect(status.Kind, status.Grade)) };
            if (status.Kind == SoulStatus.Poison) lines.Add(new SoulLine(SoulIconSet.Ui("cooldown"), $"중독된 지 {status.Elapsed:0.#}초"));
            if (status.Stacks > 1) lines.Add(new SoulLine(null, $"{status.Stacks}중첩"));
            lines.Add(new SoulLine(null, $"{ResistStat(status.Kind)}이 높을수록 확률·시간·레벨이 줄어듭니다."));
            return lines;
        }

        // One line for a skill card: what it mainly does, at a glance.
        public static string SkillSummary(SoulCombatant unit, SoulActiveSkillData skill)
        {
            var stats = unit.Stats.Combat;
            var parts = new List<string>();
            if (skill.LeapToTarget) parts.Add("도약");
            if (skill.Technique) parts.Add("스킬");
            if (skill.Line) parts.Add("관통");
            if (skill.Chain > 0) parts.Add($"연쇄 {skill.Chain}");
            if (skill.Field == SoulFieldKind.Trap) parts.Add("덫");
            if (skill.Field == SoulFieldKind.Sanctuary) parts.Add("성역");
            if (skill.Field == SoulFieldKind.Aura) parts.Add("오라");
            if (skill.Field == SoulFieldKind.Spirit) parts.Add("소환");
            if (skill.Cleanse) parts.Add("정화");
            if (skill.Shortcut) parts.Add("지름길");
            if (Has(skill.Damage)) parts.Add($"{Kind(skill.DamageKind)} 피해 {skill.Damage.Evaluate(stats):0.#}" + (skill.LeapToTarget || skill.Burst || skill.Trigger == SoulTrigger.Cast ? " (범위)" : ""));
            if (skill.Status != null && skill.Status.Kind != SoulStatus.None) parts.Add($"{SoulCombat.StatusName(skill.Status.Kind)} {skill.Status.Chance.Evaluate(stats) * 100:0}%");
            if (skill.Knockback > 0) parts.Add("넉백");
            if (skill.KnockDown > 0) parts.Add($"넘어뜨림 {skill.KnockDown * 100:0}%");
            if (Has(skill.Heal)) parts.Add($"HP 회복 {skill.Heal.Evaluate(stats):0.#}");
            foreach (var buff in skill.SelfBuffs) parts.Add($"{SoulStatRules.CombatName(buff.Stat)} {Signed(buff.Stat, buff.Amount.Evaluate(stats))}");
            if (skill.SelfBuffs.Length > 0 && Has(skill.Duration)) parts.Add($"{skill.Duration.Evaluate(stats):0.#}초");
            return string.Join(" · ", parts);
        }

        static string PassiveTriggerText(SoulPassiveSkillData passive)
        {
            string every = passive.Every > 1 ? $" 같은 대상에게 {passive.Every}번째마다 발동합니다." : "";
            switch (passive.SoulEvent)
            {
                case SoulTrigger.Always:
                    if (System.Array.Exists(passive.AlwaysBonuses, b => b.Stat == StatType.StaffBound)) return "지팡이 외 무기 장착 시";
                    return "항상 적용됩니다.";
                case SoulTrigger.OnAttackLanded: return "공격이 명중하면 발동합니다." + every;
                case SoulTrigger.OnAttack: return "공격하면 발동합니다." + every;
                case SoulTrigger.OnHit: return "공격을 받으면 발동합니다." + every;
                case SoulTrigger.OnKill: return "적을 처치하면 발동합니다." + every;
                default: return Trigger(passive.SoulEvent) + " 발동합니다." + every;
            }
        }

        static string MapTraitText(SoulMapTrait traits)
        {
            var parts = new List<string>();
            if ((traits & SoulMapTrait.SeeThroughWalls) != 0) parts.Add("벽 너머 시야 (탐색만)");
            if ((traits & SoulMapTrait.RevealExit) != 0) parts.Add("출구 위치 표시");
            if ((traits & SoulMapTrait.RevealGuardian) != 0) parts.Add("보스 위치 표시");
            if ((traits & SoulMapTrait.DetectHiddenDoors) != 0) parts.Add("숨은 문 발견");
            if ((traits & SoulMapTrait.WideVision) != 0) parts.Add("넓은 시야");
            if ((traits & SoulMapTrait.RouteSense) != 0) parts.Add("방 구조 파악 · 탐색 목표 선택");
            if ((traits & SoulMapTrait.RevealTreasure) != 0) parts.Add("보물 상자 위치 표시");
            return string.Join(", ", parts);
        }

        public static List<SoulLine> PassiveLines(SoulMercenary hero, SoulPassiveSkillData passive, SoulStatRules rules)
        {
            var stats = hero.Stats.Combat;
            var lines = new List<SoulLine>();
            if (!string.IsNullOrEmpty(passive.Description)) lines.Add(new SoulLine(null, passive.Description));
            if (passive.RequiredTalent != null)
                lines.Add(new SoulLine(TalentIcon(passive.RequiredTalent), $"필요 재능 {passive.RequiredTalent.Name}" + (passive.TalentTier > 1 ? $" Lv.{passive.TalentTier}" : "")));
            string block = hero?.SkillBlock(passive);
            if (block != null && hero.OwnedPassives().Contains(passive)) lines.Add(new SoulLine(SoulIconSet.Ui("lock"), SoulUi.Colored(block, SoulUi.Bad)));
            lines.Add(SoulLine.Title("효과"));
            float scale = hero != null ? SoulSkillLevels.PassiveScale(hero, passive) : 1;
            int level = hero != null ? hero.PassiveLevel(passive) : 1;
            if (level > 1) lines.Add(new SoulLine(SoulIconSet.Ui("level"), $"Lv.{level}: 효과 +{(scale - 1) * 100:0}%" + Small($"  (최대 Lv.{passive.MaxLevel})")));
            if (passive.Motions != null)
                foreach (var motion in passive.Motions)
                    if (motion != null && hero != null)
                        foreach (var line in SoulMercenaryPopup.PatternTooltip(hero, motion, rules)) if (!line.Header) lines.Add(line);
            foreach (var bonus in passive.AlwaysBonuses)
                lines.Add(new SoulLine(SoulIconSet.Stat(bonus.Stat), $"{StatName(rules, bonus.Stat)} {SoulUi.Colored(FineSigned(bonus.Stat, bonus.Value * scale), IsPenalty(bonus.Stat) == bonus.Value > 0 ? SoulUi.Bad : SoulUi.Good)}"));
            if (Has(passive.Damage)) lines.Add(new SoulLine(SoulIconSet.Stat(StatType.Attack), $"대상에게 추가 피해 {Formula(passive.Damage, rules, stats)}" + Small("  (방어·내성 무시)")));
            if (Has(passive.Heal)) lines.Add(new SoulLine(SoulIconSet.Stat(StatType.MaxHp), $"자신의 HP 회복 {Formula(passive.Heal, rules, stats)}"));
            if (passive.Stamina > 0) lines.Add(new SoulLine(SoulIconSet.Stat(StatType.MaxStamina), $"스태미나 {passive.Stamina * scale:0.#} 회복"));
            if (passive.MapTraits != SoulMapTrait.None) lines.Add(new SoulLine(SoulIconSet.Ui("map"), "탐색: " + MapTraitText(passive.MapTraits)));
            if (passive.Growth != SoulGrowthKind.None) { GrowthLines(lines, hero, passive.Growth, rules); return lines; }
            lines.Add(SoulLine.Title("발동"));
            lines.Add(new SoulLine(SoulIconSet.Ui("trigger"), PassiveTriggerText(passive)));
            return lines;
        }

        // 영구 성장 (SoulJobGrowth): the stacks so far and the next level, what they have built, how a level grows, how they come.
        static void GrowthLines(List<SoulLine> lines, SoulMercenary hero, SoulGrowthKind kind, SoulStatRules rules)
        {
            int stacks = SoulJobGrowth.Stacks(hero, kind), level = SoulJobGrowth.Level(hero, kind);
            string name = SoulJobGrowth.StackName(kind);
            lines.Add(new SoulLine(SoulIconSet.Ui("level"), $"{name} {Big(stacks.ToString())} · Lv.{level}"
                + Small(level >= SoulJobGrowth.MaxLevel ? "  (최대)" : $"  (Lv.{level + 1}까지 {SoulJobGrowth.Need(level + 1) - stacks})")));
            if (hero != null)
            {
                foreach (var bonus in SoulJobGrowth.Stats(hero, kind))
                    lines.Add(new SoulLine(SoulIconSet.Stat(bonus.Stat), $"{StatName(rules, bonus.Stat)} {SoulUi.Colored(FineSigned(bonus.Stat, bonus.Value), SoulUi.Good)}"));
                if (kind == SoulGrowthKind.SoulFeast && level > 0)
                {
                    lines.Add(new SoulLine(SoulIconSet.Ui("soul"), $"흡수한 영혼의 능력치 {SoulUi.Colored($"+{(SoulJobGrowth.SoulBoost(hero) - 1) * 100:0}%", SoulUi.Good)}"));
                    if (SoulJobGrowth.ExtraSoulSlots(hero) > 0) lines.Add(new SoulLine(SoulIconSet.Ui("soul"), $"영혼 슬롯 {SoulUi.Colored($"+{SoulJobGrowth.ExtraSoulSlots(hero)}", SoulUi.Good)}"));
                }
            }
            lines.Add(new SoulLine(null, Small(SoulJobGrowth.PerLevelText(kind) + $" (최대 Lv.{SoulJobGrowth.MaxLevel})")));
            lines.Add(SoulLine.Title("쌓이는 조건"));
            lines.Add(new SoulLine(SoulIconSet.Ui("trigger"), SoulJobGrowth.HowText(kind)));
        }

        public static string PassiveSummary(SoulMercenary hero, SoulPassiveSkillData passive, SoulStatRules rules)
        {
            var stats = hero.Stats.Combat;
            var parts = new List<string>();
            if (passive.SoulEvent != SoulTrigger.Always) parts.Add(Trigger(passive.SoulEvent) + (passive.Every > 1 ? $" {passive.Every}회마다" : ""));
            float scale = SoulSkillLevels.PassiveScale(hero, passive);
            foreach (var bonus in passive.AlwaysBonuses) parts.Add($"{StatName(rules, bonus.Stat)} {Signed(bonus.Stat, bonus.Value * scale)}");
            if (Has(passive.Damage)) parts.Add($"추가 피해 {passive.Damage.Evaluate(stats) * scale:0.#}");
            if (Has(passive.Heal)) parts.Add($"HP 회복 {passive.Heal.Evaluate(stats) * scale:0.#}");
            if (passive.Stamina > 0) parts.Add($"스태미나 +{passive.Stamina * scale:0.#}");
            if (passive.MapTraits != SoulMapTrait.None) parts.Add(MapTraitText(passive.MapTraits));
            if (passive.Growth != SoulGrowthKind.None) parts.Add($"{SoulJobGrowth.StackName(passive.Growth)} {SoulJobGrowth.Stacks(hero, passive.Growth)} · Lv.{SoulJobGrowth.Level(hero, passive.Growth)}");
            return string.Join(" · ", parts);
        }

        public static Sprite ItemIcon(SoulItem item)
        {
            if (item == null) return SoulIconSet.Ui("equipment");
            return SoulGear.Icon(item) ?? (item.Data.Icon != null ? item.Data.Icon : SoulIconSet.Ui("equipment"));
        }

        // An item's name in its grade colour (special options make it purple-tinted by their prefix).
        public static string ItemName(SoulItem item)
        {
            if (SoulGear.NamesAfter)
            {
                SoulGear.NameAfter(item, out string core, out string specials);
                return (item.Plus > 0 ? SoulUi.Colored(item.PlusPrefix, SoulUi.Accent) : "") + SoulUi.Colored(core, item.GradeColor)
                    + (specials.Length > 0 ? SoulUi.Colored(specials, SoulItemRules.SpecialColor) : "");
            }
            string name = item.Data.Unique ? item.Data.Name : item.GradeName + " " + item.BaseName;
            string prefix = "";
            foreach (string id in item.Specials) { var special = SoulItemRules.Special(id); if (special != null) prefix += special.Prefix + " "; }
            return (item.Plus > 0 ? SoulUi.Colored(item.PlusPrefix, SoulUi.Accent) : "") + (prefix.Length > 0 ? SoulUi.Colored(prefix, SoulItemRules.SpecialColor) : "") + SoulUi.Colored(name, item.GradeColor);
        }

        // A stat's change, greener when better: "+3" / "−2.5%"; IsPenalty stats count the other way.
        public static Color DeltaColor(StatType stat, float change) => !Visible(stat, change) ? SoulUi.SubText : IsPenalty(stat) != change > 0 ? SoulUi.Good : SoulUi.Bad;

        // One line for lists: slot · kind · weight · the base options · random options · special options.
        public static string ItemSummary(SoulItem item, SoulStatRules rules)
        {
            var parts = new List<string> { SoulItemRules.SlotName(item.Slot) + (string.IsNullOrEmpty(item.Data.Kind) ? "" : " " + item.Data.Kind) + (item.TwoHanded ? "(양손)" : ""), $"{item.Weight:0}kg" };
            foreach (var bonus in item.Data.Bonuses) parts.Add($"{StatName(rules, bonus.Stat)} {Tidy(bonus.Stat, bonus.Value * item.BaseScale)}");
            foreach (var enchant in item.Rolled) parts.Add(SoulItemRules.EnchantText(enchant));
            foreach (string id in item.Specials) { var special = SoulItemRules.Special(id); if (special != null) parts.Add(SoulUi.Colored("특수 " + special.Prefix, SoulItemRules.SpecialColor)); }
            return string.Join(" · ", parts);
        }

        // A weapon in the hands of one without its weapon talent (SoulCampaign.MissingWeaponTalent).
        public static SoulLine TalentWarning(SoulTalentData missing)
            => new SoulLine(TalentIcon(missing), SoulUi.Colored($"{missing.Name} 재능 없음 · 스킬을 쓸 수 없고 기본 공격 위력 {SoulDungeonSession.BasicAttackScale * 100:0}%", SoulUi.Bad));

        public static List<SoulLine> EquipmentLines(SoulItem item, SoulStatRules rules, SoulMercenary wearer = null)
        {
            var lines = new List<SoulLine>();
            var material = SoulItemRules.Material(item.Material);
            lines.Add(new SoulLine(null, $"{SoulUi.Colored(item.GradeName, item.GradeColor)} · {SoulItemRules.SlotName(item.Slot)} {item.Data.Kind}{(item.TwoHanded ? " (양손)" : "")}"
                + (material.Material != SoulMaterial.None ? $" · {material.Name}" : "") + $" · {item.Weight:0}kg"));
            var missing = SoulCampaign.MissingWeaponTalent(wearer, item);
            if (missing != null) lines.Add(TalentWarning(missing));
            if (item.Data.Bonuses.Length > 0)
            {
                lines.Add(SoulLine.Title(item.Data.Unique ? "고유 옵션" : "기본 옵션"));
                foreach (var bonus in item.Data.Bonuses)
                    lines.Add(new SoulLine(SoulIconSet.Stat(bonus.Stat), $"{StatName(rules, bonus.Stat)} {SoulUi.Colored(Tidy(bonus.Stat, bonus.Value * item.BaseScale), SoulUi.Good)}"));
            }
            if (item.Rolled.Count > 0)
            {
                lines.Add(SoulLine.Title("옵션"));
                foreach (var enchant in item.Rolled) lines.Add(new SoulLine(EnchantIcon(enchant), $"{SoulItemRules.EnchantText(enchant)}  {Small(SoulItemRules.TierNames[enchant.Tier])}"));
            }
            if (material.Traits.Length > 0)
                foreach (var bonus in material.Traits)
                    lines.Add(new SoulLine(SoulIconSet.Stat(bonus.Stat), $"{material.Name}: {StatName(rules, bonus.Stat)} {SoulUi.Colored(FineSigned(bonus.Stat, bonus.Value), SoulUi.Good)}"));
            if (item.Specials.Count > 0)
            {
                lines.Add(SoulLine.Title("특수 옵션 (던전 드롭)"));
                foreach (string id in item.Specials)
                {
                    var special = SoulItemRules.Special(id);
                    if (special != null) { var (icon, text) = SpecialLine(item, special); lines.Add(new SoulLine(icon, text)); }
                }
            }
            if (wearer != null)
            {
                float load = wearer.Stats.Total(StatType.LoadRatio);
                lines.Add(new SoulLine(SoulIconSet.Stat(StatType.BodyWeight), Small($"착용 무게 {wearer.GearWeight:0}/{SoulItemRules.CarryLimit(wearer.Stats.Total(StatType.Strength)):0}kg ({load * 100:0}% {SoulItemRules.LoadName(load)})")));
            }
            var talents = item.Data.Talents ?? System.Array.Empty<SoulTalentGrant>();
            // the heading only over rows that are really there (a weapon's basic swing is no ability)
            var abilities = new List<SoulLine>();
            foreach (var grant in talents) if (grant.Talent != null) abilities.Add(new SoulLine(TalentIcon(grant.Talent), $"재능 {grant.Talent.Name} Lv.{grant.Tier}"));
            foreach (var skill in item.ActiveSkills) if (skill != null && !skill.Basic) abilities.Add(new SoulLine(skill.Icon != null ? skill.Icon : SoulIconSet.Ui("skill"), $"액티브 {skill.SkillName}"));
            foreach (var passive in item.Passives) if (passive != null) abilities.Add(new SoulLine(passive.Icon != null ? passive.Icon : SoulIconSet.Ui("passive"), $"패시브 {passive.SkillName}"));
            if (abilities.Count > 0) { lines.Add(SoulLine.Title("장비 능력")); lines.AddRange(abilities); }
            return lines;
        }
    }
}
