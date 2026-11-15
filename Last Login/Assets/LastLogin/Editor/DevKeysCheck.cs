using System;
using System.IO;
using System.Runtime.InteropServices;
using UnityEditor;
using UnityEngine;

namespace LastLogin.Build
{
    /// Checks the developer's → as played (user, 2026-11-15: "I was using arrow key to skip but didnt
    /// work"): Play (fullscreen, as a person presses it), then nothing but a real → from Windows
    /// (keybd_event) every 1.5 s -- the logos, START, the opening cutscene, every task and the walks
    /// between, the closing cutscene, the credits -- logging where the game is after each, until the
    /// end screen (RESTART / EXIT). Appends to `Snapshots/dev_keys_check.txt`. Hands off while it runs:
    /// `Unity.exe -projectPath . -executeMethod LastLogin.Build.DevKeysCheck.Run -noTobii`
    public static class DevKeysCheck
    {
        static double at, release = -1; static int step, presses; static string last = "";
        const int MaxPresses = 160;
        static string Out => Path.Combine(Path.GetDirectoryName(Application.dataPath), "Snapshots", "dev_keys_check.txt");
        static void Note(string s) { File.AppendAllText(Out, $"{DateTime.Now:HH:mm:ss} {s}\n"); Debug.Log("[DevKeysCheck] " + s); }

        public static void Run()
        {
            step = 0; presses = 0; last = ""; at = EditorApplication.timeSinceStartup + 4;
            Note("start: Play, then only the Right arrow");
            EditorApplication.update += Tick;
        }

        static string Where()
        {
            if (LogoIntro.Playing) return "logos";
            if (Cutscene.Playing) return "cutscene";
            if (Credits.Playing) return "credits";
            if (PauseMenu.EndOpen) return "END SCREEN";
            if (StartScreen.Holding) return "title";
            var tour = UnityEngine.Object.FindAnyObjectByType<GuidedTour>();
            if (!tour) return "-";
            return $"'{tour.BeatName}'{(tour.AwaitingTask ? " (task)" : "")}{(tour.FastForwarding ? " >>" : "")}";
        }

        static void Tick()
        {
            double now = EditorApplication.timeSinceStartup;
            if (release > 0 && now > release) { Win.Key(0x27, false); release = -1; }
            if (now < at) return;
            switch (step)
            {
                case 0: EditorApplication.EnterPlaymode(); step = 1; at = now + 5; break;
                case 1:
                    if (!EditorApplication.isPlaying) break;
                    Note($"playing, fullscreen {(PlayFullscreen.Active ? "on" : "off")}, editor in front {Win.OursInFront()}");
                    if (Array.IndexOf(Environment.GetCommandLineArgs(), "-fromLaptop") >= 0) { Note("L: to the laptop"); GuidedTour.JumpToLaptop(); at = now + 2; }
                    step = 2; break;
                case 2:
                    string w = Where();
                    if (w != last) { Note($"  {presses,3} presses: {w}"); last = w; }
                    if (w == "END SCREEN") { Note($"RESULT reached the end screen with {presses} presses"); Finish(); break; }
                    if (presses >= MaxPresses) { Note($"RESULT FAIL stuck at {w} after {presses} presses"); Finish(); break; }
                    Win.Key(0x27, true); release = now + 0.12; presses++;
                    at = now + 1.5; break;
            }
        }

        static void Finish()
        {
            EditorApplication.update -= Tick;
            if (release > 0) Win.Key(0x27, false);
            EditorApplication.isPlaying = false;
            EditorApplication.delayCall += () => EditorApplication.Exit(0);
        }

        static class Win
        {
            [DllImport("user32")] static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);
            [DllImport("user32")] static extern IntPtr GetForegroundWindow();
            [DllImport("user32")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
            // an arrow is an extended key (else it's the keypad's 6)
            public static void Key(byte vk, bool down) => keybd_event(vk, 0, down ? 1u : 3u, UIntPtr.Zero);
            public static bool OursInFront()
            {
                GetWindowThreadProcessId(GetForegroundWindow(), out uint p);
                return p == (uint)System.Diagnostics.Process.GetCurrentProcess().Id;
            }
        }
    }
}
