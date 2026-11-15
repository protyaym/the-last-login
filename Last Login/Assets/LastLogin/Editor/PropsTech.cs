using System.Collections.Generic;
using UnityEngine;

namespace LastLogin.Build
{
    /// Early-90s electronics: PC, CRT monitor, keyboard, floppies, Ren's headset, laptop,
    /// oscilloscope, televisions. Local space, front = +z, origin on the supporting surface.
    public static class PropsTech
    {
        static Material M(string n) => MatLib.Get(n);

        /// Frustum-shaped CRT body: front bezel w0 x h0, tapering to w1 x h1 at depth d.
        public static void CrtBody(MB mb, float w0, float h0, float w1, float h1, float d, float yc, Material m)
        {
            Vector3 f00 = new Vector3(-w0 / 2, yc - h0 / 2, 0), f10 = new Vector3(w0 / 2, yc - h0 / 2, 0), f11 = new Vector3(w0 / 2, yc + h0 / 2, 0), f01 = new Vector3(-w0 / 2, yc + h0 / 2, 0);
            float by = yc - h0 / 2 + h1 / 2 + 0.01f;
            Vector3 b00 = new Vector3(-w1 / 2, by - h1 / 2, -d), b10 = new Vector3(w1 / 2, by - h1 / 2, -d), b11 = new Vector3(w1 / 2, by + h1 / 2, -d), b01 = new Vector3(-w1 / 2, by + h1 / 2, -d);
            mb.Quad(m, f01, f11, b11, b01, Vector3.up + Vector3.back * 0.2f, Vector3.right);
            mb.Quad(m, f00, b00, b10, f10, Vector3.down, Vector3.right);
            mb.Quad(m, f10, b10, b11, f11, Vector3.right, Vector3.back);
            mb.Quad(m, f00, f01, b01, b00, Vector3.left, Vector3.forward);
            mb.Quad(m, b00, b01, b11, b10, Vector3.back, Vector3.left);
            // vents on top
            var dark = MatLib.Solid("vent_dark", new Color(0.08f, 0.08f, 0.08f), 0.1f);
            for (int i = 0; i < 6; i++)
            {
                float z = -d * (0.15f + i * 0.13f);
                float t = -z / d;
                float y = Mathf.Lerp(yc + h0 / 2, by + h1 / 2, t) + 0.001f;
                float w = Mathf.Lerp(w0, w1, t) * 0.5f;
                mb.Box(new Vector3(0, y, z), new Vector3(w, 0.002f, 0.006f), dark);
            }
            // and slots down its flanks
            for (int i = 0; i < 6; i++)
            {
                float z = -d * (0.18f + 0.12f * i), t = -z / d;
                float x = Mathf.Lerp(w0, w1, t) / 2f + 0.001f, cy = Mathf.Lerp(yc, by, t), len = Mathf.Lerp(h0, h1, t) * 0.55f;
                foreach (float sgn in new[] { -1f, 1f })
                    mb.Box(new Vector3(sgn * x, cy, z), new Vector3(0.002f, len, 0.006f), dark);
            }
        }

