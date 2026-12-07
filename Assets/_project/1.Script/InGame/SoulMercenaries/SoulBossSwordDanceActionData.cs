using System.Collections.Generic;
using UnityEngine;

namespace SoulMercenaries
{
    [CreateAssetMenu(menuName = "Soul Mercenaries/Boss Sword Dance")]
    public sealed class SoulBossSwordDanceActionData : SoulBossActionData
    {
        public const int DefaultStrikes = 3;
        [Min(1)] public int Count = DefaultStrikes;
        [Tooltip("Seconds between strikes.")] [Min(.6f)] public float Spacing = 1.45f;
        [Tooltip("Each later strike is placed when its warning appears, toward where the target stands then (2026-11-23).")]
        public bool Chase;
        int Strikes => Mathf.Max(1, Count);
        public float StrikeAt(int index) => .45f + index * Spacing;
        float FollowWarning => Mathf.Min(1.2f, Spacing - .15f);
        Vector2 Point(Vector2 start, Vector2 facing, float gap, int index)
            => start + facing * (index == 0 ? gap : index == 1 ? Mathf.Max(.5f, gap - 2.7f) : gap + 2);

        public override void OnStart(SoulBossActionContext context)
        {
            var cast = context.Cast; var first = cast.Area;
            foreach (var area in cast.Areas) context.Session.Shared.BossWarnings.Remove(area);
            cast.Areas.Clear();
            float gap = Mathf.Min(Travel, Vector2.Distance(cast.Start, first.Target.Position));
            for (int i = 0; i < Strikes; i++)
            {
                // All destinations lie on the same wall-checked corridor, including the backward cut.
                var point = context.Reach(Point(cast.Start, cast.Facing, gap, i));
                var area = new SoulTelegraph { Caster = first.Caster, Target = first.Target, Data = first.Data,
                    Name = first.Name + " · " + (i + 1) + "격", Shape = SoulAreaShape.Circle, Anchor = SoulAreaAnchor.Target,
                    Origin = point, Direction = cast.Facing, Size = first.Size, Width = first.Width,
                    WindUp = i == 0 ? cast.WindUp + StrikeAt(i) : FollowWarning,
                    Elapsed = i == 0 ? 0 : FollowWarning - cast.WindUp - StrikeAt(i), Hostile = true, Hit = first.Hit };
                cast.Areas.Add(area);
                if (area.Elapsed >= 0) context.Session.Shared.BossWarnings.Add(area);
            }
            cast.Area = cast.Areas[0]; cast.NextPulse = StrikeAt(0);
        }

        public override void OnTick(SoulBossActionContext context, float delta)
        {
            var cast = context.Cast;
            if (Chase)
                for (int i = 1; i < Strikes; i++)
                {
                    var area = cast.Areas[i];
                    // about to show: lay it toward where the prey stands now, one stride on from the strike before
                    if (area.Elapsed >= 0 || area.Elapsed + delta < 0) continue;
                    var prey = area.Target; var prev = cast.Areas[i - 1].Origin;
                    Vector2 toward = prey != null && prey.Alive ? prey.Position : prev + cast.Facing * 2;
                    area.Origin = context.Reach(prev + Vector2.ClampMagnitude(toward - prev, Travel * .6f));
                    if ((area.Origin - prev).sqrMagnitude > .0001f) area.Direction = (area.Origin - prev).normalized;
                }
            int index = Mathf.Min(cast.Pulses, Strikes - 1);
            float age = cast.Elapsed - cast.WindUp;
            if (age < StrikeAt(index) - .45f || cast.Pulses >= Strikes) return;
            var from = index == 0 ? cast.Start : cast.Areas[index - 1].Origin;
            context.MoveTo(Vector2.Lerp(from, cast.Areas[index].Origin, Mathf.InverseLerp(StrikeAt(index) - .45f, StrikeAt(index), age)));
        }

        public override float NextPulseAfter(SoulBossCast cast) => cast.Pulses < Strikes ? StrikeAt(cast.Pulses) : float.PositiveInfinity;
        public override bool ApplyPulse(SoulBossActionContext context, float progress)
        {
            var cast = context.Cast; var area = cast.Areas[cast.Pulses];
            foreach (var hero in context.Session.Shared.Heroes)
                if (hero.Alive && area.Contains(hero.Position, hero.Stats.Radius)) context.Hit(hero, cast.Pulses == Strikes - 1 ? 1.4f : 1, area);
            context.Session.CombatEvents.Add(new SoulCombatEvent { Kind = SoulEventKind.SkillFx, Actor = context.Caster,
                Skill = Skill, BossAction = this, Phase = SoulFxPhase.Land, Point = area.Origin, Direction = area.Direction,
                Amount = area.Size, AreaWidth = area.Width, BossPulse = cast.Pulses });
            area.Struck = true; context.Session.Shared.BossWarnings.Remove(area);
            return true;
        }

        public override void PredictAreas(SoulTelegraph first, Vector2 start, Vector2 facing, IReadOnlyList<SoulCombatant> foes, List<SoulTelegraph> into)
        {
            float gap = Mathf.Min(Travel, Vector2.Distance(start, first.Target != null ? first.Target.Position : start + facing * Travel));
            for (int i = 0; i < Strikes; i++) into.Add(new SoulTelegraph { Shape = SoulAreaShape.Circle,
                Anchor = SoulAreaAnchor.Target, Origin = Point(start, facing, gap, i), Size = first.Size });
        }

        public override int FrameAt(float elapsed, float windUp)
        {
            float age = elapsed - windUp;
            if (age < 0 || age >= ActiveTime) return base.FrameAt(elapsed, windUp);
            int index = Mathf.Clamp(Mathf.FloorToInt(age / Spacing), 0, Strikes - 1);
            float phase = age - (StrikeAt(index) - .45f);
            return PrepareFrames + (phase < .15f ? 0 : phase < .32f ? 1 : phase < .55f ? 2 : 3);
        }
    }
}
