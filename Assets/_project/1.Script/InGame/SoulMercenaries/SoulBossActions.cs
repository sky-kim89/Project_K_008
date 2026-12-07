using System.Collections.Generic;
using UnityEngine;

namespace SoulMercenaries
{
    public sealed partial class SoulDungeonSession
    {
        readonly Dictionary<(SoulMonster, SoulCombatant), float> bossContactAt = new Dictionary<(SoulMonster, SoulCombatant), float>();
        bool StartBossAction(SoulMonster caster, SoulCombatant target, SoulTelegraphData data, int turn)
        {
            var action = data.Action;
            if (caster.BossCast != null || !SoulSkillUsePolicy.TryCommit(caster, action.Skill, target)) return false;
            Vector2 facing = target.Position - caster.Position;
            facing = facing.sqrMagnitude > .0001f ? facing.normalized : caster.Facing;
            if (action.Reverse) facing = -facing; // turn the back toward the prey before winding up the tail
            caster.Facing = facing;
            var cast = new SoulBossCast { Start = caster.Position, Facing = facing, FlyFromLeft = turn % 2 == 0 };
            if (action.Airborne) cast.NextPulse = action.PulseInterval * .5f;
            Vector2 direction = action.Reverse ? -facing : facing;
            SoulTelegraph Area(Vector2 origin) => new SoulTelegraph {
                Caster = caster, Target = target, Data = data, Name = data.SkillName,
                Shape = data.Shape, Anchor = data.Anchor, Size = data.Size, Width = data.Width,
                WindUp = data.WindUp, Rest = data.Rest, Origin = origin, Direction = direction, Hostile = true,
                Hit = new SoulHit { Raw = SkillRaw(caster, action.Skill), School = action.Skill.DamageSchool,
                    Kind = action.Skill.DamageKind, Melee = !action.Skill.Line },
                Hits = action.PulseInterval > 0 ? Mathf.CeilToInt(action.ActiveTime / action.PulseInterval) : 1
            };
            cast.Area = Area(data.Anchor == SoulAreaAnchor.Target && data.Shape == SoulAreaShape.Circle ? target.Position : caster.Position + direction * action.OriginForward);
            cast.Areas.Add(cast.Area);
            if (action.Airborne)
            {
                cast.Area.Origin = target.Position;
                cast.Area.WindUp += cast.NextPulse;
                if (data.Shape == SoulAreaShape.Box)
                {
                    cast.Area.Direction = Vector2.right;
                    for (int i = 1; i < data.Zones; i++)
                    {
                        float offset = ((i + 1) / 2) * (i % 2 == 1 ? -1 : 1) * action.FlightLaneSpacing;
                        var lane = Area(target.Position + Vector2.up * offset);
                        lane.Direction = Vector2.right; lane.WindUp += cast.NextPulse;
                        cast.Areas.Add(lane);
                    }
                }
            }
            if (data.Shape == SoulAreaShape.Circle && data.Zones > 1)
            {
                foreach (var hero in Shared.Heroes)
                {
                    if (cast.Areas.Count >= data.Zones) break;
                    if (hero.Alive && cast.Areas.TrueForAll(a => Vector2.Distance(a.Origin, hero.Position) > data.Size * 1.6f)) cast.Areas.Add(Area(hero.Position));
                }
                for (int tries = 0; cast.Areas.Count < data.Zones && tries < 50; tries++)
                {
                    float angle = (float)random.NextDouble() * Mathf.PI * 2;
                    Vector2 spot = target.Position + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (data.Size * 2 + (float)random.NextDouble() * 4);
                    if (Map.Clear(spot, .3f) && cast.Areas.TrueForAll(a => Vector2.Distance(a.Origin, spot) > data.Size * 1.6f)) cast.Areas.Add(Area(spot));
                }
                // Even a cramped room must execute the authored number of impacts.
                while (cast.Areas.Count < data.Zones) cast.Areas.Add(Area(target.Position));
            }
            if (action.Airborne) foreach (var area in cast.Areas) area.WindUp = data.WindUp + cast.NextPulse;
            if (action.WarningLead > 0)
                foreach (var area in cast.Areas) { area.Elapsed = action.WarningLead - area.WindUp; area.WindUp = action.WarningLead; }
            Vector2 destination = caster.Position + facing * (action.Move == SoulBossMove.Retreat ? -action.Travel : action.Travel);
            if (action.Move == SoulBossMove.Leap)
            {
                float gap = caster.Stats.Radius + target.Stats.Radius + .1f;
                destination = Vector2.Distance(caster.Position, target.Position) > gap ? target.Position - facing * gap : caster.Position;
                float distance = Vector2.Distance(caster.Position, destination);
                if (distance > action.Travel) destination = caster.Position + facing * action.Travel;
                // The landing warning is the actual reachable point, frozen before takeoff.
                destination = BossReach(caster, caster.Position, destination, false);
                cast.Area.Origin = destination;
            }
            else if (action.Move == SoulBossMove.Charge)
            {
                destination = BossReach(caster, caster.Position, destination, false);
                cast.Area.Origin = cast.Start - direction * action.ContactReach;
                cast.Area.Size = Vector2.Distance(cast.Start, destination) + action.ContactReach * 2;
            }
            cast.Destination = destination;
            caster.BossCast = cast;
            caster.CurrentTarget = target;
            cast.Context = new SoulBossActionContext(this, caster, cast);
            caster.MoveTime = 0;
            caster.Action = data.SkillName;
            telegraphTurn[caster] = turn + 1;
            Shared.BossWarnings.AddRange(cast.Areas.FindAll(a => a.Elapsed >= 0));
            CombatEvents.Add(new SoulCombatEvent { Kind = SoulEventKind.Telegraph, Actor = caster, Target = target,
                Label = data.SkillName, Started = action.Skill, Amount = data.WindUp });
            action.OnStart(cast.Context);
            return true;
        }

