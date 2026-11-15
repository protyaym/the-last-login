using System;
using static LastLogin.PaintKit;

namespace LastLogin.Build
{
    /// The newspaper cutting Chiro looks at on the street (Chapter 1's opening): "Search Called
    /// Off After 6 Months", the Alder County Gazette, January 1993. The type is set by
    /// Tools/cutting.py (SourceArt/newspaper_cutting.png, the photo's slot left bare); here Ren's
    /// photo -- the user's picture, SourceArt/ren_photo.jpg, a boy of 16 in a "14" shirt -- is
    /// printed into the slot in the house's look, as the family photo was (FamilyPhotoArt):
    /// cropped to his head and shoulders, painted with the house's brush, then printed as
    /// newsprint (one warm black ink, a coarse halftone screen, the paper showing through). The
    /// whole cutting then gets the brush lightly (its type kept crisp: Keep), like the prints.
    /// No UnityEngine (PaintKit).
    ///
    /// Pixels, y up; (0, 0) the cutting's lower left.
    public static class NewspaperArt
    {
        // the crop of Ren's photo, in its pixels (top-down, as the file): head, shoulders, the
        // the "14" -- the slot's shape
        const float CropX = 70, CropY = 300, CropW = 640;

        /// The painted cutting: `layout` (row 0 at the bottom) with the photo `slot` (top-down
        /// pixels x0, y0, x1, y1), cut off below `bottom` (top-down).
        public static Img Cutting(Img layout, Img photo, int[] slot, int bottom)
        {
            int h = Math.Min(layout.H, bottom + 20), w = layout.W, off = layout.H - h;
            var im = new Img(w, h, 0, 0);
            Array.Copy(layout.Px, off * w * 4, im.Px, 0, w * h * 4);   // the rows above the cut's bottom

            int sx0 = slot[0], sx1 = slot[2], sw = sx1 - sx0, sh = slot[3] - slot[1];
            var print = Print(photo, sw, sh);
            var ink = Hex("#1E1A18");
            for (int j = 0; j < sh; j++)
                for (int i = 0; i < sw; i++)
                {
                    int x = sx0 + i, y = h - 1 - (slot[1] + (sh - 1 - j));   // the slot's top-down rows into the Img's
                    if (y < 0 || y >= h) continue;
                    int o = (y * w + x) * 4, q = (j * sw + i) * 4;
                    float tone = print.Px[q];   // 1 = bare paper
                    for (int ch = 0; ch < 3; ch++)
                    {
                        float inkc = ch == 0 ? ink.r : ch == 1 ? ink.g : ink.b;
                        im.Px[o + ch] = inkc + (im.Px[o + ch] - inkc) * tone;
                    }
                }
            // the type stays crisp; the brush goes over the paper and the photo lightly
            Crisp(im, 0, 0, w, h);
            return Painted(im, 93, 3, 1.5f, 0.06f).Bleed();
        }

        /// The cutting's other side, as it folds (Inventory.HoldFold): the same paper and outline,
        /// a torn-out page's grey ghost of type -- nothing to read.
        public static Img Back(Img front)
        {
            var im = new Img(front.W, front.H, 0, 0);
            var paper = Hex("#DCCBA6");
            for (int j = 0; j < im.H; j++)
                for (int i = 0; i < im.W; i++)
                {
                    int o = (j * im.W + i) * 4, q = (j * im.W + (im.W - 1 - i)) * 4;   // mirrored: seen through
                    float L = front.Px[q] * 0.3f + front.Px[q + 1] * 0.6f + front.Px[q + 2] * 0.1f;
                    float k = 0.94f + 0.06f * Smooth(0.15f, 0.8f, L);
                    im.Px[o] = paper.r * k; im.Px[o + 1] = paper.g * k; im.Px[o + 2] = paper.b * k * 0.98f;
                    im.Px[o + 3] = front.Px[q + 3];
                }
            return im;
        }

        /// Ren's photo as printed: the crop, grey, painted with the house's brush (as the family
        /// photo), then screened -- the tone (1 = paper) in channel 0.
        static Img Print(Img source, int w, int h)
        {
            var im = new Img(w, h, 0, 0);
            float k = CropW / w;
            for (int j = 0; j < h; j++)
                for (int i = 0; i < w; i++)
                {
                    float sx = CropX + (i + 0.5f) * k - 0.5f, syTop = CropY + (h - 1 - j + 0.5f) * k - 0.5f;
                    var c = Sample(source, sx, source.H - 1 - syTop);
                    float L = 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
                    // newsprint: the blacks never quite black, the highlights a little grey (his
                    // face kept: a hard curve blew it out), the mids pushed apart a little
                    L = Clamp01((L - 0.04f) / 0.9f);
                    L = L + 0.35f * (L - 0.5f) * (1f - Math.Abs(2f * L - 1f));
                    L = 0.1f + 0.8f * (float)Math.Pow(Clamp01(L), 1.12f);
                    // a little darker round the edge, where the plate inked heavier
                    float u = (i + 0.5f) / w, v = (j + 0.5f) / h;
                    L *= 1f - 0.08f * (1f - Smooth(0f, 0.1f, Math.Min(Math.Min(u, 1f - u), Math.Min(v, 1f - v))));
                    int o = (j * w + i) * 4;
                    im.Px[o] = im.Px[o + 1] = im.Px[o + 2] = L; im.Px[o + 3] = 1f;
                }
            Painted(im, 92, 4, 2f, 0.08f);
            // the halftone screen at 45 degrees: a dot per cell, as big as the ink it carries;
            // mixed in part, so the painted strokes still read under it
            const float Cell = 6.2f, Screen = 0.58f;   // (a coarse newspaper screen you can see)
            for (int j = 0; j < h; j++)
                for (int i = 0; i < w; i++)
                {
                    int o = (j * w + i) * 4;
                    float L = Clamp01(im.Px[o]);
                    float a = (i + j) * 0.7071f / Cell, b = (i - j) * 0.7071f / Cell;
                    float da = a - (float)Math.Floor(a) - 0.5f, db = b - (float)Math.Floor(b) - 0.5f;
                    float d = (float)Math.Sqrt(da * da + db * db) * Cell;
                    float r = (float)Math.Sqrt(1f - L) * Cell * 0.62f;
                    float dot = 1f - Smooth(r - 0.7f, r + 0.7f, d);   // 1 inside the dot (ink)
                    im.Px[o] = L + ((1f - dot) - L) * Screen;
                }
            return im;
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
