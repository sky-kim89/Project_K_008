using System;
using System.Collections.Generic;
using UnityEngine;

namespace SoulMercenaries
{
    public enum SoulBurrowerMove { Combo, Plough, Throw, Rift, Burrow, Dust, Collapse }

    [CreateAssetMenu(menuName = "Soul Mercenaries/Boss Actions/Burrower")]
    public sealed class SoulBurrowerActionData : SoulBossActionData
    {
        public SoulBurrowerMove Kind;
        [Min(.05f)] public float Interval = .95f, FollowLead = .85f, BurrowTravelTime = .65f, RockFlightTime = .6f;
        // 잠행 습격: from arriving under the warning to bursting out (the ridge cracks, the head rises)
        [Min(.05f)] public float EmergeTime = .25f;
        [Range(0, 45)] public float ClawAngle = 18;
        [Range(.1f, 1)] public float EnrageRestScale = .65f;
        public int Impacts => Kind == SoulBurrowerMove.Combo ? 2 : Kind == SoulBurrowerMove.Rift || Kind == SoulBurrowerMove.Collapse ? 3 : 1;
        public sealed class Execution { public readonly HashSet<SoulCombatant> Hit = new HashSet<SoulCombatant>(); }
        public float ImpactAt(float windUp, int index) => windUp + (Kind == SoulBurrowerMove.Burrow ? BurrowTravelTime + EmergeTime : index * Interval);

        static Vector2 Turn(Vector2 direction, float degrees)
        {
            float angle = degrees * Mathf.Deg2Rad;
            return new Vector2(direction.x * Mathf.Cos(angle) - direction.y * Mathf.Sin(angle), direction.x * Mathf.Sin(angle) + direction.y * Mathf.Cos(angle));
        }

        public override void OnStart(SoulBossActionContext context)
        {
            var cast = context.Cast;
            context.State = new Execution();
            if (context.Caster.Enraged) cast.Area.Rest *= EnrageRestScale;
            if (Kind == SoulBurrowerMove.Burrow)
            {
                cast.Destination = context.Reach(cast.Start + Vector2.ClampMagnitude(cast.Area.Target.Position - cast.Start, Travel));
                // the warning stands where it will come up from the start, filling until it bursts out on arrival
                cast.Area.Origin = cast.Destination;
                cast.Area.WindUp = ImpactAt(cast.WindUp, 0);
                cast.Area.Elapsed = 0;
            }
            else if (Kind == SoulBurrowerMove.Combo || Kind == SoulBurrowerMove.Rift || Kind == SoulBurrowerMove.Collapse)
            {
                var first = cast.Area;
                var planned = new List<SoulTelegraph>();
                Plan(first, cast.Start, cast.Facing, cast.Area.Target.Position, planned);
                context.Session.Shared.BossWarnings.Remove(first);
                cast.Areas.Clear();
                for (int i = 0; i < planned.Count; i++)
                {
                    var area = planned[i];
                    area.WindUp = i == 0 ? cast.WindUp : FollowLead;
                    area.Elapsed = area.WindUp - ImpactAt(cast.WindUp, i);
                    cast.Areas.Add(area);
                    if (area.Elapsed >= 0) context.Session.Shared.BossWarnings.Add(area);
                }
                cast.Area = cast.Areas[0];
            }
            Emit(context, SoulFxPhase.Link, cast.Area);
        }

        void Plan(SoulTelegraph first, Vector2 start, Vector2 facing, Vector2 target, List<SoulTelegraph> into)
        {
            Vector2 side = new Vector2(-facing.y, facing.x);
            for (int i = 0; i < Impacts; i++)
            {
                Vector2 origin = first.Origin, direction = first.Direction;
                float size = first.Size;
                if (Kind == SoulBurrowerMove.Combo) direction = Turn(facing, i == 0 ? ClawAngle : -ClawAngle);
                if (Kind == SoulBurrowerMove.Rift) { size = first.Size / Impacts; origin += facing * (size * i); }
                if (Kind == SoulBurrowerMove.Collapse) origin = target - facing * (first.Size * .5f) + side * (i == 0 ? 0 : i == 1 ? first.Width : -first.Width);
                into.Add(new SoulTelegraph { Caster = first.Caster, Target = first.Target, Data = first.Data, Name = first.Name,
                    Shape = first.Shape, Anchor = first.Anchor, Origin = origin, Direction = direction,
                    Size = size, Width = first.Width, Rest = first.Rest, Hostile = true, Hit = first.Hit });
            }
        }

        public override void OnTick(SoulBossActionContext context, float delta)
        {
            var cast = context.Cast;
            if (Kind == SoulBurrowerMove.Burrow && cast.Elapsed >= cast.WindUp)
                context.MoveTo(Vector2.Lerp(cast.Start, cast.Destination, Mathf.Clamp01((cast.Elapsed - cast.WindUp) / BurrowTravelTime)));
        }

