using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using SoulMercenaries;
using UnityEditor;
using UnityEngine;

public static partial class SoulMercenariesContentCreator
{
    static object DragonCall(object instance, string method, params object[] args)
        => instance.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(instance, args);

    static SoulDungeonSession DragonArena(SoulMonsterData monster)
    {
        var arena = ScriptableObject.CreateInstance<SoulDungeonData>();
        arena.MapRows = string.Join("\n", Enumerable.Range(0, 28).Select(y => y == 0 || y == 27 ? new string('#', 44) : "#" + new string('.', 42) + "#"));
        arena.PartyStart = new Vector2Int(8, 14); arena.Exit = new Vector2Int(42, 1);
        arena.Monsters = new[] { new SoulMonsterSpawn { Monster = monster, Cell = new Vector2Int(20, 14) } };
        var fight = new SoulDungeonSession(arena, AssetDatabase.LoadAssetAtPath<SoulStatRules>(DataPath + "/StatRules.asset"),
            new[] { AssetDatabase.LoadAssetAtPath<SoulMercenaryData>(DataPath + "/MercenaryRia.asset") }, 807);
        fight.AutoExplore = false;
        fight.Shared.Heroes.Clear(); fight.Shared.Heroes.AddRange(fight.Mercenaries);
        fight.Mercenaries[0].Position = fight.Monsters[0].Position + Vector2.right * 5;
        fight.Mercenaries[0].Hp = 100000;
        fight.Mercenaries[0].Stats.Combat.Add(StatType.MaxHp, 100000, "dragon-check");
        foreach (SoulStatus kind in Enum.GetValues(typeof(SoulStatus))) fight.Mercenaries[0].StatusImmunity[kind] = 10000;
        UnityEngine.Object.DestroyImmediate(arena);
        return fight;
    }

