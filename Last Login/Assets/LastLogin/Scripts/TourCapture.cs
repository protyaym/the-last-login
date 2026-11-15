using System.Collections;
using System.IO;
using UnityEngine;

namespace LastLogin
{
    /// Plays Chapter 1 hands-free and saves frames, to review what editor snapshots can't show:
    /// the guided walk's bars, task lines, edge cue, the tray call, the reticle and its dwell,
    /// the torch, the item viewer and the puzzle, the power coming back. Inert unless the player
    /// is started with `-tourCapture <dir>`. A scripted gaze (PlayerController.GazeOverride)
    /// does what a player with an eye tracker would: rests on the house key in the tray, on the
    /// front door, searches the dark hall for the fuse box (looking at
    /// the screen edge), rests on it, then on the loose fuse and each room's lever; picks up the
    /// family photo on the hall table, looks across its dusty glass and rests on Ren; on the
    /// landing waits for the edge cue, pans to
    /// Ren's door and rests on it; in his room takes each clue in turn (note, book, headset,
    /// drawing) and keeps it, then switches his computer on and watches the end of the chapter
    /// (the boot, the lights failing, Ren's question). Then quits.
    public class TourCapture : MonoBehaviour
    {
        public GuidedTour tour;
        public PlayerController player;
        string dir;

        void Start()
        {
            var args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "-tourCapture");
            if (i < 0) { enabled = false; return; }
            dir = i + 1 < args.Length && !args[i + 1].StartsWith("-") ? args[i + 1] : Path.Combine(Application.persistentDataPath, "tour_capture");
            Directory.CreateDirectory(dir);
            if (!tour) tour = FindAnyObjectByType<GuidedTour>();
            if (!player) player = FindAnyObjectByType<PlayerController>();
            StartCoroutine(Run());
        }

        Vector2 Centre => new Vector2(Screen.width / 2f, Screen.height / 2f);
        Camera Cam => player.cam.GetComponent<Camera>();