        /// A 14" CRT on a swivel base (instructions P15c: it read as a flat panel): the moulded front
        /// with a deep shroud behind it and the tube's long hood tapering to its neck, slotted for
        /// the heat; glass that bulges and a mask that rounds its corners. screen: the tube face.
        /// The glass keeps its rectangle (Terminal maps its text and buttons onto it). Depth stops at
        /// 0.21 m behind the base: Ren's stands 0.21 from the corkboard.
        public static void Monitor(MB mb, Material screen, Material plastic = null, float size = 1f)
        {
            plastic = plastic ?? M("mat_beige");
            float s = size;
            mb.Lathe(Vector3.zero, new[] { new Vector2(0, 0), new Vector2(0.12f * s, 0), new Vector2(0.12f * s, 0.012f), new Vector2(0.08f * s, 0.03f), new Vector2(0.05f * s, 0.045f), new Vector2(0, 0.045f) }, plastic, 24);
            float yc = 0.045f + 0.17f * s;
            float w0 = 0.36f * s, h0 = 0.34f * s;
            // the moulded front, a groove, and the shroud behind it
            mb.Bevel(new Vector3(0, yc, 0.02f), new Vector3(w0, h0, 0.05f), 0.012f, plastic);
            var groove = MatLib.Solid("crt_seam", new Color(0.32f, 0.3f, 0.26f), 0.3f);
            mb.Box(new Vector3(0, yc, -0.0085f), new Vector3(w0 * 0.97f, h0 * 0.97f, 0.007f), groove);
            mb.Bevel(new Vector3(0, yc - 0.003f * s, -0.046f), new Vector3(w0 * 0.965f, h0 * 0.95f, 0.068f), 0.008f, plastic);
            // the hood, tapering hard to the neck
            mb.Push(new Vector3(0, 0, -0.078f * s), Quaternion.identity);
            CrtBody(mb, w0 * 0.9f, h0 * 0.88f, 0.17f * s, 0.15f * s, 0.11f * s, yc - 0.006f * s, plastic);
            mb.Pop();
            mb.Bevel(new Vector3(0, yc - h0 * 0.28f, -0.2f * s), new Vector3(0.12f * s, 0.1f * s, 0.022f * s), 0.006f, plastic);   // the neck's cap
            // tube face, slightly recessed, the dark border round it
            var border = MatLib.Solid("crt_border", new Color(0.1f, 0.1f, 0.1f), 0.5f);
            mb.Box(new Vector3(0, yc + 0.01f * s, 0.046f), new Vector3(w0 * 0.82f, h0 * 0.76f, 0.002f), border);
            // the glass: bulging toward the viewer, flat at its rim (uv as FitQuad's: it faces +z,
            // u running toward -x)
            float gw = w0 * 0.76f / 2f, gh = h0 * 0.68f / 2f, gy = yc + 0.01f * s;
            const int N = 12;
            var gp = new Vector3[N + 1, N + 1]; var gt = new Vector2[N + 1, N + 1];
            for (int i = 0; i <= N; i++)
                for (int j = 0; j <= N; j++)
                {
                    float u = i / (float)N, v = j / (float)N, x = gw - 2f * gw * u, y = -gh + 2f * gh * v;
                    float a = 2f * u - 1f, b = 2f * v - 1f;
                    gp[i, j] = new Vector3(x, gy + y, 0.0475f + 0.007f * s * (1f - a * a) * (1f - b * b));
                    gt[i, j] = new Vector2(u, v);
                }
            mb.Grid(screen, gp, gt, false);
            // the mask rounds the tube's corners
            foreach (float sx in new[] { -1f, 1f })
                foreach (float sy in new[] { -1f, 1f })
                {
                    var c = new Vector3(sx * gw, gy + sy * gh, 0.0492f);
                    float r = 0.016f * s;
                    mb.Poly(border, new[] { c, c - new Vector3(sx * r, 0, 0), c - new Vector3(sx * r * 0.7f, sy * r * 0.3f, 0), c - new Vector3(sx * r * 0.3f, sy * r * 0.7f, 0), c - new Vector3(0, sy * r, 0) }, Vector3.forward, Vector3.right);
                }
            // the controls: a power button, four knobs under a little flap, the badge
            var dark = M("mat_black");
            float cy = yc - h0 * 0.44f;
            for (int i = 0; i < 3; i++)
            {
                mb.Push(new Vector3(0.1f * s + i * 0.025f * s, cy, 0.045f), Quaternion.Euler(90, 0, 0));
                mb.Cyl(Vector3.zero, 0.006f, 0.005f, dark, 8);
                mb.Pop();
            }
            mb.Box(new Vector3(-0.12f * s, cy, 0.046f), new Vector3(0.04f * s, 0.008f, 0.001f), MatLib.Solid("badge", new Color(0.3f, 0.3f, 0.35f), 0.6f));
            mb.Bevel(new Vector3(0.05f * s, cy, 0.047f), new Vector3(0.024f * s, 0.012f, 0.006f), 0.002f, MatLib.Solid("crt_button", new Color(0.62f, 0.58f, 0.5f), 0.35f));
            var led = MatLib.Emissive("led_green", new Color(0.1f, 0.6f, 0.2f), new Color(0.2f, 2.4f, 0.5f));
            mb.Box(new Vector3(0.15f * s, cy, 0.046f), new Vector3(0.006f, 0.004f, 0.002f), led);
        }

