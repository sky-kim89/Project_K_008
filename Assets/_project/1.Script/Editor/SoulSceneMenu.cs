using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;

// Scene jumps: Alt+1 the splash (where the game really starts), Alt+3 the boss practice, Alt+4 the skill preview.
// Pressed in Play mode, they stop playing first and open the scene once the editor is back.
public static class SoulSceneMenu
{
    const string Splash = "Assets/Scenes/SoulSplash.unity";
    static string pending;

    [MenuItem(ProjectKMenu.Scene + "스플래시 &1", priority = ProjectKMenu.ScenePrio + 11)]
    static void OpenSplash() => Open(Splash);

    [MenuItem(ProjectKMenu.Scene + "보스 패턴 테스트 &3", priority = ProjectKMenu.ScenePrio + 13)]
    static void OpenBossPractice()
    {
        if (!File.Exists(SoulBossPracticeSceneCreator.ScenePath) && !EditorApplication.isPlaying) SoulBossPracticeSceneCreator.Build();
        Open(SoulBossPracticeSceneCreator.ScenePath);
    }

    [MenuItem(ProjectKMenu.Scene + "스킬 미리보기 &4", priority = ProjectKMenu.ScenePrio + 14)]
    static void OpenSkillPreview()
    {
        if (!File.Exists(SoulSkillPreviewSceneCreator.ScenePath) && !EditorApplication.isPlaying) SoulSkillPreviewSceneCreator.Build();
        Open(SoulSkillPreviewSceneCreator.ScenePath);
    }

    static void Open(string path)
    {
        if (EditorApplication.isPlaying)
        {
            pending = path;
            EditorApplication.playModeStateChanged -= OpenAfterPlay;
            EditorApplication.playModeStateChanged += OpenAfterPlay;
            EditorApplication.isPlaying = false;
            return;
        }
        if (File.Exists(path) && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(path);
    }

    static void OpenAfterPlay(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredEditMode) return;
        EditorApplication.playModeStateChanged -= OpenAfterPlay;
        if (pending == SoulBossPracticeSceneCreator.ScenePath) OpenBossPractice();
        else if (pending == SoulSkillPreviewSceneCreator.ScenePath) OpenSkillPreview();
        else Open(pending);
    }
}
