using System;
using System.Collections.Generic;
using SoulMercenaries;
using UnityEditor;
using UnityEngine;

// 2026-12-04 필살기 · 직업 스킬 보충 · 직업/공통 패시브 (Docs/Ultimates_KO.md):
//   필살기 — every job one ultimate (SoulActiveSkillData.Ultimate), learned only by a level-up pick from Lv.21; never in books.
//   직업 전용 (필살기 포함) — ★1–2 at least 7, ★3–4 at least 8, ★5 at least 9. 용기사's new skills do not leap (it has three leaps).
//   패시브 — job passives (RequiredJob) and common passives anyone may draw at a level-up (TrainingPassives).
public static partial class SoulMercenariesContentCreator
{
    [MenuItem(ProjectKMenu.SoulDev + "필살기·직업 스킬·패시브 보충 적용")]
    public static void ApplyUltimates()
    {
        T Load<T>(string file) where T : UnityEngine.Object => AssetDatabase.LoadAssetAtPath<T>(DataPath + "/" + file + ".asset");
        MakePlaceholderIcons(UltimateIcons);

        SoulResourceCost[] Mana(float amount) => new[] { new SoulResourceCost { Resource = SoulResource.Mana, Amount = amount } };
        SoulResourceCost[] Stamina(float amount) => new[] { new SoulResourceCost { Resource = SoulResource.Stamina, Amount = amount } };
        SoulBuffEffect Buff(StatType stat, SoulValue amount) => new SoulBuffEffect { Stat = stat, Amount = amount };
        SoulStatusApply St(SoulStatus kind, float chance, float duration, SoulValue dps = null, int grade = 1)
        { var s = Status(kind, Value(chance), Value(duration), dps); s.Grade = grade; return s; }
        const StatType Str = StatType.Strength, Vit = StatType.Vitality, Agi = StatType.Agility, Mag = StatType.Magic, Wil = StatType.Will;
        const SoulDamageSchool Phys = SoulDamageSchool.Physical, Magic = SoulDamageSchool.Magic;
        const SoulTrigger InRange = SoulTrigger.InRange, Cast = SoulTrigger.Cast, Support = SoulTrigger.AllySupport, Hurt = SoulTrigger.AllyHurt;

        var made = new List<SoulActiveSkillData>();
        var blank = ScriptableObject.CreateInstance<SoulActiveSkillData>(); blank.Damage = Value(1);
        // `like`: a skill of the job whose talent and weapon it takes (the job can already use it from the start).
        SoulActiveSkillData Skill(string file, string id, string name, string job, string like, bool ultimate, int grade, SoulTrigger trigger,
            SoulDamageSchool school, SoulDamageKind kind, string description, Action<SoulActiveSkillData> set)
        {
            var model = Load<SoulActiveSkillData>(like);
            if (model == null) throw new Exception(like + " is missing (the model of " + file + ")");
            var skill = Asset(file, (SoulActiveSkillData s) =>
            {
                EditorUtility.CopySerialized(blank, s); s.name = file; s.Damage = Value();
                s.SoulId = id; s.SkillName = name; s.Description = description;
                s.OriginJob = job; s.RequiredJob = job; s.Grade = ultimate ? 3 : grade; s.BookTier = ultimate ? 3 : Mathf.Min(3, grade); s.Ultimate = ultimate;
                s.RequiredTalent = model.RequiredTalent; s.TalentTier = 1; s.Weapons = (string[])(model.Weapons ?? Array.Empty<string>()).Clone();
                s.Trigger = trigger; s.DamageSchool = school; s.DamageKind = kind; s.SharedJobs = Array.Empty<string>();
                s.Icon = IconSprite("skill:" + id);
                set(s);
            });
            Present(skill);
            if (ultimate && skill.StartFx == SoulStartFx.Flash) skill.StartFx = SoulStartFx.Charge; // an ultimate gathers itself first
            EditorUtility.SetDirty(skill);
            made.Add(skill);
            return skill;
        }
        SoulActiveSkillData Ult(string file, string id, string name, string job, string like, SoulTrigger trigger, SoulDamageSchool school, SoulDamageKind kind,
            string description, Action<SoulActiveSkillData> set) => Skill(file, id, name, job, like, true, 3, trigger, school, kind, description, set);
        SoulActiveSkillData Own(string file, string id, string name, string job, string like, int grade, SoulTrigger trigger, SoulDamageSchool school, SoulDamageKind kind,
            string description, Action<SoulActiveSkillData> set) => Skill(file, id, name, job, like, false, grade, trigger, school, kind, description, set);

        // ── 검사 ★1 ──
        Ult("SkillUltSwordCleave", "ult_sword_cleave", "일도양단", "검사", "SkillIssen", InRange, Phys, SoulDamageKind.Slash,
            "숨을 멈추고 앞으로 내달리며 길게 벱니다. 일직선 위의 적을 모두 가르고 넘어뜨리며 깊은 상처를 남깁니다.", s =>
            {
                s.Line = true; s.Width = .9f; s.Range = 6; s.Advance = 4.5f; s.CastTime = 1.1f; s.Cooldown = 45; s.Costs = Stamina(30); s.KnockDown = .5f;
                s.Damage = Value(40, Term(Str, 3f), Term(Agi, 1f)); s.Status = St(SoulStatus.Bleed, .8f, 5, Value(3, Term(Str, .25f)), 2);
            });
        // ── 수호자 ★1 ──
        Ult("SkillUltIronFortress", "ult_iron_fortress", "철옹성", "수호자", "SkillIronWall", InRange, Phys, SoulDamageKind.Impact,
            "방패로 땅을 내리찍어 주변의 적을 모두 끌어당기고 기절시킵니다. 한동안 방어력이 크게 오르고 적의 시선을 한 몸에 받습니다.", s =>
            {
                s.Burst = true; s.Range = 2.5f; s.Radius = Value(4.5f); s.Pull = 2.5f; s.CastTime = .9f; s.Cooldown = 50; s.Costs = Stamina(24); s.Duration = Value(10);
                s.Damage = Value(10, Term(Vit, 1f)); s.Status = St(SoulStatus.Stun, .8f, 1.8f);
                s.SelfBuffs = new[] { Buff(StatType.Threat, Value(1.5f)), Buff(StatType.Armor, Value(20, Term(Vit, .8f))), Buff(StatType.PhysicalResist, Value(.15f)) };
            });
        Own("SkillGuardReflect", "guard_reflect", "반격의 방패", "수호자", "SkillIronWall", 2, InRange, Phys, SoulDamageKind.Impact,
            "방패를 세워 받아칩니다. 한동안 근접 공격으로 받은 피해의 일부를 되돌려주고, 마법 피해의 일부를 시전자에게 튕겨 냅니다.", s =>
            {
                s.Range = 3; s.CastTime = .4f; s.Cooldown = 18; s.Costs = Stamina(10); s.Duration = Value(6);
                s.SelfBuffs = new[] { Buff(StatType.Thorns, Value(.35f)), Buff(StatType.SpellReflect, Value(.3f)) };
            });
        // ── 궁수 ★1 ──
        Ult("SkillUltSirius", "ult_sirius", "천랑성", "궁수", "SkillAimedShot", InRange, Phys, SoulDamageKind.Pierce,
            "하늘의 별빛을 실은 화살을 부채꼴로 퍼붓습니다. 앞쪽 넓은 범위의 적을 모두 꿰뚫어 밀쳐 내고, 맞은 적은 땅에 꿰여 잠시 움직이지 못하며 깊은 상처를 입습니다.", s =>
            {
                // a fan volley (the archer had a chain, a line and a rain already, no fan): all pinned and bleeding
                s.Line = true; s.Width = 2.2f; s.Range = 8; s.CastTime = 1.2f; s.Cooldown = 42; s.Costs = Stamina(28); s.Knockback = .8f;
                s.Damage = Value(36, Term(Agi, 3f)); s.Status = St(SoulStatus.Stun, .6f, 1.5f);
                s.Extra = St(SoulStatus.Bleed, .8f, 5, Value(3, Term(Agi, .25f)), 2);
            });
        Own("SkillFrostArrow", "frost_arrow", "서리 화살", "궁수", "SkillAimedShot", 2, InRange, Phys, SoulDamageKind.Cold,
            "서리를 머금은 화살을 쏩니다. 맞은 적을 느리게 하고 가끔 얼립니다.", s =>
            {
                s.Range = 6; s.CastTime = .6f; s.Cooldown = 12; s.Costs = Stamina(10);
                s.Damage = Value(10, Term(Agi, 1.2f)); s.Status = St(SoulStatus.Chill, .6f, 3); s.Extra = St(SoulStatus.Freeze, .2f, 1.5f);
            });
        // ── 성직자 ★1 (already past seven) ──
        Ult("SkillUltArchangel", "ult_archangel", "대천사의 날개", "성직자", "SkillPrayer", Support, Magic, SoulDamageKind.Arcane,
            "대천사의 날개를 펼쳐 주변 동료 모두에게 큰 보호막을 씌웁니다. 한동안 HP가 빠르게 차오르고 공포에 잘 걸리지 않습니다.", s =>
            {
                s.Radius = Value(6); s.CastTime = 1.6f; s.Cooldown = 60; s.Costs = Mana(50); s.Duration = Value(12);
                s.Barrier = Value(24, Term(Wil, 2f));
                s.SelfBuffs = new[] { Buff(StatType.HpRegen, Value(4, Term(Wil, .2f))), Buff(StatType.FearResist, Value(.5f)) };
            });
        // ── 투사 ★2 ──
        Ult("SkillUltSkyfallFist", "ult_skyfall_fist", "천붕권", "투사", "SkillEarthShatter", InRange, Phys, SoulDamageKind.Impact,
            "온 힘을 실은 주먹으로 땅을 내리쳐 주변을 무너뜨립니다. 주변의 적을 넘어뜨리고, 한동안 손이 빨라지며 준 피해의 일부를 HP로 되찾습니다.", s =>
            {
                s.Burst = true; s.Range = 2; s.Radius = Value(3.5f); s.CastTime = .9f; s.Cooldown = 45; s.Costs = Stamina(30); s.Duration = Value(10);
                s.KnockDown = .8f; s.Knockback = 1; s.Damage = Value(36, Term(Str, 2.8f));
                s.SelfBuffs = new[] { Buff(StatType.ActionSpeed, Value(.25f)), Buff(StatType.LifeSteal, Value(.1f)) };
            });
        Own("SkillBrawlThrow", "brawl_throw", "메치기", "투사", "SkillEarthShatter", 2, InRange, Phys, SoulDamageKind.Impact,
            "적을 붙잡아 내던집니다. 멀리 날아간 적은 넘어지고 잠시 기절하기도 합니다.", s =>
            {
                s.Range = 1.8f; s.CastTime = .6f; s.Cooldown = 14; s.Costs = Stamina(12); s.Knockback = 2.4f; s.KnockDown = .6f;
                s.Damage = Value(12, Term(Str, 1.3f)); s.Status = St(SoulStatus.Stun, .4f, 1);
            });
        // ── 마법사 ★2 ──
        Ult("SkillUltArcaneTide", "ult_arcane_tide", "비전 해일", "마법사", "SkillChainLightning", InRange, Magic, SoulDamageKind.Arcane,
            "거대한 마력의 물결을 일으켜 앞쪽을 휩쓸어 버립니다. 맞은 적은 멀리 밀려나고 한동안 주문을 쓰지 못하기도 합니다.", s =>
            {
                s.Line = true; s.Width = 2.4f; s.Range = 8; s.CastTime = 1.8f; s.Cooldown = 45; s.Costs = Mana(60); s.Knockback = 1.5f;
                s.Damage = Value(34, Term(Mag, 3f)); s.Status = St(SoulStatus.Silence, .5f, 3);
            });
        Own("SkillArcaneBlink", "arcane_blink", "비전 섬광", "마법사", "SkillChainLightning", 2, InRange, Magic, SoulDamageKind.Arcane,
            "주변을 섬광으로 터뜨려 적을 밀쳐 내고, 그 틈에 뒤로 순간 이동합니다.", s =>
            {
                s.Burst = true; s.Range = 2; s.Radius = Value(2.2f); s.CastTime = .3f; s.Cooldown = 14; s.Costs = Mana(14); s.Knockback = 1.2f; s.Retreat = 3;
                s.Damage = Value(6, Term(Mag, .8f));
            });
        // ── 길잡이 ★2 ──
        Ult("SkillUltHuntBegins", "ult_hunt_begins", "사냥 개시", "길잡이", "SkillRallySignal", Support, Phys, SoulDamageKind.Pierce,
            "뿔피리를 불어 사냥의 시작을 알립니다. 한동안 주변 동료의 치명타 확률·명중·행동 속도가 오릅니다.", s =>
            {
                s.Radius = Value(6); s.CastTime = .5f; s.Cooldown = 50; s.Costs = Stamina(20); s.Duration = Value(12);
                s.SelfBuffs = new[] { Buff(StatType.CritChance, Value(.15f)), Buff(StatType.Accuracy, Value(.2f)), Buff(StatType.ActionSpeed, Value(.15f)) };
            });
        Own("SkillPowderTrap", "powder_trap", "화약 덫", "길잡이", "SkillFlashBomb", 2, SoulTrigger.Encounter, Phys, SoulDamageKind.Fire,
            "화약을 채운 덫을 놓습니다. 처음 밟은 적 주변이 터져 넘어지고 불이 붙습니다.", s =>
            {
                s.Field = SoulFieldKind.Trap; s.Instant = true; s.Radius = Value(2); s.Duration = Value(20); s.CastTime = .6f; s.Cooldown = 22; s.Costs = Stamina(8);
                s.KnockDown = .5f; s.Damage = Value(14, Term(Agi, 1.4f)); s.Status = St(SoulStatus.Burn, .5f, 3, Value(2, Term(Agi, .2f)));
            });
        // ── 창기사 ★2 ──
        Ult("SkillUltBreakthrough", "ult_breakthrough", "만군 돌파", "창기사", "SkillLanceCharge", InRange, Phys, SoulDamageKind.Pierce,
            "창을 앞세우고 적진을 꿰뚫으며 내달립니다. 일직선 위의 적을 모두 꿰뚫어 밀쳐 내고 넘어뜨립니다.", s =>
            {
                s.Line = true; s.Width = .95f; s.Range = 7; s.Advance = 6; s.CastTime = .8f; s.Cooldown = 45; s.Costs = Stamina(30); s.Knockback = 2; s.KnockDown = .7f;
                s.Damage = Value(36, Term(Str, 2.8f), Term(Agi, .5f));
            });
        Own("SkillBloodTip", "blood_tip", "피의 창끝", "창기사", "SkillLanceCharge", 2, InRange, Phys, SoulDamageKind.Pierce,
            "창끝을 비틀어 깊이 찌릅니다. 맞은 적은 피를 흘리고 힘이 빠집니다.", s =>
            {
                s.Range = 2.6f; s.CastTime = .5f; s.Cooldown = 12; s.Costs = Stamina(10);
                s.Damage = Value(9, Term(Str, 1.1f)); s.Status = St(SoulStatus.Bleed, .8f, 5, Value(2, Term(Str, .2f)), 2); s.Extra = St(SoulStatus.Weaken, .4f, 4);
            });
        // ── 화염마법사 ★2 ──
        Ult("SkillUltSunfall", "ult_sunfall", "태양 붕괴", "화염마법사", "SkillFlameBurst", InRange, Magic, SoulDamageKind.Fire,
            "작은 태양을 불러내 적 한가운데서 터뜨립니다. 넓은 범위를 불태워 넘어뜨리고 오래 타는 화상을 남깁니다.", s =>
            {
                s.Burst = true; s.AtTarget = true; s.Range = 7; s.Radius = Value(4.2f); s.CastTime = 2f; s.Cooldown = 50; s.Costs = Mana(70); s.KnockDown = .5f;
                s.Damage = Value(40, Term(Mag, 3.6f)); s.Status = St(SoulStatus.Burn, .8f, 5, Value(4, Term(Mag, .3f)), 3);
            });
        Own("SkillFlameCloak", "flame_cloak", "불꽃 두르기", "화염마법사", "SkillFlameBurst", 2, InRange, Magic, SoulDamageKind.Fire,
            "몸에 불꽃을 두릅니다. 한동안 가까이 다가온 적이 매초 불에 데고 화상을 입습니다.", s =>
            {
                s.Field = SoulFieldKind.Aura; s.Range = 2.5f; s.Radius = Value(1.8f); s.Duration = Value(8); s.CastTime = .6f; s.Cooldown = 18; s.Costs = Mana(20);
                s.Damage = Value(3, Term(Mag, .4f)); s.Status = St(SoulStatus.Burn, .3f, 2, Value(1, Term(Mag, .1f)));
            });
        // ── 빙결마법사 ★3 ──
        Ult("SkillUltAbsoluteZero", "ult_absolute_zero", "절대 영도", "빙결마법사", "SkillIceLance", InRange, Magic, SoulDamageKind.Cold,
            "주변의 모든 것을 한순간에 얼려 버립니다. 주변의 적에게 큰 피해를 주고 대부분 얼어붙게 합니다.", s =>
            {
                s.Burst = true; s.Range = 3; s.Radius = Value(4.5f); s.CastTime = 1.6f; s.Cooldown = 50; s.Costs = Mana(64);
                s.Damage = Value(26, Term(Mag, 2.4f)); s.Status = St(SoulStatus.Freeze, .7f, 2.5f);
            });
        Own("SkillIceBarrier", "ice_barrier", "얼음 보호막", "빙결마법사", "SkillIceLance", 2, Hurt, Magic, SoulDamageKind.Cold,
            "가장 다친 동료를 두꺼운 얼음으로 감싸 피해를 대신 막아 줍니다.", s =>
            {
                s.Range = 5; s.CastTime = .5f; s.Cooldown = 16; s.Costs = Mana(18); s.Duration = Value(8);
                s.Barrier = Value(12, Term(Mag, 1.2f));
            });
        // ── 암살자 ★3 ──
        Ult("SkillUltShadowDance", "ult_shadow_dance", "그림자 난무", "암살자", "SkillShadowStep", InRange, Phys, SoulDamageKind.Slash,
            "그림자처럼 적의 등 뒤로 파고들어 칼날을 쉴 새 없이 휘두릅니다. 주변의 적에게 큰 피해를 주고 깊은 출혈을 남깁니다.", s =>
            {
                s.LeapToTarget = true; s.Behind = true; s.WeightThreshold = 0; s.Instant = true; s.Range = 5; s.Radius = Value(1.6f);
                s.CastTime = .3f; s.Cooldown = 40; s.Costs = Stamina(28);
                s.Damage = Value(40, Term(Agi, 3.2f)); s.Status = St(SoulStatus.Bleed, .8f, 5, Value(3, Term(Agi, .3f)), 3);
            });
        Own("SkillSilentBlade", "silent_blade", "침묵의 칼", "암살자", "SkillShadowStep", 2, InRange, Phys, SoulDamageKind.Slash,
            "목을 노려 그어 한동안 스킬을 쓰지 못하게 합니다.", s =>
            {
                s.Range = 1.8f; s.CastTime = .4f; s.Cooldown = 14; s.Costs = Stamina(10);
                s.Damage = Value(7, Term(Agi, .9f)); s.Status = St(SoulStatus.Silence, .7f, 2.5f);
            });
        Own("SkillPhantomDance", "phantom_dance", "환영 칼춤", "암살자", "SkillShadowStep", 3, InRange, Phys, SoulDamageKind.Slash,
            "잔상을 남기며 빙글 돌아 주변의 적을 모두 베고, 맞은 적을 혼란에 빠뜨립니다.", s =>
            {
                s.Burst = true; s.Range = 1.8f; s.Radius = Value(2.2f); s.CastTime = .5f; s.Cooldown = 16; s.Costs = Stamina(14);
                s.Damage = Value(12, Term(Agi, 1.1f)); s.Status = St(SoulStatus.Confuse, .5f, 2);
            });
        // ── 성기사 ★3 ──
        Ult("SkillUltCrusade", "ult_crusade", "성전의 함성", "성기사", "SkillPalJusticeHammer", Support, Magic, SoulDamageKind.Arcane,
            "성전을 선포해 주변 동료에게 보호막을 씌웁니다. 한동안 방어력이 오르고, 준 피해의 일부를 HP로 되찾으며, 언데드에게 더 큰 피해를 줍니다.", s =>
            {
                s.Radius = Value(6); s.CastTime = 1f; s.Cooldown = 55; s.Costs = Mana(44); s.Duration = Value(12);
                s.Barrier = Value(12, Term(Wil, 1f));
                s.SelfBuffs = new[] { Buff(StatType.Armor, Value(12, Term(Wil, .6f))), Buff(StatType.LifeSteal, Value(.08f)), Buff(StatType.HolyBane, Value(.3f)) };
            });
        Own("SkillLightChain", "light_chain", "빛의 사슬", "성기사", "SkillPalJusticeHammer", 2, InRange, Magic, SoulDamageKind.Arcane,
            "빛의 사슬을 던져 멀리 있는 적을 끌어당기고 힘을 빼앗습니다. 끌려온 적은 한동안 자신을 노립니다.", s =>
            {
                s.Range = 5; s.Pull = 3; s.CastTime = .5f; s.Cooldown = 14; s.Costs = Mana(10); s.Duration = Value(5);
                s.Damage = Value(4, Term(Wil, .5f)); s.Status = St(SoulStatus.Weaken, .5f, 4);
                s.SelfBuffs = new[] { Buff(StatType.Threat, Value(.6f)) };
            });
        // ── 저주술사 ★3 ──
        Ult("SkillUltRuinCurse", "ult_ruin_curse", "파멸의 저주", "저주술사", "SkillSilenceCurse", InRange, Magic, SoulDamageKind.Arcane,
            "넓은 땅에 파멸의 문양을 새깁니다. 그 위의 적은 모두 크게 약해지고 겁에 질려 달아납니다.", s =>
            {
                s.Burst = true; s.AtTarget = true; s.Range = 6; s.Radius = Value(3.5f); s.CastTime = 1.8f; s.Cooldown = 45; s.Costs = Mana(56);
                s.Damage = Value(18, Term(Mag, 1.8f)); s.Status = St(SoulStatus.Weaken, 1f, 8, null, 3); s.Extra = St(SoulStatus.Fear, .6f, 3);
            });
        Own("SkillPainChain", "pain_chain", "고통의 사슬", "저주술사", "SkillSilenceCurse", 2, InRange, Magic, SoulDamageKind.Arcane,
            "저주의 사슬이 적에서 적으로 옮겨 가며 최대 넷을 묶고 약하게 만듭니다.", s =>
            {
                s.Range = 6; s.Chain = 3; s.CastTime = .7f; s.Cooldown = 10; s.Costs = Mana(14);
                s.Damage = Value(6, Term(Mag, .8f)); s.Status = St(SoulStatus.Weaken, .6f, 4);
            });
        Own("SkillPlagueCloud", "plague_cloud", "역병 구름", "저주술사", "SkillSilenceCurse", 2, InRange, Magic, SoulDamageKind.Poison,
            "적 사이에 역병 구름을 퍼뜨립니다. 구름 속의 적은 매초 피해를 입고 중독됩니다.", s =>
            {
                s.Field = SoulFieldKind.Hazard; s.AtTarget = true; s.Range = 6; s.Radius = Value(2.2f); s.Duration = Value(6); s.CastTime = 1f; s.Cooldown = 16; s.Costs = Mana(24);
                s.Damage = Value(2, Term(Mag, .3f)); s.Status = St(SoulStatus.Poison, .5f, 4, Value(2, Term(Mag, .2f)));
            });
        // ── 소환사 ★3 ──
        Ult("SkillUltGreatSpirit", "ult_great_spirit", "대정령 소환", "소환사", "SkillEarthGrasp", InRange, Magic, SoulDamageKind.Fire,
            "불의 대정령을 불러냅니다. 한동안 곁을 지키며 주변의 적에게 쉴 새 없이 불덩이를 던지고 화상을 입힙니다.", s =>
            {
                s.Field = SoulFieldKind.Spirit; s.SpiritLook = "fire"; s.SpiritInterval = .7f; s.Range = 6; s.Radius = Value(5.5f); s.Duration = Value(25);
                s.CastTime = 1.8f; s.Cooldown = 55; s.Costs = Mana(60);
                s.Damage = Value(10, Term(Mag, 1.1f)); s.Status = St(SoulStatus.Burn, .4f, 3, Value(2, Term(Mag, .2f)));
            });
        Own("SkillGustBurst", "gust_burst", "돌풍 폭발", "소환사", "SkillEarthGrasp", 2, InRange, Magic, SoulDamageKind.Wind,
            "바람의 정령을 터뜨려 가까이 붙은 적을 멀리 날려 버립니다.", s =>
            {
                s.Burst = true; s.Range = 2.2f; s.Radius = Value(2.6f); s.CastTime = .5f; s.Cooldown = 12; s.Costs = Mana(14); s.Knockback = 2;
                s.Damage = Value(6, Term(Mag, .8f));
            });
        // ── 사령술사 ★4 ──
        Ult("SkillUltDeathLord", "ult_death_lord", "무덤의 기사단", "사령술사", "SkillDeathWail", InRange, Magic, SoulDamageKind.Arcane,
            "죽은 기사들을 무덤에서 불러냅니다. 해골 기사 둘과 해골 마법사 하나가 한동안 함께 싸웁니다.", s =>
            {
                s.Minions = new[] { Load<SoulMonsterData>("MonsterBoneKnight"), Load<SoulMonsterData>("MonsterBoneKnight"), Load<SoulMonsterData>("MonsterSkeletonMage") };
                s.Range = 6; s.Duration = Value(30); s.CastTime = 2f; s.Cooldown = 60; s.Costs = Mana(60);
            });
        Own("SkillBoneSpikes", "bone_spikes", "뼈 가시", "사령술사", "SkillDeathWail", 2, InRange, Magic, SoulDamageKind.Pierce,
            "적의 발밑에서 날카로운 뼈가 솟구쳐 꿰뚫고 피를 냅니다.", s =>
            {
                s.Burst = true; s.AtTarget = true; s.Range = 6; s.Radius = Value(1.8f); s.CastTime = .8f; s.Cooldown = 10; s.Costs = Mana(16);
                s.Damage = Value(10, Term(Mag, 1.1f)); s.Status = St(SoulStatus.Bleed, .5f, 3, Value(1, Term(Mag, .15f)));
            });
        // ── 마검사 ★4 ──
        Ult("SkillUltElementDance", "ult_element_dance", "원소 난무", "마검사", "SkillSpbSpellFlash", InRange, Magic, SoulDamageKind.Fire,
            "불과 서리를 두른 검으로 소용돌이치듯 몰아칩니다. 주변의 적을 끌어당겨 베고, 불태우며 얼어붙게 합니다.", s =>
            {
                s.Burst = true; s.Range = 2; s.Radius = Value(3.5f); s.Pull = 1.5f; s.CastTime = 1.2f; s.Cooldown = 45; s.Costs = Mana(50);
                s.Damage = Value(32, Term(Str, 1.6f), Term(Mag, 2.2f));
                s.Status = St(SoulStatus.Burn, .6f, 4, Value(3, Term(Mag, .25f)), 2); s.Extra = St(SoulStatus.Chill, .6f, 3);
            });
        Own("SkillSpbManaWard", "spb_mana_ward", "마력 방벽", "마검사", "SkillSpbSpellFlash", 2, InRange, Magic, SoulDamageKind.Arcane,
            "검을 세워 마력의 벽을 두릅니다. 한동안 받는 피해의 일부를 MP로 막고, 마법 피해의 일부를 되돌려줍니다.", s =>
            {
                s.Range = 3; s.CastTime = .4f; s.Cooldown = 22; s.Costs = Mana(14); s.Duration = Value(8);
                s.SelfBuffs = new[] { Buff(StatType.ManaShield, Value(.25f)), Buff(StatType.SpellReflect, Value(.3f)) };
            });
        // ── 용기사 ★5: none of these leaps (it already has three) ──
        Ult("SkillUltTrueDragonBreath", "ult_true_dragon_breath", "진룡의 숨결", "용기사", "SkillDrgSkyLance", InRange, Phys, SoulDamageKind.Fire,
            "몸속의 용의 피를 끌어올려 창끝으로 거센 불길을 내뿜습니다. 앞쪽 넓은 범위를 불태우고 오래 타는 화상을 남깁니다.", s =>
            {
                s.Line = true; s.Width = 2.2f; s.Range = 7; s.CastTime = 1.2f; s.Cooldown = 45; s.Costs = Stamina(30); s.Knockback = .8f;
                s.Damage = Value(34, Term(Str, 2.4f), Term(Vit, .6f)); s.Status = St(SoulStatus.Burn, .8f, 5, Value(4, Term(Str, .3f)), 3);
            });
        Own("SkillDrgScaleArmor", "drg_scale_armor", "용린 갑주", "용기사", "SkillDrgSkyLance", 2, InRange, Phys, SoulDamageKind.Fire,
            "피부 위로 용의 비늘이 돋아납니다. 한동안 방어력과 화염 저항이 오르고 잘 밀려나지 않습니다.", s =>
            {
                s.Range = 3; s.CastTime = .4f; s.Cooldown = 24; s.Costs = Stamina(10); s.Duration = Value(10);
                s.SelfBuffs = new[] { Buff(StatType.Armor, Value(10, Term(Vit, .5f))), Buff(StatType.FireResist, Value(.3f)), Buff(StatType.KnockbackResist, Value(.5f)) };
            });
        Own("SkillDrgTailSweep", "drg_tail_sweep", "용미 휩쓸기", "용기사", "SkillDrgSkyLance", 2, InRange, Phys, SoulDamageKind.Impact,
            "창대를 용의 꼬리처럼 크게 휘둘러 주변의 적을 쓸어 넘깁니다.", s =>
            {
                s.Burst = true; s.Range = 2; s.Radius = Value(2.6f); s.CastTime = .6f; s.Cooldown = 12; s.Costs = Stamina(12); s.Knockback = 1.5f; s.KnockDown = .4f;
                s.Damage = Value(10, Term(Str, 1.1f));
            });
        // ── 영혼술사 ★5: nothing glowing on the ground ──
        Ult("SkillUltSoulProcession", "ult_soul_procession", "저승의 행렬", "영혼술사", "SkillSbnWraithBurst", Cast, Magic, SoulDamageKind.Arcane,
            "저승으로 가는 망자들의 행렬을 불러냅니다. 일직선 위의 적을 모두 꿰뚫고 지나가며 마력과 기력을 빼앗고, 맞은 적은 겁에 질립니다.", s =>
            {
                s.Line = true; s.Width = .95f; s.Range = 8; s.CastTime = 1.8f; s.Cooldown = 45; s.Costs = Mana(60); s.Sap = .3f; s.Drain = .2f;
                s.Damage = Value(30, Term(Mag, 2.6f)); s.Status = St(SoulStatus.Fear, .6f, 3);
            });
        Own("SkillSbnSoulTransfusion", "sbn_soul_transfusion", "영혼 수혈", "영혼술사", "SkillSbnWraithBurst", 2, Hurt, Magic, SoulDamageKind.Arcane,
            "붙잡아 둔 영혼을 가장 다친 동료에게 불어넣어 HP를 채웁니다.", s =>
            {
                s.Range = 5; s.CastTime = .7f; s.Cooldown = 12; s.Costs = Mana(16);
                s.Heal = Value(12, Term(Wil, 1.2f));
            });
        Own("SkillSbnWanderingWraith", "sbn_wandering_wraith", "떠도는 원혼", "영혼술사", "SkillSbnWraithBurst", 2, Cast, Magic, SoulDamageKind.Arcane,
            "길 잃은 원혼을 풀어 놓습니다. 원혼이 적에서 적으로 옮겨 다니며 최대 넷을 할큅니다.", s =>
            {
                s.Range = 6; s.Chain = 3; s.CastTime = .7f; s.Cooldown = 10; s.Costs = Mana(14);
                s.Damage = Value(7, Term(Mag, .9f));
            });
        UnityEngine.Object.DestroyImmediate(blank);

        // ── passives: the job's own, and common ones anyone may draw ──
        var passives = new List<SoulPassiveSkillData>();
        SoulPassiveSkillData Passive(string file, string id, string name, string job, string description, params SoulStatBonus[] bonuses)
        {
            var passive = Asset(file, (SoulPassiveSkillData item) =>
            {
                item.SoulId = id; item.SkillName = name; item.Description = description; item.AlwaysBonuses = bonuses;
                item.SoulEvent = SoulTrigger.Always; item.Every = 1; item.MapTraits = SoulMapTrait.None; item.ControlTaken = 1; item.Unshaken = false;
                item.Immune = Array.Empty<SoulStatus>(); item.Grade = job != null ? 2 : 1; item.MasterLevel = 1; item.RequiredTalent = null;
                item.RequiredJob = job ?? ""; item.OriginJob = job ?? ""; item.Growth = SoulGrowthKind.None; item.Motions = Array.Empty<SoulPatternData>();
                item.Icon = IconSprite("passive:" + id);
            });
            EditorUtility.SetDirty(passive);
            passives.Add(passive);
            return passive;
        }
        Passive("PassiveJobVitalSense", "job_vital_sense", "급소 감각", "암살자", "치명타 확률이 8%, 치명타 피해가 25% 오릅니다.",
            Bonus(StatType.CritChance, .08f), Bonus(StatType.CritDamage, .25f));
        Passive("PassiveJobBloodScent", "job_blood_scent", "피 냄새", "암살자", "치명타가 터지면 3초 동안 치명타 확률이 15% 오릅니다.", Bonus(StatType.CritFrenzy, .15f));
        Passive("PassiveJobOneOnOne", "job_one_on_one", "일대일", "검사", "가까이 있는 적이 하나뿐이면 공격력이 15% 오릅니다.", Bonus(StatType.DuelFocus, .15f));
        Passive("PassiveJobThornShield", "job_thorn_shield", "가시 방패", "수호자", "근접 공격으로 받은 피해의 15%를 되돌려줍니다.", Bonus(StatType.Thorns, .15f));
        Passive("PassiveJobDesperateBlow", "job_desperate_blow", "위기의 일격", "투사", "HP가 낮을수록 주는 피해가 커집니다. HP가 바닥에 가까우면 40%까지 오릅니다.",
            Bonus(StatType.LowHpDamage, .4f));
        Passive("PassiveJobUnfallen", "job_unfallen", "쓰러지지 않는 자", "투사", "층마다 한 번, 쓰러질 피해를 받아도 HP 1로 버팁니다.", Bonus(StatType.DeathDefy, 1));
        Passive("PassiveJobWeakShot", "job_weak_shot", "약점 사격", "궁수", "상태이상에 걸린 적에게 주는 피해가 20% 오릅니다.", Bonus(StatType.AfflictedDamage, .2f));
        Passive("PassiveJobManaCycle", "job_mana_cycle", "마력 순환", "마법사", "적을 쓰러뜨리면 최대 MP의 8%를 되찾습니다.", Bonus(StatType.KillMana, .08f));
        Passive("PassiveJobChainSurge", "job_chain_surge", "연쇄 증폭", "마법사", "적에서 적으로 옮겨 가는 공격이 한 번 더 튑니다.", Bonus(StatType.ChainBonus, 1));
        Passive("PassiveJobBlazingSoul", "job_blazing_soul", "타오르는 혼", "화염마법사", "화염과 화상 스킬의 피해가 15% 오릅니다.", Bonus(StatType.FireFocus, .15f));
        Passive("PassiveJobShatter", "job_shatter", "산산조각", "빙결마법사", "상태이상에 걸린 적에게 주는 피해가 25% 오릅니다.", Bonus(StatType.AfflictedDamage, .25f));
        Passive("PassiveJobDeepCurse", "job_deep_curse", "저주 심화", "저주술사", "거는 상태이상의 레벨이 1 오릅니다.", Bonus(StatType.StatusGrade, 1));
        Passive("PassiveJobFirmStance", "job_firm_stance", "굳건한 자세", "창기사", "밀려나는 거리가 절반으로 줄고, 넘어질 확률이 30% 줄어듭니다.",
            Bonus(StatType.KnockbackResist, .5f), Bonus(StatType.DownResist, .3f));
        Passive("PassiveJobWoundCare", "job_wound_care", "상처 돌봄", "성직자", "치유할 때 부상을 하나 더 치료합니다.", Bonus(StatType.WoundMend, 1));
        Passive("PassiveJobExorcist", "job_exorcist", "망자 퇴치", "성기사", "언데드에게 주는 피해가 30% 오릅니다.", Bonus(StatType.HolyBane, .3f));
        Passive("PassiveJobSkyLord", "job_sky_lord", "하늘의 지배자", "용기사", "도약해 내리꽂는 스킬의 피해가 20% 오릅니다.", Bonus(StatType.LeapDamage, .2f));
        Passive("PassiveJobBoneLord", "job_bone_lord", "뼈의 군주", "사령술사", "일으킨 해골이 30% 더 오래 버팁니다.", Bonus(StatType.SummonMastery, .3f));
        Passive("PassiveJobSpiritKin", "job_spirit_kin", "정령 친화", "소환사", "부른 정령이 30% 더 자주 움직입니다.", Bonus(StatType.SummonMastery, .3f));
        Passive("PassiveCommonSharpEye", "common_sharp_eye", "날카로운 눈", null, "치명타 확률이 4% 오릅니다.", Bonus(StatType.CritChance, .04f));
        Passive("PassiveCommonHeavyStrike", "common_heavy_strike", "급소 강타", null, "치명타 피해가 15% 오릅니다.", Bonus(StatType.CritDamage, .15f));
        Passive("PassiveCommonHunterSense", "common_hunter_sense", "사냥꾼의 감", null, "정예와 보스에게 주는 피해가 8% 오릅니다.", Bonus(StatType.EliteDamage, .08f));
        Passive("PassiveCommonDeepBreath", "common_deep_breath", "깊은 호흡", null, "최대 스태미나가 10 오릅니다.", Bonus(StatType.MaxStamina, 10));
        Passive("PassiveCommonBloodThirst", "common_blood_thirst", "흡혈 본능", null, "준 피해의 3%만큼 HP를 되찾습니다.", Bonus(StatType.LifeSteal, .03f));
        Passive("PassiveCommonSteadyLegs", "common_steady_legs", "굳센 다리", null, "밀려나는 거리가 30%, 넘어질 확률이 15% 줄어듭니다.",
            Bonus(StatType.KnockbackResist, .3f), Bonus(StatType.DownResist, .15f));
        Passive("PassiveCommonFinisher", "common_finisher", "마무리 일격", null, "HP가 35% 아래인 적을 근접 공격하면 피해가 15% 오릅니다.", Bonus(StatType.ExecuteBonus, .15f));
        Passive("PassiveCommonToughHide", "common_tough_hide", "질긴 몸", null, "부상이 15% 느리게 쌓입니다.", Bonus(StatType.WoundResist, .15f));

        // ── where they are found: the level-up pool; ordinary skills in books too, ultimates never ──
        foreach (var skill in made) if (!TrainingActives.Contains(skill)) TrainingActives.Add(skill);
        foreach (var passive in passives) if (!TrainingPassives.Contains(passive)) TrainingPassives.Add(passive);
        foreach (var dungeon in All<SoulDungeonData>())
        {
            var books = new List<SoulActiveSkillData>(dungeon.SkillBooks ?? Array.Empty<SoulActiveSkillData>());
            books.RemoveAll(s => s == null || s.Ultimate);
            foreach (var skill in made) if (!skill.Ultimate && !books.Contains(skill)) books.Add(skill);
            dungeon.SkillBooks = books.ToArray(); EditorUtility.SetDirty(dungeon);
        }
        foreach (var village in All<SoulVillageData>())
        {
            var pool = new List<SoulActiveSkillData>(village.TrainingActives);
            pool.RemoveAll(s => s == null);
            foreach (var skill in made) if (!pool.Contains(skill)) pool.Add(skill);
            village.TrainingActives = pool.ToArray();
            var passivePool = new List<SoulPassiveSkillData>(village.TrainingPassives);
            passivePool.RemoveAll(p => p == null);
            foreach (var passive in passives) if (!passivePool.Contains(passive)) passivePool.Add(passive);
            village.TrainingPassives = passivePool.ToArray();
            village.AllSkills = All<SoulActiveSkillData>(); village.AllPassives = All<SoulPassiveSkillData>();
            EditorUtility.SetDirty(village);
        }
        AssetDatabase.SaveAssets();
        Debug.Log($"Ultimates applied: {made.FindAll(s => s.Ultimate).Count} ultimates, {made.FindAll(s => !s.Ultimate).Count} job skills, {passives.Count} passives.");
    }

