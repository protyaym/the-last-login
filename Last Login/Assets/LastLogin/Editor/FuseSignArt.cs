using UnityEditor;
using UnityEngine;
using K = LastLogin.PaintKit;

namespace LastLogin.Build
{
    /// The label on the fuse box's door in the hall (user, 2026-11-14: "just put caution with an
    /// electricity logo, yellow thunder one. But it needs to look like a fuse box"), drawn in C# at
    /// build time (Chapter1.FuseBox; menu The Last Login > Make Fuse Box Sign) over
    /// Textures/print_fuse_plate.png (prints.py's plain "FUSES" plate before; no PIL on this PC):
    /// an enamelled steel plate, riveted, with the electrical-hazard sign -- a yellow triangle in a
    /// heavy black border, a black lightning bolt -- over a black band reading CAUTION in yellow,
    /// and FUSE BOX under it. A little worn: chips at the corners, grime, scuffs. Big and plain, to
    /// read by torchlight from the hall.
    public static class FuseSignArt
    {
        public const string Dst = MatLib.TexDir + "/print_fuse_plate.png";
        public const int W = 480, H = 560;   // 16 x 18.7 cm on the door (Chapter1)
        const float Smooth = 0.1f;
        static readonly Color Cream = new Color(0.92f, 0.89f, 0.8f), Yellow = new Color(0.98f, 0.77f, 0.04f), Black = new Color(0.07f, 0.065f, 0.06f);

