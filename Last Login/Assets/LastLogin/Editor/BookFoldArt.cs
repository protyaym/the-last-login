using UnityEditor;
using UnityEngine;
using K = LastLogin.PaintKit;

namespace LastLogin.Build
{
    /// The cream book in the item viewer as a book, not a loose sheet (user, 2026-11-14: "a book
    /// folded in half so that only one page is seen"): page 47 (Textures/print_book_p47.png, Ren's
    /// sketch on it: BookPageArt) as the right-hand page of a paperback bent back on its spine --
    /// the page curving down into the gutter at the left (squeezed and shaded, a little taller
    /// there, a highlight where it turns), the pages folded under it showing as a thick block of
    /// page edges along the right and the bottom, the cream cloth cover round them and its spine
    /// rolled at the left, a soft shadow under it all. On a transparent ground ->
    /// Generated/ui_book_p47_open.png (the viewer shows it larger: Pickup.viewSize).
    public static class BookFoldArt
    {
        const string Src = MatLib.TexDir + "/print_book_p47.png";
        const string Dst = Builder.GenDir + "/ui_book_p47_open.png";
        const int N = 1024;
        // the page on the canvas (px, rows from the top), the block's depth, the cover's margin
        const float PX0 = 214f, PY0 = 120f, PW = 716f, PH = 716f, Block = 28f, Lean = 0.62f;

