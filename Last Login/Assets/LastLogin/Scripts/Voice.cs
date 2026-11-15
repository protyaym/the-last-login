using System.Collections.Generic;
using UnityEngine;

namespace LastLogin
{
    /// Every character line's voice (instructions P7a). A line has an id; its clip, if there is
    /// one, is Resources/Voice/<id> (placeholders: Tools/voice_placeholders.py; TODO(MANUAL: P7b): the
    /// recordings). A missing clip is silent and warns once. Say returns how long the line takes
    /// -- the clip's length, or an estimate from the words -- so whatever shows it stays in step:
    /// Terminal fits its typing to it; a line nothing else shows gets a subtitle here for that time.
    public class Voice : MonoBehaviour
    {
        public static Voice Instance { get; private set; }
        public static float Volume = 1f;
        /// The subtitle up now ("" none), for tests and hooks.
        public static string Subtitle => Instance && Time.time < Instance.until ? Instance.shown : "";

        /// Chiro's inner voice over the chat on Ren's screen (instructions P22a), said before Talk line
        /// `before`. DRAFT, needs approval (P22b). TODO(MANUAL: P22c): recordings, Resources/Voice/thought_<before>.
        public static readonly (int before, string text)[] Thoughts =
        {
            (0, "It can't be him."),
            (3, "He doesn't know. How can he not know?"),
            (5, "A few hours. I counted every day of it."),
            (7, "That's what they all asked me."),
            (11, "Not again. I'm not losing him twice."),
        };

        /// The inner thought up now ("" none), shown apart from speech: italic, no name.
        public static string Thought => Instance && Time.time < Instance.thoughtUntil ? Instance.thought : "";

        /// A line or a thought is sounding now: the beds and the score dip under it (Sfx).
        public static bool Speaking => Instance && ((Instance.src && Instance.src.isPlaying) || (Instance.thoughtSrc && Instance.thoughtSrc.isPlaying));

        static readonly HashSet<string> warned = new HashSet<string>();
        AudioSource src, thoughtSrc;
        string shown = "", thought = "";
        float until, thoughtUntil;

        void Awake()
        {
            Instance = this;
            src = gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false; src.spatialBlend = 0f;
            thoughtSrc = gameObject.AddComponent<AudioSource>();
            thoughtSrc.playOnAwake = false; thoughtSrc.spatialBlend = 0f;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        public static AudioClip Clip(string id) => Resources.Load<AudioClip>("Voice/" + id);

        /// Seconds a line of these words takes when there's no clip to measure.
        public static float Estimate(string text) => Mathf.Max(1f, 0.45f + 0.065f * text.Length);

        /// Plays the line; `subtitle`: show who and what under the view for as long as it lasts
        /// (off for lines already on a screen or a viewer). Returns its seconds; `voiced` whether
        /// a clip played.
        public static float Say(string id, string who, string text, bool subtitle, out bool voiced)
        {
            // Ren is never heard (user, 2026-11-14: "remove Ren's computer voice from everywhere"):
            // his lines are only typed; his clips moved to SourceArt/voice_outdated/ren
            var clip = who == "REN" ? null : Clip(id);
            if (who == "REN") { voiced = false; return Estimate(text); }
            voiced = clip != null;
            if (!clip && warned.Add(id)) Debug.LogWarning($"[Voice] no clip for {id} (Resources/Voice/{id}): silent");
            float seconds = clip ? clip.length : Estimate(text);
            if (Instance)
            {
                if (clip) { Instance.src.volume = Volume; Instance.src.Stop(); Instance.src.clip = clip; Instance.src.Play(); Sfx.Report("voice:" + id, Volume, null, "voice"); }
                if (subtitle) { Instance.shown = string.IsNullOrEmpty(who) ? text : who + ": " + text; Instance.until = Time.time + seconds; }
            }
            return seconds;
        }

        public static float Say(string id, string who, string text, bool subtitle = true) => Say(id, who, text, subtitle, out _);

        /// A thought, on its own track, so it can lie over whatever else is playing. Its seconds.
        public static float Think(string id, string text)
        {
            var clip = Clip(id);
            if (!clip && warned.Add(id)) Debug.LogWarning($"[Voice] no clip for {id} (Resources/Voice/{id}): silent");
            float seconds = clip ? clip.length : Estimate(text);
            if (Instance)
            {
                if (clip) { Instance.thoughtSrc.volume = Volume; Instance.thoughtSrc.Stop(); Instance.thoughtSrc.clip = clip; Instance.thoughtSrc.Play(); Sfx.Report("thought:" + id, Volume, null, "voice"); }
                Instance.thought = text; Instance.thoughtUntil = Time.time + seconds + 0.5f;
            }
            return seconds;
        }

        void OnGUI()
        {
            if (PauseMenu.IsOpen) return;
            GUI.depth = 5;
            float k = Screen.height / 1080f;
            if (Thought != "")
            {
                var it = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(32 * k), alignment = TextAnchor.MiddleCenter, wordWrap = true, fontStyle = FontStyle.Italic };
                var tr = new Rect(Screen.width * 0.15f, Screen.height * 0.8f, Screen.width * 0.7f, 70 * k);
                // a dark strip behind it: leaning in, the pale monitor case is what's under the words
                float tw = it.CalcSize(new GUIContent(thought)).x + 56f * k;
                var was = GUI.color;
                GUI.color = new Color(0.03f, 0.02f, 0.04f, 0.78f);
                GUI.DrawTexture(new Rect(Screen.width / 2f - tw / 2f, tr.y + 6f * k, tw, tr.height - 12f * k), Texture2D.whiteTexture);
                GUI.color = was;
                GuiText.Shadowed(tr, thought, it, new Color(0.9f, 0.93f, 0.98f), new Color(0, 0, 0, 0.8f));
            }
            if (Subtitle == "") return;
            var st = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(32 * k), alignment = TextAnchor.MiddleCenter, wordWrap = true };
            var r = new Rect(Screen.width * 0.15f, Screen.height * 0.86f, Screen.width * 0.7f, 90 * k);
            GuiText.Shadowed(r, shown, st, new Color(0.96f, 0.93f, 0.84f), new Color(0, 0, 0, 0.8f));
        }
    }
}
