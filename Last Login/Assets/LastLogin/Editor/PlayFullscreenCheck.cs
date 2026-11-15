using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace LastLogin.Build
{
    /// Checks PlayFullscreen in a real, windowed editor (it captures the screen and presses keys):
    ///   Unity.exe -projectPath . -executeMethod LastLogin.Build.PlayFullscreenCheck.Run -noLogos -noTobii
    /// or menu The Last Login > Check Play Fullscreen. Presses Play; in fullscreen: the window over the
    /// whole monitor and in front, the picture's size, the gaze mapping (magenta squares at known game
    /// pixels found on a capture of the screen, as TobiiDiagnostics), the house drawn once a frame;
    /// then F11 (out), F11 (back), Esc (the game's: the view must stay), Ctrl+P (stop: the view gone,
    /// the docked Game view back on its display). Keys are sent only while the editor is in front.
    /// -> Snapshots/play_fullscreen_check.txt, x_play_fullscreen(_off).png. Closes the editor after
    /// a command-line run. Don't touch the keyboard or mouse while it runs (~25 s).
    public static class PlayFullscreenCheck
    {
        static readonly StringBuilder log = new StringBuilder();
        static int step; static double at; static bool quitAfter, failed;
        static int renders, frames, lastFrame = -1; static Vector2Int camPixels;
        static GameObject markers;

        public static void Run() { quitAfter = true; Start(); }

        [MenuItem("The Last Login/Check Play Fullscreen", false, 3001)]
        static void Menu() { quitAfter = false; Start(); }

        static void Start()
        {
            log.Clear(); step = 0; failed = false;
            if (!PlayFullscreen.Enabled) Say("NOTE: Play Fullscreen was off; turned on for the check");
            PlayFullscreen.Enabled = true;
            if (!EditorApplication.isPlaying)
            {
                if (EditorSceneManager.GetActiveScene().path != Builder.ScenePath) EditorSceneManager.OpenScene(Builder.ScenePath);
                EditorApplication.EnterPlaymode();
            }
            at = EditorApplication.timeSinceStartup;
            RenderPipelineManager.beginCameraRendering -= Count;
            RenderPipelineManager.beginCameraRendering += Count;
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
        }

        static void Count(ScriptableRenderContext ctx, Camera cam)
        {
            if (cam.cameraType != CameraType.Game || cam.targetTexture != null) return;
            renders++;
            if (Time.frameCount != lastFrame) { frames++; lastFrame = Time.frameCount; }
            camPixels = new Vector2Int(cam.pixelWidth, cam.pixelHeight);
            if (wantFrames)
            {
                // TobiiGaze as the game calls it: inside its frame (it reads Screen's size)
                wantFrames = false;
                screenSize = new Vector2Int(Screen.width, Screen.height);
                describe = TobiiGaze.DescribeFrames();
                havePic = TobiiGaze.PictureOnDesktop(out pic, out picMon);
                predicted = new Vector2[Spots.Length];
                for (int i = 0; i < Spots.Length; i++)
                    predicted[i] = TobiiGaze.GameToDesktop(new Vector2(Spots[i].x * Screen.width, Spots[i].y * Screen.height), out var d) ? d : new Vector2(float.NaN, float.NaN);
            }
        }

        static bool wantFrames, havePic;
        static Vector2Int screenSize;
        static string describe = "";
        static Rect pic, picMon;
        static Vector2[] predicted;

        static void Say(string s) { log.AppendLine(s); Debug.Log("[FullscreenCheck] " + s); }
        static void Check(bool ok, string what) { if (!ok) failed = true; Say((ok ? "ok    " : "FAIL  ") + what); }

        static void Tick()
        {
            double now = EditorApplication.timeSinceStartup;
            Release(false);
            if (now < at) return;
            try
            {
                switch (step)
                {
                    case 0:   // wait for Play and a few seconds of it
                        if (!EditorApplication.isPlaying) { if (now - at > 60) { Check(false, "play mode never started"); Finish(); } return; }
                        renders = frames = 0; step = 1; at = now + 4; return;
                    case 1: wantFrames = true; Markers(true); step = 2; at = now + 1.0; return;
                    case 2: Fullscreen(); Mapping(); Markers(false); fullRate = Rate(); step = 3; at = now + 0.5; return;
                    case 3:
                        Capture("x_play_fullscreen");
                        if (!Key(0x7A, "F11")) { step = 6; return; }
                        renders = frames = 0; step = 4; at = now + 2.5; return;
                    case 4:
                        Check(!PlayFullscreen.Active, "F11: out of fullscreen");
                        Check(MainTitle() != "The Last Login (fullscreen)", $"the docked view is the game's again ({MainTitle()})");
                        Say($"      picture {camPixels.x} x {camPixels.y}, game cameras drawn {Rate()} a frame");
                        Check(Rate() == fullRate, $"fullscreen draws the house no more often than the docked view ({fullRate} vs {Rate()} camera renders a frame)");
                        Capture("x_play_fullscreen_off");
                        Key(0x7A, "F11"); step = 5; at = now + 2.5; return;
                    case 5:
                        Check(PlayFullscreen.Active, "F11 again: fullscreen");
                        Key(0x1B, "Esc"); step = 6; at = now + 1.5; return;
                    case 6:
                        Check(PlayFullscreen.Active, "after Esc the fullscreen view is still up (Esc is the game's)");
                        if (!KeyCombo(0x11, 0x50, "Ctrl+P")) { EditorApplication.ExitPlaymode(); }
                        step = 7; at = now + 3; return;
                    case 7:
                        Check(!EditorApplication.isPlaying, "Ctrl+P stopped play");
                        Check(!PlayFullscreen.Active, "the fullscreen view closed");
                        var gv = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
                        int left = 0, onEmpty = 0;
                        foreach (var o in Resources.FindObjectsOfTypeAll(gv))
                        {
                            var w = (EditorWindow)o;
                            if (w.titleContent.text == "The Last Login (fullscreen)") left++;
                            if (gv.GetProperty("targetDisplay", (System.Reflection.BindingFlags)60).GetValue(w) is int d && d == 7) onEmpty++;
                        }
                        Check(left == 0, $"no fullscreen view left ({left})");
                        Check(onEmpty == 0, $"no Game view left on the empty display ({onEmpty})");
                        Finish(); return;
                }
            }
            catch (Exception e) { Check(false, "exception: " + e); Finish(); }
        }

        static string fullRate = "";

        static void Fullscreen()
        {
            Check(PlayFullscreen.Active, "on Play: the fullscreen view is up");
            Check(MainTitle() == "The Last Login (fullscreen)", $"it is the game's view ({MainTitle()})");
            var fg = Win.Foreground();
            Win.GetWindowRect(fg, out var r);
            Win.MonitorAt(new Vector2((r.left + r.right) / 2, (r.top + r.bottom) / 2), out var mon);
            Check(r.left == (int)mon.xMin && r.top == (int)mon.yMin && r.right == (int)mon.xMax && r.bottom == (int)mon.yMax && Win.Ours(fg),
                $"the foreground window is the editor's and covers the monitor: window ({r.left},{r.top})-({r.right},{r.bottom}), monitor {mon}");
            Check(camPixels.x == (int)mon.width && camPixels.y == (int)mon.height && screenSize == camPixels,
                $"the picture is the monitor's size: camera {camPixels.x} x {camPixels.y}, Screen {screenSize.x} x {screenSize.y}");
            Say($"      game cameras drawn {Rate()} a frame over {frames} frames");
            Say("      TobiiGaze: " + describe);
            Check(havePic && Mathf.Abs(pic.xMin - mon.xMin) < 1.5f && Mathf.Abs(pic.yMin - mon.yMin) < 1.5f
                  && Mathf.Abs(pic.width - mon.width) < 1.5f && Mathf.Abs(pic.height - mon.height) < 1.5f,
                $"TobiiGaze puts the picture on the whole monitor: {pic} (its monitor {picMon})");
        }

        static string Rate() => frames > 0 ? (renders / (float)frames).ToString("0.00") : "?";

        static string MainTitle()
        {
            var m = typeof(EditorWindow).Assembly.GetType("UnityEditor.PlayModeView")?.GetMethod("GetMainPlayModeView", (System.Reflection.BindingFlags)60);
            return (m?.Invoke(null, null) as EditorWindow)?.titleContent?.text ?? "none";
        }

        // ------------------------------------------------------------------ the gaze mapping, on the real screen

        static readonly Vector2[] Spots = { new Vector2(0.5f, 0.5f), new Vector2(0.1f, 0.9f), new Vector2(0.9f, 0.9f), new Vector2(0.9f, 0.1f), new Vector2(0.1f, 0.1f) };

        static void Markers(bool on)
        {
            if (!on) { if (markers != null) UnityEngine.Object.Destroy(markers); markers = null; return; }
            markers = new GameObject("Fullscreen check markers");
            var c = markers.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 32767;
            foreach (var s in Spots)
            {
                var g = new GameObject("m", typeof(RectTransform), typeof(RawImage));
                g.transform.SetParent(markers.transform, false);
                var rt = (RectTransform)g.transform;
                rt.anchorMin = rt.anchorMax = s; rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(24, 24); rt.anchoredPosition = Vector2.zero;
                var img = g.GetComponent<RawImage>(); img.texture = Texture2D.whiteTexture; img.color = Color.magenta;
            }
        }

        static void Mapping()
        {
            Win.Grab(out var px, out int x0, out int y0, out int w, out int h);
            float worst = 0f;
            if (predicted == null) { Check(false, "no frame was drawn to map"); return; }
            for (int i = 0; i < Spots.Length; i++)
            {
                var game = new Vector2(Spots[i].x * screenSize.x, Spots[i].y * screenSize.y);
                var p = predicted[i];
                if (float.IsNaN(p.x)) { Check(false, "TobiiGaze doesn't know the picture"); return; }
                // the magenta pixels within 60 px of where the mapping says
                double sx = 0, sy = 0; int n = 0;
                for (int y = (int)p.y - 60; y < p.y + 60; y++)
                    for (int x = (int)p.x - 60; x < p.x + 60; x++)
                    {
                        int lx = x - x0, ly = y - y0;
                        if (lx < 0 || ly < 0 || lx >= w || ly >= h) continue;
                        int c = px[ly * w + lx];
                        int b = c & 0xFF, g = (c >> 8) & 0xFF, r = (c >> 16) & 0xFF;
                        if (r > 230 && g < 40 && b > 230) { sx += x; sy += y; n++; }
                    }
                if (n == 0) { Check(false, $"no magenta square near {p} (game {game})"); worst = float.MaxValue; continue; }
                var found = new Vector2((float)(sx / n) + 0.5f, (float)(sy / n) + 0.5f);
                worst = Mathf.Max(worst, (found - p).magnitude);
                Say($"      game {game}: mapped to {p}, found at {found} ({n} px)");
            }
            Check(worst < 4f, $"the gaze mapping lands on the picture (worst {worst:0.0} px)");
        }

        static void Capture(string name)
        {
            Win.Grab(out var px, out int x0, out int y0, out int w, out int h);
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            var cols = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int c = px[(h - 1 - y) * w + x];
                    cols[y * w + x] = new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255);
                }
            tex.SetPixels32(cols); tex.Apply();
            Directory.CreateDirectory("Snapshots");
            File.WriteAllBytes($"Snapshots/{name}.png", tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            Say($"      screen -> Snapshots/{name}.png");
        }

        // ------------------------------------------------------------------ keys, only into the editor

        // a key is held ~0.15 s, as a person presses it (let go by Release, from Tick)
        static readonly List<byte> held = new List<byte>();
        static double releaseAt;

        static bool Key(byte vk, string name) => KeyCombo(0, vk, name);

        static bool KeyCombo(byte mod, byte vk, string name)
        {
            if (!Win.Ours(Win.Foreground())) { Check(false, $"{name} not sent: the editor isn't in front"); return false; }
            if (mod != 0) { Win.keybd_event(mod, 0, 0, UIntPtr.Zero); held.Add(mod); }
            Win.keybd_event(vk, 0, 0, UIntPtr.Zero); held.Insert(0, vk);
            releaseAt = EditorApplication.timeSinceStartup + 0.15;
            Say($"      pressed {name}");
            return true;
        }

        static void Release(bool now)
        {
            if (held.Count == 0 || (!now && EditorApplication.timeSinceStartup < releaseAt)) return;
            foreach (var k in held) Win.keybd_event(k, 0, 2, UIntPtr.Zero);
            held.Clear();
        }

        static void Finish()
        {
            Release(true);
            EditorApplication.update -= Tick;
            RenderPipelineManager.beginCameraRendering -= Count;
            Say(failed ? "SOME CHECKS FAILED" : "ALL CHECKS PASSED");
            Directory.CreateDirectory("Snapshots");
            File.WriteAllText("Snapshots/play_fullscreen_check.txt", log.ToString());
            if (quitAfter) EditorApplication.delayCall += () => EditorApplication.Exit(failed ? 1 : 0);
        }

        static class Win
        {
            [StructLayout(LayoutKind.Sequential)] struct POINT { public int x, y; }
            [StructLayout(LayoutKind.Sequential)] public struct RECT { public int left, top, right, bottom; }
            [StructLayout(LayoutKind.Sequential)] struct MONITORINFO { public int cbSize; public RECT rcMonitor, rcWork; public uint dwFlags; }
            [StructLayout(LayoutKind.Sequential)]
            struct BITMAPINFOHEADER { public int biSize, biWidth, biHeight; public short biPlanes, biBitCount; public int biCompression, biSizeImage, biXPelsPerMeter, biYPelsPerMeter, biClrUsed, biClrImportant; }

            [DllImport("user32")] public static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);
            [DllImport("user32")] static extern IntPtr GetForegroundWindow();
            [DllImport("user32")] public static extern bool GetWindowRect(IntPtr hwnd, out RECT r);
            [DllImport("user32")] static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);
            [DllImport("user32")] static extern IntPtr MonitorFromPoint(POINT pt, uint flags);
            [DllImport("user32")] static extern bool GetMonitorInfoW(IntPtr monitor, ref MONITORINFO info);
            [DllImport("user32")] static extern IntPtr GetDC(IntPtr hwnd);
            [DllImport("user32")] static extern int ReleaseDC(IntPtr hwnd, IntPtr dc);
            [DllImport("user32")] static extern int GetSystemMetrics(int i);
            [DllImport("gdi32")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
            [DllImport("gdi32")] static extern IntPtr CreateCompatibleBitmap(IntPtr dc, int w, int h);
            [DllImport("gdi32")] static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);
            [DllImport("gdi32")] static extern bool BitBlt(IntPtr dst, int x, int y, int w, int h, IntPtr src, int sx, int sy, uint rop);
            [DllImport("gdi32")] static extern int GetDIBits(IntPtr dc, IntPtr bmp, uint start, uint lines, [Out] int[] bits, ref BITMAPINFOHEADER bi, uint usage);
            [DllImport("gdi32")] static extern bool DeleteObject(IntPtr obj);
            [DllImport("gdi32")] static extern bool DeleteDC(IntPtr dc);

            public static IntPtr Foreground() => GetForegroundWindow();

            public static bool Ours(IntPtr hwnd)
            {
                if (hwnd == IntPtr.Zero) return false;
                GetWindowThreadProcessId(hwnd, out uint pid);
                return pid == (uint)System.Diagnostics.Process.GetCurrentProcess().Id;
            }

            public static bool MonitorAt(Vector2 desk, out Rect r)
            {
                r = default;
                var hm = MonitorFromPoint(new POINT { x = (int)desk.x, y = (int)desk.y }, 2);
                var mi = new MONITORINFO { cbSize = Marshal.SizeOf<MONITORINFO>() };
                if (hm == IntPtr.Zero || !GetMonitorInfoW(hm, ref mi)) return false;
                r = Rect.MinMaxRect(mi.rcMonitor.left, mi.rcMonitor.top, mi.rcMonitor.right, mi.rcMonitor.bottom);
                return true;
            }

            /// The whole virtual screen, top row first, 0x00RRGGBB.
            public static void Grab(out int[] px, out int x0, out int y0, out int w, out int h)
            {
                x0 = GetSystemMetrics(76); y0 = GetSystemMetrics(77); w = GetSystemMetrics(78); h = GetSystemMetrics(79);
                IntPtr screen = GetDC(IntPtr.Zero), mem = CreateCompatibleDC(screen), bmp = CreateCompatibleBitmap(screen, w, h);
                var old = SelectObject(mem, bmp);
                BitBlt(mem, 0, 0, w, h, screen, x0, y0, 0x00CC0020 | 0x40000000);
                SelectObject(mem, old);
                var bi = new BITMAPINFOHEADER { biSize = Marshal.SizeOf<BITMAPINFOHEADER>(), biWidth = w, biHeight = -h, biPlanes = 1, biBitCount = 32 };
                px = new int[w * h];
                GetDIBits(mem, bmp, 0, (uint)h, px, ref bi, 0);
                DeleteObject(bmp); DeleteDC(mem); ReleaseDC(IntPtr.Zero, screen);
            }
        }
    }
}
