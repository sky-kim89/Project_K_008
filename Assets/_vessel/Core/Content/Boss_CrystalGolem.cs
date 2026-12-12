namespace Vessel.Core.Content
{
    /// <summary>보스 패턴 모양.</summary>
    public enum BossShape { Cone, Line, Fan3, Points2, Hexa }

    /// <summary>보스 패턴 하나(평범한 데이터). 거리 단위 = 칸, 시간 = 초, 피해 = Balance.BossDamage × DamageShare.</summary>
    public sealed class BossPatternDef
    {
        public string Id, Name, SfxKey;
        public BossShape Shape;
        public float Telegraph;      // 예고(붉은 장판) 시간
        public float Length;         // 부채꼴 반경 · 선 길이
        public float Width;          // 선 반폭 · 원 반경
        public float AngleDeg;       // 부채꼴 반각 · 일제사 좌우 각도 · 육방 줄 간격
        public float CenterRadius;   // 육방 파쇄 몸 둘레 원
        public float DamageShare;
    }

    /// <summary>
    /// 1구역 보스 결정 골렘 (기획서 7.1, 계획 M6). 원작 기획 `Docs/Floor1_Boss_Design_KO.md`의 일곱 기술 중 붉은 장판으로 피할 수 있는
    /// 다섯을 새 규칙(1인전)으로 옮김. 수치는 원작 "시제품 시작 기준"을 출발점으로 하고, 몸 반지름(1.4)만큼 길이를 조금 늘림(정함).
    /// 순서는 정해진 차례(망치 → 창 → 일제사 → 융기), 체력 50% 아래(광폭 1)부터 차례 끝에 육방 파쇄가 들어감.
    /// 원작의 갑각 밀치기(위치 변경)·결정 재결합(방어 강화)·암석 후리기는 첫 플레이어블에서 뺌(장판 회피 위주로 단순하게).
    /// </summary>
    public static class CrystalGolem
    {
        public const string Id = "crystal_golem";
        public const string Name = "결정 골렘";

        public const int Hammer = 0, Spear = 1, Volley = 2, Ridges = 3, Shatter = 4;

        public static readonly BossPatternDef[] Patterns =
        {
            // 결정 망치: 앞 부채꼴 내려찍기 (원작 거리 4·90도, 예고 1.15초)
            new BossPatternDef { Id = "hammer", Name = "결정 망치", SfxKey = "SKILL_BossSlam", Shape = BossShape.Cone, Telegraph = 1.15f, Length = 5f, AngleDeg = 45f, DamageShare = 1f },
            // 수정 창: 직선 찌르기 (원작 길이 8·폭 1.5, 예고 1.2초)
            new BossPatternDef { Id = "spear", Name = "수정 창", SfxKey = "SKILL_BossCharge", Shape = BossShape.Line, Telegraph = 1.2f, Length = 9f, Width = 0.75f, DamageShare = 1f },
            // 파편 일제사: 앞·좌우 30도 세 줄 (원작 길이 8·폭 1.1, 예고 1.3초)
            new BossPatternDef { Id = "volley", Name = "파편 일제사", SfxKey = "SKILL_BossCharge", Shape = BossShape.Fan3, Telegraph = 1.3f, Length = 9f, Width = 0.55f, AngleDeg = 30f, DamageShare = 0.8f },
            // 광맥 융기: 플레이어 자리와 그 앞 두 곳에 원 (원작 반경 1.8, 예고 1.4초, 좌표 고정)
            new BossPatternDef { Id = "ridges", Name = "광맥 융기", SfxKey = "SKILL_BossSlam", Shape = BossShape.Points2, Telegraph = 1.4f, Width = 1.8f, DamageShare = 1f },
            // 육방 파쇄(필살기): 몸 둘레 원 + 60도 간격 여섯 줄 (원작 중심 2.4 · 길이 8 · 폭 1.6, 예고 2초)
            new BossPatternDef { Id = "shatter", Name = "육방 파쇄", SfxKey = "SKILL_BossEnrage", Shape = BossShape.Hexa, Telegraph = 2f, Length = 9f, Width = 0.8f, AngleDeg = 60f, CenterRadius = 2.4f, DamageShare = 1.2f },
        };

        /// <summary>정해진 차례(광폭 전). 광폭 1부터는 차례 끝에 Shatter가 붙음.</summary>
        public static readonly int[] Order = { Hammer, Spear, Volley, Ridges };
    }
}
