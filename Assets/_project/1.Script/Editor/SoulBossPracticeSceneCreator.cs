using System;
using System.IO;
using System.Linq;
using SoulMercenaries;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

// One practice scene for every floor boss. A new boss needs no scene work: once its floor's Monster has a Boss Visual
// and boss-action Telegraphs it appears in the scene's floor row (SoulBossPractice.PracticeFloors).
public static class SoulBossPracticeSceneCreator
{
    public const string ScenePath = "Assets/Scenes/SoulBossPractice.unity";
    const string Data = "Assets/_project/Data/SoulMercenaries/";

    // Opened from 씬 이동 > 보스 패턴 테스트 (Alt+3, SoulSceneMenu).
    [MenuItem(ProjectKMenu.SoulDev + "보스 패턴 테스트 씬 생성·갱신")]
    public static void Build() => Build(8);

    // floor: the boss the scene opens on; the floor row switches between the others in Play.
    public static void Build(int floor)
    {
        var previous = SceneManager.GetActiveScene();
        bool additive = !string.IsNullOrEmpty(previous.path);
        if (!additive && !Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, additive ? NewSceneMode.Additive : NewSceneMode.Single);
        SceneManager.SetActiveScene(scene);
        try
        {
            var dungeon = AssetDatabase.LoadAssetAtPath<SoulDungeonData>(Data + "DungeonRuins.asset");
            var root = new GameObject("Boss Practice");
            var controller = root.AddComponent<SoulGameplayController>();
            var practice = root.AddComponent<SoulBossPractice>();
            practice.Controller = controller; practice.Dungeon = dungeon; practice.Floor = floor;
            practice.Rules = AssetDatabase.LoadAssetAtPath<SoulStatRules>(Data + "StatRules.asset");
            practice.CharacterPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_project/2.Prefabs/Unit/SoulUnit.prefab");
            practice.Candidates = AssetDatabase.FindAssets("t:SoulRecruitData", new[] { Data.TrimEnd('/') })
                .Select(g => AssetDatabase.LoadAssetAtPath<SoulRecruitData>(AssetDatabase.GUIDToAssetPath(g)).Template)
                .Where(t => t != null).Distinct().ToArray();
            if (practice.Candidates.Length < 5 || practice.CharacterPrefab == null)
                throw new InvalidOperationException("Generate the mercenary data first.");
            if (!SoulBossPractice.Practicable(dungeon.Roster(floor).Boss))
                throw new InvalidOperationException("Floor " + floor + "'s boss has no Boss Visual or boss actions yet.");
            var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)); camera.tag = "MainCamera";
            practice.Camera = camera.GetComponent<Camera>(); practice.Camera.orthographic = true;
            practice.Camera.backgroundColor = new Color(.035f, .04f, .07f); practice.Camera.clearFlags = CameraClearFlags.SolidColor;
            camera.transform.position = new Vector3(23.5f, -14, -10);
            var events = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            practice.Ground = First("Assets/_project/3.Textures/BG/BG1.png");
            practice.Arrow = First("Assets/_project/3.Textures/FX/projectile_arrow.png");
            practice.MagicBolt = First("Assets/_project/3.Textures/FX/projectile_magicbolt.png");
            Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("BOSS PRACTICE SCENE CREATED: " + ScenePath + " · floors " + string.Join(", ", SoulBossPractice.PracticeFloors(dungeon))
                + " · random party candidates " + practice.Candidates.Length);
        }
        finally
        {
            if (additive)
            {
                EditorSceneManager.CloseScene(scene, true);
                if (previous.IsValid()) SceneManager.SetActiveScene(previous);
            }
        }
    }

    static Sprite First(string path) => AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();
}
