using System.Collections.Generic;
using Vessel.Core.Content;

namespace Vessel.Core.Meta
{
    /// <summary>해금 판정: Content.UnlockTable의 조건(AND)을 MetaState에 대 보고 새로 열린 대상을 Unlocked에 넣음.</summary>
    public static class Unlocks
    {
        public const string PastLife = "feature:past_life";

        public static bool Met(MetaState m, UnlockRule r)
        {
            for (int i = 0; i < r.Reqs.Length; i++) if (!Met(m, r.Reqs[i])) return false;
            return true;
        }

        static bool Met(MetaState m, UnlockReq q)
        {
            switch (q.Kind)
            {
                case UnlockCond.Reincarnations: return m.Reincarnations >= q.Value;
                case UnlockCond.ZoneBoss: return m.ZonesCleared.Contains(q.Value);
                case UnlockCond.JobMastery: return m.Mastery(q.Arg) >= q.Value;
                case UnlockCond.Counter: return m.Counter(q.Arg) >= q.Value;
                case UnlockCond.Ascension: return m.Counter("ascension") >= q.Value;
                case UnlockCond.MasteredJobs:
                    int n = 0;
                    foreach (var kv in m.JobMastery) if (kv.Value >= Balance.MasteryBossKills) n++;
                    return n >= q.Value;
            }
            return false;
        }

        /// <summary>새로 열린 대상 id 목록(정렬 순서대로).</summary>
        public static List<string> Evaluate(MetaState m)
        {
            var opened = new List<string>();
            var all = UnlockTable.All;
            for (int i = 0; i < all.Length; i++)
            {
                UnlockRule r = all[i];
                if (m.Unlocked.Contains(r.Target) || !Met(m, r)) continue;
                m.Unlocked.Add(r.Target);
                opened.Add(r.Target);
            }
            return opened;
        }

        public static UnlockRule RuleFor(string target)
        {
            var all = UnlockTable.All;
            for (int i = 0; i < all.Length; i++) if (all[i].Target == target) return all[i];
            return null;
        }

        /// <summary>열린 그릇 재능 해금 id (RunConfig.UnlockedTalents로).</summary>
        public static string[] Talents(MetaState m)
        {
            var list = new List<string>();
            foreach (var id in m.Unlocked) if (id.StartsWith("talent:", System.StringComparison.Ordinal)) list.Add(id);
            return list.ToArray();
        }

        public static bool JobOpen(MetaState m, string job) { return m.IsUnlocked("job:" + job); }

        /// <summary>도전할 수 있는 가장 높은 구역(첫 플레이어블은 1구역까지만).</summary>
        public static int HighestZone(MetaState m)
        {
            int z = 1;
            for (int k = 2; k <= Balance.PlayableZones; k++) if (m.IsUnlocked("zone:" + k)) z = k;
            return z;
        }
    }
}
