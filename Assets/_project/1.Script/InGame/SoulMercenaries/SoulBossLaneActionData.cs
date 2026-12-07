using System;
using System.Collections.Generic;
using UnityEngine;

namespace SoulMercenaries
{
    // One volley of a room-wide pattern. Box: parallel lanes across the whole room (gaps between them are the way out);
    // Circle / Ring: around the caster (Ring: Width is the inner radius, the refuge).
    [Serializable]
    public struct SoulBossLaneVolley
    {
        public float At, Power;
        public SoulAreaShape Shape;
        [Tooltip("Box: the lanes' direction, degrees from the caster's facing.")] public float Angle;
        [Tooltip("Box: lane width. Ring: inner radius.")] public float Width;
        [Tooltip("Box: centre-to-centre spacing.")] public float Spacing;
        [Tooltip("Box: offset of the first lane, a share of Spacing.")] [Range(0, 1)] public float Phase;
        [Tooltip("Circle / Ring: outer radius.")] public float Size;
        [Tooltip("Box: a body struck is carried this far along the lane (a current).")] public float Drag;
        [Tooltip("Circle: a checkerboard of circles (radius Size) over the whole room, Spacing apart, laid from the caster; Phase ≥ .5 takes the other squares.")]
        public bool Grid;
    }

    // 맵 전체 공격 (2026-11-23, 9층 망자의 강 · 10층 어둠의 장막 / 일식의 심판): volleys that cover the room the boss
    // fights in. Each volley is warned from the moment the previous one strikes (the first: from the start), so the
    // party always sees exactly where the next blow falls and walks into the gaps.
    [CreateAssetMenu(menuName = "Soul Mercenaries/Boss Lane Action")]
    public sealed class SoulBossLaneActionData : SoulBossActionData
    {
        public SoulBossLaneVolley[] Volleys = Array.Empty<SoulBossLaneVolley>();

        sealed class State { public readonly List<List<SoulTelegraph>> Groups = new List<List<SoulTelegraph>>(); public RectInt Room; }

        public override float NextPulseAfter(SoulBossCast cast) => cast.Pulses < Volleys.Length ? Volleys[cast.Pulses].At : float.PositiveInfinity;

        List<SoulTelegraph> Build(int index, RectInt room, Vector2 caster, Vector2 facing, SoulTelegraph template)
        {
            var volley = Volleys[index];
            var areas = new List<SoulTelegraph>();
            SoulTelegraph Make() => new SoulTelegraph { Caster = template?.Caster, Target = template?.Target, Data = template?.Data,
                Name = template?.Name, Hostile = true, Hit = template != null ? template.Hit : default, Rest = template != null ? template.Rest : 0, Hits = 1 };
            if (volley.Shape == SoulAreaShape.Circle && volley.Grid && volley.Spacing > 0)
            {
                // 2026-12-04 흑검의 장막: one colour of a checkerboard falls, then the other — the gaps are where the next falls
                int parity = volley.Phase >= .5f ? 1 : 0;
                int i0 = Mathf.FloorToInt((room.xMin - caster.x) / volley.Spacing), i1 = Mathf.CeilToInt((room.xMax - caster.x) / volley.Spacing);
                int j0 = Mathf.FloorToInt((room.yMin - caster.y) / volley.Spacing), j1 = Mathf.CeilToInt((room.yMax - caster.y) / volley.Spacing);
                for (int i = i0; i <= i1; i++)
                    for (int j = j0; j <= j1; j++)
                    {
                        if (((i + j) % 2 + 2) % 2 != parity) continue;
                        var point = caster + new Vector2(i, j) * volley.Spacing;
                        if (point.x < room.xMin + .5f || point.x > room.xMax - .5f || point.y < room.yMin + .5f || point.y > room.yMax - .5f) continue;
                        var area = Make(); area.Shape = SoulAreaShape.Circle; area.Anchor = SoulAreaAnchor.Self; area.Origin = point; area.Direction = facing;
                        area.Size = volley.Size; area.Width = 1;
                        areas.Add(area);
                    }
                return areas;
            }
            if (volley.Shape != SoulAreaShape.Box)
            {
                var area = Make(); area.Shape = volley.Shape; area.Anchor = SoulAreaAnchor.Self; area.Origin = caster; area.Direction = facing;
                area.Size = volley.Size; area.Width = volley.Shape == SoulAreaShape.Ring ? volley.Width : 1;
                areas.Add(area); return areas;
            }
            float radians = volley.Angle * Mathf.Deg2Rad;
            Vector2 d = new Vector2(facing.x * Mathf.Cos(radians) - facing.y * Mathf.Sin(radians), facing.x * Mathf.Sin(radians) + facing.y * Mathf.Cos(radians)).normalized;
            Vector2 n = new Vector2(-d.y, d.x);
            Vector2 centre = room.center;
            float reach = new Vector2(room.width, room.height).magnitude * .5f + 1;
            float spacing = Mathf.Max(volley.Width + 1, volley.Spacing);
            // lanes are laid from the caster outward, so the boss's own spot is always on the same grid
            float start = Vector2.Dot(caster - centre, n) + volley.Phase * spacing;
            int first = Mathf.CeilToInt((-reach - start) / spacing), last = Mathf.FloorToInt((reach - start) / spacing);
            for (int k = first; k <= last; k++)
            {
                Vector2 through = centre + n * (start + k * spacing);
                if (!Clip(room, through, d, out float t0, out float t1)) continue;
                var area = Make(); area.Shape = SoulAreaShape.Box; area.Anchor = SoulAreaAnchor.Self; area.Direction = d;
                area.Origin = through + d * ((t0 + t1) * .5f); area.Size = t1 - t0; area.Width = volley.Width;
                areas.Add(area);
            }
            return areas;
        }

