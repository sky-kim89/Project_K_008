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
    public static void BuildAndCheckBossPracticeLoop()
    {
        var dungeon = AssetDatabase.LoadAssetAtPath<SoulDungeonData>(DataPath + "/DungeonRuins.asset");
        var source = dungeon.Roster(3).Boss;
        var fight = DragonArena(source); var boss = fight.Monsters[0]; var hero = fight.Mercenaries[0];
        hero.Position = boss.Position + Vector2.right * 3.8f;
        Require(!fight.PracticeRandomBossPatterns && !boss.PreventDeath, "real sessions keep normal choice and mortality");
        Require((SoulTelegraphData)DragonCall(fight, "ChoosePattern", boss, source.Telegraphs, 0, hero) == source.Telegraphs[0],
            "real floor-three fights retain their authored opener");
        fight.PracticeRandomBossPatterns = true;
        var openings = new HashSet<SoulTelegraphData>();
        for (int i = 0; i < 60; i++)
        {
            var choice = (SoulTelegraphData)DragonCall(fight, "ChoosePattern", boss, source.Telegraphs, 0, hero);
            Require(choice != null && SoulSkillUsePolicy.CanUse(boss, choice.Action.Skill, hero), "random choice is a usable skill");
            openings.Add(choice);
        }
        Require(openings.Count >= 3, "same placement can produce different practice openings");
        SoulTelegraphData previous = null;
        for (int i = 0; i < 30; i++)
        {
            var choice = (SoulTelegraphData)DragonCall(fight, "ChoosePattern", boss, source.Telegraphs, i + 1, hero);
            Require(choice != null && choice != previous, "practice random choice does not repeat the last pattern");
            DragonCall(fight, "RememberPattern", boss, choice); previous = choice;
        }
        boss.PatternHistory.Clear(); boss.PatternLastUsed.Clear(); boss.PatternsUsed = 0;
        foreach (var pattern in source.Telegraphs) boss.SkillCooldowns[pattern.Action.Skill.SoulId] = 10;
        boss.SkillCooldowns.Remove(source.Telegraphs[0].Action.Skill.SoulId);
        Require((SoulTelegraphData)DragonCall(fight, "ChoosePattern", boss, source.Telegraphs, 0, hero) == source.Telegraphs[0],
            "practice random choice still respects cooldowns");
        Directory.CreateDirectory("Docs/PracticeLoop");
        File.WriteAllText("Docs/PracticeLoop/CoreValidation.txt", "PASSED\nNormal session mortality and authored opener / varied valid practice openings / no immediate repeats / cooldown restrictions.\n");
        Debug.Log("BOSS PRACTICE LOOP CORE CHECKS PASSED");
        ValidateAbyssDragon();
        SoulBossPracticeLoopPlayChecks.Run();
    }
}

