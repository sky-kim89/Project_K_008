using System;
using System.Diagnostics;
using Vessel.Core.Bot;
using Vessel.Core.Content;
using Vessel.Core.Sim;

namespace Vessel.Core.Tests
{
    /// <summary>
    /// `-- --bot [분] [시드 수]`: 직업 3 × 시드 N 자동 판 요약 표 (M2 완료 기준).
    /// 기본 스킬 Lv.3·Lv.5 도달 시각, 도달 레벨, 생존, 처치, 틱 시간. `--bot 12`는 12:00에서 끊음(보스전 없이 잡몹 구간만) — 보스까지는 `--meta`.
    /// </summary>
    public static class BotReport
    {
        public static int Run(int minutes, int seeds)
        {
            Console.WriteLine("봇 " + minutes + "분 × 직업 3 × 시드 " + seeds + " (정책 FocusBasic, 필살기 자동)");
            Console.WriteLine("| 직업 | 생존 | 평균 도달 시간 | 평균 레벨 | 평균 처치 | 기본 Lv.3 평균 | 기본 Lv.5 평균(도달 판) | 액티브 수 | 영혼 담음 | 합성 | 그릇 재능 | 정예 처치 | 틱 평균/최악 ms |");
            Console.WriteLine("|---|---|---|---|---|---|---|---|---|---|---|---|---|");
            foreach (var job in Jobs.All)
            {
                int alive = 0, l5Runs = 0, l3Runs = 0;
                double sumTime = 0, sumLevel = 0, sumKills = 0, sumL3 = 0, sumL5 = 0, sumActive = 0, tickSum = 0, tickMax = 0;
                double sumSouls = 0, sumFusions = 0, sumVessel = 0, sumElites = 0;
                long ticks = 0;
                for (int k = 1; k <= seeds; k++)
                {
                    ulong seed = (ulong)(k * 7919);
                    var sim = new RunSim(new RunConfig { Seed = seed, JobId = job.Id, AutoUltimate = true, DurationSeconds = minutes * 60f });
                    var bot = new SimpleBot(seed);
                    var s = sim.State;
                    float l3 = -1, l5 = -1;
                    var sw = new Stopwatch();
                    while (s.Phase != RunPhase.Ended)
                    {
                        if (bot.Resolve(sim)) { }
                        else
                        {
                            var input = bot.Decide(s);
                            sw.Restart();
                            sim.Step(input);
                            sw.Stop();
                            double ms = sw.Elapsed.TotalMilliseconds;
                            tickSum += ms; ticks++;
                            if (ms > tickMax) tickMax = ms;
                        }
                        var basic = s.Slots[0];
                        if (l3 < 0 && basic.Level >= 3) l3 = s.TimeSeconds;
                        if (l5 < 0 && basic.Level >= 5) l5 = s.TimeSeconds;
                    }
                    if (s.EndReason == RunEndReason.TimeUp) alive++;
                    sumTime += s.TimeSeconds;
                    sumLevel += s.Level;
                    sumKills += s.Kills;
                    sumActive += s.ActiveCount;
                    sumSouls += s.SoulsTaken.Count;
                    sumFusions += s.FusionsDone.Count;
                    sumVessel += Vessel.Core.Growth.Talents.VesselCount(s);
                    sumElites += s.EliteKills;
                    if (l3 >= 0) { sumL3 += l3; l3Runs++; }
                    if (l5 >= 0) { sumL5 += l5; l5Runs++; }
                }
                Console.WriteLine("| " + job.Name + " | " + alive + "/" + seeds + " | " + Clock(sumTime / seeds) + " | " + (sumLevel / seeds).ToString("0.0") + " | " + (sumKills / seeds).ToString("0") +
                    " | " + (l3Runs > 0 ? Clock(sumL3 / l3Runs) + " (" + l3Runs + "판)" : "-") + " | " + (l5Runs > 0 ? Clock(sumL5 / l5Runs) + " (" + l5Runs + "판)" : "-") +
                    " | " + (sumActive / seeds).ToString("0.0") + " | " + (sumSouls / seeds).ToString("0.0") + " | " + (sumFusions / seeds).ToString("0.0") +
                    " | " + (sumVessel / seeds).ToString("0.0") + " | " + (sumElites / seeds).ToString("0.0") + " | " + (tickSum / Math.Max(1, ticks)).ToString("0.000") + " / " + tickMax.ToString("0.00") + " |");
            }
            return 0;
        }

        static string Clock(double seconds)
        {
            int t = (int)Math.Round(seconds);
            return (t / 60) + ":" + (t % 60).ToString("00");
        }
    }
}
