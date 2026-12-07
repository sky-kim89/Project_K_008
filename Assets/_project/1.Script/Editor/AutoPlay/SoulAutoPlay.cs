using System;
using System.IO;
using System.Linq;
using SoulMercenaries;
using UnityEditor;
using UnityEngine;

namespace SoulAutoPlay
{
    // 자동 플레이 in the editor itself (a short check; it holds the editor while it plays) and in a batch Unity
    // (-executeMethod SoulAutoPlay.SoulAutoPlayMenu.Run). The usual way is the window (SoulAutoPlayWindow) and the
    // Windows build it makes (SoulAutoPlayBuild), several processes side by side.
    public static class SoulAutoPlayMenu
    {
        public const string VillagePath = "Assets/_project/Data/SoulMercenaries/Village.asset";

        [MenuItem("Tools/Project K/자동 플레이 테스트/에디터에서 3일만 (빠른 확인)", priority = 20)]
        static void MenuShort() => RunHere(new[] { ("balanced", 1) }, 3, 30, 1f);

        static string DefaultOut() => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "AutoPlayReports"));

        static void RunHere((string, int)[] jobs, int days, float wall, float goldRate)
        {
            var village = AssetDatabase.LoadAssetAtPath<SoulVillageData>(VillagePath);
            string folder = Path.Combine(DefaultOut(), DateTime.Now.ToString("yyyyMMdd_HHmmss"));
            AutoPlayGame.Cancel = (text, share) => EditorUtility.DisplayCancelableProgressBar("자동 플레이", text, share);
            try { AutoPlayBatch.Run(village, jobs, days, wall, goldRate, folder, "status_1.txt"); }
            finally { AutoPlayGame.Cancel = null; EditorUtility.ClearProgressBar(); }
            AutoPlayBatch.Merge(folder);
            EditorUtility.RevealInFinder(Path.Combine(folder, "runs.csv"));
        }

        // Batch Unity: -autoplayJobs balanced:1,rush:2 (or -autoplaySeeds 1,2 -autoplayProfiles balanced,rush) -autoplayDays
        // -autoplayWall -autoplayGoldRate -autoplayOut <root>
        public static void Run()
        {
            int code = 0;
            try
            {
                var jobs = Arg("-autoplayJobs", null) is string list ? AutoPlayBatch.ParseJobs(list)
                    : (from p in Arg("-autoplayProfiles", "balanced").Split(',') from s in Arg("-autoplaySeeds", "1").Split(',') select (p.Trim(), int.Parse(s.Trim()))).ToArray();
                int days = int.Parse(Arg("-autoplayDays", "60"));
                float wall = float.Parse(Arg("-autoplayWall", "240"), System.Globalization.CultureInfo.InvariantCulture);
                float goldRate = float.Parse(Arg("-autoplayGoldRate", "1"), System.Globalization.CultureInfo.InvariantCulture);
                string folder = Path.Combine(Arg("-autoplayOut", DefaultOut()), DateTime.Now.ToString("yyyyMMdd_HHmmss"));
                AutoPlayBatch.Difficulty = AutoPlayBatch.ParseDifficulty(Arg("-autoplayDifficulty", "normal"));
                AutoPlayBatch.Bundles = int.TryParse(Arg("-autoplayBundles", "0"), out int bundles) ? bundles : 0;
                AutoPlayBatch.Run(AssetDatabase.LoadAssetAtPath<SoulVillageData>(VillagePath), jobs, days, wall, goldRate, folder, "status_1.txt");
                AutoPlayBatch.Merge(folder);
                Debug.Log($"AUTOPLAY reports → {folder}");
                Debug.Log("AUTOPLAY ALL DONE");
            }
            catch (Exception e) { Debug.LogError("Exception: " + e); code = 1; }
            EditorApplication.Exit(code);
        }

        static string Arg(string name, string fallback)
        {
            var args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, name);
            return at >= 0 && at + 1 < args.Length ? args[at + 1] : fallback;
        }
    }
}
