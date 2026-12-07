using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

public static class GeneratedFloorTiles
{
    const int TileSize = 32, QuarterSize = 16;
    __MASK_CONSTANTS__
    __MASK_METHOD__

    static Color Pixel(Color color)
    {
        if (color.A < 128) return Color.Transparent;
        return Color.FromArgb(255, Math.Min(248, (color.R + 4) / 8 * 8), Math.Min(248, (color.G + 4) / 8 * 8), Math.Min(248, (color.B + 4) / 8 * 8));
    }

    static Bitmap Resize(Bitmap source, int size)
    {
        var result = new Bitmap(size, size);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                result.SetPixel(x, y, Pixel(source.GetPixel((int)((x + .5) * source.Width / size), (int)((y + .5) * source.Height / size))));
        return result;
    }

    static void RepeatEdges(Bitmap tile)
    {
        int size = tile.Width;
        for (int y = 0; y < size; y++)
        {
            Color a = tile.GetPixel(0, y), b = tile.GetPixel(size - 1, y);
            Color edge = Pixel(Color.FromArgb((a.R + b.R) / 2, (a.G + b.G) / 2, (a.B + b.B) / 2));
            tile.SetPixel(0, y, edge);
            tile.SetPixel(size - 1, y, edge);
        }
        for (int x = 0; x < size; x++)
        {
            Color a = tile.GetPixel(x, 0), b = tile.GetPixel(x, size - 1);
            Color edge = Pixel(Color.FromArgb((a.R + b.R) / 2, (a.G + b.G) / 2, (a.B + b.B) / 2));
            tile.SetPixel(x, 0, edge);
            tile.SetPixel(x, size - 1, edge);
        }
    }

    static int RingCoordinate(int position, int openingStart, int openingEnd, int sourceSize)
    {
        if (position < 32) return (int)((position + .5) * openingStart / 32);
        if (position < 64) return openingStart + (int)((position - 32 + .5) * (openingEnd - openingStart) / 32);
        return openingEnd + (int)((position - 64 + .5) * (sourceSize - openingEnd) / 32);
    }

    static Bitmap NormalizeRing(Bitmap source)
    {
        int cx = source.Width / 2, cy = source.Height / 2;
        if (source.GetPixel(cx, cy).A >= 128) throw new Exception("The generated inner-corner source needs a transparent center.");
        int left = cx, right = cx, top = cy, bottom = cy;
        while (left > 0 && source.GetPixel(left - 1, cy).A < 128) left--;
        while (right < source.Width && source.GetPixel(right, cy).A < 128) right++;
        while (top > 0 && source.GetPixel(cx, top - 1).A < 128) top--;
        while (bottom < source.Height && source.GetPixel(cx, bottom).A < 128) bottom++;
        if (left == 0 || top == 0 || right == source.Width || bottom == source.Height) throw new Exception("Inner opening must be surrounded by rock.");
        var result = new Bitmap(96, 96);
        for (int y = 0; y < 96; y++)
            for (int x = 0; x < 96; x++)
                result.SetPixel(x, y, Pixel(source.GetPixel(RingCoordinate(x, left, right, source.Width), RingCoordinate(y, top, bottom, source.Height))));
        return result;
    }

    static void DrawQuarter(Graphics target, Bitmap solid, Bitmap ring, int mask, int qx, int qy, int destinationX, int destinationY)
    {
        bool horizontal = (mask & (qx == 0 ? WallW : WallE)) != 0;
        bool vertical = (mask & (qy == 0 ? WallN : WallS)) != 0;
        int[] diagonals = { WallNW, WallNE, WallSW, WallSE };
        bool diagonal = (mask & diagonals[qy * 2 + qx]) != 0;
        int outerX = qx == 0 ? 0 : 80, outerY = qy == 0 ? 0 : 80;
        int sx = 32 + qx * QuarterSize, sy = 32 + qy * QuarterSize;
        Bitmap source = solid;
        if (!vertical && !horizontal) { sx = outerX; sy = outerY; }
        else if (!vertical) sy = outerY;
        else if (!horizontal) sx = outerX;
        else if (!diagonal)
        {
            source = ring;
            sx = qx == 0 ? 64 : 16;
            sy = qy == 0 ? 64 : 16;
        }
        target.DrawImage(source, new Rectangle(destinationX + qx * QuarterSize, destinationY + qy * QuarterSize, QuarterSize, QuarterSize), new Rectangle(sx, sy, QuarterSize, QuarterSize), GraphicsUnit.Pixel);
    }

    static void SaveScaled(Bitmap source, string path, int scale)
    {
        using (var result = new Bitmap(source.Width * scale, source.Height * scale))
        using (var graphics = Graphics.FromImage(result))
        {
            graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
            graphics.PixelOffsetMode = PixelOffsetMode.Half;
            graphics.DrawImage(source, 0, 0, result.Width, result.Height);
            result.Save(path, ImageFormat.Png);
        }
    }

