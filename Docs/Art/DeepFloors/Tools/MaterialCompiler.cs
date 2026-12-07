using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

public static class FloorVariationAssets
{
    static int Channel(double value) { return Math.Max(0, Math.Min(252, (int)Math.Round(value / 4) * 4)); }
    static Color ColorOf(double r, double g, double b) { return Color.FromArgb(Channel(r), Channel(g), Channel(b)); }

    static Bitmap Resize(string path, int width, int height)
    {
        using (var source = new Bitmap(path))
        {
            var result = new Bitmap(width, height);
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    Color c = source.GetPixel((int)((x + .5) * source.Width / width), (int)((y + .5) * source.Height / height));
                    result.SetPixel(x, y, c.A < 8 ? Color.Transparent : Color.FromArgb(c.A, Channel(c.R), Channel(c.G), Channel(c.B)));
                }
            return result;
        }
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

    public static void Build(string directory, string destination)
    {
        string[] names = { "A", "B", "C", "D" };
        var tiles = new Bitmap[4];
        var means = new double[4, 3];
        for (int i = 0; i < 4; i++)
        {
            tiles[i] = Resize(Path.Combine(directory, names[i] + "-source.png"), 32, 32);
            for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++)
            {
                Color c = tiles[i].GetPixel(x, y);
                means[i, 0] += c.R / 1024.0; means[i, 1] += c.G / 1024.0; means[i, 2] += c.B / 1024.0;
            }
        }
        double[] sharedMean = new double[3];
        for (int i = 0; i < 4; i++) for (int channel = 0; channel < 3; channel++) sharedMean[channel] += means[i, channel] / 4;
        for (int i = 0; i < 4; i++)
            for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++)
            {
                Color c = tiles[i].GetPixel(x, y);
                tiles[i].SetPixel(x, y, ColorOf(c.R + sharedMean[0] - means[i, 0], c.G + sharedMean[1] - means[i, 1], c.B + sharedMean[2] - means[i, 2]));
            }
        for (int offset = 0; offset < 32; offset++)
        {
            double hr = 0, hg = 0, hb = 0, vr = 0, vg = 0, vb = 0;
            foreach (Bitmap tile in tiles)
            {
                Color left = tile.GetPixel(0, offset), right = tile.GetPixel(31, offset);
                Color top = tile.GetPixel(offset, 0), bottom = tile.GetPixel(offset, 31);
                hr += (left.R + right.R) / 8.0; hg += (left.G + right.G) / 8.0; hb += (left.B + right.B) / 8.0;
                vr += (top.R + bottom.R) / 8.0; vg += (top.G + bottom.G) / 8.0; vb += (top.B + bottom.B) / 8.0;
            }
            Color horizontal = ColorOf(hr, hg, hb), vertical = ColorOf(vr, vg, vb);
            foreach (Bitmap tile in tiles)
            {
                tile.SetPixel(0, offset, horizontal); tile.SetPixel(31, offset, horizontal);
                tile.SetPixel(offset, 0, vertical); tile.SetPixel(offset, 31, vertical);
            }
        }
        Color corner = ColorOf(sharedMean[0], sharedMean[1], sharedMean[2]);
        foreach (Bitmap tile in tiles)
        {
            tile.SetPixel(0, 0, corner); tile.SetPixel(31, 0, corner); tile.SetPixel(0, 31, corner); tile.SetPixel(31, 31, corner);
        }
        for (int a = 0; a < 4; a++) for (int b = 0; b < 4; b++) for (int offset = 0; offset < 32; offset++)
            if (tiles[a].GetPixel(31, offset) != tiles[b].GetPixel(0, offset) || tiles[a].GetPixel(offset, 31) != tiles[b].GetPixel(offset, 0))
                throw new Exception("Ground variants have incompatible edges.");
        string[] paths = { "floor1_ground.png", "floor1_ground_b.png", "floor1_ground_c.png", "floor1_ground_d.png" };
        for (int i = 0; i < 4; i++) tiles[i].Save(Path.Combine(destination, paths[i]), ImageFormat.Png);
        using (var props = Resize(Path.Combine(directory, "props-source.png"), 128, 64))
        {
            for (int i = 0; i < 8; i++)
            {
                int visible = 0;
                for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++)
                    if (props.GetPixel(i % 4 * 32 + x, i / 4 * 32 + y).A > 0) visible++;
                if (visible == 0 || visible == 1024) throw new Exception("Decoration must have a visible sprite and transparent padding.");
            }
            props.Save(Path.Combine(destination, "floor1_decorations.png"), ImageFormat.Png);
            SaveScaled(props, Path.Combine(directory, "decoration-preview.png"), 8);
        }
        using (var preview = new Bitmap(32 * 16, 32 * 10))
        using (var graphics = Graphics.FromImage(preview))
        {
            var random = new Random(52417);
            for (int y = 0; y < 10; y++) for (int x = 0; x < 16; x++) graphics.DrawImageUnscaled(tiles[random.Next(4)], x * 32, y * 32);
            SaveScaled(preview, Path.Combine(directory, "material-mix-preview.png"), 2);
        }
        foreach (Bitmap tile in tiles) tile.Dispose();
    }
}
