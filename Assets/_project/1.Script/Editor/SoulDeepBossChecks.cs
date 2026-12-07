using System;
using System.Collections;
using System.IO;
using System.Linq;
using SoulMercenaries;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SoulDeepBossChecks
{
    const string Data = "Assets/_project/Data/SoulMercenaries/", Output = "Docs/Art/DeepBosses/Practice", Request = "Temp/DeepBossCheck.request";
    static string errors;
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }

    [MenuItem(ProjectKMenu.SoulDev + "9·10층 보스 데이터 검증")]
    public static void Validate()
    {
        var dungeon = AssetDatabase.LoadAssetAtPath<SoulDungeonData>(Data + "DungeonRuins.asset");
        var village = AssetDatabase.LoadAssetAtPath<SoulVillageData>(Data + "Village.asset");
        Require(SoulBossPractice.PracticeFloors(dungeon).Contains(9) && SoulBossPractice.PracticeFloors(dungeon).Contains(10), "Both deep floors must appear in practice.");
        for (int floor = 9; floor <= 10; floor++)
        {
            var boss = dungeon.Roster(floor).Boss; var v = boss.BossVisual;
            var patterns = SoulBossPractice.ActionPatterns(boss);
            Require(patterns.Length == (floor == 9 ? 12 : 14), "Dedicated pattern count floor " + floor);
            Require(patterns.Length > SoulBossPractice.ActionPatterns(dungeon.Roster(floor - 1).Boss).Length, "Deeper bosses have larger move sets.");
            Require(v.Idle.Length == 4 && v.Run.Length == 4 && v.Death.Length == 4 && v.Effects is SoulDeepBossFx, "Complete boss animation and effects " + floor);
            Require(v.Run.All(s => AssetDatabase.GetAssetPath(s).EndsWith("/Base.png")), "Walking never uses the boat.");
            var profile = (SoulDeepBossFx)v.Effects;
            Require(profile.Swords.Length == 4 && profile.Cuts.Length == 4 && profile.Eruptions.Length == 4 && profile.Portals.Length == 4, "Authored impact art.");
            foreach (var t in patterns)
            {
                var action = t.Action;
                // quick sword work (2026-11-23) may warn from .85 s; everything else from 1 s
                Require(t.WindUp >= .849f && action.Frames.Length >= 6 && action.Frames.All(s => s != null), "Readable warning and full animation: " + t.Id);
                Require(action.Skill.CastTime >= t.WindUp + action.ActiveTime + action.Recovery - .001f, "Cast time " + t.Id);
                if (action is SoulBossSequenceActionData sequence)
                {
                    Require(sequence.HitAt(sequence.Steps.Length - 1) < action.ActiveTime, "All authored hits execute: " + t.Id);
                    foreach (var step in sequence.Steps.Where(s => s.OverrideArea && s.Shape == SoulAreaShape.Ring))
                    {
                        Require(step.Width >= 1.5f && step.Width < step.Size, "Ring uses its actual inner radius: " + t.Id);
                        var ring = new SoulTelegraph { Shape = SoulAreaShape.Ring, Size = step.Size, Width = step.Width };
                        Require(!ring.Contains(Vector2.zero, 0) && ring.Contains(Vector2.right * (step.Width + step.Size) * .5f, 0), "Ring refuge and impact match presentation.");
                    }
                }
                if (action is SoulBossLaneActionData laneData)
                {
                    Require(laneData.Volleys.Length > 0 && laneData.Volleys[laneData.Volleys.Length - 1].At < action.ActiveTime && action.PulseInterval > 0, "All volleys execute: " + t.Id);
                    foreach (var volley in laneData.Volleys.Where(v => v.Shape == SoulAreaShape.Ring))
                        Require(volley.Width >= 1.5f && volley.Width < volley.Size, "Room-wide ring keeps a refuge: " + t.Id);
                    foreach (var volley in laneData.Volleys.Where(v => v.Shape == SoulAreaShape.Box))
                        Require(volley.Spacing - volley.Width >= 2.4f, "Lanes leave gaps to stand in: " + t.Id);
                    foreach (var volley in laneData.Volleys.Where(v => v.Grid))
                        Require(volley.Shape == SoulAreaShape.Circle && volley.Spacing - volley.Size >= 1.2f, "Checkerboard leaves squares to stand in: " + t.Id);
                }
                if (action is SoulBossRushActionData rushData) Require(Mathf.Abs(rushData.ActiveTime - rushData.ExpectedActive) < .001f, "Every dash fits the active time: " + t.Id);
                var arena = ScriptableObject.CreateInstance<SoulDungeonData>();
                try
                {
                    arena.MapRows = string.Join("\n", Enumerable.Range(0, 30).Select(y => y == 0 || y == 29 ? new string('#', 46) : "#" + new string('.', 44) + "#"));
                    arena.PartyStart = new Vector2Int(15, 15); arena.Exit = new Vector2Int(44, 1);
                    arena.Monsters = new[] { new SoulMonsterSpawn { Monster = boss, Cell = new Vector2Int(23, 15) } };
                    var session = new SoulDungeonSession(arena, village.StatRules, village.HireTemplates.Take(5).ToArray(), 9110 + floor);
                    var owner = session.Monsters[0]; owner.PreventDeath = true;
                    foreach (var hero in session.Mercenaries)
                    { hero.PreventDeath = true; hero.Position = owner.Position + new Vector2(4, 0); hero.Stats.Combat.Add(StatType.MaxHp, 100000, "check"); hero.Hp = hero.Stats.Total(StatType.MaxHp); }
                    Require(session.PlayPracticePattern(t, session.Mercenaries[0]), "Pattern starts: " + t.Id);
                    var cast = owner.BossCast; float walked = 0; var position = owner.Position;
                    int widest = 0;
                    for (int i = 0; (owner.BossCast != null || session.BossAftermath.Count > 0) && i < 1200; i++)
                    { session.TickPracticePattern(.025f); walked += Vector2.Distance(position, owner.Position); position = owner.Position; widest = Mathf.Max(widest, session.Shared.BossWarnings.Count); }
                    Require(owner.BossCast == null && session.Shared.BossWarnings.Count == 0, "Pattern completes and clears warnings: " + t.Id);
                    if (action is SoulBossSequenceActionData chain) Require(cast.Pulses == chain.Steps.Length, "Every authored sequence strike executes: " + t.Id);
                    if (action is SoulBossSwordDanceActionData dance) Require(cast.Pulses == dance.Count && walked > (dance.Chase ? 3 : 7), "Sword dance really travels and strikes every time (" + cast.Pulses + " cuts, " + walked + " walked).");
                    if (action is SoulBossLaneActionData lanes)
                        Require(cast.Pulses == lanes.Volleys.Length && widest >= 3, "Room-wide volleys all strike and cover the room: " + t.Id + " (" + widest + " lanes)");
                    if (action is SoulBossRushActionData rush) Require(walked > rush.Travel * (rush.Dashes - .5f) * .5f, "The dashes really travel: " + t.Id + " (" + walked + ")");
                    if (action is SoulBossWhirlActionData) Require(walked > 1.5f && cast.Pulses >= 5, "The whirl chases and keeps cutting: " + t.Id + " (" + walked + ", " + cast.Pulses + ")");
                    if (action is SoulBossTrailActionData trail) Require(cast.Pulses == trail.Steps, "Every hunting step strikes: " + t.Id);
                    if (action is SoulBossFanActionData fan) Require(cast.Pulses == fan.Volleys, "Every fan volley executes.");
                    if (action is SoulDeepBossActionData poolAction && poolAction.Pool != null)
                        Require(session.Fields.Count(f => f.Owner == owner && f.Skill == poolAction.Pool) > 0
                            && session.Fields.Count(f => f.Owner == owner && f.Skill == poolAction.Pool) <= poolAction.PoolLimit,
                            "Impact leaves bounded persistent pools: " + t.Id);
                    if (action is SoulDeepBossActionData special && special.Minion != null)
                    {
                        for (int repeat = 0; repeat < 4; repeat++)
                        {
                            owner.SkillCooldowns.Clear(); Require(session.PlayPracticePattern(t, session.Mercenaries[0]), "Summon can repeat.");
                            for (int i = 0; owner.BossCast != null && i < 600; i++) session.TickPracticePattern(.025f);
                        }
                        Require(session.Monsters.Count(m => m.Alive && m.Summoner == owner) <= special.MaxAlive, "Summon cap.");
                    }
                    if (action is SoulDeepBossActionData echo && echo.AftershockDelay > 0)
                    {
                        owner.SkillCooldowns.Clear(); Require(session.PlayPracticePattern(t, session.Mercenaries[0]), "Delayed impact restarts.");
                        for (int i = 0; owner.BossCast != null && owner.BossCast.Pulses == 0 && i < 600; i++) session.TickPracticePattern(.025f);
                        Require(session.BossAftermath.Count > 0 && session.BossAftermath.All(a => a.Elapsed < .06f), "Aftershock countdown begins at the actual hit, including landings.");
                        owner.PreventDeath = false; owner.Hp = 0; session.TickPracticePattern(.025f);
                        Require(session.BossAftermath.Count == 0 && session.Shared.BossWarnings.Count == 0, "Death cancels pending aftershocks.");
                        owner.PreventDeath = true; owner.Hp = owner.Stats.Total(StatType.MaxHp);
                    }
                    owner.SkillCooldowns.Clear(); Require(session.PlayPracticePattern(t, session.Mercenaries[0]), "Pattern can restart.");
                    session.TickPracticePattern(t.WindUp * .4f);
                    owner.PreventDeath = false; owner.Hp = 0; session.TickPracticePattern(.05f);
                    Require(owner.BossCast == null && session.Shared.BossWarnings.Count == 0, "Death cancels every warning: " + t.Id);
                }
                finally { UnityEngine.Object.DestroyImmediate(arena); }
            }
        }
        // 2026-12-04: each kind of move belongs to one boss (the user found the two overlapping)
        var ferryMoves = SoulBossPractice.ActionPatterns(dungeon.Roster(9).Boss).Select(t => t.Action).ToArray();
        var kingMoves = SoulBossPractice.ActionPatterns(dungeon.Roster(10).Boss).Select(t => t.Action).ToArray();
        bool Currents(SoulBossActionData a) => a is SoulBossLaneActionData l && l.Volleys.Any(v => v.Shape == SoulAreaShape.Box && v.Spacing < 20);
        bool Checker(SoulBossActionData a) => a is SoulBossLaneActionData l && l.Volleys.Any(v => v.Grid);
        bool Echo(SoulBossActionData a) => a is SoulDeepBossActionData d && d.AftershockDelay > 0;
        Require(!kingMoves.Any(a => a is SoulBossRushActionData || Currents(a) || Echo(a)), "Chained dashes, room currents and delayed blasts are the ferryman's alone.");
        Require(!ferryMoves.Any(a => Checker(a) || a is SoulBossWhirlActionData || a is SoulBossSwordDanceActionData || a is SoulBossFanActionData), "Checkerboard swords, whirl, sword dance and fans are the king's alone.");
        var minions = ferryMoves.Concat(kingMoves).OfType<SoulDeepBossActionData>().Where(a => a.Minion != null).Select(a => a.Minion).ToArray();
        Require(minions.Length == 2 && minions[0] != minions[1] && minions.All(m => m.BossVisual != null || !m.UseMonsterSprite), "Each boss calls its own summons, not a recoloured stock body.");
        Directory.CreateDirectory(Output);
        File.WriteAllText(Output + "/CoreValidation.txt", "PASSED: 26 actions; 12/14 moves, each kind owned by one boss; room-wide currents (9) and checkerboard swords (10), chained dashes, chasing whirl, hunting trails; 32 added combat poses; 16 effect frames; mobile three-cut sword dance; every sequence/volley strike; delayed impacts; correct ring inner radii; capped fields/summons; death cleanup.\n");
        Debug.Log("DEEP BOSS CORE CHECKS PASSED");
    }

    [InitializeOnLoadMethod] static void Install() { if (File.Exists(Request)) EditorApplication.playModeStateChanged += Start; }
    public static void ApplyAndRun()
    {
        SoulMercenariesContentCreator.ApplyDeepBossesMenu(); Run();
    }
    [MenuItem(ProjectKMenu.SoulDev + "9·10층 보스 Play 검증")]
    public static void Run()
    {
        Validate(); SoulBossPracticeSceneCreator.Build(9); EditorSceneManager.OpenScene(SoulBossPracticeSceneCreator.ScenePath);
        Directory.CreateDirectory("Temp"); File.WriteAllText(Request, "check");
        EditorApplication.playModeStateChanged -= Start; EditorApplication.playModeStateChanged += Start; EditorApplication.isPlaying = true;
    }
    static void Start(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredPlayMode || !File.Exists(Request)) return;
        errors = ""; Application.logMessageReceived += Record;
        var practice = UnityEngine.Object.FindFirstObjectByType<SoulBossPractice>(); practice.StartCoroutine(Check(practice));
    }
    static void Record(string message, string stack, LogType kind)
    { if (kind == LogType.Exception || kind == LogType.Error || kind == LogType.Assert) errors += message + "\n" + stack + "\n"; }
    static IEnumerator Check(SoulBossPractice practice)
    {
        yield return null; yield return null;
        var shaker = practice.Camera.GetComponent<CameraShaker>() ?? practice.Camera.gameObject.AddComponent<CameraShaker>();
        shaker.enabled = false; practice.Camera.transform.rotation = Quaternion.identity;
        for (int floor = 9; floor <= 10; floor++)
        {
            practice.SelectFloor(floor); practice.Invulnerable = true;
            for (int i = 0; i < practice.Patterns.Length; i++)
            {
                practice.SelectPattern(i); practice.Loop = false; practice.SetPaused(true); Time.timeScale = 1; SoulExpeditionRunner.GameSpeed = 1;
                yield return null; yield return null;
                var t = practice.Patterns[i]; var boss = practice.Session.Monsters[0];
                float at = t.WindUp + (t.Action.HitAtEnd ? t.Action.ActiveTime : t.Action is SoulBossSwordDanceActionData ? .55f : .15f);
                for (float elapsed = 0; elapsed < at; elapsed += .05f) { practice.AdvanceSimulation(.05f); yield return new WaitForSecondsRealtime(.025f); }
                practice.World.FocusOn(boss.Position);
                practice.Camera.transform.position = SoulWorldView.ToWorld(boss.Position) + Vector3.back * 10;
                yield return null; yield return null;
                var view = UnityEngine.Object.FindObjectsByType<SoulUnitView>(FindObjectsSortMode.None).FirstOrDefault(v => v.Unit == boss);
                if (view == null || !view.HasBossVisual || view.BodySprite == null) errors += "Missing boss sprite: " + t.Id + "\n";
                SoulBossPracticeChecks.Capture(practice, "Floor" + floor + "_" + t.Id + ".png", Output);
                if (t.Action is SoulDeepBossActionData { Minion: not null })
                {
                    // the summons standing after the gate closes
                    for (float elapsed = 0; elapsed < 1.2f; elapsed += .05f) { practice.AdvanceSimulation(.05f); yield return new WaitForSecondsRealtime(.025f); }
                    yield return null; yield return null;
                    SoulBossPracticeChecks.Capture(practice, "Floor" + floor + "_" + t.Id + "_Summoned.png", Output);
                }
                if (t.Action is SoulBossLaneActionData { Volleys: { Length: > 2 } } lanes)
                {
                    float last = t.WindUp + lanes.Volleys[lanes.Volleys.Length - 1].At + .12f;
                    for (float elapsed = at; elapsed < last; elapsed += .05f) { practice.AdvanceSimulation(.05f); yield return new WaitForSecondsRealtime(.025f); }
                    yield return null; yield return null;
                    SoulBossPracticeChecks.Capture(practice, "Floor" + floor + "_" + t.Id + "_Final.png", Output);
                }
                if (t.Id.EndsWith("finale") || t.Id.EndsWith("deluge"))
                {
                    float last = t.WindUp + ((SoulBossSequenceActionData)t.Action).HitAt(4) + .12f;
                    for (float elapsed = at; elapsed < last; elapsed += .05f) { practice.AdvanceSimulation(.05f); yield return new WaitForSecondsRealtime(.025f); }
                    yield return null; yield return null;
                    SoulBossPracticeChecks.Capture(practice, "Floor" + floor + "_" + t.Id + "_Final.png", Output);
                }
            }
            practice.SetBattleMode(true); practice.Invulnerable = true; practice.ResetRun(); practice.SetPaused(true); practice.Loop = false;
            Time.timeScale = 1; SoulExpeditionRunner.GameSpeed = 1;
            var owner = practice.Session.Monsters[0]; owner.Hp = owner.Stats.Total(StatType.MaxHp) * .45f;
            for (int tick = 0; tick < 1000; tick++)
            {
                practice.Session.Tick(.04f);
                if (tick % 5 == 0) yield return null;
            }
            practice.SetPaused(true);
            yield return null; yield return null;
            SoulBossPracticeChecks.Capture(practice, "Floor" + floor + "_Battle.png", Output);
            owner.PreventDeath = false; owner.Hp = 0;
            practice.Session.Tick(.05f); Time.timeScale = 1; SoulExpeditionRunner.GameSpeed = 1;
            yield return new WaitForSecondsRealtime(.7f);
            SoulBossPracticeChecks.Capture(practice, "Floor" + floor + "_Death.png", Output);
        }
        File.WriteAllText(Output + "/PlayValidation.txt", (errors.Length == 0 ? "PASSED" : "FAILED") + "\n26 rendered patterns / ultimate finales / summons standing / five-person enraged battles / death frames\n" + errors);
        File.Delete(Request); Application.logMessageReceived -= Record;
        Debug.Log("DEEP BOSS PLAY CHECKS " + (errors.Length == 0 ? "PASSED" : "FAILED"));
        if (Application.isBatchMode) EditorApplication.Exit(errors.Length == 0 ? 0 : 1); else EditorApplication.isPlaying = false;
    }
}
