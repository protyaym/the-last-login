using System;
using System.Collections.Generic;
using UnityEngine;

namespace LastLogin.Build
{
    /// Reusable pieces of furniture, built into an MB in local space (origin on the floor,
    /// +z = the way the piece faces). Place with mb.Push(pos, yaw).
    public static class Props
    {
        static Material M(string n) => MatLib.Get(n);

        // ------------------------------------------------------------------ dust sheet

        /// A cloth thrown over furniture and left for years. The shape follows `top(x, z)` (the
        /// furniture's upper surface, local coords) within a rounded footprint, then falls to the
        /// floor with folds and a slight flare at the hem.
        public static void Sheet(MB mb, Vector2 half, Func<float, float, float> top, float floor = 0f, int seed = 1,
                                 float corner = 0.12f, float flare = 0.05f, float folds = 1f, Material mat = null, float hemGap = 0.004f)
        {
            mat = mat ?? M("mat_sheet");
            var rng = new System.Random(seed);
            float ph1 = (float)rng.NextDouble() * 10f, ph2 = (float)rng.NextDouble() * 10f, ph3 = (float)rng.NextDouble() * 10f;
            // perimeter of a rounded rectangle, clockwise seen from above
            var per = new List<Vector2>(); var nrm = new List<Vector2>();
            float rc = Mathf.Min(corner, Mathf.Min(half.x, half.y) * 0.9f);
            int segC = 6;
            Vector2[] cs = { new Vector2(half.x - rc, -(half.y - rc)), new Vector2(-(half.x - rc), -(half.y - rc)), new Vector2(-(half.x - rc), half.y - rc), new Vector2(half.x - rc, half.y - rc) };
            float[] a0 = { 0f, -Mathf.PI / 2, -Mathf.PI, -1.5f * Mathf.PI };
            for (int c = 0; c < 4; c++)
            {
                Vector2 next = cs[(c + 1) % 4];
                for (int i = 0; i <= segC; i++)
                {
                    float a = a0[c] - i / (float)segC * Mathf.PI / 2;
                    Vector2 d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    per.Add(cs[c] + d * rc); nrm.Add(d);
                }
                // straight edge to the next corner, subdivided
                Vector2 from = per[per.Count - 1];
                float ang = a0[c] - Mathf.PI / 2;
                Vector2 dn = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                Vector2 to = next + dn * rc;
                int steps = Mathf.Max(1, Mathf.CeilToInt((to - from).magnitude / 0.05f));
                for (int i = 1; i < steps; i++) { per.Add(Vector2.Lerp(from, to, i / (float)steps)); nrm.Add(dn); }
            }
            per.Add(per[0]); nrm.Add(nrm[0]);
            int N = per.Count;
            // arc length
            var arc = new float[N];
            for (int i = 1; i < N; i++) arc[i] = arc[i - 1] + (per[i] - per[i - 1]).magnitude;

            float H(float x, float z)
            {
                float s = 0.045f;
                return (top(x, z) * 2 + top(x + s, z) + top(x - s, z) + top(x, z + s) + top(x, z - s)) / 6f;
            }

            int J = 14, I = 16;
            var P = new Vector3[N, J + I + 1];
            var T = new Vector2[N, J + I + 1];
            for (int k = 0; k < N; k++)
            {
                float along = 0; Vector3 prev = Vector3.zero;
                float yEdge = H(per[k].x, per[k].y);
                for (int j = 0; j <= J; j++)
                {
                    float s = Mathf.Max(0.004f, j / (float)J);
                    Vector2 q = per[k] * s;
                    float y = H(q.x, q.y) + 0.006f;
                    // slight sag between supports
                    y -= 0.008f * Mathf.Sin(s * Mathf.PI);
                    var p = new Vector3(q.x, y, q.y);
                    if (j > 0) along += (p - prev).magnitude;
                    P[k, j] = p; T[k, j] = new Vector2(q.x, q.y); prev = p;
                }
                float drop = yEdge - floor;
                for (int i = 1; i <= I; i++)
                {
                    float t = i / (float)I;
                    // rounded shoulder over the edge, then a straight fall with folds and flare
                    float sh = Mathf.Sin(Mathf.Min(1f, t * 4f) * Mathf.PI / 2) * 0.018f;
                    float fold = folds * t * t * (0.022f * Mathf.Sin(arc[k] * 9.5f + ph1) + 0.012f * Mathf.Sin(arc[k] * 23f + ph2) + 0.008f * Mathf.Sin(arc[k] * 4.1f + ph3));
                    float out_ = sh + flare * t * t * t + fold;
                    float y = floor + hemGap + drop * (1 - t) - 0.012f * Mathf.Sin(t * Mathf.PI) * 0;
                    if (i == I) out_ += 0.01f;
                    var p = new Vector3(per[k].x + nrm[k].x * out_, y, per[k].y + nrm[k].y * out_);
                    along += (p - prev).magnitude;
                    P[k, J + i] = p; T[k, J + i] = new Vector2(arc[k], yEdge - y + 0.3f); prev = p;
                }
            }
            mb.Grid(mat, P, T, false);
        }

