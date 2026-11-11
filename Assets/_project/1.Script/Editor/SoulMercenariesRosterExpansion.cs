using System;
using System.Collections.Generic;
using SoulMercenaries;
using UnityEditor;
using UnityEngine;

// 2026-11-11 roster expansion: the jobs added later had two to four people each and the older ones five or six own
// skills. Every job now has at least 일반 3 · 정예 6 · 전설 3 (the hand-made grades of the first five jobs) and at
// least eight skills of its own, five of them 직업 전용. New skills only combine what skills already do; each has
// its own impact line in SoulSkillFx.Signature. Design notes: Docs/Roster_Expansion_KO.md.
public static partial class SoulMercenariesContentCreator
{
    public static readonly string[] ExpandedJobs = { "마법사", "소환사", "궁수", "화염마법사", "빙결마법사", "저주술사", "창기사", "암살자", "사령술사" };

    [MenuItem(ProjectKMenu.SoulDev + "용병·스킬 확충 적용")]
    public static void ApplyRosterExpansion()
    {
        T Load<T>(string file) where T : UnityEngine.Object => AssetDatabase.LoadAssetAtPath<T>(DataPath + "/" + file + ".asset");
        SoulActiveSkillData S(string file) => Load<SoulActiveSkillData>(file) ?? throw new Exception("missing skill " + file);
        SoulTalentData Talent(string file) => Load<SoulTalentData>(file) ?? throw new Exception("missing talent " + file + ": run the talents first");
        SoulMercenaryData Job(string file) => Load<SoulMercenaryData>(file) ?? throw new Exception("missing job " + file + ": run the jobs first");
        var sword = Talent("TalentSword"); var spirit = Talent("TalentSpirit"); var archery = Talent("TalentArchery"); var brawl = Talent("TalentBrawl");
        var scout = Talent("TalentScout"); var shield = Talent("TalentShield"); var heavy = Talent("TalentHeavy"); var spear = Talent("TalentSpear");
        var dagger = Talent("TalentDagger"); var elemental = Talent("TalentElemental");
        MakePlaceholderIcons(ExpansionSkillIcons);

        SoulResourceCost[] Stamina(float amount) => new[] { new SoulResourceCost { Resource = SoulResource.Stamina, Amount = amount } };
        SoulResourceCost[] Mana(float amount) => new[] { new SoulResourceCost { Resource = SoulResource.Mana, Amount = amount } };
        SoulBuffEffect Buff(StatType stat, SoulValue amount) => new SoulBuffEffect { Stat = stat, Amount = amount };
        SoulStatusApply St(SoulStatus kind, float chance, float duration, SoulValue dps = null, int grade = 1)
        { var s = Status(kind, Value(chance), Value(duration), dps); s.Grade = grade; return s; }
        const StatType Str = StatType.Strength, Vit = StatType.Vitality, Agi = StatType.Agility, Mag = StatType.Magic, Wil = StatType.Will, Luk = StatType.Luck;

        // ── the skills ──
        var made = new List<SoulActiveSkillData>();
        var blank = ScriptableObject.CreateInstance<SoulActiveSkillData>(); blank.Damage = Value(1); // a token blow so the copy does not trip OnValidate
        SoulActiveSkillData Skill(string file, string id, string name, string job, int grade, SoulTalentData talent, string weapon, string description, Action<SoulActiveSkillData> set)
        {
            var skill = Asset(file, (SoulActiveSkillData s) =>
            {
                EditorUtility.CopySerialized(blank, s); s.name = file; s.Damage = Value();
                s.SoulId = id; s.SkillName = name; s.Description = description;
                s.OriginJob = job; s.RequiredJob = grade == 1 ? "" : job; s.Grade = s.BookTier = grade;
                s.RequiredTalent = talent; s.TalentTier = 1; s.Weapons = weapon != null ? new[] { weapon } : Array.Empty<string>();
                s.Trigger = SoulTrigger.InRange; s.DamageSchool = SoulDamageSchool.Physical; s.DamageKind = SoulDamageKind.Slash;
                s.Icon = IconSprite("skill:" + id);
                set(s);
            });
            Present(skill); EditorUtility.SetDirty(skill);
            made.Add(skill);
            return skill;
        }
        void Spell(SoulActiveSkillData s, SoulDamageKind kind, float mana) { s.DamageSchool = SoulDamageSchool.Magic; s.DamageKind = kind; s.Costs = Mana(mana); }

        // 검사 — 검기와 반격: the blade reaches past its length, and a guard that bites back
        var swordWave = Skill("SkillSwordWave", "sword_wave", "검기 날리기", "검사", 1, sword, "sword", "검을 크게 휘둘러 검기를 날립니다. 일직선 위의 적을 모두 벱니다.", s =>
        {
            s.Line = true; s.Width = .5f; s.Range = 4.5f; s.CastTime = .6f; s.Cooldown = 9; s.Technique = true; s.Costs = Mana(8);
            s.Damage = Value(5, Term(Str, .8f), Term(Agi, .2f));
        });
        var galeCut = Skill("SkillGaleCut", "gale_cut", "질풍참", "검사", 2, sword, "sword", "바람처럼 내달리며 앞을 가로막은 적을 모두 베고 지나갑니다.", s =>
        {
            s.Line = true; s.Width = .7f; s.Range = 4f; s.Advance = 3f; s.CastTime = .5f; s.Cooldown = 14; s.Costs = Stamina(12);
            s.Damage = Value(9, Term(Str, 1.1f), Term(Agi, .5f));
        });
        // (file names apart from the retired SkillCounterStance / SkillBladeStorm, which the creator deletes)
        var counter = Skill("SkillRiposteStance", "counter_stance", "반격 태세", "검사", 2, sword, "sword", "검을 비스듬히 세우고 받아칠 자세를 잡습니다. 그동안 근접 공격한 적은 피해 일부를 되돌려받고 피를 흘립니다.", s =>
        {
            s.Range = 2.2f; s.CastTime = .3f; s.Cooldown = 20; s.Costs = Stamina(8); s.Duration = Value(5);
            s.SelfBuffs = new[] { Buff(StatType.Armor, Value(4, Term(Vit, .4f))), Buff(StatType.Thorns, Value(.3f)) };
            s.RetaliationStatus = St(SoulStatus.Bleed, .6f, 3, Value(2, Term(Str, .15f)));
        });
        var bladeStorm = Skill("SkillSwordStorm", "blade_storm", "검기 폭풍", "검사", 3, sword, "sword", "검기를 소용돌이처럼 퍼부어 한 곳에 모인 적을 모두 베고 깊은 상처를 남깁니다.", s =>
        {
            s.Burst = true; s.AtTarget = true; s.Range = 4.5f; s.Radius = Value(2.4f); s.CastTime = 1.1f; s.Cooldown = 18; s.Technique = true; s.Costs = Mana(22);
            s.Damage = Value(14, Term(Str, 1.4f), Term(Agi, .6f));
            s.Status = St(SoulStatus.Bleed, .7f, 4, Value(2, Term(Str, .2f)), 2);
        });

        // 소환사 — 원소 부리기: the spirits' strength lent for a moment, not only spirits at its side
        var spiritGust = Skill("SkillSpiritGust", "spirit_gust", "바람의 손짓", "소환사", 1, spirit, null, "바람 정령의 힘을 빌려 앞쪽으로 돌풍을 일으킵니다. 맞은 적은 멀리 밀려납니다.", s =>
        {
            Spell(s, SoulDamageKind.Wind, 10); s.Line = true; s.Width = 1.2f; s.Range = 3.5f; s.CastTime = .7f; s.Cooldown = 10; s.Knockback = 1.3f;
            s.Damage = Value(3, Term(Mag, .4f));
        });
        var aegis = Skill("SkillSpiritAegis", "spirit_aegis", "정령의 가호", "소환사", 2, spirit, null, "정령들이 주변 동료를 감쌉니다. 한동안 방어력과 마법 내성이 오릅니다.", s =>
        {
            Spell(s, SoulDamageKind.Wind, 18); s.Trigger = SoulTrigger.AllySupport; s.Radius = Value(4.5f); s.Duration = Value(10); s.CastTime = .8f; s.Cooldown = 24;
            s.SelfBuffs = new[] { Buff(StatType.Armor, Value(4, Term(Wil, .3f))), Buff(StatType.MagicResist, Value(.15f)) };
        });
        var earthGrasp = Skill("SkillEarthGrasp", "earth_grasp", "대지의 손아귀", "소환사", 2, spirit, null, "땅의 정령이 솟아올라 한 곳의 적을 움켜쥡니다. 맞은 적은 한동안 제대로 걷지 못합니다.", s =>
        {
            Spell(s, SoulDamageKind.Stone, 20); s.Burst = true; s.AtTarget = true; s.Range = 6f; s.Radius = Value(2f); s.CastTime = 1f; s.Cooldown = 14;
            s.Damage = Value(6, Term(Mag, .8f)); s.Status = St(SoulStatus.Slow, .9f, 3, null, 2);
        });
        var kingStorm = Skill("SkillSpiritKingStorm", "spirit_king_storm", "정령왕의 폭풍", "소환사", 3, spirit, null, "정령왕을 불러 거센 회오리를 일으킵니다. 주변의 적을 한가운데로 빨아들이며 큰 피해를 줍니다.", s =>
        {
            Spell(s, SoulDamageKind.Wind, 36); s.Burst = true; s.AtTarget = true; s.Range = 6f; s.Radius = Value(3f); s.CastTime = 1.8f; s.Cooldown = 22; s.Pull = .9f;
            s.Damage = Value(16, Term(Mag, 1.8f));
        });

        // 궁수 — 특수 화살: fire, a splitting head, a gale
        var fireArrow = Skill("SkillFireArrow", "fire_arrow", "불화살", "궁수", 1, archery, "bow", "화살촉에 불을 붙여 쏩니다. 맞은 적에게 화상을 입힙니다.", s =>
        {
            s.Range = 5.5f; s.CastTime = .7f; s.Cooldown = 9; s.Costs = Stamina(8); s.DamageKind = SoulDamageKind.Fire;
            s.Damage = Value(3, Term(Agi, .6f)); s.Status = St(SoulStatus.Burn, 1, 3, Value(1, Term(Agi, .1f)));
        });
        var forkArrow = Skill("SkillForkArrow", "fork_arrow", "갈래 화살", "궁수", 2, archery, "bow", "맞으면 갈라지는 화살을 쏩니다. 첫 대상 뒤로 가까운 적 둘을 더 맞히며, 갈라질수록 약해집니다.", s =>
        {
            s.Range = 5.5f; s.Chain = 2; s.CastTime = .8f; s.Cooldown = 12; s.Costs = Stamina(10); s.DamageKind = SoulDamageKind.Pierce;
            s.Damage = Value(5, Term(Agi, .8f));
        });
        var galeArrow = Skill("SkillGaleArrow", "gale_arrow", "질풍 화살", "궁수", 3, archery, "bow", "시위를 끝까지 당겨 바람을 두른 화살을 쏩니다. 일직선 위의 모든 적을 꿰뚫고 밀어냅니다.", s =>
        {
            s.Line = true; s.Width = .8f; s.Range = 8f; s.CastTime = 1.3f; s.Cooldown = 18; s.Costs = Stamina(18); s.Knockback = 1f; s.DamageKind = SoulDamageKind.Wind;
            s.Damage = Value(16, Term(Agi, 1.8f));
        });

        // 투사 — 야성과 투지
        Skill("SkillSavageBite", "savage_bite", "물어뜯기", "투사", 1, brawl, null, "적에게 달려들어 물어뜯습니다. 피를 흘리게 하고 준 피해의 일부를 HP로 되찾습니다.", s =>
        {
            s.Range = 1.6f; s.CastTime = .5f; s.Cooldown = 9; s.Costs = Stamina(8); s.DamageKind = SoulDamageKind.Pierce; s.Drain = .25f;
            s.Damage = Value(4, Term(Str, .8f)); s.Status = St(SoulStatus.Bleed, .6f, 3, Value(1, Term(Str, .1f)));
        });
        Skill("SkillIndomitable", "indomitable", "불굴의 투지", "투사", 2, brawl, null, "쓰러지기 직전에 이를 악뭅니다. HP를 조금 되찾고, 한동안 방어력이 오르며 잘 넘어지지 않습니다.", s =>
        {
            s.Trigger = SoulTrigger.LowHealth; s.Range = 3f; s.CastTime = .3f; s.Cooldown = 40; s.Costs = Stamina(6); s.Duration = Value(6);
            s.Heal = Value(8, Term(Vit, 1.2f));
            s.SelfBuffs = new[] { Buff(StatType.Armor, Value(6, Term(Vit, .5f))), Buff(StatType.DownResist, Value(.5f)) };
        });
        Skill("SkillEarthShatter", "earth_shatter", "대지 분쇄", "투사", 3, brawl, null, "두 주먹으로 땅을 내리쳐 주변을 뒤흔듭니다. 주변의 적에게 큰 피해를 주고 넘어뜨립니다.", s =>
        {
            s.Burst = true; s.Range = 2.2f; s.Radius = Value(2.6f); s.CastTime = 1f; s.Cooldown = 18; s.Costs = Stamina(18); s.Knockback = .6f; s.KnockDown = .5f;
            s.DamageKind = SoulDamageKind.Stone; s.Damage = Value(14, Term(Str, 1.6f));
        });

        // 길잡이 — 사냥 도구
        Skill("SkillNetThrow", "net_throw", "그물 던지기", "길잡이", 1, scout, null, "그물을 던져 한 곳의 적을 옭아맵니다. 걸린 적은 한동안 제대로 걷지 못합니다.", s =>
        {
            s.Burst = true; s.AtTarget = true; s.Range = 5f; s.Radius = Value(1.3f); s.CastTime = .6f; s.Cooldown = 14; s.Costs = Stamina(6); s.DamageKind = SoulDamageKind.Impact;
            s.Status = St(SoulStatus.Slow, .9f, 3.5f, null, 2);
        });
        Skill("SkillFlashBomb", "flash_bomb", "섬광탄", "길잡이", 2, scout, null, "번쩍이는 화약을 던집니다. 주변의 적이 기절하거나 방향을 잃습니다.", s =>
        {
            s.Burst = true; s.AtTarget = true; s.Range = 5f; s.Radius = Value(2f); s.CastTime = .6f; s.Cooldown = 20; s.Costs = Stamina(8); s.DamageKind = SoulDamageKind.Impact;
            s.Status = St(SoulStatus.Stun, .5f, 1.4f); s.Extra = St(SoulStatus.Confuse, .3f, 2);
        });
        Skill("SkillAmbushShot", "ambush_shot", "기습 사격", "길잡이", 3, archery, "bow", "적을 먼저 발견하면 몸을 숨긴 채 한 발을 쏩니다. 큰 피해를 주고 발을 묶습니다.", s =>
        {
            s.Trigger = SoulTrigger.Encounter; s.Instant = true; s.Range = 7f; s.CastTime = .6f; s.Cooldown = 20; s.Costs = Stamina(12); s.DamageKind = SoulDamageKind.Pierce;
            s.Damage = Value(14, Term(Agi, 1.6f)); s.Status = St(SoulStatus.Slow, .8f, 3);
        });

        // 수호자 — 제압: a blow that stops, a pull to its own feet, the ground split open
        Skill("SkillShoulderBash", "shoulder_bash", "어깨 들이받기", "수호자", 1, null, null, "어깨를 앞세워 들이받습니다. 맞은 적은 밀려나고 잠시 기절할 수 있습니다.", s =>
        {
            s.Range = 2.2f; s.Advance = 1.5f; s.CastTime = .5f; s.Cooldown = 10; s.Costs = Stamina(8); s.Knockback = .8f; s.DamageKind = SoulDamageKind.Impact;
            s.Damage = Value(4, Term(Str, .5f), Term(Vit, .3f)); s.Status = St(SoulStatus.Stun, .35f, 1.2f);
        });
        Skill("SkillDragIn", "drag_in", "끌어들이기", "수호자", 2, shield, null, "주변의 적을 자기 앞으로 끌어당기고, 한동안 적의 시선을 끕니다.", s =>
        {
            s.Burst = true; s.Range = 3f; s.Radius = Value(3.5f); s.CastTime = .6f; s.Cooldown = 18; s.Costs = Stamina(10); s.Pull = 1.6f; s.Duration = Value(5);
            s.SelfBuffs = new[] { Buff(StatType.Threat, Value(1.5f)), Buff(StatType.Armor, Value(4, Term(Vit, .4f))) };
        });
        Skill("SkillEarthSplitter", "earth_splitter", "대지 가르기", "수호자", 3, heavy, null, "무기로 땅을 내리찍어 앞으로 길게 갈라지게 합니다. 일직선 위의 적에게 큰 피해를 주고 넘어뜨립니다.", s =>
        {
            s.Line = true; s.Width = .9f; s.Range = 5f; s.CastTime = 1.1f; s.Cooldown = 20; s.Costs = Stamina(18); s.KnockDown = .5f; s.DamageKind = SoulDamageKind.Stone;
            s.Damage = Value(16, Term(Str, 1.6f), Term(Vit, .4f));
        });

        // 창기사 — 창 다루기: the shaft and the throw
        var shaftSweep = Skill("SkillShaftSweep", "shaft_sweep", "자루 후리기", "창기사", 1, spear, "spear", "창 자루로 적의 발을 후려 넘어뜨립니다.", s =>
        {
            s.Range = 2.6f; s.CastTime = .5f; s.Cooldown = 10; s.Costs = Stamina(8); s.KnockDown = .4f; s.DamageKind = SoulDamageKind.Impact;
            s.Damage = Value(4, Term(Str, .6f));
        });
        var javelin = Skill("SkillJavelin", "javelin", "투창", "창기사", 2, spear, "spear", "허리에 찬 짧은 창을 힘껏 던져 멀리 있는 적을 꿰뚫습니다. 맞은 적은 넘어질 수 있습니다.", s =>
        {
            s.Range = 6.5f; s.ProjectileSpeed = 10; s.ProjectileRadius = .15f; s.CastTime = .8f; s.Cooldown = 14; s.Costs = Stamina(12); s.KnockDown = .25f;
            s.DamageKind = SoulDamageKind.Pierce; s.Damage = Value(12, Term(Str, 1.3f), Term(Agi, .3f));
        });

        // 암살자 — 독칼
        var throatCut = Skill("SkillThroatCut", "throat_cut", "목 긋기", "암살자", 1, dagger, "dagger", "목을 그어 비명조차 막습니다. 맞은 적은 잠시 스킬을 쓰지 못하고 피를 흘립니다.", s =>
        {
            s.Range = 1.8f; s.CastTime = .4f; s.Cooldown = 12; s.Costs = Stamina(7);
            s.Damage = Value(4, Term(Agi, .7f)); s.Status = St(SoulStatus.Silence, .6f, 2); s.Extra = St(SoulStatus.Bleed, .5f, 3, Value(1, Term(Agi, .1f)));
        });
        var venomDance = Skill("SkillVenomDance", "venom_dance", "독무 베기", "암살자", 2, dagger, "dagger", "독 묻은 단검을 들고 몸을 돌려 주변의 적을 모두 벱니다. 맞은 적은 독에 걸립니다.", s =>
        {
            s.Burst = true; s.Range = 1.8f; s.Radius = Value(1.9f); s.CastTime = .7f; s.Cooldown = 14; s.Costs = Stamina(12);
            s.Damage = Value(5, Term(Agi, .7f)); s.Status = St(SoulStatus.Poison, .9f, 5, Value(2, Term(Agi, .2f)), 2);
        });

        // 저주술사 — 부식
        var corrosion = Skill("SkillCorrosionCurse", "corrosion_curse", "부식의 저주", "저주술사", 1, elemental, null, "몸을 썩게 하는 저주를 겁니다. 걸린 적은 한동안 독 피해를 입습니다.", s =>
        {
            Spell(s, SoulDamageKind.Poison, 10); s.Trigger = SoulTrigger.Cast; s.Range = 6f; s.CastTime = .8f; s.Cooldown = 8;
            s.Status = St(SoulStatus.Poison, 1, 6, Value(1, Term(Mag, .15f)));
        });
        UnityEngine.Object.DestroyImmediate(blank);

        // ── the people ──
        SoulPassiveSkillData Trait(string id, string name, string description, params SoulStatBonus[] bonuses)
            => Asset("PassiveSig_" + id, (SoulPassiveSkillData item) =>
            {
                item.SoulId = "sig_" + id; item.SkillName = name; item.Description = description; item.AlwaysBonuses = bonuses;
                item.SoulEvent = SoulTrigger.Always; item.MapTraits = 0; item.Icon = IconSprite("passive:sig_" + id);
            });
        var roster = new List<SoulRecruitData>();
        var traitIcons = new List<(string id, string job, SoulStyleRarity rarity)>();
        string[] pendingTrait = null;
        void R(string id, string name, SoulMercenaryData job, string race, SoulStyleRarity rarity, string title, string concept, string synopsis,
            StatType up, StatType down, SoulStatBonus[] stats, SoulStatBonus[] growth, SoulActiveSkillData[] actives, SoulAppearancePatch look)
        {
            SoulPassiveSkillData trait = null;
            if (rarity != SoulStyleRarity.Normal)
            {
                if (pendingTrait == null) throw new Exception(id + ": a 정예 or 전설 needs its trait (T before R)");
                trait = Trait(id, pendingTrait[0], pendingTrait[1], pendingBonuses);
                traitIcons.Add((id, job.Job, rarity));
            }
            pendingTrait = null; pendingBonuses = null;
            roster.Add(Asset("Recruits/Recruit_" + id, (SoulRecruitData r) =>
            {
                r.Id = id; r.DisplayName = name; r.Template = job; r.Race = Load<SoulRaceData>(race); r.Rarity = rarity; r.Founder = false; r.PriceShift = 0;
                r.Title = title; r.Concept = concept; r.Synopsis = synopsis; r.Up = up; r.Down = down;
                r.Stats = stats ?? Array.Empty<SoulStatBonus>(); r.Growth = growth ?? Array.Empty<SoulStatBonus>();
                r.Talents = Array.Empty<SoulTalentGrant>(); r.Actives = actives;
                r.Passives = trait != null ? new[] { trait } : Array.Empty<SoulPassiveSkillData>();
                r.Frontline = false; r.Weapon = null; r.Look = look;
            }));
        }
        void T(string name, string description, params SoulStatBonus[] bonuses) { pendingTrait = new[] { name, description }; pendingBonuses = bonuses; }
        SoulStatBonus[] B(params SoulStatBonus[] bonuses) => bonuses;
        SoulActiveSkillData[] K(params SoulActiveSkillData[] skills) => skills;
        SoulAppearancePatch Look(string hair, string outfit = null, string cape = null) => new SoulAppearancePatch { Hair = hair, Armor = outfit, Cape = cape };
        const SoulStyleRarity N = SoulStyleRarity.Normal, E = SoulStyleRarity.Special, L = SoulStyleRarity.Rare;
        const string Human = "RaceHuman", Elf = "RaceElf", Dwarf = "RaceDwarf", Beast = "RaceBeastkin";

        var mage = Job("MercenarySera"); var summoner = Job("MercenarySummoner"); var archer = Job("MercenaryArcher");
        var fire = Job("MercenaryFireMage"); var frost = Job("MercenaryFrostMage"); var hex = Job("MercenaryHexMage");
        var lancer = Job("MercenaryLancer"); var assassin = Job("MercenaryAssassin"); var necro = Job("MercenaryNecromancer");

        // 마법사 — 정예 4
        T("별의 궤적", "연쇄 스킬이 한 번 더 튕기고 MP를 쓰는 스킬의 효과가 10% 오릅니다.", Bonus(StatType.ChainBonus, 1), Bonus(StatType.SpellPower, .1f));
        R("tessia", "테시아", mage, Elf, E, "별 읽는 자", "별의 길을 따라 번개를 이어 붙입니다. 몸은 약합니다.",
            "엘프 천문탑에서 별자리를 기록하던 학자. 별과 별을 잇는 선이 번개의 길과 같다는 것을 알아낸 뒤 탑을 떠났다. 밤하늘이 보이지 않는 던전은 조금 답답해한다.",
            Mag, Vit, B(Bonus(Mag, 6), Bonus(Wil, 4), Bonus(Vit, -2)), B(Bonus(Mag, 2)), K(S("SkillManaBolt"), S("SkillChainLightning"), S("SkillHaste")), Look("Hair13#C8D8F8", "BlueWizardTunic"));
        T("룬 각인", "받는 피해의 15%를 MP로 대신 받고 마법 내성이 15% 오릅니다.", Bonus(StatType.ManaShield, .15f), Bonus(StatType.MagicResist, .15f));
        R("grovan", "그로반", mage, Dwarf, E, "룬 각인사", "갑옷에 룬을 새겨 마법을 막아 냅니다. 발이 느립니다.",
            "드워프 대장간에서 무기 대신 룬을 새기던 장인. 망치질보다 주문이 손에 맞는다는 걸 늦게 알았다. 수염에도 작은 룬을 하나 새겨 두었다.",
            Wil, Agi, B(Bonus(Wil, 6), Bonus(Mag, 4), Bonus(Agi, -2)), B(Bonus(Wil, 2)), K(S("SkillManaBolt"), S("SkillManaShield"), S("SkillSlow")), Look("Hair5#B05A2E", "DwarfTunic"));
        T("뇌운", "공격에 번개가 더해지고 치명타 확률이 5% 오릅니다.", Bonus(StatType.LightningAttack, 3), Bonus(StatType.CritChance, .05f));
        R("iris", "이리스", mage, Human, E, "번개 연구가", "번개를 병에 담으려다 머리카락이 늘 곤두서 있습니다.",
            "왕립 학회에서 쫓겨난 번개 연구가. 실험실 지붕을 세 번 날려 먹었다. 던전의 번개 정령을 잡아 연구하는 것이 꿈이다.",
            Mag, Str, B(Bonus(Mag, 7), Bonus(Luk, 3), Bonus(Str, -2)), B(Bonus(Mag, 2)), K(S("SkillManaBolt"), S("SkillChainLightning"), S("SkillGravityWell")), Look("Hair6#F0E060", "MusketeerTunic"));
        T("야생의 마력", "최대 MP가 15 오르고 MP 회복 속도가 20% 빨라집니다.", Bonus(StatType.MaxMp, 15), Bonus(StatType.ManaRegenRate, .2f));
        R("maro", "마로", mage, Beast, E, "야생 마법사", "책 없이 마법을 익혔습니다. 주문은 짧고 거칩니다.",
            "초원 부족의 주술사 밑에서 자랐다. 글은 읽지 못하지만 바람과 천둥이 하는 말은 알아듣는다. 도시 마법사들의 긴 주문을 들으면 하품을 한다.",
            Mag, Luk, B(Bonus(Mag, 5), Bonus(Vit, 3), Bonus(Wil, 2), Bonus(Luk, -2)), B(Bonus(Mag, 1), Bonus(Vit, 1)), K(S("SkillManaBolt"), S("SkillSlow"), S("SkillGravityWell")), Look("Hair8#6A4A2A", "Apache"));

        // 소환사 — 정예 4, 전설 1
        T("대지의 목소리", "넉백 저항이 30% 오르고 거는 상태이상 레벨이 1 오릅니다.", Bonus(StatType.KnockbackResist, .3f), Bonus(StatType.StatusGrade, 1));
        R("tir", "티르", summoner, Elf, E, "대지의 목소리", "땅속 정령과 이야기합니다. 서두르는 법이 없습니다.",
            "천 년 묵은 나무뿌리 아래에서 잠든 정령을 깨운 엘프. 그 뒤로 발밑의 흙이 늘 그녀를 따라다닌다. 걸음이 느린 대신 넘어지는 일도 없다.",
            Mag, Agi, B(Bonus(Mag, 6), Bonus(Vit, 4), Bonus(Agi, -2)), B(Bonus(Mag, 2)), K(S("SkillSummonFire"), earthGrasp, spiritGust), Look("Hair11#7A5A30", "DruidRobe"));
        T("바람의 아이", "이동 속도가 10% 오르고 최대 MP가 10 오릅니다.", Bonus(StatType.MoveSpeed, .1f), Bonus(StatType.MaxMp, 10));
        R("sila", "실라", summoner, Human, E, "언덕의 바람", "늑대 정령과 함께 들판을 뛰어다닙니다.",
            "바람이 세게 부는 언덕에서 양을 치던 소녀. 길 잃은 바람 늑대를 돌봐 준 뒤로 늑대 무리가 그녀를 따른다. 지금도 휘파람 한 번이면 늑대가 온다.",
            Agi, Str, B(Bonus(Mag, 5), Bonus(Agi, 5), Bonus(Str, -2)), B(Bonus(Agi, 1), Bonus(Mag, 1)), K(S("SkillSummonWind"), spiritGust), Look("Hair10#D8B070", "TravelerTunic"));
        T("광맥의 정령", "방어력이 8 오르고 부상이 20% 느리게 쌓입니다.", Bonus(StatType.Armor, 8), Bonus(StatType.WoundResist, .2f));
        R("boro", "보로", summoner, Dwarf, E, "광맥 정령사", "바위 정령으로 동료를 지킵니다. 발이 느립니다.",
            "광산 깊은 곳에서 바위 정령과 친구가 된 드워프 광부. 무너진 갱도에서 동료들을 구해 낸 뒤로 정령사가 되었다. 곡괭이는 아직 버리지 못했다.",
            Wil, Agi, B(Bonus(Wil, 5), Bonus(Mag, 3), Bonus(Vit, 2), Bonus(Agi, -2)), B(Bonus(Wil, 1), Bonus(Vit, 1)), K(S("SkillSummonFire"), aegis, earthGrasp), Look("Hair3#5D4030", "MinerArmour"));
        T("정령의 숨결", "4칸 안의 동료 HP 재생이 2 오르고 동료에게 거는 강화의 지속 시간이 20% 늘어납니다.", Bonus(StatType.RegenAura, 2), Bonus(StatType.BuffDuration, .2f));
        R("eirin", "에이린", summoner, Elf, E, "정령 수호자", "정령을 앞세워 동료를 감쌉니다.",
            "엘프 성소를 지키던 정령 수호자. 성소가 불탄 날 정령들만 데리고 살아남았다. 이제는 동료들을 성소처럼 지키겠다고 한다.",
            Mag, Str, B(Bonus(Mag, 5), Bonus(Wil, 5), Bonus(Str, -2)), B(Bonus(Mag, 1), Bonus(Wil, 1)), K(S("SkillSummonFrost"), aegis), Look("Hair14#E8F0FF", "ElfTunic"));
        T("정령왕의 계약", "MP를 쓰는 스킬의 효과가 20% 오르고, 스킬 재사용 대기가 10% 줄며, 최대 MP가 20 오릅니다.",
            Bonus(StatType.SpellPower, .2f), Bonus(StatType.SkillCooldownReduce, .1f), Bonus(StatType.MaxMp, 20));
        R("obern", "오베른", summoner, Elf, L, "정령왕의 계약자", "정령왕과 계약을 맺은 단 한 명의 엘프입니다.",
            "폭풍이 사흘 동안 숲을 휩쓴 밤, 정령왕이 그에게 이름을 물었다고 한다. 그날 이후 그의 곁에서는 늘 바람이 분다. 정령왕이 원하는 것이 무엇인지는 그만 안다.",
            Mag, Str, B(Bonus(Mag, 10), Bonus(Wil, 7), Bonus(Vit, 3), Bonus(Agi, 2)), B(Bonus(Mag, 2), Bonus(Wil, 1)), K(S("SkillSummonWind"), aegis, kingStorm), Look("Hair1#C0E8D0", "Angel", "Cape#3A7A5A"));

        // 궁수 — 정예 4, 전설 1
        T("불씨 주머니", "공격에 화염이 더해지고 화염 피해가 15% 오릅니다.", Bonus(StatType.FireAttack, 3), Bonus(StatType.FireFocus, .15f));
        R("rena", "레나", archer, Human, E, "불화살 사수", "화살촉마다 기름을 바릅니다. 불은 잘 붙습니다.",
            "산적 소굴을 불화살 한 통으로 태워 버린 국경 경비대 출신. 그 뒤로 별명이 '불씨'가 되었다. 부싯돌을 세 개씩 들고 다닌다.",
            Agi, Wil, B(Bonus(Agi, 6), Bonus(Str, 4), Bonus(Wil, -2)), B(Bonus(Agi, 2)), K(S("SkillQuickShot"), fireArrow, S("SkillPinShot")), Look("Hair3#B03020", "ArcherTunic"));
        T("갈래 촉", "연쇄 스킬이 한 번 더 튕기고 명중이 5% 오릅니다.", Bonus(StatType.ChainBonus, 1), Bonus(StatType.Accuracy, .05f));
        R("kairn", "카이른", archer, Elf, E, "갈래 화살", "화살 하나로 여럿을 맞힙니다. 화살촉은 직접 깎습니다.",
            "엘프 화살 장인의 막내아들. 아버지가 버린 갈라진 화살촉을 모아 쓰다가 새 사냥법을 만들었다. 자기 화살이 아니면 쏘지 않는다.",
            Agi, Vit, B(Bonus(Agi, 7), Bonus(Luk, 3), Bonus(Vit, -2)), B(Bonus(Agi, 2)), K(S("SkillQuickShot"), forkArrow), Look("Hair13#E8D8A0", "ElfTunic"));
        T("사냥개의 코", "엘리트·보스에게 주는 피해가 15% 늘고 이동 속도가 5% 오릅니다.", Bonus(StatType.EliteDamage, .15f), Bonus(StatType.MoveSpeed, .05f));
        R("tolga", "톨가", archer, Beast, E, "사냥개", "냄새로 사냥감을 쫓고 화살로 끝냅니다.",
            "수인 사냥꾼 마을에서 가장 코가 좋은 사냥꾼. 큰 짐승일수록 눈이 빛난다. 던전의 괴물들은 어떤 냄새가 나는지 궁금해서 왔다.",
            Str, Mag, B(Bonus(Agi, 5), Bonus(Str, 5), Bonus(Mag, -2)), B(Bonus(Agi, 1), Bonus(Str, 1)), K(S("SkillQuickShot"), S("SkillPinShot"), S("SkillRecoilShot")), Look("Hair8#4A3A2A", "Squaw"));
        T("숲 경비대", "치명타 확률이 5% 오르고 행동이 5% 빨라집니다.", Bonus(StatType.CritChance, .05f), Bonus(StatType.ActionSpeed, .05f));
        R("elwin", "엘윈", archer, Elf, E, "숲 경비대", "숲에 들어온 자를 놓친 적이 없습니다.",
            "엘프 숲 경계를 백 년 동안 지킨 경비대원. 숲이 조용해지자 심심해서 길드에 왔다. 사람 나이를 묻는 버릇이 있다.",
            Agi, Str, B(Bonus(Agi, 6), Bonus(Wil, 4), Bonus(Str, -2)), B(Bonus(Agi, 1), Bonus(Wil, 1)), K(S("SkillQuickShot"), S("SkillAimedShot"), S("SkillAlertShot")), Look("Hair11#3A5A2A", "GuardianTunic"));
        T("폭풍의 눈", "치명타 확률이 10% 오르고, 대상 방어력의 15%를 무시하며, 명중이 5% 오릅니다.",
            Bonus(StatType.CritChance, .1f), Bonus(StatType.ArmorShred, .15f), Bonus(StatType.Accuracy, .05f));
        R("argen", "아르젠", archer, Human, L, "폭풍의 사수", "그가 시위를 당기면 바람이 방향을 바꿉니다.",
            "폭풍 속에서 날아오던 비룡을 화살 한 대로 떨어뜨린 사수. 그날 바람이 그의 화살을 따라 휘었다고 사람들은 말한다. 본인은 운이 좋았을 뿐이라고 한다.",
            Agi, Mag, B(Bonus(Agi, 10), Bonus(Str, 5), Bonus(Luk, 4), Bonus(Wil, 3)), B(Bonus(Agi, 2), Bonus(Luk, 1)), K(S("SkillQuickShot"), S("SkillAimedShot"), galeArrow), Look("Hair4#D0D0D8", "CaptainArmor", "Cape#2A4A7A"));

        // 화염마법사 — 일반 1, 정예 5, 전설 2
        R("pio", "피오", fire, Human, N, null, "불장난을 하다 마법사가 된 견습생입니다.",
            "대장간 아궁이 앞에서 놀다가 손끝에서 불이 튀어나왔다. 마을 사람들은 걱정했고 대장장이는 기뻐했다. 지금은 불을 끄는 법을 배우는 중이다.",
            Mag, Vit, null, null, K(S("SkillFireBolt"), S("SkillEmberArrow")), Look("Hair7#C04020"));
        T("불꽃 춤", "행동이 10% 빨라지고 화염 피해가 10% 오릅니다.", Bonus(StatType.ActionSpeed, .1f), Bonus(StatType.FireFocus, .1f));
        R("igna", "이그나", fire, Human, E, "불꽃 춤꾼", "춤을 추듯 주문을 엮습니다. 쉬지 않고 쏟아 냅니다.",
            "떠돌이 극단에서 불 쇼를 하던 무희. 진짜 불을 다루는 법을 익힌 뒤에는 무대보다 전장이 좋아졌다. 박수 대신 비명을 듣는다며 웃는다.",
            Agi, Vit, B(Bonus(Mag, 5), Bonus(Agi, 5), Bonus(Vit, -2)), B(Bonus(Mag, 1), Bonus(Agi, 1)), K(S("SkillFireBolt"), S("SkillEmberArrow"), S("SkillBlazingArrow")), Look("Hair10#E04830", "FemaleOutfit"));
        T("용광로", "화염 저항이 40% 오르고 방어력이 6 오릅니다.", Bonus(StatType.FireResist, .4f), Bonus(StatType.Armor, 6));
        R("braze", "브라제", fire, Dwarf, E, "용광로지기", "용광로 불을 몸에 담고 다닙니다. 발이 느립니다.",
            "드워프 왕국의 큰 용광로를 사십 년 동안 지켰다. 불꽃의 색만 보고 쇠의 온도를 맞힌다. 화상 자국이 훈장이라고 우긴다.",
            Vit, Agi, B(Bonus(Mag, 5), Bonus(Vit, 5), Bonus(Agi, -2)), B(Bonus(Mag, 1), Bonus(Vit, 1)), K(S("SkillFireBolt"), S("SkillFireWall"), S("SkillFireEnchant")), Look("Hair2#C06030", "FireWarriorArmor"));
        T("홍옥의 저주", "거는 상태이상 레벨이 1 오르고 화염 피해가 15% 오릅니다.", Bonus(StatType.StatusGrade, 1), Bonus(StatType.FireFocus, .15f));
        R("rubia", "루비아", fire, Elf, E, "홍옥의 마녀", "그녀의 불은 쉽게 꺼지지 않습니다.",
            "홍옥 목걸이에 불의 정령을 가두었다는 엘프 마녀. 목걸이가 뜨거워질 때마다 무언가가 불탄다. 숲에서는 그녀를 들이지 않는다.",
            Mag, Str, B(Bonus(Mag, 7), Bonus(Wil, 3), Bonus(Str, -2)), B(Bonus(Mag, 2)), K(S("SkillFireBolt"), S("SkillFlameBurst"), S("SkillFireWall")), Look("Hair1#B01828", "FireWizardRobe"));
        T("불길 사냥꾼", "적을 쓰러뜨리면 MP를 4 되찾고 이동 속도가 5% 오릅니다.", Bonus(StatType.KillMana, 4), Bonus(StatType.MoveSpeed, .05f));
        R("kardin", "카르딘", fire, Beast, E, "불길 사냥꾼", "불로 사냥감을 몰아 끝냅니다.",
            "들불이 번지는 초원에서 사냥하던 수인. 불을 무서워하는 짐승들과 달리 그는 불 속을 걷는다. 그을린 꼬리 끝이 자랑이다.",
            Agi, Wil, B(Bonus(Mag, 5), Bonus(Agi, 3), Bonus(Str, 2), Bonus(Wil, -2)), B(Bonus(Mag, 1), Bonus(Agi, 1)), K(S("SkillFireBolt"), S("SkillEmberArrow"), S("SkillFlameBurst")), Look("Hair8#8A3A1A", "BanditTunic"));
        T("등불", "4칸 안의 동료 HP 재생이 2 오르고 공포 내성이 30% 오릅니다.", Bonus(StatType.RegenAura, 2), Bonus(StatType.FearResist, .3f));
        R("solen", "솔렌", fire, Human, E, "등불지기", "어두운 곳에서 동료의 길을 밝힙니다.",
            "광산 마을의 등불지기. 무너진 갱도에 갇힌 광부들이 그의 불빛을 보고 길을 찾았다. 꺼지지 않는 불을 지키는 것이 일이라고 생각한다.",
            Wil, Agi, B(Bonus(Mag, 5), Bonus(Wil, 5), Bonus(Agi, -2)), B(Bonus(Mag, 1), Bonus(Wil, 1)), K(S("SkillFireBolt"), S("SkillFireEnchant"), S("SkillFireWall")), Look("Hair12#F0C040", "Priest"));
        T("잿빛 현자", "MP를 쓰는 스킬의 효과가 20% 오르고, 화염 피해가 20% 오르며, 마법 내성이 10% 오릅니다.",
            Bonus(StatType.SpellPower, .2f), Bonus(StatType.FireFocus, .2f), Bonus(StatType.MagicResist, .1f));
        R("agnis", "아그니스", fire, Human, L, "잿빛 현자", "도시 하나를 재로 만들었다는 소문이 따라다닙니다.",
            "왕국 마탑의 수석이었던 노마법사. 전쟁에서 도시 하나를 불태운 뒤 탑을 떠났다. 다시는 불을 쓰지 않겠다고 했지만, 던전의 괴물에게만은 예외라고 한다.",
            Mag, Agi, B(Bonus(Mag, 11), Bonus(Wil, 7), Bonus(Vit, 2), Bonus(Luk, 2)), B(Bonus(Mag, 2), Bonus(Wil, 1)),
            K(S("SkillFireBolt"), S("SkillBlazingArrow"), S("SkillFireWall"), S("SkillMeteor")), Look("Hair4#A8A8A8", "FireWizardRobe", "Cape#4A4A4A"));
        T("불사조", "한 층에 한 번 쓰러질 피해를 버티고, 화염 피해가 20% 오르며, 화상 저항이 50% 오릅니다.",
            Bonus(StatType.DeathDefy, 1), Bonus(StatType.FireFocus, .2f), Bonus(StatType.BurnResist, .5f));
        R("vermia", "베르미아", fire, Elf, L, "주홍 불사조", "재 속에서 다시 일어난다는 엘프 마법사입니다.",
            "화산에 몸을 던졌다가 사흘 뒤 걸어 나왔다는 엘프. 그 뒤로 머리카락이 주홍빛으로 타오른다. 죽음을 한 번 넘었으니 두 번째도 어렵지 않다고 말한다.",
            Mag, Vit, B(Bonus(Mag, 10), Bonus(Agi, 5), Bonus(Wil, 5), Bonus(Luk, 2)), B(Bonus(Mag, 2), Bonus(Agi, 1)),
            K(S("SkillEmberArrow"), S("SkillFlameBurst"), S("SkillFireWall"), S("SkillInferno")), Look("Hair13#F05020", "Angel", "Cape#C03018"));

        // 빙결마법사 — 일반 2, 정예 5, 전설 3
        R("nive", "니베", frost, Human, N, null, "눈 덮인 마을에서 얼음 다루는 법을 익혔습니다.",
            "일 년의 절반이 겨울인 북쪽 마을 출신. 손끝으로 물을 얼려 우물을 지키던 아이였다. 남쪽은 너무 덥다고 늘 투덜댄다.",
            Mag, Str, null, null, K(S("SkillFrostShard"), S("SkillFrostTouch")), Look("Hair10#E0E8F0"));
        R("olen", "올렌", frost, Dwarf, N, null, "얼음 동굴에서 일하다 냉기 마법을 배웠습니다.",
            "얼음 동굴에서 얼음을 캐서 팔던 드워프. 얼음이 저절로 쪼개지는 걸 보고 마법을 알았다. 지금도 얼음 장사가 더 벌이가 좋다고 생각한다.",
            Wil, Agi, null, null, K(S("SkillFrostShard"), S("SkillFrostEnchant")), Look("Hair5#7A8A9A"));
        T("빙하의 딸", "냉기 저항이 40% 오르고 MP를 쓰는 스킬의 효과가 10% 오릅니다.", Bonus(StatType.ColdResist, .4f), Bonus(StatType.SpellPower, .1f));
        R("glacia", "글라시아", frost, Elf, E, "빙하의 딸", "빙하 위에서 태어났습니다. 추위를 모릅니다.",
            "만년 빙하 위 엘프 마을의 무녀. 빙하가 녹아내리는 소리를 듣고 그 까닭을 찾아 내려왔다. 따뜻한 차를 처음 마셔 보고 한참 울었다.",
            Mag, Vit, B(Bonus(Mag, 7), Bonus(Wil, 3), Bonus(Vit, -2)), B(Bonus(Mag, 2)), K(S("SkillFrostShard"), S("SkillFrostNova"), S("SkillIceLance")), Look("Hair14#D8F0FF", "ElfTunic"));
        T("북방 병사", "최대 HP가 15 오르고 공격에 냉기가 더해집니다.", Bonus(StatType.MaxHp, 15), Bonus(StatType.ColdAttack, 3));
        R("boris", "보리스", frost, Human, E, "북방 병사", "얼음 마법을 쓰는 군인입니다. 명령에 익숙합니다.",
            "북방 국경 요새의 마법 병사. 눈보라 속 행군을 스무 번 넘게 했다. 제대한 뒤에도 아침마다 혼자 점호를 한다.",
            Vit, Luk, B(Bonus(Mag, 5), Bonus(Vit, 5), Bonus(Luk, -2)), B(Bonus(Mag, 1), Bonus(Vit, 1)), K(S("SkillFrostShard"), S("SkillHailBolt"), S("SkillFrostEnchant")), Look("Hair4#6A5A4A", "MilitiamanArmor"));
        T("동굴 얼음", "방어력이 6 오르고 냉기 저항이 30% 오릅니다.", Bonus(StatType.Armor, 6), Bonus(StatType.ColdResist, .3f));
        R("lint", "린트", frost, Dwarf, E, "얼음 동굴 광부", "얼음 벽을 세워 동료를 지킵니다. 발이 느립니다.",
            "얼음 동굴 깊은 곳에서 길을 잃고 한 달을 버틴 드워프 광부. 그때 얼음과 친해졌다고 한다. 동굴에서 나온 뒤로 햇빛을 싫어한다.",
            Wil, Agi, B(Bonus(Wil, 5), Bonus(Mag, 3), Bonus(Vit, 2), Bonus(Agi, -2)), B(Bonus(Wil, 1), Bonus(Mag, 1)), K(S("SkillFrostShard"), S("SkillFrostPrison"), S("SkillFrostTouch")), Look("Hair3#4A4A5A", "MinerArmour"));
        T("서리꽃", "거는 상태이상 레벨이 1 오르고 최대 MP가 10 오릅니다.", Bonus(StatType.StatusGrade, 1), Bonus(StatType.MaxMp, 10));
        R("seres", "세레스", frost, Elf, E, "서리꽃", "그녀가 지나간 자리엔 서리꽃이 핍니다.",
            "엘프 정원사의 딸. 꽃을 얼려 영원히 지켜 주고 싶어서 냉기 마법을 배웠다. 얼린 꽃잎을 책갈피로 쓴다.",
            Mag, Str, B(Bonus(Mag, 6), Bonus(Luk, 4), Bonus(Str, -2)), B(Bonus(Mag, 2)), K(S("SkillFrostTouch"), S("SkillFrostNova"), S("SkillFrostPrison")), Look("Hair11#B8D8F8", "Princess"));
        T("설원의 여우", "이동 속도가 10% 오르고 치명타 확률이 5% 오릅니다.", Bonus(StatType.MoveSpeed, .1f), Bonus(StatType.CritChance, .05f));
        R("kaya", "카야", frost, Beast, E, "설원의 여우", "눈밭을 소리 없이 달리며 얼음을 던집니다.",
            "설원 여우 부족의 막내. 눈보라 속에서도 길을 잃지 않는다. 얼음 송곳을 던지는 솜씨는 부족에서 제일이다.",
            Agi, Vit, B(Bonus(Mag, 5), Bonus(Agi, 5), Bonus(Vit, -2)), B(Bonus(Mag, 1), Bonus(Agi, 1)), K(S("SkillFrostShard"), S("SkillHailBolt"), S("SkillIceLance")), Look("Hair13#F0F0F0", "DeerCostume"));
        T("겨울 여왕", "MP를 쓰는 스킬의 효과가 20% 오르고, 거는 상태이상 레벨이 1 오르며, 냉기 저항이 40% 오릅니다.",
            Bonus(StatType.SpellPower, .2f), Bonus(StatType.StatusGrade, 1), Bonus(StatType.ColdResist, .4f));
        R("isbel", "이스벨", frost, Elf, L, "겨울 여왕", "그녀가 오면 계절이 겨울로 바뀝니다.",
            "북쪽 끝 얼음 궁전의 주인이었다는 엘프. 궁전이 녹아내린 날 처음으로 남쪽 땅을 밟았다. 다시 지을 궁전 자리를 찾고 있다.",
            Mag, Str, B(Bonus(Mag, 11), Bonus(Wil, 6), Bonus(Luk, 3), Bonus(Vit, 2)), B(Bonus(Mag, 2), Bonus(Wil, 1)),
            K(S("SkillFrostShard"), S("SkillFrostNova"), S("SkillFrostPrison"), S("SkillBlizzard")), Look("Hair14#F0F8FF", "Princess", "Cape#A8C8F0"));
        T("만년설", "방어력이 10 오르고, 마법 내성이 15% 오르며, 부상이 30% 느리게 쌓입니다.",
            Bonus(StatType.Armor, 10), Bonus(StatType.MagicResist, .15f), Bonus(StatType.WoundResist, .3f));
        R("halvar", "할바르", frost, Dwarf, L, "만년설의 노현자", "산꼭대기 만년설처럼 꿈쩍도 하지 않습니다.",
            "드워프 왕국 뒷산 꼭대기에서 백 년을 홀로 산 은자. 눈사태 셋을 주문으로 멈춰 세웠다. 산을 내려온 까닭은 아무에게도 말하지 않는다.",
            Wil, Agi, B(Bonus(Wil, 9), Bonus(Mag, 7), Bonus(Vit, 6), Bonus(Agi, -2)), B(Bonus(Wil, 2), Bonus(Mag, 1)),
            K(S("SkillFrostShard"), S("SkillFrostPrison"), S("SkillFrostEnchant"), S("SkillGlacialCrush")), Look("Hair4#E8E8E8", "MonkRobe", "Cape#5A6A8A"));
        T("얼어붙은 왕관", "치명타 확률이 8% 오르고, 치명타 피해가 30% 오르며, 공격에 냉기가 더해집니다.",
            Bonus(StatType.CritChance, .08f), Bonus(StatType.CritDamage, .3f), Bonus(StatType.ColdAttack, 4));
        R("nordin", "노르딘", frost, Human, L, "얼어붙은 왕관", "왕좌를 버리고 얼음 창을 들었습니다.",
            "얼음에 덮인 북방 왕국의 마지막 왕자. 왕국을 삼킨 저주의 근원이 던전에 있다는 말을 듣고 왕관을 내려놓았다. 왕관은 아직 품에 지니고 있다.",
            Mag, Luk, B(Bonus(Mag, 10), Bonus(Agi, 5), Bonus(Vit, 4), Bonus(Wil, 3)), B(Bonus(Mag, 2), Bonus(Agi, 1)),
            K(S("SkillFrostShard"), S("SkillHailBolt"), S("SkillIceLance"), S("SkillGlacialCrush")), Look("Hair3#2A2A3A", "King", "Cape#E0E8F8"));

        // 저주술사 — 일반 2, 정예 4, 전설 3
        R("mati", "마티", hex, Human, N, null, "할머니에게 저주 몇 가지를 배웠습니다.",
            "마을 변두리 약초꾼 할머니의 손녀. 할머니는 약을 가르쳤는데 손녀는 저주만 잘 배웠다. 본인은 둘 다 사람을 고치는 일이라고 우긴다.",
            Mag, Str, null, null, K(S("SkillHexBrand"), corrosion), Look("Hair12#4A2A3A"));
        R("besh", "베쉬", hex, Beast, N, null, "부족의 저주 노래를 외웁니다.",
            "늪지 부족의 주술 노래를 외우던 수인. 노래 가사의 뜻은 몰라도 효과는 확실하다. 밤마다 혼자 흥얼거린다.",
            Wil, Agi, null, null, K(S("SkillHexBrand"), S("SkillCurseWeakness")), Look("Hair8#3A4A2A"));
        T("저주 인형", "거는 상태이상 레벨이 1 오르고 MP 회복 속도가 20% 빨라집니다.", Bonus(StatType.StatusGrade, 1), Bonus(StatType.ManaRegenRate, .2f));
        R("ophelia", "오필리아", hex, Human, E, "인형술사", "헝겊 인형에 바늘을 꽂으며 웃습니다.",
            "인형 가게 주인의 딸. 손님이 맡긴 인형에서 이상한 힘을 느낀 뒤로 인형을 다른 용도로 쓰기 시작했다. 인형마다 이름이 있다.",
            Mag, Vit, B(Bonus(Mag, 6), Bonus(Luk, 4), Bonus(Vit, -2)), B(Bonus(Mag, 2)), K(S("SkillHexBrand"), S("SkillConfusion"), corrosion), Look("Hair10#2A1A2A", "Maid"));
        T("침묵의 서약", "마법 내성이 15% 오르고 공포 내성이 30% 오릅니다.", Bonus(StatType.MagicResist, .15f), Bonus(StatType.FearResist, .3f));
        R("drea", "드레아", hex, Elf, E, "침묵의 수녀", "말 대신 저주로 대답합니다.",
            "말을 하지 않겠다고 서약한 엘프 수녀. 수도원이 습격당한 날 처음으로 입을 열었고, 그날 습격자들은 모두 목소리를 잃었다. 그 뒤로 다시 입을 닫았다.",
            Wil, Str, B(Bonus(Wil, 6), Bonus(Mag, 4), Bonus(Str, -2)), B(Bonus(Wil, 1), Bonus(Mag, 1)), K(S("SkillHexBrand"), S("SkillSilenceCurse"), S("SkillCurseWeakness")), Look("Hair14#C8C8D8", "ClericRobe"));
        T("녹슨 서약", "근접 공격으로 받은 피해의 10%를 되돌려주고 방어력이 6 오릅니다.", Bonus(StatType.Thorns, .1f), Bonus(StatType.Armor, 6));
        R("morak", "모락", hex, Dwarf, E, "녹슨 서약", "깨진 서약의 저주를 짊어지고 다닙니다. 발이 느립니다.",
            "조상이 깨뜨린 서약 때문에 집안 대대로 저주를 받은 드워프. 저주를 풀 방법을 찾다가 저주를 쓰는 법을 먼저 익혔다. 갑옷이 늘 녹슬어 있다.",
            Vit, Agi, B(Bonus(Mag, 4), Bonus(Vit, 4), Bonus(Wil, 2), Bonus(Agi, -2)), B(Bonus(Vit, 1), Bonus(Mag, 1)), K(S("SkillHexBrand"), S("SkillPetrifyGaze"), corrosion), Look("Hair2#6A4A2A", "HolowKnight"));
        T("늪의 주술", "공격에 독이 더해지고 독 저항이 30% 오릅니다.", Bonus(StatType.ToxicAttack, 3), Bonus(StatType.PoisonResist, .3f));
        R("yana", "야나", hex, Beast, E, "늪지 주술사", "늪의 독과 저주를 함께 다룹니다.",
            "늪지 부족의 대주술사 후계자. 부족을 떠난 까닭은 후계자 자리가 귀찮아서라고 한다. 독초를 씹는 버릇이 있다.",
            Mag, Str, B(Bonus(Mag, 5), Bonus(Agi, 3), Bonus(Wil, 2), Bonus(Str, -2)), B(Bonus(Mag, 1), Bonus(Agi, 1)), K(corrosion, S("SkillTerrorCurse"), S("SkillHexBrand")), Look("Hair11#5A6A3A", "PlagueDoctor"));
        T("밤의 여주인", "MP를 쓰는 스킬의 효과가 20% 오르고, 거는 상태이상 레벨이 1 오르며, 준 피해의 6%를 흡혈합니다.",
            Bonus(StatType.SpellPower, .2f), Bonus(StatType.StatusGrade, 1), Bonus(StatType.LifeSteal, .06f));
        R("lilith", "릴리트", hex, Human, L, "밤의 여주인", "그녀와 눈이 마주친 자는 밤마다 악몽을 꿉니다.",
            "밤에만 나타나는 저택의 주인. 그 저택에 들어간 사람은 모두 무언가를 잃고 나왔다. 던전의 어둠이 저택보다 편하다고 한다.",
            Mag, Vit, B(Bonus(Mag, 11), Bonus(Wil, 5), Bonus(Luk, 4), Bonus(Agi, 2)), B(Bonus(Mag, 2), Bonus(Luk, 1)),
            K(S("SkillHexBrand"), S("SkillTerrorCurse"), S("SkillConfusion"), S("SkillDoomField")), Look("Hair1#2A0A1A", "Dracula", "Cape#5A0A1A"));
        T("봉인된 이름", "공포 내성이 50% 오르고, 마법 내성이 20% 오르며, 최대 MP가 20 오릅니다.",
            Bonus(StatType.FearResist, .5f), Bonus(StatType.MagicResist, .2f), Bonus(StatType.MaxMp, 20));
        R("barnak", "바르나크", hex, Dwarf, L, "봉인된 이름", "진짜 이름을 부르면 무언가가 깨어난다고 합니다.",
            "드워프 왕국 지하 깊은 곳에 봉인되어 있던 저주술사. 봉인이 풀린 날의 일은 기억하지 못한다. 자기 진짜 이름이 무엇인지 찾고 있다.",
            Wil, Agi, B(Bonus(Wil, 9), Bonus(Mag, 8), Bonus(Vit, 5), Bonus(Agi, -2)), B(Bonus(Wil, 2), Bonus(Mag, 1)),
            K(S("SkillCurseWeakness"), S("SkillSilenceCurse"), S("SkillPetrifyGaze"), S("SkillDoomField")), Look("Hair5#3A3A3A", "DarkKnight", "Cape#2A2A2A"));
        T("재앙의 예언", "스킬 재사용 대기가 15% 줄고, 거는 상태이상 레벨이 1 오르며, MP를 쓰는 스킬의 효과가 10% 오릅니다.",
            Bonus(StatType.SkillCooldownReduce, .15f), Bonus(StatType.StatusGrade, 1), Bonus(StatType.SpellPower, .1f));
        R("enoch", "에녹", hex, Elf, L, "재앙의 예언자", "그가 예언한 재앙은 모두 일어났습니다.",
            "엘프 왕국의 멸망을 예언했다가 추방당한 예언자. 예언대로 왕국이 무너지자 사람들은 그가 저주를 걸었다고 믿었다. 그는 부정하지 않았다.",
            Mag, Str, B(Bonus(Mag, 10), Bonus(Wil, 6), Bonus(Luk, 4), Bonus(Vit, 2)), B(Bonus(Mag, 2), Bonus(Wil, 1)),
            K(S("SkillHexBrand"), corrosion, S("SkillSilenceCurse"), S("SkillDoomField")), Look("Hair12#D8D0E8", "Pharaon", "Cape#3A1A4A"));

        // 창기사 — 일반 2, 정예 4, 전설 2
        R("toma", "토마", lancer, Human, N, null, "마을 자경단에서 창을 잡았습니다.",
            "농사짓다 자경단에 끌려가 창을 처음 잡았다. 생각보다 재능이 있었다. 지금도 창으로 건초를 뒤집는 법을 잊지 않았다.",
            Str, Mag, null, null, K(S("SkillSpearLunge")), Look("Hair7#6A4A2A"));
        R("gren", "그렌", lancer, Dwarf, N, null, "짧은 창을 쥐고 방진 맨 뒷줄에 섰습니다.",
            "드워프 방진의 신병. 맨 뒷줄에서 앞사람 어깨 너머로 창을 찌르는 법만 배웠다. 맨 앞줄에 서 보는 것이 소원이다.",
            Vit, Agi, null, null, K(shaftSweep), Look("Hair2#8A5A3A"));
        T("성문 수비", "넉백 저항이 30% 오르고 부상이 20% 느리게 쌓입니다.", Bonus(StatType.KnockbackResist, .3f), Bonus(StatType.WoundResist, .2f));
        R("isabel", "이사벨", lancer, Human, E, "성문 수비대장", "성문을 지키듯 동료 앞을 지킵니다.",
            "왕도 북문을 십 년 동안 지킨 수비대장. 그녀가 지키는 동안 북문은 한 번도 뚫리지 않았다. 은퇴식 날 길드 모집 공고를 보고 다시 창을 들었다.",
            Vit, Mag, B(Bonus(Vit, 5), Bonus(Str, 5), Bonus(Mag, -2)), B(Bonus(Vit, 1), Bonus(Str, 1)), K(S("SkillSpearLunge"), S("SkillSpearWall"), shaftSweep), Look("Hair10#C8A060", "IronKnight"));
        T("투창수", "명중이 8% 오르고 엘리트·보스에게 주는 피해가 10% 늘어납니다.", Bonus(StatType.Accuracy, .08f), Bonus(StatType.EliteDamage, .1f));
        R("garon", "가론", lancer, Beast, E, "투창수", "멀리서 던지고 가까이서 찌릅니다.",
            "초원에서 짐승을 쫓던 수인 투창수. 달리면서 던진 창이 백 걸음 밖의 사슴을 꿰뚫었다. 던진 창은 꼭 직접 주워 온다.",
            Str, Mag, B(Bonus(Str, 5), Bonus(Agi, 5), Bonus(Mag, -2)), B(Bonus(Str, 1), Bonus(Agi, 1)), K(S("SkillSpearLunge"), javelin), Look("Hair8#5A4A3A", "Apache"));
        T("회전 창술", "행동이 8% 빨라지고 3칸 안의 적 하나마다 공격력이 5% 오릅니다 (최대 5명).", Bonus(StatType.ActionSpeed, .08f), Bonus(StatType.CrowdFury, .05f));
        R("felix", "펠릭스", lancer, Elf, E, "회전 창술사", "창을 돌려 둘러싼 적을 쓸어 냅니다.",
            "엘프 궁정에서 의장용 창술을 가르치던 교관. 보여 주기 위한 창술이 실전에서도 통한다는 걸 증명하러 왔다. 창을 돌리며 휘파람을 분다.",
            Agi, Vit, B(Bonus(Agi, 6), Bonus(Str, 4), Bonus(Vit, -2)), B(Bonus(Agi, 2)), K(S("SkillSpearPush"), S("SkillSpearSweep"), S("SkillSpearLunge")), Look("Hair13#E8D090", "TournamentArmor"));
        T("창벽의 장인", "방어력이 8 오르고 근접 공격으로 받은 피해의 10%를 되돌려줍니다.", Bonus(StatType.Armor, 8), Bonus(StatType.Thorns, .1f));
        R("magnus", "마그누스", lancer, Dwarf, E, "창벽의 장인", "자기 창을 직접 벼립니다. 발이 느립니다.",
            "드워프 대장장이 겸 창병. 자기가 벼린 창이 아니면 믿지 않는다. 창날을 갈 때만 말이 많아진다.",
            Str, Agi, B(Bonus(Str, 5), Bonus(Vit, 5), Bonus(Agi, -2)), B(Bonus(Str, 1), Bonus(Vit, 1)), K(S("SkillSpearLunge"), S("SkillSpearWall"), S("SkillLanceCharge")), Look("Hair5#6A3A2A", "HeavyKnightArmor"));
        T("백은의 창", "대상 방어력의 20%를 무시하고, 치명타 확률이 8% 오르며, 넉백 저항이 30% 오릅니다.",
            Bonus(StatType.ArmorShred, .2f), Bonus(StatType.CritChance, .08f), Bonus(StatType.KnockbackResist, .3f));
        R("cecilia", "세실리아", lancer, Human, L, "백은의 창기사", "기사단의 마지막 창기사입니다.",
            "백은 기사단이 해체된 날 단장에게서 창을 물려받았다. 기사단의 이름을 다시 세우는 것이 그녀의 목표다. 갑옷은 매일 밤 직접 닦는다.",
            Str, Mag, B(Bonus(Str, 9), Bonus(Vit, 5), Bonus(Agi, 5), Bonus(Wil, 3)), B(Bonus(Str, 2), Bonus(Vit, 1)),
            K(S("SkillSpearLunge"), S("SkillLanceCharge"), javelin, S("SkillSkyPierce")), Look("Hair10#F0F0E0", "CrossKnight", "Cape#D8D8E8"));
        T("용기병", "이동 속도가 10% 오르고, 치명타 피해가 30% 오르며, 체력이 낮은 적에게 주는 피해가 20% 오릅니다.",
            Bonus(StatType.MoveSpeed, .1f), Bonus(StatType.CritDamage, .3f), Bonus(StatType.ExecuteBonus, .2f));
        R("drakan", "드라칸", lancer, Beast, L, "용기병", "비룡을 타던 시절의 돌격을 땅에서도 해냅니다.",
            "비룡을 타고 하늘을 누비던 용기병. 비룡을 잃은 뒤에도 하늘에서 내리꽂듯 돌격하는 법은 몸이 기억한다. 언젠가 새 비룡을 찾을 생각이다.",
            Agi, Mag, B(Bonus(Str, 8), Bonus(Agi, 7), Bonus(Vit, 4), Bonus(Luk, 3)), B(Bonus(Str, 1), Bonus(Agi, 2)),
            K(S("SkillSpearLunge"), S("SkillLanceCharge"), S("SkillSpearSweep"), S("SkillSkyPierce")), Look("Hair3#8A2A1A", "HornsKnight", "Cape#6A1A1A"));

        // 암살자 — 일반 2, 정예 4, 전설 2
        R("pinch", "핀치", assassin, Human, N, null, "소매치기 출신입니다. 칼보다 손이 빠릅니다.",
            "시장 바닥에서 소매치기로 먹고살았다. 붙잡힌 날 경비대장이 그 손을 아깝게 여겨 길드를 소개했다. 남의 주머니를 보면 아직도 손이 근질거린다.",
            Agi, Vit, null, null, K(S("SkillVitalStab")), Look("Hair9#5A3A2A"));
        R("silk", "실크", assassin, Elf, N, null, "비단처럼 소리 없이 움직입니다.",
            "엘프 귀족가의 하녀였다. 주인의 비밀을 너무 많이 알게 되어 도망쳤다. 발소리를 내지 않는 버릇은 그때 생겼다.",
            Agi, Str, null, null, K(throatCut), Look("Hair14#E8E0F0"));
        T("독술사", "공격에 독이 더해지고 거는 상태이상 레벨이 1 오릅니다.", Bonus(StatType.ToxicAttack, 3), Bonus(StatType.StatusGrade, 1));
        R("veno", "베노", assassin, Human, E, "독술사", "독을 직접 조합합니다. 맛도 직접 봅니다.",
            "약사였다가 독을 더 잘 만든다는 걸 알고 업을 바꿨다. 자기 독에 내성을 기르려고 매일 조금씩 마신다. 얼굴빛이 늘 창백하다.",
            Agi, Vit, B(Bonus(Agi, 6), Bonus(Luk, 4), Bonus(Vit, -2)), B(Bonus(Agi, 2)), K(S("SkillVitalStab"), venomDance), Look("Hair12#3A5A3A", "PlagueDoctor"));
        T("밤 고양이", "어두운 층에서 명중이 10%, 치명타 확률이 15% 오르고, 이동 속도가 10% 오릅니다.", Bonus(StatType.DarkSight, 1), Bonus(StatType.MoveSpeed, .1f));
        R("mir", "미르", assassin, Elf, E, "밤 고양이", "어둠 속에서 더 잘 봅니다. 발소리가 없습니다.",
            "지붕 위를 건너다니던 엘프 도둑. 달 없는 밤에 가장 일이 잘된다. 던전은 늘 달 없는 밤이라 마음에 든다.",
            Agi, Str, B(Bonus(Agi, 7), Bonus(Wil, 3), Bonus(Str, -2)), B(Bonus(Agi, 2)), K(S("SkillVitalStab"), S("SkillShadowStep"), S("SkillFadeOut")), Look("Hair1#1A1A2A", "NinjaTunic"));
        T("이발사의 손", "치명타 확률이 8% 오르고 치명타 피해가 20% 오릅니다.", Bonus(StatType.CritChance, .08f), Bonus(StatType.CritDamage, .2f));
        R("jak", "자크", assassin, Human, E, "목 따는 이발사", "면도칼처럼 정확하게 긋습니다.",
            "뒷골목 이발소 주인. 손님의 목에 칼을 대는 일이 직업이었다. 어느 날부터 손님이 아닌 사람의 목에도 칼을 대기 시작했다.",
            Agi, Mag, B(Bonus(Agi, 5), Bonus(Str, 3), Bonus(Luk, 2), Bonus(Mag, -2)), B(Bonus(Agi, 1), Bonus(Luk, 1)), K(throatCut, S("SkillVitalStab"), S("SkillWeakSpot")), Look("Hair6#2A2A2A", "Executioner"));
        T("사막 전갈", "독 저항이 40% 오르고 체력이 낮은 적에게 주는 피해가 20% 오릅니다.", Bonus(StatType.PoisonResist, .4f), Bonus(StatType.ExecuteBonus, .2f));
        R("runak", "루낙", assassin, Beast, E, "사막 전갈", "모래 속에 숨어 있다가 독침처럼 찌릅니다.",
            "사막 부족의 전사. 모래 폭풍 속에서 숨을 참고 한나절을 기다릴 수 있다. 전갈 독에는 어릴 적부터 익숙하다.",
            Str, Wil, B(Bonus(Agi, 5), Bonus(Str, 5), Bonus(Wil, -2)), B(Bonus(Agi, 1), Bonus(Str, 1)), K(S("SkillVitalStab"), venomDance, S("SkillFlurry")), Look("Hair8#6A5A3A", "Arabian"));
        T("독사의 여왕", "공격에 독이 더해지고, 거는 상태이상 레벨이 1 오르며, 공격이 12% 확률로 두 번 들어갑니다.",
            Bonus(StatType.ToxicAttack, 4), Bonus(StatType.StatusGrade, 1), Bonus(StatType.DoubleHit, .12f));
        R("vipera", "비페라", assassin, Elf, L, "독사의 여왕", "그녀의 칼에 스친 자는 사흘을 넘기지 못합니다.",
            "암살자 길드 '독사'의 주인. 길드원들이 모두 그녀의 독으로 쓰러진 날 길드는 사라졌다. 이제는 혼자 일한다.",
            Agi, Vit, B(Bonus(Agi, 10), Bonus(Luk, 5), Bonus(Wil, 4), Bonus(Str, 3)), B(Bonus(Agi, 2), Bonus(Luk, 1)),
            K(S("SkillVitalStab"), venomDance, S("SkillShadowStep"), S("SkillShadowExecution")), Look("Hair11#2A4A2A", "ShinobuTunic", "Cape#1A3A1A"));
        T("이름 없는 칼", "치명타 확률이 12% 오르고, 대상 방어력의 20%를 무시하며, 적을 쓰러뜨리면 스태미나 15%를 회복합니다.",
            Bonus(StatType.CritChance, .12f), Bonus(StatType.ArmorShred, .2f), Bonus(StatType.KillStamina, .15f));
        R("zero", "제로", assassin, Human, L, "이름 없는 칼", "이름도 얼굴도 없습니다. 칼만 남습니다.",
            "어느 나라의 기록에도 남아 있지 않은 암살자. 의뢰인조차 그의 얼굴을 본 적이 없다. 길드 명부에는 그가 직접 쓴 숫자 하나만 적혀 있다.",
            Agi, Mag, B(Bonus(Agi, 9), Bonus(Str, 6), Bonus(Luk, 4), Bonus(Vit, 3)), B(Bonus(Agi, 2), Bonus(Str, 1)),
            K(throatCut, S("SkillShadowStep"), S("SkillWeakSpot"), S("SkillShadowExecution")), Look("Hair9#0A0A0A", "ThiefTunic", "Cape#0A0A0A"));

        // 사령술사 — 일반 2, 정예 4, 전설 2
        R("gray", "그레이", necro, Human, N, null, "무덤을 파다 뼈를 움직이는 법을 알았습니다.",
            "공동묘지 인부. 오래된 무덤을 옮기다가 뼈 하나가 그의 손을 잡았다. 그 뒤로 뼈들이 그를 따른다. 본인은 이 일이 썩 내키지 않는다.",
            Mag, Agi, null, null, K(S("SkillBoneArrow")), Look("Hair4#7A7A7A"));
        R("otil", "오틸", necro, Dwarf, N, null, "조상의 뼈와 이야기합니다.",
            "드워프 납골당의 견습 관리인. 조상의 뼈가 가끔 말을 건다고 한다. 들은 이야기를 수첩에 꼬박꼬박 적어 둔다.",
            Wil, Agi, null, null, K(S("SkillBoneArrow")), Look("Hair5#4A3A2A"));
        T("달빛 영매", "MP를 쓰는 스킬의 효과가 10% 오르고, 어두운 층에서 명중이 10%, 치명타 확률이 15% 오릅니다.", Bonus(StatType.SpellPower, .1f), Bonus(StatType.DarkSight, 1));
        R("selene", "셀레네", necro, Elf, E, "달빛 영매", "달빛 아래서 망자의 목소리를 듣습니다.",
            "엘프 무덤가에서 망자의 말을 전하던 영매. 망자들이 한목소리로 던전 이야기를 하는 걸 듣고 길을 나섰다. 달이 뜨면 말수가 많아진다.",
            Mag, Str, B(Bonus(Mag, 7), Bonus(Wil, 3), Bonus(Str, -2)), B(Bonus(Mag, 2)), K(S("SkillBoneArrow"), S("SkillSummonSkeletonArcher"), S("SkillLifeDrain")), Look("Hair14#D0D8F0", "DeathRobe"));
        T("도굴꾼", "장비 드롭 확률이 20% 오르고 이동 속도가 5% 오릅니다.", Bonus(StatType.LootFind, .2f), Bonus(StatType.MoveSpeed, .05f));
        R("bogdan", "보그단", necro, Human, E, "시체 도굴꾼", "무덤에서 보물과 일꾼을 함께 캐냅니다.",
            "도굴꾼으로 살다가 무덤 주인을 일으켜 세우는 법을 익혔다. 덕분에 짐꾼을 따로 고용할 필요가 없어졌다. 망자에게도 삯은 꼬박꼬박 치른다고 한다.",
            Luk, Wil, B(Bonus(Mag, 5), Bonus(Luk, 5), Bonus(Wil, -2)), B(Bonus(Mag, 1), Bonus(Luk, 1)), K(S("SkillBoneArrow"), S("SkillSummonSkeletonWarrior")), Look("Hair7#4A3A2A", "PirateRobe"));
        T("뼈 주술", "최대 HP가 15 오르고 준 피해의 5%를 흡혈합니다.", Bonus(StatType.MaxHp, 15), Bonus(StatType.LifeSteal, .05f));
        R("mara", "마라", necro, Beast, E, "뼈 주술사", "짐승 뼈로 주술을 겁니다.",
            "수인 부족의 뼈 주술사. 사냥한 짐승의 뼈로 점을 치고 망자를 부른다. 뼈 목걸이가 걸을 때마다 달그락거린다.",
            Vit, Agi, B(Bonus(Mag, 5), Bonus(Vit, 5), Bonus(Agi, -2)), B(Bonus(Mag, 1), Bonus(Vit, 1)), K(S("SkillBoneArrow"), S("SkillLifeDrain"), S("SkillSoulHarvest")), Look("Hair8#2A1A1A", "Chief"));
        T("납골당 기록관", "방어력이 6 오르고 공포 내성이 40% 오릅니다.", Bonus(StatType.Armor, 6), Bonus(StatType.FearResist, .4f));
        R("hebel", "헤벨", necro, Dwarf, E, "납골당 기록관", "망자의 이름을 모두 외웁니다. 발이 느립니다.",
            "드워프 왕국 납골당의 기록관. 그곳에 잠든 망자 삼만 명의 이름을 외운다. 이름을 불러 주면 망자가 일어난다고 한다.",
            Wil, Agi, B(Bonus(Wil, 6), Bonus(Mag, 4), Bonus(Agi, -2)), B(Bonus(Wil, 1), Bonus(Mag, 1)), K(S("SkillBoneArrow"), S("SkillBoneArmor"), S("SkillSummonSkeletonWarrior")), Look("Hair4#9A8A7A", "MonkRobe"));
        T("영혼 수확자", "MP를 쓰는 스킬의 효과가 20% 오르고, 적을 쓰러뜨리면 MP를 6 되찾으며, 준 피해의 6%를 흡혈합니다.",
            Bonus(StatType.SpellPower, .2f), Bonus(StatType.KillMana, 6), Bonus(StatType.LifeSteal, .06f));
        R("azrael", "아즈라엘", necro, Human, L, "영혼 수확자", "그가 낫을 들면 영혼이 줄을 섭니다.",
            "전쟁터마다 나타나 쓰러진 자들의 영혼을 거두어 간다는 사령술사. 그가 다녀간 전장에는 시체가 남지 않는다. 던전에는 거둘 영혼이 아직 많다고 한다.",
            Mag, Agi, B(Bonus(Mag, 11), Bonus(Wil, 6), Bonus(Vit, 3), Bonus(Luk, 2)), B(Bonus(Mag, 2), Bonus(Wil, 1)),
            K(S("SkillBoneArrow"), S("SkillSoulHarvest"), S("SkillLifeDrain"), S("SkillDeathWail")), Look("Hair1#E0E0E0", "NecromancerRobe", "Cape#101010"));
        T("검은 정원", "4칸 안의 동료 HP 재생이 3 오르고, MP를 쓰는 스킬의 효과가 15% 오르며, 동료에게 거는 강화의 지속 시간이 30% 늘어납니다.",
            Bonus(StatType.RegenAura, 3), Bonus(StatType.SpellPower, .15f), Bonus(StatType.BuffDuration, .3f));
        R("belladonna", "벨라도나", necro, Elf, L, "검은 정원의 여주인", "망자들이 가꾸는 정원의 주인입니다.",
            "검은 꽃만 피는 정원의 주인. 정원사는 모두 그녀가 일으킨 망자들이다. 꽃이 시들지 않도록 던전의 영혼을 거름으로 쓰려 한다.",
            Mag, Str, B(Bonus(Mag, 10), Bonus(Wil, 7), Bonus(Luk, 3), Bonus(Vit, 2)), B(Bonus(Mag, 2), Bonus(Wil, 1)),
            K(S("SkillBoneArrow"), S("SkillSummonSkeletonArcher"), S("SkillBoneArmor"), S("SkillSkeletonLegion")), Look("Hair11#1A0A1A", "DarkNecromant", "Cape#2A0A2A"));

        // placeholder icons for the traits (hand-drawn ones are never touched), one look a job and grade
        var icons = new List<(string key, IconArt.Glyph glyph, string hex, IconArt.Bg back, IconArt.Frame frame, IconArt.Badge badge)>();
        foreach (var (id, job, rarity) in traitIcons)
        {
            int h = 7; foreach (char c in id) h = h * 31 + c; h &= int.MaxValue;
            string accent = ColorUtility.ToHtmlStringRGB(Color.HSVToRGB(h % 360 / 360f, .45f + h % 7 * .05f, .95f));
            icons.Add(("passive:sig_" + id, TraitGlyph(job), accent,rarity == L ? IconArt.Bg.Halo : IconArt.Bg.Radial,
                rarity == L ? IconArt.Frame.Rivet : IconArt.Frame.Double, IconArt.Badge.Star));
        }
        MakePlaceholderIcons(icons.ToArray());
        foreach (var (id, _, _) in traitIcons)
        {
            var trait = Load<SoulPassiveSkillData>("PassiveSig_" + id);
            trait.Icon = IconSprite("passive:sig_" + id); EditorUtility.SetDirty(trait);
        }

        // ── where they are found: the training ground, the books, the guild ──
        foreach (var skill in made) if (!TrainingActives.Contains(skill)) TrainingActives.Add(skill);
        foreach (var dungeon in All<SoulDungeonData>())
        {
            var books = new List<SoulActiveSkillData>(dungeon.SkillBooks ?? Array.Empty<SoulActiveSkillData>());
            books.RemoveAll(s => s == null);
            foreach (var skill in made) if (!books.Contains(skill)) books.Add(skill);
            dungeon.SkillBooks = books.ToArray(); EditorUtility.SetDirty(dungeon);
        }
        foreach (var village in All<SoulVillageData>())
        {
            var recruits = new List<SoulRecruitData>(village.Recruits);
            foreach (var recruit in roster) if (!recruits.Contains(recruit)) recruits.Add(recruit);
            village.Recruits = recruits.ToArray();
            var pool = new List<SoulActiveSkillData>(village.TrainingActives);
            pool.RemoveAll(s => s == null);
            foreach (var skill in made) if (!pool.Contains(skill)) pool.Add(skill);
            village.TrainingActives = pool.ToArray();
            village.AllSkills = All<SoulActiveSkillData>(); village.AllPassives = All<SoulPassiveSkillData>();
            EditorUtility.SetDirty(village);
        }
        ApplyCastTweens();
        AssetDatabase.SaveAssets();
        Debug.Log($"Roster expansion applied: {made.Count} skills, {roster.Count} recruits.");
    }

