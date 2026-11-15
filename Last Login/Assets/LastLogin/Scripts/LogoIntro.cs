using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.Video;

namespace LastLogin
{
    /// The logos before the title (user, 2026-11-13: "add these to the start of the game tastefully.
    /// It's a CRT display monitor that we are using, hence the retro style"): the studio's
    /// (IlluminatiGames) then the game's motion logo (LogoReel). Done the way a tube TV does it:
    /// black, then the set comes on -- a bright line across the middle that opens into the
    /// picture -- the first logo plays, eases down into black, and the game's logo comes up out
    /// of it and stays, settled, as the title, START under it (user, 2026-11-13: "integrate 4 and
    /// 5"; a channel change of rolling static between them was "too strong"). The rain outside is
    /// held back until the title is up.
    /// The videos are 4:3 (the booth's 1024 x 768 CRT): on a 16:9 screen they stand in the middle
    /// with black either side. Silent; the set coming on is the SFX library's switch and a faint glitch.
    /// Enter, Esc or a click skips to the next (the operator's; a visitor just watches).
    /// Built by StartScreen over its title; not with `Skip` (tests) or when there's no reel.
    public class LogoIntro : MonoBehaviour
    {
        public static bool Skip;
        public static LogoIntro Instance { get; private set; }
        /// The logos are on (the title waits under them).
        public static bool Playing => Instance && Instance.playing;
        /// The game's logo, settled, is up as the title (START goes under it).
        public static bool TitleUp => Instance && !Instance.playing && Instance.HoldsTitle;

        /// Seconds: black before the set comes on, its coming on, the first logo easing to black,
        /// the black between, the title's lettering coming up (only if there's no logo to hold).
        public static float Lead = 0.6f, PowerOn = 0.55f, Change = 1.1f, Gap = 0.3f, TitleIn = 1.2f;
        /// Where the game's logo has settled (6.25-8.25 s in its video only the grain moves; after,
        /// it fades to black): it stops there and stays, as the title.
        public static double HoldAt = 7.0;
        /// A live grain over the held title (alpha), and how fine. Off (user, 2026-11-13: less static,
        /// the title like the logo playing): any at all lifted its black well above the calmed
        /// video's -- the UI blends in linear, so a little grey on black reads bright.
        public static float Grain = 0f, GrainTiles = 4f;
        /// The game's logo has static baked in: it's calmed (Resources/LogoDenoise.shader, edge-
        /// preserving) while it plays and on its held frame alike. 0 off .. 1 full.
        public static float Denoise = 1f;
        Material calm;

        /// The settled logo is the title.
        public bool HoldsTitle { get; private set; }

        /// Where it is: "lead", "on", "logo 1", "change", "logo 2", "title", "done" (tests, previews).
        public string Stage { get; private set; } = "lead";
        /// Logos that have started.
        public int Started { get; private set; }

        bool playing, skip;
        VideoClip[] clips;
        VideoPlayer[] players;
        RenderTexture[] targets;
        RectTransform root, frame;
        RawImage screen, noise;
        Image glow;
        CanvasGroup group;
        Texture2D noiseTex;
        Color32[] noisePx;
        readonly System.Random rnd = new System.Random(7);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Init() { Skip = false; Instance = null; }

        /// Puts the logos over `parent` (the title) and plays them; false if there's nothing to play.
        public static bool Run(RectTransform parent)
        {
            if (Skip || !Application.isPlaying) return false;
            foreach (var a in System.Environment.GetCommandLineArgs()) if (a == "-tourCapture" || a == "-noLogos") return false;
            var clips = LogoReel.Load();
            if (clips == null || clips.Length == 0) return false;
            var go = new GameObject("Logos", typeof(RectTransform));
            go.layer = 5;
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            rt.SetAsFirstSibling();   // under the title's buttons (the black is the title's own)
            var intro = go.AddComponent<LogoIntro>();
            intro.clips = clips; intro.root = rt;
            intro.Build();
            intro.StartCoroutine(intro.Play());
            return true;
        }

        void Awake() { Instance = this; playing = true; RainFX.Duck = 0f; }

        /// The title going (START pressed): the held logo fades with it (`a` 1..0); 0 removes it.
        public void Fade(float a)
        {
            group.alpha = a;
            if (score) { if (scoreVolume < 0f) scoreVolume = score.volume; score.volume = scoreVolume * a; }   // its sound goes with it
            if (a <= 0f) { Stage = "done"; HoldsTitle = false; Destroy(gameObject); }
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            RainFX.Duck = 1f;
            if (targets != null) foreach (var t in targets) if (t) { t.Release(); Destroy(t); }
            if (noiseTex) Destroy(noiseTex);
            if (calm) Destroy(calm);
        }

