using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace LastLogin.Build
{
    /// Mesh builder. Geometry is accumulated per material (one submesh each) with UVs in
    /// metres, so a shared material tiles evenly on anything. A transform stack lets parts
    /// be authored in local space.
    public class MB
    {
        readonly List<Vector3> v = new List<Vector3>();
        readonly List<Vector3> n = new List<Vector3>();
        readonly List<Vector2> uv = new List<Vector2>();
        readonly List<Material> mats = new List<Material>();
        readonly List<List<int>> tris = new List<List<int>>();
        readonly Stack<Matrix4x4> stack = new Stack<Matrix4x4>();
        Matrix4x4 m = Matrix4x4.identity;

        public int VertexCount => v.Count;
        public bool Empty => v.Count == 0;

        public void Push(Matrix4x4 t) { stack.Push(m); m = m * t; }
        public void Push(Vector3 pos, Quaternion rot) => Push(Matrix4x4.TRS(pos, rot, Vector3.one));
        public void Push(Vector3 pos, float yaw = 0) => Push(Matrix4x4.TRS(pos, Quaternion.Euler(0, yaw, 0), Vector3.one));
        public void Pop() { m = stack.Pop(); }

        List<int> T(Material mat)
        {
            int i = mats.IndexOf(mat);
            if (i < 0) { mats.Add(mat); tris.Add(new List<int>()); i = mats.Count - 1; }
            return tris[i];
        }

        int V(Vector3 p, Vector3 nn, Vector2 t)
        {
            v.Add(m.MultiplyPoint3x4(p));
            n.Add(m.MultiplyVector(nn).normalized);
            uv.Add(t);
            return v.Count - 1;
        }

        public void Tri(Material mat, Vector3 a, Vector3 b, Vector3 c, Vector2 ta, Vector2 tb, Vector2 tc)
        {
            var nn = Vector3.Cross(b - a, c - a).normalized;
            var l = T(mat);
            l.Add(V(a, nn, ta)); l.Add(V(b, nn, tb)); l.Add(V(c, nn, tc));
        }

        /// Rectangle on the plane through `o` spanned by unit axes u (right, seen from the
        /// front) and w (up). Faces toward cross(w, u). UVs are the (u, w) coordinates + uvOff.
        public void Face(Material mat, Vector3 o, Vector3 u, Vector3 w, float u0, float u1, float w0, float w1, Vector2 uvOff = default, float uvScale = 1f)
        {
            if (u1 - u0 < 1e-5f || w1 - w0 < 1e-5f) return;
            var nn = Vector3.Cross(w, u).normalized;
            var l = T(mat);
            int a = V(o + u * u0 + w * w0, nn, (new Vector2(u0, w0) + uvOff) * uvScale);
            int b = V(o + u * u0 + w * w1, nn, (new Vector2(u0, w1) + uvOff) * uvScale);
            int c = V(o + u * u1 + w * w1, nn, (new Vector2(u1, w1) + uvOff) * uvScale);
            int d = V(o + u * u1 + w * w0, nn, (new Vector2(u1, w0) + uvOff) * uvScale);
            l.Add(a); l.Add(b); l.Add(c); l.Add(a); l.Add(c); l.Add(d);
        }

        /// Quad with explicit corners, in order around, facing `normal`. UVs by projection onto
        /// uAxis and cross(uAxis, normal) (metres).
        public void Quad(Material mat, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Vector3 normal, Vector3 uAxis, Vector2 uvOff = default)
        {
            Poly(mat, new[] { p0, p1, p2, p3 }, normal, uAxis, uvOff);
        }

        public void Poly(Material mat, IList<Vector3> pts, Vector3 normal, Vector3 uAxis, Vector2 uvOff = default)
        {
            normal = normal.normalized;
            uAxis = (uAxis - normal * Vector3.Dot(uAxis, normal)).normalized;
            var wAxis = Vector3.Cross(uAxis, normal); // up, for a face toward `normal` with right = uAxis
            var l = T(mat);
            int b0 = v.Count;
            foreach (var p in pts) V(p, normal, new Vector2(Vector3.Dot(p, uAxis), Vector3.Dot(p, wAxis)) + uvOff);
            for (int i = 1; i < pts.Count - 1; i++)
            {
                Vector3 a = pts[0], b = pts[i], c = pts[i + 1];
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), normal) >= 0) { l.Add(b0); l.Add(b0 + i); l.Add(b0 + i + 1); }
                else { l.Add(b0); l.Add(b0 + i + 1); l.Add(b0 + i); }
            }
        }

        /// Axis-aligned (in the current local frame) box. mats: one material, or 6 in the order
        /// +x, -x, +y, -y, +z, -z. skip: bit flags of faces to omit, same order.
        public void Box(Vector3 c, Vector3 size, Material mat, int skip = 0) => Box(c, size, new[] { mat }, skip);

        public void Box(Vector3 c, Vector3 size, Material[] fm, int skip = 0)
        {
            Vector3 h = size * 0.5f;
            Material M(int i) => fm.Length == 1 ? fm[0] : fm[i];
            // Face(o, u, w): o is the plane point with zero u/w coordinates, so UVs stay
            // continuous between neighbouring boxes.
            if ((skip & 1) == 0) Face(M(0), new Vector3(c.x + h.x, 0, 0), Vector3.forward, Vector3.up, c.z - h.z, c.z + h.z, c.y - h.y, c.y + h.y);
            if ((skip & 2) == 0) Face(M(1), new Vector3(c.x - h.x, 0, 0), Vector3.back, Vector3.up, -c.z - h.z, -c.z + h.z, c.y - h.y, c.y + h.y);
            if ((skip & 4) == 0) Face(M(2), new Vector3(0, c.y + h.y, 0), Vector3.right, Vector3.forward, c.x - h.x, c.x + h.x, c.z - h.z, c.z + h.z);
            if ((skip & 8) == 0) Face(M(3), new Vector3(0, c.y - h.y, 0), Vector3.right, Vector3.back, c.x - h.x, c.x + h.x, -c.z - h.z, -c.z + h.z);
            if ((skip & 16) == 0) Face(M(4), new Vector3(0, 0, c.z + h.z), Vector3.left, Vector3.up, -c.x - h.x, -c.x + h.x, c.y - h.y, c.y + h.y);
            if ((skip & 32) == 0) Face(M(5), new Vector3(0, 0, c.z - h.z), Vector3.right, Vector3.up, c.x - h.x, c.x + h.x, c.y - h.y, c.y + h.y);
        }

        /// Box whose faces are placed relative to their own plane origin: Face() above takes
        /// o on the plane and coordinates along axes measured from the world origin projected,
        /// which keeps UVs continuous between neighbouring boxes.
        public void BoxMin(Vector3 min, Vector3 max, Material mat, int skip = 0) => Box((min + max) * 0.5f, max - min, mat, skip);

        /// Box with chamfered edges (bevel b). Reads as manufactured furniture rather than a block.
        public void Bevel(Vector3 c, Vector3 size, float b, Material mat)
        {
            b = Mathf.Min(b, Mathf.Min(size.x, Mathf.Min(size.y, size.z)) * 0.45f);
            if (b <= 0.0005f) { Box(c, size, mat); return; }
            Vector3 h = size * 0.5f;
            var l = T(mat);
            // corner points of the chamfered solid: for each of 8 corners, 3 points
            Vector3[] dirs = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            // main faces
            for (int f = 0; f < 6; f++)
            {
                Vector3 nn = dirs[f];
                Vector3 up = Mathf.Abs(nn.y) > 0.5f ? Vector3.forward : Vector3.up;
                Vector3 rt = Vector3.Cross(nn, up); // right as seen from the front
                float hn = Mathf.Abs(Vector3.Dot(h, nn)), hr = Mathf.Abs(Vector3.Dot(h, rt)), hu = Mathf.Abs(Vector3.Dot(h, up));
                Vector3 o = c + nn * hn;
                float cr = Vector3.Dot(c, rt), cu = Vector3.Dot(c, up);
                Face(mat, o - rt * cr - up * cu, rt, up, cr - hr + b, cr + hr - b, cu - hu + b, cu + hu - b);
            }
            // edges: 12 chamfer strips
            for (int a = 0; a < 3; a++)
            {
                Vector3 ax = a == 0 ? Vector3.right : a == 1 ? Vector3.up : Vector3.forward;
                Vector3 p = a == 0 ? Vector3.up : a == 1 ? Vector3.forward : Vector3.right;
                Vector3 q = Vector3.Cross(ax, p);
                float ha = Mathf.Abs(Vector3.Dot(h, ax)) - b, hp = Mathf.Abs(Vector3.Dot(h, p)), hq = Mathf.Abs(Vector3.Dot(h, q));
                for (int sp = -1; sp <= 1; sp += 2)
                    for (int sq = -1; sq <= 1; sq += 2)
                    {
                        Vector3 e1 = c + p * sp * hp + q * sq * (hq - b);
                        Vector3 e2 = c + p * sp * (hp - b) + q * sq * hq;
                        Vector3 nn = (p * sp + q * sq).normalized;
                        Quad(mat, e1 - ax * ha, e1 + ax * ha, e2 + ax * ha, e2 - ax * ha, nn, ax);
                    }
            }
            // corners: 8 triangles
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sy = -1; sy <= 1; sy += 2)
                    for (int sz = -1; sz <= 1; sz += 2)
                    {
                        Vector3 k = c + new Vector3(sx * h.x, sy * h.y, sz * h.z);
                        Vector3 px = k - new Vector3(sx * b, 0, 0), py = k - new Vector3(0, sy * b, 0), pz = k - new Vector3(0, 0, sz * b);
                        Vector3 nn = new Vector3(sx, sy, sz).normalized;
                        Poly(mat, new[] { px, py, pz }, nn, Vector3.right);
                    }
        }

        /// Cylinder along local +y from base centre `b`.
        public void Cyl(Vector3 b, float r, float hgt, Material mat, int seg = 16, bool caps = true, float r2 = -1)
        {
            if (r2 < 0) r2 = r;
            Lathe(b, new[] { new Vector2(0, 0), new Vector2(r, 0), new Vector2(r2, hgt), new Vector2(0, hgt) }, mat, seg, caps);
        }

        /// Surface of revolution around local +y through `b`. profile: (radius, height) points.
        /// Radius-0 endpoints close the ends. Sharp corners are kept by duplicating rings.
        public void Lathe(Vector3 b, IList<Vector2> prof, Material mat, int seg = 20, bool caps = true, bool smooth = true)
        {
            var l = T(mat);
            float circ = 0;
            for (int i = 0; i < prof.Count - 1; i++)
            {
                Vector2 p0 = prof[i], p1 = prof[i + 1];
                if (!caps && (p0.x < 1e-5f || p1.x < 1e-5f)) continue;
                Vector2 d = p1 - p0;
                float len = d.magnitude;
                if (len < 1e-6f) continue;
                Vector2 pn = new Vector2(d.y, -d.x) / len; // outward for upward profile
                int bs = v.Count;
                float rmax = Mathf.Max(p0.x, p1.x);
                circ = 2 * Mathf.PI * Mathf.Max(rmax, 0.01f);
                for (int s = 0; s <= seg; s++)
                {
                    float a = s / (float)seg * Mathf.PI * 2f;
                    Vector3 dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    Vector3 nn = (dir * pn.x + Vector3.up * pn.y).normalized;
                    V(b + dir * p0.x + Vector3.up * p0.y, nn, new Vector2(s / (float)seg * circ, p0.y));
                    V(b + dir * p1.x + Vector3.up * p1.y, nn, new Vector2(s / (float)seg * circ, p1.y));
                }
                for (int s = 0; s < seg; s++)
                {
                    int a0 = bs + s * 2, a1 = a0 + 1, b0 = a0 + 2, b1 = a0 + 3;
                    // outward-facing: with angle increasing counter-clockwise seen from above
                    l.Add(a0); l.Add(a1); l.Add(b1);
                    l.Add(a0); l.Add(b1); l.Add(b0);
                }
            }
        }

        public void Sphere(Vector3 c, float r, Material mat, int seg = 16, float squashY = 1f)
        {
            var prof = new List<Vector2>();
            int rings = Mathf.Max(4, seg / 2);
            for (int i = 0; i <= rings; i++)
            {
                float a = -Mathf.PI / 2 + Mathf.PI * i / rings;
                prof.Add(new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r * squashY + r * squashY));
            }
            Lathe(c - Vector3.up * r * squashY, prof, mat, seg);
        }

        /// Tube swept along a polyline (cables, pipes, rails).
        public void Tube(IList<Vector3> path, float r, Material mat, int seg = 8, bool caps = true)
        {
            if (path.Count < 2) return;
            var l = T(mat);
            Vector3 prevN = Vector3.zero;
            int start = v.Count;
            float along = 0;
            for (int i = 0; i < path.Count; i++)
            {
                Vector3 t = i == 0 ? path[1] - path[0] : i == path.Count - 1 ? path[i] - path[i - 1] : (path[i + 1] - path[i - 1]);
                t.Normalize();
                Vector3 nn = i == 0 ? (Mathf.Abs(t.y) < 0.9f ? Vector3.Cross(t, Vector3.up) : Vector3.Cross(t, Vector3.right)).normalized
                                    : (prevN - t * Vector3.Dot(prevN, t)).normalized;
                prevN = nn;
                Vector3 bn = Vector3.Cross(t, nn);
                if (i > 0) along += (path[i] - path[i - 1]).magnitude;
                for (int s = 0; s <= seg; s++)
                {
                    float a = s / (float)seg * Mathf.PI * 2;
                    Vector3 dir = nn * Mathf.Cos(a) + bn * Mathf.Sin(a);
                    V(path[i] + dir * r, dir, new Vector2(s / (float)seg * 2 * Mathf.PI * r, along));
                }
            }
            for (int i = 0; i < path.Count - 1; i++)
                for (int s = 0; s < seg; s++)
                {
                    int a0 = start + i * (seg + 1) + s, a1 = a0 + 1, b0 = a0 + seg + 1, b1 = b0 + 1;
                    l.Add(a0); l.Add(b1); l.Add(b0); l.Add(a0); l.Add(a1); l.Add(b1);
                }
        }

        /// Prism: a 2D polygon (x, y in the local XY plane, any simple polygon) extruded along
        /// local +z by `depth` from z = 0.
        public void Extrude(IList<Vector2> poly, float depth, Material mat, Material sideMat = null)
        {
            sideMat = sideMat ?? mat;
            var idx = Triangulate(poly);
            var l = T(mat);
            // front (z = 0) faces -z, back faces +z
            int b0 = v.Count;
            foreach (var p in poly) V(new Vector3(p.x, p.y, 0), Vector3.back, p);
            int b1 = v.Count;
            foreach (var p in poly) V(new Vector3(p.x, p.y, depth), Vector3.forward, p);
            bool ccw = Area(poly) > 0;
            for (int i = 0; i < idx.Count; i += 3)
            {
                int a = idx[i], b = idx[i + 1], c = idx[i + 2];
                if (ccw) { l.Add(b0 + a); l.Add(b0 + c); l.Add(b0 + b); l.Add(b1 + a); l.Add(b1 + b); l.Add(b1 + c); }
                else { l.Add(b0 + a); l.Add(b0 + b); l.Add(b0 + c); l.Add(b1 + a); l.Add(b1 + c); l.Add(b1 + b); }
            }
            float run = 0;
            for (int i = 0; i < poly.Count; i++)
            {
                Vector2 p = poly[i], q = poly[(i + 1) % poly.Count];
                Vector3 a = new Vector3(p.x, p.y, 0), b = new Vector3(q.x, q.y, 0);
                Vector3 e = b - a;
                Vector3 nn = ccw ? new Vector3(e.y, -e.x, 0).normalized : new Vector3(-e.y, e.x, 0).normalized;
                float len = e.magnitude;
                Poly(sideMat, new[] { a, b, b + Vector3.forward * depth, a + Vector3.forward * depth }, nn, e, new Vector2(run, 0));
                run += len;
            }
        }

        static float Area(IList<Vector2> p)
        {
            float a = 0;
            for (int i = 0; i < p.Count; i++) { var q = p[(i + 1) % p.Count]; a += p[i].x * q.y - q.x * p[i].y; }
            return a * 0.5f;
        }

        /// Ear clipping. Returns index triples.
        public static List<int> Triangulate(IList<Vector2> poly)
        {
            var res = new List<int>();
            var idx = new List<int>();
            for (int i = 0; i < poly.Count; i++) idx.Add(i);
            bool ccw = Area(poly) > 0;
            int guard = 0;
            while (idx.Count > 3 && guard++ < 10000)
            {
                bool clipped = false;
                for (int i = 0; i < idx.Count; i++)
                {
                    int ia = idx[(i + idx.Count - 1) % idx.Count], ib = idx[i], ic = idx[(i + 1) % idx.Count];
                    Vector2 a = poly[ia], b = poly[ib], c = poly[ic];
                    float cr = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
                    if (ccw ? cr <= 1e-9f : cr >= -1e-9f) continue;
                    bool inside = false;
                    foreach (int j in idx)
                    {
                        if (j == ia || j == ib || j == ic) continue;
                        if (InTri(poly[j], a, b, c)) { inside = true; break; }
                    }
                    if (inside) continue;
                    res.Add(ia); res.Add(ib); res.Add(ic);
                    idx.RemoveAt(i);
                    clipped = true;
                    break;
                }
                if (!clipped) break;
            }
            if (idx.Count == 3) { res.Add(idx[0]); res.Add(idx[1]); res.Add(idx[2]); }
            return res;
        }

        static bool InTri(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y);
            float d2 = (p.x - c.x) * (b.y - c.y) - (b.x - c.x) * (p.y - c.y);
            float d3 = (p.x - a.x) * (c.y - a.y) - (c.x - a.x) * (p.y - a.y);
            bool neg = d1 < 0 || d2 < 0 || d3 < 0, pos = d1 > 0 || d2 > 0 || d3 > 0;
            return !(neg && pos);
        }

        /// Raw access for generated surfaces (sheets, curtains): add a vertex grid.
        public void Grid(Material mat, Vector3[,] p, Vector2[,] t, bool flip = false)
        {
            int nu = p.GetLength(0), nv = p.GetLength(1);
            var l = T(mat);
            int b = v.Count;
            var nrm = new Vector3[nu, nv];
            for (int i = 0; i < nu; i++)
                for (int j = 0; j < nv; j++)
                {
                    Vector3 du = p[Mathf.Min(i + 1, nu - 1), j] - p[Mathf.Max(i - 1, 0), j];
                    Vector3 dv = p[i, Mathf.Min(j + 1, nv - 1)] - p[i, Mathf.Max(j - 1, 0)];
                    Vector3 nn = Vector3.Cross(dv, du).normalized;
                    if (flip) nn = -nn;
                    nrm[i, j] = nn;
                }
            for (int i = 0; i < nu; i++)
                for (int j = 0; j < nv; j++)
                    V(p[i, j], nrm[i, j], t[i, j]);
            for (int i = 0; i < nu - 1; i++)
                for (int j = 0; j < nv - 1; j++)
                {
                    int a = b + i * nv + j, bb = a + nv, c = bb + 1, d = a + 1;
                    if (!flip) { l.Add(a); l.Add(d); l.Add(c); l.Add(a); l.Add(c); l.Add(bb); }
                    else { l.Add(a); l.Add(c); l.Add(d); l.Add(a); l.Add(bb); l.Add(c); }
                }
        }

        public Mesh ToMesh(string name, out Material[] materials)
        {
            var mesh = new Mesh { name = name };
            if (v.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(v);
            mesh.SetNormals(n);
            mesh.SetUVs(0, uv);
            mesh.subMeshCount = mats.Count;
            for (int i = 0; i < mats.Count; i++) mesh.SetTriangles(tris[i], i, false);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            var tg = mesh.tangents;
            bool bad = false;
            for (int i = 0; i < tg.Length; i++)
                if (float.IsNaN(tg[i].x) || float.IsNaN(tg[i].y) || float.IsNaN(tg[i].z) || new Vector3(tg[i].x, tg[i].y, tg[i].z).sqrMagnitude < 1e-8f)
                {
                    Vector3 nn = n[i];
                    Vector3 t = Vector3.Cross(nn, Mathf.Abs(nn.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
                    tg[i] = new Vector4(t.x, t.y, t.z, 1f); bad = true;
                }
            if (bad) mesh.tangents = tg;
            materials = mats.ToArray();
            return mesh;
        }
    }
}
