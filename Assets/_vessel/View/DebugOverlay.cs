namespace Vessel.View
{
    using TMPro;
    using UnityEngine;
    using Vessel.Core.Sim;

    /// <summary>
    /// 개발용 표시 (기획서 12.9). F3: 틱 시간(최근 1초 평균·최대), 적·발사체·구슬 수, 사건 수.
    /// M7b: IMGUI → TMP 글자 하나(맨 앞 층). 1초에 한 번만 글자를 새로 만듦.
    /// </summary>
    public sealed class DebugOverlay
    {
        public bool Visible;

        double sumMs, maxMs, shownAvg, shownMax;
        int samples, eventsThisSecond, shownEvents, shownTicks;
        float windowStart;
        bool fresh;
        TextMeshProUGUI text;

        public void Toggle() { Visible = !Visible; fresh = true; }

        public void Attach(RectTransform layer)
        {
            text = VUi.Text(layer, "", 18f, Color.white, TextAlignmentOptions.TopLeft, "Debug");
            VUi.Edge(text.rectTransform, new Vector2(0f, 1f), new Vector2(12f, 210f), new Vector2(1200f, 90f));
            text.gameObject.SetActive(false);
        }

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
                fresh = true;
            }
        }

        public void Update(RunState s, int seed)
        {
            if (text == null) return;
            bool on = Visible && s != null;
            if (text.gameObject.activeSelf != on) text.gameObject.SetActive(on);
            if (!on || !fresh) return;
            fresh = false;
            text.text = "[F3] tick avg " + shownAvg.ToString("0.000") + "ms  max " + shownMax.ToString("0.000") + "ms  (" + shownTicks + " ticks/s)"
                + "\nenemies " + s.Enemies.Count + "  projectiles " + s.Projectiles.Count + "  orbs " + s.Pickups.Count
                + "  fields " + s.Fields.Count + "  clones " + s.Clones.Count
                + "\nevents/s " + shownEvents + "  spawned " + s.TotalSpawned + "  seed " + seed + "  tick " + s.Tick + "  job " + s.Job.Id;
        }
    }
}
