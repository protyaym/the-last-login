using System;

namespace LastLogin
{
    /// The house's look (The Default, as the Painterly shaders paint it) in plain C#, for
    /// pictures drawn in code: signed-distance shapes painted antialiased, edges shaded by how
    /// they face the light (upper left), warm red-brown shade and shadows (never black), the
    /// lamp banding, and the brush filter (Painted: Kuwahara, as Style.cs sets the house's
    /// PaintFilter). No UnityEngine: the same code runs in the game, in the editor, and in
    /// previews outside Unity. Used by the fuse box (FuseBoxArt) and the family photo.
    ///
    /// Coordinates: pixels, y up; an Img's pixel (0, 0) has its corner at (X0, Y0).
    public static class PaintKit
    {
        public struct V
        {
            public float x, y;
            public V(float x, float y) { this.x = x; this.y = y; }
            public static V operator +(V a, V b) => new V(a.x + b.x, a.y + b.y);
            public static V operator -(V a, V b) => new V(a.x - b.x, a.y - b.y);
            public static V operator *(V a, float k) => new V(a.x * k, a.y * k);
        }

        /// A colour, sRGB, straight alpha.
        public struct C
        {
            public float r, g, b, a;
            public C(float r, float g, float b, float a = 1f) { this.r = r; this.g = g; this.b = b; this.a = a; }
            public C Mul(float k) => new C(r * k, g * k, b * k, a);
            public static C Lerp(C x, C y, float t) => new C(x.r + (y.r - x.r) * t, x.g + (y.g - x.g) * t, x.b + (y.b - x.b) * t, x.a + (y.a - x.a) * t);
        }

        /// A picture: RGBA floats, row 0 at the bottom; pixel (0, 0)'s corner sits at (X0, Y0).
        public sealed class Img
        {
            public readonly int W, H;
            public readonly float X0, Y0;
            public readonly float[] Px;
            /// Crisp detail (0..1 per pixel): the brush paints it only a quarter (the moulded ratings).
            public float[] Keep;
            public Img(int w, int h, float x0, float y0) { W = w; H = h; X0 = x0; Y0 = y0; Px = new float[w * h * 4]; }
            /// Centred on (0, 0).
            public static Img Centred(int w, int h) => new Img(w, h, -w / 2f, -h / 2f);

            public void Over(int i, int j, C c, float k)
            {
                float a = c.a * k;
                if (a <= 0f) return;
                int o = (j * W + i) * 4;
                float ua = Px[o + 3], na = a + ua * (1f - a);
                if (na < 1e-6f) return;
                float u = ua * (1f - a);
                Px[o] = (c.r * a + Px[o] * u) / na;
                Px[o + 1] = (c.g * a + Px[o + 1] * u) / na;
                Px[o + 2] = (c.b * a + Px[o + 2] * u) / na;
                Px[o + 3] = na;
            }

            /// Colour bleeds into the transparent pixels round a shape, so bilinear filtering
            /// doesn't darken its edge (straight alpha).
            public Img Bleed(int passes = 3)
            {
                for (int n = 0; n < passes; n++)
                {
                    var src = (float[])Px.Clone();
                    for (int j = 0; j < H; j++)
                        for (int i = 0; i < W; i++)
                        {
                            int o = (j * W + i) * 4;
                            if (src[o + 3] > 0.004f) continue;
                            float r = 0, g = 0, b = 0, wsum = 0;
                            for (int dj = -1; dj <= 1; dj++)
                                for (int di = -1; di <= 1; di++)
                                {
                                    int x = i + di, y = j + dj;
                                    if (x < 0 || y < 0 || x >= W || y >= H) continue;
                                    int q = (y * W + x) * 4;
                                    float w = src[q + 3] > 0.004f ? 1f : 0f;
                                    r += src[q] * w; g += src[q + 1] * w; b += src[q + 2] * w; wsum += w;
                                }
                            if (wsum > 0) { Px[o] = r / wsum; Px[o + 1] = g / wsum; Px[o + 2] = b / wsum; Px[o + 3] = 0.002f; }
                        }
                }
                for (int k = 3; k < Px.Length; k += 4) if (Px[k] <= 0.0021f) Px[k] = 0f;
                return this;
            }
        }

        public delegate float Sdf(V p);

        public delegate C Paint(V p, float d);

