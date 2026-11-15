using System;
using UnityEngine;

namespace LastLogin
{
    /// The eye calibration's view of the tracker (GazeCalibration, GazeOverlay): the prototype's own
    /// TobiiGaze API (Present, TryGetGaze, Samples, Status ...) over this game's TobiiGaze, so there is
    /// one connection to the ET5 in the game. The gaze here is Tobii's, unfiltered and uncorrected:
    /// display-normalised, origin top left, y down -- what the fit is made from. Tests stand in for
    /// the tracker with `TobiiGaze.Simulated`.
    public static class TrackerFeed
    {
        static Func<Vector2?> Sim => TobiiGaze.Simulated;

        /// A tracker may be there: simulated, or the game's TobiiGaze running (not off for tests or
        /// -noTobii, the tracker chosen over the mouse, Tobii's software installed) -- connected or not yet.
        public static bool Possible => Sim != null ||
            (TobiiGaze.Instance != null && !TobiiGaze.Disabled && TobiiGaze.UseTracker && TobiiGaze.Status != TobiiGaze.State.NoRuntime);

        /// Connected (or simulated): the gaze can be read.
        public static bool Available => Sim != null || TobiiGaze.Active;

        public static string Status => Sim != null ? "simulated" : TobiiGaze.Describe();

        /// The latest gaze sample (display-normalised, y down) and its age in seconds; false if the
        /// latest sample was invalid or there is none.
        public static bool TryGetGaze(out Vector2 normalized, out float age)
        {
            var sim = Sim;
            if (sim != null) { var s = sim(); normalized = s ?? Vector2.zero; age = 0f; return s.HasValue; }
            return TobiiGaze.TryGetRaw(out normalized, out age);
        }

        /// Someone is looking at the screen: a valid gaze sample in the last 0.3 s.
        public static bool Present => TryGetGaze(out _, out float age) && age < 0.3f;

        /// Valid gaze samples so far (the calibration counts fresh ones).
        public static long Samples => Sim != null ? Time.frameCount : TobiiGaze.RawSamples;

        /// The ET5 answers "not supported" to eye position for a normal app (the prototype measured
        /// it): presence comes from the gaze.
        public static bool EyePositionSupported => false;
        public static int EyePosition(out Vector3 xyz) { xyz = default; return 0; }
    }
}
