using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using SoulMercenaries;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static partial class SoulMercenariesContentCreator
{
    public static void CheckBossPatternPresentation() => CheckPatternPresentation(1);
    public static void CheckDragonPatternPresentation() => CheckPatternPresentation(8);

    static void CheckPatternPresentation(int firstFloor)
    {
        var dungeon = AssetDatabase.LoadAssetAtPath<SoulDungeonData>(DataPath + "/DungeonRuins.asset");
        if (firstFloor == 1)
        {
            var sweepPattern = dungeon.Roster(2).Boss.Telegraphs.Single(p => p.Action is SoulToadActionData toad && toad.Kind == SoulToadMove.Sweep);
            var sweepFight = DragonArena(dungeon.Roster(2).Boss);
            var sweeper = sweepFight.Monsters[0]; var observer = sweepFight.Mercenaries[0];
            observer.Position = sweeper.Position + Vector2.right * 3;
            Require(sweepFight.PlayPracticePattern(sweepPattern, observer), "swept tongue fixture starts");
            var sweeping = sweeper.BossCast; var sweepAction = (SoulToadActionData)sweeping.Action;
            observer.Position = sweeping.Area.Origin + SoulToadActionData.Turn(sweeping.Area.Direction, -sweeping.Area.Width * .25f) * sweeping.Area.Size * .9f;
            float hp = observer.Hp;
            sweepAction.ApplyPulse(sweeping.Context, 0); sweepAction.ApplyPulse(sweeping.Context, .5f);
            Require(observer.Hp < hp, "tongue hits a body crossed between sampled angles");
            hp = observer.Hp; sweepAction.ApplyPulse(sweeping.Context, .5f);
            Require(observer.Hp == hp, "tongue overlap does not hit the same body twice");
        }
        CheckCataclysm(dungeon.ChallengeBosses[7]);
        var rows = new StringBuilder("Floor\tPortal\tEnraged\tPattern\tStep\tPulses\tLandFx\tResult\n");
        int total = 0;
        for (int floor = firstFloor; floor <= 8; floor++)
            foreach (bool portal in new[] { false, true })
                foreach (bool enraged in new[] { false, true })
                {
                    var source = SoulBossPractice.BossOf(dungeon, floor, portal);
                    Require(SoulBossPractice.Practicable(source), "practicable boss " + floor + "/" + portal);
                    var patterns = enraged ? source.EnrageTelegraphs : source.Telegraphs;
                    foreach (var pattern in patterns.Distinct())
                        foreach (float step in new[] { .02f, .2f })
                        {
                            string label = floor + "/" + portal + "/" + enraged + "/" + pattern.Id + "/" + step;
                            var fight = DragonArena(source);
                            var boss = fight.Monsters[0]; var hero = fight.Mercenaries[0];
                            hero.PreventDeath = true;
                            float range = SoulSkillUsePolicy.Range(boss, pattern.Action.Skill);
                            hero.Position = boss.Position + Vector2.right * Mathf.Min(4, range * .65f);
                            fight.SetPracticeEnrage(enraged);
                            Require(fight.PlayPracticePattern(pattern, hero), "starts " + label);
                            var cast = boss.BossCast; var action = cast.Action;
                            Require(action.Frames.Length > 0 && action.Frames.All(s => s != null), "body frames " + label);
                            boss.DownTime = 1;
                            DragonCall(fight, "TickBossActions", step);
                            Require(cast.Elapsed == 0, "control pauses action " + label);
                            boss.DownTime = 0;
                            float limit = cast.WindUp + action.ActiveTime + action.Recovery + 1;
                            int ticks = 0;
                            while (boss.BossCast != null && ticks++ * step < limit)
                            {
                                int frame = action.FrameAt(cast.Elapsed, cast.WindUp);
                                Require(frame >= 0 && frame < action.Frames.Length, "frame index " + label);
                                DragonCall(fight, "TickBossActions", step);
                                DragonCall(fight, "TickBossDrops");
                                Require(fight.Map.Clear(boss.Position, boss.Stats.Radius), "reachable movement " + label);
                            }
                            Require(boss.BossCast == null && cast.Pulses > 0, "completes " + label);
                            if (action is SoulDragonCataclysmActionData) Require(cast.Pulses == 4, "all cataclysm eruptions " + label);
                            if (action is SoulBossSequenceActionData sequence)
                                Require(cast.Pulses == sequence.Steps.Length, "all sequence strikes " + label);
                            if (action is SoulBurrowerActionData burrower && burrower.Kind != SoulBurrowerMove.Plough)
                                Require(cast.Pulses == (burrower.Kind == SoulBurrowerMove.Burrow ? 2 : burrower.Impacts), "all burrower strikes " + label);
                            for (int i = 0; i < 120 && fight.BossAftermath.Count > 0; i++) DragonCall(fight, "TickBossActions", .05f);
                            Require(fight.Shared.BossWarnings.Count == 0 && fight.BossDrops.Count == 0 && fight.BossAftermath.Count == 0,
                                "warning cleanup " + label);
                            int land = fight.CombatEvents.Count(e => e.Kind == SoulEventKind.SkillFx && e.Phase == SoulFxPhase.Land && e.BossAction == action);
                            bool tongue = action is SoulToadActionData toad && (toad.Kind == SoulToadMove.Harpoon || toad.Kind == SoulToadMove.Sweep);
                            Require(land > 0 || action is SoulBossDropActionData || tongue, "impact effect events " + label);
                            Require(fight.CombatEvents.All(e => !float.IsNaN(e.Point.x) && !float.IsNaN(e.Point.y)), "finite effects " + label);
                            rows.AppendLine($"{floor}\t{portal}\t{enraged}\t{pattern.SkillName}\t{step}\t{cast.Pulses}\t{land}\tPASS");
                            total++;
                            if (step > .1f)
                            {
                                var interrupted = DragonArena(source); var caster = interrupted.Monsters[0];
                                interrupted.Mercenaries[0].Position = caster.Position + Vector2.right * Mathf.Min(4, range * .65f);
                                Require(interrupted.PlayPracticePattern(pattern, interrupted.Mercenaries[0]), "cancellation starts " + label);
                                caster.Hp = 0;
                                DragonCall(interrupted, "TickBossActions", .1f); DragonCall(interrupted, "TickBossDrops");
                                Require(caster.BossCast == null && interrupted.Shared.BossWarnings.Count == 0 && interrupted.BossDrops.Count == 0,
                                    "death clears warnings and deployment " + label);
                            }
                        }
                }
        string output = firstFloor == 8 ? SoulBossPresentationChecks.DragonOutput : SoulBossPresentationChecks.Output;
        Directory.CreateDirectory(output);
        File.WriteAllText(output + "/Simulation.tsv", rows.ToString());
        Debug.Log("BOSS PRESENTATION SIMULATION PASSED " + total);
    }

    static void CheckCataclysm(SoulMonsterData source)
    {
        var pattern = SoulBossPractice.ActionPatterns(source).Single(p => p.Id == "dragon_cataclysm");
        var action = (SoulDragonCataclysmActionData)pattern.Action;
        var fight = DragonArena(source); var boss = fight.Monsters[0]; var hero = fight.Mercenaries[0];
        Require(fight.PlayPracticePattern(pattern, hero), "cataclysm starts");
        var cast = boss.BossCast;
        Require(cast.Areas.Count == 4 && cast.Areas[0].Shape == SoulAreaShape.Circle && cast.Areas[3].Shape == SoulAreaShape.Ring,
            "cataclysm moves outward from centre and ends with an inner safe zone");
        for (int strike = 0; strike < 4; strike++)
        {
            float due = action.ImpactAt(cast.WindUp, strike);
            while (cast.Elapsed < due - .06f) DragonCall(fight, "TickBossActions", .02f);
            var area = cast.Areas[strike];
            Require(fight.Shared.BossWarnings.Contains(area) && Mathf.Abs(area.WindUp - area.Elapsed - (due - cast.Elapsed)) < .002f,
                "cataclysm warning matches strike " + strike);
            float radius = area.Shape == SoulAreaShape.Circle ? area.Size * .5f : (area.Width + area.Size) * .5f;
            hero.Position = area.Origin + Vector2.right * radius;
            float hp = hero.Hp;
            while (cast.Elapsed < due - .025f)
            {
                DragonCall(fight, "TickBossActions", .01f);
                Require(hero.Hp == hp, "no early cataclysm damage " + strike);
            }
            while (cast.Pulses <= strike) DragonCall(fight, "TickBossActions", .01f);
            Require(hero.Hp < hp && !fight.Shared.BossWarnings.Contains(area), "cataclysm strike and warning clear " + strike);
        }
        var safe = DragonArena(source); boss = safe.Monsters[0]; hero = safe.Mercenaries[0];
        Require(safe.PlayPracticePattern(pattern, hero), "cataclysm safe-zone fixture starts");
        cast = boss.BossCast;
        hero.Position = boss.Position + Vector2.right * 2;
        while (cast.Pulses < 3) DragonCall(safe, "TickBossActions", .02f);
        float pausedAt = cast.Elapsed;
        boss.DownTime = 1; DragonCall(safe, "TickBossActions", .2f);
        Require(cast.Elapsed == pausedAt, "control pauses cataclysm between eruptions");
        boss.DownTime = 0;
        hero.CurrentTarget = boss; hero.Position = boss.Position + Vector2.right * 5;
        object[] escape = { hero, cast.Areas[3], Vector2.zero };
        Require((bool)DragonCall(safe, "SafeSpot", escape) && Vector2.Distance((Vector2)escape[2], boss.Position) < cast.Areas[3].Width,
            "native avoidance can reach the final inner refuge");
        hero.Position = boss.Position + Vector2.right * 2;
        float before = hero.Hp;
        while (cast.Pulses < 4) DragonCall(safe, "TickBossActions", .02f);
        Require(hero.Hp == before, "final cataclysm leaves reachable inner refuge");
        Require(pattern.Action.Skill.Cooldown >= 20, "cataclysm cannot immediately repeat");
    }
}

