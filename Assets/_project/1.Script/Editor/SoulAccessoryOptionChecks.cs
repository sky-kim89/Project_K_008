using System;
using SoulMercenaries;
using UnityEditor;
using UnityEngine;

public static class SoulAccessoryOptionChecks
{
    [MenuItem(ProjectKMenu.SoulDev + "장신구 등급별 옵션 검증")]
    public static void Run()
    {
        int[][] expected =
        {
            new[] { 50, 30, 15, 5 }, new[] { 30, 40, 22, 8 },
            new[] { 0, 60, 30, 10 }, new[] { 0, 35, 45, 20 },
            new[] { 0, 0, 70, 30 }, new[] { 0, 0, 40, 60 },
        };
        var data = ScriptableObject.CreateInstance<SoulEquipmentData>();
        var dice = new FixedRoll();
        try
        {
            foreach (SoulEquipSlot slot in Enum.GetValues(typeof(SoulEquipSlot)))
            {
                data.Slot = slot;
                for (int grade = 1; grade <= SoulItemRules.MaxGrade; grade++)
                {
                    var item = new SoulItem(data, grade);
                    var counts = new int[4];
                    for (int percent = 0; percent < 100; percent++)
                    {
                        dice.Roll = (percent + .5) / 100;
                        counts[SoulItemRules.RollTier(dice, item)]++;
                    }
                    var odds = expected[slot == SoulEquipSlot.Accessory ? grade - 1 : 0];
                    for (int tier = 0; tier < 4; tier++)
                        Require(counts[tier] == odds[tier], $"{slot} grade {grade}: tier {tier} odds");

                    dice.Roll = 0;
                    int minimum = slot == SoulEquipSlot.Accessory ? grade >= 5 ? 2 : grade >= 3 ? 1 : 0 : 0;
                    Require(SoulItemRules.RollTier(dice, item) == minimum, $"{slot} grade {grade}: minimum");
                    dice.Roll = .9999999999999999;
                    Require(SoulItemRules.RollTier(dice, item) == 3, $"{slot} grade {grade}: upper boundary");
                    if (slot != SoulEquipSlot.Accessory) continue;

                    for (int sample = 0; sample < 100; sample++)
                    {
                        var found = new SoulItem(data, grade);
                        SoulItemRules.Randomize(found, 8);
                        Require(found.Rolled.Count >= SoulItemRules.RolledMin(grade)
                            && found.Rolled.Count <= SoulItemRules.RolledMax(grade), $"grade {grade}: option count");
                        foreach (var option in found.Rolled)
                            Require(option.Tier >= minimum && option.Tier <= 3, $"grade {grade}: generated option floor");
                    }
                    dice.Roll = 0;
                    Require(SoulItemRules.PlusMilestone(item, 3, dice) != null && item.Rolled.Count == 1
                        && item.Rolled[0].Tier == minimum, $"grade {grade}: +3 respects the floor");
                }
            }
            Debug.Log("ACCESSORY OPTION CHECKS PASSED: all grade distributions, minimums, boundaries, generated items, +3 options; other slots retain their odds.");
        }
        finally { UnityEngine.Object.DestroyImmediate(data); }
    }

    sealed class FixedRoll : System.Random
    {
        public double Roll;
        public override double NextDouble() => Roll;
    }

    static void Require(bool condition, string message)
    {
        if (!condition) throw new Exception("Accessory option check failed: " + message);
    }
}
