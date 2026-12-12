using System;
using System.Collections.Generic;
using Vessel.Core.Bot;
using Vessel.Core.Content;
using Vessel.Core.Sim;
using Vessel.Core.Util;

namespace Vessel.Core.Tests
{
    /// <summary>M3: 정예·붉은 장판·시간표, 역할별 행동(돌격·원거리·분열·포위 물결).</summary>
    public static class EliteTests
    {
        static RunSim Quiet(bool god = false)
        {
            var sim = new RunSim(new RunConfig { Seed = 5, JobId = "swordsman", AutoSpawn = false, Pillars = false, MapObjects = false, GodMode = god });
            sim.State.Slots[0].CooldownLeft = 999f; // 기본 공격이 끼지 않게
            return sim;
        }

        static bool HitEvent(RunState s, SimEventType type)
        {
            for (int k = 0; k < s.Events.Count; k++) if (s.Events[k].Type == type) return true;
            return false;
        }

        [Test]
        public static void Telegraph_NoDamageUntilTheEndThenOnlyInside()
        {
            var sim = Quiet();
            var s = sim.State;
            var inside = Telegraph.Circle(s, s.Player.Pos + new Vec2(0.5f, 0f), 3f, Balance.EliteTelegraph, 25f, 0);
            Check.True(HitEvent(s, SimEventType.TelegraphStart), "TelegraphStart 사건");
            int hitTick = -1;
            for (int t = 0; t < 60; t++)
            {
                float hp = s.Player.Hp;
                sim.Step(new InputFrame(Vec2.Zero));
                bool hit = HitEvent(s, SimEventType.TelegraphHit);
                if (!hit) Check.Near(hp, s.Player.Hp, 1e-6, "예고 중엔 피해 없음 (틱 " + s.Tick + ")");
                if (hit) { hitTick = s.Tick; Check.Near(hp - 25f, s.Player.Hp, 1e-4, "끝나는 틱에 안이면 피해"); break; }
            }
            Check.Near(Balance.EliteTelegraph * 30, hitTick, 1.0, "1.2초(36틱) 뒤 타격");

            var sim2 = Quiet();
            var s2 = sim2.State;
            Telegraph.Circle(s2, s2.Player.Pos + new Vec2(4f, 0f), 3f, Balance.EliteTelegraph, 25f, 0);
            for (int t = 0; t < 60; t++) sim2.Step(new InputFrame(Vec2.Zero));
            Check.Near(s2.Player.MaxHp, s2.Player.Hp, 1e-6, "밖이면 0");

            // 부채꼴: 정면은 맞고 등 뒤는 안 맞음
            foreach (var (apexOffset, expectHit) in new[] { (-3f, true), (3f, false) })
            {
                var sim3 = Quiet();
                var s3 = sim3.State;
                var dir = new Vec2(1f, 0f);
                Telegraph.Cone(s3, s3.Player.Pos + dir * apexOffset, dir, 6f, 45f, Balance.EliteTelegraph, 25f, 0);
                for (int t = 0; t < 60; t++) sim3.Step(new InputFrame(Vec2.Zero));
                Check.Equal(expectHit, s3.Player.Hp < s3.Player.MaxHp, "부채꼴 " + (expectHit ? "정면" : "등 뒤"));
            }
        }

        [Test]
        public static void Telegraph_DodgeAvoidsSlam()
        {
            var sim = Quiet();
            var s = sim.State;
            Telegraph.Circle(s, s.Player.Pos, 3f, Balance.EliteTelegraph, 25f, 0);
            for (int t = 0; t < 33; t++) sim.Step(new InputFrame(Vec2.Zero));
            sim.Step(new InputFrame(new Vec2(0f, 0f), true)); // 터지기 직전 구르기(0.25초 무적, 제자리라 장판 안)
            for (int t = 0; t < 20; t++) sim.Step(new InputFrame(Vec2.Zero));
            Check.Near(s.Player.MaxHp, s.Player.Hp, 1e-6, "구르기 무적이면 0");
        }

