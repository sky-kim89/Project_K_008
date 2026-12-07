using System.Collections.Generic;
using UnityEngine;

namespace SoulMercenaries
{
    // Where a flag comes from. Merchant and TokenShop flags are only ever sold (떠돌이 상인 / 토너먼트 상점).
    public enum SoulFlagSource { Boss, Wave, Tournament, Feat, Guild, Merchant, TokenShop }

    // One flag (길드 깃발): won once a company (no repeats, no stars), raised on the flag stand for a modest effect on
    // every mercenary. Stats go on each mercenary as the "flags" buff; React / Fatigue / ConditionCut ride the guild's own
    // hooks (SoulCampaign.ApplyGuildStats, ConditionSpendScale).
    public sealed class SoulFlagDef
    {
        public string Id, Name, Icon;     // Icon: the emblem (an icon key)
        public int Grade;                 // 0 동 · 1 은 · 2 금 · 3 전설
        public SoulFlagSource Source;
        public int Goal;                  // Boss: the floor · Wave: waves held (0 = half the waves) · Tournament: the league ·
                                          // Feat: the count · Guild: the guild level · shops: the price (gold / tokens)
        public string Counter;            // Feat: the company's counter (SoulCampaign.Feats)
        public string Condition;          // how it is won (shown before it is)
        public SoulStatBonus[] Stats = System.Array.Empty<SoulStatBonus>();
        public float React, Fatigue, ConditionCut;
    }

    public static class SoulFlags
    {
        public static readonly string[] GradeNames = { "동", "은", "금", "전설" };
        public static readonly Color[] GradeColors =
        {
            new Color(.80f, .52f, .30f), new Color(.78f, .82f, .88f), new Color(1f, .80f, .30f), new Color(.82f, .45f, 1f),
        };
        public static Color GradeColor(SoulFlagDef def) => GradeColors[Mathf.Clamp(def.Grade, 0, 3)];
        public static string GradeName(SoulFlagDef def) => GradeNames[Mathf.Clamp(def.Grade, 0, 3)];

        static readonly StatType[] Main = { StatType.Strength, StatType.Vitality, StatType.Agility, StatType.Magic, StatType.Will, StatType.Luck };

        static SoulStatBonus[] S(params (StatType stat, float value)[] list)
        {
            var bonuses = new SoulStatBonus[list.Length];
            for (int i = 0; i < list.Length; i++) bonuses[i] = new SoulStatBonus { Stat = list[i].stat, Value = list[i].value };
            return bonuses;
        }

        static SoulStatBonus[] AllMain(float value)
        {
            var bonuses = new SoulStatBonus[Main.Length];
            for (int i = 0; i < Main.Length; i++) bonuses[i] = new SoulStatBonus { Stat = Main[i], Value = value };
            return bonuses;
        }

        static SoulFlagDef F(string id, string name, int grade, SoulFlagSource source, int goal, string condition, string icon, SoulStatBonus[] stats = null, string counter = null)
            => new SoulFlagDef { Id = id, Name = name, Grade = grade, Source = source, Goal = goal, Condition = condition, Icon = icon, Stats = stats ?? System.Array.Empty<SoulStatBonus>(), Counter = counter };

        const SoulFlagSource B = SoulFlagSource.Boss, W = SoulFlagSource.Wave, T = SoulFlagSource.Tournament, A = SoulFlagSource.Feat,
            G = SoulFlagSource.Guild, M = SoulFlagSource.Merchant, K = SoulFlagSource.TokenShop;

        // Feat counters (SoulCampaign.Feats): this company only.
        public const string Kills = "kills", Elites = "elites", Hit = "hit", Flawless = "flawless", Souls = "souls",
            Legend = "legend", Hidden = "hidden", Fallen = "fallen", Brothers = "brothers";

