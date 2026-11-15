using UnityEngine;

namespace LastLogin
{
    /// Her steps (the sound pack's `step_wood` / `step_soft` / `step_stairs`, Sfx). On the guided
    /// walk a foot lands at each low point of its head bob (GuidedTour.StepPhase: on her own
    /// stride, never out of step with the picture); walking herself, one every 0.62 m. By surface:
    /// a footfall that rose or dropped more than 0.15 m since the last is a stair (both staircases,
    /// the porch steps); else the floor's own material -- wood on the boards and the porch, soft on
    /// carpet, runners, rugs and outside (the path, the lawn) -- and the basement's concrete soft
    /// and low. None while she sits, in a viewer or menu, on the title, or across a teleport.
    public class Footsteps : MonoBehaviour
    {
        public float stride = 0.62f;
        PlayerController pc;
        GuidedTour tour;
        Vector3 last;
        float travelled, lastStepY;
        int stepK;
        bool started, tourWalking;

        /// Steps taken (tests).
        public int Steps { get; private set; }

        void Start() { pc = GetComponent<PlayerController>(); tour = FindAnyObjectByType<GuidedTour>(); last = transform.position; lastStepY = last.y; }

        void LateUpdate()
        {
            var p = transform.position;
            var d = p - last;
            last = p;
            if (!started) { started = true; lastStepY = p.y; return; }
            float flat = new Vector2(d.x, d.z).magnitude;
            float dt = Time.deltaTime;
            if (dt <= 0f || DevPause.Paused) return;
            if (flat > 0.5f) { travelled = 0f; lastStepY = p.y; tourWalking = false; return; }   // a teleport, not a walk
            if ((pc && pc.seated > 0.05f) || (tour && tour.Seating) || Inventory.Open || StartScreen.Holding)
            { travelled = 0f; tourWalking = false; return; }
            bool walking = tour && tour.Running && tour.StepAmount > 0.05f;
            if (walking)
            {
                // on her stride: a foot lands at each low point of the walk's bob
                int k = Mathf.FloorToInt((tour.StepPhase - 0.75f * Mathf.PI) / Mathf.PI);
                if (!tourWalking) stepK = k;
                else if (k != stepK) { stepK = k; Step(p, Mathf.Lerp(0.6f, 1f, tour.StepAmount)); }
                travelled = 0f;
            }
            else
            {
                travelled += flat;
                float speed = flat / dt;
                if (travelled > stride && speed > 0.15f) { travelled = 0f; Step(p, Mathf.Clamp(speed / 1.4f, 0.55f, 1.1f)); }
            }
            tourWalking = walking;
        }

        void Step(Vector3 feet, float k)
        {
            float dy = Mathf.Abs(feet.y - lastStepY);
            lastStepY = feet.y;
            bool soft = Soft(feet);
            bool outside = !Inside(feet);
            string id; float vol, pitch = 1f;
            if (dy > 0.15f) { id = "step_stairs"; vol = 0.85f; }                    // a stair (or the porch's steps)
            else if (outside) { id = soft ? "step_soft" : "step_wood"; vol = soft ? 0.7f : 0.6f; }   // the path in the rain, the porch
            else if (feet.y < -0.6f) { id = "step_soft"; vol = 0.8f; pitch = 0.9f; }   // the basement's concrete
            else if (soft) { id = "step_soft"; vol = 0.55f; }                         // carpet, a runner, a rug
            else { id = "step_wood"; vol = 0.75f; }                                  // the boards
            Sfx.Cue(id, vol * k, pitch, 0.04f);
            Steps++;
        }

        static readonly RaycastHit[] hits = new RaycastHit[8];

        /// Carpet, a runner or a rug under her, or the outdoors: the soft steps. Else wood.
        bool Soft(Vector3 feet)
        {
            int n = Physics.RaycastNonAlloc(feet + Vector3.up * 0.4f, Vector3.down, hits, 1.2f, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue; int at = -1;
            for (int i = 0; i < n; i++)
            {
                if (hits[i].collider.transform.IsChildOf(transform)) continue;   // her own capsule
                if (hits[i].distance < best) { best = hits[i].distance; at = i; }
            }
            if (at < 0) { LastFloor = ""; return true; }
            var m = MaterialHit(hits[at]);
            LastFloor = m ? m.name : "";
            if (!m) return !Inside(feet);
            string name = m.name;
            if (name.StartsWith("ext_porch") || name.StartsWith("ext_trim")) return false;   // the porch's boards, the door's sill
            return name.Contains("carpet") || name.Contains("runner") || name.Contains("rug") || name.StartsWith("ext_");
        }

        /// The floor's material the last step was on ("" none known; tests).
        public string LastFloor { get; private set; } = "";

        /// The material of the very triangle hit: the house's floors are one mesh a storey with a
        /// submesh per material (oak, the carpets, tiles), so "has a carpet" was true everywhere.
        static Material MaterialHit(RaycastHit hit)
        {
            var col = hit.collider;
            var r = col.GetComponent<Renderer>();
            if (!r) r = col.GetComponentInParent<Renderer>();
            if (!r) return null;
            var mats = r.sharedMaterials;
            if (mats.Length == 1) return mats[0];
            if (col is MeshCollider mc && mc.sharedMesh && hit.triangleIndex >= 0)
            {
                var mesh = mc.sharedMesh;
                int idx = hit.triangleIndex * 3;
                for (int s = 0; s < mesh.subMeshCount && s < mats.Length; s++)
                {
                    var d = mesh.GetSubMesh(s);
                    if (d.topology == MeshTopology.Triangles && idx >= d.indexStart && idx < d.indexStart + d.indexCount) return mats[s];
                }
            }
            return null;
        }

        // the house's box (RainFX's)
        static bool Inside(Vector3 p) => Mathf.Abs(p.x) < 4.4f && Mathf.Abs(p.z) < 3.5f;
    }
}
