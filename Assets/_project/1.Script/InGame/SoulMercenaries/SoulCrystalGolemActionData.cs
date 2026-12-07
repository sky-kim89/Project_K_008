using System;
using System.Collections.Generic;
using UnityEngine;

namespace SoulMercenaries
{
    public enum SoulCrystalMove { Hammer, Lance, Volley, Growth, Shove, Reform, Sixfold }

    [CreateAssetMenu(menuName = "Soul Mercenaries/Boss Actions/Crystal Golem")]
    public sealed class SoulCrystalGolemActionData : SoulBossActionData
    {
        public SoulCrystalMove Kind;
        [Min(.1f)] public float GrowthSpacing = 2.5f, CentreRadius = 2.4f, ProjectileLength = 2.2f;
        [Range(0, 60)] public float VolleyAngle = 30;
        [Range(.1f, 1)] public float EnrageRestScale = .75f;
        public bool Travels => Kind == SoulCrystalMove.Lance || Kind == SoulCrystalMove.Volley;
        public override bool TargetsSelf => Kind == SoulCrystalMove.Reform;
        public sealed class Execution
        {
            public readonly HashSet<SoulCombatant> Hit = new HashSet<SoulCombatant>();
            public float Progress;
            public bool Ended, Cancelled;
        }

        public static Vector2 Turn(Vector2 direction, float degrees)
        {
            float a = degrees * Mathf.Deg2Rad;
            return new Vector2(direction.x * Mathf.Cos(a) - direction.y * Mathf.Sin(a), direction.x * Mathf.Sin(a) + direction.y * Mathf.Cos(a));
        }

        SoulTelegraph Copy(SoulTelegraph first, Vector2 origin, Vector2 direction, SoulAreaShape shape, float size, float width)
            => new SoulTelegraph { Caster = first.Caster, Target = first.Target, Data = first.Data, Name = first.Name,
                Shape = shape, Anchor = shape == SoulAreaShape.Circle ? SoulAreaAnchor.Target : SoulAreaAnchor.Forward,
                Origin = origin, Direction = direction, Size = size, Width = width, Rest = first.Rest, WindUp = first.WindUp,
                Hostile = true, Hit = first.Hit, Hits = 1 };

        void Plan(SoulTelegraph first, Vector2 start, Vector2 facing, List<SoulTelegraph> into)
        {
            if (Kind == SoulCrystalMove.Volley)
                for (int i = -1; i <= 1; i++) into.Add(Copy(first, first.Origin, Turn(facing, i * VolleyAngle), SoulAreaShape.Box, first.Size, first.Width));
            else if (Kind == SoulCrystalMove.Growth)
            {
                var side = Turn(facing, 90) * GrowthSpacing;
                into.Add(Copy(first, first.Origin, facing, SoulAreaShape.Circle, first.Size, 1));
                into.Add(Copy(first, first.Origin + side * 1.6f, facing, SoulAreaShape.Circle, first.Size, 1));
            }
            else if (Kind == SoulCrystalMove.Sixfold)
            {
                into.Add(Copy(first, start, facing, SoulAreaShape.Circle, CentreRadius, 1));
                for (int i = 0; i < 6; i++) into.Add(Copy(first, start, Turn(facing, i * 60), SoulAreaShape.Box, first.Size, first.Width));
            }
            else if (Kind == SoulCrystalMove.Shove)
            {
                var side = Turn(facing, 90);
                into.Add(Copy(first, start - side * ContactReach, side, SoulAreaShape.Box, Travel + ContactReach * 2, first.Width));
            }
            else into.Add(first);
        }

        public override void PredictAreas(SoulTelegraph first, Vector2 start, Vector2 facing, IReadOnlyList<SoulCombatant> foes, List<SoulTelegraph> into)
        {
            if (!TargetsSelf) Plan(first, start, facing, into);
        }