        /// A desktop ("pizza box" ish) PC case with floppy drives.
        public static void DesktopCase(MB mb, Material plastic = null, bool powerOn = true)
        {
            plastic = plastic ?? M("mat_beige");
            var dark = M("mat_black");
            float w = 0.43f, h = 0.15f, d = 0.42f;
            mb.Bevel(new Vector3(0, h / 2, 0), new Vector3(w, h, d), 0.006f, plastic);
            mb.Box(new Vector3(0, h / 2, d / 2 + 0.004f), new Vector3(w - 0.01f, h - 0.012f, 0.008f), plastic);
            // the seam where the lid meets the front, and a row of screws down the side (instructions P15b)
            var seam = MatLib.Solid("case_seam", new Color(0.34f, 0.31f, 0.26f), 0.3f);
            mb.Box(new Vector3(0, h - 0.018f, d / 2 + 0.0085f), new Vector3(w - 0.012f, 0.002f, 0.001f), seam);
            mb.Box(new Vector3(0, h + 0.0005f, d / 2 - 0.05f), new Vector3(w - 0.01f, 0.001f, 0.003f), seam);
            foreach (float zs in new[] { -0.16f, 0f, 0.15f })
                foreach (float sg in new[] { -1f, 1f })
                {
                    mb.Push(new Vector3(sg * (w / 2 + 0.0005f), 0.13f, zs), Quaternion.Euler(0, 0, 90));
                    mb.Cyl(Vector3.zero, 0.004f, 0.001f, M("mat_steel"), 8);
                    mb.Pop();
                }
            // vents along the flanks
            for (int i = 0; i < 7; i++)
                foreach (float sg in new[] { -1f, 1f })
                    mb.Box(new Vector3(sg * (w / 2 + 0.0005f), 0.05f, -0.15f + i * 0.03f), new Vector3(0.001f, 0.032f, 0.006f), seam);
            // 5.25" and 3.5" drives on the right: door, slot, eject button, its lamp
            var bay = MatLib.Solid("bay_face", new Color(0.72f, 0.68f, 0.6f), 0.3f);
            mb.Box(new Vector3(0.1f, 0.1f, d / 2 + 0.0085f), new Vector3(0.15f, 0.042f, 0.002f), bay);
            mb.Box(new Vector3(0.1f, 0.105f, d / 2 + 0.01f), new Vector3(0.125f, 0.004f, 0.002f), dark);
            mb.Box(new Vector3(0.05f, 0.09f, d / 2 + 0.0105f), new Vector3(0.016f, 0.007f, 0.003f), seam);
            mb.Box(new Vector3(0.1f, 0.05f, d / 2 + 0.0085f), new Vector3(0.105f, 0.03f, 0.002f), bay);
            mb.Box(new Vector3(0.095f, 0.056f, d / 2 + 0.01f), new Vector3(0.082f, 0.003f, 0.002f), dark);
            mb.Box(new Vector3(0.135f, 0.043f, d / 2 + 0.0105f), new Vector3(0.012f, 0.006f, 0.003f), seam);
            // the panel on the left: keylock, turbo and reset, its lamps with their legends, a slatted grille
            mb.Push(new Vector3(-0.15f, 0.1f, d / 2 + 0.008f), Quaternion.Euler(90, 0, 0));
            mb.Cyl(Vector3.zero, 0.008f, 0.004f, M("mat_steel"), 12);
            mb.Pop();
            mb.Bevel(new Vector3(-0.12f, 0.1f, d / 2 + 0.0095f), new Vector3(0.018f, 0.012f, 0.005f), 0.0015f, dark);
            mb.Bevel(new Vector3(-0.095f, 0.1f, d / 2 + 0.0095f), new Vector3(0.018f, 0.012f, 0.005f), 0.0015f, dark);
            var green = MatLib.Emissive("led_green", new Color(0.1f, 0.6f, 0.2f), new Color(0.2f, 2.4f, 0.5f));
            var amber = MatLib.Emissive("led_amber", new Color(0.7f, 0.4f, 0.1f), new Color(2.4f, 1.2f, 0.2f));
            var off = MatLib.Solid("led_off", new Color(0.15f, 0.2f, 0.15f), 0.6f);
            mb.Box(new Vector3(-0.07f, 0.06f, d / 2 + 0.009f), new Vector3(0.006f, 0.004f, 0.002f), powerOn ? green : off);
            mb.Box(new Vector3(-0.055f, 0.06f, d / 2 + 0.009f), new Vector3(0.006f, 0.004f, 0.002f), powerOn ? amber : off);
            mb.Box(new Vector3(-0.07f, 0.045f, d / 2 + 0.0085f), new Vector3(0.05f, 0.003f, 0.001f), MatLib.Solid("label_grey", new Color(0.4f, 0.4f, 0.4f), 0.2f));
            for (int i = 0; i < 7; i++) mb.Box(new Vector3(-0.145f, 0.03f + i * 0.0065f, d / 2 + 0.0085f), new Vector3(0.09f, 0.0022f, 0.001f), seam);
            mb.Box(new Vector3(-w / 2 - 0.004f, 0.075f, -0.1f), new Vector3(0.008f, 0.03f, 0.02f), MatLib.Solid("switch_red", new Color(0.6f, 0.1f, 0.08f), 0.4f));   // the big switch on its side
        }

        public static void Keyboard(MB mb)
        {
            var body = M("mat_beige");
            float w = 0.47f, d = 0.18f;
            mb.Push(Vector3.zero, Quaternion.Euler(-5f, 0, 0));
            mb.Bevel(new Vector3(0, 0.017f, 0), new Vector3(w, 0.028f, d), 0.006f, body);
            mb.Push(new Vector3(0, 0.0315f, 0.005f), Quaternion.Euler(-90, 0, 0));
            Props.FitQuad(mb, M("print_keyboard"), Vector3.zero, new Vector2(w - 0.01f, d - 0.025f));
            mb.Pop();
            mb.Pop();
            // cord curling to the back
            mb.Tube(new[] { new Vector3(0.1f, 0.02f, -d / 2), new Vector3(0.1f, 0.012f, -d / 2 - 0.08f), new Vector3(0.05f, 0.008f, -d / 2 - 0.15f), new Vector3(0.0f, 0.02f, -d / 2 - 0.25f) }, 0.003f, M("mat_black"), 6);
        }

        /// A two-button mouse on its pad. Its buttons and cord are toward its local +z: turn it so
        /// that's away from whoever sits at it (instructions P15a: it was placed backwards).
        public static void Mouse(MB mb)
        {
            var body = M("mat_beige");
            mb.Bevel(new Vector3(0, 0.001f, 0), new Vector3(0.23f, 0.002f, 0.19f), 0.001f, MatLib.Solid("mousepad", new Color(0.12f, 0.2f, 0.35f), 0.15f));
            mb.Push(new Vector3(0.02f, 0.002f, 0.01f), Quaternion.Euler(0, -8, 0));
            mb.Bevel(new Vector3(0, 0.014f, 0), new Vector3(0.062f, 0.028f, 0.105f), 0.009f, body);
            var btn = MatLib.Solid("mouse_btn", new Color(0.62f, 0.58f, 0.5f), 0.3f);
            mb.Box(new Vector3(-0.015f, 0.0285f, 0.027f), new Vector3(0.024f, 0.002f, 0.044f), btn);
            mb.Box(new Vector3(0.015f, 0.0285f, 0.027f), new Vector3(0.024f, 0.002f, 0.044f), btn);
            // the cord off its nose, over the desk and away behind the PC
            mb.Tube(new[] { new Vector3(0, 0.012f, 0.052f), new Vector3(0, 0.008f, 0.1f), new Vector3(0.05f, 0.004f, 0.2f), new Vector3(0.16f, 0.004f, 0.32f), new Vector3(0.23f, 0.006f, 0.46f) }, 0.0022f, M("mat_black"), 6);
            mb.Pop();
        }

