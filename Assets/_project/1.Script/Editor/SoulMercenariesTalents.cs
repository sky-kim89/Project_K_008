using System;
using System.Collections.Generic;
using SoulMercenaries;
using UnityEditor;
using UnityEngine;

// Talents (재능) and the skills patterns became. The content above still builds its actions as patterns and says who
// has which (Legacy); Talentize turns that into what a mercenary owns now:
//  · a weapon or body pattern → a talent tier (베기 → 검술 1, 구르기 → 곡예 2, 방패 막기 → 방패술 1)
//  · any other attack or support pattern → an active skill whose action it is (발차기, 기도, 위협 …)
//  · a chain, movement or defense pattern → a passive skill carrying it (회피 반격, 치고 빠지기, 받아치기 …)
// Race and job effects live in their talents (적응력, 탐색술); every skill gets its grade, its talent, its weapon and
// how it looks when it goes off (start impact, impact, motion).
public static partial class SoulMercenariesContentCreator
{
    // ── what the content writes as patterns ──
    static readonly Dictionary<ScriptableObject, SoulPatternData[]> LegacyPatterns = new Dictionary<ScriptableObject, SoulPatternData[]>();
    static readonly Dictionary<SoulData, SoulPatternData> LegacyCore = new Dictionary<SoulData, SoulPatternData>();
    static readonly Dictionary<SoulActiveSkillData, SoulPatternData> NeededPattern = new Dictionary<SoulActiveSkillData, SoulPatternData>();
    static List<SoulPatternData> LegacyPool = new List<SoulPatternData>();

    static void Legacy(ScriptableObject owner, SoulPatternData[] patterns) => LegacyPatterns[owner] = patterns ?? new SoulPatternData[0];
    static void Needs(SoulActiveSkillData skill, SoulPatternData pattern) { if (pattern != null) NeededPattern[skill] = pattern; else NeededPattern.Remove(skill); }

    // ── what Talentize makes ──
    static readonly List<SoulActiveSkillData> TrainingActives = new List<SoulActiveSkillData>();
    static readonly List<SoulPassiveSkillData> TrainingPassives = new List<SoulPassiveSkillData>();

    struct Conversion { public SoulTalentData Talent; public int Tier; public SoulActiveSkillData Active; public SoulPassiveSkillData Passive; }
    static readonly Dictionary<SoulPatternData, Conversion> Conversions = new Dictionary<SoulPatternData, Conversion>();

    public static readonly string[] SwordSkills = { "SkillExecution", "SkillIssen", "SkillHeavenBlade" };
    public static readonly string[] ShieldSkills = { "SkillIronWall", "SkillBastion", "SkillGuardianCry", "SkillTaunt" };
    public static readonly string[] HeavySkills = { "SkillGroundSlam", "SkillLeapShockwave" };
    public static readonly string[] ScoutSkills = { "SkillShortcut", "SkillTrap" };
    public static readonly string[] ElementalCommon = { "SkillFireBolt", "SkillFrostShard", "SkillManaBolt", "SkillHaste", "SkillSlow", "SkillCurseWeakness", "SkillFireEnchant", "SkillFrostEnchant" };

    // ── building blocks ──
    static SoulSkillModifier Mod(SoulSkillStat stat, float value) => new SoulSkillModifier(stat, value);
    static SoulSkillModifier ModAll(SoulSkillStat stat, float value) => new SoulSkillModifier(stat, value, SoulSkillScope.All);
    static SoulSkillModifier ModMagic(SoulSkillStat stat, float value) => new SoulSkillModifier(stat, value, SoulSkillScope.Magic);
    static SoulSkillModifier ModWeapon(string weapon, SoulSkillStat stat, float value) => new SoulSkillModifier(stat, value, SoulSkillScope.Weapon) { Weapon = weapon };

    // A tier from its parts: stat bonuses, skill modifiers, motions, skills and effects, in any order.
    static SoulTalentTier Tier(params object[] parts)
    {
        var bonuses = new List<SoulStatBonus>(); var modifiers = new List<SoulSkillModifier>(); var motions = new List<SoulPatternData>();
        var skills = new List<SoulActiveSkillData>(); var effects = new List<SoulPassiveSkillData>();
        foreach (var part in parts)
            switch (part)
            {
                case SoulStatBonus bonus: bonuses.Add(bonus); break;
                case SoulSkillModifier modifier: modifiers.Add(modifier); break;
                case SoulPatternData motion: motions.Add(motion); break;
                case SoulActiveSkillData skill: skills.Add(skill); break;
                case SoulPassiveSkillData effect: effects.Add(effect); break;
                case null: break;
                default: throw new Exception("not a tier part: " + part);
            }
        return new SoulTalentTier { Bonuses = bonuses.ToArray(), Modifiers = modifiers.ToArray(), Motions = motions.ToArray(), Skills = skills.ToArray(), Effects = effects.ToArray() };
    }

    static SoulTalentData Talent(string file, string id, string name, SoulTalentKind kind, string description, Sprite icon, string[] weapons, params SoulTalentTier[] tiers)
        => Asset(file, (SoulTalentData item) =>
        {
            item.Id = id; item.TalentName = name; item.Kind = kind; item.Description = description; item.Icon = icon;
            item.WeaponTags = weapons ?? new string[0]; item.RaceOnly = null; item.JobOnly = null; item.Tiers = tiers;
        });

    static SoulActiveSkillData blankSkill;
    static SoulPassiveSkillData blankPassive;

    // A skill that is an action (베기, 발차기, 기도 …): the action engine runs its pattern.
    static SoulActiveSkillData ActionSkill(string file, string id, string name, SoulPatternData motion, SoulTalentData talent, int tier, string[] weapons, bool basic, int grade, string description)
        => Asset(file, (SoulActiveSkillData item) =>
        {
            if (blankSkill == null) blankSkill = ScriptableObject.CreateInstance<SoulActiveSkillData>();
            EditorUtility.CopySerialized(blankSkill, item);
            item.name = file;
            item.SoulId = id; item.SkillName = name; item.Description = description; item.Motion = motion; item.Basic = basic;
            item.RequiredTalent = talent; item.TalentTier = tier; item.Weapons = weapons ?? new string[0]; item.Grade = grade;
            item.Cooldown = 0; item.Icon = motion != null ? motion.Icon : IconSprite("ui:skill");
            item.DamageSchool = motion != null ? motion.DamageSchool : SoulDamageSchool.Physical; item.DamageKind = motion != null ? motion.DamageKind : SoulDamageKind.Impact;
        });

