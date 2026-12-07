using System;
using System.Collections.Generic;
using UnityEngine;

namespace SoulMercenaries
{
    public enum SoulToadMove { Harpoon, Leap, Kick, Spit, Spores, Sweep, Bloom }

    [CreateAssetMenu(menuName = "Soul Mercenaries/Boss Actions/Toad Lord")]
    public sealed class SoulToadActionData : SoulBossActionData
    {
        public SoulToadMove Kind;
        public SoulActiveSkillData PoolSkill, SpitSkill;
        [Min(.05f)] public float TongueTime = .12f, SpitFlight = .22f, BloomLead = 1.3f, BloomInterval = .45f;
        [Min(.01f)] public float TongueRetract = .14f;
        [Min(0)] public float TongueReadyLead = .06f;
        [Min(0)] public int OpenStart = 4, OpenEnd = 7;
        [Range(.1f, .9f)] public float LeapApex = .45f;
        [Min(.1f)] public float TongueWidth = .65f, BloomRadius = 2.2f, BloomSpread = 6.8f;
        [Min(1)] public int PoolLimit = 2;
        [Range(.1f, 1)] public float EnrageRestScale = .7f;
        public sealed class Execution
        {
            public bool Cancelled;
            public Vector2 TongueHit;
            public float Progress;
            public readonly HashSet<SoulCombatant> Hit = new HashSet<SoulCombatant>();
            public readonly List<SoulBossAftermath> Blooms = new List<SoulBossAftermath>();
        }

        public static Vector2 Turn(Vector2 direction, float degrees)
        {
            float a = degrees * Mathf.Deg2Rad;
            return new Vector2(direction.x * Mathf.Cos(a) - direction.y * Mathf.Sin(a), direction.x * Mathf.Sin(a) + direction.y * Mathf.Cos(a));
        }

        public override void OnStart(SoulBossActionContext context)
        {
            var cast = context.Cast; context.State = new Execution();
            if (context.Caster.Enraged) cast.Area.Rest *= EnrageRestScale;
            if (Kind == SoulToadMove.Harpoon)
                cast.Destination = context.Session.Map.Sight(cast.Area.Origin, cast.Area.Origin + cast.Area.Direction * cast.Area.Size)
                    ? cast.Area.Origin + cast.Area.Direction * cast.Area.Size : TongueEnd(context);
            if (Kind == SoulToadMove.Bloom && PoolSkill != null)
            {
                context.Session.TrimBossFields(context.Caster, PoolSkill, 0);
                if (SpitSkill != null) context.Caster.SkillCooldowns[SoulSkillUsePolicy.Id(SpitSkill)] = BloomLead + BloomInterval * 2 + cast.WindUp + ActiveTime + Recovery;
            }
            Emit(context, SoulFxPhase.Link, cast.Area);
        }

        Vector2 TongueEnd(SoulBossActionContext context)
        {
            var area = context.Cast.Area; Vector2 end = area.Origin;
            for (float d = .1f; d <= area.Size; d += .1f)
            {
                Vector2 next = area.Origin + area.Direction * d;
                if (!context.Session.Map.Sight(end, next) || !context.Session.Map.Clear(next, .1f)) break;
                end = next;
            }
            return end;
        }

        public Vector2 TongueDirection(SoulBossCast cast, float progress)
            => Kind == SoulToadMove.Sweep ? Turn(cast.Area.Direction, Mathf.Lerp(-cast.Area.Width * .5f, cast.Area.Width * .5f, progress)) : cast.Area.Direction;

        public override float LeapHeightAt(float progress)
        {
            if (Kind != SoulToadMove.Leap) return base.LeapHeightAt(progress);
            float t = Mathf.Clamp01(progress);
            return JumpHeight * (t < LeapApex ? Mathf.Sin(t / LeapApex * Mathf.PI * .5f) : 1 - Mathf.Pow((t - LeapApex) / (1 - LeapApex), 2));
        }

