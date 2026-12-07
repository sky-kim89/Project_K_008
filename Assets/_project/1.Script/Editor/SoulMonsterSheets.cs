using System;
using System.Collections.Generic;
using System.Linq;
using SoulMercenaries;
using UnityEditor;
using UnityEngine;
using UnityEngine.U2D.Animation;

public static partial class SoulMercenariesContentCreator
{
    internal static readonly (string Key, string Monster, string Body)[] MonsterSheets =
    {
        ("wraith", "MonsterWraith", "Slug"),
        ("soul_hound", "MonsterSoulHound", "Wolf"),
        ("ash_slime", "MonsterAshSlime", "Slug"),
        ("soul_reaper", "MonsterSoulReaper", "Troll"),
        ("shadow", "MonsterShadow", "Slug"),
        ("night_beast", "MonsterNightBeast", "Wolf"),
        ("void_eye", "MonsterVoidEye", "Slug"),
        ("void_slime", "MonsterVoidSlime", "Slug"),
        ("boar", "MonsterBoar", "Hog"),
        ("frost_slime", "MonsterFrostSlime", "Slug"),
        ("fire_slime", "MonsterFireSlime", "Slug"),
        ("plague_slime", "MonsterPlagueSlime", "Slug"),
        ("blood_slime", "MonsterBloodSlime", "Slug"),
        ("lava_troll", "MonsterLavaTroll", "Troll"),
        ("shadow_wolf", "MonsterWolf", "Wolf"),
    };
    internal const string AuthoredMonsterPath = "Assets/_project/3.Textures/MonsterSheets/";

    [MenuItem(ProjectKMenu.SoulDev + "비인간형 몬스터 15종 적용·검증")]
    public static void ApplyMonsterSheetsMenu()
    {
        BakeMonsterPortraits(AssetDatabase.LoadAssetAtPath<GameObject>(UnitPrefabPath));
        AssetDatabase.SaveAssets();
        SoulMonsterSheetChecks.Check();
    }

    // Called by portrait baking too, so rebuilding the base or deep-floor data keeps the authored art and colors.
    static void ApplyAuthoredMonsterSheets()
    {
        foreach (var job in MonsterSheets)
        {
            string path = AuthoredMonsterPath + job.Key + "/SpriteSheet.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            var original = (TextureImporter)AssetImporter.GetAtPath("Assets/PixelFantasy/PixelHeroes/FantasyHeroes/Bonus/Monsters/" + job.Body + "/SpriteSheet.png");
            if (importer == null || original == null) throw new InvalidOperationException("Missing monster sheet: " + path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = original.spritePixelsPerUnit;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            foreach (string platform in new[] { "Standalone", "Android", "iPhone", "WebGL" })
                importer.ClearPlatformTextureSettings(platform);
#pragma warning disable CS0618
            importer.spritesheet = original.spritesheet;
#pragma warning restore CS0618
            importer.SaveAndReimport();

            string libraryPath = AuthoredMonsterPath + job.Key + "/SpriteLibrary.asset";
            var library = AssetDatabase.LoadAssetAtPath<SpriteLibraryAsset>(libraryPath);
            if (library == null)
            {
                library = ScriptableObject.CreateInstance<SpriteLibraryAsset>();
                AssetDatabase.CreateAsset(library, libraryPath);
            }
            foreach (string category in library.GetCategoryNames().ToArray())
                foreach (string label in library.GetCategoryLabelNames(category).ToArray())
                    library.RemoveCategoryLabel(category, label, true);
            foreach (var sprite in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>())
            {
                int split = sprite.name.LastIndexOf('_');
                library.AddCategoryLabel(sprite, sprite.name.Substring(0, split), sprite.name.Substring(split + 1));
            }
            EditorUtility.SetDirty(library);
            var monster = AssetDatabase.LoadAssetAtPath<SoulMonsterData>(DataPath + "/" + job.Monster + ".asset");
            if (monster == null) throw new InvalidOperationException("Missing monster data: " + job.Monster);
            monster.MonsterLibrary = library;
            monster.Tint = Color.white; // The generated sheet already contains its final colors.
            EditorUtility.SetDirty(monster);
        }
    }
}

public static class SoulMonsterSheetChecks
{
    const string Data = "Assets/_project/Data/SoulMercenaries/";
    static void Check(bool value, string reason) { if (!value) throw new InvalidOperationException(reason); }

