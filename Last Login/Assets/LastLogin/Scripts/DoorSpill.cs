using UnityEngine;

namespace LastLogin
{
    /// The cool light of Ren's monitor leaking out while his door stands ajar ("Now it's open.
    /// Just an inch."): a line in the latch slit, a wedge across the landing floor and a glow
    /// under the door (Painterly/LightSpill quads). It is the landing's only cool colour, so the
    /// eye finds the door without a marker. As the door opens the wedge swells and dissolves:
    /// the room's own light takes over.
    public class DoorSpill : MonoBehaviour
    {
        public Door door;
        public Renderer[] parts;
        public float[] intensity;
        [Tooltip("The floor wedge; it widens as the door swings")]
        public Transform wedge;

        static readonly int IntensityId = Shader.PropertyToID("_Intensity");
        MaterialPropertyBlock mpb;

        void LateUpdate()
        {
            if (parts == null) return;
            mpb ??= new MaterialPropertyBlock();
            float open = door ? door.open : 0f;
            float k = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.1f, 0.55f, open));
            // a CRT's light isn't quite still: a slow breath with a faint shiver on top
            float t = Time.time;
            k *= 1f + 0.05f * Mathf.Sin(t * 1.3f) + 0.015f * Mathf.Sin(t * 23f) * Mathf.Sin(t * 0.7f);
            if (wedge) wedge.localScale = new Vector3(1f + 3.5f * open, 1f, 1f);
            for (int i = 0; i < parts.Length; i++)
            {
                if (!parts[i]) continue;
                parts[i].enabled = k > 0.002f;
                parts[i].GetPropertyBlock(mpb);
                mpb.SetFloat(IntensityId, (intensity != null && i < intensity.Length ? intensity[i] : 1f) * k);
                parts[i].SetPropertyBlock(mpb);
            }
        }
    }
}
