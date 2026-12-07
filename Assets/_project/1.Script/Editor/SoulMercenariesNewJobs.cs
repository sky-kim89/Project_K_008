using System;
using System.Collections.Generic;
using SoulMercenaries;
using UnityEditor;
using UnityEngine;

// 2026-11-19 신규 직업 넷 (Docs/New_Jobs_KO.md):
//   성기사 ★3 — 신성 + 방패술: 맞으며 지킨다. 피해는 낮고 치유·보호막·오라, 위협 조금. 성직자의 신성 스킬 일부와 수호자의
//              수호의 함성을 함께 쓴다 (SoulActiveSkillData.SharedJobs); 기적·소생·성역·축복의 비·치유의 빛은 성직자만.
//   마검사 ★4 — 마검술 (새 재능, 검): 근력과 마력을 함께 쓰는 검. 검에 원소를 두르고 마력을 실어 벤다.
//   용기사 ★5 — 창술: 공중으로 뛰어오르는 동안 아무것도 닿지 않는다 (AirTime). 영구 성장: 용혈 (강적을 쓰러뜨리면).
//   영혼술사 ★5 — 영혼술 (새 재능, 지팡이): 영혼을 부리는 주문. 영구 성장: 영혼 포식 (아무도 흡수하지 않는 영혼).
// Each: a template, 일반 3 · 정예 6 · 전설 3, at least 8 skills of its own (5+ 직업 전용) and placeholder icons.
public static partial class SoulMercenariesContentCreator
{
    public const string PaladinJob = "성기사", SpellbladeJob = "마검사", DragoonJob = "용기사", SoulbinderJob = "영혼술사";
    public static readonly string[] NewJobs = { PaladinJob, SpellbladeJob, DragoonJob, SoulbinderJob };

