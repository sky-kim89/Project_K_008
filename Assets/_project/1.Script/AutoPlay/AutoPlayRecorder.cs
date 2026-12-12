#if UNITY_EDITOR || SOUL_AUTOPLAY // test tool only: the editor and the auto-play build, never the game
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using SoulMercenaries;
using UnityEngine;

namespace SoulAutoPlay
{
    // Everything one automatic game did, as tables: days, trips, mercenaries on each trip, waves, level-up picks,
    // the money (every resource in and out, by what moved it), what the bot tried and why it could not, milestones.
    // Written as CSV (UTF-8 with BOM: Excel reads the Korean) plus a short summary.
    public sealed partial class AutoPlayRecorder
    {
        readonly SoulCampaign c;
        public readonly string Run;
        readonly float startClock;

        public AutoPlayRecorder(SoulCampaign campaign, string run)
        {
            c = campaign;
            Run = run;
            startClock = campaign.Clock;
        }

        public float PlayMinutes => SoulClock.ActiveElapsed(startClock, c.Clock) / 60f * SoulClock.MinutesPerSecond;
        public int Day => SoulClock.Day(c.Clock);
        public string When => SoulClock.Text(c.Clock);

        // ── tables ──
        public readonly Table Days = new Table("day", "play_min", "gold", "stones", "heal_potions", "roster", "parties", "party_size", "lv_avg", "lv_min", "lv_max",
            "power_avg", "power_max", "gear_grade_avg", "skills_avg", "passives_avg", "souls_avg", "floors_cleared", "waves_cleared", "trips_total",
            "wipes_total", "fallen_total", "guild", "church", "shop", "training", "board", "perk_ranks", "inventory", "sim_sec", "party_min", "ms_per_party_min",
            "guild_lv", "legacy", "flagstand", "flags_owned", "flags_raised", "storage", "plus_avg", "plus_max", "forge_tries", "forge_ups", "forge_greats",
            "alchemy", "elixirs", "career_heroes", "career_hires", "urgent_done", "urgent_expired");

        // counters of the late content (AutoPlayBotLate): 무기고 강화 tries, 경력 용병 hired, 긴급 의뢰 done / run out
        public int ForgeTries, ForgeUps, ForgeGreats, CareerHires, UrgentDone, UrgentExpired;
        public readonly Table Trips = new Table("trip", "kind", "party", "day", "depart", "return", "minutes", "target", "mode", "floor", "outcome", "wiped",
            "fallen", "members", "lv_from", "lv_to", "gold", "items", "books", "souls", "new_floor_cleared", "why_home", "bosses_killed", "portal_wins");
        public readonly Table TripHeroes = new Table("trip", "kind", "floor", "hero", "job", "grade", "lv_from", "lv_to", "alive", "kills", "dealt", "healed",
            "prevented", "taken", "evasions", "guards", "top_damage_source", "top_heal_source");
        public readonly Table Waves = new Table("wave", "attempt", "day", "start", "play_min", "defenders", "lv_avg", "lv_max", "monsters", "result", "fallen", "minutes", "wiped_parties", "level_cap_pct", "gear_cap_pct", "soul_grade_cap_pct", "soul_level_cap_pct", "ready_losses");
        public readonly Table LevelUps = new Table("day", "hero", "job", "level", "picked_kind", "picked", "offered");
        public readonly Table Actions = new Table("day", "time", "category", "action", "detail", "ok", "gold_delta");
        public readonly Table Milestones = new Table("event", "day", "time", "play_min", "lv_avg", "lv_max", "roster");

        // ── the ledger: resource → category → (in, out, times) ──
        readonly Dictionary<string, Dictionary<string, long[]>> ledger = new Dictionary<string, Dictionary<string, long[]>>();
        // ── coverage: action → (tries, done, block reasons) ──
        readonly Dictionary<string, (int tries, int done, Dictionary<string, int> blocks)> coverage = new Dictionary<string, (int, int, Dictionary<string, int>)>();

        public int TripCount, WipeCount, FallenCount;
        // compute cost: time inside the campaign's clock (the dungeon simulation), and the party-minutes it simulated
        public double SimMs;
        public float PartyMinutes;
        public readonly Dictionary<string, string> Grades = new Dictionary<string, string>(); // hero id → 일반/정예/전설
        public readonly Dictionary<string, int> JoinedDay = new Dictionary<string, int>();

        // ── wallet snapshots (every resource the campaign counts) ──

