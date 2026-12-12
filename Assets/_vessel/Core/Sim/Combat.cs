using Vessel.Core.Content;
using Vessel.Core.Util;

namespace Vessel.Core.Sim
{
    /// <summary>접촉 피해, 발사체 전진·맞음·관통, 적 사망 → 구슬 + 사건, 사망 정리.</summary>
    public static class Combat
    {
        const float Dt = Balance.Dt;

        /// <summary>발사체 하나를 놓음. 가득 차면 null.</summary>
        public static Projectile SpawnProjectile(RunState s, int kind, Vec2 pos, Vec2 vel, float radius, float damage, float life, int pierce, float knockback)
        {
            Projectile p = s.Projectiles.Add();
            if (p == null) return null;
            p.Id = s.NextId();
            p.Kind = kind;
            p.Pos = pos;
            p.PrevPos = pos;
            p.Vel = vel;
            p.Radius = radius;
            p.Damage = damage;
            p.Life = life;
            p.PierceLeft = pierce;
            p.Knockback = knockback;
            p.HitCount = 0;
            p.Dead = false;
            return p;
        }

        public static void UpdateProjectiles(RunState s)
        {
            var projectiles = s.Projectiles;
            int[] hits = s.QueryScratch;
            for (int i = 0; i < projectiles.Count; i++)
            {
                Projectile p = projectiles[i];
                if (p.Dead) continue;
                p.Pos = p.Pos + p.Vel * Dt;
                p.Life -= Dt;
                if (p.Life <= 0f || p.Pos.X < 0f || p.Pos.Y < 0f || p.Pos.X > Balance.MapSize || p.Pos.Y > Balance.MapSize)
                {
                    p.Dead = true;
                    continue;
                }
                int n = s.Grid.QueryCircle(p.Pos, p.Radius, hits);
                for (int k = 0; k < n; k++)
                {
                    int idx = hits[k];
                    Enemy e = s.Enemies[idx];
                    if (!e.Alive || p.AlreadyHit(e.Id)) continue;
                    p.RememberHit(e.Id);
                    s.Events.Add(SimEventType.ProjectileHit, p.Id, p.Pos, p.Damage, p.Kind);
                    Vec2 dir = p.Vel.Normalized;
                    DamageEnemy(s, e, p.Damage, dir, p.Knockback);
                    if (p.PierceLeft == 0) { p.Dead = true; break; }
                    if (p.PierceLeft > 0) p.PierceLeft--;
                }
            }
        }

        /// <summary>
        /// 적에게 피해. 밀쳐 냄 거리 = knockback × (내 몸무게 ÷ 적 몸무게), 0.2초에 걸쳐(계획 1.4).
        /// 체력이 0 이하가 되면 처치 처리(풀에서 빼는 건 틱 끝 RemoveDead).
        /// </summary>
        public static void DamageEnemy(RunState s, Enemy e, float damage, Vec2 knockDir, float knockback)
        {
            if (!e.Alive) return;
            float before = e.Hp;
            e.Hp -= damage;
            s.DamageDealt += damage < before ? damage : before;
            e.HitFlash = Balance.EnemyHitFlash;
            if (knockback > 0f && knockDir.LengthSq > 0f)
            {
                float dist = knockback * (s.Player.Weight / (e.Weight > 0.01f ? e.Weight : 0.01f));
                e.KnockVel = knockDir * (dist / Balance.KnockbackSeconds);
                e.KnockTime = Balance.KnockbackSeconds;
            }
            s.Events.Add(SimEventType.EnemyHit, e.Id, e.Pos, damage, e.TypeIndex);
            if (e.Hp <= 0f) Kill(s, e);
        }

        static void Kill(RunState s, Enemy e)
        {
            s.Kills++;
            float value = Balance.OrbValue(s.Minutes) * e.XpMul * (e.IsElite ? Balance.EliteOrbMul : 1f);
            s.Events.Add(SimEventType.EnemyDied, e.Id, e.Pos, value, e.TypeIndex);
            Pickups.Drop(s, e.Pos, value);
        }

        /// <summary>
        /// 접촉 피해: 겹친 적 중 다시 때릴 수 있는 첫 적이 한 번 때림 → 0.5초 무적.
        /// 구르기 중·무적 중엔 피해 없음.
        /// </summary>
        public static void Contact(RunState s)
        {
            Player pl = s.Player;
            if (pl.Hp <= 0f || pl.Invulnerable || s.Config.GodMode) return;
            int[] hits = s.QueryScratch;
            int n = s.Grid.QueryCircle(pl.Pos, pl.Radius, hits);
            for (int k = 0; k < n; k++)
            {
                Enemy e = s.Enemies[hits[k]];
                if (!e.Alive || e.ContactTimer > 0f) continue;
                float dmg = e.ContactDamage;
                pl.Hp -= dmg;
                if (pl.Hp < 0f) pl.Hp = 0f;
                s.DamageTaken += dmg;
                pl.IFrames = Balance.PlayerHitIFrames;
                pl.HitFlash = 0.1f;
                e.ContactTimer = Balance.ContactInterval;
                s.Events.Add(SimEventType.PlayerHit, e.Id, pl.Pos, dmg, e.TypeIndex);
                break;
            }
        }

        /// <summary>죽은 적·발사체를 풀에서 뺌(뒤에서부터 맞바꾸기).</summary>
        public static void RemoveDead(RunState s)
        {
            for (int i = s.Enemies.Count - 1; i >= 0; i--)
                if (!s.Enemies[i].Alive) s.Enemies.RemoveAt(i);
            for (int i = s.Projectiles.Count - 1; i >= 0; i--)
                if (s.Projectiles[i].Dead) s.Projectiles.RemoveAt(i);
        }
    }
}