        IEnumerable<SoulTelegraph> ReadableWarnings()
        {
            foreach (var area in Telegraphs) yield return area;
            if (Duel && Rival != null) foreach (var area in Rival.Telegraphs) yield return area; // the other team's
            foreach (var area in Shared.BossWarnings) yield return area;
            foreach (var party in FloorParties)
                foreach (var field in party.fields) if (field.Warning != null) yield return field.Warning;
        }

        Vector2 BossReach(SoulMonster caster, Vector2 from, Vector2 to, bool bodies)
        {
            Vector2 gap = to - from;
            float distance = gap.magnitude;
            if (distance < .001f) return from;
            Vector2 result = from, direction = gap / distance;
            for (float walked = 0; walked < distance;)
            {
                walked = Mathf.Min(distance, walked + .08f);
                Vector2 next = from + direction * walked;
                if (!Map.Clear(next, caster.Stats.Radius)) break;
                bool blocked = false;
                if (bodies)
                {
                    foreach (var unit in Shared.Heroes)
                        if (unit.Alive && Vector2.Distance(next, unit.Position) < caster.Stats.Radius + unit.Stats.Radius
                            && Vector2.Distance(next, unit.Position) < Vector2.Distance(result, unit.Position)) { blocked = true; break; }
                    if (!blocked) foreach (var unit in Monsters)
                        if (unit != caster && unit.Alive && Vector2.Distance(next, unit.Position) < caster.Stats.Radius + unit.Stats.Radius
                            && Vector2.Distance(next, unit.Position) < Vector2.Distance(result, unit.Position)) { blocked = true; break; }
                }
                if (blocked) break;
                result = next;
            }
            return result;
        }

