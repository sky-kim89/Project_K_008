using System.Collections.Generic;
using Vessel.Core.Content;
using Vessel.Core.Growth;
using Vessel.Core.Skills;
using Vessel.Core.Util;

namespace Vessel.Core.Sim
{
    public enum RunPhase { Playing, ChoosingCard, ChoosingSoul, ChoosingFusion, BossIntro, Ended }

    /// <summary>판 끝 이유. Won = 구역 보스 처치(승리, M6). TimeUp = 시간 제한(보스를 못 잡음 — 패배).</summary>
    public enum RunEndReason { None, Died, TimeUp, GaveUp, Won }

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

        // ---- M3: 재능·패시브·영혼·합성 ----
        public readonly OwnedTalent[] Talents = new OwnedTalent[Balance.MaxTalents];
        public int TalentCount;
        public readonly OwnedPassive[] Passives = new OwnedPassive[Balance.MaxPassives];
        public int PassiveCount;
        public int PassiveSlotLimit = Balance.PassiveSlots;
        public readonly OwnedSoul[] Souls = new OwnedSoul[Balance.MaxSouls];
        public int SoulCount;
        public int SoulSlotLimit = Balance.SoulSlots;
        public int LegendaryTaken;
        /// <summary>지금 걸린 수정치 전부(재능·패시브·영혼·각인). Build.Refresh가 채움 — 스킬 해석에 씀.</summary>
        public readonly List<Modifier> Mods = new List<Modifier>(64);
        public float CritChance, CritDamage, ExecuteBonus, KillHeal, XpMul = 1f;
        public float BonusMaxHp;                        // 스탯 카드로 얻은 최대 체력(다시 계산해도 남게)
        public float BodyScale = 1f;                    // 영혼으로 바뀐 키(보이는 쪽 크기)
        public string LookKey = "";                     // 마지막에 담은 영혼 외형(보이는 쪽 색, M5에서 부품 교체)
        public int SealsLeft, HoldsLeft, ExtraCards;
        public readonly Card Held = new Card();         // 보류한 카드(다음 레벨업에 다시 나옴)
        public bool HasHeld;
        public readonly string[] Sealed = new string[32];
        public int SealedCount;
        public readonly int[] PendingSouls = new int[Balance.PendingQueue]; // 주운 영혼(Content.Souls 번호) 대기열
        public int PendingSoulCount;
        public int PendingEmbers;                       // 주운 영혼로 불씨
        public readonly FusionOption[] FusionOffer = new FusionOption[Balance.FusionOfferMax];
        public int FusionOfferCount;
        public readonly List<FusionDef> FusionsDone = new List<FusionDef>();
        public readonly List<string> SoulsTaken = new List<string>(); // 담은 영혼 id(같은 영혼 재흡수도 한 번씩)
        public readonly bool[] ConsumedSkills;          // 합성 재료로 쓴 스킬(다시 새 스킬로 안 나옴), SkillDef.Index
        public int EliteKills, EliteWave, OrbsTaken, CloneKills, SoulsDropped, EmbersDropped, WaveIndex;
        public float XpBoostLeft;                       // 경험의 제단
        public int SpecialPickups;                      // 땅에 있는 영혼·불씨 수
        public readonly int[] KillsByType = new int[Content.Enemies.Count]; // 도감·결과용(M4)
        public int RevivesLeft;
        // ---- M6: 구역 보스 ----
        public int BossId;                              // 0 = 아직 안 나옴
        public bool BossKilled;
        public float BossSpawnTime = -1f, BossKillTime = -1f;
        public int BossEnrage;                          // 0 · 1(체력 50%) · 2(제한 3분 넘김)
        public int BossIntroTicks;                      // Phase = BossIntro 남은 틱
        public readonly MapObject[] Objects = new MapObject[Balance.MaxMapObjects];
        public int ObjectCount;
        // 잿불 심장: 이 틱에 죽은 적의 재 터짐 대기열(중첩 폭발 대신 틱 안에서 차례로)
        public readonly Vec2[] BurstPos = new Vec2[Balance.DeathBurstQueue];
        public readonly float[] BurstRadius = new float[Balance.DeathBurstQueue];
        public readonly float[] BurstDamage = new float[Balance.DeathBurstQueue];
        public readonly int[] BurstSlot = new int[Balance.DeathBurstQueue];
        public int BurstCount;
        public readonly TalentDef[] TalentCandidates = new TalentDef[32];
        public readonly float[] TalentWeights = new float[32];
        public readonly PassiveDef[] PassiveCandidates = new PassiveDef[16];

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
        public readonly float[] PickWeights = new float[16];              // 카드 종류 안 후보 가중치(합성 재료 우대, M6)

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
            for (int i = 0; i < Talents.Length; i++) Talents[i] = new OwnedTalent();
            for (int i = 0; i < Passives.Length; i++) Passives[i] = new OwnedPassive();
            for (int i = 0; i < Souls.Length; i++) Souls[i] = new OwnedSoul();
            for (int i = 0; i < FusionOffer.Length; i++) FusionOffer[i] = new FusionOption();
            for (int i = 0; i < Objects.Length; i++) Objects[i] = new MapObject();
            ConsumedSkills = new bool[SkillCatalog.All.Length];
            MetaBonuses mb = config.MetaBonuses;
            ActiveSlotLimit = MathX.Min(Balance.MaxSlots, Balance.ActiveSlots + mb.ExtraActiveSlots);
            PassiveSlotLimit = MathX.Min(Balance.MaxPassives, Balance.PassiveSlots + mb.ExtraPassiveSlots);
            RerollsLeft = Balance.RerollsPerRun + mb.ExtraRerolls;
            RevivesLeft = mb.Revives;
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

        /// <summary>이미 가졌거나 합성 재료로 쓴 스킬(새 스킬 카드로 다시 안 나옴).</summary>
        public bool SkillTaken(SkillDef def)
        {
            for (int i = 0; i < Slots.Length; i++)
            {
                SkillDef d = Slots[i].Def;
                if (d == null) continue;
                if (d == def || d.FusedFrom == def) return true;
            }
            return def.Index >= 0 && def.Index < ConsumedSkills.Length && ConsumedSkills[def.Index];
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
            rt.Current = SkillResolver.Resolve(def, level, branch, Mods);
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
