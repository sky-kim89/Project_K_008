using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using Vessel.Core.Bot;
using Vessel.Core.Content;
using Vessel.Core.Growth;
using Vessel.Core.Sim;
using Vessel.Core.Skills;
using Vessel.Core.Util;

namespace Vessel.Core.Tests
{
    /// <summary>M2: 스킬 단계·보이는 변화·발사 방식·분신·카드·필살기·회피 장착.</summary>
    public static class SkillTests
    {
        static readonly string[] Actives =
        {
            "slash", "sword_wave", "whirl", "issen", "quick_shot", "piercing_shot", "arrow_rain",
            "fire_bolt", "flame_cloak", "meteor", "throwing_knife", "powder_trap", "leap_shockwave",
        };

        static readonly (int level, Branch b, string name)[] Stages =
        {
            (1, Branch.None, "L1"), (2, Branch.None, "L2"), (3, Branch.A, "L3A"), (4, Branch.A, "L4A"), (5, Branch.A, "L5A"),
            (3, Branch.B, "L3B"), (4, Branch.B, "L4B"), (5, Branch.B, "L5B"),
        };

        // 인접 단계 쌍 (앞, 뒤) — Stages 번호
        static readonly (int, int)[] Pairs = { (0, 1), (1, 2), (2, 3), (3, 4), (1, 5), (5, 6), (6, 7) };

        /// <summary>시험장: 적 없음·무적·기둥 없음, 지정 스킬만 0번 칸에.</summary>
        static RunSim Lab(string skillId, int level, Branch b, string job = "swordsman")
        {
            var sim = new RunSim(new RunConfig { Seed = 3, AutoSpawn = false, Pillars = false, GodMode = true, JobId = job });
            var s = sim.State;
            for (int i = 0; i < s.Slots.Length; i++) s.Slots[i].Clear();
            s.Learn(0, SkillCatalog.Get(skillId), level, b);
            return sim;
        }

        static Enemy Dummy(RunSim sim, Vec2 pos, float weight = 1f)
        {
            var e = Spawner.SpawnEnemy(sim.State, Enemies.SlimeGreen, pos);
            e.Hp = e.MaxHp = 1e6f; // 1e9면 float에서 피해 25가 안 보임
            e.Weight = weight;
            return e;
        }

        // ---------- 단계 값 ----------

        [Test]
        public static void Stages_FireBoltPathsMatchTable()
        {
            var d = SkillCatalog.Get("fire_bolt");
            var l1 = SkillResolver.Resolve(d, 1, Branch.None);
            Check.Equal(1, l1.Count, "L1 개수");
            Check.Near(1.0, l1.Radius, 1e-6, "L1 폭발 반경 1칸");
            Check.Near(1.6, SkillResolver.Resolve(d, 2, Branch.None).Radius, 1e-6, "L2 폭발 1.6칸");
            var a5 = SkillResolver.Resolve(d, 5, Branch.A);
            Check.Equal(3, a5.BurstCount, "5A 3개 연달아");
            Check.True(a5.DistinctTargets, "5A 서로 다른 적");
            Check.Equal(3, a5.SplitCount, "5A 불똥 3개");
            Check.False(a5.Homing, "5A 유도 아님");
            var b5 = SkillResolver.Resolve(d, 5, Branch.B);
            Check.True(b5.Homing, "5B 유도");
            Check.Equal(1, b5.Count, "5B 1개");
            Check.Near(3.0, b5.Radius, 1e-6, "5B 대폭발 3칸");
            Check.Equal(0, b5.SplitCount, "5B 불똥 없음");
            Check.True(b5.TrailInterval > 0f && b5.LingerSeconds > 0f, "5B 불길 꼬리");
            Check.Near(12 * 1.6, b5.Damage, 1e-3, "Lv.5 피해 = Lv.1 × 1.6");
            Check.Equal(2, b5.ColorTier, "Lv.5 색 단계 2");
            Check.Equal(1, SkillResolver.Resolve(d, 3, Branch.A).ColorTier, "Lv.3 색 단계 1");
        }

        static readonly HashSet<string> NotVisible = new HashSet<string> { "Damage", "Cooldown", "ColorTier", "FxKey", "ScreenShake" };

        [Test]
        public static void Stages_EveryStepChangesSomethingVisible()
        {
            // 기획서 4.3 "모든 단계는 화면에서 보이는 변화 1개 이상": 피해·재사용·색·흔들림 말고 다른 값이 하나 이상 달라야 함
            var fields = typeof(SkillParams).GetFields(BindingFlags.Public | BindingFlags.Instance);
            var problems = new List<string>();
            foreach (var id in Actives)
            {
                var d = SkillCatalog.Get(id);
                foreach (var (x, y) in Pairs)
                {
                    var a = d.Stage(Stages[x].level, Stages[x].b);
                    var b = d.Stage(Stages[y].level, Stages[y].b);
                    var diff = new List<string>();
                    foreach (var f in fields)
                    {
                        if (NotVisible.Contains(f.Name)) continue;
                        if (!Equals(f.GetValue(a), f.GetValue(b))) diff.Add(f.Name);
                    }
                    if (diff.Count == 0) problems.Add(id + " " + Stages[x].name + "→" + Stages[y].name);
                }
            }
            Check.True(problems.Count == 0, "보이는 변화 없는 단계: " + string.Join(", ", problems));
        }