    // A passive skill that adds actions to how its owner fights (회피 반격, 치고 빠지기 …).
    static SoulPassiveSkillData ActionPassive(string file, string id, string name, SoulPatternData motion, SoulTalentData talent, int tier, int grade, string description)
        => Asset(file, (SoulPassiveSkillData item) =>
        {
            if (blankPassive == null) blankPassive = ScriptableObject.CreateInstance<SoulPassiveSkillData>();
            EditorUtility.CopySerialized(blankPassive, item);
            item.name = file;
            item.SoulId = id; item.SkillName = name; item.Description = description; item.Motions = new[] { motion };
            item.RequiredTalent = talent; item.TalentTier = tier; item.Grade = grade; item.Icon = motion.Icon;
        });

    static void Talentize(SoulDungeonData dungeon)
    {
        SoulPatternData P(string file) => AssetDatabase.LoadAssetAtPath<SoulPatternData>(DataPath + "/" + file + ".asset");
        SoulPassiveSkillData Pa(string file) => AssetDatabase.LoadAssetAtPath<SoulPassiveSkillData>(DataPath + "/" + file + ".asset");
        SoulStatBonus B(StatType stat, float value) => Bonus(stat, value);
        const SoulSkillStat Dmg = SoulSkillStat.Damage, Spd = SoulSkillStat.CastSpeed, Cd = SoulSkillStat.Cooldown, Cost = SoulSkillStat.Cost,
            Rng = SoulSkillStat.Range, Area = SoulSkillStat.Area, Dur = SoulSkillStat.Duration, Kb = SoulSkillStat.Knockback, St = SoulSkillStat.StatusChance;
        var staffBound = Pa("PassiveStaffBound");
        float bound = staffBound != null && staffBound.AlwaysBonuses.Length > 0 ? staffBound.AlwaysBonuses[0].Value : .4f;

        // ── weapon talents: the basic attack at tier 1, then their skills grow stronger, quicker, cheaper ──
        var sword = Talent("TalentSword", "sword", "검술", SoulTalentKind.Weapon, "검을 다루는 재능. 검 스킬을 쓸 수 있습니다.", P("Slash").Icon, new[] { "sword" },
            Tier(), Tier(Mod(Dmg, .1f)), Tier(Mod(Spd, .1f), Mod(Cd, .1f)), Tier(Mod(Dmg, .1f), B(StatType.CritChance, .03f)), Tier(Mod(Dmg, .1f), Mod(Cd, .1f), Mod(Cost, .1f)));
        var heavy = Talent("TalentHeavy", "heavy", "중병기술", SoulTalentKind.Weapon, "도끼와 둔기를 휘두르는 재능.", P("Swing").Icon, new[] { "axe", "mace" },
            Tier(), Tier(Mod(Dmg, .1f)), Tier(Mod(Kb, .25f), Mod(St, .2f)), Tier(Mod(Dmg, .1f), B(StatType.Strength, 2)), Tier(Mod(Dmg, .15f), Mod(Spd, .1f)));
        var spear = Talent("TalentSpear", "spear", "창술", SoulTalentKind.Weapon, "긴 창으로 찌르는 재능.", P("Thrust").Icon, new[] { "spear" },
            Tier(), Tier(Mod(Rng, .3f)), Tier(Mod(Dmg, .1f)), Tier(Mod(Spd, .1f), Mod(St, .2f)), Tier(Mod(Dmg, .15f), Mod(Rng, .3f)));
        var dagger = Talent("TalentDagger", "dagger", "단검술", SoulTalentKind.Weapon, "단검으로 빠르게 찌르고 던지는 재능.", P("ThrowingKnife").Icon, new[] { "dagger" },
            Tier(), Tier(Mod(Spd, .1f)), Tier(Mod(Dmg, .1f), Mod(St, .2f)), Tier(Mod(Cd, .15f)), Tier(Mod(Dmg, .15f), B(StatType.CritChance, .05f)));
        var archery = Talent("TalentArchery", "archery", "궁술", SoulTalentKind.Weapon, "활을 쏘는 재능. 활쏘기와 활 스킬을 쓸 수 있습니다.", P("Bow").Icon, new[] { "bow" },
            Tier(P("KeepDistance")), Tier(Mod(Dmg, .1f)), Tier(Mod(Rng, .5f), Mod(Spd, .1f)), Tier(Mod(Area, .15f), B(StatType.Accuracy, .05f)), Tier(Mod(Dmg, .15f), Mod(Cd, .15f)));
        var brawl = Talent("TalentBrawl", "brawl", "격투술", SoulTalentKind.Weapon, "클로와 주먹으로 싸우는 재능.", P("Claw").Icon, new[] { "claw", "fist" },
            Tier(), Tier(Mod(Spd, .1f)), Tier(Mod(Dmg, .1f)), Tier(Mod(Cost, .15f), Mod(Kb, .2f)), Tier(Mod(Dmg, .15f), Mod(Spd, .1f)));
        // ── body talents ──
        var shield = Talent("TalentShield", "shield", "방패술", SoulTalentKind.Body, "공격을 막아 내고 동료를 지키는 재능.", P("Guard").Icon, null,
            Tier(P("Guard")), Tier(P("Cover"), Mod(Dur, .15f)), Tier(B(StatType.Durability, 2), Mod(Cd, .1f)), Tier(B(StatType.KnockbackResist, .15f), Mod(Dur, .15f)), Tier(Mod(Dmg, .15f), Mod(Cd, .1f)));
        var acrobat = Talent("TalentAcrobatics", "acrobatics", "곡예", SoulTalentKind.Body, "몸을 날려 공격 범위에서 벗어나는 재능.", P("Roll").Icon, null,
            Tier(P("Dodge")), Tier(P("Roll")), Tier(B(StatType.Evasion, .1f)), Tier(B(StatType.MoveSpeed, .1f)), Tier(B(StatType.Evasion, .1f), B(StatType.Agility, 2)));
        // ── magic talents: casting from a distance; a staff in hand (지팡이의 마력) ──
        var elemental = Talent("TalentElemental", "elemental", "원소 마법", SoulTalentKind.Magic, "불·얼음·번개를 다루는 공격 마법의 재능.", P("MagicCast").Icon, null,
            Tier(P("KeepDistance"), B(StatType.StaffBound, bound)), Tier(Mod(Dmg, .1f)), Tier(Mod(Spd, .1f), Mod(Area, .1f)), Tier(Mod(Cost, .1f), Mod(Dmg, .1f)), Tier(Mod(Dmg, .15f), Mod(Cd, .1f), Mod(Dur, .15f)));
        var holy = Talent("TalentHoly", "holy", "신성 마법", SoulTalentKind.Magic, "치유와 축복, 정화의 재능.", P("Prayer").Icon, null,
            Tier(P("KeepDistance"), B(StatType.StaffBound, bound)), Tier(Mod(Dmg, .1f)), Tier(Mod(Cd, .1f)), Tier(Mod(Spd, .1f), Mod(Dur, .15f)), Tier(Mod(Dmg, .15f), Mod(Cost, .1f)));
        var spirit = Talent("TalentSpirit", "spirit", "정령술", SoulTalentKind.Magic, "정령을 불러 곁에 두는 재능.", P("NatureCommunion").Icon, null,
            Tier(P("KeepDistance"), B(StatType.StaffBound, bound)), Tier(Mod(Dmg, .1f)), Tier(Mod(Dur, .15f), Mod(Cd, .1f)), Tier(Mod(Area, .15f)), Tier(Mod(Dmg, .15f), Mod(Spd, .1f)));
        // ── race talents: how the race moves and defends, its instincts ──
        var adaptability = Talent("TalentAdaptability", "adaptability", "적응력", SoulTalentKind.Race, "무엇이든 익히는 인간의 재능.", Pa("PassiveAdaptability").Icon, null,
            Tier(P("Guard"), P("Approach"), Pa("PassiveAdaptability")), Tier(ModAll(Cost, .05f)), Tier(B(StatType.Will, 1), ModAll(Cd, .05f)), Tier(ModAll(Dmg, .05f)), Tier(ModAll(Cost, .05f), ModAll(Dmg, .05f)));
        adaptability.RaceOnly = "인간";
        var sturdy = Talent("TalentSturdy", "sturdy", "강인한 육체", SoulTalentKind.Race, "쉽게 밀리지도 지치지도 않는 드워프의 몸.", Pa("PassiveSturdyBuild").Icon, null,
            Tier(P("Guard"), P("Approach"), Pa("PassiveSturdyBuild"), Pa("PassiveEndurance")), Tier(B(StatType.Durability, 2)), Tier(B(StatType.Vitality, 2)), Tier(B(StatType.KnockbackResist, .1f)),
            Tier(ModWeapon("axe", Dmg, .1f), ModWeapon("mace", Dmg, .1f)));
        sturdy.RaceOnly = "드워프";
        var senses = Talent("TalentSenses", "senses", "정교한 감각", SoulTalentKind.Race, "멀리 보고 가볍게 비켜서는 엘프의 감각.", Pa("PassivePreciseSenses").Icon, null,
            Tier(P("Dodge"), P("KeepDistance"), Pa("PassivePreciseSenses")), Tier(B(StatType.Accuracy, .03f)), Tier(ModWeapon("bow", Rng, .3f)), Tier(ModMagic(Dmg, .05f)), Tier(B(StatType.Agility, 2), B(StatType.Magic, 2)));
        senses.RaceOnly = "엘프";
        var instinct = Talent("TalentInstinct", "instinct", "사냥꾼 본능", SoulTalentKind.Race, "옆으로 돌아 들어가 받아치는 수인의 본능.", Pa("PassiveHunterInstinct").Icon, null,
            Tier(P("Counter"), P("Flank"), Pa("PassiveHunterInstinct")), Tier(B(StatType.Agility, 1)), Tier(ModWeapon("claw", Dmg, .1f)), Tier(B(StatType.Strength, 2)), Tier(B(StatType.CritChance, .05f)));
        instinct.RaceOnly = "수인";
        // ── job talents ──
        var scout = Talent("TalentScout", "scout", "탐색술", SoulTalentKind.Job, "던전의 길과 숨은 것을 읽는 길잡이의 재능.", Pa("PassivePathfinderEye").Icon, null,
            Tier(Pa("PassivePathfinderEye"), Pa("PassiveCartography")), Tier(Pa("PassiveSecretPaths")), Tier(Pa("PassiveTireless")), Tier(Mod(Cd, .15f)), Tier(B(StatType.MoveSpeed, .1f), Mod(Cd, .1f)));
        scout.JobOnly = "길잡이";
        var all = new[] { sword, heavy, spear, dagger, archery, brawl, shield, acrobat, elemental, holy, spirit, adaptability, sturdy, senses, instinct, scout };

        // ── basic attacks: a talent's tier 1 skill ──
        var basicSlash = ActionSkill("BasicSlash", "basic_slash", "베기", P("Slash"), sword, 1, new[] { "sword" }, true, 1, "검으로 벱니다.");
        var basicSwing = ActionSkill("BasicSwing", "basic_swing", "휘두르기", P("Swing"), heavy, 1, new[] { "axe", "mace" }, true, 1, "도끼나 둔기를 크게 휘두릅니다.");
        var basicThrust = ActionSkill("BasicThrust", "basic_thrust", "찌르기", P("Thrust"), spear, 1, new[] { "spear" }, true, 1, "창끝으로 곧게 찌릅니다.");
        var basicStab = ActionSkill("BasicStab", "basic_stab", "단검 찌르기", P("Thrust"), dagger, 1, new[] { "dagger" }, true, 1, "단검으로 빠르게 찌릅니다.");
        var basicBow = ActionSkill("BasicBow", "basic_bow", "활쏘기", P("Bow"), archery, 1, new[] { "bow" }, true, 1, "화살을 쏩니다.");
        var basicClaw = ActionSkill("BasicClaw", "basic_claw", "할퀴기", P("Claw"), brawl, 1, new[] { "claw" }, true, 1, "클로로 할큅니다.");
        var basicPunch = ActionSkill("BasicPunch", "basic_punch", "주먹질", P("Punch"), brawl, 1, new[] { "fist" }, true, 1, "주먹을 곧게 뻗습니다.");
        sword.Tiers[0].Skills = new[] { basicSlash }; heavy.Tiers[0].Skills = new[] { basicSwing }; spear.Tiers[0].Skills = new[] { basicThrust };
        dagger.Tiers[0].Skills = new[] { basicStab }; archery.Tiers[0].Skills = new[] { basicBow }; brawl.Tiers[0].Skills = new[] { basicClaw, basicPunch };
        foreach (var talent in all) EditorUtility.SetDirty(talent);
        // without the talent a weapon is still swung its own way (베기, 휘두르기 …) at reduced power: one such skill
        // per weapon motion, named after it (no Motion: the session's weapon fallback runs it)
        AssetDatabase.DeleteAsset(DataPath + "/BasicAttack.asset");
        var untrained = new Dictionary<SoulPatternData, SoulActiveSkillData>();
        foreach (var item in All<SoulEquipmentData>())
            if (item.BasicAttack != null && !untrained.ContainsKey(item.BasicAttack))
            {
                var motion = item.BasicAttack;
                var skill = ActionSkill("Weapon" + motion.name, "weapon_" + motion.name.ToLowerInvariant(), motion.Id, null, null, 1, null, true, 1, "재능 없이 무기를 다루는 서툰 공격입니다.");
                skill.Motion = null; skill.Icon = motion.Icon; skill.DamageSchool = motion.DamageSchool; skill.DamageKind = motion.DamageKind;
                untrained[motion] = skill;
            }

        // ── the conversion table ──
        Conversions.Clear();
        void Grant(string file, SoulTalentData talent, int tier) => Conversions[P(file)] = new Conversion { Talent = talent, Tier = tier };
        void Act(string file, string id, string name, SoulTalentData talent, int tier, string[] weapons, int grade, string description)
            => Conversions[P(file)] = new Conversion { Active = ActionSkill("Action" + file, id, name, P(file), talent, tier, weapons, false, grade, description) };
        void Pas(string file, string id, string name, SoulTalentData talent, int tier, int grade, string description)
            => Conversions[P(file)] = new Conversion { Passive = ActionPassive("PassiveAction" + file, id, name, P(file), talent, tier, grade, description) };
        Grant("Slash", sword, 1); Grant("Swing", heavy, 1); Grant("Thrust", spear, 1); Grant("Bow", archery, 1);
        Grant("Claw", brawl, 1); Grant("Punch", brawl, 1); Grant("Guard", shield, 1); Grant("Cover", shield, 2);
        Grant("Dodge", acrobat, 1); Grant("Roll", acrobat, 2);
        // attacks
        Act("Charge", "act_charge", "돌진", null, 1, null, 2, "몸을 던져 들이받고 밀쳐 냅니다.");
        Act("Whirl", "act_whirl", "회전 베기", null, 1, null, 2, "제자리에서 돌며 주변을 모두 벱니다.");
        Act("DoubleThrust", "act_double_thrust", "연속 찌르기", null, 1, null, 2, "두 번 연달아 찌릅니다.");
        Act("AnkleStrike", "act_ankle_strike", "발목 공격", sword, 1, new[] { "sword" }, 1, "발목을 베어 걸음을 늦춥니다.");
        Act("Ambush", "act_ambush", "암습", null, 1, null, 2, "대상의 등 뒤로 파고들어 찌릅니다.");
        Act("PoisonSting", "act_poison_sting", "독침", null, 1, null, 1, "독침을 찔러 넣습니다.");
        Act("FireSpit", "act_fire_spit", "불씨 뱉기", null, 1, null, 1, "불씨를 뱉어 태웁니다.");
        Act("FrostSpit", "act_frost_spit", "서리 뱉기", null, 1, null, 1, "서리를 뱉어 얼립니다.");
        Act("DreadBolt", "act_dread_bolt", "공포탄", null, 1, null, 1, "공포를 실은 마력탄을 쏩니다.");
        Act("MagicCast", "act_magic_cast", "마법 시전", null, 1, null, 1, "쓸 수 있는 공격 마법을 MP로 시전합니다.");
        Act("Kick", "act_kick", "발차기", brawl, 1, null, 1, "걷어차 밀쳐 내고 잠시 휘청이게 합니다.");
        Act("PoisonArrow", "act_poison_arrow", "독화살", archery, 1, new[] { "bow" }, 2, "독을 바른 화살을 쏩니다.");
        Act("Rake", "act_rake", "연속 할퀴기", brawl, 1, new[] { "claw" }, 2, "세 번 연달아 할퀴어 피를 냅니다.");
        Act("ThrowingKnife", "act_throwing_knife", "투척 단검", dagger, 1, null, 1, "단검을 던집니다.");
        // support actions
        Act("Taunt", "act_threat", "위협", shield, 1, null, 1, "적의 시선을 자신에게 끌어옵니다.");
        Act("ApplyPoison", "act_apply_poison", "독 바르기", null, 1, null, 1, "무기에 독을 발라 공격에 독을 싣습니다.");
        Act("Encourage", "act_encourage", "격려", null, 1, null, 1, "주변 동료를 북돋웁니다.");
        Act("FirstAid", "act_first_aid", "응급 처치", null, 1, null, 1, "가장 다친 동료를 응급 처치합니다.");
        Act("Prayer", "act_prayer", "기도", holy, 1, null, 1, "기도로 동료의 상처를 아물게 합니다.");
        Act("SpellFocus", "act_spell_focus", "주문 집중", elemental, 1, null, 2, "다음 공격 마법에 힘을 모읍니다.");
        Act("NatureCommunion", "act_nature_communion", "자연 교감", spirit, 1, null, 1, "자연과 교감해 힘을 쌓습니다.");
        Act("ManaBreath", "act_mana_breath", "마력 호흡", null, 1, null, 1, "호흡을 가다듬어 MP를 되찾습니다.");
        Act("SecondWind", "act_second_wind", "호흡 조절", null, 1, null, 1, "숨을 골라 스태미나를 되찾습니다.");
        Act("CatchBreath", "act_catch_breath", "숨 돌리기", null, 1, null, 1, "전투가 끝나면 숨을 돌립니다.");
        Act("Kihap", "act_kihap", "기합", null, 1, null, 1, "기합을 넣어 힘을 끌어올립니다.");
        Act("Sprint", "act_sprint", "질주", null, 1, null, 1, "잠깐 빠르게 내달립니다.");
        // passives carrying actions
        Pas("EvadeFollowup", "pa_evade_followup", "회피 반격", null, 1, 2, "공격을 피하면 곧바로 반격합니다.");
        Pas("GuardThrust", "pa_guard_thrust", "막고 찌르기", null, 1, 2, "막아 낸 뒤 곧바로 찌릅니다.");
        Pas("RollSlash", "pa_roll_slash", "구르며 베기", acrobat, 2, 2, "구르기가 끝나는 자리에서 벱니다.");
        Pas("ComboFinish", "pa_combo_finish", "연타 마무리", null, 1, 2, "같은 적을 연달아 맞히면 마무리 일격을 넣습니다.");
        // Positioning and engagement habits belong to combat styles, not learnable skills.

        // ── every active skill: grade, talent, weapon and look ──
        foreach (var skill in All<SoulActiveSkillData>())
        {
            bool action = skill.name.StartsWith("Basic") || skill.name.StartsWith("Action") || skill.name.StartsWith("Weapon");
            if (!action)
            {
                string baseName = skill.name.EndsWith("Plus") ? skill.name.Substring(0, skill.name.Length - 4) : skill.name;
                bool soul = skill.name.StartsWith("SoulSkill");
                skill.Motion = null; skill.Basic = false; skill.RequiredTalent = null; skill.TalentTier = 1; skill.Weapons = new string[0];
                skill.Grade = soul ? (Array.Exists(BossSoulSkills, b => baseName.StartsWith("SoulSkill" + b)) ? 3 : 2) : Mathf.Clamp(skill.BookTier, 1, 3);
                if (skill.name.EndsWith("Plus") || skill.name.EndsWith("Refined")) skill.Grade = Mathf.Min(5, skill.Grade + 1);
                skill.Animation = SoulSkillAnim.Auto;
                if (NeededPattern.TryGetValue(skill, out var needed) && needed != null)
                {
                    if (skill.CastTime <= 0) skill.CastTime = needed.ActionTime;
                    if (skill.Range <= 0) skill.Range = needed.Range;
                    if (needed.WeaponTag == "bow" || needed.name == "AlertShot") { skill.RequiredTalent = archery; skill.Weapons = new[] { "bow" }; skill.Animation = SoulSkillAnim.Shot; }
                    else if (needed.Knockback > 0) skill.Animation = SoulSkillAnim.Push;
                }
                if (!soul)
                {
                    if (Array.IndexOf(SwordSkills, baseName) >= 0) { skill.RequiredTalent = sword; skill.Weapons = new[] { "sword" }; }
                    else if (Array.IndexOf(ShieldSkills, baseName) >= 0) skill.RequiredTalent = shield;
                    else if (Array.IndexOf(HeavySkills, baseName) >= 0) skill.RequiredTalent = heavy;
                    else if (Array.IndexOf(ScoutSkills, baseName) >= 0) skill.RequiredTalent = scout;
                    else if (skill.RequiredJob == "성직자" || baseName == "SkillHolyTouch") skill.RequiredTalent = holy;
                    else if (skill.RequiredJob == "소환사") skill.RequiredTalent = spirit;
                    else if (skill.RequiredJob == "마법사" || Array.IndexOf(ElementalCommon, baseName) >= 0) skill.RequiredTalent = elemental;
                }
            }
            Present(skill);
            EditorUtility.SetDirty(skill);
        }

        // ── races ──
        void Race(string file, SoulTalentData talent, SoulTalentData[] favored, SoulTalentData[] forbidden = null)
        {
            var race = AssetDatabase.LoadAssetAtPath<SoulRaceData>(DataPath + "/" + file + ".asset");
            race.Talents = new[] { new SoulTalentGrant(talent, 1) }; race.FavoredTalents = favored; race.ForbiddenTalents = forbidden ?? new SoulTalentData[0];
            EditorUtility.SetDirty(race);
        }
        Race("RaceHuman", adaptability, new[] { adaptability });
        Race("RaceDwarf", sturdy, new[] { sturdy, heavy, shield }, new[] { archery });
        Race("RaceElf", senses, new[] { senses, archery, elemental });
        Race("RaceBeastkin", instinct, new[] { instinct, brawl, acrobat });

        // ── jobs: their talents, what their patterns became; job effects now in their talents ──
        var moved = new HashSet<SoulPassiveSkillData> { staffBound, Pa("PassivePathfinderEye"), Pa("PassiveCartography"), Pa("PassiveSecretPaths"), Pa("PassiveTireless") };
        foreach (var job in All<SoulMercenaryData>())
        {
            var grants = new List<SoulTalentGrant>();
            SoulTalentData[] favored;
            switch (job.Job)
            {
                case "검사": grants.Add(new SoulTalentGrant(sword)); favored = new[] { sword, acrobat, shield }; break;
                case "수호자": grants.Add(new SoulTalentGrant(heavy)); grants.Add(new SoulTalentGrant(shield)); favored = new[] { shield, heavy }; break;
                case "마법사": case "화염마법사": case "빙결마법사": case "저주술사": grants.Add(new SoulTalentGrant(elemental)); favored = new[] { elemental }; break;
                case "소환사": grants.Add(new SoulTalentGrant(spirit)); favored = new[] { spirit, elemental }; break;
                case "성직자": grants.Add(new SoulTalentGrant(holy)); favored = new[] { holy, shield }; break;
                case "궁수": grants.Add(new SoulTalentGrant(archery)); favored = new[] { archery, acrobat }; break;
                case "길잡이": grants.Add(new SoulTalentGrant(archery)); grants.Add(new SoulTalentGrant(scout, 3)); favored = new[] { archery, scout, acrobat }; break;
                case "투사": grants.Add(new SoulTalentGrant(brawl)); favored = new[] { brawl, acrobat }; break;
                default: favored = new SoulTalentData[0]; break;
            }
            var actives = new List<SoulActiveSkillData>(job.ActiveSkills ?? new SoulActiveSkillData[0]);
            var passives = new List<SoulPassiveSkillData>(job.Passives ?? new SoulPassiveSkillData[0]);
            passives.RemoveAll(p => p == null || moved.Contains(p));
            if (LegacyPatterns.TryGetValue(job, out var patterns)) Convert(patterns, job.Race, grants, actives, passives);
            job.Talents = grants.ToArray(); job.FavoredTalents = favored;
            job.ActiveSkills = actives.ToArray(); job.Passives = passives.ToArray();
            EditorUtility.SetDirty(job);
        }

        // ── souls: what their monster did, as talents and skills; the core skill decides who can take them ──
        foreach (var entry in LegacyPatterns)
        {
            if (!(entry.Key is SoulData soul) || soul.name.EndsWith("Refined")) continue;
            var grants = new List<SoulTalentGrant>();
            var actives = new List<SoulActiveSkillData>(soul.ActiveSkills ?? new SoulActiveSkillData[0]);
            var passives = new List<SoulPassiveSkillData>(soul.Passives ?? new SoulPassiveSkillData[0]);
            actives.RemoveAll(s => s == null || s.name.StartsWith("Action") || s.name.StartsWith("Basic"));
            passives.RemoveAll(p => p == null || p.name.StartsWith("PassiveAction"));
            Convert(entry.Value, null, grants, actives, passives);
            soul.Talents = grants.ToArray(); soul.ActiveSkills = actives.ToArray(); soul.Passives = passives.ToArray();
            soul.CoreSkill = null;
            if (LegacyCore.TryGetValue(soul, out var core) && core != null && Conversions.TryGetValue(core, out var conversion))
                soul.CoreSkill = conversion.Active != null ? conversion.Active : conversion.Talent != null && conversion.Talent.Tiers[0].Skills.Length > 0 ? conversion.Talent.Tiers[0].Skills[0] : null;
            EditorUtility.SetDirty(soul);
        }

        // ── weapons: their untrained motion with what they carry ──
        foreach (var item in All<SoulEquipmentData>())
        {
            var skills = new List<SoulActiveSkillData>(item.ActiveSkills ?? new SoulActiveSkillData[0]);
            skills.RemoveAll(s => s == null || (s.Basic && s.Motion == null));
            if (item.BasicAttack != null) skills.Insert(0, untrained[item.BasicAttack]);
            item.ActiveSkills = skills.ToArray();
            if (item.Talents == null) item.Talents = new SoulTalentGrant[0];
            EditorUtility.SetDirty(item);
        }

        // ── level-ups offer talents; the training ground teaches what the old level pool held, as skills ──
        dungeon.TalentPool = all;
        EditorUtility.SetDirty(dungeon);
        var ruins = AssetDatabase.LoadAssetAtPath<SoulDungeonData>(DataPath + "/DungeonTest.asset");
        if (ruins != null) { ruins.TalentPool = all; EditorUtility.SetDirty(ruins); }
        TrainingActives.Clear(); TrainingPassives.Clear();
        foreach (var pattern in LegacyPool)
        {
            if (pattern == null || !Conversions.TryGetValue(pattern, out var conversion)) continue;
            if (conversion.Active != null && !TrainingActives.Contains(conversion.Active)) TrainingActives.Add(conversion.Active);
            if (conversion.Passive != null && !TrainingPassives.Contains(conversion.Passive)) TrainingPassives.Add(conversion.Passive);
        }
        AssetDatabase.SaveAssets();
    }