        public static Func<float, float, float> BoxTop(float hx, float hz, float h) => (x, z) => Mathf.Abs(x) <= hx && Mathf.Abs(z) <= hz ? h : h;

        // ------------------------------------------------------------------ furniture

        public static void Table(MB mb, Vector3 size, Material top, Material legs, float legW = 0.055f, bool apron = true, bool turned = false)
        {
            float th = 0.03f;
            mb.Bevel(new Vector3(0, size.y - th / 2, 0), new Vector3(size.x, th, size.z), 0.008f, top);
            float lx = size.x / 2 - legW / 2 - 0.04f, lz = size.z / 2 - legW / 2 - 0.04f;
            foreach (int sx in new[] { -1, 1 })
                foreach (int sz in new[] { -1, 1 })
                {
                    var b = new Vector3(sx * lx, 0, sz * lz);
                    if (turned)
                        mb.Lathe(b, new[] { new Vector2(0.018f, 0), new Vector2(0.022f, 0.04f), new Vector2(0.016f, 0.1f), new Vector2(0.026f, size.y * 0.45f), new Vector2(0.018f, size.y * 0.6f),
                                            new Vector2(0.024f, size.y - th - 0.12f), new Vector2(legW / 2, size.y - th - 0.1f), new Vector2(legW / 2, size.y - th) }, legs, 12, false);
                    else
                        mb.Box(b + Vector3.up * (size.y - th) / 2, new Vector3(legW, size.y - th, legW), legs);
                }
            if (apron)
            {
                mb.Box(new Vector3(0, size.y - th - 0.05f, lz), new Vector3(2 * lx, 0.09f, 0.02f), legs);
                mb.Box(new Vector3(0, size.y - th - 0.05f, -lz), new Vector3(2 * lx, 0.09f, 0.02f), legs);
                mb.Box(new Vector3(lx, size.y - th - 0.05f, 0), new Vector3(0.02f, 0.09f, 2 * lz), legs);
                mb.Box(new Vector3(-lx, size.y - th - 0.05f, 0), new Vector3(0.02f, 0.09f, 2 * lz), legs);
            }
        }

        public static void RoundTable(MB mb, float r, float h, Material top, Material baseM)
        {
            mb.Cyl(new Vector3(0, h - 0.03f, 0), r, 0.03f, top, 36);
            mb.Lathe(Vector3.zero, new[] { new Vector2(0, 0), new Vector2(0.24f, 0), new Vector2(0.22f, 0.03f), new Vector2(0.07f, 0.08f), new Vector2(0.045f, 0.25f),
                                           new Vector2(0.06f, h * 0.6f), new Vector2(0.04f, h - 0.1f), new Vector2(0.12f, h - 0.04f), new Vector2(0.0f, h - 0.03f) }, baseM, 20);
        }

