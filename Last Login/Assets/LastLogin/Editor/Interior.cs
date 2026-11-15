using System.Collections.Generic;
using UnityEngine;

namespace LastLogin.Build
{
    /// The interior the model doesn't have: three levels fitted inside the exterior shell.
    ///
    /// Coordinates are Unity metres. +z is the street side, +x is the garage side, -x the
    /// chimney side. Interior faces of the exterior walls sit 0.15 m inside the siding planes
    /// measured from the model (front 3.48, sides +-4.39, rear 3.47 / 2.18, step wall -0.05).
    ///
    ///  BASEMENT  floor -1.85   Dad's workshop (chimney side), laundry and storage.
    ///  GROUND    floor  0.625  Front hall + stair, den, living/dining with fireplace, kitchen
    ///                          with breakfast nook, back hall (back door, basement door).
    ///  UPPER     floor  3.20   Cape Cod half storey: rear shed dormer (flat 5.40 ceiling),
    ///                          front roof slope with two gable dormers. Ren's room (whole
    ///                          chimney side), parents' room, Chiro's room, bathroom, landing.
    public static class Interior
    {
        public const float GF = 0.625f, GC = 2.95f, UF = 3.20f, UC = 5.40f, BF = -1.85f, BC = 0.60f, JOIST = 0.40f;
        /// Entry hall / stairwell bounds: chimney-side face (the stair's wall side, the living and
        /// Ren partitions sit 0.05 beyond) and garage-side face (hall | den partition beyond).
        /// Widened from -0.95 / 0.95: stair 1.2 m, hall beside it 1.5 m, front strip 2.7 m.
        public const float HALLX0 = -1.25f, HALLX1 = 1.45f;
        public const float HALLFRONT = 3.15f, FRONT = 3.33f, GS = 4.24f, CS = -4.24f, REARK = -3.32f, STEP = 0.10f, REARC = -2.03f;
        public const float DORMER_REAR = -2.98f, CHEEK = 3.36f, KNEE = 2.10f, FLATZ = 1.10f;
        public const float DORMER_X0 = 2.41f, DORMER_X1 = 3.38f, DORMER_FRONT = 2.73f, DORMER_CEIL = 5.22f;
        public static float Slope(float z) => 6.5f - Mathf.Abs(z);

        public static readonly List<(string name, Vector3 pos, Vector3 look, float fov)> Views = new List<(string, Vector3, Vector3, float)>();
        public static readonly List<RoomZones.Zone> Zones = new List<RoomZones.Zone>();

        static Transform root;
        static Material M(string n) => MatLib.Get(n);

        static void Zone(string name, float y0, float y1, Vector3 spawn, float yaw, params Vector4[] rects)
        {
            var z = new RoomZones.Zone { name = name, spawn = spawn, yaw = yaw };
            foreach (var r in rects)
                z.boxes.Add(new Bounds(new Vector3((r.x + r.y) / 2, (y0 + y1) / 2, (r.z + r.w) / 2), new Vector3(r.y - r.x, y1 - y0, r.w - r.z)));
            Zones.Add(z);
        }

        static Vector4 R(float x0, float x1, float z0, float z1) => new Vector4(x0, x1, z0, z1);

        /// Opening along a wall from a to b, given world coordinates along the wall axis.
        static Opening Op(OpKind k, Vector2 a, Vector2 b, float w0, float w1, float v0, float v1)
        {
            bool alongX = Mathf.Abs(b.x - a.x) > Mathf.Abs(b.y - a.y);
            float s = alongX ? a.x : a.y;
            float u0 = Mathf.Abs(w0 - s), u1 = Mathf.Abs(w1 - s);
            return new Opening(k, Mathf.Min(u0, u1), Mathf.Max(u0, u1), v0, v1);
        }

        static Vector2 V(float x, float z) => new Vector2(x, z);

        /// Exterior wall lining: interior face from a to b with the room on the right.
        static void Ext(MB mb, Vector2 a, Vector2 b, float y0, float y1, Skin skin, Opening[] ops = null, IList<Vector2> prof = null, float thick = 0.15f)
        {
            Vector3 d = new Vector3(b.x - a.x, 0, b.y - a.y).normalized;
            Vector3 nR = Vector3.Cross(Vector3.up, d);
            Vector2 off = new Vector2(-nR.x, -nR.z) * (thick * 0.5f);
            Walls.Build(mb, a + off, b + off, y0, y1, null, skin, thick, ops, prof);
        }

        public static void Build(Transform r)
        {
            root = Builder.Group("Interior", r);
            Views.Clear(); Zones.Clear();
            Ground();
            Upper();
            Basement();
            Stairs.Build(root);
        }

        // ================================================================== GROUND

