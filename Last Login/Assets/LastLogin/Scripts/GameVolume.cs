using UnityEngine;

namespace LastLogin
{
    /// The visitor's volume (user, 2026-11-15: "in the settings give option to turn up or down
    /// volume"): Settings' QUIETER / LOUDER, in tenths, remembered on this machine (PlayerPrefs).
    /// Everything the game plays goes through the listener, so the listener's level is this; the
    /// game's own fades (the end of the visit, the cutscenes' dip) go from it down to silence and
    /// back up to it. The cutscenes' own sources ignore the listener, so they take it too.
    public static class GameVolume
    {
        const string Pref = "LastLogin.Volume";
        public const float Step = 0.1f;
        static float master = -1f;

        public static float Master
        {
            get
            {
                if (master < 0f) { try { master = Mathf.Clamp01(PlayerPrefs.GetFloat(Pref, 1f)); } catch (System.Exception) { master = 1f; } }
                return master;
            }
            set
            {
                float v = Mathf.Clamp01(Mathf.Round(value / Step) * Step);
                if (Mathf.Approximately(v, Master)) return;
                float was = master;
                master = v;
                PlayerPrefs.SetFloat(Pref, v); PlayerPrefs.Save();
                // the listener at full: to the new level; part way through a fade: scaled with it
                if (was > 0.0001f) AudioListener.volume = Mathf.Clamp01(AudioListener.volume * v / was);
                else AudioListener.volume = v;
                if (Cutscene.Current) Cutscene.Current.Rescale(was, v);
            }
        }

        /// The level for the listener when nothing is fading it.
        public static void Apply() => AudioListener.volume = Master;
    }
}