        /// A 3.5" floppy disk lying flat, label on top (label print name or null).
        public static void Floppy(MB mb, string label, Color body)
        {
            var b = MatLib.Solid("floppy_" + ColorUtility.ToHtmlStringRGB(body), body, 0.35f);
            mb.Box(new Vector3(0, 0.0017f, 0), new Vector3(0.09f, 0.0033f, 0.094f), b);
            mb.Box(new Vector3(0.0f, 0.0036f, -0.03f), new Vector3(0.05f, 0.0006f, 0.035f), M("mat_steel"));
            if (label != null)
            {
                mb.Push(new Vector3(0, 0.0037f, 0.02f), Quaternion.Euler(-90, 0, 0));
                Props.FitQuad(mb, M(label), Vector3.zero, new Vector2(0.07f, 0.045f));
                mb.Pop();
            }
        }

        /// Ren's headset: a glossy black helmet shell (near a ball, open below) with his
        /// electronics strapped to the back -- a green computer board with its chips, pin header
        /// and silver ports, a blue modem board with three capacitors, a metal module, a SIM
        /// holder and a 9-pin connector, its antenna hanging down -- fourteen thin wires over the
        /// crown to a small sensor board on top (his 14 channels), a white ribbon down past the
        /// rim to a little camera board, a white swoosh low on the shell; the smoked visor on the
        /// front. After the user's reference photo. Rests a little tilted on the desk.
        public static void Headset(MB mb)
        {
            var shell = MatLib.Solid("helmet_gloss", new Color(0.05f, 0.05f, 0.06f), 0.7f);
            var foam = MatLib.Solid("foam", new Color(0.1f, 0.1f, 0.11f), 0.05f);
            var visor = MatLib.Glass("visor_smoke", new Color(0.18f, 0.2f, 0.22f, 0.55f), 0.95f);
            var green = MatLib.Solid("pcb_green", new Color(0.08f, 0.35f, 0.18f), 0.5f);
            var blue = MatLib.Solid("pcb_blue", new Color(0.1f, 0.2f, 0.48f), 0.5f);
            var pcb = M("print_pcb");
            var blk = M("mat_black");
            var steel = M("mat_steel");
            var gold = MatLib.Solid("pin_gold", new Color(0.78f, 0.62f, 0.26f), 0.7f, 0.9f);
            var red = MatLib.Solid("label_red", new Color(0.7f, 0.12f, 0.1f), 0.4f);
            var yel = MatLib.Solid("sim_yellow", new Color(0.85f, 0.68f, 0.18f), 0.4f);
            var wire = MatLib.Solid("wire_black", new Color(0.04f, 0.04f, 0.05f), 0.5f);
            var white = MatLib.Solid("ribbon_white", new Color(0.86f, 0.87f, 0.88f), 0.3f);
            const float R = 0.13f;
            var c = new Vector3(0f, 0.075f, 0f);   // the shell's centre: its rim on the desk
            mb.Push(Vector3.zero, Quaternion.Euler(-8, 0, 5));
            // the shell: most of a ball, open below (from 35 degrees under the equator to the crown)
            var prof = new List<Vector2>();
            for (int i = 0; i <= 16; i++) { float a = Mathf.Lerp(-35f, 90f, i / 16f) * Mathf.Deg2Rad; prof.Add(new Vector2(Mathf.Cos(a) * R, Mathf.Sin(a) * R)); }
            mb.Lathe(c, prof, shell, 30, false);
            var inner = new List<Vector2>();
            for (int i = 16; i >= 0; i--) { float a = Mathf.Lerp(-35f, 90f, i / 16f) * Mathf.Deg2Rad; inner.Add(new Vector2(Mathf.Cos(a) * R * 0.92f, Mathf.Sin(a) * R * 0.92f)); }
            mb.Lathe(c, inner, foam, 22, false);

            // a frame on the shell's surface: +z out of it, `spin` about that
            Quaternion On(Vector3 dir, float spin) => Quaternion.LookRotation(dir.normalized, Vector3.up) * Quaternion.Euler(0, 0, spin);
            Vector3 At(Vector3 dir, Vector3 local, float spin = 0f) => c + dir.normalized * (R + 0.003f) + On(dir, spin) * local;
            void Stud(Vector3 local, float r, float h, Material m)   // a cylinder standing out of the board (+z)
            {
                mb.Push(local, Quaternion.Euler(90, 0, 0));
                mb.Cyl(Vector3.zero, r, h, m, 10);
                mb.Pop();
            }

            // a rubber edge round the rim, where the shell was cut and sanded (instructions P19: homemade,
            // but built to last)
            var rimEdge = new List<Vector2>();
            for (int i = 0; i <= 8; i++) { float a = i / 8f * Mathf.PI * 2f; rimEdge.Add(new Vector2(Mathf.Cos(-35f * Mathf.Deg2Rad) * R * 0.96f + Mathf.Cos(a) * 0.0075f, Mathf.Sin(-35f * Mathf.Deg2Rad) * R + Mathf.Sin(a) * 0.0075f)); }
            mb.Lathe(c, rimEdge, foam, 30, false);

            // the computer boards (green), each on four brass stand-offs off a bracket: chips, the pin
            // header, a socket at one end
            void Board(Vector3 dir, float spin, float hw, float hh, System.Action parts)
            {
                mb.Push(c + dir.normalized * (R + 0.002f), On(dir, spin));
                mb.Box(new Vector3(0, 0, 0.0008f), new Vector3(hw * 2f + 0.01f, hh * 2f + 0.01f, 0.0016f), blk);   // the bracket, glued and riveted to the shell
                foreach (float sx in new[] { -1f, 1f })
                    foreach (float sy in new[] { -1f, 1f })
                    {
                        Stud(new Vector3(sx * (hw - 0.004f), sy * (hh - 0.004f), 0.001f), 0.0028f, 0.005f, gold);
                        Stud(new Vector3(sx * (hw - 0.004f), sy * (hh - 0.004f), 0.0085f), 0.0034f, 0.0012f, steel);   // its screw
                    }
                mb.Push(new Vector3(0, 0, 0.005f), Quaternion.identity);
                parts();
                mb.Pop();
                mb.Pop();
            }
            void ComputerBoard(Vector3 dir, float spin) => Board(dir, spin, 0.045f, 0.029f, () =>
            {
                mb.Box(new Vector3(0, 0, 0.0015f), new Vector3(0.09f, 0.058f, 0.003f), green);
                Props.FitQuad(mb, pcb, new Vector3(0, 0, 0.0032f), new Vector2(0.086f, 0.054f));
                mb.Box(new Vector3(-0.012f, 0.002f, 0.0045f), new Vector3(0.017f, 0.017f, 0.003f), blk);
                mb.Box(new Vector3(0.014f, 0.006f, 0.0045f), new Vector3(0.01f, 0.01f, 0.003f), blk);
                mb.Box(new Vector3(-0.005f, 0.021f, 0.005f), new Vector3(0.062f, 0.005f, 0.004f), blk);              // the header
                for (int k = 0; k < 16; k++) mb.Box(new Vector3(-0.034f + k * 0.0044f, 0.021f, 0.0085f), new Vector3(0.0012f, 0.0012f, 0.004f), gold);
                mb.Box(new Vector3(0.033f, -0.006f, 0.0065f), new Vector3(0.012f, 0.036f, 0.0065f), steel);          // its socket
                mb.Box(new Vector3(0.033f, -0.006f, 0.0101f), new Vector3(0.006f, 0.028f, 0.001f), blk);
            });
            // the first, upper back right (seen from above, standing at the desk; the ribbon's);
            // two more on the upper flanks, left and right (user: "2 more such green chips")
            var dGreen = new Vector3(0.5f, 0.32f, -0.8f);
            ComputerBoard(dGreen, 0f);
            ComputerBoard(new Vector3(-0.86f, 0.36f, -0.12f), -14f);
            ComputerBoard(new Vector3(0.86f, 0.4f, -0.1f), 12f);

            // the modem board, upper back left: capacitors, the module, the SIM holder, a 9-pin plug
            var dModem = new Vector3(-0.52f, 0.26f, -0.8f);
            mb.Push(c + dModem.normalized * (R + 0.002f), On(dModem, 0f));
            mb.Box(new Vector3(0, 0, 0.0008f), new Vector3(0.08f, 0.072f, 0.0016f), blk);
            foreach (float sx in new[] { -1f, 1f })
                foreach (float sy in new[] { -1f, 1f })
                {
                    Stud(new Vector3(sx * 0.031f, sy * 0.027f, 0.001f), 0.0028f, 0.005f, gold);
                    Stud(new Vector3(sx * 0.031f, sy * 0.027f, 0.0085f), 0.0034f, 0.0012f, steel);
                }
            mb.Push(new Vector3(0, 0, 0.005f), Quaternion.identity);
            mb.Box(new Vector3(0, 0, 0.0015f), new Vector3(0.07f, 0.062f, 0.003f), blue);
            foreach (var (x, y) in new[] { (-0.022f, 0.018f), (-0.006f, 0.021f), (-0.016f, 0.004f) })
            {
                Stud(new Vector3(x, y, 0.003f), 0.0055f, 0.012f, blk);
                Stud(new Vector3(x, y, 0.015f), 0.0045f, 0.0008f, steel);
            }
            mb.Box(new Vector3(0.014f, 0.006f, 0.0055f), new Vector3(0.024f, 0.026f, 0.005f), steel);              // the module
            mb.Box(new Vector3(0.014f, 0.01f, 0.0083f), new Vector3(0.016f, 0.01f, 0.0006f), red);
            mb.Box(new Vector3(0.012f, -0.02f, 0.004f), new Vector3(0.018f, 0.012f, 0.003f), steel);              // the SIM holder
            mb.Box(new Vector3(0.012f, -0.02f, 0.0058f), new Vector3(0.012f, 0.006f, 0.0006f), yel);
            mb.Box(new Vector3(-0.04f, 0.0f, 0.006f), new Vector3(0.012f, 0.03f, 0.01f), blk);                     // the 9-pin plug
            Stud(new Vector3(0.026f, -0.028f, 0.003f), 0.0025f, 0.008f, gold);                                    // the antenna's socket
            mb.Pop();
            mb.Pop();
            // the antenna, hanging down from its socket
            var aTop = At(dModem, new Vector3(0.026f, -0.028f, 0.012f));
            mb.Tube(new[] { aTop, aTop + new Vector3(0.006f, -0.03f, -0.012f), aTop + new Vector3(0.012f, -0.075f, -0.02f) }, 0.0035f, blk, 8);

            // the sensor board on the crown, and fourteen wires over the top to it from the modem board
            var dSensor = new Vector3(0.05f, 1f, 0.32f);
            mb.Push(c + dSensor.normalized * (R + 0.003f), On(dSensor, 10f));
            mb.Box(new Vector3(0, 0, 0.0015f), new Vector3(0.032f, 0.022f, 0.003f), blue);
            mb.Box(new Vector3(0, -0.008f, 0.004f), new Vector3(0.026f, 0.003f, 0.003f), blk);
            mb.Box(new Vector3(0.004f, 0.004f, 0.004f), new Vector3(0.008f, 0.008f, 0.002f), blk);
            mb.Pop();
            // his 14 channels, as the drawing has them: a brass electrode post through the shell at
            // each site, a colour-coded lead from each, tacked close along the shell to the crown
            var leadCols = new[] { new Color(0.62f, 0.14f, 0.12f), new Color(0.78f, 0.56f, 0.14f), new Color(0.16f, 0.32f, 0.6f), new Color(0.74f, 0.74f, 0.7f), new Color(0.16f, 0.42f, 0.22f), new Color(0.48f, 0.26f, 0.14f), new Color(0.05f, 0.05f, 0.06f) };
            Vector3 Surf(Vector3 dA, Vector3 dB, float t, float lift) => c + Vector3.Slerp(dA.normalized, dB.normalized, t) * (R + lift);
            int chan = 0;
            foreach (var (elev, azs) in new[] { (22f, new[] { 20f, 50f, 75f, 105f, 130f, 160f }), (54f, new[] { 25f, 70f, 110f, 155f, 215f, 270f, 325f, 0f }) })
                foreach (float az in azs)
                {
                    float e = elev * Mathf.Deg2Rad, q = az * Mathf.Deg2Rad;
                    var site = new Vector3(Mathf.Cos(e) * Mathf.Cos(q), Mathf.Sin(e), Mathf.Cos(e) * Mathf.Sin(q));
                    mb.Push(c + site * (R + 0.0005f), On(site, 0f));
                    Stud(new Vector3(0, 0, 0f), 0.0072f, 0.0018f, steel);
                    Stud(new Vector3(0, 0, 0.0018f), 0.004f, 0.0055f, gold);
                    mb.Pop();
                    var lead = MatLib.Solid("headset_lead_" + (chan % leadCols.Length), leadCols[chan % leadCols.Length], 0.45f);
                    var path = new Vector3[7];
                    for (int k = 0; k < 7; k++) path[k] = Surf(site, dSensor, k / 6f * 0.96f, 0.0035f + 0.001f * Mathf.Sin(k + chan));
                    mb.Tube(path, 0.0014f, lead, 4);
                    chan++;
                }
            // the sensor board to the modem: the leads in one sleeve, heat-shrunk at both ends, cable-tied
            var sleeve = new Vector3[9];
            for (int k = 0; k < 9; k++) sleeve[k] = Surf(dSensor, dModem, Mathf.Lerp(0.07f, 0.86f, k / 8f), 0.0055f);
            mb.Tube(sleeve, 0.0042f, blk, 6);
            var tie = MatLib.Solid("cable_tie", new Color(0.84f, 0.83f, 0.78f), 0.35f);
            foreach (float tt in new[] { 0.2f, 0.42f, 0.64f, 0.82f })
            {
                var p0 = Surf(dSensor, dModem, tt, 0.0055f);
                var dirT = (Surf(dSensor, dModem, tt + 0.02f, 0.0055f) - p0).normalized;
                mb.Push(p0, Quaternion.LookRotation(dirT, (p0 - c).normalized));
                mb.Box(Vector3.zero, new Vector3(0.0115f, 0.0115f, 0.0028f), tie);
                mb.Pop();
            }

            // the junction box low on the back, in a grey project box, with its lead: the ribbon's strain
            // relief and the DB-25 that goes to the PC (the drawing's), lying on the desk
            var dBox = new Vector3(-0.3f, 0.02f, -1f);
            mb.Push(c + dBox.normalized * (R + 0.002f), On(dBox, 0f));
            mb.Bevel(new Vector3(0, 0, 0.009f), new Vector3(0.05f, 0.03f, 0.018f), 0.003f, MatLib.Solid("project_box", new Color(0.26f, 0.27f, 0.28f), 0.35f));
            foreach (float sx in new[] { -1f, 1f }) Stud(new Vector3(sx * 0.02f, 0.011f, 0.018f), 0.002f, 0.001f, steel);
            mb.Pop();
            var boxAt = c + dBox.normalized * (R + 0.012f);
            var plug = c + new Vector3(-0.1f, -0.066f, -0.2f);
            mb.Tube(new[] { boxAt, boxAt + new Vector3(-0.012f, -0.03f, -0.018f), new Vector3(boxAt.x - 0.03f, c.y - 0.07f, boxAt.z - 0.04f), plug + new Vector3(0.012f, 0.002f, 0.02f), plug }, 0.0034f, MatLib.Solid("lead_grey", new Color(0.2f, 0.2f, 0.2f), 0.35f), 6);
            mb.Bevel(plug + new Vector3(0, 0.002f, -0.005f), new Vector3(0.05f, 0.012f, 0.018f), 0.002f, MatLib.Solid("db25_shell", new Color(0.24f, 0.24f, 0.25f), 0.45f));

            // the chin strap, riveted either side, its webbing dropped on the desk
            var web = MatLib.Solid("strap_web", new Color(0.09f, 0.09f, 0.1f), 0.2f);
            foreach (float sg in new[] { -1f, 1f })
            {
                var side = new Vector3(sg, -0.28f, 0.16f);
                mb.Push(c + side.normalized * (R + 0.001f), On(side, 0f));
                Stud(Vector3.zero, 0.008f, 0.0025f, steel);
                mb.Pop();
                var from = c + side.normalized * (R + 0.003f);
                mb.Tube(new[] { from, from + new Vector3(sg * 0.012f, -0.03f, 0.008f), new Vector3(from.x + sg * 0.02f, 0.006f, from.z + 0.04f), new Vector3(from.x * 0.75f, 0.005f, from.z + 0.1f) }, 0.0045f, web, 6);
            }
            mb.Box(new Vector3(0.002f, 0.007f, c.z + 0.165f), new Vector3(0.04f, 0.005f, 0.025f), steel);   // the buckle, where they meet

            // the white ribbon from the computer board down past the rim to a little camera board
            var r0 = At(dGreen, new Vector3(0f, -0.03f, 0.004f));
            var cam = c + new Vector3(0.09f, -0.06f, -0.13f);
            mb.Tube(new[] { r0, r0 + new Vector3(0.004f, -0.025f, -0.012f), cam + new Vector3(0f, 0.025f, 0.004f), cam }, 0.0024f, white, 6);
            mb.Box(cam + new Vector3(0f, -0.008f, 0f), new Vector3(0.022f, 0.022f, 0.003f), green);
            mb.Push(cam + new Vector3(0f, -0.008f, -0.0015f), Quaternion.Euler(-90, 0, 0));
            mb.Cyl(Vector3.zero, 0.005f, 0.005f, blk, 10);
            mb.Pop();

            // the swoosh, low on the back
            var dLogo = new Vector3(0.1f, -0.2f, -0.97f);
            mb.Push(c + dLogo.normalized * (R + 0.001f), On(dLogo, -6f));
            mb.Box(Vector3.zero, new Vector3(0.075f, 0.012f, 0.0015f), white);
            mb.Pop();

            // the smoked visor across the front (where his drawing has it)
            var vp = new Vector3[12, 2]; var vt = new Vector2[12, 2];
            for (int i = 0; i < 12; i++)
            {
                float a = Mathf.Lerp(0.35f, Mathf.PI - 0.35f, i / 11f);
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                vp[i, 0] = c + dir * (R + 0.006f) + Vector3.down * 0.035f;
                vp[i, 1] = c + dir * (R + 0.002f) + Vector3.up * 0.03f;
                vt[i, 0] = new Vector2(i / 11f, 0); vt[i, 1] = new Vector2(i / 11f, 1);
            }
            mb.Grid(visor, vp, vt, false);
            mb.Pop();
        }