    // Patterns → talents and skills for an owner (a job, a soul, a recruit). A skill that needs a talent the owner
    // lacks brings it along (a recruit that knows 발차기 has 격투술) — unless its race can never have it.
    static void Convert(SoulPatternData[] patterns, SoulRaceData race, List<SoulTalentGrant> grants, List<SoulActiveSkillData> actives, List<SoulPassiveSkillData> passives)
    {
        void Give(SoulTalentData talent, int tier)
        {
            if (talent == null || (race != null && Array.IndexOf(race.ForbiddenTalents ?? new SoulTalentData[0], talent) >= 0)) return;
            int at = grants.FindIndex(g => g.Talent == talent);
            if (at < 0) grants.Add(new SoulTalentGrant(talent, tier));
            else if (grants[at].Tier < tier) grants[at] = new SoulTalentGrant(talent, tier);
        }
        if (patterns == null) return;
        foreach (var pattern in patterns)
        {
            if (pattern == null || !Conversions.TryGetValue(pattern, out var conversion)) continue;
            if (conversion.Talent != null) Give(conversion.Talent, conversion.Tier); // a soul (no race) carries it while absorbed
            if (conversion.Active != null && !actives.Contains(conversion.Active)) { actives.Add(conversion.Active); if (race != null) Give(conversion.Active.RequiredTalent, conversion.Active.TalentTier); }
            if (conversion.Passive != null && !passives.Contains(conversion.Passive)) { passives.Add(conversion.Passive); if (race != null) Give(conversion.Passive.RequiredTalent, conversion.Passive.TalentTier); }
        }
    }

