#if UNITY_EDITOR || SOUL_AUTOPLAY // test tool only: the editor and the auto-play build, never the game
using System.Collections.Generic;
using System.Linq;
using SoulMercenaries;
using UnityEngine;

namespace SoulAutoPlay
{
    // Stage 2 of the bot: the rest of the village — provisions, the library (skill books), the soul altar, the
    // wandering merchant, the quest board, the tournament and its token shop, the boss portal.
    public sealed partial class AutoPlayBot
    {
        int boardRerollDay = -1, shopRefreshDay = -1;

        // The two essential slots belong to healing and camping; spare slots carry stamina, then mana.
        void Supplies()
        {
            int parties = Mathf.Max(1, c.Parties.Count(party => party.Members.Count > 0));
            var kinds = new[] { "potion_stamina", "potion_mana" }.Select(SoulSupplies.Get)
                .Where(s => c.SupplyStock().Contains(s)).Take(Mathf.Max(0, c.CarryKinds - 2)).ToList();
            foreach (var supply in kinds)
                for (int i = 0; i < 4 && c.Supply(supply.Id) < SoulCampaign.CarryPerKind * parties; i++)
                {
                    if (c.Gold - c.SupplyPrice(supply) < p.GoldReserve * 2) { rec.Blocked("준비물 구매", "예비금 유지"); return; }
                    if (!rec.Do("상점 구매", "준비물 구매", supply.Name, () => c.BuySupply(supply))) break;
                }
        }

        // ── elixirs (연금술 공방): a new one gambled while there is room — attempts until the cap or until a bottle would
        // cost more than ElixirCostCap, then finished; every home party drinks the elixir with the most stats; a bottle
        // for each of them is brewed while the reserve allows ──
        const int ElixirCostCap = 750;

        void Elixirs()
        {
            if (c.AlchemyLevel <= 0) return;
            var brewing = c.Brewing;
            if (brewing == null && c.NewRecipeBlock() == null && c.Gold - SoulCampaign.NewRecipeCost >= p.GoldReserve * 3)
                rec.Do("연금술 공방", "새 영약", "시작", () => (brewing = c.StartRecipe()) != null);
            if (brewing != null)
            {
                while (c.TryBlock(brewing) == null && c.BottleCost(brewing) < ElixirCostCap * .7f && c.Gold - c.TryCost(brewing) >= p.GoldReserve * 2) c.TryBrew(brewing);
                if (brewing.Tries > 0) rec.Do("연금술 공방", "영약 완성", $"{brewing.StatText()} · 1병 {c.BottleCost(brewing)}", () => c.FinishRecipe(brewing));
            }
            var best = c.FinishedRecipes.Where(r => c.BottleCost(r) <= ElixirCostCap).OrderByDescending(r => r.TotalStats).FirstOrDefault();
            if (best == null) return;
            var home = c.Parties.Where(pt => pt.Members.Count > 0 && !c.IsAway(pt) && !pt.Members.Any(c.InTournament)).ToList();
            foreach (var party in home.Where(pt => pt.Elixir != best.Serial))
                rec.Do("연금술 공방", "영약 선택", $"{party.Name}: {best.Name}", () => c.PickElixir(party, best.Serial));
            int need = home.Count - best.Stock;
            if (need <= 0) return;
            if (c.Gold - c.BottleCost(best) * need < p.GoldReserve * 2) { rec.Blocked("영약 제조", "예비금 유지"); return; }
            rec.Do("연금술 공방", "영약 제조", $"{best.Name} ×{need}", () => c.BrewBottles(best, need));
        }

        // ── skill books: a new skill for whoever can learn it (the strongest first), else a level; books nobody can use are sold ──
        void Library()
        {
            Lessons();
            if (c.Books.Count == 0) return;
            foreach (var book in c.Books.ToList())
            {
                if (!c.Books.Contains(book)) continue;
                SoulMercenary learner = null, leveller = null;
                string lastBlock = null;
                foreach (var hero in c.Roster.OrderByDescending(SoulParty.PowerOf))
                {
                    string block = c.BookBlock(hero, book, out var use);
                    if (block != null) { lastBlock = block; continue; }
                    if (use == SoulCampaign.BookUse.Learn) { learner = hero; break; }
                    if (leveller == null) leveller = hero;
                }
                var taker = learner ?? leveller;
                if (taker != null) { rec.Do("스킬북", "스킬북 사용", $"{taker.Name}: {book.SkillName}", () => c.UseBook(taker, book, out _)); continue; }
                if (c.LibraryLevel <= 0) { rec.Blocked("스킬북 사용", "서고 없음"); continue; }
                if (lastBlock != null && !lastBlock.Contains("서고")) rec.Do("스킬북 판매", "스킬북 판매", book.SkillName, () => c.SellBook(book));
            }
        }

