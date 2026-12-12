using System.Collections.Generic;
using UnityEngine;

namespace SoulMercenaries
{
    // New kinds go at the end: saves keep them as numbers.
    public enum SoulQuestKind { Hunt, Elite, Boss, Floor, Souls, Chests, Hidden, Explore }
    public enum SoulQuestBonus { None, Supply, SoulStone, Equipment, SkillBook, Soul }

    // A notice on the village board (게시판): a grade (D … S), a target on one floor, a reward — gold and one
    // thing more (provisions, soul stones, a piece of gear, a skill book or a soul). One notice a morning is 긴급.
    public sealed class SoulQuest
    {
        public SoulQuestKind Kind;
        public string Title, TargetId;
        public int Goal, Progress, Reward;
        public int Grade = 1, Floor = 1;
        public SoulQuestBonus Bonus;
        public string BonusId;
        public int BonusCount;
        public bool Urgent;  // 긴급: pays half again and twice the 평판, but must be finished by Deadline
        public int Deadline; // the last day (SoulClock.Day) an urgent notice can be finished
        public bool Done => Progress >= Goal;

        public static readonly string[] GradeNames = { "D", "C", "B", "A", "S" };
        public string GradeName => GradeNames[Mathf.Clamp(Grade, 1, GradeNames.Length) - 1];
    }

    public sealed partial class SoulCampaign
    {
        public readonly List<SoulQuest> Board = new List<SoulQuest>();
        public readonly List<SoulQuest> Active = new List<SoulQuest>();

        // Board level: 1 → 6 notices, 2 taken at a time, up to B; 2 → 8, 3, A; 3 → 10, 4, S.
        public int BoardLevel => Mathf.Max(1, Level(SoulBuildingKind.Board));
        public int QuestSlots => BoardLevel + 1 + ExtraQuestSlots; // 의뢰 확장
        int BoardSize => 4 + 2 * BoardLevel;
        int TopGrade => 2 + BoardLevel;

        static readonly int[] FloorGrade = { 1, 1, 1, 2, 2, 3, 3, 4, 5 }; // by floor (index = floor)
        // Notices come from any floor the board's level covers, whatever the company has reached, all equally often:
        // level 1 the low floors (1–3), level 2 the middle ones too (to 6), level 3 every floor.
        static readonly int[] BoardFloors = { 3, 6, SoulDungeonSession.BaseFloors };
        public int BoardTopFloor => BoardFloors[Mathf.Clamp(BoardLevel - 1, 0, BoardFloors.Length - 1)];
        static readonly int[] GradeGold = { 0, 1200, 2400, 4000, 6400, 10400 }; // ×3 on 2026-12-05, ×4/3 on 2026-12-12 (paid gold rounds to 100s in QuestReward)

        // ── 의뢰 평판: claimed notices raise it; every level pays 5% more on every notice ──
        public int BoardFame;
        static readonly int[] FameSteps = { 0, 6, 16, 32, 55, 85, 125, 175, 240, 320 }; // points for Lv.1 … Lv.10
        static readonly int[] GradeFame = { 0, 1, 2, 3, 5, 8 };
        public const float FamePerLevel = .05f, BoardLevelPay = .15f, UrgentPay = 1.5f;
        public static int FameMax => FameSteps.Length;
        public int FameLevel { get { int level = 1; while (level < FameSteps.Length && BoardFame >= FameSteps[level]) level++; return level; } }
        // Points into this level and what the next one wants (need 0: the top).
        public (int have, int need) FameProgress
        {
            get
            {
                int level = FameLevel;
                if (level >= FameSteps.Length) return (0, 0);
                return (BoardFame - FameSteps[level - 1], FameSteps[level] - FameSteps[level - 1]);
            }
        }
        public float FamePay => FamePerLevel * (FameLevel - 1);
        public float BoardPay => BoardLevelPay * (BoardLevel - 1); // 게시판 Lv.2 +15%, Lv.3 +30%
        public float QuestPay => (1 + FamePay + BoardPay) * QuestScale; // what every notice's gold is multiplied by
        public static int QuestFame(SoulQuest quest)
            => quest.Kind == SoulQuestKind.Explore ? 1 : GradeFame[Mathf.Clamp(quest.Grade, 1, 5)] * (quest.Urgent ? 2 : 1);
        public int DayNumber => SoulClock.Day(Clock);
        public int DaysLeft(SoulQuest quest) => quest.Urgent ? quest.Deadline - DayNumber : int.MaxValue;