    // ★1–2: 7 직업 전용 (필살기 포함), ★3–4: 8, ★5: 9 (user 2026-12-04).
    public static int JobOnlyTarget(string job) { int stars = SoulLegacy.JobGrade(job); return stars <= 2 ? 7 : stars <= 4 ? 8 : 9; }

    static readonly (string key, IconArt.Glyph glyph, string hex, IconArt.Bg back, IconArt.Frame frame, IconArt.Badge badge)[] UltimateIcons =
    {
        ("skill:ult_sword_cleave", IconArt.Glyph.Sword, "F0F0FF", IconArt.Bg.Halo, IconArt.Frame.Rivet, IconArt.Badge.Star),
        ("skill:ult_iron_fortress", IconArt.Glyph.Shield, "C0C8D8", IconArt.Bg.Halo, IconArt.Frame.Rivet, IconArt.Badge.Star),
        ("skill:ult_sirius", IconArt.Glyph.Bow, "F0F0A0", IconArt.Bg.Halo, IconArt.Frame.Rivet, IconArt.Badge.Star),
        ("skill:ult_archangel", IconArt.Glyph.Cross, "FFF0B0", IconArt.Bg.Halo, IconArt.Frame.Rivet, IconArt.Badge.Star),
        ("skill:ult_skyfall_fist", IconArt.Glyph.Fist, "D09060", IconArt.Bg.Halo, IconArt.Frame.Rivet, IconArt.Badge.Star),
        ("skill:ult_arcane_tide", IconArt.Glyph.Spiral, "A080FF", IconArt.Bg.Halo, IconArt.Frame.Rivet, IconArt.Badge.Star),
        ("skill:ult_hunt_begins", IconArt.Glyph.Horn, "C0E080", IconArt.Bg.Halo, IconArt.Frame.Rivet, IconArt.Badge.Star),
        ("skill:ult_breakthrough", IconArt.Glyph.Arrows, "E0E0F0", IconArt.Bg.Halo, IconArt.Frame.Rivet, IconArt.Badge.Star),
        ("skill:ult_sunfall", IconArt.Glyph.Flame, "FFB030", IconArt.Bg.Halo, IconArt.Frame.Rivet, IconArt.Badge.Star),
        ("skill:ult_absolute_zero", IconArt.Glyph.Star, "A0E0FF", IconArt.Bg.Halo, IconArt.Frame.Rivet, IconArt.Badge.Star),
        ("skill:ult_shadow_dance", IconArt.Glyph.Sword, "8050A0", IconArt.Bg.Halo, IconArt.Frame.Rivet, IconArt.Badge.Star),
        ("skill:ult_crusade", IconArt.Glyph.Banner, "F0D070", IconArt.Bg.Halo, IconArt.Frame.Rivet, IconArt.Badge.Star),
        ("skill:ult_ruin_curse", IconArt.Glyph.Eye, "9040A0", IconArt.Bg.Halo, IconArt.Frame.Rivet, IconArt.Badge.Star),
        ("skill:ult_great_spirit", IconArt.Glyph.Flame, "FF7040", IconArt.Bg.Halo, IconArt.Frame.Rivet, IconArt.Badge.Star),
        ("skill:ult_death_lord", IconArt.Glyph.Crown, "B0B0A0", IconArt.Bg.Halo, IconArt.Frame.Rivet, IconArt.Badge.Star),
        ("skill:ult_element_dance", IconArt.Glyph.Spiral, "D060B0", IconArt.Bg.Halo, IconArt.Frame.Rivet, IconArt.Badge.Star),
        ("skill:ult_true_dragon_breath", IconArt.Glyph.Flame, "E04020", IconArt.Bg.Halo, IconArt.Frame.Rivet, IconArt.Badge.Star),
        ("skill:ult_soul_procession", IconArt.Glyph.Skull, "CFE0FF", IconArt.Bg.Halo, IconArt.Frame.Rivet, IconArt.Badge.Star),
        ("skill:guard_reflect", IconArt.Glyph.Shield, "C0C8D8", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.Bolt),
        ("skill:frost_arrow", IconArt.Glyph.Bow, "90D0F0", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.Down),
        ("skill:brawl_throw", IconArt.Glyph.Fist, "D09060", IconArt.Bg.Split, IconArt.Frame.Double, IconArt.Badge.Up),
        ("skill:arcane_blink", IconArt.Glyph.Boot, "A080FF", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.Bolt),
        ("skill:powder_trap", IconArt.Glyph.Gear, "F0A040", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.Bolt),
        ("skill:blood_tip", IconArt.Glyph.Drop, "D03030", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.Down),
        ("skill:flame_cloak", IconArt.Glyph.Flame, "F08040", IconArt.Bg.Radial, IconArt.Frame.Double, IconArt.Badge.Up),
        ("skill:ice_barrier", IconArt.Glyph.Shield, "A0E0FF", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.Plus),
        ("skill:silent_blade", IconArt.Glyph.Sword, "8050A0", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.Minus),
        ("skill:phantom_dance", IconArt.Glyph.Spiral, "8050A0", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.None),
        ("skill:light_chain", IconArt.Glyph.Chain, "F0D070", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.Down),
        ("skill:pain_chain", IconArt.Glyph.Chain, "9040A0", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.Minus),
        ("skill:plague_cloud", IconArt.Glyph.Skull, "80C040", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.Minus),
        ("skill:gust_burst", IconArt.Glyph.Spiral, "A0E0C0", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.Up),
        ("skill:bone_spikes", IconArt.Glyph.Skull, "E0E0D0", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.Bolt),
        ("skill:spb_mana_ward", IconArt.Glyph.Shield, "B0449A", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.Up),
        ("skill:drg_scale_armor", IconArt.Glyph.Shield, "E05030", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.Up),
        ("skill:drg_tail_sweep", IconArt.Glyph.Spiral, "46505E", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.None),
        ("skill:sbn_soul_transfusion", IconArt.Glyph.Heart, "CFE0FF", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.Plus),
        ("skill:sbn_wandering_wraith", IconArt.Glyph.Skull, "8A9EEA", IconArt.Bg.Burst, IconArt.Frame.Double, IconArt.Badge.None),
        ("passive:job_vital_sense", IconArt.Glyph.Eye, "D03030", IconArt.Bg.Radial, IconArt.Frame.Double, IconArt.Badge.Percent),
        ("passive:job_blood_scent", IconArt.Glyph.Drop, "D03030", IconArt.Bg.Radial, IconArt.Frame.Double, IconArt.Badge.Up),
        ("passive:job_one_on_one", IconArt.Glyph.Sword, "E0E0F0", IconArt.Bg.Radial, IconArt.Frame.Double, IconArt.Badge.Up),
        ("passive:job_thorn_shield", IconArt.Glyph.Shield, "A0C060", IconArt.Bg.Radial, IconArt.Frame.Double, IconArt.Badge.Bolt),
        ("passive:job_desperate_blow", IconArt.Glyph.Fist, "E06030", IconArt.Bg.Radial, IconArt.Frame.Double, IconArt.Badge.Up),
        ("passive:job_unfallen", IconArt.Glyph.Heart, "E06030", IconArt.Bg.Radial, IconArt.Frame.Double, IconArt.Badge.Star),
        ("passive:job_weak_shot", IconArt.Glyph.Bow, "E0D060", IconArt.Bg.Radial, IconArt.Frame.Double, IconArt.Badge.Percent),
        ("passive:job_mana_cycle", IconArt.Glyph.Drop, "6090F0", IconArt.Bg.Radial, IconArt.Frame.Double, IconArt.Badge.Plus),
        ("passive:job_chain_surge", IconArt.Glyph.Bolt, "F0E040", IconArt.Bg.Radial, IconArt.Frame.Double, IconArt.Badge.Plus),
        ("passive:job_blazing_soul", IconArt.Glyph.Flame, "F07030", IconArt.Bg.Radial, IconArt.Frame.Double, IconArt.Badge.Up),
        ("passive:job_shatter", IconArt.Glyph.Star, "A0E0FF", IconArt.Bg.Radial, IconArt.Frame.Double, IconArt.Badge.Percent),
        ("passive:job_deep_curse", IconArt.Glyph.Eye, "9040A0", IconArt.Bg.Radial, IconArt.Frame.Double, IconArt.Badge.Up),
        ("passive:job_firm_stance", IconArt.Glyph.Boot, "C0C8D8", IconArt.Bg.Radial, IconArt.Frame.Double, IconArt.Badge.Down),
        ("passive:job_wound_care", IconArt.Glyph.Heart, "F0F0C0", IconArt.Bg.Radial, IconArt.Frame.Double, IconArt.Badge.Plus),
        ("passive:job_exorcist", IconArt.Glyph.Cross, "F0D070", IconArt.Bg.Radial, IconArt.Frame.Double, IconArt.Badge.Up),
        ("passive:job_sky_lord", IconArt.Glyph.Arrows, "46505E", IconArt.Bg.Radial, IconArt.Frame.Double, IconArt.Badge.Down),
        ("passive:job_bone_lord", IconArt.Glyph.Skull, "B0B0A0", IconArt.Bg.Radial, IconArt.Frame.Double, IconArt.Badge.Clock),
        ("passive:job_spirit_kin", IconArt.Glyph.Aura, "80E0C0", IconArt.Bg.Radial, IconArt.Frame.Double, IconArt.Badge.Clock),
        ("passive:common_sharp_eye", IconArt.Glyph.Eye, "A0A8B8", IconArt.Bg.Plate, IconArt.Frame.Cut, IconArt.Badge.Percent),
        ("passive:common_heavy_strike", IconArt.Glyph.Anvil, "A0A8B8", IconArt.Bg.Plate, IconArt.Frame.Cut, IconArt.Badge.Up),
        ("passive:common_hunter_sense", IconArt.Glyph.Crown, "A0A8B8", IconArt.Bg.Plate, IconArt.Frame.Cut, IconArt.Badge.Up),
        ("passive:common_deep_breath", IconArt.Glyph.Pulse, "A0A8B8", IconArt.Bg.Plate, IconArt.Frame.Cut, IconArt.Badge.Plus),
        ("passive:common_blood_thirst", IconArt.Glyph.Drop, "A0A8B8", IconArt.Bg.Plate, IconArt.Frame.Cut, IconArt.Badge.Plus),
        ("passive:common_steady_legs", IconArt.Glyph.Boot, "A0A8B8", IconArt.Bg.Plate, IconArt.Frame.Cut, IconArt.Badge.Down),
        ("passive:common_finisher", IconArt.Glyph.Sword, "A0A8B8", IconArt.Bg.Plate, IconArt.Frame.Cut, IconArt.Badge.Up),
        ("passive:common_tough_hide", IconArt.Glyph.Shield, "A0A8B8", IconArt.Bg.Plate, IconArt.Frame.Cut, IconArt.Badge.Minus),
    };

