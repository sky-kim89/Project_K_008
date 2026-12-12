using System;
using SoulMercenaries;
using UnityEditor;
using UnityEngine;
using static StatType;

// 밸런스 2026-12-13 (user, after the 12-12 최상 auto-play batch):
// · 암습 is the 암살자's own skill now (it was a common action every job took, and the first damage source of 투사·마검사…);
//   the three that carried it elsewhere get a skill of their own job instead.
// · 연속 찌르기 was two full blows with no cooldown — a basic attack at twice the rate, so it outdid the jobs' own skills:
//   lighter blows and a cooldown. Job skills that sat under it go up.
// · Mage spells in three clear tiers by cooldown: 기본 주문 2 s (cast all the time), 중급 주문 12 s, 상급 주문 24 s (필살기 keep
//   45–50). The older spells still had the ×.4 cooldown of the old mana pass (운석 6.4 s against 빙하 붕괴 22 s). Damage
//   follows the cooldown a little more than half way ((new cycle / old cycle)^.6), so a rare spell lands harder but does
//   less over time than before; 서리 파편 (a 기본 주문 with an area) and 운석 come down the most. 비전 폭발 keeps its damage:
//   it drains the MP saved up over the longer wait.
// · 저주술사: its weakening curses land a grade higher (공격력·방어력 −15% instead of −10%), 쇠약의 낙인 always takes.
// Values are written out, not multiplied, so running this twice changes nothing. Called at the end of ApplySkillCatalog.
public static partial class SoulMercenariesContentCreator
{
    public const float BasicSpellCooldown = 2f, MidSpellCooldown = 12f, BigSpellCooldown = 24f;

    [MenuItem(ProjectKMenu.SoulDev + "밸런스 12-13 적용")]
    public static void ApplyBalance1213()
    {
        T Load<T>(string file) where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(DataPath + "/" + file + ".asset");
            if (asset == null) throw new Exception("Balance 12-13: missing " + file);
            return asset;
        }
        SoulActiveSkillData S(string file) => Load<SoulActiveSkillData>(file);
        SoulStatTerm T(StatType stat, float factor) => Term(stat, factor);
        void Damage(string file, float flat, params SoulStatTerm[] terms)
        {
            var skill = S(file); skill.Damage = Value(flat, terms); EditorUtility.SetDirty(skill);
        }
        void Spell(string file, float cooldown, float? flat, SoulStatTerm[] terms)
        {
            var skill = S(file);
            skill.Cooldown = cooldown;
            if (flat.HasValue) skill.Damage = Value(flat.Value, terms);
            EditorUtility.SetDirty(skill);
        }
        void SpellBasic(string file, float? flat = null, params SoulStatTerm[] terms) => Spell(file, BasicSpellCooldown, flat, terms);
        void SpellMid(string file, float? flat = null, params SoulStatTerm[] terms) => Spell(file, MidSpellCooldown, flat, terms);
        void SpellBig(string file, float? flat = null, params SoulStatTerm[] terms) => Spell(file, BigSpellCooldown, flat, terms);

        // ── 암습: 암살자 only ──
        var ambush = S("ActionAmbush");
        ambush.OriginJob = ambush.RequiredJob = AssassinJob; ambush.Grade = ambush.BookTier = 2;
        EditorUtility.SetDirty(ambush);
        void Swap(UnityEngine.Object owner, SoulActiveSkillData[] skills, SoulActiveSkillData with)
        {
            if (skills == null) return;
            for (int i = 0; i < skills.Length; i++)
                if (skills[i] == ambush) skills[i] = Array.IndexOf(skills, with) >= 0 ? null : with;
            EditorUtility.SetDirty(owner);
        }
        var karon = Load<SoulMercenaryData>("MercenaryKaron");   // 투사
        Swap(karon, karon.ActiveSkills, S("ActionKick"));
        karon.ActiveSkills = Array.FindAll(karon.ActiveSkills, s => s != null);
        var crow = Load<SoulRecruitData>("Recruits/Recruit_crow"); // 길잡이
        Swap(crow, crow.Actives, S("ActionThrowingKnife"));
        crow.Actives = Array.FindAll(crow.Actives, s => s != null);
        var darkElf = Load<SoulData>("SoulDarkElf");              // a soul anyone may take
        Swap(darkElf, darkElf.ActiveSkills, S("ActionThrowingKnife"));
        darkElf.ActiveSkills = Array.FindAll(darkElf.ActiveSkills, s => s != null);

