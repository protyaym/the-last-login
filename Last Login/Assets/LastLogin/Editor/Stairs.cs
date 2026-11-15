using System.Collections.Generic;
using UnityEngine;

namespace LastLogin.Build
{
    /// The main stair (front hall up to the landing) and the basement stair under it.
    ///
    /// Main: x -1.25..-0.05 (1.2 m wide), 13 risers of 0.198 m, 12 treads of 0.225 m, bottom riser at
    /// z = 2.2, arriving at z = -0.5 on the upper floor (shortened from 0.25 treads so the
    /// foot of the stair sits 0.95 m from the front door instead of 0.65). Oak treads, painted risers, a runner
    /// with brass rods, closed stringer on the hall side with turned balusters.
    /// Basement: x -0.95..-0.05 under it, 13 risers of 0.19 m descending from the door at z = -0.5
    /// toward the front, open treads on 2x12 stringers.
    public static class Stairs
    {
        const float X0 = Interior.HALLX0, X1 = -0.05f, RUN = 0.225f, BRUN = 0.25f;
        /// z of the bottom riser (the top stays at -0.5)
        public const float ZB = -0.5f + 12 * RUN;
        static float Rise => (Interior.UF - Interior.GF) / 13f;
        /// nosing line of the main stair
        public static float N(float z) => Interior.GF + Rise + (ZB - z) * Rise / RUN;
        const float BRISE = (Interior.GF - Interior.BF) / 13f;
        public static float NB(float z) => Interior.GF - BRISE * (z + 0.5f) / BRUN;

        public static void Build(Transform root)
        {
            var g = Builder.Group("Stairs", root);
            Main(g);
            Basement(g);
        }

