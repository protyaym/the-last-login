using UnityEngine;
using UnityEngine.InputSystem;

namespace LastLogin
{
    /// First-person walker for exploring the house. WASD + mouse, Shift to hurry, C / Ctrl to
    /// crouch (the hairclip is under Ren's desk), E or left click to open and close doors and
    /// to pick things up (Inventory).
    ///
    /// Two ways to look and aim:
    ///  * Gaze mode (the eye tracker; on by default, G toggles): the pointer is the gaze. The
    ///    view pans when the gaze rests near a screen edge (a calm zone in the middle never
    ///    moves it), and doors and items are aimed at where the gaze is, not the screen centre.
    ///  * Mouse mode: click captures the mouse, mouse-look, aim with the centre crosshair.
    /// Resting the aim on an item or a closed door for dwellSeconds picks it up / opens it.
    ///
    /// The GuidedTour can drive the player (`driven`): it then sets position and view, and
    /// only panning, aiming and dwell run here (filtered by `canInteract`).
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public Transform cam;
        public float walk = 1.6f, run = 3.2f, look = 0.09f;
        [Tooltip("Body (collision capsule) height, standing / crouched (m); the scene builder and the walk test size their capsules from it")]
        public float standHeight = 1.4f, crouchHeight = 0.65f;
        [Tooltip("Eye above the feet, standing / crouched (m); the tour and the editor snapshots use it too")]
        public float eyeHeight = 1.3f, crouchEye = 0.55f;
        [Tooltip("Eye height sitting (Ren's desk chair)")]
        public float seatedEye = 1.08f;   // sitting up at his desk: over the PC case, level with the screen
        /// 0 standing .. 1 sitting: the guided walk sits her at Ren's computer; moving stands her up.
        [System.NonSerialized] public float seated;
        /// The eye height for standing / sitting now (the tour frames from it).
        public float StandingEye => Mathf.Lerp(eyeHeight, seatedEye, Mathf.SmoothStep(0f, 1f, seated));
        [Tooltip("Seconds the aim rests on an item or a closed door before it is taken / opened (the gaze dwell)")]
        public float dwellSeconds = 1f;
        /// The world targets' dwell (items, doors, the PC, her bag and laptop, the CRT's reply pads
        /// and Copy): 1 s, was 2 (user, 2026-11-14: "in copy and many other scenes, duration for gaze
        /// reduce"). Set over the scene's saved 2 in Awake.
        public static float WorldDwell = 1f;
        [Tooltip("Off-target slips shorter than this pause the dwell instead of resetting it (eye-tracker jitter)")]
        public float dwellGrace = 0.25f;

        [Header("Gaze panning")]
        public bool gazeMode = true;
        [Tooltip("Half-size of the calm zone in the middle of the screen (fraction of the half screen, per axis)")]
        public Vector2 calmZone = new Vector2(0.5f, 0.55f);
        [Tooltip("Turn speed with the gaze at the very edge, degrees per second (yaw, pitch)")]
        public Vector2 panSpeed = new Vector2(45f, 40f);
        [Tooltip("How far the gaze may tilt the view, degrees (up, down); the tilt slows over the last 15 (mouse look keeps the full range)")]
        public Vector2 gazeTilt = new Vector2(40f, 50f);

        [Header("Gaze assist (Pickup.gazeAssist items)")]
        [Tooltip("The low-speed region reaches this far past the item's own size (fraction of the screen height)")]
        public float assistRadius = 0.16f;
        [Tooltip("How fast the eye pointer follows the gaze on the item and leaving it (1/s); coming in and outside the region it follows at once")]
        public float assistFollow = 4f;
        [Tooltip("How far the pointer leans toward the item's centre at the item (0..1); fades out to the region's edge")]
        public float assistPull = 0.4f;

        /// The guided tour is driving: no walking, no mouse capture; panning, aiming and dwell still run.
        [System.NonSerialized] public bool driven;
        /// While set, only targets it accepts can be dwelled on / used (the tour's current task).
        public System.Func<Component, bool> canInteract;

