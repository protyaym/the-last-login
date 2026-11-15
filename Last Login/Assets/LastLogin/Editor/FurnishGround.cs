using UnityEngine;

namespace LastLogin.Build
{
    public static partial class Furnish
    {
        static void Ground(Transform root)
        {
            var g = Builder.Group("Ground floor", root);
            Hall(Builder.Group("Front hall", g));
            Living(Builder.Group("Living & dining", g));
            Den(Builder.Group("Den", g));
            Kitchen(Builder.Group("Kitchen", g));
            BackHall(Builder.Group("Back hall", g));
        }

        static void FloorPrint(Transform g, string name, string print, Vector3 c, float yaw, Vector2 size)
        {
            Put(g, name, c + Vector3.up * 0.004f, yaw, mb =>
            {
                mb.Bevel(new Vector3(0, -0.002f, 0), new Vector3(size.x, 0.004f, size.y), 0.002f, MatLib.Solid("rug_edge", new Color(0.25f, 0.2f, 0.18f), 0.05f));
                // just above the edge slab's top (coplanar faces z-fought: the rug flickered)
                mb.Push(new Vector3(0, 0.0015f, 0), Quaternion.Euler(-90, 0, 0));
                Props.FitQuad(mb, M(print), Vector3.zero, size);
                mb.Pop();
            }, false, false);
        }

        // ------------------------------------------------------------------ hall

        static void Hall(Transform g)
        {
            float GF = Interior.GF;
            var walnut = M("mat_walnut");
            FloorPrint(g, "Hall runner", "print_runner", new Vector3(0.70f, GF, 1.35f), 0, new Vector2(0.62f, 2.9f));
            // console table with the family photo lying face down. World z 1.74..2.44 (clear of the
            // den arch casing at 1.675), x 1.16..1.44. Front to back on the top, nothing touching:
            // key dish z 1.76..1.92, photo 1.94..2.22, lamp base 2.25..2.37 (shade 0.27 wide,
            // 3 cm off the wall, its top 13 cm under the mirror).
            var table = Put(g, "Hall table", new Vector3(1.30f, GF, 2.09f), -90, mb =>
            {
                Props.Table(mb, new Vector3(0.7f, 0.8f, 0.28f), walnut, walnut, 0.035f, true, true);
                mb.Box(new Vector3(0, 0.2f, 0), new Vector3(0.62f, 0.02f, 0.2f), walnut);
                mb.Lathe(new Vector3(-0.25f, 0.8f, 0f), new[] { new Vector2(0, 0), new Vector2(0.05f, 0), new Vector2(0.08f, 0.03f), new Vector2(0.075f, 0.032f), new Vector2(0.045f, 0.006f), new Vector2(0, 0.006f) }, MatLib.Solid("dish", new Color(0.3f, 0.45f, 0.5f), 0.7f), 18);
                mb.Push(Matrix4x4.TRS(new Vector3(0.22f, 0.8f, 0.01f), Quaternion.identity, Vector3.one * 0.78f));
                Props.TableLamp(mb, M("mat_brass"), MatLib.Tint("mat_curtain", new Color(1f, 0.93f, 0.8f), "lampshade", 0.05f), 0.52f);
                mb.Pop();
            });
            // the table's box alone: fitted round the lamp too, it stood 40 cm over the family
            // photo and hid it from the aim
            var tableBox = table.GetComponent<BoxCollider>();
            tableBox.center = new Vector3(0f, 0.4f, 0f); tableBox.size = new Vector3(0.7f, 0.8f, 0.28f);
            // Clue (Ch.1): "Someone didn't want to look at this anymore."
            Put(g, "Clue_FamilyPhoto", new Vector3(1.29f, GF + 0.8f, 2.08f), -85, mb =>
            {
                mb.Bevel(new Vector3(0, 0.009f, 0), new Vector3(0.27f, 0.018f, 0.22f), 0.004f, M("mat_mahogany"));
                mb.Push(new Vector3(0, 0.0185f, 0), Quaternion.Euler(-90, 0, 0));
                Props.FitQuad(mb, M("print_photo_back"), Vector3.zero, new Vector2(0.23f, 0.18f));
                mb.Pop();
                mb.Box(new Vector3(0, 0.03f, 0.05f), new Vector3(0.03f, 0.02f, 0.09f), M("mat_cardboard"));
            }, false);
            // mirror above the table
            Put(g, "Hall mirror", new Vector3(1.445f, GF + 1.70f, 2.09f), -90, mb =>
            {
                mb.Bevel(new Vector3(0, 0, 0.012f), new Vector3(0.48f, 0.72f, 0.024f), 0.008f, M("mat_mahogany"));
                mb.Box(new Vector3(0, 0, 0.0245f), new Vector3(0.39f, 0.63f, 0.002f), MatLib.Solid("mirror_old", new Color(0.62f, 0.62f, 0.6f), 0.93f, 1f));
            }, false);
            // no coat rack, coats (Clue_DenimJacket) or sneakers by the door: removed for good
            // hall corner by the den arch (casing at z 0.225), off both walls
            Put(g, "Umbrella stand", new Vector3(1.30f, GF, -0.15f), 0, mb =>
            {
                mb.Lathe(Vector3.zero, new[] { new Vector2(0, 0), new Vector2(0.11f, 0), new Vector2(0.12f, 0.5f), new Vector2(0.11f, 0.5f), new Vector2(0.1f, 0.02f), new Vector2(0, 0.02f) }, MatLib.Solid("stand_brass", new Color(0.45f, 0.35f, 0.18f), 0.6f, 0.8f), 20);
                mb.Tube(new[] { new Vector3(0.02f, 0.02f, 0), new Vector3(0.05f, 0.9f, 0.03f) }, 0.012f, M("mat_black"), 8);
                mb.Tube(new[] { new Vector3(0.05f, 0.9f, 0.03f), new Vector3(0.06f, 0.96f, 0.08f), new Vector3(0.03f, 0.95f, 0.1f) }, 0.01f, M("mat_walnut"), 8);
            });
        }

        // ------------------------------------------------------------------ living & dining