        IEnumerator Run()
        {
            var inv = Inventory.Instance;
            AudioListener.volume = 0f;   // a capture runs silent: no voices through whoever's speakers
            PlayerController.GazeOverride = Centre;
            // the title: rest the gaze on START (the real thing, by the scripted gaze)
            if (StartScreen.Holding)
            {
                yield return Wait(1f); yield return Shot("00_title");
                PlayerController.GazeOverride = StartScreen.Instance.StartCentre;
                yield return Wait(1.2f); yield return Shot("00a_title_dwell");
                // (StartScreen.RouteOnTitle: the two routes come up after START: the capture plays Route A)
                if (StartScreen.RouteOnTitle)
                {
                    yield return Until(() => StartScreen.Instance.ChoosingRoute, 6f);
                    PlayerController.GazeOverride = Centre;
                    yield return Wait(0.8f); yield return Shot("00c_title_routes");
                    PlayerController.GazeOverride = StartScreen.Instance.RouteACentre;
                    yield return Wait(1.2f); yield return Shot("00d_title_route_a_dwell");
                }
                yield return Until(() => !StartScreen.Holding, 6f);
                PlayerController.GazeOverride = Centre;
            }
            yield return Wait(1.2f); yield return Shot("01_fade_in");
            yield return Wait(1.6f); yield return Shot("01a_cab_pulls_away");
            yield return Until(() => tour.BeatName == "Taxi door"); yield return Shot("00b_taxi_door");
            yield return Until(() => tour.BeatName == "Step away"); yield return Wait(2.5f); yield return Shot("00c_step_away");
            yield return Until(() => tour.BeatName == "Bag on the street"); yield return Wait(1.7f); yield return Shot("01a2_bag");
            yield return Until(() => tour.BeatName == "Cutting"); yield return Wait(0.9f); yield return Shot("01a3_cutting_out"); yield return Wait(2.5f); yield return Shot("01b_cutting");
            yield return Until(() => tour.BeatName == "Fold"); yield return Wait(0.5f); yield return Shot("01b2_fold"); yield return Wait(0.8f); yield return Shot("01b3_fold");
            yield return Until(() => tour.BeatName == "The house"); yield return Wait(1.8f); yield return Shot("01c_the_house");   // (no swing, no sky: user)
            yield return Until(() => tour.BeatName == "Front path"); yield return Wait(3.4f); yield return Shot("03_torch_arrives");

            PlayerController.GazeOverride = Centre;

            yield return Until(() => tour.AwaitingTask && tour.BeatName == "Front door"); yield return Wait(1f); yield return Shot("06_task_front_door");
            yield return RestOn(tour.frontDoor, "07_dwell_front_door");
            yield return Until(() => !tour.AwaitingTask);
            PlayerController.GazeOverride = Centre;

            // the dark hall, the torch
            yield return Until(() => tour.BeatName == "Hesitation"); yield return Wait(2.2f); yield return Shot("08_hesitation");
            yield return Until(() => tour.BeatName == "Torch"); yield return Wait(2.2f); yield return Shot("09_torch_on");
            yield return Until(() => tour.BeatName == "Threshold"); yield return Wait(3.5f); yield return Shot("10_into_the_hall");
            yield return Until(() => tour.BeatName == "Close the door", 15f); yield return Wait(2f); yield return Shot("10b_she_closes_the_door");

            // the fuse box: search the dark hall for it with the torch, open it, do its task
            yield return Until(() => tour.AwaitingTask && tour.BeatName == "Fuse box"); yield return Wait(1.5f); yield return Shot("13_task_fuse_box"); yield return Wait(7.5f); yield return Shot("13b_chalk_arrow");
            yield return LookFor(tour.fuseBox ? PointOf(tour.fuseBox) : Vector3.zero);
            yield return Wait(0.6f); yield return Shot("14_found_fuse_box");
            yield return RestOnThing(tour.fuseBox, "15_dwell_fuse_box");
            yield return FuseAndLevers(inv);
            PlayerController.GazeOverride = Centre;
            yield return Wait(0.55f); yield return Shot("17_power_flicker");
            yield return Until(() => tour.lights && !tour.lights.PoweringOn); yield return Wait(0.6f); yield return Shot("18_power_on");

            // the family photo on the hall table: picked up, the glass wiped, Ren pointed out
            yield return Until(() => tour.BeatName == "Close fuse box", 20f); yield return Wait(0.8f); yield return Shot("18a_she_shuts_the_fuse_box");   // (no longer the player's task)
            yield return Until(() => tour.AwaitingTask && tour.BeatName == "Family photo", 20f); yield return Wait(1.2f); yield return Shot("18b_task_photo");
            yield return RestOnThing(tour.familyPhoto, "18c_dwell_photo");
            yield return FamilyPhoto(inv);
            PlayerController.GazeOverride = Centre;

            yield return Until(() => tour.BeatName == "Stairs"); yield return Wait(5f); yield return Shot("19_stairs");
            yield return Wait(5f); yield return Shot("20_climb");

            yield return Until(() => tour.AwaitingTask && tour.BeatName == "Landing"); yield return Wait(1.5f); yield return Shot("21_task_rens_door");
            yield return Wait(7f); yield return Shot("22_edge_cue");
            yield return LookFor(DoorCentre(tour.renDoor));
            yield return Wait(0.6f); yield return Shot("23_found_rens_door");
            yield return RestOn(tour.renDoor, "24_dwell_rens_door");
            yield return Until(() => !tour.AwaitingTask);
            PlayerController.GazeOverride = Centre;

            yield return Until(() => tour.BeatName == "Doorway"); yield return Wait(3f); yield return Shot("25_doorway");
            yield return Until(() => tour.BeatName == "Ren's room"); yield return Wait(1f); yield return Shot("26_rens_room");
            // the clues, one at a time (only the task's one shines): the task line, the dwell on
            // it, its picture in the viewer with the gaze resting on KEEP
            var clues = new (Pickup item, string name)[] { (tour.renNote, "27_note"), (tour.book, "28_book"), (tour.headset, "29_headset"), (tour.drawing, "30_drawing") };
            foreach (var (item, name) in clues)
            {
                if (!item) continue;
                yield return Until(() => tour.AwaitingTask && tour.TaskTarget == item, 30f);
                yield return Wait(1.2f); yield return Shot(name + "_task");
                yield return RestOnThing(item, name + "_dwell");
                yield return Keep(inv, name + "_viewer");
                PlayerController.GazeOverride = Centre;
            }
            // his computer: she sits, the player switches it on, it boots, the lights fail, Ren types
            yield return Until(() => tour.Seating, 30f); yield return Wait(0.7f); yield return Shot("30b_bag_down"); yield return Wait(1.2f); yield return Shot("30c_chair_back"); yield return Wait(1.8f); yield return Shot("30d_turned_away"); yield return Wait(1.4f); yield return Shot("31_sitting"); yield return Wait(1.5f); yield return Shot("31b_swivel");
            yield return Until(() => tour.AwaitingTask && tour.BeatName == "Computer", 30f); yield return Wait(1.2f); yield return Shot("32_task_computer");
            if (tour.computer)
            {
                bool shotTaken = false;
                for (float t = 0; t < 8f && !tour.computer.On; t += Time.deltaTime)
                {
                    PlayerController.GazeOverride = Cam.WorldToScreenPoint(PointOf(tour.computer));
                    if (!shotTaken && player.Dwell01 > 0.6f) { shotTaken = true; yield return Shot("33_dwell_computer"); }
                    yield return null;
                }
            }
            PlayerController.GazeOverride = Centre;
            yield return Until(() => tour.BeatName == "Boot", 10f); yield return Wait(3.5f); yield return Shot("34_boot");
            yield return Until(() => tour.BeatName == "Blackout", 10f); yield return Wait(1.3f); yield return Shot("35_lights_failing");
            yield return Until(() => tour.lights && !tour.lights.lightsOn && !tour.lights.PoweringOff, 10f); yield return Wait(1f); yield return Shot("36_dark");
            yield return Until(() => tour.terminal && tour.terminal.Text.Contains("Who is this?"), 20f); yield return Wait(0.6f); yield return Shot("37_who_is_this");
            // she answers: leaning in, the screen twice as big; the talk; she sits back
            yield return Until(() => tour.BeatName == "Conversation", 20f); yield return Wait(3.4f); yield return Shot("37b_leaning_in");
            // the talk: the surge (sparks, the lights), the talk going on, her last line
            bool surgeShot = false, sevenShot = false, endShot = false; bool thoughtShot = false;
            for (float guard = 0; tour.Running && guard < 400f; guard += Time.deltaTime)
            {
                if (!thoughtShot && Voice.Thought != "") { thoughtShot = true; yield return Wait(0.4f); yield return Shot("37c_inner_voice"); }
                // the machine failing (TerminalFailing.Fault): hung, the brownout's depth, the error and smoke, after
                if (!surgeShot && tour.BeatName == "Failing") { surgeShot = true; yield return Wait(1.0f); yield return Shot("37e_failing_a_hung"); yield return Wait(2.15f); yield return Shot("37e_failing_b_brownout"); yield return Wait(2.6f); yield return Shot("37e_failing_c_error"); yield return Wait(2.5f); yield return Shot("37e_failing_d_smoke"); }
                if (!sevenShot && tour.terminal && tour.terminal.Text.Contains("seven years.")) { sevenShot = true; yield return Wait(0.8f); yield return Shot("37f_seven_years"); }
                if (!endShot && tour.terminal && tour.terminal.Text.Contains("to do.")) { endShot = true; yield return Wait(1.2f); yield return Shot("37g_i_know_what_to_do"); }
                // her laptop: the bag, the laptop, its cable into the serial port -- by gaze
                if (tour.AwaitingTask && tour.TaskTarget is ChiroBag bagTask)
                {
                    yield return Wait(1f); yield return Shot("39_task_bag");
                    yield return RestOn(bagTask, "39b_dwell_bag", () => bagTask.Opened);
                    yield return Until(() => tour.BeatName == "Laptop", 8f); yield return Shot("40_laptop_out");
                }
                if (tour.AwaitingTask && tour.TaskTarget is ChiroLaptop lapTask)
                {
                    yield return Wait(0.8f); yield return Shot("40b_task_laptop");
                    yield return RestOn(lapTask, "40c_dwell_laptop", () => Inventory.Open);
                    var cable = inv ? inv.Cable : null;
                    if (cable != null)
                    {
                        yield return Wait(0.6f); yield return Shot("41_cable_panel");
                        bool shotTaken = false;
                        for (float t = 0; t < 4f && !cable.Holding; t += Time.deltaTime)
                        {
                            PlayerController.GazeOverride = cable.PlugScreen;
                            if (!shotTaken && cable.Dwell01 > 0.6f) { shotTaken = true; yield return Shot("41b_dwell_plug"); }
                            yield return null;
                        }
                        // carried to the printer port first (it doesn't fit), then the serial port
                        for (float t = 0; t < 2.2f; t += Time.deltaTime) { PlayerController.GazeOverride = cable.PortScreen(6); yield return null; }
                        yield return Shot("41c_doesnt_fit");
                        shotTaken = false;
                        for (float t = 0; t < 4f && !cable.Connected; t += Time.deltaTime)
                        {
                            PlayerController.GazeOverride = cable.PortScreen(CablePuzzle.Serial);
                            if (!shotTaken && cable.Dwell01 > 0.6f) { shotTaken = true; yield return Shot("41d_dwell_serial"); }
                            yield return null;
                        }
                        yield return Wait(0.6f); yield return Shot("41e_connected");
                        PlayerController.GazeOverride = Centre;
                        yield return Until(() => !Inventory.Open, 4f); yield return Wait(1f); yield return Shot("42_cable_to_the_pc");
                    }
                }
                // Ren's files on his screen: Copy, by gaze; the transfer; "Copy successful."
                if (tour.AwaitingTask && tour.TaskTarget is ScreenButton copyKey)
                {
                    yield return Wait(1.2f); yield return Shot("43_choice");
                    yield return RestOn(copyKey, "43b_dwell_copy", () => !tour.AwaitingTask);
                    yield return Wait(2.5f); yield return Shot("44_copying");
                    yield return Until(() => tour.terminal && tour.terminal.Copied, 15f); yield return Wait(0.9f); yield return Shot("45_copy_successful");
                    yield return Until(() => tour.BeatName == "Ren on the laptop", 8f); yield return Wait(2.6f); yield return Shot("46_her_laptop");
                    yield return Until(() => tour.laptop && tour.laptop.display && tour.laptop.display.Text.Contains("with you"), 20f); yield return Wait(0.8f); yield return Shot("47_always_with_you"); yield return Until(() => tour.BeatName == "Cutscene", 15f); yield return Wait(0.6f); yield return Shot("48_cutscene_slot");
                }
                yield return null;
            }
            yield return Wait(1f); yield return Shot("38_end");
            yield return Wait(0.5f);
            PlayerController.GazeOverride = null;
            Application.Quit();
        }

