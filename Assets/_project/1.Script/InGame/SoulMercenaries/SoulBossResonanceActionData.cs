using System.Collections.Generic;
using UnityEngine;

namespace SoulMercenaries
{
    [CreateAssetMenu(menuName = "Soul Mercenaries/Boss Swarm Resonance")]
    public sealed class SoulBossResonanceActionData : SoulBossActionData
    {
        [Min(.1f)] public float MinionRange = 9, MinionWidth = .8f;
        sealed class State { public readonly List<SoulMonster> Emitters = new List<SoulMonster>(); }

        public override void OnStart(SoulBossActionContext context)
        {
            var state = new State(); context.State = state;
            state.Emitters.Add(context.Caster);
            foreach (var unit in context.Session.Monsters)
                if (unit.Alive && unit.Summoner == context.Caster) state.Emitters.Add(unit);
            foreach (var area in context.Cast.Areas) context.Session.Shared.BossWarnings.Remove(area);
            context.Cast.Areas.Clear();
            var targets = context.Session.Shared.Heroes.FindAll(h => h.Alive);
            for (int i = 0; i < state.Emitters.Count; i++)
            {
                var emitter = state.Emitters[i];
                var target = targets.Count > 0 ? targets[i % targets.Count] : context.Cast.Area.Target;
                Vector2 direction = target != null ? (target.Position - emitter.Position).normalized : emitter.Facing;
                if (direction.sqrMagnitude < .01f) direction = Vector2.right;
                emitter.Facing = direction;
                if (i == 0) context.Cast.Facing = direction;
                if (emitter != context.Caster) emitter.CommandedBy = context.Cast;
                var area = new SoulTelegraph { Caster = context.Caster, Target = target, Data = context.Cast.Area.Data,
                    Name = context.Cast.Area.Name, Shape = SoulAreaShape.Box, Anchor = SoulAreaAnchor.Forward,
                    Origin = emitter.Position + direction * emitter.Stats.Radius, Direction = direction,
                    Size = i == 0 ? context.Cast.Area.Size : MinionRange,
                    Width = i == 0 ? context.Cast.Area.Width : MinionWidth,
                    WindUp = context.Cast.WindUp, Hostile = true, Hit = context.Cast.Area.Hit };
                context.Cast.Areas.Add(area); context.Session.Shared.BossWarnings.Add(area);
            }
            context.Session.CombatEvents.Add(new SoulCombatEvent { Kind = SoulEventKind.SkillFx, Actor = context.Caster,
                Skill = Skill, BossAction = this, Phase = SoulFxPhase.Link, Point = context.Caster.Position });
        }

        public override bool ApplyPulse(SoulBossActionContext context, float progress)
        {
            var state = (State)context.State;
            var hit = new HashSet<SoulCombatant>();
            for (int i = 0; i < state.Emitters.Count; i++)
            {
                var emitter = state.Emitters[i]; if (!emitter.Alive || emitter.Disabled) continue;
                var area = context.Cast.Areas[i];
                foreach (var hero in context.Session.Shared.Heroes)
                    if (hero.Alive && area.Contains(hero.Position, hero.Stats.Radius) && hit.Add(hero)) context.Hit(hero, area: area);
                context.Session.CombatEvents.Add(new SoulCombatEvent { Kind = SoulEventKind.SkillFx, Actor = emitter,
                    Target = area.Target, Skill = Skill, BossAction = this, Phase = SoulFxPhase.Land,
                    Point = area.Origin, Direction = area.Direction, Amount = area.Size, AreaWidth = area.Width });
            }
            return true;
        }

        public override void OnFinish(SoulBossActionContext context, bool interrupted)
        {
            if (!(context.State is State state)) return;
            foreach (var unit in state.Emitters) if (unit.CommandedBy == context.Cast) unit.CommandedBy = null;
        }
    }
}
