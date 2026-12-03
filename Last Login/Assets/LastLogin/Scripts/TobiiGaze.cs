using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace LastLogin
{
    /// The Tobii eye tracker (ET5) as the game's gaze: PlayerController.GazePoint reads it (after a
    /// scripted GazeOverride, before the mouse), so the title, the walk, the aim and dwell, the
    /// item viewer, the puzzles and the pause menu all run on the player's eyes.
    ///
    /// It talks to Tobii's own Stream Engine, the `tobii_stream_engine.dll` that Tobii Experience
    /// installs (C:\Program Files\Tobii\Tobii EyeX) -- nothing of Tobii's is copied into the
    /// project; a copy next to the game's exe or in its Plugins folder is used first if there is
    /// one. A worker thread connects (and reconnects when the tracker is unplugged or the service
    /// restarts), takes the gaze point stream (~33 Hz on the ET5) and smooths it with a 1-euro
    /// filter: steady when the eye rests (the dwell), quick when it jumps (a saccade).
    ///
    /// Tobii's gaze is a fraction of the display the tracker is set up on (Tobii Experience >
    /// display setup), top left 0,0. It is mapped onto the game's picture through the window's
    /// place on that monitor (a window, borderless or exclusive fullscreen, the editor's Game view --
    /// see Frames), so play on the screen the tracker sits on. The gaze check (GazeCheck, V) fits a
    /// small correction on top (Correction), kept for the player.
    ///
    /// Lost (no valid gaze for `lostAfter` -- eyes shut, looking away, nobody there): GazePoint
    /// goes off the screen, which the game already reads as a lost gaze -- no turning, no dwell.
    /// A blink is shorter and holds the last point.
    ///
    /// Starts itself (no scene object to build); off with `-noTobii` or `-tourCapture` on the
    /// command line, in the tests (`Disabled`), and on anything but Windows. F10 (the developer's) switches
    /// between the tracker and the mouse (the mouse stands in whenever no tracker is connected).
    [DefaultExecutionOrder(-900)]
    public class TobiiGaze : MonoBehaviour
    {
        public enum State { Starting, NoRuntime, Searching, Connected }

        /// Ignore the tracker (the tests' scripted gazes, TourCapture, -noTobii).
        public static bool Disabled;
        /// F10 (the developer's; it was Shift + G): the tracker or the mouse.
        public static bool UseTracker = true;
        public static TobiiGaze Instance { get; private set; }
        public static State Status => (State)status;
        /// What the worker last said (the device, or why there's none).
        public static string Detail => detail;
        /// The runtime is there and has looked, and no eye tracker is plugged in (or no runtime at all):
        /// the title needn't wait for one (user, 2026-11-15: no tracker -> straight to the logos).
        public static bool NoDevice => Status == State.NoRuntime || (Status == State.Searching && detail == "no tracker connected");
        /// The tracker is the game's gaze now.
        public static bool Active => Instance != null && !Disabled && UseTracker && Status == State.Connected;
        /// Active, but no valid gaze for lostAfter seconds.
        public static bool Lost { get; private set; } = true;
        /// The filtered gaze on the game's picture (pixels, origin bottom left, like the mouse).
        public static Vector2 Point { get; private set; }
        /// The filtered gaze, corrected (fraction of the tracker's display, origin top left).
        public static Vector2 Normalized { get; private set; }
        /// The filtered gaze as Tobii gives it, before the gaze check's correction.
        public static Vector2 RawNormalized { get; private set; }
        /// Gaze samples a second (valid or not), for the developer's help box.
        public static float SampleRate { get; private set; }
        /// The gaze check (GazeCheck, V) is running: the game gets no gaze meanwhile.
        public static bool Checking;
        /// The gaze check's correction, per axis on Tobii's display fractions: x' = x * ax + bx,
        /// y' = y * ay + by, as (ax, bx, ay, by). Kept for the player (PlayerPrefs).
        public static Vector4 Correction { get; private set; } = NoCorrection;
        /// No gaze for the game now: lost, the gaze check (V) running, or the eye calibration's
        /// lights being followed (GazeCalibration.Busy) -- GazePoint is off the screen.
        public static bool Hidden => Lost || Checking || GazeCalibration.Busy;

        /// Tests: a stand-in for the tracker for the eye calibration (TrackerFeed) -- the
        /// display-normalised gaze (y down) it returns each call, null: eyes lost.
        public static Func<Vector2?> Simulated;

        /// The latest sample as Tobii gives it (unfiltered, uncorrected; display fraction, y down) and
        /// its age in seconds; false if it was invalid. The eye calibration fits from these.
        public static bool TryGetRaw(out Vector2 normalized, out float age)
        {
            lock (gate)
            {
                normalized = rawUv;
                age = rawAt >= 0 ? (float)(clock.Elapsed.TotalSeconds - rawAt) : float.MaxValue;
                return rawValid && rawAt >= 0;
            }
        }

        /// Valid samples since the tracker started (the eye calibration waits for fresh ones).
        public static long RawSamples { get { lock (gate) return rawCount; } }
        public static readonly Vector4 NoCorrection = new Vector4(1f, 0f, 1f, 0f);
        const string CorrectionKey = "LastLogin.TobiiCorrection";

        public static void SetCorrection(Vector4 c)
        {
            Correction = c;
            var inv = System.Globalization.CultureInfo.InvariantCulture;   // a comma decimal would split wrong
            PlayerPrefs.SetString(CorrectionKey, string.Join(",", c.x.ToString("R", inv), c.y.ToString("R", inv), c.z.ToString("R", inv), c.w.ToString("R", inv)));
            PlayerPrefs.Save();
        }

        public static void ClearCorrection()
        {
            Correction = NoCorrection;
            PlayerPrefs.DeleteKey(CorrectionKey);
            PlayerPrefs.Save();
        }

        static void LoadCorrection()
        {
            Correction = NoCorrection;
            var s = PlayerPrefs.GetString(CorrectionKey, "");
            var p = s.Split(',');
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            if (p.Length == 4 && float.TryParse(p[0], System.Globalization.NumberStyles.Float, inv, out var ax) && float.TryParse(p[1], System.Globalization.NumberStyles.Float, inv, out var bx)
                && float.TryParse(p[2], System.Globalization.NumberStyles.Float, inv, out var ay) && float.TryParse(p[3], System.Globalization.NumberStyles.Float, inv, out var by))
                Correction = new Vector4(ax, bx, ay, by);
        }

        public static Vector2 Correct(Vector2 n) => new Vector2(n.x * Correction.x + Correction.y, n.y * Correction.z + Correction.w);

        [Header("Smoothing (1-euro filter, in display heights)")]
        [Tooltip("Cutoff (Hz) with the eye at rest: lower = steadier, laggier")]
        public float minCutoff = 1.2f;
        [Tooltip("How much a fast eye opens the filter up: higher = less lag in a saccade")]
        public float beta = 4f;
        [Tooltip("Cutoff (Hz) for the speed estimate")]
        public float speedCutoff = 1f;
        [Header("Loss")]
        [Tooltip("No valid gaze this long (s) = lost (a blink is ~0.1-0.3 s)")]
        public float lostAfter = 0.4f;

        [Header("Now (read only)")]
        public string state;
        public float samplesPerSecond;
        public Vector2 gaze;

        // ------------------------------------------------------------------ start / stop

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            UseTracker = true;
            Disabled = false;
            Checking = false;
            Simulated = null;
            // the editor enters play mode without a domain reload: a scripted gaze left over from
            // the last session (a test stopped half way) would hide the tracker
            PlayerController.GazeOverride = null;
            if (Application.platform != RuntimePlatform.WindowsPlayer && Application.platform != RuntimePlatform.WindowsEditor) return;
            foreach (var a in Environment.GetCommandLineArgs())
                if (a == "-noTobii" || a == "-tourCapture") Disabled = true;
            if (Disabled || Instance != null) return;
            var go = new GameObject("Tobii gaze");
            DontDestroyOnLoad(go);
            go.AddComponent<TobiiGaze>();
            go.AddComponent<GazeCheck>();
        }

        Thread worker;
        static volatile bool stopping;
        static volatile int status;
        static volatile string detail = "";
        State logged = State.Starting;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            stopping = false; status = (int)State.Starting; detail = "";
            lock (gate) { lastValidAt = lastSampleAt = -1; have = false; samples = 0; rawAt = -1; rawValid = false; rawCount = 0; }
            clock.Restart();
            LoadCorrection();
            worker = new Thread(Work) { IsBackground = true, Name = "Tobii gaze" };
            worker.Start();
        }

        void OnDestroy()
        {
            if (Instance != this) return;
            Instance = null;
            stopping = true;
            if (worker != null && !worker.Join(3000)) Debug.LogWarning("[Tobii] the gaze thread did not stop");
            worker = null;
            Lost = true;
        }

        // ------------------------------------------------------------------ every frame

        float rateT; int rateN;

        void Update()
        {
            fMin = minCutoff; fBeta = beta; fD = speedCutoff;
            double now = clock.Elapsed.TotalSeconds, validAt; Vector2 n; int count;
            lock (gate) { n = new Vector2(filtered.x / Aspect, filtered.y); validAt = lastValidAt; count = samples; samples = 0; }

            rateN += count; rateT += Time.unscaledDeltaTime;
            if (rateT >= 1f) { SampleRate = rateN / rateT; rateN = 0; rateT = 0f; }

            Lost = validAt < 0 || now - validAt > lostAfter;
            RawNormalized = n;
            Normalized = Correct(n);
            // the eye calibration's fit, when this visitor has one, maps Tobii's gaze straight to the
            // picture (it absorbs the window's place too); else the window mapping and the V correction
            var fit = GazeCalibration.Fit;
            if (!Lost) Point = fit != null && fit.Valid ? fit.Map(n) : Map(Normalized);

            var s = Status;
            if (s != logged)
            {
                logged = s;
                if (s == State.Connected) Debug.Log($"[Tobii] eye tracker connected: {detail}");
                else if (s == State.NoRuntime) Debug.Log($"[Tobii] no eye tracking: {detail} -- the mouse stands in");
                else if (s == State.Searching) Debug.Log($"[Tobii] looking for the eye tracker: {detail}");
            }
            state = s + (Active ? (Lost ? " - gaze lost" : " - tracking") : "") + (Disabled ? " (disabled)" : !UseTracker ? " (mouse chosen)" : "") + "  " + detail;
            samplesPerSecond = SampleRate;
            gaze = Point;
        }

        /// One line for the developer's help box.
        public static string Describe()
        {
            if (Disabled) return "Eye tracker: off (scripted gaze)";
            if (Instance == null) return "Eye tracker: not on this platform";
            string src = UseTracker ? "" : " - mouse chosen";
            switch (Status)
            {
                case State.Connected: return $"Eye tracker: {(Lost ? "gaze lost" : "tracking")}, {SampleRate:0} Hz{src}";
                case State.Searching: return $"Eye tracker: searching ({Detail}){src}";
                case State.NoRuntime: return "Eye tracker: none (install Tobii Experience)";
                default: return "Eye tracker: starting";
            }
        }

        // ------------------------------------------------------------------ Tobii's display -> the game's picture

        /// The gaze (fraction of the tracker's monitor, top left 0,0) on the game's picture.
        static Vector2 Map(Vector2 n)
        {
            if (!Frames(out var mon, out var client) || client.width < 1f || client.height < 1f)
                return new Vector2(n.x * Screen.width, (1f - n.y) * Screen.height);
            return DeskToGame(new Vector2(mon.x + n.x * mon.width, mon.y + n.y * mon.height), client);
        }

        /// The picture in its window: scaled to fit, centred (a fullscreen window at another
        /// resolution, or a letterboxed aspect); 1:1 in a plain window. Desktop pixels (y down) ->
        /// game pixels (y up), and back.
        static Vector2 DeskToGame(Vector2 desk, Rect client)
        {
            float w = Screen.width, h = Screen.height;
            float s = Mathf.Min(client.width / w, client.height / h);
            var off = new Vector2((client.width - w * s) / 2f, (client.height - h * s) / 2f);
            var local = (desk - client.position - off) / s;
            return new Vector2(local.x, h - local.y);
        }

        /// Where a game pixel (origin bottom left) is on the desktop (pixels, y down), by the same
        /// mapping the gaze takes; false if the window isn't known yet. For the diagnostics.
        public static bool GameToDesktop(Vector2 game, out Vector2 desk)
        {
            desk = default;
            if (!Frames(out _, out var client) || client.width < 1f || client.height < 1f) return false;
            float w = Screen.width, h = Screen.height;
            float s = Mathf.Min(client.width / w, client.height / h);
            var off = new Vector2((client.width - w * s) / 2f, (client.height - h * s) / 2f);
            desk = client.position + off + new Vector2(game.x, h - game.y) * s;
            return true;
        }

        /// A game pixel as a fraction of the tracker's display (Tobii's space, top left 0,0), and
        /// the display's size in pixels: where the gaze check's dots are, for Tobii.
        public static Vector2 GameToNormalized(Vector2 game, out Vector2 monitorSize)
        {
            if (GameToDesktop(game, out var desk) && Frames(out var mon, out _) && mon.width > 1f && mon.height > 1f)
            {
                monitorSize = mon.size;
                return new Vector2((desk.x - mon.x) / mon.width, (desk.y - mon.y) / mon.height);
            }
            monitorSize = new Vector2(Screen.width, Screen.height);
            return new Vector2(game.x / Screen.width, 1f - game.y / Screen.height);
        }

        /// The game's picture and the monitor it is on, on the desktop (device pixels, y down):
        /// the Game view's picture in the editor, the window's client area in a player. False if
        /// not known yet. (DisplayProfile's CRT size preview sizes the picture by it.)
        public static bool PictureOnDesktop(out Rect picture, out Rect monitor) => Frames(out monitor, out picture);

        /// The game's picture and the monitor on the desktop (pixels, y down), for the diagnostics.
        public static string DescribeFrames() =>
            (Frames(out var mon, out var client) ? $"view {client} on monitor {mon}, picture {Screen.width}x{Screen.height}" : "window not known yet")
