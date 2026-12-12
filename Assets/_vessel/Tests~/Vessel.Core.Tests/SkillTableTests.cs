using System;
using System.Collections.Generic;
using Vessel.Core.Content;
using Vessel.Core.Sim;
using Vessel.Core.Skills;
using Vessel.Core.Util;

namespace Vessel.Core.Tests
{
    /// <summary>
    /// M2b: 기획서 4.4 단계표의 "보이는 변화"를 스킬마다 한 칸씩 플레이로 확인.
    /// 한 번 발동(CastNow)한 뒤 몇 초 돌려 화면에 그려질 엔티티(발사체·장판·분신)와 사건을 센다.
    /// (화염탄·메테오·일섬·도약 개수·튀는 화살·덫 연쇄·회피 장착은 SkillTests에 따로 있음)
    /// </summary>
    public static class SkillTableTests
    {
        sealed class Stats
        {
            public int Shots;                         // 스킬이 직접 쏜 발사체(불똥 제외)
            public readonly List<Vec2> ShotDirs = new List<Vec2>();
            public readonly List<Vec2> ShotStarts = new List<Vec2>();
            public readonly List<float> ShotRadii = new List<float>();
            public float MaxShotRadius;
            public int Splits;
            public readonly int[] FieldsByKind = new int[8];
            public float MaxFieldRadius, MaxAreaRadius;
            public int FollowFields, TrapsDepth1, MaxFieldsAlive;
            public bool TrapPulled, AreaAliveEveryTick = true, SawSlow, SawReturning, SawCircling;
            public int MaxOrbit; public float OrbitDistMin = float.MaxValue, OrbitDistMax;
            public int Explosions, Rings, Impacts, Clones, Landings;
            public float MaxKnockSpeed, MaxPull;
        }

        static Stats Run(string id, int level, Branch b, int ticks, bool moving = false, int castsAllowed = 1)
        {
            var sim = new RunSim(new RunConfig { Seed = 3, AutoSpawn = false, Pillars = false, GodMode = true });
            var s = sim.State;
            for (int i = 0; i < s.Slots.Length; i++) s.Slots[i].Clear();
            s.Learn(0, SkillCatalog.Get(id), level, b);
            var c = s.Player.Pos;
            for (int i = 0; i < 24; i++) Dummy(s, c + Vec2.FromAngle(i * 15f + 7f) * (3f + (i % 3) * 1.5f));
            for (int i = 0; i < 12; i++) Dummy(s, c + new Vec2(6f + (i % 4) * 0.5f, 2f + (i / 4) * 0.5f));
            s.Grid.Rebuild(s.Enemies);
            var st = new Stats();
            var seenP = new HashSet<int>(); var seenF = new HashSet<int>(); var seenC = new HashSet<int>();
            SkillSystem.CastNow(s, 0);
            Collect(s, st, seenP, seenF, seenC, true);
            int casts = 1;
            for (int t = 0; t < ticks; t++)
            {
                if (casts >= castsAllowed && s.Slots[0].CooldownLeft < 0.1f && s.Slots[0].VolleysLeft == 0) s.Slots[0].CooldownLeft = 5f; // 한 번만 보게 막음
                float before = s.Slots[0].CooldownLeft;
                sim.Step(new InputFrame(moving ? new Vec2(1f, 0.3f).Normalized : Vec2.Zero));
                if (s.Slots[0].CooldownLeft > before + 0.01f) casts++;
                Collect(s, st, seenP, seenF, seenC, false);
            }
            return st;
        }

        static void Dummy(RunState s, Vec2 pos)
        {
            var e = Spawner.SpawnEnemy(s, Enemies.SlimeGreen, pos);
            e.Hp = e.MaxHp = 1e6f;
            e.Speed = 1f;
        }

