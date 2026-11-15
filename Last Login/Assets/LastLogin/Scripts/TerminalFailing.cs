using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace LastLogin
{
    /// Ren's PC failing, on its screen (user, 2026-11-13: the old malfunction -- the picture cut out
    /// and slammed back, rows torn far sideways, rolling, bands of static, sparks and the house's
    /// lights strobing -- was "very exaggerated"; "act like an art director ... more realistic and
    /// concerning"). A dying 1990s machine isn't fireworks. It's small wrong things, on the one
    /// machine that connects her to Ren -- and the picture stays readable throughout:
    ///
    ///  - unwell (Unwell, as Ren types "I think the computer pulled me in."): a dark hum bar starts
    ///    to roll slowly up the tube (a failing supply's ripple), the picture breathes a little, the
    ///    drive starts to seek and fail now and then, the fan wavers (Computer.Ail / Fan);
    ///  - the fault (Fault, where the surge was): it hangs -- the cursor stops, the drive goes quiet,
    ///    only the rain and the fan; the drive tries, click, click-click, the heads clunk back; the
    ///    supply sags -- a brownout: the picture sinks and shrinks inward, the room (lit by it alone)
    ///    darkens with it, the fan slows -- an arc crackles inside the monitor, a blue flick through
    ///    its vents, and a thread of smoke starts to rise from them; the picture comes back a touch
    ///    too bright, then settles dimmer and smaller than it was; the machine prints its error,
    ///    READ FAULT ON DRIVE C, RETRYING, a dot a seek; then Ren: "Chiro, the machine's dying.";
    ///  - after: it stays sick -- dim, a little shrunken, the bar rolling, the drive clicking, the
    ///    smoke rising -- for the rest of the talk.
    /// Nothing moves on the desk; the house stays dark (the power failed long before).
    public partial class Terminal
    {
        /// What the machine prints when the drive fails (DOS's words; the dots come a seek each).
        public static readonly string[] FaultLines = { "READ FAULT ON DRIVE C", "RETRYING..." };

        /// Hung: the cursor stops blinking where it is.
        public bool Frozen { get; set; }
        /// The fault has run (tests).
        public bool Faulted { get; private set; }

        float sick, sickTo, sickRate;              // the hum bar's depth and the picture's breathing, 0..1
        float raster = 1f, rasterTo = 1f, rasterRate;   // the picture's size on the tube (a sagging supply shrinks it)
        float gainTo = 1f, gainRate;
        float sag;                                 // a brownout now: 1 sunk, < 0 the overshoot coming back
        float blip;                                // a brief dip (a drive seek's current draw)
        float fxTime = -1f;                        // >= 0: a fixed time for the bar (previews)

        /// How bright the picture is now, all told (1 well); the room's light (the glow) and the
        /// smoke go with it.
        public float Brightness
        {
            get
            {
                float breath = 0.5f + 0.5f * Mathf.Sin(Now * 2.4f);
                return gain * (1f - 0.5f * sag) * (1f - blip) * (1f - 0.05f * sick * breath);
            }
        }

        /// The darkest the picture went (tests).
        public float LowestGain { get; private set; } = 1f;
        /// The smallest the picture shrank on the tube (tests).
        public float SmallestRaster { get; private set; } = 1f;

        float Now => fxTime >= 0f ? fxTime : Time.time;
        bool Sickly => sick > 0.001f || Mathf.Abs(sag) > 0.001f || blip > 0.001f || raster < 0.9999f || gain < 0.9999f;
        float Size => raster * (1f - 0.07f * sag) * (1f - 0.004f * sick * (0.5f + 0.5f * Mathf.Sin(Now * 2.4f + 1f)));

        // (Update) the sags and the bar ease toward where they're going; a blip dies away
        void TickFailing()
        {
            float dt = Time.deltaTime;
            sick = Mathf.MoveTowards(sick, sickTo, sickRate * dt);
            raster = Mathf.MoveTowards(raster, rasterTo, rasterRate * dt);
            gain = Mathf.MoveTowards(gain, gainTo, gainRate * dt);
            blip = Mathf.MoveTowards(blip, 0f, dt * 2.2f);
            if (Sickly)
            {
                LowestGain = Mathf.Min(LowestGain, Brightness);
                SmallestRaster = Mathf.Min(SmallestRaster, Size);
            }
            RoomFollows();
        }

        /// How much of the picture's sags the whole view takes (an exposure dip: 1 = all of it).
        /// Measured: dimming the monitor's glow light alone hardly changed the room (wall 124 -> 118
        /// of 255 at the brownout's depth; the screen 71 -> 54) -- the painted light's bands and the
        /// room's fill hold it -- so the brownout didn't read as the only light in the room failing.
        public static float RoomExposure = 0.85f;
        Volume dimVolume;
        ColorAdjustments dimAdjust;
        float sceneExposure = float.NaN;

        // the room goes with the picture: an exposure override (over the scene's own), log2 of its brightness
        void RoomFollows()
        {
            if (!Application.isPlaying || RoomExposure <= 0f) return;
            float ev = RoomExposure * Mathf.Log(Mathf.Clamp(Brightness, 0.2f, 1.3f), 2f);
            if (!dimVolume)
            {
                if (Mathf.Abs(ev) < 0.01f) return;
                var go = new GameObject("Failing screen exposure");
                go.transform.SetParent(transform, false);
                dimVolume = go.AddComponent<Volume>();
                dimVolume.isGlobal = true;
                dimVolume.priority = 110f;   // over the scene's grade and the CRT profile's (100)
                dimVolume.profile = ScriptableObject.CreateInstance<VolumeProfile>();
                dimAdjust = dimVolume.profile.Add<ColorAdjustments>(true);
                sceneExposure = 0f;
                foreach (var v in FindObjectsByType<Volume>(FindObjectsSortMode.None))
                    if (v != dimVolume && v.sharedProfile && v.sharedProfile.TryGet<ColorAdjustments>(out var ca) && ca.postExposure.overrideState)
                        sceneExposure = Mathf.Max(sceneExposure, ca.postExposure.value);
            }
            dimAdjust.postExposure.Override(sceneExposure + ev);
            RoomEv = ev;
            LowestRoomEv = Mathf.Min(LowestRoomEv, ev);
        }

        /// The view's exposure off the picture now, and the lowest it went (EV; tests).
        public float RoomEv { get; private set; }
        public float LowestRoomEv { get; private set; }

        /// The picture dips by `depth` for a moment (a drive seek's draw on a sagging supply).
        public void Blip(float depth) => blip = Mathf.Max(blip, Mathf.Clamp01(depth));

        /// How sick the picture is: the bar's depth (`sickLevel` 0..1), its brightness (`dim`, 1
        /// well) and size (`shrink`, 1 full), eased there over `seconds`.
        public void Degrade(float sickLevel, float dim, float shrink, float seconds)
        {
            float s = Mathf.Max(seconds, 0.01f);
            sickTo = Mathf.Clamp01(sickLevel); sickRate = Mathf.Abs(sickTo - sick) / s;
            gainTo = dim; gainRate = Mathf.Abs(gainTo - gain) / s;
            rasterTo = shrink; rasterRate = Mathf.Abs(rasterTo - raster) / s;
        }

        /// As it starts to go (as Ren types what happened): the bar comes up, the drive and fan begin.
        public void Unwell(Computer pc)
        {
            Degrade(0.45f, 0.97f, 0.996f, 5f);
            if (pc) { pc.Ail(0.25f); pc.Fan(0.975f, 4f); }
        }

        /// A brownout: the supply sags -- the picture sinks and shrinks inward over `fall` s, holds,
        /// and comes back over `rise` s a touch too bright and too big before it settles.
        public IEnumerator Brownout(float fall = 0.16f, float hold = 0.3f, float rise = 0.85f)
        {
            for (float t = 0f; t < fall; t += Time.deltaTime) { float u = t / fall; sag = u * u; yield return null; }
            sag = 1f;
            for (float t = 0f; t < hold; t += Time.deltaTime) { sag = 1f - 0.04f * Mathf.Sin(t * 40f); yield return null; }   // (the sag isn't still)
            for (float t = 0f; t < rise; t += Time.deltaTime)
            {
                float u = t / rise;
                sag = (1f - u) * (1f - u) * Mathf.Cos(u * Mathf.PI);   // down to ~-0.05 (the overshoot), then 0
                yield return null;
            }
            sag = 0f;
        }

        /// The fault (after "I think the computer pulled me in."; see the class's notes). About 6 s.
        public IEnumerator Fault(Computer pc)
        {
            // 1. it hangs: the cursor stops, the drive goes quiet. Only the rain and the fan.
            Frozen = true;
            if (pc) pc.Ail(0f);
            yield return Wait(1.6f);
            // 2. the drive tries: a seek, two, the heads clunk back -- the picture dips with each
            if (pc) pc.Click(1f);
            yield return Wait(0.22f);
            if (pc) pc.Click(0.85f);
            yield return Wait(0.16f);
            if (pc) pc.Click(0.9f);
            yield return Wait(0.42f);
            if (pc) pc.Clunk();
            yield return Wait(0.5f);
            // 3. the supply sags: a brownout, the fan slowing; an arc inside the monitor; smoke
            if (pc) pc.Fan(0.84f, 0.3f);
            StartCoroutine(Brownout());
            yield return Wait(0.2f);
            if (pc) pc.StartCoroutine(pc.Arc(transform));
            yield return Wait(0.55f);
            if (pc) { pc.Fan(0.95f, 1.4f); pc.Smoke(transform, 5f); }   // it spins back up -- not all the way
            Degrade(0.85f, 0.86f, 0.975f, 1.6f);                         // and settles worse than it was
            yield return Wait(0.8f);
            // 4. the machine says so
            gapNext = true;
            Line(FaultLines[0]);
            if (pc) pc.Click(0.8f);
            yield return Wait(1.0f);
            string retry = FaultLines[1].TrimEnd('.');
            Line(retry);
            for (int k = 1; k <= 3; k++)
            {
                yield return Wait(0.55f);
                if (pc) pc.Click(0.9f);
                Set(lines.Count - 1, retry + new string('.', k));
            }
            yield return Wait(0.45f);
            // it runs on -- sick
            Frozen = false;
            if (pc) pc.Ail(0.55f);
            Faulted = true;
        }

        /// The talk over, the machine sick (the developer's L, after the fault): as it is after it.
        public void ShowFailing(Computer pc)
        {
            sick = sickTo = 0.85f; gain = gainTo = 0.86f; raster = rasterTo = 0.975f;
            if (pc) { pc.Ail(0.3f); pc.Fan(0.95f, 0.1f); pc.Smoke(transform, 3.5f); }
            dirty = true;
        }

        float[] img;   // the rows' strokes and their bleed, as the tube draws them (Raster)

        // (Raster) the strokes with their phosphor bleed, ready to put on the tube
        void Strokes()
        {
            if (img == null || img.Length != W * H) img = new float[W * H];
            for (int k = 0; k < img.Length; k++) img[k] = Mathf.Max(lum[k], tmp[k] * 0.45f);
        }

        // the tube's picture of the rows (lum / tmp, Raster): the haze, the phosphor bleed, the
        // scanlines -- and, failing, the picture's size on the tube, the hum bar rolling slowly up
        // through it (darker, the rows in it wavering a pixel or two), the sags
        void Compose()
        {
            float t = Now, g = Brightness, size = Size, inv = 1f / size;
            float cx = W / 2f, cy = H / 2f;
            const float BarW = 58f;
            float barY = (H + BarW) - Mathf.Repeat(t * 38f, H + 2f * BarW);   // ~12 s a pass, upward
            float depth = 0.26f * sick;
            for (int y = 0; y < H; y++)
            {
                float d = (y - barY) / BarW, bar = depth > 0f ? Mathf.Exp(-d * d) : 0f;
                float rowGain = g * (1f - depth * bar);
                float wig = 1.8f * sick * bar * Mathf.Sin(y * 0.45f + t * 37f);
                float sy = cy + (y - cy) * inv;
                bool rowIn = sy >= 0f && sy <= H - 1;
                // between two source rows (the picture scaled on the tube: sampled smoothly, or the
                // pixel font's strokes come out uneven)
                int y0 = Mathf.Clamp((int)sy, 0, H - 1), y1 = Mathf.Min(y0 + 1, H - 1);
                float fy = sy - y0;
                bool exact = Mathf.Abs(inv - 1f) < 1e-4f && Mathf.Abs(wig) < 1e-3f;
                float scan = y % 3 == 0 ? 0.72f : 1f;   // scanlines
                for (int x = 0; x < W; x++)
                {
                    float v = 0f;
                    float sx = cx + (x - cx) * inv + wig;
                    if (rowIn && sx >= 0f && sx <= W - 1)
                    {
                        float s;
                        if (exact) s = img[y * W + x];
                        else
                        {
                            int x0 = (int)sx, x1 = Mathf.Min(x0 + 1, W - 1);
                            float fx = sx - x0;
                            float top = img[y0 * W + x0] + (img[y0 * W + x1] - img[y0 * W + x0]) * fx;
                            float bot = img[y1 * W + x0] + (img[y1 * W + x1] - img[y1 * W + x0]) * fx;
                            s = top + (bot - top) * fy;
                        }
                        float ex = (sx - cx) / cx, ey = (sy - cy) / cy;
                        // the lit tube's haze (sRGB: 0.2 is a dim glow once linear; 0.045 read as black)
                        v = (0.2f * (1f - 0.5f * (ex * ex + ey * ey)) + s) * rowGain;
                    }
                    byte b = (byte)(Mathf.Clamp01(v * scan) * 255f);
                    px[(H - 1 - y) * W + x] = new Color32(b, b, b, 255);   // rows top-down on screen
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false);
        }

        /// Editor snapshot: the machine failing -- the talk up to `count` lines, its error after
        /// them, the picture sick (the bar part way up), the cursor stopped.
        public void PreviewGlitch(int count)
        {
            FillTalk(count);
            gapNext = true;
            foreach (var f in FaultLines) Add(f);
            sick = 0.85f; gain = 0.86f; raster = 0.975f; fxTime = 4f;
            PreviewDraw();
            sick = sickTo = 0f; gain = gainTo = 1f; raster = rasterTo = 1f; fxTime = -1f;
            dirty = false;
        }
    }
}
