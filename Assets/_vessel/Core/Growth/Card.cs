using Vessel.Core.Skills;

namespace Vessel.Core.Growth
{
    /// <summary>카드 종류 (기획서 4.2). 재능·패시브는 M3에서 풀이 생김.</summary>
    public enum CardKind { SkillUpgrade, NewSkill, Talent, Passive, Stat, Ultimate }

    /// <summary>레벨업 카드 한 장. 미리 만들어 둔 객체를 다시 채워 씀.</summary>
    public sealed class Card
    {
        public CardKind Kind;
        public SkillDef Skill;
        public int Slot = -1;          // 강화할 칸(새 스킬이면 -1)
        public int FromLevel, ToLevel;
        public Branch Branch;          // Lv.3 분기 카드면 A 또는 B
        public bool IsBranch;          // A·B가 나란히 나오는 분기 카드
        public SkillParams Before;     // "지금" 값 (새 스킬이면 null)
        public SkillParams After;      // "다음" 값

        public void Set(CardKind kind, SkillDef skill, int slot, int from, int to, Branch branch, bool isBranch, SkillParams before, SkillParams after)
        {
            Kind = kind; Skill = skill; Slot = slot; FromLevel = from; ToLevel = to;
            Branch = branch; IsBranch = isBranch; Before = before; After = after;
        }

        /// <summary>이 카드의 한 줄 설명(기획서 4.4 표 문구).</summary>
        public string Text
        {
            get
            {
                switch (Kind)
                {
                    case CardKind.SkillUpgrade:
                    case CardKind.NewSkill: return Skill != null ? Skill.TextFor(ToLevel, Branch) : "";
                    case CardKind.Ultimate: return Skill != null ? Skill.TextFor(1, Branch.None) : "";
                    case CardKind.Stat: return "최대 체력 +10";
                    default: return "";
                }
            }
        }

        public bool SameAs(Card o)
        {
            return o.Kind == Kind && o.Skill == Skill && o.Slot == Slot && o.ToLevel == ToLevel && o.Branch == Branch;
        }
    }
}