        /// <summary>
        /// 한 단계를 3초 돌려 "화면에 보이는 것"을 요약: 발사체·장판·분신의 수·크기·거리·궤적 종류, 폭발·고리·착지 수.
        /// View는 이 엔티티 상태를 그대로 그리므로, 요약이 다르면 화면도 다르다.
        /// </summary>
        static string Signature(string id, int level, Branch b)
        {
            var sim = Lab(id, level, b);
            var s = sim.State;
            var c = s.Player.Pos;
            for (int i = 0; i < 24; i++) Dummy(sim, c + Vec2.FromAngle(i * 15f) * (2.5f + (i % 3) * 1.5f));
            for (int i = 0; i < 12; i++) Dummy(sim, c + new Vec2(6f + (i % 4) * 0.5f, 2f + (i / 4) * 0.5f));
            var projIds = new HashSet<int>(); var fieldIds = new HashSet<int>(); var cloneIds = new HashSet<int>();
            var fieldKinds = new int[8];
            int maxProj = 0, maxFields = 0, maxClones = 0, explosions = 0, rings = 0, landings = 0, telegraphs = 0;
            float maxProjR = 0, maxProjDist = 0, maxFieldR = 0, maxFieldDur = 0, maxCloneLen = 0, maxKnock = 0, maxPull = 0;
            int homing = 0, bounce = 0, wall = 0, orbit = 0, returning = 0, circling = 0, follow = 0, slowed = 0, splitR = 0, lines = 0, trapPull = 0;
            float chainR = 0, arcHalf = 0;
            int swings = 0;
            for (int t = 0; t < 90; t++)
            {
                sim.Step(new InputFrame(Vec2.Zero));
                for (int k = 0; k < s.Events.Count; k++)
                {
                    var ev = s.Events[k];
                    if (ev.Type == SimEventType.Explosion) explosions++;
                    if (ev.Type == SimEventType.RingStart) rings++;
                    if (ev.Type == SimEventType.CloneLanded) landings++;
                    if (ev.Type == SimEventType.TelegraphStart) telegraphs++;
                    if (ev.Type == SimEventType.SlashSwing) swings++;
                }
                maxProj = Math.Max(maxProj, s.Projectiles.Count);
                for (int i = 0; i < s.Projectiles.Count; i++)
                {
                    var p = s.Projectiles[i];
                    if (projIds.Add(p.Id))
                    {
                        if (p.Homing) homing++;
                        if (p.BounceLeft > 0) bounce++;
                        if (p.WallBounceLeft > 0) wall++;
                        if (p.OrbitMode) orbit++;
                        if (p.ExplodeRadius > 0) splitR = Math.Max(splitR, (int)(p.ExplodeRadius * 10));
                    }
                    if (p.Phase == ProjectilePhase.Returning) returning++;
                    if (p.Phase == ProjectilePhase.Orbiting) circling++;
                    maxProjR = Math.Max(maxProjR, p.Radius);
                    maxProjDist = Math.Max(maxProjDist, Vec2.Distance(p.Pos, c));
                }
                maxFields = Math.Max(maxFields, s.Fields.Count);
                for (int i = 0; i < s.Fields.Count; i++)
                {
                    var f = s.Fields[i];
                    if (fieldIds.Add(f.Id)) { fieldKinds[(int)f.Kind]++; if (f.Follow) follow++; if (f.Kind == FieldKind.Line) lines++; }
                    if (f.Kind == FieldKind.Arc) arcHalf = Math.Max(arcHalf, f.HalfAngleDeg); // M7a 베기 각
                    maxFieldR = Math.Max(maxFieldR, f.Radius);
                    maxFieldDur = Math.Max(maxFieldDur, f.Duration);
                    maxPull = Math.Max(maxPull, f.Pull);
                    if (f.Kind == FieldKind.Trap && f.Triggered && f.PullTime > 0) trapPull++;
                    if (f.Kind == FieldKind.Trap && f.P != null) chainR = Math.Max(chainR, f.P.ChainRadius); // 보이는 쪽이 통 사이 도화선을 그림
                }
                maxClones = Math.Max(maxClones, s.Clones.Count);
                for (int i = 0; i < s.Clones.Count; i++)
                {
                    var cl = s.Clones[i];
                    cloneIds.Add(cl.Id);
                    maxCloneLen = Math.Max(maxCloneLen, Vec2.Distance(cl.From, cl.To));
                }
                for (int i = 0; i < s.Enemies.Count; i++)
                {
                    var e = s.Enemies[i];
                    if (e.KnockTime > 0) maxKnock = Math.Max(maxKnock, e.KnockVel.Length);
                    if (e.SlowTime > 0) slowed++;
                }
            }
            var sb = new StringBuilder();
            sb.Append("proj ").Append(projIds.Count).Append('/').Append(maxProj).Append(" r").Append(Math.Round(maxProjR, 2)).Append(" d").Append(Math.Round(maxProjDist * 2) / 2);
            sb.Append(" hom").Append(homing).Append(" bnc").Append(bounce).Append(" wall").Append(wall).Append(" orb").Append(orbit).Append(" ret").Append(returning > 0).Append(" circ").Append(circling > 0).Append(" exR").Append(splitR);
            sb.Append(" | fld ").Append(fieldIds.Count).Append('/').Append(maxFields).Append(" kinds ").Append(string.Join(",", fieldKinds)).Append(" r").Append(Math.Round(maxFieldR, 1)).Append(" dur").Append(Math.Round(maxFieldDur, 1)).Append(" fol").Append(follow).Append(" pull").Append(maxPull).Append(" tpull").Append(trapPull > 0).Append(" chain").Append(chainR);
            sb.Append(" | cln ").Append(cloneIds.Count).Append('/').Append(maxClones).Append(" len").Append(Math.Round(maxCloneLen * 2) / 2);
            sb.Append(" | ex").Append(explosions).Append(" ring").Append(rings).Append(" land").Append(landings).Append(" tele").Append(telegraphs).Append(" knock").Append(Math.Round(maxKnock)).Append(" slow").Append(slowed > 0);
            sb.Append(" | swing").Append(swings).Append(" arc").Append(arcHalf);
            return sb.ToString();
        }