    [MenuItem(ProjectKMenu.SoulDev + "비인간형 몬스터 15종 연결 검증")]
    public static void Check()
    {
        var trace = new List<string>();
        foreach (var job in SoulMercenariesContentCreator.MonsterSheets)
        {
            var monster = AssetDatabase.LoadAssetAtPath<SoulMonsterData>(Data + job.Monster + ".asset");
            string path = SoulMercenariesContentCreator.AuthoredMonsterPath + job.Key + "/SpriteSheet.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            Check(monster.UseMonsterSprite && monster.BossVisual == null && monster.MonsterLibrary != null, job.Key + ": authored library not active");
            Check(monster.Tint == Color.white, job.Key + ": old tint remains");
            Check(importer.filterMode == FilterMode.Point && !importer.mipmapEnabled && importer.spritePixelsPerUnit == 16
                && importer.textureCompression == TextureImporterCompression.Uncompressed, job.Key + ": wrong import settings");
            int frames = 0;
            foreach (var row in new[] { ("Idle", 2), ("Ready", 2), ("Run", 4), ("Attack", 4), ("Death", 3) })
                for (int i = 0; i < row.Item2; i++)
                {
                    var sprite = monster.SpriteLibrary.GetSprite(row.Item1, i.ToString());
                    Check(sprite != null && AssetDatabase.GetAssetPath(sprite) == path, job.Key + ": missing " + row.Item1 + i);
                    frames++;
                }
            Check(monster.Portrait != null, job.Key + ": missing portrait");
            trace.Add(job.Key + ": " + frames + " frames, white tint, point/uncompressed/16 PPU, portrait, " + AssetDatabase.GetAssetPath(monster.MonsterLibrary));
        }
        System.IO.File.WriteAllLines("Docs/Art/MonsterSheets/IntegrationValidation.txt", new[] { "PASSED: 15 authored monster libraries / 225 frames / portraits" }.Concat(trace));
        CheckRuntimeBridge();
        Debug.Log("MONSTER SHEETS CHECKS PASSED: 15 libraries / 225 frames / portraits");
    }

    static void CheckRuntimeBridge()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_project/2.Prefabs/Unit/SoulUnit.prefab");
        var unit = UnityEngine.Object.Instantiate(prefab);
        try
        {
            var bridge = unit.AddComponent<UnitAppearanceBridge>();
            var body = unit.GetComponent<Assets.PixelFantasy.Common.Scripts.Creature>().Body;
            var resolver = body.GetComponent<SpriteResolver>();
            // Reuse one character so switching between different authored slimes also exercises the appearance cache.
            foreach (var job in SoulMercenariesContentCreator.MonsterSheets)
            {
                var monster = AssetDatabase.LoadAssetAtPath<SoulMonsterData>(Data + job.Monster + ".asset");
                bridge.ApplyMonsterRace(monster.MonsterRace, monster.SpriteLibrary);
                foreach (string category in monster.SpriteLibrary.GetCategoryNames())
                    foreach (string label in monster.SpriteLibrary.GetCategoryLabelNames(category))
                    {
                        resolver.SetCategoryAndLabel(category == "Attack" ? "Slash" : category, label);
                        resolver.ResolveSpriteToSpriteRenderer();
                        Check(body.sprite == monster.SpriteLibrary.GetSprite(category, label), job.Key + ": runtime resolver " + category + label);
                    }
            }
            bridge.ApplyMonsterRace(EnemyRace.Slug);
            Check(body.sprite == EnemyMonsterCatalog.Current.Slug.GetSprite("Idle", "0"), "Default race library after an authored look");
            System.IO.File.AppendAllText("Docs/Art/MonsterSheets/IntegrationValidation.txt", "PASSED: runtime appearance bridge / 225 resolved frames / Attack-to-Slash / same-race library switching / default library fallback\n");
        }
        finally { UnityEngine.Object.DestroyImmediate(unit); }
    }
}
