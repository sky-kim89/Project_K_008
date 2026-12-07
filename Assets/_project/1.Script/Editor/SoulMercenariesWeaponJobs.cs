using System;
using System.Collections.Generic;
using SoulMercenaries;
using UnityEditor;
using UnityEngine;

// 창기사 (창술) and 암살자 (단검술 + 곡예): the two weapon talents no job used yet, built only from what skills already
// do (a line, an advance, a leap behind, an execute line, a retaliation status), with a template, a roster of four
// each (일반, two 정예, a 전설) and placeholder icons for the keys no picture exists for yet.
public static partial class SoulMercenariesContentCreator
{
    public const string LancerJob = "창기사", AssassinJob = "암살자";

    [MenuItem(ProjectKMenu.SoulDev + "창기사·암살자 적용")]
    public static void ApplyWeaponJobs()
    {
        T Load<T>(string file) where T : UnityEngine.Object => AssetDatabase.LoadAssetAtPath<T>(DataPath + "/" + file + ".asset");
        var spear = Load<SoulTalentData>("TalentSpear");
        var dagger = Load<SoulTalentData>("TalentDagger");
        var acrobat = Load<SoulTalentData>("TalentAcrobatics");
        var shield = Load<SoulTalentData>("TalentShield");
        if (spear == null || dagger == null || acrobat == null || shield == null) throw new Exception("weapon talents are missing: run the talents first");
        MakePlaceholderIcons(WeaponJobIcons);

        SoulResourceCost[] Stamina(float amount) => new[] { new SoulResourceCost { Resource = SoulResource.Stamina, Amount = amount } };
        SoulBuffEffect Buff(StatType stat, SoulValue amount) => new SoulBuffEffect { Stat = stat, Amount = amount };
        SoulStatusApply St(SoulStatus kind, float chance, float duration, SoulValue dps = null, int grade = 1)
        { var s = Status(kind, Value(chance), Value(duration), dps); s.Grade = grade; return s; }
        var made = new List<SoulActiveSkillData>();
        // a clean start for each skill; it carries a token blow so the copy does not trip "does nothing" (OnValidate)
        var blank = ScriptableObject.CreateInstance<SoulActiveSkillData>(); blank.Damage = Value(1);
        SoulActiveSkillData Skill(string file, string id, string name, string job, int grade, SoulTalentData talent, string weapon, string description, Action<SoulActiveSkillData> set)
        {
            var skill = Asset(file, (SoulActiveSkillData s) =>
            {
                EditorUtility.CopySerialized(blank, s); s.name = file; s.Damage = Value();
                s.SoulId = id; s.SkillName = name; s.Description = description;
                s.OriginJob = job; s.RequiredJob = grade == 1 ? "" : job; s.Grade = s.BookTier = grade;
                s.RequiredTalent = talent; s.TalentTier = 1; s.Weapons = new[] { weapon };
                s.Trigger = SoulTrigger.InRange; s.DamageSchool = SoulDamageSchool.Physical; s.DamageKind = SoulDamageKind.Pierce;
                s.Icon = IconSprite("skill:" + id);
                set(s);
            });
            Present(skill); EditorUtility.SetDirty(skill);
            made.Add(skill);
            return skill;
        }

        // ── 창기사: reach — lines, pushes and a charge from the second rank ──
        var lunge = Skill("SkillSpearLunge", "spear_lunge", "꿰뚫기", LancerJob, 1, spear, "spear", "창끝을 길게 뻗어 일직선 위의 적을 함께 꿰뚫습니다.", s =>
        {
            s.Line = true; s.Width = .6f; s.Range = 3.2f; s.CastTime = .6f; s.Cooldown = 8; s.Costs = Stamina(8);
            s.Damage = Value(6, Term(StatType.Strength, .9f), Term(StatType.Agility, .3f));
        });
        var push = Skill("SkillSpearPush", "spear_push", "밀어 찌르기", LancerJob, 1, spear, "spear", "창 자루로 밀쳐 내고 한 걸음 물러나 창 길이만큼 거리를 벌립니다.", s =>
        {
            s.Range = 2.8f; s.CastTime = .5f; s.Cooldown = 10; s.Costs = Stamina(8); s.Knockback = 1.4f; s.Retreat = .8f;
            s.DamageKind = SoulDamageKind.Impact; s.Damage = Value(3, Term(StatType.Strength, .5f));
        });
        var charge = Skill("SkillLanceCharge", "lance_charge", "돌격 창", LancerJob, 2, spear, "spear", "창을 겨누고 내달려 들이받습니다. 맞은 적은 밀려나고 넘어질 수 있습니다.", s =>
        {
            s.Range = 4.5f; s.Advance = 3f; s.CastTime = .7f; s.Cooldown = 14; s.Costs = Stamina(14); s.Knockback = 1f; s.KnockDown = .35f;
            s.Damage = Value(10, Term(StatType.Strength, 1.2f), Term(StatType.Agility, .3f));
        });
        var wall = Skill("SkillSpearWall", "spear_wall", "창벽", LancerJob, 2, spear, "spear", "창끝을 앞으로 세우고 버팁니다. 그동안 근접 공격한 적은 피해를 되돌려받고 발이 묶입니다.", s =>
        {
            s.Range = 2.5f; s.CastTime = .4f; s.Cooldown = 22; s.Costs = Stamina(10); s.Duration = Value(6);
            s.SelfBuffs = new[] { Buff(StatType.Armor, Value(6, Term(StatType.Vitality, .5f))), Buff(StatType.KnockbackResist, Value(.5f)), Buff(StatType.Thorns, Value(.2f)) };
            s.RetaliationStatus = St(SoulStatus.Slow, .5f, 2);
        });
        var sweep = Skill("SkillSpearSweep", "spear_sweep", "휩쓸기", LancerJob, 2, spear, "spear", "창을 크게 휘둘러 주변의 적을 쓸어 내고 밀쳐 냅니다.", s =>
        {
            s.Burst = true; s.Range = 2.2f; s.Radius = Value(2.4f); s.CastTime = .8f; s.Cooldown = 12; s.Costs = Stamina(12); s.Knockback = .8f;
            s.DamageKind = SoulDamageKind.Slash; s.Damage = Value(6, Term(StatType.Strength, .7f));
        });
        var skyPierce = Skill("SkillSkyPierce", "sky_pierce", "천공", LancerJob, 3, spear, "spear", "온 힘을 실어 하늘을 꿰뚫듯 내지릅니다. 일직선 위의 모든 적을 꿰뚫어 넘어뜨리고 깊은 상처를 남깁니다.", s =>
        {
            s.Line = true; s.Width = .9f; s.Range = 6f; s.Advance = 1.5f; s.CastTime = 1.1f; s.Cooldown = 20; s.Costs = Stamina(20); s.KnockDown = .6f;
            s.Damage = Value(20, Term(StatType.Strength, 2f), Term(StatType.Agility, .5f));
            s.Status = St(SoulStatus.Bleed, .8f, 5, Value(3, Term(StatType.Strength, .2f)), 2);
        });

        // ── 암살자: openings — behind the target, bleeding, the finishing blow ──
        var vital = Skill("SkillVitalStab", "vital_stab", "급소 찌르기", AssassinJob, 1, dagger, "dagger", "갑옷 틈을 노려 깊이 찌릅니다. 피를 흘리게 합니다.", s =>
        {
            s.Range = 1.8f; s.CastTime = .4f; s.Cooldown = 7; s.Costs = Stamina(7);
            s.Damage = Value(5, Term(StatType.Agility, 1f)); s.Status = St(SoulStatus.Bleed, .5f, 3, Value(1, Term(StatType.Agility, .1f)));
        });
        var fade = Skill("SkillFadeOut", "fade_out", "기척 지우기", AssassinJob, 1, dagger, "dagger", "적을 발견하면 기척을 지웁니다. 잠시 눈에 덜 띄고, 발이 빨라지고, 치명타가 잘 터집니다.", s =>
        {
            s.Trigger = SoulTrigger.Encounter; s.Range = 6f; s.CastTime = .3f; s.Cooldown = 20; s.Costs = Stamina(6); s.Duration = Value(5);
            s.SelfBuffs = new[] { Buff(StatType.CritChance, Value(.25f)), Buff(StatType.MoveSpeed, Value(.3f)), Buff(StatType.Threat, Value(-.5f)) };
        });
        var step = Skill("SkillShadowStep", "shadow_step", "그림자 걸음", AssassinJob, 2, dagger, "dagger", "대상의 등 뒤로 순식간에 파고들어 찌릅니다.", s =>
        {
            s.LeapToTarget = true; s.Behind = true; s.Range = 4.5f; s.Radius = Value(.9f); s.CastTime = .4f; s.Cooldown = 12; s.Costs = Stamina(10);
            s.Damage = Value(8, Term(StatType.Agility, 1.2f));
        });
        var flurry = Skill("SkillFlurry", "flurry", "난도질", AssassinJob, 2, dagger, "dagger", "단검을 쉴 새 없이 휘둘러 깊은 상처를 여러 군데 냅니다.", s =>
        {
            s.Range = 1.8f; s.CastTime = .7f; s.Cooldown = 10; s.Costs = Stamina(10); s.DamageKind = SoulDamageKind.Slash;
            s.Damage = Value(6, Term(StatType.Agility, .8f)); s.Status = St(SoulStatus.Bleed, .9f, 5, Value(2, Term(StatType.Agility, .25f)), 2);
        });
        var weakSpot = Skill("SkillWeakSpot", "weak_spot", "약점 간파", AssassinJob, 2, dagger, "dagger", "적의 빈틈을 읽어 냅니다. 한동안 공격이 방어를 무시하고 치명타가 더 아픕니다.", s =>
        {
            s.Range = 2.5f; s.CastTime = .3f; s.Cooldown = 18; s.Costs = Stamina(6); s.Duration = Value(6);
            s.SelfBuffs = new[] { Buff(StatType.ArmorShred, Value(.3f)), Buff(StatType.CritDamage, Value(.3f)) };
        });
        var execution = Skill("SkillShadowExecution", "shadow_execution", "그림자 처형", AssassinJob, 3, dagger, "dagger", "쓰러지기 직전의 적 등 뒤로 뛰어들어 숨통을 끊습니다.", s =>
        {
            s.LeapToTarget = true; s.Behind = true; s.ExecuteBelow = .35f; s.Range = 5f; s.Radius = Value(.9f); s.CastTime = .5f; s.Cooldown = 16; s.Costs = Stamina(14);
            s.Damage = Value(22, Term(StatType.Agility, 2.2f));
        });

        // ── the jobs ──
        SoulStatBonus[] Stats(float str, float vit, float agi, float mag, float wil, float luk, float dur, float anti, float regen, float rec) => new[] {
            Bonus(StatType.Strength, str), Bonus(StatType.Vitality, vit), Bonus(StatType.Agility, agi), Bonus(StatType.Magic, mag), Bonus(StatType.Will, wil),
            Bonus(StatType.Luck, luk), Bonus(StatType.Durability, dur), Bonus(StatType.AntiMagic, anti), Bonus(StatType.Regeneration, regen), Bonus(StatType.Recovery, rec) };
        SoulMercenaryData Job(string file, string id, string name, string job, SoulEquipmentData weapon, SoulActiveSkillData basic, SoulStatBonus[] stats,
            SoulStatBonus[] growth, SoulTalentGrant[] talents, SoulTalentData[] favored, SoulAppearancePatch look)
            => Asset(file, (SoulMercenaryData t) =>
            {
                EditorUtility.CopySerialized(Load<SoulMercenaryData>("MercenaryRia"), t); t.name = file;
                t.Id = id; t.DisplayName = name; t.Job = job; t.Role = SoulRole.Melee; t.Race = Load<SoulRaceData>("RaceHuman");
                t.StartingEquipment = new[] { weapon }; t.BaseStats = stats; t.GrowthWeights = growth; t.WeakGrowth = WeakGrowthOf(job);
                t.Talents = talents; t.FavoredTalents = favored; t.Passives = Array.Empty<SoulPassiveSkillData>();
                t.ActiveSkills = new[] { basic }; t.Look = look;
            });
        var lancer = Job("MercenaryLancer", "lancer", "로웬", LancerJob, Load<SoulEquipmentData>("EquipmentHalberd"), Load<SoulActiveSkillData>("BasicThrust"),
            Stats(17, 15, 14, 4, 10, 8, 6, 4, 5, 6), new[] { Bonus(StatType.Strength, 2), Bonus(StatType.Vitality, 1) },
            new[] { new SoulTalentGrant(spear) }, new[] { spear, shield },
            new SoulAppearancePatch { Hair = "Hair2#5D3A22", Helmet = "LegionaryHelmet", Armor = "LegionaryArmor" });
        var assassin = Job("MercenaryAssassin", "assassin", "셰이드", AssassinJob, Load<SoulEquipmentData>("EquipmentRustyDagger"), Load<SoulActiveSkillData>("BasicStab"),
            Stats(13, 11, 20, 4, 9, 12, 4, 4, 4, 6), new[] { Bonus(StatType.Agility, 3), Bonus(StatType.Strength, 1) },
            new[] { new SoulTalentGrant(dagger), new SoulTalentGrant(acrobat) }, new[] { dagger, acrobat },
            new SoulAppearancePatch { Hair = "Hair9#2B2522", Helmet = "ThiefHood", Armor = "ThiefTunic" });

        // ── the roster: 일반, two 정예, a 전설 a job ──
        const StatType Str = StatType.Strength, Vit = StatType.Vitality, Agi = StatType.Agility, Mag = StatType.Magic, Wil = StatType.Will, Luk = StatType.Luck;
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
        var roster = new[]
        {
            Recruit("brik", "브릭", lancer, "RaceHuman", N, null, "창 한 자루로 버티는 평범한 창병입니다.",
                "국경 요새에서 창병으로 십 년을 보냈다. 요새가 버려진 뒤 창 한 자루만 들고 길드 문을 두드렸다. 앞사람 등 뒤에서 찌르는 일이라면 누구보다 익숙하다.",
                Str, Mag, null, null, new[] { lunge }, null, Look("Hair4#7C7C84")),
            Recruit("cassia", "카시아", lancer, "RaceElf", Elite, "기병 창술사", "말 대신 제 발로 내달려 창을 꽂습니다. 몸은 가볍습니다.",
                "엘프 기병대의 마지막 창술사. 말을 잃은 뒤에도 돌격하는 법은 잊지 않았다. 달려드는 순간의 바람 소리를 좋아한다.",
                Agi, Vit, new[] { Bonus(Agi, 8), Bonus(Str, 2), Bonus(Vit, -2) }, new[] { Bonus(Agi, 2) }, new[] { lunge, charge, push },
                Trait("cassia", "기병의 발", "이동 속도가 10% 오르고 치명타 확률이 5% 오릅니다.", Bonus(StatType.MoveSpeed, .1f), Bonus(StatType.CritChance, .05f)),
                Look("Hair13#D8B25A", "CavalrymanArmor")),
            Recruit("doran", "도란", lancer, "RaceDwarf", Elite, "방진 창병", "창벽을 세우면 한 걸음도 물러서지 않습니다. 발이 느립니다.",
                "드워프 방진의 맨 앞줄을 지키던 창병. 동료들이 쓰러진 날에도 창벽은 무너지지 않았다. 그날 이후 혼자서도 방진을 세운다.",
                Vit, Agi, new[] { Bonus(Vit, 6), Bonus(Str, 4), Bonus(Agi, -2) }, new[] { Bonus(Vit, 2) }, new[] { lunge, wall },
                Trait("doran", "방진", "근접 공격으로 받은 피해의 15%를 되돌려주고 넉백 저항이 30% 오릅니다.", Bonus(StatType.Thorns, .15f), Bonus(StatType.KnockbackResist, .3f)),
                Look("Hair5#8A4836", "Spartan")),
            Recruit("valkir", "발키르", lancer, "RaceHuman", Legend, "용을 꿰뚫은 창", "단 한 번의 찌르기로 비룡을 떨어뜨렸다는 창의 달인입니다.",
                "비룡의 둥지를 홀로 올라 단 한 번의 찌르기로 끝냈다는 창의 달인. 그 창끝에는 아직 용의 비늘 자국이 남아 있다. 더 큰 상대를 찾아 던전에 왔다.",
                Str, Mag, new[] { Bonus(Str, 8), Bonus(Agi, 5), Bonus(Vit, 4), Bonus(Wil, 3) }, new[] { Bonus(Str, 2), Bonus(Agi, 1) }, new[] { lunge, charge, sweep, skyPierce },
                Trait("valkir", "용살의 창끝", "대상 방어력의 25%를 무시하고, 치명타 확률이 8%, 명중이 5% 오릅니다.",
                    Bonus(StatType.ArmorShred, .25f), Bonus(StatType.CritChance, .08f), Bonus(StatType.Accuracy, .05f)),
                Look("Hair3#C64524", "TournamentArmor", "Cape#8A1C1C")),

            Recruit("niko", "니코", assassin, "RaceHuman", N, null, "뒷골목에서 칼 쓰는 법을 배운 칼잡이입니다.",
                "뒷골목에서 자랐다. 살아남으려고 칼을 쥐었고, 이제는 먹고살려고 쥔다. 정면 승부는 질색이다.",
                Agi, Vit, null, null, new[] { vital }, null, Look("Hair7#2B2522")),
            Recruit("liss", "리스", assassin, "RaceElf", Elite, "독칼", "칼날마다 독을 바릅니다. 오래 싸울수록 적이 약해집니다.",
                "숲의 독초를 모두 외우는 엘프. 쓴맛만 봐도 어떤 독인지 안다. 칼에 바르는 독은 직접 달인 것만 쓴다.",
                Agi, Str, new[] { Bonus(Agi, 8), Bonus(Luk, 2), Bonus(Str, -2) }, new[] { Bonus(Agi, 2) }, new[] { vital, flurry, fade },
                Trait("liss", "독 묻은 칼", "공격에 독 피해가 더해지고, 독 저항이 30% 오릅니다.", Bonus(StatType.ToxicAttack, 3), Bonus(StatType.PoisonResist, .3f)),
                Look("Hair11#4E6E3A", "NinjaTunic")),
            Recruit("rok", "로크", assassin, "RaceBeastkin", Elite, "목 따는 자", "약해진 적을 놓치지 않습니다. 마력은 없습니다.",
                "사냥감의 숨이 가빠지는 소리를 듣는다. 무리에서 쫓겨난 뒤 사람의 일을 배웠다. 일이 끝나면 말없이 사라진다.",
                Str, Mag, new[] { Bonus(Str, 4), Bonus(Agi, 4), Bonus(Wil, 2), Bonus(Mag, -2) }, new[] { Bonus(Agi, 1), Bonus(Str, 1) }, new[] { vital, step },
                Trait("rok", "숨통 끊기", "체력이 낮은 적에게 주는 피해가 30% 오르고 치명타 확률이 5% 오릅니다.", Bonus(StatType.ExecuteBonus, .3f), Bonus(StatType.CritChance, .05f)),
                Look("Hair8#1A1A1A", "BanditTunic")),
            Recruit("nox", "녹스", assassin, "RaceHuman", Legend, "그림자 군주", "그림자 속에서 나타나 한순간에 끝냅니다. 본 사람이 없습니다.",
                "이름 말고는 알려진 것이 없다. 의뢰서는 늘 그림자 속 탁자 위에 놓여 있고, 일은 늘 다음 날 아침에 끝나 있다. 이번 의뢰는 던전 그 자체라고 한다.",
                Agi, Vit, new[] { Bonus(Agi, 10), Bonus(Luk, 4), Bonus(Str, 4), Bonus(Wil, 2) }, new[] { Bonus(Agi, 2), Bonus(Luk, 1) }, new[] { vital, step, weakSpot, execution },
                Trait("nox", "그림자 군주", "공격이 15% 확률로 두 번 들어가고, 치명타 확률이 12%, 치명타 피해가 30% 오릅니다.",
                    Bonus(StatType.DoubleHit, .15f), Bonus(StatType.CritChance, .12f), Bonus(StatType.CritDamage, .3f)),
                Look("Hair1#E6E0C8", "ShinobuTunic", "Cape#1A1A1A")),
        };

        // ── where they are found: the training ground, the books, the guild ──
        UnityEngine.Object.DestroyImmediate(blank);
        foreach (var skill in made) if (!TrainingActives.Contains(skill)) TrainingActives.Add(skill);
        foreach (var dungeon in All<SoulDungeonData>())
        {
            var books = new List<SoulActiveSkillData>(dungeon.SkillBooks ?? Array.Empty<SoulActiveSkillData>());
            foreach (var skill in made) if (!books.Contains(skill)) books.Add(skill);
            dungeon.SkillBooks = books.ToArray(); EditorUtility.SetDirty(dungeon);
        }
        foreach (var village in All<SoulVillageData>())
        {
            var templates = new List<SoulMercenaryData>(village.HireTemplates);
            foreach (var job in new[] { lancer, assassin }) if (!templates.Contains(job)) templates.Add(job);
            village.HireTemplates = templates.ToArray(); village.AllMercenaries = All<SoulMercenaryData>();
            var recruits = new List<SoulRecruitData>(village.Recruits);
            foreach (var recruit in roster) if (!recruits.Contains(recruit)) recruits.Add(recruit);
            village.Recruits = recruits.ToArray();
            var pool = new List<SoulActiveSkillData>(village.TrainingActives);
            foreach (var skill in made) if (!pool.Contains(skill)) pool.Add(skill);
            village.TrainingActives = pool.ToArray(); village.AllSkills = All<SoulActiveSkillData>();
            EditorUtility.SetDirty(village);
        }
        ApplyCastTweens();
        AssetDatabase.SaveAssets();
        Debug.Log($"Weapon jobs applied: {LancerJob} and {AssassinJob}, {made.Count} skills, {roster.Length} recruits.");
    }

