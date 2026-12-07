#if UNITY_EDITOR || SOUL_AUTOPLAY // test tool only: the editor and the auto-play build, never the game
using System;
using System.Linq;
using SoulMercenaries;
using UnityEngine;

namespace SoulAutoPlay
{
    // The auto-play build's only scene holds this: it reads its games from the command line, plays them one after
    // another and quits. Several of these processes run side by side, each with its own games, into one batch folder.
    //   SoulAutoPlay.exe -batchmode -nographics -autoplayJobs balanced:1,rush:2 -autoplayDays 20 -autoplayWall 120
    //     -autoplayGoldRate 1 -autoplayOut <batch folder> -autoplayWorker 3 -logFile <log>
    public sealed class SoulAutoPlayPlayer : MonoBehaviour
    {
        public SoulVillageData Village;

        void Start()
        {
#if UNITY_EDITOR
            Debug.Log("AUTOPLAY 플레이어 씬은 빌드에서만 돕니다");
#else
            int code = 0;
            try
            {
                var jobs = AutoPlayBatch.ParseJobs(Arg("-autoplayJobs", "balanced:1"));
                int days = int.Parse(Arg("-autoplayDays", "20"));
                float wall = float.Parse(Arg("-autoplayWall", "120"), System.Globalization.CultureInfo.InvariantCulture);
                float goldRate = float.Parse(Arg("-autoplayGoldRate", "1"), System.Globalization.CultureInfo.InvariantCulture);
                string folder = Arg("-autoplayOut", System.IO.Path.Combine(Application.persistentDataPath, "AutoPlayReports"));
                string worker = Arg("-autoplayWorker", "1");
                AutoPlayBatch.Difficulty = AutoPlayBatch.ParseDifficulty(Arg("-autoplayDifficulty", "normal"));
                AutoPlayBatch.Bundles = int.TryParse(Arg("-autoplayBundles", "0"), out int bundles) ? bundles : 0;
                Debug.Log($"AUTOPLAY worker {worker}: {string.Join(", ", jobs.Select(j => j.profile + ":" + j.seed))} · {days}일 · {SoulCampaign.DifficultyName(AutoPlayBatch.Difficulty)} · 직업 묶음 {AutoPlayBatch.JobBundles}");
                AutoPlayBatch.Run(Village, jobs, days, wall, goldRate, folder, $"status_{worker}.txt");
                Debug.Log("AUTOPLAY ALL DONE");
            }
            catch (Exception e) { Debug.LogError("Exception: " + e); code = 1; }
            Application.Quit(code);
#endif
        }

        static string Arg(string name, string fallback)
        {
            var args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, name);
            return at >= 0 && at + 1 < args.Length ? args[at + 1] : fallback;
        }
    }
}
#endif
