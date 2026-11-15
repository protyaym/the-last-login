using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace LastLogin.Build
{
    /// Checks for "the editor opens fullscreen" (user, 2026-11-15: opened from the Hub, the first
    /// time the editor came up as one big Game view with no menus; closed and opened again, normal).
    /// The cause looked for: the editor closed while the game played fullscreen (PlayFullscreen's
    /// borderless Game view) -- the layout saved on quitting kept that window, and the next start put
    /// it back over the whole monitor.
    /// - `Repro`: opens the editor, plays (fullscreen), then quits the editor while playing, as a
    ///   person closing it. The layout it saves is what the next start loads.
    /// - `Inspect`: opens the editor, lets the layout load, lists every editor window container and
    ///   Game view (a stray fullscreen one is the bug), then exits.
    /// Both append to `Snapshots/fullscreen_quit_check.txt`. Run with the editor closed, hands off:
    /// `Unity.exe -projectPath . -executeMethod LastLogin.Build.FullscreenQuitCheck.Repro -noTobii`
    public static class FullscreenQuitCheck
    {
        const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        static double t0;
        static int phase;

        static string Out => Path.Combine(Path.GetDirectoryName(Application.dataPath), "Snapshots", "fullscreen_quit_check.txt");
        static void Note(string s) { File.AppendAllText(Out, $"{DateTime.Now:HH:mm:ss} {s}\n"); Debug.Log("[FullscreenQuitCheck] " + s); }

        public static void Repro()
        {
            t0 = EditorApplication.timeSinceStartup; phase = 0;
            Note("repro: start");
            EditorApplication.update += ReproTick;
        }

        static void ReproTick()
        {
            double t = EditorApplication.timeSinceStartup - t0;
            if (phase == 0 && t > 4) { phase = 1; t0 = EditorApplication.timeSinceStartup; Note("repro: Play"); EditorApplication.EnterPlaymode(); }
            else if (phase == 1 && EditorApplication.isPlaying && t > 8)
            {
                phase = 2;
                Note($"repro: playing, fullscreen {(PlayFullscreen.Active ? "on" : "off")}; windows now:");
                List();
                Note("repro: quitting the editor while playing");
                EditorApplication.update -= ReproTick;
                if (!EditorApplication.ExecuteMenuItem("File/Exit")) { Note("repro: no File/Exit menu item"); EditorApplication.Exit(1); }   // as a person quits
            }
            else if (phase == 1 && t > 90) { EditorApplication.update -= ReproTick; Note("repro: never got to play"); EditorApplication.Exit(1); }
        }

        public static void Inspect()
        {
            t0 = EditorApplication.timeSinceStartup;
            Note("inspect: start");
            EditorApplication.update += InspectTick;
        }

        static void InspectTick()
        {
            if (EditorApplication.timeSinceStartup - t0 < 6) return;
            EditorApplication.update -= InspectTick;
            Note("inspect: windows after the layout loaded:");
            int strays = List();
            Note(strays == 0 ? "inspect: RESULT no fullscreen window" : $"inspect: RESULT {strays} fullscreen window(s) -- the bug");
            EditorApplication.Exit(0);
        }

        /// Every container window (its show mode and place) and Game view; returns how many Game
        /// views are borderless (no toolbar) -- PlayFullscreen's.
        static int List()
        {
            var asm = typeof(EditorWindow).Assembly;
            var cw = asm.GetType("UnityEditor.ContainerWindow");
            foreach (var o in Resources.FindObjectsOfTypeAll(cw))
            {
                var mode = cw.GetProperty("showMode", Any)?.GetValue(o);
                var pos = cw.GetProperty("position", Any)?.GetValue(o);
                Note($"  container {mode} at {pos}");
            }
            int strays = 0;
            var gv = asm.GetType("UnityEditor.GameView");
            foreach (var o in Resources.FindObjectsOfTypeAll(gv).OfType<EditorWindow>())
            {
                var bar = gv.GetProperty("showToolbar", Any)?.GetValue(o);
                var disp = gv.GetProperty("targetDisplay", Any)?.GetValue(o);
                bool stray = (bar is bool b && !b) || PlayFullscreen.InPopup(o);
                if (stray) strays++;
                Note($"  Game view '{o.titleContent?.text}' at {o.position}, toolbar {bar}, display {disp}{(stray ? "  <- in a popup: fullscreen" : "")}");
            }
            return strays;
        }
    }
}
