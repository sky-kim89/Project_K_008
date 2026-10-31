using System.Collections.Generic;
using UnityEngine;

namespace SoulMercenaries
{
    public enum SoulLevelPick { Stat, Talent, Skill, Passive, SkillLevel }

    // One card of a level-up's pick: a main stat, a talent it has a tier up, a new skill (active or passive) or a
    // skill it knows a level up.
    public sealed class SoulLevelOption
    {
        public SoulLevelPick Kind;
        public StatType Stat;
        public SoulTalentData Talent;
        public SoulActiveSkillData Skill;   // Skill, SkillLevel
        public SoulPassiveSkillData Passive;

        // Saved as "S:Strength", "T:talent", "A:skill", "P:passive", "L:skill" (SoulSave).
        public string Key
        {
            get
            {
                switch (Kind)
                {
                    case SoulLevelPick.Stat: return "S:" + Stat;
                    case SoulLevelPick.Talent: return "T:" + Talent.name;
                    case SoulLevelPick.Skill: return "A:" + Skill.name;
                    case SoulLevelPick.Passive: return "P:" + Passive.name;
                    default: return "L:" + Skill.name;
                }
            }
        }

        public bool Same(SoulLevelOption other)
            => other != null && other.Kind == Kind && other.Stat == Stat && other.Talent == Talent && other.Skill == Skill && other.Passive == Passive;
    }

    // Growth (the user's design, 2026-10-30): a mercenary is whole from the start, levels 1–20 come very slowly and
    // grow its base stats to twice the start (SoulMercenary.GrowthShare); every level leaves one pick of three, made
    // at home after the trip, rerolled for gold.
    public sealed partial class SoulCampaign
    {
        public const int LevelChoices = 3;
        public const float StatPick = 3;          // a stat card: one main stat +3, for good (layer "mercenary:level")
        public const int LevelRerollCost = 100;   // a reroll: 100, 200, 300 … for the same pick

        public int RerollCost(SoulMercenary hero) => LevelRerollCost * (1 + hero.LevelRerolls);

        // The three cards for the mercenary's next pick (null: nothing to pick, or not at home).
        public List<SoulLevelOption> LevelOffer(SoulMercenary hero)
        {
            if (hero == null || hero.PendingLevels <= 0 || !Roster.Contains(hero)) return null;
            if (hero.LevelOffer.Exists(option => !LevelSkillAllowed(hero, option))) hero.LevelOffer.Clear();
            if (hero.LevelOffer.Count == 0) DrawLevelOffer(hero);
            return hero.LevelOffer;
        }

        public string RerollBlock(SoulMercenary hero)
        {
            if (LevelOffer(hero) == null) return "고를 레벨업이 없습니다";
            if (Gold < RerollCost(hero)) return "금화 부족";
            return null;
        }

        public bool RerollLevel(SoulMercenary hero)
        {
            if (RerollBlock(hero) != null) return false;
            int cost = RerollCost(hero);
            if (!Spend(cost)) return false;
            hero.LevelRerolls++;
            DrawLevelOffer(hero);
            Changed(); // (no message: its banner would cover the new cards)
            return true;
        }

        public bool ChooseLevel(SoulMercenary hero, SoulLevelOption option)
        {
            var offer = LevelOffer(hero);
            if (offer == null || option == null || !offer.Contains(option) || !Apply(hero, option)) return false;
            hero.SpendLevel();
            hero.Rebuild(Rules);
            RestoreAll(hero);
            Changed(); // (no message: its banner would cover the next cards)
            return true;
        }

        bool Apply(SoulMercenary hero, SoulLevelOption option)
        {
            if (!LevelSkillAllowed(hero, option)) return false;
            switch (option.Kind)
            {
                case SoulLevelPick.Stat:
                    hero.LevelStats[option.Stat] = (hero.LevelStats.TryGetValue(option.Stat, out float value) ? value : 0) + StatPick;
                    return true;
                case SoulLevelPick.Talent:
                    return hero.CanRaiseTalent(option.Talent) && hero.LearnTalent(option.Talent, Rules);
                case SoulLevelPick.Skill:
                    if (!CanLearn(hero, option.Skill) || !hero.LearnSkill(option.Skill)) return false;
                    hero.SkillLevels[SoulSkillUsePolicy.Id(option.Skill)] = 1;
                    return true;
                case SoulLevelPick.Passive:
                    return CanLearn(hero, option.Passive) && hero.LearnPassive(option.Passive);
                default:
                    int level = HeroSkillLevel(hero, option.Skill);
                    if (level <= 0 || level >= MaxSkillLevel) return false;
                    hero.SkillLevels[SoulSkillUsePolicy.Id(option.Skill)] = level + 1;
                    return true;
            }
        }

        public static bool OwnJobSkill(SoulMercenary hero, SoulActiveSkillData skill)
            => hero != null && skill != null && !string.IsNullOrEmpty(hero.Job) && (string.IsNullOrEmpty(skill.OriginJob) ? skill.RequiredJob : skill.OriginJob) == hero.Job;

