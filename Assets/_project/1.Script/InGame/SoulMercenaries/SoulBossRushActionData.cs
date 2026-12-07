using System.Collections.Generic;
using UnityEngine;

namespace SoulMercenaries
{
    // 연속 돌진 (2026-11-23, 9·10층): several fast dashes in a row, each one aimed again at a mercenary — a different one
    // when it can — and warned as its own lane for Gap seconds before it goes. A body the boss passes through is hit
    // once per dash; EndRadius > 0 adds a blow where each dash stops. Pool > 0 leaves hazard pools along the way.
    // ActiveTime must be Dashes × DashTime + (Dashes − 1) × Gap (the creator sets it).
    [CreateAssetMenu(menuName = "Soul Mercenaries/Boss Rush Action")]
    public sealed class SoulBossRushActionData : SoulBossActionData
    {
        [Min(1)] public int Dashes = 3;
        [Min(.1f)] public float DashTime = .3f, Gap = .6f;
        [Min(0)] public float EndRadius, EndPower = 1;
        public SoulActiveSkillData Pool;
        [Min(.5f)] public float PoolEvery = 2.5f;
        [Min(1)] public int PoolLimit = 5;

        sealed class State
        {
            public int Dash = -1;
            public Vector2 From, To;
            public bool Finished = true;
            public float Dropped;
            public readonly HashSet<SoulCombatant> Hit = new HashSet<SoulCombatant>();
            public readonly HashSet<SoulCombatant> Aimed = new HashSet<SoulCombatant>();
        }

        public float Cycle => DashTime + Gap;
        public float ExpectedActive => Dashes * DashTime + (Dashes - 1) * Gap;

        void Plan(SoulBossActionContext context, State state, SoulCombatant target, SoulTelegraph area)
        {
            var cast = context.Cast; var boss = context.Caster;
            Vector2 from = boss.Position;
            Vector2 aim = target != null ? target.Position - from : cast.Facing;
            Vector2 direction = aim.sqrMagnitude > .0001f ? aim.normalized : cast.Facing;
            // runs through its prey and on: a dash is a fixed length, not a stop at the target
            Vector2 to = context.Reach(from + direction * Travel);
            state.Dash++; state.From = from; state.To = to; state.Finished = false; state.Dropped = 0; state.Hit.Clear();
            if (target != null) state.Aimed.Add(target);
            boss.Facing = cast.Facing = direction;
            area.Target = target; area.Shape = SoulAreaShape.Box; area.Anchor = SoulAreaAnchor.Forward; area.Direction = direction;
            area.Origin = from - direction * ContactReach;
            area.Size = Vector2.Distance(from, to) + ContactReach * 2;
            area.Seen.Clear(); area.Missed.Clear(); area.Caught.Clear();
        }

        SoulCombatant NextTarget(SoulBossActionContext context, State state)
        {
            SoulCombatant best = null; float bestScore = float.MaxValue;
            foreach (var hero in context.Session.Shared.Heroes)
            {
                if (!hero.Alive) continue;
                float score = Vector2.Distance(hero.Position, context.Caster.Position) + (state.Aimed.Contains(hero) ? 100 : 0);
                if (score < bestScore) { bestScore = score; best = hero; }
            }
            return best;
        }

        public override void OnStart(SoulBossActionContext context)
        {
            var state = new State(); context.State = state;
            Plan(context, state, context.Cast.Area.Target, context.Cast.Area);
        }

        public override bool ApplyPulse(SoulBossActionContext context, float progress) => true;

