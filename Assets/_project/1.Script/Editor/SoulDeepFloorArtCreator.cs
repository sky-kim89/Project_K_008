using System;
using System.IO;
using System.Linq;
using SoulMercenaries;
using UnityEditor;
using UnityEngine;

public static class SoulDeepFloorArtCreator
{
    const string Textures = "Assets/_project/3.Textures/SoulFloors/";
    [MenuItem(ProjectKMenu.SoulDev + "9·10층 맵 아트 적용")]
    public static void Apply()
    {
        var art = AssetDatabase.LoadAssetAtPath<SoulFloorArt>("Assets/Resources/SoulFloorArt.asset");
        if (art == null || art.Floors.Length < 8) throw new InvalidOperationException("Existing eight floor styles are required.");
        string[] before = art.Floors.Take(8).Select(JsonUtility.ToJson).ToArray();
        Array.Resize(ref art.Floors, 10);
        Texture2D Texture(string name)
        {
            string path = Textures + name + ".png";
            if (!File.Exists(path)) throw new FileNotFoundException("Compile the deep floor source images first.", path);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Default; importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false; importer.alphaIsTransparency = true; importer.npotScale = TextureImporterNPOTScale.None;
            importer.wrapMode = TextureWrapMode.Repeat; importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        for (int floor = 9; floor <= 10; floor++)
        {
            var variants = new[] { "", "_b", "_c", "_d" }.Select(v => Texture("floor" + floor + "_ground" + v)).ToArray();
            art.Floors[floor - 1] = new SoulFloorArt.FloorTextures {
                Ground = variants[0], GroundVariants = variants,
                Walls = Texture("floor" + floor + "_walls"), Decorations = Texture("floor" + floor + "_decorations"),
                GroundPixelsPerUnit = 32, WallTileSize = 32, DecorationTileSize = 32, PalaceAtmosphere = floor == 10 };
        }
        if (!art.Floors.Take(8).Select(JsonUtility.ToJson).SequenceEqual(before)) throw new InvalidOperationException("Existing floor styles changed.");
        EditorUtility.SetDirty(art); AssetDatabase.SaveAssets();
        Debug.Log("DEEP FLOOR ART APPLIED: dedicated floor 9/10 tiles; original eight styles preserved; palace ambience enabled only on floor 10.");
    }
}
