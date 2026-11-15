using UnityEngine;

namespace LastLogin.Build
{
    public static partial class Furnish
    {
        /// Route B, "What Dad knew": the backstory of the main route's talk with Ren, found in
        /// Dad's workshop (BasementTour), placed after Basement() has furnished it. Prints:
        /// Tools/prints_routeb.py.
        ///  * Secret_RensNote: Ren's note to Dad, 7/13/92, pinned to the pegboard over the bench.
        ///  * Secret_DadStatement: Dad's copy of his statement to the sheriff, pinned to the back
        ///    wall over the repair desk, struck through in pencil.
        ///  * Secret_RepairLog: the repair log, open on the desk's ESD mat.
        ///  * Workshop_NullModemCable: the yellow cable Dad made (Chapter 7's object, in the box
        ///    marked JUNK), now takeable, on top of the junk; the box moved onto the desk.
        /// An earlier draft had a DOORWAY / RETURN disk in Dad's PC ("it can bring him back"): it
        /// didn't match the main route's ending (a copy to Chiro's laptop over the serial port).
        static void RouteB(Transform root)
        {
            var g = Builder.Group("Route B secrets", root);
            float BF = Interior.BF;

            // make room at the desk: Dad's chair pushed aside (it hid the log from the standing
            // eye); the loose cards gone (the JUNK box takes their end of the desk, below)
            var chair = GameObject.Find("Desk chair (workshop)");
            if (chair) { chair.transform.position = new Vector3(-1.95f, BF, -1.45f); chair.transform.rotation = Quaternion.Euler(0, 130f, 0); }
            var desk = GameObject.Find("Repair desk").transform;
            var cards = GameObject.Find("Loose cards");
            if (cards) Object.DestroyImmediate(cards);

            // the pegboard re-stocked after the user's reference (SourceArt/tools_ref.png, a knolled
            // set: claw hammer, adjustable wrenches, pliers, tape measure, screwdrivers, spade bits,
            // cold chisel, hex keys, pipe wrench, washers and bolts) -- ToolBoard, below
            var old = GameObject.Find("Pegboard");
            var pegParent = old.transform.parent;
            var pegPos = old.transform.position; float pegYaw = old.transform.eulerAngles.y;
            Object.DestroyImmediate(old);
            var peg = Put(pegParent, "Pegboard", pegPos, pegYaw, mb => ToolBoard(mb, 2.3f, 0.95f)).transform;

            RenNoteArt.Make();   // its ink blue-black, its doodle sketched (user, 2026-11-13; Editor/RenNoteArt.cs)
            // 1. Ren's note, pinned in the gap ToolBoard leaves for it (pegboard local x 0.62 is
            //    left of centre seen from the room, between the red screwdriver and the hammer)
            var note = WallPrint(g, "Secret_RensNote", "print_ren_note", peg.TransformPoint(new Vector3(0.62f, 0.06f, 0.016f)), peg.forward, new Vector2(0.14f, 0.18f), paper: true, seed: 21);
            MakePickup(note, new Vector3(0, 0, 0.012f), new Vector3(0.17f, 0.21f, 0.03f), "ren_note_to_dad", "Ren's Note",
                "Dad -- Full session tonight. If it works, you're the first to see. Don't tell Mom. -- R. 7/13 " +
                "(A doodle: his helmet, an arrow into a computer.)",
                "Pinned to the pegboard over Dad's workbench", "print_ren_note");

            // 2. the statement, pinned to the wall over the desk, right of the repair monitor
            var st = WallPrint(g, "Secret_DadStatement", "print_dad_statement", new Vector3(-2.55f, BF + 1.36f, Interior.REARC + 0.004f), Vector3.forward, new Vector2(0.216f, 0.279f), paper: true, seed: 11);
            MakePickup(st, new Vector3(0, 0, 0.012f), new Vector3(0.24f, 0.30f, 0.03f), "dad_statement", "Dad's Statement",
                "Alder County Sheriff's Department, witness statement. K. Sato, father, July 15, 1992. My son Ren was in his room " +
                "on the night of July 13. In the morning he was gone. I believe he ran away. (Struck through. In pencil: He never left the house.)",
                "Pinned to the workshop wall over Dad's repair desk", "print_dad_statement");

            // 3. the repair log, open on the desk (top of the page toward the wall)
            var log = Put(g, "Secret_RepairLog", desk.TransformPoint(new Vector3(-0.04f, 0.767f, 0.12f)), -6f, mb =>
            {
                mb.Box(new Vector3(0, 0.003f, 0), new Vector3(0.165f, 0.006f, 0.225f), MatLib.Solid("logbook_cover", new Color(0.16f, 0.24f, 0.18f), 0.3f));
                mb.Push(new Vector3(0, 0.0065f, 0), Quaternion.Euler(-90, 0, 0));
                Props.Paper(mb, M("print_repair_log"), Vector3.zero, new Vector2(0.15f, 0.21f), 0.002f, 12);
                mb.Pop();
            }, false);
            MakePickup(log, new Vector3(0, 0.02f, 0), new Vector3(0.19f, 0.04f, 0.25f), "repair_log", "Dad's Log",
                "Ren's PC. 7/14/92 Typed his name. No answer. 7/14/93 No answer. 7/14/94 No answer. 7/14/95 The cursor moved. " +
                "7/14/96 No answer. 7/14/97 No answer. 7/14/98 The drive is dying. No answer. (In pencil:) His clock still says July 13.",
                "Open on Dad's repair desk", "print_repair_log");

            // 4. the cable: Dad left the JUNK box on his desk, at its right end, in his lamp's
            //    light. (In the dark front corner by the shelves the yellow read brown; on the floor
            //    beside the desk too: the lamp didn't reach it.) The cable up on top of the junk
            //    (it lay 12 cm under the box's rim), takeable
            var junk = GameObject.Find("Box JUNK");
            // back right corner, squared to the wall (at 70 degrees it poked into the wall), clear of
            // the line from the desk spot to the log
            junk.transform.position = desk.TransformPoint(new Vector3(0.45f, 0.767f, -0.09f));
            junk.transform.rotation = Quaternion.Euler(0, desk.eulerAngles.y, 0);
            // the cable after the user's references (SourceArt/serial_cable_ref_coil|plugs.webp,
            // 2026-11-12): a grey 9-pin serial cable, female at both ends, coiled loose with a tie,
            // lying on the lid -- the same grey as the cable she runs from her laptop to
            // Ren's PC, which on Route B is this one (GuidedTour.UseDadsCable). (A black VGA-HDMI cable
            // for a day: it couldn't have copied files, and HDMI is 2003. Before: a beige DB-9, and a
            // yellow coil with a DB-25 -- Chapter 7's model; the name stays, the walk finds it by it.)
            Object.DestroyImmediate(GameObject.Find("Workshop_NullModemCable"));
            float lid = junk.GetComponent<Renderer>().bounds.max.y;
            var cable = Put(g, "Workshop_NullModemCable", new Vector3(junk.transform.position.x, lid + 0.0005f, junk.transform.position.z), desk.eulerAngles.y, mb => SerialCable(mb), false);
            MakePickup(cable, new Vector3(0, 0.03f, 0.01f), new Vector3(0.3f, 0.08f, 0.32f), "null_modem_cable", "Dad's Cable",
                "A grey serial cable, coiled loose, a 9-pin plug at each end.",
                "On the box marked JUNK on Dad's desk", null);
            var cablePick = cable.GetComponent<LastLogin.Pickup>();
            cablePick.image = Chapter1.DadCableArt();   // the tray's icon, drawn like the headset's
            cablePick.inspect3D = true;                 // in the viewer: the cable itself, turning (InspectStage), as the headset
            cablePick.canPutBack = false;               // KEEP only (user): Route B ends with it plugged into Ren's PC

            HallNote(g);
        }

