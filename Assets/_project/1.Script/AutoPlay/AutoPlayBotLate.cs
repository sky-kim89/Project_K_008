#if UNITY_EDITOR || SOUL_AUTOPLAY // test tool only: the editor and the auto-play build, never the game
using System.Collections.Generic;
using System.Linq;
using SoulMercenaries;
using UnityEngine;

namespace SoulAutoPlay
{
    // The content added after the tester's first stages (2026-12): guild flags on the 깃발대, 무기고 강화, the shop's
    // 오늘의 물건, 긴급 의뢰 and 포기, 경력 용병 on the hire list. Same rule as the rest: public SoulCampaign calls only,
    // every try through the recorder.
    public sealed partial class AutoPlayBot
    {
        // ── 깃발대: every owned flag up while a stand is empty; with every stand taken, a better one replaces the weakest ──
        void Flags()
        {
            if (c.FlagSlotsOpen <= 0 || c.FlagsOwned.Count == 0) return;
            for (int guard = 0; guard < SoulCampaign.FlagSlots; guard++)
            {
                var best = c.FlagsOwned.Where(id => !c.IsRaised(id)).Select(SoulFlags.Get).Where(def => def != null)
                    .OrderByDescending(FlagWorth).FirstOrDefault();
                if (best == null) return;
                int slot = c.FreeFlagSlot();
                if (slot < 0)
                {
                    // the weakest standing one, only for a clearly better flag
                    int weakest = -1;
                    float weakWorth = float.MaxValue;
                    for (int i = 0; i < c.FlagSlotsOpen; i++)
                    {
                        float worth = FlagWorth(SoulFlags.Get(c.FlagsRaised[i]));
                        if (worth < weakWorth) { weakWorth = worth; weakest = i; }
                    }
                    if (weakest < 0 || FlagWorth(best) <= weakWorth) return;
                    slot = weakest;
                }
                string down = c.FlagsRaised[slot] != null ? $" (내림: {SoulFlags.Get(c.FlagsRaised[slot])?.Name})" : "";
                if (!rec.Do(null, "깃발 세우기", $"{best.Name} [{SoulFlags.GradeName(best)}] {slot + 1}번 칸{down}", () => c.RaiseFlag(best.Id, slot))) return;
            }
        }

        // A flag's grade first, then how many effects it has.
        float FlagWorth(SoulFlagDef def) => def == null ? -1 : def.Grade * 10 + SoulFlags.EffectLines(def, c.Rules).Count;

        // ── 무기고 강화: spare gold into the gear of the mercenaries in parties, the cheapest step first (pieces go up
        // evenly). Never with gold the village plan is saving, never under ForgeReserve × 예비금, one try costs at most a
        // third of what is spare. A failed try is gold gone (the piece stays): counted in the recorder, not as a failure. ──
        const int ForgeTriesPerLook = 6, ForgeReserve = 8;

        void Forge()
        {
            if (c.PlusCap <= 0) return;
            var wearers = c.Parties.Where(pt => !c.IsAway(pt)).SelectMany(pt => pt.Members).Where(h => c.Roster.Contains(h) && !c.InTournament(h)).ToList();
            if (wearers.Count == 0) return;
            for (int i = 0; i < ForgeTriesPerLook; i++)
            {
                int spare = c.Gold - p.GoldReserve * ForgeReserve - savingFor;
                var item = wearers.SelectMany(h => h.Equipment).Where(g => g != null && c.PlusBlock(g) == null)
                    .OrderBy(SoulCampaign.PlusCost).ThenByDescending(g => g.Grade).FirstOrDefault();
                if (item == null) return;
                int cost = SoulCampaign.PlusCost(item);
                if (cost * 3 > spare) { rec.Blocked("장비 강화", "여유 금화 부족"); return; }
                bool up = false, great = false;
                string milestone = null;
                int from = item.Plus;
                float chance = SoulCampaign.PlusChance(item);
                if (!rec.Do("무기고 강화", "장비 강화", $"{item.Name} +{from} ({chance * 100:0}%) {cost}", () =>
                    {
                        up = c.Enhance(item, out milestone, out great);
                        return true; // the gold is spent either way; the outcome is counted below
                    })) return;
                rec.ForgeTries++;
                if (up) rec.ForgeUps++;
                if (great) rec.ForgeGreats++;
                if (milestone != null) rec.Do(null, "강화 단계 보상", $"{item.Name} +{item.Plus}: {milestone}", () => true);
                formationDirty = true;
            }
        }

