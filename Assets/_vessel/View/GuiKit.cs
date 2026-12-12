namespace Vessel.View
{
    using UnityEngine;

    /// <summary>
    /// IMGUI 글꼴·상자·버튼 도우미 (M2부터 쓰는 방식 그대로 — 화면 전체를 코드로 그림, 프리팹·장면 UI 없음).
    /// 기준 해상도 1920×1080에 맞춰 크기를 비율로 키움. 글꼴은 카탈로그의 한글 글꼴(Noto Sans CJK), 없으면 기본 글꼴.
    /// UI는 가장자리 기준(기획서 12.9): 화면 높이 비율로만 키우고, 넓은 화면은 좌우 여백이 늘어남.
    /// </summary>
    public static class GuiKit
    {
        static Font font;
        static GUIStyle label, small, big, center, title, button, tiny;
        static Texture2D white;
        static int styledHeight;

        public static readonly Color Panel = new Color(0.1f, 0.09f, 0.14f, 0.96f);
        public static readonly Color PanelLight = new Color(0.18f, 0.16f, 0.25f, 0.97f);
        public static readonly Color Gold = new Color(1f, 0.85f, 0.4f);
        public static readonly Color Ember = new Color(0.55f, 0.85f, 1f);       // 혼불(푸른 불)
        public static readonly Color Faded = new Color(1f, 1f, 1f, 0.45f);
        public static readonly Color Good = new Color(0.45f, 1f, 0.55f);

        public static void Init(Font uiFont)
        {
            font = uiFont;
            ResetStyles();
        }

        public static float Scale { get { return Mathf.Max(0.5f, Screen.height / 1080f); } }

        public static Texture2D White
        {
            get
            {
                if (white == null)
                {
                    white = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                    white.SetPixel(0, 0, Color.white);
                    white.Apply();
                }
                return white;
            }
        }

        static GUIStyle Make(int size, TextAnchor anchor, bool wrap)
        {
            var st = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(size * Scale), alignment = anchor, wordWrap = wrap, richText = true };
            if (font != null) st.font = font;
            st.normal.textColor = Color.white;
            return st;
        }

        /// <summary>창 크기가 바뀌면 글자 크기를 다시 계산(매 OnGUI 처음에 부름).</summary>
        public static void CheckResize()
        {
            if (styledHeight == Screen.height) return;
            styledHeight = Screen.height;
            ResetStyles();
        }

        public static GUIStyle Label { get { return label ?? (label = Make(22, TextAnchor.UpperLeft, true)); } }
        public static GUIStyle Small { get { return small ?? (small = Make(17, TextAnchor.UpperLeft, true)); } }
        public static GUIStyle Tiny { get { return tiny ?? (tiny = Make(14, TextAnchor.UpperLeft, true)); } }
        public static GUIStyle Big { get { return big ?? (big = Make(30, TextAnchor.UpperCenter, true)); } }
        public static GUIStyle Center { get { return center ?? (center = Make(22, TextAnchor.MiddleCenter, true)); } }
        public static GUIStyle Title { get { return title ?? (title = Make(64, TextAnchor.MiddleCenter, false)); } }
        public static GUIStyle ButtonText { get { return button ?? (button = Make(24, TextAnchor.MiddleCenter, true)); } }

        public static void ResetStyles() { label = small = big = center = title = button = tiny = null; }

        public static void Rect(Rect r, Color c)
        {
            Color old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, White);
            GUI.color = old;
        }

        public static void Frame(Rect r, Color c, float t)
        {
            Rect(new Rect(r.x, r.y, r.width, t), c);
            Rect(new Rect(r.x, r.yMax - t, r.width, t), c);
            Rect(new Rect(r.x, r.y, t, r.height), c);
            Rect(new Rect(r.xMax - t, r.y, t, r.height), c);
        }

        public static void Bar(Rect r, float fill, Color back, Color front)
        {
            Rect(r, back);
            Rect(new Rect(r.x, r.y, r.width * Mathf.Clamp01(fill), r.height), front);
        }

        /// <summary>글자에 그림자(밝은 배경 위에서도 읽히게).</summary>
        public static void Shadowed(Rect r, string text, GUIStyle style)
        {
            Color old = style.normal.textColor;
            style.normal.textColor = new Color(0f, 0f, 0f, 0.8f * old.a);
            GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), text, style);
            style.normal.textColor = old;
            GUI.Label(r, text, style);
        }

        /// <summary>화면 가운데 기준 사각형(1080 기준 크기·위치를 비율로).</summary>
        public static Rect Centered(float w, float h, float yFromTop)
        {
            float sc = Scale;
            return new Rect((Screen.width - w * sc) * 0.5f, yFromTop * sc, w * sc, h * sc);
        }

        /// <summary>화면 전체를 덮는 어두운 막.</summary>
        public static void Dim(float alpha)
        {
            Rect(new Rect(0, 0, Screen.width, Screen.height), new Color(0.02f, 0.02f, 0.05f, alpha));
        }

        /// <summary>
        /// 버튼 그리기(누름 판정은 MenuNav가 함): 바탕 + 포커스 테두리(금색) + 가운데 글자. 막힌 버튼은 흐리게.
        /// </summary>
        public static void DrawButton(Rect r, string text, bool focused, bool enabled, bool primary = false)
        {
            Color bg = !enabled ? new Color(0.12f, 0.12f, 0.14f, 0.85f) : primary ? new Color(0.28f, 0.22f, 0.42f, 0.97f) : PanelLight;
            if (focused && enabled) bg = Color.Lerp(bg, new Color(0.45f, 0.38f, 0.6f, 1f), 0.5f);
            Rect(r, bg);
            if (focused) Frame(r, enabled ? Gold : Faded, Mathf.Max(2f, 3f * Scale));
            Color old = ButtonText.normal.textColor;
            ButtonText.normal.textColor = enabled ? Color.white : new Color(1f, 1f, 1f, 0.35f);
            GUI.Label(r, text, ButtonText);
            ButtonText.normal.textColor = old;
        }

        /// <summary>점 하나(새 항목·살 수 있음 표시) — 사각형 오른쪽 위.</summary>
        public static void Dot(Rect anchor)
        {
            float d = 14f * Scale;
            Rect(new Rect(anchor.xMax - d * 1.3f, anchor.y + d * 0.3f, d, d), new Color(1f, 0.75f, 0.2f));
        }
    }
}