        static void Ground()
        {
            var g = Builder.Group("Ground floor", root);
            var hall = new Skin(M("int_paper_hall"));
            var den = new Skin(M("int_paneling"));
            var kit = new Skin(M("int_paint_yellow"));
            var liv = new Skin(M("int_paper_damask"));
            float y0 = GF, y1 = GC;
            var mb = new MB();

            // ---- exterior linings
            // front (z = 3.33), room on -z
            Ext(mb, V(CS, FRONT), V(HALLX0 - 0.10f, FRONT), y0, y1, liv, new[] { Win(V(CS, FRONT), V(HALLX0 - 0.10f, FRONT), -3.23f, -2.55f, 1.38f, 2.46f) });
            {
                // the model's entry (door, sidelights) is recessed to z = 3.20, so the hall's
                // front wall is deeper: its face is at HALLFRONT and the reveal holds the assembly
                var a = V(HALLX0, HALLFRONT); var b = V(HALLX1, HALLFRONT);
                // up to the model's door head (2.747) so the full-height leaf clears the soffit
                var door = Op(OpKind.Door, a, b, -0.88f, 0.88f, y0, 2.76f);
                Ext(mb, a, b, y0, y1, hall, new[] { door }, null, FRONT + 0.15f - HALLFRONT);
            }
            Ext(mb, V(HALLX1 + 0.10f, FRONT), V(GS, FRONT), y0, y1, den, new[] { Win(V(HALLX1 + 0.10f, FRONT), V(GS, FRONT), 2.56f, 3.24f, 1.38f, 2.46f) });
            // chimney side (x = -4.24), room on +x: walk +z. Fireplace opening + window.
            {
                var a = V(CS, REARC); var b = V(CS, FRONT);
                var fire = Op(OpKind.Hole, a, b, 0.06f, 0.82f, y0, 1.33f);
                Ext(mb, a, b, y0, y1, liv, new[] { fire, Win(a, b, 2.0f, 2.68f, 1.38f, 2.46f) });
            }
            // rear, living part (z = -2.03), room on +z: walk -x
            {
                var a = V(-1.35f, REARC); var b = V(CS, REARC);
                var w = Op(OpKind.Window, a, b, -3.60f, -2.02f, 1.34f, 2.53f);
                Ext(mb, a, b, y0, y1, liv, new[] { w });
            }
            // rear, back hall part: back door
            {
                var a = V(STEP, REARC); var b = V(-1.25f, REARC);
                Ext(mb, a, b, y0, y1, hall, new[] { Op(OpKind.Door, a, b, -1.15f, -0.20f, y0, 2.70f) });
            }
            // step wall (x = 0.10), kitchen nook on +x: round window
            {
                var a = V(STEP, REARK); var b = V(STEP, REARC);
                var o = Op(OpKind.Hole, a, b, -2.93f, -2.31f, 1.85f, 2.47f); o.round = true;
                Ext(mb, a, b, y0, y1, kit, new[] { o });
                var c = new Vector3(STEP + 0.001f, 2.16f, -2.62f);
                Walls.RoundSurround(mb, kit.lo, c, Vector3.right, Vector3.forward, 0.28f, 0.31f);
                // round casing and a deep round reveal
                mb.Push(c + Vector3.right * 0.004f, Quaternion.Euler(0, 0, -90));
                mb.Lathe(Vector3.zero, new[] { new Vector2(0.28f, -0.155f), new Vector2(0.28f, 0f) }, Walls.Trim, 40, false);
                mb.Lathe(Vector3.zero, new[] { new Vector2(0.28f, 0f), new Vector2(0.36f, 0f), new Vector2(0.36f, 0.018f), new Vector2(0.33f, 0.026f), new Vector2(0.28f, 0.02f) }, Walls.Trim, 40, false);
                mb.Pop();
            }
            // rear, kitchen (z = -3.32), room on +z: walk -x
            {
                var a = V(GS, REARK); var b = V(STEP, REARK);
                Ext(mb, a, b, y0, y1, kit, new[] { Win(a, b, 0.81f, 1.49f, 1.40f, 2.46f), Win(a, b, 3.0f, 3.64f, 1.97f, 2.46f) });
            }
            // garage side (x = 4.24), room on -x: walk -z
            Ext(mb, V(GS, FRONT), V(GS, -0.40f), y0, y1, den, new[] { Win(V(GS, FRONT), V(GS, -0.40f), 1.70f, 2.38f, 1.38f, 2.46f) });
            {
                var a = V(GS, -0.50f); var b = V(GS, REARK);
                Ext(mb, a, b, y0, y1, kit, new[] { Op(OpKind.Door, a, b, -1.75f, -0.65f, y0, 2.70f) });
            }

            // ---- partitions
            // hall | den, den arch
            {
                var a = V(HALLX1 + 0.05f, -0.45f); var b = V(HALLX1 + 0.05f, FRONT);
                Walls.Build(mb, a, b, y0, y1, hall, den, 0.1f, new[] { Op(OpKind.Arch, a, b, 0.30f, 1.60f, y0, 2.62f) });
            }
            // back hall | kitchen
            {
                // runs on to the den | kitchen wall's hall face (z -0.40) so the corner where the
                // widened hall steps back is closed (wall ends are open; they left a slot here)
                var a = V(1.0f, REARC); var b = V(1.0f, -0.40f);
                Walls.Build(mb, a, b, y0, y1, hall, kit, 0.1f, new[] { Op(OpKind.Arch, a, b, -1.62f, -0.78f, y0, 2.62f) });
            }
            // den | kitchen with a door; its first stretch now faces the widened hall
            {
                Walls.Build(mb, V(0.95f, -0.45f), V(HALLX1 + 0.10f, -0.45f), y0, y1, hall, kit, 0.1f);
                var a = V(HALLX1 + 0.10f, -0.45f); var b = V(GS, -0.45f);
                Walls.Build(mb, a, b, y0, y1, den, kit, 0.1f, new[] { Op(OpKind.Door, a, b, 3.12f, 3.90f, y0, 2.66f) });
            }
            // living | hall (front strip part only; the stair part is built by Stairs)
            // in line with the living | back hall wall (x -1.3)
            Walls.Build(mb, V(HALLX0 - 0.05f, Stairs.ZB), V(HALLX0 - 0.05f, FRONT), y0, y1, liv, hall, 0.1f);  // the hall face beyond 3.15 hides in the entry wall
            Walls.Build(mb, V(HALLX0 - 0.05f, -0.5f), V(HALLX0 - 0.05f, Stairs.ZB), y0, y1, liv, null, 0.1f);
            // living | back hall with a wide cased opening
            {
                var a = V(-1.3f, REARC); var b = V(-1.3f, -0.5f);
                Walls.Build(mb, a, b, y0, y1, liv, hall, 0.1f, new[] { Op(OpKind.Arch, a, b, -1.85f, -0.65f, y0, 2.62f) });
            }
            // basement door wall under the stair top
            {
                var a = V(HALLX0, -0.5f); var b = V(-0.05f, -0.5f);
                Walls.Build(mb, a, b, y0, y1, new Skin(M("int_paint_white"), false), hall, 0.1f, new[] { Op(OpKind.Door, a, b, -0.88f, -0.13f, y0, 2.62f) });
            }
            // header between back hall and the breakfast nook
            {
                var a = V(0.95f, REARC); var b = V(STEP, REARC);
                Walls.Build(mb, a, b, y0, y1, kit, hall, 0.1f, new[] { Op(OpKind.Arch, a, b, 0.88f, 0.17f, y0, 2.55f) });
            }

            // ---- floors, ceilings
            var oak = M("int_oak"); var ceil = M("int_ceiling");
            void FC(Material f, float x0, float x1, float z0, float z1, bool floor = true, bool ceiling = true)
            {
                if (floor) Walls.Floor(mb, f, x0, x1, z0, z1, y0);
                if (ceiling) Walls.Ceiling(mb, ceil, x0, x1, z0, z1, y1);
            }
            FC(oak, HALLX0, HALLX1, 2.5f, HALLFRONT, true, false); // hall front strip (ceiling below)
            Walls.Ceiling(mb, ceil, -0.05f, HALLX1, 2.5f, HALLFRONT, y1);
            FC(oak, -0.05f, HALLX1, -0.40f, 2.5f);                // hall beside the stair
            FC(oak, -0.05f, 0.95f, -0.5f, -0.40f);                // ... into the back hall
            FC(oak, HALLX0, -0.05f, Stairs.ZB, 2.5f, true, false); // in front of the stair foot, over the basement stairwell
            // headroom pocket over the lower flight: the ceiling over the stair is raised to 3.35
            // from the knee line to the front wall (it meets the roof slope there), so nobody
            // coming down hits a header
            Walls.Ceiling(mb, ceil, HALLX0, -0.05f, 2.1f, HALLFRONT, 3.35f);
            var paper = M("int_paper_hall");
            mb.Face(paper, new Vector3(HALLX0, 0, 0), Vector3.forward, Vector3.up, 2.1f, HALLFRONT, y1, 3.35f);             // faces +x
            mb.Face(paper, new Vector3(-0.05f, 0, 0), Vector3.back, Vector3.up, -HALLFRONT, -2.1f, y1, 3.35f);              // faces -x
            mb.Face(paper, new Vector3(0, 0, HALLFRONT), Vector3.right, Vector3.up, HALLX0, -0.05f, y1, 3.35f);            // faces -z
            FC(oak, -1.25f, 0.95f, REARC, -0.5f);                // back hall
            FC(M("int_carpet_beige"), HALLX1 + 0.10f, GS, -0.40f, FRONT); // den
            FC(M("int_lino"), 1.05f, GS, REARK, -0.50f);         // kitchen
            FC(M("int_lino"), STEP, 1.05f, REARK, REARC);        // breakfast nook
            FC(oak, CS, -1.35f, REARC, FRONT);                   // living / dining
            // thresholds where floors change
            var th = M("mat_oak");
            mb.BoxMin(new Vector3(HALLX1, y0, 0.30f), new Vector3(HALLX1 + 0.10f, y0 + 0.012f, 1.60f), th);
            mb.BoxMin(new Vector3(0.95f, y0, -1.62f), new Vector3(1.05f, y0 + 0.008f, -0.78f), th);
            mb.BoxMin(new Vector3(0.17f, y0, REARC - 0.05f), new Vector3(0.88f, y0 + 0.008f, REARC + 0.05f), th);
            mb.BoxMin(new Vector3(3.12f, y0, -0.50f), new Vector3(3.90f, y0 + 0.012f, -0.40f), th);
            // front entry: the hall floor stops at HALLFRONT, the model's sill (no back face)
            // starts at 3.207 -- fill the slot flush with the sill top, across door + sidelights
            mb.BoxMin(new Vector3(-0.88f, y0 - 0.08f, HALLFRONT - 0.01f), new Vector3(0.88f, 0.651f, 3.215f), th);

            Fireplace(mb);
            Builder.Obj(mb, "Ground shell", g, true);

            // ---- doors
            var white = M("int_trim");
            // fills the model's frame: between the mullions (x +-0.408), sill 0.651 to head 2.747,
            // in the plane of the model's old leaf
            Doors.Make(g, "Front door", new Vector3(0.408f, 0.648f, 3.27f), Vector3.left, 0.816f, 2.099f, Vector3.back, 0f, DoorStyle.FrontDoor, M("ext_door_red"), white, 0.045f);
            Doors.Make(g, "Back door", new Vector3(-0.20f, y0, REARC - 0.075f), Vector3.left, 0.95f, 2.05f, Vector3.back, 0f, DoorStyle.HalfGlass, white, white, 0.042f);
            Doors.Make(g, "Side door (kitchen)", new Vector3(GS + 0.075f, y0, -1.75f), Vector3.forward, 1.10f - 0.02f, 2.05f, Vector3.left, 0f, DoorStyle.HalfGlass, white, white, 0.042f);
            // swings into the stairwell and rests against the wall, clear of the back hall
            Doors.Make(g, "Basement door", new Vector3(-0.88f, y0, -0.5f), Vector3.right, 0.75f, 1.98f, Vector3.forward, 0.15f, DoorStyle.Plank, white, null, 0.038f, 0f, 86f);
            Doors.Make(g, "Den-kitchen door", new Vector3(3.12f, y0, -0.45f), Vector3.right, 0.78f, 2.02f, Vector3.forward, 0.85f, DoorStyle.SixPanel, white);

            Zone("Front hall", y0 - 0.1f, y1, new Vector3(0.45f, y0 + 0.02f, 2.6f), 180f, R(HALLX0, HALLX1, Stairs.ZB, HALLFRONT), R(-0.05f, HALLX1, -0.5f, Stairs.ZB));
            Zone("Living & dining room", y0 - 0.1f, y1, new Vector3(-1.9f, y0 + 0.02f, 0.3f), 200f, R(CS, -1.35f, REARC, FRONT));
            Zone("Den", y0 - 0.1f, y1, new Vector3(2.0f, y0 + 0.02f, 0.9f), 60f, R(HALLX1 + 0.10f, GS, -0.40f, FRONT));
            Zone("Kitchen", y0 - 0.1f, y1, new Vector3(1.5f, y0 + 0.02f, -1.0f), 150f, R(1.05f, GS, REARK, -0.50f), R(STEP, 1.05f, REARK, REARC));
            Zone("Back hall", y0 - 0.1f, y1, new Vector3(0.2f, y0 + 0.02f, -1.2f), 270f, R(-1.25f, 0.95f, REARC, -0.5f));

            Views.Add(("int_hall_from_door", new Vector3(0.1f, GF + 1.6f, 3.1f), new Vector3(-0.2f, GF + 1.4f, -1.5f), 70f));
            Views.Add(("int_living", new Vector3(-1.6f, GF + 1.6f, 3.0f), new Vector3(-3.6f, GF + 1.0f, -0.5f), 70f));
            Views.Add(("int_den", new Vector3(1.75f, GF + 1.6f, 0.3f), new Vector3(3.6f, GF + 1.1f, 2.6f), 70f));
            Views.Add(("int_kitchen", new Vector3(1.4f, GF + 1.6f, -0.8f), new Vector3(2.8f, GF + 1.2f, -3.2f), 70f));
            Views.Add(("int_nook", new Vector3(0.6f, GF + 1.6f, -1.2f), new Vector3(0.1f, GF + 1.5f, -2.9f), 70f));
        }

