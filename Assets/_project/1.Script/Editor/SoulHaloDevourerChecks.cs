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
    public static void BuildAndCheckHaloDevourer()
    {
        ApplyHaloDevourer();
        // The portal's 심판의 포식자 carries every action; the dungeon's 성환의 포식자 is the same creature, smaller, with fewer.
        var halls = AssetDatabase.LoadAssetAtPath<SoulDungeonData>(DataPath + "/DungeonRuins.asset");
        var lesser = halls.Roster(7).Boss; var boss = halls.ChallengeBosses[6];
        Require(lesser.BossVisual != null && lesser.DroppedSoul != null && lesser.Guardian, "floor 7 keeps its guardian and soul");
        var all = boss.Telegraphs.Concat(boss.EnrageTelegraphs).Distinct().ToArray();
        Require(all.Length == 8 && boss.BossVisual.Run.Length == 8, "eight independent actions and eight authored movement frames");
        var lesserAll = lesser.Telegraphs.Concat(lesser.EnrageTelegraphs).Distinct().ToArray();
        Require(lesserAll.Length == 7 && lesserAll.All(all.Contains) && !lesserAll.Any(t => t.Id == "halo_resonance")
            && lesser.BossVisual.WorldWidth < boss.BossVisual.WorldWidth, "the dungeon's is smaller and leaves out the synchronized fire");
        foreach (var pattern in all)
        {
            int Count(float step)
            {
                var session = DragonArena(boss); var caster = session.Monsters[0];
                Require(session.PlayPracticePattern(pattern, session.Mercenaries[0]), "starts " + pattern.Id);
                var cast = caster.BossCast;
                while (cast.Elapsed < cast.WindUp + pattern.Action.ActiveTime + .01f)
                { DragonCall(session, "TickBossActions", step); DragonCall(session, "TickBossDrops"); }
                int pulses = cast.Pulses;
                DragonCall(session, "TickBossActions", pattern.Action.Recovery + .5f);
                Require(caster.BossCast == null && session.Shared.BossWarnings.Count == 0, "cleanup " + pattern.Id);
                return pulses;
            }
            Require(Count(.02f) == Count(.2f), "step-independent strikes " + pattern.Id);
            int frames = pattern.Id == "halo_combo" || pattern.Id == "halo_cross" ? 12 : 8;
            Require(pattern.Action.Frames.Length == frames && pattern.Action.Frames.All(f => f != null), "complete animation " + pattern.Id);
        }
        var combo = all.Single(p => p.Id == "halo_combo");
        var fight = DragonArena(boss); var monster = fight.Monsters[0]; var hero = fight.Mercenaries[0];
        fight.PlayPracticePattern(combo, hero); var execution = monster.BossCast;
        execution.Area.Seen.Add(hero); execution.Area.Missed.Add(hero); execution.Area.Caught.Add(hero);
        Vector2 first = execution.Area.Origin;
        while (execution.Pulses == 0) DragonCall(fight, "TickBossActions", .02f);
        Require(execution.Area.Origin != first && Mathf.Approximately(execution.Area.WindUp, .4f),
            "next arm gets its own location and readable delay");
        Require(!execution.Area.Seen.Contains(hero) && !execution.Area.Missed.Contains(hero) && !execution.Area.Caught.Contains(hero),
            "next arm resets recognition rather than inheriting the prior reaction");
        var triple = (SoulBossSequenceActionData)combo.Action;
        Require(triple.FrameAt(combo.WindUp + .001f, combo.WindUp) == 3
            && triple.FrameAt(combo.WindUp + .401f, combo.WindUp) == 6
            && triple.FrameAt(combo.WindUp + 1.051f, combo.WindUp) == 9, "three contacts coincide with left, right and double-arm art");
        while (execution.Pulses < 3) DragonCall(fight, "TickBossActions", .02f);
        Require(execution.Area.Shape == SoulAreaShape.Circle && execution.Area.Size == 3.6f, "third blow is a heavy radial crush");
        var cross = all.Single(p => p.Id == "halo_cross");
        var crossed = DragonArena(boss); var xBoss = crossed.Monsters[0];
        crossed.PlayPracticePattern(cross, crossed.Mercenaries[0]); var xCast = xBoss.BossCast;
        Require(xCast.Areas.Count == 2 && Mathf.Abs(Vector2.Dot(xCast.Areas[0].Direction, xCast.Areas[1].Direction)) < .001f,
            "both diagonals are warned together");
        DragonCall(crossed, "TickBossActions", cross.WindUp + .03f);
        Require(xCast.Pulses == 2 && xCast.HitTargets.Count == 1, "X cut is simultaneous and does not double-hit its intersection");
        CheckHaloArmy(boss, all);
        foreach (var id in new[] { "halo_eye", "halo_seal", "halo_wave" })
        {
            var arena = DragonArena(boss); var enemy = arena.Monsters[0]; var observer = arena.Mercenaries[0];
            var data = all.Single(p => p.Id == id);
            arena.PlayPracticePattern(data, observer);
            observer.Position = id == "halo_wave" ? enemy.Position + Vector2.right * 4
                : id == "halo_seal" ? enemy.BossCast.Area.Origin : enemy.Position + Vector2.right * 5;
            object[] args = { observer, enemy.BossCast.Area, Vector2.zero };
            Require((bool)DragonCall(arena, "SafeSpot", args), "nearby geometric exit exists " + id);
        }
        Directory.CreateDirectory("Docs/Art/HaloDevourer");
        File.WriteAllText("Docs/Art/HaloDevourer/Validation.txt", "PASSED\nEight actions / authored triple-contact frames / simultaneous X with overlap deduplication / step-independent pulses / 12 falling minions and landing damage / cap 24 / control pause / death cleanup / swarm beam command and release / aggro distance / geometric exits.\nThis is not proof of guaranteed AI evasion or final balance.\n");
        Debug.Log("HALO CORE CHECKS PASSED");
        SoulHaloPracticeChecks.Run();
    }

    static void CheckHaloArmy(SoulMonsterData boss, SoulTelegraphData[] patterns)
    {
        var deploy = patterns.Single(p => p.Id == "halo_deploy");
        var resonance = patterns.Single(p => p.Id == "halo_resonance");
        void Step(SoulDungeonSession arena, float delta)
        { DragonCall(arena, "TickBossActions", delta); DragonCall(arena, "TickBossDrops"); }
        foreach (float delta in new[] { .02f, .2f })
        {
            var arena = DragonArena(boss); var owner = arena.Monsters[0]; var prey = arena.Mercenaries[0];
            arena.PlayPracticePattern(deploy, prey); var cast = owner.BossCast;
            Require(arena.BossDrops.Count == 12 && arena.Shared.BossWarnings.Count == 12, "twelve separate landing warnings");
            Vector2 centre = prey.Position;
            var offsets = arena.BossDrops.Select(d => d.Warning.Origin - centre).ToArray();
            Require(arena.BossDrops.All(d => d.Warning.Size == .8f && Vector2.Distance(d.Warning.Origin, centre) <= 7.001f)
                && offsets.Select(p => Mathf.RoundToInt(p.y * 100)).Distinct().Count() >= 10,
                "small landing circles scatter inside the authored radius without fixed grid rows");
            Require(((SoulBossDropActionData)deploy.Action).Minion.BossVisual.WorldWidth == 1.6f, "mercenary-sized drone visual");
            prey.Position = arena.BossDrops[0].Warning.Origin; float hp = prey.Hp;
            Step(arena, deploy.WindUp - .6f);
            Require(arena.Monsters.Count == 1 && arena.BossDrops.All(d => !d.Started), "no grounded bodies before descent");
            Require(arena.BossDrops.Select(d => d.Warning.Origin - centre).SequenceEqual(offsets), "warned landing spots stay fixed");
            owner.DownTime = 1; float elapsed = cast.Elapsed;
            Step(arena, .3f);
            Require(cast.Elapsed == elapsed && arena.BossDrops.Count == 12, "control pauses airborne deployments");
            owner.DownTime = 0;
            while (cast.Elapsed < deploy.WindUp + .65f) Step(arena, delta);
            var children = arena.Monsters.Where(m => m.Summoner == owner).ToArray();
            Require(children.Length == 12 && arena.BossDrops.Count == 0 && prey.Hp < hp, "twelve real bodies land with damage");
            Require(arena.CombatEvents.Count(e => e.Kind == SoulEventKind.BossDrop) == 12, "each descent starts once");
            Require(children.All(m => arena.Map.Clear(m.Position, m.Stats.Radius) && m.Summoned && !m.Data.Guardian
                && m.Data.DroppedSoul == null && m.Data.Experience == 0 && m.Data.Gold == 0
                && m.Stats.Total(StatType.MaxHp) < owner.Stats.Total(StatType.MaxHp)), "weak safe-positioned summons without boss rewards");
            arena.PlayPracticePattern(resonance, prey); var command = owner.BossCast;
            Require(command.Areas.Count == 13 && children.All(m => m.CommandedBy == command), "all thirteen eyes obey the command");
            Vector2 before = children[0].Position;
            DragonCall(arena, "Act", children[0], prey, .1f);
            Require(children[0].Position == before, "commanded emitter keeps its warned origin");
            Step(arena, resonance.WindUp + .04f);
            Require(arena.CombatEvents.Count(e => e.Skill == resonance.Action.Skill && e.Phase == SoulFxPhase.Land) == 13,
                "thirteen emitters fire their own eye beams");
            Step(arena, resonance.Action.ActiveTime + resonance.Action.Recovery + .1f);
            Require(owner.BossCast == null && children.All(m => m.CommandedBy == null), "command releases every child");
            var far = children.OrderByDescending(m => Vector2.Distance(m.Position, prey.Position)).First();
            before = far.Position; DragonCall(arena, "Act", far, prey, .2f);
            Require(far.Position != before, "landed child pursues a mercenary");
            for (int wave = 0; wave < 2; wave++)
            {
                arena.PlayPracticePattern(deploy, prey); var waveCast = owner.BossCast;
                if (wave == 0)
                    Require(!arena.BossDrops.Select(d => d.Warning.Origin - prey.Position).SequenceEqual(offsets), "each deployment rolls fresh positions");
                while (owner.BossCast != null && waveCast.Elapsed < deploy.WindUp + .65f) Step(arena, delta);
            }
            Require(arena.Monsters.Count(m => m.Alive && m.Summoner == owner) == 24, "later deployments cap at two living waves");
            owner.Hp = 0; Step(arena, .05f);
            Require(arena.Monsters.All(m => !m.Alive) && arena.Shared.BossWarnings.Count == 0 && arena.BossDrops.Count == 0,
                "boss death clears army and pending warnings");
        }
        var detection = DragonArena(boss); var guardian = detection.Monsters[0]; var hero = detection.Mercenaries[0];
        hero.Position = guardian.Position + Vector2.right * 12;
        var perception = typeof(SoulDungeonSession).GetMethod("Perception", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
        float range = (float)perception.Invoke(null, new object[] { guardian });
        var seen = DragonCall(detection, "Threatened", guardian, range);
        Require(seen == hero && range >= deploy.TriggerRange, "boss sees targets inside its authored pattern range");
        DragonCall(detection, "Act", guardian, hero, .1f);
        Require(guardian.BossCast != null, "distant standoff starts with a real pattern");
        Require(patterns.Single(p => p.Id == "halo_combo").TriggerRange < 12, "melee is not triggered across the arena");
        var mortal = DragonArena(boss);
        var lethal = new SoulHit { Raw = 1e9f, School = SoulDamageSchool.Magic, Kind = SoulDamageKind.Arcane, Unseen = true };
        Require(!mortal.Mercenaries[0].PreventDeath, "ordinary combat does not enable practice protection");
        SoulCombat.Resolve(mortal.Monsters[0], mortal.Mercenaries[0], lethal, new System.Random(1));
        Require(!mortal.Mercenaries[0].Alive, "ordinary combat still permits fatal damage");
    }
}

