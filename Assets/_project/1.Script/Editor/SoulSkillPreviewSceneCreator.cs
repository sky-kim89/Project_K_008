using System;
using System.IO;
using System.Linq;
using SoulMercenaries;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

// The skill preview scene (SoulSkillPreview): every mercenary skill, cast by a real mercenary on dummies. Built like
// the boss practice scene; new skills need no scene work: Play in the scene reads the data again (Fill), and
// 씬 이동 > 스킬 미리보기 builds it when it is missing.
public static class SoulSkillPreviewSceneCreator
{
    public const string ScenePath = "Assets/Scenes/SoulSkillPreview.unity";
    const string Data = "Assets/_project/Data/SoulMercenaries/";

    [MenuItem(ProjectKMenu.SoulDev + "스킬 미리보기 씬 생성·갱신")]
    public static void Build()
    {
        var previous = SceneManager.GetActiveScene();
        bool additive = !string.IsNullOrEmpty(previous.path);
        if (!additive && !Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, additive ? NewSceneMode.Additive : NewSceneMode.Single);
        SceneManager.SetActiveScene(scene);
        try
        {
            var root = new GameObject("Skill Preview");
            var controller = root.AddComponent<SoulGameplayController>();
            var preview = root.AddComponent<SoulSkillPreview>();
            preview.Controller = controller;
            Fill(preview);
            var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)); camera.tag = "MainCamera";
            preview.Camera = camera.GetComponent<Camera>(); preview.Camera.orthographic = true;
            preview.Camera.backgroundColor = new Color(.035f, .04f, .07f); preview.Camera.clearFlags = CameraClearFlags.SolidColor;
            camera.transform.position = new Vector3(23.5f, -14, -10);
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("SKILL PREVIEW SCENE CREATED: " + ScenePath + " · skills " + preview.Skills.Length + " · casters " + preview.Candidates.Length);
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

    // The lists and assets the scene plays from, read again from the data folder: new jobs, skills and monsters show
    // without rebuilding the scene.
    static void Fill(SoulSkillPreview preview)
    {
        preview.Rules = AssetDatabase.LoadAssetAtPath<SoulStatRules>(Data + "StatRules.asset");
        preview.CharacterPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_project/2.Prefabs/Unit/SoulUnit.prefab");
        preview.Candidates = All<SoulRecruitData>().Select(r => r.Template).Where(t => t != null).Distinct().ToArray();
        // a boss's own action skill plays in the boss practice, not here
        var bossSkills = All<SoulBossActionData>().Select(a => a.Skill).Where(s => s != null).ToHashSet();
        var monsters = All<SoulMonsterData>();
        // 용병 스킬: everything but what only monsters have (a skill a monster has that a mercenary can also come by —
        // from its job, a talent, a recruit, an item or a soul — is in both lists)
        var monsterOwned = monsters.SelectMany(m => m.ActiveSkills ?? Array.Empty<SoulActiveSkillData>()).Where(s => s != null).ToHashSet();
        var reachable = new System.Collections.Generic.HashSet<SoulActiveSkillData>();
        foreach (var recruit in preview.Candidates) reachable.UnionWith(recruit.ActiveSkills ?? Array.Empty<SoulActiveSkillData>());
        foreach (var talent in All<SoulTalentData>())
            foreach (var tier in talent.Tiers ?? Array.Empty<SoulTalentTier>()) if (tier != null) reachable.UnionWith(tier.Skills ?? Array.Empty<SoulActiveSkillData>());
        foreach (var gear in All<SoulEquipmentData>()) reachable.UnionWith(gear.ActiveSkills ?? Array.Empty<SoulActiveSkillData>());
        foreach (var soul in All<SoulData>()) reachable.UnionWith(soul.ActiveSkills ?? Array.Empty<SoulActiveSkillData>());
        preview.Skills = All<SoulActiveSkillData>()
            .Where(s => !s.Basic && !bossSkills.Contains(s))
            .Where(s => !monsterOwned.Contains(s) || reachable.Contains(s) || !string.IsNullOrEmpty(s.OriginJob) || s.RequiredTalent != null)
            .OrderBy(s => string.IsNullOrEmpty(s.OriginJob) ? "~" : s.OriginJob).ThenBy(s => s.Grade).ThenBy(s => s.SkillName).ToArray();
        preview.Monsters = monsters;
        preview.Excluded = bossSkills.ToArray();
        preview.Weapons = All<SoulEquipmentData>().Where(e => e.Slot == SoulEquipSlot.MainHand && !string.IsNullOrEmpty(e.WeaponTag))
            .OrderBy(e => e.name).ToArray();
        preview.Dummy = AssetDatabase.LoadAssetAtPath<SoulMonsterData>(Data + "MonsterGoblinWarrior.asset")
                        ?? All<SoulMonsterData>().FirstOrDefault(m => !m.Guardian);
        if (preview.Candidates.Length < 3 || preview.CharacterPrefab == null || preview.Dummy == null || preview.Skills.Length == 0)
            throw new InvalidOperationException("Generate the mercenary data first.");
        preview.Ground = First("Assets/_project/3.Textures/BG/BG1.png");
        preview.Arrow = First("Assets/_project/3.Textures/FX/projectile_arrow.png");
        preview.MagicBolt = First("Assets/_project/3.Textures/FX/projectile_magicbolt.png");
    }

    // Pressing Play in the preview scene reads the data again first, so a skill made since the scene was built is in
    // the list (Alt+4 only builds the scene when it is missing).
    [InitializeOnLoadMethod]
    static void Install() => EditorApplication.playModeStateChanged += state =>
    {
        if (state != PlayModeStateChange.ExitingEditMode) return;
        var scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath) return;
        var preview = UnityEngine.Object.FindAnyObjectByType<SoulSkillPreview>();
        if (preview == null) return;
        int before = preview.Skills?.Length ?? 0, casters = preview.Candidates?.Length ?? 0;
        Fill(preview);
        EditorUtility.SetDirty(preview);
        EditorSceneManager.SaveScene(scene);
        if (preview.Skills.Length != before || preview.Candidates.Length != casters)
            Debug.Log($"SKILL PREVIEW REFRESHED · skills {before} → {preview.Skills.Length} · casters {casters} → {preview.Candidates.Length}");
    };

    static T[] All<T>() where T : UnityEngine.Object
        => AssetDatabase.FindAssets("t:" + typeof(T).Name, new[] { Data.TrimEnd('/') })
            .Select(g => AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(g))).Where(a => a != null).ToArray();

    static Sprite First(string path) => AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();
}
