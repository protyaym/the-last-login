using System;
using static LastLogin.PaintKit;

namespace LastLogin.Build
{
    /// Chapter 1's last task, drawn: Chiro's laptop's back panel close up and the cable's plug
    /// (CablePuzzle). The panel after the user's reference -- a cream late-90s laptop seen from
    /// behind: the shut lid's edge and its hinge blocks along the top, below them the port strip:
    /// phone (RJ11), USB, three audio jacks, serial (a 9-pin male D), printer (a 25-hole female
    /// D), the docking connector under its cover, the PS/2 mouse, the monitor (a 15-hole D),
    /// power. Each port where CablePuzzle.Ports says, so the gaze's targets sit on them. The plug
    /// is a 9-hole female D in a grey moulded hood, thumb screws either side: of all the ports
    /// only the serial port's shape and pins match it. Painted lightly with the house's brush,
    /// the ports kept crisp (Keep). No UnityEngine (PaintKit).
    public static class LaptopArt
    {
        static readonly C Steel = Hex("#BDC0C4"), SteelDark = Hex("#6E7176"), Insul = Hex("#2A2826"), Gold = Hex("#D6B65A"), Hole = Hex("#0F0E0D");

        static V At(int port) { var p = LastLogin.CablePuzzle.Ports[port].at; return new V(p.x, p.y); }

        /// The back panel, 1500 x 420, its middle at (0, 0).
        public static Img Panel()
        {
            int W = (int)LastLogin.CablePuzzle.PanelW, H = (int)LastLogin.CablePuzzle.PanelH;
            var im = Img.Centred(W, H);
            float hx = W / 2f - 6f, hy = H / 2f - 6f;
            Sdf body = p => RoundBox(p, 0, 0, hx, hy, 26);
            Shadow(im, -hx, -hy - 12, hx, hy, p => RoundBox(new V(p.x - 6, p.y + 10), 0, 0, hx, hy, 26), 14, 0.45f);
            // the plastic: the shut lid's back edge above, the port face below; grime in the grain
            Fill(im, -hx, -hy, hx, hy, body, (p, d) =>
            {
                bool lid = p.y > 40f;
                var c = lid ? Hex("#DAD5C8") : Hex("#CEC8B8");
                c = c.Mul(0.93f + 0.08f * Fbm(p.x * 0.01f, p.y * 0.02f, 7, 4));
                c = C.Lerp(c, Hex("#A89F88"), 0.18f * Smooth(0.55f, 0.85f, Fbm(p.x * 0.004f, p.y * 0.012f, 8, 3)));   // old yellowing
                if (lid && Math.Abs(p.y - 48f) < 6f) c = c.Mul(0.82f);                       // the seam under the lid
                if (lid) c = Lit(c, 0.12f * Smooth(40f, 200f, p.y));                          // its rounded edge, lit from above
                if (!lid && p.y > 18f) c = c.Mul(0.9f);                                       // the shade the lid casts
                if (p.y < -150f) c = c.Mul(0.9f - 0.1f * Smooth(-150f, -200f, p.y));          // the foot
                return Bevel(c, body, p, -d, 8f, 0.35f);
            });
            // the hinge blocks at the ends of the lid
            foreach (float sx in new[] { -1f, 1f })
            {
                float cx = sx * 668f;
                Sdf hinge = p => RoundBox(p, cx, 110, 64, 92, 18);
                Fill(im, cx - 70, 10, cx + 70, 210, hinge, (p, d) => Bevel(Hex("#C6BFAD").Mul(0.95f + 0.05f * Fbm(p.x * 0.02f, p.y * 0.02f, 9)), hinge, p, -d, 10f, 0.45f));
            }
            // the port strip's recess
            Sdf recess = p => RoundBox(p, 0, -28, 712, 92, 12);
            Fill(im, -720, -130, 720, 70, recess, (p, d) => Bevel(Hex("#BCB4A2").Mul(0.95f + 0.05f * Fbm(p.x * 0.03f, p.y * 0.05f, 10)), recess, p, -d, 6f, -0.4f, -1f));

            Phone(im, At(0));
            Usb(im, At(1));
            for (int i = 2; i <= 4; i++) Jack(im, At(i));
            DShell(im, At(5), 62f, 52f, 26f, 80f, Pins9Male);
            Label(im, At(5).x, At(5).y - 66f, "IOIOI");
            DShell(im, At(6), 128f, 118f, 26f, 146f, Holes25);
            Printer(im, At(6).x, At(6).y - 70f);
            Dock(im, At(7));
            Ps2(im, At(8));
            DShell(im, At(9), 52f, 44f, 22f, 66f, Holes15);
            Screen(im, At(9).x, At(9).y - 68f);
            Power(im, At(10));

            foreach (var port in LastLogin.CablePuzzle.Ports)
                Crisp(im, port.at.x - port.half.x - 26, port.at.y - port.half.y - 40, port.at.x + port.half.x + 26, port.at.y + port.half.y + 14);
            return Painted(im, 121, 3, 1.5f, 0.05f).Bleed();
        }

