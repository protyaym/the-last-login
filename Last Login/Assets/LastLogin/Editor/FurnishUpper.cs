using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace LastLogin.Build
{
    public static partial class Furnish
    {
        static Material M(string n) => MatLib.Get(n);

        /// A corkboard print from a picture in SourceArt (the family snapshots, Ren's band
        /// posters): graded and painted like the hall's family photo -> Generated/<key>.png;
        /// legible (Style.Legible) so the brush filter keeps faces and lettering.
        static Material PaintedPrint(string key, string src, int seed, int w = 384, int h = 0)
        {
            var m = MatLib.Solid(key, Color.white, 0.25f);
            if (!System.IO.File.Exists(src)) { Debug.LogWarning($"[Furnish] no {src}"); return m; }
            var tex = Chapter1.SaveImg(key, FamilyPhotoArt.Snapshot(Chapter1.LoadImg(src), seed, w, h));
            m.SetTexture("_BaseMap", tex);
            UnityEditor.EditorUtility.SetDirty(m);
            return m;
        }

        /// Build a prop in local space and place it. yaw: 0 faces +z, 90 faces +x, -90 faces -x.
        public static GameObject Put(Transform parent, string name, Vector3 pos, float yaw, Action<MB> build, bool collide = true, bool shadows = true)
        {
            var mb = new MB();
            build(mb);
            var go = Builder.Obj(mb, name, parent, false, shadows);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0, yaw, 0);
            if (collide && go.GetComponent<MeshFilter>() != null) go.AddComponent<BoxCollider>();
            return go;
        }

        /// A print on a wall: centre c on the wall face, facing along n (horizontal).
        static GameObject WallPrint(Transform parent, string name, string print, Vector3 c, Vector3 n, Vector2 size, float frame = 0f, Material frameMat = null, bool paper = false, int seed = 0)
        {
            float yaw = Mathf.Atan2(n.x, n.z) * Mathf.Rad2Deg;
            return Put(parent, name, c, yaw, mb =>
            {
                if (paper) { Props.Paper(mb, M(print), Vector3.zero, size, 0.005f, seed); Props.Pin(mb, new Vector3(0, size.y / 2 - 0.012f, 0.004f), new Color(0.75f, 0.1f, 0.1f)); }
                else Props.Framed(mb, print, size, frame, frameMat ?? M("mat_walnut"));
            }, false);
        }

        // ================================================================== UPPER

        static void Upper(Transform root)
        {
            var g = Builder.Group("Upper floor", root);
            RensRoom(Builder.Group("Ren's room", g));
            ChirosRoom(Builder.Group("Chiro's room", g));
            ParentsRoom(Builder.Group("Parents' bedroom", g));
            Bathroom(Builder.Group("Bathroom", g));
            var land = Builder.Group("Landing", g);
            float UF = Interior.UF;
            // one continuous L-shaped runner (two separate runners overlapped and z-fought): across
            // the landing in front of Ren's, the bath and the parents' doors, then along the
            // walkway to Chiro's door, mitred at the corner so the borders turn cleanly. The stair
            // runner ends at its inner edge (z = RunnerEdge, see Stairs.Main).
            Put(land, "Runner (landing)", new Vector3(0, UF + 0.004f, 0), 0, mb =>
            {
                var m = M("print_runner");
                float zi = RunnerEdge, zo = RunnerEdge - RunnerW, x0 = Interior.HALLX0 + 0.15f, xi = 0.10f, xo = xi + RunnerW, z1 = 1.20f;
                // u: 0 on the inner edge, 1 on the outer edge (equal along the mitre); v: metres / 2.1
                // (the print tiles every 2.1 m, a diamond every 0.2625). v = 0 where the two
                // centre lines meet at the corner falls between diamonds, so the arms mirror
                // each other across the mitre instead of two diamonds crowding the cut.
                float xm = (xi + xo) / 2, zm = (zi + zo) / 2;
                void Piece(Vector3 i0, Vector3 i1, Vector3 o0, Vector3 o1, float v0i, float v1i, float v0o, float v1o) =>
                    mb.Grid(m, new[,] { { i0, i1 }, { o0, o1 } },
                               new[,] { { new Vector2(0, v0i), new Vector2(0, v1i) }, { new Vector2(1, v0o), new Vector2(1, v1o) } });
                // across the landing, along +x (normal up: rows go -z, columns +x)
                Piece(new Vector3(x0, 0, zi), new Vector3(xi, 0, zi), new Vector3(x0, 0, zo), new Vector3(xo, 0, zo),
                      (x0 - xm) / 2.1f, (xi - xm) / 2.1f, (x0 - xm) / 2.1f, (xo - xm) / 2.1f);
                // along the walkway, +z (rows go +x)
                Piece(new Vector3(xi, 0, zi), new Vector3(xi, 0, z1), new Vector3(xo, 0, zo), new Vector3(xo, 0, z1),
                      (zi - zm) / 2.1f, (z1 - zm) / 2.1f, (zo - zm) / 2.1f, (z1 - zm) / 2.1f);
            }, false, false);
        }

        /// Landing runner: its inner edge (toward the stairs) and width.
        public const float RunnerEdge = -0.70f, RunnerW = 0.55f;

        static void RensRoom(Transform g)
        {
            float UF = Interior.UF;
            var pine = M("mat_pine");
            var beige = M("mat_beige");

            // ---- the desk against the gable wall, facing into the room (+x)
            var desk = Put(g, "Ren's desk", new Vector3(-3.89f, UF, 0.0f), 90, mb =>
            {
                float w = 1.4f, d = 0.7f, h = 0.74f;
                mb.Bevel(new Vector3(0, h - 0.015f, 0), new Vector3(w, 0.03f, d), 0.006f, pine);
                // an edging strip, and the rail under the top (instructions P15b)
                var edge = MatLib.Tint("mat_pine", new Color(0.72f, 0.62f, 0.5f), "edge");
                mb.Box(new Vector3(0, h - 0.015f, d / 2 + 0.0015f), new Vector3(w, 0.026f, 0.003f), edge);
                mb.Box(new Vector3(0, h - 0.05f, d / 2 - 0.03f), new Vector3(w - 0.1f, 0.04f, 0.018f), edge);
                // drawer pedestal on the left, legs and a modesty panel
                mb.Push(new Vector3(-w / 2 + 0.22f, 0, 0));
                Props.Drawers(mb, new Vector3(0.42f, h - 0.03f, d - 0.04f), 3, 1, pine, M("mat_brass"), 0.04f, false);
                mb.Pop();
                mb.Box(new Vector3(w / 2 - 0.03f, (h - 0.03f) / 2, 0), new Vector3(0.04f, h - 0.03f, d - 0.04f), pine);
                mb.Box(new Vector3(0.2f, h * 0.55f, -d / 2 + 0.02f), new Vector3(w - 0.5f, h * 0.55f, 0.018f), pine);
            });
            var desktop = desk.transform;
            float top = UF + 0.74f;
            Vector3 D(float lx, float ly, float lz) => desktop.TransformPoint(new Vector3(lx, ly, lz));
            float yawDesk = 90f;

            // PC, monitor with the boot screen glowing, keyboard, mouse
            // phosphor green-cyan: the one saturated cool light inside the house (The Default's
            // green screen accent), so the eye finds it from the stairs
            // until his PC is switched on the tube is lit with no signal (Terminal draws the boot)
            var screen = MatLib.Emissive("ren_screen", new Color(0.1f, 0.1f, 0.1f), new Color(0.62f, 0.95f, 0.78f), M("print_screen_standby").mainTexture);
            var pcCase = Put(g, "Ren's computer (case)", D(-0.02f, 0.74f, -0.08f), yawDesk, mb => PropsTech.DesktopCase(mb, null, false));
            UnityEditor.GameObjectUtility.SetStaticEditorFlags(pcCase, 0);   // its LEDs light when it is switched on
            var computer = pcCase.AddComponent<Computer>();
            computer.label = "Ren's computer"; computer.verb = "Turn on";
            computer.ledOn = MatLib.Emissive("led_green", new Color(0.1f, 0.6f, 0.2f), new Color(0.2f, 2.4f, 0.5f));
            var monitor = Put(g, "Ren's computer (monitor)", D(-0.02f, 0.74f + 0.15f, -0.1f), yawDesk + 4, mb => PropsTech.Monitor(mb, screen));
            // the auto-fitted box reached 12 cm in front of the screen (the round stand) and hid
            // the sticky note from the aim ray: the CRT only, bezel face (z 0.045) to the tube's back
            UnityEditor.GameObjectUtility.SetStaticEditorFlags(monitor, 0);   // its screen is drawn live (Terminal)
            var terminal = monitor.AddComponent<Terminal>();
            terminal.screen = monitor.GetComponent<Renderer>();
            computer.terminal = terminal;
            var mbox = monitor.GetComponent<BoxCollider>();
            mbox.center = new Vector3(0f, 0.1925f, -0.1275f); mbox.size = new Vector3(0.36f, 0.385f, 0.345f);
            Put(g, "Ren's keyboard", D(-0.02f, 0.74f, 0.22f), yawDesk - 2, mb => PropsTech.Keyboard(mb), false);
            Put(g, "Ren's mouse", D(0.34f, 0.74f, 0.2f), yawDesk + 180f, mb => PropsTech.Mouse(mb), false);   // nose and cord toward the PC
            // "The day that matters most." stuck on the bottom right of the bezel, over the
            // screen's empty corner. It used to float 21 cm in front of the monitor and 7 cm over
            // the case: placed in the monitor's own frame now (bezel face z 0.045, glass 0.0475).
            var monPos = D(-0.02f, 0.74f + 0.15f, -0.1f);
            var monRot = Quaternion.Euler(0, yawDesk + 4, 0);
            // (user, 2026-11-14: bigger -- 10 cm, a big square sticky, was 7.6 -- and saying it's a page
            // of a book: StickyArt draws it.) Its middle a little further out on the corner, so it
            // takes no more of the glass than before; its outer edge over the bezel's rounded edge
            StickyArt.Make();
            var note = Put(g, "Hint_StickyNote", monPos + monRot * new Vector3(-0.130f, 0.104f, 0.0508f), yawDesk + 4, mb =>
            {
                mb.Push(Vector3.zero, Quaternion.Euler(0, 0, -7));
                Props.Paper(mb, M("print_sticky"), Vector3.zero, new Vector2(0.1f, 0.1f), 0.003f, 3);
                mb.Pop();
            }, false, false);
            note.isStatic = false;
            // a generous, non-trigger hit box standing proud of the bezel, so the aim ray (and later
            // the gaze ray) finds the note before the monitor's own collider
            var nc = note.AddComponent<BoxCollider>();
            nc.center = new Vector3(0, 0, 0.012f); nc.size = new Vector3(0.135f, 0.135f, 0.03f);
            var pick = note.AddComponent<Pickup>();
            pick.id = "ren_note"; pick.displayName = "Ren's Note";
            pick.transcript = StickyArt.Transcript;   // the first clue: the book on his shelf
            pick.foundAt = "Stuck to the corner of Ren's monitor";
            pick.image = Style.UiImage("print_sticky");
            pick.gazeAssist = true;   // the eye pointer slows round it and leans toward it
            // the leads behind the PC, over the desk's back edge to the socket (instructions P15b)
            Put(g, "Ren's computer leads", D(0f, 0.74f, 0f), yawDesk, mb =>
            {
                var lead = MatLib.Solid("pc_lead", new Color(0.09f, 0.09f, 0.1f), 0.25f);
                var grey = MatLib.Solid("pc_lead_grey", new Color(0.46f, 0.44f, 0.4f), 0.3f);
                mb.Tube(new[] { new Vector3(-0.18f, 0.05f, -0.28f), new Vector3(-0.26f, 0.006f, -0.31f), new Vector3(-0.36f, 0.006f, -0.33f), new Vector3(-0.37f, -0.02f, -0.36f), new Vector3(-0.37f, -0.5f, -0.345f) }, 0.004f, lead, 6);
                mb.Tube(new[] { new Vector3(0.14f, 0.05f, -0.28f), new Vector3(0.2f, 0.006f, -0.31f), new Vector3(0.28f, 0.006f, -0.33f), new Vector3(0.29f, -0.02f, -0.36f), new Vector3(0.29f, -0.5f, -0.345f) }, 0.004f, grey, 6);
                mb.Tube(new[] { new Vector3(0f, 0.34f, -0.23f), new Vector3(0.06f, 0.2f, -0.27f), new Vector3(0.1f, 0.05f, -0.3f), new Vector3(0.05f, 0.03f, -0.29f) }, 0.0045f, lead, 6);   // the monitor's, off its neck
            }, false, false);
            // floppies: DOORWAY v1, v2, DO NOT RUN
            Put(g, "Floppy DOORWAY v1", D(0.42f, 0.74f, -0.02f), yawDesk + 12, mb => PropsTech.Floppy(mb, "print_floppy_v1", new Color(0.12f, 0.12f, 0.14f)), false);
            Put(g, "Floppy DOORWAY v2", D(0.47f, 0.7435f, 0.03f), yawDesk - 20, mb => PropsTech.Floppy(mb, "print_floppy_v2", new Color(0.12f, 0.16f, 0.3f)), false);
            Put(g, "Floppy DO NOT RUN", D(-0.4f, 0.74f, 0.2f), yawDesk + 35, mb => PropsTech.Floppy(mb, "print_floppy_dnr", new Color(0.5f, 0.1f, 0.08f)), false);
            // mug of pens, solder, papers, lamp
            Put(g, "Pen mug", D(-0.55f, 0.74f, -0.2f), 0, mb =>
            {
                Props.Mug(mb, MatLib.Solid("mug_blue", new Color(0.18f, 0.28f, 0.55f), 0.7f));
                var rng = new System.Random(4);
                for (int i = 0; i < 6; i++)
                {
                    float a = i * 1.1f;
                    var b = new Vector3(Mathf.Cos(a) * 0.012f, 0.02f, Mathf.Sin(a) * 0.012f);
                    mb.Tube(new[] { b, b + new Vector3(Mathf.Cos(a) * 0.03f, 0.14f, Mathf.Sin(a) * 0.03f) }, 0.004f, i % 2 == 0 ? M("mat_black") : MatLib.Solid("pencil", new Color(0.85f, 0.65f, 0.1f), 0.4f), 6);
                }
            }, false);
            Put(g, "Papers", D(-0.45f, 0.74f, 0.05f), yawDesk + 8, mb =>
            {
                for (int i = 0; i < 5; i++) mb.Box(new Vector3(i * 0.004f, 0.001f + i * 0.0012f, i * 0.003f), new Vector3(0.21f, 0.001f, 0.297f), M("int_paint_white"));
                mb.Push(new Vector3(0.01f, 0.0075f, 0.0f), Quaternion.Euler(-90, 0, 0));
                Props.FitQuad(mb, M("print_schematic"), Vector3.zero, new Vector2(0.21f, 0.297f));
                mb.Pop();
            }, false);
            Put(g, "Soldering iron", D(0.5f, 0.74f, -0.22f), yawDesk + 30, mb =>
            {
                mb.Bevel(new Vector3(0, 0.02f, 0), new Vector3(0.12f, 0.04f, 0.1f), 0.005f, M("mat_black"));
                mb.Tube(new[] { new Vector3(0, 0.04f, 0), new Vector3(0.02f, 0.1f, 0.03f), new Vector3(0.05f, 0.15f, 0.07f) }, 0.012f, M("mat_steel"), 8);
                mb.Tube(new[] { new Vector3(0.05f, 0.15f, 0.07f), new Vector3(0.1f, 0.2f, 0.12f) }, 0.009f, M("mat_black"), 8);
                mb.Tube(new[] { new Vector3(0.1f, 0.2f, 0.12f), new Vector3(0.15f, 0.12f, 0.2f), new Vector3(0.1f, 0.01f, 0.25f), new Vector3(-0.05f, 0.005f, 0.22f) }, 0.003f, M("mat_black"), 6);
                mb.Cyl(new Vector3(-0.1f, 0, 0.05f), 0.03f, 0.025f, MatLib.Solid("solder", new Color(0.65f, 0.65f, 0.68f), 0.7f, 0.9f), 16);
            }, false);
            Put(g, "Desk lamp", D(-0.6f, 0.74f, -0.25f), yawDesk + 20, mb =>
            {
                var m = MatLib.Tint("mat_iron", new Color(0.2f, 0.25f, 0.45f), "lampblue", 0.5f);
                mb.Cyl(Vector3.zero, 0.07f, 0.025f, m, 20);
                mb.Tube(new[] { new Vector3(0, 0.025f, 0), new Vector3(0.02f, 0.3f, 0.06f) }, 0.007f, m, 6);
                mb.Tube(new[] { new Vector3(0.02f, 0.3f, 0.06f), new Vector3(0.05f, 0.42f, 0.28f) }, 0.007f, m, 6);
                mb.Push(new Vector3(0.05f, 0.42f, 0.28f), Quaternion.Euler(140, 0, 0));
                mb.Lathe(Vector3.zero, new[] { new Vector2(0.02f, 0), new Vector2(0.03f, 0.03f), new Vector2(0.075f, 0.12f) }, m, 18, false);
                mb.Lathe(Vector3.zero, new[] { new Vector2(0.075f, 0.12f), new Vector2(0.03f, 0.03f), new Vector2(0.02f, 0) }, M("int_paint_white"), 18, false);
                mb.Pop();
            }, false);
            // Clue 1: the headset, on the right end of the desk (takeable: its fitted box is the hit box)
            var headset = Put(g, "Clue_Headset", D(0.52f, 0.74f, 0.16f), yawDesk - 186, mb => PropsTech.Headset(mb));   // its boards (the back) toward the user's spot by the desk
            UnityEditor.GameObjectUtility.SetStaticEditorFlags(headset, 0);   // it is taken: not batched
            var headPick = headset.AddComponent<Pickup>();
            headPick.id = "headset"; headPick.displayName = "Ren's Headset";
            headPick.transcript = "A black helmet Ren built: a computer board and a modem strapped to the back, fourteen wires over the crown to a sensor on top, an antenna, a ribbon down to a little camera, a smoked visor on the front.";
            headPick.foundAt = "Ren's desk, by the computer";
            headPick.image = Chapter1.HeadsetArt();   // the tray's icon
            headPick.inspect3D = true;                // in the viewer: the helmet itself, turning (InspectStage)
            // the monitor's glow: the light at the top of the stairs. Things on the desk cast no
            // shadow from it (Style.UnshadowDesk): the monitor and the lamp threw a hard magnified
            // silhouette over the corkboard and the wall (user: "black solid shadow")
            var glowGo = new GameObject("Monitor glow");
            glowGo.transform.SetParent(g, false);
            glowGo.transform.position = D(-0.02f, 0.74f + 0.38f, 0.45f);
            var glow = glowGo.AddComponent<Light>();
            glow.type = LightType.Point; glow.color = new Color(0.62f, 0.92f, 0.80f); glow.intensity = 0.9f; glow.range = 4.5f;
            glow.shadows = LightShadows.Soft; glow.shadowNearPlane = 0.05f;
            terminal.glow = glow;
            Lighting.SetTier(glowGo, UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierLow);

            // desk chair, pulled out and turned (she sits in it and rolls it in: not static)
            var chair = Put(g, "Ren's desk chair", new Vector3(-3.22f, UF, 0.18f), -118, mb => OfficeChair(mb));
            UnityEditor.GameObjectUtility.SetStaticEditorFlags(chair, 0);
            // (Clue 2, the scorch mark on the carpet beside the chair, is gone -- user, 2026-11-14:
            // soft or redrawn as a burn, it read as a stain on the floor; it was never a task)
            // Clue 4: the star hairclip under the desk
            Put(g, "Clue_Hairclip", new Vector3(-4.02f, UF + 0.004f, 0.36f), 37, mb => Hairclip(mb), false);

            // corkboard above the desk with the headset drawing (Clue 3; it replaced the missing
            // poster -- user), his band posters and two family snapshots
            var cork = Put(g, "Corkboard", new Vector3(Interior.CS + 0.012f, UF + 1.55f, 0.0f), 90, mb =>
            {
                var oak = M("mat_oak");
                mb.Box(new Vector3(0, 0, 0.006f), new Vector3(1.1f, 0.75f, 0.012f), M("mat_cork"));
                mb.Bevel(new Vector3(0, 0.39f, 0.012f), new Vector3(1.16f, 0.03f, 0.024f), 0.004f, oak);
                mb.Bevel(new Vector3(0, -0.39f, 0.012f), new Vector3(1.16f, 0.03f, 0.024f), 0.004f, oak);
                mb.Bevel(new Vector3(0.565f, 0, 0.012f), new Vector3(0.03f, 0.75f, 0.024f), 0.004f, oak);
                mb.Bevel(new Vector3(-0.565f, 0, 0.012f), new Vector3(0.03f, 0.75f, 0.024f), 0.004f, oak);
                // Ren's band posters (user: his Use Your Illusion I and Smells Like Teen Spirit,
                // both autumn '91 -- SourceArt/poster_gnr|nirvana.jpg, painted like the photos);
                // they took the schematic's place. Seen from the room: Nirvana in the middle,
                // GNR on the right (+x is the viewer's left)
                Props.Paper(mb, PaintedPrint("print_poster_nirvana", "SourceArt/poster_nirvana.jpg", 83, 336, 480), new Vector3(-0.015f, 0.12f, 0.013f), new Vector2(0.245f, 0.35f), 0.006f, 11);
                Props.Pin(mb, new Vector3(-0.015f, 0.283f, 0.016f), new Color(0.85f, 0.85f, 0.8f));
                Props.Paper(mb, PaintedPrint("print_poster_gnr", "SourceArt/poster_gnr.jpg", 84, 480), new Vector3(-0.33f, 0.135f, 0.0132f), new Vector2(0.33f, 0.33f), 0.006f, 15);
                Props.Pin(mb, new Vector3(-0.475f, 0.285f, 0.0162f), new Color(0.1f, 0.35f, 0.75f));
                Props.Pin(mb, new Vector3(-0.185f, 0.285f, 0.0162f), new Color(0.1f, 0.35f, 0.75f));
                // index cards and a photo strip
                var card = MatLib.Solid("index_card", new Color(0.93f, 0.92f, 0.86f), 0.1f);
                Props.Paper(mb, card, new Vector3(-0.35f, -0.22f, 0.014f), new Vector2(0.127f, 0.076f), 0.003f, 12);
                Props.Paper(mb, card, new Vector3(-0.18f, -0.25f, 0.014f), new Vector2(0.127f, 0.076f), 0.003f, 13);
                Props.Pin(mb, new Vector3(-0.35f, -0.19f, 0.017f), new Color(0.9f, 0.8f, 0.1f));
                Props.Pin(mb, new Vector3(-0.18f, -0.22f, 0.017f), new Color(0.9f, 0.8f, 0.1f));
                var polaroid = MatLib.Solid("polaroid", new Color(0.92f, 0.91f, 0.88f), 0.3f);
                // two family snapshots (the user's references, restyled: Ren hugging little
                // Chiro; Chiro in her hat by a window) -- SourceArt/photo_hug|hat.jpg
                foreach (var (p, r, pic) in new[] { (new Vector3(0.36f, -0.22f, 0.014f), 8f, "hug"), (new Vector3(0.44f, 0.05f, 0.014f), -5f, "hat") })
                {
                    var photo = PaintedPrint("print_photo_" + pic, $"SourceArt/photo_{pic}.jpg", pic == "hug" ? 81 : 82);
                    mb.Push(p, Quaternion.Euler(0, 0, r));
                    mb.Box(Vector3.zero, new Vector3(0.088f, 0.107f, 0.001f), polaroid);
                    Props.FitQuad(mb, photo, new Vector3(0, 0.01f, 0.0006f), new Vector2(0.079f, 0.079f));
                    mb.Pop();
                    Props.Pin(mb, p + new Vector3(0, 0.045f, 0.003f), new Color(0.2f, 0.6f, 0.3f));
                }
            }, false);
            HeadsetDrawingArt.Make();   // its wiring drawn in (user, 2026-11-14)
            var flyer = Put(g, "Clue_HeadsetDrawing", cork.transform.TransformPoint(new Vector3(0.24f, 0.04f, 0.016f)), 90, mb =>
            {
                mb.Push(Vector3.zero, Quaternion.Euler(0, 0, -2));
                Props.Paper(mb, M("print_headset_drawing"), Vector3.zero, new Vector2(0.25f, 0.25f), 0.008f, 14);
                Props.Pin(mb, new Vector3(-0.1f, 0.112f, 0.004f), new Color(0.8f, 0.1f, 0.1f));
                Props.Pin(mb, new Vector3(0.1f, 0.112f, 0.004f), new Color(0.8f, 0.1f, 0.1f));
                mb.Pop();
            }, false);
            UnityEditor.GameObjectUtility.SetStaticEditorFlags(flyer, 0);
            // the corkboard has no collider: a hit box standing a little proud of the paper
            var flyerHit = flyer.AddComponent<BoxCollider>();
            flyerHit.center = new Vector3(0f, 0f, 0.012f); flyerHit.size = new Vector3(0.28f, 0.28f, 0.03f);
            var flyerPick = flyer.AddComponent<Pickup>();
            flyerPick.id = "headset_drawing"; flyerPick.displayName = "Headset Drawing";
            flyerPick.transcript = "Ren's drawing of the headset, front and side: fourteen electrodes round the rim, three amp boards, a smoked visor with LEDs behind it, a ribbon cable to the PC. \"DOORWAY - headset, rev C. Drawn R. Sato, 6/92.\" In his hand: \"it has to fit snug - check E3 / E5 contact\".";
            flyerPick.foundAt = "Pinned to the corkboard over Ren's desk";
            flyerPick.image = Style.UiImage("print_headset_drawing");

            // the top calendar (July 1992) gave way to Ren's Doctor Who poster (user, 2026-11-11,
            // their reference: SourceArt/poster_doctorwho.png, painted like his other posters, 2:3);
            // underneath, the older calendar, March 1991
            var who = PaintedPrint("print_poster_doctorwho", "SourceArt/poster_doctorwho.png", 85, 420);
            Put(g, "Poster Doctor Who", new Vector3(Interior.CS + 0.004f, UF + 1.76f, 0.86f), 90f, mb =>
            {
                Props.Paper(mb, who, Vector3.zero, new Vector2(0.36f, 0.54f), 0.006f, 21);
                Props.Pin(mb, new Vector3(-0.155f, 0.255f, 0.004f), new Color(0.75f, 0.1f, 0.1f));
                Props.Pin(mb, new Vector3(0.155f, 0.255f, 0.004f), new Color(0.75f, 0.1f, 0.1f));
            }, false);
            // under it, his calendar: July 1992, the days crossed off to the 12th, the 13th ringed
            // "run it", nothing after (user, 2026-11-14; it was a March 1991 page with no story)
            CalendarArt.Make();
            WallPrint(g, "Hint_CalendarJuly1992", "print_cal_jul92", new Vector3(Interior.CS + 0.004f, UF + 1.19f, 0.88f), Vector3.right, new Vector2(0.30f, 0.46f), paper: true, seed: 22);

            // posters: rocket (rear wall), circuit chart (partition), planets (on the slope)
            WallPrint(g, "Poster Saturn V", "print_poster_rocket", new Vector3(-2.95f, UF + 1.35f, Interior.DORMER_REAR + 0.004f), Vector3.forward, new Vector2(0.61f, 0.915f), paper: true, seed: 31);
            WallPrint(g, "Poster circuits", "print_poster_circuit", new Vector3(-1.054f, UF + 1.45f, 0.62f), Vector3.left, new Vector2(0.61f, 0.915f), paper: true, seed: 32);
            WallPrint(g, "Science fair certificate", "print_certificate", new Vector3(-1.054f, UF + 1.6f, -0.08f), Vector3.left, new Vector2(0.28f, 0.216f), 0.025f, M("mat_oak"));
            {
                Vector3 n = new Vector3(0, -1, -1).normalized;
                Vector3 up = new Vector3(0, 1, -1).normalized;
                float z = 1.55f;
                var go = Put(g, "Poster planets (ceiling)", new Vector3(-1.85f, Interior.Slope(z) - 0.004f, z), 0, mb =>
                {
                    Props.Paper(mb, M("print_poster_planets"), Vector3.zero, new Vector2(0.915f, 0.61f), 0.004f, 33);
                }, false);
                go.transform.rotation = Quaternion.LookRotation(n, up);
            }

            // bed under the rear windows, under a dust sheet
            Put(g, "Ren's bed (dust sheet)", new Vector3(-2.36f, UF, -2.47f), 0, mb =>
            {
                Props.Sheet(mb, new Vector2(1.03f, 0.5f), (x, z) =>
                {
                    float y = 0.56f;
                    if (x < -0.95f) y = 0.98f;                                       // headboard at the cheek wall
                    if (x > -0.9f && x < -0.45f && Mathf.Abs(z) < 0.33f) y = 0.56f + 0.12f * Mathf.Cos((x + 0.675f) / 0.225f * Mathf.PI / 2) * Mathf.Cos(z / 0.33f * Mathf.PI / 2);
                    return y;
                }, 0, 5, 0.08f, 0.05f, 1.2f);
            });
            // bookshelf, parts cabinet, telescope, armchair under a sheet, backpack
            // the cream book at the end of the second shelf from the top can be taken out
            var shelfAt = new Vector3(Interior.CS + 0.15f, UF, -1.18f);
            (Vector3 c, Vector3 size, int idx, float lean)? book = null;
            Put(g, "Ren's bookshelf", shelfAt, 90, mb => Props.Bookshelf(mb, new Vector3(0.74f, 1.5f, 0.29f), 5, pine, 41,
                liftShelf: 3, liftBook: 0, lifted: (c, size, idx, lean) => book = (c, size, idx, lean)));
            if (book.HasValue)
            {
                var (bc, bs, bi, bl) = book.Value;
                bc.z += 0.04f;   // pulled out from the rest, as if it had been used: it stands off the row (instructions P18a)
                var bookGo = Put(g, "Item_CreamBook", shelfAt, 90, mb => Props.Book(mb, bc, bs, bi, bl), false);
                UnityEditor.GameObjectUtility.SetStaticEditorFlags(bookGo, 0);   // it is taken out: not batched
                // a generous hit box, standing a little proud of the spine (thin, among other books)
                var bookHit = bookGo.AddComponent<BoxCollider>();
                bookHit.center = bc + new Vector3(0f, bs.y / 2f, 0.025f);
                bookHit.size = new Vector3(Mathf.Max(bs.x, 0.07f), bs.y, bs.z + 0.05f);
                var bookPick = bookGo.AddComponent<Pickup>();
                // the note's book: open at page 47, Ren's rough sketch of the headset over the text
                bookPick.id = "cream_book"; bookPick.displayName = "Theory of Digitization";
                bookPick.transcript = "Page 47: \"3.4 Sampling the Continuous Signal.\" Underlined: \"Whether such a record could ever stand in for the thing it measured.\" Over the page, in Ren's ballpoint, a sketch of his headset -- a helmet with fourteen electrodes, their leads bundled off to a little box -- \"like this\", \"14 ch?\"";
                bookPick.foundAt = "Ren's bookshelf, second shelf";
                BookPageArt.Make();   // his sketch drawn again over the page (user, 2026-11-14)
                // shown as the book bent back on its spine at that page, not a loose sheet (user,
                // 2026-11-14): BookFoldArt, on its own transparent ground, bigger in the viewer
                Style.UiImage("print_book_p47");
                bookPick.image = BookFoldArt.Make() ?? Style.UiImage("print_book_p47");
                bookPick.viewSize = 1.3f; bookPick.ownShadow = true;
                // TODO(MANUAL: P18b): the team's own page: SourceArt/manual/book_page47.png replaces this one
                const string ManualPage = "SourceArt/manual/book_page47.png";
                if (System.IO.File.Exists(ManualPage)) bookPick.image = Chapter1.SaveImg("ui_book_page47_manual", Chapter1.LoadImg(ManualPage));
                bookPick.gazeAssist = true;   // thin, wedged among other books: the eye pointer leans to it
            }
            else Debug.LogWarning("[Build] Ren's bookshelf: the cream book wasn't placed");
            Put(g, "Parts cabinet", new Vector3(-1.92f, UF, 1.83f), 180, mb =>
            {
                var m = M("mat_grey_plastic");
                mb.Bevel(new Vector3(0, 0.36f, 0), new Vector3(1.0f, 0.72f, 0.42f), 0.006f, m);
                for (int r = 0; r < 6; r++)
                    for (int c = 0; c < 8; c++)
                    {
                        var p = new Vector3(-0.44f + c * 0.126f, 0.08f + r * 0.11f, 0.212f);
                        mb.Box(p, new Vector3(0.11f, 0.09f, 0.008f), MatLib.Solid("drawer_clear", new Color(0.55f, 0.6f, 0.62f), 0.7f));
                        mb.Box(p + new Vector3(0, -0.028f, 0.006f), new Vector3(0.03f, 0.008f, 0.008f), M("mat_black"));
                    }
            });
            Put(g, "Oscilloscope", new Vector3(-2.12f, UF + 0.72f, 1.85f), 170, mb => PropsTech.Oscilloscope(mb));
            Put(g, "Model rocket", new Vector3(-1.57f, UF + 0.72f, 1.9f), 0, mb =>
            {
                var w = MatLib.Solid("rocket_white", new Color(0.9f, 0.9f, 0.88f), 0.5f);
                var r = MatLib.Solid("rocket_red", new Color(0.7f, 0.1f, 0.08f), 0.5f);
                mb.Lathe(Vector3.zero, new[] { new Vector2(0.0f, 0), new Vector2(0.03f, 0.0f), new Vector2(0.03f, 0.3f), new Vector2(0.025f, 0.36f), new Vector2(0, 0.42f) }, w, 16);
                mb.Lathe(new Vector3(0, 0.25f, 0), new[] { new Vector2(0.031f, 0), new Vector2(0.031f, 0.05f) }, r, 16, false);
                for (int i = 0; i < 3; i++)
                {
                    mb.Push(Vector3.zero, Quaternion.Euler(0, i * 120, 0));
                    mb.Box(new Vector3(0.05f, 0.05f, 0), new Vector3(0.05f, 0.1f, 0.004f), r);
                    mb.Pop();
                }
            }, false);
            Put(g, "Telescope", new Vector3(-2.9f, UF, 2.35f), 0, mb =>
            {
                var m = MatLib.Solid("scope_white", new Color(0.85f, 0.85f, 0.84f), 0.6f);
                var blk = M("mat_black");
                for (int i = 0; i < 3; i++)
                {
                    float a = i * 120 * Mathf.Deg2Rad;
                    mb.Tube(new[] { new Vector3(Mathf.Cos(a) * 0.35f, 0, Mathf.Sin(a) * 0.35f), new Vector3(0, 1.1f, 0) }, 0.012f, blk, 6);
                }
                mb.Push(new Vector3(0, 1.15f, 0), Quaternion.Euler(-25, 0, 0));
                mb.Push(new Vector3(0, 0, -0.35f), Quaternion.Euler(90, 0, 0));
                mb.Cyl(Vector3.zero, 0.055f, 0.8f, m, 20);
                mb.Cyl(new Vector3(0, 0.78f, 0), 0.062f, 0.06f, blk, 20);
                mb.Pop();
                mb.Pop();
            });
            Put(g, "Armchair (dust sheet)", new Vector3(-2.35f, UF, 0.95f), -70, mb => Props.Sheet(mb, new Vector2(0.42f, 0.42f), ArmchairTop, 0, 7, 0.1f));
            Put(g, "Backpack", new Vector3(-3.6f, UF, -0.95f), 60, mb =>
            {
                var m = MatLib.Tint("mat_canvas_tan", new Color(0.45f, 0.55f, 0.75f), "backpack", 0.1f);
                mb.Bevel(new Vector3(0, 0.2f, 0), new Vector3(0.3f, 0.4f, 0.16f), 0.06f, m);
                mb.Bevel(new Vector3(0, 0.13f, 0.09f), new Vector3(0.22f, 0.18f, 0.06f), 0.03f, m);
                mb.Tube(new[] { new Vector3(-0.08f, 0.38f, -0.08f), new Vector3(-0.1f, 0.2f, -0.13f), new Vector3(-0.09f, 0.03f, -0.09f) }, 0.015f, m, 6);
                mb.Tube(new[] { new Vector3(0.08f, 0.38f, -0.08f), new Vector3(0.1f, 0.2f, -0.13f), new Vector3(0.09f, 0.03f, -0.09f) }, 0.015f, m, 6);
            });
            // curtains on the rear window pair
            // in front of the window stool; the rod's finial stops short of the bath wall (face at
            // x -0.83, the window runs to -0.87); sill length, clear of the bed under the window
            Put(g, "Curtains (rear)", new Vector3(-1.70f, UF + 2.14f, Interior.DORMER_REAR + Props.CurtainOff), 0, mb =>
                Props.Curtains(mb, 1.37f, 1.31f, MatLib.Tint("mat_curtain", new Color(0.6f, 0.68f, 0.85f), "curtain_ren", 0.05f), M("mat_brass"), 0.22f, 5, Props.CurtainOff), false);
        }

        public static float ArmchairTop(float x, float z)
        {
            // local: seat 0.45, back 0.95 at -z, arms 0.65 at +-x
            if (z < -0.28f) return 0.95f;
            if (Mathf.Abs(x) > 0.3f) return 0.65f;
            return 0.46f;
        }

        public static float SofaTop(float x, float z, float halfLen)
        {
            if (z < -0.28f) return 0.88f;
            if (Mathf.Abs(x) > halfLen - 0.14f) return 0.64f;
            return 0.47f + 0.02f * Mathf.Cos(x * 4f);
        }

        static void OfficeChair(MB mb)
        {
            var blk = M("mat_black");
            var fab = MatLib.Tint("mat_upholstery", new Color(0.55f, 0.55f, 0.6f), "officechair", 0.05f);
            for (int i = 0; i < 5; i++)
            {
                float a = i / 5f * Mathf.PI * 2;
                var tip = new Vector3(Mathf.Cos(a) * 0.3f, 0.05f, Mathf.Sin(a) * 0.3f);
                mb.Tube(new[] { new Vector3(0, 0.1f, 0), tip }, 0.018f, blk, 6);
                mb.Sphere(tip + Vector3.down * 0.02f, 0.025f, blk, 8);
            }
            mb.Cyl(new Vector3(0, 0.08f, 0), 0.035f, 0.1f, blk, 12);
            mb.Cyl(new Vector3(0, 0.18f, 0), 0.022f, 0.22f, M("mat_steel"), 12);
            mb.Bevel(new Vector3(0, 0.44f, 0.02f), new Vector3(0.46f, 0.08f, 0.44f), 0.03f, fab);
            mb.Box(new Vector3(0, 0.55f, -0.2f), new Vector3(0.05f, 0.24f, 0.03f), blk);
            mb.Push(new Vector3(0, 0.78f, -0.22f), Quaternion.Euler(-8, 0, 0));
            mb.Bevel(Vector3.zero, new Vector3(0.42f, 0.42f, 0.07f), 0.03f, fab);
            mb.Pop();
        }

        static void Hairclip(MB mb)
        {
            var pink = MatLib.Solid("hairclip_pink", new Color(0.95f, 0.45f, 0.65f), 0.7f);
            var pts = new System.Collections.Generic.List<Vector2>();
            for (int k = 0; k < 10; k++)
            {
                float a = k * Mathf.PI / 5 + Mathf.PI / 2;
                float r = k % 2 == 0 ? 0.024f : 0.0105f;
                pts.Add(new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r));
            }
            mb.Push(new Vector3(0, 0.006f, 0), Quaternion.Euler(90, 0, 0));
            mb.Extrude(pts, 0.005f, pink);
            mb.Pop();
            mb.Box(new Vector3(0.0f, 0.0015f, 0.0f), new Vector3(0.05f, 0.002f, 0.006f), M("mat_steel"));
        }

        static void ChirosRoom(Transform g)
        {
            float UF = Interior.UF;
            var white = M("int_trim");
            // stripped bed: bare ticking mattress on a white frame, head under the gable window
            Put(g, "Chiro's bed", new Vector3(3.26f, UF, -0.03f), -90, mb =>
            {
                float L = 1.95f, W = 0.95f;
                mb.Bevel(new Vector3(0, 0.82f / 2, -L / 2 + 0.02f), new Vector3(W + 0.06f, 0.82f, 0.04f), 0.01f, white);
                mb.Bevel(new Vector3(0, 0.5f / 2, L / 2 - 0.02f), new Vector3(W + 0.06f, 0.5f, 0.04f), 0.01f, white);
                foreach (int s in new[] { -1, 1 }) mb.Box(new Vector3(s * (W / 2 + 0.01f), 0.25f, 0), new Vector3(0.03f, 0.14f, L - 0.04f), white);
                // star cut-out on the headboard (painted)
                var star = new System.Collections.Generic.List<Vector2>();
                for (int k = 0; k < 10; k++) { float a = k * Mathf.PI / 5 + Mathf.PI / 2; float r = k % 2 == 0 ? 0.11f : 0.045f; star.Add(new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r)); }
                mb.Push(new Vector3(0, 0.62f, -L / 2 + 0.045f), Quaternion.identity);
                mb.Extrude(star, 0.004f, MatLib.Solid("star_yellow", new Color(0.95f, 0.8f, 0.3f), 0.4f));
                mb.Pop();
                mb.Bevel(new Vector3(0, 0.39f, 0), new Vector3(W - 0.02f, 0.2f, L - 0.08f), 0.05f, M("mat_ticking"));
                mb.Bevel(new Vector3(0, 0.51f, -L / 2 + 0.22f), new Vector3(0.55f, 0.08f, 0.3f), 0.035f, M("mat_ticking"));
            });
            // boxes the movers never took
            Put(g, "Box CHI - toys", new Vector3(1.45f, UF, 1.55f), 10, mb => Props.CardBox(mb, new Vector3(0.5f, 0.38f, 0.4f), "label_chi"));
            Put(g, "Box (open)", new Vector3(1.95f, UF, 1.7f), -15, mb =>
            {
                Props.CardBox(mb, new Vector3(0.45f, 0.32f, 0.36f), null, true);
                // a stuffed rabbit peeking out
                var fur = MatLib.Tint("mat_upholstery", new Color(0.9f, 0.85f, 0.8f), "plush", 0.05f);
                mb.Sphere(new Vector3(0, 0.3f, 0), 0.08f, fur, 12);
                mb.Sphere(new Vector3(0, 0.42f, 0.01f), 0.06f, fur, 12);
                mb.Push(new Vector3(-0.025f, 0.48f, 0), Quaternion.Euler(0, 0, 12));
                mb.Sphere(Vector3.zero, 0.02f, fur, 8, 3.5f);
                mb.Pop();
                mb.Push(new Vector3(0.025f, 0.48f, 0), Quaternion.Euler(0, 0, -12));
                mb.Sphere(Vector3.zero, 0.02f, fur, 8, 3.5f);
                mb.Pop();
            });
            Put(g, "Box", new Vector3(1.45f, UF + 0.38f, 1.55f), 25, mb => Props.CardBox(mb, new Vector3(0.4f, 0.3f, 0.34f)));
            // small desk and chair in the dormer nook
            Put(g, "Chiro's little desk", new Vector3(2.9f, UF, 2.35f), 180, mb =>
            {
                Props.Table(mb, new Vector3(0.8f, 0.6f, 0.45f), white, white, 0.04f);
                mb.Box(new Vector3(0.2f, 0.6f, 0.05f), new Vector3(0.12f, 0.004f, 0.16f), MatLib.Solid("crayon_box", new Color(0.9f, 0.75f, 0.1f), 0.3f));
            });
            Put(g, "Chiro's chair", new Vector3(2.85f, UF, 1.85f), 170, mb => Props.Chair(mb, white, null, 0.35f));
            // dollhouse against the knee wall
            Put(g, "Dollhouse", new Vector3(3.8f, UF, 1.85f), 180, mb => Dollhouse(mb));
            // glow-in-the-dark stars on the sloped ceiling
            var glowStar = MatLib.Emissive("glowstar", new Color(0.85f, 0.95f, 0.7f), new Color(0.35f, 0.5f, 0.25f));
            var rng = new System.Random(81);
            for (int i = 0; i < 14; i++)
            {
                float x = 1.2f + (float)rng.NextDouble() * 2.8f, z = 1.15f + (float)rng.NextDouble() * 0.85f;
                if (x > Interior.DORMER_X0 - 0.05f && x < Interior.DORMER_X1 + 0.05f && z > 1.25f) continue;
                var go = Put(g, "Glow star", new Vector3(x, Interior.Slope(z) - 0.003f, z), 0, mb =>
                {
                    var pts = new System.Collections.Generic.List<Vector2>();
                    float s = 0.02f + (float)rng.NextDouble() * 0.02f;
                    for (int k = 0; k < 10; k++) { float a = k * Mathf.PI / 5; pts.Add(new Vector2(Mathf.Cos(a) * (k % 2 == 0 ? s : s * 0.42f), Mathf.Sin(a) * (k % 2 == 0 ? s : s * 0.42f))); }
                    mb.Extrude(pts, 0.002f, glowStar);
                }, false, false);
                go.transform.rotation = Quaternion.LookRotation(new Vector3(0, 1, 1).normalized, new Vector3(0, 1, -1)) * Quaternion.Euler(0, 0, (float)rng.NextDouble() * 70);
            }
            // curtain on the gable window
            // 0.74 wide: at 0.85 the finial ran into the Chiro | parents partition (face z -0.55)
            Put(g, "Curtains (gable)", new Vector3(Interior.GS - Props.CurtainOff, UF + 2.08f, -0.01f), -90, mb =>
                Props.Curtains(mb, 0.74f, 1.3f, MatLib.Tint("mat_curtain", new Color(1f, 0.8f, 0.85f), "curtain_chi", 0.05f), white, 0.28f, 6, Props.CurtainOff), false);
        }

        static void Dollhouse(MB mb)
        {
            var wall = MatLib.Solid("doll_wall", new Color(0.93f, 0.85f, 0.78f), 0.3f);
            var roof = MatLib.Solid("doll_roof", new Color(0.55f, 0.2f, 0.2f), 0.3f);
            var trim = M("int_trim");
            float w = 0.62f, d = 0.34f, h = 0.42f;
            // open-backed house: floors and walls, facing +z with the open side toward -z
            mb.BoxMin(new Vector3(-w / 2, 0, -d / 2), new Vector3(w / 2, 0.02f, d / 2), trim);
            mb.BoxMin(new Vector3(-w / 2, 0.21f, -d / 2), new Vector3(w / 2, 0.23f, d / 2), trim);
            mb.BoxMin(new Vector3(-w / 2, 0, -d / 2), new Vector3(-w / 2 + 0.015f, h, d / 2), wall);
            mb.BoxMin(new Vector3(w / 2 - 0.015f, 0, -d / 2), new Vector3(w / 2, h, d / 2), wall);
            mb.BoxMin(new Vector3(-0.005f, 0.02f, -d / 2), new Vector3(0.005f, h, d / 2), wall);
            mb.BoxMin(new Vector3(-w / 2, 0, d / 2 - 0.015f), new Vector3(w / 2, h, d / 2), wall);
            foreach (int s in new[] { -1, 1 })
            {
                mb.Push(new Vector3(0, h + 0.1f, 0), Quaternion.Euler(0, 0, s * 35));
                mb.BoxMin(new Vector3(s < 0 ? -0.38f : 0f, -0.01f, -d / 2 - 0.02f), new Vector3(s < 0 ? 0f : 0.38f, 0.01f, d / 2 + 0.02f), roof);
                mb.Pop();
            }
            // windows on the front
            foreach (var p in new[] { new Vector2(-0.15f, 0.1f), new Vector2(0.15f, 0.1f), new Vector2(-0.15f, 0.31f), new Vector2(0.15f, 0.31f) })
                mb.Box(new Vector3(p.x, p.y, d / 2 + 0.001f), new Vector3(0.07f, 0.08f, 0.002f), MatLib.Solid("doll_window", new Color(0.3f, 0.4f, 0.5f), 0.8f));
            // tiny furniture
            mb.Box(new Vector3(-0.15f, 0.05f, 0), new Vector3(0.08f, 0.05f, 0.05f), MatLib.Solid("doll_bed", new Color(0.8f, 0.5f, 0.6f), 0.3f));
            mb.Box(new Vector3(0.15f, 0.26f, 0), new Vector3(0.06f, 0.06f, 0.06f), M("mat_walnut"));
        }

        static void ParentsRoom(Transform g)
        {
            float UF = Interior.UF;
            var walnut = M("mat_walnut");
            Put(g, "Parents' bed (dust sheet)", new Vector3(2.4f, UF, -2.17f), -90, mb =>
                Props.Sheet(mb, new Vector2(0.74f, 0.96f), (x, z) =>
                {
                    // local +z = foot, -z = head (headboard against the dormer cheek)
                    if (z < -0.9f) return 1.12f;
                    float y = 0.6f;
                    if (z > -0.9f && z < -0.5f) y += 0.1f * Mathf.Cos((z + 0.7f) / 0.2f * Mathf.PI / 2) * (Mathf.Abs(Mathf.Abs(x) - 0.36f) < 0.28f ? Mathf.Cos((Mathf.Abs(x) - 0.36f) / 0.28f * Mathf.PI / 2) : 0);
                    return y;
                }, 0, 9, 0.1f, 0.06f, 1.2f));
            Put(g, "Nightstand", new Vector3(3.12f, UF, -1.18f), -90, mb =>
            {
                Props.Drawers(mb, new Vector3(0.42f, 0.55f, 0.38f), 2, 1, walnut, M("mat_brass"), 0.05f);
                mb.Push(new Vector3(0, 0.575f, 0)); Props.TableLamp(mb, M("mat_brass"), MatLib.Tint("mat_curtain", new Color(0.95f, 0.9f, 0.8f), "lampshade", 0.05f), 0.5f); mb.Pop();
            });
            Put(g, "Dresser", new Vector3(Interior.GS - 0.25f, UF, -1.2f), -90, mb =>
            {
                Props.Drawers(mb, new Vector3(1.05f, 0.82f, 0.48f), 3, 2, walnut, M("mat_brass"));
                // mirror, covered with a cloth
                mb.Bevel(new Vector3(0, 1.25f, -0.2f), new Vector3(0.8f, 0.8f, 0.03f), 0.01f, walnut);
                Props.Sheet(mb, new Vector2(0.44f, 0.05f), (x, z) => 1.66f, 0.84f, 12, 0.03f, 0.02f, 0.6f);
            });
            Put(g, "Box TAXES", new Vector3(1.12f, UF, -2.55f), 80, mb => Props.CardBox(mb, new Vector3(0.44f, 0.3f, 0.34f), "label_taxes"));
            Put(g, "Box", new Vector3(1.1f, UF + 0.3f, -2.55f), 95, mb => Props.CardBox(mb, new Vector3(0.5f, 0.35f, 0.4f)));
            // mirror of Ren's: in front of the stool, finial short of the bath wall (face x 0.85)
            Put(g, "Curtains (rear)", new Vector3(1.70f, UF + 2.14f, Interior.DORMER_REAR + Props.CurtainOff), 0, mb =>
                Props.Curtains(mb, 1.37f, 1.9f, MatLib.Tint("mat_curtain", new Color(0.9f, 0.8f, 0.72f), "curtain_par", 0.05f), M("mat_brass"), 0.22f, 7, Props.CurtainOff), false);
        }

        static void Bathroom(Transform g)
        {
            float UF = Interior.UF;
            var porcelain = MatLib.Solid("porcelain", new Color(0.9f, 0.9f, 0.87f), 0.85f);
            var chrome = MatLib.Solid("chrome", new Color(0.85f, 0.85f, 0.88f), 0.92f, 1f);
            var tile = M("int_tile_mint");
            // built-in tub along the rear wall
            Put(g, "Bathtub", new Vector3(0.01f, UF, -2.605f), 0, mb =>
            {
                float L = 1.48f, W = 0.75f, H = 0.5f;
                mb.Face(tile, new Vector3(0, 0, W / 2), Vector3.left, Vector3.up, -L / 2, L / 2, 0, H - 0.03f);
                // rim
                mb.Bevel(new Vector3(0, H - 0.015f, W / 2 - 0.05f), new Vector3(L, 0.03f, 0.1f), 0.012f, porcelain);
                mb.Bevel(new Vector3(0, H - 0.015f, -W / 2 + 0.05f), new Vector3(L, 0.03f, 0.1f), 0.012f, porcelain);
                mb.Bevel(new Vector3(L / 2 - 0.06f, H - 0.015f, 0), new Vector3(0.12f, 0.03f, W), 0.012f, porcelain);
                mb.Bevel(new Vector3(-L / 2 + 0.06f, H - 0.015f, 0), new Vector3(0.12f, 0.03f, W), 0.012f, porcelain);
                // basin: inner walls sloping to the bottom
                Vector3 a = new Vector3(-L / 2 + 0.12f, H - 0.03f, -W / 2 + 0.1f), b = new Vector3(L / 2 - 0.12f, H - 0.03f, W / 2 - 0.1f);
                float by = 0.08f, ins = 0.07f;
                Vector3 c0 = new Vector3(a.x + ins, by, a.z + ins * 0.4f), c1 = new Vector3(b.x - ins, by, b.z - ins * 0.4f);
                mb.Quad(porcelain, new Vector3(a.x, a.y, b.z), new Vector3(b.x, a.y, b.z), new Vector3(c1.x, by, c1.z), new Vector3(c0.x, by, c1.z), new Vector3(0, 0.3f, -1), Vector3.left);
                mb.Quad(porcelain, new Vector3(b.x, a.y, a.z), new Vector3(a.x, a.y, a.z), new Vector3(c0.x, by, c0.z), new Vector3(c1.x, by, c0.z), new Vector3(0, 0.3f, 1), Vector3.right);
                mb.Quad(porcelain, new Vector3(a.x, a.y, a.z), new Vector3(a.x, a.y, b.z), new Vector3(c0.x, by, c1.z), new Vector3(c0.x, by, c0.z), new Vector3(1, 0.6f, 0), Vector3.forward);
                mb.Quad(porcelain, new Vector3(b.x, a.y, b.z), new Vector3(b.x, a.y, a.z), new Vector3(c1.x, by, c0.z), new Vector3(c1.x, by, c1.z), new Vector3(-1, 0.6f, 0), Vector3.back);
                mb.Face(porcelain, new Vector3(0, by, 0), Vector3.right, Vector3.forward, c0.x, c1.x, c0.z, c1.z);
                mb.Cyl(new Vector3(-L / 2 + 0.25f, by + 0.001f, 0), 0.025f, 0.003f, chrome, 14);
                // faucet, handles, shower riser and head
                mb.Tube(new[] { new Vector3(-L / 2 + 0.02f, H + 0.12f, 0), new Vector3(-L / 2 + 0.14f, H + 0.12f, 0), new Vector3(-L / 2 + 0.16f, H + 0.08f, 0) }, 0.014f, chrome, 10);
                foreach (float z in new[] { -0.12f, 0.12f }) mb.Lathe(new Vector3(-L / 2 + 0.02f, H + 0.22f, z), new[] { new Vector2(0.025f, 0), new Vector2(0.02f, 0.03f), new Vector2(0.03f, 0.04f), new Vector2(0, 0.045f) }, chrome, 10);
                mb.Tube(new[] { new Vector3(-L / 2 + 0.02f, H + 0.25f, -W / 2 + 0.03f), new Vector3(-L / 2 + 0.02f, 1.85f, -W / 2 + 0.03f), new Vector3(-L / 2 + 0.2f, 1.9f, -W / 2 + 0.03f) }, 0.011f, chrome, 8);
                mb.Push(new Vector3(-L / 2 + 0.22f, 1.88f, -W / 2 + 0.03f), Quaternion.Euler(0, 0, 150));
                mb.Lathe(Vector3.zero, new[] { new Vector2(0.015f, 0), new Vector2(0.05f, 0.05f), new Vector2(0.05f, 0.06f), new Vector2(0, 0.06f) }, chrome, 14);
                mb.Pop();
                // curtain rod and a half-drawn shower curtain
                mb.Tube(new[] { new Vector3(-L / 2, 1.95f, W / 2 - 0.04f), new Vector3(L / 2, 1.95f, W / 2 - 0.04f) }, 0.011f, chrome, 8);
                int nu = 22, nv = 8;
                var P = new Vector3[nu, nv]; var T = new Vector2[nu, nv];
                for (int i = 0; i < nu; i++) for (int j = 0; j < nv; j++)
                    {
                        float u = i / (nu - 1f), v = j / (nv - 1f);
                        float x = -L / 2 + 0.02f + u * 0.62f;
                        P[i, j] = new Vector3(x, 1.94f - v * 1.3f, W / 2 - 0.04f + 0.03f * Mathf.Sin(u * 30f));
                        T[i, j] = new Vector2(u * 1.0f, v * 1.3f);
                    }
                var curtain = MatLib.Tint("mat_curtain", new Color(0.8f, 0.9f, 0.95f), "showercurtain", 0.3f);
                mb.Grid(curtain, P, T, false); mb.Grid(curtain, P, T, true);
            });
            Put(g, "Toilet", new Vector3(0.43f, UF, -1.95f), -90, mb =>
            {
                mb.Lathe(Vector3.zero, new[] { new Vector2(0, 0), new Vector2(0.12f, 0), new Vector2(0.1f, 0.12f), new Vector2(0.14f, 0.3f), new Vector2(0.18f, 0.38f), new Vector2(0.17f, 0.4f), new Vector2(0.13f, 0.39f), new Vector2(0.09f, 0.25f), new Vector2(0, 0.24f) }, porcelain, 22);
                mb.Push(new Vector3(0, 0.405f, 0.02f));
                mb.Lathe(Vector3.zero, new[] { new Vector2(0.12f, 0), new Vector2(0.185f, 0.0f), new Vector2(0.185f, 0.02f), new Vector2(0.12f, 0.02f) }, MatLib.Solid("seat_wood", new Color(0.85f, 0.83f, 0.78f), 0.5f), 22);
                mb.Pop();
                mb.Bevel(new Vector3(0, 0.62f, -0.2f), new Vector3(0.44f, 0.4f, 0.18f), 0.02f, porcelain);
                mb.Bevel(new Vector3(0, 0.835f, -0.2f), new Vector3(0.46f, 0.03f, 0.2f), 0.01f, porcelain);
                mb.Box(new Vector3(0.16f, 0.76f, -0.105f), new Vector3(0.05f, 0.012f, 0.012f), chrome);
            });
            Put(g, "Pedestal sink", new Vector3(-0.5f, UF, -1.95f), 90, mb =>
            {
                mb.Lathe(Vector3.zero, new[] { new Vector2(0, 0), new Vector2(0.14f, 0), new Vector2(0.09f, 0.08f), new Vector2(0.07f, 0.4f), new Vector2(0.12f, 0.72f), new Vector2(0, 0.72f) }, porcelain, 20);
                mb.Bevel(new Vector3(0, 0.8f, 0.0f), new Vector3(0.52f, 0.16f, 0.42f), 0.04f, porcelain);
                mb.Lathe(new Vector3(0, 0.83f, 0.03f), new[] { new Vector2(0.17f, 0.05f), new Vector2(0.15f, 0.0f), new Vector2(0.0f, -0.04f) }, porcelain, 22);
                mb.Tube(new[] { new Vector3(0, 0.88f, -0.16f), new Vector3(0, 0.95f, -0.16f), new Vector3(0, 0.95f, -0.08f), new Vector3(0, 0.92f, -0.06f) }, 0.01f, chrome, 8);
                foreach (float x in new[] { -0.1f, 0.1f }) mb.Lathe(new Vector3(x, 0.88f, -0.16f), new[] { new Vector2(0.02f, 0), new Vector2(0.015f, 0.03f), new Vector2(0.025f, 0.04f), new Vector2(0, 0.045f) }, chrome, 10);
                // medicine cabinet with a mirror
                mb.Bevel(new Vector3(0, 1.55f, -0.17f), new Vector3(0.44f, 0.56f, 0.12f), 0.01f, M("int_trim"));
                mb.Box(new Vector3(0, 1.55f, -0.108f), new Vector3(0.4f, 0.52f, 0.004f), MatLib.Solid("mirror", new Color(0.8f, 0.82f, 0.84f), 0.97f, 1f));
            });
            Put(g, "Bath mat", new Vector3(0.0f, UF + 0.004f, -2.05f), 0, mb => mb.Bevel(Vector3.zero, new Vector3(0.7f, 0.008f, 0.45f), 0.004f, MatLib.Tint("mat_upholstery", new Color(1.2f, 1.5f, 1.4f), "bathmat", 0.02f)), false, false);
        }
    }
}
