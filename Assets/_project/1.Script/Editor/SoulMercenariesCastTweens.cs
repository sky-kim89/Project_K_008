using System;
using SoulMercenaries;
using UnityEditor;
using UnityEngine;

public static partial class SoulMercenariesContentCreator
{
    static void ConfigureSkillMovement()
    {
        foreach (string file in new[] { "SkillIssen", "SkillRageCharge", "ActionCharge" })
        {
            var skill = AssetDatabase.LoadAssetAtPath<SoulActiveSkillData>(DataPath + "/" + file + ".asset");
            float distance = file == "SkillRageCharge" ? 1.25f : 1.1f;
            if (skill == null || Mathf.Approximately(skill.Advance, distance)) continue;
            skill.Advance = distance;
            EditorUtility.SetDirty(skill);
        }
    }

    [MenuItem(ProjectKMenu.SoulDev + "스킬 캐릭터 트윈 적용")]
    public static void ApplyCastTweens()
    {
        ConfigureSkillMovement();
        int added = 0;
        foreach (var skill in All<SoulActiveSkillData>())
        {
            var data = skill.CastTween ?? (skill.CastTween = new SoulCastTween());
            if (data.Style != SoulTweenStyle.Auto || SoulCastTween.ValidKeys(data.Keys)) continue;
            data.Style = SoulCastTween.For(skill);
            data.Strength = skill.Basic ? .3f : Mathf.Clamp(.85f + skill.Grade * .06f, .85f, 1.2f);
            if (skill.name.StartsWith("SkillIssen")) { data.Strength = 1.7f; data.Duration = .5f; }
            else if (skill.name.StartsWith("SkillHeavenBlade")) { data.Strength = 1.65f; data.Duration = .6f; }
            else if (skill.name.StartsWith("SkillGroundSlam")) { data.Strength = 1.45f; data.Duration = .58f; }
            else if (skill.LeapToTarget) { data.Strength = 1.6f; data.Duration = .72f; }
            else if (skill.name == "SkillRecoilShot") { data.Strength = 1.35f; data.Duration = .48f; }
            else if (skill.name.StartsWith("SkillMeteor") || skill.name.StartsWith("SkillMiracle")) { data.Strength = 1.45f; data.Duration = .65f; }
            else if (skill.name.StartsWith("SkillAimedShot") || skill.name == "SkillBlazingArrow") data.Duration = .6f;
            EditorUtility.SetDirty(skill); added++;
        }
        AssetDatabase.SaveAssets();
        Debug.Log($"Cast tweens configured: {added} skills updated; Auto remains available for future skills.");
    }

