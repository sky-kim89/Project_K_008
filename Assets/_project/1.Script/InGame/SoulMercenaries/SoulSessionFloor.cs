using System.Collections.Generic;
using UnityEngine;

namespace SoulMercenaries
{
    // One day's dungeon: every party that goes down that day walks the same floors (midnight starts a new one).
    public sealed class SoulDungeonDay
    {
        readonly Dictionary<int, SoulDungeonSession.SharedFloor> floors = new Dictionary<int, SoulDungeonSession.SharedFloor>();

        public SoulDungeonSession.SharedFloor FloorAt(int floor)
        {
            if (!floors.TryGetValue(floor, out var shared)) floors[floor] = shared = new SoulDungeonSession.SharedFloor();
            return shared;
        }

        // The company's first floor (SoulFirstMap) once nobody is on it any more: dropped, so the next party down
        // that day gets a floor 1 of its own, generated as always.
        public void ForgetFirstMap()
        {
            if (floors.TryGetValue(1, out var shared) && shared.Layout != null && SoulFirstMap.Is(shared.Layout)
                && !shared.Parties.Exists(party => party.Active)) floors.Remove(1);
        }
    }

    // A floor is one place shared by the parties on it: the map, the monsters, chests, traps and objects. Each
    // party keeps its own session (its heroes, loot, supplies, what it has seen). The first party still inside
    // moves the monsters (once a tick), and they go for whoever of any party is nearest — so parties can fight
    // the same monster. Whoever lands the last hit takes the kill: its party gets the loot and the experience.
    public sealed partial class SoulDungeonSession
    {
        public SoulDungeonDay Day { get; }
        public SharedFloor Shared { get; }
        public bool Active => !Finished && !Defeated && !Recalled;
        public IReadOnlyList<SoulDungeonSession> FloorParties => Shared.Parties;
        bool Hosting => Shared.Host == this;

        public sealed class SharedFloor
        {
            public readonly List<SoulTelegraph> BossWarnings = new List<SoulTelegraph>();
            internal SoulLayout Layout;
            internal SoulMap Map;
            internal List<SoulMonster> Monsters;
            readonly Dictionary<Vector2Int, HashSet<SoulMonster>> monsterCells = new Dictionary<Vector2Int, HashSet<SoulMonster>>();
            int indexedMonsters;

            static Vector2Int SearchCell(Vector2 p) => new Vector2Int(Mathf.FloorToInt(p.x / ActiveRadius), Mathf.FloorToInt(p.y / ActiveRadius));

            internal void MoveMonster(SoulMonster monster)
            {
                var cell = SearchCell(monster.Position);
                if (cell == monster.SearchCell) return;
                monsterCells[monster.SearchCell].Remove(monster);
                monster.SearchCell = cell;
                CellMonsters(cell).Add(monster);
            }

            HashSet<SoulMonster> CellMonsters(Vector2Int cell)
            {
                if (!monsterCells.TryGetValue(cell, out var bucket)) monsterCells[cell] = bucket = new HashSet<SoulMonster>();
                return bucket;
            }

            internal void GatherMonsters(List<SoulMercenary> heroes, HashSet<SoulMonster> matches, List<SoulMonster> result)
            {
                // Monsters is append-only: register new spawns before the next query.
                for (; indexedMonsters < Monsters.Count; indexedMonsters++)
                {
                    var monster = Monsters[indexedMonsters];
                    monster.SearchOrder = indexedMonsters;
                    monster.SearchCell = SearchCell(monster.Position);
                    CellMonsters(monster.SearchCell).Add(monster);
                    monster.SearchFloor = this;
                }
                matches.Clear();
                foreach (var hero in heroes)
                {
                    if (!hero.Alive) continue;
                    var center = SearchCell(hero.Position);
                    for (int y = -1; y <= 1; y++)
                        for (int x = -1; x <= 1; x++)
                            if (monsterCells.TryGetValue(new Vector2Int(center.x + x, center.y + y), out var bucket))
                                foreach (var monster in bucket)
                                    if (monster.Alive && (hero.Position - monster.Position).sqrMagnitude < ActiveRadius * ActiveRadius && matches.Add(monster))
                                        result.Add(monster);
                }
                result.Sort(MonsterOrder);
            }

            static readonly System.Comparison<SoulMonster> MonsterOrder = (a, b) => a.SearchOrder.CompareTo(b.SearchOrder);
            internal List<SoulChest> Chests;
            internal List<SoulTrap> Traps;
            internal List<SoulHiddenStage> HiddenStages;
            internal List<SoulInteractable> Interactables;
            internal Dictionary<SoulCombatant, RouteState> Routes;
            internal HashSet<string> Rewarded;
            internal Dictionary<SoulCombatant, SoulMercenary> Killers;
            internal Dictionary<SoulCombatant, (SoulCombatant attacker, float at)> Provoked;
            internal Dictionary<SoulCombatant, int> TelegraphTurn;
            internal Dictionary<SoulCombatant, float> TelegraphRest;
            public float Clock;
            public readonly List<SoulDungeonSession> Parties = new List<SoulDungeonSession>();
            // Everyone on the floor still in the dungeon (the host refreshes it every tick).
            public readonly List<SoulMercenary> Heroes = new List<SoulMercenary>();

            public SoulDungeonSession Host
            {
                get
                {
                    foreach (var party in Parties) if (party.Active) return party;
                    return null;
                }
            }

            public bool Holds(SoulMercenary hero)
            {
                foreach (var party in Parties) if (party.Active && party.Mercenaries.Contains(hero)) return true;
                return false;
            }

            internal void RefreshHeroes()
            {
                Heroes.Clear();
                foreach (var party in Parties) if (party.Active) Heroes.AddRange(party.Mercenaries);
            }

            // The first party builds the floor; the others use what it built.
            internal void Adopt(SoulDungeonSession first)
            {
                Layout = first.Layout; Map = first.Map; Monsters = first.Monsters; Chests = first.Chests; Traps = first.Traps;
                HiddenStages = first.HiddenStages; Interactables = first.Interactables; Routes = first.routes; Rewarded = first.rewarded;
                Killers = first.killers; Provoked = first.provoked; TelegraphTurn = first.telegraphTurn; TelegraphRest = first.telegraphRest;
            }
        }

        // A dead monster is this party's to reward: its hero landed the last hit — or nobody on the floor did.
        bool OwnsKill(SoulMonster monster)
            => !killers.TryGetValue(monster, out var killer) || Mercenaries.Contains(killer) || !Shared.Holds(killer) && Hosting;
    }
}
