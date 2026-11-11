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
    static SoulDungeonSession OssuaryArena(SoulMonsterData boss, params string[] party)
    {
        var arena = ScriptableObject.CreateInstance<SoulDungeonData>();
        arena.MapRows = string.Join("\n", Enumerable.Range(0, 30).Select(y => y == 0 || y == 29 ? new string('#', 46) : "#" + new string('.', 44) + "#"));
        arena.PartyStart = new Vector2Int(10, 15); arena.Exit = new Vector2Int(44, 1);
        arena.Monsters = new[] { new SoulMonsterSpawn { Monster = boss, Cell = new Vector2Int(23, 15) } };
        var fight = new SoulDungeonSession(arena, AssetDatabase.LoadAssetAtPath<SoulStatRules>(DataPath + "/StatRules.asset"),
            party.Select(p => AssetDatabase.LoadAssetAtPath<SoulMercenaryData>(DataPath + "/" + p + ".asset")).ToArray(), 606);
        fight.AutoExplore = false;
        fight.Shared.Heroes.Clear(); fight.Shared.Heroes.AddRange(fight.Mercenaries);
        foreach (var hero in fight.Mercenaries) { hero.Stats.Combat.Add(StatType.MaxHp, 100000, "ossuary-check"); hero.Hp = hero.Stats.Total(StatType.MaxHp); }
        UnityEngine.Object.DestroyImmediate(arena);
        return fight;
    }

    public static void BuildAndCheckOssuary()
    {
        ApplyOssuaryColossus();
        ValidateOssuary();
        SoulOssuaryPracticeChecks.Run();
    }

    [MenuItem(ProjectKMenu.SoulDev + "6층 납골 거신 검증")]
    public static void ValidateOssuary()
    {
        var dungeon = AssetDatabase.LoadAssetAtPath<SoulDungeonData>(DataPath + "/DungeonRuins.asset");
        var boss = dungeon.Roster(6).Boss;
        var visual = boss.BossVisual;
        Require(visual != null && visual.Idle.Length == 4 && visual.Run.Length == 8 && visual.Death.Length == 4 && boss.Guardian && boss.DroppedSoul != null,
            "floor 6 keeps its guardian and soul, with a complete body");
        var fx = (SoulOssuaryFx)visual.Effects;
        Require(fx.Boulder.Length == 4 && fx.Spikes.Length == 4 && fx.Strip.Length == 4 && fx.Shards.Length == 2 && fx.Crack.Length == 2, "every effect piece is cut");
        var lord = dungeon.ChallengeBosses[5];
        var lesser = boss.Telegraphs.Concat(boss.EnrageTelegraphs).Distinct().ToArray();
        var all = lord.Telegraphs.Concat(lord.EnrageTelegraphs).Distinct().ToArray();
        Require(lesser.Length == 8 && all.Length == 11 && lesser.All(all.Contains) && all.All(t => t.Action != null && t.Action.Frames.All(f => f != null) && t.Worth > 0),
            "the portal's 납골 군주 has all eleven weighed patterns, the dungeon's 납골 거신 eight of them");
        Require(lord.BossVisual != visual && lord.BossVisual.WorldWidth > visual.WorldWidth && lord.BossVisual.Effects == visual.Effects, "the dungeon giant is drawn smaller");
        Require(visual.RepositionDistance > 0, "it moves to a new side between patterns");
        // one body size in every sheet: standing frames of each sheet span about the same height
        var sheets = new System.Collections.Generic.Dictionary<string, Texture2D>();
        float Tall(Sprite s)
        {
            string path = AssetDatabase.GetAssetPath(s.texture);
            if (!sheets.TryGetValue(path, out var sheet)) { sheet = new Texture2D(2, 2); sheet.LoadImage(File.ReadAllBytes(path)); sheets[path] = sheet; }
            var r = sheet.GetPixels((int)s.rect.x, (int)s.rect.y, (int)s.rect.width, (int)s.rect.height); int top = 0;
            for (int i = 0; i < r.Length; i++) if (r[i].a > .2f) top = Mathf.Max(top, i / (int)s.rect.width);
            return top;
        }
        float idle = Tall(visual.Idle[0]);
        foreach (var t in all)
        {
            float first = Tall(t.Action.Frames[0]);
            Require(Mathf.Abs(first - idle) / idle < .2f, t.SkillName + " starts at the body size of the idle pose (" + first + " vs " + idle + ")");
        }
        foreach (var pattern in all)
        {
            int Pulses(float step)
            {
                var fight = OssuaryArena(boss, "MercenaryRia"); var caster = fight.Monsters[0];
                fight.Mercenaries[0].Position = caster.Position + Vector2.right * 4;
                Require(fight.PlayPracticePattern(pattern, fight.Mercenaries[0]), "starts " + pattern.SkillName);
                var cast = caster.BossCast;
                while (cast.Elapsed < cast.WindUp + pattern.Action.ActiveTime + .01f) DragonCall(fight, "TickBossActions", step);
                int pulses = cast.Pulses;
                DragonCall(fight, "TickBossActions", pattern.Action.Recovery + .5f);
                Require(caster.BossCast == null && fight.Shared.BossWarnings.Count == 0, "cleanup " + pattern.SkillName);
                return pulses;
            }
            int fine = Pulses(.02f), coarse = Pulses(.2f);
            Require(fine == coarse && fine > 0, pattern.SkillName + " strikes the same at every step size (" + fine + " / " + coarse + ")");
        }
        // 조종: three bands outward, each a fresh warning
        var toll = all.Single(t => t.Id == "ossuary_toll");
        var bell = OssuaryArena(boss, "MercenaryRia"); var ringer = bell.Monsters[0];
        bell.PlayPracticePattern(toll, bell.Mercenaries[0]);
        var ringing = ringer.BossCast; var sizes = new System.Collections.Generic.List<float>();
        while (ringer.BossCast == ringing && ringing.Elapsed < ringing.WindUp + toll.Action.ActiveTime)
        { if (!sizes.Contains(ringing.Area.Size)) sizes.Add(ringing.Area.Size); DragonCall(bell, "TickBossActions", .05f); }
        Require(sizes.SequenceEqual(new[] { 4.5f, 8.5f, 12.5f }) && ringing.Pulses == 3, "the toll rings outward in three bands: " + string.Join(", ", sizes));
        // 뼈 가시 행렬: one line toward each mercenary standing apart
        var fan = OssuaryArena(boss, "MercenaryRia", "MercenarySera", "MercenaryKaron"); var spiker = fan.Monsters[0];
        fan.Mercenaries[0].Position = spiker.Position + Vector2.right * 6;
        fan.Mercenaries[1].Position = spiker.Position + Vector2.up * 6;
        fan.Mercenaries[2].Position = spiker.Position + new Vector2(-5, -3);
        fan.PlayPracticePattern(all.Single(t => t.Id == "ossuary_spikes"), fan.Mercenaries[0]);
        Require(spiker.BossCast.Areas.Count == 3 && fan.Shared.BossWarnings.Count == 3, "a line toward each of three scattered mercenaries");
        // 지축 울림 puts a human on the ground; then the finisher goes for the one lying there
        var quake = OssuaryArena(boss, "MercenaryRia"); var stomper = quake.Monsters[0]; var victim = quake.Mercenaries[0];
        var stomp = all.Single(t => t.Id == "ossuary_stomp");
        for (int tries = 0; tries < 12 && victim.DownTime <= 0; tries++)
        {
            victim.Position = stomper.Position + Vector2.right * 3;
            quake.PlayPracticePattern(stomp, victim);
            DragonCall(quake, "TickBossActions", stomp.WindUp + stomp.Action.ActiveTime + .05f);
        }
        Require(victim.DownTime > 0, "지축 울림 knocks a human down");
        while (stomper.BossCast != null) DragonCall(quake, "TickBossActions", .1f);
        SoulCombatant aim = victim;
        object[] pick = { stomper, boss.Telegraphs, 1, aim };
        var finisher = (SoulTelegraphData)DragonCall(quake, "ChoosePattern", pick);
        Require(finisher != null && finisher.Favor == SoulPatternFavor.Downed, "a mercenary on the ground draws a finishing blow: " + finisher?.SkillName);
        // 해골 투척: landing spot and rolling path warned together; the landing strikes first, the path right after
        var hurl = all.Single(t => t.Id == "ossuary_hurl");
        var toss = OssuaryArena(boss, "MercenaryRia"); var thrower = toss.Monsters[0];
        toss.Mercenaries[0].Position = thrower.Position + Vector2.right * 8;
        toss.PlayPracticePattern(hurl, toss.Mercenaries[0]); var throwing = thrower.BossCast;
        Require(throwing.Areas.Count == 2 && throwing.Areas[0].Size == 3 && throwing.Areas[1].Size == 10 && toss.Shared.BossWarnings.Count == 2,
            "the landing and the rolling path are warned together");
        while (throwing.Pulses == 0) DragonCall(toss, "TickBossActions", .02f);
        Require(throwing.Areas[0].Struck && !throwing.Areas[1].Struck && toss.Shared.BossWarnings.Count == 1, "the landing strikes first, the path stays warned");
        while (throwing.Pulses == 1) DragonCall(toss, "TickBossActions", .02f);
        Require(toss.Shared.BossWarnings.Count == 0 && Mathf.Abs(throwing.Elapsed - throwing.WindUp - .8f) < .05f, "the path strikes a quarter second after the landing");
        // 무너지는 거체 slides forward along its warned path; 거신 도약 lands where it warned
        foreach (var id in new[] { "ossuary_collapse", "ossuary_leap" })
        {
            var mover = all.Single(t => t.Id == id);
            var ground = OssuaryArena(boss, "MercenaryRia"); var giant = ground.Monsters[0];
            ground.Mercenaries[0].Position = giant.Position + Vector2.right * (id == "ossuary_leap" ? 11 : 4);
            Vector2 from = giant.Position;
            ground.PlayPracticePattern(mover, ground.Mercenaries[0]);
            Vector2 warned = giant.BossCast.Destination;
            while (giant.BossCast != null) DragonCall(ground, "TickBossActions", .05f);
            Require(Vector2.Distance(from, giant.Position) > 3 && Vector2.Distance(giant.Position, warned) < .2f, mover.SkillName + " moves the giant where it warned");
        }
        // 이중 가시 행렬 and 무덤 분출 strike twice, each volley warned anew
        foreach (var id in new[] { "ossuary_spikes_twice", "ossuary_eruption" })
        {
            var twice = all.Single(t => t.Id == id);
            var arena = OssuaryArena(boss, "MercenaryRia", "MercenarySera"); var caster = arena.Monsters[0];
            arena.Mercenaries[0].Position = caster.Position + Vector2.right * 6; arena.Mercenaries[1].Position = caster.Position + Vector2.up * 6;
            arena.PlayPracticePattern(twice, arena.Mercenaries[0]); var cast = caster.BossCast;
            var first = cast.Area.Direction; var firstAt = cast.Area.Origin;
            while (cast.Pulses == 0) DragonCall(arena, "TickBossActions", .02f);
            Require(cast.Area.Elapsed < .1f && (cast.Area.Direction != first || cast.Area.Origin != firstAt), twice.SkillName + ": the second volley is placed and warned anew");
            while (caster.BossCast != null) DragonCall(arena, "TickBossActions", .05f);
            Require(cast.Pulses == 2, twice.SkillName + " strikes twice");
        }
        // 보스 템포: at .5 a boss's pattern advances half as fast and its blows come half as often; a mercenary keeps its pace
        var tempo = typeof(BattleSettingsData).GetProperty("BossTempo");
        try
        {
            tempo.SetValue(null, .5f);
            var slow = OssuaryArena(boss, "MercenaryRia"); var slowBoss = slow.Monsters[0];
            slow.PlayPracticePattern(all.Single(t => t.Id == "ossuary_stomp"), slow.Mercenaries[0]);
            DragonCall(slow, "TickBossActions", .4f);
            Require(Mathf.Abs(slowBoss.BossCast.Elapsed - .2f) < .001f && Mathf.Approximately(SoulCombat.Tempo(slowBoss), .5f)
                && Mathf.Approximately(SoulCombat.Tempo(slow.Mercenaries[0]), 1), "the boss tempo slows the boss's pattern and nobody else");
        }
        finally { tempo.SetValue(null, 1f); }
        // struck for more than a piece's worth, a chunk of bone falls off and a skeleton gets up out of it
        var struck = OssuaryArena(boss, "MercenaryRia"); var shedder = struck.Monsters[0];
        int before = struck.Monsters.Count(m => m.Summoned);
        DragonCall(struck, "Shed", shedder, shedder.Stats.Total(StatType.MaxHp) * boss.ShedEvery * 2.5f);
        var risen = struck.Monsters.Where(m => m.Summoned).ToList();
        Require(boss.ShedMinions.Length > 0 && risen.Count - before == 2 && risen.All(m => boss.ShedMinions.Contains(m.Data) && m.DownTime > 0)
            && shedder.ShedDamage < shedder.Stats.Total(StatType.MaxHp) * boss.ShedEvery, "heavy blows shed bones that rise as skeletons");
        Directory.CreateDirectory("Docs/Art/OssuaryColossus");
        File.WriteAllText("Docs/Art/OssuaryColossus/Validation.txt", "PASSED\nSeven weighed patterns / one body size across sheets / step-independent strikes and cleanup / three-band toll / one spike line per scattered mercenary / stomp knockdown then a finisher on the downed / boulder landing then rolling warning.\nNot a balance check.\n");
        Debug.Log("OSSUARY CORE CHECKS PASSED");
    }
}

