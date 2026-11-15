using System;
using System.Collections;
using System.Diagnostics;
using System.Runtime.InteropServices;
using UnityEngine;

namespace LastLogin
{
    /// Tobii's own calibration program (installed with Tobii Experience), for when the street-lamp
    /// check finds the player's gaze too far off: Tobii's eye model is the only real calibration a
    /// normal app can get (Tobii's calibration API needs a CONFIG licence; apps get CONSUMER).
    ///
    ///   Tobii.Configuration.exe -G   calibrate the GUEST account (each visitor: the owner's
    ///                                profile is never overwritten)      <- what the game uses
    ///                           -C   calibrate the current profile      -N new profile + calibrate
    ///                           -P   eye position                       -S display setup
    ///
    /// Its screen is Tobii's (dots on black); it takes 20-40 s; then the game comes back to the front.
    public static class TobiiConfig
    {
        static readonly string[] Places =
        {
            @"C:\Program Files\Tobii\Tobii EyeX\Tobii.Configuration.exe",
            @"C:\Program Files (x86)\Tobii\Tobii EyeX\Tobii.Configuration.exe",
        };

        public static string Path
        {
            get { foreach (var p in Places) if (System.IO.File.Exists(p)) return p; return null; }
        }

        public static bool Installed => Path != null;

        /// Runs Tobii's calibration (`mode` "-G" guest by default) and waits for it to close (at most
        /// `timeout` s); `done(true)` if it ran and closed. Brings the game's window back to the front.
        public static IEnumerator Run(string mode, float timeout, Action<bool> done)
        {
            var exe = Path;
            if (exe == null) { done?.Invoke(false); yield break; }
            IntPtr ours = GetForegroundWindow();
            Process p = null;
            try { p = Process.Start(new ProcessStartInfo(exe, mode) { UseShellExecute = false }); }
            catch (Exception e) { UnityEngine.Debug.LogWarning("[TobiiConfig] could not start: " + e.Message); }
            if (p == null) { done?.Invoke(false); yield break; }
            UnityEngine.Debug.Log($"[TobiiConfig] Tobii calibration {mode} running");
            float t = 0f;
            while (!p.HasExited && t < timeout) { t += Time.unscaledDeltaTime; yield return null; }
            bool ok = p.HasExited;
            if (!ok) { try { p.Kill(); } catch (Exception) { } }
            // back in front: the game, and the eye tracker's attention, return to it
            if (ours != IntPtr.Zero) { ShowWindow(ours, 9 /* restore */); SetForegroundWindow(ours); }
            for (int i = 0; i < 20; i++) yield return null;   // a moment for the window to settle
            done?.Invoke(ok);
        }

        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr hWnd);
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr hWnd, int cmd);
    }
}
