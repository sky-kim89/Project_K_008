using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;

namespace Vessel.Core.Tests
{
    /// <summary>코어 소스를 글자로 읽어 금지 API·using을 막는다 (계획 3장).</summary>
    public static class GuardTests
    {
        static readonly string[] ForbiddenEverywhere =
        {
            "UnityEngine", "UnityEditor", "System.Random", "new Random(", "DateTime.", "Guid.NewGuid",
            "Mathf.", "Vector2", "Vector3", "Debug.Log", "Time.deltaTime", "Environment.TickCount", "Stopwatch",
        };

        static readonly string[] ForbiddenInTickFolders = { "System.Linq", ".Select(", ".Where(", ".OrderBy(" };

        static readonly HashSet<string> AllowedUsings = new HashSet<string>
        {
            "System", "System.Collections.Generic", "System.Text", "System.Globalization",
        };

        static IEnumerable<string> CoreFiles()
        {
            string core = Path.Combine(Paths.VesselRoot, "Core");
            return Directory.GetFiles(core, "*.cs", SearchOption.AllDirectories);
        }

        static string Rel(string file) { return Path.GetRelativePath(Paths.VesselRoot, file).Replace('\\', '/'); }

        [Test]
        public static void Guard_NoForbiddenApis()
        {
            int files = 0;
            var problems = new List<string>();
            foreach (var file in CoreFiles())
            {
                files++;
                string text = File.ReadAllText(file);
                string rel = Rel(file);
                foreach (var bad in ForbiddenEverywhere)
                    if (text.Contains(bad)) problems.Add(rel + ": '" + bad + "'");
                bool tickFolder = rel.StartsWith("Core/Sim/") || rel.StartsWith("Core/Skills/");
                if (tickFolder)
                    foreach (var bad in ForbiddenInTickFolders)
                        if (text.Contains(bad)) problems.Add(rel + ": '" + bad + "' (틱 경로 폴더)");
            }
            Check.True(files > 0, "코어 파일이 있음");
            Check.True(problems.Count == 0, "금지 API: " + string.Join("; ", problems));
        }

        [Test]
        public static void Guard_UsingWhitelist()
        {
            var usingLine = new Regex(@"^\s*using\s+(?:static\s+)?([A-Za-z0-9_.]+)\s*;", RegexOptions.Multiline);
            var problems = new List<string>();
            foreach (var file in CoreFiles())
            {
                foreach (Match m in usingLine.Matches(File.ReadAllText(file)))
                {
                    string ns = m.Groups[1].Value;
                    if (AllowedUsings.Contains(ns) || ns == "Vessel.Core" || ns.StartsWith("Vessel.Core.")) continue;
                    problems.Add(Rel(file) + ": using " + ns);
                }
            }
            Check.True(problems.Count == 0, "허용 안 된 using: " + string.Join("; ", problems));
        }

        [Test]
        public static void Guard_AsmdefHasNoEngineReferences()
        {
            string text = File.ReadAllText(Path.Combine(Paths.VesselRoot, "Core", "Vessel.Core.asmdef"));
            Check.True(Regex.IsMatch(text, "\"noEngineReferences\"\\s*:\\s*true"), "noEngineReferences: true");
            Check.True(Regex.IsMatch(text, "\"autoReferenced\"\\s*:\\s*true"), "autoReferenced: true");
            Check.True(Regex.IsMatch(text, "\"references\"\\s*:\\s*\\[\\s*\\]"), "references 비어 있음");
        }
    }
}