        static void Collect(RunState s, Stats st, HashSet<int> seenP, HashSet<int> seenF, HashSet<int> seenC, bool initial)
        {
            for (int k = 0; k < s.Events.Count; k++)
            {
                var ev = s.Events[k];
                if (ev.Type == SimEventType.Explosion) st.Explosions++;
                if (ev.Type == SimEventType.RingStart) st.Rings++;
                if (ev.Type == SimEventType.TelegraphHit) st.Impacts++;
                if (ev.Type == SimEventType.CloneLanded) st.Landings++;
            }
            int orbit = 0;
            for (int i = 0; i < s.Projectiles.Count; i++)
            {
                var p = s.Projectiles[i];
                if (seenP.Add(p.Id))
                {
                    if (p.P == null) st.Splits++;
                    else if (!p.OrbitMode)
                    {
                        st.Shots++;
                        st.ShotDirs.Add(p.Vel.Normalized);
                        st.ShotStarts.Add(p.Origin);
                        st.ShotRadii.Add(p.Radius);
                    }
                }
                if (p.P != null) st.MaxShotRadius = Math.Max(st.MaxShotRadius, p.Radius);
                if (p.Phase == ProjectilePhase.Returning) st.SawReturning = true;
                if (p.Phase == ProjectilePhase.Orbiting) st.SawCircling = true;
                if (p.OrbitMode)
                {
                    orbit++;
                    float d = Vec2.Distance(p.Pos, s.Player.Pos);
                    st.OrbitDistMin = Math.Min(st.OrbitDistMin, d);
                    st.OrbitDistMax = Math.Max(st.OrbitDistMax, d);
                }
            }
            st.MaxOrbit = Math.Max(st.MaxOrbit, orbit);
            bool anyArea = false;
            st.MaxFieldsAlive = Math.Max(st.MaxFieldsAlive, s.Fields.Count);
            for (int i = 0; i < s.Fields.Count; i++)
            {
                var f = s.Fields[i];
                if (f.Dead) continue;
                if (seenF.Add(f.Id))
                {
                    st.FieldsByKind[(int)f.Kind]++;
                    if (f.Follow) st.FollowFields++;
                    if (f.Kind == FieldKind.Trap && f.Depth == 1) st.TrapsDepth1++;
                }
                if (f.Kind == FieldKind.Area) { anyArea = true; st.MaxAreaRadius = Math.Max(st.MaxAreaRadius, f.Radius); }
                st.MaxFieldRadius = Math.Max(st.MaxFieldRadius, f.Radius);
                st.MaxPull = Math.Max(st.MaxPull, f.Pull);
                if (f.Kind == FieldKind.Trap && f.Triggered && f.PullTime > 0.2f) st.TrapPulled = true;
            }
            if (!initial && !anyArea) st.AreaAliveEveryTick = false;
            for (int i = 0; i < s.Clones.Count; i++) if (seenC.Add(s.Clones[i].Id)) st.Clones++;
            for (int i = 0; i < s.Enemies.Count; i++)
            {
                var e = s.Enemies[i];
                if (e.KnockTime > 0f) st.MaxKnockSpeed = Math.Max(st.MaxKnockSpeed, e.KnockVel.Length);
                if (e.SlowTime > 0f) st.SawSlow = true;
            }
        }

        static float Deg(Vec2 v) { return (float)(Math.Atan2(v.Y, v.X) * 180.0 / Math.PI); }

        static int Backward(Stats st)
        {
            // 첫 발 방향 기준 뒤쪽(90° 넘게 벌어진) 발 수
            int n = 0;
            for (int i = 0; i < st.ShotDirs.Count; i++) if (Vec2.Dot(st.ShotDirs[i], st.ShotDirs[0]) < -0.2f) n++;
            return n;
        }

        // ---------------- 검사 ----------------