        /// Rest the gaze on a world thing until `done`; shoot when the dwell is part done.
        IEnumerator RestOn(Component thing, string shot, System.Func<bool> done)
        {
            bool shotTaken = false;
            for (float t = 0; t < 8f && !done(); t += Time.deltaTime)
            {
                PlayerController.GazeOverride = Cam.WorldToScreenPoint(PointOf(thing));
                if (!shotTaken && player.Dwell01 > 0.6f) { shotTaken = true; yield return Shot(shot); }
                yield return null;
            }
            PlayerController.GazeOverride = Centre;
        }

        /// Look toward the screen edge on the side of `world` until it comes into view.
        IEnumerator LookFor(Vector3 world)
        {
            for (float t = 0; t < 14f && !OnScreen(world, 0.3f); t += Time.deltaTime)
            {
                var local = Cam.transform.InverseTransformPoint(world);
                PlayerController.GazeOverride = new Vector2(local.x > 0 ? Screen.width * 0.97f : Screen.width * 0.03f, Screen.height * 0.5f);
                yield return null;
            }
            PlayerController.GazeOverride = Cam.WorldToScreenPoint(world);
        }

        /// Rest the gaze on a world thing (an item, the fuse box) until it opens the viewer or
        /// the puzzle; shoot when the dwell is part done.
        IEnumerator RestOnThing(Component thing, string shot)
        {
            if (!thing) yield break;
            bool shotTaken = false;
            for (float t = 0; t < 8f && !Inventory.Open; t += Time.deltaTime)
            {
                PlayerController.GazeOverride = Cam.WorldToScreenPoint(PointOf(thing));
                if (!shotTaken && player.Dwell01 > 0.6f) { shotTaken = true; yield return Shot(shot); }
                yield return null;
            }
            if (!shotTaken) Debug.LogWarning("[TourCapture] the dwell never reached " + thing.name);
        }

