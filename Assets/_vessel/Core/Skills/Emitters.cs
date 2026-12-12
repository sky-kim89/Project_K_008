using Vessel.Core.Content;
using Vessel.Core.Sim;
using Vessel.Core.Util;

namespace Vessel.Core.Skills
{
    /// <summary>
    /// Emit별 발사 (계획 M2 Emitters.cs). 스킬 값(SkillParams)을 그대로 개수·크기·궤적으로 옮긴다 —
    /// "보이는 강화"는 전부 여기서 엔티티 수·반경·궤적 종류로 바뀐다.
    /// force = 카드를 고른 직후 즉시 발동(대상이 없어도 바라보는 쪽으로).
    /// </summary>
    public static class Emitters
    {
        /// <summary>재사용 대기가 끝난 칸을 발동. 발동했으면 true.</summary>
        public static bool Cast(RunState s, int slot, SkillRuntime rt, bool force)
        {
            SkillParams p = rt.Current;
            if (p == null) return false;
            switch (p.Emit)
            {
                case Emit.Nearest:
                case Emit.Fan:
                case Emit.Burst:
                case Emit.Radial:
                case Emit.MoveDir:
                case Emit.TrailDrop:
                    return StartVolleys(s, slot, rt, force);
                case Emit.DensestArea: return CastDensest(s, slot, rt, force);
                case Emit.AroundSelf: return CastAroundSelf(s, slot, rt, force);
                case Emit.Orbit: return CastOrbit(s, slot, rt);
                case Emit.FollowArea: return CastFollowArea(s, slot, rt);
                case Emit.CloneDash: return CastDash(s, slot, rt, force);
                case Emit.CloneLeap: return CastLeap(s, slot, rt, force);
                case Emit.Arc: return CastArc(s, slot, rt, force);
            }
            return false;
        }

        // ---------------- 발사체 (연사 포함) ----------------

        static bool StartVolleys(RunState s, int slot, SkillRuntime rt, bool force)
        {
            SkillParams p = rt.Current;
            float seek = p.Emit == Emit.TrailDrop ? 12f : p.Range + (p.Emit == Emit.MoveDir ? 2f : 0f);
            int t = s.Grid.Nearest(s.Player.Pos, seek);
            if (t < 0 && !force) return false;
            Vec2 aim = p.Emit == Emit.MoveDir || t < 0 ? s.Player.Facing : (s.Enemies[t].Pos - s.Player.Pos).Normalized;
            if (aim.LengthSq <= 0f) aim = s.Player.Facing;
            rt.AimX = aim.X;
            rt.AimY = aim.Y;
            rt.VolleysLeft = p.BurstCount > 1 ? p.BurstCount : 1;
            rt.VolleyIndex = 0;
            rt.VolleyTimer = 0f;
            FireVolley(s, slot, rt);
            s.Events.Add(SimEventType.SkillFired, slot, s.Player.Pos, p.Damage, rt.Def.Index);
            return true;
        }

        /// <summary>연사 한 번. SkillSystem이 BurstGap마다 부름.</summary>
        public static void FireVolley(RunState s, int slot, SkillRuntime rt)
        {
            SkillParams p = rt.Current;
            int k = rt.VolleyIndex;
            rt.VolleyIndex++;
            rt.VolleysLeft--;
            rt.VolleyTimer = p.BurstGap;
            Player pl = s.Player;

            if (p.Emit == Emit.TrailDrop) { DropTraps(s, slot, rt); return; }

            Vec2 aim = new Vec2(rt.AimX, rt.AimY);
            if (p.Emit == Emit.Nearest || p.Emit == Emit.Burst || p.Emit == Emit.Fan)
            {
                // 연사는 발마다 다시 조준. "서로 다른 적"이면 k번째로 가까운 적
                int want = p.DistinctTargets ? k + 1 : 1;
                int n = Targeting.NearestK(s, pl.Pos, p.Range, want, s.TargetScratch);
                if (n > 0)
                {
                    int idx = s.TargetScratch[n - 1];
                    Vec2 d = (s.Enemies[idx].Pos - pl.Pos).Normalized;
                    if (d.LengthSq > 0f) aim = d;
                }
            }
            if (p.Emit == Emit.MoveDir) aim = pl.Facing;

            float sizeMul = 1f + p.BurstGrow * k;
            int bounce = p.Bounce + (k == (p.BurstCount > 1 ? p.BurstCount : 1) - 1 ? p.LastBounce : 0);
            float aimDeg = MathX.Atan2(aim.Y, aim.X) * MathX.Rad2Deg;

            int count = p.Count < 1 ? 1 : p.Count;
            if (p.Emit == Emit.Radial)
            {
                for (int i = 0; i < count; i++) Shoot(s, slot, rt, pl.Pos, Vec2.FromAngle(aimDeg + 360f * i / count), sizeMul, bounce);
            }
            else if (p.ParallelGap > 0f)
            {
                Vec2 side = new Vec2(-aim.Y, aim.X);
                for (int i = 0; i < count; i++)
                {
                    float off = (i - (count - 1) * 0.5f) * p.ParallelGap;
                    Shoot(s, slot, rt, pl.Pos + side * off, aim, sizeMul, bounce);
                }
            }
            else
            {
                Spread(s, slot, rt, pl.Pos, aimDeg, count, p.SpreadDeg, sizeMul, bounce);
            }
            if (p.BackCount > 0) Spread(s, slot, rt, pl.Pos, aimDeg + 180f, p.BackCount, p.BackSpreadDeg, sizeMul, 0);
        }