    [MenuItem(ProjectKMenu.SoulDev + "신규 직업 넷 적용 (성기사·마검사·용기사·영혼술사)")]
    public static void ApplyNewJobs()
    {
        T Load<T>(string file) where T : UnityEngine.Object => AssetDatabase.LoadAssetAtPath<T>(DataPath + "/" + file + ".asset");
        var holy = Load<SoulTalentData>("TalentHoly");
        var shield = Load<SoulTalentData>("TalentShield");
        var spear = Load<SoulTalentData>("TalentSpear");
        var sturdy = Load<SoulTalentData>("TalentSturdy");
        var acrobat = Load<SoulTalentData>("TalentAcrobatics");
        if (holy == null || shield == null || spear == null) throw new Exception("talents are missing: run the talents first");
        MakePlaceholderIcons(NewJobIcons);

        // ── the two new talents ──
        var staffBound = Load<SoulPassiveSkillData>("PassiveStaffBound");
        float bound = staffBound != null && staffBound.AlwaysBonuses.Length > 0 ? staffBound.AlwaysBonuses[0].Value : .4f;
        var keepDistance = Load<SoulPatternData>("KeepDistance");
        const SoulSkillStat Dmg = SoulSkillStat.Damage, Spd = SoulSkillStat.CastSpeed, Cd = SoulSkillStat.Cooldown, Cost = SoulSkillStat.Cost,
            Dur = SoulSkillStat.Duration, Sup = SoulSkillStat.Support;
        var spellblade = Talent("TalentSpellblade", "spellblade", "마검술", SoulTalentKind.Weapon, "검에 마력과 원소를 실어 싸우는 재능. 검을 든 채로도 주문이 약해지지 않습니다.",
            IconSprite("job:spellblade"), new[] { "sword" },
            Tier(Bonus(StatType.BattleCaster, .5f)), Tier(Mod(Dmg, .1f)), Tier(Mod(Cost, .1f), Bonus(StatType.MaxMp, 10)), Tier(Mod(Spd, .1f), Mod(Cd, .1f)), Tier(Mod(Dmg, .15f)));
        Mastery(spellblade, "마력 갑주", "받는 피해의 20%를 MP로 대신 막습니다.", Bonus(StatType.ManaShield, .2f));
        EditorUtility.SetDirty(spellblade);
        var soulcraft = Talent("TalentSoulcraft", "soulcraft", "영혼술", SoulTalentKind.Magic, "몸을 떠난 영혼을 붙잡아 부리는 재능.", IconSprite("job:soulbinder"), null,
            Tier(keepDistance, Bonus(StatType.StaffBound, bound)), Tier(Mod(Dmg, .1f)), Tier(Mod(Dur, .15f), Mod(Cd, .1f), Bonus(StatType.MaxMp, 10)), Tier(Mod(Sup, .15f), Mod(Spd, .1f)), Tier(Mod(Dmg, .15f), Mod(Cost, .1f)));
        Mastery(soulcraft, "영혼의 메아리", "적이 영혼을 남길 확률이 15% 오릅니다.", Bonus(StatType.SoulFind, .15f));
        EditorUtility.SetDirty(soulcraft);

        SoulResourceCost[] Mana(float amount) => new[] { new SoulResourceCost { Resource = SoulResource.Mana, Amount = amount } };
        SoulResourceCost[] Stamina(float amount) => new[] { new SoulResourceCost { Resource = SoulResource.Stamina, Amount = amount } };
        SoulBuffEffect Buff(StatType stat, SoulValue amount) => new SoulBuffEffect { Stat = stat, Amount = amount };
        SoulStatusApply St(SoulStatus kind, float chance, float duration, SoulValue dps = null, int grade = 1)
        { var s = Status(kind, Value(chance), Value(duration), dps); s.Grade = grade; return s; }
        const StatType Str = StatType.Strength, Vit = StatType.Vitality, Agi = StatType.Agility, Mag = StatType.Magic, Wil = StatType.Will, Luk = StatType.Luck;

        var made = new List<SoulActiveSkillData>();
        // a clean start for each skill; it carries a token blow so the copy does not trip "does nothing" (OnValidate)
        var blank = ScriptableObject.CreateInstance<SoulActiveSkillData>(); blank.Damage = Value(1);
        SoulActiveSkillData Skill(string file, string id, string name, string job, int grade, SoulTalentData talent, string weapon, SoulTrigger trigger,
            SoulDamageSchool school, SoulDamageKind kind, string description, Action<SoulActiveSkillData> set)
        {
            var skill = Asset(file, (SoulActiveSkillData s) =>
            {
                EditorUtility.CopySerialized(blank, s); s.name = file; s.Damage = Value();
                s.SoulId = id; s.SkillName = name; s.Description = description;
                s.OriginJob = job; s.RequiredJob = grade == 1 ? "" : job; s.Grade = s.BookTier = grade;
                s.RequiredTalent = talent; s.TalentTier = 1; s.Weapons = weapon != null ? new[] { weapon } : Array.Empty<string>();
                s.Trigger = trigger; s.DamageSchool = school; s.DamageKind = kind; s.SharedJobs = Array.Empty<string>();
                s.Icon = IconSprite("skill:" + id);
                set(s);
            });
            Present(skill); EditorUtility.SetDirty(skill);
            made.Add(skill);
            return skill;
        }
        const SoulDamageSchool Phys = SoulDamageSchool.Physical, Magic = SoulDamageSchool.Magic;

        // ── 성기사: holds the line, heals and wards, a little threat; very little damage ──
        var holyStrike = Skill("SkillPalHolyStrike", "pal_holy_strike", "빛의 타격", PaladinJob, 1, holy, null, SoulTrigger.InRange, Phys, SoulDamageKind.Impact,
            "빛을 실은 무기로 내려칩니다. 준 피해의 절반만큼 HP를 되찾습니다.", s =>
            {
                s.Range = 1.8f; s.CastTime = .5f; s.Cooldown = 6; s.Costs = Mana(6); s.Technique = true; s.Drain = .5f;
                s.Damage = Value(4, Term(Str, .5f), Term(Wil, .5f));
            });
        var lightBrand = Skill("SkillPalLightBrand", "pal_light_brand", "빛의 낙인", PaladinJob, 1, holy, null, SoulTrigger.InRange, Magic, SoulDamageKind.Arcane,
            "적에게 빛의 낙인을 찍어 힘을 빼앗고, 한동안 그 적의 시선을 자신에게 묶어 둡니다.", s =>
            {
                s.Range = 4f; s.CastTime = .5f; s.Cooldown = 12; s.Costs = Mana(8); s.Duration = Value(6);
                s.Damage = Value(2, Term(Wil, .3f)); s.Status = St(SoulStatus.Weaken, .6f, 5);
                s.SelfBuffs = new[] { Buff(StatType.Threat, Value(.6f)) };
            });
        var devotion = Skill("SkillPalDevotionAura", "pal_devotion_aura", "헌신의 오라", PaladinJob, 1, holy, null, SoulTrigger.AllySupport, Magic, SoulDamageKind.Arcane,
            "주변 동료를 빛으로 감싸 한동안 방어력과 공포 내성을 높입니다.", s =>
            {
                s.Radius = Value(4); s.CastTime = .6f; s.Cooldown = 30; s.Costs = Mana(14); s.Duration = Value(20);
                s.SelfBuffs = new[] { Buff(StatType.Armor, Value(4, Term(Wil, .3f))), Buff(StatType.FearResist, Value(.2f)) };
            });
        var retribution = Skill("SkillPalRetributionAura", "pal_retribution_aura", "응징의 오라", PaladinJob, 2, holy, null, SoulTrigger.AllySupport, Magic, SoulDamageKind.Arcane,
            "주변 동료를 근접 공격한 적이 받은 피해의 일부를 빛으로 되돌려받습니다.", s =>
            {
                s.Radius = Value(4); s.CastTime = .6f; s.Cooldown = 30; s.Costs = Mana(16); s.Duration = Value(15);
                s.SelfBuffs = new[] { Buff(StatType.Thorns, Value(.12f, Term(Wil, .004f))) };
            });
        var guardianRush = Skill("SkillPalGuardianRush", "pal_guardian_rush", "수호의 돌진", PaladinJob, 2, shield, null, SoulTrigger.AllyHurt, Phys, SoulDamageKind.Impact,
            "위험한 동료 곁으로 뛰어들어 방패로 감싸고, 적의 시선을 자신에게 끌어옵니다.", s =>
            {
                s.Range = 5f; s.CastTime = .4f; s.Cooldown = 14; s.Costs = Stamina(10); s.Duration = Value(6);
                s.LeapToTarget = true; s.WeightThreshold = 9999; // a leap to a friend: no shock on landing
                s.Barrier = Value(8, Term(Vit, 1f), Term(Wil, 1f));
                s.SelfBuffs = new[] { Buff(StatType.Threat, Value(.8f)), Buff(StatType.Armor, Value(4)) };
            });
        var hammer = Skill("SkillPalJusticeHammer", "pal_justice_hammer", "정의의 망치", PaladinJob, 2, holy, null, SoulTrigger.InRange, Magic, SoulDamageKind.Impact,
            "빛의 망치를 던져 멀리 있는 적을 기절시키고 시선을 끕니다.", s =>
            {
                s.Range = 5f; s.CastTime = .6f; s.Cooldown = 14; s.Costs = Mana(10); s.Duration = Value(4);
                s.Damage = Value(5, Term(Wil, .6f)); s.Status = St(SoulStatus.Stun, .7f, 1.5f);
                s.SelfBuffs = new[] { Buff(StatType.Threat, Value(.5f)) };
            });
        var lightVow = Skill("SkillPalLightVow", "pal_light_vow", "빛의 서약", PaladinJob, 2, holy, null, SoulTrigger.AllyHurt, Magic, SoulDamageKind.Arcane,
            "가장 다친 동료를 치유하고, 한동안 그 동료의 방어력을 높여 줍니다.", s =>
            {
                s.Range = 4f; s.CastTime = .7f; s.Cooldown = 10; s.Costs = Mana(12); s.Duration = Value(8);
                s.Heal = Value(10, Term(Wil, 1.2f)); s.SelfBuffs = new[] { Buff(StatType.Armor, Value(5, Term(Wil, .2f))) };
            });
        var divineAegis = Skill("SkillPalDivineAegis", "pal_divine_aegis", "신의 가호", PaladinJob, 3, holy, null, SoulTrigger.AllyHurt, Magic, SoulDamageKind.Arcane,
            "쓰러지기 직전의 동료를 신의 가호로 감쌉니다. 잠시 어떤 피해도 받지 않습니다.", s =>
            {
                s.Range = 5f; s.CastTime = .3f; s.Cooldown = 45; s.Costs = Mana(26); s.Instant = true; s.Untouchable = 2.5f;
            });
        var bulwark = Skill("SkillPalLightBulwark", "pal_light_bulwark", "빛의 보루", PaladinJob, 3, holy, null, SoulTrigger.AllySupport, Magic, SoulDamageKind.Arcane,
            "빛의 벽을 세워 주변 동료에게 보호막을 씌우고, 한동안 방어력과 마법 저항을 크게 높입니다.", s =>
            {
                s.Radius = Value(4); s.CastTime = .8f; s.Cooldown = 40; s.Costs = Mana(30); s.Duration = Value(8);
                s.Barrier = Value(10, Term(Wil, 1.2f), Term(Vit, .6f));
                s.SelfBuffs = new[] { Buff(StatType.Armor, Value(10, Term(Wil, .6f))), Buff(StatType.MagicResist, Value(.15f)) };
            });

        // ── 마검사: the blade carries the spell — enchants on its own sword, blows paid with MP ──
        var manaSlash = Skill("SkillSpbManaSlash", "spb_mana_slash", "마력 베기", SpellbladeJob, 1, spellblade, "sword", SoulTrigger.InRange, Magic, SoulDamageKind.Arcane,
            "검날에 마력을 둘러 벱니다. 근력과 마력이 함께 실립니다.", s =>
            {
                s.Range = 1.9f; s.CastTime = .5f; s.Cooldown = 5; s.Costs = Mana(6);
                s.Damage = Value(4, Term(Str, .6f), Term(Mag, .6f));
            });
        var flameBlade = Skill("SkillSpbFlameBlade", "spb_flame_blade", "화염검", SpellbladeJob, 1, spellblade, "sword", SoulTrigger.Encounter, Magic, SoulDamageKind.Fire,
            "적을 만나면 검에 불을 두릅니다. 한동안 베는 공격마다 화염 피해가 더해집니다.", s =>
            {
                s.Range = 6f; s.CastTime = .4f; s.Cooldown = 24; s.Costs = Mana(10); s.Duration = Value(15);
                s.SelfBuffs = new[] { Buff(StatType.FireAttack, Value(3, Term(Mag, .4f))) };
            });
        var frostBlade = Skill("SkillSpbFrostBlade", "spb_frost_blade", "서리검", SpellbladeJob, 1, spellblade, "sword", SoulTrigger.InRange, Magic, SoulDamageKind.Cold,
            "검에 서리를 두릅니다. 한동안 베는 공격마다 냉기 피해가 더해지고 냉기 저항이 오릅니다.", s =>
            {
                s.Range = 2.5f; s.CastTime = .4f; s.Cooldown = 24; s.Costs = Mana(10); s.Duration = Value(15);
                s.SelfBuffs = new[] { Buff(StatType.ColdAttack, Value(3, Term(Mag, .4f))), Buff(StatType.ColdResist, Value(.15f)) };
            });
        var thunderBlade = Skill("SkillSpbThunderBlade", "spb_thunder_blade", "뇌전검", SpellbladeJob, 2, spellblade, "sword", SoulTrigger.Encounter, Magic, SoulDamageKind.Lightning,
            "검에 번개를 두릅니다. 한동안 베는 공격마다 번개 피해가 더해지고 손이 빨라집니다.", s =>
            {
                s.Range = 6f; s.CastTime = .4f; s.Cooldown = 28; s.Costs = Mana(14); s.Duration = Value(12);
                s.SelfBuffs = new[] { Buff(StatType.LightningAttack, Value(4, Term(Mag, .5f))), Buff(StatType.ActionSpeed, Value(.1f)) };
            });
        var spellFlash = Skill("SkillSpbSpellFlash", "spb_spell_flash", "마검 일섬", SpellbladeJob, 2, spellblade, "sword", SoulTrigger.InRange, Magic, SoulDamageKind.Arcane,
            "앞으로 내달리며 마력을 실은 검으로 단숨에 벱니다.", s =>
            {
                s.Range = 3.5f; s.Advance = 2.5f; s.CastTime = .6f; s.Cooldown = 12; s.Costs = Mana(14);
                s.Damage = Value(10, Term(Str, 1f), Term(Mag, 1f));
            });
        var elementBurst = Skill("SkillSpbElementBurst", "spb_element_burst", "원소 폭발", SpellbladeJob, 2, spellblade, "sword", SoulTrigger.InRange, Magic, SoulDamageKind.Fire,
            "검에 모은 원소를 한꺼번에 터뜨려 주변의 적을 태웁니다.", s =>
            {
                s.Burst = true; s.Range = 2f; s.Radius = Value(2.4f); s.CastTime = .7f; s.Cooldown = 14; s.Costs = Mana(16);
                s.Damage = Value(8, Term(Mag, 1.1f)); s.Status = St(SoulStatus.Burn, .5f, 3, Value(2, Term(Mag, .2f)));
            });
        var arcaneWave = Skill("SkillSpbArcaneWave", "spb_arcane_wave", "검기 비전파", SpellbladeJob, 2, spellblade, "sword", SoulTrigger.InRange, Magic, SoulDamageKind.Cold,
            "검을 휘둘러 서늘한 마력의 물결을 날립니다. 일직선 위의 적을 모두 베고 느리게 만듭니다.", s =>
            {
                s.Line = true; s.Width = .6f; s.Range = 5f; s.CastTime = .6f; s.Cooldown = 10; s.Costs = Mana(12);
                s.Damage = Value(7, Term(Str, .5f), Term(Mag, .8f)); s.Status = St(SoulStatus.Chill, .4f, 3);
            });
        var manaRend = Skill("SkillSpbManaRend", "spb_mana_rend", "마력 갈취", SpellbladeJob, 2, spellblade, "sword", SoulTrigger.InRange, Magic, SoulDamageKind.Arcane,
            "벤 자리에서 적의 마력과 기력을 빼앗아 자기 것으로 삼습니다.", s =>
            {
                s.Range = 1.9f; s.CastTime = .5f; s.Cooldown = 10; s.Costs = Mana(4); s.Sap = .2f;
                s.Damage = Value(5, Term(Str, .7f), Term(Mag, .4f));
            });
        var bladeRelease = Skill("SkillSpbBladeRelease", "spb_blade_release", "마검 해방", SpellbladeJob, 3, spellblade, "sword", SoulTrigger.InRange, Magic, SoulDamageKind.Arcane,
            "검에 담아 둔 마력을 한꺼번에 풀어 주변을 휩쓸고 넘어뜨립니다.", s =>
            {
                s.Burst = true; s.Range = 2f; s.Radius = Value(3f); s.CastTime = 1f; s.Cooldown = 24; s.Costs = Mana(30); s.KnockDown = .4f;
                s.Damage = Value(18, Term(Str, 1.2f), Term(Mag, 1.8f)); s.Status = St(SoulStatus.Stun, .3f, 1.5f);
            });

        // ── 용기사: up where nothing reaches, down on the target (AirTime) ──
        var scaleThrust = Skill("SkillDrgScaleThrust", "drg_scale_thrust", "용린 찌르기", DragoonJob, 1, spear, "spear", SoulTrigger.InRange, Phys, SoulDamageKind.Pierce,
            "비늘 틈을 노리듯 깊이 찔러 갑옷을 뚫고 피를 냅니다.", s =>
            {
                s.Range = 2.6f; s.CastTime = .5f; s.Cooldown = 7; s.Costs = Stamina(8);
                s.Damage = Value(6, Term(Str, .9f)); s.Status = St(SoulStatus.Bleed, .5f, 3, Value(1, Term(Str, .1f)));
            });
        var risingThrust = Skill("SkillDrgRisingThrust", "drg_rising_thrust", "올려 찌르기", DragoonJob, 1, spear, "spear", SoulTrigger.InRange, Phys, SoulDamageKind.Pierce,
            "창끝을 아래에서 위로 쳐올려 적을 띄워 넘어뜨립니다.", s =>
            {
                s.Range = 2.4f; s.CastTime = .5f; s.Cooldown = 9; s.Costs = Stamina(9); s.KnockDown = .4f;
                s.Damage = Value(5, Term(Str, .8f), Term(Agi, .2f));
            });
        var jump = Skill("SkillDrgJumpThrust", "drg_jump_thrust", "도약 찌르기", DragoonJob, 2, spear, "spear", SoulTrigger.InRange, Phys, SoulDamageKind.Pierce,
            "높이 뛰어올라 대상에게 내리꽂힙니다. 공중에 있는 동안은 어떤 공격도 닿지 않습니다.", s =>
            {
                s.LeapToTarget = true; s.AirTime = .9f; s.WeightThreshold = 0; s.Range = 5f; s.Radius = Value(1.2f); s.CastTime = .3f; s.Cooldown = 10; s.Costs = Stamina(12);
                s.Damage = Value(8, Term(Str, 1f), Term(Agi, .4f));
            });
        var dive = Skill("SkillDrgDive", "drg_dive", "급강하", DragoonJob, 2, spear, "spear", SoulTrigger.InRange, Phys, SoulDamageKind.Impact,
            "구름 위까지 솟구쳤다가 대상 곁에 떨어져 주변을 넓게 넘어뜨립니다. 공중에 있는 동안은 어떤 공격도 닿지 않습니다.", s =>
            {
                s.LeapToTarget = true; s.AirTime = 1.4f; s.WeightThreshold = 0; s.Range = 6f; s.Radius = Value(2.2f); s.CastTime = .3f; s.Cooldown = 16; s.Costs = Stamina(18);
                s.KnockDown = .5f; s.Knockback = .6f; s.Damage = Value(14, Term(Str, 1.4f), Term(Agi, .5f));
            });
        var bloodAwaken = Skill("SkillDrgBloodAwaken", "drg_blood_awaken", "용혈 개방", DragoonJob, 2, spear, "spear", SoulTrigger.LowHealth, Phys, SoulDamageKind.Pierce,
            "궁지에 몰리면 몸속의 용의 피가 끓어오릅니다. 한동안 준 피해의 일부를 HP로 되찾고 치명타가 잘 터집니다.", s =>
            {
                s.Range = 3f; s.CastTime = .3f; s.Cooldown = 40; s.Costs = Stamina(6); s.Duration = Value(8);
                s.SelfBuffs = new[] { Buff(StatType.LifeSteal, Value(.15f)), Buff(StatType.CritChance, Value(.15f)) };
            });
        var skyLance = Skill("SkillDrgSkyLance", "drg_sky_lance", "천룡창", DragoonJob, 2, spear, "spear", SoulTrigger.InRange, Phys, SoulDamageKind.Wind,
            "창에 바람을 휘감아 길게 내지릅니다. 일직선 위의 적을 모두 꿰뚫습니다.", s =>
            {
                s.Line = true; s.Width = .7f; s.Range = 5.5f; s.CastTime = .7f; s.Cooldown = 14; s.Costs = Stamina(14);
                s.Damage = Value(12, Term(Str, 1.3f)); s.Status = St(SoulStatus.Bleed, .5f, 4, Value(2, Term(Str, .15f)));
            });
        var dragonRoar = Skill("SkillDrgDragonRoar", "drg_dragon_roar", "용의 포효", DragoonJob, 2, spear, "spear", SoulTrigger.InRange, Phys, SoulDamageKind.Fire,
            "용처럼 포효해 주변의 적을 뜨거운 숨결로 덮고 겁에 질리게 합니다.", s =>
            {
                s.Burst = true; s.Range = 2f; s.Radius = Value(2.5f); s.CastTime = .6f; s.Cooldown = 20; s.Costs = Stamina(12);
                s.Damage = Value(4, Term(Str, .4f)); s.Status = St(SoulStatus.Fear, .5f, 2);
            });
        var dragonFall = Skill("SkillDrgDragonFall", "drg_dragon_fall", "용왕 강림", DragoonJob, 3, spear, "spear", SoulTrigger.InRange, Phys, SoulDamageKind.Fire,
            "하늘 끝까지 솟구쳤다가 불길을 두르고 내려꽂힙니다. 넓은 범위를 불태우고 넘어뜨립니다. 공중에 있는 동안은 어떤 공격도 닿지 않습니다.", s =>
            {
                s.LeapToTarget = true; s.AirTime = 2.2f; s.WeightThreshold = 0; s.Range = 7f; s.Radius = Value(3.2f); s.CastTime = .4f; s.Cooldown = 28; s.Costs = Stamina(28);
                s.KnockDown = .7f; s.Knockback = .8f; s.Damage = Value(28, Term(Str, 2.4f), Term(Agi, .6f));
                s.Status = St(SoulStatus.Burn, .6f, 4, Value(3, Term(Str, .2f)), 2);
            });

        // ── 영혼술사: souls held and turned on their own kind ──
        var soulBolt = Skill("SkillSbnSoulBolt", "sbn_soul_bolt", "영혼 화살", SoulbinderJob, 1, soulcraft, null, SoulTrigger.Cast, Magic, SoulDamageKind.Arcane,
            "붙잡아 둔 영혼 한 조각을 화살처럼 날립니다.", s =>
            {
                s.ProjectileSpeed = 8; s.Range = 6; s.CastTime = .6f; s.Cooldown = 3; s.Costs = Mana(6);
                s.Damage = Value(4, Term(Mag, .8f));
            });
        var soulBind = Skill("SkillSbnSoulBind", "sbn_soul_bind", "영혼 결속", SoulbinderJob, 1, soulcraft, null, SoulTrigger.Cast, Magic, SoulDamageKind.Arcane,
            "영혼의 손이 땅에서 솟아 적을 붙잡습니다. 붙잡힌 적은 한동안 느려집니다.", s =>
            {
                s.Range = 6; s.Radius = Value(1.4f); s.CastTime = .7f; s.Cooldown = 10; s.Costs = Mana(10);
                s.Damage = Value(3, Term(Mag, .4f)); s.Status = St(SoulStatus.Slow, .7f, 3);
            });
        var soulSiphon = Skill("SkillSbnSoulSiphon", "sbn_soul_siphon", "영혼 착즙", SoulbinderJob, 2, soulcraft, null, SoulTrigger.InRange, Magic, SoulDamageKind.Arcane,
            "대상 주변 적들의 영혼을 짜내어 마력과 기력을 빼앗고, 준 피해의 일부를 HP로 되찾습니다.", s =>
            {
                s.Burst = true; s.AtTarget = true; s.Range = 5; s.Radius = Value(1.8f); s.CastTime = .9f; s.Cooldown = 12; s.Costs = Mana(12);
                s.Sap = .3f; s.Drain = .3f; s.Damage = Value(6, Term(Mag, .7f));
            });
        var soulAegis = Skill("SkillSbnSoulAegis", "sbn_soul_aegis", "영혼의 가호", SoulbinderJob, 2, soulcraft, null, SoulTrigger.AllySupport, Magic, SoulDamageKind.Arcane,
            "붙잡아 둔 영혼들이 동료 곁을 맴돌며 지킵니다. 한동안 공포 내성과 마법 저항이 오릅니다.", s =>
            {
                s.Radius = Value(4); s.CastTime = .6f; s.Cooldown = 30; s.Costs = Mana(16); s.Duration = Value(15);
                s.SelfBuffs = new[] { Buff(StatType.FearResist, Value(.3f)), Buff(StatType.MagicResist, Value(.1f, Term(Wil, .003f))) };
            });
        var wraithBurst = Skill("SkillSbnWraithBurst", "sbn_wraith_burst", "원혼 폭발", SoulbinderJob, 2, soulcraft, null, SoulTrigger.Cast, Magic, SoulDamageKind.Arcane,
            "원한 맺힌 영혼을 적 한가운데서 터뜨립니다. 맞은 적은 겁에 질립니다.", s =>
            {
                s.Range = 6; s.Radius = Value(2.4f); s.CastTime = 1f; s.Cooldown = 12; s.Costs = Mana(18);
                s.Damage = Value(10, Term(Mag, 1.2f)); s.Status = St(SoulStatus.Fear, .4f, 2);
            });
        var soulShackle = Skill("SkillSbnSoulShackle", "sbn_soul_shackle", "영혼 족쇄", SoulbinderJob, 2, soulcraft, null, SoulTrigger.Cast, Magic, SoulDamageKind.Arcane,
            "적의 영혼에 족쇄를 채워 한동안 스킬을 쓰지 못하게 합니다.", s =>
            {
                s.Range = 6; s.Radius = Value(1.2f); s.CastTime = .8f; s.Cooldown = 14; s.Costs = Mana(14);
                s.Damage = Value(4, Term(Mag, .5f)); s.Status = St(SoulStatus.Silence, .6f, 3);
            });
        var soulRip = Skill("SkillSbnSoulRip", "sbn_soul_rip", "혼 찢기", SoulbinderJob, 2, soulcraft, null, SoulTrigger.InRange, Magic, SoulDamageKind.Arcane,
            "적의 영혼을 할퀴어 몸에 두른 강화를 모두 벗겨 냅니다.", s =>
            {
                s.Range = 5; s.CastTime = .7f; s.Cooldown = 16; s.Costs = Mana(14); s.Dispel = true;
                s.Damage = Value(6, Term(Mag, .8f));
            });
        var soulStorm = Skill("SkillSbnSoulStorm", "sbn_soul_storm", "영혼 폭풍", SoulbinderJob, 3, soulcraft, null, SoulTrigger.Cast, Magic, SoulDamageKind.Arcane,
            "삼켜 온 영혼들을 한꺼번에 풀어 거센 소용돌이를 일으킵니다. 준 피해의 일부를 HP로 되찾고, 맞은 적은 겁에 질립니다.", s =>
            {
                s.Range = 6; s.Radius = Value(3.4f); s.CastTime = 1.6f; s.Cooldown = 24; s.Costs = Mana(36); s.Drain = .2f;
                s.Damage = Value(20, Term(Mag, 2f)); s.Status = St(SoulStatus.Fear, .5f, 2.5f);
            });
        UnityEngine.Object.DestroyImmediate(blank);

        // ── 성직자·수호자 skills the 성기사 shares (the big heals stay the 성직자's own) ──
        foreach (string file in new[] { "SkillHolyShield", "SkillPurify", "SkillLifeBlessing", "SkillJudgment", "SkillGuardianCry" })
        {
            var shared = Load<SoulActiveSkillData>(file);
            if (shared == null) throw new Exception(file + " is missing");
            shared.SharedJobs = new[] { PaladinJob }; EditorUtility.SetDirty(shared);
        }

        // ── the growth passives (영구 성장, SoulJobGrowth) and the 성기사's oath ──
        SoulPassiveSkillData JobPassive(string file, string id, string name, string job, string description, SoulGrowthKind growth, params SoulStatBonus[] bonuses)
            => Asset(file, (SoulPassiveSkillData item) =>
            {
                item.SoulId = id; item.SkillName = name; item.Description = description; item.AlwaysBonuses = bonuses;
                item.SoulEvent = SoulTrigger.Always; item.Every = 1; item.MapTraits = SoulMapTrait.None; item.ControlTaken = 1; item.Unshaken = false;
                item.Immune = Array.Empty<SoulStatus>(); item.Grade = 3; item.MasterLevel = 1; item.RequiredTalent = null; item.RequiredJob = job; item.OriginJob = job;
                item.Growth = growth; item.Icon = IconSprite("passive:" + id);
            });
        var oath = JobPassive("PassivePaladinOath", "paladin_oath", "기사의 서약", PaladinJob,
            "둔기와 방패를 든 채로도 신성 마법이 약해지지 않습니다.", SoulGrowthKind.None, Bonus(StatType.BattleCaster, bound));
        var feast = JobPassive("PassiveSoulFeast", "growth_soul_feast", "영혼 포식", SoulbinderJob,
            "아무도 흡수하지 않는 영혼을 삼켜 제 것으로 만듭니다. 삼킨 영혼이 쌓일수록 마력과 정신력이 영원히 오르고, 흡수한 영혼이 더 강해집니다.", SoulGrowthKind.SoulFeast);
        var dragonBlood = JobPassive("PassiveDragonBlood", "growth_dragon_blood", "용혈", DragoonJob,
            "쓰러뜨린 강적의 피가 몸에 스며듭니다. 정예와 보스를 쓰러뜨릴수록 근력과 체력이 영원히 오르고, 강적에게 더 큰 피해를 줍니다.", SoulGrowthKind.DragonBlood);

        // ── the jobs ──
        SoulStatBonus[] Stats(float str, float vit, float agi, float mag, float wil, float luk, float dur, float anti, float regen, float rec) => new[] {
            Bonus(Str, str), Bonus(Vit, vit), Bonus(Agi, agi), Bonus(Mag, mag), Bonus(Wil, wil),
            Bonus(Luk, luk), Bonus(StatType.Durability, dur), Bonus(StatType.AntiMagic, anti), Bonus(StatType.Regeneration, regen), Bonus(StatType.Recovery, rec) };
        SoulMercenaryData Job(string file, string copyOf, string id, string name, string job, SoulRole role, SoulEquipmentData[] gear, SoulActiveSkillData[] actives,
            SoulStatBonus[] stats, SoulStatBonus[] growth, SoulTalentGrant[] talents, SoulTalentData[] favored, SoulPassiveSkillData[] passives, SoulAppearancePatch look)
            => Asset(file, (SoulMercenaryData t) =>
            {
                EditorUtility.CopySerialized(Load<SoulMercenaryData>(copyOf), t); t.name = file;
                t.Id = id; t.DisplayName = name; t.Job = job; t.Role = role; t.Race = Load<SoulRaceData>("RaceHuman");
                t.StartingEquipment = gear; t.BaseStats = stats; t.GrowthWeights = growth; t.WeakGrowth = WeakGrowthOf(job);
                t.Talents = talents; t.FavoredTalents = Array.FindAll(favored, f => f != null); t.Passives = passives; t.ActiveSkills = actives; t.Look = look;
            });
        var paladin = Job("MercenaryPaladin", "MercenaryThor", "paladin", "레오릭", PaladinJob, SoulRole.Tank,
            new[] { Load<SoulEquipmentData>("EquipmentMace"), Load<SoulEquipmentData>("EquipmentWoodenBuckler") }, new[] { holyStrike, Load<SoulActiveSkillData>("SkillHolyTouch") },
            Stats(11, 18, 7, 13, 16, 6, 9, 8, 5, 8), new[] { Bonus(Vit, 2), Bonus(Wil, 2), Bonus(Mag, 1) },
            new[] { new SoulTalentGrant(holy), new SoulTalentGrant(shield) }, new[] { holy, shield, sturdy }, new[] { oath },
            new SoulAppearancePatch { Hair = "Hair3#C8A060", Helmet = "IronKnightHelmet", Armor = "CrossKnight" });
        var spellbladeJob = Job("MercenarySpellblade", "MercenaryRia", "spellblade", "엘리안", SpellbladeJob, SoulRole.Melee,
            new[] { Load<SoulEquipmentData>("EquipmentSword") }, new[] { Load<SoulActiveSkillData>("BasicSlash"), manaSlash, Load<SoulActiveSkillData>("ActionManaBreath") },
            Stats(14, 12, 12, 15, 10, 6, 5, 6, 4, 7), new[] { Bonus(Str, 2), Bonus(Mag, 2) },
            new[] { new SoulTalentGrant(spellblade), new SoulTalentGrant(Load<SoulTalentData>("TalentSword")) }, new[] { spellblade, Load<SoulTalentData>("TalentSword") }, Array.Empty<SoulPassiveSkillData>(),
            new SoulAppearancePatch { Hair = "Hair10#4060C0", Armor = "CaptainArmor" });
        var dragoon = Job("MercenaryDragoon", "MercenaryRia", "dragoon", "카일", DragoonJob, SoulRole.Melee,
            new[] { Load<SoulEquipmentData>("EquipmentHalberd") }, new[] { Load<SoulActiveSkillData>("BasicThrust"), scaleThrust },
            Stats(17, 14, 15, 4, 11, 7, 6, 5, 5, 5), new[] { Bonus(Str, 2), Bonus(Agi, 1), Bonus(Vit, 1) },
            new[] { new SoulTalentGrant(spear) }, new[] { spear, acrobat, sturdy }, new[] { dragonBlood },
            new SoulAppearancePatch { Hair = "Hair2#8A2A1A", Helmet = "HornsKnightHelmet", Armor = "HornsKnight" });
        var soulbinder = Job("MercenarySoulbinder", "MercenarySummoner", "soulbinder", "유리엔", SoulbinderJob, SoulRole.Ranged,
            new[] { Load<SoulEquipmentData>("EquipmentStaff") }, new[] { soulBolt, Load<SoulActiveSkillData>("ActionManaBreath") },
            Stats(5, 10, 9, 17, 17, 8, 4, 8, 4, 9), new[] { Bonus(Wil, 2), Bonus(Mag, 2) },
            new[] { new SoulTalentGrant(soulcraft) }, new[] { soulcraft }, new[] { feast },
            new SoulAppearancePatch { Hair = "Hair14#B0A0E0", Helmet = "NecromancerHood", Armor = "DruidRobe" });
        foreach (var t in new[] { paladin, spellbladeJob, dragoon, soulbinder })
            t.ActiveSkills = Array.FindAll(t.ActiveSkills, s => s != null);

        // ── the roster: 일반 3, 정예 6, 전설 3 a job ──
        SoulPassiveSkillData Trait(string id, string name, string description, params SoulStatBonus[] bonuses)
            => Asset("PassiveSig_" + id, (SoulPassiveSkillData item) =>
            {
                item.SoulId = "sig_" + id; item.SkillName = name; item.Description = description; item.AlwaysBonuses = bonuses;
                item.SoulEvent = SoulTrigger.Always; item.MapTraits = 0; item.Icon = IconSprite("passive:sig_" + id);
            });
        SoulRecruitData Recruit(string id, string name, SoulMercenaryData job, string race, SoulStyleRarity rarity, string title, string concept, string synopsis,
            StatType up, StatType down, SoulStatBonus[] stats, SoulStatBonus[] growth, SoulActiveSkillData[] actives, SoulPassiveSkillData trait, SoulAppearancePatch look)
            => Asset("Recruits/Recruit_" + id, (SoulRecruitData r) =>
            {
                r.Id = id; r.DisplayName = name; r.Template = job; r.Race = Load<SoulRaceData>(race); r.Rarity = rarity; r.PriceShift = 0;
                r.Title = title; r.Concept = concept; r.Synopsis = synopsis; r.Up = up; r.Down = down;
                r.Stats = stats ?? Array.Empty<SoulStatBonus>(); r.Growth = growth ?? Array.Empty<SoulStatBonus>();
                r.Talents = Array.Empty<SoulTalentGrant>(); r.Actives = actives;
                r.Passives = trait != null ? new[] { trait } : Array.Empty<SoulPassiveSkillData>();
                r.Frontline = false; r.Weapon = null; r.Look = look;
            });
        const SoulStyleRarity N = SoulStyleRarity.Normal, Elite = SoulStyleRarity.Special, Legend = SoulStyleRarity.Rare;
        SoulAppearancePatch Look(string hair, string outfit = null, string cape = null) => new SoulAppearancePatch { Hair = hair, Armor = outfit, Cape = cape };
        var holyShield = Load<SoulActiveSkillData>("SkillHolyShield");
        var guardianCry = Load<SoulActiveSkillData>("SkillGuardianCry");
        var roster = new[]
        {
            // 성기사
            Recruit("arno", "아르노", paladin, "RaceHuman", N, null, "마을 성당을 지키던 견습 기사입니다.",
                "마을 성당의 문지기로 자랐다. 기도문보다 방패 드는 법을 먼저 배웠다. 성당이 불탄 날, 지키지 못한 것을 지키러 길드에 왔다.",
                Vit, Agi, null, null, new[] { holyStrike }, null, Look("Hair4#8A6A40", "MilitiamanArmor")),
            Recruit("bern", "베른", paladin, "RaceDwarf", N, null, "느리지만 한 번 버티면 물러서지 않는 드워프 기사입니다.",
                "드워프 광산 예배당의 수호 기사. 갱도가 무너질 때 동료들 앞에서 방패를 세웠다. 그때 생긴 흉터를 훈장처럼 여긴다.",
                Vit, Agi, null, null, new[] { lightBrand }, null, Look("Hair5#6A3A20", "DwarfTunic")),
            Recruit("kale", "케일", paladin, "RaceHuman", N, null, "갓 서약을 마친 젊은 기사입니다.",
                "기사단에 들어간 지 석 달 만에 기사단이 해체되었다. 서약만은 아직 남아 있다고 믿는다. 서툴지만 동료를 먼저 감싼다.",
                Wil, Luk, null, null, new[] { devotion }, null, Look("Hair1#D8C090", "IronKnight")),
            Recruit("gideon", "기디온", paladin, "RaceHuman", Elite, "철벽의 서약", "누구보다 오래 버팁니다. 손이 느립니다.",
                "국경 성채에서 사흘 밤낮을 혼자 버텼다는 기사. 그 뒤로 사람들이 그의 방패를 성벽이라 부른다. 정작 본인은 그 이야기를 싫어한다.",
                Vit, Agi, new[] { Bonus(Vit, 7), Bonus(Wil, 3), Bonus(Agi, -2) }, new[] { Bonus(Vit, 2) }, new[] { holyStrike, guardianRush, devotion },
                Trait("gideon", "성벽", "방어력이 6 오르고 넉백 저항이 30% 오릅니다.", Bonus(StatType.Armor, 6), Bonus(StatType.KnockbackResist, .3f)),
                Look("Hair6#4A3A30", "HeavyKnightArmor")),
            Recruit("odric", "오드릭", paladin, "RaceHuman", Elite, "응징의 기사", "때리는 적에게 고스란히 되돌려줍니다.",
                "이단 심문소의 기사였다. 너무 많은 것을 보고 심문소를 떠났지만, 맞은 만큼 돌려주는 버릇은 그대로다. 신은 공정하다고 말한다.",
                Wil, Luk, new[] { Bonus(Wil, 6), Bonus(Str, 3), Bonus(Luk, -2) }, new[] { Bonus(Wil, 2) }, new[] { holyStrike, retribution, lightBrand },
                Trait("odric", "응보", "근접 공격으로 받은 피해의 15%를 되돌려주고 공포 내성이 20% 오릅니다.", Bonus(StatType.Thorns, .15f), Bonus(StatType.FearResist, .2f)),
                Look("Hair8#2A2A2A", "DarkKnight")),
            Recruit("serana", "세라나", paladin, "RaceElf", Elite, "빛의 방패", "동료가 다치기 전에 막아 줍니다. 몸은 가볍습니다.",
                "엘프 신전의 방패 무녀. 빛으로 엮은 방패를 누구보다 빨리 세운다. 지켜 낸 사람의 이름을 하나도 빠짐없이 기억한다.",
                Wil, Vit, new[] { Bonus(Wil, 7), Bonus(Mag, 3), Bonus(Vit, -2) }, new[] { Bonus(Wil, 2) }, new[] { holyStrike, holyShield, lightVow },
                Trait("serana", "빛의 손", "치유와 보호막 효과가 10% 오르고 최대 MP가 15 오릅니다.", Bonus(StatType.SpellPower, .1f), Bonus(StatType.MaxMp, 15)),
                Look("Hair11#F0E0B0", "Priest")),
            Recruit("halden", "할든", paladin, "RaceDwarf", Elite, "망치 순례자", "망치를 던져 적을 쓰러뜨립니다. 마력은 적습니다.",
                "성지를 찾아 대륙을 걸어서 돌았다는 드워프 순례자. 길에서 만난 도적은 모두 망치 한 번에 정신을 잃었다. 순례는 아직 끝나지 않았다.",
                Str, Mag, new[] { Bonus(Str, 5), Bonus(Vit, 4), Bonus(Mag, -2) }, new[] { Bonus(Str, 1), Bonus(Vit, 1) }, new[] { holyStrike, hammer },
                Trait("halden", "순례자의 망치", "기절 확률과 시간이 한 단계 오르고 치명타 확률이 5% 오릅니다.", Bonus(StatType.StatusGrade, 1), Bonus(StatType.CritChance, .05f)),
                Look("Hair5#B05A30", "GuardianTunic")),
            Recruit("yvette", "이베트", paladin, "RaceHuman", Elite, "순백의 기사", "아픈 동료부터 챙깁니다. 손이 무딥니다.",
                "전장 구호소에서 부상병을 돌보다 기사가 되었다. 갑옷 위에 늘 붕대를 감아 다닌다. 쓰러진 사람을 두고는 한 걸음도 움직이지 않는다.",
                Wil, Str, new[] { Bonus(Wil, 6), Bonus(Vit, 3), Bonus(Str, -2) }, new[] { Bonus(Wil, 2) }, new[] { holyStrike, lightVow, Load<SoulActiveSkillData>("SkillPurify") },
                Trait("yvette", "구호 기사", "부상을 치료할 때 하나 더 아물게 하고, 강화 지속 시간이 15% 늘어납니다.", Bonus(StatType.WoundMend, 1), Bonus(StatType.BuffDuration, .15f)),
                Look("Hair12#E8E0D0", "BlueKnight")),
            Recruit("rodel", "로델", paladin, "RaceBeastkin", Elite, "무리의 방패", "동료들의 앞에 서서 함성으로 북돋웁니다.",
                "무리의 맨 앞에서 늑대 떼를 막던 수인. 사람의 신을 섬기게 된 사연은 말하지 않는다. 함성 한 번이면 뒤에 선 동료들이 다시 일어선다.",
                Vit, Mag, new[] { Bonus(Vit, 5), Bonus(Str, 4), Bonus(Mag, -2) }, new[] { Bonus(Vit, 1), Bonus(Str, 1) }, new[] { holyStrike, guardianCry, guardianRush },
                Trait("rodel", "무리의 맨 앞", "곁의 동료가 받는 피해의 일부를 대신 받고, 다운 저항이 20% 오릅니다.", Bonus(StatType.GuardAura, .1f), Bonus(StatType.DownResist, .2f)),
                Look("Hair8#6A5040", "LegionaryArmor")),
            Recruit("aurelia", "아우렐리아", paladin, "RaceHuman", Legend, "새벽의 성녀", "그녀가 선 자리에는 누구도 쓰러지지 않는다고 합니다.",
                "역병의 해에 홀로 도시 하나를 지켜 냈다는 성녀 기사. 그녀가 지나간 거리에는 아침이 일찍 왔다고 한다. 던전 깊은 곳의 어둠을 걷어 내러 왔다.",
                Wil, Agi, new[] { Bonus(Wil, 10), Bonus(Vit, 5), Bonus(Mag, 4), Bonus(Str, 1) }, new[] { Bonus(Wil, 2), Bonus(Vit, 1) }, new[] { holyStrike, devotion, lightVow, divineAegis },
                Trait("aurelia", "새벽의 성녀", "치유와 보호막 효과가 25% 오르고, 곁의 동료가 HP를 조금씩 되찾으며, 강화 지속 시간이 20% 늘어납니다.",
                    Bonus(StatType.SpellPower, .25f), Bonus(StatType.RegenAura, 1.5f), Bonus(StatType.BuffDuration, .2f)),
                Look("Hair13#F8E8A0", "CrossKnight", "Cape#E8D8A0")),
            Recruit("baldur", "발두르", paladin, "RaceDwarf", Legend, "불괴의 성기사", "어떤 공격에도 무너지지 않는 드워프 성기사입니다.",
                "드워프 왕국의 마지막 성기사. 왕국이 무너질 때 왕을 지고 성문을 빠져나왔다. 그 뒤로 무너지는 것은 그의 사전에 없다.",
                Vit, Agi, new[] { Bonus(Vit, 10), Bonus(Wil, 5), Bonus(Str, 4), Bonus(StatType.Durability, 3) }, new[] { Bonus(Vit, 2), Bonus(Wil, 1) }, new[] { holyStrike, guardianRush, bulwark, guardianCry },
                Trait("baldur", "불괴", "방어력이 12, 넉백 저항이 40% 오르고, 쓰러질 피해를 한 번 버팁니다.",
                    Bonus(StatType.Armor, 12), Bonus(StatType.KnockbackResist, .4f), Bonus(StatType.DeathDefy, 1)),
                Look("Hair5#E0E0E0", "HeavyKnightArmor", "Cape#6A1A1A")),
            Recruit("michaela", "미카엘라", paladin, "RaceElf", Legend, "심판의 날개", "빛의 날개를 펼치면 적은 그 자리에서 무릎을 꿇습니다.",
                "엘프 전설 속 심판의 기사와 같은 이름을 가졌다. 사람들은 우연이라 하지만, 그녀의 망치가 떨어진 자리에는 늘 빛의 깃털이 남는다.",
                Wil, Str, new[] { Bonus(Wil, 9), Bonus(Mag, 6), Bonus(Agi, 3), Bonus(Vit, 2) }, new[] { Bonus(Wil, 2), Bonus(Mag, 1) }, new[] { holyStrike, hammer, retribution, Load<SoulActiveSkillData>("SkillJudgment") },
                Trait("michaela", "심판의 날개", "상태이상이 한 단계 강해지고, 언데드에게 주는 피해가 30%, 치명타 확률이 8% 오릅니다.",
                    Bonus(StatType.StatusGrade, 1), Bonus(StatType.HolyBane, .3f), Bonus(StatType.CritChance, .08f)),
                Look("Hair11#FFFFFF", "BlueKnight", "Cape#E0E8FF")),

            // 마검사
            Recruit("zen", "젠", spellbladeJob, "RaceHuman", N, null, "검술 도장과 마법 학원을 둘 다 그만둔 청년입니다.",
                "검술 도장에서는 마법을 쓴다고, 마법 학원에서는 검을 든다고 쫓겨났다. 둘 다 그만두지 못해 둘 다 쓰기로 했다.",
                Mag, Luk, null, null, new[] { manaSlash }, null, Look("Hair7#303040", "TravelerTunic")),
            Recruit("roy", "로이", spellbladeJob, "RaceHuman", N, null, "검에 불을 붙이는 재주만은 확실한 용병입니다.",
                "대장간 집 아들. 담금질하던 쇠에 불이 옮겨붙는 것을 보고 검에 불을 두르는 법을 혼자 깨쳤다. 다른 원소는 아직 서툴다.",
                Str, Wil, null, null, new[] { flameBlade }, null, Look("Hair2#B04020", "MilitiamanArmor")),
            Recruit("fabian", "파비안", spellbladeJob, "RaceElf", N, null, "서늘한 검을 쓰는 엘프 검사입니다.",
                "눈 덮인 엘프 마을의 경비병. 추위에 무뎌진 손으로 검을 쥐다 보니 검날에 서리가 앉기 시작했다. 본인은 그게 마법인 줄 몰랐다.",
                Mag, Vit, null, null, new[] { frostBlade }, null, Look("Hair11#C0D8F0", "ElfTunic")),
            Recruit("sigrid", "시그리드", spellbladeJob, "RaceHuman", Elite, "뇌검", "번개처럼 빠르게 벱니다. 몸은 약합니다.",
                "폭풍우 치는 밤에 벼락 맞은 검을 주웠다. 그날부터 검을 휘두를 때마다 손끝이 찌릿하다. 빠른 것만큼은 누구에게도 지지 않는다.",
                Agi, Vit, new[] { Bonus(Agi, 6), Bonus(Mag, 4), Bonus(Vit, -2) }, new[] { Bonus(Agi, 2) }, new[] { manaSlash, thunderBlade, spellFlash },
                Trait("sigrid", "번개 손", "공격에 번개 피해가 4 더해지고 행동 속도가 5% 빨라집니다.", Bonus(StatType.LightningAttack, 4), Bonus(StatType.ActionSpeed, .05f)),
                Look("Hair9#E8E060", "Samurai")),
            Recruit("kaz", "카즈", spellbladeJob, "RaceBeastkin", Elite, "불꽃 송곳니", "불붙은 검으로 거칠게 몰아칩니다. 마력이 쉽게 바닥납니다.",
                "화산 기슭 부족의 전사. 부족의 무당이 검에 불을 깃들여 주었다. 싸울 때마다 그 불이 꺼질까 두려워 더 세게 휘두른다.",
                Str, Wil, new[] { Bonus(Str, 6), Bonus(Mag, 3), Bonus(Wil, -2) }, new[] { Bonus(Str, 2) }, new[] { manaSlash, flameBlade, elementBurst },
                Trait("kaz", "불꽃 송곳니", "공격에 화염 피해가 4 더해지고 화상 저항이 30% 오릅니다.", Bonus(StatType.FireAttack, 4), Bonus(StatType.BurnResist, .3f)),
                Look("Hair8#C05020", "BanditTunic")),
            Recruit("estelle", "에스텔", spellbladeJob, "RaceElf", Elite, "서리 무희", "검기를 날려 멀리서도 적을 얼립니다. 근력은 약합니다.",
                "엘프 궁정의 검무를 추던 무희. 춤사위에 마력을 실으면 검기가 서리가 되어 날아간다. 관객이 적으로 바뀌었을 뿐이라고 말한다.",
                Mag, Str, new[] { Bonus(Mag, 7), Bonus(Agi, 3), Bonus(Str, -2) }, new[] { Bonus(Mag, 2) }, new[] { manaSlash, frostBlade, arcaneWave },
                Trait("estelle", "서리 무희", "공격에 냉기 피해가 4 더해지고 냉기 상태이상 확률이 오릅니다.", Bonus(StatType.ColdAttack, 4), Bonus(StatType.StatusGrade, 1)),
                Look("Hair13#A0C8F0", "MusketeerTunic")),
            Recruit("ludvik", "루드빅", spellbladeJob, "RaceHuman", Elite, "마력 사냥꾼", "적의 마력을 빼앗아 오래 싸웁니다.",
                "마법사 사냥꾼 집단에서 자랐다. 적의 마력을 검으로 빨아들이는 법을 배웠다. 정작 자신도 마법을 쓴다는 것은 비밀이다.",
                Wil, Luk, new[] { Bonus(Wil, 5), Bonus(Mag, 4), Bonus(Luk, -2) }, new[] { Bonus(Wil, 1), Bonus(Mag, 1) }, new[] { manaSlash, manaRend },
                Trait("ludvik", "마력 사냥꾼", "적을 쓰러뜨리면 MP를 5 되찾고 마법 저항이 10% 오릅니다.", Bonus(StatType.KillMana, 5), Bonus(StatType.MagicResist, .1f)),
                Look("Hair6#3A3A3A", "Gladiator")),
            Recruit("mireille", "미레유", spellbladeJob, "RaceHuman", Elite, "학원의 이단아", "마법이 강한 대신 검이 가볍습니다.",
                "마법 학원 최연소 수석. 지팡이 대신 검을 쓰겠다고 선언해 학원을 발칵 뒤집었다. 검이 지팡이보다 낫다는 논문을 아직 쓰는 중이다.",
                Mag, Vit, new[] { Bonus(Mag, 8), Bonus(Wil, 2), Bonus(Vit, -2) }, new[] { Bonus(Mag, 2) }, new[] { manaSlash, elementBurst, Load<SoulActiveSkillData>("ActionManaBreath") },
                Trait("mireille", "검의 논문", "MP를 쓰는 스킬의 효과가 10% 오르고 최대 MP가 15 오릅니다.", Bonus(StatType.SpellPower, .1f), Bonus(StatType.MaxMp, 15)),
                Look("Hair12#6040A0", "BlueWizardTunic")),
            Recruit("tarik", "타리크", spellbladeJob, "RaceDwarf", Elite, "룬 검사", "검에 새긴 룬으로 단단하게 싸웁니다. 발이 느립니다.",
                "드워프 룬 장인의 막내. 형들이 갑옷에 룬을 새길 때 혼자 검에 새겼다. 검이 빛날 때마다 형들의 잔소리가 떠오른다.",
                Vit, Agi, new[] { Bonus(Vit, 5), Bonus(Str, 3), Bonus(Mag, 2), Bonus(Agi, -2) }, new[] { Bonus(Vit, 1), Bonus(Str, 1) }, new[] { manaSlash, spellFlash },
                Trait("tarik", "룬 갑주", "받는 피해의 10%를 MP로 막고 방어력이 4 오릅니다.", Bonus(StatType.ManaShield, .1f), Bonus(StatType.Armor, 4)),
                Look("Hair5#7A5A3A", "DwarfTunic")),
            Recruit("igraine", "이그레인", spellbladeJob, "RaceElf", Legend, "원소의 검희", "세 원소를 모두 검에 두르는 전설의 검사입니다.",
                "불과 얼음과 번개를 한 검에 담았다는 엘프 검희. 그녀의 검은 휘두를 때마다 다른 색으로 빛난다. 던전의 원소들이 그녀를 시험하러 부른다고 한다.",
                Mag, Vit, new[] { Bonus(Mag, 9), Bonus(Agi, 5), Bonus(Str, 4), Bonus(Wil, 2) }, new[] { Bonus(Mag, 2), Bonus(Agi, 1) }, new[] { manaSlash, flameBlade, thunderBlade, bladeRelease },
                Trait("igraine", "원소의 검희", "공격에 화염·냉기·번개 피해가 3씩 더해지고, MP를 쓰는 스킬의 효과가 15% 오릅니다.",
                    Bonus(StatType.FireAttack, 3), Bonus(StatType.ColdAttack, 3), Bonus(StatType.LightningAttack, 3), Bonus(StatType.SpellPower, .15f)),
                Look("Hair13#E0F0FF", "Samurai", "Cape#4060C0")),
            Recruit("kairos", "카이로스", spellbladeJob, "RaceHuman", Legend, "일섬의 마검", "눈 깜짝할 사이 적진을 가로지릅니다.",
                "한 번 검을 뽑으면 이미 적진 너머에 서 있다는 마검사. 그 검을 본 사람은 빛줄기 하나만 기억한다. 더 빠른 상대를 찾아 던전에 들어왔다.",
                Agi, Wil, new[] { Bonus(Agi, 8), Bonus(Str, 6), Bonus(Mag, 5), Bonus(Vit, 1) }, new[] { Bonus(Agi, 2), Bonus(Str, 1) }, new[] { manaSlash, spellFlash, arcaneWave, bladeRelease },
                Trait("kairos", "일섬", "공격이 15% 확률로 두 번 들어가고, 치명타 확률이 10%, 치명타 피해가 25% 오릅니다.",
                    Bonus(StatType.DoubleHit, .15f), Bonus(StatType.CritChance, .1f), Bonus(StatType.CritDamage, .25f)),
                Look("Hair1#1A1A2A", "DarkKnight", "Cape#2A1A4A")),
            Recruit("askaron", "아스카론", spellbladeJob, "RaceDwarf", Legend, "마검의 대장장이", "자신이 벼린 마검으로 싸우는 드워프 장인입니다.",
                "전설의 마검을 벼려 냈다는 드워프 대장장이. 마검을 원하는 자가 많아 결국 자신이 들고 다니기로 했다. 검을 시험할 상대를 늘 찾는다.",
                Str, Agi, new[] { Bonus(Str, 9), Bonus(Vit, 6), Bonus(Mag, 4), Bonus(Agi, -1) }, new[] { Bonus(Str, 2), Bonus(Vit, 1) }, new[] { manaSlash, manaRend, elementBurst, bladeRelease },
                Trait("askaron", "마검 장인", "대상 방어력의 25%를 무시하고, 받는 피해의 15%를 MP로 막으며, 정예·보스에게 주는 피해가 15% 오릅니다.",
                    Bonus(StatType.ArmorShred, .25f), Bonus(StatType.ManaShield, .15f), Bonus(StatType.EliteDamage, .15f)),
                Look("Hair5#C04020", "HeavyKnightArmor", "Cape#8A3A1A")),

            // 용기사
            Recruit("hagen", "하겐", dragoon, "RaceHuman", N, null, "높이 뛰는 것만은 자신 있는 창병입니다.",
                "산골 마을에서 바위 사이를 뛰어다니며 자랐다. 창을 들고도 지붕까지 뛰어오른다. 용을 본 적은 없지만 언젠가 잡겠다고 한다.",
                Agi, Mag, null, null, new[] { scaleThrust }, null, Look("Hair4#6A4A2A", "CavalrymanArmor")),
            Recruit("orin", "오린", dragoon, "RaceDwarf", N, null, "드워프치고는 뜀박질이 좋은 창병입니다.",
                "드워프 마을 최초로 창을 든 사람. 다들 도끼를 권했지만 창이 더 멀리 닿는다고 고집했다. 뛰어오를 때 수염이 휘날리는 게 자랑이다.",
                Str, Agi, null, null, new[] { risingThrust }, null, Look("Hair5#A05A30", "DwarfTunic")),
            Recruit("bjorn", "비요른", dragoon, "RaceHuman", N, null, "용 사냥꾼 마을 출신의 젊은 창병입니다.",
                "대대로 용을 사냥했다는 마을에서 태어났다. 마지막 용이 사라진 지 백 년이 넘었지만 마을은 아직 창을 벼린다. 그 창을 들고 던전으로 왔다.",
                Str, Mag, null, null, new[] { scaleThrust }, null, Look("Hair3#C8A060", "Spartan")),
            Recruit("silva", "실바", dragoon, "RaceElf", Elite, "바람 타는 자", "가볍게 뛰어 오래 머뭅니다. 몸은 약합니다.",
                "엘프 숲의 나무 위에서만 살았다는 창술사. 땅을 밟는 것보다 공중에 있는 시간이 더 길다. 내려올 때는 늘 적의 머리 위다.",
                Agi, Vit, new[] { Bonus(Agi, 7), Bonus(Str, 3), Bonus(Vit, -2) }, new[] { Bonus(Agi, 2) }, new[] { scaleThrust, jump, skyLance },
                Trait("silva", "바람 타기", "이동 속도가 10% 오르고 회피가 5% 오릅니다.", Bonus(StatType.MoveSpeed, .1f), Bonus(StatType.Evasion, .05f)),
                Look("Hair11#80C080", "ElfTunic")),
            Recruit("drake", "드레이크", dragoon, "RaceHuman", Elite, "비늘 갑주", "용 비늘 갑옷을 입고 버팁니다. 발이 느립니다.",
                "어디서 났는지 모를 용 비늘 갑옷을 물려받았다. 갑옷이 무거워 뛰어오르는 데 남보다 힘이 든다. 대신 떨어질 때 땅이 더 크게 흔들린다.",
                Vit, Agi, new[] { Bonus(Vit, 6), Bonus(Str, 4), Bonus(Agi, -2) }, new[] { Bonus(Vit, 2) }, new[] { scaleThrust, dive },
                Trait("drake", "용 비늘", "방어력이 6 오르고 화염 저항이 20% 오릅니다.", Bonus(StatType.Armor, 6), Bonus(StatType.FireResist, .2f)),
                Look("Hair2#5A2A1A", "HornsKnight")),
            Recruit("rainer", "라이너", dragoon, "RaceHuman", Elite, "창날 폭풍", "꿰뚫는 찌르기로 일렬의 적을 쓸어 버립니다.",
                "기병대의 창끝이었다. 말이 쓰러진 날 제 발로 뛰어올라 적장을 꿰뚫었다. 그날 이후 말보다 다리를 더 믿는다.",
                Str, Mag, new[] { Bonus(Str, 7), Bonus(Agi, 3), Bonus(Mag, -2) }, new[] { Bonus(Str, 2) }, new[] { scaleThrust, skyLance, risingThrust },
                Trait("rainer", "창날 폭풍", "대상 방어력의 15%를 무시하고 치명타 확률이 5% 오릅니다.", Bonus(StatType.ArmorShred, .15f), Bonus(StatType.CritChance, .05f)),
                Look("Hair7#3A2A20", "TournamentArmor")),
            Recruit("kira", "키라", dragoon, "RaceBeastkin", Elite, "사냥매", "높은 곳에서 약한 적을 노려 내리꽂힙니다.",
                "매를 길들이던 수인 사냥꾼. 매가 하늘에서 사냥하는 모습을 보며 뛰어오르는 법을 익혔다. 약해진 사냥감은 절대 놓치지 않는다.",
                Agi, Mag, new[] { Bonus(Agi, 5), Bonus(Str, 4), Bonus(Mag, -2) }, new[] { Bonus(Agi, 1), Bonus(Str, 1) }, new[] { scaleThrust, jump },
                Trait("kira", "사냥매", "체력이 낮은 적에게 주는 피해가 30% 오르고 명중이 5% 오릅니다.", Bonus(StatType.ExecuteBonus, .3f), Bonus(StatType.Accuracy, .05f)),
                Look("Hair8#8A6A40", "ArcherTunic")),
            Recruit("eivind", "에이빈", dragoon, "RaceHuman", Elite, "포효하는 창", "용처럼 포효해 적을 질리게 합니다.",
                "용의 울음소리를 흉내 내는 것이 특기였다. 던전에서 그 소리를 내자 고블린들이 달아났다. 그 뒤로는 진지하게 연습한다.",
                Wil, Luk, new[] { Bonus(Wil, 5), Bonus(Vit, 4), Bonus(Luk, -2) }, new[] { Bonus(Wil, 1), Bonus(Vit, 1) }, new[] { scaleThrust, dragonRoar, risingThrust },
                Trait("eivind", "용의 목청", "공포 내성이 30% 오르고, 곁의 적이 겁에 질리기 쉬워집니다.", Bonus(StatType.FearResist, .3f), Bonus(StatType.FearAura, .1f)),
                Look("Hair9#B08040", "CaptainArmor")),
            Recruit("sven", "스벤", dragoon, "RaceDwarf", Elite, "피를 마시는 자", "다칠수록 거세집니다. 마력은 없습니다.",
                "광산을 습격한 비룡과 싸우다 그 피를 뒤집어썼다. 그날부터 상처가 깊을수록 힘이 솟는다. 본인은 저주라고 부른다.",
                Str, Mag, new[] { Bonus(Str, 5), Bonus(Vit, 5), Bonus(Mag, -2) }, new[] { Bonus(Str, 1), Bonus(Vit, 1) }, new[] { scaleThrust, bloodAwaken },
                Trait("sven", "비룡의 피", "체력이 낮을 때 주는 피해가 20% 오르고 준 피해의 5%를 HP로 되찾습니다.", Bonus(StatType.LowHpDamage, .2f), Bonus(StatType.LifeSteal, .05f)),
                Look("Hair5#6A2A1A", "Gladiator")),
            Recruit("sieg", "지크", dragoon, "RaceHuman", Legend, "용살자", "용을 쓰러뜨렸다는 전설의 용기사입니다.",
                "마지막 용을 쓰러뜨리고 그 피를 마셨다는 용기사. 그 뒤로 늙지도 지치지도 않는다는 소문이 돈다. 던전 깊은 곳에 용이 산다는 말을 듣고 왔다.",
                Str, Mag, new[] { Bonus(Str, 10), Bonus(Vit, 5), Bonus(Agi, 4), Bonus(Wil, 1) }, new[] { Bonus(Str, 2), Bonus(Vit, 1) }, new[] { scaleThrust, dive, bloodAwaken, dragonFall },
                Trait("sieg", "용살자", "정예·보스에게 주는 피해가 25% 오르고, 화염 저항이 30%, 공포 내성이 30% 오릅니다.",
                    Bonus(StatType.EliteDamage, .25f), Bonus(StatType.FireResist, .3f), Bonus(StatType.FearResist, .3f)),
                Look("Hair1#D8C090", "HornsKnight", "Cape#8A1A1A")),
            Recruit("astrid", "아스트리드", dragoon, "RaceElf", Legend, "하늘의 창", "땅에 발을 디디는 모습을 본 사람이 없습니다.",
                "엘프들이 하늘의 창이라 부르는 용기사. 전장에서 그녀를 본 사람은 하늘을 가르는 그림자만 기억한다. 내려올 때마다 전장이 바뀌어 있다.",
                Agi, Vit, new[] { Bonus(Agi, 10), Bonus(Str, 6), Bonus(Wil, 2), Bonus(Luk, 2) }, new[] { Bonus(Agi, 2), Bonus(Str, 1) }, new[] { scaleThrust, jump, skyLance, dragonFall },
                Trait("astrid", "하늘의 창", "이동 속도가 15%, 치명타 확률이 12%, 치명타 피해가 25% 오릅니다.",
                    Bonus(StatType.MoveSpeed, .15f), Bonus(StatType.CritChance, .12f), Bonus(StatType.CritDamage, .25f)),
                Look("Hair13#F0F0FF", "Samurai", "Cape#C0D8FF")),
            Recruit("regina", "레기나", dragoon, "RaceBeastkin", Legend, "화룡의 무녀", "용의 불을 품은 창으로 전장을 태웁니다.",
                "화룡을 섬기는 부족의 무녀이자 전사. 부족이 사라질 때 화룡의 불씨를 창에 담아 나왔다. 그 불이 꺼지기 전에 새 주인을 찾아야 한다고 한다.",
                Wil, Mag, new[] { Bonus(Wil, 8), Bonus(Str, 7), Bonus(Vit, 5) }, new[] { Bonus(Str, 2), Bonus(Wil, 1) }, new[] { risingThrust, dragonRoar, dive, dragonFall },
                Trait("regina", "화룡의 불씨", "공격에 화염 피해가 6 더해지고, 상태이상이 한 단계 강해지며, 화상 저항이 50% 오릅니다.",
                    Bonus(StatType.FireAttack, 6), Bonus(StatType.StatusGrade, 1), Bonus(StatType.BurnResist, .5f)),
                Look("Hair8#E04020", "HornsKnight", "Cape#C04010")),

            // 영혼술사
            Recruit("misha", "미샤", soulbinder, "RaceHuman", N, null, "떠도는 영혼과 이야기를 나누는 아이였습니다.",
                "어릴 때부터 아무도 없는 곳을 보고 웃었다. 그곳에 영혼이 있다는 것을 알게 된 건 한참 뒤였다. 이제는 영혼을 붙잡는 법도 안다.",
                Wil, Str, null, null, new[] { soulBolt }, null, Look("Hair12#A08060", "MonkRobe")),
            Recruit("ruen", "루엔", soulbinder, "RaceElf", N, null, "숲의 영혼을 달래던 엘프 무당입니다.",
                "엘프 숲에서 길 잃은 영혼을 달래 보내던 무당. 보내지 못한 영혼들이 그를 따라다니기 시작했다. 그들을 데리고 던전에 왔다.",
                Mag, Str, null, null, new[] { soulBind }, null, Look("Hair11#90B090", "DruidRobe")),
            Recruit("danya", "다냐", soulbinder, "RaceHuman", N, null, "영혼을 모으는 것이 취미인 별난 술사입니다.",
                "영혼을 병에 담아 모으는 별난 취미가 있다. 병마다 이름표를 붙여 두고 가끔 말을 건다. 모은 영혼이 굶지 않게 던전에 데려간다.",
                Mag, Agi, null, null, new[] { soulBolt }, null, Look("Hair6#5A3A6A", "TravelerTunic")),
            Recruit("sonya", "소냐", soulbinder, "RaceHuman", Elite, "영혼 사냥꾼", "적의 영혼을 짜내 버팁니다. 몸은 약합니다.",
                "영혼을 사고파는 뒷골목에서 자랐다. 영혼을 다루는 손이 누구보다 빠르다. 이제는 팔지 않고 먹는다.",
                Mag, Vit, new[] { Bonus(Mag, 7), Bonus(Wil, 3), Bonus(Vit, -2) }, new[] { Bonus(Mag, 2) }, new[] { soulBolt, soulSiphon, soulBind },
                Trait("sonya", "영혼 사냥꾼", "적이 영혼을 남길 확률이 10% 오르고 준 피해의 5%를 HP로 되찾습니다.", Bonus(StatType.SoulFind, .1f), Bonus(StatType.LifeSteal, .05f)),
                Look("Hair9#3A2A3A", "ThiefTunic")),
            Recruit("irena", "이레나", soulbinder, "RaceElf", Elite, "영혼의 방패", "영혼들로 동료를 감쌉니다. 발이 느립니다.",
                "엘프 무덤을 지키던 영혼들이 그녀를 주인으로 골랐다. 그 영혼들은 그녀의 동료를 제 몸처럼 지킨다. 그녀는 영혼들에게 고맙다는 말을 잊지 않는다.",
                Wil, Agi, new[] { Bonus(Wil, 7), Bonus(Mag, 3), Bonus(Agi, -2) }, new[] { Bonus(Wil, 2) }, new[] { soulBolt, soulAegis },
                Trait("irena", "영혼의 방패", "강화 효과가 10% 오르고 강화 지속 시간이 15% 늘어납니다.", Bonus(StatType.SpellPower, .1f), Bonus(StatType.BuffDuration, .15f)),
                Look("Hair13#D0C0F0", "Priest")),
            Recruit("mora", "모라", soulbinder, "RaceHuman", Elite, "원혼의 목소리", "원한 맺힌 영혼으로 적을 겁줍니다.",
                "억울하게 죽은 영혼들의 이야기를 들어 주는 사람. 영혼들은 그녀를 위해 기꺼이 적에게 달려든다. 그녀가 우는 것을 본 사람은 없다.",
                Mag, Luk, new[] { Bonus(Mag, 6), Bonus(Wil, 3), Bonus(Luk, -2) }, new[] { Bonus(Mag, 1), Bonus(Wil, 1) }, new[] { soulBolt, wraithBurst, soulBind },
                Trait("mora", "원혼의 목소리", "상태이상이 한 단계 강해지고 공포 내성이 30% 오릅니다.", Bonus(StatType.StatusGrade, 1), Bonus(StatType.FearResist, .3f)),
                Look("Hair1#1A1A1A", "DarkNecromant")),
            Recruit("kes", "케스", soulbinder, "RaceBeastkin", Elite, "영혼 사슬", "영혼에 족쇄를 채워 적의 스킬을 막습니다. 마력이 적습니다.",
                "사냥감의 영혼을 사슬로 묶는 부족의 주술사. 몸이 튼튼해 앞에 서는 것도 두려워하지 않는다. 사슬은 늘 허리에 감고 다닌다.",
                Vit, Mag, new[] { Bonus(Vit, 5), Bonus(Wil, 4), Bonus(Mag, -1) }, new[] { Bonus(Vit, 1), Bonus(Wil, 1) }, new[] { soulBolt, soulShackle },
                Trait("kes", "사슬 주술", "최대 HP가 30 오르고 마법 저항이 10% 오릅니다.", Bonus(StatType.MaxHp, 30), Bonus(StatType.MagicResist, .1f)),
                Look("Hair8#5A4030", "BanditTunic")),
            Recruit("ella", "엘라", soulbinder, "RaceElf", Elite, "영혼 찢는 손", "적의 강화를 벗겨 내는 데 능합니다.",
                "엘프 마탑의 해주사. 저주와 축복을 가리지 않고 벗겨 낸다. 적의 강화가 사라질 때의 표정을 가장 좋아한다.",
                Mag, Vit, new[] { Bonus(Mag, 6), Bonus(Agi, 3), Bonus(Vit, -1) }, new[] { Bonus(Mag, 2) }, new[] { soulBolt, soulRip, soulShackle },
                Trait("ella", "해주사", "MP를 쓰는 스킬의 효과가 8% 오르고 최대 MP가 20 오릅니다.", Bonus(StatType.SpellPower, .08f), Bonus(StatType.MaxMp, 20)),
                Look("Hair14#E0D0FF", "BlueWizardTunic")),
            Recruit("nir", "니르", soulbinder, "RaceDwarf", Elite, "납골당의 술사", "삼킨 영혼으로 단단해지는 드워프 술사입니다. 발이 느립니다.",
                "드워프 납골당에 잠든 조상들의 영혼을 모신다. 조상들은 그에게 힘을 빌려주는 대신 잔소리를 한다. 던전의 영혼들도 그 잔소리를 듣게 될 것이다.",
                Wil, Agi, new[] { Bonus(Wil, 5), Bonus(Vit, 4), Bonus(Agi, -2) }, new[] { Bonus(Wil, 1), Bonus(Vit, 1) }, new[] { soulBolt, soulSiphon },
                Trait("nir", "조상의 잔소리", "부상이 30% 느리게 쌓이고 MP 회복 속도가 15% 빨라집니다.", Bonus(StatType.WoundResist, .3f), Bonus(StatType.ManaRegenRate, .15f)),
                Look("Hair5#8A7A60", "MonkRobe")),
            Recruit("amelia", "아밀리아", soulbinder, "RaceHuman", Legend, "천 개의 영혼", "천 개의 영혼을 삼켰다는 술사입니다.",
                "천 개의 영혼을 삼키고도 자신을 잃지 않았다는 술사. 그녀의 그림자에는 천 개의 얼굴이 비친다고 한다. 천한 번째 영혼을 찾아 던전에 왔다.",
                Mag, Str, new[] { Bonus(Mag, 10), Bonus(Wil, 6), Bonus(Vit, 2), Bonus(Luk, 2) }, new[] { Bonus(Mag, 2), Bonus(Wil, 1) }, new[] { soulBolt, soulSiphon, wraithBurst, soulStorm },
                Trait("amelia", "천 개의 영혼", "MP를 쓰는 스킬의 효과가 25% 오르고, 적이 영혼을 남길 확률이 15%, 적을 쓰러뜨리면 MP를 5 되찾습니다.",
                    Bonus(StatType.SpellPower, .25f), Bonus(StatType.SoulFind, .15f), Bonus(StatType.KillMana, 5)),
                Look("Hair12#C0A0E0", "DarkNecromant", "Cape#3A1A5A")),
            Recruit("erebos", "에레보스", soulbinder, "RaceElf", Legend, "영혼의 문지기", "저승의 문을 지키던 엘프라고 전해집니다.",
                "저승의 문을 지키다 문이 닫히는 바람에 이승에 남았다는 엘프. 그 앞에서는 어떤 영혼도 길을 잃지 않는다. 문을 다시 열 방법을 찾고 있다.",
                Wil, Str, new[] { Bonus(Wil, 10), Bonus(Mag, 6), Bonus(Vit, 4) }, new[] { Bonus(Wil, 2), Bonus(Mag, 1) }, new[] { soulBolt, soulAegis, soulShackle, soulStorm },
                Trait("erebos", "저승 문지기", "공포 내성이 40%, 마법 저항이 15% 오르고, 쓰러질 피해를 한 번 버팁니다.",
                    Bonus(StatType.FearResist, .4f), Bonus(StatType.MagicResist, .15f), Bonus(StatType.DeathDefy, 1)),
                Look("Hair14#F0F0F0", "MonkRobe", "Cape#1A1A2A")),
            Recruit("bellona", "벨로나", soulbinder, "RaceBeastkin", Legend, "영혼 포식자", "영혼을 먹을수록 강해지는 굶주린 술사입니다.",
                "영혼을 먹어야 사는 저주를 타고난 수인. 굶주림을 이기려 던전의 영혼을 쫓는다. 배가 부를 때의 그녀는 누구보다 상냥하다.",
                Mag, Agi, new[] { Bonus(Mag, 9), Bonus(Vit, 6), Bonus(Wil, 5) }, new[] { Bonus(Mag, 2), Bonus(Vit, 1) }, new[] { soulBind, soulRip, wraithBurst, soulStorm },
                Trait("bellona", "굶주림", "준 피해의 10%를 HP로 되찾고, 적을 쓰러뜨리면 최대 MP의 일부를 되찾으며, 체력이 낮은 적에게 주는 피해가 20% 오릅니다.",
                    Bonus(StatType.LifeSteal, .1f), Bonus(StatType.KillMana, 8), Bonus(StatType.ExecuteBonus, .2f)),
                Look("Hair8#4A2A4A", "DarkNecromant", "Cape#5A1A2A")),
        };

        // ── where they are found: the training ground, the books, the guild ──
        foreach (var skill in made) if (!TrainingActives.Contains(skill)) TrainingActives.Add(skill);
        TrainingActives.RemoveAll(s => s == null);
        foreach (var dungeon in All<SoulDungeonData>())
        {
            var books = new List<SoulActiveSkillData>(dungeon.SkillBooks ?? Array.Empty<SoulActiveSkillData>());
            books.RemoveAll(s => s == null);
            foreach (var skill in made) if (!books.Contains(skill)) books.Add(skill);
            dungeon.SkillBooks = books.ToArray(); EditorUtility.SetDirty(dungeon);
        }
        foreach (var village in All<SoulVillageData>())
        {
            var templates = new List<SoulMercenaryData>(village.HireTemplates);
            foreach (var job in new[] { paladin, spellbladeJob, dragoon, soulbinder }) if (!templates.Contains(job)) templates.Add(job);
            village.HireTemplates = templates.ToArray(); village.AllMercenaries = All<SoulMercenaryData>();
            var recruits = new List<SoulRecruitData>(village.Recruits);
            foreach (var recruit in roster) if (!recruits.Contains(recruit)) recruits.Add(recruit);
            village.Recruits = recruits.ToArray();
            var pool = new List<SoulActiveSkillData>(village.TrainingActives);
            pool.RemoveAll(s => s == null);
            foreach (var skill in made) if (!pool.Contains(skill)) pool.Add(skill);
            village.TrainingActives = pool.ToArray(); village.AllSkills = All<SoulActiveSkillData>(); village.AllTalents = All<SoulTalentData>();
            village.AllPassives = All<SoulPassiveSkillData>();
            EditorUtility.SetDirty(village);
        }
        ApplyCastTweens();
        AssetDatabase.SaveAssets();
        Debug.Log($"New jobs applied: {string.Join("·", NewJobs)}, {made.Count} skills, {roster.Length} recruits.");
    }

