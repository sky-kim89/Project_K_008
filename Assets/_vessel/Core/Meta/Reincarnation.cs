using Vessel.Core.Content;

namespace Vessel.Core.Meta
{
    /// <summary>
    /// 윤회 단계 (기획서 5.2): 판이 끝날 때마다 윤회 경험치 1. 단계 1~10은 1판, 11~30은 2판, 31~60은 3판에 1단계 (정함 —
    /// 기획서 "초반엔 1판 = 1단계, 뒤로 갈수록 2~3판에 1단계").
    /// 단계당 기본 스탯(최대 체력·피해): 1~10 +3%, 11~30 +2%, 31~60 +1% → 10단계 +30%, 30단계 +70%, 60단계 +100%.
    /// 전생의 기억(환생 5회 → 기본 스킬 Lv.2 시작)은 Unlocks의 feature:past_life.
    /// </summary>
    public static class Reincarnation
    {
        public static int XpForNext(int stage)
        {
            int next = stage + 1;
            return next <= 10 ? 1 : next <= 30 ? 2 : 3;
        }

        public static float StagePct(int stage)
        {
            return stage <= 10 ? 0.03f : stage <= 30 ? 0.02f : 0.01f;
        }

        /// <summary>stage까지의 누적 보너스(0.3 = +30%).</summary>
        public static float StageBonus(int stage)
        {
            float v = 0f;
            for (int k = 1; k <= stage && k <= Balance.RebirthMaxStage; k++) v += StagePct(k);
            return v;
        }

        /// <summary>윤회 경험치를 더하고 오른 단계 수를 돌려줌.</summary>
        public static int AddXp(MetaState m, int xp)
        {
            int ups = 0;
            m.RebirthXp += xp;
            while (m.RebirthStage < Balance.RebirthMaxStage && m.RebirthXp >= XpForNext(m.RebirthStage))
            {
                m.RebirthXp -= XpForNext(m.RebirthStage);
                m.RebirthStage++;
                ups++;
            }
            if (m.RebirthStage >= Balance.RebirthMaxStage) m.RebirthXp = 0;
            return ups;
        }
    }
}
