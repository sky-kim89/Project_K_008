using System.Collections.Generic;

namespace SoulMercenaries
{
    // 추천 길드 이름 (the 창단 die, for whoever would rather not type one): one of 30 words in front, one of 30 after
    // it ("황혼의 이슬") — 900 names.
    public static class SoulGuildNames
    {
        public static readonly string[] Front =
        {
            "황혼의", "새벽의", "붉은", "푸른", "검은", "하얀", "은빛", "황금빛", "잿빛", "서리의",
            "폭풍의", "달빛", "별빛", "고요한", "불꽃의", "바람의", "강철의", "영원한", "잊혀진", "떠도는",
            "깊은", "굳센", "사나운", "이름 없는", "꺼지지 않는", "안개의", "천둥의", "비밀의", "마지막", "맹렬한",
        };

        public static readonly string[] Back =
        {
            "이슬", "칼날", "방패", "늑대", "까마귀", "사자", "등불", "서약", "망토", "발자국",
            "깃발", "매", "뿔", "송곳니", "그림자", "불씨", "메아리", "장미", "가시", "수호자",
            "순례자", "여명", "파수꾼", "사냥개", "왕관", "성배", "노래", "날개", "횃불", "철퇴",
        };

        public static string Of(int front, int back)
            => $"{Front[(front % Front.Length + Front.Length) % Front.Length]} {Back[(back % Back.Length + Back.Length) % Back.Length]}";

        public static (int front, int back) Roll(System.Random random) => (random.Next(Front.Length), random.Next(Back.Length));
    }

    // 창단: a new company draws FoundingSize mercenaries from everyone on the roster list — a grade first by FoundingOdds
    // (일반 · 희귀 · 전설), then anyone of it; the die swaps one of them for someone not seen yet, as often as
    // the player likes (user 2026-12-06: a new game gives a new table anyway). Then
    // the guild's name, and the company begins (Found). Time stands still until then (SoulExpeditionRunner).
    public sealed partial class SoulCampaign
    {
        public const int FoundingSize = 3;
        // % per grade (SoulStyleRarity order): 전설 a little rarer, not a jackpot — 45/40/15, better with each clear (전승)
        public int[] FoundingOdds => SoulLegacy.FoundingOdds(Legacy);
        public bool Founding;
        public string GuildName = "";
        public readonly List<SoulHireOffer> Candidates = new List<SoulHireOffer>();
        readonly HashSet<string> seenCandidates = new HashSet<string>();

        List<SoulRecruitData> FoundingPool()
        {
            var pool = new List<SoulRecruitData>();
            foreach (var entry in Data.Recruits)
                if (entry != null && entry.Template != null && JobOpen(entry.Job)) pool.Add(entry);
            return pool;
        }

        SoulHireOffer Candidate(SoulRecruitData entry)
        {
            seenCandidates.Add(entry.Id);
            var offer = SoulHireOffer.Of(entry, 0, 2 + SoulHireStyles.GearBonus(entry.Rarity));
            offer.Seed = WorldSeed;
            RollHidden(offer);
            return offer;
        }

        // Someone not on the table and, while any are left, not drawn before.
        SoulRecruitData DrawCandidate()
        {
            var pool = FoundingPool();
            pool.RemoveAll(entry => Candidates.Exists(c => c.Recruit == entry));
            var fresh = pool.FindAll(entry => !seenCandidates.Contains(entry.Id));
            if (fresh.Count > 0) pool = fresh;
            // a grade by the odds, among the grades with anyone left
            var odds = FoundingOdds;
            var weights = new int[odds.Length];
            int total = 0;
            for (int grade = 0; grade < weights.Length; grade++)
                if (pool.Exists(entry => (int)entry.Rarity == grade)) total += weights[grade] = odds[grade];
            if (total <= 0) return pool.Count > 0 ? pool[random.Next(pool.Count)] : null;
            int roll = random.Next(total), pick = 0;
            while (roll >= weights[pick]) roll -= weights[pick++];
            var ofGrade = pool.FindAll(entry => (int)entry.Rarity == pick);
            return ofGrade[random.Next(ofGrade.Count)];
        }

        void BeginFounding()
        {
            Founding = true;
            while (Candidates.Count < FoundingSize)
            {
                var entry = DrawCandidate();
                if (entry == null) break;
                Candidates.Add(Candidate(entry));
            }
        }

        // The tutorial's first table: someone to stand in front, someone to hit, someone to help — of the middle grade
        // where there is one (any grade where not). The die still swaps them as freely as ever.
        static readonly SoulRole[][] TutorialRoles = { new[] { SoulRole.Tank }, new[] { SoulRole.Melee, SoulRole.Ranged }, new[] { SoulRole.Support } };

        void TutorialTable()
        {
            var pool = FoundingPool();
            var table = new List<SoulHireOffer>();
            foreach (var roles in TutorialRoles)
            {
                var fits = pool.FindAll(entry => System.Array.IndexOf(roles, entry.Template.Role) >= 0 && !table.Exists(o => o.Recruit == entry));
                var good = fits.FindAll(entry => entry.Rarity == SoulStyleRarity.Special);
                if (good.Count > 0) fits = good;
                if (fits.Count == 0) continue;
                table.Add(Candidate(fits[random.Next(fits.Count)]));
            }
            if (table.Count < FoundingSize) return; // (a roster list without one of the three: the usual draw stays)
            Candidates.Clear();
            Candidates.AddRange(table);
        }

        // A saved company still at its founding: the table as it was left.
        public void RestoreFounding(IEnumerable<string> ids)
        {
            Candidates.Clear();
            foreach (string id in ids)
            {
                var entry = System.Array.Find(Data.Recruits, r => r != null && r.Template != null && r.Id == id);
                if (entry != null && Candidates.Count < FoundingSize) Candidates.Add(Candidate(entry));
            }
            BeginFounding();
        }

        public bool RerollCandidate(int slot)
        {
            if (!Founding || slot < 0 || slot >= Candidates.Count) return false;
            var entry = DrawCandidate();
            if (entry == null) return false;
            Candidates[slot] = Candidate(entry);
            Changed();
            return true;
        }

        // The three on the table join, the guild takes its name, and the game begins.
        public bool Found(string name)
        {
            if (!Founding || Candidates.Count == 0) return false;
            Founding = false;
            if (!string.IsNullOrWhiteSpace(name)) GuildName = name.Trim();
            foreach (var offer in Candidates)
            {
                var hero = offer.Make(Rules, offer.Recruit.Id);
                hero.NatureId = offer.Preview(Rules).NatureId; // the one shown on the table, nature and all
                hero.Rebuild(Rules);
                Roster.Add(hero);
            }
            Candidates.Clear();
            seenCandidates.Clear();
            SeatStarters();
            ApplyGuildStats();
            RefreshOffers();
            SoulHall.Founded(this);
            Changed($"{GuildName} 창단");
            return true;
        }

        // The first ones in the first party (and on), their records, the first party's packs.
        void SeatStarters()
        {
            // (only those in no party yet, and never past a party's size: seating twice must not double anyone)
            foreach (var hero in Roster)
            {
                if (PartyOf(hero) != null) continue;
                var party = Parties.Find(p => p.Members.Count < PartySize);
                if (party == null) break;
                party.Members.Add(hero);
            }
            foreach (var hero in Roster) Record(hero);
            AutoFill(Parties[0]);
        }
    }
}
