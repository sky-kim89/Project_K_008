using System.Collections.Generic;
using UnityEngine;

namespace SoulMercenaries
{
    // 길드 특성: three lines — 운영 and 성장 (points; 성장 has the stats, at half) and 건물 (each building, raised with gold). Saved by name.
    public enum SoulPerk
    {
        // 운영 (the buildings' own upgrades among them)
        PartySize, PartyCount, PotionPower, ScrollScribe, CampMastery, ExitMap, AntidoteWard, AutoObjects, Endurance, CampSupply, SoulStones,
        Contacts, Renown, ShopDiscount, ChurchPatron, ConditionCare, TrainingCost, TrainingTime, JointSparring, CarryKinds, QuestSlot, BoardRefresh,
        // 성장 (growth, then stats)
        BattleExperience, MasteryBook, GrowthCounsel, ConditionKeep, Curiosity, FreeReroll, StatManual, SharedLessons,
        Strength, Agility, Magic, Vitality, Will, Luck, ReactDrill, CritChance, SpellStudy, CritDamage, Suture, Undying,
    }

    // 건물: the buildings only (each raised with gold); no upgrades of its own.
    public enum SoulPerkTree { Operation, Growth, Building }

    // One upgrade: a rank costs a 길드 포인트; in a line its row opens with points spent in that tree and a node under
    // an arrow wants the one above it at full rank first; a rank may want a building's level (NeedLevels of Building).
    public sealed class SoulPerkDef
    {
        public SoulPerk Perk;
        public SoulPerkTree Tree;
        public int Row, Column;
        public string Name, Icon;
        public string[] Effects;          // what it gives at each rank (in total)
        public SoulStatBonus[] PerRank;   // stats every mercenary gets a rank (null: a rule of the guild)
        public SoulPerk? Requires;
        public SoulBuildingKind Building; // whose level NeedLevels count (the guild for seats and parties)
        public int[] NeedLevels;          // that building's level each rank wants (null: none)
        public bool Kept;                 // 초기화 leaves it (seats and parties: members sit in them)
        public int MaxLevel => Effects.Length;
    }

    // What an expedition takes along from the guild (set when the party leaves, kept down every floor).
    public sealed class SoulExpeditionPerks
    {
        public float PotionPower = 1, ScrollDuration = 1, CampRelief = 1, FirstKillScale = 1;
        public int CampWounds = 1, FreeStones, FreeKits;
        public bool AntidoteWard, RevealExits, AutoObjects;
    }

    public sealed partial class SoulCampaign
    {
        public static readonly string[] TreeNames = { "운영", "성장", "건물" };
        public const string GuildStatsKey = "guild";

        // ── the trees ────────────────────────────────────────────

        public const int TreeRows = 6, TreeColumns = 4;
        public const int PointsPerRow = 3; // row N opens with 3×N points spent in that tree

        static string[] Ranks(int count, System.Func<int, string> text)
        {
            var list = new string[count];
            for (int i = 0; i < count; i++) list[i] = text(i + 1);
            return list;
        }

        static SoulStatBonus[] Stats(params (StatType stat, float value)[] values)
            => System.Array.ConvertAll(values, v => new SoulStatBonus { Stat = v.stat, Value = v.value });

        static SoulPerkDef Node(SoulPerk perk, SoulPerkTree tree, int row, int column, string name, string icon, string[] effects,
            SoulStatBonus[] perRank = null, SoulPerk? requires = null)
            => new SoulPerkDef { Perk = perk, Tree = tree, Row = row, Column = column, Name = name, Icon = icon, Effects = effects, PerRank = perRank, Requires = requires };

        static SoulPerkDef StatNode(SoulPerk perk, int row, int column, string name, StatType stat, int ranks = 3)
            => Node(perk, G, row, column, name + " 단련", "stat:" + stat, Ranks(ranks, n => $"{name} +{n}"), Stats((stat, 1)));

        // The 건물 line: each building's node, three a row (row, column in grid cells).
        public static readonly (SoulBuildingKind kind, float row, float column)[] BuildingSlots =
        {
            (SoulBuildingKind.Guild, 0, .5f), (SoulBuildingKind.Shop, 0, 1.5f), (SoulBuildingKind.Church, 0, 2.5f),
            (SoulBuildingKind.Training, 2, .5f), (SoulBuildingKind.Storage, 2, 1.5f), (SoulBuildingKind.Board, 2, 2.5f),
            (SoulBuildingKind.Library, 4, 1), (SoulBuildingKind.SoulAltar, 4, 2),
        };

