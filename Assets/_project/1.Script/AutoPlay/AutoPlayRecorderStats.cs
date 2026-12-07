#if UNITY_EDITOR || SOUL_AUTOPLAY // test tool only: the editor and the auto-play build, never the game
using System;
using System.Collections.Generic;
using System.Linq;
using SoulMercenaries;
using UnityEngine;

namespace SoulAutoPlay
{
    // Stage 3: who did what. Every mercenary on every trip feeds its job's line and every source (skill, action,
    // passive) it dealt, healed or kept off with; the boss portal and the tournament keep their own tables. The
    // outlier list compares jobs by their share of their party's work and skills by what one use does.
    public sealed partial class AutoPlayRecorder
    {
        public sealed class JobLine
        {
            public int HeroTrips, Kills, Fallen;
            public double Dealt, Healed, Prevented, Taken, DealtShare, HealShare, TakenShare, Levels;
        }

        public sealed class SkillLine
        {
            public string Job, Kind, Source;
            public double Amount;
            public long Uses;
            public int HeroTrips;
        }

        public readonly Dictionary<string, JobLine> Jobs = new Dictionary<string, JobLine>();
        public readonly Dictionary<string, SkillLine> Skills = new Dictionary<string, SkillLine>();
        public readonly Table Portals = new Table("trip", "day", "start", "party_lv", "bosses_beaten", "deepest", "fallen", "wiped", "minutes");
        public readonly Table Tournaments = new Table("day", "league", "place", "points", "bonus_tokens", "party_lv", "league_after");

        static readonly string[] PlaceNames = { "우승", "준우승", "4강", "8강", "16강" };

        // One trip's mercenaries into the job and skill lines (dungeon, wave and boss portal alike).
        void Feed(string kind, SoulExpedition trip, SoulTripReport report)
        {
            double partyDealt = report.Heroes.Sum(h => (double)h.Dealt), partyHeal = report.Heroes.Sum(h => (double)h.Meter.Total(SoulMeterKind.Heal)), partyTaken = report.Heroes.Sum(h => (double)h.Taken);
            foreach (var hero in report.Heroes)
            {
                var merc = trip.Party.Find(h => h.Id == hero.Id);
                string job = merc?.Job ?? "?";
                if (!Jobs.TryGetValue(job, out var line)) Jobs[job] = line = new JobLine();
                line.HeroTrips++;
                line.Kills += hero.Kills;
                if (!hero.Alive) line.Fallen++;
                line.Dealt += hero.Dealt;
                double heal = hero.Meter.Total(SoulMeterKind.Heal);
                line.Healed += heal;
                line.Prevented += hero.Meter.Total(SoulMeterKind.Prevent);
                line.Taken += hero.Taken;
                line.DealtShare += partyDealt > 0 ? hero.Dealt / partyDealt : 0;
                line.HealShare += partyHeal > 0 ? heal / partyHeal : 0;
                line.TakenShare += partyTaken > 0 ? hero.Taken / partyTaken : 0;
                line.Levels += hero.LevelTo;
                foreach (SoulMeterKind meterKind in Enum.GetValues(typeof(SoulMeterKind)))
                    foreach (var entry in hero.Meter.Of(meterKind))
                    {
                        string key = job + "|" + meterKind + "|" + entry.Source;
                        if (!Skills.TryGetValue(key, out var skill)) Skills[key] = skill = new SkillLine { Job = job, Kind = MeterName(meterKind), Source = entry.Source };
                        skill.Amount += entry.Amount;
                        skill.Uses += entry.Count;
                        skill.HeroTrips++;
                    }
            }
        }

        static string MeterName(SoulMeterKind kind) => kind == SoulMeterKind.Damage ? "피해" : kind == SoulMeterKind.Heal ? "치유" : "피해 방지";

        void Portal(int id, SoulExpedition trip, AutoPlayTripStart start)
        {
            var session = trip.Session;
            int fallen = Fallen(trip);
            Portals.Add(id, SoulClock.Day(start.Clock), SoulClock.HourMinute(start.Clock), string.Join("/", start.Levels), string.Join("/", session.ChallengeWins),
                session.Floor, fallen, session.Defeated ? 1 : 0, F(c.Clock - start.Clock));
        }

