using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace LastLogin.Build
{
    /// Page 47 of "Theory of Digitization" (the cream book's picture, Item_CreamBook) with Ren's
    /// sketch of his headset over it (user, 2026-11-14: "make the drawing better" -- it was a lumpy
    /// semicircle on a hatched box). Tools/prints.py's page is kept at SourceArt/book_p47_python.png;
    /// at build time (FurnishUpper, before the book's picture is made; menu The Last Login > Make
    /// Page 47) this lifts his old doodle off (found by its blue: each row filled across from the
    /// paper either side) and sketches it again with RenNoteArt's ballpoint, in three-quarter view
    /// from above as a boy who draws would: the dome gone over twice, its rubber rim, the smoked
    /// visor hatched, his 14 electrodes (one at the crown, "Cz") each with its lead running back
    /// over the shell to a tied bundle, the bundle off to a little box ("ADC"), shading on the far
    /// side, a glint; "like this" with an arrow, "14 ch?" -> Textures/print_book_p47.png.
    public static class BookPageArt
    {
        const string Src = "SourceArt/book_p47_python.png";
        const string Dst = MatLib.TexDir + "/print_book_p47.png";
        static readonly Color Ink = new Color32(30, 40, 112, 255);   // his blue ballpoint (the underline's)

        [MenuItem("The Last Login/Make Page 47")]
        public static void Make()
        {
            if (!System.IO.File.Exists(Src)) { Debug.LogWarning($"[BookPageArt] {Src} is missing: page 47 stays as it is"); return; }
            var px = TextStamp.Load(Src, out int w, out int h);

            // 1. the old doodle off: his blue (the page's own ink is black), below the text, clear
            //    of the figure on the left
            float Blue(Color c) => c.b - c.r;
            bool Region(int x, int y) => y >= 590 && (x >= 556 || (y >= 848 && x >= 428));
            var mask = new bool[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    if (Region(x, y) && Blue(px[y * w + x]) > -0.075f) mask[y * w + x] = true;
            var grown = new bool[w * h];
            for (int y = 3; y < h - 3; y++)
                for (int x = 3; x < w - 3; x++)
                {
                    if (!Region(x, y)) continue;
                    for (int dy = -3; dy <= 3 && !grown[y * w + x]; dy++)
                        for (int dx = -3; dx <= 3; dx++)
                            if (mask[(y + dy) * w + x + dx]) { grown[y * w + x] = true; break; }
                }
            var rnd = new System.Random(4747);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    if (!grown[y * w + x]) continue;
                    int a = x; while (x < w && grown[y * w + x]) x++;
                    var L = px[y * w + Mathf.Max(0, a - 1)];
                    var R = px[y * w + Mathf.Min(w - 1, x)];
                    for (int i = a; i < x; i++)
                    {
                        float g = ((float)rnd.NextDouble() - 0.5f) * 0.012f;
                        var c = Color.Lerp(L, R, (i - a + 1f) / (x - a + 1f));
                        px[y * w + i] = new Color(c.r + g, c.g + g, c.b + g, px[y * w + i].a);
                    }
                }

            // 2. the sketch
            var cov = new float[w * h];
            var pen = new RenNoteArt.Pen(cov, w, h, 4799);
            Sketch(pen, out var labels);
            using (var ts = new TextStamp(TextStamp.Hand, ("like this", 40, FontStyle.Normal), ("14 ch?", 38, FontStyle.Normal), ("ADC", 27, FontStyle.Normal), ("Cz", 25, FontStyle.Normal)))
                foreach (var l in labels) ts.Draw(cov, w, h, l.text, l.size, FontStyle.Normal, l.at.x, l.at.y, 1f, l.tilt, l.centre);
            TextStamp.Ink(px, cov, Ink, 0.9f);
            TextStamp.Save(px, w, h, Dst);
            AssetDatabase.ImportAsset(Dst);
            Debug.Log($"[BookPageArt] {Dst}: Ren's sketch drawn again");
        }

        // ------------------------------------------------------------------ the helmet

        // where it sits on the page (px, rows from the top), its size, how it's seen
        static readonly Vector2 C = new Vector2(735f, 772f);   // the rim's middle
        const float S = 112f;                                  // the dome's radius
        const float Down = 22f, Turn = -35f;                   // looked down on; its front turned to the left
        const float Tall = 1.18f;                              // a helmet stands taller than half a ball
        // its outline from that view: an ellipse (an upright ellipsoid seen from above, orthographic)
        static readonly float Ry = S * Mathf.Sqrt(Tall * Tall * Mathf.Cos(Down * Mathf.Deg2Rad) * Mathf.Cos(Down * Mathf.Deg2Rad) + Mathf.Sin(Down * Mathf.Deg2Rad) * Mathf.Sin(Down * Mathf.Deg2Rad));

        /// A point on the helmet (x right, y up, z out of its face; the dome's radius 1) on the
        /// page, and how much it faces the eye (> 0: in sight).
        static Vector2 P(Vector3 v, out float facing)
        {
            float cy = Mathf.Cos(Turn * Mathf.Deg2Rad), sy = Mathf.Sin(Turn * Mathf.Deg2Rad);
            float ca = Mathf.Cos(Down * Mathf.Deg2Rad), sa = Mathf.Sin(Down * Mathf.Deg2Rad);
            float x = v.x * cy + v.z * sy, z = -v.x * sy + v.z * cy;
            facing = z * ca + v.y * sa;
            return new Vector2(C.x + S * x, C.y - S * (v.y * ca - z * sa));
        }
        static Vector2 P(Vector3 v) => P(v, out _);
        /// On the dome: `theta` down from the crown, `phi` round from the front (degrees).
        static Vector3 Dome(float theta, float phi)
        {
            float t = theta * Mathf.Deg2Rad, p = phi * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(t) * Mathf.Sin(p), Tall * Mathf.Cos(t), Mathf.Sin(t) * Mathf.Cos(p));
        }
        /// On the band round its rim and the visor under it: `phi` round from the front, `y` up.
        static Vector3 Band(float phi, float y) { float p = phi * Mathf.Deg2Rad; return new Vector3(Mathf.Sin(p), y, Mathf.Cos(p)); }

        static Vector2[] Pts(int n, System.Func<float, Vector2> f) { var a = new Vector2[n + 1]; for (int i = 0; i <= n; i++) a[i] = f(i / (float)n); return a; }

        static void Sketch(RenNoteArt.Pen p, out List<(string text, int size, Vector2 at, float tilt, bool centre)> labels)
        {
            labels = new List<(string, int, Vector2, float, bool)>();
            // the dome's outline (a sphere's is a circle; above the rim's ends), gone over twice,
            // the second time not quite all the way round
            p.Curve(TextStamp.Arc(C.x, C.y, S, Ry, -3f, 183f, 30), 3.6f, 1.3f);
            p.Curve(TextStamp.Arc(C.x + 1.5f, C.y - 1f, S - 2.5f, Ry - 2f, 168f, 22f, 26), 2.6f, 1.5f, 0.8f);
            // the rim: the front of a rubber edge (two lines, the inner a little lower), the far
            // side hidden under the dome
            float front = -Turn;   // the phi that faces the eye
            p.Curve(Pts(28, u => P(Band(front - 92f + 184f * u, 0f))), 3.6f, 0.9f);
            p.Curve(Pts(28, u => P(Band(front - 88f + 176f * u, -0.075f))), 2.6f, 0.8f);
            // the visor under the rim at the front: its far side lost round the edge, hatched
            const float V0 = -55f, V1 = 64f, VD = -0.36f;
            p.Curve(Pts(22, u => P(Band(Mathf.Lerp(V0, V1, u), VD))), 3.2f, 1.0f);
            p.Curve(new[] { P(Band(V1, -0.07f)), P(Band(V1 + 1.5f, VD * 0.55f)), P(Band(V1, VD)) }, 3.0f, 0.6f);
            for (float ph = V0 + 6f; ph < V1 - 4f; ph += 8.5f)
            {
                var a = P(Band(ph + 6f, -0.1f)); var b = P(Band(ph - 4f, VD + 0.03f));
                p.Curve(new[] { a, Vector2.Lerp(a, b, 0.5f) + new Vector2(0.8f, 0f), b }, 1.9f, 0.4f, 0.8f);
            }
            // a glint on the visor (left white) and on the shell
            p.Curve(TextStamp.Arc(C.x - 6f, C.y + 4f, S * 0.7f, Ry * 0.66f, 128f, 152f, 6), 2.2f, 0.4f, 0.85f);
            // shading on the far side: short strokes in from the outline, following it
            for (int i = 0; i < 9; i++)
            {
                float t = (12f + i * 7.5f) * Mathf.Deg2Rad, r0 = S - 5f, len = 17f + 9f * Mathf.Sin(i * 1.7f) * 0.5f;
                var o = new Vector2(C.x + r0 * Mathf.Cos(t), C.y - r0 * Ry / S * Mathf.Sin(t));
                var dir = new Vector2(-Mathf.Cos(t) - 0.55f * Mathf.Sin(t), Mathf.Sin(t) - 0.55f * Mathf.Cos(t)).normalized;
                p.Curve(new[] { o, o + dir * len }, 1.8f, 0.3f, 0.75f);
            }

            // his 14 electrodes (the 10-20 places he could reach): the crown, two rings; those in sight
            var spots = new List<(float th, float ph, string name)> { (0f, 0f, "Cz") };
            for (int i = 0; i < 6; i++) spots.Add((38f, i * 60f, null));
            for (int i = 0; i < 6; i++) spots.Add((68f, 30f + i * 60f, null));
            spots.Add((70f, 0f, null));
            // where the leads leave the shell, a little way down its far side
            var exit = new Vector2(C.x + S * Mathf.Cos(32f * Mathf.Deg2Rad), C.y - Ry * Mathf.Sin(32f * Mathf.Deg2Rad));
            int k = 0;
            foreach (var (th, ph, name) in spots)
            {
                var s = P(Dome(th, ph), out float facing);
                if (facing < 0.12f) continue;
                // the cup: a small ring gone round once and a bit, its middle filled
                p.Dot(s, 6.2f);
                p.Curve(TextStamp.Arc(s.x, s.y, 7.6f, 6.4f, 200f, 560f, 14), 1.8f, 0.3f);
                if (name != null) labels.Add((name, 25, s + new Vector2(12f, -9f), -0.02f, false));
                // its lead back over the shell, bowed outward, to where they leave it together
                var mid = Vector2.Lerp(s, exit, 0.5f);
                var off = (mid - C).normalized * (10f + 4f * (k % 3));
                p.Curve(new[] { s, mid + off, exit + new Vector2(-2f + (k % 4) * 1.4f, -1f + (k % 3) * 1.6f) }, 1.9f, 0.6f, 0.85f);
                k++;
            }
            // the bundle: three strands off the shell, round and down to his box, a tie on it
            var box0 = new Vector2(885f, 834f); var box1 = new Vector2(970f, 878f);
            for (int i = -1; i <= 1; i++)
                p.Curve(new[] { exit + new Vector2(0f, i * 2.5f), exit + new Vector2(40f, 14f + i * 3f), new Vector2(898f + i * 3f, 768f), new Vector2(918f + i * 3.5f, box0.y - 1f) }, 2.3f, 0.7f);
            var tie = new Vector2(886f, 752f);
            p.Curve(new[] { tie + new Vector2(-8f, -4f), tie + new Vector2(9f, 5f) }, 3.4f, 0.2f);
            // the box: four strokes crossing at the corners, a lid line, its pins
            p.Curve(new[] { new Vector2(box0.x - 6f, box0.y), new Vector2(box1.x + 5f, box0.y - 1f) }, 3.0f, 0.6f);
            p.Curve(new[] { new Vector2(box1.x, box0.y - 5f), new Vector2(box1.x + 1f, box1.y + 4f) }, 3.0f, 0.6f);
            p.Curve(new[] { new Vector2(box1.x + 4f, box1.y), new Vector2(box0.x - 4f, box1.y + 1f) }, 3.0f, 0.6f);
            p.Curve(new[] { new Vector2(box0.x, box1.y + 5f), new Vector2(box0.x - 1f, box0.y - 4f) }, 3.0f, 0.6f);
            for (float x = box0.x + 10f; x < box1.x - 4f; x += 11f)
                p.Curve(new[] { new Vector2(x, box1.y + 1f), new Vector2(x, box1.y + 8f) }, 1.8f, 0.1f, 0.85f);
            labels.Add(("ADC", 27, new Vector2((box0.x + box1.x) / 2f, box1.y - 12f), 0f, true));
            labels.Add(("14 ch?", 38, new Vector2(927f, 922f), -0.03f, true));

            // "like this", an arrow from it to the visor
            labels.Add(("like this", 40, new Vector2(448f, 908f), -0.02f, false));
            var tip = P(Band(V0 + 10f, VD * 0.6f)) + new Vector2(-14f, 6f);
            var tail = new Vector2(600f, 892f);
            p.Curve(new[] { tail, Vector2.Lerp(tail, tip, 0.5f) + new Vector2(-8f, 6f), tip }, 3.0f, 0.8f);
            var back = (tail - tip).normalized; var side = new Vector2(-back.y, back.x);
            p.Curve(new[] { tip + back * 16f + side * 9f, tip }, 3.0f, 0.3f);
            p.Curve(new[] { tip, tip + back * 16f - side * 9f }, 3.0f, 0.3f);
        }
    }
}
