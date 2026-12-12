namespace Vessel.View
{
    using System.Collections.Generic;
    using SoulMercenaries;
    using TMPro;
    using UnityEngine;
    using UnityEngine.UI;
    using Vessel.Core.Content;
    using Vessel.Core.Meta;

    /// <summary>
    /// S03 영혼 성소 = 허브·환생 화면 (기획서 12.3) — M7b uGUI. 원작 타이틀 배경(어둡게) 위,
    /// 가운데 제단(원작 Village/interior_altar.png) 위에 내 그릇(마지막 직업 아이콘, 둥실), 위 왼쪽 [혼불 아이콘] 혼불 · 가운데 윤회 단계 막대 ·
    /// 오른쪽 [영혼석 아이콘] 환생 횟수. 큰 버튼 출정(초록, 기본 포커스), 작은 버튼 [아이콘] 혼의 각인(살 수 있으면 점)·도감·기록·설정.
    /// 새 해금이 있으면 들어올 때 한 번 "새로 열림" 띠(5초), 첫 사망 뒤 한 번 "혼불로 각인을 새겨." 말풍선(튜토리얼과 같은 모양).
    /// </summary>
    public sealed class SanctumScreen : MenuScreen
    {
        List<string> band = new List<string>();
        float bandLeft, hintLeft;
        string hint;
        RectTransform vessel, bandRoot, hintRoot;
        CanvasGroup bandGroup, hintGroup;
        /// <summary>판 도중 꺼진 판의 혼불을 이번 실행에서 정산했으면 그 양(한 번 알림).</summary>
        public int SettledNotice;

        protected override void OnEnter()
        {
            band = G.Flow.TakeUnlockBand();
            bandLeft = band.Count > 0 ? 5f : 0f;
            hint = G.Flow.SanctumHint;
            G.Flow.SanctumHint = null;
            hintLeft = hint != null ? 6f : 0f;
            G.Nav.Reset(0);
        }

        protected override void Build(RectTransform root)
        {
            MetaState m = G.Meta;
            Flow f = G.Flow;
            Backdrop(root, 0.6f);
            var stage = VUi.Stage(root);

            // ---- 위: 혼불 · 윤회 · 환생 ----
            EmberChip(stage, 40f, 26f);
            int need = Reincarnation.XpForNext(m.RebirthStage);
            float ratio = m.RebirthStage >= Balance.RebirthMaxStage ? 1f : m.RebirthXp / (float)need;
            var stagePane = Pane(stage, 960f - 330f, 24f, 660f, 78f, "Rebirth");
            var st = VUi.Line(stagePane, "윤회 " + m.RebirthStage + "단계  ·  기본 스탯 +" + Mathf.RoundToInt(Reincarnation.StageBonus(m.RebirthStage) * 100f) + "%", 22f, Color.white, TextAlignmentOptions.Center);
            VUi.Place(st.rectTransform, 16f, 8f, 628f, 30f);
            VUi.Bar(stagePane, 20f, 46f, 620f, 16f, VUi.Soul, ratio);
            var reb = VUi.Framed(stage, VUi.PanelBg, VUi.Border, 2f, "Reincarnations");
            VUi.Place(reb, 1880f - 260f, 26f, 260f, 52f);
            var ri = VUi.Icon(reb, Icon("ui:soul_stone"));
            VUi.Place(ri.rectTransform, 8f, 6f, 40f, 40f);
            var rt = VUi.Line(reb, "환생 " + m.Reincarnations + "회", 24f, Color.white, TextAlignmentOptions.MidlineRight);
            VUi.Place(rt.rectTransform, 50f, 0f, 196f, 52f);
            if (SettledNotice > 0)
            {
                var sn = VUi.Line(stage, "지난번 판 도중 종료 → 혼불 +" + SettledNotice + " 정산", 18f, VUi.Ember, TextAlignmentOptions.MidlineLeft);
                VUi.Place(sn.rectTransform, 40f, 84f, 700f, 26f);
            }

            // ---- 가운데: 제단 + 내 그릇 ----
            var glow = VUi.Icon(stage, ViewKit.Circle, new Color(0.55f, 0.75f, 1f, 0.12f), "Glow");
            glow.preserveAspect = false;
            VUi.PlaceCentered(glow.rectTransform, 960f, 360f, 520f, 520f);
            if (G.Catalog != null && G.Catalog.AltarSprite != null)
            {
                var altar = VUi.Icon(stage, G.Catalog.AltarSprite);
                VUi.Place(altar.rectTransform, 960f - 180f, 150f, 360f, 360f);
            }
            var vi = VUi.Icon(stage, Icon("job:" + m.LastJob), new Color(0.85f, 0.95f, 1f, 0.95f), "Vessel");
            vessel = vi.rectTransform;
            VUi.PlaceCentered(vessel, 960f, 280f, 140f, 140f);
            var mine = VUi.Line(stage, "내 그릇 · " + Names.Job(m.LastJob), 22f, VUi.Sub, TextAlignmentOptions.Center);
            VUi.Place(mine.rectTransform, 760f, 520f, 400f, 30f);

            // ---- 버튼 ----
            G.Nav.Button(stage, "출정", 960f - 260f, 574f, 520f, 92f, VUi.Confirm, () => { G.Click(); f.Depart(m); }, true, Icon("ui:map"), 34f);
            bool imprintsOpen = FlowRules.ImprintsOpen(m);
            float w = 260f, gap = 20f, x0 = 960f - (4f * w + 3f * gap) * 0.5f, y = 690f;
            var imp = G.Nav.Button(stage, imprintsOpen ? "혼의 각인" : "혼의 각인 (첫 환생 뒤)", x0, y, w, 70f, VUi.Quiet, () => { G.Click(); f.OpenImprints(m); }, imprintsOpen, Icon("ui:soul_stone"), 22f);
            if (FlowRules.CanBuyAnyImprint(m)) UiNav.Dot(imp.Rect);
            G.Nav.Button(stage, "도감", x0 + (w + gap), y, w, 70f, VUi.Quiet, () => { G.Click(); f.OpenCodex(CodexTab.Skills); }, true, Icon("ui:skill"), 24f);
            G.Nav.Button(stage, "기록", x0 + 2f * (w + gap), y, w, 70f, VUi.Quiet, () => { G.Click(); f.OpenCodex(CodexTab.Records); }, true, Icon("ui:trophy"), 24f);
            G.Nav.Button(stage, "설정", x0 + 3f * (w + gap), y, w, 70f, VUi.Quiet, () => { G.Click(); G.OpenSettings(); }, true, Icon("ui:gear"), 24f);

            // ---- 새로 열림 띠 ----
            bandRoot = null;
            if (bandLeft > 0f && band.Count > 0)
            {
                int n = Mathf.Min(band.Count, 6);
                var b = VUi.Panel(stage, new Color(0.25f, 0.2f, 0.05f, 0.9f), true, "Unlocks");
                bandRoot = b.rectTransform;
                VUi.Place(bandRoot, 960f - 520f, 790f, 1040f, 56f + 32f * n);
                var bt = VUi.Line(b.transform, "새로 열림", 26f, VUi.Gold, TextAlignmentOptions.Center);
                bt.fontStyle = FontStyles.Bold;
                VUi.Place(bt.rectTransform, 0f, 8f, 1040f, 36f);
                for (int i = 0; i < n; i++)
                {
                    var line = VUi.Line(b.transform, UnlockText.Describe(band[i]), 21f, Color.white, TextAlignmentOptions.Center);
                    VUi.Place(line.rectTransform, 0f, 46f + 32f * i, 1040f, 30f);
                }
                bandGroup = bandRoot.gameObject.AddComponent<CanvasGroup>();
                bandGroup.blocksRaycasts = false;
            }
            hintRoot = null;
            if (hintLeft > 0f && hint != null)
            {
                TextMeshProUGUI label;
                hintRoot = TutorialHints.Bubble(root, G.Icons, 790f, out label);
                label.text = hint;
                hintGroup = hintRoot.gameObject.AddComponent<CanvasGroup>();
                hintGroup.blocksRaycasts = false;
            }
            KeyHint(stage, "Esc·B 타이틀로");
        }

        protected override void OnUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            if (vessel != null) vessel.anchoredPosition = new Vector2(960f, -280f + Mathf.Sin(Time.unscaledTime * 1.5f) * 6f);
            if (bandRoot != null)
            {
                bandLeft -= dt;
                bandGroup.alpha = Mathf.Clamp01(bandLeft);
                if (bandLeft <= 0f) { bandRoot.gameObject.SetActive(false); bandRoot = null; }
            }
            if (hintRoot != null)
            {
                hintLeft -= dt;
                hintGroup.alpha = Mathf.Clamp01(hintLeft / 0.4f);
                if (hintLeft <= 0f) { hintRoot.gameObject.SetActive(false); hintRoot = null; }
            }
        }
    }
}