        public static void Chair(MB mb, Material wood, Material seat = null, float h = 0.45f, bool spindles = true)
        {
            seat = seat ?? wood;
            float w = 0.42f, d = 0.42f;
            foreach (int sx in new[] { -1, 1 })
            {
                mb.Box(new Vector3(sx * (w / 2 - 0.02f), h / 2, d / 2 - 0.02f), new Vector3(0.035f, h, 0.035f), wood);
                // back legs continue up into the back posts, raked
                mb.Push(new Vector3(sx * (w / 2 - 0.02f), 0, -d / 2 + 0.02f), Quaternion.Euler(-5, 0, 0));
                mb.Box(new Vector3(0, 0.47f, 0), new Vector3(0.035f, 0.94f, 0.035f), wood);
                mb.Pop();
            }
            mb.Bevel(new Vector3(0, h + 0.015f, 0.01f), new Vector3(w, 0.03f, d), 0.01f, seat);
            foreach (float y in new[] { 0.12f, 0.12f })
            {
                mb.Box(new Vector3(0, y, d / 2 - 0.02f), new Vector3(w - 0.04f, 0.02f, 0.02f), wood);
                mb.Box(new Vector3(0, y, -d / 2 + 0.02f), new Vector3(w - 0.04f, 0.02f, 0.02f), wood);
            }
            mb.Push(new Vector3(0, 0, -d / 2 + 0.02f), Quaternion.Euler(-5, 0, 0));
            mb.Bevel(new Vector3(0, 0.88f, 0), new Vector3(w, 0.08f, 0.025f), 0.008f, wood);
            if (spindles)
                for (int i = -2; i <= 2; i++) mb.Box(new Vector3(i * 0.07f, 0.66f, 0), new Vector3(0.018f, 0.38f, 0.015f), wood);
            mb.Bevel(new Vector3(0, 0.5f, 0), new Vector3(w - 0.03f, 0.04f, 0.022f), 0.006f, wood);
            mb.Pop();
        }

        /// A chest of drawers: n rows of drawers, knobs.
        public static void Drawers(MB mb, Vector3 size, int rows, int cols, Material body, Material knob, float plinth = 0.08f, bool top = true)
        {
            mb.Bevel(new Vector3(0, plinth + (size.y - plinth) / 2, 0), new Vector3(size.x, size.y - plinth, size.z), 0.006f, body);
            mb.Box(new Vector3(0, plinth / 2, 0.01f), new Vector3(size.x - 0.04f, plinth, size.z - 0.04f), body);
            if (top) mb.Bevel(new Vector3(0, size.y + 0.012f, 0.005f), new Vector3(size.x + 0.03f, 0.025f, size.z + 0.03f), 0.008f, body);
            float fh = (size.y - plinth - 0.04f) / rows, fw = (size.x - 0.04f) / cols;
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < cols; c++)
                {
                    float cx = -size.x / 2 + 0.02f + fw * (c + 0.5f), cy = plinth + 0.02f + fh * (r + 0.5f);
                    mb.Bevel(new Vector3(cx, cy, size.z / 2 + 0.006f), new Vector3(fw - 0.012f, fh - 0.012f, 0.014f), 0.004f, body);
                    foreach (float kx in cols == 1 && size.x > 0.6f ? new[] { cx - fw * 0.28f, cx + fw * 0.28f } : new[] { cx })
                    {
                        mb.Push(new Vector3(kx, cy, size.z / 2 + 0.013f), Quaternion.Euler(90, 0, 0));
                        mb.Lathe(Vector3.zero, new[] { new Vector2(0.012f, 0), new Vector2(0.006f, 0.012f), new Vector2(0.016f, 0.02f), new Vector2(0.014f, 0.028f), new Vector2(0, 0.03f) }, knob, 12);
                        mb.Pop();
                    }
                }
        }

