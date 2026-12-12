namespace Vessel.View
{
    using TMPro;
    using UnityEngine;
    using UnityEngine.UI;
    using Vessel.Core.Content;
    using Vessel.Core.Meta;

    /// <summary>
    /// S05 구역 선택 (기획서 12.3) — M7b uGUI. 원작 판 안 구역 1~10 세로 띠: 층 색 띠 · 구역 이름 · 보스 이름 · 내 최고 기록(생존 시간, [트로피] 돌파).
    /// 앞 구역 보스를 못 잡았거나 첫 플레이어블 밖이면 [자물쇠] + 조건. 고행 단계는 1막 엔딩 뒤(잠김 표시만). 버튼 출발 / 뒤로.
    /// 고른 띠를 한 번 더 누르면 출발. 판단은 코어 Flow.PickZone/ConfirmZone.
    /// </summary>
    public sealed class ZoneSelectScreen : MenuScreen
    {
        static readonly Color[] ZoneTint =
        {
            new Color(0.55f, 0.6f, 0.75f), new Color(0.35f, 0.6f, 0.35f), new Color(0.55f, 0.45f, 0.3f), new Color(0.25f, 0.45f, 0.7f), new Color(0.85f, 0.45f, 0.2f),
            new Color(0.75f, 0.72f, 0.65f), new Color(0.75f, 0.65f, 1f), new Color(0.35f, 0.2f, 0.5f), new Color(0.3f, 0.4f, 0.45f), new Color(0.2f, 0.15f, 0.25f),
        };

        protected override void OnEnter() { G.Nav.Reset(G.Flow.Zone - 1); }

        protected override void Build(RectTransform root)
        {
            MetaState m = G.Meta;
            Flow f = G.Flow;
            Backdrop(root, 0.82f);
            var stage = VUi.Stage(root);
            Title(stage, "구역 선택  ·  " + Names.Job(f.Job));

            const float x = 340f, w = 1240f, h = 66f, gap = 8f, y0 = 112f;
            var pane = Pane(stage, x - 16f, y0 - 16f, w + 32f, Names.ZoneCount * (h + gap) - gap + 32f, "Zones");
            for (int z = 1; z <= Names.ZoneCount; z++)
            {
                bool open = FlowRules.ZoneSelectable(m, z);
                bool picked = z == f.Zone;
                bool cleared = m.ZonesCleared.Contains(z);
                Color fill = picked ? VUi.Selected : VUi.Slot;
                var band = VUi.Framed(pane, fill, picked ? VUi.Blue : VUi.Border, 2f, "Zone");
                VUi.Place(band, 16f, 16f + (z - 1) * (h + gap), w, h);
                var strip = VUi.Panel(band, open ? ZoneTint[z - 1] : new Color(0.2f, 0.2f, 0.22f), true, "Tint");
                VUi.Place(strip.rectTransform, 4f, 4f, 16f, h - 8f);
                var head = VUi.Line(band, "<b>" + z + "구역 · " + Names.Zone(z) + "</b>", 24f, open ? Color.white : VUi.Section, TextAlignmentOptions.MidlineLeft);
                VUi.Place(head.rectTransform, 36f, 2f, 420f, 36f);
                var boss = VUi.Line(band, "보스: " + (cleared || open ? Names.Boss(z) : "???"), 17f, VUi.Sub, TextAlignmentOptions.MidlineLeft);
                VUi.Place(boss.rectTransform, 36f, 34f, 420f, 28f);

                float best;
                string rec;
                string icon = null;
                if (!open)
                {
                    string why = z > Balance.PlayableZones && m.ZonesCleared.Contains(z - 1) ? "다음 빌드" : FlowRules.LockText("zone:" + z);
                    rec = VUi.Colored("잠김 · " + why, new Color(1f, 0.6f, 0.4f));
                    icon = "ui:lock";
                }
                else if (m.BestSurvival.TryGetValue(z, out best))
                {
                    rec = "최고 " + VUi.Clock(best) + (cleared ? "  ·  " + VUi.Colored("돌파", VUi.Gold) : "");
                    if (cleared) icon = "ui:trophy";
                }
                else rec = VUi.Colored("기록 없음", VUi.Sub);
                var rt = VUi.Line(band, rec, 22f, Color.white, TextAlignmentOptions.MidlineRight, 14f);
                VUi.Place(rt.rectTransform, 480f, 0f, w - 480f - 70f, h);
                if (icon != null)
                {
                    var ic = VUi.Icon(band, Icon(icon));
                    VUi.Place(ic.rectTransform, w - 58f, 11f, 44f, 44f);
                }
                int zone = z;
                G.Nav.RegisterFramed(band, null, fill, picked ? VUi.Blue : VUi.Border, () =>
                {
                    if (zone == G.Flow.Zone && FlowRules.ZoneSelectable(G.Meta, zone)) { G.Click(); G.Flow.ConfirmZone(G.Meta); return; }
                    if (G.Flow.PickZone(G.Meta, zone)) { G.Click(); MarkDirty(); }
                    else G.Audio.Play("UI_Click_Back");
                });
            }
            float by = y0 + Names.ZoneCount * (h + gap) + 26f;
            var asc = VUi.Line(stage, "고행 단계: 1막 엔딩(8구역 보스) 뒤 열림", 18f, VUi.Section, TextAlignmentOptions.Center);
            VUi.Place(asc.rectTransform, x, by, w, 26f);
            by += 40f;
            bool can = FlowRules.ZoneSelectable(m, f.Zone);
            G.Nav.Button(stage, "출발  ·  " + f.Zone + "구역", 960f - 420f, by, 400f, 82f, VUi.Confirm, () => { G.Click(); G.Flow.ConfirmZone(G.Meta); }, can, Icon("ui:map"), 28f);
            G.Nav.Button(stage, "뒤로", 960f + 20f, by, 400f, 82f, VUi.Quiet, () => { G.Click(true); G.Flow.Back(G.Meta); }, true, null, 26f);
        }
    }
}
