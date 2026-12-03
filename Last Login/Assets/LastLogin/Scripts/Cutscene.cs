using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Video;

namespace LastLogin
{
    /// The two motion-comic cutscenes (user, 2026-11-14: "add these video files to the start and the
    /// end of game. The opening cutscene is right after start game. The closing cutscene at the very
    /// end"): `Resources/Cutscenes/<id>.mp4`, 1440 x 1080 (4:3, the booth's CRT), 30 fps, the subtitles
    /// burned in, each fading up out of black and ending in black on its own.
    /// - **Opening** (`Opening`, 1:48): StartScreen plays it when START has faded the title away; the
    ///   chapter waits under it (StartScreen.Holding) and fades in on the street from its black.
    /// - **Closing** (`Closing`, 0:28): GuidedTour.EndOfVisit plays it once the picture and the house's
    ///   sound have faded to black after Ren's last message; then back to the title.
    /// Drawn over everything (IMGUI, depth -1000: over the canvases and every HUD), 4:3 with black
    /// sides on a wide screen, as the logos. Its sound has its own AudioSource that ignores the
    /// listener's volume and pause, so the house (rain, score) steps down under it through
    /// AudioListener.volume and comes back up as the street does; lifted `GainDb` with a peak limiter
    /// (CutsceneGain: the mixes sit at about -28 dBFS, the game's voices at -15).
    /// Enter skips (SkipKey; "Press Enter to skip" in the corner for a mouse guest and the developer): the picture
    /// and its sound go down to black over `SkipFade`. Off for tests (`Skip`), `-tourCapture`,
    /// `-noCutscenes`, and when the clip won't prepare (the game goes on as without it).
    public class Cutscene : MonoBehaviour
    {
        public const string Opening = "Start_Cutscene_Subtitles", Closing = "Closing_Cutscene_Subtitles";
        /// Tests and harnesses: no cutscenes.
        public static bool Skip;
        /// The cutscene's sound lifted this much (dB) into the game's mix, its peaks limited.
        public static float GainDb = 8f;
        /// Seconds: a skipped cutscene going to black; the house's sound going down under one / coming
        /// back after the opening (as the street comes up).
        public static float SkipFade = 0.6f, WorldDown = 1.0f, WorldUp = 2.2f;

        public static Cutscene Current { get; private set; }
        /// A cutscene has the screen (being prepared, playing, or going to black after a skip).
        public static bool Playing => Current && Current.playing;

        public string Id { get; private set; }
        /// "prepared", "waiting", "playing", "skipped", "done", "failed" (tests).
        public string Stage { get; private set; } = "preparing";
        /// Over: played, skipped or failed -- the game goes on.
        public bool Done { get; private set; }
        public bool WasSkipped { get; private set; }
        public double Seconds => vp ? vp.time : 0;
        public long FrameShown => vp ? vp.frame : -1;
        public double Length => clip ? clip.length : 0;
        /// Its sound's loudest sample so far, after the gain and limiter (tests: it was heard).
        public float Heard => gain ? gain.Peak : 0f;

        VideoClip clip;
        VideoPlayer vp;
        AudioSource src;
        CutsceneGain gain;
        RenderTexture rt;
        bool playing, skip;
        float picture = 1f;   // the picture's brightness (a skip takes it down)

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Init() { Skip = false; Current = null; }

        static bool Off()
        {
            if (Skip || !Application.isPlaying) return true;
            foreach (var a in System.Environment.GetCommandLineArgs()) if (a == "-tourCapture" || a == "-noCutscenes") return true;
            return false;
        }

        /// Loads `id` and starts preparing it (the first frame decoded, the sound ready) so it can
        /// start at once later; null when cutscenes are off or the clip is missing.
        public static Cutscene Prepare(string id)
        {
            if (Off()) return null;
            var clip = Resources.Load<VideoClip>("Cutscenes/" + id);
            if (!clip) { Debug.LogWarning($"[Cutscene] no Resources/Cutscenes/{id}.mp4: skipped"); return null; }
            var go = new GameObject("Cutscene " + id);
            var c = go.AddComponent<Cutscene>();
            c.Build(id, clip);
            return c;
        }

