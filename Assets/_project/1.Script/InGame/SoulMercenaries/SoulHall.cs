using System;
using System.Collections.Generic;
using UnityEngine;

namespace SoulMercenaries
{
    // 업적 · 기록 (user 2026-12-04): kept across companies (Save_20), like the 회차 unlocks, and looked at from the title
    // screen. Only the company being played writes it (SoulCampaign.Current): studies, the auto-play bot and tests never do.
    //  · 업적: ordinary achievements, each a counter reaching a goal (no reward).
    //  · 기록: the best ever — the biggest blow (who, with what, on whom), the most in one trip, the fastest win …
    // The mercenaries' own stories (연대기) stay with their company, in the 추모비 (SoulMercenaryRecord.Chronicle).

    public sealed class SoulAchievement
    {
        public string Id, Name, About, Icon, Counter, Group;
        public long Goal;
        public SoulAchievement(string group, string id, string name, string about, string icon, string counter, long goal)
        { Group = group; Id = id; Name = name; About = about; Icon = icon; Counter = counter; Goal = goal; }
    }

    public static class SoulAchievements
    {
        public static readonly string[] Groups = { "원정", "사냥", "방어와 정복", "용병단", "마을", "수집", "토너먼트", "전투" };

        public static readonly SoulAchievement[] All =
        {
            new SoulAchievement("원정", "trip1", "첫 출정", "던전 원정 1회", "exit", "trips", 1),
            new SoulAchievement("원정", "trip50", "노련한 용병단", "던전 원정 50회", "exit", "trips", 50),
            new SoulAchievement("원정", "trip200", "원정의 달인", "던전 원정 200회", "exit", "trips", 200),
            new SoulAchievement("원정", "floor3", "깊은 곳으로", "3층 돌파", "map", "floor", 3),
            new SoulAchievement("원정", "floor5", "심연의 문턱", "5층 돌파", "map", "floor", 5),
            new SoulAchievement("원정", "floor8", "심연 정복", "8층 돌파", "map", "floor", 8),
            new SoulAchievement("원정", "floor10", "가장 깊은 곳", "10층 돌파", "map", "floor", 10),
            new SoulAchievement("원정", "flawless", "완벽한 원정", "아무도 쓰러지지 않고 5층 이상에서 귀환", "leader", "flawless", 1),
            new SoulAchievement("원정", "challenge1", "훈련소 정복자", "보스 훈련소 도전 성공", "trophy", "challenge", 1),

            new SoulAchievement("사냥", "kill1", "첫 사냥", "몬스터 1마리 처치", "kills", "kills", 1),
            new SoulAchievement("사냥", "kill500", "사냥꾼", "몬스터 500마리 처치", "kills", "kills", 500),
            new SoulAchievement("사냥", "kill5000", "학살자", "몬스터 5,000마리 처치", "kills", "kills", 5000),
            new SoulAchievement("사냥", "kill30000", "전설의 사냥꾼", "몬스터 30,000마리 처치", "kills", "kills", 30000),
            new SoulAchievement("사냥", "elite10", "정예 사냥", "엘리트 몬스터 10마리 처치", "kills", "elites", 10),
            new SoulAchievement("사냥", "elite100", "정예 학살", "엘리트 몬스터 100마리 처치", "kills", "elites", 100),
            new SoulAchievement("사냥", "boss1", "첫 보스 처치", "보스 1마리 처치", "trophy", "bosses", 1),
            new SoulAchievement("사냥", "boss25", "보스 사냥꾼", "보스 25마리 처치", "trophy", "bosses", 25),

            new SoulAchievement("방어와 정복", "wave1", "첫 방어", "웨이브 1회 격퇴", "base", "waves", 1),
            new SoulAchievement("방어와 정복", "wave20", "마을의 방패", "웨이브 20회 격퇴", "base", "waves", 20),
            new SoulAchievement("방어와 정복", "win0", "보통 정복", "보통 난이도 클리어", "trophy", "win0", 1),
            new SoulAchievement("방어와 정복", "win1", "어려움 정복", "어려움 난이도 클리어", "trophy", "win1", 1),
            new SoulAchievement("방어와 정복", "win2", "최상 정복", "최상 난이도 클리어", "trophy", "win2", 1),
            new SoulAchievement("방어와 정복", "company2", "새로운 시작", "용병단을 두 번째로 창단", "party", "companies", 2),

            new SoulAchievement("용병단", "hire1", "첫 고용", "용병 1명 고용", "party", "hires", 1),
            new SoulAchievement("용병단", "hire30", "대규모 용병단", "용병 30명 고용", "party", "hires", 30),
            new SoulAchievement("용병단", "level10", "성장하는 용병", "용병 Lv.10 달성", "level", "level", 10),
            new SoulAchievement("용병단", "level20", "전설의 경지", "용병 Lv.20 달성", "level", "level", 20),
            new SoulAchievement("용병단", "death1", "첫 희생", "용병 1명 전사", "kills", "deaths", 1),

            new SoulAchievement("마을", "gold10k", "두둑한 주머니", "금화 10,000 획득", "gold", "gold", 10000),
            new SoulAchievement("마을", "gold100k", "부유한 용병단", "금화 100,000 획득", "gold", "gold", 100000),
            new SoulAchievement("마을", "gold1m", "황금의 용병단", "금화 1,000,000 획득", "gold", "gold", 1000000),
            new SoulAchievement("마을", "upgrade10", "마을 건설", "건물 건설·강화 10회", "level", "upgrades", 10),
            new SoulAchievement("마을", "upgrade30", "번영하는 마을", "건물 건설·강화 30회", "level", "upgrades", 30),
            new SoulAchievement("마을", "quest10", "믿음직한 용병단", "의뢰 10건 완료", "trigger", "quests", 10),
            new SoulAchievement("마을", "quest50", "의뢰의 달인", "의뢰 50건 완료", "trigger", "quests", 50),

            new SoulAchievement("수집", "gear100", "장비 수집가", "장비 100개 발견", "equipment", "gear", 100),
            new SoulAchievement("수집", "gear1000", "무기고의 주인", "장비 1,000개 발견", "equipment", "gear", 1000),
            new SoulAchievement("수집", "gearTop", "전설의 장비", "전설의 장비 발견", "gear_box", "gearTop", 6),
            new SoulAchievement("수집", "soul10", "영혼 수확", "영혼 10개 획득", "soul", "souls", 10),
            new SoulAchievement("수집", "soul100", "영혼의 주인", "영혼 100개 획득", "soul", "souls", 100),

            new SoulAchievement("토너먼트", "champ1", "첫 우승", "토너먼트 우승", "trophy", "champion", 1),
            new SoulAchievement("토너먼트", "champ10", "무패의 명성", "토너먼트 10회 우승", "trophy", "champion", 10),
            new SoulAchievement("토너먼트", "league", "챔피언 리그", "챔피언 리그 진출", "tier_champion", "league", SoulCampaign.TopTier),

            new SoulAchievement("전투", "hit1k", "묵직한 한 방", "한 번에 피해 1,000", "skill", "hit", 1000),
            new SoulAchievement("전투", "hit5k", "파괴적인 한 방", "한 번에 피해 5,000", "skill", "hit", 5000),
            new SoulAchievement("전투", "hit25k", "전설의 일격", "한 번에 피해 25,000", "skill", "hit", 25000),
        };

