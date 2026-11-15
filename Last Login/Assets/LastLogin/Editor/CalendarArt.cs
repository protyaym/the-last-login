using UnityEditor;
using UnityEngine;

namespace LastLogin.Build
{
    /// Ren's wall calendar, July 1992, frozen on the night he went (user, 2026-11-14: it was a
    /// March 1991 page with no story behind it). The page is Tools/prints.py's (kept as
    /// SourceArt/cal_jul92_plain.png: no Python on this PC); at build time (FurnishUpper, before the
    /// calendar is hung) this
    ///   1. lifts off the page's red circle round the 14th (someone else's), putting back the grid
    ///      lines it crossed,
    ///   2. crosses off the 1st to the 12th in Ren's blue-black ballpoint (RenNoteArt.Pen), each X
    ///      a little different,
    ///   3. rings the 13th twice and writes "run it" in it, underlined -- his note's words ("to run
    ///      it: 1 - switch the PC on ...") -- nothing after it,
    ///   and writes Textures/print_cal_jul92.png (its alpha, the smoothness, kept).
    ///   Menu: The Last Login > Make Ren's Calendar
    public static class CalendarArt
    {
        const string Src = "SourceArt/cal_jul92_plain.png";
        const string Dst = MatLib.TexDir + "/print_cal_jul92.png";
        static readonly Color Ink = new Color32(26, 34, 88, 255);   // his ballpoint (RenNoteArt's)

        // the page's grid (prints.calendar_page, 900 x 1380, y down): July 1992 starts on a Wednesday
        const float GX = 40f, GY = 808f, CW = 820f / 7f, CH = 106f;
        static Vector2 Cell(int day) { int i = day + 2; return new Vector2(GX + (i % 7) * CW, GY + (i / 7) * CH); }

