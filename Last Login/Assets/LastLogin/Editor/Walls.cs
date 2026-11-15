using System.Collections.Generic;
using UnityEngine;

namespace LastLogin.Build
{
    /// Wall finish for one side: a lower material up to `split`, then the upper one.
    public class Skin
    {
        public Material lo, hi;
        public float split = -999f;
        public bool baseboard = true;
        public bool crown = false;
        public Skin(Material m, bool baseboard = true) { lo = hi = m; this.baseboard = baseboard; }
        public Skin(Material lower, float split, Material upper) { lo = lower; hi = upper; this.split = split; }
    }

    public enum OpKind { Door, Window, Arch, Hole }

    public class Opening
    {
        public float u0, u1, v0, v1;
        public OpKind kind;
        public bool round;          // circular window: square hole, round surround
        public float cwA = Walls.CasingW, cwB = Walls.CasingW, cwTop = Walls.CasingW;  // casing widths at u0, u1, head
        public bool noCap;
        public Opening(OpKind k, float u0, float u1, float v0, float v1) { kind = k; this.u0 = u0; this.u1 = u1; this.v0 = v0; this.v1 = v1; }
    }

    /// Walls with openings, sloped tops, reveals, casings, baseboards.
    /// A wall runs from a to b (x, z) on its centre line. The right side faces cross(up, dir).
    public static class Walls
    {
        public static Material Trim => MatLib.Get("int_trim");
        public const float CasingW = 0.075f, CasingD = 0.018f, BaseH = 0.12f, BaseD = 0.014f;