        // 새로고침 (게시판): a new set of notices now, for gold (taken quests stay).
        public const int BoardRerollCost = 50;
        public bool RerollBoard()
        {
            int price = BoardRerollPrice; // 의뢰 수소문: free
            if (!Spend(price)) return false;
            RefreshBoard();
            Changed(price > 0 ? $"게시판 의뢰를 새로 받았습니다 (-{price})" : "게시판 의뢰를 새로 받았습니다");
            return true;
        }

        // A new set of notices (every morning, and when the board is built up); taken quests stay.
        public void RefreshBoard()
        {
            Board.Clear();
            if (Data.Dungeon != null)
                for (int i = 0; i < BoardSize; i++)
                {
                    var quest = RollQuest();
                    if (quest != null) Board.Add(quest);
                }
            // 긴급: one notice (of the higher grades when there is one) pays half again and is gone after tomorrow
            if (Board.Count > 0)
            {
                var pick = Board.FindAll(q => q.Grade >= 2);
                if (pick.Count == 0) pick = Board;
                MakeUrgent(pick[random.Next(pick.Count)]);
            }
            Changed();
        }

        void MakeUrgent(SoulQuest quest)
        {
            quest.Urgent = true;
            quest.Deadline = DayNumber + 1;
            quest.Reward = Mathf.RoundToInt(quest.Reward * UrgentPay / 10f) * 10;
            if (quest.Bonus == SoulQuestBonus.SoulStone || quest.Bonus == SoulQuestBonus.Supply) quest.BonusCount += Mathf.Max(1, quest.BonusCount / 2);
        }

        // Morning: urgent notices taken but not finished in time are gone.
        void ExpireQuests(List<string> report)
        {
            foreach (var quest in Active.ToArray())
                if (quest.Urgent && !quest.Done && quest.Deadline < DayNumber)
                {
                    Active.Remove(quest);
                    report.Add(SoulUi.Colored($"긴급 의뢰 '{quest.Title}' 기한이 지났습니다", SoulUi.Bad));
                }
        }

        SoulQuest RollQuest()
        {
            int floor = random.Next(1, BoardTopFloor + 1);
            while (floor > 1 && FloorGrade[floor] > TopGrade) floor--;
            var roster = Data.Dungeon.Roster(floor);
            var monsters = roster.All().FindAll(m => !m.Guardian && !m.Elite);
            var quest = new SoulQuest { Floor = floor, Grade = FloorGrade[floor] };
            float gold = 1;
            int roll = random.Next(100);
            if (roll < 38 && monsters.Count > 0)
            {
                var monster = monsters[random.Next(monsters.Count)];
                quest.Kind = SoulQuestKind.Hunt; quest.TargetId = monster.Id;
                quest.Goal = 5 * (1 + random.Next(3));
                quest.Title = $"{monster.Name} {quest.Goal}마리 토벌";
                gold = .4f + quest.Goal / 12f;
            }
            else if (roll < 53 && roster.Elites.Length > 0)
            {
                var elite = roster.Elites[random.Next(roster.Elites.Length)];
                quest.Kind = SoulQuestKind.Elite; quest.TargetId = elite.Id; quest.Goal = 1;
                quest.Title = $"{elite.Name} 처치"; gold = 1.2f;
            }
            else if (roll < 63 && roster.Boss != null)
            {
                quest.Kind = SoulQuestKind.Boss; quest.TargetId = roster.Boss.Id; quest.Goal = 1;
                quest.Title = $"{roster.Boss.Name} 토벌"; quest.Grade++; gold = 1.4f;
            }
            else if (roll < 73)
            {
                quest.Kind = SoulQuestKind.Floor; quest.Goal = floor;
                quest.Title = $"{floor}층 돌파"; gold = 1.1f;
            }
            else if (roll < 84 && monsters.Exists(m => m.DroppedSoul != null))
            {
                var souled = monsters.FindAll(m => m.DroppedSoul != null);
                var monster = souled[random.Next(souled.Count)];
                quest.Kind = SoulQuestKind.Souls; quest.TargetId = monster.Id; quest.Goal = 1;
                quest.Title = $"{monster.Name}의 영혼 확보"; quest.Grade++; gold = 1.2f;
            }
            else if (roll < 97)
            {
                quest.Kind = SoulQuestKind.Chests; quest.Goal = 2 + quest.Grade;
                quest.Title = $"보물 상자 {quest.Goal}개 열기"; gold = .9f;
            }
            else
            {
                // hidden rooms are luck without a pathfinder (user 2026-12-07): a rare notice (3%) that pays well,
                // and its extra reward is never the plain end of the table (supplies, soul stones)
                quest.Kind = SoulQuestKind.Hidden; quest.Goal = 1 + quest.Grade / 3;
                quest.Title = $"숨겨진 방 {quest.Goal}곳 찾기"; gold = 2f;
            }
            quest.Grade = Mathf.Clamp(quest.Grade, 1, Mathf.Min(5, TopGrade));
            quest.Reward = Mathf.RoundToInt(GradeGold[quest.Grade] * gold / 10f) * 10;
            RollBonus(quest, roster, quest.Kind == SoulQuestKind.Hidden ? .75 : 1);
            return quest;
        }

