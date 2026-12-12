namespace Vessel.View
{
    using UnityEngine;
    using Vessel.Core.Content;
    using Vessel.Core.Meta;

    /// <summary>
    /// S05 구역 선택 (기획서 12.3). 구역 1~10 세로 띠: 층 이름 · 색 미리보기(층 색 띠) · 보스 이름(실루엣 대신 글자) · 내 최고 기록(생존 시간, 클리어).
    /// 앞 구역 보스를 못 잡았거나 첫 플레이어블 밖이면 자물쇠. 고행 단계는 1막 엔딩 뒤(잠김 표시만). 버튼 출발 / 뒤로.
    /// 고른 띠를 한 번 더 누르면 출발. 판단은 코어 Flow.PickZone/ConfirmZone.
    /// </summary>
    public sealed class ZoneSelectScreen
    {
        static readonly Color[] ZoneTint =
        {
            new Color(0.55f, 0.6f, 0.75f), new Color(0.35f, 0.6f, 0.35f), new Color(0.55f, 0.45f, 0.3f), new Color(0.25f, 0.45f, 0.7f), new Color(0.85f, 0.45f, 0.2f),
            new Color(0.75f, 0.72f, 0.65f), new Color(0.75f, 0.65f, 1f), new Color(0.35f, 0.2f, 0.5f), new Color(0.3f, 0.4f, 0.45f), new Color(0.2f, 0.15f, 0.25f),
        };

        public void Enter(VesselGame g) { g.Nav.Reset(g.Flow.Zone - 1); }

        public void Draw(VesselGame g)
        {
            float sc = GuiKit.Scale;
            MetaState m = g.Meta;
            Flow f = g.Flow;
            GuiKit.Shadowed(new Rect(0, 24 * sc, Screen.width, 50 * sc), "구역 선택 · " + Names.Job(f.Job), GuiKit.Big);
            float x = Screen.width * 0.5f - 600 * sc, w = 1200 * sc, h = 68 * sc, y0 = 96 * sc;
            for (int z = 1; z <= Names.ZoneCount; z++)
            {
                var r = new Rect(x, y0 + (z - 1) * (h + 8 * sc), w, h);
                bool focused;
                bool pressed = g.Nav.Slot(r, out focused);
                bool open = FlowRules.ZoneSelectable(m, z);
                bool picked = z == f.Zone;
                GuiKit.Rect(r, picked ? new Color(0.28f, 0.22f, 0.42f, 0.97f) : GuiKit.Panel);
                GuiKit.Rect(new Rect(r.x, r.y, 14 * sc, r.height), open ? ZoneTint[z - 1] : new Color(0.2f, 0.2f, 0.2f));
                string head = "<b>" + z + "구역 · " + Names.Zone(z) + "</b>";
                string boss = "보스: " + (m.ZonesCleared.Contains(z) || open ? Names.Boss(z) : "???");
                GUI.Label(new Rect(r.x + 30 * sc, r.y + 6 * sc, 520 * sc, 30 * sc), open ? head : "<color=#888888>" + head + "</color>", GuiKit.Label);
                GUI.Label(new Rect(r.x + 30 * sc, r.y + 36 * sc, 520 * sc, 26 * sc), "<color=#bbbbbb>" + boss + "</color>", GuiKit.Small);
                float best;
                string rec = m.BestSurvival.TryGetValue(z, out best) ? "최고 " + Clock(best) + (m.ZonesCleared.Contains(z) ? " · <color=#ffd966>돌파</color>" : "") : "기록 없음";
                if (!open)
                {
                    string why = z > Balance.PlayableZones && m.ZonesCleared.Contains(z - 1) ? "다음 빌드" : FlowRules.LockText("zone:" + z);
                    rec = "<color=#ff9a66>잠김 · " + why + "</color>";
                }
                GUI.Label(new Rect(r.x + 600 * sc, r.y + 20 * sc, 580 * sc, 30 * sc), rec, GuiKit.Label);
                if (focused) GuiKit.Frame(r, open ? GuiKit.Gold : GuiKit.Faded, 3f * sc);
                if (pressed)
                {
                    if (picked && open) { g.Click(); f.ConfirmZone(m); return; }
                    if (f.PickZone(m, z)) g.Click(); else g.Audio.Play("UI_Click_Back");
                }
            }
            float by = y0 + Names.ZoneCount * (h + 8 * sc) + 6 * sc;
            GUI.Label(new Rect(x, by, w, 28 * sc), "<color=#888888>고행 단계: 1막 엔딩(8구역 보스) 뒤 열림</color>", GuiKit.Small);
            by += 36 * sc;
            bool can = FlowRules.ZoneSelectable(m, f.Zone);
            if (g.Nav.Item(new Rect(Screen.width * 0.5f - 400 * sc, by, 380 * sc, 76 * sc), "출발 · " + f.Zone + "구역", can, true)) { g.Click(); f.ConfirmZone(m); return; }
            if (g.Nav.Item(new Rect(Screen.width * 0.5f + 20 * sc, by, 380 * sc, 76 * sc), "뒤로")) { g.Click(true); f.Back(m); }
        }

        static string Clock(float t)
        {
            int sec = (int)t;
            return (sec / 60).ToString("00") + ":" + (sec % 60).ToString("00");
        }
    }
}
