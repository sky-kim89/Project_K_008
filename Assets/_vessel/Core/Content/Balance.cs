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
        public const int MaxFields = 256;                 // M2: 잔류·덫·꼬리 장판이 많아 64 → 256
        public const int MaxPickups = 1024;
        public const int MaxClones = 32;                  // M2: 분신 16 → 32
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

        // ---------- 스킬 (기획서 4.2~4.5, 8.4) ----------
        public const int ActiveSlots = 5;                 // 기본 스킬 포함 (각인으로 6은 M4)
        public const int MaxSlots = 6;
        public const int MaxSkillLevel = 5;
        public const int SkillCountCap = 12;              // 스킬 하나 발사체 최대 12
        public const float SkillOverCapDamage = 0.1f;     // 넘는 1개당 피해 +10%
        public const float SkillStageDamageStep = 0.15f;  // 단계당 피해 +15%
        public const float FieldTick = 0.25f;             // 장판 판정 간격
        public const float TrapArmSeconds = 0.3f;
        public const float HomingTurnDeg = 240f;          // 유도 화구 초당 회전
        public const float HomingSeek = 8f;               // 유도 대상 찾는 거리
        public const float BounceSeek = 6f;               // 튀는 화살이 다음 적을 찾는 거리
        public const float SplitSpeed = 8f;
        public const float SplitLife = 0.45f;
        public const float SplitRadius = 0.15f;
        public const float SplitExplode = 0.7f;
        public const float CloneLeapSeconds = 0.4f;

        // ---------- 필살기 (기획서 3.3·4.2) ----------
        public const float UltimateCooldown = 45f;
        public const int UltimateCardLevel = 20;

        // ---------- 레벨업 카드 (기획서 4.2) ----------
        public const int CardChoices = 3;
        public const float CardWeightUpgrade = 40f;
        public const float CardWeightNewSkill = 25f;
        public const float CardWeightTalent = 20f;
        public const float CardWeightPassive = 15f;
        public const int RerollsPerRun = 2;
        public const float SkipHealShare = 0.15f;
        public const float StatCardMaxHp = 10f;           // 스탯 카드(낼 카드가 없을 때만): 최대 체력 +10 (정함: 원작 "주 스탯 +3"을 이 규칙에 맞게)

        // ---------- M3: 재능·패시브 (기획서 4.1·4.7) ----------
        public const int VesselTalentSlots = 4;           // 그릇 재능 칸
        public const int MaxTalents = 16;                 // 직업 + 그릇 + 계승 전부
        public const int TalentMaxLevel = 3;
        public const float TalentKindWeightJob = 1f;      // 재능 카드 안 종류 가중치 (기획서 4.7)
        public const float TalentKindWeightVessel = 1f;
        public const float TalentKindWeightInherited = 0.5f;
        public const float TalentRarityCommon = 1f;       // (정함) 등급 가중치
        public const float TalentRarityRare = 0.6f;
        public const float TalentRarityLegendary = 0.25f;
        public const int PassiveSlots = 4;                // 패시브 칸 (각인으로 5)
        public const int MaxPassives = 6;
        public const int PassiveMaxLevel = 3;
        public const float MinCooldownShare = 0.2f;       // 재사용은 원래의 20% 아래로 안 내려감 (정함)
        public const float CritBaseMultiplier = 1.5f;     // 치명타 ×1.5 (계획 1.4)
        public const float ExecuteHpShare = 0.3f;         // 마무리 일격: 체력 30% 아래
        public const float EchoDelay = 0.4f;              // 메아리 0.4초 뒤
        public const float AftershockRadiusShare = 0.45f; // 여진: 본 폭발 반경의 45%, 피해 40%, 0.25초 뒤 (정함)
        public const float AftershockDamageShare = 0.4f;
        public const float AftershockDelay = 0.25f;

        // ---------- M3: 영혼 (기획서 4.8) ----------
        public const int SoulSlots = 3;
        public const int MaxSouls = 5;
        public const int SoulMaxLevel = 5;
        public const float SoulDropNormal = 0.004f;       // 일반 0.4% (정예는 100%)
        public const float SoulBurnXpShare = 0.5f;        // 태우면 지금 레벨 필요 경험치의 50% (정함)
        public const float SoulPickupRadiusMul = 3f;      // 영혼·불씨는 흡수 반경 ×3에서 끌려옴 (정함: 놓치지 않게)
        public const int PendingQueue = 16;

        // ---------- M3: 합성 (기획서 4.9) ----------
        public const float FusionFallbackHeal = 0.3f;     // 맞는 합성이 없으면 스킬 강화 1 + HP 30%
        public const int FusionOfferMax = 3;
        public const int DeathBurstQueue = 128;

        // ---------- M3: 정예 (기획서 3.2·7.2, 계획 M3) ----------
        public const float EliteHpMul = 30f;              // 체력 ×30
        public const float EliteTelegraph = 1.2f;         // 붉은 장판 예고 1.2초
        public const float ElitePatternGap = 3.5f;        // 패턴 사이 (정함)
        public const float EliteFirstPattern = 2.5f;      // 등장 후 첫 패턴까지 (정함)
        public const float EliteCircleRadius = 3.2f;      // 원형 (정함)
        public const float EliteConeRadius = 6f;          // 부채꼴 반경·반각 (정함)
        public const float EliteConeHalfDeg = 45f;
        public const float EliteSlamDamage = 25f;         // 1구역 기준 (정함)
        public const int EliteEscorts = 8;                // 정예 2 호위 무리 (정함)
        public const float TelegraphLinger = 0.3f;        // 터진 뒤 보이는 시간

        // ---------- M3: 역할별 행동 (기획서 7.2, 계획 M3) ----------
        public const float ChargeTrigger = 7f;            // 멧돼지: 이 거리 안이면 돌진 준비
        public const float ChargeWindup = 0.6f;           // 멈춤 + 예고선
        public const float ChargeDash = 0.55f;            // 돌진 시간
        public const float ChargeSpeedMul = 3.5f;
        public const float ChargeRest = 3f;               // 다음 돌진까지
        public const float RangedKeepMin = 5.5f;          // 공허의 눈: 이 거리 안이면 물러남
        public const float RangedKeepMax = 8f;            // 이보다 멀면 다가옴
        public const float RangedShotGap = 3f;
        public const float RangedShotSpeed = 4f;          // 탄은 느림
        public const float RangedShotRadius = 0.25f;
        public const float RangedShotLife = 4f;
        public const float ChaseFlank = 3f;               // 그림자 늑대: 4칸보다 멀면 옆으로 3칸 비껴 들어옴
        public const int SplitChildren = 2;               // 분열형: 죽으면 작은 것 둘
        public const float SplitChildHpShare = 0.4f;
        public const int SiegeCount = 24;                 // 포위 물결: 원형으로 24마리 (정함)
        public const float SiegeRadius = 11f;

        // ---------- M3: 공터 오브젝트 (기획서 4.10) ----------
        public const int MaxMapObjects = 8;
        public const float ObjectTouchRadius = 1.2f;
        public const float AltarSeconds = 60f;            // 경험의 제단 60초 ×1.5
        public const float AltarXpMul = 1.5f;

        // ---------- 부활(각인 질긴 혼, 첫 플레이어블 밖) ----------
        public const float RevivalHpShare = 0.5f;
        public const float RevivalIFrames = 2f;

        // ---------- M4: 판 밖 (기획서 5장·8.5·8.6) ----------
        public const float EmberPerKill = 1f / 20f;       // 혼불 = (처치 ÷ 20 + 분 × 5 + 보스 100) × 구역 × 승리
        public const float EmberPerMinute = 5f;
        public const float EmberBoss = 100f;
        public const float EmberZoneStep = 0.25f;         // ×(1 + 0.25 × (구역 − 1))
        public const float EmberWinMul = 1.5f;
        public const int RebirthMaxStage = 60;
        public const int PastLifeReincarnations = 5;      // 전생의 기억(기본 스킬 Lv.2 시작)
        public const int MasteryBossKills = 3;            // 숙달 = 그 직업으로 구역 보스 3번
        public const int PlayableZones = 1;               // 첫 플레이어블: 1구역만 (기획서 10.1)
        public const int MaxZones = 10;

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
