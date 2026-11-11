using System.Collections.Generic;
using UnityEngine;

namespace SoulMercenaries
{
    public sealed class SoulSkillProjectile
    {
        public SoulCombatant Owner;
        public SoulActiveSkillData Skill;
        public Vector2 Position, Direction, Aim;
        public float Remaining, Delay, Raw;
        public float WindUp; // the whole delay before it flies (the caster's gauge fills over it)
        public bool Launched, Finished;
    }

    public sealed partial class SoulDungeonSession
    {
        readonly List<SoulSkillProjectile> skillProjectiles = new List<SoulSkillProjectile>();
        public IReadOnlyList<SoulSkillProjectile> SkillProjectiles => skillProjectiles;

        void QueueSkillProjectile(SoulCombatant owner, SoulCombatant target, SoulActiveSkillData skill)
        {
            var direction = target.Position - owner.Position;
            float delay = SoulSkillUsePolicy.ActionTime(skill) / SoulCombat.ActionSpeed(owner) * .45f;
            skillProjectiles.Add(new SoulSkillProjectile {
                Owner = owner, Skill = skill, Position = owner.Position, Aim = target.Position,
                Direction = direction.sqrMagnitude > .0001f ? direction.normalized : Vector2.right,
                Remaining = SoulSkillUsePolicy.Range(owner, skill), Raw = SkillRaw(owner, skill),
                Delay = delay, WindUp = delay
            });
        }

        // Swept circle against each body: a fast projectile cannot skip a nearer enemy between ticks.
        public static float ProjectileContact(Vector2 origin, Vector2 direction, Vector2 centre, float radius)
        {
            var offset = centre - origin;
            float along = Vector2.Dot(offset, direction);
            float sideSquared = offset.sqrMagnitude - along * along;
            if (sideSquared > radius * radius || along + radius < 0) return float.PositiveInfinity;
            return Mathf.Max(0, along - Mathf.Sqrt(Mathf.Max(0, radius * radius - sideSquared)));
        }

        void TickSkillProjectiles(float dt)
        {
            for (int i = skillProjectiles.Count - 1; i >= 0; i--)
            {
                var shot = skillProjectiles[i];
                float flight = dt;
                if (!shot.Launched)
                {
                    if (!shot.Owner.Alive) { shot.Finished = true; skillProjectiles.RemoveAt(i); continue; }
                    flight = Mathf.Max(0, dt - shot.Delay);
                    shot.Delay -= dt;
                    if (shot.Delay > 0) continue;
                    shot.Launched = true;
                    shot.Position = shot.Owner.Position;
                    var aim = shot.Aim - shot.Position;
                    if (aim.sqrMagnitude > .0001f) shot.Direction = aim.normalized;
                    CombatEvents.Add(new SoulCombatEvent { Kind = SoulEventKind.Projectile, Actor = shot.Owner, Skill = shot.Skill, Projectile = shot });
                }
                float travel = Mathf.Min(shot.Remaining, shot.Skill.ProjectileSpeed * flight);
                float contact = travel;
                SoulCombatant first = null;
                foreach (var foe in FoesOf(shot.Owner))
                {
                    if (!foe.Alive || foe.Invulnerable) continue;
                    float distance = ProjectileContact(shot.Position, shot.Direction, foe.Position, foe.Stats.Radius + shot.Skill.ProjectileRadius);
                    if (distance > contact || first != null && distance >= contact) continue;
                    first = foe; contact = distance;
                }
                // Small steps also stop at thin walls before an enemy behind them.
                bool wall = false;
                for (float step = 0; step < contact;)
                {
                    step = Mathf.Min(contact, step + .1f);
                    if (!Map.Clear(shot.Position + shot.Direction * step, shot.Skill.ProjectileRadius)) { contact = step; wall = true; break; }
                }
                shot.Position += shot.Direction * contact;
                shot.Remaining -= contact;
                if (first != null && !wall) SkillHit(shot.Owner, first, shot.Skill, shot.Raw, false);
                if (first != null || wall || shot.Remaining <= .001f)
                {
                    shot.Finished = true;
                    skillProjectiles.RemoveAt(i);
                }
            }
        }
    }
}
