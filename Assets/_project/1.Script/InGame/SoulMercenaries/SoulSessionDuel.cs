using System.Collections.Generic;
using UnityEngine;

namespace SoulMercenaries
{
    // 작전 (토너먼트): how a team goes about a match. Drawn for each match from its leader's nature and the team's make-up,
    // never the same for both teams, so no two matches open alike.
    // 정면 돌파: gathers on the leader and goes in together (the party's usual way) · 양익 포위: the tank and the backline
    // hold the middle while the others go round both sides and fall on the enemy's flanks and back · 진지 수비: stays at
    // its line and lets the enemy walk into its reach, then counters · 난전: no line at all, each one for itself, the
    // melee going for the backline · 집중 공략: all but the tank go for one foe (a healer first, then the frailest caster).
    public enum SoulDuelPlan { Charge, Pincer, Hold, Skirmish, Focus }

    public static class SoulDuelPlans
    {
        public static string Name(SoulDuelPlan plan)
        {
            switch (plan)
            {
                case SoulDuelPlan.Pincer: return "양익 포위";
                case SoulDuelPlan.Hold: return "진지 수비";
                case SoulDuelPlan.Skirmish: return "난전";
                case SoulDuelPlan.Focus: return "집중 공략";
                default: return "정면 돌파";
            }
        }

        // goes round on a wing in 양익 포위 (the tank, a healer and the casters keep the middle)
        public static bool Winger(SoulMercenary hero)
            => hero.Role != SoulRole.Tank && !SoulDungeonSession.Backliner(hero, true) && !SoulDungeonSession.CasterBehind(hero, true);

        static bool BackRow(SoulMercenary hero) => hero.Role == SoulRole.Ranged || hero.Role == SoulRole.Support;

        // The leader's nature leans the choice; the team's make-up decides what makes sense at all.
        public static SoulDuelPlan Draw(IList<SoulMercenary> team, IList<SoulMercenary> foes, System.Random dice, SoulDuelPlan? not = null)
        {
            var weights = new float[5];
            for (int i = 0; i < weights.Length; i++) weights[i] = 1;
            SoulMercenary leader = null;
            int wingers = 0, back = 0;
            foreach (var hero in team)
            {
                if (leader == null || hero.Role == SoulRole.Tank && leader.Role != SoulRole.Tank) leader = hero;
                if (Winger(hero)) wingers++;
                if (BackRow(hero)) back++;
            }
            bool healer = false;
            foreach (var foe in foes) healer |= foe.Role == SoulRole.Support;
            if (leader != null)
                switch (leader.Nature)
                {
                    case SoulNature.Reckless: case SoulNature.Fierce: weights[(int)SoulDuelPlan.Charge] += 3; weights[(int)SoulDuelPlan.Skirmish] += 2; break;
                    case SoulNature.Eager: weights[(int)SoulDuelPlan.Charge] += 2; weights[(int)SoulDuelPlan.Skirmish] += 2; break;
                    case SoulNature.Cautious: case SoulNature.Calm: weights[(int)SoulDuelPlan.Hold] += 3; weights[(int)SoulDuelPlan.Focus] += 1; break;
                    case SoulNature.Passive: case SoulNature.Coward: weights[(int)SoulDuelPlan.Hold] += 4; break;
                    case SoulNature.Leader: case SoulNature.Devoted: weights[(int)SoulDuelPlan.Charge] += 2; weights[(int)SoulDuelPlan.Pincer] += 2; break;
                    case SoulNature.Cold: weights[(int)SoulDuelPlan.Focus] += 3; weights[(int)SoulDuelPlan.Pincer] += 1; break;
                    case SoulNature.Loner: weights[(int)SoulDuelPlan.Skirmish] += 3; break;
                    case SoulNature.Cheerful: weights[(int)SoulDuelPlan.Pincer] += 2; weights[(int)SoulDuelPlan.Skirmish] += 1; break;
                }
            weights[(int)SoulDuelPlan.Pincer] += wingers;
            weights[(int)SoulDuelPlan.Skirmish] += wingers * .5f;
            weights[(int)SoulDuelPlan.Hold] += back * .8f;
            if (healer) weights[(int)SoulDuelPlan.Focus] += 2;
            if (wingers == 0 || wingers == team.Count) weights[(int)SoulDuelPlan.Pincer] = 0; // nobody to go round, or nobody to hold the middle
            if (not != null) weights[(int)not.Value] = 0;
            float sum = 0;
            foreach (float weight in weights) sum += weight;
            double roll = dice.NextDouble() * sum;
            for (int i = 0; i < weights.Length; i++)
            {
                roll -= weights[i];
                if (roll < 0 && weights[i] > 0) return (SoulDuelPlan)i;
            }
            return not == SoulDuelPlan.Charge ? SoulDuelPlan.Skirmish : SoulDuelPlan.Charge;
        }

