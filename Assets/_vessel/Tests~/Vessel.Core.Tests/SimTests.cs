using System;
using System.Collections.Generic;
using System.Diagnostics;
using Vessel.Core.Bot;
using Vessel.Core.Content;
using Vessel.Core.Sim;
using Vessel.Core.Util;

namespace Vessel.Core.Tests
{
    /// <summary>M1: 이동·스폰·격자·밀어내기·전투·접촉·가장자리·결정론·성능.</summary>
    public static class SimTests
    {
        const int ThreeMinutes = 3 * 60 * 30; // 5,400틱

        static RunSim Quiet(ulong seed = 1)
        {
            return new RunSim(new RunConfig { Seed = seed, AutoSpawn = false, Pillars = false });
        }

        /// <summary>카드가 떠 있으면 봇이 고른 뒤 한 틱 진행.</summary>
        static void Advance(RunSim sim, SimpleBot bot, InputFrame input)
        {
            while (bot.Resolve(sim)) { }
            sim.Step(input);
        }

        /// <summary>테스트용: 죽지도 밀리지도 않는 적.</summary>
        static Enemy Wall(RunSim sim, Vec2 pos)
        {
            var e = Spawner.SpawnEnemy(sim.State, Enemies.SlimeGreen, pos);
            e.Hp = e.MaxHp = 1e9f;
            e.Weight = 1e4f;
            return e;
        }

        // ---------- 결정론 ----------

        struct Outcome
        {
            public int Kills, Tick, Spawned, Pickups;
            public float X, Y, Hp, Xp;
            public ulong Rng;
        }

        static Outcome RunBot(ulong seed, int ticks, bool god = false)
        {
            var sim = new RunSim(new RunConfig { Seed = seed, GodMode = god, AutoUltimate = true });
            var bot = new SimpleBot(seed);
            while (sim.State.Tick < ticks && sim.State.Phase != RunPhase.Ended) bot.Play(sim);
            var s = sim.State;
            return new Outcome { Kills = s.Kills, Tick = s.Tick, Spawned = s.TotalSpawned, Pickups = s.Pickups.Count, X = s.Player.Pos.X, Y = s.Player.Pos.Y, Hp = s.Player.Hp, Xp = s.Xp, Rng = s.RngFingerprint };
        }

        [Test]
        public static void Determinism_SameSeedSameBot()
        {
            var a = RunBot(42, ThreeMinutes);
            var b = RunBot(42, ThreeMinutes);
            Check.Equal(a.Tick, b.Tick, "틱");
            Check.Equal(a.Kills, b.Kills, "처치 수");
            Check.Equal(a.X, b.X, "플레이어 x");
            Check.Equal(a.Y, b.Y, "플레이어 y");
            Check.Equal(a.Rng, b.Rng, "Rng 상태");
            Check.Equal(a.Xp, b.Xp, "경험치");
            var c = RunBot(43, ThreeMinutes);
            Check.True(a.Rng != c.Rng || a.X != c.X || a.Kills != c.Kills, "다른 시드 → 다른 결과");
            Check.NotEqual(a.Rng, c.Rng, "다른 시드 → 다른 Rng 상태");
        }

        // ---------- 스폰 ----------

        static void CheckSpawnPositions(RunState s, ref int checkedCount)
        {
            Vec2 c = s.ViewCenter;
            for (int i = 0; i < s.Events.Count; i++)
            {
                var ev = s.Events[i];
                if (ev.Type != SimEventType.EnemySpawned) continue;
                checkedCount++;
                Check.True(ev.Pos.X >= Balance.MapEdgeMargin && ev.Pos.X <= Balance.MapSize - Balance.MapEdgeMargin
                        && ev.Pos.Y >= Balance.MapEdgeMargin && ev.Pos.Y <= Balance.MapSize - Balance.MapEdgeMargin, "맵 안 " + ev.Pos);
                bool outside = Math.Abs(ev.Pos.X - c.X) > Balance.ViewHalfWidth + 1.99f || Math.Abs(ev.Pos.Y - c.Y) > Balance.ViewHalfHeight + 1.99f;
                Check.True(outside, "화면 밖 2칸 이상: " + ev.Pos + " 카메라 " + c);
            }
        }

