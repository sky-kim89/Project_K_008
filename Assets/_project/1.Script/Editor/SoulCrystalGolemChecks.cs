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
    public static void BuildAndCheckCrystalGolem()
    {
        var dungeon = AssetDatabase.LoadAssetAtPath<SoulDungeonData>(DataPath + "/DungeonRuins.asset");
        var source = dungeon.Roster(1).Boss;
        string id = source.Id, stats = JsonUtility.ToJson(new CrystalStats { Stats = source.Stats });
        var soul = source.DroppedSoul; int gold = source.Gold, xp = source.Experience;
        string[] untouched = Enumerable.Range(2, 7).Select(f => EditorJsonUtility.ToJson(dungeon.Roster(f).Boss))
            .Concat(dungeon.ChallengeBosses.Skip(1).Select(b => EditorJsonUtility.ToJson(b))).ToArray();
        ApplyCrystalGolem();
        Require(source.Id == id && source.DroppedSoul == soul && source.Gold == gold && source.Experience == xp
            && JsonUtility.ToJson(new CrystalStats { Stats = source.Stats }) == stats, "crystal identity, stats, soul and rewards preserved");
        Require(untouched.SequenceEqual(Enumerable.Range(2, 7).Select(f => EditorJsonUtility.ToJson(dungeon.Roster(f).Boss))
            .Concat(dungeon.ChallengeBosses.Skip(1).Select(b => EditorJsonUtility.ToJson(b)))), "other floors and their portal bosses unchanged");
        RequirePortalBoss(dungeon, 1);
        Require(source.Telegraphs.Length == 7 && source.EnrageTelegraphs.Length == 7 && source.BossVisual.Run.Length == 8
            && source.Telegraphs.Sum(p => p.Action.Frames.Length) + 24 == 120, "seven skills and 120 dedicated body frames");
        foreach (var pattern in source.Telegraphs)
        {
            var action = (SoulCrystalGolemActionData)pattern.Action;
            Require(action.Frames.All(f => f != null) && !action.Airborne, "complete grounded animation " + pattern.Id);
            foreach (float step in new[] { .02f, .2f })
            {
                var fight = DragonArena(source); var boss = fight.Monsters[0]; var hero = fight.Mercenaries[0];
                hero.Position = boss.Position + Vector2.right * 3; hero.PreventDeath = true;
                Require(fight.PlayPracticePattern(pattern, hero), "pattern starts " + pattern.Id);
                var cast = boss.BossCast;
                if (action.Kind == SoulCrystalMove.Shove) hero.Position = cast.Start + cast.Area.Direction;
                if (action.Kind == SoulCrystalMove.Sixfold) hero.Position = cast.Start + Vector2.right;
                float hp = hero.Hp, armor = boss.Stats.Total(StatType.Armor); int ticks = 0;
                while (boss.BossCast != null && ticks++ < 1000)
                {
                    DragonCall(fight, "TickBossActions", step);
                    Require(fight.Map.Clear(boss.Position, boss.Stats.Radius) && !boss.Invulnerable, "reachable vulnerable boss " + pattern.Id);
                    if (cast.Elapsed < cast.WindUp - .001f) Require(hero.Hp == hp, "no damage before warning " + pattern.Id);
                }
                Require(ticks < 1000 && fight.Shared.BossWarnings.Count == 0, "completed cast cleans warnings " + pattern.Id);
                if (action.TargetsSelf)
                {
                    Require(hero.Hp == hp && boss.Stats.Total(StatType.Armor) > armor && boss.TimedBuffs.Count > 0, "reassembly really buffs defense without hostile damage");
                    SoulCombat.TickResources(boss, 5); Require(Mathf.Abs(boss.Stats.Total(StatType.Armor) - armor) < .01f, "armor expires");
                }
                else Require(hero.Hp < hp, "real skill damage " + pattern.Id + "/" + step);
                int hits = fight.CombatEvents.Count(e => e.Kind == SoulEventKind.Hit && e.Actor == boss && e.Target == hero);
                Require(hits <= 1, "overlapping rays and swept paths do not multiply hits " + pattern.Id);
                if (action.Kind == SoulCrystalMove.Shove)
                    Require(Vector2.Distance(boss.Position, cast.Destination) < .03f && Vector2.Distance(boss.Position, cast.Start) > 1.9f
                        && Mathf.Abs(Vector2.Dot(cast.Destination - cast.Start, cast.Facing)) < .01f, "real lateral shove matches warning");
            }
        }
        foreach (var kind in new[] { SoulCrystalMove.Lance, SoulCrystalMove.Volley })
        {
            var pattern = source.Telegraphs.Single(p => ((SoulCrystalGolemActionData)p.Action).Kind == kind);
            foreach (float step in new[] { .02f, .2f })
            {
                var fight = DragonArena(source); var boss = fight.Monsters[0]; var hero = fight.Mercenaries[0];
                hero.Position = boss.Position + Vector2.right * 8.55f; float hp = hero.Hp;
                Require(fight.PlayPracticePattern(pattern, hero), "edge projectile starts"); var cast = boss.BossCast;
                while (boss.BossCast != null) DragonCall(fight, "TickBossActions", step);
                Require(hero.Hp < hp && ((SoulCrystalGolemActionData.Execution)cast.Context.State).Hit.Count == 1, "swept projectile reaches far edge once " + kind + "/" + step);
            }
        }
        var radial = source.Telegraphs.Single(p => ((SoulCrystalGolemActionData)p.Action).Kind == SoulCrystalMove.Sixfold);
        var arena = DragonArena(source); var owner = arena.Monsters[0]; var observer = arena.Mercenaries[0];
        arena.PlayPracticePattern(radial, observer); var six = owner.BossCast;
        Require(six.Areas.Count == 7 && arena.Shared.BossWarnings.Count == 7, "centre and all six rays have real AI warnings");
        observer.Position = owner.Position + Vector2.right * 3;
        var args = new object[] { observer, six.Area, Vector2.zero };
        Require((bool)DragonCall(arena, "SafeSpot", args) && six.Areas.All(a => !a.Contains((Vector2)args[2], observer.Stats.Radius)), "native avoidance finds a genuinely safe point between radial arms");
        owner.DownTime = 1; float age = six.Elapsed; DragonCall(arena, "TickBossActions", .2f); Require(six.Elapsed == age, "control pauses cast and warnings");
        owner.DownTime = 0; owner.Hp = 0; DragonCall(arena, "TickBossActions", .2f);
        Require(owner.BossCast == null && arena.Shared.BossWarnings.Count == 0, "death cancels all radial warnings");
        foreach (var kind in new[] { SoulCrystalMove.Lance, SoulCrystalMove.Shove, SoulCrystalMove.Sixfold })
        {
            var fight = DragonArena(source); var boss = fight.Monsters[0]; var hero = fight.Mercenaries[0];
            boss.Position = new Vector2(2.5f, 2.5f); hero.Position = new Vector2(1.9f, 2.5f);
            Require(fight.Map.Clear(boss.Position, boss.Stats.Radius), "wall fixture begins on clear ground");
            var pattern = source.Telegraphs.Single(p => ((SoulCrystalGolemActionData)p.Action).Kind == kind);
            Require(fight.PlayPracticePattern(pattern, hero), "wall fixture starts " + kind); var cast = boss.BossCast;
            if (kind == SoulCrystalMove.Shove) Require(fight.Map.Clear(cast.Destination, boss.Stats.Radius), "shove stops at wall");
            foreach (var area in cast.Areas.Where(a => a.Shape == SoulAreaShape.Box))
                Require(fight.Map.Sight(area.Origin, area.Origin + area.Direction * area.Size), "ray warning ends before wall");
            DragonCall(fight, "FinishBossAction", boss, true);
            Require(fight.Shared.BossWarnings.Count == 0 && ((SoulCrystalGolemActionData.Execution)cast.Context.State).Cancelled, "interruption clears pending presentation");
        }
        Directory.CreateDirectory("Docs/Art/CrystalGolem");
        File.WriteAllText("Docs/Art/CrystalGolem/Validation.txt", "PASSED\nSeven grounded actions / 120 body frames / unchanged identity, stats, rewards, other floors and challenges / normal and coarse ticks / real expiring armor / first and far-edge projectile hits / overlap deduplication / reachable lateral shove / six AI rays and centre / native safe-point query / wall clipping / control pause / death and interruption cleanup.\n");
        CheckInstalledCrystalGolem();
    }

    public static void CheckInstalledCrystalGolem()
    {
        var dungeon = AssetDatabase.LoadAssetAtPath<SoulDungeonData>(DataPath + "/DungeonRuins.asset");
        var boss = dungeon.Roster(1).Boss;
        Require(boss.BossVisual != null && SoulBossPractice.ActionPatterns(boss).Length == 7 && SoulBossPractice.PracticeFloors(dungeon).Contains(1), "installed floor one is selectable without rebuilding");
        Directory.CreateDirectory("Docs/Art/CrystalGolem");
        File.WriteAllText("Docs/Art/CrystalGolem/InstalledValidation.txt", "PASSED\nVisual: True\nPatterns: 7\nFloors: " + string.Join(",", SoulBossPractice.PracticeFloors(dungeon)) + "\n");
        Debug.Log("CRYSTAL GOLEM CORE AND INSTALLED CHECKS PASSED");
        EditorApplication.delayCall += SoulCrystalGolemPracticeChecks.Run;
    }
    [Serializable] sealed class CrystalStats { public SoulStatBonus[] Stats; }
}