    // A placeholder (the IconArt kit) for each new key that has no picture yet; hand-drawn icons are never touched.
    static readonly (string key, IconArt.Glyph glyph, string hex, IconArt.Bg back, IconArt.Frame frame, IconArt.Badge badge)[] WeaponJobIcons =
    {
        ("job:lancer", IconArt.Glyph.Arrows, "D0B070", IconArt.Bg.Burst, IconArt.Frame.Round, IconArt.Badge.None),
        ("job:assassin", IconArt.Glyph.Skull, "9070C0", IconArt.Bg.Burst, IconArt.Frame.Round, IconArt.Badge.None),
        ("skill:spear_lunge", IconArt.Glyph.Arrows, "E0D0A0", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.None),
        ("skill:spear_push", IconArt.Glyph.Fist, "C0A070", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.Down),
        ("skill:lance_charge", IconArt.Glyph.Boot, "F0B060", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.Bolt),
        ("skill:spear_wall", IconArt.Glyph.Shield, "B0B8C8", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.Up),
        ("skill:spear_sweep", IconArt.Glyph.Spiral, "D0C090", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.None),
        ("skill:sky_pierce", IconArt.Glyph.Arrows, "FFC040", IconArt.Bg.Halo, IconArt.Frame.Rivet, IconArt.Badge.Bolt),
        ("skill:vital_stab", IconArt.Glyph.Drop, "E05050", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.None),
        ("skill:fade_out", IconArt.Glyph.Eye, "7070A0", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.Minus),
        ("skill:shadow_step", IconArt.Glyph.Boot, "6060A0", IconArt.Bg.Split, IconArt.Frame.Double, IconArt.Badge.None),
        ("skill:flurry", IconArt.Glyph.Sword, "E07070", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.Plus),
        ("skill:weak_spot", IconArt.Glyph.Eye, "F0D060", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.Up),
        ("skill:shadow_execution", IconArt.Glyph.Skull, "C060F0", IconArt.Bg.Halo, IconArt.Frame.Rivet, IconArt.Badge.Bolt),
        ("passive:sig_cassia", IconArt.Glyph.Boot, "80A8FF", IconArt.Bg.Radial, IconArt.Frame.Double, IconArt.Badge.Star),
        ("passive:sig_doran", IconArt.Glyph.Shield, "80A8FF", IconArt.Bg.Radial, IconArt.Frame.Double, IconArt.Badge.Star),
        ("passive:sig_valkir", IconArt.Glyph.Arrows, "FFC040", IconArt.Bg.Halo, IconArt.Frame.Rivet, IconArt.Badge.Star),
        ("passive:sig_liss", IconArt.Glyph.Drop, "80A8FF", IconArt.Bg.Radial, IconArt.Frame.Double, IconArt.Badge.Star),
        ("passive:sig_rok", IconArt.Glyph.Skull, "80A8FF", IconArt.Bg.Radial, IconArt.Frame.Double, IconArt.Badge.Star),
        ("passive:sig_nox", IconArt.Glyph.Skull, "FFC040", IconArt.Bg.Halo, IconArt.Frame.Rivet, IconArt.Badge.Star),
    };

