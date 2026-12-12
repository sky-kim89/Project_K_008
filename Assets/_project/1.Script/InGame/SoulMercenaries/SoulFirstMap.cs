using UnityEngine;

namespace SoulMercenaries
{
    // The company's very first floor, drawn by hand (the dungeon tour, SoulDungeonTour, walks it step by step):
    //
    //   start room ── corridor ── a room with two lone monsters ── corridor ── a hall with one pack ── the way down
    //
    // One straight way, so the tour knows where everything is: the player taps the party along the first corridor,
    // the two lone monsters show that fights run by themselves, the auto explore then walks into the pack, and in that
    // harder fight the tour hands over a scroll. Only the first trip of a company that has not seen the dungeon tour
    // gets it (Wanted); every other floor, and every later company, is generated as before.
    public static class SoulFirstMap
    {
        public const int Width = 80, Height = 34;
        public static readonly RectInt StartRoom = new RectInt(4, 12, 11, 9), FirstRoom = new RectInt(28, 11, 11, 11), PackHall = new RectInt(50, 7, 18, 20);
        public static readonly Vector2Int Exit = new Vector2Int(Width - 2, 17);
        // where the tour asks the player to tap: along the first corridor's row, a few tiles ahead of the party (inside
        // what it sees), never past WalkEnd (the first room's monsters are for the player to walk into alone)
        public const int WalkRow = 16, WalkTaps = 2, WalkAhead = 4, WalkEnd = 24;
        public const int PackGroup = 1;
        // the pack: a melee line of five two tiles inside the hall's west door, three behind it (8 — under what the
        // auto explore shies away from for three mercenaries, HuntGroupPerHero × 3; enough that the fight leans on them)
        static readonly Vector2Int[] PackCells =
        {
            new Vector2Int(53, 16), new Vector2Int(53, 15), new Vector2Int(53, 17), new Vector2Int(53, 14), new Vector2Int(53, 18),
            new Vector2Int(55, 15), new Vector2Int(55, 16), new Vector2Int(55, 17),
        };

        // The first trip of a company playing the tutorial (said yes on 새 게임; a no marks every tour seen, so random floors).
        public static bool Wanted(SoulCampaign campaign)
        {
            // only the company being played (studies, tests and the auto-play bot never get the tutorial floor)
            if (campaign == null || campaign != SoulCampaign.Current || campaign.Reports.Count > 0 || campaign.Away.Count > 0) return false;
            var tutorial = UserDataManager.Instance?.Get<TutorialData>();
            return tutorial != null && !tutorial.IsCompleted(TutorialId.SoulDungeonTour);
        }

        // Is this floor the hand-drawn one?
        public static bool Is(SoulLayout layout) => layout != null && layout.Halls.Count == 1 && layout.Halls[0].Equals(PackHall)
                                                    && layout.Rooms.Count == 2 && layout.Rooms[0].Equals(StartRoom);

        public static SoulLayout Build(SoulDungeonData data)
        {
            var grid = new bool[Width, Height];
            void Carve(RectInt r) { for (int y = r.yMin; y < r.yMax; y++) for (int x = r.xMin; x < r.xMax; x++) grid[x, y] = true; }
            // a corridor two tiles wide along row y
            void Hall(int x0, int x1, int y) { for (int x = x0; x <= x1; x++) for (int dy = 0; dy < 2; dy++) grid[x, y + dy] = true; }
            Carve(StartRoom);
            Carve(FirstRoom);
            Carve(PackHall);
            Hall(StartRoom.xMax - 1, FirstRoom.xMin, 16);
            Hall(FirstRoom.xMax - 1, PackHall.xMin, 16);
            Hall(PackHall.xMax - 1, Exit.x, Exit.y);
            // a few pillars in the hall's far half (the near half stays open for the fight)
            foreach (var p in new[] { new Vector2Int(60, 10), new Vector2Int(60, 22), new Vector2Int(64, 13), new Vector2Int(64, 19) })
                for (int dy = 0; dy < 2; dy++) for (int dx = 0; dx < 2; dx++) grid[p.x + dx, p.y + dy] = false;

            var layout = new SoulLayout { Start = SoulDungeonGenerator.Center(StartRoom), Exits = new[] { Exit } };
            var rows = new System.Text.StringBuilder();
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++) rows.Append(grid[x, y] ? '.' : '#');
                if (y < Height - 1) rows.Append('\n');
            }
            layout.Rows = rows.ToString();
            layout.Rooms.Add(StartRoom);
            layout.Rooms.Add(FirstRoom);
            layout.Halls.Add(PackHall);

            var roster = data.Roster(1);
            // two lone monsters, each on its own, a little apart in the first room
            if (roster.Singles.Length > 0)
            {
                var single = roster.Singles[0];
                foreach (var cell in new[] { new Vector2Int(32, 14), new Vector2Int(34, 18) })
                {
                    layout.Spawns.Add(new SoulMonsterSpawn { Monster = single, Cell = cell, Facing = Vector2.left });
                    layout.Encounters.Add(new SoulEncounter { Kind = SoulEncounterKind.Single, Name = single.Name, Center = cell, Count = 1 });
                }
            }
            // one pack of eight waiting just inside the hall's west door, its melee in front, its archers behind
            if (Pack(roster, out var pack))
            {
                bool archers = pack.Back != null && pack.Back.Length > 0;
                int front = archers ? 5 : PackCells.Length;
                var cells = PackCells;
                for (int i = 0; i < cells.Length; i++)
                {
                    var monster = i < front ? pack.Front[i % pack.Front.Length] : pack.Back[(i - front) % pack.Back.Length];
                    layout.Spawns.Add(new SoulMonsterSpawn { Monster = monster, Cell = cells[i], Group = PackGroup, Facing = Vector2.left });
                }
                layout.Encounters.Add(new SoulEncounter { Kind = SoulEncounterKind.Pack, Name = pack.Name, Center = SoulDungeonGenerator.Center(PackHall), Count = cells.Length, Group = PackGroup, Formation = true });
            }
            else if (roster.Singles.Length > 0) // (a floor without packs: eight of its lone monsters, together)
            {
                foreach (var cell in PackCells)
                    layout.Spawns.Add(new SoulMonsterSpawn { Monster = roster.Singles[0], Cell = cell, Group = PackGroup, Facing = Vector2.left });
                layout.Encounters.Add(new SoulEncounter { Kind = SoulEncounterKind.Pack, Name = roster.Singles[0].Name, Center = SoulDungeonGenerator.Center(PackHall), Count = PackCells.Length, Group = PackGroup, Formation = true });
            }
            return layout;
        }

        // the floor's gentlest pack (the one that shows up nearest the start)
        static bool Pack(SoulFloorRoster roster, out SoulPackTemplate pack)
        {
            pack = default;
            bool found = false;
            foreach (var p in roster.Packs)
            {
                if (p.Front == null || p.Front.Length == 0) continue;
                if (!found || p.MinDepth < pack.MinDepth) { pack = p; found = true; }
            }
            return found;
        }
    }
}
