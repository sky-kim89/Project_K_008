namespace Vessel.View
{
    using UnityEngine;

    /// <summary>
    /// 메뉴 화면의 키보드·패드 이동 (기획서 12.9 "모든 화면에 기본 포커스 1개, 방향 이동 순서 지정", 12.4 입력 맵).
    /// - Update에서 Poll(): 방향키·WASD·왼쪽 스틱 = 이동, Enter·Space·패드 A = 고름, Esc·패드 B = 뒤로.
    /// - OnGUI에서 화면이 Begin() 뒤 Item(rect, …)을 그리는 순서대로 부르면 그 순서가 포커스 순서.
    ///   Columns를 주면 위아래는 한 줄(Columns칸)씩 움직임(직업 격자).
    /// - 고름(Enter)은 그 프레임 첫 OnGUI(Layout)에서 한 번만 처리 — IMGUI는 한 프레임에 OnGUI를 여러 번 부르므로.
    /// - 마우스: 버튼 위로 움직이면 포커스, 클릭하면 바로 고름.
    /// </summary>
    public sealed class MenuNav
    {
        int focus, index, count;
        int moveX, moveY;
        bool submitPending, armed, axisHeld;
        Vector3 lastMouse;
        bool mouseMoved;

        public int Columns = 1;
        public bool BackPressed { get; private set; }
        public int Focus { get { return focus; } set { focus = value; } }

        /// <summary>화면이 바뀔 때: 기본 포커스로.</summary>
        public void Reset(int defaultFocus = 0)
        {
            focus = defaultFocus;
            Columns = 1;
            submitPending = armed = false;
            moveX = moveY = 0;
        }

        /// <summary>Update에서 매 프레임.</summary>
        public void Poll()
        {
            BackPressed = Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.JoystickButton1);
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.JoystickButton0))
                submitPending = true;

            int dx = 0, dy = 0;
            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) dx = -1;
            if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) dx = 1;
            if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) dy = -1;
            if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) dy = 1;
            // 패드 스틱: 한 번 기울일 때 한 칸 (키보드 키는 위에서 이미 받음 — 축은 키보드도 같이 읽으므로 키가 안 눌렸을 때만)
            if (dx == 0 && dy == 0)
            {
                float h = Input.GetAxisRaw("Horizontal"), v = Input.GetAxisRaw("Vertical");
                bool tilted = Mathf.Abs(h) > 0.6f || Mathf.Abs(v) > 0.6f;
                if (!tilted) axisHeld = false;
                else if (!axisHeld && !AnyArrowKey())
                {
                    axisHeld = true;
                    if (Mathf.Abs(h) >= Mathf.Abs(v)) dx = h > 0 ? 1 : -1;
                    else dy = v > 0 ? -1 : 1; // 스틱 위 = 목록 위
                }
            }
            else axisHeld = true;
            moveX += dx;
            moveY += dy;

            Vector3 mouse = Input.mousePosition;
            mouseMoved = (mouse - lastMouse).sqrMagnitude > 1f;
            lastMouse = mouse;
        }

        static bool AnyArrowKey()
        {
            return Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.DownArrow)
                || Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.D);
        }

        /// <summary>OnGUI 처음에. 그 프레임의 Layout에서 이동·고름을 적용.</summary>
        public void Begin()
        {
            if (Event.current.type == EventType.Layout)
            {
                if (index > 0) count = index;
                if (count > 0)
                {
                    int cols = Mathf.Max(1, Columns);
                    int f = focus + moveX + moveY * cols;
                    if (moveY != 0 && cols > 1) f = Mathf.Clamp(f, 0, count - 1);
                    focus = ((f % count) + count) % count;
                }
                moveX = moveY = 0;
                armed = submitPending;
                submitPending = false;
            }
            index = 0;
        }

        /// <summary>버튼 하나. 눌렸으면(클릭 또는 포커스 + 고름) true. enabled=false면 그려지기만 하고 안 눌림.</summary>
        public bool Item(Rect r, string text, bool enabled = true, bool primary = false)
        {
            int i = index++;
            bool focused = i == focus;
            if (Event.current.type == EventType.Repaint)
            {
                if (mouseMoved && r.Contains(Event.current.mousePosition)) focus = i;
                GuiKit.DrawButton(r, text, focused, enabled, primary);
            }
            bool clicked = GUI.Button(r, GUIContent.none, GUIStyle.none);
            if (clicked) focus = i;
            if (!enabled) return false;
            if (clicked) return true;
            if (focused && armed) { armed = false; return true; }
            return false;
        }

        /// <summary>그리기는 화면이 직접 하고 포커스·고름만 받는 칸(격자 칸 등). 포커스면 focused=true.</summary>
        public bool Slot(Rect r, out bool focused, bool enabled = true)
        {
            int i = index++;
            focused = i == focus;
            if (Event.current.type == EventType.Repaint && mouseMoved && r.Contains(Event.current.mousePosition)) focus = i;
            bool clicked = GUI.Button(r, GUIContent.none, GUIStyle.none);
            if (clicked) focus = i;
            if (!enabled) return false;
            if (clicked) return true;
            if (focused && armed) { armed = false; return true; }
            return false;
        }

        /// <summary>지금 포커스가 몇 번째인지(화면이 오른쪽 설명 칸을 바꿀 때).</summary>
        public bool IsFocused(int i) { return focus == i; }
    }
}
