using Vessel.Core.Skills;
using Vessel.Core.Util;

namespace Vessel.Core.Sim
{
    /// <summary>플레이어(그릇). PrevPos = 직전 틱 위치(View 보간용).</summary>
    public sealed class Player
    {
        public Vec2 Pos, PrevPos, Vel;
        public float Hp, MaxHp;
        public Vec2 Facing = new Vec2(1f, 0f);
        public float IFrames;          // 남은 무적(초) — 맞은 뒤
        public float DodgeTime;        // 남은 구르기(초). 0보다 크면 무적
        public float DodgeCooldown;    // 남은 재사용(초)
        public Vec2 DodgeDir;
        public float MoveSpeed;
        public float PickupRadius;
        public float Weight;
        public float Radius;
        public float HitFlash;
        public bool Carried;           // 회피 버튼에 낀 이동형 스킬로 몸이 날아가는 중(무적, 입력 무시)

        public bool Invulnerable { get { return IFrames > 0f || DodgeTime > 0f || Carried; } }
    }

    public sealed class Enemy
    {
        public int Id;
        public int TypeIndex;
        public Vec2 Pos, PrevPos;
        public float Hp, MaxHp;
        public float Radius, Speed, Weight, ContactDamage, XpMul;
        public float HitFlash;         // 남은 번쩍(초)
        public Vec2 KnockVel;          // 밀쳐 냄 속도(선형 감쇠)
        public float KnockTime;        // 남은 밀쳐 냄(초)
        public float KnockDuration;    // 이번 밀쳐 냄 전체 시간
        public float ContactTimer;     // 다시 때릴 수 있기까지(초)
        public float AttackWindup;     // M7a: 닿은 뒤 공격까지(초, 종류별 EnemyDef.AttackWindup)
        public float AttackCharge;     // M7a: 지금 공격 준비가 찬 정도(초). 떨어지면 0부터 다시
        public int TouchTick;          // M7a: 마지막으로 플레이어에 닿아 있던 틱(이어지는지 보는 데 씀)
        public float SlowShare;        // 0~1
        public float SlowTime;
        public bool IsElite;
        public bool IsBoss;            // M6: 구역 보스(정예·잡몹 규칙에서 빠짐 — 멀어져도 안 옮김, 죽으면 승리)
        // ---- M3: 역할별 행동 ----
        public EnemyRole Role;
        public int State;              // 역할별 상태(돌격: 0 접근 1 준비 2 돌진, 정예: 0 접근 1 예고 중)
        public float StateTimer;       // 지금 상태 남은 시간
        public float ActTimer;         // 다음 행동(돌진·사격·패턴)까지
        public Vec2 Dir;               // 돌진 방향·부채꼴 방향
        public int EliteTier;          // 정예 몇 번째(1·2·3) — 패턴 종류
        public int PatternIndex;
        public bool Small;             // 분열로 생긴 작은 것(다시 안 갈라짐)

        public bool Alive { get { return Hp > 0f; } }
    }

    public enum ProjectilePhase { Out, Orbiting, Returning }

    public sealed class Projectile
    {
        public const int HitMemory = 16;

        public int Id;
        public int Kind;               // 보이는 쪽 힌트: 스킬 번호(Content.SkillCatalog.All), -1 = 불똥
        public int Slot;               // 피해를 셀 스킬 칸(-1 = 없음)
        public SkillParams P;          // 고급 동작 값(없으면 단순 탄)
        public int ColorTier;
        public Vec2 Pos, PrevPos, Vel, Origin;
        public float Radius, Damage, Life, Knockback, Travelled, MaxRange;
        public int PierceLeft;         // -1 = 무한 관통
        public int BounceLeft;         // 적 사이를 튀는 남은 수
        public int WallBounceLeft;
        public float ExplodeRadius;    // 죽을 때 이 반경 폭발(0 = 없음)
        public int SplitCount;         // 터질 때 불똥 수
        public float SplitShare;
        public bool ExplodeAtEnd;
        public bool Homing;
        public bool Hostile;           // 적의 탄(플레이어만 맞음)
        public ProjectilePhase Phase;
        public bool OrbitMode;         // 궤도 칼날·불구슬(수명 무한, 칸 버전이 바뀌면 사라짐)
        public int SlotVersion;
        public float OrbitAngle, OrbitRadius, OrbitSpeed, OrbitAge, OrbitTurned;
        public int OrbitIndex;
        public float RehitTimer;
        public float TrailTimer;
        public readonly int[] HitIds = new int[HitMemory]; // 이미 맞힌 적 id 고리
        public int HitCount;
        public bool Dead;

        public bool AlreadyHit(int enemyId)
        {
            int n = HitCount < HitMemory ? HitCount : HitMemory;
            for (int i = 0; i < n; i++) if (HitIds[i] == enemyId) return true;
            return false;
        }

        public void RememberHit(int enemyId)
        {
            HitIds[HitCount % HitMemory] = enemyId;
            HitCount++;
        }

        public void ForgetHits() { HitCount = 0; }
    }

