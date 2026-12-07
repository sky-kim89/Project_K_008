using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SoulMercenaries
{
    // The one in-game loading popup (user 2026-12-04): a dim veil over everything, a small panel with a turning ring and
    // "불러오는 중" — no progress bar, so anything heavy can use it (the 도감's first opening, …). It is drawn before the work
    // starts, blocks taps while up, and lives on its own overlay canvas through scene changes (sorting 320: above the
    // popups and tooltips, under the achievement toast). Scene changes keep their own cover (SoulLoading).
    //   SoulLoadingPopup.Run(work, done)  — work: an IEnumerator (spread over frames with yield) or an Action (one go).
    //   SoulLoadingPopup.Show() / Hide()  — by hand; nested shows need as many hides.
    public sealed class SoulLoadingPopup : MonoBehaviour
    {
        const string DefaultText = "불러오는 중";
        const int Dots = 8;
        const float Turn = .9f; // seconds a round

        static SoulLoadingPopup instance;
        static int holds;

        GameObject root;
        TextMeshProUGUI label;
        readonly Image[] dots = new Image[Dots];

        public static bool Showing => holds > 0;

        public static void Show(string text = null)
        {
            var popup = Instance;
            holds++;
            popup.label.text = string.IsNullOrEmpty(text) ? DefaultText : text;
            popup.root.SetActive(true);
            popup.Spin();
        }

        public static void Hide()
        {
            holds = Mathf.Max(0, holds - 1);
            if (holds == 0 && instance != null) instance.root.SetActive(false);
        }

        // Heavy work spread over frames: the popup up and drawn first, then `work` (its yields let frames through),
        // then down and `done`. A failure in the work is logged and still takes the popup down.
        public static void Run(IEnumerator work, Action done = null, string text = null)
        {
            var popup = Instance;
            popup.StartCoroutine(popup.Wrap(work, done, text));
        }

        // Heavy work in one go: the popup is drawn first so the wait is never a frozen screen.
        public static void Run(Action work, Action done = null, string text = null)
        {
            IEnumerator Once() { work?.Invoke(); yield break; }
            Run(Once(), done, text);
        }

        IEnumerator Wrap(IEnumerator work, Action done, string text)
        {
            Show(text);
            yield return null;
            yield return new WaitForEndOfFrame(); // on screen before anything heavy
            while (work != null)
            {
                object step;
                try
                {
                    if (!work.MoveNext()) break;
                    step = work.Current;
                }
                catch (Exception e) { Debug.LogException(e); break; }
                yield return step;
            }
            Hide();
            try { done?.Invoke(); }
            catch (Exception e) { Debug.LogException(e); }
        }

        static SoulLoadingPopup Instance
        {
            get
            {
                if (instance != null) return instance;
                var canvas = SoulUi.OverlayCanvas("SoulLoadingPopup", 320);
                DontDestroyOnLoad(canvas.gameObject);
                instance = canvas.gameObject.AddComponent<SoulLoadingPopup>();
                instance.Build((RectTransform)canvas.transform);
                return instance;
            }
        }

        void Build(RectTransform canvas)
        {
            var veil = SoulUi.Panel("Veil", canvas, new Color(0, 0, 0, .55f));
            veil.raycastTarget = true; // taps stop here while it is up
            SoulUi.Stretch(veil.rectTransform);
            root = veil.gameObject;

            var panel = SoulUi.Framed("Panel", veil.transform, SoulUi.PanelBg, SoulUi.PanelBorder, 2);
            panel.anchorMin = panel.anchorMax = new Vector2(.5f, .5f);
            panel.sizeDelta = new Vector2(420, 120);

            var ring = SoulUi.Rect("Ring", panel);
            SoulUi.Place(ring, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(34, -30), new Vector2(94, 30));
            for (int i = 0; i < Dots; i++)
            {
                float angle = Mathf.PI * 2 * i / Dots;
                var dot = SoulUi.Panel("Dot", ring, SoulUi.Accent, true);
                dot.raycastTarget = false;
                var rect = dot.rectTransform;
                rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
                rect.sizeDelta = new Vector2(11, 11);
                rect.anchoredPosition = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * 24;
                dots[i] = dot;
            }

            label = SoulUi.Text(panel, DefaultText, 28, Color.white, TextAlignmentOptions.MidlineLeft);
            label.fontStyle = FontStyles.Bold;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.FitLine(label, 20);
            SoulUi.Place(label.rectTransform, Vector2.zero, Vector2.one, new Vector2(120, 0), new Vector2(-24, 0));
            root.SetActive(false);
        }

        void Update()
        {
            if (root != null && root.activeSelf) Spin();
        }

        // The bright dot goes round; the ones behind it fade.
        void Spin()
        {
            float head = Mathf.Repeat(Time.unscaledTime / Turn, 1f) * Dots;
            for (int i = 0; i < Dots; i++)
            {
                float behind = Mathf.Repeat(head - i, Dots);
                var color = dots[i].color;
                color.a = Mathf.Lerp(1f, .18f, behind / (Dots - 1));
                dots[i].color = color;
            }
        }
    }
}