        static SoulPerkDef Needs(SoulPerkDef def, SoulBuildingKind building, int[] levels, bool kept = false)
        {
            def.Building = building; def.NeedLevels = levels; def.Kept = kept;
            return def;
        }

        const SoulPerkTree O = SoulPerkTree.Operation, G = SoulPerkTree.Growth;

        public static readonly SoulPerkDef[] PerkDefs =
        {
            // 운영: seats and parties first, then what a party takes down and how it fares there
            Needs(Node(SoulPerk.PartySize, O, 0, 0, "파티 정원", "ui:party", Ranks(2, n => $"파티 {3 + n}명")), SoulBuildingKind.Guild, new[] { 1, 2 }, true),
            Needs(Node(SoulPerk.PartyCount, O, 0, 1, "파티 편성", "ui:leader", Ranks(5, n => $"파티 {1 + n}개")), SoulBuildingKind.Guild, new[] { 2, 3, 4, 4, 5 }, true),
            Node(SoulPerk.ScrollScribe, O, 0, 2, "두루마리 필사", "ui:scroll_heal", Ranks(2, n => $"두루마리 지속 +{n * 20}%")),
            Node(SoulPerk.PotionPower, O, 0, 3, "물약 효율", "ui:potion", Ranks(3, n => $"물약 회복량 +{n * 10}%")),
            Node(SoulPerk.ExitMap, O, 1, 0, "출구 지도", "ui:map", new[] { "포탈 위치 표시" }),
            Node(SoulPerk.CampMastery, O, 1, 1, "야영 숙련", "ui:camp", new[] { "야영 피로 회복 +25%", "야영 피로 회복 +25% · 부상 2 회복" }),
            Node(SoulPerk.AntidoteWard, O, 1, 3, "해독 전문", "ui:antidote", new[] { "해독제·만능약: 상태이상 면역 +10초" }, null, SoulPerk.PotionPower),
            Node(SoulPerk.AutoObjects, O, 2, 0, "오브젝트 활용", "guild:objects", new[] { "던전 오브젝트 자동 사용" }, null, SoulPerk.ExitMap),
            Node(SoulPerk.Endurance, O, 2, 1, "지구력", "stat:TirelessWalk", Ranks(3, n => $"던전 피로 누적 −{n * 8}%"), null, SoulPerk.CampMastery),
            Node(SoulPerk.CampSupply, O, 3, 1, "야영 보급", "guild:camp_supply", new[] { "출정마다 1회용 야영 도구 1개" }, null, SoulPerk.Endurance),
            Node(SoulPerk.SoulStones, O, 4, 2, "영혼석 보급", "guild:stone_supply", new[] { "출정 때 영혼석 1개를 갖고 출발" }),
            Needs(Node(SoulPerk.Contacts, O, 1, 2, "인맥", "guild:contacts", Ranks(2, n => $"고용 후보 +{n}명")), SoulBuildingKind.Guild, new[] { 2, 4 }),
            Needs(Node(SoulPerk.ShopDiscount, O, 2, 2, "상점 할인", "guild:discount", Ranks(3, n => $"소모품 −{n * 5}%")), SoulBuildingKind.Shop, new[] { 1, 2, 3 }),
            Needs(Node(SoulPerk.CarryKinds, O, 2, 3, "준비물 칸", "guild:carry", Ranks(2, n => $"준비물 종류 +{n}")), SoulBuildingKind.Storage, new[] { 2, 3 }),
            Needs(Node(SoulPerk.TrainingCost, O, 3, 0, "훈련 비용 절감", "guild:training_cost", Ranks(3, n => $"훈련비 −{n * 10}%")), SoulBuildingKind.Training, new[] { 1, 2, 3 }),
            Needs(Node(SoulPerk.ChurchPatron, O, 3, 2, "성당 후원", "guild:church", Ranks(2, n => $"치료·컨디션 회복 비용 −{n * 10}%")), SoulBuildingKind.Church, new[] { 1, 2 }),
            Needs(Node(SoulPerk.QuestSlot, O, 3, 3, "의뢰 확장", "guild:quest", new[] { "동시에 받는 의뢰 +1" }), SoulBuildingKind.Board, new[] { 2 }),
            Needs(Node(SoulPerk.TrainingTime, O, 4, 0, "훈련 시간 단축", "guild:training_time", Ranks(3, n => $"훈련 시간 −{n * 15}%")), SoulBuildingKind.Training, new[] { 1, 2, 3 }),
            Needs(Node(SoulPerk.ConditionCare, O, 4, 1, "휴양 관리", "guild:rest", Ranks(2, n => $"마을 컨디션 회복 +{n * 25}%")), SoulBuildingKind.Church, new[] { 2, 3 }),
            Needs(Node(SoulPerk.BoardRefresh, O, 4, 3, "의뢰 수소문", "guild:refresh", new[] { "게시판 새로고침 무료" }), SoulBuildingKind.Board, new[] { 1 }),
            Needs(Node(SoulPerk.JointSparring, O, 5, 0, "합동 대련", "guild:sparring", new[] { "대련에 두 파티 함께 출전" }, null, SoulPerk.TrainingTime), SoulBuildingKind.Training, new[] { 2 }),
            Needs(Node(SoulPerk.Renown, O, 5, 1, "명성", "guild:renown", new[] { "정예·전설 고용 후보가 길드 Lv.1 일찍 등장" }), SoulBuildingKind.Guild, new[] { 5 }),

            // 성장: mercenaries grow faster and better; what makes them stronger outright is half what it was, in among it
            Node(SoulPerk.BattleExperience, G, 0, 0, "실전 경험", "guild:experience", Ranks(3, n => $"경험치 획득 +{n * 10}%"), Stats((StatType.ExpGainBonus, .1f))),
            Node(SoulPerk.MasteryBook, G, 0, 1, "몬스터 연구", "guild:mastery", Ranks(2, n => $"몬스터 숙련 획득 +{n * 25}%")),
            Node(SoulPerk.GrowthCounsel, G, 0, 2, "성장 상담", "guild:counsel", Ranks(2, n => $"레벨업 다시 뽑기 비용 −{n * 25}%")),
            Node(SoulPerk.ConditionKeep, G, 0, 3, "컨디션 관리", "guild:condition", Ranks(2, n => $"출정 후 컨디션 소모 −{n * 20}%")),
            Node(SoulPerk.Curiosity, G, 1, 0, "탐구심", "ui:kills", Ranks(2, n => $"첫 처치 경험치 +{n * 25}%"), null, SoulPerk.BattleExperience),
            StatNode(SoulPerk.Strength, 1, 1, "근력", StatType.Strength, 2),
            Node(SoulPerk.FreeReroll, G, 1, 2, "두 번째 기회", "guild:free_reroll", new[] { "레벨업마다 첫 다시 뽑기 무료" }, null, SoulPerk.GrowthCounsel),
            StatNode(SoulPerk.Vitality, 1, 3, "체력", StatType.Vitality, 2),
            StatNode(SoulPerk.Agility, 2, 0, "민첩", StatType.Agility, 2),
            Node(SoulPerk.StatManual, G, 2, 1, "단련 교본", "guild:manual", new[] { $"레벨업 능력치 카드 +{StatPick:0} → +{StatPick + 1:0}" }),
            StatNode(SoulPerk.Magic, 2, 2, "마력", StatType.Magic, 2),
            StatNode(SoulPerk.Will, 2, 3, "정신력", StatType.Will, 2),
            Node(SoulPerk.CritChance, G, 3, 0, "급소 노리기", "stat:CritChance", Ranks(2, n => $"치명타 확률 +{n}%"), Stats((StatType.CritChance, .01f)), SoulPerk.Agility),
            Node(SoulPerk.SharedLessons, G, 3, 1, "경험 공유", "guild:shared", Ranks(2, n => $"대기 용병도 원정 경험치의 {n * 15}% 획득"), null, SoulPerk.StatManual),
            Node(SoulPerk.SpellStudy, G, 3, 2, "마법 연구", "stat:SpellPower", Ranks(2, n => $"마법 위력 +{n * 3}%"), Stats((StatType.SpellPower, .03f)), SoulPerk.Magic),
            Node(SoulPerk.ReactDrill, G, 3, 3, "반응 훈련", "guild:react", Ranks(2, n => $"공격 반응 확률 +{n * 2}%"), null, SoulPerk.Will),
            Node(SoulPerk.CritDamage, G, 4, 0, "결정타", "stat:CritDamage", Ranks(2, n => $"치명타 피해 +{n * 10}%"), Stats((StatType.CritDamage, .1f)), SoulPerk.CritChance),
            StatNode(SoulPerk.Luck, 4, 1, "운", StatType.Luck, 2),
            Node(SoulPerk.Suture, G, 4, 2, "봉합술", "stat:WoundResist", Ranks(2, n => $"부상 저항 +{n * 10}%"), Stats((StatType.WoundResist, .1f))),
            Node(SoulPerk.Undying, G, 4, 3, "불굴", "stat:DeathDefy", new[] { "층마다 한 번, 쓰러질 피해를 HP 1로 버팀" }, Stats((StatType.DeathDefy, 1)), SoulPerk.ReactDrill),

        };

