using Vessel.Core.Content;
using Vessel.Core.Sim;
using Vessel.Core.Skills;

namespace Vessel.Core.Growth
{
    /// <summary>
    /// 합성 규칙 (기획서 4.9, 계획 M3 Fusion): 영혼로 불씨를 주우면 Phase = ChoosingFusion.
    /// 가능한 합성(재료 A = Lv.5 완성, 재료 B 조건)이 있으면 최대 3개 중 택1, 넘기거나 없으면 스킬 강화 1 + HP 30%.
    /// 결과 스킬은 재료 A의 갈래 모양을 유지(결과 def가 A의 그 갈래 Lv.5 값에서 만들어짐). 융합은 재료 B 칸이 비워짐.
    /// 합성 결과는 다시 재료가 못 됨(결과 id가 재료 id와 다름).
    /// Find는 틱 안(불씨를 주운 틱)에서 불리므로 할당 없음.
    /// </summary>
    public static class FusionRules
    {
        /// <summary>지금 가능한 합성을 FusionOffer에 채움. 수 반환.</summary>
        public static int Find(RunState s)
        {
            int n = 0;
            var all = Fusions.All;
            for (int i = 0; i < all.Length && n < s.FusionOffer.Length; i++)
            {
                FusionDef f = all[i];
                int a = CompletedSlot(s, f.SkillA);
                if (a < 0) continue;
                int b = -1;
                switch (f.Kind)
                {
                    case FusionKind.Awaken: if (!PassiveRules.Has(s, f.MaterialB)) continue; break;
                    case FusionKind.Mutate: if (!SoulRules.Has(s, f.MaterialB)) continue; break;
                    case FusionKind.Merge: b = CompletedSlot(s, f.MaterialB); if (b < 0) continue; break;
                }
                FusionOption o = s.FusionOffer[n++];
                o.Def = f;
                o.SlotA = a;
                o.SlotB = b;
                o.Result = f.ResultFor(s.Slots[a].Branch);
            }
            s.FusionOfferCount = n;
            return n;
        }

        static int CompletedSlot(RunState s, string id)
        {
            for (int i = 0; i < Balance.MaxSlots; i++)
            {
                SkillRuntime rt = s.Slots[i];
                if (!rt.IsEmpty && rt.Def.Id == id && rt.Level >= Balance.MaxSkillLevel) return i;
            }
            return -1;
        }

        /// <summary>
        /// 카드 뽑기 가중치(M6): 이 직업에서 모을 수 있는 합성의 재료면 ×3(CardWeightFusionMaterial), 짝을 이미 가졌으면 ×8, 아니면 1.
        /// 직업 풀에 없는 스킬이 재료인 합성은 안 셈(다른 직업 재료는 못 모으므로).
        /// </summary>
        public static float MaterialWeight(RunState s, string id)
        {
            if (id == null) return 1f;
            if (IsPairMaterial(s, id)) return Balance.CardWeightFusionPair;
            var all = Fusions.All;
            for (int i = 0; i < all.Length; i++)
            {
                FusionDef f = all[i];
                if (f.SkillA != id && f.MaterialB != id) continue;
                if (!InPool(s, f.SkillA)) continue;
                if (f.Kind == FusionKind.Merge && !InPool(s, f.MaterialB)) continue;
                return Balance.CardWeightFusionMaterial;
            }
            return 1f;
        }

        static bool InPool(RunState s, string skillId)
        {
            string[] pool = s.Job.SkillPool;
            for (int i = 0; i < pool.Length; i++) if (pool[i] == skillId) return true;
            return false;
        }

        /// <summary>카드에 "짝" 고리: 이 스킬·패시브가 어떤 합성의 재료이고, 그 짝을 이미 가졌는가.</summary>
        public static bool IsPairMaterial(RunState s, string id)
        {
            if (id == null) return false;
            var all = Fusions.All;
            for (int i = 0; i < all.Length; i++)
            {
                FusionDef f = all[i];
                if (f.SkillA == id && HasMaterial(s, f.Kind, f.MaterialB)) return true;
                if (f.MaterialB == id && HasSkill(s, f.SkillA)) return true;
            }
            return false;
        }

        static bool HasMaterial(RunState s, FusionKind kind, string id)
        {
            switch (kind)
            {
                case FusionKind.Awaken: return PassiveRules.Has(s, id);
                case FusionKind.Mutate: return SoulRules.Has(s, id);
                default: return HasSkill(s, id);
            }
        }

        static bool HasSkill(RunState s, string id)
        {
            for (int i = 0; i < Balance.MaxSlots; i++) if (!s.Slots[i].IsEmpty && s.Slots[i].Def.Id == id) return true;
            return false;
        }