        public void Tournament(SoulTournament done, List<int> levels)
        {
            string league = SoulCampaign.TierNames[Mathf.Clamp(done.Tier, 0, SoulCampaign.TopTier)];
            string place = done.Place >= 0 && done.Place < PlaceNames.Length ? PlaceNames[done.Place] : done.Place.ToString();
            Tournaments.Add(done.Day, league, place, done.PointsWon, done.BonusTokens, string.Join("/", levels), SoulCampaign.TierNames[Mathf.Clamp(c.TournamentTier, 0, SoulCampaign.TopTier)]);
            Debug.Log($"AUTOPLAY {Run} 토너먼트 {league} {place}");
        }

        // ── tables (also used for the batch, over every game merged) ──

        public static Table JobTable(Dictionary<string, JobLine> jobs)
        {
            var table = new Table("job", "hero_trips", "avg_lv", "dealt_per_trip", "healed_per_trip", "prevented_per_trip", "taken_per_trip", "dealt_share%", "heal_share%", "taken_share%", "kills_per_trip", "fallen_rate%");
            foreach (var pair in jobs.OrderByDescending(j => j.Value.DealtShare / Math.Max(1, j.Value.HeroTrips)))
            {
                var j = pair.Value; double n = Math.Max(1, j.HeroTrips);
                table.Add(pair.Key, j.HeroTrips, F((float)(j.Levels / n)), F((float)(j.Dealt / n)), F((float)(j.Healed / n)), F((float)(j.Prevented / n)), F((float)(j.Taken / n)),
                    F((float)(j.DealtShare / n * 100)), F((float)(j.HealShare / n * 100)), F((float)(j.TakenShare / n * 100)), F((float)(j.Kills / n)), F((float)(j.Fallen / n * 100)));
            }
            return table;
        }

        public static Table SkillTable(Dictionary<string, SkillLine> skills)
        {
            var table = new Table("job", "kind", "source", "total", "uses", "per_use", "hero_trips", "job_share%");
            var jobTotals = skills.Values.GroupBy(s => s.Job + "|" + s.Kind).ToDictionary(g => g.Key, g => g.Sum(s => s.Amount));
            foreach (var s in skills.Values.OrderBy(s => s.Job).ThenBy(s => s.Kind).ThenByDescending(s => s.Amount))
            {
                double total = jobTotals[s.Job + "|" + s.Kind];
                table.Add(s.Job, s.Kind, s.Source, F((float)s.Amount), s.Uses, F((float)(s.Amount / Math.Max(1, s.Uses))), s.HeroTrips, F((float)(total > 0 ? s.Amount / total * 100 : 0)));
            }
            return table;
        }