        /// The viewer or the puzzle is up: rest the gaze on its first button (KEEP / SKIP), shoot
        /// part way through the dwell, wait for it to close.
        IEnumerator Keep(Inventory inv, string shot)
        {
            yield return Until(() => Inventory.Open, 3f);
            if (!inv || !Inventory.Open) yield break;
            yield return null;
            PlayerController.GazeOverride = inv.TargetCentre(0);
            yield return Until(() => inv.Dwell01 > 0.6f, 5f); yield return Shot(shot);
            yield return Until(() => !Inventory.Open, 5f);
        }

        /// The fuse box's task, by gaze: the loose fuse (shot mid-dwell, then seated), each room's
        /// lever (shot resting on the third), every lamp lit.
        IEnumerator FuseAndLevers(Inventory inv)
        {
            yield return Until(() => Inventory.Open, 3f);
            var box = inv ? inv.Fuses : null;
            if (box == null) yield break;
            yield return Wait(0.8f); yield return Shot("16a_puzzle");
            PlayerController.GazeOverride = box.FuseScreen;
            yield return Until(() => box.Dwell01 > 0.6f, 3f); yield return Shot("16b_fuse_dwell");
            yield return Until(() => box.FuseIn, 3f); yield return Wait(0.3f); yield return Shot("16c_fuse_in");
            for (int r = 0; r < FusePuzzle.Rooms.Length; r++)
            {
                int room = r;
                PlayerController.GazeOverride = box.LeverScreen(room);
                if (room == 2) { yield return Until(() => box.Dwell01 > 0.6f, 3f); yield return Shot("16d_lever_dwell"); }
                yield return Until(() => box.RoomOn(room), 3f);
            }
            yield return Wait(0.45f); yield return Shot("16e_all_on");
            yield return Until(() => !Inventory.Open, 3f);
        }