        [Test]
        public static void Elite_ScheduleThreeSixNineMinutes()
        {
            var sim = new RunSim(new RunConfig { Seed = 12, JobId = "fire_mage", GodMode = true, DurationSeconds = 545f, EnemyCap = 40 });
            var bot = new SimpleBot(12);
            var spawnedAt = new List<int>();
            var tiers = new List<int>();
            var s = sim.State;
            while (s.Phase != RunPhase.Ended)
            {
                if (bot.Resolve(sim)) continue;
                sim.Step(new InputFrame(Vec2.Zero));
                for (int k = 0; k < s.Events.Count; k++)
                    if (s.Events[k].Type == SimEventType.EliteSpawned) { spawnedAt.Add(s.Tick); tiers.Add(s.Events[k].Arg); }
            }
            Log.Info("정예 등장 틱: " + string.Join(", ", spawnedAt));
            Check.Equal(4, spawnedAt.Count, "3·6·9분 = 1 + 1 + 2마리");
            Check.Near(180 * 30, spawnedAt[0], 1, "3:00");
            Check.Near(360 * 30, spawnedAt[1], 1, "6:00");
            Check.Near(540 * 30, spawnedAt[2], 1, "9:00");
            Check.Equal(spawnedAt[2], spawnedAt[3], "9:00 두 마리 함께");
            Check.Equal(3, tiers[3], "세 번째 정예");
        }

        [Test]
        public static void Elite_UsesCircleThenConeFromSecondElite()
        {
            var sim = Quiet(true);
            var s = sim.State;
            var e1 = Elites.Spawn(s, 1, s.Player.Pos + new Vec2(2f, 0f));
            var e2 = Elites.Spawn(s, 2, s.Player.Pos + new Vec2(-2f, 0f));
            e1.Speed = e2.Speed = 0f;
            var kinds1 = new HashSet<int>(); var kinds2 = new HashSet<int>();
            for (int t = 0; t < 30 * 12; t++)
            {
                sim.Step(new InputFrame(Vec2.Zero));
                for (int i = 0; i < s.Fields.Count; i++)
                {
                    var f = s.Fields[i];
                    if (!f.Hostile || f.Kind != FieldKind.Impact) continue;
                    (f.OwnerId == e1.Id ? kinds1 : kinds2).Add(f.SkillIndex);
                    if (f.Delay > 0f && f.OwnerId == e1.Id) Check.True(e1.StateTimer > 0f, "예고 중 정예는 멈춤");
                }
            }
            Check.True(kinds1.Count == 1 && kinds1.Contains(Telegraph.ArgCircle), "정예 1: 원형만");
            Check.True(kinds2.Contains(Telegraph.ArgCircle) && kinds2.Contains(Telegraph.ArgCone), "정예 2: 원형·부채꼴");
        }

        [Test]
        public static void Behavior_ChargerStopsTelegraphsThenDashes()
        {
            var sim = Quiet(true);
            var s = sim.State;
            var boar = Spawner.SpawnEnemy(s, Enemies.Boar, s.Player.Pos + new Vec2(6f, 0f));
            boar.Hp = boar.MaxHp = 1e6f;
            sim.Step(new InputFrame(Vec2.Zero));
            Check.Equal(1, boar.State, "7칸 안 → 돌진 준비");
            bool line = false;
            for (int i = 0; i < s.Fields.Count; i++) if (s.Fields[i].Hostile && s.Fields[i].Kind == FieldKind.Line) line = true;
            Check.True(line, "예고선");
            Vec2 start = boar.Pos;
            for (int t = 0; t < 18; t++) sim.Step(new InputFrame(Vec2.Zero)); // 준비 0.6초
            Check.True(Vec2.Distance(start, boar.Pos) < 0.3f, "준비 중엔 멈춤");
            Check.Equal(2, boar.State, "돌진 시작");
            Vec2 before = boar.Pos;
            for (int t = 0; t < 6; t++) sim.Step(new InputFrame(Vec2.Zero));
            float moved = Vec2.Distance(before, boar.Pos);
            Check.True(moved > Balance.PlayerSpeed * 0.8f * 6f / 30f * 2.5f, "돌진은 평소보다 훨씬 빠름 (" + moved + ")");
        }