        /// What the aim rests on (a Pickup, or a closed Door), held through short slips, and its dwell 0..1.
        public Component Hovered { get; private set; }
        public float Dwell01 => Hovered ? Mathf.Clamp01(dwell / dwellSeconds) : 0f;
        /// A scripted gaze (pixels, origin bottom left): TourCapture, the tests. It wins over the
        /// eye tracker. Never "lost" while set.
        public static Vector2? GazeOverride;
        public static bool HasGaze => GazeOverride.HasValue || TobiiGaze.Active || Mouse.current != null;
        /// The eye tracker is the gaze and has lost the eyes (shut, looking away, nobody there):
        /// GazePoint is then off the screen -- no turning, no dwell.
        /// The gaze check (V) counts as lost too: its dots are not the game's to act on.
        public static bool GazeLost => !GazeOverride.HasValue && TobiiGaze.Active && TobiiGaze.Hidden;
        static readonly Vector2 Offscreen = new Vector2(-10000f, -10000f);
        /// The raw gaze (pixels, origin bottom left): GazeOverride, else the Tobii eye tracker
        /// (TobiiGaze), else the mouse pointer.
        public static Vector2 GazePoint => GazeOverride ?? (TobiiGaze.Active ? (TobiiGaze.Hidden ? Offscreen : TobiiGaze.Point)
                                                         : Mouse.current != null ? Mouse.current.position.ReadValue() : Offscreen);   // no mouse (batch mode): nowhere
        /// The eye pointer: the gaze, slowed and leaning toward an assisted item near it (UpdatePointer).
        Vector2 Pointer => pointerSet ? pointer : GazePoint;
        /// Where the aim is on screen (pixels, origin bottom left).
        public Vector2 AimScreenPoint => GazeActive && HasGaze ? Pointer : new Vector2(Screen.width / 2f, Screen.height / 2f);
        /// How deep the gaze is in an assisted item's low-speed region (0 outside, 1 on the item).
        public float AssistWeight { get; private set; }
        public bool GazeActive => gazeMode && Cursor.lockState != CursorLockMode.Locked;
        public float Pitch => pitch;

        const float Reach = 2.4f;   // how far the aim reaches (m)
        float dwell, offTarget;
        Vector2 pointer;
        bool pointerSet;
        Component lastTarget;
        bool lastNeedsLookAway;
        CharacterController cc;
        Camera camera_;
        Vector2 panVel;
        float pitch, vy, bob, eye;
        bool crouch;

        public float Yaw { get => transform.eulerAngles.y; set => transform.rotation = Quaternion.Euler(0, value, 0); }

        void Awake()
        {
            cc = GetComponent<CharacterController>();
            camera_ = cam ? cam.GetComponent<Camera>() : null;
            eye = eyeHeight;
            dwellSeconds = WorldDwell;
        }

        void Start()
        {
            if (gazeMode) { Cursor.lockState = CursorLockMode.None; Cursor.visible = false; }
        }

        public void Teleport(Vector3 p, float yaw, float pitchUp = 0f)
        {
            // a teleport (room keys, T, the tests) ends the guided walk first: it would put the
            // player back on its path
            if (driven) { var tour = FindAnyObjectByType<GuidedTour>(); if (tour) tour.Stop(); }
            cc.enabled = false;
            transform.position = p;
            Yaw = yaw;
            pitch = Mathf.Clamp(-pitchUp, -85f, 85f);
            vy = 0;
            cc.enabled = !driven;
        }

        /// The tour sets the view: yaw (degrees), pitch (+ down, like the camera), roll, eye height and offset.
        public void SetView(float yaw, float pitchDown, float roll, float eyeHeight)
        {
            Yaw = yaw;
            pitch = Mathf.Clamp(pitchDown, -85f, 85f);
            eye = eyeHeight;
            dwellSeconds = WorldDwell;
            cam.localPosition = new Vector3(0, eyeHeight, 0);
            cam.localRotation = Quaternion.Euler(pitch, 0, roll);
        }

        public void SetDriven(bool on)
        {
            driven = on;
            vy = 0;
            cc.enabled = !on;
        }

