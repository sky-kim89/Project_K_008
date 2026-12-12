using System;
using System.Collections.Generic;
using Vessel.Core.Bot;
using Vessel.Core.Content;
using Vessel.Core.Growth;
using Vessel.Core.Sim;
using Vessel.Core.Skills;
using Vessel.Core.Util;

namespace Vessel.Core.Tests
{
    /// <summary>
    /// M7a (하늘 첫 플레이 피드백 2026-12-13): 구르기 무적 · 적 공격 준비 · 검사 근거리 베기 · 창 닫힌 뒤 무적 · 스킬 획득 틱 할당.
    /// </summary>
    public static class M7aTests
    {
        static RunSim Quiet(ulong seed = 1, string job = "swordsman")
        {
            return new RunSim(new RunConfig { Seed = seed, AutoSpawn = false, Pillars = false, JobId = job });
        }

        /// <summary>죽지도 밀리지도 않는 적.</summary>
        static Enemy Wall(RunSim sim, int type, Vec2 pos)
        {
            var e = Spawner.SpawnEnemy(sim.State, type, pos);
            e.Hp = e.MaxHp = 1e9f;
            e.Weight = 1e4f;
            return e;
        }

        static void ClearSlots(RunState s) { for (int i = 0; i < s.Slots.Length; i++) s.Slots[i].Clear(); }

        static int HitsThisTick(RunState s)
        {
            int n = 0;
            for (int k = 0; k < s.Events.Count; k++) if (s.Events[k].Type == SimEventType.PlayerHit) n++;
            return n;
        }

        // ---------- 2. 구르기 무적 (모든 피해 경로) ----------

        [Test]
        public static void Dodge_InvulnerableToEverySource()
        {
            // 접촉(잡몹·보스) + 적의 탄 + 붉은 장판이 구르는 동안 한꺼번에 와도 피해 0. 대조판은 같은 상황에서 맞음.
            int Run(bool dodge)
            {
                var sim = Quiet(5);
                var s = sim.State;
                ClearSlots(s);
                s.Player.Pos = new Vec2(0.9f, 32f);
                // 미리 붙여서 공격 준비를 채워 둠(무적 중엔 준비가 찬 채로 기다림)
                Wall(sim, Enemies.SlimeGreen, new Vec2(1.25f, 32.1f));
                var boss = Wall(sim, Enemies.Boss, new Vec2(0.9f, 34.0f));
                boss.Role = EnemyRole.Tank; // 패턴 말고 접촉만 보려고
                s.Player.IFrames = 1.2f;    // 준비가 다 찰 때까지 무적으로 대기(30틱 뒤에도 남게)
                for (int t = 0; t < 30; t++) sim.Step(new InputFrame(new Vec2(-1f, 0f)));
                Check.True(s.Player.Hp >= s.Player.MaxHp, "준비 동안 무적이라 아직 안 맞음");
                // 적의 탄이 몸에 닿을 자리 + 붉은 장판이 곧 터짐
                var shot = Combat.SpawnProjectile(s, -2, s.Player.Pos + new Vec2(1.5f, 0f), new Vec2(-6f, 0f), 0.3f, 7f, 3f, 0, 0f);
                shot.Hostile = true;
                Telegraph.Circle(s, s.Player.Pos, 2f, 0.1f, 25f, 0);
                int hitsDuringDodge = 0, hitsAfter = 0;
                for (int t = 0; t < 30; t++)
                {
                    // 벽 쪽으로 굴러 제자리(전부 겹친 채로)
                    sim.Step(new InputFrame(new Vec2(-1f, 0f), dodge && t == 0));
                    bool rolling = s.Player.DodgeTime > 0f;
                    int h = HitsThisTick(s);
                    if (rolling) hitsDuringDodge += h; else hitsAfter += h;
                    if (dodge && t < 7) Check.True(rolling, "구르기 0.25초 동안 계속 구르는 중 (" + t + ")");
                }
                if (dodge) Check.Equal(0, hitsDuringDodge, "구르는 동안 피해 0");
                return hitsDuringDodge + hitsAfter;
            }
            int control = Run(false);
            Check.True(control >= 2, "대조: 구르지 않으면 맞음 (" + control + "번)");
            Run(true);
        }

        // ---------- 3. 적 공격 준비 ----------

