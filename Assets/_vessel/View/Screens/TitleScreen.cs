namespace Vessel.View
{
    using System;
    using UnityEngine;
    using Vessel.Core.Meta;

    /// <summary>
    /// S01 부팅 · S02 타이틀 (기획서 12.3). 배경은 원작 타이틀 배경 Resources/SoulTitleBackground
    /// (원작 SoulTitleView.cs 69행이 Resources.Load&lt;Sprite&gt;("SoulTitleBackground")로 씀), 없으면 어두운 바탕.
    /// 로고는 원작 SoulTitleLogo(원작 UI 이미지에 붙는 컴포넌트)를 못 써서 글자로: "소울 베슬" + 부제 "한 명의 그릇".
    /// 버튼: 시작(저장 없음)/이어하기 · 설정 · 종료. 저장이 깨졌으면 "백업으로 복구 / 새로 시작" 2택 창.
    /// </summary>
    public sealed class TitleScreen
    {
        Sprite background;
        bool triedBackground;

        public void Enter(VesselGame g)
        {
            g.Nav.Reset(0);
        }

        Sprite Background()
        {
            if (triedBackground) return background;
            triedBackground = true;
            try { background = Resources.Load<Sprite>("SoulTitleBackground"); }
            catch (Exception) { background = null; }
            return background;
        }

        void DrawBackground()
        {
            Sprite bg = Background();
            if (bg == null) return;
            // 화면을 덮도록(비율 유지, 넘치는 쪽 자름) — 원작 AspectRatioFitter.EnvelopeParent와 같은 모양
            float aspect = bg.rect.width / bg.rect.height;
            float w = Screen.width, h = Screen.width / aspect;
            if (h < Screen.height) { h = Screen.height; w = h * aspect; }
            Bridge.IconBridge.Draw(new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h), bg, Color.white);
            GuiKit.Dim(0.35f);
        }

        void DrawLogo(float alpha)
        {
            float sc = GuiKit.Scale;
            Color old = GuiKit.Title.normal.textColor;
            GuiKit.Title.normal.textColor = new Color(0.85f, 0.92f, 1f, alpha);
            GuiKit.Shadowed(new Rect(0, 230 * sc, Screen.width, 110 * sc), "소울 베슬", GuiKit.Title);
            GuiKit.Title.normal.textColor = old;
            Color o2 = GuiKit.Big.normal.textColor;
            GuiKit.Big.normal.textColor = new Color(0.75f, 0.85f, 1f, alpha * 0.9f);
            GuiKit.Shadowed(new Rect(0, 350 * sc, Screen.width, 50 * sc), "한 명의 그릇", GuiKit.Big);
            GuiKit.Big.normal.textColor = o2;
        }

        /// <summary>S01: 로고 0.8초(아무 키나 누르면 건너뜀) → 저장 불러오기는 Start에서 이미 끝남 → 타이틀.</summary>
        public void DrawBoot(VesselGame g)
        {
            DrawBackground();
            DrawLogo(Mathf.Clamp01(Time.unscaledTime * 2f));
        }

        public void Draw(VesselGame g)
        {
            DrawBackground();
            DrawLogo(1f);
            float sc = GuiKit.Scale;
            Flow f = g.Flow;
            MetaState m = g.Meta;

            if (f.ProblemOpen)
            {
                var box = GuiKit.Centered(760, 330, 470);
                GuiKit.Rect(box, GuiKit.Panel);
                GuiKit.Frame(box, new Color(1f, 0.6f, 0.3f), 2f * sc);
                bool backup = f.LoadOutcome == SaveLoadOutcome.MainBrokenBackupOk;
                GUI.Label(new Rect(box.x + 30 * sc, box.y + 24 * sc, box.width - 60 * sc, 110 * sc),
                    backup ? "저장을 읽지 못했어.\n바로 전 저장(백업)은 읽을 수 있어." : "저장과 백업을 둘 다 읽지 못했어.\n깨진 파일은 vessel_save.json.broken으로 남겨 둠.", GuiKit.Label);
                float bw = box.width - 60 * sc, bh = 64 * sc, by = box.y + 150 * sc;
                if (backup && g.Nav.Item(new Rect(box.x + 30 * sc, by, bw, bh), "백업으로 복구", true, true))
                {
                    g.Click();
                    if (f.ResolveProblem(true)) g.ReplaceMetaWithNew();
                    return;
                }
                if (g.Nav.Item(new Rect(box.x + 30 * sc, backup ? by + bh + 14 * sc : by, bw, bh), "새로 시작", true, !backup))
                {
                    g.Click();
                    if (f.ResolveProblem(false)) g.ReplaceMetaWithNew();
                }
                return;
            }

            float w = 460, h = 70, y0 = 520, gap = 16;
            bool progress = f.HasProgress(m);
            if (g.Nav.Item(GuiKit.Centered(w, h, y0), progress ? "이어하기" : "시작", true, true)) { g.Click(); f.TitleStart(m); return; }
            if (g.Nav.Item(GuiKit.Centered(w, h, y0 + (h + gap)), "설정")) { g.Click(); g.OpenSettings(); return; }
            if (g.Nav.Item(GuiKit.Centered(w, h, y0 + 2 * (h + gap)), "종료")) { g.Click(true); g.Quit(); return; }
            if (progress)
                GUI.Label(GuiKit.Centered(800, 30, y0 + 3 * (h + gap) + 10), "<color=#9fc6ff>혼불 " + m.Embers + " · 환생 " + m.Reincarnations + " · 윤회 " + m.RebirthStage + "단계</color>", GuiKit.Center);
            GUI.Label(new Rect(16 * sc, Screen.height - 34 * sc, 900 * sc, 30 * sc), "<color=#888888>↑↓·스틱 이동 · Enter·A 고름 · Esc·B 뒤로</color>", GuiKit.Small);
        }
    }
}
