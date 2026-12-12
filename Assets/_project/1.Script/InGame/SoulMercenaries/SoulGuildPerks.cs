using System.Collections.Generic;
using UnityEngine;

namespace SoulMercenaries
{
    // 길드 특성: three lines — 운영 and 성장 (gold; 성장 has the stats, at half) and 건물 (each building, raised with gold). Saved by name.
    public enum SoulPerk
    {
        // 운영 (the buildings' own upgrades among them)
        PartySize, PartyCount, PotionPower, ScrollScribe, CampMastery, ExitMap, AntidoteWard, AutoObjects, Endurance, CampSupply, SoulStones,
        Contacts, Renown, ShopDiscount, ChurchPatron, ConditionCare, TrainingCost, TrainingTime, JointSparring, CarryKinds, QuestSlot, BoardRefresh, AutoLoot,
        ElixirCost, BrewMastery, ElixirShelf, GoldGain,
        // 성장 (growth, then stats)
        BattleExperience, MasteryBook, GrowthCounsel, ConditionKeep, Curiosity, FreeReroll, StatManual, SharedLessons,
        Strength, Agility, Magic, Vitality, Will, Luck, ReactDrill, CritChance, SpellStudy, CritDamage, Suture, Undying,
    }

    // 건물: the buildings only (each raised with gold); no upgrades of its own.
    public enum SoulPerkTree { Operation, Growth, Building }