        [Test]
        public static void Contact_WindupPerTypeBeforeFirstHit()
        {
            int[] types = { Enemies.SlimeGreen, Enemies.ShadowWolf, Enemies.VoidEye, Enemies.LavaTroll, Enemies.Boar, Enemies.SlimeBlue, Enemies.Elite, Enemies.Boss };
            var seen = new HashSet<float>();
            foreach (int type in types)
            {
                var def = Enemies.Get(type);
                Check.True(def.AttackWindup >= 0.15f && def.AttackWindup <= 0.6f, def.Id + " 공격 준비 0.15~0.6초 (" + def.AttackWindup + ")");
                seen.Add(def.AttackWindup);
                var sim = Quiet();
                var s = sim.State;
                ClearSlots(s);
                var e = Wall(sim, type, s.Player.Pos + new Vec2(0.3f, 0f));
                e.Role = EnemyRole.Tank; // 역할 행동(돌진·사격·패턴) 빼고 접촉만
                int first = -1;
                for (int t = 1; t <= 40 && first < 0; t++)
                {
                    sim.Step(new InputFrame(Vec2.Zero));
                    if (HitsThisTick(s) > 0) first = t;
                }
                int want = (int)Math.Ceiling(def.AttackWindup / Balance.Dt - 1e-3);
                Check.Equal(want, first, def.Id + " 닿고 " + want + "틱(" + def.AttackWindup + "초) 뒤 첫 피해");
            }
            Check.True(seen.Count >= 3, "종류마다 다른 준비 시간(" + seen.Count + "가지)");
        }

        [Test]
        public static void Contact_WindupResetsWhenTouchBreaks()
        {
            var sim = Quiet();
            var s = sim.State;
            ClearSlots(s);
            var e = Wall(sim, Enemies.LavaTroll, s.Player.Pos + new Vec2(0.5f, 0f)); // 0.49초 = 15틱
            e.Role = EnemyRole.Swarm;
            for (int t = 0; t < 4; t++) sim.Step(new InputFrame(Vec2.Zero)); // 4틱 붙음
            for (int t = 0; t < 14; t++) sim.Step(new InputFrame(new Vec2(-1f, 0f))); // 떨어짐(플레이어가 더 빠름, 떨어지기까지 약 9틱)
            Check.Equal(100f, s.Player.Hp, "합쳐 15틱을 못 채워 안 맞음");
            Check.True(e.TouchTick < s.Tick, "떨어져 있음");
            // 다시 붙으면 처음부터 15틱
            e.Pos = s.Player.Pos + new Vec2(0.5f, 0f);
            s.Grid.Rebuild(s.Enemies);
            int first = -1;
            for (int t = 1; t <= 30 && first < 0; t++)
            {
                e.Pos = s.Player.Pos + new Vec2(0.5f, 0f);
                sim.Step(new InputFrame(Vec2.Zero));
                if (HitsThisTick(s) > 0) first = t;
            }
            Check.Equal(15, first, "떨어지면 준비가 0부터 다시(15틱)");
        }

        [Test]
        public static void Contact_ChargingBoarHitsWithoutWindup()
        {
            // 돌진 중인 멧돼지는 예고선이 선딜이라 닿는 틱에 바로 맞음
            var sim = Quiet();
            var s = sim.State;
            ClearSlots(s);
            var e = Wall(sim, Enemies.Boar, s.Player.Pos + new Vec2(0.6f, 0f));
            e.State = 2; e.StateTimer = 0.5f; e.Dir = new Vec2(-1f, 0f);
            sim.Step(new InputFrame(Vec2.Zero));
            Check.Equal(1, HitsThisTick(s), "돌진 중 = 준비 0");
        }

        // ---------- 4. 검사 근거리 베기 ----------

        static RunSim SlashLab(int level, Branch b)
        {
            var sim = new RunSim(new RunConfig { Seed = 3, AutoSpawn = false, Pillars = false, GodMode = true, JobId = "swordsman" });
            ClearSlots(sim.State);
            sim.State.Learn(0, SkillCatalog.Get("slash"), level, b);
            return sim;
        }

        static Enemy Dummy(RunSim sim, Vec2 pos)
        {
            var e = Spawner.SpawnEnemy(sim.State, Enemies.SlimeGreen, pos);
            e.Hp = e.MaxHp = 1e6f;
            e.Weight = 1e4f;
            return e;
        }