        /// Panning for this frame (degrees: x yaw right, y pitch up): mouse delta when the mouse
        /// is captured, the gaze-edge pan in gaze mode.
        public Vector2 PanInput(float dt)
        {
            var ms = Mouse.current;
            if (!HasGaze) return Vector2.zero;
            if (ms != null && Cursor.lockState == CursorLockMode.Locked) { var d = ms.delta.ReadValue() * look; return new Vector2(d.x, d.y); }
            if (!gazeMode || Inventory.PointerOverTray) { panVel = Vector2.zero; return Vector2.zero; }
            Vector2 p = GazePoint;
            // the eye tracker: eyes on the screen's very edge read a little past it (a mouse can't
            // leave the screen). Up to 15 % past an edge counts as that edge, so the edge turns the
            // view as it did with the mouse (user: "same as before"); further out is off the screen
            if (!GazeOverride.HasValue && TobiiGaze.Active && !GazeLost)
            {
                float mx = Screen.width * 0.15f, my = Screen.height * 0.15f;
                if (p.x > -mx && p.y > -my && p.x < Screen.width + mx && p.y < Screen.height + my)
                    p = new Vector2(Mathf.Clamp(p.x, 0f, Screen.width), Mathf.Clamp(p.y, 0f, Screen.height));
            }
            // gaze off the screen (or the window not focused): lost, like a tracker's lost gaze -- no turning
            if ((!Application.isFocused && !GazeOverride.HasValue) || p.x < 0 || p.y < 0 || p.x > Screen.width || p.y > Screen.height)
            { panVel = Vector2.Lerp(panVel, Vector2.zero, 1f - Mathf.Exp(-dt * 6f)); return panVel * dt; }
            var half = new Vector2(Screen.width / 2f, Screen.height / 2f);
            var o = new Vector2((p.x - half.x) / half.x, (p.y - half.y) / half.y);
            // each axis has its own band: no turn inside the calm zone, easing in toward the screen edge
            float kx = Ramp(Mathf.Abs(o.x), calmZone.x), ky = Ramp(Mathf.Abs(o.y), calmZone.y);
            // a corner pushes both ways: turning and tilting at once carried the view up to the
            // pole, where the turn spun the picture round (a spiral). The side wins; the tilt fades.
            ky *= 1f - 0.85f * kx;
            var target = new Vector2(Mathf.Sign(o.x) * panSpeed.x * Mathf.Pow(kx, 1.6f), Mathf.Sign(o.y) * panSpeed.y * Mathf.Pow(ky, 1.6f));
            panVel = Vector2.Lerp(panVel, target, 1f - Mathf.Exp(-dt * 6f));   // eased, never jerky
            var step = panVel * dt;
            // the gaze tilts only so far, slowing over the last 15 degrees
            float room = step.y > 0f ? gazeTilt.x + pitch : gazeTilt.y - pitch;   // pitch is + down
            step.y *= Mathf.Clamp01(room / 15f);
            return step;
        }

