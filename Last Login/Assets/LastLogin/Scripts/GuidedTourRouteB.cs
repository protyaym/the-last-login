using System.Collections;
using UnityEngine;

namespace LastLogin
{
    /// The two routes (see GuidedTour.Run): chosen in the hall (user, 2026-11-11). Beside the family
    /// photo on the hall table lies Dad's note to Chiro ("go down to the basement"): a visitor who
    /// reads it (a rest of the eyes on it, during the photo or the breath after) goes down the hall
    /// (Route B); one who only turns the photo over goes up the stairs (Route A, the original
    /// chapter). (Before: ROUTE A / ROUTE B on the title, now StartScreen.RouteOnTitle.) Both go on the
    /// same way from the foot of the stairs: the climb, Ren's door, his room, his clues, his
    /// computer, the talk, the laptop.
    ///
    /// Route B: the back hall -> open the basement door -> down to Dad's workshop -> four finds
    /// that tell the backstory, each one thing in a few lines, Chiro's thought (Voice.Think) the
    /// half-step between:
    ///   1. Ren's note to Dad, 7/13/92 ("Full session tonight. ... Don't tell Mom.", his helmet
    ///      doodled with an arrow into a computer) -- "He told Dad. Not me."
    ///   2. Dad's statement to the sheriff ("I believe he ran away." struck through; in pencil "He
    ///      never left the house.") -- "Dad knew."
    ///   3. Dad's log (every July 14: "No answer."; "The cursor moved."; "The drive is dying.";
    ///      "His clock still says July 13.") -- "Still July 13... for Ren?"
    ///   4. Dad's grey 9-pin serial cable on the JUNK box -- "Maybe this will come in useful. Ren's room next." (Kept: in
    ///      Ren's room it is the cable she connects her laptop with -- UseDadsCable.)
    /// -> back up the basement stairs, through the back hall to the main stairs.
    public partial class GuidedTour
    {
        [Header("Route B")]
        public Door basementDoor;
        public Pickup renNoteToDad, dadStatement, dadLog, dadCable;
        [Tooltip("Dad's note on the hall table, by the family photo: reading it takes the walk to the basement")]
        public Pickup dadNote;

        /// The visitor read Dad's note in the hall (its viewer opened and closed, kept or put back).
        public bool NoteRead { get; private set; }
        bool noteOnOffer;

        /// Dad's note may be read now (beside the photo's task, and in the breath after it). Optional,
        /// like closing the front door: it never shines as the task does.
        void OfferNote(bool on)
        {
            if (!inventory || !dadNote) { noteOnOffer = false; return; }
            inventory.ItemKept -= NoteSeen; inventory.ItemPutBack -= NoteSeen;
            noteOnOffer = on && BasementChoice && !NoteRead && PresetRoute == null;
            if (noteOnOffer) { inventory.ItemKept += NoteSeen; inventory.ItemPutBack += NoteSeen; }
        }

        void NoteSeen(Pickup p) { if (p == dadNote) NoteRead = true; }

        /// The route taken ("A" or "B"; null until the walk reaches the hall). Room-key jumps past
        /// the hall take A.
        public string Route { get; private set; }

        /// Route B's poses (feet, view yaw, view pitch + up), also the editor snapshots.
        public static readonly (string name, Vector3 feet, float yaw, float pitchUp)[] RouteBShots =
        {
            ("b_1_the_choice", new Vector3(0.45f, 0.645f, 2.6f), 139.6f, -17.8f),
            ("b_2_basement_door", new Vector3(-0.50f, 0.63f, -1.15f), 0f, -6f),
            ("b_3_top_of_the_stairs", new Vector3(-0.50f, 0.63f, -0.78f), 0f, -30f),
            ("b_4_foot_of_the_stairs", new Vector3(-0.72f, -1.85f, 3.00f), 256f, -6f),
            ("b_5_rens_note", new Vector3(-3.00f, -1.85f, 2.10f), 341f, 6f),
            ("b_6_dads_desk", new Vector3(-2.45f, -1.85f, -0.55f), 192f, -6f),
            ("b_7_junk_box", new Vector3(-2.25f, -1.85f, -0.85f), 196f, -24f),
        };

        /// Chiro's inner voice on Route B. DRAFT lines; no recordings yet (Voice says so, once each).
        public static readonly (string after, string id, string text)[] RouteBThoughts =
        {
            ("Dad's note", "routeb_dadnote", "The basement. What did you keep, Dad?"),
            ("Dad's workshop", "routeb_workshop", "Nobody came down here but Dad and Ren."),
            ("The note", "routeb_note", "He told Dad. Not me."),
            ("The statement", "routeb_statement", "Dad knew."),
            ("The repair log", "routeb_log", "Still July 13... for Ren?"),
            ("The cable", "routeb_cable", "Maybe this will come in useful. Ren's room next."),
            ("Dad's cable", "routeb_dadcable", "Dad's cable. He kept it for this."),
        };

