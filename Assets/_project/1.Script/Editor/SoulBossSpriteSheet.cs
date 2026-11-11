using UnityEngine;

[CreateAssetMenu(menuName = "Soul Mercenaries/Boss Sprite Sheet")]
public sealed class SoulBossSpriteSheet : ScriptableObject
{
    public string SourcePath;
    public string OutputPath;
    [Min(1)] public int Columns = 4;
    public string[] Rows = { "walk_0" };
    public Vector2Int CellSize = new Vector2Int(256, 160);
    [Min(.01f)] public float PixelsPerUnit = 32;
    [Min(.001f)] public float PixelScale = 1;
    [Range(0, 1)] public float SourceRootX = .5f;
    [Min(0)] public int GroundPadding = 10;
    [Min(1)] public int MinOpaquePixels = 64;
    public bool CenterPivot;
    [Tooltip("Mirror source artwork into the game's right-facing sprite convention during packing.")]
    public bool MirrorHorizontal;
    [Tooltip("Legacy sheets only. Disable to preserve body scale; enlarge CellSize when a pose needs more room.")]
    public bool FitToCell;
}