        [Test]
        public static void Stages_EveryStepLooksDifferentInPlay()
        {
            var problems = new List<string>();
            foreach (var id in Actives)
            {
                var sig = new string[Stages.Length];
                for (int i = 0; i < Stages.Length; i++) sig[i] = Signature(id, Stages[i].level, Stages[i].b);
                foreach (var (x, y) in Pairs)
                    if (sig[x] == sig[y]) problems.Add(id + " " + Stages[x].name + "→" + Stages[y].name + " [" + sig[x] + "]");
                if (id == "fire_bolt" || id == "meteor")
                    for (int i = 0; i < Stages.Length; i++) Log.Info(id + " " + Stages[i].name + ": " + sig[i]);
            }
            Check.True(problems.Count == 0, "플레이에서 달라 보이지 않는 단계: " + string.Join("; ", problems));
        }

        // ---------- 발사 방식 ----------

        static List<Projectile> CastAndCollect(RunSim sim)
        {
            SkillSystem.CastNow(sim.State, 0);
            var list = new List<Projectile>();
            for (int i = 0; i < sim.State.Projectiles.Count; i++) list.Add(sim.State.Projectiles[i]);
            return list;
        }

        static float AngleOf(Vec2 v) { return MathX.Atan2(v.Y, v.X) * MathX.Rad2Deg; }

        [Test]
        public static void Emit_FanFiveEvenSpacing()
        {
            var sim = Lab("quick_shot", 4, Branch.A); // 5발, 50°
            Dummy(sim, sim.State.Player.Pos + new Vec2(5f, 0f));
            var list = CastAndCollect(sim);
            Check.Equal(5, list.Count, "5발");
            var angles = new List<float>();
            foreach (var p in list) angles.Add(AngleOf(p.Vel));
            angles.Sort();
            for (int i = 1; i < angles.Count; i++) Check.Near(12.5, angles[i] - angles[i - 1], 0.01, "간격 12.5°");
            Check.Near(0, (angles[0] + angles[4]) * 0.5, 0.01, "가운데 = 조준(적 쪽)");
        }

        [Test]
        public static void Emit_RadialTwelveEqual()
        {
            var sim = Lab("throwing_knife", 5, Branch.A);
            Dummy(sim, sim.State.Player.Pos + new Vec2(3f, 0f));
            var list = CastAndCollect(sim);
            Check.Equal(12, list.Count, "12개");
            var angles = new List<float>();
            foreach (var p in list) angles.Add((AngleOf(p.Vel) + 360f) % 360f);
            angles.Sort();
            for (int i = 1; i < angles.Count; i++) Check.Near(30, angles[i] - angles[i - 1], 0.01, "30° 등분");
        }

        [Test]
        public static void Emit_ReturnsComeBack()
        {
            var sim = Lab("throwing_knife", 3, Branch.B);
            var s = sim.State;
            Dummy(sim, s.Player.Pos + new Vec2(4f, 0f));
            CastAndCollect(sim);
            int id = s.Projectiles[0].Id;
            float far = 0f, lastDist = 0f;
            bool returned = false, gone = false;
            for (int t = 0; t < 120 && !gone; t++)
            {
                sim.Step(new InputFrame(Vec2.Zero));
                Projectile p = null;
                for (int i = 0; i < s.Projectiles.Count; i++) if (s.Projectiles[i].Id == id) p = s.Projectiles[i];
                if (p == null) { gone = true; break; }
                float d = Vec2.Distance(p.Pos, s.Player.Pos);
                far = Math.Max(far, d);
                if (p.Phase == ProjectilePhase.Returning) returned = true;
                lastDist = d;
            }
            Check.True(far >= 8f * 0.9f, "사거리까지 나감 (" + far + ")");
            Check.True(returned, "되돌아옴 단계");
            Check.True(gone, "손에 돌아와 사라짐");
            Check.True(lastDist < 2f, "마지막 위치가 출발점 근처 (" + lastDist + ")");
        }

