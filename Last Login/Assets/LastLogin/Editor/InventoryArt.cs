using System;
using static LastLogin.PaintKit;

namespace LastLogin.Build
{
    /// The inventory's look (instructions P6a), in the house's paint: the tray is a strip of the same
    /// brown leather as Chiro's bag, stitched, one patch per item (user: no white card behind them);
    /// the item viewer lays things in a banded pool of warm lamp light, like the rooms' lamps.
    /// No UnityEngine (PaintKit).
    public static class InventoryArt
    {
        static float Noise(float x, float y)
        {
            float H(int i, int j) { int n = i * 374761393 + j * 668265263; n = (n ^ (n >> 13)) * 1274126177; return ((n ^ (n >> 16)) & 0xffff) / 65535f; }
            int x0 = (int)Math.Floor(x), y0 = (int)Math.Floor(y);
            float fx = x - x0, fy = y - y0, sx = fx * fx * (3 - 2 * fx), sy = fy * fy * (3 - 2 * fy);
            float a = H(x0, y0) + (H(x0 + 1, y0) - H(x0, y0)) * sx, b = H(x0, y0 + 1) + (H(x0 + 1, y0 + 1) - H(x0, y0 + 1)) * sx;
            return a + (b - a) * sy;
        }

        public const int SlotW = 392, SlotH = 448;

        /// One leather patch: the strip's piece for one item. Seamless enough top and bottom to stack.
        public static Img Slot()
        {
            var im = new Img(SlotW, SlotH, 0, 0);
            Sdf box = p => RoundBox(p, SlotW / 2f, SlotH / 2f, SlotW / 2f - 4f, SlotH / 2f - 2f, 12f);
            var dark = Hex("#3B2418"); var light = Hex("#6B4530");
            Fill(im, 0, 0, SlotW, SlotH, box, (p, d) =>
            {
                float grain = 0.6f * Noise(p.x * 0.22f, p.y * 0.22f) + 0.4f * Noise(p.x * 0.7f + 9f, p.y * 0.7f + 4f);
                float wear = Noise(p.x * 0.018f + 3f, p.y * 0.018f);
                var c = C.Lerp(dark, light, Clamp01(0.15f + 0.55f * grain + 0.35f * wear));
                c = Lit(c, -0.7f * (1f - Smooth(2f, 34f, -d)));   // the edges handled dark
                return c;
            });
            // the stitching, up both long sides and along the bottom of the patch
            var thread = Hex("#C9AE82");
            void Stitch(float x0, float y0, float x1, float y1)
            {
                float hx = Math.Abs(x1 - x0) / 2f + 1.2f, hy = Math.Abs(y1 - y0) / 2f + 1.2f, cx = (x0 + x1) / 2f, cy = (y0 + y1) / 2f;
                Sdf s = p => RoundBox(p, cx, cy, hx, hy, 1.5f);
                Fill(im, cx - hx - 2, cy - hy - 2, cx + hx + 2, cy + hy + 2, s, (p, d) => C.Lerp(thread, dark, 0.2f * Noise(p.x, p.y)));
            }
            for (float y = 12f; y < SlotH - 12f; y += 22f) { Stitch(18f, y, 18f, y + 12f); Stitch(SlotW - 18f, y, SlotW - 18f, y + 12f); }
            return Painted(im, 66, 3, 1.5f, 0.05f).Bleed();
        }

        /// The viewer's pool of light: soft warm bands, their edges wandering like the lamps'.
        public static Img Pool()
        {
            const int S = 512;
            var im = new Img(S, S, 0, 0);
            for (int j = 0; j < S; j++)
                for (int i = 0; i < S; i++)
                {
                    float u = (i + 0.5f) / S * 2f - 1f, v = (j + 0.5f) / S * 2f - 1f;
                    float r = (float)Math.Sqrt(u * u + v * v) + 0.13f * (Noise(i * 0.016f, j * 0.016f) - 0.5f) + 0.05f * (Noise(i * 0.07f + 5f, j * 0.07f) - 0.5f);
                    float a = SoftBands(Clamp01(1f - r), 4f, 0.2f);
                    a *= Smooth(0f, 0.25f, 1f - r);
                    int o = (j * S + i) * 4;
                    im.Px[o] = 0.93f; im.Px[o + 1] = 0.62f; im.Px[o + 2] = 0.34f; im.Px[o + 3] = Clamp01(a);
                }
            return im;
        }
    }
}