        public override void OnTick(SoulBossActionContext context, float delta)
        {
            var cast = context.Cast; var state = context.State as State; var boss = context.Caster;
            if (state == null) return;
            float age = cast.Elapsed - cast.WindUp;
            if (age < 0 || state.Dash >= Dashes) return;
            float phase = age - state.Dash * Cycle;
            var area = cast.Area;
            if (!state.Finished)
            {
                float progress = Mathf.Clamp01(phase / DashTime);
                if (phase < 0) return;
                Vector2 before = boss.Position;
                context.MoveTo(Vector2.Lerp(state.From, state.To, progress));
                boss.Facing = cast.Facing = area.Direction;
                foreach (var hero in context.Session.Shared.Heroes)
                    if (hero.Alive && !state.Hit.Contains(hero) && Distance(before, boss.Position, hero.Position) <= ContactReach + hero.Stats.Radius)
                    { state.Hit.Add(hero); context.Hit(hero, 1, area); }
                if (Pool != null)
                {
                    state.Dropped += Vector2.Distance(before, boss.Position);
                    if (state.Dropped >= PoolEvery)
                    {
                        state.Dropped -= PoolEvery;
                        context.Session.TrimBossFields(boss, Pool, PoolLimit - 1);
                        context.LeaveField(boss.Position, Pool).Pulse = 1;
                    }
                }
                if (progress < 1) return;
                state.Finished = true;
                if (EndRadius > 0)
                    foreach (var hero in context.Session.Shared.Heroes)
                        if (hero.Alive && Vector2.Distance(hero.Position, boss.Position) <= EndRadius + hero.Stats.Radius) context.Hit(hero, EndPower, area);
                context.Session.CombatEvents.Add(new SoulCombatEvent { Kind = SoulEventKind.SkillFx, Actor = boss, Target = area.Target,
                    Skill = Skill, BossAction = this, Phase = SoulFxPhase.Land, Point = state.From, Direction = area.Direction,
                    Amount = Vector2.Distance(state.From, boss.Position), AreaWidth = area.Width, BossPulse = state.Dash });
                area.Struck = true; context.Session.Shared.BossWarnings.Remove(area);
                if (state.Dash + 1 >= Dashes) { state.Dash = Dashes; return; }
                // the next lane: warned for Gap seconds from here
                var next = new SoulTelegraph { Caster = boss, Data = area.Data, Name = area.Name, Width = area.Width,
                    WindUp = Gap, Elapsed = Mathf.Max(0, phase - DashTime), Rest = area.Rest, Hostile = true, Hit = area.Hit, Hits = 1 };
                Plan(context, state, NextTarget(context, state), next);
                cast.Areas.Add(next); context.Session.Shared.BossWarnings.Add(next);
                cast.Area = next;
            }
        }

        static float Distance(Vector2 a, Vector2 b, Vector2 point)
        {
            Vector2 ab = b - a; float length = ab.sqrMagnitude;
            if (length < .000001f) return Vector2.Distance(a, point);
            return Vector2.Distance(point, a + ab * Mathf.Clamp01(Vector2.Dot(point - a, ab) / length));
        }

        public override void PredictAreas(SoulTelegraph first, Vector2 start, Vector2 facing, IReadOnlyList<SoulCombatant> foes, List<SoulTelegraph> into)
            => into.Add(new SoulTelegraph { Shape = SoulAreaShape.Box, Anchor = SoulAreaAnchor.Forward, Origin = start - facing * ContactReach,
                Direction = facing, Size = Travel + ContactReach * 2, Width = first.Width });

        public override int FrameAt(float elapsed, float windUp)
        {
            if (Frames.Length == 0) return -1;
            float age = elapsed - windUp;
            if (age < 0 || age >= ActiveTime) return base.FrameAt(elapsed, windUp);
            int prepare = Mathf.Clamp(PrepareFrames, 1, Frames.Length);
            int recover = Mathf.Clamp(RecoveryFrames, 1, Mathf.Max(1, Frames.Length - prepare));
            int active = Mathf.Max(1, Frames.Length - prepare - recover);
            float phase = age % Cycle;
            // dashing: the strike frames; between dashes: gathering again
            return phase < DashTime ? prepare + Mathf.Min(active - 1, Mathf.FloorToInt(phase / DashTime * active))
                : Mathf.Min(prepare - 1, Mathf.FloorToInt((phase - DashTime) / Gap * prepare));
        }
    }
}
