namespace Vessel.View
{
    using SoulMercenaries;
    using TMPro;
    using UnityEngine;
    using UnityEngine.UI;

    /// <summary>
    /// 메뉴 화면 공통 (M7b, 원작 팝업이 하는 방식 그대로): 화면에 들어올 때 지음(Build), 무엇이 바뀌면 다시 지음(MarkDirty → 다음 프레임 Rebuild,
    /// 원작 SoulUi.Clear 후 다시 짓기 — 조각은 원작 풀에서 재사용). 버튼은 VesselGame.Nav(UiNav)에 등록, 누름은 Nav.Run이 한 곳에서.
    /// 좌표는 1920×1080 무대(VUi.Stage) 기준 — M5 IMGUI 배치를 그대로 옮김.
    /// </summary>
    public abstract class MenuScreen
    {
        protected VesselGame G;
        protected RectTransform Root;
        bool dirty;

        public bool Visible { get { return Root != null && Root.gameObject.activeSelf; } }

        /// <summary>화면에 들어올 때(VesselGame.EnterScreen).</summary>
        public void Show(VesselGame g, RectTransform layer)
        {
            G = g;
            if (Root == null)
            {
                Root = VUi.Rect(layer, GetType().Name);
                VUi.Stretch(Root);
            }
            else if (Root.parent != layer) Root.SetParent(layer, false);
            Root.gameObject.SetActive(true);
            OnEnter();
            Rebuild();
        }

        public void Hide()
        {
            if (Root == null || !Root.gameObject.activeSelf) return;
            SoulUi.Clear(Root);
            Root.gameObject.SetActive(false);
            OnHide();
        }

        public void MarkDirty() { dirty = true; }

        /// <summary>매 프레임(보이는 동안).</summary>
        public void Tick()
        {
            if (!Visible) return;
            if (dirty) { dirty = false; Rebuild(); }
            OnUpdate();
        }

        protected void Rebuild()
        {
            G.Nav.Clear();
            SoulUi.Clear(Root);
            Build(Root);
        }

        protected virtual void OnEnter() { }
        protected virtual void OnHide() { }
        protected virtual void OnUpdate() { }
        protected abstract void Build(RectTransform root);

        // ------------------------------------------------------------------ 공통 조각

        /// <summary>
        /// 원작 타이틀 배경(Resources/SoulTitleBackground, 원작 SoulTitleView.BuildFront와 같은 방식: 화면을 덮게 비율 유지) + 어두운 막(dim).
        /// 메뉴 화면 전부 같은 배경 위 — 원작 판(PanelBg)이 그 위에 뜸.
        /// </summary>
        public static Image Backdrop(RectTransform root, float dim)
        {
            var back = VUi.Panel(root, new Color(0.035f, 0.04f, 0.07f, 1f), false, "Base");
            VUi.Stretch(back.rectTransform);
            Sprite art = null;
            try { art = Resources.Load<Sprite>("SoulTitleBackground"); } catch (System.Exception) { art = null; }
            Image picture = null;
            if (art != null)
            {
                picture = VUi.Panel(root, Color.white, false, "Backdrop");
                picture.sprite = art;
                VUi.Stretch(picture.rectTransform);
                var fit = picture.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fit.aspectRatio = art.rect.width / art.rect.height;
            }
            if (dim > 0f) VUi.Dim(root, dim).raycastTarget = false;
            return picture;
        }

        /// <summary>화면 제목(원작 레벨업 제목 모양: 금색 굵게 + 양옆 선) + 오른쪽 위 혼불 칩.</summary>
        protected void Title(RectTransform stage, string text, bool embers = true)
        {
            VUi.Heading(stage, text, 960f, 56f);
            if (embers) EmberChip(stage, 1880f - 260f, 30f);
        }

        protected void EmberChip(RectTransform stage, float x, float y)
        {
            var chip = VUi.Framed(stage, VUi.PanelBg, VUi.Border, 2f, "Embers");
            VUi.Place(chip, x, y, 260f, 52f);
            var ic = VUi.Icon(chip, G.Icons != null ? G.Icons.Icon("ui:soul") : null);
            VUi.Place(ic.rectTransform, 8f, 6f, 40f, 40f);
            var t = VUi.Line(chip, "혼불 " + G.Meta.Embers, 24f, VUi.Ember, TextAlignmentOptions.MidlineRight);
            VUi.Place(t.rectTransform, 50f, 0f, 196f, 52f);
        }

        /// <summary>왼쪽 아래 조작 안내 한 줄.</summary>
        protected static void KeyHint(RectTransform stage, string text)
        {
            var t = VUi.Line(stage, text, 18f, new Color(1f, 1f, 1f, 0.45f), TextAlignmentOptions.MidlineLeft);
            VUi.Place(t.rectTransform, 24f, 1080f - 40f, 1200f, 28f);
        }

        /// <summary>원작 판(PanelBg + 테두리).</summary>
        protected static RectTransform Pane(RectTransform parent, float x, float y, float w, float h, string name = "Pane")
        {
            var p = VUi.Framed(parent, VUi.PanelBg, VUi.Border, 2f, name);
            VUi.Place(p, x, y, w, h);
            return p;
        }

        /// <summary>판 안 소제목(원작 SectionLbl 색).</summary>
        protected static void Section(RectTransform parent, string text, float x, float y, float w = 600f)
        {
            var t = VUi.Line(parent, text, 20f, VUi.Section, TextAlignmentOptions.MidlineLeft);
            VUi.Place(t.rectTransform, x, y, w, 28f);
        }

        protected Sprite Icon(string key) { return G.Icons != null ? G.Icons.Icon(key) : null; }
    }
}
