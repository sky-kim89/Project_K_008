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
    /// M5: 카탈로그에 재능·패시브·영혼·각인 아이콘(AssetTable 별명), 효과음·배경음, 몬스터 시트 프레임, 캐릭터 프리팹, 제단 그림을 더 넣음.
    /// 원작 싱글턴(AudioManager·SpriteManager·PopupManager)은 장면에 두지 않음 — 소리·아이콘은 카탈로그로 직접(Bridge 주석 참고).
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

            // 아이콘: 스킬·필살기·직업 18·재능·패시브·영혼·각인·UI 키 → AssetTable.IconFile (기본은 키 ':'→'_' + ".png", 원작 SoulIconSet과 같은 이름 규칙)
            var keys = new System.Collections.Generic.List<string>();
            var sprites = new System.Collections.Generic.List<Sprite>();
            foreach (var d in Vessel.Core.Content.SkillCatalog.All) AddIcon(d.IconKey, keys, sprites);
            foreach (var j in Vessel.Core.Content.Names.AllJobs) AddIcon("job:" + j, keys, sprites);
            foreach (var t in Vessel.Core.Growth.Talents.All) AddIcon(t.IconKey, keys, sprites);
            foreach (var p in Vessel.Core.Content.Passives.All) AddIcon(p.IconKey, keys, sprites);
            foreach (var so in Vessel.Core.Content.Souls.All) AddIcon(so.IconKey, keys, sprites);
            foreach (var im in Vessel.Core.Content.ImprintTable.All) AddIcon(im.IconKey, keys, sprites);
            foreach (var u in AssetTable.UiIcons) AddIcon(u, keys, sprites);
            foreach (var k in Vessel.Core.Growth.CardDiff.AllIconKeys()) AddIcon(k, keys, sprites); // M7b: 카드·영혼 "지금 → 다음" 줄의 원작 스탯 아이콘
            catalog.IconKeys = keys.ToArray();
            catalog.Icons = sprites.ToArray();

            // M5: 소리 (원작 5.Audio/SFX·BGM, 이름 = AssetTable 소리 이름)
            var sfxNames = new System.Collections.Generic.List<string>();
            var sfxClips = new System.Collections.Generic.List<AudioClip>();
            var cues = new System.Collections.Generic.List<string>(AssetTable.AllSfxCues());
            foreach (var d in Vessel.Core.Content.SkillCatalog.All) if (!string.IsNullOrEmpty(d.SfxKey) && !cues.Contains(d.SfxKey)) cues.Add(d.SfxKey);
            foreach (var cue in cues)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(AssetTable.SfxFolder + AssetTable.SfxFile(cue) + ".wav");
                if (clip == null) { Debug.LogWarning("[Vessel] 효과음 없음: " + cue + " → " + AssetTable.SfxFile(cue)); continue; }
                sfxNames.Add(cue);
                sfxClips.Add(clip);
            }
            catalog.SfxNames = sfxNames.ToArray();
            catalog.SfxClips = sfxClips.ToArray();
            var bgmNames = new System.Collections.Generic.List<string>();
            var bgmClips = new System.Collections.Generic.List<AudioClip>();
            foreach (var b in AssetTable.BgmNames)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(AssetTable.BgmFolder + b + ".mp3");
                if (clip == null) { Debug.LogWarning("[Vessel] 배경음 없음: " + b); continue; }
                bgmNames.Add(b);
                bgmClips.Add(clip);
            }
            catalog.BgmNames = bgmNames.ToArray();
            catalog.BgmClips = bgmClips.ToArray();

            // M5: 몬스터 시트 → 달리기 프레임(Run_0…, 없으면 Idle_0…) — 시트를 잘라 둔 Sprite 하위 에셋을 이름순으로
            var frames = new System.Collections.Generic.List<Sprite>();
            int types = Vessel.Core.Content.Enemies.Count;
            catalog.MonsterRunStart = new int[types];
            catalog.MonsterRunCount = new int[types];
            for (int t = 0; t < types; t++)
            {
                catalog.MonsterRunStart[t] = frames.Count;
                string path = AssetTable.MonsterSheet(t);
                var subs = path != null ? AssetDatabase.LoadAllAssetsAtPath(path) : new Object[0];
                var run = new System.Collections.Generic.List<Sprite>();
                var idle = new System.Collections.Generic.List<Sprite>();
                foreach (var o in subs)
                {
                    var sp = o as Sprite;
                    if (sp == null) continue;
                    if (AssetTable.IsRunFrame(sp.name)) run.Add(sp);       // Run_n(몬스터) · walk_a_n/walk_b_n(보스, M6)
                    else if (AssetTable.IsIdleFrame(sp.name)) idle.Add(sp);
                }
                var use = run.Count > 0 ? run : idle;
                use.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
                frames.AddRange(use);
                catalog.MonsterRunCount[t] = use.Count;
                if (use.Count == 0) Debug.LogWarning("[Vessel] 몬스터 프레임 없음(색 원으로 그림): " + path);
            }
            catalog.MonsterFrames = frames.ToArray();

            // M5: 캐릭터 프리팹 · 성소 제단
            catalog.CharacterPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetTable.CharacterPrefab);
            if (catalog.CharacterPrefab == null) catalog.CharacterPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetTable.CharacterPrefabFallback);
            if (catalog.CharacterPrefab == null) Debug.LogWarning("[Vessel] 캐릭터 프리팹 없음(색 원으로 그림): " + AssetTable.CharacterPrefab);
            catalog.ArrowSprite = AssetDatabase.LoadAssetAtPath<Sprite>(AssetTable.ArrowSprite);       // M7a: 원작 화살·마법탄
            catalog.MagicBoltSprite = AssetDatabase.LoadAssetAtPath<Sprite>(AssetTable.MagicBoltSprite);
            if (catalog.ArrowSprite == null || catalog.MagicBoltSprite == null) Debug.LogWarning("[Vessel] 원작 화살·마법탄 그림 없음(도형으로 그림): " + AssetTable.ArrowSprite);
            catalog.AltarSprite = AssetDatabase.LoadAssetAtPath<Sprite>(VesselAssets.AltarPath);
            if (catalog.AltarSprite == null) Debug.LogWarning("[Vessel] 제단 그림 없음: " + VesselAssets.AltarPath);
            Debug.Log("[Vessel] 카탈로그: 아이콘 " + catalog.Icons.Length + " · 효과음 " + catalog.SfxClips.Length + " · 배경음 " + catalog.BgmClips.Length + " · 몬스터 프레임 " + catalog.MonsterFrames.Length + " · 캐릭터 " + (catalog.CharacterPrefab != null ? "있음" : "없음") + " · 화살 그림 " + (catalog.ArrowSprite != null ? "있음" : "없음"));

            catalog.UiFont = AssetDatabase.LoadAssetAtPath<Font>(VesselAssets.FontPath);
            if (catalog.UiFont == null) Debug.LogWarning("[Vessel] 한글 글꼴 없음: " + VesselAssets.FontPath + " (기본 글꼴로 그림)");
            // M7b: 원작 UI 글꼴(TMP 기본 = LiberationSans SDF, 한글은 폴백표의 TDS_RPG_2 SDF)
            catalog.UiFontAsset = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>(AssetTable.UiFontAsset);
            bool hangul = false;
            if (catalog.UiFontAsset != null && catalog.UiFontAsset.fallbackFontAssetTable != null)
                foreach (var fb in catalog.UiFontAsset.fallbackFontAssetTable) if (fb != null && AssetDatabase.GetAssetPath(fb) == AssetTable.UiFontHangul) hangul = true;
            if (catalog.UiFontAsset == null) Debug.LogWarning("[Vessel] 원작 UI 글꼴 없음: " + AssetTable.UiFontAsset + " (TMP 기본 글꼴로 그림)");
            else if (!hangul) Debug.LogWarning("[Vessel] 원작 UI 글꼴의 폴백에 한글(TDS_RPG_2 SDF)이 없음 — 한글이 □로 나오면 알려 줘");
            Debug.Log("[Vessel] UI 글꼴: " + (catalog.UiFontAsset != null ? catalog.UiFontAsset.name : "없음") + (hangul ? " + 한글 TDS_RPG_2" : ""));

            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            return catalog;
        }

        static void AddIcon(string key, System.Collections.Generic.List<string> keys, System.Collections.Generic.List<Sprite> sprites)
        {
            if (string.IsNullOrEmpty(key) || keys.Contains(key)) return;
            string path = AssetTable.IconFile(key);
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
