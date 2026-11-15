using UnityEngine;

namespace LastLogin.Build
{
    public enum DoorStyle { SixPanel, HalfGlass, Plank, FrontDoor }

    /// Working door leaves: a pivot at the hinge with the runtime Door component.
    public static class Doors
    {
        /// hinge: bottom of the hinge edge, on the wall centre line. along: unit vector from the
        /// hinge toward the latch, along the wall. swingInto: which side the door opens toward.
        public static Door Make(Transform parent, string name, Vector3 hinge, Vector3 along, float width, float height,
                                Vector3 swingInto, float startOpen, DoorStyle style, Material paint, Material paintBack = null, float thick = 0.038f, float slide = 0f, float angle = 100f)
        {
            paintBack = paintBack ?? paint;
            var pivot = new GameObject(name);
            pivot.transform.SetParent(parent, false);
            pivot.transform.position = hinge;
            Vector3 fwd = Vector3.Cross(along, Vector3.up);
            pivot.transform.rotation = Quaternion.LookRotation(fwd, Vector3.up);

            // local frame: x = along (hinge -> latch), y up, z = fwd. Face at -z is "front".
            var mb = new MB();
            float w = width - 0.006f, g = 0.003f;
            float hz = thick * 0.5f;
            var brass = MatLib.Get("mat_brass");
            var glass = MatLib.Glass("glass_door", new Color(0.6f, 0.66f, 0.7f, 0.18f));
            // slab (front and back can differ); a glazed door gets a slab with a hole
            var sm = new[] { paint, paint, paint, paint, paintBack, paint };
            if (style == DoorStyle.HalfGlass)
            {
                float gy0 = 1.05f, gy1 = height - 0.12f, sx = 0.12f;
                mb.BoxMin(new Vector3(g, 0.005f, -hz), new Vector3(g + w, gy0, hz), paint);
                mb.BoxMin(new Vector3(g, gy1, -hz), new Vector3(g + w, height - 0.005f, hz), paint);
                mb.BoxMin(new Vector3(g, gy0, -hz), new Vector3(g + sx, gy1, hz), paint);
                mb.BoxMin(new Vector3(g + w - sx, gy0, -hz), new Vector3(g + w, gy1, hz), paint);
            }
            else mb.Box(new Vector3(g + w / 2, height / 2, 0), new Vector3(w, height - 0.01f, thick), sm);

            if (style == DoorStyle.SixPanel || style == DoorStyle.FrontDoor)
            {
                float st = 0.115f, mid = 0.1f;
                var rows = style == DoorStyle.FrontDoor
                    ? new[] { (0.22f, 0.84f), (1.04f, 1.62f), (1.74f, height - 0.12f) }
                    : new[] { (0.22f, 0.84f), (1.04f, 1.62f), (1.74f, height - 0.12f) };
                foreach (var (y0, y1) in rows)
                    for (int c = 0; c < 2; c++)
                    {
                        float x0 = g + st + c * ((w - 2 * st - mid) / 2 + mid);
                        float x1 = x0 + (w - 2 * st - mid) / 2;
                        for (int side = -1; side <= 1; side += 2)
                        {
                            var m = side < 0 ? paint : paintBack;
                            float z = side * (hz + 0.003f);
                            mb.Bevel(new Vector3((x0 + x1) / 2, (y0 + y1) / 2, z), new Vector3(x1 - x0 - 0.03f, y1 - y0 - 0.03f, 0.008f), 0.006f, m);
                            // moulding frame around the panel
                            float mz = side * (hz + 0.004f);
                            mb.Bevel(new Vector3((x0 + x1) / 2, y0 + 0.006f, mz), new Vector3(x1 - x0, 0.012f, 0.009f), 0.003f, m);
                            mb.Bevel(new Vector3((x0 + x1) / 2, y1 - 0.006f, mz), new Vector3(x1 - x0, 0.012f, 0.009f), 0.003f, m);
                            mb.Bevel(new Vector3(x0 + 0.006f, (y0 + y1) / 2, mz), new Vector3(0.012f, y1 - y0, 0.009f), 0.003f, m);
                            mb.Bevel(new Vector3(x1 - 0.006f, (y0 + y1) / 2, mz), new Vector3(0.012f, y1 - y0, 0.009f), 0.003f, m);
                        }
                    }
            }
            else if (style == DoorStyle.HalfGlass)
            {
                // lower two panels + a nine-lite glazed top (glass drawn through the slab gap)
                float st = 0.12f;
                for (int c = 0; c < 2; c++)
                {
                    float x0 = g + st + c * ((w - 2 * st - 0.1f) / 2 + 0.1f), x1 = x0 + (w - 2 * st - 0.1f) / 2;
                    for (int side = -1; side <= 1; side += 2)
                        mb.Bevel(new Vector3((x0 + x1) / 2, 0.55f, side * (hz + 0.003f)), new Vector3(x1 - x0 - 0.03f, 0.6f, 0.008f), 0.006f, side < 0 ? paint : paintBack);
                }
            }
            else if (style == DoorStyle.Plank)
            {
                for (int i = 0; i < 6; i++)
                {
                    float x = g + (i + 0.5f) * w / 6;
                    for (int side = -1; side <= 1; side += 2)
                        mb.Box(new Vector3(x - w / 12 + 0.002f, height / 2, side * (hz + 0.0005f)), new Vector3(0.004f, height - 0.02f, 0.002f), MatLib.Solid("plank_gap", new Color(0.2f, 0.2f, 0.2f), 0.1f));
                }
                for (int side = -1; side <= 1; side += 2)
                    foreach (float y in new[] { 0.3f, 1.0f, 1.7f })
                        mb.Box(new Vector3(g + w / 2, y, side * (hz + 0.01f)), new Vector3(w - 0.06f, 0.12f, 0.02f), side < 0 ? paint : paintBack);
            }

            // knobs, rose plates, hinges
            float kx = g + w - 0.065f;
            for (int side = -1; side <= 1; side += 2)
            {
                if (slide > 0f)
                {
                    // pocket door: recessed flush pulls (a knob would poke through the wall once
                    // the leaf slides into its pocket)
                    mb.Bevel(new Vector3(kx, 0.95f, side * (hz + 0.001f)), new Vector3(0.034f, 0.12f, 0.003f), 0.0015f, brass);
                    mb.Box(new Vector3(kx, 0.95f, side * (hz + 0.0026f)), new Vector3(0.02f, 0.09f, 0.001f), MatLib.Get("mat_black"));
                    continue;
                }
                mb.Push(new Vector3(kx, 0.95f, side * hz), Quaternion.Euler(side < 0 ? -90 : 90, 0, 0));
                mb.Lathe(Vector3.zero, new[] { new Vector2(0, 0), new Vector2(0.028f, 0), new Vector2(0.026f, 0.006f), new Vector2(0.008f, 0.012f),
                    new Vector2(0.008f, 0.045f), new Vector2(0.024f, 0.05f), new Vector2(0.03f, 0.065f), new Vector2(0.024f, 0.08f), new Vector2(0, 0.082f) }, brass, 18);
                mb.Pop();
            }
            if (style == DoorStyle.FrontDoor)
            {
                // knocker and letter slot on the outside (front, -z)
                mb.Bevel(new Vector3(g + w / 2, 1.55f, -hz - 0.006f), new Vector3(0.09f, 0.14f, 0.012f), 0.004f, brass);
                mb.Bevel(new Vector3(g + w / 2, 0.85f, -hz - 0.004f), new Vector3(0.28f, 0.06f, 0.008f), 0.003f, brass);
            }
            foreach (float hy in new[] { 0.25f, 1.05f, height - 0.25f })
                mb.Box(new Vector3(0.002f, hy, 0), new Vector3(0.012f, 0.1f, thick + 0.004f), brass);

            var leaf = Builder.Obj(mb, name + "_leaf", pivot.transform, false);
            leaf.isStatic = false;
            if (style == DoorStyle.HalfGlass)
            {
                // glazed top with muntins, cut into the slab visually by a dark recess
                var gm = new MB();
                float x0 = g + 0.12f, x1 = g + w - 0.12f, y0 = 1.05f, y1 = height - 0.12f;
                gm.Box(new Vector3((x0 + x1) / 2, (y0 + y1) / 2, 0), new Vector3(x1 - x0, y1 - y0, thick + 0.002f), glass);
                var mun = paint;
                for (int i = 1; i < 3; i++)
                {
                    gm.Box(new Vector3(x0 + (x1 - x0) * i / 3, (y0 + y1) / 2, 0), new Vector3(0.022f, y1 - y0, thick + 0.006f), mun);
                    gm.Box(new Vector3((x0 + x1) / 2, y0 + (y1 - y0) * i / 3, 0), new Vector3(x1 - x0, 0.022f, thick + 0.006f), mun);
                }
                var gg = Builder.Obj(gm, name + "_glass", pivot.transform, false, false);
                gg.isStatic = false;
            }
            var bc = leaf.AddComponent<BoxCollider>();
            bc.center = new Vector3(g + w / 2, height / 2, 0);
            bc.size = new Vector3(w, height, thick + 0.02f);

            var door = pivot.AddComponent<Door>();
            door.label = name;
            door.handle = new Vector3(kx, 0.95f, 0f);   // between its knobs (a gaze target where a door has one: handleRadius)
            // positive yaw moves the latch (+x) toward local -z
            Vector3 local = pivot.transform.InverseTransformDirection(swingInto);
            door.openAngle = local.z < 0 ? angle : -angle;
            if (slide > 0f) { door.slideDistance = slide; door.slideAxis = Vector3.right; door.seconds = 0.7f; }
            door.Init(startOpen);
            return door;
        }
    }
}