        void FinishBossAction(SoulMonster caster, bool interrupted)
        {
            var cast = caster.BossCast;
            foreach (var area in cast.Areas) Shared.BossWarnings.Remove(area);
            if (cast.Landing != null) Shared.BossWarnings.Remove(cast.Landing);
            if (cast.Context != null) cast.Action.OnFinish(cast.Context, interrupted);
            caster.BossCast = null;
            telegraphRest[caster] = interrupted ? .6f : cast.Area.Rest;
            caster.Cooldown = interrupted ? .2f : 0;
            caster.MoveTime = 0;
            if (routes.TryGetValue(caster, out var route)) route.Valid = false;
            var visual = caster.Data.BossVisual;
            if (!interrupted && visual != null && visual.RepositionDistance > 0 && !FinisherWaits(caster))
                PlanBossReposition(caster, cast.Area.Target);
        }

        // A boss with a finishing blow for the downed does not step away while someone it could finish lies within reach.
        bool FinisherWaits(SoulMonster caster)
        {
            foreach (var pattern in caster.Rotation)
                if (pattern != null && pattern.Favor == SoulPatternFavor.Downed)
                    foreach (var hero in Shared.Heroes)
                        if (hero.Alive && hero.DownTime > 0 && Vector2.Distance(hero.Position, caster.Position) <= pattern.TriggerRange + hero.Stats.Radius) return true;
            return false;
        }

        void PlanBossReposition(SoulMonster caster, SoulCombatant target)
        {
                var visual = caster.Data.BossVisual;
                caster.BossMoveTurn++;
                Vector2 toward = target != null ? target.Position - caster.Position : caster.Facing;
                Vector2 radial = toward.sqrMagnitude > .01f ? -toward.normalized : -caster.Facing;
                float angle = (caster.BossMoveTurn % 2 == 0 ? 1 : -1) * 45 * Mathf.Deg2Rad;
                Vector2 arc = new Vector2(radial.x * Mathf.Cos(angle) - radial.y * Mathf.Sin(angle), radial.x * Mathf.Sin(angle) + radial.y * Mathf.Cos(angle));
                Vector2 goal = caster.Position + (toward + arc * 6).normalized * visual.RepositionDistance;
                caster.BossMoveGoal = BossReach(caster, caster.Position, goal, false);
                caster.BossMoveRemaining = Vector2.Distance(caster.Position, caster.BossMoveGoal) / visual.RepositionSpeed + .05f;
        }

        bool MoveBossBetweenActions(SoulMonster caster, float dt)
        {
            if (caster.BossMoveRemaining <= 0 || caster.Data.BossVisual == null) return false;
            caster.BossMoveRemaining = Mathf.Max(0, caster.BossMoveRemaining - dt);
            Vector2 next = Vector2.MoveTowards(caster.Position, caster.BossMoveGoal, caster.Data.BossVisual.RepositionSpeed * dt);
            Vector2 before = caster.Position;
            Vector2 reached = BossReach(caster, caster.Position, next, false);
            caster.Position = reached;
            PushBossWalk(caster, before);
            caster.Action = "측면 이동";
            if (Vector2.Distance(reached, next) > .02f || Vector2.Distance(reached, caster.BossMoveGoal) < .05f) caster.BossMoveRemaining = 0;
            return true;
        }

        void PushBossWalk(SoulMonster caster, Vector2 from)
        {
            var visual = caster.Data.BossVisual;
            if (visual == null || visual.WalkPushRadius <= 0 || caster.Invulnerable || caster.BossCast != null
                || (caster.Position - from).sqrMagnitude < .000001f) return;
            Vector2 travel = caster.Position - from;
            foreach (var hero in Shared.Heroes)
            {
                if (!hero.Alive) continue;
                float along = Mathf.Clamp01(Vector2.Dot(hero.Position - from, travel) / travel.sqrMagnitude);
                if (Vector2.Distance(hero.Position, from + travel * along) > visual.WalkPushRadius + hero.Stats.Radius) continue;
                var key = (caster, (SoulCombatant)hero);
                if (bossContactAt.TryGetValue(key, out float last) && caster.BossMotionTime - last < .7f) continue;
                bossContactAt[key] = caster.BossMotionTime;
                Push(caster, hero, visual.WalkPushDistance);
                Emit(SoulEventKind.Knockback, caster, hero, label: caster.Data.Name + " 보행 충격");
                if (SoulCombat.ApplyStatus(hero, SoulStatus.Stun, 1, visual.WalkStagger, 0, random, 1, caster, caster.Data.Name + " 보행 충격"))
                    CombatEvents.Add(new SoulCombatEvent { Kind = SoulEventKind.Status, Actor = caster, Target = hero, Status = SoulStatus.Stun });
            }
        }

