using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace LastLogin.Build
{
    /// The newspaper cutting's edit (user, 2026-11-12: shown as a picture first, then approved: "Yes,
    /// use it"). Chapter1.NewspaperCutting runs `Apply` on the painted cutting at build time;
    /// `Preview` (menu) runs it on a copy of Generated/ui_newspaper_cutting.png into
    /// Snapshots/newspaper_edit_preview(_crt).png. The edit: under Ren's photo the column is set again --
    /// a caption with his age and the date he went missing, a bold pull-quote of the light left on,
    /// and one short paragraph (his father repairs computers; the Sheriff's number). Drawn in C#
    /// with Windows' Times New Roman (no Python, no Hoefler Text on this PC); the headline, the
    /// masthead, the deck, the photo and the left column stay as they are.
    ///   Unity.exe -batchmode -projectPath . -executeMethod LastLogin.Build.NewspaperEdit.Preview -quit
    public static class NewspaperEdit
    {
        // DRAFT words
        public const string Caption = "Ren Sato, 16";
        public const string CaptionSub = "missing since the night of July 13";
        public const string Quote = "“His family has left a light on in his room every night since.”";
        public const string Body = "The boy’s father, who repairs computers at home, declined to comment. Anyone with information is asked to call the Sheriff’s Office at (555) 0142.";

        // the right-hand column under the photo, in the picture's pixels from the top left
        const int X0 = 515, X1 = 955, Top = 952, Bottom = 1478, EraseX0 = 507, EraseX1 = 964;

        [MenuItem("The Last Login/Preview Newspaper Edit")]
        public static void Preview()
        {
            string src = $"{Builder.GenDir}/ui_newspaper_cutting.png";
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.LoadImage(System.IO.File.ReadAllBytes(src));
            int w = tex.width, h = tex.height;
            var px = tex.GetPixels();
            EditColumn(px, w, h);

            tex.SetPixels(px); tex.Apply();
            System.IO.Directory.CreateDirectory("Snapshots");
            System.IO.File.WriteAllBytes("Snapshots/newspaper_edit_preview.png", tex.EncodeToPNG());
            // as big as it is on the CRT: the cutting is 900 / 1080 of the screen's height -> 640 px at 768
            SaveScaled(tex, 640, "Snapshots/newspaper_edit_preview_crt.png");
            Object.DestroyImmediate(tex);
        }

        /// The game's cutting (Chapter1.NewspaperCutting, approved by the user 2026-11-12): the edit
        /// on the painted cutting, before its back is made from it and it's saved.
        public static void Apply(PaintKit.Img img)
        {
            int w = img.W, h = img.H;
            var px = new Color[w * h];
            for (int k = 0; k < px.Length; k++) px[k] = new Color(img.Px[k * 4], img.Px[k * 4 + 1], img.Px[k * 4 + 2], img.Px[k * 4 + 3]);
            EditColumn(px, w, h);
            Highlight(px, w, h);
            for (int k = 0; k < px.Length; k++) { img.Px[k * 4] = px[k].r; img.Px[k * 4 + 1] = px[k].g; img.Px[k * 4 + 2] = px[k].b; img.Px[k * 4 + 3] = px[k].a; }
        }

        // ------------------------------------------------------------------ the highlighter

        /// The words someone ran a yellow highlighter over (user, 2026-11-14: "at a 3 second glance,
        /// we know what is being talked about"), in the picture's pixels from the top left: from x0
        /// to x1, the line's middle at y, the band `tall` px. Read together they tell it -- Ren Sato,
        /// the 16-year-old, missing since the night of July 13; no sign of forced entry and nothing
        /// was taken; a light on in his room. Measured off the cutting as built (cutting.py's left
        /// column; this file's column under the photo).
        static readonly (float x0, float x1, float y, float tall)[] Marks =
        {
            (40f, 403f, 546f, 31f),     // Ren Sato, the 16-year-old
            (217f, 490f, 583f, 31f),    // missing since the
            (40f, 332f, 620f, 31f),     // night of July 13,
            (338f, 494f, 1090f, 31f),   // no sign of
            (40f, 490f, 1127f, 31f),    // forced entry and nothing was
            (40f, 131f, 1166f, 29f),    // taken.
            (533f, 934f, 1166f, 50f),   // light on in his room
        };
        static readonly Color Marker = new Color(1f, 0.93f, 0.16f);   // fluorescent yellow, laid on like ink (multiplied)

        /// A highlighter's strokes: a translucent yellow multiplied into the paper under the type
        /// (the type stays black), each band a hand's -- a little off level and wavering, its ends
        /// cut at the felt tip's slant, streaky along its length, the ink pooled at its edges and
        /// where the tip touched down. On `px` (rows from the bottom).
        static void Highlight(Color[] px, int w, int h)
        {
            for (int m = 0; m < Marks.Length; m++)
            {
                var (x0, x1, yc, tall) = Marks[m];
                float half = tall / 2f, slope = (m % 2 == 0 ? 1f : -1f) * (1.2f + 0.4f * (m % 3)) / Mathf.Max(1f, x1 - x0);
                float ph = m * 1.93f, lift = 2f;   // the hand runs a little low: the band's middle under the letters'
                int xa = Mathf.FloorToInt(x0 - 12f), xb = Mathf.CeilToInt(x1 + 12f), ya = Mathf.FloorToInt(yc - half - 6f), yb = Mathf.CeilToInt(yc + half + 6f);
                for (int y = ya; y <= yb; y++)
                    for (int x = xa; x <= xb; x++)
                    {
                        if (x < 0 || x >= w || y < 0 || y >= h) continue;
                        float mid = yc + lift + (x - x0) * slope + 1.1f * Mathf.Sin((x - x0) * 0.011f + ph);
                        float v = (y - mid) / half;                       // -1 top edge .. 1 bottom edge
                        if (Mathf.Abs(v) > 1.15f) continue;
                        float tip = 7f * v;                                // the chisel tip: both ends slanted
                        float along = Mathf.Min(x - (x0 + tip), (x1 + tip) - x);
                        if (along < -1.5f) continue;
                        float edge = Mathf.Clamp01((1f - Mathf.Abs(v)) * half / 1.4f) * Mathf.Clamp01((along + 1.5f) / 2.5f);
                        // streaks along the stroke (the felt's ridges), the edges and the touch-down darker
                        float streak = 0.07f * Mathf.Sin(v * 17f + ph) + 0.05f * Mathf.Sin(v * 41f + ph * 2.3f + x * 0.004f);
                        float pool = 0.16f * LastLogin.PaintKit.Smooth(0.72f, 1f, Mathf.Abs(v)) + 0.12f * Mathf.Exp(-Mathf.Max(0f, along) / 7f);
                        float a = Mathf.Clamp01((0.9f + streak + pool) * edge);
                        int k = (h - 1 - y) * w + x;
                        var c = px[k];
                        var o = new Color(c.r * Mathf.Lerp(1f, Marker.r, a), c.g * Mathf.Lerp(1f, Marker.g, a), c.b * Mathf.Lerp(1f, Marker.b, a), c.a);
                        px[k] = o;
                    }
            }
        }

        /// The column under the photo set again, on `px` (rows from the bottom, `w` x `h`).
        static void EditColumn(Color[] px, int w, int h)
        {
            Erase(px, w, h);

            string[] fonts = { "Times New Roman", "Georgia", "Arial" };
            // fit the quote first (measuring only): the largest size whose lines leave room for the
            // paragraph. Then a fresh font asked for just the final runs, so its atlas holds exactly
            // those (asking for many sizes rebuilt it part way and left glyphs pointing at the wrong
            // place -- hollow letters)
            var probe = Font.CreateDynamicFontFromOSFont(fonts, 40);
            probe.RequestCharactersInTexture(Body, 30, FontStyle.Normal);
            List<string> quoteLines = null, bodyLines = Wrap(probe, null, Body, 30, FontStyle.Normal, X1 - X0);
            int quoteSize;
            for (quoteSize = 46; quoteSize >= 34; quoteSize -= 2)
            {
                probe.RequestCharactersInTexture(Quote, quoteSize, FontStyle.BoldAndItalic);
                quoteLines = Wrap(probe, null, Quote, quoteSize, FontStyle.BoldAndItalic, X1 - X0 - 30);
                float need = 48 + 40 + 30 + quoteLines.Count * quoteSize * 1.16f + 34 + bodyLines.Count * 37;
                if (Top + need <= Bottom) break;
            }
            Object.DestroyImmediate(probe);
            var serif = Font.CreateDynamicFontFromOSFont(fonts, 40);
            var runs = new[] { (Quote, quoteSize, FontStyle.BoldAndItalic), (Caption, 40, FontStyle.Bold), (CaptionSub, 30, FontStyle.Italic), (Body, 30, FontStyle.Normal) };
            bool rebuilt = true;
            System.Action<Font> onRebuilt = f => { if (f == serif) rebuilt = true; };
            Font.textureRebuilt += onRebuilt;
            for (int tries = 0; rebuilt && tries < 4; tries++)   // until a pass asks without the atlas growing under it
            {
                rebuilt = false;
                foreach (var r in runs) serif.RequestCharactersInTexture(r.Item1, r.Item2, r.Item3);
            }
            Font.textureRebuilt -= onRebuilt;
            var atlas = ReadAtlas(serif);

            var ink = new Color(0.15f, 0.13f, 0.11f);
            float cx = (X0 + X1) / 2f;

            float y = Top + 44;   // baselines, from the top
            Line(px, w, h, serif, atlas, Caption, 40, FontStyle.Bold, cx, y, ink, center: true); y += 36;
            Line(px, w, h, serif, atlas, CaptionSub, 30, FontStyle.Italic, cx, y, ink, center: true); y += 26;
            Rule(px, w, h, X0 + 30, X1 - 30, y, ink); Rule(px, w, h, X0 + 30, X1 - 30, y + 4, ink, 1);
            y += 18 + quoteSize;
            foreach (var l in quoteLines) { Line(px, w, h, serif, atlas, l, quoteSize, FontStyle.BoldAndItalic, cx, y, ink, center: true); y += quoteSize * 1.16f; }
            y += -quoteSize * 0.16f + 10;
            Rule(px, w, h, X0 + 30, X1 - 30, y, ink, 1); Rule(px, w, h, X0 + 30, X1 - 30, y + 4, ink);
            y += 40;
            for (int i = 0; i < bodyLines.Count; i++)
            {
                Line(px, w, h, serif, atlas, bodyLines[i], 30, FontStyle.Normal, X0, y, ink, justifyTo: i < bodyLines.Count - 1 ? X1 - X0 : 0);
                y += 37;
            }
            Object.DestroyImmediate(atlas); Object.DestroyImmediate(serif);
            if (y - 37 > Bottom) Debug.LogWarning($"[Newspaper] the column runs {y - 37 - Bottom:0} px past its bottom");
            Debug.Log($"[Newspaper] column set: quote at {quoteSize} px in {quoteLines.Count} lines, the column ends at {y - 37:0} (bottom {Bottom})");
        }

        /// The column's old words taken off the paper: per channel the lightest value nearby (the
        /// paper between the strokes), softened, a little grain back, feathered at the edges.
        static void Erase(Color[] px, int w, int h)
        {
            int x0 = EraseX0, x1 = EraseX1, y0 = h - 1 - Bottom - 6, y1 = h - 1 - (Top + 2);   // texture rows, y up
            int bw = x1 - x0 + 1, bh = y1 - y0 + 1;
            var a = new Color[bw * bh];
            for (int y = 0; y < bh; y++) for (int x = 0; x < bw; x++) a[y * bw + x] = px[(y0 + y) * w + x0 + x];
            a = MaxFilter(a, bw, bh, 8);
            a = BoxBlur(a, bw, bh, 6);
            var rnd = new System.Random(5);
            for (int y = 0; y < bh; y++)
                for (int x = 0; x < bw; x++)
                {
                    float fx = Mathf.Min(x, bw - 1 - x) / 6f, fy = Mathf.Min(y, bh - 1 - y) / 6f;
                    float k = Mathf.Clamp01(Mathf.Min(fx, fy));
                    float g = ((float)rnd.NextDouble() - 0.5f) * 0.03f;
                    var paper = a[y * bw + x] * 0.985f + new Color(g, g, g, 0f);
                    int i = (y0 + y) * w + x0 + x;
                    var c = Color.Lerp(px[i], paper, k); c.a = px[i].a;
                    px[i] = c;
                }
        }

        static Color[] MaxFilter(Color[] a, int w, int h, int r)
        {
            var t = new Color[a.Length]; var o = new Color[a.Length];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    var m = new Color(0, 0, 0, 1);
                    for (int k = Mathf.Max(0, x - r); k <= Mathf.Min(w - 1, x + r); k++) { var c = a[y * w + k]; m.r = Mathf.Max(m.r, c.r); m.g = Mathf.Max(m.g, c.g); m.b = Mathf.Max(m.b, c.b); }
                    t[y * w + x] = m;
                }
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    var m = new Color(0, 0, 0, 1);
                    for (int k = Mathf.Max(0, y - r); k <= Mathf.Min(h - 1, y + r); k++) { var c = t[k * w + x]; m.r = Mathf.Max(m.r, c.r); m.g = Mathf.Max(m.g, c.g); m.b = Mathf.Max(m.b, c.b); }
                    o[y * w + x] = m;
                }
            return o;
        }

        static Color[] BoxBlur(Color[] a, int w, int h, int r)
        {
            var t = new Color[a.Length]; var o = new Color[a.Length];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    Color s = Color.clear; int n = 0;
                    for (int k = Mathf.Max(0, x - r); k <= Mathf.Min(w - 1, x + r); k++) { s += a[y * w + k]; n++; }
                    t[y * w + x] = s / n;
                }
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    Color s = Color.clear; int n = 0;
                    for (int k = Mathf.Max(0, y - r); k <= Mathf.Min(h - 1, y + r); k++) { s += t[k * w + x]; n++; }
                    o[y * w + x] = s / n;
                }
            return o;
        }

        static Texture2D ReadAtlas(Font font)
        {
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
            return atlas;
        }

        static float Width(Font f, string s, int size, FontStyle st)
        {
            float wdt = 0;
            foreach (char c in s) if (f.GetCharacterInfo(c, out var ci, size, st)) wdt += ci.advance;
            return wdt;
        }

        static List<string> Wrap(Font f, Texture2D atlas, string text, int size, FontStyle st, float width)
        {
            var lines = new List<string>(); string cur = "";
            foreach (var word in text.Split(' '))
            {
                string next = cur.Length == 0 ? word : cur + " " + word;
                if (cur.Length > 0 && Width(f, next, size, st) > width) { lines.Add(cur); cur = word; }
                else cur = next;
            }
            if (cur.Length > 0) lines.Add(cur);
            return lines;
        }

        /// One line of type, its baseline `baseTop` px from the top: centred on `x`, or from `x`
        /// (justified to `justifyTo` px when > 0).
        static void Line(Color[] px, int w, int h, Font f, Texture2D atlas, string s, int size, FontStyle st, float x, float baseTop, Color ink, bool center = false, float justifyTo = 0f)
        {
            float wdt = Width(f, s, size, st);
            int gaps = 0; foreach (char c in s) if (c == ' ') gaps++;
            float extra = justifyTo > 0f && gaps > 0 ? (justifyTo - wdt) / gaps : 0f;
            float pen = center ? x - wdt / 2f : x;
            float baseY = h - 1 - baseTop;   // texture rows, y up
            foreach (char c in s)
            {
                if (!f.GetCharacterInfo(c, out var ci, size, st)) continue;
                // the glyph's start rounded once: rounding pen + gx for each column, with the pen on a
                // half pixel (centred lines, justified gaps), skipped every other column (round half
                // to even) -- the letters came out striped
                int pen0 = Mathf.FloorToInt(pen + 0.5f);
                for (int gy = ci.minY; gy < ci.maxY; gy++)
                    for (int gx = ci.minX; gx < ci.maxX; gx++)
                    {
                        float fx = (gx - ci.minX + 0.5f) / Mathf.Max(1, ci.maxX - ci.minX), fy = (gy - ci.minY + 0.5f) / Mathf.Max(1, ci.maxY - ci.minY);
                        var uv = ci.uvBottomLeft + (ci.uvBottomRight - ci.uvBottomLeft) * fx + (ci.uvTopLeft - ci.uvBottomLeft) * fy;
                        float a = atlas.GetPixelBilinear(uv.x, uv.y).a;
                        if (a <= 0.01f) continue;
                        int px0 = pen0 + gx, py = Mathf.FloorToInt(baseY + 0.5f) + gy;
                        if (px0 < 0 || py < 0 || px0 >= w || py >= h) continue;
                        int k = py * w + px0;
                        var o = Color.Lerp(px[k], ink, a * 0.9f); o.a = px[k].a;
                        px[k] = o;
                    }
                pen += ci.advance + (c == ' ' ? extra : 0f);
            }
        }

        static void Rule(Color[] px, int w, int h, int x0, int x1, float yTop, Color ink, int thick = 2)
        {
            int y = Mathf.RoundToInt(h - 1 - yTop);
            for (int t = 0; t < thick; t++)
                for (int x = x0; x <= x1; x++)
                {
                    int k = (y - t) * w + x;
                    if (k < 0 || k >= px.Length) continue;
                    var o = Color.Lerp(px[k], ink, 0.8f); o.a = px[k].a;
                    px[k] = o;
                }
        }

        static void SaveScaled(Texture2D t, int height, string path)
        {
            int width = Mathf.RoundToInt(t.width * height / (float)t.height);
            var rt = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var prevFilter = t.filterMode; t.filterMode = FilterMode.Bilinear;
            // two halvings first so the shrink averages (a single bilinear blit skips pixels)
            var mid = RenderTexture.GetTemporary(t.width / 2, t.height / 2, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(t, mid);
            Graphics.Blit(mid, rt);
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var o = new Texture2D(width, height, TextureFormat.RGBA32, false);
            o.ReadPixels(new Rect(0, 0, width, height), 0, 0); o.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt); RenderTexture.ReleaseTemporary(mid);
            t.filterMode = prevFilter;
            System.IO.File.WriteAllBytes(path, o.EncodeToPNG());
            Object.DestroyImmediate(o);
        }
    }
}
