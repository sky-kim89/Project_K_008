namespace Vessel.View
{
    using UnityEngine;
    using Vessel.Core.Sim;
    using Vessel.Core.Util;

    /// <summary>발사체 임시 그림: 밝은 노란 원, 크기 = 반지름×2.</summary>
    public sealed class ProjectileViews
    {
        static readonly Color Bolt = new Color(1f, 0.95f, 0.6f);
        readonly RendererPool pool;

        public ProjectileViews(Transform parent)
        {
            pool = new RendererPool(parent, "Projectiles", ViewKit.Circle, ViewKit.OrderProjectiles);
        }

        public void Render(RunState s, float alpha)
        {
            var list = s.Projectiles;
            pool.SetCount(list.Count);
            for (int i = 0; i < list.Count; i++)
            {
                Projectile p = list[i];
                SpriteRenderer sr = pool[i];
                sr.transform.position = ViewKit.ToWorld(Vec2.Lerp(p.PrevPos, p.Pos, alpha));
                sr.transform.localScale = Vector3.one * (p.Radius * 2f);
                sr.color = Bolt;
            }
        }

        public void Destroy() { pool.Destroy(); }
    }
}