    [MenuItem(ProjectKMenu.SoulDev + "8층 드래곤 검증")]
    public static void ValidateAbyssDragon()
    {
        var dungeon = AssetDatabase.LoadAssetAtPath<SoulDungeonData>(DataPath + "/DungeonRuins.asset");
        // The portal's 종말의 고룡 carries every action; the dungeon's 심연의 고룡 is the same dragon, smaller, minus the hardest three.
        var source = dungeon.ChallengeBosses[7];
        var actions = source.Telegraphs.Concat(source.EnrageTelegraphs).Distinct().ToArray();
        Require(source.BossVisual != null && actions.Length == 14, "dragon has fourteen authored actions");
        Require(actions.Select(a => a.Action).Distinct().Count() == 14 && actions.Count(a => a.Action.Airborne) == 2,
            "independent actions include two aerial patterns sharing takeoff and flight animation");
        Require(source.Telegraphs.Length == 13 && source.EnrageTelegraphs.Length == 14, "normal includes lasting lava; enrage adds new counterplay");
        var lesser = dungeon.Roster(8).Boss;
        var lesserActions = lesser.Telegraphs.Concat(lesser.EnrageTelegraphs).Distinct().ToArray();
        Require(lesserActions.Length == 11 && lesserActions.All(actions.Contains)
            && !lesserActions.Any(t => t.Id == "dragon_sky_bomb" || t.Id == "dragon_pools" || t.Id == "dragon_sweep")
            && lesser.EnrageTelegraphs[0].Id == "dragon_cataclysm", "the dungeon dragon leaves out bombing, lava and sweep");
        Require(lesser.BossVisual != source.BossVisual && lesser.BossVisual.WorldWidth < source.BossVisual.WorldWidth
            && lesser.BossVisual.Mouths.Length == source.BossVisual.Mouths.Length, "the dungeon dragon is drawn smaller, mouth and all");
        var results = new List<string>();
        foreach (var data in actions)
        {
            var action = data.Action;
            Require(action.Frames.Length > action.PrepareFrames + action.RecoveryFrames && action.Frames.All(f => f != null), data.SkillName + " has complete action frames");
            int Pulses(float step)
            {
                var fight = DragonArena(source); var boss = fight.Monsters[0]; var hero = fight.Mercenaries[0];
                Require((bool)DragonCall(fight, "StartBossAction", boss, hero, data, 0), data.SkillName + " can begin");
                var cast = boss.BossCast; float hp = hero.Hp; Vector2 start = boss.Position;
                DragonCall(fight, "TickBossActions", data.WindUp - .02f);
                Require(cast.Pulses == 0 && hero.Hp == hp && boss.Position == start, data.SkillName + " does not hit or travel before preparation ends");
                Require(action.FrameAt(cast.Elapsed, data.WindUp) < action.PrepareFrames, data.SkillName + " holds preparation frames");
                while (cast.Elapsed < data.WindUp + action.ActiveTime + .001f) DragonCall(fight, "TickBossActions", step);
                Require(cast.Pulses > 0, data.SkillName + " actually executes");
                Require(action.Airborne ? fight.Shared.BossWarnings.Count == 1 && cast.Landing != null && boss.Invulnerable
                    : fight.Shared.BossWarnings.Count == 0, data.SkillName + " replaces aerial danger with a landing warning");
                Require(boss.BossCast != null, data.SkillName + " keeps the boss committed during recovery");
                if (action.Move != SoulBossMove.None) Require(Vector2.Distance(start, boss.Position) > .5f, data.SkillName + " moves the combat body");
                if (action.Reverse) Require(Vector2.Dot(cast.Area.Direction, cast.Facing) < -.99f, "tail turns the back toward its prey and attacks behind the body");
                int pulses = cast.Pulses;
                DragonCall(fight, "TickBossActions", action.Recovery + 1);
                Require(boss.BossCast == null && fight.Shared.BossWarnings.Count == 0, data.SkillName + " returns to neutral");
                return pulses;
            }
            int fine = Pulses(.02f), coarse = Pulses(.2f);
            Require(fine == coarse, data.SkillName + " keeps the same hit count across simulation step sizes");
            results.Add(data.Id + ": " + fine + " pulses; timing/recovery/movement passed");
        }
        foreach (var data in actions.Where(a => a.Action.Airborne))
        {
            var air = DragonArena(source); var boss = air.Monsters[0]; var hero = air.Mercenaries[0];
            DragonCall(air, "StartBossAction", boss, hero, data, 0);
            var cast = boss.BossCast;
            DragonCall(air, "TickBossActions", data.WindUp * .92f);
            float hp = boss.Hp;
            var hit = new SoulHit { Raw = 10000, School = SoulDamageSchool.Physical, Kind = SoulDamageKind.Impact };
            SoulCombat.Resolve(hero, boss, hit, new System.Random(1));
            SoulMeter.Hurt(hero, boss, 10000, "aerial test");
            Require(boss.Invulnerable && boss.Hp == hp, "offscreen dragon ignores direct and ongoing damage");
            Require(!SoulCombat.ApplyStatus(boss, SoulStatus.Stun, 1, 1, 0, new System.Random(1)), "airborne dragon rejects control");
            Require(cast.Areas.All(a => Mathf.Abs(cast.Elapsed + a.WindUp - a.Elapsed - data.WindUp - data.Action.PulseInterval * .5f) < .001f), "all first volley warnings use the same impact time");
            float first = data.WindUp + data.Action.PulseInterval * .5f;
            while (cast.Elapsed < first - .06f) DragonCall(air, "TickBossActions", .02f);
            float heroHp = hero.Hp;
            Require(cast.Pulses == 0, "aerial attack waits for its warning");
            foreach (var area in cast.Areas) { area.Seen.Add(hero); area.Missed.Add(hero); }
            DragonCall(air, "TickBossActions", .1f);
            Require(cast.Pulses == 1 && hero.Hp < heroHp, "aerial warning lands on its actual ground area");
            Require(cast.Areas.All(a => a.Elapsed < .1f && a.WindUp == data.Action.WarningLead), "second volley keeps its shorter readable warning");
            Require(cast.Areas.All(a => a.Seen.Count == 0 && a.Missed.Count == 0), "every volley is reacted to anew");
            while (cast.Elapsed < data.WindUp + data.Action.ActiveTime + .1f) DragonCall(air, "TickBossActions", .02f);
            Require(cast.Landing != null && air.Shared.BossWarnings.Contains(cast.Landing), "landing has its own visible warning");
            Require(cast.Landing.Hit.Raw > 0, "the landing can be weighed: it is no light blow to stay in");
            while (cast.Elapsed < data.WindUp + data.Action.ActiveTime + data.Action.Recovery * .81f) DragonCall(air, "TickBossActions", .02f);
            Require(!boss.Invulnerable && cast.Landed && boss.Position == cast.Landing.Origin, "landing restores vulnerability at the marked point");
        }
        var ring = new SoulTelegraph { Shape = SoulAreaShape.Ring, Origin = Vector2.zero, Size = 8.5f, Width = 3.4f };
        Require(!ring.Contains(Vector2.right * 2, .3f) && ring.Contains(Vector2.right * 5, .3f)
            && !ring.Contains(Vector2.right * 9, .3f) && ring.Contains(Vector2.right * 3.2f, .3f), "cataclysm respects inner and outer safety and body overlap");
        var interrupted = DragonArena(source); var dragon = interrupted.Monsters[0];
        DragonCall(interrupted, "StartBossAction", dragon, interrupted.Mercenaries[0], actions[0], 0);
        var held = dragon.BossCast; float heldAt = held.Elapsed; int heldWarnings = interrupted.Shared.BossWarnings.Count;
        dragon.DownTime = 1;
        DragonCall(interrupted, "TickBossActions", .1f);
        Require(dragon.BossCast == held && held.Elapsed == heldAt && interrupted.Shared.BossWarnings.Count == heldWarnings,
            "control holds the pattern and its warnings where they were");
        dragon.DownTime = 0;
        DragonCall(interrupted, "TickBossActions", .1f);
        Require(held.Elapsed > heldAt, "the held pattern goes on once the control ends");
        dragon.StatusImmunity.Clear();
        var will = dungeon.GuardianPassive(8);
        dragon.Grant(will);
        for (int seed = 0; seed < 50 && !SoulCombat.ApplyStatus(dragon, SoulStatus.Stun, 1, 2, 0, new System.Random(seed)); seed++) { }
        Require(Mathf.Approximately(dungeon.GuardianPassive(1).ControlTaken, FirstGuardianControl) && dragon.Passives().Contains(will)
            && dragon.Statuses.Exists(s => s.Kind == SoulStatus.Stun && s.Remaining <= 2 * DeepestGuardianControl + .001f),
            "a floor-8 guardian's passive turns a stun into a brief stagger");
        Require(!SoulCombat.ApplyStatus(dragon, SoulStatus.Fear, 1, 3, 0, new System.Random(1))
            && dungeon.GuardianPassive(FearlessGuardianFloor - 1).Immune.Length == 0, "from floor 6 a guardian cannot be feared");
        var dying = DragonArena(source); dragon = dying.Monsters[0];
        DragonCall(dying, "StartBossAction", dragon, dying.Mercenaries[0], actions[0], 0);
        dragon.Hp = 0;
        DragonCall(dying, "TickBossActions", 10f);
        Require(dragon.BossCast == null && dying.Shared.BossWarnings.Count == 0, "death cancels every remaining hit");
        var wall = DragonArena(source); dragon = wall.Monsters[0];
        Vector2 reached = (Vector2)DragonCall(wall, "BossReach", dragon, dragon.Position, new Vector2(-100, dragon.Position.y), false);
        Require(wall.Map.Clear(reached, dragon.Stats.Radius) && reached.x > 0, "movement stops at walls");
        // A non-host party sees the same warning collection and can read it before impact.
        var shared = DragonArena(source); dragon = shared.Monsters[0];
        var breath = actions.Single(t => t.Id == "dragon_breath");
        DragonCall(shared, "StartBossAction", dragon, shared.Mercenaries[0], breath, 0);
        DragonCall(shared, "TickBossActions", .9f);
        Require((bool)DragonCall(shared, "Danger", shared.Mercenaries[0], shared.Mercenaries[0].Position, .3f, 0f, 0f), "AI reads authored boss warnings");
        var inner = DragonArena(source); var innerBoss = inner.Monsters[0]; var innerHero = inner.Mercenaries[0];
        innerHero.CurrentTarget = innerBoss;
        DragonCall(inner, "StartBossAction", innerBoss, innerHero, actions.Single(t => t.Shape == SoulAreaShape.Ring), 0);
        DragonCall(inner, "TickBossActions", 4.3f);
        innerHero.Position = innerBoss.Position + Vector2.right * 5;
        object[] escape = { innerHero, innerBoss.BossCast.Areas[3], Vector2.zero };
        Require((bool)DragonCall(inner, "SafeSpot", escape) && Vector2.Distance((Vector2)escape[2], innerBoss.Position) < 4.3f,
            "AI can choose the inner safe zone instead of always running outward");
        var frameHost = new GameObject("DragonViewCheck");
        try
        {
            var view = SoulUnitView.Create(dragon, AssetDatabase.LoadAssetAtPath<GameObject>(UnitPrefabPath), frameHost.transform);
            DragonCall(view, "DrawBoss", false);
            Require(view.HasBossVisual && view.BodySprite == dragon.BossCast.Action.Frames[dragon.BossCast.Action.FrameAt(dragon.BossCast.Elapsed, breath.WindUp)], "view follows the simulation frame");
            var before = view.BodySprite;
            DragonCall(view, "DrawBoss", false);
            Require(before == view.BodySprite, "a paused action does not advance its sprite");
            Require(!frameHost.GetComponentInChildren<Animator>().enabled, "generic Animator cannot overwrite the boss action");
        }
        finally { UnityEngine.Object.DestroyImmediate(frameHost); }
        var battle = DragonArena(source); var battleBoss = battle.Monsters[0];
        battle.Unattended = true;
        battle.Mercenaries[0].Position = battleBoss.Position + Vector2.right * 2;
        foreach (SoulStatus kind in Enum.GetValues(typeof(SoulStatus))) battleBoss.StatusImmunity[kind] = 10000;
        var used = new HashSet<string>();
        // 기여도 picks by reach: the lone mercenary is held at the boss's side, then mid range (under the chin the breath,
        // which starts at the mouth, cannot reach it; at mid range the bite cannot), so every pattern has its moment.
        for (int i = 0; i < 8000 && used.Count < source.Telegraphs.Length; i++)
        {
            battleBoss.Hp = battleBoss.Stats.Total(StatType.MaxHp);
            var lone = battle.Mercenaries[0];
            lone.Hp = lone.Stats.Total(StatType.MaxHp);
            float hold = i / 400 % 2 == 0 ? 2.5f : 6f;
            if (battleBoss.BossCast == null && Mathf.Abs(Vector2.Distance(lone.Position, battleBoss.Position) - hold) > 1)
                lone.Position = battleBoss.Position + (lone.Position - battleBoss.Position).normalized * hold;
            battle.Tick(.05f);
            foreach (var evt in battle.CombatEvents) if (evt.Kind == SoulEventKind.Telegraph && evt.Actor == battleBoss && evt.Started != null) used.Add(evt.Label);
            battle.CombatEvents.Clear();
        }
        Require(source.Telegraphs.All(t => used.Contains(t.SkillName)), "live combat executes the full normal rotation: " + string.Join(", ", used));
        bool changed = false;
        for (int i = 0; i < 400 && !changed; i++)
        {
            battleBoss.Hp = battleBoss.Stats.Total(StatType.MaxHp) * .45f;
            battle.Mercenaries[0].Hp = battle.Mercenaries[0].Stats.Total(StatType.MaxHp);
            battle.Tick(.05f);
            changed |= battle.CombatEvents.Exists(e => e.Kind == SoulEventKind.Telegraph && e.Actor == battleBoss && e.Label == source.EnrageTelegraphs[0].SkillName);
            battle.CombatEvents.Clear();
        }
        Require(changed && battleBoss.Enraged, "live combat opens enrage with the new cataclysm");
        // 기여도: the list's first opens; then a mercenary keeping its distance draws a reaching pattern, never a bite.
        var pick = DragonArena(source); var picker = pick.Monsters[0]; var far = pick.Mercenaries[0];
        far.Position = picker.Position + Vector2.right * 12;
        object[] opening = { picker, source.Telegraphs, 0, far };
        var opener = (SoulTelegraphData)DragonCall(pick, "ChoosePattern", opening);
        Require(opener == source.Telegraphs[0], "the list's first pattern opens the fight");
        DragonCall(pick, "RememberPattern", picker, opener);
        object[] next = { picker, source.Telegraphs, 1, far };
        var reach = (SoulTelegraphData)DragonCall(pick, "ChoosePattern", next);
        Require(reach != null && reach != opener && reach.Favor != SoulPatternFavor.Close, "a distant mercenary draws a reaching pattern: " + reach?.SkillName);
        ValidateDragonPressure(source, actions);
        ValidateBossFramework(source);
        string output = "Docs/Art/AbyssDragon";
        Directory.CreateDirectory(output);
        File.WriteAllLines(output + "/Validation.txt", results.Concat(new[] { "ring safety / control / death / walls / AI warning / view synchronization passed", "live normal rotation and enrage transition passed" }));
        Debug.Log("ABYSS DRAGON CHECKS PASSED: fourteen actions, aerial immunity/volleys/landing, step-independent pulses, travel, recovery, cancellation, warning AI and view.");
    }