        [Test]
        public static void Emit_LastArrowBouncesThreeTimes()
        {
            var sim = Lab("quick_shot", 5, Branch.B); // 6발 연사, 마지막 발만 3번 튐
            var s = sim.State;
            var c = s.Player.Pos;
            for (int i = 0; i < 6; i++) Dummy(sim, c + new Vec2(3f + i * 2f, (i % 2) * 2f));
            SkillSystem.CastNow(s, 0);
            int lastId = -1, maxBounceSeen = 0, bouncers = 0;
            var hitByLast = new HashSet<Vec2>();
            for (int t = 0; t < 90; t++)
            {
                sim.Step(new InputFrame(Vec2.Zero));
                for (int i = 0; i < s.Projectiles.Count; i++)
                {
                    var p = s.Projectiles[i];
                    if (p.BounceLeft > maxBounceSeen) { maxBounceSeen = p.BounceLeft; lastId = p.Id; bouncers++; }
                }
                for (int k = 0; k < s.Events.Count; k++)
                    if (s.Events[k].Type == SimEventType.ProjectileHit && s.Events[k].Id == lastId) hitByLast.Add(s.Events[k].Pos);
            }
            Check.Equal(1, bouncers, "튀는 화살은 1발");
            Check.Equal(3, maxBounceSeen, "튀는 화살은 1발, 3번");
            Check.Equal(4, hitByLast.Count, "첫 적 + 3번 튀어 4번 맞힘");
        }

        [Test]
        public static void Emit_OrbitCountAndRadius()
        {
            var sim = Lab("whirl", 4, Branch.B);
            var s = sim.State;
            SkillSystem.CastNow(s, 0);
            for (int t = 0; t < 10; t++) sim.Step(new InputFrame(new Vec2(1f, 0f)));
            int n = 0;
            for (int i = 0; i < s.Projectiles.Count; i++)
            {
                var p = s.Projectiles[i];
                if (!p.OrbitMode) continue;
                n++;
                Check.Near(2.2, Vec2.Distance(p.Pos, s.Player.Pos), 0.05, "궤도 반경 2.2칸(움직여도 따라옴)");
            }
            Check.Equal(4, n, "칼날 4개");
            sim.State.Slots[0].Level = 5; // 단계가 바뀌면 다시 깔림
            sim.State.Slots[0].Current = SkillResolver.Resolve(SkillCatalog.Get("whirl"), 5, Branch.B);
            sim.State.Slots[0].Version++;
            SkillSystem.CastNow(s, 0);
            sim.Step(new InputFrame(Vec2.Zero));
            n = 0;
            for (int i = 0; i < s.Projectiles.Count; i++) if (s.Projectiles[i].OrbitMode) n++;
            Check.Equal(6, n, "5B 칼날 6개(옛 4개는 사라짐)");
        }

        [Test]
        public static void Emit_DensestAreaPicksTheCrowd()
        {
            var sim = Lab("meteor", 1, Branch.None);
            var s = sim.State;
            var crowd = s.Player.Pos + new Vec2(-6f, 4f);
            for (int i = 0; i < 10; i++) Dummy(sim, crowd + Vec2.FromAngle(i * 36f) * 0.4f);
            for (int i = 0; i < 3; i++) Dummy(sim, s.Player.Pos + new Vec2(5f, -2f + i * 0.3f));
            s.Grid.Rebuild(s.Enemies);
            SkillSystem.CastNow(s, 0);
            Check.Equal(1, s.Fields.Count, "운석 1개");
            Check.True(Vec2.Distance(s.Fields[0].Pos, crowd) < 1f, "가장 밀집한 곳: " + s.Fields[0].Pos + " vs " + crowd);
            Check.True(s.Fields[0].Delay > 0f, "그림자 예고 먼저");
        }

        [Test]
        public static void Emit_MeteorRainCountsAndAftershocks()
        {
            foreach (var (lv, b, impacts) in new[] { (1, Branch.None, 1), (3, Branch.A, 3), (4, Branch.A, 5), (5, Branch.A, 7), (5, Branch.B, 3) })
            {
                var sim = Lab("meteor", lv, b);
                var s = sim.State;
                for (int i = 0; i < 8; i++) Dummy(sim, s.Player.Pos + new Vec2(4f + i, 3f));
                s.Grid.Rebuild(s.Enemies);
                SkillSystem.CastNow(s, 0);
                int hits = 0;
                for (int t = 0; t < 120; t++)
                {
                    sim.Step(new InputFrame(Vec2.Zero));
                    for (int k = 0; k < s.Events.Count; k++) if (s.Events[k].Type == SimEventType.TelegraphHit) hits++;
                }
                Check.Equal(impacts, hits, "메테오 Lv" + lv + b + " 착탄 수");
            }
        }