        public override void OnStart(SoulBossActionContext context)
        {
            var cast = context.Cast; context.State = new Execution();
            if (context.Caster.Enraged) cast.Area.Rest *= EnrageRestScale;
            var planned = new List<SoulTelegraph>(); Plan(cast.Area, cast.Start, cast.Facing, planned);
            foreach (var area in cast.Areas) context.Session.Shared.BossWarnings.Remove(area);
            cast.Areas.Clear();
            foreach (var area in planned)
            {
                if (Kind == SoulCrystalMove.Growth && !context.Session.Map.Clear(area.Origin, area.Size + .2f)) continue;
                if (Travels || Kind == SoulCrystalMove.Sixfold && area.Shape == SoulAreaShape.Box)
                {
                    float clear = 0;
                    for (float d = .1f; d <= area.Size; d += .1f)
                    {
                        var next = area.Origin + area.Direction * d;
                        if (!context.Session.Map.Clear(next, area.Width * .5f) || !context.Session.Map.Sight(area.Origin, next)) break;
                        clear = d;
                    }
                    area.Size = Mathf.Min(area.Size, clear);
                    if (area.Size < .2f) continue;
                }
                if (Kind == SoulCrystalMove.Sixfold && area.Shape == SoulAreaShape.Circle)
                    while (area.Size > 1 && !context.Session.Map.Clear(area.Origin, area.Size)) area.Size -= .2f;
                area.WindUp = cast.WindUp; area.Elapsed = 0; area.Hits = 1;
                cast.Areas.Add(area);
            }
            // A cramped corridor still gets one reachable warning, never an unannounced fallback hit.
            if (cast.Areas.Count == 0)
            {
                var fallback = planned[0]; fallback.Size = Mathf.Min(fallback.Size, .5f); fallback.Origin = cast.Start;
                cast.Areas.Add(fallback);
            }
            cast.Area = cast.Areas[0];
            if (Kind == SoulCrystalMove.Shove)
            {
                cast.Destination = context.Reach(cast.Start + cast.Area.Direction * Travel);
                cast.Area.Size = Vector2.Distance(cast.Start, cast.Destination) + ContactReach * 2;
                while (cast.Area.Size > .1f && !context.Session.Map.Sight(cast.Area.Origin, cast.Area.Origin + cast.Area.Direction * cast.Area.Size)) cast.Area.Size -= .1f;
            }
            foreach (var area in cast.Areas)
                if (!TargetsSelf) context.Session.Shared.BossWarnings.Add(area);
                else { area.Struck = true; area.Hostile = false; }
            Emit(context, SoulFxPhase.Link, cast.Area);
        }

        public override void OnTick(SoulBossActionContext context, float delta)
        {
            var state = (Execution)context.State;
            // Finish the swept path even when a coarse frame crosses the end of the active interval.
            if (Travels && !state.Ended && context.Cast.Elapsed >= context.Cast.WindUp + ActiveTime) ApplyPulse(context, 1);
        }

        public override bool ApplyPulse(SoulBossActionContext context, float progress)
        {
            var cast = context.Cast; var state = (Execution)context.State;
            bool swept = Travels || Kind == SoulCrystalMove.Shove;
            if (TargetsSelf)
            {
                if (!state.Ended) { SoulCombat.ApplySelfBuffs(context.Caster, Skill); Emit(context, SoulFxPhase.Land, cast.Area); state.Ended = true; }
                return true;
            }
            if (swept && progress < state.Progress) return true;
            foreach (var area in cast.Areas)
            {
                var hitArea = area;
                if (swept)
                {
                    bool shove = Kind == SoulCrystalMove.Shove;
                    float distance = shove ? Vector2.Distance(cast.Start, cast.Destination) : area.Size;
                    float offset = shove ? ContactReach : 0, half = shove ? ContactReach : ProjectileLength * .5f;
                    float from = Mathf.Max(0, offset + state.Progress * distance - half);
                    float to = Mathf.Min(area.Size, offset + progress * distance + half);
                    hitArea = Copy(area, area.Origin + area.Direction * from, area.Direction, SoulAreaShape.Box, to - from, area.Width);
                }
                foreach (var hero in context.Session.Shared.Heroes)
                    if (hero.Alive && hitArea.Contains(hero.Position, hero.Stats.Radius)
                        && context.Session.Map.Sight(area.Origin, hero.Position) && state.Hit.Add(hero)) context.Hit(hero, 1, hitArea);
                if (!swept || progress >= 1)
                {
                    area.Struck = true; context.Session.Shared.BossWarnings.Remove(area);
                    if (!state.Ended) Emit(context, SoulFxPhase.Land, area);
                }
            }
            state.Progress = Mathf.Max(state.Progress, progress);
            if (!swept || progress >= 1) state.Ended = true;
            return true;
        }

        public override void OnFinish(SoulBossActionContext context, bool interrupted)
            => ((Execution)context.State).Cancelled = interrupted;

        void Emit(SoulBossActionContext context, SoulFxPhase phase, SoulTelegraph area)
            => context.Session.CombatEvents.Add(new SoulCombatEvent { Kind = SoulEventKind.SkillFx, Actor = context.Caster,
                Target = area.Target, Skill = Skill, BossAction = this, Phase = phase,
                Point = area.Shape == SoulAreaShape.Circle ? area.CircleCenter
                    : Kind == SoulCrystalMove.Sixfold ? area.Origin + area.Direction * area.Size * .5f : area.Origin,
                Direction = area.Direction, Amount = area.Size, AreaWidth = area.Width });
    }
}