        static Opening Win(Vector2 a, Vector2 b, float g0, float g1, float gy0, float gy1)
        {
            // the model's glass extents -> rough opening
            var o = Op(OpKind.Window, a, b, g0 - 0.05f, g1 + 0.05f, gy0 - 0.05f, gy1 + 0.06f);
            return o;
        }

        static void Fireplace(MB mb)
        {
            var brick = M("ext_brick");
            var soot = MatLib.Tint("ext_brick", new Color(0.22f, 0.2f, 0.19f), "soot", 0.05f);
            var mantel = M("int_trim");
            float x = CS, z0 = 0.06f, z1 = 0.82f, yt = 1.33f;
            // firebox recess into the chimney mass
            float back = -4.66f;
            mb.BoxMin(new Vector3(back - 0.05f, GF - 0.05f, z0 - 0.05f), new Vector3(back, yt + 0.3f, z1 + 0.05f), soot);
            // splayed sides
            mb.Quad(soot, new Vector3(x - 0.15f, GF, z0), new Vector3(x - 0.15f, yt, z0), new Vector3(back, yt, z0 + 0.12f), new Vector3(back, GF, z0 + 0.12f), Vector3.forward, Vector3.left);
            mb.Quad(soot, new Vector3(back, GF, z1 - 0.12f), new Vector3(back, yt, z1 - 0.12f), new Vector3(x - 0.15f, yt, z1), new Vector3(x - 0.15f, GF, z1), Vector3.back, Vector3.right);
            mb.Quad(soot, new Vector3(x - 0.15f, yt, z0), new Vector3(x - 0.15f, yt, z1), new Vector3(back, yt + 0.12f, z1), new Vector3(back, yt + 0.12f, z0), Vector3.down, Vector3.forward);
            mb.BoxMin(new Vector3(back, GF - 0.02f, z0), new Vector3(x - 0.15f, GF, z1), soot);
            // brick surround, proud of the wall
            float fx0 = x, fx1 = x + 0.07f;
            mb.BoxMin(new Vector3(fx0, GF, z0 - 0.34f), new Vector3(fx1, 1.62f, z0), brick);
            mb.BoxMin(new Vector3(fx0, GF, z1), new Vector3(fx1, 1.62f, z1 + 0.34f), brick);
            mb.BoxMin(new Vector3(fx0, yt, z0), new Vector3(fx1, 1.62f, z1), brick);
            // brick return inside the opening
            mb.BoxMin(new Vector3(x - 0.15f, GF, z0 - 0.01f), new Vector3(fx1, yt, z0), soot);
            mb.BoxMin(new Vector3(x - 0.15f, GF, z1), new Vector3(fx1, yt, z1 + 0.01f), soot);
            // mantel shelf and pilasters
            mb.Bevel(new Vector3(x + 0.11f, 1.66f, (z0 + z1) / 2), new Vector3(0.22f, 0.06f, z1 - z0 + 1.02f), 0.01f, mantel);
            mb.Bevel(new Vector3(x + 0.09f, 1.60f, (z0 + z1) / 2), new Vector3(0.14f, 0.06f, z1 - z0 + 0.9f), 0.008f, mantel);
            foreach (float zz in new[] { z0 - 0.42f, z1 + 0.42f })
                mb.Bevel(new Vector3(x + 0.045f, (GF + 1.57f) / 2, zz), new Vector3(0.09f, 1.57f - GF, 0.12f), 0.01f, mantel);
            // hearth slab
            mb.Bevel(new Vector3(x + 0.26f, GF + 0.02f, (z0 + z1) / 2), new Vector3(0.5f, 0.04f, z1 - z0 + 0.74f), 0.008f, MatLib.Tint("ext_concrete", new Color(0.55f, 0.5f, 0.48f), "hearth", 0.3f));
            // andirons, grate and old ash
            var iron = M("mat_iron");
            foreach (float zz in new[] { z0 + 0.18f, z1 - 0.18f })
            {
                mb.Box(new Vector3(x - 0.36f, GF + 0.08f, zz), new Vector3(0.36f, 0.025f, 0.025f), iron);
                mb.Cyl(new Vector3(x - 0.2f, GF, zz), 0.012f, 0.22f, iron, 8);
                mb.Sphere(new Vector3(x - 0.2f, GF + 0.24f, zz), 0.025f, iron, 10);
            }
            mb.Box(new Vector3(x - 0.42f, GF + 0.012f, (z0 + z1) / 2), new Vector3(0.3f, 0.02f, z1 - z0 - 0.2f), MatLib.Solid("ash", new Color(0.3f, 0.29f, 0.28f), 0.05f));
            var log = MatLib.Tint("mat_lumber", new Color(0.35f, 0.3f, 0.25f), "log", 0.05f);
            mb.Push(new Vector3(x - 0.36f, GF + 0.13f, (z0 + z1) / 2), Quaternion.Euler(90, 0, 0));
            mb.Cyl(new Vector3(0, -0.24f, 0), 0.055f, 0.48f, log, 10);
            mb.Pop();
            mb.Push(new Vector3(x - 0.42f, GF + 0.2f, (z0 + z1) / 2 + 0.02f), Quaternion.Euler(90, 20, 0));
            mb.Cyl(new Vector3(0, -0.2f, 0), 0.045f, 0.4f, MatLib.Tint("mat_lumber", new Color(0.12f, 0.11f, 0.1f), "charred", 0.05f), 10);
            mb.Pop();
            // fire screen (folding, three panels of mesh)
            var mesh = MatLib.Tint("mat_iron", new Color(0.5f, 0.5f, 0.5f), "screen", 0.2f);
            for (int i = 0; i < 3; i++)
            {
                float za = z0 - 0.08f + i * (z1 - z0 + 0.16f) / 3, zb = za + (z1 - z0 + 0.16f) / 3 - 0.01f;
                float xx = x + 0.18f + (i == 1 ? 0.04f : 0f);
                mb.BoxMin(new Vector3(xx, GF + 0.04f, za), new Vector3(xx + 0.012f, GF + 0.66f, zb), mesh);
            }
        }

