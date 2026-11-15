using UnityEngine;

namespace LastLogin
{
    /// Moderate dusk rain around the player, heard louder outside than in. Built at runtime
    /// (particles, a soft streak texture and a looping noise clip generated in code), so it
    /// needs no assets. The streaks are drawn after the brush-stroke filter (they are
    /// transparent), so they are soft, pale lavender strokes rather than 1-pixel lines, which the
    /// filter would erase. BuildParticles is public so editor snapshots can show the rain.
    public class RainFX : MonoBehaviour
    {
        public Transform follow;
        [Tooltip("A saved URP Particles/Unlit transparent material (made by the editor build). Referenced from the scene, it keeps the shader and its transparent variant in player builds: found with Shader.Find there, the rain drew magenta.")]
        public Material template;
        ParticleSystem ps;
        AudioSource src;
        AudioLowPassFilter muffle;
        float outside;
        /// The rain's level indoors (a share of outdoors) and how far the walls muffle it (Hz).
        public static float RainInside = 0.34f, InsideCutoff = 1600f;
        /// 0 holds the rain back (the logos before the title: LogoIntro), 1 as it is; it comes back over a second.
        public static float Duck = 1f;

        void Awake()
        {
            if (template) Template = template;
            ps = BuildParticles(transform);
            ps.Play();

            // The rain's sound is the sound pack's beds now (SfxScene: amb_rain_out / amb_rain_in,
            // held back while Duck is). Only without them: the library's rain and wind (Sfx,
            // "rain_wind"), or the noise made in code if that's missing too -- indoors quieter and
            // muffled by the walls (a low-pass).
            if (Application.isPlaying && Sfx.Has("amb_rain_out")) return;
            src = gameObject.AddComponent<AudioSource>();
            var rec = Sfx.Clip("rain_wind");
            src.clip = rec ? rec : Noise();
            src.loop = true;
            outside = rec ? Sfx.Level["rain_wind"] : 0.35f;
            src.volume = outside * Sfx.Volume;
            src.spatialBlend = 0f;
            muffle = gameObject.AddComponent<AudioLowPassFilter>();
            muffle.cutoffFrequency = 22000f;
            if (rec) src.time = 15f;   // (the recording's first seconds build up to the rain)
            src.Play();
        }

        static Material streakMat, splashMat, Template;