        static void Main(Transform g)
        {
            var mb = new MB();
            float GF = Interior.GF, UF = Interior.UF, GC = Interior.GC;
            var oak = MatLib.Get("mat_oak");
            var paint = Walls.Trim;
            var runner = MatLib.Get("print_runner");
            var brass = MatLib.Get("mat_brass");
            var hallPaper = MatLib.Get("int_paper_hall");
            var white = MatLib.Get("int_paint_white");
            float r = Rise;

            // treads and risers
            for (int i = 1; i <= 13; i++)
            {
                float zr = ZB - RUN * (i - 1);
                float yb = GF + r * (i - 1), yt = GF + r * i;
                // riser
                mb.BoxMin(new Vector3(X0 + 0.02f, yb, zr - 0.02f), new Vector3(X1 - 0.02f, yt - (i < 13 ? 0.028f : 0.02f), zr), paint);
                if (i == 13) break;
                // tread with a rounded nosing
                mb.Bevel(new Vector3((X0 + X1) / 2, yt - 0.014f, zr - RUN / 2 + 0.0125f), new Vector3(X1 - X0 - 0.04f, 0.028f, RUN + 0.025f), 0.006f, oak);
                // small cove under the nosing
                mb.Box(new Vector3((X0 + X1) / 2, yt - 0.034f, zr + 0.006f), new Vector3(X1 - X0 - 0.04f, 0.012f, 0.012f), paint);
            }
            // runner: continuous strip over risers and treads, 0.70 wide
            {
                var pts = new List<Vector3>();
                float xr0 = X0 + 0.15f, xr1 = X1 - 0.15f;   // 0.9 m runner on the 1.2 m stair
                pts.Add(new Vector3(0, GF + 0.001f, ZB + 0.06f));
                for (int i = 1; i <= 13; i++)
                {
                    float zr = ZB - RUN * (i - 1) + 0.026f;
                    float yb = GF + r * (i - 1), yt = GF + r * i;
                    pts.Add(new Vector3(0, yb + 0.003f, zr + (i == 1 ? 0.0f : 0.0f)));
                    pts.Add(new Vector3(0, yt - 0.02f, zr));
                    pts.Add(new Vector3(0, yt + 0.004f, zr - 0.015f));
                    if (i < 13) pts.Add(new Vector3(0, yt + 0.004f, zr - RUN + 0.02f));
                    else pts.Add(new Vector3(0, UF + 0.004f, Furnish.RunnerEdge + 0.003f));   // meets the landing runner, no overlap
                }
                int n = pts.Count;
                var P = new Vector3[2, n]; var T = new Vector2[2, n];
                float along = 0;
                for (int j = 0; j < n; j++)
                {
                    if (j > 0) along += (pts[j] - pts[j - 1]).magnitude;
                    P[0, j] = new Vector3(xr0, pts[j].y, pts[j].z);
                    P[1, j] = new Vector3(xr1, pts[j].y, pts[j].z);
                    T[0, j] = new Vector2(0, along / 2.1f);
                    T[1, j] = new Vector2(1, along / 2.1f);
                }
                mb.Grid(runner, P, T, true);
                // brass stair rods at the back of each tread
                for (int i = 1; i <= 12; i++)
                {
                    float zr = ZB - RUN * i + 0.012f;
                    float yt = GF + r * i;
                    mb.Tube(new[] { new Vector3(xr0 - 0.04f, yt + 0.012f, zr + 0.04f), new Vector3(xr1 + 0.04f, yt + 0.012f, zr + 0.04f) }, 0.006f, brass, 8);
                    foreach (float x in new[] { xr0 - 0.045f, xr1 + 0.045f })
                        mb.Sphere(new Vector3(x, yt + 0.012f, zr + 0.04f), 0.011f, brass, 8);
                }
            }

            // stringers (skirt boards): hall side and wall side
            Stringer(mb, X1 - 0.03f, X1 + 0.01f, paint, 0.07f, 0.30f);
            Stringer(mb, X0 - 0.005f, X0 + 0.02f, paint, 0.07f, 0.12f);

            // hall-side wall under the stair (closed): paper on the hall, paint inside. Its face
            // sits just behind the stringer so the stringer covers the top edge.
            {
                float xh = X1 + 0.005f, xi = X1 - 0.085f;
                mb.Poly(hallPaper, new[] { new Vector3(xh, GF, ZB), new Vector3(xh, GF, -0.5f), new Vector3(xh, N(-0.5f) - 0.28f, -0.5f) }, Vector3.right, Vector3.back);
                mb.Poly(white, new[] { new Vector3(xi, GF, ZB), new Vector3(xi, GF, -0.5f), new Vector3(xi, N(-0.5f) - 0.3f, -0.5f), new Vector3(xi, Mathf.Max(GF, N(ZB) - 0.3f), ZB) }, Vector3.left, Vector3.forward);
                mb.BoxMin(new Vector3(xh, GF, -0.45f), new Vector3(xh + 0.015f, GF + Walls.BaseH, ZB - 0.02f), paint);
                // wall side (living-room partition, stair face): paper above the stringer, paint below
                float zs = ZB - (GC + 0.12f - GF - r) * RUN / r;
                mb.Poly(hallPaper, new[] { new Vector3(X0, N(ZB) - 0.12f, ZB), new Vector3(X0, GC, ZB), new Vector3(X0, GC, zs) }, Vector3.right, Vector3.back);
                mb.Poly(white, new[] { new Vector3(X0, GF, ZB), new Vector3(X0, N(ZB) - 0.12f, ZB), new Vector3(X0, GC, zs), new Vector3(X0, GC, -0.5f), new Vector3(X0, GF, -0.5f) }, Vector3.right, Vector3.back);
                // soffit under the treads, facing down into the basement stairwell
                // starts where it clears the ground floor, so it never pokes through the basement ceiling
                float zf = ZB - Mathf.Max(0f, GF - (N(ZB) - 0.3f)) * RUN / r;
                mb.Quad(white, new Vector3(X0, N(zf) - 0.3f, zf), new Vector3(X1, N(zf) - 0.3f, zf), new Vector3(X1, N(-0.5f) - 0.3f, -0.5f), new Vector3(X0, N(-0.5f) - 0.3f, -0.5f), new Vector3(0, -1, -RUN / r).normalized, Vector3.right);
            }

            // balustrade: newels, turned balusters, handrail
            var rail = MatLib.Get("mat_mahogany");
            float railH = 0.86f;
            Newel(mb, new Vector3(X1 - 0.01f, GF, ZB + 0.02f), 1.12f, rail, paint);
            Newel(mb, new Vector3(X1 - 0.01f, GC - 0.05f, -0.52f), UF + 1.05f - (GC - 0.05f), rail, paint);
            {
                // (user, 2026-11-13: the rail ran on up to the top newel straight through the upper
                // floor's edge -- its fascia, x -0.07..-0.05 from GC to UF -- and the upper
                // balusters on the same line.) It ends in a post that runs up to the fascia's
                // underside, where it would reach the hall ceiling; above that the stair's open
                // side is closed by a papered knee wall up to the fascia, the upper balustrade
                // guarding the top of the flight as before.
                const float zPost = 0.86f, half = 0.0475f;
                float postBase = N(zPost) - 0.12f;
                mb.Bevel(new Vector3(X1 - 0.01f, (postBase + GC) * 0.5f, zPost), new Vector3(0.095f, GC - postBase, 0.095f), 0.008f, paint);
                mb.Bevel(new Vector3(X1 - 0.01f, GC - 0.02f, zPost), new Vector3(0.115f, 0.04f, 0.115f), 0.006f, paint);              // a collar under the fascia
                mb.Bevel(new Vector3(X1 - 0.01f, N(zPost) + railH - 0.09f, zPost), new Vector3(0.11f, 0.025f, 0.11f), 0.006f, paint); // and one under the rail
                Vector3 a = new Vector3(X1 - 0.01f, N(ZB + 0.02f) + railH, ZB + 0.02f);
                float zb = zPost + half - 0.01f;
                Vector3 b = new Vector3(X1 - 0.01f, N(zb) + railH, zb);
                Rail(mb, a, b, rail);
                for (int i = 1; i <= 12; i++)
                {
                    float zr = ZB - RUN * (i - 1);
                    foreach (float f in new[] { 0.25f, 0.72f })
                    {
                        float z = zr - RUN * f;
                        if (z < zPost + half + 0.03f) continue;
                        float yb = N(z) + 0.07f - 0.035f, yt = N(z) + railH - 0.03f;
                        Baluster(mb, new Vector3(X1 - 0.01f, yb, z), yt - yb, paint);
                    }
                }
                // the knee wall: from the post to where the stringer's top passes the fascia's
                // underside; its foot 2 cm over the nosing line, behind the stringer on both sides
                float zEnd = ZB - (GC - 0.02f - (GF + r)) * RUN / r;
                float xHall = X1, xStair = X1 - 0.025f;
                var wall = new[] { new Vector3(0, N(zPost) + 0.02f, zPost), new Vector3(0, GC, zPost), new Vector3(0, GC, zEnd) };
                mb.Poly(hallPaper, System.Array.ConvertAll(wall, p => new Vector3(xHall, p.y, p.z)), Vector3.right, Vector3.back);
                mb.Poly(hallPaper, System.Array.ConvertAll(wall, p => new Vector3(xStair, p.y, p.z)), Vector3.left, Vector3.forward);
            }
            // upper balustrade along the stairwell edge
            {
                float z0 = -0.52f, z1 = 1.28f;
                Rail(mb, new Vector3(X1 - 0.01f, UF + 0.92f, z0), new Vector3(X1 - 0.01f, UF + 0.92f, z1), rail);
                mb.BoxMin(new Vector3(X1 - 0.04f, UF, z0), new Vector3(X1 + 0.02f, UF + 0.04f, z1), paint);
                for (float z = z0 + 0.1f; z < z1 - 0.04f; z += 0.11f) Baluster(mb, new Vector3(X1 - 0.01f, UF + 0.04f, z), 0.85f, paint);
                // half newel against the walkway end wall
                mb.Bevel(new Vector3(X1 - 0.01f, UF + 0.5f, z1 - 0.02f), new Vector3(0.09f, 1.0f, 0.05f), 0.01f, paint);
            }
            // wall handrail on the living-room side, on brackets
            {
                var p0 = new Vector3(X0 + 0.07f, N(ZB - 0.1f) + 0.84f, ZB - 0.1f);
                var p1 = new Vector3(X0 + 0.07f, N(-0.35f) + 0.84f, -0.35f);
                mb.Tube(new[] { p0, p1 }, 0.024f, rail, 12);
                foreach (float t in new[] { 0.1f, 0.5f, 0.9f })
                {
                    var p = Vector3.Lerp(p0, p1, t);
                    mb.Tube(new[] { new Vector3(X0, p.y - 0.06f, p.z), new Vector3(X0 + 0.04f, p.y - 0.06f, p.z), new Vector3(p.x, p.y - 0.024f, p.z) }, 0.006f, brass, 6);
                    mb.Cyl(new Vector3(X0 + 0.004f, p.y - 0.06f, p.z), 0.022f, 0.006f, brass, 12);
                }
            }
            Builder.Obj(mb, "Main stair", g, true);

            // walkable ramp over the nosings
            Ramp(g, "Main stair ramp", new Vector3(X0 + 0.05f, 0, 0), new Vector3(X1 - 0.03f, 0, 0), new Vector3(0, N(ZB + 0.02f) + 0.025f, ZB + 0.02f), new Vector3(0, UF + 0.025f, -0.5f));
        }

