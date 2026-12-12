namespace Vessel.View
{
    using UnityEngine;
    using Vessel.Core.Sim;
    using Vessel.Core.Util;

    /// <summary>
    /// 적의 붉은 장판 (기획서 4.5 "적의 위험 = 붉은색 전용", 원작 규칙 GAME_DESIGN 11.6 — 안쪽이 차오르는 예고).
    /// 원형·부채꼴: 바깥 윤곽 + 안쪽 채움이 예고 진행만큼 차오름(가운데에서 바깥으로). 터진 뒤 0.3초 흰 번쩍.
    /// 돌격 예고선: 붉은 띠가 깜빡임. 유닛 아래 층(장판과 같은 층 + 위), 채움은 40% 이하.
    /// 원작 그리기 코드(SoulBossFx 등)는 이 단계에서 안 읽음 — M5/M6에서 원작 표현으로 바꿀지 판단(하늘 확인 목록).
    /// </summary>
    public sealed class TelegraphViews
    {
        static readonly Color Red = new Color(0.95f, 0.12f, 0.1f);
        static readonly Color HatchColor = new Color(0.08f, 0f, 0f, 0.45f);
        /// <summary>설정 "색 보조": 붉은 장판 위에 빗금(색을 구분하기 어려운 사람용, 기획서 12.3 S16). VesselGame이 설정에서 넣음.</summary>
        public static bool ColorAssist;
        readonly RendererPool fills, rims, cones, lines, hatches, hatchCones;

        public TelegraphViews(Transform parent)
        {
            fills = new RendererPool(parent, "TelegraphFills", ViewKit.Circle, ViewKit.OrderFields + 4);
            rims = new RendererPool(parent, "TelegraphRims", ViewKit.Ring, ViewKit.OrderFields + 5);
            cones = new RendererPool(parent, "TelegraphCones", ViewKit.Sector90, ViewKit.OrderFields + 4);
            lines = new RendererPool(parent, "TelegraphLines", ViewKit.Square, ViewKit.OrderFields + 4);
            hatches = new RendererPool(parent, "TelegraphHatch", ViewKit.HatchCircle, ViewKit.OrderFields + 6);
            hatchCones = new RendererPool(parent, "TelegraphHatchCones", ViewKit.HatchSector90, ViewKit.OrderFields + 6);
        }

        public void Render(RunState s)
        {
            int nf = 0, nr = 0, nc = 0, nl = 0, nh = 0, nhc = 0;
            float now = Time.time;
            var list = s.Fields;
            for (int i = 0; i < list.Count; i++)
            {
                Field f = list[i];
                if (f.Dead || !f.Hostile) continue;
                float progress = f.TotalDelay > 0f ? Mathf.Clamp01(1f - f.Delay / f.TotalDelay) : 1f;
                bool done = f.Triggered;
                Color fill = done ? new Color(1f, 1f, 1f, 0.35f) : new Color(Red.r, Red.g, Red.b, 0.12f + 0.25f * progress);
                Vector3 pos = ViewKit.ToWorld(f.Pos);
                if (f.Kind == FieldKind.Line)
                {
                    lines.SetCount(nl + 1);
                    SpriteRenderer l = lines[nl++];
                    ViewKit.PlaceSegment(l.transform, f.Pos, f.B, f.Radius * 2f);
                    Color lc = Red; lc.a = Mathf.FloorToInt(now * 12f) % 2 == 0 ? 0.4f : 0.2f;
                    l.color = done ? new Color(1f, 1f, 1f, 0.2f) : lc;
                    continue;
                }
                if (f.HalfAngleDeg > 0f)
                {
                    // 부채꼴: 바깥(흐림) + 안쪽 차오름
                    float ang = Mathf.Atan2(f.Dir.Y, f.Dir.X) * Mathf.Rad2Deg;
                    cones.SetCount(nc + 2);
                    SpriteRenderer outer = cones[nc++];
                    outer.transform.position = pos;
                    outer.transform.rotation = Quaternion.Euler(0f, 0f, ang);
                    outer.transform.localScale = Vector3.one * (f.Radius * 2f);
                    outer.color = new Color(Red.r, Red.g, Red.b, 0.15f);
                    SpriteRenderer inner = cones[nc++];
                    inner.transform.position = pos;
                    inner.transform.rotation = Quaternion.Euler(0f, 0f, ang);
                    inner.transform.localScale = Vector3.one * (f.Radius * 2f * (done ? 1f : progress));
                    inner.color = fill;
                    if (ColorAssist && !done)
                    {
                        hatchCones.SetCount(nhc + 1);
                        SpriteRenderer h = hatchCones[nhc++];
                        h.transform.position = pos;
                        h.transform.rotation = Quaternion.Euler(0f, 0f, ang);
                        h.transform.localScale = Vector3.one * (f.Radius * 2f);
                        h.color = HatchColor;
                    }
                    continue;
                }
                fills.SetCount(nf + 1);
                SpriteRenderer fr = fills[nf++];
                fr.transform.position = pos;
                fr.transform.localScale = Vector3.one * (f.Radius * 2f * (done ? 1f : progress));
                fr.color = fill;
                rims.SetCount(nr + 1);
                SpriteRenderer rr = rims[nr++];
                rr.transform.position = pos;
                rr.transform.localScale = Vector3.one * (f.Radius * 2f);
                rr.color = new Color(Red.r, Red.g, Red.b, done ? 0.2f : 0.6f);
                if (ColorAssist && !done)
                {
                    hatches.SetCount(nh + 1);
                    SpriteRenderer h = hatches[nh++];
                    h.transform.position = pos;
                    h.transform.localScale = Vector3.one * (f.Radius * 2f);
                    h.color = HatchColor;
                }
            }
            hatches.SetCount(nh);
            hatchCones.SetCount(nhc);
            fills.SetCount(nf);
            rims.SetCount(nr);
            cones.SetCount(nc);
            lines.SetCount(nl);
        }

        public void Destroy() { fills.Destroy(); rims.Destroy(); cones.Destroy(); lines.Destroy(); hatches.Destroy(); hatchCones.Destroy(); }
    }

    /// <summary>공터 오브젝트 임시 그림: 회복의 샘(하늘색 네모), 경험의 제단(금색 네모). 쓰면 사라짐. M5에서 원작 그림.</summary>
    public sealed class MapObjectViews
    {
        readonly RendererPool pool;

        public MapObjectViews(Transform parent)
        {
            pool = new RendererPool(parent, "MapObjects", ViewKit.Square, ViewKit.OrderProps);
        }

        public void Render(RunState s)
        {
            int n = 0;
            for (int i = 0; i < s.ObjectCount; i++)
            {
                MapObject o = s.Objects[i];
                if (o.Used) continue;
                pool.SetCount(n + 1);
                SpriteRenderer sr = pool[n++];
                sr.transform.position = ViewKit.ToWorld(o.Pos);
                sr.transform.rotation = Quaternion.Euler(0f, 0f, 45f);
                sr.transform.localScale = Vector3.one * (0.9f + 0.1f * Mathf.Sin(Time.time * 3f + i));
                sr.color = o.Kind == MapObjectKind.Fountain ? new Color(0.4f, 0.8f, 1f) : new Color(1f, 0.85f, 0.35f);
            }
            pool.SetCount(n);
        }

        public void Destroy() { pool.Destroy(); }
    }
}