    // A recruit: on top of its job (its own race, if any), what its patterns were.
    static void Convert(SoulRecruitData recruit, SoulPatternData[] patterns)
    {
        var race = recruit.Race != null ? recruit.Race : recruit.Template != null ? recruit.Template.Race : null;
        var grants = new List<SoulTalentGrant>();
        var actives = new List<SoulActiveSkillData>(recruit.Actives ?? new SoulActiveSkillData[0]);
        var passives = new List<SoulPassiveSkillData>(recruit.Passives ?? new SoulPassiveSkillData[0]);
        Convert(patterns, race, grants, actives, passives);
        // what the job gives already is not repeated
        if (recruit.Template != null)
            grants.RemoveAll(g => Array.Exists(recruit.Template.Talents ?? new SoulTalentGrant[0], t => t.Talent == g.Talent && t.Tier >= g.Tier));
        recruit.Talents = grants.ToArray(); recruit.Actives = actives.ToArray(); recruit.Passives = passives.ToArray();
    }

    // How a skill looks: the body's motion, the start impact on the caster, the impact where it lands. An action
    // skill takes them from its action; a basic attack is told by its swing alone (no start impact).
    static void Present(SoulActiveSkillData skill)
    {
        var motion = skill.Motion;
        if (motion != null)
        {
            bool support = motion.Category == SoulPatternCategory.Support;
            bool magic = motion.CastsSkills || motion.DamageSchool == SoulDamageSchool.Magic;
            skill.Animation = support ? SoulSkillAnim.Heal : motion.WeaponTag == "bow" ? SoulSkillAnim.Shot : magic ? SoulSkillAnim.Cast
                : motion.Knockback > 0 ? SoulSkillAnim.Push : motion.DamageKind == SoulDamageKind.Pierce ? SoulSkillAnim.Jab : SoulSkillAnim.Slash;
            skill.StartFx = skill.Basic ? SoulStartFx.None : support ? SoulStartFx.Burst : magic ? SoulStartFx.Circle
                : motion.Knockback > 0 || motion.StaminaCost >= 8 || motion.Ambush ? SoulStartFx.Charge : SoulStartFx.Flash;
            skill.ImpactFx = support ? (motion.Heals ? SoulFxLook.Heal : SoulFxLook.Ward) : magic ? SoulFxLook.Blast
                : motion.Range >= 2.5f ? SoulFxLook.Arrow : motion.AreaRadius > 0 ? SoulFxLook.Spin : SoulFxLook.Slash;
            return;
        }
        if (skill.Basic) { skill.Animation = SoulSkillAnim.Slash; skill.StartFx = SoulStartFx.None; skill.ImpactFx = SoulFxLook.Auto; return; } // a weapon's untrained swing
        bool spell = SoulSkillUsePolicy.Magical(skill) || skill.Trigger == SoulTrigger.Cast;
        bool harm = SoulDungeonSession.Harmful(skill);
        if (skill.Animation == SoulSkillAnim.Auto)
            skill.Animation = !harm ? SoulSkillAnim.Heal : spell ? SoulSkillAnim.Cast : skill.Knockback > 0 || skill.LeapToTarget ? SoulSkillAnim.Push
                : skill.DamageKind == SoulDamageKind.Pierce ? SoulSkillAnim.Jab : SoulSkillAnim.Slash;
        skill.StartFx = spell ? SoulStartFx.Circle : !harm ? SoulStartFx.Burst : skill.LeapToTarget || skill.Knockback > 0 || skill.Technique ? SoulStartFx.Charge : SoulStartFx.Flash;
        skill.ImpactFx = (SoulFxLook)((int)SoulSkillFx.Derived(skill).Look + 1);
    }

