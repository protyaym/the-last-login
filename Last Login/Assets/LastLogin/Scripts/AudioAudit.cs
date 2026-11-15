using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace LastLogin
{
    /// Records what the game actually sounds like over a whole playthrough, to check every beat
    /// has its sound (developers only; inert unless started with `-audioAudit <dir>`; ported from
    /// the sound pack, 2026-11-14). It plays the chapter itself (AuditPlayer: a scripted gaze does
    /// whatever the walk waits for, as a visitor would -- `-tourRoute B` for Route B) and writes into
    /// <dir>:
    ///   journey.wav   -- the listener's final mix, mono 16-bit (the speakers stay silent unless
    ///                    `-audioAuditAudible`)
    ///   events.tsv    -- every effect fired (time, beat, clip, volume, distance from the ear)
    ///   layers.tsv    -- each second: the beat, and every loop's level (rain, room tone, score...)
    /// then leaves play mode / quits. Analyse with Blender's Python:
    ///   python -I Tools/audio_audit.py <dir>   (numpy only)
    /// Run it from the editor (a GUI editor, not batch mode: the gaze needs a Game view):
    ///   Unity.exe -projectPath . -executeMethod LastLogin.Build.AudioAuditRun.Run -audioAudit <dir> [-tourRoute B]
    public class AudioAudit : MonoBehaviour
    {
        public static bool Active { get; private set; }
        /// The scripted run is over (AuditPlayer sets it): write up and quit.
        public static bool Done;

        static string dir;
        static bool audible;
        static readonly object gate = new object();
        static readonly List<float> pending = new List<float>(1 << 16);
        static int rate;

        FileStream wav;
        BinaryWriter wavOut;
        long frames;
        StreamWriter events, layers;
        float nextLayer, doneAt = -1f, started;
        GuidedTour tour;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Active) return;
            var args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "-audioAudit");
            if (i < 0) return;
            dir = i + 1 < args.Length && !args[i + 1].StartsWith("-") ? args[i + 1] : Path.Combine(Application.persistentDataPath, "audio_audit");
            audible = System.Array.IndexOf(args, "-audioAuditAudible") >= 0;
            Directory.CreateDirectory(dir);
            Active = true; Done = false;
            var go = new GameObject("Audio audit");
            DontDestroyOnLoad(go);
            go.AddComponent<AudioAudit>();
            go.AddComponent<AuditPlayer>();
        }

        void Start()
        {
            rate = AudioSettings.outputSampleRate;
            wav = new FileStream(Path.Combine(dir, "journey.wav"), FileMode.Create);
            wavOut = new BinaryWriter(wav);
            wavOut.Write(new byte[44]);   // the header, filled in at the end
            events = new StreamWriter(Path.Combine(dir, "events.tsv")) { AutoFlush = true };
            events.WriteLine("t\tbeat\tcue\tvolume\tdistance\tkind");
            layers = new StreamWriter(Path.Combine(dir, "layers.tsv")) { AutoFlush = true };
            layers.WriteLine("t\tbeat\tlayers");
            Sfx.Heard += OnHeard;
            started = Time.unscaledTime;
            Debug.Log($"[AudioAudit] recording to {dir} at {rate} Hz");
        }

        float T => Time.unscaledTime - started;
        string Beat => StartScreen.Holding ? (LogoIntro.Playing ? "Logos" : "Title") : tour ? (tour.BeatName == "" ? (tour.Running ? "?" : "Free roam") : tour.BeatName) : "?";

        void OnHeard(string cue, float volume, Vector3? at, string kind)
        {
            var ear = AudioListenerAt();
            float dist = at.HasValue && ear.HasValue ? Vector3.Distance(at.Value, ear.Value) : 0f;
            events?.WriteLine($"{T:0.00}\t{Beat}\t{cue}\t{volume:0.00}\t{dist:0.0}\t{kind}");
        }

        static Vector3? AudioListenerAt()
        {
            var l = FindAnyObjectByType<AudioListener>();
            return l ? l.transform.position : (Vector3?)null;
        }

        void Update()
        {
            if (!tour) tour = FindAnyObjectByType<GuidedTour>();
            // the tap lives on the listener (it moves with the player's camera)
            var listener = FindAnyObjectByType<AudioListener>();
            if (listener && !listener.GetComponent<Tap>()) listener.gameObject.AddComponent<Tap>();
            Drain();
            if (T >= nextLayer)
            {
                nextLayer = T + 1f;
                layers.WriteLine($"{T:0.0}\t{Beat}\t{Sfx.DescribeLoops()}");
            }
            if (Done && doneAt < 0f) doneAt = T;
            if ((doneAt >= 0f && T > doneAt + 4f) || T > 1800f) Finish();
        }

        void Drain()
        {
            float[] chunk;
            lock (gate) { chunk = pending.ToArray(); pending.Clear(); }
            foreach (var s in chunk) wavOut.Write((short)Mathf.Clamp(Mathf.RoundToInt(s * 32767f), -32768, 32767));
            frames += chunk.Length;
        }

        bool finished;
        // stopped early (Play pressed again, the editor closed): the recording so far, readable
        void OnDestroy() { if (!finished) Finish(quit: false); }

        void Finish(bool quit = true)
        {
            if (finished || wavOut == null) return;
            finished = true;
            Active = false;
            Drain();
            // the WAV header: PCM, mono, 16-bit
            wav.Seek(0, SeekOrigin.Begin);
            wavOut.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); wavOut.Write((int)(36 + frames * 2));
            wavOut.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt ")); wavOut.Write(16); wavOut.Write((short)1); wavOut.Write((short)1);
            wavOut.Write(rate); wavOut.Write(rate * 2); wavOut.Write((short)2); wavOut.Write((short)16);
            wavOut.Write(System.Text.Encoding.ASCII.GetBytes("data")); wavOut.Write((int)(frames * 2));
            wavOut.Close(); events.Close(); layers.Close();
            Sfx.Heard -= OnHeard;
            Debug.Log($"[AudioAudit] {frames / (float)rate:0.0} s written to {dir}");
            if (!quit) return;