        /// <summary>합성 index 실행. 잘못된 index면 false.</summary>
        public static bool Choose(RunState s, int index)
        {
            if (s.Phase != RunPhase.ChoosingFusion || index < 0 || index >= s.FusionOfferCount) return false;
            FusionOption o = s.FusionOffer[index];
            SkillRuntime a = s.Slots[o.SlotA];
            SkillDef from = a.Def;
            Branch branch = a.Branch;
            a.Def = o.Result;
            a.Level = Balance.MaxSkillLevel;
            a.Branch = branch;
            if (from.Index >= 0 && from.Index < s.ConsumedSkills.Length) s.ConsumedSkills[from.Index] = true;
            if (o.Def.Kind == FusionKind.Merge && o.SlotB >= 0)
            {
                SkillRuntime b = s.Slots[o.SlotB];
                if (b.Def != null && b.Def.Index >= 0 && b.Def.Index < s.ConsumedSkills.Length) s.ConsumedSkills[b.Def.Index] = true;
                a.DamageDealt += b.DamageDealt;
                b.Clear(); // 칸 1개 반환
                if (s.DodgeSkillSlot == o.SlotB) s.DodgeSkillSlot = -1;
            }
            if (s.DodgeSkillSlot == o.SlotA && !o.Result.IsMovement) s.DodgeSkillSlot = -1;
            s.FusionsDone.Add(o.Def);
            s.PendingEmbers--;
            Build.Refresh(s);
            SkillSystem.CastNow(s, o.SlotA); // 바뀐 모양을 바로 봄
            s.Events.Add(SimEventType.FusionDone, o.SlotA, s.Player.Pos, o.Def.Index, o.Result.Index);
            Pending.Resume(s);
            return true;
        }

        /// <summary>넘기기(또는 맞는 합성이 없을 때): 스킬 강화 1 + HP 30%.</summary>
        public static bool Skip(RunState s)
        {
            if (s.Phase != RunPhase.ChoosingFusion) return false;
            int slot = FallbackSlot(s);
            if (slot >= 0)
            {
                SkillRuntime rt = s.Slots[slot];
                rt.Level++;
                Build.Refresh(s);
                SkillSystem.CastNow(s, slot);
                s.Events.Add(SimEventType.SkillStageUp, slot, s.Player.Pos, rt.Level, rt.Def.Index);
            }
            Player p = s.Player;
            p.Hp += p.MaxHp * Balance.FusionFallbackHeal;
            if (p.Hp > p.MaxHp) p.Hp = p.MaxHp;
            s.PendingEmbers--;
            s.Events.Add(SimEventType.FusionDone, slot, p.Pos, -1f, -1);
            Pending.Resume(s);
            return true;
        }

        /// <summary>
        /// 넘기기 강화 대상: 합성 재료(MaterialWeight > 1)인 칸을 먼저(M6: 다음 불씨에 합성이 되게), 그다음 기본 칸부터 차례로
        /// Lv.5 미만인 첫 칸. Lv.2 → 3은 갈래를 골라야 하므로 건너뜀(없으면 강화 없음, 정함).
        /// </summary>
        public static int FallbackSlot(RunState s)
        {
            for (int i = 0; i < s.ActiveSlotLimit; i++)
            {
                SkillRuntime rt = s.Slots[i];
                if (rt.IsEmpty || rt.Def.IsFusion || rt.Level >= Balance.MaxSkillLevel || rt.Level == 2) continue;
                if (MaterialWeight(s, rt.Def.Id) > 1f) return i;
            }
            for (int i = 0; i < s.ActiveSlotLimit; i++)
            {
                SkillRuntime rt = s.Slots[i];
                if (rt.IsEmpty || rt.Def.IsFusion || rt.Level >= Balance.MaxSkillLevel || rt.Level == 2) continue;
                return i;
            }
            return -1;
        }
    }

    /// <summary>
    /// 쌓인 선택을 차례로 띄움: 레벨업 카드 → 영혼 → 합성. 다 끝나면 Playing.
    /// Step 끝(주운 틱)과 선택이 끝날 때마다 부름.
    /// </summary>
    public static class Pending
    {
        public static void Resume(RunState s)
        {
            if (s.Phase == RunPhase.Ended) return;
            if (s.PendingLevelUps > 0)
            {
                s.Phase = RunPhase.ChoosingCard;
                CardGenerator.Generate(s);
                return;
            }
            if (s.PendingSoulCount > 0) { s.Phase = RunPhase.ChoosingSoul; return; }
            if (s.PendingEmbers > 0)
            {
                FusionRules.Find(s);
                s.Phase = RunPhase.ChoosingFusion; // 맞는 합성이 0개여도 멈춰서 "넘기기(강화 1 + HP 30%)"를 보여 줌
                return;
            }
            bool closing = s.Phase == RunPhase.ChoosingCard || s.Phase == RunPhase.ChoosingSoul || s.Phase == RunPhase.ChoosingFusion;
            s.Phase = RunPhase.Playing;
            if (closing)
            {
                // M7a: 창이 다 닫히고 판으로 돌아가는 순간 잠깐 무적(하늘 "카드 선택하고 잠깐 무적") — 보이는 쪽은 무적 깜빡임
                Player pl = s.Player;
                if (pl.IFrames < Balance.AfterChoiceIFrames) pl.IFrames = Balance.AfterChoiceIFrames;
                s.Events.Add(SimEventType.ChoiceShield, 0, pl.Pos, Balance.AfterChoiceIFrames);
            }
        }
    }
}
