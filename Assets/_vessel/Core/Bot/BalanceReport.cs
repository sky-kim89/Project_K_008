using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Vessel.Core.Content;
using Vessel.Core.Meta;

namespace Vessel.Core.Bot
{
    /// <summary>판별 기록(runs.csv 한 줄).</summary>
    public sealed class RunRow
    {
        public string Job;
        public int Run;                  // 1부터
        public int RebirthStageBefore;   // 판 시작 때 윤회 단계
        public int ImprintLevelsBefore;  // 판 시작 때 각인 단계 합
        public int Zone;
        public bool Victory;
        public string End;
        public float Survival;
        public int Level, Kills, Souls, Fusions, VesselTalents, Embers;
        public float BasicL3, BasicL5;
    }

    /// <summary>
    /// 밸런스 리포트 (계획 M4): 직업마다 새 저장으로 MetaBot을 N판 돌려 "판 → 보상 → 각인 구매 → 다음 판" 고리를 잼.
    /// CSV 2개(runs, minutes)와 요약 표 줄을 문자열로 만듦 — 파일 쓰기·시간 재기는 테스트 쪽(Tests~ Program).
    /// 보스가 아직 없어 "승리" = 12:00 생존(임시).
    /// </summary>
    public sealed class BalanceReport
    {
        public readonly List<RunRow> Runs = new List<RunRow>();
        public readonly List<KeyValuePair<RunRow, MinuteRow>> MinuteRows = new List<KeyValuePair<RunRow, MinuteRow>>();

        public static BalanceReport Run(string[] jobs, int runs, ulong seed, CardPolicy policy, bool ignoreJobLocks)
        {
            var rep = new BalanceReport();
            for (int j = 0; j < jobs.Length; j++)
            {
                var bot = new MetaBot(MetaState.NewGame()) { PreferredJob = jobs[j], IgnoreJobLocks = ignoreJobLocks, Policy = policy };
                for (int k = 1; k <= runs; k++)
                {
                    int imprints = 0;
                    foreach (var kv in bot.Meta.Imprints) imprints += kv.Value;
                    var row = new RunRow { Job = bot.NextJob(), Run = k, RebirthStageBefore = bot.Meta.RebirthStage, ImprintLevelsBefore = imprints, Zone = bot.NextZone() };
                    ulong runSeed = seed * 1000003UL + (ulong)(k * 7919 + j * 104729);
                    RunResult r;
                    RunBot rb;
                    RewardSummary sum = bot.PlayOne(runSeed, out r, out rb);
                    row.Victory = r.Victory;
                    row.End = r.EndReason.ToString();
                    row.Survival = r.SurvivalSeconds;
                    row.Level = r.Level;
                    row.Kills = r.Kills;
                    row.Souls = r.Souls.Count;
                    row.Fusions = r.Fusions.Count;
                    row.Embers = sum.Embers;
                    row.BasicL3 = rb.BasicL3;
                    row.BasicL5 = rb.BasicL5;
                    row.VesselTalents = rb.VesselTalents;
                    rep.Runs.Add(row);
                    for (int i = 0; i < rb.Minutes.Count; i++) rep.MinuteRows.Add(new KeyValuePair<RunRow, MinuteRow>(row, rb.Minutes[i]));
                }
            }
            return rep;
        }

        static string F(float v, string fmt = "0.##") { return v.ToString(fmt, CultureInfo.InvariantCulture); }

        public string RunsCsv()
        {
            var sb = new StringBuilder();
            sb.Append("job,run,rebirth_stage,imprint_levels,zone,victory,end,survival_s,level,kills,levelups_per_min,basic_l3_s,basic_l5_s,souls,fusions,vessel_talents,embers\n");
            foreach (var r in Runs)
            {
                float lpm = r.Survival > 0f ? (r.Level - 1) / (r.Survival / 60f) : 0f;
                sb.Append(r.Job).Append(',').Append(r.Run).Append(',').Append(r.RebirthStageBefore).Append(',').Append(r.ImprintLevelsBefore).Append(',').Append(r.Zone).Append(',')
                  .Append(r.Victory ? 1 : 0).Append(',').Append(r.End).Append(',').Append(F(r.Survival, "0.0")).Append(',').Append(r.Level).Append(',').Append(r.Kills).Append(',')
                  .Append(F(lpm)).Append(',').Append(F(r.BasicL3, "0.0")).Append(',').Append(F(r.BasicL5, "0.0")).Append(',').Append(r.Souls).Append(',').Append(r.Fusions).Append(',')
                  .Append(r.VesselTalents).Append(',').Append(r.Embers).Append('\n');
            }
            return sb.ToString();
        }

