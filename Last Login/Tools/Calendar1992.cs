// The exhibition wall's 1992 calendar, July to December (user, 2026-11-14): Ren's calendar from
// the game (Alder Street Hardware's give-away, a flat painted scene over the month, the month in
// red Rockwell, Sundays red) at A3, 300 dpi, a page a month. July carries Ren's ballpoint as in the
// game (1-12 crossed off, the 13th ringed "run it"); August on are untouched. A plain set (no
// picture, no marks) too. US holidays of 1992, last and next month small in the empty cells.
// Compiled with Tools/Polaroid.cs (its Pdf) by Tools/calendar1992.ps1. C# 5, System.Drawing.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Text;

public static class Calendar1992
{
    const int Dpi = 300;
    const double PageW = 297, PageH = 420;   // A3, mm
    static float P(double mm) { return (float)(mm / 25.4 * Dpi); }

    static readonly Color Paper = Color.FromArgb(249, 247, 242);
    static readonly Color RedInk = Color.FromArgb(150, 30, 30);
    static readonly Color Dark = Color.FromArgb(40, 40, 40);
    static readonly Color Grid = Color.FromArgb(150, 150, 150);
    static readonly Color Ballpoint = Color.FromArgb(26, 34, 88);

    static readonly string[] Months = { "", "JANUARY", "FEBRUARY", "MARCH", "APRIL", "MAY", "JUNE", "JULY", "AUGUST", "SEPTEMBER", "OCTOBER", "NOVEMBER", "DECEMBER" };

    static string Holiday(int m, int d)
    {
        if (m == 7 && d == 4) return "Independence Day";
        if (m == 9 && d == 7) return "Labor Day";
        if (m == 10 && d == 12) return "Columbus Day";
        if (m == 10 && d == 31) return "Halloween";
        if (m == 11 && d == 3) return "Election Day";
        if (m == 11 && d == 11) return "Veterans Day";
        if (m == 11 && d == 26) return "Thanksgiving";
        if (m == 12 && d == 25) return "Christmas Day";
        if (m == 12 && d == 31) return "New Year's Eve";
        return null;
    }

