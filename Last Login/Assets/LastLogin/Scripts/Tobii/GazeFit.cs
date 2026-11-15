using System.Collections.Generic;
using UnityEngine;

namespace LastLogin
{
    /// The correction the street-lamp calibration fits (GazeCalibration): from Tobii's gaze -- already
    /// through the player's Tobii profile, normalised to the display -- to the game's screen pixels.
    /// A second-order polynomial per axis (1, u, v, u^2, uv, v^2), its curved terms held back a little
    /// (ridge) so it can't swing wildly between the points; affine when there are fewer than 6. It
    /// also takes up the game window's place and size on the display (the editor's Game view), so
    /// nothing else needs to know where the window is. Pure maths: tested on its own.
    public class GazeFit
    {
        public double[] cx, cy;   // coefficients per axis
        public bool Quadratic => cx != null && cx.Length == 6;
        public bool Valid => cx != null;

        public Vector2 Map(Vector2 uv)
        {
            if (!Valid) return uv;
            var f = Features(uv, Quadratic);
            double x = 0, y = 0;
            for (int i = 0; i < f.Length; i++) { x += cx[i] * f[i]; y += cy[i] * f[i]; }
            return new Vector2((float)x, (float)y);
        }

        static double[] Features(Vector2 uv, bool quad) => quad
            ? new double[] { 1, uv.x, uv.y, uv.x * uv.x, uv.x * uv.y, uv.y * uv.y }
            : new double[] { 1, uv.x, uv.y };

        /// Fits raw -> target (screen px). `ridge` damps the curved terms (relative to the data's
        /// scale). Null if too few points (< 3).
        public static GazeFit Solve(IList<Vector2> raw, IList<Vector2> target, double ridge = 0.005, bool affine = false)
        {
            int n = raw.Count;
            if (n < 3) return null;
            bool quad = n >= 6 && !affine;
            int k = quad ? 6 : 3;
            var ata = new double[k, k];
            var atx = new double[k]; var aty = new double[k];
            for (int s = 0; s < n; s++)
            {
                var f = Features(raw[s], quad);
                for (int i = 0; i < k; i++)
                {
                    atx[i] += f[i] * target[s].x; aty[i] += f[i] * target[s].y;
                    for (int j = 0; j < k; j++) ata[i, j] += f[i] * f[j];
                }
            }
            if (quad) for (int i = 3; i < 6; i++) ata[i, i] += ridge * n;   // the curve only where the data asks for it
            var cx = SolveLinear((double[,])ata.Clone(), atx);
            var cy = SolveLinear((double[,])ata.Clone(), aty);
            if (cx == null || cy == null) return quad ? Solve(raw, target, ridge, affine: true) : null;   // degenerate: a plane will do
            return new GazeFit { cx = cx, cy = cy };
        }

        /// Gaussian elimination with partial pivoting; null if singular.
        static double[] SolveLinear(double[,] a, double[] b)
        {
            int n = b.Length; b = (double[])b.Clone();
            for (int c = 0; c < n; c++)
            {
                int p = c;
                for (int r = c + 1; r < n; r++) if (System.Math.Abs(a[r, c]) > System.Math.Abs(a[p, c])) p = r;
                if (System.Math.Abs(a[p, c]) < 1e-12) return null;
                if (p != c) { for (int j = 0; j < n; j++) { var t = a[c, j]; a[c, j] = a[p, j]; a[p, j] = t; } var tb = b[c]; b[c] = b[p]; b[p] = tb; }
                for (int r = c + 1; r < n; r++)
                {
                    double f = a[r, c] / a[c, c];
                    for (int j = c; j < n; j++) a[r, j] -= f * a[c, j];
                    b[r] -= f * b[c];
                }
            }
            var x = new double[n];
            for (int r = n - 1; r >= 0; r--)
            {
                double s = b[r];
                for (int j = r + 1; j < n; j++) s -= a[r, j] * x[j];
                x[r] = s / a[r, r];
            }
            return x;
        }

        /// The fit, robust: if a point is far off the rest (> 3x the median residual and > `floor` px),
        /// it's dropped and the fit redone (at most two drops, never under 6 points). `kept` says which
        /// points survived. Then the honest error: each kept point predicted by a fit made WITHOUT it
        /// (leave-one-out), in px.
        public static GazeFit Robust(IList<Vector2> raw, IList<Vector2> target, float floor, out bool[] kept, out float[] looError)
        {
            int n = raw.Count;
            kept = new bool[n]; for (int i = 0; i < n; i++) kept[i] = true;
            GazeFit fit = null;
            for (int round = 0; round < 3; round++)
            {
                var (r, t, idx) = Kept(raw, target, kept);
                fit = Solve(r, t);
                if (fit == null) break;
                if (idx.Count <= 6 || round == 2) break;
                var res = new float[idx.Count];
                for (int i = 0; i < idx.Count; i++) res[i] = Vector2.Distance(fit.Map(r[i]), t[i]);
                var sorted = (float[])res.Clone(); System.Array.Sort(sorted);
                float median = sorted[sorted.Length / 2];
                int worst = 0; for (int i = 1; i < res.Length; i++) if (res[i] > res[worst]) worst = i;
                if (res[worst] > 3f * median && res[worst] > floor) kept[idx[worst]] = false; else break;
            }
            looError = new float[n];
            for (int i = 0; i < n; i++) looError[i] = -1f;
            if (fit == null) return null;
            for (int i = 0; i < n; i++)
            {
                if (!kept[i]) continue;
                kept[i] = false;
                var (r, t, _) = Kept(raw, target, kept);
                kept[i] = true;
                var f = Solve(r, t);
                looError[i] = f == null ? -1f : Vector2.Distance(f.Map(raw[i]), target[i]);
            }
            return fit;
        }

        static (List<Vector2>, List<Vector2>, List<int>) Kept(IList<Vector2> raw, IList<Vector2> target, bool[] kept)
        {
            var r = new List<Vector2>(); var t = new List<Vector2>(); var idx = new List<int>();
            for (int i = 0; i < raw.Count; i++) if (kept[i]) { r.Add(raw[i]); t.Add(target[i]); idx.Add(i); }
            return (r, t, idx);
        }

        /// A plain stand-in before any calibration: the display is the game's screen (true for a
        /// full-screen build; the editor's Game view is corrected by the calibration).
        public static Vector2 Default(Vector2 uv) => new Vector2(uv.x * Screen.width, (1f - uv.y) * Screen.height);
    }
}