        public static ParticleSystem BuildParticles(Transform parent)
        {
            var go = new GameObject("Rain particles");
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 1.6f;
            main.startSpeed = 0f;
            main.startSize3D = true;
            main.startSizeX = new ParticleSystem.MinMaxCurve(0.014f, 0.022f);
            main.startSizeY = new ParticleSystem.MinMaxCurve(0.38f, 0.6f);
            main.startSizeZ = 0.014f;
            main.maxParticles = 12000;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            // dusk-lit drops: pale lavender, lighter than the sky so they read against it
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.70f, 0.72f, 0.86f, 0.22f), new Color(0.80f, 0.80f, 0.90f, 0.34f));
            var em = ps.emission; em.rateOverTime = 4800f;   // moderate rain
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(36f, 0.1f, 36f);
            sh.position = new Vector3(0, 12f, 0);
            // a light wind from the west gives the strokes a slight, steady slant
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-1.3f, -0.9f); vel.y = new ParticleSystem.MinMaxCurve(-9.8f, -8.6f); vel.z = new ParticleSystem.MinMaxCurve(0.3f, 0.5f);
            var col = ps.collision; col.enabled = true; col.type = ParticleSystemCollisionType.World; col.lifetimeLoss = 1f; col.quality = ParticleSystemCollisionQuality.Low;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.velocityScale = 0.035f; r.lengthScale = 1f;
            if (streakMat == null) streakMat = Mat(StreakTexture(), new Color(0.8f, 0.82f, 0.95f, 0.5f));
            if (streakMat != null) r.sharedMaterial = streakMat;

            // splashes where drops hit the ground, porch roof and sills
            var sgo = new GameObject("Rain splashes");
            sgo.transform.SetParent(go.transform, false);
            var sp = sgo.AddComponent<ParticleSystem>();
            sp.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var sm = sp.main;
            sm.loop = false; sm.playOnAwake = false;
            sm.startLifetime = new ParticleSystem.MinMaxCurve(0.15f, 0.3f);
            sm.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);
            sm.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.03f);
            sm.gravityModifier = 0.6f;
            sm.maxParticles = 4000;
            sm.simulationSpace = ParticleSystemSimulationSpace.World;
            sm.startColor = new Color(0.78f, 0.8f, 0.92f, 0.35f);
            var sem = sp.emission; sem.rateOverTime = 0; sem.SetBursts(new[] { new ParticleSystem.Burst(0f, 2) });
            var ssh = sp.shape; ssh.shapeType = ParticleSystemShapeType.Hemisphere; ssh.radius = 0.02f;
            var sr = sgo.GetComponent<ParticleSystemRenderer>();
            if (splashMat == null) splashMat = Mat(null, new Color(0.8f, 0.82f, 0.95f, 0.45f));
            if (splashMat != null) sr.sharedMaterial = splashMat;
            var sub = ps.subEmitters; sub.enabled = true;
            sub.AddSubEmitter(sp, ParticleSystemSubEmitterType.Collision, ParticleSystemSubEmitterProperties.InheritNothing, 0.35f);
            return ps;
        }

        static Material Mat(Texture tex, Color c)
        {
            var m = Template ? new Material(Template) : MakeTemplate();
            if (m == null) return null;
            m.name = "Rain";
            if (tex) m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", c);
            return m;
        }

        /// The particle material for another effect (Computer's sparks): additive, `c` (HDR),
        /// the soft streak -- a copy of the saved template, like the rain's.
        public static Material Glow(Color c)
        {
            var m = Mat(StreakTexture(), c);
            if (m == null) return null;
            m.name = "Glow";
            m.SetFloat("_Blend", 2f);   // additive
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            return m;
        }

        /// An alpha-blended particle material with `tex` (Computer's smoke): a copy of the saved
        /// template, like the rain's.
        public static Material Haze(Texture tex, Color c)
        {
            var m = Mat(tex, c);
            if (m != null) m.name = "Haze";
            return m;
        }

        /// The transparent particle material the streaks and splashes are copied from.
        public static Material MakeTemplate()
        {
            var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (sh == null) return null;
            var m = new Material(sh) { name = "rain_particles" };
            m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = 3000;
            return m;
        }

        /// A soft painted streak: feathered across, fading in from the tail to a fuller head.
        static Texture2D StreakTexture()
        {
            const int W = 16, H = 64;
            var t = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "rain_streak" };
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float u = (x + 0.5f) / W * 2f - 1f, v = (y + 0.5f) / H;
                    float across = Mathf.Exp(-u * u * 5f);
                    float along = Mathf.SmoothStep(0f, 1f, v / 0.7f) * Mathf.SmoothStep(0f, 1f, (1f - v) / 0.12f);
                    px[y * W + x] = new Color32(255, 255, 255, (byte)(255 * across * along));
                }
            t.SetPixels32(px);
            t.Apply();
            return t;
        }

        static AudioClip Noise()
        {
            int rate = 44100, n = rate * 4;
            var d = new float[n];
            var rng = new System.Random(7);
            float b0 = 0, b1 = 0, lp = 0;
            for (int i = 0; i < n; i++)
            {
                float w = (float)rng.NextDouble() * 2 - 1;
                b0 = 0.995f * b0 + 0.05f * w;          // pinkish body
                b1 = 0.8f * b1 + 0.2f * w;             // hiss
                lp += (b0 * 0.7f + b1 * 0.35f - lp) * 0.3f;
                float drop = rng.NextDouble() < 0.0015 ? (float)(rng.NextDouble() * 0.6) : 0f;
                d[i] = lp * 0.9f + drop * w;
            }
            // cross-fade the loop point
            int f = rate / 4;
            for (int i = 0; i < f; i++) { float t = i / (float)f; d[i] = d[i] * t + d[n - f + i] * (1 - t); }
            var clip = AudioClip.Create("rain", n - f, 1, rate, false);
            var trimmed = new float[n - f];
            System.Array.Copy(d, trimmed, n - f);
            clip.SetData(trimmed, 0);
            return clip;
        }

        void LateUpdate()
        {
            if (follow == null) return;
            var p = follow.position;
            transform.position = new Vector3(p.x, 0, p.z);
            if (!src) return;   // (the sound pack's beds play the rain)
            bool inside = Mathf.Abs(p.x) < 4.4f && Mathf.Abs(p.z) < 3.5f;
            float want = (inside ? outside * RainInside : outside) * Sfx.Volume * Duck;
            src.volume = Mathf.MoveTowards(src.volume, want, Time.unscaledDeltaTime * (Duck < 1f && src.volume > want ? 6f : 0.5f));
            if (muffle) muffle.cutoffFrequency = Mathf.MoveTowards(muffle.cutoffFrequency, inside ? InsideCutoff : 22000f, Time.deltaTime * 20000f);
        }
    }
}
