using System;
using System.Collections.Generic;
using UnityEngine;

namespace SoulMercenaries
{
    public enum SoulLakeMawMove { Intake, Roll, Jet, Frost, Whisker, Ward, Ultimate }

    [CreateAssetMenu(menuName = "Soul Mercenaries/Boss Actions/Lake Maw")]
    public sealed class SoulLakeMawActionData : SoulBossActionData
    {
        public SoulLakeMawMove Kind;
        [Min(.1f)] public float SuckTime = .5f, FollowLead = 1f, FollowSize = 3, FollowWidth = 90, FrostInterval = .45f;
        [Min(0)] public float PullDistance = 1.2f;
        [Range(.1f, 1)] public float EnrageRestScale = .65f;
        [Min(1)] public int UltimateWaves = 3;
        [Min(.1f)] public float WaveRadiusStep = 3, WaveInterval = .65f;
        [Min(0)] public float WavePowerStep = .2f;
        public bool Inhales => Kind == SoulLakeMawMove.Intake || Kind == SoulLakeMawMove.Ultimate;
        public override bool TargetsSelf => Kind == SoulLakeMawMove.Ward;
        public float ReleaseAt(float windUp) => Inhales ? windUp + SuckTime + FollowLead : windUp;

        public sealed class Execution
        {
            public readonly HashSet<SoulCombatant> Hit = new HashSet<SoulCombatant>();
            public Vector2 Facing;
        }

        public override int FrameAt(float elapsed, float windUp)
        {
            if (!Inhales) return base.FrameAt(elapsed, windUp);
            if (elapsed < windUp) return Mathf.Min(3, Mathf.FloorToInt(elapsed / windUp * 4));
            if (elapsed < windUp + SuckTime) return 4 + Mathf.Min(3, Mathf.FloorToInt((elapsed - windUp) / SuckTime * 4));
            float release = ReleaseAt(windUp);
            if (elapsed < release) return 8 + Mathf.Min(2, Mathf.FloorToInt((elapsed - windUp - SuckTime) / FollowLead * 3));
            if (elapsed < windUp + ActiveTime)
            {
                if (Kind != SoulLakeMawMove.Ultimate) return 11;
                int wave = Mathf.Min(UltimateWaves - 1, Mathf.FloorToInt((elapsed - release) / WaveInterval));
                return Mathf.Min(13, 11 + wave);
            }
            if (Kind == SoulLakeMawMove.Ultimate)
                return Mathf.Min(15, 14 + Mathf.FloorToInt((elapsed - windUp - ActiveTime) / Mathf.Max(.01f, Recovery) * 2));
            return Mathf.Min(Frames.Length - 1, 12 + Mathf.FloorToInt((elapsed - windUp - ActiveTime) / Mathf.Max(.01f, Recovery) * 4));
        }

        public override void OnStart(SoulBossActionContext context)
        {
            var cast = context.Cast;
            context.State = new Execution { Facing = cast.Facing };
            if (context.Caster.Enraged) cast.Area.Rest *= EnrageRestScale;
            if (Inhales)
            {
                var first = cast.Area;
                float due = ReleaseAt(cast.WindUp);
                int waves = Kind == SoulLakeMawMove.Ultimate ? UltimateWaves : 1;
                for (int i = 0; i < waves; i++)
                {
                    var next = new SoulTelegraph { Caster = first.Caster, Target = first.Target, Data = first.Data, Name = first.Name,
                        Shape = Kind == SoulLakeMawMove.Ultimate ? i == 0 ? SoulAreaShape.Circle : SoulAreaShape.Ring : SoulAreaShape.Cone,
                        Anchor = first.Anchor, Origin = first.Origin, Direction = first.Direction,
                        Size = FollowSize + i * WaveRadiusStep, Width = Kind == SoulLakeMawMove.Ultimate ? i == 0 ? 0 : FollowSize + (i - 1) * WaveRadiusStep : FollowWidth,
                        WindUp = FollowLead, Elapsed = FollowLead - due - i * WaveInterval, Hostile = true, Hit = first.Hit };
                    cast.Areas.Add(next);
                }
            }
            if (Kind == SoulLakeMawMove.Frost)
                for (int i = 1; i < cast.Areas.Count; i++) cast.Areas[i].Elapsed = -FrostInterval * i;
            if (Kind == SoulLakeMawMove.Ward)
            {
                cast.Area.Struck = true;
                context.Session.Shared.BossWarnings.Remove(cast.Area);
            }
            if (Kind == SoulLakeMawMove.Roll)
            {
                float side = context.Caster.PatternsUsed % 2 == 0 ? 1 : -1;
                Vector2 direction = new Vector2(-cast.Facing.y, cast.Facing.x) * side;
                var destination = context.Reach(cast.Start + direction * Travel);
                if (Vector2.Distance(destination, cast.Start) < Travel * .4f)
                {
                    direction = -direction;
                    destination = context.Reach(cast.Start + direction * Travel);
                }
                cast.Destination = destination;
                cast.Area.Direction = direction;
                cast.Area.Origin = cast.Start - direction * ContactReach;
                cast.Area.Size = Vector2.Distance(cast.Start, destination) + ContactReach * 2;
            }
            Emit(context, SoulFxPhase.Link, cast.Area);
        }