        [Test]
        public static void Table_SwordWave()
        {
            var l1 = Run("sword_wave", 1, Branch.None, 10);
            Check.Equal(1, l1.Shots, "L1 검기 1개");
            Check.Near(0.45, l1.MaxShotRadius, 1e-4, "L1 반폭 0.45");
            var l2 = Run("sword_wave", 2, Branch.None, 10);
            Check.Near(0.63, l2.MaxShotRadius, 1e-4, "L2 폭 +40%");
            var a3 = Run("sword_wave", 3, Branch.A, 10);
            Check.Equal(2, a3.Shots, "3A 앞·뒤 2개");
            Check.Equal(1, Backward(a3), "3A 뒤로 1개");
            var a4 = Run("sword_wave", 4, Branch.A, 10);
            Check.Equal(3, a4.Shots, "4A 앞 2 + 뒤 1");
            var a5 = Run("sword_wave", 5, Branch.A, 10);
            Check.Equal(4, a5.Shots, "5A 십자 4개");
            for (int i = 1; i < 4; i++)
            {
                float dot = Vec2.Dot(a5.ShotDirs[i], a5.ShotDirs[0]);
                Check.True(Math.Abs(dot) < 0.01f || dot < -0.99f, "5A 90° 간격 (" + dot + ")");
            }
            var b3 = Run("sword_wave", 3, Branch.B, 10);
            Check.Near(0.9, b3.MaxShotRadius, 1e-4, "3B 폭 2배");
            var b4 = Run("sword_wave", 4, Branch.B, 45);
            Check.True(b4.FieldsByKind[(int)FieldKind.Area] >= 3, "4B 베인 자국(꼬리 장판) " + b4.FieldsByKind[(int)FieldKind.Area]);
            Check.Equal(0, b3.FieldsByKind[(int)FieldKind.Area], "3B엔 자국 없음");
            var b5 = Run("sword_wave", 5, Branch.B, 120);
            Check.True(b5.SawReturning, "5B 되돌아옴");
            Check.False(b4.SawReturning, "4B는 안 돌아옴");
        }

        [Test]
        public static void Table_Whirl()
        {
            var l1 = Run("whirl", 1, Branch.None, 30);
            Check.Equal(1, l1.Impacts, "L1 1바퀴");
            Check.Near(1.5, l1.MaxFieldRadius, 1e-4, "L1 반경 1.5");
            var l2 = Run("whirl", 2, Branch.None, 30);
            Check.Near(2.2, l2.MaxFieldRadius, 1e-4, "L2 반경 2.2");
            var a3 = Run("whirl", 3, Branch.A, 60);
            Check.Equal(3, a3.Impacts, "3A 3바퀴");
            Check.Equal(0f, a3.MaxPull, "3A 끌어당김 없음");
            var a4 = Run("whirl", 4, Branch.A, 60);
            Check.True(a4.MaxPull > 0f, "4A 끌어당김");
            var a5 = Run("whirl", 5, Branch.A, 60);
            Check.Equal(1, a5.Rings, "5A 마지막 바퀴 고리 퍼짐");
            Check.Equal(0, a4.Rings, "4A 고리 없음");
            var b3 = Run("whirl", 3, Branch.B, 30);
            Check.Equal(2, b3.MaxOrbit, "3B 칼날 2");
            Check.Equal(4, Run("whirl", 4, Branch.B, 30).MaxOrbit, "4B 칼날 4");
            var b5 = Run("whirl", 5, Branch.B, 60);
            Check.Equal(6, b5.MaxOrbit, "5B 칼날 6");
            Check.True(b5.OrbitDistMax - b5.OrbitDistMin > 1.2f, "5B 궤도가 넓어졌다 좁아졌다 (" + b5.OrbitDistMin + "~" + b5.OrbitDistMax + ")");
            Check.True(b3.OrbitDistMax - b3.OrbitDistMin < 0.2f, "3B 궤도는 고정");
        }

        [Test]
        public static void Table_Issen()
        {
            var l1 = Run("issen", 1, Branch.None, 30);
            Check.Equal(0, l1.FieldsByKind[(int)FieldKind.Line], "L1 벤 선 안 남음");
            var l2 = Run("issen", 2, Branch.None, 30);
            Check.Equal(1, l2.FieldsByKind[(int)FieldKind.Line], "L2 벤 선 0.5초");
            var b3 = Run("issen", 3, Branch.B, 40);
            Check.Equal(2, b3.FieldsByKind[(int)FieldKind.Line], "3B 갔다 오며 선 2번");
            var b4 = Run("issen", 4, Branch.B, 50);
            Check.True(b4.FieldsByKind[(int)FieldKind.Line] >= 4, "4B 늦게 터지는 선 추가");
            Check.True(b4.Explosions >= 2, "4B 0.5초 뒤 한 번 더 터짐");
            var b5 = Run("issen", 5, Branch.B, 50);
            Check.True(b5.Impacts >= 1 || b5.FieldsByKind[(int)FieldKind.Impact] >= 1, "5B 끝점 회전 베기");
            Check.Equal(0, b4.FieldsByKind[(int)FieldKind.Impact], "4B 회전 없음");
        }