public static class SoulCrystalGolemPracticeChecks
{
    const string Request = "Temp/CrystalGolemPractice.request", Output = "Docs/Art/CrystalGolem/Practice";
    static string errors;
    [InitializeOnLoadMethod] static void Install() { if (File.Exists(Request)) EditorApplication.playModeStateChanged += Start; }
    public static void Run()
    {
        SoulBossPracticeSceneCreator.Build(1); EditorSceneManager.OpenScene(SoulBossPracticeSceneCreator.ScenePath);
        Directory.CreateDirectory("Temp"); File.WriteAllText(Request, "check");
        EditorApplication.playModeStateChanged -= Start; EditorApplication.playModeStateChanged += Start; EditorApplication.isPlaying = true;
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
        var shaker = practice.Camera.GetComponent<CameraShaker>() ?? practice.Camera.gameObject.AddComponent<CameraShaker>(); shaker.enabled = false;
        if (practice.Floor != 1 || practice.World.AppearanceFloor != 1 || practice.Patterns.Length != 7) errors += "Wrong floor or pattern count.\n";
        string trace = ""; float baseScale = 0;
        for (int i = 0; i < practice.Patterns.Length; i++)
        {
            practice.SelectPattern(i); practice.Loop = false; practice.SetPaused(true); Time.timeScale = 1; SoulExpeditionRunner.GameSpeed = 1;
            yield return null; yield return null;
            var pattern = practice.Patterns[i]; var action = (SoulCrystalGolemActionData)pattern.Action;
            float[] times = action.Travels ? new[] { .6f, pattern.WindUp + .075f, pattern.WindUp + action.ActiveTime + .025f }
                : action.Kind == SoulCrystalMove.Reform ? new[] { .3f, .75f, 2f, 5.5f }
                : action.Kind == SoulCrystalMove.Hammer ? new[] { .8f, pattern.WindUp + action.ActiveTime + .025f, pattern.WindUp + action.ActiveTime + .25f }
                : new[] { pattern.WindUp - .1f, pattern.WindUp + .075f, pattern.WindUp + .25f };
            float elapsed = 0;
            for (int frame = 0; frame < times.Length; frame++)
            {
                while (elapsed < times[frame] - .001f) { practice.AdvanceSimulation(.025f); elapsed += .025f; yield return new WaitForSeconds(.015f); }
                yield return null; yield return null;
                var boss = practice.Session.Monsters[0];
                var view = UnityEngine.Object.FindObjectsByType<SoulUnitView>(FindObjectsSortMode.None).FirstOrDefault(v => v.Unit == boss);
                if (view == null || !view.BodyRenderer.enabled || view.BodySprite == null) errors += "Missing body " + pattern.Id + "\n";
                else
                {
                    float scale = Mathf.Abs(view.BodyRenderer.transform.lossyScale.x);
                    if (baseScale == 0) baseScale = scale; else if (Mathf.Abs(baseScale - scale) > .001f) errors += "Body scale changes between actions.\n";
                    trace += pattern.Id + "/" + frame + ": " + view.BodySprite.name + ", scale=" + scale + "\n";
                }
                bool effects = UnityEngine.Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).Any(r => r.enabled && r.name.StartsWith("Crystal "));
                bool shouldShow = frame > 0 && !(action.Kind == SoulCrystalMove.Reform && frame == 3);
                if (shouldShow && !effects) errors += "Missing authored crystal effect " + pattern.Id + "/" + frame + "\n";
                if (action.Kind == SoulCrystalMove.Reform && frame == 3 && effects) errors += "Armor fragments remain after buff expires.\n";
                if (action.Kind == SoulCrystalMove.Sixfold && frame == 1)
                {
                    int count = UnityEngine.Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).Count(r => r.enabled && r.name.StartsWith("Crystal Sixfold"));
                    if (count != 7) errors += "Missing one of six rays/centre effects.\n";
                }
                SoulBossPracticeChecks.Capture(practice, pattern.Id + "_" + frame + ".png", Output);
            }
        }
        var seen = new HashSet<string>(); bool moved = false;
        for (int scenario = 0; scenario < 3; scenario++)
        {
            practice.Invulnerable = true; practice.SetBattleMode(true); practice.Loop = false; practice.SetPaused(true);
            if (scenario == 2) practice.Session.SetPracticeEnrage(true);
            var boss = practice.Session.Monsters[0]; Vector2 start = boss.Position;
            for (int i = 0; i < 5; i++) practice.Session.Mercenaries[i].Position = boss.Position + new Vector2(scenario == 1 ? -10 : -2.5f, (i - 2) * 1.2f);
            Time.timeScale = 1; SoulExpeditionRunner.GameSpeed = 1; yield return null; yield return null;
            for (int tick = 0; tick < 1500; tick++)
            {
                practice.AdvanceSimulation(.05f); moved |= Vector2.Distance(start, boss.Position) > 2;
                foreach (var evt in practice.Session.CombatEvents) if (evt.Kind == SoulEventKind.Telegraph && evt.Actor == boss) seen.Add(evt.Label);
                yield return null;
            }
            if (!boss.Alive || practice.Session.Mercenaries.Any(h => !h.Alive)) errors += "Practice death.\n";
        }
        if (!moved) errors += "Boss never changes position.\n";
        if (practice.Patterns.Any(p => !seen.Contains(p.SkillName))) errors += "Live battles omitted " + string.Join(", ", practice.Patterns.Where(p => !seen.Contains(p.SkillName)).Select(p => p.SkillName)) + "\n";
        var focus = practice.Session.Monsters[0].Position; practice.World.FocusOn(focus); practice.Camera.transform.position = SoulWorldView.ToWorld(focus) + Vector3.back * 10;
        yield return null; yield return null; SoulBossPracticeChecks.Capture(practice, "Battle.png", Output);
        File.WriteAllText(Output + "/RenderTrace.txt", trace);
        File.WriteAllText(Output + "/Validation.txt", (errors.Length == 0 ? "PASSED\n" : "FAILED\n") + "Seven rendered patterns / constant body scale / reassembly buff presentation / near, far and enraged five-person fights / movement / death protection.\nSeen: " + string.Join(", ", seen) + "\n" + errors);
        File.Delete(Request); Application.logMessageReceived -= Record; Debug.Log("CRYSTAL GOLEM PLAY CHECKS " + (errors.Length == 0 ? "PASSED" : "FAILED"));
        if (Application.isBatchMode) EditorApplication.Exit(errors.Length == 0 ? 0 : 1); else EditorApplication.isPlaying = false;
    }
    static void Record(string message, string stack, LogType kind) { if (kind == LogType.Error || kind == LogType.Exception || kind == LogType.Assert) errors += message + "\n" + stack + "\n"; }
}