        // ── 연속 찌르기: two lighter blows, then a wait ──
        var doubleThrust = Load<SoulPatternData>("DoubleThrust");
        doubleThrust.Damage = Value(0, T(Attack, .65f)); doubleThrust.Cooldown = 5;
        EditorUtility.SetDirty(doubleThrust);
        var kick = Load<SoulPatternData>("Kick");                 // 투사 (player-only pattern)
        kick.Damage = Value(0, T(Attack, .65f)); EditorUtility.SetDirty(kick);

        // ── 직업 스킬 상향 (the ones under 연속 찌르기 in the 12-12 batch) ──
        Damage("SkillPalHolyStrike", 5.6f, T(Strength, 0.7f), T(Will, 0.7f)); // ×1.4
        Damage("SkillPalJusticeHammer", 7.5f, T(Will, 0.9f)); // ×1.5
        Damage("SkillLightChain", 6.0f, T(Will, 0.75f)); // ×1.5
        Damage("SkillPalLightBrand", 3.2f, T(Will, 0.48f)); // ×1.6
        Damage("SkillBrawlThrow", 15.0f, T(Strength, 1.62f)); // ×1.25
        Damage("SkillSavageBite", 5.2f, T(Strength, 1.04f)); // ×1.3
        Damage("SkillRageCharge", 13.0f, T(Strength, 1.04f)); // ×1.3
        Damage("SkillThroatCut", 5.2f, T(Agility, 0.91f)); // ×1.3
        Damage("SkillFlurry", 7.5f, T(Agility, 1.0f)); // ×1.25
        Damage("SkillSilentBlade", 8.8f, T(Agility, 1.12f)); // ×1.25
        Damage("SkillShaftSweep", 5.2f, T(Strength, 0.78f)); // ×1.3
        Damage("SkillSpearPush", 3.9f, T(Strength, 0.65f)); // ×1.3
        Damage("SkillSpbManaRend", 6.8f, T(Strength, 0.94f), T(Magic, 0.54f)); // ×1.35
        Damage("SkillSpbManaSlash", 5.2f, T(Strength, 0.78f), T(Magic, 0.78f)); // ×1.3
        Damage("SkillSpbElementBurst", 10.4f, T(Magic, 1.43f)); // ×1.3
        Damage("SkillDrgScaleThrust", 7.2f, T(Strength, 1.08f)); // ×1.2

        // ── 마법 쿨타임 3단 ──
        // 기본 주문 2 s
        SpellBasic("SkillManaBolt");
        SpellBasic("SkillFireBolt");
        SpellBasic("SkillEmberArrow", 2.1f, T(Magic, 0.43f));     // 4 → 2
        SpellBasic("SkillFrostShard", 14f, T(Magic, 1.8f));       // 3.2 → 2, an area: lighter (was 22 + 2.6)
        SpellBasic("SkillFrostTouch", 1.3f, T(Magic, 0.16f));     // 5 → 2
        SpellBasic("SkillHexBrand", 1.2f, T(Magic, 0.17f));       // 6 → 2
        SpellBasic("SkillCurseWeakness");
        SpellBasic("SkillCorrosionCurse");                         // 8 → 2
        SpellBasic("SkillSlow");                                   // 2.8 → 2
        // 중급 주문 12 s
        SpellMid("SkillChainLightning", 27.1f, T(Magic, 3.48f));  // 3.2 → 12
        SpellMid("SkillGravityWell", 2.8f, T(Magic, 0.56f));      // 6.4 → 12
        SpellMid("SkillArcaneBlink", 5.5f, T(Magic, 0.73f));      // 14 → 12
        SpellMid("SkillIceLance", 25.0f, T(Magic, 3.22f));        // 4 → 12
        SpellMid("SkillHailBolt", 15.5f, T(Magic, 1.99f));        // 10 → 12
        SpellMid("SkillFrostNova", 3.7f, T(Magic, 0.37f));        // 14 → 12
        SpellMid("SkillFrostPrison");                              // 5.6 → 12
        SpellMid("SkillBlazingArrow", 13.2f, T(Magic, 2.1f));     // 10 → 12
        SpellMid("SkillFireWall", 3.0f, T(Magic, 0.45f));         // 5.6 → 12
        SpellMid("SkillFlameBurst");
        SpellMid("SkillConfusion");                                // 5.6 → 12
        SpellMid("SkillPainChain", 6.6f, T(Magic, 0.89f));        // 10 → 12
        SpellMid("SkillPetrifyGaze");                              // 8 → 12
        SpellMid("SkillSilenceCurse");                             // 14 → 12
        SpellMid("SkillTerrorCurse");                              // 16 → 12
        SpellMid("SkillPlagueCloud", 1.7f, T(Magic, 0.26f));      // 16 → 12
        // 상급 주문 24 s
        SpellBig("SkillArcaneBurst");                              // 8 → 24 (its drain grows with the wait)
        SpellBig("SkillThunderStrike", 25.7f, T(Magic, 3.3f));    // 7.2 → 24
        SpellBig("SkillBlizzard", 13.4f, T(Magic, 1.57f));        // 4.8 → 24
        SpellBig("SkillGlacialCrush", 25.2f, T(Magic, 2.94f));    // 22 → 24
        SpellBig("SkillInferno", 18.9f, T(Magic, 1.89f));         // 22 → 24
        SpellBig("SkillMeteor", 67.1f, T(Magic, 6.51f));          // 6.4 → 24 (was 35 + 3.4)
        SpellBig("SkillDoomField");