        [Test]
        public static void Trap_BarrelChainAndPull()
        {
            var sim = Lab("powder_trap", 4, Branch.B);
            var s = sim.State;
            var p = s.Slots[0].Current;
            s.Slots[0].Clear(); // 자동 시전 덫이 안 끼게
            Vec2 pa = s.Player.Pos + new Vec2(4f, 0f), pb = s.Player.Pos + new Vec2(8f, 0f), pc = s.Player.Pos + new Vec2(-12f, 0f);
            Fields.SpawnTrap(s, 10, 0, 1, pa, p.Radius, p.Damage, p, 0);
            Fields.SpawnTrap(s, 10, 0, 1, pb, p.Radius, p.Damage, p, 0);
            Fields.SpawnTrap(s, 10, 0, 1, pc, p.Radius, p.Damage, p, 0);
            var e = Dummy(sim, s.Player.Pos + new Vec2(4f, 0.2f));
            e.Speed = 0f;
            int explosions = 0;
            bool atA = false, atB = false, atC = false;
            for (int t = 0; t < 30; t++)
            {
                sim.Step(new InputFrame(Vec2.Zero));
                for (int k = 0; k < s.Events.Count; k++)
                {
                    var ev = s.Events[k];
                    if (ev.Type != SimEventType.Explosion) continue;
                    explosions++;
                    if (Vec2.Distance(ev.Pos, pa) < 0.1f) atA = true;
                    if (Vec2.Distance(ev.Pos, pb) < 0.1f) atB = true;
                    if (Vec2.Distance(ev.Pos, pc) < 0.1f) atC = true;
                }
            }
            Check.True(atA, "밟힌 통이 터짐");
            Check.True(atB, "5칸 안 통이 연쇄로 터짐");
            Check.False(atC, "멀리 있는 통은 그대로");
            Check.Equal(2, explosions, "폭발 2번");
        }

        // ---------- 분신 ----------

        [Test]
        public static void Clone_BodyStaysAndOnlyLineIsHit()
        {
            var sim = Lab("issen", 1, Branch.None);
            var s = sim.State;
            var start = s.Player.Pos;
            var onLine = Dummy(sim, start + new Vec2(3f, 0f));
            var onLine2 = Dummy(sim, start + new Vec2(5f, 0.3f));
            var off = Dummy(sim, start + new Vec2(3f, 2.5f));
            foreach (var e in new[] { onLine, onLine2, off }) e.Speed = 0f;
            s.Grid.Rebuild(s.Enemies);
            SkillSystem.CastNow(s, 0);
            Check.Equal(1, s.Clones.Count, "분신 1개");
            for (int t = 0; t < 30; t++) sim.Step(new InputFrame(Vec2.Zero));
            Check.Equal(start.X, s.Player.Pos.X, "본체 x 그대로");
            Check.Equal(start.Y, s.Player.Pos.Y, "본체 y 그대로");
            Check.True(onLine.Hp < onLine.MaxHp && onLine2.Hp < onLine2.MaxHp, "선 위 적은 맞음");
            Check.Equal(off.MaxHp, off.Hp, "선 밖 적은 안 맞음");
            Check.Equal(0, s.Clones.Count, "분신은 사라짐");
        }

        [Test]
        public static void Clone_CountsPerStage()
        {
            foreach (var (lv, b, want) in new[] { (1, Branch.None, 1), (3, Branch.A, 3), (4, Branch.A, 5), (5, Branch.A, 5), (3, Branch.B, 1) })
            {
                var sim = Lab("issen", lv, b);
                Dummy(sim, sim.State.Player.Pos + new Vec2(3f, 0f));
                sim.State.Grid.Rebuild(sim.State.Enemies);
                SkillSystem.CastNow(sim.State, 0);
                Check.Equal(want, sim.State.Clones.Count, "일섬 Lv" + lv + b + " 분신 수");
            }
        }

        [Test]
        public static void Clone_LeapLandsRepeatsPlusOne()
        {
            foreach (var (lv, b, landings) in new[] { (1, Branch.None, 1), (3, Branch.A, 3), (4, Branch.A, 5), (5, Branch.A, 7) })
            {
                var sim = Lab("leap_shockwave", lv, b);
                var s = sim.State;
                var start = s.Player.Pos;
                for (int i = 0; i < 6; i++) { var e = Dummy(sim, start + new Vec2(5f, i * 0.4f)); e.Speed = 0f; }
                s.Grid.Rebuild(s.Enemies);
                SkillSystem.CastNow(s, 0);
                int n = 0;
                for (int t = 0; t < 150; t++)
                {
                    sim.Step(new InputFrame(Vec2.Zero));
                    for (int k = 0; k < s.Events.Count; k++) if (s.Events[k].Type == SimEventType.CloneLanded) n++;
                }
                Check.Equal(landings, n, "도약 Lv" + lv + b + " 착지 수(Repeats + 1, 5A는 추가 분신 2)");
                Check.Equal(start.X, s.Player.Pos.X, "본체 그대로");
            }
        }

        [Test]
        public static void Clone_DodgeEquipCarriesBody()
        {
            var sim = Lab("issen", 4, Branch.A);
            var s = sim.State;
            Check.False(sim.EquipDodge(0), "Lv.4는 장착 불가");
            s.Learn(0, SkillCatalog.Get("issen"), 5, Branch.A);
            Check.Equal(0, sim.DodgeEquipCandidate(), "Lv.5 이동형 = 후보");
            Check.True(sim.EquipDodge(0), "Lv.5 장착");
            var start = s.Player.Pos;
            bool invulnerable = false;
            sim.Step(new InputFrame(new Vec2(1f, 0f), true));
            for (int t = 0; t < 10; t++)
            {
                if (s.Player.Carried && s.Player.Invulnerable) invulnerable = true;
                sim.Step(new InputFrame(Vec2.Zero));
            }
            Check.True(invulnerable, "날아가는 동안 무적");
            Check.Near(start.X + 9f, s.Player.Pos.X, 0.3, "본체가 일섬 거리(9칸)만큼 이동");
            Check.False(s.Player.Carried, "도착 뒤 조작 복귀");
            Check.True(s.Player.DodgeCooldown > 3f, "구르기 재사용 대기 적용");
        }

