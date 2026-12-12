using Vessel.Core.Content;
using Vessel.Core.Sim;

namespace Vessel.Core.Skills
{
    /// <summary>
    /// 임시 기본 공격 (M1 전용): 사거리 안 가장 가까운 적에게 1초마다 발사체 1개(피해 10).
    /// 대상이 없으면 준비 상태로 기다림. M2에서 스킬 체계(SkillRuntime)로 대체하고 지운다.
    /// </summary>
    public static class BasicAttack
    {
        public const int ProjectileKind = 0;

        public static void Update(RunState s)
        {
            if (s.BasicAttackCooldown > 0f)
            {
                s.BasicAttackCooldown = Movement.Countdown(s.BasicAttackCooldown);
                if (s.BasicAttackCooldown > 0f) return;
            }
            Player pl = s.Player;
            int target = s.Grid.Nearest(pl.Pos, Balance.BasicAttackRange);
            if (target < 0) return;
            var dir = (s.Enemies[target].Pos - pl.Pos).Normalized;
            if (dir.LengthSq <= 0f) dir = pl.Facing;
            float life = Balance.BasicAttackRange / Balance.BasicAttackSpeed + 0.2f;
            var p = Combat.SpawnProjectile(s, ProjectileKind, pl.Pos, dir * Balance.BasicAttackSpeed, Balance.BasicAttackRadius,
                Balance.BasicAttackDamage, life, 0, Balance.BasicAttackKnockback);
            if (p == null) return;
            s.BasicAttackCooldown = Balance.BasicAttackCooldown;
            s.Events.Add(SimEventType.SkillFired, p.Id, pl.Pos, Balance.BasicAttackDamage, ProjectileKind);
        }
    }
}