        /// `liftShelf` / `liftBook` (shelf from the bottom, book from the shelf's local -x end):
        /// that book is left out of the mesh and handed to `lifted` (bottom centre, size, spine,
        /// lean) to be built on its own -- a book that can be picked up. The rest stay as they were.
        public static void Bookshelf(MB mb, Vector3 size, int shelves, Material body, int seed, float fill = 0.85f, float backTone = 0.8f,
                                     int liftShelf = -1, int liftBook = -1, System.Action<Vector3, Vector3, int, float> lifted = null)
        {
            float t = 0.02f;
            mb.BoxMin(new Vector3(-size.x / 2, 0, -size.z / 2), new Vector3(-size.x / 2 + t, size.y, size.z / 2), body);
            mb.BoxMin(new Vector3(size.x / 2 - t, 0, -size.z / 2), new Vector3(size.x / 2, size.y, size.z / 2), body);
            mb.BoxMin(new Vector3(-size.x / 2, 0, -size.z / 2), new Vector3(size.x / 2, size.y, -size.z / 2 + 0.008f), body);
            mb.BoxMin(new Vector3(-size.x / 2, 0, size.z / 2 - 0.02f), new Vector3(size.x / 2, 0.07f, size.z / 2), body);
            var rng = new System.Random(seed);
            for (int s = 0; s <= shelves; s++)
            {
                float y = s == 0 ? 0.07f : 0.07f + s * (size.y - 0.07f) / shelves;
                mb.BoxMin(new Vector3(-size.x / 2 + t, y - t, -size.z / 2 + 0.008f), new Vector3(size.x / 2 - t, y, size.z / 2), body);
                if (s == shelves) break;
                float hmax = (size.y - 0.07f) / shelves - 0.03f;
                float x = -size.x / 2 + t + 0.005f;
                int n = 0;
                while (x < size.x / 2 - t - 0.03f)
                {
                    if (rng.NextDouble() > fill) { x += 0.05f + (float)rng.NextDouble() * 0.1f; continue; }
                    float bw = 0.018f + (float)rng.NextDouble() * 0.035f;
                    float bh = Mathf.Min(hmax, 0.17f + (float)rng.NextDouble() * 0.12f);
                    float bd = Mathf.Min(size.z - 0.03f, 0.13f + (float)rng.NextDouble() * 0.08f);
                    if (x + bw > size.x / 2 - t) break;
                    int idx = rng.Next(16);
                    float lean = rng.NextDouble() < 0.08 ? (float)(rng.NextDouble() * 12 - 6) : 0;
                    var at = new Vector3(x + bw / 2, y, size.z / 2 - 0.012f - bd / 2);
                    if (s == liftShelf && n == liftBook && lifted != null) lifted(at, new Vector3(bw, bh, bd), idx, lean);
                    else Book(mb, at, new Vector3(bw, bh, bd), idx, lean);
                    n++;
                    x += bw + 0.001f;
                }
            }
        }

        /// A book standing on a shelf; spine faces +z. idx picks a spine from the atlas.
        public static void Book(MB mb, Vector3 bottomCentre, Vector3 size, int idx, float lean = 0)
        {
            var spine = M("print_books");
            var page = MatLib.Solid("book_pages", new Color(0.86f, 0.83f, 0.74f), 0.1f);
            var cover = SpineColour(idx);
            mb.Push(bottomCentre, Quaternion.Euler(0, 0, lean));
            mb.Box(new Vector3(0, size.y / 2, -0.004f), new Vector3(size.x * 0.9f, size.y - 0.008f, size.z - 0.008f), page);
            mb.Box(new Vector3(-size.x / 2 + 0.0015f, size.y / 2, 0), new Vector3(0.003f, size.y, size.z), cover);
            mb.Box(new Vector3(size.x / 2 - 0.0015f, size.y / 2, 0), new Vector3(0.003f, size.y, size.z), cover);
            // spine with UVs into the atlas column
            float u0 = idx / 16f + 0.002f, u1 = (idx + 1) / 16f - 0.002f;
            var p0 = new Vector3(-size.x / 2, 0, size.z / 2); var p1 = new Vector3(size.x / 2, 0, size.z / 2);
            var P = new Vector3[2, 2] { { p0, p0 + Vector3.up * size.y }, { p1, p1 + Vector3.up * size.y } };
            var T = new Vector2[2, 2] { { new Vector2(u0, 0.03f), new Vector2(u0, 0.97f) }, { new Vector2(u1, 0.03f), new Vector2(u1, 0.97f) } };
            mb.Grid(spine, P, T, true);
            mb.Pop();
        }

