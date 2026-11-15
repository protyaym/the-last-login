// Pages for the exhibition Gazette from microfilm scans (user, 2026-11-14: the Bonham Daily
// Favorite of Thursday, January 14, 1993, as pages 2-4). Finds a page's paper inside the scan's
// dark border, crops it, stretches its tones (the film's grey paper to the Gazette's newsprint,
// its grey ink to newspaper black), and enlarges it smoothly to the print size at 300 dpi.
// Compiled by Windows PowerShell's Add-Type (C# 5, System.Drawing).
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

public static class ScanPage
{
    static float[] Grey(Bitmap b)
    {
        var d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
        var a = new byte[d.Stride * b.Height]; Marshal.Copy(d.Scan0, a, 0, a.Length); b.UnlockBits(d);
        var g = new float[b.Width * b.Height];
        for (int y = 0; y < b.Height; y++)
            for (int x = 0; x < b.Width; x++)
            {
                int o = y * d.Stride + x * 3;
                g[y * b.Width + x] = (0.0722f * a[o] + 0.7152f * a[o + 1] + 0.2126f * a[o + 2]) / 255f;
            }
        return g;
    }

    /// The paper's box inside [x0, x1): the first and last rows / columns whose mean is light.
    public static string Bounds(string src, int x0, int x1, double light)
    {
        using (var b = new Bitmap(src))
        {
            var g = Grey(b); int W = b.Width, H = b.Height;
            Func<int, double> col = x => { double s = 0; for (int y = 0; y < H; y++) s += g[y * W + x]; return s / H; };
            Func<int, double> row = y => { double s = 0; for (int x = x0; x < x1; x++) s += g[y * W + x]; return s / (x1 - x0); };
            int l = x0; while (l < x1 && col(l) < light) l++;
            int r = x1 - 1; while (r > l && col(r) < light) r--;
            int t = 0; while (t < H && row(t) < light) t++;
            int bo = H - 1; while (bo > t && row(bo) < light) bo--;
            return l + "," + t + "," + (r - l + 1) + "," + (bo - t + 1);
        }
    }

    /// Crop (px), tone-map and enlarge to wmm x hmm at dpi. paper / ink: the newsprint and ink
    /// colours; white / black: the scan's paper and ink greys (0..1) that map onto them.
    public static void Make(string src, string dst, int cx, int cy, int cw, int ch, double wmm, double hmm, int dpi,
                            double white, double black, int pr, int pg, int pb, int ir, int ig, int ib)
    {
        int W = (int)Math.Round(wmm / 25.4 * dpi), H = (int)Math.Round(hmm / 25.4 * dpi);
        using (var s = new Bitmap(src))
        using (var big = new Bitmap(W, H, PixelFormat.Format24bppRgb))
        {
            using (var g = Graphics.FromImage(big))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                using (var ia = new ImageAttributes())
                {
                    ia.SetWrapMode(WrapMode.TileFlipXY);   // no dark fringe at the edges
                    g.DrawImage(s, new Rectangle(0, 0, W, H), cx, cy, cw, ch, GraphicsUnit.Pixel, ia);
                }
            }
            var d = big.LockBits(new Rectangle(0, 0, W, H), ImageLockMode.ReadWrite, PixelFormat.Format24bppRgb);
            var a = new byte[d.Stride * H]; Marshal.Copy(d.Scan0, a, 0, a.Length);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int o = y * d.Stride + x * 3;
                    double l = (0.0722 * a[o] + 0.7152 * a[o + 1] + 0.2126 * a[o + 2]) / 255.0;
                    double t = Math.Max(0, Math.Min(1, (l - black) / (white - black)));
                    t = Math.Pow(t, 1.15);   // a touch more ink in the mid-greys (type reads blacker)
                    a[o] = (byte)(ib + (pb - ib) * t); a[o + 1] = (byte)(ig + (pg - ig) * t); a[o + 2] = (byte)(ir + (pr - ir) * t);
                }
            Marshal.Copy(a, 0, d.Scan0, a.Length); big.UnlockBits(d);
            big.SetResolution(dpi, dpi);
            big.Save(dst, ImageFormat.Png);
        }
    }

    /// The scan's paper and ink greys: the 92nd and 3rd percentiles of the crop.
    public static string Levels(string src, int cx, int cy, int cw, int ch)
    {
        using (var b = new Bitmap(src))
        {
            var g = Grey(b); var v = new float[cw * ch]; int k = 0;
            for (int y = cy; y < cy + ch; y++) for (int x = cx; x < cx + cw; x++) v[k++] = g[y * b.Width + x];
            Array.Sort(v);
            return v[(int)(v.Length * 0.92)].ToString("0.000") + "," + v[(int)(v.Length * 0.03)].ToString("0.000");
        }
    }
}
