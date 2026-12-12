namespace Vessel.EditorTools
{
    using UnityEditor;
    using UnityEditor.SceneManagement;
    using UnityEngine;
    using Vessel.Bridge;
    using Vessel.View;

    /// <summary>
    /// 메뉴 Tools/Vessel/장면 만들기: 카탈로그(VesselAssets)를 만들거나 갱신하고
    /// Assets/_vessel/Scenes/Vessel.unity 를 새로 만든다(카메라 + VesselGame 하나). Build Settings는 건드리지 않음.
    /// 원작 SoulBossPracticeSceneCreator(1.Script/Editor)의 방식(NewScene → 오브젝트 → SaveScene)을 따름.
    /// </summary>
    public static class VesselSetupMenu
    {
        public const string ScenePath = "Assets/_vessel/Scenes/Vessel.unity";

        [MenuItem("Tools/Vessel/장면 만들기")]
        public static void CreateScene()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            VesselAssets catalog = RefreshCatalog();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camGo.tag = "MainCamera";
            var cam = camGo.GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 8.5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.035f, 0.04f, 0.07f);
            camGo.transform.position = new Vector3(32f, 32f, -10f);

            var game = new GameObject("VesselGame").AddComponent<VesselGame>();
            game.Catalog = catalog;
            game.GameCamera = cam;

            EnsureFolder("Assets/_vessel", "Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Vessel] 장면 만듦: " + ScenePath + " · 바닥 타일 " + catalog.FloorTiles.Length + "장");
        }

        [MenuItem("Tools/Vessel/카탈로그 갱신")]
        public static void RefreshCatalogMenu()
        {
            RefreshCatalog();
        }

        public static VesselAssets RefreshCatalog()
        {
            EnsureFolder("Assets/_vessel", "Data");
            var catalog = AssetDatabase.LoadAssetAtPath<VesselAssets>(VesselAssets.AssetPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<VesselAssets>();
                AssetDatabase.CreateAsset(catalog, VesselAssets.AssetPath);
            }

            var tiles = new System.Collections.Generic.List<Texture2D>();
            foreach (var path in VesselAssets.FloorTilePaths)
            {
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (tex != null) tiles.Add(tex);
                else Debug.LogWarning("[Vessel] 바닥 타일 없음: " + path);
            }
            catalog.FloorTiles = tiles.ToArray();

            // 아이콘: 스킬·필살기·직업 IconKey → IconFolder + 키(':'→'_') + ".png" (원작 SoulIconSet과 같은 이름 규칙)
            var keys = new System.Collections.Generic.List<string>();
            var sprites = new System.Collections.Generic.List<Sprite>();
            foreach (var d in Vessel.Core.Content.SkillCatalog.All) AddIcon(d.IconKey, keys, sprites);
            foreach (var j in Vessel.Core.Content.Jobs.All) AddIcon(j.IconKey, keys, sprites);
            catalog.IconKeys = keys.ToArray();
            catalog.Icons = sprites.ToArray();

            catalog.UiFont = AssetDatabase.LoadAssetAtPath<Font>(VesselAssets.FontPath);
            if (catalog.UiFont == null) Debug.LogWarning("[Vessel] 한글 글꼴 없음: " + VesselAssets.FontPath + " (기본 글꼴로 그림)");

            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            return catalog;
        }

        static void AddIcon(string key, System.Collections.Generic.List<string> keys, System.Collections.Generic.List<Sprite> sprites)
        {
            if (string.IsNullOrEmpty(key) || keys.Contains(key)) return;
            string path = VesselAssets.IconFolder + key.Replace(':', '_') + ".png";
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null) { Debug.LogWarning("[Vessel] 아이콘 없음: " + path); return; }
            keys.Add(key);
            sprites.Add(sprite);
        }

        static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
        }
    }
}