        public override float NextPulseAfter(SoulBossCast cast)
        {
            if (Kind == SoulBurrowerMove.Plough) return base.NextPulseAfter(cast);
            if (Kind == SoulBurrowerMove.Burrow) return cast.Pulses == 1 ? BurrowTravelTime + EmergeTime : float.PositiveInfinity;
            return cast.Pulses < Impacts ? cast.Pulses * Interval : float.PositiveInfinity;
        }

        public override bool ApplyPulse(SoulBossActionContext context, float progress)
        {
            if (Kind == SoulBurrowerMove.Plough) return false;
            var cast = context.Cast;
            if (Kind == SoulBurrowerMove.Burrow && cast.Pulses == 0) return true;
            int index = Kind == SoulBurrowerMove.Burrow ? 0 : cast.Pulses;
            if (index >= cast.Areas.Count) return true;
            var area = cast.Areas[index];
            var hit = ((Execution)context.State).Hit;
            if (Kind == SoulBurrowerMove.Combo || Kind == SoulBurrowerMove.Collapse) hit.Clear();
            foreach (var hero in context.Session.Shared.Heroes)
                if (hero.Alive && area.Contains(hero.Position, hero.Stats.Radius) && hit.Add(hero))
                    context.Hit(hero, Kind == SoulBurrowerMove.Collapse ? 1 + index * .15f : 1, area);
            area.Struck = true;
            context.Session.Shared.BossWarnings.Remove(area);
            Emit(context, SoulFxPhase.Land, area);
            return true;
        }

        void Emit(SoulBossActionContext context, SoulFxPhase phase, SoulTelegraph area)
            => context.Session.CombatEvents.Add(new SoulCombatEvent { Kind = SoulEventKind.SkillFx, Actor = context.Caster,
                Target = area.Target, Skill = Skill, BossAction = this, Phase = phase, Point = area.Origin,
                Direction = area.Direction, Amount = area.Size, AreaWidth = area.Width, BossPulse = context.Cast.Pulses });

        public override int FrameAt(float elapsed, float windUp)
        {
            if (Kind == SoulBurrowerMove.Combo)
            {
                if (elapsed < windUp) return Mathf.Min(3, Mathf.FloorToInt(elapsed / windUp * 4));
                if (elapsed < windUp + .12f) return 4;
                if (elapsed < ImpactAt(windUp, 1)) return 5 + Mathf.Min(3, Mathf.FloorToInt((elapsed - windUp - .12f) / Mathf.Max(.01f, Interval - .12f) * 4));
                if (elapsed < windUp + ActiveTime) return 9;
                return Mathf.Min(11, 10 + Mathf.FloorToInt((elapsed - windUp - ActiveTime) / Mathf.Max(.01f, Recovery) * 2));
            }
            if (Kind == SoulBurrowerMove.Burrow)
            {
                if (elapsed < windUp) return Mathf.Min(3, Mathf.FloorToInt(elapsed / windUp * 4));
                if (elapsed < windUp + BurrowTravelTime) return 4 + Mathf.Min(3, Mathf.FloorToInt((elapsed - windUp) / BurrowTravelTime * 4));
                if (elapsed < ImpactAt(windUp, 0)) return 8 + Mathf.Min(3, Mathf.FloorToInt((elapsed - windUp - BurrowTravelTime) / EmergeTime * 4));
                if (elapsed < windUp + ActiveTime) return 12;
                return Mathf.Min(15, 13 + Mathf.FloorToInt((elapsed - windUp - ActiveTime) / Mathf.Max(.01f, Recovery) * 3));
            }
            if (Kind == SoulBurrowerMove.Throw)
            {
                float launch = Mathf.Max(.01f, windUp - RockFlightTime);
                if (elapsed < launch) return Mathf.Min(6, Mathf.FloorToInt(elapsed / launch * 7));
                if (elapsed < windUp) return 7 + Mathf.Min(1, Mathf.FloorToInt((elapsed - launch) / RockFlightTime * 2));
                if (elapsed < windUp + ActiveTime) return 9;
                return Mathf.Min(11, 10 + Mathf.FloorToInt((elapsed - windUp - ActiveTime) / Mathf.Max(.01f, Recovery) * 2));
            }
            return base.FrameAt(elapsed, windUp);
        }

        public override void PredictAreas(SoulTelegraph first, Vector2 start, Vector2 facing, IReadOnlyList<SoulCombatant> foes, List<SoulTelegraph> into)
        {
            if (Kind == SoulBurrowerMove.Combo || Kind == SoulBurrowerMove.Rift || Kind == SoulBurrowerMove.Collapse)
                Plan(first, start, facing, first.Target != null ? first.Target.Position : start + facing * Travel, into);
            else if (Kind == SoulBurrowerMove.Burrow)
                into.Add(new SoulTelegraph { Shape = SoulAreaShape.Circle, Anchor = SoulAreaAnchor.Target,
                    Origin = start + Vector2.ClampMagnitude((first.Target != null ? first.Target.Position : first.Origin) - start, Travel), Size = first.Size });
            else into.Add(first);
        }
    }
}