        void Build()
        {
            group = root.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false; group.interactable = false;
            var black = root.gameObject.AddComponent<Image>();
            black.color = Color.black; black.raycastTarget = false;

            // the picture: 4:3, as tall as the screen allows
            frame = Child("Picture", root);
            var fit = frame.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent; fit.aspectRatio = 4f / 3f;
            screen = frame.gameObject.AddComponent<RawImage>();
            screen.raycastTarget = false; screen.color = Color.black;

            // static over it (the channel change)
            var n = Child("Static", frame);
            noise = n.gameObject.AddComponent<RawImage>();
            noise.raycastTarget = false;
            noiseTex = new Texture2D(192, 144, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
            noisePx = new Color32[192 * 144];
            noise.texture = noiseTex;
            noise.color = new Color(1, 1, 1, 0);

            // the tube coming on: the picture squeezed to a line of light, a wash over it as it opens
            glow = Child("Glow", frame).gameObject.AddComponent<Image>();
            glow.raycastTarget = false; glow.color = new Color(0.86f, 0.9f, 1f, 0f);

            players = new VideoPlayer[clips.Length];
            targets = new RenderTexture[clips.Length];
            for (int i = 0; i < clips.Length; i++)
            {
                var c = clips[i];
                targets[i] = new RenderTexture((int)c.width, (int)c.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { name = "Logo " + (i + 1) };
                var vgo = new GameObject("Logo player " + (i + 1));
                vgo.transform.SetParent(transform, false);
                var vp = vgo.AddComponent<VideoPlayer>();
                vp.playOnAwake = false; vp.isLooping = false; vp.waitForFirstFrame = true; vp.skipOnDrop = true;
                vp.renderMode = VideoRenderMode.RenderTexture; vp.targetTexture = targets[i];
                vp.audioOutputMode = VideoAudioOutputMode.None;
                vp.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
                vp.clip = c;
                vp.Prepare();
                players[i] = vp;
            }
        }

        static RectTransform Child(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            var r = go.GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
            return r;
        }

        /// Straight in (user, 2026-11-15: "if there are no tobii eye tracker connected directly go to
        /// the Illuminati games logo animation, skip everything before it"): no black lead and no
        /// set coming on -- the first logo starts as soon as its video is ready. StartScreen sets it
        /// when there's no tracker (not with -noTobii or in tests, which keep the sequence as it was).
        public static bool Direct;

        IEnumerator Play()
        {
            Stage = "lead";
            float lead = Direct ? 0f : Lead;
            for (float t = 0f; t < lead || (!players[0].isPrepared && t < lead + 4f); t += Time.unscaledDeltaTime) yield return null;
            int shown = -1;
            for (int i = 0; i < players.Length; i++)
            {
                var vp = players[i];
                for (float t = 0f; !vp.isPrepared && t < 4f; t += Time.unscaledDeltaTime) yield return null;
                if (!vp.isPrepared) { Debug.LogWarning($"[LogoIntro] {clips[i].name} wouldn't prepare: skipped"); continue; }
                bool ended = false;
                vp.loopPointReached += _ => ended = true;
                Started++;
                skip = false;
                StartCoroutine(Score(i));   // its sound, in step with the picture
                if (shown < 0 && Direct)
                {
                    vp.Play();
                    screen.texture = targets[i]; screen.color = Color.white; Calm(i);
                    frame.localScale = Vector3.one; glow.color = new Color(1, 1, 1, 0);
                }
                else if (shown < 0) { vp.Play(); yield return TurnOn(i); }
                else yield return FadeBetween(shown, i);
                shown = i;
                Stage = "logo " + (i + 1);
                bool last = i + 1 >= players.Length;
                float limit = (float)clips[i].length + 3f;
                for (float t = 0f; !ended && !skip && t < limit && !(last && vp.time >= HoldAt); t += Time.unscaledDeltaTime) yield return null;
                if (last && !ended && vp.time < HoldAt)
                {
                    // skipped before the logo had settled: straight to its settled frame
                    vp.time = HoldAt;
                    for (float t = 0f; t < 0.5f && vp.time < HoldAt - 0.05; t += Time.unscaledDeltaTime) yield return null;
                    yield return null; yield return null;
                }
                if (last) vp.Pause();
                HoldsTitle = last && !ended;   // the game's logo, settled, stays: it is the title
            }
            RainFX.Duck = 1f;   // the rain comes back with the title
            Stage = "title";
            playing = false;
            if (!HoldsTitle)
            {
                // nothing to hold (a logo wouldn't play): the title's own lettering comes up out of the black
                for (float t = 0f; t < TitleIn; t += Time.unscaledDeltaTime)
                {
                    group.alpha = 1f - Mathf.SmoothStep(0f, 1f, t / TitleIn);
                    yield return null;
                }
                Stage = "done";
                Destroy(gameObject);
            }
        }

        /// The set comes on: a line of light across the middle, opening up into the picture.
        IEnumerator TurnOn(int i)
        {
            Stage = "on";
            screen.texture = targets[i]; screen.color = Color.white;
            Calm(i);
            Sfx.Play("switch", null, 1f, 0.75f);
            Sfx.Play("glitch", null, 0.18f, 0.6f, 0.08f);   // the tube's crackle as it charges
            const float Line = 0.14f;
            for (float t = 0f; t < PowerOn; t += Time.unscaledDeltaTime)
            {
                if (t < Line)
                {
                    float k = t / Line;
                    frame.localScale = new Vector3(Mathf.Lerp(0.15f, 1f, Mathf.SmoothStep(0f, 1f, k)), 0.004f, 1f);
                    glow.color = new Color(0.86f, 0.9f, 1f, 0.95f * Mathf.SmoothStep(0f, 1f, k * 1.5f));
                }
                else
                {
                    float k = (t - Line) / (PowerOn - Line);
                    float e = 1f - (1f - k) * (1f - k) * (1f - k);   // fast, then settling
                    frame.localScale = new Vector3(1f, Mathf.Lerp(0.004f, 1f, e), 1f);
                    glow.color = new Color(0.86f, 0.9f, 1f, 0.95f * (1f - Mathf.Clamp01(k * 1.6f)));
                }
                yield return null;
            }
            frame.localScale = Vector3.one;
            glow.color = new Color(1, 1, 1, 0);
        }

        /// From one logo to the next, gently (user, 2026-11-13: the channel change was too strong):
        /// the first eases down into black, a breath of black, and the next comes up out of it (it
        /// begins in black itself).
        IEnumerator FadeBetween(int from, int to)
        {
            Stage = "change";
            for (float t = 0f; t < Change; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / Change);
                screen.color = new Color(1f - k, 1f - k, 1f - k, 1f);
                yield return null;
            }
            screen.color = Color.black;
            players[from].Stop();
            players[to].Play();
            screen.texture = targets[to];
            Calm(to);
            for (float t = 0f; t < Gap; t += Time.unscaledDeltaTime) yield return null;
            screen.color = Color.white;
        }

        /// The sound composed for a logo (Sfx id; Tools/logo_audio.py), or null.
        static string ScoreFor(VideoClip c) => c.name.Contains("Illuminati") ? "logo_illuminati"
                                             : c.name.Contains("LastLogin") ? "logo_lastlogin" : null;

        /// Seconds the logo's sound is from its picture now (tests; 0 none playing).
        public float ScoreDrift { get; private set; }
        AudioSource score;
        float scoreVolume = -1f;
        bool hitch;
        /// The sound and the video keep the same rate (measured: no drift over the logo), but where
        /// the sound starts against the video varies run to run (-50..-3 ms): it's measured from
        /// AlignFrom and taken out once at AlignAt (video s), under the soft pad, before the first
        /// hit. After that only a stall past ResyncAfter is put right.
        public static float AlignFrom = 0.25f, AlignAt = 0.75f, ResyncAfter = 0.25f;

        // a logo's sound: started on its first frame at the video's own time, lined up on it once
        // early (AlignAt), the video clock the master, faded off with the picture if skipped. Its tail runs on
        // under the fade to black (the cue is cut to the logo plus that fade).
        IEnumerator Score(int i)
        {
            string id = ScoreFor(clips[i]);
            if (id == null) yield break;
            var vp = players[i];
            for (float t = 0f; (!vp.isPlaying || vp.frame < 0) && t < 6f; t += Time.unscaledDeltaTime) yield return null;
            if (!vp.isPlaying) yield break;
            if (score) Sfx.Stop(score, 0.2f);
            score = Sfx.PlayOn(gameObject, id, false, 1f, 0f, (float)vp.time + ScoreTarget);
            if (!score) yield break;
            var mine = score;
            float pictureEnd = (float)clips[i].length;
            bool last = i + 1 >= players.Length, jumped = false;
            var early = new System.Collections.Generic.List<float>();
            bool aligned = false;
            while (mine && mine.isPlaying)
            {
                // skipped: it goes down with the picture's fade to black
                if (skip && Started == i + 1)
                {
                    // the studio's: down with the picture's fade. The game's: on to its settled part,
                    // as the picture jumps to its settled frame (the hum under the title)
                    if (!last) { Sfx.Stop(mine, Change); yield break; }
                    if (!jumped) { jumped = true; if (mine.time < HoldAt + ScoreTarget) mine.time = (float)HoldAt + ScoreTarget - 0.12f; }
                }
                if (vp.isPlaying)
                {
                    ScoreDrift = (float)(mine.time - vp.time) - ScoreTarget;
                    // lined up once, early, under the soft pad (before the eye's snap at 1.35 s): where
                    // the sound starts against the video varies by tens of ms run to run
                    if (!aligned && vp.time > (last ? 0.12f : AlignFrom)) early.Add(ScoreDrift);
                    if (!aligned && vp.time > (last ? 0.45f : AlignAt))   // (the game's: before its cursor's tick at 0.50)
                    {
                        aligned = true;
                        if (early.Count > 3)
                        {
                            early.Sort();
                            float off = early[early.Count / 2];
                            if (Mathf.Abs(off) > 0.012f) mine.time -= off;
                            ScoreOffset = off;
                        }
                    }
                    // later, only a real hiccup is put right (a jump in the sound is worse than a few ms)
                    else if (aligned && Mathf.Abs(ScoreDrift) > ResyncAfter && !hitch) { hitch = true; mine.time = (float)vp.time + ScoreTarget; }
                    else if (Mathf.Abs(ScoreDrift) < ResyncAfter * 0.5f) hitch = false;
                }
                else if (last && vp.isPaused) { }   // the game's logo held as the title: its sound plays on, under it
                else if (mine.time < pictureEnd - 0.1f) { Sfx.Stop(mine, 0.3f); yield break; }   // the picture stopped early
                yield return null;
            }
        }

        /// How far ahead of VideoPlayer.time AudioSource.time should run for the two to be seen and
        /// heard together: the sound card's output latency (AudioSource.time is what's sent, heard a
        /// buffer later) less a frame (the picture is on screen a frame after its time).
        static float ScoreTarget
        {
            get
            {
                AudioSettings.GetDSPBufferSize(out int len, out int count);
                int rate = AudioSettings.outputSampleRate > 0 ? AudioSettings.outputSampleRate : 48000;
                return Mathf.Clamp(len * Mathf.Max(count, 1) / (float)rate - 1f / 60f, 0f, 0.12f);
            }
        }

        /// The offset measured and taken out at AlignAt (tests).
        public float ScoreOffset { get; private set; }

        // the game's logo (its static calmed) or the studio's as it is
        void Calm(int i)
        {
            // (only the first cut had static baked in: the revised "clean" one has none to calm)
            bool game = clips[i].name.Contains("LastLogin") && !clips[i].name.Contains("clean");
            if (game && Denoise > 0f && !calm)
            {
                var sh = Resources.Load<Shader>("LogoDenoise");
                if (sh && sh.isSupported) calm = new Material(sh) { name = "Logo calm" };
                else Debug.LogWarning("[LogoIntro] no LogoDenoise shader: the logo's static stays");
            }
            if (calm) calm.SetFloat("_Strength", Denoise);
            screen.material = game && calm ? calm : null;
        }

        // a fresh frame of static: grey snow, a few brighter streaks
        void Snow(bool streaks = true)
        {
            int w = noiseTex.width, h = noiseTex.height;
            for (int y = 0; y < h; y++)
            {
                byte line = (byte)(streaks && rnd.NextDouble() < 0.04 ? 60 : 0);
                for (int x = 0; x < w; x++)
                {
                    byte v = (byte)Mathf.Min(255, rnd.Next(0, 200) + line);
                    noisePx[y * w + x] = new Color32(v, v, v, 255);
                }
            }
            noiseTex.SetPixels32(noisePx);
            noiseTex.Apply(false);
        }

        float grainT;

        void Update()
        {
            if (HoldsTitle && !playing)
            {
                if (Grain <= 0f) return;   // (off: the held frame, calmed, matches the logo playing)
                // the held frame would be dead still: a faint grain keeps the tube alive
                grainT += Time.unscaledDeltaTime;
                if (grainT >= 1f / 24f)
                {
                    grainT = 0f; Snow(false);
                    noise.uvRect = new Rect((float)rnd.NextDouble(), (float)rnd.NextDouble(), GrainTiles, GrainTiles);
                }
                noise.color = new Color(1, 1, 1, Grain);
                return;
            }
            if (!playing || Stage == "title") return;
            var kb = Keyboard.current; var ms = Mouse.current;
            bool pressed = (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame))
                           || (ms != null && ms.leftButton.wasPressedThisFrame) || DevPause.NextKey;
            if (pressed) skip = true;
        }

        /// To the next logo (or the title) now, as Enter does.
        public void Next() => skip = true;
    }
}
