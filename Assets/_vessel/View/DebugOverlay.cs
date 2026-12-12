namespace Vessel.View
{
    using UnityEngine;
    using Vessel.Core.Sim;

    /// <summary>
    /// 개발용 표시 (기획서 12.9). 항상: 체력·시간·처치·경험치 한 줄(M2 HUD 전까지 임시).
    /// F3: 틱 시간(최근 1초 평균·최대), 적·발사체·구슬 수, 사건 수.
    /// 글자는 영문(기본 글꼴에 한글이 없을 수 있어서).
    /// </summary>
    public sealed class DebugOverlay
    {
        public bool Visible;

        double sumMs, maxMs, shownAvg, shownMax;
        int samples, eventsThisSecond, shownEvents, shownTicks;
        float windowStart;
        GUIStyle style;

        public void Toggle() { Visible = !Visible; }

        public void RecordTick(double ms, int events)
        {
            sumMs += ms;
            if (ms > maxMs) maxMs = ms;
            samples++;
            eventsThisSecond += events;
            if (Time.unscaledTime - windowStart >= 1f)
            {
                shownAvg = samples > 0 ? sumMs / samples : 0;
                shownMax = maxMs;
                shownTicks = samples;
                shownEvents = eventsThisSecond;
                sumMs = maxMs = 0;
                samples = eventsThisSecond = 0;
                windowStart = Time.unscaledTime;
            }
        }

        public void Draw(RunState s, int seed)
        {
            if (s == null) return;
            if (style == null)
            {
                style = new GUIStyle(GUI.skin.label) { fontSize = 18 };
                style.normal.textColor = Color.white;
            }
            int sec = (int)s.TimeSeconds;
            string line = "HP " + Mathf.CeilToInt(s.Player.Hp) + "/" + Mathf.CeilToInt(s.Player.MaxHp)
                + "   " + (sec / 60).ToString("00") + ":" + (sec % 60).ToString("00")
                + "   Kills " + s.Kills + "   XP " + s.Xp.ToString("0.0")
                + (s.Player.DodgeCooldown > 0f ? "   Dodge " + s.Player.DodgeCooldown.ToString("0.0") : "   Dodge ready");
            GUI.Label(new Rect(12, 8, 900, 28), line, style);

            if (s.Phase == RunPhase.Ended)
                GUI.Label(new Rect(12, 36, 900, 28), (s.EndReason == RunEndReason.Died ? "DEAD" : "TIME UP") + "  -  press R to restart", style);

            if (!Visible) return;
            string dbg = "[F3] tick avg " + shownAvg.ToString("0.000") + "ms  max " + shownMax.ToString("0.000") + "ms  (" + shownTicks + " ticks/s)"
                + "\nenemies " + s.Enemies.Count + "  projectiles " + s.Projectiles.Count + "  orbs " + s.Pickups.Count
                + "\nevents/s " + shownEvents + "  spawned " + s.TotalSpawned + "  seed " + seed + "  tick " + s.Tick;
            GUI.Label(new Rect(12, 64, 900, 90), dbg, style);
        }
    }
}
