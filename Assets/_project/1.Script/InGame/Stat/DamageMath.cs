using UnityEngine;

// ============================================================
//  DamageMath.cs
//  방어율(내성) 적용 공식 — 소프트캡을 넘는 방어율은 overflowRate 만큼만 인정하고,
//  최종 방어율에서 관통을 뺀다 (관통이 소프트캡 공식을 거꾸로 타고 증폭되지 않게).
// ============================================================

public static class DamageMath
{
    // 방어력은 '점수'다 (Project_K_001 2026-10-06 개편과 같은 식):
    //     받는 피해 배율 = 100 / (100 + 방어력),  피해 감소율 = 방어력 / (100 + 방어력)
    //     방어력 25 → 20%,  50 → 33%,  100 → 50%,  300 → 75% 감소
    // 예전처럼 피해에서 방어력을 그대로 빼면, 방어력이 공격력보다 높을 때 모든 타격이 1로 붙는다.
    public const float ArmorConstant = 100f;

    /// <summary>방어력 → 피해 감소율 (0~1 미만). 음수 방어력은 0으로 본다.</summary>
    public static float ReductionRate(float armor)
    {
        armor = Mathf.Max(0f, armor);
        return armor / (ArmorConstant + armor);
    }

    /// <summary>방어력을 적용한 피해 (최소 1).</summary>
    public static float AfterArmor(float rawDamage, float armor)
        => Mathf.Max(rawDamage * (1f - ReductionRate(armor)), 1f);

    /// <param name="pierce">공격자의 방어율 관통 (0~1). 소프트캡·상한을 모두 적용한 최종 방어율에서 뺀다.</param>
    public static float AfterDefense(float rawDamage, float rawDefense, float pierce,
                                     float softCap, float overflowRate, float effectiveCap)
    {
        float eff = rawDefense <= softCap ? rawDefense : softCap + (rawDefense - softCap) * overflowRate;
        float defense = Mathf.Min(eff, effectiveCap);
        defense = Mathf.Max(0f, defense - Mathf.Clamp01(pierce));
        return Mathf.Max(rawDamage * (1f - defense), 1f);
    }
}