        public static SoulAchievement Get(string id) => Array.Find(All, a => a.Id == id);
    }

    public enum SoulRecordKind { Hit, TripDamage, TripHeal, TripGuard, TripTaken, TripKills, TripGold, Level, Veteran, CareerKills, FastestWin }

    // ── saved shapes ─────────────────────────────────────────

    [Serializable] public sealed class SoulHallCount { public string Key; public long Value; }

    [Serializable] public sealed class SoulHallUnlock { public string Id, Guild, Date; public int Day; }

    // One best-ever: its value and who set it, as they were (a portrait from Look).
    [Serializable]
    public sealed class SoulHallRecord
    {
        public SoulRecordKind Kind;
        public float Value;
        public string Key, Name, Race, Job, Title, Look, Skill, Target, Guild, Date;
        public int Floor, Day, Difficulty, Level;
    }

    public sealed class SoulHallData : ISaveSection
    {
        [Serializable]
        sealed class Dto
        {
            public List<SoulHallCount> counts = new List<SoulHallCount>();
            public List<SoulHallUnlock> unlocked = new List<SoulHallUnlock>();
            public List<SoulHallRecord> records = new List<SoulHallRecord>();
        }

        public SaveKey SaveKey => SaveKey.SoulHall;
        public readonly Dictionary<string, long> Counts = new Dictionary<string, long>();
        public readonly List<SoulHallUnlock> Unlocked = new List<SoulHallUnlock>();
        public readonly List<SoulHallRecord> Records = new List<SoulHallRecord>();

