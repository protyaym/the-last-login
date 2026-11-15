using System.Collections.Generic;
using UnityEngine;

namespace LastLogin
{
    /// The aim reticle (user's design): a plain white circle. Over something interactive a faint
    /// ghost of it stays at full size while the circle itself shrinks over the dwell; when it is
    /// small the object is taken. A thin dark halo round the white line keeps it readable on pale
    /// walls as well as dark ones. Drawn from a distance field at the size it is shown (crisp at
    /// any resolution); one texture per radius step, all the same size so the circles share a centre.
    public static class Reticle
    {
        // at 1080p (pixels): full and end radius, white line width, dark halo width each side
        const float R = 20f, REnd = 4f, Line = 3f, Halo = 1.5f;
        const float HaloAlpha = 0.6f, GhostAlpha = 0.4f;
        // the whole reticle is 60 % transparent (user: at full strength it distracted)
        const float Opacity = 0.4f;

        static readonly Dictionary<int, Texture2D> cache = new Dictionary<int, Texture2D>();
        static float cacheK = -1f;

        /// How far the reticle reaches from the aim point (GUI pixels), for laying out labels under it.
        public static float Reach(float k) => (R + Line * 0.5f + Halo) * k;

        /// Draw centred on `centre` (GUI space, origin top left); `k` = screen height / 1080.
        /// `hovering`: the aim rests on something interactive; `dwell01`: how far its dwell is.
        public static void Draw(Vector2 centre, float k, bool hovering, float dwell01)
        {
            if (!Mathf.Approximately(k, cacheK)) { foreach (var t in cache.Values) Object.Destroy(t); cache.Clear(); cacheK = k; }
            var full = Ring(R, k);
            float n = full.width;
            var rect = new Rect(Mathf.Round(centre.x - n / 2f), Mathf.Round(centre.y - n / 2f), n, n);
            var c = GUI.color;
            GUI.color = new Color(c.r, c.g, c.b, c.a * Opacity);
            if (!hovering) GUI.DrawTexture(rect, full);
            else
            {
                GUI.color = new Color(c.r, c.g, c.b, c.a * Opacity * GhostAlpha);
                GUI.DrawTexture(rect, full);   // the ghost: where it started
                GUI.color = new Color(c.r, c.g, c.b, c.a * Opacity);
                GUI.DrawTexture(rect, Ring(Mathf.Lerp(R, REnd, Mathf.Clamp01(dwell01)), k));
            }
            GUI.color = c;
        }

        /// The circle at radius r (1080p pixels), in half-pixel steps.
        static Texture2D Ring(float r, float k)
        {
            int key = Mathf.RoundToInt(r * 2f);
            if (cache.TryGetValue(key, out var tex) && tex) return tex;
            r = key / 2f;
            int n = Mathf.CeilToInt(2f * Reach(k)) + 4;
            tex = new Texture2D(n, n, TextureFormat.RGBA32, false)
            { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            var px = new Color32[n * n];
            float s = 1f / k, half = n / 2f;   // one texture pixel in 1080p pixels
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float ux = (x + 0.5f - half) * s, uy = (y + 0.5f - half) * s;
                    float d = Mathf.Abs(Mathf.Sqrt(ux * ux + uy * uy) - r);
                    float white = Mathf.Clamp01(0.5f + (Line * 0.5f - d) / s);
                    float halo = Mathf.Clamp01(0.5f + (Line * 0.5f + Halo - d) / s) * HaloAlpha;
                    float a = white + halo * (1f - white);
                    float v = a > 1e-4f ? white / a : 0f;   // white over black
                    px[y * n + x] = new Color(v, v, v, a);
                }
            tex.SetPixels32(px);
            tex.Apply(false);
            cache[key] = tex;
            return tex;
        }
    }
}