        // ---------------- 궁수 ----------------

        [Test]
        public static void Table_QuickShot()
        {
            Check.Equal(1, Run("quick_shot", 1, Branch.None, 15).Shots, "L1 1발");
            Check.Equal(2, Run("quick_shot", 2, Branch.None, 15).Shots, "L2 2연사");
            Check.Equal(3, Run("quick_shot", 3, Branch.A, 15).Shots, "3A 부채 3");
            Check.Equal(5, Run("quick_shot", 4, Branch.A, 15).Shots, "4A 5");
            var a5 = Run("quick_shot", 5, Branch.A, 15);
            Check.Equal(10, a5.Shots, "5A 7 + 뒤 3");
            Check.Equal(3, Backward(a5), "5A 뒤로 3");
            Check.Equal(4, Run("quick_shot", 3, Branch.B, 20).Shots, "3B 4연발");
            var b4 = Run("quick_shot", 4, Branch.B, 25);
            Check.Equal(6, b4.Shots, "4B 6연발");
            Check.True(b4.ShotRadii[5] > b4.ShotRadii[0] * 1.5f, "4B 뒤 발일수록 굵어짐 (" + b4.ShotRadii[0] + " → " + b4.ShotRadii[5] + ")");
        }

        [Test]
        public static void Table_PiercingShot()
        {
            var l1 = Run("piercing_shot", 1, Branch.None, 20);
            Check.Equal(1, l1.Shots, "L1 1발");
            Check.Near(0.35, l1.MaxShotRadius, 1e-4, "L1 굵기");
            Check.Near(0.52, Run("piercing_shot", 2, Branch.None, 20).MaxShotRadius, 1e-4, "L2 +50%");
            var a3 = Run("piercing_shot", 3, Branch.A, 5);
            Check.Equal(2, a3.Shots, "3A 평행 2");
            Check.True(Vec2.Dot(a3.ShotDirs[0], a3.ShotDirs[1]) > 0.999f, "3A 같은 방향(평행)");
            Check.True(Vec2.Distance(a3.ShotStarts[0], a3.ShotStarts[1]) > 0.7f, "3A 옆으로 떨어져 나감");
            Check.Equal(3, Run("piercing_shot", 4, Branch.A, 5).Shots, "4A 3");
            var a5 = Run("piercing_shot", 5, Branch.A, 30);
            Check.True(a5.FieldsByKind[(int)FieldKind.Area] >= 5, "5A 지나간 줄기가 남음");
            var b3 = Run("piercing_shot", 3, Branch.B, 20);
            var l2 = Run("piercing_shot", 2, Branch.None, 20);
            Check.True(b3.MaxKnockSpeed > l2.MaxKnockSpeed * 3f, "3B 꿰어 밀고 감 (" + l2.MaxKnockSpeed + " → " + b3.MaxKnockSpeed + ")");
            var b4 = Run("piercing_shot", 4, Branch.B, 40);
            Check.True(b4.Explosions >= 1, "4B 끝점 폭발");
            Check.Equal(0, b3.Explosions, "3B 폭발 없음");
        }

        [Test]
        public static void Table_PiercingShotWallBounce()
        {
            var sim = new RunSim(new RunConfig { Seed = 3, AutoSpawn = false, Pillars = false, GodMode = true });
            var s = sim.State;
            for (int i = 0; i < s.Slots.Length; i++) s.Slots[i].Clear();
            s.Learn(0, SkillCatalog.Get("piercing_shot"), 5, Branch.B);
            s.Player.Pos = new Vec2(56f, 32f);
            Dummy(s, new Vec2(60f, 32f));
            s.Grid.Rebuild(s.Enemies);
            SkillSystem.CastNow(s, 0);
            bool flipped = false;
            for (int t = 0; t < 30; t++)
            {
                sim.Step(new InputFrame(Vec2.Zero));
                for (int i = 0; i < s.Projectiles.Count; i++) if (s.Projectiles[i].P != null && s.Projectiles[i].Vel.X < 0f) flipped = true;
            }
            Check.True(flipped, "5B 벽에서 튕겨 되돌아옴");
        }

