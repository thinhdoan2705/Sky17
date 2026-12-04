// Image helpers for branding/generate.ps1 (compiled with Add-Type, System.Drawing, Windows PowerShell 5.1).
// The supplied artwork is RGB with a light background and rounded corners baked in. Web pages need transparent
// corners / background, and Android adaptive icons need a full-bleed square (the launcher applies its own mask).
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

public static class BrandTool
{
    sealed class Px
    {
        public int W, H; public byte[] D; // BGRA
        public Px(int w, int h) { W = w; H = h; D = new byte[w * h * 4]; }
        public static Px Load(string path)
        {
            using (var src = new Bitmap(path))
            using (var bmp = new Bitmap(src.Width, src.Height, PixelFormat.Format32bppArgb))
            {
                using (var g = Graphics.FromImage(bmp)) g.DrawImage(src, 0, 0, src.Width, src.Height);
                var p = new Px(bmp.Width, bmp.Height);
                var bd = bmp.LockBits(new Rectangle(0, 0, p.W, p.H), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                for (int y = 0; y < p.H; y++) Marshal.Copy(bd.Scan0 + y * bd.Stride, p.D, y * p.W * 4, p.W * 4);
                bmp.UnlockBits(bd);
                return p;
            }
        }
        public Bitmap ToBitmap()
        {
            var bmp = new Bitmap(W, H, PixelFormat.Format32bppArgb);
            var bd = bmp.LockBits(new Rectangle(0, 0, W, H), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            for (int y = 0; y < H; y++) Marshal.Copy(D, y * W * 4, bd.Scan0 + y * bd.Stride, W * 4);
            bmp.UnlockBits(bd);
            return bmp;
        }
        public int I(int x, int y) { return (y * W + x) * 4; }
        public int Dist(int x, int y, byte r, byte g, byte b)
        {
            int i = I(x, y);
            return Math.Abs(D[i + 2] - r) + Math.Abs(D[i + 1] - g) + Math.Abs(D[i] - b);
        }
    }

    /// <summary>Finds the rounded square inside an icon: margin s (px from the edge) and corner radius r.</summary>
    static void FindShape(Px p, out double s, out double r)
    {
        int i0 = p.I(1, 1); byte br = p.D[i0 + 2], bg = p.D[i0 + 1], bb = p.D[i0];
        int mid = p.W / 2, top = 0;
        while (top < p.H / 2 && p.Dist(mid, top, br, bg, bb) < 40) top++;
        int k = 0;
        while (k < p.W / 2 && p.Dist(k, k, br, bg, bb) < 40) k++;
        s = top;
        // On the diagonal the arc is hit at s + r(1 - 1/sqrt2).
        r = Math.Max(1, (k - s) / (1 - 1 / Math.Sqrt(2)));
    }

    /// <summary>Signed distance-ish coverage of the rounded square at (x, y): 1 inside, 0 outside, soft 1.5px edge.</summary>
    static double Coverage(double x, double y, double s, double size, double r)
    {
        double lo = s + r, hi = size - s - r;
        double cx = Math.Max(lo, Math.Min(hi, x)), cy = Math.Max(lo, Math.Min(hi, y));
        double dx = x - cx, dy = y - cy;
        double d = Math.Sqrt(dx * dx + dy * dy) - r; // <0 inside
        if (x < s || y < s || x > size - s || y > size - s) d = Math.Max(d, Math.Max(Math.Max(s - x, s - y), Math.Max(x - (size - s), y - (size - s))));
        return Math.Max(0, Math.Min(1, 0.5 - d / 1.5));
    }

    /// <summary>Icon with transparent corners (for web pages), cropped to the rounded square, resized to <paramref name="outSize"/>.</summary>
    public static void IconTransparent(string src, string dst, int outSize)
    {
        var p = Px.Load(src); double s, r; FindShape(p, out s, out r);
        double trim = p.W * 0.006; s += trim; r = Math.Max(4, r - trim); // drop the light anti-aliased rim
        for (int y = 0; y < p.H; y++)
            for (int x = 0; x < p.W; x++)
                p.D[p.I(x, y) + 3] = (byte)Math.Round(255 * Coverage(x + .5, y + .5, s, p.W, r));
        int crop = (int)Math.Round(s);
        Save(p, new Rectangle(crop, crop, p.W - 2 * crop, p.H - 2 * crop), dst, outSize, outSize, 0, 0, outSize);
    }

    /// <summary>Full-bleed square: pixels outside the rounded corners take the colour of the nearest pixel inside.</summary>
    static Px FullBleed(string src, out int crop)
    {
        var p = Px.Load(src); double s0, r0; FindShape(p, out s0, out r0);
        // The artwork's edge is anti-aliased and has a soft shadow: rebuild a band of `inset` px from deeper inside.
        double inset = p.W * 0.014, s = s0 + inset, r = Math.Max(4, r0 - inset);
        double lo = s + r, hi = p.W - s - r, rin = r - 2;
        var o = new Px(p.W, p.H);
        Buffer.BlockCopy(p.D, 0, o.D, 0, p.D.Length);
        for (int y = 0; y < p.H; y++)
            for (int x = 0; x < p.W; x++)
            {
                if (Coverage(x + .5, y + .5, s, p.W, r) >= 1) continue;
                double cx = Math.Max(lo, Math.Min(hi, x)), cy = Math.Max(lo, Math.Min(hi, y));
                double dx = x - cx, dy = y - cy, len = Math.Sqrt(dx * dx + dy * dy);
                double nx = x, ny = y;
                if (len > rin) { nx = cx + dx / len * rin; ny = cy + dy / len * rin; }
                nx = Math.Max(s + 2, Math.Min(p.W - s - 3, nx)); ny = Math.Max(s + 2, Math.Min(p.H - s - 3, ny));
                int si = p.I((int)nx, (int)ny), di = o.I(x, y);
                o.D[di] = p.D[si]; o.D[di + 1] = p.D[si + 1]; o.D[di + 2] = p.D[si + 2]; o.D[di + 3] = 255;
            }
        crop = (int)Math.Round(s0);
        return o;
    }

    /// <summary>Full-bleed square icon (e.g. apple-touch-icon: iOS rounds it itself).</summary>
    public static void IconSquare(string src, string dst, int outSize)
    {
        int crop; var o = FullBleed(src, out crop);
        Save(o, new Rectangle(crop, crop, o.W - 2 * crop, o.H - 2 * crop), dst, outSize, outSize, 0, 0, outSize);
    }

    /// <summary>iOS app icon: full-bleed, opaque (the App Store rejects an alpha channel), the system applies the mask.</summary>
    public static void IconSquareOpaque(string src, string dst, int outSize)
    {
        int crop; var o = FullBleed(src, out crop);
        using (var full = o.ToBitmap())
        using (var outBmp = new Bitmap(outSize, outSize, PixelFormat.Format24bppRgb))
        using (var g = Graphics.FromImage(outBmp))
        using (var ia = new ImageAttributes())
        {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            ia.SetWrapMode(WrapMode.TileFlipXY);
            g.DrawImage(full, new Rectangle(0, 0, outSize, outSize), crop, crop, o.W - 2 * crop, o.H - 2 * crop, GraphicsUnit.Pixel, ia);
            outBmp.Save(dst, ImageFormat.Png);
        }
    }

    /// <summary>
    /// Android adaptive-icon foreground (canvas 108dp = <paramref name="canvas"/> px). The full-bleed artwork fills
    /// <paramref name="artDp"/> dp in the centre; the launcher mask shows the central 72dp in its own shape.
    /// </summary>
    public static void AdaptiveForeground(string src, string dst, int canvas, double artDp)
    {
        int crop; var o = FullBleed(src, out crop);
        int art = (int)Math.Round(canvas * artDp / 108.0), off = (canvas - art) / 2;
        var rect = new Rectangle(crop, crop, o.W - 2 * crop, o.H - 2 * crop);
        using (var full = o.ToBitmap())
        using (var outBmp = new Bitmap(canvas, canvas, PixelFormat.Format32bppArgb))
        using (var g = Graphics.FromImage(outBmp))
        using (var ia = new ImageAttributes())
        {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            ia.SetWrapMode(WrapMode.TileFlipXY);
            g.DrawImage(full, new Rectangle(off, off, art, art), rect.X, rect.Y, rect.Width, rect.Height, GraphicsUnit.Pixel, ia);
            // Around the artwork: extend its edge pixels outwards, so whatever the mask shows continues the gradient.
            int lo = off + 1, hi = off + art - 2;
            for (int y = 0; y < canvas; y++)
                for (int x = 0; x < canvas; x++)
                {
                    if (x >= off && x < off + art && y >= off && y < off + art) continue;
                    outBmp.SetPixel(x, y, outBmp.GetPixel(Math.Max(lo, Math.Min(hi, x)), Math.Max(lo, Math.Min(hi, y))));
                }
            outBmp.Save(dst, ImageFormat.Png);
        }
    }

    /// <summary>
    /// Wordmark on a transparent background, cropped to the ink. dark=true recolours the neutral (grey) lettering
    /// for dark backgrounds; the orange stays.
    /// </summary>
    public static void Logo(string src, string dst, int outHeight, bool dark)
    {
        var p = Px.Load(src);
        const double inkWhiteness = 0.2; // darkest ink (orange B=53, grey 51) ≈ 0.2 white
        int minX = p.W, minY = p.H, maxX = 0, maxY = 0;
        for (int y = 0; y < p.H; y++)
            for (int x = 0; x < p.W; x++)
            {
                int i = p.I(x, y);
                double b = p.D[i], g = p.D[i + 1], r = p.D[i + 2];
                double w = Math.Min(r, Math.Min(g, b)) / 255.0;
                double a = Math.Max(0, Math.Min(1, (1 - w) / (1 - inkWhiteness)));
                if (a < 0.02) { p.D[i] = p.D[i + 1] = p.D[i + 2] = p.D[i + 3] = 0; continue; }
                // un-blend from white
                double ur = (r - (1 - a) * 255) / a, ug = (g - (1 - a) * 255) / a, ub = (b - (1 - a) * 255) / a;
                ur = Clamp(ur); ug = Clamp(ug); ub = Clamp(ub);
                if (dark && Math.Max(ur, Math.Max(ug, ub)) - Math.Min(ur, Math.Min(ug, ub)) < 45) { ur = 242; ug = 242; ub = 247; }
                p.D[i] = (byte)ub; p.D[i + 1] = (byte)ug; p.D[i + 2] = (byte)ur; p.D[i + 3] = (byte)Math.Round(a * 255);
                if (a > 0.1) { minX = Math.Min(minX, x); maxX = Math.Max(maxX, x); minY = Math.Min(minY, y); maxY = Math.Max(maxY, y); }
            }
        int pad = 6;
        var rect = Rectangle.FromLTRB(Math.Max(0, minX - pad), Math.Max(0, minY - pad), Math.Min(p.W, maxX + pad), Math.Min(p.H, maxY + pad));
        int outW = (int)Math.Round(rect.Width * (double)outHeight / rect.Height);
        Save(p, rect, dst, outW, outHeight, 0, 0, -1);
    }

    static double Clamp(double v) { return v < 0 ? 0 : v > 255 ? 255 : v; }

    static void Save(Px p, Rectangle srcRect, string dst, int w, int h, int x, int y, int size)
    {
        using (var full = p.ToBitmap())
        using (var outBmp = new Bitmap(w, h, PixelFormat.Format32bppArgb))
        using (var g = Graphics.FromImage(outBmp))
        {
            g.Clear(Color.Transparent);
            g.CompositingQuality = CompositingQuality.HighQuality;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.SmoothingMode = SmoothingMode.HighQuality;
            using (var ia = new ImageAttributes())
            {
                ia.SetWrapMode(WrapMode.TileFlipXY);
                var dest = size < 0 ? new Rectangle(0, 0, w, h) : new Rectangle(x, y, size, size);
                g.DrawImage(full, dest, srcRect.X, srcRect.Y, srcRect.Width, srcRect.Height, GraphicsUnit.Pixel, ia);
            }
            outBmp.Save(dst, ImageFormat.Png);
        }
    }
}
