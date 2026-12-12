using Vessel.Core.Content;
using Vessel.Core.Skills;
using Vessel.Core.Util;

namespace Vessel.Core.Sim
{
    /// <summary>플레이어 이동·구르기, 적 이동·밀어내기·밀쳐 냄 감쇠, 가장자리·기둥 충돌.</summary>
    public static class Movement
    {
        const float Dt = Balance.Dt;

        /// <summary>남은 시간 줄이기. 아주 작은 나머지는 0으로(15틱 = 0.5초가 정확히 맞게).</summary>
        public static float Countdown(float t)
        {
            t -= Dt;
            return t < 1e-4f ? 0f : t;
        }

        public static void MovePlayer(RunState s, in InputFrame input)
        {
            Player p = s.Player;
            p.IFrames = Countdown(p.IFrames);
            p.DodgeCooldown = Countdown(p.DodgeCooldown);
            p.HitFlash = Countdown(p.HitFlash);

            Vec2 move = input.Move.ClampLength(1f);
            if (move.LengthSq > 1e-6f) p.Facing = move.Normalized;

            if (p.Carried) return; // 회피 버튼에 낀 이동형 스킬이 몸을 옮기는 중(Clones가 위치를 정함)

            if (p.DodgeTime <= 0f && input.Dodge && p.DodgeCooldown <= 0f && s.DodgeSkillSlot >= 0)
            {
                SkillRuntime rt = s.SlotAt(s.DodgeSkillSlot);
                if (rt != null && !rt.IsEmpty && Emitters.CastCarry(s, s.DodgeSkillSlot, rt, move))
                {
                    p.DodgeCooldown = Balance.DodgeCooldown;
                    return;
                }
            }

            if (p.DodgeTime <= 0f && input.Dodge && p.DodgeCooldown <= 0f)
            {
                p.DodgeDir = move.LengthSq > 1e-6f ? move.Normalized : p.Facing;
                p.DodgeTime = Balance.DodgeDuration;
                p.DodgeCooldown = Balance.DodgeCooldown;
                s.Events.Add(SimEventType.PlayerDodged, 0, p.Pos, 0f);
            }

            if (p.DodgeTime > 0f)
            {
                p.Vel = p.DodgeDir * (p.MoveSpeed * Balance.DodgeSpeedMul);
                p.DodgeTime = Countdown(p.DodgeTime);
            }
            else
            {
                p.Vel = move * p.MoveSpeed;
            }

            p.Pos = p.Pos + p.Vel * Dt;
            p.Pos = ResolvePillars(s.Pillars, p.Pos, p.Radius);
            p.Pos = ClampToMap(p.Pos, p.Radius);
        }

        public static void MoveEnemies(RunState s)
        {
            Vec2 target = s.Player.Pos;
            float playerR = s.Player.Radius;
            var enemies = s.Enemies;
            for (int i = 0; i < enemies.Count; i++)
            {
                Enemy e = enemies[i];
                if (!e.Alive) continue;
                e.HitFlash = Countdown(e.HitFlash);
                e.ContactTimer = Countdown(e.ContactTimer);

                Vec2 to = target - e.Pos;
                float distSq = to.LengthSq;
                float stop = (playerR + e.Radius) * 0.9f; // 몸이 닿으면 더 안 파고듦
                if (e.SlowTime > 0f) e.SlowTime = Countdown(e.SlowTime);
                if (EnemyBehaviors.Act(s, e)) { } // 역할별 행동이 직접 옮김(M3)
                else if (distSq > stop * stop)
                {
                    float dist = MathX.Sqrt(distSq);
                    float step = e.Speed * Dt * (e.SlowTime > 0f ? 1f - e.SlowShare : 1f);
                    if (step > dist - stop) step = dist - stop;
                    e.Pos = e.Pos + to * (step / dist);
                }

                if (e.KnockTime > 0f)
                {
                    float dur = e.KnockDuration > 0f ? e.KnockDuration : Balance.KnockbackSeconds;
                    e.Pos = e.Pos + e.KnockVel * (Dt * (e.KnockTime / dur) * 2f);
                    e.KnockTime = Countdown(e.KnockTime);
                }
            }

            Separate(s);

            for (int i = 0; i < enemies.Count; i++)
            {
                Enemy e = enemies[i];
                if (!e.Alive) continue;
                e.Pos = ResolvePillars(s.Pillars, e.Pos, e.Radius);
                e.Pos = ClampToMap(e.Pos, e.Radius);
            }
        }

