using Vessel.Core.Content;
using Vessel.Core.Skills;
using Vessel.Core.Util;

namespace Vessel.Core.Sim
{
    /// <summary>
    /// 장판 (계획 M2 Fields.cs): 위치·반경·남은 시간·초당 피해·끌어당김·둔화, 0.25초마다 판정.
    /// 종류별로 예고 뒤 착탄(+여진·잔류·불똥), 덫(밟으면 터짐·연쇄·다시 생김·끌어당김), 선, 퍼지는 고리, 금.
    /// 격자 질의 결과 배열은 AreaScratch(폭발은 ExplodeScratch라 겹치지 않음).
    /// </summary>
    public static class Fields
    {
        const float Dt = Balance.Dt;

        static Field New(RunState s, FieldKind kind, int skillIndex, int slot, int tier, Vec2 pos)
        {
            Field f = s.Fields.Add();
            if (f == null) return null;
            f.Id = s.NextId();
            f.Kind = kind;
            f.SkillIndex = skillIndex;
            f.Slot = slot;
            SkillRuntime rt = slot >= 0 ? s.SlotAt(slot) : null;
            f.SlotVersion = rt != null ? rt.Version : 0;
            f.ColorTier = tier;
            f.P = null;
            f.Pos = pos;
            f.B = pos;
            f.Radius = f.BaseRadius = 1f;
            f.Delay = f.TotalDelay = 0f;
            f.TimeLeft = f.Duration = 0f;
            f.Dps = 0f;
            f.TickTimer = 0f;
            f.ImpactDamage = f.Knockback = f.Pull = f.SlowShare = 0f;
            f.Follow = false;
            f.Persistent = false;
            f.RepeatsLeft = 0;
            f.RepeatGap = 0f;
            f.ExpandFrom = f.ExpandTo = f.Age = 0f;
            f.Triggered = false;
            f.PullTime = 0f;
            f.Depth = 0;
            f.LastOfSeries = false;
            f.Dead = false;
            f.Hostile = false;
            f.HalfAngleDeg = 0f;
            f.OwnerId = 0;
            s.Events.Add(SimEventType.FieldPlaced, f.Id, pos, 0f, skillIndex);
            return f;
        }

        /// <summary>원 안 지속 피해 장판(화살비·불 고리·잔류 불·꼬리).</summary>
        public static Field SpawnArea(RunState s, int skillIndex, int slot, int tier, Vec2 pos, float radius, float seconds, float dps, float slow, bool follow)
        {
            if (seconds <= 0f) return null;
            Field f = New(s, FieldKind.Area, skillIndex, slot, tier, pos);
            if (f == null) return null;
            f.Radius = f.BaseRadius = radius;
            f.TimeLeft = f.Duration = seconds;
            f.Dps = dps;
            f.SlowShare = slow;
            f.Follow = follow;
            f.TickTimer = 0f;
            return f;
        }

        /// <summary>예고 delay 뒤 한 번 터지는 장판(메테오·회전 베기·착지 충격파·돌기둥). P가 있으면 잔류·불똥·여진.</summary>
        public static Field SpawnImpact(RunState s, int skillIndex, int slot, int tier, Vec2 pos, float radius, float delay, float damage, float knockback, SkillParams p)
        {
            Field f = New(s, FieldKind.Impact, skillIndex, slot, tier, pos);
            if (f == null) return null;
            f.Radius = f.BaseRadius = radius;
            f.Delay = f.TotalDelay = delay;
            f.ImpactDamage = damage;
            f.Knockback = knockback;
            f.P = p;
            f.TimeLeft = f.Duration = 0.3f; // 터진 뒤 보이는 시간
            if (delay > 0f) s.Events.Add(SimEventType.TelegraphStart, f.Id, pos, radius, skillIndex);
            return f;
        }

