namespace Vessel.View
{
    using System;
    using System.Collections.Generic;
    using SoulMercenaries;
    using TMPro;
    using UnityEngine;
    using UnityEngine.EventSystems;
    using UnityEngine.UI;

    /// <summary>
    /// 마우스 받이(uGUI EventSystem). 원작 버튼은 Button + AudioManager 소리라 안 쓰고, 누름은 UiNav가 한 곳에서 처리.
    /// 원작 풀(SoulUiPool)이 조각을 돌려받을 때 이 컴포넌트를 떼어 냄(나중에 붙인 건 다 뗌).
    /// </summary>
    public sealed class UiHit : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        public Action Enter, Exit, Click;

        public void OnPointerEnter(PointerEventData e) { if (Enter != null) Enter(); }
        public void OnPointerExit(PointerEventData e) { if (Exit != null) Exit(); }
        public void OnPointerClick(PointerEventData e) { if (e.button == PointerEventData.InputButton.Left && Click != null) Click(); }

        /// <summary>그림(Image)에 붙여 마우스를 받게.</summary>
        public static UiHit On(Graphic target)
        {
            target.raycastTarget = true;
            var hit = target.gameObject.GetComponent<UiHit>();
            return hit != null ? hit : target.gameObject.AddComponent<UiHit>();
        }
    }

    /// <summary>
    /// 메뉴 화면의 포커스·누름 (기획서 12.9 "모든 화면에 기본 포커스 1개, 방향 이동 순서"·12.4 입력 맵) — M5 MenuNav(IMGUI)를 uGUI로.
    /// - 화면이 지을 때 Button(...)으로 칸을 등록, 등록 순서 = 번호(기본 포커스 번호).
    /// - Update에서 Poll(): 방향키·WASD·왼쪽 스틱 = **화면 위치 기준으로 가장 가까운 칸**으로 이동, Enter·Space·패드 A = 누름, Esc·패드 B = 뒤로.
    /// - 마우스: 움직여서 칸 위로 가면 포커스, 클릭하면 누름. 누름은 Run()에서 한 번에(클릭이 EventSystem 차례에 와도 같은 자리에서 처리).
    /// - 포커스한 칸 = 금빛 테두리 + 밝은 바탕 (원작 Button 강조색 대신).
    /// </summary>
    public sealed class UiNav
    {
        public sealed class Item
        {
            public RectTransform Rect;
            public Image Fill, Frame;
            public TextMeshProUGUI Label;
            public Color FillColor, FrameColor;
            public bool Enabled;
            public Action Press;
            public bool Selected;     // 탭·고른 칸처럼 늘 밝게
        }

        readonly List<Item> items = new List<Item>();
        int focus, pending = -1, shownFocus = -2;
        bool axisHeld;
        Vector3 lastMouse;
        bool mouseMoved;

        public bool BackPressed { get; private set; }
        public int Count { get { return items.Count; } }

        public int Focus
        {
            get { return focus; }
            set { focus = value; }
        }

        /// <summary>화면에 들어올 때: 기본 포커스로.</summary>
        public void Reset(int defaultFocus = 0)
        {
            focus = defaultFocus;
            pending = -1;
            shownFocus = -2;
        }

        /// <summary>화면을 다시 지을 때(칸 목록만 비움, 포커스 번호는 유지).</summary>
        public void Clear()
        {
            items.Clear();
            pending = -1;
            shownFocus = -2;
        }

        public bool IsFocused(int i) { return focus == i; }

        /// <summary>
        /// 버튼 하나(원작 SoulUi.Button 모양: 둥근 색 판 + 가운데 글자, 포커스면 금빛 테두리). 막힌 버튼은 흐리게, 눌러도 안 됨.
        /// 돌려주는 번호 = 등록 순서.
        /// </summary>
        public Item Button(Transform parent, string label, float x, float y, float w, float h, Color color, Action press, bool enabled = true, Sprite icon = null, float size = 26f)
        {
            var frame = VUi.Panel(parent, new Color(0f, 0f, 0f, 0f), true, "Button");
            VUi.Place(frame.rectTransform, x, y, w, h);
            var fill = VUi.Panel(frame.transform, color, true, "Fill");
            VUi.Stretch(fill.rectTransform, 3f);
            float left = 0f;
            if (icon != null)
            {
                var ic = VUi.Icon(frame.transform, icon);
                float s = Mathf.Min(h - 18f, 44f);
                VUi.Place(ic.rectTransform, 16f, (h - s) * 0.5f, s, s);
                left = s + 10f;
            }
            var text = VUi.Line(frame.transform, label, size, Color.white, TextAlignmentOptions.Center);
            VUi.Place(text.rectTransform, 10f + left, 0f, w - 20f - left, h);
            return Register(frame, fill, text, color, press, enabled);
        }

        /// <summary>직접 그린 칸(격자 칸·카드)을 포커스·누름 대상으로. frame은 테두리로 칠할 판(없으면 null).</summary>
        public Item Register(Image frame, Image fill, TextMeshProUGUI label, Color fillColor, Action press, bool enabled = true, Color? frameColor = null)
        {
            var item = new Item { Rect = frame.rectTransform, Fill = fill, Frame = frame, Label = label, FillColor = fillColor, FrameColor = frameColor ?? new Color(0f, 0f, 0f, 0f), Press = press, Enabled = enabled };
            int index = items.Count;
            items.Add(item);
            var hit = UiHit.On(frame);
            hit.Enter = () => Hover(index);
            hit.Click = () => Click(index);
            Paint(item, false);
            shownFocus = -2;
            return item;
        }

        void Hover(int i)
        {
            if (mouseMoved && i < items.Count) focus = i;
        }

        void Click(int i)
        {
            if (i >= items.Count) return;
            focus = i;
            pending = i;
        }

        /// <summary>Update 처음에 매 프레임: 키·패드.</summary>
        public void Poll()
        {
            BackPressed = Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.JoystickButton1);
            Vector3 mouse = Input.mousePosition;
            mouseMoved = (mouse - lastMouse).sqrMagnitude > 1f;
            lastMouse = mouse;
            if (items.Count == 0) return;
            if (focus >= items.Count) focus = items.Count - 1;
            if (focus < 0) focus = 0;

            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.JoystickButton0))
                pending = focus;

            int dx = 0, dy = 0;
            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) dx = -1;
            if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) dx = 1;
            if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) dy = 1;
            if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) dy = -1;
            if (dx == 0 && dy == 0)
            {
                float h = Input.GetAxisRaw("Horizontal"), v = Input.GetAxisRaw("Vertical");
                bool tilted = Mathf.Abs(h) > 0.6f || Mathf.Abs(v) > 0.6f;
                if (!tilted) axisHeld = false;
                else if (!axisHeld && !AnyArrowKey())
                {
                    axisHeld = true;
                    if (Mathf.Abs(h) >= Mathf.Abs(v)) dx = h > 0 ? 1 : -1;
                    else dy = v > 0 ? 1 : -1;
                }
            }
            else axisHeld = true;
            if (dx != 0 || dy != 0) Move(dx, dy);
        }

        static bool AnyArrowKey()
        {
            return Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.DownArrow)
                || Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.D);
        }

        /// <summary>그 방향(화면 기준, 위 = +y)으로 가장 가까운 칸. 없으면 목록 순서로 한 칸(끝에서 돌아감).</summary>
        void Move(int dx, int dy)
        {
            if (items.Count == 0) return;
            Vector2 dir = new Vector2(dx, dy);
            Vector2 from = Center(items[Mathf.Clamp(focus, 0, items.Count - 1)].Rect);
            int best = -1;
            float bestScore = float.MaxValue;
            for (int i = 0; i < items.Count; i++)
            {
                if (i == focus || items[i].Rect == null || !items[i].Rect.gameObject.activeInHierarchy) continue;
                Vector2 d = Center(items[i].Rect) - from;
                float along = Vector2.Dot(d, dir);
                if (along <= 4f) continue;
                float side = Mathf.Abs(dir.x != 0 ? d.y : d.x);
                float score = along + side * 2.5f;
                if (score < bestScore) { bestScore = score; best = i; }
            }
            if (best < 0)
            {
                int step = dx + (dy < 0 ? 1 : dy > 0 ? -1 : 0);
                best = ((focus + step) % items.Count + items.Count) % items.Count;
            }
            focus = best;
        }

        static Vector2 Center(RectTransform rt)
        {
            if (rt == null) return Vector2.zero;
            Vector3 p = rt.TransformPoint(rt.rect.center);
            return new Vector2(p.x, p.y);
        }

        /// <summary>Poll 뒤에: 누름 실행 + 포커스 그림. 누름은 한 프레임에 하나.</summary>
        public void Run()
        {
            if (focus != shownFocus)
            {
                for (int i = 0; i < items.Count; i++) Paint(items[i], i == focus);
                shownFocus = focus;
            }
            if (pending < 0) return;
            int p = pending;
            pending = -1;
            if (p >= items.Count) return;
            Item item = items[p];
            if (!item.Enabled || item.Press == null) return;
            item.Press();
        }

        /// <summary>그 칸을 늘 밝게(탭·고른 칸).</summary>
        public void Select(Item item, bool on)
        {
            item.Selected = on;
            shownFocus = -2;
        }

        /// <summary>원작 Framed 판(테두리 Image + 안쪽 "Fill")을 칸으로 등록 — 평소엔 원래 테두리 색, 포커스면 금빛.</summary>
        public Item RegisterFramed(RectTransform framed, TextMeshProUGUI label, Color fill, Color border, Action press, bool enabled = true)
        {
            var frame = framed.GetComponent<Image>();
            Image inner = null;
            var t = framed.Find("Fill");
            if (t != null) inner = t.GetComponent<Image>();
            return Register(frame, inner, label, fill, press, enabled, border);
        }

        static void Paint(Item item, bool focused)
        {
            if (item.Frame != null) item.Frame.color = focused ? (item.Enabled ? VUi.Gold : new Color(1f, 1f, 1f, 0.35f)) : item.Selected ? new Color(VUi.Gold.r, VUi.Gold.g, VUi.Gold.b, 0.6f) : item.FrameColor;
            if (item.Fill != null)
            {
                Color c = item.FillColor;
                if (!item.Enabled) c = new Color(c.r * 0.5f, c.g * 0.5f, c.b * 0.55f, c.a * 0.7f);
                else if (focused) c = Color.Lerp(c, Color.white, 0.14f);
                item.Fill.color = c;
            }
            if (item.Label != null) item.Label.alpha = item.Enabled ? 1f : 0.45f;
        }

        /// <summary>점 하나(새 항목·살 수 있음) — 원작 SoulKit.NoticeDot 자리(칸 오른쪽 위).</summary>
        public static void Dot(RectTransform anchor)
        {
            var dot = VUi.Panel(anchor, VUi.Gold, true, "Dot");
            SoulUi.Round(dot, 0.5f);
            var rt = dot.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(-12f, -12f);
            rt.sizeDelta = new Vector2(16f, 16f);
        }
    }
}
