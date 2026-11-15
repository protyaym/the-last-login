using System;
using static LastLogin.PaintKit;

namespace LastLogin.Build
{
    /// The family photo on the hall table (Chapter 1), as Chiro sees it in her hands: the user's
    /// picture (SourceArt/family_photo.jpg -- Ren riding his bike down a path through the trees,
    /// Chiro on the seat behind him, "Sato family - Lake Alder, summer 1991" on the back) printed
    /// and framed in the house's look. The print: cropped to the two of them, graded like a
    /// colour print that has stood in a warm hall for years (yellowed, its blacks lifted to
    /// red-brown, the summer greens pulled toward the house's olive and teal), then painted with
    /// the house's brush. Around it a cream mat and the mahogany frame of the table's prop,
    /// behind glass with a faint reflection; lit warm from the upper left by the hall's lights.
    /// No UnityEngine (PaintKit): previews render outside Unity.
    ///
    /// Pixels, y up; (0, 0) the picture's lower left.
    public static class FamilyPhotoArt
    {
        public const int W = 720, H = 884;                 // the frame, 0.22 x 0.27 like the prop
        public const float Moulding = 44, Mat = 40;
        public const float WinX0 = Moulding + Mat, WinY0 = Moulding + Mat, WinX1 = W - Moulding - Mat, WinY1 = H - Moulding - Mat;
        // the crop of the source, in its pixels (top-down, as the file): the two of them, the path
        const float CropX = 60, CropY = 400, CropW = 480, CropH = 622;
        /// The people, in the source's pixels (top-down): centre and radii of an ellipse round
        /// each (Ren: head and shoulders down to his shirt's hem; Chiro: her head to her skirt).
        public static readonly (string who, float x, float y, float rx, float ry)[] People =
        {
            ("Ren", 250f, 668f, 72f, 78f),
            ("Chiro", 192f, 798f, 52f, 70f),
        };

        /// Person `i`'s ellipse in the framed picture, 0..1 from its lower left (uGUI's).
        public static (float u, float v, float ru, float rv) Region(int i)
        {
            var p = People[i];
            float k = (WinX1 - WinX0) / CropW;
            float x = WinX0 + (p.x - CropX) * k, y = WinY1 - (p.y - CropY) * k;
            return (x / W, y / H, p.rx * k / W, p.ry * k / H);
        }

        /// The glass (inside the moulding) and the print's window, 0..1 of the picture.
        public static (float x0, float y0, float x1, float y1) Glass => (Moulding / W, Moulding / H, (W - Moulding) / W, (H - Moulding) / H);
        public static (float x0, float y0, float x1, float y1) Window => (WinX0 / W, WinY0 / H, WinX1 / W, WinY1 / H);