        // ---------- 개수 상한 ----------

        [Test]
        public static void Cap_CountOverTwelveTurnsIntoDamage()
        {
            var d = SkillCatalog.Get("throwing_knife");
            var p = SkillResolver.Resolve(d, 5, Branch.A, 3);
            Check.Equal(12, p.Count, "12로 자름");
            Check.Near(d.L5A.Damage * 1.3, p.Damage, 1e-3, "넘친 3개 → 피해 +30%");
            var q = SkillResolver.Resolve(d, 5, Branch.A, 0);
            Check.Near(d.L5A.Damage, q.Damage, 1e-6, "안 넘치면 그대로");
        }

        // ---------- 카드 ----------

        static RunState CardState(string job = "fire_mage", ulong seed = 1)
        {
            var sim = new RunSim(new RunConfig { Seed = seed, JobId = job, AutoSpawn = false, Pillars = false });
            return sim.State;
        }

        static void Offer(RunState s, int level)
        {
            s.Level = level;
            s.PendingLevelUps = 1;
            s.Phase = RunPhase.ChoosingCard;
            CardGenerator.Generate(s);
        }

        [Test]
        public static void Cards_StartIsBasicSkillOnly()
        {
            foreach (var job in Jobs.All)
            {
                var s = CardState(job.Id);
                Check.Equal(1, s.ActiveCount, job.Id + " 액티브 1개");
                Check.Equal(job.BasicSkill, s.Slots[0].Def.Id, job.Id + " 기본 스킬");
                Check.Equal(1, s.Slots[0].Level, job.Id + " Lv.1");
                Check.True(s.Ultimate.IsEmpty, "필살기 없음");
            }
        }

        [Test]
        public static void Cards_LevelTwoIsTwoNewPlusBasic()
        {
            for (ulong seed = 1; seed <= 20; seed++)
            {
                var s = CardState("archer", seed);
                Offer(s, 2);
                int nw = 0, basic = 0;
                for (int i = 0; i < s.OfferCount; i++)
                {
                    if (s.Offer[i].Kind == CardKind.NewSkill) nw++;
                    if (s.Offer[i].Kind == CardKind.SkillUpgrade && s.Offer[i].Slot == 0) basic++;
                }
                Check.Equal(3, s.OfferCount, "3장");
                Check.Equal(2, nw, "새 스킬 2");
                Check.Equal(1, basic, "기본 강화 1");
            }
        }

        [Test]
        public static void Cards_NoNewSkillWhenSlotsFullAndNoDuplicates()
        {
            var s = CardState("swordsman");
            string[] five = { "sword_wave", "whirl", "issen", "throwing_knife", "powder_trap" };
            for (int i = 0; i < 5; i++) s.Learn(i, SkillCatalog.Get(five[i]), 1, Branch.None);
            for (int round = 0; round < 300; round++)
            {
                Offer(s, 6 + round % 10);
                for (int i = 0; i < s.OfferCount; i++)
                {
                    Check.True(s.Offer[i].Kind != CardKind.NewSkill, "칸이 차면 새 스킬 0장");
                    for (int j = i + 1; j < s.OfferCount; j++) Check.False(s.Offer[i].SameAs(s.Offer[j]), "같은 카드 중복");
                }
            }
        }

        [Test]
        public static void Cards_BranchPairThenFixed()
        {
            var s = CardState("fire_mage");
            s.Learn(0, SkillCatalog.Get("fire_bolt"), 2, Branch.None);
            bool sawPair = false;
            for (int round = 0; round < 200 && !sawPair; round++)
            {
                Offer(s, 8);
                for (int i = 0; i < s.OfferCount; i++)
                {
                    var c = s.Offer[i];
                    if (c.Kind != CardKind.SkillUpgrade || c.Slot != 0) continue;
                    Check.True(c.IsBranch, "Lv.2 → 3 강화는 분기 카드");
                    Check.True(i + 1 < s.OfferCount && s.Offer[i + 1].IsBranch && s.Offer[i + 1].Branch == Branch.B && c.Branch == Branch.A, "A·B 나란히");
                    sawPair = true;
                    break;
                }
            }
            Check.True(sawPair, "분기 카드가 나옴");

            // A를 고르면 이후 B 단계는 안 나옴
            var sim = new RunSim(new RunConfig { Seed = 2, JobId = "fire_mage", AutoSpawn = false, Pillars = false });
            var st = sim.State;
            st.Learn(0, SkillCatalog.Get("fire_bolt"), 2, Branch.None);
            int guard = 0;
            while (st.Slots[0].Level < 3 && guard++ < 500)
            {
                Offer(st, 8);
                int pick = -1;
                for (int i = 0; i < st.OfferCount; i++) if (st.Offer[i].Slot == 0 && st.Offer[i].Branch == Branch.A) pick = i;
                if (pick >= 0) sim.Choose(pick);
            }
            Check.Equal(Branch.A, st.Slots[0].Branch, "A 고정");
            for (int round = 0; round < 300; round++)
            {
                Offer(st, 9);
                for (int i = 0; i < st.OfferCount; i++)
                    if (st.Offer[i].Slot == 0) Check.Equal(Branch.A, st.Offer[i].Branch, "이후 카드도 A 갈래");
            }
        }