        void Build(string id, VideoClip c)
        {
            Id = id; clip = c;
            rt = new RenderTexture((int)c.width, (int)c.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { name = "Cutscene " + id };
            src = gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false; src.loop = false; src.spatialBlend = 0f; src.priority = 0;
            src.ignoreListenerVolume = true;   // the house's sound goes down under it, not it
            src.ignoreListenerPause = true;
            src.bypassReverbZones = true;
            src.volume = GameVolume.Master;   // (it ignores the listener: the visitor's volume, here)
            gain = gameObject.AddComponent<CutsceneGain>();   // (after the source: its filter)
            gain.Gain = Mathf.Pow(10f, GainDb / 20f);
            vp = gameObject.AddComponent<VideoPlayer>();
            vp.playOnAwake = false; vp.isLooping = false; vp.waitForFirstFrame = true; vp.skipOnDrop = true;
            vp.renderMode = VideoRenderMode.RenderTexture; vp.targetTexture = rt;
            vp.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
            vp.clip = c;
            if (c.audioTrackCount > 0)
            {
                vp.audioOutputMode = VideoAudioOutputMode.AudioSource;
                vp.controlledAudioTrackCount = 1;
                vp.EnableAudioTrack(0, true);
                vp.SetTargetAudioSource(0, src);
            }
            else vp.audioOutputMode = VideoAudioOutputMode.None;
            vp.loopPointReached += _ => ended = true;
            vp.errorReceived += (_, msg) => { Debug.LogWarning($"[Cutscene] {Id}: {msg}"); failed = true; };
            vp.Prepare();
            Stage = "prepared";
        }

        bool ended, failed;
        Coroutine down;

        /// Plays it over black. `restoreWorld`: the house's sound comes back up after it (the
        /// opening); else it stays down (the closing: the visit is over). Done when it has finished
        /// (or was skipped, or wouldn't play); the object then removes itself.
        public void Play(bool restoreWorld)
        {
            if (playing || Done) return;
            Current = this;
            playing = true;
            StartCoroutine(Run(restoreWorld));
        }

        IEnumerator Run(bool restoreWorld)
        {
            Stage = "waiting";
            down = StartCoroutine(Listener(0f, WorldDown));   // the rain and the score step back
            for (float t = 0f; !vp.isPrepared && !failed && t < 6f; t += Time.unscaledDeltaTime) yield return null;
            if (!vp.isPrepared || failed)
            {
                Debug.LogWarning($"[Cutscene] {Id} wouldn't play: skipped");
                Stage = "failed";
                yield return Finish(restoreWorld);
                yield break;
            }
            vp.Play();
            Stage = "playing";
            Debug.Log($"[Cutscene] {Id} ({clip.length:0.0} s)");
            float limit = (float)clip.length + 6f;
            for (float t = 0f; !ended && !skip && !failed && t < limit; t += Time.unscaledDeltaTime)
            {
                // the developer's pause (Space) holds it too
                if (DevPause.Paused && vp.isPlaying) vp.Pause();
                else if (!DevPause.Paused && vp.isPaused) vp.Play();
                yield return null;
            }
            if (skip && !ended)
            {
                // the operator skipped: down to black, its sound with it
                WasSkipped = true; Stage = "skipped";
                Debug.Log($"[Cutscene] {Id} skipped at {vp.time:0.0} s");
                float vol = src.volume;
                for (float t = 0f; t < SkipFade; t += Time.unscaledDeltaTime)
                {
                    float k = 1f - Mathf.SmoothStep(0f, 1f, t / SkipFade);
                    picture = k; src.volume = vol * k;
                    yield return null;
                }
            }
            picture = 0f;
            vp.Stop();
            yield return Finish(restoreWorld);
        }

        IEnumerator Finish(bool restoreWorld)
        {
            if (Stage != "failed") Stage = "done";
            playing = false;   // the game goes on (its own black under it)
            Done = true;
            if (down != null) StopCoroutine(down);
            if (restoreWorld) yield return Listener(GameVolume.Master, WorldUp);
            Destroy(gameObject);
        }

        // the house's sound (everything but this) to `to` over `seconds`
        static IEnumerator Listener(float to, float seconds)
        {
            float from = AudioListener.volume;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                AudioListener.volume = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / seconds));
                yield return null;
            }
            AudioListener.volume = to;
        }

        /// The visitor's volume changed (GameVolume) while this one is set up or playing.
        public void Rescale(float was, float now) { if (src) src.volume = was > 0.0001f ? Mathf.Clamp01(src.volume * now / was) : now; }

        /// As Enter does: to black and on.
        public void Next() { if (playing) skip = true; }

        void Update()
        {
            if (!playing || Stage != "playing" || vp.time < 0.4) return;   // (not the press that started it)
            if (SkipKey.Take()) skip = true;   // Enter only (user, 2026-12-03; Esc and a click were skips too)
        }

        void OnGUI()
        {
            GUI.depth = -1000;   // over every other HUD and the canvases
            if (!playing || Event.current.type != EventType.Repaint) return;
            var full = new Rect(0, 0, Screen.width, Screen.height);
            var was = GUI.color;
            GUI.color = Color.black;
            GUI.DrawTexture(full, Texture2D.whiteTexture);
            if (Stage != "waiting" && vp.frame >= 0)
            {
                GUI.color = new Color(picture, picture, picture, 1f);
                GUI.DrawTexture(full, rt, ScaleMode.ScaleToFit, false);
            }
            GUI.color = was;
            // "Press Enter to skip" (user, 2026-12-03: "while cutscene will be playing it will be written
            // in small"), bottom right, for a mouse guest and the developer (DevPause.SeesKeys); gone with a skip
            if (Stage == "playing" && !skip && DevPause.SeesKeys)
            {
                float k = Screen.height / 1080f;
                hintStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.LowerRight, fontStyle = FontStyle.Italic };
                hintStyle.fontSize = Mathf.RoundToInt(22 * k);
                GuiText.Shadowed(new Rect(0, 0, Screen.width - 32 * k, Screen.height - 26 * k), SkipHint, hintStyle,
                    new Color(0.93f, 0.89f, 0.8f, 0.7f), new Color(0, 0, 0, 0.7f));
            }
        }

        public const string SkipHint = "Press Enter to skip";
        GUIStyle hintStyle;

        void OnDestroy()
        {
            if (Current == this) Current = null;
            if (rt) { rt.Release(); Destroy(rt); }
        }
    }
}