        // The part of the line through `point` along `d` that lies inside the room (Liang–Barsky).
        static bool Clip(RectInt room, Vector2 point, Vector2 d, out float t0, out float t1)
        {
            t0 = -1000; t1 = 1000;
            float[] p = { -d.x, d.x, -d.y, d.y };
            float[] q = { point.x - room.xMin, room.xMax - point.x, point.y - room.yMin, room.yMax - point.y };
            for (int i = 0; i < 4; i++)
            {
                if (Mathf.Abs(p[i]) < .00001f) { if (q[i] < 0) return false; continue; }
                float r = q[i] / p[i];
                if (p[i] < 0) t0 = Mathf.Max(t0, r); else t1 = Mathf.Min(t1, r);
            }
            return t1 - t0 > .5f;
        }

        public override void OnStart(SoulBossActionContext context)
        {
            var cast = context.Cast; var first = cast.Area;
            var state = new State { Room = context.Session.BossRoomAround(cast.Start) };
            context.State = state;
            foreach (var area in cast.Areas) context.Session.Shared.BossWarnings.Remove(area);
            cast.Areas.Clear();
            for (int i = 0; i < Volleys.Length; i++)
            {
                var group = Build(i, state.Room, cast.Start, cast.Facing, first);
                state.Groups.Add(group);
                foreach (var area in group)
                {
                    // each volley shows once the one before it has struck, and fills exactly when it lands
                    float shown = i == 0 ? 0 : cast.WindUp + Volleys[i - 1].At;
                    area.WindUp = cast.WindUp + Volleys[i].At - shown;
                    area.Elapsed = -shown;
                    cast.Areas.Add(area);
                    if (area.Elapsed >= 0) context.Session.Shared.BossWarnings.Add(area);
                }
            }
            if (cast.Areas.Count == 0) cast.Areas.Add(first); else { cast.Area = cast.Areas[0]; cast.Area.Target = first.Target; }
            cast.NextPulse = Volleys.Length > 0 ? Volleys[0].At : 0;
        }

        public override bool ApplyPulse(SoulBossActionContext context, float progress)
        {
            var cast = context.Cast;
            if (!(context.State is State state) || cast.Pulses >= state.Groups.Count) return true;
            var volley = Volleys[cast.Pulses];
            var struck = new HashSet<SoulCombatant>();
            foreach (var area in state.Groups[cast.Pulses])
            {
                foreach (var hero in context.Session.Shared.Heroes)
                {
                    if (!hero.Alive || !area.Contains(hero.Position, hero.Stats.Radius) || !struck.Add(hero)) continue;
                    context.Hit(hero, volley.Power > 0 ? volley.Power : 1, area);
                    if (volley.Drag > 0 && hero.Alive) context.Pull(hero, hero.Position + area.Direction * (volley.Drag + hero.Stats.Radius + .4f), volley.Drag);
                }
                bool lane = area.Shape == SoulAreaShape.Box;
                context.Session.CombatEvents.Add(new SoulCombatEvent { Kind = SoulEventKind.SkillFx, Actor = context.Caster, Target = area.Target,
                    Skill = Skill, BossAction = this, Phase = SoulFxPhase.Land,
                    Point = lane ? area.Origin - area.Direction * area.Size * .5f : area.Origin, Direction = area.Direction,
                    Amount = area.Size, AreaWidth = area.Width, BossPulse = cast.Pulses });
                area.Struck = true; context.Session.Shared.BossWarnings.Remove(area);
            }
            return true;
        }

        public override void PredictAreas(SoulTelegraph first, Vector2 start, Vector2 facing, IReadOnlyList<SoulCombatant> foes, List<SoulTelegraph> into)
        {
            var room = new RectInt(Mathf.FloorToInt(start.x) - 11, Mathf.FloorToInt(start.y) - 11, 22, 22);
            for (int i = 0; i < Volleys.Length; i++) into.AddRange(Build(i, room, start, facing, null));
        }
    }

    public sealed partial class SoulDungeonSession
    {
        // The room a point stands in: the boss arena, else the hall or room around it, else a square around the point.
        internal RectInt BossRoomAround(Vector2 point)
        {
            bool Inside(RectInt r) => r.width > 0 && point.x >= r.xMin && point.x <= r.xMax && point.y >= r.yMin && point.y <= r.yMax;
            if (Layout != null)
            {
                if (Inside(Layout.BossArena)) return Layout.BossArena;
                foreach (var hall in Layout.Halls) if (Inside(hall)) return hall;
                foreach (var room in Layout.Rooms) if (Inside(room)) return room;
            }
            // no room on record (a practice field): as far as the floor stays open around the point, 12 at most each way
            int Open(Vector2Int step)
            {
                int reach = 0;
                for (int i = 1; i <= 12 && Map.Clear(point + (Vector2)step * i, .3f); i++) reach = i;
                return reach;
            }
            int left = Open(Vector2Int.left), right = Open(Vector2Int.right), down = Open(Vector2Int.down), up = Open(Vector2Int.up);
            return new RectInt(Mathf.FloorToInt(point.x) - left, Mathf.FloorToInt(point.y) - down, left + right + 1, down + up + 1);
        }
    }
}
