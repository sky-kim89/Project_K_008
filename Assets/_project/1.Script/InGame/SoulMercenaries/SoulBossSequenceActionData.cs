using System;
using System.Collections.Generic;
using UnityEngine;

namespace SoulMercenaries
{
    [Serializable]
    public struct SoulBossAreaStep
    {
        public Vector2 Offset; // x forward, y to the caster's left
        public float Angle;
        public bool OverrideArea;
        public SoulAreaShape Shape;
        public SoulAreaAnchor Anchor;
        public float Size, Width, Power;
    }

    // Each strike replaces its predecessor with a fresh readable warning.
    [CreateAssetMenu(menuName = "Soul Mercenaries/Boss Sequential Action")]
    public sealed class SoulBossSequenceActionData : SoulBossActionData
    {
        public SoulBossAreaStep[] Steps = Array.Empty<SoulBossAreaStep>();
        public float[] HitTimes = Array.Empty<float>();
        public float[] ActiveFrameTimes = Array.Empty<float>();
        [Tooltip("Every step warned together from the start, each striking at its own HitTime (a boulder's landing and the path it rolls on).")]
        public bool WarnAll;

        public float HitAt(int index) => HitTimes.Length == Steps.Length ? HitTimes[index] : index * PulseInterval;
        public override float NextPulseAfter(SoulBossCast cast)
            => cast.Pulses < Steps.Length ? HitAt(cast.Pulses) : float.PositiveInfinity;

        public override int FrameAt(float elapsed, float windUp)
        {
            float age = elapsed - windUp;
            if (ActiveFrameTimes.Length > 0 && age >= 0 && age < ActiveTime)
            {
                int frame = 0;
                while (frame + 1 < ActiveFrameTimes.Length && age >= ActiveFrameTimes[frame + 1]) frame++;
                return Mathf.Min(Frames.Length - 1, PrepareFrames + frame);
            }
            return base.FrameAt(elapsed, windUp);
        }

        void Place(SoulBossActionContext context, int index, SoulTelegraph destination = null)
        {
            if (Steps.Length == 0) return;
            var step = Steps[index];
            var area = destination ?? context.Cast.Area;
            if (step.OverrideArea)
            { area.Shape = step.Shape; area.Anchor = step.Anchor; area.Size = step.Size; area.Width = step.Width; }
            Vector2 forward = context.Cast.Facing, left = new Vector2(-forward.y, forward.x);
            area.Origin = context.Cast.Start + forward * step.Offset.x + left * step.Offset.y;
            float radians = step.Angle * Mathf.Deg2Rad;
            area.Direction = new Vector2(forward.x * Mathf.Cos(radians) - forward.y * Mathf.Sin(radians),
                forward.x * Mathf.Sin(radians) + forward.y * Mathf.Cos(radians));
        }

        public override void PredictAreas(SoulTelegraph first, Vector2 start, Vector2 facing, IReadOnlyList<SoulCombatant> foes, List<SoulTelegraph> into)
        {
            if (Steps.Length == 0) { into.Add(first); return; }
            Vector2 left = new Vector2(-facing.y, facing.x);
            foreach (var step in Steps)
            {
                float radians = step.Angle * Mathf.Deg2Rad;
                into.Add(new SoulTelegraph {
                    Shape = step.OverrideArea ? step.Shape : first.Shape, Anchor = step.OverrideArea ? step.Anchor : first.Anchor,
                    Size = step.OverrideArea ? step.Size : first.Size, Width = step.OverrideArea ? step.Width : first.Width,
                    Origin = start + facing * step.Offset.x + left * step.Offset.y,
                    Direction = new Vector2(facing.x * Mathf.Cos(radians) - facing.y * Mathf.Sin(radians), facing.x * Mathf.Sin(radians) + facing.y * Mathf.Cos(radians)) });
            }
        }

        public override void OnStart(SoulBossActionContext context)
        {
            Place(context, 0); context.Cast.NextPulse = Steps.Length > 0 ? HitAt(0) : 0;
            var first = context.Cast.Area;
            if (WarnAll)
            {
                // each warning fills up exactly when its own strike lands
                float windUp = first.WindUp;
                first.WindUp = windUp + HitAt(0);
                for (int i = 1; i < Steps.Length; i++)
                {
                    var area = new SoulTelegraph { Caster = first.Caster, Target = first.Target, Data = first.Data,
                        Name = first.Name, Shape = first.Shape, Anchor = first.Anchor, Size = first.Size, Width = first.Width,
                        Hit = first.Hit, Hostile = first.Hostile, WindUp = windUp + HitAt(i), Rest = first.Rest };
                    Place(context, i, area); context.Cast.Areas.Add(area); context.Session.Shared.BossWarnings.Add(area);
                }
                return;
            }
            for (int i = 1; i < Steps.Length && Mathf.Approximately(HitAt(i), HitAt(0)); i++)
            {
                var area = new SoulTelegraph { Caster = first.Caster, Target = first.Target, Data = first.Data,
                    Name = first.Name, Shape = first.Shape, Anchor = first.Anchor, Size = first.Size, Width = first.Width,
                    Hit = first.Hit, Hostile = first.Hostile, WindUp = first.WindUp, Rest = first.Rest };
                Place(context, i, area); context.Cast.Areas.Add(area); context.Session.Shared.BossWarnings.Add(area);
            }
        }

        public override bool ApplyPulse(SoulBossActionContext context, float progress)
        {
            var cast = context.Cast;
            var area = WarnAll ? cast.Areas[Mathf.Min(cast.Pulses, cast.Areas.Count - 1)] : cast.Area;
            var step = Steps.Length > cast.Pulses ? Steps[cast.Pulses] : default;
            foreach (var hero in context.Session.Shared.Heroes)
                if (hero.Alive && area.Contains(hero.Position, hero.Stats.Radius)
                    && (!HitEachTargetOnce || !cast.HitTargets.Contains(hero)))
                { context.Hit(hero, step.Power > 0 ? step.Power : 1, area); cast.HitTargets.Add(hero); }
            context.Session.CombatEvents.Add(new SoulCombatEvent { Kind = SoulEventKind.SkillFx,
                Actor = context.Caster, Target = area.Target, Skill = Skill, BossAction = this,
                Phase = SoulFxPhase.Land, Point = area.Origin, Direction = area.Direction,
                Amount = area.Size, AreaWidth = area.Width, BossPulse = cast.Pulses });
            if (WarnAll)
            {
                // struck: its warning goes, the others stay up until their own strike
                area.Struck = true;
                context.Session.Shared.BossWarnings.Remove(area);
                return true;
            }
            if (cast.Pulses + 1 < Steps.Length)
            {
                Place(context, cast.Pulses + 1);
                area.Elapsed = Mathf.Max(0, cast.Elapsed - cast.WindUp - cast.NextPulse);
                area.WindUp = HitAt(cast.Pulses + 1) - HitAt(cast.Pulses);
                area.Seen.Clear(); area.Missed.Clear(); area.Caught.Clear();
            }
            return true;
        }
    }
}
