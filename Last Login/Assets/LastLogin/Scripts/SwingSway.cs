using UnityEngine;

namespace LastLogin
{
    /// The swing on the tree in the Satos' front yard (instructions P4): nobody on it, moving a little
    /// in the rain and wind -- never still, never quite regular. It turns round its local x (the limb).
    public class SwingSway : MonoBehaviour
    {
        public float degrees = 7f, period = 3.7f;
        Quaternion rest;

        void Awake() { rest = transform.localRotation; }

        void Update()
        {
            float t = Time.time;
            // the wind: pushes come and go
            float gust = 0.55f + 0.75f * Mathf.PerlinNoise(t * 0.13f, 3.1f);
            float a = degrees * gust * Mathf.Sin(t * 2f * Mathf.PI / period) + 1.2f * (Mathf.PerlinNoise(t * 0.4f, 9.2f) - 0.5f);
            transform.localRotation = rest * Quaternion.Euler(a, 0f, 0f);
        }
    }
}
