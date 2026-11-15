using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace LastLogin.Build
{
    /// Ren's note to Dad (Route B, on the pegboard) in dark blue ballpoint with a hand-drawn doodle
    /// (user, 2026-11-13: "more hand drawn sketchy ... ink dark blue or black, not red"). The page
    /// is Tools/prints_routeb.py's (red Marker Felt, a ruler-straight doodle; no Python on this PC):
    /// its original is kept at SourceArt/ren_note_red.png, and at build time (Furnish.RouteB) this
    ///   1. turns its red ink blue-black (the ink's share of a pixel read from how much redder than
    ///      the paper it is, then that share of red swapped for blue: paper, rules and age stay),
    ///   2. lifts the old doodle off (each row filled across from the paper either side, so the
    ///      ruled lines run on under it),
    ///   3. sketches it again with a ballpoint: the helmet, its wires, an arrow into a computer --
    ///      wobbly strokes, pressure, tapered ends, lines gone over twice, overshot corners, the
    ///      visor hatched -- and writes Textures/print_ren_note.png (its alpha, the smoothness, kept).
    ///   Menu: The Last Login > Make Ren's Note
    public static class RenNoteArt
    {
        const string Src = "SourceArt/ren_note_red.png";
        const string Dst = MatLib.TexDir + "/print_ren_note.png";
        static readonly Color Red = new Color32(175, 30, 30, 255);
        static readonly Color Ink = new Color32(26, 34, 88, 255);   // a blue-black ballpoint

        [MenuItem("The Last Login/Make Ren's Note")]
        public static void Make()
        {
            if (!System.IO.File.Exists(Src)) { Debug.LogWarning($"[RenNoteArt] {Src} is missing: the note stays as it is"); return; }
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.LoadImage(System.IO.File.ReadAllBytes(Src));
            int w = tex.width, h = tex.height;
            var raw = tex.GetPixels();
            // top-down rows, as the picture is drawn
            var px = new Color[w * h];
            for (int y = 0; y < h; y++) System.Array.Copy(raw, (h - 1 - y) * w, px, y * w, w);

            float Share(Color c) => Mathf.Clamp01((c.r - c.g - 0.016f) / ((Red.r - Red.g) - 0.016f));

            // 2. the old doodle out (before the colour: it's found by its red)
            bool InDoodle(int x, int y) => x >= 80 && x <= 625 && (y >= 573 && y <= 778 || y >= 548 && y < 573 && x <= 330);
            var mask = new bool[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    if (InDoodle(x, y) && Share(px[y * w + x]) > 0.035f) mask[y * w + x] = true;
            var grown = new bool[w * h];
            for (int y = 2; y < h - 2; y++)
                for (int x = 2; x < w - 2; x++)
                {
                    if (!InDoodle(x, y)) continue;
                    for (int dy = -2; dy <= 2 && !grown[y * w + x]; dy++)
                        for (int dx = -2; dx <= 2; dx++)
                            if (mask[(y + dy) * w + x + dx]) { grown[y * w + x] = true; break; }
                }
            var rnd = new System.Random(4171);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    if (!grown[y * w + x]) continue;
                    int a = x; while (x < w && grown[y * w + x]) x++;
                    var L = px[y * w + Mathf.Max(0, a - 1)];
                    var R = px[y * w + Mathf.Min(w - 1, x)];
                    for (int i = a; i < x; i++)
                    {
                        float g = ((float)rnd.NextDouble() - 0.5f) * 0.014f;
                        var c = Color.Lerp(L, R, (i - a + 1f) / (x - a + 1f));
                        px[y * w + i] = new Color(c.r + g, c.g + g, c.b + g, px[y * w + i].a);
                    }
                }

            // 1. red -> blue-black, the rest as it was
            for (int k = 0; k < px.Length; k++)
            {
                float s = Share(px[k]);
                if (s <= 0f) continue;
                var c = px[k] + (Ink - Red) * (0.92f * s);
                c.a = px[k].a;
                px[k] = c;
            }

            // 3. the doodle, sketched
            var cov = new float[w * h];
            var pen = new Pen(cov, w, h, 9137);
            Doodle(pen);
            for (int k = 0; k < px.Length; k++)
                if (cov[k] > 0f) { float a = px[k].a; px[k] = Color.Lerp(px[k], Ink, cov[k] * 0.9f); px[k].a = a; }

            for (int y = 0; y < h; y++) System.Array.Copy(px, y * w, raw, (h - 1 - y) * w, w);
            tex.SetPixels(raw); tex.Apply();
            System.IO.File.WriteAllBytes(Dst, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(Dst);
        }

        /// His helmet, its wires, an arrow, the computer: in the picture's pixels, y down. The old
        /// doodle's place (x 100-600, y 565-750), under the "-- R. 7/13".
        static void Doodle(Pen p)
        {
            const float cx = 196f, by = 700f;
            // the dome, gone over twice: once round from the left, then back over most of it
            p.Curve(Arc(cx, by + 4f, 92f, 88f, 186f, -2f, 14), 4.2f, 1.6f);
            p.Curve(Arc(cx + 3f, by + 1f, 88f, 84f, 14f, 168f, 12), 3.0f, 1.8f);
            // the brim, a quick line that runs past both ends, and a second short go at it
            p.Curve(new[] { V(92, 705), V(150, 702), V(230, 701), V(300, 697) }, 4f, 1.2f);
            p.Curve(new[] { V(108, 710), V(190, 707), V(282, 704) }, 2.6f, 1.0f);
            // the visor: a lip under the brim, its glass hatched in quick diagonals
            p.Curve(new[] { V(124, 706), V(127, 724), V(133, 739), V(200, 741), V(262, 736), V(266, 720), V(264, 704) }, 3.6f, 1.2f);
            for (int i = 0; i < 9; i++)
            {
                float x = 142f + i * 14f;
                p.Curve(new[] { V(x - 2f, 734f), V(x + 6f, 722f), V(x + 13f, 711f) }, 2.0f, 0.6f, 0.75f);
            }
            // the electrodes: a dot on the crown each, and its wire going up in a wiggle
            float[] at = { 146f, 122f, 98f, 74f, 50f };
            for (int i = 0; i < at.Length; i++)
            {
                float a = at[i] * Mathf.Deg2Rad;
                var s = new Vector2(cx + 90f * Mathf.Cos(a), by + 2f - 86f * Mathf.Sin(a));
                p.Dot(s, 5.5f);
                float lean = (i - 2) * 9f, top = 58f - Mathf.Abs(i - 2) * 6f;
                var pts = new List<Vector2>();
                for (int j = 0; j <= 6; j++)
                {
                    float u = j / 6f;
                    pts.Add(s + new Vector2(lean * u + 7f * Mathf.Sin(u * 9.5f + i), -top * u - 6f));
                }
                p.Curve(pts.ToArray(), 2.4f, 0.9f);
            }
            // the arrow: a shaft that bows a little, gone over at its tail, and a two-stroke head
            p.Curve(new[] { V(310, 694), V(352, 684), V(400, 680), V(452, 678) }, 3.6f, 1.4f);
            p.Curve(new[] { V(306, 699), V(340, 692), V(372, 687) }, 2.4f, 1.0f);
            p.Curve(new[] { V(428, 661), V(442, 671), V(456, 678) }, 3.6f, 0.8f);
            p.Curve(new[] { V(456, 678), V(442, 688), V(429, 697) }, 3.6f, 0.8f);
            // the computer: a monitor's box in four strokes that cross at the corners, the screen
            // inside with rounded corners, a glint, a neck and a foot
            p.Curve(new[] { V(462, 630), V(540, 626), V(612, 628) }, 3.8f, 1.2f);
            p.Curve(new[] { V(604, 620), V(606, 690), V(603, 745) }, 3.8f, 1.2f);
            p.Curve(new[] { V(612, 737), V(540, 740), V(463, 737) }, 3.8f, 1.2f);
            p.Curve(new[] { V(470, 744), V(467, 680), V(472, 621) }, 3.8f, 1.2f);
            p.Curve(RoundRect(486, 643, 590, 720, 14), 2.8f, 1.2f);
            p.Curve(new[] { V(574, 652), V(580, 660) }, 2.2f, 0.3f);
            p.Curve(new[] { V(566, 653), V(580, 670) }, 2.2f, 0.3f);
            p.Curve(new[] { V(525, 741), V(522, 756) }, 3f, 0.5f);
            p.Curve(new[] { V(553, 741), V(557, 756) }, 3f, 0.5f);
            p.Curve(new[] { V(498, 760), V(540, 757), V(584, 758) }, 3.4f, 0.8f);
        }

        static Vector2 V(float x, float y) => new Vector2(x, y);

        /// Points round an ellipse (y down), from angle a0 to a1 in degrees (0 = right, 90 = top).
        static Vector2[] Arc(float cx, float cy, float rx, float ry, float a0, float a1, int n)
        {
            var pts = new Vector2[n + 1];
            for (int i = 0; i <= n; i++)
            {
                float a = Mathf.Lerp(a0, a1, i / (float)n) * Mathf.Deg2Rad;
                pts[i] = new Vector2(cx + rx * Mathf.Cos(a), cy - ry * Mathf.Sin(a));
            }
            return pts;
        }

        static Vector2[] RoundRect(float x0, float y0, float x1, float y1, float r)
        {
            var pts = new List<Vector2>();
            void Corner(float cx, float cy, float from) { for (int i = 0; i <= 3; i++) { float a = (from + i * 30f) * Mathf.Deg2Rad; pts.Add(new Vector2(cx + r * Mathf.Cos(a), cy - r * Mathf.Sin(a))); } }
            Corner(x0 + r, y0 + r, 90f);    // top left, round to the left side
            Corner(x0 + r, y1 - r, 180f);   // bottom left
            Corner(x1 - r, y1 - r, 270f);   // bottom right
            Corner(x1 - r, y0 + r, 0f);     // top right
            pts.Add(pts[0] + new Vector2(10f, -1.5f));   // the pen runs on a little past where it started
            return pts.ToArray();
        }

        /// A ballpoint: strokes through points (Catmull-Rom), wobbling off the line, the pressure
        /// rising and falling, thin at both ends, the ink skipping a little.
        internal sealed class Pen
        {
            readonly float[] cov; readonly int w, h; readonly System.Random rnd;
            public Pen(float[] cov, int w, int h, int seed) { this.cov = cov; this.w = w; this.h = h; rnd = new System.Random(seed); }
            float R() => (float)rnd.NextDouble();

            public void Curve(Vector2[] pts, float width, float wobble, float strength = 1f)
            {
                var line = new List<Vector2>();
                for (int i = 0; i < pts.Length - 1; i++)
                {
                    Vector2 p0 = pts[Mathf.Max(0, i - 1)], p1 = pts[i], p2 = pts[i + 1], p3 = pts[Mathf.Min(pts.Length - 1, i + 2)];
                    int n = Mathf.Max(2, Mathf.CeilToInt(Vector2.Distance(p1, p2) / 0.5f));
                    for (int j = 0; j < n; j++)
                    {
                        float t = j / (float)n, t2 = t * t, t3 = t2 * t;
                        line.Add(0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3));
                    }
                }
                line.Add(pts[pts.Length - 1]);
                float len = 0f; for (int i = 1; i < line.Count; i++) len += Vector2.Distance(line[i - 1], line[i]);
                float f1 = 6.283f / (40f + 30f * R()), f2 = 6.283f / (13f + 9f * R()), ph1 = R() * 6.283f, ph2 = R() * 6.283f, ph3 = R() * 6.283f;
                float skipPh = R() * 100f;
                float s = 0f;
                for (int i = 0; i < line.Count; i++)
                {
                    if (i > 0) s += Vector2.Distance(line[i - 1], line[i]);
                    var tan = line[Mathf.Min(line.Count - 1, i + 1)] - line[Mathf.Max(0, i - 1)];
                    var nrm = tan.sqrMagnitude > 1e-6f ? new Vector2(-tan.y, tan.x).normalized : Vector2.zero;
                    float off = wobble * (0.65f * Mathf.Sin(s * f1 + ph1) + 0.35f * Mathf.Sin(s * f2 + ph2));
                    float pressure = 0.78f + 0.22f * Mathf.Sin(s * f1 * 0.7f + ph3);
                    float taper = Mathf.Min(Mathf.Clamp01(s / 10f) * 0.6f + 0.4f, Mathf.Clamp01((len - s) / 14f) * 0.7f + 0.3f);
                    float skip = 1f - 0.22f * Mathf.Clamp01(Mathf.Sin(s * 0.21f + skipPh) * Mathf.Sin(s * 0.057f + skipPh * 0.3f) * 2f);
                    Dab(line[i] + nrm * off, 0.5f * width * pressure * taper, strength * skip);
                }
            }

            public void Dot(Vector2 c, float r)
            {
                // a small blob gone round twice: a ring, a darker middle
                for (int i = 0; i <= 24; i++)
                {
                    float a = i / 24f * 6.283f * 1.2f;
                    Dab(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r * (0.8f + 0.1f * Mathf.Sin(a * 3f)), 1.4f, 1f);
                }
                Dab(c, r * 0.5f, 0.85f);
            }

            void Dab(Vector2 c, float r, float a)
            {
                r = Mathf.Max(0.6f, r);
                int x0 = Mathf.FloorToInt(c.x - r - 1), x1 = Mathf.CeilToInt(c.x + r + 1), y0 = Mathf.FloorToInt(c.y - r - 1), y1 = Mathf.CeilToInt(c.y + r + 1);
                for (int y = Mathf.Max(0, y0); y <= Mathf.Min(h - 1, y1); y++)
                    for (int x = Mathf.Max(0, x0); x <= Mathf.Min(w - 1, x1); x++)
                    {
                        float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), c);
                        float v = Mathf.Clamp01(r + 0.5f - d) * a;
                        int k = y * w + x;
                        if (v > cov[k]) cov[k] = v;
                    }
            }
        }
    }
}