        /// The way into Route B (user, 2026-11-11: the route is chosen in the hall): Dad's note to
        /// Chiro on the hall table, held down by the key dish beside the family photo, its words
        /// toward her at the table. Reading it (GuidedTour.Choose) sends the walk down to the
        /// basement; a visitor who only turns the photo over goes up to Ren's room. DRAFT words.
        public static readonly (string text, float indent)[] DadNoteLines =
        {
            ("Chi,", 0f),
            ("if you ever come back --", 0.04f),
            ("go down to the basement.", 0.04f),
            ("I kept everything there.", 0.04f),
            ("I'm sorry I never told you.", 0.04f),
            ("Dad", 0.56f),
        };

        static void HallNote(Transform g)
        {
            float GF = Interior.GF;
            var tex = NoteArt.Note("print_dad_note", DadNoteLines, 900, 600, 58, 7);
            var mat = MatLib.Solid("print_dad_note", Color.white, 0.2f);
            mat.SetTexture("_BaseMap", tex);
            UnityEditor.EditorUtility.SetDirty(mat);
            // flat on the table's front end, a corner under the key dish (the dish at 1.30, 1.84;
            // the photo from z 1.94): its words the right way up from her spot at the table, a
            // little skewed. (At yaw 78 the words stood upside down to her and the dish hid half.)
            var note = Put(g, "Secret_DadNote", new Vector3(1.212f, GF + 0.8f, 1.81f), 258f, mb =>
            {
                mb.Push(new Vector3(0, 0.0012f, 0), Quaternion.Euler(-90, 0, 0));
                Props.Paper(mb, mat, Vector3.zero, new Vector2(0.13f, 0.087f), 0.0008f, 31);
                mb.Pop();
            }, false);
            string words = string.Join(" ", System.Array.ConvertAll(DadNoteLines, l => l.text));
            MakePickup(note, new Vector3(0, 0.02f, 0), new Vector3(0.16f, 0.04f, 0.11f), "dad_hall_note", "Dad's Note",
                words, "On the hall table, under the key dish", null);
            note.GetComponent<LastLogin.Pickup>().image = tex;   // (drawn here, not a print in Textures)
        }

