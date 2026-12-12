using Vessel.Core.Content;
using Vessel.Core.Sim;
using Vessel.Core.Skills;
using Vessel.Core.Util;

namespace Vessel.Core.Growth
{
    /// <summary>
    /// 레벨업 카드 3장(재능 "네 번째 장"이면 4장) 뽑기 (기획서 4.2):
    /// - 종류 가중치 스킬 강화 40 · 새 스킬 25(칸이 차면 0) · 재능 20 · 패시브 15 · 스탯 0
    /// - 한 종류가 나오면 그 종류 가중치 절반, 같은 카드 중복 없음
    /// - Lv.2 카드 = 새 스킬 2 + 기본 스킬 강화 1 · Lv.3~5 카드는 새 스킬 1장 이상(낼 게 있으면)
    /// - 스킬 Lv.2 → Lv.3 강화는 분기 카드 A·B 두 장이 나란히 + 다른 1장
    /// - Lv.20부터 필살기 카드 보장(받을 때까지) · 낼 카드가 모자랄 때만 스탯 카드
    /// - 재능 카드 안에서는 Talents.Candidates의 가중치(직업 1 · 그릇 1 · 계승 0.5 × 등급)
    /// - 보류한 카드는 다음 카드 맨 앞에 다시 · 봉인한 대상은 이번 판에 다시 안 나옴
    /// - 합성 짝이면 FusionPair 표시. 같은 종류 안에서 고를 때 합성 재료는 ×3, 짝을 가졌으면 ×8 (M6, FusionRules.MaterialWeight)
    /// 할당 없음(카드 객체·후보 배열 재사용) — 레벨업은 Step 안에서 일어남.
    /// </summary>
    public static class CardGenerator
    {
        public static int Choices(RunState s)
        {
            int n = Balance.CardChoices + s.ExtraCards;
            return n > s.Offer.Length ? s.Offer.Length : n;
        }

        public static bool IsSealed(RunState s, string id)
        {
            for (int i = 0; i < s.SealedCount; i++) if (s.Sealed[i] == id) return true;
            return false;
        }

