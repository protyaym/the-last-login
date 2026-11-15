using UnityEditor;
using UnityEngine;

namespace LastLogin.Build
{
    /// Reads the real tracker for 10 s as the eye calibration sees it (Scripts/Tobii/TrackerFeed.cs,
    /// over the game's TobiiGaze) and logs the valid samples a second: menu The Last Login > Tobii
    /// Probe, in play mode (TobiiGaze runs only there; the prototype's batch probe opened its own
    /// connection, which this game doesn't have).
    public static class TobiiProbe
    {
        static double until, nextAt;
        static long lastCount;

        [MenuItem("The Last Login/Tobii Probe (play mode)")]
        public static void Run()
        {
            if (!Application.isPlaying) { Debug.LogWarning("[TobiiProbe] enter play mode first: the tracker is read by the running game"); return; }
            Debug.Log($"[TobiiProbe] {TrackerFeed.Status}, possible {TrackerFeed.Possible}, available {TrackerFeed.Available}");
            until = EditorApplication.timeSinceStartup + 10.0;
            nextAt = EditorApplication.timeSinceStartup + 1.0;
            lastCount = TrackerFeed.Samples;
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
        }

        static void Tick()
        {
            double now = EditorApplication.timeSinceStartup;
            if (!Application.isPlaying) { EditorApplication.update -= Tick; return; }
            if (now < nextAt) return;
            nextAt = now + 1.0;
            long n = TrackerFeed.Samples;
            bool valid = TrackerFeed.TryGetGaze(out var g, out float age);
            Debug.Log($"[TobiiProbe] valid samples {n - lastCount}/s | last {g} valid {valid} age {age:0.000}s | {TrackerFeed.Status}");
            lastCount = n;
            if (now >= until) EditorApplication.update -= Tick;
        }
    }
}
