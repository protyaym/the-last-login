// Polaroid give-aways for the exhibition (user, 2026-11-14): a game frame made into an instant
// print at true size -- Polaroid 600 / i-Type format, 3.483 x 4.233 in (88.5 x 107.5 mm) card,
// 79 x 79 mm picture, 6 mm top / 4.7 mm side / 22.5 mm bottom border -- at 600 dpi, with the
// film's look (lifted, tinted blacks, creamy highlights, soft focus, uneven development,
// vignette, grain, the dark rim where the frame meets the picture) and a marker caption.
// Compiled by Tools/polaroid.ps1 (Windows PowerShell's Add-Type: C# 5, System.Drawing only).
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

public static class Polaroid
{
    public const int Dpi = 600;
    public const int CardW = 2090, CardH = 2540;          // 3.483 x 4.233 in
    public const int N = 1866;                            // 79 mm picture
    public const int Left = (CardW - N) / 2, Top = 142;   // 4.7 mm sides, 6.0 mm top

    static double Clamp(double v) { return v < 0 ? 0 : v > 1 ? 1 : v; }
    static double Smooth(double a, double b, double x) { double t = Clamp((x - a) / (b - a)); return t * t * (3 - 2 * t); }

    static void Blur(float[] c, int w, int h, double sigma)
    {
        int r = (int)Math.Ceiling(sigma * 3);
        var k = new double[2 * r + 1]; double s = 0;
        for (int i = -r; i <= r; i++) { k[i + r] = Math.Exp(-i * i / (2 * sigma * sigma)); s += k[i + r]; }
        for (int i = 0; i < k.Length; i++) k[i] /= s;
        var tmp = new float[c.Length];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                double a = 0;
                for (int i = -r; i <= r; i++) { int xx = Math.Min(w - 1, Math.Max(0, x + i)); a += k[i + r] * c[y * w + xx]; }
                tmp[y * w + x] = (float)a;
            }
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                double a = 0;
                for (int i = -r; i <= r; i++) { int yy = Math.Min(h - 1, Math.Max(0, y + i)); a += k[i + r] * tmp[yy * w + x]; }
                c[y * w + x] = (float)a;
            }
    }

    /// A smooth random field, -1..1, `cells` across.
    static float[] Field(Random rnd, int w, int h, int cells)
    {
        int g = cells + 2;
        var v = new double[g * g];
        for (int i = 0; i < v.Length; i++) v[i] = rnd.NextDouble() * 2 - 1;
        var f = new float[w * h];
        for (int y = 0; y < h; y++)
        {
            double gy = (double)y / h * cells; int y0 = (int)gy; double ty = gy - y0; ty = ty * ty * (3 - 2 * ty);
            for (int x = 0; x < w; x++)
            {
                double gx = (double)x / w * cells; int x0 = (int)gx; double tx = gx - x0; tx = tx * tx * (3 - 2 * tx);
                double a = v[y0 * g + x0], b = v[y0 * g + x0 + 1], c = v[(y0 + 1) * g + x0], d = v[(y0 + 1) * g + x0 + 1];
                f[y * w + x] = (float)((a + (b - a) * tx) * (1 - ty) + (c + (d - c) * tx) * ty);
            }
        }
        return f;
    }

    static double Gauss(Random r) { double u = 1 - r.NextDouble(), v = r.NextDouble(); return Math.Sqrt(-2 * Math.Log(u)) * Math.Cos(2 * Math.PI * v); }

    static byte[] Bytes(Bitmap b, out int stride)
    {
        var d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
        stride = d.Stride; var a = new byte[stride * b.Height];
        Marshal.Copy(d.Scan0, a, 0, a.Length); b.UnlockBits(d); return a;
    }
    static void Put(Bitmap b, byte[] a)
    {
        var d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb);
        Marshal.Copy(a, 0, d.Scan0, a.Length); b.UnlockBits(d);
    }

    /// The developed picture, N x N, as linear-ish 0..1 sRGB floats.
    static void Develop(string src, int seed, double target, out float[] R, out float[] G, out float[] B, out float[] M)
    {
        var rnd = new Random(seed);
        int n = N * N;
        R = new float[n]; G = new float[n]; B = new float[n]; M = new float[n];
        for (int i = 0; i < n; i++) M[i] = 1f;
        using (var s = new Bitmap(src))
        using (var p = new Bitmap(N, N, PixelFormat.Format24bppRgb))
        {
            using (var g = Graphics.FromImage(p))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                float inset = s.Width * 0.015f;   // a hair inside the render's edge
                g.DrawImage(s, new Rectangle(0, 0, N, N), inset, inset, s.Width - 2 * inset, s.Height - 2 * inset, GraphicsUnit.Pixel);
            }
            int st; var a = Bytes(p, out st);
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    int o = y * st + x * 3, i = y * N + x;
                    B[i] = a[o] / 255f; G[i] = a[o + 1] / 255f; R[i] = a[o + 2] / 255f;
                }
        }
        // exposure for paper: prints read darker than a screen, so the mid-tones come up to `target`
        double mean = 0;
        for (int i = 0; i < n; i++) mean += 0.2126 * R[i] + 0.7152 * G[i] + 0.0722 * B[i];
        mean /= n;
        double gam = Math.Max(0.6, Math.Min(1.0, Math.Log(target) / Math.Log(Math.Max(0.02, mean))));
        // the plastic lens: soft
        Blur(R, N, N, 1.5); Blur(G, N, N, 1.5); Blur(B, N, N, 1.5);
        var dev = Field(rnd, N, N, 3);      // uneven development, brightness
        var tint = Field(rnd, N, N, 2);     // and colour
        var grain = new float[n];
        for (int i = 0; i < n; i++) grain[i] = (float)Gauss(rnd);
        Blur(grain, N, N, 0.8);
        double cx = 0.5 + (rnd.NextDouble() - 0.5) * 0.06, cy = 0.47 + (rnd.NextDouble() - 0.5) * 0.04;
        double rad = 19;   // the window's rounded corners (0.8 mm)
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                int i = y * N + x;
                double r = Math.Pow(R[i], gam), g = Math.Pow(G[i], gam), b = Math.Pow(B[i], gam);
                double l = 0.2126 * r + 0.7152 * g + 0.0722 * b;
                // colour film's muted saturation, a gentle S-curve
                r = l + (r - l) * 0.84; g = l + (g - l) * 0.84; b = l + (b - l) * 0.84;
                r += 0.22 * (r * r * (3 - 2 * r) - r); g += 0.22 * (g * g * (3 - 2 * g) - g); b += 0.22 * (b * b * (3 - 2 * b) - b);
                // lifted, cool-teal blacks; creamy, warm highlights that never reach paper white
                r = 0.060 + Clamp(r) * (0.955 - 0.060);
                g = 0.068 + Clamp(g) * (0.945 - 0.068);
                b = 0.082 + Clamp(b) * (0.900 - 0.082);
                double sh = Math.Pow(1 - l, 3), hi = l * l;
                r += -0.014 * sh + 0.018 * hi; g += 0.010 * sh + 0.008 * hi; b += 0.020 * sh - 0.016 * hi;
                // development
                double k = 1 + 0.035 * dev[i];
                r *= k; g *= k; b *= k;
                r += 0.008 * tint[i]; b -= 0.010 * tint[i];
                // vignette, a little off centre
                double dx = (x + 0.5) / N - cx, dy = (y + 0.5) / N - cy;
                double d = Math.Sqrt(dx * dx + dy * dy) / 0.707;
                double v = 1 - 0.30 * Smooth(0.38, 1.05, d);
                // the dark rim where the frame's mask meets the picture, deeper under the top and left
                double e = Math.Min(Math.Min(x, y), Math.Min(N - 1 - x, N - 1 - y));
                v *= 1 - 0.13 * Math.Exp(-e / 5.0);
                v *= 1 - 0.07 * Math.Exp(-Math.Min(x, y) / 3.0);
                r *= v; g *= v; b *= v;
                // grain, strongest in the mid-tones
                l = 0.2126 * r + 0.7152 * g + 0.0722 * b;
                double a = 0.034 * (0.35 + 2.6 * l * (1 - l)) * grain[i];
                r += a; g += a * 0.96; b += a * 1.06;
                R[i] = (float)Clamp(r); G[i] = (float)Clamp(g); B[i] = (float)Clamp(b);
            }
        // the window's rounded corners: coverage in M
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                double qx = Math.Max(0, Math.Max(rad - x, x - (N - 1 - rad)));
                double qy = Math.Max(0, Math.Max(rad - y, y - (N - 1 - rad)));
                if (qx <= 0 || qy <= 0) continue;
                M[y * N + x] = (float)Clamp(rad + 0.5 - Math.Sqrt(qx * qx + qy * qy));
            }
    }

    /// One polaroid -> png (600 dpi), and a print-ready pdf at its exact size.
    public static void Make(string src, string outBase, string caption, int seed, float angle, double target)
    {
        float[] R, G, B, M;
        Develop(src, seed, target, out R, out G, out B, out M);
        var rnd = new Random(seed * 31 + 7);
        var card = new Bitmap(CardW, CardH, PixelFormat.Format24bppRgb);
        int st; var a = Bytes(card, out st);
        var paper = Field(rnd, CardW, CardH, 4);
        double fr = 246, fg = 244.5, fb = 238.5;   // the frame's off-white
        for (int y = 0; y < CardH; y++)
            for (int x = 0; x < CardW; x++)
            {
                double n = paper[y * CardW + x] * 1.4 + Gauss(rnd) * 0.9;
                double pr = fr + n, pg = fg + n, pb = fb + n * 1.1;
                int px = x - Left, py = y - Top;
                if (px >= 0 && py >= 0 && px < N && py < N)
                {
                    int i = py * N + px;
                    double cov = M[i];
                    pr = pr * (1 - cov) + 255 * R[i] * cov;
                    pg = pg * (1 - cov) + 255 * G[i] * cov;
                    pb = pb * (1 - cov) + 255 * B[i] * cov;
                }
                int o = y * st + x * 3;
                a[o] = (byte)Math.Max(0, Math.Min(255, Math.Round(pb)));
                a[o + 1] = (byte)Math.Max(0, Math.Min(255, Math.Round(pg)));
                a[o + 2] = (byte)Math.Max(0, Math.Min(255, Math.Round(pr)));
            }
        Put(card, a);
        if (!string.IsNullOrEmpty(caption)) Caption(card, caption, angle, rnd);
        card.SetResolution(Dpi, Dpi);
        card.Save(outBase + ".png", ImageFormat.Png);
        Pdf(outBase + ".pdf", card, CardW * 72.0 / Dpi, CardH * 72.0 / Dpi);
        card.Dispose();
    }

    static FontFamily Hand()
    {
        foreach (var f in new InstalledFontCollection().Families)
            if (f.Name == "Ink Free") return f;
        return new FontFamily("Segoe Print");
    }

    /// Felt-tip on the bottom border, a little crooked.
    static void Caption(Bitmap card, string text, float angle, Random rnd)
    {
        using (var g = Graphics.FromImage(card))
        using (var font = new Font(Hand(), 112, FontStyle.Regular, GraphicsUnit.Pixel))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            var size = g.MeasureString(text, font);
            float cx = CardW * 0.5f + (float)(rnd.NextDouble() - 0.5) * 60, cy = Top + N + (CardH - Top - N) * 0.47f;
            g.TranslateTransform(cx, cy);
            g.RotateTransform(angle);
            using (var path = new GraphicsPath())
            {
                path.AddString(text, font.FontFamily, (int)font.Style, font.Size, new PointF(-size.Width / 2, -size.Height / 2), StringFormat.GenericDefault);
                // a soft bleed into the card, then the ink
                using (var bleed = new Pen(Color.FromArgb(40, 30, 32, 58), 5f)) { bleed.LineJoin = LineJoin.Round; g.DrawPath(bleed, path); }
                using (var ink = new SolidBrush(Color.FromArgb(232, 26, 28, 52))) g.FillPath(ink, path);
            }
        }
    }

    /// A one-page pdf whose page is exactly the picture's size (points), the picture as jpeg.
    public static void Pdf(string path, Bitmap bmp, double wPt, double hPt)
    {
        byte[] jpg;
        using (var ms = new MemoryStream())
        {
            var enc = Array.Find(ImageCodecInfo.GetImageEncoders(), c => c.MimeType == "image/jpeg");
            var ps = new EncoderParameters(1); ps.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 95L);
            bmp.Save(ms, enc, ps); jpg = ms.ToArray();
        }
        var ci = CultureInfo.InvariantCulture;
        string W = wPt.ToString("0.###", ci), H = hPt.ToString("0.###", ci);
        string content = "q " + W + " 0 0 " + H + " 0 0 cm /Im0 Do Q";
        using (var f = new FileStream(path, FileMode.Create))
        {
            var offs = new long[6];
            Action<string> w = s => { var b = Encoding.ASCII.GetBytes(s); f.Write(b, 0, b.Length); };
            w("%PDF-1.4\n");
            offs[1] = f.Position; w("1 0 obj\n<< /Type /Catalog /Pages 2 0 R >>\nendobj\n");
            offs[2] = f.Position; w("2 0 obj\n<< /Type /Pages /Kids [3 0 R] /Count 1 >>\nendobj\n");
            offs[3] = f.Position; w("3 0 obj\n<< /Type /Page /Parent 2 0 R /MediaBox [0 0 " + W + " " + H + "] /TrimBox [0 0 " + W + " " + H + "] /Resources << /XObject << /Im0 4 0 R >> >> /Contents 5 0 R >>\nendobj\n");
            offs[4] = f.Position; w("4 0 obj\n<< /Type /XObject /Subtype /Image /Width " + bmp.Width + " /Height " + bmp.Height + " /ColorSpace /DeviceRGB /BitsPerComponent 8 /Filter /DCTDecode /Length " + jpg.Length + " >>\nstream\n");
            f.Write(jpg, 0, jpg.Length); w("\nendstream\nendobj\n");
            offs[5] = f.Position; w("5 0 obj\n<< /Length " + content.Length + " >>\nstream\n" + content + "\nendstream\nendobj\n");
            long xref = f.Position;
            w("xref\n0 6\n0000000000 65535 f \n");
            for (int i = 1; i < 6; i++) w(offs[i].ToString("0000000000") + " 00000 n \n");
            w("trailer\n<< /Size 6 /Root 1 0 R >>\nstartxref\n" + xref + "\n%%EOF\n");
        }
    }

    /// A pdf of several pages, all wPt x hPt, one picture (as jpeg) filling each.
    public static void PdfPages(string path, Bitmap[] pages, double wPt, double hPt)
    {
        var enc = Array.Find(ImageCodecInfo.GetImageEncoders(), c => c.MimeType == "image/jpeg");
        var ps = new EncoderParameters(1); ps.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 95L);
        var ci = CultureInfo.InvariantCulture;
        string W = wPt.ToString("0.###", ci), H = hPt.ToString("0.###", ci);
        string content = "q " + W + " 0 0 " + H + " 0 0 cm /Im0 Do Q";
        int n = pages.Length, objs = 2 + 3 * n;
        var offs = new long[objs + 1];
        using (var f = new FileStream(path, FileMode.Create))
        {
            Action<string> w = s => { var b = Encoding.ASCII.GetBytes(s); f.Write(b, 0, b.Length); };
            w("%PDF-1.4\n");
            offs[1] = f.Position; w("1 0 obj\n<< /Type /Catalog /Pages 2 0 R >>\nendobj\n");
            var kids = new StringBuilder();
            for (int i = 0; i < n; i++) kids.Append((3 + 3 * i) + " 0 R ");
            offs[2] = f.Position; w("2 0 obj\n<< /Type /Pages /Kids [" + kids + "] /Count " + n + " >>\nendobj\n");
            for (int i = 0; i < n; i++)
            {
                byte[] jpg;
                using (var ms = new MemoryStream()) { pages[i].Save(ms, enc, ps); jpg = ms.ToArray(); }
                int pg = 3 + 3 * i, im = pg + 1, ct = pg + 2;
                offs[pg] = f.Position; w(pg + " 0 obj\n<< /Type /Page /Parent 2 0 R /MediaBox [0 0 " + W + " " + H + "] /Resources << /XObject << /Im0 " + im + " 0 R >> >> /Contents " + ct + " 0 R >>\nendobj\n");
                offs[im] = f.Position; w(im + " 0 obj\n<< /Type /XObject /Subtype /Image /Width " + pages[i].Width + " /Height " + pages[i].Height + " /ColorSpace /DeviceRGB /BitsPerComponent 8 /Filter /DCTDecode /Length " + jpg.Length + " >>\nstream\n");
                f.Write(jpg, 0, jpg.Length); w("\nendstream\nendobj\n");
                offs[ct] = f.Position; w(ct + " 0 obj\n<< /Length " + content.Length + " >>\nstream\n" + content + "\nendstream\nendobj\n");
            }
            long xref = f.Position;
            w("xref\n0 " + (objs + 1) + "\n0000000000 65535 f \n");
            for (int i = 1; i <= objs; i++) w(offs[i].ToString("0000000000") + " 00000 n \n");
            w("trailer\n<< /Size " + (objs + 1) + " /Root 1 0 R >>\nstartxref\n" + xref + "\n%%EOF\n");
        }
    }

    static int Mm(double mm, int dpi) { return (int)Math.Round(mm / 25.4 * dpi); }

    /// A3 portrait at 300 dpi: 10 cards (6 upright over 4 lying), 2 mm apart on a light grey
    /// ground so every card edge shows, crop marks in the margins, a 100 mm check line.
    public static void SheetA3(string[] cards, int[] order, string outBase)
    {
        const int dpi = 300;
        double cw = 88.468, ch = 107.518, gap = 2.0, pw = 297, ph = 420;
        int W = Mm(pw, dpi), H = Mm(ph, dpi);
        double topW = 3 * cw + 2 * gap, botW = 2 * ch + gap, tot = 2 * ch + 2 * cw + 3 * gap;
        double x0 = (pw - topW) / 2, xb = (pw - botW) / 2, y0 = (ph - tot) / 2;
        using (var sheet = new Bitmap(W, H, PixelFormat.Format24bppRgb))
        using (var g = Graphics.FromImage(sheet))
        {
            g.Clear(Color.White);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            using (var grey = new SolidBrush(Color.FromArgb(214, 214, 214)))
                g.FillRectangle(grey, Mm(x0 - gap, dpi), Mm(y0 - gap, dpi), Mm(topW + 2 * gap, dpi), Mm(2 * ch + 2 * gap, dpi) + 1);
            using (var grey = new SolidBrush(Color.FromArgb(214, 214, 214)))
                g.FillRectangle(grey, Mm(xb - gap, dpi), Mm(y0 + 2 * ch + gap, dpi), Mm(botW + 2 * gap, dpi), Mm(2 * cw + 3 * gap, dpi));
            int k = 0;
            var xs = new System.Collections.Generic.List<double>();
            var xsb = new System.Collections.Generic.List<double>();
            var ys = new System.Collections.Generic.List<double>();
            for (int row = 0; row < 2; row++)
                for (int col = 0; col < 3; col++)
                {
                    double x = x0 + col * (cw + gap), y = y0 + row * (ch + gap);
                    using (var c = new Bitmap(cards[order[k++]]))
                        g.DrawImage(c, new Rectangle(Mm(x, dpi), Mm(y, dpi), Mm(x + cw, dpi) - Mm(x, dpi), Mm(y + ch, dpi) - Mm(y, dpi)));
                    xs.Add(x); xs.Add(x + cw); ys.Add(y); ys.Add(y + ch);
                }
            double yb = y0 + 2 * (ch + gap);
            for (int row = 0; row < 2; row++)
                for (int col = 0; col < 2; col++)
                {
                    double x = xb + col * (ch + gap), y = yb + row * (cw + gap);
                    using (var c = new Bitmap(cards[order[k++]]))
                    {
                        c.RotateFlip(row == 0 ? RotateFlipType.Rotate270FlipNone : RotateFlipType.Rotate90FlipNone);
                        g.DrawImage(c, new Rectangle(Mm(x, dpi), Mm(y, dpi), Mm(x + ch, dpi) - Mm(x, dpi), Mm(y + cw, dpi) - Mm(y, dpi)));
                    }
                    xsb.Add(x); xsb.Add(x + ch); ys.Add(y); ys.Add(y + cw);
                }
            using (var pen = new Pen(Color.Black, 2f))
            {
                double end = y0 + tot;
                foreach (var x in xs) g.DrawLine(pen, Mm(x, dpi), Mm(3, dpi), Mm(x, dpi), Mm(y0 - gap - 1, dpi));
                foreach (var x in xsb) g.DrawLine(pen, Mm(x, dpi), Mm(end + gap + 1, dpi), Mm(x, dpi), Mm(ph - 3, dpi));
                foreach (var y in ys)
                {
                    g.DrawLine(pen, Mm(3, dpi), Mm(y, dpi), Mm(Math.Min(x0, xb) - gap - 1, dpi), Mm(y, dpi));
                    g.DrawLine(pen, Mm(pw - Math.Min(x0, xb) + gap + 1, dpi), Mm(y, dpi), Mm(pw - 3, dpi), Mm(y, dpi));
                }
                // the check line: 100 mm at actual size
                double lx = 152.5, ly = ph - 5.5;
                g.DrawLine(pen, Mm(lx, dpi), Mm(ly, dpi), Mm(lx + 100, dpi), Mm(ly, dpi));
                g.DrawLine(pen, Mm(lx, dpi), Mm(ly - 1.2, dpi), Mm(lx, dpi), Mm(ly + 1.2, dpi));
                g.DrawLine(pen, Mm(lx + 100, dpi), Mm(ly - 1.2, dpi), Mm(lx + 100, dpi), Mm(ly + 1.2, dpi));
                using (var f = new Font("Arial", 18, GraphicsUnit.Pixel))
                    g.DrawString("print at 100% (actual size) - this line must measure 100 mm", f, Brushes.Black, Mm(lx + 2, dpi), Mm(ly - 3.6, dpi));
            }
            sheet.SetResolution(dpi, dpi);
            sheet.Save(outBase + ".png", ImageFormat.Png);
            Pdf(outBase + ".pdf", sheet, pw / 25.4 * 72, ph / 25.4 * 72);
        }
    }
}
