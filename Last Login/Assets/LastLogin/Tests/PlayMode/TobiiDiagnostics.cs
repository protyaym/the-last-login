using System;
using System.Collections;
using System.Linq;
using System.Runtime.InteropServices;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// Checks TobiiGaze's mapping between the game's picture and the desktop (Tobii's gaze is a
/// fraction of the monitor): a magenta square is drawn at known game pixels, the real screen is
/// captured (GDI), and the square must be found where the mapping says that pixel is. The first
/// mapping (GUIUtility.GUIToScreenPoint in OnGUI) put the editor's Game view at the monitor's top
/// left -- the gaze landed ~200 px below where the player looked.
/// Explicit: it needs the editor's window on screen. Run it by name in a windowed editor:
/// `Unity.exe -projectPath . -runTests -testPlatform PlayMode -testFilter TobiiDiagnostics`.
public class TobiiDiagnostics
{
    static Type Runtime(string name) => AppDomain.CurrentDomain.GetAssemblies()
        .Select(a => a.GetType("LastLogin." + name)).First(t => t != null);

    class Marker : MonoBehaviour
    {
        public Vector2 at;   // game pixels, origin bottom left
        public const float Half = 20f;
        void OnGUI()
        {
            GUI.depth = -2000;
            var c = GUI.color; GUI.color = Color.magenta;
            GUI.DrawTexture(new Rect(at.x - Half, Screen.height - at.y - Half, Half * 2f, Half * 2f), Texture2D.whiteTexture);
            GUI.color = c;
        }
    }

    [UnityTest, Explicit("captures the screen; needs a windowed editor")]
    public IEnumerator GazeMappingFindsThePicture()
    {
        Runtime("StartScreen").GetField("Skip").SetValue(null, true);
        SceneManager.LoadScene("SatoHouse");
        yield return null;
        yield return new WaitForSeconds(1.5f);
        var t = Runtime("TobiiGaze");
        var toDesk = t.GetMethod("GameToDesktop");
        Debug.Log("[TobiiDiagnostics] " + t.GetMethod("DescribeFrames").Invoke(null, null));
        Screen_.Front();   // the square must be on the screen to be found
        yield return new WaitForSeconds(0.5f);
        var marker = new GameObject("Marker").AddComponent<Marker>();
        float worst = 0f;
        string report = "";
        try
        {
            foreach (var f in new[] { new Vector2(0.5f, 0.5f), new Vector2(0.15f, 0.85f), new Vector2(0.85f, 0.85f), new Vector2(0.85f, 0.15f), new Vector2(0.15f, 0.15f) })
            {
                var game = new Vector2(f.x * Screen.width, f.y * Screen.height);
                marker.at = game;
                for (int i = 0; i < 4; i++) yield return null;
                yield return new WaitForEndOfFrame();
                var args = new object[] { game, null };
                Assert.IsTrue((bool)toDesk.Invoke(null, args), "the game's picture is placed on the desktop");
                var predicted = (Vector2)args[1];
                var found = Screen_.FindMagenta(out int count);
                if (count == 0) { report += $"\n  game {game}: predicted desktop {predicted}, the square is NOT on the screen (window hidden?)"; worst = float.MaxValue; continue; }
                var err = found - predicted;
                worst = Mathf.Max(worst, err.magnitude);
                report += $"\n  game {game}: predicted desktop {predicted}, found at {found} ({count} px): off by {err}";
            }
        }
        finally { UnityEngine.Object.Destroy(marker.gameObject); }
        Debug.Log("[TobiiDiagnostics] mapping vs the screen:" + report);
        Assert.That(worst, Is.LessThan(4f), "the gaze mapping misplaces the game's picture:" + report);
    }

    /// The real screen, through GDI.
    static class Screen_
    {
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
        [DllImport("user32")] static extern bool SetForegroundWindow(IntPtr hwnd);
        [DllImport("user32")] static extern bool ShowWindow(IntPtr hwnd, int cmd);

        /// This process's main window (the editor) to the front.
        public static void Front()
        {
            var hwnd = System.Diagnostics.Process.GetCurrentProcess().MainWindowHandle;
            if (hwnd == IntPtr.Zero) return;
            ShowWindow(hwnd, 3);   // SW_MAXIMIZE: as the player plays
            SetForegroundWindow(hwnd);
        }
        [StructLayout(LayoutKind.Sequential)]
        struct BITMAPINFOHEADER
        {
            public int biSize, biWidth, biHeight; public short biPlanes, biBitCount; public int biCompression, biSizeImage, biXPelsPerMeter, biYPelsPerMeter, biClrUsed, biClrImportant;
        }

        /// The centre of the magenta pixels on the virtual screen (desktop pixels, y down).
        public static Vector2 FindMagenta(out int count)
        {
            int x0 = GetSystemMetrics(76), y0 = GetSystemMetrics(77), w = GetSystemMetrics(78), h = GetSystemMetrics(79);
            IntPtr screen = GetDC(IntPtr.Zero), mem = CreateCompatibleDC(screen), bmp = CreateCompatibleBitmap(screen, w, h);
            var old = SelectObject(mem, bmp);
            BitBlt(mem, 0, 0, w, h, screen, x0, y0, 0x00CC0020 | 0x40000000);   // SRCCOPY | CAPTUREBLT
            SelectObject(mem, old);
            var bi = new BITMAPINFOHEADER { biSize = Marshal.SizeOf<BITMAPINFOHEADER>(), biWidth = w, biHeight = -h, biPlanes = 1, biBitCount = 32 };
            var px = new int[w * h];
            GetDIBits(mem, bmp, 0, (uint)h, px, ref bi, 0);
            DeleteObject(bmp); DeleteDC(mem); ReleaseDC(IntPtr.Zero, screen);
            double sx = 0, sy = 0; count = 0;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int c = px[y * w + x];
                    int b = c & 0xFF, g = (c >> 8) & 0xFF, r = (c >> 16) & 0xFF;
                    if (r > 230 && g < 40 && b > 230) { sx += x; sy += y; count++; }
                }
            return count == 0 ? Vector2.zero : new Vector2((float)(sx / count) + x0 + 0.5f, (float)(sy / count) + y0 + 0.5f);
        }
    }
}