        static void Living(Transform g)
        {
            float GF = Interior.GF;
            var walnut = M("mat_walnut"); var mahog = M("mat_mahogany");
            FloorPrint(g, "Living room rug", "print_rug", new Vector3(-2.65f, GF, 1.55f), 0, new Vector2(1.8f, 2.6f));
            Put(g, "Sofa (dust sheet)", new Vector3(-1.88f, GF, 1.6f), -90, mb => Props.Sheet(mb, new Vector2(1.02f, 0.44f), (x, z) => SofaTop(x, z, 1.0f), 0, 21, 0.14f));
            Put(g, "Armchair (dust sheet)", new Vector3(-3.25f, GF, 2.7f), 160, mb => Props.Sheet(mb, new Vector2(0.44f, 0.42f), ArmchairTop, 0, 22, 0.1f));
            Put(g, "Coffee table", new Vector3(-2.75f, GF, 1.6f), 90, mb =>
            {
                Props.Table(mb, new Vector3(1.1f, 0.42f, 0.55f), walnut, walnut, 0.045f, true, true);
                mb.Push(new Vector3(0.25f, 0.42f, 0.05f), Quaternion.Euler(0, 12, 0));
                for (int i = 0; i < 3; i++) mb.Box(new Vector3(0, 0.012f + i * 0.022f, 0), new Vector3(0.22f - i * 0.02f, 0.02f, 0.28f - i * 0.02f), MatLib.Solid("magazine" + i, new Color(0.5f + i * 0.1f, 0.3f, 0.25f + i * 0.15f), 0.4f));
                mb.Pop();
            });
            Put(g, "Side table & lamp", new Vector3(-3.95f, GF, 2.9f), 0, mb =>
            {
                Props.Table(mb, new Vector3(0.45f, 0.6f, 0.45f), mahog, mahog, 0.035f, true, true);
                mb.Push(new Vector3(0, 0.6f, 0)); Props.TableLamp(mb, M("mat_brass"), MatLib.Tint("mat_curtain", new Color(1f, 0.93f, 0.8f), "lampshade", 0.05f)); mb.Pop();
            });
            // mantel: clock, candlesticks, vase; painting above
            Put(g, "Mantel clock", new Vector3(Interior.CS + 0.13f, GF + 1.69f, 0.44f), 90, mb =>
            {
                mb.Bevel(new Vector3(0, 0.14f, 0), new Vector3(0.34f, 0.28f, 0.11f), 0.01f, mahog);
                mb.Push(new Vector3(0, 0.28f, 0), Quaternion.Euler(0, 0, 0));
                mb.Lathe(Vector3.zero, new[] { new Vector2(0.0f, 0), new Vector2(0.16f, 0), new Vector2(0.0f, 0.12f) }, mahog, 3);
                mb.Pop();
                mb.Cyl(new Vector3(0, 0.15f, 0.056f), 0.075f, 0.002f, M("mat_brass"), 24);
                mb.Push(new Vector3(0, 0.15f, 0.059f), Quaternion.Euler(-90, 0, 0));
                mb.Cyl(Vector3.zero, 0.066f, 0.001f, MatLib.Solid("clockface", new Color(0.92f, 0.9f, 0.82f), 0.5f), 24);
                mb.Pop();
                mb.Box(new Vector3(0.012f, 0.165f, 0.062f), new Vector3(0.004f, 0.045f, 0.002f), M("mat_black"));
                mb.Box(new Vector3(-0.02f, 0.15f, 0.062f), new Vector3(0.05f, 0.004f, 0.002f), M("mat_black"));
            }, false);
            foreach (float z in new[] { -0.2f, 1.08f })
                Put(g, "Candlestick", new Vector3(Interior.CS + 0.12f, GF + 1.69f, z), 0, mb =>
                {
                    mb.Lathe(Vector3.zero, new[] { new Vector2(0, 0), new Vector2(0.05f, 0), new Vector2(0.04f, 0.02f), new Vector2(0.012f, 0.05f), new Vector2(0.02f, 0.12f), new Vector2(0.01f, 0.2f), new Vector2(0.025f, 0.24f), new Vector2(0.012f, 0.25f), new Vector2(0, 0.25f) }, M("mat_brass"), 16);
                    mb.Cyl(new Vector3(0, 0.25f, 0), 0.011f, 0.1f, MatLib.Solid("candle", new Color(0.9f, 0.86f, 0.75f), 0.3f), 12);
                }, false);
            WallPrint(g, "Painting over the mantel", "print_painting", new Vector3(Interior.CS + 0.004f, GF + 2.18f, 0.44f), Vector3.right, new Vector2(0.84f, 0.56f), 0.06f, MatLib.Solid("gilt", new Color(0.62f, 0.48f, 0.22f), 0.55f, 0.8f));
            // dining: table under a sheet, chairs left out around it, china cabinet
            Put(g, "Dining table (dust sheet)", new Vector3(-2.97f, GF, -1.05f), 0, mb =>
            {
                Props.Sheet(mb, new Vector2(0.82f, 0.48f), (x, z) => 0.77f, 0, 31, 0.03f, 0.08f, 1.4f);
            });
            var chairWood = M("mat_mahogany");
            var seat = MatLib.Tint("mat_upholstery", new Color(0.75f, 0.45f, 0.4f), "chairseat", 0.1f);
            foreach (var (p, yaw) in new[] { (new Vector3(-3.5f, GF, -0.3f), 175f), (new Vector3(-2.5f, GF, -0.33f), 185f), (new Vector3(-3.42f, GF, -1.8f), 5f), (new Vector3(-2.47f, GF, -1.76f), -8f) })
                Put(g, "Dining chair", p, yaw, mb => Props.Chair(mb, chairWood, seat));
            Put(g, "China cabinet", new Vector3(Interior.CS + 0.22f, GF, -1.45f), 90, mb => ChinaCabinet(mb));
            // radiators and curtains
            var rad = MatLib.Tint("mat_iron", new Color(3.0f, 2.9f, 2.7f), "radiator", 0.4f);
            Put(g, "Radiator (front)", new Vector3(-2.89f, GF, Interior.FRONT - 0.12f), 180, mb => Props.Radiator(mb, 0.8f, 0.62f, rad));
            Put(g, "Radiator (rear)", new Vector3(-2.81f, GF, Interior.REARC + 0.12f), 0, mb => Props.Radiator(mb, 1.1f, 0.62f, rad));
            var drape = MatLib.Tint("mat_curtain", new Color(0.85f, 0.95f, 0.8f), "drape_liv", 0.05f);
            Put(g, "Curtains (front)", new Vector3(-2.89f, GF + 2.66f, Interior.FRONT - Props.CurtainOff), 180, mb => Props.Curtains(mb, 0.9f, 2.0f, drape, M("mat_brass"), 0.3f, 11, Props.CurtainOff), false);
            Put(g, "Curtains (side)", new Vector3(Interior.CS + Props.CurtainOff, GF + 2.66f, 2.34f), 90, mb => Props.Curtains(mb, 0.9f, 2.0f, drape, M("mat_brass"), 0.3f, 12, Props.CurtainOff), false);
            Put(g, "Curtains (rear)", new Vector3(-2.81f, GF + 2.66f, Interior.REARC + Props.CurtainOff), 0, mb => Props.Curtains(mb, 1.62f, 2.0f, drape, M("mat_brass"), 0.22f, 13, Props.CurtainOff), false);
        }

