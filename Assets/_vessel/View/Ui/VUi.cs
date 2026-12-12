namespace Vessel.View
{
    using System.Text;
    using SoulMercenaries;
    using TMPro;
    using UnityEngine;
    using UnityEngine.UI;

    /// <summary>
    /// M7b UI 도우미 — 원작 방식 그대로: **코드로 조립하는 uGUI + TMP** (원작 SoulUi·SoulUiPool을 그대로 부름).
    /// 원작 UI(2026-11-14 "the look"): 흑연색 판 몇 단계 · 얇은 테두리 · 둥근 모서리 하나(SoulUi.RoundedSprite, 코드로 칠함) ·
    /// 색은 뜻에만(파랑 = 누를 것, 금 = 레벨·눈여겨볼 것, 초록 = 좋아짐, 빨강 = 나쁨, 보라 = 영혼). 그 색표를 그대로 씀.
    /// 조각(Rect·Image·Text)은 원작 풀(SoulUiPool)에서 꺼내고 화면을 지울 때 돌려줌 — 다시 그릴 때 GameObject를 새로 안 만듦.
    /// 원작 SoulUi 중 싱글턴을 건드리는 것(Button·Clickable의 AudioManager, PillWidth의 LocalizationManager)은 안 씀 —
    /// 버튼은 UiNav/UiHit(우리 소리·포커스)로.
    /// 좌표: 부모 왼쪽 위 기준 (x, y, w, h), 1920×1080 기준 픽셀(캔버스가 CanvasScaler로 키움 — 원작 SoulUi.OverlayCanvas 그대로).
    /// </summary>
    public static class VUi
    {
        // ---- 원작 색 (SoulUi) ----
        public static readonly Color PanelBg = SoulUi.PanelBg, Border = SoulUi.PanelBorder, Header = SoulUi.HeaderBg, Slot = SoulUi.SlotBg,
            SlotHover = SoulUi.SlotHover, Inset = SoulUi.Inset, Selected = SoulUi.SelectedBg, Sub = SoulUi.SubText, Section = SoulUi.SectionLbl,
            Blue = SoulUi.TabActive, Quiet = SoulUi.TabInactive, Confirm = SoulUi.Confirm, Gold = SoulUi.Accent, Good = SoulUi.Good, Bad = SoulUi.Bad,
            Soul = SoulUi.Soul, Hp = SoulUi.HpColor;
        public static readonly Color CardBg = SoulKit.CardBg, PaneDark = SoulKit.PaneDark;
        // ---- 원작 레벨업 카드 종류 색 (SoulLevelUpPopup: 스탯 파랑 · 재능 보라 · 스킬 주황) ----
        public static readonly Color StatShade = new Color(.36f, .68f, 1f), TalentShade = new Color(.74f, .5f, 1f), SkillShade = new Color(1f, .6f, .24f);
        // ---- 우리 것: 혼불(푸른 불) · 갈래 A 파랑 / B 주황 (HUD 단계 점과 같은 색) ----
        public static readonly Color Ember = new Color(0.55f, 0.85f, 1f);
        public static readonly Color BranchA = new Color(0.35f, 0.6f, 1f), BranchB = new Color(1f, 0.6f, 0.2f), PipOn = new Color(1f, 0.88f, 0.45f), PipOff = new Color(1f, 1f, 1f, 0.16f);

        /// <summary>카탈로그의 TMP 글꼴(원작 기본 LiberationSans SDF — 한글은 그 폴백 TDS_RPG_2 SDF). 없으면 TMP 기본 글꼴 그대로.</summary>
        public static TMP_FontAsset Font;

        public static string Hex(Color c) { return ColorUtility.ToHtmlStringRGB(c); }
        public static string Colored(string text, Color c) { return "<color=#" + Hex(c) + ">" + text + "</color>"; }
        public static Color Tint(Color shade, float share) { return new Color(shade.r * share, shade.g * share, shade.b * share, 1f); }

        // ------------------------------------------------------------------ 조각

        public static RectTransform Rect(Transform parent, string name = "Rect") { return SoulUi.Rect(name, parent); }

        public static Image Panel(Transform parent, Color color, bool round = true, string name = "Panel")
        {
            var image = SoulUi.Panel(name, parent, color, round);
            image.raycastTarget = false;
            return image;
        }

        /// <summary>둥근 테두리 판(원작 SoulUi.Framed): 테두리 색 판 위에 안쪽 채움.</summary>
        public static RectTransform Framed(Transform parent, Color fill, Color border, float thickness = 2f, string name = "Framed")
        {
            var rt = SoulUi.Framed(name, parent, fill, border, thickness);
            rt.GetComponent<Image>().raycastTarget = false;
            return rt;
        }

        public static TextMeshProUGUI Text(Transform parent, string text, float size, Color color, TextAlignmentOptions align = TextAlignmentOptions.TopLeft, string name = "Text")
        {
            var t = SoulUi.Text(parent, text, size, color, align, name);
            if (Font != null && t.font != Font) t.font = Font;
            t.fontSize = size;                       // 원작은 휴대폰용으로 28px 아래를 안 씀(ReadableSize) — PC 1080 기준으로 우리가 정함
            t.richText = true;
            return t;
        }

        /// <summary>한 줄(넘치면 줄어듦, 최소 min) — 원작 SoulUi.FitLine.</summary>
        public static TextMeshProUGUI Line(Transform parent, string text, float size, Color color, TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft, float min = 14f)
        {
            var t = Text(parent, text, size, color, align);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.fontSizeMax = size;
            t.fontSizeMin = Mathf.Min(size, min);
            t.enableAutoSizing = true;
            return t;
        }

        public static Image Icon(Transform parent, Sprite sprite, Color? tint = null, string name = "Icon")
        {
            var image = SoulUi.Panel(name, parent, tint ?? Color.white, false);
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            image.enabled = sprite != null;
            return image;
        }

        /// <summary>아이콘 칸(원작 SoulUi.Tile): 어두운 바탕 + 테두리 안에 아이콘.</summary>
        public static Image Tile(Transform parent, Sprite sprite, float x, float y, float size, Color frame, float pad = 5f)
        {
            var box = Framed(parent, Inset, frame, 2f, "Tile");
            Place(box, x, y, size, size);
            var icon = Icon(box, sprite);
            SoulUi.Stretch(icon.rectTransform, pad);
            return icon;
        }

        /// <summary>막대(원작 SoulUi.Bar 모양: 둥근 어두운 바탕 + 채움). 돌려주는 채움의 anchorMax.x가 비율(SetRatio).</summary>
        public static RectTransform Bar(Transform parent, float x, float y, float w, float h, Color fill, float ratio)
        {
            var back = Panel(parent, new Color(0f, 0f, 0f, 0.55f), true, "Bar");
            SoulUi.Round(back, 3f);
            Place(back.rectTransform, x, y, w, h);
            var f = Panel(back.transform, fill, true, "Fill");
            SoulUi.Round(f, 3f);
            var rt = f.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = new Vector2(Mathf.Clamp01(ratio), 1f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        public static void SetRatio(RectTransform fill, float ratio)
        {
            float r = Mathf.Clamp01(ratio);
            if (Mathf.Abs(fill.anchorMax.x - r) > 0.0005f) fill.anchorMax = new Vector2(r, 1f);
        }

        /// <summary>가는 선(구분선·장식).</summary>
        public static Image Rule(Transform parent, float x, float y, float w, float h, Color c)
        {
            var image = Panel(parent, c, false, "Rule");
            Place(image.rectTransform, x, y, w, h);
            return image;
        }

        /// <summary>단계 점 max개(왼쪽부터 filled개 켬). 갈래를 고른 3단계부터 A 파랑 / B 주황 (기획서 12.3 S06).</summary>
        public static void Pips(Transform parent, float x, float y, float size, float gap, int filled, int max, Vessel.Core.Skills.Branch branch)
        {
            for (int k = 1; k <= max; k++)
            {
                Color c = PipOff;
                if (k <= filled) c = k >= 3 && branch == Vessel.Core.Skills.Branch.A ? BranchA : k >= 3 && branch == Vessel.Core.Skills.Branch.B ? BranchB : PipOn;
                var dot = Panel(parent, c, true, "Pip");
                SoulUi.Round(dot, 0.5f);
                Place(dot.rectTransform, x + (k - 1) * (size + gap), y, size, size);
            }
        }

        // ------------------------------------------------------------------ 자리

        /// <summary>부모 왼쪽 위 기준 (x, y)에 w×h.</summary>
        public static RectTransform Place(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        public static RectTransform Place(Component c, float x, float y, float w, float h) { return Place((RectTransform)c.transform, x, y, w, h); }

        /// <summary>가운데 기준(pivot 가운데) — 카드처럼 움직이는 것.</summary>
        public static RectTransform PlaceCentered(RectTransform rt, float cx, float cy, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(cx, -cy);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        /// <summary>화면 가장자리 기준(HUD, 기획서 12.9 "UI는 가장자리 기준"): anchor (0,0)=왼쪽 아래 … (1,1)=오른쪽 위, pos는 그 모서리에서 안쪽으로.</summary>
        public static RectTransform Edge(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = new Vector2(anchor.x > 0.5f ? -pos.x : anchor.x < 0.5f ? pos.x : pos.x, anchor.y > 0.5f ? -pos.y : anchor.y < 0.5f ? pos.y : pos.y);
            rt.sizeDelta = size;
            return rt;
        }

        public static void Stretch(RectTransform rt, float inset = 0f) { SoulUi.Stretch(rt, inset); }

        /// <summary>
        /// 1920×1080 무대(화면 가운데). 넓은 화면은 좌우 여백이 늘어남(기획서 12.9). 메뉴 화면 좌표는 전부 이 무대 기준.
        /// </summary>
        public static RectTransform Stage(Transform parent)
        {
            var rt = Rect(parent, "Stage");
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(1920f, 1080f);
            return rt;
        }

        /// <summary>화면 전체를 덮는 어두운 막(마우스도 막음).</summary>
        public static Image Dim(Transform parent, float alpha, Color? color = null)
        {
            Color c = color ?? new Color(0.02f, 0.03f, 0.06f, 1f);
            c.a = alpha;
            var image = SoulUi.Panel("Dim", parent, c, false);
            image.raycastTarget = true;
            Stretch(image.rectTransform);
            return image;
        }

        /// <summary>제목 + 양옆 금빛 선 (원작 SoulLevelUpPopup.Heading).</summary>
        public static TextMeshProUGUI Heading(Transform parent, string text, float cx, float y, float size = 42f, float ruleHalf = 250f)
        {
            var t = Text(parent, text, size, Gold, TextAlignmentOptions.Center);
            t.fontStyle = FontStyles.Bold;
            PlaceCentered(t.rectTransform, cx, y, 600f, size * 1.4f);
            Rule(parent, cx - ruleHalf - 260f, y, 260f, 2f, new Color(Gold.r, Gold.g, Gold.b, 0.45f));
            Rule(parent, cx + ruleHalf, y, 260f, 2f, new Color(Gold.r, Gold.g, Gold.b, 0.45f));
            return t;
        }

        // ------------------------------------------------------------------ 글

        /// <summary>
        /// 한글을 낱말 사이에서만 줄바꿈(원작 SoulLevelUpPopup.Wrap 그대로 — TMP는 한글을 낱말 안에서도 끊음 "받아칩니/다").
        /// measure의 글꼴·크기로 잼. 화면을 지을 때만 부름.
        /// </summary>
        public static string Wrap(TMP_Text measure, string text, float width)
        {
            if (string.IsNullOrEmpty(text)) return "";
            var wrapped = new StringBuilder();
            string[] paragraphs = text.Split('\n');
            for (int p = 0; p < paragraphs.Length; p++)
            {
                if (p > 0) wrapped.Append('\n');
                string line = "";
                foreach (string word in paragraphs[p].Split(' '))
                {
                    string longer = line.Length == 0 ? word : line + " " + word;
                    if (line.Length > 0 && measure.GetPreferredValues(longer).x > width)
                    {
                        wrapped.Append(line).Append('\n');
                        line = word;
                    }
                    else line = longer;
                }
                wrapped.Append(line);
            }
            return wrapped.ToString();
        }

        /// <summary>낱말 줄바꿈한 글 상자: 높이를 재서 돌려줌(아래로 쌓을 때).</summary>
        public static float Paragraph(Transform parent, string text, float x, float y, float w, float size, Color color, TextAlignmentOptions align = TextAlignmentOptions.TopLeft)
        {
            var t = Text(parent, "", size, color, align);
            t.text = Wrap(t, text, w - 4f);
            float h = Mathf.Ceil(t.GetPreferredValues(t.text, w, 0f).y) + 2f;
            Place(t.rectTransform, x, y, w, h);
            return h;
        }

        /// <summary>m:ss</summary>
        public static string Clock(float seconds)
        {
            int sec = Mathf.Max(0, (int)seconds);
            return (sec / 60).ToString("00") + ":" + (sec % 60).ToString("00");
        }
    }
}