    static readonly (string key, IconArt.Glyph glyph, string hex, IconArt.Bg back, IconArt.Frame frame, IconArt.Badge badge)[] NewJobIcons =
    {
        ("job:paladin", IconArt.Glyph.Cross, "F0D070", IconArt.Bg.Burst, IconArt.Frame.Round, IconArt.Badge.None),
        ("job:spellblade", IconArt.Glyph.Sword, "9070F0", IconArt.Bg.Burst, IconArt.Frame.Round, IconArt.Badge.None),
        ("job:dragoon", IconArt.Glyph.Arrows, "E05030", IconArt.Bg.Burst, IconArt.Frame.Round, IconArt.Badge.None),
        ("job:soulbinder", IconArt.Glyph.Aura, "B080F0", IconArt.Bg.Burst, IconArt.Frame.Round, IconArt.Badge.None),
        ("skill:pal_holy_strike", IconArt.Glyph.Fist, "F0E0A0", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.Plus),
        ("skill:pal_light_brand", IconArt.Glyph.Star, "F0D070", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.Down),
        ("skill:pal_devotion_aura", IconArt.Glyph.Aura, "F0E0A0", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.Up),
        ("skill:pal_retribution_aura", IconArt.Glyph.Aura, "F08050", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.Bolt),
        ("skill:pal_guardian_rush", IconArt.Glyph.Shield, "F0D070", IconArt.Bg.Split, IconArt.Frame.Double, IconArt.Badge.Plus),
        ("skill:pal_justice_hammer", IconArt.Glyph.Anvil, "F0D070", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.Bolt),
        ("skill:pal_light_vow", IconArt.Glyph.Heart, "F0E0A0", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.Up),
        ("skill:pal_divine_aegis", IconArt.Glyph.Cross, "FFF0B0", IconArt.Bg.Halo, IconArt.Frame.Rivet, IconArt.Badge.Star),
        ("skill:pal_light_bulwark", IconArt.Glyph.Shield, "FFF0B0", IconArt.Bg.Halo, IconArt.Frame.Rivet, IconArt.Badge.Up),
        ("skill:spb_mana_slash", IconArt.Glyph.Sword, "A080F0", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.None),
        ("skill:spb_flame_blade", IconArt.Glyph.Flame, "F07030", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.Up),
        ("skill:spb_frost_blade", IconArt.Glyph.Sword, "80C8F0", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.Up),
        ("skill:spb_thunder_blade", IconArt.Glyph.Bolt, "F0E040", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.Up),
        ("skill:spb_spell_flash", IconArt.Glyph.Boot, "A080F0", IconArt.Bg.Split, IconArt.Frame.Double, IconArt.Badge.Bolt),
        ("skill:spb_element_burst", IconArt.Glyph.Flame, "F0A040", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.Plus),
        ("skill:spb_arcane_wave", IconArt.Glyph.Spiral, "90B0F0", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.None),
        ("skill:spb_mana_rend", IconArt.Glyph.Drop, "A080F0", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.Minus),
        ("skill:spb_blade_release", IconArt.Glyph.Sword, "C090FF", IconArt.Bg.Halo, IconArt.Frame.Rivet, IconArt.Badge.Bolt),
        ("skill:drg_scale_thrust", IconArt.Glyph.Arrows, "E0D0C0", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.None),
        ("skill:drg_rising_thrust", IconArt.Glyph.Arrows, "C0A080", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.Up),
        ("skill:drg_jump_thrust", IconArt.Glyph.Boot, "E06040", IconArt.Bg.Split, IconArt.Frame.Double, IconArt.Badge.Up),
        ("skill:drg_dive", IconArt.Glyph.Boot, "F08040", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.Down),
        ("skill:drg_blood_awaken", IconArt.Glyph.Drop, "E03030", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.Up),
        ("skill:drg_sky_lance", IconArt.Glyph.Arrows, "90D0F0", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.Bolt),
        ("skill:drg_dragon_roar", IconArt.Glyph.Horn, "F07030", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.None),
        ("skill:drg_dragon_fall", IconArt.Glyph.Flame, "FF6020", IconArt.Bg.Halo, IconArt.Frame.Rivet, IconArt.Badge.Bolt),
        ("skill:sbn_soul_bolt", IconArt.Glyph.Arrows, "B080F0", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.None),
        ("skill:sbn_soul_bind", IconArt.Glyph.Chain, "B080F0", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.Down),
        ("skill:sbn_soul_siphon", IconArt.Glyph.Drop, "9060D0", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.Minus),
        ("skill:sbn_soul_aegis", IconArt.Glyph.Shield, "B080F0", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.Up),
        ("skill:sbn_wraith_burst", IconArt.Glyph.Skull, "9060D0", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.Bolt),
        ("skill:sbn_soul_shackle", IconArt.Glyph.Chain, "8060C0", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.Minus),
        ("skill:sbn_soul_rip", IconArt.Glyph.Eye, "C080F0", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.Minus),
        ("skill:sbn_soul_storm", IconArt.Glyph.Spiral, "C090FF", IconArt.Bg.Halo, IconArt.Frame.Rivet, IconArt.Badge.Bolt),
        ("passive:paladin_oath", IconArt.Glyph.Cross, "F0D070", IconArt.Bg.Radial, IconArt.Frame.Double, IconArt.Badge.None),
        ("passive:growth_soul_feast", IconArt.Glyph.Aura, "C090FF", IconArt.Bg.Halo, IconArt.Frame.Rivet, IconArt.Badge.Up),
        ("passive:growth_dragon_blood", IconArt.Glyph.Drop, "E03030", IconArt.Bg.Halo, IconArt.Frame.Rivet, IconArt.Badge.Up),
        ("passive:sig_gideon", IconArt.Glyph.Shield, "80A8FF", IconArt.Bg.Radial, IconArt.Frame.Double, IconArt.Badge.Star),
        ("passive:sig_odric", IconArt.Glyph.Scales, "80A8FF", IconArt.Bg.Radial, IconArt.Frame.Double, IconArt.Badge.Star),
        ("passive:sig_serana", IconArt.Glyph.Heart, "80A8FF", IconArt.Bg.Radial, IconArt.Frame.Double, IconArt.Badge.Star),
        ("passive:sig_halden", IconArt.Glyph.Anvil, "80A8FF", IconArt.Bg.Radial, IconArt.Frame.Double, IconArt.Badge.Star),
        ("passive:sig_yvette", IconArt.Glyph.Potion, "80A8FF", IconArt.Bg.Radial, IconArt.Frame.Double, IconArt.Badge.Star),
        ("passive:sig_rodel", IconArt.Glyph.Banner, "80A8FF", IconArt.Bg.Radial, IconArt.Frame.Double, IconArt.Badge.Star),
        ("passive:sig_aurelia", IconArt.Glyph.Star, "FFC040", IconArt.Bg.Halo, IconArt.Frame.Rivet, IconArt.Badge.Star),
        ("passive:sig_baldur", IconArt.Glyph.Shield, "FFC040", IconArt.Bg.Halo, IconArt.Frame.Rivet, IconArt.Badge.Star),
        ("passive:sig_michaela", IconArt.Glyph.Cross, "FFC040", IconArt.Bg.Halo, IconArt.Frame.Rivet, IconArt.Badge.Star),
        ("passive:sig_sigrid", IconArt.Glyph.Bolt, "80A8FF", IconArt.Bg.Radial, IconArt.Frame.Double, IconArt.Badge.Star),
        ("passive:sig_kaz", IconArt.Glyph.Flame, "80A8FF", IconArt.Bg.Radial, IconArt.Frame.Double, IconArt.Badge.Star),
        ("passive:sig_estelle", IconArt.Glyph.Spiral, "80A8FF", IconArt.Bg.Radial, IconArt.Frame.Double, IconArt.Badge.Star),
        ("passive:sig_ludvik", IconArt.Glyph.Drop, "80A8FF", IconArt.Bg.Radial, IconArt.Frame.Double, IconArt.Badge.Star),
        ("passive:sig_mireille", IconArt.Glyph.Star, "80A8FF", IconArt.Bg.Radial, IconArt.Frame.Double, IconArt.Badge.Star),
        ("passive:sig_tarik", IconArt.Glyph.Gear, "80A8FF", IconArt.Bg.Radial, IconArt.Frame.Double, IconArt.Badge.Star),
        ("passive:sig_igraine", IconArt.Glyph.Sword, "FFC040", IconArt.Bg.Halo, IconArt.Frame.Rivet, IconArt.Badge.Star),
        ("passive:sig_kairos", IconArt.Glyph.Bolt, "FFC040", IconArt.Bg.Halo, IconArt.Frame.Rivet, IconArt.Badge.Star),
        ("passive:sig_askaron", IconArt.Glyph.Anvil, "FFC040", IconArt.Bg.Halo, IconArt.Frame.Rivet, IconArt.Badge.Star),
        ("passive:sig_silva", IconArt.Glyph.Boot, "80A8FF", IconArt.Bg.Radial, IconArt.Frame.Double, IconArt.Badge.Star),
        ("passive:sig_drake", IconArt.Glyph.Shield, "80A8FF", IconArt.Bg.Radial, IconArt.Frame.Double, IconArt.Badge.Star),
        ("passive:sig_rainer", IconArt.Glyph.Arrows, "80A8FF", IconArt.Bg.Radial, IconArt.Frame.Double, IconArt.Badge.Star),
        ("passive:sig_kira", IconArt.Glyph.Eye, "80A8FF", IconArt.Bg.Radial, IconArt.Frame.Double, IconArt.Badge.Star),
        ("passive:sig_eivind", IconArt.Glyph.Horn, "80A8FF", IconArt.Bg.Radial, IconArt.Frame.Double, IconArt.Badge.Star),
        ("passive:sig_sven", IconArt.Glyph.Drop, "80A8FF", IconArt.Bg.Radial, IconArt.Frame.Double, IconArt.Badge.Star),
        ("passive:sig_sieg", IconArt.Glyph.Crown, "FFC040", IconArt.Bg.Halo, IconArt.Frame.Rivet, IconArt.Badge.Star),
        ("passive:sig_astrid", IconArt.Glyph.Arrows, "FFC040", IconArt.Bg.Halo, IconArt.Frame.Rivet, IconArt.Badge.Star),
        ("passive:sig_regina", IconArt.Glyph.Flame, "FFC040", IconArt.Bg.Halo, IconArt.Frame.Rivet, IconArt.Badge.Star),
        ("passive:sig_sonya", IconArt.Glyph.Drop, "80A8FF", IconArt.Bg.Radial, IconArt.Frame.Double, IconArt.Badge.Star),
        ("passive:sig_irena", IconArt.Glyph.Shield, "80A8FF", IconArt.Bg.Radial, IconArt.Frame.Double, IconArt.Badge.Star),
        ("passive:sig_mora", IconArt.Glyph.Skull, "80A8FF", IconArt.Bg.Radial, IconArt.Frame.Double, IconArt.Badge.Star),
        ("passive:sig_kes", IconArt.Glyph.Chain, "80A8FF", IconArt.Bg.Radial, IconArt.Frame.Double, IconArt.Badge.Star),
        ("passive:sig_ella", IconArt.Glyph.Eye, "80A8FF", IconArt.Bg.Radial, IconArt.Frame.Double, IconArt.Badge.Star),
        ("passive:sig_nir", IconArt.Glyph.Hourglass, "80A8FF", IconArt.Bg.Radial, IconArt.Frame.Double, IconArt.Badge.Star),
        ("passive:sig_amelia", IconArt.Glyph.Aura, "FFC040", IconArt.Bg.Halo, IconArt.Frame.Rivet, IconArt.Badge.Star),
        ("passive:sig_erebos", IconArt.Glyph.Hourglass, "FFC040", IconArt.Bg.Halo, IconArt.Frame.Rivet, IconArt.Badge.Star),
        ("passive:sig_bellona", IconArt.Glyph.Skull, "FFC040", IconArt.Bg.Halo, IconArt.Frame.Rivet, IconArt.Badge.Star),
    };