        public static bool OwnJobSkill(SoulMercenary hero, SoulPassiveSkillData skill)
            => hero != null && skill != null && !string.IsNullOrEmpty(hero.Job) && (string.IsNullOrEmpty(skill.OriginJob) ? skill.RequiredJob : skill.OriginJob) == hero.Job;

        static bool LevelSkillAllowed(SoulMercenary hero, SoulLevelOption option)
            => option != null && (option.Kind == SoulLevelPick.Skill || option.Kind == SoulLevelPick.SkillLevel ? OwnJobSkill(hero, option.Skill)
                : option.Kind != SoulLevelPick.Passive || OwnJobSkill(hero, option.Passive));

        public string OptionName(SoulMercenary hero, SoulLevelOption option)
        {
            switch (option.Kind)
            {
                case SoulLevelPick.Stat: return $"{Rules.Info(option.Stat).DisplayName} +{StatPick:0}";
                case SoulLevelPick.Talent: return $"{option.Talent.Name} Lv.{hero.OwnTalentTier(option.Talent) + 1}";
                case SoulLevelPick.Skill: return $"{option.Skill.SkillName} 습득";
                case SoulLevelPick.Passive: return $"{option.Passive.SkillName} 습득";
                default: return $"{option.Skill.SkillName} Lv.{HeroSkillLevel(hero, option.Skill) + 1}";
            }
        }

        // Three cards: each from a kind (스탯 · 재능 · 스킬) drawn by weight, a kind's weight halved once it has given a
        // card (so the three are mostly mixed); never the same card twice. Stats lean to its race and job (RollGrowth).
        void DrawLevelOffer(SoulMercenary hero)
        {
            hero.LevelOffer.Clear();
            var talents = new List<SoulLevelOption>();
            foreach (var talent in hero.Talents.Keys)
                if (hero.CanRaiseTalent(talent)) talents.Add(new SoulLevelOption { Kind = SoulLevelPick.Talent, Talent = talent });
            var skills = new List<SoulLevelOption>();
            foreach (var learnable in Learnable(hero))
            {
                if (learnable is SoulActiveSkillData s ? !OwnJobSkill(hero, s) : !OwnJobSkill(hero, (SoulPassiveSkillData)learnable)) continue;
                skills.Add(learnable is SoulActiveSkillData active ? new SoulLevelOption { Kind = SoulLevelPick.Skill, Skill = active }
                    : new SoulLevelOption { Kind = SoulLevelPick.Passive, Passive = (SoulPassiveSkillData)learnable });
            }
            foreach (var known in KnownSkills(hero))
                if (!known.Basic && OwnJobSkill(hero, known) && hero.SkillLevel(known) < MaxSkillLevel) skills.Add(new SoulLevelOption { Kind = SoulLevelPick.SkillLevel, Skill = known }); // (a plain swing takes no level)
            float[] weights = { 1, 1, 1 }; // stat, talent, skill
            for (int tries = 0; hero.LevelOffer.Count < LevelChoices && tries < 30; tries++)
            {
                float stat = weights[0], talent = talents.Count > 0 ? weights[1] : 0, skill = skills.Count > 0 ? weights[2] : 0;
                double roll = random.NextDouble() * (stat + talent + skill);
                SoulLevelOption card;
                int kind;
                if (roll < stat)
                {
                    kind = 0;
                    StatType picked = StatType.Strength;
                    foreach (var entry in hero.RollGrowth(1, random)) picked = entry.Key;
                    card = new SoulLevelOption { Kind = SoulLevelPick.Stat, Stat = picked };
                }
                else
                {
                    kind = roll < stat + talent ? 1 : 2;
                    var pool = kind == 1 ? talents : skills;
                    int at = random.Next(pool.Count);
                    card = pool[at];
                    pool.RemoveAt(at);
                }
                if (hero.LevelOffer.Exists(card.Same)) continue;
                hero.LevelOffer.Add(card);
                weights[kind] *= .5f;
            }
        }
    }

    // 컨디션 (SoulMercenary.Condition): a trip takes TripCost (a wave WaveCost), every hour at home gives PerHour back
    // — three trips in a row with no rest in between bring it under SlumpFrom. Below that it fights sluggishly: every
    // decision waits longer (SoulTemper.Hesitation), even in a style it has mastered.
    public static class SoulCondition
    {
        public const float Max = 100;
        public const float TripCost = 25, WaveCost = 10, PerHour = 3;
        public const float SlumpFrom = 40;
        // Share of the full hesitation added: SlumpStart just under SlumpFrom, everything at 0.
        public const float SlumpStart = .4f;

        public static float Slump(SoulMercenary hero)
            => hero.Condition >= SlumpFrom ? 0 : Mathf.Lerp(1, SlumpStart, Mathf.Clamp01(hero.Condition / SlumpFrom));

