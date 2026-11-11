using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SoulMercenaries;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class SoulBossPracticeChecks
{
    const string Request = "Temp/BossPracticeCheck.request";
    const string Output = "Docs/Art/AbyssDragon/Practice";
    static string runtimeErrors;

    [InitializeOnLoadMethod]
    static void Install()
    {
        if (File.Exists(Request)) EditorApplication.playModeStateChanged += OnPlay;
    }

    [MenuItem(ProjectKMenu.SoulDev + "보스 패턴 테스트 씬 검증")]
    public static void Run()
    {
        SoulBossPracticeSceneCreator.Build();
        EditorSceneManager.OpenScene(SoulBossPracticeSceneCreator.ScenePath);
        Directory.CreateDirectory("Temp");
        File.WriteAllText(Request, "check");
        EditorApplication.playModeStateChanged -= OnPlay;
        EditorApplication.playModeStateChanged += OnPlay;
        EditorApplication.isPlaying = true;
    }

    static void OnPlay(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredPlayMode || !File.Exists(Request)) return;
        runtimeErrors = "";
        Application.logMessageReceived += RecordError;
        var practice = UnityEngine.Object.FindFirstObjectByType<SoulBossPractice>();
        practice.StartCoroutine(Check(practice));
    }

    static IEnumerator Check(SoulBossPractice practice)
    {
        yield return null;
        yield return null;
        if (Application.isBatchMode)
        {
            // Batch mode does not resume CameraShaker's WaitForEndOfFrame restoration coroutine.
            var shaker = practice.Camera.GetComponent<CameraShaker>() ?? practice.Camera.gameObject.AddComponent<CameraShaker>();
            shaker.enabled = false;
        }
        try
        {
            Require(practice.Floors.SequenceEqual(SoulBossPractice.PracticeFloors(practice.Dungeon)) && practice.Floors.Length >= 2,
                "every practicable floor boss shares the one scene");
            foreach (int floor in practice.Floors)
                foreach (bool challenge in new[] { false, true })
                {
                    if (!SoulBossPractice.Practicable(SoulBossPractice.BossOf(practice.Dungeon, floor, challenge))) continue;
                    practice.SelectFloor(floor, challenge);
                    var titles = practice.Controls.GetComponentsInChildren<Button>().Select(b => b.GetComponentInChildren<TMP_Text>().text).ToArray();
                    Require(practice.Session.Monsters[0].Data.Id == practice.Boss.Id && practice.Floors.All(f => titles.Contains(f + "층"))
                        && practice.Patterns.All(p => titles.Any(t => t.EndsWith(p.SkillName))), "floor " + floor + (challenge ? " portal" : "") + " swaps the boss and its pattern buttons");
                    Require(practice.Session.Monsters[0].Passives().Contains(practice.Dungeon.GuardianPassive(floor)), "the boss carries its floor's 수호자의 의지");
                }
            practice.SelectFloor(8);
            Require(practice.Patterns.Length == 11 && practice.Boss.BossVisual.WorldWidth < 12, "the dungeon dragon is the smaller one without its hardest three");
            practice.SelectFloor(8, true); // the portal's dragon carries every action the checks below walk through
        }
        catch (Exception ex) { Finish(false, ex.ToString()); yield break; }
        yield return null;
        var steps = new List<Action>();
        string sourceJson = JsonUtility.ToJson(practice.Boss);
        steps.Add(() => {
            Require(practice.Session.Mercenaries.Count == 5 && practice.Candidates.Length >= 5, "five random mercenaries are present");
            Require(SoulBossPractice.PickParty(practice.Candidates, 11).Distinct().Count() == 5, "random party has no duplicate template");
            Require(SoulBossPractice.PickParty(practice.Candidates, 11).SequenceEqual(SoulBossPractice.PickParty(practice.Candidates, 11)), "seeded party selection is repeatable");
            Require(practice.Controller.ManualSimulation && practice.Controller.Expedition == null, "practice is isolated from campaign simulation");
            Require(practice.World.GetComponentsInChildren<SoulUnitView>().Length == 6, "dragon and all five mercenaries are rendered");
            var titles = practice.Controls.GetComponentsInChildren<Button>().Select(b => b.GetComponentInChildren<TMP_Text>().text).ToArray();
            Require(new[] { "5인 모의전투", "패턴 관찰", "한 프레임", "처음부터", "용병 5인 다시 뽑기" }.All(t => titles.Contains(t)), "pattern and battle controls are available");
            Canvas.ForceUpdateCanvases();
            var panel = practice.Controls.transform.GetChild(0).GetComponent<RectTransform>();
            foreach (Transform child in panel)
            {
                var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(panel, child);
                Require(bounds.min.y >= panel.rect.yMin - 1 && bounds.max.y <= panel.rect.yMax + 1,
                    "all controls and five party rows fit on screen: " + child.name + " " + bounds.min.y + ".." + bounds.max.y + " panel " + panel.rect);
            }
        });
        for (int i = 0; i < practice.Patterns.Length; i++)
        {
            int index = i;
            steps.Add(() => { practice.SelectPattern(index); practice.Loop = false; practice.SetPaused(true); });
            steps.Add(() => {
                var cast = practice.Session.Monsters[0].BossCast;
                Require(cast != null && cast.Area.Data == practice.Patterns[index], "selected pattern is actually casting: " + index);
                practice.AdvanceSimulation(.1f);
                Require(cast.Elapsed > 0 && (cast.Action.WarningLead > 0 ? practice.Session.Shared.BossWarnings.Count == 0
                    : practice.Session.Shared.BossWarnings.Count > 0), "pattern advances and schedules its warning");
                Require(practice.World.GetComponentsInChildren<SoulUnitView>().Length == 6, "replay replaces old unit views");
            });
        }
        foreach (var id in new[] { "dragon_sky_flame", "dragon_sky_bomb" }) AddAerialChecks(steps, practice, id);
        foreach (var id in new[] { "dragon_breath", "dragon_sweep" })
            foreach (var heading in new[] { Vector2.right, Vector2.left, Vector2.up, Vector2.down })
                AddBreathChecks(steps, practice, id, heading);
        steps.Add(() => {
            practice.SelectPattern(Array.FindIndex(practice.Patterns, p => p.Id == "dragon_breath"));
            practice.Loop = false; practice.SetPaused(true);
        });
        steps.Add(() => practice.AdvanceSimulation(1.9f));
        steps.Add(() => {
            Capture(practice, "Pattern.png");
            var cast = practice.Session.Monsters[0].BossCast;
            Require(cast != null && cast.Elapsed >= cast.Area.WindUp, "breath reaches its active phase");
            practice.ToggleEnrage();
            Require(practice.Session.Monsters[0].Enraged, "manual enrage works");
            practice.RerollParty();
            Require(practice.Session.Mercenaries.Count == 5, "reroll keeps exactly five mercenaries");
            practice.Controls.GetComponentsInChildren<Button>().Single(b => b.GetComponentInChildren<TMP_Text>().text == "5인 모의전투").onClick.Invoke();
            Require(practice.BattleMode, "battle button switches to actual five-person combat");
            practice.SetPaused(true);
        });
        steps.Add(() => {
            var heroes = practice.Session.Mercenaries.Select(h => h.Position).ToArray();
            float hp = practice.Session.Monsters[0].Hp;
            practice.AdvanceSimulation(8);
            Require(practice.Session.Monsters[0].Hp < hp || practice.Session.Mercenaries.Where((h, i) => h.Position != heroes[i]).Any(), "live AI battle moves or damages combatants");
        });
        steps.Add(() => {
            Capture(practice, "Battle.png");
            practice.ToggleInvulnerable();
            Require(practice.Session.Mercenaries.All(h => h.Stats.Total(StatType.MaxHp) > 10000), "invulnerable observation can outlast the boss");
            practice.SetPaused(true);
            Require(Time.timeScale == 0 && SoulExpeditionRunner.GameSpeed == 0, "pause freezes animation and simulation");
            practice.SetPaused(false);
            Require(Time.timeScale == 1, "resume restores playback");
            practice.CycleSpeed(); practice.CycleSpeed(); practice.CycleSpeed();
            Require(Mathf.Approximately(practice.Speed, .25f) && Mathf.Approximately(SoulFx.Speed, .25f), "quarter-speed playback also slows effects");
            Require(sourceJson == JsonUtility.ToJson(practice.Boss), "source boss data is unchanged");
            Require(practice.Camera.GetComponentsInChildren<SpriteRenderer>().Count(r => r.name == "FloorFilter") <= 2, "resets do not accumulate floor filters");
        });
        foreach (var step in steps)
        {
            try { step(); }
            catch (Exception ex) { Finish(false, ex.ToString()); yield break; }
            yield return null;
            yield return null;
        }
        // Capture at playback speed too: a paused large time jump leaves old effect animations frozen.
        foreach (var id in new[] { "dragon_sky_flame", "dragon_sky_bomb", "dragon_meteors", "dragon_pools", "dragon_charge", "dragon_breath", "dragon_sweep" })
        {
            practice.SelectPattern(Array.FindIndex(practice.Patterns, p => p.Id == id));
            while (!Mathf.Approximately(practice.Speed, 1)) practice.CycleSpeed();
            practice.Loop = false; practice.SetPaused(true);
            Time.timeScale = 1; SoulExpeditionRunner.GameSpeed = 1;
            var cast = practice.Session.Monsters[0].BossCast;
            var times = new[] { cast.WindUp * .2f, cast.WindUp * .92f, cast.WindUp + cast.Action.FlybyTime * .5f + .05f,
                cast.WindUp + cast.Action.FlybyTime * 1.5f + .05f, cast.WindUp + cast.Action.ActiveTime + cast.Action.Recovery * .72f,
                cast.WindUp + cast.Action.ActiveTime + cast.Action.Recovery * .86f };
            var names = new[] { "Takeoff", "Offscreen", "Flyby", "ReturnFlyby", "Descent", "Landed" };
            if (id == "dragon_meteors")
            {
                times = new[] { .55f, cast.WindUp + .05f, cast.WindUp + .95f, cast.WindUp + 1.85f };
                names = new[] { "Prepare", "Wave1", "Wave2", "Wave3" };
            }
            if (id == "dragon_pools") { times = new[] { .85f, 1.7f, 6f, 17f }; names = new[] { "Spawn", "Walking", "Repositioned", "StillActive" }; }
            if (id == "dragon_charge")
            {
                times = new[] { cast.WindUp - .05f, cast.WindUp + cast.Action.ActiveTime * .5f, cast.WindUp + cast.Action.ActiveTime + .08f };
                names = new[] { "Warning", "Travel", "Stop" };
            }
            if (id == "dragon_breath" || id == "dragon_sweep")
            {
                times = new[] { cast.WindUp + .15f, cast.WindUp + .65f, cast.WindUp + cast.Action.ActiveTime - .1f };
                names = new[] { "MouthStart", "MouthStream", "MouthEnd" };
            }
            int capture = 0;
            float replayTime = 0, replayEnd = id == "dragon_pools" ? 18.9f : cast.WindUp + cast.Action.ActiveTime + cast.Action.Recovery - .1f;
            while (replayTime < replayEnd)
            {
                try { practice.AdvanceSimulation(.05f); }
                catch (Exception ex) { Finish(false, ex.ToString()); yield break; }
                replayTime += .05f;
                yield return new WaitForSeconds(.05f);
                if (capture < times.Length && replayTime >= times[capture])
                {
                    try { Capture(practice, id + "_" + names[capture++] + ".png"); }
                    catch (Exception ex) { Finish(false, ex.ToString()); yield break; }
                }
            }
            practice.SetPaused(true);
        }
        Finish(true, "Five random mercenaries / 14 pattern selections / mouth-anchored fixed and sweeping breath in four directions / ground-range alignment / front takeoff / fully offscreen / side flyby / landing warning / vulnerable landing / live AI battle / reset / invulnerability / enrage / pause / six unit views / source isolation passed.");
    }

    static void AddBreathChecks(List<Action> steps, SoulBossPractice practice, string id, Vector2 heading)
    {
        SoulMonster boss = null;
        SoulBossCast cast = null;
        steps.Add(() => {
            practice.SelectPattern(Array.FindIndex(practice.Patterns, p => p.Id == id));
            practice.Loop = false; practice.SetPaused(true);
            boss = practice.Session.Monsters[0];
            practice.Session.Mercenaries[0].Position = boss.Position + heading * 5;
            practice.Session.PlayPracticePattern(practice.Patterns[practice.PatternIndex], practice.Session.Mercenaries[0]);
            cast = boss.BossCast;
            practice.AdvanceSimulation(cast.WindUp + .04f);
        });
        steps.Add(() => {
            var view = practice.World.GetComponentsInChildren<SoulUnitView>().Single(v => v.Unit == boss);
            var flames = practice.World.GetComponentsInChildren<SoulBossBreathCone>();
            Require(flames.Length > 0, id + " creates mouth-connected flame geometry");
            foreach (var flame in flames)
            {
                var mesh = flame.GetComponentInChildren<MeshFilter>().sharedMesh;
                var points = mesh.vertices;
                Require(Vector3.Distance(flame.transform.TransformPoint(points[0]), view.MouthPosition) < .01f,
                    id + " starts at the animated mouth, including mirrored and vertical aiming");
                var end = flame.transform.TransformPoint(points[points.Length - 1]);
                Require(Mathf.Abs(Vector3.Distance(end, SoulWorldView.ToWorld(cast.Area.Origin)) - cast.Area.Size) < .01f,
                    id + " ends on the actual ground-range arc");
                Require(!flame.GetComponent<SpriteRenderer>().enabled && flame.GetComponentInChildren<MeshRenderer>().enabled,
                    "the mouth flame replaces the detached flat sprite");
            }
            practice.AdvanceSimulation(cast.Action.ActiveTime + cast.Action.Recovery + 1);
        });
        steps.Add(() => Require(practice.World.GetComponentsInChildren<SoulBossBreathCone>().Length == 0,
            "finishing the pattern removes its mouth flame"));
    }

    static void AddAerialChecks(List<Action> steps, SoulBossPractice practice, string id)
    {
        SoulMonster boss = null;
        SoulBossCast cast = null;
        SoulUnitView view = null;
        void AdvanceTo(float time) => practice.AdvanceSimulation(Mathf.Max(0, time - cast.Elapsed));
        steps.Add(() => {
            int index = Array.FindIndex(practice.Patterns, p => p.Id == id);
            Require(index >= 0, "aerial pattern is selectable in practice: " + id);
            practice.SelectPattern(index); practice.Loop = false; practice.SetPaused(true);
            boss = practice.Session.Monsters[0]; cast = boss.BossCast;
        });
        steps.Add(() => {
            view = practice.World.GetComponentsInChildren<SoulUnitView>().Single(v => v.Unit == boss);
            AdvanceTo(cast.WindUp * .2f);
        });
        steps.Add(() => {
            Require(cast.Action.Frames.Contains(view.BodySprite), "takeoff uses frontal sprite frames");
            Capture(practice, id + "_Takeoff.png");
            AdvanceTo(cast.WindUp * .92f);
        });
        steps.Add(() => {
            float top = practice.Camera.ViewportToWorldPoint(new Vector3(.5f, 1, 10)).y;
            Require(view.BodyRenderer.bounds.min.y > top && boss.Invulnerable, "entire dragon exits above the camera and becomes invulnerable");
            Require(!view.transform.Find("Shadow").GetComponent<SpriteRenderer>().enabled && !view.transform.Find("Hud").gameObject.activeSelf,
                "no ground shadow or overhead HP bar remains during flight");
            Capture(practice, id + "_Offscreen.png");
            AdvanceTo(cast.WindUp + cast.Action.FlybyTime * .5f + .05f);
        });
        steps.Add(() => {
            Require(view.BodyRenderer.enabled && cast.Action.FlightFrames.Contains(view.BodySprite), "side pass uses flight sprites");
            var viewport = practice.Camera.WorldToViewportPoint(view.BodyRenderer.bounds.center);
            Require(viewport.x > 0 && viewport.x < 1 && viewport.y > 0 && viewport.y < 1 && boss.Position == cast.Start,
                "dragon crosses the visible sky while its ground body remains inactive");
            Capture(practice, id + "_Flyby.png");
            AdvanceTo(cast.WindUp + cast.Action.FlybyTime * 1.5f + .05f);
        });
        steps.Add(() => {
            Require(view.BodyRenderer.enabled && view.BodyRenderer.transform.lossyScale.x < 0 && cast.Action.FlightFrames.Contains(view.BodySprite),
                "second flyby enters from the opposite side with mirrored flight frames");
            AdvanceTo(cast.WindUp + cast.Action.ActiveTime + cast.Action.Recovery * .72f);
        });
        steps.Add(() => {
            Require(cast.Landing != null && practice.Session.Shared.BossWarnings.Contains(cast.Landing) && boss.Invulnerable,
                "descent retains invulnerability and a landing warning");
            Capture(practice, id + "_Descent.png");
            AdvanceTo(cast.WindUp + cast.Action.ActiveTime + cast.Action.Recovery * .86f);
        });
        steps.Add(() => {
            Require(cast.Landed && !boss.Invulnerable && boss.Position == cast.Landing.Origin, "touchdown restores the marked ground body and vulnerability");
            Require(view.transform.Find("Shadow").GetComponent<SpriteRenderer>().enabled, "ground shadow returns after landing");
            Capture(practice, id + "_Landed.png");
            AdvanceTo(cast.WindUp + cast.Action.ActiveTime + cast.Action.Recovery + .1f);
        });
        steps.Add(() => Require(boss.BossCast == null && view.transform.Find("Hud").gameObject.activeSelf, "landing finishes with a normal grounded boss view"));
    }

    static void Require(bool value, string message)
    {
        if (!value) throw new Exception(message);
    }

    public static void Capture(SoulBossPractice practice, string name, string output = Output)
    {
        var camera = practice.Camera;
        var previous = camera.targetTexture;
        var active = RenderTexture.active;
        Rect viewport = camera.rect;
        int order = practice.Controls.sortingOrder;
        var texture = new RenderTexture(1920, 1080, 24);
        var screenshot = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
        try
        {
            practice.Controls.renderMode = RenderMode.ScreenSpaceCamera;
            practice.Controls.sortingOrder = 32000;
            practice.Controls.worldCamera = camera; practice.Controls.planeDistance = 1;
            camera.rect = new Rect(0, 0, 1, 1); camera.targetTexture = texture;
            Canvas.ForceUpdateCanvases(); camera.Render();
            RenderTexture.active = texture;
            screenshot.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); screenshot.Apply();
            Directory.CreateDirectory(output); File.WriteAllBytes(output + "/" + name, screenshot.EncodeToPNG());
        }
        finally
        {
            practice.Controls.renderMode = RenderMode.ScreenSpaceOverlay;
            practice.Controls.sortingOrder = order;
            camera.targetTexture = previous; camera.rect = viewport; RenderTexture.active = active;
            UnityEngine.Object.Destroy(texture); UnityEngine.Object.Destroy(screenshot);
        }
    }

    static void Finish(bool passed, string result)
    {
        Application.logMessageReceived -= RecordError;
        if (!string.IsNullOrEmpty(runtimeErrors)) { passed = false; result += "\nRuntime errors:\n" + runtimeErrors; }
        Directory.CreateDirectory(Output);
        File.WriteAllText(Output + "/Validation.txt", (passed ? "PASSED\n" : "FAILED\n") + result);
        File.Delete(Request);
        if (passed) Debug.Log("BOSS PRACTICE PLAY CHECKS PASSED: " + result); else Debug.LogError(result);
        if (Application.isBatchMode) EditorApplication.Exit(passed ? 0 : 1);
        else EditorApplication.isPlaying = false;
    }

    static void RecordError(string message, string stack, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) runtimeErrors += message + "\n" + stack + "\n";
    }
}
