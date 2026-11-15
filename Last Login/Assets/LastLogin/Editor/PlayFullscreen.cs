using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.InteropServices;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LastLogin.Build
{
    /// Play fills the screen (user, 2026-11-14: "Whenever I hit play the game needs to go full screen
    /// on windows"). Unity 6.6's editor has no fullscreen Game view of its own, so on Play a second Game
    /// view opens as a borderless window over the whole monitor the docked Game view is on, without its
    /// toolbar, and takes focus: the view the game renders to, sizes `Screen` by and takes keys from
    /// (TobiiGaze maps the gaze onto it: it's PlayModeView's main view). The docked Game view is pointed
    /// at an empty display meanwhile, so the house isn't rendered twice. Leaving Play closes it.
    /// - **F11** in play: out of fullscreen and back (to reach the editor without stopping).
    /// - **Ctrl+P** stops play as ever.
    /// - Menu **The Last Login > Play Fullscreen**: on / off (this machine's EditorPrefs; on by default).
    /// - Off for the tests (their InitTestScene, -runTests), batch mode and `-noFullscreen`.
    [InitializeOnLoad]
    public static class PlayFullscreen
    {
        const string Pref = "LastLogin.PlayFullscreen";
        const string DisplayPref = "LastLogin.PlayFullscreen.DockedDisplay";   // to put back after a crash
        const string MenuPath = "The Last Login/Play Fullscreen";
        const string ViewTitle = "The Last Login (fullscreen)";
        const int EmptyDisplay = 7;   // "Display 8": no camera draws there

        const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        static EditorWindow view;          // the fullscreen Game view
        static EditorWindow docked;        // the Game view it stands in for
        static int dockedDisplay = -1;     // its display before
        static bool f11Down, skipThisPlay;

        public static bool Enabled
        {
            get => EditorPrefs.GetBool(Pref, true);
            set => EditorPrefs.SetBool(Pref, value);
        }

        /// True while the game is shown fullscreen.
        public static bool Active => view != null;

        static PlayFullscreen()
        {
            EditorApplication.playModeStateChanged -= Changed;
            EditorApplication.playModeStateChanged += Changed;
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
            // a window left from a recompile in play mode (statics lost), or put back by the layout: close it
            EditorApplication.delayCall += () => { if (!EditorApplication.isPlayingOrWillChangePlaymode) CloseStrays(); };
            // Quitting the editor while the game plays fullscreen saved the borderless view into the
            // layout, and the next start put it back over the whole monitor as a plain "Game" window,
            // no menus (user, 2026-11-15: "first time it is opening in full screen"; reproduced by
            // FullscreenQuitCheck). So: out of fullscreen before the layout is saved on quitting...
            EditorApplication.wantsToQuit -= BeforeQuit;
            EditorApplication.wantsToQuit += BeforeQuit;
            EditorApplication.quitting -= Leave;
            EditorApplication.quitting += Leave;
            startedAt = EditorApplication.timeSinceStartup;
        }

        static bool BeforeQuit() { Leave(); return true; }

        // ... and for an older layout that has one: the first seconds after a start look for it again
        // (the layout may load after the first delayCall)
        static double startedAt, lastStrayCheck;

        [MenuItem(MenuPath, false, 3000)]
        static void Toggle()
        {
            Enabled = !Enabled;
            if (EditorApplication.isPlaying) { if (Enabled && !Active) Enter(); else if (!Enabled && Active) Leave(); }
        }

        [MenuItem(MenuPath, true)]
        static bool ToggleCheck() { Menu.SetChecked(MenuPath, Enabled); return true; }

        static void Changed(PlayModeStateChange s)
        {
            switch (s)
            {
                case PlayModeStateChange.ExitingEditMode:
                    // before Play: the game starts at the monitor's size from its first frame
                    skipThisPlay = Excluded(out string why);
                    if (skipThisPlay) { if (why != null) Debug.Log("[Fullscreen] not this time: " + why); break; }
                    if (Enabled) Enter();
                    break;
                case PlayModeStateChange.EnteredPlayMode:
                    if (Active) Front();
                    break;
                case PlayModeStateChange.ExitingPlayMode:
                case PlayModeStateChange.EnteredEditMode:
                    Leave();
                    break;
            }
        }

        static bool Excluded(out string why)
        {
            why = null;
            if (Application.isBatchMode) return true;
            foreach (var a in Environment.GetCommandLineArgs())
            {
                if (string.Equals(a, "-runTests", StringComparison.OrdinalIgnoreCase)) { why = "-runTests"; return true; }
                if (string.Equals(a, "-noFullscreen", StringComparison.OrdinalIgnoreCase)) { why = "-noFullscreen"; return true; }
            }
            // the Test Runner plays its tests in a scene of its own
            if (SceneManager.GetActiveScene().name.StartsWith("InitTestScene", StringComparison.Ordinal)) { why = "the Test Runner"; return true; }
            return false;
        }

        /// F11 in play: fullscreen off / on. Read from Windows, not the Input System (a quick tap fell
        /// between its updates), and only while one of the editor's windows is in front.
        static void Tick()
        {
            double now = EditorApplication.timeSinceStartup;
            if (!EditorApplication.isPlayingOrWillChangePlaymode && now - startedAt < 20 && now - lastStrayCheck > 1)
            {
                lastStrayCheck = now;
                CloseStrays();
            }
            if (!EditorApplication.isPlaying || skipThisPlay) { f11Down = false; return; }
            short s = Win32.GetAsyncKeyState(0x7A);   // VK_F11: bit 15 down now, bit 0 pressed since the last call
            bool held = (s & 0x8000) != 0, pressed = held || (s & 1) != 0;
            if (pressed && !f11Down && Win32.OursInFront())
            {
                if (Active) Leave();
                else Enter();
            }
            f11Down = held;
        }

        // ------------------------------------------------------------------ in and out

        static Type GameViewType => typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");

        static void Enter()
        {
            if (Active) return;
            var gvType = GameViewType;
            if (gvType == null) { Debug.LogWarning("[Fullscreen] this editor has no UnityEditor.GameView; play in the docked Game view"); return; }
            try
            {
                CloseStrays();
                docked = MainView(gvType);
                float ppp = Mathf.Max(EditorGUIUtility.pixelsPerPoint, 0.01f);
                // the monitor the Game view is on (else the editor's), in desktop pixels
                var at = docked != null ? docked.position.center * ppp : (Vector2)MainWindowCentre();
                if (!Win32.MonitorAt(at, out var mon)) { Debug.LogWarning("[Fullscreen] no monitor found"); return; }

                var before = Win32.OwnWindows();
                view = (EditorWindow)ScriptableObject.CreateInstance(gvType);
                view.titleContent = new GUIContent(ViewTitle);
                Set(view, "showToolbar", false);
                Set(view, "vSyncEnabled", Get(docked, "vSyncEnabled") ?? false);
                view.ShowPopup();
                view.position = new Rect(mon.position / ppp, mon.size / ppp);

                // Unity may keep a popup inside the work area (off the taskbar): the window itself to the
                // whole monitor -- Windows then hides the taskbar under it
                IntPtr hwnd = Win32.NewWindow(before, mon);
                if (hwnd != IntPtr.Zero) Win32.Cover(hwnd, mon);

                // the docked view draws nothing meanwhile (it would render the house a second time)
                if (docked != null)
                {
                    var d = Get(docked, "targetDisplay");
                    dockedDisplay = d is int i ? i : -1;
                    if (dockedDisplay == EmptyDisplay) dockedDisplay = 0;   // left there by a crash
                    if (dockedDisplay >= 0) { EditorPrefs.SetInt(DisplayPref, dockedDisplay); Set(docked, "targetDisplay", EmptyDisplay); }
                }
                view.Focus();   // the main play mode view: the one the game renders to and reads
                Debug.Log($"[Fullscreen] the game fills monitor {mon} (F11: out and back, Ctrl+P: stop; menu The Last Login > Play Fullscreen turns it off)");
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Fullscreen] could not go fullscreen: " + e.Message);
                Leave();
            }
        }

        static void Front()
        {
            if (view == null) return;
            view.Focus();
            var hwnd = Win32.WindowAt(view.position.center * EditorGUIUtility.pixelsPerPoint);
            if (hwnd != IntPtr.Zero) Win32.SetForegroundWindow(hwnd);
        }

        static void Leave()
        {
            var v = view;
            view = null;
            if (v != null) { try { v.Close(); } catch (Exception) { } }
            if (docked != null)
            {
                try
                {
                    if (dockedDisplay >= 0) Set(docked, "targetDisplay", dockedDisplay);
                    if (EditorApplication.isPlaying) docked.Focus();   // back to being the game's view
                    docked.Repaint();
                }
                catch (Exception) { }
            }
            docked = null; dockedDisplay = -1;
            EditorPrefs.DeleteKey(DisplayPref);
        }

        /// Fullscreen views left over (a recompile in play mode loses the statics, not the window), and
        /// a docked view still on the empty display (the editor closed or crashed in fullscreen).
        static void CloseStrays()
        {
            var gvType = GameViewType;
            if (gvType == null) return;
            int restore = EditorPrefs.GetInt(DisplayPref, -1);
            foreach (var o in Resources.FindObjectsOfTypeAll(gvType))
            {
                if (!(o is EditorWindow w) || w == view) continue;
                // ours: by its title, or -- put back by a saved layout, its title and toolbar reset to a
                // plain Game view's -- a Game view in a popup (the editor docks or floats its own)
                if ((w.titleContent != null && w.titleContent.text == ViewTitle) || InPopup(w))
                {
                    Debug.Log("[Fullscreen] closed a fullscreen Game view left over from an earlier session");
                    try { w.Close(); } catch (Exception) { }
                }
                // a docked view left on the empty display (nothing else ever uses Display 8): back to its own
                else if (view == null && w != docked && Get(w, "targetDisplay") is int d && d == EmptyDisplay)
                    try { Set(w, "targetDisplay", restore >= 0 ? restore : 0); w.Repaint(); Debug.Log("[Fullscreen] the Game view is back on Display 1"); } catch (Exception) { }
            }
            if (view == null) EditorPrefs.DeleteKey(DisplayPref);
        }

        /// The window's container is a popup (ShowMode.PopupMenu): how ShowPopup makes ours.
        public static bool InPopup(EditorWindow w)
        {
            try
            {
                var host = typeof(EditorWindow).GetField("m_Parent", Any)?.GetValue(w);
                var container = host?.GetType().GetProperty("window", Any)?.GetValue(host);
                var mode = container?.GetType().GetProperty("showMode", Any)?.GetValue(container);
                return mode != null && mode.ToString() == "PopupMenu";
            }
            catch (Exception) { return false; }
        }

        static EditorWindow MainView(Type gvType)
        {
            var main = typeof(EditorWindow).Assembly.GetType("UnityEditor.PlayModeView")?.GetMethod("GetMainPlayModeView", Any);
            var w = main?.Invoke(null, null) as EditorWindow;
            if (w != null && gvType.IsInstanceOfType(w) && w.titleContent?.text != ViewTitle) return w;
            foreach (var o in Resources.FindObjectsOfTypeAll(gvType))
                if (o is EditorWindow e && e.titleContent?.text != ViewTitle) return e;
            return null;
        }

        static Vector2Int MainWindowCentre()
        {
            var r = EditorGUIUtility.GetMainWindowPosition();
            float ppp = EditorGUIUtility.pixelsPerPoint;
            return new Vector2Int((int)(r.center.x * ppp), (int)(r.center.y * ppp));
        }

        static object Get(object o, string prop)
        {
            if (o == null) return null;
            var p = o.GetType().GetProperty(prop, Any);
            return p != null && p.CanRead ? p.GetValue(o) : null;
        }

        static void Set(object o, string prop, object value)
        {
            if (o == null || value == null) return;
            var p = o.GetType().GetProperty(prop, Any);
            if (p != null && p.CanWrite) p.SetValue(o, value);
            else Debug.LogWarning($"[Fullscreen] {o.GetType().Name}.{prop} not found in this editor");
        }

        // ------------------------------------------------------------------ Windows

        static class Win32
        {
            [StructLayout(LayoutKind.Sequential)] struct POINT { public int x, y; }
            [StructLayout(LayoutKind.Sequential)] public struct RECT { public int left, top, right, bottom; }
            [StructLayout(LayoutKind.Sequential)] struct MONITORINFO { public int cbSize; public RECT rcMonitor, rcWork; public uint dwFlags; }
            delegate bool EnumProc(IntPtr hwnd, IntPtr l);

            [DllImport("user32")] static extern IntPtr MonitorFromPoint(POINT pt, uint flags);
            [DllImport("user32")] static extern bool GetMonitorInfoW(IntPtr monitor, ref MONITORINFO info);
            [DllImport("user32")] static extern bool EnumWindows(EnumProc proc, IntPtr l);
            [DllImport("user32")] static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);
            [DllImport("user32")] static extern bool IsWindowVisible(IntPtr hwnd);
            [DllImport("user32")] public static extern bool GetWindowRect(IntPtr hwnd, out RECT r);
            [DllImport("user32")] static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int w, int h, uint flags);
            [DllImport("user32")] public static extern bool SetForegroundWindow(IntPtr hwnd);
            [DllImport("user32")] static extern IntPtr WindowFromPoint(POINT pt);
            [DllImport("user32")] static extern IntPtr GetAncestor(IntPtr hwnd, uint flags);
            [DllImport("user32")] public static extern short GetAsyncKeyState(int vk);
            [DllImport("user32")] static extern IntPtr GetForegroundWindow();

            public static bool OursInFront()
            {
                var h = GetForegroundWindow();
                if (h == IntPtr.Zero) return false;
                GetWindowThreadProcessId(h, out uint p);
                return p == (uint)System.Diagnostics.Process.GetCurrentProcess().Id;
            }

            public static bool MonitorAt(Vector2 desk, out Rect r)
            {
                r = default;
                var hm = MonitorFromPoint(new POINT { x = (int)desk.x, y = (int)desk.y }, 2);   // nearest
                if (hm == IntPtr.Zero) return false;
                var mi = new MONITORINFO { cbSize = Marshal.SizeOf<MONITORINFO>() };
                if (!GetMonitorInfoW(hm, ref mi)) return false;
                r = Rect.MinMaxRect(mi.rcMonitor.left, mi.rcMonitor.top, mi.rcMonitor.right, mi.rcMonitor.bottom);
                return true;
            }

            /// This process's visible top-level windows.
            public static HashSet<IntPtr> OwnWindows()
            {
                var set = new HashSet<IntPtr>();
                uint pid = (uint)System.Diagnostics.Process.GetCurrentProcess().Id;
                EnumWindows((h, l) =>
                {
                    GetWindowThreadProcessId(h, out uint p);
                    if (p == pid && IsWindowVisible(h)) set.Add(h);
                    return true;
                }, IntPtr.Zero);
                return set;
            }

            /// The window that wasn't there before, most over the monitor.
            public static IntPtr NewWindow(HashSet<IntPtr> before, Rect mon)
            {
                IntPtr best = IntPtr.Zero; float bestArea = 0f;
                foreach (var h in OwnWindows())
                {
                    if (before.Contains(h) || !GetWindowRect(h, out var r)) continue;
                    var a = Rect.MinMaxRect(Mathf.Max(r.left, mon.xMin), Mathf.Max(r.top, mon.yMin), Mathf.Min(r.right, mon.xMax), Mathf.Min(r.bottom, mon.yMax));
                    float area = a.width > 0 && a.height > 0 ? a.width * a.height : 0f;
                    if (area > bestArea) { bestArea = area; best = h; }
                }
                return best;
            }

            public static void Cover(IntPtr hwnd, Rect mon)
            {
                GetWindowRect(hwnd, out var r);
                if (r.left == (int)mon.xMin && r.top == (int)mon.yMin && r.right == (int)mon.xMax && r.bottom == (int)mon.yMax) return;
                const uint NoZOrder = 0x0004, NoActivate = 0x0010, ShowWindow = 0x0040;
                SetWindowPos(hwnd, IntPtr.Zero, (int)mon.xMin, (int)mon.yMin, (int)mon.width, (int)mon.height, NoZOrder | NoActivate | ShowWindow);
            }

            public static IntPtr WindowAt(Vector2 desk)
            {
                var h = WindowFromPoint(new POINT { x = (int)desk.x, y = (int)desk.y });
                return h == IntPtr.Zero ? h : GetAncestor(h, 2);   // GA_ROOT
            }
        }
    }
}
