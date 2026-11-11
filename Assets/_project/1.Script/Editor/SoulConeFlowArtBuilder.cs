using System.IO;
using System.Linq;
using SoulMercenaries;
using UnityEditor;
using UnityEngine;

public static partial class SoulMercenariesContentCreator
{
    [MenuItem(ProjectKMenu.SoulDev + "공통 부채꼴 효과 텍스처 적용")]
    public static void ApplyConeFlowArt()
    {
        Directory.CreateDirectory("Assets/_project/Editor/BossSprites");
        Directory.CreateDirectory("Assets/_project/Resources"); AssetDatabase.Refresh();
        const string specPath = "Assets/_project/Editor/BossSprites/CommonConeFlow.asset";
        var spec = AssetDatabase.LoadAssetAtPath<SoulBossSpriteSheet>(specPath);
        if (spec == null)
        {
            spec = ScriptableObject.CreateInstance<SoulBossSpriteSheet>();
            spec.SourcePath = "Docs/Fx/Cone/Sources/FlowFields.png";
            spec.OutputPath = "Assets/_project/Resources/SoulConeFlows.png";
            spec.Rows = new[] { "fire", "dust", "water" }; spec.Columns = 4; spec.CellSize = new Vector2Int(256, 256);
            var source = new Texture2D(2, 2);
            try { source.LoadImage(File.ReadAllBytes(spec.SourcePath)); spec.PixelScale = .8f * 1024 / source.width; }
            finally { Object.DestroyImmediate(source); }
            AssetDatabase.CreateAsset(spec, specPath);
        }
        var frames = SoulBossSpriteImporter.ImportGrid(spec);
        const string path = "Assets/_project/Resources/SoulConeFlowArt.asset";
        var art = AssetDatabase.LoadAssetAtPath<SoulConeFlowArt>(path);
        if (art == null) { art = ScriptableObject.CreateInstance<SoulConeFlowArt>(); AssetDatabase.CreateAsset(art, path); }
        art.Fire = frames["fire"].SelectMany(s => new[] { s, s }).ToArray();
        art.Dust = frames["dust"].SelectMany(s => new[] { s, s }).ToArray();
        art.Water = frames["water"].SelectMany(s => new[] { s, s }).ToArray();
        art.FireRegions = art.Fire.Select(SpriteOpaqueRect).ToArray();
        art.DustRegions = art.Dust.Select(SpriteOpaqueRect).ToArray();
        art.WaterRegions = art.Water.Select(SpriteOpaqueRect).ToArray();
        EditorUtility.SetDirty(art); AssetDatabase.SaveAssets();
    }
}