        public long Count(string key) => key != null && Counts.TryGetValue(key, out long value) ? value : 0;
        public SoulHallUnlock UnlockOf(string id) => Unlocked.Find(u => u.Id == id);
        public SoulHallRecord RecordOf(SoulRecordKind kind) => Records.Find(r => r.Kind == kind);

        public string Serialize()
        {
            var dto = new Dto();
            foreach (var e in Counts) dto.counts.Add(new SoulHallCount { Key = e.Key, Value = e.Value });
            dto.unlocked.AddRange(Unlocked);
            dto.records.AddRange(Records);
            return JsonUtility.ToJson(dto);
        }

        public void Deserialize(string json)
        {
            SetDefaults();
            if (string.IsNullOrEmpty(json)) return;
            var dto = JsonUtility.FromJson<Dto>(json);
            if (dto == null) return;
            if (dto.counts != null) foreach (var c in dto.counts) if (c != null && c.Key != null) Counts[c.Key] = c.Value;
            if (dto.unlocked != null) Unlocked.AddRange(dto.unlocked.FindAll(u => u != null));
            if (dto.records != null) Records.AddRange(dto.records.FindAll(r => r != null));
        }

        public void SetDefaults()
        {
            Counts.Clear();
            Unlocked.Clear();
            Records.Clear();
        }
    }

    // What the company does, into the hall. Every entry point checks that the company is the one being played.
    public static class SoulHall
    {
        const float ChronicleHit = 1000;

        public static SoulHallData Data => UserDataManager.Instance?.Get<SoulHallData>();
        public static event Action<SoulAchievement> Unlocked; // the village shows a toast

        static bool Live(SoulCampaign c) => c != null && SoulCampaign.Current == c && Data != null;

        public static string RecordName(SoulRecordKind kind)
        {
            switch (kind)
            {
                case SoulRecordKind.Hit: return "최강의 한 방";
                case SoulRecordKind.TripDamage: return "한 원정 최다 피해";
                case SoulRecordKind.TripHeal: return "한 원정 최다 치유";
                case SoulRecordKind.TripGuard: return "한 원정 최다 방어";
                case SoulRecordKind.TripTaken: return "가장 많이 버틴 원정";
                case SoulRecordKind.TripKills: return "한 원정 최다 처치";
                case SoulRecordKind.TripGold: return "한 원정 최다 금화";
                case SoulRecordKind.Level: return "최고 레벨";
                case SoulRecordKind.Veteran: return "최다 출정";
                case SoulRecordKind.CareerKills: return "통산 최다 처치";
                default: return "최단 정복";
            }
        }

        public static string RecordIcon(SoulRecordKind kind)
        {
            switch (kind)
            {
                case SoulRecordKind.Hit: return "skill";
                case SoulRecordKind.TripDamage: return "kills";
                case SoulRecordKind.TripHeal: return "potion";
                case SoulRecordKind.TripGuard: return "base";
                case SoulRecordKind.TripTaken: return "camp";
                case SoulRecordKind.TripKills: return "kills";
                case SoulRecordKind.TripGold: return "gold";
                case SoulRecordKind.Level: return "level";
                case SoulRecordKind.Veteran: return "exit";
                case SoulRecordKind.CareerKills: return "kills";
                default: return "trophy";
            }
        }

        public static string RecordValue(SoulHallRecord record)
        {
            switch (record.Kind)
            {
                case SoulRecordKind.Level: return $"Lv.{record.Value:0}";
                case SoulRecordKind.Veteran: return $"{record.Value:N0}회";
                case SoulRecordKind.TripKills: case SoulRecordKind.CareerKills: return $"{record.Value:N0}마리";
                case SoulRecordKind.TripGold: return $"{record.Value:N0} 금화";
                case SoulRecordKind.FastestWin: return $"{record.Value:0}일";
                default: return $"{record.Value:N0}";
            }
        }

        // How many of a kind every company has brought down (the codex's 탐험 일지).
        static string SlainKey(string monster) => "slain:" + monster;
        public static long Slain(SoulMonsterData monster) => monster != null && Data != null ? Data.Count(SlainKey(monster.Id)) : 0;