        [MenuItem("The Last Login/Make Fuse Box Sign")]
        public static void Make()
        {
            var px = new Color[W * H];   // rows from the top
            // the triangle: apex, base, corners rounded; its border; the bolt inside
            var apex = new Vector2(240f, 34f);
            float baseY = 296f, halfBase = 150f;
            var bl = new Vector2(apex.x - halfBase, baseY); var br = new Vector2(apex.x + halfBase, baseY);
            Vector2[] bolt = Bolt(new Vector2(192f, 128f), new Vector2(96f, 148f));
            var rnd = new System.Random(812);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    // the plate: cream enamel, a fine printed rule round it
                    float n = K.Fbm(x * 0.02f, y * 0.02f, 17, 4);
                    var c = Cream * (0.95f + 0.07f * n);
                    float rule = Mathf.Abs(RoundBox(p, new Vector2(W / 2f, H / 2f), new Vector2(W / 2f - 14f, H / 2f - 14f), 10f));
                    c = Color.Lerp(c, Black, Cov(rule - 1.6f));
                    // the band: black, CAUTION goes on it in yellow
                    float band = RoundBox(p, new Vector2(W / 2f, 372f), new Vector2(W / 2f - 26f, 46f), 6f);
                    c = Color.Lerp(c, Black, Cov(band));
                    // the sign: border, yellow, the bolt
                    float tri = Triangle(p, apex, bl, br) - 10f;   // rounded by 10
                    c = Color.Lerp(c, Black, Cov(tri));
                    c = Color.Lerp(c, Yellow * (0.96f + 0.06f * n), Cov(tri + 21f));
                    c = Color.Lerp(c, Black, Cov(Poly(p, bolt)));
                    c.a = 1f;
                    px[y * W + x] = c;
                }
            // the words
            var cov = new float[W * H];
            var covY = new float[W * H];
            using (var ts = new TextStamp(TextStamp.Heavy, ("CAUTION", 76, FontStyle.Bold), ("FUSE BOX", 50, FontStyle.Bold)))
            {
                ts.Draw(covY, W, H, "CAUTION", 76, FontStyle.Bold, W / 2f, 400f, 1f, 0f, true);
                ts.Draw(cov, W, H, "FUSE BOX", 50, FontStyle.Bold, W / 2f, 488f, 1f, 0f, true);
            }
            TextStamp.Ink(px, covY, Yellow, 1f);
            TextStamp.Ink(px, cov, Black, 0.95f);
            // rivets in the corners
            foreach (var r in new[] { new Vector2(30f, 30f), new Vector2(W - 30f, 30f), new Vector2(30f, H - 30f), new Vector2(W - 30f, H - 30f) })
                for (int y = (int)r.y - 12; y <= (int)r.y + 12; y++)
                    for (int x = (int)r.x - 12; x <= (int)r.x + 12; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), r);
                        float a = Cov(d - 9f);
                        if (a <= 0f) continue;
                        float lit = Mathf.Clamp01(0.55f - (x - r.x + y - r.y) / 26f);   // lit from the top left
                        px[y * W + x] = Color.Lerp(px[y * W + x], Color.Lerp(new Color(0.3f, 0.29f, 0.27f), new Color(0.75f, 0.73f, 0.68f), lit), a);
                    }
            // wear: grime toward the bottom and the edges, chips off the enamel at the corners, scuffs
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int k = y * W + x;
                    float ex = Mathf.Min(x, W - 1 - x), ey = Mathf.Min(y, H - 1 - y);
                    float grime = 0.1f * LastLogin.PaintKit.Smooth(0.55f, 1f, y / (float)H) + 0.12f * (1f - Mathf.Clamp01(Mathf.Min(ex, ey) / 24f));
                    grime *= 0.6f + 0.8f * K.Fbm(x * 0.05f, y * 0.05f, 23, 3);
                    var c = px[k] * (1f - grime);
                    float chip = K.Fbm(x * 0.09f, y * 0.09f, 29, 3);
                    if (Mathf.Min(ex, ey) < 12f && chip > 0.72f) c = Color.Lerp(c, new Color(0.5f, 0.48f, 0.45f), 0.8f * Mathf.Clamp01((chip - 0.72f) * 10f));
                    c.a = Smooth;
                    px[k] = c;
                }
            for (int s = 0; s < 14; s++)
            {
                float x0 = (float)rnd.NextDouble() * W, y0 = (float)rnd.NextDouble() * H, ang = (float)(rnd.NextDouble() * Mathf.PI), len = 20f + 50f * (float)rnd.NextDouble();
                for (float t = 0f; t < len; t += 0.7f)
                {
                    int x = Mathf.RoundToInt(x0 + Mathf.Cos(ang) * t), y = Mathf.RoundToInt(y0 + Mathf.Sin(ang) * t);
                    if (x < 0 || y < 0 || x >= W || y >= H) continue;
                    var c = px[y * W + x]; float a = c.a;
                    c = Color.Lerp(c, Color.white, 0.12f); c.a = a;
                    px[y * W + x] = c;
                }
            }
            TextStamp.Save(px, W, H, Dst);
            AssetDatabase.ImportAsset(Dst);
            Debug.Log($"[FuseSignArt] {Dst}");
        }

        /// A lightning bolt in the box at `o`, `size` (the hazard sign's: a zigzag, an arrow's point
        /// at the bottom), rows from the top.
        static Vector2[] Bolt(Vector2 o, Vector2 size)
        {
            Vector2[] u = { new Vector2(0.60f, 0f), new Vector2(0.86f, 0f), new Vector2(0.58f, 0.38f), new Vector2(0.80f, 0.38f),
                            new Vector2(0.30f, 1f), new Vector2(0.43f, 0.55f), new Vector2(0.18f, 0.55f) };
            var p = new Vector2[u.Length];
            for (int i = 0; i < u.Length; i++) p[i] = o + Vector2.Scale(u[i], size);
            return p;
        }

        // ------------------------------------------------------------------ distance fields (px, < 0 inside)

        static float Cov(float d) => Mathf.Clamp01(0.5f - d);

        static float RoundBox(Vector2 p, Vector2 c, Vector2 half, float r)
        {
            var q = new Vector2(Mathf.Abs(p.x - c.x) - half.x + r, Mathf.Abs(p.y - c.y) - half.y + r);
            return new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - r;
        }

        static float Segment(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return (p - (a + ab * t)).magnitude;
        }

        /// Signed distance to a polygon (any winding): the nearest edge, negative inside.
        static float Poly(Vector2 p, Vector2[] v)
        {
            float d = float.MaxValue; bool inside = false;
            for (int i = 0, j = v.Length - 1; i < v.Length; j = i++)
            {
                d = Mathf.Min(d, Segment(p, v[j], v[i]));
                if ((v[i].y > p.y) != (v[j].y > p.y) && p.x < (v[j].x - v[i].x) * (p.y - v[i].y) / (v[j].y - v[i].y) + v[i].x) inside = !inside;
            }
            return inside ? -d : d;
        }

        static float Triangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c) => Poly(p, new[] { a, b, c });
    }
}
