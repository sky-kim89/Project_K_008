namespace Vessel.View
{
    using UnityEngine;
    using Vessel.Core.Sim;
    using Vessel.Core.Util;

    /// <summary>경험치 구슬 임시 그림: 하늘빛 작은 원. 값이 크면(합쳐진 구슬) 조금 큼.</summary>
    public sealed class PickupViews
    {
        static readonly Color Orb = new Color(0.4f, 1f, 0.95f);
        readonly RendererPool pool;

        public PickupViews(Transform parent)
        {
            pool = new RendererPool(parent, "Pickups", ViewKit.Circle, ViewKit.OrderPickups);
        }

        public void Render(RunState s, float alpha)
        {
            var list = s.Pickups;
            pool.SetCount(list.Count);
            for (int i = 0; i < list.Count; i++)
            {
                Pickup p = list[i];
                SpriteRenderer sr = pool[i];
                sr.transform.position = ViewKit.ToWorld(Vec2.Lerp(p.PrevPos, p.Pos, alpha));
                float size = 0.3f + Mathf.Min(0.5f, Mathf.Sqrt(Mathf.Max(0f, p.Value - 1f)) * 0.05f);
                sr.transform.localScale = Vector3.one * size;
                sr.color = Orb;
            }
        }

        public void Destroy() { pool.Destroy(); }
    }
}