        // The starting spot of team member i (cells off the team's line x, facing dir), by the plan: 정면 돌파 a wedge behind
        // the leader, 진지 수비 two rows back near its wall, 양익 포위 the wingers out at both sides, 난전 spread over the whole
        // width, 집중 공략 a tight knot.
        public static Vector2Int Slot(SoulDungeonSession side, int i, int x, int dir, int height, System.Random dice)
        {
            var team = side.Mercenaries;
            var hero = team[i];
            int mid = height / 2, rank = 0;
            bool front = !BackRow(hero);
            foreach (var other in team) { if (other == hero) break; if (!BackRow(other) == front) rank++; }
            Vector2Int offset;
            switch (side.DuelPlan)
            {
                case SoulDuelPlan.Hold:
                    offset = front ? new Vector2Int(-1, Spread(rank, 2)) : new Vector2Int(-3, Spread(rank, 2) + 1);
                    break;
                case SoulDuelPlan.Pincer:
                    if (side.Wing(hero) != 0)
                    {
                        int along = 0;
                        foreach (var other in team) { if (other == hero) break; if (side.Wing(other) == side.Wing(hero)) along++; }
                        offset = new Vector2Int(-along, (int)side.Wing(hero) * (6 + along));
                    }
                    else offset = front ? new Vector2Int(0, Spread(rank, 2)) : new Vector2Int(-2, Spread(rank, 2) + 1);
                    break;
                case SoulDuelPlan.Skirmish:
                    int n = team.Count;
                    offset = new Vector2Int(dice.Next(-1, 2) - (front ? 0 : 1), n <= 1 ? 0 : Mathf.RoundToInt(Mathf.Lerp(-7, 7, i / (float)(n - 1))));
                    break;
                case SoulDuelPlan.Focus:
                    offset = front ? new Vector2Int(0, Spread(rank, 1)) : new Vector2Int(-1, Spread(rank, 1) + (rank % 2 == 0 ? 1 : 0));
                    break;
                default: // the wedge: the leader in front, the others fanning out behind it
                    offset = front ? new Vector2Int(1 - (rank + 1) / 2, Spread(rank, 2)) : new Vector2Int(-2 - rank / 2, Spread(rank, 2) + 1);
                    break;
            }
            return new Vector2Int(Mathf.Clamp(x + offset.x * dir, 2, int.MaxValue), Mathf.Clamp(mid + offset.y, 2, height - 3));
        }

        // 0, -gap, +gap, -2gap, +2gap …
        static int Spread(int rank, int gap) => (rank % 2 == 0 ? 1 : -1) * ((rank + 1) / 2) * gap;
    }

    public sealed partial class SoulDungeonSession
    {
        public SoulDuelPlan DuelPlan;
        // 진지 수비 waits this long at most, the middle of a 양익 포위 this long for its wings; a wing that has not got round
        // by PincerTime goes in from where it is.
        public const float HoldTime = 16f, HoldBreak = 6f, CenterWait = 9f, PincerTime = 14f;
        float duelTime;
        bool duelEngaged; // the plan's opening is over: the waiting side fights like any other
        SoulMercenary duelFocus;
        readonly Dictionary<SoulMercenary, Vector2> duelPost = new Dictionary<SoulMercenary, Vector2>();
        readonly Dictionary<SoulMercenary, float> duelWing = new Dictionary<SoulMercenary, float>(); // 양익 포위: +1 one side, -1 the other
        readonly HashSet<SoulMercenary> duelLoose = new HashSet<SoulMercenary>(); // a wing that got round: it fights where it is
        readonly Dictionary<SoulMercenary, string> duelLabel = new Dictionary<SoulMercenary, string>();