        public static Field SpawnTrap(RunState s, int skillIndex, int slot, int tier, Vec2 pos, float radius, float damage, SkillParams p, int depth)
        {
            Field f = New(s, FieldKind.Trap, skillIndex, slot, tier, pos);
            if (f == null) return null;
            f.Radius = f.BaseRadius = radius;
            f.ImpactDamage = damage;
            f.Knockback = 0.6f;
            f.P = p;
            f.Depth = depth;
            f.TimeLeft = f.Duration = p != null ? p.TrapLife : 10f;
            f.Delay = Balance.TrapArmSeconds; // 무장 시간
            return f;
        }

        public static Field SpawnLine(RunState s, int skillIndex, int slot, int tier, Vec2 a, Vec2 b, float width, float seconds, float dps, float delay, float burstDamage)
        {
            Field f = New(s, FieldKind.Line, skillIndex, slot, tier, a);
            if (f == null) return null;
            f.B = b;
            f.Radius = f.BaseRadius = width;
            f.TimeLeft = f.Duration = seconds;
            f.Dps = dps;
            f.Delay = f.TotalDelay = delay;
            f.ImpactDamage = burstDamage;
            return f;
        }

        public static Field SpawnRing(RunState s, int skillIndex, int slot, int tier, Vec2 pos, float from, float to, float seconds, float damage, float knockback, bool follow, float delay = 0f)
        {
            Field f = New(s, FieldKind.Ring, skillIndex, slot, tier, pos);
            if (f == null) return null;
            f.ExpandFrom = from;
            f.ExpandTo = to;
            f.Radius = f.BaseRadius = from;
            f.TimeLeft = f.Duration = seconds;
            f.ImpactDamage = damage;
            f.Knockback = knockback;
            f.Follow = follow;
            f.Delay = f.TotalDelay = delay;
            s.Events.Add(SimEventType.RingStart, f.Id, pos, to, skillIndex);
            return f;
        }

        /// <summary>
        /// 근거리 베기 한 번(M7a): delay 뒤 pos에서 dir 쪽 반각 halfDeg·반경 radius 부채꼴 안 적에게 한 번.
        /// 플레이어를 따라감. 휘두른 뒤 0.2초 보임. P가 있으면 베인 자국(잔류)·검기(WaveShare).
        /// </summary>
        public static Field SpawnArc(RunState s, int skillIndex, int slot, int tier, Vec2 pos, Vec2 dir, float halfDeg, float radius, float delay, float damage, float knockback, SkillParams p)
        {
            Field f = New(s, FieldKind.Arc, skillIndex, slot, tier, pos);
            if (f == null) return null;
            f.Dir = dir;
            f.HalfAngleDeg = halfDeg;
            f.Radius = f.BaseRadius = radius;
            f.Delay = f.TotalDelay = delay;
            f.ImpactDamage = damage;
            f.Knockback = knockback;
            f.Follow = true;
            f.P = p;
            f.TimeLeft = f.Duration = Balance.SlashShowSeconds;
            return f;
        }

        public static void Update(RunState s)
        {
            var fields = s.Fields;
            int count = fields.Count; // 이 틱에 새로 생긴 것은 다음 틱부터
            for (int i = 0; i < count; i++)
            {
                Field f = fields[i];
                if (f.Dead) continue;
                if (f.Hostile) { Telegraph.Update(s, f); continue; } // 적의 붉은 장판(M3)
                if (f.Persistent && f.Slot >= 0)
                {
                    SkillRuntime rt = s.SlotAt(f.Slot);
                    if (rt == null || rt.Version != f.SlotVersion) { f.Dead = true; continue; }
                }
                if (f.Follow) f.Pos = s.Player.Pos;
                f.Age += Dt;
                switch (f.Kind)
                {
                    case FieldKind.Area:
                    case FieldKind.Crack: UpdateArea(s, f); break;
                    case FieldKind.Impact: UpdateImpact(s, f); break;
                    case FieldKind.Trap: UpdateTrap(s, f); break;
                    case FieldKind.Line: UpdateLine(s, f); break;
                    case FieldKind.Ring: UpdateRing(s, f); break;
                    case FieldKind.Arc: UpdateArc(s, f); break;
                }
            }
        }