        public Dictionary<string, int> Wallet()
        {
            var shot = new Dictionary<string, int> { ["금화"] = c.Gold, ["영혼석"] = c.Stones, ["토너먼트 토큰"] = c.Tokens };
            foreach (var supply in SoulSupplies.All) shot[supply.Name] = c.Wallet.Get(supply.Item);
            return shot;
        }

        public void Book(Dictionary<string, int> before, string category)
        {
            var after = Wallet();
            foreach (var pair in after)
            {
                int delta = pair.Value - (before.TryGetValue(pair.Key, out int was) ? was : 0);
                if (delta == 0) continue;
                if (!ledger.TryGetValue(pair.Key, out var byCategory)) ledger[pair.Key] = byCategory = new Dictionary<string, long[]>();
                if (!byCategory.TryGetValue(category, out var row)) byCategory[category] = row = new long[3];
                if (delta > 0) row[0] += delta; else row[1] -= delta;
                row[2]++;
            }
        }

        // One bot action, wrapped: the money it moved goes to the ledger under its category, the try to coverage.
        public bool Do(string category, string action, string detail, Func<bool> act, string block = null)
        {
            category = category ?? action;
            if (!coverage.TryGetValue(action, out var cov)) cov = (0, 0, new Dictionary<string, int>());
            cov.tries++;
            if (block != null)
            {
                cov.blocks[block] = (cov.blocks.TryGetValue(block, out int n) ? n : 0) + 1;
                coverage[action] = cov;
                return false;
            }
            var before = Wallet();
            int gold = c.Gold;
            bool ok;
            try { ok = act(); }
            catch (Exception e) { ok = false; Debug.LogWarning($"AUTOPLAY {Run} {action} threw: {e.Message}"); cov.blocks["예외: " + e.GetType().Name] = 1; }
            if (ok) cov.done++;
            else cov.blocks["실패"] = (cov.blocks.TryGetValue("실패", out int f) ? f : 0) + 1;
            coverage[action] = cov;
            Book(before, category);
            Actions.Add(Day, SoulClock.HourMinute(c.Clock), category, action, detail, ok ? 1 : 0, c.Gold - gold);
            return ok;
        }

        // A try the bot looked at but the game refused (its own Block reason): coverage only.
        // Counted once a day per action and reason (the bot looks every few minutes).
        public void Blocked(string action, string reason)
        {
            if (blockedSeen.Add($"{action}|{reason}|{Day}")) Do(null, action, null, null, reason ?? "?");
        }
        readonly HashSet<string> blockedSeen = new HashSet<string>();

        public void Milestone(string name)
        {
            var all = Everyone();
            Milestones.Add(name, Day, SoulClock.HourMinute(c.Clock), F(PlayMinutes), all.Count > 0 ? F((float)all.Average(h => h.Level)) : "0", all.Count > 0 ? all.Max(h => h.Level) : 0, all.Count);
            Debug.Log($"AUTOPLAY {Run} ★ {name} · {When} · 플레이 {PlayMinutes:0}분");
        }

        public List<SoulMercenary> Everyone()
        {
            var all = new List<SoulMercenary>(c.Roster);
            foreach (var trip in c.Away) foreach (var hero in trip.Party) if (!all.Contains(hero)) all.Add(hero);
            return all;
        }

        public string Grade(SoulMercenary hero) => Grades.TryGetValue(hero.Id, out var g) ? g : "?";
        public static string GradeName(SoulStyleRarity rarity) => rarity == SoulStyleRarity.Rare ? "전설" : rarity == SoulStyleRarity.Special ? "정예" : "일반";

        // ── trips ──

        // Return has already restored the live heroes' HP; only the report retains who fell.
        public int Fallen(SoulExpedition trip) => c.LastReport(trip.Number)?.Heroes.Count(h => !h.Alive) ?? 0;