        public static readonly SoulFlagDef[] All =
        {
            // 층 보스: the first time the floor's boss falls in the dungeon
            F("crystal", "결정의 깃발", 0, B, 1, "1층 보스 결정 골렘 처치", "stat:PhysicalResist", S((StatType.PhysicalResist, .03f))),
            F("swamp", "늪의 깃발", 0, B, 2, "2층 보스 늪의 군주 처치", "stat:PoisonResist", S((StatType.PoisonResist, .1f), (StatType.BleedResist, .1f), (StatType.BurnResist, .1f))),
            F("ruins", "수호자의 깃발", 1, B, 3, "3층 보스 유적 수호자 처치", "stat:MagicResist", S((StatType.MagicResist, .03f))),
            F("lake", "물결의 깃발", 1, B, 4, "4층 보스 호수의 주인 처치", "stat:PotionPower", S((StatType.PotionPower, .1f))),
            F("crater", "불꽃의 깃발", 1, B, 5, "5층 보스 화구의 아귀 처치", "stat:CritChance", S((StatType.CritChance, .02f))),
            F("bone", "뼈의 깃발", 2, B, 6, "6층 보스 납골 거신 처치", "stat:WoundMend", S((StatType.WoundResist, .1f))),
            F("devour", "포식의 깃발", 2, B, 7, "7층 보스 성환의 포식자 처치", "stat:LifeSteal", S((StatType.LifeSteal, .02f))),
            F("dragon", "고룡의 깃발", 2, B, 8, "8층 보스 심연의 고룡 처치", "stat:EliteDamage", S((StatType.EliteDamage, .06f))),
            new SoulFlagDef { Id = "ferry", Name = "사공의 깃발", Grade = 3, Source = B, Goal = 9, Condition = "9층 보스 망각의 사공 처치", Icon = "stat:TirelessWalk", Fatigue = .1f },
            F("crown", "칠흑의 왕관", 3, B, 10, "10층 보스 칠흑의 제왕 처치", "stat:Strength", AllMain(2)),

            // 마을 방어
            F("watch", "수비대의 깃발", 0, W, 1, "첫 웨이브 격퇴", "stat:Thorns", S((StatType.Thorns, .05f))),
            F("rampart", "성벽의 깃발", 1, W, 0, "웨이브 절반 격퇴", "stat:Vitality", S((StatType.Vitality, 3))),

            // 토너먼트: a league won
            F("duel", "결투의 깃발", 0, T, 1, "실버 리그 우승", "stat:ExecuteBonus", S((StatType.ExecuteBonus, .08f))),
            new SoulFlagDef { Id = "arena", Name = "투기장의 깃발", Grade = 1, Source = T, Goal = 2, Condition = "골드 리그 우승", Icon = "stat:Evasion", React = .03f },
            F("hero", "영웅의 깃발", 2, T, 4, "마스터 리그 우승", "ui:cooldown", S((StatType.SkillCooldownReduce, .04f))),
            F("champion", "챔피언의 깃발", 3, T, 5, "챔피언 리그 우승", "ui:trophy", S((StatType.Strength, 3), (StatType.Agility, 3), (StatType.Magic, 3))),

            // 이번 용병단의 공적
            F("hunter", "사냥꾼의 깃발", 0, A, 2000, "몬스터 2,000마리 처치", "stat:KillStamina", S((StatType.KillStamina, .03f)), Kills),
            F("elite", "정예 사냥의 깃발", 0, A, 50, "정예 몬스터 50마리 처치", "ui:kills", S((StatType.EliteDamage, .04f)), Elites),
            F("blow", "일격의 깃발", 1, A, 5000, "한 번에 피해 5,000", "stat:CritDamage", S((StatType.CritDamage, .1f)), Hit),
            F("flawless", "무혈의 깃발", 1, A, 3, "5층 이상에서 아무도 쓰러지지 않고 3번 귀환", "stat:Durability", S((StatType.Durability, 3)), Flawless),
            F("soul", "영혼의 깃발", 1, A, 50, "영혼 50개 획득", "stat:SoulFind", S((StatType.SoulFind, .08f)), Souls),
            F("treasure", "보물의 깃발", 2, A, 1, "전설 등급 장비 발견", "stat:LootFind", S((StatType.LootFind, .06f)), Legend),
            new SoulFlagDef { Id = "secret", Name = "비밀의 깃발", Grade = 2, Source = A, Goal = 10, Counter = Hidden, Condition = "숨은 스테이지 10곳 발견", Icon = "ui:map", Fatigue = .05f },
            F("memorial", "추모의 깃발", 1, A, 1, "동료가 처음으로 쓰러짐", "stat:LowHpDamage", S((StatType.LowHpDamage, .1f)), Fallen),
            F("brothers", "형제의 깃발", 1, A, 1, "한 파티 전원 Lv.15", "stat:Will", S((StatType.Will, 3), (StatType.Vitality, 2)), Brothers),

            // 길드 레벨
            F("crest", "길드 문장 깃발", 2, G, 10, "길드 Lv.10 달성", "guild:experience", S((StatType.ExpGainBonus, .05f))),
            F("legend", "전설의 용병단 깃발", 3, G, 20, "길드 Lv.20 달성", "guild:renown", AllMain(3)),

            // 떠돌이 상인에서만 (금화, 길드 Lv.10부터)
            F("pilgrim", "순례자의 깃발", 1, M, 12000, "떠돌이 상인", "stat:BuffDuration", S((StatType.BuffDuration, .15f))),
            F("sage", "현자의 깃발", 1, M, 12000, "떠돌이 상인", "stat:SpellPower", S((StatType.SpellPower, .04f))),
            new SoulFlagDef { Id = "caravan", Name = "대상단의 깃발", Grade = 2, Source = M, Goal = 18000, Condition = "떠돌이 상인", Icon = "guild:condition", ConditionCut = .15f },
            F("warlord", "용병왕의 깃발", 2, M, 18000, "떠돌이 상인", "status:Weaken", S((StatType.AfflictedDamage, .08f))),

            // 토너먼트 상점에서만 (토큰)
            F("gladiator", "검투사의 깃발", 1, K, 20, "토너먼트 상점", "stat:CrowdFury", S((StatType.CrowdFury, .05f))),
            F("unyielding", "불굴의 깃발", 1, K, 20, "토너먼트 상점", "stat:DownResist", S((StatType.DownResist, .08f), (StatType.KnockbackResist, .1f))),
            F("royal", "왕실 후원의 깃발", 2, K, 30, "토너먼트 상점", "stat:ManaRegenRate", S((StatType.ManaRegenRate, .1f))),
        };