        [MenuItem("The Last Login/Make Ren's Calendar")]
        public static void Make()
        {
            if (!System.IO.File.Exists(Src)) { Debug.LogWarning($"[CalendarArt] {Src} is missing: the calendar stays as it is"); return; }
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.LoadImage(System.IO.File.ReadAllBytes(Src));
            int w = tex.width, h = tex.height;
            var raw = tex.GetPixels();
            var px = new Color[w * h];
            for (int y = 0; y < h; y++) System.Array.Copy(raw, (h - 1 - y) * w, px, y * w, w);

            // 1. the red circle off the 14th: its pixels filled across each row from the paper either
            // side, then the two grid lines it crossed copied back from further along them
            var c14 = Cell(14);
            int bx0 = (int)c14.x - 14, bx1 = (int)c14.x + 92, by0 = (int)c14.y - 14, by1 = (int)c14.y + 80;
            // the ring never touches the digits, so every pixel it marked is paper or grid line: each
            // is taken from the same place one cell to the right (the 15th, clean, its lines level)
            bool Red(Color c) => c.r - c.g > 0.03f && c.r - c.b > 0.02f;
            var mask = new bool[w * h];
            for (int y = by0; y <= by1; y++)
                for (int x = bx0; x <= bx1; x++)
                    if (Red(px[y * w + x]))
                        for (int dy = -3; dy <= 3; dy++)
                            for (int dx = -3; dx <= 3; dx++) mask[(y + dy) * w + x + dx] = true;
            int step = Mathf.RoundToInt(CW);
            for (int y = by0 - 3; y <= by1 + 3; y++)
                for (int x = bx0 - 3; x <= bx1 + 3; x++)
                    if (mask[y * w + x]) { float a = px[y * w + x].a; px[y * w + x] = px[y * w + x + step]; px[y * w + x].a = a; }

            // 2 + 3. his pen
            var cov = new float[w * h];
            var pen = new RenNoteArt.Pen(cov, w, h, 7131);
            var r = new System.Random(92);
            float F(float a, float b) => a + (float)r.NextDouble() * (b - a);
            for (int d = 1; d <= 12; d++)
            {
                var o = Cell(d);
                float i0 = F(12f, 20f), i1 = F(12f, 20f), i2 = F(10f, 18f), i3 = F(10f, 18f);
                // down-right, then the other way, the second a touch quicker and longer
                pen.Curve(new[] { o + new Vector2(i0, i2), o + new Vector2(CW * 0.5f + F(-4f, 4f), CH * 0.5f + F(-3f, 3f)), o + new Vector2(CW - i1, CH - i3) }, F(3.4f, 4.2f), F(0.8f, 1.6f));
                pen.Curve(new[] { o + new Vector2(CW - i1 + F(0f, 6f), i2 - F(0f, 6f)), o + new Vector2(CW * 0.5f + F(-4f, 4f), CH * 0.5f + F(-3f, 3f)), o + new Vector2(i0 - F(0f, 6f), CH - i3 + F(0f, 5f)) }, F(3.2f, 4.0f), F(0.8f, 1.6f));
            }
            var c13 = Cell(13);
            // the date ringed hard, round and round again; under it the words, underlined
            var mid = c13 + new Vector2(30f, 24f);
            pen.Curve(Ring(mid, 33f, 25f, 110f, 110f + 400f, 22), 4.6f, 1.4f);
            pen.Curve(Ring(mid + new Vector2(2f, 1f), 30f, 22f, 160f, 160f + 330f, 18), 3.4f, 1.6f);
            Words(cov, w, h, "run it", c13 + new Vector2(16f, 84f), 40, -0.04f);
            pen.Curve(new[] { c13 + new Vector2(14f, 94f), c13 + new Vector2(58f, 92f), c13 + new Vector2(102f, 88f) }, 3.6f, 0.8f);

            for (int k = 0; k < px.Length; k++)
                if (cov[k] > 0f) { float a = px[k].a; px[k] = Color.Lerp(px[k], Ink, cov[k] * 0.9f); px[k].a = a; }

            for (int y = 0; y < h; y++) System.Array.Copy(px, y * w, raw, (h - 1 - y) * w, w);
            tex.SetPixels(raw); tex.Apply();
            System.IO.File.WriteAllBytes(Dst, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(Dst);
        }

        /// Round an ellipse (y down) from a0 to a1 degrees, past a full turn if asked.
        static Vector2[] Ring(Vector2 c, float rx, float ry, float a0, float a1, int n)
        {
            var pts = new Vector2[n + 1];
            for (int i = 0; i <= n; i++)
            {
                float a = Mathf.Lerp(a0, a1, i / (float)n) * Mathf.Deg2Rad;
                float wob = 1f + 0.04f * Mathf.Sin(a * 3f + 0.7f);
                pts[i] = c + new Vector2(Mathf.Cos(a) * rx * wob, -Mathf.Sin(a) * ry * wob);
            }
            return pts;
        }

        /// Handwriting (Ink Free, NoteArt's way: the glyphs read out of Unity's dynamic font atlas)
        /// into the pen's coverage; `at` is the start of the baseline (y down), `tilt` its slope.
        static void Words(float[] cov, int w, int h, string text, Vector2 at, int size, float tilt)
        {
            var font = Font.CreateDynamicFontFromOSFont(new[] { "Ink Free", "Segoe Print", "Comic Sans MS", "Arial" }, size);
            font.RequestCharactersInTexture(text, size, FontStyle.Normal);
            var src = font.material.mainTexture;
            var rt = RenderTexture.GetTemporary(src.width, src.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            Graphics.Blit(src, rt);
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var atlas = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false, true);
            atlas.ReadPixels(new Rect(0, 0, src.width, src.height), 0, 0);
            atlas.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            float penX = at.x;
            foreach (char ch in text)
            {
                if (!font.GetCharacterInfo(ch, out var ci, size)) continue;
                for (int gy = ci.minY; gy < ci.maxY; gy++)
                    for (int gx = ci.minX; gx < ci.maxX; gx++)
                    {
                        float fx = (gx - ci.minX + 0.5f) / Mathf.Max(1, ci.maxX - ci.minX), fy = (gy - ci.minY + 0.5f) / Mathf.Max(1, ci.maxY - ci.minY);
                        var uv = ci.uvBottomLeft + (ci.uvBottomRight - ci.uvBottomLeft) * fx + (ci.uvTopLeft - ci.uvBottomLeft) * fy;
                        float a = atlas.GetPixelBilinear(uv.x, uv.y).a;
                        if (a <= 0.01f) continue;
                        // bolder than the face: a ballpoint pressed hard
                        for (int o = 0; o < 4; o++)
                        {
                            int x = Mathf.RoundToInt(penX + gx) + (o & 1), y = Mathf.RoundToInt(at.y - gy + (penX + gx - at.x) * tilt) + (o >> 1);
                            if (x < 0 || y < 0 || x >= w || y >= h) continue;
                            int k = y * w + x;
                            if (a > cov[k]) cov[k] = a;
                        }
                    }
                penX += ci.advance;
            }
            Object.DestroyImmediate(atlas);
        }
    }
}