        /// The framed photo from the source picture (an Img with row 0 at the bottom).
        public static Img Framed(Img source)
        {
            var print = Print(source);
            var im = new Img(W, H, 0, 0);
            Sdf outer = p => RoundBox(p, W / 2f, H / 2f, W / 2f - 1, H / 2f - 1, 6);
            Sdf inner = p => RoundBox(p, W / 2f, H / 2f, W / 2f - Moulding, H / 2f - Moulding, 1);
            Sdf window = p => RoundBox(p, W / 2f, H / 2f, (WinX1 - WinX0) / 2f, (WinY1 - WinY0) / 2f, 0.5f);

            // the mahogany frame: grain along each bar, mitred corners, a moulded profile -- a
            // ridge, a cove, a lip down to the glass -- each face lit by how it turns to the light
            Fill(im, 0, 0, W, H, outer, (p, d) =>
            {
                float t = -d;   // in from the outer edge
                float ex = Math.Min(p.x, W - p.x), ey = Math.Min(p.y, H - p.y);
                bool across = ey < ex;   // on a top or bottom bar
                float g = across ? Fbm(p.x * 0.012f, p.y * 0.3f, 61, 4) : Fbm(p.x * 0.3f, p.y * 0.012f, 62, 4);
                var c = C.Lerp(Hex("#4A1C12"), Hex("#7E3A22"), Smooth(0.25f, 0.8f, g));
                c = c.Mul(0.92f + 0.12f * Noise(across ? p.x * 0.02f : p.x * 0.6f, across ? p.y * 0.6f : p.y * 0.02f, 63));
                // the profile: which way each band of the moulding slopes (+ out, - in)
                float slope = t < 11f ? 1f : t < 25f ? -1f : t < 33f ? 0.6f : -1f;
                float ridge = (float)Math.Exp(-(t - 11f) * (t - 11f) / 6f);
                float face = Facing(outer, p, 1f);
                c = Lit(c, slope * face * 0.45f + ridge * 0.25f * Math.Max(0f, face + 0.4f));
                if (t > 22f && t < 28f) c = c.Mul(0.85f);                                  // the cove's shadow
                if (Math.Abs(Math.Abs(ex - ey)) < 0.9f && Math.Min(ex, ey) < Moulding) c = c.Mul(0.6f);   // the mitres
                if (t < 1.6f) c = C.Lerp(c, Hex("#200B06"), 0.8f);
                return c;
            });
            // the cream mat, shadowed under the frame's lip, its window cut with a white bevel
            Fill(im, Moulding, Moulding, W - Moulding, H - Moulding, inner, (p, d) =>
            {
                var c = Hex("#E4D9BF").Mul(0.95f + 0.06f * Fbm(p.x * 0.05f, p.y * 0.05f, 64));
                c = C.Lerp(c, Hex("#C9B48A"), 0.25f * (1f - Smooth(0f, 30f, -d)));     // yellowed toward the frame
                float lip = Smooth(-14f, 6f, RoundBox(p, W / 2f + 6f, H / 2f - 8f, W / 2f - Moulding, H / 2f - Moulding, 1));
                c = Lit(c, -0.55f * lip);                                               // the frame's shadow, upper left
                float wd = window(p);
                if (wd > 0f && wd < 5f) c = Lit(Hex("#F3EBD6"), Facing(window, p, -1f) * 0.5f);   // the bevel: lit on the lower edge
                return c;
            });
            // the print in its window
            for (int j = 0; j < print.H; j++)
                for (int i = 0; i < print.W; i++)
                {
                    int x = (int)WinX0 + i, y = (int)WinY0 + j;
                    int o = (y * W + x) * 4, q = (j * print.W + i) * 4;
                    for (int ch = 0; ch < 4; ch++) im.Px[o + ch] = print.Px[q + ch];
                }
            Crisp(im, WinX0, WinY0, WinX1, WinY1);   // painted already: the brush goes over it only lightly

            // the hall's light from the upper left, and the glass: a faint grey film, two soft
            // diagonal reflections
            for (int j = 0; j < H; j++)
                for (int i = 0; i < W; i++)
                {
                    int o = (j * W + i) * 4;
                    if (im.Px[o + 3] <= 0f) continue;
                    float u = i / (float)W, v = j / (float)H;
                    float light = 0.9f + 0.16f * Clamp01(0.55f * (1f - u) + 0.6f * v - 0.1f);
                    float r = im.Px[o] * light, g = im.Px[o + 1] * light, b = im.Px[o + 2] * light * 0.97f;
                    bool glass = i >= Moulding && i < W - Moulding && j >= Moulding && j < H - Moulding;
                    if (glass)
                    {
                        float band = (i * 0.64f + (H - j) * 0.77f);
                        float refl = 0.075f * (float)Math.Exp(-Math.Pow((band - 300f) / 70f, 2)) + 0.04f * (float)Math.Exp(-Math.Pow((band - 430f) / 30f, 2));
                        r = r * 0.97f + refl; g = g * 0.97f + refl; b = b * 0.97f + refl;
                    }
                    im.Px[o] = r; im.Px[o + 1] = g; im.Px[o + 2] = b;
                }
            return Painted(im, 71, 3, 1.5f, 0.05f).Bleed();
        }

        /// The framed photo out of focus round person `i`: a soft blur everywhere, its alpha clear
        /// over them and easing in past them (PhotoView fades it in to draw the eye to them).
        public static Img SoftAround(Img framed, int i)
        {
            var b = new Img(framed.W, framed.H, framed.X0, framed.Y0);
            Array.Copy(framed.Px, b.Px, framed.Px.Length);
            for (int pass = 0; pass < 3; pass++) { BoxBlur(b, 5, true); BoxBlur(b, 5, false); }   // ~ a gaussian of 5 px
            var (u, v, ru, rv) = Region(i);
            for (int j = 0; j < b.H; j++)
                for (int x = 0; x < b.W; x++)
                {
                    float du = ((x + 0.5f) / b.W - u) / ru, dv = ((j + 0.5f) / b.H - v) / rv;
                    int o = (j * b.W + x) * 4;
                    b.Px[o + 3] = framed.Px[o + 3] * Smooth(1.1f, 2.4f, (float)Math.Sqrt(du * du + dv * dv));
                }
            return b;
        }

        static void BoxBlur(Img im, int r, bool across)
        {
            int w = im.W, h = im.H, n = across ? w : h, lines = across ? h : w;
            var src = (float[])im.Px.Clone();
            for (int l = 0; l < lines; l++)
                for (int ch = 0; ch < 4; ch++)
                {
                    float sum = 0f; int cnt = 0;
                    for (int k = -r; k <= r; k++) { int q = Math.Max(0, Math.Min(n - 1, k)); sum += src[Idx(q, l) * 4 + ch]; cnt++; }
                    for (int k = 0; k < n; k++)
                    {
                        im.Px[Idx(k, l) * 4 + ch] = sum / cnt;
                        int add = Math.Min(n - 1, k + r + 1), drop = Math.Max(0, k - r);
                        sum += src[Idx(add, l) * 4 + ch] - src[Idx(drop, l) * 4 + ch];
                    }
                }
            int Idx(int k, int l) => across ? l * w + k : k * w + l;
        }

