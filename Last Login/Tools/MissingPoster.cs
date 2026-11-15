// The exhibition's MISSING poster for Ren (user, 2026-11-14): A3 at 300 dpi, "realistic but old".
// A flyer the family made in July 1992 -- typed up, Ren's photo run through an office copier, ten
// tear-off phone tabs -- copied by the hundred, pinned up and left there: yellowed, sun-faded
// unevenly, folded in three (it was handed out), taped at the top, pinned, rust round the pins,
// foxing, a water stain, the copier's toner specks and edge shadow. Wording after the game's flyer
// (Tools/prints.py missing_flyer), its date the game's canon (the night of July 13).
// Compiled with Tools/Polaroid.cs (its Pdf) by Tools/missing_poster.ps1. C# 5, System.Drawing.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;

public static class MissingPoster
{
    const int Dpi = 300;
    const double PW = 297, PH = 420;
    static float P(double mm) { return (float)(mm / 25.4 * Dpi); }
    static int W = (int)Math.Round(P(PW)), H = (int)Math.Round(P(PH));

    static double Clamp(double v) { return v < 0 ? 0 : v > 1 ? 1 : v; }
    static double Smooth(double a, double b, double x) { double t = Clamp((x - a) / (b - a)); return t * t * (3 - 2 * t); }
    static double Gauss(Random r) { double u = 1 - r.NextDouble(), v = r.NextDouble(); return Math.Sqrt(-2 * Math.Log(u)) * Math.Cos(2 * Math.PI * v); }