        // The extra reward: better and rarer with the grade. A cap below 1 keeps the roll to the better rewards.
        void RollBonus(SoulQuest quest, SoulFloorRoster roster, double cap = 1)
        {
            int grade = quest.Grade;
            double roll = random.NextDouble() * cap;
            SoulData soul = null;
            if (grade >= 3)
            {
                var souled = roster.All().FindAll(m => m.DroppedSoul != null && (grade >= 5 || !m.Guardian));
                if (souled.Count > 0) soul = souled[random.Next(souled.Count)].DroppedSoul;
            }
            var books = new List<SoulActiveSkillData>();
            if (Data.Dungeon != null) foreach (var book in Data.Dungeon.SkillBooks) if (BookOpen(book) && book.BookTier <= Mathf.Min(3, (grade + 1) / 2)) books.Add(book);

            if (grade >= 4 && roll < .15) { quest.Bonus = SoulQuestBonus.Supply; quest.BonusId = SoulSupplies.ReturnScroll; quest.BonusCount = 1; return; }
            if (soul != null && roll < (grade >= 5 ? .6 : .3)) { quest.Bonus = SoulQuestBonus.Soul; quest.BonusId = soul.name; quest.BonusCount = 1; return; }
            if (grade >= 2 && books.Count > 0 && roll < .5) { quest.Bonus = SoulQuestBonus.SkillBook; quest.BonusId = books[random.Next(books.Count)].name; quest.BonusCount = 1; return; }
            if (grade >= 2 && roll < .75) { quest.Bonus = SoulQuestBonus.Equipment; quest.BonusCount = 1; return; }
            if (roll < .88) { quest.Bonus = SoulQuestBonus.SoulStone; quest.BonusCount = 2 * grade; return; }
            string[] supplies = grade <= 1 ? new[] { SoulSupplies.HealPotion, "potion_stamina", SoulSupplies.CampKit }
                : grade <= 3 ? new[] { SoulSupplies.MendScroll, SoulSupplies.HealPotion, "scroll_fury", "scroll_guard" }
                : new[] { "potion_greater", "panacea", SoulSupplies.MendScroll };
            quest.Bonus = SoulQuestBonus.Supply; quest.BonusId = supplies[random.Next(supplies.Length)];
            quest.BonusCount = quest.BonusId == SoulSupplies.CampKit || quest.BonusId == SoulSupplies.MendScroll ? 1 + grade / 3 : 2 + grade;
        }

