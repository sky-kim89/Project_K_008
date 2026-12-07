using System;
using System.Collections.Generic;
using UnityEngine;

namespace SoulMercenaries
{
    public enum SoulBrewOutcome { Fail, Success, Great }

    // One attempt at a new elixir: a random main stat and how it went (every outcome raises the stat, a 실패 barely).
    [Serializable]
    public sealed class SoulBrewRoll
    {
        public StatType Stat;
        public SoulBrewOutcome Outcome;
    }

    // An elixir of the alchemy workshop (연금술 공방). Made once by gambling — up to MaxTries attempts, each a random main
    // stat rising by its outcome, stoppable at any time — then brewed again and again: a bottle is one party's dose
    // (팀 버프), every member gets the stats for the whole trip. A bottle costs more the more attempts it took, a 대성공
    // much more (SoulBrewing.DoseCost).
    [Serializable]
    public sealed class SoulElixirRecipe
    {
        public int Serial;
        public List<SoulBrewRoll> Rolls = new List<SoulBrewRoll>();
        public bool Done;  // finished (no more attempts): brewable
        public int Stock;  // bottles brewed, waiting for a party
        // 등급 보너스: rolled when it is finished, at random from SoulBrewing's pool — more and stronger the higher its grade.
        public List<SoulStatBonus> Extras = new List<SoulStatBonus>();
        public string Legend; // 전설 전용 option's name (its stats lead Extras), or empty
        public SoulBrewing.Legend LegendOption => SoulBrewing.FindLegend(Legend);
        // Extras that are not the legend's own.
        public List<SoulStatBonus> PlainExtras
        {
            get
            {
                var list = new List<SoulStatBonus>(Extras ?? new List<SoulStatBonus>());
                var legend = LegendOption;
                if (legend != null) list.RemoveRange(0, Mathf.Min(list.Count, legend.Stats.Length));
                return list;
            }
        }

        public int Tries => Rolls.Count;
        public int Count(SoulBrewOutcome outcome) => Rolls.FindAll(r => r.Outcome == outcome).Count;
        public int StatOf(StatType stat) { int sum = 0; foreach (var roll in Rolls) if (roll.Stat == stat) sum += SoulBrewing.Gain(roll.Outcome); return sum; }
        public int TotalStats { get { int sum = 0; foreach (var roll in Rolls) sum += SoulBrewing.Gain(roll.Outcome); return sum; } }
        public int DoseCost => SoulBrewing.DoseCost(this);
        public SoulBrewRoll Last => Rolls.Count > 0 ? Rolls[Rolls.Count - 1] : null;
        // Its grade, like gear (조잡한 … 전설의), from how the attempts went (SoulBrewing.GradeOf).
        public int Score { get { int sum = 0; foreach (var roll in Rolls) sum += SoulBrewing.Points(roll.Outcome); return sum; } }
        public int Grade => SoulBrewing.GradeOf(Score);
        public string GradeName => SoulItemRules.GradeName(Grade);
        public Color GradeColor => SoulItemRules.GradeColor(Grade);
        // Its picture: the strongest stat's icon.
        public StatType TopStat
        {
            get
            {
                var top = SoulBrewing.Stats[0];
                foreach (var stat in SoulBrewing.Stats) if (StatOf(stat) > StatOf(top)) top = stat;
                return top;
            }
        }

        public SoulStatBonus[] Bonuses()
        {
            var list = new List<SoulStatBonus>();
            foreach (var stat in SoulBrewing.Stats) { int value = StatOf(stat); if (value > 0) list.Add(new SoulStatBonus { Stat = stat, Value = value }); }
            if (Extras != null) list.AddRange(Extras);
            return list.ToArray();
        }

        // Its grade and its two strongest stats: "정교한 근력·민첩 영약 #3".
        public string Name
        {
            get
            {
                var stats = new List<StatType>(SoulBrewing.Stats);
                stats.RemoveAll(s => StatOf(s) <= 0);
                stats.Sort((a, b) => StatOf(b).CompareTo(StatOf(a)));
                if (stats.Count > 2) stats.RemoveRange(2, stats.Count - 2);
                if (stats.Count == 0) return $"빈 영약 #{Serial}";
                return $"{GradeName} {string.Join("·", stats.ConvertAll(SoulBrewing.StatName))} 영약 #{Serial}";
            }
        }

        // "근력 +9 · 민첩 +4" (strongest first).
        public string StatText()
        {
            var stats = new List<StatType>(SoulBrewing.Stats);
            stats.RemoveAll(s => StatOf(s) <= 0);
            stats.Sort((a, b) => StatOf(b).CompareTo(StatOf(a)));
            return stats.Count == 0 ? "-" : string.Join(" · ", stats.ConvertAll(s => $"{SoulBrewing.StatName(s)} +{StatOf(s)}"));
        }
    }

