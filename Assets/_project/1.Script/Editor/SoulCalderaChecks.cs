using System;
using System.Collections;
using System.IO;
using System.Linq;
using SoulMercenaries;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static partial class SoulMercenariesContentCreator
{
    public static void BuildAndCheckCalderaMaw()
    {
        var source = AssetDatabase.LoadAssetAtPath<SoulDungeonData>(DataPath + "/DungeonRuins.asset").Roster(5).Boss;
        string id = source.Id; var soul = source.DroppedSoul;
        int gold = source.Gold, experience = source.Experience;
        ApplyCalderaMaw();
        Require(source.Id == id && source.DroppedSoul == soul && source.Gold == gold && source.Experience == experience && source.Guardian,
            "floor 5 keeps its identity, soul and rewards");
        var patterns = source.Telegraphs.Concat(source.EnrageTelegraphs).Distinct().ToArray();
        Require(patterns.Length == 7 && source.EnrageTelegraphs[0].Id == "caldera_ultimate", "seven actions include an enrage-opening ultimate");
        Require(source.BossVisual.Mouths.Length == 80 && source.BossVisual.Sockets.Length == 7, "authored mouth and multiple vent anchors");
        RequirePortalBoss(AssetDatabase.LoadAssetAtPath<SoulDungeonData>(DataPath + "/DungeonRuins.asset"), 5);
        bool OnBody(Sprite frame, Vector2 local)
        {
            var pixels = new Texture2D(2, 2);
            try
            {
                pixels.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(frame.texture)));
                Vector2 point = local * frame.pixelsPerUnit + frame.pivot + frame.rect.position;
                return pixels.GetPixel(Mathf.RoundToInt(point.x), Mathf.RoundToInt(point.y)).a > .2f;
            }
            finally { UnityEngine.Object.DestroyImmediate(pixels); }
        }
        foreach (var pattern in patterns)
        {
            var motion = (SoulCalderaActionData)pattern.Action;
            if (motion.Kind == SoulCalderaMove.Shot || motion.Kind == SoulCalderaMove.Ultimate)
            {
                var release = motion.Frames[motion.Kind == SoulCalderaMove.Ultimate ? 8 : 4];
                Require(source.BossVisual.TryMouth(release, out var mouth) && OnBody(release, mouth), "release mouth lies on the drawn jaw " + pattern.Id);
            }
        }
        foreach (var pattern in patterns)
        {
            var action = (SoulCalderaActionData)pattern.Action;
            (int pulses, float move) Run(float delta)
            {
                var fight = DragonArena(source); var boss = fight.Monsters[0]; var hero = fight.Mercenaries[0];
                hero.Position = boss.Position + Vector2.right * 3;
                fight.PlayPracticePattern(pattern, hero); var cast = boss.BossCast;
                Require(cast.Context.State is SoulCalderaActionData.Execution && !boss.Invulnerable, "grounded execution " + pattern.Id);
                float hp = hero.Hp, maxMove = 0;
                Vector2 initial = boss.Position;
                int ticks = 0;
                bool secondWarned = false, shotCued = false;
                while (boss.BossCast != null && ticks++ < 1000)
                {
                    DragonCall(fight, "TickBossActions", delta);
                    maxMove = Mathf.Max(maxMove, Vector2.Distance(initial, boss.Position));
                    if (cast.Elapsed < cast.WindUp - .0001f)
                    {
                        Require(hero.Hp == hp, "no early ground impact " + pattern.Id);
                        if (action.Kind == SoulCalderaMove.Shed) Require(fight.Monsters.Count == 1, "no minions before shell detonation");
                    }
                    shotCued |= fight.CombatEvents.Any(e => e.Skill == action.Skill && e.Phase == SoulFxPhase.Approach);
                    if (action.Kind == SoulCalderaMove.Overdrive && cast.Areas.Count == 2)
                    {
                        var next = cast.Areas[1];
                        secondWarned |= !next.Struck && fight.Shared.BossWarnings.Contains(next)
                            && Vector2.Distance(next.Origin, initial) > 2;
                        float due = cast.WindUp + action.SecondAt;
                        Require(Mathf.Abs((next.WindUp - next.Elapsed) - (due - cast.Elapsed)) < .001f,
                            "second warning clock matches its scheduled impact");
                        Require(!fight.Shared.BossWarnings.Contains(cast.Areas[0]), "spent first vent does not reappear");
                    }
                }
                Require(ticks < 1000 && fight.Shared.BossWarnings.Count == 0, "action completes and removes all warnings " + pattern.Id);
                bool moving = action.Kind == SoulCalderaMove.Vent || action.Kind == SoulCalderaMove.Overdrive
                    || action.Kind == SoulCalderaMove.Shot || action.Kind == SoulCalderaMove.Ultimate || action.Kind == SoulCalderaMove.Shed;
                Require(!moving || maxMove > .8f, "actual recoil or shedding movement " + pattern.Id);
                if (action.Kind == SoulCalderaMove.Overdrive) Require(secondWarned, "second vent is warned at its new real position");
                if (action.Kind == SoulCalderaMove.Shot || action.Kind == SoulCalderaMove.Ultimate)
                {
                    Require(shotCued && fight.CombatEvents.Count(e => e.Skill == action.Skill && e.Phase == SoulFxPhase.Approach) == 1,
                        "one mouth projectile launch " + pattern.Id);
                    int release = action.Kind == SoulCalderaMove.Ultimate ? 8 : 4;
                    Require(action.FrameAt(action.LaunchAt(pattern.WindUp) + .001f, pattern.WindUp) == release,
                        "projectile launch coincides with the open mouth " + pattern.Id);
                }
                int impacts = fight.CombatEvents.Count(e => e.Skill == action.Skill && e.Phase == SoulFxPhase.Land);
                int expected = action.Kind == SoulCalderaMove.Shed ? 3 : action.Kind == SoulCalderaMove.Open ? 4
                    : action.Kind == SoulCalderaMove.Overdrive ? 2 : 1;
                Require(impacts == expected, "authored impact count " + pattern.Id);
                if (action.Kind == SoulCalderaMove.Shed)
                {
                    var children = fight.Monsters.Where(m => m.Summoner == boss).ToArray();
                    Require(children.Length == 3 && children.All(m => m.Summoned && !m.Data.Guardian && m.Data.DroppedSoul == null
                        && m.Data.Gold == 0 && m.Data.Experience == 0 && m.Data.Telegraphs.Length == 0
                        && m.Data.BossVisual.WorldWidth == 1.6f && fight.Map.Clear(m.Position, m.Stats.Radius)),
                        "three mercenary-sized shell offspring without recursive casts or rewards");
                    Require(cast.Areas.All(area => children.Any(m => Vector2.Distance(m.Position, area.Origin) < .01f)),
                        "offspring emerge at the three actual shell impact points");
                }
                return (cast.Pulses, maxMove);
            }
            var fine = Run(.02f); var coarse = Run(.2f);
            Require(fine.pulses == coarse.pulses && Mathf.Abs(fine.move - coarse.move) < .05f, "step-independent damage and recoil " + pattern.Id);
            Require(action.Frames.All(f => f != null) && action.Frames.Length >= 12, "complete full-body animation " + pattern.Id);
        }
        var shed = patterns.Single(p => p.Id == "caldera_shed");
        var brood = DragonArena(source); var parent = brood.Monsters[0]; var observer = brood.Mercenaries[0];
        for (int castIndex = 0; castIndex < 3; castIndex++)
        {
            observer.Position = parent.Position + Vector2.right * 3;
            Require(brood.PlayPracticePattern(shed, observer), "repeated shedding starts");
            for (int i = 0; i < 80; i++) DragonCall(brood, "TickBossActions", .05f);
            Require(brood.Monsters.Count(m => m.Alive && m.Summoner == parent) == Mathf.Min((castIndex + 1) * 3, 6), "shedding caps living offspring at six");
        }
        var childrenBefore = brood.Monsters.Where(m => m.Summoner == parent).Select(m => m.Position).ToArray();
        observer.Position += Vector2.right * 4;
        for (int i = 0; i < 240; i++) brood.TickPracticePattern(.05f);
        Require(brood.Monsters.Where(m => m.Summoner == parent).Where((m, i) => Vector2.Distance(m.Position, childrenBefore[i]) > .5f).Any(), "offspring pursue the observer");
        Require(brood.CombatEvents.Any(e => e.Kind == SoulEventKind.Attack && e.Actor is SoulMonster child && child.Summoner == parent),
            "offspring attacks actually resolve in pattern observation");
        parent.Hp = 0; brood.TickPracticePattern(.05f);
        Require(brood.Monsters.All(m => !m.Alive), "offspring disappear when their parent dies");
        var canceledShed = DragonArena(source);
        Require(canceledShed.PlayPracticePattern(shed, canceledShed.Mercenaries[0]), "canceled shedding starts");
        canceledShed.Monsters[0].Hp = 0; canceledShed.TickPracticePattern(.05f);
        Require(canceledShed.Monsters.Count == 1 && canceledShed.Shared.BossWarnings.Count == 0, "interrupted shedding never spawns offspring");
        var vent = patterns.Single(p => p.Id == "caldera_vent");
        var wall = DragonArena(source); var wallBoss = wall.Monsters[0];
        wallBoss.Position = new Vector2(2.1f, 14); wall.Mercenaries[0].Position = new Vector2(6, 14);
        wall.PlayPracticePattern(vent, wall.Mercenaries[0]);
        for (int i = 0; i < 90; i++) DragonCall(wall, "TickBossActions", .05f);
        Require(wall.Map.Clear(wallBoss.Position, wallBoss.Stats.Radius) && wallBoss.BossCast == null, "recoil stops at walls and still completes");
        var paused = DragonArena(source); var pausing = paused.Monsters[0];
        paused.PlayPracticePattern(patterns.Single(p => p.Id == "caldera_ultimate"), paused.Mercenaries[0]);
        var execution = pausing.BossCast;
        DragonCall(paused, "TickBossActions", 1.7f);
        float age = execution.Elapsed; Vector2 position = pausing.Position;
        pausing.DownTime = 1;
        DragonCall(paused, "TickBossActions", .2f);
        Require(execution.Elapsed == age && pausing.Position == position, "control holds launch, warning and recoil clocks");
        pausing.Hp = 0; DragonCall(paused, "TickBossActions", .1f);
        Require(pausing.BossCast == null && paused.Shared.BossWarnings.Count == 0, "death cleans delayed impact");
        var a = DragonArena(source); var b = DragonArena(source);
        a.PlayPracticePattern(vent, a.Mercenaries[0]); b.PlayPracticePattern(vent, b.Mercenaries[0]);
        Require(!ReferenceEquals(a.Monsters[0].BossCast.Context.State, b.Monsters[0].BossCast.Context.State), "shared assets have isolated per-cast state");
        Directory.CreateDirectory("Docs/Art/CalderaMaw");
        File.WriteAllText("Docs/Art/CalderaMaw/Validation.txt", "PASSED\nSeven actions / preserved identity and rewards / authored mouth and vent anchors / impact counts / simulation-step-independent recoil and pulses / delayed second warnings / real projectile release timing / walls / control pause / death cleanup / state isolation.\n");
        Debug.Log("CALDERA CORE CHECKS PASSED");
        ValidateAbyssDragon();
        SoulCalderaPracticeChecks.Run();
    }
}

