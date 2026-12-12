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

        public bool Invulnerable { get { return IFrames > 0f || DodgeTime > 0f; } }
    }

    public sealed class Enemy
    {
        public int Id;
        public int TypeIndex;
        public Vec2 Pos, PrevPos;
        public float Hp, MaxHp;
        public float Radius, Speed, Weight, ContactDamage, XpMul;
        public float HitFlash;         // 남은 번쩍(초)
        public Vec2 KnockVel;          // 밀쳐 냄 속도(감쇠)
        public float KnockTime;        // 남은 밀쳐 냄(초)
        public float ContactTimer;     // 다시 때릴 수 있기까지(초)
        public bool IsElite;

        public bool Alive { get { return Hp > 0f; } }
    }

    public sealed class Projectile
    {
        public const int HitMemory = 8;

        public int Id;
        public int Kind;               // 보이는 쪽 힌트(0 = 기본 공격)
        public Vec2 Pos, PrevPos, Vel;
        public float Radius, Damage, Life, Knockback;
        public int PierceLeft;         // -1 = 무한 관통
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
    }

    public enum PickupKind { Xp }

    public sealed class Pickup
    {
        public int Id;
        public PickupKind Kind;
        public Vec2 Pos, PrevPos;
        public float Value;
        public bool Attracted;         // 흡수 반경에 들어와 끌려오는 중
        public float PullSpeed;
        public bool Taken;
    }

    /// <summary>잔류 장판 (M2에서 채움).</summary>
    public sealed class Field
    {
        public int Id;
        public Vec2 Pos;
        public float Radius, TimeLeft, Dps;
    }

    /// <summary>혼의 분신 (M2에서 채움).</summary>
    public sealed class Clone
    {
        public int Id;
        public Vec2 Pos, PrevPos, From, To;
        public float TimeLeft;
    }

    /// <summary>기둥·바위 묶음. 원으로 본다.</summary>
    public struct Pillar
    {
        public Vec2 Pos;
        public float Radius;
    }
}