        public void Trip(SoulExpedition trip, AutoPlayTripStart start)
        {
            var session = trip.Session;
            var report = c.LastReport(trip.Number);
            string kind = trip.Wave > 0 ? "웨이브" : trip.Challenge ? "보스 훈련소" : "던전";
            int fallen = report != null ? report.Heroes.Count(h => !h.Alive) : 0;
            int id = ++TripCount;
            if (session.Defeated) WipeCount++;
            FallenCount += fallen;
            int items = 0, books = 0, souls = 0;
            if (report != null)
                foreach (var find in report.Found)
                {
                    if (find.Kind == SoulFindKind.Item) items++;
                    else if (find.Kind == SoulFindKind.Book) books++;
                    else if (find.Kind == SoulFindKind.Soul) souls++;
                }
            Trips.Add(id, kind, trip.Number, SoulClock.Day(start.Clock), SoulClock.HourMinute(start.Clock), SoulClock.HourMinute(c.Clock), F(c.Clock - start.Clock),
                start.Target, start.Mode, session.Floor, report?.Outcome ?? trip.Status, session.Defeated ? 1 : 0, fallen,
                string.Join("/", trip.Party.Select(h => $"{h.Name}({h.Job})")),
                string.Join("/", start.Levels), string.Join("/", trip.Party.Select(h => h.Level)), session.Gold, items, books, souls,
                c.FloorsCleared > start.FloorsCleared ? c.FloorsCleared : 0, WhyHome(session), session.BossesDefeated, string.Join("/", session.ChallengeWins));
            if (trip.Challenge) Portal(id, trip, start);
            if (report == null) return;
            Feed(kind, trip, report);
            foreach (var hero in report.Heroes)
            {
                var merc = trip.Party.Find(h => h.Id == hero.Id);
                var dmg = hero.Meter.Ranked(SoulMeterKind.Damage).FirstOrDefault();
                var heal = hero.Meter.Ranked(SoulMeterKind.Heal).FirstOrDefault();
                TripHeroes.Add(id, kind, session.Floor, hero.Name, merc?.Job ?? "", merc != null ? Grade(merc) : "?", hero.LevelFrom, hero.LevelTo, hero.Alive ? 1 : 0, hero.Kills,
                    F(hero.Dealt), F(hero.Meter.Total(SoulMeterKind.Heal)), F(hero.Meter.Total(SoulMeterKind.Prevent)), F(hero.Taken), hero.Evasions, hero.Guards,
                    dmg != null ? dmg.Source : "", heal != null ? heal.Source : "");
            }
        }

        // Why the party came up: the retreat's reason if the dungeon log still has it, else its last line.
        static string WhyHome(SoulDungeonSession session)
        {
            const string tail = " — 출구로 향합니다";
            var retreat = session.Events.FirstOrDefault(e => e.EndsWith(tail));
            return retreat != null ? retreat.Substring(0, retreat.Length - tail.Length) : session.Events.FirstOrDefault() ?? "";
        }

        // ── a day's line (taken at midnight, and once at the end) ──

        public void DayLine(int day)
        {
            var all = Everyone();
            int n = Mathf.Max(1, all.Count);
            var gear = all.SelectMany(h => h.Equipment).ToList();
            int perkRanks = c.Perks.Values.Sum();
            Days.Add(day, F(PlayMinutes), c.Gold, c.Stones, c.Potions, all.Count, c.Parties.Count, c.PartySize,
                F(all.Count > 0 ? (float)all.Average(h => h.Level) : 0), all.Count > 0 ? all.Min(h => h.Level) : 0, all.Count > 0 ? all.Max(h => h.Level) : 0,
                F(all.Count > 0 ? (float)all.Average(h => SoulParty.PowerOf(h)) : 0), all.Count > 0 ? all.Max(h => SoulParty.PowerOf(h)) : 0,
                F(gear.Count > 0 ? (float)gear.Average(i => i.Grade) : 0),
                F(all.Sum(h => h.AllActiveSkills().Count(s => !s.Basic)) / (float)n), F(all.Sum(h => h.OwnedPassives().Count) / (float)n), F(all.Sum(h => h.Souls.Count) / (float)n),
                c.FloorsCleared, c.WavesCleared, TripCount, WipeCount, FallenCount,
                c.Level(SoulBuildingKind.Guild), c.Level(SoulBuildingKind.Church), c.Level(SoulBuildingKind.Shop), c.Level(SoulBuildingKind.Training), c.Level(SoulBuildingKind.Board),
                perkRanks, c.Inventory.Count, F((float)(SimMs / 1000)), F(PartyMinutes), F(PartyMinutes > 0 ? (float)(SimMs / PartyMinutes) : 0),
                c.GuildLevel, c.Legacy, c.Level(SoulBuildingKind.FlagStand), c.FlagsOwned.Count, c.FlagsRaised.Count(id => id != null), c.Level(SoulBuildingKind.Storage),
                F(gear.Count > 0 ? (float)gear.Average(i => i.Plus) : 0), gear.Count > 0 ? gear.Max(i => i.Plus) : 0, ForgeTries, ForgeUps, ForgeGreats,
                c.AlchemyLevel, c.FinishedRecipes.Count, all.Count(h => h.Talents.Any(t => t.Key != null && t.Key.Kind == SoulTalentKind.Career)), CareerHires, UrgentDone, UrgentExpired);
        }

        // ── writing ──