        void TickBossActions(float step)
        {
            TickBossAftermath(step);
            // An impact can spawn minions; they join action ticking on the next simulation step.
            int count = Monsters.Count;
            for (int i = 0; i < count; i++)
            {
                var caster = Monsters[i];
                // 보스 템포: a boss's pattern runs on its own clock — wind-up, strikes, recovery, warnings, all at its tempo
                float dt = step * SoulCombat.Tempo(caster);
                caster.BossMotionTime += dt;
                var cast = caster.BossCast;
                if (cast == null) continue;
                if (!caster.Alive) { FinishBossAction(caster, true); continue; }
                // Held by a control: the pattern, its warnings and its fields-to-be wait where they are, and go on once it ends.
                if (caster.Disabled) continue;
                var action = cast.Action;
                float previous = cast.Elapsed;
                cast.Elapsed += dt;
                if (cast.Context != null) action.OnTick(cast.Context, dt);
                foreach (var area in cast.Areas)
                {
                    area.Elapsed += dt;
                    if (!area.Struck && area.Elapsed >= 0 && cast.Elapsed < cast.WindUp + action.ActiveTime && !Shared.BossWarnings.Contains(area)) Shared.BossWarnings.Add(area);
                }
                float begin = cast.WindUp, end = begin + action.ActiveTime;
                if (action.ApproachLead > 0 && action.PulseInterval > 0)
                {
                    int waves = Mathf.CeilToInt(action.ActiveTime / action.PulseInterval);
                    while (cast.CuedWaves < waves && cast.Elapsed >= begin + cast.CuedWaves * action.PulseInterval - action.ApproachLead)
                    {
                        foreach (var area in cast.Areas) Fx(caster, area.Target, action.Skill, SoulFxPhase.Approach, area.CircleCenter, area.Size,
                            bossAction: action, areaWidth: area.Width, bossPulse: cast.CuedWaves);
                        cast.CuedWaves++;
                    }
                }
                if (action.Airborne && !cast.Lifted && cast.InFlight)
                {
                    cast.Lifted = true;
                    CombatEvents.Add(new SoulCombatEvent { Kind = SoulEventKind.BossLift, Actor = caster, Label = "공중 · 무적", Amount = caster.Stats.Radius * 2.4f, BossAction = action });
                }
                if (cast.Elapsed >= begin && !cast.Started)
                {
                    cast.Started = true;
                    if (action.Move == SoulBossMove.Leap)
                        CombatEvents.Add(new SoulCombatEvent { Kind = SoulEventKind.BossLift, Actor = caster,
                            Amount = caster.Stats.Radius * 1.5f, BossAction = action });
                    CombatEvents.Add(new SoulCombatEvent { Kind = SoulEventKind.Skill, Actor = caster, Target = cast.Area.Target,
                        Started = action.Skill, Label = action.Skill.SkillName });
                }
                if (cast.Started && previous < end)
                {
                    // Bound each simulation slice: charge contact cannot skip a body at high speed.
                    float from = Mathf.Max(begin, previous), until = Mathf.Min(end, cast.Elapsed);
                    while (from < until - .00001f)
                    {
                        float next = Mathf.Min(until, from + .025f);
                        float progress = Mathf.Clamp01((next - begin) / action.ActiveTime);
                        if (action.Move != SoulBossMove.None && !cast.Blocked)
                        {
                            Vector2 wanted = Vector2.Lerp(cast.Start, cast.Destination, progress);
                            Vector2 reached = BossReach(caster, caster.Position, wanted, action.Move == SoulBossMove.Retreat);
                            cast.Blocked = Vector2.Distance(wanted, reached) > .02f;
                            caster.Position = reached;
                            if (action.Move == SoulBossMove.Retreat && cast.Area.Anchor != SoulAreaAnchor.Target) cast.Area.Origin = caster.Position;
                        }
                        if (!action.HitAtEnd)
                        {
                            float activeAge = next - begin;
                            while (cast.NextPulse < action.ActiveTime - .00001f && cast.NextPulse <= activeAge + .00001f)
                            {
                                BossPulse(caster, cast, Mathf.Clamp01(cast.NextPulse / action.ActiveTime));
                                if (action.PulseInterval <= 0) { cast.NextPulse = float.PositiveInfinity; break; }
                                cast.NextPulse = action.NextPulseAfter(cast);
                            }
                        }
                        from = next;
                    }
                    if (cast.Elapsed >= end)
                    {
                        if (action.HitAtEnd || action.Move == SoulBossMove.Charge) BossPulse(caster, cast, 1);
                        foreach (var area in cast.Areas) Shared.BossWarnings.Remove(area);
                        struckAt[caster] = beat;
                        if (action.Airborne)
                        {
                            Vector2 aim = cast.Area.Target != null ? cast.Area.Target.Position : cast.Start;
                            Vector2 landing = BossReach(caster, cast.Start, aim, false);
                            string landingName = caster.Data.Name + " 착지";
                            cast.Landing = new SoulTelegraph { Caster = caster, Data = cast.Area.Data, Name = landingName,
                                Shape = SoulAreaShape.Circle, Anchor = SoulAreaAnchor.Target, Origin = landing, Direction = cast.Facing,
                                Size = action.LandingRadius, WindUp = action.Recovery * action.LandingAt, Hostile = true,
                                Hit = new SoulHit { Raw = SkillRaw(caster, action.Skill) * action.LandingPower, School = action.LandingSchool,
                                    Kind = action.LandingKind, Melee = true, Knockback = action.LandingKnockback, Source = landingName } };
                            Shared.BossWarnings.Add(cast.Landing);
                        }
                    }
                }
                if (cast.Landing != null && !cast.Landed)
                {
                    cast.Landing.Elapsed = Mathf.Max(0, cast.Elapsed - end);
                    if (cast.Elapsed >= end + action.Recovery * action.LandingAt)
                    {
                        cast.Landed = true;
                        caster.Position = cast.Landing.Origin;
                        foreach (var victim in FoesOf(caster))
                            if (victim.Alive && cast.Landing.Contains(victim.Position, victim.Stats.Radius))
                            {
                                striking = cast.Landing;
                                ReportHit(caster, victim, LandBlow(caster, victim, cast.Landing.Hit));
                                striking = null;
                            }
                        Shared.BossWarnings.Remove(cast.Landing);
                        CombatEvents.Add(new SoulCombatEvent { Kind = SoulEventKind.BossLand, Actor = caster, Amount = cast.Landing.Size, BossAction = action });
                    }
                }
                if (cast.Elapsed >= end + action.Recovery) FinishBossAction(caster, false);
            }
        }