        [Test]
        public static void Slash_SwordsmanStartsWithMeleeSlash()
        {
            var sim = new RunSim(new RunConfig { Seed = 1, AutoSpawn = false, JobId = "swordsman" });
            var rt = sim.State.Slots[0];
            Check.Equal("slash", rt.Def.Id, "검사 기본 스킬 = 베기");
            Check.Equal(Emit.Arc, rt.Current.Emit, "근거리 부채꼴");
            Check.True(rt.Current.Radius <= 3f, "근거리(반경 3칸 이하)");
            Check.False(SkillCatalog.Get("sword_wave").IsBasic, "검기는 카드로 얻는 스킬");
            Check.True(Array.IndexOf(Jobs.Get("swordsman").SkillPool, "sword_wave") >= 0, "검기는 검사 카드 풀에 남음");
        }

        [Test]
        public static void Slash_HitsFrontConeOnlyAndNoProjectile()
        {
            var sim = SlashLab(1, Branch.None);
            var s = sim.State;
            var c = s.Player.Pos;
            var front = Dummy(sim, c + new Vec2(1.6f, 0f));
            var side = Dummy(sim, c + Vec2.FromAngle(50f) * 1.6f);  // 120° 안
            var back = Dummy(sim, c + new Vec2(-1.6f, 0f));
            var far = Dummy(sim, c + new Vec2(4.5f, 0f));             // 반경 2.2 밖
            s.Grid.Rebuild(s.Enemies);
            SkillSystem.CastNow(s, 0);
            int swings = 0;
            for (int t = 0; t < 3; t++)
            {
                sim.Step(new InputFrame(Vec2.Zero));
                for (int k = 0; k < s.Events.Count; k++) if (s.Events[k].Type == SimEventType.SlashSwing) swings++;
                Check.Equal(0, s.Projectiles.Count, "Lv.1은 날아가는 것 없음");
            }
            Check.Equal(1, swings, "한 번 벰");
            Check.True(front.Hp < front.MaxHp, "앞 적 맞음");
            Check.True(side.Hp < side.MaxHp, "부채꼴 옆 적 맞음");
            Check.Equal(back.MaxHp, back.Hp, "뒤 적 안 맞음");
            Check.Equal(far.MaxHp, far.Hp, "반경 밖 적 안 맞음");
        }

        [Test]
        public static void Slash_DoesNotSwingAtAir()
        {
            var sim = SlashLab(1, Branch.None);
            var s = sim.State;
            int fired = 0;
            for (int t = 0; t < 90; t++)
            {
                sim.Step(new InputFrame(Vec2.Zero));
                for (int k = 0; k < s.Events.Count; k++) if (s.Events[k].Type == SimEventType.SkillFired) fired++;
            }
            Check.Equal(0, fired, "닿을 적이 없으면 안 휘두름");
            Dummy(sim, s.Player.Pos + new Vec2(2.8f, 0f)); // 반경 + 1칸 안
            for (int t = 0; t < 45; t++)
            {
                sim.Step(new InputFrame(Vec2.Zero));
                for (int k = 0; k < s.Events.Count; k++) if (s.Events[k].Type == SimEventType.SkillFired) fired++;
            }
            Check.True(fired >= 1, "다가오는 적 쪽으로 휘두름");
        }

        /// <summary>단계별로 2초 돌려 보이는 것 요약: 베기 수·최대 반경·최대 반각·검기 수·베인 자국 수.</summary>
        static (int swings, float radius, float half, int waves, int marks) SlashShow(int level, Branch b)
        {
            var sim = SlashLab(level, b);
            var s = sim.State;
            var c = s.Player.Pos;
            for (int i = 0; i < 12; i++) Dummy(sim, c + Vec2.FromAngle(i * 30f) * 1.5f);
            int swings = 0, waves = 0, marks = 0;
            float radius = 0f, half = 0f;
            var seenProj = new HashSet<int>(); var seenField = new HashSet<int>();
            for (int t = 0; t < 60; t++)
            {
                sim.Step(new InputFrame(Vec2.Zero));
                for (int k = 0; k < s.Events.Count; k++) if (s.Events[k].Type == SimEventType.SlashSwing) swings++;
                for (int i = 0; i < s.Fields.Count; i++)
                {
                    var f = s.Fields[i];
                    if (!seenField.Add(f.Id)) continue;
                    if (f.Kind == FieldKind.Arc) { radius = Math.Max(radius, f.Radius); half = Math.Max(half, f.HalfAngleDeg); }
                    if (f.Kind == FieldKind.Area) marks++;
                }
                for (int i = 0; i < s.Projectiles.Count; i++) if (seenProj.Add(s.Projectiles[i].Id)) waves++;
            }
            return (swings, radius, half, waves, marks);
        }

