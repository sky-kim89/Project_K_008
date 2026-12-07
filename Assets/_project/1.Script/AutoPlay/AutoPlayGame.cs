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
    // One game, start to end: a company of its own (its own wallet — the real save, SoulCampaign.Current and
    // UserDataManager are never touched), the bot deciding, the clock running, everything written as tables.
    public static class AutoPlayGame
    {
        public static AutoPlayRecorder Last; // the game just played
        public static string StatusPath;     // a line about the game under way, for the window (SoulAutoPlayWindow)
        public static string StatusPrefix = "";
        public static Func<string, float, bool> Cancel; // (editor: a cancellable progress bar) true: stop this game

        public static readonly string[] RunHeader = { "profile", "seed", "ending", "days", "play_min", "waves", "floors", "trips", "wipes", "fallen", "roster", "lv_avg", "lv_max", "gold", "wall_min", "difficulty", "wave_count" };

        static void Status(AutoPlayRecorder rec, SoulCampaign c, AutoPlayBot bot, System.Diagnostics.Stopwatch watch, string state, string history)
        {
            if (string.IsNullOrEmpty(StatusPath)) return;
            var all = rec.Everyone();
            var parties = c.Parties.Where(p => p.Members.Count > 0).Select(p =>
            {
                var trip = c.Away.Find(t => t.Squad == p && !t.Settled);
                bool inTournament = c.TournamentRunning && c.Tournament.Trip?.Squad == p && !c.Tournament.PlayerOut;
                string action = inTournament ? $"토너먼트 {SoulTournament.RoundName(c.Tournament.Round)}"
                    : trip != null ? $"{(trip.Wave > 0 ? "웨이브 방어" : trip.Challenge ? "보스 훈련소" : "일반 포탈")} · {trip.Status}"
                    : p.Members.Any(c.InTreatment) ? "치료 대기" : "대기 중";
                var souls = p.Members.SelectMany(h => h.Souls.Select(s => (s.Grade, Level: h.SoulLevel(s)))).ToArray();
                var gear = p.Members.SelectMany(h => h.Equipment).ToArray();
                string soulText = souls.Length == 0 ? "영혼 없음" : $"영혼 Lv {souls.Average(s => s.Level):0.0} / 등급 {souls.Average(s => s.Grade):0.0}";
                string gearText = gear.Length == 0 ? "장비 없음" : $"장비 등급 {gear.Average(g => g.Grade):0.0}";
                string rarity = string.Join("/", p.Members.GroupBy(h => h.Rarity).OrderBy(g => g.Key)
                    .Select(g => $"{AutoPlayRecorder.GradeName(g.Key)} {g.Count()}"));
                return $"{p.Number}파티 (Lv {p.Members.Average(h => h.Level):0.0} + {p.Members.Average(h => h.Trained):0.0}) — {action} | {soulText} · {gearText} · 용병 {p.Members.Average(h => h.Grade):0.0}등급 ({rarity})";
            });
            string line = string.Join("\t", StatusPrefix, rec.Run, state, rec.Day, $"{c.WavesCleared}/{c.WaveCount}", c.FloorsCleared, all.Count,
                AutoPlayRecorder.F(all.Count > 0 ? (float)all.Average(h => h.Level) : 0), c.Gold, rec.TripCount, AutoPlayRecorder.F(rec.PlayMinutes),
                AutoPlayRecorder.F((float)watch.Elapsed.TotalSeconds), AutoPlayRecorder.F(rec.PartyMinutes > 0 ? (float)(rec.SimMs / rec.PartyMinutes) : 0),
                SoulClock.HourMinute(c.Clock), bot.WaveStatus(), SoulCampaign.TierNames[Mathf.Clamp(c.TournamentTier, 0, SoulCampaign.TopTier)],
                c.Tokens, string.Join("\t", parties));
            try
            {
                File.WriteAllText(StatusPath, line, new UTF8Encoding(false));
                Directory.CreateDirectory(Path.GetDirectoryName(history));
                if (!File.Exists(history))
                    File.WriteAllText(history, "worker_progress\trun\tstate\tday\twaves\tfloors\troster\tlv_avg\tgold\ttrips\tplay_min\twall_sec\tms_per_party_min\tgame_time\twave_state\ttournament_tier\ttokens\tparties...\n", Encoding.UTF8);
                File.AppendAllText(history, line + "\n", new UTF8Encoding(false));
            }
            catch (IOException) { }
        }

        // The game rolls a found piece's look and options on dice of its own seeded from the clock (SoulItemRules.GearDice),
        // so two runs of one seed part ways at the first drop: seeded from the game's seed here, by reflection.
        public static void SeedGameDice(int seed)
        {
            var field = typeof(SoulItemRules).GetField("GearDice", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            if (field == null) { Debug.LogWarning("AUTOPLAY SoulItemRules.GearDice 없음 — 같은 시드도 판마다 달라질 수 있습니다"); return; }
            field.SetValue(null, new System.Random(seed ^ 0x6ea2));
        }

        public static string[] Play(SoulVillageData village, AutoPlayProfile profile, int seed, string folder, float wallMinutes)
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();
            SeedGameDice(seed);
            var c = new SoulCampaign(village, seed, new ItemData(), founding: true, jobBundles: AutoPlayBatch.JobBundles) { Difficulty = AutoPlayBatch.Difficulty };
            var rec = new AutoPlayRecorder(c, $"{profile.Name}#{seed}");
            var bot = new AutoPlayBot(c, profile, rec, seed);
            string ending = "?";
            string history = Path.Combine(folder, "live_status.tsv");
            try
            {
                bot.Found();
                rec.Milestone("창단");
                int day = rec.Day;
                float lastLook = float.MinValue;
                int awayCount = -1;
                double nextStatus = 0;
                int waveFallen = 0, waveWipes = 0;
                int readyLosses = 0;
                const double readyThreshold = .8;
                const int maxReadyLosses = 3;
                int soulGradeCap = c.FinalFloor; // 최고 영혼 등급 기준 (영혼 등급 = 층)
                (double level, double gear, double soulGrade, double soulLevel) readiness = default;
                while (true)
                {
                    if (c.DayResultPending != null) c.ConfirmDayResult();
                    if (c.Victory) { ending = $"{c.WaveCount}웨이브 격퇴"; break; }
                    // everyone dead and no hire affordable: the game's 전멸 question (메인으로) — nothing more can happen
                    if (c.Wiped && !c.Founding && !c.Offers.Any(o => o.Price <= c.Gold)) { ending = "용병단 전멸"; break; }
                    if (rec.Day > profile.MaxDays) { ending = $"{profile.MaxDays}일 상한"; break; }
                    if (watch.Elapsed.TotalMinutes > wallMinutes) { ending = $"계산 시간 상한 {wallMinutes}분"; break; }
                    if (!c.WaveActive && (c.Clock - lastLook >= 10 || c.Away.Count != awayCount))
                    {
                        bot.Act();
                        lastLook = c.Clock;
                    }
                    awayCount = c.Away.Count;

                    // the clock: a minute at a time while anyone is out (a trip runs eight dungeon seconds a minute), ten at home
                    var trips = c.Away.ToList();
                    int floors = c.FloorsCleared, waves = c.WavesCleared;
                    bool waveOn = c.WaveActive;
                    if (waveOn && c.Clock == bot.WaveStartClock)
                    {
                        var heroes = trips.Where(t => t.Wave > 0).SelectMany(t => t.Party).Distinct().ToArray();
                        if (heroes.Length > 0)
                            readiness = (
                                heroes.Average(h => (double)h.Level / SoulMercenary.MaxLevel),
                                heroes.Average(h => h.Equipment.Count == 0 ? 0 : h.Equipment.Average(g => (double)g.Grade / SoulItemRules.MaxGrade)),
                                heroes.Average(h => h.Souls.Count == 0 ? 0 : h.Souls.Average(s => (double)s.Grade / soulGradeCap)),
                                heroes.Average(h => h.Souls.Count == 0 ? 0 : h.Souls.Average(s => (double)h.SoulLevel(s) / s.MaxLevel)));
                    }
                    if (waveOn) bot.WatchWave(); // (after the snapshot above: a squad it sends home is counted as back below)
                    else bot.WatchTrips();       // the player's 탈출 down in the dungeon (지휘 판단)
                    var before = rec.Wallet();
                    float step = c.Away.Count > 0 ? 1f : 10f;
                    rec.PartyMinutes += c.Away.Count * step;
                    var tick = System.Diagnostics.Stopwatch.StartNew();
                    c.Advance(step, 1e9f);
                    rec.SimMs += tick.Elapsed.TotalMilliseconds;
                    var settled = trips.Where(t => t.Settled).ToList();
                    bool tournamentOver = bot.Entered != null && bot.Entered.Over;
                    rec.Book(before, settled.Count > 0 ? (settled.Any(t => t.Wave > 0) ? "웨이브 귀환" : settled.Any(t => t.Challenge) ? "보스 훈련소 귀환" : "던전 귀환") : tournamentOver ? "토너먼트 보상" : "시간 경과");
                    if (tournamentOver) { rec.Tournament(bot.Entered, bot.EnteredLevels); bot.Entered = null; }

                    // the last floor done: nothing left below, home (a player would press 귀환)
                    foreach (var trip in c.Away.Where(t => t.Wave == 0 && !t.Settled && t.Waiting).ToList())
                    {
                        rec.Do("던전 귀환", "최종층 귀환", trip.Name, () => { c.Escape(trip); return true; });
                        settled.Add(trip);
                    }
                    foreach (var trip in settled)
                    {
                        if (trip.Wave > 0)
                        {
                            waveFallen += rec.Fallen(trip);
                            if (trip.Session.Defeated) waveWipes++;
                        }
                        rec.Trip(trip, bot.Starts.TryGetValue(trip, out var start) ? start : new AutoPlayTripStart { Clock = c.Clock });
                        bot.OnTrip(trip);
                        bot.Starts.Remove(trip);
                    }
                    for (int f = floors + 1; f <= c.FloorsCleared; f++) rec.Milestone($"{f}층 첫 돌파");
                    if (waveOn && !c.WaveActive)
                    {
                        bool held = c.WavesCleared > waves;
                        bool ready = bot.WaveNumber >= c.WaveCount - 1 && Math.Min(Math.Min(readiness.level, readiness.gear), Math.Min(readiness.soulGrade, readiness.soulLevel)) >= readyThreshold;
                        readyLosses = held || !ready ? 0 : readyLosses + 1;
                        rec.Waves.Add(bot.WaveNumber, bot.WaveAttempt, SoulClock.Day(bot.WaveStartClock), SoulClock.HourMinute(bot.WaveStartClock), AutoPlayRecorder.F(rec.PlayMinutes),
                            bot.WaveDefenders, AutoPlayRecorder.F(bot.WaveLevelAvg), bot.WaveLevelMax, bot.WaveMonsters, held ? "격퇴" : "실패", waveFallen, AutoPlayRecorder.F(c.Clock - bot.WaveStartClock), waveWipes,
                            AutoPlayRecorder.F((float)(readiness.level * 100)), AutoPlayRecorder.F((float)(readiness.gear * 100)),
                            AutoPlayRecorder.F((float)(readiness.soulGrade * 100)), AutoPlayRecorder.F((float)(readiness.soulLevel * 100)), readyLosses);
                        bot.OnWaveEnd(held, waveFallen);
                        waveFallen = waveWipes = 0;
                        if (held) rec.Milestone($"{bot.WaveNumber}차 웨이브 격퇴");
                        else Debug.Log($"AUTOPLAY {rec.Run} {bot.WaveNumber}차 웨이브 실패 (시도 {bot.WaveAttempt})");
                        if (readyLosses >= maxReadyLosses)
                        {
                            ending = $"{bot.WaveNumber}차 웨이브 · 성장 지표 80% 이상에서 {maxReadyLosses}연패";
                            break;
                        }
                    }
                    if (rec.Day != day)
                    {
                        rec.DayLine(day);
                        var all = rec.Everyone();
                        Debug.Log($"AUTOPLAY {rec.Run} day {day} · 웨이브 {c.WavesCleared} · 돌파 {c.FloorsCleared}층 · 용병 {all.Count} Lv {(all.Count > 0 ? all.Average(h => h.Level) : 0):0.0} · 금화 {c.Gold} · 출정 {rec.TripCount} · {watch.Elapsed.TotalSeconds:0}s (던전 계산 {rec.SimMs / 1000:0}s, 파티·분당 {(rec.PartyMinutes > 0 ? rec.SimMs / rec.PartyMinutes : 0):0}ms)");
                        day = rec.Day;
                        rec.Write(folder, profile, seed, $"진행 중 ({day}일차)", watch.Elapsed.TotalSeconds); // a stopped run keeps its tables
                        if (Cancel != null && Cancel($"{rec.Run} {day}일차 · 웨이브 {c.WavesCleared}/{c.WaveCount}", Mathf.Clamp01(c.WavesCleared / (float)c.WaveCount))) { ending = "취소"; break; }
                    }
                    if (watch.Elapsed.TotalSeconds >= nextStatus)
                    {
                        if (!string.IsNullOrEmpty(StatusPath) && File.Exists(StatusPath + ".stop")) { ending = "사용자 중지"; break; }
                        Status(rec, c, bot, watch, "진행 중", history);
                        nextStatus = watch.Elapsed.TotalSeconds + 2;
                    }
                }
                if (c.Victory) rec.Milestone($"{c.WaveCount}웨이브 격퇴 (종료)");
            }
            catch (Exception e)
            {
                ending = "예외: " + e.Message;
                Debug.LogError($"AUTOPLAY {rec.Run} Exception: {e}");
            }
            if (rec.Days.Rows.Count == 0 || rec.Days.Rows[rec.Days.Rows.Count - 1][0] != rec.Day.ToString()) rec.DayLine(rec.Day);
            rec.Write(folder, profile, seed, ending, watch.Elapsed.TotalSeconds);
            Last = rec;
            Status(rec, c, bot, watch, ending, history);
            var everyone = rec.Everyone();
            Debug.Log($"AUTOPLAY {rec.Run} END {ending} · {rec.When} · 플레이 {rec.PlayMinutes:0}분 · 웨이브 {c.WavesCleared} · {watch.Elapsed.TotalMinutes:0.0}분 계산");
            var row = new[]
            {
                profile.Name, seed.ToString(), ending, rec.Day.ToString(), AutoPlayRecorder.F(rec.PlayMinutes), c.WavesCleared.ToString(), c.FloorsCleared.ToString(),
                rec.TripCount.ToString(), rec.WipeCount.ToString(), rec.FallenCount.ToString(), everyone.Count.ToString(),
                AutoPlayRecorder.F(everyone.Count > 0 ? (float)everyone.Average(h => h.Level) : 0), (everyone.Count > 0 ? everyone.Max(h => h.Level) : 0).ToString(),
                c.Gold.ToString(), AutoPlayRecorder.F((float)watch.Elapsed.TotalMinutes), SoulCampaign.DifficultyName(c.Difficulty), c.WaveCount.ToString(),
            };
            var run = new Table(RunHeader);
            run.Rows.Add(row);
            run.Save(Path.Combine(folder, "run.csv"));
            return row;
        }
    }

    // A list of games (profile × seed) into one batch folder, and the batch's tables over all of them. Several
    // processes (the auto-play build, side by side) may fill one batch folder, each its own games: Merge reads every
    // game folder back, so it does not matter who played what.
    public static class AutoPlayBatch
    {
        // The company every game of the batch starts (-autoplayDifficulty normal|hard|extreme, -autoplayBundles 0–4):
        // bundles 0 = what a player choosing this difficulty has met (보통 1, 어려움 2, 최상 3), else that many (4: every job).
        public static SoulDifficulty Difficulty = SoulDifficulty.Normal;
        public static int Bundles;
        public static int JobBundles => Bundles > 0 ? Mathf.Clamp(Bundles, 1, SoulLegacy.BundleCount) : SoulLegacy.BundlesFor((int)Difficulty - 1);

        public static SoulDifficulty ParseDifficulty(string text)
        {
            switch ((text ?? "").Trim().ToLowerInvariant())
            {
                case "hard": case "어려움": case "1": return SoulDifficulty.Hard;
                case "extreme": case "최상": case "2": return SoulDifficulty.Extreme;
                default: return SoulDifficulty.Normal;
            }
        }

        public static (string profile, int seed)[] ParseJobs(string text)
            => (text ?? "").Split(new[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries).Select(job =>
            {
                var parts = job.Split(':');
                return (parts[0], parts.Length > 1 && int.TryParse(parts[1], out int seed) ? seed : 1);
            }).ToArray();

        public static void Run(SoulVillageData village, (string profile, int seed)[] jobs, int days, float wallMinutes, float goldRate, string folder, string statusName)
        {
            float gameGoldRate = SoulCampaign.GoldRate;
            SoulCampaign.GoldRate = goldRate;
            Directory.CreateDirectory(folder);
            AutoPlayGame.StatusPath = Path.Combine(folder, statusName);
            try
            {
                for (int i = 0; i < jobs.Length; i++)
                {
                    var profile = AutoPlayProfile.Named(jobs[i].profile);
                    profile.MaxDays = days;
                    AutoPlayGame.StatusPrefix = $"{i + 1}/{jobs.Length}";
                    AutoPlayGame.Play(village, profile, jobs[i].seed, Path.Combine(folder, $"{profile.Name}_s{jobs[i].seed}"), wallMinutes);
                }
                // Keep the final snapshot available after this worker exits.
            }
            finally { SoulCampaign.GoldRate = gameGoldRate; }
        }

        // Every game folder in the batch (run.csv): runs side by side, milestones, jobs and skills summed, coverage.
        public static void Merge(string folder)
        {
            if (!Directory.Exists(folder)) return;
            var runs = new Table(AutoPlayGame.RunHeader);
            var milestones = new Table("profile", "seed", "event", "day", "time", "play_min", "lv_avg", "lv_max");
            var jobs = new Dictionary<string, AutoPlayRecorder.JobLine>();
            var skills = new Dictionary<string, AutoPlayRecorder.SkillLine>();
            var coverage = new Dictionary<string, int[]>();
            var economy = new Dictionary<(string resource, string category), double[]>();
            int games = 0;
            foreach (var game in Directory.GetDirectories(folder).OrderBy(d => d))
            {
                var run = ReadCsv(Path.Combine(game, "run.csv"));
                if (run.Count < 2 || run[1].Length != AutoPlayGame.RunHeader.Length) continue;
                games++;
                runs.Rows.Add(run[1]);
                string profile = run[1][0], seed = run[1][1];
                foreach (var m in ReadCsv(Path.Combine(game, "milestones.csv")).Skip(1)) milestones.Rows.Add(new[] { profile, seed }.Concat(m.Take(6)).ToArray());
                foreach (var j in ReadCsv(Path.Combine(game, "jobs_raw.csv")).Skip(1))
                {
                    var line = new AutoPlayRecorder.JobLine
                    {
                        HeroTrips = I(j, 1), Kills = I(j, 2), Fallen = I(j, 3), Dealt = D(j, 4), Healed = D(j, 5), Prevented = D(j, 6), Taken = D(j, 7),
                        DealtShare = D(j, 8), HealShare = D(j, 9), TakenShare = D(j, 10), Levels = D(j, 11),
                    };
                    AutoPlayRecorder.Merge(jobs, new Dictionary<string, AutoPlayRecorder.JobLine> { [j[0]] = line });
                }
                foreach (var s in ReadCsv(Path.Combine(game, "skills_raw.csv")).Skip(1))
                {
                    var line = new AutoPlayRecorder.SkillLine { Job = s[0], Kind = s[1], Source = s[2], Amount = D(s, 3), Uses = (long)D(s, 4), HeroTrips = I(s, 5) };
                    AutoPlayRecorder.Merge(skills, new Dictionary<string, AutoPlayRecorder.SkillLine> { [s[0] + "|" + s[1] + "|" + s[2]] = line });
                }
                foreach (var cov in ReadCsv(Path.Combine(game, "coverage.csv")).Skip(1))
                {
                    if (!coverage.TryGetValue(cov[0], out var sum)) coverage[cov[0]] = sum = new int[3];
                    int done = I(cov, 2);
                    sum[0] += I(cov, 1); sum[1] += done; if (done > 0) sum[2]++;
                }
                foreach (var row in ReadCsv(Path.Combine(game, "economy.csv")).Skip(1).Where(r => r.Length >= 4))
                {
                    var key = (row[0], row[1]);
                    if (!economy.TryGetValue(key, out var sum)) economy[key] = sum = new double[2];
                    sum[0] += D(row, 2);
                    sum[1] += D(row, 3);
                }
            }
            string runsPath = Path.Combine(folder, "runs.csv");
            if (games == 0 && File.Exists(runsPath))
            {
                // Older editor batches wrote the summary directly, without a run.csv per game.
                WriteBriefing(folder, ReadCsv(runsPath).Skip(1).Where(r => r.Length == AutoPlayGame.RunHeader.Length).ToList(),
                    ReadCsv(Path.Combine(folder, "outliers_all.csv")).Skip(1).Where(r => r.Length >= 6).ToList(),
                    ReadCsv(Path.Combine(folder, "coverage_all.csv")).Skip(1).Where(r => r.Length >= 3).ToList(), economy);
                return;
            }
            runs.Save(runsPath);
            milestones.Save(Path.Combine(folder, "milestones_all.csv"));
            AutoPlayRecorder.JobTable(jobs).Save(Path.Combine(folder, "jobs_all.csv"));
            AutoPlayRecorder.SkillTable(skills).Save(Path.Combine(folder, "skills_all.csv"));
            var outliers = AutoPlayRecorder.Outliers(jobs, skills);
            outliers.Save(Path.Combine(folder, "outliers_all.csv"));
            var covTable = new Table("action", "tries", "done", "games_used", "games");
            foreach (var pair in coverage.OrderBy(p => p.Key)) covTable.Add(pair.Key, pair.Value[0], pair.Value[1], pair.Value[2], games);
            covTable.Save(Path.Combine(folder, "coverage_all.csv"));
            var ledger = new Table("resource", "category", "in", "out", "net");
            foreach (var pair in economy.OrderBy(p => p.Key.resource).ThenByDescending(p => p.Value.Sum()))
                ledger.Add(pair.Key.resource, pair.Key.category, pair.Value[0], pair.Value[1], pair.Value[0] - pair.Value[1]);
            ledger.Save(Path.Combine(folder, "economy_all.csv"));
            WriteBriefing(folder, runs.Rows, outliers.Rows, covTable.Rows, economy);
        }

        static void WriteBriefing(string folder, List<string[]> runs, List<string[]> outliers, List<string[]> coverage,
            Dictionary<(string resource, string category), double[]> economy)
        {
            var report = new StringBuilder("# 자동 플레이 테스트 브리핑\n\n");
            string settings = Path.Combine(folder, "batch.txt");
            var config = File.Exists(settings) ? File.ReadAllLines(settings) : Array.Empty<string>();
            var planned = config.FirstOrDefault(line => line.StartsWith("jobs="))?.Substring(5);
            report.AppendLine($"결과 저장 **{runs.Count}판**{(int.TryParse(planned, out int total) ? $" / 계획 {total}판" : "")}. 진행 중이거나 결과가 저장되지 않은 판은 집계에서 제외합니다.\n");
            if (config.Length > 0) report.AppendLine(string.Join(" · ", config.Select(line => "\x60" + line + "\x60")) + "\n");
            if (runs.Count > 0)
            {
                report.AppendLine("| 프로필 | 표본 | 최종 웨이브 격퇴 | 격퇴까지 평균(분) | 평균 웨이브 / 돌파 층 | 평균 Lv | 평균 전멸 | 평균 최종 금화 |");
                report.AppendLine("|---|---:|---:|---:|---:|---:|---:|---:|");
                foreach (var group in runs.GroupBy(r => r[0]))
                {
                    var wins = group.Where(r => I(r, 5) >= (I(r, 16) > 0 ? I(r, 16) : 8)).ToArray();
                    string time = wins.Length == 0 ? "—" : wins.Average(r => D(r, 4)).ToString("0.0");
                    report.AppendLine($"| {group.Key} | {group.Count()} | {wins.Length}/{group.Count()} ({(double)wins.Length / group.Count():P0}) | {time} | {group.Average(r => D(r, 5)):0.0} / {group.Average(r => D(r, 6)):0.0} | {group.Average(r => D(r, 11)):0.0} | {group.Average(r => D(r, 8)):0.0} | {group.Average(r => D(r, 13)):N0} |");
                }
                report.AppendLine("\n종료 사유: " + string.Join(" · ", runs.GroupBy(r => r[2]).Select(g => $"{g.Key} {g.Count()}판")));
                report.AppendLine("\n## 재화 흐름 (전체 합산)\n");
                if (economy.Count == 0) report.AppendLine("- 집계 데이터 없음.");
                foreach (var group in economy.GroupBy(p => p.Key.resource))
                {
                    var source = group.OrderByDescending(p => p.Value[0]).First();
                    var sink = group.OrderByDescending(p => p.Value[1]).First();
                    report.AppendLine($"- **{group.Key}**: 유입 {group.Sum(p => p.Value[0]):N0}, 유출 {group.Sum(p => p.Value[1]):N0}. 최대 유입: {source.Key.category} ({source.Value[0]:N0}), 최대 유출: {sink.Key.category} ({sink.Value[1]:N0}).");
                }
                report.AppendLine("\n## 밸런스 검토 후보\n");
                report.AppendLine("직업 역할, 스킬의 범위와 표본 수를 함께 확인하세요. 이상치만으로 과성능을 확정하지 않습니다.\n");
                foreach (var row in outliers.Take(8)) report.AppendLine($"- {row[0]} — {row[1]}: {row[2]} ({row[5]})");
                if (outliers.Count == 0) report.AppendLine("- 검출된 후보 없음.");
                var unused = coverage.Where(r => I(r, 2) == 0).Select(r => r[0]).ToArray();
                report.AppendLine("\n성공 기록이 없는 시도: " + (unused.Length == 0 ? "없음" : string.Join(", ", unused)) + ". 시도하지 않은 기능은 이 목록에 포함되지 않습니다.");
            }
            File.WriteAllText(Path.Combine(folder, "briefing.md"), report.ToString(), new UTF8Encoding(false));
        }

        static int I(string[] row, int i) => i < row.Length && int.TryParse(row[i], out int v) ? v : 0;
        static double D(string[] row, int i) => i < row.Length && double.TryParse(row[i], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double v) ? v : 0;

        public static List<string[]> ReadCsv(string path)
        {
            var rows = new List<string[]>();
            if (!File.Exists(path)) return rows;
            string text;
            try
            {
                using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (var reader = new StreamReader(stream, Encoding.UTF8, true)) text = reader.ReadToEnd();
            }
            catch (IOException) { return rows; }
            foreach (var raw in text.Split('\n'))
            {
                string line = raw.TrimEnd('\r');
                if (line.Length == 0) continue;
                var cells = new List<string>();
                var cur = new StringBuilder();
                bool quoted = false;
                for (int i = 0; i < line.Length; i++)
                {
                    char ch = line[i];
                    if (quoted)
                    {
                        if (ch == '"' && i + 1 < line.Length && line[i + 1] == '"') { cur.Append('"'); i++; }
                        else if (ch == '"') quoted = false;
                        else cur.Append(ch);
                    }
                    else if (ch == '"') quoted = true;
                    else if (ch == ',') { cells.Add(cur.ToString()); cur.Clear(); }
                    else cur.Append(ch);
                }
                cells.Add(cur.ToString());
                rows.Add(cells.ToArray());
            }
            return rows;
        }
    }
}
#endif