        /// The cable's plug, 200 x 160, its middle at (0, 0): the female D's shell at
        /// CablePuzzle.ShellY, the hood below it.
        public static Img Plug()
        {
            var im = Img.Centred((int)LastLogin.CablePuzzle.PlugW, (int)LastLogin.CablePuzzle.PlugH);
            float sy = LastLogin.CablePuzzle.ShellY;
            // the strain relief and the moulded hood, ribbed to grip
            Sdf relief = p => RoundBox(p, 0, -70, 20, 10, 5);
            Fill(im, -24, -80, 24, -58, relief, (p, d) => Bevel(Hex("#6E6E6A"), relief, p, -d, 5f, 0.4f));
            Sdf hood = p => RoundBox(p, 0, -22, 70, 40, 12);
            Fill(im, -72, -64, 72, 20, hood, (p, d) =>
            {
                var c = Hex("#8F8E89");
                if (Math.Abs(p.x) > 44f && Math.Abs(Mod(p.y, 9f) - 4.5f) < 1.4f) c = c.Mul(0.78f);   // the ribs
                return Bevel(c, hood, p, -d, 8f, 0.5f);
            });
            // thumb screws either side, knurled
            foreach (float sx in new[] { -1f, 1f })
            {
                float cx = sx * 78f;
                Sdf screw = p => Circle(p, cx, sy, 12f);
                Fill(im, cx - 13, sy - 13, cx + 13, sy + 13, screw, (p, d) =>
                {
                    var c = Steel;
                    float a = (float)Math.Atan2(p.y - sy, p.x - cx);
                    if (-d < 3f && Math.Abs(Mod(a * 8f, 1f) - 0.5f) < 0.22f) c = c.Mul(0.7f);   // knurling
                    return Bevel(c, screw, p, -d, 4f, 0.5f);
                });
            }
            // the female D: steel shell, dark insert, nine holes on the serial port's spacing
            DShell(im, new V(0, sy), 56f, 47f, 22f, 0f, Holes9Female);
            Crisp(im, -100, -80, 100, 80);
            return Painted(im, 122, 2, 1f, 0.04f).Bleed();
        }

        // ------------------------------------------------------------------ the ports

        /// A D-sub: a trapezoid steel shell (`top`/`bottom` half widths, `hy` half height), the
        /// dark insert inside it, `contacts` drawn into the insert, hex standoffs at +-`posts`.
        static void DShell(Img im, V c, float top, float bottom, float hy, float posts, Action<Img, V> contacts)
        {
            V[] Trap(float inset) => new[] { new V(c.x - top + inset, c.y + hy - inset), new V(c.x + top - inset, c.y + hy - inset), new V(c.x + bottom - inset, c.y - hy + inset), new V(c.x - bottom + inset, c.y - hy + inset) };
            var outer = Trap(0f); var inner = Trap(6f);
            Sdf shell = p => Poly(p, outer) - 3f;
            Sdf insert = p => Poly(p, inner) - 2f;
            Shadow(im, c.x - top - 6, c.y - hy - 8, c.x + top + 6, c.y + hy + 2, p => Poly(new V(p.x - 3, p.y + 4), outer) - 3f, 6, 0.4f);
            Fill(im, c.x - top - 4, c.y - hy - 4, c.x + top + 4, c.y + hy + 4, shell, (p, d) => Bevel(Steel, shell, p, -d, 4f, 0.5f));
            Fill(im, c.x - top, c.y - hy, c.x + top, c.y + hy, insert, (p, d) => Bevel(Insul, insert, p, -d, 3f, -0.4f, -1f));
            contacts(im, c);
            if (posts > 0f)
                foreach (float sx in new[] { -1f, 1f })
                {
                    float px = c.x + sx * posts;
                    Sdf post = p => Circle(p, px, c.y, 10f);
                    Fill(im, px - 11, c.y - 11, px + 11, c.y + 11, post, (p, d) => Bevel(Steel, post, p, -d, 3f, 0.5f));
                    Fill(im, px - 5, c.y - 5, px + 5, c.y + 5, p => Circle(p, px, c.y, 4.5f), (p, d) => Hole);
                }
        }