    /// One page -> bitmap. picture: the painted scene and the shop's line; ren: his marks (July).
    public static Bitmap Page(int year, int month, bool picture, bool ren)
    {
        int W = (int)Math.Round(P(PageW)), H = (int)Math.Round(P(PageH));
        var bmp = new Bitmap(W, H, PixelFormat.Format32bppArgb);
        bmp.SetResolution(Dpi, Dpi);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.Clear(Paper);
            double m = 14;
            double titleY, gridTop;
            if (picture)
            {
                var r = new RectangleF(P(m), P(m), P(PageW - 2 * m), P(176));
                g.SetClip(r);
                Scene(g, r, month);
                g.ResetClip();
                Centre(g, "ALDER STREET HARDWARE   •   Since 1954   •   (555) 0188", "Arial", P(4.6), FontStyle.Regular, Color.FromArgb(95, 95, 95), P(199));
                titleY = 217; gridTop = 243;
            }
            else
            {
                titleY = 34; gridTop = 66;
                Centre(g, "ALDER STREET HARDWARE   •   Since 1954   •   (555) 0188", "Arial", P(4.6), FontStyle.Regular, Color.FromArgb(95, 95, 95), P(PageH - 9));
            }
            Centre(g, Months[month] + "  " + year, "Rockwell", P(picture ? 16 : 22), FontStyle.Bold, RedInk, P(titleY));

            // the grid, Sunday first
            var first = new DateTime(year, month, 1);
            int lead = (int)first.DayOfWeek, days = DateTime.DaysInMonth(year, month);
            int rows = (lead + days + 6) / 7;
            double cw = (PageW - 2 * m) / 7, gridBottom = PageH - (picture ? 14 : 18);
            string[] dn = { "SUN", "MON", "TUE", "WED", "THU", "FRI", "SAT" };
            for (int i = 0; i < 7; i++)
                Text(g, dn[i], "Arial", P(5), FontStyle.Bold, i == 0 ? RedInk : Color.FromArgb(60, 60, 60), P(m + cw * (i + 0.5)), P(gridTop - 5.5), true);
            double ch = (gridBottom - gridTop) / rows;
            using (var pen = new Pen(Grid, P(0.45)))
            {
                for (int r = 0; r <= rows; r++) g.DrawLine(pen, P(m), P(gridTop + r * ch), P(PageW - m), P(gridTop + r * ch));
                for (int c = 0; c <= 7; c++) g.DrawLine(pen, P(m + c * cw), P(gridTop), P(m + c * cw), P(gridBottom));
            }
            var empties = new List<int>();
            for (int k = 0; k < rows * 7; k++)
            {
                int d = k - lead + 1;
                double x0 = m + (k % 7) * cw, y0 = gridTop + (k / 7) * ch;
                if (d < 1 || d > days) { empties.Add(k); continue; }
                Text(g, d.ToString(), "Arial", P(picture ? 9.5 : 12), FontStyle.Regular, k % 7 == 0 ? RedInk : Dark, P(x0 + 2.4), P(y0 + 1.2), false);
                string hol = Holiday(month, d);
                if (hol != null) Text(g, hol, "Arial", P(3.3), FontStyle.Regular, Color.FromArgb(105, 105, 105), P(x0 + 2.4), P(y0 + ch - 5.6), false);
            }
            // last month and next, small, in the first and the last empty cells
            if (empties.Count > 0)
            {
                Mini(g, month == 1 ? year - 1 : year, month == 1 ? 12 : month - 1, m + (empties[0] % 7) * cw, gridTop + (empties[0] / 7) * ch, cw, ch);
                int lastE = empties[empties.Count - 1];
                if (empties.Count > 1)
                    Mini(g, month == 12 ? year + 1 : year, month == 12 ? 1 : month + 1, m + (lastE % 7) * cw, gridTop + (lastE / 7) * ch, cw, ch);
            }
            if (ren) RenMarks(g, lead, m, gridTop, cw, ch, picture);
        }
        return bmp;
    }

    static void Centre(Graphics g, string s, string face, float em, FontStyle st, Color c, float cy)
    {
        Text(g, s, face, em, st, c, P(PageW / 2), cy, true);
    }

    /// Text at (x, y): centred on it, or from its top left.
    static void Text(Graphics g, string s, string face, float em, FontStyle st, Color c, float x, float y, bool centred)
    {
        using (var f = new Font(face, em, st, GraphicsUnit.Pixel))
        using (var b = new SolidBrush(c))
        {
            var fmt = centred ? new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center } : new StringFormat();
            fmt.FormatFlags |= StringFormatFlags.NoClip;
            g.DrawString(s, f, b, x, y, fmt);
        }
    }

    static void Mini(Graphics g, int year, int month, double x0, double y0, double cw, double ch)
    {
        double lh = Math.Min((ch - 3) / 8.2, 3.4), colW = (cw - 5) / 7;   // capped: tall cells made it run together
        double left = x0 + 2.5, top = y0 + 1.6;
        Text(g, Months[month] + " " + year, "Arial", P(lh * 0.78), FontStyle.Bold, Color.FromArgb(70, 70, 70), P(x0 + cw / 2), P(top + lh * 0.55), true);
        string[] d1 = { "S", "M", "T", "W", "T", "F", "S" };
        for (int i = 0; i < 7; i++)
            Text(g, d1[i], "Arial", P(lh * 0.62), FontStyle.Bold, i == 0 ? RedInk : Color.FromArgb(90, 90, 90), P(left + colW * (i + 0.5)), P(top + lh * 1.6), true);
        int lead = (int)new DateTime(year, month, 1).DayOfWeek, days = DateTime.DaysInMonth(year, month);
        for (int d = 1; d <= days; d++)
        {
            int k = lead + d - 1;
            Text(g, d.ToString(), "Arial", P(lh * 0.62), FontStyle.Regular, k % 7 == 0 ? RedInk : Color.FromArgb(80, 80, 80), P(left + colW * (k % 7 + 0.5)), P(top + lh * (2.65 + k / 7)), true);
        }
    }

    // ------------------------------------------------------------------ Ren's ballpoint (July)

    static Random penRnd = new Random(1307);
    static double R(double a, double b) { return a + penRnd.NextDouble() * (b - a); }

    /// A wobbly ballpoint stroke through points: a hard pass and a lighter second one.
    static void Stroke(Graphics g, PointF[] pts, float width)
    {
        var line = new List<PointF>();
        for (int i = 0; i < pts.Length - 1; i++)
        {
            int n = Math.Max(4, (int)(Dist(pts[i], pts[i + 1]) / P(1.5)));
            float dx = pts[i + 1].X - pts[i].X, dy = pts[i + 1].Y - pts[i].Y, len = (float)Math.Sqrt(dx * dx + dy * dy);
            float nx = -dy / Math.Max(len, 1), ny = dx / Math.Max(len, 1);
            double ph = R(0, 6.28), f = R(0.08, 0.16);
            for (int j = 0; j < n; j++)
            {
                double t = j / (double)n, wob = Math.Sin(t * len * f / P(1) + ph) * P(0.25);
                line.Add(new PointF((float)(pts[i].X + dx * t + nx * wob), (float)(pts[i].Y + dy * t + ny * wob)));
            }
        }
        line.Add(pts[pts.Length - 1]);
        using (var p1 = new Pen(Color.FromArgb(225, Ballpoint), width) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            g.DrawLines(p1, line.ToArray());
        var off = line.ConvertAll(q => new PointF(q.X + P(0.18), q.Y + P(0.12)));
        using (var p2 = new Pen(Color.FromArgb(110, Ballpoint), width * 0.7f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            g.DrawLines(p2, off.ToArray());
    }

    static float Dist(PointF a, PointF b) { return (float)Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y)); }

    static void RenMarks(Graphics g, int lead, double m, double gridTop, double cw, double ch, bool picture)
    {
        float w = P(1.1);
        for (int d = 1; d <= 12; d++)
        {
            int k = lead + d - 1;
            double x0 = m + (k % 7) * cw, y0 = gridTop + (k / 7) * ch;
            double ix = cw * 0.13, iy = ch * 0.13;
            PointF a = new PointF(P(x0 + ix + R(0, 3)), P(y0 + iy + R(0, 3))), b = new PointF(P(x0 + cw - ix - R(0, 3)), P(y0 + ch - iy - R(0, 3)));
            PointF c = new PointF(P(x0 + cw - ix + R(-1, 2)), P(y0 + iy - R(0, 2))), d2 = new PointF(P(x0 + ix - R(0, 2)), P(y0 + ch - iy + R(-1, 2)));
            PointF mid = new PointF((a.X + b.X) / 2 + (float)R(-P(1), P(1)), (a.Y + b.Y) / 2 + (float)R(-P(1), P(1)));
            Stroke(g, new[] { a, mid, b }, w);
            Stroke(g, new[] { c, new PointF((c.X + d2.X) / 2, (c.Y + d2.Y) / 2), d2 }, w * 0.95f);
        }
        // the 13th: the date ringed, twice round; "run it" under it, underlined
        int k13 = lead + 12;
        double cx0 = m + (k13 % 7) * cw, cy0 = gridTop + (k13 / 7) * ch;
        double numH = picture ? 9.5 : 12;
        double rcx = cx0 + 2.4 + numH * 0.6, rcy = cy0 + 1.2 + numH * 0.6, rx = numH * 1.0, ry = numH * 0.78;
        for (int pass = 0; pass < 2; pass++)
        {
            var ring = new List<PointF>();
            double a0 = pass == 0 ? 2.0 : 2.6, a1 = a0 + (pass == 0 ? 7.0 : 5.6);
            for (int i = 0; i <= 40; i++)
            {
                double a = a0 + (a1 - a0) * i / 40.0, s = 1 + 0.05 * Math.Sin(a * 3 + pass);
                ring.Add(new PointF(P(rcx + Math.Cos(a) * rx * s + pass * 0.4), P(rcy - Math.Sin(a) * ry * s + pass * 0.3)));
            }
            Stroke(g, ring.ToArray(), pass == 0 ? w * 1.15f : w * 0.85f);
        }
        var state = g.Save();
        float tx = P(cx0 + 3.5), ty = P(cy0 + ch * 0.52);
        g.TranslateTransform(tx, ty);
        g.RotateTransform(-2.5f);
        using (var f = new Font("Ink Free", P(picture ? 8.2 : 10), FontStyle.Bold, GraphicsUnit.Pixel))
        using (var b = new SolidBrush(Color.FromArgb(230, Ballpoint)))
        {
            g.DrawString("run it", f, b, 0, 0);
            var sz = g.MeasureString("run it", f);
            g.Restore(state);
            Stroke(g, new[] { new PointF(tx + P(0.5), ty + sz.Height * 0.86f), new PointF(tx + sz.Width * 0.5f, ty + sz.Height * 0.84f - P(0.6)), new PointF(tx + sz.Width * 1.02f, ty + sz.Height * 0.78f - P(1.4)) }, w * 0.9f);
        }
    }

    // ------------------------------------------------------------------ the painted scenes

    static Random sr;
    static double S(double a, double b) { return a + sr.NextDouble() * (b - a); }

    static void Fill(Graphics g, Color c, RectangleF r) { using (var b = new SolidBrush(c)) g.FillRectangle(b, r); }
    static void Poly(Graphics g, Color c, PointF[] p) { using (var b = new SolidBrush(c)) g.FillPolygon(b, p); }

    static void Sky(Graphics g, RectangleF r, Color top, Color low, double horizon)
    {
        var sky = new RectangleF(r.X, r.Y, r.Width, (float)(r.Height * horizon) + 2);
        using (var b = new LinearGradientBrush(sky, top, low, LinearGradientMode.Vertical)) g.FillRectangle(b, sky);
    }

    /// A ridge across the picture: jagged peaks between baseline-amp and baseline.
    static void Ridge(Graphics g, RectangleF r, Color c, double baseF, double amp, int peaks, double sharp)
    {
        // a ridgeline that wanders: a random walk, steps of uneven length, now and then a peak
        var pts = new List<PointF> { new PointF(r.Left, r.Bottom) };
        int n = peaks * 4;
        double h = S(0.3, 0.7);
        for (int i = 0; i <= n; i++)
        {
            double x = r.Left + r.Width * Math.Min(1.0, Math.Max(0.0, (i + (i == 0 || i == n ? 0 : S(-0.35, 0.35))) / n));
            h += S(-0.32, 0.32) * sharp;
            if (sr.NextDouble() < 0.12) h += 0.35 * sharp;
            h = Math.Max(0.05, Math.Min(1.0, h * 0.92 + 0.04));
            pts.Add(new PointF((float)x, (float)(r.Top + r.Height * (baseF - amp * h))));
        }
        pts.Add(new PointF(r.Right, r.Bottom));
        Poly(g, c, pts.ToArray());
    }

    static void Hills(Graphics g, RectangleF r, Color c, double baseF, double amp, int bumps)
    {
        var pts = new List<PointF> { new PointF(r.Left, r.Bottom) };
        double ph = S(0, 6.28);
        for (int i = 0; i <= 120; i++)
        {
            double t = i / 120.0, y = baseF - amp * (0.5 + 0.35 * Math.Sin(t * bumps * 3.14 + ph) + 0.15 * Math.Sin(t * bumps * 7.1 + ph * 2));
            pts.Add(new PointF((float)(r.Left + r.Width * t), (float)(r.Top + r.Height * y)));
        }
        pts.Add(new PointF(r.Right, r.Bottom));
        Poly(g, c, pts.ToArray());
    }

    static void Water(Graphics g, RectangleF r, Color c, double from)
    {
        var w = new RectangleF(r.X, (float)(r.Top + r.Height * from), r.Width, (float)(r.Height * (1 - from)) + 2);
        Fill(g, c, w);
        using (var pen = new Pen(Color.FromArgb(120, 225, 235, 245), P(0.5)))
            for (int i = 0; i < 70; i++)
            {
                float y = (float)(w.Top + w.Height * Math.Pow(S(0.03, 1), 1.3)), x = (float)(r.Left + r.Width * S(0, 1)), len = (float)(P(S(3, 14)) * (0.4 + (y - w.Top) / w.Height));
                g.DrawLine(pen, x, y, x + len, y);
            }
    }

    static void Pine(Graphics g, float x, float baseY, float h, Color c, Color? snow)
    {
        float w = h * 0.42f;
        for (int t = 0; t < 3; t++)
        {
            float top = baseY - h + t * h * 0.25f, bot = baseY - h * 0.08f - (2 - t) * h * 0.18f;
            var tri = new[] { new PointF(x, top), new PointF(x - w * (0.55f + t * 0.22f), bot), new PointF(x + w * (0.55f + t * 0.22f), bot) };
            Poly(g, c, tri);
            if (snow.HasValue)
                Poly(g, snow.Value, new[] { new PointF(x, top), new PointF(x - w * (0.2f + t * 0.08f), top + (bot - top) * 0.32f), new PointF(x + w * (0.2f + t * 0.08f), top + (bot - top) * 0.36f) });
        }
        Fill(g, Color.FromArgb(70, 50, 40), new RectangleF(x - w * 0.07f, baseY - h * 0.1f, w * 0.14f, h * 0.1f));
    }

    static void Scene(Graphics g, RectangleF r, int month)
    {
        sr = new Random(1992 + month * 17);
        switch (month)
        {
            case 7:   // the lake under the mountains (as in the game)
                Sky(g, r, Color.FromArgb(104, 150, 205), Color.FromArgb(160, 190, 225), 0.75);
                Ridge(g, r, Color.FromArgb(118, 126, 150), 0.60, 0.28, 7, 1.0);
                Ridge(g, r, Color.FromArgb(72, 104, 96), 0.71, 0.14, 9, 0.9);
                Ridge(g, r, Color.FromArgb(42, 74, 56), 0.75, 0.06, 12, 0.7);
                Water(g, r, Color.FromArgb(60, 100, 136), 0.74);
                break;
            case 8:   // the coast and its lighthouse
            {
                Sky(g, r, Color.FromArgb(110, 165, 215), Color.FromArgb(210, 220, 228), 0.62);
                Hills(g, r, Color.FromArgb(150, 165, 180), 0.6, 0.06, 2);
                Water(g, r, Color.FromArgb(52, 104, 150), 0.6);
                // the lighthouse and its cottage first: the headland, drawn over them, beds them in
                float lx = r.Left + r.Width * 0.8f, lb = r.Top + r.Height * 0.57f, lh = r.Height * 0.46f, lw = r.Width * 0.035f;
                for (int band = 0; band < 5; band++)
                {
                    float y0 = lb - lh * band / 5f, y1 = lb - lh * (band + 1) / 5f;
                    float w0 = lw * (1 - 0.3f * band / 5f), w1 = lw * (1 - 0.3f * (band + 1) / 5f);
                    Poly(g, band % 2 == 0 ? Color.FromArgb(240, 238, 230) : Color.FromArgb(180, 40, 40), new[] { new PointF(lx - w0, y0), new PointF(lx + w0, y0), new PointF(lx + w1, y1), new PointF(lx - w1, y1) });
                }
                float top = lb - lh, lw2 = lw * 0.7f;
                Fill(g, Color.FromArgb(50, 50, 55), new RectangleF(lx - lw2 * 1.2f, top - P(1), lw2 * 2.4f, P(1.2)));
                Fill(g, Color.FromArgb(250, 225, 140), new RectangleF(lx - lw2 * 0.8f, top - P(6), lw2 * 1.6f, P(5)));
                Poly(g, Color.FromArgb(50, 50, 55), new[] { new PointF(lx - lw2 * 1.1f, top - P(6)), new PointF(lx + lw2 * 1.1f, top - P(6)), new PointF(lx, top - P(10)) });
                float cb = r.Top + r.Height * 0.6f;
                Fill(g, Color.FromArgb(235, 230, 220), new RectangleF(lx - r.Width * 0.11f, cb - r.Height * 0.1f, r.Width * 0.07f, r.Height * 0.1f));
                Poly(g, Color.FromArgb(150, 60, 50), new[] { new PointF(lx - r.Width * 0.115f, cb - r.Height * 0.1f), new PointF(lx - r.Width * 0.035f, cb - r.Height * 0.1f), new PointF(lx - r.Width * 0.075f, cb - r.Height * 0.16f) });
                var head = new List<PointF> { new PointF(r.Left + r.Width * 0.5f, r.Bottom) };
                for (int i = 0; i <= 60; i++)
                {
                    double t = i / 60.0;
                    head.Add(new PointF((float)(r.Left + r.Width * (0.5 + 0.5 * t)), (float)(r.Top + r.Height * (0.9 - 0.36 * Math.Pow(Math.Sin(Math.Min(1, t * 1.5) * 1.57), 0.7) + 0.008 * Math.Sin(t * 47)))));
                }
                head.Add(new PointF(r.Right, r.Bottom));
                Poly(g, Color.FromArgb(96, 110, 78), head.ToArray());
                // the cliff's face toward the sea, a shade darker
                var face = new List<PointF> { new PointF(r.Left + r.Width * 0.5f, r.Bottom) };
                for (int i = 0; i <= 20; i++)
                {
                    double t = i / 20.0 * 0.45;
                    face.Add(new PointF((float)(r.Left + r.Width * (0.5 + 0.5 * t)), (float)(r.Top + r.Height * (0.9 - 0.36 * Math.Pow(Math.Sin(Math.Min(1, t * 1.5) * 1.57), 0.7)))));
                }
                face.Add(new PointF(r.Left + r.Width * 0.6f, r.Bottom));
                Poly(g, Color.FromArgb(118, 110, 96), face.ToArray());
                using (var gull = new Pen(Color.FromArgb(70, 70, 80), P(0.5)))
                    for (int i = 0; i < 3; i++)
                    {
                        float gx = r.Left + r.Width * (float)S(0.15, 0.45), gy = r.Top + r.Height * (float)S(0.12, 0.3), s = P(S(2.5, 4));
                        g.DrawLines(gull, new[] { new PointF(gx - s, gy - s * 0.3f), new PointF(gx, gy), new PointF(gx + s, gy - s * 0.35f) });
                    }
                break;
            }
            case 9:   // fields at harvest, a red barn
            {
                Sky(g, r, Color.FromArgb(150, 190, 222), Color.FromArgb(238, 226, 190), 0.6);
                Hills(g, r, Color.FromArgb(125, 148, 118), 0.56, 0.12, 2);
                Color[] fc = { Color.FromArgb(196, 172, 92), Color.FromArgb(150, 160, 82), Color.FromArgb(206, 188, 112), Color.FromArgb(170, 150, 76), Color.FromArgb(128, 140, 70) };
                for (int i = 0; i < 5; i++) Hills(g, r, fc[i], 0.62 + i * 0.085, 0.06, 1 + i % 2);
                float bx = r.Left + r.Width * 0.62f, by = r.Top + r.Height * 0.66f, bw = r.Width * 0.11f, bh = r.Height * 0.12f;
                Fill(g, Color.FromArgb(165, 50, 40), new RectangleF(bx, by - bh, bw, bh));
                Poly(g, Color.FromArgb(90, 60, 55), new[] { new PointF(bx - bw * 0.08f, by - bh), new PointF(bx + bw * 1.08f, by - bh), new PointF(bx + bw * 0.5f, by - bh * 1.75f) });
                Fill(g, Color.FromArgb(240, 235, 225), new RectangleF(bx + bw * 0.38f, by - bh * 0.62f, bw * 0.24f, bh * 0.62f));
                Fill(g, Color.FromArgb(165, 165, 160), new RectangleF(bx + bw * 1.15f, by - bh * 1.5f, bw * 0.22f, bh * 1.5f));
                Poly(g, Color.FromArgb(120, 120, 118), new[] { new PointF(bx + bw * 1.13f, by - bh * 1.5f), new PointF(bx + bw * 1.39f, by - bh * 1.5f), new PointF(bx + bw * 1.26f, by - bh * 1.72f) });
                for (int i = 0; i < 4; i++)
                {
                    float tx = r.Left + r.Width * (float)(0.08 + i * 0.07 + S(0, 0.03)), ty = r.Top + r.Height * (float)S(0.6, 0.66), ts = r.Height * (float)S(0.06, 0.09);
                    Fill(g, Color.FromArgb(80, 60, 45), new RectangleF(tx - ts * 0.06f, ty - ts * 0.4f, ts * 0.12f, ts * 0.45f));
                    using (var b = new SolidBrush(Color.FromArgb(70, 100, 60))) g.FillEllipse(b, tx - ts * 0.5f, ty - ts * 1.25f, ts, ts * 0.95f);
                }
                break;
            }
            case 10:  // autumn woods
            {
                Sky(g, r, Color.FromArgb(140, 172, 205), Color.FromArgb(235, 205, 165), 0.6);
                Hills(g, r, Color.FromArgb(150, 120, 110), 0.55, 0.12, 2);
                Hills(g, r, Color.FromArgb(170, 110, 70), 0.62, 0.08, 3);
                Color[] leaf = { Color.FromArgb(214, 112, 40), Color.FromArgb(184, 62, 40), Color.FromArgb(222, 170, 60), Color.FromArgb(150, 80, 40), Color.FromArgb(200, 140, 50) };
                for (int row = 0; row < 3; row++)
                    for (int i = 0; i < 16 - row * 3; i++)
                    {
                        float tx = r.Left + r.Width * (float)((i + S(0, 0.8)) / (16 - row * 3)), ty = r.Top + r.Height * (float)(0.64 + row * 0.1 + S(-0.02, 0.02)), ts = r.Height * (float)(0.075 + row * 0.04 + S(0, 0.025));
                        Fill(g, Color.FromArgb(75, 55, 45), new RectangleF(tx - ts * 0.05f, ty - ts * 0.5f, ts * 0.1f, ts * 0.55f));
                        using (var b = new SolidBrush(leaf[sr.Next(leaf.Length)])) g.FillEllipse(b, tx - ts * 0.42f, ty - ts * 1.25f, ts * 0.84f, ts * 0.9f);
                    }
                Hills(g, r, Color.FromArgb(120, 92, 52), 0.97, 0.04, 2);
                break;
            }
            case 11:  // November rain over bare hills
            {
                Sky(g, r, Color.FromArgb(128, 134, 148), Color.FromArgb(182, 180, 176), 0.62);
                Hills(g, r, Color.FromArgb(128, 132, 138), 0.58, 0.1, 2);
                Hills(g, r, Color.FromArgb(108, 112, 108), 0.66, 0.08, 3);
                Hills(g, r, Color.FromArgb(128, 112, 86), 0.78, 0.06, 2);
                using (var trunk = new Pen(Color.FromArgb(62, 56, 56), P(0.9)))
                    for (int i = 0; i < 7; i++)
                    {
                        float tx = r.Left + r.Width * (float)(0.06 + i * 0.14 + S(0, 0.05)), ty = r.Top + r.Height * (float)S(0.78, 0.86), th = r.Height * (float)S(0.22, 0.34);
                        trunk.Width = P(S(0.8, 1.4));
                        g.DrawLine(trunk, tx, ty, tx, ty - th);
                        for (int b = 0; b < 6; b++)
                        {
                            float by = ty - th * (float)S(0.35, 0.95), dir = b % 2 == 0 ? 1 : -1, len = th * (float)S(0.15, 0.35);
                            trunk.Width = P(0.5);
                            g.DrawLine(trunk, tx, by, tx + dir * len, by - len * 0.8f);
                        }
                    }
                using (var geese = new Pen(Color.FromArgb(60, 60, 70), P(0.45)))
                    for (int i = 0; i < 7; i++)
                    {
                        float gx = r.Left + r.Width * (0.55f + i * 0.025f), gy = r.Top + r.Height * (0.18f + Math.Abs(i - 3) * 0.025f), s = P(2.2);
                        g.DrawLines(geese, new[] { new PointF(gx - s, gy - s * 0.4f), new PointF(gx, gy), new PointF(gx + s, gy - s * 0.4f) });
                    }
                using (var rain = new Pen(Color.FromArgb(55, 235, 238, 245), P(0.3)))
                    for (int i = 0; i < 260; i++)
                    {
                        float x = r.Left + r.Width * (float)S(0, 1), y = r.Top + r.Height * (float)S(0, 1), len = P(S(4, 9));
                        g.DrawLine(rain, x, y, x - len * 0.2f, y + len);
                    }
                break;
            }
            default:  // 12: snow at dusk, a house with its light on
            {
                Sky(g, r, Color.FromArgb(52, 62, 104), Color.FromArgb(170, 150, 172), 0.66);
                using (var star = new SolidBrush(Color.FromArgb(220, 240, 240, 255)))
                    for (int i = 0; i < 40; i++) { float s = P(S(0.3, 0.7)); g.FillEllipse(star, r.Left + r.Width * (float)S(0, 1), r.Top + r.Height * (float)S(0, 0.4), s, s); }
                Hills(g, r, Color.FromArgb(190, 196, 215), 0.62, 0.12, 2);
                Hills(g, r, Color.FromArgb(222, 228, 240), 0.74, 0.1, 2);
                for (int i = 0; i < 9; i++) Pine(g, r.Left + r.Width * (float)(0.03 + i * 0.05 + S(0, 0.02)), r.Top + r.Height * (float)S(0.68, 0.74), r.Height * (float)S(0.2, 0.32), Color.FromArgb(38, 66, 56), Color.FromArgb(235, 240, 248));
                float hx = r.Left + r.Width * 0.66f, hy = r.Top + r.Height * 0.8f, hw = r.Width * 0.13f, hh = r.Height * 0.13f;
                using (var glow = new SolidBrush(Color.FromArgb(40, 255, 205, 120))) g.FillEllipse(glow, hx - hw * 0.35f, hy - hh * 0.55f, hw * 1.7f, hh * 0.85f);
                Fill(g, Color.FromArgb(96, 80, 96), new RectangleF(hx, hy - hh, hw, hh));
                Poly(g, Color.FromArgb(240, 244, 250), new[] { new PointF(hx - hw * 0.1f, hy - hh), new PointF(hx + hw * 1.1f, hy - hh), new PointF(hx + hw * 0.5f, hy - hh * 1.75f) });
                Fill(g, Color.FromArgb(255, 205, 110), new RectangleF(hx + hw * 0.16f, hy - hh * 0.68f, hw * 0.2f, hh * 0.3f));
                Fill(g, Color.FromArgb(255, 205, 110), new RectangleF(hx + hw * 0.62f, hy - hh * 0.68f, hw * 0.2f, hh * 0.3f));
                Fill(g, Color.FromArgb(80, 70, 80), new RectangleF(hx + hw * 0.75f, hy - hh * 1.65f, hw * 0.1f, hh * 0.4f));
                using (var smoke = new SolidBrush(Color.FromArgb(70, 230, 230, 240)))
                    for (int i = 0; i < 5; i++) g.FillEllipse(smoke, hx + hw * (0.78f + i * 0.06f), hy - hh * (1.85f + i * 0.22f), hw * (0.12f + i * 0.03f), hh * 0.18f);
                for (int i = 0; i < 4; i++) Pine(g, r.Left + r.Width * (float)(0.86 + i * 0.04), r.Top + r.Height * (float)S(0.84, 0.9), r.Height * (float)S(0.3, 0.4), Color.FromArgb(30, 56, 48), Color.FromArgb(235, 240, 248));
                Hills(g, r, Color.FromArgb(240, 244, 250), 0.95, 0.06, 2);
                break;
            }
        }
    }

    // ------------------------------------------------------------------ files

    static byte[] Jpeg(Bitmap b)
    {
        using (var ms = new MemoryStream())
        {
            var enc = Array.Find(ImageCodecInfo.GetImageEncoders(), c => c.MimeType == "image/jpeg");
            var ps = new EncoderParameters(1); ps.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 93L);
            b.Save(ms, enc, ps); return ms.ToArray();
        }
    }

    /// A pdf of A3 pages, one jpeg each, filling the page.
    static void Pdf(string path, List<byte[]> jpgs, int pxW, int pxH)
    {
        var ci = CultureInfo.InvariantCulture;
        string W = (PageW / 25.4 * 72).ToString("0.###", ci), H = (PageH / 25.4 * 72).ToString("0.###", ci);
        string content = "q " + W + " 0 0 " + H + " 0 0 cm /Im0 Do Q";
        int n = jpgs.Count, objs = 2 + 3 * n;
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
                int pg = 3 + 3 * i, im = pg + 1, ct = pg + 2;
                offs[pg] = f.Position; w(pg + " 0 obj\n<< /Type /Page /Parent 2 0 R /MediaBox [0 0 " + W + " " + H + "] /Resources << /XObject << /Im0 " + im + " 0 R >> >> /Contents " + ct + " 0 R >>\nendobj\n");
                offs[im] = f.Position; w(im + " 0 obj\n<< /Type /XObject /Subtype /Image /Width " + pxW + " /Height " + pxH + " /ColorSpace /DeviceRGB /BitsPerComponent 8 /Filter /DCTDecode /Length " + jpgs[i].Length + " >>\nstream\n");
                f.Write(jpgs[i], 0, jpgs[i].Length); w("\nendstream\nendobj\n");
                offs[ct] = f.Position; w(ct + " 0 obj\n<< /Length " + content.Length + " >>\nstream\n" + content + "\nendstream\nendobj\n");
            }
            long xref = f.Position;
            w("xref\n0 " + (objs + 1) + "\n0000000000 65535 f \n");
            for (int i = 1; i <= objs; i++) w(offs[i].ToString("0000000000") + " 00000 n \n");
            w("trailer\n<< /Size " + (objs + 1) + " /Root 1 0 R >>\nstartxref\n" + xref + "\n%%EOF\n");
        }
    }

    /// July to December: a png and a pdf per month, and all six in one pdf.
    public static void Series(string dir, bool picture, bool ren)
    {
        Directory.CreateDirectory(dir);
        var all = new List<byte[]>();
        int pw = 0, ph = 0;
        penRnd = new Random(1307);
        for (int m = 7; m <= 12; m++)
        {
            using (var page = Page(1992, m, picture, ren && m == 7))
            using (var rgb = new Bitmap(page.Width, page.Height, PixelFormat.Format24bppRgb))
            {
                rgb.SetResolution(Dpi, Dpi);
                using (var g = Graphics.FromImage(rgb)) g.DrawImage(page, 0, 0, page.Width, page.Height);
                string name = "1992_" + m.ToString("00") + "_" + Months[m].ToLowerInvariant();
                rgb.Save(Path.Combine(dir, name + ".png"), ImageFormat.Png);
                var j = Jpeg(rgb);
                all.Add(j);
                Pdf(Path.Combine(dir, name + ".pdf"), new List<byte[]> { j }, rgb.Width, rgb.Height);
                pw = rgb.Width; ph = rgb.Height;
            }
        }
        Pdf(Path.Combine(dir, "1992_july-december_A3.pdf"), all, pw, ph);
    }
}