        /// A chunky grey 1990s laptop, lid open at `lidAngle` degrees.
        public static void Laptop(MB mb, float lidAngle = 100f)
        {
            var grey = M("mat_grey_plastic");
            float w = 0.3f, d = 0.24f;
            mb.Bevel(new Vector3(0, 0.022f, 0), new Vector3(w, 0.044f, d), 0.006f, grey);
            mb.Push(new Vector3(0, 0.0445f, 0.01f), Quaternion.Euler(-90, 0, 0));
            Props.FitQuad(mb, M("print_keyboard"), Vector3.zero, new Vector2(w * 0.86f, d * 0.4f));
            mb.Pop();
            mb.Bevel(new Vector3(0, 0.0445f, d * 0.33f), new Vector3(0.05f, 0.002f, 0.035f), 0.001f, M("mat_black"));
            mb.Push(new Vector3(0, 0.044f, -d / 2 + 0.01f), Quaternion.Euler(-lidAngle + 90, 0, 0));
            mb.Bevel(new Vector3(0, d / 2 - 0.01f, -0.009f), new Vector3(w, d - 0.02f, 0.018f), 0.005f, grey);
            Props.FitQuad(mb, MatLib.Solid("lcd_off", new Color(0.12f, 0.14f, 0.12f), 0.8f), new Vector3(0, d / 2 - 0.005f, 0.001f), new Vector2(w * 0.72f, d * 0.62f));
            mb.Pop();
        }