        /// The house's lamp banding (Painterly/Lit SoftBands).
        public static float SoftBands(float x, float bands, float soft)
        {
            float xb = x * bands, fl = (float)Math.Floor(xb);
            return (fl + Smooth(0.5f - soft, 0.5f + soft, xb - fl)) / bands;
        }

        /// The house's brush filter (Painterly/PaintFilter as the house sets it: Kuwahara, stroke
        /// radius 4, wobble 2, paper grain 0.05): every pixel takes the mean colour of the
        /// calmest of the four squares round the point it looks at (nudged by a brush noise), so
        /// detail settles into flat dabs while edges stay; crisp detail (Keep) is painted only a
        /// quarter. Transparent pixels are left alone and never sampled (the moving pieces).
        public static Img Painted(Img im, int seed, int radius = 4, float wobble = 2f, float paper = 0.05f)
        {
            int w = im.W, h = im.H, n = w * h, r = radius;
            var px = im.Px;
            // box sums over (r+1) x (r+1) squares anchored at each pixel (lower left), of the
            // opaque weight, colour and colour squared -- separable, two passes
            var sums = new float[7][];
            var row = new float[n];
            for (int q = 0; q < 7; q++)
            {
                for (int j = 0; j < h; j++)
                    for (int i = 0; i < w; i++)
                    {
                        float acc = 0f;
                        for (int k = 0; k <= r; k++)
                        {
                            int x = Math.Min(i + k, w - 1), o = (j * w + x) * 4;
                            float wt = px[o + 3] > 0.5f ? 1f : 0f;
                            float v = q == 0 ? 1f : q <= 3 ? px[o + q - 1] : px[o + q - 4] * px[o + q - 4];
                            acc += wt * v;
                        }
                        row[j * w + i] = acc;
                    }
                var box = sums[q] = new float[n];
                for (int j = 0; j < h; j++)
                    for (int i = 0; i < w; i++)
                    {
                        float acc = 0f;
                        for (int k = 0; k <= r; k++) acc += row[Math.Min(j + k, h - 1) * w + i];
                        box[j * w + i] = acc;
                    }
            }
            var src = (float[])px.Clone();
            for (int j = 0; j < h; j++)
                for (int i = 0; i < w; i++)
                {
                    int o = (j * w + i) * 4;
                    if (src[o + 3] <= 0.5f) continue;
                    // where this pixel looks: nudged by the brush
                    int cx = Math.Max(0, Math.Min(w - 1, i + (int)Math.Round((Noise(i * 0.11f, j * 0.11f, seed + 101) - 0.5f) * 2f * wobble)));
                    int cy = Math.Max(0, Math.Min(h - 1, j + (int)Math.Round((Noise(i * 0.11f, j * 0.11f, seed + 202) - 0.5f) * 2f * wobble)));
                    float best = float.MaxValue, br = src[o], bg = src[o + 1], bb = src[o + 2];
                    for (int qd = 0; qd < 4; qd++)
                    {
                        int ax = Math.Max(0, (qd & 1) == 0 ? cx - r : cx), ay = Math.Max(0, (qd & 2) == 0 ? cy - r : cy);
                        int a = ay * w + ax;
                        float cnt = sums[0][a];
                        if (cnt < 1f) continue;
                        float mr = sums[1][a] / cnt, mg = sums[2][a] / cnt, mb = sums[3][a] / cnt;
                        float v = sums[4][a] / cnt - mr * mr + sums[5][a] / cnt - mg * mg + sums[6][a] / cnt - mb * mb;
                        if (v < best) { best = v; br = mr; bg = mg; bb = mb; }
                    }
                    float keep = im.Keep != null ? im.Keep[j * w + i] : 0f;
                    float f = 1f - 0.75f * keep;
                    float grain = 1f + paper * ((Noise(i * 0.6f, j * 0.6f, seed + 7) + Noise(i * 0.17f, j * 0.17f, seed + 8)) - 1f);
                    px[o] = (src[o] + (br - src[o]) * f) * grain;
                    px[o + 1] = (src[o + 1] + (bg - src[o + 1]) * f) * grain;
                    px[o + 2] = (src[o + 2] + (bb - src[o + 2]) * f) * grain;
                }
            return im;
        }

        public static V[] Bezier(V a, V b, V c, V d, int n = 40)
        {
            var pts = new V[n + 1];
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n, u = 1f - t;
                pts[i] = a * (u * u * u) + b * (3 * u * u * t) + c * (3 * u * t * t) + d * (t * t * t);
            }
            return pts;
        }

