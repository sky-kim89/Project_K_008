using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SoulMercenaries;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static partial class SoulMercenariesContentCreator
{
    public static void BuildAndCheckBurrower()
    {
        var dungeon = AssetDatabase.LoadAssetAtPath<SoulDungeonData>(DataPath + "/DungeonRuins.asset");
        var source = dungeon.Roster(3).Boss;
        string identity = source.Id;
        var soul = source.DroppedSoul; int gold = source.Gold, xp = source.Experience;
        ApplyBurrower();
        Require(source.Id == identity && source.DroppedSoul == soul && source.Gold == gold && source.Experience == xp && source.Guardian,
            "burrower preserves identity, soul and rewards");
        RequirePortalBoss(dungeon, 3);
        Require(source.Telegraphs.Length == 7 && source.EnrageTelegraphs.Length == 7 && source.EnrageTelegraphs[0].Id == "burrower_collapse", "seven skills in both phases");
        Require(SoulBossPractice.PracticeFloors(dungeon).Contains(3), "floor three automatically joins shared practice");
        var visual = source.BossVisual;
        Require(visual.Run.Length == 8 && source.Telegraphs.Sum(p => p.Action.Frames.Length) + 24 == 120, "120 body frames and eight walking frames");
        foreach (var pattern in source.Telegraphs)
        {
            var action = (SoulBurrowerActionData)pattern.Action;
            Require(action.Frames.All(f => f != null) && !action.Airborne, "complete grounded body animation " + pattern.Id);
            if (action.Kind == SoulBurrowerMove.Dust)
            {
                var pixels = new Texture2D(2, 2);
                try
                {
                    pixels.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(action.Frames[0].texture)));
                    for (int i = action.PrepareFrames; i < action.Frames.Length - action.RecoveryFrames; i++)
                    {
                        var frame = action.Frames[i];
                        Require(visual.TryMouth(frame, out var mouth), "dust release has an authored mouth point");
                        Vector2 p = mouth * frame.pixelsPerUnit + frame.pivot + frame.rect.position;
                        Require(pixels.GetPixel(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y)).a > .2f, "dust release originates on the drawn mouth");
                    }
                }
                finally { UnityEngine.Object.DestroyImmediate(pixels); }
            }
            (int pulses, Vector2 end, float hp) Run(float delta)
            {
                var fight = DragonArena(source); var boss = fight.Monsters[0]; var hero = fight.Mercenaries[0];
                hero.Position = boss.Position + Vector2.right * 3.8f; hero.PreventDeath = true;
                if (action.Kind == SoulBurrowerMove.Dust)
                {
                    hero.StatusImmunity.Clear(); hero.Stats.Combat.Add(StatType.PetrifyResist, -10, "test");
                    hero.Stats.Combat.Add(StatType.StunResist, -10, "test");
                }
                float hp = hero.Hp; bool stone = false;
                Require(fight.PlayPracticePattern(pattern, hero), "selected skill starts " + pattern.Id);
                var cast = boss.BossCast;
                int ticks = 0;
                while (boss.BossCast != null && ticks++ < 1000)
                {
                    DragonCall(fight, "TickBossActions", delta);
                    stone |= hero.Has(SoulStatus.Petrify);
                    if (cast.Elapsed < action.ImpactAt(cast.WindUp, 0) - .0001f) Require(hero.Hp == hp, "no early hit " + pattern.Id);
                    foreach (var area in cast.Areas)
                        if (!area.Struck && fight.Shared.BossWarnings.Contains(area)) Require(area.Elapsed >= 0, "hidden future warnings stay out of AI " + pattern.Id);
                    Require(!boss.Invulnerable && fight.Map.Clear(boss.Position, boss.Stats.Radius), "burrower remains targetable and inside walkable ground");
                }
                Require(ticks < 1000 && fight.Shared.BossWarnings.Count == 0 && hero.Hp < hp, "skill damages and completes cleanly " + pattern.Id);
                if (action.Kind == SoulBurrowerMove.Dust) Require(stone, "mineral dust applies real petrification");
                if (action.Kind == SoulBurrowerMove.Burrow) Require(Vector2.Distance(boss.Position, cast.Destination) < .03f, "burrow reaches its warning location");
                if (action.Kind == SoulBurrowerMove.Plough) Require(Mathf.Abs(Vector2.Distance(boss.Position, cast.Start) - action.Travel) < .03f, "plough really travels seven units");
                return (cast.Pulses, boss.Position, hp - hero.Hp);
            }
            var fine = Run(.02f); var coarse = Run(.2f);
            Require(fine.pulses == coarse.pulses && Vector2.Distance(fine.end, coarse.end) < .03f && Mathf.Abs(fine.hp - coarse.hp) < .05f,
                "fine/coarse steps agree on travel, impacts and damage " + pattern.Id);
        }
        foreach (var kind in new[] { SoulBurrowerMove.Combo, SoulBurrowerMove.Rift, SoulBurrowerMove.Collapse })
        {
            var pattern = source.Telegraphs.Single(p => ((SoulBurrowerActionData)p.Action).Kind == kind);
            var action = (SoulBurrowerActionData)pattern.Action;
            var fight = DragonArena(source); var boss = fight.Monsters[0]; var hero = fight.Mercenaries[0]; hero.PreventDeath = true;
            Require(fight.PlayPracticePattern(pattern, hero), "sequence starts " + kind);
            var cast = boss.BossCast;
            for (int i = 0; i < action.Impacts; i++)
            {
                var area = cast.Areas[i]; float due = action.ImpactAt(cast.WindUp, i);
                while (cast.Elapsed < due - .08f) DragonCall(fight, "TickBossActions", .02f);
                hero.Position = area.Shape == SoulAreaShape.Circle ? area.CircleCenter : area.Origin + area.Direction * area.Size * .5f;
                Require(fight.Shared.BossWarnings.Contains(area) && Mathf.Abs((area.WindUp - area.Elapsed) - (due - cast.Elapsed)) < .001f,
                    "each sequence strike has an independent matching warning " + kind + "/" + i);
                float hp = hero.Hp;
                while (cast.Pulses < i + 1) DragonCall(fight, "TickBossActions", .02f);
                if (kind != SoulBurrowerMove.Rift || i == 0) Require(hero.Hp < hp, "each authored strike really hits " + kind + "/" + i);
                Require(!fight.Shared.BossWarnings.Contains(area), "hit removes its own warning");
            }
        }
        var plough = source.Telegraphs.Single(p => p.Id == "burrower_plough");
        foreach (float step in new[] { .02f, .2f })
        {
            var swept = DragonArena(source); var boss = swept.Monsters[0]; var hero = swept.Mercenaries[0];
            hero.Position = boss.Position + Vector2.right * 7.9f;
            float hp = hero.Hp; swept.PlayPracticePattern(plough, hero);
            var cast = boss.BossCast;
            Require(cast.Area.Contains(hero.Position, hero.Stats.Radius), "long charge warning includes final contact");
            while (boss.BossCast != null) DragonCall(swept, "TickBossActions", step);
            Require(hero.Hp < hp && cast.HitTargets.Count == 1, "fast swept charge reaches edge target once");
        }
        var tunnel = source.Telegraphs.Single(p => p.Id == "burrower_burrow");
        var wall = DragonArena(source); var owner = wall.Monsters[0]; var victim = wall.Mercenaries[0];
        owner.Position = new Vector2(2, 14); victim.Position = new Vector2(-2, 14);
        wall.PlayPracticePattern(tunnel, victim); var pending = owner.BossCast;
        Require(wall.Map.Clear(pending.Destination, owner.Stats.Radius) && pending.Destination.x > 0, "burrow cannot cross a wall");
        victim.Position = new Vector2(15, 10); Vector2 frozen = pending.Destination;
        DragonCall(wall, "TickBossActions", .9f);
        Require(pending.Destination == frozen && pending.Area.Origin == frozen, "emergence never chases a moved target");
        owner.DownTime = 1; float age = pending.Elapsed; DragonCall(wall, "TickBossActions", .2f);
        Require(pending.Elapsed == age, "control pauses tunnel and warning clock");
        float before = victim.Hp; owner.Hp = 0; DragonCall(wall, "TickBossActions", 5f);
        Require(owner.BossCast == null && wall.Shared.BossWarnings.Count == 0 && victim.Hp == before, "death cancels future tunnel damage and warnings");
        var distant = DragonArena(source); var caster = distant.Monsters[0]; var target = distant.Mercenaries[0];
        target.Position = caster.Position + Vector2.right * 10;
        var collapse = source.Telegraphs.Single(p => p.Id == "burrower_collapse");
        Require((int)DragonCall(distant, "Catch", caster, target, collapse) > 0, "ranged ceiling collapse choice predicts the actual target position");
        Directory.CreateDirectory("Docs/Art/Burrower");
        File.WriteAllText("Docs/Art/Burrower/Validation.txt", "PASSED\n120 body frames / seven skills in both phases / identity, soul, rewards and challenge preserved / real sequential claw and ceiling impacts / three rift segments / fast swept charge / targetable wall-safe burrow / real petrification / independent warnings / fine and coarse step equivalence / control pause and death cleanup / far-target skill choice.\n");
        Debug.Log("BURROWER CORE CHECKS PASSED");
        ValidateAbyssDragon();
        SoulBurrowerPracticeChecks.Run();
    }
}

