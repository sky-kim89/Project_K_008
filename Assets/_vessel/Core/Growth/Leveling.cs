using Vessel.Core.Content;
using Vessel.Core.Sim;
using Vessel.Core.Skills;

namespace Vessel.Core.Growth
{
    /// <summary>
    /// 경험치 → 레벨업 → 카드 대기열 → Phase = ChoosingCard (기획서 4.2·8.1).
    /// 카드 적용: 스킬 강화·새 스킬·필살기·스탯, 고른 직후 그 스킬 즉시 1회 발동 + SkillStageUp 사건.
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
                    rt.Current = SkillResolver.Resolve(rt.Def, rt.Level, rt.Branch);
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
                    u.Current = SkillResolver.Resolve(c.Skill, 1, Branch.None);
                    u.CooldownLeft = 0f;
                    s.Events.Add(SimEventType.SkillStageUp, RunState.UltimateSlot, s.Player.Pos, 1f, c.Skill.Index);
                    break;
                }
                case CardKind.Stat:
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

        static void Next(RunState s)
        {
            s.PendingLevelUps--;
            if (s.PendingLevelUps > 0) CardGenerator.Generate(s);
            else
            {
                s.PendingLevelUps = 0;
                s.OfferCount = 0;
                s.Phase = RunPhase.Playing;
            }
        }
    }
}