        [Test]
        public static void Slash_EveryStageLooksDifferent()
        {
            var l1 = SlashShow(1, Branch.None);
            var l2 = SlashShow(2, Branch.None);
            var a3 = SlashShow(3, Branch.A);
            var a4 = SlashShow(4, Branch.A);
            var a5 = SlashShow(5, Branch.A);
            var b3 = SlashShow(3, Branch.B);
            var b4 = SlashShow(4, Branch.B);
            var b5 = SlashShow(5, Branch.B);
            Log.Info("베기 L1 " + l1 + " L2 " + l2 + " A3 " + a3 + " A4 " + a4 + " A5 " + a5 + " B3 " + b3 + " B4 " + b4 + " B5 " + b5);
            Check.True(l2.radius > l1.radius * 1.3f, "Lv.2 범위 +40%");
            Check.True(a3.swings >= l2.swings * 2 - 1, "A3 앞·뒤 두 번");
            Check.True(a4.swings >= a3.swings * 2 - 2, "A4 사방 네 번");
            Check.True(a5.waves >= 4 && a4.waves == 0, "A5 베기마다 검기(4방향)");
            Check.True(b3.half >= 89f && b3.radius > l2.radius, "B3 반원·더 큼");
            Check.True(b4.marks >= 3 && b3.marks == 0, "B4 베인 자국");
            Check.True(b5.waves >= 1 && b4.waves == 0, "B5 큰 검기");
        }

        [Test]
        public static void Slash_FourWayHitsBehind()
        {
            var sim = SlashLab(4, Branch.A);
            var s = sim.State;
            var c = s.Player.Pos;
            Dummy(sim, c + new Vec2(1.5f, 0f));
            var back = Dummy(sim, c + new Vec2(-1.5f, 0f));
            var up = Dummy(sim, c + new Vec2(0f, 1.5f));
            s.Grid.Rebuild(s.Enemies);
            SkillSystem.CastNow(s, 0);
            for (int t = 0; t < 15; t++) sim.Step(new InputFrame(Vec2.Zero));
            Check.True(back.Hp < back.MaxHp, "뒤도 벰");
            Check.True(up.Hp < up.MaxHp, "옆도 벰");
        }

        // ---------- 5. 창이 닫힌 직후 무적 ----------

        [Test]
        public static void Choice_ClosingGivesShortInvulnerability()
        {
            var sim = Quiet(7);
            var s = sim.State;
            var e = Wall(sim, Enemies.SlimeGreen, s.Player.Pos + new Vec2(0.3f, 0f));
            e.Role = EnemyRole.Tank;
            s.PendingLevelUps = 1;
            s.Phase = RunPhase.ChoosingCard;
            CardGenerator.Generate(s);
            Check.True(sim.Choose(0), "카드 고름");
            Check.Equal(RunPhase.Playing, s.Phase, "판으로 복귀");
            Check.Near(Balance.AfterChoiceIFrames, s.Player.IFrames, 1e-5, "무적 " + Balance.AfterChoiceIFrames + "초");
            bool shield = false;
            for (int k = 0; k < s.Events.Count; k++) if (s.Events[k].Type == SimEventType.ChoiceShield) shield = true;
            Check.True(shield, "무적 사건(보이는 쪽 깜빡임)");
            int ticks = (int)Math.Round(Balance.AfterChoiceIFrames / Balance.Dt);
            int hits = 0, firstHit = -1;
            for (int t = 1; t <= ticks + 20; t++)
            {
                sim.Step(new InputFrame(Vec2.Zero));
                if (HitsThisTick(s) > 0) { hits++; if (firstHit < 0) firstHit = t; }
            }
            Check.True(firstHit > ticks - 1, "무적 동안 안 맞음 (첫 피격 " + firstHit + "틱, 무적 " + ticks + "틱)");
            Check.True(hits >= 1, "무적이 끝나면 다시 맞음");

            // 건너뛰기·영혼 창도 같음
            var sim2 = Quiet(8);
            var s2 = sim2.State;
            s2.PendingLevelUps = 1; s2.Phase = RunPhase.ChoosingCard; CardGenerator.Generate(s2);
            Check.True(sim2.Skip(), "건너뛰기");
            Check.Near(Balance.AfterChoiceIFrames, s2.Player.IFrames, 1e-5, "건너뛰기 뒤에도 무적");
        }

