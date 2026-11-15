using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LastLogin
{
    /// The game's sound.
    ///
    /// Two libraries, one player:
    ///  - **The sound pack** (user, 2026-11-14: "give this refined version of the game the same sound
    ///    design, cue for cue"): the original build's mastered cues in `Resources/SfxPack/<id>.wav`
    ///    (`<id>_1`, `<id>_2` ... are variants of one cue: a random one, never the same twice
    ///    running), already levelled by loudness under the dialogue -- so the volumes given here are
    ///    the mix, nothing normalises or boosts them, and they're clamped to 1. Played with `Cue` /
    ///    `CueAt` / `CueLater` / `CueFollowing` / `Burst` / `StartLoop`; the house's own sound
    ///    (beds, score, doors, wiring, Ren's machine) is `SfxScene`, made for every scene.
    ///  - **The 2026-11-13 library** (`Resources/Sfx/<id>`, `Tools/sfx_prepare.py`), still used where
    ///    the pack has nothing: the logos' scores, the tube switching on before them, Ren's failing
    ///    machine (its drive's clicks and clunk, the arc). Played with `Play` / `PlayOneOf` /
    ///    `PlayOn`, each clip's level in `Level`. (Its other clips -- rain_wind, door_open, switch,
    ///    typing, task_done, ... -- are no longer played; the files are kept.)
    ///
    /// Mixing rules (the user's, kept from the pack): comfortable, never harsh -- the frightening
    /// beats stay under the dialogue; the beds and the score dip to 0.7 while a line or a thought is
    /// spoken, and to 0.5 / 0.55 while the player focuses on something usable (a gaze dwell running
    /// on it: `Focus`, eased by SfxScene); a soft tick only when a gaze dwell completes (`Confirm`);
    /// the chime only at the four milestones (GuidedTour).
    ///
    /// It needs nothing in the scene: it starts itself (play mode only) and lives across scene
    /// reloads (the room keys, RESTART). This project enters play mode without a domain or scene
    /// reload (Editor Settings > Enter Play Mode Options), so pressing Play raises no sceneLoaded:
    /// the scene's sound and the player's footsteps are made from AfterSceneLoad as well, and the
    /// listener's pause and volume (statics that survive) are reset on boot. DevPause pauses it all
    /// through `AudioListener.pause`; the confirm tick ignores that (the pause menu's buttons).
    public class Sfx : MonoBehaviour
    {
        /// All effects; the beds under them (rain, room tone, hums); the score -- for a settings page.
        public static float Volume = 1f, AmbienceVolume = 1f, MusicVolume = 1f;

        /// The 2026-11-13 library's levels (0..1) before `Volume` and the caller's own scale.
        public static readonly Dictionary<string, float> Level = new Dictionary<string, float>
        {
            { "rain_wind", 0.55f },         // RainFX's rain, only if the pack's beds are missing
            { "switch", 0.6f },             // LogoIntro: the tube switching on
            { "glitch", 0.55f },            // LogoIntro: its crackle as it charges
            { "disk_click", 0.55f },        // Ren's PC failing (Computer): the drive's seeks
            { "disk_clunk", 0.6f },         // its heads parking
            { "arc", 0.5f },                // an arc inside the monitor
            { "logo_illuminati", 0.9f },   // the studio logo's sound (Tools/logo_audio.py; LogoIntro)
            { "logo_lastlogin", 0.9f },    // the game logo's (Tools/logo_audio_lastlogin.py), on into the title
        };

        /// How far the beds and the score dip while a line is spoken.
        const float Duck = 0.7f;

        /// The player is focusing on something they can use (a gaze dwell running on it), 0..1,
        /// eased by SfxScene: the beds and the score step back while they do, and come back after.
        public static float Focus;
        const float FocusDuckBeds = 0.5f, FocusDuckMusic = 0.45f;

        static Sfx instance;
        public static Sfx Instance => instance;
        static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        static readonly Dictionary<string, AudioClip[]> sets = new Dictionary<string, AudioClip[]>();
        static readonly Dictionary<string, AudioClip[]> cues = new Dictionary<string, AudioClip[]>();
        static readonly Dictionary<string, int> lastPick = new Dictionary<string, int>();
        static readonly HashSet<string> warned = new HashSet<string>();
        readonly List<AudioSource> pool = new List<AudioSource>();
        readonly List<Loop> loops = new List<Loop>();
        AudioSource ui;
        float duck = 1f;

        /// The ids played so far this session, in order (tests): library ids and pack cue ids.
        public static readonly List<string> Played = new List<string>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            // no domain or scene reload: statics and the listener's state survive from the last
            // session -- a session stopped while paused, or in the end's fade, left the game silent
            if (!DevPause.Paused) AudioListener.pause = false;
            AudioListener.volume = 1f;
            Volume = 1f; Focus = 0f;
            Played.Clear();
            if (instance) return;
            var go = new GameObject("Sfx");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<Sfx>();
        }

        /// The scene that's open when Play is pressed (no scene reload: no sceneLoaded for it).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void SceneSound()
        {
            if (instance) instance.EnsureScene();
        }

        void Awake()
        {
            if (instance && instance != this) { Destroy(gameObject); return; }
            instance = this;
            ui = gameObject.AddComponent<AudioSource>();
            ui.playOnAwake = false; ui.spatialBlend = 0f;
            ui.ignoreListenerPause = true;   // the pause menu's ticks, with the game paused
            SceneManager.sceneLoaded -= OnLoaded;
            SceneManager.sceneLoaded += OnLoaded;
        }

        void OnLoaded(Scene s, LoadSceneMode m)
        {
            if (instance != this || m != LoadSceneMode.Single) return;
            StopLoops();
            EnsureScene();
        }

        /// The house's own sound (SfxScene) and her footsteps, once per scene.
        void EnsureScene()
        {
            if (!FindAnyObjectByType<SfxScene>()) new GameObject("Sfx scene").AddComponent<SfxScene>();
            foreach (var pc in FindObjectsByType<PlayerController>(FindObjectsSortMode.None))
                if (!pc.GetComponent<Footsteps>()) pc.gameObject.AddComponent<Footsteps>();
        }

        void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnLoaded;
            if (instance == this) instance = null;
        }

        // ------------------------------------------------------------------ the 2026-11-13 library

        static float LevelOf(string id) => Level.TryGetValue(id, out var l) ? l : 0.6f;

        /// The clip `id` (Resources/Sfx/<id>), or null (warned once).
        public static AudioClip Clip(string id)
        {
            if (clips.TryGetValue(id, out var c) && c) return c;
            c = Resources.Load<AudioClip>("Sfx/" + id);
            if (!c && warned.Add(id)) Debug.LogWarning($"[Sfx] no clip Resources/Sfx/{id}: silent");
            clips[id] = c;
            return c;
        }

        /// The numbered set `<id>_1`, `<id>_2`, ... (the drive's clicks).
        public static AudioClip[] Set(string id)
        {
            if (sets.TryGetValue(id, out var s) && s.Length > 0) return s;
            var list = new List<AudioClip>();
            for (int i = 1; i < 32; i++)
            {
                var c = Resources.Load<AudioClip>($"Sfx/{id}_{i}");
                if (!c) break;
                list.Add(c);
            }
            if (list.Count == 0 && warned.Add(id)) Debug.LogWarning($"[Sfx] no clips Resources/Sfx/{id}_N: silent");
            return sets[id] = list.ToArray();
        }

        /// Plays `id` once: in the head (`at` null) or from a point in the house. `delay` seconds
        /// later if given. Returns the source (null: nothing played).
        public static AudioSource Play(string id, Vector3? at = null, float volume = 1f, float pitch = 1f, float delay = 0f)
        {
            if (!Application.isPlaying || !instance) return null;
            var clip = Clip(id);
            if (!clip) return null;
            Played.Add(id);
            var s = instance.Fire(clip, at, LevelOf(id) * volume, pitch, delay);
            Shape(s, at.HasValue);
            Heard?.Invoke(clip.name, s.volume, at, "one-shot");
            return s;
        }

        /// Plays one of the set `id` (not the one before), a little varied.
        public static AudioSource PlayOneOf(string id, Vector3? at, float volume, ref int last)
        {
            if (!Application.isPlaying || !instance) return null;
            var set = Set(id);
            if (set.Length == 0) return null;
            int i = Random.Range(0, set.Length);
            if (set.Length > 1 && i == last) i = (i + 1 + Random.Range(0, set.Length - 1)) % set.Length;
            last = i;
            Played.Add(id);
            var s = instance.Fire(set[i], at, LevelOf(id) * volume * Random.Range(0.85f, 1.05f), Random.Range(0.94f, 1.06f), 0f);
            Shape(s, at.HasValue);
            Heard?.Invoke(set[i].name, s.volume, at, "one-shot");
            return s;
        }

        // a sound from a place: mostly positioned, a share in the head (the rooms are small, and the
        // speakers in the booth are a pair in front of the visitor)
        static void Shape(AudioSource s, bool placed)
        {
            s.spatialBlend = placed ? 0.75f : 0f;
            s.rolloffMode = AudioRolloffMode.Logarithmic;
            s.minDistance = 1.5f; s.maxDistance = 30f;
            s.dopplerLevel = 0f;
        }

        /// A source of its own on `host` (it goes where the host goes, and with it when the scene
        /// is reloaded): a logo's score. `loop`: until stopped. `spatial` 0 in the head .. 1 all from
        /// the host. Returns null if there's nothing to play.
        public static AudioSource PlayOn(GameObject host, string id, bool loop = false, float volume = 1f, float spatial = 0.75f, float startAt = 0f)
        {
            if (!Application.isPlaying || !host) return null;
            var clip = Clip(id);
            if (!clip) return null;
            Played.Add(id);
            var go = new GameObject("Sfx " + id);
            go.transform.SetParent(host.transform, false);
            var src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            Shape(src, true);
            src.spatialBlend = spatial;
            src.clip = clip; src.loop = loop;
            src.volume = Mathf.Clamp01(LevelOf(id) * volume * Volume);
            src.time = Mathf.Clamp(startAt, 0f, clip.length - 0.05f);
            src.Play();
            if (!loop) Destroy(go, clip.length + 0.5f);
            Heard?.Invoke(clip.name, src.volume, host.transform.position, loop ? "loop" : "one-shot");
            return src;
        }

        /// Fades a source out over `seconds` and removes it (a PlayOn one) or stops it (pooled).
        public static void Stop(AudioSource src, float seconds = 0.15f)
        {
            if (!src) return;
            if (!instance || seconds <= 0f || !Application.isPlaying) { Release(src); return; }
            instance.StartCoroutine(instance.FadeOut(src, seconds));
        }

        IEnumerator FadeOut(AudioSource src, float seconds)
        {
            float from = src ? src.volume : 0f;
            for (float t = 0; t < seconds && src; t += Time.unscaledDeltaTime)
            {
                if (!AudioListener.pause) src.volume = from * (1f - t / seconds);
                yield return null;
            }
            Release(src);
        }

        static void Release(AudioSource src)
        {
            if (!src) return;
            src.Stop();
            if (instance && instance.pool.Contains(src)) return;
            Destroy(src.gameObject);
        }

        // ------------------------------------------------------------------ the pack's cues

        /// Every variant of a pack cue (Resources/SfxPack/<id>, <id>_1, ...; empty if there is none).
        public static AudioClip[] Cues(string id)
        {
            if (cues.TryGetValue(id, out var have)) return have;
            var list = new List<AudioClip>();
            var first = Resources.Load<AudioClip>("SfxPack/" + id);
            if (first) list.Add(first);
            for (int i = 1; first && i < 32; i++)
            {
                var c = Resources.Load<AudioClip>($"SfxPack/{id}_{i}");
                if (!c) break;
                list.Add(c);
            }
            var arr = list.ToArray();
            cues[id] = arr;
            if (arr.Length == 0 && warned.Add("pack:" + id)) Debug.LogWarning($"[Sfx] no cue {id} (Resources/SfxPack/{id}): silent");
            return arr;
        }

        /// A variant of the cue, not the one played last.
        public static AudioClip CueClip(string id)
        {
            var all = Cues(id);
            if (all.Length == 0) return null;
            if (all.Length == 1) return all[0];
            lastPick.TryGetValue(id, out int last);
            int i = Random.Range(0, all.Length - 1);
            if (i >= last) i++;
            lastPick[id] = i;
            return all[i];
        }

        public static bool Has(string id) => Cues(id).Length > 0;

        /// Every sound as it starts (clip, volume, where, kind): AudioAudit's log. Sounds that play
        /// through their own sources (the voices, the cab door) report here too.
        public static event System.Action<string, float, Vector3?, string> Heard;
        public static void Report(string cue, float volume, Vector3? at, string kind) => Heard?.Invoke(cue, volume, at, kind);

        /// The loops sounding now and their levels, for the audit's per-second log.
        public static string DescribeLoops()
        {
            if (!instance) return "";
            var sb = new System.Text.StringBuilder();
            foreach (var l in instance.loops)
                if (l.src && l.Level > 0.005f) sb.Append(l.id).Append(':').Append(l.src.volume.ToString("0.00")).Append(' ');
            sb.Append("focus:").Append(Focus.ToString("0.00"));
            return sb.ToString();
        }

        /// A pack cue where the listener is (2D): her own hands, a panel on screen. `jitter` varies
        /// the pitch a little each time (+-), so repeats don't sound stamped.
        public static AudioSource Cue(string id, float volume = 1f, float pitch = 1f, float jitter = 0f)
            => instance && Application.isPlaying ? instance.FireCue(id, null, volume, pitch, jitter, 0f, 1f, 20f) : null;

        /// A pack cue from a point in the house (3D, full level within `near` metres).
        public static AudioSource CueAt(string id, Vector3 at, float volume = 1f, float pitch = 1f, float jitter = 0f, float near = 1.5f, float far = 25f, float blend = 0.9f)
            => instance && Application.isPlaying ? instance.FireCue(id, at, volume, pitch, jitter, blend, near, far) : null;

        /// After `delay` seconds (game time).
        public static void CueLater(string id, float delay, float volume = 1f, Vector3? at = null, float pitch = 1f)
        {
            if (instance && Application.isPlaying) instance.StartCoroutine(instance.Later(id, delay, volume, at, pitch));
        }

        IEnumerator Later(string id, float delay, float volume, Vector3? at, float pitch)
        {
            for (float t = 0; t < delay; t += Time.deltaTime) yield return null;
            if (at.HasValue) CueAt(id, at.Value, volume, pitch); else Cue(id, volume, pitch);
        }

        /// A one-shot that goes with something moving (the cab pulling away).
        public static Loop CueFollowing(string id, Transform follow, float volume, float near = 3f, float far = 60f)
            => StartLoop(id, volume, 0.02f, follow: follow, near: near, far: far, blend: 0.95f, loop: false);

        /// A loop heard for `seconds`, then let go (her laptop's disk reading his folder).
        public static void Burst(string id, float seconds, Vector3 at, float volume, float near = 1f, float far = 8f)
        {
            var l = StartLoop(id, volume, 0.15f, at, near: near, far: far);
            if (instance && l.src) instance.StartCoroutine(instance.LetGo(l, seconds));
        }

        IEnumerator LetGo(Loop l, float seconds)
        {
            for (float t = 0; t < seconds; t += Time.deltaTime) yield return null;
            l.Stop(0.4f);
        }

        AudioSource FireCue(string id, Vector3? at, float volume, float pitch, float jitter, float blend, float near, float far)
        {
            var clip = CueClip(id);
            if (!clip) return null;
            Played.Add(id);
            var s = Fire(clip, at, Mathf.Clamp01(volume), pitch * (1f + Random.Range(-jitter, jitter)), 0f);
            s.spatialBlend = at.HasValue ? blend : 0f;
            s.minDistance = near; s.maxDistance = far;
            s.rolloffMode = AudioRolloffMode.Logarithmic; s.dopplerLevel = 0f;
            Heard?.Invoke(clip.name, s.volume, at, "one-shot");
            return s;
        }

        AudioSource Fire(AudioClip clip, Vector3? at, float volume, float pitch, float delay)
        {
            AudioSource src = null;
            foreach (var s in pool) if (s && !s.isPlaying) { src = s; break; }
            if (!src)
            {
                if (pool.Count >= 32)
                {
                    // all busy: the one nearest its end makes way
                    src = pool[0]; float left = float.MaxValue;
                    foreach (var s in pool) { float l = s.clip ? s.clip.length - s.time : 0f; if (l < left) { left = l; src = s; } }
                }
                else
                {
                    var go = new GameObject("Sfx source");
                    go.transform.SetParent(transform, false);
                    src = go.AddComponent<AudioSource>();
                    src.playOnAwake = false;
                    pool.Add(src);
                }
            }
            src.Stop();
            src.transform.position = at ?? Vector3.zero;
            src.clip = clip; src.loop = false;
            src.volume = Mathf.Clamp01(volume * Volume); src.pitch = pitch;
            if (delay > 0f) src.PlayDelayed(delay); else src.Play();
            return src;
        }

        // ------------------------------------------------------------------ the items

        public enum ItemMove { Take, Keep, PutBack, IntoBag }

        /// An item in her hands: taken up, kept (into her bag), put back where it was, or slipped
        /// into the bag without the viewer (the torch). What it sounds like goes by what it is
        /// (the pack's rules: a note, a drawing, Dad's papers and his log are paper).
        public static void Item(Pickup p, ItemMove move)
        {
            if (!p || !instance) return;
            string id = p.id ?? "";
            bool photo = id.Contains("photo"), book = id.Contains("book"), headset = id == "headset", cable = id.Contains("cable"), torch = id == "torch";
            switch (move)
            {
                case ItemMove.Take:
                    if (photo) Cue("photo_pickup", 0.9f);
                    else if (book) Cue("book_open", 0.9f);
                    else if (headset) { Cue("photo_pickup", 0.8f, 0.85f); Cue("cable_handle", 0.4f, 0.9f); }
                    else if (cable) Cue("cable_handle", 0.85f);
                    else if (torch) Cue("bag_flap", 0.55f, 1f, 0.03f);   // out of her bag
                    else Cue("paper_pickup", 0.85f, 1f, 0.04f);
                    break;
                case ItemMove.Keep:
                    if (book) { Cue("book_close", 0.75f); CueLater("bag_stow", 0.25f, 0.6f); }
                    else Cue("bag_stow", 0.7f, 1f, 0.04f);
                    break;
                case ItemMove.PutBack:
                    if (photo) Cue("photo_putdown", 0.85f);
                    else if (book) Cue("book_close", 0.8f);
                    else if (headset) Cue("photo_putdown", 0.8f, 0.85f);
                    else if (cable) Cue("cable_handle", 0.6f, 0.95f);
                    else Cue("paper_pickup", 0.6f, 0.95f, 0.04f);
                    break;
                case ItemMove.IntoBag:
                    Cue("bag_flap", 0.55f, 1f, 0.03f);
                    break;
            }
        }

        /// An item taken up from the house (or out of her bag, from the tray).
        public static void Taken(Pickup p) => Item(p, ItemMove.Take);
        /// An item kept (into her bag) or closed from the tray.
        public static void Kept(Pickup p) => Item(p, ItemMove.Keep);
        /// An item put back where it was found.
        public static void PutBack(Pickup p) => Item(p, ItemMove.PutBack);

        /// The soft tick when a gaze dwell completes (the user's choice: on confirm only -- not on
        /// clicks, not inside the puzzles, which have their own sounds).
        public static void Confirm()
        {
            if (!instance || !Application.isPlaying) return;
            var c = CueClip("ui_confirm");
            if (!c) return;
            Played.Add("ui_confirm");
            instance.ui.PlayOneShot(c, Mathf.Clamp01(0.9f * Volume));
            Heard?.Invoke(c.name, 0.9f * Volume, null, "ui");
        }

        // ------------------------------------------------------------------ loops

        /// A looping layer (rain, a hum, the score), faded in and out. Follows `follow` if given,
        /// else sits at `at` (3D) or with the listener (2D, `at` null).
        public class Loop
        {
            public readonly string id;
            public AudioSource src;
            public Transform follow;
            public float target, speed = 1f;
            public bool ambience, music, stopping;
            internal float level;
            public Loop(string id) { this.id = id; }

            /// From where it is to `volume`, taking `seconds`.
            public void Fade(float volume, float seconds)
            {
                target = Mathf.Clamp01(volume);
                speed = seconds > 0f ? Mathf.Max(Mathf.Abs(target - level), 0.01f) / seconds : 1000f;
                stopping = false;
            }
            public void Stop(float seconds = 0.5f) { Fade(0f, seconds); stopping = true; }
            public bool Playing => src && src.isPlaying && !stopping;
            public float Level => level;
        }

        /// Starts a pack loop (silent, fading to `volume` over `fadeIn`) and returns its handle.
        public static Loop StartLoop(string id, float volume, float fadeIn = 0.5f, Vector3? at = null, Transform follow = null,
            bool ambience = false, float near = 1.5f, float far = 20f, float blend = 0.9f, float pitch = 1f, bool loop = true, bool music = false)
        {
            var l = new Loop(id) { follow = follow, ambience = ambience, music = music };
            if (!instance || !Application.isPlaying) return l;
            var clip = CueClip(id);
            if (!clip) return l;
            var go = new GameObject("Sfx loop " + id);
            go.transform.SetParent(instance.transform, false);
            if (at.HasValue) go.transform.position = at.Value;
            var s = go.AddComponent<AudioSource>();
            s.clip = clip; s.loop = loop; s.playOnAwake = false; s.volume = 0f; s.pitch = pitch;
            s.spatialBlend = at.HasValue || follow ? blend : 0f;
            s.minDistance = near; s.maxDistance = far; s.rolloffMode = AudioRolloffMode.Logarithmic; s.dopplerLevel = 0f;
            if (loop) s.time = Random.Range(0f, clip.length * 0.9f);   // not always from the top
            s.Play();
            l.src = s;
            l.Fade(volume, fadeIn);
            Played.Add(id);
            Heard?.Invoke(clip.name, volume, at, loop ? "loop" : "follow");
            instance.loops.Add(l);
            return l;
        }

        void StopLoops()
        {
            foreach (var l in loops) if (l.src) Destroy(l.src.gameObject);
            loops.Clear();
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            bool speaking = Voice.Speaking;
            duck = Mathf.MoveTowards(duck, speaking ? Duck : 1f, dt * (speaking ? 1.5f : 0.6f));
            for (int i = loops.Count - 1; i >= 0; i--)
            {
                var l = loops[i];
                if (!l.src) { loops.RemoveAt(i); continue; }
                if (AudioListener.pause) continue;
                l.level = Mathf.MoveTowards(l.level, l.target, dt * l.speed);
                float mix = l.music ? MusicVolume * duck * (1f - FocusDuckMusic * Focus)
                          : l.ambience ? AmbienceVolume * duck * (1f - FocusDuckBeds * Focus)
                          : 1f;
                l.src.volume = Mathf.Clamp01(l.level * mix * Volume);
                if (l.follow) l.src.transform.position = l.follow.position;
                if ((l.stopping && l.level <= 0f) || (!l.src.loop && !l.src.isPlaying)) { Destroy(l.src.gameObject); loops.RemoveAt(i); }
            }
        }

        // ------------------------------------------------------------------ cue names

        /// Every pack cue the game plays (the test checks each has a clip).
        public static readonly string[] Ids =
        {
            "amb_rain_out", "amb_rain_in", "amb_house", "amb_boiler",
            "taxi_door", "car_away", "paper_unfold", "paper_fold", "bag_flap", "bag_set_down", "bag_zip", "bag_stow",
            "step_wood", "step_soft", "step_stairs",
            "door_front_open", "door_creak_open", "door_creak_close", "door_latch", "fusebox_open", "fusebox_close",
            "torch_click", "torch_click_off", "breaker_on", "fuse_insert", "meter_tick", "spark", "bulb_hum", "elec_buzz", "elec_crackle",
            "pc_power_on", "pc_fan", "hdd_boot", "hdd_access",
            "crt_on", "crt_off", "crt_hum", "key", "key_far", "key_space",
            "photo_pickup", "photo_putdown", "glass_wipe", "paper_pickup", "book_open", "book_close", "cable_handle",
            "chair_sit", "chair_roll", "laptop_lid", "laptop_set_down", "plug_insert", "plug_bump",
            "ui_confirm", "chime_done",
            "music_calm", "music_uneasy", "music_dark", "music_tension", "music_resolve",
        };
    }
}