        [Test]
        public static void Cards_RerollAndSkip()
        {
            var sim = new RunSim(new RunConfig { Seed = 4, AutoSpawn = false, Pillars = false });
            var s = sim.State;
            Offer(s, 3);
            Check.True(sim.Reroll(), "다시 뽑기 1");
            Check.True(sim.Reroll(), "다시 뽑기 2");
            Check.False(sim.Reroll(), "3번째는 안 됨");
            Check.Equal(0, s.RerollsLeft, "남은 횟수 0");
            s.Player.Hp = 50f;
            Check.True(sim.Skip(), "건너뛰기");
            Check.Near(65, s.Player.Hp, 1e-3, "체력 15% 회복");
            Check.Equal(RunPhase.Playing, s.Phase, "판으로 복귀");
        }

        [Test]
        public static void Cards_StatOnlyWhenNothingElse()
        {
            var s = CardState("swordsman");
            Offer(s, 8);
            for (int i = 0; i < s.OfferCount; i++) Check.True(s.Offer[i].Kind != CardKind.Stat, "낼 게 있으면 스탯 없음");
            string[] five = { "sword_wave", "whirl", "issen", "throwing_knife", "powder_trap" };
            for (int i = 0; i < 5; i++) s.Learn(i, SkillCatalog.Get(five[i]), 5, Branch.A);
            // M3: 재능·패시브도 낼 게 없게(칸을 채우고 전부 최고 단계)
            foreach (var t in Talents.All) if (Talents.InPool(s, t)) while (Talents.LevelOf(s, t) < t.MaxLevel && Talents.Raise(s, t)) { }
            foreach (var p in Passives.All) while (PassiveRules.LevelOf(s, p) < p.MaxLevel && PassiveRules.Raise(s, p)) { }
            Offer(s, 8);
            Check.Equal(1, s.OfferCount, "다 완성이면 스탯 1장만");
            Check.Equal(CardKind.Stat, s.Offer[0].Kind, "스탯 카드");
        }

        [Test]
        public static void Cards_TypeWeightsFirstCard()
        {
            // 첫 장의 종류 비율 = 40 : 25 : 20 : 15 (넷 다 후보가 있을 때, 기획서 4.2)
            var s = CardState("swordsman", 77);
            s.Learn(1, SkillCatalog.Get("whirl"), 3, Branch.A);   // 분기 카드가 안 끼게 Lv.3 이상
            s.Learn(0, SkillCatalog.Get("sword_wave"), 3, Branch.B);
            var count = new int[6];
            const int N = 10000;
            for (int i = 0; i < N; i++)
            {
                Offer(s, 10);
                count[(int)s.Offer[0].Kind]++;
            }
            Check.Near(0.40, count[(int)CardKind.SkillUpgrade] / (double)N, 0.03, "첫 장이 강화일 비율");
            Check.Near(0.25, count[(int)CardKind.NewSkill] / (double)N, 0.03, "첫 장이 새 스킬일 비율");
            Check.Near(0.20, count[(int)CardKind.Talent] / (double)N, 0.03, "첫 장이 재능일 비율");
            Check.Near(0.15, count[(int)CardKind.Passive] / (double)N, 0.03, "첫 장이 패시브일 비율");
        }

        [Test]
        public static void Cards_UltimateGuaranteedAtTwenty()
        {
            for (ulong seed = 1; seed <= 10; seed++)
            {
                var s = CardState("archer", seed);
                Offer(s, 19);
                for (int i = 0; i < s.OfferCount; i++) Check.True(s.Offer[i].Kind != CardKind.Ultimate, "Lv.19엔 없음");
                Offer(s, 20);
                bool has = false;
                for (int i = 0; i < s.OfferCount; i++) if (s.Offer[i].Kind == CardKind.Ultimate) has = true;
                Check.True(has, "Lv.20 카드에 필살기");
            }
        }

        [Test]
        public static void Cards_ChooseCastsImmediatelyAndRaisesStage()
        {
            var sim = new RunSim(new RunConfig { Seed = 5, JobId = "fire_mage", AutoSpawn = false, Pillars = false });
            var s = sim.State;
            s.Slots[0].CooldownLeft = 5f;
            Offer(s, 2);
            int basic = -1;
            for (int i = 0; i < s.OfferCount; i++) if (s.Offer[i].Kind == CardKind.SkillUpgrade) basic = i;
            int before = s.Projectiles.Count;
            Check.True(sim.Choose(basic), "고름");
            Check.Equal(2, s.Slots[0].Level, "Lv.2");
            Check.True(s.Projectiles.Count > before, "고른 즉시 한 번 발동(대상 없어도)");
            bool stageUp = false;
            for (int k = 0; k < s.Events.Count; k++) if (s.Events[k].Type == SimEventType.SkillStageUp) stageUp = true;
            Check.True(stageUp, "SkillStageUp 사건");
        }