        public void Write(string folder, AutoPlayProfile profile, int seed, string ending, double wallSeconds)
        {
            Directory.CreateDirectory(folder);
            Days.Save(Path.Combine(folder, "days.csv"));
            Trips.Save(Path.Combine(folder, "trips.csv"));
            TripHeroes.Save(Path.Combine(folder, "trip_heroes.csv"));
            Waves.Save(Path.Combine(folder, "waves.csv"));
            LevelUps.Save(Path.Combine(folder, "levelups.csv"));
            Actions.Save(Path.Combine(folder, "actions.csv"));
            Milestones.Save(Path.Combine(folder, "milestones.csv"));
            Economy().Save(Path.Combine(folder, "economy.csv"));
            Coverage().Save(Path.Combine(folder, "coverage.csv"));
            Heroes().Save(Path.Combine(folder, "heroes.csv"));
            Portals.Save(Path.Combine(folder, "boss_portal.csv"));
            Tournaments.Save(Path.Combine(folder, "tournaments.csv"));
            JobTable(Jobs).Save(Path.Combine(folder, "jobs.csv"));
            SkillTable(Skills).Save(Path.Combine(folder, "skills.csv"));
            Outliers(Jobs, Skills).Save(Path.Combine(folder, "outliers.csv"));
            RawJobs().Save(Path.Combine(folder, "jobs_raw.csv"));   // (sums: the batch adds games together)
            RawSkills().Save(Path.Combine(folder, "skills_raw.csv"));
            File.WriteAllText(Path.Combine(folder, "summary.txt"), Summary(profile, seed, ending, wallSeconds), new UTF8Encoding(true));
        }

        public Table Economy()
        {
            var table = new Table("resource", "category", "in", "out", "net", "times");
            foreach (var resource in ledger.OrderBy(r => r.Key == "금화" ? 0 : 1).ThenBy(r => r.Key))
                foreach (var row in resource.Value.OrderByDescending(r => r.Value[0] + r.Value[1]))
                    table.Add(resource.Key, row.Key, row.Value[0], row.Value[1], row.Value[0] - row.Value[1], row.Value[2]);
            return table;
        }

        public Table Coverage()
        {
            var table = new Table("action", "tries", "done", "blocks");
            foreach (var pair in coverage.OrderBy(p => p.Key))
                table.Add(pair.Key, pair.Value.tries, pair.Value.done, string.Join("; ", pair.Value.blocks.OrderByDescending(b => b.Value).Select(b => $"{b.Key}×{b.Value}")));
            return table;
        }

        public Table Heroes()
        {
            var table = new Table("hero", "job", "grade", "joined_day", "level", "trained", "wounds", "condition", "deepest", "power", "gear", "skills", "passives", "talents", "souls");
            foreach (var hero in Everyone())
                table.Add(hero.Name, hero.Job, Grade(hero), JoinedDay.TryGetValue(hero.Id, out int d) ? d : 1, hero.Level, hero.Trained, hero.Wounds, F(hero.Condition),
                    hero.HighestFloorCleared, SoulParty.PowerOf(hero), string.Join(" ", hero.Equipment.Select(i => i.Plus > 0 ? $"{i.Grade}+{i.Plus}" : i.Grade.ToString())),
                    string.Join(" ", hero.AllActiveSkills().Where(s => !s.Basic).Select(s => $"{s.SkillName}{hero.SkillLevel(s)}")),
                    string.Join(" ", hero.OwnedPassives().Select(p => p.SkillName)),
                    string.Join(" ", hero.Talents.Select(t => $"{t.Key.name}{t.Value}")),
                    string.Join(" ", hero.Souls.Select(s => s.OriginMonster)));
            return table;
        }

