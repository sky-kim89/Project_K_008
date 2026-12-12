using Vessel.Core.Meta;
using Vessel.Core.Sim;

namespace Vessel.Core.Bot
{
    /// <summary>
    /// 판 밖 봇 (계획 M4): 판이 끝나면 보상 반영 → 살 수 있는 가장 싼 각인부터 계속 구매 → 다음 판.
    /// 구역: 열린 것 중 가장 높은 곳(첫 플레이어블은 1구역뿐), 2번 연속 실패하면 한 단계 아래.
    /// 직업: 원하는 직업이 열렸으면 그것, 아니면 검사(IgnoreJobLocks면 처음부터 원하는 직업 — 밸런스 표용).
    /// </summary>
    public sealed class MetaBot
    {
        public readonly MetaState Meta;
        public string PreferredJob = "swordsman";
        public bool IgnoreJobLocks;
        public CardPolicy Policy = CardPolicy.FocusBasic;
        int failStreak, zoneDrop;

        public MetaBot(MetaState meta) { Meta = meta; }

        public string NextJob()
        {
            return IgnoreJobLocks || Unlocks.JobOpen(Meta, PreferredJob) ? PreferredJob : "swordsman";
        }

        public int NextZone()
        {
            int z = Unlocks.HighestZone(Meta) - zoneDrop;
            return z < 1 ? 1 : z;
        }

        public RunConfig NextConfig(ulong seed)
        {
            var c = Rewards.MakeConfig(Meta, NextJob(), NextZone(), seed);
            c.AutoUltimate = true;
            return c;
        }

        /// <summary>판 하나: 설정 → 봇 플레이 → 보상 → 각인 구매. 돌려준 결과·보상은 리포트용.</summary>
        public RewardSummary PlayOne(ulong seed, out RunResult result, out RunBot bot)
        {
            var sim = new RunSim(NextConfig(seed));
            bot = new RunBot(seed, Policy);
            result = bot.Play(sim);
            RewardSummary sum = Rewards.Apply(Meta, result);
            if (result.Victory) { failStreak = 0; zoneDrop = 0; }
            else if (++failStreak >= 2) { failStreak = 0; zoneDrop++; }
            BuyCheapest();
            return sum;
        }

        /// <summary>살 수 있는 가장 싼 각인부터 혼불이 떨어질 때까지.</summary>
        public int BuyCheapest()
        {
            int bought = 0;
            while (true)
            {
                Content.ImprintDef best = null;
                int bestPrice = int.MaxValue;
                var all = Content.ImprintTable.All;
                for (int i = 0; i < all.Length; i++)
                {
                    if (!Imprints.CanBuy(Meta, all[i])) continue;
                    int p = Imprints.NextPrice(Meta, all[i]);
                    if (p < bestPrice) { bestPrice = p; best = all[i]; }
                }
                if (best == null || !Imprints.Buy(Meta, best.Id)) return bought;
                bought++;
            }
        }
    }
}
