namespace Vessel.Core.Growth
{
    /// <summary>
    /// 영혼 하나 (기획서 4.8): 계통, 특징 보너스, 스킬 변형 또는 패시브 1개, 몸 변화(무게·키), 외형 키.
    /// 보너스·변형 값은 영혼 Lv.1 기준이고 Lv가 오르면 ×Lv. 평범한 데이터 클래스.
    /// </summary>
    public sealed class SoulDef
    {
        public string Id, Name, Lineage, LookKey, IconKey;
        public Modifier[] Feature;        // 특징 보너스(스탯)
        public Modifier[] Variant;        // 스킬 변형 또는 패시브 1개
        public string VariantText, FeatureText;
        public float WeightAdd;           // 몸무게 +(Lv당) → 밀쳐 냄 ↑
        public float HeightAdd;           // 키 +(Lv당) → 몸 크기·피격 판정 ↑
        public int Index;
    }

    public sealed class OwnedSoul
    {
        public SoulDef Def;
        public int Level;
    }

    /// <summary>영혼을 주웠을 때 고르는 것 (기획서 12.3 S08).</summary>
    public enum SoulAction { Absorb, Burn, Replace }
}