        static readonly Color[] Spines = {
            new Color(0.47f,0.12f,0.12f), new Color(0.12f,0.2f,0.43f), new Color(0.16f,0.35f,0.2f), new Color(0.78f,0.67f,0.35f), new Color(0.24f,0.24f,0.24f),
            new Color(0.08f,0.08f,0.16f), new Color(0.59f,0.35f,0.12f), new Color(0.35f,0.12f,0.35f), new Color(0.12f,0.39f,0.43f), new Color(0.67f,0.24f,0.12f),
            new Color(0.27f,0.27f,0.43f), new Color(0.78f,0.78f,0.75f), new Color(0.43f,0.16f,0.16f), new Color(0.75f,0.55f,0.24f), new Color(0.16f,0.16f,0.16f), new Color(0.2f,0.31f,0.24f) };
        static Material SpineColour(int i) => MatLib.Solid("bookcover_" + i, Spines[i % 16], 0.3f);

        /// A picture/print on a wall: faces +z at local origin (centre), with a frame.
        public static void Framed(MB mb, string print, Vector2 size, float frame, Material frameMat, float depth = 0.02f)
        {
            var art = M(print);
            FitQuad(mb, art, new Vector3(0, 0, depth + 0.001f), size);
            if (frame <= 0) return;
            float w = size.x / 2, h = size.y / 2, f = frame;
            mb.Bevel(new Vector3(0, h + f / 2, depth / 2 + 0.004f), new Vector3(size.x + 2 * f, f, depth + 0.008f), 0.004f, frameMat);
            mb.Bevel(new Vector3(0, -h - f / 2, depth / 2 + 0.004f), new Vector3(size.x + 2 * f, f, depth + 0.008f), 0.004f, frameMat);
            mb.Bevel(new Vector3(w + f / 2, 0, depth / 2 + 0.004f), new Vector3(f, size.y, depth + 0.008f), 0.004f, frameMat);
            mb.Bevel(new Vector3(-w - f / 2, 0, depth / 2 + 0.004f), new Vector3(f, size.y, depth + 0.008f), 0.004f, frameMat);
            mb.Box(new Vector3(0, 0, depth / 2), new Vector3(size.x, size.y, depth), MatLib.Solid("frame_back", new Color(0.45f, 0.36f, 0.26f), 0.1f), 16);
        }

        /// A quad showing a whole print (UV 0..1), centred at c, facing +z.
        public static void FitQuad(MB mb, Material m, Vector3 c, Vector2 size, bool flipU = false)
        {
            float w = size.x / 2, h = size.y / 2;
            // first index runs toward -x (the viewer's right when looking at the +z face), so
            // the quad faces +z and u increases left-to-right as seen by that viewer
            var P = new Vector3[2, 2] { { c + new Vector3(w, -h, 0), c + new Vector3(w, h, 0) }, { c + new Vector3(-w, -h, 0), c + new Vector3(-w, h, 0) } };
            float ua = flipU ? 1 : 0, ub = flipU ? 0 : 1;
            var T = new Vector2[2, 2] { { new Vector2(ua, 0), new Vector2(ua, 1) }, { new Vector2(ub, 0), new Vector2(ub, 1) } };
            mb.Grid(m, P, T, false);
        }

        /// A pinned sheet of paper, slightly curled at the corners.
        public static void Paper(MB mb, Material m, Vector3 c, Vector2 size, float curl = 0.006f, int seed = 0)
        {
            int nu = 6, nv = 6;
            var P = new Vector3[nu, nv]; var T = new Vector2[nu, nv];
            var r = new System.Random(seed);
            float ph = (float)r.NextDouble() * 6;
            for (int i = 0; i < nu; i++)
                for (int j = 0; j < nv; j++)
                {
                    float u = i / (nu - 1f), v = j / (nv - 1f);
                    float edge = Mathf.Max(Mathf.Abs(u - 0.5f), Mathf.Abs(v - 0.5f)) * 2;
                    float z = curl * Mathf.Pow(Mathf.Max(0, edge - 0.5f) * 2, 2) * (1 + 0.5f * Mathf.Sin(u * 4 + v * 3 + ph)) * (v > 0.5f ? 0.5f : 1f);
                    P[i, j] = c + new Vector3((0.5f - u) * size.x, (v - 0.5f) * size.y, 0.001f + z);
                    T[i, j] = new Vector2(u, v);
                }
            mb.Grid(m, P, T, false);
        }

