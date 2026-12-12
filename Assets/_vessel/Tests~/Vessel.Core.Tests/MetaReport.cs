using System;
using System.Diagnostics;
using System.IO;
using Vessel.Core.Bot;
using Vessel.Core.Content;

namespace Vessel.Core.Tests
{
    /// <summary>
    /// `-- --meta [판 수] [시드] [정책]`: 직업 3 × 새 저장에서 N판 "판 → 보상 → 각인 구매 → 다음 판" (계획 M4 완료 기준).
    /// Tests~/out/runs.csv, minutes.csv + 콘솔 요약 표. 직업 잠금은 무시(밸런스 표용 — 첫 판부터 그 직업).
    /// </summary>
    public static class MetaReport
    {
        public static int Run(int runs, ulong seed, string policyName)
        {
            if (policyName == "All") return RunAll(runs, seed);
            CardPolicy policy;
            if (!Enum.TryParse(policyName, out policy)) policy = CardPolicy.FocusBasic;
            var jobs = new string[Jobs.All.Length];
            for (int i = 0; i < jobs.Length; i++) jobs[i] = Jobs.All[i].Id;
            var sw = Stopwatch.StartNew();
            BalanceReport rep = BalanceReport.Run(jobs, runs, seed, policy, true);
            sw.Stop();
            string outDir = Path.Combine(Paths.VesselRoot, "Tests~", "out");
            Directory.CreateDirectory(outDir);
            File.WriteAllText(Path.Combine(outDir, "runs.csv"), rep.RunsCsv());
            File.WriteAllText(Path.Combine(outDir, "minutes.csv"), rep.MinutesCsv());
            Console.WriteLine("메타 봇: 직업 3 × " + runs + "판, 시드 " + seed + ", 정책 " + policy + ", 승리 = 보스 처치, " + (sw.ElapsedMilliseconds / 1000.0).ToString("0.0") + "초");
            int[] buckets = runs >= 50 ? new[] { 1, 5, 10, 20, 35, runs } : new[] { 1, Math.Max(1, runs / 2), runs };
            foreach (var line in rep.Summary(buckets)) Console.WriteLine(line);
            Console.WriteLine();
            Console.WriteLine(BalanceReport.TargetHeader);
            Console.WriteLine(BalanceReport.TargetRule);
            foreach (var line in rep.TargetRows(policy.ToString())) Console.WriteLine(line);
            Console.WriteLine("CSV: " + outDir);
            return 0;
        }

        /// <summary>`--meta N 시드 All`: 정책 3종 × 직업 3의 M6 목표표 한 장(CSV는 정책별 runs_정책.csv).</summary>
        static int RunAll(int runs, ulong seed)
        {
            var jobs = new string[Jobs.All.Length];
            for (int i = 0; i < jobs.Length; i++) jobs[i] = Jobs.All[i].Id;
            string outDir = Path.Combine(Paths.VesselRoot, "Tests~", "out");
            Directory.CreateDirectory(outDir);
            var rows = new System.Collections.Generic.List<string>();
            var fresh = new System.Collections.Generic.List<string>();
            var sw = Stopwatch.StartNew();
            foreach (CardPolicy policy in new[] { CardPolicy.FocusBasic, CardPolicy.Spread, CardPolicy.Random })
            {
                BalanceReport rep = BalanceReport.Run(jobs, runs, seed, policy, true);
                File.WriteAllText(Path.Combine(outDir, "runs_" + policy + ".csv"), rep.RunsCsv());
                File.WriteAllText(Path.Combine(outDir, "minutes_" + policy + ".csv"), rep.MinutesCsv());
                rows.AddRange(rep.TargetRows(policy.ToString()));
                foreach (var j in jobs) fresh.Add(BalanceReport.FreshRow(j, policy, 20, seed));
            }
            Console.WriteLine("메타 봇: 정책 3 × 직업 3 × " + runs + "판, 시드 " + seed + ", " + (sw.ElapsedMilliseconds / 1000.0).ToString("0.0") + "초");
            Console.WriteLine(BalanceReport.TargetHeader);
            Console.WriteLine(BalanceReport.TargetRule);
            foreach (var line in rows) Console.WriteLine(line);
            Console.WriteLine();
            Console.WriteLine(BalanceReport.FreshHeader);
            Console.WriteLine(BalanceReport.FreshRule);
            foreach (var line in fresh) Console.WriteLine(line);
            Console.WriteLine("CSV: " + outDir);
            return 0;
        }
    }
}
