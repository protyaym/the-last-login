using UnityEngine;

namespace LastLogin
{
    /// A signifier stronger than the sheen (instructions P16, P18a): while the walk's task points at
    /// this item, a soft warm ring of light round it, facing the eye and breathing slowly, and a
    /// little real light on it and what's near it. Built by Editor/Sheens.cs, a child of the Pickup, so
    /// it leaves with it; off the rest of the time (and in the probes' bake).
    public class Accent : MonoBehaviour
    {
        public Pickup item;
        public Light lamp;
        public Renderer halo;
        public float ring = 0.3f, light = 0.1f;

        static readonly int IntensityId = Shader.PropertyToID("_Intensity");
        MaterialPropertyBlock mpb;
        float k;

        /// How much it's showing (tests).
        public float Level => k;

        void LateUpdate()
        {
            bool on = Sheen.Spotlit && Sheen.Only == item && !Inventory.Open;
            k = Mathf.MoveTowards(k, on ? 1f : 0f, Time.unscaledDeltaTime / 0.5f);
            Show(k * (0.78f + 0.22f * Mathf.Sin(Time.unscaledTime * 2.6f)), Camera.main);
        }

        void OnDisable() { k = 0f; if (lamp) lamp.enabled = false; if (halo) halo.enabled = false; }

        /// `level` 0..1, the ring turned to `cam`.
        public void Show(float level, Camera cam)
        {
            bool on = level > 0.005f;
            if (lamp) { lamp.enabled = on; lamp.intensity = light * level; }
            if (!halo) return;
            halo.enabled = on;
            if (!on) return;
            if (cam) halo.transform.rotation = Quaternion.LookRotation(halo.transform.position - cam.transform.position, cam.transform.up);
            mpb ??= new MaterialPropertyBlock();
            mpb.SetFloat(IntensityId, ring * level);
            halo.SetPropertyBlock(mpb);
        }

        /// Editor snapshots: only this item's (null: none).
        public static void Preview(string itemId, Camera cam)
        {
            foreach (var a in FindObjectsByType<Accent>(FindObjectsSortMode.None)) a.Show(a.item && a.item.id == itemId ? 1f : 0f, cam);
        }
    }
}