    static SoulStatBonus[] pendingBonuses;

    static IconArt.Glyph TraitGlyph(string job)
    {
        switch (job)
        {
            case "마법사": return IconArt.Glyph.Star;
            case "소환사": return IconArt.Glyph.Aura;
            case "궁수": return IconArt.Glyph.Bow;
            case "화염마법사": return IconArt.Glyph.Flame;
            case "빙결마법사": return IconArt.Glyph.Drop;
            case "저주술사": return IconArt.Glyph.Eye;
            case "창기사": return IconArt.Glyph.Arrows;
            case "암살자": return IconArt.Glyph.Skull;
            case "사령술사": return IconArt.Glyph.Hourglass;
        }
        return IconArt.Glyph.Star;
    }

    static readonly (string key, IconArt.Glyph glyph, string hex, IconArt.Bg back, IconArt.Frame frame, IconArt.Badge badge)[] ExpansionSkillIcons =
    {
        ("skill:sword_wave", IconArt.Glyph.Sword, "A0E0F0", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.None),
        ("skill:gale_cut", IconArt.Glyph.Sword, "C0F0C0", IconArt.Bg.Split, IconArt.Frame.Double, IconArt.Badge.Bolt),
        ("skill:counter_stance", IconArt.Glyph.Shield, "E0C080", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.Up),
        ("skill:blade_storm", IconArt.Glyph.Spiral, "D0E0F0", IconArt.Bg.Halo, IconArt.Frame.Rivet, IconArt.Badge.Bolt),
        ("skill:spirit_gust", IconArt.Glyph.Spiral, "A0F0D0", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.None),
        ("skill:spirit_aegis", IconArt.Glyph.Shield, "A0F0D0", IconArt.Bg.Radial, IconArt.Frame.Double, IconArt.Badge.Plus),
        ("skill:earth_grasp", IconArt.Glyph.Fist, "C0A070", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.Down),
        ("skill:spirit_king_storm", IconArt.Glyph.Aura, "80F0C0", IconArt.Bg.Halo, IconArt.Frame.Rivet, IconArt.Badge.Bolt),
        ("skill:fire_arrow", IconArt.Glyph.Flame, "F09040", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.None),
        ("skill:fork_arrow", IconArt.Glyph.Arrows, "C0D0F0", IconArt.Bg.Split, IconArt.Frame.Double, IconArt.Badge.Plus),
        ("skill:gale_arrow", IconArt.Glyph.Bow, "A0F0E0", IconArt.Bg.Halo, IconArt.Frame.Rivet, IconArt.Badge.Bolt),
        ("skill:savage_bite", IconArt.Glyph.Drop, "D06040", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.Minus),
        ("skill:indomitable", IconArt.Glyph.Heart, "F0A040", IconArt.Bg.Radial, IconArt.Frame.Double, IconArt.Badge.Up),
        ("skill:earth_shatter", IconArt.Glyph.Fist, "B08050", IconArt.Bg.Halo, IconArt.Frame.Rivet, IconArt.Badge.Bolt),
        ("skill:net_throw", IconArt.Glyph.Chain, "C0B090", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.Down),
        ("skill:flash_bomb", IconArt.Glyph.Star, "FFF0A0", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.Bolt),
        ("skill:ambush_shot", IconArt.Glyph.Eye, "E07060", IconArt.Bg.Halo, IconArt.Frame.Rivet, IconArt.Badge.None),
        ("skill:shoulder_bash", IconArt.Glyph.Shield, "B0B0C0", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.Bolt),
        ("skill:drag_in", IconArt.Glyph.Chain, "A0A8C0", IconArt.Bg.Radial, IconArt.Frame.Double, IconArt.Badge.Down),
        ("skill:earth_splitter", IconArt.Glyph.Anvil, "C09060", IconArt.Bg.Halo, IconArt.Frame.Rivet, IconArt.Badge.Bolt),
        ("skill:shaft_sweep", IconArt.Glyph.Boot, "C0B080", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.Down),
        ("skill:javelin", IconArt.Glyph.Arrows, "E0E0C0", IconArt.Bg.Split, IconArt.Frame.Double, IconArt.Badge.None),
        ("skill:throat_cut", IconArt.Glyph.Sword, "C04050", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.Minus),
        ("skill:venom_dance", IconArt.Glyph.Spiral, "80D060", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.None),
        ("skill:corrosion_curse", IconArt.Glyph.Drop, "90C050", IconArt.Bg.Radial, IconArt.Frame.Double, IconArt.Badge.Minus),
    };