        public static void Pin(MB mb, Vector3 p, Color c)
        {
            var m = MatLib.Solid("pin_" + ColorUtility.ToHtmlStringRGB(c), c, 0.6f);
            mb.Push(p, Quaternion.Euler(90, 0, 0));
            mb.Lathe(Vector3.zero, new[] { new Vector2(0.0f, 0f), new Vector2(0.006f, 0.0f), new Vector2(0.004f, 0.008f), new Vector2(0.006f, 0.012f), new Vector2(0.0f, 0.014f) }, m, 10);
            mb.Pop();
        }

        /// Cardboard box with folded flaps; label decal optional on the +z side.
        public static void CardBox(MB mb, Vector3 size, string label = null, bool open = false, int seed = 0)
        {
            var cb = M("mat_cardboard");
            var tape = MatLib.Solid("packing_tape", new Color(0.62f, 0.5f, 0.3f), 0.6f);
            if (!open)
            {
                mb.Bevel(new Vector3(0, size.y / 2, 0), size, 0.004f, cb);
                mb.Box(new Vector3(0, size.y + 0.0006f, 0), new Vector3(0.05f, 0.001f, size.z + 0.004f), tape);
                mb.Box(new Vector3(0, size.y - 0.07f, size.z / 2 + 0.0006f), new Vector3(0.05f, 0.14f, 0.001f), tape);
                mb.Box(new Vector3(0, 0.001f, 0), new Vector3(size.x + 0.002f, 0.002f, size.z + 0.002f), cb);
                // seam line on top
                mb.Box(new Vector3(0, size.y + 0.0003f, 0), new Vector3(size.x - 0.01f, 0.0005f, 0.003f), MatLib.Solid("box_seam", new Color(0.25f, 0.2f, 0.14f), 0.1f));
            }
            else
            {
                float t = 0.005f;
                mb.BoxMin(new Vector3(-size.x / 2, 0, -size.z / 2), new Vector3(size.x / 2, t, size.z / 2), cb);
                mb.BoxMin(new Vector3(-size.x / 2, 0, -size.z / 2), new Vector3(-size.x / 2 + t, size.y, size.z / 2), cb);
                mb.BoxMin(new Vector3(size.x / 2 - t, 0, -size.z / 2), new Vector3(size.x / 2, size.y, size.z / 2), cb);
                mb.BoxMin(new Vector3(-size.x / 2, 0, -size.z / 2), new Vector3(size.x / 2, size.y, -size.z / 2 + t), cb);
                mb.BoxMin(new Vector3(-size.x / 2, 0, size.z / 2 - t), new Vector3(size.x / 2, size.y, size.z / 2), cb);
                // flaps folded out
                foreach (int s in new[] { -1, 1 })
                {
                    mb.Push(new Vector3(0, size.y, s * size.z / 2), Quaternion.Euler(s * -115f, 0, 0));
                    mb.BoxMin(new Vector3(-size.x / 2, 0, -t / 2), new Vector3(size.x / 2, size.z / 2, t / 2), cb);
                    mb.Pop();
                    mb.Push(new Vector3(s * size.x / 2, size.y, 0), Quaternion.Euler(0, 0, s * 110f));
                    mb.BoxMin(new Vector3(-t / 2, 0, -size.z / 2 + 0.01f), new Vector3(t / 2, size.x / 2 - 0.02f, size.z / 2 - 0.01f), cb);
                    mb.Pop();
                }
            }
            if (label != null)
                FitQuad(mb, M(label), new Vector3(0, size.y * 0.55f, size.z / 2 + 0.002f), new Vector2(Mathf.Min(size.x * 0.8f, 0.26f), Mathf.Min(size.x * 0.8f, 0.26f) * 0.46f));
        }