        // ================================================================== UPPER

        static void Upper()
        {
            var g = Builder.Group("Upper floor", root);
            var hall = new Skin(M("int_paper_hall"));
            var ren = new Skin(M("int_paint_slate"));
            var par = new Skin(M("int_paper_floral"));
            var chi = new Skin(M("int_paper_stars"));
            var bath = new Skin(M("int_tile_mint"), UF + 1.2f, M("int_paint_white"));
            var closet = new Skin(M("int_paint_white"), false);
            float y0 = UF;
            var mb = new MB();
            var ceil = M("int_ceiling");

            // profile helper for walls running along z under the front slope
            List<Vector2> ProfZ(float za, float zb)
            {
                // u measured from za toward zb
                var p = new List<Vector2>();
                float dir = Mathf.Sign(zb - za), L = Mathf.Abs(zb - za);
                for (int i = 0; i <= 40; i++)
                {
                    float u = L * i / 40f, z = za + dir * u;
                    p.Add(new Vector2(u, Mathf.Min(UC, Slope(z))));
                }
                return p;
            }

            // ---- rear dormer wall (z = -2.98), rooms on +z: walk -x
            {
                var a = V(-0.78f - 0.05f, DORMER_REAR); var b = V(-CHEEK, DORMER_REAR);
                var w = Op(OpKind.Window, a, b, -2.43f, -0.87f, 4.10f, 5.28f); w.cwA = 0.03f; w.cwTop = 0.06f; w.noCap = true;
                Ext(mb, a, b, y0, UC, ren, new[] { w });
            }
            Ext(mb, V(0.75f, DORMER_REAR), V(-0.73f, DORMER_REAR), y0, UC, bath);
            {
                var a = V(CHEEK, DORMER_REAR); var b = V(0.85f, DORMER_REAR);
                var w = Op(OpKind.Window, a, b, 0.87f, 2.43f, 4.10f, 5.28f); w.cwB = 0.03f; w.cwTop = 0.06f; w.noCap = true;
                Ext(mb, a, b, y0, UC, par, new[] { w });
            }
            // dormer cheeks, full height behind the knee line, and the triangles above the rear slopes
            Ext(mb, V(-CHEEK, DORMER_REAR), V(-CHEEK, -KNEE), y0, UC, ren);
            Ext(mb, V(CHEEK, -KNEE), V(CHEEK, DORMER_REAR), y0, UC, par);
            foreach (int s in new[] { -1, 1 })
            {
                var m = s < 0 ? ren.lo : par.lo;
                float x = s * CHEEK;
                Vector3 n = new Vector3(-s, 0, 0);
                mb.Poly(m, new[] { new Vector3(x, Slope(-KNEE), -KNEE), new Vector3(x, UC, -KNEE), new Vector3(x, UC, -FLATZ) }, n, Vector3.forward);
                // rear knee walls beyond the dormer
                if (s < 0) Ext(mb, V(-CHEEK, -KNEE), V(CS, -KNEE), y0, Slope(KNEE), ren);
                else Ext(mb, V(GS, -KNEE), V(CHEEK, -KNEE), y0, Slope(KNEE), par);
                // rear slope ceiling strip
                float xa = s < 0 ? CS : CHEEK, xb = s < 0 ? -CHEEK : GS;
                mb.Quad(ceil, new Vector3(xa, Slope(KNEE), -KNEE), new Vector3(xa, UC, -FLATZ), new Vector3(xb, UC, -FLATZ), new Vector3(xb, Slope(KNEE), -KNEE), new Vector3(0, -1, 1), Vector3.right);
            }

            // ---- gable walls
            {
                var prof = new List<Vector2> { V(0, Slope(KNEE)), V(KNEE - FLATZ, UC), V(KNEE + FLATZ, UC), V(2 * KNEE, Slope(KNEE)) };
                Ext(mb, V(CS, -KNEE), V(CS, KNEE), y0, UC, ren, null, prof);
                var a = V(GS, KNEE); var b = V(GS, -0.55f);
                var w = Op(OpKind.Window, a, b, -0.40f, 0.38f, 3.98f, 5.16f); w.noCap = true; w.cwTop = 0.06f;
                Ext(mb, a, b, y0, UC, chi, new[] { w }, new List<Vector2> { V(0, Slope(KNEE)), V(KNEE - FLATZ, UC), V(3f, UC) });
                Ext(mb, V(GS, -0.65f), V(GS, -KNEE), y0, UC, par, null, new List<Vector2> { V(0, UC), V(FLATZ - 0.65f, UC), V(KNEE - 0.65f, Slope(KNEE)) });
            }

            // ---- front knee wall (z = 2.10), rooms on -z: walk +x; gaps for the dormer nooks
            {
                float yk = Slope(KNEE);
                var a = V(CS, KNEE); var b = V(HALLX0 - 0.10f, KNEE);
                Ext(mb, a, b, y0, yk, ren, new[] { Op(OpKind.Hole, a, b, -DORMER_X1, -DORMER_X0, y0, yk) });
                // over the stairwell it drops to the ground ceiling
                Ext(mb, V(HALLX0, KNEE), V(-0.05f, KNEE), 3.35f, yk, new Skin(M("int_paper_hall"), false));
                a = V(0.85f, KNEE); b = V(GS, KNEE);
                Ext(mb, a, b, y0, yk, chi, new[] { Op(OpKind.Hole, a, b, DORMER_X0, DORMER_X1, y0, yk) });
            }
            // ---- front dormers
            foreach (int s in new[] { -1, 1 })
            {
                var skin = s < 0 ? ren : chi;
                float xa = s < 0 ? -DORMER_X1 : DORMER_X0, xb = s < 0 ? -DORMER_X0 : DORMER_X1;
                Ext(mb, V(xa, KNEE), V(xa, DORMER_FRONT), y0, DORMER_CEIL, skin);        // cheek facing +x
                Ext(mb, V(xb, DORMER_FRONT), V(xb, KNEE), y0, DORMER_CEIL, skin);        // cheek facing -x
                var a = V(xa, DORMER_FRONT); var b = V(xb, DORMER_FRONT);
                float g0 = s < 0 ? -3.24f : 2.55f, g1 = s < 0 ? -2.55f : 3.24f;
                var w = Op(OpKind.Window, a, b, g0 - 0.05f, g1 + 0.05f, 4.06f, 5.16f); w.noCap = true; w.cwTop = 0.05f; w.cwA = w.cwB = 0.055f;
                Ext(mb, a, b, y0, DORMER_CEIL, skin, new[] { w });
                float zs = 6.5f - DORMER_CEIL;
                mb.Poly(skin.lo, new[] { new Vector3(xa, DORMER_CEIL, zs), new Vector3(xa, Slope(KNEE), KNEE), new Vector3(xa, DORMER_CEIL, KNEE) }, Vector3.right, Vector3.forward);
                mb.Poly(skin.lo, new[] { new Vector3(xb, DORMER_CEIL, zs), new Vector3(xb, Slope(KNEE), KNEE), new Vector3(xb, DORMER_CEIL, KNEE) }, Vector3.left, Vector3.forward);
                Walls.Ceiling(mb, ceil, xa, xb, zs, DORMER_FRONT, DORMER_CEIL);
            }
            // ---- ceilings: flat + front slope (with dormer holes)
            Walls.Ceiling(mb, ceil, -CHEEK, CHEEK, DORMER_REAR, FLATZ, UC);
            Walls.Ceiling(mb, ceil, CS, -CHEEK, -FLATZ, FLATZ, UC);
            Walls.Ceiling(mb, ceil, CHEEK, GS, -FLATZ, FLATZ, UC);
            {
                Vector3 n = new Vector3(0, -1, -1);
                float zs = 6.5f - DORMER_CEIL;
                void SlopeStrip(float xa, float xb, float za, float zb) =>
                    mb.Quad(ceil, new Vector3(xa, Slope(za), za), new Vector3(xa, Slope(zb), zb), new Vector3(xb, Slope(zb), zb), new Vector3(xb, Slope(za), za), n, Vector3.right);
                SlopeStrip(CS, GS, FLATZ, zs);
                SlopeStrip(CS, -DORMER_X1, zs, KNEE);
                SlopeStrip(-DORMER_X0, DORMER_X0, zs, KNEE);
                SlopeStrip(DORMER_X1, GS, zs, KNEE);
            }

            // ---- partitions
            List<Vector2> P(float za, float zb) => ProfZ(za, zb);
            // Ren | landing (door) and Ren | stairwell
            {
                var a = V(HALLX0 - 0.05f, -1.5f); var b = V(HALLX0 - 0.05f, -0.5f);
                Walls.Build(mb, a, b, y0, UC, ren, hall, 0.1f, new[] { Op(OpKind.Door, a, b, -1.42f, -0.62f, y0, y0 + 2.02f) });
                a = V(HALLX0 - 0.05f, -0.5f); b = V(HALLX0 - 0.05f, KNEE);
                Walls.Build(mb, a, b, GC, UC, ren, new Skin(M("int_paper_hall"), false), 0.1f, null, P(-0.5f, KNEE), false, y0, GC);
            }
            Walls.Build(mb, V(-0.78f, DORMER_REAR), V(-0.78f, -1.55f), y0, UC, ren, bath, 0.1f);
            Walls.Build(mb, V(HALLX0 - 0.10f, -1.5f), V(-0.73f, -1.5f), y0, UC, hall, ren, 0.1f);
            {
                var a = V(-0.73f, -1.5f); var b = V(0.75f, -1.5f);
                Walls.Build(mb, a, b, y0, UC, hall, bath, 0.1f, new[] { Op(OpKind.Door, a, b, -0.36f, 0.36f, y0, y0 + 2.0f) });
            }
            // garage-side partition x = 0.80: bath | parents, landing | parents, walkway | Chiro, closet | Chiro
            Walls.Build(mb, V(0.80f, DORMER_REAR), V(0.80f, -1.55f), y0, UC, bath, par, 0.1f);
            {
                var a = V(0.80f, -1.55f); var b = V(0.80f, -0.60f);
                Walls.Build(mb, a, b, y0, UC, hall, par, 0.1f, new[] { Op(OpKind.Door, a, b, -1.42f, -0.64f, y0, y0 + 2.02f) });
                a = V(0.80f, -0.60f); b = V(0.80f, 1.30f);
                Walls.Build(mb, a, b, y0, UC, hall, chi, 0.1f, new[] { Op(OpKind.Door, a, b, 0.10f, 0.88f, y0, y0 + 2.02f) }, P(-0.60f, 1.30f));
                Walls.Build(mb, V(0.80f, 1.30f), V(0.80f, KNEE), y0, UC, closet, chi, 0.1f, null, P(1.30f, KNEE));
            }
            Walls.Build(mb, V(0.85f, -0.6f), V(GS, -0.6f), y0, UC, chi, par, 0.1f);
            Walls.Build(mb, V(-0.05f, 1.30f), V(0.75f, 1.30f), y0, Slope(1.30f), closet, hall, 0.1f);
            Walls.Build(mb, V(-0.05f, KNEE), V(-0.05f, 1.30f), GC, UC, closet, new Skin(M("int_paper_hall"), false), 0.1f, null, P(KNEE, 1.30f));

            // ---- floors
            var oak = M("int_oak");
            Walls.Floor(mb, oak, HALLX0, 0.75f, -1.45f, -0.5f, y0);
            Walls.Floor(mb, oak, -0.05f, 0.75f, -0.5f, 1.25f, y0);
            Walls.Floor(mb, M("int_hextile"), -0.73f, 0.75f, DORMER_REAR, -1.55f, y0);
            var blue = M("int_carpet_blue");
            Walls.Floor(mb, blue, -CHEEK, HALLX0 - 0.10f, DORMER_REAR, KNEE, y0);
            Walls.Floor(mb, blue, CS, -CHEEK, -KNEE, KNEE, y0);
            Walls.Floor(mb, blue, HALLX0 - 0.10f, -0.83f, DORMER_REAR, -1.55f, y0);
            Walls.Floor(mb, blue, -DORMER_X1, -DORMER_X0, KNEE, DORMER_FRONT, y0);
            var beige = M("int_carpet_beige");
            Walls.Floor(mb, beige, 0.85f, CHEEK, DORMER_REAR, -0.65f, y0);
            Walls.Floor(mb, beige, CHEEK, GS, -KNEE, -0.65f, y0);
            var rose = M("int_carpet_rose");
            Walls.Floor(mb, rose, 0.85f, GS, -0.55f, KNEE, y0);
            Walls.Floor(mb, rose, DORMER_X0, DORMER_X1, KNEE, DORMER_FRONT, y0);
            Walls.Floor(mb, M("mat_plywood"), -0.05f, 0.75f, 1.35f, KNEE, y0);
            // stairwell floor edge fascia (faces the stair)
            mb.BoxMin(new Vector3(-0.07f, GC, -0.5f), new Vector3(-0.05f, y0 + 0.01f, 1.30f), Walls.Trim);
            // thresholds
            var th = M("mat_oak");
            mb.BoxMin(new Vector3(HALLX0 - 0.10f, y0, -1.42f), new Vector3(HALLX0, y0 + 0.012f, -0.62f), th);
            mb.BoxMin(new Vector3(0.75f, y0, -1.42f), new Vector3(0.85f, y0 + 0.012f, -0.64f), th);
            mb.BoxMin(new Vector3(0.75f, y0, 0.10f), new Vector3(0.85f, y0 + 0.012f, 0.88f), th);
            mb.BoxMin(new Vector3(-0.36f, y0, -1.55f), new Vector3(0.36f, y0 + 0.012f, -1.45f), MatLib.Tint("ext_concrete", new Color(0.9f, 0.9f, 0.88f), "marble", 0.6f));

            Builder.Obj(mb, "Upper shell", g, true);

            var white = M("int_trim");
            // Ren's door: "His door was always closed. Now it's open. Just an inch."
            var renDoor = Doors.Make(g, "Ren's door", new Vector3(HALLX0 - 0.05f, y0, -0.62f), Vector3.back, 0.78f, 2.0f, Vector3.left, 0.06f, DoorStyle.SixPanel, white);
            // its handle is a gaze target of its own, reaching past the leaf's edge (user, 2026-11-14:
            // a look at the handle opens his door -- the tracker's error put such a look on the frame)
            renDoor.handleRadius = GuidedTour.RenHandleRadius;
            // his name on it, on the landing side (instructions P13): at her eye, swings with the door
            var plate = new MB();
            plate.Bevel(new Vector3(0.39f, 1.47f, 0.031f), new Vector3(0.26f, 0.11f, 0.012f), 0.003f, MatLib.Get("mat_pine"));
            Props.FitQuad(plate, MatLib.Get("print_ren_placard"), new Vector3(0.39f, 1.47f, 0.0375f), new Vector2(0.245f, 0.097f));
            var placard = Builder.Obj(plate, "Ren's door placard", renDoor.transform, false, true);
            UnityEditor.GameObjectUtility.SetStaticEditorFlags(placard, 0);
            // his monitor's cool light leaks out of the slit and under the door (Chapter 1's guide)
            Spill.Build(g, renDoor, HALLX0, -1.408f, -1.42f, -0.62f, y0);
            Doors.Make(g, "Parents' door", new Vector3(0.80f, y0, -0.64f), Vector3.back, 0.76f, 2.0f, Vector3.right, 0.8f, DoorStyle.SixPanel, white);
            Doors.Make(g, "Chiro's door", new Vector3(0.80f, y0, 0.88f), Vector3.back, 0.76f, 2.0f, Vector3.right, 0.7f, DoorStyle.SixPanel, white);
            // small bath: a pocket door that slides into the wall toward the west; left ajar (user:
            // wide open, it filled the landing on the way to Ren's door) -- a 13 cm gap
            // its leaf off-white, a shade warmer than the white frame (user: tell them apart, a little)
            var offWhite = MatLib.Tint("int_trim", new Color(0.94f, 0.9f, 0.8f), "offwhite");
            Doors.Make(g, "Bathroom door (pocket)", new Vector3(0.36f, y0, -1.5f), Vector3.left, 0.72f, 1.98f, Vector3.forward, 0.18f, DoorStyle.SixPanel, offWhite, null, 0.036f, 0.70f);

            Zone("Landing", y0 - 0.1f, UC, new Vector3(0.35f, y0 + 0.02f, 0.9f), 180f, R(HALLX0, 0.75f, -1.45f, -0.5f), R(-0.05f, 0.75f, -0.5f, 1.25f));
            Zone("Ren's room", y0 - 0.1f, UC, new Vector3(-1.6f, y0 + 0.02f, -1.1f), 250f, R(-CHEEK, HALLX0 - 0.10f, DORMER_REAR, KNEE), R(CS, -CHEEK, -KNEE, KNEE), R(HALLX0 - 0.10f, -0.83f, DORMER_REAR, -1.55f), R(-DORMER_X1, -DORMER_X0, KNEE, DORMER_FRONT));
            Zone("Chiro's room", y0 - 0.1f, UC, new Vector3(1.3f, y0 + 0.02f, 0.5f), 90f, R(0.85f, GS, -0.55f, KNEE), R(DORMER_X0, DORMER_X1, KNEE, DORMER_FRONT));
            Zone("Parents' bedroom", y0 - 0.1f, UC, new Vector3(1.3f, y0 + 0.02f, -1.0f), 120f, R(0.85f, CHEEK, DORMER_REAR, -0.65f), R(CHEEK, GS, -KNEE, -0.65f));
            Zone("Bathroom", y0 - 0.1f, UC, new Vector3(0f, y0 + 0.02f, -1.7f), 180f, R(-0.73f, 0.75f, DORMER_REAR, -1.55f));

            Views.Add(("int_ren_door", new Vector3(-0.3f, UF + 1.6f, -0.9f), new Vector3(-2.5f, UF + 1.2f, -0.6f), 70f));
            Views.Add(("int_ren_room", new Vector3(-1.3f, UF + 1.6f, -2.5f), new Vector3(-3.5f, UF + 1.0f, 0.8f), 75f));
            Views.Add(("int_ren_desk", new Vector3(-2.6f, UF + 1.5f, 0.3f), new Vector3(-4.2f, UF + 1.0f, 0.1f), 70f));
            Views.Add(("int_chiro", new Vector3(1.1f, UF + 1.6f, -0.3f), new Vector3(3.3f, UF + 1.1f, 1.9f), 75f));
            Views.Add(("int_parents", new Vector3(1.1f, UF + 1.6f, -0.8f), new Vector3(3.0f, UF + 1.0f, -2.8f), 75f));
            Views.Add(("int_bath", new Vector3(0.1f, UF + 1.6f, -1.45f), new Vector3(-0.2f, UF + 0.8f, -2.9f), 80f));
            Views.Add(("int_landing", new Vector3(0.4f, UF + 1.6f, 1.1f), new Vector3(-0.2f, UF + 0.9f, -1.4f), 75f));
        }