    public static class SoulBrewing
    {
        public static readonly StatType[] Stats = { StatType.Strength, StatType.Vitality, StatType.Agility, StatType.Magic, StatType.Will, StatType.Luck };
        static readonly string[] Names = { "근력", "체력", "민첩", "마력", "정신력", "운" };
        public static string StatName(StatType stat) { int i = Array.IndexOf(Stats, stat); return i >= 0 ? Names[i] : stat.ToString(); }

        // The odds of an attempt and what each outcome adds to its stat (실패 still a little).
        public const float GreatChance = .12f, SuccessChance = .50f;
        static readonly int[] Gains = { 1, 3, 6 };          // 실패 · 성공 · 대성공
        public static int Gain(SoulBrewOutcome outcome) => Gains[(int)outcome];

        // Grade (1 조잡한 … 6 전설의, SoulItemRules' names and colours): 대성공 +3, 성공 +1, 실패 −1 points, graded at
        // GradeScores. With 10 attempts about 18/16/37/14/13/3% land on each grade; 6 attempts can just reach 전설의.
        static readonly int[] PointsBy = { -1, 1, 3 };      // 실패 · 성공 · 대성공
        static readonly int[] GradeScores = { 1, 4, 7, 10, 14 }; // the score each grade from 평범한 up needs
        public static int Points(SoulBrewOutcome outcome) => PointsBy[(int)outcome];
        public static int GradeOf(int score) { int grade = 1; foreach (int need in GradeScores) if (score >= need) grade++; return grade; }

        // 등급 보너스: on finishing, ONE effect (user 2026-12-07: one option, its size set by the grade) drawn from the pool
        // (the common ones three times as likely as the odd ones) at its base × ExtraScales[grade]; a 전설의 elixir gets one
        // of the Legends instead (fixed).
        static readonly float[] ExtraScales = { .5f, .75f, 1f, 1.25f, 1.6f, 2f };
        public static float ExtraScale(int grade) => ExtraScales[Mathf.Clamp(grade, 1, ExtraScales.Length) - 1];
        const int CommonWeight = 3, OddWeight = 1;
        struct Extra { public StatType Stat; public float Value; public int Weight; }
        static Extra C(StatType stat, float value) => new Extra { Stat = stat, Value = value, Weight = CommonWeight };
        static Extra O(StatType stat, float value) => new Extra { Stat = stat, Value = value, Weight = OddWeight };
        static readonly Extra[] ExtraPool =
        {
            // common
            C(StatType.ExpGainBonus, .08f), C(StatType.GoldFind, .08f), C(StatType.LootFind, .08f), C(StatType.SoulFind, .08f),
            C(StatType.LifeSteal, .03f), C(StatType.CritChance, .04f), C(StatType.PhysicalResist, .04f), C(StatType.MagicResist, .04f),
            C(StatType.SpellPower, .06f), C(StatType.SkillCooldownReduce, .04f), C(StatType.CritDamage, .1f), C(StatType.ActionSpeed, .04f),
            C(StatType.MaxHp, 20), C(StatType.MaxMp, 12), C(StatType.EliteDamage, .06f), C(StatType.DownResist, .08f),
            C(StatType.WoundResist, .1f), C(StatType.PotionPower, .15f), C(StatType.BuffDuration, .1f), C(StatType.KillStamina, .03f),
            C(StatType.KillMana, .03f),
            // odd ones: good only now and then
            O(StatType.HolyBane, .12f), O(StatType.DarkSight, 1), O(StatType.TirelessWalk, .15f), O(StatType.LowHpDamage, .12f),
            O(StatType.ExecuteBonus, .1f), O(StatType.AfflictedDamage, .08f), O(StatType.Thorns, .08f), O(StatType.SpellReflect, .06f),
            O(StatType.KnockbackResist, .1f),
            O(StatType.FireResist, .1f), O(StatType.ColdResist, .1f), O(StatType.LightningResist, .1f), O(StatType.EarthResist, .1f),
            O(StatType.WindResist, .1f), O(StatType.ToxicResist, .1f),
            O(StatType.BleedResist, .1f), O(StatType.PoisonResist, .1f), O(StatType.BurnResist, .1f), O(StatType.FearResist, .1f),
            O(StatType.StunResist, .1f),
        };