        /// A cast-iron radiator under a window: columns on two legs.
        public static void Radiator(MB mb, float width, float height, Material m)
        {
            int n = Mathf.Max(3, Mathf.RoundToInt(width / 0.065f));
            float step = width / n;
            for (int i = 0; i < n; i++)
            {
                float x = -width / 2 + step * (i + 0.5f);
                mb.Bevel(new Vector3(x, 0.07f + (height - 0.07f) / 2, 0), new Vector3(step * 0.72f, height - 0.07f, 0.16f), 0.02f, m);
            }
            mb.Box(new Vector3(0, 0.12f, 0), new Vector3(width, 0.04f, 0.1f), m);
            mb.Box(new Vector3(0, height - 0.05f, 0), new Vector3(width, 0.04f, 0.1f), m);
            foreach (float x in new[] { -width / 2 + step * 0.5f, width / 2 - step * 0.5f })
                mb.Box(new Vector3(x, 0.035f, 0), new Vector3(0.05f, 0.07f, 0.1f), m);
            mb.Cyl(new Vector3(-width / 2 - 0.05f, 0.1f, 0), 0.018f, 0.06f, M("mat_brass"), 10);
            mb.Tube(new[] { new Vector3(-width / 2 - 0.01f, 0.13f, 0), new Vector3(-width / 2 - 0.05f, 0.13f, 0), new Vector3(-width / 2 - 0.05f, 0.0f, 0) }, 0.014f, m, 8);
        }

        /// Curtains hanging from a rod across a window; faces +z (room side).
        /// Rod distance from the wall face: the window stool (inner sill) stands 0.115 out, the
        /// fabric hangs up to 0.055 behind the rod, so 0.14 keeps every curtain in front of it.
        public const float CurtainOff = 0.14f;

        /// The rod sits at the origin; brackets run back to the wall `wallGap` behind it.
        public static void Curtains(MB mb, float width, float drop, Material cloth, Material rod, float gather = 0.35f, int seed = 0, float wallGap = 0.06f)
        {
            mb.Tube(new[] { new Vector3(-width / 2 - 0.12f, 0, 0), new Vector3(width / 2 + 0.12f, 0, 0) }, 0.012f, rod, 10);
            foreach (int s in new[] { -1, 1 })
            {
                mb.Sphere(new Vector3(s * (width / 2 + 0.14f), 0, 0), 0.022f, rod, 10);
                mb.Box(new Vector3(s * (width / 2 + 0.06f), 0.0f, -wallGap / 2), new Vector3(0.015f, 0.04f, wallGap), rod);
            }
            var rng = new System.Random(seed);
            foreach (int s in new[] { -1, 1 })
            {
                float pw = width * gather;
                int nu = 28, nv = 10;
                var P = new Vector3[nu, nv]; var T = new Vector2[nu, nv];
                float ph = (float)rng.NextDouble() * 6;
                for (int i = 0; i < nu; i++)
                    for (int j = 0; j < nv; j++)
                    {
                        float u = i / (nu - 1f), v = j / (nv - 1f);
                        float x = s * (width / 2 + 0.1f - u * pw);
                        // gathered at a tie-back two thirds down
                        float tie = Mathf.Exp(-Mathf.Pow((v - 0.62f) / 0.12f, 2));
                        x = Mathf.Lerp(x, s * (width / 2 + 0.1f - pw * 0.25f) + (x - s * (width / 2 + 0.1f)) * 0.3f, tie * 0.6f);
                        float z = 0.035f * Mathf.Sin(u * Mathf.PI * 9 + ph) * (1 - 0.5f * tie) + 0.02f;
                        P[i, j] = new Vector3(x, -0.03f - v * drop, z);
                        T[i, j] = new Vector2(u * pw * 1.6f, v * drop);
                    }
                mb.Grid(cloth, P, T, s > 0);
                mb.Grid(cloth, P, T, s < 0);
            }
        }

        /// A table lamp: turned base and a fabric drum shade.
        public static void TableLamp(MB mb, Material baseM, Material shade, float h = 0.55f)
        {
            mb.Lathe(Vector3.zero, new[] { new Vector2(0, 0), new Vector2(0.08f, 0), new Vector2(0.08f, 0.02f), new Vector2(0.03f, 0.05f), new Vector2(0.075f, h * 0.35f),
                                            new Vector2(0.06f, h * 0.55f), new Vector2(0.015f, h * 0.62f), new Vector2(0.012f, h * 0.7f), new Vector2(0, h * 0.7f) }, baseM, 20);
            mb.Lathe(new Vector3(0, h * 0.62f, 0), new[] { new Vector2(0.17f, 0), new Vector2(0.11f, h * 0.38f) }, shade, 24, false);
            mb.Lathe(new Vector3(0, h * 0.62f, 0), new[] { new Vector2(0.11f, h * 0.38f), new Vector2(0.17f, 0) }, shade, 24, false);
        }

