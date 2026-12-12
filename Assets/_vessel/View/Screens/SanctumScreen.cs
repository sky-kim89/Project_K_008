namespace Vessel.View
{
    using System.Collections.Generic;
    using UnityEngine;
    using Vessel.Bridge;
    using Vessel.Core.Content;
    using Vessel.Core.Meta;

    /// <summary>
    /// S03 영혼 성소 = 허브·환생 화면 (기획서 12.3). 가운데 제단(원작 Village/interior_altar.png) 위에 내 그릇(마지막 직업 아이콘),
    /// 위에 혼불·윤회 단계(다음 단계까지 막대)·환생 횟수. 큰 버튼 출정(기본 포커스), 작은 버튼 혼의 각인(살 수 있으면 점)·도감·기록·설정.
    /// 새 해금이 있으면 들어올 때 한 번 "새로 열림" 띠, 첫 사망 뒤 한 번 "혼불로 각인을 새겨." 말풍선.
    /// </summary>
    public sealed class SanctumScreen
    {
        List<string> band = new List<string>();
        float bandLeft, hintLeft;
        string hint;
        /// <summary>판 도중 꺼진 판의 혼불을 이번 실행에서 정산했으면 그 양(한 번 알림).</summary>
        public int SettledNotice;

        public void Enter(VesselGame g)
        {
            band = g.Flow.TakeUnlockBand();
            bandLeft = band.Count > 0 ? 5f : 0f;
            hint = g.Flow.SanctumHint;
            g.Flow.SanctumHint = null;
            hintLeft = hint != null ? 6f : 0f;
            g.Nav.Reset(0);
        }

        public void Draw(VesselGame g)
        {
            float sc = GuiKit.Scale;
            MetaState m = g.Meta;
            Flow f = g.Flow;
            if (Event.current.type == EventType.Repaint)
            {
                bandLeft -= Time.unscaledDeltaTime;
                hintLeft -= Time.unscaledDeltaTime;
            }

            // ---- 위: 혼불 · 윤회 · 환생 ----
            GuiKit.Shadowed(new Rect(40 * sc, 24 * sc, 600 * sc, 40 * sc), "<color=#8cd9ff>혼불 " + m.Embers + "</color>", GuiKit.Big);
            var stageBar = new Rect(Screen.width * 0.5f - 300 * sc, 34 * sc, 600 * sc, 16 * sc);
            int need = Reincarnation.XpForNext(m.RebirthStage);
            GuiKit.Bar(stageBar, m.RebirthStage >= Balance.RebirthMaxStage ? 1f : m.RebirthXp / (float)need, new Color(0f, 0f, 0f, 0.6f), new Color(0.7f, 0.6f, 1f));
            GUI.Label(new Rect(stageBar.x, stageBar.yMax + 4 * sc, stageBar.width, 28 * sc), "윤회 " + m.RebirthStage + "단계 · 기본 스탯 +" + Mathf.RoundToInt(Reincarnation.StageBonus(m.RebirthStage) * 100f) + "%", Centered());
            GuiKit.Shadowed(new Rect(Screen.width - 360 * sc, 24 * sc, 320 * sc, 40 * sc), "환생 " + m.Reincarnations + "회", RightBig());

            // ---- 가운데: 제단 + 내 그릇 ----
            var altar = GuiKit.Centered(360, 360, 160);
            if (g.Catalog != null && g.Catalog.AltarSprite != null) IconBridge.Draw(altar, g.Catalog.AltarSprite, Color.white);
            else GuiKit.Rect(new Rect(altar.x + 60 * sc, altar.y + 220 * sc, 240 * sc, 120 * sc), new Color(0.3f, 0.28f, 0.4f));
            var vessel = GuiKit.Centered(140, 140, 150 + 60 + Mathf.Sin(Time.unscaledTime * 1.5f) * 6f);
            IconBridge.Draw(vessel, g.Icons != null ? g.Icons.Icon("job:" + m.LastJob) : null, new Color(0.85f, 0.95f, 1f, 0.95f));
            GUI.Label(GuiKit.Centered(400, 30, 530), "<color=#bbbbbb>내 그릇 · " + Names.Job(m.LastJob) + "</color>", Centered());

            // ---- 버튼 ----
            if (g.Nav.Item(GuiKit.Centered(520, 90, 580), "출정", true, true)) { g.Click(); f.Depart(m); return; }
            bool imprintsOpen = FlowRules.ImprintsOpen(m);
            float w = 250, h = 64, y = 690, gap = 20;
            float x0 = -(4 * w + 3 * gap) * 0.5f;
            Rect r0 = Small(x0, y, w, h);
            if (g.Nav.Item(r0, imprintsOpen ? "혼의 각인" : "혼의 각인 (첫 환생 뒤)", imprintsOpen)) { g.Click(); f.OpenImprints(m); return; }
            if (FlowRules.CanBuyAnyImprint(m)) GuiKit.Dot(r0);
            if (g.Nav.Item(Small(x0 + (w + gap), y, w, h), "도감")) { g.Click(); f.OpenCodex(CodexTab.Skills); return; }
            if (g.Nav.Item(Small(x0 + 2 * (w + gap), y, w, h), "기록")) { g.Click(); f.OpenCodex(CodexTab.Records); return; }
            if (g.Nav.Item(Small(x0 + 3 * (w + gap), y, w, h), "설정")) { g.Click(); g.OpenSettings(); return; }

            // ---- 새로 열림 띠 · 말풍선 · 정산 ----
            if (bandLeft > 0f && band.Count > 0)
            {
                float a = Mathf.Clamp01(bandLeft);
                var b = new Rect(0, 800 * sc, Screen.width, (44 + 30 * Mathf.Min(band.Count, 6)) * sc);
                GuiKit.Rect(b, new Color(0.25f, 0.2f, 0.05f, 0.85f * a));
                GUI.Label(new Rect(0, b.y + 6 * sc, Screen.width, 34 * sc), "<color=#ffd966>새로 열림</color>", Centered());
                for (int i = 0; i < band.Count && i < 6; i++)
                    GUI.Label(new Rect(0, b.y + (40 + 30 * i) * sc, Screen.width, 30 * sc), UnlockText.Describe(band[i]), Centered());
            }
            if (hintLeft > 0f && hint != null)
            {
                var r = GuiKit.Centered(560, 56, 776);
                GuiKit.Rect(r, new Color(0.98f, 0.95f, 0.85f, 0.92f));
                Color old = GuiKit.Center.normal.textColor;
                GuiKit.Center.normal.textColor = new Color(0.1f, 0.08f, 0.15f);
                GUI.Label(r, hint, GuiKit.Center);
                GuiKit.Center.normal.textColor = old;
            }
            if (SettledNotice > 0)
                GUI.Label(new Rect(40 * sc, 70 * sc, 700 * sc, 30 * sc), "<color=#8cd9ff>지난번 판 도중 종료 → 혼불 +" + SettledNotice + " 정산</color>", GuiKit.Small);
            GUI.Label(new Rect(16 * sc, Screen.height - 34 * sc, 900 * sc, 30 * sc), "<color=#888888>Esc·B 타이틀로</color>", GuiKit.Small);
        }

        static Rect Small(float xFromCenter, float y, float w, float h)
        {
            float sc = GuiKit.Scale;
            return new Rect(Screen.width * 0.5f + xFromCenter * sc, y * sc, w * sc, h * sc);
        }

        static GUIStyle centered, rightBig;
        static int styleHeight;

        static GUIStyle Centered()
        {
            if (centered == null || styleHeight != Screen.height) { styleHeight = Screen.height; centered = new GUIStyle(GuiKit.Label) { alignment = TextAnchor.UpperCenter }; rightBig = new GUIStyle(GuiKit.Big) { alignment = TextAnchor.UpperRight }; }
            return centered;
        }

        static GUIStyle RightBig() { Centered(); return rightBig; }
    }
}