        public float Wing(SoulMercenary hero) => duelWing.TryGetValue(hero, out float wing) ? wing : 0;

        // Before the teams are placed: who goes round on which side.
        void PlanDuel()
        {
            duelWing.Clear();
            if (DuelPlan != SoulDuelPlan.Pincer) return;
            float side = 1;
            foreach (var hero in Mercenaries)
                if (SoulDuelPlans.Winger(hero)) { duelWing[hero] = side; side = -side; }
        }

        // Whom a mercenary goes for in a duel: by the plan, else the nearest it sees, else whoever its team fights, else the
        // nearest anywhere (behind a pillar it walks round to it).
        SoulCombatant DuelTarget(SoulMercenary hero)
        {
            var near = Nearest(hero, float.MaxValue);
            SoulCombatant pick = null;
            if (DuelPlan == SoulDuelPlan.Focus && hero.Role != SoulRole.Tank) pick = FocusTarget();
            else if (hero.Role == SoulRole.Melee && (DuelPlan == SoulDuelPlan.Skirmish || duelLoose.Contains(hero))) pick = Hunted(hero);
            // the back row shoots at the marked one from where it can, and does not walk into the enemy to reach it
            if (pick != null && hero.Role != SoulRole.Melee && Vector2.Distance(pick.Position, hero.Position) > AttackReach(hero) + 1.5f) pick = null;
            // one in its face that is after it is dealt with first while the one it wants is still far off
            if (pick != null && near != null && near != pick && near.CurrentTarget == hero
                && Vector2.Distance(near.Position, hero.Position) < 1.6f && Vector2.Distance(pick.Position, hero.Position) > 5f) pick = near;
            return pick ?? near ?? AssistTarget(hero) ?? Anywhere(hero);
        }

        SoulCombatant Anywhere(SoulMercenary hero)
        {
            SoulCombatant best = null;
            float distance = float.MaxValue;
            foreach (var foe in opponents)
            {
                if (!foe.Alive || foe.Invulnerable) continue;
                float d = Vector2.Distance(hero.Position, foe.Position);
                if (d < distance) { distance = d; best = foe; }
            }
            return best;
        }

        // 집중 공략: one foe for the whole team until it falls — a healer first, then whoever on the back row has the
        // least HP, then the frailest of the rest.
        SoulCombatant FocusTarget()
        {
            if (duelFocus != null && duelFocus.Alive && !duelFocus.Invulnerable) return duelFocus;
            duelFocus = null;
            float best = float.MaxValue;
            if (Rival == null) return null;
            foreach (var foe in Rival.Mercenaries)
            {
                if (!foe.Alive || foe.Invulnerable) continue;
                float score = (foe.Role == SoulRole.Support ? 0 : foe.Role == SoulRole.Ranged ? 1 : 2) * 100000 + foe.Stats.Total(StatType.MaxHp);
                if (score < best) { best = score; duelFocus = foe; }
            }
            if (duelFocus != null) Log("집중 공략: " + duelFocus.Name);
            return duelFocus;
        }

        // The enemy's back row nearest this one (난전 melee, and a wing that got round).
        SoulCombatant Hunted(SoulMercenary hero)
        {
            if (Rival == null) return null;
            SoulCombatant best = null;
            float distance = float.MaxValue;
            foreach (var foe in Rival.Mercenaries)
            {
                if (!foe.Alive || foe.Invulnerable || foe.Role != SoulRole.Ranged && foe.Role != SoulRole.Support) continue;
                float d = Vector2.Distance(hero.Position, foe.Position);
                if (d < distance) { distance = d; best = foe; }
            }
            return best;
        }

        bool FoeWithin(Vector2 point, float reach)
        {
            if (Rival == null) return false;
            foreach (var foe in Rival.Mercenaries) if (foe.Alive && Vector2.Distance(foe.Position, point) <= reach) return true;
            return false;
        }

