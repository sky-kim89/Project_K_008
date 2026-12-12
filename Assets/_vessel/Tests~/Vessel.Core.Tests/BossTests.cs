using System.Collections.Generic;
using Vessel.Core.Bot;
using Vessel.Core.Content;
using Vessel.Core.Meta;
using Vessel.Core.Sim;
using Vessel.Core.Util;

namespace Vessel.Core.Tests
{
    /// <summary>M6: 구역 보스 결정 골렘 — 등장(12:00·스폰 정지·이름 띠 정지), 패턴 순서, 예고 중 무피해, 광폭 1·2, 처치 = 승리 = 보상 ×1.5.</summary>
    public static class BossTests
    {
        /// <summary>적이 안 생기는 판에 보스를 직접 놓음. 기본 공격은 끄고(보스 체력이 안 깎이게) 플레이어는 보스에서 6칸.</summary>
        static RunSim Arena(out Enemy boss, bool god = true)
        {
            var sim = new RunSim(new RunConfig { Seed = 9, JobId = "swordsman", AutoSpawn = false, Pillars = false, MapObjects = false, GodMode = god });
            var s = sim.State;
            s.Slots[0].Clear();
            boss = Boss.Spawn(s, s.Player.Pos + new Vec2(6f, 0f));
            s.Grid.Rebuild(s.Enemies);
            return sim;
        }

        static int Count(RunState s, SimEventType type)
        {
            int n = 0;
            for (int k = 0; k < s.Events.Count; k++) if (s.Events[k].Type == type) n++;
            return n;
        }

        /// <summary>n틱 동안 BossPattern 사건의 패턴 번호를 모음.</summary>
        static List<int> Patterns(RunSim sim, int ticks)
        {
            var list = new List<int>();
            for (int t = 0; t < ticks; t++)
            {
                sim.Step(new InputFrame(Vec2.Zero));
                var ev = sim.State.Events;
                for (int k = 0; k < ev.Count; k++) if (ev[k].Type == SimEventType.BossPattern) list.Add(ev[k].Arg);
            }
            return list;
        }

        [Test]
        public static void Boss_AppearsAtTwelveStopsSpawnsAndPausesForTheIntro()
        {
            var sim = new RunSim(new RunConfig { Seed = 4, JobId = "fire_mage", GodMode = true, Pillars = false, MapObjects = false, EnemyCap = 30 });
            var s = sim.State;
            s.EliteWave = Elites.Times.Length; // 정예·포위 물결은 건너뜀(이 테스트는 보스만)
            s.WaveIndex = EnemyBehaviors.WaveTimes.Length;
            s.Tick = (int)(Balance.BossSpawnSeconds * Balance.TicksPerSecond) - 2;
            var bot = new SimpleBot(4);
            int guard = 0;
            while (s.BossId == 0 && guard++ < 100) bot.Play(sim);
            Check.True(s.BossId != 0, "12:00에 보스 등장");
            Check.Near(Balance.BossSpawnSeconds, s.TimeSeconds, 0.05, "등장 시각 12:00");
            Check.Equal(RunPhase.BossIntro, s.Phase, "이름 띠 동안 BossIntro");
            int spawned = s.TotalSpawned;
            float t0 = s.TimeSeconds;
            int introTicks = 0;
            while (s.Phase == RunPhase.BossIntro) { sim.Step(new InputFrame(Vec2.Zero)); introTicks++; }
            Check.Near(Balance.BossIntroSeconds * Balance.TicksPerSecond, introTicks, 1.0, "1.5초(45틱) 정지");
            Check.Near(t0, s.TimeSeconds, 1e-6, "띠 동안 판 시간 안 흐름");
            for (int t = 0; t < 30 * 20; t++) bot.Play(sim);
            Check.Equal(spawned, s.TotalSpawned, "보스전엔 잡몹 스폰 멈춤");
            Check.Equal(Upcoming.Kind.Boss, Upcoming.Next(600f, out float at), "HUD 다음 사건 = 보스");
            Check.Near(Balance.BossSpawnSeconds, at, 1e-3, "12:00");
        }

