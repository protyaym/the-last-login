using UnityEngine;

namespace LastLogin
{
    /// A hinged door. This transform is the hinge; the leaf is a child. `open` 0..1 maps to
    /// 0..openAngle degrees about the hinge's local Y.
    public class Door : MonoBehaviour
    {
        public float openAngle = 95f;
        [Range(0, 1)] public float open;
        public float target;
        public float seconds = 0.9f;
        public bool locked;
        public string label = "Door";
        [Tooltip("> 0: a pocket door that slides this far along slideAxis (local) instead of swinging")]
        public float slideDistance;
        public Vector3 slideAxis = Vector3.right;
        [Tooltip("The handle's middle, in this (hinge) transform's frame: between the two knobs")]
        public Vector3 handle;
        [Tooltip("> 0: the gaze passing within this many metres of the handle counts as on the door")]
        public float handleRadius;

        /// Doors whose handle reaches past the leaf (PlayerController.DoorByHandle).
        public static readonly System.Collections.Generic.List<Door> WithHandles = new System.Collections.Generic.List<Door>();
        void OnEnable() { if (handleRadius > 0f && !WithHandles.Contains(this)) WithHandles.Add(this); }
        void OnDisable() => WithHandles.Remove(this);
        public Vector3 HandlePoint => transform.TransformPoint(handle);

        /// Makes the handle a gaze target (`radius` metres round `local`, the hinge's frame).
        public void SetHandle(Vector3 local, float radius)
        {
            handle = local; handleRadius = radius;
            if (radius > 0f && isActiveAndEnabled && !WithHandles.Contains(this)) WithHandles.Add(this);
        }

        [SerializeField] Quaternion closedRotation = Quaternion.identity;
        [SerializeField] Vector3 closedPosition;
        [SerializeField] bool initialised;

        public void Init(float startOpen)
        {
            closedRotation = transform.localRotation;
            closedPosition = transform.localPosition;
            initialised = true;
            open = target = startOpen;
            Apply();
        }

        void Awake()
        {
            if (!initialised) { closedRotation = transform.localRotation; closedPosition = transform.localPosition; initialised = true; }
            target = open;
            Apply();
        }

        public void Toggle()
        {
            if (locked) return;
            target = target > 0.5f ? 0f : 1f;   // (its sound: SfxScene follows every door's swing)
        }

        void Update()
        {
            if (Mathf.Approximately(open, target)) return;
            open = Mathf.MoveTowards(open, target, Time.deltaTime / seconds);
            Apply();
        }

        public void SetOpen(float v) { open = target = Mathf.Clamp01(v); Apply(); }

        void Apply()
        {
            float e = open * open * (3f - 2f * open);
            if (slideDistance > 0f)
            {
                transform.localRotation = closedRotation;
                transform.localPosition = closedPosition + closedRotation * slideAxis * (slideDistance * e);
            }
            else transform.localRotation = closedRotation * Quaternion.Euler(0, openAngle * e, 0);
        }
    }
}