        // ── the library's basics (no book, for gold, Lv.1): common and its own job's, the strongest first, while the reserve holds ──
        void Lessons()
        {
            if (c.LibraryLevel < SoulCampaign.CommonLessonLevel) return;
            foreach (var hero in c.Roster.OrderByDescending(SoulParty.PowerOf).ToList())
                foreach (var skill in c.Lessons(hero))
                {
                    if (!c.CommonSkill(skill) && skill != c.JobLesson(hero.Job)) continue; // (the bot keeps to the common ones and its own job's)
                    if (c.LessonBlock(hero, skill) != null) continue;
                    if (c.Gold - SoulCampaign.LessonPrice(skill) < p.GoldReserve * 3) { rec.Blocked("기초 스킬", "예비금 유지"); return; }
                    var taker = hero; var taught = skill;
                    rec.Do("서고", "기초 스킬", $"{taker.Name}: {taught.SkillName}", () => c.TakeLesson(taker, taught, out _));
                }
        }

        // ── souls kept in stones: into the strongest one with a free slot that can take it ──
        void Altar()
        {
            if (c.Vault.Count == 0) return;
            foreach (var soul in c.Vault.ToList())
            {
                var taker = c.Roster.OrderByDescending(SoulParty.PowerOf).FirstOrDefault(h => c.AbsorbBlock(h, soul) == null);
                if (taker == null) { rec.Blocked("영혼 흡수", c.Roster.Count > 0 ? c.AbsorbBlock(c.Roster[0], soul) : "용병 없음"); continue; }
                rec.Do("영혼 제단", "영혼 흡수", $"{taker.Name}: {soul.OriginMonster}", () => c.AbsorbAtAltar(taker, soul));
            }
        }

        // ── the wandering merchant: what someone would wear, read or take in, and provisions running short ──
        void Merchant()
        {
            if (!c.MerchantHere) return;
            foreach (var offer in c.MerchantStock.Where(o => !o.Sold).ToList())
            {
                if (!Wanted(offer)) continue;
                int price = c.MerchantPrice(offer);
                if (c.Gold - price < p.GoldReserve * 2) { rec.Blocked("상인 구매", "예비금 유지"); continue; }
                rec.Do("떠돌이 상인", "상인 구매", $"{offer.Name} {price}", () => c.BuyFromMerchant(offer));
            }
        }

        // ── the quest board: done ones claimed, the open slots filled with what the company can reach ──
        void Quests()
        {
            foreach (var quest in c.Active.Where(q => q.Done).ToList())
                if (rec.Do("의뢰 보상", "의뢰 보상 받기", $"{(quest.Urgent ? "[긴급]" : "")}[{quest.GradeName}] {quest.Title}", () => c.Claim(quest)) && quest.Urgent)
                {
                    questsClaimed.Add(quest);
                    rec.UrgentDone++;
                }
            if (c.Level(SoulBuildingKind.Board) <= 0) return;
            while (c.Active.Count < c.QuestSlots)
            {
                // 긴급 first (half again the pay, but only where the company can finish it by tomorrow), then the grade
                var pick = c.Board.Where(Reachable).OrderByDescending(q => q.Urgent).ThenByDescending(q => q.Grade).ThenBy(q => q.Floor).FirstOrDefault();
                if (pick == null)
                {
                    if (boardRerollDay != rec.Day && c.Gold - c.BoardRerollPrice >= p.GoldReserve * 2)
                    {
                        boardRerollDay = rec.Day;
                        if (rec.Do("의뢰 새로고침", "의뢰 새로고침", null, () => c.RerollBoard())) continue;
                    }
                    rec.Blocked("의뢰 수락", "맞는 의뢰 없음");
                    return;
                }
                if (!rec.Do(null, "의뢰 수락", $"{(pick.Urgent ? "[긴급]" : "")}[{pick.GradeName}] {pick.Title} ({pick.Floor}층)", () => c.Accept(pick))) return;
            }
        }