    public static void BuildAndCheckAbyssDragon()
    {
        ApplyAbyssDragon();
        ValidateAbyssDragon();
        ExportAbyssDragonPreview();
    }

    public static void BuildAndCheckDragonPractice()
    {
        ApplyAbyssDragon();
        ValidateAbyssDragon();
        SoulBossPracticeChecks.Run();
    }

    public static void ValidateDragonAndCore()
    {
        ValidateAbyssDragon();
        Validate();
    }

    [MenuItem(ProjectKMenu.SoulDev + "8층 드래곤 미리보기 출력")]
    public static void ExportAbyssDragonPreview()
    {
        var source = AssetDatabase.LoadAssetAtPath<SoulDungeonData>(DataPath + "/DungeonRuins.asset").ChallengeBosses[7]; // every action
        var fight = DragonArena(source); var boss = fight.Monsters[0];
        var host = new GameObject("DragonPreview");
        var cameraGo = new GameObject("DragonPreviewCamera");
        var target = new RenderTexture(384, 384, 24);
        var sheet = new Texture2D(384 * 4, 384 * 3, TextureFormat.RGBA32, false);
        try
        {
            var view = SoulUnitView.Create(boss, AssetDatabase.LoadAssetAtPath<GameObject>(UnitPrefabPath), host.transform);
            foreach (var renderer in host.GetComponentsInChildren<SpriteRenderer>()) renderer.enabled = renderer == view.BodyRenderer;
            var camera = cameraGo.AddComponent<Camera>();
            camera.orthographic = true; camera.orthographicSize = 4.5f;
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.065f, .075f, .1f, 1);
            camera.targetTexture = target;
            var actions = source.Telegraphs.Concat(source.EnrageTelegraphs).Distinct().Where(a => !a.Action.Airborne).ToArray();
            for (int i = 0; i < actions.Length; i++)
            {
                var data = actions[i];
                var cast = new SoulBossCast { Area = new SoulTelegraph { Data = data, WindUp = data.WindUp }, Facing = Vector2.right,
                    Elapsed = data.WindUp + data.Action.ActiveTime * .5f };
                boss.BossCast = cast;
                DragonCall(view, "DrawBoss", false);
                camera.transform.position = view.transform.position + new Vector3(0, 2.3f, -10);
                camera.Render();
                var prior = RenderTexture.active;
                RenderTexture.active = target;
                var frame = new Texture2D(384, 384, TextureFormat.RGBA32, false);
                frame.ReadPixels(new Rect(0, 0, 384, 384), 0, 0); frame.Apply();
                sheet.SetPixels(i % 4 * 384, (2 - i / 4) * 384, 384, 384, frame.GetPixels());
                UnityEngine.Object.DestroyImmediate(frame);
                RenderTexture.active = prior;
            }
            sheet.Apply();
            Directory.CreateDirectory("Docs/Art/AbyssDragon");
            File.WriteAllBytes("Docs/Art/AbyssDragon/UnityActionPreview.png", sheet.EncodeToPNG());
            Debug.Log("ABYSS DRAGON preview rendered in Unity.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(host); UnityEngine.Object.DestroyImmediate(cameraGo);
            UnityEngine.Object.DestroyImmediate(target); UnityEngine.Object.DestroyImmediate(sheet);
        }
    }
}