        [Test]
        public static void Choice_ChainedWindowsShieldOnlyAtTheEnd()
        {
            // 레벨업 2번 연속: 첫 카드를 골라도 다음 카드 창이 열리면 무적 안 줌(판으로 돌아갈 때 한 번)
            var sim = Quiet(9);
            var s = sim.State;
            s.PendingLevelUps = 2; s.Phase = RunPhase.ChoosingCard; CardGenerator.Generate(s);
            Check.True(sim.Choose(0), "첫 카드");
            Check.Equal(RunPhase.ChoosingCard, s.Phase, "다음 카드 창");
            Check.Equal(0f, s.Player.IFrames, "아직 무적 아님");
            Check.True(sim.Choose(0), "둘째 카드");
            Check.Near(Balance.AfterChoiceIFrames, s.Player.IFrames, 1e-5, "판으로 돌아갈 때 무적");
        }

        // ---------- 6. 스킬 획득·강화 직후 틱: 할당 0 · 시간 ----------

        [Test]
        public static void Acquire_TicksAfterLearningAllocateNothing()
        {
            // 모든 액티브 스킬 × 모든 단계: 카드로 배우거나 올린 직후(궤도 다시 깔기·상시 장판 교체·즉시 발동)
            // 30틱 동안 틱 할당 0바이트, 한 틱 최악 시간 기록
            string[] ids = { "slash", "sword_wave", "whirl", "issen", "quick_shot", "piercing_shot", "arrow_rain",
                             "fire_bolt", "flame_cloak", "meteor", "throwing_knife", "powder_trap", "leap_shockwave" };
            (int lv, Branch b)[] stages = { (1, Branch.None), (2, Branch.None), (3, Branch.A), (4, Branch.A), (5, Branch.A), (3, Branch.B), (4, Branch.B), (5, Branch.B) };
            var sim = new RunSim(new RunConfig { Seed = 21, AutoSpawn = false, Pillars = false, GodMode = true, JobId = "swordsman" });
            var s = sim.State;
            var rng = new Rng(77);
            ClearSlots(s);
            void TopUp()
            {
                while (s.Enemies.Count < 200)
                {
                    var e = Spawner.SpawnEnemy(s, rng.Range(0, Enemies.Elite), s.Player.Pos + Vec2.FromAngle(rng.Range(0f, 360f)) * rng.Range(1f, 9f));
                    e.Hp = e.MaxHp = 1e9f;
                }
            }
            // 준비 운동: 모든 스킬을 한 번씩 돌려 풀·사건 배열이 다 자라게
            for (int i = 0; i < ids.Length; i++)
            {
                s.Slots[0].Clear();
                s.Learn(0, SkillCatalog.Get(ids[i]), 5, i % 2 == 0 ? Branch.A : Branch.B);
                for (int t = 0; t < 60; t++) { TopUp(); sim.Step(new InputFrame(Vec2.FromAngle(t * 7f))); }
            }
            long allocated = 0;
            double worst = 0;
            string worstAt = "";
            var sw = new System.Diagnostics.Stopwatch();
            var bad = new List<string>();
            foreach (var id in ids)
                foreach (var (lv, b) in stages)
                {
                    // 카드로 배우는 것과 같은 길: 값 해석 + Version++ + 즉시 발동 (틱 밖)
                    var rt = s.Slots[0];
                    rt.Clear();
                    s.Learn(0, SkillCatalog.Get(id), lv, b);
                    rt.Version++;
                    SkillSystem.CastNow(s, 0);
                    long here = 0;
                    for (int t = 0; t < 30; t++)
                    {
                        TopUp();
                        var input = new InputFrame(Vec2.FromAngle(t * 11f));
                        long before = GC.GetAllocatedBytesForCurrentThread();
                        sw.Restart();
                        sim.Step(input);
                        sw.Stop();
                        here += GC.GetAllocatedBytesForCurrentThread() - before;
                        double ms = sw.Elapsed.TotalMilliseconds;
                        if (ms > worst) { worst = ms; worstAt = id + " Lv." + lv + b; }
                    }
                    if (here != 0) bad.Add(id + " Lv." + lv + b + " " + here + "B");
                    allocated += here;
                }
            Log.Info("스킬 13 × 단계 8 획득 직후 30틱: 할당 " + allocated + "B, 한 틱 최악 " + worst.ToString("0.000") + "ms (" + worstAt + ")");
            Check.True(bad.Count == 0, "획득 직후 틱 할당 0바이트: " + string.Join(", ", bad));
            Check.True(worst <= 4.0, "획득 직후 한 틱 최악 ≤ 4ms (" + worst + ")");
        }
    }
}