        public static float PathDist(V p, V[] pts)
        {
            float best = float.MaxValue;
            for (int i = 1; i < pts.Length; i++) best = Math.Min(best, Seg(p, pts[i - 1], pts[i]));
            return best;
        }

        /// Which side of the polyline p is on, +1 toward the light.
        public static float PathSide(V p, V[] pts)
        {
            float best = float.MaxValue; int bi = 1;
            for (int i = 1; i < pts.Length; i++) { float s = Seg(p, pts[i - 1], pts[i]); if (s < best) { best = s; bi = i; } }
            var a = pts[bi - 1]; var t = pts[bi] - a;
            float nx = -t.y, ny = t.x;   // a normal
            float side = (p.x - a.x) * nx + (p.y - a.y) * ny;
            float facing = nx * LX + ny * LY;
            return side * facing;
        }

        /// Marks a box as crisp detail (the brush paints it only a quarter).
        public static void Crisp(Img im, float x0, float y0, float x1, float y1)
        {
            if (im.Keep == null) im.Keep = new float[im.W * im.H];
            int i0 = Math.Max(0, (int)(x0 - im.X0)), i1 = Math.Min(im.W - 1, (int)(x1 - im.X0));
            int j0 = Math.Max(0, (int)(y0 - im.Y0)), j1 = Math.Min(im.H - 1, (int)(y1 - im.Y0));
            for (int j = j0; j <= j1; j++)
                for (int i = i0; i <= i1; i++) im.Keep[j * im.W + i] = 1f;
        }

        public const float LX = -0.5547f, LY = 0.8321f;   // the light: from the upper left

        /// Paints a shape (signed distance, px) inside the box x0..x1, y0..y1, antialiased.
        public static void Fill(Img im, float x0, float y0, float x1, float y1, Sdf sdf, Paint paint)
        {
            int i0 = Math.Max(0, (int)Math.Floor(x0 - im.X0) - 2), i1 = Math.Min(im.W - 1, (int)Math.Ceiling(x1 - im.X0) + 2);
            int j0 = Math.Max(0, (int)Math.Floor(y0 - im.Y0) - 2), j1 = Math.Min(im.H - 1, (int)Math.Ceiling(y1 - im.Y0) + 2);
            for (int j = j0; j <= j1; j++)
                for (int i = i0; i <= i1; i++)
                {
                    var p = new V(im.X0 + i + 0.5f, im.Y0 + j + 0.5f);
                    float d = sdf(p);
                    float cov = Clamp01(0.5f - d);
                    if (cov <= 0f) continue;
                    im.Over(i, j, paint(p, d), cov);
                }
        }

        /// A soft shadow of a shape (pass it already offset), `blur` px wide.
        public static void Shadow(Img im, float x0, float y0, float x1, float y1, Sdf sdf, float blur, float alpha)
        {
            var ink = new C(0.2f, 0.08f, 0.05f);   // The Default's red-brown, never black
            int i0 = Math.Max(0, (int)Math.Floor(x0 - blur - im.X0)), i1 = Math.Min(im.W - 1, (int)Math.Ceiling(x1 + blur - im.X0));
            int j0 = Math.Max(0, (int)Math.Floor(y0 - blur - im.Y0)), j1 = Math.Min(im.H - 1, (int)Math.Ceiling(y1 + blur - im.Y0));
            for (int j = j0; j <= j1; j++)
                for (int i = i0; i <= i1; i++)
                {
                    float d = sdf(new V(im.X0 + i + 0.5f, im.Y0 + j + 0.5f));
                    float a = alpha * (1f - Smooth(-blur * 0.4f, blur, d));
                    if (a > 0.002f) im.Over(i, j, ink, a);
                }
        }

        /// The outward normal of a shape at p, toward the light (+1 facing it, -1 away);
        /// sign -1 for a hollow (the edge round an opening falls the other way).
        public static float Facing(Sdf f, V p, float sign)
        {
            float gx = f(new V(p.x + 1, p.y)) - f(new V(p.x - 1, p.y));
            float gy = f(new V(p.x, p.y + 1)) - f(new V(p.x, p.y - 1));
            float l = (float)Math.Sqrt(gx * gx + gy * gy);
            if (l < 1e-5f) return 0f;
            return sign * (gx * LX + gy * LY) / l;
        }