        public string BonusName(SoulQuest quest)
        {
            switch (quest.Bonus)
            {
                case SoulQuestBonus.Supply: return $"{SoulSupplies.Get(quest.BonusId)?.Name} ×{quest.BonusCount}";
                case SoulQuestBonus.SoulStone: return $"영혼석 ×{quest.BonusCount}";
                case SoulQuestBonus.Equipment: return "장비 1개";
                case SoulQuestBonus.SkillBook: { var book = FindAsset(Data.AllSkills, quest.BonusId); return book != null ? $"스킬북 '{book.SkillName}'" : "스킬북"; }
                case SoulQuestBonus.Soul: { var soul = FindAsset(Data.AllSouls, quest.BonusId); return soul != null ? $"{soul.OriginMonster}의 영혼" : "영혼"; }
                default: return null;
            }
        }

        public Sprite BonusIcon(SoulQuest quest)
        {
            switch (quest.Bonus)
            {
                case SoulQuestBonus.Supply: return SoulIconSet.Ui(SoulSupplies.Get(quest.BonusId)?.Icon ?? "potion");
                case SoulQuestBonus.SoulStone: return SoulIconSet.Ui("soul_stone");
                case SoulQuestBonus.Equipment: return SoulIconSet.Ui("equipment");
                case SoulQuestBonus.SkillBook: { var book = FindAsset(Data.AllSkills, quest.BonusId); return book != null && book.Icon != null ? book.Icon : SoulIconSet.Ui("skill"); }
                case SoulQuestBonus.Soul: return SoulKit.SoulIcon(FindAsset(Data.AllSouls, quest.BonusId));
                default: return null;
            }
        }

        // The monster a notice names (토벌, 처치, 영혼): its picture on the board.
        public SoulMonsterData QuestMonster(SoulQuest quest)
        {
            if (string.IsNullOrEmpty(quest.TargetId) || Data.Dungeon == null) return null;
            return Data.Dungeon.Roster(quest.Floor).All().Find(m => m.Id == quest.TargetId);
        }

        public static Sprite KindIcon(SoulQuestKind kind)
        {
            switch (kind)
            {
                case SoulQuestKind.Floor: return SoulIconSet.Ui("exit");
                case SoulQuestKind.Chests: return SoulIconSet.Ui("gear_box");
                case SoulQuestKind.Hidden: return SoulIconSet.Ui("look");
                case SoulQuestKind.Explore: return SoulIconSet.Ui("map");
                case SoulQuestKind.Souls: return SoulIconSet.Ui("soul");
                default: return SoulIconSet.Ui("kills");
            }
        }

        static T FindAsset<T>(T[] assets, string name) where T : Object
            => assets == null || string.IsNullOrEmpty(name) ? null : System.Array.Find(assets, a => a != null && a.name == name);

        public bool Accept(SoulQuest quest)
        {
            if (!Board.Contains(quest) || Active.Count >= QuestSlots || Level(SoulBuildingKind.Board) <= 0) return false;
            Board.Remove(quest); Active.Add(quest);
            Changed($"의뢰 수락: [{quest.GradeName}] {quest.Title}");
            return true;
        }

        public bool Claim(SoulQuest quest)
        {
            if (!Active.Contains(quest) || !quest.Done) return false;
            Active.Remove(quest);
            int reward = QuestReward(quest);
            Wallet.Add(eItem.Gold, reward);
            string bonus = GiveBonus(quest);
            Disgraced = false;
            int fameBefore = FameLevel;
            BoardFame += QuestFame(quest);
            SoulHall.QuestDone(this, reward);
            // the first notice paid: an easy one of the first floor at the head of the board, the second one to take
            // (the tutorial points at it: SoulQuestTour)
            if (quest.Kind == SoulQuestKind.Explore && FirstHunt() is SoulQuest hunt) Board.Insert(0, hunt);
            string fame = FameLevel > fameBefore ? $" · 평판 Lv.{FameLevel}" : "";
            Changed($"의뢰 완료: [{quest.GradeName}] {quest.Title} (+{reward} 금화" + (bonus != null ? $" · {bonus}" : "") + ")" + fame);
            return true;
        }

        // 포기: a taken notice that is not finished leaves its place (던전 탐사 stays).
        public bool Abandon(SoulQuest quest)
        {
            if (!Active.Contains(quest) || quest.Done || quest.Kind == SoulQuestKind.Explore) return false;
            Active.Remove(quest);
            Changed($"의뢰 포기: [{quest.GradeName}] {quest.Title}");
            return true;
        }

