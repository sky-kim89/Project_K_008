using Vessel.Core.Content;
using Vessel.Core.Sim;
using Vessel.Core.Util;

namespace Vessel.Core.Growth
{
    /// <summary>
    /// 영혼 흡수 규칙 (기획서 4.8, 계획 M3 Souls): 주우면 Phase = ChoosingSoul → 담기 / 태우기 / (칸이 찼으면) 교체.
    /// 같은 영혼을 또 담으면 칸을 안 쓰고 영혼 Lv +1 (최대 5). 담으면 Build.Refresh로 보너스·몸 변화가 바로 적용.
    /// (Growth.Souls 대신 SoulRules: Content.Souls 목록과 이름이 겹쳐서)
    /// </summary>
    public static class SoulRules
    {
        /// <summary>지금 고르고 있는 영혼(대기열 맨 앞). 없으면 null.</summary>
        public static SoulDef Current(RunState s)
        {
            return s.PendingSoulCount > 0 ? Souls.All[s.PendingSouls[0]] : null;
        }

        public static int SlotOf(RunState s, SoulDef d)
        {
            for (int i = 0; i < s.SoulCount; i++) if (s.Souls[i].Def == d) return i;
            return -1;
        }

        public static bool Has(RunState s, string id)
        {
            for (int i = 0; i < s.SoulCount; i++) if (s.Souls[i].Def.Id == id) return true;
            return false;
        }

        /// <summary>담기에 칸이 필요한데 칸이 다 찼는가(같은 영혼이면 칸이 필요 없음).</summary>
        public static bool NeedsReplace(RunState s)
        {
            SoulDef d = Current(s);
            return d != null && SlotOf(s, d) < 0 && s.SoulCount >= s.SoulSlotLimit;
        }

        /// <summary>영혼 선택. Absorb(칸이 차 있고 새 영혼이면 false) / Burn / Replace(replaceSlot).</summary>
        public static bool Choose(RunState s, SoulAction action, int replaceSlot)
        {
            if (s.Phase != RunPhase.ChoosingSoul || s.PendingSoulCount == 0) return false;
            SoulDef d = Current(s);
            int have = SlotOf(s, d);
            bool absorbed = false;
            switch (action)
            {
                case SoulAction.Absorb:
                    if (have >= 0)
                    {
                        if (s.Souls[have].Level < Balance.SoulMaxLevel) s.Souls[have].Level++;
                        absorbed = true;
                    }
                    else if (s.SoulCount < s.SoulSlotLimit)
                    {
                        OwnedSoul o = s.Souls[s.SoulCount++];
                        o.Def = d;
                        o.Level = 1;
                        absorbed = true;
                    }
                    else return false; // 칸이 참: 교체나 태우기를 골라야 함
                    break;
                case SoulAction.Replace:
                    if (have >= 0) { if (s.Souls[have].Level < Balance.SoulMaxLevel) s.Souls[have].Level++; absorbed = true; break; }
                    if (replaceSlot < 0 || replaceSlot >= s.SoulCount) return false;
                    s.Souls[replaceSlot].Def = d;
                    s.Souls[replaceSlot].Level = 1;
                    absorbed = true;
                    break;
                case SoulAction.Burn:
                    float xp = Balance.XpToNext(s.Level) * Balance.SoulBurnXpShare;
                    s.Xp += xp;
                    s.TotalXp += xp;
                    s.Events.Add(SimEventType.SoulBurned, d.Index, s.Player.Pos, xp, d.Index);
                    break;
            }
            Dequeue(s);
            if (absorbed)
            {
                s.SoulsTaken.Add(d.Id);
                s.LookKey = d.LookKey;
                float before = s.BodyScale;
                Build.Refresh(s);
                int lv = s.Souls[SlotOf(s, d)].Level;
                // Value = 영혼 Lv, Arg = 영혼 번호. 몸 크기 변화는 BodyScale(전 → 후)로 화면이 0.3초 연출
                s.Events.Add(SimEventType.SoulAbsorbed, d.Index, s.Player.Pos, lv, MathX.RoundToInt((s.BodyScale - before) * 1000f));
            }
            Pending.Resume(s);
            return true;
        }

        static void Dequeue(RunState s)
        {
            for (int i = 1; i < s.PendingSoulCount; i++) s.PendingSouls[i - 1] = s.PendingSouls[i];
            s.PendingSoulCount--;
        }

        /// <summary>대기열에 영혼 하나(주운 순간). 가득 차면 버림.</summary>
        public static void Enqueue(RunState s, int soulIndex)
        {
            if (soulIndex < 0 || s.PendingSoulCount >= s.PendingSouls.Length) return;
            s.PendingSouls[s.PendingSoulCount++] = soulIndex;
        }
    }
}
