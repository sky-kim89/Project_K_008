using System;
using Vessel.Core.Skills;

namespace Vessel.Core.Growth
{
    /// <summary>합성 종류 (기획서 4.9): 각성 = 스킬 + 패시브(같은 칸), 융합 = 스킬 + 스킬(칸 1개 반환), 변이 = 스킬 + 영혼.</summary>
    public enum FusionKind { Awaken, Merge, Mutate }

    /// <summary>
    /// 합성 하나. 재료 A = Lv.5 완성 스킬(SkillA). 재료 B = 짝 패시브 / 짝 완성 스킬 / 담은 영혼 (Kind로 갈림).
    /// 결과는 재료 A의 Lv.5 갈래 값을 복사해 Transform을 얹은 것 — 갈래 모양(Emit·개수·분기 성질)을 그대로 이어받음.
    /// ResultA/ResultB는 SkillCatalog가 만들 때 채움(갈래마다 결과 스킬 하나).
    /// </summary>
    public sealed class FusionDef
    {
        public string Id, Name;
        public FusionKind Kind;
        public string SkillA;              // 재료 A 스킬 id
        public string MaterialB;           // 패시브 id / 스킬 id / 영혼 id
        public string Text;                // 화면에서 보이는 변화 한 줄 (기획서 4.9 표)
        public string FxKey;
        public string[] ExtraTags;         // 결과 스킬에 더할 태그
        public float DamageMul = 1.5f;     // 기획서 8.4: 완성 대비 ×1.5~2
        public Action<SkillParams> Transform;
        public SkillDef ResultA, ResultB;
        public int Index;

        public SkillDef ResultFor(Branch b) { return b == Branch.B ? ResultB : ResultA; }
    }

    /// <summary>합성 선택지 하나(지금 가능한 것).</summary>
    public sealed class FusionOption
    {
        public FusionDef Def;
        public int SlotA;                  // 재료 A 칸
        public int SlotB = -1;             // 융합이면 재료 B 칸(비워짐)
        public SkillDef Result;
    }
}