#if UNITY_EDITOR
            + "; " + editorDetail
#endif
            ;

#if UNITY_EDITOR
        // The Game view's picture on the desktop, by the numbers Unity renders it with (internal):
        // GameView.OnGUI hands the native view `viewPadding = targetInParent.position` -- the
        // picture's corner inside its host view (m_Parent: the dock area or the maximized view,
        // under the toolbar, past the letterbox) -- and gameMouseScale, game pixels per point
        // (zoom, low resolution). So the corner is the host view's screenPosition + targetInParent,
        // in points. Failures, don't undo (TobiiDiagnostics measures it on the real screen):
        // GUIUtility.GUIToScreenPoint from the game's OnGUI gives the Game view's own coordinates
        // -- the picture was put at the monitor's top left, 132 px too high on the maximized Game
        // view, and every gaze landed that far below where the player looked; EditorWindow.position
        // - gameMouseOffset was 24 px high (the host's top border); host + targetInParent 4 px low
        // (its bottom border, counted too).
        static Type gameViewType;
        static System.Reflection.PropertyInfo mouseOffset, mouseScale, inParent, hostScreen;
        static System.Reflection.FieldInfo host;
        static System.Reflection.MethodInfo mainView;
        static int framesAt = -1; static bool framesOk; static Rect framesMon, framesClient;
        static string editorDetail = "";

        const System.Reflection.BindingFlags Any = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static |
                                                  System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;

        static UnityEditor.EditorWindow GameView()
        {
            var asm = typeof(UnityEditor.EditorWindow).Assembly;
            if (gameViewType == null)
            {
                gameViewType = asm.GetType("UnityEditor.GameView");
                if (gameViewType == null) return null;
                mouseOffset = gameViewType.GetProperty("gameMouseOffset", Any);
                mouseScale = gameViewType.GetProperty("gameMouseScale", Any);
                inParent = gameViewType.GetProperty("targetInParent", Any);
                host = typeof(UnityEditor.EditorWindow).GetField("m_Parent", Any);
                hostScreen = asm.GetType("UnityEditor.GUIView")?.GetProperty("screenPosition", Any);
                mainView = asm.GetType("UnityEditor.PlayModeView")?.GetMethod("GetMainPlayModeView", Any);
            }
            var w = mainView?.Invoke(null, null) as UnityEditor.EditorWindow;   // the view the game renders to
            if (w == null || !gameViewType.IsInstanceOfType(w))
            {
                var all = Resources.FindObjectsOfTypeAll(gameViewType);
                w = all.Length > 0 ? all[0] as UnityEditor.EditorWindow : null;
            }
            return w;
        }

        static bool Frames(out Rect monitor, out Rect client)
        {
            if (framesAt == Time.frameCount) { monitor = framesMon; client = framesClient; return framesOk; }
            framesAt = Time.frameCount;
            monitor = client = default;
            framesOk = false;
            try
            {
                var gv = GameView();
                if (gv == null) return false;
                float ppp = UnityEditor.EditorGUIUtility.pixelsPerPoint;
                var win = gv.position;   // screen points
                Vector2 corner; float perPoint;
                var parent = host?.GetValue(gv);
                if (parent != null && hostScreen != null && inParent != null && mouseScale != null)
                {
                    // targetInParent counts the host's top AND bottom border above the picture (Unity's
                    // viewInParent); on the screen only the top one is there: take the bottom off
                    var border = parent.GetType().GetProperty("borderSize", Any)?.GetValue(parent) as RectOffset;
                    corner = ((Rect)hostScreen.GetValue(parent)).position + ((Rect)inParent.GetValue(gv)).position - new Vector2(0f, border != null ? border.bottom : 0);
                    perPoint = Mathf.Max((float)mouseScale.GetValue(gv), 1e-4f);
                    editorDetail = $"host {hostScreen.GetValue(parent)} ({parent.GetType().Name}, border {border}), window {win}, targetInParent {inParent.GetValue(gv)}, game pixels per point {perPoint}";
                }
                else if (mouseOffset != null && mouseScale != null)
                {
                    corner = win.position - (Vector2)mouseOffset.GetValue(gv);   // a little high (the border), better than nothing
                    perPoint = Mathf.Max((float)mouseScale.GetValue(gv), 1e-4f);
                }
                else
                {
                    // fallback: the picture fills the view's width and sits at its bottom (free aspect)
                    perPoint = ppp;
                    corner = new Vector2(win.x + (win.width - Screen.width / perPoint) / 2f, win.yMax - Screen.height / perPoint);
                }
                client = new Rect(corner * ppp, new Vector2(Screen.width, Screen.height) / perPoint * ppp);
                var hm = Win32.MonitorFromPoint(new Win32.POINT { x = (int)client.center.x, y = (int)client.center.y }, 2);
                framesOk = Win32.Monitor(hm, out monitor);
            }
            catch (Exception) { framesOk = false; }
            framesMon = monitor; framesClient = client;
            return framesOk;
        }