#if UNITY_EDITOR
            // out of play mode first, then close the editor (Exit from inside play mode hung once)
            UnityEditor.EditorApplication.delayCall += () => UnityEditor.EditorApplication.Exit(0);
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        /// On the listener: the final mix, as the player would hear it, folded to mono.
        class Tap : MonoBehaviour
        {
            void OnAudioFilterRead(float[] data, int channels)
            {
                if (!Active) return;
                lock (gate)
                {
                    for (int i = 0; i < data.Length; i += channels)
                    {
                        float s = 0f;
                        for (int c = 0; c < channels; c++) s += data[i + c];
                        pending.Add(s / channels);
                    }
                }
                if (!audible) System.Array.Clear(data, 0, data.Length);   // heard by the file, not the room
            }
        }
    }

    /// The audit's visitor: plays the chapter by a scripted gaze, task by task -- whatever the walk
    /// waits for is done at once, as a visitor would do it (the gaze rests on the door, the item,
    /// the fuse and each lever, KEEP, the plug and a wrong port then the serial port, a reply, Copy;
    /// it sweeps across the photo's dusty glass and rests on Ren). A thing it can't see gets done
    /// for it (the tests' way), so a run never stalls.
    public class AuditPlayer : MonoBehaviour
    {
        GuidedTour tour;
        PlayerController player;
        Camera Cam => player && player.cam ? player.cam.GetComponent<Camera>() : Camera.main;
        static Vector2 Centre => new Vector2(Screen.width / 2f, Screen.height / 2f);

        IEnumerator Start()
        {
            TobiiGaze.Disabled = true;          // a real tracker must not steer the scripted gaze
            LogoIntro.Skip = true;              // the logos have their own score, not this audit's
            Cutscene.Skip = true;               // so have the cutscenes (their own soundtracks)
            var args = System.Environment.GetCommandLineArgs();
            int r = System.Array.IndexOf(args, "-tourRoute");
            GuidedTour.PresetRoute = r >= 0 && r + 1 < args.Length && args[r + 1].ToUpperInvariant() == "B" ? "B" : "A";
            yield return null;
            tour = FindAnyObjectByType<GuidedTour>();
            player = FindAnyObjectByType<PlayerController>();
            PlayerController.GazeOverride = Centre;
            Debug.Log($"[AudioAudit] playing Route {GuidedTour.PresetRoute}");
            // the title (after the logos, if they had started already): once START is up, a few
            // seconds of it, then the gaze rests on START
            for (float t = 0; t < 10f && !StartScreen.Holding; t += Time.unscaledDeltaTime) yield return null;
            if (StartScreen.Holding)
            {
                for (float t = 0; t < 60f && !StartScreen.Instance.Ready; t += Time.unscaledDeltaTime) yield return null;
                yield return Wait(5f);
                for (float t = 0; t < 8f && StartScreen.Holding; t += Time.unscaledDeltaTime)
                {
                    PlayerController.GazeOverride = StartScreen.Instance.StartCentre;
                    yield return null;
                }
                PlayerController.GazeOverride = Centre;
                if (StartScreen.Holding && StartScreen.Instance.Ready) { Debug.Log("[AudioAudit] START pressed directly"); StartScreen.Instance.Begin(); }
            }
            Debug.Log("[AudioAudit] the chapter starts");
            // the walk, task by task, until the visit ends
            while (tour && tour.BeatName != "The end")
            {
                if (tour.AwaitingTask && !Inventory.Open) yield return DoTask(tour.TaskTarget);
                else if (Inventory.Open) yield return InViewer();
                else { PlayerController.GazeOverride = Centre; yield return null; }
            }
            yield return Wait(EndHold);
            PlayerController.GazeOverride = null;
            AudioAudit.Done = true;
        }

        const float EndHold = 7f;   // the end's fade (5 s) and a little black

        static IEnumerator Wait(float s) { for (float t = 0; t < s; t += Time.deltaTime) yield return null; }

        static Vector3 PointOf(Component c)
        {
            if (c is Door d) { var r = d.GetComponentInChildren<Renderer>(); if (r) return r.bounds.center; }
            var col = c.GetComponentInChildren<Collider>();
            return col ? col.bounds.center : c.transform.position;
        }

        bool OnScreen(Vector3 world, out Vector2 at)
        {
            var p = Cam.WorldToScreenPoint(world);
            at = p;
            return p.z > 0.1f && p.x > Screen.width * 0.08f && p.x < Screen.width * 0.92f && p.y > Screen.height * 0.08f && p.y < Screen.height * 0.92f;
        }

        /// A world task: the gaze rests on its thing until it's done (or the viewer/puzzle opens);
        /// out of sight or not taken in 6 s, done the tests' way.
        IEnumerator DoTask(Component target)
        {
            if (!target) { yield return null; yield break; }
            yield return Wait(0.8f);   // a moment to find it, as a visitor would
            for (float t = 0; t < 6f && tour.AwaitingTask && tour.TaskTarget == target && !Inventory.Open; t += Time.deltaTime)
            {
                if (OnScreen(PointOf(target), out var at)) PlayerController.GazeOverride = at;
                else PlayerController.GazeOverride = Centre;
                yield return null;
            }
            PlayerController.GazeOverride = Centre;
            if (!tour.AwaitingTask || tour.TaskTarget != target || Inventory.Open) yield break;
            Debug.Log($"[AudioAudit] '{tour.BeatName}': {target.name} done directly (not by gaze)");
            switch (target)
            {
                case Door d: if (d.target < 0.5f) d.Toggle(); break;
                case Pickup p: Inventory.Instance.PickUp(p); break;
                case Usable u: if (u.CanUse) u.Use(); break;
            }
            yield return null;
        }

        /// In a viewer or puzzle: as a visitor -- KEEP an item after a look, the fuse then each
        /// lever, the photo's glass then Ren, the plug, a wrong port, the serial port.
        IEnumerator InViewer()
        {
            var inv = Inventory.Instance;
            if (inv.PuzzleOpen)
            {
                var f = inv.Fuses;
                yield return Wait(1f);
                for (float t = 0; t < 2.5f; t += Time.deltaTime) { PlayerController.GazeOverride = f.FuseScreen; yield return null; }
                yield return Wait(0.6f);
                for (int r = 0; r < 4 && inv.PuzzleOpen; r++)
                    for (float t = 0; t < 1.4f; t += Time.deltaTime) { PlayerController.GazeOverride = f.LeverScreen(r); yield return null; }
                PlayerController.GazeOverride = Centre;
                for (float t = 0; t < 5f && inv.PuzzleOpen; t += Time.deltaTime) yield return null;
                if (inv.PuzzleOpen) { Debug.Log("[AudioAudit] fuse box solved directly"); f.SolveAll(); }
            }
            else if (inv.CableOpen)
            {
                var c = inv.Cable;
                yield return Wait(0.8f);
                for (float t = 0; t < 4f && !c.Holding; t += Time.deltaTime) { PlayerController.GazeOverride = c.PlugScreen; yield return null; }
                for (float t = 0; t < 2.2f; t += Time.deltaTime) { PlayerController.GazeOverride = c.PortScreen(6); yield return null; }   // the printer port: it doesn't fit
                for (float t = 0; t < 4f && !c.Connected; t += Time.deltaTime) { PlayerController.GazeOverride = c.PortScreen(CablePuzzle.Serial); yield return null; }
                PlayerController.GazeOverride = Centre;
                for (float t = 0; t < 5f && inv.CableOpen; t += Time.deltaTime) yield return null;
                if (inv.CableOpen) { Debug.Log("[AudioAudit] cable connected directly"); c.SolveAll(); }
            }
            else if (inv.PhotoOpen)
            {
                var v = inv.Photo;
                yield return Wait(1.2f);
                var fp = tour.familyPhoto ? tour.familyPhoto.GetComponent<FramedPhoto>() : null;
                var g = fp ? fp.glass : new Vector4(0.1f, 0.1f, 0.9f, 0.9f);
                // sweeps across the glass, row by row, at a looking pace
                for (int row = 0; row < 6 && v.Wiping; row++)
                {
                    float y = Mathf.Lerp(g.y + 0.05f, g.w - 0.05f, row / 5f);
                    for (float t = 0; t < 0.9f && v.Wiping; t += Time.deltaTime)
                    {
                        float u = Mathf.Lerp(g.x + 0.03f, g.z - 0.03f, row % 2 == 0 ? t / 0.9f : 1f - t / 0.9f);
                        PlayerController.GazeOverride = v.PictureScreen(u, y);
                        yield return null;
                    }
                }
                yield return Wait(0.8f);
                int a = v.AnswerIndex;
                for (float t = 0; t < 4f && v.Asking && a >= 0; t += Time.deltaTime) { PlayerController.GazeOverride = v.PersonScreen(a); yield return null; }
                PlayerController.GazeOverride = Centre;
                if (v.Wiping || v.Asking) { Debug.Log("[AudioAudit] photo answered directly"); v.SolveAll(); }
                for (float t = 0; t < 8f && inv.PhotoOpen; t += Time.deltaTime) yield return null;
            }
            else if (inv.ItemOpen)
            {
                yield return Wait(1.6f);   // a look at it
                for (float t = 0; t < 3f && inv.ItemOpen; t += Time.deltaTime) { PlayerController.GazeOverride = inv.TargetCentre(0); yield return null; }   // KEEP / CLOSE
                PlayerController.GazeOverride = Centre;
                if (inv.ItemOpen) { Debug.Log("[AudioAudit] kept directly"); inv.Primary(); }
            }
            else if (inv.ChoiceOpen)
            {
                yield return Wait(2f);
                inv.SendMessage("Primary", SendMessageOptions.DontRequireReceiver);
            }
            yield return null;
        }
    }
}