        [Test]
        public static void Spawn_CountMatchesFormula()
        {
            // 상한이 안 걸리게 넉넉히 두고 3분 동안의 누적 스폰 = ∫(b + k·m) = 180b + k/60·180²/2 (b = SpawnBasePerSecond, k = SpawnPerSecondPerMinute)
            var sim = new RunSim(new RunConfig { Seed = 7, GodMode = true, EnemyCap = Balance.MaxEnemies });
            var bot = new SimpleBot();
            int checkedCount = 0;
            for (int i = 0; i < ThreeMinutes; i++)
            {
                Advance(sim, bot, bot.Decide(sim.State));
                CheckSpawnPositions(sim.State, ref checkedCount);
            }
            double expected = 180.0 * Balance.SpawnBasePerSecond + Balance.SpawnPerSecondPerMinute / 60.0 * 180.0 * 180.0 / 2.0;
            Log.Info("3분 누적 스폰 " + sim.State.TotalSpawned + " (식 " + expected + "), 최대 동시 " + sim.State.Enemies.Count);
            Check.Near(expected, sim.State.TotalSpawned, expected * 0.05, "누적 스폰 ±5%");
            Check.Equal(sim.State.TotalSpawned, checkedCount, "스폰 사건 수");
        }

        [Test]
        public static void Spawn_CapAndOffscreen()
        {
            // 기본 상한 150. 봇이 돌아다녀 카메라가 가장자리에도 가는 판 + 구석에 가만히 선 판
            for (int run = 0; run < 2; run++)
            {
                var sim = new RunSim(new RunConfig { Seed = 11 + (ulong)run, GodMode = true });
                var bot = new SimpleBot();
                int maxAlive = 0, checkedCount = 0;
                for (int i = 0; i < ThreeMinutes; i++)
                {
                    InputFrame input = run == 0 ? bot.Decide(sim.State) : new InputFrame(new Vec2(-1f, -1f));
                    Advance(sim, bot, input);
                    if (sim.State.Enemies.Count > maxAlive) maxAlive = sim.State.Enemies.Count;
                    CheckSpawnPositions(sim.State, ref checkedCount);
                    Check.True(sim.State.Enemies.Count <= Balance.EnemyCap, "동시 상한 150");
                }
                Log.Info((run == 0 ? "봇" : "구석") + ": 최대 동시 " + maxAlive + ", 스폰 " + checkedCount + ", 플레이어 " + sim.State.Player.Pos);
                Check.True(checkedCount > 100, "스폰이 일어남");
            }
        }

        // ---------- 격자 ----------

        static List<int> Brute(RunState s, Vec2 c, float r)
        {
            var list = new List<int>();
            for (int i = 0; i < s.Enemies.Count; i++)
            {
                var e = s.Enemies[i];
                float rr = r + e.Radius;
                if (e.Alive && Vec2.DistanceSq(c, e.Pos) <= rr * rr) list.Add(i);
            }
            return list;
        }