        public static void Oscilloscope(MB mb)
        {
            var body = MatLib.Tint("mat_almond", new Color(0.72f, 0.72f, 0.7f), "scope", 0.4f);
            mb.Bevel(new Vector3(0, 0.1f, 0), new Vector3(0.32f, 0.18f, 0.38f), 0.008f, body);
            mb.Bevel(new Vector3(-0.07f, 0.1f, 0.19f), new Vector3(0.14f, 0.12f, 0.01f), 0.004f, M("mat_black"));
            Props.FitQuad(mb, MatLib.Emissive("scope_screen", new Color(0.05f, 0.12f, 0.08f), new Color(0.02f, 0.25f, 0.1f)), new Vector3(-0.07f, 0.1f, 0.1955f), new Vector2(0.11f, 0.09f));
            for (int i = 0; i < 6; i++) mb.Cyl(new Vector3(0.04f + (i % 3) * 0.035f, 0.05f + (i / 3) * 0.08f, 0.19f), 0.011f, 0.012f, M("mat_black"), 10);
            mb.Push(new Vector3(0, 0, 0.19f), Quaternion.Euler(90, 0, 0));
            mb.Pop();
            mb.Tube(new[] { new Vector3(0.12f, 0.03f, 0.2f), new Vector3(0.16f, 0.01f, 0.3f), new Vector3(0.05f, 0.005f, 0.35f) }, 0.003f, M("mat_black"), 6);
        }

