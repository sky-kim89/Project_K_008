using System;
using System.Collections.Generic;
using SoulMercenaries;
using UnityEditor;
using UnityEngine;

public static partial class SoulMercenariesContentCreator
{
    // Called after Talentize and the book upgrades, so rebuilding content keeps the same classification.
    [MenuItem(ProjectKMenu.SoulDev + "직업 스킬 분류 적용")]
    public static void ApplySkillCatalog()
    {
        SoulActiveSkillData S(string file) => AssetDatabase.LoadAssetAtPath<SoulActiveSkillData>(DataPath + "/" + file + ".asset");
        var books = new List<SoulActiveSkillData>();
        var actives = new List<SoulActiveSkillData>();
        var passives = new List<SoulPassiveSkillData>();

        void Skills(string job, int grade, params string[] files)
        {
            foreach (string file in files)
            {
                var skill = S(file);
                if (skill == null) throw new Exception("Missing job skill: " + file);
                foreach (var form in new[] { skill })
                {
                    form.OriginJob = job;
                    form.RequiredJob = grade == 1 ? "" : job;
                    form.Grade = grade;
                    form.BookTier = grade;
                    EditorUtility.SetDirty(form);
                }
                if (!skill.Basic) { books.Add(skill); actives.Add(skill); }
            }
        }

        void Passives(string job, params string[] files)
        {
            foreach (string file in files)
            {
                var passive = AssetDatabase.LoadAssetAtPath<SoulPassiveSkillData>(DataPath + "/" + file + ".asset");
                if (passive == null) throw new Exception("Missing job passive: " + file);
                passive.OriginJob = job; passive.RequiredJob = ""; passive.Grade = 1;
                passives.Add(passive); EditorUtility.SetDirty(passive);
            }
        }

        // A shot that creates distance, and a scouting signal that helps the whole party withdraw.
        Asset("SkillRecoilShot", (SoulActiveSkillData item) =>
        {
            EditorUtility.CopySerialized(S("SkillQuickShot"), item); item.name = "SkillRecoilShot";
            item.SoulId = "recoil_shot"; item.SkillName = "반동 사격";
            item.Icon = IconSprite("skill:recoil_shot");
            item.Description = "화살로 적을 밀쳐 내며 뒤로 물러나 거리를 벌립니다.";
            item.Knockback = 1.2f; item.Retreat = 1.5f; item.Cooldown = 12; item.CastTime = .6f;
            item.Damage = Value(4, Term(StatType.Agility, .8f));
            item.Costs = new[] { new SoulResourceCost { Resource = SoulResource.Stamina, Amount = 10 } };
        });
        Asset("SkillRallySignal", (SoulActiveSkillData item) =>
        {
            EditorUtility.CopySerialized(S("SkillWarCry"), item); item.name = "SkillRallySignal";
            item.SoulId = "rally_signal"; item.SkillName = "퇴로의 신호";
            item.Icon = IconSprite("skill:rally_signal");
            item.Description = "주변 동료에게 안전한 길을 알려 잠시 이동 속도와 회피를 높입니다.";
            item.Radius = Value(5); item.Duration = Value(6); item.Cooldown = 24;
            item.SelfBuffs = new[] {
                new SoulBuffEffect { Stat = StatType.MoveSpeed, Amount = Value(.3f) },
                new SoulBuffEffect { Stat = StatType.Evasion, Amount = Value(.1f) }
            };
            item.RequiredTalent = AssetDatabase.LoadAssetAtPath<SoulTalentData>(DataPath + "/TalentScout.asset");
        });

        Skills("검사", 1, "ActionAnkleStrike", "ActionWhirl");
        Skills("검사", 2, "SkillIssen", "SkillExecution");
        Skills("검사", 3, "SkillHeavenBlade");
        Skills("수호자", 1, "ActionCharge", "ActionTaunt", "SkillTaunt", "SkillGroundSlam", "SkillLeapShockwave"); // (중병기술: the guardian's)
        Skills("수호자", 2, "SkillGuardianCry", "SkillIronWall");
        Skills("수호자", 3, "SkillBastion");
        Skills("투사", 1, "ActionKick", "ActionRake", "ActionKihap", "SkillRageCharge");
        Skills("투사", 2, "SkillRoar", "SkillFrenzy");
        Skills("투사", 3, "SkillPackCall");
        Skills("궁수", 1, "SkillQuickShot", "SkillPinShot", "SkillAlertShot");
        Skills("궁수", 2, "SkillAimedShot", "SkillRecoilShot");
        Skills("궁수", 3, "SkillArrowRain");
        Skills("길잡이", 1, "ActionThrowingKnife", "ActionPoisonArrow", "SkillSmokeBomb", "SkillTrap");
        Skills("길잡이", 2, "SkillPiercingShot", "SkillRallySignal");
        Skills("길잡이", 3, "SkillShortcut");
        Skills("마법사", 1, "SkillFireBolt", "SkillFrostShard", "SkillManaBolt", "SkillFireEnchant", "SkillFrostEnchant", "SkillHaste", "SkillSlow", "SkillCurseWeakness", "ActionManaBreath", "ActionSpellFocus");
        Skills("마법사", 2, "SkillFrostPrison", "SkillConfusion", "SkillManaShield", "SkillIceLance", "SkillFireWall", "SkillChainLightning", "SkillPetrifyGaze", "SkillGravityWell");
        Skills("마법사", 3, "SkillBlizzard", "SkillArcaneBurst", "SkillThunderStrike", "SkillMeteor");
        Skills("성직자", 1, "SkillHolyTouch", "ActionPrayer", "SkillWardPrayer", "SkillConsecrate");
        Skills("성직자", 2, "SkillHealingLight", "SkillPrayer", "SkillJudgment", "SkillPurify", "SkillLifeBlessing", "SkillHolyShield", "SkillRenewalVow");
        Skills("성직자", 3, "SkillSacrifice", "SkillSanctuary", "SkillBlessedRain", "SkillResurrection", "SkillMiracle");
        Skills("소환사", 1, "ActionNatureCommunion", "SkillSummonFire");
        Skills("소환사", 2, "SkillSummonFrost", "SkillSummonWind");
        Skills("소환사", 3, "SkillSummonLight");
        // 공통 스킬: no job, offered on any level-up (SoulCampaign.CommonSkill)
        Skills("", 1, "SkillWarCry", "SkillBattleFocus", "ActionEncourage", "ActionFirstAid", "ActionSecondWind", "ActionCatchBreath", "ActionSprint", "ActionApplyPoison",
            "ActionDoubleThrust");
        Skills(AssassinJob, 2, "ActionAmbush"); // 암습: the 암살자's own (user 2026-12-13; was common)
        // A simple trap is transferable; 탐색술 itself is a job-only talent.
        S("SkillTrap").RequiredTalent = null;
        Passives("검사", "PassiveActionComboFinish", "PassiveActionRollSlash");
        Passives("수호자", "PassiveActionGuardThrust");
        Passives("투사", "PassiveActionEvadeFollowup");

        foreach (var skill in actives) if (!TrainingActives.Contains(skill)) TrainingActives.Add(skill);
        foreach (var passive in passives) if (!TrainingPassives.Contains(passive)) TrainingPassives.Add(passive);
        foreach (var dungeon in All<SoulDungeonData>())
        {
            var pool = new List<SoulActiveSkillData>(dungeon.SkillBooks ?? Array.Empty<SoulActiveSkillData>());
            foreach (var book in books) if (!pool.Contains(book)) pool.Add(book);
            dungeon.SkillBooks = pool.ToArray(); EditorUtility.SetDirty(dungeon);
        }
        foreach (var village in All<SoulVillageData>())
        {
            var pool = new List<SoulActiveSkillData>(village.TrainingActives);
            foreach (var skill in actives) if (!pool.Contains(skill)) pool.Add(skill);
            village.TrainingActives = pool.ToArray();
            var passivePool = new List<SoulPassiveSkillData>(village.TrainingPassives);
            foreach (var passive in passives) if (!passivePool.Contains(passive)) passivePool.Add(passive);
            village.TrainingPassives = passivePool.ToArray();
            village.AllSkills = All<SoulActiveSkillData>(); EditorUtility.SetDirty(village);
        }
        ApplyMageSpecializations();
        ApplyWeaponJobs();
        ApplyNecromancer();
        ApplyRosterExpansion();
        ApplyNewJobs();
        ApplyUltimates();
        ApplySkillDeal();
        ApplyGoldRush();
        RemoveStyleSkills();
        ApplyDescriptions();
        ApplyCastTweens();
        ApplyBalance1213();
        AssetDatabase.SaveAssets();
        Debug.Log($"Job skill catalog applied: {actives.Count} active skills, {passives.Count} passive skills.");
    }