        /// Edge shading: within `width` px of a shape's edge (`dist` into the band), lit by how
        /// the edge faces the light (Facing; only evaluated there -- it costs four lookups).
        public static C Bevel(C c, Sdf f, V p, float dist, float width, float strength, float sign = 1f)
        {
            if (dist >= width || dist < -1f) return c;
            return Lit(c, Facing(f, p, sign) * strength * (1f - Smooth(0f, width, dist)));
        }

        /// Lighter toward a warm white (k > 0) or darker toward a warm black (k < 0).
        public static C Lit(C c, float k)
        {
            if (k > 0f) return C.Lerp(c, new C(1f, 0.98f, 0.93f, c.a), Clamp01(k) * 0.6f);
            if (k < 0f) return C.Lerp(c, new C(c.r * 0.42f, c.g * 0.3f, c.b * 0.26f, c.a), Clamp01(-k) * 0.85f);   // warm, saturated shade
            return c;
        }

        public static float RoundBox(V p, float cx, float cy, float hx, float hy, float r)
        {
            float qx = Math.Abs(p.x - cx) - hx + r, qy = Math.Abs(p.y - cy) - hy + r;
            float ox = Math.Max(qx, 0f), oy = Math.Max(qy, 0f);
            return (float)Math.Sqrt(ox * ox + oy * oy) + Math.Min(Math.Max(qx, qy), 0f) - r;
        }

        public static float Circle(V p, float cx, float cy, float r) => (float)Math.Sqrt((p.x - cx) * (p.x - cx) + (p.y - cy) * (p.y - cy)) - r;

        public static float Seg(V p, V a, V b)
        {
            float bx = b.x - a.x, by = b.y - a.y, px = p.x - a.x, py = p.y - a.y;
            float t = Clamp01((px * bx + py * by) / (bx * bx + by * by + 1e-6f));
            float dx = px - bx * t, dy = py - by * t;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }

        /// Signed distance to a polygon (negative inside).
        public static float Poly(V p, V[] v)
        {
            float d = float.MaxValue, s = 1f;
            for (int i = 0, j = v.Length - 1; i < v.Length; j = i, i++)
            {
                d = Math.Min(d, Seg(p, v[i], v[j]));
                bool c1 = p.y >= v[i].y, c2 = p.y < v[j].y, c3 = (v[j].x - v[i].x) * (p.y - v[i].y) > (v[j].y - v[i].y) * (p.x - v[i].x);
                if ((c1 && c2 && c3) || (!c1 && !c2 && !c3)) s = -s;
            }
            return s * d;
        }

        public static V Rot(V p, float deg)
        {
            float a = deg * (float)Math.PI / 180f, c = (float)Math.Cos(a), s = (float)Math.Sin(a);
            return new V(c * p.x + s * p.y, -s * p.x + c * p.y);
        }

        public static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;

        public static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;

        public static float Smooth(float a, float b, float v) { float t = Clamp01((v - a) / (b - a)); return t * t * (3f - 2f * t); }

        public static float Mod(float a, float m) => a - m * (float)Math.Floor(a / m);

        public static C Hex(string h)
        {
            int v = Convert.ToInt32(h.Substring(1), 16);
            return new C(((v >> 16) & 255) / 255f, ((v >> 8) & 255) / 255f, (v & 255) / 255f);
        }

        public static float Hash(int x, int y, int s)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + s * 982451653);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / 16777216f;
            }
        }

        public static float Noise(float x, float y, int s)
        {
            int ix = (int)Math.Floor(x), iy = (int)Math.Floor(y);
            float fx = x - ix, fy = y - iy;
            fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
            float a = Hash(ix, iy, s), b = Hash(ix + 1, iy, s), c = Hash(ix, iy + 1, s), d = Hash(ix + 1, iy + 1, s);
            return a + (b - a) * fx + (c - a) * fy + (a - b - c + d) * fx * fy;
        }

        public static float Fbm(float x, float y, int s, int oct = 3)
        {
            float sum = 0, amp = 0.5f, norm = 0;
            for (int i = 0; i < oct; i++) { sum += amp * Noise(x, y, s + i * 31); norm += amp; x *= 2.03f; y *= 2.03f; amp *= 0.5f; }
            return sum / norm;
        }
    }
}