        public static void Build(MB mb, Vector2 a2, Vector2 b2, float y0, float yTop, Skin left, Skin right,
                                 float thick = 0.1f, IList<Opening> ops = null, IList<Vector2> profile = null,
                                 bool caps = false, float floorL = float.NaN, float floorR = float.NaN, Material reveal = null)
        {
            ops = ops ?? new Opening[0];
            reveal = reveal ?? Trim;
            Vector3 a = new Vector3(a2.x, 0, a2.y), b = new Vector3(b2.x, 0, b2.y);
            Vector3 d = b - a; float L = d.magnitude; d /= L;
            Vector3 nR = Vector3.Cross(Vector3.up, d);
            float h = thick * 0.5f;
            float Top(float u)
            {
                if (profile == null || profile.Count == 0) return yTop;
                if (u <= profile[0].x) return profile[0].y;
                for (int i = 0; i < profile.Count - 1; i++)
                    if (u <= profile[i + 1].x)
                    {
                        float t = (u - profile[i].x) / Mathf.Max(1e-5f, profile[i + 1].x - profile[i].x);
                        return Mathf.Lerp(profile[i].y, profile[i + 1].y, t);
                    }
                return profile[profile.Count - 1].y;
            }
            var us = new SortedSet<float> { 0f, L };
            foreach (var o in ops) { us.Add(Mathf.Clamp(o.u0, 0, L)); us.Add(Mathf.Clamp(o.u1, 0, L)); }
            if (profile != null) foreach (var p in profile) if (p.x > 0 && p.x < L) us.Add(p.x);
            var ul = new List<float>(us);

            Vector3 P(float u, float y, float side) => a + d * u + nR * (h * side) + Vector3.up * y;

            for (int i = 0; i < ul.Count - 1; i++)
            {
                float ua = ul[i], ub = ul[i + 1];
                if (ub - ua < 1e-4f) continue;
                float um = (ua + ub) * 0.5f;
                var holes = new List<(float v0, float v1)>();
                foreach (var o in ops) if (o.u0 <= um && o.u1 >= um) holes.Add((o.v0, o.v1));
                holes.Sort((p, q) => p.v0.CompareTo(q.v0));
                float ta = Top(ua), tb = Top(ub);
                // solid spans between holes
                float cur = y0;
                var spans = new List<(float s0, float s1, bool top)>();
                foreach (var hv in holes)
                {
                    if (hv.v0 > cur + 1e-4f) spans.Add((cur, hv.v0, false));
                    cur = Mathf.Max(cur, hv.v1);
                }
                spans.Add((cur, float.NaN, true));
                foreach (var sp in spans)
                {
                    for (int side = -1; side <= 1; side += 2)
                    {
                        var sk = side > 0 ? right : left;
                        if (sk == null) continue;
                        Vector3 n = nR * side;
                        Vector3 uAx = side > 0 ? d : -d;
                        float s0 = sp.s0;
                        float s1a = sp.top ? ta : sp.s1, s1b = sp.top ? tb : sp.s1;
                        if (s1a <= s0 + 1e-4f && s1b <= s0 + 1e-4f) continue;
                        // split by material height
                        if (sk.split > s0 && sk.split < Mathf.Max(s1a, s1b))
                        {
                            float cA = Mathf.Min(sk.split, s1a), cB = Mathf.Min(sk.split, s1b);
                            mb.Quad(sk.lo, P(ua, s0, side), P(ua, cA, side), P(ub, cB, side), P(ub, s0, side), n, uAx);
                            if (s1a > sk.split || s1b > sk.split)
                                mb.Quad(sk.hi, P(ua, cA, side), P(ua, Mathf.Max(s1a, cA), side), P(ub, Mathf.Max(s1b, cB), side), P(ub, cB, side), n, uAx);
                        }
                        else
                        {
                            var m = s0 >= sk.split ? sk.hi : sk.lo;
                            mb.Quad(m, P(ua, s0, side), P(ua, s1a, side), P(ub, s1b, side), P(ub, s0, side), n, uAx);
                        }
                    }
                    if (sp.top && caps)
                    {
                        Vector3 up = Vector3.Cross(P(ub, tb, 0) - P(ua, ta, 0), nR).normalized;
                        if (up.y < 0) up = -up;
                        mb.Quad(reveal, P(ua, ta, -1), P(ua, ta, 1), P(ub, tb, 1), P(ub, tb, -1), up, d);
                    }
                }
            }
            // end caps
            if (caps)
            {
                mb.Quad(reveal, P(0, y0, -1), P(0, Top(0), -1), P(0, Top(0), 1), P(0, y0, 1), -d, nR);
                mb.Quad(reveal, P(L, y0, 1), P(L, Top(L), 1), P(L, Top(L), -1), P(L, y0, -1), d, -nR);
            }
            // reveals
            foreach (var o in ops)
            {
                float u0 = Mathf.Max(0, o.u0), u1 = Mathf.Min(L, o.u1);
                var rm = o.kind == OpKind.Hole ? (right ?? left)?.lo ?? reveal : reveal;
                // jambs face into the opening
                mb.Quad(rm, P(u0, o.v0, -1), P(u0, o.v1, -1), P(u0, o.v1, 1), P(u0, o.v0, 1), d, nR);
                mb.Quad(rm, P(u1, o.v0, 1), P(u1, o.v1, 1), P(u1, o.v1, -1), P(u1, o.v0, -1), -d, -nR);
                // head faces down
                mb.Quad(rm, P(u0, o.v1, -1), P(u1, o.v1, -1), P(u1, o.v1, 1), P(u0, o.v1, 1), Vector3.down, d);
                // sill faces up
                if (o.v0 > y0 + 0.01f)
                    mb.Quad(rm, P(u0, o.v0, 1), P(u1, o.v0, 1), P(u1, o.v0, -1), P(u0, o.v0, -1), Vector3.up, d);
            }
            // trim: casings and baseboards on finished sides
            for (int side = -1; side <= 1; side += 2)
            {
                var sk = side > 0 ? right : left;
                if (sk == null) continue;
                float fy = side > 0 ? (float.IsNaN(floorR) ? y0 : floorR) : (float.IsNaN(floorL) ? y0 : floorL);
                Vector3 n = nR * side;
                foreach (var o in ops) Casing(mb, a, d, n, h, o, fy);
                if (sk.baseboard)
                {
                    float cur = 0;
                    var cuts = new List<(float, float)>();
                    foreach (var o in ops) if (o.v0 <= fy + 0.05f) cuts.Add((o.u0 - (o.kind == OpKind.Hole ? 0 : o.cwA), o.u1 + (o.kind == OpKind.Hole ? 0 : o.cwB)));
                    cuts.Sort((p, q) => p.Item1.CompareTo(q.Item1));
                    foreach (var c in cuts) { if (c.Item1 > cur) Board(mb, a, d, n, h, cur, c.Item1, fy); cur = Mathf.Max(cur, c.Item2); }
                    if (cur < L) Board(mb, a, d, n, h, cur, L, fy);
                }
            }
        }

        static void Board(MB mb, Vector3 a, Vector3 d, Vector3 n, float h, float u0, float u1, float fy)
        {
            if (u1 - u0 < 0.02f) return;
            Vector3 c = a + d * ((u0 + u1) * 0.5f) + n * (h + BaseD * 0.5f) + Vector3.up * (fy + BaseH * 0.5f);
            Vector3 size = Abs(d * (u1 - u0)) + Abs(n * BaseD) + Vector3.up * BaseH;
            mb.Box(c, size, Trim);
            // small cap moulding
            Vector3 c2 = a + d * ((u0 + u1) * 0.5f) + n * (h + BaseD + 0.004f) + Vector3.up * (fy + BaseH - 0.008f);
            mb.Box(c2, Abs(d * (u1 - u0)) + Abs(n * 0.008f) + Vector3.up * 0.016f, Trim);
        }