        // ── 저주술사: weakening a grade higher ──
        foreach (string file in new[] { "SkillHexBrand", "SkillCurseWeakness", "SkillDoomField", "SkillPainChain", "SkillPlagueCloud", "SkillUltRuinCurse" })
        {
            var curse = S(file);
            foreach (var status in new[] { curse.Status, curse.Extra })
                if (status != null && status.Kind == SoulStatus.Weaken) status.Grade = Mathf.Max(status.Grade, 2);
            if (file == "SkillHexBrand" && curse.Status != null) curse.Status.Chance = Value(1);
            EditorUtility.SetDirty(curse);
        }
        Debug.Log("Balance 12-13 applied: 암습 → 암살자, 연속 찌르기 lighter, 16 job skills up, mage spells in 2/12/24 s tiers, curses a grade higher.");
    }

    [MenuItem(ProjectKMenu.SoulDev + "밸런스 12-13 검증")]
    public static void ValidateBalance1213()
    {
        var skills = All<SoulActiveSkillData>();
        void Need(bool ok, string what) { if (!ok) throw new Exception("Balance 12-13: " + what); }
        var ambush = Array.Find(skills, s => s.name == "ActionAmbush");
        Need(ambush != null && ambush.RequiredJob == AssassinJob && ambush.OriginJob == AssassinJob, "암습 is the 암살자's");
        foreach (var r in All<SoulRecruitData>())
            if (r != null && r.Actives != null && Array.IndexOf(r.Actives, ambush) >= 0) Need(r.Job == AssassinJob, r.name + " (" + r.Job + ") starts with 암습");
        foreach (var m in All<SoulMercenaryData>())
            if (m != null && m.ActiveSkills != null && Array.IndexOf(m.ActiveSkills, ambush) >= 0) Need(m.Job == AssassinJob, m.name + " (" + m.Job + ") carries 암습");
        foreach (var soul in All<SoulData>())
            Need(soul == null || soul.ActiveSkills == null || Array.IndexOf(soul.ActiveSkills, ambush) < 0, soul?.name + " grants 암습");
        // every attack spell of a mage job sits on one of the three cooldowns (buffs and 필살기 aside)
        foreach (var s in skills)
        {
            string job = string.IsNullOrEmpty(s.OriginJob) ? s.RequiredJob : s.OriginJob;
            if (!SoulMercenaryData.IsMageJob(job) || s.Ultimate || s.Basic || s.Motion != null || s.Field == SoulFieldKind.Aura) continue; // (불꽃 두르기: a cloak, not a spell thrown)
            bool attack = s.Damage != null && (s.Damage.Flat > 0 || s.Damage.Terms != null && s.Damage.Terms.Length > 0) || s.Status != null && s.Status.Kind != SoulStatus.None;
            if (!attack || s.Costs == null || !Array.Exists(s.Costs, c => c.Resource == SoulResource.Mana)) continue;
            Need(Mathf.Approximately(s.Cooldown, BasicSpellCooldown) || Mathf.Approximately(s.Cooldown, MidSpellCooldown) || Mathf.Approximately(s.Cooldown, BigSpellCooldown),
                $"{s.SkillName} ({s.name}) cooldown {s.Cooldown} is off the 2 / 12 / 24 tiers");
        }
        Debug.Log("Balance 12-13 checks passed");
    }
}