        static void UpdateArea(RunState s, Field f)
        {
            f.TimeLeft -= Dt;
            if (f.P != null && f.P.Breathe > 0f) f.Radius = f.BaseRadius * (1f + f.P.Breathe * MathX.Sin(f.Age * MathX.Pi * 1.25f)); // 잿불 심장: 숨 쉬듯
            if (f.Pull > 0f) PullEnemies(s, f.Pos, f.Radius, f.Pull);
            f.TickTimer -= Dt;
            if (f.TickTimer <= 0f)
            {
                f.TickTimer += Balance.FieldTick;
                if (f.Dps > 0f) DamageCircle(s, f.Pos, f.Radius, f.Dps * Balance.FieldTick, 0f, f.SlowShare, f.Slot);
            }
            if (f.TimeLeft <= 0f) f.Dead = true;
        }

        static void UpdateImpact(RunState s, Field f)
        {
            if (f.Pull > 0f && (!f.Triggered || f.TimeLeft > 0.2f)) PullEnemies(s, f.Pos, f.Radius, f.Pull);
            if (!f.Triggered)
            {
                // 예고(그림자)가 끝나는 틱에 터짐. 예고 0이면 깔린 다음 틱에 바로(Triggered = 이번 회차 터졌음)
                if (f.Delay > 0f)
                {
                    f.Delay -= Dt;
                    if (f.Delay > 1e-4f) return;
                }
                f.Delay = 0f;
                f.Triggered = true;
                Impact(s, f);
                return;
            }
            f.TimeLeft -= Dt;
            if (f.TimeLeft > 0f) return;
            if (f.RepeatsLeft > 0)
            {
                // 여진 / 연속 회전: 같은 자리에서 다시
                f.RepeatsLeft--;
                f.Delay = f.TotalDelay = MathX.Max(Dt, f.RepeatGap);
                f.TimeLeft = f.Duration;
                f.Triggered = false;
                if (f.RepeatsLeft == 0) f.LastOfSeries = true;
                return;
            }
            f.Dead = true;
        }

        static void Impact(RunState s, Field f)
        {
            SkillParams p = f.P;
            Combat.Explode(s, f.Pos, f.Radius, f.ImpactDamage, f.Knockback, f.Slot, f.SkillIndex, f.ColorTier);
            s.Events.Add(SimEventType.TelegraphHit, f.Id, f.Pos, f.Radius, f.SkillIndex);
            Aftershocks(s, f);
            if (p == null) return;
            if (p.LingerSeconds > 0f && p.LingerDps > 0f)
            {
                float lr = p.LingerRadius > 0f ? p.LingerRadius : f.Radius;
                SpawnArea(s, f.SkillIndex, f.Slot, f.ColorTier, f.Pos, lr, p.LingerSeconds, p.LingerDps, 0f, false);
            }
            if (p.SplitCount > 0 && f.Depth == 0)
                Combat.Splits(s, f.Pos, p.SplitCount, f.ImpactDamage * p.SplitDamageShare, f.SkillIndex, f.Slot, f.ColorTier, 45f);
            if (f.LastOfSeries && p.ExpandTo > 0f && p.Emit == Emit.AroundSelf)
                SpawnRing(s, f.SkillIndex, f.Slot, f.ColorTier, f.Pos, f.Radius, p.ExpandTo, 0.45f, f.ImpactDamage * 0.7f, p.Knockback + 0.5f, false);
        }

        static void UpdateTrap(RunState s, Field f)
        {
            SkillParams p = f.P;
            if (f.Delay > 0f) { f.Delay -= Dt; return; } // 무장 중
            if (!f.Triggered)
            {
                f.TimeLeft -= Dt;
                if (f.TimeLeft <= 0f) { f.Dead = true; return; }
                int[] hits = s.AreaScratch;
                float trigger = MathX.Max(0.6f, f.Radius * 0.4f);
                int n = s.Grid.QueryCircle(f.Pos, trigger, hits);
                bool stepped = false;
                for (int k = 0; k < n && !stepped; k++) if (s.Enemies[hits[k]].Alive) stepped = true;
                if (!stepped) return;
                f.Triggered = true;
                f.PullTime = p != null && p.PullBeforeBlast ? 0.5f : 0f;
            }
            if (f.PullTime > 0f)
            {
                PullEnemies(s, f.Pos, f.Radius * 1.5f, 6f);
                f.PullTime -= Dt;
                if (f.PullTime > 1e-4f) return;
            }
            Detonate(s, f);
        }