    // ── checks ───────────────────────────────────────────────

    // Tests: give a mercenary what a pattern is now — its talent tier, its action skill or its passive.
    static void Teach(SoulMercenary hero, SoulPatternData pattern, SoulStatRules rules)
    {
        foreach (var talent in All<SoulTalentData>())
        {
            if (hero.TalentForbidden(talent)) continue;
            for (int i = 0; i < talent.MaxTier; i++)
            {
                var tier = talent.Tiers[i];
                if (Array.IndexOf(tier.Motions, pattern) < 0 && !Array.Exists(tier.Skills, s => s != null && s.Motion == pattern)) continue;
                hero.GrantTalent(talent, i + 1);
                hero.Rebuild(rules);
                if (hero.Patterns().Contains(pattern)) return;
            }
        }
        var skill = Array.Find(All<SoulActiveSkillData>(), s => s.Motion == pattern && !s.Basic);
        if (skill != null)
        {
            if (skill.RequiredTalent != null) hero.GrantTalent(skill.RequiredTalent, skill.TalentTier);
            hero.LearnSkill(skill); hero.Rebuild(rules);
            return;
        }
        var passive = Array.Find(All<SoulPassiveSkillData>(), p => p.Motions != null && Array.IndexOf(p.Motions, pattern) >= 0);
        if (passive == null) throw new Exception($"{pattern.name}: no talent, skill or passive carries it");
        if (passive.RequiredTalent != null) hero.GrantTalent(passive.RequiredTalent, passive.TalentTier);
        hero.LearnPassive(passive); hero.Rebuild(rules);
    }

