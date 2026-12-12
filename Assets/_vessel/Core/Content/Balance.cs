namespace Vessel.Core.Content
{
    /// <summary>
    /// 수치는 전부 여기 한 곳에 둔다 (계획 1.4, 기획서 8장).
    /// "(정함)" = 기획서에 값이 없어 M1에서 가장 단순하게 정한 것.
    /// M6 숫자 맞추기(봇 `--meta 50 1 All`)로 기획서 값에서 바꾼 것: 적 체력 m² 계수 0.02 → 0.14, 초당 스폰 분당 0.45 → 0.6,
    /// 구슬 분당 0.25 → 0.05, 필요 경험치 L² 0.4 → 0.5, 일반 영혼 0.4% → 0.2%. 정예 체력은 기획서 곡선 그대로(EliteHpScale).
    /// 이유와 전후 숫자는 README "M6에서 정한 것".
    /// M7b(하늘 2026-12-13 06:15 "피해를 높여서 어렵게 하는 게 아닌 적 체력을 높여서 어렵게 해야지. 처음부터 1방에 적을 죽이면 어째"):
    /// 접촉 피해 ×1.5 → ×1.0, 잡몹 체력 ×2.5(Enemies) + 분당 0.25 → 0.3, 스폰 시작 1.0 → 0.8, 구슬 1 → 2, 필요 경험치 L² 0.5 → 0.75,
    /// 일반 영혼 0.2% → 0.3%, 정예 ×30 → ×40, 보스 16,000 → 20,000. 전후 숫자는 README "M7b 밸런스".
    /// </summary>
    public static class Balance
    {
        // ---------- 시간·맵 ----------
        public const float Dt = 1f / 30f;                 // 고정 틱
        public const int TicksPerSecond = 30;
        public const float MapSize = 64f;                 // 64×64칸, 원점 왼쪽 아래 (기획서 3.1)
        public const float MapEdgeMargin = 0.5f;          // 영혼 안개 벽 두께 — 이 안쪽까지만 움직임 (기획서 12.9)
        public const float RunDurationSeconds = 720f;     // 12분 잡몹 시간 → 12:00 보스 (기획서 3.2)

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
        public const float ContactDamageMul = 1.0f;       // M7a ×1.5 → M7b ×1.0: 난이도는 피해가 아니라 적 체력으로(하늘 2026-12-13 06:15)
        public const float AfterChoiceIFrames = 1f;       // M7a: 카드·영혼·합성 창이 닫힌 직후 무적(하늘 2026-12-13 "카드 선택하고 잠깐 무적")

        // ---------- 적 성장 (기획서 8.2·8.3) ----------
        public const float EnemyHpPerMinute = 0.3f;      // M7b 0.25 → 0.3. 잡몹 기본 체력도 ×2.5(Enemies)라 분당 느는 체력은 초록 슬라임 +2.5 → +7.5
        public const float EnemyHpPerMinuteSq = 0.14f;    // 기획서 0.02 → M6 0.14 (12분 ×6.9 → ×24, 후반만 단단하게). M7b: 12분 초록 슬라임 242 → 619
        public const float ZoneMultiplier = 1.35f;        // 구역 배율 ×1.35^(구역−1) [정함]
        public const float BasicEnemySpeedShare = 0.7f;   // 기본 적 속도 = 플레이어의 70%

        // ---------- 스폰 (기획서 8.2, 12.9) ----------
        public const float SpawnBasePerSecond = 0.8f;     // M7b 1.0 → 0.8: 적이 2~3방이라 시작 무리를 조금 줄임(12분은 8.2 → 8.0마리/초로 거의 그대로)
        public const float SpawnPerSecondPerMinute = 0.6f; // 기획서 0.45 → M6 0.6 (12분 6.4 → 8.2마리/초)
        public const float SpawnRingMin = 2f;             // 화면 밖 2~4칸
        public const float SpawnRingMax = 4f;
        public const float FarRecycleDistance = 40f;      // 이보다 멀어진 잡몹은 다시 화면 밖 고리로 옮김

        // ---------- 경험치 (기획서 8.1) ----------
        public const float XpBase = 5f;                   // 필요 경험치 = round(5 + 3L + k·L²)
        public const float XpPerLevel = 3f;
        public const float XpPerLevelSq = 0.75f;          // 기획서 0.4 → M6 0.5 → M7b 0.75 (구슬 값을 올려서 12분 레벨 약 30에 다시 맞춤)
        public const float OrbBaseValue = 2f;             // M7b 1 → 2: 적이 2~3방이라 한 마리 값을 올림(초반 레벨 속도는 M7a와 비슷)
        public const float OrbValuePerMinute = 0.05f;     // 기획서 0.25 → M6 0.05 (스폰이 늘어 후반 경험치가 넘쳐서, 12분 레벨 약 40 → 31)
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
        public const float SlashShowSeconds = 0.2f;       // M7a: 베기 한 번이 휘두른 뒤 보이는 시간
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
        public const float CardWeightFusionMaterial = 3f; // M6: 같은 종류 안에서 합성 재료 카드는 ×3, 짝을 이미 가졌으면 ×8 (판당 합성 1~2회 목표)
        public const float CardWeightFusionPair = 8f;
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
        public const float SoulDropNormal = 0.003f;       // 일반 0.3% (정예는 100%). 기획서 0.4% → M6 0.2% → M7b 0.3%: 처치가 줄어 판당 영혼 약 12에 다시 맞춤
        public const float SoulBurnXpShare = 0.5f;        // 태우면 지금 레벨 필요 경험치의 50% (정함)
        public const float SoulPickupRadiusMul = 3f;      // 영혼·불씨는 흡수 반경 ×3에서 끌려옴 (정함: 놓치지 않게)
        public const int PendingQueue = 16;

        // ---------- M3: 합성 (기획서 4.9) ----------
        public const float FusionFallbackHeal = 0.3f;     // 맞는 합성이 없으면 스킬 강화 1 + HP 30%
        public const int FusionOfferMax = 3;
        public const int DeathBurstQueue = 128;

        // ---------- M3: 정예 (기획서 3.2·7.2, 계획 M3) ----------
        public const float EliteHpMul = 40f;              // 체력 ×40 (M7b ×30 → ×40, 곡선은 EliteHpScale — 기획서 8.2 그대로). 더 올리면 정예를 못 잡아 합성이 줆
        public const float EliteHpPerMinute = 0.25f;      // M6: 잡몹 곡선을 가파르게 바꾸면서 정예는 기획서 곡선(1 + 0.25m + 0.02m²)에 남김
        public const float EliteHpPerMinuteSq = 0.02f;    //     — 정예가 너무 단단해 불씨(합성)가 안 나와서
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

        // ---------- M6: 구역 보스 결정 골렘 (기획서 3.2·7.1, 계획 M6, 원작 Docs/Floor1_Boss_Design_KO.md) ----------
        public const float BossSpawnSeconds = RunDurationSeconds; // 12:00 잡몹 스폰 멈춤 → 보스
        public const float BossIntroSeconds = 1.5f;       // S12 이름 띠 동안 판이 멈춤
        public const float BossTimeLimit = 180f;          // 제한 3분, 넘기면 광폭 2단 (기획서 3.2)
        public const float BossHardLimit = 360f;          // 보스 등장 뒤 6분이면 판 끝(패배, 시간 초과) — 봇·무한 판 막기 (정함)
        public const float BossHp = 20000f;               // 1구역 기준(× 구역 배율). M7b 16,000 → 20,000: 봇 처치 시간 궁수·화염 약 0:35~1:05, 검사 약 2:15~3:45 (정함)
        public const float BossSpeedShare = 0.5f;         // 플레이어 속도의 50%
        public const float BossRadius = 1.4f;             // GridMaxEnemyRadius(1.5) 안
        public const float BossWeight = 30f;              // 거의 안 밀림
        public const float BossContactDamage = 15f;
        public const float BossContactWindup = 0.2f;      // M7a: 원작 CrystalGolemSwipe 선딜(1.0초 × 0.2)
        public const float BossDamage = 30f;              // 패턴 한 번(1구역). 일제사 ×0.8 · 육방 파쇄 ×1.2 (정함)
        public const float BossFirstPattern = 2f;         // 등장(이름 띠 뒤) → 첫 패턴
        public const float BossPatternGap = 1.6f;         // 타격 → 다음 패턴 시작까지(회복 + 걷기)
        public const float BossReach = 10f;               // 이 거리 안이면 패턴, 밖이면 걸어옴
        public const float BossEnrageHpShare = 0.5f;      // 광폭 1: 체력 50% 이하 — 예고 20% 단축 + 육방 파쇄가 순서에 들어옴
        public const float BossEnrageTelegraphMul = 0.8f;
        public const float BossEnrage2GapMul = 0.6f;      // 광폭 2(3분 넘김): 간격 ×0.6 · 피해 ×1.5 · 속도 ×1.3 (정함)
        public const float BossEnrage2DamageMul = 1.5f;
        public const float BossEnrage2SpeedMul = 1.3f;
        public const float FinalWaveFrom = 630f;          // 10:30 최종 물결: 30초 동안 스폰 ×1.5 (기획서 3.2)
        public const float FinalWaveSeconds = 30f;
        public const float FinalWaveMul = 1.5f;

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

        /// <summary>정예 체력 곡선(기획서 8.2 식 그대로). 잡몹은 EnemyHpScale.</summary>
        public static float EliteHpScale(float minutes) { return 1f + EliteHpPerMinute * minutes + EliteHpPerMinuteSq * minutes * minutes; }

        public static float ZoneScale(int zone)
        {
            float s = 1f;
            for (int i = 1; i < zone; i++) s *= ZoneMultiplier;
            return s;
        }

        public static float OrbValue(float minutes) { return OrbBaseValue + OrbValuePerMinute * minutes; }

        /// <summary>L → L+1 필요 경험치 = round(5 + 3L + XpPerLevelSq·L²). 기획서 8.1은 0.4 (M6에서 바꿈 — 위 상수).</summary>
        public static int XpToNext(int level) { return Util.MathX.RoundToInt(XpBase + XpPerLevel * level + XpPerLevelSq * level * level); }
    }
}
