using System.Collections.Generic;
using UnityEngine;

namespace SoulMercenaries
{
    // 추격 회전베기 (2026-11-23, 10층 흑검 윤무): the boss spins and walks after the nearest mercenary, its circle going
    // with it, and strikes every PulseInterval. Stepping out once is not enough — whoever it chases must keep moving.
    // Speed stays under a mercenary's walk, so walking away does escape it.
    [CreateAssetMenu(menuName = "Soul Mercenaries/Boss Whirl Action")]
    public sealed class SoulBossWhirlActionData : SoulBossActionData
    {
        [Min(0)] public float Speed = 2.6f;
        [Min(0)] public float StopAt = .6f;

        public override void OnStart(SoulBossActionContext context)
        {
            var area = context.Cast.Area;
            area.Shape = SoulAreaShape.Circle; area.Anchor = SoulAreaAnchor.Self; area.Origin = context.Caster.Position;
        }

        public override void OnTick(SoulBossActionContext context, float delta)
        {
            var cast = context.Cast; var boss = context.Caster;
            float age = cast.Elapsed - cast.WindUp;
            if (age >= 0 && age < ActiveTime)
            {
                SoulCombatant prey = null; float nearest = float.MaxValue;
                foreach (var hero in context.Session.Shared.Heroes)
                {
                    if (!hero.Alive) continue;
                    float distance = Vector2.Distance(hero.Position, boss.Position);
                    if (distance < nearest) { nearest = distance; prey = hero; }
                }
                if (prey != null && nearest > StopAt)
                    context.MoveTo(Vector2.MoveTowards(boss.Position, prey.Position, Speed * delta));
            }
            foreach (var area in cast.Areas) area.Origin = boss.Position;
        }

        public override bool ApplyPulse(SoulBossActionContext context, float progress)
        {
            var cast = context.Cast; var area = cast.Area;
            area.Origin = context.Caster.Position;
            foreach (var hero in context.Session.Shared.Heroes)
                if (hero.Alive && area.Contains(hero.Position, hero.Stats.Radius)) context.Hit(hero, 1, area);
            context.Session.CombatEvents.Add(new SoulCombatEvent { Kind = SoulEventKind.SkillFx, Actor = context.Caster, Target = area.Target,
                Skill = Skill, BossAction = this, Phase = SoulFxPhase.Land, Point = area.Origin, Direction = cast.Facing,
                Amount = area.Size, AreaWidth = area.Width, BossPulse = cast.Pulses });
            // the next turn of the blade: a fresh warning, read again
            area.Elapsed = 0; area.WindUp = PulseInterval;
            area.Seen.Clear(); area.Missed.Clear(); area.Caught.Clear();
            return true;
        }

        public override void PredictAreas(SoulTelegraph first, Vector2 start, Vector2 facing, IReadOnlyList<SoulCombatant> foes, List<SoulTelegraph> into)
            => into.Add(new SoulTelegraph { Shape = SoulAreaShape.Circle, Anchor = SoulAreaAnchor.Self, Origin = start + facing * Mathf.Min(2, Speed * ActiveTime * .3f), Size = first.Size });

        public override int FrameAt(float elapsed, float windUp)
        {
            if (Frames.Length == 0) return -1;
            float age = elapsed - windUp;
            if (age < 0 || age >= ActiveTime) return base.FrameAt(elapsed, windUp);
            int prepare = Mathf.Clamp(PrepareFrames, 1, Frames.Length);
            int recover = Mathf.Clamp(RecoveryFrames, 1, Mathf.Max(1, Frames.Length - prepare));
            int active = Mathf.Max(1, Frames.Length - prepare - recover);
            return prepare + Mathf.FloorToInt(age * 10) % active;
        }
    }
}
