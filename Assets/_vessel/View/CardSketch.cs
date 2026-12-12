namespace Vessel.View
{
    using UnityEngine;
    using Vessel.Core.Skills;

    /// <summary>
    /// 카드의 "지금 → 다음" 한 컷 (기획서 4.2·12.3 S07 "운석 1개 → 3개"). 아트 대신 코어 SkillParams 값으로 그린 도식:
    /// 개수·부채꼴 각도·사방·궤도 개수·폭발 반경·장판·관통선·되돌아옴·분신 선을 **같은 축척**으로 양쪽에 그려서
    /// 무엇이 늘거나 커지는지 한눈에 보이게. 축척은 두 칸 중 큰 쪽에 맞춤(커진 쪽이 실제로 크게 보임).
    /// 색은 그 스킬 색(SkillFxView), 내 위치는 흰 점. 로직 없음 — 값을 그리기만.
    /// </summary>
    public static class CardSketch
    {
        /// <summary>한 쌍 그리기(before가 null이면 "다음"만 가운데에 크게 = 새 스킬).</summary>
        public static void DrawPair(Rect r, SkillParams before, SkillParams after, Color c)
        {
            if (after == null) return;
            float sc = GuiKit.Scale;
            float extent = Mathf.Max(Extent(after), before != null ? Extent(before) : 0f, 2f);
            if (before == null)
            {
                Box(r, after, c, extent, "Lv.1");
                return;
            }
            float arrowW = 34 * sc;
            float w = (r.width - arrowW) * 0.5f;
            Box(new Rect(r.x, r.y, w, r.height), before, c, extent, "지금");
            GUI.Label(new Rect(r.x + w, r.y, arrowW, r.height), "→", GuiKit.Center);
            Box(new Rect(r.x + w + arrowW, r.y, w, r.height), after, c, extent, "다음");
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

        static void Box(Rect r, SkillParams p, Color c, float extent, string label)
        {
            float sc = GuiKit.Scale;
            GuiKit.Rect(r, new Color(0.04f, 0.04f, 0.07f, 0.9f));
            GUI.Label(new Rect(r.x + 4 * sc, r.y + 2 * sc, r.width, 20 * sc), label, GuiKit.Tiny);
            Rect area = new Rect(r.x + 6 * sc, r.y + 18 * sc, r.width - 12 * sc, r.height - 24 * sc);
            float unit = Mathf.Min(area.width, area.height) * 0.5f / extent; // 1칸 = 몇 픽셀
            bool centered = p.Emit == Emit.AroundSelf || p.Emit == Emit.FollowArea || p.Emit == Emit.Orbit || p.Emit == Emit.Radial || p.Emit == Emit.TrailDrop || p.Emit == Emit.Arc;
            Vector2 me = centered ? area.center : new Vector2(area.x + area.width * 0.2f, area.center.y);
            if (!centered) unit = Mathf.Min(area.width * 0.75f / (extent * 1.2f), area.height * 0.5f / extent);
            Color soft = new Color(c.r, c.g, c.b, 0.3f);
            float ball = Mathf.Max(3f * sc, (p.Size > 0f ? p.Size : 0.25f) * unit * 2f);

            switch (p.Emit)
            {
                case Emit.AroundSelf:
                case Emit.FollowArea:
                    Disc(me, p.Radius * unit, soft);
                    Ring(me, p.Radius * unit, c);
                    if (p.PulseRadius > 0f) for (int k = 0; k < Mathf.Max(1, p.PulseCount); k++) Ring(me, (p.PulseRadius - k * 0.6f) * unit, new Color(c.r, c.g, c.b, 0.6f));
                    if (p.ExpandTo > 0f) Ring(me, p.ExpandTo * unit, new Color(1f, 1f, 1f, 0.5f));
                    if (p.Repeats > 0) GUI.Label(new Rect(area.xMax - 40 * sc, area.yMax - 20 * sc, 40 * sc, 20 * sc), "×" + (p.Repeats + 1), GuiKit.Tiny);
                    if (p.Pull > 0f) GUI.Label(new Rect(area.x, area.yMax - 20 * sc, 60 * sc, 20 * sc), "끌기", GuiKit.Tiny);
                    break;
                case Emit.Orbit:
                    Ring(me, p.OrbitRadius * unit, soft);
                    for (int k = 0; k < p.OrbitCount; k++)
                    {
                        float a = k * Mathf.PI * 2f / Mathf.Max(1, p.OrbitCount);
                        Disc(me + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * p.OrbitRadius * unit, ball * 0.5f, c);
                    }
                    break;
                case Emit.Radial:
                    for (int k = 0; k < p.Count; k++)
                    {
                        float a = k * Mathf.PI * 2f / Mathf.Max(1, p.Count);
                        Vector2 d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                        Line(me + d * 0.6f * unit, me + d * (extent * 0.8f) * unit, soft, 2f * sc);
                        Disc(me + d * (extent * 0.8f) * unit, ball * 0.5f, c);
                    }
                    break;
                case Emit.DensestArea:
                {
                    int n = Mathf.Max(1, p.Count);
                    for (int k = 0; k < n; k++)
                    {
                        float a = k * 2.4f;
                        float rr = n == 1 ? 0f : 1.2f + 0.35f * k;
                        Vector2 at = new Vector2(area.center.x, area.center.y) + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Mathf.Min(rr, extent - p.Radius) * unit;
                        Disc(at, p.Radius * unit, soft);
                        Ring(at, p.Radius * unit, c);
                    }
                    if (p.LingerSeconds > 0f) GUI.Label(new Rect(area.x, area.yMax - 20 * sc, 90 * sc, 20 * sc), "장판 " + p.LingerSeconds.ToString("0.#") + "초", GuiKit.Tiny);
                    if (p.Repeats > 0) GUI.Label(new Rect(area.xMax - 50 * sc, area.yMax - 20 * sc, 50 * sc, 20 * sc), "여진×" + p.Repeats, GuiKit.Tiny);
                    break;
                }
                case Emit.TrailDrop:
                    for (int k = 0; k < Mathf.Max(1, p.Count); k++)
                    {
                        float a = k * Mathf.PI * 2f / Mathf.Max(1, p.Count) + 0.3f;
                        Vector2 at = p.Count == 1 ? me : me + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 1.6f * unit;
                        Disc(at, p.Radius * unit, soft);
                        Disc(at, ball * 0.6f, c);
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
                        Line(me, prev, soft, 2f * sc);
                        for (int j = 1; j <= 8; j++)
                        {
                            float a = baseA - half + 2f * half * j / 8f;
                            Vector2 at = me + new Vector2(Mathf.Cos(a), -Mathf.Sin(a)) * rr;
                            Line(prev, at, c, 3f * sc);
                            prev = at;
                        }
                        Line(me, prev, soft, 2f * sc);
                        if (p.WaveShare > 0f)
                        {
                            Vector2 d = new Vector2(Mathf.Cos(baseA), -Mathf.Sin(baseA));
                            Disc(me + d * (rr + Mathf.Min(p.Range, 6f) * 0.4f * unit), Mathf.Max(3f * sc, p.Size * unit), c);
                        }
                    }
                    if (p.LingerSeconds > 0f) GUI.Label(new Rect(area.x, area.yMax - 20 * sc, 90 * sc, 20 * sc), "자국 " + p.LingerSeconds.ToString("0.#") + "초", GuiKit.Tiny);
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
                        Line(me, end, clone, 3f * sc);
                        if (p.Radius > 0f) Ring(end, p.Radius * unit, clone);
                    }
                    if (p.Repeats > 0) GUI.Label(new Rect(area.xMax - 40 * sc, area.yMax - 20 * sc, 40 * sc, 20 * sc), "×" + (p.Repeats + 1), GuiKit.Tiny);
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
                        if (p.Pierce != 0) Line(me + side, end + d * 10f * sc, new Color(c.r, c.g, c.b, 0.5f), Mathf.Max(2f * sc, ball * 0.5f));
                        int burst = Mathf.Max(1, p.BurstCount);
                        for (int b = 0; b < burst; b++)
                        {
                            Vector2 at = end - d * (b * ball * 1.3f);
                            float grow = 1f + p.BurstGrow * b;
                            Disc(at, ball * 0.5f * grow, c);
                        }
                        if (p.Radius > 0f) Ring(end + d * ball, p.Radius * unit, new Color(c.r, c.g, c.b, 0.7f));
                        if (p.SplitCount > 0)
                            for (int q = 0; q < p.SplitCount; q++)
                            {
                                float sa = q * Mathf.PI * 2f / p.SplitCount;
                                Disc(end + d * ball + new Vector2(Mathf.Cos(sa), Mathf.Sin(sa)) * (p.Radius + 0.6f) * unit, ball * 0.3f, c);
                            }
                        if (p.Homing) GUI.Label(new Rect(end.x - 10 * sc, end.y - 26 * sc, 40 * sc, 20 * sc), "유도", GuiKit.Tiny);
                    }
                    for (int k = 0; k < p.BackCount; k++)
                    {
                        float a = Mathf.PI + (p.BackCount == 1 ? 0f : (k / (float)(p.BackCount - 1) - 0.5f) * Mathf.Max(p.BackSpreadDeg, 20f) * Mathf.Deg2Rad);
                        Disc(me + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * len * 0.3f, ball * 0.4f, c);
                    }
                    if (p.Returns) GUI.Label(new Rect(area.xMax - 40 * sc, area.y, 40 * sc, 20 * sc), "왕복", GuiKit.Tiny);
                    if (p.LingerSeconds > 0f || p.TrailInterval > 0f) Line(me, me + new Vector2(len, 0f), new Color(c.r, c.g, c.b, 0.25f), Mathf.Max(6f * sc, (p.LingerRadius > 0f ? p.LingerRadius : 0.5f) * unit));
                    if (p.Bounce + p.LastBounce + p.WallBounce > 0) GUI.Label(new Rect(area.xMax - 50 * sc, area.yMax - 20 * sc, 50 * sc, 20 * sc), "튕김" + (p.Bounce + p.LastBounce + p.WallBounce), GuiKit.Tiny);
                    break;
                }
            }
            Disc(me, 4f * sc, Color.white); // 나
            if (p.ColorTier >= 2) GuiKit.Frame(r, new Color(1f, 1f, 1f, 0.5f + 0.4f * Mathf.Sin(Time.unscaledTime * 8f)), 2f * sc); // 완성 단계 반짝
            else if (p.ColorTier == 1) GuiKit.Frame(r, new Color(c.r, c.g, c.b, 0.6f), 1.5f * sc);
        }

        // ---- 도형 ----
        static void Disc(Vector2 center, float radius, Color c)
        {
            if (radius <= 0.5f) radius = 0.5f;
            Texture tex = ViewKit.Circle.texture;
            Color old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(new Rect(center.x - radius, center.y - radius, radius * 2f, radius * 2f), tex);
            GUI.color = old;
        }

        static void Ring(Vector2 center, float radius, Color c)
        {
            if (radius <= 1f) return;
            Texture tex = ViewKit.Ring.texture;
            Color old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(new Rect(center.x - radius, center.y - radius, radius * 2f, radius * 2f), tex);
            GUI.color = old;
        }

        static void Line(Vector2 a, Vector2 b, Color c, float width)
        {
            Vector2 d = b - a;
            float len = d.magnitude;
            if (len < 1f) return;
            Matrix4x4 old = GUI.matrix;
            float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            GUIUtility.RotateAroundPivot(ang, a);
            GuiKit.Rect(new Rect(a.x, a.y - width * 0.5f, len, width), c);
            GUI.matrix = old;
        }
    }
}