        /// Console television in a wooden cabinet (den).
        public static void ConsoleTV(MB mb)
        {
            var wood = M("mat_walnut");
            var dark = M("mat_black");
            mb.Bevel(new Vector3(0, 0.42f, 0), new Vector3(1.05f, 0.72f, 0.5f), 0.01f, wood);
            foreach (float x in new[] { -0.46f, 0.46f }) mb.Lathe(new Vector3(x, 0, -0.15f), new[] { new Vector2(0.02f, 0), new Vector2(0.025f, 0.06f), new Vector2(0, 0.06f) }, wood, 10);
            foreach (float x in new[] { -0.46f, 0.46f }) mb.Lathe(new Vector3(x, 0, 0.15f), new[] { new Vector2(0.02f, 0), new Vector2(0.025f, 0.06f), new Vector2(0, 0.06f) }, wood, 10);
            // screen with a bulged glass look
            mb.Bevel(new Vector3(-0.12f, 0.45f, 0.252f), new Vector3(0.62f, 0.5f, 0.01f), 0.02f, dark);
            var glass = MatLib.Solid("tv_glass", new Color(0.04f, 0.045f, 0.05f), 0.92f);
            mb.Push(new Vector3(-0.12f, 0.45f, 0.258f), Quaternion.identity);
            var P = new Vector3[9, 9]; var T = new Vector2[9, 9];
            for (int i = 0; i < 9; i++) for (int j = 0; j < 9; j++)
                {
                    float u = i / 8f - 0.5f, v = j / 8f - 0.5f;
                    P[i, j] = new Vector3(-u * 0.56f, v * 0.44f, 0.012f * (1 - 4 * u * u) * (1 - 4 * v * v));
                    T[i, j] = new Vector2(u + 0.5f, v + 0.5f);
                }
            mb.Grid(glass, P, T, false);
            mb.Pop();
            // speaker grille and knobs
            mb.Box(new Vector3(0.36f, 0.5f, 0.252f), new Vector3(0.22f, 0.36f, 0.006f), MatLib.Tint("mat_upholstery", new Color(0.6f, 0.55f, 0.45f), "grille", 0.05f));
            for (int i = 0; i < 2; i++) mb.Cyl(new Vector3(0.3f + i * 0.12f, 0.25f, 0.25f), 0.022f, 0.02f, M("mat_brass"), 14);
            // VCR on top and rabbit ears
            mb.Bevel(new Vector3(-0.1f, 0.82f, 0.02f), new Vector3(0.42f, 0.09f, 0.33f), 0.005f, dark);
            mb.Box(new Vector3(-0.1f, 0.83f, 0.187f), new Vector3(0.16f, 0.018f, 0.002f), MatLib.Solid("vcr_slot", new Color(0.02f, 0.02f, 0.02f), 0.3f));
            mb.Box(new Vector3(0.05f, 0.81f, 0.187f), new Vector3(0.07f, 0.012f, 0.002f), MatLib.Emissive("vcr_clock", new Color(0.1f, 0.4f, 0.3f), new Color(0.1f, 1.4f, 0.8f)));
            mb.Lathe(new Vector3(0.3f, 0.78f, -0.1f), new[] { new Vector2(0, 0), new Vector2(0.06f, 0), new Vector2(0.05f, 0.04f), new Vector2(0, 0.045f) }, dark, 14);
            mb.Tube(new[] { new Vector3(0.3f, 0.82f, -0.1f), new Vector3(0.15f, 1.25f, -0.15f) }, 0.003f, M("mat_steel"), 5);
            mb.Tube(new[] { new Vector3(0.3f, 0.82f, -0.1f), new Vector3(0.52f, 1.22f, -0.12f) }, 0.003f, M("mat_steel"), 5);
        }
    }
}