        static void Pins9Male(Img im, V c)
        {
            for (int i = 0; i < 9; i++)
            {
                bool top = i < 5;
                float x = c.x + (top ? -32f + i * 16f : -24f + (i - 5) * 16f), y = c.y + (top ? 8f : -9f);
                Sdf pin = p => Circle(p, x, y, 4f);
                Fill(im, x - 5, y - 5, x + 5, y + 5, pin, (p, d) => Bevel(Gold, pin, p, -d, 3f, 0.6f));
            }
        }

        static void HoleRow(Img im, float x0, float y, int n, float step, float r)
        {
            for (int i = 0; i < n; i++)
            {
                float x = x0 + i * step;
                Fill(im, x - r - 2, y - r - 2, x + r + 2, y + r + 2, p => Circle(p, x, y, r + 1.2f), (p, d) => Hex("#4A4744"));
                Fill(im, x - r, y - r, x + r, y + r, p => Circle(p, x, y, r), (p, d) => Hole);
            }
        }

        static void Holes9Female(Img im, V c) { HoleRow(im, c.x - 32f, c.y + 8f, 5, 16f, 3.6f); HoleRow(im, c.x - 24f, c.y - 9f, 4, 16f, 3.6f); }
        static void Holes25(Img im, V c) { HoleRow(im, c.x - 96f, c.y + 8f, 13, 16f, 3.4f); HoleRow(im, c.x - 88f, c.y - 9f, 12, 16f, 3.4f); }
        static void Holes15(Img im, V c) { HoleRow(im, c.x - 24f, c.y + 9f, 5, 12f, 2.8f); HoleRow(im, c.x - 21f, c.y, 5, 12f, 2.8f); HoleRow(im, c.x - 24f, c.y - 9f, 5, 12f, 2.8f); }

        static void Phone(Img im, V c)
        {
            Sdf o = p => RoundBox(p, c.x, c.y, 24, 22, 3);
            Fill(im, c.x - 26, c.y - 24, c.x + 26, c.y + 24, o, (p, d) => Bevel(Hex("#1D1C1B"), o, p, -d, 4f, -0.4f, -1f));
            Fill(im, c.x - 9, c.y - 26, c.x + 9, c.y - 16, p => RoundBox(p, c.x, c.y - 21, 8, 5, 1), (p, d) => Hex("#1D1C1B"));   // the latch notch
            for (int i = 0; i < 4; i++)
            {
                float x = c.x - 9f + i * 6f;
                Fill(im, x - 2, c.y + 4, x + 2, c.y + 16, p => RoundBox(p, x, c.y + 10, 1.2f, 6, 0.5f), (p, d) => Gold);
            }
        }

        static void Usb(Img im, V c)
        {
            Sdf o = p => RoundBox(p, c.x, c.y, 30, 13, 2);
            Fill(im, c.x - 32, c.y - 15, c.x + 32, c.y + 15, o, (p, d) => Bevel(Steel, o, p, -d, 3f, 0.5f));
            Fill(im, c.x - 27, c.y - 10, c.x + 27, c.y + 10, p => RoundBox(p, c.x, c.y, 26, 9, 1), (p, d) => Hole);
            Fill(im, c.x - 23, c.y, c.x + 23, c.y + 8, p => RoundBox(p, c.x, c.y + 3.5f, 22, 3.5f, 1), (p, d) => Hex("#E4E1D8"));
        }

        static void Jack(Img im, V c)
        {
            Sdf ring = p => Circle(p, c.x, c.y, 17f);
            Fill(im, c.x - 18, c.y - 18, c.x + 18, c.y + 18, ring, (p, d) => Bevel(Hex("#9E998F"), ring, p, -d, 4f, 0.5f));
            Fill(im, c.x - 9, c.y - 9, c.x + 9, c.y + 9, p => Circle(p, c.x, c.y, 8f), (p, d) => Hole);
        }

