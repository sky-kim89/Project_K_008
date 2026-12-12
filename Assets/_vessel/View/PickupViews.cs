namespace Vessel.View
{
    using UnityEngine;
    using Vessel.Core.Sim;
    using Vessel.Core.Util;

    /// <summary>경험치 구슬 임시 그림: 하늘빛 작은 원. 값이 크면(합쳐진 구슬) 조금 큼. 영혼 = 연보라 큰 원(맥동), 영혼로 불씨 = 주황 원(M3).</summary>
    public sealed class PickupViews
    {
        static readonly Color Orb = new Color(0.4f, 1f, 0.95f);
        readonly RendererPool pool;

        public PickupViews(Transform parent)
        {
            pool = new RendererPool(parent, "Pickups", ViewKit.Circle, ViewKit.OrderPickups);
            pool.Reserve(300); // M7a: 판을 열 때 미리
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
                Color c = Orb;
                if (p.Kind == PickupKind.Soul) { size = 0.7f + 0.1f * Mathf.Sin(Time.time * 6f); c = new Color(0.8f, 0.7f, 1f); }
                else if (p.Kind == PickupKind.Ember) { size = 0.6f + 0.1f * Mathf.Sin(Time.time * 9f); c = new Color(1f, 0.6f, 0.2f); }
                sr.transform.localScale = Vector3.one * size;
                sr.color = c;
            }
        }

        public void Destroy() { pool.Destroy(); }
    }
}
