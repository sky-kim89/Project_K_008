using Vessel.Core.Skills;

namespace Vessel.Core.Growth
{
    /// <summary>카드 종류 (기획서 4.2).</summary>
    public enum CardKind { SkillUpgrade, NewSkill, Talent, Passive, Stat, Ultimate }

    /// <summary>레벨업 카드 한 장. 미리 만들어 둔 객체를 다시 채워 씀.</summary>
    public sealed class Card
    {
        public CardKind Kind;
        public SkillDef Skill;
        public TalentDef Talent;       // 재능 카드
        public PassiveDef Passive;     // 패시브 카드
        public int Slot = -1;          // 강화할 칸(새 스킬이면 -1)
        public int FromLevel, ToLevel;
        public Branch Branch;          // Lv.3 분기 카드면 A 또는 B
        public bool IsBranch;          // A·B가 나란히 나오는 분기 카드
        public bool FusionPair;        // 합성 "짝" 고리(이 카드의 대상이 가진 것과 합성 재료 짝)
        public SkillParams Before;     // "지금" 값 (새 스킬이면 null)
        public SkillParams After;      // "다음" 값

        public void Set(CardKind kind, SkillDef skill, int slot, int from, int to, Branch branch, bool isBranch, SkillParams before, SkillParams after)
        {
            Kind = kind; Skill = skill; Slot = slot; FromLevel = from; ToLevel = to;
            Branch = branch; IsBranch = isBranch; Before = before; After = after;
            Talent = null; Passive = null; FusionPair = false;
        }

        public void SetTalent(TalentDef t, int from)
        {
            Set(CardKind.Talent, null, -1, from, from + 1, Branch.None, false, null, null);
            Talent = t;
        }

        public void SetPassive(PassiveDef p, int from)
        {
            Set(CardKind.Passive, null, -1, from, from + 1, Branch.None, false, null, null);
            Passive = p;
        }

        public void CopyFrom(Card o)
        {
            Kind = o.Kind; Skill = o.Skill; Talent = o.Talent; Passive = o.Passive; Slot = o.Slot; FromLevel = o.FromLevel; ToLevel = o.ToLevel;
            Branch = o.Branch; IsBranch = o.IsBranch; FusionPair = o.FusionPair; Before = o.Before; After = o.After;
        }

        /// <summary>봉인·짝 판정에 쓰는 대상 id.</summary>
        public string Key
        {
            get { return Skill != null ? Skill.Id : Talent != null ? Talent.Id : Passive != null ? Passive.Id : null; }
        }

        /// <summary>이름(스킬·재능·패시브).</summary>
        public string Name
        {
            get { return Skill != null ? Skill.Name : Talent != null ? Talent.Name : Passive != null ? Passive.Name : "최대 체력"; }
        }

        /// <summary>이 카드의 한 줄 설명(기획서 4.4·4.7 표 문구).</summary>
        public string Text
        {
            get
            {
                switch (Kind)
                {
                    case CardKind.SkillUpgrade:
                    case CardKind.NewSkill: return Skill != null ? Skill.TextFor(ToLevel, Branch) : "";
                    case CardKind.Ultimate: return Skill != null ? Skill.TextFor(1, Branch.None) : "";
                    case CardKind.Talent: return Talent != null && Talent.StageText != null && ToLevel - 1 < Talent.StageText.Length ? Talent.StageText[ToLevel - 1] : "";
                    case CardKind.Passive: return Passive != null && Passive.StageText != null && ToLevel - 1 < Passive.StageText.Length ? Passive.StageText[ToLevel - 1] : "";
                    case CardKind.Stat: return "최대 체력 +10";
                    default: return "";
                }
            }
        }

        public bool SameAs(Card o)
        {
            return o.Kind == Kind && o.Skill == Skill && o.Talent == Talent && o.Passive == Passive && o.Slot == Slot && o.ToLevel == ToLevel && o.Branch == Branch;
        }
    }
}
