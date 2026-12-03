using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace LastLogin
{
    /// Chapter 1, "the light at the top of the stairs": a guided walk from the street to Ren's
    /// room. The walk is simulated; the player only looks around (panning with the eye
    /// tracker) and does the tasks themselves, by resting their gaze (PlayerController dwell):
    /// using the house key from the inventory, opening the front door, finding and opening the
    /// fuse box in the dark hall by torchlight (its puzzle; the power comes back), the family
    /// photo on the hall table that catches her eye in the new light (picked up, its glass
    /// wiped, Ren pointed out, put back), opening Ren's door, and in his room the clues one by
    /// one -- his note (page 47 of a book), the book on his shelf (a sketch of a headset over
    /// the page), the headset on his desk, and then the drawing of it over the desk -- whose
    /// "1 - switch the PC on" sits her down at his computer: she switches it on, it boots, the
    /// lights fail and in the dark Ren types "Who is this?". Chiro
    /// brought her torch (it is in the inventory with the key) and switches it on at the dark
    /// doorway. Only the thing the task is about shines (Sheen.Spotlit).
    ///
    /// Art direction (the camera operator's rules):
    ///  * No letterbox bars (user: the view stays the same size throughout); the player's turn
    ///    is marked by a short task line.
    ///  * The view is never yanked. During walks the look eases back toward the way the
    ///    character walks only when the player isn't panning; at tasks it stays where they put it.
    ///  * Walks accelerate and settle gently, at a slow, weighted pace (slower on the stairs);
    ///    a soft step bob while walking, a breathing sway when the character stops.
    ///  * Help is escalated, not imposed: Ren's door leaks a sliver of the monitor's cool light
    ///    onto the landing; after a while a soft edge marker points the way; only later does the
    ///    view drift a little toward the goal, and never while the player is panning.
    /// Tab skips the walk (free roam). The beats' poses come from the director's checkpoints.
    /// The room keys (SimHUD, JumpTo) start the chapter in that room, every stage before it done.
    public partial class GuidedTour : MonoBehaviour
    {
        /// Where the chapter starts: the street, or a room on the walk with every stage before
        /// it done (the hall at the fuse box, the landing at Ren's door, Ren's room at his clues).
        /// Laptop: the end at his desk -- the clues, his PC on, the talk over, the power failed, she
        /// in his chair: her bag next (the developer's L, JumpToLaptop).
        /// Where a jump (the developer's 1-7, L, the tests) picks the chapter up, in the walk's order.
        /// Basement: Route B from the hall table; Computer: in his chair at "Turn on Ren's computer";
        /// Credits: straight to the credits and the end screen.
        public enum Checkpoint { Street, Hall, Basement, Landing, RensRoom, Computer, Laptop, Credits }

        /// The developer's number keys (user, 2026-11-15; SimHUD, replacing the room keys): 1 the street
        /// by the cab, 2 into the house (the fuse box), 3 the basement, 4 Ren's door, 5 his computer,
        /// 6 her laptop, 7 the credits.
        public static readonly Checkpoint[] SceneKeys =
            { Checkpoint.Street, Checkpoint.Hall, Checkpoint.Basement, Checkpoint.Landing, Checkpoint.Computer, Checkpoint.Laptop, Checkpoint.Credits };

        public PlayerController player;
        public Door frontDoor, renDoor;
        DoorCloser doorCloser;

        /// What the player may always do during the walk, whatever the task: close the front door
        /// behind her once she's inside (DoorCloser; no effect on the story).
        bool Optional(Component c) => (doorCloser && c == doorCloser && doorCloser.CanUse) || (noteOnOffer && dadNote && c == dadNote);

        void LetCloseDoor(bool on) { if (doorCloser) doorCloser.allowed = on; }
        public HouseLights lights;
        public Inventory inventory;
        [Tooltip("Lies on the hall floor by the door; picked up in the dark")]
        public Pickup torch;
        public FuseBox fuseBox;
        [Tooltip("Face down on the hall table; it catches her eye when the lights come back")]
        public Pickup familyPhoto;
        [Tooltip("Ren's room's clues, in the order she finds them")]
        public Pickup renNote, book, headset, drawing;
        [Tooltip("Ren's PC (switched on from his chair), its screen, and the chair")]
        public Computer computer;
        public Terminal terminal;
        public Transform chair;
        [Tooltip("The newspaper cutting she looks at on the street (the search called off)")]
        public Texture2D cutting;
        [Tooltip("The cutting's other side, seen as it folds")]
        public Texture2D cuttingBack;
        [Tooltip("The cab that brought her: it pulls away from the curb as the chapter opens")]
        public Transform cab;
        [Tooltip("The chapter's end: her bag by Ren's desk, and her laptop out of it onto the desk")]
        public ChiroBag bag;
        [Tooltip("The cutscene after Ren is copied to her laptop (CutsceneSlot 'after_copy')")]
        public CutsceneSlot cutscene;
        public ChiroLaptop laptop;
        public bool playOnStart = true;
        [Tooltip("A task the visitor hasn't done after this many seconds is done for them, so nobody is stuck (user, 2026-11-11: 60 s; to be tuned in playtests). 0: never.")]
        public float autoSolveAfter = 60f;
        /// Tasks done for the visitor this session (AutoSolve), for the operator and the tests.
        public int AutoSolved { get; private set; }

        /// Enter and the developer's → (user, 2026-12-03: one key, one action; they were → and Shift+→,
        /// 2026-11-15): Enter, anyone's, does the task that's up now, as the auto-solve would
        /// (`SkipTask`; SkipKey). → (editor, dev builds, -dev only) runs the game at `FastForwardScale`
        /// until the next task comes up, the visit ends or a cutscene starts (`FastForward`), the
        /// house's sound turned down meanwhile; again, back to normal speed.
        public static float FastForwardScale = 8f;
        public bool FastForwarding { get; private set; }
        /// When Enter last skipped a task (unscaled time), for SimHUD's note.
        public static float SkippedAt = -10f;
        bool skipTask;

        public bool Running { get; private set; }
        public string BeatName { get; private set; } = "";
        /// The walk's stride for her footsteps (Footsteps): the head bob's phase (a foot lands at
        /// each low point, 0.75 pi + n pi) and how much she's walking, 0..1.
        public float StepPhase => bobPhase;
        public float StepAmount => bobAmount;
        public bool AwaitingTask => task != null;
        /// What the current task is about (a door, an item -- the house key in the tray, or the
        /// torch -- or the fuse box); null between tasks.
        public Component TaskTarget => task;

        // view: base (the operator's framing, pitch + up) and the player's panning offset on top
        float baseYaw, basePitch, offYaw, offPitch, yawLimit = 70f, pitchLimit = 35f, idle;
        // their rates (SmoothDamp): framing and relaxing ease in and out, never start or stop dead
        float yawVel, pitchVel, relaxYawVel, relaxPitchVel;
        bool relax;
        // body
        float groundY, groundVel, bobPhase, bobAmount, breathAmp, breathTarget, breathT, breath;
        bool groundInit;
        // her eye's offset from where she sits (leaning in to Ren's screen)
        Vector3 lean;
        // the cab's place at the curb; the cutting held up (raise 0..1, seconds held)
        Vector3 cabStart; Quaternion cabTurn; bool cabPlaced;
        // the laptop's place on the desk (it's built there; it comes out of the bag to it)
        Vector3 laptopHome; Quaternion laptopTurn; bool laptopPlaced;
        // her bag: where she sets it down, and while it's on her how far it's swung round in front
        Vector3 bagHome; Quaternion bagTurn; bool bagPlaced, bagCarried;
        float bagFront, bagYaw, bagYawVel;
        float cutRaise, cutT;
        // presentation
        float fade, fadeTarget, promptA, promptTarget, cueA, hoverDim = 1f;
        string prompt = "";
        Component task; float taskT;
        Vector3? cuePoint;
        float endPromptUntil;

        static Vector3 P(float x, float z) => new Vector3(x, 0f, z);

        /// The director's checkpoints (feet, view yaw, view pitch + up), also used for the
        /// editor snapshots of each scene shot.
        public static readonly (string name, Vector3 feet, float yaw, float pitchUp)[] Shots =
        {
            // just out of the cab, on the sidewalk clear of its open door, the street behind it
            ("tour_0_taxi", new Vector3(-3.75f, 0.06f, 13.55f), 31f, -1f),
            // in at the gate, turned back to the street: it pulls away from the curb
            ("tour_0_cab", new Vector3(0f, 0.035f, 12.6f), -12f, -3f),
            // looking down at the newspaper cutting in her hands
            // down to her bag, swung round in front of her: the cutting's in it
            ("tour_0a_bag", new Vector3(0f, 0.035f, 12.6f), 72f, -33f),
            ("tour_0b_cutting", new Vector3(0f, 0.035f, 12.6f), 72f, -16f),   // the way she was looking, after the cab
            // right after the cutting folds away: the swing on the tree in their yard
            ("tour_0c_swing", new Vector3(-2.4f, 0.01f, 11.7f), 253f, 4f),
            ("tour_1_arrival", new Vector3(0f, 0.035f, 12.6f), 180f, 4f),
            // the look up to the sky: toward the sun about to set, right of the house
            ("tour_1b_sky", new Vector3(0f, 0.035f, 12.6f), 204f, 18f),
            ("tour_2_front_door", new Vector3(0.052f, 0.281f, 4.673f), 180f, 8f),
            // the door open on a dark hall: her torch clicks on, its beam on the hall floor
            ("tour_3_torch_on", new Vector3(0.052f, 0.281f, 4.673f), 182f, -9f),
            // the user's T5 spot in the hall (the fuse box is on the wall behind the left shoulder)
            ("tour_3b_fuse_box_spot", new Vector3(0.257f, 0.625f, 2.318f), 160.7f, 6.2f),
            ("tour_3c_fuse_box", new Vector3(0.257f, 0.625f, 2.318f), 283f, 8f),
            // stepped back out of the front door's swing, easing it to (ajar) once the lights hold
            ("tour_4_door_ajar", new Vector3(0.12f, 0.625f, 2.15f), 357f, -12f),
            // the user's pose by the hall table: the family photo lies face down on it
            ("tour_4_family_photo", new Vector3(0.45f, 0.645f, 2.6f), 139.6f, -17.8f),
            ("tour_4_stairs", new Vector3(-0.679f, 0.655f, 2.918f), 180f, 19.1f),
            ("tour_5_landing", new Vector3(-0.597f, 3.217f, -0.368f), 228f, -2f),
            ("tour_5b_light_under_rens_door", new Vector3(-0.597f, 3.217f, -0.368f), 226f, -28f),
            ("tour_6_doorway", new Vector3(0.016f, 3.23f, -0.964f), 267.9f, -8.5f),
            // the user's spot in Ren's room: his desk, the corkboard, the bookshelf to the left
            ("tour_7_rens_room", new Vector3(-2.665f, 3.23f, -0.649f), 282.0f, -6.9f),
        };

        static (string name, Vector3 feet, float yaw, float pitchUp) Pose(string name) => System.Array.Find(Shots, s => s.name == name);

        void Start()
        {
            // (play mode enters without a domain reload: a visit's end left half done mustn't carry over)
            Ending = false; GameVolume.Apply();
            if (!player) player = FindAnyObjectByType<PlayerController>();
            if (!lights) lights = FindAnyObjectByType<HouseLights>();
            if (!inventory) inventory = FindAnyObjectByType<Inventory>();
            if (!fuseBox) fuseBox = FindAnyObjectByType<FuseBox>();
            FindTwoRoutes();   // the two routes: the basement door and Dad's finds (GuidedTourRouteB.cs)
            if (!torch || !familyPhoto || !renNote || !book || !headset || !drawing)
                foreach (var p in FindObjectsByType<Pickup>(FindObjectsInactive.Include))
                {
                    if (!torch && p.id == "torch") torch = p;
                    if (!familyPhoto && p.id == "family_photo") familyPhoto = p;
                    if (!renNote && p.id == "ren_note") renNote = p;
                    if (!book && p.id == "cream_book") book = p;
                    if (!headset && p.id == "headset") headset = p;
                    if (!drawing && p.id == "headset_drawing") drawing = p;
                }
            if (!computer) computer = FindAnyObjectByType<Computer>();
            if (!terminal) terminal = computer ? computer.terminal : null;   // Ren's CRT (not her laptop's screen)
            if (!chair) chair = GameObject.Find("Ren's desk chair")?.transform;
            if (!frontDoor) frontDoor = GameObject.Find("Front door")?.GetComponent<Door>();
            if (frontDoor && !doorCloser) doorCloser = frontDoor.GetComponent<DoorCloser>();
            if (!renDoor) renDoor = GameObject.Find("Ren's door")?.GetComponent<Door>();
            // its handle opens it too (Interior sets it; a scene built before it gets it here: the
            // knob's place in Doors.Make, a 0.78 m leaf)
            if (renDoor && renDoor.handleRadius <= 0f) renDoor.SetHandle(renDoor.handle != Vector3.zero ? renDoor.handle : new Vector3(0.712f, 0.95f, 0f), RenHandleRadius);
            if (!cab) cab = GameObject.Find("Cab")?.transform;
            if (!bag) bag = FindAnyObjectByType<ChiroBag>(FindObjectsInactive.Include);
            if (!laptop) laptop = FindAnyObjectByType<ChiroLaptop>(FindObjectsInactive.Include);
            if (bag && !bagPlaced) { bagHome = bag.transform.position; bagTurn = bag.transform.rotation; bagPlaced = true; }
            if (laptop && !laptopPlaced) { laptopHome = laptop.transform.position; laptopTurn = laptop.transform.rotation; laptopPlaced = true; }
            if (cab && !cabPlaced) { cabStart = cab.position; cabTurn = cab.rotation; cabPlaced = true; }
            if (jump.HasValue)
            {
                var (from, spawn, yaw) = jump.Value;
                jump = null;
                if (from.HasValue) Play(from.Value);
                else Roam(spawn, yaw);
            }
            else if (playOnStart) Play();
        }

        public void Play() => Play(Checkpoint.Street);

        public void Play(Checkpoint from)
        {
            StopAllCoroutines();
            StartCoroutine(Run(from));
        }

        // a room key's jump, across the reload: the checkpoint (null: free roam at spawn / yaw)
        static (Checkpoint? from, Vector3 spawn, float yaw)? jump;

        /// A room key's (or L's) jump is about to play: the title (StartScreen) stands aside.
        public static bool Pending => jump.HasValue;

        /// A room key (SimHUD): the chapter as it stands on reaching `zone`, in a freshly loaded
        /// house (nothing half-played to undo). Rooms on the walk pick it up there; the others
        /// are free roam in the house as the walk leaves the hall (power on, the photo seen).
        public static void JumpTo(RoomZones.Zone zone)
        {
            Checkpoint? from = zone.name switch
            {
                "Front hall" => Checkpoint.Hall,
                "Landing" => Checkpoint.Landing,
                "Ren's room" => Checkpoint.RensRoom,
                _ => null,
            };
            jump = (from, zone.spawn, zone.yaw);
            var scene = SceneManager.GetActiveScene();
            if (scene.buildIndex >= 0) SceneManager.LoadScene(scene.buildIndex);
            else SceneManager.LoadScene(scene.name);
        }

        /// The developer's L (SimHUD): straight to the chapter's end at Ren's desk -- every stage
        /// before it done, the talk skipped -- her bag and laptop next. A fresh house, as JumpTo.
        /// The visit from the top (the pause menu's RESTART): a fresh house, the title, the chapter
        /// from the street -- no jump pending.
        public static void Restart()
        {
            jump = null;
            Ending = false;
            GameVolume.Apply();   // the end of the visit fades it out
            var scene = SceneManager.GetActiveScene();
            if (scene.buildIndex >= 0) SceneManager.LoadScene(scene.buildIndex);
            else SceneManager.LoadScene(scene.name);
        }

        public static void JumpToLaptop() => JumpToScene(Checkpoint.Laptop);

        /// A fresh house, the chapter picked up at `to` (every stage before it done), no title.
        public static void JumpToScene(Checkpoint to)
        {
            jump = (to, Vector3.zero, 0f);
            Ending = false;
            GameVolume.Apply();   // (the end fades the sound out)
            Debug.Log($"[Tour] jump to {to}");
            var scene = SceneManager.GetActiveScene();
            if (scene.buildIndex >= 0) SceneManager.LoadScene(scene.buildIndex);
            else SceneManager.LoadScene(scene.name);
        }

        /// Free roam at `spawn`, the chapter played up to the stairs.
        void Roam(Vector3 spawn, float yaw)
        {
            SetUpChapter();
            Reach(Checkpoint.Landing);
            Finish(null);
            player.Teleport(spawn, yaw);
        }

        /// Every stage before `to`, done at once (no walk, no flicker).
        void Reach(Checkpoint to)
        {
            if (to >= Checkpoint.Hall)
            {
                if (cab) cab.gameObject.SetActive(false);   // long gone
                // the street: the torch in hand; the key used, the door opened; the torch on
                if (inventory && torch) inventory.Add(torch);
                if (frontDoor) { frontDoor.locked = false; frontDoor.SetOpen(0f); }   // opened, and shut behind her
                if (lights) lights.SetTorch(true);
                LetCloseDoor(true);   // she's in
            }
            if (to >= Checkpoint.Basement)
            {
                // the hall: the fuse box fixed, the power on, the door eased ajar, the torch off,
                // the family photo looked at
                if (fuseBox) fuseBox.SetSolved();
                if (lights) { lights.SetLights(true); lights.SetTorch(false); }
                if (frontDoor) frontDoor.SetOpen(0f);
                if (familyPhoto && familyPhoto.TryGetComponent<FramedPhoto>(out var photo)) photo.answered = true;
            }
            if (to >= Checkpoint.RensRoom && renDoor) renDoor.SetOpen(1f);   // the landing: Ren's door
            if (to >= Checkpoint.Computer)
            {
                // his clues seen: she in his chair pulled in to the desk, her bag set down beside it
                if (chair)
                {
                    chair.SetPositionAndRotation(new Vector3(-3.24f, chair.position.y, 0.03f), Quaternion.Euler(0f, -90f, 0f));
                    var box = chair.GetComponent<Collider>(); if (box) box.enabled = false;
                }
                if (bag) PutBagDown();
                if (player) player.seated = 1f;
            }
            if (to >= Checkpoint.Laptop)
            {
                // his PC on, the talk over on its screen, the power failed (only the CRT)
                if (computer && !computer.On) computer.Use();
                if (lights) { lights.SetLights(false); lights.blackout = true; lights.Apply(); }
                if (terminal) { terminal.ShowTalkEnd(); terminal.OnlyLight(); terminal.ShowFailing(computer); }
            }
        }

        /// Ends the walk and hands control back (Tab, a teleport, or the tests).
        public void Stop()
        {
            if (!Running) return;
            StopAllCoroutines();
            // free roam: the house as after the chapter -- power on, the front door unlocked
            if (lights && !lights.lightsOn && !lights.PoweringOn) lights.SetLights(true);
            if (frontDoor) frontDoor.locked = false;
            Finish(null);
        }

        /// The start of the chapter: the power is off (every house light, the porch too), the
        /// torch off (in her hand, it comes into the tray on the path), the front door shut, not
        /// locked (instructions P5: no key), the fuse box shut.
        void SetUpChapter()
        {
            if (lights) { lights.SetLights(false); lights.SetTorch(false); }
            if (frontDoor) { frontDoor.SetOpen(0f); frontDoor.locked = false; }
            LetCloseDoor(false);
            if (fuseBox) fuseBox.ResetBox();
            if (familyPhoto)
            {
                familyPhoto.gameObject.SetActive(true); familyPhoto.needsLookAway = false;
                if (familyPhoto.TryGetComponent<FramedPhoto>(out var photo)) photo.ResetPhoto();
            }
            if (inventory) { inventory.trayEnabled = false; inventory.Hold(null, 0f, 0f); }
            if (player) player.seated = 0f;
            if (cab && cabPlaced) { cab.SetPositionAndRotation(cabStart, cabTurn); cab.gameObject.SetActive(true); }
            if (cab && cab.TryGetComponent<TaxiCab>(out var cabDoor)) cabDoor.OpenDoor();   // she's just got out
            // her bag comes in with her (set down when she sits at his desk), the laptop's in it
            if (bag)
            {
                bag.ResetBag();
                bag.gameObject.SetActive(true);
                bagCarried = true; bagFront = 0f; bagYaw = baseYaw; bagYawVel = 0f;
                bag.enabledForUse = false;
                if (bag.strap) bag.strap.SetActive(false);
                if (bag.TryGetComponent<Collider>(out var bagBox)) bagBox.enabled = false;   // on her: no box to walk into
            }
            if (laptop)
            {
                laptop.ResetLaptop();
                if (laptopPlaced) laptop.transform.SetPositionAndRotation(laptopHome, laptopTurn);
                laptop.gameObject.SetActive(false);
            }
            cutRaise = cutT = 0f;
        }

        // ------------------------------------------------------------------ the chapter

        IEnumerator Run(Checkpoint from)
        {
            Running = true;
            player.SetDriven(true);
            player.canInteract = Optional;
            offYaw = offPitch = 0; groundInit = false; breathAmp = 0; lean = Vector3.zero;
            Sheen.Spotlit = true; Sheen.Only = null;   // nothing shines but the task's item

            SetUpChapter();
            Chapter = from;   // (the developer's Backspace: Back)
            var spot = Pose("tour_3b_fuse_box_spot");
            var room = Pose("tour_7_rens_room");
            if (from == Checkpoint.Credits)
            {
                // the developer's 7: the credits on black, then the end screen
                Finish(null);
                StartCoroutine(CreditsOnly());
                yield break;
            }
            if (from != Checkpoint.Street)
            {
                // a jump: the stages before it done, standing where its first beat starts
                Reach(from);
                var at = from == Checkpoint.Hall ? spot : from == Checkpoint.Basement ? Pose("tour_4_family_photo")
                       : from == Checkpoint.Landing ? Pose("tour_5_landing") : room;
                if (from >= Checkpoint.Computer)
                {
                    // in his chair, pulled in, looking at his screen
                    var feet = new Vector3(-3.24f, room.feet.y, 0.03f);
                    var to = (terminal ? terminal.ScreenCentre : feet + Vector3.left) - (feet + Vector3.up * player.StandingEye);
                    at = ("", feet, Heading(to), Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg);
                }
                Place(at.feet, at.yaw, at.pitchUp);
                fade = 0.5f; fadeTarget = 0f; breathTarget = 0.25f;
            }

            if (from == Checkpoint.Street)
            {
                // 1. Arrival: out of black onto the street in the rain, the sun about to set right of
                //    the house, every window dark. She has just got out of a cab, on the sidewalk by
                //    its open door: it shuts, she walks off, the cab pulls away from the curb, her
                //    eyes going with it a little; she looks down at the
                //    newspaper cutting in her hands -- the search for Ren called off, six months on
                //    -- lowers it and turns to the old house. Then the view lifts slowly to the
                //    sky, lingers, and settles back on the path.
                // the title first (StartScreen): black, the rain, START
                fade = 1f; fadeTarget = 1f;
                // behind the title: the street from the front gate, where the eye calibration's lights
                // come on (GazeCalibration; it's under the title's black unless that runs)
                var gate = Pose("tour_0_cab");
                Place(gate.feet, -8f, 3f);
                while (StartScreen.Holding) yield return null;
                BeatName = "Arrival";
                var arrival = Pose("tour_1_arrival");
                var street = Pose("tour_0_cab");
                var kerb = Pose("tour_0_taxi");
                Place(kerb.feet, kerb.yaw, kerb.pitchUp);
                fade = 1f; fadeTarget = 0f;
                relax = false; yawLimit = 60f; pitchLimit = 28f; breathTarget = 0.25f;
                yield return Hold(1.0f);   // (1.6: the opening shortened -- user: "time to enter house to be shorter")
                // the door she got out of swings shut, and she walks away from the kerb, in at the
                // gate; behind her the cab pulls out -- she looks back at it going
                BeatName = "Taxi door";
                var taxi = cab ? cab.GetComponent<TaxiCab>() : null;
                if (taxi) yield return taxi.CloseDoor();
                yield return Hold(0.4f);
                BeatName = "Step away";
                if (cab) StartCoroutine(CabPullsAway(3.2f));
                yield return Walk(new[] { P(-1.3f, 13.8f), P(-0.15f, 13.25f), P(street.feet.x, street.feet.z) }, 0.8f, 62f, -3f, -3f, 1.4f);
                yield return Gaze(78f, -3f, 1.6f, 1.1f, 10f, 6f);   // her eyes go with it a little
                if (cutting && inventory)
                {
                    // she swings her bag round in front of her and looks down to it; the flap lifts, and
                    // the cutting comes out, folded, and opens as she reads (instructions P25a; no hand)
                    BeatName = "Bag on the street";
                    var down = Pose("tour_0b_cutting");
                    var atBag = Pose("tour_0a_bag");
                    StartCoroutine(SwingBag(1f, 1.2f));
                    yield return LookAt(Eye() + Quaternion.Euler(-atBag.pitchUp, atBag.yaw, 0f) * Vector3.forward * 10f, 1.5f, 0.1f);   // (a chase in pitch stepped: 11 deg/s a frame)
                    if (bag) { bag.Flap(true); Sfx.Cue("bag_flap", 0.75f); }
                    yield return Hold(0.5f);
                    BeatName = "Cutting";
                    StartCoroutine(LookAt(Eye() + Quaternion.Euler(-down.pitchUp, down.yaw, 0f) * Vector3.forward * 10f, 1.9f, 0f));   // up with it
                    yield return RaiseCutting(2f, 8f);   // 8 s open to read (user, 2026-11-12; was 6.5)
                    BeatName = "Fold";
                    yield return FoldCutting(2.1f);
                    // back into the bag it goes, and the bag back to her side
                    if (bag) { bag.Flap(false); Sfx.Cue("bag_flap", 0.65f, 0.95f); }
                    StartCoroutine(SwingBag(0f, 1.3f));
                }
                // straight from the folded paper to the house (user: no look at the swing, nor up at
                // the sky -- they made the way in long; Pose "tour_0c_swing" / "tour_1b_sky" unused)
                BeatName = "The house";
                yield return LookAt(Eye() + Quaternion.Euler(-arrival.pitchUp, arrival.yaw, 0f) * Vector3.forward * 10f, 2.2f, 0.4f);
                // the walk up the front path; her torch comes to hand as the door nears
                BeatName = "Front path";
                StartCoroutine(InHand(2.6f));
                var door = Pose("tour_2_front_door");
                yield return Walk(new[] { P(0f, 9.6f), P(0.02f, 6.5f), P(0.04f, 5.25f), P(door.feet.x, door.feet.z) }, 1.0f, door.yaw, door.pitchUp, 0f, 1.2f);   // (0.8 m/s)

                // 2. The front door: it opens to her (no key: instructions P5)
                BeatName = "Front door";
                yield return DoorTask("Open the door", frontDoor, door.feet, 0.45f);

                // 3. The hall is dark. A hesitant breath on the threshold, eyes on the dark stair;
                //    then she raises her torch and clicks it on: the beam finds the hall floor
                BeatName = "Hesitation";
                breathTarget = 0.45f;
                StartCoroutine(Swell(0.75f, 0.8f));
                yield return Gaze(180f, 12f, 2.4f, 1.1f, 8f, 6f);
                BeatName = "Torch";
                var lit = Pose("tour_3_torch_on");
                yield return Gaze(lit.yaw, lit.pitchUp, 1.4f, 0.8f, 10f, 12f);
                if (lights) lights.TorchOn();
                yield return Gaze(lit.yaw, lit.pitchUp, 1.4f, 0.8f, 10f, 12f);

                // 4. In, past the door's swing, to the middle of the hall (the door stays wide open
                //    behind her until the lights are back). Somewhere here, in the dark, the fuse box
                BeatName = "Threshold";
                yield return Walk(new[] { P(0.02f, 3.9f), P(0f, 3.15f), P(0.15f, 2.6f), P(spot.feet.x, spot.feet.z) }, 0.55f, spot.yaw, spot.pitchUp, -4f, 1.0f);
                // in, she closes the door behind her (user: "after entering into house, the character
                // should close the door automatically"): she turns to it, steps back out of its swing,
                // eases it shut, and turns back to the dark hall. (It used to stand wide open until
                // the power was back, then she eased it to ajar.)
                if (frontDoor && frontDoor.target > 0.02f)
                {
                    BeatName = "Close the door";
                    yield return LookAt(DoorCentre(frontDoor), 2.2f, 0.3f);   // (1.6 s turned too hard: GuidedWalkViewIsSmooth)
                    var stand = Pose("tour_4_door_ajar");
                    yield return Walk(new[] { P(stand.feet.x, stand.feet.z) }, 0.3f, null, -12f, -12f, 0.25f, DoorCentre(frontDoor));
                    yield return CloseDoorAjar(frontDoor, 0f, 2.2f);
                    yield return Hold(0.3f);
                    // back round to the dark hall first, slowly (turning half round inside a 30 cm
                    // step was the walk's hardest turn), then the step back to the spot
                    yield return LookAt(Eye() + Quaternion.Euler(-spot.pitchUp, spot.yaw, 0f) * Vector3.forward * 5f, 2.6f, 0.2f);
                    yield return Walk(new[] { P(spot.feet.x, spot.feet.z) }, 0.3f, spot.yaw, spot.pitchUp, spot.pitchUp, 0.3f);
                }
                LetCloseDoor(true);   // (the player's own slam: nothing left to close now)
            }

            if (from <= Checkpoint.Hall)
            {
                BeatName = "Fuse box";
                Chapter = Checkpoint.Hall;
                // two lines (user, 2026-11-14): what to look for, and what it's for
                if (fuseBox && !fuseBox.Solved) yield return Task("Find the fuse box\nTurn on the electricity in the house", fuseBox, () => fuseBox.Solved, spot.feet, 0.45f, PointOf(fuseBox));
                else if (lights && !lights.lightsOn) lights.PowerOn();
                // the power comes back, uneasily: her eyes go straight to the hall's two lights as
                // they stutter on -- the dome overhead, then the pendant down the hall; then a breath
                BeatName = "Power";
                yield return LookAt(FixturePoint("Hall light"), 1.15f, 0.55f);
                yield return LookAt(FixturePoint("Back hall light"), 0.9f, 0.6f);
                while (lights && lights.PoweringOn) yield return null;
                if (fuseBox && fuseBox.Solved) Sfx.Cue("chime_done", 0.75f);   // a milestone: the house has power
                if (lights) lights.DimTorch(1f, 0.12f);   // the house's own light now: her torch sinks (instructions P17)
                // the fuse box still hangs open: she shuts it before anything else (instructions
                // P10; its door stood in the view from the stair)
                // (user: "fuse box will be closed automatically after the levers are turned on" -- it
                // was the player's task; now she shuts it herself, her eyes on it)
                if (fuseBox && fuseBox.Solved && !fuseBox.Closed)
                {
                    BeatName = "Close fuse box";
                    yield return LookAt(PointOf(fuseBox), 1.8f, 0.2f);
                    fuseBox.Use();   // solved: shutting it
                    for (float t = 0; t < 2f && !fuseBox.Closed; t += Time.deltaTime) yield return null;
                    yield return Hold(0.6f);
                }
                // the front door still stands wide open: she turns to it, steps back out of its swing
                // (inside, never in its path) and slowly eases it to, leaving it ajar
                if (frontDoor && frontDoor.target > 0.5f && !(doorCloser && doorCloser.Slamming))   // (not if the player has shut it)
                {
                    BeatName = "Door ajar";
                    LetCloseDoor(false);   // her hand is on it
                    yield return LookAt(DoorCentre(frontDoor), 2.2f, 0.3f);
                    var stand = Pose("tour_4_door_ajar");
                    yield return Walk(new[] { P(stand.feet.x, stand.feet.z) }, 0.3f, null, -12f, -12f, 0.25f, DoorCentre(frontDoor));
                    yield return CloseDoorAjar(frontDoor, 0.35f, 2.8f);
                    LetCloseDoor(true);
                    yield return Hold(0.4f);
                }
                if (lights && lights.torch) lights.SetTorch(false);   // the lights hold: she clicks the torch off (F turns it on)
                // and her eye catches the family photo lying face down on the hall table: she steps
                // to the table -- the photo is hers to pick up (wipe the dust off its glass, point out
                // Ren; she puts it back)
                var photo = familyPhoto ? familyPhoto.GetComponent<FramedPhoto>() : null;
                bool atTable = photo && !photo.answered && familyPhoto.gameObject.activeInHierarchy;
                if (atTable)
                {
                    BeatName = "Family photo";
                    // from the fuse box, round past the staircase (user: fuse box - staircase - photo;
                    // the shorter way, nearly half a circle, sometimes swung past the front door)
                    yield return LookAt(PointOf(familyPhoto), 2.0f, 0.7f, new Vector3(-0.65f, Eye().y, 1.3f));
                    var table = Pose("tour_4_family_photo");
                    yield return Walk(new[] { P(table.feet.x, table.feet.z) }, 0.4f, table.yaw, table.pitchUp, table.pitchUp, 0.35f, PointOf(familyPhoto));
                    OfferNote(true);   // Dad's note beside it: read it, and the walk goes down to the basement
                    // done with the photo -- or as soon as Dad's note has been read: the choice comes up then
                    yield return Task("Pick up the photo", familyPhoto, () => (photo.answered || NoteRead) && !Inventory.Open, table.feet, 0.4f, PointOf(familyPhoto));
                }
                else yield return Hold(0.8f);
                if (!NoteRead)
                {
                    BeatName = "Catching breath";
                    // the note still unread: a little longer, and it catches the light once (a nudge,
                    // not a task); reading it -- its viewer open -- holds the walk till it's put down,
                    // and ends the breath: the choice comes up at once
                    bool nudge = noteOnOffer && dadNote && dadNote.gameObject.activeInHierarchy;
                    if (nudge) Sheen.Only = dadNote;
                    yield return Breathe(nudge ? 6.5f : 4.5f, () => NoteRead && !Inventory.Open);
                    while (Inventory.Open) yield return null;
                    if (nudge) Sheen.Only = null;
                }
                OfferNote(false);

                // 3b. The two routes: up the stairs to Ren's room (Route A, the chapter as it was) or
                //     down the hall to the basement (Route B, "What Dad knew": GuidedTourRouteB.cs),
                //     back up to the hall after. Dad's note read: the visitor chooses (AskRoute);
                //     unread: up to Ren's room. Both go on from the stairs.
                yield return Choose();
                if (Route == "B")
                {
                    if (NoteRead) { float th = Think("Dad's note"); if (th > 0f) yield return Hold(Mathf.Min(th + 0.3f, 4f)); }
                    yield return RouteB();
                }

                // 4. The stairs: turn to them, look up to the light, climb slowly. From the hall table
                //    they are behind her: she turns to them first (a walk turning her half round
                //    flipped its framing mid-turn), then crosses to the stair foot
                BeatName = "Stairs";
                if (upFromBasement) { }   // Route B came up all the way to Ren's door in one walk (RouteB)
                else if (atTable)
                {
                    yield return LookAt(new Vector3(-0.6f, Eye().y, 2.45f), 1.8f, 0.2f);
                    // round the south of the ajar door's edge (its leaf ends near -0.28, 2.83)
                    yield return Walk(new[] { P(0.05f, 2.5f), P(-0.45f, 2.58f), P(-0.679f, 2.918f) }, 0.5f, 180f, 19.1f, -2f, 1.1f);
                }
                else yield return Walk(new[] { P(0.28f, 2.55f), P(-0.15f, 2.92f), P(-0.679f, 2.918f) }, 0.5f, 180f, 19.1f, -2f, 1.1f);
                if (!upFromBasement)
                {
                    yield return Hold(1.8f);
                    // the climb, the lights uneasy round her (instructions P11)
                    if (lights) lights.Flicker(ClimbZones, 9.5f, 0.8f, 0.7f);
                    yield return Walk(new[] { P(-0.65f, 2.3f), P(-0.65f, 1.0f), P(-0.63f, 0.1f), P(-0.597f, -0.368f) }, 0.42f, 190f, -1f, 14f, 1.4f);
                }
            }

            if (from == Checkpoint.Basement)
            {
                // the developer's 3: Route B from the hall table -- down to Dad's workshop and back up
                // to Ren's door in one walk (no note, no choice)
                Route = "B"; RouteReason = "jump to the basement";
                Debug.Log("[Tour] route B (jump to the basement)");
                yield return RouteB();
            }

            if (from <= Checkpoint.Landing)
            {
                // 5. The landing: open Ren's door (its light leaks onto the floor)
                BeatName = "Landing";
                Chapter = Checkpoint.Landing;
                // at the top she turns to his door (instructions P12a: the climb used to leave her
                // facing the other way down the landing)
                // (Route B's walk up already ends facing it: no stop, user 2026-11-13)
                if (renDoor && !upFromBasement) yield return LookAt(DoorCentre(renDoor), 1.7f, 0.25f);
                // the pause once it's open -- the swing, then the held look from the doorway below --
                // 0.8x what it was (user, 2026-11-13: 0.9 + 2.4 s)
                yield return DoorTask("Open Ren's door", renDoor, Pose("tour_5_landing").feet, 0.4f, 0.72f);

                // 6. Step back to take in the doorway, then go in
                BeatName = "Doorway";
                var doorway = new Vector3(-1.30f, Pose("tour_6_doorway").feet.y + 1.0f, -1.01f);
                yield return Walk(new[] { P(-0.3f, -0.72f), P(0.016f, -0.964f) }, 0.45f, 267.9f, -8.5f, -10f, 0.8f, doorway);
                yield return Hold(1.92f);
                BeatName = "Into Ren's room";
                if (lights) lights.Flicker(RensRoom, 4f, 0.85f, 0.6f);   // his room's light doesn't want her there (instructions P14)
                yield return Walk(new[] { P(-0.6f, -1.0f), P(-1.3f, -1.03f), P(-2.0f, -0.88f), P(room.feet.x, room.feet.z) }, 0.5f, room.yaw, room.pitchUp, -6f, 1.0f);
            }

            if (from == Checkpoint.Laptop)
            {
                yield return Hold(1f);
                yield return LaptopEnd();
                Finish(null);
                StartCoroutine(EndOfVisit());
                yield break;
            }

            // 7. Ren's room, from the user's spot by his desk: the clues one at a time, each the
            //    only thing that shines -- his note (page 47, Theory of Digitization), the book
            //    on his shelf (a sketch of a headset over the page), the headset on the desk
            if (from < Checkpoint.Computer)   // (the developer's 5: his clues seen, she's in his chair)
            {
                BeatName = "Ren's room";
                var uneasy = StartCoroutine(RoomUnease());
                yield return Hold(1.2f);
                yield return Clue("Ren's note", "Read Ren's note", renNote, room.feet);
                yield return Clue("The book", "Find page 47", book, room.feet);
                yield return Clue("Headset", "Pick up the headset", headset, room.feet);
                // 8. She puts it together: her eyes go up to the drawing pinned over the desk
                if (drawing && drawing.gameObject.activeInHierarchy)
                {
                    BeatName = "Drawing";
                    yield return Hold(0.6f);
                    yield return LookAt(PointOf(drawing), 1.6f, 0.6f);
                    yield return Clue("Drawing", "Find the drawing on the notice board", drawing, room.feet);
                }
                StopCoroutine(uneasy);
            }

            Chapter = Checkpoint.Computer;
            // 9. "1 - switch the PC on": she looks down at his computer, sits slowly in his chair
            //    and pulls herself in to the desk; switching it on is the player's
            if (computer && !computer.On && chair)
            {
                var screen = terminal ? terminal.ScreenCentre : PointOf(computer);
                if (from < Checkpoint.Computer)
                {
                    BeatName = "Ren's chair";
                    // she will be in it: its box off now, or walking up beside it the floor-following
                    // ray landed on its seat and lifted her to chair height
                    var chairBox = chair.GetComponent<Collider>();
                    if (chairBox) chairBox.enabled = false;
                    yield return LookAt(PointOf(computer), 1.4f, 0.5f);
                    // to the chair's left as she faces the desk (user, 2026-11-13: it was its right)
                    yield return Walk(new[] { P(-2.84f, -0.44f) }, 0.4f, null, -2f, -4f, 0.3f, screen);
                    yield return SitAtDesk(screen);
                }
                else yield return Hold(0.8f);
                BeatName = "Computer";
                yield return Task("Turn on Ren's computer", computer, () => computer.On, player.transform.position, 0f, PointOf(computer));
                Sfx.CueLater("chime_done", 0.3f, 0.6f);   // a milestone, under the machine waking

                // 10. It boots on the CRT; the house's lights stutter and give out -- she turns to
                //     the ceiling light, and all of a sudden it's dark. Only the CRT glows. Then
                //     DOORWAY's prompt, and someone types.
                BeatName = "Boot";
                if (terminal) StartCoroutine(terminal.Boot());
                yield return LookAt(screen, 1.2f, 6.2f);   // DOORWAY loading (user: 2 s longer)
                BeatName = "Blackout";
                if (lights) lights.PowerFail();
                yield return Hold(0.5f);
                yield return LookAt(FixturePoint("Ren's room light"), 1.9f, 0.2f);
                while (lights && lights.PoweringOff) yield return null;
                if (terminal) terminal.OnlyLight();
                yield return Hold(1.6f);
                yield return LookAt(screen, 1.9f, 0.4f);
                BeatName = "Ren";
                if (terminal) yield return terminal.Cli();
                yield return Hold(2f);

                // 11. She answers him. She leans in to the screen -- half the distance: it fills
                //     twice as much of her view -- and they talk (Terminal.Talk), each line after
                //     a pause to read the last (user: no Enter to give); then she sits back
                if (terminal)
                {
                    BeatName = "Conversation";
                    yield return Lean((terminal.ScreenCentre - Eye()) * 0.5f, 2.4f);
                    for (int i = 0; i < Terminal.Talk.Length; i++)
                    {
                        // 12. "I think the computer pulled me in." -- as he types it the machine starts
                        //     to go (a hum bar on the tube, the drive seeking now and then, the fan
                        //     wavering); then it fails (user, 2026-11-13: realistic, concerning -- it
                        //     was sparks and strobing lights): it hangs, the drive tries and clunks,
                        //     a brownout, an arc inside the monitor, smoke from its vents, READ FAULT
                        //     ON DRIVE C (TerminalFailing). Her view stays as it is; nothing moves.
                        if (i == Terminal.SurgeAfter)
                        {
                            BeatName = "Failing";
                            yield return terminal.Fault(computer);
                            BeatName = "Conversation";
                        }
                        if (Terminal.Skip(i)) continue;   // a slot merged into the line before
                        // Chiro's inner voice, in the pause before her next line (instructions P22)
                        float? pause = null;
                        foreach (var (before, thought) in Voice.Thoughts)
                            if (before == i)
                            {
                                yield return Hold(Voice.Think("thought_" + before, thought) + 0.25f);
                                pause = 0.35f;
                            }
                        System.Action starting = null;
                        if (i == Terminal.SurgeAfter - 1)
                            starting = () => terminal.Unwell(computer);
                        // V2 (Terminal.ReplyChoices): at some of her lines the visitor picks what
                        // she says -- two replies on the screen, a rest of the eyes on one
                        string other = Terminal.Alternative(i);
                        bool single = other == null && Terminal.OneButton(i);   // her line alone, one button (no choice)
                        string chosen = null;
                        if (other != null || single)
                        {
                            BeatName = "Reply";
                            yield return Hold(pause ?? 0.6f);
                            if (single) terminal.OfferReplies(Terminal.Talk[i].text);
                            else terminal.OfferReplies(Terminal.Talk[i].text, other);
                            // reading first: the SAY pads come on once there's been time to read
                            // both (user, 2026-11-13: a reply was picked while still being read)
                            while (!terminal.RepliesLive) yield return null;
                            var first = terminal.ReplyButtons.Count > 0 ? terminal.ReplyButtons[0] : null;
                            yield return Task(single ? "Answer Ren" : "Choose what to say", first, () => terminal.Replied >= 0, player.transform.position, 0f, terminal.ScreenCentre, c => c is ScreenButton);   // (no chime: the talk goes on)
                            if (terminal.Replied == 1) chosen = other;
                            Replies.Add(terminal.Replied);
                            BeatName = "Conversation";
                            pause = 0.3f;
                        }
                        yield return terminal.Say(i, starting, pause, chosen);
                    }
                    if (computer) computer.Ail(0.35f);   // still failing, a little quieter: her laptop now
                    yield return Hold(2.5f);
                    BeatName = "Sitting back";
                    yield return Lean(Vector3.zero, 2.2f);
                }
                yield return Hold(1f);

                yield return LaptopEnd();
                Finish(null);   // she stays in his chair
                StartCoroutine(EndOfVisit());   // ... and the booth goes back to the title for the next visitor
                yield break;
            }
            Finish("Look around Ren's room");
        }

        // ------------------------------------------------------------------ the end of the visit

        /// The end of the visit (user, 2026-11-14: "after the last message, a slow fade to black,
        /// then back to the title after about 30 s"): the picture and the sound go down together
        /// over `EndFadeSeconds`, the screen stays black; with the closing cutscene (Cutscene.Closing),
        /// `ClosingAfterBlack` of black, the cutscene, the credits, `EndMenuAfter` of black -- then
        /// (user, 2026-11-15) **the end screen: RESTART or EXIT** (PauseMenu.ShowEnd), no return to
        /// the title by itself. Without the cutscene and credits (tests, -noCutscenes) the end screen
        /// comes `EndToTitleSeconds` after Ren's last message.
        public static float EndFadeSeconds = 5f, EndToTitleSeconds = 30f;
        public static float ClosingAfterBlack = 1.2f;
        /// True from the start of the fade until the reload: no reticle, nothing to look at.
        public static bool Ending { get; private set; }
        float lastMessageAt = -1f, fadeSeconds = 2.6f;

        IEnumerator EndOfVisit()
        {
            Ending = true;
            BeatName = "The end";
            if (player) player.canInteract = c => false;   // nothing to take or open in the dark
            if (lastMessageAt < 0f) lastMessageAt = Time.time;
            var closing = Cutscene.Prepare(Cutscene.Closing);   // ready by the time the picture is black
            fadeSeconds = EndFadeSeconds; fadeTarget = 1f;
            float volume = AudioListener.volume;
            for (float t = 0; t < EndFadeSeconds; t += Time.deltaTime)
            {
                AudioListener.volume = volume * (1f - Mathf.SmoothStep(0f, 1f, t / EndFadeSeconds));
                yield return null;
            }
            AudioListener.volume = 0f;
            if (closing)
            {
                // the closing cutscene (user, 2026-11-14: "at the very end"), out of the black and
                // back into it; then a breath of black and the title for the next visitor
                for (float t = 0; t < ClosingAfterBlack; t += Time.unscaledDeltaTime) yield return null;
                closing.Play(false);
                while (closing && !closing.Done) yield return null;
                yield return RollCredits();
                for (float t = 0; t < EndMenuAfter; t += Time.unscaledDeltaTime) yield return null;
                Debug.Log($"[Tour] the visit is over ({Time.time - lastMessageAt:0.0} s after the last message, the closing cutscene played)");
                yield return EndMenu();
                yield break;
            }
            yield return RollCredits();
            if (Credits.Skip || Cutscene.Skip) { while (Time.time < lastMessageAt + EndToTitleSeconds) yield return null; }   // (no credits: the black as long as before)
            else for (float t = 0; t < EndMenuAfter; t += Time.unscaledDeltaTime) yield return null;
            Debug.Log($"[Tour] the visit is over ({Time.time - lastMessageAt:0.0} s after the last message)");
            yield return EndMenu();
        }

        /// The developer's 7: the credits straight away on black, then the end screen.
        IEnumerator CreditsOnly()
        {
            Chapter = Checkpoint.Credits;
            Ending = true;
            if (player) player.canInteract = c => false;
            fade = fadeTarget = 1f;
            AudioListener.volume = 0f;   // as after the end's fade (the credits are silent)
            yield return null;
            if (Credits.Skip || Cutscene.Skip) Debug.Log("[Tour] no credits here (off): the end screen");
            else yield return RollCredits();
            for (float t = 0; t < EndMenuAfter; t += Time.unscaledDeltaTime) yield return null;
            yield return EndMenu();
        }

        /// A breath of black after the credits, then the end screen.
        public static float EndMenuAfter = 1.2f;

        /// Not back to the title by itself any more (user, 2026-11-15): RESTART or EXIT (PauseMenu's end
        /// screen), waiting as long as it takes. Without the menu (none in the scene): the title.
        IEnumerator EndMenu()
        {
            var menu = PauseMenu.Instance;
            if (!menu) { ToTitle(); yield break; }
            BeatName = "End menu";
            menu.ShowEnd();
            fade = fadeTarget = 0f;   // the screen's own black: the tour's fade is IMGUI and would cover its buttons
            GameVolume.Apply();       // (silent anyway; the title's dwell tick and the next visit hear it)
        }

        /// The credits after the outro (user, 2026-11-15), on the black; off where the cutscenes are
        /// (tests, the audio audit, -tourCapture, -noCutscenes).
        IEnumerator RollCredits()
        {
            if (Cutscene.Skip || Credits.Skip) yield break;
            BeatName = "Credits";
            Chapter = Checkpoint.Credits;
            var roll = Credits.Play();
            while (roll && !roll.Done) yield return null;
        }

        /// The house from the top, at the title, for the next visitor (the end of the visit, and the
        /// pause menu's RESTART): no route kept, time and sound running.
        public static void ToTitle()
        {
            Ending = false;
            GameVolume.Apply();
            DevPause.Menu(false);
            PresetRoute = null;
            StartScreen.Skip = false;
            Restart();
        }

        /// The replies the visitor picked in the talk, in order (0 the first, 1 the second; V2).
        public readonly System.Collections.Generic.List<int> Replies = new System.Collections.Generic.List<int>();

        void Finish(string line)
        {
            Running = false; task = null; cuePoint = null; BeatName = "";
            LetCloseDoor(false);   // free roam: E / click open and close it as any door
            Sheen.Spotlit = false; Sheen.Only = null;   // every takeable thing shines again
            if (inventory) { inventory.trayEnabled = true; inventory.Hold(null, 0f, 0f); }
            if (cab) cab.gameObject.SetActive(false);
            if (computer) { computer.Ail(0f); if (terminal) computer.Smoke(terminal.transform, 0f); }
            if (bag && bagCarried) { bagCarried = false; bag.gameObject.SetActive(false); }   // skipped: off with her
            fadeTarget = 0f; breathTarget = 0f;
            if (line != null) { prompt = line; promptTarget = 1f; endPromptUntil = Time.time + 4.5f; }
            else promptTarget = 0f;
            if (player)
            {
                player.canInteract = null;
                player.SetView(baseYaw + offYaw, -(basePitch + offPitch + breath * 0.7f), 0f, player.StandingEye + breath * 0.012f);
                player.SetDriven(false);
            }
        }

        // ------------------------------------------------------------------ beats

        IEnumerator Hold(float seconds)
        {
            for (float t = 0; t < seconds; t += Time.deltaTime) yield return null;
        }

        /// Stopped, catching their breath: a slow, deep sway that settles; free panning.
        IEnumerator Breathe(float seconds, System.Func<bool> until = null)
        {
            relax = false; breathTarget = 0.3f;
            StartCoroutine(Swell(1f, 0.9f));
            for (float t = 0; t < seconds && (until == null || !until()); t += Time.deltaTime) yield return null;
        }

        /// The breathing deepens to `to` over `over` seconds, eased, mid-breath: neither the phase
        /// nor the depth jumps (a sway restarted while one was running jolted the view).
        IEnumerator Swell(float to, float over)
        {
            float from = breathAmp;
            for (float t = 0; t < over; t += Time.deltaTime)
            {
                breathAmp = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / over));
                yield return null;
            }
        }

        /// The player's turn: `target` (a door, an item, the fuse box) by resting the gaze on it,
        /// until `done`. Free panning, a little movement (WASD within `leash` metres), escalating
        /// help toward `cue`. Waits while the item viewer or the puzzle is up.
        IEnumerator Task(string line, Component target, System.Func<bool> done, Vector3 anchor, float leash, Vector3 cue, System.Func<Component, bool> allow = null)
        {
            if (target == null) yield break;
            EndFastForward();   // the developer's → runs up to here
            task = target; taskT = 0f;
            relax = false; yawLimit = 125f; pitchLimit = 40f; breathTarget = 0.25f;
            prompt = line; promptTarget = 1f;
            cuePoint = cue;
            Sheen.Only = target;   // the task's thing is the one that shines
            var allowed = allow ?? (c => c == target);   // (a choice: either of its targets)
            player.canInteract = c => allowed(c) || Optional(c);
            // nobody is stuck in the booth: past autoSolveAfter the task is done for them (time in
            // its viewer or puzzle counts too, but opening one gives them at least 20 s inside)
            float stuck = 0f; bool wasOpen = false, solving = false;
            skipTask = false;
            while (!done())
            {
                if (!solving && skipTask) { solving = true; StartCoroutine(AutoSolve(target, true)); }   // Enter
                skipTask = false;
                stuck += Time.deltaTime;
                if (Inventory.Open && !wasOpen && autoSolveAfter > 0f) stuck = Mathf.Min(stuck, autoSolveAfter - 20f);
                wasOpen = Inventory.Open;
                if (!solving && autoSolveAfter > 0f && stuck >= autoSolveAfter) { solving = true; StartCoroutine(AutoSolve(target)); }
                if (Inventory.Open) { yield return null; continue; }
                float dt = Time.deltaTime;
                taskT += dt;
                Leash(anchor, leash, dt);
                // only after a long search, and never while the player is panning: drift a little
                if (taskT > 12f && !player.Panning && idle > 1.5f)
                    Frame(Heading(cue - Eye()) - offYaw, basePitch, 0.8f, 9f, 10f, dt);
                else Glide(dt);
                yield return null;
            }
            player.canInteract = Optional;
            task = null; cuePoint = null; promptTarget = 0f;
            Sheen.Only = null;
            // (no chime here: the chime is for the four milestones only -- the power back, his PC on, the
            // laptop connected, the copy -- user, 2026-11-14, the sound pack's rule)
        }

        /// The visitor hasn't done the task in autoSolveAfter: it's done for them, as they would --
        /// the door opens, the item comes up in the viewer and is kept, the puzzle solves itself
        /// (the fuse, the levers, the cable, the photo's dust and Ren), the button is pressed (the
        /// first of a choice). Whatever viewer or puzzle they have open is finished first.
        IEnumerator AutoSolve(Component target, bool byKey = false)
        {
            if (byKey) Debug.Log($"[Tour] '{BeatName}' skipped (Enter)");
            else
            {
                AutoSolved++;
                Debug.Log($"[Tour] '{BeatName}' done for the visitor after {autoSolveAfter:0} s");
            }
            var inv = inventory;
            if (inv && Inventory.Open)
            {
                if (inv.PuzzleOpen) inv.Fuses.SolveAll();
                else if (inv.CableOpen) inv.Cable.SolveAll();
                else if (inv.PhotoOpen) inv.Photo.SolveAll();
                else if (inv.ItemOpen) inv.Primary();
                yield break;
            }
            switch (target)
            {
                case Door d:
                    if (d.target < 0.5f) d.Toggle();
                    break;
                case Pickup p when inv:
                    inv.PickUp(p);
                    yield return null;
                    if (inv.PhotoOpen) { inv.Photo.SolveAll(); break; }
                    for (float t = 0f; t < 2.5f && inv.ItemOpen; t += Time.deltaTime) yield return null;   // a moment to see it
                    if (inv.ItemOpen) inv.Primary();
                    break;
                case FuseBox f:
                    if (!f.Solved && inv) { f.Use(); for (float t = 0f; t < 3f && !inv.PuzzleOpen; t += Time.deltaTime) yield return null; if (inv.PuzzleOpen) inv.Fuses.SolveAll(); }
                    else f.Use();
                    break;
                case ChiroLaptop l:
                    if (inv) { l.Use(); for (float t = 0f; t < 3f && !inv.CableOpen; t += Time.deltaTime) yield return null; if (inv.CableOpen) inv.Cable.SolveAll(); }
                    break;
                case Usable u:
                    if (u.CanUse) u.Use();
                    break;
            }
        }

        /// She sits at Ren's computer: the chair swivels to the desk and rolls under her as she
        /// lowers onto it (slowly), then she pulls herself in; her eyes stay on the screen.
        /// 13. "There's a laptop in my bag": her laptop. Her eyes go to her bag on the floor by the desk (her
        ///     right); opening it is the player's -- the laptop comes out onto the desk, to the right
        ///     of his keyboard, and its lid opens; connecting it to his PC is the player's too (its
        ///     back panel close up: the cable's plug into the port it fits, CablePuzzle) -- the cable
        ///     runs from it to the back of his PC. (The walk's end, and the developer's L.)
        IEnumerator LaptopEnd()
        {
            Chapter = Checkpoint.Laptop;
            if (!bag || !laptop) yield break;
            BeatName = "Bag";
            if (!bag.gameObject.activeSelf) bag.gameObject.SetActive(true);
            // in the dark she clicks her torch on (it follows her eyes): the bag, then the laptop
            if (lights && !lights.torch) lights.TorchOn();
            yield return LookAt(PointOf(bag), 1.8f, 0.3f);
            yield return Task("Open your bag", bag, () => bag.Opened, player.transform.position, 0f, PointOf(bag));
            BeatName = "Laptop out";
            yield return TakeOutLaptop();   // (it turns her eyes too: they follow it out and lead it onto the desk)
            BeatName = "Laptop";
            yield return Task("Connect the laptop to Ren's PC", laptop, () => laptop.Connected && !Inventory.Open, player.transform.position, 0f, PointOf(laptop));
            Sfx.Cue("chime_done", 0.75f);   // a milestone: the link is made
            yield return UseDadsCable();   // Route B: the cable was Dad's -- it leaves her bag, she thinks of him
            yield return Hold(1f);

            // 14. Ren's files. With her laptop on the link his screen turns to a window (TerminalGui):
            //     her eyes go back to it, she leans in; Copy or Delete is the player's choice, by
            //     gaze. Copy: "Transfer Files...", his folder to hers, "Copy successful." Delete: the
            //     tube switches off, black. Then she sits back.
            if (!terminal) yield break;
            BeatName = "Transfer";
            var glass = terminal.ScreenCentre;
            yield return LookAt(glass, 1.5f, 0.2f);
            terminal.AskTransfer();
            yield return Lean((glass - Eye()) * 0.5f, 1.8f);
            yield return Task(Terminal.OfferDelete ? "Copy or delete Ren's files" : "Copy Ren's files", terminal.CopyButton, () => terminal.Chosen != Terminal.Choice.None, player.transform.position, 0f, glass, c => c is ScreenButton);
            if (terminal.Chosen == Terminal.Choice.Copy)
            {
                BeatName = "Copying";
                while (!terminal.Copied) yield return null;
                Sfx.Cue("chime_done", 0.8f);   // a milestone: his files are safe
                yield return Hold(2.6f);   // "Copy successful." pops up
                // 15. Her eyes go to her laptop -- his files are on it now -- and she leans in to it;
                //     its screen wakes on his folder, and Ren types to her from inside it
                if (laptop.display)
                {
                    BeatName = "Ren on the laptop";
                    var lcd = laptop.display.Middle;
                    StartCoroutine(Lean((lcd - Eye()) * 0.5f, 2.2f));   // from the CRT over to the laptop: half the way in
                    yield return LookAt(lcd, 2.2f, 0.3f);
                    laptop.display.Wake();
                    if (computer) { computer.Ail(0.15f); computer.Smoke(terminal.transform, 1.2f); }   // his files out: his machine easing off
                    if (lights && lights.torch) lights.SetTorch(false);   // its screen lights her now: she clicks the torch off
                    yield return Hold(1.6f);
                    {
                        float said = Voice.Say("ren_always", "REN", "I am here Chiro, always with you", false, out bool voiced);
                        yield return laptop.display.Type("REN: ", "I am here Chiro, always with you", 0f, true, 0.8f, voiced ? said : 0f);
                        lastMessageAt = Time.time;   // the visit's last message: the end counts from here
                    }
                    yield return Hold(4f);
                }
                else yield return Hold(1f);
                // 16. (the empty cutscene slot "after_copy" that stood here -- its labelled card,
                // "to be made (P26b)" -- is gone: the closing cutscene at the end of the visit is the
                // outro. User, 2026-11-15. CutsceneSlot stays on the Simulator, unused.)
            }
            else
            {
                BeatName = "Deleted";
                while (!terminal.Dark) yield return null;
                lastMessageAt = Time.time;
                yield return Hold(2.5f);
            }
            yield return Lean(Vector3.zero, 2.2f);
        }

        /// Her laptop comes out of her bag as a person takes it out (user, 2026-11-14: it flew out
        /// and hit the desk -- "picked up, lifted, put on the desk, then opened"). One timeline of
        /// overlapping minimum-jerk strokes, as SitAtDesk: she leans over to the bag at her left;
        /// the laptop is drawn up out of it standing on its hinge as it was packed (it catches on
        /// the leather a moment, then comes free); she straightens and brings it up and round in
        /// front of her, turning it flat as she does, held a little tipped toward her; across over
        /// the desk to its place, slowing; lowered the last few centimetres, its far edge touching
        /// first and the near one coming down, a short slide into place; a breath; then the lid --
        /// a thumb cracks it open, a push takes it up a little past open and it settles back. Her
        /// eyes follow it out of the bag and get to the desk before it does. No hands shown.
        IEnumerator TakeOutLaptop()
        {
            var lt = laptop.transform;
            laptop.SetLidAngle(0f);
            // the view: start from what the player sees, then the eyes pursue it
            baseYaw += offYaw; basePitch += offPitch; offYaw = offPitch = 0f;
            yawVel = pitchVel = relaxYawVel = relaxPitchVel = 0f;
            float Pitch(Vector3 to) => Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg;
            float Stroke(float t, float start, float seconds) => Mj((t - start) / seconds);

            // in the bag: standing on its hinge edge, its width along the bag's, its depth up
            var bt = bag.transform;
            var inBag = bt.rotation * Quaternion.LookRotation(Vector3.up, Vector3.back);
            var p0 = bt.position + bt.up * 0.15f + bt.forward * 0.03f;
            var p1 = p0 + bt.up * 0.34f;   // drawn up clear of the bag
            // held in front of her, a hand's breadth over the desk's height, a little to the bag's side
            var feet = player.transform.position;
            var aim = terminal ? terminal.ScreenCentre : laptopHome;
            var fwd = aim - feet; fwd.y = 0f; fwd = fwd.sqrMagnitude > 1e-4f ? fwd.normalized : Vector3.forward;
            var right = Vector3.Cross(Vector3.up, fwd);
            var p2 = feet + fwd * 0.34f - right * 0.06f; p2.y = laptopHome.y + 0.12f;
            var toHer = feet - laptopHome; toHer.y = 0f; toHer = toHer.normalized;
            var nudge = toHer * 0.015f;   // set down a little short of its place, then slid in
            var p3 = laptopHome + nudge + Vector3.up * 0.05f;
            var held = laptopTurn * Quaternion.Euler(6f, -18f, 0f);   // tipped toward her, not yet squared up
            var back = new Vector3(0f, 0f, -0.12f);   // its far (hinge) edge: the landing pivots on it

            var toBag = bagHome - feet; toBag.y = 0f;
            var bagDir = toBag.sqrMagnitude > 1e-4f ? toBag.normalized : -right;
            var deskT = GameObject.Find("Ren's desk")?.transform;

            const float Land = 3.85f, LidAt = 4.6f, End = 6.3f;
            bool drawn = false, landed = false, lidOpen = false;
            float yawV = 0f, pitchV = 0f;
            lt.SetPositionAndRotation(p0, inBag);
            laptop.gameObject.SetActive(true);
            for (float t = 0f; t < End; t += Time.deltaTime)
            {
                // her body: over to the bag and back up with it
                float bend = Stroke(t, 0f, 0.85f) - Stroke(t, 1.45f, 1.15f);
                lean = bagDir * (0.14f * bend);
                sitSink = 0.10f * bend;

                // where it is: the strokes added up
                var pos = p0
                    + bt.up * (0.03f * Stroke(t, 0.55f, 0.30f))               // it catches on the leather ...
                    + bt.up * (0.31f * Stroke(t, 0.80f, 0.80f))               // ... and comes up out of the bag
                    + Vector3.up * ((p2.y - p1.y) * Stroke(t, 1.35f, 1.05f))  // up as she straightens
                    + Flat(p2 - p1) * Stroke(t, 1.55f, 1.10f)                 // round in front of her
                    + (p3 - p2) * Stroke(t, 2.45f, 1.05f)                     // across over the desk
                    + (laptopHome + nudge - p3) * Stroke(t, 3.30f, 0.55f)     // lowered onto it
                    - nudge * Stroke(t, 3.95f, 0.40f);                        // slid into place
                var rot = Quaternion.Slerp(Quaternion.Slerp(inBag, held, Stroke(t, 1.20f, 1.15f)), laptopTurn, Stroke(t, 2.50f, 1.15f));
                // its near edge held up a few degrees as it comes down: the far edge touches first
                float tilt = -3.5f * (Stroke(t, 2.90f, 0.70f) - Stroke(t, Land, 0.30f));
                var tilted = rot * Quaternion.Euler(tilt, 0f, 0f);
                pos += rot * back - tilted * back;
                // never through the desk on the way (it isn't on it till it lands)
                if (deskT && t < Land) pos.y += DeskClearance(deskT, pos, tilted);
                lt.SetPositionAndRotation(pos, tilted);

                if (!drawn && t >= 0.55f) { drawn = true; Sfx.CueAt("bag_stow", bt.position + Vector3.up * 0.3f, 0.55f, 1.12f, 0.03f, 1f, 8f); }   // leather on its case
                if (!landed && t >= Land) { landed = true; Sfx.CueAt("laptop_set_down", laptopHome, 0.8f, 1f, 0f, 1f, 8f); }

                // the lid: cracked open by a thumb, pushed up a little past open, settling back
                if (t >= LidAt)
                {
                    if (!lidOpen) { lidOpen = true; Sfx.CueAt("laptop_lid", laptopHome, 0.85f, 1f, 0f, 1f, 8f); }
                    float deg = 14f * Stroke(t, LidAt, 0.28f) + (laptop.openAngle + 5f - 14f) * Stroke(t, LidAt + 0.35f, 0.95f) - 5f * Stroke(t, LidAt + 1.2f, 0.45f);
                    laptop.SetLidAngle(deg);
                }

                // her eyes: on it as it comes out, then ahead to where it goes
                var look = Vector3.Lerp(lt.TransformPoint(0f, 0.03f, 0f), laptopHome + Vector3.up * 0.08f, Stroke(t, 2.1f, 1.1f));
                var eye = Eye() + lean + Vector3.down * sitSink;
                baseYaw = Mathf.SmoothDampAngle(baseYaw, Heading(look - eye), ref yawV, 0.2f);
                basePitch = Mathf.SmoothDampAngle(basePitch, Pitch(look - eye), ref pitchV, 0.2f);
                yield return null;
            }
            lt.SetPositionAndRotation(laptopHome, laptopTurn);
            laptop.SetLid(1f);
            lean = Vector3.zero; sitSink = 0f;

            static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
        }

        /// How far the laptop (posed at `pos`, `rot`) has to rise to clear the top of Ren's desk:
        /// its box's corners against the desk top (FurnishUpper: 1.4 x 0.7, 0.74 high, in its frame).
        static float DeskClearance(Transform desk, Vector3 pos, Quaternion rot)
        {
            const float Top = 0.742f, HalfW = 0.71f, HalfD = 0.36f;
            float lift = 0f;
            for (int i = 0; i < 8; i++)
            {
                var c = new Vector3((i & 1) == 0 ? -0.15f : 0.15f, (i & 2) == 0 ? 0f : 0.06f, (i & 4) == 0 ? -0.12f : 0.12f);
                var d = desk.InverseTransformPoint(pos + rot * c);
                if (Mathf.Abs(d.x) < HalfW && Mathf.Abs(d.z) < HalfD && d.y < Top && d.y > Top - 0.2f) lift = Mathf.Max(lift, Top - d.y);
            }
            return lift;
        }

        IEnumerator SitAtDesk(Vector3 screen)
        {
            // the player's look is locked till it's over (instructions P21); the view is the sit's
            baseYaw += offYaw; basePitch += offPitch; offYaw = offPitch = 0f;
            yawVel = pitchVel = relaxYawVel = relaxPitchVel = 0f;
            relax = false; breathTarget = 0.2f; yawLimit = pitchLimit = 0f;
            Seating = true;
            // (user, 2026-11-12/13: how a person sits -- told by her eyes, her own movement and the
            // chair, no hands shown) she stands at the chair's left (as she faces the desk), her bag
            // in her left hand. First she sets the bag aside (user, 2026-11-14): her eyes go to the
            // floor ahead of her left foot by the desk's end, she bends -- knees and waist, the eye
            // coming down and forward -- and the bag comes down with her hand in a short arc, swinging
            // a little from its handle, touches the floor, rocks and settles; she straightens. Then the
            // chair comes back off the desk a little and swings round ~75 deg to her side, its seat
            // toward her; her eyes go to the desk (no look at the chair: user); she steps in front of
            // it, turning her back to it, lowers into it (the chair giving), it swivels her back to the
            // desk and she pulls herself in.
            // (User, 2026-11-14: it moved like a robot. Each move started from rest and stopped dead
            // before the next -- the eye's drop eased twice over (SmoothStep on a minimum-jerk curve),
            // the view turning in exact step with the feet. Now it's one timeline: each move is a
            // minimum-jerk stroke and the strokes overlap and add up, as a body's do -- the eyes lead
            // each turn, she's already turning as she steps and lowering before the step is done, the
            // chair moves as she straightens from the bag, the swivel starts as she lands, the seat
            // gives under her and comes back. Her feet bob with the step.)
            float Pitch(Vector3 to) => Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg;
            float Stroke(float t, float start, float seconds) => Mj((t - start) / seconds);
            Vector3 c0 = chair.position, f0 = player.transform.position;
            var seat = new Vector3(-3.0f, c0.y, 0.06f);
            var desk = new Vector3(-3.24f, c0.y, 0.03f);
            float cy0 = chair.eulerAngles.y;
            const float AtDesk = -90f, OpenBy = 75f;
            float open = cy0 + Mathf.DeltaAngle(cy0, AtDesk - OpenBy);   // to the left: the seat toward her
            var stand = seat + Quaternion.Euler(0f, open, 0f) * Vector3.forward * 0.38f;
            Vector3 SeatedEye(Vector3 at) => new Vector3(at.x, groundY + player.seatedEye, at.z);

            // the bag: from her hand to the floor where it stays (bagHome, the scene's place for it)
            bool placing = bag && bagCarried;
            var bagFrom = placing ? bag.transform.position : Vector3.zero;
            var bagFromTurn = placing ? bag.transform.rotation : Quaternion.identity;
            if (placing) bagCarried = false;   // (CarryBag lets go of it: this drives it now)
            var toBag = bagHome - f0; toBag.y = 0f;
            var bagDir = toBag.sqrMagnitude > 1e-4f ? toBag.normalized : Vector3.left;
            const float BendDrop = 0.42f, BendReach = 0.2f;
            var bentEye = Eye() + bagDir * BendReach + Vector3.down * BendDrop;
            var bagLook = bagHome + Vector3.up * 0.1f;
            float T0 = placing ? 2.3f : 0f;   // the chair's moves start as she straightens

            // the view's strokes (yaw, pitch deltas), planned from where she'll be
            float y0 = baseYaw, p0 = basePitch;
            var toDesk = screen - Eye();
            float deskYaw = Heading(toDesk), deskPitch = Pitch(toDesk) - 6f;   // a little lower: the chair moves under the screen
            var seatEye = SeatedEye(seat);
            float screenYaw = Heading(screen - seatEye), screenPitch = Pitch(screen - seatEye);
            // (start, seconds, yaw delta, pitch delta)
            var view = new List<(float s, float d, float yaw, float pitch)>();
            float fromYaw = y0, fromPitch = p0;
            if (placing)
            {
                float lookYaw = Heading(bagLook - bentEye), lookPitch = Pitch(bagLook - bentEye);
                view.Add((0.00f, 1.15f, Mathf.DeltaAngle(y0, lookYaw), lookPitch - p0));   // her eyes to where it goes, before she bends
                fromYaw = lookYaw; fromPitch = lookPitch;
            }
            view.Add((T0 + 0.00f, 1.10f, Mathf.DeltaAngle(fromYaw, deskYaw), deskPitch - fromPitch));   // to the desk as the chair comes out
            view.Add((T0 + 0.95f, 1.50f, Mathf.DeltaAngle(deskYaw, open), -10f - deskPitch));         // turning her back to it, the eyes first
            view.Add((T0 + 2.15f, 0.85f, 0f, -5f));                                                   // a look down as she lowers ...
            view.Add((T0 + 2.95f, 0.95f, 0f, 9f));                                                    // ... and up as the seat takes her
            view.Add((T0 + 3.35f, 1.90f, Mathf.DeltaAngle(open, screenYaw), screenPitch + 6f));        // the swivel: back to his screen
            float pullAt = T0 + 5.0f;
            const float PullTime = 1.7f;
            float end = pullAt + PullTime;

            bool rolled = false, sat = false, pulled = false, touched = false, bagDown = !placing;
            var lastFeet = f0;
            for (float t = 0f; t < end + 0.05f; t += Time.deltaTime)
            {
                float dt = Mathf.Max(Time.deltaTime, 1e-5f);
                // bending to set the bag down (0.4 - 1.7) and straightening (2.1 - 3.3): the eye down
                // and forward over it
                float bend = placing ? Stroke(t, 0.4f, 1.3f) - Stroke(t, 2.1f, 1.2f) : 0f;
                lean = bagDir * (BendReach * bend);
                if (!bagDown)
                {
                    // it hangs from her hand: down with her in a short arc, swinging a little from its
                    // handle, turned to how it'll stand; on the floor at 1.8 s it rocks and settles
                    float u = Stroke(t, 0.5f, 1.3f);
                    var top = bagHome + Vector3.up * 0.015f;
                    var ctrl = Vector3.Lerp(bagFrom, top, 0.5f) + bagDir * 0.06f + Vector3.up * 0.04f;
                    float w = 1f - u;
                    var pos = w * w * bagFrom + 2f * w * u * ctrl + u * u * top;
                    var turn = Quaternion.Slerp(bagFromTurn, bagTurn, Stroke(t, 0.6f, 1.15f)) * Quaternion.Euler(7f * Mathf.Sin(Mathf.PI * u) * (1f - 0.5f * u), 0f, 0f);
                    if (t >= 1.8f)
                    {
                        if (!touched) { touched = true; Sfx.CueAt("bag_set_down", bagHome, 0.8f, 1f, 0f, 1f, 8f); }   // on the floor by the desk
                        float s = Mathf.Clamp01((t - 1.8f) / 0.45f);
                        pos = bagHome + Vector3.up * (0.015f * (1f - s));
                        turn = bagTurn * Quaternion.Euler(-3.5f * Mathf.Sin(Mathf.PI * s) * (1f - s), 0f, 0f);
                        if (s >= 1f) { PutBagDown(); bagDown = true; }
                    }
                    if (!bagDown) bag.transform.SetPositionAndRotation(pos, turn);
                }
                // the chair: drawn back and swung round, giving under her as she lands, the swivel to
                // the desk, pulled in to the desk with her in it
                float swing = Stroke(t, T0, 1.3f), give = Stroke(t, T0 + 3.2f, 0.45f), swivel = Stroke(t, T0 + 3.45f, 2.0f), pull = Stroke(t, pullAt, PullTime);
                float cyaw = cy0 + Mathf.DeltaAngle(cy0, open) * swing - 4f * give + Mathf.DeltaAngle(open - 4f, AtDesk) * swivel;
                var cpos = Vector3.Lerp(c0, seat, swing) + (desk - seat) * pull;
                chair.SetPositionAndRotation(cpos, Quaternion.Euler(0f, cyaw, 0f));
                // her feet: the step in front of it, back onto the seat, the two overlapping; then in with the chair
                var feet = f0 + (stand - f0) * Stroke(t, T0 + 0.85f, 1.5f) + (seat - stand) * Stroke(t, T0 + 2.05f, 1.6f) + (desk - seat) * pull;
                player.transform.position = new Vector3(feet.x, groundY, feet.z);
                // the step's bob, by how fast her feet go (none once she's lowering)
                float speed = Vector3.Distance(new Vector3(feet.x, 0f, feet.z), new Vector3(lastFeet.x, 0f, lastFeet.z)) / dt;
                lastFeet = feet;
                float stepping = t < T0 + 2.2f ? Mathf.Clamp01(speed / 0.32f) : 0f;
                bobAmount = Mathf.MoveTowards(bobAmount, stepping, dt * 3f);
                bobPhase += speed * dt * 5.4f;
                // her eye: down to the seated height on one minimum-jerk curve (StandingEye eases
                // `seated` by a smoothstep: undone here), the seat giving a centimetre and a half as it
                // takes her weight and coming back; and the bend over the bag before
                player.seated = InverseSmoothStep(Stroke(t, T0 + 2.05f, 1.6f));
                float sink = Mathf.Clamp01((t - (T0 + 3.35f)) / 0.75f);
                sitSink = BendDrop * bend + 0.015f * Mathf.Sin(Mathf.PI * sink) * Mathf.Sin(Mathf.PI * sink);
                // the view: the strokes added up; pulling in, kept on the screen as she nears it
                float yaw = y0, pitch = p0;
                foreach (var v in view) { float e = Stroke(t, v.s, v.d); yaw += v.yaw * e; pitch += v.pitch * e; }
                if (t > pullAt)
                {
                    var to = screen - Eye();
                    yaw += Mathf.DeltaAngle(screenYaw, Heading(to)); pitch += Pitch(to) - screenPitch;
                }
                baseYaw = yaw; basePitch = pitch;
                if (!rolled && t >= T0) { rolled = true; Sfx.CueAt("chair_roll", c0 + Vector3.up * 0.4f, 0.8f, 1.05f, 0f, 1f, 8f); }   // its casters on the carpet, drawn back
                if (!sat && t >= T0 + 3.0f) { sat = true; Sfx.CueLater("chair_sit", 0f, 0.85f, seat + Vector3.up * 0.4f); }   // her weight on the seat
                if (!pulled && t >= pullAt) { pulled = true; Sfx.CueAt("chair_roll", seat + Vector3.up * 0.4f, 0.55f, 0.95f, 0f, 1f, 8f); }   // its casters, pulled in
                yield return null;
            }
            if (!bagDown) PutBagDown();
            chair.SetPositionAndRotation(desk, Quaternion.Euler(0f, AtDesk, 0f));
            player.transform.position = new Vector3(desk.x, groundY, desk.z);
            player.seated = 1f; sitSink = 0f; bobAmount = 0f; lean = Vector3.zero;
            { var to = screen - Eye(); baseYaw = Heading(to); basePitch = Pitch(to); }
            Seating = false;
        }

        /// The x that smoothstep takes to y (0..1): to drive StandingEye's eased `seated` along a curve of our own.
        static float InverseSmoothStep(float y) => 0.5f - Mathf.Sin(Mathf.Asin(1f - 2f * Mathf.Clamp01(y)) / 3f);

        /// The seat giving under her as she sits (metres off the eye, Apply).
        float sitSink;

        /// Where her bag stands once she's set it aside (x, z on Ren's floor; Chapter1 builds it there,
        /// so it's bagHome): ahead of her left foot as she comes to his chair, in front of the desk's
        /// end -- clear of the chair's swing, of Ren's backpack and of the scorch mark -- its front
        /// to the chair (user, 2026-11-14: kept aside before she sits; it used to go over her lap to
        /// the chair's right).
        public static readonly Vector2 BagAside = new Vector2(-3.28f, -0.6f);
        public const float BagAsideYaw = 10f;

        /// How far round Ren's door handle a look counts as on his door, metres (Door.handleRadius).
        public const float RenHandleRadius = 0.16f;

        /// Ren's sticky note's hit box while it's the walk's task: 2x its 13.5 cm (user, 2026-11-14).
        public const float NoteHitScale = 2f;

        /// The sit-down is playing (the player's look is locked).
        public bool Seating { get; private set; }

        /// A clue in Ren's room: the player takes it (rests the gaze on it) and looks at it in the
        /// viewer; done once the viewer closes on it (kept or put back). Skipped if it's gone.
        IEnumerator Clue(string beat, string line, Pickup item, Vector3 anchor)
        {
            if (!item || !item.gameObject.activeInHierarchy || !inventory || inventory.items.Contains(item)) yield break;
            BeatName = beat;
            bool seen = false;
            System.Action<Pickup> looked = p => { if (p == item) seen = true; };
            inventory.ItemKept += looked; inventory.ItemPutBack += looked;
            // Ren's sticky note on his monitor: its hit box 2x while it's the task (user, 2026-11-14),
            // back to its size after, so it doesn't stand over the screen's reply pads and Copy later
            var box = item == renNote ? item.GetComponent<BoxCollider>() : null;
            Vector3 boxSize = box ? box.size : Vector3.zero;
            if (box) box.size = new Vector3(boxSize.x * NoteHitScale, boxSize.y * NoteHitScale, boxSize.z);
            yield return Task(line, item, () => seen && !Inventory.Open, anchor, 0.45f, PointOf(item));
            if (box) box.size = boxSize;
            inventory.ItemKept -= looked; inventory.ItemPutBack -= looked;
            yield return Hold(0.6f);
        }

        IEnumerator DoorTask(string line, Door door, Vector3 anchor, float leash, float swing = 0.9f)
        {
            if (door == null) yield break;
            yield return Task(line, door, () => door.target >= 0.5f, anchor, leash, DoorCentre(door));
            for (float t = 0; t < swing; t += Time.deltaTime) yield return null;   // let the door swing
        }

        /// She eases the door to `ajar` from where she stands (clear of its swing): slowly, started
        /// and stopped softly -- a hand pushing a door to, not a slam -- her eyes on it as it goes.
        IEnumerator CloseDoorAjar(Door door, float ajar, float seconds)
        {
            // the view goes with the door on the door's own easing (a chase lagged, then stopped
            // dead with it): from what she sees now toward the leaf, started and stopped softly
            baseYaw += offYaw; basePitch += offPitch; offYaw = offPitch = 0f;
            yawVel = pitchVel = relaxYawVel = relaxPitchVel = 0f;
            float from = door.open, y0 = baseYaw, p0 = basePitch;
            for (float t = 0; t < seconds; t += Time.deltaTime)
            {
                float e = Mathf.SmoothStep(0f, 1f, t / seconds);
                door.SetOpen(Mathf.Lerp(from, ajar, e));
                var to = DoorCentre(door) - Eye();
                float pitch = Mathf.Clamp(Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg, -20f, 5f);
                baseYaw = y0 + Mathf.DeltaAngle(y0, Heading(to)) * e;
                basePitch = Mathf.Lerp(p0, pitch, e);
                yield return null;
            }
            door.SetOpen(ajar);
        }

        /// The cab that brought her pulls away from the curb after `wait`: eases off, drifts out
        /// from the kerb, picks up speed down the street (+x) and is gone.
        IEnumerator CabPullsAway(float wait)
        {
            for (float t = 0; t < wait; t += Time.deltaTime) yield return null;
            Sfx.CueFollowing("car_away", cab, 1f);   // it pulls off down the wet street
            float v = 0f, s = 0f;
            var along = cabTurn * Vector3.forward;
            var outward = Vector3.Cross(along, Vector3.up).normalized;   // to its left: away from the curb
            var wheels = new List<Transform>();                             // the model's axles (the box cab has none)
            foreach (var t in cab.GetComponentsInChildren<Transform>()) if (t.name.StartsWith("Wheels_")) wheels.Add(t);
            while (s < 75f && cab)
            {
                float dt = Time.deltaTime;
                v = Mathf.MoveTowards(v, 12f, (v < 3f ? 1.6f : 2.6f) * dt);
                s += v * dt;
                foreach (var w in wheels) w.RotateAround(w.position, cab.right, v * dt / 0.33f * Mathf.Rad2Deg);   // 0.66 m tyres
                float drift = 0.45f * Mathf.SmoothStep(0f, 1f, s / 7f);
                float slope = s < 7f ? 0.45f * 6f * (s / 7f) * (1f - s / 7f) / 7f : 0f;   // d(drift)/ds
                cab.SetPositionAndRotation(cabStart + along * s + outward * drift, cabTurn * Quaternion.Euler(0f, -Mathf.Atan(slope) * Mathf.Rad2Deg, 0f));
                yield return null;
            }
            if (cab) cab.gameObject.SetActive(false);
        }

        /// The newspaper cutting comes up into view in her hands over `up` seconds and is held
        /// there `hold` seconds (Inventory.Hold: it sways a little, the rain spots it). It comes up
        /// folded, as it goes away, and opens.
        IEnumerator RaiseCutting(float up, float hold)
        {
            Sfx.CueLater("paper_unfold", up * 0.45f, 0.85f);   // it opens as it comes up
            for (float t = 0; t < up + hold; t += Time.deltaTime)
            {
                cutT += Time.deltaTime;
                cutRaise = 1f;
                if (t < up) inventory.HoldFold(cutting, cuttingBack, 1f - t / up, cutT);
                else inventory.Hold(cutting, 1f, cutT);
                yield return null;
            }
        }

        /// Where her bag is while she has it: in her left hand at her side (user, 2026-11-12: she sits
        /// down and hands it over to her right, onto the floor at the chair's right), or (front 1)
        /// swung round in front of her at her waist, its front tipped up to her eyes. `feet` hers,
        /// `yaw` the way she faces.
        public static void CarriedPose(Vector3 feet, float yaw, float front, float sway, out Vector3 pos, out Quaternion rot)
        {
            float e = front * front * (3f - 2f * front);
            var side = new Vector3(-0.3f, 0.12f + sway, 0.02f); var ahead = new Vector3(0.05f, 0.5f, 0.5f);
            pos = feet + Quaternion.Euler(0f, yaw, 0f) * Vector3.Lerp(side, ahead, e);
            rot = Quaternion.Euler(Mathf.Lerp(0f, -38f, e), yaw + Mathf.Lerp(-90f, -180f, e), 0f);   // its front outward, then to her
        }

        void CarryBag()
        {
            if (!bag || !bagCarried || !player) return;
            bagYaw = Mathf.SmoothDampAngle(bagYaw, baseYaw, ref bagYawVel, 0.35f, 180f, Mathf.Max(Time.deltaTime, 1e-4f));
            var feet = player.transform.position;
            CarriedPose(feet, bagYaw, bagFront, 0.012f * bobAmount * Mathf.Sin(bobPhase), out var p, out var r);
            bag.transform.SetPositionAndRotation(p, r);
            // lit as the street out there, as the house in it
            bool outside = feet.z > 3.2f;
            foreach (var mr in bag.GetComponentsInChildren<Renderer>())
                mr.renderingLayerMask = outside ? mr.renderingLayerMask | 2u : mr.renderingLayerMask & ~2u;
        }

        IEnumerator SwingBag(float to, float seconds)
        {
            float from = bagFront;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                bagFront = Mathf.Lerp(from, to, t / seconds);
                yield return null;
            }
            bagFront = to;
        }

        /// On the floor by the desk's end, as Chapter 1 builds it: usable now.
        void PutBagDown()
        {
            bagCarried = false;
            bag.gameObject.SetActive(true);
            if (bagPlaced) bag.transform.SetPositionAndRotation(bagHome, bagTurn);
            bag.enabledForUse = true;
            if (bag.strap) bag.strap.SetActive(true);
            if (bag.TryGetComponent<Collider>(out var box)) box.enabled = true;
            foreach (var mr in bag.GetComponentsInChildren<Renderer>()) mr.renderingLayerMask &= ~2u;
        }

        /// Minimum-jerk easing (as LookAt's): no jolt where a move starts or stops.
        static float Mj(float u) { u = Mathf.Clamp01(u); return u * u * u * (10f + u * (6f * u - 15f)); }


        static readonly string[] ClimbZones = { "Front hall", "Back hall", "Landing" }, RensRoom = { "Ren's room" };

        /// While she searches his room its light dips now and then, a moment at a time.
        IEnumerator RoomUnease()
        {
            while (true)
            {
                float wait = Random.Range(7f, 14f);
                for (float t = 0f; t < wait; t += Time.deltaTime) yield return null;
                if (lights) lights.Flicker(RensRoom, Random.Range(0.5f, 1.1f), 0.6f, 0.6f);
            }
        }

        /// ... and folded away, out of the frame (instructions P3b: no hand in the shot).
        IEnumerator FoldCutting(float seconds)
        {
            Sfx.Cue("paper_fold", 0.8f);   // over along the crease, and in half again
            for (float t = 0; t < seconds; t += Time.deltaTime)
            {
                cutT += Time.deltaTime;
                inventory.HoldFold(cutting, cuttingBack, t / seconds, cutT);
                yield return null;
            }
            cutRaise = 0f;
            inventory.Hold(null, 0f, 0f);
        }

        /// She leans (her eye moves `to` from where she sits), eased at both ends; the view's
        /// direction is the framing's, so leaning along the line to the screen keeps it centred.
        IEnumerator Lean(Vector3 to, float seconds)
        {
            var from = lean;
            for (float t = 0; t < seconds; t += Time.deltaTime)
            {
                lean = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / seconds));
                yield return null;
            }
            lean = to;
        }

        /// As the house comes close, her things are in hand: the torch and the house key pop into
        /// the inventory (the key last: on top of the tray, where its task points).
        IEnumerator InHand(float delay)
        {
            for (float t = 0; t < delay; t += Time.deltaTime) yield return null;
            if (inventory && torch) inventory.Add(torch);
        }

        /// The operator turns the view toward (yaw, pitch up) for `seconds`, eased; the player's
        /// panning rides on top and pauses it.
        IEnumerator Gaze(float yaw, float pitchUp, float seconds, float smooth, float maxYaw, float maxPitch)
        {
            for (float t = 0; t < seconds; t += Time.deltaTime)
            {
                if (!player.Panning) Frame(yaw, pitchUp, smooth, maxYaw, maxPitch, Time.deltaTime);
                else Glide(Time.deltaTime);
                yield return null;
            }
        }

        /// A quick, deliberate look at `world` (a glance to a point of interest): the whole view
        /// turns there in `seconds`, along a minimum-jerk curve -- fast in the middle, eased at
        /// both ends -- then holds `hold` seconds. The player's panning offset is folded into the
        /// framing first, so the look starts from exactly what they see.
        IEnumerator LookAt(Vector3? world, float seconds, float hold, Vector3? via = null)
        {
            if (!world.HasValue) yield break;
            baseYaw += offYaw; basePitch += offPitch; offYaw = offPitch = 0f;
            yawVel = pitchVel = relaxYawVel = relaxPitchVel = 0f;
            float y0 = baseYaw, p0 = basePitch;
            var d = world.Value - Eye();
            float turn = Mathf.DeltaAngle(y0, Heading(d));
            // `via`: turn the way that passes it (a turn of nearly half a circle took the shorter way,
            // which flipped with a few centimetres or a little panning)
            if (via.HasValue)
            {
                float side = Mathf.DeltaAngle(y0, Heading(via.Value - Eye()));
                if (turn * side < 0f) turn -= 360f * Mathf.Sign(turn);
            }
            float y1 = y0 + turn, p1 = Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
            for (float t = 0; t < seconds; t += Time.deltaTime)
            {
                float u = Mathf.Clamp01(t / seconds), e = u * u * u * (10f + u * (6f * u - 15f));
                baseYaw = Mathf.Lerp(y0, y1, e); basePitch = Mathf.Lerp(p0, p1, e);
                yield return null;
            }
            baseYaw = y1; basePitch = p1;
            yield return Hold(hold);
        }

        /// The middle of a light fixture's glass, by its name.
        static Vector3? FixturePoint(string name)
        {
            var go = GameObject.Find(name + " (glass)");
            var r = go ? go.GetComponent<Renderer>() : null;
            return r ? r.bounds.center : (Vector3?)null;
        }

        static Vector3 PointOf(Component c) { var col = c.GetComponentInChildren<Collider>(); return col ? col.bounds.center : c.transform.position; }

        /// Walk the character along `pts` (feet x/z; height follows the floor). The framing
        /// follows the way of travel (or keeps `lookAt` in view), eased from where it was and,
        /// over the last `endBlend` metres, into the end framing.
        IEnumerator Walk(Vector3[] pts, float speed, float? endYaw, float endPitch, float travelPitch, float endBlend, Vector3? lookAt = null,
            System.Func<Vector3, float> travelPitchAt = null)
        {
            relax = true; yawLimit = 75f; pitchLimit = 32f; breathTarget = 0f;
            player.canInteract = Optional;
            var pos = player.transform.position;
            var path = new List<Vector3> { new Vector3(pos.x, 0, pos.z) };
            foreach (var p in pts) if ((p - path[path.Count - 1]).sqrMagnitude > 0.0004f) path.Add(p);
            var line = Smooth(path);
            float L = 0; for (int i = 1; i < line.Count; i++) L += Vector3.Distance(line[i - 1], line[i]);
            float s = 0, v = 0, startYaw = baseYaw, startPitch = basePitch;
            while (s < L - 0.001f)
            {
                float dt = Time.deltaTime;
                // ease in over the first half metre, settle over the last 0.8 m
                float vt = speed * Mathf.Clamp(Mathf.Min((s + 0.12f) / 0.5f, (L - s) / 0.8f + 0.12f), 0.15f, 1f);
                v = Mathf.MoveTowards(v, vt, dt * 0.9f);
                s = Mathf.Min(L, s + v * dt);
                At(line, s, out var p, out _);
                MoveTo(p, dt);
                bobAmount = Mathf.Clamp01(v / Mathf.Max(speed, 0.01f));
                bobPhase += v * dt * 5.4f;

                float tStart = Ease(Mathf.Clamp01(s / 0.9f)), tEnd = Ease(Mathf.InverseLerp(L - endBlend, L, s));
                // the way ahead, 0.6 m on: the heading turns with the path (the 5 cm segment's own
                // tangent stepped a few degrees at a time and the view followed in jerks)
                float travel = lookAt.HasValue ? Heading(lookAt.Value - Eye()) : Heading(Ahead(line, L, s + 0.6f) - p);
                float yawGoal = Mathf.LerpAngle(startYaw, travel, tStart);
                if (endYaw.HasValue) yawGoal = Mathf.LerpAngle(yawGoal, endYaw.Value, tEnd);
                // (`travelPitchAt`: a pitch for where her feet are -- a walk up two flights and along a hall)
                float tp = travelPitchAt != null ? travelPitchAt(player.transform.position) : travelPitch;
                float pitchGoal = Mathf.Lerp(Mathf.Lerp(startPitch, tp, tStart), endPitch, tEnd);
                Frame(yawGoal, pitchGoal, 0.35f, 50f, 22f, dt);   // a comfortable turn rate
                yield return null;
            }
            // settle into the end framing; the step's bob fades out (cut, it popped the eye)
            for (float t = 0; t < 0.6f; t += Time.deltaTime)
            {
                bobAmount = Mathf.MoveTowards(bobAmount, 0f, Time.deltaTime * 0.5f);
                MoveTo(player.transform.position, Time.deltaTime);   // the height settles too
                Frame(endYaw ?? baseYaw, endPitch, 0.35f, 50f, 22f, Time.deltaTime);
                yield return null;
            }
            bobAmount = 0f;
        }

        // ------------------------------------------------------------------ body and view

        Vector3 Eye() => player.transform.position + Vector3.up * player.StandingEye;

        void Place(Vector3 feet, float yaw, float pitchUp)
        {
            player.transform.position = feet;
            groundY = feet.y; groundVel = 0f; groundInit = true; sitSink = 0f;
            baseYaw = yaw; basePitch = pitchUp; offYaw = offPitch = 0f;
            yawVel = pitchVel = relaxYawVel = relaxPitchVel = 0f;
            Apply(0f);
        }

        /// Ease the operator's framing toward a goal, at most maxYaw / maxPitch degrees per second.
        void Frame(float yawGoal, float pitchGoal, float smooth, float maxYaw, float maxPitch, float dt)
        {
            baseYaw = Mathf.SmoothDampAngle(baseYaw, yawGoal, ref yawVel, smooth, maxYaw, dt);
            basePitch = Mathf.SmoothDamp(basePitch, pitchGoal, ref pitchVel, smooth, maxPitch, dt);
        }

        /// No goal right now (the player is panning): the framing glides to a stop.
        void Glide(float dt) => Frame(baseYaw, basePitch, 0.25f, 50f, 22f, dt);

        /// Feet to (x, z); the height follows the floor (stairs, steps, the threshold), smoothed.
        void MoveTo(Vector3 p, float dt)
        {
            float probe = groundInit ? groundY : player.transform.position.y;
            float y = probe;
            if (Physics.Raycast(new Vector3(p.x, probe + 1.0f, p.z), Vector3.down, out var hit, 2.4f, ~0, QueryTriggerInteraction.Ignore))
                y = hit.point.y;
            // eased in and out: a plain lerp started each step (porch, threshold, the stair's first
            // riser) at full speed in one frame, a jolt
            groundY = groundInit ? Mathf.SmoothDamp(groundY, y, ref groundVel, 0.3f, Mathf.Infinity, dt) : y;
            groundInit = true;
            player.transform.position = new Vector3(p.x, groundY, p.z);
        }

        /// A little movement at a task: WASD within `radius` of `anchor`, slowly, never into walls. The
        /// developer's (user, 2026-12-03): a guest only looks.
        void Leash(Vector3 anchor, float radius, float dt)
        {
            var kb = Keyboard.current;
            if (kb == null || !DevPause.Allowed) return;
            var input = new Vector3((kb.dKey.isPressed ? 1 : 0) - (kb.aKey.isPressed ? 1 : 0), 0, (kb.wKey.isPressed ? 1 : 0) - (kb.sKey.isPressed ? 1 : 0));
            if (input.sqrMagnitude < 0.01f) return;
            var dir = Quaternion.Euler(0, baseYaw + offYaw, 0) * Vector3.ClampMagnitude(input, 1f);
            var cur = player.transform.position;
            var next = cur + dir * 0.6f * dt;
            var flat = new Vector3(next.x - anchor.x, 0, next.z - anchor.z);
            if (flat.magnitude > radius) next = new Vector3(anchor.x, next.y, anchor.z) + flat.normalized * radius;
            if (Physics.CheckCapsule(next + Vector3.up * 0.45f, next + Vector3.up * (player.standHeight - 0.2f), 0.2f, ~0, QueryTriggerInteraction.Ignore)) return;   // the body
            MoveTo(next, dt);
        }

        /// Ren's chair is solid again (user: "the chair should be fully solid"): its box goes off while
        /// she sits in it (the floor-following ray landed on its seat; she rolls it in under her), and
        /// stayed off -- she walked through it afterwards. Once the walk is over, she has stood up and
        /// her capsule is clear of the chair's footprint, it's back on.
        void ResolidChair()
        {
            if (!chair || Running || !player || player.seated > 0f) return;
            var box = chair.GetComponent<Collider>();
            if (!box || box.enabled) return;
            var r = chair.GetComponentInChildren<Renderer>();
            if (!r) return;
            var b = r.bounds;
            b.Expand(new Vector3(0.6f, 0f, 0.6f));   // + her capsule's radius (0.24) and a little
            var p = player.transform.position;
            if (p.x < b.min.x || p.x > b.max.x || p.z < b.min.z || p.z > b.max.z) box.enabled = true;
        }

        /// Enter (it was the developer's →): the task that's up is done (as the auto-solve does it).
        /// False if no task is up.
        public bool SkipTask()
        {
            if (!Running || task == null || Ending) return false;
            skipTask = true;
            SkippedAt = Time.unscaledTime;
            return true;
        }

        /// The developer's → (it was Shift+→): on at 8x to the next task. False with a task up (Enter
        /// first), or nothing left to run.
        public bool FastForward()
        {
            if (!Running || task != null || Ending || StartScreen.Holding || Cutscene.Playing) return false;
            if (FastForwarding) return true;
            FastForwarding = true;
            DevPause.SetScale(FastForwardScale);
            AudioListener.volume = GameVolume.Master * 0.3f;   // eight times the footsteps and voices at once
            Debug.Log($"[Tour] fast forward from '{BeatName}'");
            return true;
        }

        void EndFastForward()
        {
            if (!FastForwarding) return;
            FastForwarding = false;
            DevPause.SetScale(1f);
            if (!Ending && !Cutscene.Playing) GameVolume.Apply();   // (the end's fade and the cutscenes have the listener)
            Debug.Log($"[Tour] fast forward stopped at '{BeatName}'");
        }

        /// Enter and → (user, 2026-12-03: one key, one action): Enter, everyone's, does the task that's
        /// up (SkipTask; an item or puzzle open for it too -- the viewer leaves Enter to this while a
        /// task is up); →, the developer's, fast forward on / off.
        void SkipKeys()
        {
            if (FastForwarding && (!Running || task != null || Ending || Cutscene.Playing || Credits.Playing)) EndFastForward();
            if (task != null && Running && !Ending && SkipKey.Take()) SkipTask();
            var kb = Keyboard.current;
            if (kb == null || !DevPause.Allowed || !kb.rightArrowKey.wasPressedThisFrame) return;
            if (PauseMenu.IsOpen || StartScreen.Holding) return;
            if (FastForwarding) EndFastForward(); else FastForward();   // again: back to normal speed
        }

        /// The tour in the scene now (for the item viewer: a task up has Enter).
        public static GuidedTour Current { get; private set; }
        /// A task is up: Enter does it (the item viewer leaves Enter alone meanwhile).
        public static bool TaskUp => Current && Current.Running && Current.task != null && !Ending;

        void OnEnable() => Current = this;

        void OnDestroy()
        {
            if (Current == this) Current = null;
            if (FastForwarding) { FastForwarding = false; DevPause.SetScale(1f); }   // a reload mid-way
        }

        // ------------------------------------------------------------------ the developer's Backspace

        /// The chapter the walk is in (GuidedTour.SceneKeys' numbers' places): the developer's Backspace
        /// goes back to its start.
        public Checkpoint Chapter { get; private set; }
        static float backAt = -10f;
        static Checkpoint backTo;
        static string backRoute;   // the route taken, for the chapter before Ren's door (A: the hall, B: the basement)

        /// The chapter before `c` in the walk; Ren's door's is the basement on Route B, else the hall.
        public static Checkpoint Before(Checkpoint c, string route) => c switch
        {
            Checkpoint.Hall => Checkpoint.Street,
            Checkpoint.Basement => Checkpoint.Hall,
            Checkpoint.Landing => route == "B" ? Checkpoint.Basement : Checkpoint.Hall,
            Checkpoint.RensRoom => Checkpoint.Landing,
            Checkpoint.Computer => Checkpoint.Landing,
            Checkpoint.Laptop => Checkpoint.Computer,
            Checkpoint.Credits => Checkpoint.Laptop,
            _ => Checkpoint.Street,
        };

        /// The developer's Backspace (user, 2026-12-03: "Backspace for going back a task/scene"): a
        /// fresh house at the start of the chapter she's in (JumpToScene); pressed again within 3 s,
        /// the chapter before that. The walk is one script and only starts at its chapters, so
        /// back goes a chapter at a time, not a task.
        public void Back()
        {
            string route = Route ?? backRoute;
            bool again = Time.realtimeSinceStartup - backAt < 3f;
            var to = again ? Before(backTo, route) : Chapter;
            backAt = Time.realtimeSinceStartup; backTo = to;
            backRoute = to == Checkpoint.Basement ? "B" : to >= Checkpoint.Landing ? route : null;   // (the hall chooses again)
            Debug.Log($"[Tour] back to {to}{(again ? " (again)" : "")}");
            JumpToScene(to);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetBack() { backAt = -10f; backRoute = null; Current = null; }

        void LateUpdate()
        {
            ResolidChair();
            CarryBag();
            if (DevPause.Paused) return;   // no panning, no skipping
            if (Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame && Running && DevPause.Allowed) Stop();   // the developer's free roam
            SkipKeys();
            float dt = Time.deltaTime;
            fade = Mathf.MoveTowards(fade, fadeTarget, dt / fadeSeconds);
            if (endPromptUntil > 0f && Time.time > endPromptUntil) { promptTarget = 0f; endPromptUntil = 0f; }
            promptA = Mathf.MoveTowards(promptA, promptTarget, dt / 0.6f);
            // the task line steps back while the gaze dwells on something (the HUD's "Open" ring
            // and label speak then; the two collided when the gaze rested low on the screen)
            hoverDim = Mathf.MoveTowards(hoverDim, player && player.Hovered ? 0.25f : 1f, dt / 0.25f);
            bool cueOn = cuePoint.HasValue && (task == null || taskT > 7f) && !OnScreen(cuePoint.Value, 0.18f);
            cueA = Mathf.MoveTowards(cueA, cueOn ? 1f : 0f, dt / 0.8f);
            if (!Running || !player || Inventory.Open || StartScreen.Holding) return;

            // the player's panning
            var pan = player.PanInput(dt);
            offYaw = Mathf.Clamp(offYaw + pan.x, -yawLimit, yawLimit);
            offPitch = Mathf.Clamp(offPitch + pan.y, -pitchLimit, pitchLimit);
            idle = player.Panning ? 0f : idle + dt;
            if (relax && idle > 1.2f)
            {
                offYaw = Mathf.SmoothDamp(offYaw, 0f, ref relaxYawVel, 0.8f, 14f, dt);
                offPitch = Mathf.SmoothDamp(offPitch, 0f, ref relaxPitchVel, 0.8f, 10f, dt);
            }
            else relaxYawVel = relaxPitchVel = 0f;
            Apply(dt);
        }

        void Apply(float dt)
        {
            breathAmp = Mathf.MoveTowards(breathAmp, breathTarget, dt * 0.12f);
            breathT += dt * Mathf.Lerp(0.3f, 0.45f, Mathf.Clamp01(breathAmp - 0.3f));   // breathing slows as it settles
            breath = Mathf.Sin(breathT * Mathf.PI * 2f) * breathAmp;
            float bobY = Mathf.Sin(bobPhase * 2f) * 0.014f * bobAmount;
            float roll = Mathf.Sin(bobPhase) * 0.35f * bobAmount;
            float pitchUp = basePitch + offPitch + breath * 0.7f;
            player.SetView(baseYaw + offYaw, -pitchUp, roll, player.StandingEye + bobY + breath * 0.012f - sitSink);
            if (lean != Vector3.zero) player.cam.position += lean;
        }

        // ------------------------------------------------------------------ presentation

        void OnGUI()
        {
            GUI.depth = 10;   // under the HUD's gaze reticle
            if (Inventory.Open || PauseMenu.IsOpen) return;   // IMGUI would draw over the item viewer
            float w = Screen.width, h = Screen.height, k = h / 1080f;
            if (cueA > 0.01f && cuePoint.HasValue) Cue(cuePoint.Value, w, h, k);
            float pa = promptA * hoverDim;
            if (pa > 0.01f && prompt != "")
            {
                // the task's line; after a line break, a second one under it, smaller (the fuse box:
                // "Find the fuse box" / "Turn on the electricity in the house" -- user, 2026-11-14)
                int nl = prompt.IndexOf('\n');
                string main = nl < 0 ? prompt : prompt.Substring(0, nl), sub = nl < 0 ? null : prompt.Substring(nl + 1);
                var st = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(34 * k), alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
                var r = new Rect(0, h * 0.70f, w, 50 * k);
                GuiText.Shadowed(r, main, st, new Color(0.95f, 0.9f, 0.79f, pa), new Color(0, 0, 0, 0.7f * pa));
                if (!string.IsNullOrEmpty(sub))
                {
                    var st2 = new GUIStyle(st) { fontSize = Mathf.RoundToInt(25 * k), fontStyle = FontStyle.Normal };
                    GuiText.Shadowed(new Rect(0, r.yMax - 4 * k, w, 38 * k), sub, st2, new Color(0.88f, 0.84f, 0.76f, pa), new Color(0, 0, 0, 0.7f * pa));
                }
            }
            if (fade > 0.001f && !StartScreen.Holding) Fill(new Rect(0, 0, w, h), new Color(0, 0, 0, Mathf.SmoothStep(0f, 1f, fade)));   // (IMGUI draws over the title's canvas: it has its own black)
        }

        /// A soft chevron at the screen edge, toward something off screen, in the cool phosphor of
        /// Ren's screen ("follow the cool light"; amber dots vanished on the landing's amber
        /// wallpaper), on a dark shadow so it reads on any wall.
        /// It stays put (it only breathes in brightness), so a fixating eye isn't chased.
        void Cue(Vector3 world, float w, float h, float k)
        {
            var cam = player.cam.GetComponent<Camera>();
            if (!cam) return;
            var local = cam.transform.InverseTransformPoint(world);
            // the turn that brings it into view, in degrees (yaw, pitch): a door 90 degrees to the
            // side and a little below pointed into the bottom corner when aimed by its screen offset
            var dir = new Vector2(Mathf.Atan2(local.x, local.z), Mathf.Atan2(local.y, new Vector2(local.x, local.z).magnitude));
            if (dir.sqrMagnitude < 1e-6f) dir = Vector2.right;
            dir.Normalize();
            float margin = 70f * k;
            var c = new Vector2(w / 2f, h / 2f);
            float sx = (w / 2f - margin) / Mathf.Max(Mathf.Abs(dir.x), 1e-3f), sy = (h / 2f - margin) / Mathf.Max(Mathf.Abs(dir.y), 1e-3f);
            var p = c + dir * Mathf.Min(sx, sy);
            // keep it in the middle of the side edges: clear of the corner panels, and right where
            // resting the gaze turns the view that way
            if (Mathf.Abs(dir.x) > Mathf.Abs(dir.y)) p.y = Mathf.Clamp(p.y, h * 0.3f, h * 0.7f);
            // chalk on the air (instructions P24: not a technical overlay): breathing a little and
            // leaning the way it points, it stays put otherwise and doesn't chase the eye
            if (!chalkArrow) chalkArrow = Resources.Load<Texture2D>("UiCue/chalk_arrow");
            if (!chalkArrow) return;
            var at = new Vector2(p.x, h - p.y) + new Vector2(dir.x, -dir.y) * (7f * k * Mathf.Sin(Time.time * 2.1f));
            var m = GUI.matrix;
            float ang = Mathf.Atan2(-dir.y, dir.x) * Mathf.Rad2Deg;
            GUIUtility.RotateAroundPivot(ang, at);
            float size = 132f * k;
            var was = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, cueA * (0.78f + 0.22f * Mathf.Sin(Time.time * 2.4f)));
            GUI.DrawTexture(new Rect(at.x - size / 2f, at.y - size / 2f, size, size), chalkArrow);
            GUI.color = was;
            GUI.matrix = m;
        }

        static Texture2D chalkArrow;

        static void Fill(Rect r, Color c) { var o = GUI.color; GUI.color = c; GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = o; }

        // ------------------------------------------------------------------ helpers

        bool OnScreen(Vector3 world, float margin)
        {
            var cam = player ? player.cam.GetComponent<Camera>() : null;
            if (!cam) return true;
            var v = cam.WorldToViewportPoint(world);
            return v.z > 0 && v.x > margin && v.x < 1 - margin && v.y > margin && v.y < 1 - margin;
        }

        static Vector3 DoorCentre(Door d)
        {
            var r = d.GetComponentInChildren<Renderer>();
            return r ? r.bounds.center : d.transform.position + Vector3.up * 1f;
        }

        static float Heading(Vector3 v) => Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg;
        static float Ease(float t) => t * t * (3f - 2f * t);

        /// Catmull-Rom through the points, sampled every ~5 cm.
        static List<Vector3> Smooth(List<Vector3> p)
        {
            var o = new List<Vector3>();
            if (p.Count < 2) { o.AddRange(p); return o; }
            for (int i = 0; i < p.Count - 1; i++)
            {
                Vector3 a = p[Mathf.Max(i - 1, 0)], b = p[i], c = p[i + 1], d = p[Mathf.Min(i + 2, p.Count - 1)];
                int n = Mathf.Max(2, Mathf.CeilToInt(Vector3.Distance(b, c) / 0.05f));
                for (int j = 0; j < n; j++)
                {
                    float t = j / (float)n, t2 = t * t, t3 = t2 * t;
                    o.Add(0.5f * (2f * b + (-a + c) * t + (2f * a - 5f * b + 4f * c - d) * t2 + (-a + 3f * b - 3f * c + d) * t3));
                }
            }
            o.Add(p[p.Count - 1]);
            return o;
        }

        /// The point `s` metres along the line; past its end, straight on.
        static Vector3 Ahead(List<Vector3> line, float L, float s)
        {
            At(line, Mathf.Min(s, L), out var p, out var tangent);
            return s <= L ? p : p + tangent.normalized * (s - L);
        }

        static void At(List<Vector3> line, float s, out Vector3 p, out Vector3 tangent)
        {
            for (int i = 1; i < line.Count; i++)
            {
                float seg = Vector3.Distance(line[i - 1], line[i]);
                if (s <= seg || i == line.Count - 1)
                {
                    p = Vector3.Lerp(line[i - 1], line[i], seg > 1e-5f ? Mathf.Clamp01(s / seg) : 1f);
                    tangent = line[i] - line[i - 1];
                    if (tangent.sqrMagnitude < 1e-8f) tangent = Vector3.forward;
                    return;
                }
                s -= seg;
            }
            p = line[line.Count - 1]; tangent = Vector3.forward;
        }
    }
}
