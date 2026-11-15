using UnityEngine;

namespace LastLogin
{
    /// A cutscene's sound lifted into the game's mix (Cutscene.GainDb): its own AudioSource's filter,
    /// a gain and a peak limiter (instant attack, ~80 ms release) holding it under -1 dBFS -- the
    /// mixes sit around -28 dBFS with rare peaks at -6, so only those few are touched.
    public class CutsceneGain : MonoBehaviour
    {
        public float Gain = 1f;
        public const float Ceiling = 0.89f;   // -1 dBFS
        /// The loudest sample sent out so far (tests).
        public float Peak { get; private set; }

        float env = 1f, release;

        void Awake()
        {
            int rate = AudioSettings.outputSampleRate > 0 ? AudioSettings.outputSampleRate : 48000;
            release = 1f - Mathf.Exp(-1f / (0.08f * rate));
        }

        void OnAudioFilterRead(float[] data, int channels)
        {
            float g = Gain, peak = Peak;
            for (int i = 0; i < data.Length; i += channels)
            {
                float m = 0f;
                for (int c = 0; c < channels; c++) { float a = data[i + c] < 0f ? -data[i + c] : data[i + c]; if (a > m) m = a; }
                float want = m * g > Ceiling ? Ceiling / (m * g) : 1f;
                env = want < env ? want : env + (1f - env) * release;
                float k = g * env;
                for (int c = 0; c < channels; c++)
                {
                    float v = data[i + c] * k;
                    data[i + c] = v;
                    if (v > peak) peak = v; else if (-v > peak) peak = -v;
                }
            }
            Peak = peak;
        }
    }
}
