using Vessel.Core.Content;
using Vessel.Core.Sim;
using Vessel.Core.Skills;

namespace Vessel.Core.Growth
{
    /// <summary>
    /// 경험치 → 레벨업 → 카드 대기열 → Phase = ChoosingCard (기획서 4.2·8.1).
    /// 카드 적용: 스킬 강화·새 스킬·재능·패시브·필살기·스탯, 고른 직후 그 스킬 즉시 1회 발동 + SkillStageUp 사건.
    /// 재능·패시브는 Build.Refresh로 모든 스킬·플레이어 수치를 다시 계산(보이는 값이 바로 바뀜).
    /// </summary>
    public static class Leveling
    {
        /// <summary>틱 끝(구슬 뒤)에 부름. 필요 경험치를 넘을 때마다 레벨 +1.</summary>
        public static void Check(RunState s)
        {
            int before = s.PendingLevelUps;
            while (s.Xp >= Balance.XpToNext(s.Level))
            {
                s.Xp -= Balance.XpToNext(s.Level);
                s.Level++;
                s.PendingLevelUps++;
                s.Events.Add(SimEventType.LevelUp, s.Level, s.Player.Pos, 0f, s.Level);
            }
            if (before == 0 && s.PendingLevelUps > 0 && s.Phase == RunPhase.Playing)
            {
                s.Phase = RunPhase.ChoosingCard;
                CardGenerator.Generate(s);
            }
        }

        /// <summary>카드 index를 고름. 잘못된 index면 false.</summary>
        public static bool Choose(RunState s, int index)
        {
            if (s.Phase != RunPhase.ChoosingCard || index < 0 || index >= s.OfferCount) return false;
            Card c = s.Offer[index];
            switch (c.Kind)
            {
                case CardKind.SkillUpgrade:
                {
                    SkillRuntime rt = s.Slots[c.Slot];
                    rt.Level = c.ToLevel;
                    if (c.ToLevel == 3) rt.Branch = c.Branch;
                    rt.Current = SkillResolver.Resolve(rt.Def, rt.Level, rt.Branch, s.Mods);
                    rt.Version++;
                    SkillSystem.CastNow(s, c.Slot);
                    s.Events.Add(SimEventType.SkillStageUp, c.Slot, s.Player.Pos, rt.Level, rt.Def.Index);
                    break;
                }
                case CardKind.NewSkill:
                {
                    int slot = s.FreeSlot();
                    if (slot < 0) return false;
                    s.Learn(slot, c.Skill, 1, Branch.None);
                    SkillSystem.CastNow(s, slot);
                    s.Events.Add(SimEventType.SkillStageUp, slot, s.Player.Pos, 1f, c.Skill.Index);
                    break;
                }
                case CardKind.Ultimate:
                {
                    SkillRuntime u = s.Ultimate;
                    u.Clear();
                    u.Def = c.Skill;
                    u.Level = 1;
                    u.Current = SkillResolver.Resolve(c.Skill, 1, Branch.None, s.Mods);
                    u.CooldownLeft = 0f;
                    s.Events.Add(SimEventType.SkillStageUp, RunState.UltimateSlot, s.Player.Pos, 1f, c.Skill.Index);
                    break;
                }
                case CardKind.Talent:
                    if (!Talents.Raise(s, c.Talent)) return false;
                    Build.Refresh(s);
                    s.Events.Add(SimEventType.TalentRaised, c.Talent.Index, s.Player.Pos, c.ToLevel, c.Talent.Index);
                    break;
                case CardKind.Passive:
                    if (!PassiveRules.Raise(s, c.Passive)) return false;
                    Build.Refresh(s);
                    s.Events.Add(SimEventType.PassiveRaised, c.Passive.Index, s.Player.Pos, c.ToLevel, c.Passive.Index);
                    break;
                case CardKind.Stat:
                    s.BonusMaxHp += Balance.StatCardMaxHp;
                    s.Player.MaxHp += Balance.StatCardMaxHp;
                    s.Player.Hp += Balance.StatCardMaxHp;
                    break;
            }
            s.Events.Add(SimEventType.CardChosen, index, s.Player.Pos, (float)c.Kind, c.Skill != null ? c.Skill.Index : -1);
            Next(s);
            return true;
        }

        /// <summary>다시 뽑기(판마다 2회).</summary>
        public static bool Reroll(RunState s)
        {
            if (s.Phase != RunPhase.ChoosingCard || s.RerollsLeft <= 0) return false;
            s.RerollsLeft--;
            CardGenerator.Generate(s);
            return true;
        }

        /// <summary>건너뛰기: 체력 15% 회복.</summary>
        public static bool Skip(RunState s)
        {
            if (s.Phase != RunPhase.ChoosingCard) return false;
            Player p = s.Player;
            p.Hp += p.MaxHp * Balance.SkipHealShare;
            if (p.Hp > p.MaxHp) p.Hp = p.MaxHp;
            Next(s);
            return true;
        }

        /// <summary>봉인(재능 "봉인의 인장"): 이 카드의 대상은 이번 판에 다시 안 나옴 → 카드를 새로 뽑음.</summary>
        public static bool Seal(RunState s, int index)
        {
            if (s.Phase != RunPhase.ChoosingCard || s.SealsLeft <= 0 || index < 0 || index >= s.OfferCount) return false;
            string key = s.Offer[index].Key;
            if (key == null || s.SealedCount >= s.Sealed.Length) return false;
            s.Sealed[s.SealedCount++] = key;
            s.SealsLeft--;
            CardGenerator.Generate(s);
            return true;
        }

        /// <summary>보류(재능 "붙드는 손"): 이 카드를 다음 레벨업에 다시 띄우고 지금은 나머지에서 고름.</summary>
        public static bool Hold(RunState s, int index)
        {
            if (s.Phase != RunPhase.ChoosingCard || s.HoldsLeft <= 0 || s.HasHeld || index < 0 || index >= s.OfferCount || s.OfferCount < 2) return false;
            Card c = s.Offer[index];
            if (c.Kind == CardKind.Stat || c.Kind == CardKind.Ultimate || c.IsBranch) return false;
            s.Held.CopyFrom(c);
            s.HasHeld = true;
            s.HoldsLeft--;
            for (int i = index; i < s.OfferCount - 1; i++) s.Offer[i].CopyFrom(s.Offer[i + 1]);
            s.OfferCount--;
            return true;
        }

        static void Next(RunState s)
        {
            s.PendingLevelUps--;
            if (s.PendingLevelUps < 0) s.PendingLevelUps = 0;
            s.OfferCount = 0;
            Pending.Resume(s); // 다음 레벨업 카드 → 영혼 → 합성 → 판
        }
    }
}
