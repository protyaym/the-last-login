// Police scene photographs of the Sato house for the exhibition wall (user, 2026-11-14): ten
// frames (Snapshots/crimescene/raw_NN.png, Editor/CrimeSceneShots.cs) as 1992 35 mm colour prints
// -- warm consumer film, the flash's falloff, grain, the camera's orange date stamp -- two to an
// A4 sheet in the Sheriff's Office photo log (typewritten header, a caption under each, a case
// sticker on each print). Compiled by Tools/crimescene.ps1 (C# 5, System.Drawing only).
// All names, numbers and captions are the game's fiction. Words DRAFT.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

public static class CrimeScene
{
    const int Dpi = 300;
    static int Mm(double mm) { return (int)Math.Round(mm / 25.4 * Dpi); }
    static double Clamp(double v) { return v < 0 ? 0 : v > 1 ? 1 : v; }

    static double Gauss(Random r) { double u = 1 - r.NextDouble(), v = r.NextDouble(); return Math.Sqrt(-2 * Math.Log(u)) * Math.Cos(2 * Math.PI * v); }

    /// The frame as a print: w x h px.
    public static Bitmap Print(string src, int w, int h, int seed, string stamp)
    {
        var rnd = new Random(seed);
        var pic = new Bitmap(w, h, PixelFormat.Format24bppRgb);
        using (var im = Image.FromFile(src))
        using (var g = Graphics.FromImage(pic))
        {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(im, new Rectangle(0, 0, w, h));
        }
        var d = pic.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadWrite, PixelFormat.Format24bppRgb);
        var a = new byte[d.Stride * h];
        Marshal.Copy(d.Scan0, a, 0, a.Length);
        double cx = w * 0.5, cy = h * 0.46, rr = Math.Sqrt(cx * cx + cy * cy);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int i = y * d.Stride + x * 3;
                double b = a[i] / 255.0, gr = a[i + 1] / 255.0, r = a[i + 2] / 255.0;
                // the flash: bright in the middle, falling off to the corners
                double dx = (x - cx) / rr, dy = (y - cy) / rr, q = dx * dx + dy * dy;
                double flash = 1.10 - 0.62 * Math.Pow(q * 2.0, 1.15);
                if (flash < 0.35) flash = 0.35;
                r *= flash; gr *= flash; b *= flash;
                // consumer colour film: a little less colour, warm, lifted blacks, soft highlights
                double l = 0.3 * r + 0.59 * gr + 0.11 * b;
                r = l + (r - l) * 0.82; gr = l + (gr - l) * 0.82; b = l + (b - l) * 0.82;
                r = 0.035 + r * 1.02; gr = 0.028 + gr * 0.98; b = 0.03 + b * 0.88;
                r = r / (1 + 0.18 * r) * 1.18; gr = gr / (1 + 0.18 * gr) * 1.18; b = b / (1 + 0.18 * b) * 1.18;
                // grain
                double n = Gauss(rnd) * 0.028;
                r += n; gr += n * 0.95; b += n * 1.1;
                a[i] = (byte)(Clamp(b) * 255); a[i + 1] = (byte)(Clamp(gr) * 255); a[i + 2] = (byte)(Clamp(r) * 255);
            }
        Marshal.Copy(a, 0, d.Scan0, a.Length);
        pic.UnlockBits(d);
        Stamp(pic, stamp);
        return pic;
    }

    // the camera's date back: orange seven-segment digits, a little glow, bottom right
    static readonly string[] Seg = { "abcdef", "bc", "abged", "abgcd", "fgbc", "afgcd", "afgedc", "abc", "abcdefg", "abcdfg" };
    static void Stamp(Bitmap pic, string text)
    {
        int h = pic.Height, dh = h / 26, dw = dh * 6 / 10, sw = Math.Max(2, dh / 7), gap = dw / 2;
        int x0 = pic.Width - (text.Length * (dw + gap)) - pic.Width / 22, y0 = h - dh - h / 18;
        using (var g = Graphics.FromImage(pic))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            for (int pass = 0; pass < 2; pass++)
            {
                var col = pass == 0 ? Color.FromArgb(70, 255, 120, 30) : Color.FromArgb(235, 255, 150, 60);
                float wid = pass == 0 ? sw * 3.2f : sw;
                using (var pen = new Pen(col, wid) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                {
                    int x = x0;
                    foreach (char c in text)
                    {
                        if (c == ' ') { x += dw / 2 + gap; continue; }
                        if (c == '\'') { g.DrawLine(pen, x + dw * 0.2f, y0, x + dw * 0.1f, y0 + dh * 0.22f); x += dw / 2 + gap / 2; continue; }
                        string s = Seg[c - '0'];
                        float L = x, R = x + dw, T = y0, M = y0 + dh / 2f, B = y0 + dh, k = sw * 0.7f;
                        foreach (char sg in s)
                        {
                            switch (sg)
                            {
                                case 'a': g.DrawLine(pen, L + k, T, R - k, T); break;
                                case 'b': g.DrawLine(pen, R, T + k, R, M - k); break;
                                case 'c': g.DrawLine(pen, R, M + k, R, B - k); break;
                                case 'd': g.DrawLine(pen, L + k, B, R - k, B); break;
                                case 'e': g.DrawLine(pen, L, M + k, L, B - k); break;
                                case 'f': g.DrawLine(pen, L, T + k, L, M - k); break;
                                case 'g': g.DrawLine(pen, L + k, M, R - k, M); break;
                            }
                        }
                        x += dw + gap;
                    }
                }
            }
        }
    }

    /// One A4 sheet (300 dpi): the log's header, two prints with their stickers and captions.
    public static Bitmap Sheet(string[] srcs, int[] nums, string[] captions, string[] times, int sheet, int sheets)
    {
        int W = Mm(210), H = Mm(297);
        var bmp = new Bitmap(W, H, PixelFormat.Format24bppRgb);
        bmp.SetResolution(Dpi, Dpi);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.Clear(Color.FromArgb(250, 249, 245));
            var ink = new SolidBrush(Color.FromArgb(28, 28, 32));
            var grey = new SolidBrush(Color.FromArgb(90, 90, 96));
            var big = new Font("Courier New", 15f, FontStyle.Bold, GraphicsUnit.Point);
            var mid = new Font("Courier New", 10f, FontStyle.Bold, GraphicsUnit.Point);
            var small = new Font("Courier New", 9f, FontStyle.Regular, GraphicsUnit.Point);
            float lx = Mm(18), rx = W - Mm(18);
            // header
            g.DrawString("ALDER COUNTY SHERIFF'S OFFICE", big, ink, lx, Mm(13));
            g.DrawString("INVESTIGATIONS DIVISION  -  SCENE PHOTOGRAPHS", mid, ink, lx, Mm(21));
            g.DrawString("CASE NO. 92-0713      NATURE: MISSING PERSON (JUVENILE)", small, ink, lx, Mm(28));
            g.DrawString("SUBJECT: SATO, REN  M/16      LOCATION: SATO RESIDENCE", small, ink, lx, Mm(32.5f));
            g.DrawString("DATE: 07/14/92      PHOTOGRAPHER: DEP. M. OKAFOR #208", small, ink, lx, Mm(37));
            var sf = new StringFormat { Alignment = StringAlignment.Far };
            g.DrawString("SHEET " + sheet + " OF " + sheets, mid, ink, rx, Mm(21), sf);
            using (var pen = new Pen(Color.FromArgb(28, 28, 32), Mm(0.5)))
                g.DrawLine(pen, lx, Mm(43), rx, Mm(43));

            int pw = Mm(136), ph = pw * 2 / 3, border = Mm(2.5);
            float top = Mm(49);
            for (int k = 0; k < srcs.Length; k++)
            {
                float px = (W - pw - 2 * border) / 2f, py = top + k * Mm(117);
                // the print: white border, a soft shadow under it
                using (var sh = new SolidBrush(Color.FromArgb(40, 0, 0, 0)))
                    g.FillRectangle(sh, px + Mm(1.2), py + Mm(1.6), pw + 2 * border, ph + 2 * border);
                g.FillRectangle(Brushes.White, px, py, pw + 2 * border, ph + 2 * border);
                using (var pic = Print(srcs[k], pw, ph, 100 + nums[k], "'92 7 14"))
                    g.DrawImage(pic, px + border, py + border, pw, ph);
                // the case sticker on the print's corner
                float sx = px + border + Mm(4), sy = py + border + Mm(4);
                var lab = new RectangleF(sx, sy, Mm(34), Mm(11));
                g.FillRectangle(new SolidBrush(Color.FromArgb(245, 250, 247, 232)), lab);
                using (var pen = new Pen(Color.FromArgb(150, 40, 40, 40), Mm(0.25))) g.DrawRectangle(pen, lab.X, lab.Y, lab.Width, lab.Height);
                g.DrawString("92-0713", mid, ink, sx + Mm(1.5), sy + Mm(0.8));
                g.DrawString("PHOTO " + nums[k].ToString("00"), small, ink, sx + Mm(1.5), sy + Mm(5.6));
                // the caption under it
                float cy = py + ph + 2 * border + Mm(3);
                g.DrawString("PHOTO " + nums[k].ToString("00") + "   " + times[k], mid, ink, px, cy);
                g.DrawString(captions[k], small, grey, new RectangleF(px, cy + Mm(5), pw + 2 * border, Mm(12)));
            }
            using (var pen = new Pen(Color.FromArgb(28, 28, 32), Mm(0.3)))
                g.DrawLine(pen, lx, H - Mm(17), rx, H - Mm(17));
            g.DrawString("PROPERTY OF ALDER COUNTY SHERIFF'S OFFICE  -  FOR INVESTIGATIVE USE ONLY", small, grey, lx, H - Mm(15));
        }
        return bmp;
    }

    /// One photo on an A4 page, landscape (300 dpi): the print filling it inside a wide white
    /// border, the department's name and the case over it, the photo's log line and caption under it.
    public static Bitmap Page(string src, int num, int count, string time, string caption)
    {
        int W = Mm(297), H = Mm(210);
        var bmp = new Bitmap(W, H, PixelFormat.Format24bppRgb);
        bmp.SetResolution(Dpi, Dpi);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.Clear(Color.White);
            var ink = new SolidBrush(Color.FromArgb(28, 28, 32));
            var grey = new SolidBrush(Color.FromArgb(85, 85, 92));
            var big = new Font("Courier New", 16f, FontStyle.Bold, GraphicsUnit.Point);
            var mid = new Font("Courier New", 10.5f, FontStyle.Bold, GraphicsUnit.Point);
            var small = new Font("Courier New", 9.5f, FontStyle.Regular, GraphicsUnit.Point);
            var right = new StringFormat { Alignment = StringAlignment.Far };
            int side = Mm(24), pw = W - 2 * side, ph = pw * 2 / 3, top = Mm(22);
            float lx = side, rx = W - side;
            // over the photo
            g.DrawString("ALDER COUNTY POLICE", big, ink, lx, Mm(9));
            g.DrawString("CASE NO. 92-0713", mid, ink, rx, Mm(10.5f), right);
            // the photo
            using (var pic = Print(src, pw, ph, 100 + num, "'92 7 14"))
                g.DrawImage(pic, side, top, pw, ph);
            using (var pen = new Pen(Color.FromArgb(28, 28, 32), Mm(0.25))) g.DrawRectangle(pen, side, top, pw, ph);
            // under it
            float y = top + ph + Mm(4);
            g.DrawString("EVIDENCE PHOTOGRAPH  -  PHOTO " + num.ToString("00") + " OF " + count.ToString("00") + "  -  07/14/92  " + time, mid, ink, lx, y);
            g.DrawString("SATO RESIDENCE", mid, ink, rx, y, right);
            g.DrawString(caption, small, grey, new RectangleF(lx, y + Mm(5.5f), pw * 0.72f, Mm(10)));
            g.DrawString("DEP. M. OKAFOR #208", small, grey, rx, y + Mm(5.5f), right);
        }
        return bmp;
    }

    /// A pdf of several A4 pages, one picture filling each (portrait, or landscape if wider).
    public static void PdfPages(string path, Bitmap[] pages)
    {
        bool wide = pages.Length > 0 && pages[0].Width > pages[0].Height;
        PdfPages(path, pages, wide ? 297 : 210, wide ? 210 : 297);
    }

    /// Two landscape A4 pages one over the other: an A3 portrait page (a faint cut line between).
    public static Bitmap A3(Bitmap a, Bitmap b)
    {
        int W = Mm(297), H = Mm(420);
        var bmp = new Bitmap(W, H, PixelFormat.Format24bppRgb);
        bmp.SetResolution(Dpi, Dpi);
        using (var g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.White);
            g.DrawImage(a, 0, 0, W, H / 2);
            if (b != null) g.DrawImage(b, 0, H / 2, W, H / 2);
            using (var pen = new Pen(Color.FromArgb(190, 190, 190), Mm(0.2)) { DashPattern = new float[] { 6, 6 } })
                g.DrawLine(pen, 0, H / 2, W, H / 2);
        }
        return bmp;
    }

    public static void PdfPages(string path, Bitmap[] pages, double wMm, double hMm)
    {
        double wPt = wMm / 25.4 * 72, hPt = hMm / 25.4 * 72;
        var enc = Array.Find(ImageCodecInfo.GetImageEncoders(), c => c.MimeType == "image/jpeg");
        var ps = new EncoderParameters(1); ps.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 93L);
        var ci = CultureInfo.InvariantCulture;
        string Wt = wPt.ToString("0.###", ci), Ht = hPt.ToString("0.###", ci);
        string content = "q " + Wt + " 0 0 " + Ht + " 0 0 cm /Im0 Do Q";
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
                offs[pg] = f.Position; w(pg + " 0 obj\n<< /Type /Page /Parent 2 0 R /MediaBox [0 0 " + Wt + " " + Ht + "] /Resources << /XObject << /Im0 " + im + " 0 R >> >> /Contents " + ct + " 0 R >>\nendobj\n");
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
}