        static void ChinaCabinet(MB mb)
        {
            var wood = M("mat_mahogany");
            var glass = MatLib.Glass("cabinet_glass", new Color(0.7f, 0.75f, 0.78f, 0.12f));
            var plate = MatLib.Solid("china", new Color(0.92f, 0.9f, 0.86f), 0.8f);
            var blue = MatLib.Solid("china_blue", new Color(0.3f, 0.4f, 0.65f), 0.8f);
            float w = 1.0f, d = 0.42f;
            Props.Drawers(mb, new Vector3(w, 0.85f, d), 1, 2, wood, M("mat_brass"), 0.08f);
            // upper hutch with glass doors
            float y0 = 0.88f, h = 1.05f, d2 = 0.3f;
            mb.BoxMin(new Vector3(-w / 2, y0, -d / 2), new Vector3(w / 2, y0 + h, -d / 2 + 0.015f), wood);
            mb.BoxMin(new Vector3(-w / 2, y0, -d / 2), new Vector3(-w / 2 + 0.02f, y0 + h, -d / 2 + d2), wood);
            mb.BoxMin(new Vector3(w / 2 - 0.02f, y0, -d / 2), new Vector3(w / 2, y0 + h, -d / 2 + d2), wood);
            mb.Bevel(new Vector3(0, y0 + h + 0.03f, -d / 2 + d2 / 2 + 0.01f), new Vector3(w + 0.06f, 0.06f, d2 + 0.05f), 0.01f, wood);
            for (int s = 0; s < 3; s++)
            {
                float y = y0 + 0.02f + s * 0.34f;
                mb.BoxMin(new Vector3(-w / 2 + 0.02f, y - 0.018f, -d / 2), new Vector3(w / 2 - 0.02f, y, -d / 2 + d2), wood);
                if (s == 2) continue;
                // plates standing in a groove, cups in front
                for (int i = 0; i < 5; i++)
                {
                    mb.Push(new Vector3(-0.36f + i * 0.18f, y + 0.12f, -d / 2 + 0.06f), Quaternion.Euler(80, 0, 0));
                    mb.Cyl(Vector3.zero, 0.11f, 0.012f, i % 2 == 0 ? plate : blue, 24);
                    mb.Pop();
                }
                for (int i = 0; i < 4; i++)
                    mb.Lathe(new Vector3(-0.3f + i * 0.2f, y, -d / 2 + 0.2f), new[] { new Vector2(0, 0), new Vector2(0.03f, 0), new Vector2(0.042f, 0.07f), new Vector2(0.038f, 0.07f), new Vector2(0, 0.01f) }, plate, 14);
            }
            // glass doors with thin frames
            foreach (int sgn in new[] { -1, 1 })
            {
                float cx = sgn * w / 4;
                mb.Box(new Vector3(cx, y0 + h / 2, -d / 2 + d2), new Vector3(w / 2 - 0.02f, h - 0.02f, 0.004f), glass);
                mb.Box(new Vector3(cx, y0 + 0.02f, -d / 2 + d2), new Vector3(w / 2 - 0.02f, 0.04f, 0.02f), wood);
                mb.Box(new Vector3(cx, y0 + h - 0.02f, -d / 2 + d2), new Vector3(w / 2 - 0.02f, 0.04f, 0.02f), wood);
                mb.Box(new Vector3(cx - sgn * (w / 4 - 0.03f), y0 + h / 2, -d / 2 + d2), new Vector3(0.04f, h, 0.02f), wood);
                mb.Box(new Vector3(cx + sgn * (w / 4 - 0.03f), y0 + h / 2, -d / 2 + d2), new Vector3(0.04f, h, 0.02f), wood);
            }
        }

        // ------------------------------------------------------------------ den