        // The waiting is over once the enemy is close, once it has really hurt the team (a scratch from an aura at the
        // start does not count), or once it took too long.
        float duelHpStart = -1;
        bool DuelOpeningOver(float wait)
        {
            if (duelEngaged) return true;
            bool close = false;
            float hp = 0;
            foreach (var hero in Mercenaries) { close |= hero.Alive && FoeWithin(hero.Position, HoldBreak); hp += Mathf.Max(0, hero.Hp); }
            if (duelHpStart < 0) duelHpStart = hp;
            if (close || duelTime > wait || hp < duelHpStart * .97f)
            {
                duelEngaged = true;
                Log("작전: 교전 시작");
            }
            return duelEngaged;
        }

        // A mercenary's move in a duel, in place of the party's leash. True: the leash applies (follow the leader, as the
        // party does on a floor); false: the plan has it in hand (marching to its spot, or free to go where it fights).
        bool DuelStep(SoulMercenary hero, ref SoulCombatant target, ref bool marching)
        {
            duelLabel.Remove(hero);
            if (!duelPost.ContainsKey(hero)) duelPost[hero] = hero.Position; // where it was placed (SoulTournament.Line)
            switch (DuelPlan)
            {
                case SoulDuelPlan.Skirmish:
                case SoulDuelPlan.Focus:
                    return false;
                case SoulDuelPlan.Hold:
                    if (DuelOpeningOver(HoldTime)) return true;
                    StandFast(hero, ref target, ref marching, "진지 수비");
                    return false;
                case SoulDuelPlan.Pincer:
                    float wing = Wing(hero);
                    if (wing == 0)
                    {
                        bool round = true;
                        foreach (var winger in duelWing.Keys) round &= !winger.Alive || duelLoose.Contains(winger);
                        if (round) duelEngaged = true;
                        if (DuelOpeningOver(CenterWait)) return true;
                        StandFast(hero, ref target, ref marching, "진형 유지");
                        return false;
                    }
                    if (duelLoose.Contains(hero)) return false;
                    var way = WingPoint(hero, wing);
                    if (Vector2.Distance(hero.Position, way) < 1.5f || duelTime > PincerTime || FoeWithin(hero.Position, 2.5f))
                    {
                        duelLoose.Add(hero);
                        return false;
                    }
                    destinations[hero] = Claim(hero, way);
                    marching = true;
                    duelLabel[hero] = "우회";
                    if (target != null && Vector2.Distance(hero.Position, target.Position) > AttackReach(hero) + .5f) target = null;
                    return false;
            }
            return true;
        }

        // Holds its spot: strikes what comes into its reach, goes after nothing.
        void StandFast(SoulMercenary hero, ref SoulCombatant target, ref bool marching, string label)
        {
            destinations[hero] = duelPost[hero];
            marching = true;
            duelLabel[hero] = label;
            if (target != null && Vector2.Distance(hero.Position, target.Position) > AttackReach(hero) + .5f) target = null;
        }

        // Where a wing goes round to: level with the enemy, out at its side of the arena.
        Vector2 WingPoint(SoulMercenary hero, float wing)
        {
            Vector2 foes = Vector2.zero, ours = Vector2.zero;
            int count = 0, mine = 0;
            if (Rival != null) foreach (var foe in Rival.Mercenaries) if (foe.Alive) { foes += foe.Position; count++; }
            foreach (var ally in Mercenaries) if (ally.Alive) { ours += ally.Position; mine++; }
            if (count == 0 || mine == 0) return hero.Position;
            foes /= count; ours /= mine;
            float dir = foes.x >= ours.x ? 1 : -1;
            var point = new Vector2(foes.x - dir * .5f, wing > 0 ? Map.Height - 2.5f : 2.5f);
            if (!Map.Clear(point, hero.Stats.Radius) && !Map.ClosestReachable(point, hero.Position, hero.Stats.Radius, out point)) point = hero.Position;
            return point;
        }

        string MarchLabel(SoulMercenary hero) => Duel && duelLabel.TryGetValue(hero, out string label) ? label : "이동";
    }
}