        void BossPulse(SoulMonster caster, SoulBossCast cast, float progress)
        {
            var action = cast.Action;
            var skill = action.Skill;
            var pulseTargets = new HashSet<SoulCombatant>();
            if (!action.ApplyPulse(cast.Context, progress))
            {
                foreach (var area in cast.Areas)
                {
                    Vector2 direction = area.Direction;
                    float width = area.Width;
                    Vector2 original = area.Origin;
                    float size = area.Size;
                    if (action.Move == SoulBossMove.Charge)
                    {
                        area.Origin = Vector2.Lerp(cast.Start, cast.Destination, progress) - direction * action.ContactReach;
                        area.Size = action.ContactReach * 2;
                    }
                    if (action.SweepAngle > 0)
                    {
                        float angle = Mathf.Lerp(-action.SweepAngle / 2, action.SweepAngle / 2, progress) * Mathf.Deg2Rad;
                        area.Direction = new Vector2(direction.x * Mathf.Cos(angle) - direction.y * Mathf.Sin(angle), direction.x * Mathf.Sin(angle) + direction.y * Mathf.Cos(angle));
                        area.Width = Mathf.Max(20, width - action.SweepAngle);
                    }
                    Vector2 centre = area.Shape == SoulAreaShape.Circle ? area.CircleCenter : area.Origin;
                    if (skill.Field == SoulFieldKind.Hazard)
                    {
                        Fx(caster, area.Target, skill, SoulFxPhase.Land, centre, area.Size, area.Direction, action, area.Width);
                        LeaveBossPatternField(cast.Context, centre);
                        continue;
                    }
                    if (cast.Pulses == 0 || action.PulseInterval >= .15f)
                        Fx(caster, area.Target, skill, SoulFxPhase.Land, centre, area.Size, area.Direction, action, area.Width);
                    foreach (var victim in FoesOf(caster))
                    {
                        if (!victim.Alive || !area.Contains(victim.Position, victim.Stats.Radius)
                            || action.HitEachTargetOnce && cast.HitTargets.Contains(victim) || !pulseTargets.Add(victim)) continue;
                        striking = area;
                        SkillHit(caster, victim, skill, SkillRaw(caster, skill), !skill.Line, centre);
                        striking = null;
                        cast.HitTargets.Add(victim);
                    }
                    area.Direction = direction; area.Width = width; area.Origin = original; area.Size = size;
                }
            }
            cast.Pulses++;
            if (action.RetargetZones && cast.NextPulse + action.PulseInterval < action.ActiveTime - .001f)
            {
                var targets = Shared.Heroes.FindAll(h => h.Alive);
                for (int i = 0; i < cast.Areas.Count; i++)
                {
                    var area = cast.Areas[i];
                    if (targets.Count > 0)
                    {
                        area.Origin = targets[(i + cast.Pulses) % targets.Count].Position;
                        if (area.Shape == SoulAreaShape.Box)
                            area.Origin = targets[cast.Pulses % targets.Count].Position
                                + Vector2.up * (((i + 1) / 2) * (i % 2 == 1 ? -1 : 1) * action.FlightLaneSpacing);
                        else
                        {
                            for (int tries = 0; tries < 40 && (!Map.Clear(area.Origin, .3f)
                                || cast.Areas.GetRange(0, i).Exists(a => Vector2.Distance(a.Origin, area.Origin) < area.Size * 1.45f)); tries++)
                            {
                                float angle = ((i + cast.Pulses) * 1.7f + tries * 2.4f);
                                float spread = area.Size * (1.6f + tries * .08f);
                                area.Origin = targets[cast.Pulses % targets.Count].Position + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * spread;
                            }
                            if (!Map.Clear(area.Origin, .3f)) area.Origin = targets[(i + cast.Pulses) % targets.Count].Position;
                        }
                    }
                    area.Elapsed = Mathf.Max(0, cast.Elapsed - cast.WindUp - progress * action.ActiveTime);
                    area.WindUp = action.PulseInterval;
                    area.Seen.Clear(); area.Missed.Clear(); area.Caught.Clear(); // a new volley, a new reaction
                    if (action.WarningLead > 0)
                    {
                        area.Elapsed -= action.PulseInterval - Mathf.Min(action.PulseInterval, action.WarningLead);
                        area.WindUp = Mathf.Min(action.PulseInterval, action.WarningLead);
                        if (area.Elapsed < 0) Shared.BossWarnings.Remove(area);
                    }
                }
            }
        }
    }
}
