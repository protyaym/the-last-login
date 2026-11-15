using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace LastLogin
{
    /// The art direction of the house in one place: "The Default" warm gouache style
    /// (260927_Art Style) set at dusk in moderate rain. Drives the Painterly shaders' shadow
    /// colours (interior and exterior), the painted sky, fog, wetness and the cool light that
    /// each window lets into its room. HouseLights switches between Dusk and Day.
    [ExecuteAlways]
    public class PainterlyMood : MonoBehaviour
    {
        [System.Serializable]
        public class Mood
        {
            [Header("Interior shadow colour (lamp bounce)")]
            public Color intSky, intEquator, intGround;
            [Range(0, 3)] public float intIntensity = 1f;
            [Header("Exterior shadow colour (sky)")]
            public Color extSky, extEquator, extGround;
            [Range(0, 3)] public float extIntensity = 1f;
            [Tooltip("Multiplies the interior shadow colour in the basement")]
            public Color basement = Color.white;
            [Range(0, 1)] public float basementBlend = 1f;
            [Header("Sky")]
            public Color zenith, horizon, ground, glow, cloud;
            [Tooltip("Cloud undersides near the glow, lit by the low sun")] public Color cloudLit;
            [Tooltip("The sun's disc (HDR; black = no disc), just above the horizon in glowDir")] [ColorUsage(false, true)] public Color sun;
            public Vector3 glowDir = new Vector3(-0.6f, 0.05f, -0.8f);
            [Tooltip("Lower = the glow spreads wider round the horizon")] [Range(1, 32)] public float glowPower = 6f;
            [Tooltip("How high up the sky the glow reaches")] [Range(0.02f, 1f)] public float glowHeight = 0.28f;
            [Range(0, 1)] public float clouds = 0.7f;
            [Header("Atmosphere")]
            public Color fogExt; public float fogExtStart = 5f, fogExtEnd = 70f; [Range(0, 1)] public float fogExtMax = 0.85f;
            public Color fogInt; public float fogIntStart = 2f, fogIntEnd = 28f; [Range(0, 1)] public float fogIntMax = 0.2f;
            [Range(0, 1)] public float wetness = 1f;
            [Range(0, 1)] public float ao = 0.6f;
            [Header("Window light (cool sky spilling into the rooms)")]
            public Color window; public float windowIntensity = 0.35f;
        }

        public Mood dusk = Dusk(), day = Day();
        public bool isDay;
        [Tooltip("Warm wash on lit room windows from outside, when the house lights are on")]
        public Color roomGlow = new Color(1f, 0.62f, 0.32f) * 0.55f;
        public bool houseLightsOn = true;
        [Tooltip("The interior shadow fill with the power off, as a fraction of the mood's (the dark house: only dusk through the windows and the torch)")]
        [Range(0, 1)] public float unpowered = 0.6f;
        [Tooltip("Scales the warm window wash (the power-on flicker)")]
        [System.NonSerialized] public float roomGlowLevel = 1f;
        /// The power has failed for good (Ren's computer, Chapter 1): the rooms' fill all but
        /// gone -- almost pitch dark (1), not just unpowered.
        [System.NonSerialized] public float blackout;
        public Material sky;
        public List<Light> windowLights = new List<Light>();
        [Tooltip("World boxes behind room windows where the siding is cut away")]
        public List<Bounds> windowCuts = new List<Bounds>();

        [System.Serializable]
        public class RoomLift
        {
            public string room;
            public Bounds box;
            [Tooltip("Multiplies the room's shadow fill (interior ambient)")] public Color lift = Color.white;
            [Tooltip("Fade-out distance outside the box (metres)")] public float fade = 0.12f;
        }
        [Tooltip("Per-room shadow-fill lifts: brighter dark corners where the player searches")]
        public List<RoomLift> roomLifts = new List<RoomLift>();

        static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

        /// Dusk, raining, the sun just about to set. Cool lavender-blue outside (The Default's own
        /// "outside" accent colours, now the dominant key) under a sky that warms toward the west:
        /// a soft golden-orange glow low behind the rain (user: "subtle and tasteful, not
        /// overwhelming" -- it lives in one sector of the horizon and the cloud undersides, the
        /// zenith stays dusk blue), a hazy sun a breath above the horizon. The Default's red-brown
        /// shadow family inside, dimmed so the lamp pools carry each room.
        public static Mood Dusk() => new Mood
        {
            intSky = Hex("#6E5648"), intEquator = Hex("#76594C"), intGround = Hex("#8E6650"), intIntensity = 0.62f,
            extSky = Hex("#5E6CA4"), extEquator = Hex("#4C5888"), extGround = Hex("#3E4258"), extIntensity = 0.8f,
            basement = Hex("#A3A8AE"), basementBlend = 1f,
            zenith = Hex("#2A3160"), horizon = Hex("#9A8AA6"), ground = Hex("#2A2836"), glow = Hex("#F0A55C"), cloud = Hex("#4E4C6E"),
            cloudLit = Hex("#D99A78"), sun = new Color(1.25f, 1.0f, 0.68f),
            glowDir = new Vector3(-0.55f, 0.03f, -0.83f), glowPower = 3.4f, glowHeight = 0.4f, clouds = 0.74f,
            fogExt = Hex("#686894"), fogExtStart = 6f, fogExtEnd = 80f, fogExtMax = 0.7f,
            fogInt = Hex("#C88A58"), fogIntStart = 2f, fogIntEnd = 28f, fogIntMax = 0.16f,
            wetness = 1f, ao = 0.6f,
            window = Hex("#8C98D8"), windowIntensity = 0.3f,
        };

        /// The rain has stopped: late-afternoon gold, close to The Default's sunlit study.
        public static Mood Day() => new Mood
        {
            intSky = Hex("#806654"), intEquator = Hex("#8C6B57"), intGround = Hex("#B27A52"), intIntensity = 0.85f,
            extSky = Hex("#A9B2CC"), extEquator = Hex("#9C96A8"), extGround = Hex("#8C7A66"), extIntensity = 0.95f,
            basement = Hex("#A3A8AE"), basementBlend = 1f,
            zenith = Hex("#6F8CBC"), horizon = Hex("#E8D8BC"), ground = Hex("#5C5448"), glow = Hex("#FFD29A"), cloud = Hex("#C9C2CF"),
            cloudLit = Hex("#E6D2BC"), sun = Color.black,
            glowDir = new Vector3(-0.55f, 0.2f, -0.83f), glowPower = 6f, glowHeight = 0.28f, clouds = 0.45f,
            fogExt = Hex("#CDBEA8"), fogExtStart = 12f, fogExtEnd = 140f, fogExtMax = 0.55f,
            fogInt = Hex("#C88A58"), fogIntStart = 2f, fogIntEnd = 28f, fogIntMax = 0.3f,
            wetness = 0.35f, ao = 0.6f,
            window = Hex("#FFE0B0"), windowIntensity = 0.6f,
        };

        void OnEnable() => Apply(isDay);

        /// The warm wash on lit windows, seen from outside, at `level` of full (0 with the power off).
        public void SetRoomGlow(float level)
        {
            roomGlowLevel = level;
            G("_PainterlyRoomGlow", houseLightsOn ? roomGlow * (isDay ? 0.25f : 1f) * level : Color.black);
            // the rooms' shadow fill follows the power: darker with it off, back with the lights
            var m = isDay ? day : dusk;
            float k = m.intIntensity * Mathf.Lerp(unpowered, 1f, houseLightsOn ? Mathf.Clamp01(level) : 0f) * Mathf.Lerp(1f, 0.08f, blackout);
            G("_PainterlyAmbientSky", m.intSky, k, 1);
            G("_PainterlyAmbientEquator", m.intEquator, k, 1);
            G("_PainterlyAmbientGround", m.intGround, k, 1);
        }
        void OnValidate() => Apply(isDay);

        static void G(string id, Color c, float a = 1f) => Shader.SetGlobalVector(id, new Vector4(c.linear.r, c.linear.g, c.linear.b, a));
        static void G(string id, Color c, float k, float a) { var l = c.linear * k; Shader.SetGlobalVector(id, new Vector4(l.r, l.g, l.b, a)); }

        public void Apply(bool day)
        {
            isDay = day;
            var m = day ? this.day : dusk;
            G("_PainterlyAmbientSkyExt", m.extSky, m.extIntensity, 1);
            G("_PainterlyAmbientEquatorExt", m.extEquator, m.extIntensity, 1);
            G("_PainterlyAmbientGroundExt", m.extGround, m.extIntensity, 1);
            G("_PainterlyBasement", m.basement, m.basementBlend);
            G("_PainterlySkyZenith", m.zenith);
            G("_PainterlySkyHorizon", m.horizon);
            G("_PainterlyFogExt", m.fogExt, m.fogExtMax);
            Shader.SetGlobalVector("_PainterlyFogExtRange", new Vector4(m.fogExtStart, m.fogExtEnd, 0, 0));
            G("_PainterlyFogInt", m.fogInt, m.fogIntMax);
            Shader.SetGlobalVector("_PainterlyFogIntRange", new Vector4(m.fogIntStart, m.fogIntEnd, 0, 0));
            Shader.SetGlobalFloat("_PainterlyWetness", m.wetness);
            Shader.SetGlobalFloat("_PainterlyAOStrength", m.ao);
            var wmin = new Vector4[32]; var wmax = new Vector4[32];
            int wn = Mathf.Min(windowCuts.Count, 32);
            for (int i = 0; i < wn; i++) { wmin[i] = windowCuts[i].min; wmax[i] = windowCuts[i].max; }
            Shader.SetGlobalVectorArray("_PainterlyWindowMin", wmin);
            Shader.SetGlobalVectorArray("_PainterlyWindowMax", wmax);
            Shader.SetGlobalFloat("_PainterlyWindowCount", wn);
            var lmin = new Vector4[8]; var lmax = new Vector4[8]; var lcol = new Vector4[8];
            int ln = Mathf.Min(roomLifts.Count, 8);
            for (int i = 0; i < ln; i++)
            {
                var r = roomLifts[i];
                lmin[i] = r.box.min;
                lmax[i] = new Vector4(r.box.max.x, r.box.max.y, r.box.max.z, r.fade);
                lcol[i] = new Vector4(r.lift.r, r.lift.g, r.lift.b, 1);   // a plain multiplier, not a colour
            }
            Shader.SetGlobalVectorArray("_PainterlyLiftMin", lmin);
            Shader.SetGlobalVectorArray("_PainterlyLiftMax", lmax);
            Shader.SetGlobalVectorArray("_PainterlyLiftColor", lcol);
            Shader.SetGlobalFloat("_PainterlyLiftCount", ln);
            SetRoomGlow(roomGlowLevel);

            if (sky)
            {
                sky.SetColor("_Zenith", m.zenith);
                sky.SetColor("_Horizon", m.horizon);
                sky.SetColor("_Ground", m.ground);
                sky.SetColor("_Glow", m.glow);
                sky.SetColor("_CloudColor", m.cloud);
                sky.SetColor("_CloudLit", m.cloudLit);
                sky.SetColor("_Sun", m.sun);
                sky.SetFloat("_GlowPower", m.glowPower);
                sky.SetFloat("_GlowHeight", m.glowHeight);
                sky.SetVector("_GlowDir", m.glowDir);
                sky.SetFloat("_Clouds", m.clouds);
                RenderSettings.skybox = sky;
            }

            // Unity's own fog and ambient: used by what isn't painted (rain, particles, glass)
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = m.fogExt;
            RenderSettings.fogStartDistance = m.fogExtStart;
            RenderSettings.fogEndDistance = m.fogExtEnd / Mathf.Max(m.fogExtMax, 0.05f);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = m.extEquator * m.extIntensity;
            var sh = new SphericalHarmonicsL2();
            sh.AddAmbientLight(m.extEquator * m.extIntensity);
            RenderSettings.ambientProbe = sh;

            foreach (var l in windowLights)
            {
                if (!l) continue;
                l.color = m.window;
                l.intensity = m.windowIntensity;
            }
        }
    }
}