        // 전설 전용: a name, what it does in a line, its stats (fixed).
        public sealed class Legend
        {
            public string Name, Text;
            public SoulStatBonus[] Stats;
        }
        static SoulStatBonus B(StatType stat, float value) => new SoulStatBonus { Stat = stat, Value = value };
        public static readonly Legend[] Legends =
        {
            new Legend { Name = "불사", Text = "층마다 한 번 쓰러질 피해를 버티고, 8초간 행동 속도 +30% · 흡혈 15%", Stats = new[] { B(StatType.DeathDefy, 1), B(StatType.DefyRage, 8) } },
            new Legend { Name = "연격", Text = "물리 공격이 15% 확률로 두 번 들어감", Stats = new[] { B(StatType.DoubleHit, .15f) } },
            new Legend { Name = "무한 영창", Text = "스킬을 15% 확률로 소모 없이 사용", Stats = new[] { B(StatType.FreeSkillChance, .15f) } },
            new Legend { Name = "파쇄", Text = "대상의 방어를 20% 무시", Stats = new[] { B(StatType.ArmorShred, .2f) } },
            new Legend { Name = "마나의 방패", Text = "받는 피해의 25%를 MP가 대신 막음", Stats = new[] { B(StatType.ManaShield, .25f) } },
            new Legend { Name = "심연의 저주", Text = "거는 상태이상이 한 단계 강해짐", Stats = new[] { B(StatType.StatusGrade, 1) } },
            new Legend { Name = "필살", Text = "치명타 확률 +10% · 치명타 피해 +30%", Stats = new[] { B(StatType.CritChance, .1f), B(StatType.CritDamage, .3f) } },
            new Legend { Name = "풍요", Text = "경험치 획득 +30% · 금화 획득 +30%", Stats = new[] { B(StatType.ExpGainBonus, .3f), B(StatType.GoldFind, .3f) } },
        };
        public const int LegendGrade = 6;
        public static Legend FindLegend(string name) => string.IsNullOrEmpty(name) ? null : Array.Find(Legends, l => l.Name == name);

        public static int ExtraCount(int grade) => 1;

        // The grade bonuses of a new elixir; legend: the 전설 전용 picked (its stats lead the list), or null.
        public static List<SoulStatBonus> RollExtras(System.Random random, int grade, out string legend)
        {
            var picked = new List<SoulStatBonus>();
            legend = null;
            int count = ExtraCount(grade);
            if (grade >= LegendGrade)
            {
                var chosen = Legends[random.Next(Legends.Length)];
                legend = chosen.Name;
                picked.AddRange(chosen.Stats);
                count--;
            }
            var pool = new List<Extra>(Array.FindAll(ExtraPool, e => !picked.Exists(p => p.Stat == e.Stat)));
            float scale = ExtraScales[Mathf.Clamp(grade, 1, ExtraScales.Length) - 1];
            for (; count > 0 && pool.Count > 0; count--)
            {
                int total = 0;
                foreach (var e in pool) total += e.Weight;
                int roll = random.Next(total), at = 0;
                while (roll >= pool[at].Weight) roll -= pool[at++].Weight;
                var extra = pool[at];
                pool.RemoveAt(at);
                picked.Add(new SoulStatBonus { Stat = extra.Stat, Value = Scaled(extra, scale) });
            }
            return picked;
        }

        // A share to a whole percent, a flat amount to a whole number; a switch (어둠 시야) stays on.
        static float Scaled(Extra extra, float scale)
        {
            if (extra.Stat == StatType.DarkSight) return 1;
            bool share = SoulDescribe.IsRatio(extra.Stat) || extra.Stat == StatType.ActionSpeed;
            return share ? Mathf.Max(.01f, Mathf.Round(extra.Value * scale * 100) / 100f) : Mathf.Max(1, Mathf.Round(extra.Value * scale));
        }

        // "흡혈 +3%", "최대 HP +20", "어둠 시야 (어두운 층 치명타·명중 ↑)".
        public static string ExtraText(SoulStatBonus bonus)
        {
            switch (bonus.Stat)
            {
                case StatType.DeathDefy: return SoulStatRules.CombatName(bonus.Stat);
                case StatType.DefyRage: return $"불사의 분노 {bonus.Value:0}초";
                case StatType.DarkSight: return "어둠 시야 (어두운 층 치명타·명중 ↑)";
                case StatType.StatusGrade: return $"상태이상 강화 +{bonus.Value:0}";
                default: return $"{SoulStatRules.CombatName(bonus.Stat)} {SoulDescribe.Signed(bonus.Stat, bonus.Value)}";
            }
        }

