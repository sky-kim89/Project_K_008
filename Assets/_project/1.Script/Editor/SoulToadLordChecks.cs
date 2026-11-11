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
    public static void BuildAndCheckToadWhipAndBomb()
    {
        var boss = AssetDatabase.LoadAssetAtPath<SoulDungeonData>(DataPath + "/DungeonRuins.asset").Roster(2).Boss;
        string before = EditorJsonUtility.ToJson(boss);
        ApplyToadWhipAndBomb();
        Require(EditorJsonUtility.ToJson(boss) == before, "whip and bomb update preserves installed monster settings");
        var art = (SoulToadFx)boss.BossVisual.Effects;
        Require(art.SporeBomb.Length == 12 && art.BombCrops.Length == 12 && art.SporeBomb.All(s => s != null
            && (s.name.StartsWith("pod_") || s.name.StartsWith("burst_"))), "small pod and eight burst frames replace ground mushrooms");
        Require(art.BombSize <= 1 && art.BombLife <= .3f, "small constant-size pod and fast rupture");
        var pattern = boss.Telegraphs.Single(p => ((SoulToadActionData)p.Action).Kind == SoulToadMove.Harpoon);
        var action = (SoulToadActionData)pattern.Action;
        Require(Mathf.Approximately(action.ActiveTime, action.TongueTime) && action.ActiveTime <= .09f
            && action.TongueRetract <= .1f && action.HitAtEnd && action.PulseInterval == 0, "whip extends then immediately retracts with one contact");
        Require(action.FrameAt(pattern.WindUp - action.TongueReadyLead - .01f, pattern.WindUp) == 0,
            "no drawn-out tongue windback during warning");
        for (float age = 0; age < action.ActiveTime + action.TongueRetract - .001f; age += .01f)
            Require(action.Frames[action.FrameAt(pattern.WindUp + age, pattern.WindUp)].name.StartsWith("harpoon_b"), "open mouth throughout fast whip");
        Require(!action.Frames[action.FrameAt(pattern.WindUp + action.ActiveTime + action.TongueRetract + .01f, pattern.WindUp)].name.StartsWith("harpoon_b"), "mouth closes after whip");
        foreach (float step in new[] { .02f, .2f })
        {
            var fight = DragonArena(boss); var owner = fight.Monsters[0]; var hero = fight.Mercenaries[0];
            hero.Position = owner.Position + Vector2.right * 4;
            var near = new SoulMercenary("toad-whip-near", "near", hero.Race, new Dictionary<StatType, float>(),
                AssetDatabase.LoadAssetAtPath<SoulStatRules>(DataPath + "/StatRules.asset"));
            near.Position = owner.Position + Vector2.right * 2; near.Hp = 100000; near.PreventDeath = true;
            float hp = hero.Hp, nearHp = near.Hp;
            Require(fight.PlayPracticePattern(pattern, hero), "whip starts"); fight.Shared.Heroes.Add(near);
            var cast = owner.BossCast;
            while (owner.BossCast != null)
            {
                DragonCall(fight, "TickBossActions", step);
                if (cast.Elapsed < cast.WindUp + action.ActiveTime - .001f) Require(near.Hp == nearHp, "no whip hit before extension");
            }
            Require(hero.Hp == hp && near.Hp < nearHp && ((SoulToadActionData.Execution)cast.Context.State).Hit.SetEquals(new[] { near }),
                "fast whip hits only the first body once " + step);
        }
        Directory.CreateDirectory("Docs/Art/ToadLord");
        File.WriteAllText("Docs/Art/ToadLord/WhipBombValidation.txt", "PASSED\n12 new pod/burst frames; fixed small pod; 8-frame rupture at 32 FPS; .08s extension + .09s immediate retraction; no windback; open mouth until retracted; one first-contact hit at normal and coarse simulation steps; unchanged monster settings.\n");
        Debug.Log("TOAD WHIP AND BOMB CORE CHECKS PASSED");
        CheckInstalledToadLord();
    }

    public static void BuildAndCheckToadPresentation()
    {
        var dungeon = AssetDatabase.LoadAssetAtPath<SoulDungeonData>(DataPath + "/DungeonRuins.asset");
        var boss = dungeon.Roster(2).Boss; string before = EditorJsonUtility.ToJson(boss);
        ApplyToadPresentation();
        Require(EditorJsonUtility.ToJson(boss) == before, "presentation update preserves the installed monster and combat settings");
        Require(boss.BossVisual.ShadowSize.x >= 5 && boss.BossVisual.ShadowSize.y >= 1.5f, "large toad footprint");
        foreach (var pattern in boss.Telegraphs)
        {
            var action = (SoulToadActionData)pattern.Action;
            if (action.Kind == SoulToadMove.Harpoon || action.Kind == SoulToadMove.Sweep)
                for (float age = 0; age < action.ActiveTime + action.TongueRetract - .001f; age += .01f)
                {
                    string name = action.Frames[action.FrameAt(pattern.WindUp + age, pattern.WindUp)].name;
                    Require(action.Kind == SoulToadMove.Harpoon ? name.StartsWith("harpoon_b") : name.StartsWith("sweep_b") || name == "sweep_c_0",
                        "tongue stays attached to an open-mouth drawing throughout strike and retraction");
                }
            if (action.Kind == SoulToadMove.Spit) Require(action.SpitFlight <= .23f, "fast acid flight");
            if (action.Kind == SoulToadMove.Leap)
            {
                Require(action.Frames[action.FrameAt(pattern.WindUp + action.ActiveTime, pattern.WindUp)].name == "land_a_0", "landing drawing begins on actual impact");
                Require(Mathf.Abs(action.LeapHeightAt(0)) < .001f && Mathf.Abs(action.LeapHeightAt(1)) < .001f, "leap starts and ends on the floor");
            }
        }
        Directory.CreateDirectory("Docs/Art/ToadLord");
        File.WriteAllText("Docs/Art/ToadLord/PresentationValidation.txt", "PASSED\nOpen-mouth tongue throughout strike/retraction; fast acid flight; heavy landing frames at actual contact; large shadow footprint; unchanged monster/combat settings.\n");
        ValidateAbyssDragon();
        CheckInstalledToadLord();
    }

    public static void CheckInstalledToadLord()
    {
        var dungeon = AssetDatabase.LoadAssetAtPath<SoulDungeonData>(DataPath + "/DungeonRuins.asset");
        var boss = dungeon.Roster(2).Boss;
        string report = "Boss: " + (boss == null ? "missing" : boss.Name) + "\nVisual: " + (boss?.BossVisual != null)
            + "\nPatterns: " + (boss == null ? -1 : SoulBossPractice.ActionPatterns(boss).Length)
            + "\nFloors: " + string.Join(",", SoulBossPractice.PracticeFloors(dungeon)) + "\n";
        Directory.CreateDirectory("Docs/Art/ToadLord"); File.WriteAllText("Docs/Art/ToadLord/InstalledValidation.txt", report);
        Debug.Log("INSTALLED TOAD LORD\n" + report);
        Require(boss != null && boss.BossVisual != null && SoulBossPractice.ActionPatterns(boss).Length == 7
            && SoulBossPractice.PracticeFloors(dungeon).Contains(2), "installed floor-two boss is selectable without applying or rebuilding data");
        EditorApplication.delayCall += SoulToadLordPracticeChecks.Run;
    }

    public static void BuildAndCheckToadLord()
    {
        var dungeon = AssetDatabase.LoadAssetAtPath<SoulDungeonData>(DataPath + "/DungeonRuins.asset");
        var source = dungeon.Roster(2).Boss;
        string id = source.Id;
        var soul = source.DroppedSoul; var stats = JsonUtility.ToJson(new ToadStats { Stats = source.Stats });
        int gold = source.Gold, xp = source.Experience;
        ApplyToadLord();
        Require(source.Id == id && source.DroppedSoul == soul && source.Gold == gold && source.Experience == xp
            && JsonUtility.ToJson(new ToadStats { Stats = source.Stats }) == stats, "toad identity, stats and rewards preserved");
        RequirePortalBoss(dungeon, 2);
        Require(source.Telegraphs.Length == 7 && source.EnrageTelegraphs.Length == 7 && SoulBossPractice.PracticeFloors(dungeon).Contains(2), "seven skills and shared floor two practice");
        Require(source.BossVisual.Run.Length == 8 && source.Telegraphs.Sum(p => p.Action.Frames.Length) + 24 == 126, "126 body frames with eight-frame walk");
        foreach (var pattern in source.Telegraphs)
        {
            var action = (SoulToadActionData)pattern.Action;
            Require(action.Frames.All(f => f != null) && !action.Airborne, "complete targetable body " + pattern.Id);
            var fight = DragonArena(source); var boss = fight.Monsters[0]; var hero = fight.Mercenaries[0];
            hero.PreventDeath = true; hero.Position = boss.Position + Vector2.right * 3;
            Require(fight.PlayPracticePattern(pattern, hero), "skill starts " + pattern.Id);
            var cast = boss.BossCast;
            float hp = hero.Hp;
            int ticks = 0;
            while (boss.BossCast != null && ticks++ < 1000)
            {
                DragonCall(fight, "TickBossActions", .02f);
                Require(fight.Map.Clear(boss.Position, boss.Stats.Radius) && !boss.Invulnerable, "grounded reachable boss " + pattern.Id);
                if (cast.Elapsed < cast.WindUp - .001f) Require(hero.Hp == hp, "no early damage " + pattern.Id);
            }
            Require(ticks < 1000 && hero.Hp < hp, "real damage and completed cast " + pattern.Id);
            if (action.Kind == SoulToadMove.Leap) Require(Vector2.Distance(boss.Position, cast.Destination) < .02f, "leap lands at warning");
            if (action.Kind == SoulToadMove.Kick) Require(Vector2.Dot(cast.Facing, cast.Area.Direction) < -.99f, "kick attacks behind body");
            if (action.Kind == SoulToadMove.Spit) Require(fight.Fields.Count == 1 && fight.Fields[0].Warning != null && fight.Fields[0].Skill == action.PoolSkill, "pool has separate damage and AI warning");
        }
        var harpoon = source.Telegraphs.Single(p => p.Id == "toad_harpoon");
        var sweep = source.Telegraphs.Single(p => p.Id == "toad_sweep");
        var spit = source.Telegraphs.Single(p => p.Id == "toad_spit");
        var bloom = source.Telegraphs.Single(p => p.Id == "toad_bloom");
        foreach (float step in new[] { .02f, .2f })
        {
            var fight = DragonArena(source); var boss = fight.Monsters[0]; var hero = fight.Mercenaries[0];
            hero.Position = boss.Position + Vector2.right * 4;
            var near = new SoulMercenary("toad-near", "near", hero.Race, new Dictionary<StatType, float>(), AssetDatabase.LoadAssetAtPath<SoulStatRules>(DataPath + "/StatRules.asset")); near.Position = boss.Position + Vector2.right * 2;
            near.Hp = 100000; near.PreventDeath = true; fight.Shared.Heroes.Add(near);
            float hp = hero.Hp; fight.PlayPracticePattern(harpoon, hero); fight.Shared.Heroes.Add(near);
            var cast = boss.BossCast;
            while (boss.BossCast != null) DragonCall(fight, "TickBossActions", step);
            Require(hero.Hp == hp && ((SoulToadActionData.Execution)cast.Context.State).Hit.SetEquals(new[] { near }), "harpoon stops at first body " + step);
            var sweeping = DragonArena(source); boss = sweeping.Monsters[0]; hero = sweeping.Mercenaries[0];
            hero.Position = boss.Position + Vector2.right * 3;
            hp = hero.Hp; sweeping.PlayPracticePattern(sweep, hero); cast = boss.BossCast;
            while (boss.BossCast != null) DragonCall(sweeping, "TickBossActions", step);
            Require(hero.Hp < hp && ((SoulToadActionData.Execution)cast.Context.State).Hit.Count == 1, "sweeping tongue strikes once " + step);
        }
        var pools = DragonArena(source); var owner = pools.Monsters[0]; var observer = pools.Mercenaries[0];
        for (int i = 0; i < 3; i++)
        {
            owner.SkillCooldowns.Clear(); pools.PlayPracticePattern(spit, observer);
            while (owner.BossCast != null) DragonCall(pools, "TickBossActions", .05f);
        }
        Require(pools.FieldCount == 2, "acid pool count capped at two");
        owner.SkillCooldowns.Clear(); pools.PlayPracticePattern(bloom, observer);
        Require(pools.FieldCount == 0 && owner.SkillCooldowns[SoulSkillUsePolicy.Id(spit.Action.Skill)] > 0, "bloom clears old pools and holds new acid casts");
        var bloomCast = owner.BossCast;
        while (pools.BossAftermath.Count == 0) DragonCall(pools, "TickBossActions", .02f);
        var state = (SoulToadActionData.Execution)bloomCast.Context.State;
        observer.Position = state.Blooms[0].Area.Origin; float firstHp = observer.Hp;
        while (!state.Blooms[0].Finished) DragonCall(pools, "TickBossActions", .02f);
        Require(observer.Hp < firstHp, "first delayed bloom really hits");
        while (owner.BossCast != null) DragonCall(pools, "TickBossActions", .02f);
        Require(pools.BossAftermath.Count > 0 && pools.Shared.BossWarnings.Count > 0, "blooms outlive body animation");
        Require(state.Blooms.Count == 3 && state.Blooms.All(p => p.Delay >= 1.3f), "three independent warned blooms");
        foreach (var pending in state.Blooms.Where(p => !p.Finished))
        {
            observer.Position = pending.Area.Origin; float hp = observer.Hp;
            while (!pending.Finished) DragonCall(pools, "TickBossActions", .02f);
            Require(observer.Hp < hp && pending.Area.Struck, "delayed bloom really hits");
            hp = observer.Hp; DragonCall(pools, "TickBossActions", .02f); Require(observer.Hp == hp, "bloom is one shot");
        }
        Require(pools.BossAftermath.Count == 0 && pools.Shared.BossWarnings.Count == 0, "finished delayed impacts leave no warnings");
        foreach (bool death in new[] { false, true })
        {
            var cancel = DragonArena(source); owner = cancel.Monsters[0]; observer = cancel.Mercenaries[0];
            cancel.PlayPracticePattern(bloom, observer);
            while (owner.BossCast.Elapsed < bloom.WindUp + .1f) DragonCall(cancel, "TickBossActions", .02f);
            Require(cancel.BossAftermath.Count > 0, "cancellation scenario has pending blooms");
            if (death) owner.Hp = 0; else DragonCall(cancel, "FinishBossAction", owner, true);
            DragonCall(cancel, "TickBossActions", .02f);
            Require(cancel.BossAftermath.Count == 0 && cancel.Shared.BossWarnings.Count == 0, "death/interruption clears delayed impacts");
        }
        Directory.CreateDirectory("Docs/Art/ToadLord");
        File.WriteAllText("Docs/Art/ToadLord/Validation.txt", "PASSED\n126 frames / seven skills both phases / first-contact tongue / swept once-only hits / reachable leap / rear kick / two warned acid pools / independent one-shot blooms / death and interruption cleanup / identity isolation.\n");
        Debug.Log("TOAD LORD CORE CHECKS PASSED");
        ValidateAbyssDragon();
        EditorApplication.delayCall += SoulToadLordPracticeChecks.Run;
    }
    [Serializable] sealed class ToadStats { public SoulStatBonus[] Stats; }
}

