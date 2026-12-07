using UnityEngine;

namespace SoulMercenaries
{
    // Only 08:00–22:00 is played; the night skips to the next morning. Absolute dates still use 24-hour days
    // so training, treatments and saved deadlines keep their meaning. Dungeon time runs eight times faster.
    public static class SoulClock
    {
        public const float MinutesPerSecond = 1;            // village minutes per real second (Advance)
        public const float DayMinutes = 24 * 60;
        public const float Start = 8 * 60;                  // a new company wakes at 08:00 on day 1
        public const float End = 22 * 60, ActiveMinutes = End - Start;
        public const float StayMinutes = 6 * 60;            // village minutes a party stays down
        public const float DungeonRate = 8;                 // dungeon minutes per village minute
        public const float WatchRate = 1 / DungeonRate;     // watching a party, the village slows to its pace

        public static int Day(float clock) => Mathf.FloorToInt(clock / DayMinutes) + 1;
        public static float TimeOfDay(float clock) => clock - (Day(clock) - 1) * DayMinutes;

        public static float DayEnd(float clock) => (Day(clock) - 1) * DayMinutes + End;
        public static float NextMorning(float clock) => Day(clock) * DayMinutes + Start;
        public static float PlayedMinutes(float clock) => (Day(clock) - 1) * ActiveMinutes + Mathf.Clamp(TimeOfDay(clock) - Start, 0, ActiveMinutes);
        public static float ActiveElapsed(float from, float to) => Mathf.Max(0, PlayedMinutes(to) - PlayedMinutes(from));

        // Six hours after going in — 22:00 at the latest.
        public static float ReturnTime(float departed) => Mathf.Min(departed + StayMinutes, DayEnd(departed));

        // Dungeon hours left for a party due back at `returnAt`.
        public static float DungeonHoursLeft(float clock, float returnAt) => Mathf.Max(0, returnAt - clock) * DungeonRate / 60;

        public static string HourMinute(float clock)
        {
            int minutes = Mathf.FloorToInt(TimeOfDay(clock));
            return $"{minutes / 60:00}:{minutes % 60:00}";
        }

        public static string Text(float clock) => $"{Day(clock)}일차 {HourMinute(clock)}";
    }
}