        static void Den(Transform g)
        {
            float GF = Interior.GF;
            var walnut = M("mat_walnut");
            Put(g, "Console TV", new Vector3(2.25f, GF, -0.14f), 0, mb => PropsTech.ConsoleTV(mb));
            Put(g, "VHS tapes", new Vector3(2.88f, GF, -0.2f), 0, mb =>
            {
                for (int i = 0; i < 6; i++) mb.Bevel(new Vector3(0, 0.0125f + i * 0.026f, 0), new Vector3(0.19f, 0.025f, 0.105f), 0.002f, M("mat_black"));
            });
            Put(g, "Den sofa (dust sheet)", new Vector3(2.65f, GF, 2.88f), 180, mb => Props.Sheet(mb, new Vector2(1.0f, 0.43f), (x, z) => SofaTop(x, z, 1.0f), 0, 41, 0.14f));
            Put(g, "Recliner (dust sheet)", new Vector3(3.5f, GF, 1.55f), -115, mb => Props.Sheet(mb, new Vector2(0.45f, 0.45f), ArmchairTop, 0, 42, 0.12f));
            Put(g, "Den coffee table", new Vector3(2.4f, GF, 1.75f), 0, mb => Props.Table(mb, new Vector3(1.0f, 0.42f, 0.5f), walnut, walnut, 0.05f));
            Put(g, "Den bookshelf", new Vector3(Interior.GS - 0.16f, GF, 0.62f), -90, mb => Props.Bookshelf(mb, new Vector3(0.9f, 1.8f, 0.3f), 5, walnut, 51, 0.6f));
            Put(g, "Floor lamp", new Vector3(3.92f, GF, 2.95f), 0, mb =>
            {
                mb.Lathe(Vector3.zero, new[] { new Vector2(0, 0), new Vector2(0.15f, 0), new Vector2(0.14f, 0.03f), new Vector2(0.02f, 0.05f), new Vector2(0.015f, 1.45f), new Vector2(0, 1.45f) }, M("mat_brass"), 18);
                mb.Lathe(new Vector3(0, 1.3f, 0), new[] { new Vector2(0.22f, 0), new Vector2(0.14f, 0.28f) }, MatLib.Tint("mat_curtain", new Color(1f, 0.93f, 0.8f), "lampshade", 0.05f), 24, false);
                mb.Lathe(new Vector3(0, 1.3f, 0), new[] { new Vector2(0.14f, 0.28f), new Vector2(0.22f, 0) }, MatLib.Tint("mat_curtain", new Color(1f, 0.93f, 0.8f), "lampshade", 0.05f), 24, false);
            });
            var rad = MatLib.Tint("mat_iron", new Color(3.0f, 2.9f, 2.7f), "radiator", 0.4f);
            Put(g, "Radiator", new Vector3(Interior.GS - 0.12f, GF, 2.04f), -90, mb => Props.Radiator(mb, 0.7f, 0.62f, rad));
            var drape = MatLib.Tint("mat_curtain", new Color(0.8f, 0.7f, 0.55f), "drape_den", 0.05f);
            Put(g, "Curtains (front)", new Vector3(2.9f, GF + 2.66f, Interior.FRONT - Props.CurtainOff), 180, mb => Props.Curtains(mb, 0.9f, 2.0f, drape, M("mat_brass"), 0.3f, 14, Props.CurtainOff), false);
            Put(g, "Curtains (side)", new Vector3(Interior.GS - Props.CurtainOff, GF + 2.66f, 2.04f), -90, mb => Props.Curtains(mb, 0.9f, 2.0f, drape, M("mat_brass"), 0.3f, 15, Props.CurtainOff), false);
        }

        // ------------------------------------------------------------------ kitchen

