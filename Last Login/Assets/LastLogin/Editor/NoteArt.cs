using UnityEditor;
using UnityEngine;

namespace LastLogin.Build
{
    /// Handwritten notes drawn in C# at build time (no Python on the Windows PC): the glyphs of a
    /// handwriting face (Ink Free, as Tools/prints.py uses; Segoe Print, then Comic Sans, if it's
    /// missing) read out of Unity's dynamic font atlas and laid on paper -- cream, a little grain,
    /// a soft fold, pencil-grey ink. Saved to Generated/<name>.png, opaque.
    public static class NoteArt
    {
        /// `lines` from the top, each with an indent (fraction of the width). `w` x `h` pixels.
        public static Texture2D Note(string name, (string text, float indent)[] lines, int w, int h, int size = 58, int seed = 1)
        {
            var font = Font.CreateDynamicFontFromOSFont(new[] { "Ink Free", "Segoe Print", "Comic Sans MS", "Arial" }, size);
            string all = "";
            foreach (var l in lines) all += l.text;
            font.RequestCharactersInTexture(all, size, FontStyle.Normal);
            // the atlas (Alpha8, not readable): blitted out, its alpha read back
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

            // the paper: cream, grain, darker toward the edges, a fold across the middle
            var rnd = new System.Random(seed);
            var px = new Color[w * h];
            var paper = new Color(0.93f, 0.9f, 0.82f);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float ex = Mathf.Abs(x / (float)w - 0.5f) * 2f, ey = Mathf.Abs(y / (float)h - 0.5f) * 2f;
                    float edge = Mathf.SmoothStep(0.8f, 1f, Mathf.Max(ex, ey)) * 0.1f;
                    float grain = ((float)rnd.NextDouble() - 0.5f) * 0.035f;
                    float fold = Mathf.Exp(-Mathf.Pow((y - h * 0.52f) / 3f, 2f)) * 0.06f;
                    px[y * w + x] = paper * (1f - edge - fold) + new Color(grain, grain, grain, 0f);
                    px[y * w + x].a = 1f;
                }

            // the words, in pencil-grey ink, each line a touch off level like a hand
            var ink = new Color(0.2f, 0.21f, 0.27f);
            float lead = size * 1.32f, top = h - size * 1.25f;
            for (int li = 0; li < lines.Length; li++)
            {
                float penX = w * (0.08f + lines[li].indent), baseY = top - li * lead;
                float tilt = ((float)rnd.NextDouble() - 0.5f) * 0.02f;
                foreach (char c in lines[li].text)
                {
                    if (!font.GetCharacterInfo(c, out var ci, size)) continue;
                    for (int gy = ci.minY; gy < ci.maxY; gy++)
                        for (int gx = ci.minX; gx < ci.maxX; gx++)
                        {
                            float fx = (gx - ci.minX + 0.5f) / Mathf.Max(1, ci.maxX - ci.minX), fy = (gy - ci.minY + 0.5f) / Mathf.Max(1, ci.maxY - ci.minY);
                            var uv = ci.uvBottomLeft + (ci.uvBottomRight - ci.uvBottomLeft) * fx + (ci.uvTopLeft - ci.uvBottomLeft) * fy;
                            float a = atlas.GetPixelBilinear(uv.x, uv.y).a;
                            if (a <= 0.01f) continue;
                            int x = Mathf.RoundToInt(penX + gx), y = Mathf.RoundToInt(baseY + gy + (penX + gx) * tilt);
                            if (x < 0 || y < 0 || x >= w || y >= h) continue;
                            int k = y * w + x;
                            px[k] = Color.Lerp(px[k], ink, a * 0.92f);
                        }
                    penX += ci.advance;
                }
            }
            Object.DestroyImmediate(atlas);

            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.SetPixels(px); tex.Apply();
            string dst = $"{Builder.GenDir}/{name}.png";
            System.IO.File.WriteAllBytes(dst, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(dst);
            if (AssetImporter.GetAtPath(dst) is TextureImporter ti)
            {
                ti.textureType = TextureImporterType.Default; ti.sRGBTexture = true; ti.alphaSource = TextureImporterAlphaSource.None;
                ti.wrapMode = TextureWrapMode.Clamp; ti.mipmapEnabled = true; ti.filterMode = FilterMode.Trilinear; ti.anisoLevel = 4;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(dst);
        }
    }
}
