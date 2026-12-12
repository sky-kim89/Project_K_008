using Vessel.Core.Content;
using Vessel.Core.Util;

namespace Vessel.Core.Sim
{
    public enum RunPhase { Playing, ChoosingCard, ChoosingSoul, ChoosingFusion, BossIntro, Ended }

    public enum RunEndReason { None, Died, TimeUp }

    /// <summary>
    /// 판 하나의 상태 전부 (계획 1.2). 스킬 칸·카드 대기열은 M2에서 추가.
    /// </summary>
    public sealed class RunState
    {
        public readonly RunConfig Config;

        public RunPhase Phase = RunPhase.Playing;
        public RunEndReason EndReason = RunEndReason.None;
        public int Tick;
        public float TimeSeconds;
        public int Kills;
        public int TotalSpawned;
        public float Xp;               // 이번 판 누적 경험치 (레벨업 처리는 M2)
        public int Level = 1;
        public float DamageTaken;
        public float DamageDealt;

        public readonly Player Player = new Player();
        public readonly Pool<Enemy> Enemies = new Pool<Enemy>(Balance.MaxEnemies);
        public readonly Pool<Projectile> Projectiles = new Pool<Projectile>(Balance.MaxProjectiles);
        public readonly Pool<Field> Fields = new Pool<Field>(Balance.MaxFields);
        public readonly Pool<Pickup> Pickups = new Pool<Pickup>(Balance.MaxPickups);
        public readonly Pool<Clone> Clones = new Pool<Clone>(Balance.MaxClones);
        public Pillar[] Pillars = new Pillar[0];

        public readonly SimEvents Events = new SimEvents(Balance.EventCapacity);
        public readonly SpatialGrid Grid = new SpatialGrid();
        public readonly PickupGrid PickupGrid = new PickupGrid();

        public readonly Rng SpawnRng, CardRng, DropRng, CombatRng;

        public float SpawnAccumulator;
        public int SeparationPass;      // 밀어내기 후보 시작 자리 돌리기용
        public readonly float[] SpawnWeights = new float[Zone1Timeline.Entries.Length]; // 스폰 종류 뽑기용 재사용 배열
        public readonly int[] QueryScratch = new int[128];  // 격자 질의 결과 재사용 배열
        public float BasicAttackCooldown;
        int nextId = 1;

        public RunState(RunConfig config)
        {
            Config = config;
            var root = new Rng(config.Seed);
            SpawnRng = root.Fork(1);
            CardRng = root.Fork(2);
            DropRng = root.Fork(3);
            CombatRng = root.Fork(4);
        }

        public int NextId() { return nextId++; }

        public float Minutes { get { return TimeSeconds / 60f; } }

        /// <summary>카메라 가운데 = 플레이어 위치를 맵 안쪽으로 자른 것 (기획서 12.5 "가장자리에서 멈춤").</summary>
        public Vec2 ViewCenter
        {
            get
            {
                return new Vec2(
                    MathX.Clamp(Player.Pos.X, Balance.ViewHalfWidth, Balance.MapSize - Balance.ViewHalfWidth),
                    MathX.Clamp(Player.Pos.Y, Balance.ViewHalfHeight, Balance.MapSize - Balance.ViewHalfHeight));
            }
        }

        /// <summary>결정론 비교용 요약: Rng 상태 4개를 섞은 값.</summary>
        public ulong RngFingerprint
        {
            get { return SpawnRng.State ^ (CardRng.State * 3UL) ^ (DropRng.State * 5UL) ^ (CombatRng.State * 7UL); }
        }
    }
}
