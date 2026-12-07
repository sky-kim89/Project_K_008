using System;
using System.Collections.Generic;
using System.Reflection;
using System.IO;
using SoulMercenaries;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SoulBossFlowChecks
{
    const string VillagePath = "Assets/_project/Data/SoulMercenaries/Village.asset";

    [MenuItem(ProjectKMenu.SoulDev + "보스 포탈 동시 이동·통합 결과 검증")]
    public static void Run()
    {
        var village = AssetDatabase.LoadAssetAtPath<SoulVillageData>(VillagePath);
        Require(village != null, "village fixture exists");
        CheckRun(village, false, false);
        CheckRun(village, true, false);
        CheckRun(village, false, true);
        CheckDetection(village);
        Debug.Log("BOSS FLOW CHECKS PASSED: simultaneous floors 1–8, manual/auto, rewards, fallen party, aggregate meters, save, boss detection");
    }

    static void CheckRun(SoulVillageData village, bool auto, bool wipe)
    {
        var campaign = new SoulCampaign(village, 891) { WavesCleared = 8 };
        var first = campaign.Parties[0];
        var second = new SoulParty { Number = 2 };
        var hero = first.Members[first.Members.Count - 1];
        first.Members.Remove(hero);
        second.Members.Add(hero);
        campaign.Parties.Add(second);
        var trips = campaign.DepartChallenge(new List<SoulParty> { first, second });
        Require(trips.Count == 2, "two parties enter one boss run");
        int day = trips[0].ChallengeDay;
        for (int floor = 1; floor <= SoulDungeonSession.BaseFloors; floor++)
        {
            var hall = trips[1].Session;
            foreach (var trip in trips)
                if (!trip.Settled)
                {
                    Require(trip.Session.Floor == floor && trip.Session.Shared == hall.Shared, "every survivor occupies the same floor " + floor);
                    trip.Session.AutoExplore = auto;
                    trip.Session.Unattended = false;
                    foreach (var member in trip.Session.Mercenaries) member.PreventDeath = true;
                    trip.Session.Tally.For(trip.Party[0]).Meter.Add(SoulMeterKind.Damage, "flow check", trip.Number * 100);
                }
            if (wipe && floor == 2)
            {
                var fallen = trips[0];
                foreach (var member in fallen.Session.Mercenaries) { member.PreventDeath = false; member.Hp = 0; }
                fallen.Session.Tick(.05f);
                campaign.Advance(0);
                Require(fallen.Settled && campaign.LastReport(fallen.Number).Outcome == "전멸", "fallen party returns before surviving parties");
                var another = campaign.Depart(first, 901);
                another.Session.LeaveDungeon("test");
                campaign.Return(another);
                Require(!campaign.LastReport(fallen.Number).Challenge && campaign.ChallengeReports(day).Count == 1,
                    "a fallen party's new trip does not overwrite its boss-run result");
            }
            var boss = hall.Monsters.Find(m => m.Data.Guardian);
            Require(hall.ShowsBoss(boss), "boss portal HP visible at any distance");
            var killers = (Dictionary<SoulCombatant, SoulMercenary>)typeof(SoulDungeonSession)
                .GetField("killers", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(hall);
            killers[boss] = trips[1].Party[0]; // last hit belongs to the second party, not the host
            boss.Hp = 0;
            hall.Tick(.05f);
            foreach (var trip in trips)
                if (!trip.Settled) Require(trip.Session.Finished && trip.Session.ChallengeWins.Contains(floor), "all survivors finish before moving " + floor);
            Require(hall.Tally.Items.Exists(item => item.Data == village.Dungeon.ChallengeReward(floor)), "unique boss reward collected before automatic departure " + floor);
            campaign.Advance(0);
            if (floor < SoulDungeonSession.BaseFloors)
                foreach (var trip in trips)
                    if (!trip.Settled) Require(trip.Session.Floor == floor + 1 && trip.Backlog == 0, "all survivors move together without carrying simulation backlog");
        }
        Require(campaign.Away.Count == 0 && trips.TrueForAll(t => t.Settled), "all parties settle after floor 8");
        var reports = campaign.ChallengeReports(day);
        Require(reports.Count == 2 && reports.Exists(r => r.ChallengeCompleted), "one result contains every participating party, including a fallen one");
        Require(reports[1].Heroes[0].Meter.Total(SoulMeterKind.Damage) == 1600, "meter accumulates across all eight floors");
        Require(campaign.ChallengeCleared.Count == 8, "all eight boss wins recorded");
        string saved = JsonUtility.ToJson(reports[1]);
        var restored = JsonUtility.FromJson<SoulTripReport>(saved);
        Require(restored.ChallengeCompleted && restored.ChallengeDay == day
            && restored.Heroes[0].Meter.Total(SoulMeterKind.Damage) == 1600, "result grouping and cumulative meter survive serialization");
        var reloaded = SoulSave.Read(JsonUtility.FromJson<SoulSave.Game>(JsonUtility.ToJson(SoulSave.Write(campaign))), village);
        Require(reloaded.ChallengeReports(day).Count == 2 && reloaded.ChallengeReports(day)[1].ChallengeCompleted,
            "campaign save keeps the whole boss run even after a participant's report is replaced");
    }

    const string UiRequest = "Temp/BossFlowUi.request";

    [InitializeOnLoadMethod]
    static void Install()
    {
        if (File.Exists(UiRequest)) EditorApplication.playModeStateChanged += OnPlay;
    }

    public static void Render()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Directory.CreateDirectory("Temp");
        File.WriteAllText(UiRequest, "render");
        EditorApplication.playModeStateChanged -= OnPlay;
        EditorApplication.playModeStateChanged += OnPlay;
        EditorApplication.isPlaying = true;
    }

    static void OnPlay(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredPlayMode || !File.Exists(UiRequest)) return;
        int code = 0;
        try
        {
            SoulDailyProgressionChecks.Run();
            CheckHud(AssetDatabase.LoadAssetAtPath<SoulVillageData>(VillagePath), true);
            SoulDailyProgressionChecks.CheckPresentation();
            Debug.Log("BOSS HUD PRESENTATION CHECKS PASSED");
        }
        catch (Exception error) { Debug.LogException(error); code = 1; }
        File.Delete(UiRequest);
        if (Application.isBatchMode) EditorApplication.Exit(code);
        else EditorApplication.isPlaying = false;
    }

    static void CheckHud(SoulVillageData village, bool capture)
    {
        var previous = SoulCampaign.Current;
        var host = new GameObject("BossHudCheck");
        host.SetActive(false);
        var canvas = SoulUi.OverlayCanvas("BossHudCheckCanvas", 0);
        try
        {
            var campaign = new SoulCampaign(village, 103) { WavesCleared = 8 };
            SoulCampaign.Current = campaign;
            var trip = campaign.DepartChallenge(campaign.Parties[0]);
            var boss = trip.Session.Monsters.Find(m => m.Data.Guardian);
            var controller = host.AddComponent<SoulGameplayController>();
            controller.SetPracticeSession(trip.Session);
            var hud = host.AddComponent<SoulHudView>();
            hud.Controller = controller;
            void Call(string method, params object[] args) => typeof(SoulHudView).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(hud, args);
            Call("BuildBossHud", canvas.transform);
            boss.Hp *= .42f;
            boss.Enraged = true;
            boss.Statuses.Add(new SoulStatusState { Kind = SoulStatus.Poison, Remaining = 7.5f, Stacks = 3, Grade = 2 });
            boss.AddTimedBuff("hud_check", new[] { new SoulStatBonus { Stat = StatType.Armor, Value = -10 } }, 12);
            Call("RefreshBossHud");
            var panel = (RectTransform)canvas.transform.Find("BossHud");
            var effects = panel.Find("Effects");
            Require(panel.gameObject.activeSelf && effects.childCount == 3, "boss HP shows enrage, status and timed debuff");
            var health = panel.Find("Bar").GetComponentInChildren<TextMeshProUGUI>();
            Require(health.text.Contains("42.0%"), "boss HUD shows actual HP percentage");
            boss.Statuses[0].Remaining = 3.2f;
            Call("RefreshBossHud");
            Require(Array.Exists(effects.GetComponentsInChildren<TextMeshProUGUI>(), t => t.text == "3.2s"), "status countdown updates without rebuilding effects");
            if (capture) Capture(canvas, "boss-hud.png");
            boss.Statuses.Clear(); boss.TimedBuffs.Clear(); boss.Enraged = false;
            Call("RefreshBossHud");
            Require(effects.childCount == 0 && panel.sizeDelta.y == 96, "expired effects disappear and HUD collapses");
            boss.Hp = 0;
            Call("RefreshBossHud");
            Require(!panel.gameObject.activeSelf, "dead boss HUD disappears");
            var result = new SoulWaveResultPanel(canvas.transform, null);
            int day = trip.ChallengeDay;
            for (int party = 1; party <= 6; party++)
            {
                var report = new SoulTripReport { Party = party, Challenge = true, ChallengeDay = day, ChallengeCompleted = true, Floor = 8, Gold = 100, Outcome = "최종층 돌파" };
                foreach (var hero in trip.Party)
                {
                    var entry = new SoulTripHero { Id = hero.Id, Name = hero.Name, Alive = true };
                    entry.Meter.Add(SoulMeterKind.Damage, "검증", party * 1234);
                    report.Heroes.Add(entry);
                }
                campaign.ChallengeResults.Add(report);
            }
            result.ShowChallenge(day, null);
            Require(result.Visible, "aggregate boss result opens using the wave result layout");
            if (capture) Capture(canvas, "boss-result.png");
            typeof(SoulWaveResultPanel).GetMethod("Close", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(result, null);
            Require(campaign.ChallengeResults.TrueForAll(r => r.Seen), "confirm marks every participant's report seen");
            foreach (var report in campaign.ChallengeResults) { report.Floor = 3; report.ChallengeLimit = 3; }
            result.ShowChallenge(day, null);
            Require(Array.Exists(canvas.GetComponentsInChildren<TextMeshProUGUI>(), t => t.text.Contains("1–3층 누적")),
                "limited boss result labels the unlocked cap instead of floor 8");
            if (capture) Capture(canvas, "boss-result-unlocked.png");
            typeof(SoulWaveResultPanel).GetMethod("Close", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(result, null);
        }
        finally
        {
            SoulCampaign.Current = previous;
            UnityEngine.Object.DestroyImmediate(host);
            UnityEngine.Object.DestroyImmediate(canvas.gameObject);
        }
    }

    public static void Capture(Canvas canvas, string file)
    {
        var cameraObject = new GameObject("BossHudCaptureCamera");
        var camera = cameraObject.AddComponent<Camera>();
        var target = new RenderTexture(1920, 1080, 24);
        var image = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
        var previous = RenderTexture.active;
        try
        {
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.025f, .03f, .045f);
            camera.targetTexture = target;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 1;
            Canvas.ForceUpdateCanvases();
            camera.Render();
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            image.Apply();
            Directory.CreateDirectory("output/validation/boss-flow");
            File.WriteAllBytes("output/validation/boss-flow/" + file, image.EncodeToPNG());
        }
        finally
        {
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            camera.targetTexture = null;
            RenderTexture.active = previous;
            UnityEngine.Object.DestroyImmediate(cameraObject);
            UnityEngine.Object.DestroyImmediate(target);
            UnityEngine.Object.DestroyImmediate(image);
        }
    }

    static void CheckDetection(SoulVillageData village)
    {
        var session = new SoulDungeonSession(village.Dungeon, village.StatRules,
            new List<SoulMercenary> { SoulDungeonSession.RecruitOne(village.StartingRoster[0], village.StatRules) }, 97, 1);
        var boss = session.Monsters.Find(m => m.Data.Guardian);
        var hero = session.Mercenaries[0];
        hero.Position = boss.Position + Vector2.right * (SoulDungeonSession.BossHudRange + 1);
        Require(!session.ShowsBoss(boss), "distant dungeon boss hides its HP");
        hero.Position = boss.Position + Vector2.right * SoulDungeonSession.BossHudRange;
        Require(session.ShowsBoss(boss), "dungeon boss detected at range boundary even through fog");
        hero.Hp = 0;
        Require(!session.ShowsBoss(boss), "fallen allies do not detect bosses");
        hero.Hp = 1;
        boss.Hp = 0;
        Require(!session.ShowsBoss(boss), "dead boss hides its HP");
        var wave = new SoulDungeonSession(village.Dungeon, village.StatRules,
            new List<SoulMercenary> { SoulDungeonSession.RecruitOne(village.StartingRoster[0], village.StatRules) }, 98, 1,
            wave: new SoulWavePlan { Number = 1 });
        boss = wave.Monsters.Find(m => m.Data.Guardian);
        wave.Mercenaries[0].Position = boss.Position + Vector2.right * 100;
        Require(wave.ShowsBoss(boss), "wave boss HP visible at any distance");
    }

    static void Require(bool value, string message)
    {
        if (!value) throw new InvalidOperationException("Boss flow: " + message);
    }
}
