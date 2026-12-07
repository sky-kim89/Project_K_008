using System.Collections.Generic;
using UnityEngine;

namespace SoulMercenaries
{
    // 추적 분출 (2026-11-23, 9층 저승의 손): from the boss a line of eruptions crawls after every mercenary — one trail
    // each — every step StepLength further toward where that mercenary stands now, warned PulseInterval ahead. Standing
    // still is caught; moving on keeps it one step behind. ActiveTime: (Steps − 1) × PulseInterval + a little.
    [CreateAssetMenu(menuName = "Soul Mercenaries/Boss Trail Action")]
    public sealed class SoulBossTrailActionData : SoulBossActionData
    {
        [Min(2)] public int Steps = 6;
        [Min(.3f)] public float StepLength = 1.8f;
        [Min(1)] public int MaxTrails = 5;

        sealed class Trail { public SoulCombatant Prey; public SoulTelegraph Area; }

        public override void OnStart(SoulBossActionContext context)
        {
            var cast = context.Cast; var first = cast.Area;
            foreach (var area in cast.Areas) context.Session.Shared.BossWarnings.Remove(area);
            cast.Areas.Clear();
            var trails = new List<Trail>();
            foreach (var hero in context.Session.Shared.Heroes)
            {
                if (!hero.Alive || trails.Count >= MaxTrails) continue;
                var area = new SoulTelegraph { Caster = first.Caster, Target = hero, Data = first.Data, Name = first.Name,
                    Shape = SoulAreaShape.Circle, Anchor = SoulAreaAnchor.Target, Size = first.Size, Width = 1, Direction = cast.Facing,
                    Origin = Step(context, cast.Start, hero.Position, StepLength * 1.5f), WindUp = first.WindUp, Rest = first.Rest,
                    Hostile = true, Hit = first.Hit, Hits = 1 };
                trails.Add(new Trail { Prey = hero, Area = area });
                cast.Areas.Add(area); context.Session.Shared.BossWarnings.Add(area);
            }
            if (cast.Areas.Count == 0) cast.Areas.Add(first); else cast.Area = cast.Areas[0];
            context.State = trails;
        }

        Vector2 Step(SoulBossActionContext context, Vector2 from, Vector2 toward, float length)
        {
            Vector2 next = from + Vector2.ClampMagnitude(toward - from, length);
            return context.Session.Map.Clear(next, .2f) ? next : from;
        }

        public override bool ApplyPulse(SoulBossActionContext context, float progress)
        {
            var cast = context.Cast;
            if (!(context.State is List<Trail> trails)) return true;
            var struck = new HashSet<SoulCombatant>();
            bool more = cast.Pulses + 1 < Steps;
            foreach (var trail in trails)
            {
                var area = trail.Area;
                foreach (var hero in context.Session.Shared.Heroes)
                    if (hero.Alive && area.Contains(hero.Position, hero.Stats.Radius) && struck.Add(hero)) context.Hit(hero, 1, area);
                context.Session.CombatEvents.Add(new SoulCombatEvent { Kind = SoulEventKind.SkillFx, Actor = context.Caster, Target = trail.Prey,
                    Skill = Skill, BossAction = this, Phase = SoulFxPhase.Land, Point = area.Origin, Direction = area.Direction,
                    Amount = area.Size, AreaWidth = area.Width, BossPulse = cast.Pulses });
                if (!more) { area.Struck = true; context.Session.Shared.BossWarnings.Remove(area); continue; }
                // a dead prey's trail runs on the way it was going
                Vector2 toward = trail.Prey.Alive ? trail.Prey.Position : area.Origin + area.Direction * StepLength;
                Vector2 next = Step(context, area.Origin, toward, StepLength);
                if ((next - area.Origin).sqrMagnitude > .0001f) area.Direction = (next - area.Origin).normalized;
                area.Origin = next;
                area.Elapsed = 0; area.WindUp = PulseInterval;
                area.Seen.Clear(); area.Missed.Clear(); area.Caught.Clear();
            }
            return true;
        }

        public override void PredictAreas(SoulTelegraph first, Vector2 start, Vector2 facing, IReadOnlyList<SoulCombatant> foes, List<SoulTelegraph> into)
        {
            foreach (var foe in foes)
            {
                if (foe == null || !foe.Alive || into.Count >= MaxTrails) continue;
                into.Add(new SoulTelegraph { Shape = SoulAreaShape.Circle, Anchor = SoulAreaAnchor.Target,
                    Origin = start + Vector2.ClampMagnitude(foe.Position - start, StepLength * Steps), Size = first.Size });
            }
        }

        public override int FrameAt(float elapsed, float windUp)
        {
            if (Frames.Length == 0) return -1;
            float age = elapsed - windUp;
            if (age < 0 || age >= ActiveTime) return base.FrameAt(elapsed, windUp);
            int prepare = Mathf.Clamp(PrepareFrames, 1, Frames.Length);
            int recover = Mathf.Clamp(RecoveryFrames, 1, Mathf.Max(1, Frames.Length - prepare));
            int active = Mathf.Max(1, Frames.Length - prepare - recover);
            return prepare + Mathf.Min(active - 1, Mathf.FloorToInt(age / ActiveTime * active * 2) % active);
        }
    }
}
