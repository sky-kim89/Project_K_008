namespace Vessel.View
{
    using UnityEngine;
    using Vessel.Bridge;
    using Vessel.Core.Sim;
    using Vessel.Core.Util;

    /// <summary>
    /// 적 그림 (M5): 카탈로그에 원작 몬스터 시트 프레임이 있으면 그것(MonsterBridge), 없으면 M1의 종류별 색 원.
    /// 잡몹은 조금 어둡게(기획서 4.5 "적은 어둡게"), 맞으면 0.05초 밝게 번쩍(12.6), 움직이는 쪽을 바라봄.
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
            new Color(0.35f, 0.55f, 0.3f),  // 정예 고블린 광전사(윤곽선 색으로 구분)
            new Color(0.55f, 0.75f, 0.95f), // 보스 결정 골렘(M6, 크기로 구분)
        };

        static readonly Color SpriteTint = new Color(0.72f, 0.72f, 0.78f);
        readonly RendererPool pool, outlines;
        readonly VesselAssets catalog;

        public EnemyViews(Transform parent, VesselAssets assets = null)
        {
            catalog = assets;
            pool = new RendererPool(parent, "Enemies", ViewKit.Circle, ViewKit.OrderEnemies);
            outlines = new RendererPool(parent, "EliteOutlines", ViewKit.Ring, ViewKit.OrderEnemies + 1);
            pool.Reserve(200); // M7a: 판을 열 때 미리(판 도중 적 수가 처음 늘 때 GameObject를 한꺼번에 만들지 않게)
        }

        /// <summary>
        /// M7a 공격 준비(하늘 "붙자마자 때리지 말고"): 닿아서 준비가 차는 동안 몸이 부풀고 밝아짐, 다 차면(무적이라 기다리는 중) 떨림.
        /// 빨강은 적 장판 전용이라 주황빛 흰색으로.
        /// </summary>
        static float WindupShare(RunState s, Enemy e)
        {
            if (e.AttackWindup <= 0f || e.TouchTick < s.Tick - 1 || e.ContactTimer > 0f) return 0f;
            return Mathf.Clamp01(e.AttackCharge / e.AttackWindup);
        }

        static readonly Color WindupTint = new Color(1f, 0.92f, 0.75f);

        public void Render(RunState s, float alpha)
        {
            var enemies = s.Enemies;
            pool.SetCount(enemies.Count);
            int no = 0;
            for (int i = 0; i < enemies.Count; i++)
            {
                Enemy e = enemies[i];
                SpriteRenderer sr = pool[i];
                sr.transform.position = ViewKit.ToWorld(Vec2.Lerp(e.PrevPos, e.Pos, alpha));
                Sprite frame = MonsterBridge.Frame(catalog, e.TypeIndex, e.Id, Time.time);
                float wind = WindupShare(s, e);
                float puff = 1f + 0.18f * wind + (wind >= 1f ? 0.04f * Mathf.Sin(Time.time * 60f) : 0f);
                if (frame != null)
                {
                    sr.sprite = frame;
                    float sc = MonsterBridge.Scale(frame, e.Radius);
                    float dx = e.Pos.X - e.PrevPos.X;
                    float flip = dx < -0.001f ? -1f : 1f;
                    sr.transform.localScale = new Vector3(sc * flip * puff, sc * puff, 1f);
                    Color baseTint = e.IsElite || e.IsBoss ? new Color(0.92f, 0.9f, 0.85f) : SpriteTint;
                    sr.color = e.HitFlash > 0f ? Color.white : Color.Lerp(baseTint, WindupTint, wind); // 번쩍 = 원래 밝기(어둡게 깐 것보다 밝음)
                }
                else
                {
                    sr.sprite = ViewKit.Circle;
                    sr.transform.localScale = Vector3.one * (e.Radius * 2f * puff);
                    Color c = e.TypeIndex >= 0 && e.TypeIndex < TypeColors.Length ? TypeColors[e.TypeIndex] : Color.gray;
                    sr.color = e.HitFlash > 0f ? Color.white : Color.Lerp(c, WindupTint, wind);
                }
                if (e.IsElite)
                {
                    // 정예는 윤곽선 색 (기획서 4.5 "정예는 윤곽선 색, 보스는 크기")
                    outlines.SetCount(no + 1);
                    SpriteRenderer o = outlines[no++];
                    o.transform.position = sr.transform.position;
                    o.transform.localScale = Vector3.one * (e.Radius * 2.4f);
                    o.color = new Color(1f, 0.85f, 0.25f, 0.9f);
                }
            }
            outlines.SetCount(no);
        }

        public void Destroy() { pool.Destroy(); outlines.Destroy(); }
    }
}
