param([string]$InPath, [string]$OutFg, [string]$OutSplash)
Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @"
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
public static class IconMaker {
    static Bitmap Resize(Image b, int n) {
        var o = new Bitmap(n, n, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(o)) {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.SmoothingMode = SmoothingMode.HighQuality;
            using (var ia = new ImageAttributes()) {
                ia.SetWrapMode(WrapMode.TileFlipXY);
                g.DrawImage(b, new Rectangle(0, 0, n, n), 0, 0, b.Width, b.Height, GraphicsUnit.Pixel, ia);
            }
        }
        return o;
    }
    public static void Run(string inPath, string outFg, string outSplash, int cx, int cy, int size) {
        using (var src = new Bitmap(inPath)) {
            int w = src.Width, h = src.Height;
            int ox = cx - size / 2, oy = cy - size / 2;
            // Extended canvas: pixels outside the source repeat the nearest edge pixel
            using (var ext = new Bitmap(size, size, PixelFormat.Format32bppArgb)) {
                for (int y = 0; y < size; y++) {
                    int sy = Math.Min(Math.Max(y + oy, 0), h - 1);
                    for (int x = 0; x < size; x++) {
                        int sx = Math.Min(Math.Max(x + ox, 0), w - 1);
                        ext.SetPixel(x, y, src.GetPixel(sx, sy));
                    }
                }
                using (var fg = Resize(ext, 1024)) fg.Save(outFg, ImageFormat.Png);

                int crop = size * 2 / 3, c0 = (size - crop) / 2;
                using (var cb = ext.Clone(new Rectangle(c0, c0, crop, crop), ext.PixelFormat))
                using (var sq = Resize(cb, 1024))
                using (var sp = new Bitmap(1024, 1024, PixelFormat.Format32bppArgb)) {
                    using (var g = Graphics.FromImage(sp))
                    using (var tb = new TextureBrush(sq)) {
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        g.Clear(Color.Transparent);
                        g.FillEllipse(tb, 0, 0, 1023, 1023);
                    }
                    sp.Save(outSplash, ImageFormat.Png);
                }
            }
        }
    }
}
"@
[IconMaker]::Run($InPath, $OutFg, $OutSplash, 457, 685, 1444)
"done"
