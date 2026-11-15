using System.Collections;
using UnityEngine;

namespace LastLogin
{
    /// Ren's PC (the desktop case under his monitor): switched on by resting the gaze on it (the
    /// drawing over his desk says "1 - switch the PC on"). Its two front LEDs light; the screen
    /// itself is the Terminal's (the guided walk runs the boot).
    public class Computer : Usable
    {
        public Terminal terminal;
        [Tooltip("The lit LED material that replaces the case's dark one when it is switched on")]
        public Material ledOn;
        public bool On { get; private set; }

        public override bool CanUse => !On;

        public override void Use()
        {
            if (On) return;
            On = true;
            PowerUp();
            var r = GetComponent<Renderer>();
            if (r && ledOn)
            {
                var mats = r.materials;
                for (int i = 0; i < mats.Length; i++) if (mats[i].name.StartsWith("led_off")) mats[i] = ledOn;
                r.materials = mats;
            }
        }

        /// Switched on. Its sound -- the switch and the fan spinning up, the drive's boot, the tube's
        /// thunk, then the fan and the tube's hum while it's on -- is SfxScene's (the sound pack),
        /// which follows `On`, `FanPitch` and the tube.
        void PowerUp() { }

        /// Its fan is running (tests).
        public bool Humming => On && !(terminal && terminal.Dark);

        bool wound;

        void Update()
        {
            // his tube switched off (Delete): the machine winds down with it
            if (!wound && On && terminal && terminal.Dark) { wound = true; Ail(0f); }
            Labour();
        }

        // ------------------------------------------------------------------ failing
        // (user, 2026-11-13: the old malfunction -- sparks flying from behind the monitor, the
        // house's lights strobing, the picture torn about -- was "very exaggerated"; now "more
        // realistic and concerning": a 1990s PC dying the way they did. Its drive seeking and
        // failing, its fan labouring as the power sags, one arc inside the monitor, a thread of
        // smoke from its vents. Terminal.Fault runs it; the screen's side is TerminalFailing.)

        /// How sick the machine is, 0 (well) .. 1: how often the drive seeks and fails (a click, or
        /// a burst of them, the drive retrying) and how much the fan's pitch wavers.
        public float Ailing { get; private set; }
        float clickAt = -1f, fanPitch = 1f, fanTo = 1f, fanRate = 1f;
        int lastClick = -1;
        /// Drive clicks so far (tests).
        public int Clicks { get; private set; }

        /// Sets how sick it is (0 stops the clicking; the fan keeps whatever Fan last set).
        public void Ail(float level)
        {
            Ailing = Mathf.Clamp01(level);
            if (Ailing > 0f && clickAt < Time.time) clickAt = Time.time + Random.Range(0.5f, 1.4f);
        }

        /// One seek of the failing drive (a head click from the PC's own recording, Sfx
        /// "disk_click_N"); the picture dips a touch with it -- its current draw on a sagging supply.
        public void Click(float volume = 1f)
        {
            Sfx.PlayOneOf("disk_click", transform.position, volume, ref lastClick);
            Clicks++;
            if (terminal) terminal.Blip(0.04f + 0.05f * volume);
        }

        /// The heads slamming back to park: a heavier clunk.
        public void Clunk()
        {
            Sfx.Play("disk_clunk", transform.position);
            Clicks++;
            if (terminal) terminal.Blip(0.15f);
        }

        /// The fan (its hum's pitch) toward `pitch` over `seconds`: under 1 it labours, slowing as
        /// the power sags; back toward 1 it spins up.
        public void Fan(float pitch, float seconds)
        {
            fanTo = pitch;
            fanRate = Mathf.Abs(pitch - fanPitch) / Mathf.Max(seconds, 0.01f);
        }

        /// The fan's speed now (1 well; tests).
        public float FanSpeed => fanPitch;
        /// The pitch its fan's sound plays at (its speed, wavering while it's sick; SfxScene).
        public float FanPitch { get; private set; } = 1f;

        // the fan's pitch and the drive's clicking, as sick as it is
        void Labour()
        {
            fanPitch = Mathf.MoveTowards(fanPitch, fanTo, fanRate * Time.deltaTime);
            float waver = Ailing > 0f ? (Mathf.PerlinNoise(Time.time * 0.45f, 3.1f) - 0.5f) * 0.035f * Ailing : 0f;
            FanPitch = fanPitch + waver;
            if (Ailing <= 0f || clickAt < 0f || Time.time < clickAt) return;
            // a seek; now and then a burst of them, the drive retrying
            int burst = Random.value < 0.2f + 0.4f * Ailing ? Random.Range(2, 5) : 1;
            Click(Random.Range(0.6f, 1f));
            float at = 0f;
            for (int k = 1; k < burst; k++)
            {
                at += Random.Range(0.09f, 0.2f);
                Sfx.Play("disk_click_" + Random.Range(1, 13), transform.position, Random.Range(0.5f, 0.85f), Random.Range(0.97f, 1.03f), at);
            }
            Clicks += burst - 1;
            clickAt = Time.time + Mathf.Lerp(4.5f, 1.6f, Ailing) * Random.Range(0.6f, 1.5f);
        }