        static readonly string[] names = { "최악", "나쁨", "보통", "좋음", "최상" };
        public static string Name(float condition) => names[Mathf.Clamp(Mathf.FloorToInt(condition / 20), 0, names.Length - 1)];
        public static bool Slumping(SoulMercenary hero) => hero.Condition < SlumpFrom;

        public static void Spend(SoulMercenary hero, bool wave) => hero.Condition = Mathf.Max(0, hero.Condition - (wave ? WaveCost : TripCost));
        public static void Rest(SoulMercenary hero, int hours) => hero.Condition = Mathf.Min(Max, hero.Condition + PerHour * hours);
    }

    public enum SoulAptitudeKind { Injury, Fatigue, Growth }

    // 자질: three things a mercenary is born with, five grades each (0 최하 … 4 최상), drawn with its stats (Vary).
    // 부상: how easily damage turns into wounds. 피로: how fast it tires, how much a rest gives back (nothing to do with
    // 컨디션). 성장성: how fast experience and 숙련 fill. All three can be good, but never all 최상 or all 최하.
    // The stats pay for it: every grade under 중 allows up to PerGrade % more of its stats, every grade over it up to
    // that much less, rolled from 0 (AptitudeBonus, layer "mercenary:aptitude"), so grades that cancel out give nothing.
    public static class SoulAptitude
    {
        public const int Top = 4, Middle = 2;
        public const float Step = .15f;  // what a grade changes, either way
        public const int PerGrade = 2;   // at most 5 grades off the middle: 10%
        static readonly int[] weights = { 1, 2, 3, 2, 1 };
        static readonly string[] grades = { "최하", "하", "중", "상", "최상" };
        static readonly string[] kinds = { "부상", "피로", "성장성" };

        public static string KindName(SoulAptitudeKind kind) => kinds[(int)kind];
        public static string GradeName(SoulMercenary hero, SoulAptitudeKind kind) => grades[hero.Aptitude[(int)kind]];

        static float Better(SoulMercenary hero, SoulAptitudeKind kind) => 1 + Step * (hero.Aptitude[(int)kind] - Middle);
        static float Worse(SoulMercenary hero, SoulAptitudeKind kind) => 1 - Step * (hero.Aptitude[(int)kind] - Middle);

        public static float WoundScale(SoulMercenary hero) => Worse(hero, SoulAptitudeKind.Injury);
        public static float FatigueScale(SoulMercenary hero) => Worse(hero, SoulAptitudeKind.Fatigue);
        public static float RestScale(SoulMercenary hero) => Better(hero, SoulAptitudeKind.Fatigue);
        public static float GrowthScale(SoulMercenary hero) => Better(hero, SoulAptitudeKind.Growth);

        public static void Roll(SoulMercenary hero, System.Random random)
        {
            int sum;
            do
            {
                sum = 0;
                for (int i = 0; i < hero.Aptitude.Length; i++) { hero.Aptitude[i] = Draw(random); sum += hero.Aptitude[i] - Middle; }
            } while (Mathf.Abs(sum) == hero.Aptitude.Length * Middle);
            hero.AptitudeBonus = -Mathf.RoundToInt(sum * PerGrade * (float)random.NextDouble());
        }

        // AptitudeBonus % of its stats together, in whole points as every stat is: a share of each stat rounded on its
        // own would come to nothing on small stats, so what is left over goes to the stats nearest the next point.
        public static Dictionary<StatType, float> Stats(SoulMercenary hero)
        {
            var exact = new Dictionary<StatType, float>();
            float total = 0;
            foreach (var entry in hero.BaseStats)
            {
                if (entry.Value <= 0) continue;
                exact[entry.Key] = (entry.Value + hero.Grown(entry.Key)) * hero.AptitudeBonus / 100f;
                total += exact[entry.Key];
            }
            var points = new Dictionary<StatType, float>();
            int left = Mathf.Abs(Mathf.RoundToInt(total));
            foreach (var entry in exact)
            {
                points[entry.Key] = (int)entry.Value;
                left -= Mathf.Abs((int)entry.Value);
            }
            var order = new List<StatType>(exact.Keys);
            order.Sort((a, b) =>
            {
                int nearer = Mathf.Abs(exact[b] - points[b]).CompareTo(Mathf.Abs(exact[a] - points[a]));
                return nearer != 0 ? nearer : a.CompareTo(b);
            });
            for (int i = 0; i < left && i < order.Count; i++) points[order[i]] += Mathf.Sign(hero.AptitudeBonus);
            return points;
        }

        static int Draw(System.Random random)
        {
            int total = 0;
            foreach (int weight in weights) total += weight;
            int roll = random.Next(total);
            for (int grade = 0; grade < Top; grade++) { roll -= weights[grade]; if (roll < 0) return grade; }
            return Top;
        }
    }
}