public static class SoulToadLordPracticeChecks
{
    const string Request = "Temp/ToadLordPractice.request", Output = "Docs/Art/ToadLord/Practice";
    static string errors;
    [InitializeOnLoadMethod] static void Install() { if (File.Exists(Request)) EditorApplication.playModeStateChanged += Start; }
    public static void Run()
    {
        SoulBossPracticeSceneCreator.Build(2); EditorSceneManager.OpenScene(SoulBossPracticeSceneCreator.ScenePath);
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
        var art = AssetDatabase.LoadAssetAtPath<SoulToadFx>("Assets/_project/Data/SoulMercenaries/BossEffectsToadLord.asset");
        var shaker = practice.Camera.GetComponent<CameraShaker>() ?? practice.Camera.gameObject.AddComponent<CameraShaker>(); shaker.enabled = false;
        if (practice.Floor != 2 || practice.World.AppearanceFloor != 2 || practice.Patterns.Length != 7) errors += "Incorrect floor or pattern count.\n";
        string trace = "";
        for (int i = 0; i < practice.Patterns.Length; i++)
        {
            practice.SelectPattern(i); practice.Loop = false; practice.SetPaused(true); Time.timeScale = 1; SoulExpeditionRunner.GameSpeed = 1;
            yield return null; yield return null;
            var pattern = practice.Patterns[i]; var action = (SoulToadActionData)pattern.Action;
            float[] times = action.Kind == SoulToadMove.Leap ? new[] { .7f, pattern.WindUp + .2f, pattern.WindUp + action.ActiveTime + .025f, pattern.WindUp + action.ActiveTime + .25f }
                : action.Kind == SoulToadMove.Bloom ? new[] { 1.65f, 2.08f, 2.35f, 3.55f, 4.25f }
                : action.Kind == SoulToadMove.Spit ? new[] { pattern.WindUp - action.SpitFlight * .5f, 1.5f }
                : action.Kind == SoulToadMove.Harpoon ? new[] { pattern.WindUp + .025f, pattern.WindUp + .075f, pattern.WindUp + .125f, pattern.WindUp + .225f }
                : action.Kind == SoulToadMove.Sweep ? new[] { pattern.WindUp + .025f, pattern.WindUp + action.ActiveTime - .025f, pattern.WindUp + action.ActiveTime + .075f }
                : new[] { pattern.WindUp + .13f, pattern.WindUp + .35f };
            float elapsed = 0;
            for (int frame = 0; frame < times.Length; frame++)
            {
                while (elapsed < times[frame] - .001f) { practice.AdvanceSimulation(.025f); elapsed += .025f; yield return new WaitForSeconds(.015f); }
                yield return null; yield return null;
                var view = UnityEngine.Object.FindObjectsByType<SoulUnitView>(FindObjectsSortMode.None).FirstOrDefault(v => v.Unit == practice.Session.Monsters[0]);
                if (view == null || !view.BodyRenderer.enabled) errors += "Missing toad body " + pattern.Id + "\n";
                else trace += pattern.Id + "/" + frame + ": " + view.BodyRenderer.sprite.name + ", scale=" + view.BodyRenderer.transform.lossyScale + "\n";
                if (view != null && action.Kind == SoulToadMove.Harpoon)
                {
                    var tongue = UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None).FirstOrDefault(m => m.name == "Toad Tongue");
                    if (tongue != null && tongue.sharedMesh.vertexCount > 0)
                    {
                        var vertices = tongue.sharedMesh.vertices;
                        Vector3 start = (vertices[0] + vertices[1]) * .5f, end = (vertices[vertices.Length - 2] + vertices[vertices.Length - 1]) * .5f;
                        for (int v = 0; v < vertices.Length; v += 2)
                            if (Vector3.Cross((vertices[v] + vertices[v + 1]) * .5f - start, end - start).magnitude > .001f) errors += "Bent harpoon ribbon.\n";
                        if (Vector3.Dot(end - start, new Vector3(practice.Session.Monsters[0].Facing.x, -practice.Session.Monsters[0].Facing.y, 0)) < -.01f) errors += "Harpoon folds back through mouth.\n";
                    }
                }
                bool needsEffect = elapsed >= pattern.WindUp && (action.Kind != SoulToadMove.Leap || elapsed >= pattern.WindUp + action.ActiveTime);
                if (action.Kind == SoulToadMove.Harpoon && elapsed >= pattern.WindUp + action.ActiveTime + action.TongueRetract)
                {
                    needsEffect = false;
                    if (UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Any(r => r.enabled && r.name == "Toad Tongue")) errors += "Whip persists after retraction.\n";
                }
                if (action.Kind == SoulToadMove.Bloom)
                    foreach (var bomb in UnityEngine.Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).Where(r => r.enabled && r.name.StartsWith("Toad Spore Bomb")))
                    {
                        if (!bomb.sprite.name.StartsWith("pod_") && !bomb.sprite.name.StartsWith("burst_")) errors += "Old ground mushroom still rendered.\n";
                        int index = Array.IndexOf(art.SporeBomb, bomb.sprite);
                        if (index >= 0 && bomb.sprite.name.StartsWith("pod_") && bomb.bounds.size.x * art.BombCrops[index].width > 1.05f) errors += "Oversized spore pod.\n";
                        trace += pattern.Id + "/" + frame + ": " + bomb.name + "=" + bomb.sprite.name + "\n";
                    }
                if (needsEffect && !UnityEngine.Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).Any(r => r.enabled && r.name.StartsWith("Toad "))
                    && !UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Any(r => r.enabled && r.name == "Toad Tongue")) errors += "Missing effect " + pattern.Id + "/" + frame + "\n";
                SoulBossPracticeChecks.Capture(practice, pattern.Id + "_" + frame + ".png", Output);
            }
        }
        var seen = new HashSet<string>(); bool moved = false;
        for (int scenario = 0; scenario < 3; scenario++)
        {
            practice.Invulnerable = true; practice.SetBattleMode(true); practice.Loop = false; practice.SetPaused(true);
            if (scenario == 2) practice.Session.SetPracticeEnrage(true);
            var boss = practice.Session.Monsters[0]; Vector2 start = boss.Position;
            for (int i = 0; i < 5; i++) practice.Session.Mercenaries[i].Position = boss.Position + new Vector2(scenario == 1 ? -10 : -3.5f, (i - 2) * 1.2f);
            Time.timeScale = 1; SoulExpeditionRunner.GameSpeed = 1; yield return null; yield return null;
            for (int tick = 0; tick < 1500; tick++)
            {
                practice.AdvanceSimulation(.05f); moved |= Vector2.Distance(start, boss.Position) > 2;
                foreach (var evt in practice.Session.CombatEvents) if (evt.Kind == SoulEventKind.Telegraph && evt.Actor == boss) seen.Add(evt.Label);
                yield return null;
            }
            if (!boss.Alive || practice.Session.Mercenaries.Any(h => !h.Alive)) errors += "Practice death.\n";
        }
        if (!moved) errors += "Boss never changed position.\n";
        if (practice.Patterns.Any(p => !seen.Contains(p.SkillName))) errors += "Live battles omitted " + string.Join(", ", practice.Patterns.Where(p => !seen.Contains(p.SkillName)).Select(p => p.SkillName)) + "\n";
        Vector2 focus = practice.Session.Monsters[0].Position;
        practice.World.FocusOn(focus); practice.Camera.transform.position = SoulWorldView.ToWorld(focus) + Vector3.back * 10;
        yield return null; yield return null; SoulBossPracticeChecks.Capture(practice, "Battle.png", Output);
        File.WriteAllText(Output + "/RenderTrace.txt", trace);
        File.WriteAllText(Output + "/Validation.txt", (errors.Length == 0 ? "PASSED\n" : "FAILED\n") + "Seven rendered patterns / near, far and enraged five-person fights / movement / death protection.\nSeen: " + string.Join(", ", seen) + "\n" + errors);
        File.Delete(Request); Application.logMessageReceived -= Record; Debug.Log("TOAD LORD PLAY CHECKS " + (errors.Length == 0 ? "PASSED" : "FAILED"));
        if (Application.isBatchMode) EditorApplication.Exit(errors.Length == 0 ? 0 : 1); else EditorApplication.isPlaying = false;
    }
    static void Record(string message, string stack, LogType kind) { if (kind == LogType.Error || kind == LogType.Exception || kind == LogType.Assert) errors += message + "\n" + stack + "\n"; }
}