        public static SoulFlagDef Get(string id) => string.IsNullOrEmpty(id) ? null : System.Array.Find(All, f => f.Id == id);

        public static bool Sold(SoulFlagDef def) => def.Source == SoulFlagSource.Merchant || def.Source == SoulFlagSource.TokenShop;

        // What it does, a line each (upper stats by the rules' names): "치명타 확률 +2%".
        public static List<string> EffectLines(SoulFlagDef def, SoulStatRules rules)
        {
            var lines = new List<string>();
            if (def.Stats.Length == Main.Length && System.Array.TrueForAll(Main, s => System.Array.Exists(def.Stats, b => b.Stat == s)))
                lines.Add($"모든 주요 능력치 +{def.Stats[0].Value:0}");
            else
                foreach (var bonus in def.Stats) lines.Add($"{SoulDescribe.StatName(rules, bonus.Stat)} {SoulDescribe.FineSigned(bonus.Stat, bonus.Value)}");
            if (def.React > 0) lines.Add($"공격 반응 확률 +{def.React * 100:0.#}%");
            if (def.Fatigue > 0) lines.Add($"던전 피로 누적 −{def.Fatigue * 100:0.#}%");
            if (def.ConditionCut > 0) lines.Add($"탐험 중 컨디션 소모 −{def.ConditionCut * 100:0.#}%");
            return lines;
        }

        public static string EffectText(SoulFlagDef def, SoulStatRules rules) => string.Join(" · ", EffectLines(def, rules));

        public static string PriceText(SoulFlagDef def) => def.Source == SoulFlagSource.TokenShop ? $"토큰 {def.Goal}" : $"{def.Goal:N0} 금화";
    }

    // 깃발대: the flags this company has won and the ones raised. The 깃발대 is a building on the village's north edge:
    // its level is how many stands are open (Lv.1 free, the rest bought with gold once the guild's level allows —
    // GuildLevelForBuilding). Flags belong to the company: a new one starts bare.
    public sealed partial class SoulCampaign
    {
        public const int FlagSlots = 5;
        public const string FlagsKey = "flags";
        // the merchant brings a flag from this guild level, now and then
        public const int MerchantFlagGuildLevel = 10;
        public const float MerchantFlagChance = .35f, ShopFlagChance = .35f;

