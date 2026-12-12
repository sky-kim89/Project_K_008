namespace Vessel.View
{
    using System;
    using SoulMercenaries;
    using TMPro;
    using UnityEngine;
    using UnityEngine.UI;
    using Vessel.Core.Meta;

    /// <summary>
    /// S01 부팅 · S02 타이틀 (기획서 12.3) — M7b: **원작 타이틀 그대로**(원작 SoulTitleView.BuildFront 방식):
    /// 배경 Resources/SoulTitleBackground(화면을 덮게) + 원작 로고 Resources/Title/soul_vessel_ko("소울 베슬" 로고 그림) +
    /// 원작 배경 움직임 SoulTitleAmbience(포털 흐름·화로 불꽃·떠도는 혼·먼지). 원작 SoulTitleLogo 컴포넌트는 LocalizationManager 싱글턴을 불러
    /// 안 붙이고 같은 그림을 직접 넣음. 로고 아래 부제 "한 명의 그릇".
    /// 메뉴는 원작처럼 가운데 판(PanelBg + 테두리) 안 버튼: 시작(저장 없음)/이어하기 · 설정 · 종료. 저장이 깨졌으면 "백업으로 복구 / 새로 시작".
    /// 부팅(S01)은 같은 배경 + 로고만 0.8초(아무 키나 누르면 건너뜀).
    /// </summary>
    public sealed class TitleScreen : MenuScreen
    {
        public bool Boot;
        Image logo;
        float shownAt;

        protected override void OnEnter() { shownAt = Time.unscaledTime; G.Nav.Reset(0); }

        protected override void Build(RectTransform root)
        {
            Image backdrop = Backdrop(root, 0f);
            var area = VUi.Rect(root, "Front");
            VUi.Stretch(area);
            logo = VUi.Panel(area, Color.white, false, "TitleLogo");
            Sprite art = null;
            try { art = Resources.Load<Sprite>("Title/soul_vessel_ko"); } catch (Exception) { art = null; }
            logo.sprite = art;
            logo.preserveAspect = true;
            SoulUi.Place(logo.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(-450, 140), new Vector2(450, 500)); // 원작 BuildFront 자리
            if (art == null)
            {
                logo.enabled = false;
                var name = VUi.Line(area, "소울 베슬", 96f, new Color(0.85f, 0.92f, 1f), TextAlignmentOptions.Center);
                name.fontStyle = FontStyles.Bold;
                SoulUi.Place(name.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(-450, 260), new Vector2(450, 400));
            }
            if (backdrop != null)
            {
                try { SoulTitleAmbience.Build(backdrop.rectTransform, logo.rectTransform); }   // 원작 배경 움직임
                catch (Exception e) { Debug.LogWarning("[Vessel] 원작 타이틀 움직임 실패(정지 그림으로): " + e.Message); }
            }
            var sub = VUi.Line(area, "한 명의 그릇", 34f, new Color(0.82f, 0.88f, 1f), TextAlignmentOptions.Center);
            SoulUi.Place(sub.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(-300, 104), new Vector2(300, 150));

            if (Boot) return;
            Flow f = G.Flow;
            MetaState m = G.Meta;

            var stage = VUi.Stage(root);
            if (f.ProblemOpen)
            {
                bool backup = f.LoadOutcome == SaveLoadOutcome.MainBrokenBackupOk;
                var box = VUi.Framed(stage, VUi.PanelBg, new Color(1f, 0.6f, 0.3f), 2f, "Problem");
                VUi.Place(box, 960f - 380f, 470f, 760f, backup ? 340f : 250f);
                VUi.Paragraph(box, backup ? "저장을 읽지 못했어.\n바로 전 저장(백업)은 읽을 수 있어." : "저장과 백업을 둘 다 읽지 못했어.\n깨진 파일은 vessel_save.json.broken으로 남겨 둠.", 30f, 24f, 700f, 24f, Color.white);
                float by = 130f;
                if (backup)
                {
                    G.Nav.Button(box, "백업으로 복구", 30f, by, 700f, 80f, VUi.Confirm, () => { G.Click(); if (f.ResolveProblem(true)) G.ReplaceMetaWithNew(); MarkDirty(); });
                    by += 96f;
                }
                G.Nav.Button(box, "새로 시작", 30f, by, 700f, 80f, backup ? VUi.Quiet : VUi.Blue, () => { G.Click(); if (f.ResolveProblem(false)) G.ReplaceMetaWithNew(); MarkDirty(); });
                return;
            }

            // 원작 메뉴 판: 가운데, 로고 아래
            bool progress = f.HasProgress(m);
            float h = progress ? 420f : 330f;
            var frame = VUi.Framed(stage, VUi.PanelBg, VUi.Border, 2f, "MenuPanel");
            VUi.Place(frame, 960f - 280f, 470f, 560f, h);
            float y = 24f;
            if (progress)
            {
                var info = VUi.Line(frame, "혼불 " + m.Embers + "  ·  환생 " + m.Reincarnations + "  ·  윤회 " + m.RebirthStage + "단계", 22f, VUi.Sub, TextAlignmentOptions.Center);
                VUi.Place(info.rectTransform, 24f, y, 512f, 38f);
                y += 50f;
            }
            G.Nav.Button(frame, progress ? "이어하기" : "시작", 24f, y, 512f, 80f, progress ? VUi.Confirm : VUi.Blue, () => { G.Click(); f.TitleStart(m); });
            y += 92f;
            G.Nav.Button(frame, "설정", 24f, y, 250f, 80f, VUi.Quiet, () => { G.Click(); G.OpenSettings(); }, true, Icon("ui:gear"));
            G.Nav.Button(frame, "종료", 286f, y, 250f, 80f, VUi.Quiet, () => { G.Click(true); G.Quit(); }, true, Icon("ui:exit"));
            KeyHint(stage, "↑↓←→·스틱 이동 · Enter·A 고름 · Esc·B 뒤로");
        }

        protected override void OnUpdate()
        {
            if (Boot && logo != null) logo.color = new Color(1f, 1f, 1f, Mathf.Clamp01((Time.unscaledTime - shownAt) * 2f));
        }
    }
}