        /// <summary>
        /// 여진(그릇 재능): 범위 스킬 착탄점 옆에 작은 2차 폭발 n개. 개수는 그 칸의 지금 값(Current.Aftershocks)을 봄
        /// — 도약 착지처럼 P 없이 깔린 충격도 포함. 2차 폭발은 다시 여진을 안 낳음(Depth 1).
        /// </summary>
        static void Aftershocks(RunState s, Field f)
        {
            if (f.Slot < 0 || f.Depth > 0) return;
            SkillRuntime rt = s.SlotAt(f.Slot);
            int n = rt != null && rt.Current != null ? rt.Current.Aftershocks : 0;
            for (int k = 0; k < n; k++)
            {
                Vec2 at = Movement.ClampToMap(f.Pos + Vec2.FromAngle(30f + 360f * k / n) * (f.Radius * 0.9f), 0.5f);
                Field a = SpawnImpact(s, f.SkillIndex, f.Slot, f.ColorTier, at, f.Radius * Balance.AftershockRadiusShare, Balance.AftershockDelay, f.ImpactDamage * Balance.AftershockDamageShare, 0.3f, null);
                if (a != null) a.Depth = 1;
            }
        }

        static void Detonate(RunState s, Field f)
        {
            SkillParams p = f.P;
            f.Dead = true;
            Combat.Explode(s, f.Pos, f.Radius, f.ImpactDamage, f.Knockback, f.Slot, f.SkillIndex, f.ColorTier);
            Aftershocks(s, f);
            if (p == null) return;
            if (p.LingerSeconds > 0f && p.LingerDps > 0f)
                SpawnArea(s, f.SkillIndex, f.Slot, f.ColorTier, f.Pos, p.LingerRadius > 0f ? p.LingerRadius : f.Radius, p.LingerSeconds, p.LingerDps, 0f, false);
            if (p.ChainRadius > 0f)
            {
                // 큰 통 연쇄: 근처 다른 통을 곧바로 터지게
                for (int i = 0; i < s.Fields.Count; i++)
                {
                    Field o = s.Fields[i];
                    if (o == f || o.Dead || o.Kind != FieldKind.Trap || o.Triggered) continue;
                    if (Vec2.DistanceSq(o.Pos, f.Pos) > p.ChainRadius * p.ChainRadius) continue;
                    o.Triggered = true;
                    o.Delay = 0f;
                    o.PullTime = 0.15f; // 차례로 터지는 게 보이게 살짝 늦춤(끌어당김 없음: 반경 작게)
                }
            }
            if (p.RespawnTraps > 0 && f.Depth == 0)
            {
                for (int k = 0; k < p.RespawnTraps; k++)
                {
                    Vec2 at = Movement.ClampToMap(f.Pos + Vec2.FromAngle(s.CombatRng.Range(0f, 360f)) * s.CombatRng.Range(0.8f, 1.6f), 0.3f);
                    SpawnTrap(s, f.SkillIndex, f.Slot, f.ColorTier, at, f.Radius * 0.6f, f.ImpactDamage * 0.5f, p, 1);
                }
            }
        }