        /// Route B's ending (user, 2026-11-12): the cable she plugs into her laptop and Ren's PC is
        /// the one she took from Dad's JUNK box -- the same grey cable as on Route A, so nothing
        /// changes on the desk; it leaves her tray (shrinking away) and she thinks of him. Only
        /// when she has it (Route B keeps it: KEEP only); Route A says nothing about the cable.
        IEnumerator UseDadsCable()
        {
            if (!inventory || !dadCable || !inventory.items.Contains(dadCable)) yield break;
            BeatName = "Dad's cable";
            inventory.Remove(dadCable);
            Sfx.Cue("cable_handle", 0.6f);   // out of her bag, onto the desk
            float th = Think("Dad's cable");
            if (th > 0f) yield return Hold(Mathf.Min(th + 0.3f, 4f));
        }

        /// Route B's way back from the JUNK box on Dad's desk up into the back hall.
        static readonly Vector3[] BasementToBackHall =
        {
            P(-1.95f, 0.35f), P(-1.75f, 1.6f), P(-1.45f, 2.45f), P(-1.15f, 2.88f), P(-0.72f, 3.0f), P(-0.52f, 2.7f),
            P(-0.50f, 2.1f), P(-0.50f, 0.9f), P(-0.50f, -0.3f), P(-0.50f, -0.85f),
        };
        /// ... and on through the back hall, along the hall beside the stairs, round the stair's foot
        /// in one curve (clear of the newel, short of the front door) and up to the landing where
        /// Route A's climb ends.
        public static readonly Vector3[] BackHallToRensDoor =
        {
            P(-0.20f, -1.15f), P(0.25f, -0.9f), P(0.45f, -0.1f), P(0.45f, 1.2f), P(0.30f, 2.15f), P(0.0f, 2.58f), P(-0.40f, 2.68f),
            P(-0.64f, 2.45f), P(-0.65f, 2.0f), P(-0.65f, 1.0f), P(-0.63f, 0.1f), P(-0.597f, -0.368f),
        };

        void FindTwoRoutes()
        {
            if (!basementDoor) basementDoor = GameObject.Find("Basement door")?.GetComponent<Door>();
            if (!renNoteToDad) renNoteToDad = GameObject.Find("Secret_RensNote")?.GetComponent<Pickup>();
            if (!dadStatement) dadStatement = GameObject.Find("Secret_DadStatement")?.GetComponent<Pickup>();
            if (!dadLog) dadLog = GameObject.Find("Secret_RepairLog")?.GetComponent<Pickup>();
            if (!dadCable) dadCable = GameObject.Find("Workshop_NullModemCable")?.GetComponent<Pickup>();
            if (!dadNote) dadNote = GameObject.Find("Secret_DadNote")?.GetComponent<Pickup>();
            // (user, 2026-11-14: "remove option to go to basement and ren's dad note") -- the note
            // is off the hall table and nothing asks the way: the visitor always goes up to Ren's
            // room (Route A). Route B stays in the code for a preset route only (tests, developer).
            if (!BasementChoice && dadNote) dadNote.gameObject.SetActive(false);
        }

        /// Dad's note on the hall table and the "Where now?" choice it leads to. Off (user, 2026-11-14);
        /// on again (user, 2026-12-03: "after Chiro enters the house and sees the photo of her and Ren,
        /// then picks up Dad's note, then she will have the 2 options").
        public static bool BasementChoice = true;

        // ------------------------------------------------------------------ the route

        /// A route set before the walk: the title's buttons (StartScreen.RouteOnTitle), the tests,
        /// the developer. Kept across a room key's reload. Null: the hall decides (Dad's note).
        public static string PresetRoute;

        /// The choice after Dad's note (user, 2026-11-12: "give the player 2 options"): the button
        /// (5 x 7 capitals, at most 11) and the line under it. DRAFT words.
        public const string ChoiceHeading = "Where now?";
        public static readonly (string button, string line) ChoiceRen = ("REN'S ROOM", "Up to the light he left on"),
                                                             ChoiceBasement = ("BASEMENT", "Down to what Dad kept");
        /// Under each card (user, 2026-11-14: a time estimate on the choice): from the choice to the
        /// visit's end for a visitor who takes their time over the tasks. Route A: 3.7 min of scripted
        /// time from here (measured: GuidedWalkViewIsSmooth, every task done at once) + ~8 s for each
        /// of its 12 tasks. Route B: its basement walks, holds and thoughts add ~1.1 min (summed from
        /// RouteB's script, not measured) and 5 more tasks with viewers ~1 min. DRAFT, to tune in playtests.
        public const string ChoiceRenTime = "About 6 minutes", ChoiceBasementTime = "About 8 minutes";
        /// The cards' pictures (Resources/RouteChoice: crops of the game's own renders -- Ren's door
        /// with his light at its edge; Dad's workbench, the JUNK box under his statement).
        public static Texture2D ChoicePicture(string which) => Resources.Load<Texture2D>("RouteChoice/" + which);

