using System;
using System.Collections.Generic;
using UnityEngine;

namespace SoulMercenaries
{
    public enum SoulCalderaMove { Vent, Clamp, Shot, Shed, Open, Overdrive, Ultimate }

    [CreateAssetMenu(menuName = "Soul Mercenaries/Boss Actions/Caldera Maw")]
    public sealed class SoulCalderaActionData : SoulBossActionData
    {
        public SoulCalderaMove Kind;
        public Sprite[] FarFrames = Array.Empty<Sprite>();
        public SoulMonsterData ShedMinion;
        [Min(1)] public int MaxShedMinions = 6;
        [Min(.1f)] public float RecoilDistance = 2.8f, RecoilTime = .42f, SecondLead = 1f, FlightTime = .55f;
        const float JetEnd = .18f, ShedAt = .5f;
        public float SecondAt => JetEnd + RecoilTime + SecondLead;
        public float LaunchAt(float windUp) => Kind == SoulCalderaMove.Shed ? ShedAt : windUp - FlightTime;

        public sealed class Execution
        {
            public Vector2 Aim, BodyFacing, MoveFrom, MoveTo;
            public float MoveAt = float.PositiveInfinity;
            public int Side;
            public bool Cued, SecondQueued;
        }

        static Vector2 Turn(Vector2 way, float angle)
        {
            float r = angle * Mathf.Deg2Rad;
            return new Vector2(way.x * Mathf.Cos(r) - way.y * Mathf.Sin(r), way.x * Mathf.Sin(r) + way.y * Mathf.Cos(r));
        }

        public override int FrameAt(float elapsed, float windUp)
        {
            if (Kind == SoulCalderaMove.Shot || Kind == SoulCalderaMove.Ultimate)
            {
                int release = Kind == SoulCalderaMove.Ultimate ? 8 : 4;
                float launch = LaunchAt(windUp);
                if (elapsed < launch) return Mathf.Min(release - 1, Mathf.FloorToInt(elapsed / launch * release));
                if (elapsed < windUp) return Mathf.Min(release + 3, release + Mathf.FloorToInt((elapsed - launch) / FlightTime * 4));
                return Mathf.Min(Frames.Length - 1, release + 4 + Mathf.FloorToInt((elapsed - windUp) / (ActiveTime + Recovery) * 4));
            }
            if (Kind == SoulCalderaMove.Shed)
            {
                if (elapsed < ShedAt) return Mathf.Min(5, Mathf.FloorToInt(elapsed / ShedAt * 6));
                if (elapsed < windUp) return 6 + Mathf.FloorToInt((elapsed - ShedAt) * 8) % 4;
                return Mathf.Min(11, 10 + Mathf.FloorToInt((elapsed - windUp) / (ActiveTime + Recovery) * 2));
            }
            if (Kind == SoulCalderaMove.Overdrive && elapsed >= windUp && elapsed < windUp + ActiveTime)
            {
                float age = elapsed - windUp;
                if (age >= JetEnd + RecoilTime && age < SecondAt)
                    return Mathf.Min(4, Mathf.FloorToInt((age - JetEnd - RecoilTime) / SecondLead * 5));
                float after = age >= SecondAt ? age - SecondAt : age;
                return Mathf.Min(9, 5 + Mathf.FloorToInt(after / (JetEnd + RecoilTime) * 5));
            }
            return base.FrameAt(elapsed, windUp);
        }

        public override float NextPulseAfter(SoulBossCast cast)
            => Kind == SoulCalderaMove.Open && cast.Pulses == 1 ? PulseInterval
                : Kind == SoulCalderaMove.Overdrive && cast.Pulses == 1 ? SecondAt : float.PositiveInfinity;

        public override void OnStart(SoulBossActionContext context)
        {
            var cast = context.Cast;
            var state = new Execution { Aim = cast.Facing, BodyFacing = cast.Facing,
                Side = context.Caster.PatternsUsed % 2 == 0 ? 1 : -1 };
            context.State = state;
            if (Kind == SoulCalderaMove.Vent || Kind == SoulCalderaMove.Overdrive)
            {
                SetVentPose(context, state, state.Side);
                state.MoveAt = cast.WindUp + JetEnd;
                state.MoveFrom = cast.Start; state.MoveTo = cast.Start - state.Aim * RecoilDistance;
            }
            if (Kind == SoulCalderaMove.Open)
            {
                var first = cast.Area;
                first.Direction = state.Aim;
                AddArea(context, Turn(state.Aim, 180), first.WindUp, 0);
                float due = cast.WindUp + PulseInterval;
                AddArea(context, Turn(state.Aim, 90), SecondLead, SecondLead - due);
                AddArea(context, Turn(state.Aim, 270), SecondLead, SecondLead - due);
            }
            if (Kind == SoulCalderaMove.Shed)
            {
                state.MoveAt = ShedAt + FlightTime;
                state.MoveFrom = cast.Start; state.MoveTo = cast.Start - state.Aim * RecoilDistance;
            }
            Emit(context, SoulFxPhase.Link, cast.Area, "back_center");
        }

        void SetVentPose(SoulBossActionContext context, Execution state, int side)
        {
            state.Side = side;
            state.BodyFacing = Turn(state.Aim, side * 90);
            context.Caster.Facing = context.Cast.Facing = state.BodyFacing;
            context.Cast.FrameOverride = side > 0 || FarFrames.Length != Frames.Length ? Frames : FarFrames;
        }