        [Test]
        public static void Grid_QueriesMatchBruteForce()
        {
            var sim = Quiet(3);
            var s = sim.State;
            var rng = new Rng(77);
            for (int i = 0; i < 300; i++)
            {
                int type = rng.Range(0, Enemies.Count);
                Spawner.SpawnEnemy(s, type, new Vec2(rng.Range(0f, Balance.MapSize), rng.Range(0f, Balance.MapSize)));
            }
            s.Enemies[5].Hp = 0f; // 죽은 적은 안 나와야 함
            s.Grid.Rebuild(s.Enemies);
            var results = new int[400];
            for (int q = 0; q < 1000; q++)
            {
                var c = new Vec2(rng.Range(-2f, Balance.MapSize + 2f), rng.Range(-2f, Balance.MapSize + 2f));
                float r = rng.Range(0f, 6f);
                int n = s.Grid.QueryCircle(c, r, results);
                var got = new List<int>();
                for (int k = 0; k < n; k++) got.Add(results[k]);
                got.Sort();
                var want = Brute(s, c, r);
                Check.Equal(string.Join(",", want), string.Join(",", got), "원 질의 " + q);

                // 캡슐
                var b = c + Vec2.FromAngle(rng.Range(0f, 360f)) * rng.Range(0f, 8f);
                n = s.Grid.QueryCapsule(c, b, r, results);
                got.Clear();
                for (int k = 0; k < n; k++) got.Add(results[k]);
                got.Sort();
                want.Clear();
                for (int i = 0; i < s.Enemies.Count; i++)
                {
                    var e = s.Enemies[i];
                    float rr = r + e.Radius;
                    if (e.Alive && SpatialGrid.SegmentDistanceSq(c, b, e.Pos) <= rr * rr) want.Add(i);
                }
                Check.Equal(string.Join(",", want), string.Join(",", got), "캡슐 질의 " + q);

                // 가장 가까운 적
                float maxR = rng.Range(0f, 20f);
                int near = s.Grid.Nearest(c, maxR);
                int bruteNear = -1;
                float best = float.MaxValue;
                for (int i = 0; i < s.Enemies.Count; i++)
                {
                    var e = s.Enemies[i];
                    float d = Vec2.DistanceSq(c, e.Pos);
                    if (e.Alive && d <= maxR * maxR && d < best) { best = d; bruteNear = i; }
                }
                Check.Equal(bruteNear, near, "가장 가까운 적 " + q);
            }
        }

        [Test]
        public static void Grid_DensestCellFindsCluster()
        {
            var sim = Quiet();
            var s = sim.State;
            for (int i = 0; i < 10; i++) Spawner.SpawnEnemy(s, 0, new Vec2(41f, 21f));
            for (int i = 0; i < 3; i++) Spawner.SpawnEnemy(s, 0, new Vec2(25f, 33f));
            s.Grid.Rebuild(s.Enemies);
            Vec2 at;
            Check.True(s.Grid.DensestCell(new Vec2(32f, 32f), 20f, out at), "찾음");
            Check.Near(41, at.X, 1.01, "x");
            Check.Near(21, at.Y, 1.01, "y");
        }

        // ---------- 밀어내기 ----------

        [Test]
        public static void Separation_FiftyAtOnePointSpreadOut()
        {
            var sim = Quiet();
            var s = sim.State;
            for (int i = 0; i < 50; i++) Spawner.SpawnEnemy(s, Enemies.SlimeGreen, new Vec2(20f, 20f));
            for (int t = 0; t < 120; t++)
            {
                s.Grid.Rebuild(s.Enemies);
                Movement.Separate(s);
            }
            float worst = float.MaxValue;
            for (int i = 0; i < s.Enemies.Count; i++)
                for (int j = i + 1; j < s.Enemies.Count; j++)
                {
                    var a = s.Enemies[i];
                    var b = s.Enemies[j];
                    float ratio = Vec2.Distance(a.Pos, b.Pos) / (a.Radius + b.Radius);
                    if (ratio < worst) worst = ratio;
                }
            Log.Info("120틱 뒤 최소 간격 = 반지름 합 × " + worst.ToString("0.000"));
            Check.True(worst > 0.8f, "최소 간격 > 반지름 합의 80% (실제 " + worst + ")");
        }

        // ---------- 전투 ----------

