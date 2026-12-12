namespace Vessel.View
{
    using System.Collections.Generic;
    using TMPro;
    using UnityEngine;
    using UnityEngine.UI;
    using Vessel.Core.Skills;

    /// <summary>
    /// 카드의 "지금 → 다음" 한 컷 (기획서 4.2·12.3 S07 "운석 1개 → 3개"). 아트 대신 코어 SkillParams 값으로 그린 도식:
    /// 개수·부채꼴 각도·사방·궤도 개수·폭발 반경·장판·관통선·되돌아옴·분신 선·베기(M7a)를 **같은 축척**으로 양쪽에 그려서
    /// 무엇이 늘거나 커지는지 한눈에 보이게. 축척은 두 칸 중 큰 쪽에 맞춤(커진 쪽이 실제로 크게 보임).
    /// M7b: IMGUI → uGUI(원작 풀의 Image 조각을 원·고리·선으로). 카드 창을 열 때 한 번 짓고(매 프레임 안 그림),
    /// 완성 단계 반짝 테두리만 카드 창이 매 프레임 알파를 바꿈(pulses). 카드에선 설명·아이콘 줄 아래의 **보조** 그림.
    /// 색은 그 스킬 색(SkillFxView), 내 위치는 흰 점. 로직 없음 — 값을 그리기만.
    /// </summary>
    public static class CardSketch
    {
        /// <summary>그리는 곳: 상자 왼쪽 위 기준 좌표(아래로 +y)를 uGUI 자리로.</summary>
        struct Pen
        {
            public RectTransform Box;

            public void Disc(Vector2 center, float radius, Color c)
            {
                if (radius <= 0.5f) radius = 0.5f;
                var image = VUi.Icon(Box, ViewKit.Circle, c, "Disc");
                image.preserveAspect = false;
                VUi.PlaceCentered(image.rectTransform, center.x, center.y, radius * 2f, radius * 2f);
            }

            public void Ring(Vector2 center, float radius, Color c)
            {
                if (radius <= 1f) return;
                var image = VUi.Icon(Box, ViewKit.Ring, c, "Ring");
                image.preserveAspect = false;
                VUi.PlaceCentered(image.rectTransform, center.x, center.y, radius * 2f, radius * 2f);
            }

            public void Line(Vector2 a, Vector2 b, Color c, float width)
            {
                Vector2 d = b - a;
                float len = d.magnitude;
                if (len < 1f) return;
                var image = VUi.Panel(Box, c, false, "Line");
                var rt = image.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 0.5f);
                rt.anchoredPosition = new Vector2(a.x, -a.y);
                rt.sizeDelta = new Vector2(len, width);
                rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(-d.y, d.x) * Mathf.Rad2Deg);
            }

            public void Label(string text, float x, float y, float w, float h, TextAlignmentOptions align = TextAlignmentOptions.TopLeft)
            {
                var t = VUi.Line(Box, text, 14f, new Color(1f, 1f, 1f, 0.8f), align, 10f);
                VUi.Place(t.rectTransform, x, y, w, h);
            }

            public void Frame(Rect r, Color c, float t, List<Image> keep)
            {
                Image a = VUi.Rule(Box, r.x, r.y, r.width, t, c), b = VUi.Rule(Box, r.x, r.yMax - t, r.width, t, c);
                Image l = VUi.Rule(Box, r.x, r.y, t, r.height, c), rr = VUi.Rule(Box, r.xMax - t, r.y, t, r.height, c);
                if (keep != null) { keep.Add(a); keep.Add(b); keep.Add(l); keep.Add(rr); }
            }
        }

        /// <summary>
        /// 한 쌍 짓기(before가 null이면 "다음"만 가운데에 크게 = 새 스킬). box 안 (0,0)~(w,h)를 씀.
        /// pulses: 완성 단계(ColorTier 2) 반짝 테두리 조각 — 부르는 쪽이 매 프레임 알파를 바꿈(Pulse).
        /// </summary>
        public static void Build(RectTransform box, float w, float h, SkillParams before, SkillParams after, Color c, List<Image> pulses)
        {
            if (after == null) return;
            var pen = new Pen { Box = box };
            float extent = Mathf.Max(Extent(after), before != null ? Extent(before) : 0f, 2f);
            if (before == null)
            {
                Box(pen, new Rect(0f, 0f, w, h), after, c, extent, "Lv.1", pulses);
                return;
            }
            float arrowW = 30f;
            float half = (w - arrowW) * 0.5f;
            Box(pen, new Rect(0f, 0f, half, h), before, c, extent, "지금", pulses);
            var arrow = VUi.Text(box, "→", 24f, VUi.Gold, TextAlignmentOptions.Center);
            VUi.Place(arrow.rectTransform, half, 0f, arrowW, h);
            Box(pen, new Rect(half + arrowW, 0f, half, h), after, c, extent, "다음", pulses);
        }

        static float Extent(SkillParams p)
        {
            float e = 0f;
            switch (p.Emit)
            {
                case Emit.AroundSelf:
                case Emit.FollowArea: e = Mathf.Max(p.Radius, p.PulseRadius, p.ExpandTo); break;
                case Emit.Orbit: e = p.OrbitRadius + p.Size + p.OrbitWobble; break;
                case Emit.Radial: e = Mathf.Min(p.Range, 6f) * 0.6f + p.Radius; break;
                case Emit.DensestArea: e = 3f + p.Radius; break;
                case Emit.TrailDrop: e = 3f + p.Radius; break;
                case Emit.Arc: e = p.Radius + (p.WaveShare > 0f ? Mathf.Min(p.Range, 6f) * 0.5f : 0f); break;
                default: e = Mathf.Min(p.Range, 8f) * 0.6f + p.Radius + p.Size; break;
            }
            return e;
        }

        static void Box(Pen pen, Rect r, SkillParams p, Color c, float extent, string label, List<Image> pulses)
        {
            var bg = VUi.Panel(pen.Box, new Color(0.03f, 0.035f, 0.05f, 0.95f), true, "SketchBox");
            VUi.Place(bg.rectTransform, r.x, r.y, r.width, r.height);
            pen.Label(label, r.x + 6f, r.y + 3f, 60f, 18f);
            Rect area = new Rect(r.x + 6f, r.y + 18f, r.width - 12f, r.height - 24f);
            float unit = Mathf.Min(area.width, area.height) * 0.5f / extent; // 1칸 = 몇 픽셀
            bool centered = p.Emit == Emit.AroundSelf || p.Emit == Emit.FollowArea || p.Emit == Emit.Orbit || p.Emit == Emit.Radial || p.Emit == Emit.TrailDrop || p.Emit == Emit.Arc;
            Vector2 me = centered ? area.center : new Vector2(area.x + area.width * 0.2f, area.center.y);
            if (!centered) unit = Mathf.Min(area.width * 0.75f / (extent * 1.2f), area.height * 0.5f / extent);
            Color soft = new Color(c.r, c.g, c.b, 0.3f);
            float ball = Mathf.Max(3f, (p.Size > 0f ? p.Size : 0.25f) * unit * 2f);

            switch (p.Emit)
            {
                case Emit.AroundSelf:
                case Emit.FollowArea:
                    pen.Disc(me, p.Radius * unit, soft);
                    pen.Ring(me, p.Radius * unit, c);
                    if (p.PulseRadius > 0f) for (int k = 0; k < Mathf.Max(1, p.PulseCount); k++) pen.Ring(me, (p.PulseRadius - k * 0.6f) * unit, new Color(c.r, c.g, c.b, 0.6f));
                    if (p.ExpandTo > 0f) pen.Ring(me, p.ExpandTo * unit, new Color(1f, 1f, 1f, 0.5f));
                    if (p.Repeats > 0) pen.Label("×" + (p.Repeats + 1), area.xMax - 40f, area.yMax - 18f, 40f, 18f);
                    if (p.Pull > 0f) pen.Label("끌기", area.x, area.yMax - 18f, 60f, 18f);
                    break;
                case Emit.Orbit:
                    pen.Ring(me, p.OrbitRadius * unit, soft);
                    for (int k = 0; k < p.OrbitCount; k++)
                    {
                        float a = k * Mathf.PI * 2f / Mathf.Max(1, p.OrbitCount);
                        pen.Disc(me + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * p.OrbitRadius * unit, ball * 0.5f, c);
                    }
                    break;
                case Emit.Radial:
                    for (int k = 0; k < p.Count; k++)
                    {
                        float a = k * Mathf.PI * 2f / Mathf.Max(1, p.Count);
                        Vector2 d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                        pen.Line(me + d * 0.6f * unit, me + d * (extent * 0.8f) * unit, soft, 2f);
                        pen.Disc(me + d * (extent * 0.8f) * unit, ball * 0.5f, c);
                    }
                    break;
                case Emit.DensestArea:
                {
                    int n = Mathf.Max(1, p.Count);
                    for (int k = 0; k < n; k++)
                    {
                        float a = k * 2.4f;
                        float rr = n == 1 ? 0f : 1.2f + 0.35f * k;
                        Vector2 at = area.center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Mathf.Min(rr, extent - p.Radius) * unit;
                        pen.Disc(at, p.Radius * unit, soft);
                        pen.Ring(at, p.Radius * unit, c);
                    }
                    if (p.LingerSeconds > 0f) pen.Label("장판 " + p.LingerSeconds.ToString("0.#") + "초", area.x, area.yMax - 18f, 90f, 18f);
                    if (p.Repeats > 0) pen.Label("여진×" + p.Repeats, area.xMax - 50f, area.yMax - 18f, 50f, 18f);
                    break;
                }
                case Emit.TrailDrop:
                    for (int k = 0; k < Mathf.Max(1, p.Count); k++)
                    {
                        float a = k * Mathf.PI * 2f / Mathf.Max(1, p.Count) + 0.3f;
                        Vector2 at = p.Count == 1 ? me : me + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 1.6f * unit;
                        pen.Disc(at, p.Radius * unit, soft);
                        pen.Disc(at, ball * 0.6f, c);
                    }
                    break;
                case Emit.Arc:
                {
                    // M7a 베기: 방향마다 부채꼴(테두리 선) + 검기(Lv.5)
                    int dirs = Mathf.Max(1, p.SwingDirs);
                    float half = p.ArcDeg * 0.5f * Mathf.Deg2Rad, rr = p.Radius * unit;
                    for (int k = 0; k < dirs; k++)
                    {
                        float baseA = k == 1 ? Mathf.PI : k == 2 ? Mathf.PI * 0.5f : k == 3 ? -Mathf.PI * 0.5f : 0f;
                        Vector2 prev = me + new Vector2(Mathf.Cos(baseA - half), -Mathf.Sin(baseA - half)) * rr;
                        pen.Line(me, prev, soft, 2f);
                        for (int j = 1; j <= 8; j++)
                        {
                            float a = baseA - half + 2f * half * j / 8f;
                            Vector2 at = me + new Vector2(Mathf.Cos(a), -Mathf.Sin(a)) * rr;
                            pen.Line(prev, at, c, 3f);
                            prev = at;
                        }
                        pen.Line(me, prev, soft, 2f);
                        if (p.WaveShare > 0f)
                        {
                            Vector2 d = new Vector2(Mathf.Cos(baseA), -Mathf.Sin(baseA));
                            pen.Disc(me + d * (rr + Mathf.Min(p.Range, 6f) * 0.4f * unit), Mathf.Max(3f, p.Size * unit), c);
                        }
                    }
                    if (p.LingerSeconds > 0f) pen.Label("자국 " + p.LingerSeconds.ToString("0.#") + "초", area.x, area.yMax - 18f, 90f, 18f);
                    break;
                }
                case Emit.CloneDash:
                case Emit.CloneLeap:
                {
                    Color clone = new Color(0.8f, 0.68f, 1f, 0.9f);
                    int n = Mathf.Max(1, p.Count);
                    float len = Mathf.Min(p.Range, extent) * unit;
                    for (int k = 0; k < n; k++)
                    {
                        float a = n == 1 ? 0f : (k - (n - 1) * 0.5f) * (p.SpreadDeg > 0f ? p.SpreadDeg : 360f / n) * Mathf.Deg2Rad;
                        Vector2 d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                        Vector2 end = me + d * len;
                        pen.Line(me, end, clone, 3f);
                        if (p.Radius > 0f) pen.Ring(end, p.Radius * unit, clone);
                    }
                    if (p.Repeats > 0) pen.Label("×" + (p.Repeats + 1), area.xMax - 40f, area.yMax - 18f, 40f, 18f);
                    break;
                }
                default: // Nearest · Burst · Fan · MoveDir: 발사체
                {
                    int shots = Mathf.Max(1, p.Count);
                    float spread = p.Emit == Emit.Fan ? Mathf.Max(p.SpreadDeg, 10f * (shots - 1)) : (shots > 1 && p.ParallelGap <= 0f ? 12f * (shots - 1) : 0f);
                    float len = Mathf.Min(p.Range, 8f) * 0.6f * unit;
                    for (int k = 0; k < shots; k++)
                    {
                        float a = shots == 1 ? 0f : (k / (float)(shots - 1) - 0.5f) * spread * Mathf.Deg2Rad;
                        Vector2 d = new Vector2(Mathf.Cos(a), -Mathf.Sin(a));
                        Vector2 side = p.ParallelGap > 0f ? new Vector2(0f, (k - (shots - 1) * 0.5f) * p.ParallelGap * unit) : Vector2.zero;
                        Vector2 end = me + side + d * len;
                        if (p.Pierce != 0) pen.Line(me + side, end + d * 10f, new Color(c.r, c.g, c.b, 0.5f), Mathf.Max(2f, ball * 0.5f));
                        int burst = Mathf.Max(1, p.BurstCount);
                        for (int b = 0; b < burst; b++)
                        {
                            Vector2 at = end - d * (b * ball * 1.3f);
                            float grow = 1f + p.BurstGrow * b;
                            pen.Disc(at, ball * 0.5f * grow, c);
                        }
                        if (p.Radius > 0f) pen.Ring(end + d * ball, p.Radius * unit, new Color(c.r, c.g, c.b, 0.7f));
                        if (p.SplitCount > 0)
                            for (int q = 0; q < p.SplitCount; q++)
                            {
                                float sa = q * Mathf.PI * 2f / p.SplitCount;
                                pen.Disc(end + d * ball + new Vector2(Mathf.Cos(sa), Mathf.Sin(sa)) * (p.Radius + 0.6f) * unit, ball * 0.3f, c);
                            }
                        if (p.Homing && k == 0) pen.Label("유도", end.x - 10f, end.y - 24f, 40f, 18f);
                    }
                    for (int k = 0; k < p.BackCount; k++)
                    {
                        float a = Mathf.PI + (p.BackCount == 1 ? 0f : (k / (float)(p.BackCount - 1) - 0.5f) * Mathf.Max(p.BackSpreadDeg, 20f) * Mathf.Deg2Rad);
                        pen.Disc(me + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * len * 0.3f, ball * 0.4f, c);
                    }
                    if (p.Returns) pen.Label("왕복", area.xMax - 40f, area.y, 40f, 18f);
                    if (p.LingerSeconds > 0f || p.TrailInterval > 0f) pen.Line(me, me + new Vector2(len, 0f), new Color(c.r, c.g, c.b, 0.25f), Mathf.Max(6f, (p.LingerRadius > 0f ? p.LingerRadius : 0.5f) * unit));
                    if (p.Bounce + p.LastBounce + p.WallBounce > 0) pen.Label("튕김" + (p.Bounce + p.LastBounce + p.WallBounce), area.xMax - 50f, area.yMax - 18f, 50f, 18f);
                    break;
                }
            }
            pen.Disc(me, 4f, Color.white); // 나
            if (p.ColorTier >= 2) pen.Frame(r, new Color(1f, 1f, 1f, 0.8f), 2f, pulses); // 완성 단계 반짝(알파는 카드 창이 매 프레임)
            else if (p.ColorTier == 1) pen.Frame(r, new Color(c.r, c.g, c.b, 0.6f), 1.5f, null);
        }

        /// <summary>완성 단계 반짝: 0.1~0.9 알파.</summary>
        public static void Pulse(List<Image> pulses, float time)
        {
            if (pulses == null || pulses.Count == 0) return;
            float a = 0.5f + 0.4f * Mathf.Sin(time * 8f);
            for (int i = 0; i < pulses.Count; i++)
                if (pulses[i] != null) { Color c = pulses[i].color; c.a = a; pulses[i].color = c; }
        }
    }
}