public static class SoulBurrowerPracticeChecks
{
    const string Request = "Temp/BurrowerPractice.request", Output = "Docs/Art/Burrower/Practice";
    static string errors;
    [InitializeOnLoadMethod] static void Install() { if (File.Exists(Request)) EditorApplication.playModeStateChanged += Start; }
    public static void Run()
    {
        SoulBossPracticeSceneCreator.Build(3); EditorSceneManager.OpenScene(SoulBossPracticeSceneCreator.ScenePath);
        Directory.CreateDirectory("Temp"); File.WriteAllText(Request, "check");
        EditorApplication.playModeStateChanged -= Start; EditorApplication.playModeStateChanged += Start;
        EditorApplication.isPlaying = true;
    }
    static void Start(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredPlayMode || !File.Exists(Request)) return;
        errors = ""; Application.logMessageReceived += Record;
        var practice = UnityEngine.Object.FindFirstObjectByType<SoulBossPractice>(); practice.StartCoroutine(Check(practice));
    }
    static IEnumerator Check(SoulBossPractice practice)
    {
        yield return null; yield return null;
        if (Application.isBatchMode)
        {
            var shaker = practice.Camera.GetComponent<CameraShaker>();
            if (shaker == null) shaker = practice.Camera.gameObject.AddComponent<CameraShaker>();
            shaker.enabled = false;
        }
        if (practice.Floor != 3 || practice.World.AppearanceFloor != 3 || practice.Patterns.Length != 7) errors += "Incorrect floor or pattern count.\n";
        string trace = "";
        for (int i = 0; i < practice.Patterns.Length; i++)
        {
            practice.SelectPattern(i); practice.Loop = false; practice.SetPaused(true);
            Time.timeScale = 1; SoulExpeditionRunner.GameSpeed = 1;
            yield return null; yield return null;
            var pattern = practice.Patterns[i]; var action = (SoulBurrowerActionData)pattern.Action;
            float[] times = action.Kind == SoulBurrowerMove.Collapse ? new[] { pattern.WindUp - .2f, pattern.WindUp + .08f, pattern.WindUp + action.Interval + .08f, pattern.WindUp + action.Interval * 2 + .08f }
                : action.Kind == SoulBurrowerMove.Combo ? new[] { pattern.WindUp + .05f, pattern.WindUp + action.Interval + .05f }
                : action.Kind == SoulBurrowerMove.Burrow ? new[] { .4f, pattern.WindUp + .3f, action.ImpactAt(pattern.WindUp, 0) - .3f, action.ImpactAt(pattern.WindUp, 0) + .05f }
                : action.Kind == SoulBurrowerMove.Throw ? new[] { pattern.WindUp - .3f, pattern.WindUp + .05f }
                : new[] { pattern.WindUp + .1f };
            float elapsed = 0;
            for (int frame = 0; frame < times.Length; frame++)
            {
                while (elapsed < times[frame] - .001f)
                {
                    practice.AdvanceSimulation(.025f); elapsed += .025f;
                    yield return new WaitForSeconds(.025f);
                }
                yield return null;
                var view = UnityEngine.Object.FindObjectsByType<SoulUnitView>(FindObjectsSortMode.None).FirstOrDefault(v => v.Unit == practice.Session.Monsters[0]);
                if (view == null || !view.BodyRenderer.enabled || view.BodyRenderer.color.a < .9f) errors += "Hidden body: " + pattern.Id + "/" + frame + "\n";
                else trace += pattern.Id + "/" + frame + ": " + view.BodyRenderer.sprite.name + ", scale=" + view.BodyRenderer.transform.lossyScale + "\n";
                bool rendered = UnityEngine.Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).Any(r => r.enabled && r.name.StartsWith("Burrower "))
                    || action.Kind == SoulBurrowerMove.Dust && UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Any(r => r.enabled && r.name == "Breath Surface");
                if (elapsed >= pattern.WindUp && !rendered)
                    errors += "Missing rendered special effect: " + pattern.Id + "/" + frame + "\n";
                SoulBossPracticeChecks.Capture(practice, pattern.Id + "_" + frame + ".png", Output);
            }
        }
        var seen = new HashSet<string>(); bool moved = false;
        for (int scenario = 0; scenario < 3; scenario++)
        {
            practice.SetBattleMode(true); practice.Invulnerable = false; practice.Loop = false; practice.SetPaused(true);
            var boss = practice.Session.Monsters[0]; boss.PreventDeath = true;
            if (scenario == 2) practice.Session.SetPracticeEnrage(true);
            Vector2 start = boss.Position;
            for (int i = 0; i < practice.Session.Mercenaries.Count; i++)
                practice.Session.Mercenaries[i].Position = boss.Position + new Vector2(scenario == 1 ? -10 : -3.5f, (i - 2) * 1.2f);
            Time.timeScale = 1; SoulExpeditionRunner.GameSpeed = 1;
            yield return null; yield return null;
            for (int tick = 0; tick < 1000; tick++)
            {
                practice.AdvanceSimulation(.05f);
                moved |= Vector2.Distance(boss.Position, start) > 2;
                foreach (var evt in practice.Session.CombatEvents)
                    if (evt.Kind == SoulEventKind.Telegraph && evt.Actor == boss) seen.Add(evt.Label);
                yield return new WaitForSeconds(.015f);
            }
            if (practice.Session.Mercenaries.Any(h => !h.Alive || !h.PreventDeath)) errors += "Practice mercenary lost death protection.\n";
        }
        if (practice.Patterns.Any(p => !seen.Contains(p.SkillName))) errors += "Live scenarios omitted: " + string.Join(", ", practice.Patterns.Where(p => !seen.Contains(p.SkillName)).Select(p => p.SkillName)) + "\n";
        if (!moved) errors += "Boss never moved during battles.\n";
        var focus = practice.Session.Monsters[0].Position; practice.World.FocusOn(focus);
        practice.Camera.transform.position = SoulWorldView.ToWorld(focus) + Vector3.back * 10;
        yield return null; yield return null; SoulBossPracticeChecks.Capture(practice, "Battle.png", Output);
        Directory.CreateDirectory(Output); File.WriteAllText(Output + "/RenderTrace.txt", trace);
        File.WriteAllText(Output + "/Validation.txt", (string.IsNullOrEmpty(errors) ? "PASSED\n" : "FAILED\n")
            + "Seven selected animations and effects / near, far and enraged five-person battles / movement / immortal practice mercenaries.\nPatterns seen: " + string.Join(", ", seen) + "\n" + errors);
        File.Delete(Request); Application.logMessageReceived -= Record;
        Debug.Log("BURROWER PLAY CHECKS " + (string.IsNullOrEmpty(errors) ? "PASSED" : "FAILED"));
        if (Application.isBatchMode) EditorApplication.Exit(string.IsNullOrEmpty(errors) ? 0 : 1); else EditorApplication.isPlaying = false;
    }
    static void Record(string message, string stack, LogType kind)
    { if (kind == LogType.Error || kind == LogType.Exception || kind == LogType.Assert) errors += message + "\n" + stack + "\n"; }
}