        static void Spread(RunState s, int slot, SkillRuntime rt, Vec2 from, float centerDeg, int count, float spreadDeg, float sizeMul, int bounce)
        {
            if (count == 1) { Shoot(s, slot, rt, from, Vec2.FromAngle(centerDeg), sizeMul, bounce); return; }
            float spread = spreadDeg > 0f ? spreadDeg : 10f * (count - 1);
            for (int i = 0; i < count; i++)
            {
                float a = centerDeg - spread * 0.5f + spread * i / (count - 1);
                Shoot(s, slot, rt, from, Vec2.FromAngle(a), sizeMul, bounce);
            }
        }

        static void Shoot(RunState s, int slot, SkillRuntime rt, Vec2 from, Vec2 dir, float sizeMul, int bounce)
        {
            SkillParams p = rt.Current;
            float speed = p.Speed > 0f ? p.Speed : 10f;
            float range = p.Range > 0f ? p.Range : 8f;
            var proj = Combat.SpawnProjectile(s, rt.Def.Index, from, dir * speed, p.Size * sizeMul, p.Damage, range / speed + 0.25f, p.Pierce, p.Knockback);
            if (proj == null) return;
            proj.Slot = slot;
            proj.P = p;
            proj.ColorTier = p.ColorTier;
            proj.MaxRange = range;
            proj.BounceLeft = bounce;
            proj.WallBounceLeft = p.WallBounce;
            proj.ExplodeRadius = p.Radius;
            proj.SplitCount = p.SplitCount;
            proj.SplitShare = p.SplitDamageShare;
            proj.ExplodeAtEnd = p.ExplodeAtEnd;
            proj.Homing = p.Homing;
            proj.TrailTimer = p.TrailInterval;
        }

        static void DropTraps(RunState s, int slot, SkillRuntime rt)
        {
            SkillParams p = rt.Current;
            Player pl = s.Player;
            int count = p.ScatterRadius > 0f ? (p.Count < 1 ? 1 : p.Count) : 1;
            for (int i = 0; i < count; i++)
            {
                Vec2 at = pl.Pos;
                if (p.ScatterRadius > 0f)
                    at = pl.Pos + Vec2.FromAngle(360f * i / count + s.CombatRng.Range(-20f, 20f)) * s.CombatRng.Range(p.ScatterRadius * 0.4f, p.ScatterRadius);
                Fields.SpawnTrap(s, rt.Def.Index, slot, p.ColorTier, Movement.ClampToMap(at, 0.4f), p.Radius, p.Damage, p, 0);
            }
        }

        // ---------------- 범위 ----------------

