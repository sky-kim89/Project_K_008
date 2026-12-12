namespace Vessel.View
{
    using SoulMercenaries;
    using UnityEngine;
    using UnityEngine.EventSystems;

    /// <summary>
    /// 화면 하나짜리 캔버스(원작 SoulUi.OverlayCanvas 그대로: Screen Space Overlay · 1920×1080 · Expand) + 층.
    /// 층(뒤 → 앞): Screens(메뉴 화면) · Run(HUD) · RunPanel(카드·영혼·합성·일시정지·보스 띠) · Over(판 위 설정) · Top(튜토리얼 말풍선·개발 표시).
    /// 장면에 EventSystem이 없으면 만듦(옛 입력 — 이 프로젝트는 Input Manager, 원작 장면과 같음).
    /// 처음 실행 때 원작 풀(SoulUiPool)을 몇 프레임에 나눠 미리 채움 — 첫 카드 창이 GameObject를 한꺼번에 만들며 멈칫하지 않게.
    /// </summary>
    public sealed class UiRoot
    {
        public readonly Canvas Canvas;
        public readonly RectTransform Screens, Run, RunPanel, Over, Top;
        readonly RectTransform warm;
        int warmLeft = 6;

        public UiRoot(Transform parent)
        {
            Canvas = SoulUi.OverlayCanvas("VesselUi", 20, parent);
            Screens = Layer("Screens");
            Run = Layer("Run");
            RunPanel = Layer("RunPanel");
            Over = Layer("Over");
            Top = Layer("Top");
            warm = Layer("Warm");
            warm.gameObject.SetActive(false);
            if (EventSystem.current == null && Object.FindFirstObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
                es.transform.SetParent(parent, false);
            }
        }

        RectTransform Layer(string name)
        {
            var rt = SoulUi.Rect(name, Canvas.transform);
            SoulUi.Stretch(rt);
            return rt;
        }

        /// <summary>판 밖에서 한 프레임에 조금씩: 풀에 글 80 · 그림 160 · 빈 칸 60을 미리(카드 창 4장 + HUD 정도).</summary>
        public void WarmStep()
        {
            if (warmLeft <= 0) return;
            warmLeft--;
            for (int i = 0; i < 14; i++) SoulUiPool.Take(SoulUiPool.Kind.Text, "w", warm);
            for (int i = 0; i < 27; i++) SoulUiPool.Take(SoulUiPool.Kind.Image, "w", warm);
            for (int i = 0; i < 10; i++) SoulUiPool.Take(SoulUiPool.Kind.Rect, "w", warm);
            if (warmLeft == 0) SoulUiPool.ReleaseChildren(warm); // 마지막에 한꺼번에 돌려줌(그 전에 돌려주면 다음 걸음이 같은 걸 다시 꺼냄)
        }
    }
}