        static void UpdateLine(RunState s, Field f)
        {
            if (f.Delay > 0f)
            {
                f.Delay -= Dt;
                if (f.Delay > 1e-4f) return;
                f.Delay = 0f;
                // 늦게 터지는 선: 선 위 적에게 한 번
                int[] hits = s.AreaScratch;
                int n = s.Grid.QueryCapsule(f.Pos, f.B, f.Radius, hits);
                for (int k = 0; k < n; k++)
                {
                    Enemy e = s.Enemies[hits[k]];
                    if (e.Alive) Combat.DamageEnemy(s, e, f.ImpactDamage, Vec2.Zero, 0f, f.Slot);
                }
                s.Events.Add(SimEventType.Explosion, f.ColorTier, (f.Pos + f.B) * 0.5f, f.Radius, f.SkillIndex);
            }
            f.TimeLeft -= Dt;
            f.TickTimer -= Dt;
            if (f.Dps > 0f && f.TickTimer <= 0f)
            {
                f.TickTimer += Balance.FieldTick;
                int[] hits = s.AreaScratch;
                int n = s.Grid.QueryCapsule(f.Pos, f.B, f.Radius, hits);
                for (int k = 0; k < n; k++)
                {
                    Enemy e = s.Enemies[hits[k]];
                    if (e.Alive) Combat.DamageEnemy(s, e, f.Dps * Balance.FieldTick, Vec2.Zero, 0f, f.Slot);
                }
            }
            if (f.TimeLeft <= 0f) f.Dead = true;
        }

        static void UpdateRing(RunState s, Field f)
        {
            if (f.Delay > 0f) { f.Delay -= Dt; return; }
            float before = f.Radius;
            f.TimeLeft -= Dt;
            float t = f.Duration > 0f ? MathX.Clamp01(1f - f.TimeLeft / f.Duration) : 1f;
            f.Radius = f.ExpandFrom + (f.ExpandTo - f.ExpandFrom) * t;
            // 고리 앞이 이번 틱에 지나간 띠 [before, now] 안의 적에게 한 번
            int[] hits = s.AreaScratch;
            int n = s.Grid.QueryCircle(f.Pos, f.Radius, hits);
            float inner = before - 0.3f;
            for (int k = 0; k < n; k++)
            {
                Enemy e = s.Enemies[hits[k]];
                if (!e.Alive) continue;
                float d = Vec2.Distance(e.Pos, f.Pos);
                if (d + e.Radius < inner) continue;
                Combat.DamageEnemy(s, e, f.ImpactDamage, (e.Pos - f.Pos).Normalized, f.Knockback, f.Slot);
            }
            if (f.TimeLeft <= 0f)
            {
                f.Dead = true;
                SkillParams p = f.P;
                if (p != null && p.LingerSeconds > 0f && p.LingerDps > 0f)
                    SpawnArea(s, f.SkillIndex, f.Slot, f.ColorTier, f.Pos, f.ExpandTo, p.LingerSeconds, p.LingerDps, 0f, false);
            }
        }

        static void UpdateArc(RunState s, Field f)
        {
            if (!f.Triggered)
            {
                if (f.Delay > 0f)
                {
                    f.Delay -= Dt;
                    if (f.Delay > 1e-4f) return;
                }
                f.Delay = 0f;
                f.Triggered = true;
                Swing(s, f);
                return;
            }
            f.TimeLeft -= Dt;
            if (f.TimeLeft <= 0f) f.Dead = true;
        }