    // One upgrade: a rank costs gold (Costs, or the row's price); its row opens with the guild's level and a node under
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
        public int[] Costs;               // gold each rank (null: the row's price)
        public int BaseLevel;             // 능력치 단련: the ranks open to a first company; each clear before it opens one more
                                          // (SoulCampaign.PerkMax, up to MaxLevel) — 0: every rank, always
        public bool ByDifficulty;         // 금화·경험치 획득: 보통 3 ranks, 어려움 4, 최상 5 (SoulCampaign.DifficultyRanks)
        public int MaxLevel => Effects.Length;
    }

    // What an expedition takes along from the guild (set when the party leaves, kept down every floor).
    public sealed class SoulExpeditionPerks
    {
        public float PotionPower = 1, ScrollDuration = 1, CampRelief = 1, FirstKillScale = 1;
        public int CampWounds = 1, FreeStones, FreeKits;
        public bool AntidoteWard, RevealExits, AutoObjects;
        public float AutoLoot; // 장비 자동 습득: the share of found gear that goes straight into the party's hands
        public float ConditionSpend = 1;
    }

    public sealed partial class SoulCampaign
    {
        public static readonly string[] TreeNames = { "운영", "성장", "건물" };
        public const string GuildStatsKey = "guild";

        // ── the trees ────────────────────────────────────────────

        // 운영 has a fifth column (연금술 공방's nodes); the popup widens it so every line's cells are the same size.
        public const int TreeRows = 6, TreeColumns = 4, OperationColumns = 5;
        public static int ColumnsOf(SoulPerkTree tree) => tree == SoulPerkTree.Operation ? OperationColumns : TreeColumns;

        // A rank's gold: the row's price, ×2.5 and ×4 for the second and third rank (the seats and parties have their own).
        static readonly int[] RowPrices = { 300, 500, 800, 1300, 2000, 3000 };
        public static int PerkCost(SoulPerkDef def, int rank)
            => def.Costs != null ? def.Costs[rank] : Mathf.RoundToInt(RowPrices[def.Row] * (1 + 1.5f * rank) / 50f) * 50;
        // Row N opens at guild Lv.N (rows 0 and 1 at Lv.1).
        public static int RowGuildLevel(int row) => Mathf.Max(1, row);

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

        // 능력치 단련: StatDrillRanks ranks, one more for each difficulty cleared before the company was founded (전승).
        public const int StatDrillRanks = 2;
        static SoulPerkDef StatNode(SoulPerk perk, int row, int column, string name, StatType stat)
        {
            var def = Node(perk, G, row, column, name + " 단련", "stat:" + stat, Ranks(StatDrillRanks + SoulLegacy.MaxLegacy, n => $"{name} +{n}"), Stats((stat, 1)));
            def.BaseLevel = StatDrillRanks;
            return def;
        }

        // 금화·경험치 획득 (user 2026-12-12): 보통 3 ranks, one more a difficulty up (어려움 4, 최상 5).
        public const int DifficultyRanks = 3;
        // +10% a rank (doubled, user 2026-12-12); the first ranks keep the row price, the late ones climb steeper.
        static readonly int[] DifficultyRankCosts = { 300, 750, 1400, 2400, 3800 };
        static SoulPerkDef ByDifficulty(SoulPerkDef def) { def.ByDifficulty = true; def.Costs = DifficultyRankCosts; return def; }

        // The ranks this company may take: a 능력치 단련 grows with the clears before it (Legacy), 금화·경험치 획득 with
        // the difficulty.
        public int PerkMax(SoulPerkDef def)
            => def.ByDifficulty ? Mathf.Min(def.MaxLevel, DifficultyRanks + (int)Difficulty)
            : def.BaseLevel > 0 ? Mathf.Min(def.MaxLevel, def.BaseLevel + Legacy) : def.MaxLevel;
        // What a node under an arrow wants of the one above: its full rank, or a 능력치 단련's / 획득 node's first ranks
        // (a veteran company or a harder game is not asked for more than a first one).
        public static int FullRank(SoulPerkDef def) => def.ByDifficulty ? DifficultyRanks : def.BaseLevel > 0 ? def.BaseLevel : def.MaxLevel;

        // The 건물 line: each building's node, three a row (row, column in grid cells).
        public static readonly (SoulBuildingKind kind, float row, float column)[] BuildingSlots =
        {
            (SoulBuildingKind.Guild, 0, .5f), (SoulBuildingKind.Shop, 0, 1.5f), (SoulBuildingKind.Church, 0, 2.5f),
            (SoulBuildingKind.Training, 2, .5f), (SoulBuildingKind.Storage, 2, 1.5f), (SoulBuildingKind.Board, 2, 2.5f),
            (SoulBuildingKind.Library, 4, .5f), (SoulBuildingKind.SoulAltar, 4, 1.5f), (SoulBuildingKind.Alchemy, 4, 2.5f),
        };

        static SoulPerkDef Needs(SoulPerkDef def, SoulBuildingKind building, int[] levels, bool kept = false, int[] costs = null)
        {
            def.Building = building; def.NeedLevels = levels; def.Kept = kept; def.Costs = costs;
            return def;
        }

        const SoulPerkTree O = SoulPerkTree.Operation, G = SoulPerkTree.Growth;

        public static readonly SoulPerkDef[] PerkDefs =
        {
            // 운영: seats and parties first, then what a party takes down and how it fares there
            // 파티 편성: one more party a guild level (Lv.1 → 2 parties … Lv.5 → 6)
            Needs(Node(SoulPerk.PartySize, O, 0, 0, "파티 정원", "ui:party", Ranks(2, n => $"파티 {3 + n}명")), SoulBuildingKind.Guild, new[] { 1, 1 }, true, new[] { 200, 400 }), // 5명 파티를 빨리 (user 2026-12-06)
            Needs(Node(SoulPerk.PartyCount, O, 0, 1, "파티 편성", "ui:leader", Ranks(5, n => $"파티 {1 + n}개")), SoulBuildingKind.Guild, new[] { 1, 2, 3, 4, 5 }, true, new[] { 800, 3500, 7000, 12000, 20000 }), // 두 번째 파티도 빨리
            Node(SoulPerk.ScrollScribe, O, 0, 2, "두루마리 필사", "ui:scroll_heal", Ranks(2, n => $"두루마리 지속 +{n * 20}%")),
            Node(SoulPerk.PotionPower, O, 0, 3, "물약 효율", "ui:potion", Ranks(3, n => $"물약 회복량 +{n * 10}%")),
            Node(SoulPerk.ExitMap, O, 1, 0, "출구 지도", "ui:map", new[] { "포탈 위치 표시" }),
            Node(SoulPerk.CampMastery, O, 1, 1, "야영 숙련", "ui:camp", new[] { "야영 피로 회복 +12.5%", "야영 피로 회복 +12.5% · 부상 2 회복" }),
            Node(SoulPerk.AntidoteWard, O, 1, 3, "해독 전문", "ui:antidote", new[] { "해독제·만능약: 상태이상 면역 +10초" }, null, SoulPerk.PotionPower),
            Node(SoulPerk.AutoObjects, O, 2, 0, "오브젝트 활용", "guild:objects", new[] { "던전 오브젝트 자동 사용" }, null, SoulPerk.ExitMap),
            Node(SoulPerk.Endurance, O, 2, 1, "지구력", "stat:TirelessWalk", Ranks(3, n => $"던전 피로 누적 −{n * 4}%"), null, SoulPerk.CampMastery),
            Node(SoulPerk.CampSupply, O, 3, 1, "야영 보급", "guild:camp_supply", new[] { "출정마다 1회용 야영 도구 1개" }, null, SoulPerk.Endurance),
            Node(SoulPerk.SoulStones, O, 4, 2, "영혼석 보급", "guild:stone_supply", new[] { "출정 때 영혼석 1개를 갖고 출발" }),
            Needs(Node(SoulPerk.Contacts, O, 1, 2, "인맥", "guild:contacts", Ranks(2, n => $"고용 후보 +{n * SoulCampaign.OffersPer}명")), SoulBuildingKind.Guild, new[] { 2, 4 }),
            Needs(Node(SoulPerk.ShopDiscount, O, 2, 2, "상점 할인", "guild:discount", Ranks(3, n => $"소모품 −{n * 5}%")), SoulBuildingKind.Shop, new[] { 1, 2, 3 }),
            Needs(Node(SoulPerk.CarryKinds, O, 2, 3, "준비물 칸", "guild:carry", Ranks(2, n => $"준비물 종류 +{n}")), SoulBuildingKind.Storage, new[] { 2, 3 }),
            Needs(Node(SoulPerk.TrainingCost, O, 3, 0, "훈련 비용 절감", "guild:training_cost", Ranks(3, n => $"훈련비 −{n * 10}%")), SoulBuildingKind.Training, new[] { 1, 2, 3 }),
            Needs(Node(SoulPerk.ChurchPatron, O, 3, 2, "성당 후원", "guild:church", Ranks(2, n => $"치료·컨디션 회복 비용 −{n * 10}%")), SoulBuildingKind.Church, new[] { 1, 2 }),
            Needs(Node(SoulPerk.QuestSlot, O, 3, 3, "의뢰 확장", "guild:quest", new[] { "동시에 받는 의뢰 +1" }), SoulBuildingKind.Board, new[] { 2 }),
            Needs(Node(SoulPerk.TrainingTime, O, 4, 0, "훈련 시간 단축", "guild:training_time", Ranks(3, n => $"훈련 시간 −{n * 7.5f:0.#}%")), SoulBuildingKind.Training, new[] { 1, 2, 3 }),
            Needs(Node(SoulPerk.ConditionCare, O, 4, 1, "휴양 관리", "guild:rest", Ranks(2, n => $"마을 컨디션 회복 +{n * 12.5f:0.#}%")), SoulBuildingKind.Church, new[] { 2, 3 }),
            Needs(Node(SoulPerk.BoardRefresh, O, 4, 3, "의뢰 수소문", "guild:refresh", new[] { "게시판 새로고침 무료" }), SoulBuildingKind.Board, new[] { 1 }),
            Needs(Node(SoulPerk.JointSparring, O, 5, 0, "합동 대련", "guild:sparring", new[] { "대련에 두 파티 함께 출전" }, null, SoulPerk.TrainingTime), SoulBuildingKind.Training, new[] { 2 }),
            Needs(Node(SoulPerk.Renown, O, 5, 1, "명성", "guild:renown", new[] { "정예·전설 고용 후보가 길드 회관 Lv.1 일찍 등장" }), SoulBuildingKind.Guild, new[] { 5 }),
            Node(SoulPerk.AutoLoot, O, 5, 2, "장비 자동 습득", "ui:equipment", new[] { "장비 자동 습득 30%", "장비 자동 습득 60%", "장비 자동 습득 90%" }),
            // 연금술 공방 (the fifth column)
            Needs(Node(SoulPerk.ElixirCost, O, 2, 4, "영약 원가 절감", "ui:potion_mana", Ranks(2, n => $"영약 제조 비용 −{n * 10}%")), SoulBuildingKind.Alchemy, new[] { 1, 2 }),
            Needs(Node(SoulPerk.BrewMastery, O, 3, 4, "연금 숙련", "ui:buff", Ranks(2, n => $"영약 대성공 확률 +{n * 3}%")), SoulBuildingKind.Alchemy, new[] { 2, 3 }),
            Needs(Node(SoulPerk.ElixirShelf, O, 4, 4, "영약 선반", "ui:vault", new[] { "영약 보관 +2" }), SoulBuildingKind.Alchemy, new[] { 3 }),
            ByDifficulty(Node(SoulPerk.GoldGain, O, 0, 4, "금화 수집", "stat:GoldFind", Ranks(DifficultyRanks + 2, n => $"금화 획득 +{n * 10}%"), Stats((StatType.GoldFind, .1f)))),

            // 성장: mercenaries grow faster and better; what makes them stronger outright is half what it was, in among it
            ByDifficulty(Node(SoulPerk.BattleExperience, G, 0, 0, "실전 경험", "guild:experience", Ranks(DifficultyRanks + 2, n => $"경험치 획득 +{n * 10}%"), Stats((StatType.ExpGainBonus, .1f)))),
            Node(SoulPerk.MasteryBook, G, 0, 1, "몬스터 연구", "guild:mastery", Ranks(2, n => $"몬스터 숙련 획득 +{n * 12.5f:0.#}%")),
            Node(SoulPerk.GrowthCounsel, G, 0, 2, "성장 상담", "guild:counsel", Ranks(2, n => $"레벨업 다시 뽑기 비용 −{n * 25}%")),
            Node(SoulPerk.ConditionKeep, G, 0, 3, "컨디션 관리", "guild:condition", Ranks(2, n => $"탐험 중 컨디션 소모 −{n * 10}%")),
            Node(SoulPerk.Curiosity, G, 1, 0, "탐구심", "ui:kills", Ranks(2, n => $"첫 처치 경험치 +{n * 12.5f:0.#}%"), null, SoulPerk.BattleExperience),
            StatNode(SoulPerk.Strength, 1, 1, "근력", StatType.Strength),
            Node(SoulPerk.FreeReroll, G, 1, 2, "두 번째 기회", "guild:free_reroll", new[] { "레벨업마다 첫 다시 뽑기 무료" }, null, SoulPerk.GrowthCounsel),
            StatNode(SoulPerk.Vitality, 1, 3, "체력", StatType.Vitality),
            StatNode(SoulPerk.Agility, 2, 0, "민첩", StatType.Agility),
            Node(SoulPerk.StatManual, G, 2, 1, "단련 교본", "guild:manual", new[] { $"레벨업 능력치 카드 +{StatPick:0} → +{StatPick + 1:0}" }),
            StatNode(SoulPerk.Magic, 2, 2, "마력", StatType.Magic),
            StatNode(SoulPerk.Will, 2, 3, "정신력", StatType.Will),
            Node(SoulPerk.CritChance, G, 3, 0, "급소 노리기", "stat:CritChance", Ranks(2, n => $"치명타 확률 +{n}%"), Stats((StatType.CritChance, .01f)), SoulPerk.Agility),
            Node(SoulPerk.SharedLessons, G, 3, 1, "경험 공유", "guild:shared", Ranks(2, n => $"대기 용병도 원정 경험치의 {n * 7.5f:0.#}% 획득"), null, SoulPerk.StatManual),
            Node(SoulPerk.SpellStudy, G, 3, 2, "마법 연구", "stat:SpellPower", Ranks(2, n => $"마법 위력 +{n * 3}%"), Stats((StatType.SpellPower, .03f)), SoulPerk.Magic),
            Node(SoulPerk.ReactDrill, G, 3, 3, "반응 훈련", "guild:react", Ranks(2, n => $"공격 반응 확률 +{n * 2}%"), null, SoulPerk.Will),
            Node(SoulPerk.CritDamage, G, 4, 0, "결정타", "stat:CritDamage", Ranks(2, n => $"치명타 피해 +{n * 10}%"), Stats((StatType.CritDamage, .1f)), SoulPerk.CritChance),
            StatNode(SoulPerk.Luck, 4, 1, "운", StatType.Luck),
            Node(SoulPerk.Suture, G, 4, 2, "봉합술", "stat:WoundResist", Ranks(2, n => $"부상 저항 +{n * 10}%"), Stats((StatType.WoundResist, .1f))),
            Node(SoulPerk.Undying, G, 4, 3, "불굴", "stat:DeathDefy", new[] { "층마다 한 번, 쓰러질 피해를 HP 1로 버팀" }, Stats((StatType.DeathDefy, 1)), SoulPerk.ReactDrill),

        };

        public static SoulPerkDef PerkDef(SoulPerk perk) => System.Array.Find(PerkDefs, def => def.Perk == perk);
        // (연금술 공방: only once it opens or was built — AlchemyShown)
        public bool InVillage(SoulBuildingKind kind) => HasBuilding(kind) && System.Array.Exists(Data.Buildings, b => b.Kind == kind) && (kind != SoulBuildingKind.Alchemy || AlchemyShown) && (kind != SoulBuildingKind.FlagStand || FlagStandShown);

        public readonly Dictionary<SoulPerk, int> Perks = new Dictionary<SoulPerk, int>();
        public int PerkLevel(SoulPerk perk) => Perks.TryGetValue(perk, out int level) ? level : 0;

        // Why the next rank cannot be taken (null: it can).
        public string PerkBlock(SoulPerk perk)
        {
            var def = PerkDef(perk);
            int level = PerkLevel(perk);
            if (def == null || level >= PerkMax(def)) return "MAX";
            if (def.NeedLevels != null && Level(def.Building) < def.NeedLevels[level]) return $"{Building(def.Building).Name} Lv.{def.NeedLevels[level]} 필요";
            if (Level(SoulBuildingKind.Guild) < RowGuildLevel(def.Row)) return $"{Building(SoulBuildingKind.Guild).Name} Lv.{RowGuildLevel(def.Row)} 필요";
            if (def.Requires is SoulPerk need && PerkLevel(need) < FullRank(PerkDef(need))) return $"{PerkDef(need).Name} {FullRank(PerkDef(need))}/{PerkMax(PerkDef(need))} 필요";
            if (Gold < PerkCost(def, level)) return GoldShort;
            return null;
        }
        public const string GoldShort = "금화 부족";

        // The next rank's gold (-1: maxed).
        public int NextPerkCost(SoulPerk perk)
        {
            var def = PerkDef(perk);
            int level = PerkLevel(perk);
            return def == null || level >= PerkMax(def) ? -1 : PerkCost(def, level);
        }

        public bool BuyPerk(SoulPerk perk)
        {
            var def = PerkDef(perk);
            if (PerkBlock(perk) != null || !Spend(PerkCost(def, PerkLevel(perk)))) return false;
            Perks[perk] = PerkLevel(perk) + 1;
            ApplyGuildStats();
            if (perk == SoulPerk.PartyCount) SyncParties();
            if (perk == SoulPerk.Contacts || perk == SoulPerk.Renown) RefreshOffers();
            Changed($"길드 특성: {def.Name} {PerkLevel(perk)}/{PerkMax(def)} — {def.Effects[PerkLevel(perk) - 1]}");
            return true;
        }

        // 초기화 (cheat window only): every rank but the seats' and parties' goes, its gold back; provisions over the new
        // limit go back to the store.
        public bool ResetPerks()
        {
            int refund = 0;
            foreach (var def in PerkDefs)
                if (!def.Kept) for (int r = 0; r < PerkLevel(def.Perk); r++) refund += PerkCost(def, r);
            if (refund == 0) return false;
            foreach (var def in PerkDefs) if (!def.Kept) Perks.Remove(def.Perk);
            Wallet.Add(eItem.Gold, refund);
            ApplyGuildStats();
            foreach (var party in Parties)
                if (!IsAway(party) && party.LastCarry.Count > CarryKinds) SetCarry(party, new List<SoulCarry>(party.LastCarry));
            RefreshOffers();
            Changed("길드 특성을 초기화했습니다");
            return true;
        }

        // ── effects ──────────────────────────────────────────────

        // 파티 정원 (3 → 5 seats, both at guild Lv.1) and 파티 편성 (1 → 6 parties, one a guild level): the 운영 tree's first row.
        public int PartySize => Mathf.Min(MaxParty, 3 + PerkLevel(SoulPerk.PartySize));
        public int PartyLimit => Mathf.Min(MaxParties, StartingParties + PerkLevel(SoulPerk.PartyCount));

        public int CarryLimit => CarryPerKind; // 3 of a kind (the 준비물 가방 is gone)
        public float SupplyDiscount => 1 - .05f * PerkLevel(SoulPerk.ShopDiscount);
        public float TrainingCostScale => 1 - .1f * PerkLevel(SoulPerk.TrainingCost);
        public float TrainingTimeScale => 1 - .075f * PerkLevel(SoulPerk.TrainingTime);
        public float RerollScale => 1 - .25f * PerkLevel(SoulPerk.GrowthCounsel);
        public bool FirstRerollFree => PerkLevel(SoulPerk.FreeReroll) > 0;
        public float StatCard => StatPick + PerkLevel(SoulPerk.StatManual);
        public float ChurchDiscount => 1 - .1f * PerkLevel(SoulPerk.ChurchPatron);
        public float ConditionRestScale => 1 + .125f * PerkLevel(SoulPerk.ConditionCare);
        public float ConditionSpendScale => (1 - .1f * PerkLevel(SoulPerk.ConditionKeep)) * (1 - FlagConditionCut);
        public float SharedLessons => .075f * PerkLevel(SoulPerk.SharedLessons);
        public int ExtraOffers => PerkLevel(SoulPerk.Contacts) * OffersPer;
        public int HireGuildLevel => Level(SoulBuildingKind.Guild) + (PerkLevel(SoulPerk.Renown) > 0 ? 1 : 0);
        public int ExtraQuestSlots => PerkLevel(SoulPerk.QuestSlot);
        public int BoardRerollPrice => PerkLevel(SoulPerk.BoardRefresh) > 0 ? 0 : BoardRerollCost;

        public SoulExpeditionPerks ExpeditionPerks() => new SoulExpeditionPerks
        {
            PotionPower = 1 + .1f * PerkLevel(SoulPerk.PotionPower),
            ConditionSpend = ConditionSpendScale,
            ScrollDuration = 1 + .2f * PerkLevel(SoulPerk.ScrollScribe),
            CampRelief = PerkLevel(SoulPerk.CampMastery) >= 1 ? 1.125f : 1,
            CampWounds = PerkLevel(SoulPerk.CampMastery) >= 2 ? 2 : 1,
            FirstKillScale = 1 + .125f * PerkLevel(SoulPerk.Curiosity),
            FreeStones = PerkLevel(SoulPerk.SoulStones),
            FreeKits = PerkLevel(SoulPerk.CampSupply),
            AntidoteWard = PerkLevel(SoulPerk.AntidoteWard) > 0,
            RevealExits = PerkLevel(SoulPerk.ExitMap) > 0,
            AutoObjects = PerkLevel(SoulPerk.AutoObjects) > 0,
            AutoLoot = AutoLootShare[Mathf.Clamp(PerkLevel(SoulPerk.AutoLoot), 0, AutoLootShare.Length - 1)],
        };

        // 장비 자동 습득 by rank (0: every find falls to the floor)
        public static readonly float[] AutoLootShare = { 0, .3f, .6f, .9f };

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
            var flags = FlagStats(); // 길드 깃발: what the raised flags give
            float react = .02f * PerkLevel(SoulPerk.ReactDrill) + FlagReact, fatigue = .04f * PerkLevel(SoulPerk.Endurance) + FlagFatigue, mastery = .125f * PerkLevel(SoulPerk.MasteryBook);
            void Apply(SoulMercenary hero)
            {
                if (bonuses.Length > 0) hero.Buffs[GuildStatsKey] = bonuses; else hero.Buffs.Remove(GuildStatsKey);
                if (flags.Length > 0) hero.Buffs[FlagsKey] = flags; else hero.Buffs.Remove(FlagsKey);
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