        static bool LowerIsBetter(SoulRecordKind kind) => kind == SoulRecordKind.FastestWin;

        static string Today => DateTime.Now.ToString("yyyy.MM.dd");

        // ── counters and the achievements they open ──

        static void Add(SoulCampaign c, string key, long amount)
        {
            if (amount <= 0) return;
            var data = Data;
            data.Counts[key] = data.Count(key) + amount;
        }

        static void Max(SoulCampaign c, string key, long value)
        {
            var data = Data;
            if (value > data.Count(key)) data.Counts[key] = value;
        }

        // Opens what the counters now reach, then saves.
        static void Settle(SoulCampaign c)
        {
            var data = Data;
            var opened = new List<SoulAchievement>();
            foreach (var achievement in SoulAchievements.All)
                if (data.UnlockOf(achievement.Id) == null && data.Count(achievement.Counter) >= achievement.Goal)
                {
                    data.Unlocked.Add(new SoulHallUnlock { Id = achievement.Id, Guild = c.GuildName, Day = SoulClock.Day(c.Clock), Date = Today });
                    opened.Add(achievement);
                }
            UserDataManager.Instance.SaveSection(SaveKey.SoulHall);
            foreach (var achievement in opened) Unlocked?.Invoke(achievement);
        }

        // ── the company's moments ──

        public static void Founded(SoulCampaign c)
        {
            if (!Live(c)) return;
            Add(c, "companies", 1);
            Settle(c);
        }

        public static void Hired(SoulCampaign c, SoulMercenary hero)
        {
            if (!Live(c)) return;
            Add(c, "hires", 1);
            Max(c, "level", hero.ShownLevel);
            Settle(c);
        }

        public static void Built(SoulCampaign c)
        {
            if (!Live(c)) return;
            Add(c, "upgrades", 1);
            Settle(c);
        }

        public static void QuestDone(SoulCampaign c, int gold)
        {
            if (!Live(c)) return;
            Add(c, "quests", 1);
            Add(c, "gold", gold);
            Settle(c);
        }

        // A level picked.
        public static void Levelled(SoulCampaign c, SoulMercenary hero)
        {
            if (!Live(c)) return;
            Max(c, "level", hero.ShownLevel);
            Beat(c, SoulRecordKind.Level, hero.ShownLevel, hero);
            Settle(c);
        }

        public static void Tournament(SoulCampaign c, int place, int league, SoulExpedition team)
        {
            if (!Live(c)) return;
            if (place == 0)
            {
                Add(c, "champion", 1);
                if (team != null) foreach (var hero in team.Party) c.Chronicle(hero, $"토너먼트 우승 ({SoulCampaign.TierName(league)} 리그)");
            }
            Max(c, "league", c.TournamentTier);
            Settle(c);
        }