    public enum PickupKind { Xp, Soul, Ember }

    public sealed class Pickup
    {
        public int Id;
        public PickupKind Kind;
        public int SoulIndex;          // Kind == Soul이면 Content.Souls 번호
        public Vec2 Pos, PrevPos;
        public float Value;
        public bool Attracted;         // 흡수 반경에 들어와 끌려오는 중
        public float PullSpeed;
        public bool Taken;
    }

    /// <summary>장판 종류. 보이는 쪽이 모양을 고르는 데도 씀.</summary>
    public enum FieldKind
    {
        Area,      // 원 안 지속 피해(화살비·불 고리·잔류 불)
        Impact,    // 예고 뒤 한 번 터짐(메테오·회전 베기·착지 충격파·돌기둥) + 여진
        Trap,      // 적이 밟으면 터짐
        Line,      // 선(벤 자국·빛줄기) 지속 피해 또는 늦게 터짐
        Ring,      // 고리가 바깥으로 퍼지며 지나가는 적을 한 번씩
        Crack,     // 금 간 땅(지속 피해)
        Arc,       // M7a: 근거리 베기 — 예고(Delay) 뒤 앞 부채꼴(Dir·HalfAngleDeg·Radius) 안 적에게 한 번, 플레이어를 따라감
    }

    public sealed class Field
    {
        public int Id;
        public FieldKind Kind;
        public int SkillIndex;         // 보이는 쪽 힌트
        public int Slot;
        public int SlotVersion;
        public int ColorTier;
        public SkillParams P;          // 터진 뒤 동작(잔류·불똥·연쇄 …). 없으면 단순
        public Vec2 Pos, B;            // Line이면 Pos→B
        public float Radius, BaseRadius;
        public float Delay;            // 남은 예고(초). 0이 되면 Impact
        public float TotalDelay;
        public float TimeLeft;         // 남은 지속(초)
        public float Duration;         // 전체 지속(보이는 쪽 진행률용)
        public float Dps, TickTimer;
        public float ImpactDamage, Knockback, Pull, SlowShare;
        public bool Follow;            // 플레이어를 따라감
        public bool Persistent;        // 같은 칸의 새 것이 깔리면 지워짐
        public int RepeatsLeft;
        public float RepeatGap;
        public float ExpandFrom, ExpandTo, Age;
        public bool Triggered;         // 덫이 밟힘
        public float PullTime;         // 덫: 끌어당기는 남은 시간
        public int Depth;              // 덫이 낳은 덫·불똥(무한 증식 막기)
        public bool LastOfSeries;      // 연속 회전의 마지막(고리 퍼짐)
        public bool Dead;
        // ---- M3: 적의 붉은 장판 (Telegraph) ----
        public bool Hostile;           // 적이 깐 예고 장판: 플레이어만 맞음, 붉은색
        public Vec2 Dir;               // 부채꼴 방향
        public float HalfAngleDeg;     // 부채꼴 반각(0 = 원)
        public int OwnerId;            // 깐 적 id
        public int OwnerType;          // 깐 적 종류(피격 사건용, M6)
    }

    public enum CloneKind { Dash, Leap }

    /// <summary>혼의 분신 (기획서 4.6): 본체는 그대로, 분신이 날아가 효과를 냄.</summary>
    public sealed class Clone
    {
        public const int HitMemory = 48;

        public int Id;
        public CloneKind Kind;
        public int SkillIndex;
        public int Slot;
        public int ColorTier;
        public SkillParams P;
        public Vec2 Pos, PrevPos, From, To;
        public float Wait;             // 출발 전 기다림
        public float T, Duration;      // 진행(0~1) · 한 구간 시간
        public float Damage, Width;
        public bool Returning;         // 일섬 B: 되돌아오는 구간
        public int HopsLeft;           // 도약 A: 남은 추가 도약
        public bool CarriesPlayer;     // 회피 버튼 장착: 본체가 이 분신을 따라 이동
        public bool IsExtra;           // 추가 분신(또 낳지 않음)
        public readonly int[] HitIds = new int[HitMemory];
        public int HitCount;
        public bool Dead;

        public bool AlreadyHit(int enemyId)
        {
            int n = HitCount < HitMemory ? HitCount : HitMemory;
            for (int i = 0; i < n; i++) if (HitIds[i] == enemyId) return true;
            return false;
        }

        public void RememberHit(int enemyId) { HitIds[HitCount % HitMemory] = enemyId; HitCount++; }
    }

    /// <summary>공터 오브젝트 종류 (기획서 4.10, 첫 플레이어블 2종).</summary>
    public enum MapObjectKind { Fountain, Altar }

    /// <summary>밟으면 즉시 발동하는 오브젝트.</summary>
    public sealed class MapObject
    {
        public MapObjectKind Kind;
        public Vec2 Pos;
        public bool Used;
    }

    /// <summary>기둥·바위 묶음. 원으로 본다.</summary>
    public struct Pillar
    {
        public Vec2 Pos;
        public float Radius;
    }
}