    [MenuItem(ProjectKMenu.SoulDev + "스킬 캐릭터 트윈 검증")]
    public static void ValidateCastTweens()
    {
        T Load<T>(string file) where T : UnityEngine.Object => AssetDatabase.LoadAssetAtPath<T>(DataPath + "/" + file + ".asset");
        int count = 0;
        var player = new SoulCastTweenPlayer();
        foreach (var skill in All<SoulActiveSkillData>())
        {
            Require(skill.CastTween != null, skill.name + " has tween data");
            if (skill.CastTween.Style == SoulTweenStyle.None) continue;
            Require(SoulCastTween.ValidKeys(skill.CastTween.ResolvedKeys(skill)), skill.name + " has a valid timeline");
            player.Begin(skill.CastTween, skill, Vector2.left, 1);
            for (int i = 0; i < 100; i++)
            {
                player.Tick(.02f);
                Require(player.Pose.Scale.x > 0 && player.Pose.Scale.y > 0, skill.name + " keeps a positive scale");
            }
            Require(!player.Active && player.Pose.Offset == Vector2.zero && player.Pose.Height == 0 && player.Pose.Scale == Vector2.one, skill.name + " returns exactly to neutral");
            count++;
        }
        var leap = Load<SoulActiveSkillData>("SkillLeapShockwave");
        var issen = Load<SoulActiveSkillData>("SkillIssen");
        player.Begin(leap.CastTween, leap, Vector2.right, 1);
        float high = 0;
        for (int i = 0; i < 80; i++) { player.Tick(.01f); high = Mathf.Max(high, player.Pose.Height); }
        Require(high > 1, "leap shockwave has a substantial visual jump");
        player.Begin(issen.CastTween, issen, Vector2.right, 1);
        float forward = 0;
        for (int i = 0; i < 80; i++) { player.Tick(.01f); forward = Mathf.Max(forward, player.Pose.Offset.x); }
        Require(forward > .6f, "issen has a substantial forward flourish");
        player.Begin(issen.CastTween, issen, Vector2.left, 1, true, .2f);
        player.Tick(2);
        Require(player.Waiting && player.Active && player.Facing == -1, "windup holds its prepared pose and mirrors left");
        var held = player.Pose;
        player.Tick(0);
        Require(player.Pose.Offset == held.Offset && player.Pose.Angle == held.Angle, "paused time does not advance the motion");
        player.ReleaseNow(); player.Tick(2);
        Require(!player.Active && player.Pose.Angle == 0, "release finishes and resets");
        var future = ScriptableObject.CreateInstance<SoulActiveSkillData>();
        future.Animation = SoulSkillAnim.Shot;
        Require(future.CastTween.Style == SoulTweenStyle.Auto && SoulCastTween.ValidKeys(future.CastTween.ResolvedKeys(future)), "a newly authored skill has an automatic tween without a rebuild");
        future.CastTween.Style = SoulTweenStyle.None;
        player.Begin(future.CastTween, future, Vector2.right, 1);
        Require(!player.Active, "None explicitly disables the tween");
        UnityEngine.Object.DestroyImmediate(future);
        var authored = issen.CastTween;
        Asset(issen.name, (SoulActiveSkillData s) => s.CastTween = new SoulCastTween());
        Require(ReferenceEquals(issen.CastTween, authored), "content factories preserve a skill's authored tween");

        var rules = Load<SoulStatRules>("StatRules");
        var hero = SoulDungeonSession.RecruitOne(Load<SoulMercenaryData>("MercenaryRia"), rules, "tween_view_check");
        var host = new GameObject("TweenViewCheck");
        try
        {
            var view = SoulUnitView.Create(hero, AssetDatabase.LoadAssetAtPath<GameObject>(UnitPrefabPath), host.transform);
            var root = view.transform.Find("CastTween");
            Vector2 position = hero.Position; float hp = hero.Hp;
            view.BeginCastTween(leap, null, null);
            for (int i = 0; i < 100 && root.localPosition.y <= 1; i++) view.TickCastTween(.01f);
            Require(root.localPosition.y > 1 && hero.Position == position && hero.Hp == hp, "view motion lifts the character without moving its combat position or changing HP");
            var pose = root.localPosition;
            view.ApplyLook(true);
            Require(root.localPosition == pose, "body appearance and facing do not overwrite the tween parent");
            Require(view.BodyAnchor == root && view.BodyPosition.y > view.transform.position.y + 1, "body-attached effects follow the raised tween anchor");
            view.PlayHit();
            Require(root.localPosition == Vector3.zero && root.localScale == Vector3.one && root.localRotation == Quaternion.identity, "taking a hit cancels and restores the tween");
            view.BeginCastTween(issen, null, null, .2f); view.TickCastTween(.1f);
            view.BeginCastTween(issen, null, null); // duplicate cast-start feed
            Require(view.ReleaseCastTween(issen), "one release completes a prepared cast without a duplicate restart");
            view.SetHidden(true);
            Require(root.localPosition == Vector3.zero && !view.ReleaseCastTween(issen), "fog visibility cancels the pending tween");
        }
        finally { UnityEngine.Object.DestroyImmediate(host); }
        Debug.Log($"Cast tween checks passed: {count} skills, auto defaults, windup/release, mirroring, reset, interruption and real view composition.");
    }

