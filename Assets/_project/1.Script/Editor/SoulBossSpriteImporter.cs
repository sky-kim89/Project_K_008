using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

public static class SoulBossSpriteImporter
{
    static void Check(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }

    [Serializable] sealed class FramePoint { public string Sheet = "", Name = ""; public float X, Y; }
    [Serializable] sealed class FramePointList { public FramePoint[] Items = Array.Empty<FramePoint>(); }

    // A point authored on a frame, in pixels of the imported cell (origin bottom-left), as the visual stores it.
    public static SoulMercenaries.SoulBossAnchor Anchor(Sprite frame, Vector2 pixel)
        => new SoulMercenaries.SoulBossAnchor { Sprite = frame, Point = (pixel - frame.pivot) / frame.pixelsPerUnit };

    // Authored points by output sheet and frame name: {"Items":[{"Sheet":"Breath","Name":"breath_0","X":98.1,"Y":51.8}]}.
    public static SoulMercenaries.SoulBossAnchor[] Anchors(string jsonPath, IEnumerable<Sprite> frames)
    {
        var bySheet = frames.Where(f => f != null).Distinct().ToDictionary(f => (f.texture.name, f.name));
        return JsonUtility.FromJson<FramePointList>(File.ReadAllText(jsonPath)).Items.Select(p => {
            Check(bySheet.TryGetValue((p.Sheet, p.Name), out var frame), jsonPath + ": no imported frame " + p.Sheet + "/" + p.Name);
            return Anchor(frame, new Vector2(p.X, p.Y));
        }).ToArray();
    }
    sealed class Piece
    {
        public Rect Bounds;
        public List<int> Pixels;
    }
    static Piece[] Pieces(Texture2D texture, int rows, int columns, int minArea)
    {
        var pixels = texture.GetPixels32();
        var seen = new bool[pixels.Length];
        var queue = new Queue<int>();
        var pieces = new List<Piece>();
        for (int seed = 0; seed < pixels.Length; seed++)
        {
            if (seen[seed] || pixels[seed].a <= 51) continue;
            queue.Enqueue(seed); seen[seed] = true;
            var members = new List<int>();
            int minX = texture.width, minY = texture.height, maxX = 0, maxY = 0, area = 0;
            while (queue.Count > 0)
            {
                int p = queue.Dequeue(), x = p % texture.width, y = p / texture.width;
                members.Add(p);
                minX = Mathf.Min(minX, x); minY = Mathf.Min(minY, y); maxX = Mathf.Max(maxX, x); maxY = Mathf.Max(maxY, y); area++;
                for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++)
                {
                    int nx = x + dx, ny = y + dy;
                    if (nx < 0 || nx >= texture.width || ny < 0 || ny >= texture.height) continue;
                    int next = ny * texture.width + nx;
                    if (seen[next] || pixels[next].a <= 51) continue;
                    seen[next] = true; queue.Enqueue(next);
                }
            }
            if (area > minArea) pieces.Add(new Piece { Bounds = new Rect(minX, minY, maxX - minX + 1, maxY - minY + 1), Pixels = members });
        }
        Check(pieces.Count > 0, "No opaque boss silhouettes found. Check transparency and MinOpaquePixels.");
        // Some generated outlines touch by a few pixels. Cut that narrow bridge, preserving the source pixels.
        while (pieces.Count < rows * columns)
        {
            var merged = pieces.OrderByDescending(p => Mathf.Max(p.Bounds.width / (texture.width / (float)columns), p.Bounds.height / (texture.height / (float)rows))).First();
            bool horizontal = merged.Bounds.width / (texture.width / (float)columns) > merged.Bounds.height / (texture.height / (float)rows);
            float span = horizontal ? merged.Bounds.width : merged.Bounds.height;
            float nominal = horizontal ? texture.width / (float)columns : texture.height / (float)rows;
            Check(span > nominal * 1.4f, "boss source is missing a complete body");
            int first = (int)(horizontal ? merged.Bounds.x : merged.Bounds.y);
            int best = -1, least = int.MaxValue;
            for (int cut = first + (int)(span * .3f); cut < first + span * .7f; cut++)
            {
                int count = merged.Pixels.Count(p => (horizontal ? p % texture.width : p / texture.width) == cut);
                if (count < least) { best = cut; least = count; }
            }
            var halves = new[] { merged.Pixels.Where(p => (horizontal ? p % texture.width : p / texture.width) < best).ToList(),
                merged.Pixels.Where(p => (horizontal ? p % texture.width : p / texture.width) >= best).ToList() };
            Check(halves.All(h => h.Count > minArea), "touching sprite outlines separate into two complete bodies");
            pieces.Remove(merged);
            foreach (var half in halves)
            {
                int x0 = half.Min(p => p % texture.width), x1 = half.Max(p => p % texture.width);
                int y0 = half.Min(p => p / texture.width), y1 = half.Max(p => p / texture.width);
                pieces.Add(new Piece { Bounds = new Rect(x0, y0, x1 - x0 + 1, y1 - y0 + 1), Pixels = half });
            }
        }
        Check(pieces.Count == rows * columns, "boss source contains " + pieces.Count + " separate bodies, expected " + rows * columns);
        foreach (var piece in pieces)
        {
            var remaining = new HashSet<int>(piece.Pixels);
            var largest = new List<int>();
            while (remaining.Count > 0)
            {
                var connected = new List<int>();
                int seed = remaining.First(); remaining.Remove(seed); queue.Enqueue(seed);
                while (queue.Count > 0)
                {
                    int p = queue.Dequeue(), x = p % texture.width, y = p / texture.width;
                    connected.Add(p);
                    for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++)
                    {
                        int nx = x + dx, ny = y + dy;
                        if (nx >= 0 && nx < texture.width && ny >= 0 && ny < texture.height && remaining.Remove(ny * texture.width + nx)) queue.Enqueue(ny * texture.width + nx);
                    }
                }
                if (connected.Count > largest.Count) largest = connected;
            }
            piece.Pixels = largest;
            int x0 = largest.Min(p => p % texture.width), x1 = largest.Max(p => p % texture.width);
            int y0 = largest.Min(p => p / texture.width), y1 = largest.Max(p => p / texture.width);
            piece.Bounds = new Rect(x0, y0, x1 - x0 + 1, y1 - y0 + 1);
        }
        var sorted = pieces.OrderByDescending(p => p.Bounds.center.y).ToArray();
        return Enumerable.Range(0, rows).SelectMany(row => sorted.Skip(row * columns).Take(columns).OrderBy(p => p.Bounds.center.x)).ToArray();
    }


    // An effect sheet (debris, dust, chunks flying apart): one element per even grid cell, cut by the grid rather than by
    // connected bodies. Each cell's visible pixels are scaled by PixelScale and centred, pivot at the centre.
    public static Dictionary<string, Sprite[]> ImportGrid(SoulBossSpriteSheet spec)
    {
        var rows = spec.Rows;
        int columns = spec.Columns, cellWidth = spec.CellSize.x, cellHeight = spec.CellSize.y;
        Check(rows != null && rows.Length > 0 && rows.Distinct().Count() == rows.Length && File.Exists(spec.SourcePath), "Give each row a name and an existing source.");
        var texture = new Texture2D(2, 2);
        Texture2D packed = null;
        try
        {
            Check(texture.LoadImage(File.ReadAllBytes(spec.SourcePath)), "Source is not a supported image.");
            var source = texture.GetPixels32();
            float sourceCellW = texture.width / (float)columns, sourceCellH = texture.height / (float)rows.Length;
            packed = new Texture2D(cellWidth * columns, cellHeight * rows.Length, TextureFormat.RGBA32, false);
            var packedPixels = new Color32[packed.width * packed.height];
            var metas = new List<SpriteMetaData>();
            for (int row = 0; row < rows.Length; row++)
                for (int col = 0; col < columns; col++)
                {
                    // the source cell (texture rows count up from the bottom)
                    int sx0 = Mathf.RoundToInt(col * sourceCellW), sx1 = Mathf.RoundToInt((col + 1) * sourceCellW);
                    int sy0 = Mathf.RoundToInt((rows.Length - 1 - row) * sourceCellH), sy1 = Mathf.RoundToInt((rows.Length - row) * sourceCellH);
                    int x0 = sx1, x1 = sx0 - 1, y0 = sy1, y1 = sy0 - 1;
                    for (int y = sy0; y < sy1; y++) for (int x = sx0; x < sx1; x++)
                        if (source[y * texture.width + x].a > 51) { x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x); y0 = Mathf.Min(y0, y); y1 = Mathf.Max(y1, y); }
                    Check(x1 >= x0, rows[row] + "_" + col + " is empty.");
                    int width = Mathf.CeilToInt((x1 - x0 + 1) * spec.PixelScale), height = Mathf.CeilToInt((y1 - y0 + 1) * spec.PixelScale);
                    Check(width <= cellWidth - 4 && height <= cellHeight - 4, rows[row] + "_" + col + " does not fit. Enlarge CellSize.");
                    int px = col * cellWidth + (cellWidth - width) / 2, py = (rows.Length - 1 - row) * cellHeight + (cellHeight - height) / 2;
                    for (int dy = 0; dy < height; dy++) for (int dx = 0; dx < width; dx++)
                    {
                        var c = source[Mathf.Min(y1, y0 + Mathf.FloorToInt(dy / spec.PixelScale)) * texture.width + Mathf.Min(x1, x0 + Mathf.FloorToInt(dx / spec.PixelScale))];
                        if (c.a > 51) packedPixels[(py + dy) * packed.width + px + dx] = c;
                    }
                    metas.Add(new SpriteMetaData { name = rows[row] + "_" + col,
                        rect = new Rect(col * cellWidth, (rows.Length - 1 - row) * cellHeight, cellWidth, cellHeight),
                        alignment = (int)SpriteAlignment.Custom, pivot = new Vector2(.5f, .5f) });
                }
            packed.SetPixels32(packedPixels); packed.Apply();
            return Save(spec, packed, metas);
        }
        finally
        {
            if (packed != null) UnityEngine.Object.DestroyImmediate(packed);
            UnityEngine.Object.DestroyImmediate(texture);
        }
    }

    public static Dictionary<string, Sprite[]> Import(SoulBossSpriteSheet spec)
    {
        string path = spec.OutputPath;
        var rows = spec.Rows;
        int columns = spec.Columns, cellWidth = spec.CellSize.x, cellHeight = spec.CellSize.y;
        Check(rows != null && rows.Length > 0 && rows.All(s => !string.IsNullOrWhiteSpace(s)) && rows.Distinct().Count() == rows.Length, "Give each animation row a unique name.");
        Check(columns > 0 && cellWidth > 8 && cellHeight > spec.GroundPadding + 6 && spec.PixelScale > 0 && spec.PixelsPerUnit > 0, "Invalid boss sheet dimensions or scale.");
        Check(cellWidth * columns <= 4096 && cellHeight * rows.Length <= 4096, "Atlas exceeds 4096 pixels; use fewer columns or rows.");
        Check(!string.IsNullOrEmpty(spec.SourcePath) && File.Exists(spec.SourcePath), "Boss source image is missing.");
        Check(!string.IsNullOrEmpty(path) && path.EndsWith(".png", StringComparison.OrdinalIgnoreCase)
            && Path.GetFullPath(path).StartsWith(Path.GetFullPath(Application.dataPath) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase), "Output must be a PNG inside Assets.");
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var texture = new Texture2D(2, 2);
        Texture2D packed = null;
        try
        {
        Check(texture.LoadImage(File.ReadAllBytes(spec.SourcePath)), "Source is not a supported image.");
        var pieces = Pieces(texture, rows.Length, columns, spec.MinOpaquePixels);
        var source = texture.GetPixels32();
        packed = new Texture2D(cellWidth * columns, cellHeight * rows.Length, TextureFormat.RGBA32, false);
        var packedPixels = new Color32[packed.width * packed.height];
        float factor = spec.PixelScale;
        if (spec.FitToCell) factor = Mathf.Min(factor, (cellWidth - 9f) / pieces.Max(p => p.Bounds.width), (cellHeight - spec.GroundPadding - 7f) / pieces.Max(p => p.Bounds.height));
        var metas = new List<SpriteMetaData>();
        for (int row = 0; row < rows.Length; row++)
        {
            for (int col = 0; col < columns; col++)
            {
                var piece = pieces[row * columns + col];
                var rect = piece.Bounds;
                int x = (int)rect.x, right = (int)rect.xMax, y = (int)rect.y, top = (int)rect.yMax;
                int width = Mathf.CeilToInt(rect.width * factor), height = Mathf.CeilToInt(rect.height * factor);
                Check(width <= cellWidth - 8 && height <= cellHeight - spec.GroundPadding - 6, rows[row] + " does not fit. Enlarge CellSize; body scale was not reduced.");
                int px = col * cellWidth + (cellWidth - width) / 2, py = (rows.Length - 1 - row) * cellHeight + spec.GroundPadding;
                var members = new HashSet<int>(piece.Pixels);
                for (int dy = 0; dy < height; dy++) for (int dx = 0; dx < width; dx++)
                {
                    int sx = Mathf.Min(right - 1, x + Mathf.FloorToInt(dx / factor)), sy = Mathf.Min(top - 1, y + Mathf.FloorToInt(dy / factor));
                    int sourceIndex = sy * texture.width + sx;
                    if (members.Contains(sourceIndex)) packedPixels[(py + dy) * packed.width + px + (spec.MirrorHorizontal ? width - 1 - dx : dx)] = source[sourceIndex];
                }
                float anchor = (col + spec.SourceRootX) * texture.width / columns;
                float pivotX = spec.CenterPivot ? cellWidth * .5f : (cellWidth - width) / 2f + (anchor - rect.x) * factor;
                if (spec.MirrorHorizontal) pivotX = cellWidth - pivotX;
                metas.Add(new SpriteMetaData { name = rows[row] + "_" + col,
                    rect = new Rect(col * cellWidth, (rows.Length - 1 - row) * cellHeight, cellWidth, cellHeight),
                    alignment = (int)SpriteAlignment.Custom, pivot = new Vector2(pivotX / cellWidth, spec.GroundPadding / (float)cellHeight) });
            }
        }
        packed.SetPixels32(packedPixels); packed.Apply();
        return Save(spec, packed, metas);
        }
        finally
        {
            if (packed != null) UnityEngine.Object.DestroyImmediate(packed);
            UnityEngine.Object.DestroyImmediate(texture);
        }
    }

    // Writes the packed atlas to OutputPath as point-filtered sprites named row_column (sprite IDs kept across reimports).
    static Dictionary<string, Sprite[]> Save(SoulBossSpriteSheet spec, Texture2D packed, List<SpriteMetaData> metas)
    {
        string path = spec.OutputPath; var rows = spec.Rows; int columns = spec.Columns;
        Check(!string.IsNullOrEmpty(path) && path.EndsWith(".png", StringComparison.OrdinalIgnoreCase)
            && Path.GetFullPath(path).StartsWith(Path.GetFullPath(Application.dataPath) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase), "Output must be a PNG inside Assets.");
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        File.WriteAllBytes(path, packed.EncodeToPNG());
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = spec.PixelsPerUnit;
        importer.filterMode = FilterMode.Point;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.maxTextureSize = 4096;
        var factories = new SpriteDataProviderFactories();
        factories.Init();
        var provider = factories.GetSpriteEditorDataProviderFromObject(importer);
        provider.InitSpriteEditorDataProvider();
        var previous = provider.GetSpriteRects().ToDictionary(r => r.name);
        var rects = metas.Select(m => new SpriteRect { name = m.name, rect = m.rect, pivot = m.pivot,
            alignment = SpriteAlignment.Custom, spriteID = previous.TryGetValue(m.name, out var old) ? old.spriteID : GUID.Generate() }).ToArray();
        provider.SetSpriteRects(rects);
        provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
        provider.Apply();
        importer.SaveAndReimport();
        var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToDictionary(s => s.name);
        return rows.ToDictionary(row => row, row => Enumerable.Range(0, columns).Select(i => sprites[row + "_" + i]).ToArray());
    }

}

[CustomEditor(typeof(SoulBossSpriteSheet))]
sealed class SoulBossSpriteSheetInspector : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        if (GUILayout.Button("보스 스프라이트 시트 가져오기"))
            try { SoulBossSpriteImporter.Import((SoulBossSpriteSheet)target); }
            catch (Exception error) { Debug.LogException(error); }
    }
}
