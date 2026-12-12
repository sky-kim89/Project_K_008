using Vessel.Core.Content;
using Vessel.Core.Sim;
using Vessel.Core.Skills;
using Vessel.Core.Util;

namespace Vessel.Core.Growth
{
    /// <summary>
    /// 레벨업 카드 3장 뽑기 (기획서 4.2):
    /// - 종류 가중치 스킬 강화 40 · 새 스킬 25(칸이 차면 0) · 재능 20 · 패시브 15(재능·패시브 풀은 M3 — 지금 후보 0) · 스탯 0
    /// - 한 종류가 나오면 그 종류 가중치 절반, 같은 카드 중복 없음
    /// - Lv.2 카드 = 새 스킬 2 + 기본 스킬 강화 1 · Lv.3~5 카드는 새 스킬 1장 이상(낼 게 있으면)
    /// - 스킬 Lv.2 → Lv.3 강화는 분기 카드 A·B 두 장이 나란히 + 다른 1장
    /// - Lv.20부터 필살기 카드 보장(받을 때까지) · 낼 카드가 모자랄 때만 스탯 카드
    /// 할당 없음(카드 객체·후보 배열 재사용).
    /// </summary>
    public static class CardGenerator
    {
        public static void Generate(RunState s)
        {
            s.OfferCount = 0;
            Rng rng = s.CardRng;
            int cardLevel = s.CardLevel;

            int[] up = s.UpgradeCandidates;
            SkillDef[] fresh = s.NewSkillCandidates;
            int nUp = 0, nNew = 0;
            bool freeSlot = false;
            for (int i = 0; i < s.ActiveSlotLimit; i++)
            {
                SkillRuntime rt = s.Slots[i];
                if (rt.IsEmpty) { freeSlot = true; continue; }
                if (rt.Level < Balance.MaxSkillLevel) up[nUp++] = i;
            }
            if (freeSlot)
            {
                string[] pool = s.Job.SkillPool;
                for (int k = 0; k < pool.Length; k++)
                {
                    SkillDef d = SkillCatalog.Get(pool[k]);
                    if (d != null && s.FindSlot(d) < 0) fresh[nNew++] = d;
                }
            }

            // 필살기 보장
            if (cardLevel >= Balance.UltimateCardLevel && s.Ultimate.IsEmpty)
            {
                SkillDef ult = SkillCatalog.Get(s.Job.Ultimate);
                if (ult != null) Add(s).Set(CardKind.Ultimate, ult, -1, 0, 1, Branch.None, false, null, ult.L1);
            }

            // Lv.2 카드: 새 스킬 2 + 기본 스킬 강화 1
            if (cardLevel == 2)
            {
                for (int k = 0; k < 2 && nNew > 0; k++) TakeNew(s, rng, fresh, ref nNew);
                int basicAt = IndexOf(up, nUp, 0);
                if (basicAt >= 0 && s.OfferCount < Balance.CardChoices) TakeUpgrade(s, up, ref nUp, basicAt);
            }

            float wUp = Balance.CardWeightUpgrade, wNew = Balance.CardWeightNewSkill;
            int guard = 0;
            while (s.OfferCount < Balance.CardChoices && guard++ < 32)
            {
                float a = nUp > 0 ? wUp : 0f, b = nNew > 0 ? wNew : 0f;
                if (a + b <= 0f) break;
                if (rng.Float01() * (a + b) < a)
                {
                    int k = rng.Range(0, nUp);
                    if (TakeUpgrade(s, up, ref nUp, k)) wUp *= 0.5f;
                }
                else
                {
                    TakeNew(s, rng, fresh, ref nNew);
                    wNew *= 0.5f;
                }
            }

            // Lv.3~5: 새 스킬 1장 이상
            if (cardLevel >= 3 && cardLevel <= 5 && nNew > 0 && !HasKind(s, CardKind.NewSkill))
            {
                for (int i = s.OfferCount - 1; i >= 0; i--)
                {
                    Card c = s.Offer[i];
                    if (c.IsBranch || c.Kind == CardKind.Ultimate) continue;
                    int k = rng.Range(0, nNew);
                    SkillDef d = fresh[k];
                    fresh[k] = fresh[--nNew];
                    c.Set(CardKind.NewSkill, d, -1, 0, 1, Branch.None, false, null, d.L1);
                    break;
                }
                if (!HasKind(s, CardKind.NewSkill) && s.OfferCount < Balance.CardChoices) TakeNew(s, rng, fresh, ref nNew);
            }

            // 낼 카드가 모자랄 때만 스탯
            if (s.OfferCount < Balance.CardChoices) Add(s).Set(CardKind.Stat, null, -1, 0, 0, Branch.None, false, null, null);
        }

        static Card Add(RunState s)
        {
            return s.Offer[s.OfferCount++];
        }

        static void TakeNew(RunState s, Rng rng, SkillDef[] fresh, ref int nNew)
        {
            int k = rng.Range(0, nNew);
            SkillDef d = fresh[k];
            fresh[k] = fresh[--nNew];
            Add(s).Set(CardKind.NewSkill, d, -1, 0, 1, Branch.None, false, null, d.L1);
        }

        /// <summary>강화 후보 k를 카드로. Lv.2 → 3이면 A·B 두 장(자리가 2장 이상 남았을 때만). 꺼냈으면 true.</summary>
        static bool TakeUpgrade(RunState s, int[] up, ref int nUp, int k)
        {
            int slot = up[k];
            up[k] = up[--nUp];
            SkillRuntime rt = s.Slots[slot];
            int to = rt.Level + 1;
            if (to == 3)
            {
                if (Balance.CardChoices - s.OfferCount < 2) return false;
                Add(s).Set(CardKind.SkillUpgrade, rt.Def, slot, rt.Level, 3, Branch.A, true, rt.Current, rt.Def.Stage(3, Branch.A));
                Add(s).Set(CardKind.SkillUpgrade, rt.Def, slot, rt.Level, 3, Branch.B, true, rt.Current, rt.Def.Stage(3, Branch.B));
                return true;
            }
            Add(s).Set(CardKind.SkillUpgrade, rt.Def, slot, rt.Level, to, rt.Branch, false, rt.Current, rt.Def.Stage(to, rt.Branch));
            return true;
        }

        static int IndexOf(int[] arr, int n, int value)
        {
            for (int i = 0; i < n; i++) if (arr[i] == value) return i;
            return -1;
        }

        static bool HasKind(RunState s, CardKind kind)
        {
            for (int i = 0; i < s.OfferCount; i++) if (s.Offer[i].Kind == kind) return true;
            return false;
        }
    }
}