        static void Stringer(MB mb, float xa, float xb, Material m, float above, float below)
        {
            float GF = Interior.GF, UF = Interior.UF;
            float zc = ZB - (N(ZB) - below - GF) * RUN / Rise;
            var pts = new List<Vector2>
            {
                new Vector2(ZB + 0.03f, GF), new Vector2(ZB + 0.03f, N(ZB + 0.03f) + above),
                new Vector2(-0.5f, UF + above), new Vector2(-0.5f, N(-0.5f) - below),
            };
            if (zc < ZB + 0.03f) pts.Add(new Vector2(zc, GF));
            // prism along x from xa to xb
            var A = new List<Vector3>(); var B = new List<Vector3>();
            foreach (var p in pts) { A.Add(new Vector3(xa, p.y, p.x)); B.Add(new Vector3(xb, p.y, p.x)); }
            mb.Poly(m, A, Vector3.left, Vector3.forward);
            mb.Poly(m, B, Vector3.right, Vector3.back);
            for (int i = 0; i < pts.Count; i++)
            {
                int j = (i + 1) % pts.Count;
                Vector3 e = A[j] - A[i];
                Vector3 n = Vector3.Cross(Vector3.right, e).normalized;
                // outward: away from the polygon centre
                Vector3 cen = Vector3.zero; foreach (var q in A) cen += q; cen /= A.Count;
                if (Vector3.Dot(n, (A[i] + A[j]) * 0.5f - cen) < 0) n = -n;
                mb.Quad(m, A[i], A[j], B[j], B[i], n, Vector3.right);
            }
        }

