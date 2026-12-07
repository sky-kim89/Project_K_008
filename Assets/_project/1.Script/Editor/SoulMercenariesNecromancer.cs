using System;
using System.Collections.Generic;
using SoulMercenaries;
using UnityEditor;
using UnityEngine;

// 사령술사 (사령술): bones and souls — a bone arrow, a draining touch, skeletons raised at its side (the dungeon's own
// 해골 병사 / 해골 궁수 on the mercenaries' side: SoulActiveSkillData.Minions, SoulSessionMinions), a barrier of bone for
// a friend, souls torn for MP and a wail of the dead.
// Only what skills already do; a talent of its own (사령술), a template, a roster of four and placeholder icons.
public static partial class SoulMercenariesContentCreator
{
    public const string NecromancerJob = "사령술사";

    [MenuItem(ProjectKMenu.SoulDev + "사령술사 적용")]
    public static void ApplyNecromancer()
    {
        T Load<T>(string file) where T : UnityEngine.Object => AssetDatabase.LoadAssetAtPath<T>(DataPath + "/" + file + ".asset");
        MakePlaceholderIcons(NecromancerIcons);
        // 해골 일으키기 (a spirit field, the 소환사's way) gave way to real skeletons
        foreach (string gone in new[] { "SkillRaiseSkeleton" })
        {
            var old = Load<SoulActiveSkillData>(gone);
            if (old == null) continue;
            TrainingActives.Remove(old);
            AssetDatabase.DeleteAsset(DataPath + "/" + gone + ".asset");
        }
        AssetDatabase.DeleteAsset("Assets/_project/3.Textures/Icons/SoulMercenaries/skill_raise_skeleton.png");

        // ── 사령술: a magic talent like the others (distance, a staff in hand), its skills' power in damage and barriers ──
        var staffBound = Load<SoulPassiveSkillData>("PassiveStaffBound");
        float bound = staffBound != null && staffBound.AlwaysBonuses.Length > 0 ? staffBound.AlwaysBonuses[0].Value : .4f;
        var keepDistance = Load<SoulPatternData>("KeepDistance");
        const SoulSkillStat Dmg = SoulSkillStat.Damage, Spd = SoulSkillStat.CastSpeed, Cd = SoulSkillStat.Cooldown, Cost = SoulSkillStat.Cost,
            Dur = SoulSkillStat.Duration, Sup = SoulSkillStat.Support;
        var necromancy = Talent("TalentNecromancy", "necromancy", "사령술", SoulTalentKind.Magic, "망자의 뼈와 영혼을 부리는 재능.", IconSprite("job:necromancer"), null,
            Tier(keepDistance, Bonus(StatType.StaffBound, bound)), Tier(Mod(Dmg, .1f)), Tier(Mod(Dur, .15f), Mod(Cd, .1f), Bonus(StatType.MaxStamina, 10)), Tier(Mod(Sup, .15f), Mod(Spd, .1f)), Tier(Mod(Dmg, .15f), Mod(Cost, .1f)));
        Mastery(necromancy, "망자의 양식", "적을 쓰러뜨리면 최대 MP의 10%를 되찾습니다.", Bonus(StatType.KillMana, .1f));
        EditorUtility.SetDirty(necromancy);

        SoulResourceCost[] Mana(float amount) => new[] { new SoulResourceCost { Resource = SoulResource.Mana, Amount = amount } };
        SoulStatusApply St(SoulStatus kind, float chance, float duration, SoulValue dps = null, int grade = 1)
        { var s = Status(kind, Value(chance), Value(duration), dps); s.Grade = grade; return s; }
        var made = new List<SoulActiveSkillData>();
        // a clean start for each skill; it carries a token blow so the copy does not trip "does nothing" (OnValidate)
        var blank = ScriptableObject.CreateInstance<SoulActiveSkillData>(); blank.Damage = Value(1);
        SoulActiveSkillData Spell(string file, string id, string name, int grade, string description, Action<SoulActiveSkillData> set)
        {
            var skill = Asset(file, (SoulActiveSkillData s) =>
            {
                EditorUtility.CopySerialized(blank, s); s.name = file; s.Damage = Value();
                s.SoulId = id; s.SkillName = name; s.Description = description;
                s.OriginJob = NecromancerJob; s.RequiredJob = grade == 1 ? "" : NecromancerJob; s.Grade = s.BookTier = grade;
                s.RequiredTalent = necromancy; s.TalentTier = 1; s.Weapons = Array.Empty<string>();
                s.Trigger = SoulTrigger.Cast; s.DamageSchool = SoulDamageSchool.Magic; s.DamageKind = SoulDamageKind.Arcane;
                s.Icon = IconSprite("skill:" + id);
                set(s);
            });
            Present(skill); EditorUtility.SetDirty(skill);
            made.Add(skill);
            return skill;
        }

        var boneArrow = Spell("SkillBoneArrow", "bone_arrow", "뼈 화살", 1, "날카로운 뼈 조각을 쏘아 처음 맞은 적을 꿰뚫고 피를 흘리게 합니다.", s =>
        {
            s.ProjectileSpeed = 8; s.Range = 6; s.CastTime = .6f; s.Cooldown = 3; s.Costs = Mana(7); s.DamageKind = SoulDamageKind.Pierce;
            s.Damage = Value(4, Term(StatType.Magic, .8f)); s.Status = St(SoulStatus.Bleed, .3f, 3, Value(1, Term(StatType.Magic, .1f)));
        });
        var lifeDrain = Spell("SkillLifeDrain", "life_drain", "생명 흡수", 1, "대상의 생명을 빨아들입니다. 준 피해의 60%만큼 HP를 회복합니다.", s =>
        {
            s.Range = 5; s.CastTime = .8f; s.Cooldown = 8; s.Costs = Mana(10); s.Drain = .6f;
            s.Damage = Value(3, Term(StatType.Magic, .7f));
        });
        var skeletonWarrior = Load<SoulMonsterData>("MonsterSkeleton");
        var skeletonArcher = Load<SoulMonsterData>("MonsterSkeletonArcher");
        if (skeletonWarrior == null || skeletonArcher == null) throw new Exception("the skeleton monsters are missing");
        // raised skeletons: the dungeon's own, on its side — stronger with the spell's power, gone after Duration
        void Raise(SoulActiveSkillData s, float mana, float life, params SoulMonsterData[] minions)
        {
            s.Trigger = SoulTrigger.InRange; s.Minions = minions; s.Range = 6; s.CastTime = 1f; s.Cooldown = 6; s.Costs = Mana(mana);
            s.Duration = Value(life); s.DamageKind = SoulDamageKind.Pierce;
        }
        var warrior = Spell("SkillSummonSkeletonWarrior", "summon_skeleton_warrior", "해골 병사 소환", 2, "해골 병사를 일으킵니다. 사령술사를 따라다니며 가까운 적과 맞붙어 싸우고, 시간이 지나면 부서집니다.",
            s => Raise(s, 16, 20, skeletonWarrior));
        var archer = Spell("SkillSummonSkeletonArcher", "summon_skeleton_archer", "해골 궁수 소환", 2, "해골 궁수를 일으킵니다. 사령술사를 따라다니며 떨어진 곳에서 활을 쏘고, 시간이 지나면 부서집니다.",
            s => Raise(s, 18, 20, skeletonArcher));
        var legion = Spell("SkillSkeletonLegion", "skeleton_legion", "망자의 군세", 3, "해골 병사 둘과 해골 궁수 하나를 한꺼번에 일으킵니다. 시간이 지나면 모두 부서집니다.",
            s => { Raise(s, 34, 24, skeletonWarrior, skeletonWarrior, skeletonArcher); s.CastTime = 1.6f; s.Cooldown = 10; });
        var harvest = Spell("SkillSoulHarvest", "soul_harvest", "영혼 수확", 2, "대상 주변 적들의 영혼을 긁어냅니다. 맞은 적의 MP·스태미나 25%를 빼앗습니다.", s =>
        {
            s.Burst = true; s.AtTarget = true; s.Range = 5; s.Radius = Value(2); s.CastTime = .9f; s.Cooldown = 12; s.Costs = Mana(12); s.Sap = .25f;
            s.Damage = Value(4, Term(StatType.Magic, .5f));
        });
        var boneArmor = Spell("SkillBoneArmor", "bone_armor", "망자의 갑옷", 2, "공격받는 동료를 뼈 갑옷으로 감쌉니다. 갑옷이 먼저 피해를 받아냅니다.", s =>
        {
            s.Trigger = SoulTrigger.AllyHurt; s.Range = 5; s.CastTime = .6f; s.Cooldown = 12; s.Costs = Mana(14); s.Duration = Value(8);
            s.Barrier = Value(10, Term(StatType.Magic, 2f), Term(StatType.Will, .5f));
        });
        var wail = Spell("SkillDeathWail", "death_wail", "망자의 통곡", 3, "망자들의 통곡으로 넓은 범위의 적을 할퀴고 겁에 질리게 합니다. 준 피해의 30%만큼 HP를 회복합니다.", s =>
        {
            s.Burst = true; s.AtTarget = true; s.Range = 6; s.Radius = Value(3.2f); s.CastTime = 1.6f; s.Cooldown = 20; s.Costs = Mana(32); s.Drain = .3f;
            s.Damage = Value(14, Term(StatType.Magic, 1.7f)); s.Status = St(SoulStatus.Fear, .5f, 2.5f);
        });
        UnityEngine.Object.DestroyImmediate(blank);

        // ── the job ──
        var necromancer = Asset("MercenaryNecromancer", (SoulMercenaryData t) =>
        {
            EditorUtility.CopySerialized(Load<SoulMercenaryData>("MercenarySummoner"), t); t.name = "MercenaryNecromancer";
            t.Id = "necromancer"; t.DisplayName = "오스릭"; t.Job = NecromancerJob; t.Role = SoulRole.Ranged; t.Race = Load<SoulRaceData>("RaceHuman");
            t.StartingEquipment = new[] { Load<SoulEquipmentData>("EquipmentStaff") };
            t.BaseStats = new[] { Bonus(StatType.Strength, 6), Bonus(StatType.Vitality, 11), Bonus(StatType.Agility, 9), Bonus(StatType.Magic, 18), Bonus(StatType.Will, 14),
                Bonus(StatType.Luck, 8), Bonus(StatType.Durability, 4), Bonus(StatType.AntiMagic, 6), Bonus(StatType.Regeneration, 4), Bonus(StatType.Recovery, 8) };
            t.GrowthWeights = new[] { Bonus(StatType.Magic, 3), Bonus(StatType.Will, 1) }; t.WeakGrowth = WeakGrowthOf(NecromancerJob);
            t.Talents = new[] { new SoulTalentGrant(necromancy) }; t.FavoredTalents = new[] { necromancy };
            t.Passives = Array.Empty<SoulPassiveSkillData>();
            t.ActiveSkills = new[] { boneArrow, Load<SoulActiveSkillData>("ActionManaBreath") };
            t.Look = new SoulAppearancePatch { Hair = "Hair6#E6E0C8", Helmet = "NecromancerHood", Armor = "NecromancerRobe" };
        });

        // ── the roster: 일반, two 정예, a 전설 (every one knows the template's 뼈 화살) ──
        const StatType Vit = StatType.Vitality, Agi = StatType.Agility, Mag = StatType.Magic, Wil = StatType.Will, Luk = StatType.Luck, Str = StatType.Strength;
        SoulPassiveSkillData Trait(string id, string name, string description, params SoulStatBonus[] bonuses)
            => Asset("PassiveSig_" + id, (SoulPassiveSkillData item) =>
            {
                item.SoulId = "sig_" + id; item.SkillName = name; item.Description = description; item.AlwaysBonuses = bonuses;
                item.SoulEvent = SoulTrigger.Always; item.MapTraits = 0; item.Icon = IconSprite("passive:sig_" + id);
            });
        SoulRecruitData Recruit(string id, string name, string race, SoulStyleRarity rarity, string title, string concept, string synopsis,
            StatType up, StatType down, SoulStatBonus[] stats, SoulStatBonus[] growth, SoulActiveSkillData[] actives, SoulPassiveSkillData trait, SoulAppearancePatch look)
            => Asset("Recruits/Recruit_" + id, (SoulRecruitData r) =>
            {
                r.Id = id; r.DisplayName = name; r.Template = necromancer; r.Race = Load<SoulRaceData>(race); r.Rarity = rarity; r.PriceShift = 0;
                r.Title = title; r.Concept = concept; r.Synopsis = synopsis; r.Up = up; r.Down = down;
                r.Stats = stats ?? Array.Empty<SoulStatBonus>(); r.Growth = growth ?? Array.Empty<SoulStatBonus>();
                r.Talents = Array.Empty<SoulTalentGrant>(); r.Actives = actives;
                r.Passives = trait != null ? new[] { trait } : Array.Empty<SoulPassiveSkillData>();
                r.Frontline = false; r.Weapon = null; r.Look = look;
            });
        SoulAppearancePatch Look(string hair, string outfit = null, string cape = null) => new SoulAppearancePatch { Hair = hair, Armor = outfit, Cape = cape };
        var roster = new[]
        {
            Recruit("morten", "모르텐", "RaceHuman", SoulStyleRarity.Normal, null, "묘지에서 주운 책으로 사령술을 익혔습니다.",
                "마을 묘지기의 아들. 무덤 사이에서 주운 낡은 책 한 권으로 뼈를 움직이는 법을 배웠다. 망자에게 말을 거는 버릇이 있다.",
                Mag, Str, null, null, new[] { boneArrow }, null, Look("Hair12#7C7C84")),
            Recruit("vayla", "베일라", "RaceElf", SoulStyleRarity.Special, "뼈 세공사", "해골을 곁에 두고 싸웁니다. 몸은 약합니다.",
                "엘프 숲의 오래된 무덤을 지키던 세공사. 뼈에 새긴 룬으로 망자를 깨운다. 해골들에게 하나하나 이름을 붙여 준다.",
                Mag, Vit, new[] { Bonus(Mag, 8), Bonus(Wil, 2), Bonus(Vit, -2) }, new[] { Bonus(Mag, 2) }, new[] { boneArrow, warrior, lifeDrain },
                Trait("vayla", "뼈의 노래", "MP를 쓰는 스킬의 효과가 10% 오르고 최대 MP가 15 오릅니다.", Bonus(StatType.SpellPower, .1f), Bonus(StatType.MaxMp, 15)),
                Look("Hair14#B8C8F8", "DarkNecromant")),
            Recruit("kars", "카르스", "RaceDwarf", SoulStyleRarity.Special, "묘지기", "망자를 지키며 동료를 감쌉니다. 발이 느립니다.",
                "드워프 납골당의 마지막 묘지기. 조상의 뼈로 만든 갑옷을 동료에게 입힌다. 죽음이 두렵지 않다고 말하지만 밤에는 등불을 켠다.",
                Wil, Agi, new[] { Bonus(Wil, 6), Bonus(Mag, 4), Bonus(Agi, -2) }, new[] { Bonus(Wil, 2) }, new[] { boneArrow, boneArmor },
                Trait("kars", "묘지기", "공포 내성이 30% 오르고 부상이 30% 느리게 쌓입니다.", Bonus(StatType.FearResist, .3f), Bonus(StatType.WoundResist, .3f)),
                Look("Hair5#5D2C28", "DeathRobe")),
            Recruit("malakai", "말라카이", "RaceHuman", SoulStyleRarity.Rare, "죽음의 군주", "망자의 군세를 부리던 사령술사. 그가 지나간 자리엔 통곡만 남습니다.",
                "한때 왕국 하나를 망자로 채웠다는 소문의 사령술사. 소문의 절반은 사실이다. 던전 깊은 곳의 영혼들이 그를 부른다고 한다.",
                Mag, Agi, new[] { Bonus(Mag, 10), Bonus(Wil, 6), Bonus(Vit, 2) }, new[] { Bonus(Mag, 2), Bonus(Wil, 1) }, new[] { boneArrow, harvest, legion, wail },
                Trait("malakai", "죽음의 군주", "MP를 쓰는 스킬의 효과가 25% 오르고, 준 피해의 8%를 흡혈하며, 적을 쓰러뜨리면 MP를 5 되찾습니다.",
                    Bonus(StatType.SpellPower, .25f), Bonus(StatType.LifeSteal, .08f), Bonus(StatType.KillMana, 5)),
                Look("Hair1#1A1A1A", "NecromancerRobe", "Cape#1A1A1A")),
        };

        // ── where they are found ──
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
            if (!templates.Contains(necromancer)) templates.Add(necromancer);
            village.HireTemplates = templates.ToArray(); village.AllMercenaries = All<SoulMercenaryData>();
            var recruits = new List<SoulRecruitData>(village.Recruits);
            foreach (var recruit in roster) if (!recruits.Contains(recruit)) recruits.Add(recruit);
            village.Recruits = recruits.ToArray();
            var pool = new List<SoulActiveSkillData>(village.TrainingActives);
            pool.RemoveAll(s => s == null);
            foreach (var skill in made) if (!pool.Contains(skill)) pool.Add(skill);
            village.TrainingActives = pool.ToArray(); village.AllSkills = All<SoulActiveSkillData>(); village.AllTalents = All<SoulTalentData>();
            EditorUtility.SetDirty(village);
        }
        ApplyCastTweens();
        AssetDatabase.SaveAssets();
        Debug.Log($"Necromancer applied: {made.Count} skills, {roster.Length} recruits, talent {necromancy.Name}.");
    }

    static readonly (string key, IconArt.Glyph glyph, string hex, IconArt.Bg back, IconArt.Frame frame, IconArt.Badge badge)[] NecromancerIcons =
    {
        ("job:necromancer", IconArt.Glyph.Skull, "90E0B0", IconArt.Bg.Burst, IconArt.Frame.Round, IconArt.Badge.None),
        ("skill:bone_arrow", IconArt.Glyph.Arrows, "E8E0D0", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.None),
        ("skill:life_drain", IconArt.Glyph.Heart, "C04060", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.Minus),
        ("skill:summon_skeleton_warrior", IconArt.Glyph.Sword, "E8E0D0", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.Plus),
        ("skill:summon_skeleton_archer", IconArt.Glyph.Bow, "E8E0D0", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.Plus),
        ("skill:skeleton_legion", IconArt.Glyph.Soldiers, "80F0B0", IconArt.Bg.Halo, IconArt.Frame.Rivet, IconArt.Badge.Plus),
        ("skill:soul_harvest", IconArt.Glyph.Aura, "90E0B0", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.Down),
        ("skill:bone_armor", IconArt.Glyph.Shield, "D8D0C0", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.Up),
        ("skill:death_wail", IconArt.Glyph.Skull, "80F0B0", IconArt.Bg.Halo, IconArt.Frame.Rivet, IconArt.Badge.Bolt),
        ("passive:sig_vayla", IconArt.Glyph.Skull, "80A8FF", IconArt.Bg.Radial, IconArt.Frame.Double, IconArt.Badge.Star),
        ("passive:sig_kars", IconArt.Glyph.Shield, "80A8FF", IconArt.Bg.Radial, IconArt.Frame.Double, IconArt.Badge.Star),
        ("passive:sig_malakai", IconArt.Glyph.Crown, "FFC040", IconArt.Bg.Halo, IconArt.Frame.Rivet, IconArt.Badge.Star),
    };

    [MenuItem(ProjectKMenu.SoulDev + "사령술사 검증")]
    public static void ValidateNecromancer()
    {
        T Load<T>(string file) where T : UnityEngine.Object => AssetDatabase.LoadAssetAtPath<T>(DataPath + "/" + file + ".asset");
        var village = Load<SoulVillageData>("Village");
        var rules = village.StatRules;
        var template = Array.Find(village.HireTemplates, t => t.Job == NecromancerJob);
        Require(template != null && SoulIconSet.JobKey(NecromancerJob) != null, "사령술사 is hireable and has a badge");
        Require(Array.FindAll(village.Recruits, r => r.Job == NecromancerJob).Length >= 4, "사령술사 has at least a 일반, two 정예 and a 전설");
        Require(Array.IndexOf(village.AllTalents, Load<SoulTalentData>("TalentNecromancy")) >= 0, "사령술 is a known talent");
        int lower = 0, own = 0;
        var hero = SoulDungeonSession.RecruitOne(template, rules);
        foreach (var skill in village.TrainingActives)
        {
            if (skill.OriginJob != NecromancerJob) continue;
            if (skill.Grade == 1) lower++; else own++;
            Require(skill.Icon != null && skill.HasEffect() && (skill.Ultimate || Array.IndexOf(village.Dungeon.SkillBooks, skill) >= 0), skill.name + ": an icon, an effect and a book");
            Require(skill.Grade == 1 ? !skill.JobOnly : skill.RequiredJob == NecromancerJob, skill.name + " access rules");
            Require(hero.SkillBlock(skill) == null, "사령술사 can use " + skill.name);
        }
        Require(lower == 2 && own >= 6, $"사령술사: {lower} lower, {own} own skills");
        Require(Load<SoulActiveSkillData>("SkillRaiseSkeleton") == null, "해골 일으키기 (a spirit) is gone");

        // 생명 흡수 gives back life; a raised skeleton follows, fights the foe and crumbles in time
        var data = ScriptableObject.CreateInstance<SoulDungeonData>();
        var rows = new string[14];
        for (int y = 0; y < rows.Length; y++) rows[y] = y == 0 || y == 13 ? "####################" : "#..................#";
        data.MapRows = string.Join("\n", rows); data.PartyStart = new Vector2Int(4, 7); data.Exit = new Vector2Int(18, 12); data.BossGatesExit = false;
        data.Monsters = new[] { new SoulMonsterSpawn { Monster = Load<SoulMonsterData>("MonsterGoblinWarrior"), Cell = new Vector2Int(7, 7) } };
        var arena = new SoulDungeonSession(data, rules, new[] { template }, 29) { AutoExplore = false };
        var foe = arena.Monsters[0];
        foe.Stats.Combat.Add(StatType.MaxHp, 10000 - foe.Stats.Total(StatType.MaxHp), "necro_test"); foe.Hp = 10000;
        foe.Statuses.Add(new SoulStatusState { Kind = SoulStatus.Stun, Remaining = 999 });
        var caster = arena.Mercenaries[0]; caster.Position = arena.Map.Center(new Vector2Int(4, 7));
        caster.Mp = 1000; caster.Hp = caster.Stats.Total(StatType.MaxHp) * .3f; float before = caster.Hp;
        arena.CastSkill(caster, foe, Load<SoulActiveSkillData>("SkillLifeDrain"), out bool drained);
        for (int i = 0; i < 40; i++) arena.Tick(.05f);
        Require(drained && foe.Hp < 10000 && caster.Hp > before, "생명 흡수 hurts its target and heals its caster");
        caster.Mp = 1000; caster.Cooldown = 0;
        var summon = Load<SoulActiveSkillData>("SkillSummonSkeletonWarrior");
        arena.CastSkill(caster, foe, summon, out bool raised);
        for (int i = 0; i < 30 && arena.MinionsOf(caster) == 0; i++) arena.Tick(.05f);
        Require(raised && arena.MinionsOf(caster) == 1, "해골 병사 소환 raises one skeleton");
        var skeleton = arena.Minions[0];
        Require(skeleton.Allied && skeleton.Master == caster, "the skeleton is on its master's side");
        caster.Statuses.Add(new SoulStatusState { Kind = SoulStatus.Stun, Remaining = 999 }); // from here on the blows are the skeleton's
        float hurt = foe.Hp;
        for (int i = 0; i < 120 && foe.Hp >= hurt; i++) arena.Tick(.05f);
        Require(foe.Hp < hurt, $"the skeleton fights its master's foe ({skeleton.Action}, {Vector2.Distance(skeleton.Position, foe.Position):0.0} away, target {skeleton.CurrentTarget?.CombatId})");
        foe.Hp = 0; // nothing left to fight: it comes back to its master
        caster.Statuses.Clear(); caster.Position = arena.Map.Center(new Vector2Int(12, 7));
        caster.Statuses.Add(new SoulStatusState { Kind = SoulStatus.Stun, Remaining = 999 });
        for (int i = 0; i < 120; i++) arena.Tick(.05f);
        Require(skeleton.Alive && Vector2.Distance(skeleton.Position, caster.Position) < 3f, $"the skeleton follows its master ({Vector2.Distance(skeleton.Position, caster.Position):0.0} away)");
        for (int i = 0; i < 500 && skeleton.Alive; i++) arena.Tick(.05f);
        Require(!skeleton.Alive && arena.MinionsOf(caster) == 0, "the skeleton crumbles when its time runs out");
        var legion = Load<SoulActiveSkillData>("SkillSkeletonLegion");
        Require(legion.Minions.Length == 3 && Array.Exists(legion.Minions, m => m.name == "MonsterSkeleton") && Array.Exists(legion.Minions, m => m.name == "MonsterSkeletonArcher"),
            "망자의 군세 raises both kinds");
        UnityEngine.Object.DestroyImmediate(data);
        Debug.Log("Necromancer checks passed.");
    }
}