        // A bottle (one party's dose): a base, a step for every attempt by its outcome (대성공 a big one), all times
        // (1 + PerTry × attempts) — the more it was pushed, the dearer each trip.
        public const int BaseDose = 75;
        public const float PerTry = .1f;
        static readonly int[] CostSteps = { 25, 40, 150 };   // 실패 · 성공 · 대성공
        public static int CostStep(SoulBrewOutcome outcome) => CostSteps[(int)outcome];

        // An attempt costs gold, more the further the elixir is pushed: 150, 300, 450 … (6 attempts 3,150, 10 attempts 8,250).
        public const int TryCostStep = 150;
        public static int TryCost(int tries) => TryCostStep * (tries + 1);

        public static int DoseCost(SoulElixirRecipe recipe)
        {
            int steps = BaseDose;
            foreach (var roll in recipe.Rolls) steps += CostStep(roll.Outcome);
            return Mathf.RoundToInt(steps * (1 + PerTry * recipe.Tries));
        }

        public static string OutcomeName(SoulBrewOutcome outcome) => outcome == SoulBrewOutcome.Great ? "대성공" : outcome == SoulBrewOutcome.Success ? "성공" : "실패";
        public static Color OutcomeColor(SoulBrewOutcome outcome) => outcome == SoulBrewOutcome.Great ? SoulUi.Accent : outcome == SoulBrewOutcome.Success ? SoulUi.Good : SoulUi.SubText;

        // great: the 대성공 odds (GreatChance, more with 연금 숙련); what it adds comes out of 실패.
        public static SoulBrewRoll Roll(System.Random random, float great = GreatChance)
        {
            double odds = random.NextDouble();
            var outcome = odds < great ? SoulBrewOutcome.Great : odds < great + SuccessChance ? SoulBrewOutcome.Success : SoulBrewOutcome.Fail;
            return new SoulBrewRoll { Stat = Stats[random.Next(Stats.Length)], Outcome = outcome };
        }
    }

    // 연금술 공방: a late place, open from guild Lv.AlchemyGuildLevel (its levels: AlchemyGuildLevels). A new elixir costs NewRecipeCost and gets up to
    // MaxTries attempts (the workshop's level: 6 / 8 / 10), each paid in gold (SoulBrewing.TryCost); the finished ones (up to RecipeRoom) are brewed for gold.
    // A party picks one in the dispatch (출정); leaving for the dungeon it drinks a bottle, back home it wears off.
    public sealed partial class SoulCampaign
    {
        public const int AlchemyGuildLevel = 12, MaxRecipes = 4, NewRecipeCost = 500;
        public static readonly int[] AlchemyGuildLevels = { AlchemyGuildLevel, AlchemyGuildLevel, 14, 16 }; // index: the workshop's level reached
        static readonly int[] TriesByLevel = { 0, 6, 8, 10 };
        public const string ElixirKey = "elixir:"; // + the recipe's serial, on hero.Buffs

        public int AlchemyLevel => Level(SoulBuildingKind.Alchemy);
        public bool AlchemyOpen => GuildLevel >= AlchemyGuildLevel;
        // In the village: open, or already built (a workshop once built never vanishes again, whatever the guild level).
        public bool AlchemyShown => AlchemyOpen || AlchemyLevel > 0;
        public string AlchemyLock => AlchemyOpen ? null : $"길드 Lv.{AlchemyGuildLevel} 필요";
        public int MaxTries => TriesByLevel[Mathf.Clamp(AlchemyLevel, 0, TriesByLevel.Length - 1)];
        public static int TriesAt(int level) => TriesByLevel[Mathf.Clamp(level, 0, TriesByLevel.Length - 1)];

        // 길드 특성 (운영): 영약 원가 절감 −10% a rank on bottles, 연금 숙련 +3% 대성공 a rank, 영약 선반 +2 elixirs kept.
        public float GreatChance => SoulBrewing.GreatChance + .03f * PerkLevel(SoulPerk.BrewMastery);
        public float FailChance => 1 - GreatChance - SoulBrewing.SuccessChance;
        public int RecipeRoom => MaxRecipes + 2 * PerkLevel(SoulPerk.ElixirShelf);
        public int BottleCost(SoulElixirRecipe recipe) => Mathf.RoundToInt(recipe.DoseCost * (1 - .1f * PerkLevel(SoulPerk.ElixirCost)));

        public readonly List<SoulElixirRecipe> Recipes = new List<SoulElixirRecipe>(); // saved
        public int RecipeSerial;                                                        // saved: the last number given
        public SoulElixirRecipe Brewing => Recipes.Find(r => !r.Done);
        public List<SoulElixirRecipe> FinishedRecipes => Recipes.FindAll(r => r.Done);
        public SoulElixirRecipe Recipe(int serial) => serial > 0 ? Recipes.Find(r => r.Serial == serial) : null;