public static class SoulHaloPracticeChecks
{
    const string Request = "Temp/HaloPracticeCheck.request";
    const string Output = "Docs/Art/HaloDevourer/Practice";
    static string errors;
    [InitializeOnLoadMethod] static void Install()
    { if (File.Exists(Request)) EditorApplication.playModeStateChanged += Start; }

    public static void Run()
    {
        SoulBossPracticeSceneCreator.Build(7);
        EditorSceneManager.OpenScene(SoulBossPracticeSceneCreator.ScenePath);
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
            if (shaker != null) shaker.enabled = false;
        }
        CheckSurvival(practice);
        var patterns = practice.Patterns;
        for (int i = 0; i < patterns.Length; i++)
        {
            practice.SelectPattern(i); practice.Loop = false; practice.SetPaused(true);
            Time.timeScale = 1; SoulExpeditionRunner.GameSpeed = 1;
            string id = patterns[i].Id;
            float wind = patterns[i].WindUp;
            float[] moments = id == "halo_combo" ? new[] { wind + .05f, wind + .45f, wind + 1.1f }
                : id == "halo_cross" ? new[] { wind - .15f, wind + .05f }
                : id == "halo_deploy" ? new[] { wind - .65f, wind - .15f, wind + .65f }
                : new[] { wind + .1f };
            float elapsed = 0;
            for (int moment = 0; moment < moments.Length; moment++)
            {
                while (elapsed < moments[moment] - .001f)
                {
                    practice.AdvanceSimulation(.05f); elapsed += .05f;
                    yield return new WaitForSeconds(.05f);
                }
                yield return null;
                Capture(practice, id + (moments.Length > 1 ? "_" + (moment + 1) : ""));
            }
            if ((id == "halo_resonance" || id == "halo_deploy") && practice.Session.Monsters.Count(m => m.Summoner != null) != 12)
                errors += "Practice did not show twelve deployed minions: " + id + "\n";
            if (id == "halo_combo")
            {
                Vector3 centre = SoulWorldView.ToWorld(practice.Session.Monsters[0].BossCast.Area.Origin);
                if (!practice.World.GetComponentsInChildren<SpriteRenderer>().Any(r => r.name == "Telegraph"
                    && r.sprite == SoulSprites.Disc && Vector3.Distance(r.transform.position, centre) < .01f))
                    errors += "The final radial crush still displays the preceding rectangular warning.\n";
            }
        }
        practice.Invulnerable = false; practice.SetBattleMode(true); practice.Loop = false;
        practice.SetPaused(true);
        yield return null; yield return null;
        CheckSurvival(practice);
        practice.ResetRun(); practice.SetPaused(true);
        yield return null; yield return null;
        practice.SetPaused(true); Time.timeScale = 1; SoulExpeditionRunner.GameSpeed = 1;
        var initial = practice.Session.Mercenaries.Select(h => h.Position).ToArray();
        float hp = practice.Session.Monsters[0].Hp;
        for (int i = 0; i < 160; i++) { practice.AdvanceSimulation(.05f); yield return new WaitForSeconds(.05f); }
        bool moved = practice.Session.Mercenaries.Where((h, i) => h.Position != initial[i]).Any();
        if (!moved && practice.Session.Monsters[0].Hp == hp) errors += "Five-person live combat did not move or damage anyone.\n";
        if (practice.Session.Mercenaries.Any(h => !h.Alive)) errors += "A practice mercenary died in live combat.\n";
        Capture(practice, "Battle");
        Directory.CreateDirectory(Output);
        File.WriteAllText(Output + "/Validation.txt", (string.IsNullOrEmpty(errors) ? "PASSED\n" : "FAILED\n")
            + "Eight pattern selections / three authored combo contacts / charged simultaneous X / 12 random warning-descent-landing bodies / smaller minions and landing circles / 13-eye salvo / lethal hit, ongoing and direct damage survival in observation and live combat / five-person live combat with HP upkeep disabled. No claim of complete AI counterplay.\n" + errors);
        File.Delete(Request); Application.logMessageReceived -= Record;
        Debug.Log("HALO PLAY CHECKS " + (string.IsNullOrEmpty(errors) ? "PASSED" : "FAILED"));
        if (Application.isBatchMode) EditorApplication.Exit(string.IsNullOrEmpty(errors) ? 0 : 1);
        else EditorApplication.isPlaying = false;
    }
    static void Capture(SoulBossPractice practice, string name)
    {
        SoulBossPracticeChecks.Capture(practice, name + ".png", Output);
    }
    static void CheckSurvival(SoulBossPractice practice)
    {
        var enemy = practice.Session.Monsters[0];
        foreach (var hero in practice.Session.Mercenaries)
        {
            float hp = hero.Hp;
            var lethal = new SoulHit { Raw = 1e9f, School = SoulDamageSchool.Magic, Kind = SoulDamageKind.Arcane, Unseen = true };
            var hit = SoulCombat.Resolve(enemy, hero, lethal, new System.Random(1));
            if (!hero.PreventDeath || hero.Hp != 1 || hit.Killed || hit.Damage <= 0)
                errors += "Practice lethal hit did not preserve damage and survival.\n";
            SoulMeter.Hurt(enemy, hero, 1e9f, "practice survival check");
            hero.Hp -= 1e9f;
            if (!hero.Alive || hero.Hp != 1) errors += "Ongoing or direct damage killed a practice mercenary.\n";
            hero.Hp = hp;
        }
    }
    static void Record(string message, string stack, LogType kind)
    { if (kind == LogType.Error || kind == LogType.Exception || kind == LogType.Assert) errors += message + "\n" + stack + "\n"; }
}
