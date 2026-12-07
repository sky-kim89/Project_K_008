using System.Collections.Generic;
using UnityEngine;

namespace SoulMercenaries
{
    // 사령술사의 해골: monsters raised on the mercenaries' side (SoulActiveSkillData.Minions). Each one keeps to its
    // master the way a follower keeps to its leader — near it while nothing is about, onto whatever foe is close (its
    // master's first) — fights with its own monster patterns through the same Act as everyone, and crumbles when its
    // time runs out or its master falls. Foes fight a skeleton that stands closer than their pick (MinionInTheWay).
    public sealed partial class SoulDungeonSession
    {
        public const int MinionCap = 4;              // standing at once, a master
        public const float MinionSight = 5.5f,      // how far it notices a foe on its own
                           MinionLeash = 7f,        // further from its master than this it breaks off and comes back
                           MinionFollow = 1.8f;     // nothing to fight: it walks back once this far from its master

        public readonly List<SoulMonster> Minions = new List<SoulMonster>();
        int minionSerial;

        static bool HeroSide(SoulCombatant unit) => unit is SoulMercenary || unit is SoulMonster raised && raised.Allied;

        public int MinionsOf(SoulCombatant master) => Minions.FindAll(m => m.Alive && m.Master == master).Count;

        // Cast again only once its own have crumbled.
        bool MinionWanted(SoulCombatant master, SoulActiveSkillData skill)
            => !Minions.Exists(m => m.Alive && m.Master == master && m.RaisedBy == skill);

        void RaiseMinions(SoulCombatant master, SoulActiveSkillData skill)
        {
            foreach (var old in Minions) if (old.Alive && old.Master == master && old.RaisedBy == skill) Crumble(old);
            float power = SoulSkillUsePolicy.Power(master, skill);
            float life = Mathf.Max(3, SoulSkillUsePolicy.Duration(master, skill)) * (1 + Mathf.Max(0, master.Stats.Total(StatType.SummonMastery))); // 뼈의 군주
            for (int i = 0; i < skill.Minions.Length; i++)
            {
                var data = skill.Minions[i];
                if (data == null) continue;
                var spot = MinionSpot(master, MinionsOf(master), data);
                var raised = new SoulMonster(data, spot, rules, $"minion{++minionSerial}", power)
                {
                    Master = master, RaisedBy = skill, Lifetime = life, Summoned = true, Facing = master.Facing, Action = "소환"
                };
                Minions.Add(raised);
                routes[raised] = new RouteState();
                CombatEvents.Add(new SoulCombatEvent { Kind = SoulEventKind.Shockwave, Actor = raised, Amount = .8f });
            }
            // more than the cap: the oldest crumble first
            var mine = Minions.FindAll(m => m.Alive && m.Master == master);
            for (int i = 0; i < mine.Count - MinionCap; i++) Crumble(mine[i]);
        }

        // Around its master, on open ground (beside it, then behind it), else right on it.
        Vector2 MinionSpot(SoulCombatant master, int seat, SoulMonsterData data)
        {
            Vector2 back = master.Facing.sqrMagnitude > 1e-4f ? -master.Facing.normalized : Vector2.left;
            Vector2 side = new Vector2(-back.y, back.x);
            float radius = .35f * Mathf.Max(.5f, data.Height);
            Vector2[] around = { side * .9f, -side * .9f, back * .9f + side * .6f, back * .9f - side * .6f, back * 1.4f };
            for (int i = 0; i < around.Length; i++)
            {
                var spot = master.Position + around[(seat + i) % around.Length];
                if (Map.Clear(spot, radius) && Map.Sight(master.Position, spot)) return spot;
            }
            return master.Position;
        }

        void Crumble(SoulMonster raised)
        {
            if (!raised.Alive) return;
            raised.Hp = 0;
            raised.Action = "부서짐";
        }

        void TickMinions(float dt)
        {
            for (int i = Minions.Count - 1; i >= 0; i--)
            {
                var raised = Minions[i];
                // Gone (killed, crumbled, time up, master down): the Death event is what makes the view lay the body down
                // and fade it — without it a dead skeleton stayed standing on screen (Reward only reports Monsters).
                var master = raised.Master;
                if (raised.Alive) raised.Lifetime -= dt;
                if (!raised.Alive || raised.Lifetime <= 0 || master == null || !master.Alive)
                {
                    Crumble(raised);
                    Minions.RemoveAt(i); routes.Remove(raised);
                    Emit(SoulEventKind.Death, null, raised);
                    continue;
                }
                SoulCombat.TickResources(raised, dt);
                float fromMaster = Vector2.Distance(raised.Position, master.Position);
                SoulCombatant target = null;
                if (fromMaster <= MinionLeash)
                {
                    // its master's foe first, if it is close enough to matter; else whatever is near
                    var wanted = master.CurrentTarget;
                    if (wanted != null && wanted.Alive && !HeroSide(wanted) && Vector2.Distance(raised.Position, wanted.Position) <= MinionSight + 2f) target = wanted;
                    else target = Nearest(raised, MinionSight);
                }
                if (target != null) { Act(raised, target, dt); continue; }
                raised.CurrentTarget = null;
                if (raised.Disabled) continue;
                if (fromMaster > MinionFollow) Navigate(raised, MinionSpot(master, Minions.IndexOf(raised), raised.Data), dt, 1f, "따라가기");
                else raised.Action = "대기";
            }
        }

        // A monster goes for a skeleton that stands clearly closer than whom it meant to fight.
        SoulCombatant MinionInTheWay(SoulMonster monster, SoulCombatant prey)
        {
            if (Minions.Count == 0 || monster.Allied) return prey;
            float limit = Perception(monster), mine = prey != null ? Vector2.Distance(monster.Position, prey.Position) * .75f : float.MaxValue;
            SoulCombatant best = prey;
            foreach (var raised in Minions)
            {
                if (!raised.Alive) continue;
                float d = Vector2.Distance(monster.Position, raised.Position);
                if (d < limit && d < mine && Map.Sight(monster.Position, raised.Position)) { mine = d; best = raised; }
            }
            return best;
        }
    }
}