        static void Kitchen(Transform g)
        {
            float GF = Interior.GF;
            var oak = M("mat_oak");
            var top = M("mat_formica");
            var brass = M("mat_brass");
            var almond = M("mat_almond");
            float R = Interior.REARK;
            // base cabinet run along the rear wall (faces +z), with the stove and sink
            void Base(Transform p, string name, Vector3 pos, float yaw, float w, bool drawers = false)
                => Put(p, name, pos, yaw, mb => BaseCabinet(mb, w, oak, top, brass, drawers));
            Base(g, "Base cabinet", new Vector3(1.4f, GF, R + 0.3f), 0, 0.6f);
            Put(g, "Stove", new Vector3(2.08f, GF, R + 0.32f), 0, mb => Stove(mb));
            Base(g, "Drawer base", new Vector3(2.69f, GF, R + 0.3f), 0, 0.42f, true);
            Put(g, "Sink base", new Vector3(3.32f, GF, R + 0.3f), 0, mb => SinkCabinet(mb, 0.84f, oak, top, brass));
            Base(g, "Corner base", new Vector3(3.99f, GF, R + 0.3f), 0, 0.5f);
            Base(g, "Base cabinet (side)", new Vector3(Interior.GS - 0.3f, GF, -2.3f), -90, 0.9f, true);
            // backsplash tile above the counter
            Put(g, "Backsplash", new Vector3(2.67f, GF, R + 0.002f), 0, mb =>
                mb.Face(M("int_tile_white"), new Vector3(0, 0, 0), Vector3.left, Vector3.up, -1.55f, 1.55f, 0.92f, 1.4f), false, false);
            // upper cabinets
            Put(g, "Upper cabinets", new Vector3(2.1f, GF + 1.48f, R + 0.17f), 0, mb => UpperCabinet(mb, 0.95f, oak, brass));
            Put(g, "Upper cabinet (corner)", new Vector3(4.02f, GF + 1.48f, R + 0.17f), 0, mb => UpperCabinet(mb, 0.44f, oak, brass));
            Put(g, "Range hood", new Vector3(2.08f, GF + 1.42f, R + 0.25f), 0, mb =>
            {
                mb.Quad(almond, new Vector3(-0.38f, 0.06f, 0.25f), new Vector3(-0.38f, 0.0f, 0.25f), new Vector3(0.38f, 0.0f, 0.25f), new Vector3(0.38f, 0.06f, 0.25f), Vector3.forward, Vector3.left);
                mb.BoxMin(new Vector3(-0.38f, 0.0f, -0.25f), new Vector3(0.38f, 0.06f, 0.25f), almond);
                mb.Box(new Vector3(0, 0.001f, 0.0f), new Vector3(0.6f, 0.002f, 0.35f), MatLib.Solid("hood_filter", new Color(0.35f, 0.35f, 0.35f), 0.5f, 0.7f));
            }, false);
            // fridge against the den wall, with the drawing and the note
            Put(g, "Fridge", new Vector3(2.42f, GF, -0.86f), 180, mb => Fridge(mb));
            var fridge = GameObject.Find("Fridge").transform;
            Put(g, "Chiro's drawing (fridge)", fridge.TransformPoint(new Vector3(-0.08f, 1.02f, 0.405f)), 180, mb =>
            {
                mb.Push(Vector3.zero, Quaternion.Euler(0, 0, 4));
                Props.Paper(mb, M("print_kid_drawing"), Vector3.zero, new Vector2(0.28f, 0.216f), 0.004f, 51);
                mb.Cyl(new Vector3(0.0f, 0.095f, 0.0f), 0.012f, 0.008f, MatLib.Solid("magnet_red", new Color(0.8f, 0.1f, 0.1f), 0.5f), 12);
                mb.Pop();
            }, false);
            Put(g, "Fridge note", fridge.TransformPoint(new Vector3(0.14f, 1.5f, 0.405f)), 180, mb =>
            {
                Props.Paper(mb, M("print_fridge_note"), Vector3.zero, new Vector2(0.15f, 0.105f), 0.003f, 52);
                mb.Cyl(new Vector3(0.0f, 0.042f, 0.0f), 0.01f, 0.008f, MatLib.Solid("magnet_yellow", new Color(0.9f, 0.75f, 0.1f), 0.5f), 12);
            }, false);
            // wall calendar (stopped at July 1992, MOVERS on the 21st) and the clock
            WallPrint(g, "Kitchen calendar", "print_cal_kitchen", new Vector3(1.55f, GF + 1.5f, -0.504f), Vector3.back, new Vector2(0.30f, 0.46f), paper: true, seed: 53);
            Put(g, "Kitchen clock", new Vector3(1.55f, GF + 2.2f, -0.5f), 180, mb =>
            {
                mb.Lathe(Vector3.zero, new[] { new Vector2(0, 0), new Vector2(0.13f, 0), new Vector2(0.135f, 0.03f), new Vector2(0.12f, 0.035f), new Vector2(0, 0.035f) }, MatLib.Solid("clock_rim", new Color(0.8f, 0.2f, 0.15f), 0.6f), 32);
            }, false);
            var clock = GameObject.Find("Kitchen clock").transform;
            Put(g, "Kitchen clock face", clock.position + Vector3.back * 0.036f, 180, mb =>
            {
                Props.FitQuad(mb, M("print_clock"), Vector3.zero, new Vector2(0.24f, 0.24f));
                // hands stopped at 11:08
                mb.Push(new Vector3(0, 0, 0.004f), Quaternion.Euler(0, 0, 30f));
                mb.Box(new Vector3(0, 0.035f, 0), new Vector3(0.008f, 0.07f, 0.002f), M("mat_black"));
                mb.Pop();
                mb.Push(new Vector3(0, 0, 0.005f), Quaternion.Euler(0, 0, -48f));
                mb.Box(new Vector3(0, 0.05f, 0), new Vector3(0.005f, 0.1f, 0.002f), M("mat_black"));
                mb.Pop();
            }, false);
            // wall phone by the arch
            Put(g, "Wall phone", new Vector3(1.052f, GF + 1.45f, -1.86f), 90, mb => WallPhone(mb), false);
            // counter things
            Put(g, "Canisters", new Vector3(1.28f, GF + 0.92f, R + 0.16f), 0, mb =>
            {
                var c = MatLib.Solid("canister", new Color(0.85f, 0.8f, 0.7f), 0.6f);
                var lid = M("mat_oak");
                for (int i = 0; i < 3; i++)
                {
                    float r = 0.06f - i * 0.01f, h = 0.22f - i * 0.04f;
                    mb.Cyl(new Vector3(i * 0.13f, 0, 0), r, h, c, 18);
                    mb.Cyl(new Vector3(i * 0.13f, h, 0), r + 0.004f, 0.02f, lid, 18);
                }
            });
            Put(g, "Toaster", new Vector3(2.66f, GF + 0.92f, R + 0.2f), 5, mb =>
            {
                mb.Bevel(new Vector3(0, 0.1f, 0), new Vector3(0.26f, 0.2f, 0.16f), 0.04f, MatLib.Solid("chrome", new Color(0.85f, 0.85f, 0.88f), 0.92f, 1f));
                mb.Box(new Vector3(-0.05f, 0.2f, 0), new Vector3(0.12f, 0.004f, 0.03f), M("mat_black"));
                mb.Box(new Vector3(0.05f, 0.2f, 0), new Vector3(0.12f, 0.004f, 0.03f), M("mat_black"));
            });
            Put(g, "Dish rack", new Vector3(3.83f, GF + 0.92f, R + 0.25f), -10, mb =>
            {
                var w = MatLib.Solid("rack_white", new Color(0.9f, 0.9f, 0.88f), 0.5f);
                mb.Box(new Vector3(0, 0.01f, 0), new Vector3(0.36f, 0.02f, 0.28f), w);
                for (int i = 0; i < 7; i++) mb.Box(new Vector3(-0.15f + i * 0.05f, 0.06f, 0), new Vector3(0.004f, 0.1f, 0.26f), w);
                for (int i = 0; i < 3; i++)
                {
                    mb.Push(new Vector3(-0.1f + i * 0.05f, 0.11f, 0), Quaternion.Euler(0, 0, 90));
                    mb.Cyl(Vector3.zero, 0.1f, 0.01f, MatLib.Solid("china", new Color(0.92f, 0.9f, 0.86f), 0.8f), 20);
                    mb.Pop();
                }
            });
            Put(g, "Kettle", new Vector3(1.9f, GF + 0.93f, R + 0.18f), 30, mb =>
            {
                var m = MatLib.Solid("kettle_red", new Color(0.65f, 0.12f, 0.1f), 0.7f);
                mb.Lathe(Vector3.zero, new[] { new Vector2(0, 0), new Vector2(0.09f, 0), new Vector2(0.1f, 0.06f), new Vector2(0.08f, 0.14f), new Vector2(0.03f, 0.17f), new Vector2(0, 0.17f) }, m, 20);
                mb.Tube(new[] { new Vector3(-0.06f, 0.14f, 0), new Vector3(0, 0.24f, 0), new Vector3(0.06f, 0.14f, 0) }, 0.01f, M("mat_black"), 6);
                mb.Tube(new[] { new Vector3(0.08f, 0.06f, 0), new Vector3(0.14f, 0.12f, 0), new Vector3(0.16f, 0.15f, 0) }, 0.012f, m, 8);
            }, false);
            var cafe = MatLib.Tint("mat_curtain", new Color(1.1f, 1.05f, 0.9f), "cafe", 0.05f);
            Put(g, "Cafe curtain (sink)", new Vector3(3.32f, GF + 2.0f, R + 0.07f), 0, mb => Props.Curtains(mb, 0.78f, 0.35f, cafe, M("mat_brass"), 0.5f, 16), false);
            Put(g, "Cafe curtain (nook)", new Vector3(1.15f, GF + 2.25f, R + 0.07f), 0, mb => Props.Curtains(mb, 0.82f, 0.6f, cafe, M("mat_brass"), 0.4f, 17), false);
            // breakfast nook: round table, two chairs, the newspaper
            Put(g, "Nook table", new Vector3(0.6f, GF, -2.7f), 0, mb => Props.RoundTable(mb, 0.42f, 0.74f, M("mat_oak"), M("int_trim")));
            Put(g, "Nook chair", new Vector3(0.62f, GF, -2.1f), 175, mb => Props.Chair(mb, M("int_trim"), MatLib.Tint("mat_upholstery", new Color(1.2f, 1.1f, 0.8f), "nookseat", 0.1f)));
            Put(g, "Nook chair 2", new Vector3(0.95f, GF, -3.0f), -60, mb => Props.Chair(mb, M("int_trim"), MatLib.Tint("mat_upholstery", new Color(1.2f, 1.1f, 0.8f), "nookseat", 0.1f)));
            Put(g, "Newspaper (LOCAL TEEN STILL MISSING)", new Vector3(0.55f, GF + 0.745f, -2.68f), 160, mb =>
            {
                mb.Push(Vector3.zero, Quaternion.Euler(-90, 0, 0));
                Props.Paper(mb, M("print_newspaper"), Vector3.zero, new Vector2(0.38f, 0.5f), 0.003f, 54);
                mb.Pop();
            }, false);
            Put(g, "Coffee mug", new Vector3(0.78f, GF + 0.74f, -2.52f), 40, mb => Props.Mug(mb, MatLib.Solid("mug_white", new Color(0.9f, 0.88f, 0.84f), 0.7f)), false);
        }

