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
            Console.WriteLine("메타 봇: 직업 3 × " + runs + "판, 시드 " + seed + ", 정책 " + policy + ", 보스 없음(승리 = 12:00 생존), " + (sw.ElapsedMilliseconds / 1000.0).ToString("0.0") + "초");
            int[] buckets = runs >= 50 ? new[] { 1, 5, 10, 20, 35, runs } : new[] { 1, Math.Max(1, runs / 2), runs };
            foreach (var line in rep.Summary(buckets)) Console.WriteLine(line);
            Console.WriteLine("CSV: " + outDir);
            return 0;
        }
    }
}