        static void Newel(MB mb, Vector3 b, float h, Material cap, Material body)
        {
            mb.Bevel(b + new Vector3(0, h * 0.5f, 0), new Vector3(0.095f, h, 0.095f), 0.008f, body);
            mb.Bevel(b + new Vector3(0, 0.1f, 0), new Vector3(0.115f, 0.2f, 0.115f), 0.008f, body);
            mb.Bevel(b + new Vector3(0, h - 0.12f, 0), new Vector3(0.11f, 0.03f, 0.11f), 0.006f, body);
            mb.Bevel(b + new Vector3(0, h + 0.02f, 0), new Vector3(0.13f, 0.04f, 0.13f), 0.01f, cap);
            mb.Lathe(b + new Vector3(0, h + 0.04f, 0), new[] { new Vector2(0.03f, 0), new Vector2(0.022f, 0.02f), new Vector2(0.045f, 0.06f), new Vector2(0.035f, 0.1f), new Vector2(0, 0.115f) }, cap, 16);
        }

        static void Baluster(MB mb, Vector3 b, float h, Material m)
        {
            float s = h;
            mb.Box(b + new Vector3(0, 0.05f, 0), new Vector3(0.032f, 0.1f, 0.032f), m);
            mb.Lathe(b + new Vector3(0, 0.1f, 0), new[] {
                new Vector2(0.016f, 0), new Vector2(0.019f, 0.02f), new Vector2(0.011f, 0.05f), new Vector2(0.013f, s * 0.25f),
                new Vector2(0.017f, s * 0.42f), new Vector2(0.012f, s * 0.5f), new Vector2(0.01f, s - 0.18f), new Vector2(0.016f, s - 0.15f),
                new Vector2(0.016f, s - 0.12f) }, m, 8, false);
            mb.Box(b + new Vector3(0, s - 0.06f, 0), new Vector3(0.032f, 0.12f, 0.032f), m);
        }

        static void Rail(MB mb, Vector3 a, Vector3 b, Material m)
        {
            Vector3 d = b - a;
            mb.Push((a + b) * 0.5f, Quaternion.LookRotation(d.normalized, Vector3.up));
            mb.Bevel(Vector3.zero, new Vector3(0.062f, 0.058f, d.magnitude), 0.014f, m);
            mb.Bevel(new Vector3(0, -0.035f, 0), new Vector3(0.042f, 0.02f, d.magnitude), 0.004f, m);
            mb.Pop();
        }

        static void Ramp(Transform g, string name, Vector3 xa, Vector3 xb, Vector3 low, Vector3 high)
        {
            var go = new GameObject(name);
            go.transform.SetParent(g, false);
            Vector3 d = high - low;
            float len = new Vector2(d.z, d.y).magnitude;
            Vector3 dir = new Vector3(0, d.y, d.z).normalized;
            go.transform.position = new Vector3((xa.x + xb.x) / 2, (low.y + high.y) / 2, (low.z + high.z) / 2);
            go.transform.rotation = Quaternion.LookRotation(dir, Vector3.Cross(dir, Vector3.right).y > 0 ? Vector3.Cross(dir, Vector3.right) : -Vector3.Cross(dir, Vector3.right));
            var bc = go.AddComponent<BoxCollider>();
            bc.size = new Vector3(Mathf.Abs(xb.x - xa.x), 0.1f, len + 0.02f);
            bc.center = new Vector3(0, -0.05f, 0);
        }