        public string MinutesCsv()
        {
            var sb = new StringBuilder();
            sb.Append("job,run,minute,enemies_alive,kills,damage_taken,damage_dealt,level\n");
            foreach (var kv in MinuteRows)
            {
                MinuteRow m = kv.Value;
                sb.Append(kv.Key.Job).Append(',').Append(kv.Key.Run).Append(',').Append(m.Minute).Append(',').Append(m.EnemiesAlive).Append(',').Append(m.Kills).Append(',')
                  .Append(F(m.DamageTaken, "0.0")).Append(',').Append(F(m.DamageDealt, "0")).Append(',').Append(m.Level).Append('\n');
            }
            return sb.ToString();
        }

        /// <summary>요약 표(마크다운 줄): 직업별 판 묶음마다 생존·레벨·처치·혼불·윤회·각인, 첫 승리, 12분 생존 판 평균 레벨, 분당 적 수.</summary>
        public List<string> Summary(int[] buckets)
        {
            var lines = new List<string>();
            lines.Add("| 직업 | 판 | 윤회 단계(시작) | 각인 단계 합(시작) | 12분 생존 | 평균 생존 | 평균 레벨 | 평균 처치 | 영혼 | 합성 | 그릇 재능 | 판당 혼불 |");
            lines.Add("|---|---|---|---|---|---|---|---|---|---|---|---|");
            var jobs = new List<string>();
            foreach (var r in Runs) if (!jobs.Contains(r.Job)) jobs.Add(r.Job);
            foreach (var job in jobs)
            {
                int from = 1;
                foreach (int to in buckets)
                {
                    int n = 0, wins = 0; float surv = 0, lvl = 0, kills = 0, emb = 0, souls = 0, fus = 0, tal = 0, stage = 0, imp = 0;
                    foreach (var r in Runs)
                    {
                        if (r.Job != job || r.Run < from || r.Run > to) continue;
                        n++; if (r.Victory) wins++;
                        surv += r.Survival; lvl += r.Level; kills += r.Kills; emb += r.Embers; souls += r.Souls; fus += r.Fusions; tal += r.VesselTalents;
                        stage += r.RebirthStageBefore; imp += r.ImprintLevelsBefore;
                    }
                    if (n > 0)
                        lines.Add("| " + JobName(job) + " | " + from + "~" + to + " | " + F(stage / n, "0.0") + " | " + F(imp / n, "0.0") + " | " + wins + "/" + n + " | " + Clock(surv / n) +
                                  " | " + F(lvl / n, "0.0") + " | " + F(kills / n, "0") + " | " + F(souls / n, "0.0") + " | " + F(fus / n, "0.0") + " | " + F(tal / n, "0.0") + " | " + F(emb / n, "0") + " |");
                    from = to + 1;
                }
            }
            lines.Add("");
            foreach (var job in jobs)
            {
                int first = -1, n = 0, alive = 0; float sumEmb = 0, aliveLvl = 0;
                foreach (var r in Runs)
                {
                    if (r.Job != job) continue;
                    n++; sumEmb += r.Embers;
                    if (r.Victory) { alive++; aliveLvl += r.Level; if (first < 0) first = r.Run; }
                }
                lines.Add("- " + JobName(job) + ": 첫 승리(12:00 생존) " + (first > 0 ? first + "번째 판" : "없음") + " · 판당 평균 혼불 " + F(sumEmb / n, "0") +
                          " · 12분 생존 판 평균 레벨 " + (alive > 0 ? F(aliveLvl / alive, "0.0") : "-") + " (" + alive + "판)");
            }
            // 분당 적 수 곡선(그 분까지 산 판의 평균)
            var sb = new StringBuilder("- 분당 동시 적 수(평균): ");
            for (int m = 1; m <= 12; m++)
            {
                int n = 0; float sum = 0;
                foreach (var kv in MinuteRows) if (kv.Value.Minute == m) { n++; sum += kv.Value.EnemiesAlive; }
                sb.Append(m).Append("분 ").Append(n > 0 ? F(sum / n, "0") : "-").Append(m < 12 ? " · " : "");
            }
            lines.Add(sb.ToString());
            return lines;
        }

        static string JobName(string id) { return Jobs.Get(id).Name; }

        static string Clock(float seconds)
        {
            int t = (int)(seconds + 0.5f);
            return (t / 60) + ":" + (t % 60).ToString("00", CultureInfo.InvariantCulture);
        }
    }
}