        // ── the gamble ──

        public string NewRecipeBlock()
        {
            if (AlchemyLevel <= 0) return "연금술 공방을 지어야 합니다";
            if (Brewing != null) return "만들고 있는 영약이 있습니다";
            if (FinishedRecipes.Count >= RecipeRoom) return $"영약은 {RecipeRoom}개까지 둘 수 있습니다";
            if (Gold < NewRecipeCost) return "금화 부족";
            return null;
        }

        public SoulElixirRecipe StartRecipe()
        {
            if (NewRecipeBlock() != null || !Spend(NewRecipeCost)) return null;
            var recipe = new SoulElixirRecipe { Serial = ++RecipeSerial };
            Recipes.Add(recipe);
            Changed();
            return recipe;
        }

        public string TryBlock(SoulElixirRecipe recipe)
        {
            if (recipe == null || recipe.Done) return "완성된 영약입니다";
            if (recipe.Tries >= MaxTries) return $"시도 {MaxTries}회를 모두 썼습니다";
            if (Gold < TryCost(recipe)) return "금화 부족";
            return null;
        }

        public int TryCost(SoulElixirRecipe recipe) => SoulBrewing.TryCost(recipe?.Tries ?? 0);

        // One attempt (TryCost gold): a random main stat rises by how it went.
        public SoulBrewRoll TryBrew(SoulElixirRecipe recipe)
        {
            if (TryBlock(recipe) != null || !Spend(TryCost(recipe))) return null;
            var roll = SoulBrewing.Roll(random, GreatChance);
            recipe.Rolls.Add(roll);
            Changed();
            return roll;
        }

        // Stop here: the elixir is finished as it stands (at least one attempt).
        public bool FinishRecipe(SoulElixirRecipe recipe)
        {
            if (recipe == null || recipe.Done || recipe.Tries == 0) return false;
            recipe.Done = true;
            recipe.Extras = SoulBrewing.RollExtras(random, recipe.Grade, out recipe.Legend);
            Changed($"{recipe.Name} 완성 — {recipe.StatText()}");
            return true;
        }

        // Thrown away (made or half made): its bottles go with it, parties that drank it pick again.
        public bool DiscardRecipe(SoulElixirRecipe recipe)
        {
            if (recipe == null || !Recipes.Remove(recipe)) return false;
            foreach (var party in Parties) if (party.Elixir == recipe.Serial) party.Elixir = 0;
            Changed();
            return true;
        }

        // ── bottles ──

        public string BottleBlock(SoulElixirRecipe recipe, int count)
        {
            if (recipe == null || !recipe.Done) return "완성되지 않은 영약입니다";
            if (Gold < BottleCost(recipe) * count) return "금화 부족";
            return null;
        }

        public bool BrewBottles(SoulElixirRecipe recipe, int count)
        {
            if (count <= 0 || BottleBlock(recipe, count) != null || !Spend(BottleCost(recipe) * count)) return false;
            recipe.Stock += count;
            Changed($"{recipe.Name} {count}병 제조 (보유 {recipe.Stock})");
            return true;
        }

        // The party's elixir (a finished one), or none (the same again takes it off).
        public bool PickElixir(SoulParty party, int serial)
        {
            if (party == null || IsAway(party)) return false;
            if (party.Elixir == serial || serial == 0) party.Elixir = 0;
            else if (Recipe(serial)?.Done == true) party.Elixir = serial;
            else return false;
            Changed();
            return true;
        }

        public bool ElixirShort(SoulParty party) { var recipe = Recipe(party.Elixir); return recipe != null && recipe.Stock <= 0; }

        // Down to the dungeon: the party drinks one bottle, every member gets the stats.
        void DoseElixirs(SoulParty party)
        {
            foreach (var hero in party.Members) ClearElixirs(hero);
            var recipe = Recipe(party.Elixir);
            if (recipe == null || recipe.Stock <= 0 || party.Members.Count == 0) return;
            recipe.Stock--;
            var bonuses = recipe.Bonuses();
            foreach (var hero in party.Members) hero.Buffs[ElixirKey + recipe.Serial] = bonuses;
        }

        // Back in the village: the elixir wears off.
        static void ClearElixirs(SoulMercenary hero)
        {
            var keys = new List<string>();
            foreach (var key in hero.Buffs.Keys) if (key.StartsWith(ElixirKey)) keys.Add(key);
            foreach (var key in keys) hero.Buffs.Remove(key);
        }
    }
}