        /// One arc inside the monitor (its high voltage breaking down): the sputtering crackle, and
        /// through the vents at the back a cold blue-white flicker on the wall and the hood, in step
        /// with it. No sparks fly. `monitor`: the monitor's transform (y up, -z its back).
        public IEnumerator Arc(Transform monitor)
        {
            Sfx.Play("arc", monitor.TransformPoint(new Vector3(0f, 0.25f, -0.1f)));
            var lg = new GameObject("Arc light");
            lg.transform.position = monitor.TransformPoint(new Vector3(0.02f, 0.27f, -0.14f));
            var light = lg.AddComponent<Light>();
            light.type = LightType.Point; light.color = new Color(0.72f, 0.82f, 1f); light.range = 0.9f; light.intensity = 0f; light.shadows = LightShadows.None;
            DeskLayer.Lights(light);
            // the crackle's own shape (Sfx "arc": bursts at 0-0.16, 0.22-0.25, 0.33-0.43 s)
            var bursts = new[] { (0.0f, 0.16f), (0.22f, 0.25f), (0.33f, 0.43f) };
            for (float t = 0f; t < 0.5f; t += Time.deltaTime)
            {
                bool on = false;
                foreach (var (a, b) in bursts) if (t >= a && t < b) on = true;
                light.intensity = on ? Random.Range(0.25f, 0.7f) : light.intensity * 0.5f;
                Arcs = Mathf.Max(Arcs, light.intensity);
                yield return null;
            }
            Destroy(lg);
        }

        /// The brightest the arc's flicker got (tests).
        public float Arcs { get; private set; }

        ParticleSystem smoke;
        Material smokeMat;
        Texture2D puff;
        /// The smoke's colour, lit by the green screen alone (alpha: how thick).
        public static Color SmokeColour = new Color(0.86f, 0.94f, 0.9f, 0.6f);   // (right over the glowing tube it catches plenty of its light)   // (smoke in the dark is seen by the light it catches: a pale haze, not a dark smudge)

        /// A thread of smoke from the monitor's back vents, rising and curling: `rate` puffs a
        /// second (0: it stops; what's up there drifts away). Lit by the screen alone, it dims with
        /// the picture.
        public void Smoke(Transform monitor, float rate)
        {
            if (!smoke)
            {
                if (rate <= 0f || !monitor) return;
                var go = new GameObject("Smoke");
                // (its local +z, the cone's axis, straight up: LookRotation(up) is degenerate -- it sent the
                // smoke out sideways, tucked behind the monitor)
                go.transform.SetPositionAndRotation(monitor.TransformPoint(new Vector3(0.03f, 0.33f, -0.07f)), Quaternion.Euler(-90f, 0f, 0f));   // (its hood's top: the monitor stands only ~5 cm off the corkboard -- from its back edge the smoke rose behind the board)
                smoke = go.AddComponent<ParticleSystem>();
                smoke.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = smoke.main;
                main.loop = true; main.playOnAwake = false;
                main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 7f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.07f, 0.12f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.035f);
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.maxParticles = 300;
                main.startColor = Color.white;
                var sh = smoke.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 7f; sh.radius = 0.012f;
                var size = smoke.sizeOverLifetime; size.enabled = true;
                size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 6.5f)));
                var col = smoke.colorOverLifetime; col.enabled = true;
                var g = new Gradient();
                g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                          new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.08f), new GradientAlphaKey(0.5f, 0.5f), new GradientAlphaKey(0f, 1f) });
                col.color = g;
                var rot = smoke.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f);
                var noise = smoke.noise; noise.enabled = true; noise.strength = 0.016f; noise.frequency = 0.9f; noise.scrollSpeed = 0.2f;   // (still air: it rises, curling a little) noise.damping = true;
                var vel = smoke.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
                // drifting off the wall into the room (the monitor's forward is the room)
                var drift = monitor.forward * 0.018f;
                vel.x = new ParticleSystem.MinMaxCurve(drift.x - 0.006f, drift.x + 0.006f); vel.y = new ParticleSystem.MinMaxCurve(0f, 0f); vel.z = new ParticleSystem.MinMaxCurve(drift.z - 0.006f, drift.z + 0.006f);
                puff = PuffTexture();
                smokeMat = RainFX.Haze(puff, SmokeColour);
                var r = go.GetComponent<ParticleSystemRenderer>();
                r.renderMode = ParticleSystemRenderMode.Billboard;
                if (smokeMat) r.sharedMaterial = smokeMat;
            }
            var em = smoke.emission; em.rateOverTime = Mathf.Max(0f, rate);
            if (rate > 0f && !smoke.isPlaying) smoke.Play();
        }

        /// Smoke is rising (tests).
        public bool Smoking => smoke && smoke.emission.rateOverTime.constant > 0f;

        void LateUpdate()
        {
            // the smoke is lit by the screen: it dims and brightens with the picture
            if (smokeMat && terminal)
            {
                var c = SmokeColour; float k = Mathf.Clamp(terminal.Brightness, 0f, 1.2f);
                smokeMat.SetColor("_BaseColor", new Color(c.r * k, c.g * k, c.b * k, c.a));
            }
        }

        void OnDestroy()
        {
            if (smokeMat) Destroy(smokeMat);
            if (puff) Destroy(puff);
        }

        // a soft puff: a round falloff with a little grain in it
        static Texture2D PuffTexture()
        {
            const int N = 64;
            var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Smoke puff" };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float dx = (x + 0.5f) / N * 2f - 1f, dy = (y + 0.5f) / N * 2f - 1f;
                    float a = Mathf.Clamp01(1f - (dx * dx + dy * dy)); a *= a;
                    a *= 0.75f + 0.25f * Mathf.PerlinNoise(x * 0.18f, y * 0.18f);
                    px[y * N + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            t.SetPixels32(px); t.Apply(false);
            return t;
        }
    }
}