        string GiveBonus(SoulQuest quest)
        {
            switch (quest.Bonus)
            {
                case SoulQuestBonus.Supply: AddSupply(quest.BonusId, quest.BonusCount); break;
                case SoulQuestBonus.SoulStone: Wallet.Add(eItem.SoulStone, quest.BonusCount); break;
                case SoulQuestBonus.SkillBook: { var book = FindAsset(Data.AllSkills, quest.BonusId); if (book == null) return null; Books.Add(book); break; }
                case SoulQuestBonus.Soul: { var soul = FindAsset(Data.AllSouls, quest.BonusId); if (soul == null) return null; Vault.Add(soul); break; }
                case SoulQuestBonus.Equipment:
                {
                    if (Data.Dungeon == null || Data.Dungeon.LootTable.Length == 0) return null;
                    var item = SoulItemRules.Roll(Data.Dungeon.LootTable, quest.Floor + quest.Grade, SoulDropSource.Chest, 0, random);
                    if (item == null) return null;
                    Inventory.Add(item);
                    return item.Name;
                }
                default: return null;
            }
            return BonusName(quest);
        }

        // The first notice of a new company (던전 탐사): go down once and come back — 300 gold, taken from the start.
        public const int StarterReward = 400;
        public static SoulQuest StarterQuest()
            => new SoulQuest { Kind = SoulQuestKind.Explore, Title = "던전 탐사", Goal = 1, Reward = StarterReward, Grade = 1, Floor = 1 };

        // The second notice of a new company: 5 of the first floor's most common kind (its first plain monster), grade D,
        // paid as any such notice and with healing potions on top. Null when the floor lists no plain monster.
        public const int FirstHuntGoal = 5;
        SoulQuest FirstHunt()
        {
            if (Data.Dungeon == null) return null;
            var monster = Data.Dungeon.Roster(1).All().Find(m => !m.Guardian && !m.Elite);
            if (monster == null) return null;
            var quest = new SoulQuest
            {
                Kind = SoulQuestKind.Hunt, TargetId = monster.Id, Goal = FirstHuntGoal, Grade = 1, Floor = 1,
                Title = $"{monster.Name} {FirstHuntGoal}마리 토벌",
                Bonus = SoulQuestBonus.Supply, BonusId = SoulSupplies.HealPotion, BonusCount = 3,
            };
            quest.Reward = Mathf.RoundToInt(GradeGold[1] * (.4f + FirstHuntGoal / 12f) / 10f) * 10; // (as RollQuest pays a hunt)
            return quest;
        }

        // Where a quest would stand if this session came back now (the dungeon HUD shows it); 던전 탐사 counts on the return.
        public static int ProgressWith(SoulQuest quest, SoulDungeonSession session)
        {
            int progress = quest.Progress;
            if (session != null)
                switch (quest.Kind)
                {
                    case SoulQuestKind.Hunt:
                    case SoulQuestKind.Elite:
                    case SoulQuestKind.Boss: progress += session.DefeatedCounts.TryGetValue(quest.TargetId ?? "", out int kills) ? kills : 0; break;
                    case SoulQuestKind.Floor: progress = Mathf.Max(progress, session.Finished ? session.Floor : session.Floor - 1); break;
                    case SoulQuestKind.Souls: progress += session.SoulsByMonster.TryGetValue(quest.TargetId ?? "", out int souls) ? souls : 0; break;
                    case SoulQuestKind.Chests: progress += session.ChestsOpened; break;
                    case SoulQuestKind.Hidden: progress += session.HiddenFound; break;
                }
            return Mathf.Min(progress, quest.Goal);
        }

        // After an expedition: what it did toward each quest taken.
        void CountQuests(SoulDungeonSession session, List<string> report)
        {
            foreach (var quest in Active)
            {
                int before = quest.Progress;
                quest.Progress = quest.Kind == SoulQuestKind.Explore ? quest.Goal : ProgressWith(quest, session);
                if (quest.Progress != before) report.Add($"의뢰 '{quest.Title}' {quest.Progress}/{quest.Goal}" + (quest.Done ? " — 게시판에서 보상 수령" : ""));
            }
        }
    }
}
