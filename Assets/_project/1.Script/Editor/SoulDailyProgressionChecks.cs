using System;
using System.Linq;
using SoulMercenaries;
using UnityEditor;
using UnityEngine;

public static class SoulDailyProgressionChecks
{
    const string VillagePath = "Assets/_project/Data/SoulMercenaries/Village.asset";

    [MenuItem(ProjectKMenu.SoulDev + "웨이브 해금·하루 정산·탐험 컨디션 검증")]
    public static void Run()
    {
        var village = AssetDatabase.LoadAssetAtPath<SoulVillageData>(VillagePath);
        CheckPortal(village);
        CheckCondition(village);
        CheckDay(village);
        SoulBossFlowChecks.Run();
        Debug.Log("DAILY PROGRESSION CHECKS PASSED: wave gate/cap, stronger bosses/rewards, exploration condition, 22:00→08:00, daily summary, save/resume");
    }

    static void CheckPortal(SoulVillageData village)
    {
        var campaign = new SoulCampaign(village, 271);
        var party = campaign.Parties[0];
        Require(campaign.ChallengeBlock(party)?.Contains("웨이브") == true && campaign.DepartChallenge(party) == null,
            "portal stays locked before wave 1");
        Require(campaign.Depart(party, 271, challenge: true) == null, "generic departure cannot bypass the wave gate");
        campaign.WavesCleared = 3;
        var trip = campaign.DepartChallenge(party);
        Require(trip != null && trip.Session.ChallengeLimit == 3 && trip.Session.TargetFloor == 3, "wave 3 opens exactly floors 1–3");
        campaign.WavesCleared = 8; // an in-progress run keeps the limit chosen at departure
        for (int floor = 1; floor <= 3; floor++)
        {
            var session = trip.Session;
            Require(session.Floor == floor && session.ChallengeLimit == 3, "cap survives floor transition");
            foreach (var hero in session.Mercenaries) hero.PreventDeath = true;
            session.Monsters.Find(m => m.Data.Guardian).Hp = 0;
            session.Tick(.05f);
            campaign.Advance(0);
        }
        var result = campaign.LastReport(trip.Number);
        Require(trip.Settled && trip.Session.Floor == 3 && !trip.Session.HasNextFloor && result.ChallengeCompleted && result.ChallengeLimit == 3,
            "all parties return with a completed result at the unlocked cap");
        Require(SoulDungeonSession.ChallengePower == 2 && SoulDungeonSession.ChallengeDropChance == .5f,
            "portal strength and special equipment chance are increased");
        var boss = village.Dungeon.Roster(1).Boss;
        Require(Mathf.Approximately(SoulDungeonSession.BaseSoulChance(boss, true), SoulDungeonSession.BaseSoulChance(boss) * 3),
            "portal triples boss soul chance");
        Require(SoulDungeonSession.WaveBossPower(8) == 1.5f, "portal tuning does not strengthen waves");
    }

    static void CheckCondition(SoulVillageData village)
    {
        var campaign = new SoulCampaign(village, 272);
        var trip = campaign.Depart(campaign.Parties[0], 272);
        var hero = trip.Party[0];
        foreach (var monster in trip.Session.Monsters) monster.Position = new Vector2(-1000, -1000);
        foreach (var member in trip.Party) member.PreventDeath = true;
        trip.Session.AutoExplore = false;
        float from = hero.Condition;
        for (int i = 0; i < 1200; i++) trip.Session.Tick(.05f);
        Require(Mathf.Abs(from - hero.Condition - SoulCondition.PerDungeonHour) < .02f,
            "condition falls during one dungeon hour, before returning");
        float beforeSave = hero.Condition;
        var dto = SoulSave.Write(campaign).Roster.Find(h => h.Id == hero.Id);
        Require(Mathf.Approximately(dto.Condition, beforeSave), "saving an active expedition adds no fixed cost");
        trip.Session.LeaveDungeon("test");
        campaign.Return(trip);
        Require(Mathf.Approximately(hero.Condition, beforeSave), "returning adds no fixed cost");
        hero.Condition = 100;
        SoulCondition.Explore(hero, 60);
        float once = hero.Condition;
        hero.Condition = 100;
        SoulCondition.Explore(hero, 30); SoulCondition.Explore(hero, 30);
        Require(Mathf.Approximately(once, hero.Condition), "two short trips cost the same as one equally long trip");
        hero.Condition = 100;
        SoulCondition.Explore(hero, 60, .8f);
        Require(Mathf.Approximately(hero.Condition, 99.2f), "condition management scales the time-based cost");
        SoulCondition.Explore(hero, 1e6f);
        Require(hero.Condition == 0, "long exploration cannot drive condition below zero");
    }

