using System;
using System.IO;
using System.Runtime.InteropServices;
using UnityEditor;
using UnityEngine;

namespace LastLogin.Build
{
    /// Checks the skip keys as played (user, 2026-11-15: "I was using arrow key to skip but didnt
    /// work"; since 2026-12-03 Enter skips and the developer's → fast-forwards): Play (fullscreen, as a
    /// person presses it), then nothing but real keys from Windows (keybd_event) every 1.5 s -- Enter on
    /// the logos, START, the opening cutscene, every task, the closing cutscene, the credits; → on a walk
    /// between tasks not already fast -- logging where the game is after each, until the end screen
    /// (RESTART / EXIT). ("Where now?" takes no key: it's chosen for the visitor after a minute.)
    /// Appends to `Snapshots/dev_keys_check.txt`. Hands off while it runs:
    /// `Unity.exe -projectPath . -executeMethod LastLogin.Build.DevKeysCheck.Run -noTobii`
    public static class DevKeysCheck
    {
        static double at, release = -1; static int step, presses; static string last = ""; static byte held;
        const byte Enter = 0x0D, Right = 0x27;
        const int MaxPresses = 160;
        static string Out => Path.Combine(Path.GetDirectoryName(Application.dataPath), "Snapshots", "dev_keys_check.txt");
        static void Note(string s) { File.AppendAllText(Out, $"{DateTime.Now:HH:mm:ss} {s}\n"); Debug.Log("[DevKeysCheck] " + s); }

        public static void Run()
        {
            step = 0; presses = 0; last = ""; at = EditorApplication.timeSinceStartup + 4;
            Note("start: Play, then only Enter and the Right arrow");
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
            if (release > 0 && now > release) { Win.Key(held, false); release = -1; }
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
                    var tour = UnityEngine.Object.FindAnyObjectByType<GuidedTour>();
                    bool walking = tour && tour.Running && !tour.AwaitingTask && !tour.FastForwarding && !GuidedTour.Ending
                                   && !LogoIntro.Playing && !Cutscene.Playing && !Credits.Playing && !StartScreen.Holding && !Inventory.Open;
                    held = walking ? Right : Enter;
                    Win.Key(held, true); release = now + 0.12; presses++;
                    at = now + 1.5; break;
            }
        }

        static void Finish()
        {
            EditorApplication.update -= Tick;
            if (release > 0) Win.Key(held, false);
            EditorApplication.isPlaying = false;
            EditorApplication.delayCall += () => EditorApplication.Exit(0);
        }

        static class Win
        {
            [DllImport("user32")] static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);
            [DllImport("user32")] static extern IntPtr GetForegroundWindow();
            [DllImport("user32")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
            // an arrow is an extended key (else it's the keypad's 6); the main Enter isn't
            public static void Key(byte vk, bool down)
            {
                uint ext = vk == Right ? 1u : 0u;
                keybd_event(vk, 0, down ? ext : ext | 2u, UIntPtr.Zero);
            }
            public static bool OursInFront()
            {
                GetWindowThreadProcessId(GetForegroundWindow(), out uint p);
                return p == (uint)System.Diagnostics.Process.GetCurrentProcess().Id;
            }
        }
    }
}
