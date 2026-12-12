using Vessel.Core.Content;
using Vessel.Core.Util;

namespace Vessel.Core.Sim
{
    /// <summary>
    /// 역할별 행동 (기획서 7.2, 계획 M3). Movement.MoveEnemies가 적마다 Act를 먼저 부르고, false면 기본 접근(직진).
    /// - 무리·버팀·분열: 기본 접근
    /// - 추격(그림자 늑대): 4칸보다 멀면 옆으로 3칸 비껴 들어옴
    /// - 돌격(멧돼지): 7칸 안이면 멈춤 0.6초 + 예고선 → 직선 돌진(속도 ×3.5, 0.55초) → 3초 쉼
    /// - 원거리(공허의 눈): 5.5~8칸 거리 유지 + 3초마다 느린 탄
    /// - 정예: Elites.Think
    /// 포위 물결(4:30·7:30): 플레이어 둘레 11칸 원 위에 24마리가 한꺼번에(1종만, 기획서 10.1).
    /// 할당 없음.
    /// </summary>
    public static class EnemyBehaviors
    {
        const float Dt = Balance.Dt;
        public static readonly float[] WaveTimes = { 270f, 450f };

        /// <summary>적 하나의 이번 틱 이동. 직접 옮겼으면 true.</summary>
        public static bool Act(RunState s, Enemy e)
        {
            switch (e.Role)
            {
                case EnemyRole.Chase: return Chase(s, e);
                case EnemyRole.Charge: return Charge(s, e);
                case EnemyRole.Ranged: return Ranged(s, e);
                case EnemyRole.Elite: return Elites.Think(s, e);
                case EnemyRole.Boss: return Boss.Think(s, e);
            }
            return false;
        }

        static float SlowMul(Enemy e) { return e.SlowTime > 0f ? 1f - e.SlowShare : 1f; }

        static bool Chase(RunState s, Enemy e)
        {
            Vec2 to = s.Player.Pos - e.Pos;
            float dist = to.Length;
            if (dist <= 4f || dist < 1e-4f) return false;
            Vec2 side = new Vec2(-to.Y, to.X) / dist * ((e.Id & 1) == 0 ? Balance.ChaseFlank : -Balance.ChaseFlank);
            Vec2 goal = s.Player.Pos + side * MathX.Min(1f, (dist - 4f) / 4f);
            Vec2 d = goal - e.Pos;
            float len = d.Length;
            if (len < 1e-4f) return false;
            float step = MathX.Min(len, e.Speed * Dt * SlowMul(e));
            e.Pos = e.Pos + d / len * step;
            return true;
        }

        static bool Charge(RunState s, Enemy e)
        {
            Vec2 to = s.Player.Pos - e.Pos;
            float dist = to.Length;
            switch (e.State)
            {
                case 0:
                    e.ActTimer = Movement.Countdown(e.ActTimer);
                    if (e.ActTimer > 0f || dist > Balance.ChargeTrigger || dist < 1e-3f) return false;
                    e.State = 1;
                    e.StateTimer = Balance.ChargeWindup;
                    e.Dir = to / dist;
                    float len = e.Speed * Balance.ChargeSpeedMul * Balance.ChargeDash;
                    Telegraph.Line(s, e.Pos, Movement.ClampToMap(e.Pos + e.Dir * len, 0.5f), e.Radius, Balance.ChargeWindup, e.Id);
                    return true;
                case 1:
                    e.StateTimer = Movement.Countdown(e.StateTimer);
                    if (e.StateTimer <= 0f) { e.State = 2; e.StateTimer = Balance.ChargeDash; }
                    return true; // 멈춤
                default:
                    e.Pos = e.Pos + e.Dir * (e.Speed * Balance.ChargeSpeedMul * SlowMul(e) * Dt);
                    e.StateTimer = Movement.Countdown(e.StateTimer);
                    if (e.StateTimer <= 0f) { e.State = 0; e.ActTimer = Balance.ChargeRest; }
                    return true;
            }
        }

        static bool Ranged(RunState s, Enemy e)
        {
            Vec2 to = s.Player.Pos - e.Pos;
            float dist = to.Length;
            if (dist < 1e-4f) return false;
            Vec2 dir = to / dist;
            if (dist <= Balance.RangedKeepMax + 2f)
            {
                e.ActTimer = Movement.Countdown(e.ActTimer);
                if (e.ActTimer <= 0f)
                {
                    e.ActTimer = Balance.RangedShotGap;
                    Shoot(s, e, dir);
                }
            }
            if (dist > Balance.RangedKeepMax) return false; // 멀면 기본 접근
            if (dist < Balance.RangedKeepMin) e.Pos = e.Pos - dir * (e.Speed * Dt * SlowMul(e)); // 물러남
            return true;
        }

        static void Shoot(RunState s, Enemy e, Vec2 dir)
        {
            float dmg = e.ContactDamage;
            var p = Combat.SpawnProjectile(s, -2, e.Pos + dir * (e.Radius + 0.1f), dir * Balance.RangedShotSpeed, Balance.RangedShotRadius, dmg, Balance.RangedShotLife, 0, 0f);
            if (p == null) return;
            p.Hostile = true;
            s.Events.Add(SimEventType.EnemyShot, p.Id, p.Pos, dmg, e.TypeIndex);
        }

        /// <summary>포위 물결 시간표(4:30·7:30).</summary>
        public static void UpdateWaves(RunState s)
        {
            while (s.WaveIndex < WaveTimes.Length && s.TimeSeconds >= WaveTimes[s.WaveIndex])
            {
                s.WaveIndex++;
                Siege(s, Balance.SiegeCount, Balance.SiegeRadius);
            }
        }

        public static void Siege(RunState s, int count, float radius)
        {
            float start = s.SpawnRng.Range(0f, 360f);
            int made = 0;
            for (int k = 0; k < count; k++)
            {
                Vec2 at = Movement.ClampToMap(s.Player.Pos + Vec2.FromAngle(start + 360f * k / count) * radius, 1.5f);
                if (Spawner.SpawnEnemy(s, Enemies.SlimeGreen, at) != null) made++;
            }
            s.Events.Add(SimEventType.WaveStarted, 0, s.Player.Pos, radius, made);
        }

        /// <summary>분열형이 죽으면 작은 것 둘(체력 40%, 다시 안 갈라짐).</summary>
        public static void OnDeath(RunState s, Enemy e)
        {
            if (e.Role != EnemyRole.Split || e.Small) return;
            for (int k = 0; k < Balance.SplitChildren; k++)
            {
                Vec2 at = Movement.ClampToMap(e.Pos + Vec2.FromAngle(90f + 180f * k + e.Id * 37f) * (e.Radius + 0.2f), 0.4f);
                Enemy c = Spawner.SpawnEnemy(s, e.TypeIndex, at);
                if (c == null) return;
                c.MaxHp = e.MaxHp * Balance.SplitChildHpShare;
                c.Hp = c.MaxHp;
                c.Radius = e.Radius * 0.7f;
                c.Small = true;
                c.XpMul = e.XpMul * 0.5f;
            }
        }
    }
}
