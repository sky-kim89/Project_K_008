namespace Vessel.View
{
    using UnityEngine;
    using Vessel.Core.Sim;
    using Vessel.Core.Util;

    /// <summary>
    /// 혼의 분신 (기획서 4.6): 연보라 반투명 원(플레이어 크기) + 지나온 잔상 띠. 분신 수 = 코어의 분신 수 그대로.
    /// 도약은 포물선 높이만큼 커졌다 작아지고 바닥에 그림자. 몸이 실려 가는 분신(회피 장착)은 몸이 그 자리에 있으므로 띠만.
    /// M5에서 캐릭터 복제 그림으로 바뀜.
    /// </summary>
    public sealed class CloneViews
    {
        static readonly Color SoulColor = new Color(0.78f, 0.68f, 1f, 0.55f);
        readonly RendererPool bodies, trails, shadows;

        public CloneViews(Transform parent)
        {
            bodies = new RendererPool(parent, "Clones", ViewKit.Circle, ViewKit.OrderClones);
            trails = new RendererPool(parent, "CloneTrails", ViewKit.Square, ViewKit.OrderClones - 1);
            shadows = new RendererPool(parent, "CloneShadows", ViewKit.Circle, ViewKit.OrderFields + 3);
            bodies.Reserve(16); trails.Reserve(16); // M7a: 판을 열 때 미리
        }

        public void Render(RunState s, float alpha)
        {
            var list = s.Clones;
            int nb = 0, nt = 0, ns = 0;
            for (int i = 0; i < list.Count; i++)
            {
                Clone c = list[i];
                if (c.Dead || c.Wait > 0f) continue;
                Vec2 pos = Vec2.Lerp(c.PrevPos, c.Pos, alpha);
                float size = s.Player.Radius * 2f;

                trails.SetCount(nt + 1);
                SpriteRenderer tr = trails[nt++];
                ViewKit.PlaceSegment(tr.transform, c.From, pos, c.Kind == CloneKind.Dash ? c.Width * 2f : 0.15f);
                Color tc = SoulColor; tc.a = c.Kind == CloneKind.Dash ? 0.3f : 0.15f;
                tr.color = tc;

                if (c.CarriesPlayer) continue;
                float lift = 0f;
                if (c.Kind == CloneKind.Leap)
                {
                    float t = Mathf.Clamp01(c.T);
                    lift = Mathf.Sin(t * Mathf.PI);
                    shadows.SetCount(ns + 1);
                    SpriteRenderer sh = shadows[ns++];
                    sh.transform.position = ViewKit.ToWorld(pos);
                    sh.transform.localScale = new Vector3(size, size * 0.5f, 1f);
                    sh.color = new Color(0f, 0f, 0f, 0.3f);
                }
                bodies.SetCount(nb + 1);
                SpriteRenderer b = bodies[nb++];
                b.transform.position = ViewKit.ToWorld(pos + new Vec2(0f, lift * 1.2f));
                b.transform.localScale = Vector3.one * (size * (1f + 0.5f * lift));
                Color bc = c.ColorTier >= 2 ? Color.Lerp(SoulColor, Color.white, 0.35f) : SoulColor;
                b.color = bc;
            }
            bodies.SetCount(nb);
            trails.SetCount(nt);
            shadows.SetCount(ns);
        }

        public void Destroy() { bodies.Destroy(); trails.Destroy(); shadows.Destroy(); }
    }
}