        public readonly List<string> FlagsOwned = new List<string>();             // saved, in the order won
        public readonly string[] FlagsRaised = new string[FlagSlots];             // saved (null: an empty stand)
        public int FlagSlotsOpen => Mathf.Clamp(Level(SoulBuildingKind.FlagStand), 0, FlagSlots);
        public readonly Dictionary<string, long> Feats = new Dictionary<string, long>(); // saved: the company's counters
        public readonly HashSet<int> BossFloors = new HashSet<int>();             // saved: floors whose boss fell in the dungeon
        public readonly HashSet<int> LeaguesWon = new HashSet<int>();             // saved: tournament leagues won

        public bool HasFlag(string id) => FlagsOwned.Contains(id);
        public bool IsRaised(string id) => System.Array.IndexOf(FlagsRaised, id) >= 0;
        public long Feat(string key) => Feats.TryGetValue(key, out long value) ? value : 0;

        void AddFeat(string key, long amount) { if (amount > 0) Feats[key] = Feat(key) + amount; }
        void MaxFeat(string key, long value) { if (value > Feat(key)) Feats[key] = value; }

        // ── the stands ──

        // The guild level a stand opens at (it is bought with the building's next level).
        public static int FlagSlotGuildLevel(int slot) => Mathf.Max(1, GuildLevelToReach(SoulBuildingKind.FlagStand, slot + 1));

        // Owned flags not on a stand while a stand stands empty (the village tag).
        public int FlagsToRaise => FreeFlagSlot() < 0 ? 0 : FlagsOwned.FindAll(id => !IsRaised(id)).Count;

        public string RaiseBlock(string id, int slot)
        {
            if (!HasFlag(id)) return "아직 얻지 못한 깃발입니다";
            if (IsRaised(id)) return "이미 세운 깃발입니다";
            if (slot < 0 || slot >= FlagSlotsOpen) return "열린 칸이 없습니다";
            return null;
        }

        // Into the given stand (what stood there comes down).
        public bool RaiseFlag(string id, int slot)
        {
            if (RaiseBlock(id, slot) != null) return false;
            FlagsRaised[slot] = id;
            ApplyGuildStats();
            Changed($"{SoulFlags.Get(id).Name}을 세웠습니다");
            return true;
        }

        public bool LowerFlag(int slot)
        {
            if (slot < 0 || slot >= FlagSlots || FlagsRaised[slot] == null) return false;
            FlagsRaised[slot] = null;
            ApplyGuildStats();
            Changed();
            return true;
        }

        // The first open stand with nothing on it (-1: none).
        public int FreeFlagSlot()
        {
            for (int i = 0; i < FlagSlotsOpen; i++) if (FlagsRaised[i] == null) return i;
            return -1;
        }

        // ── winning one ──

        // Into the company's flags — never raised by itself (the player raises it; a tutorial will show how).
        // The news, or null when it was had already.
        string GainFlag(SoulFlagDef def)
        {
            if (def == null || HasFlag(def.Id)) return null;
            FlagsOwned.Add(def.Id);
            return $"{def.Name} 획득 ({def.Condition})";
        }

        public bool Earned(SoulFlagDef def)
        {
            switch (def.Source)
            {
                case SoulFlagSource.Boss: return BossFloors.Contains(def.Goal);
                case SoulFlagSource.Wave: return WavesCleared >= (def.Goal > 0 ? def.Goal : Mathf.Max(1, WaveCount / 2));
                case SoulFlagSource.Tournament: return LeaguesWon.Contains(def.Goal);
                case SoulFlagSource.Feat: return Feat(def.Counter) >= def.Goal;
                case SoulFlagSource.Guild: return GuildLevel >= def.Goal;
                default: return false; // (bought, not earned)
            }
        }

        // Every flag the company has now earned and not had yet: the news (Changed and Return call it).
        List<string> NoteFlags()
        {
            List<string> news = null;
            if (Parties.Exists(p => p.Members.Count >= PartySize && p.Members.TrueForAll(h => h.ShownLevel >= 15))) MaxFeat(SoulFlags.Brothers, 1);
            foreach (var def in SoulFlags.All)
            {
                if (SoulFlags.Sold(def) || HasFlag(def.Id) || !Earned(def)) continue;
                (news ??= new List<string>()).Add(GainFlag(def));
            }
            return news;
        }

