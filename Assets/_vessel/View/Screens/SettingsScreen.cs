namespace Vessel.View
{
    using System;
    using TMPro;
    using UnityEngine;
    using UnityEngine.UI;
    using Vessel.Core.Meta;

    /// <summary>
    /// S16 설정 (기획서 12.3) — M7b uGUI(원작 판 둘: 왼쪽 소리·화면, 오른쪽 조작·언어·기타). 판 위에서 열면 판을 어둡게 덮음(Over 층).
    /// 소리(전체·배경음·효과음 음량 −/막대/+) · 화면(흔들림 끔/약/보통 · 이펙트 밝기 100/70/40% · 피해 숫자 · 전체 화면 · 색 보조 빗금) ·
    /// 조작(필살기 자동 · 키 안내) · 언어 · 저장 지우기(확인 2번, 판 도중엔 안 보임). 켬/끔 버튼은 켬 = 초록.
    /// 값 모양·저장 왕복은 코어 GameSettings(테스트됨), 바꿀 때마다 저장(기획서 12.8). 원작 SettingsPopup은 원작 PopupManager가 필요해 안 씀.
    /// 언어: 지금 문구는 한국어만 있음 — English를 골라도 저장만 되고 화면은 한국어(하늘 확인 목록).
    /// </summary>
    public sealed class SettingsScreen : MenuScreen
    {
        const float RowH = 62f, LabelW = 330f, CtrlW = 420f;

        protected override void OnEnter() { G.Nav.Reset(0); }

        protected override void Build(RectTransform root)
        {
            GameSettings s = G.Settings;
            Flow f = G.Flow;
            if (f.SettingsReturn == VesselScreen.Run) VUi.Dim(root, 0.85f);
            else Backdrop(root, 0.85f);
            var stage = VUi.Stage(root);
            Title(stage, "설정", false);

            var left = Pane(stage, 120f, 110f, 820f, 700f, "Left");
            float y = 24f;
            Section(left, "소리", 30f, y); y += 40f;
            Volume(left, "전체 음량", s.Master, v => s.Master = v, ref y);
            Volume(left, "배경음", s.Music, v => s.Music = v, ref y);
            Volume(left, "효과음", s.Sfx, v => s.Sfx = v, ref y);
            y += 12f;
            Section(left, "화면", 30f, y); y += 40f;
            Choice(left, "화면 흔들림", s.ShakeName, () => s.CycleShake(), ref y);
            Choice(left, "이펙트 밝기", s.FxBrightness + "%", () => s.CycleBrightness(), ref y);
            Toggle(left, "피해 숫자", s.DamageNumbers, () => s.DamageNumbers = !s.DamageNumbers, ref y);
            Toggle(left, "전체 화면", s.Fullscreen, () => s.Fullscreen = !s.Fullscreen, ref y);
            Toggle(left, "색 보조 (붉은 장판 빗금)", s.ColorAssist, () => s.ColorAssist = !s.ColorAssist, ref y);

            var right = Pane(stage, 980f, 110f, 820f, 700f, "Right");
            y = 24f;
            Section(right, "조작", 30f, y); y += 40f;
            Toggle(right, "필살기 자동 발동", s.AutoUltimate, () => s.AutoUltimate = !s.AutoUltimate, ref y);
            Toggle(right, "키 안내 보기", s.KeyHints, () => s.KeyHints = !s.KeyHints, ref y);
            y += 12f;
            Section(right, "언어", 30f, y); y += 40f;
            Choice(right, "언어", s.Language == "ko" ? "한국어" : "English (문구 준비 중)", () => s.CycleLanguage(), ref y);
            if (f.SettingsReturn != VesselScreen.Run)
            {
                y += 12f;
                Section(right, "기타", 30f, y); y += 40f;
                string erase = f.EraseConfirms == 0 ? "저장 지우기" : "한 번 더 누르면 지움 (되돌릴 수 없음)";
                G.Nav.Button(right, erase, 30f, y, 760f, RowH - 8f, f.EraseConfirms == 0 ? VUi.Quiet : VUi.Bad, () =>
                {
                    G.Click();
                    if (G.Flow.EraseSave()) G.ReplaceMetaWithNew();
                    MarkDirty();
                }, true, null, 22f);
            }
            G.Nav.Button(stage, "뒤로", 960f - 220f, 860f, 440f, 86f, VUi.Confirm, () => { G.Click(true); G.Flow.Back(G.Meta); }, true, null, 28f);
            KeyHint(stage, "방향키·스틱 고르기 · Enter·A 바꾸기 · Esc·B 뒤로");
        }

        void Changed()
        {
            G.Click();
            G.ApplySettings();
            MarkDirty();
        }

        void Label(RectTransform pane, string text, float y)
        {
            var t = VUi.Line(pane, text, 22f, Color.white, TextAlignmentOptions.MidlineLeft);
            VUi.Place(t.rectTransform, 40f, y, LabelW, RowH - 8f);
        }

        void Volume(RectTransform pane, string label, int value, Action<int> set, ref float y)
        {
            Label(pane, label, y);
            float x = 820f - 30f - CtrlW;
            G.Nav.Button(pane, "−", x, y, 70f, RowH - 8f, VUi.Quiet, () => { set(GameSettings.StepVolume(value, -1)); Changed(); }, true, null, 28f);
            VUi.Bar(pane, x + 84f, y + (RowH - 8f) * 0.5f - 8f, CtrlW - 168f, 16f, VUi.Ember, value / 100f);
            var v = VUi.Line(pane, value.ToString(), 18f, Color.white, TextAlignmentOptions.Center);
            VUi.Place(v.rectTransform, x + 84f, y - 4f, CtrlW - 168f, 20f);
            G.Nav.Button(pane, "+", x + CtrlW - 70f, y, 70f, RowH - 8f, VUi.Quiet, () => { set(GameSettings.StepVolume(value, 1)); Changed(); }, true, null, 28f);
            y += RowH;
        }

        void Choice(RectTransform pane, string label, string value, Action next, ref float y)
        {
            Label(pane, label, y);
            G.Nav.Button(pane, value, 820f - 30f - CtrlW, y, CtrlW, RowH - 8f, VUi.Blue, () => { next(); Changed(); }, true, null, 22f);
            y += RowH;
        }

        void Toggle(RectTransform pane, string label, bool value, Action flip, ref float y)
        {
            Label(pane, label, y);
            G.Nav.Button(pane, value ? "켬" : "끔", 820f - 30f - CtrlW, y, CtrlW, RowH - 8f, value ? VUi.Confirm : VUi.Quiet, () => { flip(); Changed(); }, true, null, 22f);
            y += RowH;
        }
    }
}
