using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LastLogin
{
    /// The eye calibration the player never notices (user, 2026-11-14: "the user should not know what
    /// is happening and they should enjoy it", in the game's art style; hybrid; many visitors).
    ///
    /// Before the title's words appear, the street at dusk comes out of the dark as the player
    /// settles in front of the tracker; then nine lights come on across it, one at a time -- street
    /// lamps and windows flickering on, each catching the eye for a moment. Where the eye actually
    /// lands on each (Tobii's gaze, already through the player's Tobii profile) against where the
    /// light is gives the correction (GazeFit): it takes up the rest of the error and the game
    /// window's place on the display. Its honest accuracy (each light predicted without itself)
    /// decides what happens next:
    ///   good  -> the lights stay softly on, the title rises over the street, the game goes on;
    ///   poor  -> the lights go out, "let your eyes adjust to the dark", Tobii's own guest calibration
    ///            runs (TobiiConfig, its own screen, 20-40 s; a visitor never overwrites the owner's
    ///            profile), and the lights come on again to check and correct once more.
    /// Without a tracker (or Tobii's software) none of this happens: the title is as it was and the
    /// mouse stands in for the gaze. Developers (editor, development builds): F7 overlay, F6 run it
    /// again (on the title), F5 run Tobii's calibration first, F9 measure the accuracy now (F8 is
    /// DisplayProfile's here).
    ///
    /// In this project (from the prototype's pack, user 2026-11-14): the tracker is the game's own
    /// TobiiGaze, read through TrackerFeed (one connection to the ET5); the fit is applied by
    /// TobiiGaze itself (`Point`, in place of its window mapping and the V check's correction), not
    /// through PlayerController.GazeOverride, which stays the scripted gaze. It runs before the logos
    /// (StartScreen waits for it) and ends under the title's black (`TitleVeil` 1): the title is
    /// the logos on black, as before.
    public class GazeCalibration : MonoBehaviour
    {
        public static GazeCalibration Instance { get; private set; }
        /// The title waits while the lights are being followed (StartScreen).
        public static bool Busy => Instance && Instance.busy;
        /// The street behind the title (GuidedTour shows it instead of black).
        public static bool ShowStreet => Instance && Instance.street;
        /// The title's black over the street, 0..1.
        public static float Veil => Instance ? Instance.veil : 1f;
        /// A calibration ran this session (the title then sits over the dim street).
        public static bool Ran { get; private set; }
        /// The session's correction (kept across scene reloads; reset by the next title's calibration).
        public static GazeFit Fit;
        public static Result Last;

        // accuracy, as a share of the screen's height (1 % at 1080p on a 24" screen at 65 cm ~ 0.27 deg)
        public const float GoodMedian = 0.035f, GoodP90 = 0.07f;

        static bool forceTobii, hooked;
        /// Tests: never open Tobii's program.
        public static bool AllowTobii = true;
        /// Tests: stands in for Tobii's program (its screen, then back to the game).
        public static Func<IEnumerator> TobiiStandIn;
        static bool CanTobii => AllowTobii && (TobiiStandIn != null || TobiiConfig.Installed);
        /// The light the eye should be on now (screen px), while capturing (tests' simulated player).
        public static Vector2? CurrentTarget { get; private set; }
        bool busy, street;
        float veil = 1f;
        readonly List<Lamp> lamps = new List<Lamp>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()   // (play mode here runs without a domain reload)
        {
            Fit = null; Last = null; Ran = false; forceTobii = false; AllowTobii = true; TobiiStandIn = null; CurrentTarget = null;
            if (hooked) { UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnLoaded; hooked = false; }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (!hooked) { UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnLoaded; hooked = true; }
            Begin();
        }

        // a scene loaded later with the title up (a test, a restart) gets it too
        static void OnLoaded(UnityEngine.SceneManagement.Scene s, UnityEngine.SceneManagement.LoadSceneMode m)
        {
            if (m == UnityEngine.SceneManagement.LoadSceneMode.Single) Begin();
        }

        static void Begin()
        {
            if (!TrackerFeed.Possible) return;   // no tracker (or tests, -noTobii): the mouse, as before
            GazeOverlay.Ensure();
            if (StartScreen.Holding && !Instance) new GameObject("Gaze calibration").AddComponent<GazeCalibration>();
        }

        /// The calibration will run or is running: the title holds its logos back meanwhile.
        void Awake() { Instance = this; busy = true; }

        /// How long the title waits for the tracker to connect (TobiiGaze's worker connects in its
        /// own time); not connected by then: no calibration, the title as before.
        public const float ConnectWait = 4f;
        /// The title's black when the calibration is done (the prototype's title sat over the dim
        /// street at 0.45; here the logos play on black -- user, 2026-11-14).
        public const float TitleVeil = 1f;
        void OnDestroy() { OtherLights(true); if (Instance == this) Instance = null; }

        readonly List<Light> switchedOff = new List<Light>();

        /// The street's own lights (lamps, porches, the windows' spills, the cab) off while the
        /// calibration's lights are followed -- nothing else bright to pull the eye -- and back on for
        /// the title. The dusk (directional) stays, under the black.
        void OtherLights(bool on)
        {
            if (on)
            {
                foreach (var l in switchedOff) if (l) l.enabled = true;
                switchedOff.Clear();
                return;
            }
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (!l.enabled || l.type == LightType.Directional || switchedOff.Contains(l)) continue;
                bool ours = false;
                for (var t = l.transform; t && !ours; t = t.parent) ours = t.name.Contains("(calibration)");
                if (ours) continue;
                l.enabled = false;
                switchedOff.Add(l);
            }
        }

        IEnumerator Start()
        {
            busy = true;
            yield return null;   // the title is built, the camera on the street
            // (no tracker plugged in: on at once, no 4 s of black -- user, 2026-11-15)
            for (float t = 0; t < ConnectWait && !TrackerFeed.Available && TrackerFeed.Possible && !(TobiiGaze.Simulated == null && TobiiGaze.NoDevice); t += Time.unscaledDeltaTime) yield return null;
            if (!TrackerFeed.Available)
            {
                Debug.Log($"[GazeCalibration] no tracker connected ({TrackerFeed.Status}): the title without the lights");
                busy = false;
                yield break;
            }
            yield return Run(forceTobii);
            forceTobii = false;
        }

        void Update()
        {
            if (!Dev()) return;
            var kb = Keyboard.current;
            if (kb == null || busy || !StartScreen.Holding) return;
            if (kb.f6Key.wasPressedThisFrame) StartCoroutine(Run(false));
            if (kb.f5Key.wasPressedThisFrame) StartCoroutine(Run(true));
        }

        public static bool Dev() => Application.isEditor || Debug.isDebugBuild || Array.IndexOf(Environment.GetCommandLineArgs(), "-dev") >= 0;

        // ------------------------------------------------------------------ the sequence

        IEnumerator Run(bool tobiiFirst)
        {
            busy = true;
            ClearLamps();
            var cam = Camera.main;
            if (!cam) { busy = false; yield break; }
            // 1. out of the dark as they settle in front of the tracker
            bool seen = false;
            yield return Settle(15f, s => seen = s);
            int attempts = 0;
            Result best = null;
            // no gaze at all in 15 s (or asked for): Tobii's own calibration first (the user's fallback), once
            if ((tobiiFirst || !seen) && CanTobii)
            {
                yield return TobiiCalibration();
                attempts = 1;
                yield return Settle(10f, s => seen = s);
            }
            if (!seen)
            {
                // still nobody looking: on to the title without a correction (Tobii's own calibration stands)
                Debug.Log("[GazeCalibration] no gaze: the title without the lights");
                for (float t = 0; t < 0.8f; t += Time.unscaledDeltaTime) { veil = Mathf.Lerp(veil, TitleVeil, t / 0.8f); yield return null; }
                veil = TitleVeil;
                Ran = true; busy = false; Whisper("", 0f);
                yield break;
            }
            while (true)
            {
                // 2. the lights, one by one -- the street back first, dimmed, so the lights stand out
                street = true;
                for (float t = 0; t < 0.9f; t += Time.unscaledDeltaTime) { veil = Mathf.Lerp(veil, LightsVeil, t / 0.9f); yield return null; }
                veil = LightsVeil;
                ClearLamps();
                lamps.AddRange(Lamp.Build(cam, GlowMaterial(), Order));
                OtherLights(false);
                var layer = Bulbs();
                foreach (var l in lamps) l.AddBulb(layer);
                bulbs.alpha = 1f;
                var res = new Result { attempt = attempts, usedTobii = attempts > 0 || tobiiFirst, screenW = Screen.width, screenH = Screen.height };
                yield return Lights(cam, res);
                // 3. the correction and how good it is
                Solve(res);
                Save(res);
                if (best == null || (res.ok && !best.ok) || (res.fit != null && res.looMedian < best.looMedian)) best = res;
                if (res.good || attempts > 0 || !CanTobii) break;
                if (res.captured < 3) { attempts++; yield return TobiiCalibration(); continue; }   // the lights were missed: Tobii's, then once more
                // 4. not good enough: Tobii's own calibration, then the lights again
                attempts++;
                yield return TobiiCalibration();
            }
            Fit = best != null && best.fit != null ? best.fit : null;
            Last = best;
            Ran = true;
            // the lights settle low and the street goes back under the title's black
            foreach (var l in lamps) l.Target(0.35f, 1.2f);
            StartCoroutine(FadeBulbs(1.2f));
            OtherLights(true);
            for (float t = 0; t < 0.8f; t += Time.unscaledDeltaTime) { veil = Mathf.Lerp(veil, TitleVeil, t / 0.8f); yield return null; }
            veil = TitleVeil;
            Whisper("", 0f);
            busy = false;
        }

        /// The street comes out of the dark as the player's gaze settles on the screen (with eye
        /// position, where the tracker supports it, also their distance); after a while with no gaze,
        /// a quiet line in the title's hand. Never waits forever: `lookedAt` false after `limit` s.
        IEnumerator Settle(float limit, Action<bool> lookedAt)
        {
            street = true;
            float t = 0f, settled = 0f;
            while (true)
            {
                float dt = Time.unscaledDeltaTime;
                t += dt;
                bool gaze = TrackerFeed.Present;
                Vector3 p = default;
                int eyes = TrackerFeed.EyePositionSupported ? TrackerFeed.EyePosition(out p) : 0;
                bool tooNear = eyes > 0 && p.z <= 0.2f, tooFar = eyes > 0 && p.z >= 0.8f;
                bool placed = gaze && !tooNear && !tooFar;
                settled = placed ? settled + dt : Mathf.Max(0f, settled - dt * 0.5f);
                float want = placed ? Mathf.Lerp(1f, LightsVeil, Mathf.Clamp01(settled / 1.2f)) : 0.85f;
                veil = Mathf.MoveTowards(veil, want, dt * 0.7f);
                if (!gaze && t > 4f) Whisper("sit back, an arm's length from the screen, and look at it", 0.6f);
                else if (tooNear || tooFar) Whisper(tooNear ? "a little further back" : "a little closer", 0.6f);
                else Whisper("", 0f);
                if (settled >= 1.2f && veil <= LightsVeil + 0.04f) { Whisper("", 0f); lookedAt(true); yield break; }
                if (t > limit) { Whisper("", 0f); lookedAt(settled > 0.3f); yield break; }
                yield return null;
            }
        }

        /// Nine lights across the view, centre first, then round the edge of the frame.
        public static readonly Vector2[] Order =
        {
            new Vector2(0.50f, 0.50f), new Vector2(0.12f, 0.86f), new Vector2(0.50f, 0.86f), new Vector2(0.88f, 0.86f),
            new Vector2(0.88f, 0.50f), new Vector2(0.88f, 0.14f), new Vector2(0.50f, 0.14f), new Vector2(0.12f, 0.14f),
            new Vector2(0.12f, 0.50f),
        };

        /// The line before the lights (user, 2026-11-14: a line first, so the visitor knows looking
        /// dims them). DRAFT words. It stays up till the first light has dimmed.
        public static string LookLine = "Look at each light until it dims";

        /// How far a light dims once the eye has rested on it, and over how long (user, 2026-11-14:
        /// 50 % more than it was -- 0.45 over 0.4 s -- so the dimming is clearly the look's doing).
        public static float DimTo = 0.22f, DimSeconds = 0.6f;

        IEnumerator Lights(Camera cam, Result res)
        {
            Vector2? previous = null;
            Whisper(LookLine, 0.85f);
            for (float t = 0; t < 2.5f; t += Time.unscaledDeltaTime) yield return null;
            for (int i = 0; i < lamps.Count; i++)
            {
                var lamp = lamps[i];
                yield return lamp.FlickerOn();
                var p = new Point { target = (Vector2)cam.WorldToScreenPoint(lamp.position) };
                Vector2? got = null;
                CurrentTarget = p.target;
                yield return Capture(previous, r => got = r, () => lamp.Pulse());
                CurrentTarget = null;
                if (got.HasValue) { p.raw = got.Value; p.captured = true; previous = got; }
                res.points.Add(p);
                lamp.Target(DimTo, DimSeconds);
                for (float t = 0; t < 0.25f; t += Time.unscaledDeltaTime) yield return null;
                if (i == 0) StartCoroutine(ClearLineAfter(DimSeconds));
            }
        }

        IEnumerator ClearLineAfter(float seconds)
        {
            for (float t = 0; t < seconds; t += Time.unscaledDeltaTime) yield return null;
            Whisper("", 0f);
        }

        /// Waits for the eye to settle on the light just lit: a steady 0.35 s (it moved since the last
        /// light), then 0.45 s more of samples near it; their median is the capture. 3 s without one:
        /// the light pulses; 5 s: skipped.
        IEnumerator Capture(Vector2? previous, Action<Vector2?> done, Action pulse)
        {
            var win = new List<(float t, Vector2 g)>();
            long last = TrackerFeed.Samples;
            float t0 = Time.unscaledTime;
            bool pulsed = false;
            Vector2? anchor = null; float anchorAt = 0f;
            var hold = new List<Vector2>();
            while (true)
            {
                float t = Time.unscaledTime - t0;
                if (t > 3f && !pulsed) { pulsed = true; pulse(); }
                if (t > 5f) { done(null); yield break; }
                long n = TrackerFeed.Samples;
                if (n != last && TrackerFeed.TryGetGaze(out var g, out float age) && age < 0.1f && t > 0.25f)
                {
                    last = n;
                    if (anchor == null)
                    {
                        win.Add((t, g));
                        win.RemoveAll(s => t - s.t > 0.35f);
                        if (win.Count >= 5 && t - win[0].t > 0.25f && Dispersion(win) < 0.04f)
                        {
                            var m = Mean(win);
                            if (previous == null || Vector2.Distance(m, previous.Value) > 0.06f) { anchor = m; anchorAt = t; hold.AddRange(win.ConvertAll(s => s.g)); }
                        }
                    }
                    else
                    {
                        if (Vector2.Distance(g, anchor.Value) < 0.05f) hold.Add(g);
                        else if (Vector2.Distance(g, anchor.Value) > 0.09f) { anchor = null; hold.Clear(); win.Clear(); }   // looked away: again
                        if (anchor != null && t - anchorAt >= 0.45f) { done(Median(hold)); yield break; }
                    }
                }
                yield return null;
            }
        }

        static float Dispersion(List<(float t, Vector2 g)> w)
        {
            float x0 = 1e9f, x1 = -1e9f, y0 = 1e9f, y1 = -1e9f;
            foreach (var s in w) { x0 = Mathf.Min(x0, s.g.x); x1 = Mathf.Max(x1, s.g.x); y0 = Mathf.Min(y0, s.g.y); y1 = Mathf.Max(y1, s.g.y); }
            return (x1 - x0) + (y1 - y0);
        }

        static Vector2 Mean(List<(float t, Vector2 g)> w) { var s = Vector2.zero; foreach (var p in w) s += p.g; return s / w.Count; }

        static Vector2 Median(List<Vector2> l)
        {
            var xs = l.ConvertAll(v => v.x); var ys = l.ConvertAll(v => v.y);
            xs.Sort(); ys.Sort();
            return new Vector2(xs[xs.Count / 2], ys[ys.Count / 2]);
        }

        void Solve(Result res)
        {
            var raw = new List<Vector2>(); var tgt = new List<Vector2>(); var idx = new List<int>();
            for (int i = 0; i < res.points.Count; i++) if (res.points[i].captured) { raw.Add(res.points[i].raw); tgt.Add(res.points[i].target); idx.Add(i); }
            res.captured = raw.Count;
            float h = Mathf.Max(1, Screen.height);
            res.fit = GazeFit.Robust(raw, tgt, 0.02f * h, out var kept, out var loo);
            if (res.fit == null) { res.ok = false; res.good = false; res.looMedian = res.looP90 = 1f; return; }
            var errs = new List<float>();
            for (int j = 0; j < idx.Count; j++)
            {
                var p = res.points[idx[j]];
                p.kept = kept[j];
                p.mapped = res.fit.Map(p.raw);
                p.residual = Vector2.Distance(p.mapped, p.target) / h;
                p.loo = loo[j] >= 0 ? loo[j] / h : -1f;
                if (p.kept && p.loo >= 0) errs.Add(p.loo);
            }
            errs.Sort();
            res.looMedian = errs.Count > 0 ? errs[errs.Count / 2] : 1f;
            res.looP90 = errs.Count > 0 ? errs[Mathf.Min(errs.Count - 1, Mathf.CeilToInt(errs.Count * 0.9f) - 1)] : 1f;
            res.ok = res.captured >= 6;
            res.good = res.ok && res.looMedian <= GoodMedian && res.looP90 <= GoodP90;
            res.quadratic = res.fit.Quadratic;
            Debug.Log($"[GazeCalibration] attempt {res.attempt}: {res.captured}/9 lights, accuracy median {res.looMedian * 100f:0.0}% p90 {res.looP90 * 100f:0.0}% of the screen height -> {(res.good ? "good" : "poor")}");
        }

        IEnumerator TobiiCalibration()
        {
            // the lights go out; a line in the dark; Tobii's own screen; then back
            foreach (var l in lamps) l.Target(0f, 0.6f);
            StartCoroutine(FadeBulbs(0.6f));
            for (float t = 0; t < 0.8f; t += Time.unscaledDeltaTime) { veil = Mathf.Lerp(veil, 1f, t / 0.8f); yield return null; }
            veil = 1f;
            Whisper("let your eyes adjust to the dark", 0.75f);
            for (float t = 0; t < 2.2f; t += Time.unscaledDeltaTime) yield return null;
            bool ran = false;
            if (TobiiStandIn != null) { yield return TobiiStandIn(); ran = true; }
            else yield return TobiiConfig.Run("-G", 240f, ok => ran = ok);
            Debug.Log("[GazeCalibration] Tobii guest calibration " + (ran ? "done" : "did not run"));
            Whisper("", 0f);
            for (float t = 0; t < 0.5f; t += Time.unscaledDeltaTime) yield return null;
        }

        static void Whisper(string text, float alpha) { if (StartScreen.Instance) StartScreen.Instance.Whisper(text, alpha); }

        /// (2026-11-14, user: "increase the intensity more, turn off the background lights": 0.62 -> 0.85,
        /// the street's own lamps, porches, windows' spills and the cab's lights off meanwhile.)
        /// How dark the street is while the lights are followed (the title's black over it): dim
        /// enough that each light is the brightest thing on the screen (user: "fade the background more").
        public const float LightsVeil = 0.85f;

        CanvasGroup bulbs;

        /// The bright bulbs: drawn over the dimmed street (the title's canvas is at 50), one per light,
        /// following it on screen -- the eye goes to them at once.
        RectTransform Bulbs()
        {
            if (bulbs) return (RectTransform)bulbs.transform;
            var go = new GameObject("Calibration bulbs", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 60;
            bulbs = go.AddComponent<CanvasGroup>();
            bulbs.blocksRaycasts = false; bulbs.interactable = false;
            return (RectTransform)go.transform;
        }

        IEnumerator FadeBulbs(float seconds)
        {
            if (!bulbs) yield break;
            float from = bulbs.alpha;
            for (float t = 0; t < seconds && bulbs; t += Time.unscaledDeltaTime) { bulbs.alpha = Mathf.Lerp(from, 0f, t / seconds); yield return null; }
            if (bulbs) bulbs.alpha = 0f;
        }

        void ClearLamps()
        {
            foreach (var l in lamps) l.Destroy();
            lamps.Clear();
            if (bulbs) foreach (Transform c in bulbs.transform) Destroy(c.gameObject);
        }

        static Material GlowMaterial()
        {
            foreach (var a in FindObjectsByType<Accent>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (a.halo && a.halo.sharedMaterial) return a.halo.sharedMaterial;
            var sh = Shader.Find("Painterly/Glow");
            return sh ? new Material(sh) : null;
        }

        // ------------------------------------------------------------------ the lights

        /// A light coming on in the street: a painted glow (the game's own Painterly/Glow, the clues'
        /// accent, filled) with a bright core, and a little real light on what it sits on.
        public class Lamp
        {
            public Vector3 position;
            Renderer halo, core;
            Light light;
            GameObject post;
            UnityEngine.UI.RawImage bulbGlow, bulbCore;
            static Texture2D soft;

            /// A soft round light texture (bright middle, falling off to nothing).
            static Texture2D Soft()
            {
                if (soft) return soft;
                const int N = 128;
                soft = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
                var px = new Color32[N * N];
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                    {
                        float r = new Vector2(x - N / 2 + 0.5f, y - N / 2 + 0.5f).magnitude / (N / 2f);
                        float a = Mathf.Clamp01(1f - r); a = a * a * (3f - 2f * a);
                        px[y * N + x] = new Color32(255, 255, 255, (byte)(255 * Mathf.Pow(a, 1.3f)));
                    }
                soft.SetPixels32(px); soft.Apply();
                return soft;
            }

            public void AddBulb(RectTransform layer)
            {
                var warm = new Color(1f, 0.78f, 0.5f);
                bulbGlow = Bulb(layer, "Bulb glow", warm, 230f);
                bulbCore = Bulb(layer, "Bulb", Color.Lerp(warm, Color.white, 0.85f), 56f);
            }

            static UnityEngine.UI.RawImage Bulb(RectTransform layer, string name, Color c, float size1080)
            {
                var go = new GameObject(name, typeof(RectTransform));
                go.transform.SetParent(layer, false);
                var img = go.AddComponent<UnityEngine.UI.RawImage>();
                img.texture = Soft(); img.color = new Color(c.r, c.g, c.b, 0f); img.raycastTarget = false;
                var rt = img.rectTransform;
                rt.anchorMin = rt.anchorMax = Vector2.zero; rt.pivot = new Vector2(0.5f, 0.5f);
                float k = Screen.height / 1080f;
                rt.sizeDelta = new Vector2(size1080 * k, size1080 * k);
                return img;
            }
            MaterialPropertyBlock mpb;
            float level, target, speed = 4f, pulseUntil;
            float haloI, coreI, lightI;
            MonoBehaviour host;
            static readonly int IntensityId = Shader.PropertyToID("_Intensity"), ColorId = Shader.PropertyToID("_Color"), InnerId = Shader.PropertyToID("_Inner");

            /// One light per screen point (viewport 0..1), made to belong to the street, so the eye
            /// takes it for the town coming on at dusk -- no light floats in the sky or sits on a car:
            ///   high  -> a street lamp (a copy of the street's own post, arm over the road) whose head
            ///            sits on that line of sight, its sodium spot pooling on the road below;
            ///   level -> a porch or wall light on the first house the line meets (past any car);
            ///   low   -> a glint of light in the wet road (a reflection, long and soft).
            /// The exact screen point doesn't matter: each light's own place on screen is what's measured.
            public static List<Lamp> Build(Camera cam, Material glow, IList<Vector2> viewport, MonoBehaviour host = null)
            {
                var list = new List<Lamp>();
                var root = GameObject.Find("Street lights (calibration)") ?? new GameObject("Street lights (calibration)");
                float tanHalf = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
                var post = FindPost(out var postFoot);
                for (int i = 0; i < viewport.Count; i++)
                {
                    var v = viewport[i];
                    var ray = cam.ViewportPointToRay(new Vector3(v.x, v.y, 0f));
                    var l = new Lamp { host = host };
                    var sodium = new Color(1f, 0.7f, 0.36f);
                    var porch = new Color(1f, 0.84f, 0.6f);
                    Vector3 pos; Color warm; float haloSize = 0.075f, stretch = 1f;
                    if (v.y > 0.7f && post && StreetLampNear(cam, v, post, postFoot, root.transform, l, out pos))
                    {
                        warm = sodium; l.haloI = 0.6f; l.coreI = 2.6f; l.lightI = 9f;
                    }
                    else if (v.y < 0.3f && Physics.Raycast(ray, out var g, 30f, ~0, QueryTriggerInteraction.Ignore) && !IsCar(g.collider))
                    {
                        // a glint in the wet road: the lamps above, reflected
                        pos = g.point + Vector3.up * 0.03f;
                        warm = sodium; l.haloI = 0.38f; l.coreI = 1.2f; l.lightI = 0f;
                        haloSize = 0.06f; stretch = 2.6f;
                    }
                    else
                    {
                        // a porch light on the first house the eye's line meets (never on a car)
                        bool hit = FirstHit(ray, out var h);
                        pos = hit ? h.point + (cam.transform.position - h.point).normalized * 0.12f : ray.GetPoint(45f);
                        warm = porch; l.haloI = 0.55f; l.coreI = 2.4f; l.lightI = hit ? 2.2f : 0f;
                        if (hit)
                        {
                            var lg = new GameObject("Porch light");
                            lg.transform.SetParent(root.transform, false);
                            lg.transform.position = pos + (cam.transform.position - pos).normalized * 0.4f;
                            l.light = lg.AddComponent<Light>();
                            l.light.type = LightType.Point; l.light.color = warm; l.light.shadows = LightShadows.None;
                            l.light.range = Mathf.Clamp(Vector3.Distance(cam.transform.position, pos) * 0.12f, 1.2f, 4f); l.light.intensity = 0f;
                            DeskLayer.Lights(l.light);
                        }
                    }
                    l.position = pos;
                    float screenH = 2f * Vector3.Distance(cam.transform.position, pos) * tanHalf;   // the view's height at that distance
                    l.halo = Quad(root.transform, "Glow", pos, screenH * haloSize, glow, warm, 0f, stretch);
                    l.core = Quad(root.transform, "Core", pos, screenH * 0.018f, glow, Color.Lerp(warm, Color.white, 0.55f), 0f, stretch);
                    l.Apply(0f, cam);
                    list.Add(l);
                }
                return list;
            }

            /// The street's own lamp post (Editor/Env.StreetLamp: pole, arm over the road, its head
            /// 6.08 m up and 1.6 m out along -z), and where its foot is.
            static GameObject FindPost(out Vector3 foot)
            {
                foot = Vector3.zero;
                foreach (var mf in FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (mf.name != "StreetLamp" || !mf.sharedMesh) continue;
                    var b = mf.GetComponent<Renderer>().bounds;
                    foot = new Vector3(b.center.x, b.min.y, b.max.z - 0.11f);
                    return mf.gameObject;
                }
                return null;
            }

            static readonly Vector3 HeadFromFoot = new Vector3(0f, 6.08f, -1.6f);

            /// A street lamp whose head shows near that screen point: straight on it if there's a clear
            /// spot on the ground below, else a little to either side.
            static bool StreetLampNear(Camera cam, Vector2 v, GameObject post, Vector3 postFoot, Transform root, Lamp l, out Vector3 head)
            {
                foreach (var dx in new[] { 0f, -0.06f, 0.06f, -0.12f, 0.12f })
                    foreach (var dy in new[] { 0f, -0.05f })
                    {
                        var at = new Vector2(Mathf.Clamp(v.x + dx, 0.06f, 0.94f), v.y + dy);
                        if (StreetLampOn(cam, at, post, postFoot, root, l, out head)) return true;
                    }
                head = default;
                return false;
            }

            /// A copy of the post, standing on the street's ground (not a roof, not a tree), its head on
            /// the line of sight and in view; false if no clear spot.
            static bool StreetLampOn(Camera cam, Vector2 v, GameObject post, Vector3 postFoot, Transform root, Lamp l, out Vector3 head)
            {
                head = default;
                var ray = cam.ViewportPointToRay(new Vector3(v.x, v.y, 0f));
                if (ray.direction.y <= 0.05f) return false;
                foreach (float lift in new[] { 0f, -0.6f, 0.6f, -1.2f })
                {
                    float d = (HeadFromFoot.y + lift - ray.origin.y) / ray.direction.y;
                    var h = ray.GetPoint(d);
                    var foot = h - HeadFromFoot;
                    if (!Physics.Raycast(foot + Vector3.up * 3f, Vector3.down, out var gh, 6f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    if (gh.point.y > ray.origin.y - 0.6f || gh.normal.y < 0.8f) continue;   // a roof, a tree's crown, a wall: not the street
                    foot.y = gh.point.y;
                    if (Physics.CheckCapsule(foot + Vector3.up * 0.6f, foot + Vector3.up * 5.4f, 0.25f, ~0, QueryTriggerInteraction.Ignore)) continue;   // a tree, a house in the way
                    var headAt = foot + HeadFromFoot;
                    var seen = cam.WorldToViewportPoint(headAt);
                    if (seen.z <= 0f || Mathf.Abs(seen.x - v.x) > 0.05f || Mathf.Abs(seen.y - v.y) > 0.06f || seen.y > 0.95f) continue;   // the head in view, near its spot
                    if (Physics.Linecast(ray.origin, headAt - (headAt - ray.origin).normalized * 0.3f, ~0, QueryTriggerInteraction.Ignore)) continue;   // the head hidden
                    var copy = UnityEngine.Object.Instantiate(post, root);
                    copy.name = "Street lamp (calibration)";
                    foreach (var c in copy.GetComponentsInChildren<Collider>()) UnityEngine.Object.DestroyImmediate(c);
                    copy.transform.SetPositionAndRotation(post.transform.position + (foot - postFoot), post.transform.rotation);
                    head = headAt + Vector3.down * 0.1f;
                    var lg = new GameObject("Sodium");
                    lg.transform.SetParent(root, false);
                    lg.transform.SetPositionAndRotation(head, Quaternion.Euler(90f, 0f, 0f));
                    var s = lg.AddComponent<Light>();
                    s.type = LightType.Spot; s.spotAngle = 120f; s.innerSpotAngle = 60f; s.range = 18f; s.intensity = 0f;
                    s.color = new Color(1f, 0.62f, 0.3f); s.shadows = LightShadows.None;
                    DeskLayer.Lights(s);
                    l.light = s; l.post = copy;
                    return true;
                }
                return false;
            }

            static bool IsCar(Collider c)
            {
                if (!c) return false;
                if (c.GetComponentInParent<TaxiCab>()) return true;
                for (var t = c.transform; t; t = t.parent)
                {
                    var n = t.name.ToLowerInvariant();
                    if (n.Contains("cab") || n.Contains("car") || n.Contains("peugeot") || n.Contains("taxi")) return true;
                }
                return false;
            }

            /// The first surface on the ray that isn't a car.
            static bool FirstHit(Ray ray, out RaycastHit hit)
            {
                var hits = Physics.RaycastAll(ray, 80f, ~0, QueryTriggerInteraction.Ignore);
                System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
                foreach (var h in hits) if (h.distance > 1.5f && !IsCar(h.collider)) { hit = h; return true; }
                hit = default;
                return false;
            }

            static Renderer Quad(Transform parent, string name, Vector3 pos, float size, Material glow, Color c, float inner, float stretch = 1f)
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                UnityEngine.Object.DestroyImmediate(q.GetComponent<Collider>());   // now: the next lamp's ray mustn't hit it
                q.name = name; q.transform.SetParent(parent, false); q.transform.position = pos;
                q.transform.localScale = new Vector3(size, size * stretch, 1f);
                var r = q.GetComponent<MeshRenderer>();
                r.sharedMaterial = glow;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
                r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
                var b = new MaterialPropertyBlock();
                b.SetColor(ColorId, c); b.SetFloat(InnerId, inner); b.SetFloat(IntensityId, 0f);
                r.SetPropertyBlock(b);
                r.enabled = false;
                return r;
            }

            /// It catches: a stutter, as old lamps do, with a quiet buzz; then it's steady.
            public IEnumerator FlickerOn()
            {
                Sfx.Cue("elec_crackle", 0.22f, 1.1f, 0.08f);
                foreach (var (t, k) in new[] { (0.06f, 0.6f), (0.05f, 0f), (0.09f, 0.9f), (0.06f, 0.2f), (0.12f, 1f) })
                {
                    level = target = k;
                    for (float s = 0; s < t; s += Time.unscaledDeltaTime) yield return null;
                }
                level = target = 1f;
            }

            /// Brighter for a moment (the eye hasn't found it yet).
            public void Pulse() { pulseUntil = Time.unscaledTime + 0.7f; Sfx.Cue("elec_crackle", 0.18f, 1.2f, 0.08f); }

            public void Target(float to, float seconds) { target = to; speed = seconds > 0f ? Mathf.Abs(to - level) / seconds + 0.01f : 100f; }

            public void Tick(Camera cam)
            {
                level = Mathf.MoveTowards(level, target, Time.unscaledDeltaTime * speed);
                float boost = Time.unscaledTime < pulseUntil ? 1f + 0.6f * Mathf.Sin((pulseUntil - Time.unscaledTime) / 0.7f * Mathf.PI) : 1f;
                float breathe = 0.94f + 0.06f * Mathf.Sin(Time.unscaledTime * 2.1f + position.x);
                Apply(level * boost * breathe, cam);
            }

            public void Apply(float k, Camera cam)
            {
                mpb ??= new MaterialPropertyBlock();
                foreach (var (r, i) in new[] { (halo, haloI), (core, coreI) })
                {
                    if (!r) continue;
                    r.enabled = k > 0.003f;
                    if (cam) r.transform.rotation = Quaternion.LookRotation(r.transform.position - cam.transform.position, cam.transform.up);
                    r.GetPropertyBlock(mpb);
                    mpb.SetFloat(IntensityId, i * k);
                    r.SetPropertyBlock(mpb);
                }
                if (light) { light.enabled = k > 0.003f; light.intensity = lightI * k; }
                if (bulbGlow && cam)
                {
                    var sp = cam.WorldToScreenPoint(position);
                    foreach (var (img, a) in new[] { (bulbGlow, 1f), (bulbCore, 1f) })
                    {
                        img.rectTransform.anchoredPosition = new Vector2(sp.x, sp.y);
                        var c = img.color; c.a = Mathf.Clamp01(a * k) * (sp.z > 0f ? 1f : 0f); img.color = c;
                    }
                }
            }

            public void Destroy()
            {
                foreach (var c in new Component[] { halo, core, light, bulbGlow, bulbCore })
                    if (c) { if (Application.isPlaying) UnityEngine.Object.Destroy(c.gameObject); else UnityEngine.Object.DestroyImmediate(c.gameObject); }
                if (post) { if (Application.isPlaying) UnityEngine.Object.Destroy(post); else UnityEngine.Object.DestroyImmediate(post); }
            }
        }

        void LateUpdate()
        {
            var cam = Camera.main;
            // the chapter begins (the title fades to black): the street's lights were the title's
            if (!busy && !StartScreen.Holding && lamps.Count > 0) { ClearLamps(); street = false; }
            foreach (var l in lamps) l.Tick(cam);
        }

        // ------------------------------------------------------------------ the record

        [Serializable]
        public class Point
        {
            public Vector2 target, raw, mapped;
            public bool captured, kept;
            public float residual = -1f, loo = -1f;   // share of the screen height
        }

        [Serializable]
        public class Result
        {
            public string when = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            public int attempt, captured, screenW, screenH;
            public bool usedTobii, ok, good, quadratic;
            public float looMedian = 1f, looP90 = 1f;   // share of the screen height
            public List<Point> points = new List<Point>();
            [NonSerialized] public GazeFit fit;
            public double[] coeffX, coeffY;
        }

        /// Editor only (user, 2026-11-14: no gaze results kept from the public -- Tobii's consumer terms).
        static void Save(Result r)
        {
            if (!Application.isEditor) return;
            try
            {
                if (r.fit != null) { r.coeffX = r.fit.cx; r.coeffY = r.fit.cy; }
                string dir = Application.isEditor ? Path.Combine(Application.dataPath, "..", "Snapshots", "calibration") : Path.Combine(Application.persistentDataPath, "calibration");
                Directory.CreateDirectory(dir);
                File.WriteAllText(Path.Combine(dir, $"calibration_{DateTime.Now:yyyyMMdd_HHmmss}_{r.attempt}.json"), JsonUtility.ToJson(r, true));
            }
            catch (Exception e) { Debug.LogWarning("[GazeCalibration] log not written: " + e.Message); }
        }
    }

    /// The developer's view of the eye calibration (editor, development builds, -dev): F7 the overlay
    /// (the tracker's plain display mapping red, the game's gaze pointer green, the lights' targets
    /// and where the fit put each), F9 an accuracy check (nine dots). In the prototype this was
    /// GazeFeed, which also fed the corrected gaze into PlayerController.GazeOverride; here the
    /// game's own TobiiGaze applies the fit (`TobiiGaze.Point`) and GazeOverride stays the scripted
    /// gaze. Lives across scene reloads; only with a tracker.
    public class GazeOverlay : MonoBehaviour
    {
        public static GazeOverlay Instance { get; private set; }
        /// The tracker's gaze by the plain display mapping (no fit, no window), screen px.
        public static Vector2 RawPixels { get; private set; }
        /// The game's gaze pointer as it reads it (the fit applied), screen px.
        public static Vector2 Corrected => PlayerController.GazePoint;

        bool overlay;
        string validation = "";

        public static void Ensure()
        {
            if (Instance) return;
            var go = new GameObject("Gaze overlay");
            DontDestroyOnLoad(go);
            go.AddComponent<GazeOverlay>();
        }

        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        void Update()
        {
            if (!TrackerFeed.Available) return;
            var kb = Keyboard.current;
            if (GazeCalibration.Dev() && kb != null)
            {
                if (kb.f7Key.wasPressedThisFrame) overlay = !overlay;
                if (kb.f9Key.wasPressedThisFrame) StartCoroutine(Validate());
            }
            if (TrackerFeed.TryGetGaze(out var uv, out float age) && age < 0.25f) RawPixels = GazeFit.Default(uv);
        }

        /// F9: nine dots in turn; how far the corrected gaze lands from each (median, worst).
        IEnumerator Validate()
        {
            var errs = new List<float>();
            validation = "validating...";
            foreach (var v in new[] { new Vector2(0.5f, 0.5f), new Vector2(0.2f, 0.8f), new Vector2(0.8f, 0.8f), new Vector2(0.8f, 0.2f), new Vector2(0.2f, 0.2f), new Vector2(0.5f, 0.82f), new Vector2(0.82f, 0.5f), new Vector2(0.5f, 0.18f), new Vector2(0.18f, 0.5f) })
            {
                dot = new Vector2(v.x * Screen.width, v.y * Screen.height);
                var got = new List<float>();
                for (float t = 0; t < 1.6f; t += Time.unscaledDeltaTime)
                {
                    if (t > 0.7f) got.Add(Vector2.Distance(Corrected, dot.Value) / Screen.height);
                    yield return null;
                }
                got.Sort();
                if (got.Count > 0) errs.Add(got[got.Count / 2]);
            }
            dot = null;
            errs.Sort();
            validation = errs.Count > 0 ? $"check: median {errs[errs.Count / 2] * 100f:0.0}%  worst {errs[errs.Count - 1] * 100f:0.0}% of screen height" : "check failed";
            Debug.Log("[GazeOverlay] " + validation);
        }

        Vector2? dot;

        void OnGUI()
        {
            if (dot.HasValue) Disc(dot.Value, 9f, new Color(1f, 0.85f, 0.5f, 1f));
            if (!overlay) return;
            GUI.depth = -100;
            Disc(RawPixels, 6f, new Color(1f, 0.3f, 0.25f, 0.8f));
            Disc(Corrected, 7f, new Color(0.35f, 1f, 0.45f, 0.9f));
            var last = GazeCalibration.Last;
            if (last != null)
                foreach (var p in last.points)
                {
                    Disc(p.target, 5f, new Color(1f, 0.85f, 0.4f, 0.9f));
                    if (p.captured) Disc(p.mapped, 3f, p.kept ? Color.cyan : Color.magenta);
                }
            TrackerFeed.TryGetGaze(out var g, out float gAge);
            string s = $"Tobii {TrackerFeed.Status}\ngaze {(gAge < 0.3f ? "seen" : "none")} ({g.x:0.00}, {g.y:0.00})  samples {TrackerFeed.Samples}  eye position {(TrackerFeed.EyePositionSupported ? "on" : "not supported")}\n" +
                       (last != null ? $"calibration: {last.captured}/9 lights, median {last.looMedian * 100f:0.0}%  p90 {last.looP90 * 100f:0.0}%  {(last.good ? "GOOD" : "POOR")}{(last.usedTobii ? "  (after Tobii guest calibration)" : "")}\n" : "no calibration\n") +
                       validation + "\nF7 overlay  F9 check accuracy  F6 recalibrate (title)  F5 Tobii first (title)";
            GUI.Label(new Rect(12, 12, 900, 120), s, new GUIStyle(GUI.skin.label) { fontSize = 16, normal = { textColor = Color.white } });
        }

        static Texture2D white;
        static void Disc(Vector2 screen, float r, Color c)
        {
            if (!white) { white = new Texture2D(1, 1); white.SetPixel(0, 0, Color.white); white.Apply(); }
            var old = GUI.color; GUI.color = c;
            GUI.DrawTexture(new Rect(screen.x - r, Screen.height - screen.y - r, 2 * r, 2 * r), white);
            GUI.color = old;
        }
    }
}