        /// Route B's lights, after Lighting.Build (which clears the fixture list): Dad's work lamp
        /// over the repair desk (and the JUNK box on it).
        public static void RouteBLights(Transform root)
        {
            var g = Builder.Group("Route B lights", root);
            float BF = Interior.BF;
            var lamp = Lighting.PointLight(g, "Dad's work lamp", new Vector3(-2.75f, BF + 1.85f, -1.15f), new Color(1f, 0.76f, 0.6f), 0.55f, 2.6f, LightShadows.Soft);   // 0.9 at 1.65 m painted Dad's beige PC neon
            Lighting.Fixtures.Add(new HouseLights.Fixture { light = lamp, intensity = lamp.intensity });
            // the two routes: warm light from below, inside the basement stairwell behind the ajar
            // door -- it leaks into the back hall, the hint down the hall at the choice
            var below = Lighting.PointLight(g, "Light from the basement", new Vector3(-0.45f, Interior.GF - 0.5f, -0.2f), new Color(1f, 0.66f, 0.38f), 0.8f, 2.6f, LightShadows.Soft);
            Lighting.Fixtures.Add(new HouseLights.Fixture { light = below, intensity = below.intensity });
        }

        /// Dad's cable after the user's references (SourceArt/serial_cable_ref_coil.png -- the shape;
        /// serial_cable_ref_plugs.png -- the metal plate and screws round each plug's face): a 9-pin
        /// serial cable, female at both ends (laptop and PC both have male ports: a null-modem
        /// cable), in the grey of the cable that runs to Ren's PC on his desk (ChiroLaptop's), so
        /// the two are the same cable. Two loose loops with a tie, both plugs out of the coil's front
        /// toward the viewer (+z). (No tag: "For Chi." came off, user 2026-11-13.) Local: y up, lying flat. The tray's
        /// icon is the same cable from above (Chapter1.DadCableArt).
        static void SerialCable(MB mb)
        {
            var cable = MatLib.Solid("cable_grey", new Color(0.55f, 0.55f, 0.53f), 0.35f);
            var hood = MatLib.Solid("hood_grey", new Color(0.6f, 0.595f, 0.575f), 0.3f);
            var relief = MatLib.Solid("relief_grey", new Color(0.46f, 0.46f, 0.44f), 0.3f);
            const float r = 0.0035f;
            for (int k = 0; k < 2; k++)   // two loose loops, one over the other
            {
                var pts = new System.Collections.Generic.List<Vector3>();
                float rx = 0.104f + k * 0.008f, rz = 0.082f + k * 0.007f, ph = 0.4f + k * 1.1f;
                for (int i = 0; i <= 56; i++)
                {
                    float a = i / 56f * Mathf.PI * 2f + ph;
                    pts.Add(new Vector3(Mathf.Cos(a) * rx + k * 0.006f, r + k * 0.0055f + 0.0015f * Mathf.Sin(a * 2 + k), Mathf.Sin(a) * rz - 0.03f - k * 0.005f));
                }
                mb.Tube(pts, r, cable, 8, false);
            }
            // the tie round both loops, at the left
            var tieRing = new System.Collections.Generic.List<Vector3>();
            for (int i = 0; i <= 16; i++)
            {
                float t = i / 16f * Mathf.PI * 2f;
                tieRing.Add(new Vector3(-0.108f, 0.0062f + Mathf.Cos(t) * 0.0068f, -0.033f + Mathf.Sin(t) * 0.0068f));
            }
            mb.Tube(tieRing, 0.0011f, MatLib.Solid("tie_black", new Color(0.12f, 0.12f, 0.13f), 0.3f), 6, false);
            // the leads out of the coil's front to the two plugs
            mb.Tube(new[] { new Vector3(-0.072f, r, 0.03f), new Vector3(-0.062f, r, 0.06f), new Vector3(-0.055f, r, 0.085f) }, r, cable, 8);
            mb.Tube(new[] { new Vector3(0.08f, r + 0.0055f, 0.025f), new Vector3(0.066f, r, 0.055f), new Vector3(0.058f, r, 0.08f) }, r, cable, 8);
            Db9Female(mb, new Vector3(-0.055f, 0f, 0.085f), -6f, hood, relief);
            Db9Female(mb, new Vector3(0.058f, 0f, 0.08f), 8f, hood, relief);
        }

