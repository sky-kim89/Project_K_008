using System.Collections.Generic;
using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SoulMercenaries
{
    // Tooltip (icon, title, what using it takes at the header's right end, icon rows, section headers). Lives on its own overlay canvas above popups (200)
    // so it works from the HUD and from PopupManager popups alike. Show() opens it on click; Attach() opens it
    // on mouse hover and on tap (mobile). Any later click or tap closes it.
    public sealed class SoulTooltip : MonoBehaviour
    {
        const float Width = 900, Padding = 22, HeaderHeight = 96, Gap = 12, CornerIcon = 34, LineIcon = 44, LineText = 28; // (28 → 32 on screen, SoulUi.ReadableSize)

        static SoulTooltip instance;
        RectTransform panel, rows, canvasRect, header;
        float cornerTaken;
        readonly List<(RectTransform row, TextMeshProUGUI text, float left)> entries = new List<(RectTransform, TextMeshProUGUI, float)>();
        readonly List<(int index, TextMeshProUGUI note)> notes = new List<(int, TextMeshProUGUI)>();
        Image icon, cornerIcon;
        TextMeshProUGUI title, price, times;
        int openedFrame, hideFrame = -1;

        public static bool IsOpen => instance != null && instance.panel.gameObject.activeSelf;

        // A hovered element that is rebuilt (a list refreshed under the mouse) leaves and a new one enters a frame
        // later: the hide waits two frames so the reopen replaces it instead of the tooltip blinking.
        public static void HideSoon()
        {
            if (instance != null && instance.panel.gameObject.activeSelf) instance.hideFrame = Time.frameCount;
        }

        public static void Show(RectTransform anchor, Sprite titleIcon, string titleText, IEnumerable<SoulLine> lines)
        {
            if (instance == null) Create();
            instance.Open(anchor, titleIcon, titleText, lines);
        }

        // Hover (and click, for touch) opens the tooltip; the content is built when it opens so it stays current.
        public static void Attach(Component target, Func<Sprite> icon, Func<string> title, Func<IEnumerable<SoulLine>> lines)
        {
            var graphic = target.GetComponent<Graphic>();
            if (graphic == null)
            {
                var hit = target.gameObject.AddComponent<Image>(); // plain rows need something to hover
                hit.color = Color.clear;
                graphic = hit;
            }
            graphic.raycastTarget = true;
            var hover = target.gameObject.AddComponent<SoulTooltipHover>();
            hover.Open = () => Show((RectTransform)target.transform, icon(), title(), lines());
        }

        public static void Attach(Component target, Sprite icon, string title, Func<IEnumerable<SoulLine>> lines)
            => Attach(target, () => icon, () => title, lines);

        public static void Hide()
        {
            if (instance != null) instance.panel.gameObject.SetActive(false);
        }

        static void Create()
        {
            var canvas = SoulUi.OverlayCanvas("SoulTooltipCanvas", 300);
            instance = canvas.gameObject.AddComponent<SoulTooltip>();
            instance.canvasRect = (RectTransform)canvas.transform;
            var frame = SoulUi.Framed("Tooltip", canvas.transform, new Color(.05f, .055f, .1f, 1f), SoulUi.Accent, 2); // opaque: in linear colour even 2% of the gold behind turns it brown
            var group = frame.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false; // Hover must reach the stat or icon behind the tooltip.
            group.interactable = false;
            frame.pivot = new Vector2(0, 1);
            frame.anchorMin = frame.anchorMax = new Vector2(0, 1);
            var header = instance.header = SoulUi.Row(frame, 64, 12);
            SoulUi.Place(header, new Vector2(0, 1), Vector2.one, new Vector2(Padding, -HeaderHeight + 8), new Vector2(-Padding, -Padding));
            instance.icon = SoulUi.Icon(header, null, 56);
            instance.title = SoulUi.Text(header, "", 32, Color.white);
            instance.title.fontStyle = FontStyles.Bold;
            SoulUi.FitLine(instance.title, 22);
            SoulUi.Layout(instance.title.gameObject, -1, -1, 1);
            // opposite the title: what using it takes, each line against the right edge
            instance.price = CornerLine(frame, 32, 0, Color.white);
            instance.times = CornerLine(frame, 32, 32, SoulUi.SubText);
            instance.cornerIcon = SoulUi.Icon(frame, null, CornerIcon);
            instance.rows = SoulUi.Rect("Rows", frame);
            SoulUi.Place(instance.rows, Vector2.zero, Vector2.one, new Vector2(Padding, Padding), new Vector2(-Padding, -HeaderHeight));
            instance.panel = frame;
            frame.gameObject.SetActive(false);
        }

        static TextMeshProUGUI CornerLine(Transform frame, float height, float down, Color color)
        {
            var line = SoulUi.Text(frame, "", 20, color, TextAlignmentOptions.MidlineRight);
            line.fontSize = 28;
            line.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Place(line.rectTransform, Vector2.one, Vector2.one, new Vector2(-Padding - 500, -Padding - down - height), new Vector2(-Padding, -Padding - down));
            return line;
        }

        void Open(RectTransform anchor, Sprite titleIcon, string titleText, IEnumerable<SoulLine> lines)
        {
            Canvas.ForceUpdateCanvases();
            icon.sprite = titleIcon;
            icon.enabled = titleIcon != null;
            title.text = titleText;
            SoulUi.Clear(rows);
            entries.Clear();
            price.text = times.text = "";
            foreach (var line in lines)
            {
                if (line.Times != null && times.text.Length == 0)
                {
                    price.text = line.Price;
                    times.text = line.Times;
                    cornerIcon.sprite = line.Icon;
                    continue;
                }
                var row = SoulUi.Rect("Line", rows);
                float left = line.Icon != null && !line.Header ? LineIcon + 10 : 0;
                if (left > 0)
                {
                    var image = line.Face ? SoulUi.Portrait(row, line.Icon, LineIcon, null, 2.4f, .34f) : SoulUi.Icon(row, line.Icon, LineIcon).rectTransform;
                    SoulUi.Place(image, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -LineIcon), new Vector2(LineIcon, 0));
                }
                var text = SoulUi.Text(row, line.Text, LineText, line.Header ? SoulUi.Accent : line.Icon == null ? SoulUi.SubText : Color.white, TextAlignmentOptions.TopLeft);
                if (line.Header) text.fontStyle = FontStyles.Bold;
                SoulUi.Place(text.rectTransform, Vector2.zero, Vector2.one, new Vector2(left, 0), Vector2.zero);
                if (!string.IsNullOrEmpty(line.Right))
                {
                    var note = SoulUi.Text(row, line.Right, LineText, Color.white, TextAlignmentOptions.TopRight);
                    note.fontStyle = FontStyles.Bold;
                    note.textWrappingMode = TextWrappingModes.NoWrap;
                    SoulUi.Stretch(note.rectTransform);
                    notes.Add((entries.Count, note));
                }
                entries.Add((row, text, left));
            }
            panel.gameObject.SetActive(true);
            // right-end notes are measured once the panel is active (TMP has no material before that)
            foreach (var (index, note) in notes)
            {
                float right = note.GetPreferredValues(SoulUi.Shown(note.text)).x + 16; // as shown: the translation, not the Korean
                var entry = entries[index];
                entry.text.rectTransform.offsetMax = new Vector2(-right, 0);
                entries[index] = (entry.row, entry.text, entry.left + right);
            }
            notes.Clear();
            Corner();
            Fit();
            Place(anchor);
            openedFrame = Time.frameCount;
            hideFrame = -1;
        }

        // The icon against the price, whatever its length; the title keeps what the corner leaves.
        void Corner()
        {
            // measured as shown (a translation runs longer than the Korean: "Animation 0.4 s · Recharge 18 s")
            float cost = price.text.Length > 0 ? price.GetPreferredValues(SoulUi.Shown(price.text)).x : 0;
            float time = times.text.Length > 0 ? times.GetPreferredValues(SoulUi.Shown(times.text)).x : 0;
            cornerIcon.enabled = cost > 0;
            SoulUi.Place(cornerIcon.rectTransform, Vector2.one, Vector2.one, new Vector2(-Padding - cost - 6 - CornerIcon, -Padding - CornerIcon), new Vector2(-Padding - cost - 6, -Padding));
            foreach (var line in new[] { price, times })
                line.rectTransform.offsetMin = new Vector2(-Padding - Mathf.Max(500, time + 8, cost + 8), line.rectTransform.offsetMin.y);
            float taken = Mathf.Max(cost > 0 ? cost + 6 + CornerIcon : 0, time);
            cornerTaken = taken > 0 ? taken + 12 : 0;
            header.offsetMax = new Vector2(-Padding - cornerTaken, header.offsetMax.y);
        }

        // Grow to the contents; long explanations use columns instead of hiding lines in a scroll view.
        void Fit()
        {
            float scale = canvasRect.GetComponent<Canvas>().scaleFactor;
            var available = Screen.safeArea.size / scale - Vector2.one * 32;
            int maxColumns = Mathf.Max(1, Mathf.FloorToInt(available.x / 380));
            // wide enough for the title beside the corner (cost · time) with room to spare
            float headerNeed = Padding * 2 + (icon.enabled ? 56 + 12 : 0) + title.GetPreferredValues(SoulUi.Shown(title.text)).x + 24 + cornerTaken;
            for (int columns = 1; columns <= maxColumns; columns++)
            {
                float width = Mathf.Min(Mathf.Max(Width * columns, headerNeed), available.x);
                float columnWidth = (width - Padding * 2 - Gap * (columns - 1)) / columns;
                float y = 0, height = 0;
                int column = 0;
                foreach (var entry in entries)
                {
                    // the translation decides the height (measured on the Korean, a longer French line was squeezed small)
                    float lineHeight = Mathf.Max(LineIcon, entry.text.GetPreferredValues(SoulUi.Shown(entry.text.text), columnWidth - entry.left, 0).y);
                    if (y > 0 && y + lineHeight > available.y - HeaderHeight - Padding)
                    {
                        column++;
                        y = 0;
                    }
                    float x = column * (columnWidth + Gap);
                    SoulUi.Place(entry.row, new Vector2(0, 1), new Vector2(0, 1),
                        new Vector2(x, -y - lineHeight), new Vector2(x + columnWidth, -y));
                    y += lineHeight + Gap;
                    height = Mathf.Max(height, y - Gap);
                }
                panel.sizeDelta = new Vector2(width, HeaderHeight + height + Padding);
                if (column < columns) return;
            }
        }

        // Right of the anchor when it fits, otherwise left; always inside the screen.
        void Place(RectTransform anchor)
        {
            var corners = new Vector3[4];
            anchor.GetWorldCorners(corners);
            Vector2 topRight, topLeft;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, RectTransformUtility.WorldToScreenPoint(null, corners[2]), null, out topRight);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, RectTransformUtility.WorldToScreenPoint(null, corners[1]), null, out topLeft);
            Vector2 size = panel.rect.size, canvas = canvasRect.rect.size;
            float scale = canvasRect.GetComponent<Canvas>().scaleFactor;
            var safe = Screen.safeArea;
            if (Application.isMobilePlatform)
            {
                panel.anchoredPosition = new Vector2(safe.x / scale + (safe.width / scale - size.x) / 2,
                    -(Screen.height - safe.yMax) / scale - 24);
                return;
            }
            // local points are relative to the canvas center; the panel anchors at its top-left corner
            float x = topRight.x + canvas.x / 2 + 8;
            if (x + size.x > canvas.x) x = topLeft.x + canvas.x / 2 - size.x - 8;
            float y = topRight.y - canvas.y / 2;
            x = Mathf.Clamp(x, safe.xMin / scale + 16, safe.xMax / scale - size.x - 16);
            y = Mathf.Clamp(y, -canvas.y + safe.yMin / scale + size.y + 16, -canvas.y + safe.yMax / scale - 16);
            panel.anchoredPosition = new Vector2(x, y);
        }

        void Update()
        {
            if (panel.gameObject.activeSelf && Input.GetMouseButtonDown(0) && Time.frameCount != openedFrame) Hide();
            if (hideFrame >= 0 && Time.frameCount > hideFrame + 1) { hideFrame = -1; Hide(); }
        }
    }

    sealed class SoulTooltipHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler, IPointerDownHandler, IPointerUpHandler
    {
        public Action Open;
        bool shown;
        PointerEventData held;
        float pressedAt;
        public void OnPointerEnter(PointerEventData eventData)
        {
            if (eventData.pointerId >= 0) return;
            shown = true;
            Open?.Invoke();
        }
        public void OnPointerExit(PointerEventData eventData)
        {
            held = null;
            if (eventData.pointerId < 0) Close();
        }
        public void OnPointerClick(PointerEventData eventData)
        {
            // Actions keep their normal tap; hold them to inspect before using them.
            if (eventData.pointerId >= 0 && GetComponent<Selectable>() != null) return;
            shown = true;
            Open?.Invoke();
        }
        public void OnPointerDown(PointerEventData eventData) { held = eventData; pressedAt = Time.unscaledTime; }
        public void OnPointerUp(PointerEventData eventData) => held = null;
        void Update()
        {
            if (held == null || held.pointerId < 0 || held.dragging || Time.unscaledTime - pressedAt < .5f) return;
            held.eligibleForClick = false;
            held = null;
            shown = true;
            Open?.Invoke();
        }
        void OnDisable() { held = null; Close(); }
        void Close()
        {
            if (shown && !Application.isMobilePlatform) SoulTooltip.HideSoon();
            shown = false;
        }
    }
}