        [MenuItem("The Last Login/Make Open Book Picture")]
        public static Texture2D Make()
        {
            if (!System.IO.File.Exists(Src)) { Debug.LogWarning($"[BookFoldArt] {Src} is missing"); return null; }
            var page = TextStamp.Load(Src, out int pw, out int ph);
            var px = new Color[N * N];   // transparent
            var shadow = new float[N * N];

            // the cover: the block's outline, a little bigger, under everything; its spine rolled round at the left
            var cloth = new Color(0.82f, 0.76f, 0.6f);
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float fx = x + 0.5f, fy = y + 0.5f;
                    // the block with its cover: the page's rectangle swept down-right by the block's depth
                    bool inCover = false; float coverT = 0f;
                    for (float t = Block + 5f; t >= 0f; t -= 1f)
                        if (InPage(fx - t * Lean, fy - t, 3f)) { inCover = true; coverT = t; break; }
                    bool spine = fx >= PX0 - 44f && fx < PX0 + 6f && fy > PY0 - 10f && fy < PY0 + PH + Block + 8f;
                    if (!inCover && !spine) continue;
                    shadow[y * N + x] = 1f;
                    float weave = 0.94f + 0.06f * K.Fbm(x * 0.35f, y * 0.35f, 71, 2);
                    Color c;
                    if (spine && fx < PX0)
                    {
                        // the spine rolled round: a cylinder, darker away from the light
                        float u = Mathf.InverseLerp(PX0 - 44f, PX0 + 6f, fx);
                        c = cloth * (0.5f + 0.42f * Mathf.Sin(u * Mathf.PI * 0.9f + 0.15f)) * weave;
                        if (fy < PY0 - 4f || fy > PY0 + PH + Block + 2f) c *= 0.85f;
                    }
                    else c = cloth * weave * (coverT > Block ? 0.78f : 0.9f);   // its edge, a shade darker
                    c.a = 1f;
                    px[y * N + x] = c;
                }
            // the folded-under pages: their edges, a stripe a page, darker the deeper
            for (float t = Block; t >= 1f; t -= 1f)
            {
                float shade = 0.95f - 0.006f * t;
                var edge = new Color(0.9f, 0.86f, 0.76f) * shade * (0.93f + 0.07f * Mathf.Sin(t * 2.9f));
                edge.a = 1f;
                for (int y = Mathf.FloorToInt(PY0 + t - 6f); y < Mathf.CeilToInt(PY0 + PH + t + 6f); y++)
                    for (int x = Mathf.FloorToInt(PX0 + t * Lean - 2f); x < Mathf.CeilToInt(PX0 + PW + t * Lean + 2f); x++)
                    {
                        if (x < 0 || y < 0 || x >= N || y >= N) continue;
                        if (InPage(x + 0.5f - t * Lean, y + 0.5f - t, 0f)) px[y * N + x] = edge;
                    }
            }
            // the page itself, bending into the gutter
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float fx = x + 0.5f, fy = y + 0.5f;
                    if (!InPage(fx, fy, 0f)) continue;
                    float s = (fx - PX0) / PW;
                    float near = 1f - LastLogin.PaintKit.Smooth(0f, 0.15f, s);           // 1 at the spine
                    float u = s < 0.14f ? s + 0.05f * Mathf.Pow(1f - s / 0.14f, 2f) : s;   // squeezed into the gutter
                    float grow = 1f + 0.03f * near;                                // the page rises toward the spine
                    float v = ((fy - (PY0 + PH / 2f)) / grow + PH / 2f) / PH;
                    var c = Sample(page, pw, ph, u, v);
                    float sh = 1f - 0.5f * near * near - 0.12f * near;             // the gutter's shadow
                    sh += 0.05f * Mathf.Exp(-Mathf.Pow((s - 0.17f) / 0.03f, 2f));   // light on the turn
                    sh *= 1f - 0.05f * LastLogin.PaintKit.Smooth(0.75f, 1f, s);              // the far edge in a touch of shade
                    c = c * sh; c.a = 1f;
                    px[y * N + x] = c;
                }
            // the shadow under it, soft, down and to the right
            var blurred = Blur(shadow, N, 14, 3);
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    int k = y * N + x;
                    if (px[k].a > 0f) continue;
                    int sx = x - 16, sy = y - 22;
                    float a = sx >= 0 && sy >= 0 ? blurred[sy * N + sx] * 0.55f : 0f;
                    px[k] = new Color(0.05f, 0.03f, 0.03f, a);
                }
            TextStamp.Save(px, N, N, Dst);
            AssetDatabase.ImportAsset(Dst);
            if (AssetImporter.GetAtPath(Dst) is TextureImporter ti)
            {
                ti.textureType = TextureImporterType.Default; ti.sRGBTexture = true; ti.alphaSource = TextureImporterAlphaSource.FromInput;
                ti.alphaIsTransparency = true; ti.wrapMode = TextureWrapMode.Clamp; ti.mipmapEnabled = true; ti.filterMode = FilterMode.Trilinear;
                ti.textureCompression = TextureImporterCompression.Uncompressed; ti.npotScale = TextureImporterNPOTScale.None;
                ti.SaveAndReimport();
            }
            Debug.Log($"[BookFoldArt] {Dst}");
            return AssetDatabase.LoadAssetAtPath<Texture2D>(Dst);
        }

        /// Inside the page as drawn (a little taller toward the spine), `grow` px more all round.
        static bool InPage(float x, float y, float grow)
        {
            float s = (x - PX0) / PW;
            if (s < -grow / PW || s > 1f + grow / PW) return false;
            float near = 1f - LastLogin.PaintKit.Smooth(0f, 0.15f, Mathf.Clamp01(s));
            float half = PH / 2f * (1f + 0.03f * near) + grow;
            return Mathf.Abs(y - (PY0 + PH / 2f)) <= half;
        }

        static Color Sample(Color[] img, int w, int h, float u, float v)
        {
            float x = Mathf.Clamp(u * w - 0.5f, 0f, w - 1.001f), y = Mathf.Clamp(v * h - 0.5f, 0f, h - 1.001f);
            int x0 = (int)x, y0 = (int)y; float fx = x - x0, fy = y - y0;
            var a = Color.Lerp(img[y0 * w + x0], img[y0 * w + x0 + 1], fx);
            var b = Color.Lerp(img[(y0 + 1) * w + x0], img[(y0 + 1) * w + x0 + 1], fx);
            return Color.Lerp(a, b, fy);
        }

        /// A box blur run `passes` times (near enough a gaussian).
        static float[] Blur(float[] a, int n, int r, int passes)
        {
            var t = new float[a.Length];
            for (int p = 0; p < passes; p++)
            {
                for (int y = 0; y < n; y++)
                {
                    float s = 0f;
                    for (int x = -r; x < n + r; x++)
                    {
                        if (x + r < n) s += a[y * n + x + r];
                        if (x - r - 1 >= 0) s -= a[y * n + x - r - 1];
                        if (x >= 0 && x < n) t[y * n + x] = s / (2 * r + 1);
                    }
                }
                for (int x = 0; x < n; x++)
                {
                    float s = 0f;
                    for (int y = -r; y < n + r; y++)
                    {
                        if (y + r < n) s += t[(y + r) * n + x];
                        if (y - r - 1 >= 0) s -= t[(y - r - 1) * n + x];
                        if (y >= 0 && y < n) a[y * n + x] = s / (2 * r + 1);
                    }
                }
            }
            return a;
        }
    }
}