        public override void OnTick(SoulBossActionContext context, float delta)
        {
            if (!Inhales) return;
            var cast = context.Cast;
            float end = cast.WindUp + SuckTime;
            float overlap = Mathf.Max(0, Mathf.Min(cast.Elapsed, end) - Mathf.Max(cast.Elapsed - delta, cast.WindUp));
            if (overlap > 0)
                foreach (var hero in context.Session.Shared.Heroes)
                {
                    if (!hero.Alive || !cast.Area.Contains(hero.Position, hero.Stats.Radius)) continue;
                    float gap = context.Caster.Stats.Radius + hero.Stats.Radius + .4f;
                    if (Vector2.Distance(hero.Position, context.Caster.Position) <= gap) continue;
                    Vector2 direction = Kind == SoulLakeMawMove.Ultimate ? (hero.Position - context.Caster.Position).normalized : cast.Facing;
                    Vector2 stop = context.Caster.Position + direction * gap;
                    context.Pull(hero, stop, PullDistance * overlap / SuckTime);
                }
            if (cast.Elapsed >= end)
            {
                cast.Area.Struck = true;
                context.Session.Shared.BossWarnings.Remove(cast.Area);
            }
        }

        public override float NextPulseAfter(SoulBossCast cast)
        {
            if (Kind == SoulLakeMawMove.Ultimate) return cast.Pulses <= UltimateWaves ? SuckTime + FollowLead + (cast.Pulses - 1) * WaveInterval : float.PositiveInfinity;
            if (Inhales) return cast.Pulses == 1 ? SuckTime + FollowLead : float.PositiveInfinity;
            if (Kind == SoulLakeMawMove.Frost) return cast.Pulses < cast.Areas.Count ? FrostInterval * cast.Pulses : float.PositiveInfinity;
            return base.NextPulseAfter(cast);
        }

        public override bool ApplyPulse(SoulBossActionContext context, float progress)
        {
            if (Kind == SoulLakeMawMove.Roll) return false;
            var cast = context.Cast;
            if (Inhales && cast.Pulses == 0) return true;
            if (Kind == SoulLakeMawMove.Ward)
            {
                SoulCombat.ApplySelfBuffs(context.Caster, Skill);
                Emit(context, SoulFxPhase.Land, cast.Area);
                return true;
            }
            int index = Kind == SoulLakeMawMove.Ultimate ? cast.Pulses : Inhales ? 1 : Kind == SoulLakeMawMove.Frost ? cast.Pulses : 0;
            if (index >= cast.Areas.Count) return true;
            var area = cast.Areas[index];
            var state = (Execution)context.State;
            if (Kind == SoulLakeMawMove.Ultimate) state.Hit.Clear();
            foreach (var hero in context.Session.Shared.Heroes)
            {
                if (!hero.Alive || !area.Contains(hero.Position, hero.Stats.Radius) || !state.Hit.Add(hero)) continue;
                context.Hit(hero, Kind == SoulLakeMawMove.Ultimate ? 1 + (index - 1) * WavePowerStep : 1, area);
                if (Kind == SoulLakeMawMove.Whisker)
                    context.Pull(hero, context.Caster.Position + cast.Facing * (context.Caster.Stats.Radius + hero.Stats.Radius + .4f), PullDistance);
            }
            area.Struck = true;
            context.Session.Shared.BossWarnings.Remove(area);
            Emit(context, SoulFxPhase.Land, area);
            return true;
        }

        void Emit(SoulBossActionContext context, SoulFxPhase phase, SoulTelegraph area)
            => context.Session.CombatEvents.Add(new SoulCombatEvent { Kind = SoulEventKind.SkillFx, Actor = context.Caster,
                Target = area.Target, Skill = Skill, BossAction = this, Phase = phase, Point = area.Origin,
                Direction = area.Direction, Amount = area.Size, AreaWidth = area.Width, BossPulse = context.Cast.Pulses });

        public override void PredictAreas(SoulTelegraph first, Vector2 start, Vector2 facing, IReadOnlyList<SoulCombatant> foes, List<SoulTelegraph> into)
        {
            if (Kind == SoulLakeMawMove.Ward) return;
            into.Add(first);
            if (Inhales) into.Add(new SoulTelegraph { Shape = Kind == SoulLakeMawMove.Ultimate ? SoulAreaShape.Circle : SoulAreaShape.Cone,
                Anchor = first.Anchor, Origin = first.Origin, Direction = first.Direction,
                Size = FollowSize + (Kind == SoulLakeMawMove.Ultimate ? (UltimateWaves - 1) * WaveRadiusStep : 0), Width = FollowWidth });
        }
    }
}