        /// The print: the crop, scaled to the window, graded old, painted with the house's brush.
        static Img Print(Img source)
        {
            int w = (int)(WinX1 - WinX0), h = (int)(WinY1 - WinY0);
            var im = new Img(w, h, 0, 0);
            float k = CropW / w;
            for (int j = 0; j < h; j++)
                for (int i = 0; i < w; i++)
                {
                    // the source is top-down in its file but bottom-up in the Img
                    float sx = CropX + (i + 0.5f) * k - 0.5f, syTop = CropY + (h - 1 - j + 0.5f) * k - 0.5f;
                    var c = Sample(source, sx, source.H - 1 - syTop);
                    float u = (i + 0.5f) / w, v = (j + 0.5f) / h;
                    c = Grade(c, u, v);
                    int o = (j * w + i) * 4;
                    im.Px[o] = c.r; im.Px[o + 1] = c.g; im.Px[o + 2] = c.b; im.Px[o + 3] = 1f;
                }
            return Painted(im, 72, 3, 1.5f, 0.07f);
        }

        /// An old colour print in a warm house: less saturated, the greens turned toward olive and
        /// teal, a yellowed cast, the blacks lifted to red-brown and the whites dulled to cream;
        /// its edges a little darker, one corner faded by years of the hall window's light.
        static C Grade(C c, float u, float v)
        {
            float L = 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
            float r = L + (c.r - L) * 0.74f, g = L + (c.g - L) * 0.74f, b = L + (c.b - L) * 0.74f;
            // green toward olive (a little red in), cyan toward teal (a little less blue)
            float green = Clamp01(g - Math.Max(r, b));
            r += 0.22f * green; b -= 0.1f * green;
            // yellowed, then faded: blacks to warm brown, whites to cream
            r *= 1.05f; g *= 0.98f; b *= 0.8f;
            r = 0.11f + 0.84f * r; g = 0.07f + 0.84f * g; b = 0.06f + 0.8f * b;
            // red-brown into the shadows (The Default)
            float sh = 1f - Smooth(0.08f, 0.5f, L);
            r *= 1f + 0.1f * sh; g *= 1f - 0.08f * sh; b *= 1f - 0.14f * sh;
            // the print's edges, and the sun-faded corner (upper right)
            float ex = Math.Min(u, 1f - u), ey = Math.Min(v, 1f - v);
            float edge = 1f - 0.12f * (1f - Smooth(0f, 0.12f, Math.Min(ex, ey)));
            float fade = 0.18f * (1f - Smooth(0f, 0.55f, (float)Math.Sqrt((1f - u) * (1f - u) + (1f - v) * (1f - v))));
            r = (r * edge) * (1f - fade) + 0.93f * fade; g = (g * edge) * (1f - fade) + 0.86f * fade; b = (b * edge) * (1f - fade) + 0.72f * fade;
            return new C(Clamp01(r), Clamp01(g), Clamp01(b));
        }

        /// A snapshot or poster pinned on Ren's corkboard (SourceArt/photo_*|poster_*.jpg): graded
        /// like the hall's print -- yellowed, red-brown blacks, a faded corner -- and painted with
        /// the house's brush, at the size the polaroid's window needs.
        public static Img Snapshot(Img source, int seed, int n = 384, int m = 0)
        {
            if (m <= 0) m = n;                                   // n wide, m high (posters)
            var im = new Img(n, m, 0, 0);
            float kx = (float)source.W / n, ky = (float)source.H / m;
            for (int j = 0; j < m; j++)
                for (int i = 0; i < n; i++)
                {
                    var c = Grade(Sample(source, (i + 0.5f) * kx - 0.5f, (j + 0.5f) * ky - 0.5f), (i + 0.5f) / n, (j + 0.5f) / m);
                    int o = (j * n + i) * 4;
                    im.Px[o] = c.r; im.Px[o + 1] = c.g; im.Px[o + 2] = c.b; im.Px[o + 3] = 1f;
                }
            return Painted(im, seed, 3, 1.5f, 0.07f);
        }

        static C Sample(Img im, float x, float y)
        {
            x = Clamp(x, 0, im.W - 1.001f); y = Clamp(y, 0, im.H - 1.001f);
            int x0 = (int)x, y0 = (int)y;
            float fx = x - x0, fy = y - y0;
            C Get(int i, int j) { int o = (j * im.W + i) * 4; return new C(im.Px[o], im.Px[o + 1], im.Px[o + 2]); }
            return C.Lerp(C.Lerp(Get(x0, y0), Get(x0 + 1, y0), fx), C.Lerp(Get(x0, y0 + 1), Get(x0 + 1, y0 + 1), fx), fy);
        }
    }
}