#else
        static IntPtr window;

        static bool Frames(out Rect monitor, out Rect client)
        {
            monitor = client = default;
            if (window == IntPtr.Zero || !Win32.IsWindow(window)) window = Win32.OwnWindow();
            if (window == IntPtr.Zero) return false;
            if (!Win32.GetClientRect(window, out var r)) return false;
            var o = new Win32.POINT();
            if (!Win32.ClientToScreen(window, ref o)) return false;
            client = new Rect(o.x, o.y, r.right - r.left, r.bottom - r.top);
            return Win32.Monitor(Win32.MonitorFromWindow(window, 2), out monitor);
        }
#endif

        // ------------------------------------------------------------------ the worker thread

        static readonly object gate = new object();
        static readonly Stopwatch clock = Stopwatch.StartNew();
        static double lastValidAt = -1, lastSampleAt = -1;
        static int samples;
        static Vector2 filtered;   // in display heights (x * Aspect)
        static Vector2 rawUv; static double rawAt = -1; static bool rawValid; static long rawCount;   // as Tobii gives it (TryGetRaw)
        // the filter's state and settings (the settings copied from the inspector each frame)
        static volatile float fMin = 1.2f, fBeta = 4f, fD = 1f;
        static bool have;
        static double prevT;
        static Vector2 prevRaw, speed;
        const float Aspect = 16f / 9f;   // x in display heights, so a move costs the same either way

        static readonly List<string> urls = new List<string>();

        static void Work()
        {
            IntPtr api = IntPtr.Zero, dev = IntPtr.Zero;
            try
            {
                if (!Native.Load(out string why)) { Say(State.NoRuntime, why); return; }
                int e = Native.ApiCreate(out api, IntPtr.Zero, IntPtr.Zero);
                if (e != 0) { api = IntPtr.Zero; Say(State.NoRuntime, $"Stream Engine would not start ({Err(e)})"); return; }
                int fails = 0;
                while (!stopping)
                {
                    if (dev == IntPtr.Zero)
                    {
                        lock (urls) urls.Clear();
                        Native.Enumerate(api, Native.UrlCallback, IntPtr.Zero);
                        string url; lock (urls) url = urls.Count > 0 ? urls[0] : null;
                        if (url == null) { Say(State.Searching, "no tracker connected"); Nap(2000); continue; }
                        e = Native.CreateDevice(api, url, out dev);
                        if (e != 0) { dev = IntPtr.Zero; Say(State.Searching, $"could not connect ({Err(e)})"); Nap(2000); continue; }
                        e = Native.Subscribe(dev, Native.GazeCallback, IntPtr.Zero);
                        if (e != 0) { Native.DestroyDevice(dev); dev = IntPtr.Zero; Say(State.Searching, $"no gaze stream ({Err(e)})"); Nap(2000); continue; }
                        Say(State.Connected, $"{url}, Stream Engine {Native.Version}");
                        fails = 0;
                    }
                    e = Native.Process(dev);
                    if (e == 0) { Thread.Sleep(2); continue; }
                    if (e == 5 || e == 18)   // TOBII_ERROR_CONNECTION_FAILED(_DRIVER): unplugged, the service restarting
                    {
                        Say(State.Searching, "connection lost, reconnecting");
                        e = Native.Reconnect(dev);
                        if (e == 0)
                        {
                            int s = Native.Subscribe(dev, Native.GazeCallback, IntPtr.Zero);   // 11: still subscribed
                            Say(State.Connected, "reconnected" + (s != 0 && s != 11 ? $" (gaze stream: {Err(s)})" : ""));
                            fails = 0;
                        }
                        else if (++fails >= 5)
                        {
                            // start over: the tracker may come back under another URL
                            Native.Unsubscribe(dev); Native.DestroyDevice(dev); dev = IntPtr.Zero;
                            Nap(1000);
                        }
                        else Nap(1000);
                        continue;
                    }
                    Thread.Sleep(10);
                }
            }
            catch (Exception ex) { Say(State.NoRuntime, ex.GetType().Name + ": " + ex.Message); }
            finally
            {
                try
                {
                    if (dev != IntPtr.Zero) { Native.Unsubscribe(dev); Native.DestroyDevice(dev); }
                    if (api != IntPtr.Zero) Native.ApiDestroy(api);
                }
                catch (Exception) { }
            }
        }

        static void Say(State s, string what) { detail = what; status = (int)s; }

        static void Nap(int ms) { for (int t = 0; t < ms && !stopping; t += 50) Thread.Sleep(50); }

        static string Err(int e)
        {
            switch (e)
            {
                case 2: return "insufficient license";
                case 3: return "not supported";
                case 4: return "not available";
                case 5: return "connection failed";
                case 6: return "timed out";
                case 14: return "another Stream Engine in this process";
                case 18: return "driver connection failed";
                case 19: return "unauthorized";
                case 20: return "firmware upgrade in progress";
                default: return "error " + e;
            }
        }

        /// A gaze sample (the worker thread, inside tobii_device_process_callbacks).
        static void OnGaze(ref Native.GazePoint g)
        {
            double now = clock.Elapsed.TotalSeconds;
            lock (gate)
            {
                lastSampleAt = now; samples++;
                rawValid = g.validity == 1;
                if (rawValid) { rawUv = new Vector2(g.x, g.y); rawAt = now; rawCount++; }
                if (g.validity != 1) return;
                var raw = new Vector2(g.x * Aspect, g.y);
                double t = g.timestamp * 1e-6;
                float dt = (float)(t - prevT);
                // the first sample, or after a gap (a blink, looking away): straight there
                if (!have || dt <= 0f || dt > 0.3f) { filtered = raw; speed = Vector2.zero; have = true; }
                else
                {
                    var v = (raw - prevRaw) / dt;
                    speed = Vector2.Lerp(speed, v, Alpha(fD, dt));
                    float cut = fMin + fBeta * speed.magnitude;
                    filtered = Vector2.Lerp(filtered, raw, Alpha(cut, dt));
                }
                prevRaw = raw; prevT = t;
                lastValidAt = now;
            }
        }

        static float Alpha(float cutoff, float dt) => 1f / (1f + 1f / (2f * Mathf.PI * cutoff * dt));

        // ------------------------------------------------------------------ Tobii Stream Engine (C API, loaded by hand)

        static class Native
        {
            [StructLayout(LayoutKind.Sequential)] public struct ApiVersion { public int major, minor, revision, build; }
            /// tobii_gaze_point_t: int64 timestamp_us, tobii_validity_t (int), float position_xy[2].
            [StructLayout(LayoutKind.Sequential)] public struct GazePoint { public long timestamp; public int validity; public float x, y; }

            [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int FnVersion(out ApiVersion v);
            [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int FnApiCreate(out IntPtr api, IntPtr alloc, IntPtr log);
            [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int FnApi(IntPtr api);
            [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int FnEnumerate(IntPtr api, IntPtr receiver, IntPtr user);
            [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int FnCreate4(IntPtr api, [MarshalAs(UnmanagedType.LPStr)] string url, int fieldOfUse, out IntPtr dev);
            [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int FnCreate3(IntPtr api, [MarshalAs(UnmanagedType.LPStr)] string url, out IntPtr dev);
            [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int FnDevice(IntPtr dev);
            [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int FnSubscribe(IntPtr dev, IntPtr callback, IntPtr user);
            [UnmanagedFunctionPointer(CallingConvention.Cdecl)] public delegate void UrlReceiver(IntPtr url, IntPtr user);
            [UnmanagedFunctionPointer(CallingConvention.Cdecl)] public delegate void GazeReceiver(ref GazePoint gaze, IntPtr user);

            static FnApiCreate apiCreate; static FnApi apiDestroy; static FnEnumerate enumerate;
            static FnCreate4 create4; static FnCreate3 create3;
            static FnDevice destroy, reconnect, process, unsubscribe;
            static FnSubscribe subscribe;
            public static string Version = "?";

            // kept alive for as long as the DLL may call them
            static readonly UrlReceiver urlReceiver = OnUrl;
            static readonly GazeReceiver gazeReceiver = OnGazeNative;
            public static IntPtr UrlCallback, GazeCallback;

            [AOT.MonoPInvokeCallback(typeof(UrlReceiver))]
            static void OnUrl(IntPtr url, IntPtr user) { var s = Marshal.PtrToStringAnsi(url); if (!string.IsNullOrEmpty(s)) lock (urls) urls.Add(s); }

            [AOT.MonoPInvokeCallback(typeof(GazeReceiver))]
            static void OnGazeNative(ref GazePoint gaze, IntPtr user) => OnGaze(ref gaze);

            static IntPtr lib;

            public static bool Load(out string why)
            {
                why = null;
                if (lib != IntPtr.Zero && apiCreate != null) return true;
                const string Name = "tobii_stream_engine.dll";
                var tried = new List<string>();
                string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
                foreach (var dir in new[]
                {
                    System.IO.Path.GetDirectoryName(Application.dataPath),                       // next to the exe
                    System.IO.Path.Combine(Application.dataPath, "Plugins", "x86_64"),           // a player's plugins
                    System.IO.Path.Combine(Application.dataPath, "Plugins"),
                    System.IO.Path.Combine(pf, "Tobii", "Tobii EyeX"),                           // Tobii Experience
                    @"C:\Program Files\Tobii\Tobii EyeX",
                })
                {
                    var path = System.IO.Path.Combine(dir, Name);
                    if (!System.IO.File.Exists(path)) continue;
                    tried.Add(path);
                    lib = Win32.LoadLibraryW(path);
                    if (lib != IntPtr.Zero) break;
                }
                if (lib == IntPtr.Zero)
                {
                    why = tried.Count == 0 ? "Tobii Experience not installed (no " + Name + ")" : "could not load " + string.Join(", ", tried);
                    return false;
                }
                apiCreate = Fn<FnApiCreate>("tobii_api_create");
                apiDestroy = Fn<FnApi>("tobii_api_destroy");
                enumerate = Fn<FnEnumerate>("tobii_enumerate_local_device_urls");
                destroy = Fn<FnDevice>("tobii_device_destroy");
                reconnect = Fn<FnDevice>("tobii_device_reconnect");
                process = Fn<FnDevice>("tobii_device_process_callbacks");
                subscribe = Fn<FnSubscribe>("tobii_gaze_point_subscribe");
                unsubscribe = Fn<FnDevice>("tobii_gaze_point_unsubscribe");
                var version = Fn<FnVersion>("tobii_get_api_version");
                int major = 4;
                if (version != null && version(out var v) == 0) { major = v.major; Version = $"{v.major}.{v.minor}.{v.revision}"; }
                // Stream Engine 4 added the field of use (1: interactive) to tobii_device_create
                if (major >= 4) create4 = Fn<FnCreate4>("tobii_device_create"); else create3 = Fn<FnCreate3>("tobii_device_create");
                if (apiCreate == null || apiDestroy == null || enumerate == null || destroy == null || process == null || subscribe == null || (create4 == null && create3 == null))
                { why = "an unexpected " + Name + " (version " + Version + ")"; apiCreate = null; return false; }
                UrlCallback = Marshal.GetFunctionPointerForDelegate(urlReceiver);
                GazeCallback = Marshal.GetFunctionPointerForDelegate(gazeReceiver);
                return true;
            }

            static T Fn<T>(string name) where T : Delegate
            {
                var p = Win32.GetProcAddress(lib, name);
                return p == IntPtr.Zero ? null : Marshal.GetDelegateForFunctionPointer<T>(p);
            }

            public static int ApiCreate(out IntPtr api, IntPtr alloc, IntPtr log) => apiCreate(out api, alloc, log);
            public static int ApiDestroy(IntPtr api) => apiDestroy(api);
            public static int Enumerate(IntPtr api, IntPtr cb, IntPtr user) => enumerate(api, cb, user);
            public static int CreateDevice(IntPtr api, string url, out IntPtr dev) => create4 != null ? create4(api, url, 1, out dev) : create3(api, url, out dev);
            public static int DestroyDevice(IntPtr dev) => destroy(dev);
            public static int Reconnect(IntPtr dev) => reconnect != null ? reconnect(dev) : 5;
            public static int Process(IntPtr dev) => process(dev);
            public static int Subscribe(IntPtr dev, IntPtr cb, IntPtr user) => subscribe(dev, cb, user);
            public static int Unsubscribe(IntPtr dev) => unsubscribe != null ? unsubscribe(dev) : 0;
        }

        // ------------------------------------------------------------------ Windows

        static class Win32
        {
            [StructLayout(LayoutKind.Sequential)] public struct POINT { public int x, y; }
            [StructLayout(LayoutKind.Sequential)] public struct RECT { public int left, top, right, bottom; }
            [StructLayout(LayoutKind.Sequential)] struct MONITORINFO { public int cbSize; public RECT rcMonitor, rcWork; public uint dwFlags; }

            [DllImport("kernel32", CharSet = CharSet.Unicode, SetLastError = true)] public static extern IntPtr LoadLibraryW(string path);
            [DllImport("kernel32", CharSet = CharSet.Ansi, ExactSpelling = true)] public static extern IntPtr GetProcAddress(IntPtr module, string name);
            [DllImport("user32")] public static extern IntPtr MonitorFromPoint(POINT pt, uint flags);
            [DllImport("user32")] public static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);
            [DllImport("user32")] static extern bool GetMonitorInfoW(IntPtr monitor, ref MONITORINFO info);
            [DllImport("user32")] public static extern bool IsWindow(IntPtr hwnd);
            [DllImport("user32")] public static extern bool GetClientRect(IntPtr hwnd, out RECT r);
            [DllImport("user32")] public static extern bool ClientToScreen(IntPtr hwnd, ref POINT p);
            [DllImport("user32")] static extern bool IsWindowVisible(IntPtr hwnd);
            [DllImport("user32")] static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);
            [DllImport("user32", CharSet = CharSet.Unicode)] static extern int GetClassNameW(IntPtr hwnd, System.Text.StringBuilder name, int max);
            [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate bool EnumProc(IntPtr hwnd, IntPtr l);
            [DllImport("user32")] static extern bool EnumWindows(EnumProc proc, IntPtr l);

            public static bool Monitor(IntPtr hm, out Rect r)
            {
                r = default;
                if (hm == IntPtr.Zero) return false;
                var mi = new MONITORINFO { cbSize = Marshal.SizeOf<MONITORINFO>() };
                if (!GetMonitorInfoW(hm, ref mi)) return false;
                r = Rect.MinMaxRect(mi.rcMonitor.left, mi.rcMonitor.top, mi.rcMonitor.right, mi.rcMonitor.bottom);
                return true;
            }

            static uint pid;
            static IntPtr found;
            static readonly EnumProc enumProc = OnWindow;

            [AOT.MonoPInvokeCallback(typeof(EnumProc))]
            static bool OnWindow(IntPtr hwnd, IntPtr l)
            {
                GetWindowThreadProcessId(hwnd, out uint p);
                if (p != pid || !IsWindowVisible(hwnd)) return true;
                var sb = new System.Text.StringBuilder(64);
                GetClassNameW(hwnd, sb, sb.Capacity);
                if (sb.ToString() != "UnityWndClass") return true;
                found = hwnd; return false;
            }

            /// The game's own window (the player's UnityWndClass window in this process).
            public static IntPtr OwnWindow()
            {
                pid = (uint)Process.GetCurrentProcess().Id;
                found = IntPtr.Zero;
                EnumWindows(enumProc, IntPtr.Zero);
                return found;
            }
        }
    }
}
