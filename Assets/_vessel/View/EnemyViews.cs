namespace Vessel.View
{
    using UnityEngine;
    using Vessel.Core.Sim;
    using Vessel.Core.Util;

    /// <summary>
    /// 적 임시 그림: 종류별 색 원, 크기 = 반지름×2. 맞으면 흰 번쩍.
    /// 풀 칸 i = 적 풀 칸 i (사망 정리로 순서가 바뀌어도 매 프레임 다시 칠하므로 상관없음).
    /// 빨강은 붉은 장판 예고용으로 남겨 두려고 안 씀.
    /// </summary>
    public sealed class EnemyViews
    {
        static readonly Color[] TypeColors =
        {
            new Color(0.45f, 0.85f, 0.35f), // 초록 슬라임
            new Color(0.45f, 0.4f, 0.6f),   // 그림자 늑대
            new Color(0.7f, 0.45f, 0.95f),  // 공허의 눈
            new Color(0.95f, 0.6f, 0.2f),   // 용암 트롤
            new Color(0.6f, 0.45f, 0.3f),   // 멧돼지
            new Color(0.35f, 0.6f, 0.95f),  // 파랑 슬라임
        };

        readonly RendererPool pool;

        public EnemyViews(Transform parent)
        {
            pool = new RendererPool(parent, "Enemies", ViewKit.Circle, ViewKit.OrderEnemies);
        }

        public void Render(RunState s, float alpha)
        {
            var enemies = s.Enemies;
            pool.SetCount(enemies.Count);
            for (int i = 0; i < enemies.Count; i++)
            {
                Enemy e = enemies[i];
                SpriteRenderer sr = pool[i];
                sr.transform.position = ViewKit.ToWorld(Vec2.Lerp(e.PrevPos, e.Pos, alpha));
                sr.transform.localScale = Vector3.one * (e.Radius * 2f);
                Color c = e.TypeIndex >= 0 && e.TypeIndex < TypeColors.Length ? TypeColors[e.TypeIndex] : Color.gray;
                sr.color = e.HitFlash > 0f ? Color.white : c;
            }
        }

        public void Destroy() { pool.Destroy(); }
    }
}
