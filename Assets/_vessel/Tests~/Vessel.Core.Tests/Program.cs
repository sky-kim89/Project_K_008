using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;

namespace Vessel.Core.Tests
{
    /// <summary>테스트 표시. 인자 없는 public static void 메서드에 붙인다.</summary>
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class TestAttribute : Attribute { }

    public sealed class CheckFailed : Exception
    {
        public CheckFailed(string message) : base(message) { }
    }

    public static class Check
    {
        public static void True(bool condition, string what = "조건")
        {
            if (!condition) throw new CheckFailed(what + ": 거짓");
        }

        public static void False(bool condition, string what = "조건")
        {
            if (condition) throw new CheckFailed(what + ": 참");
        }

        public static void Equal<T>(T expected, T actual, string what = "값")
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
                throw new CheckFailed(what + ": 기대 " + expected + ", 실제 " + actual);
        }

        public static void NotEqual<T>(T a, T b, string what = "값")
        {
            if (EqualityComparer<T>.Default.Equals(a, b))
                throw new CheckFailed(what + ": 달라야 하는데 둘 다 " + a);
        }

        public static void Near(double expected, double actual, double tolerance, string what = "값")
        {
            if (double.IsNaN(actual) || Math.Abs(expected - actual) > tolerance)
                throw new CheckFailed(what + ": 기대 " + expected + " ± " + tolerance + ", 실제 " + actual);
        }

        public static void Throws<TException>(Action action, string what = "동작") where TException : Exception
        {
            try { action(); }
            catch (TException) { return; }
            catch (Exception e) { throw new CheckFailed(what + ": " + typeof(TException).Name + " 기대, 실제 " + e.GetType().Name + " " + e.Message); }
            throw new CheckFailed(what + ": " + typeof(TException).Name + " 기대, 예외 없음");
        }
    }

    public static class Log
    {
        /// <summary>테스트 중 남길 숫자(성능 등). 결과 출력에 같이 나옴.</summary>
        public static void Info(string line) { Console.WriteLine("    · " + line); }
    }

    public static class Paths
    {
        /// <summary>Assets/_vessel 폴더(Core/Vessel.Core.asmdef가 있는 곳).</summary>
        public static string VesselRoot
        {
            get
            {
                var dir = new DirectoryInfo(AppContext.BaseDirectory);
                while (dir != null)
                {
                    if (File.Exists(Path.Combine(dir.FullName, "Core", "Vessel.Core.asmdef"))) return dir.FullName;
                    dir = dir.Parent;
                }
                throw new InvalidOperationException("Assets/_vessel 폴더를 못 찾음: " + AppContext.BaseDirectory);
            }
        }
    }

    public static class Program
    {
        public static int Main(string[] args)
        {
            string filter = null;
            bool bot = false, meta = false, hits = false;
            int botMinutes = 3, botSeeds = 10, metaRuns = 50, metaSeed = 1;
            string metaPolicy = "FocusBasic";
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "--filter" && i + 1 < args.Length) filter = args[++i];
                else if (args[i] == "--hits") hits = true;
                else if (args[i] == "--bot")
                {
                    bot = true;
                    if (i + 1 < args.Length && int.TryParse(args[i + 1], out int m)) { botMinutes = m; i++; }
                    if (i + 1 < args.Length && int.TryParse(args[i + 1], out int n)) { botSeeds = n; i++; }
                }
                else if (args[i] == "--meta")
                {
                    meta = true;
                    if (i + 1 < args.Length && int.TryParse(args[i + 1], out int r)) { metaRuns = r; i++; }
                    if (i + 1 < args.Length && int.TryParse(args[i + 1], out int sd)) { metaSeed = sd; i++; }
                    if (i + 1 < args.Length && !args[i + 1].StartsWith("--")) { metaPolicy = args[i + 1]; i++; }
                }
            }

            if (hits) return HitsReport.Run(); // 밸런스 표 (가): 분별 적 종류별 기본 스킬 Lv.1 / Lv.5 몇 방

            if (meta) return MetaReport.Run(metaRuns, (ulong)metaSeed, metaPolicy); // M4: 판 → 보상 → 각인 → 다음 판

            if (bot) return BotReport.Run(botMinutes, botSeeds); // M2 요약 표. 혼불·각인 고리는 M4

            var tests = new List<MethodInfo>();
            foreach (var type in typeof(Program).Assembly.GetTypes())
                foreach (var m in type.GetMethods(BindingFlags.Public | BindingFlags.Static))
                    if (m.GetCustomAttribute<TestAttribute>() != null && m.GetParameters().Length == 0)
                    {
                        string name = type.Name + "." + m.Name;
                        if (filter == null || name.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0) tests.Add(m);
                    }
            tests.Sort((a, b) => string.CompareOrdinal(a.DeclaringType.Name + "." + a.Name, b.DeclaringType.Name + "." + b.Name));

            int passed = 0;
            var failures = new List<string>();
            var total = Stopwatch.StartNew();
            foreach (var m in tests)
            {
                string name = m.DeclaringType.Name + "." + m.Name;
                var sw = Stopwatch.StartNew();
                try
                {
                    m.Invoke(null, null);
                    passed++;
                    Console.WriteLine("  ok   " + name + "  (" + sw.ElapsedMilliseconds + "ms)");
                }
                catch (TargetInvocationException e)
                {
                    var inner = e.InnerException ?? e;
                    string msg = inner is CheckFailed ? inner.Message : inner.GetType().Name + ": " + inner.Message + "\n" + inner.StackTrace;
                    failures.Add(name + " — " + msg);
                    Console.WriteLine("  FAIL " + name + " — " + msg);
                }
            }

            Console.WriteLine();
            Console.WriteLine("결과: " + passed + "/" + tests.Count + " 통과 (" + total.ElapsedMilliseconds + "ms)");
            foreach (var f in failures) Console.WriteLine("  실패: " + f);
            return failures.Count == 0 && tests.Count > 0 ? 0 : 1;
        }
    }
}