        /// <summary>부채꼴 판정: 적 몸 반지름만큼 각을 너그럽게. 아주 가까운 적(0.35칸 안)은 방향과 상관없이 맞음.</summary>
        static void Swing(RunState s, Field f)
        {
            int[] hits = s.AreaScratch;
            int n = s.Grid.QueryCircle(f.Pos, f.Radius, hits);
            float half = f.HalfAngleDeg;
            for (int k = 0; k < n; k++)
            {
                Enemy e = s.Enemies[hits[k]];
                if (!e.Alive) continue;
                Vec2 to = e.Pos - f.Pos;
                float d = to.Length;
                if (d > 0.35f)
                {
                    float slack = MathX.Atan2(e.Radius, d) * MathX.Rad2Deg;
                    float cos = (to.X * f.Dir.X + to.Y * f.Dir.Y) / d;
                    float ang = MathX.Acos(MathX.Clamp(cos, -1f, 1f)) * MathX.Rad2Deg;
                    if (ang > half + slack) continue;
                }
                Combat.DamageEnemy(s, e, f.ImpactDamage, d > 1e-4f ? to / d : f.Dir, f.Knockback, f.Slot);
            }
            s.Events.Add(SimEventType.SlashSwing, f.Id, f.Pos, f.Radius, f.SkillIndex);
            ArcAftershocks(s, f);
            SkillParams p = f.P;
            if (p == null) return;
            float dirDeg = MathX.Atan2(f.Dir.Y, f.Dir.X) * MathX.Rad2Deg;
            if (p.LingerSeconds > 0f && p.LingerDps > 0f)
            {
                // 베인 자국: 호를 따라 셋
                float lr = p.LingerRadius > 0f ? p.LingerRadius : 0.6f;
                for (int k = 0; k < 3; k++)
                {
                    Vec2 at = Movement.ClampToMap(f.Pos + Vec2.FromAngle(dirDeg + half * 0.7f * (k - 1)) * (f.Radius * 0.7f), 0.3f);
                    SpawnArea(s, f.SkillIndex, f.Slot, f.ColorTier, at, lr, p.LingerSeconds, p.LingerDps, 0f, false);
                }
            }
            if (p.WaveShare > 0f) Emitters.ShootWave(s, f.Slot, f.SkillIndex, f.ColorTier, p, f.Pos + f.Dir * (f.Radius * 0.5f), f.Dir);
        }

        /// <summary>여진(그릇 재능)을 베기에도: 호 위에 작은 2차 폭발 n개.</summary>
        static void ArcAftershocks(RunState s, Field f)
        {
            if (f.Slot < 0) return;
            SkillRuntime rt = s.SlotAt(f.Slot);
            int n = rt != null && rt.Current != null ? rt.Current.Aftershocks : 0;
            float dirDeg = MathX.Atan2(f.Dir.Y, f.Dir.X) * MathX.Rad2Deg;
            for (int k = 0; k < n; k++)
            {
                float a = dirDeg - f.HalfAngleDeg + 2f * f.HalfAngleDeg * (k + 0.5f) / n;
                Vec2 at = Movement.ClampToMap(f.Pos + Vec2.FromAngle(a) * (f.Radius * 0.9f), 0.5f);
                Field x = SpawnImpact(s, f.SkillIndex, f.Slot, f.ColorTier, at, f.Radius * Balance.AftershockRadiusShare, Balance.AftershockDelay, f.ImpactDamage * Balance.AftershockDamageShare, 0.3f, null);
                if (x != null) x.Depth = 1;
            }
        }

        public static void DamageCircle(RunState s, Vec2 c, float r, float damage, float knock, float slow, int slot)
        {
            int[] hits = s.AreaScratch;
            int n = s.Grid.QueryCircle(c, r, hits);
            for (int k = 0; k < n; k++)
            {
                Enemy e = s.Enemies[hits[k]];
                if (!e.Alive) continue;
                if (slow > 0f) { e.SlowShare = slow; e.SlowTime = 0.5f; }
                Combat.DamageEnemy(s, e, damage, (e.Pos - c).Normalized, knock, slot);
            }
        }

        /// <summary>원 안 적을 가운데로 끌어당김(이번 틱 이동).</summary>
        public static void PullEnemies(RunState s, Vec2 c, float r, float strength)
        {
            int[] hits = s.AreaScratch;
            int n = s.Grid.QueryCircle(c, r, hits);
            for (int k = 0; k < n; k++)
            {
                Enemy e = s.Enemies[hits[k]];
                if (!e.Alive) continue;
                Vec2 to = c - e.Pos;
                float d = to.Length;
                if (d < 0.3f) continue;
                float w = e.Weight > 0.5f ? e.Weight : 0.5f;
                float step = MathX.Min(d - 0.3f, strength * Dt / w);
                e.Pos = e.Pos + to / d * step;
            }
        }
    }
}