    static void MakePlaceholderIcons((string key, IconArt.Glyph glyph, string hex, IconArt.Bg back, IconArt.Frame frame, IconArt.Badge badge)[] icons)
    {
        const string dir = "Assets/_project/3.Textures/Icons/SoulMercenaries";
        var drawn = new List<string>();
        foreach (var icon in icons)
        {
            string path = $"{dir}/{icon.key.Replace(':', '_')}.png";
            if (System.IO.File.Exists(path)) continue;
            var style = new IconArt.Style(icon.glyph, IconGenerator.Hex(icon.hex), icon.back, icon.frame, icon.badge);
            IconGenerator.Save(128, 128, path, p => IconArt.Compose(p, style));
            drawn.Add(path);
        }
        if (drawn.Count == 0) return;
        AssetDatabase.Refresh();
        foreach (string path in drawn)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer)) continue;
            importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePivot = new Vector2(.5f, .5f); importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed; importer.maxTextureSize = 128; importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
        }
    }

    [MenuItem(ProjectKMenu.SoulDev + "창기사·암살자 검증")]
    public static void ValidateWeaponJobs()
    {
        T Load<T>(string file) where T : UnityEngine.Object => AssetDatabase.LoadAssetAtPath<T>(DataPath + "/" + file + ".asset");
        var village = Load<SoulVillageData>("Village");
        var rules = village.StatRules;
        foreach (string job in new[] { LancerJob, AssassinJob })
        {
            var template = Array.Find(village.HireTemplates, t => t.Job == job);
            Require(template != null && SoulIconSet.JobKey(job) != null, job + " is hireable and has a badge");
            Require(Array.FindAll(village.Recruits, r => r.Job == job).Length >= 4, job + " has at least a 일반, two 정예 and a 전설");
            int lower = 0, own = 0;
            foreach (var skill in village.TrainingActives)
            {
                if (skill.OriginJob != job) continue;
                if (skill.Grade == 1) lower++; else own++;
                Require(skill.Icon != null && skill.HasEffect() && (skill.Ultimate || Array.IndexOf(village.Dungeon.SkillBooks, skill) >= 0), skill.name + ": an icon, an effect and a book");
                Require(skill.Grade == 1 ? !skill.JobOnly : skill.RequiredJob == job, skill.name + " access rules");
            }
            Require(lower >= 2 && own >= 4, $"{job}: {lower} lower, {own} own skills");
            var hero = SoulDungeonSession.RecruitOne(template, rules);
            foreach (var skill in village.TrainingActives)
                if (skill.OriginJob == job) Require(hero.SkillBlock(skill) == null, $"{job} can use {skill.name} with its starting weapon and talent");
        }

        // a lunge goes through the first foe into the second; a shadow step lands behind its target
        var arenas = new List<SoulDungeonData>();
        SoulDungeonSession Arena(SoulMercenaryData job)
        {
            var data = ScriptableObject.CreateInstance<SoulDungeonData>(); arenas.Add(data);
            var rows = new string[14];
            for (int y = 0; y < rows.Length; y++) rows[y] = y == 0 || y == 13 ? "####################" : "#..................#";
            data.MapRows = string.Join("\n", rows); data.PartyStart = new Vector2Int(4, 7); data.Exit = new Vector2Int(18, 12); data.BossGatesExit = false;
            var mob = Load<SoulMonsterData>("MonsterGoblinWarrior");
            data.Monsters = new[] { new SoulMonsterSpawn { Monster = mob, Cell = new Vector2Int(6, 7) }, new SoulMonsterSpawn { Monster = mob, Cell = new Vector2Int(7, 7) } };
            var arena = new SoulDungeonSession(data, rules, new[] { job }, 23) { AutoExplore = false };
            foreach (var foe in arena.Monsters)
            {
                foe.Stats.Combat.Add(StatType.MaxHp, 10000 - foe.Stats.Total(StatType.MaxHp), "weapon_job_test");
                foe.Stats.Combat.Add(StatType.HpRegen, -foe.Stats.Total(StatType.HpRegen), "weapon_job_test");
                foe.Hp = 10000; foe.Statuses.Add(new SoulStatusState { Kind = SoulStatus.Stun, Remaining = 999 });
            }
            arena.Mercenaries[0].Position = arena.Map.Center(new Vector2Int(4, 7));
            return arena;
        }
        void Cast(SoulDungeonSession arena, SoulActiveSkillData skill, SoulCombatant target)
        {
            var hero = arena.Mercenaries[0]; hero.Stamina = 1000;
            arena.CastSkill(hero, target, skill, out bool cast);
            Require(cast, skill.name + " starts");
            for (int i = 0; i < 60; i++) arena.Tick(.05f);
        }
        var line = Arena(Array.Find(village.HireTemplates, t => t.Job == LancerJob));
        Cast(line, Load<SoulActiveSkillData>("SkillSpearLunge"), line.Monsters[0]);
        Require(line.Monsters[0].Hp < 10000 && line.Monsters[1].Hp < 10000, "꿰뚫기 hits both foes on its line");
        var behind = Arena(Array.Find(village.HireTemplates, t => t.Job == AssassinJob));
        var mark = behind.Monsters[1];
        Cast(behind, Load<SoulActiveSkillData>("SkillShadowStep"), mark);
        Require(mark.Hp < 10000 && behind.Mercenaries[0].Position.x > mark.Position.x, "그림자 걸음 lands behind its target and hits it");
        foreach (var data in arenas) UnityEngine.Object.DestroyImmediate(data);
        Debug.Log("Weapon job checks passed: 창기사 and 암살자.");
    }
}
