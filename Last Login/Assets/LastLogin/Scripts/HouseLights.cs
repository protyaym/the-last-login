using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LastLogin
{
    /// Simulator lighting modes. L: house lights on/off (the story has the power off until the
    /// fuse box; the lights are on by default so the rooms can be inspected -- the guided walk
    /// turns them off). N: dusk (raining) / day (the rain has stopped). F: flashlight (the
    /// torch, once picked up). Sky, shadow colours and fog come from PainterlyMood.
    public class HouseLights : MonoBehaviour
    {
        [System.Serializable]
        public class Fixture
        {
            public Light light;
            public Renderer glow;
            public int glowMaterial;
            public Color emission;
            public float intensity;
        }

        public List<Fixture> fixtures = new List<Fixture>();
        public Light duskLight, sun, flashlight;
        public PainterlyMood mood;
        public bool lightsOn = true, day = false, torch = false;
        public GameObject rain;
        [Tooltip("The torch item: kept, it switches the flashlight on; put back, off")]
        public string torchItem = "torch";

        /// The power is coming back (the flicker is playing).
        public bool PoweringOn { get; private set; }
        public bool PoweringOff { get; private set; }
        /// The power surge is playing (PowerSurge).
        public bool Surging { get; private set; }
        /// The power failed (PowerFail): darker than plain power-off.
        public bool blackout;

        /// The lights are being taken over -- the power coming back or failing, a surge, a flicker
        /// -- rather than steady (SfxScene: the wiring's crackles, buzz and hum).
        public bool Unsteady => PoweringOn || PoweringOff || Surging || Flickers > 0;

        /// How bright the lights are now, 0..1: the mean of the fixtures being taken over (a
        /// flicker's own; the whole house's while the power comes and goes). SfxScene hears its jumps.
        public float Level
        {
            get
            {
                bool some = flickering.Count > 0 && !PoweringOn && !PoweringOff && !Surging;
                float sum = 0f; int n = 0;
                foreach (var f in fixtures)
                {
                    if (some && !flickering.Contains(f)) continue;
                    sum += levels.TryGetValue(f, out var l) ? l : (lightsOn ? 1f : 0f);
                    n++;
                }
                return n > 0 ? sum / n : (lightsOn ? 1f : 0f);
            }
        }

        readonly Dictionary<Fixture, float> levels = new Dictionary<Fixture, float>();
        readonly HashSet<Fixture> flickering = new HashSet<Fixture>();
        readonly Dictionary<Fixture, Material> glowMats = new Dictionary<Fixture, Material>();
        bool hooked;

        void Start() { Apply(); Hook(); }
        void OnDestroy() { if (hooked && Inventory.Instance) { Inventory.Instance.ItemKept -= OnKept; Inventory.Instance.ItemPutBack -= OnPutBack; } }

        void Hook()
        {
            if (hooked || !Inventory.Instance) return;
            Inventory.Instance.ItemKept += OnKept;
            Inventory.Instance.ItemPutBack += OnPutBack;
            hooked = true;
        }

        void OnKept(Pickup p) { if (p && p.id == torchItem) TorchOn(); }

        /// She switches her torch on (the guided walk, at the dark doorway).
        public void TorchOn() => StartCoroutine(TorchClick());
        void OnPutBack(Pickup p) { if (p && p.id == torchItem) SetTorch(false); }

        /// The torch's switch: a quick stutter before it holds (an old battery contact).
        IEnumerator TorchClick()
        {
            SetTorch(true);
            yield return new WaitForSeconds(0.06f);
            if (flashlight) flashlight.enabled = false;
            yield return new WaitForSeconds(0.09f);
            if (flashlight) flashlight.enabled = torch;
        }

        public void SetLights(bool on) { StopAllCoroutines(); Flickers = 0; flickering.Clear(); PoweringOn = PoweringOff = Surging = false; blackout = false; lightsOn = on; Apply(); }
        public void SetDay(bool d) { day = d; Apply(); }
        public void SetTorch(bool t)
        {
            if (t != torch && flashlight) Sfx.Cue(t ? "torch_click" : "torch_click_off", 0.85f, 1f, 0.03f);   // its click
            torch = t;
            if (!flashlight) return;
            flashlight.enabled = t;
            if (torchFull >= 0f) flashlight.intensity = torchFull;   // on again: at full
        }

        float torchFull = -1f;

        /// The power's back: the torch isn't needed (instructions P17). It fades over `seconds` to
        /// `level` of its full strength; the next SetTorch brings it back to full.
        public void DimTorch(float seconds, float level)
        {
            if (!flashlight || !torch) return;
            if (torchFull < 0f) torchFull = flashlight.intensity;
            StartCoroutine(DimRoutine(seconds, level));
        }

        IEnumerator DimRoutine(float seconds, float level)
        {
            float from = flashlight.intensity, to = torchFull * level;
            for (float t = 0f; t < seconds && torch; t += Time.deltaTime)
            {
                flashlight.intensity = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / seconds));
                yield return null;
            }
            if (torch) flashlight.intensity = to;
        }

        public void Apply()
        {
            Hook();
            foreach (var f in fixtures) SetLevel(f, lightsOn ? 1f : 0f);
            SetFlickers(true);
            if (duskLight) duskLight.enabled = !day;
            if (sun) sun.enabled = day;
            if (flashlight) flashlight.enabled = torch;
            if (mood) { mood.houseLightsOn = lightsOn; mood.blackout = blackout && !lightsOn ? 1f : 0f; mood.roomGlowLevel = 1f; mood.Apply(day); }
            if (rain) rain.SetActive(!day);
        }

        /// One fixture's brightness 0..1 (its light and the glow of its shade).
        void SetLevel(Fixture f, float level)
        {
            levels[f] = level;
            if (f.light) { f.light.enabled = level > 0.02f; f.light.intensity = f.intensity * level; }
            if (!f.glow) return;
            if (!glowMats.TryGetValue(f, out var m) || !m)
            {
                var mats = Application.isPlaying ? f.glow.materials : f.glow.sharedMaterials;   // edit mode: no instances leaking into the scene
                if (f.glowMaterial >= mats.Length) return;
                m = mats[f.glowMaterial];
                glowMats[f] = m;
            }
            m.SetColor("_EmissionColor", f.emission * level);
        }

        /// The porch bulb's own bad-contact flicker pauses while the power is being restored.
        void SetFlickers(bool on)
        {
            foreach (var f in fixtures)
                if (f.light && f.light.TryGetComponent<LightFlicker>(out var lf)) lf.enabled = on;
        }

        /// The fuse box is fixed: the power comes back, worryingly -- a beat of nothing, a stutter,
        /// a dark gap, a buzzing surge -- then the house settles (~2.8 s). Each fixture runs a
        /// little out of step, so it reads as old wiring rather than a light show.
        public void PowerOn()
        {
            if (lightsOn && !PoweringOn) return;
            StopAllCoroutines();
            PoweringOff = false; blackout = false;
            // (its sound: SfxScene hears the lights come back -- the wiring, the bulbs)
            StartCoroutine(PowerOnRoutine());
        }

        /// Ren's computer boots and the power gives out (Chapter 1): the lights stutter and dip,
        /// each a little out of step -- the surge going the other way -- and ~2.4 s later they
        /// are gone, darker than before (blackout): dusk at the windows and his CRT.
        public void PowerFail()
        {
            if (!lightsOn && blackout) return;
            StopAllCoroutines();
            Flickers = 0; flickering.Clear();
            PoweringOn = false;
            // (its sound: SfxScene -- crackles as the lights go, the breaker tripping in the hall)
            StartCoroutine(PowerFailRoutine());
        }

        static readonly (float t, float level)[] Fail =
        {
            (0f, 1f), (0.35f, 0.55f), (0.42f, 1f), (0.9f, 0.75f), (0.95f, 0.2f), (1.02f, 0.9f),
            (1.45f, 0.4f), (1.5f, 0.85f), (1.75f, 0.15f), (1.8f, 0.6f), (2.05f, 0.1f), (2.1f, 0.4f), (2.3f, 0f),
        };
        const float FailEnd = 2.45f;

        static float FailAt(float t)
        {
            if (t < 0f) return 1f;
            float l = 1f;
            foreach (var k in Fail) { if (t >= k.t) l = k.level; else break; }
            return l;
        }

        IEnumerator PowerFailRoutine()
        {
            PoweringOff = true;
            SetFlickers(false);
            var lag = new float[fixtures.Count];
            for (int i = 0; i < lag.Length; i++) lag[i] = Random.Range(0f, 0.08f);
            for (float t = 0f; t < FailEnd; t += Time.deltaTime)
            {
                float sum = 0f;
                for (int i = 0; i < fixtures.Count; i++)
                {
                    float l = FailAt(t - lag[i]);
                    if (l > 0f) l *= 1f + (Mathf.PerlinNoise(t * 23f, i * 3.7f) - 0.5f) * 0.3f;   // the buzz
                    SetLevel(fixtures[i], Mathf.Clamp01(l));
                    sum += l;
                }
                if (mood) mood.SetRoomGlow(fixtures.Count > 0 ? sum / fixtures.Count : 0f);
                yield return null;
            }
            PoweringOff = false;
            lightsOn = false; blackout = true;
            Apply();
        }

        /// A power surge in the dark house (Chapter 1, the machine pulling Ren in): the lights
        /// slam on and off, out of step, for 3 s, then it's dark again as it was.
        public void PowerSurge()
        {
            if (lightsOn || Surging) return;
            StopAllCoroutines();
            PoweringOn = PoweringOff = false;
            // (unused since the failing machine replaced the surge; SfxScene would hear its wiring)
            StartCoroutine(SurgeRoutine());
        }

        public static readonly (float t, float level)[] Flash =
        {
            (0f, 0f), (0.35f, 0.7f), (0.42f, 0f), (0.6f, 1f), (0.68f, 0.15f), (0.75f, 0.9f), (0.82f, 0f),
            (1.25f, 0.5f), (1.29f, 0f), (1.55f, 1f), (1.95f, 0.6f), (2.0f, 1f), (2.25f, 0f),
            (2.45f, 0.8f), (2.5f, 0f), (2.7f, 0.35f), (2.76f, 0f),
        };
        public const float FlashEnd = 3f;

        /// The surge's level at `t` (Terminal.Surge cuts in time with it).
        public static float FlashAt(float t)
        {
            float l = 0f;
            foreach (var k in Flash) { if (t >= k.t) l = k.level; else break; }
            return l;
        }

        IEnumerator SurgeRoutine()
        {
            Surging = true;
            SetFlickers(false);
            float dark = blackout ? 1f : 0f;
            if (mood) mood.houseLightsOn = true;
            var lag = new float[fixtures.Count];
            for (int i = 0; i < lag.Length; i++) lag[i] = Random.Range(0f, 0.06f);
            for (float t = 0f; t < FlashEnd; t += Time.deltaTime)
            {
                float sum = 0f;
                for (int i = 0; i < fixtures.Count; i++)
                {
                    float l = FlashAt(t - lag[i]);
                    if (l > 0f) l *= 1f + (Mathf.PerlinNoise(t * 23f, i * 3.7f) - 0.5f) * 0.4f;   // the buzz
                    SetLevel(fixtures[i], Mathf.Clamp01(l));
                    sum += l;
                }
                float avg = fixtures.Count > 0 ? sum / fixtures.Count : 0f;
                if (mood) { mood.blackout = dark * (1f - Mathf.Clamp01(avg)); mood.SetRoomGlow(avg); }
                yield return null;
            }
            Surging = false;
            Apply();   // dark again, as it was
        }

        /// The one flicker (instructions P11, P14, later P23): the fixtures in the named zones
        /// (RoomZones; null = all) dip for `seconds`, each on its own -- an old house's wiring. `depth`
        /// 0..1 how far a dip goes, `randomness` 0..1 how much dips and gaps vary. It leaves them at
        /// full, and does nothing with the power off; anything that takes the lights over ends it.
        public void Flicker(string[] zones, float seconds, float depth = 0.75f, float randomness = 0.6f)
        {
            if (!lightsOn || PoweringOn || PoweringOff) return;
            StartCoroutine(FlickerRoutine(FixturesIn(zones), seconds, depth, randomness));
        }

        /// The fixtures whose light is in one of these zones.
        public List<Fixture> FixturesIn(string[] zones)
        {
            if (zones == null) return fixtures;
            var rooms = FindAnyObjectByType<RoomZones>();
            var list = new List<Fixture>();
            if (!rooms) return list;
            foreach (var f in fixtures)
            {
                if (!f.light) continue;
                var z = rooms.Find(f.light.transform.position);
                if (z != null && System.Array.IndexOf(zones, z.name) >= 0) list.Add(f);
            }
            return list;
        }

        IEnumerator FlickerRoutine(List<Fixture> list, float seconds, float depth, float randomness)
        {
            Flickers++; foreach (var f in list) flickering.Add(f);
            var next = new float[list.Count]; var until = new float[list.Count]; var low = new float[list.Count];
            for (int i = 0; i < list.Count; i++) next[i] = Random.Range(0f, 0.25f);
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                for (int i = 0; i < list.Count; i++)
                {
                    if (t >= next[i])
                    {
                        until[i] = t + Random.Range(0.03f, 0.05f + 0.14f * randomness);
                        low[i] = 1f - depth * Random.Range(1f - randomness, 1f);
                        // sometimes a stutter (the next dip right after), sometimes a long calm
                        next[i] = until[i] + (Random.value < 0.35f ? Random.Range(0.03f, 0.1f) : Random.Range(0.2f, 0.3f + 1.1f * randomness));
                    }
                    float level = t < until[i] ? low[i] : 1f;
                    SetLevel(list[i], Mathf.Clamp01(level * (1f + (Mathf.PerlinNoise(t * 21f, i * 3.1f) - 0.5f) * 0.1f)));
                }
                yield return null;
            }
            foreach (var f in list) SetLevel(f, lightsOn ? 1f : 0f);
            Flickers--; if (Flickers <= 0) flickering.Clear(); else foreach (var f in list) flickering.Remove(f);
        }

        /// How many flickers are playing.
        public int Flickers { get; private set; }

        // (time, level) keys of the shared surge; between keys the level holds (a switch, not a fade)
        static readonly (float t, float level)[] Surge =
        {
            (0f, 0f), (0.30f, 0.55f), (0.38f, 0f), (0.50f, 0.3f), (0.55f, 0f),
            (0.95f, 0.85f), (1.10f, 0.2f), (1.17f, 1f), (1.45f, 0.45f), (1.52f, 1f),
            (1.90f, 0.8f), (1.96f, 1f), (2.35f, 0.9f), (2.40f, 1f),
        };
        const float SurgeEnd = 2.8f;

        static float SurgeAt(float t)
        {
            if (t < 0f) return 0f;
            float l = 0f;
            foreach (var k in Surge) { if (t >= k.t) l = k.level; else break; }
            return l;
        }

        IEnumerator PowerOnRoutine()
        {
            PoweringOn = true;
            lightsOn = true;
            SetFlickers(false);
            if (mood) { mood.houseLightsOn = true; mood.Apply(day); }
            var lag = new float[fixtures.Count];
            var late = new bool[fixtures.Count];
            for (int i = 0; i < lag.Length; i++) { lag[i] = Random.Range(0f, 0.07f); late[i] = Random.value < 0.25f; }
            for (float t = 0f; t < SurgeEnd; t += Time.deltaTime)
            {
                float sum = 0f;
                for (int i = 0; i < fixtures.Count; i++)
                {
                    float l = SurgeAt(t - lag[i]);
                    if (late[i] && t < 1.2f) l *= 0.15f;                                       // a few bulbs are slow to catch
                    if (l > 0f) l *= 1f + (Mathf.PerlinNoise(t * 23f, i * 3.7f) - 0.5f) * 0.3f;  // the buzz
                    if (t > 2.4f) l = Mathf.Lerp(l, 1f, (t - 2.4f) / 0.4f);                        // settling
                    SetLevel(fixtures[i], Mathf.Clamp01(l));
                    sum += l;
                }
                if (mood) mood.SetRoomGlow(fixtures.Count > 0 ? sum / fixtures.Count : 1f);
                yield return null;
            }
            PoweringOn = false;
            Apply();
        }
    }
}
