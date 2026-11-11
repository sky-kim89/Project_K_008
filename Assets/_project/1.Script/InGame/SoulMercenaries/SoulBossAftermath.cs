using System.Collections.Generic;
using UnityEngine;

namespace SoulMercenaries
{
    // A warned impact can outlive its caster's animation, without keeping the caster busy.
    public sealed class SoulBossAftermath
    {
        public SoulBossActionContext Context;
        public SoulTelegraph Area;
        public float Delay, Elapsed, Power = 1;
        public bool Finished;
    }

    public sealed partial class SoulDungeonSession
    {
        readonly List<SoulBossAftermath> bossAftermath = new List<SoulBossAftermath>();
        public IReadOnlyList<SoulBossAftermath> BossAftermath => bossAftermath;

        public SoulBossAftermath ScheduleBossImpact(SoulBossActionContext context, SoulTelegraph area, float delay, float power = 1)
        {
            var pending = new SoulBossAftermath { Context = context, Area = area, Delay = delay, Power = power,
                Elapsed = Mathf.Max(0, context.Cast.Elapsed - context.Cast.WindUp - context.Cast.NextPulse) };
            area.WindUp = delay; area.Elapsed = pending.Elapsed;
            bossAftermath.Add(pending); Shared.BossWarnings.Add(area);
            return pending;
        }

        public void CancelBossImpacts(SoulBossActionContext context)
        {
            for (int i = bossAftermath.Count - 1; i >= 0; i--)
                if (bossAftermath[i].Context == context) RemoveBossImpact(i);
        }

        void RemoveBossImpact(int index)
        {
            var pending = bossAftermath[index];
            pending.Finished = true; Shared.BossWarnings.Remove(pending.Area); bossAftermath.RemoveAt(index);
        }

        void TickBossAftermath(float step)
        {
            for (int i = bossAftermath.Count - 1; i >= 0; i--)
            {
                var pending = bossAftermath[i]; var context = pending.Context;
                if (!context.Caster.Alive) { RemoveBossImpact(i); continue; }
                if (context.Caster.Disabled) continue;
                pending.Elapsed += step * SoulCombat.Tempo(context.Caster);
                pending.Area.Elapsed = pending.Elapsed;
                if (pending.Elapsed + .00001f < pending.Delay) continue;
                foreach (var hero in Shared.Heroes)
                    if (hero.Alive && pending.Area.Contains(hero.Position, hero.Stats.Radius)) context.Hit(hero, pending.Power, pending.Area);
                pending.Area.Struck = true;
                CombatEvents.Add(new SoulCombatEvent { Kind = SoulEventKind.SkillFx, Actor = context.Caster,
                    Skill = context.Action.Skill, BossAction = context.Action, Phase = SoulFxPhase.Land,
                    Point = pending.Area.CircleCenter, Amount = pending.Area.Size, BossPulse = 1 });
                RemoveBossImpact(i);
            }
        }

        public void TrimBossFields(SoulCombatant owner, SoulActiveSkillData skill, int keep)
        {
            int count = fields.FindAll(f => f.Owner == owner && f.Skill == skill).Count;
            for (int i = 0; i < fields.Count && count > keep;)
                if (fields[i].Owner == owner && fields[i].Skill == skill) { fields.RemoveAt(i); count--; }
                else i++;
        }
    }
}