public static class SoulBossPresentationChecks
{
    public const string Output = "output/validation/boss-patterns";
    public const string DragonOutput = "output/validation/dragon-patterns";
    const string Request = "Temp/BossPresentation.request";
    static string errors;

    [InitializeOnLoadMethod]
    static void Install()
    {
        if (File.Exists(Request)) EditorApplication.playModeStateChanged += OnPlay;
    }

    [MenuItem(ProjectKMenu.SoulDev + "전체 보스 패턴·연출 검증")]
    public static void Run()
    {
        SoulMercenariesContentCreator.CheckBossPatternPresentation();
        Begin("check");
    }

    [MenuItem(ProjectKMenu.SoulDev + "8층 드래곤 패턴·연출 검증")]
    public static void RunDragon()
    {
        SoulMercenariesContentCreator.CheckDragonPatternPresentation();
        Begin("dragon");
    }

    static void Begin(string mode)
    {
        EditorSceneManager.OpenScene(SoulBossPracticeSceneCreator.ScenePath);
        Directory.CreateDirectory("Temp"); File.WriteAllText(Request, mode);
        EditorApplication.playModeStateChanged -= OnPlay;
        EditorApplication.playModeStateChanged += OnPlay;
        EditorApplication.isPlaying = true;
    }

    static void OnPlay(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredPlayMode || !File.Exists(Request)) return;
        errors = ""; Application.logMessageReceived += Record;
        var practice = UnityEngine.Object.FindFirstObjectByType<SoulBossPractice>();
        practice.StartCoroutine(Check(practice));
    }

    static IEnumerator Check(SoulBossPractice practice)
    {
        yield return null; yield return null;
        var shaker = practice.Camera.GetComponent<CameraShaker>() ?? practice.Camera.gameObject.AddComponent<CameraShaker>();
        shaker.enabled = false;
        var rows = new StringBuilder("Floor\tPortal\tPattern\tRenderedSamples\tResult\n");
        bool dragonOnly = File.ReadAllText(Request) == "dragon";
        string output = dragonOnly ? DragonOutput : Output;
        int total = 0;
        for (int floor = dragonOnly ? 8 : 1; floor <= 8; floor++)
            foreach (bool portal in new[] { false, true })
            {
                practice.SelectFloor(floor, portal);
                for (int index = 0; index < practice.Patterns.Length; index++)
                {
                    practice.SelectPattern(index); practice.Loop = false; practice.SetPaused(true);
                    Time.timeScale = 1; SoulExpeditionRunner.GameSpeed = 1;
                    yield return null; yield return null;
                    var boss = practice.Session.Monsters[0]; var cast = boss.BossCast;
                    var pattern = practice.Patterns[index]; var action = pattern.Action;
                    if (cast == null) { errors += "Cast missing " + floor + "/" + pattern.Id + "\n"; continue; }
                    int samples = 0, errorCount = errors.Length;
                    float end = cast.WindUp + action.ActiveTime + action.Recovery;
                    var moments = new List<float> { cast.WindUp * .65f, cast.WindUp + .04f,
                        cast.WindUp + action.ActiveTime * .5f, cast.WindUp + action.ActiveTime + .04f };
                    if (action is SoulBossSequenceActionData sequence)
                        for (int strike = 0; strike < sequence.Steps.Length; strike++) moments.Add(cast.WindUp + sequence.HitAt(strike) + .06f);
                    if (action is SoulBurrowerActionData burrower)
                        for (int strike = 0; strike < burrower.Impacts; strike++) moments.Add(burrower.ImpactAt(cast.WindUp, strike) + .06f);
                    if (action is SoulToadActionData toad && toad.Kind == SoulToadMove.Bloom)
                        for (int bloom = 0; bloom < 3; bloom++) moments.Add(cast.WindUp + toad.BloomLead + bloom * toad.BloomInterval + .06f);
                    if (action is SoulLakeMawActionData lake && lake.Kind == SoulLakeMawMove.Ultimate)
                        for (int wave = 0; wave < lake.UltimateWaves; wave++) moments.Add(lake.ReleaseAt(cast.WindUp) + wave * lake.WaveInterval + .06f);
                    if (action is SoulCalderaActionData caldera && caldera.Kind == SoulCalderaMove.Overdrive)
                        moments.Add(cast.WindUp + caldera.SecondAt + .06f);
                    if (action.Airborne) moments.Add(cast.WindUp + action.ActiveTime + action.Recovery * action.LandingAt + .06f);
                    if (action is SoulDragonCataclysmActionData cataclysm)
                        for (int strike = 0; strike < 4; strike++) moments.Add(cataclysm.ImpactAt(cast.WindUp, strike) + .2f);
                    if (pattern.Id == "dragon_sky_bomb") moments.Add(cast.WindUp + action.PulseInterval * .5f - .25f);
                    float sampled = 0;
                    foreach (float moment in moments.Distinct().OrderBy(t => t))
                    {
                        practice.AdvanceSimulation(Mathf.Max(0, moment - sampled));
                        sampled = moment;
                        yield return null; yield return null;
                        var view = practice.World.GetComponentsInChildren<SoulUnitView>().FirstOrDefault(v => v.Unit == boss);
                        if (view == null || view.BodySprite == null) errors += "Body missing " + floor + "/" + pattern.Id + "\n";
                        foreach (var renderer in practice.World.GetComponentsInChildren<Renderer>())
                            if (renderer.enabled && (float.IsNaN(renderer.bounds.size.x) || float.IsInfinity(renderer.bounds.size.x)))
                                errors += "Invalid effect bounds " + floor + "/" + pattern.Id + "\n";
                        if (floor == 8 && moment > cast.WindUp && moment < cast.WindUp + action.ActiveTime
                            && (pattern.Id == "dragon_breath" || pattern.Id == "dragon_sweep"))
                        {
                            var cones = practice.World.GetComponentsInChildren<SoulBossBreathCone>();
                            if (cones.Length != 1) errors += "Breath surface count " + cones.Length + " " + pattern.Id + "\n";
                        }
                        if (pattern.Id == "dragon_cataclysm")
                        {
                            var effect = practice.World.GetComponentInChildren<SoulDragonCataclysmFx>();
                            var ground = effect != null ? effect.GetComponentsInChildren<SpriteRenderer>().FirstOrDefault(r => r.name == "Molten Ground Fractures") : null;
                            if (ground == null || cast.Pulses == 4 && ground.sprite.texture.GetPixel(256, 256).a > 0)
                                errors += "Cataclysm fractures cover safe centre or are missing\n";
                            var vent = effect != null ? effect.GetComponentsInChildren<SpriteRenderer>().FirstOrDefault(r => r.name.StartsWith("Fissure Eruption")) : null;
                            if (vent == null || vent.sprite.texture.GetPixel(16, 10).a < .9f)
                                errors += "Cataclysm fire core is too transparent\n";
                            if (cast.Pulses == 4 && moment <= ((SoulDragonCataclysmActionData)action).ImpactAt(cast.WindUp, 3) + .25f && effect != null
                                && effect.GetComponentsInChildren<SpriteRenderer>().Count(r => r.name.StartsWith("Fissure Eruption") && r.enabled && r.transform.localScale.y > .2f) < 20)
                                errors += "Cataclysm eruption missing\n";
                        }
                        SoulBossPracticeChecks.Capture(practice, $"{floor}_{(portal ? "portal" : "normal")}_{pattern.Id}_{samples}.png", output);
                        samples++;
                    }
                    practice.AdvanceSimulation(Mathf.Max(0, end - sampled) + 8);
                    yield return null; yield return null;
                    if (boss.BossCast != null || practice.Session.Shared.BossWarnings.Count > 0)
                        errors += "Cast or warning remains " + floor + "/" + pattern.Id + "\n";
                    rows.AppendLine($"{floor}\t{portal}\t{pattern.SkillName}\t{samples}\t{(errors.Length == errorCount ? "PASS" : "FAIL")}");
                    total++;
                }
            }
        File.WriteAllText(output + "/Rendering.tsv", rows.ToString());
        File.WriteAllText(output + "/Validation.txt", (errors.Length == 0 ? "PASSED\n" : "FAILED\n") + total
            + " normal and portal patterns, preparation / active / recovery / sequential strikes / delayed blooms / aerial landing.\n" + errors);
        File.Delete(Request); Application.logMessageReceived -= Record;
        Debug.Log("BOSS PRESENTATION PLAY CHECKS " + (errors.Length == 0 ? "PASSED" : "FAILED") + " " + total);
        if (Application.isBatchMode) EditorApplication.Exit(errors.Length == 0 ? 0 : 1);
        else EditorApplication.isPlaying = false;
    }

    static void Record(string message, string stack, LogType kind)
    {
        if (kind == LogType.Error || kind == LogType.Exception || kind == LogType.Assert) errors += message + "\n" + stack + "\n";
    }
}
