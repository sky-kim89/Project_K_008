using Vessel.Core.Content;
using Vessel.Core.Sim;

namespace Vessel.Core.Growth
{
    /// <summary>
    /// 재능 목록(그릇 22 + 직업 6)과 판 안 규칙 (기획서 4.7, 계획 M3):
    /// - 그릇 재능 칸 4 (5번째는 카드에 안 나옴), 직업 재능은 칸 따로, 각 3단계
    /// - 풀: 첫 플레이어블 대상만, 그릇 재능은 해금했거나(UnlockId) 직업 궁합(AffinityJobs)이거나 처음부터(null)
    /// - 카드 안 종류 가중치: 직업 1.0 · 그릇 1.0 · 계승 0.5, 등급 가중치를 곱함, 전설은 판당 1개
    /// 후보 고르기는 틱 안(레벨업)에서 불리므로 할당 없음.
    /// </summary>
    public static class Talents
    {
        static TalentDef[] all;

        public static TalentDef[] All
        {
            get
            {
                if (all == null)
                {
                    TalentDef[] v = VesselTalents.Build(), j = JobTalents.Build();
                    all = new TalentDef[v.Length + j.Length];
                    for (int i = 0; i < v.Length; i++) all[i] = v[i];
                    for (int i = 0; i < j.Length; i++) all[v.Length + i] = j[i];
                    for (int i = 0; i < all.Length; i++) all[i].Index = i;
                }
                return all;
            }
        }

        public static TalentDef Get(string id)
        {
            var a = All;
            for (int i = 0; i < a.Length; i++) if (a[i].Id == id) return a[i];
            return null;
        }

        public static int LevelOf(RunState s, TalentDef d)
        {
            for (int i = 0; i < s.TalentCount; i++) if (s.Talents[i].Def == d) return s.Talents[i].Level;
            return 0;
        }

        public static int VesselCount(RunState s)
        {
            int n = 0;
            for (int i = 0; i < s.TalentCount; i++) if (s.Talents[i].Def.Kind == TalentKind.Vessel) n++;
            return n;
        }

        /// <summary>이 판에서 이 재능이 카드 풀에 들어오는가(해금·직업·첫 플레이어블).</summary>
        public static bool InPool(RunState s, TalentDef d)
        {
            if (!d.InFirstPlayable) return false;
            switch (d.Kind)
            {
                case TalentKind.Job: return d.Job == s.Job.Id;
                case TalentKind.Inherited: return false; // 계승 재능은 첫 플레이어블 밖
                case TalentKind.Vessel:
                    if (d.UnlockId == null) return true;
                    for (int i = 0; i < d.AffinityJobs.Length; i++) if (d.AffinityJobs[i] == s.Job.Id) return true;
                    string[] open = s.Config.UnlockedTalents;
                    if (open != null) for (int i = 0; i < open.Length; i++) if (open[i] == d.UnlockId) return true;
                    return false;
            }
            return false;
        }

        /// <summary>재능 카드 후보(다음 단계를 얻을 수 있는 것)와 가중치. 수 반환.</summary>
        public static int Candidates(RunState s, TalentDef[] outDefs, float[] outWeights)
        {
            var a = All;
            int n = 0;
            bool vesselFull = VesselCount(s) >= Balance.VesselTalentSlots;
            for (int i = 0; i < a.Length && n < outDefs.Length; i++)
            {
                TalentDef d = a[i];
                if (!InPool(s, d) || CardGenerator.IsSealed(s, d.Id)) continue;
                int lv = LevelOf(s, d);
                if (lv >= d.MaxLevel) continue;
                if (lv == 0 && d.Kind == TalentKind.Vessel && vesselFull) continue;
                if (lv == 0 && d.Rarity == TalentRarity.Legendary && s.LegendaryTaken >= 1) continue;
                float w = d.Kind == TalentKind.Job ? Balance.TalentKindWeightJob : d.Kind == TalentKind.Inherited ? Balance.TalentKindWeightInherited : Balance.TalentKindWeightVessel;
                w *= d.Rarity == TalentRarity.Legendary ? Balance.TalentRarityLegendary : d.Rarity == TalentRarity.Rare ? Balance.TalentRarityRare : Balance.TalentRarityCommon;
                outDefs[n] = d;
                outWeights[n] = w;
                n++;
            }
            return n;
        }

        /// <summary>재능 한 단계 올림(없으면 1단계로 얻음). 늘어난 다시 뽑기·봉인·보류는 바로 지급. 수정치 반영은 Build.Refresh.</summary>
        public static bool Raise(RunState s, TalentDef d)
        {
            OwnedTalent owned = null;
            for (int i = 0; i < s.TalentCount; i++) if (s.Talents[i].Def == d) owned = s.Talents[i];
            if (owned == null)
            {
                if (s.TalentCount >= s.Talents.Length) return false;
                if (d.Kind == TalentKind.Vessel && VesselCount(s) >= Balance.VesselTalentSlots) return false;
                owned = s.Talents[s.TalentCount++];
                owned.Def = d;
                owned.Level = 0;
                if (d.Rarity == TalentRarity.Legendary) s.LegendaryTaken++;
            }
            if (owned.Level >= d.MaxLevel) return false;
            Modifier[] before = d.At(owned.Level);
            owned.Level++;
            Modifier[] after = d.At(owned.Level);
            s.RerollsLeft += Delta(before, after, ModStat.Rerolls);
            s.SealsLeft += Delta(before, after, ModStat.SealCharges);
            s.HoldsLeft += Delta(before, after, ModStat.HoldCharges);
            return true;
        }

        static int Delta(Modifier[] before, Modifier[] after, ModStat stat)
        {
            return Util.MathX.RoundToInt(Modifier.Sum(after, stat) - Modifier.Sum(before, stat));
        }
    }

    /// <summary>패시브 판 안 규칙: 칸 4(각인으로 5), 새로 얻거나 +1, 최대 3단계.</summary>
    public static class PassiveRules
    {
        public static int LevelOf(RunState s, PassiveDef d)
        {
            for (int i = 0; i < s.PassiveCount; i++) if (s.Passives[i].Def == d) return s.Passives[i].Level;
            return 0;
        }

        public static bool Has(RunState s, string id)
        {
            for (int i = 0; i < s.PassiveCount; i++) if (s.Passives[i].Def.Id == id) return true;
            return false;
        }

        public static int Candidates(RunState s, PassiveDef[] outDefs)
        {
            var a = Passives.All;
            int n = 0;
            bool full = s.PassiveCount >= s.PassiveSlotLimit;
            for (int i = 0; i < a.Length && n < outDefs.Length; i++)
            {
                PassiveDef d = a[i];
                if (d.Job != "" && d.Job != s.Job.Id) continue;
                if (CardGenerator.IsSealed(s, d.Id)) continue;
                int lv = LevelOf(s, d);
                if (lv >= d.MaxLevel || (lv == 0 && full)) continue;
                outDefs[n++] = d;
            }
            return n;
        }

        public static bool Raise(RunState s, PassiveDef d)
        {
            for (int i = 0; i < s.PassiveCount; i++)
            {
                OwnedPassive o = s.Passives[i];
                if (o.Def != d) continue;
                if (o.Level >= d.MaxLevel) return false;
                o.Level++;
                return true;
            }
            if (s.PassiveCount >= s.PassiveSlotLimit) return false;
            OwnedPassive n = s.Passives[s.PassiveCount++];
            n.Def = d;
            n.Level = 1;
            return true;
        }
    }
}
