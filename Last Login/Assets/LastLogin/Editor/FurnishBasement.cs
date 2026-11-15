using System.Collections.Generic;
using UnityEngine;

namespace LastLogin.Build
{
    public static partial class Furnish
    {
        /// Dad's workshop (Chapter 7 search: the grey laptop on the top shelf, the yellow null
        /// modem cable in the box marked JUNK, the heavy battery pack under the bench), plus the
        /// laundry, furnace and storage on the other side.
        static void Basement(Transform root)
        {
            var g = Builder.Group("Basement", root);
            var ws = Builder.Group("Workshop", g);
            float BF = Interior.BF;
            var ply = M("mat_plywood");
            var lum = M("mat_lumber");
            var beige = M("mat_beige");
            var tvGlass = MatLib.Solid("tv_glass", new Color(0.04f, 0.045f, 0.05f), 0.92f);

            // ---- workbench along the front wall
            Put(ws, "Workbench", new Vector3(-2.8f, BF, 3.0f), 180, mb =>
            {
                float L = 2.4f, D = 0.64f, H = 0.9f;
                mb.Bevel(new Vector3(0, H - 0.025f, 0), new Vector3(L, 0.05f, D), 0.006f, ply);
                foreach (int sx in new[] { -1, 1 })
                    foreach (int sz in new[] { -1, 1 })
                        mb.Box(new Vector3(sx * (L / 2 - 0.06f), (H - 0.05f) / 2, sz * (D / 2 - 0.05f)), new Vector3(0.08f, H - 0.05f, 0.08f), lum);
                mb.Box(new Vector3(0, 0.18f, 0), new Vector3(L - 0.12f, 0.025f, D - 0.08f), ply);           // lower shelf
                mb.Box(new Vector3(0, H - 0.1f, D / 2 - 0.05f), new Vector3(L - 0.1f, 0.1f, 0.03f), lum);   // front apron
                // vise at the right end
                var iron = MatLib.Tint("mat_iron", new Color(1.6f, 2.2f, 2.6f), "vise", 0.4f);
                mb.Bevel(new Vector3(L / 2 - 0.2f, H + 0.06f, D / 2 - 0.08f), new Vector3(0.16f, 0.12f, 0.12f), 0.01f, iron);
                mb.Bevel(new Vector3(L / 2 - 0.2f, H + 0.06f, D / 2 + 0.02f), new Vector3(0.16f, 0.1f, 0.05f), 0.01f, iron);
                mb.Push(new Vector3(L / 2 - 0.2f, H + 0.05f, D / 2 + 0.06f), Quaternion.Euler(90, 0, 0));
                mb.Cyl(Vector3.zero, 0.012f, 0.12f, M("mat_steel"), 8);
                mb.Pop();
                mb.Tube(new[] { new Vector3(L / 2 - 0.3f, H + 0.05f, D / 2 + 0.17f), new Vector3(L / 2 - 0.1f, H + 0.05f, D / 2 + 0.17f) }, 0.007f, M("mat_steel"), 6);
            });
            Put(ws, "Pegboard", new Vector3(-2.8f, BF + 1.45f, Interior.FRONT - 0.012f), 180, mb => Pegboard(mb, 2.3f, 0.95f));
            var bench = GameObject.Find("Workbench").transform;
            Vector3 B(float lx, float lz) => bench.TransformPoint(new Vector3(lx, 0.9f, lz));
            Put(ws, "Test monitor", B(-0.75f, -0.1f), 180 + 10, mb => PropsTech.Monitor(mb, tvGlass));
            Put(ws, "Open PC case", B(-0.1f, -0.05f), 180 - 8, mb =>
            {
                var steel = M("mat_steel");
                mb.BoxMin(new Vector3(-0.21f, 0, -0.21f), new Vector3(0.21f, 0.01f, 0.21f), steel);
                mb.BoxMin(new Vector3(-0.21f, 0, -0.21f), new Vector3(0.21f, 0.15f, -0.2f), steel);
                mb.BoxMin(new Vector3(-0.21f, 0, 0.2f), new Vector3(0.21f, 0.15f, 0.21f), beige);
                mb.BoxMin(new Vector3(-0.21f, 0, -0.21f), new Vector3(-0.2f, 0.15f, 0.21f), steel);
                mb.Box(new Vector3(0.05f, 0.012f, -0.02f), new Vector3(0.3f, 0.004f, 0.3f), MatLib.Solid("pcb_green", new Color(0.08f, 0.35f, 0.18f), 0.5f));
                mb.Push(new Vector3(0.05f, 0.015f, -0.02f), Quaternion.Euler(-90, 0, 0));
                Props.FitQuad(mb, M("print_pcb"), Vector3.zero, new Vector2(0.3f, 0.3f));
                mb.Pop();
                for (int i = 0; i < 3; i++) mb.Box(new Vector3(-0.05f + i * 0.04f, 0.07f, 0.05f), new Vector3(0.004f, 0.11f, 0.2f), MatLib.Solid("pcb_green", new Color(0.08f, 0.35f, 0.18f), 0.5f));
                mb.Box(new Vector3(-0.14f, 0.06f, -0.12f), new Vector3(0.12f, 0.1f, 0.13f), steel);
            });
            Put(ws, "Oscilloscope (bench)", B(0.45f, -0.08f), 180 - 15, mb => PropsTech.Oscilloscope(mb));
            Put(ws, "Soldering station", B(0.2f, 0.18f), 180 + 20, mb =>
            {
                mb.Bevel(new Vector3(0, 0.05f, 0), new Vector3(0.16f, 0.1f, 0.13f), 0.008f, MatLib.Solid("station_blue", new Color(0.15f, 0.25f, 0.45f), 0.5f));
                mb.Cyl(new Vector3(-0.03f, 0.05f, 0.066f), 0.018f, 0.012f, M("mat_black"), 12);
                mb.Tube(new[] { new Vector3(0.1f, 0.03f, 0), new Vector3(0.16f, 0.1f, 0.05f), new Vector3(0.2f, 0.13f, 0.12f) }, 0.01f, M("mat_steel"), 6);
            });
            Put(ws, "Parts drawers", B(-1.05f, -0.15f), 180, mb =>
            {
                var m = M("mat_grey_plastic");
                mb.Bevel(new Vector3(0, 0.22f, 0), new Vector3(0.3f, 0.44f, 0.16f), 0.004f, m);
                for (int r = 0; r < 7; r++) for (int c = 0; c < 4; c++)
                        mb.Box(new Vector3(-0.105f + c * 0.07f, 0.04f + r * 0.058f, 0.081f), new Vector3(0.062f, 0.05f, 0.004f), MatLib.Solid("drawer_clear", new Color(0.55f, 0.6f, 0.62f), 0.7f));
            });
            Put(ws, "Screwdriver can", B(0.8f, -0.2f), 0, mb =>
            {
                mb.Cyl(Vector3.zero, 0.06f, 0.14f, MatLib.Solid("coffee_can", new Color(0.6f, 0.15f, 0.12f), 0.6f, 0.8f), 18);
                for (int i = 0; i < 7; i++)
                {
                    float a = i * 0.9f;
                    var p = new Vector3(Mathf.Cos(a) * 0.03f, 0.1f, Mathf.Sin(a) * 0.03f);
                    mb.Tube(new[] { p, p + new Vector3(Mathf.Cos(a) * 0.02f, 0.12f, Mathf.Sin(a) * 0.02f) }, 0.012f, i % 2 == 0 ? MatLib.Solid("handle_red", new Color(0.7f, 0.1f, 0.08f), 0.5f) : MatLib.Solid("handle_yellow", new Color(0.8f, 0.65f, 0.1f), 0.5f), 8);
                }
            });
            Put(ws, "Cable tangle", B(-0.4f, 0.2f), 30, mb => { Coil(mb, Vector3.zero, 0.09f, 4, M("mat_black"), 0.004f, 1); Coil(mb, new Vector3(0.05f, 0.01f, 0.03f), 0.07f, 3, MatLib.Solid("cable_grey", new Color(0.55f, 0.55f, 0.55f), 0.3f), 0.003f, 2); }, false);
            Put(ws, "Workshop stool", new Vector3(-2.5f, BF, 2.3f), 20, mb =>
            {
                mb.Cyl(new Vector3(0, 0.62f, 0), 0.17f, 0.04f, lum, 20);
                for (int i = 0; i < 4; i++)
                {
                    float a = i * Mathf.PI / 2 + 0.4f;
                    mb.Tube(new[] { new Vector3(Mathf.Cos(a) * 0.12f, 0.62f, Mathf.Sin(a) * 0.12f), new Vector3(Mathf.Cos(a) * 0.2f, 0, Mathf.Sin(a) * 0.2f) }, 0.018f, lum, 6);
                }
            });
            // Chapter 7: "battery pack. the heavy one. check under the bench."
            Put(ws, "Workshop_BatteryPack", B(0.55f, 0.05f) + Vector3.down * (0.9f - 0.19f), 180 + 8, mb =>
            {
                var blk = MatLib.Solid("battery_black", new Color(0.06f, 0.06f, 0.06f), 0.35f);
                mb.Bevel(new Vector3(0, 0.1f, 0), new Vector3(0.34f, 0.2f, 0.22f), 0.012f, blk);
                mb.Tube(new[] { new Vector3(-0.1f, 0.2f, 0), new Vector3(-0.08f, 0.27f, 0), new Vector3(0.08f, 0.27f, 0), new Vector3(0.1f, 0.2f, 0) }, 0.012f, M("mat_black"), 8);
                mb.Cyl(new Vector3(0.12f, 0.2f, 0.06f), 0.015f, 0.02f, MatLib.Solid("terminal_red", new Color(0.7f, 0.1f, 0.08f), 0.5f), 10);
                mb.Cyl(new Vector3(0.12f, 0.2f, -0.06f), 0.015f, 0.02f, M("mat_black"), 10);
                mb.Box(new Vector3(0, 0.12f, 0.111f), new Vector3(0.2f, 0.06f, 0.002f), MatLib.Solid("battery_label", new Color(0.8f, 0.65f, 0.1f), 0.3f));
            });
            Put(ws, "Box under bench", B(-0.6f, 0.0f) + Vector3.down * (0.9f - 0.19f), 180, mb => Props.CardBox(mb, new Vector3(0.45f, 0.28f, 0.4f)));

            // ---- steel shelving along the chimney-side wall
            Put(ws, "Shelving (rear)", new Vector3(Interior.CS + 0.21f, BF, -1.15f), 90, mb => SteelShelf(mb, 1.55f, 0.4f, 1.95f, 5));
            Put(ws, "Shelving (front)", new Vector3(Interior.CS + 0.21f, BF, 1.9f), 90, mb => SteelShelf(mb, 1.1f, 0.4f, 1.95f, 5));
            var shelfA = GameObject.Find("Shelving (rear)").transform;
            var shelfB = GameObject.Find("Shelving (front)").transform;
            float Sy(int level) => BF + 0.08f + level * (1.95f - 0.08f) / 5f;   // top surface of shelf n (0 = bottom)
            Vector3 SA(float lx, int level, float lz = 0) => new Vector3(shelfA.position.x + lz, Sy(level), shelfA.position.z - lx);
            Vector3 SB(float lx, int level, float lz = 0) => new Vector3(shelfB.position.x + lz, Sy(level), shelfB.position.z - lx);
            // monitors, towers and keyboards
            Put(ws, "Dead monitor", SA(-0.45f, 1), 90 + 5, mb => PropsTech.Monitor(mb, tvGlass, beige, 1.0f));
            Put(ws, "Dead monitor 2", SA(0.3f, 1), 90 - 8, mb => PropsTech.Monitor(mb, tvGlass, MatLib.Tint("mat_beige", new Color(0.9f, 0.9f, 0.88f), "beige2", 0.35f), 1.1f));
            Put(ws, "Tower PC", SA(-0.45f, 2), 90, mb => { mb.Bevel(new Vector3(0, 0.21f, 0), new Vector3(0.19f, 0.42f, 0.38f), 0.006f, beige); mb.Box(new Vector3(0, 0.33f, 0.192f), new Vector3(0.15f, 0.04f, 0.004f), M("mat_black")); });
            Put(ws, "Keyboards", SA(0.25f, 2), 90, mb => { for (int i = 0; i < 4; i++) { mb.Push(new Vector3(0.01f * i, i * 0.035f, 0.01f * i)); PropsTech.Keyboard(mb); mb.Pop(); } });
            Put(ws, "Box MONITORS", SA(-0.35f, 0), 90, mb => Props.CardBox(mb, new Vector3(0.5f, 0.3f, 0.36f), "label_monitors"));
            Put(ws, "Box PARTS", SA(0.35f, 0), 90 + 4, mb => Props.CardBox(mb, new Vector3(0.45f, 0.3f, 0.34f), "label_parts"));
            Put(ws, "Box (shelf)", SA(0.35f, 3), 90, mb => Props.CardBox(mb, new Vector3(0.4f, 0.26f, 0.32f)));
            Put(ws, "Cable coils", SA(-0.35f, 3), 90, mb => { Coil(mb, new Vector3(0, 0, 0), 0.12f, 6, M("mat_black"), 0.005f, 3); Coil(mb, new Vector3(0.1f, 0.03f, 0.05f), 0.1f, 5, MatLib.Solid("cable_grey", new Color(0.55f, 0.55f, 0.55f), 0.3f), 0.004f, 4); }, false);
            // Chapter 7: "laptop. dads old gray one. top shelf."
            Put(ws, "Workshop_Laptop", SA(0.0f, 5, 0.02f), 90 + 6, mb => PropsTech.Laptop(mb, 0f));
            Put(ws, "Old radio", SA(-0.45f, 5), 90, mb =>
            {
                mb.Bevel(new Vector3(0, 0.1f, 0), new Vector3(0.3f, 0.2f, 0.15f), 0.02f, M("mat_walnut"));
                mb.Box(new Vector3(-0.05f, 0.1f, 0.076f), new Vector3(0.16f, 0.12f, 0.002f), MatLib.Tint("mat_upholstery", new Color(0.8f, 0.72f, 0.55f), "radio_grille", 0.05f));
                mb.Cyl(new Vector3(0.1f, 0.1f, 0.075f), 0.02f, 0.01f, M("mat_brass"), 12);
            });
            // front shelving: modems, printers, the JUNK box on the floor in front
            Put(ws, "Dot-matrix printer", SB(0.0f, 2), 90, mb =>
            {
                mb.Bevel(new Vector3(0, 0.06f, 0), new Vector3(0.44f, 0.12f, 0.32f), 0.01f, beige);
                mb.Box(new Vector3(0, 0.125f, -0.08f), new Vector3(0.36f, 0.01f, 0.1f), MatLib.Solid("printer_lid", new Color(0.3f, 0.3f, 0.3f), 0.8f));
                for (int i = 0; i < 6; i++) mb.Box(new Vector3(0, 0.04f + i * 0.003f, -0.2f), new Vector3(0.38f, 0.002f, 0.1f), M("int_paint_white"));
            });
            Put(ws, "Modem", SB(-0.3f, 3), 90, mb =>
            {
                mb.Bevel(new Vector3(0, 0.02f, 0), new Vector3(0.18f, 0.04f, 0.25f), 0.006f, MatLib.Solid("modem_grey", new Color(0.35f, 0.35f, 0.37f), 0.5f));
                for (int i = 0; i < 6; i++) mb.Box(new Vector3(-0.06f + i * 0.024f, 0.03f, 0.126f), new Vector3(0.008f, 0.004f, 0.002f), MatLib.Solid("led_red_off", new Color(0.35f, 0.08f, 0.06f), 0.6f));
            });
            Put(ws, "Box (front shelf)", SB(0.2f, 0), 90, mb => Props.CardBox(mb, new Vector3(0.5f, 0.3f, 0.34f)));
            Put(ws, "Box (front shelf 2)", SB(0.2f, 4), 90, mb => Props.CardBox(mb, new Vector3(0.45f, 0.26f, 0.3f)));
            // Chapter 7: "null modem cable. yellow. in the box marked JUNK."
            Put(ws, "Box JUNK", new Vector3(-3.35f, BF, 1.55f), 70, mb =>
            {
                Props.CardBox(mb, new Vector3(0.5f, 0.32f, 0.38f), "label_junk", true);
                var junk = new System.Random(9);
                for (int i = 0; i < 6; i++)
                    mb.Bevel(new Vector3((float)junk.NextDouble() * 0.3f - 0.15f, 0.08f + i * 0.02f, (float)junk.NextDouble() * 0.2f - 0.1f), new Vector3(0.1f + (float)junk.NextDouble() * 0.1f, 0.03f, 0.08f), 0.005f, i % 2 == 0 ? M("mat_black") : beige);
            });
            Put(ws, "Workshop_NullModemCable", new Vector3(-3.35f, BF + 0.2f, 1.55f), 20, mb =>
            {
                var yellow = MatLib.Solid("cable_yellow", new Color(0.9f, 0.72f, 0.08f), 0.45f);
                Coil(mb, Vector3.zero, 0.09f, 4, yellow, 0.0045f, 5);
                // one end hangs over the edge of the box with its DB-25 connector
                mb.Tube(new[] { new Vector3(0.09f, 0.02f, 0), new Vector3(0.2f, 0.08f, 0.02f), new Vector3(0.27f, 0.02f, 0.03f), new Vector3(0.29f, -0.1f, 0.04f) }, 0.0045f, yellow, 6);
                mb.Push(new Vector3(0.29f, -0.13f, 0.04f));
                mb.Bevel(Vector3.zero, new Vector3(0.055f, 0.035f, 0.018f), 0.004f, MatLib.Solid("db25", new Color(0.6f, 0.6f, 0.62f), 0.7f, 0.9f));
                mb.Pop();
            }, false);

            // ---- repair desk against the rear wall
            Put(ws, "Repair desk", new Vector3(-2.9f, BF, -1.7f), 0, mb =>
            {
                Props.Table(mb, new Vector3(1.4f, 0.76f, 0.6f), M("mat_oak"), M("mat_shelf_grey"), 0.04f, false);
                mb.Box(new Vector3(0, 0.765f, 0.02f), new Vector3(0.9f, 0.004f, 0.45f), MatLib.Solid("esd_mat", new Color(0.35f, 0.45f, 0.5f), 0.2f));
            });
            var desk = GameObject.Find("Repair desk").transform;
            Put(ws, "Repair monitor", desk.TransformPoint(new Vector3(-0.3f, 0.77f, -0.05f)), 10, mb => PropsTech.Monitor(mb, tvGlass, beige, 0.9f));
            Put(ws, "Loose cards", desk.TransformPoint(new Vector3(0.25f, 0.77f, 0.05f)), -20, mb =>
            {
                var green = MatLib.Solid("pcb_green", new Color(0.08f, 0.35f, 0.18f), 0.5f);
                for (int i = 0; i < 3; i++) { mb.Push(new Vector3(i * 0.06f, i * 0.005f, i * 0.03f), Quaternion.Euler(0, i * 17, 0)); mb.Box(new Vector3(0, 0.002f, 0), new Vector3(0.25f, 0.003f, 0.1f), green); mb.Push(new Vector3(0, 0.004f, 0), Quaternion.Euler(-90, 0, 0)); Props.FitQuad(mb, M("print_pcb"), Vector3.zero, new Vector2(0.25f, 0.1f)); mb.Pop(); mb.Pop(); }
            }, false);
            Put(ws, "Desk chair (workshop)", new Vector3(-2.75f, BF, -1.15f), 190, mb => OfficeChair(mb));

            // ---- laundry, furnace, water heater, storage
            var lu = Builder.Group("Laundry & storage", g);
            var almond = M("mat_almond");
            Put(lu, "Washer", new Vector3(Interior.GS - 0.36f, BF, 0.75f), -90, mb =>
            {
                mb.Bevel(new Vector3(0, 0.45f, 0), new Vector3(0.68f, 0.9f, 0.68f), 0.02f, almond);
                mb.Bevel(new Vector3(0, 1.0f, -0.3f), new Vector3(0.68f, 0.2f, 0.08f), 0.015f, almond);
                mb.Box(new Vector3(0, 0.905f, 0.05f), new Vector3(0.55f, 0.004f, 0.5f), MatLib.Solid("lid_line", new Color(0.7f, 0.66f, 0.58f), 0.6f));
                for (int i = 0; i < 3; i++)
                {
                    mb.Push(new Vector3(-0.2f + i * 0.2f, 1.0f, -0.255f), Quaternion.Euler(90, 0, 0));
                    mb.Cyl(Vector3.zero, 0.03f, 0.03f, M("mat_black"), 14);
                    mb.Pop();
                }
            });
            Put(lu, "Dryer", new Vector3(Interior.GS - 0.36f, BF, 1.5f), -90, mb =>
            {
                mb.Bevel(new Vector3(0, 0.45f, 0), new Vector3(0.68f, 0.9f, 0.68f), 0.02f, almond);
                mb.Bevel(new Vector3(0, 1.0f, -0.3f), new Vector3(0.68f, 0.2f, 0.08f), 0.015f, almond);
                mb.Push(new Vector3(0, 0.45f, 0.34f), Quaternion.Euler(90, 0, 0));
                mb.Lathe(Vector3.zero, new[] { new Vector2(0.2f, 0), new Vector2(0.23f, 0), new Vector2(0.23f, 0.03f), new Vector2(0.2f, 0.03f) }, MatLib.Solid("chrome", new Color(0.85f, 0.85f, 0.88f), 0.92f, 1f), 28);
                mb.Cyl(new Vector3(0, 0.005f, 0), 0.2f, 0.01f, MatLib.Solid("dryer_glass", new Color(0.12f, 0.12f, 0.13f), 0.9f), 28);
                mb.Pop();
                mb.Tube(new[] { new Vector3(0, 0.3f, -0.34f), new Vector3(0, 0.3f, -0.45f), new Vector3(0, 1.8f, -0.45f), new Vector3(0, 2.1f, -0.5f) }, 0.05f, M("mat_steel"), 12);
            });
            Put(lu, "Utility sink", new Vector3(Interior.GS - 0.3f, BF, 2.3f), -90, mb =>
            {
                var tub = MatLib.Solid("tub_plastic", new Color(0.82f, 0.8f, 0.74f), 0.4f);
                mb.Bevel(new Vector3(0, 0.8f, 0), new Vector3(0.55f, 0.35f, 0.5f), 0.03f, tub);
                foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 }) mb.Box(new Vector3(sx * 0.23f, 0.31f, sz * 0.2f), new Vector3(0.03f, 0.62f, 0.03f), tub);
                mb.Tube(new[] { new Vector3(0, 0.97f, -0.24f), new Vector3(0, 1.18f, -0.24f), new Vector3(0, 1.2f, -0.12f), new Vector3(0, 1.1f, -0.08f) }, 0.012f, MatLib.Solid("chrome", new Color(0.85f, 0.85f, 0.88f), 0.92f, 1f), 8);
            });
            Put(lu, "Laundry basket", new Vector3(3.2f, BF, 1.1f), 15, mb =>
                mb.Lathe(Vector3.zero, new[] { new Vector2(0, 0), new Vector2(0.2f, 0), new Vector2(0.24f, 0.35f), new Vector2(0.22f, 0.35f), new Vector2(0.18f, 0.02f), new Vector2(0, 0.02f) }, MatLib.Solid("basket", new Color(0.8f, 0.8f, 0.75f), 0.3f), 20));
            Put(lu, "Furnace", new Vector3(1.4f, BF, -1.2f), 0, mb => Furnace(mb));
            Put(lu, "Water heater", new Vector3(3.75f, BF, -2.85f), 0, mb =>
            {
                var shell = MatLib.Solid("heater_white", new Color(0.82f, 0.82f, 0.8f), 0.5f);
                mb.Cyl(Vector3.zero, 0.26f, 1.45f, shell, 28);
                mb.Lathe(new Vector3(0, 1.45f, 0), new[] { new Vector2(0.26f, 0), new Vector2(0.2f, 0.06f), new Vector2(0, 0.07f) }, shell, 28);
                foreach (float x in new[] { -0.1f, 0.1f }) mb.Tube(new[] { new Vector3(x, 1.5f, 0), new Vector3(x, Interior.JOIST - Interior.BF - 0.05f, 0) }, 0.014f, MatLib.Solid("copper", new Color(0.72f, 0.42f, 0.26f), 0.6f, 1f), 8);
                mb.Box(new Vector3(0, 0.3f, 0.26f), new Vector3(0.12f, 0.16f, 0.03f), MatLib.Solid("heater_control", new Color(0.3f, 0.3f, 0.3f), 0.4f));
            });
            Put(lu, "Storage shelving", new Vector3(1.6f, BF, Interior.REARK + 0.22f), 0, mb => SteelShelf(mb, 1.8f, 0.4f, 1.8f, 4));
            var st = GameObject.Find("Storage shelving").transform;
            float Ly(int l) => BF + 0.08f + l * (1.8f - 0.08f) / 4f;
            Put(lu, "Box XMAS", new Vector3(st.position.x - 0.5f, Ly(0), st.position.z), 0, mb => Props.CardBox(mb, new Vector3(0.55f, 0.35f, 0.36f), "label_xmas"));
            Put(lu, "Box KITCHEN", new Vector3(st.position.x + 0.3f, Ly(0), st.position.z), 3, mb => Props.CardBox(mb, new Vector3(0.5f, 0.32f, 0.35f), "label_kitchen"));
            Put(lu, "Box CABLES", new Vector3(st.position.x - 0.4f, Ly(1), st.position.z), -2, mb => Props.CardBox(mb, new Vector3(0.5f, 0.3f, 0.34f), "label_cables"));
            Put(lu, "Paint cans", new Vector3(st.position.x + 0.45f, Ly(1), st.position.z), 0, mb =>
            {
                for (int i = 0; i < 3; i++)
                {
                    mb.Cyl(new Vector3(i * 0.19f - 0.19f, 0, 0), 0.085f, 0.19f, M("mat_steel"), 18);
                    mb.Cyl(new Vector3(i * 0.19f - 0.19f, 0.05f, 0), 0.0855f, 0.09f, MatLib.Solid("paint_label" + i, new Color(0.3f + i * 0.2f, 0.5f, 0.7f - i * 0.2f), 0.4f), 18);
                }
            });
            Put(lu, "Box (storage)", new Vector3(st.position.x, Ly(2), st.position.z), 0, mb => Props.CardBox(mb, new Vector3(0.6f, 0.34f, 0.36f)));
            Put(lu, "Box (storage 2)", new Vector3(st.position.x - 0.1f, Ly(3), st.position.z), 5, mb => Props.CardBox(mb, new Vector3(0.45f, 0.28f, 0.32f)));
            Put(lu, "Bicycle wheel", new Vector3(0.6f, BF + 0.35f, -2.9f), 20, mb =>
            {
                var rim = new List<Vector3>();
                for (int a = 0; a <= 40; a++) { float t = a / 40f * Mathf.PI * 2; rim.Add(new Vector3(Mathf.Cos(t) * 0.3f, Mathf.Sin(t) * 0.3f, 0)); }
                mb.Tube(rim, 0.02f, M("mat_black"), 8, false);
                for (int s = 0; s < 16; s++) { float t = s / 16f * Mathf.PI * 2; mb.Tube(new[] { Vector3.zero, new Vector3(Mathf.Cos(t) * 0.29f, Mathf.Sin(t) * 0.29f, 0) }, 0.0015f, M("mat_steel"), 4); }
            });
        }

        static void SteelShelf(MB mb, float L, float D, float H, int shelves)
        {
            var m = M("mat_shelf_grey");
            foreach (int sx in new[] { -1, 1 })
                foreach (int sz in new[] { -1, 1 })
                {
                    var p = new Vector3(sx * (L / 2 - 0.02f), H / 2, sz * (D / 2 - 0.02f));
                    mb.Box(p + new Vector3(0, 0, 0), new Vector3(0.035f, H, 0.004f), m);
                    mb.Box(p + new Vector3(0, 0, 0), new Vector3(0.004f, H, 0.035f), m);
                }
            for (int s = 0; s <= shelves; s++)
            {
                float y = 0.08f + s * (H - 0.08f) / shelves;
                mb.BoxMin(new Vector3(-L / 2, y - 0.004f, -D / 2), new Vector3(L / 2, y, D / 2), m);
                mb.BoxMin(new Vector3(-L / 2, y - 0.035f, D / 2 - 0.004f), new Vector3(L / 2, y, D / 2), m);
                mb.BoxMin(new Vector3(-L / 2, y - 0.035f, -D / 2), new Vector3(L / 2, y, -D / 2 + 0.004f), m);
            }
            // cross bracing at the back
            mb.Push(new Vector3(0, H / 2, -D / 2 + 0.01f), Quaternion.Euler(0, 0, Mathf.Atan2(H * 0.8f, L) * Mathf.Rad2Deg));
            mb.Box(Vector3.zero, new Vector3(Mathf.Sqrt(L * L + H * H * 0.64f), 0.02f, 0.003f), m);
            mb.Pop();
        }

        /// A loose coil of cable lying on a surface.
        static void Coil(MB mb, Vector3 c, float r, int loops, Material m, float thick, int seed)
        {
            var rng = new System.Random(seed);
            var pts = new List<Vector3>();
            float ph = (float)rng.NextDouble() * 6;
            int n = loops * 28;
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n;
                float a = t * loops * Mathf.PI * 2 + ph;
                float rr = r * (0.85f + 0.2f * Mathf.Sin(a * 0.5f + i * 0.01f));
                pts.Add(c + new Vector3(Mathf.Cos(a) * rr * 1.1f, thick + 0.004f * Mathf.Sin(a * 3) + t * thick * 2.5f, Mathf.Sin(a) * rr));
            }
            mb.Tube(pts, thick, m, 6, false);
        }

        static void Pegboard(MB mb, float w, float h)
        {
            mb.Box(new Vector3(0, 0, 0.003f), new Vector3(w, h, 0.006f), M("mat_pegboard"));
            // frame battens
            mb.Box(new Vector3(0, h / 2 - 0.02f, -0.01f), new Vector3(w, 0.04f, 0.02f), M("mat_lumber"));
            mb.Box(new Vector3(0, -h / 2 + 0.02f, -0.01f), new Vector3(w, 0.04f, 0.02f), M("mat_lumber"));
            var steel = M("mat_steel");
            var red = MatLib.Solid("handle_red", new Color(0.7f, 0.1f, 0.08f), 0.5f);
            var yel = MatLib.Solid("handle_yellow", new Color(0.8f, 0.65f, 0.1f), 0.5f);
            var wood = M("mat_oak");
            float z = 0.012f;
            // hammer
            mb.Box(new Vector3(-0.9f, 0.05f, z + 0.015f), new Vector3(0.03f, 0.32f, 0.025f), wood);
            mb.Bevel(new Vector3(-0.9f, 0.23f, z + 0.015f), new Vector3(0.12f, 0.04f, 0.03f), 0.006f, M("mat_iron"));
            // screwdrivers
            for (int i = 0; i < 5; i++)
            {
                float x = -0.7f + i * 0.06f;
                mb.Cyl(new Vector3(x, 0.05f, z + 0.02f), 0.013f, 0.1f, i % 2 == 0 ? red : yel, 10);
                mb.Cyl(new Vector3(x, -0.12f - i * 0.01f, z + 0.02f), 0.003f, 0.17f + i * 0.01f, steel, 6);
            }
            // wrenches
            for (int i = 0; i < 6; i++) mb.Bevel(new Vector3(-0.3f + i * 0.045f, 0.0f - i * 0.01f, z + 0.006f), new Vector3(0.018f, 0.15f + i * 0.02f, 0.006f), 0.003f, steel);
            // pliers
            foreach (float x in new[] { 0.05f, 0.15f })
            {
                mb.Push(new Vector3(x, 0.02f, z + 0.01f), Quaternion.Euler(0, 0, 8));
                mb.Box(new Vector3(-0.012f, -0.04f, 0), new Vector3(0.012f, 0.14f, 0.01f), red);
                mb.Box(new Vector3(0.012f, -0.04f, 0), new Vector3(0.012f, 0.14f, 0.01f), red);
                mb.Box(new Vector3(0, 0.07f, 0), new Vector3(0.02f, 0.08f, 0.012f), steel);
                mb.Pop();
            }
            // saw
            mb.Quad(steel, new Vector3(0.35f, 0.3f, z + 0.004f), new Vector3(0.35f, 0.18f, z + 0.004f), new Vector3(0.85f, 0.23f, z + 0.004f), new Vector3(0.85f, 0.27f, z + 0.004f), Vector3.forward, Vector3.left);
            mb.Bevel(new Vector3(0.3f, 0.24f, z + 0.012f), new Vector3(0.12f, 0.14f, 0.02f), 0.01f, wood);
            // coil of wire and a tape measure
            Coil(mb, new Vector3(0.55f, -0.15f, z + 0.03f), 0.1f, 5, MatLib.Solid("wire_red", new Color(0.6f, 0.08f, 0.06f), 0.4f), 0.003f, 6);
            mb.Bevel(new Vector3(0.9f, 0.05f, z + 0.025f), new Vector3(0.08f, 0.08f, 0.04f), 0.012f, yel);
        }

        static void Furnace(MB mb)
        {
            var body = MatLib.Solid("furnace_brown", new Color(0.42f, 0.33f, 0.24f), 0.35f);
            var steel = M("mat_steel");
            mb.Bevel(new Vector3(0, 0.7f, 0), new Vector3(0.6f, 1.4f, 0.75f), 0.01f, body);
            mb.Box(new Vector3(0, 0.45f, 0.376f), new Vector3(0.5f, 0.5f, 0.004f), MatLib.Solid("furnace_panel", new Color(0.36f, 0.28f, 0.2f), 0.35f));
            mb.Box(new Vector3(0, 1.05f, 0.376f), new Vector3(0.5f, 0.5f, 0.004f), MatLib.Solid("furnace_panel", new Color(0.36f, 0.28f, 0.2f), 0.35f));
            mb.Box(new Vector3(0, 0.3f, 0.379f), new Vector3(0.14f, 0.06f, 0.004f), MatLib.Solid("furnace_grille", new Color(0.1f, 0.1f, 0.1f), 0.2f));
            // plenum up to the joists and trunk ducts running along the ceiling
            float top = Interior.JOIST - Interior.BF;
            mb.BoxMin(new Vector3(-0.3f, 1.4f, -0.37f), new Vector3(0.3f, top, 0.37f), steel);
            mb.BoxMin(new Vector3(-2.4f, top - 0.2f, -0.12f), new Vector3(-0.3f, top, 0.12f), steel);
            mb.BoxMin(new Vector3(0.3f, top - 0.2f, -0.12f), new Vector3(2.4f, top, 0.12f), steel);
            // flue pipe to the chimney (runs toward -x, over the stair enclosure)
            mb.Tube(new[] { new Vector3(0.0f, 1.4f, -0.25f), new Vector3(0.0f, top - 0.3f, -0.25f), new Vector3(0.0f, top - 0.25f, -0.32f), new Vector3(0.0f, top, -0.32f) }, 0.075f, MatLib.Tint("mat_steel", new Color(0.6f, 0.58f, 0.55f), "flue", 0.3f), 14);
        }
    }
}
