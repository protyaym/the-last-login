using UnityEngine;

namespace LastLogin
{
    /// What a takeable thing looks like (user: the player must see it can be picked up -- "a white
    /// streak of light passing across the surface"): every few seconds a soft white streak sweeps
    /// across the item -- soft and slow, a gentle shade beside it so it reads on pale things too.
    /// `overlay` is a copy of the item's mesh in Painterly/Sheen (drawn after the brush filter);
    /// it is off between streaks. On a child of the Pickup, so it leaves the world with the item
    /// and comes back when it is put back. Built by Editor/Sheens.cs.
    /// The guided walk shows one thing at a time (user: the note is the first clue to shine):
    /// while `Spotlit`, only `Only` streaks (and more often); otherwise every item takes its turn.
    public class Sheen : MonoBehaviour
    {
        public Renderer overlay;
        [Tooltip("Seconds from one streak to the next")]
        public float period = 5.5f;
        [Tooltip("Seconds a streak takes to cross the item")]
        public float sweep = 2.0f;
        [Tooltip("Offset (s), so the items in a room don't flash together")]
        public float phase;

        /// The guided walk's one thing at a time: only `Only` shines (none while it's null).
        public static bool Spotlit;
        public static Component Only;
        const float SpotPeriod = 3.6f;

        static readonly int ItemId = Shader.PropertyToID("_Item"), SweepId = Shader.PropertyToID("_Sweep");
        MaterialPropertyBlock mpb;
        Component item;   // the Pickup, or a Usable with a sheen too (the fuse box)

        // domain reload can be off in the editor: start every play with every item shining
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Spotlit = false; Only = null; }

        void Awake()
        {
            var pick = GetComponentInParent<Pickup>(true);
            var usable = GetComponentInParent<Usable>(true);
            item = pick ? pick : usable ? usable : GetComponentInParent<Door>(true);
        }

        void LateUpdate()
        {
            if (Spotlit && (Only == null || item != Only)) { Apply(-1f); return; }
            if (item is Usable u && !u.CanUse) { Apply(-1f); return; }   // done with: nothing to invite
            if (item is Door && !Spotlit) { Apply(-1f); return; }        // a door only as the walk's task (Ren's)
            float t = Spotlit ? Mathf.Repeat(Time.time, SpotPeriod) / sweep : Mathf.Repeat(Time.time + phase, period) / sweep;
            Apply(t <= 1f ? t : -1f);
        }

        void OnDisable() { if (overlay) overlay.enabled = false; }

        /// The streak `s` of the way across (0..1); anything else hides it.
        public void Apply(float s)
        {
            if (!overlay) return;
            bool on = s >= 0f && s <= 1f;
            overlay.enabled = on;
            if (!on) return;
            mpb ??= new MaterialPropertyBlock();
            var b = overlay.bounds;
            mpb.SetVector(ItemId, new Vector4(b.center.x, b.center.y, b.center.z, Mathf.Max(b.extents.magnitude * 0.8f, 0.02f)));
            mpb.SetFloat(SweepId, s);
            overlay.SetPropertyBlock(mpb);
        }

        /// Edit-mode snapshots: every streak at `s` (0..1 across), or none (-1).
        public static void PreviewAll(float s)
        {
            foreach (var x in FindObjectsByType<Sheen>(FindObjectsSortMode.None)) x.Apply(s);
        }
    }
}