        [Test]
        public static void Table_ArrowRain()
        {
            var l1 = Run("arrow_rain", 1, Branch.None, 20);
            Check.Equal(1, l1.FieldsByKind[(int)FieldKind.Area], "L1 원 1곳");
            Check.Near(2, l1.MaxAreaRadius, 1e-4, "L1 반경 2");
            Check.Near(3, Run("arrow_rain", 2, Branch.None, 20).MaxAreaRadius, 1e-4, "L2 반경 3");
            Check.Equal(3, Run("arrow_rain", 3, Branch.A, 20).FieldsByKind[(int)FieldKind.Area], "3A 3곳");
            var a4 = Run("arrow_rain", 4, Branch.A, 20);
            Check.Equal(5, a4.FieldsByKind[(int)FieldKind.Area], "4A 5곳");
            var a5 = Run("arrow_rain", 5, Branch.A, 40);
            Check.True(a5.FieldsByKind[(int)FieldKind.Impact] >= 1 && a5.Explosions >= 1, "5A 겹친 자리 폭발");
            Check.Equal(0, a4.FieldsByKind[(int)FieldKind.Impact], "4A 겹침 폭발 없음");
            var b3 = Run("arrow_rain", 3, Branch.B, 60, true);
            Check.Equal(1, b3.FollowFields, "3B 따라다님");
            Check.False(b3.SawSlow, "3B 둔화 없음");
            var b4 = Run("arrow_rain", 4, Branch.B, 60, true);
            Check.Near(4, b4.MaxAreaRadius, 1e-4, "4B 반경 4");
            Check.True(b4.SawSlow, "4B 느려짐");
            var b5 = Run("arrow_rain", 5, Branch.B, 240, true, 99);
            Check.True(b5.AreaAliveEveryTick, "5B 멈추지 않음(8초 내내)");
            Check.False(Run("arrow_rain", 4, Branch.B, 240, true, 99).AreaAliveEveryTick, "4B는 끊김(4초 비 → 2초 쉼)");
        }

        // ---------------- 화염마법사 ----------------

        [Test]
        public static void Table_FlameCloak()
        {
            var l1 = Run("flame_cloak", 1, Branch.None, 20, true);
            Check.Equal(1, l1.FollowFields, "L1 몸 주위 불 고리(따라다님)");
            Check.Near(1.5, l1.MaxAreaRadius, 1e-4, "L1 반경 1.5");
            Check.Near(2.2, Run("flame_cloak", 2, Branch.None, 20).MaxAreaRadius, 1e-4, "L2 반경 2.2");
            Check.Equal(3, Run("flame_cloak", 3, Branch.A, 20).MaxOrbit, "3A 불구슬 3");
            var a4 = Run("flame_cloak", 4, Branch.A, 60);
            Check.Equal(5, a4.MaxOrbit, "4A 5");
            Check.Equal(0, a4.Explosions, "4A 구슬은 안 터짐");
            var a5 = Run("flame_cloak", 5, Branch.A, 90, false, 99);
            Check.True(a5.Explosions >= 2, "5A 닿으면 떨어져 터짐 (" + a5.Explosions + ")");
            Check.Equal(5, a5.MaxOrbit, "5A 다시 생겨 5개 유지");
            var b3 = Run("flame_cloak", 3, Branch.B, 30);
            Check.Equal(1, b3.Rings, "3B 맥동 1겹");
            var b4 = Run("flame_cloak", 4, Branch.B, 30);
            Check.True(b4.MaxAreaRadius >= 4f, "4B 퍼진 자리 불 장판(반경 4)");
            Check.True(b3.MaxAreaRadius < 4f, "3B 장판 없음");
            Check.Equal(2, Run("flame_cloak", 5, Branch.B, 30).Rings, "5B 맥동 2겹");
        }

        // ---------------- 공통 ----------------

