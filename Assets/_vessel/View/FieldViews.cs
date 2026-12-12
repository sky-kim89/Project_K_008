namespace Vessel.View
{
    using UnityEngine;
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
    /// </summary>
    public sealed class FieldViews
    {
        readonly RendererPool fills, rims, marks, links;

        public FieldViews(Transform parent)
        {
            fills = new RendererPool(parent, "FieldFills", ViewKit.Circle, ViewKit.OrderFields);
            rims = new RendererPool(parent, "FieldRims", ViewKit.Ring, ViewKit.OrderFields + 1);
            marks = new RendererPool(parent, "FieldMarks", ViewKit.Square, ViewKit.OrderFields + 2);
            links = new RendererPool(parent, "TrapLinks", ViewKit.Square, ViewKit.OrderFields + 1);
        }

        public void Render(RunState s)
        {
            var list = s.Fields;
            int nf = 0, nr = 0, nm = 0, nl = 0;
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
                        break;
                    }
                    case FieldKind.Impact:
                    {
                        if (f.Delay > 0f)
                        {
                            float t = f.TotalDelay > 0f ? 1f - f.Delay / f.TotalDelay : 1f;
                            Fill(ref nf, pos, f.Radius * (0.3f + 0.7f * t), new Color(0.05f, 0.05f, 0.1f, 0.35f));
                            Rim(ref nr, pos, f.Radius, new Color(c.r, c.g, c.b, 0.35f));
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
                        Mark(ref nm, pos, size, mc);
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
                        marks.SetCount(nm + 1);
                        SpriteRenderer m = marks[nm++];
                        ViewKit.PlaceSegment(m.transform, f.Pos, f.B, f.Radius * 2f);
                        Color lc = c;
                        lc.a = f.Delay > 0f ? (Mathf.FloorToInt(now * 16f) % 2 == 0 ? 0.4f : 0.15f) : 0.3f * Mathf.Clamp01(f.TimeLeft / Mathf.Max(0.01f, f.Duration));
                        m.color = SkillFxView.Dimmed(lc);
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
            sr.transform.position = pos;
            sr.transform.rotation = Quaternion.Euler(0f, 0f, 45f);
            sr.transform.localScale = new Vector3(size, size, 1f);
            sr.color = SkillFxView.Dimmed(c);
        }

        public void Destroy() { fills.Destroy(); rims.Destroy(); marks.Destroy(); links.Destroy(); }
    }
}