        // A party home (a trip, a wave's squad, a portal challenge): its numbers into the counters and the records.
        public static void Trip(SoulCampaign c, SoulExpedition trip, SoulTripReport report)
        {
            if (!Live(c)) return;
            var session = trip.Session;
            bool dungeon = trip.Wave <= 0 && !trip.Challenge;
            if (trip.Wave <= 0) Add(c, "trips", 1);
            int kills = 0, dead = 0;
            foreach (var member in report.Heroes) { kills += member.Kills; if (!member.Alive) dead++; }
            Add(c, "kills", kills);
            Add(c, "bosses", session.BossesDefeated);
            Add(c, "elites", session.ElitesDefeated);
            Add(c, "challenge", session.ChallengeWins.Count);
            Add(c, "gold", session.Gold);
            Add(c, "gear", session.Tally.Items.Count);
            Add(c, "souls", session.Vault.Count + session.Tally.Absorbed.Count);
            foreach (var item in session.Tally.Items) Max(c, "gearTop", item.Grade);
            foreach (var slain in session.DefeatedCounts) Add(c, SlainKey(slain.Key), slain.Value); // 탐험 일지
            Max(c, "floor", c.FloorsCleared);
            if (c.Kills(trip.Challenge)) Add(c, "deaths", dead);
            if (dungeon && dead == 0 && session.Floor >= 5 && report.Heroes.Count > 0) Add(c, "flawless", 1);

            foreach (var member in report.Heroes)
            {
                var hero = trip.Party.Find(h => h.Id == member.Id);
                if (hero == null) continue;
                var line = session.Tally.For(hero);
                Max(c, "hit", (long)line.BestHit);
                Max(c, "level", hero.ShownLevel);
                Beat(c, SoulRecordKind.Hit, line.BestHit, hero, line.BestSkill, line.BestTarget, line.BestFloor);
                Beat(c, SoulRecordKind.TripDamage, member.Meter.Total(SoulMeterKind.Damage), hero, floor: report.Floor);
                Beat(c, SoulRecordKind.TripHeal, member.Meter.Total(SoulMeterKind.Heal), hero, floor: report.Floor);
                Beat(c, SoulRecordKind.TripGuard, member.Meter.Total(SoulMeterKind.Prevent), hero, floor: report.Floor);
                Beat(c, SoulRecordKind.TripTaken, member.Meter.Taken, hero, floor: report.Floor);
                Beat(c, SoulRecordKind.TripKills, member.Kills, hero, floor: report.Floor);
                Beat(c, SoulRecordKind.Level, hero.ShownLevel, hero);
                var record = c.Records.Find(r => r.Id == hero.Id);
                if (record != null)
                {
                    Beat(c, SoulRecordKind.Veteran, record.Expeditions, hero);
                    Beat(c, SoulRecordKind.CareerKills, record.Kills, hero);
                }
            }
            if (report.Heroes.Count > 0)
            {
                // the gold is the party's: drawn with the one who killed most
                SoulTripHero best = report.Heroes[0];
                foreach (var member in report.Heroes) if (member.Kills > best.Kills) best = member;
                var face = trip.Party.Find(h => h.Id == best.Id);
                if (face != null) Beat(c, SoulRecordKind.TripGold, report.Gold, face, floor: report.Floor, name: trip.Name);
            }
            Settle(c);
        }

        public static void WaveHeld(SoulCampaign c)
        {
            if (!Live(c)) return;
            Add(c, "waves", 1);
            Settle(c);
        }

        // The last wave held: the win counts, the days it took, and the win goes in every member's 연대기 (추모비).
        public static void Victory(SoulCampaign c, IEnumerable<SoulMercenary> company)
        {
            if (!Live(c)) return;
            Add(c, "win" + Mathf.Clamp((int)c.Difficulty, 0, 2), 1);
            string honor = $"{SoulCampaign.DifficultyName(c.Difficulty)} 정복";
            int days = SoulClock.Day(c.Clock);
            SoulMercenary lead = null;
            foreach (var hero in company)
            {
                c.Chronicle(hero, honor);
                if (lead == null || hero.ShownLevel > lead.ShownLevel) lead = hero;
            }
            if (lead != null) Beat(c, SoulRecordKind.FastestWin, days, lead, name: c.GuildName);
            Settle(c);
        }

        // ── records ──

        static void Beat(SoulCampaign c, SoulRecordKind kind, float value, SoulMercenary hero, string skill = null, string target = null, int floor = 0, string name = null)
        {
            if (value <= 0 || hero == null) return;
            var data = Data;
            var old = data.RecordOf(kind);
            if (old != null && (LowerIsBetter(kind) ? value >= old.Value : value <= old.Value)) return;
            var record = new SoulHallRecord
            {
                Kind = kind, Value = value, Key = Key(c, hero), Name = name ?? hero.Name, Race = hero.Race != null ? hero.Race.Id : "", Job = hero.Job,
                Title = hero.Recruit != null ? hero.Recruit.Title : "", Look = JsonUtility.ToJson(hero.Stats.Appearance), Skill = skill, Target = target,
                Guild = c.GuildName, Date = Today, Floor = floor, Day = SoulClock.Day(c.Clock), Difficulty = (int)c.Difficulty, Level = hero.ShownLevel,
            };
            if (old != null) data.Records.Remove(old);
            data.Records.Add(record);
            // the biggest blow ever goes in the mercenary's 연대기 — once it is worth telling (early trips set every record)
            if (kind == SoulRecordKind.Hit && value >= ChronicleHit)
                c.Chronicle(hero, $"기록 · {RecordName(kind)} {RecordValue(record)}" + (string.IsNullOrEmpty(skill) ? "" : $" ({skill})"));
        }

        static string Key(SoulCampaign c, SoulMercenary hero) => $"{c.WorldSeed}:{hero.Id}";
    }
}
