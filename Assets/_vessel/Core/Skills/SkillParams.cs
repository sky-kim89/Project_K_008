namespace Vessel.Core.Skills
{
    /// <summary>발사 방식 (계획 2장).</summary>
    public enum Emit { Nearest, Fan, Burst, Radial, DensestArea, AroundSelf, Orbit, FollowArea, TrailDrop, CloneDash, CloneLeap, MoveDir, Arc }

    public enum Branch { None, A, B }

    /// <summary>
    /// 한 단계의 "완성된" 값 전부(차이값이 아님). 평범한 데이터 클래스.
    /// 계획 2장의 필드 + 기획서 4.4 표를 담느라 늘린 필드(아래 "추가" 묶음). 0/false = 안 씀.
    /// </summary>
    public sealed class SkillParams
    {
        // ---- 계획 2장 ----
        public Emit Emit;
        public int Count = 1;
        public float SpreadDeg;
        public int BurstCount = 1;
        public float BurstGap;
        public float Damage, Cooldown, Range, Speed, Size;      // Size = 발사체 반지름(검기는 반폭)
        public float Radius;                                    // 폭발·원형 범위
        public int Pierce, Bounce;                              // Pierce -1 = 무한 관통
        public int SplitCount; public float SplitDamageShare;   // 터질 때 사방으로 불똥
        public bool Returns; public bool Homing;
        public float LingerSeconds, LingerRadius, LingerDps;    // 잔류 장판
        public int OrbitCount; public float OrbitRadius;        // 궤도
        public float Knockback, Pull, SlowShare;
        public int Repeats; public float RepeatGap;             // 여진·연속 회전·연속 도약(추가 횟수)
        public string FxKey; public int ColorTier;              // 0 기본, 1 밝은 핵(Lv.3~4), 2 완성(Lv.5)

        // ---- 추가 (기획서 4.4 단계표를 담으려고) ----
        public int BackCount;            // 뒤쪽으로도 쏘는 수(부채꼴)
        public float BackSpreadDeg;
        public bool DistinctTargets;     // 연사 발마다 다른 적(가까운 순)
        public float ParallelGap;        // Count발을 나란히(옆 간격)
        public float BurstGrow;          // 연사 k번째 발 크기 ×(1 + BurstGrow×k)
        public int LastBounce;           // 연사 마지막 발만 적 사이를 튐
        public int WallBounce;           // 맵 가장자리·기둥에서 튕기는 수
        public bool PushAlong;           // 관통한 적을 밀고 감
        public float ReturnGrow = 1f;    // 되돌아올 때 크기 배율
        public bool OrbitBeforeReturn;   // 되돌아오기 전에 몸 주위를 한 바퀴
        public float TrailInterval;      // 지나간 길에 잔류 장판을 이 간격으로
        public float OrbitSpeedDeg = 180f;
        public float OrbitWobble;        // 궤도 반경이 넓어졌다 좁아졌다(±칸)
        public bool OrbitDetach;         // 궤도 구슬이 적에 닿으면 떨어져 터지고 재사용 대기 뒤 다시 생김
        public float RehitInterval = 0.5f; // 궤도·장판이 같은 적을 다시 때리는 간격
        public float Delay;              // 착탄 전 예고(메테오 그림자) / 분신 출발 간격
        public float Duration;           // 장판 지속(화살비) / 분신 이동 시간 / 한 바퀴 시간
        public bool FollowPlayer;        // 장판이 나를 따라다님
        public bool Persistent;          // 재사용 대기마다 새로 깔려 끊기지 않음(상시)
        public float PulseRadius;        // 맥동: 고리가 이 반경까지 퍼짐
        public int PulseCount;           // 맥동 겹 수
        public float ExpandTo;           // 마지막 회전 고리가 퍼져 나가는 반경 / 금이 한 번 더 퍼지는 반경
        public float ScatterRadius;      // 덫을 이 반경 안에 흩뿌림
        public float TrapLife = 10f;
        public float ChainRadius;        // 터질 때 이 안의 다른 통도 연쇄
        public int RespawnTraps;         // 터진 자리에 작은 덫 다시 생김
        public bool PullBeforeBlast;     // 끌어당긴 뒤 폭발
        public float DelayedBurst;       // 벤 선이 이 시간 뒤 한 번 더 터짐
        public bool EndSpin;             // 분신이 끝점에서 회전 베기
        public bool StarPattern;         // 분신들이 별 모양으로 교차
        public int ExtraClonesOnLast;    // 마지막 착지에 분신 추가
        public float CrackSeconds;       // 금 간 땅 지속
        public int CrackSpikes;          // 금에서 돌기둥
        public bool OverlapBlast;        // 원끼리 겹치면 그 자리 폭발
        public float ScreenShake;        // 보이는 쪽 힌트(흔들림 세기)
        public bool ExplodeAtEnd;        // 수명이 끝날 때도 터짐(맞지 않아도)

        // ---- M3: 재능·합성이 얹는 성질 ----
        public int Aftershocks;          // 여진: 범위 착탄점 옆 작은 2차 폭발 수
        public float EchoChance;         // 메아리: 이 확률로 0.4초 뒤 한 번 더
        public float HealPerHit;         // 피안개 선풍: 맞힐 때마다 체력 회복(핏방울)
        public float Breathe;            // 잿불 심장: 장판 반경이 숨 쉬듯 ±비율
        public float DeathBurstRadius;   // 잿불 심장: 이 스킬로 죽은 적이 재가 되어 터짐(반경)
        public bool ExplodeOnHit;        // 혼불 연사: 맞을 때마다 폭발(관통은 그대로)
        public bool ChargeSweep;         // 엄니 질주: 도약 분신이 직선으로 돌진하며 길 위 적을 양옆으로 튕김

        // ---- M7a: 근거리 베기(Emit.Arc) ----
        public float ArcDeg;             // 부채꼴 전체 각(반경 = Radius)
        public int SwingDirs = 1;        // 한 번에 베는 방향 수: 1 앞 / 2 앞·뒤 / 4 사방(차례로)
        public float SwingGap;           // 방향 사이 간격(초)
        public float WaveShare;          // 베기마다 검기가 날아감(피해 = Damage × 이 몫, 0 = 없음). 크기 Size·속도 Speed·사거리 Range·관통 Pierce

        public SkillParams Copy()
        {
            return (SkillParams)MemberwiseClone();
        }
    }
}
