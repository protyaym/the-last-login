using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LastLogin
{
    /// The gaze check (the developer's F3; it was V): five dots, one at a time (centre, then the corners), the player looks
    /// at each; where Tobii says the eyes were is compared with where the dot was, and a small
    /// per-axis correction (offset and scale, on Tobii's display fractions) is fitted and kept for
    /// the player (TobiiGaze.SetCorrection, PlayerPrefs). F4 removes it (it was Shift + V). Tobii Experience's
    /// own calibration stays the real one; this takes out what is left -- the tracker's mount and
    /// display setup, a person's own bias. The game is frozen meanwhile (DevPause's menu freeze)
    /// and gets no gaze (TobiiGaze.Checking); F3 again cancels. Added by TobiiGaze.Boot.
    [DefaultExecutionOrder(-850)]
    public class GazeCheck : MonoBehaviour
    {
        /// The dots, as fractions of the game's picture (origin bottom left).
        static readonly Vector2[] Dots =
        {
            new Vector2(0.5f, 0.5f), new Vector2(0.12f, 0.85f), new Vector2(0.88f, 0.85f),
            new Vector2(0.88f, 0.15f), new Vector2(0.12f, 0.15f),
        };
        const float Settle = 0.8f;    // the eye lands, the filter settles: not measured
        const float Collect = 0.8f;   // measured
        const float ResultSeconds = 5f;

        int index;
        float t;
        readonly List<Vector2> samples = new List<Vector2>();
        readonly List<Vector2> measured = new List<Vector2>(), target = new List<Vector2>();
        Vector2 monitorSize;
        string message;
        float messageT;
        Texture2D disc;

        public static bool Running => TobiiGaze.Checking;

        void Update()
        {
            var kb = Keyboard.current;
            if (messageT > 0f) messageT -= Time.unscaledDeltaTime;
            // the developer's F3 (start / cancel) and F4 (clear the correction); they were V, Esc and
            // Shift+V (user, 2026-12-03: one key, one action -- Esc is the pause menu's)
            bool f3 = kb != null && DevPause.Allowed && kb.f3Key.wasPressedThisFrame;
            if (!Running)
            {
                if (kb != null && DevPause.Allowed && kb.f4Key.wasPressedThisFrame) { TobiiGaze.ClearCorrection(); GazeCalibration.Fit = null; Say("Gaze correction removed."); return; }   // (and the eye calibration's fit)
                if (!f3) return;
                if (Inventory.Open || PauseMenu.IsOpen || DevPause.Paused || PlayerController.GazeOverride.HasValue) return;
                if (!TobiiGaze.Active) { Say("No eye tracker to check -- " + TobiiGaze.Describe()); return; }
                Begin();
                return;
            }
            if (f3 || !TobiiGaze.Active) { End(); Say("Gaze check cancelled."); return; }

            t += Time.unscaledDeltaTime;
            if (t > Settle && !TobiiGaze.Lost) samples.Add(TobiiGaze.RawNormalized);
            if (t < Settle + Collect) return;
            // this dot done: the median is robust to a stray sample (a blink's edge)
            if (samples.Count >= 6)
            {
                measured.Add(Median(samples));
                target.Add(TobiiGaze.GameToNormalized(DotPixel(index), out monitorSize));
            }
            samples.Clear(); t = 0f;
            if (++index < Dots.Length) return;
            Finish();
        }

        void Begin()
        {
            index = 0; t = 0f;
            samples.Clear(); measured.Clear(); target.Clear();
            messageT = 0f;
            TobiiGaze.Checking = true;
            DevPause.Menu(true);
        }

        void End()
        {
            TobiiGaze.Checking = false;
            DevPause.Menu(false);
        }

        void Finish()
        {
            End();
            if (measured.Count < 3)
            {
                Say("The tracker couldn't see your eyes well enough. Sit about 60 cm from the screen, facing it, and try again.");
                return;
            }
            var old = TobiiGaze.Correction;
            Fit(measured, target, v => v.x, out float ax, out float bx);
            Fit(measured, target, v => v.y, out float ay, out float by);
            var now = new Vector4(ax, bx, ay, by);
            float before = MeanError(old), after = MeanError(now), raw = MeanError(TobiiGaze.NoCorrection);
            if (after <= before) TobiiGaze.SetCorrection(now);
            // the operator's check wins over this visitor's eye calibration (user, 2026-11-14): its fit goes,
            // the window mapping and this correction stand (the two live in different spaces)
            if (GazeCalibration.Fit != null) { GazeCalibration.Fit = null; Debug.Log("[Tobii] gaze check: the eye calibration's fit dropped"); }
            Debug.Log($"[Tobii] gaze check: {measured.Count} dots; error uncorrected {raw:0} px, with the old correction {before:0} px, fitted {after:0} px; correction {now}");
            Say(after <= before
                ? $"Gaze check: your gaze was off by {before:0} px on average; corrected to {after:0} px."   // (F4 undoes it: the help box)
                : $"Gaze check: off by {before:0} px on average; kept the correction you had.");
        }

        /// Mean distance (display pixels) between the corrected gaze and the dots.
        float MeanError(Vector4 c)
        {
            float sum = 0f;
            for (int i = 0; i < measured.Count; i++)
            {
                var m = measured[i];
                var g = new Vector2(m.x * c.x + c.y, m.y * c.z + c.w);
                sum += Vector2.Scale(g - target[i], monitorSize).magnitude;
            }
            return sum / measured.Count;
        }

        /// target = a * measured + b, least squares; the scale only when the dots spread wide
        /// enough on that axis, and kept within reason (a tracker that's off is shifted, a little
        /// stretched at most).
        static void Fit(List<Vector2> m, List<Vector2> tg, System.Func<Vector2, float> axis, out float a, out float b)
        {
            int n = m.Count;
            float mm = 0f, tm = 0f, lo = float.MaxValue, hi = float.MinValue;
            for (int i = 0; i < n; i++) { float v = axis(m[i]); mm += v; tm += axis(tg[i]); lo = Mathf.Min(lo, v); hi = Mathf.Max(hi, v); }
            mm /= n; tm /= n;
            a = 1f;
            if (n >= 3 && hi - lo > 0.3f)
            {
                float sxy = 0f, sxx = 0f;
                for (int i = 0; i < n; i++) { float dm = axis(m[i]) - mm; sxy += dm * (axis(tg[i]) - tm); sxx += dm * dm; }
                if (sxx > 1e-6f) a = Mathf.Clamp(sxy / sxx, 0.85f, 1.18f);
            }
            b = Mathf.Clamp(tm - a * mm, -0.25f, 0.25f);
        }

        static Vector2 Median(List<Vector2> s)
        {
            var xs = new List<float>(s.Count); var ys = new List<float>(s.Count);
            foreach (var v in s) { xs.Add(v.x); ys.Add(v.y); }
            xs.Sort(); ys.Sort();
            return new Vector2(xs[xs.Count / 2], ys[ys.Count / 2]);
        }

        static Vector2 DotPixel(int i) => new Vector2(Dots[i].x * Screen.width, Dots[i].y * Screen.height);

        void Say(string s) { message = s; messageT = ResultSeconds; Debug.Log("[Tobii] " + s); }

        // ------------------------------------------------------------------ drawing

        void OnGUI()
        {
            if (!Running && messageT <= 0f) return;
            GUI.depth = -1000;
            float w = Screen.width, h = Screen.height, k = h / 1080f;
            var text = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(24 * k), alignment = TextAnchor.UpperCenter, wordWrap = true };
            if (!Running)
            {
                GuiText.Shadowed(new Rect(w * 0.15f, 30 * k, w * 0.7f, 120 * k), message, text, new Color(1f, 0.9f, 0.72f), new Color(0, 0, 0, 0.8f));
                return;
            }
            var c = GUI.color;
            GUI.color = new Color(0.03f, 0.02f, 0.03f, 0.92f);
            GUI.DrawTexture(new Rect(0, 0, w, h), Texture2D.whiteTexture);
            GUI.color = c;
            GuiText.Shadowed(new Rect(0, h * 0.28f, w, 40 * k), "Gaze check: look at each dot", text, new Color(0.85f, 0.82f, 0.74f), new Color(0, 0, 0, 0.8f));
            if (!disc) disc = Disc();
            var p = DotPixel(index); p.y = h - p.y;   // GUI space, origin top left
            // a ring closing in on the dot draws the eye to its centre, then the dot holds still
            float close = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / Settle));
            float ring = Mathf.Lerp(46f, 12f, close) * k, dot = 9f * k;
            GUI.color = new Color(1f, 0.92f, 0.75f, 0.5f * (1f - close) + 0.15f);
            GUI.DrawTexture(new Rect(p.x - ring, p.y - ring, ring * 2f, ring * 2f), disc);
            GUI.color = TobiiGaze.Lost ? new Color(1f, 0.45f, 0.35f) : Color.white;   // red: the tracker can't see the eyes
            GUI.DrawTexture(new Rect(p.x - dot, p.y - dot, dot * 2f, dot * 2f), disc);
            GUI.color = c;
        }

        static Texture2D Disc()
        {
            const int N = 64;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float d = new Vector2(x + 0.5f - N / 2f, y + 0.5f - N / 2f).magnitude / (N / 2f);
                    byte a = (byte)(255 * Mathf.Clamp01((1f - d) * 12f));
                    px[y * N + x] = new Color32(255, 255, 255, a);
                }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        void OnDestroy()
        {
            if (Running) End();
            if (disc) Destroy(disc);
        }
    }
}
