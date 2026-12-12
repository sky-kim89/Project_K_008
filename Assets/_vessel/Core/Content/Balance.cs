namespace Vessel.Core.Content
{
    /// <summary>
    /// 수치는 전부 여기 한 곳에 둔다 (계획 1.4, 기획서 8장).
    /// "(정함)" = 기획서에 값이 없어 M1에서 가장 단순하게 정한 것. 숫자 맞추기는 M6.
    /// </summary>
    public static class Balance
    {
        // ---------- 시간·맵 ----------
        public const float Dt = 1f / 30f;                 // 고정 틱
        public const int TicksPerSecond = 30;
        public const float MapSize = 64f;                 // 64×64칸, 원점 왼쪽 아래 (기획서 3.1)
        public const float MapEdgeMargin = 0.5f;          // 영혼 안개 벽 두께 — 이 안쪽까지만 움직임 (기획서 12.9)
        public const float RunDurationSeconds = 720f;     // 12분

        // ---------- 엔티티 상한 (계획 1.2) ----------
        public const int MaxEnemies = 400;
        public const int MaxProjectiles = 512;
        public const int MaxFields = 64;
        public const int MaxPickups = 1024;
        public const int MaxClones = 16;
        public const int EnemyCap = 150;                  // 동시 상한(첫 플레이어블, 기획서 8.2)
        public const int EventCapacity = 2048;            // 틱당 사건 고리 버퍼

        // ---------- 카메라(스폰 "화면 밖" 판정에 씀, 기획서 12.5) ----------
        public const float ViewHalfHeight = 8.5f;         // 세로 17칸
        public const float ViewHalfWidth = 15f;           // 가로 30칸

        // ---------- 공간 격자 (계획 1.3) ----------
        public const float GridCell = 2f;                 // 32×32칸
        public const int GridSide = 32;
        public const float GridMaxEnemyRadius = 1.5f;     // 질의 때 칸을 넓혀 볼 여유(가장 큰 적 반지름 이상)
        public const int SeparationMaxNeighbors = 6;      // 밀어내기에서 한 적이 반영할 겹친 이웃 수
        public const int SeparationMaxScan = 32;          // 밀어내기에서 한 적이 훑을 후보 수
        public const float SeparationStrength = 0.5f;     // 겹친 만큼의 몇 배를 한 틱에 밀어낼지
        public const float SeparationMaxStep = 0.25f;     // 한 틱 최대 밀림(칸)
        public const float PickupGridCell = 4f;           // 구슬 격자 16×16칸
        public const int PickupGridSide = 16;

        // ---------- 플레이어 (정함: 기획서에 값 없음) ----------
        public const float PlayerMaxHp = 100f;
        public const float PlayerSpeed = 5f;              // 칸/초
        public const float PlayerRadius = 0.4f;
        public const float PlayerWeight = 1f;
        public const float PlayerPickupRadius = 1.5f;     // 이 안의 구슬이 끌려옴
        public const float PickupCollectRadius = 0.5f;    // 이 안이면 주움
        public const float PickupPullSpeed = 10f;         // 끌려오는 구슬 속도(칸/초)
        public const float PickupPullAccel = 30f;

        // ---------- 구르기 (기획서 3.3: 재사용 4초) ----------
        public const float DodgeDuration = 0.25f;
        public const float DodgeSpeedMul = 3f;
        public const float DodgeCooldown = 4f;

        // ---------- 접촉 피해 (계획 1.4) ----------
        public const float ContactInterval = 0.5f;        // 한 적이 다시 때리기까지
        public const float PlayerHitIFrames = 0.5f;       // 맞은 뒤 무적

        // ---------- 적 성장 (기획서 8.2·8.3) ----------
        public const float EnemyHpPerMinute = 0.25f;
        public const float EnemyHpPerMinuteSq = 0.02f;
        public const float ZoneMultiplier = 1.35f;        // 구역 배율 ×1.35^(구역−1) [정함]
        public const float BasicEnemySpeedShare = 0.7f;   // 기본 적 속도 = 플레이어의 70%

        // ---------- 스폰 (기획서 8.2, 12.9) ----------
        public const float SpawnBasePerSecond = 1.0f;
        public const float SpawnPerSecondPerMinute = 0.45f;
        public const float SpawnRingMin = 2f;             // 화면 밖 2~4칸
        public const float SpawnRingMax = 4f;
        public const float FarRecycleDistance = 40f;      // 이보다 멀어진 잡몹은 다시 화면 밖 고리로 옮김

        // ---------- 경험치 (기획서 8.1) ----------
        public const float OrbBaseValue = 1f;
        public const float OrbValuePerMinute = 0.25f;
        public const float EliteOrbMul = 40f;
        public const int PickupMergeThreshold = 400;      // 넘으면 같은 칸끼리 합침 (기획서 12.9)

        // ---------- 밀쳐 냄 (계획 1.4) ----------
        public const float KnockbackSeconds = 0.2f;

        // ---------- 피격 번쩍 (기획서 12.6) ----------
        public const float EnemyHitFlash = 0.05f;

        // ---------- 임시 기본 공격 (M1 전용, M2에서 스킬 체계로 바뀜) ----------
        public const float BasicAttackDamage = 10f;
        public const float BasicAttackCooldown = 1f;
        public const float BasicAttackRange = 9f;
        public const float BasicAttackSpeed = 12f;
        public const float BasicAttackRadius = 0.25f;
        public const float BasicAttackKnockback = 0.6f;   // 칸(내 몸무게÷적 몸무게를 곱함)

        // ---------- 기둥 (기획서 3.1: 6~10곳) ----------
        public const int PillarCountMin = 6;
        public const int PillarCountMax = 10;
        public const float PillarRadiusMin = 0.8f;
        public const float PillarRadiusMax = 1.6f;
        public const float PillarClearCenter = 10f;       // 시작 지점 주변은 비움
        public const float PillarEdgeMargin = 5f;

        // ---------- 식 ----------
        public static float Minutes(float seconds) { return seconds / 60f; }

        public static float SpawnPerSecond(float minutes) { return SpawnBasePerSecond + SpawnPerSecondPerMinute * minutes; }

        public static float EnemyHpScale(float minutes) { return 1f + EnemyHpPerMinute * minutes + EnemyHpPerMinuteSq * minutes * minutes; }

        public static float ZoneScale(int zone)
        {
            float s = 1f;
            for (int i = 1; i < zone; i++) s *= ZoneMultiplier;
            return s;
        }

        public static float OrbValue(float minutes) { return OrbBaseValue + OrbValuePerMinute * minutes; }

        /// <summary>L → L+1 필요 경험치 = round(5 + 3L + 0.4L²).</summary>
        public static int XpToNext(int level) { return Util.MathX.RoundToInt(5f + 3f * level + 0.4f * level * level); }
    }
}