        [Test]
        public static void Boss_DevSkipReachesTheBossWithoutElitePileUp()
        {
            var sim = new RunSim(new RunConfig { Seed = 6, JobId = "swordsman", GodMode = true, Pillars = false, MapObjects = false });
            var s = sim.State;
            Check.True(sim.DebugSkipTo(Balance.BossSpawnSeconds - 5f), "11:55로 건너뜀");
            Check.False(sim.DebugSkipTo(10f), "뒤로는 안 감");
            var bot = new SimpleBot(6);
            int guard = 0, elites = 0;
            while (s.BossId == 0 && guard++ < 30 * 30)
            {
                bot.Play(sim);
                for (int k = 0; k < s.Events.Count; k++) if (s.Events[k].Type == SimEventType.EliteSpawned) elites++;
            }
            Check.True(s.BossId != 0, "5초 뒤 보스");
            Check.Equal(0, elites, "건너뛴 정예는 안 나옴");
        }

        [Test]
        public static void Boss_PatternsGoInTheFixedOrder()
        {
            var sim = Arena(out Enemy boss);
            var seen = Patterns(sim, 30 * 40);
            Log.Info("보스 패턴 40초: " + string.Join(" → ", seen.ConvertAll(i => CrystalGolem.Patterns[i].Name)));
            Check.True(seen.Count >= 8, "40초에 패턴 8번 이상");
            for (int i = 0; i < seen.Count; i++) Check.Equal(CrystalGolem.Order[i % CrystalGolem.Order.Length], seen[i], "광폭 전 차례 " + i);
            Check.Equal(0, sim.State.BossEnrage, "광폭 아님");
        }

        [Test]
        public static void Boss_EveryPatternHitsOnlyAtTheEndAndOnlyInside()
        {
            for (int p = 0; p < CrystalGolem.Patterns.Length; p++)
            {
                // 보스 왼쪽 4칸에서 예고를 받음 → 안: 그대로 서 있음 / 밖: 예고가 뜬 뒤 보스 아래 7칸으로 옮김
                foreach (bool inside in new[] { true, false })
                {
                    var sim = Arena(out Enemy boss, false);
                    var s = sim.State;
                    Vec2 bossAt = boss.Pos;
                    Vec2 stay = bossAt + new Vec2(-4f, 0f);
                    boss.ActTimer = 0f;
                    boss.PatternIndex = p == CrystalGolem.Shatter ? CrystalGolem.Order.Length : p;
                    if (p == CrystalGolem.Shatter) s.BossEnrage = 1;
                    s.Player.MaxHp = s.Player.Hp = 1000f;
                    int startTick = -1, hitTick = -1;
                    float hpAtStart = 0f;
                    for (int t = 0; t < 90 && hitTick < 0; t++)
                    {
                        Vec2 at = startTick >= 0 && !inside ? bossAt + new Vec2(0f, -7f) : stay;
                        s.Player.Pos = at; s.Player.PrevPos = at; s.Player.Vel = Vec2.Zero;
                        boss.Pos = bossAt; boss.ContactTimer = 99f; // 몸통 박치기는 빼고 장판만
                        float hp = s.Player.Hp;
                        sim.Step(new InputFrame(Vec2.Zero));
                        for (int k = 0; k < s.Events.Count; k++)
                        {
                            if (s.Events[k].Type == SimEventType.BossPattern && startTick < 0) { startTick = s.Tick; hpAtStart = s.Player.Hp; }
                            else if (s.Events[k].Type == SimEventType.TelegraphHit && startTick >= 0 && hitTick < 0) hitTick = s.Tick;
                        }
                        if (startTick >= 0 && hitTick < 0) Check.Near(hp, s.Player.Hp, 1e-4, CrystalGolem.Patterns[p].Name + " 예고 중 무피해");
                    }
                    string name = CrystalGolem.Patterns[p].Name + (inside ? " 안" : " 밖");
                    Check.True(startTick >= 0 && hitTick > startTick, name + ": 예고 → 타격");
                    float tele = CrystalGolem.Patterns[p].Telegraph * Boss.TelegraphMul(s.BossEnrage);
                    Check.Near(tele * Balance.TicksPerSecond, hitTick - startTick, 1.5, name + ": 예고 시간");
                    if (inside) Check.True(s.Player.Hp < hpAtStart, name + ": 맞음");
                    else Check.Near(hpAtStart, s.Player.Hp, 1e-4, name + ": 피해 0");
                }
            }
        }

