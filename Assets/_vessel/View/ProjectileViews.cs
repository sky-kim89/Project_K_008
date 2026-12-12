namespace Vessel.View
{
    using UnityEngine;
    using Vessel.Core.Sim;
    using Vessel.Core.Util;

    /// <summary>
    /// 발사체 그림(임시 도형, 크기·개수·궤적은 코어 값 그대로):
    /// 검기 = 초승달(폭 = 반지름×2, 진행 방향으로 돌림), 화살·단검 = 진행 방향으로 늘인 원, 그 밖 = 원.
    /// 단계 색: 1 이상이면 밝은 핵, 2(완성)면 윤곽 반짝임. 되돌아오는 중이면 살짝 투명.
    /// </summary>
    public sealed class ProjectileViews
    {
        readonly RendererPool bodies, cores, halos;

        public ProjectileViews(Transform parent)
        {
            bodies = new RendererPool(parent, "Projectiles", ViewKit.Circle, ViewKit.OrderProjectiles);
            cores = new RendererPool(parent, "ProjectileCores", ViewKit.Circle, ViewKit.OrderProjectiles + 1);
            halos = new RendererPool(parent, "ProjectileHalos", ViewKit.Ring, ViewKit.OrderProjectiles + 2);
        }

        public void Render(RunState s, float alpha)
        {
            var list = s.Projectiles;
            int n = list.Count, nc = 0, nh = 0;
            bodies.SetCount(n);
            for (int i = 0; i < n; i++)
            {
                Projectile p = list[i];
                SpriteRenderer sr = bodies[i];
                Vector3 pos = ViewKit.ToWorld(Vec2.Lerp(p.PrevPos, p.Pos, alpha));
                float d = p.Radius * 2f;
                float angle = Mathf.Atan2(p.Vel.Y, p.Vel.X) * Mathf.Rad2Deg;
                string shape = SkillFxView.FxShape(p.Kind);
                Color c = p.Hostile ? SkillFxView.Hostile : SkillFxView.ColorOf(p.Kind);
                Vector3 scale;
                if (shape == "sword_wave" || shape == "sword_storm")
                {
                    sr.sprite = ViewKit.Crescent;
                    scale = new Vector3(d * 0.6f, d, 1f);
                }
                else if (shape == "quick_shot" || shape == "piercing_shot" || shape == "throwing_knife")
                {
                    sr.sprite = ViewKit.Circle;
                    scale = new Vector3(d * (p.OrbitMode ? 1f : 3f), d, 1f);
                }
                else
                {
                    sr.sprite = ViewKit.Circle;
                    scale = new Vector3(d, d, 1f);
                }
                sr.transform.position = pos;
                sr.transform.rotation = Quaternion.Euler(0f, 0f, angle);
                sr.transform.localScale = scale;
                if (p.Phase == ProjectilePhase.Returning) c.a = 0.8f;
                sr.color = SkillFxView.Dimmed(c);

                if (p.ColorTier >= 1)
                {
                    cores.SetCount(nc + 1);
                    SpriteRenderer core = cores[nc++];
                    core.transform.position = pos;
                    core.transform.rotation = sr.transform.rotation;
                    core.transform.localScale = scale * 0.45f;
                    core.color = SkillFxView.Dimmed(SkillFxView.CoreOf(c));
                }
                if (p.ColorTier >= 2)
                {
                    halos.SetCount(nh + 1);
                    SpriteRenderer halo = halos[nh++];
                    halo.transform.position = pos;
                    halo.transform.localScale = Vector3.one * (Mathf.Max(scale.x, scale.y) * 1.35f);
                    Color hc = p.ColorTier >= 3 ? SkillFxView.FusionBand : Color.white; // 합성은 둘째 색 띠
                    hc.a = SkillFxView.Sparkle(Time.time + i);
                    halo.color = SkillFxView.Dimmed(hc);
                }
            }
            cores.SetCount(nc);
            halos.SetCount(nh);
        }

        public void Destroy() { bodies.Destroy(); cores.Destroy(); halos.Destroy(); }
    }
}
