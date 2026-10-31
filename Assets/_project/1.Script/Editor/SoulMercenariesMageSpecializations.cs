using System;
using System.Collections.Generic;
using SoulMercenaries;
using UnityEditor;
using UnityEngine;

public static partial class SoulMercenariesContentCreator
{
    [MenuItem("Tools/Project K/영혼 용병단/마법사 전문 직업 적용")]
    public static void ApplyMageSpecializations()
    {
        T Load<T>(string file) where T : UnityEngine.Object => AssetDatabase.LoadAssetAtPath<T>(DataPath + "/" + file + ".asset");
        SoulActiveSkillData S(string file) => Load<SoulActiveSkillData>(file);
        var elemental = Load<SoulTalentData>("TalentElemental");
        var spells = new List<SoulActiveSkillData>();

        SoulActiveSkillData Spell(string file, string id, string name, string job, int grade, string description,
            SoulDamageKind kind, float damage, float scaling, float mana, float cooldown, float cast, float radius, string icon)
            => Asset(file, (SoulActiveSkillData s) =>
            {
                EditorUtility.CopySerialized(S("SkillFireBolt"), s); s.name = file;
                s.SoulId = id; s.SkillName = name; s.Description = description;
                s.RequiredTalent = elemental; s.TalentTier = 1; s.Weapons = Array.Empty<string>();
                s.OriginJob = job; s.RequiredJob = grade == 1 ? "" : job; s.Grade = s.BookTier = grade;
                s.Motion = null; s.Basic = false; s.UpgradeTo = null;
                s.Trigger = SoulTrigger.Cast; s.DamageSchool = SoulDamageSchool.Magic; s.DamageKind = kind;
                s.Damage = scaling == 0 ? Value(damage) : Value(damage, Term(StatType.Magic, scaling)); s.Heal = Value();
                s.Costs = new[] { new SoulResourceCost { Resource = SoulResource.Mana, Amount = mana } };
                s.Cooldown = cooldown; s.CastTime = cast; s.Range = 6; s.Radius = Value(radius);
                s.ProjectileSpeed = 0; s.ProjectileRadius = .12f;
                s.Status = new SoulStatusApply(); s.Extra = new SoulStatusApply(); s.Imbue = new SoulStatusApply();
                s.Burst = s.AtTarget = s.Line = s.Technique = s.DrainMana = false;
                s.Field = SoulFieldKind.None; s.SelfBuffs = Array.Empty<SoulBuffEffect>();
                s.Icon = S(icon).Icon;
            });

        Spell("SkillEmberArrow", "ember_arrow", "불씨 화살", "화염마법사", 1, "단일 투사체. 처음 닿은 적에게 불씨를 박아 화상을 입힙니다.", SoulDamageKind.Fire, 3, .6f, 6, 4, .6f, 0, "SkillFireBolt");
        Spell("SkillBlazingArrow", "blazing_arrow", "작열 화살", "화염마법사", 2, "단일 투사체. 느리게 조준한 강한 화살로 한 적을 태웁니다.", SoulDamageKind.Fire, 12, 1.9f, 18, 10, 1.2f, 0, "SkillFireBolt");
        Spell("SkillFlameBurst", "flame_burst", "화염 폭발", "화염마법사", 2, "광역형. 지정한 곳을 폭발시켜 주변 적에게 피해와 화상을 줍니다.", SoulDamageKind.Fire, 8, 1.1f, 22, 12, 1.3f, 2.3f, "SkillFireWall");
        Spell("SkillInferno", "inferno", "업화의 폭풍", "화염마법사", 3, "광역형. 넓은 지역을 거센 불길로 삼켜 오래 타오르는 화상을 남깁니다.", SoulDamageKind.Fire, 18, 1.8f, 36, 22, 2.2f, 3.2f, "SkillMeteor");
        Spell("SkillFrostTouch", "frost_touch", "서리의 손길", "빙결마법사", 1, "제어형. 냉기로 공격·이동 속도를 낮추고 15% 확률로 잠시 얼립니다.", SoulDamageKind.Cold, 2, .25f, 7, 5, .6f, .7f, "SkillFrostShard");
        Spell("SkillFrostNova", "frost_nova", "서리 파동", "빙결마법사", 2, "제어형. 넓은 냉기 파동으로 공·이속을 낮추고 각각 50% 확률로 빙결시킵니다.", SoulDamageKind.Cold, 4, .4f, 20, 14, 1.1f, 2.4f, "SkillFrostPrison");
        Spell("SkillHailBolt", "hail_bolt", "빙창 투사", "빙결마법사", 2, "공격형. 처음 닿는 적에게 높은 피해를 주는 얼음 창. 냉기와 12% 확률의 짧은 빙결을 남깁니다.", SoulDamageKind.Cold, 14, 1.8f, 18, 10, 1f, 0, "SkillIceLance");
        Spell("SkillGlacialCrush", "glacial_crush", "빙하 붕괴", "빙결마법사", 3, "공격형. 거대한 얼음 덩어리가 무너져 높은 광역 피해를 줍니다. 냉기와 18% 확률의 빙결을 남깁니다.", SoulDamageKind.Cold, 24, 2.8f, 36, 22, 2.1f, 2f, "SkillBlizzard");
        Spell("SkillHexBrand", "hex_brand", "쇠약의 낙인", "저주술사", 1, "적에게 약한 마력 피해와 쇠약을 남겨 공격력을 낮춥니다.", SoulDamageKind.Arcane, 2, .3f, 7, 6, .7f, .6f, "SkillCurseWeakness");
        Spell("SkillSilenceCurse", "silence_curse", "봉인의 저주", "저주술사", 2, "좁은 범위의 적에게 65% 확률로 침묵을 걸어 스킬 사용을 막습니다.", SoulDamageKind.Arcane, 0, 0, 16, 14, 1f, 1.2f, "SkillConfusion");
        Spell("SkillTerrorCurse", "terror_curse", "공포의 속삭임", "저주술사", 2, "주변 적의 정신을 흔들어 각각 60% 확률로 공포에 빠뜨립니다.", SoulDamageKind.Arcane, 0, 0, 20, 16, 1.2f, 2.2f, "SkillPetrifyGaze");
        Spell("SkillDoomField", "doom_field", "재앙의 결계", "저주술사", 3, "8초 동안 저주의 지대를 남깁니다. 안의 적에게 매초 피해와 쇠약을 주고 확률적으로 침묵시킵니다.", SoulDamageKind.Arcane, 1, .2f, 32, 24, 1.6f, 2.5f, "SkillCurseWeakness");
        S("SkillHexBrand").Status = Status(SoulStatus.Weaken, Value(.8f), Value(5));
        S("SkillSilenceCurse").Status = Status(SoulStatus.Silence, Value(.65f), Value(3));
        S("SkillTerrorCurse").Status = Status(SoulStatus.Fear, Value(.6f), Value(2.5f));
        S("SkillDoomField").Trigger = SoulTrigger.InRange;
        S("SkillDoomField").Field = SoulFieldKind.Hazard; S("SkillDoomField").AtTarget = true; S("SkillDoomField").Duration = Value(8);
        S("SkillDoomField").Status = Status(SoulStatus.Weaken, Value(.8f), Value(4));
        S("SkillDoomField").Extra = Status(SoulStatus.Silence, Value(.2f), Value(1.4f));

        void Assign(string job, int grade, params string[] files)
        {
            foreach (string file in files)
            {
                var skill = S(file);
                foreach (var form in new[] { skill, skill.UpgradeTo })
                {
                    if (form == null) continue;
                    form.OriginJob = job; form.RequiredJob = grade == 1 ? "" : job;
                    form.Grade = form.BookTier = grade; form.RequiredTalent = elemental;
                    EditorUtility.SetDirty(form);
                }
                spells.Add(skill);
            }
        }
        Assign("화염마법사", 1, "SkillFireBolt", "SkillFireEnchant", "SkillEmberArrow");
        Assign("화염마법사", 2, "SkillFireWall", "SkillBlazingArrow", "SkillFlameBurst");
        Assign("화염마법사", 3, "SkillMeteor", "SkillInferno");
        Assign("빙결마법사", 1, "SkillFrostShard", "SkillFrostEnchant", "SkillFrostTouch");
        Assign("빙결마법사", 2, "SkillFrostPrison", "SkillFrostNova", "SkillIceLance", "SkillHailBolt");
        Assign("빙결마법사", 3, "SkillBlizzard", "SkillGlacialCrush");
        Assign("저주술사", 1, "SkillCurseWeakness", "SkillHexBrand");
        Assign("저주술사", 2, "SkillConfusion", "SkillPetrifyGaze", "SkillSilenceCurse", "SkillTerrorCurse");
        Assign("저주술사", 3, "SkillDoomField");

        void Forms(string file, Action<SoulActiveSkillData> configure)
        {
            foreach (var form in new[] { S(file), S(file).UpgradeTo })
                if (form != null) { configure(form); Present(form); EditorUtility.SetDirty(form); }
        }
        foreach (string file in new[] { "SkillFireBolt", "SkillEmberArrow", "SkillBlazingArrow", "SkillFireWall", "SkillFlameBurst", "SkillMeteor", "SkillInferno" })
            Forms(file, s => { s.Status = Status(SoulStatus.Burn, Value(1), Value(s.Grade == 3 ? 6 : 4), Value(1, Term(StatType.Magic, s.Grade == 3 ? .2f : .12f))); });
        foreach (string file in new[] { "SkillFireBolt", "SkillEmberArrow", "SkillBlazingArrow" })
            Forms(file, s => { s.Trigger = SoulTrigger.Cast; s.ProjectileSpeed = 8; s.Radius = Value(); s.Burst = s.Line = false; s.Field = SoulFieldKind.None;
                s.Description = "단일 투사체. 벽이나 처음 닿은 적에서 멈추며, 명중한 적에게 화상을 입힙니다."; });
        Forms("SkillFireEnchant", s => s.Imbue = Status(SoulStatus.Burn, Value(.5f), Value(4), Value(1, Term(StatType.Magic, .12f))));
        void Frost(string file, float freeze, float duration)
            => Forms(file, s => { s.Status = Status(SoulStatus.Chill, Value(1), Value(4)); s.Extra = Status(SoulStatus.Freeze, Value(freeze), Value(duration)); });
        Frost("SkillFrostShard", .15f, .7f); Frost("SkillFrostTouch", .15f, .8f);
        Frost("SkillFrostNova", .5f, 1.5f); Frost("SkillFrostPrison", .65f, 2.2f); Frost("SkillBlizzard", .4f, 1.6f);
        Frost("SkillIceLance", .12f, .7f); Frost("SkillHailBolt", .12f, .7f); Frost("SkillGlacialCrush", .18f, 1f);
        Forms("SkillHailBolt", s => { s.Trigger = SoulTrigger.Cast; s.ProjectileSpeed = 7; });
        Forms("SkillIceLance", s => { float power = s.name.EndsWith("Plus") ? 1.6f : 1; s.Damage = Value(14 * power, Term(StatType.Magic, 1.8f * power)); s.Description = "공격형. 일직선의 적을 관통하는 강한 얼음 창. 냉기로 공·이속을 낮추며 12% 확률로 잠시 얼립니다."; });
        Forms("SkillFrostPrison", s => s.Description = "제어형. 냉기로 공·이속을 낮추고 65% 확률로 적을 빙결시킵니다.");
        Forms("SkillBlizzard", s => { float power = s.name.EndsWith("Plus") ? 1.6f : 1; s.Damage = Value(6 * power, Term(StatType.Magic, .7f * power)); s.Description = "제어형. 넓은 눈보라로 공·이속을 낮추고 각각 40% 확률로 빙결시킵니다."; });
        Forms("SkillFrostEnchant", s => { s.Imbue = Status(SoulStatus.Freeze, Value(.12f), Value(.7f)); s.Description = "동료의 무기에 냉기를 둘러 명중 시 12% 확률로 짧은 빙결을 겁니다."; });
        foreach (var spell in spells) { Present(spell); EditorUtility.SetDirty(spell); if (!TrainingActives.Contains(spell)) TrainingActives.Add(spell); }

        SoulMercenaryData Job(string file, string id, string job, string first)
            => Asset(file, (SoulMercenaryData t) => {
                EditorUtility.CopySerialized(Load<SoulMercenaryData>("MercenarySera"), t); t.name = file;
                t.Id = id; t.DisplayName = t.Job = job;
                t.ActiveSkills = new[] { S(first), S("ActionManaBreath"), S("ActionSpellFocus") };
            });
        var fire = Job("MercenaryFireMage", "fire_mage", "화염마법사", "SkillFireBolt");
        var frost = Job("MercenaryFrostMage", "frost_mage", "빙결마법사", "SkillFrostShard");
        var curse = Job("MercenaryHexMage", "hex_mage", "저주술사", "SkillHexBrand");
        var jobs = new[] { fire, frost, curse };
        var kits = new Dictionary<string, string[]> {
            { fire.Job, new[] { "SkillFireBolt", "SkillBlazingArrow", "SkillFireWall", "SkillFlameBurst", "SkillMeteor" } },
            { frost.Job, new[] { "SkillFrostShard", "SkillFrostNova", "SkillIceLance", "SkillFrostPrison", "SkillGlacialCrush" } },
            { curse.Job, new[] { "SkillHexBrand", "SkillCurseWeakness", "SkillSilenceCurse", "SkillConfusion", "SkillDoomField" } }
        };
        SoulRecruitData Apprentice(string file, string id, string name, SoulMercenaryData job)
            => Asset(file, (SoulRecruitData r) => {
                EditorUtility.CopySerialized(Load<SoulRecruitData>("Recruits/Recruit_organ"), r); r.name = file;
                r.Id = id; r.DisplayName = name; r.Template = job; r.Rarity = SoulStyleRarity.Normal; r.Founder = false;
                r.Title = job.Job; r.Concept = job.Job + "의 기본 주문과 전문 주문을 익힌 용병입니다.";
            });
        var apprentices = new[] {
            Apprentice("RecruitFireApprentice", "fire_apprentice", "카엘라", fire),
            Apprentice("RecruitFrostApprentice", "frost_apprentice", "벨로아", frost),
            Apprentice("RecruitHexApprentice", "hex_apprentice", "네르칸", curse)
        };
        foreach (var recruit in All<SoulRecruitData>())
        {
            if (recruit.Id == "bella" || recruit.Id == "pipi" || recruit.Id == "isolde") recruit.Template = fire;
            if (recruit.Id == "isolde") recruit.Concept = "타고난 마력으로 거대한 화염과 운석을 다루는 화염마법사입니다.";
            if (recruit.Id == "aidan") recruit.Template = frost;
            if (recruit.Id == "morgan" || recruit.Id == "sylvia") recruit.Template = curse;
            if (kits.TryGetValue(recruit.Job, out var files))
            {
                int count = recruit.Rarity == SoulStyleRarity.Normal ? 2 : recruit.Rarity == SoulStyleRarity.Special ? 4 : 5;
                var kit = new List<SoulActiveSkillData>();
                for (int i = 0; i < count; i++) kit.Add(S(files[i]));
                recruit.Actives = kit.ToArray();
            }
            else if (recruit.Job == "마법사")
            {
                var kit = new List<SoulActiveSkillData>(recruit.Actives);
                kit.RemoveAll(s => s != null && s.JobOnly && s.RequiredJob != recruit.Job);
                foreach (string file in new[] { "SkillManaBolt", "SkillManaShield", "SkillChainLightning", "SkillGravityWell", "SkillArcaneBurst", "SkillThunderStrike" })
                    if (kit.FindAll(s => s != null && s.Motion == null).Count < KitRange(recruit.Job, recruit.Rarity).fewest && !kit.Contains(S(file))) kit.Add(S(file));
                recruit.Actives = kit.ToArray();
            }
            EditorUtility.SetDirty(recruit);
        }
        foreach (var dungeon in All<SoulDungeonData>())
        {
            var books = new List<SoulActiveSkillData>(dungeon.SkillBooks);
            foreach (var spell in spells) if (!books.Contains(spell)) books.Add(spell);
            dungeon.SkillBooks = books.ToArray(); EditorUtility.SetDirty(dungeon);
        }
        foreach (var village in All<SoulVillageData>())
        {
            var templates = new List<SoulMercenaryData>(village.HireTemplates);
            foreach (var job in jobs) if (!templates.Contains(job)) templates.Add(job);
            village.HireTemplates = templates.ToArray(); village.AllMercenaries = All<SoulMercenaryData>();
            var recruits = new List<SoulRecruitData>(village.Recruits);
            foreach (var apprentice in apprentices) if (!recruits.Contains(apprentice)) recruits.Add(apprentice);
            village.Recruits = recruits.ToArray(); village.AllSkills = All<SoulActiveSkillData>();
            var pool = new List<SoulActiveSkillData>(village.TrainingActives);
            foreach (var spell in spells) if (!pool.Contains(spell)) pool.Add(spell);
            village.TrainingActives = pool.ToArray(); EditorUtility.SetDirty(village);
        }
        ApplyCastTweens();
        AssetDatabase.SaveAssets();
        Debug.Log("Mage specializations applied: fire, frost, curses; 12 new spells and three hireable jobs.");
    }
}