        static Vector3 Abs(Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));

        static void Casing(MB mb, Vector3 a, Vector3 d, Vector3 n, float h, Opening o, float fy)
        {
            if (o.kind == OpKind.Hole || o.round) return;
            var t = Trim;
            float cd = CasingD, ct = o.cwTop;
            Vector3 face = n * (h + cd * 0.5f);
            float bottom = o.kind == OpKind.Window ? o.v0 : fy;
            // side casings
            foreach (var (u, cw) in new[] { (o.u0 - o.cwA * 0.5f, o.cwA), (o.u1 + o.cwB * 0.5f, o.cwB) })
            {
                if (cw < 0.005f) continue;
                Vector3 c = a + d * u + face + Vector3.up * ((bottom + o.v1 + ct) * 0.5f);
                mb.Bevel(c, Abs(d * cw) + Abs(n * cd) + Vector3.up * (o.v1 + ct - bottom), 0.004f, t);
            }
            float w = o.u1 - o.u0 + o.cwA + o.cwB, mid = (o.u0 - o.cwA + o.u1 + o.cwB) * 0.5f;
            // head casing with a small cap
            Vector3 hc = a + d * mid + face + Vector3.up * (o.v1 + ct * 0.5f);
            mb.Bevel(hc, Abs(d * w) + Abs(n * cd) + Vector3.up * ct, 0.004f, t);
            if (!o.noCap)
            {
                Vector3 cap = a + d * mid + n * (h + cd + 0.006f) + Vector3.up * (o.v1 + ct + 0.012f);
                mb.Bevel(cap, Abs(d * (w + 0.03f)) + Abs(n * 0.03f) + Vector3.up * 0.024f, 0.004f, t);
            }
            if (o.kind == OpKind.Window)
            {
                // stool (inner sill) and apron
                Vector3 st = a + d * mid + n * (h + 0.02f) + Vector3.up * (o.v0 - 0.012f);
                mb.Bevel(st, Abs(d * (w + 0.05f)) + Abs(n * (2 * h + 0.04f)) + Vector3.up * 0.026f, 0.005f, t);
                Vector3 ap = a + d * mid + face + Vector3.up * (o.v0 - 0.025f - 0.04f);
                mb.Bevel(ap, Abs(d * w) + Abs(n * cd) + Vector3.up * 0.08f, 0.004f, t);
            }
        }

        /// Horizontal rectangle facing up (floors) or down (ceilings).
        public static void Floor(MB mb, Material m, float x0, float x1, float z0, float z1, float y)
            => mb.Face(m, new Vector3(0, y, 0), Vector3.right, Vector3.forward, x0, x1, z0, z1);

        public static void Ceiling(MB mb, Material m, float x0, float x1, float z0, float z1, float y)
            => mb.Face(m, new Vector3(0, y, 0), Vector3.right, Vector3.back, x0, x1, -z1, -z0);

        /// A flat square plate with a round hole (fills the corners of a round window).
        public static void RoundSurround(MB mb, Material m, Vector3 c, Vector3 n, Vector3 u, float r, float half, int seg = 32)
        {
            Vector3 w = Vector3.Cross(u, n).normalized;  // up
            if (Vector3.Dot(Vector3.Cross(w, u), n) < 0) w = -w;
            for (int i = 0; i < seg; i++)
            {
                float a0 = i / (float)seg * Mathf.PI * 2, a1 = (i + 1) / (float)seg * Mathf.PI * 2;
                Vector3 p0 = c + (u * Mathf.Cos(a0) + w * Mathf.Sin(a0)) * r;
                Vector3 p1 = c + (u * Mathf.Cos(a1) + w * Mathf.Sin(a1)) * r;
                Vector3 q0 = c + Sq(u, w, a0, half), q1 = c + Sq(u, w, a1, half);
                mb.Quad(m, p0, q0, q1, p1, n, u);
            }
        }

        static Vector3 Sq(Vector3 u, Vector3 w, float a, float half)
        {
            float cx = Mathf.Cos(a), cy = Mathf.Sin(a);
            float s = half / Mathf.Max(Mathf.Abs(cx), Mathf.Abs(cy));
            return (u * cx + w * cy) * s;
        }
    }
}