    [MenuItem(ProjectKMenu.SoulDev + "신규 직업 넷 검증")]
    public static void ValidateNewJobs()
    {
        T Load<T>(string file) where T : UnityEngine.Object => AssetDatabase.LoadAssetAtPath<T>(DataPath + "/" + file + ".asset");
        var village = Load<SoulVillageData>("Village");
        var rules = village.StatRules;
        foreach (string job in NewJobs)
        {
            var template = Array.Find(village.HireTemplates, t => t.Job == job);
            Require(template != null && SoulIconSet.JobKey(job) != null && IconSprite("job:" + SoulIconSet.JobKey(job)) != null, job + " is hireable and has a badge");
            Require(SoulLegacy.BundleOf(job) >= 2, job + " opens with a win (SoulLegacy)");
            int Count(SoulStyleRarity rarity) => Array.FindAll(village.Recruits, r => r.Job == job && r.Rarity == rarity).Length;
            Require(Count(SoulStyleRarity.Normal) >= 3 && Count(SoulStyleRarity.Special) >= 6 && Count(SoulStyleRarity.Rare) >= 3, $"{job}: 일반 · 정예 · 전설 3 · 6 · 3");
            var hero = SoulDungeonSession.RecruitOne(template, rules);
            int own = 0, only = 0;
            foreach (var skill in village.AllSkills)
            {
                if (skill == null || skill.OriginJob != job) continue;
                own++; if (skill.JobOnly) only++;
                Require(skill.Icon != null && skill.HasEffect() && SoulSkillFx.Signature(skill).HasValue, skill.name + ": an icon, an effect and its own impact");
                Require(Array.IndexOf(village.TrainingActives, skill) >= 0 && (skill.Ultimate || Array.IndexOf(village.Dungeon.SkillBooks, skill) >= 0), skill.name + " is taught and found in books");
                Require(skill.Grade == 1 ? !skill.JobOnly : skill.RequiredJob == job, skill.name + " access rules");
                Require(hero.SkillBlock(skill) == null, $"{job} can use {skill.SkillName} with its starting weapon and talent");
            }
            Require(own >= 8 && only >= 5, $"{job}: {own} skills, {only} 직업 전용");
            foreach (var recruit in Array.FindAll(village.Recruits, r => r.Job == job))
                Require(Array.TrueForAll(recruit.Actives, s => s != null && s.AllowsJob(job)), recruit.DisplayName + " knows only what a " + job + " may");
        }

        // 성기사 shares the 성직자's 신성한 방패 but not 소생
        var paladin = SoulDungeonSession.RecruitOne(Array.Find(village.HireTemplates, t => t.Job == PaladinJob), rules);
        Require(paladin.SkillBlock(Load<SoulActiveSkillData>("SkillHolyShield")) == null && paladin.SkillBlock(Load<SoulActiveSkillData>("SkillResurrection")) != null,
            "성기사 shares 신성한 방패, never 소생");
        Require(Mathf.Approximately(SoulSkillUsePolicy.Focus(paladin), 1f), $"기사의 서약: a mace does not weaken holy magic ({SoulSkillUsePolicy.Focus(paladin):0.00})");

        // 용기사: in the air nothing reaches it; it lands next to its mark and hits
        var data = ScriptableObject.CreateInstance<SoulDungeonData>();
        var rows = new string[14];
        for (int y = 0; y < rows.Length; y++) rows[y] = y == 0 || y == 13 ? "####################" : "#..................#";
        data.MapRows = string.Join("\n", rows); data.PartyStart = new Vector2Int(4, 7); data.Exit = new Vector2Int(18, 12); data.BossGatesExit = false;
        data.Monsters = new[] { new SoulMonsterSpawn { Monster = Load<SoulMonsterData>("MonsterGoblinWarrior"), Cell = new Vector2Int(8, 7) } };
        var arena = new SoulDungeonSession(data, rules, new[] { Array.Find(village.HireTemplates, t => t.Job == DragoonJob) }, 37) { AutoExplore = false };
        var foe = arena.Monsters[0];
        foe.Stats.Combat.Add(StatType.MaxHp, 10000 - foe.Stats.Total(StatType.MaxHp), "new_job_test"); foe.Hp = 10000;
        foe.Statuses.Add(new SoulStatusState { Kind = SoulStatus.Stun, Remaining = 999 });
        var dragoon = arena.Mercenaries[0]; dragoon.Position = arena.Map.Center(new Vector2Int(4, 7)); dragoon.Stamina = 1000;
        arena.CastSkill(dragoon, foe, Load<SoulActiveSkillData>("SkillDrgJumpThrust"), out bool leapt);
        Require(leapt && dragoon.AirTime > 0 && dragoon.Invulnerable, "도약 찌르기 takes the 용기사 up where nothing reaches it");
        var swing = SoulCombat.Resolve(foe, dragoon, new SoulHit { School = SoulDamageSchool.Physical, Kind = SoulDamageKind.Slash, Raw = 500, Melee = true }, new System.Random(1));
        Require(swing.Dodged && swing.Damage <= 0, "a blow on a 용기사 in the air misses");
        for (int i = 0; i < 40; i++) arena.Tick(.05f);
        Require(dragoon.AirTime <= 0 && !dragoon.Invulnerable && foe.Hp < 10000 && Vector2.Distance(dragoon.Position, foe.Position) < 1.5f,
            $"it lands next to its mark and hits ({Vector2.Distance(dragoon.Position, foe.Position):0.0} away, foe {foe.Hp:0})");

        // 용혈: an elite's and a boss's blood pile up for good; the stats are on the passive's own layer
        int before = SoulJobGrowth.Stacks(dragoon, SoulGrowthKind.DragonBlood);
        float strength = dragoon.Stats.Upper.Get(StatType.Strength);
        SoulJobGrowth.Add(dragoon, SoulGrowthKind.DragonBlood, SoulJobGrowth.Need(3), rules);
        Require(SoulJobGrowth.Level(dragoon, SoulGrowthKind.DragonBlood) >= 3 && dragoon.Stats.Upper.Get(StatType.Strength) >= strength + 3 - .01f, "용혈 Lv.3 adds 3 근력");
        var boss = Array.Find(All<SoulMonsterData>(), m => m.Guardian);
        Require(boss != null && SoulJobGrowth.BloodStacks(boss, 4, false) == 8 && SoulJobGrowth.BloodStacks(boss, 4, true) == 20, "a boss's blood: 4 + floor, a portal boss 12 + twice the floor");
        var copy = SoulSave.Clone(dragoon, village);
        Require(copy != null && SoulJobGrowth.Stacks(copy, SoulGrowthKind.DragonBlood) == SoulJobGrowth.Stacks(dragoon, SoulGrowthKind.DragonBlood) && SoulJobGrowth.Stacks(copy, SoulGrowthKind.DragonBlood) > before,
            "용혈 stacks are saved");
        UnityEngine.Object.DestroyImmediate(data);

        // 영혼 포식: a soul nobody takes is eaten — its grade in stacks; Lv.10 opens a soul slot
        var binderData = ScriptableObject.CreateInstance<SoulDungeonData>();
        binderData.MapRows = string.Join("\n", rows); binderData.PartyStart = new Vector2Int(4, 7); binderData.Exit = new Vector2Int(18, 12); binderData.BossGatesExit = false;
        binderData.Monsters = Array.Empty<SoulMonsterSpawn>();
        var hall = new SoulDungeonSession(binderData, rules, new[] { Array.Find(village.HireTemplates, t => t.Job == SoulbinderJob) }, 41) { AutoExplore = false };
        var binder = hall.Mercenaries[0];
        var soul = Array.Find(All<SoulData>(), s => s.Grade >= 2);
        var drop = new SoulDrop(soul);
        hall.Stash.Add(drop);
        Require(hall.Feast(drop) && !hall.Stash.Contains(drop) && SoulJobGrowth.Stacks(binder, SoulGrowthKind.SoulFeast) == soul.Grade, "영혼술사 eats a loose soul for its grade in stacks");
        int slots = binder.SoulSlots;
        SoulJobGrowth.Add(binder, SoulGrowthKind.SoulFeast, SoulJobGrowth.Need(10), rules);
        Require(binder.SoulSlots == slots + 1 && SoulJobGrowth.SoulBoost(binder) > 1.19f, "영혼 포식 Lv.10: a soul slot more, souls weigh 20% more");
        var swordsman = SoulDungeonSession.RecruitOne(Array.Find(village.HireTemplates, t => t.Job == "검사"), rules);
        Require(SoulJobGrowth.Add(swordsman, SoulGrowthKind.SoulFeast, 100, rules) == 0 && SoulJobGrowth.Stacks(swordsman, SoulGrowthKind.SoulFeast) == 0, "only a mercenary with the passive grows");
        UnityEngine.Object.DestroyImmediate(binderData);

        // a real fight, the automatic way: the four jobs together against goblins, and each uses skills of its own
        var fightData = ScriptableObject.CreateInstance<SoulDungeonData>();
        fightData.MapRows = string.Join("\n", rows); fightData.PartyStart = new Vector2Int(4, 7); fightData.Exit = new Vector2Int(18, 12); fightData.BossGatesExit = false;
        var goblin = Load<SoulMonsterData>("MonsterGoblinWarrior"); var shaman = Load<SoulMonsterData>("MonsterGoblinShaman");
        fightData.Monsters = new[] { new SoulMonsterSpawn { Monster = goblin, Cell = new Vector2Int(7, 6) }, new SoulMonsterSpawn { Monster = goblin, Cell = new Vector2Int(7, 8) },
            new SoulMonsterSpawn { Monster = goblin, Cell = new Vector2Int(8, 7) }, new SoulMonsterSpawn { Monster = shaman, Cell = new Vector2Int(10, 7) } };
        var party = Array.ConvertAll(NewJobs, job => Array.Find(village.HireTemplates, t => t.Job == job));
        var fight = new SoulDungeonSession(fightData, rules, party, 43) { AutoExplore = false };
        foreach (var hero in fight.Mercenaries) // every skill of its own job (and those it shares), as a seasoned one would have
        {
            foreach (var skill in village.AllSkills) if (skill != null && (skill.OriginJob == hero.Job || skill.SharedJobs != null && Array.IndexOf(skill.SharedJobs, hero.Job) >= 0)) hero.LearnSkill(skill);
            hero.Rebuild(rules); hero.Hp = hero.Stats.Total(StatType.MaxHp); hero.Mp = hero.Stats.Total(StatType.MaxMp); hero.Stamina = hero.Stats.Total(StatType.MaxStamina);
        }
        foreach (var foe2 in fight.Monsters)
        {
            foe2.Stats.Combat.Add(StatType.MaxHp, 900 - foe2.Stats.Total(StatType.MaxHp), "new_job_fight"); foe2.Hp = 900; // long enough for every skill to come round
        }
        var used = new Dictionary<string, HashSet<string>>();
        foreach (string job in NewJobs) used[job] = new HashSet<string>();
        bool airborneSeen = false;
        for (int i = 0; i < 1200 && fight.Monsters.Exists(m => m.Alive) && fight.Mercenaries.Exists(h => h.Alive); i++)
        {
            fight.Tick(.05f);
            foreach (var hero in fight.Mercenaries) airborneSeen |= hero.AirTime > 0;
            foreach (var evt in fight.CombatEvents)
                if (evt.Kind == SoulEventKind.Skill && evt.Actor is SoulMercenary caster && evt.Started != null && used.ContainsKey(caster.Job)) used[caster.Job].Add(evt.Started.SkillName);
            fight.CombatEvents.Clear();
        }
        foreach (string job in NewJobs) Debug.Log($"NEWJOB FIGHT {job}: {string.Join(", ", used[job])}");
        foreach (string job in NewJobs) Require(used[job].Count >= 3, $"{job} uses its skills in a real fight ({used[job].Count})");
        Require(airborneSeen, "the 용기사 goes up in a real fight");
        UnityEngine.Object.DestroyImmediate(fightData);
        Debug.Log("New job checks passed: 성기사, 마검사, 용기사, 영혼술사.");
    }
}