        void AddArea(SoulBossActionContext context, Vector2 direction, float windup, float elapsed)
        {
            var first = context.Cast.Area;
            var area = new SoulTelegraph { Caster = first.Caster, Target = first.Target, Data = first.Data, Name = first.Name,
                Shape = first.Shape, Anchor = first.Anchor, Origin = context.Caster.Position + direction * OriginForward,
                Direction = direction, Size = first.Size, Width = first.Width, WindUp = windup, Elapsed = elapsed,
                Hostile = true, Hit = first.Hit };
            context.Cast.Areas.Add(area);
            if (elapsed >= 0) context.Session.Shared.BossWarnings.Add(area);
        }

        public override void OnTick(SoulBossActionContext context, float delta)
        {
            var cast = context.Cast; var state = (Execution)context.State;
            bool projectile = Kind == SoulCalderaMove.Shot || Kind == SoulCalderaMove.Ultimate;
            if ((projectile || Kind == SoulCalderaMove.Shed) && !state.Cued && cast.Elapsed >= LaunchAt(cast.WindUp))
            {
                state.Cued = true;
                foreach (var area in cast.Areas) Emit(context, SoulFxPhase.Approach, area, projectile ? "mouth" : "back_center");
                if (projectile)
                {
                    state.MoveAt = LaunchAt(cast.WindUp) + .15f;
                    state.MoveFrom = context.Caster.Position;
                    state.MoveTo = state.MoveFrom - state.Aim * RecoilDistance;
                }
            }
            if (cast.Elapsed >= state.MoveAt)
            {
                float duration = Kind == SoulCalderaMove.Shed ? Mathf.Max(.1f, cast.WindUp - state.MoveAt) : RecoilTime;
                float travel = Mathf.Clamp01((cast.Elapsed - state.MoveAt) / duration);
                context.MoveTo(Vector2.Lerp(state.MoveFrom, state.MoveTo, Mathf.SmoothStep(0, 1, travel)), true);
                context.Caster.Facing = cast.Facing = state.BodyFacing;
            }
            float secondPrep = cast.WindUp + JetEnd + RecoilTime;
            if (Kind == SoulCalderaMove.Overdrive && !state.SecondQueued && cast.Elapsed >= secondPrep)
            {
                state.SecondQueued = true;
                state.Aim = -state.Aim;
                SetVentPose(context, state, -state.Side);
                AddArea(context, state.Aim, SecondLead, cast.Elapsed - secondPrep - delta);
                state.MoveAt = cast.WindUp + SecondAt + JetEnd;
                state.MoveFrom = context.Caster.Position; state.MoveTo = state.MoveFrom - state.Aim * RecoilDistance;
            }
        }

        public override bool ApplyPulse(SoulBossActionContext context, float progress)
        {
            var cast = context.Cast;
            var state = (Execution)context.State;
            int from = Kind == SoulCalderaMove.Open ? cast.Pulses * 2 : Kind == SoulCalderaMove.Overdrive ? cast.Pulses : 0;
            int count = Kind == SoulCalderaMove.Open ? 2 : Kind == SoulCalderaMove.Shed ? cast.Areas.Count : 1;
            var hit = new HashSet<SoulCombatant>();
            for (int i = from; i < Mathf.Min(cast.Areas.Count, from + count); i++)
            {
                var area = cast.Areas[i];
                foreach (var hero in context.Session.Shared.Heroes)
                    if (hero.Alive && area.Contains(hero.Position, hero.Stats.Radius) && hit.Add(hero)) context.Hit(hero, area: area);
                string socket = Kind == SoulCalderaMove.Open ? "back_" + i
                    : Kind == SoulCalderaMove.Vent || Kind == SoulCalderaMove.Overdrive ? state.Side > 0 ? "vent_near" : "vent_far" : "mouth";
                Emit(context, SoulFxPhase.Land, area, socket);
                if (Kind == SoulCalderaMove.Shed) context.SpawnMinion(ShedMinion, area.Origin, MaxShedMinions);
                area.Struck = true;
                context.Session.Shared.BossWarnings.Remove(area);
            }
            return true;
        }

        void Emit(SoulBossActionContext context, SoulFxPhase phase, SoulTelegraph area, string socket)
            => context.Session.CombatEvents.Add(new SoulCombatEvent { Kind = SoulEventKind.SkillFx, Actor = context.Caster,
                Target = area.Target, Skill = Skill, BossAction = this, Phase = phase, Point = area.Origin,
                Direction = area.Direction, Amount = area.Size, AreaWidth = area.Width, BossPulse = context.Cast.Pulses, Label = socket });

        public override void PredictAreas(SoulTelegraph first, Vector2 start, Vector2 facing, IReadOnlyList<SoulCombatant> foes, List<SoulTelegraph> into)
        {
            if (Kind != SoulCalderaMove.Open) { into.Add(first); return; }
            foreach (float angle in new[] { 0f, 180f, 90f, 270f })
            {
                Vector2 direction = Turn(facing, angle);
                into.Add(new SoulTelegraph { Shape = first.Shape, Anchor = first.Anchor, Size = first.Size,
                    Width = first.Width, Origin = start + direction * OriginForward, Direction = direction });
            }
        }
    }
}
