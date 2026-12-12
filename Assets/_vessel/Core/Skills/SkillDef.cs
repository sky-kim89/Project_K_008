namespace Vessel.Core.Skills
{
    /// <summary>
    /// 스킬 하나의 정의(계획 2장). 평범한 데이터 클래스 — Stage()만 단계 값을 고르는 조회.
    /// Index = Content.SkillCatalog.All 안의 번호(보이는 쪽 색·아이콘을 고르는 데 씀).
    /// </summary>
    public sealed class SkillDef
    {
        public string Id, NameKey, IconKey, SfxKey, Job;        // Job = "" 이면 공통
        public bool IsBasic, IsMovement, IsUltimate;
        public string[] Tags;                                   // "projectile", "area", "fire" …
        public int Index;
        public SkillParams L1, L2, L3A, L3B, L4A, L4B, L5A, L5B;
        public string[] StageTextKeys;                          // [0]=L1, [1]=L2, [2]=L3A, [3]=L3B, [4]=L4A, [5]=L4B, [6]=L5A, [7]=L5B
        public string Name;                                     // 한국어 이름(임시: 문구 키 표는 M5)
        public string[] StageText;                              // 한국어 한 줄(임시)

        // ---- M3 합성 ----
        public SkillDef FusedFrom;                              // 합성 결과면 재료 A(갈래 모양을 이어받은 스킬). 아니면 null
        public int FusionIndex = -1;                            // Content.Fusions.All 번호
        public bool IsFusion { get { return FusedFrom != null; } }
        /// <summary>보이는 쪽 모양 id: 합성 결과는 재료 A의 모양.</summary>
        public string ShapeId { get { return FusedFrom != null ? FusedFrom.ShapeId : Id; } }

        /// <summary>level 1~5, Lv.3 이상은 갈래 필요(없으면 A).</summary>
        public SkillParams Stage(int level, Branch b)
        {
            if (IsUltimate || level <= 1) return L1;
            if (level == 2) return L2;
            bool isB = b == Branch.B;
            if (level == 3) return isB ? L3B : L3A;
            if (level == 4) return isB ? L4B : L4A;
            return isB ? L5B : L5A;
        }

        public static int StageTextIndex(int level, Branch b)
        {
            if (level <= 1) return 0;
            if (level == 2) return 1;
            int baseIdx = level == 3 ? 2 : level == 4 ? 4 : 6;
            return baseIdx + (b == Branch.B ? 1 : 0);
        }

        public string TextFor(int level, Branch b)
        {
            int i = StageTextIndex(level, b);
            return StageText != null && i < StageText.Length ? StageText[i] : "";
        }
    }
}