        public static SoulPerkDef PerkDef(SoulPerk perk) => System.Array.Find(PerkDefs, def => def.Perk == perk);
        public bool InVillage(SoulBuildingKind kind) => HasBuilding(kind) && System.Array.Exists(Data.Buildings, b => b.Kind == kind);

        public readonly Dictionary<SoulPerk, int> Perks = new Dictionary<SoulPerk, int>();
        public int PerkLevel(SoulPerk perk) => Perks.TryGetValue(perk, out int level) ? level : 0;

        // ── 길드 포인트 ──────────────────────────────────────────
        // From the guild's level, every wave the village held and every boss beaten through the boss portal. A rank costs
        // one point and nothing else (the 건물 line is the buildings themselves, raised with gold).

        public const int PointsPerGuildLevel = 6, PointsPerWave = 2, PointsPerChallenge = 1;
        public int PerkPoints => PointsPerGuildLevel * Level(SoulBuildingKind.Guild) + PointsPerWave * WavesCleared + PointsPerChallenge * ChallengeCleared.Count;
        public int PerkPointsSpent { get { int total = 0; foreach (var e in Perks) total += e.Value; return total; } }
        public int PerkPointsLeft => PerkPoints - PerkPointsSpent;

        public int TreePoints(SoulPerkTree tree)
        {
            int total = 0;
            foreach (var e in Perks) { var def = PerkDef(e.Key); if (def != null && def.Tree == tree) total += e.Value; }
            return total;
        }