        /// <summary>
        /// 적끼리 밀어내기 (계획 1.3): 자기 칸 + 이웃 8칸에서 겹친 적을 최대 6마리까지만 보고 겹친 만큼 밀어냄.
        /// 후보는 적당 최대 32마리까지만 훑고, 칸 안 시작 자리를 적·패스마다 돌려서 모두가 같은 후보만 보지 않게 함.
        /// (계획의 "6마리까지만 보고"를 "겹친 6마리"로 읽음 — 후보 6마리로 자르면 한 점에 50마리가 안 퍼짐)
        /// </summary>
        public static void Separate(RunState s)
        {
            var enemies = s.Enemies;
            var grid = s.Grid;
            int side = SpatialGrid.Side;
            int maxOverlaps = Balance.SeparationMaxNeighbors;
            int maxScan = Balance.SeparationMaxScan;
            int pass = s.SeparationPass++;
            for (int i = 0; i < enemies.Count; i++)
            {
                Enemy e = enemies[i];
                if (!e.Alive) continue;
                int home = grid.CellOf(i);
                int hx = home % side, hy = home / side;
                int overlaps = 0, scanned = 0;
                Vec2 push = Vec2.Zero;

                // 자기 칸 먼저, 그다음 이웃 8칸
                for (int n = 0; n < 9 && overlaps < maxOverlaps && scanned < maxScan; n++)
                {
                    int cx = hx + NeighborDx[n];
                    int cy = hy + NeighborDy[n];
                    if (cx < 0 || cy < 0 || cx >= side || cy >= side) continue;
                    int c = cy * side + cx;
                    int begin = grid.Start[c], count = grid.Start[c + 1] - begin;
                    if (count == 0) continue;
                    int offset = (i * 7 + pass * 3) % count;
                    for (int k = 0; k < count && overlaps < maxOverlaps && scanned < maxScan; k++)
                    {
                        int j = grid.Items[begin + (offset + k) % count];
                        if (j == i) continue;
                        Enemy o = enemies[j];
                        if (!o.Alive) continue;
                        scanned++;
                        Vec2 d = e.Pos - o.Pos;
                        float rs = e.Radius + o.Radius;
                        float dsq = d.LengthSq;
                        if (dsq >= rs * rs) continue;
                        overlaps++;
                        float dist = MathX.Sqrt(dsq);
                        Vec2 dir = dist > 1e-4f ? d / dist : Vec2.FromAngle((i * 137.508f) % 360f);
                        float share = o.Weight / (e.Weight + o.Weight);
                        push = push + dir * ((rs - dist) * share * Balance.SeparationStrength * 2f);
                    }
                }
                if (push.LengthSq > 0f) e.Pos = e.Pos + push.ClampLength(Balance.SeparationMaxStep);
            }
        }

        static readonly int[] NeighborDx = { 0, -1, 0, 1, -1, 1, -1, 0, 1 };
        static readonly int[] NeighborDy = { 0, -1, -1, -1, 0, 0, 1, 1, 1 };

        public static Vec2 ClampToMap(Vec2 p, float radius)
        {
            float lo = Balance.MapEdgeMargin + radius, hi = Balance.MapSize - Balance.MapEdgeMargin - radius;
            return new Vec2(MathX.Clamp(p.X, lo, hi), MathX.Clamp(p.Y, lo, hi));
        }

        public static Vec2 ResolvePillars(Pillar[] pillars, Vec2 p, float radius)
        {
            for (int i = 0; i < pillars.Length; i++)
            {
                Vec2 d = p - pillars[i].Pos;
                float rs = pillars[i].Radius + radius;
                float dsq = d.LengthSq;
                if (dsq >= rs * rs) continue;
                float dist = MathX.Sqrt(dsq);
                Vec2 dir = dist > 1e-4f ? d / dist : new Vec2(1f, 0f);
                p = pillars[i].Pos + dir * rs;
            }
            return p;
        }
    }
}