        [Test]
        public static void Combat_KillDropsOrbAndXp()
        {
            var sim = Quiet();
            var s = sim.State;
            var e = Spawner.SpawnEnemy(s, Enemies.SlimeGreen, s.Player.Pos + new Vec2(1.2f, 0f));
            Check.Equal(Enemies.Get(Enemies.SlimeGreen).Hp, e.MaxHp, "0분 기본 적 체력 = 정의 값");
            e.Speed = 0f;     // M7b: 2~3방이라 그 사이 다가와 몸에 붙은 채 죽으면 구슬이 떨어진 틱에 바로 주워짐 — 제자리에 둠
            e.Weight = 1e4f;
            int dropTick = -1, takeTick = -1, maxPickups = 0;
            float xpBefore = 0f, xpJump = 0f;
            for (int t = 0; t < 120; t++)
            {
                float xp = s.Xp;
                int pickupsBefore = s.Pickups.Count;
                sim.Step(new InputFrame(Vec2.Zero));
                if (s.Pickups.Count > maxPickups) maxPickups = s.Pickups.Count;
                if (dropTick < 0 && s.Kills == 1) dropTick = s.Tick;
                if (takeTick < 0 && s.Xp > xp)
                {
                    takeTick = s.Tick;
                    xpBefore = xp;
                    xpJump = s.Xp - xp;
                    Check.Equal(1, pickupsBefore, "줍기 직전 구슬 1개");
                    Check.Equal(0, s.Pickups.Count, "줍는 틱에 구슬이 사라짐");
                }
            }
            Check.True(dropTick > 0, "처치(기본 스킬 2~3방)");
            Check.Equal(1, s.Kills, "처치 1");
            Check.Equal(1, maxPickups, "구슬 1개");
            Check.True(takeTick >= dropTick, "주운 틱");
            Check.Equal(0f, xpBefore, "줍기 전 경험치 0");
            Check.Near(Balance.OrbBaseValue, xpJump, 0.02, "줍는 틱에 경험치 + 구슬 값");
            Log.Info("처치 틱 " + dropTick + ", 줍는 틱 " + takeTick);
        }

        [Test]
        public static void Combat_EnemyHpScalesWithMinutesAndZone()
        {
            var sim = new RunSim(new RunConfig { AutoSpawn = false, Pillars = false, ZoneIndex = 3 });
            var s = sim.State;
            for (int i = 0; i < 600; i++) sim.Step(new InputFrame(Vec2.Zero)); // 20초 = 1/3분
            var e = Spawner.SpawnEnemy(s, Enemies.SlimeGreen, new Vec2(5f, 5f));
            float m = s.TimeSeconds / 60f;
            double want = Enemies.Get(Enemies.SlimeGreen).Hp * (1 + Balance.EnemyHpPerMinute * m + Balance.EnemyHpPerMinuteSq * m * m) * 1.35 * 1.35;
            Check.Near(want, e.MaxHp, 1e-3, "체력 식");
            Check.Near(5 * 1.35 * 1.35 * Balance.ContactDamageMul, e.ContactDamage, 1e-4, "접촉 피해 구역 배율 (× M7a 접촉 배율)");
            // 기획서 0.4L²이면 8 · 30 · 455. M6 0.5L² → 9 · 33 · 545. M7b 0.75L² → 9 · 39 · 770
            Check.Equal(9, Balance.XpToNext(1), "필요 경험치 L1");
            Check.Equal(39, Balance.XpToNext(5), "필요 경험치 L5");
            Check.Equal(770, Balance.XpToNext(30), "필요 경험치 L30");
            Check.Near(10.0 * (1 + 0.25 * 9 + 0.02 * 81) * Balance.EliteHpMul, Enemies.Get(Enemies.Elite).Hp * Balance.EliteHpScale(9f) * Balance.EliteHpMul, 1e-2, "정예는 기획서 곡선 그대로(9분)");
        }

        // ---------- 접촉 ----------

        [Test]
        public static void Contact_OnlyEveryHalfSecond()
        {
            var sim = Quiet();
            var s = sim.State;
            for (int i = 0; i < 3; i++) Wall(sim, s.Player.Pos + new Vec2(0.2f * (i - 1), 0.3f));
            var hitTicks = new List<int>();
            for (int t = 0; t < 150; t++)
            {
                sim.Step(new InputFrame(Vec2.Zero));
                for (int k = 0; k < s.Events.Count; k++)
                    if (s.Events[k].Type == SimEventType.PlayerHit) hitTicks.Add(s.Tick);
            }
            Check.Equal(10, hitTicks.Count, "150틱(5초)에 10번");
            for (int i = 1; i < hitTicks.Count; i++) Check.Equal(15, hitTicks[i] - hitTicks[i - 1], "간격 15틱(0.5초)");
            Check.Near(100 - 10 * 5 * Balance.ContactDamageMul, s.Player.Hp, 1e-3, "체력");
        }