        public static int RowNeed(int row) => row * PointsPerRow;

        // Why the next rank cannot be taken (null: it can).
        public string PerkBlock(SoulPerk perk)
        {
            var def = PerkDef(perk);
            int level = PerkLevel(perk);
            if (def == null || level >= def.MaxLevel) return "MAX";
            if (def.NeedLevels != null && Level(def.Building) < def.NeedLevels[level]) return $"{Building(def.Building).Name} Lv.{def.NeedLevels[level]} 필요";
            if (TreePoints(def.Tree) < RowNeed(def.Row)) return $"{TreeNames[(int)def.Tree]} 특성 {RowNeed(def.Row)}포인트 필요";
            if (def.Requires is SoulPerk need && PerkLevel(need) < PerkDef(need).MaxLevel) return $"{PerkDef(need).Name} {PerkDef(need).MaxLevel}/{PerkDef(need).MaxLevel} 필요";
            if (PerkPointsLeft <= 0) return "길드 포인트 부족";
            return null;
        }

        public bool BuyPerk(SoulPerk perk)
        {
            var def = PerkDef(perk);
            if (PerkBlock(perk) != null) return false;
            Perks[perk] = PerkLevel(perk) + 1;
            ApplyGuildStats();
            if (perk == SoulPerk.PartyCount) SyncParties();
            if (perk == SoulPerk.Contacts || perk == SoulPerk.Renown) RefreshOffers();
            Changed($"길드 특성: {def.Name} {PerkLevel(perk)}/{def.MaxLevel} — {def.Effects[PerkLevel(perk) - 1]}");
            return true;
        }

        // 초기화: every point back but the seats' and parties' (Kept: someone sits in them); provisions over the new limit
        // go back to the store.
        static bool Resettable(SoulPerkDef def) => !def.Kept;
        public int ResettablePoints { get { int total = 0; foreach (var e in Perks) if (Resettable(PerkDef(e.Key))) total += e.Value; return total; } }
        public bool ResetPerks()
        {
            if (ResettablePoints == 0) return false;
            foreach (var def in PerkDefs) if (Resettable(def)) Perks.Remove(def.Perk);
            ApplyGuildStats();
            foreach (var party in Parties)
                if (!IsAway(party) && party.Carry.Count > CarryKinds) SetCarry(party, new List<SoulCarry>(party.Carry));
            RefreshOffers();
            Changed("길드 특성을 초기화했습니다");
            return true;
        }

        // ── effects ──────────────────────────────────────────────

        // 파티 정원 (3 → 5 seats) and 파티 편성 (1 → 6 parties): the 운영 tree's first row.
        public int PartySize => Mathf.Min(MaxParty, 3 + PerkLevel(SoulPerk.PartySize));
        public int PartyLimit => Mathf.Min(MaxParties, StartingParties + PerkLevel(SoulPerk.PartyCount));

