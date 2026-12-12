namespace Vessel.View
{
    using UnityEngine;
    using Vessel.Core.Meta;

    /// <summary>
    /// S16 설정 (기획서 12.3). 소리(전체·배경음·효과음 음량) · 화면(흔들림 끔/약/보통 · 이펙트 밝기 100/70/40% · 피해 숫자 ·
    /// 전체 화면 · 색 보조 빗금) · 조작(필살기 자동 · 키 안내) · 언어 · 저장 지우기(확인 2번, 판 도중엔 안 보임).
    /// 값 모양·저장 왕복은 코어 GameSettings(테스트됨), 바꿀 때마다 저장(기획서 12.8). 원작 SettingsPopup은 원작 PopupManager가 필요해 안 씀.
    /// 언어: 지금 문구는 한국어만 있음 — English를 골라도 저장만 되고 화면은 한국어(하늘 확인 목록).
    /// </summary>
    public sealed class SettingsScreen
    {
        public void Enter(VesselGame g) { g.Nav.Reset(0); }

        public void Draw(VesselGame g)
        {
            float sc = GuiKit.Scale;
            GameSettings s = g.Settings;
            Flow f = g.Flow;
            GuiKit.Shadowed(new Rect(0, 24 * sc, Screen.width, 50 * sc), "설정", GuiKit.Big);
            float lx = Screen.width * 0.5f - 520 * sc, vx = Screen.width * 0.5f + 20 * sc;
            float y = 100 * sc, h = 56 * sc, step = 64 * sc, bw = 480 * sc;

            Section("소리", lx, ref y);
            if (Volume(g, "전체 음량", ref s.Master, lx, vx, ref y, h, step)) return;
            if (Volume(g, "배경음", ref s.Music, lx, vx, ref y, h, step)) return;
            if (Volume(g, "효과음", ref s.Sfx, lx, vx, ref y, h, step)) return;

            Section("화면", lx, ref y);
            Label("화면 흔들림", lx, y, h);
            if (g.Nav.Item(new Rect(vx, y, bw, h), s.ShakeName)) { s.CycleShake(); Changed(g); return; }
            y += step;
            Label("이펙트 밝기", lx, y, h);
            if (g.Nav.Item(new Rect(vx, y, bw, h), s.FxBrightness + "%")) { s.CycleBrightness(); Changed(g); return; }
            y += step;
            if (Toggle(g, "피해 숫자", ref s.DamageNumbers, lx, vx, ref y, h, step)) return;
            if (Toggle(g, "전체 화면", ref s.Fullscreen, lx, vx, ref y, h, step)) return;
            if (Toggle(g, "색 보조 (붉은 장판에 빗금)", ref s.ColorAssist, lx, vx, ref y, h, step)) return;

            Section("조작", lx, ref y);
            if (Toggle(g, "필살기 자동 발동", ref s.AutoUltimate, lx, vx, ref y, h, step)) return;
            if (Toggle(g, "키 안내 보기", ref s.KeyHints, lx, vx, ref y, h, step)) return;

            Section("언어", lx, ref y);
            Label("언어", lx, y, h);
            if (g.Nav.Item(new Rect(vx, y, bw, h), s.Language == "ko" ? "한국어" : "English (문구 준비 중)")) { s.CycleLanguage(); Changed(g); return; }
            y += step + 10 * sc;

            if (f.SettingsReturn != VesselScreen.Run)
            {
                string erase = f.EraseConfirms == 0 ? "저장 지우기" : "한 번 더 누르면 지움 (되돌릴 수 없음)";
                if (g.Nav.Item(new Rect(lx, y, 460 * sc, h), erase))
                {
                    g.Click();
                    if (f.EraseSave()) g.ReplaceMetaWithNew();
                    return;
                }
            }
            if (g.Nav.Item(new Rect(vx, y, bw, h), "뒤로", true, true)) { g.Click(true); f.Back(g.Meta); }
        }

        static void Changed(VesselGame g)
        {
            g.Click();
            g.ApplySettings();
        }

        static void Section(string name, float x, ref float y)
        {
            float sc = GuiKit.Scale;
            GUI.Label(new Rect(x, y, 600 * sc, 30 * sc), "<color=#ffd966>" + name + "</color>", GuiKit.Label);
            y += 34 * sc;
        }

        static void Label(string text, float x, float y, float h)
        {
            GUI.Label(new Rect(x + 20 * GuiKit.Scale, y + h * 0.2f, 500 * GuiKit.Scale, h), text, GuiKit.Label);
        }

        static bool Volume(VesselGame g, string label, ref int value, float lx, float vx, ref float y, float h, float step)
        {
            float sc = GuiKit.Scale;
            Label(label, lx, y, h);
            bool changed = false;
            if (g.Nav.Item(new Rect(vx, y, 90 * sc, h), "−")) { value = GameSettings.StepVolume(value, -1); changed = true; }
            GuiKit.Bar(new Rect(vx + 104 * sc, y + h * 0.35f, 272 * sc, h * 0.3f), value / 100f, new Color(0f, 0f, 0f, 0.5f), GuiKit.Ember);
            GUI.Label(new Rect(vx + 104 * sc, y, 272 * sc, h), value.ToString(), GuiKit.Center);
            if (!changed && g.Nav.Item(new Rect(vx + 390 * sc, y, 90 * sc, h), "+")) { value = GameSettings.StepVolume(value, 1); changed = true; }
            y += step;
            if (changed) Changed(g);
            return changed;
        }

        static bool Toggle(VesselGame g, string label, ref bool value, float lx, float vx, ref float y, float h, float step)
        {
            Label(label, lx, y, h);
            bool hit = g.Nav.Item(new Rect(vx, y, 480 * GuiKit.Scale, h), value ? "켬" : "끔");
            y += step;
            if (!hit) return false;
            value = !value;
            Changed(g);
            return true;
        }
    }
}