public static class SoulBossPracticeLoopPlayChecks
{
    const string Request = "Temp/PracticeLoopCheck.request", Output = "Docs/PracticeLoop";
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
    static object Call(object instance, string method, params object[] args)
        => instance.GetType().GetMethod(method, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(instance, args);
    static void Check(bool condition, string message) { if (!condition) errors += message + "\n"; }
    static IEnumerator Check(SoulBossPractice practice)
    {
        yield return null; yield return null;
        if (Application.isBatchMode)
        {
            var shaker = practice.Camera.GetComponent<CameraShaker>() ?? practice.Camera.gameObject.AddComponent<CameraShaker>();
            shaker.enabled = false;
        }
        string original = JsonUtility.ToJson(practice.Boss);
        foreach (int floor in practice.Floors)
        {
            practice.SelectFloor(floor); practice.SetBattleMode(true); practice.SetPaused(true);
            Check(practice.Session.Monsters[0].PreventDeath && practice.Session.Mercenaries.All(h => h.PreventDeath), "Boss and five heroes protected on floor " + floor);
        }
        practice.SelectFloor(3); practice.Seed = 3301; practice.RerollParty();
        practice.Invulnerable = false; practice.RandomPatterns = true; practice.SetBattleMode(true); practice.SetPaused(true);
        var owner = practice.Session.Monsters[0]; var attacker = practice.Session.Mercenaries[0];
        owner.Hp = 10; owner.DownTime = 1;
        var hit = (SoulHitResult)Call(practice.Session, "LandBlow", attacker, owner, new SoulHit {
            Raw = 1000000, School = SoulDamageSchool.Physical, Kind = SoulDamageKind.Impact, Melee = true, Source = "practice survival check" });
        Call(practice.Session, "ReportHit", attacker, owner, hit);
        Check(hit.Damage > 0 && owner.Hp == 1 && owner.Alive, "Lethal damage remains visible but cannot kill the practice boss");
        Time.timeScale = 1; SoulExpeditionRunner.GameSpeed = 1;
        for (int i = 0; i < 180; i++) { practice.AdvanceSimulation(.05f); yield return null; }
        Check(owner.Alive && !practice.Session.Finished && !practice.Session.Defeated && owner.PatternsUsed > 0,
            "Battle and patterns continue after lethal damage");
        practice.ToggleInvulnerable(); practice.SetPaused(true);
        owner = practice.Session.Monsters[0];
        Check(practice.Session.PracticeRandomBossPatterns && owner.Hp > 10000, "Random practice and both-side HP preservation are active");
        owner.Hp -= 10; practice.Session.Mercenaries[0].Hp -= 10;
        practice.AdvanceSimulation(.05f);
        Check(owner.Hp == owner.Stats.Total(StatType.MaxHp) && practice.Session.Mercenaries.All(h => h.Hp == h.Stats.Total(StatType.MaxHp)), "HP preservation restores boss and heroes");
        var sequences = new HashSet<string>(); string trace = "";
        for (int run = 0; run < 3; run++)
        {
            practice.Seed = 3301 + run * 37; practice.ResetRun(); practice.SetPaused(true);
            owner = practice.Session.Monsters[0];
            var selected = new List<string>(); int used = 0;
            Time.timeScale = 1; SoulExpeditionRunner.GameSpeed = 1;
            for (int tick = 0; tick < 1000 && selected.Count < 6; tick++)
            {
                practice.AdvanceSimulation(.05f);
                if (owner.PatternsUsed > used)
                {
                    var pattern = owner.PatternHistory.Last();
                    Check(selected.Count == 0 || selected.Last() != pattern.Id, "Live battle does not repeat the same skill immediately");
                    selected.Add(pattern.Id); used = owner.PatternsUsed;
                }
                yield return null;
            }
            Check(selected.Count >= 4 && owner.Alive && practice.Session.Mercenaries.All(h => h.Alive), "Long practice remains active with four or more patterns");
            Check(!owner.Enraged, "HP preservation allows normal-phase observation");
            string sequence = string.Join(" > ", selected); sequences.Add(sequence); trace += "Run " + run + ": " + sequence + "\n";
        }
        Check(sequences.Count > 1, "Restarting the same party produces different live pattern sequences");
        practice.TogglePatternMode(); practice.SetPaused(true);
        Check(!practice.RandomPatterns && !practice.Session.PracticeRandomBossPatterns, "Real AI mode disables practice random selection");
        practice.TogglePatternMode(); practice.SetPaused(true);
        Check(practice.RandomPatterns && practice.Session.PracticeRandomBossPatterns, "Random mode can be restored");
        practice.ToggleEnrage(); practice.SetPaused(true);
        Check(practice.Session.Monsters[0].Enraged, "Manual enrage still works with HP preservation");
        practice.SetBattleMode(false); practice.SelectPattern(3); practice.Loop = false; practice.SetPaused(true);
        Check(!practice.Session.PracticeRandomBossPatterns && practice.Session.Monsters[0].BossCast.Area.Data == practice.Patterns[3],
            "Individual observation still plays exactly the selected skill");
        Check(original == JsonUtility.ToJson(practice.Boss), "Original boss asset stays unchanged");
        practice.SetBattleMode(true); practice.SetPaused(true);
        Time.timeScale = 1; SoulExpeditionRunner.GameSpeed = 1;
        yield return null; yield return null;
        SoulBossPracticeChecks.Capture(practice, "Battle.png", Output);
        Directory.CreateDirectory(Output); File.WriteAllText(Output + "/Sequences.txt", trace);
        File.WriteAllText(Output + "/Validation.txt", (string.IsNullOrEmpty(errors) ? "PASSED\n" : "FAILED\n")
            + "All floor bosses protected / lethal-hit survival and continued combat / boss and hero HP preservation / three distinct-seed live runs / real-AI toggle / manual enrage / selected observation / source isolation.\n" + errors);
        File.Delete(Request); Application.logMessageReceived -= Record;
        Debug.Log("BOSS PRACTICE LOOP PLAY CHECKS " + (string.IsNullOrEmpty(errors) ? "PASSED" : "FAILED"));
        if (Application.isBatchMode) EditorApplication.Exit(string.IsNullOrEmpty(errors) ? 0 : 1); else EditorApplication.isPlaying = false;
    }
    static void Record(string message, string stack, LogType kind)
    { if (kind == LogType.Error || kind == LogType.Exception || kind == LogType.Assert) errors += message + "\n" + stack + "\n"; }
}