        public override bool ApplyPulse(SoulBossActionContext context, float progress)
        {
            var cast = context.Cast; var area = cast.Area; var state = (Execution)context.State;
            if (Kind == SoulToadMove.Harpoon)
            {
                if (state.Hit.Count > 0) return true;
                float length = Vector2.Distance(area.Origin, cast.Destination) * Mathf.Clamp01(progress * ActiveTime / TongueTime);
                SoulCombatant first = null; float nearest = float.MaxValue;
                foreach (var hero in context.Session.Shared.Heroes)
                {
                    Vector2 offset = hero.Position - area.Origin; float along = Vector2.Dot(offset, area.Direction);
                    float across = Mathf.Abs(offset.x * area.Direction.y - offset.y * area.Direction.x);
                    if (hero.Alive && along >= 0 && along <= length + hero.Stats.Radius && across <= area.Width * .5f + hero.Stats.Radius
                        && along < nearest && context.Session.Map.Sight(area.Origin, hero.Position)) { first = hero; nearest = along; }
                }
                if (first != null) { state.Hit.Add(first); state.TongueHit = first.Position; context.Hit(first); }
                return true;
            }
            if (Kind == SoulToadMove.Sweep)
            {
                float previous = state.Progress;
                Vector2 direction = TongueDirection(cast, (previous + progress) * .5f);
                var slice = new SoulTelegraph { Shape = SoulAreaShape.Cone, Anchor = SoulAreaAnchor.Forward,
                    Origin = area.Origin, Direction = direction, Size = area.Size,
                    Width = area.Width * (progress - previous) + TongueWidth / Mathf.Max(1, area.Size) * Mathf.Rad2Deg + 10 };
                foreach (var hero in context.Session.Shared.Heroes)
                    if (hero.Alive && slice.Contains(hero.Position, hero.Stats.Radius) && context.Session.Map.Sight(area.Origin, hero.Position) && state.Hit.Add(hero)) context.Hit(hero);
                state.Progress = progress;
                return true;
            }
            foreach (var hero in context.Session.Shared.Heroes)
                if (hero.Alive && area.Contains(hero.Position, hero.Stats.Radius)) context.Hit(hero);
            area.Struck = true; context.Session.Shared.BossWarnings.Remove(area);
            if (Kind == SoulToadMove.Spit)
            {
                context.Session.TrimBossFields(context.Caster, PoolSkill, PoolLimit - 1);
                var field = context.LeaveField(area.CircleCenter, PoolSkill); field.Pulse = 1;
            }
            if (Kind == SoulToadMove.Bloom)
            {
                var sites = new List<SoulTelegraph>();
                PlanBlooms(area, cast.Start, cast.Facing, sites);
                for (int i = 0; i < sites.Count; i++)
                {
                    var site = sites[i];
                    // Never place a whole danger disc through a wall, or stack discs in a cramped room.
                    if (!context.Session.Map.Clear(site.Origin, site.Size + .3f)) continue;
                    state.Blooms.Add(context.Session.ScheduleBossImpact(context, site, BloomLead + i * BloomInterval, .65f));
                }
            }
            Emit(context, SoulFxPhase.Land, area);
            return true;
        }

        void PlanBlooms(SoulTelegraph first, Vector2 start, Vector2 facing, List<SoulTelegraph> into)
        {
            for (int i = 0; i < 3; i++)
                into.Add(new SoulTelegraph { Caster = first.Caster, Target = first.Target, Data = first.Data, Name = "늪의 만개 · 포자 개화",
                    Shape = SoulAreaShape.Circle, Anchor = SoulAreaAnchor.Target, Origin = start + Turn(facing, (i - 1) * 75) * BloomSpread,
                    Direction = facing, Size = BloomRadius, Hostile = true, Hit = first.Hit });
        }

        public override void PredictAreas(SoulTelegraph first, Vector2 start, Vector2 facing, IReadOnlyList<SoulCombatant> foes, List<SoulTelegraph> into)
        {
            into.Add(first);
            if (Kind == SoulToadMove.Bloom) PlanBlooms(first, start, facing, into);
        }

        public override void OnFinish(SoulBossActionContext context, bool interrupted)
        {
            context.Cast.Area.Struck = true;
            if (interrupted) { ((Execution)context.State).Cancelled = true; context.Session.CancelBossImpacts(context); }
        }

        void Emit(SoulBossActionContext context, SoulFxPhase phase, SoulTelegraph area)
            => context.Session.CombatEvents.Add(new SoulCombatEvent { Kind = SoulEventKind.SkillFx, Actor = context.Caster,
                Target = area.Target, Skill = Skill, BossAction = this, Phase = phase, Point = area.CircleCenter,
                Direction = area.Direction, Amount = area.Size, AreaWidth = area.Width });

        public override int FrameAt(float elapsed, float windUp)
        {
            if (Kind == SoulToadMove.Harpoon && elapsed < windUp)
                return elapsed >= windUp - TongueReadyLead ? OpenStart : 0;
            if ((Kind == SoulToadMove.Harpoon || Kind == SoulToadMove.Sweep) && elapsed >= windUp)
            {
                float age = elapsed - windUp;
                if (age < ActiveTime) return Mathf.FloorToInt(Mathf.Lerp(OpenStart, OpenEnd + .99f, age / ActiveTime));
                if (age < ActiveTime + TongueRetract) return OpenEnd;
                return Mathf.Min(Frames.Length - 1, OpenEnd + 1 + Mathf.FloorToInt((age - ActiveTime - TongueRetract)
                    / Mathf.Max(.01f, Recovery - TongueRetract) * (Frames.Length - OpenEnd - 1)));
            }
            if (Kind == SoulToadMove.Spit)
            {
                float launch = Mathf.Max(.01f, windUp - SpitFlight);
                if (elapsed < launch) return Mathf.Min(5, Mathf.FloorToInt(elapsed / launch * 6));
                if (elapsed < windUp) return 6 + Mathf.Min(2, Mathf.FloorToInt((elapsed - launch) / SpitFlight * 3));
                return elapsed < windUp + ActiveTime ? 9 : Mathf.Min(11, 10 + Mathf.FloorToInt((elapsed - windUp - ActiveTime) / Mathf.Max(.01f, Recovery) * 2));
            }
            return base.FrameAt(elapsed, windUp);
        }
    }
}
