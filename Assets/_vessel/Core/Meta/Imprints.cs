using Vessel.Core.Content;
using Vessel.Core.Sim;

namespace Vessel.Core.Meta
{
    /// <summary>
    /// 혼의 각인 상점 규칙 (기획서 5.5): 혼불로 즉시 구매, 전부 되돌리기(전액 환불),
    /// MetaState → 판 안 보너스(MetaBonuses) 변환 — 윤회 단계·전생의 기억·해금 칸도 여기서 같이 얹음.
    /// (각인 목록은 Content.ImprintTable)
    /// </summary>
    public static class Imprints
    {
        /// <summary>다음 단계 가격. 최고 단계면 -1.</summary>
        public static int NextPrice(MetaState m, ImprintDef d)
        {
            int lv = m.ImprintLevel(d.Id);
            return lv >= d.MaxLevel ? -1 : d.Prices[lv];
        }

        public static bool CanBuy(MetaState m, ImprintDef d)
        {
            if (d == null || !d.Active) return false;
            int price = NextPrice(m, d);
            return price > 0 && m.Embers >= price;
        }

        /// <summary>한 단계 구매. 혼불이 모자라거나 최고 단계거나 첫 플레이어블에서 막힌 각인이면 false.</summary>
        public static bool Buy(MetaState m, string id)
        {
            ImprintDef d = ImprintTable.Get(id);
            if (!CanBuy(m, d)) return false;
            m.Embers -= NextPrice(m, d);
            m.Imprints[id] = m.ImprintLevel(id) + 1;
            return true;
        }

        /// <summary>지금까지 각인에 쓴 혼불 합계.</summary>
        public static int Spent(MetaState m)
        {
            int sum = 0;
            foreach (var kv in m.Imprints)
            {
                ImprintDef d = ImprintTable.Get(kv.Key);
                if (d == null) continue;
                for (int i = 0; i < kv.Value && i < d.Prices.Length; i++) sum += d.Prices[i];
            }
            return sum;
        }

        /// <summary>전부 되돌리기: 쓴 혼불 전액을 돌려주고 단계를 0으로. 돌려준 양 반환.</summary>
        public static int RefundAll(MetaState m)
        {
            int back = Spent(m);
            m.Embers += back;
            m.Imprints.Clear();
            return back;
        }

        static float Total(MetaState m, ImprintStat stat)
        {
            float v = 0f;
            var all = ImprintTable.All;
            for (int i = 0; i < all.Length; i++) if (all[i].Stat == stat) v += all[i].PerLevel * m.ImprintLevel(all[i].Id);
            return v;
        }

        /// <summary>판 시작에 넣을 보너스: 각인 + 윤회 단계 + 전생의 기억 + 해금한 영혼 칸.</summary>
        public static MetaBonuses ToBonuses(MetaState m)
        {
            var b = new MetaBonuses
            {
                MaxHpPct = Total(m, ImprintStat.MaxHp),
                DamagePct = Total(m, ImprintStat.Damage),
                MoveSpeedPct = Total(m, ImprintStat.MoveSpeed),
                PickupPct = Total(m, ImprintStat.Pickup),
                XpPct = Total(m, ImprintStat.Xp),
                CooldownPct = Total(m, ImprintStat.Cooldown),
                SoulDropPct = Total(m, ImprintStat.SoulDrop),
                ExtraRerolls = Util.MathX.RoundToInt(Total(m, ImprintStat.Reroll)),
                Revives = Util.MathX.RoundToInt(Total(m, ImprintStat.Revive)),
                ExtraActiveSlots = Util.MathX.RoundToInt(Total(m, ImprintStat.ActiveSlot)),
                ExtraPassiveSlots = Util.MathX.RoundToInt(Total(m, ImprintStat.PassiveSlot)),
                StartLevels = Util.MathX.RoundToInt(Total(m, ImprintStat.StartLevel)),
                RebirthStatPct = Reincarnation.StageBonus(m.RebirthStage),
                StartBasicLevel = m.IsUnlocked(Unlocks.PastLife) ? 2 : 1,
                ExtraSoulSlots = (m.IsUnlocked("soulslot:4") ? 1 : 0) + (m.IsUnlocked("soulslot:5") ? 1 : 0),
            };
            return b;
        }

        /// <summary>혼불 획득 배율(혼불 냄새).</summary>
        public static float EmberMul(MetaState m) { return 1f + Total(m, ImprintStat.Embers); }
    }
}
