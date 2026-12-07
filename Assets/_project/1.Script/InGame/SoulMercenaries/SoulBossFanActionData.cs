using System.Collections.Generic;
using UnityEngine;

namespace SoulMercenaries
{
    // Lines from the boss toward each mercenary at once (뼈 가시 행렬): the target's line and the nearest others', each its
    // own warning, up to Lines. A party that bunches shares one line; a scattered one draws one each.
    [CreateAssetMenu(menuName = "Soul Mercenaries/Boss Fan Action")]
    public sealed class SoulBossFanActionData : SoulBossActionData
    {
        [Min(1)] public int Lines = 3;
        [Tooltip("Another mercenary within this angle of a line already drawn shares it.")]
        [Range(0, 90)] public float Merge = 12;
        [Tooltip("More than 1: after each strike every line turns by VolleyTurn and strikes again PulseInterval later, each a fresh warning.")]
        [Min(1)] public int Volleys = 1;
        [Range(-90, 90)] public float VolleyTurn = 25;

        public override bool ApplyPulse(SoulBossActionContext context, float progress)
        {
            if (Volleys <= 1) return false;
            var cast = context.Cast;
            var struck = new HashSet<SoulCombatant>();
            foreach (var line in cast.Areas)
            {
                foreach (var hero in context.Session.Shared.Heroes)
                    if (hero.Alive && line.Contains(hero.Position, hero.Stats.Radius) && struck.Add(hero)) context.Hit(hero, 1, line);
                context.Session.CombatEvents.Add(new SoulCombatEvent { Kind = SoulEventKind.SkillFx, Actor = context.Caster, Target = line.Target,
                    Skill = Skill, BossAction = this, Phase = SoulFxPhase.Land, Point = line.Origin, Direction = line.Direction,
                    Amount = line.Size, AreaWidth = line.Width, BossPulse = cast.Pulses });
            }
            if (cast.Pulses + 1 >= Volleys)
            {
                foreach (var line in cast.Areas)
                {
                    line.Struck = true;
                    context.Session.Shared.BossWarnings.Remove(line);
                }
                return true;
            }
            // the next volley: each line turned, between where the last ones were, warned anew
            float radians = VolleyTurn * Mathf.Deg2Rad;
            foreach (var line in cast.Areas)
            {
                Vector2 d = line.Direction;
                line.Direction = new Vector2(d.x * Mathf.Cos(radians) - d.y * Mathf.Sin(radians), d.x * Mathf.Sin(radians) + d.y * Mathf.Cos(radians));
                line.Origin = cast.Start + line.Direction * OriginForward;
                line.Elapsed = Mathf.Max(0, cast.Elapsed - cast.WindUp - cast.NextPulse);
                line.WindUp = PulseInterval;
                line.Seen.Clear(); line.Missed.Clear(); line.Caught.Clear();
            }
            return true;
        }

        public override void OnStart(SoulBossActionContext context)
        {
            var cast = context.Cast; var first = cast.Area;
            foreach (var direction in Directions(context.Caster.Position, cast.Facing, context.Session.Shared.Heroes))
            {
                var line = new SoulTelegraph { Caster = first.Caster, Target = first.Target, Data = first.Data, Name = first.Name,
                    Shape = first.Shape, Anchor = first.Anchor, Size = first.Size, Width = first.Width, Hit = first.Hit, Hits = first.Hits,
                    Hostile = first.Hostile, WindUp = first.WindUp, Rest = first.Rest, Elapsed = first.Elapsed,
                    Origin = cast.Start + direction * OriginForward, Direction = direction };
                cast.Areas.Add(line);
                if (line.Elapsed >= 0) context.Session.Shared.BossWarnings.Add(line);
            }
        }

        public override void PredictAreas(SoulTelegraph first, Vector2 start, Vector2 facing, IReadOnlyList<SoulCombatant> foes, List<SoulTelegraph> into)
        {
            into.Add(first);
            foreach (var direction in Directions(start, facing, foes))
                into.Add(new SoulTelegraph { Shape = first.Shape, Anchor = first.Anchor, Size = first.Size, Width = first.Width,
                    Origin = start + direction * OriginForward, Direction = direction });
        }

        // The extra lines past the first (which faces the target), nearest mercenaries first.
        List<Vector2> Directions(Vector2 start, Vector2 facing, IReadOnlyList<SoulCombatant> foes)
        {
            var others = new List<SoulCombatant>();
            foreach (var foe in foes) if (foe.Alive && !foe.Invulnerable) others.Add(foe);
            others.Sort((a, b) => Vector2.Distance(a.Position, start).CompareTo(Vector2.Distance(b.Position, start)));
            var drawn = new List<Vector2> { facing };
            var extra = new List<Vector2>();
            foreach (var foe in others)
            {
                if (drawn.Count >= Lines) break;
                Vector2 toward = foe.Position - start;
                if (toward.sqrMagnitude < .0001f) continue;
                toward.Normalize();
                if (drawn.Exists(d => Vector2.Angle(d, toward) < Merge)) continue;
                drawn.Add(toward); extra.Add(toward);
            }
            return extra;
        }
    }
}