        /// How the route was settled: "preset", "only the photo", "chose Ren's room", "chose the
        /// basement", "chosen for the visitor" (auto-solve).
        public string RouteReason { get; private set; }

        /// Where the routes part, in the hall: a visitor who reads Dad's note is asked at once which
        /// way -- up to Ren's room (Route A) or down to the basement (Route B); one who only turned the
        /// photo over goes up to Ren's room. A preset route wins (no question).
        IEnumerator Choose()
        {
            if (PresetRoute != null) { Route = PresetRoute == "B" ? "B" : "A"; RouteReason = "preset"; }
            else if (!BasementChoice) { Route = "A"; RouteReason = "no basement choice"; }
            else if (!NoteRead || !inventory) { Route = NoteRead ? "B" : "A"; RouteReason = NoteRead ? "Dad's note read" : "only the photo"; }
            else yield return AskRoute();
            Debug.Log($"[Tour] route {Route} ({RouteReason})");
        }

        /// The two ways on screen (Inventory.ShowChoice, by gaze like the menus); left Ren's room,
        /// right the basement. Nobody waits for ever: after autoSolveAfter it's Ren's room (the
        /// shorter way), as the other tasks are done for a visitor who doesn't.
        IEnumerator AskRoute()
        {
            BeatName = "Which way";
            int pick = -1;
            while (Inventory.Open) yield return null;
            inventory.ShowChoice(ChoiceHeading, ChoiceRen.button, ChoiceRen.line, ChoicePicture("ren"), ChoiceRenTime,
                ChoiceBasement.button, ChoiceBasement.line, ChoicePicture("basement"), ChoiceBasementTime, i => pick = i);
            float waited = 0f;
            bool forVisitor = false;
            while (pick < 0)
            {
                waited += Time.deltaTime;   // (stands still while paused)
                if (autoSolveAfter > 0f && waited >= autoSolveAfter)
                {
                    forVisitor = true; AutoSolved++;
                    Debug.Log("[Tour] 'Which way' done for the visitor");
                    inventory.Choose(0);
                }
                if (!inventory.ChoiceOpen && pick < 0) pick = 0;   // closed some other way: up
                yield return null;
            }
            Route = pick == 1 ? "B" : "A";
            RouteReason = forVisitor ? "chosen for the visitor" : pick == 1 ? "chose the basement" : "chose Ren's room";
        }

        // ------------------------------------------------------------------ Route B

        Vector3 FeetB(int i) => RouteBShots[i].feet;

