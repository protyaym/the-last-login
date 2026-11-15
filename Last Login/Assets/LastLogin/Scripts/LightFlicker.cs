using UnityEngine;

namespace LastLogin
{
    /// An old bulb on a bad connection: steady most of the time, with bursts of flicker.
    [RequireComponent(typeof(Light))]
    public class LightFlicker : MonoBehaviour
    {
        public float burstEvery = 5f;
        Light l;
        float baseI, next, until;

        void Awake() { l = GetComponent<Light>(); baseI = l.intensity; next = Time.time + Random.Range(1f, burstEvery); }

        void Update()
        {
            if (Time.time > next) { until = Time.time + Random.Range(0.2f, 0.9f); next = until + Random.Range(burstEvery * 0.5f, burstEvery * 1.5f); }
            if (Time.time < until) l.intensity = baseI * (Random.value < 0.35f ? Random.Range(0.05f, 0.4f) : Random.Range(0.8f, 1.05f));
            else l.intensity = baseI * (0.97f + 0.03f * Mathf.PerlinNoise(Time.time * 3f, 0.3f));
        }
    }
}