        static void Dock(Img im, V c)
        {
            // the cover plate over it, two screws, then the connector: a steel frame, a dark slot,
            // a row of gold contacts
            Sdf cover = p => RoundBox(p, c.x, c.y + 56, 116, 18, 4);
            Fill(im, c.x - 118, c.y + 36, c.x + 118, c.y + 76, cover, (p, d) => Bevel(Hex("#D2CCBE"), cover, p, -d, 5f, 0.45f));
            Sdf frame = p => RoundBox(p, c.x, c.y, 110, 30, 6);
            Fill(im, c.x - 112, c.y - 32, c.x + 112, c.y + 32, frame, (p, d) => Bevel(Hex("#A8A49B"), frame, p, -d, 5f, 0.45f));
            Fill(im, c.x - 100, c.y - 13, c.x + 100, c.y + 13, p => RoundBox(p, c.x, c.y, 98, 11, 2), (p, d) =>
                Math.Abs(Mod(p.x - c.x, 5f) - 2.5f) < 1.1f && Math.Abs(p.y - c.y) < 7f ? Gold : Hole);
            foreach (float sx in new[] { -1f, 1f })
            {
                float x = c.x + sx * 128f;
                Sdf screw = p => Circle(p, x, c.y, 9f);
                Fill(im, x - 10, c.y - 10, x + 10, c.y + 10, screw, (p, d) => Math.Abs(p.x - x - (p.y - c.y)) < 1.5f ? SteelDark : Bevel(Steel, screw, p, -d, 3f, 0.5f));
            }
        }

        static void Ps2(Img im, V c)
        {
            Sdf o = p => Circle(p, c.x, c.y, 24f);
            Fill(im, c.x - 25, c.y - 25, c.x + 25, c.y + 25, o, (p, d) => Bevel(Hex("#2A2927"), o, p, -d, 4f, 0.4f));
            Fill(im, c.x - 19, c.y - 19, c.x + 19, c.y + 19, p => Circle(p, c.x, c.y, 18f), (p, d) => Hex("#141413"));
            var pins = new[] { new V(-9, 6), new V(9, 6), new V(-12, -3), new V(12, -3), new V(-5, -10), new V(5, -10) };
            foreach (var q in pins)
                Fill(im, c.x + q.x - 3, c.y + q.y - 3, c.x + q.x + 3, c.y + q.y + 3, p => Circle(p, c.x + q.x, c.y + q.y, 2.3f), (p, d) => Hex("#7A776F"));
            Fill(im, c.x - 4, c.y + 8, c.x + 4, c.y + 16, p => RoundBox(p, c.x, c.y + 12, 3, 4, 0.5f), (p, d) => Hex("#7A776F"));
        }

        static void Power(Img im, V c)
        {
            Sdf o = p => RoundBox(p, c.x, c.y, 36, 30, 7);
            Fill(im, c.x - 38, c.y - 32, c.x + 38, c.y + 32, o, (p, d) => Bevel(Hex("#151514"), o, p, -d, 5f, -0.35f, -1f));
            foreach (float sx in new[] { -1f, 1f })
            {
                float x = c.x + sx * 11f;
                Sdf prong = p => RoundBox(p, x, c.y, 3.5f, 10f, 1f);
                Fill(im, x - 5, c.y - 12, x + 5, c.y + 12, prong, (p, d) => Bevel(Steel, prong, p, -d, 2f, 0.5f));
            }
        }

        // ------------------------------------------------------------------ the moulded marks

        static readonly C Mark = Hex("#6B655A");

        /// "IOIOI" (the serial port's mark), I a bar and O a ring.
        static void Label(Img im, float cx, float y, string text)
        {
            float x0 = cx - (text.Length - 1) * 7f;
            for (int i = 0; i < text.Length; i++)
            {
                float x = x0 + i * 14f;
                if (text[i] == 'I') Fill(im, x - 2, y - 7, x + 2, y + 7, p => RoundBox(p, x, y, 1.4f, 6f, 0.5f), (p, d) => Mark);
                else Fill(im, x - 7, y - 7, x + 7, y + 7, p => Math.Abs(Circle(p, x, y, 5f)) - 1.3f, (p, d) => Mark);
            }
        }

        /// The printer's mark: a printer's body and the sheet out of it.
        static void Printer(Img im, float cx, float y)
        {
            Fill(im, cx - 14, y - 8, cx + 14, y + 4, p => Math.Abs(RoundBox(p, cx, y - 2, 12, 5, 1.5f)) - 1.2f, (p, d) => Mark);
            Fill(im, cx - 8, y + 2, cx + 8, y + 12, p => Math.Abs(RoundBox(p, cx, y + 7, 6, 4, 0.5f)) - 1.2f, (p, d) => Mark);
        }

        /// The monitor's mark: a screen on a foot.
        static void Screen(Img im, float cx, float y)
        {
            Fill(im, cx - 13, y - 6, cx + 13, y + 12, p => Math.Abs(RoundBox(p, cx, y + 3, 11, 8, 1.5f)) - 1.2f, (p, d) => Mark);
            Fill(im, cx - 6, y - 10, cx + 6, y - 6, p => RoundBox(p, cx, y - 8, 5, 1.2f, 0.4f), (p, d) => Mark);
        }
    }
}