    static bool Rock(bool[,] map, int x, int y)
    {
        return x < 0 || y < 0 || x >= map.GetLength(0) || y >= map.GetLength(1) || map[x, y];
    }

    static void Preview(Bitmap floor, Bitmap walls, List<int> masks, string path)
    {
        const int width = 24, height = 16;
        var map = new bool[width, height];
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                map[x, y] = !((x >= 2 && x <= 9 && y >= 2 && y <= 12) || (x >= 14 && x <= 21 && y >= 4 && y <= 13) || (x >= 8 && x <= 15 && y >= 7 && y <= 9));
        map[5, 6] = map[6, 6] = map[5, 7] = true;
        map[8, 10] = true;
        for (int y = 7; y <= 8; y++) for (int x = 17; x <= 18; x++) map[x, y] = true;
        using (var image = new Bitmap(width * TileSize, height * TileSize))
        using (var graphics = Graphics.FromImage(image))
        {
            graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
            graphics.PixelOffsetMode = PixelOffsetMode.Half;
            for (int y = 0; y < image.Height; y += floor.Height)
                for (int x = 0; x < image.Width; x += floor.Width) graphics.DrawImageUnscaled(floor, x, y);
            int[] dx = { 0, 1, 1, 1, 0, -1, -1, -1 }, dy = { -1, -1, 0, 1, 1, 1, 0, -1 };
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    if (!map[x, y]) continue;
                    int mask = 0;
                    for (int d = 0; d < 8; d++) if (Rock(map, x + dx[d], y + dy[d])) mask |= 1 << d;
                    int index = masks.IndexOf(ReduceWallMask(mask));
                    graphics.DrawImage(walls, new Rectangle(x * TileSize, y * TileSize, TileSize, TileSize), new Rectangle(index % 8 * TileSize, index / 8 * TileSize, TileSize, TileSize), GraphicsUnit.Pixel);
                }
            SaveScaled(image, path, 2);
        }
    }

    public static void Build(string directory)
    {
        using (var floorSource = new Bitmap(Path.Combine(directory, "ground-source.png")))
        using (var solidSource = new Bitmap(Path.Combine(directory, "solid-source.png")))
        using (var ringSource = new Bitmap(Path.Combine(directory, "hollow-source.png")))
        using (var floor = Resize(floorSource, 256))
        using (var solid = Resize(solidSource, 96))
        using (var ring = NormalizeRing(ringSource))
        using (var atlas = new Bitmap(256, 192))
        {
            RepeatEdges(floor);
            var unique = new SortedSet<int>();
            for (int mask = 0; mask < 256; mask++) unique.Add(ReduceWallMask(mask));
            var masks = new List<int>(unique);
            if (masks.Count != 47) throw new Exception("Runtime needs 47 reduced masks.");
            using (var graphics = Graphics.FromImage(atlas))
            {
                graphics.CompositingMode = CompositingMode.SourceCopy;
                graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
                graphics.PixelOffsetMode = PixelOffsetMode.Half;
                for (int i = 0; i < masks.Count; i++)
                    for (int qy = 0; qy < 2; qy++)
                        for (int qx = 0; qx < 2; qx++) DrawQuarter(graphics, solid, ring, masks[i], qx, qy, i % 8 * TileSize, i / 8 * TileSize);
            }
            for (int i = 0; i < masks.Count; i++)
            {
                int ox = i % 8 * TileSize, oy = i / 8 * TileSize, count = 0;
                for (int y = 0; y < TileSize; y++) for (int x = 0; x < TileSize; x++) if (atlas.GetPixel(ox + x, oy + y).A == 255) count++;
                if (count == 0 || masks[i] == 255 && count != TileSize * TileSize) throw new Exception("Empty shape or incomplete solid rock.");
                int[] bits = { WallN, WallE, WallS, WallW };
                for (int direction = 0; direction < 4; direction++)
                {
                    if ((masks[i] & bits[direction]) == 0) continue;
                    for (int offset = 14; offset <= 17; offset++)
                    {
                        int x = direction == 1 ? 31 : direction == 3 ? 0 : offset;
                        int y = direction == 0 ? 0 : direction == 2 ? 31 : offset;
                        if (atlas.GetPixel(ox + x, oy + y).A != 255) throw new Exception("Disconnected wall at mask " + masks[i] + ", direction " + direction);
                    }
                }
            }
            floor.Save(Path.Combine(directory, "floor1_ground.png"), ImageFormat.Png);
            atlas.Save(Path.Combine(directory, "floor1_walls.png"), ImageFormat.Png);
            solid.Save(Path.Combine(directory, "wall-outer-modules.png"), ImageFormat.Png);
            ring.Save(Path.Combine(directory, "wall-inner-modules.png"), ImageFormat.Png);
            SaveScaled(atlas, Path.Combine(directory, "wall-atlas-preview.png"), 3);
            Preview(floor, atlas, masks, Path.Combine(directory, "assembled-preview.png"));
        }
    }
}