        static bool CastDensest(RunState s, int slot, SkillRuntime rt, bool force)
        {
            SkillParams p = rt.Current;
            Vec2[] spots = s.SpotScratch;
            int want = p.Count < 1 ? 1 : p.Count;
            int n = Targeting.DensestSpots(s, s.Player.Pos, p.Range, want, spots);
            if (n == 0 && !force) return false;
            if (n == 0) { spots[0] = Movement.ClampToMap(s.Player.Pos + s.Player.Facing * 4f, 1f); n = 1; }
            // 밀집 칸이 모자라면 첫 자리 둘레에 흩뿌림(개수는 단계 값 그대로 보이게)
            for (int i = n; i < want; i++)
                spots[i] = Movement.ClampToMap(spots[0] + Vec2.FromAngle(360f * i / want + 30f) * (p.Radius * 1.3f + 0.5f), 1f);
            int idx = rt.Def.Index;
            for (int i = 0; i < want; i++)
            {
                if (p.Duration > 0f)
                {
                    // 화살비: 원 안에 Duration 동안 쏟아짐
                    Fields.SpawnArea(s, idx, slot, p.ColorTier, spots[i], p.Radius, p.Duration, p.Damage, p.SlowShare, false);
                }
                else
                {
                    // 메테오: 그림자 예고 → 착탄 (+여진·잔류·불똥)
                    var f = Fields.SpawnImpact(s, idx, slot, p.ColorTier, spots[i], p.Radius, p.Delay + p.BurstGap * i, p.Damage, p.Knockback, p);
                    if (f != null) { f.RepeatsLeft = p.Repeats; f.RepeatGap = p.RepeatGap; }
                }
            }
            if (p.OverlapBlast && p.Duration > 0f)
            {
                // 원끼리 겹치면 그 자리 폭발
                for (int a = 0; a < want; a++)
                    for (int b = a + 1; b < want; b++)
                    {
                        if (Vec2.Distance(spots[a], spots[b]) >= p.Radius * 2f) continue;
                        Fields.SpawnImpact(s, idx, slot, p.ColorTier, (spots[a] + spots[b]) * 0.5f, 1.6f, p.Duration * 0.5f, p.Damage, 0.8f, null);
                    }
            }
            s.Events.Add(SimEventType.SkillFired, slot, s.Player.Pos, p.Damage, idx);
            return true;
        }

        static bool CastAroundSelf(RunState s, int slot, SkillRuntime rt, bool force)
        {
            SkillParams p = rt.Current;
            if (!force && s.Grid.Nearest(s.Player.Pos, p.Radius + 0.5f) < 0) return false;
            var f = Fields.SpawnImpact(s, rt.Def.Index, slot, p.ColorTier, s.Player.Pos, p.Radius, 0f, p.Damage, p.Knockback, p);
            if (f == null) return false;
            f.Follow = true;
            f.Pull = p.Pull;
            f.RepeatsLeft = p.Repeats;
            f.RepeatGap = p.RepeatGap;
            f.Duration = f.TimeLeft = p.Duration > 0f ? p.Duration : 0.3f;
            f.LastOfSeries = p.Repeats == 0;
            s.Events.Add(SimEventType.SkillFired, slot, s.Player.Pos, p.Damage, rt.Def.Index);
            return true;
        }

        /// <summary>
        /// 근거리 베기(M7a): 베기 반경 + 1칸 안의 가장 가까운 적 쪽(없으면 바라보는 쪽)으로 부채꼴. 방향이 여럿이면
        /// 앞 → 뒤(→ 왼쪽 → 오른쪽) 차례로 SwingGap 간격. 베기 하나 = Arc 장판 하나(플레이어를 따라감, Fields.UpdateArc가 판정).
        /// 닿을 적이 없으면 안 휘두름(force면 휘두름).
        /// </summary>
        static bool CastArc(RunState s, int slot, SkillRuntime rt, bool force)
        {
            SkillParams p = rt.Current;
            Player pl = s.Player;
            int t = s.Grid.Nearest(pl.Pos, p.Radius + 1f);
            if (t < 0 && !force) return false;
            Vec2 aim = t >= 0 ? (s.Enemies[t].Pos - pl.Pos).Normalized : pl.Facing;
            if (aim.LengthSq <= 0f) aim = pl.Facing;
            float aimDeg = MathX.Atan2(aim.Y, aim.X) * MathX.Rad2Deg;
            int dirs = p.SwingDirs < 1 ? 1 : p.SwingDirs;
            for (int k = 0; k < dirs; k++)
            {
                // 2 = 앞·뒤, 4 = 앞·뒤·왼·오른 (차례가 눈에 보이게 반대쪽부터)
                float deg = aimDeg + (k == 1 ? 180f : k == 2 ? 90f : k == 3 ? -90f : 0f);
                Fields.SpawnArc(s, rt.Def.Index, slot, p.ColorTier, pl.Pos, Vec2.FromAngle(deg), p.ArcDeg * 0.5f, p.Radius, p.SwingGap * k, p.Damage, p.Knockback, p);
            }
            s.Events.Add(SimEventType.SkillFired, slot, pl.Pos, p.Damage, rt.Def.Index);
            return true;
        }

