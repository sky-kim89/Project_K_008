using System.Collections.Generic;
using UnityEngine;

namespace SoulMercenaries
{
    [CreateAssetMenu(menuName = "Soul Mercenaries/Boss Airdrop Action")]
    public sealed class SoulBossDropActionData : SoulBossActionData
    {
        public SoulMonsterData Minion;
        [Min(1)] public int Count = 12, MaxAlive = 24;
        [Min(.1f)] public float ScatterRadius = 7, FallTime = .55f;
        [Min(0)] public float Stagger = .045f;
        public override void OnStart(SoulBossActionContext context) => context.Session.BeginBossDeployment(context, this);
        public override bool ApplyPulse(SoulBossActionContext context, float progress) => true;
    }

    public sealed class SoulBossDrop
    {
        public SoulBossActionContext Context;
        public SoulMonsterData Minion;
        public SoulTelegraph Warning;
        public float ImpactAt, FallTime;
        public bool Started, Landed, Canceled;
        public float Remaining => ImpactAt - Context.Cast.Elapsed;
    }

    public sealed partial class SoulDungeonSession
    {
        readonly List<SoulBossDrop> bossDrops = new List<SoulBossDrop>();
        public IReadOnlyList<SoulBossDrop> BossDrops => bossDrops;

        internal void BeginBossDeployment(SoulBossActionContext context, SoulBossDropActionData action)
        {
            var cast = context.Cast; var owner = context.Caster;
            foreach (var area in cast.Areas) Shared.BossWarnings.Remove(area);
            cast.Areas.Clear();
            if (action.Minion == null) return;
            int alive = Monsters.FindAll(m => m.Alive && m.Summoner == owner).Count;
            int pending = bossDrops.FindAll(d => d.Context.Caster == owner && !d.Landed && !d.Canceled).Count;
            int count = Mathf.Min(action.Count, Mathf.Max(0, action.MaxAlive - alive - pending));
            if (owner.Group == 0)
            {
                int group = 0; foreach (var m in Monsters) group = Mathf.Max(group, m.Group);
                owner.Group = group + 1;
            }
            Vector2 centre = cast.Area.Target != null ? cast.Area.Target.Position : owner.Position;
            var spots = new List<Vector2>();
            for (int i = 0; i < count; i++)
            {
                bool found = false; Vector2 spot = centre;
                for (int attempt = 0; attempt < 100; attempt++)
                {
                    float radians = (float)random.NextDouble() * Mathf.PI * 2;
                    float radius = Mathf.Sqrt((float)random.NextDouble()) * action.ScatterRadius;
                    spot = centre + new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)) * radius;
                    if (!Map.Clear(spot, action.Minion.BossVisual.CollisionRadius + .1f)
                        || !Map.Straight(centre, spot, action.Minion.BossVisual.CollisionRadius)) continue;
                    float separation = Mathf.Max(action.Minion.BossVisual.CollisionRadius * 2 + .3f, cast.Area.Size * 2 + .2f);
                    if (spots.Exists(p => Vector2.Distance(p, spot) < separation)) continue;
                    found = true; break;
                }
                if (!found) continue;
                spots.Add(spot);
                float impactAt = cast.WindUp + i * action.Stagger;
                var warning = new SoulTelegraph { Caster = owner, Target = cast.Area.Target, Data = cast.Area.Data,
                    Name = cast.Area.Name, Shape = SoulAreaShape.Circle, Anchor = SoulAreaAnchor.Target,
                    Origin = spot, Size = cast.Area.Size, Width = 1, WindUp = impactAt, Hostile = true, Hit = cast.Area.Hit };
                cast.Areas.Add(warning); Shared.BossWarnings.Add(warning);
                bossDrops.Add(new SoulBossDrop { Context = context, Minion = action.Minion, Warning = warning,
                    ImpactAt = impactAt, FallTime = action.FallTime });
            }
            CombatEvents.Add(new SoulCombatEvent { Kind = SoulEventKind.SkillFx, Actor = owner, Skill = action.Skill,
                BossAction = action, Phase = SoulFxPhase.Link, Amount = count, Point = owner.Position });
        }

        // Spawn only after TickBossActions finishes enumerating Monsters.
        void TickBossDrops()
        {
            foreach (var monster in Monsters)
                if (monster.Alive && monster.Summoner != null && !monster.Summoner.Alive) monster.Hp = 0;
            foreach (var drop in bossDrops)
            {
                if (drop.Landed || drop.Canceled) continue;
                var context = drop.Context; var owner = context.Caster;
                if (!owner.Alive || owner.BossCast != context.Cast)
                { drop.Canceled = true; Shared.BossWarnings.Remove(drop.Warning); continue; }
                drop.Warning.Elapsed = context.Cast.Elapsed;
                if (!drop.Started && drop.Remaining <= drop.FallTime)
                {
                    drop.Started = true;
                    CombatEvents.Add(new SoulCombatEvent { Kind = SoulEventKind.BossDrop, Actor = owner, Drop = drop });
                }
                if (drop.Remaining > .00001f) continue;
                drop.Landed = true;
                foreach (var hero in Shared.Heroes)
                    if (hero.Alive && drop.Warning.Contains(hero.Position, hero.Stats.Radius)) context.Hit(hero, area: drop.Warning);
                var minion = new SoulMonster(drop.Minion, drop.Warning.Origin, rules, drop.Minion.Id + ":drop:" + Monsters.Count,
                    MonsterPower(Floor)) { Group = owner.Group, Summoned = true, Summoner = owner, Facing = owner.Facing,
                    CurrentTarget = context.Cast.Area.Target };
                Monsters.Add(minion); routes[minion] = new RouteState();
                Shared.BossWarnings.Remove(drop.Warning); drop.Warning.Struck = true;
                context.Cast.Areas.Remove(drop.Warning);
                CombatEvents.Add(new SoulCombatEvent { Kind = SoulEventKind.SkillFx, Actor = owner, Target = minion,
                    BossAction = context.Action, Skill = context.Action.Skill, Phase = SoulFxPhase.Land,
                    Point = drop.Warning.Origin, Amount = drop.Warning.Size });
            }
            bossDrops.RemoveAll(d => d.Landed || d.Canceled);
            if (swarm.Count > 0)
                foreach (var gone in new List<SoulMonster>(swarm.Keys)) if (!gone.Alive) swarm.Remove(gone);
        }

        // 성환 파편기: an airdropped drone does not march straight at the party. It flits about its boss from one spot to
        // the next; now and then it darts at a mercenary near the boss, strikes for a moment, and flits off again.
        sealed class SwarmFlight { public bool Diving, HasSpot; public float Timer, Dive; public Vector2 Spot; }
        readonly Dictionary<SoulMonster, SwarmFlight> swarm = new Dictionary<SoulMonster, SwarmFlight>();
        float FlitTime(float min, float max) => min + (float)random.NextDouble() * (max - min);

        // true: the drone flitted this tick; false: it fights `target` as usual (diving in)
        bool Flit(SoulMonster drone, SoulCombatant target, float dt)
        {
            float range = drone.Hover;
            var boss = drone.Summoner;
            if (range <= 0 || boss == null || !boss.Alive) { swarm.Remove(drone); return false; }
            if (!swarm.TryGetValue(drone, out var flight)) swarm[drone] = flight = new SwarmFlight { Timer = FlitTime(.3f, 1.2f) };
            if (flight.Diving)
            {
                // the strike time runs only once it is at the mercenary; a dive that never gets there gives up
                flight.Dive -= dt;
                if (target != null && Vector2.Distance(drone.Position, target.Position) <= AttackReach(drone) + target.Stats.Radius + .4f) flight.Timer -= dt;
                if (target != null && target.Alive && flight.Timer > 0 && flight.Dive > 0) return false;
                flight.Diving = false; flight.HasSpot = false; flight.Timer = FlitTime(1.2f, 3f);
            }
            if (drone.Cooldown > 0 && drone.MoveTime <= 0) return true; // finishing a blow before it flies off
            flight.Timer -= dt;
            if (flight.Timer <= 0)
            {
                if (target != null && target.Alive && Vector2.Distance(target.Position, boss.Position) <= range + 4)
                {
                    flight.Diving = true; flight.Timer = FlitTime(1.2f, 2.6f); flight.Dive = 5;
                    return false;
                }
                flight.Timer = FlitTime(.4f, 1f); // nobody near the boss: flit on, look again soon
            }
            if (!flight.HasSpot || Vector2.Distance(drone.Position, flight.Spot) < .3f || Vector2.Distance(flight.Spot, boss.Position) > range + 1.5f)
            { flight.Spot = FlitSpot(drone, boss, range); flight.HasSpot = true; }
            drone.CurrentTarget = null;
            Navigate(drone, flight.Spot, dt, 1f, "배회", true);
            return true;
        }

        // a spot around the boss, clear of walls and of its body, a real hop away from where the drone is
        Vector2 FlitSpot(SoulMonster drone, SoulMonster boss, float range)
        {
            float inner = boss.Stats.Radius + drone.Stats.Radius + .6f;
            for (int attempt = 0; attempt < 12; attempt++)
            {
                float radians = (float)random.NextDouble() * Mathf.PI * 2;
                float radius = Mathf.Lerp(inner, Mathf.Max(inner + .5f, range), Mathf.Sqrt((float)random.NextDouble()));
                var spot = boss.Position + new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)) * radius;
                if (Vector2.Distance(spot, drone.Position) >= 1.2f && Map.Clear(spot, drone.Stats.Radius + .05f)) return spot;
            }
            return drone.Position;
        }
    }
}
