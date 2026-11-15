using UnityEngine;

namespace LastLogin
{
    /// The torch is held in the right hand, and its beam is centred on the reticle: on what the
    /// eye pointer rests on (the screen centre with the mouse captured). The hand trails the eye
    /// a little -- the beam swings after a quick look, then settles on the reticle within about
    /// a tenth of a second -- so it feels held, never in the way. Runs after the camera has moved
    /// (the guided walk sets the view in LateUpdate).
    [DefaultExecutionOrder(1000)]
    public class TorchAim : MonoBehaviour
    {
        public PlayerController player;
        [Tooltip("How quickly the beam catches up with the reticle (1/s): higher = less lag")]
        public float follow = 16f;
        Light beam;
        Camera cam;
        Quaternion rot;
        bool held;

        void Awake() { beam = GetComponent<Light>(); }

        void LateUpdate()
        {
            if (!player) player = FindAnyObjectByType<PlayerController>();
            if (!player || (beam && !beam.enabled)) { held = false; return; }
            if (!cam) cam = player.cam.GetComponent<Camera>();
            var ray = cam.ScreenPointToRay(player.AimScreenPoint);
            // aim at the surface under the reticle, so the hand's offset doesn't pull the beam off it
            var at = Physics.Raycast(ray, out var hit, 40f, ~0, QueryTriggerInteraction.Ignore) ? hit.point : ray.GetPoint(20f);
            var to = at - transform.position;
            if (to.sqrMagnitude < 1e-4f) to = ray.direction;
            var want = Quaternion.LookRotation(to, Vector3.up);
            rot = held ? Quaternion.Slerp(rot, want, 1f - Mathf.Exp(-follow * Time.deltaTime)) : want;
            held = true;
            transform.rotation = rot;
        }
    }
}