        [Test]
        public static void Contact_DodgeIsInvulnerable()
        {
            // 대조: 구르기 없이 겹치면 공격 준비(초록 슬라임 0.22초 = 7틱, M7a) 뒤에 맞음
            var ctrl = Quiet();
            ctrl.State.Player.Pos = new Vec2(0.9f, 32f);
            Wall(ctrl, new Vec2(1.3f, 32f));
            for (int t = 0; t < 7; t++) ctrl.Step(new InputFrame(new Vec2(-1f, 0f)));
            Check.True(ctrl.State.Player.Hp < 100f, "대조: 공격 준비 7틱 뒤 맞음");

            // 벽에 붙어 벽 쪽으로 구르면 제자리 → 겹친 채로 구르기 동안 무피해
            var sim = Quiet();
            var s = sim.State;
            s.Player.Pos = new Vec2(0.9f, 32f);
            Wall(sim, new Vec2(1.3f, 32f));
            int dodgeTicks = 0, hitsDuringDodge = 0, firstHit = -1;
            for (int t = 0; t < 30; t++)
            {
                sim.Step(new InputFrame(new Vec2(-1f, 0f), t == 0));
                bool dodging = s.Player.DodgeTime > 0f;
                if (dodging) dodgeTicks++;
                for (int k = 0; k < s.Events.Count; k++)
                    if (s.Events[k].Type == SimEventType.PlayerHit)
                    {
                        if (dodging) hitsDuringDodge++;
                        if (firstHit < 0) firstHit = s.Tick;
                    }
            }
            Check.True(dodgeTicks >= 7, "구르기 0.25초 (" + dodgeTicks + "틱)");
            Check.Equal(0, hitsDuringDodge, "구르기 중 피해 0");
            Check.True(firstHit > dodgeTicks, "구르기 끝난 뒤 맞음 (첫 피격 " + firstHit + "틱)");
            Check.Near(Balance.DodgeCooldown - 29 * Balance.Dt, s.Player.DodgeCooldown, 1e-3, "재사용 4초(1틱에 시작, 이후 29틱 줄어듦)");
        }

        // ---------- 가장자리 ----------

        [Test]
        public static void Edges_NobodyLeavesTheMap()
        {
            var sim = new RunSim(new RunConfig { Seed = 5, GodMode = true });
            var s = sim.State;
            var bot = new SimpleBot();
            float lo = Balance.MapEdgeMargin - 1e-4f, hi = Balance.MapSize - Balance.MapEdgeMargin + 1e-4f;
            for (int t = 0; t < ThreeMinutes; t++)
            {
                // 처음 1분은 구석으로 밀어붙이기, 그 뒤 봇
                InputFrame input = t < 1800 ? new InputFrame(new Vec2(t < 900 ? 1f : -1f, 1f), t % 120 == 0) : bot.Decide(s);
                Advance(sim, bot, input);
                var p = s.Player;
                Check.True(p.Pos.X - p.Radius >= lo && p.Pos.X + p.Radius <= hi && p.Pos.Y - p.Radius >= lo && p.Pos.Y + p.Radius <= hi, "플레이어 맵 안 " + p.Pos);
                for (int i = 0; i < s.Enemies.Count; i++)
                {
                    var e = s.Enemies[i];
                    Check.True(e.Pos.X - e.Radius >= lo && e.Pos.X + e.Radius <= hi && e.Pos.Y - e.Radius >= lo && e.Pos.Y + e.Radius <= hi, "적 맵 안 " + e.Pos);
                }
            }
        }

        // ---------- 봇 3분 ----------

        [Test]
        public static void Bot_ThreeMinuteRuns()
        {
            int totalKills = 0;
            for (ulong seed = 1; seed <= 5; seed++)
            {
                var o = RunBot(seed, ThreeMinutes);
                totalKills += o.Kills;
                Log.Info("시드 " + seed + ": " + (o.Hp > 0 ? "생존" : "사망") + " " + (o.Tick / 30f).ToString("0.0") + "초, 체력 " + o.Hp.ToString("0") +
                         ", 처치 " + o.Kills + ", 스폰 " + o.Spawned + ", 경험치 " + o.Xp.ToString("0.0") + ", 남은 구슬 " + o.Pickups);
                Check.True(o.Kills > 0, "처치 > 0");
            }
            Check.True(totalKills > 0, "처치 합");
        }