        // ── tournament tokens: the cheapest ware worth having, while tokens last ──
        void TokenShop()
        {
            if (c.TournamentLock != null || c.Tokens <= 0) return;
            for (int guard = 0; guard < 6; guard++)
            {
                var offer = c.Shop.Where(o => !o.Sold && c.BuyBlock(o) == null)
                    .Where(o => o.Kind != SoulTournamentWare.Mercenary || o.Hire != null && HireNeed(o.Hire) > 0 && c.HeadCount < c.RosterLimit)
                    .Where(o => o.Kind != SoulTournamentWare.Gear || o.Item != null && SoulCampaign.BestTaker(c.Roster, o.Item, out _) != null)
                    .OrderByDescending(o => o.Kind == SoulTournamentWare.Mercenary ? HireNeed(o.Hire) : 0)
                    .ThenBy(o => o.Price).FirstOrDefault();
                if (offer == null)
                {
                    if (shopRefreshDay != rec.Day && c.ShopRefreshBlock == null && c.Gold - c.ShopRefreshCost >= p.GoldReserve * 4)
                    {
                        shopRefreshDay = rec.Day;
                        if (rec.Do("토큰 상점 새로고침", "토큰 상점 새로고침", null, () => c.RefreshShop())) continue;
                    }
                    return;
                }
                var before = new HashSet<string>(c.Roster.Select(h => h.Id));
                string kind = offer.KindName;
                if (!rec.Do("토큰 상점", "토큰 상점 구매", $"{kind} {offer.Price}토큰", () => c.BuyFromTournament(offer) != null)) return;
                foreach (var hero in c.Roster.Where(h => !before.Contains(h.Id)))
                {
                    rec.Grades[hero.Id] = offer.Hire != null ? AutoPlayRecorder.GradeName(offer.Hire.Rarity) : "?";
                    rec.JoinedDay[hero.Id] = rec.Day;
                    MarkFormation();
                }
            }
        }

        // ── tournament: once a day with the strongest party at home; the bot says "next round" after each ──
        public SoulTournament Entered;
        void Tournament()
        {
            if (c.TournamentRunning)
            {
                if (c.Tournament.Waiting) rec.Do(null, "토너먼트 다음 라운드", null, () => { c.NextTournamentRound(); return true; });
                return;
            }
            if (c.TournamentDay == SoulClock.Day(c.Clock) || WantsWave()) return;
            var party = c.Parties.Where(pt => pt.Members.Count > 0 && !c.IsAway(pt)).OrderByDescending(pt => pt.Power).FirstOrDefault();
            if (party == null) return;
            if (party.Members.Any(h => h.Wounds >= 2) || party.Members.Average(h => h.Condition) < p.MinCondition) return; // ready first
            string block = c.TournamentBlock(party);
            if (block != null) { rec.Blocked("토너먼트 출전", block); return; }
            var draw = c.DrawTournament(party);
            if (draw == null) return;
            if (rec.Do("토너먼트", "토너먼트 출전", $"{SoulCampaign.TierNames[Mathf.Clamp(draw.Tier, 0, SoulCampaign.TopTier)]} · {party.Name}", () => c.EnterTournament(draw)))
            {
                Entered = draw;
                EnteredLevels = party.Members.Select(h => h.Level).ToList();
            }
        }
        public List<int> EnteredLevels = new List<int>();

        // ── the boss portal: once a day, the strongest party at home, when no wave waits for it ──
        void BossPortal()
        {
            if (!p.UseBossPortal || c.ChallengedToday || WantsWave() || c.TournamentRunning) return;
            var party = c.Parties.Where(pt => pt.Members.Count > 0 && !c.IsAway(pt)).OrderByDescending(pt => pt.Power).FirstOrDefault();
            if (party == null) return;
            if (party.Members.Any(h => h.Wounds >= 1) || party.Members.Average(h => h.Condition) < p.MinCondition + 15) return; // fresh only
            if (SoulClock.ReturnTime(c.Clock) - c.Clock < SoulClock.StayMinutes) return; // a full stay
            string block = c.ChallengeBlock(party);
            if (block != null) { rec.Blocked("보스 훈련소 도전", block); return; } // (one coverage line with the tries)
            PackSupplies(party, 0); // (nobody dies in the boss training hall: no 부활의 두루마리)
            var start = new AutoPlayTripStart { Clock = c.Clock, Target = c.ChallengeFloorLimit, Mode = "보스 훈련소", FloorsCleared = c.FloorsCleared, Levels = party.Members.Select(h => h.Level).ToList() };
            SoulExpedition trip = null;
            if (rec.Do("보스 훈련소", "보스 훈련소 도전", $"{party.Name} · " + string.Join(",", party.Members.Select(h => $"{h.Name}{h.Level}")), () => (trip = c.DepartChallenge(party)) != null))
                Starts[trip] = start;
        }
    }
}
#endif