    static void CheckDay(SoulVillageData village)
    {
        var campaign = new SoulCampaign(village, 273) { Clock = SoulClock.End - 1 };
        var trip = campaign.Depart(campaign.Parties[0], 273);
        Require(trip.ReturnAt == SoulClock.End, "late expedition is due back at 22:00");
        foreach (var monster in trip.Session.Monsters) monster.Position = new Vector2(-1000, -1000);
        foreach (var member in trip.Party) { member.Condition = 15; member.PreventDeath = true; }
        int gold = campaign.Gold;
        trip.Session.Gold = 321;
        trip.Session.Stash.Add(new SoulDrop(village.Dungeon.Roster(1).Boss.DroppedSoul) { Preserved = true });
        campaign.Advance(1, 100000);
        Require(trip.Settled && campaign.Away.Count == 0, "all dungeon expeditions return at closing");
        Require(campaign.Clock == SoulClock.DayMinutes + SoulClock.Start && SoulClock.HourMinute(campaign.Clock) == "08:00",
            "22:00 jumps directly to the next 08:00");
        Require(campaign.Roster.TrueForAll(h => h.Condition == 100), "every mercenary fully recovers each morning");
        var summary = campaign.DayResultPending;
        Require(summary != null && summary.Day == 1 && summary.Trips == 1 && summary.GoldTo == gold + 321 && summary.Souls == 1
            && summary.DungeonMinutes > 0, "previous-day settlement includes the last returning trip and exploration");
        float clock = campaign.Clock;
        campaign.Advance(5000);
        Require(campaign.Clock == clock && campaign.DayResultPending == summary && campaign.DepartBlock(campaign.Parties[0]) != null,
            "summary pauses the next day until confirmed");
        var saved = JsonUtility.FromJson<SoulSave.Game>(JsonUtility.ToJson(SoulSave.Write(campaign)));
        var loaded = SoulSave.Read(saved, village);
        Require(loaded.DayResultPending == null && loaded.TodayResult.Day == 2 && loaded.Clock == clock,
            "이어하기 drops the pending summary: no day popup on the way into the village; today's totals survive");
        loaded.Advance(1);
        Require(loaded.DayResultPending == null && loaded.Clock == clock + 1, "the loaded day runs at once");
        campaign.ConfirmDayResult();
        campaign.Advance(1);
        Require(campaign.DayResultPending == null && campaign.Clock == clock + 1, "confirm starts the next day exactly once");
        Require(SoulClock.ActiveElapsed(SoulClock.End, SoulClock.DayMinutes + SoulClock.Start) == 0,
            "skipped night does not count as exploration or play time");

        var defence = new SoulCampaign(village, 275) { Clock = SoulClock.End - 1, FloorsCleared = 1 };
        Require(defence.StartWave(), "wave fixture starts before closing");
        foreach (var defender in defence.Away.SelectMany(t => t.Party)) defender.Condition = 7;
        defence.Advance(1, 100000);
        Require(defence.DayResultPending != null && defence.Away.SelectMany(t => t.Party).All(h => h.Condition == 100),
            "morning also restores mercenaries still defending the village");

        saved.Clock = SoulClock.End + 30;
        saved.DayResultPending = null;
        saved.TodayResult = null;
        foreach (var member in saved.Roster) member.Condition = 3;
        loaded = SoulSave.Read(saved, village);
        Require(SoulClock.HourMinute(loaded.Clock) == "08:00" && loaded.Roster.TrueForAll(h => h.Condition == 100)
            && loaded.DayResultPending != null, "legacy night saves resume at a fully recovered morning with settlement");
    }

    public static void CheckPresentation()
    {
        var village = AssetDatabase.LoadAssetAtPath<SoulVillageData>(VillagePath);
        var host = new GameObject("DayResultCheck");
        try
        {
            var campaign = new SoulCampaign(village, 274) { Clock = SoulClock.End - 1, WavesCleared = 3 };
            campaign.TodayResult.Trips = 6;
            campaign.TodayResult.Kills = 128;
            campaign.TodayResult.Gear = 17;
            campaign.TodayResult.Souls = 4;
            campaign.TodayResult.DungeonMinutes = 1350;
            campaign.Advance(1);
            var panel = new SoulDayResultPanel(host.transform);
            panel.Tick(campaign);
            var canvas = host.GetComponentInChildren<Canvas>();
            Require(canvas != null && canvas.GetComponentsInChildren<TMPro.TextMeshProUGUI>().Any(t => t.text.Contains("모든 용병 컨디션")),
                "morning popup displays recovery and daily totals");
            SoulBossFlowChecks.Capture(canvas, "day-result.png");
            var button = canvas.GetComponentInChildren<UnityEngine.UI.Button>();
            button.onClick.Invoke();
            Require(campaign.DayResultPending == null, "morning confirmation releases the daily pause");
            Debug.Log("DAILY SUMMARY PRESENTATION CHECKS PASSED");
        }
        finally { UnityEngine.Object.DestroyImmediate(host); }
    }

    static void Require(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException("Daily progression: " + message);
    }
}
