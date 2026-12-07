using System;
using System.IO;
using SoulMercenaries;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SoulAutoPlay
{
    // The auto-play build: a Windows player with one scene (SoulAutoPlayPlayer + the village data) and the tool's code
    // switched on (SOUL_AUTOPLAY — the game's own builds never have it). Run in the working copy (.validate) by the
    // window: -executeMethod SoulAutoPlay.SoulAutoPlayBuild.Build -autoplayBackend il2cpp|mono -autoplayBuildOut <folder>
    // Its own company/product name: its PlayerPrefs never meet the game's (it saves nothing anyway).
    public static class SoulAutoPlayBuild
    {
        const string ScenePath = "Assets/_project/AutoPlayBuild/SoulAutoPlay.unity";

        public static bool Il2CppInstalled
        {
            get
            {
                string root = Path.Combine(Path.GetDirectoryName(EditorApplication.applicationPath) ?? "", "Data", "PlaybackEngines", "windowsstandalonesupport", "Variations");
                return Directory.Exists(Path.Combine(root, "win64_player_nondevelopment_il2cpp"));
            }
        }

        public static void Build()
        {
            int code = 1;
            try
            {
                string backend = Arg("-autoplayBackend", "il2cpp");
                string output = Arg("-autoplayBuildOut", Path.GetFullPath(Path.Combine(Application.dataPath, "..", "AutoPlayBuild")));
                bool il2cpp = backend == "il2cpp" && Il2CppInstalled;
                if (backend == "il2cpp" && !il2cpp) Debug.LogWarning("AUTOPLAY BUILD: Windows IL2CPP 모듈이 없어 Mono로 빌드합니다");

                // the one scene: the player and the village it plays
                Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var player = new GameObject("SoulAutoPlay").AddComponent<SoulAutoPlayPlayer>();
                player.Village = AssetDatabase.LoadAssetAtPath<SoulVillageData>(SoulAutoPlayMenu.VillagePath);
                EditorSceneManager.SaveScene(scene, ScenePath);

                PlayerSettings.companyName = "AutoPlayOnly";
                PlayerSettings.productName = "SoulAutoPlay";
                PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, il2cpp ? ScriptingImplementation.IL2CPP : ScriptingImplementation.Mono2x);
                if (il2cpp) PlayerSettings.SetIl2CppCompilerConfiguration(NamedBuildTarget.Standalone, Il2CppCompilerConfiguration.Release);
                PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
                PlayerSettings.runInBackground = true;
                PlayerSettings.usePlayerLog = true;
                PlayerSettings.forceSingleInstance = false; // several side by side (the game itself allows one)

                string exe = Path.Combine(output, "SoulAutoPlay.exe");
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { ScenePath },
                    locationPathName = exe,
                    target = BuildTarget.StandaloneWindows64,
                    options = BuildOptions.None,
                    extraScriptingDefines = new[] { "SOUL_AUTOPLAY" },
                });
                Debug.Log($"AUTOPLAY BUILD {report.summary.result} · {(il2cpp ? "IL2CPP" : "Mono")} · {report.summary.totalTime.TotalMinutes:0.0}분 → {exe}");
                if (report.summary.result == BuildResult.Succeeded)
                {
                    File.WriteAllText(Path.Combine(output, "build.txt"), $"{DateTime.Now:yyyy-MM-dd HH:mm:ss}\n{(il2cpp ? "IL2CPP" : "Mono")}\n");
                    code = 0;
                }
            }
            catch (Exception e) { Debug.LogError("Exception: " + e); }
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