        string Summary(AutoPlayProfile profile, int seed, string ending, double wallSeconds)
        {
            var s = new StringBuilder();
            var all = Everyone();
            s.AppendLine($"자동 플레이 — 프로필 {profile.Name} · 시드 {seed} · GoldRate {SoulCampaign.GoldRate}");
            s.AppendLine($"종료: {ending} · {When} · 플레이 시간(관전 없음) {PlayMinutes:0}분 ({PlayMinutes / 60f:0.0}시간) · 계산 {wallSeconds / 60:0.0}분");
            s.AppendLine($"웨이브 {c.WavesCleared}/{c.WaveCount} · 최고 돌파 {c.FloorsCleared}층 · 출정 {TripCount}회 · 전멸 {WipeCount} · 쓰러짐 {FallenCount}");
            if (all.Count > 0) s.AppendLine($"용병 {all.Count}명 · Lv 평균 {all.Average(h => h.Level):0.0} (최저 {all.Min(h => h.Level)}, 최고 {all.Max(h => h.Level)}) · 금화 {c.Gold}");
            var worn = all.SelectMany(h => h.Equipment).Where(i => i != null).ToList();
            s.AppendLine($"길드 Lv.{c.GuildLevel} · 전승 {c.Legacy} · 깃발 {c.FlagsRaised.Count(id => id != null)}/{c.FlagSlotsOpen}칸 세움 (보유 {c.FlagsOwned.Count}) · 강화 {ForgeUps}/{ForgeTries}회 성공 (대성공 {ForgeGreats}, 착용 최고 +{(worn.Count > 0 ? worn.Max(i => i.Plus) : 0)})"
                + $" · 영약 {c.FinishedRecipes.Count}종 (공방 Lv.{c.AlchemyLevel}) · 경력 용병 고용 {CareerHires} · 긴급 의뢰 완료 {UrgentDone} / 기한 초과 {UrgentExpired}");
            s.AppendLine();
            s.AppendLine("[마일스톤]");
            foreach (var row in Milestones.Rows) s.AppendLine($"  {row[0]} — {row[1]}일차 {row[2]} · 플레이 {row[3]}분 · Lv 평균 {row[4]}/최고 {row[5]}");
            s.AppendLine();
            s.AppendLine("[웨이브 시도]");
            foreach (var row in Waves.Rows) s.AppendLine($"  {row[0]}차 #{row[1]} — {row[2]}일차 {row[3]} · 방어 {row[5]}명 Lv {row[6]}/{row[7]} · 몬스터 {row[8]} · {row[9]} · 쓰러짐 {row[10]} · {row[11]}분");
            s.AppendLine();
            s.AppendLine("[경제: 금화]");
            if (ledger.TryGetValue("금화", out var gold))
            {
                foreach (var row in gold.Where(r => r.Value[0] > 0).OrderByDescending(r => r.Value[0])) s.AppendLine($"  + {row.Key}: {row.Value[0]} ({row.Value[2]}회)");
                foreach (var row in gold.Where(r => r.Value[1] > 0).OrderByDescending(r => r.Value[1])) s.AppendLine($"  - {row.Key}: {row.Value[1]} ({row.Value[2]}회)");
            }
            s.AppendLine();
            s.AppendLine("[경제: 그 밖의 재화 (순변화)]");
            foreach (var resource in ledger.Where(r => r.Key != "금화"))
                s.AppendLine($"  {resource.Key}: " + string.Join(", ", resource.Value.Select(r => $"{r.Key} {(r.Value[0] - r.Value[1] >= 0 ? "+" : "")}{r.Value[0] - r.Value[1]}")));
            s.AppendLine();
            s.AppendLine("[기능 사용 (시도/성공 — 막힌 이유)]");
            foreach (var pair in coverage.OrderBy(p => p.Key))
                s.AppendLine($"  {pair.Key}: {pair.Value.tries}/{pair.Value.done}" + (pair.Value.blocks.Count > 0 ? " — " + string.Join(", ", pair.Value.blocks.OrderByDescending(b => b.Value).Take(4).Select(b => $"{b.Key}×{b.Value}")) : ""));
            return s.ToString();
        }

        public static string F(float value) => value.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
    }

    // What a party was as it left (the trip line needs it once it is back).
    public sealed class AutoPlayTripStart
    {
        public float Clock;
        public int Target, FloorsCleared;
        public string Mode;
        public List<int> Levels = new List<int>();
    }

    // A CSV table in memory.
    public sealed class Table
    {
        public readonly string[] Header;
        public readonly List<string[]> Rows = new List<string[]>();
        public Table(params string[] header) { Header = header; }

        public void Add(params object[] cells)
            => Rows.Add(cells.Select(cell => cell is float f ? AutoPlayRecorder.F(f) : Convert.ToString(cell, System.Globalization.CultureInfo.InvariantCulture) ?? "").ToArray());

        public void Save(string path)
        {
            var s = new StringBuilder();
            s.AppendLine(string.Join(",", Header.Select(Quote)));
            foreach (var row in Rows) s.AppendLine(string.Join(",", row.Select(Quote)));
            File.WriteAllText(path, s.ToString(), new UTF8Encoding(true));
        }

        static string Quote(string cell)
        {
            if (cell == null) return "";
            return cell.IndexOfAny(new[] { ',', '"', '\n' }) >= 0 ? "\"" + cell.Replace("\"", "\"\"") + "\"" : cell;
        }
    }
}
#endif