        /// <summary>베기 끝에 날아가는 검기(M7a 베기 Lv.5). 피해 = Damage × WaveShare.</summary>
        public static void ShootWave(RunState s, int slot, int skillIndex, int tier, SkillParams p, Vec2 from, Vec2 dir)
        {
            float speed = p.Speed > 0f ? p.Speed : 10f;
            float range = p.Range > 0f ? p.Range : 8f;
            var proj = Combat.SpawnProjectile(s, skillIndex, from, dir * speed, p.Size, p.Damage * p.WaveShare, range / speed + 0.25f, p.Pierce, p.Knockback);
            if (proj == null) return;
            proj.Slot = slot;
            proj.ColorTier = tier;
            proj.MaxRange = range;
        }

        /// <summary>궤도: 빠진 자리만 채움(단계가 바뀌면 버전이 달라져 전부 새로).</summary>
        static bool CastOrbit(RunState s, int slot, SkillRuntime rt)
        {
            SkillParams p = rt.Current;
            int want = p.OrbitCount;
            bool[] have = s.OrbitScratch;
            for (int i = 0; i < have.Length; i++) have[i] = false;
            for (int i = 0; i < s.Projectiles.Count; i++)
            {
                Projectile pr = s.Projectiles[i];
                if (pr.OrbitMode && !pr.Dead && pr.Slot == slot && pr.SlotVersion == rt.Version && pr.OrbitIndex < have.Length) have[pr.OrbitIndex] = true;
            }
            float baseDeg = p.OrbitSpeedDeg * s.TimeSeconds;
            bool made = false;
            for (int k = 0; k < want; k++)
            {
                if (have[k]) continue;
                float ang = baseDeg + 360f * k / want;
                Vec2 pos = s.Player.Pos + Vec2.FromAngle(ang) * p.OrbitRadius;
                var pr = Combat.SpawnProjectile(s, rt.Def.Index, pos, Vec2.Zero, p.Size, p.Damage, float.MaxValue, -1, p.Knockback);
                if (pr == null) break;
                pr.Slot = slot;
                pr.P = p;
                pr.ColorTier = p.ColorTier;
                pr.OrbitMode = true;
                pr.SlotVersion = rt.Version;
                pr.OrbitIndex = k;
                pr.OrbitAngle = ang;
                pr.OrbitRadius = p.OrbitRadius;
                pr.OrbitSpeed = p.OrbitSpeedDeg;
                pr.ExplodeRadius = p.Radius;
                made = true;
            }
            if (made) s.Events.Add(SimEventType.SkillFired, slot, s.Player.Pos, p.Damage, rt.Def.Index);
            return true;
        }

        static bool CastFollowArea(RunState s, int slot, SkillRuntime rt)
        {
            SkillParams p = rt.Current;
            int idx = rt.Def.Index;
            // 같은 칸의 상시 장판은 새것으로 바꿈(끊김·겹침 없음)
            for (int i = 0; i < s.Fields.Count; i++)
            {
                Field o = s.Fields[i];
                if (!o.Dead && o.Persistent && o.Slot == slot && o.Kind == FieldKind.Area) o.Dead = true;
            }
            if (p.Radius > 0f && p.Damage > 0f)
            {
                float seconds = p.Persistent ? p.Cooldown + 0.05f : (p.Duration > 0f ? p.Duration : p.Cooldown + 0.05f);
                var f = Fields.SpawnArea(s, idx, slot, p.ColorTier, s.Player.Pos, p.Radius, seconds, p.Damage, p.SlowShare, true);
                if (f != null) { f.Persistent = p.Persistent; f.P = p; }
            }
            if (p.PulseRadius > 0f)
            {
                int pulses = p.PulseCount > 1 ? p.PulseCount : 1;
                for (int k = 0; k < pulses; k++)
                {
                    var ring = Fields.SpawnRing(s, idx, slot, p.ColorTier, s.Player.Pos, p.Radius, p.PulseRadius + 0.8f * k, 0.45f, p.Damage * 1.5f, p.Knockback + 0.4f, true, 0.3f * k);
                    if (ring != null) ring.P = p;
                }
            }
            s.Events.Add(SimEventType.SkillFired, slot, s.Player.Pos, p.Damage, idx);
            return true;
        }