        static void BaseCabinet(MB mb, float w, Material wood, Material top, Material brass, bool drawers)
        {
            float d = 0.6f, h = 0.87f;
            mb.BoxMin(new Vector3(-w / 2, 0.1f, -d / 2), new Vector3(w / 2, h, d / 2 - 0.02f), wood);
            mb.BoxMin(new Vector3(-w / 2, 0, -d / 2), new Vector3(w / 2, 0.1f, d / 2 - 0.08f), MatLib.Solid("toekick", new Color(0.1f, 0.08f, 0.07f), 0.1f));
            mb.Bevel(new Vector3(0, h + 0.017f, 0.01f), new Vector3(w, 0.034f, d + 0.02f), 0.006f, top);
            if (drawers)
            {
                for (int i = 0; i < 3; i++)
                {
                    float y = 0.12f + i * 0.245f + 0.11f;
                    Door(mb, new Vector3(0, y, d / 2 - 0.01f), new Vector2(w - 0.02f, 0.225f), wood);
                    mb.Box(new Vector3(0, y + 0.06f, d / 2 + 0.015f), new Vector3(0.12f, 0.012f, 0.012f), brass);
                }
            }
            else
            {
                Door(mb, new Vector3(0, 0.62f + 0.12f, d / 2 - 0.01f), new Vector2(w - 0.02f, 0.14f), wood);
                mb.Box(new Vector3(0, 0.78f, d / 2 + 0.015f), new Vector3(0.12f, 0.012f, 0.012f), brass);
                int n = w > 0.55f ? 2 : 1;
                for (int i = 0; i < n; i++)
                {
                    float dw = (w - 0.02f) / n, x = -w / 2 + 0.01f + dw * (i + 0.5f);
                    Door(mb, new Vector3(x, 0.35f + 0.02f, d / 2 - 0.01f), new Vector2(dw - 0.006f, 0.5f), wood);
                    mb.Box(new Vector3(x + (n == 2 ? (i == 0 ? dw * 0.35f : -dw * 0.35f) : dw * 0.35f), 0.55f, d / 2 + 0.015f), new Vector3(0.012f, 0.1f, 0.012f), brass);
                }
            }
        }

        /// Shaker-style cabinet door: flat panel with a raised frame.
        static void Door(MB mb, Vector3 c, Vector2 s, Material wood)
        {
            mb.Box(c + new Vector3(0, 0, 0.009f), new Vector3(s.x, s.y, 0.018f), wood);
            float f = Mathf.Min(0.06f, s.y * 0.25f);
            mb.Bevel(c + new Vector3(0, s.y / 2 - f / 2, 0.021f), new Vector3(s.x, f, 0.008f), 0.003f, wood);
            mb.Bevel(c + new Vector3(0, -s.y / 2 + f / 2, 0.021f), new Vector3(s.x, f, 0.008f), 0.003f, wood);
            mb.Bevel(c + new Vector3(s.x / 2 - f / 2, 0, 0.021f), new Vector3(f, s.y, 0.008f), 0.003f, wood);
            mb.Bevel(c + new Vector3(-s.x / 2 + f / 2, 0, 0.021f), new Vector3(f, s.y, 0.008f), 0.003f, wood);
        }

        static void UpperCabinet(MB mb, float w, Material wood, Material brass)
        {
            float d = 0.33f, h = 0.72f;
            mb.BoxMin(new Vector3(-w / 2, 0, -d / 2), new Vector3(w / 2, h, d / 2 - 0.02f), wood);
            int n = w > 0.55f ? 2 : 1;
            for (int i = 0; i < n; i++)
            {
                float dw = (w - 0.02f) / n, x = -w / 2 + 0.01f + dw * (i + 0.5f);
                Door(mb, new Vector3(x, h / 2, d / 2 - 0.01f), new Vector2(dw - 0.006f, h - 0.02f), wood);
                mb.Box(new Vector3(x + (n == 2 ? (i == 0 ? dw * 0.35f : -dw * 0.35f) : dw * 0.35f), 0.1f, d / 2 + 0.015f), new Vector3(0.012f, 0.1f, 0.012f), brass);
            }
            mb.Bevel(new Vector3(0, h + 0.02f, 0.01f), new Vector3(w + 0.03f, 0.04f, d + 0.02f), 0.006f, wood);
        }

