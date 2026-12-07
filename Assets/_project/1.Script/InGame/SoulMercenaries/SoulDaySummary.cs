using System;
using System.Collections.Generic;
using UnityEngine;

namespace SoulMercenaries
{
    [Serializable]
    public sealed class SoulDaySummary
    {
        public int Day, GoldFrom, GoldTo, Trips, Kills, Gear, Souls, WavesFrom, WavesTo;
        public float DungeonMinutes;
        public List<string> Morning = new List<string>();
    }

    public sealed partial class SoulCampaign
    {
        public SoulDaySummary TodayResult;
        public SoulDaySummary DayResultPending;

        void BeginDayResult() => TodayResult = new SoulDaySummary
        {
            Day = SoulClock.Day(Clock), GoldFrom = Gold, WavesFrom = WavesCleared,
        };

        void CloseDay()
        {
            ClearDungeon(); // settle loot and reports against the day that actually ended
            TodayResult.GoldTo = Gold;
            TodayResult.WavesTo = WavesCleared;
            DayResultPending = TodayResult;
            float nightHours = (SoulClock.NextMorning(Clock) - Clock) / 60;
            Clock = SoulClock.NextMorning(Clock);
            MendAtHome(Mathf.FloorToInt(nightHours));
            FinishDrills();
            FinishTreatments();
            NewDay();
            BeginDayResult();
        }

        void RecoverMorningCondition()
        {
            foreach (var hero in Roster) hero.Condition = SoulCondition.Max;
            foreach (var trip in Away) foreach (var hero in trip.Party) hero.Condition = SoulCondition.Max;
        }

        // Older saves could stop during the night; resume at a playable morning with their timers intact.
        public void ResumeDaytime()
        {
            float time = SoulClock.TimeOfDay(Clock);
            if (time >= SoulClock.End) CloseDay();
            else if (time < SoulClock.Start)
            {
                Clock += SoulClock.Start - time;
                FinishDrills();
                FinishTreatments();
                RecoverMorningCondition();
            }
        }

        public void ConfirmDayResult()
        {
            DayResultPending = null;
            Changed();
        }
    }
}
