namespace Vessel.Bridge
{
    using UnityEngine;

    /// <summary>
    /// 적 그림 = 원작 몬스터 시트의 달리기 프레임 (계획 M5 MonsterBridge). 수백 마리라 **적 하나 = SpriteRenderer 하나**,
    /// 원작 SoulUnitView·CharacterBuilder·SpriteLibrary는 안 씀. 프레임은 메뉴가 시트(MonsterSheets/*/SpriteSheet.png,
    /// 칸 이름 Run_0~3 — 확인: shadow_wolf/SpriteSheet.png.meta, 16 PPU)에서 잘라 카탈로그에 넣음.
    /// 카탈로그에 프레임이 없으면 null → EnemyViews가 M1의 색 원으로 그림.
    /// </summary>
    public static class MonsterBridge
    {
        const float Fps = 8f;
        /// <summary>시트 한 칸(64px 안팎) 안에 몸이 차지하는 비율이 작아서 반지름보다 크게 그림(정함, 하늘 확인 목록).</summary>
        const float SizeMul = 2.6f;

        public static bool Has(VesselAssets cat, int type)
        {
            return cat != null && cat.MonsterRunCount != null && type >= 0 && type < cat.MonsterRunCount.Length && cat.MonsterRunCount[type] > 0
                && cat.MonsterFrames != null && cat.MonsterRunStart[type] + cat.MonsterRunCount[type] <= cat.MonsterFrames.Length;
        }

        /// <summary>지금 보일 프레임(적마다 id로 시작 칸을 어긋나게 해서 무리가 같은 박자로 안 걸음).</summary>
        public static Sprite Frame(VesselAssets cat, int type, int id, float time)
        {
            if (!Has(cat, type)) return null;
            int n = cat.MonsterRunCount[type];
            int k = (Mathf.FloorToInt(time * Fps) + id * 3) % n;
            if (k < 0) k += n;
            return cat.MonsterFrames[cat.MonsterRunStart[type] + k];
        }

        /// <summary>반지름 r인 적을 그릴 크기(스프라이트 높이 기준).</summary>
        public static float Scale(Sprite s, float radius)
        {
            if (s == null) return radius * 2f;
            float h = Mathf.Max(0.01f, s.bounds.size.y);
            return radius * SizeMul / h;
        }
    }
}