    [MenuItem(ProjectKMenu.SoulDev + "필살기·직업 스킬·패시브 보충 검증")]
    public static void ValidateUltimates()
    {
        T Load<T>(string file) where T : UnityEngine.Object => AssetDatabase.LoadAssetAtPath<T>(DataPath + "/" + file + ".asset");
        var village = Load<SoulVillageData>("Village");
        var rules = village.StatRules;
        var jobs = new List<string>();
        foreach (var bundle in SoulLegacy.JobBundles) jobs.AddRange(bundle);
        foreach (string job in jobs)
        {
            var ultimates = Array.FindAll(village.AllSkills, s => s != null && s.Ultimate && s.OriginJob == job);
            Require(ultimates.Length == 1, $"{job}: one 필살기 ({ultimates.Length})");
            var ultimate = ultimates[0];
            Require(ultimate.RequiredJob == job && ultimate.GradeName == "필살기" && ultimate.Icon != null && SoulSkillFx.Signature(ultimate).HasValue,
                ultimate.name + ": the job's own, an icon and its own impact");
            Require(Array.IndexOf(village.TrainingActives, ultimate) >= 0 && Array.IndexOf(village.Dungeon.SkillBooks, ultimate) < 0, ultimate.name + ": a level-up pick, never a book");
            int only = Array.FindAll(village.AllSkills, s => s != null && s.RequiredJob == job && !s.Basic).Length;
            Require(only >= JobOnlyTarget(job), $"{job} ★{SoulLegacy.JobGrade(job)}: {only} 직업 전용 (at least {JobOnlyTarget(job)})");
            var template = Array.Find(village.HireTemplates, t => t.Job == job) ?? Array.Find(village.PriestTemplates, t => t != null && t.Job == job); // 성직자: from the church
            Require(template != null, job + " is hireable");
            var hero = SoulDungeonSession.RecruitOne(template, rules);
            foreach (var skill in village.AllSkills)
                if (skill != null && skill.OriginJob == job && skill.RequiredJob == job)
                    Require(hero.SkillBlock(skill) == null, $"{job} can use {skill.SkillName} with its starting weapon and talent");
        }
        foreach (var skill in new[] { "SkillUltTrueDragonBreath", "SkillDrgScaleArmor", "SkillDrgTailSweep" })
            Require(!Load<SoulActiveSkillData>(skill).LeapToTarget && Load<SoulActiveSkillData>(skill).AirTime <= 0, skill + ": the 용기사's new skills stay on the ground");

        // Lv.20: no 필살기 · Lv.21: always one of the three cards, until taken
        {
            var home = new SoulCampaign(village, 2104);
            var merc = home.Roster[0];
            var ultimate = Array.Find(village.AllSkills, s => s != null && s.Ultimate && s.OriginJob == merc.Job);
            merc.RestoreProgress(SoulMercenary.MaxLevel, 0, 1, 0, 0, 0);
            merc.LevelOffer.Clear();
            Require(!SoulCampaign.CanLearn(merc, ultimate) && !home.LevelOffer(merc).Exists(o => o.Skill == ultimate), $"Lv.{merc.ShownLevel}: no 필살기 yet");
            merc.RestoreProgress(SoulMercenary.MaxLevel, 0, 2, 0, 0, 1);
            merc.LevelOffer.Clear();
            var offer = home.LevelOffer(merc);
            Require(merc.ShownLevel == SoulCampaign.UltimateLevel && offer.Count == SoulCampaign.LevelChoices && offer.Exists(o => o.Kind == SoulLevelPick.Skill && o.Skill == ultimate),
                $"Lv.{merc.ShownLevel}: the 필살기 {ultimate.SkillName} is offered");
            home.SetAmount(eItem.Gold, 100000);
            Require(home.RerollLevel(merc) && home.LevelOffer(merc).Exists(o => o.Skill == ultimate), "a reroll keeps the 필살기 card");
            Require(home.ChooseLevel(merc, home.LevelOffer(merc).Find(o => o.Skill == ultimate)) && merc.AllActiveSkills().Contains(ultimate), "picked: learned");
            merc.LevelOffer.Clear();
            Require(merc.PendingLevels == 0 || !home.LevelOffer(merc).Exists(o => o.Kind == SoulLevelPick.Skill && o.Skill == ultimate), "a 필살기 is learned once");
        }

        // the passives: in the pool, offered to their job only
        foreach (var passive in village.TrainingPassives)
        {
            if (passive == null || !passive.name.StartsWith("PassiveJob") && !passive.name.StartsWith("PassiveCommon")) continue;
            Require(passive.Icon != null && !string.IsNullOrEmpty(passive.Description) && passive.AlwaysBonuses.Length > 0, passive.name + ": an icon, words and a bonus");
            Require(passive.name.StartsWith("PassiveCommon") ? string.IsNullOrEmpty(passive.RequiredJob) : jobs.Contains(passive.RequiredJob), passive.name + ": whose it is");
        }

        // 약점 사격 · 피 냄새 · 하늘의 지배자 at work
        {
            var data = ScriptableObject.CreateInstance<SoulDungeonData>();
            var rows = new string[14];
            for (int y = 0; y < rows.Length; y++) rows[y] = y == 0 || y == 13 ? "####################" : "#..................#";
            data.MapRows = string.Join("\n", rows); data.PartyStart = new Vector2Int(4, 7); data.Exit = new Vector2Int(18, 12); data.BossGatesExit = false;
            data.Monsters = new[] { new SoulMonsterSpawn { Monster = Load<SoulMonsterData>("MonsterGoblinWarrior"), Cell = new Vector2Int(8, 7) } };
            var arena = new SoulDungeonSession(data, rules, new[] { Array.Find(village.HireTemplates, t => t.Job == "궁수") }, 53) { AutoExplore = false };
            var foe = arena.Monsters[0];
            foe.Stats.Combat.Add(StatType.MaxHp, 100000 - foe.Stats.Total(StatType.MaxHp), "ult_test"); foe.Hp = 100000;
            var archer = arena.Mercenaries[0];
            archer.Stats.Combat.Add(StatType.CritChance, -archer.Stats.Total(StatType.CritChance), "ult_test");
            float Blow(int seed) => SoulCombat.Resolve(archer, foe, new SoulHit { School = SoulDamageSchool.Physical, Kind = SoulDamageKind.Pierce, Raw = 200 }, new System.Random(seed)).Damage;
            foe.Statuses.Add(new SoulStatusState { Kind = SoulStatus.Stun, Remaining = 999 });
            float plain = Blow(5);
            archer.Stats.Combat.Add(StatType.AfflictedDamage, .5f, "ult_test_afflicted");
            float harder = Blow(5);
            foe.Statuses.Clear();
            Require(harder > plain * 1.3f, $"약점 사격: a stunned foe takes more ({plain:0} → {harder:0})");
            archer.Stats.Combat.Add(StatType.CritChance, 1, "ult_test_crit"); archer.Stats.Combat.Add(StatType.CritFrenzy, .15f, "ult_test_frenzy");
            Blow(7);
            Require(archer.TimedBuffs.Exists(b => b.Id == SoulCombat.CritFrenzyKey), "피 냄새: a critical blow leaves its buff");
            var leap = Load<SoulActiveSkillData>("SkillDrgJumpThrust");
            var shot = Load<SoulActiveSkillData>("SkillAimedShot");
            float low = SoulSkillUsePolicy.Power(archer, leap), aimed = SoulSkillUsePolicy.Power(archer, shot);
            archer.Stats.Combat.Add(StatType.LeapDamage, .2f, "ult_test_leap");
            Require(SoulSkillUsePolicy.Power(archer, leap) > low * 1.15f && Mathf.Approximately(SoulSkillUsePolicy.Power(archer, shot), aimed), "하늘의 지배자: only a leap hits harder");
            UnityEngine.Object.DestroyImmediate(data);
        }
        Debug.Log("Ultimates checks passed");
    }
}