        /// A moulded female 9-pin serial plug lying flat, its cable entering at `at`, pointing +z:
        /// ribbed strain relief, the grey hood with a ladder of grip ridges on top, a steel plate
        /// round the face, the steel D shell with its dark insert and nine holes, two thumbscrews
        /// standing out of the plate.
        static void Db9Female(MB mb, Vector3 at, float yaw, Material hood, Material relief)
        {
            var steel = M("mat_steel");
            var dark = MatLib.Solid("hood_grip_grey", new Color(0.36f, 0.36f, 0.34f), 0.2f);
            mb.Push(at, yaw);
            for (int i = 0; i < 4; i++) mb.Bevel(new Vector3(0, 0.0085f, 0.004f + i * 0.0055f), new Vector3(0.011f + i * 0.0012f, 0.0105f + i * 0.0008f, 0.0036f), 0.0013f, relief);
            mb.Bevel(new Vector3(0, 0.0095f, 0.042f), new Vector3(0.033f, 0.017f, 0.034f), 0.004f, hood);
            for (int i = 0; i < 6; i++) mb.Box(new Vector3(0, 0.0181f, 0.033f + i * 0.0035f), new Vector3(0.013f, 0.0006f, 0.0011f), dark);   // the grip
            mb.Box(new Vector3(0, 0.0095f, 0.0605f), new Vector3(0.04f, 0.016f, 0.0016f), steel);    // the plate
            mb.Bevel(new Vector3(0, 0.0095f, 0.0663f), new Vector3(0.0255f, 0.0095f, 0.01f), 0.0018f, steel);   // the D shell
            mb.Box(new Vector3(0, 0.0095f, 0.0715f), new Vector3(0.021f, 0.0062f, 0.0006f), MatLib.Solid("insert_dark", new Color(0.16f, 0.16f, 0.17f), 0.2f));
            for (int row = 0; row < 2; row++)
                for (int i = 0; i < (row == 0 ? 5 : 4); i++)
                    mb.Box(new Vector3((i - (row == 0 ? 2f : 1.5f)) * 0.0036f, 0.0095f + (row == 0 ? 0.0014f : -0.0014f), 0.0719f), new Vector3(0.0011f, 0.0011f, 0.0003f), M("mat_black"));
            foreach (float sx in new[] { -1f, 1f })
            {
                mb.Push(new Vector3(sx * 0.0165f, 0.0095f, 0.055f), Quaternion.Euler(90, 0, 0));
                mb.Cyl(Vector3.zero, 0.0017f, 0.017f, steel, 8);                    // the screw, out past the plate
                mb.Cyl(new Vector3(0, -0.0035f, 0), 0.003f, 0.0035f, steel, 10);  // its knurled head, behind the plate
                mb.Pop();
            }
            mb.Pop();
        }