        public int CarryLimit => CarryPerKind; // 3 of a kind (the 준비물 가방 is gone)
        public float SupplyDiscount => 1 - .05f * PerkLevel(SoulPerk.ShopDiscount);
        public float TrainingCostScale => 1 - .1f * PerkLevel(SoulPerk.TrainingCost);
        public float TrainingTimeScale => 1 - .15f * PerkLevel(SoulPerk.TrainingTime);
        public float RerollScale => 1 - .25f * PerkLevel(SoulPerk.GrowthCounsel);
        public bool FirstRerollFree => PerkLevel(SoulPerk.FreeReroll) > 0;
        public float StatCard => StatPick + PerkLevel(SoulPerk.StatManual);
        public float ChurchDiscount => 1 - .1f * PerkLevel(SoulPerk.ChurchPatron);
        public float ConditionRestScale => 1 + .25f * PerkLevel(SoulPerk.ConditionCare);
        public float ConditionSpendScale => 1 - .2f * PerkLevel(SoulPerk.ConditionKeep);
        public float SharedLessons => .15f * PerkLevel(SoulPerk.SharedLessons);
        public int ExtraOffers => PerkLevel(SoulPerk.Contacts);
        public int HireGuildLevel => Level(SoulBuildingKind.Guild) + (PerkLevel(SoulPerk.Renown) > 0 ? 1 : 0);
        public int ExtraQuestSlots => PerkLevel(SoulPerk.QuestSlot);
        public int BoardRerollPrice => PerkLevel(SoulPerk.BoardRefresh) > 0 ? 0 : BoardRerollCost;

        public SoulExpeditionPerks ExpeditionPerks() => new SoulExpeditionPerks
        {
            PotionPower = 1 + .1f * PerkLevel(SoulPerk.PotionPower),
            ScrollDuration = 1 + .2f * PerkLevel(SoulPerk.ScrollScribe),
            CampRelief = PerkLevel(SoulPerk.CampMastery) >= 1 ? 1.25f : 1,
            CampWounds = PerkLevel(SoulPerk.CampMastery) >= 2 ? 2 : 1,
            FirstKillScale = 1 + .25f * PerkLevel(SoulPerk.Curiosity),
            FreeStones = PerkLevel(SoulPerk.SoulStones),
            FreeKits = PerkLevel(SoulPerk.CampSupply),
            AntidoteWard = PerkLevel(SoulPerk.AntidoteWard) > 0,
            RevealExits = PerkLevel(SoulPerk.ExitMap) > 0,
            AutoObjects = PerkLevel(SoulPerk.AutoObjects) > 0,
        };

        // The stats every mercenary gets from the trees (home or away), summed a stat.
        public SoulStatBonus[] GuildStats()
        {
            var sums = new Dictionary<StatType, float>();
            foreach (var def in PerkDefs)
            {
                int level = PerkLevel(def.Perk);
                if (level <= 0 || def.PerRank == null) continue;
                foreach (var bonus in def.PerRank) { sums.TryGetValue(bonus.Stat, out float had); sums[bonus.Stat] = had + bonus.Value * level; }
            }
            var list = new List<SoulStatBonus>();
            foreach (var e in sums) list.Add(new SoulStatBonus { Stat = e.Key, Value = e.Value });
            return list.ToArray();
        }

        public void ApplyGuildStats()
        {
            var bonuses = GuildStats();
            float react = .02f * PerkLevel(SoulPerk.ReactDrill), fatigue = .08f * PerkLevel(SoulPerk.Endurance), mastery = .25f * PerkLevel(SoulPerk.MasteryBook);
            void Apply(SoulMercenary hero)
            {
                if (bonuses.Length > 0) hero.Buffs[GuildStatsKey] = bonuses; else hero.Buffs.Remove(GuildStatsKey);
                hero.GuildReact = react; hero.GuildFatigue = fatigue; hero.GuildMastery = mastery;
                hero.Rebuild(Rules);
            }
            foreach (var hero in Roster) Apply(hero);
            foreach (var trip in Away) foreach (var hero in trip.Party) Apply(hero);
        }

        // 경험 공유: whoever stayed home gets a share of what the party came back with (SoulDungeonSession.SharedExperience).
        void ShareLessons(SoulDungeonSession session)
        {
            int amount = Mathf.RoundToInt(session.SharedExperience * SharedLessons);
            if (amount <= 0) return;
            foreach (var hero in Roster)
                if (!IsAway(hero)) hero.AddExperience(Mathf.RoundToInt(amount * SoulAptitude.GrowthScale(hero)), Rules);
        }
    }
}