        [Test]
        public static void Behavior_RangedKeepsDistanceAndShootsSlowBullets()
        {
            var sim = Quiet(false);
            var s = sim.State;
            var eye = Spawner.SpawnEnemy(s, Enemies.VoidEye, s.Player.Pos + new Vec2(3f, 0f));
            eye.Hp = eye.MaxHp = 1e6f;
            for (int t = 0; t < 30; t++) sim.Step(new InputFrame(Vec2.Zero));
            Check.True(Vec2.Distance(eye.Pos, s.Player.Pos) > 3.5f, "가까우면 물러남");
            bool shot = false; float hp = s.Player.Hp;
            for (int t = 0; t < 30 * 8 && s.Player.Hp >= hp; t++)
            {
                sim.Step(new InputFrame(Vec2.Zero));
                for (int i = 0; i < s.Projectiles.Count; i++) if (s.Projectiles[i].Hostile) { shot = true; Check.True(s.Projectiles[i].Vel.Length <= Balance.RangedShotSpeed + 1e-3f, "느린 탄"); }
            }
            Check.True(shot, "적의 탄");
            Check.True(s.Player.Hp < hp, "탄에 맞으면 피해");
        }

        [Test]
        public static void Behavior_SplitSlimeAndSiegeWave()
        {
            var sim = Quiet(true);
            var s = sim.State;
            var blue = Spawner.SpawnEnemy(s, Enemies.SlimeBlue, s.Player.Pos + new Vec2(5f, 0f));
            int before = s.Enemies.Count;
            Combat.DamageEnemy(s, blue, 1e6f, Vec2.Zero, 0f, -1);
            Combat.RemoveDead(s);
            Check.Equal(before - 1 + 2, s.Enemies.Count, "죽으면 작은 것 둘");
            for (int i = 0; i < s.Enemies.Count; i++) Check.True(s.Enemies[i].Small, "작은 것");
            Combat.DamageEnemy(s, s.Enemies[0], 1e6f, Vec2.Zero, 0f, -1);
            Combat.RemoveDead(s);
            Check.Equal(1, s.Enemies.Count, "작은 것은 다시 안 갈라짐");

            var w = Quiet(true);
            EnemyBehaviors.Siege(w.State, Balance.SiegeCount, Balance.SiegeRadius);
            Check.Equal(Balance.SiegeCount, w.State.Enemies.Count, "포위 물결 24마리");
            for (int i = 0; i < w.State.Enemies.Count; i++)
                Check.Near(Balance.SiegeRadius, Vec2.Distance(w.State.Enemies[i].Pos, w.State.Player.Pos), 0.6, "둘레 11칸 원 위");
        }

        [Test]
        public static void Bot_AvoidsRedTelegraph()
        {
            // 봇이 원형 예고 안에 서 있으면 밖으로 나감(구르기 포함)
            int hits = 0;
            for (ulong seed = 1; seed <= 10; seed++)
            {
                var sim = new RunSim(new RunConfig { Seed = seed, JobId = "archer", AutoSpawn = false, Pillars = false, MapObjects = false });
                var s = sim.State;
                var bot = new SimpleBot(seed);
                Telegraph.Circle(s, s.Player.Pos + new Vec2(0.5f, 0.3f), 3.2f, Balance.EliteTelegraph, 25f, 0);
                for (int t = 0; t < 45; t++) sim.Step(bot.Decide(s));
                if (s.Player.Hp < s.Player.MaxHp) hits++;
            }
            Check.Equal(0, hits, "봇 10판 중 붉은 장판에 맞은 판");
        }
    }
}
