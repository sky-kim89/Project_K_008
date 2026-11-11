using System;
using SoulMercenaries;
using UnityEditor;
using UnityEngine;

public static partial class SoulMercenariesContentCreator
{
    [MenuItem(ProjectKMenu.SoulDev + "마법사 전문 직업 검증")]
    public static void ValidateMageSpecializations()
    {
        T Load<T>(string file) where T : UnityEngine.Object => AssetDatabase.LoadAssetAtPath<T>(DataPath + "/" + file + ".asset");
        var village = Load<SoulVillageData>("Village");
        var rules = village.StatRules;
        foreach (string job in new[] { "화염마법사", "빙결마법사", "저주술사" })
        {
            Require(Array.Exists(village.HireTemplates, t => t.Job == job) && Array.Exists(village.Recruits, r => r.Job == job && !r.Founder), job + " is hireable");
            int count = 0;
            foreach (var skill in village.TrainingActives)
            {
                if (skill.OriginJob != job) continue;
                count++;
                Require(Array.IndexOf(village.Dungeon.SkillBooks, skill) >= 0, skill.name + " has a book");
                Require(skill.Grade == 1 ? !skill.JobOnly : skill.RequiredJob == job, skill.name + " access rules");
            }
            Require(count >= 7, job + " has basic and specialized spells");
        }
        foreach (var recruit in village.Recruits)
        {
            foreach (var skill in recruit.Actives)
                Require(skill == null || !skill.JobOnly || skill.RequiredJob == recruit.Job, recruit.Id + " starts with usable job skills");
            Require(Array.FindAll(village.Recruits, r => r.DisplayName == recruit.DisplayName).Length == 1, recruit.DisplayName + " remains unique");
        }

        var arenas = new System.Collections.Generic.List<SoulDungeonData>();
        SoulDungeonSession Arena(bool wall = false)
        {
            var data = ScriptableObject.CreateInstance<SoulDungeonData>();
            arenas.Add(data);
            var rows = new string[14];
            for (int y = 0; y < rows.Length; y++) rows[y] = y == 0 || y == 13 ? "####################" : wall ? "#......#...........#" : "#..................#";
            data.MapRows = string.Join("\n", rows); data.PartyStart = new Vector2Int(4, 7); data.Exit = new Vector2Int(18, 12);
            data.BossGatesExit = false;
            var mob = Load<SoulMonsterData>("MonsterGoblinWarrior");
            data.Monsters = wall
                ? new[] { new SoulMonsterSpawn { Monster = mob, Cell = new Vector2Int(9, 7) } }
                : new[] { new SoulMonsterSpawn { Monster = mob, Cell = new Vector2Int(6, 7) }, new SoulMonsterSpawn { Monster = mob, Cell = new Vector2Int(9, 7) } };
            var arena = new SoulDungeonSession(data, rules, new[] { Load<SoulMercenaryData>("MercenaryFireMage") }, 17) { AutoExplore = false };
            foreach (var foe in arena.Monsters) {
                foe.Stats.Combat.Add(StatType.MaxHp, 10000 - foe.Stats.Total(StatType.MaxHp), "mage_test");
                foe.Stats.Combat.Add(StatType.HpRegen, -foe.Stats.Total(StatType.HpRegen), "mage_test");
                foe.Hp = 10000; foe.Statuses.Add(new SoulStatusState { Kind = SoulStatus.Stun, Remaining = 999 });
            }
            arena.Mercenaries[0].Position = arena.Map.Center(new Vector2Int(4, 7));
            return arena;
        }
        void CastAndHold(SoulDungeonSession arena, SoulActiveSkillData spell, SoulCombatant target)
        {
            var hero = arena.Mercenaries[0]; hero.Mp = 1000;
            arena.CastSkill(hero, target, spell, out bool cast);
            Require(cast, spell.name + " starts");
            hero.Statuses.Add(new SoulStatusState { Kind = SoulStatus.Stun, Remaining = 999 });
        }
        void Advance(SoulDungeonSession arena, int ticks) { for (int i = 0; i < ticks; i++) arena.Tick(.05f); }

        var shot = Arena();
        var front = shot.Monsters[0]; var aimed = shot.Monsters[1];
        CastAndHold(shot, Load<SoulActiveSkillData>("SkillBlazingArrow"), aimed);
        Require(front.Hp == 10000 && aimed.Hp == 10000 && shot.SkillProjectiles.Count == 1, "projectile deals no damage before flight");
        Advance(shot, 40);
        Require(front.Hp < 10000 && front.Has(SoulStatus.Burn) && aimed.Hp == 10000 && shot.SkillProjectiles.Count == 0, "fire projectile hits the first enemy only and burns it");
        var blocked = Arena(true);
        CastAndHold(blocked, Load<SoulActiveSkillData>("SkillBlazingArrow"), blocked.Monsters[0]);
        Advance(blocked, 40);
        Require(blocked.Monsters[0].Hp == 10000 && blocked.SkillProjectiles.Count == 0, "wall blocks a projectile before the target");
        Require(Mathf.Approximately(SoulDungeonSession.ProjectileContact(Vector2.zero, Vector2.right, new Vector2(3, 0), .5f), 2.5f)
            && float.IsPositiveInfinity(SoulDungeonSession.ProjectileContact(Vector2.zero, Vector2.right, new Vector2(3, 2), .5f)), "swept contact handles fast hits and off-path enemies");
        var area = Arena();
        area.Monsters[1].Position = area.Monsters[0].Position + Vector2.up * .8f;
        CastAndHold(area, Load<SoulActiveSkillData>("SkillFlameBurst"), area.Monsters[0]);
        Advance(area, 30);
        Require(area.Monsters.TrueForAll(m => m.Hp < 10000 && m.Has(SoulStatus.Burn)), "fire area spell hits and burns multiple enemies");
        var automatic = Arena();
        for (int i = 0; i < 120 && automatic.SkillProjectiles.Count == 0; i++) automatic.Tick(.05f);
        Require(automatic.SkillProjectiles.Count > 0, "a fire mage chooses projectile spells during normal combat AI");

        var ice = Load<SoulActiveSkillData>("SkillFrostNova");
        var damageIce = Load<SoulActiveSkillData>("SkillGlacialCrush");
        Require(damageIce.Damage.Evaluate(shot.Mercenaries[0].Stats.Combat) > ice.Damage.Evaluate(shot.Mercenaries[0].Stats.Combat) * 2, "ice damage role is substantially stronger than control role");
        front.Statuses.Clear(); front.StatusImmunity.Clear();
        float speed = SoulCombat.MoveSpeed(front), action = SoulCombat.ActionSpeed(front);
        Require(SoulCombat.ApplyStatus(front, SoulStatus.Chill, 1, 4, 0, new System.Random(1)), "chill applies");
        Require(SoulCombat.MoveSpeed(front) < speed && SoulCombat.ActionSpeed(front) < action, "chill slows both movement and attacks");
        int frozen = 0; var random = new System.Random(23);
        for (int i = 0; i < 200; i++)
        {
            front.Statuses.Clear(); front.StatusImmunity.Clear();
            if (SoulCombat.ApplyStatus(front, ice.Extra.Kind, ice.Extra.Chance.Evaluate(shot.Mercenaries[0].Stats.Combat), 1.5f, 0, random)) frozen++;
        }
        Require(frozen > 20 && frozen < 180, "ice freezes probabilistically rather than always");
        Require(Load<SoulActiveSkillData>("SkillSilenceCurse").Status.Kind == SoulStatus.Silence
            && Load<SoulActiveSkillData>("SkillTerrorCurse").Status.Kind == SoulStatus.Fear
            && Load<SoulActiveSkillData>("SkillDoomField").Field == SoulFieldKind.Hazard, "curse specialist has silence, fear and a persistent curse");
        var aidan = Array.Find(village.Recruits, r => r.Id == "aidan");
        var saved = SoulHireOffer.Of(aidan, 0, 2).Make(rules, "old_ice_mage");
        Require(SoulCampaign.CanLearn(saved, Load<SoulActiveSkillData>("SkillEmberArrow"))
            && !SoulCampaign.OwnJobSkill(saved, Load<SoulActiveSkillData>("SkillEmberArrow"))
            && !SoulCampaign.CanLearn(saved, Load<SoulActiveSkillData>("SkillBlazingArrow")), "specialists can borrow other-job basics but not exclusive spells");
        saved.Job = "마법사"; saved.LearnSkill(Load<SoulActiveSkillData>("SkillWarCry"));
        Require(SoulHireStyles.CatchUp(saved) && saved.Job == "빙결마법사" && saved.LearnedActives.Contains(Load<SoulActiveSkillData>("SkillWarCry")), "old specialist save keeps learned skills and receives the new job");
        foreach (var data in arenas) UnityEngine.Object.DestroyImmediate(data);
        Debug.Log("Mage checks passed: first collision, wall blocking, area burns, chill, probabilistic freeze, curses, hiring and save migration.");
    }
}