        // ---------- 성능 ----------

        static void TopUp(RunSim sim, Rng rng, int enemies, int projectiles, int pickups)
        {
            var s = sim.State;
            while (s.Enemies.Count < enemies)
            {
                var e = Spawner.SpawnEnemy(s, rng.Range(0, Enemies.Count), new Vec2(rng.Range(2f, 62f), rng.Range(2f, 62f)));
                e.Hp = e.MaxHp = 1e9f;
            }
            while (s.Projectiles.Count < projectiles)
            {
                var pos = s.Player.Pos + new Vec2(rng.Range(-12f, 12f), rng.Range(-8f, 8f));
                Combat.SpawnProjectile(s, 0, Movement.ClampToMap(pos, 0f), Vec2.FromAngle(rng.Range(0f, 360f)) * 12f, 0.25f, 1f, 1000f, -1, 0.2f);
            }
            while (s.Pickups.Count < pickups)
                Pickups.Drop(s, new Vec2(rng.Range(1f, 63f), rng.Range(1f, 63f)), 1f);
        }

        [Test]
        public static void Performance_300Enemies200Projectiles()
        {
            var sim = new RunSim(new RunConfig { Seed = 9, GodMode = true, AutoSpawn = false });
            var rng = new Rng(1234);
            var bot = new SimpleBot(9);
            const int Enemy = 300, Proj = 200, Orbs = 400;
            int tick = 0;
            static InputFrame Input(int t) { return new InputFrame(Vec2.FromAngle(t * 2f)); }

            for (int i = 0; i < 300; i++) { TopUp(sim, rng, Enemy, Proj, Orbs); Advance(sim, bot, Input(tick++)); }

            // 할당: 준비 운동 300틱 뒤 1,000틱 동안 0바이트
            long allocated = 0;
            for (int i = 0; i < 1000; i++)
            {
                TopUp(sim, rng, Enemy, Proj, Orbs);
                while (bot.Resolve(sim)) { } // 카드 고르기는 틱 밖
                var input = Input(tick++);
                long before = GC.GetAllocatedBytesForCurrentThread();
                sim.Step(input);
                allocated += GC.GetAllocatedBytesForCurrentThread() - before;
            }

            // 시간: 2,000틱
            var times = new double[2000];
            var sw = new Stopwatch();
            int minEnemies = int.MaxValue, minProj = int.MaxValue, minOrbs = int.MaxValue;
            for (int i = 0; i < times.Length; i++)
            {
                TopUp(sim, rng, Enemy, Proj, Orbs);
                while (bot.Resolve(sim)) { }
                minEnemies = Math.Min(minEnemies, sim.State.Enemies.Count);
                minProj = Math.Min(minProj, sim.State.Projectiles.Count);
                minOrbs = Math.Min(minOrbs, sim.State.Pickups.Count);
                var input = Input(tick++);
                sw.Restart();
                sim.Step(input);
                sw.Stop();
                times[i] = sw.Elapsed.TotalMilliseconds;
            }
            double sum = 0, max = 0;
            foreach (var t in times) { sum += t; if (t > max) max = t; }
            var sorted = (double[])times.Clone();
            Array.Sort(sorted);
            double avg = sum / times.Length, p99 = sorted[(int)(sorted.Length * 0.99)];
            Log.Info("틱 평균 " + avg.ToString("0.000") + "ms, p99 " + p99.ToString("0.000") + "ms, 최악 " + max.ToString("0.000") + "ms, 할당 " + allocated + "B (적 " + minEnemies + "+, 발사체 " + minProj + "+, 구슬 " + minOrbs + "+)");
            Check.Equal(0L, allocated, "1,000틱 할당 0바이트");
            Check.True(avg <= 1.0, "평균 ≤ 1.0ms (" + avg + ")");
            Check.True(max <= 3.0, "최악 ≤ 3ms (" + max + ")");
        }
    }
}