        static void SinkCabinet(MB mb, float w, Material wood, Material top, Material brass)
        {
            float d = 0.6f, h = 0.87f;
            mb.BoxMin(new Vector3(-w / 2, 0.1f, -d / 2), new Vector3(w / 2, h, d / 2 - 0.02f), wood);
            mb.BoxMin(new Vector3(-w / 2, 0, -d / 2), new Vector3(w / 2, 0.1f, d / 2 - 0.08f), MatLib.Solid("toekick", new Color(0.1f, 0.08f, 0.07f), 0.1f));
            for (int i = 0; i < 2; i++)
            {
                float dw = (w - 0.02f) / 2, x = -w / 2 + 0.01f + dw * (i + 0.5f);
                Door(mb, new Vector3(x, 0.47f, d / 2 - 0.01f), new Vector2(dw - 0.006f, 0.72f), wood);
                mb.Box(new Vector3(x + (i == 0 ? dw * 0.35f : -dw * 0.35f), 0.65f, d / 2 + 0.015f), new Vector3(0.012f, 0.1f, 0.012f), brass);
            }
            // counter with two basins cut in (stainless)
            var steel = MatLib.Solid("sink_steel", new Color(0.7f, 0.7f, 0.72f), 0.75f, 1f);
            float ty = h + 0.034f;
            mb.BoxMin(new Vector3(-w / 2, h, -d / 2), new Vector3(w / 2, ty, -0.2f), top);
            mb.BoxMin(new Vector3(-w / 2, h, 0.22f), new Vector3(w / 2, ty, d / 2 + 0.02f), top);
            mb.BoxMin(new Vector3(-w / 2, h, -0.2f), new Vector3(-0.38f, ty, 0.22f), top);
            mb.BoxMin(new Vector3(0.38f, h, -0.2f), new Vector3(w / 2, ty, 0.22f), top);
            mb.BoxMin(new Vector3(-0.02f, h, -0.2f), new Vector3(0.02f, ty, 0.22f), top);
            foreach (float cx in new[] { -0.2f, 0.2f })
            {
                float x0 = cx - 0.18f, x1 = cx + 0.18f, z0 = -0.2f, z1 = 0.22f, by = h - 0.18f;
                mb.Face(steel, new Vector3(0, by, 0), Vector3.right, Vector3.forward, x0, x1, z0, z1);
                mb.Quad(steel, new Vector3(x0, ty, z0), new Vector3(x1, ty, z0), new Vector3(x1, by, z0), new Vector3(x0, by, z0), Vector3.forward, Vector3.right);
                mb.Quad(steel, new Vector3(x1, ty, z1), new Vector3(x0, ty, z1), new Vector3(x0, by, z1), new Vector3(x1, by, z1), Vector3.back, Vector3.left);
                mb.Quad(steel, new Vector3(x0, ty, z1), new Vector3(x0, ty, z0), new Vector3(x0, by, z0), new Vector3(x0, by, z1), Vector3.right, Vector3.back);
                mb.Quad(steel, new Vector3(x1, ty, z0), new Vector3(x1, ty, z1), new Vector3(x1, by, z1), new Vector3(x1, by, z0), Vector3.left, Vector3.forward);
                mb.Cyl(new Vector3(cx, by + 0.001f, 0.01f), 0.04f, 0.002f, M("mat_steel"), 16);
            }
            var chrome = MatLib.Solid("chrome", new Color(0.85f, 0.85f, 0.88f), 0.92f, 1f);
            mb.Tube(new[] { new Vector3(0, ty, -0.25f), new Vector3(0, ty + 0.25f, -0.25f), new Vector3(0, ty + 0.28f, -0.18f), new Vector3(0, ty + 0.2f, -0.08f) }, 0.012f, chrome, 10);
            foreach (float x in new[] { -0.12f, 0.12f }) mb.Lathe(new Vector3(x, ty, -0.25f), new[] { new Vector2(0.025f, 0), new Vector2(0.02f, 0.04f), new Vector2(0.032f, 0.05f), new Vector2(0, 0.055f) }, chrome, 12);
        }