        public static void Mug(MB mb, Material m)
        {
            mb.Lathe(Vector3.zero, new[] { new Vector2(0, 0), new Vector2(0.038f, 0), new Vector2(0.04f, 0.095f), new Vector2(0.035f, 0.095f), new Vector2(0.034f, 0.01f), new Vector2(0, 0.01f) }, m, 16);
            mb.Tube(new[] { new Vector3(0.038f, 0.075f, 0), new Vector3(0.065f, 0.07f, 0), new Vector3(0.068f, 0.04f, 0), new Vector3(0.038f, 0.025f, 0) }, 0.007f, m, 6, false);
        }

        /// A hanging coat: shoulders on a hook, body falling to a hem. Faces +z.
        public static void Coat(MB mb, Material m, float length, float width, float depth, int seed, bool sleeves = true)
        {
            int nu = 18, nv = 12;
            var rng = new System.Random(seed);
            float ph = (float)rng.NextDouble() * 6;
            var P = new Vector3[nu + 1, nv]; var T = new Vector2[nu + 1, nv];
            for (int j = 0; j < nv; j++)
            {
                float v = j / (nv - 1f);
                float y = -0.04f - v * length;
                // hook point, then shoulders, then the body widening slightly to the hem
                float w = v < 0.12f ? Mathf.Lerp(0.05f, width * 0.5f, Mathf.Sin(v / 0.12f * Mathf.PI / 2)) : width * 0.5f * (1 + 0.12f * (v - 0.12f));
                float d = v < 0.12f ? Mathf.Lerp(0.03f, depth * 0.5f, v / 0.12f) : depth * 0.5f * (1 - 0.35f * v);
                for (int i = 0; i <= nu; i++)
                {
                    float a = i / (float)nu * Mathf.PI * 2;
                    float fold = 1 + 0.06f * v * Mathf.Sin(a * 5 + ph + v * 3);
                    P[i, j] = new Vector3(Mathf.Cos(a) * w * fold, y, Mathf.Sin(a) * d * fold + d * 0.3f);
                    T[i, j] = new Vector2(i / (float)nu * (width + depth) * 2, y);
                }
            }
            mb.Grid(m, P, T, true);
            if (sleeves)
                foreach (int s in new[] { -1, 1 })
                    mb.Tube(new[] { new Vector3(s * width * 0.42f, -0.12f, depth * 0.3f), new Vector3(s * width * 0.47f, -0.3f, depth * 0.45f), new Vector3(s * width * 0.44f, -0.12f - length * 0.62f, depth * 0.55f) }, 0.055f, m, 10);
            mb.Tube(new[] { new Vector3(0, -0.04f, depth * 0.2f), new Vector3(0, 0.02f, 0.0f), new Vector3(0, 0.03f, -0.04f) }, 0.004f, M("mat_steel"), 6);
        }

        /// A sneaker, toe toward +z.
        public static void Sneaker(MB mb, Material upper, Material sole, float len = 0.26f)
        {
            float w = len * 0.37f;
            mb.Bevel(new Vector3(0, 0.013f, 0), new Vector3(w, 0.026f, len), 0.01f, sole);
            mb.Push(new Vector3(0, 0.026f, 0.0f));
            mb.Lathe(new Vector3(0, 0, len * 0.18f), new[] { new Vector2(w * 0.48f, 0), new Vector2(w * 0.46f, 0.03f), new Vector2(w * 0.3f, 0.05f), new Vector2(0, 0.055f) }, upper, 14);
            mb.Bevel(new Vector3(0, 0.035f, -len * 0.12f), new Vector3(w * 0.92f, 0.07f, len * 0.55f), 0.022f, upper);
            mb.Cyl(new Vector3(0, 0.07f, -len * 0.28f), w * 0.36f, 0.012f, M("mat_black"), 12);
            mb.Pop();
        }
    }
}
