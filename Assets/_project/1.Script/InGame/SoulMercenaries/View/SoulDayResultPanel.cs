using TMPro;
using UnityEngine;

namespace SoulMercenaries
{
    // One morning summary across scene loads; confirming it releases the campaign clock at 08:00.
    public sealed class SoulDayResultPanel
    {
        readonly RectTransform shade, body;
        readonly TextMeshProUGUI title, subtitle;
        SoulCampaign campaign;
        SoulDaySummary shown;

        public SoulDayResultPanel(Transform parent)
        {
            var canvas = SoulUi.OverlayCanvas("DayResultCanvas", 250, parent);
            var root = SoulUi.SafeRoot(canvas);
            shade = SoulUi.Panel("DayResult", root, new Color(0, 0, 0, .85f)).rectTransform;
            SoulUi.Stretch(shade);
            var box = SoulUi.Framed("Window", shade, SoulUi.PanelBg, SoulUi.Accent, 3);
            box.anchorMin = box.anchorMax = new Vector2(.5f, .5f);
            box.sizeDelta = new Vector2(1200, 900);
            title = SoulUi.Text(box, "", 60, SoulUi.Accent, TextAlignmentOptions.Center);
            title.fontStyle = FontStyles.Bold;
            SoulUi.Place(title.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(30, -108), new Vector2(-30, -20));
            subtitle = SoulUi.Text(box, "", 26, SoulUi.Good, TextAlignmentOptions.Center);
            SoulUi.Place(subtitle.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(30, -166), new Vector2(-30, -110));
            var area = SoulUi.Rect("Content", box);
            SoulUi.Place(area, Vector2.zero, Vector2.one, new Vector2(30, 130), new Vector2(-30, -180));
            body = SoulKit.Scroll(area);
            var ok = SoulUi.Button(box, "08:00 · 하루 시작", SoulUi.Confirm, () =>
            {
                campaign?.ConfirmDayResult();
                shade.gameObject.SetActive(false);
            }, 30, SoulIconSet.Ui("camp"));
            SoulUi.Place((RectTransform)ok.transform, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(-260, 24), new Vector2(260, 108));
            shade.gameObject.SetActive(false);
        }

        public void Tick(SoulCampaign current)
        {
            var report = current.DayResultPending;
            if (report == null) { shade.gameObject.SetActive(false); shown = null; return; }
            if (report == shown && campaign == current) return;
            if (SoulLoading.Busy || SoulDoorTransition.Busy || current.Watching != null && current.Watching.Settled) return;
            campaign = current;
            shown = report;
            SoulTooltip.Hide();
            title.text = $"{report.Day}일차 정산";
            subtitle.text = $"{SoulClock.Day(current.Clock)}일차 08:00 · 모든 용병 컨디션 100 회복";
            SoulUi.Clear(body);
            var grid = SoulKit.FitGrid(body, 480, 104, 14, 2);
            int gold = report.GoldTo - report.GoldFrom;
            Stat(grid, "금화 증감", $"{gold:+#,0;-#,0;0}", gold < 0 ? SoulUi.Bad : SoulUi.Accent);
            Stat(grid, "귀환한 원정", $"{report.Trips}회", Color.white);
            Stat(grid, "몬스터 처치", $"{report.Kills:N0}", Color.white);
            Stat(grid, "획득 장비", $"{report.Gear:N0}개", Color.white);
            Stat(grid, "확보한 영혼", $"{report.Souls:N0}개", SoulUi.Soul);
            Stat(grid, "누적 파티 탐험 시간", $"{report.DungeonMinutes / 60:0.0}시간", Color.white);
            var waves = SoulUi.Text(body, $"웨이브 진도 {report.WavesFrom} → {report.WavesTo}층 · 보스 훈련소 {current.ChallengeFloorLimit}층까지 도전 가능", 28, SoulUi.Accent);
            SoulUi.Layout(waves.gameObject, -1, 64);
            var news = SoulUi.Text(body, report.Morning.Count > 0 ? string.Join("\n", report.Morning) : "새로운 하루가 시작되었습니다.", 28, SoulUi.SubText);
            SoulUi.Layout(news.gameObject, -1, Mathf.Max(64, report.Morning.Count * 42));
            shade.gameObject.SetActive(true);
        }

        static void Stat(Transform parent, string name, string value, Color color)
        {
            var card = SoulUi.Framed("Stat", parent, SoulUi.Inset, SoulUi.PanelBorder, 2);
            var label = SoulUi.Text(card, name, 28, SoulUi.SubText);
            SoulUi.Place(label.rectTransform, Vector2.zero, new Vector2(.57f, 1), new Vector2(20, 8), new Vector2(0, -8));
            var amount = SoulUi.Text(card, value, 36, color, TextAlignmentOptions.MidlineRight);
            SoulUi.FitLine(amount, 26);
            SoulUi.Place(amount.rectTransform, new Vector2(.57f, 0), Vector2.one, new Vector2(0, 8), new Vector2(-20, -8));
        }
    }
}
