namespace Vessel.View
{
    using UnityEngine;

    /// <summary>
    /// 임시 IMGUI 글꼴·상자 도우미(M2 카드·HUD). 기준 해상도 1920×1080에 맞춰 크기를 비율로 키움.
    /// 글꼴은 카탈로그의 한글 글꼴(Noto Sans CJK), 없으면 기본 글꼴. M5에서 원작 UI 도우미로 바뀜.
    /// </summary>
    public static class GuiKit
    {
        static Font font;
        static GUIStyle label, small, big, box, center;
        static Texture2D white;

        public static void Init(Font uiFont)
        {
            font = uiFont;
            label = small = big = box = center = null;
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

        public static GUIStyle Label { get { return label ?? (label = Make(22, TextAnchor.UpperLeft, true)); } }
        public static GUIStyle Small { get { return small ?? (small = Make(17, TextAnchor.UpperLeft, true)); } }
        public static GUIStyle Big { get { return big ?? (big = Make(30, TextAnchor.UpperCenter, true)); } }
        public static GUIStyle Center { get { return center ?? (center = Make(22, TextAnchor.MiddleCenter, true)); } }

        public static void Rect(Rect r, Color c)
        {
            Color old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, White);
            GUI.color = old;
        }

        public static void Bar(Rect r, float fill, Color back, Color front)
        {
            Rect(r, back);
            Rect(new Rect(r.x, r.y, r.width * Mathf.Clamp01(fill), r.height), front);
        }
    }
}
