using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace LastLogin.Build
{
    /// Reads the Rhino OBJ (millimetres, right-handed, Y up, no .mtl) and turns it into the
    /// exterior shell. The file only names four materials, so "Main" (walls, roof, trim,
    /// porch, foundation, chimney all in one) is split here by geometry, and every surface
    /// gets box-projected UVs in metres so the tiling textures line up.
    ///
    /// Unity position = (-x, y, z) / 1000: the x mirror converts handedness exactly as Unity's
    /// own OBJ importer does, so the house is not mirrored (garage on the left from the street).
    public static class HouseImport
    {
        public const string Source = "SourceModels/AmericanHouse.obj";

        public enum Part { Siding, Shingles, Trim, Porch, Foundation, Brick, GarageDoor, Props, Glass, Skip }

        // Door leaves in the model are replaced by working doors.
        public static readonly Bounds[] DoorLeaves =
        {
            // front: the leaf fills x +-0.408, sill 0.651 to head 2.747; tops of stiles reach 2.75.
            // Narrow enough in x to keep the mullions (|x| >= 0.408 + their 1.8 cm strip).
            new Bounds(new Vector3(0f, 1.68f, 3.24f), new Vector3(0.82f, 2.16f, 0.36f)),
            new Bounds(new Vector3(-0.675f, 1.70f, -2.18f), new Vector3(1.12f, 2.25f, 0.4f)),  // back, onto the rear porch
            new Bounds(new Vector3(4.39f, 1.70f, -1.20f), new Vector3(0.4f, 2.25f, 1.20f)),    // side (kitchen)
        };

        // Model pieces dropped outright: the flag on the chimney-side porch post (cloth, pole,
        // pole holder + mount plate) and the sidelight back panels. Same whole-object test as
        // the door leaves.
        public static readonly Bounds[] Removed =
        {
            new Bounds(new Vector3(-1.515f, 2.350f, 5.395f), new Vector3(0.150f, 1.320f, 0.520f)),   // cloth
            new Bounds(new Vector3(-1.508f, 2.683f, 5.238f), new Vector3(0.020f, 0.712f, 0.832f)),   // pole
            new Bounds(new Vector3(-1.508f, 2.296f, 4.805f), new Vector3(0.044f, 0.145f, 0.072f)),   // bracket
            // solid panels behind the front sidelights (they rendered as siding through the glass)
            new Bounds(new Vector3(-0.6775f, 1.7325f, 3.196f), new Vector3(0.401f, 1.959f, 0.01f)),
            new Bounds(new Vector3(0.6775f, 1.7325f, 3.196f), new Vector3(0.401f, 1.959f, 0.01f)),
        };

        // The model is exterior-only: its parts have no inward faces. The front door assembly
        // (frame, mullions, sidelight frames and bars, sill) is seen from the hall through the
        // lining's opening, so it gets back faces too; glass gets them everywhere.
        public static readonly Bounds Entry = new Bounds(new Vector3(0f, 1.72f, 3.31f), new Vector3(1.98f, 2.20f, 0.24f));

        // The model keeps its rear main roof under the rear dormer: three panels slope through the
        // bathroom and the rear of Ren's and the parents' rooms. They face outward, so they are
        // invisible from inside, but a light above them (the bathroom's) was shadowed by them.
        // Rear-slope triangles are clipped to drop the part inside this volume; the strip below
        // the dormer windows and the slopes beyond the dormer sides stay.
        static Bounds UnderDormer { get { var b = new Bounds(); b.SetMinMax(new Vector3(-3.40f, 3.25f, -3.10f), new Vector3(3.40f, 5.35f, -1.45f)); return b; } }

        /// A window of the model, from its glass: the panes' footprint, and their depth along the
        /// outward normal (`axis` 0 = x, 2 = z; `sign` +-1).
        struct Window { public Bounds glass; public int axis; public float sign, outer, inner; }

        /// Windows: the model's sash frames, meeting rails and muntins sit nearly in the siding's
        /// plane, so they were sorted as siding -- and the siding is cut away behind every room
        /// window (PainterlyMood.windowCuts), which took them with it: from the street a frameless
        /// hole, from inside only the bars' thin side faces (no inward faces). Everything within
        /// 7 cm of a window's panes, from 2.5 cm in front of them to 6.5 cm behind, is trim and
        /// double-sided; the solid board 2-5 cm behind each window's panes is dropped.
        static List<Window> FindWindows(List<Vector3> P, List<(string mat, int[] vi, int[] ni)> faces)
        {
            var tris = new List<(Vector3 a, Vector3 b, Vector3 c, Vector3 ce, Vector3 n)>();
            foreach (var f in faces)
            {
                if (f.mat != "Glass") continue;
                for (int t = 1; t < f.vi.Length - 1; t++)
                {
                    Vector3 a = P[f.vi[0]], b = P[f.vi[t]], c = P[f.vi[t + 1]];
                    var n = Vector3.Cross(b - a, c - a);
                    if (n.sqrMagnitude < 1e-12f || Mathf.Abs(n.normalized.y) > 0.3f) continue;
                    tris.Add((a, b, c, (a + b + c) / 3f, n.normalized));
                }
            }
            var par = new int[tris.Count];
            for (int i = 0; i < par.Length; i++) par[i] = i;
            int F(int x) { while (par[x] != x) { par[x] = par[par[x]]; x = par[x]; } return x; }
            for (int i = 0; i < tris.Count; i++)
                for (int j = i + 1; j < tris.Count; j++)
                    if ((tris[i].ce - tris[j].ce).sqrMagnitude < 0.36f && Mathf.Abs(Vector3.Dot(tris[i].n, tris[j].n)) > 0.9f) par[F(i)] = F(j);
            var groups = new Dictionary<int, List<int>>();
            for (int i = 0; i < tris.Count; i++) { int r = F(i); if (!groups.TryGetValue(r, out var l)) groups[r] = l = new List<int>(); l.Add(i); }
            var res = new List<Window>();
            foreach (var g in groups.Values)
            {
                var t0 = tris[g[0]];
                int axis = Mathf.Abs(t0.n.x) > Mathf.Abs(t0.n.z) ? 0 : 2;
                float sign = t0.ce[axis] >= 0 ? 1f : -1f;   // outward: away from the house's middle
                var w = new Window { glass = new Bounds(t0.a, Vector3.zero), axis = axis, sign = sign, outer = float.MinValue, inner = float.MaxValue };
                foreach (int i in g)
                    foreach (var p in new[] { tris[i].a, tris[i].b, tris[i].c })
                    {
                        w.glass.Encapsulate(p);
                        float d = p[axis] * sign;
                        w.outer = Mathf.Max(w.outer, d); w.inner = Mathf.Min(w.inner, d);
                    }
                res.Add(w);
            }
            return res;
        }

        /// 0: not window; 1: window frame / bars (trim, double-sided); 2: the board behind the panes.
        static int WindowPart(List<Window> windows, Vector3 a, Vector3 b, Vector3 c)
        {
            foreach (var w in windows)
            {
                bool inside = true, behind = true;
                foreach (var p in new[] { a, b, c })
                {
                    for (int ax = 0; ax < 3 && inside; ax++)
                        if (ax != w.axis && (p[ax] < w.glass.min[ax] - 0.07f || p[ax] > w.glass.max[ax] + 0.07f)) inside = false;
                    float d = p[w.axis] * w.sign;
                    if (d < w.inner - 0.065f || d > w.outer + 0.025f) inside = false;
                    if (d > w.inner - 0.01f) behind = false;
                    if (!inside) break;
                }
                if (inside) return behind ? 2 : 1;
            }
            return 0;
        }

        public class Result
        {
            public Dictionary<Part, (List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> t)> parts = new Dictionary<Part, (List<Vector3>, List<Vector3>, List<Vector2>, List<int>)>();
            public int removed, culled, clipped, windows;
        }

        public static Result Load(string projectRoot)
        {
            var P = new List<Vector3>();
            var N = new List<Vector3>();
            var faces = new List<(string mat, int[] vi, int[] ni)>();
            string mat = "";
            var ci = CultureInfo.InvariantCulture;
            foreach (var raw in File.ReadLines(Path.Combine(projectRoot, Source)))
            {
                if (raw.Length < 2) continue;
                if (raw[0] == 'v' && raw[1] == ' ')
                {
                    var s = raw.Split((char[])null, System.StringSplitOptions.RemoveEmptyEntries);
                    P.Add(new Vector3(-float.Parse(s[1], ci), float.Parse(s[2], ci), float.Parse(s[3], ci)) * 0.001f);
                }
                else if (raw[0] == 'v' && raw[1] == 'n')
                {
                    var s = raw.Split((char[])null, System.StringSplitOptions.RemoveEmptyEntries);
                    N.Add(new Vector3(-float.Parse(s[1], ci), float.Parse(s[2], ci), float.Parse(s[3], ci)));
                }
                else if (raw.StartsWith("usemtl")) mat = raw.Substring(7).Trim();
                else if (raw[0] == 'f' && raw[1] == ' ')
                {
                    var s = raw.Split((char[])null, System.StringSplitOptions.RemoveEmptyEntries);
                    int k = s.Length - 1;
                    var vi = new int[k]; var ni = new int[k];
                    for (int i = 0; i < k; i++)
                    {
                        var q = s[i + 1].Split('/');
                        vi[i] = int.Parse(q[0], ci) - 1;
                        ni[i] = q.Length > 2 && q[2].Length > 0 ? int.Parse(q[2], ci) - 1 : vi[i];
                    }
                    faces.Add((mat, vi, ni));
                }
            }

            // connected components over shared vertices -> object-level bounds
            var parent = new int[P.Count];
            for (int i = 0; i < parent.Length; i++) parent[i] = i;
            int Find(int x) { while (parent[x] != x) { parent[x] = parent[parent[x]]; x = parent[x]; } return x; }
            foreach (var f in faces)
                for (int i = 1; i < f.vi.Length; i++) { int a = Find(f.vi[0]), b = Find(f.vi[i]); if (a != b) parent[a] = b; }
            var comp = new Dictionary<int, Bounds>();
            for (int i = 0; i < P.Count; i++)
            {
                int r = Find(i);
                if (comp.TryGetValue(r, out var b)) { b.Encapsulate(P[i]); comp[r] = b; }
                else comp[r] = new Bounds(P[i], Vector3.zero);
            }

            // pass 1: total area of each vertical plane (axis, facing, offset in 2 cm steps).
            // Walls are large coplanar areas split into many pieces; trim sits proud of them.
            var planeArea = new Dictionary<long, float>();
            long PlaneKey(Vector3 c, Vector3 fn)
            {
                if (Mathf.Abs(fn.y) > 0.2f) return long.MinValue;
                bool xAxis = Mathf.Abs(fn.x) > Mathf.Abs(fn.z);
                if (Mathf.Abs(xAxis ? fn.x : fn.z) < 0.97f) return long.MinValue;
                int sign = (xAxis ? fn.x : fn.z) > 0 ? 1 : 0;
                long off = Mathf.RoundToInt((xAxis ? c.x : c.z) / 0.02f);
                return ((xAxis ? 1L : 2L) << 40) | ((long)sign << 38) | (off + 100000);
            }
            foreach (var f in faces)
            {
                if (f.mat != "Main") continue;
                Vector3 a = P[f.vi[0]];
                for (int t = 1; t < f.vi.Length - 1; t++)
                {
                    Vector3 b = P[f.vi[t]], c = P[f.vi[t + 1]];
                    Vector3 cr = Vector3.Cross(c - a, b - a);
                    float area = cr.magnitude * 0.5f;
                    if (area < 1e-8f) continue;
                    long k = PlaneKey((a + b + c) / 3f, cr / (2 * area));
                    if (k == long.MinValue) continue;
                    planeArea.TryGetValue(k, out float cur);
                    planeArea[k] = cur + area;
                }
            }
            float PlaneArea(Vector3 c, Vector3 fn)
            {
                long k = PlaneKey(c, fn);
                if (k == long.MinValue) return 0;
                planeArea.TryGetValue(k - 1, out float a0); planeArea.TryGetValue(k, out float a1); planeArea.TryGetValue(k + 1, out float a2);
                return a0 + a1 + a2;
            }

            var windows = FindWindows(P, faces);
            var res = new Result();
            foreach (var f in faces)
            {
                Vector3 a = P[f.vi[0]];
                var cb = comp[Find(f.vi[0])];
                // triangle fan (the file is all triangles, but be safe)
                for (int t = 1; t < f.vi.Length - 1; t++)
                {
                    Vector3 b = P[f.vi[t]], c = P[f.vi[t + 1]];
                    Vector3 cen = (a + b + c) / 3f;
                    // mirrored: reverse winding
                    Vector3 fn = Vector3.Cross(c - a, b - a);
                    if (fn.sqrMagnitude < 1e-14f) continue;
                    fn.Normalize();
                    Part part = Classify(f.mat, cen, fn, cb, PlaneArea(cen, fn));
                    if (part == Part.Skip) continue;
                    int win = f.mat == "Main" ? WindowPart(windows, a, b, c) : 0;
                    if (win == 2) { res.removed++; continue; }   // the board behind the panes
                    if (win == 1) part = Part.Trim;
                    if (WholeIn(DoorLeaves, cen, cb) || WholeIn(Removed, cen, cb)) { res.removed++; continue; }
                    if (InsideRooms(a) && InsideRooms(b) && InsideRooms(c)) { res.culled++; continue; }
                    if (!res.parts.TryGetValue(part, out var L))
                    {
                        L = (new List<Vector3>(), new List<Vector3>(), new List<Vector2>(), new List<int>());
                        res.parts[part] = L;
                    }
                    if (fn.y > 0.6f && fn.z < -0.6f && TriBounds(a, b, c).Intersects(UnderDormer))
                    {
                        // rear main roof slope crossing the dormer rooms: keep only what lies outside
                        foreach (var poly in ClipOutside(new List<Vector3> { a, c, b }, UnderDormer))
                            for (int k = 1; k < poly.Count - 1; k++)
                                foreach (var p in new[] { poly[0], poly[k], poly[k + 1] })
                                {
                                    L.v.Add(p); L.n.Add(fn); L.uv.Add(BoxUV(p, fn, part)); L.t.Add(L.v.Count - 1);
                                }
                        res.clipped++;
                        continue;
                    }
                    int[] vids = { f.vi[0], f.vi[t], f.vi[t + 1] };
                    int[] nids = { f.ni[0], f.ni[t], f.ni[t + 1] };
                    bool back = part == Part.Glass || win == 1 || (Entry.Contains(a) && Entry.Contains(b) && Entry.Contains(c));
                    for (int side = 0; side < (back ? 2 : 1); side++)
                        for (int k = 0; k < 3; k++)
                        {
                            // front: a, c, b (mirrored winding); back copy: a, b, c with flipped normals
                            int src = side == 0 ? (k == 0 ? 0 : k == 1 ? 2 : 1) : k;
                            Vector3 p = P[vids[src]];
                            Vector3 nn = nids[src] < N.Count ? N[nids[src]] : fn;
                            // Rhino's vertex normals are fine for curved parts; flat parts get the face normal
                            if (Vector3.Dot(nn, fn) < 0.5f) nn = fn;
                            if (side == 1) nn = -nn;
                            L.v.Add(p); L.n.Add(nn); L.uv.Add(BoxUV(p, fn, part)); L.t.Add(L.v.Count - 1);
                        }
                }
            }
            res.windows = windows.Count;
            return res;
        }

        static Bounds TriBounds(Vector3 a, Vector3 b, Vector3 c)
        {
            var t = new Bounds(a, Vector3.zero);
            t.Encapsulate(b); t.Encapsulate(c);
            return t;
        }

        /// The parts of a convex polygon outside an axis-aligned box (the part inside is dropped).
        static List<List<Vector3>> ClipOutside(List<Vector3> poly, Bounds box)
        {
            var keep = new List<List<Vector3>>();
            var cur = poly;
            for (int axis = 0; axis < 3; axis++)
                foreach (float sgn in new[] { -1f, 1f })
                {
                    if (cur.Count < 3) return keep;
                    float lim = sgn < 0 ? box.min[axis] : box.max[axis];
                    var outside = new List<Vector3>(); var inside = new List<Vector3>();
                    for (int i = 0; i < cur.Count; i++)
                    {
                        Vector3 p = cur[i], q = cur[(i + 1) % cur.Count];
                        float dp = sgn * (p[axis] - lim), dq = sgn * (q[axis] - lim);   // > 0: outside this face
                        if (dp >= 0) outside.Add(p);
                        if (dp <= 0) inside.Add(p);
                        if ((dp > 0 && dq < 0) || (dp < 0 && dq > 0))
                        {
                            var x = Vector3.Lerp(p, q, dp / (dp - dq));
                            outside.Add(x); inside.Add(x);
                        }
                    }
                    if (outside.Count >= 3) keep.Add(outside);
                    cur = inside;
                }
            return keep;
        }

        static bool WholeIn(Bounds[] volumes, Vector3 cen, Bounds comp)
        {
            foreach (var d in volumes)
            {
                if (!d.Contains(cen)) continue;
                // only remove whole objects that sit inside the volume (a door leaf, its
                // panels and knob), never the frame or post around it
                var e = d; e.Expand(0.02f);
                if (e.Contains(comp.min) && e.Contains(comp.max)) return true;
            }
            return false;
        }

        /// Strictly inside the interior volume (not touching any wall lining).
        static bool InsideRooms(Vector3 p)
        {
            if (Mathf.Abs(p.x) > 4.2f) return false;
            // upper storey: between the dormer wall, the knee line and under the roof slope
            if (p.y > 3.25f && p.y < 6.45f - Mathf.Abs(p.z) && p.z > -2.93f && p.z < 2.05f) return true;
            // ground floor
            float rear = p.x > 0.15f ? -3.28f : -1.99f;
            if (p.y > 0.7f && p.y < 2.9f && p.z > rear && p.z < 3.1f) return true;
            return false;
        }

        static bool InChimney(Vector3 c) => c.z > -0.50f && c.z < 1.36f && (c.x < -4.40f || (c.y > 5.6f && c.x < -3.9f));

        static Part Classify(string mat, Vector3 c, Vector3 n, Bounds cb, float planeArea)
        {
            if (mat == "Decal") return Part.Skip;
            if (mat == "Glass") return Part.Glass;
            if (mat == "Objects") return Part.Props;
            bool garage = c.x > 6.2f;
            Vector3 s = cb.size;
            int bigDims = (s.x > 1.2f ? 1 : 0) + (s.y > 1.2f ? 1 : 0) + (s.z > 1.2f ? 1 : 0);

            if (InChimney(c) && c.y > 0.1f) return Part.Brick;
            if (n.y > 0.3f && n.y < 0.985f && c.y > (garage ? 2.5f : 2.85f)) return Part.Shingles;
            if (n.y >= 0.985f && c.y > 3.2f && bigDims >= 2) return Part.Shingles;
            if (n.y > 0.9f && c.y > 0.05f && c.y < 0.7f && !garage) return Part.Porch;
            if (garage && Mathf.Abs(c.z - 0.87f) < 0.25f && c.x > 6.85f && c.x < 9.45f && c.y < 2.65f && Mathf.Abs(n.z) > 0.9f) return Part.GarageDoor;
            if (Mathf.Abs(n.y) < 0.3f && c.y < 0.62f && OnMainWall(c, garage)) return Part.Foundation;
            // siding: large wall planes (the porch's front gable counts, its posts don't)
            if (Mathf.Abs(n.y) < 0.2f && c.y > 0.55f && (planeArea > 0.9f || (bigDims >= 2 && planeArea > 0.3f))) return Part.Siding;
            return Part.Trim;
        }

        static bool OnMainWall(Vector3 c, bool garage)
        {
            if (garage) return true;
            return Mathf.Abs(Mathf.Abs(c.x) - 4.39f) < 0.08f || Mathf.Abs(c.z - 3.48f) < 0.08f || Mathf.Abs(c.z + 3.47f) < 0.08f
                   || (Mathf.Abs(c.z + 2.18f) < 0.08f && c.x < 0) || Mathf.Abs(c.x + 0.05f) < 0.08f;
        }

        static Vector2 BoxUV(Vector3 p, Vector3 n, Part part)
        {
            Vector3 a = new Vector3(Mathf.Abs(n.x), Mathf.Abs(n.y), Mathf.Abs(n.z));
            if (part == Part.Shingles)
            {
                // run the courses along the eaves: project on the slope, u horizontal
                if (a.y > 0.97f) return new Vector2(p.x, p.z);
                Vector3 hor = Vector3.Cross(Vector3.up, n).normalized;
                Vector3 up = Vector3.Cross(n, hor).normalized;
                return new Vector2(Vector3.Dot(p, hor), Vector3.Dot(p, up));
            }
            if (a.y >= a.x && a.y >= a.z) return part == Part.Porch ? new Vector2(p.z, p.x) : new Vector2(p.x, p.z);
            if (a.x >= a.z) return new Vector2(n.x > 0 ? p.z : -p.z, p.y);
            return new Vector2(n.z > 0 ? -p.x : p.x, p.y);
        }

        public static Mesh ToMesh(Result r, Dictionary<Part, Material> mats, out Material[] used)
        {
            var V = new List<Vector3>(); var Nn = new List<Vector3>(); var U = new List<Vector2>();
            var subs = new List<List<int>>(); var ml = new List<Material>();
            foreach (var kv in r.parts)
            {
                if (!mats.TryGetValue(kv.Key, out var m) || m == null) continue;
                int b = V.Count;
                V.AddRange(kv.Value.v); Nn.AddRange(kv.Value.n); U.AddRange(kv.Value.uv);
                var t = new List<int>(kv.Value.t.Count);
                foreach (var i in kv.Value.t) t.Add(i + b);
                subs.Add(t); ml.Add(m);
            }
            var mesh = new Mesh { name = "SatoHouse_Exterior", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(V); mesh.SetNormals(Nn); mesh.SetUVs(0, U);
            mesh.subMeshCount = subs.Count;
            for (int i = 0; i < subs.Count; i++) mesh.SetTriangles(subs[i], i);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            used = ml.ToArray();
            return mesh;
        }
    }
}
