// Newspaper halftones for the exhibition's printed Gazette (user, 2026-11-14): a photo cropped to
// its slot, greyed and given a 1990s newsprint tone curve, then screened into round black dots
// (85 lpi at 45 deg, as a small daily ran its photos) at 600 dpi for the slot's size in mm. The
// paper is left transparent so the page's newsprint tint shows through; the ink is a soft black.
// Compiled by Print/Newspaper/build scripts (Windows PowerShell Add-Type: C# 5, System.Drawing).
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

public static class Halftone
{
    /// crop: fractions of the source (x, y, w, h); out: slot size in mm. lift: brightens the
    /// mid-tones (newsprint's dot gain darkens them on press), contrast around the middle.
    public static void Make(string src, string dst, double cx, double cy, double cw, double ch,
                            double wmm, double hmm, int dpi, double lpi, double lift, double contrast)
    {
        int W = (int)Math.Round(wmm / 25.4 * dpi), H = (int)Math.Round(hmm / 25.4 * dpi);
        double cell = dpi / lpi;
        // the picture smoothed to a little finer than the screen: a dot shows the tone of its cell
        int sw = Math.Max(8, (int)(W / cell * 2.2)), sh = Math.Max(8, (int)(H / cell * 2.2));
        var tone = new double[sw * sh];
        using (var s = new Bitmap(src))
        using (var small = new Bitmap(sw, sh, PixelFormat.Format24bppRgb))
        {
            using (var g = Graphics.FromImage(small))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.DrawImage(s, new Rectangle(0, 0, sw, sh), (float)(cx * s.Width), (float)(cy * s.Height), (float)(cw * s.Width), (float)(ch * s.Height), GraphicsUnit.Pixel);
            }
            var d = small.LockBits(new Rectangle(0, 0, sw, sh), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
            var a = new byte[d.Stride * sh];
            Marshal.Copy(d.Scan0, a, 0, a.Length); small.UnlockBits(d);
            for (int y = 0; y < sh; y++)
                for (int x = 0; x < sw; x++)
                {
                    int o = y * d.Stride + x * 3;
                    double l = (0.0722 * a[o] + 0.7152 * a[o + 1] + 0.2126 * a[o + 2]) / 255.0;
                    l = Math.Pow(l, 1.0 / lift);
                    l = 0.5 + (l - 0.5) * contrast;
                    // newsprint never gets a solid black or a clean white
                    double ink = 1 - l;
                    tone[y * sw + x] = Math.Max(0.04, Math.Min(0.9, ink));
                }
        }
        var outB = new Bitmap(W, H, PixelFormat.Format32bppArgb);
        outB.SetResolution(dpi, dpi);
        var od = outB.LockBits(new Rectangle(0, 0, W, H), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        var px = new byte[od.Stride * H];
        double ang = Math.PI / 4, ca = Math.Cos(ang), sa = Math.Sin(ang);
        double aa = 0.9 / cell;   // anti-aliasing width, in spot-function units
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                // the tone here (bilinear in the smoothed picture)
                double fx = (x + 0.5) / W * sw - 0.5, fy = (y + 0.5) / H * sh - 0.5;
                int x0 = (int)Math.Floor(fx), y0 = (int)Math.Floor(fy);
                double tx = fx - x0, ty = fy - y0;
                int xa = Math.Max(0, Math.Min(sw - 1, x0)), xb = Math.Max(0, Math.Min(sw - 1, x0 + 1));
                int ya = Math.Max(0, Math.Min(sh - 1, y0)), yb = Math.Max(0, Math.Min(sh - 1, y0 + 1));
                double t = (tone[ya * sw + xa] * (1 - tx) + tone[ya * sw + xb] * tx) * (1 - ty) + (tone[yb * sw + xa] * (1 - tx) + tone[yb * sw + xb] * tx) * ty;
                // the screen: a round-dot spot function on a 45-degree grid
                double u = (x * ca + y * sa) / cell, v = (-x * sa + y * ca) / cell;
                double spot = 0.5 + 0.25 * (Math.Cos(2 * Math.PI * u) + Math.Cos(2 * Math.PI * v));
                double cov = Math.Max(0, Math.Min(1, (t - (1 - spot)) / aa + 0.5));
                int o = y * od.Stride + x * 4;
                px[o] = 30; px[o + 1] = 28; px[o + 2] = 28; px[o + 3] = (byte)(cov * 240);
            }
        Marshal.Copy(px, 0, od.Scan0, px.Length);
        outB.UnlockBits(od);
        outB.Save(dst, ImageFormat.Png);
        outB.Dispose();
    }
}
