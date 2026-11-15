using System.Collections.Generic;
using UnityEngine;

namespace LastLogin.Build
{
    /// Type laid on a picture in C# at build time (no Python on this PC): a Windows face read out of
    /// Unity's dynamic font atlas, glyph by glyph, into a coverage array (0..1, rows from the TOP --
    /// as the pictures here are drawn). All the runs to be drawn are asked for up front, again until
    /// the atlas stops growing under them (asking as you go rebuilt it part way and left glyphs
    /// pointing at the wrong place: NewspaperEdit's hollow letters), then the atlas is read once.
    ///   using (var ts = new TextStamp(TextStamp.Hand, ("Page 47", 70, FontStyle.Normal))) ts.Draw(cov, w, h, ...);
    internal sealed class TextStamp : System.IDisposable
    {
        public static readonly string[] Hand = { "Ink Free", "Segoe Print", "Comic Sans MS", "Arial" };
        public static readonly string[] Heavy = { "Arial Black", "Arial", "Segoe UI" };

        readonly Font font;
        readonly Texture2D atlas;

        public TextStamp(string[] faces, params (string text, int size, FontStyle style)[] runs)
        {
            font = Font.CreateDynamicFontFromOSFont(faces, 40);
            bool rebuilt = true;
            System.Action<Font> onRebuilt = f => { if (f == font) rebuilt = true; };
            Font.textureRebuilt += onRebuilt;
            for (int tries = 0; rebuilt && tries < 4; tries++)
            {
                rebuilt = false;
                foreach (var r in runs) font.RequestCharactersInTexture(r.text, r.size, r.style);
            }
            Font.textureRebuilt -= onRebuilt;
            var src = font.material.mainTexture;
            var rt = RenderTexture.GetTemporary(src.width, src.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            Graphics.Blit(src, rt);
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            atlas = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false, true);
            atlas.ReadPixels(new Rect(0, 0, src.width, src.height), 0, 0);
            atlas.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
        }

        public float Width(string s, int size, FontStyle st = FontStyle.Normal)
        {
            float w = 0f;
            foreach (char c in s) if (font.GetCharacterInfo(c, out var ci, size, st)) w += ci.advance;
            return w;
        }

        /// `s` on `cov` (w x h, rows from the top): its baseline `baseline` px from the top, from
        /// `x` (or centred on it), tilted by `tilt` (px down per px along: a hand's line drifting).
        /// Returns where the pen stopped (x). Coverage is kept as the max (overlaps don't darken).
        public float Draw(float[] cov, int w, int h, string s, int size, FontStyle st, float x, float baseline, float alpha = 1f, float tilt = 0f, bool centre = false)
        {
            float pen = centre ? x - Width(s, size, st) / 2f : x, x0 = pen;
            foreach (char c in s)
            {
                if (!font.GetCharacterInfo(c, out var ci, size, st)) continue;
                int pen0 = Mathf.FloorToInt(pen + 0.5f);
                for (int gy = ci.minY; gy < ci.maxY; gy++)
                    for (int gx = ci.minX; gx < ci.maxX; gx++)
                    {
                        float fx = (gx - ci.minX + 0.5f) / Mathf.Max(1, ci.maxX - ci.minX), fy = (gy - ci.minY + 0.5f) / Mathf.Max(1, ci.maxY - ci.minY);
                        var uv = ci.uvBottomLeft + (ci.uvBottomRight - ci.uvBottomLeft) * fx + (ci.uvTopLeft - ci.uvBottomLeft) * fy;
                        float a = atlas.GetPixelBilinear(uv.x, uv.y).a * alpha;
                        if (a <= 0.01f) continue;
                        int px = pen0 + gx;
                        int py = Mathf.FloorToInt(baseline - gy - 1 + (px - x0) * tilt + 0.5f);
                        if (px < 0 || py < 0 || px >= w || py >= h) continue;
                        int k = py * w + px;
                        if (a > cov[k]) cov[k] = a;
                    }
                pen += ci.advance;
            }
            return pen;
        }

        public void Dispose()
        {
            if (atlas) Object.DestroyImmediate(atlas);
            if (font) Object.DestroyImmediate(font);
        }

        // ------------------------------------------------------------------ pictures, rows from the top

        /// A PNG read into colours with row 0 at the top.
        public static Color[] Load(string path, out int w, out int h)
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.LoadImage(System.IO.File.ReadAllBytes(path));
            w = tex.width; h = tex.height;
            var raw = tex.GetPixels();
            Object.DestroyImmediate(tex);
            var px = new Color[w * h];
            for (int y = 0; y < h; y++) System.Array.Copy(raw, (h - 1 - y) * w, px, y * w, w);
            return px;
        }

        /// Colours with row 0 at the top, written as a PNG.
        public static void Save(Color[] px, int w, int h, string path)
        {
            var raw = new Color[w * h];
            for (int y = 0; y < h; y++) System.Array.Copy(px, y * w, raw, (h - 1 - y) * w, w);
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.SetPixels(raw); tex.Apply();
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        /// `ink` laid over `px` by the coverage (its alpha -- a print's smoothness -- kept).
        public static void Ink(Color[] px, float[] cov, Color ink, float strength = 0.92f)
        {
            for (int k = 0; k < px.Length; k++)
                if (cov[k] > 0f) { float a = px[k].a; px[k] = Color.Lerp(px[k], ink, cov[k] * strength); px[k].a = a; }
        }

        public static Vector2 V(float x, float y) => new Vector2(x, y);

        /// Points round an ellipse (rows from the top), from angle a0 to a1 in degrees (0 = right, 90 = up).
        public static Vector2[] Arc(float cx, float cy, float rx, float ry, float a0, float a1, int n)
        {
            var pts = new Vector2[n + 1];
            for (int i = 0; i <= n; i++)
            {
                float a = Mathf.Lerp(a0, a1, i / (float)n) * Mathf.Deg2Rad;
                pts[i] = new Vector2(cx + rx * Mathf.Cos(a), cy - ry * Mathf.Sin(a));
            }
            return pts;
        }

        /// A hand's wavy underline from (x0, y) to (x1, y + drop), drawn with `pen`.
        public static void Underline(RenNoteArt.Pen pen, float x0, float x1, float y, float drop, float width)
        {
            var pts = new List<Vector2>();
            for (int i = 0; i <= 4; i++) { float u = i / 4f; pts.Add(new Vector2(Mathf.Lerp(x0, x1, u), y + drop * u + Mathf.Sin(u * 5.1f) * 1.2f)); }
            pen.Curve(pts.ToArray(), width, 0.8f);
        }
    }
}