    [MenuItem(ProjectKMenu.SoulDev + "직업 스킬 분류 검증")]
    public static void ValidateSkillCatalog()
    {
        T Load<T>(string file) where T : UnityEngine.Object => AssetDatabase.LoadAssetAtPath<T>(DataPath + "/" + file + ".asset");
        var village = Load<SoulVillageData>("Village");
        var rules = Load<SoulStatRules>("StatRules");
        var skills = All<SoulActiveSkillData>();
        foreach (string job in new[] { "검사", "수호자", "투사", "궁수", "길잡이", "마법사", "성직자", "소환사", "화염마법사", "빙결마법사", "저주술사", LancerJob, AssassinJob, NecromancerJob, PaladinJob, SpellbladeJob, DragoonJob, SoulbinderJob })
        {
            int lower = 0, exclusive = 0;
            foreach (var skill in skills)
            {
                if (skill.OriginJob != job || skill.Basic || skill.name.EndsWith("Plus")) continue;
                if (skill.Grade == 1) { lower++; Require(!skill.JobOnly, skill.name + " is transferable"); }
                else { exclusive++; Require(skill.RequiredJob == job, skill.name + " is exclusive"); }
                Require(skill.HasEffect() && skill.Icon != null, skill.name + " has an effect and icon");
                Require(Array.IndexOf(village.TrainingActives, skill) >= 0 && (skill.Ultimate || Array.IndexOf(village.Dungeon.SkillBooks, skill) >= 0), skill.name + " is obtainable");
            }
            Require(lower >= 2 && exclusive >= 3, $"{job}: {lower} lower skills, {exclusive} exclusive skills");
        }

        var campaign = new SoulCampaign(village, 41);
        var hero = campaign.Roster[0];
        hero.Job = "검사";
        hero.GrantTalent(Load<SoulTalentData>("TalentArchery"), 1);
        hero.Equipment.Clear();
        hero.Equipment.Add(new SoulItem(Load<SoulEquipmentData>("EquipmentShortBow"), 1));
        hero.Rebuild(rules);
        var lowerShot = Load<SoulActiveSkillData>("SkillQuickShot");
        var exclusiveShot = Load<SoulActiveSkillData>("SkillAimedShot");
        hero.StartingActives.Remove(lowerShot); hero.LearnedActives.Remove(lowerShot);
        Require(SoulCampaign.CanLearn(hero, lowerShot) && !SoulCampaign.OwnJobSkill(hero, lowerShot), "other-job lower skill: learnable outside level-ups");
        Require(!SoulCampaign.CanLearn(hero, exclusiveShot) && hero.SkillBlock(exclusiveShot) != null, "other-job exclusive skill: cannot learn or use");
        campaign.Levels[SoulBuildingKind.Library] = 3;
        campaign.Books.Add(lowerShot);
        Require(campaign.UseBook(hero, lowerShot, out _), "other-job lower skill is learned from its book");
        Require(hero.SkillBlock(lowerShot) == null, "other-job lower skill works with the required talent and weapon");
        campaign.Books.Add(lowerShot);
        Require(campaign.UseBook(hero, lowerShot, out _) && SoulCampaign.HeroSkillLevel(hero, lowerShot) == 2, "other-job lower skill levels through books");
        hero.AddExperience(hero.ExperienceToNext, rules);
        var stale = new SoulLevelOption { Kind = SoulLevelPick.SkillLevel, Skill = lowerShot };
        hero.LevelOffer.Clear(); hero.LevelOffer.Add(stale);
        Require(!campaign.ChooseLevel(hero, stale) && hero.PendingLevels > 0, "a saved cross-job level card is rejected without spending a level");
        bool ownSkillOffered = false;
        for (int i = 0; i < 80; i++)
        {
            hero.LevelOffer.Clear();
            foreach (var card in campaign.LevelOffer(hero))
            {
                if (card.Skill != null) { Require(campaign.LevelSkill(hero, card.Skill), "level cards only contain own-job and common skills"); ownSkillOffered |= SoulCampaign.OwnJobSkill(hero, card.Skill); }
                if (card.Passive != null) Require(campaign.LevelSkill(hero, card.Passive), "level cards only contain own-job and common passives");
            }
        }
        Require(ownSkillOffered, "own-job skills appear on level-up");
        Debug.Log("Skill catalog checks passed: eighteen jobs, book learning and level-up isolation.");
    }
}