        [Test]
        public static void Boss_EnragesAtHalfHpAndAfterThreeMinutes()
        {
            var sim = Arena(out Enemy boss);
            var s = sim.State;
            Patterns(sim, 10);
            boss.Hp = boss.MaxHp * 0.49f;
            sim.Step(new InputFrame(Vec2.Zero));
            Check.Equal(1, s.BossEnrage, "체력 50% 아래 → 광폭 1");
            Check.Equal(1, Count(s, SimEventType.BossEnraged), "광폭 사건");
            boss.PatternIndex = 0; boss.StateTimer = 0f; boss.ActTimer = 0f;
            var seen = Patterns(sim, 30 * 40);
            Log.Info("광폭 1 패턴: " + string.Join(" → ", seen.ConvertAll(i => CrystalGolem.Patterns[i].Name)));
            Check.Equal(CrystalGolem.Shatter, seen[4], "광폭 1: 차례 끝에 육방 파쇄");
            Check.Equal(CrystalGolem.Hammer, seen[5], "그다음 다시 망치");
            Check.Near(0.8, Boss.TelegraphMul(1), 1e-6, "예고 20% 단축");

            float speed = boss.Speed;
            s.Tick = (int)((s.BossSpawnTime + Balance.BossTimeLimit) * Balance.TicksPerSecond) + 1;
            sim.Step(new InputFrame(Vec2.Zero));
            Check.Equal(2, s.BossEnrage, "등장 3분 뒤 → 광폭 2");
            Check.Near(speed * Balance.BossEnrage2SpeedMul, boss.Speed, 1e-4, "광폭 2 속도");
        }

        [Test]
        public static void Boss_KillIsVictoryWithBossRewardAndWinBonus()
        {
            var sim = Arena(out Enemy boss);
            var s = sim.State;
            sim.Step(new InputFrame(Vec2.Zero));
            Combat.DamageEnemy(s, boss, boss.MaxHp + 1f, Vec2.Zero, 0f);
            sim.Step(new InputFrame(Vec2.Zero)); // 이미 처치 → 이번 틱 끝에 승리
            Check.Equal(RunPhase.Ended, s.Phase, "판 끝");
            Check.Equal(RunEndReason.Won, s.EndReason, "보스 처치 = 승리");
            var r = RunResult.From(s);
            Check.True(r.Victory && r.BossKilled, "결과: 승리 + 보스 처치");
            var m = MetaState.NewGame();
            var sum = Rewards.Compute(r, m);
            Check.Near(Balance.EmberBoss, sum.FromBoss, 1e-6, "보스 +100");
            Check.Near(Balance.EmberWinMul, sum.WinMul, 1e-6, "승리 ×1.5");
            Rewards.Apply(m, r);
            Check.True(m.ZonesCleared.Contains(1), "1구역 돌파 기록");
            Check.Equal(1, m.Mastery("swordsman"), "직업 숙달 +1");
        }

        [Test]
        public static void Boss_TimeOutIsADefeat()
        {
            var sim = new RunSim(new RunConfig { Seed = 2, JobId = "archer", GodMode = true, Pillars = false, MapObjects = false, EnemyCap = 20 });
            var s = sim.State;
            s.EliteWave = Elites.Times.Length;
            s.WaveIndex = EnemyBehaviors.WaveTimes.Length;
            s.Tick = (int)(Balance.BossSpawnSeconds * Balance.TicksPerSecond) - 1;
            for (int i = 0; i < s.Slots.Length; i++) s.Slots[i].Clear(); // 아무도 보스를 못 때림
            var bot = new SimpleBot(2);
            int guard = 0;
            while (s.Phase != RunPhase.Ended && guard++ < 30 * 60 * 8) bot.Play(sim);
            Check.Equal(RunEndReason.TimeUp, s.EndReason, "등장 6분 뒤 시간 초과");
            Check.Near(Balance.BossSpawnSeconds + Balance.BossHardLimit, s.TimeSeconds, 0.05, "18:00");
            Check.False(RunResult.From(s).Victory, "시간 초과는 패배");
        }
    }
}