// Play mode: every pattern in the boss practice scene, captured for a look, then a five-person fight.
public static class SoulOssuaryPracticeChecks
{
    const string Request = "Temp/OssuaryPracticeCheck.request";
    const string Output = "Docs/Art/OssuaryColossus/Practice";
    static string errors;
    [InitializeOnLoadMethod] static void Install() { if (File.Exists(Request)) EditorApplication.playModeStateChanged += Start; }

    public static void Run()
    {
        SoulBossPracticeSceneCreator.Build(6);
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
        // Batch mode does not resume CameraShaker's end-of-frame restore: the shake would pile up across captures.
        if (Application.isBatchMode) (practice.Camera.GetComponent<CameraShaker>() ?? practice.Camera.gameObject.AddComponent<CameraShaker>()).enabled = false;
        foreach (bool portal in new[] { false, true })
        {
        practice.SelectFloor(6, portal);
        var patterns = practice.Patterns;
        for (int i = 0; i < patterns.Length; i++)
        {
            if (portal && !new[] { "ossuary_toll_inward", "ossuary_spikes_twice", "ossuary_eruption" }.Contains(patterns[i].Id)) continue;
            practice.SelectPattern(i); practice.Loop = false; practice.SetPaused(true);
            Time.timeScale = 1; SoulExpeditionRunner.GameSpeed = 1;
            var action = patterns[i].Action;
            // a frame in the windup, the moment it strikes, and one later in the strike (the toll's last band, the roll)
            float[] at = { patterns[i].WindUp * .7f, patterns[i].WindUp + .08f, patterns[i].WindUp + action.ActiveTime * .9f };
            float elapsed = 0;
            for (int shot = 0; shot < at.Length; shot++)
            {
                while (elapsed < at[shot]) { practice.AdvanceSimulation(.05f); elapsed += .05f; yield return new WaitForSeconds(.05f); }
                yield return null;
                SoulBossPracticeChecks.Capture(practice, patterns[i].Id + "_" + shot + ".png", Output);
            }
        }
        }
        practice.SelectFloor(6);
        practice.SetBattleMode(true); practice.Loop = false; practice.Invulnerable = true; practice.ResetRun();
        practice.SetPaused(true); Time.timeScale = 1; SoulExpeditionRunner.GameSpeed = 1;
        var giant = practice.Session.Monsters[0];
        float hp = giant.Hp, travelled = 0;
        bool downed = false;
        var struck = new System.Collections.Generic.HashSet<SoulCombatant>();
        Vector2 last = giant.Position;
        for (int i = 0; i < 600; i++)
        {
            practice.AdvanceSimulation(.05f);
            downed |= practice.Session.Mercenaries.Exists(h => h.DownTime > 0);
            foreach (var e in practice.Session.CombatEvents)
                if (e.Kind == SoulEventKind.Hit && e.Actor == giant && e.Target != null) struck.Add(e.Target);
            travelled += Vector2.Distance(last, giant.Position); last = giant.Position;
            if (i % 100 == 50) SoulBossPracticeChecks.Capture(practice, "Battle_" + i / 100 + ".png", Output);
            yield return new WaitForSeconds(.02f);
        }
        if (giant.Hp == hp) errors += "Five-person live combat did not damage the boss.\n";
        if (travelled < 6) errors += "The giant stood in place (" + travelled.ToString("0.0") + " moved in 30 s).\n";
        if (struck.Count < 2) errors += "The giant struck only " + struck.Count + " mercenary.\n";
        int skeletons = practice.Session.Monsters.Count(m => m.Summoned);
        Debug.Log("OSSUARY BATTLE moved " + travelled.ToString("0.0") + ", struck " + struck.Count + " mercenaries, knockdown " + downed
            + ", boss HP " + (giant.Hp / giant.Stats.Total(StatType.MaxHp) * 100).ToString("0") + "%, skeletons shed " + skeletons);
        Directory.CreateDirectory(Output);
        File.WriteAllText(Output + "/Validation.txt", (string.IsNullOrEmpty(errors) ? "PASSED\n" : "FAILED\n")
            + "Every pattern captured in windup, strike and late strike / five-person live combat" + (downed ? ", a mercenary knocked down in it" : "") + ".\n" + errors);
        File.Delete(Request); Application.logMessageReceived -= Record;
        Debug.Log("OSSUARY PLAY CHECKS " + (string.IsNullOrEmpty(errors) ? "PASSED" : "FAILED") + (downed ? " (knockdown seen)" : ""));
        if (Application.isBatchMode) EditorApplication.Exit(string.IsNullOrEmpty(errors) ? 0 : 1);
        else EditorApplication.isPlaying = false;
    }

    static void Record(string message, string stack, LogType kind)
    { if (kind == LogType.Error || kind == LogType.Exception || kind == LogType.Assert) errors += message + "\n" + stack + "\n"; }
}