        public static void Generate(RunState s)
        {
            s.OfferCount = 0;
            Rng rng = s.CardRng;
            int cardLevel = s.CardLevel;
            int choices = Choices(s);

            int[] up = s.UpgradeCandidates;
            SkillDef[] fresh = s.NewSkillCandidates;
            int nUp = 0, nNew = 0;
            bool freeSlot = false;
            for (int i = 0; i < s.ActiveSlotLimit; i++)
            {
                SkillRuntime rt = s.Slots[i];
                if (rt.IsEmpty) { freeSlot = true; continue; }
                if (rt.Level < Balance.MaxSkillLevel && !IsSealed(s, rt.Def.Id)) up[nUp++] = i;
            }
            if (freeSlot)
            {
                string[] pool = s.Job.SkillPool;
                for (int k = 0; k < pool.Length; k++)
                {
                    SkillDef d = SkillCatalog.Get(pool[k]);
                    if (d != null && !s.SkillTaken(d) && !IsSealed(s, d.Id)) fresh[nNew++] = d;
                }
            }
            TalentDef[] tal = s.TalentCandidates;
            float[] talW = s.TalentWeights;
            int nTal = Talents.Candidates(s, tal, talW);
            PassiveDef[] pas = s.PassiveCandidates;
            int nPas = PassiveRules.Candidates(s, pas);

            // 보류한 카드가 아직 유효하면 맨 앞에
            if (s.HasHeld)
            {
                s.HasHeld = false;
                if (StillValid(s, s.Held))
                {
                    Card c = Add(s);
                    c.CopyFrom(s.Held);
                    Remove(s, c, up, ref nUp, fresh, ref nNew, tal, talW, ref nTal, pas, ref nPas);
                }
            }

            // 필살기 보장
            if (cardLevel >= Balance.UltimateCardLevel && s.Ultimate.IsEmpty && s.OfferCount < choices)
            {
                SkillDef ult = SkillCatalog.Get(s.Job.Ultimate);
                if (ult != null) Add(s).Set(CardKind.Ultimate, ult, -1, 0, 1, Branch.None, false, null, ult.L1);
            }

            // Lv.2 카드: 새 스킬 2 + 기본 스킬 강화 1
            if (cardLevel == 2)
            {
                for (int k = 0; k < 2 && nNew > 0 && s.OfferCount < choices; k++) TakeNew(s, rng, fresh, ref nNew);
                int basicAt = IndexOf(up, nUp, 0);
                if (basicAt >= 0 && s.OfferCount < choices) TakeUpgrade(s, up, ref nUp, basicAt, choices);
            }

            float wUp = Balance.CardWeightUpgrade, wNew = Balance.CardWeightNewSkill, wTal = Balance.CardWeightTalent, wPas = Balance.CardWeightPassive;
            int guard = 0;
            while (s.OfferCount < choices && guard++ < 32)
            {
                float a = nUp > 0 ? wUp : 0f, b = nNew > 0 ? wNew : 0f, c = nTal > 0 ? wTal : 0f, d = nPas > 0 ? wPas : 0f;
                float sum = a + b + c + d;
                if (sum <= 0f) break;
                float r = rng.Float01() * sum;
                if (r < a)
                {
                    float[] pw = s.PickWeights;
                    for (int i = 0; i < nUp; i++) pw[i] = FusionRules.MaterialWeight(s, s.Slots[up[i]].Def.Id);
                    int k = rng.PickWeighted(pw, nUp);
                    if (k < 0) k = 0;
                    if (TakeUpgrade(s, up, ref nUp, k, choices)) wUp *= 0.5f;
                }
                else if (r < a + b)
                {
                    TakeNew(s, rng, fresh, ref nNew);
                    wNew *= 0.5f;
                }
                else if (r < a + b + c)
                {
                    int k = rng.PickWeighted(talW, nTal);
                    if (k < 0) k = 0;
                    TalentDef t = tal[k];
                    tal[k] = tal[nTal - 1]; talW[k] = talW[nTal - 1]; nTal--;
                    Add(s).SetTalent(t, Talents.LevelOf(s, t));
                    wTal *= 0.5f;
                }
                else
                {
                    float[] pw = s.PickWeights;
                    for (int i = 0; i < nPas; i++) pw[i] = FusionRules.MaterialWeight(s, pas[i].Id);
                    int k = rng.PickWeighted(pw, nPas);
                    if (k < 0) k = 0;
                    PassiveDef p = pas[k];
                    pas[k] = pas[--nPas];
                    Add(s).SetPassive(p, PassiveRules.LevelOf(s, p));
                    wPas *= 0.5f;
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
                if (!HasKind(s, CardKind.NewSkill) && s.OfferCount < choices) TakeNew(s, rng, fresh, ref nNew);
            }

            // 낼 카드가 모자랄 때만 스탯
            if (s.OfferCount < choices) Add(s).Set(CardKind.Stat, null, -1, 0, 0, Branch.None, false, null, null);

            for (int i = 0; i < s.OfferCount; i++) s.Offer[i].FusionPair = FusionRules.IsPairMaterial(s, s.Offer[i].Key);
        }

        static Card Add(RunState s)
        {
            return s.Offer[s.OfferCount++];
        }

        static void TakeNew(RunState s, Rng rng, SkillDef[] fresh, ref int nNew)
        {
            float[] pw = s.PickWeights;
            for (int i = 0; i < nNew; i++) pw[i] = FusionRules.MaterialWeight(s, fresh[i].Id);
            int k = rng.PickWeighted(pw, nNew);
            if (k < 0) k = 0;
            SkillDef d = fresh[k];
            fresh[k] = fresh[--nNew];
            Add(s).Set(CardKind.NewSkill, d, -1, 0, 1, Branch.None, false, null, d.L1);
        }

        /// <summary>강화 후보 k를 카드로. Lv.2 → 3이면 A·B 두 장(자리가 2장 이상 남았을 때만). 꺼냈으면 true.</summary>
        static bool TakeUpgrade(RunState s, int[] up, ref int nUp, int k, int choices)
        {
            int slot = up[k];
            up[k] = up[--nUp];
            SkillRuntime rt = s.Slots[slot];
            int to = rt.Level + 1;
            if (to == 3)
            {
                if (choices - s.OfferCount < 2) return false;
                Add(s).Set(CardKind.SkillUpgrade, rt.Def, slot, rt.Level, 3, Branch.A, true, rt.Current, rt.Def.Stage(3, Branch.A));
                Add(s).Set(CardKind.SkillUpgrade, rt.Def, slot, rt.Level, 3, Branch.B, true, rt.Current, rt.Def.Stage(3, Branch.B));
                return true;
            }
            Add(s).Set(CardKind.SkillUpgrade, rt.Def, slot, rt.Level, to, rt.Branch, false, rt.Current, rt.Def.Stage(to, rt.Branch));
            return true;
        }

        /// <summary>보류해 둔 카드가 지금도 낼 수 있는가(그 사이 다른 길로 올랐으면 버림).</summary>
        static bool StillValid(RunState s, Card c)
        {
            switch (c.Kind)
            {
                case CardKind.SkillUpgrade:
                    return c.Slot >= 0 && c.Slot < s.Slots.Length && s.Slots[c.Slot].Def == c.Skill && s.Slots[c.Slot].Level == c.FromLevel && !c.IsBranch;
                case CardKind.NewSkill: return s.FreeSlot() >= 0 && !s.SkillTaken(c.Skill);
                case CardKind.Talent: return Talents.LevelOf(s, c.Talent) == c.FromLevel;
                case CardKind.Passive: return PassiveRules.LevelOf(s, c.Passive) == c.FromLevel;
            }
            return false;
        }

        /// <summary>보류 카드와 같은 대상을 후보에서 뺌(중복 방지).</summary>
        static void Remove(RunState s, Card c, int[] up, ref int nUp, SkillDef[] fresh, ref int nNew, TalentDef[] tal, float[] talW, ref int nTal, PassiveDef[] pas, ref int nPas)
        {
            for (int i = 0; i < nUp; i++) if (s.Slots[up[i]].Def == c.Skill && c.Kind == CardKind.SkillUpgrade) { up[i] = up[--nUp]; break; }
            for (int i = 0; i < nNew; i++) if (fresh[i] == c.Skill) { fresh[i] = fresh[--nNew]; break; }
            for (int i = 0; i < nTal; i++) if (tal[i] == c.Talent) { tal[i] = tal[nTal - 1]; talW[i] = talW[nTal - 1]; nTal--; break; }
            for (int i = 0; i < nPas; i++) if (pas[i] == c.Passive) { pas[i] = pas[--nPas]; break; }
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
