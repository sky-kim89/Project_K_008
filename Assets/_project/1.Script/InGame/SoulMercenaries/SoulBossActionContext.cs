using UnityEngine;

namespace SoulMercenaries
{
    // One execution's state. Shared action assets must keep mutable pattern state here, not on the asset.
    public sealed class SoulBossActionContext
    {
        public SoulDungeonSession Session { get; }
        public SoulMonster Caster { get; }
        public SoulBossCast Cast { get; }
        public SoulBossActionData Action => Cast.Action;
        public object State;

        internal SoulBossActionContext(SoulDungeonSession session, SoulMonster caster, SoulBossCast cast)
        { Session = session; Caster = caster; Cast = cast; }

        public void Hit(SoulCombatant target, float power = 1, SoulTelegraph area = null)
            => Session.ApplyBossPatternHit(this, target, power, area ?? Cast.Area);
        public void MoveTo(Vector2 destination, bool collideBodies = false)
            => Session.MoveBossPattern(this, destination, collideBodies);
        public Vector2 Reach(Vector2 destination, bool collideBodies = false)
            => Session.BossPatternReach(this, destination, collideBodies);
        public void Pull(SoulCombatant target, Vector2 point, float distance)
            => Session.PullBossPatternTarget(target, point, distance);
        public SoulDungeonSession.SoulField LeaveField(Vector2 position, SoulActiveSkillData skill = null)
            => Session.LeaveBossPatternField(this, position, skill);
        public SoulMonster SpawnMinion(SoulMonsterData kind, Vector2 position, int maxAlive)
            => Session.SpawnBossPatternMinion(this, kind, position, maxAlive);
    }

    public sealed partial class SoulDungeonSession
    {
        void RetaliateBossBuff(SoulCombatant owner, SoulCombatant attacker)
        {
            if (!owner.Alive || !attacker.Alive) return;
            foreach (var buff in owner.TimedBuffs)
            {
                var skill = buff.RetaliationSkill;
                if (buff.Remaining <= 0 || skill == null) continue;
                var status = skill.RetaliationStatus;
                var stats = owner.Stats.Combat;
                if (SoulCombat.ApplyStatus(attacker, status.Kind, status.Chance.Evaluate(stats), status.Duration.Evaluate(stats),
                    status.DamagePerSecond.Evaluate(stats), random, status.Grade, owner, skill.SkillName))
                    CombatEvents.Add(new SoulCombatEvent { Kind = SoulEventKind.Status, Actor = owner, Target = attacker, Status = status.Kind });
                CombatEvents.Add(new SoulCombatEvent { Kind = SoulEventKind.SkillFx, Actor = owner, Target = attacker,
                    Skill = skill, Phase = SoulFxPhase.Victim, Point = attacker.Position });
            }
        }

        internal Vector2 BossPatternReach(SoulBossActionContext context, Vector2 destination, bool collideBodies)
            => BossReach(context.Caster, context.Caster.Position, destination, collideBodies);

        internal void PullBossPatternTarget(SoulCombatant target, Vector2 point, float distance)
        {
            if (target != null && target.Alive && distance > 0) DragToward(target, point, distance);
        }

        internal SoulMonster SpawnBossPatternMinion(SoulBossActionContext context, SoulMonsterData kind, Vector2 position, int maxAlive)
        {
            if (kind == null || !context.Caster.Alive || Monsters.FindAll(m => m.Alive && m.Summoner == context.Caster).Count >= maxAlive) return null;
            var minion = Minion(kind, context.Caster, position, ":pattern");
            minion.Summoner = context.Caster;
            minion.CurrentTarget = context.Cast.Area.Target;
            return minion;
        }

        internal void ApplyBossPatternHit(SoulBossActionContext context, SoulCombatant target, float power, SoulTelegraph area)
        {
            if (target == null || !target.Alive) return;
            var previous = striking;
            striking = area;
            try { SkillHit(context.Caster, target, context.Action.Skill, SkillRaw(context.Caster, context.Action.Skill) * Mathf.Max(0, power), !context.Action.Skill.Line,
                area.Shape == SoulAreaShape.Circle ? area.CircleCenter : area.Origin); }
            finally { striking = previous; }
        }

        internal void MoveBossPattern(SoulBossActionContext context, Vector2 destination, bool collideBodies)
        {
            var boss = context.Caster;
            var next = BossReach(boss, boss.Position, destination, collideBodies);
            if ((next - boss.Position).sqrMagnitude > .000001f) boss.Facing = context.Cast.Facing = (next - boss.Position).normalized;
            boss.Position = next;
        }

        internal SoulField LeaveBossPatternField(SoulBossActionContext context, Vector2 position, SoulActiveSkillData skill = null)
        {
            skill = skill ?? context.Action.Skill;
            if (skill.Field != SoulFieldKind.Hazard) throw new System.InvalidOperationException("A persistent boss field requires a Hazard skill.");
            PlaceField(context.Caster, skill, position);
            var field = fields[fields.Count - 1];
            var area = context.Cast.Area;
            field.Remaining = skill.Duration.Evaluate(context.Caster.Stats.Combat);
            field.Warning = new SoulTelegraph { Caster = context.Caster, Data = area.Data, Name = area.Name, Shape = SoulAreaShape.Circle,
                Anchor = SoulAreaAnchor.Target, Origin = position, Size = field.Radius, WindUp = 1, Elapsed = 1, Hostile = true, Hit = area.Hit };
            return field;
        }
    }
}