        /// 0 inside the calm half-width, easing to 1 at the screen's edge.
        static float Ramp(float a, float calm) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((a - calm) / Mathf.Max(1f - calm, 1e-3f)));

        /// The user is panning right now (gaze outside the calm zone, or mouse moving).
        public bool Panning => panVel.sqrMagnitude > 4f || (Cursor.lockState == CursorLockMode.Locked && Mouse.current != null && Mouse.current.delta.ReadValue().sqrMagnitude > 0.5f);

        void Update()
        {
            var kb = Keyboard.current; var ms = Mouse.current;
            if (kb == null || ms == null) return;
            if (DevPause.Paused) return;   // frozen: no look, walk or dwell
            // the developer's F10: the eye tracker or the mouse (it was Shift+G)
            if (kb.f10Key.wasPressedThisFrame && DevPause.Allowed) TobiiGaze.UseTracker = !TobiiGaze.UseTracker;
            if (Inventory.Open) { Hovered = null; dwell = 0; pointerSet = false; return; }   // the item viewer has the mouse and the keys

            // (G, mouse-look, is gone -- user, 2026-12-03: the pointer stands in for the eyes, always;
            // E is gone too: a click still uses what she looks at)
            bool click = ms.leftButton.wasPressedThisFrame;
            if (click && Inventory.PointerOverTray) { }   // an inventory icon
            else if (click && !gazeMode && Cursor.lockState != CursorLockMode.Locked && !driven) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
            else if (click) Interact();
            if (kb.escapeKey.wasPressedThisFrame) { Cursor.lockState = CursorLockMode.None; Cursor.visible = !gazeMode; }
            // walking, running and crouching are the developer's (user, 2026-12-03): a guest looks
            bool dev = DevPause.Allowed;

            if (driven) { UpdatePointer(Time.deltaTime); TickDwell(LookedAtTarget(), Time.deltaTime); return; }   // the tour moves and frames; aim + dwell here

            var pan = PanInput(Time.deltaTime);
            Yaw += pan.x;
            pitch = Mathf.Clamp(pitch - pan.y, -85f, 85f);

            crouch = dev && kb.cKey.isPressed;   // (Ctrl too, once)
            float targetH = crouch ? crouchHeight : standHeight;
            if (!crouch && cc.height < standHeight - 0.01f)
            {
                // don't stand up into a desk
                if (Physics.SphereCast(transform.position + Vector3.up * cc.height * 0.5f, cc.radius * 0.9f, Vector3.up, out _, standHeight - cc.height * 0.5f, ~0, QueryTriggerInteraction.Ignore))
                    targetH = cc.height;
            }
            cc.height = Mathf.MoveTowards(cc.height, targetH, Time.deltaTime * 2.5f);
            cc.center = Vector3.up * (cc.height * 0.5f);

            Vector3 input = !dev ? Vector3.zero : new Vector3((kb.dKey.isPressed ? 1 : 0) - (kb.aKey.isPressed ? 1 : 0), 0, (kb.wKey.isPressed ? 1 : 0) - (kb.sKey.isPressed ? 1 : 0));
            input = Vector3.ClampMagnitude(input, 1f);
            // sitting (at Ren's computer): the first move stands her up, then she walks
            if (seated > 0f)
            {
                if (input.sqrMagnitude > 0.01f) seated = Mathf.MoveTowards(seated, 0f, Time.deltaTime / 0.9f);
                if (seated > 0.05f) input = Vector3.zero; else seated = 0f;
            }
            float speed = crouch ? walk * 0.5f : (dev && kb.leftShiftKey.isPressed ? run : walk);
            Vector3 move = transform.TransformDirection(input) * speed;
            if (cc.isGrounded && vy < 0) vy = -4f;   // hug slopes and stairs going down
            vy += Physics.gravity.y * Time.deltaTime;
            move.y = vy;
            cc.Move(move * Time.deltaTime);

            float moving = new Vector2(cc.velocity.x, cc.velocity.z).magnitude;
            bob += moving * Time.deltaTime * 5.2f;
            float bobY = Mathf.Sin(bob) * 0.018f * Mathf.Clamp01(moving / walk);
            float crouched = Mathf.InverseLerp(standHeight, crouchHeight, cc.height);
            float stand = seated > 0f ? StandingEye : eyeHeight;
            eye = seated > 0f ? Mathf.Lerp(stand, crouchEye, crouched) : Mathf.Lerp(eye, Mathf.Lerp(eyeHeight, crouchEye, crouched), Time.deltaTime * 10f);
            cam.localPosition = new Vector3(0, eye + bobY, 0);
            cam.localRotation = Quaternion.Euler(pitch, 0, Mathf.Sin(bob * 0.5f) * 0.25f * Mathf.Clamp01(moving / walk));

            UpdatePointer(Time.deltaTime);
            TickDwell(LookedAtTarget(), Time.deltaTime);
        }

        /// The eye pointer follows the gaze, except round a selectable item with gazeAssist: there
        /// it leans toward the item's centre and is slow to leave it (a low-speed region, which
        /// also calms eye-tracker jitter on it). Both fade out toward the region's edge. Edge
        /// panning keeps the raw gaze.
        void UpdatePointer(float dt)
        {
            AssistWeight = 0f;
            if (!GazeActive || !HasGaze || camera_ == null) { pointerSet = false; return; }
            // the tracker lost the eyes: the pointer stays where they were (the torch, the aim)
            if (GazeLost) { if (!pointerSet) { pointer = new Vector2(Screen.width / 2f, Screen.height / 2f); pointerSet = true; } return; }
            Vector2 raw = GazePoint;
            if (!pointerSet) { pointer = raw; pointerSet = true; }
            Vector2 c = raw; float itemR = 0f, region = 1f;
            foreach (var p in Pickup.All)
            {
                if (!p.gazeAssist || !Selectable(p, out var pc, out float pr)) continue;
                float pReg = pr + assistRadius * Screen.height, w = AssistW(raw, pc, pr, pReg);
                if (w > AssistWeight) { AssistWeight = w; c = pc; itemR = pr; region = pReg; }
            }
            if (AssistWeight <= 0f)
            {
                // the gaze itself; just out of a region, it catches up quickly
                pointer = (pointer - raw).sqrMagnitude < 4f ? raw : Vector2.Lerp(pointer, raw, 1f - Mathf.Exp(-dt * 30f));
                return;
            }
            var target = raw + (c - raw) * (assistPull * AssistWeight);
            // slow where the pointer is near the item -- but not on its way in: slowed by the gaze's
            // place, a quick glance left the pointer stalled at the region's edge, as if the note
            // pushed it away. Coming in it eases only over the last item radius onto it.
            var move = target - pointer; var toItem = c - pointer;
            float dist = toItem.magnitude;
            float toward = move.sqrMagnitude > 0.25f && dist > 1e-3f ? Vector2.Dot(move.normalized, toItem / dist) : 0f;
            float approach = Mathf.Clamp01(toward) * Mathf.Clamp01((dist - itemR) / Mathf.Max(itemR, 1f));
            float slow = Mathf.Min(AssistW(pointer, c, itemR, region), AssistWeight) * (1f - approach);
            pointer = Vector2.Lerp(pointer, target, 1f - Mathf.Exp(-dt * Mathf.Lerp(30f, assistFollow, slow)));
        }

        /// 1 within the item's radius, easing to 0 at the region's edge.
        static float AssistW(Vector2 at, Vector2 c, float itemR, float region) =>
            1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(itemR, region, Vector2.Distance(at, c)));

        /// An item the dwell could take now: allowed, within reach, in front and in sight (the
        /// first thing toward it is the item, or what it sits on within 15 cm, as for the aim).
        /// Its centre and radius on screen (pixels).
        bool Selectable(Pickup p, out Vector2 centre, out float radius)
        {
            centre = default; radius = 0f;
            if (p.needsLookAway || (canInteract != null && !canInteract(p))) return false;
            var col = p.GetComponent<Collider>();
            var b = col ? col.bounds : new Bounds(p.transform.position, Vector3.one * 0.05f);
            var eye = camera_.transform.position;
            var to = b.center - eye;
            float dist = to.magnitude;
            if (dist > Reach || dist < 1e-3f) return false;
            var sp = camera_.WorldToScreenPoint(b.center);
            if (sp.z <= 0f) return false;
            if (Physics.Raycast(eye, to / dist, out var hit, dist, ~0, QueryTriggerInteraction.Ignore)
                && hit.collider != cc && hit.collider.GetComponentInParent<Pickup>() != p && hit.distance < dist - 0.15f) return false;
            centre = sp;
            radius = Vector2.Distance(centre, camera_.WorldToScreenPoint(b.center + camera_.transform.up * (b.extents.magnitude * 0.7f)));
            return true;
        }

        /// The dwell target under the aim: an item, a usable thing (the fuse box), else a closed
        /// door (open doors close with E / click only -- a gaze resting on an open leaf against a
        /// wall must not shut it).
        public Component LookedAtTarget()
        {
            if (GazeActive && GazeLost) return null;   // eyes shut or away: nothing is being looked at
            Component t = LookedAtPickup(out _);
            if (t == null) { var u = LookedAtUsable(); if (u != null && u.CanUse) t = u; }
            if (t == null) { var d = LookedAtDoor(out _); if (d != null && !d.locked && d.target < 0.5f) t = d; }
            if (t == null) t = DoorByHandle();
            if (t != null && canInteract != null && !canInteract(t)) t = null;
            return t;
        }

        /// A closed door whose handle the aim passes near (Door.handleRadius; user, 2026-11-14: a look
        /// at Ren's door handle opens his door). The handle's reach is a sphere, not a collider: a box
        /// round it would stand in the doorway's way and under the floor-following rays. In sight:
        /// nothing but the door itself between the eye and the handle.
        public Door DoorByHandle()
        {
            if (Door.WithHandles.Count == 0) return null;
            var ray = AimRay();
            foreach (var d in Door.WithHandles)
            {
                if (!d || d.locked || d.target >= 0.5f || d.handleRadius <= 0f) continue;
                var to = d.HandlePoint - ray.origin;
                float along = Vector3.Dot(to, ray.direction), dist = to.magnitude;
                if (along <= 0f || dist > Reach) continue;
                if ((to - ray.direction * along).sqrMagnitude > d.handleRadius * d.handleRadius) continue;
                int n = Physics.RaycastNonAlloc(ray.origin, to / dist, hits, dist, ~0, QueryTriggerInteraction.Ignore);
                bool hidden = false;
                for (int i = 0; i < n && !hidden; i++)
                    hidden = hits[i].collider != cc && hits[i].distance < dist - 0.12f && hits[i].collider.GetComponentInParent<Door>() != d;
                if (!hidden) return d;
            }
            return null;
        }

        /// Resting the aim on a target for dwellSeconds takes the item / opens the door (the
        /// eye-tracking interaction; E / click stay instant). A slip off it shorter than
        /// dwellGrace pauses the count, a longer one resets it.
        void TickDwell(Component target, float dt)
        {
            // something just used (an item put back, a door) counts again only once the look has left it
            if (lastTarget != null && lastTarget != target && (offTarget + dt) > dwellGrace) { if (lastTarget is Pickup lp) lp.needsLookAway = false; lastNeedsLookAway = false; }
            if (target != null && target != lastTarget) lastNeedsLookAway = false;
            if (target != null) lastTarget = target;
            bool waitLookAway = target is Pickup tp ? tp.needsLookAway : lastNeedsLookAway;
            if (target != null && waitLookAway) { Hovered = target; dwell = 0; offTarget = 0; return; }
            if (target != null && target == Hovered) { dwell += dt; offTarget = 0; }
            else if (target != null) { Hovered = target; dwell = dt; offTarget = 0; }
            else if (Hovered != null && (offTarget += dt) > dwellGrace) { Hovered = null; dwell = 0; }
            if (Hovered != null && dwell >= dwellSeconds) { Sfx.Confirm(); Use(Hovered); }   // (a gaze dwell completed: the soft tick)
        }

        void Use(Component t)
        {
            Hovered = null; dwell = 0;
            if (t is Pickup p) { if (Inventory.Instance != null) Inventory.Instance.PickUp(p); }
            else if (t is Usable u) { u.Use(); lastNeedsLookAway = true; }
            else if (t is Door d) { d.Toggle(); lastNeedsLookAway = true; }
        }

        static readonly RaycastHit[] hits = new RaycastHit[32];

        /// The aim ray: through the eye pointer in gaze mode, else the screen centre.
        public Ray AimRay()
        {
            if (GazeActive && camera_ != null && HasGaze) return camera_.ScreenPointToRay(Pointer);
            return new Ray(cam.position, cam.forward);
        }

        /// First hit along the aim ray, skipping the player's own capsule (looking steeply
        /// down, the ray hit it and the door prompt never showed).
        public bool Aim(out RaycastHit hit, float maxDist)
        {
            hit = default;
            bool any = false;
            var ray = AimRay();
            int n = Physics.RaycastNonAlloc(ray.origin, ray.direction, hits, maxDist, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
                if (hits[i].collider != cc && (!any || hits[i].distance < hit.distance)) { hit = hits[i]; any = true; }
            return any;
        }

        public Usable LookedAtUsable() => Aim(out var hit, Reach) ? hit.collider.GetComponentInParent<Usable>() : null;

        public Door LookedAtDoor(out RaycastHit hit)
        {
            return Aim(out hit, Reach) ? hit.collider.GetComponentInParent<Door>() : null;
        }

        /// The item under the aim. Items are small and stuck to things (a note on a monitor), so
        /// one up to 15 cm behind the first surface the ray meets still counts: its host's
        /// collider must not hide it.
        public Pickup LookedAtPickup(out RaycastHit hit)
        {
            hit = default;
            if (!Aim(out var first, Reach)) return null;
            Pickup best = null;
            var ray = AimRay();
            int n = Physics.RaycastNonAlloc(ray.origin, ray.direction, hits, Reach, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                if (hits[i].collider == cc || hits[i].distance > first.distance + 0.15f) continue;
                var p = hits[i].collider.GetComponentInParent<Pickup>();
                if (p != null && (best == null || hits[i].distance < hit.distance)) { best = p; hit = hits[i]; }
            }
            return best;
        }

        void Interact()
        {
            var p = LookedAtPickup(out _);
            if (p != null && (canInteract == null || canInteract(p)) && Inventory.Instance != null) { Hovered = null; dwell = 0; Inventory.Instance.PickUp(p); return; }
            var u = LookedAtUsable();
            if (u != null && u.CanUse && (canInteract == null || canInteract(u))) { u.Use(); return; }
            var d = LookedAtDoor(out _);
            if (d == null) d = DoorByHandle();
            if (d != null && (canInteract == null || canInteract(d))) d.Toggle();
        }
    }
}