        // ================================================================== BASEMENT

        static void Basement()
        {
            var g = Builder.Group("Basement", root);
            var cmu = new Skin(M("int_cmu"), false);
            var ply = new Skin(M("mat_plywood"), false);
            var paint = new Skin(M("int_paint_white"), false);
            float y0 = BF, y1 = BC;
            var mb = new MB();
            Opening BW(Vector2 a, Vector2 b, float w0, float w1) { var o = Op(OpKind.Hole, a, b, w0, w1, 0.26f, 0.59f); return o; }

            Ext(mb, V(CS, FRONT), V(GS, FRONT), y0, y1, cmu, new[] { BW(V(CS, FRONT), V(GS, FRONT), -3.11f, -2.62f) }, null, 0.25f);
            Ext(mb, V(CS, REARC), V(CS, FRONT), y0, y1, cmu, null, null, 0.25f);
            Ext(mb, V(STEP, REARC), V(CS, REARC), y0, y1, cmu, null, null, 0.25f);
            Ext(mb, V(STEP, REARK), V(STEP, REARC), y0, y1, cmu, null, null, 0.25f);
            Ext(mb, V(GS, REARK), V(STEP, REARK), y0, y1, cmu, new[] { BW(V(GS, REARK), V(STEP, REARK), 3.06f, 3.56f) }, null, 0.25f);
            Ext(mb, V(GS, FRONT), V(GS, REARK), y0, y1, cmu, new[] { BW(V(GS, FRONT), V(GS, REARK), 1.78f, 2.28f) }, null, 0.25f);
            // stair enclosure: framed walls under the main stair (plywood on the basement side)
            // tops 1 cm under the ground floor: capped at GF they z-fought with the hall floor
            Walls.Build(mb, V(-1.0f, -0.5f), V(-1.0f, 2.5f), y0, GF - 0.01f, ply, paint, 0.1f, null, null, true);
            Walls.Build(mb, V(-0.05f, 2.5f), V(-0.05f, -0.5f), y0, GF - 0.01f, ply, paint, 0.1f, null, null, true);
            Walls.Build(mb, V(-1.0f, -0.55f), V(-0.05f, -0.55f), y0, GF - 0.01f, paint, ply, 0.1f, null, null, true);

            // floor
            var conc = MatLib.Tint("ext_concrete", new Color(0.72f, 0.70f, 0.68f), "basementfloor", 0.18f);
            Walls.Floor(mb, conc, CS, GS, REARC, FRONT, y0);
            Walls.Floor(mb, conc, STEP, GS, REARK, REARC, y0);
            // floor drain
            mb.Cyl(new Vector3(1.8f, y0, -1.2f), 0.09f, 0.004f, M("mat_iron"), 16);

            // ceiling: subfloor boards on joists, a steel beam on lally columns
            var board = M("mat_plywood");
            var lum = M("mat_lumber");
            void CeilRect(float x0, float x1, float z0, float z1) => Walls.Ceiling(mb, board, x0, x1, z0, z1, y1);
            CeilRect(CS, -1.05f, REARC, FRONT);
            CeilRect(-1.05f, 0.0f, REARC, -0.55f);
            CeilRect(-1.05f, 0.0f, Stairs.ZB, FRONT);
            CeilRect(0.0f, GS, REARC, FRONT);
            CeilRect(STEP, GS, REARK, REARC);
            for (float x = CS + 0.2f; x < GS - 0.1f; x += 0.406f)
            {
                if (x > -1.1f && x < 0.05f) continue;           // stair opening
                float zr = x < STEP + 0.05f ? REARC : REARK;
                if (Mathf.Abs(x - 3.31f) < 0.3f) continue;       // rear basement window
                if (Mathf.Abs(x + 2.86f) < 0.3f) continue;       // front basement window
                mb.BoxMin(new Vector3(x - 0.022f, JOIST, zr), new Vector3(x + 0.022f, y1, FRONT), lum);
            }
            // headers around the stair opening
            mb.BoxMin(new Vector3(-1.1f, JOIST, -0.6f), new Vector3(0.05f, y1, -0.5f), lum);
            // beam (I-section) and columns
            var steel = MatLib.Tint("mat_iron", new Color(0.35f, 0.33f, 0.32f), "beam", 0.35f);
            foreach (var (xa, xb) in new[] { (CS, -1.05f), (0.0f, GS) })
            {
                mb.BoxMin(new Vector3(xa, JOIST - 0.012f, 0.30f), new Vector3(xb, JOIST, 0.46f), steel);
                mb.BoxMin(new Vector3(xa, JOIST - 0.20f, 0.375f), new Vector3(xb, JOIST - 0.012f, 0.385f), steel);
                mb.BoxMin(new Vector3(xa, JOIST - 0.212f, 0.30f), new Vector3(xb, JOIST - 0.20f, 0.46f), steel);
            }
            foreach (float x in new[] { -2.6f, 2.2f })
            {
                mb.Cyl(new Vector3(x, y0, 0.38f), 0.05f, JOIST - 0.212f - y0, MatLib.Tint("mat_iron", new Color(0.45f, 0.2f, 0.15f), "lally", 0.3f), 16);
                mb.BoxMin(new Vector3(x - 0.08f, JOIST - 0.225f, 0.30f), new Vector3(x + 0.08f, JOIST - 0.212f, 0.46f), steel);
                mb.BoxMin(new Vector3(x - 0.1f, y0, 0.28f), new Vector3(x + 0.1f, y0 + 0.012f, 0.48f), steel);
            }
            // chimney base with a clean-out door
            var brick = M("ext_brick");
            mb.BoxMin(new Vector3(CS, y0, -0.25f), new Vector3(CS + 0.45f, y1, 1.15f), brick);
            mb.Bevel(new Vector3(CS + 0.455f, y0 + 0.45f, 0.45f), new Vector3(0.012f, 0.25f, 0.3f), 0.003f, M("mat_iron"));

            Builder.Obj(mb, "Basement shell", g, true);
            Zone("Basement workshop", y0 - 0.1f, y1, new Vector3(-2.2f, y0 + 0.02f, 2.8f), 200f, R(CS, -1.05f, REARC, FRONT), R(-1.05f, 0f, 2.5f, FRONT), R(-1.05f, 0f, REARC, -0.55f));
            Zone("Basement laundry & storage", y0 - 0.1f, y1, new Vector3(1.0f, y0 + 0.02f, 2.6f), 150f, R(0f, GS, REARC, FRONT), R(STEP, GS, REARK, REARC));

            Views.Add(("int_basement_workshop", new Vector3(-0.6f, BF + 1.6f, 3.0f), new Vector3(-3.4f, BF + 0.9f, -0.5f), 75f));
            Views.Add(("int_basement_laundry", new Vector3(0.4f, BF + 1.6f, 3.0f), new Vector3(3.0f, BF + 0.8f, -1.5f), 75f));
        }
    }
}