    [MenuItem(ProjectKMenu.SoulDev + "스킬 이동 검증")]
    public static void ValidateSkillMovement()
    {
        T Load<T>(string file) where T : UnityEngine.Object => AssetDatabase.LoadAssetAtPath<T>(DataPath + "/" + file + ".asset");
        var rules = Load<SoulStatRules>("StatRules");
        var arenas = new System.Collections.Generic.List<SoulDungeonData>();
        SoulDungeonSession Arena(bool wall = false, bool blocker = false)
        {
            var data = ScriptableObject.CreateInstance<SoulDungeonData>(); arenas.Add(data);
            var rows = new string[14];
            for (int y = 0; y < rows.Length; y++) rows[y] = y == 0 || y == 13 ? "####################" : wall ? "#.......#..........#" : "#..................#";
            data.MapRows = string.Join("\n", rows); data.PartyStart = new Vector2Int(7, 7); data.Exit = new Vector2Int(18, 12); data.BossGatesExit = false;
            var mob = Load<SoulMonsterData>("MonsterGoblinWarrior");
            data.Monsters = blocker
                ? new[] { new SoulMonsterSpawn { Monster = mob, Cell = new Vector2Int(9, 7) }, new SoulMonsterSpawn { Monster = mob, Cell = new Vector2Int(8, 7) } }
                : new[] { new SoulMonsterSpawn { Monster = mob, Cell = new Vector2Int(9, 7) } };
            var arena = new SoulDungeonSession(data, rules, new[] { Load<SoulMercenaryData>("MercenaryRia") }, 17) { AutoExplore = false };
            foreach (var foe in arena.Monsters)
            {
                foe.Stats.Combat.Add(StatType.MaxHp, 10000 - foe.Stats.Total(StatType.MaxHp), "movement_test"); foe.Hp = 10000;
                foe.Stats.Combat.Add(StatType.HpRegen, -foe.Stats.Total(StatType.HpRegen), "movement_test");
                foe.Statuses.Add(new SoulStatusState { Kind = SoulStatus.Stun, Remaining = 999 });
            }
            var hero = arena.Mercenaries[0]; hero.Position = arena.Map.Center(new Vector2Int(7, 7)); hero.Mp = hero.Stamina = 1000;
            return arena;
        }
        void Land(SoulDungeonSession arena)
        {
            var tell = arena.Telegraphs.Find(t => !t.Struck);
            Require(tell != null, "advance has a windup");
            arena.Mercenaries[0].Cooldown = 99;
            for (int i = 0; i < 100 && !tell.Struck; i++) arena.Tick(.05f);
            Require(tell.Struck, "advance reaches its release");
        }
        var host = new GameObject("MovementViewCheck");
        try
        {
            foreach (string file in new[] { "SkillIssen", "SkillIssenPlus", "SkillRageCharge", "SkillRageChargePlus" })
            {
                var arena = Arena(); var hero = arena.Mercenaries[0]; var target = arena.Monsters[0]; var skill = Load<SoulActiveSkillData>(file);
                hero.Job = skill.RequiredJob;
                // These checks exercise movement, independently of the weapon/talent unlock requirements.
                var check = UnityEngine.Object.Instantiate(skill); check.RequiredTalent = null; check.Weapons = Array.Empty<string>();
                try
                {
                    Vector2 start = hero.Position;
                    target.Position = start + Vector2.right * Mathf.Min(2, SoulSkillUsePolicy.Range(hero, check) - .1f);
                    arena.CastSkill(hero, target, check, out bool cast);
                    Require(cast && skill.Advance > 0 && hero.Position == start, file + " commits without moving before windup");
                    Land(arena);
                    Vector2 end = hero.Position;
                    Require(end.x > start.x + .2f && end.x <= start.x + skill.Advance + .001f, file + " advances on the map");
                    Require(arena.Map.Clear(end, hero.Stats.Radius) && Vector2.Distance(end, target.Position) >= hero.Stats.Radius + target.Stats.Radius, file + " stops before the target body");
                    for (int i = 0; i < 20; i++) arena.Tick(.05f);
                    Require(Vector2.Distance(hero.Position, end) < .001f, file + " stays at its destination");
                }
                finally { UnityEngine.Object.DestroyImmediate(check); }
            }
            var issen = Load<SoulActiveSkillData>("SkillIssen");
            foreach (bool wall in new[] { true, false })
            {
                var arena = Arena(wall, !wall); var hero = arena.Mercenaries[0]; var target = arena.Monsters[0];
                arena.CastSkill(hero, target, issen, out bool cast); Require(cast, "blocked advance commits"); Land(arena);
                Require(hero.Position.x < 8 && arena.Map.Clear(hero.Position, hero.Stats.Radius), "advance stops at a wall or another body");
                if (wall) Require(target.Hp == 10000, "blocked advance cannot hit through a wall");
                else Require(Vector2.Distance(hero.Position, arena.Monsters[1].Position) >= hero.Stats.Radius + arena.Monsters[1].Stats.Radius, "advance never crosses the blocking unit");
            }
            var unpaid = Arena(); var unpaidHero = unpaid.Mercenaries[0]; Vector2 unpaidStart = unpaidHero.Position; unpaidHero.Mp = unpaidHero.Stamina = 0;
            unpaid.CastSkill(unpaidHero, unpaid.Monsters[0], issen, out bool paid);
            Require(!paid && unpaid.Telegraphs.Count == 0 && unpaidHero.Position == unpaidStart, "unpaid advance never moves");

            var actionArena = Arena(); var actionHero = actionArena.Mercenaries[0]; var charge = Load<SoulActiveSkillData>("ActionCharge"); actionHero.LearnSkill(charge);
            typeof(SoulDungeonSession).GetMethod("CastPattern", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(actionArena, new object[] { actionHero, actionArena.Monsters[0], charge.Motion, new SoulHit { Raw = 10 }, false });
            Vector2 actionStart = actionHero.Position; Land(actionArena);
            Require(actionHero.Position.x > actionStart.x + .2f, "named charge action advances through the ordinary attack path");
            var basicArena = Arena(); var basicHero = basicArena.Mercenaries[0]; basicHero.LearnSkill(charge); Vector2 basicStart = basicHero.Position;
            typeof(SoulDungeonSession).GetMethod("CastPattern", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(basicArena, new object[] { basicHero, basicArena.Monsters[0], charge.Motion, new SoulHit { Raw = 10 }, true });
            Land(basicArena);
            Require(basicHero.Position == basicStart, "a basic fallback attack never borrows a learned charge's movement");

            var viewHero = SoulDungeonSession.RecruitOne(Load<SoulMercenaryData>("MercenaryRia"), rules, "movement_view_check");
            var view = SoulUnitView.Create(viewHero, AssetDatabase.LoadAssetAtPath<GameObject>(UnitPrefabPath), host.transform);
            foreach (string file in new[] { "SkillIssen", "SkillLeapShockwave", "SkillRecoilShot" })
            {
                var skill = Load<SoulActiveSkillData>(file); view.CancelCastTween(); viewHero.Position = Vector2.zero; viewHero.Facing = Vector2.right; view.transform.position = Vector3.zero;
                Vector2 end = new Vector2(skill.Retreat > 0 ? -1.1f : 1.1f, 0);
                float duration = skill.CastTween.Seconds(skill) / (SoulCombat.ActionSpeed(viewHero) * viewHero.Boost(skill).SpeedScale);
                if (skill.Advance > 0)
                {
                    view.BeginCastTween(skill, null, null, .2f); view.TickCastTween(.2f); viewHero.Position = end;
                    Require(view.ReleaseCastTween(skill), "advancing view releases its prepared motion");
                }
                else { viewHero.Position = end; view.BeginCastTween(skill, null, null); }
                for (int i = 0; i < 120; i++)
                {
                    view.transform.position = SoulWorldView.ToWorld(end); view.TickCastTween(duration / 100);
                    float along = view.BodyAnchor.position.x * Mathf.Sign(end.x);
                    Require(along <= Mathf.Abs(end.x) + .001f, file + " never overshoots its destination");
                    if (i > 85) Require(Mathf.Abs(along - Mathf.Abs(end.x)) < .001f, file + " has no recovery backslide");
                }
                Require(view.BodyAnchor.localPosition == Vector3.zero && view.BodyAnchor.localScale == Vector3.one, file + " resets its pose at the new position");
            }
            Debug.Log("Skill movement checks passed: 4 upgraded skills, named charge, windup timing, destination retention, wall/body stops, resource rejection and 3 rendered travel profiles without overshoot/backslide.");
        }
        finally { UnityEngine.Object.DestroyImmediate(host); foreach (var data in arenas) UnityEngine.Object.DestroyImmediate(data); }
    }
}