        static void Basement(Transform g)
        {
            var mb = new MB();
            var tread = MatLib.Get("mat_pine");
            var lum = MatLib.Get("mat_lumber");
            var pipe = MatLib.Get("mat_iron");
            float GF = Interior.GF, BF = Interior.BF;
            for (int k = 1; k <= 12; k++)
            {
                float z0 = -0.5f + BRUN * (k - 1), z1 = -0.5f + BRUN * k;
                float yt = GF - BRISE * k;
                mb.Bevel(new Vector3(-0.5f, yt - 0.018f, (z0 + z1) / 2 + 0.012f), new Vector3(0.82f, 0.036f, BRUN + 0.03f), 0.004f, tread);
            }
            // the top of the flight, finished (user, 2026-11-14: a glitch at the top riser -- seen from
            // below there was no riser, only the enclosure wall's bare face, a 1 cm slit under the
            // floor's edge, and nothing in the doorway between the back hall's floor (to z -0.5) and
            // the door wall's stair face (-0.45)): an oak threshold across the doorway, its top 3 mm
            // over the floor (never coplanar; the basement door's leaf clears it by 2 mm), its nosing
            // a centimetre past the wall; and a pine riser board under it, standing on the first tread
            var oak = MatLib.Get("int_oak");
            mb.Bevel(new Vector3(-0.5f, GF - 0.016f, -0.52f), new Vector3(0.86f, 0.038f, 0.16f), 0.003f, oak);
            mb.BoxMin(new Vector3(-0.91f, GF - BRISE, -0.475f), new Vector3(-0.09f, GF - 0.035f, -0.455f), tread);
            foreach (float x in new[] { -0.9f, -0.1f })
            {
                // 2x12 stringer: prism in (z, y)
                // (its top at the doorway under the threshold: it stood 2 cm above the floor there)
                var pts = new[] { new Vector2(-0.5f, GF - 0.04f), new Vector2(-0.5f, GF - 0.28f), new Vector2(2.5f, BF), new Vector2(2.62f, BF), new Vector2(2.62f, NB(2.62f) + 0.04f) };
                var A = new List<Vector3>(); var B = new List<Vector3>();
                foreach (var p in pts) { A.Add(new Vector3(x - 0.02f, p.y, p.x)); B.Add(new Vector3(x + 0.02f, p.y, p.x)); }
                mb.Poly(lum, A, Vector3.left, Vector3.forward);
                mb.Poly(lum, B, Vector3.right, Vector3.back);
                for (int i = 0; i < pts.Length; i++)
                {
                    int j = (i + 1) % pts.Length;
                    Vector3 e = A[j] - A[i];
                    Vector3 n = Vector3.Cross(Vector3.right, e).normalized;
                    Vector3 cen = Vector3.zero; foreach (var q in A) cen += q; cen /= A.Count;
                    if (Vector3.Dot(n, (A[i] + A[j]) * 0.5f - cen) < 0) n = -n;
                    mb.Quad(lum, A[i], A[j], B[j], B[i], n, Vector3.right);
                }
            }
            // pipe handrail on the living-room-side wall
            var r0 = new Vector3(-0.88f, NB(0.4f) + 0.86f, 0.4f);
            var r1 = new Vector3(-0.88f, NB(2.3f) + 0.86f, 2.3f);
            mb.Tube(new[] { r0, r1 }, 0.018f, pipe, 10);
            foreach (float t in new[] { 0.08f, 0.5f, 0.92f })
            {
                var p = Vector3.Lerp(r0, r1, t);
                mb.Tube(new[] { new Vector3(-0.95f, p.y - 0.06f, p.z), new Vector3(-0.9f, p.y - 0.06f, p.z), new Vector3(p.x, p.y - 0.018f, p.z) }, 0.007f, pipe, 6);
            }
            // a bare bulb on a pull chain over the stair
            Builder.Obj(mb, "Basement stair", g, false);
            Ramp(g, "Basement stair ramp", new Vector3(-0.9f, 0, 0), new Vector3(-0.1f, 0, 0), new Vector3(0, NB(2.52f) + 0.025f, 2.52f), new Vector3(0, GF + 0.025f, -0.5f));
        }
    }
}
