using Vessel.Core.Content;
using Vessel.Core.Growth;
using Vessel.Core.Skills;
using Vessel.Core.Util;

namespace Vessel.Core.Sim
{
    public enum RunPhase { Playing, ChoosingCard, ChoosingSoul, ChoosingFusion, BossIntro, Ended }

    public enum RunEndReason { None, Died, TimeUp }

    /// <summary>판 하나의 상태 전부 (계획 1.2).</summary>
    public sealed class RunState
    {
        /// <summary>필살기의 칸 번호(피해 집계·사건용). 액티브 칸은 0 ~ MaxSlots−1.</summary>
        public const int UltimateSlot = Balance.MaxSlots;

        public readonly RunConfig Config;
        public readonly JobDef Job;

        public RunPhase Phase = RunPhase.Playing;
        public RunEndReason EndReason = RunEndReason.None;
        public int Tick;
        public float TimeSeconds;
        public int Kills;
        public int TotalSpawned;
        public float Xp;               // 이번 레벨 안에서 모은 경험치
        public float TotalXp;          // 판 전체 누적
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

        // ---- 스킬·카드 (M2) ----
        public readonly SkillRuntime[] Slots = new SkillRuntime[Balance.MaxSlots];
        public readonly SkillRuntime Ultimate = new SkillRuntime();
        public int ActiveSlotLimit = Balance.ActiveSlots;
        public int DodgeSkillSlot = -1;                 // 회피 버튼에 낀 이동형 스킬 칸(-1 = 구르기)
        public readonly Card[] Offer = new Card[4];
        public int OfferCount;
        public int PendingLevelUps;
        public int RerollsLeft = Balance.RerollsPerRun;

        public readonly SimEvents Events = new SimEvents(Balance.EventCapacity);
        public readonly SpatialGrid Grid = new SpatialGrid();
        public readonly PickupGrid PickupGrid = new PickupGrid();

        public readonly Rng SpawnRng, CardRng, DropRng, CombatRng;

        public float SpawnAccumulator;
        public int SeparationPass;      // 밀어내기 후보 시작 자리 돌리기용

        // ---- 재사용 배열(틱 안 할당 없음) ----
        public readonly float[] SpawnWeights = new float[Zone1Timeline.Entries.Length];
        public readonly int[] QueryScratch = new int[Balance.MaxEnemies];    // 발사체 맞음·접촉
        public readonly int[] ExplodeScratch = new int[Balance.MaxEnemies];  // 폭발
        public readonly int[] AreaScratch = new int[Balance.MaxEnemies];     // 장판
        public readonly int[] CloneScratch = new int[Balance.MaxEnemies];    // 분신
        public readonly int[] TargetScratch = new int[16];
        public readonly float[] TargetDistScratch = new float[16];
        public readonly Vec2[] SpotScratch = new Vec2[16];
        public readonly int[] CellScratch = new int[SpatialGrid.CellCount];
        public readonly int[] CellScoreScratch = new int[SpatialGrid.CellCount];
        public readonly bool[] OrbitScratch = new bool[16];
        public readonly int[] UpgradeCandidates = new int[Balance.MaxSlots];
        public readonly SkillDef[] NewSkillCandidates = new SkillDef[16];

        int nextId = 1;

        public RunState(RunConfig config)
        {
            Config = config;
            Job = Jobs.Get(config.JobId);
            var root = new Rng(config.Seed);
            SpawnRng = root.Fork(1);
            CardRng = root.Fork(2);
            DropRng = root.Fork(3);
            CombatRng = root.Fork(4);
            for (int i = 0; i < Slots.Length; i++) Slots[i] = new SkillRuntime();
            for (int i = 0; i < Offer.Length; i++) Offer[i] = new Card();
        }

        public int NextId() { return nextId++; }

        public float Minutes { get { return TimeSeconds / 60f; } }

        /// <summary>지금 고르고 있는 카드가 몇 레벨 카드인지(레벨업이 쌓였으면 앞의 것부터).</summary>
        public int CardLevel { get { return Level - PendingLevelUps + 1; } }

        public SkillRuntime SlotAt(int i)
        {
            if (i >= 0 && i < Slots.Length) return Slots[i];
            return i == UltimateSlot ? Ultimate : null;
        }

        public int FindSlot(SkillDef def)
        {
            for (int i = 0; i < Slots.Length; i++) if (Slots[i].Def == def) return i;
            return -1;
        }

        public int FreeSlot()
        {
            for (int i = 0; i < ActiveSlotLimit; i++) if (Slots[i].IsEmpty) return i;
            return -1;
        }

        public int ActiveCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < Slots.Length; i++) if (!Slots[i].IsEmpty) n++;
                return n;
            }
        }

        /// <summary>칸에 스킬을 넣음(레벨·갈래 지정).</summary>
        public void Learn(int slot, SkillDef def, int level, Branch branch)
        {
            SkillRuntime rt = Slots[slot];
            rt.Clear();
            rt.Def = def;
            rt.Level = level;
            rt.Branch = branch;
            rt.Current = SkillResolver.Resolve(def, level, branch);
        }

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