        IEnumerator RouteB()
        {
            // past the stairs into the back hall, round to the basement door (left ajar)
            BeatName = "Back hall";
            Chapter = Checkpoint.Basement;
            yield return Walk(new[] { P(0.50f, 1.2f), P(0.45f, 0.0f), P(0.25f, -0.85f), P(-0.15f, -1.2f), P(-0.50f, -1.15f) },
                0.5f, RouteBShots[1].yaw, RouteBShots[1].pitchUp, -3f, 1.1f);

            // the basement door: the player's turn
            BeatName = "Basement door";
            yield return DoorTask("Open the basement door", basementDoor, FeetB(1), 0.4f);

            // (user, 2026-11-12: the basement's walks 1.1x -- `BasementPace` -- all but the one to the
            // workbench, which keeps its 0.45)
            // the top of the stairs: a look down first (1.8 s; it was 2.2), then the way down,
            // facing ahead (turning between the stair walls swung the view into the plywood)
            BeatName = "Top of the stairs";
            yield return Walk(new[] { P(-0.50f, -0.78f) }, 0.3f * BasementPace, RouteBShots[2].yaw, RouteBShots[2].pitchUp, -12f, 0.35f);
            yield return Hold(1.8f);
            // down, and on without a stop (user: it paused at the bottom facing the wall): past the
            // stair wall's end the way curves left into the room and her eyes turn with it, onto
            // Dad's workshop (heading ~258); the turn only over the last half metre, clear of the
            // stair walls
            BeatName = "Down the stairs";
            yield return Walk(new[] { P(-0.50f, -0.3f), P(-0.50f, 0.9f), P(-0.50f, 2.1f), P(-0.50f, 2.75f), P(-0.66f, 2.93f), P(-0.92f, 2.96f) },
                0.34f * BasementPace, 258f, -6f, -20f, 0.55f);

            // Dad's workshop: a brief stop, taking it in, and on (her thought runs on as she walks)
            BeatName = "Dad's workshop";
            Think("Dad's workshop");
            yield return Hold(1.2f);

            // 1. Ren's note on the pegboard over the workbench (wide of the stair wall's end and the
            //    bench's corner, round the stool)
            BeatName = "To the workbench";
            yield return Walk(new[] { P(-1.20f, 2.92f), P(-1.45f, 2.45f), P(-2.00f, 1.85f), P(-2.60f, 1.75f), P(-3.00f, 2.10f) },
                0.45f, RouteBShots[4].yaw, RouteBShots[4].pitchUp, -2f, 1.0f);
            yield return Find("The note", "Take Ren's note", renNoteToDad, FeetB(4));

            // 2-3. Dad's statement over his desk, his log open on it
            BeatName = "To Dad's desk";
            yield return Walk(new[] { P(-2.30f, 1.30f), P(-1.95f, 0.35f), P(-2.45f, -0.55f) },
                0.45f * BasementPace, RouteBShots[5].yaw, RouteBShots[5].pitchUp, -6f, 1.2f);
            yield return Find("The statement", "Take Dad's statement", dadStatement, FeetB(5));
            yield return Find("The repair log", "Take Dad's log", dadLog, FeetB(5));

            // 4. the cable on the JUNK box at the end of his desk, a step over
            BeatName = "To the JUNK box";
            yield return Walk(new[] { P(-2.25f, -0.85f) }, 0.3f * BasementPace, RouteBShots[6].yaw, RouteBShots[6].pitchUp, -14f, 0.35f);
            yield return Find("The cable", "Take Dad's cable", dadCable, FeetB(6));

            // a held breath, then back up the basement stairs into the back hall
            BeatName = "What Dad knew";
            yield return Breathe(2.5f);
            // ... and on, without a stop, up to Ren's door (user, 2026-11-13: it stopped at the top of
            // the basement stairs and again at the foot of the main stairs): up into the back hall,
            // round, along the hall, round the stair's foot and up, her eyes ahead -- up each flight,
            // level along the hall -- and over the last metres onto his door
            BeatName = "Back upstairs";
            var way = new System.Collections.Generic.List<Vector3>(BasementToBackHall);
            way.AddRange(BackHallToRensDoor);
            var top = way[way.Count - 1];
            float doorYaw = 190f, doorPitch = -1f;
            if (renDoor)
            {
                var to = DoorCentre(renDoor) - new Vector3(top.x, StairTopY + player.StandingEye, top.z);
                doorYaw = Heading(to);
                doorPitch = Mathf.Clamp(Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg, -12f, 4f);
            }
            var climb = StartCoroutine(ClimbStarts());
            yield return Walk(way.ToArray(), 0.45f, doorYaw, doorPitch, 0f, 1.3f, null, UpPitch);
            StopCoroutine(climb);
            upFromBasement = true;
        }

        /// Route B came back up to Ren's door in one walk (the hall's stairs walk and look are skipped).
        bool upFromBasement;
        const float GroundFloor = 0.625f, StairTopY = 3.2f;   // Interior.GF, the upper floor

        /// Her eyes on the way up from the basement: up the basement stairs, level in the hall, up
        /// the main stairs (Route A's climb looks up 14 deg).
        static float UpPitch(Vector3 feet) => feet.y < GroundFloor - 0.12f ? 12f : feet.y > GroundFloor + 0.08f ? 14f : 0f;

        /// On the first riser of the main stairs: the climb's beat, and the lights uneasy round her
        /// (as on Route A).
        IEnumerator ClimbStarts()
        {
            while (player.transform.position.y < GroundFloor - 0.05f) yield return null;      // up from the basement
            while (player.transform.position.y < GroundFloor + 0.08f) yield return null;      // to the main stairs
            BeatName = "Stairs";
            if (lights) lights.Flicker(ClimbZones, 9.5f, 0.8f, 0.7f);
        }

        /// Route B's walking in the basement, faster than it was (user, 2026-11-12: "1.1x"), all but
        /// the walk to the workbench.
        const float BasementPace = 1.1f;

        /// One of Dad's finds: a clue like Ren's (it shines alone; done once its viewer closes, kept
        /// or put back), then Chiro's thought on it.
        IEnumerator Find(string beat, string line, Pickup item, Vector3 anchor)
        {
            yield return Clue(beat, line, item, anchor);
            BeatName = beat;
            float th = Think(beat);
            if (th > 0f) yield return Hold(Mathf.Min(th + 0.4f, 4f));
        }

        /// Chiro thinks the line for `beat`; its seconds (0 if none).
        static float Think(string beat)
        {
            var t = System.Array.Find(RouteBThoughts, x => x.after == beat);
            return t.text != null ? Voice.Think(t.id, t.text) : 0f;
        }
    }
}
