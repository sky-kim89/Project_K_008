using System.Collections.Generic;
using UnityEngine;

namespace SoulMercenaries
{
    // A growth passive's kind (saved by name: append only).
    public enum SoulGrowthKind { None, SoulFeast, DragonBlood }

    // 영구 성장 (user 2026-11-19): a job passive that keeps piling up stacks from something it does and never loses them —
    // 영혼술사's 영혼 포식 (the souls nobody takes, eaten) and 용기사's 용혈 (the blood of the strong it brings down).
    // Every so many stacks a level (Lv.20 at most), each level a little more of the job's stats, every 10 levels a bigger
    // step. The stats sit on the passive's own layer ("passive:<SoulId>"), so a stat's tooltip names it; the passive's
    // tooltip shows the stacks, what they built and how they come (SoulDescribe.PassiveLines → Lines).
    public static class SoulJobGrowth
    {
        public const int MaxLevel = 20;

        // Stacks for a level, in all: 5, 15, 30 … (5 × n(n+1)/2) — Lv.10 at 275, Lv.20 at 1050.
        public static int Need(int level) => 5 * level * (level + 1) / 2;

        public static int LevelOf(int stacks)
        {
            int level = 0;
            while (level < MaxLevel && stacks >= Need(level + 1)) level++;
            return level;
        }

        public static int Stacks(SoulMercenary hero, SoulGrowthKind kind)
            => hero != null && hero.GrowthStacks.TryGetValue(kind, out int stacks) ? stacks : 0;

        // The level it has built, 0 when it does not carry the passive (a stack kept from another job does nothing).
        public static int Level(SoulMercenary hero, SoulGrowthKind kind) => Has(hero, kind) ? LevelOf(Stacks(hero, kind)) : 0;

        public static bool Has(SoulMercenary hero, SoulGrowthKind kind)
        {
            if (hero == null || kind == SoulGrowthKind.None) return false;
            foreach (var passive in hero.Passives()) if (passive != null && passive.Growth == kind) return true;
            return false;
        }

        // Adds stacks; the stats are rebuilt when a level comes. Returns the levels gained.
        public static int Add(SoulMercenary hero, SoulGrowthKind kind, int amount, SoulStatRules rules)
        {
            if (!Has(hero, kind) || amount <= 0) return 0;
            int before = LevelOf(Stacks(hero, kind));
            hero.GrowthStacks[kind] = Stacks(hero, kind) + amount;
            int after = LevelOf(Stacks(hero, kind));
            if (after != before && rules != null) hero.Rebuild(rules);
            return after - before;
        }

        // ── how stacks come ──
        // 영혼 포식: a soul eaten gives its grade (a deeper floor's soul feeds more).
        public static int FeastStacks(SoulData soul) => Mathf.Max(1, soul != null ? soul.Grade : 1);
        // 용혈: an elite gives 1 + a third of the floor, a guardian 4 + the floor, a portal boss 12 + twice the floor.
        public static int BloodStacks(SoulMonsterData monster, int floor, bool challenge)
        {
            if (monster == null) return 0;
            floor = Mathf.Max(1, floor);
            if (monster.Guardian) return challenge ? 12 + 2 * floor : 4 + floor;
            return monster.Elite ? 1 + floor / 3 : 0;
        }

        // ── what the levels build ──
        static readonly SoulStatBonus[] FeastLevel = { new SoulStatBonus { Stat = StatType.Magic, Value = 1 }, new SoulStatBonus { Stat = StatType.Will, Value = 1 }, new SoulStatBonus { Stat = StatType.MaxMp, Value = 2 } };
        static readonly SoulStatBonus[] BloodLevel = { new SoulStatBonus { Stat = StatType.Strength, Value = 1 }, new SoulStatBonus { Stat = StatType.Vitality, Value = 1 }, new SoulStatBonus { Stat = StatType.EliteDamage, Value = .015f } };
        // every 10 levels (용혈): the dragon's blood keeps out fire and fear
        static readonly SoulStatBonus[] BloodStep = { new SoulStatBonus { Stat = StatType.FireResist, Value = .1f }, new SoulStatBonus { Stat = StatType.FearResist, Value = .15f } };
        public const float FeastSoulStep = .02f; // 영혼 포식: each level, every soul it holds weighs 2% more
        public const int SlotEvery = 10;         // 영혼 포식: a soul slot at Lv.10 and Lv.20

        public static SoulStatBonus[] Stats(SoulMercenary hero, SoulGrowthKind kind)
        {
            int level = Level(hero, kind);
            if (level <= 0) return System.Array.Empty<SoulStatBonus>();
            var list = new List<SoulStatBonus>();
            foreach (var b in PerLevel(kind)) list.Add(new SoulStatBonus { Stat = b.Stat, Value = b.Value * level });
            if (kind == SoulGrowthKind.DragonBlood)
                foreach (var b in BloodStep) list.Add(new SoulStatBonus { Stat = b.Stat, Value = b.Value * (level / 10) });
            list.RemoveAll(b => b.Value == 0);
            return list.ToArray();
        }

        static SoulStatBonus[] PerLevel(SoulGrowthKind kind)
            => kind == SoulGrowthKind.SoulFeast ? FeastLevel : kind == SoulGrowthKind.DragonBlood ? BloodLevel : System.Array.Empty<SoulStatBonus>();

        public static float SoulBoost(SoulMercenary hero) => 1 + FeastSoulStep * Level(hero, SoulGrowthKind.SoulFeast);
        public static int ExtraSoulSlots(SoulMercenary hero) => Level(hero, SoulGrowthKind.SoulFeast) / SlotEvery;

        // ── the passive's tooltip: how far it has come, what it built, how stacks come ──
        public static string StackName(SoulGrowthKind kind) => kind == SoulGrowthKind.SoulFeast ? "삼킨 영혼" : kind == SoulGrowthKind.DragonBlood ? "용혈" : "";

        public static string HowText(SoulGrowthKind kind)
        {
            switch (kind)
            {
                case SoulGrowthKind.SoulFeast:
                    return "아무도 흡수하지 않는 영혼을 삼키면 쌓입니다. 원정에서 흘려보낼 영혼과 영혼석에 담지 못한 영혼, 영혼 제단에 보관한 영혼(포식)이 대상이며, 영혼 등급만큼 쌓입니다.";
                case SoulGrowthKind.DragonBlood:
                    return "살아서 함께 싸운 전투에서 강적이 쓰러지면 쌓입니다. 정예 1+층÷3, 보스 4+층, 훈련소 보스 12+층×2.";
                default: return "";
            }
        }

        public static string PerLevelText(SoulGrowthKind kind)
        {
            switch (kind)
            {
                case SoulGrowthKind.SoulFeast: return $"Lv마다 마력·정신력 +1, 최대 MP +2, 흡수한 영혼의 능력치 +{FeastSoulStep * 100:0}% · Lv.{SlotEvery}마다 영혼 슬롯 +1";
                case SoulGrowthKind.DragonBlood: return "Lv마다 근력·체력 +1, 정예·보스에게 주는 피해 +1.5% · Lv.10마다 화염 저항 +10%, 공포 내성 +15%";
                default: return "";
            }
        }
    }
}
