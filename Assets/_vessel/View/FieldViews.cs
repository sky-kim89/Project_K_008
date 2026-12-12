namespace Vessel.View
{
    using UnityEngine;
    using Vessel.Bridge;
    using Vessel.Core.Content;
    using Vessel.Core.Sim;
    using Vessel.Core.Util;

    /// <summary>
    /// 장판 그림 (유닛 아래 층, 불투명도 40% 이하 — 기획서 4.5). 반경·위치·지속은 코어 값 그대로.
    /// - 지속 장판(화살비·불 고리·잔류 불): 채운 원 + 가장자리 고리
    /// - 예고(메테오 그림자): 어두운 원이 반경의 30%→100%로 차오름 (붉은색은 적 전용이라 안 씀)
    /// - 착탄·회전 베기·충격파: 터진 뒤 짧게 남는 고리, 끌어당기는 중엔 고리가 안으로 줄어듦
    /// - 덫: 작은 네모(큰 통은 크게), 무장 전엔 흐림, 밟히면 깜빡, 연쇄 반경 안 통끼리 도화선
    /// - 선(벤 자국·빛줄기): 늘인 네모, 늦게 터지는 선은 깜빡임
    /// - 퍼지는 고리: 고리 크기 = 현재 반경
    /// - 금 간 땅: 갈색 원
    /// M7a: 원작 그림을 위에 얹음(AssetTable.SkillArt "바닥" 칸, FxArt) — 범위 원·테두리는 판정 반경을 보이려고 옅게 그대로 둠:
    ///   베기 = Slash(Steel) 휘두름(부채꼴마다) · 불 장판 = Pool(Fire) · 화살비 = 떨어지는 원작 화살 · 메테오 예고 = 떨어지는 Missile(Fire) ·
    ///   덫 = 원작 바닥 덫(SoulSprites.Trap) · 금 = Crack(Stone) · 관통 줄기·일섬 선 = Beam · 베인 자국 = Slash 한 장
    /// </summary>
    public sealed class FieldViews
    {
        readonly RendererPool fills, rims, marks, links, ground, air;

        enum Art : byte { None, Pool, Slash, Beam, Arrows, Crack }
        readonly Sprite[][] groundBy, fallBy;   // 스킬 번호별 바닥 그림 · 떨어지는 것(메테오)
        readonly Art[] artBy;
        readonly Sprite[] trap, crack, arrow;

        public FieldViews(Transform parent)
        {
            fills = new RendererPool(parent, "FieldFills", ViewKit.Circle, ViewKit.OrderFields);
            rims = new RendererPool(parent, "FieldRims", ViewKit.Ring, ViewKit.OrderFields + 1);
            marks = new RendererPool(parent, "FieldMarks", ViewKit.Square, ViewKit.OrderFields + 2);
            links = new RendererPool(parent, "TrapLinks", ViewKit.Square, ViewKit.OrderFields + 1);
            ground = new RendererPool(parent, "FieldArt", ViewKit.Circle, ViewKit.OrderFields + 3);
            air = new RendererPool(parent, "FieldArtAir", ViewKit.Circle, ViewKit.OrderAir) { Material = FxArt.Additive };
            fills.Reserve(64); rims.Reserve(64); marks.Reserve(32); ground.Reserve(64); air.Reserve(64);

            var all = SkillCatalog.All;
            groundBy = new Sprite[all.Length][];
            fallBy = new Sprite[all.Length][];
            artBy = new Art[all.Length];
            for (int i = 0; i < all.Length; i++)
            {
                string key = AssetTable.Art(all[i].ShapeId, AssetTable.ArtSlot.Ground);
                groundBy[i] = FxArt.Frames(key);
                artBy[i] = groundBy[i] == null ? Art.None
                         : key.StartsWith("fx:Pool") ? Art.Pool : key.StartsWith("fx:Slash") ? Art.Slash : key.StartsWith("fx:Beam") ? Art.Beam
                         : key.StartsWith("fx:Arrow") ? Art.Arrows : key.StartsWith("fx:Crack") ? Art.Crack : Art.None;
                string fall = AssetTable.Art(all[i].ShapeId, AssetTable.ArtSlot.Projectile);
                fallBy[i] = fall.StartsWith("fx:Missile") ? FxArt.Frames(fall) : null;
            }
            trap = FxArt.Frames("trap");
            crack = FxArt.Frames("fx:Crack:Stone");
            arrow = FxArt.Frames("fx:Arrow:Steel");
        }

        Art ArtOf(int skill) { return skill >= 0 && skill < artBy.Length ? artBy[skill] : Art.None; }
        Sprite[] GroundOf(int skill) { return skill >= 0 && skill < groundBy.Length ? groundBy[skill] : null; }

        public void Render(RunState s)
        {
            var list = s.Fields;
            int nf = 0, nr = 0, nm = 0, nl = 0, ng = 0, na = 0;
            float now = Time.time;
            for (int i = 0; i < list.Count; i++)
            {
                Field f = list[i];
                if (f.Dead || f.Hostile) continue; // 적의 붉은 장판은 TelegraphViews
                Color c = SkillFxView.ColorOf(f.SkillIndex);
                Vector3 pos = ViewKit.ToWorld(f.Pos);
                switch (f.Kind)
                {
                    case FieldKind.Area:
                    case FieldKind.Crack:
                    {
                        Color fc = f.Kind == FieldKind.Crack ? new Color(0.45f, 0.32f, 0.2f) : c;
                        float life = f.Duration > 0f ? Mathf.Clamp01(f.TimeLeft / Mathf.Min(f.Duration, 0.4f)) : 1f;
                        fc.a = (f.Kind == FieldKind.Crack ? 0.35f : 0.22f) * life;
                        Fill(ref nf, pos, f.Radius, fc);
                        Color rc = c; rc.a = 0.35f * life;
                        Rim(ref nr, pos, f.Radius, rc);
                        Art art = f.Kind == FieldKind.Crack ? (crack != null ? Art.Crack : Art.None) : ArtOf(f.SkillIndex);
                        if (art == Art.Pool)
                        {
                            // 불 장판: 원작 Pool(Fire) 8fps 되풀이, 원을 덮게 늘림
                            Sprite fr = FxArt.At(GroundOf(f.SkillIndex), now + f.Id * 0.17f, 8f, true);
                            Ground(ref ng, fr, pos, f.Radius * 2.2f / FxArt.Width(fr), f.Radius * 2.2f / FxArt.Height(fr), 0f, (f.Follow ? 0.35f : 0.55f) * life); // 몸에 두른 불(따라다님)은 더 옅게
                        }
                        else if (art == Art.Crack)
                        {
                            Sprite[] cf = crack;
                            Sprite fr = cf[cf.Length - 1];
                            float sc = f.Radius * 2.4f / FxArt.Width(fr);
                            Ground(ref ng, fr, pos, sc, sc, f.Id * 47f % 360f, 0.8f * life);
                        }
                        else if (art == Art.Slash)
                        {
                            // 베인 자국: 원작 베기 그림 한 장(가운데 프레임)
                            Sprite[] sf = GroundOf(f.SkillIndex);
                            Sprite fr = sf[sf.Length / 2];
                            float sc = f.Radius * 2.2f / FxArt.Width(fr);
                            Ground(ref ng, fr, pos, sc, sc, f.Id * 73f % 360f, 0.6f * life);
                        }
                        else if (art == Art.Arrows && arrow != null)
                        {
                            // 화살비: 원작 화살이 원 안으로 비스듬히 떨어짐(원작 Rain 1376~1398행: 왼쪽 위에서)
                            Sprite fr = arrow[0];
                            float sc = 0.55f / FxArt.Width(fr);
                            for (int k = 0; k < 6; k++)
                            {
                                float ph = Mathf.Repeat(now * 2.4f + k * 0.37f + f.Id * 0.13f, 1f);
                                float ang = (k * 137.5f + f.Id * 29f) * Mathf.Deg2Rad;
                                float rr = f.Radius * 0.85f * Mathf.Sqrt(Mathf.Repeat(k * 0.618f + f.Id * 0.31f, 1f));
                                Vector3 land = pos + new Vector3(Mathf.Cos(ang) * rr, Mathf.Sin(ang) * rr, 0f);
                                Vector3 at = land + new Vector3(-0.9f, 3.6f, 0f) * (1f - ph);
                                Air(ref na, fr, at, sc, sc, -76f, life * Mathf.Clamp01(ph * 3f));
                            }
                        }
                        break;
                    }
                    case FieldKind.Impact:
                    {
                        if (f.Delay > 0f)
                        {
                            float t = f.TotalDelay > 0f ? 1f - f.Delay / f.TotalDelay : 1f;
                            Fill(ref nf, pos, f.Radius * (0.3f + 0.7f * t), new Color(0.05f, 0.05f, 0.1f, 0.35f));
                            Rim(ref nr, pos, f.Radius, new Color(c.r, c.g, c.b, 0.35f));
                            Sprite[] fall = f.SkillIndex >= 0 && f.SkillIndex < fallBy.Length ? fallBy[f.SkillIndex] : null;
                            if (fall != null)
                            {
                                // 메테오: 원작 Missile(Fire)이 왼쪽 위에서 그림자로 떨어짐(원작 672~683행)
                                Vector3 from = pos + new Vector3(-2.2f, 6f, 0f) * (1f - t);
                                Vector3 dir = pos - (pos + new Vector3(-2.2f, 6f, 0f));
                                Sprite fr = FxArt.At(fall, now, 12f, true);
                                float sc = Mathf.Max(1f, f.Radius * 1.1f) / FxArt.Width(fr);
                                Air(ref na, fr, from, sc, sc, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg, 1f);
                            }
                        }
                        else
                        {
                            float t = f.Duration > 0f ? Mathf.Clamp01(f.TimeLeft / f.Duration) : 0f;
                            float r = f.Pull > 0f ? f.Radius * (0.6f + 0.4f * t) : f.Radius;
                            Color rc = Color.Lerp(c, Color.white, f.ColorTier * 0.3f); rc.a = 0.4f * t + 0.1f;
                            Rim(ref nr, pos, r, rc);
                            Color fc = c; fc.a = 0.25f * t;
                            Fill(ref nf, pos, f.Radius, fc);
                        }
                        break;
                    }
                    case FieldKind.Trap:
                    {
                        bool barrel = f.Radius >= 2.5f;
                        float size = barrel ? 0.9f : 0.45f;
                        Color mc = new Color(0.75f, 0.55f, 0.3f, f.Delay > 0f ? 0.5f : 1f);
                        if (f.Triggered && Mathf.FloorToInt(now * 20f) % 2 == 0) mc = Color.white;
                        if (trap != null)
                        {
                            // 원작 바닥 덫(SoulSprites.Trap). 무장 전엔 흐림, 밟히면 깜빡
                            Sprite fr = trap[0];
                            float sc = (barrel ? 1.5f : 0.8f) / FxArt.Width(fr);
                            Color tc = f.Triggered && Mathf.FloorToInt(now * 20f) % 2 == 0 ? new Color(1f, 0.85f, 0.5f, 1f) : new Color(1f, 1f, 1f, f.Delay > 0f ? 0.5f : 1f);
                            Ground(ref ng, fr, pos, sc, sc, 0f, tc.a, tc);
                        }
                        else Mark(ref nm, pos, size, mc);
                        Rim(ref nr, pos, f.Radius, new Color(c.r, c.g, c.b, 0.15f));
                        if (f.Triggered && f.PullTime > 0f) Rim(ref nr, pos, f.Radius * (0.5f + f.PullTime), new Color(1f, 1f, 1f, 0.35f));
                        if (f.P != null && f.P.ChainRadius > 0f)
                        {
                            // 연쇄 반경 안 다른 통과 도화선
                            for (int j = i + 1; j < list.Count; j++)
                            {
                                Field o = list[j];
                                if (o.Dead || o.Kind != FieldKind.Trap) continue;
                                if (Vec2.DistanceSq(o.Pos, f.Pos) > f.P.ChainRadius * f.P.ChainRadius) continue;
                                links.SetCount(nl + 1);
                                SpriteRenderer l = links[nl++];
                                ViewKit.PlaceSegment(l.transform, f.Pos, o.Pos, 0.08f);
                                l.color = new Color(1f, 0.8f, 0.4f, 0.5f);
                            }
                        }
                        break;
                    }
                    case FieldKind.Line:
                    {
                        if (ArtOf(f.SkillIndex) == Art.Beam)
                        {
                            // 관통 줄기·일섬 선: 원작 Beam(머리가 오른쪽, 피벗 왼쪽 가운데)을 Pos→B로 늘림
                            Sprite fr = FxArt.At(GroundOf(f.SkillIndex), now, 24f, true);
                            Vector3 b = ViewKit.ToWorld(f.B);
                            Vector3 dl = b - pos;
                            float len = dl.magnitude;
                            float la = f.Delay > 0f ? (Mathf.FloorToInt(now * 16f) % 2 == 0 ? 0.7f : 0.3f) : 0.85f * Mathf.Clamp01(f.TimeLeft / Mathf.Max(0.01f, f.Duration));
                            Air(ref na, fr, pos, Mathf.Max(0.01f, len) / FxArt.Width(fr), f.Radius * 2.6f / FxArt.Height(fr), Mathf.Atan2(dl.y, dl.x) * Mathf.Rad2Deg, la);
                            break;
                        }
                        marks.SetCount(nm + 1);
                        SpriteRenderer m = marks[nm++];
                        m.sprite = ViewKit.Square;
                        ViewKit.PlaceSegment(m.transform, f.Pos, f.B, f.Radius * 2f);
                        Color lc = c;
                        lc.a = f.Delay > 0f ? (Mathf.FloorToInt(now * 16f) % 2 == 0 ? 0.4f : 0.15f) : 0.3f * Mathf.Clamp01(f.TimeLeft / Mathf.Max(0.01f, f.Duration));
                        m.color = SkillFxView.Dimmed(lc);
                        break;
                    }
                    case FieldKind.Arc:
                    {
                        // M7a 베기: 휘두른 뒤 0.2초 동안 원작 Slash(Steel)가 아래에서 위로 쓸고 지나감
                        if (!f.Triggered) break;
                        float prog = f.Duration > 0f ? Mathf.Clamp01(1f - f.TimeLeft / f.Duration) : 1f;
                        float ang = Mathf.Atan2(f.Dir.Y, f.Dir.X) * Mathf.Rad2Deg;
                        Sprite[] sf = GroundOf(f.SkillIndex);
                        if (sf != null)
                        {
                            // 원작 Slash 64px: 호 중심 x=20, 반지름 30px(SoulFxArt.cs 182~200행) → 호 반지름 = 판정 반경
                            Sprite fr = FxArt.Progress(sf, prog);
                            float sc = f.Radius / (30f / 32f) / (FxArt.Width(fr) / 2f);
                            float wide = f.HalfAngleDeg > 80f ? 1.35f : 1f; // 반원(대검 베기)은 세로로 넓힘
                            Vector3 off = new Vector3(f.Dir.X, f.Dir.Y, 0f) * (12f / 32f * sc);
                            Air(ref na, fr, pos + off, sc, sc * wide, ang, 1f);
                        }
                        else
                        {
                            marks.SetCount(nm + 1);
                            SpriteRenderer m = marks[nm++];
                            m.sprite = ViewKit.Sector90;
                            m.transform.position = pos;
                            m.transform.rotation = Quaternion.Euler(0f, 0f, ang);
                            m.transform.localScale = new Vector3(f.Radius * 2f, f.Radius * 2f * (f.HalfAngleDeg / 45f) * 0.5f + f.Radius, 1f);
                            Color sc2 = Color.Lerp(c, Color.white, 0.4f); sc2.a = 0.6f * (1f - prog);
                            m.color = SkillFxView.Dimmed(sc2);
                        }
                        break;
                    }
                    case FieldKind.Ring:
                    {
                        if (f.Delay > 0f) break;
                        float t = f.Duration > 0f ? Mathf.Clamp01(f.TimeLeft / f.Duration) : 0f;
                        Color rc = Color.Lerp(c, Color.white, 0.3f); rc.a = 0.3f + 0.4f * t;
                        Rim(ref nr, pos, f.Radius, rc);
                        break;
                    }
                }
            }
            fills.SetCount(nf);
            rims.SetCount(nr);
            marks.SetCount(nm);
            links.SetCount(nl);
            ground.SetCount(ng);
            air.SetCount(na);
        }

        void Ground(ref int n, Sprite sprite, Vector3 pos, float sx, float sy, float angle, float a, Color? tint = null)
        {
            ground.SetCount(n + 1);
            SpriteRenderer sr = ground[n++];
            sr.sprite = sprite;
            sr.transform.position = pos;
            sr.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            sr.transform.localScale = new Vector3(sx, sy, 1f);
            Color c = tint ?? Color.white;
            c.a = a;
            sr.color = SkillFxView.Dimmed(c);
        }

        void Air(ref int n, Sprite sprite, Vector3 pos, float sx, float sy, float angle, float a)
        {
            air.SetCount(n + 1);
            SpriteRenderer sr = air[n++];
            sr.sprite = sprite;
            sr.transform.position = pos;
            sr.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            sr.transform.localScale = new Vector3(sx, sy, 1f);
            sr.color = SkillFxView.Dimmed(new Color(1f, 1f, 1f, a));
        }

        void Fill(ref int n, Vector3 pos, float radius, Color c)
        {
            fills.SetCount(n + 1);
            SpriteRenderer sr = fills[n++];
            sr.transform.position = pos;
            sr.transform.rotation = Quaternion.identity;
            sr.transform.localScale = Vector3.one * (radius * 2f);
            c.a = Mathf.Min(c.a, SkillFxView.FieldAlphaMax);
            sr.color = SkillFxView.Dimmed(c);
        }

        void Rim(ref int n, Vector3 pos, float radius, Color c)
        {
            rims.SetCount(n + 1);
            SpriteRenderer sr = rims[n++];
            sr.transform.position = pos;
            sr.transform.localScale = Vector3.one * (radius * 2f);
            c.a = Mathf.Min(c.a, SkillFxView.FieldAlphaMax + 0.2f);
            sr.color = SkillFxView.Dimmed(c);
        }

        void Mark(ref int n, Vector3 pos, float size, Color c)
        {
            marks.SetCount(n + 1);
            SpriteRenderer sr = marks[n++];
            sr.sprite = ViewKit.Square;
            sr.transform.position = pos;
            sr.transform.rotation = Quaternion.Euler(0f, 0f, 45f);
            sr.transform.localScale = new Vector3(size, size, 1f);
            sr.color = SkillFxView.Dimmed(c);
        }

        public void Destroy() { fills.Destroy(); rims.Destroy(); marks.Destroy(); links.Destroy(); ground.Destroy(); air.Destroy(); }
    }
}