    static float[] Field(Random rnd, int w, int h, int cells)
    {
        int g = cells + 2; var v = new double[g * g];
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

    static void Blur(float[] c, int w, int h, double sigma)
    {
        int r = Math.Max(1, (int)Math.Ceiling(sigma * 3));
        var k = new double[2 * r + 1]; double s = 0;
        for (int i = -r; i <= r; i++) { k[i + r] = Math.Exp(-i * i / (2 * sigma * sigma)); s += k[i + r]; }
        for (int i = 0; i < k.Length; i++) k[i] /= s;
        var t = new float[c.Length];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                double a = 0; for (int i = -r; i <= r; i++) { int xx = x + i; if (xx < 0) xx = 0; else if (xx >= w) xx = w - 1; a += k[i + r] * c[y * w + xx]; }
                t[y * w + x] = (float)a;
            }
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                double a = 0; for (int i = -r; i <= r; i++) { int yy = y + i; if (yy < 0) yy = 0; else if (yy >= h) yy = h - 1; a += k[i + r] * t[yy * w + x]; }
                c[y * w + x] = (float)a;
            }
    }

    static float[] Grey(Bitmap b, out int w, out int h)
    {
        w = b.Width; h = b.Height;
        var d = b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
        var a = new byte[d.Stride * h]; Marshal.Copy(d.Scan0, a, 0, a.Length); b.UnlockBits(d);
        var g = new float[w * h];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { int o = y * d.Stride + x * 3; g[y * w + x] = (0.0722f * a[o] + 0.7152f * a[o + 1] + 0.2126f * a[o + 2]) / 255f; }
        return g;
    }

    static void Centre(Graphics g, string s, string face, float px, FontStyle st, float cy)
    {
        using (var f = new Font(face, px, st, GraphicsUnit.Pixel))
        {
            var sz = g.MeasureString(s, f, 100000, StringFormat.GenericTypographic);
            g.DrawString(s, f, Brushes.Black, W / 2f - sz.Width / 2f, cy - sz.Height / 2f, StringFormat.GenericTypographic);
        }
    }

    /// Fits a line to a width: returns the pixel size.
    static float FitSize(Graphics g, string s, string face, FontStyle st, float width)
    {
        using (var f = new Font(face, 100, st, GraphicsUnit.Pixel))
            return 100 * width / g.MeasureString(s, f, 100000, StringFormat.GenericTypographic).Width;
    }

    public static void Make(string renPhoto, string outBase)
    {
        var rnd = new Random(1992);
        // ------------------------------------------------ 1. the master, as typed up: black on white
        var master = new Bitmap(W, H, PixelFormat.Format24bppRgb);
        using (var g = Graphics.FromImage(master))
        {
            g.Clear(Color.White);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            // the copier fed it a hair crooked
            g.TranslateTransform(W / 2f, H / 2f); g.RotateTransform(-0.45f); g.TranslateTransform(-W / 2f, -H / 2f);

            float big = FitSize(g, "MISSING", "Impact", FontStyle.Regular, P(262));
            Centre(g, "MISSING", "Impact", big, FontStyle.Regular, P(48));
            g.FillRectangle(Brushes.Black, P(18), P(83), P(261), P(2.2));

            // Ren's photo, through an office copier: blocked blacks, blown highlights, grain
            float phW = P(128), phH = P(150), phX = W / 2f - phW / 2f, phY = P(92);
            using (var src = new Bitmap(renPhoto))
            using (var crop = new Bitmap((int)phW, (int)phH, PixelFormat.Format24bppRgb))
            {
                using (var cg = Graphics.FromImage(crop))
                {
                    cg.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    cg.DrawImage(src, new Rectangle(0, 0, crop.Width, crop.Height), 0.07f * src.Width, 0.27f * src.Height, 0.86f * src.Width, 0.86f * src.Width * phH / phW, GraphicsUnit.Pixel);
                }
                int cw, ch; var t = Grey(crop, out cw, out ch);
                var n = new float[t.Length]; for (int i = 0; i < n.Length; i++) n[i] = (float)Gauss(rnd);
                Blur(n, cw, ch, 1.1);
                for (int i = 0; i < t.Length; i++)
                {
                    double v = Clamp((t[i] - 0.16) / (0.86 - 0.16));
                    v = Math.Pow(v, 1.15) + n[i] * 0.09;
                    v = 0.5 * v + 0.5 * Smooth(0.18, 0.88, v);   // the copier's hard curve, not too hard
                    t[i] = (float)Clamp(v);
                }
                var d = crop.LockBits(new Rectangle(0, 0, cw, ch), ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb);
                var a = new byte[d.Stride * ch];
                for (int y = 0; y < ch; y++) for (int x = 0; x < cw; x++) { int o = y * d.Stride + x * 3; byte b = (byte)(t[y * cw + x] * 255); a[o] = a[o + 1] = a[o + 2] = b; }
                Marshal.Copy(a, 0, d.Scan0, a.Length); crop.UnlockBits(d);
                g.DrawImage(crop, phX, phY, phW, phH);
            }
            using (var pen = new Pen(Color.Black, P(0.8))) g.DrawRectangle(pen, phX, phY, phW, phH);

            float nameSize = FitSize(g, "REN SATO", "Arial Black", FontStyle.Regular, P(176));
            Centre(g, "REN SATO", "Arial Black", nameSize, FontStyle.Regular, P(262));
            Centre(g, "AGE 16", "Arial", P(14), FontStyle.Bold, P(283));

            // the description, two columns
            string[] l = { "DATE OF BIRTH:", "HEIGHT:", "WEIGHT:", "HAIR:", "EYES:" };
            string[] r = { "April 9, 1976", "5 ft. 8 in.", "130 lbs.", "Black", "Brown" };
            using (var fb = new Font("Arial", P(5.6), FontStyle.Bold, GraphicsUnit.Pixel))
            using (var fr = new Font("Arial", P(5.6), FontStyle.Regular, GraphicsUnit.Pixel))
                for (int i = 0; i < l.Length; i++)
                {
                    float y = P(294 + i * 7.2);
                    var sz = g.MeasureString(l[i], fb, 100000, StringFormat.GenericTypographic);
                    g.DrawString(l[i], fb, Brushes.Black, P(146) - sz.Width, y, StringFormat.GenericTypographic);
                    g.DrawString(r[i], fr, Brushes.Black, P(151), y, StringFormat.GenericTypographic);
                }
            Centre(g, "LAST SEEN THE NIGHT OF JULY 13, 1992,", "Arial", P(6.4), FontStyle.Bold, P(337));
            Centre(g, "AT HIS HOME ON ALDER STREET, ALDER", "Arial", P(6.4), FontStyle.Bold, P(345));
            Centre(g, "Believed runaway. Last seen wearing a white T-shirt and blue jeans.", "Arial", P(5.2), FontStyle.Regular, P(353.5));

            g.FillRectangle(Brushes.Black, P(18), P(359.5), P(261), P(0.8));
            Centre(g, "If you have seen Ren or know where he is, please call", "Arial", P(5.4), FontStyle.Regular, P(366));
            float telSize = FitSize(g, "ALDER COUNTY SHERIFF (555) 0142", "Arial Black", FontStyle.Regular, P(245));
            Centre(g, "ALDER COUNTY SHERIFF (555) 0142", "Arial Black", telSize, FontStyle.Regular, P(376));
            Centre(g, "Ren, please come home. We love you.  — Mom, Dad & Chiro", "Times New Roman", P(6.6), FontStyle.Italic, P(388));

            // the tear-off tabs: ten, a line between each
            float ty0 = P(395), ty1 = P(416), tx0 = P(12), tw = (P(285) - tx0) / 10f;
            using (var pen = new Pen(Color.Black, P(0.35)) { DashStyle = DashStyle.Dash })
            {
                g.DrawLine(pen, tx0, ty0, P(285), ty0);
                for (int i = 0; i <= 10; i++) g.DrawLine(pen, tx0 + i * tw, ty0, tx0 + i * tw, ty1);
            }
            using (var f1 = new Font("Arial", P(3.6), FontStyle.Bold, GraphicsUnit.Pixel))
            using (var f2 = new Font("Arial", P(3.3), FontStyle.Regular, GraphicsUnit.Pixel))
                for (int i = 0; i < 10; i++)
                {
                    var st = g.Save();
                    g.TranslateTransform(tx0 + i * tw + tw / 2f, (ty0 + ty1) / 2f); g.RotateTransform(-90);
                    var s1 = g.MeasureString("REN SATO", f1, 10000, StringFormat.GenericTypographic);
                    var s2 = g.MeasureString("(555) 0142", f2, 10000, StringFormat.GenericTypographic);
                    g.DrawString("REN SATO", f1, Brushes.Black, -s1.Width / 2, -P(4.6), StringFormat.GenericTypographic);
                    g.DrawString("(555) 0142", f2, Brushes.Black, -s2.Width / 2, P(0.5), StringFormat.GenericTypographic);
                    g.Restore(st);
                }
        }
        int mw, mh; var ink = Grey(master, out mw, out mh); master.Dispose();
        int n2 = W * H;
        for (int i = 0; i < n2; i++) ink[i] = 1 - ink[i];   // coverage

        // ------------------------------------------------ 2. the copy: toner, specks, the lid's shadow
        Blur(ink, W, H, 0.9);
        var tonerVar = Field(rnd, W, H, 9);
        for (int i = 0; i < n2; i++)
        {
            double c = ink[i];
            c = Smooth(0.18, 0.62, c) * 0.85 + c * 0.15;          // toner edges
            c *= 0.86 + 0.1 * tonerVar[i];                         // uneven density
            ink[i] = (float)c;
        }
        for (int k = 0; k < 2600; k++)   // stray toner specks, more toward the edges
        {
            double ex = rnd.NextDouble(), ey = rnd.NextDouble();
            if (rnd.NextDouble() < 0.5) { if (rnd.NextDouble() < 0.5) ex = Math.Pow(ex, 3) * 0.15; else ex = 1 - Math.Pow(ex, 3) * 0.15; }
            int cx = (int)(ex * W), cy = (int)(ey * H); double rr = 0.6 + rnd.NextDouble() * 2.2, a = 0.35 + rnd.NextDouble() * 0.5;
            for (int y = (int)(cy - rr - 1); y <= cy + rr + 1; y++)
                for (int x = (int)(cx - rr - 1); x <= cx + rr + 1; x++)
                {
                    if (x < 0 || y < 0 || x >= W || y >= H) continue;
                    double v = Clamp(rr + 0.5 - Math.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy))) * a;
                    if (v > ink[y * W + x]) ink[y * W + x] = (float)v;
                }
        }
        double streakX = P(231);
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                int i = y * W + x;
                double s = 0.07 * Math.Exp(-Math.Pow((x - streakX) / P(0.35), 2)) * (0.6 + 0.4 * Math.Sin(y * 0.01));   // a drum scratch
                double lid = 0.22 * Math.Exp(-(W - 1 - x) / P(2.2)) + 0.12 * Math.Exp(-y / P(1.6));                      // the lid's shadow
                ink[i] = (float)Math.Min(1, ink[i] + s + lid);
            }

        // ------------------------------------------------ 3. the years: paper, light, water, pins, tape
        var low = Field(rnd, W, H, 3); var mid = Field(rnd, W, H, 14);
        var grain = new float[n2]; for (int i = 0; i < n2; i++) grain[i] = (float)Gauss(rnd); Blur(grain, W, H, 0.7);
        var outB = new Bitmap(W, H, PixelFormat.Format24bppRgb);
        var od = outB.LockBits(new Rectangle(0, 0, W, H), ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb);
        var px = new byte[od.Stride * H];
        double[] folds = { P(140), P(280) };
        // the water stain: a dried drip-ring low on the left, a tide line round it
        double wsx = P(62), wsy = P(318), wsr = P(46);
        var foxes = new double[70 * 4];
        for (int k = 0; k < 70; k++) { foxes[k * 4] = rnd.NextDouble() * W; foxes[k * 4 + 1] = rnd.NextDouble() * H; foxes[k * 4 + 2] = P(0.4 + rnd.NextDouble() * (k < 8 ? 3.5 : 1.3)); foxes[k * 4 + 3] = 0.08 + rnd.NextDouble() * 0.2; }
        for (int y = 0; y < H; y++)
        {
            double fy = (double)y / H;
            for (int x = 0; x < W; x++)
            {
                int i = y * W + x; double fx = (double)x / W;
                // copy paper gone yellow: more at the edges and where the sun reached (the upper right)
                double edge = Math.Min(Math.Min(fx, 1 - fx) * PW, Math.Min(fy, 1 - fy) * PH);   // mm from the edge
                double age = 0.5 + 0.26 * low[i] + 0.14 * mid[i] + 0.2 * (fx * 0.6 + (1 - fy) * 0.4) + 0.55 * Math.Exp(-edge / 9.0);
                double r = 238 - 12 * age, gg = 232 - 20 * age, b = 214 - 40 * age;
                double shade = 1 + 0.012 * grain[i];
                // folds: one side catches light, the other is shadowed; the ink wears off on the ridge
                double inkWear = 0;
                foreach (double fl in folds)
                {
                    double dd = (y - fl) / P(1.2);
                    shade *= 1 + 0.035 * Math.Exp(-Math.Pow(dd + 0.9, 2)) - 0.06 * Math.Exp(-Math.Pow(dd - 0.6, 2));
                    inkWear = Math.Max(inkWear, 0.55 * Math.Exp(-Math.Pow((y - fl) / P(0.45), 2)) * (0.5 + 0.5 * mid[i]));
                }
                // water: a tide line, the inside a shade darker
                double wd = Math.Sqrt((x - wsx) * (x - wsx) * 0.8 + (y - wsy) * (y - wsy) * 1.45) / wsr + 0.16 * low[i] + 0.09 * mid[i];
                double water = (wd < 1 ? 0.035 : 0) + 0.16 * Math.Exp(-Math.Pow((wd - 1) / 0.018, 2));
                r *= 1 - water * 0.55; gg *= 1 - water * 0.75; b *= 1 - water * 1.05;
                r *= shade; gg *= shade; b *= shade;
                // the ink, faded with the paper (a warm, worn black)
                double c = ink[i] * (1 - inkWear) * (0.97 - 0.07 * fx);
                r = r * (1 - c) + 34 * c; gg = gg * (1 - c) + 31 * c; b = b * (1 - c) + 29 * c;
                int o = y * od.Stride + x * 3;
                px[o] = (byte)Math.Max(0, Math.Min(255, b)); px[o + 1] = (byte)Math.Max(0, Math.Min(255, gg)); px[o + 2] = (byte)Math.Max(0, Math.Min(255, r));
            }
        }
        // foxing
        for (int k = 0; k < 70; k++)
        {
            double cx = foxes[k * 4], cy = foxes[k * 4 + 1], rr = foxes[k * 4 + 2], a = foxes[k * 4 + 3];
            for (int y = (int)(cy - rr * 3); y <= cy + rr * 3; y++)
                for (int x = (int)(cx - rr * 3); x <= cx + rr * 3; x++)
                {
                    if (x < 0 || y < 0 || x >= W || y >= H) continue;
                    double d = Math.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) / rr;
                    double v = a * Math.Exp(-d * d * 0.8);
                    int o = y * od.Stride + x * 3;
                    px[o] = (byte)(px[o] * (1 - v * 1.0)); px[o + 1] = (byte)(px[o + 1] * (1 - v * 0.7)); px[o + 2] = (byte)(px[o + 2] * (1 - v * 0.45));
                }
        }
        Marshal.Copy(px, 0, od.Scan0, px.Length); outB.UnlockBits(od);

        using (var g = Graphics.FromImage(outB))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            // the pins at the top corners, rust bled round them; the bottom ones long gone
            foreach (var pin in new[] { new PointF(P(11), P(9)), new PointF(P(286), P(10)), new PointF(P(10), P(392)), new PointF(P(287.5), P(391)) })
            {
                for (int k = 6; k >= 1; k--)
                    using (var br = new SolidBrush(Color.FromArgb(14, 120, 70, 30))) g.FillEllipse(br, pin.X - P(k * 0.9), pin.Y - P(k * 0.7), P(k * 1.8), P(k * 1.6));
                using (var br = new SolidBrush(Color.FromArgb(200, 70, 52, 38))) g.FillEllipse(br, pin.X - P(0.7), pin.Y - P(0.7), P(1.4), P(1.4));
                using (var pen = new Pen(Color.FromArgb(110, 90, 70, 50), P(0.25))) g.DrawLine(pen, pin.X, pin.Y, pin.X + P(1.6), pin.Y + P(1.1));   // a small tear
            }
            // old tape, gone amber, across the top corners
            DrawTape(g, P(21), P(14), P(36), P(14), -38f, rnd);
            DrawTape(g, P(276), P(15), P(36), P(14), 41f, rnd);
            DrawTape(g, P(148), P(6), P(30), P(12), 2f, rnd);
            // a later hand: the family's own number, in ballpoint, by the tabs
            var st = g.Save();
            g.TranslateTransform(P(226), P(196)); g.RotateTransform(-7f);
            using (var f = new Font("Ink Free", P(7.2), FontStyle.Bold, GraphicsUnit.Pixel))
            using (var f2 = new Font("Ink Free", P(5.6), FontStyle.Bold, GraphicsUnit.Pixel))
            using (var br = new SolidBrush(Color.FromArgb(215, 32, 42, 92)))
            {
                g.DrawString("still missing", f, br, 0, 0);
                g.DrawString("Jan. '93", f, br, P(6), P(9));
                g.DrawString("or call us any time", f2, br, -P(2), P(22));
                g.DrawString("555-0174", f, br, P(2), P(29));
            }
            g.Restore(st);
        }
        outB.SetResolution(Dpi, Dpi);
        outB.Save(outBase + ".png", ImageFormat.Png);
        Polaroid.Pdf(outBase + ".pdf", outB, PW / 25.4 * 72, PH / 25.4 * 72);
        outB.Dispose();
    }

    static void DrawTape(Graphics g, float cx, float cy, float w, float h, float ang, Random rnd)
    {
        var st = g.Save();
        g.TranslateTransform(cx, cy); g.RotateTransform(ang);
        var rect = new RectangleF(-w / 2, -h / 2, w, h);
        using (var br = new SolidBrush(Color.FromArgb(70, 205, 160, 70))) g.FillRectangle(br, rect);
        using (var br = new SolidBrush(Color.FromArgb(40, 255, 250, 230))) g.FillRectangle(br, new RectangleF(-w / 2, -h / 2 + h * 0.15f, w, h * 0.22f));   // a glint
        // its long edges darker (the adhesive gathered dirt), the cut ends ragged
        using (var pen = new Pen(Color.FromArgb(110, 150, 105, 40), P(0.5))) { g.DrawLine(pen, -w / 2, -h / 2, w / 2, -h / 2); g.DrawLine(pen, -w / 2, h / 2, w / 2, h / 2); }
        using (var pen = new Pen(Color.FromArgb(90, 150, 105, 40), P(0.3)))
            for (int s = -1; s <= 1; s += 2)
            {
                var pts = new PointF[8];
                for (int k = 0; k < 8; k++) pts[k] = new PointF(s * w / 2 + (float)(rnd.NextDouble() - 0.5) * P(0.9), -h / 2 + h * k / 7f);
                g.DrawLines(pen, pts);
            }
        g.Restore(st);
    }
}
