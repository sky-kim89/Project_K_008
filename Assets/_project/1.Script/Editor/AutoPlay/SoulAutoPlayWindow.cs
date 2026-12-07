using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace SoulAutoPlay
{
    // 자동 플레이 테스트 창: runs the bot in the working copy (.validate, another Unity in batch mode — this editor stays
    // free), shows the game under way, and reads the reports back (one game, or a whole batch side by side).
    public sealed class SoulAutoPlayWindow : EditorWindow
    {
        [MenuItem("Tools/Project K/자동 플레이 테스트/테스트 창 열기", priority = 0)]
        static void Open() => GetWindow<SoulAutoPlayWindow>("자동 플레이").minSize = new Vector2(760, 520);

        static readonly string[] ProfileNames = { "균형", "러시", "성장", "신중" };
        static readonly string[] ProfileArgs = { "balanced", "rush", "grow", "careful" };
        static readonly string[] Tabs = { "실행", "결과 (한 판)", "비교 (여러 판)" };

        static string ProjectRoot => Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        static string CopyRoot => Path.Combine(ProjectRoot, ".validate");
        static string ReportRoot => Path.Combine(ProjectRoot, "AutoPlayReports");

        int tab;
        bool[] profiles = { true, false, false, false };
        string seeds = "1-3";
        int days = 20;
        float goldRate = 1, wallMinutes = 120;

        // the run under way
        string phase = "";
        DateTime runStarted;
        [NonSerialized] List<string> logLines = new List<string>();
        double nextPoll;

        // the reports
        string[] batches = new string[0];
        int batchIndex, gameIndex;
        string[] games = new string[0];
        Vector2 scroll;
        [NonSerialized] Dictionary<string, (string[] header, List<string[]> rows)> csvCache = new Dictionary<string, (string[], List<string[]>)>();

        void OnEnable()
        {
            running ??= new List<Process>();
            logReads ??= new Dictionary<int, long>();
            logLines ??= new List<string>();
            csvCache ??= new Dictionary<string, (string[] header, List<string[]> rows)>();
            seeds = EditorPrefs.GetString("SoulAutoPlay.Seeds", seeds);
            days = EditorPrefs.GetInt("SoulAutoPlay.Days", days);
            goldRate = EditorPrefs.GetFloat("SoulAutoPlay.GoldRate", goldRate);
            wallMinutes = EditorPrefs.GetFloat("SoulAutoPlay.Wall", wallMinutes);
            for (int i = 0; i < profiles.Length; i++) profiles[i] = EditorPrefs.GetBool("SoulAutoPlay.Profile" + i, i == 0);
            workers = EditorPrefs.GetInt("SoulAutoPlay.Workers", Mathf.Max(1, SystemInfo.processorCount / 2 - 1));
            backend = EditorPrefs.GetInt("SoulAutoPlay.Backend", backend);
            RefreshBatches();
            EditorApplication.update += Poll;
        }

        void OnDisable()
        {
            EditorApplication.update -= Poll;
            EditorPrefs.SetString("SoulAutoPlay.Seeds", seeds);
            EditorPrefs.SetInt("SoulAutoPlay.Days", days);
            EditorPrefs.SetFloat("SoulAutoPlay.GoldRate", goldRate);
            EditorPrefs.SetFloat("SoulAutoPlay.Wall", wallMinutes);
            for (int i = 0; i < profiles.Length; i++) EditorPrefs.SetBool("SoulAutoPlay.Profile" + i, profiles[i]);
            EditorPrefs.SetInt("SoulAutoPlay.Workers", workers);
            EditorPrefs.SetInt("SoulAutoPlay.Backend", backend);
        }

        void OnGUI()
        {
            tab = GUILayout.Toolbar(tab, Tabs, GUILayout.Height(26));
            EditorGUILayout.Space(4);
            scroll = EditorGUILayout.BeginScrollView(scroll);
            if (tab == 0) RunTab();
            else if (tab == 1) GameTab();
            else BatchTab();
            EditorGUILayout.EndScrollView();
        }

        // ── 실행 ─────────────────────────────────────────────────
        // The Windows auto-play build (SoulAutoPlayBuild, made in the working copy so this editor stays free) runs as
        // several processes side by side, each with its share of the games, into one batch folder; Merge adds them up.

        string BuildFolder => Path.Combine(ProjectRoot, "AutoPlayBuild", backend == 0 && SoulAutoPlayBuild.Il2CppInstalled ? "IL2CPP" : "Mono");
        string BuildExe => Path.Combine(BuildFolder, "SoulAutoPlay.exe");
        static readonly string[] BackendNames = { "IL2CPP", "Mono" };
        int backend, workers = 1;
        [NonSerialized] List<Process> running = new List<Process>(); // (not kept over a script reload: the window forgets the processes)
        [NonSerialized] Process builder;
        string batchFolder;
        [NonSerialized] Dictionary<int, long> logReads = new Dictionary<int, long>();
        bool merged;

        bool Busy => builder != null && !builder.HasExited || running.Any(p => !p.HasExited) || phase == "사본 동기화 중" || phase == "빌드 준비 중";

        void RunTab()
        {
            bool hasCopy = Directory.Exists(Path.Combine(CopyRoot, "Assets")) && Directory.Exists(Path.Combine(CopyRoot, "Library"));
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                GUILayout.Label("빌드 (Windows)", EditorStyles.boldLabel);
                if (!hasCopy)
                {
                    EditorGUILayout.HelpBox("빌드는 작업용 사본(.validate)에서 합니다 (이 에디터는 계속 쓸 수 있습니다). 사본이 없어 처음 한 번 복사합니다 (약 9GB, 몇 분).", MessageType.Warning);
                    using (new EditorGUI.DisabledScope(Busy)) if (GUILayout.Button("사본 만들기", GUILayout.Width(120))) MakeCopy();
                }
                using (new EditorGUI.DisabledScope(Busy)) backend = EditorGUILayout.Popup("스크립팅 백엔드", backend, BackendNames);
                if (backend == 0 && !SoulAutoPlayBuild.Il2CppInstalled)
                    EditorGUILayout.HelpBox("Windows IL2CPP 모듈이 없어 Mono로 빌드됩니다. Unity Hub → 6000.0.71f1 → 모듈 추가 → 'Windows Build Support (IL2CPP)', 그리고 Visual Studio의 'C++를 사용한 데스크톱 개발'을 설치하면 IL2CPP로 빌드됩니다.", MessageType.Info);
                string built = File.Exists(BuildExe) ? File.GetLastWriteTime(BuildExe).ToString("MM-dd HH:mm") : null;
                string info = File.Exists(Path.Combine(BuildFolder, "build.txt")) ? File.ReadAllLines(Path.Combine(BuildFolder, "build.txt")).ElementAtOrDefault(1) : "";
                bool stale = Stale();
                GUILayout.Label(built == null ? "빌드 없음 — 실행하면 먼저 빌드합니다" : $"빌드 {built} ({info}){(stale ? " · 그 뒤 코드/데이터가 바뀜 → 실행하면 다시 빌드" : " · 최신")}", EditorStyles.wordWrappedMiniLabel);
                using (new EditorGUILayout.HorizontalScope())
                {
                    using (new EditorGUI.DisabledScope(Busy || !hasCopy))
                    {
                        if (GUILayout.Button("지금 빌드만", GUILayout.Width(120))) StartBuild(null);
                        if (GUILayout.Button("빌드 후 독립 실행", GUILayout.Width(145))) StartBuild(OpenStandalone);
                    }
                    using (new EditorGUI.DisabledScope(Busy || built == null))
                        if (GUILayout.Button("독립 실행 창 열기", GUILayout.Width(145))) OpenStandalone();
                }
            }

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            using (new EditorGUI.DisabledScope(Busy))
            {
                GUILayout.Label("설정", EditorStyles.boldLabel);
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label("프로필", GUILayout.Width(146));
                    for (int i = 0; i < ProfileNames.Length; i++) profiles[i] = GUILayout.Toggle(profiles[i], ProfileNames[i], GUILayout.Width(70));
                }
                seeds = EditorGUILayout.TextField(new GUIContent("시드", "1-5 또는 1,2,7 처럼"), seeds);
                days = EditorGUILayout.IntSlider(new GUIContent("최대 일수", "8웨이브를 막으면 그 전에 끝납니다"), days, 1, 60);
                goldRate = EditorGUILayout.FloatField(new GUIContent("골드 배율", "SoulCampaign.GoldRate (테스트 중에만)"), goldRate);
                wallMinutes = EditorGUILayout.FloatField(new GUIContent("한 판 계산 상한(분)", "이 시간이 넘으면 그 판을 끊습니다"), wallMinutes);
                workers = EditorGUILayout.IntSlider(new GUIContent("동시 실행 수", $"CPU {SystemInfo.processorCount}스레드 — 에디터 작업을 하려면 몇 개 남겨 두세요"), workers, 1, Mathf.Max(1, SystemInfo.processorCount - 1));
                var jobs = Jobs();
                GUILayout.Label($"총 {jobs.Count}판 · {Mathf.Min(workers, Mathf.Max(1, jobs.Count))}개 동시", EditorStyles.miniLabel);
                using (new EditorGUI.DisabledScope(!hasCopy && !File.Exists(BuildExe) || jobs.Count == 0))
                    if (GUILayout.Button("실행", GUILayout.Height(28))) StartRun(jobs);
            }

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label("진행 상황", EditorStyles.boldLabel);
                    GUILayout.FlexibleSpace();
                    using (new EditorGUI.DisabledScope(batchFolder == null)) if (GUILayout.Button("지금까지 합치기", GUILayout.Width(110))) { AutoPlayBatch.Merge(batchFolder); RefreshBatches(); }
                    using (new EditorGUI.DisabledScope(!Busy)) if (GUILayout.Button("중지", GUILayout.Width(70))) StopRun();
                }
                GUILayout.Label(string.IsNullOrEmpty(phase) ? "대기 중" : Busy ? $"{phase} · 경과 {(DateTime.Now - runStarted):hh\\:mm\\:ss}" : phase, EditorStyles.miniLabel);
                DrawWorkers();
                if (logLines.Count > 0)
                {
                    GUILayout.Label("최근 기록", EditorStyles.miniBoldLabel);
                    foreach (var line in logLines.Skip(Math.Max(0, logLines.Count - 16))) GUILayout.Label(line, EditorStyles.miniLabel);
                }
            }
        }

        List<(string profile, int seed)> Jobs()
        {
            var list = new List<(string, int)>();
            foreach (int seed in ParseSeeds(seeds))
                for (int i = 0; i < ProfileArgs.Length; i++) if (profiles[i]) list.Add((ProfileArgs[i], seed));
            return list;
        }

        // A build older than any script or data it was made of.
        bool Stale()
        {
            if (!File.Exists(BuildExe)) return true;
            var built = File.GetLastWriteTimeUtc(BuildExe);
            foreach (var root in new[] { Path.Combine(Application.dataPath, "_project", "1.Script"), Path.Combine(Application.dataPath, "_project", "Data", "SoulMercenaries") })
                if (Directory.Exists(root) && Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories).Any(f => !f.EndsWith(".meta") && File.GetLastWriteTimeUtc(f) > built)) return true;
            return false;
        }

        void DrawWorkers()
        {
            if (batchFolder == null || !Directory.Exists(batchFolder)) return;
            for (int k = 1; k <= running.Count; k++)
            {
                string file = Path.Combine(batchFolder, $"status_{k}.txt");
                string line = File.Exists(file) ? SafeRead(file) : "";
                var cells = line.Split('\t');
                bool alive = k - 1 < running.Count && !running[k - 1].HasExited;
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label($"#{k}", EditorStyles.miniBoldLabel, GUILayout.Width(28));
                    if (cells[0] == "끝") { GUILayout.Label($"완료 ({cells.ElementAtOrDefault(1)}판)", EditorStyles.miniLabel); continue; }
                    if (cells.Length < 13) { GUILayout.Label(alive ? "시작 중…" : "종료", EditorStyles.miniLabel); continue; }
                    var waveParts = cells[4].Split('/');
                    float.TryParse(waveParts[0], out float waves);
                    float waveCount = waveParts.Length > 1 && float.TryParse(waveParts[1], out float n) ? n : 8;
                    var bar = GUILayoutUtility.GetRect(140, 16, GUILayout.Width(160));
                    EditorGUI.ProgressBar(bar, waves / waveCount, $"웨이브 {waves}/{waveCount} · {cells[5]}층");
                    GUILayout.Label($"{cells[0]} {cells[1]} · {cells[3]}일차 · 용병 {cells[6]} Lv {cells[7]} · 금화 {cells[8]} · 출정 {cells[9]} · 플레이 {cells[10]}분 · {cells[12]}ms/파티분{(alive ? "" : " · (프로세스 종료)")}", EditorStyles.miniLabel);
                }
            }
        }

        static int[] ParseSeeds(string text)
        {
            var list = new List<int>();
            foreach (var part in (text ?? "").Split(new[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var range = part.Split('-');
                if (range.Length == 2 && int.TryParse(range[0], out int a) && int.TryParse(range[1], out int b)) for (int i = Math.Min(a, b); i <= Math.Max(a, b) && list.Count < 500; i++) list.Add(i);
                else if (int.TryParse(part, out int one)) list.Add(one);
            }
            return list.Distinct().ToArray();
        }

        static string Quote(string path) => "\"" + path + "\"";

        // The working copy brought up to date (scripts, data), then a batch Unity on it makes the build; then `then`.
        void StartBuild(Action then)
        {
            AssetDatabase.SaveAssets(); // what is open in this editor goes to disk first (the copy reads the files)
            runStarted = DateTime.Now;
            phase = "빌드 준비 중";
            string log = Path.Combine(CopyRoot, "autoplay_build.log");
            string editor = EditorApplication.applicationPath;
            string args = string.Join(" ", "-batchmode", "-nographics", "-projectPath", Quote(CopyRoot), "-buildTarget", "Win64",
                "-executeMethod", "SoulAutoPlay.SoulAutoPlayBuild.Build", "-autoplayBackend", backend == 0 ? "il2cpp" : "mono", "-autoplayBuildOut", Quote(BuildFolder), "-logFile", Quote(log));
            logLines.Clear();
            Task.Run(() =>
            {
                try
                {
                    if (CopyBusy()) { phase = "다른 작업이 사본을 쓰는 중 — 끝나면 다시 눌러 주세요"; return; }
                    phase = "사본 동기화 중";
                    Mirror(Path.Combine(ProjectRoot, "Assets", "_project", "1.Script"), Path.Combine(CopyRoot, "Assets", "_project", "1.Script"), "/XD Capture");
                    Mirror(Path.Combine(ProjectRoot, "Assets", "_project", "Data", "SoulMercenaries"), Path.Combine(CopyRoot, "Assets", "_project", "Data", "SoulMercenaries"), "");
                    Mirror(Path.Combine(ProjectRoot, "Assets", "Resources"), Path.Combine(CopyRoot, "Assets", "Resources"), "");
                    if (File.Exists(log)) File.Delete(log);
                    phase = "빌드 중 (사본 Unity — 처음엔 몇 분)";
                    builder = Process.Start(new ProcessStartInfo(editor, args) { UseShellExecute = false, CreateNoWindow = true });
                    builder.WaitForExit();
                    string text = File.Exists(log) ? SafeRead(log) : "";
                    bool ok = text.Contains("AUTOPLAY BUILD Succeeded");
                    var lines = text.Split('\n');
                    var reason = lines.FirstOrDefault(l => l.Contains("error CS") || l.StartsWith("BuildFailedException:") || l.StartsWith("Exception:"))
                        ?? lines.LastOrDefault(l => l.StartsWith("AUTOPLAY BUILD Failed"));
                    phase = ok ? "빌드 완료" : "빌드 실패 — " + (reason?.Trim() ?? "autoplay_build.log를 보세요");
                    if (ok) pendingThen = then;
                }
                catch (Exception e) { phase = "빌드 실패: " + e.Message; }
            });
        }
        [NonSerialized] Action pendingThen; // (run on the main thread once the build is done)

        void OpenStandalone()
        {
            string script = Path.Combine(ProjectRoot, "Tools", "AutoPlay", "WindowsAutoPlay.ps1");
            try
            {
                if (!File.Exists(script) || !File.Exists(BuildExe))
                    throw new FileNotFoundException("독립 실행 스크립트 또는 선택한 Windows 테스트 빌드가 없습니다.");
                using var launcher = Process.Start(new ProcessStartInfo("powershell.exe",
                    "-NoProfile -ExecutionPolicy RemoteSigned -STA -WindowStyle Hidden -File " + Quote(script) + " -PlayerPath " + Quote(BuildExe))
                    { WorkingDirectory = ProjectRoot, UseShellExecute = false, CreateNoWindow = true });
                phase = "독립 실행 창을 열었습니다";
            }
            catch (Exception e) { phase = "독립 실행 창 열기 실패: " + e.Message; }
        }

        void StartRun(List<(string profile, int seed)> jobs)
        {
            if (Stale()) { StartBuild(() => LaunchWorkers(jobs)); return; }
            LaunchWorkers(jobs);
        }

        void LaunchWorkers(List<(string profile, int seed)> jobs)
        {
            runStarted = DateTime.Now;
            batchFolder = Path.Combine(ReportRoot, DateTime.Now.ToString("yyyyMMdd_HHmmss"));
            Directory.CreateDirectory(batchFolder);
            File.WriteAllLines(Path.Combine(batchFolder, "batch.txt"), new[] { $"profiles={string.Join(",", jobs.Select(j => j.profile).Distinct())}", $"seeds={seeds}", $"days={days}", $"goldRate={goldRate}", $"workers={workers}", $"jobs={jobs.Count}", $"backend={File.ReadAllLines(Path.Combine(BuildFolder, "build.txt")).LastOrDefault()}" });
            running.Clear(); logReads.Clear(); logLines.Clear(); merged = false;
            int count = Mathf.Min(workers, jobs.Count);
            for (int k = 0; k < count; k++)
            {
                var share = jobs.Where((_, i) => i % count == k).Select(j => $"{j.profile}:{j.seed}");
                string args = string.Join(" ", "-batchmode", "-nographics", "-autoplayJobs", string.Join(",", share), "-autoplayDays", days.ToString(),
                    "-autoplayWall", wallMinutes.ToString(System.Globalization.CultureInfo.InvariantCulture), "-autoplayGoldRate", goldRate.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    "-autoplayOut", Quote(batchFolder), "-autoplayWorker", (k + 1).ToString(), "-logFile", Quote(Path.Combine(batchFolder, $"worker_{k + 1}.log")));
                try { running.Add(Process.Start(new ProcessStartInfo(BuildExe, args) { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = BuildFolder })); }
                catch (Exception e) { phase = "실행 실패: " + e.Message; return; }
            }
            phase = $"{count}개 동시 실행 중";
        }

        // Another Unity already on the copy (a capture build, another study): two on one project crash. A Unity holding
        // a project keeps its Temp/UnityLockfile open.
        static bool CopyBusy()
        {
            string lockFile = Path.Combine(CopyRoot, "Temp", "UnityLockfile");
            return File.Exists(lockFile) && IsLocked(lockFile);
        }

        static bool IsLocked(string file)
        {
            try { using (File.Open(file, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) return false; }
            catch (IOException) { return true; }
            catch { return false; }
        }

        static void Mirror(string from, string to, string extra)
        {
            if (!Directory.Exists(from)) return;
            var info = new ProcessStartInfo("robocopy", $"{Quote(from)} {Quote(to)} /E /NFL /NDL /NJH /NJS /NP {extra}") { UseShellExecute = false, CreateNoWindow = true };
            using (var process = Process.Start(info)) process.WaitForExit();
        }

        void MakeCopy()
        {
            if (!EditorUtility.DisplayDialog("작업용 사본 만들기", "Assets·Packages·ProjectSettings·Library를 .validate로 복사합니다 (약 9GB). 진행할까요?", "복사", "취소")) return;
            phase = "사본 동기화 중";
            runStarted = DateTime.Now;
            Task.Run(() =>
            {
                foreach (var folder in new[] { "Assets", "Packages", "ProjectSettings", "Library" })
                    Mirror(Path.Combine(ProjectRoot, folder), Path.Combine(CopyRoot, folder), folder == "Library" ? "/XD ScriptAssemblies Bee" : "");
                phase = "사본 준비 완료";
            });
        }

        void StopRun()
        {
            foreach (var process in running.Concat(new[] { builder }).Where(p => p != null))
                try { if (!process.HasExited) process.Kill(); } catch (Exception e) { Debug.LogWarning("자동 플레이 중지 실패: " + e.Message); }
            pendingThen = null;
            phase = "중지됨";
        }

        // Every half second: the workers' logs (AUTOPLAY lines), the build finishing, the batch finishing (merged once).
        void Poll()
        {
            if (EditorApplication.timeSinceStartup < nextPoll) return;
            nextPoll = EditorApplication.timeSinceStartup + .5;
            if (pendingThen != null) { var then = pendingThen; pendingThen = null; then(); }
            if (batchFolder != null)
                for (int k = 1; k <= running.Count; k++) TailLog(k, Path.Combine(batchFolder, $"worker_{k}.log"));
            if (running.Count > 0 && running.All(p => p.HasExited) && !merged && batchFolder != null)
            {
                merged = true;
                AutoPlayBatch.Merge(batchFolder);
                phase = $"끝남 — {running.Count}개 프로세스, 결과를 합쳤습니다 ('결과'·'비교' 탭)";
                RefreshBatches();
            }
            Repaint();
        }

        void TailLog(int k, string file)
        {
            if (!File.Exists(file)) return;
            try
            {
                using (var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    logReads.TryGetValue(k, out long read);
                    if (stream.Length < read) read = 0;
                    stream.Seek(read, SeekOrigin.Begin);
                    using (var reader = new StreamReader(stream, Encoding.UTF8))
                    {
                        string text = reader.ReadToEnd();
                        logReads[k] = stream.Length;
                        foreach (var raw in text.Split('\n'))
                        {
                            string l = raw.TrimEnd('\r');
                            if (l.StartsWith("AUTOPLAY ") && !l.Contains(" day ")) logLines.Add($"#{k} " + l.Substring(9));
                            else if (l.StartsWith("Exception") || l.Contains("NullReferenceException")) logLines.Add($"#{k} 오류: " + l);
                        }
                    }
                }
            }
            catch (IOException) { }
        }

        // ── 결과 ─────────────────────────────────────────────────

        void RefreshBatches()
        {
            batches = Directory.Exists(ReportRoot)
                ? Directory.GetDirectories(ReportRoot).Where(d => Directory.GetDirectories(d).Any(g => File.Exists(Path.Combine(g, "summary.txt")) || File.Exists(Path.Combine(g, "days.csv")))).OrderByDescending(Directory.GetCreationTime).ToArray()
                : new string[0];
            batchIndex = Mathf.Clamp(batchIndex, 0, Mathf.Max(0, batches.Length - 1));
            RefreshGames();
            csvCache.Clear();
        }

        void RefreshGames()
        {
            games = batches.Length > 0 ? Directory.GetDirectories(batches[batchIndex]).Where(g => File.Exists(Path.Combine(g, "days.csv"))).OrderBy(g => g).ToArray() : new string[0];
            gameIndex = Mathf.Clamp(gameIndex, 0, Mathf.Max(0, games.Length - 1));
        }

        bool PickBatch()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                if (batches.Length == 0) { GUILayout.Label("리포트가 없습니다. '실행' 탭에서 돌려 주세요."); if (GUILayout.Button("새로고침", GUILayout.Width(80))) RefreshBatches(); return false; }
                int picked = EditorGUILayout.Popup("실행 묶음", batchIndex, batches.Select(BatchLabel).ToArray());
                if (picked != batchIndex) { batchIndex = picked; RefreshGames(); }
                if (GUILayout.Button("새로고침", GUILayout.Width(80))) { RefreshBatches(); csvCache.Clear(); }
                if (GUILayout.Button("폴더", GUILayout.Width(50))) EditorUtility.RevealInFinder(batches[batchIndex]);
            }
            return true;
        }

        static string BatchLabel(string folder)
        {
            string name = Path.GetFileName(folder);
            string info = File.Exists(Path.Combine(folder, "batch.txt")) ? string.Join(" ", File.ReadAllLines(Path.Combine(folder, "batch.txt")).Select(l => l.Split('=').Last())) : $"{Directory.GetDirectories(folder).Length}판";
            return $"{name}  ({info})";
        }

        void GameTab()
        {
            if (!PickBatch()) return;
            if (games.Length == 0) { GUILayout.Label("이 묶음에 판이 없습니다."); return; }
            gameIndex = EditorGUILayout.Popup("판", gameIndex, games.Select(Path.GetFileName).ToArray());
            string game = games[gameIndex];

            string summary = File.Exists(Path.Combine(game, "summary.txt")) ? SafeRead(Path.Combine(game, "summary.txt")) : "";
            var head = summary.Split('\n').Take(4).ToArray();
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                foreach (var line in head) GUILayout.Label(line.Trim(), EditorStyles.wordWrappedLabel);

            var daysCsv = Csv(Path.Combine(game, "days.csv"));
            if (daysCsv.rows.Count > 0)
            {
                Section("성장 곡선 (일차별)");
                Chart(daysCsv, "day", new[] { ("lv_avg", "평균 Lv", Color.cyan), ("lv_max", "최고 Lv", new Color(.3f, .7f, 1f)), ("floors_cleared", "돌파 층", Color.yellow), ("waves_cleared", "웨이브", new Color(1f, .5f, .3f)) });
                Section("경제 (일차별 보유 금화)");
                Chart(daysCsv, "day", new[] { ("gold", "금화", new Color(1f, .85f, .2f)) });
            }
            Section("마일스톤");
            Grid(Csv(Path.Combine(game, "milestones.csv")), 40);
            Section("웨이브 시도");
            Grid(Csv(Path.Combine(game, "waves.csv")), 40);
            Section("이상치 (직업·스킬)");
            Grid(Csv(Path.Combine(game, "outliers.csv")), 40);
            Section("직업별 기여");
            Grid(Csv(Path.Combine(game, "jobs.csv")), 30);
            Section("보스 훈련소 · 토너먼트");
            Grid(Csv(Path.Combine(game, "boss_portal.csv")), 20);
            Grid(Csv(Path.Combine(game, "tournaments.csv")), 20);
            Section("경제 장부 (재화 · 항목별)");
            Grid(Csv(Path.Combine(game, "economy.csv")), 60);
            Section("기능 사용 (시도/성공/막힌 이유)");
            Grid(Csv(Path.Combine(game, "coverage.csv")), 80);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("이 판 폴더 열기")) EditorUtility.RevealInFinder(Path.Combine(game, "summary.txt"));
                if (GUILayout.Button("요약 텍스트 열기")) EditorUtility.OpenWithDefaultApp(Path.Combine(game, "summary.txt"));
            }
        }

        void BatchTab()
        {
            if (!PickBatch()) return;
            string batch = batches[batchIndex];
            string briefing = Path.Combine(batch, "briefing.md");
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("브리핑 갱신"))
                {
                    AutoPlayBatch.Merge(batch);
                    csvCache.Clear();
                }
                using (new EditorGUI.DisabledScope(!File.Exists(briefing)))
                {
                    if (GUILayout.Button("브리핑 복사")) EditorGUIUtility.systemCopyBuffer = File.ReadAllText(briefing);
                    if (GUILayout.Button("브리핑 파일 보기")) EditorUtility.RevealInFinder(briefing);
                }
            }
            var runs = Csv(Path.Combine(batch, "runs.csv"));
            Section("판별 결과");
            Grid(runs, 200);
            if (runs.rows.Count > 0)
            {
                int Col(string name) => Array.IndexOf(runs.header, name);
                var byProfile = runs.rows.GroupBy(r => r[Col("profile")]);
                Section("프로필 평균");
                foreach (var group in byProfile)
                {
                    double Avg(string name) => group.Average(r => double.TryParse(r[Col(name)], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : 0);
                    int won = group.Count(r => r[Col("ending")].Contains("8웨이브"));
                    GUILayout.Label($"{group.Key}: {group.Count()}판 · 8웨이브 격퇴 {won}판 · 평균 일수 {Avg("days"):0.0} · 플레이 {Avg("play_min"):0}분 · 웨이브 {Avg("waves"):0.0} · 돌파 {Avg("floors"):0.0}층 · 전멸 {Avg("wipes"):0.0} · 평균 Lv {Avg("lv_avg"):0.0}", EditorStyles.wordWrappedLabel);
                }
            }
            Section("재화 흐름 (전체 합산)");
            Grid(Csv(Path.Combine(batch, "economy_all.csv")), 60);
            var milestones = Csv(Path.Combine(batch, "milestones_all.csv"));
            if (milestones.rows.Count > 0)
            {
                Section("마일스톤 도달 (플레이 환산 분 · 판별)");
                MilestoneMatrix(milestones);
            }
            Section("이상치 (전체 판 합산)");
            Grid(Csv(Path.Combine(batch, "outliers_all.csv")), 60);
            Section("직업별 기여 (전체 판 합산)");
            Grid(Csv(Path.Combine(batch, "jobs_all.csv")), 40);
            Section("스킬 (전체 판 합산, 상위)");
            Grid(Csv(Path.Combine(batch, "skills_all.csv")), 60);
            Section("기능 커버리지 (한 번도 성공 못한 기능은 빨간색)");
            Grid(Csv(Path.Combine(batch, "coverage_all.csv")), 100, row => row.Length > 2 && row[2] == "0");
        }

        void MilestoneMatrix((string[] header, List<string[]> rows) data)
        {
            int profile = Array.IndexOf(data.header, "profile"), seed = Array.IndexOf(data.header, "seed"), evt = Array.IndexOf(data.header, "event"), minutes = Array.IndexOf(data.header, "play_min");
            var runs = data.rows.Select(r => r[profile] + " s" + r[seed]).Distinct().ToList();
            var events = data.rows.Select(r => r[evt]).Distinct().ToList();
            var header = new[] { "마일스톤" }.Concat(runs).Concat(new[] { "평균" }).ToArray();
            var rows = new List<string[]>();
            foreach (var e in events)
            {
                var cells = new List<string> { e };
                var values = new List<double>();
                foreach (var run in runs)
                {
                    var hit = data.rows.FirstOrDefault(r => r[evt] == e && r[profile] + " s" + r[seed] == run);
                    cells.Add(hit != null ? hit[minutes] : "-");
                    if (hit != null && double.TryParse(hit[minutes], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v)) values.Add(v);
                }
                cells.Add(values.Count > 0 ? values.Average().ToString("0") : "-");
                rows.Add(cells.ToArray());
            }
            Grid((header, rows), 60);
        }

        // ── drawing ──────────────────────────────────────────────

        static void Section(string title)
        {
            EditorGUILayout.Space(6);
            GUILayout.Label(title, EditorStyles.boldLabel);
        }

        static void Grid((string[] header, List<string[]> rows) data, int maxRows, Func<string[], bool> warn = null)
        {
            if (data.header == null || data.header.Length == 0) { GUILayout.Label("(없음)", EditorStyles.miniLabel); return; }
            int columns = data.header.Length;
            var widths = new float[columns];
            for (int c = 0; c < columns; c++)
            {
                float w = EditorStyles.miniLabel.CalcSize(new GUIContent(data.header[c])).x;
                foreach (var row in data.rows.Take(maxRows)) if (c < row.Length) w = Mathf.Max(w, EditorStyles.miniLabel.CalcSize(new GUIContent(row[c])).x);
                widths[c] = Mathf.Min(w + 8, 320);
            }
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                using (new EditorGUILayout.HorizontalScope())
                    for (int c = 0; c < columns; c++) GUILayout.Label(data.header[c], EditorStyles.miniBoldLabel, GUILayout.Width(widths[c]));
                var red = new GUIStyle(EditorStyles.miniLabel) { normal = { textColor = new Color(1f, .45f, .4f) } };
                foreach (var row in data.rows.Take(maxRows))
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        var style = warn != null && warn(row) ? red : EditorStyles.miniLabel;
                        for (int c = 0; c < columns; c++) GUILayout.Label(c < row.Length ? row[c] : "", style, GUILayout.Width(widths[c]));
                    }
                if (data.rows.Count > maxRows) GUILayout.Label($"… {data.rows.Count - maxRows}줄 더 (CSV에서 보세요)", EditorStyles.miniLabel);
                if (data.rows.Count == 0) GUILayout.Label("(아직 없음)", EditorStyles.miniLabel);
            }
        }

        static void Chart((string[] header, List<string[]> rows) data, string xName, (string column, string label, Color color)[] series)
        {
            int x = Array.IndexOf(data.header, xName);
            var rect = GUILayoutUtility.GetRect(200, 170, GUILayout.ExpandWidth(true));
            EditorGUI.DrawRect(rect, new Color(0, 0, 0, .25f));
            var plot = new Rect(rect.x + 44, rect.y + 8, rect.width - 56, rect.height - 34);
            var points = new List<(float x, float[] y)>();
            foreach (var row in data.rows)
            {
                if (x < 0 || !float.TryParse(row[x], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float vx)) continue;
                points.Add((vx, series.Select(s => { int col = Array.IndexOf(data.header, s.column); return col >= 0 && col < row.Length && float.TryParse(row[col], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float v) ? v : float.NaN; }).ToArray()));
            }
            if (points.Count == 0) return;
            float minX = points.Min(p => p.x), maxX = Mathf.Max(minX + 1, points.Max(p => p.x));
            float maxY = Mathf.Max(1, points.SelectMany(p => p.y).Where(v => !float.IsNaN(v)).DefaultIfEmpty(1).Max());
            Handles.color = new Color(1, 1, 1, .15f);
            for (int i = 0; i <= 4; i++)
            {
                float yy = plot.yMax - plot.height * i / 4f;
                Handles.DrawLine(new Vector3(plot.x, yy), new Vector3(plot.xMax, yy));
                GUI.Label(new Rect(rect.x + 2, yy - 8, 40, 16), (maxY * i / 4f).ToString(maxY >= 100 ? "0" : "0.#"), EditorStyles.miniLabel);
            }
            GUI.Label(new Rect(plot.x, plot.yMax + 2, 80, 16), $"{minX:0}일", EditorStyles.miniLabel);
            GUI.Label(new Rect(plot.xMax - 40, plot.yMax + 2, 60, 16), $"{maxX:0}일", EditorStyles.miniLabel);
            float legend = plot.x + 70;
            for (int s = 0; s < series.Length; s++)
            {
                var line = points.Where(p => !float.IsNaN(p.y[s])).Select(p => new Vector3(plot.x + (p.x - minX) / (maxX - minX) * plot.width, plot.yMax - p.y[s] / maxY * plot.height)).ToArray();
                Handles.color = series[s].color;
                if (line.Length > 1) Handles.DrawAAPolyLine(2.5f, line);
                EditorGUI.DrawRect(new Rect(legend, plot.yMax + 7, 10, 4), series[s].color);
                GUI.Label(new Rect(legend + 13, plot.yMax + 1, 90, 16), series[s].label, EditorStyles.miniLabel);
                legend += 95;
            }
        }

        // ── CSV ──────────────────────────────────────────────────

        (string[] header, List<string[]> rows) Csv(string path)
        {
            if (!File.Exists(path)) return (new string[0], new List<string[]>());
            var stamp = File.GetLastWriteTimeUtc(path).Ticks;
            string key = path + "|" + stamp;
            if (csvCache.TryGetValue(key, out var cached)) return cached;
            var lines = SafeRead(path).Split('\n').Select(l => l.TrimEnd('\r')).Where(l => l.Length > 0).ToList();
            var result = lines.Count == 0 ? (new string[0], new List<string[]>()) : (Split(lines[0]), lines.Skip(1).Select(Split).ToList());
            csvCache[key] = result;
            return result;
        }

        static string SafeRead(string path)
        {
            try
            {
                using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (var reader = new StreamReader(stream, Encoding.UTF8, true)) return reader.ReadToEnd();
            }
            catch (IOException) { return ""; }
        }

        static string[] Split(string line)
        {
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
            return cells.ToArray();
        }
    }
}