        [Test]
        public static void Ultimate_FiresOnInput()
        {
            var sim = new RunSim(new RunConfig { Seed = 6, JobId = "swordsman", AutoSpawn = false, Pillars = false, GodMode = true });
            var s = sim.State;
            Offer(s, 20);
            int u = -1;
            for (int i = 0; i < s.OfferCount; i++) if (s.Offer[i].Kind == CardKind.Ultimate) u = i;
            sim.Choose(u);
            Check.False(s.Ultimate.IsEmpty, "필살기 받음");
            sim.Step(new InputFrame(Vec2.Zero));
            int before = s.Projectiles.Count;
            sim.Step(new InputFrame(Vec2.Zero, false, true));
            Check.True(s.Projectiles.Count >= before + 12, "Q → 검의 폭풍 12갈래");
            Check.True(s.Ultimate.CooldownLeft > 40f, "재사용 45초");
        }

        // ---------- 결정론·성능 (스킬 5개 Lv.5) ----------

        static RunSim Loaded(ulong seed)
        {
            var sim = new RunSim(new RunConfig { Seed = seed, JobId = "fire_mage", GodMode = true, AutoSpawn = false });
            var s = sim.State;
            s.Learn(0, SkillCatalog.Get("fire_bolt"), 5, Branch.A);
            s.Learn(1, SkillCatalog.Get("meteor"), 5, Branch.A);
            s.Learn(2, SkillCatalog.Get("flame_cloak"), 5, Branch.B);
            s.Learn(3, SkillCatalog.Get("throwing_knife"), 5, Branch.A);
            s.Learn(4, SkillCatalog.Get("leap_shockwave"), 5, Branch.A);
            return sim;
        }

        [Test]
        public static void Performance_FiveSkillsAtLevelFive()
        {
            var sim = Loaded(9);
            var s = sim.State;
            var rng = new Rng(4321);
            var bot = new SimpleBot(9);
            void TopUp()
            {
                while (s.Enemies.Count < 300)
                {
                    var e = Spawner.SpawnEnemy(s, rng.Range(0, Enemies.Count), new Vec2(rng.Range(2f, 62f), rng.Range(2f, 62f)));
                    e.Hp = e.MaxHp = 1e9f;
                }
                while (s.Pickups.Count < 400) Pickups.Drop(s, new Vec2(rng.Range(1f, 63f), rng.Range(1f, 63f)), 1f);
                while (bot.Resolve(sim)) { }
            }
            int tick = 0;
            for (int i = 0; i < 300; i++) { TopUp(); sim.Step(new InputFrame(Vec2.FromAngle(tick++ * 2f))); }
            long allocated = 0;
            var sw = new System.Diagnostics.Stopwatch();
            double sum = 0, max = 0;
            int maxProj = 0, maxFields = 0, maxClones = 0;
            for (int i = 0; i < 2000; i++)
            {
                TopUp();
                var input = new InputFrame(Vec2.FromAngle(tick++ * 2f));
                long before = GC.GetAllocatedBytesForCurrentThread();
                sw.Restart();
                sim.Step(input);
                sw.Stop();
                if (i < 1000) allocated += GC.GetAllocatedBytesForCurrentThread() - before;
                double ms = sw.Elapsed.TotalMilliseconds;
                sum += ms;
                if (ms > max) max = ms;
                maxProj = Math.Max(maxProj, s.Projectiles.Count);
                maxFields = Math.Max(maxFields, s.Fields.Count);
                maxClones = Math.Max(maxClones, s.Clones.Count);
            }
            double avg = sum / 2000;
            Log.Info("Lv.5 스킬 5개 + 적 300 + 구슬 400: 틱 평균 " + avg.ToString("0.000") + "ms, 최악 " + max.ToString("0.000") + "ms, 할당 " + allocated + "B, 최대 발사체 " + maxProj + " 장판 " + maxFields + " 분신 " + maxClones);
            Check.Equal(0L, allocated, "1,000틱 할당 0바이트");
            Check.True(avg <= 1.0, "평균 ≤ 1.0ms (" + avg + ")");
            Check.True(max <= 3.0, "최악 ≤ 3ms (" + max + ")");
        }

        [Test]
        public static void Determinism_WithSkillsAndCards()
        {
            string Run(ulong seed, string job)
            {
                var sim = new RunSim(new RunConfig { Seed = seed, JobId = job, AutoUltimate = true });
                var bot = new SimpleBot(seed);
                while (sim.State.Tick < 5400 && sim.State.Phase != RunPhase.Ended) bot.Play(sim);
                var s = sim.State;
                var sb = new StringBuilder();
                sb.Append(s.Tick).Append(' ').Append(s.Kills).Append(' ').Append(s.Level).Append(' ').Append(s.Player.Pos).Append(' ').Append(s.RngFingerprint);
                for (int i = 0; i < s.Slots.Length; i++) if (!s.Slots[i].IsEmpty) sb.Append(' ').Append(s.Slots[i].Def.Id).Append(s.Slots[i].Level).Append(s.Slots[i].Branch);
                return sb.ToString();
            }
            foreach (var job in new[] { "swordsman", "archer", "fire_mage" })
            {
                string a = Run(21, job), b = Run(21, job), c = Run(22, job);
                Check.Equal(a, b, job + " 같은 시드 같은 결과");
                Check.NotEqual(a, c, job + " 다른 시드 다른 결과");
            }
        }
    }
}