        // What stands out: jobs whose share of the party's damage (or healing, or blows taken) is far from the others',
        // and skills whose one use does far more than other skills of the same kind, or that carry a job alone.
        public static Table Outliers(Dictionary<string, JobLine> jobs, Dictionary<string, SkillLine> skills)
        {
            var table = new Table("what", "name", "value", "mean", "z", "note");
            void JobOutliers(string what, Func<JobLine, double> of, string note)
            {
                var lines = jobs.Where(j => j.Value.HeroTrips >= 5).Select(j => (j.Key, value: of(j.Value) / j.Value.HeroTrips * 100)).Where(x => x.value > 0.5).ToList();
                if (lines.Count < 3) return;
                double mean = lines.Average(x => x.value), sd = Math.Sqrt(lines.Average(x => (x.value - mean) * (x.value - mean)));
                foreach (var (name, value) in lines)
                {
                    double z = sd > 0 ? (value - mean) / sd : 0;
                    if (Math.Abs(z) >= 1.5) table.Add(what, name, F((float)value) + "%", F((float)mean) + "%", F((float)z), z > 0 ? note + " 높음" : note + " 낮음");
                }
            }
            JobOutliers("직업 피해 비중", j => j.DealtShare, "파티 피해 비중");
            JobOutliers("직업 치유 비중", j => j.HealShare, "파티 치유 비중");
            JobOutliers("직업 받은 피해 비중", j => j.TakenShare, "받은 피해 비중");
            foreach (var kind in skills.Values.Select(s => s.Kind).Distinct())
            {
                var lines = skills.Values.Where(s => s.Kind == kind && s.Uses >= 30 && s.Source != "기타").Select(s => (s, per: s.Amount / s.Uses)).ToList();
                if (lines.Count < 5) continue;
                double mean = lines.Average(x => x.per), sd = Math.Sqrt(lines.Average(x => (x.per - mean) * (x.per - mean)));
                foreach (var (s, per) in lines)
                {
                    double z = sd > 0 ? (per - mean) / sd : 0;
                    if (z >= 2) table.Add($"스킬 1회 {kind}", $"{s.Job} · {s.Source}", F((float)per), F((float)mean), F((float)z), $"사용 {s.Uses}회");
                }
            }
            var totals = skills.Values.GroupBy(s => s.Job + "|" + s.Kind).ToDictionary(g => g.Key, g => g.Sum(s => s.Amount));
            foreach (var s in skills.Values.Where(s => s.Uses >= 30 && s.Source != "기타"))
            {
                double share = totals[s.Job + "|" + s.Kind] > 0 ? s.Amount / totals[s.Job + "|" + s.Kind] : 0;
                if (share >= .6) table.Add($"직업 {s.Kind}의 대부분", $"{s.Job} · {s.Source}", F((float)(share * 100)) + "%", "", "", "한 스킬이 직업의 대부분을 담당");
            }
            return table;
        }

        // A batch over many games: every game's job and skill lines added together.
        public static void Merge(Dictionary<string, JobLine> into, Dictionary<string, JobLine> from)
        {
            foreach (var pair in from)
            {
                if (!into.TryGetValue(pair.Key, out var line)) into[pair.Key] = line = new JobLine();
                var j = pair.Value;
                line.HeroTrips += j.HeroTrips; line.Kills += j.Kills; line.Fallen += j.Fallen;
                line.Dealt += j.Dealt; line.Healed += j.Healed; line.Prevented += j.Prevented; line.Taken += j.Taken;
                line.DealtShare += j.DealtShare; line.HealShare += j.HealShare; line.TakenShare += j.TakenShare; line.Levels += j.Levels;
            }
        }

        public static void Merge(Dictionary<string, SkillLine> into, Dictionary<string, SkillLine> from)
        {
            foreach (var pair in from)
            {
                if (!into.TryGetValue(pair.Key, out var line)) into[pair.Key] = line = new SkillLine { Job = pair.Value.Job, Kind = pair.Value.Kind, Source = pair.Value.Source };
                line.Amount += pair.Value.Amount; line.Uses += pair.Value.Uses; line.HeroTrips += pair.Value.HeroTrips;
            }
        }

        Table RawJobs()
        {
            var table = new Table("job", "hero_trips", "kills", "fallen", "dealt", "healed", "prevented", "taken", "dealt_share", "heal_share", "taken_share", "levels");
            foreach (var pair in Jobs)
            {
                var j = pair.Value;
                table.Add(pair.Key, j.HeroTrips, j.Kills, j.Fallen, R(j.Dealt), R(j.Healed), R(j.Prevented), R(j.Taken), R(j.DealtShare), R(j.HealShare), R(j.TakenShare), R(j.Levels));
            }
            return table;
        }

        Table RawSkills()
        {
            var table = new Table("job", "kind", "source", "amount", "uses", "hero_trips");
            foreach (var s in Skills.Values) table.Add(s.Job, s.Kind, s.Source, R(s.Amount), s.Uses, s.HeroTrips);
            return table;
        }

        static string R(double value) => value.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture);

        // Coverage rows (action, tries, done, blocks) for the batch.
        public IEnumerable<(string action, int tries, int done)> CoverageRows() => coverage.Select(p => (p.Key, p.Value.tries, p.Value.done));
    }
}
#endif