        // A party home: what it did, into the company's counters (as SoulHall.Trip does for the hall).
        void CountFeats(SoulExpedition trip, SoulTripReport report)
        {
            var session = trip.Session;
            if (session == null || report == null) return;
            bool dungeon = trip.Wave <= 0 && !trip.Challenge;
            int kills = 0, down = 0;
            foreach (var member in report.Heroes) { kills += member.Kills; if (!member.Alive) down++; }
            AddFeat(SoulFlags.Kills, kills);
            AddFeat(SoulFlags.Elites, session.ElitesDefeated);
            AddFeat(SoulFlags.Souls, session.Vault.Count + session.Tally.Absorbed.Count);
            AddFeat(SoulFlags.Hidden, session.HiddenFound);
            AddFeat(SoulFlags.Fallen, down);
            foreach (var item in session.Tally.Items) if (item.Grade >= SoulItemRules.MaxGrade) MaxFeat(SoulFlags.Legend, 1);
            foreach (var member in report.Heroes)
            {
                var hero = trip.Party.Find(h => h.Id == member.Id);
                if (hero != null) MaxFeat(SoulFlags.Hit, (long)session.Tally.For(hero).BestHit);
            }
            if (dungeon && down == 0 && session.Floor >= 5 && report.Heroes.Count > 0) AddFeat(SoulFlags.Flawless, 1);
            if (dungeon) foreach (int floor in session.GuardianFloors) BossFloors.Add(floor);
        }

        // ── what the raised flags give ──

        IEnumerable<SoulFlagDef> RaisedFlags()
        {
            foreach (var id in FlagsRaised) { var def = SoulFlags.Get(id); if (def != null) yield return def; }
        }

        public SoulStatBonus[] FlagStats()
        {
            var sums = new Dictionary<StatType, float>();
            foreach (var def in RaisedFlags())
                foreach (var bonus in def.Stats) { sums.TryGetValue(bonus.Stat, out float had); sums[bonus.Stat] = had + bonus.Value; }
            var list = new List<SoulStatBonus>();
            foreach (var e in sums) list.Add(new SoulStatBonus { Stat = e.Key, Value = e.Value });
            return list.ToArray();
        }

        public float FlagReact { get { float sum = 0; foreach (var def in RaisedFlags()) sum += def.React; return sum; } }
        public float FlagFatigue { get { float sum = 0; foreach (var def in RaisedFlags()) sum += def.Fatigue; return sum; } }
        public float FlagConditionCut { get { float sum = 0; foreach (var def in RaisedFlags()) sum += def.ConditionCut; return sum; } }

        // ── sold flags ──

        List<SoulFlagDef> FlagsForSale(SoulFlagSource source, IEnumerable<SoulFlagDef> shelved)
        {
            var list = new List<SoulFlagDef>();
            foreach (var def in SoulFlags.All)
                if (def.Source == source && !HasFlag(def.Id)) list.Add(def);
            foreach (var def in shelved) list.Remove(def);
            return list;
        }

        // The merchant's flag, now and then, once the guild is big enough (in place of a supply).
        SoulMerchantOffer MerchantFlag()
        {
            if (GuildLevel < MerchantFlagGuildLevel || random.NextDouble() >= MerchantFlagChance) return null;
            var shelved = new List<SoulFlagDef>();
            foreach (var offer in MerchantStock) if (offer.Flag != null) shelved.Add(offer.Flag);
            var pool = FlagsForSale(SoulFlagSource.Merchant, shelved);
            if (pool.Count == 0) return null;
            var def = pool[random.Next(pool.Count)];
            return new SoulMerchantOffer { Flag = def, Price = def.Goal };
        }

        // The tournament shop's flag, now and then (one of the day's goods).
        SoulTournamentOffer ShopFlag()
        {
            if (random.NextDouble() >= ShopFlagChance) return null;
            var shelved = new List<SoulFlagDef>();
            foreach (var offer in TournamentShop) if (offer.Flag != null) shelved.Add(offer.Flag);
            var pool = FlagsForSale(SoulFlagSource.TokenShop, shelved);
            if (pool.Count == 0) return null;
            var def = pool[random.Next(pool.Count)];
            return new SoulTournamentOffer { Kind = SoulTournamentWare.Flag, Flag = def, Price = def.Goal };
        }

        // A flag paid for: the company's (raised by the player, like any other).
        string BuyFlag(SoulFlagDef def) => GainFlag(def);
    }
}