        // ---------------- 분신 ----------------

        static bool CastDash(RunState s, int slot, SkillRuntime rt, bool force)
        {
            SkillParams p = rt.Current;
            Player pl = s.Player;
            int t = s.Grid.Nearest(pl.Pos, p.Range + 2f);
            if (t < 0 && !force) return false;
            Vec2 aim = t >= 0 ? (s.Enemies[t].Pos - pl.Pos).Normalized : pl.Facing;
            if (aim.LengthSq <= 0f) aim = pl.Facing;
            float aimDeg = MathX.Atan2(aim.Y, aim.X) * MathX.Rad2Deg;
            int count = p.Count < 1 ? 1 : p.Count;
            int idx = rt.Def.Index;
            if (p.StarPattern && count >= 5)
            {
                // 별 모양: 대상 둘레 원 위 점들을 두 칸씩 건너 이음(오각별)
                Vec2 center = t >= 0 ? s.Enemies[t].Pos : pl.Pos + aim * (p.Range * 0.5f);
                float r = p.Range * 0.5f;
                for (int k = 0; k < count; k++)
                {
                    Vec2 a = center + Vec2.FromAngle(90f + 360f * k / count) * r;
                    Vec2 b = center + Vec2.FromAngle(90f + 360f * ((k + 2) % count) / count) * r;
                    Clones.Spawn(s, CloneKind.Dash, idx, slot, p.ColorTier, p, a, b, 0.06f * k, p.Damage);
                }
            }
            else
            {
                for (int k = 0; k < count; k++)
                {
                    Vec2 dir = Vec2.FromAngle(aimDeg + 360f * k / count);
                    Clones.Spawn(s, CloneKind.Dash, idx, slot, p.ColorTier, p, pl.Pos, pl.Pos + dir * p.Range, 0.05f * k, p.Damage);
                }
            }
            s.Events.Add(SimEventType.SkillFired, slot, pl.Pos, p.Damage, idx);
            return true;
        }

        static bool CastLeap(RunState s, int slot, SkillRuntime rt, bool force)
        {
            SkillParams p = rt.Current;
            Vec2[] spots = s.SpotScratch;
            int n = Targeting.DensestSpots(s, s.Player.Pos, p.Range, 1, spots);
            if (n == 0 && !force) return false;
            Vec2 to = n > 0 ? spots[0] : s.Player.Pos + s.Player.Facing * (p.Range * 0.5f);
            Clones.Spawn(s, CloneKind.Leap, rt.Def.Index, slot, p.ColorTier, p, s.Player.Pos, to, 0f, p.Damage);
            s.Events.Add(SimEventType.SkillFired, slot, s.Player.Pos, p.Damage, rt.Def.Index);
            return true;
        }

        /// <summary>
        /// 회피 버튼에 낀 이동형 스킬(기획서 4.6 ③): 본체가 그 분신 길을 따라 진짜로 이동(그동안 무적).
        /// 방향 = 이동 입력(없으면 바라보는 쪽).
        /// </summary>
        public static bool CastCarry(RunState s, int slot, SkillRuntime rt, Vec2 dir)
        {
            SkillParams p = rt.Current;
            Player pl = s.Player;
            if (dir.LengthSq <= 1e-6f) dir = pl.Facing;
            dir = dir.Normalized;
            bool leap = p.Emit == Emit.CloneLeap;
            float dist = leap ? p.Range * 0.6f : p.Range;
            Vec2 to = Movement.ClampToMap(pl.Pos + dir * dist, pl.Radius);
            var c = Clones.Spawn(s, leap ? CloneKind.Leap : CloneKind.Dash, rt.Def.Index, slot, p.ColorTier, p, pl.Pos, to, 0f, p.Damage);
            if (c == null) return false;
            c.CarriesPlayer = true;
            c.HopsLeft = 0;
            if (!leap) c.Duration = 0.2f;
            pl.Carried = true;
            s.Events.Add(SimEventType.PlayerDodged, slot, pl.Pos, 0f, rt.Def.Index);
            return true;
        }
    }
}