        [Test]
        public static void Table_ThrowingKnife()
        {
            Check.Equal(1, Run("throwing_knife", 1, Branch.None, 5).Shots, "L1 1");
            Check.Equal(2, Run("throwing_knife", 2, Branch.None, 5).Shots, "L2 2");
            Check.Equal(5, Run("throwing_knife", 3, Branch.A, 5).Shots, "3A 5");
            Check.Equal(7, Run("throwing_knife", 4, Branch.A, 5).Shots, "4A 7");
            var a5 = Run("throwing_knife", 5, Branch.A, 5);
            Check.Equal(12, a5.Shots, "5A 전방위 12");
            var b3 = Run("throwing_knife", 3, Branch.B, 60);
            Check.Equal(2, b3.Shots, "3B 2개");
            Check.True(b3.SawReturning, "3B 손으로 돌아옴");
            var b4 = Run("throwing_knife", 4, Branch.B, 60);
            Check.Equal(3, b4.Shots, "4B 3개");
            Check.True(b4.MaxShotRadius > 0.3f, "4B 돌아올 때 굵어짐 (" + b4.MaxShotRadius + ")");
            Check.True(b3.MaxShotRadius < 0.21f, "3B는 안 굵어짐");
            var b5 = Run("throwing_knife", 5, Branch.B, 90);
            Check.True(b5.SawCircling, "5B 몸 주위를 한 바퀴");
            Check.False(b4.SawCircling, "4B는 바로 돌아옴");
        }

        [Test]
        public static void Table_PowderTrap()
        {
            Check.Equal(1, Run("powder_trap", 1, Branch.None, 25).FieldsByKind[(int)FieldKind.Trap], "L1 덫 1");
            Check.Equal(2, Run("powder_trap", 2, Branch.None, 25).FieldsByKind[(int)FieldKind.Trap], "L2 덫 2(차례로)");
            Check.Equal(4, Run("powder_trap", 3, Branch.A, 5).FieldsByKind[(int)FieldKind.Trap], "3A 흩뿌림 4");
            Check.Equal(6, Run("powder_trap", 4, Branch.A, 5).FieldsByKind[(int)FieldKind.Trap], "4A 6");
            var a5 = Run("powder_trap", 5, Branch.A, 90);
            Check.True(a5.TrapsDepth1 >= 2, "5A 터진 자리에 작은 덫 다시 생김 (" + a5.TrapsDepth1 + ")");
            var b3 = Run("powder_trap", 3, Branch.B, 90);
            Check.Equal(1, b3.FieldsByKind[(int)FieldKind.Trap], "3B 큰 통 1");
            Check.True(b3.MaxFieldRadius >= 3f, "3B 반경 3");
            Check.True(b3.FieldsByKind[(int)FieldKind.Area] >= 1, "3B 불 장판");
            Check.False(b3.TrapPulled, "3B 끌어당김 없음");
            Check.True(Run("powder_trap", 5, Branch.B, 90).TrapPulled, "5B 끌어당긴 뒤 폭발");
        }

        [Test]
        public static void Table_LeapShockwave()
        {
            var l1 = Run("leap_shockwave", 1, Branch.None, 30);
            Check.Equal(1, l1.Landings, "L1 착지 1");
            Check.Near(2, l1.MaxFieldRadius, 1e-4, "L1 충격파 2칸");
            var l2 = Run("leap_shockwave", 2, Branch.None, 30);
            Check.Near(3, l2.MaxFieldRadius, 1e-4, "L2 3칸");
            Check.True(l2.MaxKnockSpeed > l1.MaxKnockSpeed, "L2 밀쳐 냄 커짐");
            var b3 = Run("leap_shockwave", 3, Branch.B, 40);
            Check.Near(4.5, b3.MaxFieldRadius, 1e-4, "3B 4.5칸");
            Check.Equal(1, b3.FieldsByKind[(int)FieldKind.Crack], "3B 금 간 땅");
            var b4 = Run("leap_shockwave", 4, Branch.B, 60);
            Check.True(b4.FieldsByKind[(int)FieldKind.Impact] >= 5, "4B 돌기둥 4 + 충격파 1");
            var b5 = Run("leap_shockwave", 5, Branch.B, 60);
            Check.Equal(1, b5.Rings, "5B 금이 한 번 더 퍼짐");
            Check.Equal(0, b4.Rings, "4B 퍼짐 없음");
        }
    }
}