        /// Dad's pegboard, after the user's reference photo: each tool hangs on its own hook,
        /// laid out so a gap stays for Ren's note (u -0.78..-0.45, v -0.08..0.18). u = to the viewer's
        /// right (local -x: the board faces the room, turned 180), v = up, z = out from the board.
        static void ToolBoard(MB mb, float w, float h)
        {
            mb.Box(new Vector3(0, 0, 0.003f), new Vector3(w, h, 0.006f), M("mat_pegboard"));
            mb.Box(new Vector3(0, h / 2 - 0.02f, -0.01f), new Vector3(w, 0.04f, 0.02f), M("mat_lumber"));
            mb.Box(new Vector3(0, -h / 2 + 0.02f, -0.01f), new Vector3(w, 0.04f, 0.02f), M("mat_lumber"));
            var steel = M("mat_steel");
            var chrome = MatLib.Solid("chrome", new Color(0.85f, 0.85f, 0.88f), 0.92f, 1f);
            var red = MatLib.Solid("handle_red", new Color(0.7f, 0.1f, 0.08f), 0.5f);
            var black = M("mat_black");
            var wood = MatLib.Solid("hammer_hickory", new Color(0.82f, 0.62f, 0.38f), 0.45f);
            var blue = MatLib.Solid("chisel_blue", new Color(0.12f, 0.30f, 0.72f), 0.5f);
            var yellow = MatLib.Solid("hexkey_yellow", new Color(0.93f, 0.78f, 0.12f), 0.5f);
            var amber = MatLib.Solid("handle_amber", new Color(0.80f, 0.70f, 0.42f), 0.75f);
            const float Z = 0.026f;
            Vector3 P(float u, float v, float z = Z) => new Vector3(-u, v, z);
            void Hook(float u, float v) => mb.Tube(new[] { P(u, v, 0.006f), P(u, v, 0.034f), P(u, v + 0.012f, 0.038f) }, 0.0028f, steel, 6);
            void Screwdriver(float u, float top, Material handle, float hl, float sl, float hr)
            {
                Hook(u, top + 0.01f);
                mb.Cyl(P(u, top - hl), hr, hl, handle, 12, true, hr * 0.85f);
                mb.Cyl(P(u, top - hl - 0.012f), hr * 0.55f, 0.012f, chrome, 10);
                mb.Cyl(P(u, top - hl - 0.012f - sl), 0.0035f, sl, steel, 8);
                mb.Box(P(u, top - hl - 0.012f - sl - 0.004f), new Vector3(0.008f, 0.008f, 0.002f), steel);
            }

            // big adjustable wrench, black grip, red band, chrome head down
            float u0 = -1.0f;
            Hook(u0, 0.17f);
            mb.Bevel(P(u0, 0.06f), new Vector3(0.03f, 0.22f, 0.012f), 0.005f, black);
            mb.Box(P(u0, -0.045f), new Vector3(0.032f, 0.02f, 0.013f), red);
            mb.Bevel(P(u0, -0.07f), new Vector3(0.028f, 0.035f, 0.012f), 0.004f, chrome);
            mb.Bevel(P(u0, -0.115f), new Vector3(0.07f, 0.055f, 0.014f), 0.006f, chrome);
            mb.Box(P(u0 + 0.008f, -0.135f, Z + 0.0075f), new Vector3(0.016f, 0.03f, 0.002f), black);   // the jaw's opening
            // red-handled screwdriver
            Screwdriver(-0.86f, 0.15f, red, 0.10f, 0.15f, 0.014f);
            // (gap for Ren's note)
            // claw hammer, hickory handle, hung by its head on two hooks
            float uh = -0.31f;
            Hook(uh - 0.03f, 0.085f); Hook(uh + 0.03f, 0.085f);
            mb.Bevel(P(uh, -0.06f), new Vector3(0.03f, 0.30f, 0.024f), 0.008f, wood);
            mb.Bevel(P(uh + 0.02f, 0.11f), new Vector3(0.13f, 0.032f, 0.03f), 0.006f, steel);
            mb.Tube(new[] { P(uh - 0.045f, 0.115f), P(uh - 0.075f, 0.10f), P(uh - 0.095f, 0.07f) }, 0.009f, steel, 8);
            // tape measure, its yellow tape run out and hanging
            float ut = -0.15f;
            Hook(ut, 0.19f);
            mb.Bevel(P(ut, 0.14f, 0.032f), new Vector3(0.075f, 0.075f, 0.04f), 0.012f, chrome);
            mb.Box(P(ut + 0.005f, 0.15f, 0.0525f), new Vector3(0.03f, 0.03f, 0.002f), black);
            mb.Box(P(ut + 0.033f, 0.02f, 0.03f), new Vector3(0.012f, 0.17f, 0.002f), yellow);
            mb.Box(P(ut + 0.033f, -0.066f, 0.033f), new Vector3(0.014f, 0.006f, 0.008f), steel);
            // small adjustable wrench, all chrome, head down
            Hook(ut - 0.03f, -0.055f);
            mb.Bevel(P(ut - 0.03f, -0.12f), new Vector3(0.018f, 0.12f, 0.008f), 0.003f, chrome);
            mb.Bevel(P(ut - 0.03f, -0.195f), new Vector3(0.045f, 0.035f, 0.01f), 0.004f, chrome);
            // two spade bits
            foreach (var (u, pw) in new[] { (0.0f, 0.026f), (0.06f, 0.02f) })
            {
                Hook(u, 0.13f);
                mb.Cyl(P(u, 0.0f), 0.0045f, 0.12f, steel, 6);
                mb.Box(P(u, -0.022f), new Vector3(pw, 0.044f, 0.002f), steel);
                mb.Box(P(u, -0.05f), new Vector3(0.006f, 0.014f, 0.002f), steel);
            }
            // slip-joint pliers, red grips
            float up = 0.17f;
            Hook(up, 0.14f);
            mb.Bevel(P(up, 0.10f), new Vector3(0.026f, 0.07f, 0.01f), 0.004f, steel);
            mb.Tube(new[] { P(up - 0.006f, 0.065f), P(up - 0.021f, -0.12f) }, 0.007f, red, 8);
            mb.Tube(new[] { P(up + 0.006f, 0.065f), P(up + 0.021f, -0.12f) }, 0.007f, red, 8);
            mb.Push(P(up, 0.068f, Z + 0.005f), Quaternion.Euler(90, 0, 0)); mb.Cyl(Vector3.zero, 0.007f, 0.004f, chrome, 10); mb.Pop();
            // two small screwdrivers: amber and black
            Screwdriver(0.31f, 0.10f, amber, 0.075f, 0.13f, 0.011f);
            Screwdriver(0.39f, 0.10f, black, 0.075f, 0.14f, 0.011f);
            // cold chisel, blue grip
            float uc = 0.53f;
            Hook(uc, 0.14f);
            mb.Cyl(P(uc, 0.0f), 0.016f, 0.10f, blue, 12);
            mb.Box(P(uc, -0.07f), new Vector3(0.018f, 0.14f, 0.012f), steel);
            mb.Box(P(uc, -0.15f), new Vector3(0.034f, 0.03f, 0.005f), steel);
            // hex keys in their yellow holder
            float ux = 0.70f;
            Hook(ux, 0.06f);
            mb.Bevel(P(ux, 0.02f, 0.03f), new Vector3(0.075f, 0.035f, 0.022f), 0.005f, yellow);
            for (int i = 0; i < 7; i++)
            {
                float x = ux - 0.03f + i * 0.01f, len = 0.06f + i * 0.012f, kr = 0.0022f + i * 0.0003f;
                mb.Tube(new[] { P(x, 0.045f, 0.03f), P(x, 0.0f - len, 0.03f), P(x + 0.018f, -len, 0.03f) }, kr, black, 6);
            }
            // pipe wrench, red, head down
            float uw = 0.92f;
            Hook(uw, 0.17f);
            mb.Bevel(P(uw, 0.06f), new Vector3(0.032f, 0.22f, 0.018f), 0.006f, red);
            mb.Bevel(P(uw + 0.005f, -0.09f), new Vector3(0.045f, 0.08f, 0.02f), 0.005f, red);
            mb.Cyl(P(uw + 0.01f, -0.1f), 0.013f, 0.025f, steel, 12);
            mb.Box(P(uw - 0.01f, -0.145f), new Vector3(0.05f, 0.022f, 0.016f), steel);
            // a little shelf: washers, nuts and a bolt
            mb.Box(P(0.72f, -0.30f, 0.04f), new Vector3(0.42f, 0.012f, 0.07f), wood);
            for (int i = 0; i < 3; i++) mb.Cyl(P(0.58f + i * 0.035f, -0.294f, 0.045f), 0.013f - i * 0.002f, 0.002f, chrome, 14);
            for (int i = 0; i < 3; i++) mb.Cyl(P(0.72f + i * 0.025f, -0.294f, 0.045f), 0.009f, 0.007f, steel, 6);
            mb.Push(P(0.88f, -0.288f, 0.045f), Quaternion.Euler(0, 0, 90));
            mb.Cyl(new Vector3(0, -0.04f, 0), 0.006f, 0.08f, steel, 8);
            mb.Cyl(new Vector3(0, 0.04f, 0), 0.011f, 0.008f, steel, 6);
            mb.Pop();
        }

        /// A takeable item: a generous hit box (standing proud of its host) and gaze assist.
        static void MakePickup(GameObject go, Vector3 centre, Vector3 size, string id, string name, string transcript, string foundAt, string image)
        {
            go.isStatic = false;
            var bc = go.AddComponent<BoxCollider>();
            bc.center = centre; bc.size = size;
            var p = go.AddComponent<LastLogin.Pickup>();
            p.id = id; p.displayName = name; p.transcript = transcript; p.foundAt = foundAt;
            p.image = image != null ? Style.UiImage(image) : null;   // null: the caller sets it
            p.gazeAssist = true;
        }
    }
}