public static class SoulCalderaPracticeChecks
{
    const string Request = "Temp/CalderaPractice.request", Output = "Docs/Art/CalderaMaw/Practice";
    static string errors;
    [InitializeOnLoadMethod] static void Install()
    { if (File.Exists(Request)) EditorApplication.playModeStateChanged += Start; }
    public static void Run()
    {
        SoulBossPracticeSceneCreator.Build(5); EditorSceneManager.OpenScene(SoulBossPracticeSceneCreator.ScenePath);
        Directory.CreateDirectory("Temp"); File.WriteAllText(Request, "check");
        EditorApplication.playModeStateChanged -= Start; EditorApplication.playModeStateChanged += Start;
        EditorApplication.isPlaying = true;
    }
    static void Start(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredPlayMode || !File.Exists(Request)) return;
        errors = ""; Application.logMessageReceived += Record;
        var practice = UnityEngine.Object.FindFirstObjectByType<SoulBossPractice>();
        practice.StartCoroutine(Check(practice));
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
        if (practice.Floor != 5 || practice.World.AppearanceFloor != 5) errors += "The selected floor is not shown with its own environment.\n";
        for (int i = 0; i < practice.Patterns.Length; i++)
        {
            practice.SelectPattern(i); practice.Loop = false; practice.SetPaused(true);
            Time.timeScale = 1; SoulExpeditionRunner.GameSpeed = 1;
            var pattern = practice.Patterns[i]; var action = (SoulCalderaActionData)pattern.Action;
            var cast = practice.Session.Monsters[0].BossCast;
            if (cast == null || cast.Area.Data != pattern)
            {
                errors += "Selected pattern did not start: " + pattern.Id + "\n";
                continue;
            }
            var beforeHp = practice.Session.Mercenaries.Select(h => h.Hp).ToArray();
            bool damaged = false;
            float[] shots = action.Kind == SoulCalderaMove.Ultimate ? new[] { action.LaunchAt(pattern.WindUp) - .1f, action.LaunchAt(pattern.WindUp) + .1f, pattern.WindUp + .05f }
                : action.Kind == SoulCalderaMove.Shot ? new[] { action.LaunchAt(pattern.WindUp) + .1f, pattern.WindUp + .05f }
                : action.Kind == SoulCalderaMove.Overdrive ? new[] { pattern.WindUp + .1f, pattern.WindUp + .8f, pattern.WindUp + action.SecondAt + .1f }
                : action.Kind == SoulCalderaMove.Shed ? new[] { .95f, 1.55f, pattern.WindUp + .05f, pattern.WindUp + .9f }
                : action.Kind == SoulCalderaMove.Open ? new[] { pattern.WindUp + .05f, pattern.WindUp + .7f }
                : new[] { pattern.WindUp + .05f, pattern.WindUp + .55f };
            float elapsed = 0;
            for (int frame = 0; frame < shots.Length; frame++)
            {
                while (elapsed < shots[frame] - .001f)
                {
                    practice.AdvanceSimulation(.05f); elapsed += .05f;
                    damaged |= practice.Session.Mercenaries.Where((h, n) => h.Hp < beforeHp[n] - .001f).Any();
                    yield return new WaitForSeconds(.05f);
                }
                yield return null;
                SoulBossPracticeChecks.Capture(practice, pattern.Id + "_" + frame + ".png", Output);
            }
            if (practice.Session.Mercenaries.Any(h => !h.Alive || !h.PreventDeath)) errors += "An observer is not protected from death.\n";
            if (action.Kind == SoulCalderaMove.Shed && practice.Session.Monsters.Count(m => m.Alive && m.Summoner == practice.Session.Monsters[0]) != 3)
                errors += "Shedding observation did not show three living miniature bosses.\n";
            if (action.Kind == SoulCalderaMove.Clamp)
            {
                if (!damaged || cast.Pulses != 1) errors += "Clamp preview did not close on and damage the observers exactly once.\n";
                for (int position = 0; position < 4; position++)
                {
                    practice.MoveObservers(); practice.Loop = false; practice.SetPaused(true);
                    if (practice.Session.Monsters[0].BossCast == null) errors += "Clamp cannot start at observer position " + position + ".\n";
                    yield return null; yield return null;
                }
            }
        }
        practice.SetBattleMode(true); practice.Loop = false; practice.Invulnerable = false;
        practice.Session.Monsters[0].PreventDeath = true;
        practice.SetPaused(true); Time.timeScale = 1; SoulExpeditionRunner.GameSpeed = 1;
        var used = new System.Collections.Generic.HashSet<string>();
        for (int i = 0; i < 500; i++)
        {
            practice.AdvanceSimulation(.05f);
            foreach (var evt in practice.Session.CombatEvents)
                if (evt.Kind == SoulEventKind.Telegraph && evt.Actor == practice.Session.Monsters[0]) used.Add(evt.Label);
            yield return new WaitForSeconds(.015f);
        }
        // Distant targets exercise the mortar; the enraged state exercises the chained vent.
        practice.ResetRun(); practice.Loop = false; practice.SetPaused(true);
        Time.timeScale = 1; SoulExpeditionRunner.GameSpeed = 1;
        var distantBoss = practice.Session.Monsters[0]; distantBoss.PreventDeath = true;
        for (int i = 0; i < practice.Session.Mercenaries.Count; i++)
            practice.Session.Mercenaries[i].Position = distantBoss.Position + new Vector2(-9, (i - 2) * .8f);
        yield return null; yield return null;
        for (int i = 0; i < 180; i++)
        {
            practice.AdvanceSimulation(.05f);
            foreach (var evt in practice.Session.CombatEvents)
                if (evt.Kind == SoulEventKind.Telegraph && evt.Actor == distantBoss) used.Add(evt.Label);
            yield return new WaitForSeconds(.015f);
        }
        practice.ResetRun(); practice.Loop = false; practice.SetPaused(true);
        Time.timeScale = 1; SoulExpeditionRunner.GameSpeed = 1;
        var enragedBoss = practice.Session.Monsters[0]; enragedBoss.PreventDeath = true;
        practice.Session.SetPracticeEnrage(true);
        yield return null; yield return null;
        for (int i = 0; i < 600; i++)
        {
            practice.AdvanceSimulation(.05f);
            foreach (var evt in practice.Session.CombatEvents)
                if (evt.Kind == SoulEventKind.Telegraph && evt.Actor == enragedBoss) used.Add(evt.Label);
            yield return new WaitForSeconds(.015f);
        }
        if (practice.Session.Mercenaries.Any(h => !h.Alive) || used.Count < 3) errors += "Five-person combat did not stay live or use varied patterns.\n";
        if (practice.Patterns.Any(p => !used.Contains(p.SkillName))) errors += "Live distance/enrage scenarios omitted a pattern.\n";
        var focus = practice.Session.Monsters[0].Position;
        practice.World.FocusOn(focus);
        practice.Camera.transform.position = SoulWorldView.ToWorld(focus) + Vector3.back * 10;
        yield return null; yield return null;
        SoulBossPracticeChecks.Capture(practice, "Battle.png", Output);
        Directory.CreateDirectory(Output);
        File.WriteAllText(Output + "/Validation.txt", (string.IsNullOrEmpty(errors) ? "PASSED\n" : "FAILED\n")
            + "Seven animated patterns / mouth projectile, recoil and ultimate impact captures / selected floor environment / five-person combat and protected mercenaries.\nPatterns seen: " + string.Join(", ", used) + "\n" + errors);
        File.Delete(Request); Application.logMessageReceived -= Record;
        Debug.Log("CALDERA PLAY CHECKS " + (string.IsNullOrEmpty(errors) ? "PASSED" : "FAILED"));
        if (Application.isBatchMode) EditorApplication.Exit(string.IsNullOrEmpty(errors) ? 0 : 1);
        else EditorApplication.isPlaying = false;
    }
    static void Record(string message, string stack, LogType kind)
    { if (kind == LogType.Error || kind == LogType.Exception || kind == LogType.Assert) errors += message + "\n" + stack + "\n"; }
}