        /// The photo in her hands, by gaze: the dusty glass, a look back and forth across it (shot
        /// part way), the question, the gaze resting on Ren (shot mid-dwell), his name.
        IEnumerator FamilyPhoto(Inventory inv)
        {
            yield return Until(() => Inventory.Open, 3f);
            var view = inv ? inv.Photo : null;
            if (view == null || !Inventory.Open) yield break;
            yield return Wait(0.6f); yield return Shot("18d_dusty_glass");
            for (int row = 0; row < 8 && view.Wiping; row++)
                for (int k = 0; k <= 10 && view.Wiping; k++)
                {
                    float u = Mathf.Lerp(0.2f, 0.8f, (row % 2 == 0 ? k : 10 - k) / 10f);
                    PlayerController.GazeOverride = view.PictureScreen(u, Mathf.Lerp(0.82f, 0.18f, row / 7f));
                    yield return Wait(0.09f);
                    if (row == 2 && k == 5) yield return Shot("18e_wiping");
                }
            yield return Until(() => view.Asking, 3f); yield return Wait(0.5f); yield return Shot("18f_point_out");
            PlayerController.GazeOverride = view.PersonScreen(view.AnswerIndex);
            yield return Until(() => view.Dwell01 > 0.6f, 3f); yield return Shot("18g_resting_on_ren");
            yield return Until(() => view.Answered, 3f); yield return Wait(0.4f); yield return Shot("18h_ren");
            yield return Until(() => !Inventory.Open, 4f);
        }

        static Vector3 PointOf(Component c) { var col = c.GetComponentInChildren<Collider>(); return col ? col.bounds.center : c.transform.position; }

        /// Keep the gaze on the door (it may drift on screen while the view settles); shoot when
        /// the dwell ring is part filled.
        IEnumerator RestOn(Door door, string shot)
        {
            bool shotTaken = false;
            for (float t = 0; t < 8f && door.target < 0.5f; t += Time.deltaTime)
            {
                PlayerController.GazeOverride = Cam.WorldToScreenPoint(DoorCentre(door));
                if (!shotTaken && player.Dwell01 > 0.6f) { shotTaken = true; yield return Shot(shot); }
                yield return null;
            }
            if (!shotTaken) Debug.LogWarning("[TourCapture] the dwell never reached " + door.name);
        }

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, name + ".png"));
            Debug.Log("[TourCapture] " + name);
        }

        static IEnumerator Wait(float s) { for (float t = 0; t < s; t += Time.deltaTime) yield return null; }

        static IEnumerator Until(System.Func<bool> done, float timeout = 90f)
        {
            for (float t = 0; t < timeout && !done(); t += Time.deltaTime) yield return null;
        }

        bool OnScreen(Vector3 w, float margin)
        {
            var v = Cam.WorldToViewportPoint(w);
            return v.z > 0 && v.x > margin && v.x < 1 - margin && v.y > margin && v.y < 1 - margin;
        }

        static Vector3 DoorCentre(Door d)
        {
            var r = d.GetComponentInChildren<Renderer>();
            return r ? r.bounds.center : d.transform.position + Vector3.up;
        }
    }
}