        // ── 상점 오늘의 물건: like the merchant's cart, but its gear is dear (×2) — gear only while rich ──
        void ShopGoods()
        {
            if (c.Level(SoulBuildingKind.Shop) <= 0) return;
            foreach (var offer in c.ShopCounter.Where(o => !o.Sold).ToList())
            {
                if (!Wanted(offer)) continue;
                if (offer.Item != null && !Rich) { rec.Blocked("오늘의 물건 구매", "장비는 여유 있을 때만"); continue; }
                int price = c.ShopGoodPrice(offer);
                if (c.Gold - price - savingFor < p.GoldReserve * 2) { rec.Blocked("오늘의 물건 구매", "예비금 유지"); continue; }
                rec.Do("상점 오늘의 물건", "오늘의 물건 구매", $"{offer.Name} {price}", () => c.BuyShopGood(offer));
            }
        }

        // What someone would wear, read, take in or raise, and provisions running short (the merchant and the shop counter).
        bool Wanted(SoulMerchantOffer offer)
            => offer.Item != null ? SoulCampaign.BestTaker(c.Roster, offer.Item, out _) != null
                : offer.Book != null ? c.LibraryLevel > 0 && c.Roster.Any(h => c.BookBlock(h, offer.Book, out _) == null)
                : offer.Soul != null ? c.AltarLevel > 0 && c.Roster.Any(h => h.HasFreeSoulSlot)
                : offer.Flag != null ? !c.HasFlag(offer.Flag.Id)
                : offer.Supply != null && c.Supply(offer.Supply) < 3;

        // ── 의뢰: a notice taken that has not moved for QuestStaleDays is given up (포기) when the board has one the
        // company can reach; 긴급 notices are watched for their deadline ──
        const int QuestStaleDays = 3;
        readonly Dictionary<SoulQuest, (int day, int progress)> questSeen = new Dictionary<SoulQuest, (int, int)>();
        readonly HashSet<SoulQuest> questsClaimed = new HashSet<SoulQuest>();

        // Notices the company can finish: urgent ones only on floors already cleared (they are gone after tomorrow).
        bool Reachable(SoulQuest q) => q.Urgent ? q.Floor <= Mathf.Max(1, c.FloorsCleared) : q.Floor <= c.FloorsCleared + 1;

        void WatchQuests()
        {
            foreach (var gone in questSeen.Keys.Where(q => !c.Active.Contains(q)).ToList())
            {
                if (gone.Urgent && !questsClaimed.Contains(gone)) rec.UrgentExpired++;
                questSeen.Remove(gone);
                questsClaimed.Remove(gone);
            }
            foreach (var quest in c.Active.ToList())
            {
                if (!questSeen.TryGetValue(quest, out var seen) || seen.progress != quest.Progress) { questSeen[quest] = (rec.Day, quest.Progress); continue; }
                if (quest.Done || quest.Urgent || quest.Kind == SoulQuestKind.Explore || rec.Day - seen.day < QuestStaleDays) continue;
                if (!c.Board.Any(Reachable)) continue;
                if (rec.Do(null, "의뢰 포기", $"[{quest.GradeName}] {quest.Title} ({quest.Floor}층 · {quest.Progress}/{quest.Goal}, {rec.Day - seen.day}일 정체)", () => c.Abandon(quest)))
                    questSeen.Remove(quest);
            }
        }

        // ── 경력 용병: the career talent works on the whole party (not in 전투력), so it is worth a share more — unless
        // someone has that career already (the party's best counts once) ──
        float CareerWorth(SoulHireOffer offer)
        {
            if (offer.Career == null || offer.CareerTier <= 0) return 1;
            bool had = rec.Everyone().Any(h => h.Talents.Any(t => t.Key != null && t.Key.Id == offer.Career.Id));
            return had ? 1 : 1 + .1f * offer.CareerTier;
        }
    }
}
#endif