        static void Stove(MB mb)
        {
            var almond = M("mat_almond");
            var blk = M("mat_black");
            var chrome = MatLib.Solid("chrome", new Color(0.85f, 0.85f, 0.88f), 0.92f, 1f);
            float w = 0.76f, d = 0.64f, h = 0.91f;
            mb.Bevel(new Vector3(0, h / 2, 0), new Vector3(w, h, d), 0.006f, almond);
            mb.Box(new Vector3(0, h + 0.001f, 0.02f), new Vector3(w - 0.02f, 0.002f, d - 0.06f), MatLib.Solid("cooktop", new Color(0.15f, 0.15f, 0.15f), 0.5f));
            foreach (var p in new[] { new Vector2(-0.18f, 0.15f), new Vector2(0.18f, 0.15f), new Vector2(-0.18f, -0.12f), new Vector2(0.18f, -0.12f) })
            {
                float r = p.y > 0 ? 0.1f : 0.08f;
                for (int k = 1; k <= 3; k++)
                {
                    var ring = new System.Collections.Generic.List<Vector3>();
                    for (int a = 0; a <= 24; a++) { float t = a / 24f * Mathf.PI * 2; ring.Add(new Vector3(p.x + Mathf.Cos(t) * r * k / 3, h + 0.012f, p.y + Mathf.Sin(t) * r * k / 3)); }
                    mb.Tube(ring, 0.005f, M("mat_iron"), 5, false);
                }
                mb.Cyl(new Vector3(p.x, h + 0.002f, p.y), r + 0.02f, 0.004f, chrome, 20);
            }
            // backguard with knobs and a clock
            mb.Bevel(new Vector3(0, h + 0.12f, -d / 2 + 0.04f), new Vector3(w, 0.24f, 0.08f), 0.01f, almond);
            for (int i = 0; i < 4; i++)
            {
                mb.Push(new Vector3(-0.27f + i * 0.18f, h + 0.12f, -d / 2 + 0.08f), Quaternion.Euler(90, 0, 0));
                mb.Cyl(Vector3.zero, 0.022f, 0.03f, blk, 14);
                mb.Pop();
            }
            mb.Box(new Vector3(0, h + 0.19f, -d / 2 + 0.081f), new Vector3(0.12f, 0.05f, 0.002f), MatLib.Solid("stove_clock", new Color(0.15f, 0.18f, 0.2f), 0.9f));
            // oven door with a window and a chrome handle
            mb.Bevel(new Vector3(0, 0.45f, d / 2 + 0.01f), new Vector3(w - 0.04f, 0.56f, 0.02f), 0.006f, almond);
            mb.Box(new Vector3(0, 0.47f, d / 2 + 0.021f), new Vector3(0.44f, 0.24f, 0.002f), MatLib.Solid("oven_window", new Color(0.06f, 0.06f, 0.06f), 0.9f));
            mb.Tube(new[] { new Vector3(-0.28f, 0.7f, d / 2 + 0.02f), new Vector3(-0.28f, 0.7f, d / 2 + 0.06f), new Vector3(0.28f, 0.7f, d / 2 + 0.06f), new Vector3(0.28f, 0.7f, d / 2 + 0.02f) }, 0.009f, chrome, 8);
            mb.Bevel(new Vector3(0, 0.08f, d / 2 + 0.01f), new Vector3(w - 0.04f, 0.12f, 0.02f), 0.006f, almond);
        }

        static void Fridge(MB mb)
        {
            var almond = M("mat_almond");
            var handle = MatLib.Solid("fridge_handle", new Color(0.75f, 0.7f, 0.6f), 0.6f);
            float w = 0.78f, d = 0.72f, h = 1.72f;
            mb.Bevel(new Vector3(0, h / 2 + 0.02f, 0), new Vector3(w, h, d), 0.03f, almond);
            mb.Box(new Vector3(0, 0.05f, d / 2 - 0.03f), new Vector3(w - 0.06f, 0.08f, 0.02f), MatLib.Solid("fridge_grille", new Color(0.2f, 0.2f, 0.2f), 0.2f));
            mb.Bevel(new Vector3(0, 1.45f, d / 2 + 0.02f), new Vector3(w - 0.01f, 0.52f, 0.04f), 0.02f, almond);
            mb.Bevel(new Vector3(0, 0.66f, d / 2 + 0.02f), new Vector3(w - 0.01f, 1.0f, 0.04f), 0.02f, almond);
            mb.Bevel(new Vector3(-w / 2 + 0.06f, 1.2f, d / 2 + 0.06f), new Vector3(0.03f, 0.3f, 0.03f), 0.01f, handle);
            mb.Bevel(new Vector3(-w / 2 + 0.06f, 0.85f, d / 2 + 0.06f), new Vector3(0.03f, 0.3f, 0.03f), 0.01f, handle);
        }

        static void WallPhone(MB mb)
        {
            var beige = M("mat_beige");
            mb.Bevel(new Vector3(0, 0, 0.03f), new Vector3(0.1f, 0.2f, 0.06f), 0.012f, beige);
            // keypad
            for (int r = 0; r < 4; r++)
                for (int c = 0; c < 3; c++)
                    mb.Box(new Vector3(-0.025f + c * 0.025f, 0.03f - r * 0.022f, 0.062f), new Vector3(0.018f, 0.014f, 0.006f), MatLib.Solid("phone_key", new Color(0.92f, 0.9f, 0.84f), 0.4f));
            // handset hanging on the side
            mb.Push(new Vector3(0.065f, 0.0f, 0.05f), Quaternion.identity);
            mb.Bevel(new Vector3(0, 0, 0), new Vector3(0.045f, 0.22f, 0.04f), 0.015f, beige);
            mb.Bevel(new Vector3(0, 0.1f, 0.02f), new Vector3(0.055f, 0.06f, 0.05f), 0.02f, beige);
            mb.Bevel(new Vector3(0, -0.1f, 0.02f), new Vector3(0.055f, 0.06f, 0.05f), 0.02f, beige);
            mb.Pop();
            // coiled cord
            var coil = new System.Collections.Generic.List<Vector3>();
            for (int i = 0; i <= 160; i++)
            {
                float t = i / 160f;
                float a = t * 40 * Mathf.PI;
                var center = Vector3.Lerp(new Vector3(0.065f, -0.13f, 0.06f), new Vector3(0.0f, -0.12f, 0.05f), t) + new Vector3(0.02f * Mathf.Sin(t * Mathf.PI), -0.45f * Mathf.Sin(t * Mathf.PI), 0.05f * Mathf.Sin(t * Mathf.PI));
                coil.Add(center + new Vector3(Mathf.Cos(a) * 0.012f, 0, Mathf.Sin(a) * 0.012f));
            }
            mb.Tube(coil, 0.0025f, beige, 5, false);
        }

        // ------------------------------------------------------------------ back hall

        static void BackHall(Transform g)
        {
            float GF = Interior.GF;
            Put(g, "Broom", new Vector3(-1.12f, GF, -1.95f), 0, mb =>
            {
                mb.Push(Vector3.zero, Quaternion.Euler(-8, 0, 6));
                mb.Cyl(new Vector3(0, 0.25f, 0), 0.012f, 1.25f, M("mat_pine"), 8);
                mb.Lathe(Vector3.zero, new[] { new Vector2(0.02f, 0.26f), new Vector2(0.09f, 0.1f), new Vector2(0.11f, 0) }, MatLib.Solid("straw", new Color(0.7f, 0.6f, 0.35f), 0.1f), 16);
                mb.Pop();
            });
        }
    }
}
