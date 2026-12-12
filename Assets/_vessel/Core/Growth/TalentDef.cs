namespace Vessel.Core.Growth
{
    /// <summary>재능 종류 (기획서 4.7 "섞이는 법").</summary>
    public enum TalentKind { Job, Inherited, Vessel }

    public enum TalentRarity { Common, Rare, Legendary }

    /// <summary>
    /// 재능 하나: 3단계 × 수정치 목록(단계 값은 누적값 — 2단계 = 그 단계의 전체 효과) + 종류·등급·해금.
    /// 평범한 데이터 클래스.
    /// </summary>
    public sealed class TalentDef
    {
        public string Id, Name, IconKey;
        public TalentKind Kind;
        public TalentRarity Rarity;
        public string Job;                 // 직업 재능이면 그 직업 id
        public string UnlockId;            // null = 처음부터. 아니면 MetaState 해금 목록에 이 id가 있어야 풀에 들어옴
        public string[] AffinityJobs;      // 이 직업이면 해금 없이도 나옴(궁합, 기획서 4.7)
        public bool InFirstPlayable;       // 첫 플레이어블 풀에 넣는가(나머지는 정의만)
        public Modifier[][] Stages;        // [0] = 1단계 … [2] = 3단계
        public string[] StageText;         // 단계별 한 줄
        public int Index;                  // Talents.All 번호

        public int MaxLevel { get { return Stages != null ? Stages.Length : 0; } }

        public Modifier[] At(int level)
        {
            if (level <= 0 || Stages == null) return null;
            return Stages[(level > Stages.Length ? Stages.Length : level) - 1];
        }
    }

    /// <summary>판 안에서 가진 재능 하나(단계).</summary>
    public sealed class OwnedTalent
    {
        public TalentDef Def;
        public int Level;
    }
}
