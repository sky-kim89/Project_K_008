namespace Vessel.View
{
    using UnityEngine;
    using Vessel.Bridge;
    using Vessel.Core.Content;
    using Vessel.Core.Sim;
    using Vessel.Core.Util;

    /// <summary>
    /// 발사체 그림. M7a: 원작 그림(AssetTable.SkillArt "날아가는 것" 칸, FxArt):
    ///   속사·관통 사격·하늘 화살비 = 원작 화살 이미지(3.Textures/FX/projectile_arrow.png) · 화염탄·메테오 = Missile(Fire) ·
    ///   검기·베기 검기·칼바람 = Wave(Steel) · 투척 단검·칼날 고리 = Shard(Steel) · 불씨 궤도·불똥 = Flame(Fire) ·
    ///   적(공허의 눈) 탄 = 원작 마법탄 이미지(붉게).
    /// 원작 그림을 못 얻은 것만 M2 도형(초승달·늘인 원·원). 크기·개수·궤적은 코어 값 그대로(그림을 판정 지름에 맞춰 키움).
    /// 단계 색: 1 이상이면 밝은 핵, 2(완성)면 윤곽 반짝임. 되돌아오는 중이면 살짝 투명.
    /// </summary>
    public sealed class ProjectileViews
    {
        /// <summary>원작 그림 하나를 판정 지름 d에 맞추는 법.</summary>
        sealed class Look
        {
            public Sprite[] Frames;
            public float Fps;        // 0 = 한 장
            public float Mul;        // 길이(또는 높이) = 지름 × Mul
            public float Min;        // 최소 길이(월드)
            public bool ByHeight;    // 세로를 맞춤(초승달·불꽃)
            public float AngleOffset;
            public bool Rotates = true;
        }

        readonly RendererPool bodies, cores, halos;
        readonly Look[] lookBy;
        readonly Look hostile, spark;

        public ProjectileViews(Transform parent)
        {
            bodies = new RendererPool(parent, "Projectiles", ViewKit.Circle, ViewKit.OrderProjectiles);
            cores = new RendererPool(parent, "ProjectileCores", ViewKit.Circle, ViewKit.OrderProjectiles + 1);
            halos = new RendererPool(parent, "ProjectileHalos", ViewKit.Ring, ViewKit.OrderProjectiles + 2);
            bodies.Reserve(160);
            cores.Reserve(64);
            halos.Reserve(64);
            var all = SkillCatalog.All;
            lookBy = new Look[all.Length];
            for (int i = 0; i < all.Length; i++) lookBy[i] = Make(AssetTable.Art(all[i].ShapeId, AssetTable.ArtSlot.Projectile));
            hostile = Make(AssetTable.Art("hostile_shot", AssetTable.ArtSlot.Projectile));
            spark = Make(AssetTable.Art("spark", AssetTable.ArtSlot.Projectile));
        }

        static Look Make(string key)
        {
            Sprite[] f = FxArt.Frames(key);
            if (f == null) return null;
            var l = new Look { Frames = f, Fps = f.Length > 1 ? 12f : 0f, Mul = 1f, Min = 0.3f };
            if (key.StartsWith("png:arrow")) { l.Mul = 3f; l.Min = 0.9f; }
            else if (key.StartsWith("png:magicbolt")) { l.Mul = 2.4f; l.Min = 0.5f; }
            else if (key.StartsWith("fx:Missile")) { l.Mul = 2.6f; l.Min = 0.7f; }
            else if (key.StartsWith("fx:Wave")) { l.Mul = 1.1f; l.ByHeight = true; }
            else if (key.StartsWith("fx:Shard")) { l.Mul = 2.6f; l.Min = 0.5f; l.ByHeight = true; l.AngleOffset = -90f; } // 원작 Shard는 위를 향함
            else if (key.StartsWith("fx:Flame")) { l.Mul = 2.4f; l.Min = 0.4f; l.ByHeight = true; l.Rotates = false; l.Fps = 10f; }
            return l;
        }

        public void Render(RunState s, float alpha)
        {
            var list = s.Projectiles;
            int n = list.Count, nc = 0, nh = 0;
            bodies.SetCount(n);
            float now = Time.time;
            for (int i = 0; i < n; i++)
            {
                Projectile p = list[i];
                SpriteRenderer sr = bodies[i];
                Vector3 pos = ViewKit.ToWorld(Vec2.Lerp(p.PrevPos, p.Pos, alpha));
                float d = p.Radius * 2f;
                float angle = p.OrbitMode ? p.OrbitAngle + 90f : Mathf.Atan2(p.Vel.Y, p.Vel.X) * Mathf.Rad2Deg;
                Look look = p.Hostile ? hostile : p.Kind == -1 ? spark : (p.Kind >= 0 && p.Kind < lookBy.Length ? lookBy[p.Kind] : null);
                Color c = p.Hostile ? SkillFxView.Hostile : SkillFxView.ColorOf(p.Kind);
                Vector3 box; // 월드 크기(핵·윤곽용)
                if (look != null)
                {
                    Sprite f = look.Fps > 0f ? FxArt.At(look.Frames, now + i * 0.13f, look.Fps, true) : look.Frames[0];
                    sr.sprite = f;
                    float target = Mathf.Max(look.Min, d * look.Mul);
                    float sc = target / (look.ByHeight ? FxArt.Height(f) : FxArt.Width(f));
                    sr.transform.localScale = new Vector3(sc, sc, 1f);
                    sr.transform.rotation = Quaternion.Euler(0f, 0f, look.Rotates ? angle + look.AngleOffset : 0f);
                    Color tint = p.Hostile ? new Color(1f, 0.55f, 0.6f) : Color.white; // 적 탄은 붉게(빨강은 적 전용)
                    if (p.Phase == ProjectilePhase.Returning) tint.a = 0.8f;
                    sr.color = p.Hostile ? tint : SkillFxView.Dimmed(tint);
                    box = new Vector3(d, d, 1f);
                }
                else
                {
                    string shape = SkillFxView.FxShape(p.Kind);
                    if (shape == "sword_wave" || shape == "sword_storm" || shape == "slash")
                    {
                        sr.sprite = ViewKit.Crescent;
                        box = new Vector3(d * 0.6f, d, 1f);
                    }
                    else if (shape == "quick_shot" || shape == "piercing_shot" || shape == "throwing_knife")
                    {
                        sr.sprite = ViewKit.Circle;
                        box = new Vector3(d * (p.OrbitMode ? 1f : 3f), d, 1f);
                    }
                    else
                    {
                        sr.sprite = ViewKit.Circle;
                        box = new Vector3(d, d, 1f);
                    }
                    sr.transform.rotation = Quaternion.Euler(0f, 0f, angle);
                    sr.transform.localScale = box;
                    if (p.Phase == ProjectilePhase.Returning) c.a = 0.8f;
                    sr.color = SkillFxView.Dimmed(c);
                }
                sr.transform.position = pos;

                if (p.ColorTier >= 1)
                {
                    cores.SetCount(nc + 1);
                    SpriteRenderer core = cores[nc++];
                    core.transform.position = pos;
                    core.transform.rotation = sr.transform.rotation;
                    core.transform.localScale = box * 0.45f;
                    Color cc = SkillFxView.CoreOf(c);
                    if (look != null) cc.a = 0.55f; // 원작 그림 위에선 옅은 빛으로
                    core.color = SkillFxView.Dimmed(cc);
                }
                if (p.ColorTier >= 2)
                {
                    halos.SetCount(nh + 1);
                    SpriteRenderer halo = halos[nh++];
                    halo.transform.position = pos;
                    halo.transform.localScale = Vector3.one * (Mathf.Max(box.x, box.y) * 1.35f);
                    Color hc = p.ColorTier >= 3 ? SkillFxView.FusionBand : Color.white; // 합성은 둘째 색 띠
                    hc.a = SkillFxView.Sparkle(now + i);
                    halo.color = SkillFxView.Dimmed(hc);
                }
            }
            cores.SetCount(nc);
            halos.SetCount(nh);
        }

        public void Destroy() { bodies.Destroy(); cores.Destroy(); halos.Destroy(); }
    }
}