    [MenuItem(ProjectKMenu.SoulDev + "용병·스킬 확충 검증")]
    public static void ValidateRosterExpansion()
    {
        T Load<T>(string file) where T : UnityEngine.Object => AssetDatabase.LoadAssetAtPath<T>(DataPath + "/" + file + ".asset");
        var village = Load<SoulVillageData>("Village");
        var rules = village.StatRules;
        var jobs = new List<SoulMercenaryData>(village.HireTemplates); jobs.AddRange(village.PriestTemplates);
        foreach (var template in jobs)
        {
            string job = template.Job;
            int Count(SoulStyleRarity rarity) => Array.FindAll(village.Recruits, r => r.Job == job && r.Rarity == rarity && !r.Founder).Length;
            Require(Count(SoulStyleRarity.Normal) >= 3 && Count(SoulStyleRarity.Special) >= 6 && Count(SoulStyleRarity.Rare) >= 3,
                $"{job}: 일반 {Count(SoulStyleRarity.Normal)} · 정예 {Count(SoulStyleRarity.Special)} · 전설 {Count(SoulStyleRarity.Rare)} (at least 3 · 6 · 3)");
            var own = Array.FindAll(village.AllSkills, s => s != null && s.OriginJob == job);
            int only = Array.FindAll(own, s => s.JobOnly).Length;
            Require(own.Length >= 8 && only >= 5, $"{job}: {own.Length} skills of its own, {only} 직업 전용 (at least 8 and 5)");
        }
        foreach (var recruit in village.Recruits)
            Require(Array.TrueForAll(recruit.Actives, s => s != null && (!s.JobOnly || s.RequiredJob == recruit.Job)), recruit.DisplayName + " only knows what its job may");

        var hero = new Dictionary<string, SoulMercenary>();
        foreach (var (key, _, _, _, _, _) in ExpansionSkillIcons)
        {
            string id = key.Substring("skill:".Length);
            var skill = Array.Find(village.AllSkills, s => s != null && s.SoulId == id);
            Require(skill != null && skill.Icon != null && skill.HasEffect() && SoulSkillFx.Signature(skill).HasValue, id + ": a skill with an icon, an effect and its own impact");
            Require(Array.IndexOf(village.TrainingActives, skill) >= 0 && Array.IndexOf(village.Dungeon.SkillBooks, skill) >= 0, id + " is taught and found in books");
            Require(skill.Grade == 1 ? !skill.JobOnly : skill.RequiredJob == skill.OriginJob, id + " access rules");
            var template = jobs.Find(t => t.Job == skill.OriginJob);
            if (!hero.TryGetValue(skill.OriginJob, out var one)) hero[skill.OriginJob] = one = SoulDungeonSession.RecruitOne(template, rules);
            Require(one.SkillBlock(skill) == null, $"{skill.OriginJob} can use {skill.SkillName} with its starting weapon and talent");
        }

        // 끌어들이기 drags the foes to the guardian; 질풍참 carries the swordsman through
        var arenas = new List<SoulDungeonData>();
        SoulDungeonSession Arena(string job, params Vector2Int[] foes)
        {
            var data = ScriptableObject.CreateInstance<SoulDungeonData>(); arenas.Add(data);
            var rows = new string[14];
            for (int y = 0; y < rows.Length; y++) rows[y] = y == 0 || y == 13 ? "####################" : "#..................#";
            data.MapRows = string.Join("\n", rows); data.PartyStart = new Vector2Int(4, 7); data.Exit = new Vector2Int(18, 12); data.BossGatesExit = false;
            var mob = Load<SoulMonsterData>("MonsterGoblinWarrior");
            data.Monsters = Array.ConvertAll(foes, cell => new SoulMonsterSpawn { Monster = mob, Cell = cell });
            var arena = new SoulDungeonSession(data, rules, new[] { jobs.Find(t => t.Job == job) }, 31) { AutoExplore = false };
            foreach (var foe in arena.Monsters)
            {
                foe.Stats.Combat.Add(StatType.MaxHp, 10000 - foe.Stats.Total(StatType.MaxHp), "expansion_test");
                foe.Stats.Combat.Add(StatType.HpRegen, -foe.Stats.Total(StatType.HpRegen), "expansion_test");
                foe.Hp = 10000; foe.Statuses.Add(new SoulStatusState { Kind = SoulStatus.Stun, Remaining = 999 });
            }
            arena.Mercenaries[0].Position = arena.Map.Center(new Vector2Int(4, 7));
            return arena;
        }
        void Cast(SoulDungeonSession arena, string file, SoulCombatant target)
        {
            var caster = arena.Mercenaries[0]; caster.Stamina = 1000; caster.Mp = 1000; caster.Cooldown = 0;
            arena.CastSkill(caster, target, Load<SoulActiveSkillData>(file), out bool cast);
            Require(cast, file + " starts");
            for (int i = 0; i < 60; i++) arena.Tick(.05f);
        }
        var pull = Arena("수호자", new Vector2Int(7, 7));
        float before = Vector2.Distance(pull.Monsters[0].Position, pull.Mercenaries[0].Position);
        Cast(pull, "SkillDragIn", pull.Monsters[0]);
        Require(Vector2.Distance(pull.Monsters[0].Position, pull.Mercenaries[0].Position) < before - .5f, "끌어들이기 drags the foe closer");
        var dash = Arena("검사", new Vector2Int(6, 7), new Vector2Int(8, 7));
        float start = dash.Mercenaries[0].Position.x;
        Cast(dash, "SkillGaleCut", dash.Monsters[0]);
        Require(dash.Mercenaries[0].Position.x > start + .5f && dash.Monsters[0].Hp < 10000, "질풍참 dashes forward and cuts");
        foreach (var data in arenas) UnityEngine.Object.DestroyImmediate(data);
        Debug.Log("Roster expansion checks passed.");
    }
}