    static void ValidateTalents(SoulVillageData village, SoulDungeonData dungeon, SoulStatRules rules)
    {
        T Load<T>(string file) where T : UnityEngine.Object => AssetDatabase.LoadAssetAtPath<T>(DataPath + "/" + file + ".asset");
        SoulMercenaryData Job(string job) => Array.Find(village.HireTemplates, t => t.Job == job) ?? Array.Find(village.PriestTemplates, t => t.Job == job);
        var talents = All<SoulTalentData>();
        Require(talents.Length >= 16 && village.AllTalents.Length == talents.Length && dungeon.TalentPool.Length == talents.Length, "every talent is indexed and offered by level-ups");
        foreach (var talent in talents)
            Require(talent.MaxTier >= 1 && talent.Icon != null && !string.IsNullOrEmpty(talent.TalentName) && Array.TrueForAll(talent.Tiers, t => t != null), $"{talent.name}: a tier or more, a name and an icon");

        // a talent of one tier is simply had: at its top from the start, no tier shown, no level-up card to raise it
        {
            var single = ScriptableObject.CreateInstance<SoulTalentData>();
            single.Id = "single"; single.TalentName = "단일 재능"; single.Kind = SoulTalentKind.Body;
            single.Tiers = new[] { new SoulTalentTier { Bonuses = new[] { new SoulStatBonus { Stat = StatType.Strength, Value = 2 } } } };
            var owner = SoulDungeonSession.RecruitOne(Job("검사"), rules);
            float strength = owner.Stats.Total(StatType.Strength);
            owner.GrantTalent(single, 3);
            owner.Rebuild(rules);
            Require(owner.OwnTalentTier(single) == 1 && !owner.CanRaiseTalent(single) && Mathf.Approximately(owner.Stats.Total(StatType.Strength), strength + 2), "a one-tier talent works, and cannot be raised");
            Require(!single.Tiered && SoulDescribe.TalentTitle(owner, single) == "단일 재능" && Load<SoulTalentData>("TalentSword").Tiered, "a one-tier talent shows no tier");
            UnityEngine.Object.DestroyImmediate(single);
        }

        // every active skill: a grade, and how it looks — its motion, a start impact unless it is a basic attack,
        // an impact where it lands (a melee blow has a motion and an impact at least)
        foreach (var skill in All<SoulActiveSkillData>())
        {
            Require(skill.Grade >= 1 && skill.Grade <= 5, $"{skill.name}: a grade 1–5");
            Require(skill.Animation != SoulSkillAnim.Auto, $"{skill.name}: a motion of its own");
            if (skill.Basic) continue;
            Require(skill.StartFx != SoulStartFx.None, $"{skill.name}: a start impact");
            Require(skill.ImpactFx != SoulFxLook.Auto, $"{skill.name}: an impact");
            if (skill.RequiredTalent != null) Require(Array.IndexOf(talents, skill.RequiredTalent) >= 0, $"{skill.name}: its talent is indexed");
        }
        var basicSlash = Load<SoulActiveSkillData>("BasicSlash");
        var sword = Load<SoulTalentData>("TalentSword");
        Require(basicSlash.Basic && basicSlash.RequiredTalent == sword && Array.IndexOf(basicSlash.Weapons, "sword") >= 0 && sword.Tiers[0].Skills[0] == basicSlash, "베기: 검술's basic attack, with a sword");
        Require(Load<SoulActiveSkillData>("SkillIssen").RequiredTalent == sword && Load<SoulActiveSkillData>("SkillIssen").JobOnly, "일섬: a 검사's own sword skill");
        Require(Load<SoulActiveSkillData>("SkillQuickShot").RequiredTalent == Load<SoulTalentData>("TalentArchery"), "속사 needs 궁술");
        Require(!Load<SoulActiveSkillData>("SkillWarCry").JobOnly && Load<SoulActiveSkillData>("SkillWarCry").RequiredTalent == null, "전투 함성: a common skill with no talent");

        // the user's example: a pathfinder with a sword cannot 베기 — until it has 검술
        var guide = SoulDungeonSession.Recruit(new[] { Job("길잡이") }, rules)[0];
        int hand = guide.Equipment.FindIndex(i => i.Slot == SoulEquipSlot.MainHand);
        guide.Equipment[hand] = new SoulItem(Load<SoulEquipmentData>("EquipmentSword"), 2);
        guide.Rebuild(rules);
        var slash = Load<SoulPatternData>("Slash");
        Require(!guide.Patterns().Contains(slash) && guide.SkillBlock(basicSlash) != null, "no 베기 without 검술");
        var untrained = guide.AllActiveSkills().Find(s => s.Basic && s.Motion == null);
        Require(untrained != null && untrained.SkillName == "베기", $"without 검술 the sword is still swung as 베기, weaker ({untrained?.SkillName})");
        guide.GrantTalent(sword, 1); guide.Rebuild(rules);
        Require(guide.Patterns().Contains(slash) && guide.AllActiveSkills().Contains(basicSlash) && guide.SkillBlock(basicSlash) == null, "검술 gives 베기 to anyone with a sword");
        Require(guide.AllActiveSkills().FindAll(s => s.SkillName == "베기").Count == 1, "one 베기 in the list once 검술 is there");
        Require(!Array.Exists(All<SoulActiveSkillData>(), s => s.SkillName == "기본 공격"), "no skill is called 기본 공격: each is named after its motion");
        // a talent tooltip shows the options at its tier, summed (검술 3: 피해 +10%, not a list of tiers)
        var tip = SoulDescribe.TalentEffects(guide, sword, 3, rules).ConvertAll(l => l.Text);
        Require(tip.Exists(l => l.Contains("피해") && l.Contains("+10%")) && !tip.Exists(l => l.Contains("단계")) && tip.FindAll(l => l.Contains("피해")).Count == 1,
            "talent options summed at its tier: " + string.Join(" / ", tip));

        // tiers add up: 검술 5 is +30% on 검 skills, quicker and cheaper; nothing on a bow skill
        var swordsman = SoulDungeonSession.Recruit(new[] { Job("검사") }, rules)[0];
        var issen = Load<SoulActiveSkillData>("SkillIssen");
        float plainPower = SoulSkillUsePolicy.Power(swordsman, issen);
        swordsman.GrantTalent(sword, 5); swordsman.Rebuild(rules);
        var boost = swordsman.Boost(issen);
        Require(Mathf.Approximately(boost.Damage, .3f) && boost.Speed > 0 && boost.Cooldown > 0 && boost.Cost > 0 && SoulSkillUsePolicy.Power(swordsman, issen) > plainPower * 1.29f,
            "검술 5: 검 스킬 피해 +30%, 시전 속도, 재사용 대기, 소모");
        Require(swordsman.Boost(slash).Damage > .29f, "a basic attack's action gets its talent's share too");
        Require(swordsman.Boost(Load<SoulActiveSkillData>("SkillQuickShot")).Damage == 0, "검술 does nothing for a bow skill");

        // a special object: an item carrying talents — a ring of reach (활 사거리, 모든 스킬 범위) worn, gone when taken off
        var reach = ScriptableObject.CreateInstance<SoulTalentData>();
        reach.Id = "test_reach"; reach.TalentName = "시험 재능"; reach.Kind = SoulTalentKind.Special;
        reach.Tiers = new[] { Tier(ModWeapon("bow", SoulSkillStat.Range, 1f), ModAll(SoulSkillStat.Area, .5f), ModAll(SoulSkillStat.Duration, .5f)) };
        var archery = Load<SoulTalentData>("TalentArchery");
        var ring = ScriptableObject.CreateInstance<SoulEquipmentData>();
        ring.Id = "test_ring"; ring.Slot = SoulEquipSlot.Accessory; ring.Talents = new[] { new SoulTalentGrant(reach, 1), new SoulTalentGrant(archery, 3) };
        var archer = SoulDungeonSession.Recruit(new[] { Job("궁수") }, rules)[0];
        var arrowRain = Load<SoulActiveSkillData>("SkillArrowRain");
        float range = SoulSkillUsePolicy.Range(archer, arrowRain), radius = SoulSkillUsePolicy.Radius(archer, arrowRain);
        archer.Equipment.Add(new SoulItem(ring, 1)); archer.Rebuild(rules);
        Require(archer.TalentTier(archery) == 3 && archer.OwnTalentTier(archery) == 1 && archer.TalentTier(reach) == 1 && !archer.CanLearnTalent(reach),
            "an item's talents count while worn, are not its own and are never learned");
        Require(SoulSkillUsePolicy.Range(archer, arrowRain) >= range + 1.49f && SoulSkillUsePolicy.Radius(archer, arrowRain) >= radius * 1.49f,
            $"talent modifiers: range +1 (and 궁술 3's +0.5), area +50% ({SoulSkillUsePolicy.Range(archer, arrowRain):0.##}, {SoulSkillUsePolicy.Radius(archer, arrowRain):0.##})");
        archer.Equipment.RemoveAt(archer.Equipment.Count - 1); archer.Rebuild(rules);
        Require(archer.TalentTier(reach) == 0 && Mathf.Approximately(SoulSkillUsePolicy.Range(archer, arrowRain), range), "taken off, the talents go with it");
        UnityEngine.Object.DestroyImmediate(ring); UnityEngine.Object.DestroyImmediate(reach);

        // races: their talent at the start; a dwarf can never have 궁술, nor take a soul whose core needs it
        var dwarf = SoulDungeonSession.Recruit(new[] { Job("수호자") }, rules)[0];
        Require(dwarf.Race.Id == "드워프" && dwarf.TalentTier(Load<SoulTalentData>("TalentSturdy")) == 1 && dwarf.Patterns().Contains(Load<SoulPatternData>("Guard")),
            "a dwarf is born with 강인한 육체 (막기, 단단한 체구)");
        Require(!dwarf.CanLearnTalent(archery) && dwarf.CoreBlocked(Load<SoulData>("SoulGoblin")) && !dwarf.CanLearnTalent(Load<SoulTalentData>("TalentAdaptability")),
            "no 궁술 for a dwarf, nor another race's talent");
        Require(Load<SoulData>("SoulGoblin").CoreSkill == Load<SoulActiveSkillData>("BasicBow") && Array.Exists(Load<SoulData>("SoulGoblin").Talents, g => g.Talent == archery),
            "a goblin soul carries 궁술 while absorbed; its core is 활쏘기");

        // jobs: their talents at the start, job effects in them (길잡이: 탐색술's map senses)
        foreach (var template in village.HireTemplates)
            Require(template.Talents.Length > 0 && Array.TrueForAll(template.Talents, g => g.Talent != null), $"{template.Job}: starts with a talent");
        var pathfinder = SoulDungeonSession.Recruit(new[] { Job("길잡이") }, rules)[0];
        Require(pathfinder.TalentTier(Load<SoulTalentData>("TalentScout")) == 3 && (pathfinder.MapTraits & SoulMapTrait.DetectHiddenDoors) != 0
            && !pathfinder.OwnedPassives().Exists(p => p.name == "PassivePathfinderEye"), "길잡이: 탐색술 3 holds the map senses (not passive skills any more)");
        // every hire can use what it knows (a weapon may still be missing)
        var unusable = new List<string>();
        foreach (var recruit in village.Recruits)
        {
            var hero = SoulHireOffer.Of(recruit, 0, 2).Make(rules, "talent_" + recruit.Id);
            foreach (var skill in hero.AllActiveSkills())
            {
                string block = hero.SkillBlock(skill);
                if (block != null && !block.StartsWith("무기 필요")) unusable.Add($"{recruit.DisplayName}({recruit.Job}): {skill.SkillName} ({block})");
            }
            foreach (var passive in hero.OwnedPassives())
                if (hero.SkillBlock(passive) != null) unusable.Add($"{recruit.DisplayName}({recruit.Job}): {passive.SkillName} ({hero.SkillBlock(passive)})");
        }
        Require(unusable.Count == 0, "hires can use what they know — " + string.Join(" · ", unusable));

        // the training ground teaches skills (active and passive); weapon stats are gone
        Require(village.TrainingActives.Length >= 10 && village.TrainingPassives.Length >= 5 && Array.TrueForAll(village.TrainingActives, s => s.Motion != null),
            "기술 수련: action skills and passive skills");
        Require(!Enum.IsDefined(typeof(StatType), 26) && !Enum.IsDefined(typeof(StatType), 27) && !Enum.IsDefined(typeof(StatType), 28)
            && Array.TrueForAll(SoulItemRules.Enchants, e => e.Id != "slash" && e.Id != "impact" && e.Id != "pierce"), "절삭력·타격력·관통력 are gone");
    }
}
