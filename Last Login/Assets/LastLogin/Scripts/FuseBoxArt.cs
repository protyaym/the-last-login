using System;
using static LastLogin.PaintKit;

namespace LastLogin
{
    /// The fuse box puzzle's pictures (FusePuzzle), drawn in code from distance fields: the
    /// opened box after the user's references -- a consumer unit's parts (fuses and the meter
    /// above, the room levers below, an instructions card under the meter), sized to fit them;
    /// porcelain rewireable fuses in a green steel tray (old Indian fuse box photo); knife
    /// switches with a copper frame and a ribbed bakelite handle (the knife switch photo) on
    /// steel plates in the tray's enamel. Then painted like the house (The Default): lit by the
    /// torch in soft bands, warm red-brown shadows, the brush filter (Painted) and paper grain.
    /// No UnityEngine here: the same file renders previews outside Unity (FusePuzzle turns
    /// each Img into a texture).
    ///
    /// Coordinates are panel-local pixels at 1080p, origin the panel's centre, y up (uGUI's).
    public static class FuseBoxArt
    {
        // ------------------------------------------------------------------ layout

        public const int W = 1012, H = 850;                     // the panel (the box's frame)
        public const float OpenHX = 468, OpenHY = 387;          // the opening inside the frame
        public const float TopRail = 290, BottomRail = -240;
        // the fuse tray (top left): three porcelain fuses; the right one is out, lying in the tray
        public const float TrayX = -208, TrayY = 167, TrayHX = 238, TrayHY = 198;
        public static readonly float[] HolderX = { -344, -208, -72 };
        public const float HolderY = 250;
        public const int Missing = 2;
        public const float CarHX = 46, CarHY = 76;              // a fuse carrier's half size
        const float SideX = 5, SideY = 6;                       // its side, seen below right of its face
        public const float LooseX = -112, LooseY = 60, LooseRot = -76f;  // the pulled fuse (deg, ccw); clear of the screen centre
        // the meter (top right) and the instructions card under it
        public const float MeterX = 256, MeterY = 290, MeterHX = 190, MeterHY = 75;
        public const float DrumW = 44, DrumY = MeterY - 10;
        public const int Drums = 6;
        const float MeterCableY = 300;
        public const float CardX = 256, CardY = 84, CardHX = 190, CardHY = 115;
        public const float HeadY = CardY + CardHY - 50, CheckX = CardX - 140, Step1Y = CardY + 24, Step2Y = CardY - 14, NoteY = CardY - 56;
        // the room levers (bottom row): steel plates, each frame's pivot at its plate's centre
        public static readonly float[] SwitchX = { -348, -116, 116, 348 };
        public const float SwitchY = -240, SwHX = 98, SwHY = 125;
        public const float FrameL = 84, ArmX = 40, JawY = 62;   // pivot to the top crossbar; the arms' spread; the jaws
        public const float LabelY = -88, LabelDX = -14, LabelHX = 78, LabelHY = 17, LampDX = 80;

        public static float DrumX(int i) => MeterX - 10 + (i - (Drums - 1) / 2f) * DrumW;

        // ------------------------------------------------------------------ the box

        /// Everything that doesn't move: the frame, the back, the rails, the wiring, the fuse
        /// tray with its bases (two fuses in, the missing one's holder bare), the meter, the
        /// instructions card, the lever plates with their labels and lamp bezels; lit by the
        /// torch, then painted.
        public static Img Background()
        {
            var im = new Img(W, H, -W / 2f, -H / 2f);
            Cabinet(im);
            Rail(im, TopRail);
            Rail(im, BottomRail);
            Cables(im);
            FuseTray(im);
            RoomWires(im);
            for (int i = 0; i < 3; i++)
            {
                FuseBase(im, i);
                if (i != Missing) { CarrierShadowAt(im, HolderX[i], HolderY); DrawCarrier(im, HolderX[i], HolderY, 11 + i * 7, i == 0); }
            }
            Meter(im);
            Card(im);
            for (int k = 0; k < SwitchX.Length; k++) SwitchBase(im, k);
            for (int j = 0; j < H; j++)
                for (int i = 0; i < W; i++)
                {
                    int o = (j * W + i) * 4;
                    var v = Torch(im.X0 + i + 0.5f, im.Y0 + j + 0.5f);
                    im.Px[o] *= v.r; im.Px[o + 1] *= v.g; im.Px[o + 2] *= v.b;
                }
            return Painted(im, 1);
        }

        /// The torch's pool on the box, like the house's lamp pools: the falloff posterised into
        /// four soft bands with brushy edges, the dim side sliding into The Default's red-brown
        /// (moving pieces take the light at their centre).
        public static C Torch(float x, float y)
        {
            float ex = (x + 30f) / (W * 0.62f), ey = (y - 40f) / (H * 0.7f);
            float f = 1f - Smooth(0.12f, 1.2f, (float)Math.Sqrt(ex * ex + ey * ey));
            f = Clamp01(f + (Fbm(x * 0.012f, y * 0.012f, 404) - 0.5f) * 0.24f);
            float b = SoftBands(f, 4f, 0.12f);
            return new C(0.68f + 0.34f * b, 0.6f + 0.38f * b, 0.56f + 0.36f * b);
        }

        static void Cabinet(Img im)
        {
            Sdf outer = p => RoundBox(p, 0, 0, W / 2f - 1, H / 2f - 1, 18);
            Sdf open = p => RoundBox(p, 0, 0, OpenHX, OpenHY, 10);
            // the enamelled steel frame: rounded toward the light outside, falling into the
            // opening inside; scuffed, grimier toward the bottom
            Fill(im, -W / 2f, -H / 2f, W / 2f, H / 2f, outer, (p, d) =>
            {
                float dOpen = open(p);
                if (dOpen < -2f) return new C(0, 0, 0);   // under the back plate
                float t = (p.y + H / 2f) / H;
                var c = C.Lerp(Hex("#ADA596"), Hex("#C9C2B4"), t);
                c = c.Mul(0.97f + 0.05f * Fbm(p.x * 0.02f, p.y * 0.02f, 3));
                c = C.Lerp(c, Hex("#8C8272"), 0.25f * Smooth(0.5f, 0.85f, Fbm(p.x * 0.006f, p.y * 0.006f, 11)) * (1.2f - t));
                c = Bevel(c, outer, p, -d, 8f, 0.55f);
                c = Bevel(c, open, p, dOpen, 10f, 0.7f, -1f);
                if (-d < 1.6f) c = C.Lerp(c, Hex("#4E483F"), 0.8f);
                return c;
            });
            // the back plate: painted steel, brushed; the frame's shadow falls on its upper left
            Fill(im, -OpenHX, -OpenHY, OpenHX, OpenHY, open, (p, d) =>
            {
                var c = Hex("#7A746A").Mul(0.95f + 0.07f * Noise(p.x * 0.004f, p.y * 0.12f, 5) + 0.04f * Fbm(p.x * 0.01f, p.y * 0.01f, 6));
                float shade = Smooth(-14f, 12f, RoundBox(p, 14, -18, OpenHX, OpenHY, 10));
                c = c.Mul(1f - 0.5f * shade - 0.2f * (1f - Smooth(0f, 24f, -d)));
                return c;
            });
            // the door's latch keeper on the right edge of the frame (the door swung away)
            Fill(im, W / 2f - 40, -40, W / 2f - 4, 40, p => RoundBox(p, W / 2f - 22, 0, 9, 30, 4), (p, d) => Metal(p, d, p2 => RoundBox(p2, W / 2f - 22, 0, 9, 30, 4), Hex("#9C988F")));
        }

        static void Rail(Img im, float y)
        {
            // a DIN rail across the back: a pale steel hat section, its slots, lit lips
            Sdf r = p => RoundBox(p, 0, y, OpenHX - 2, 21, 2);
            Shadow(im, -OpenHX, y - 40, OpenHX, y + 30, p => r(p - new V(4, -6)), 7f, 0.45f);
            Fill(im, -OpenHX, y - 22, OpenHX, y + 22, r, (p, d) =>
            {
                float dy = p.y - y;
                var c = Hex("#BDB8AC");
                if (Math.Abs(dy) < 9f) c = Hex("#A49F94").Mul(0.94f + 0.06f * (dy + 9f) / 18f);   // the hat's face, set back
                if (Math.Abs(Math.Abs(dy) - 9f) < 1.2f) c = Hex("#6E695F");
                if (dy > 18f) c = Hex("#DDD8CC");
                if (dy < -18f) c = Hex("#8A857A");
                // slots punched along it
                float sx = Mod(p.x + 12f, 60f) - 30f;
                if (Math.Abs(sx) < 11f && Math.Abs(dy) < 3.5f) c = Hex("#3C3833");
                return c.Mul(0.96f + 0.06f * Noise(p.x * 0.05f, p.y * 0.4f, 9));
            });
        }

        static void FuseTray(Img im)
        {
            Sdf box = p => RoundBox(p, TrayX, TrayY, TrayHX, TrayHY, 18);
            Sdf floor = p => RoundBox(p, TrayX, TrayY, TrayHX - 14, TrayHY - 14, 10);
            float x0 = TrayX - TrayHX, x1 = TrayX + TrayHX, y0 = TrayY - TrayHY, y1 = TrayY + TrayHY;
            Shadow(im, x0, y0 - 30, x1 + 30, y1, p => box(p - new V(8, -11)), 14f, 0.6f);
            Fill(im, x0, y0, x1, y1, box, (p, d) =>
            {
                // green-grey enamel, worn in patches
                var c = C.Lerp(Hex("#557D72"), Hex("#6F978A"), Fbm(p.x * 0.012f, p.y * 0.012f, 31));
                float fl = floor(p);
                if (fl < 0f)
                {
                    // the floor of the tray, under the rim's shadow (upper left)
                    c = c.Mul(0.86f);
                    float sh = Smooth(-10f, 10f, RoundBox(p, TrayX + 9, TrayY - 12, TrayHX - 14, TrayHY - 14, 10));
                    c = c.Mul(1f - 0.4f * sh);
                }
                else
                {
                    // the rim: the tray's wall seen from the front, rounded over
                    c = Bevel(c, box, p, -d, 8f, 0.5f);
                    c = Bevel(c, floor, p, fl, 6f, 0.45f, -1f);
                }
                // rust: blooms along the rim and the bottom (Image 3), sparse freckles elsewhere
                float edge = 1f - Smooth(4f, 26f, -d), low = 1f - Smooth(y0, y0 + 55f, p.y);
                float n = Fbm(p.x * 0.035f, p.y * 0.035f, 21);
                float rust = Smooth(0.5f, 0.7f, n) * Math.Max(edge, low) + 0.7f * Smooth(0.8f, 0.86f, Fbm(p.x * 0.09f, p.y * 0.09f, 22));
                c = C.Lerp(c, C.Lerp(Hex("#6B4226"), Hex("#8E5A30"), Noise(p.x * 0.2f, p.y * 0.2f, 4)), 0.8f * Clamp01(rust));
                if (-d < 1.6f) c = C.Lerp(c, Hex("#26332F"), 0.8f);
                return c;
            });
            // rubber grommets where the wires come in (top) and go out (bottom), the cable gland (right)
            foreach (float hx in HolderX) Grommet(im, hx, y1 - 7);
            for (int k = 0; k < 4; k++) Grommet(im, RoomWireStart(k).x, y0 + 7);
            Grommet(im, x1 - 7, MeterCableY, 12f);
        }

        static void Grommet(Img im, float x, float y, float r = 9f)
        {
            Fill(im, x - r, y - r, x + r, y + r, p => Circle(p, x, y, r), (p, d) =>
            {
                var c = Hex("#1D1B19");
                float ring = Math.Abs(Circle(p, x, y, r * 0.62f));
                if (ring < 1.6f) c = Hex("#3E3A35");
                return Bevel(c, q => Circle(q, x, y, r), p, -d, 3f, 0.25f);
            });
        }

        // the wiring --------------------------------------------------------

        static V RoomWireStart(int k)
        {
            // switch 0 from the left fuse, 1 and 2 from the middle one, 3 from the missing one
            float[] fx = { HolderX[0] + 10, HolderX[1] - 16, HolderX[1] + 16, HolderX[2] + 10 };
            return new V(fx[k], TrayY - TrayHY + 7);
        }

        static void Cables(Img im)
        {
            // the mains, in through the top of the box, down into the meter
            float mx = MeterX + MeterHX - 46;
            Wire(im, Bezier(new V(mx, OpenHY + 8), new V(mx, OpenHY - 4), new V(mx, MeterY + MeterHY + 8), new V(mx, MeterY + MeterHY - 6)), 9f, Hex("#2E2B28"), Hex("#56514B"));
            Grommet(im, mx, OpenHY - 6, 15f);
            // the meter's tail into the fuse tray
            Wire(im, Bezier(new V(MeterX - MeterHX + 6, MeterCableY), new V(MeterX - MeterHX - 10, MeterCableY), new V(TrayX + TrayHX + 10, MeterCableY), new V(TrayX + TrayHX - 6, MeterCableY)), 8f, Hex("#2E2B28"), Hex("#56514B"));
            // the circuits in from the house: up out of the top of the tray
            for (int i = 0; i < 3; i++)
            {
                float hx = HolderX[i];
                Wire(im, Bezier(new V(hx, TrayY + TrayHY - 12), new V(hx, OpenHY - 14), new V(hx + 6, OpenHY - 4), new V(hx + 8, OpenHY + 8)), 4.2f, Hex("#A3271E"), Hex("#D25A4A"));
            }
        }

        static void RoomWires(Img im)
        {
            // each room's circuit: out of the bottom of the tray, sagging across to its lever,
            // down behind the label into the lever's upper contacts (red, like the fuse box's)
            string[] red = { "#A3271E", "#96231B", "#AB2C22", "#9C2A1F" };
            for (int k = 0; k < SwitchX.Length; k++)
            {
                var a = RoomWireStart(k);
                var b = new V(SwitchX[k] - ArmX, SwitchY + SwHY - 6);
                float sag = 6f + 5f * k;
                Wire(im, Bezier(a, new V(a.x, a.y - 22 - sag), new V(b.x, b.y + 52 + sag * 0.3f), b), 4.2f, Hex(red[k]), Hex("#D25A4A"));
            }
        }

        /// A wire along a polyline: its shadow, the insulation (round: lit along one side).
        static void Wire(Img im, V[] pts, float r, C col, C hi)
        {
            float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
            foreach (var q in pts) { x0 = Math.Min(x0, q.x); y0 = Math.Min(y0, q.y); x1 = Math.Max(x1, q.x); y1 = Math.Max(y1, q.y); }
            x0 -= r + 2; y0 -= r + 2; x1 += r + 2; y1 += r + 2;
            Shadow(im, x0, y0 - 12, x1 + 12, y1, p => PathDist(p - new V(4, -6), pts) - r, 5f, 0.45f);
            Fill(im, x0, y0, x1, y1, p => PathDist(p, pts) - r, (p, d) =>
            {
                // across the wire: -1 .. 1; the lit side faces up-left
                float across = Clamp01(-d / r);
                var c = col.Mul(0.62f + 0.38f * (float)Math.Sqrt(across));
                float side = PathSide(p, pts);
                if (side > 0 && across > 0.35f && across < 0.85f) c = C.Lerp(c, hi, 0.55f * (1f - Math.Abs(across - 0.6f) / 0.25f));
                return c.Mul(0.93f + 0.07f * Noise(p.x * 0.3f, p.y * 0.3f, 2));
            });
        }

        // the fuses -----------------------------------------------------------

        /// A fuse base (porcelain, Image 3): behind its carrier a recess with two copper jaws
        /// (bare when the carrier is out); below it the fork with two brass terminal screws.
        static void FuseBase(Img im, int i)
        {
            float x = HolderX[i], y = HolderY;
            Sdf body = p => RoundBox(p, x, y - 14, 54, 100, 10);
            Shadow(im, x - 60, y - 130, x + 70, y + 90, p => body(p - new V(6, -8)), 9f, 0.55f);
            Fill(im, x - 56, y - 116, x + 56, y + 88, body, (p, d) => Porcelain(p, d, body, 0.9f, 40 + i));
            // the fork's notch and its two terminal screws
            Sdf notch = p => RoundBox(p, x, y - 106, 13, 14, 5);
            Fill(im, x - 14, y - 122, x + 14, y - 90, notch, (p, d) => Hex("#2A2420"));
            foreach (int s in new[] { -1, 1 }) Screw(im, x + s * 31, y - 98, 7.5f, Hex("#B8913F"), s * 30f + i * 40f);
            // the recess and its jaws (seen only where the carrier is out)
            Sdf recess = p => RoundBox(p, x, y + 2, 34, 66, 8);
            Fill(im, x - 36, y - 66, x + 36, y + 70, recess, (p, d) =>
            {
                var c = Hex("#BDB39C");
                float sh = Smooth(-8f, 8f, RoundBox(p, x + 6, y - 6, 34, 66, 8));
                return c.Mul(1f - 0.35f * sh);
            });
            foreach (int s in new[] { -1, 1 })
            {
                float jy = y + s * 50;
                foreach (int side in new[] { -1, 1 })
                {
                    float jx = x + side * 8;
                    Sdf jaw = p => RoundBox(p, jx, jy, 3.5f, 13, 1.5f);
                    Fill(im, jx - 5, jy - 15, jx + 5, jy + 15, jaw, (p, d) => Metal(p, d, jaw, Hex("#B8743F")));
                }
                Screw(im, x, jy - s * 20, 4.5f, Hex("#B8913F"), 70f);
            }
        }

        static void CarrierShadowAt(Img im, float x, float y)
        {
            Shadow(im, x - CarHX - 4, y - CarHY - 30, x + CarHX + 30, y + CarHY, p => RoundBox(p, x + 6, y - 8, CarHX, CarHY, 15), 10f, 0.55f);
        }

        /// A rewireable fuse carrier (Image 3): a glazed porcelain block, domed, its ratings
        /// moulded on a raised panel, a hole at each end for the fuse wire's screws; grimy.
        static void DrawCarrier(Img im, float cx, float cy, int seed, bool tape)
        {
            Sdf body = p => RoundBox(p, cx, cy, CarHX, CarHY, 15);
            // its thickness: the block's side, showing below and to the right of the face
            Sdf side = p => Math.Min(RoundBox(p, cx + SideX, cy - SideY, CarHX, CarHY, 15), RoundBox(p, cx + SideX / 2f, cy - SideY / 2f, CarHX, CarHY, 15));
            Fill(im, cx - CarHX, cy - CarHY - SideY, cx + CarHX + SideX, cy + CarHY, side, (p, d) =>
            {
                var c = Hex("#B9AE95").Mul(0.9f + 0.1f * Fbm((p.x - cx) * 0.05f, (p.y - cy) * 0.05f, seed + 5));
                if (-d < 1.7f) c = C.Lerp(c, Hex("#5A5144"), 0.85f);
                return c;
            });
            Fill(im, cx - CarHX, cy - CarHY, cx + CarHX, cy + CarHY, body, (p, d) =>
            {
                float u = (p.x - cx) / CarHX, v = (p.y - cy) / CarHY;
                var c = Hex("#ECE5D3").Mul(1f - 0.13f * u * u - 0.05f * Math.Max(0f, -v));
                float hl = 1f - Smooth(0f, 0.75f, (float)Math.Sqrt((u + 0.4f) * (u + 0.4f) + 0.5f * (v - 0.5f) * (v - 0.5f)));
                c = C.Lerp(c, new C(1, 1, 0.98f), 0.35f * hl);
                float grime = Smooth(0.5f, 0.85f, Fbm((p.x - cx) * 0.05f, (p.y - cy) * 0.05f, seed)) * 0.3f + 0.1f * (1f - v) * 0.5f;
                c = C.Lerp(c, Hex("#A8987A"), grime);
                c = Bevel(c, body, p, -d, 6f, 0.45f);
                if (-d < 1.7f) c = C.Lerp(c, Hex("#6A6152"), 0.85f);
                return c;
            });
            // the raised panel: a soft lip catching the light on its upper left
            Sdf panel = p => RoundBox(p, cx, cy, 30, 44, 7);
            Fill(im, cx - 32, cy - 46, cx + 32, cy + 46, p => panel(p) - 2.5f, (p, d) =>
            {
                float pd = panel(p);
                if (Math.Abs(pd) >= 3f) return new C(1f, 1f, 0.97f, 0.06f);
                float k = Facing(panel, p, 1f) * (1f - Smooth(0f, 3f, Math.Abs(pd)));
                return k > 0 ? new C(1f, 1f, 0.97f, 0.55f * k) : new C(0.35f, 0.3f, 0.24f, -0.45f * k);
            });
            Emboss(im, "15A", cx, cy + 30); Emboss(im, "500V", cx, cy + 12);
            Emboss(im, "30A", cx, cy - 12); Emboss(im, "250V", cx, cy - 30);
            // the holes at each end, the screw heads down in them
            foreach (int s in new[] { -1, 1 })
            {
                float hy = cy + s * 58;
                Fill(im, cx - 11, hy - 11, cx + 11, hy + 11, p => Circle(p, cx, hy, 10), (p, d) =>
                {
                    var c = Hex("#151210");
                    float wall = Circle(p, cx - 2.5f, hy + 3f, 9f);   // the lit far wall shows at the lower right
                    if (wall > 0f) c = C.Lerp(c, Hex("#5C5348"), 0.7f * Smooth(0f, 3f, wall));
                    if (Circle(p, cx + 1, hy - 1, 3.2f) < 0f) c = C.Lerp(c, Hex("#9A7A3C"), 0.6f);   // the screw head, a glint of brass
                    return c;
                });
            }
            if (tape)
            {
                // a strip of old brown tape wrapped round its left edge (Image 3)
                Sdf strip = p => { var q = Rot(p - new V(cx - 40, cy + 2), 9f); return RoundBox(q, 0, 0, 13, 10, 1.5f); };
                Fill(im, cx - 58, cy - 14, cx - 22, cy + 18, p => Math.Max(strip(p), body(p) - 1f), (p, d) =>
                {
                    var c = Hex("#B89A6A").Mul(0.9f + 0.15f * Fbm(p.x * 0.15f, p.y * 0.15f, 3));
                    return new C(c.r, c.g, c.b, 0.82f);
                });
            }
        }

        /// Moulded letters (the 5 x 7 capitals at 2 px), a shade lighter, lit on the upper left.
        static void Emboss(Img im, string s, float cx, float cy)
        {
            const float P = 2f;
            float w = (s.Length * 6 - 1) * P, x0 = cx - w / 2f, y0 = cy - 3.5f * P;
            Sdf letters = p =>
            {
                float best = 99f;
                int col = (int)Math.Floor((p.x - x0) / P), row = 6 - (int)Math.Floor((p.y - y0) / P);
                for (int dc = -1; dc <= 1; dc++)
                    for (int dr = -1; dr <= 1; dr++)
                    {
                        int c = col + dc, r = row + dr;
                        if (!On(s, c, r)) continue;
                        best = Math.Min(best, RoundBox(p, x0 + (c + 0.5f) * P, y0 + (6 - r + 0.5f) * P, P * 0.5f, P * 0.5f, 0.6f));
                    }
                return best - 0.25f;
            };
            float bx0 = x0 - 3, bx1 = x0 + w + 3, by0 = y0 - 3, by1 = y0 + 7 * P + 3;
            Crisp(im, bx0, by0, bx1, by1);
            Fill(im, bx0, by0, bx1, by1, p => letters(p + new V(-0.9f, 0.9f)), (p, d) => new C(0.35f, 0.3f, 0.24f, 0.32f));
            Fill(im, bx0, by0, bx1, by1, p => letters(p + new V(0.7f, -0.7f)), (p, d) => new C(1f, 1f, 0.97f, 0.5f));
            Fill(im, bx0, by0, bx1, by1, letters, (p, d) => new C(0.95f, 0.93f, 0.87f, 0.55f));
        }

        // the meter -------------------------------------------------------------

        /// The kWh meter (Image 2): a white module, four screws, the maker's printed lines, a
        /// window of counter drums -- the last one red (FusePuzzle prints the digits).
        static void Meter(Img im)
        {
            float x = MeterX, y = MeterY;
            Sdf body = p => RoundBox(p, x, y, MeterHX, MeterHY, 10);
            Shadow(im, x - MeterHX, y - MeterHY - 30, x + MeterHX + 30, y + MeterHY, p => body(p - new V(8, -10)), 12f, 0.55f);
            Fill(im, x - MeterHX, y - MeterHY, x + MeterHX, y + MeterHY, body, (p, d) =>
            {
                var c = C.Lerp(Hex("#D9D5CB"), Hex("#EEEBE3"), (p.y - (y - MeterHY)) / (2 * MeterHY));
                c = C.Lerp(c, Hex("#B7AE9A"), 0.25f * Smooth(0.55f, 0.85f, Fbm(p.x * 0.02f, p.y * 0.02f, 61)));
                c = Bevel(c, body, p, -d, 6f, 0.45f);
                if (-d < 1.6f) c = C.Lerp(c, Hex("#6E695F"), 0.8f);
                return c;
            });
            // the printed label: two grey lines and a darker one, like the reference's
            Bar(im, x - 40, y + MeterHY - 18, 120, 4, Hex("#9A968D"));
            Bar(im, x - 40, y + MeterHY - 31, 120, 4, Hex("#9A968D"));
            Bar(im, x + 128, y + MeterHY - 25, 20, 10, Hex("#55514A"));
            Bar(im, x - 70, y - MeterHY + 17, 90, 3, Hex("#A9A59C"));
            // the drum window
            float wx0 = DrumX(0) - DrumW / 2f - 8, wx1 = DrumX(Drums - 1) + DrumW / 2f + 8;
            Sdf win = p => RoundBox(p, (wx0 + wx1) / 2f, DrumY, (wx1 - wx0) / 2f, 34, 5);
            Fill(im, wx0, DrumY - 36, wx1, DrumY + 36, win, (p, d) =>
            {
                var c = Hex("#1A1918");
                if (-d < 2f) c = Hex("#4A4640");
                return c;
            });
            for (int i = 0; i < Drums; i++)
            {
                float dx = DrumX(i);
                bool red = i == Drums - 1;
                Sdf drum = p => RoundBox(p, dx, DrumY, DrumW / 2f - 3f, 28, 2);
                Fill(im, dx - DrumW / 2f, DrumY - 30, dx + DrumW / 2f, DrumY + 30, drum, (p, d) =>
                {
                    // a drum: lighter across its middle, dark where it curves away
                    float v = (p.y - DrumY) / 28f;
                    var c = (red ? Hex("#B8322A") : Hex("#2B2927")).Mul(1.15f - 0.55f * v * v);
                    return c;
                });
            }
            foreach (var (sx, sy) in new[] { (-1, -1), (1, -1), (-1, 1), (1, 1) })
                Screw(im, x + sx * (MeterHX - 16), y + sy * (MeterHY - 16), 6.5f, Hex("#C9C5BC"), 45f, cross: true);
        }

        static void Bar(Img im, float x, float y, float hx, float hy, C c)
        {
            Fill(im, x - hx, y - hy, x + hx, y + hy, p => RoundBox(p, x, y, hx, hy, Math.Min(hx, hy) * 0.5f), (p, d) => c);
        }

        // the room levers ------------------------------------------------------

        /// A lever's plate: pressed steel in the fuse tray's green enamel (Image 3) -- a raised
        /// rim, the paint chipped to bare metal along it, rust blooming at the bottom and round
        /// the four screws; copper pivot brackets and jaws (on: above, off: below) riveted on
        /// (Image 4's lever); above it the room's paper label and its lamp's bezel.
        static void SwitchBase(Img im, int k)
        {
            float x = SwitchX[k], y = SwitchY;
            Sdf b = p => RoundBox(p, x, y, SwHX, SwHY, 12);
            Sdf panel = p => RoundBox(p, x, y, SwHX - 13, SwHY - 13, 6);
            Shadow(im, x - SwHX, y - SwHY - 30, x + SwHX + 30, y + SwHY, p => b(p - new V(8, -11)), 13f, 0.6f);
            int seed = 90 + k * 13;
            Fill(im, x - SwHX, y - SwHY, x + SwHX, y + SwHY, b, (p, d) =>
            {
                var c = C.Lerp(Hex("#4C7468"), Hex("#678F82"), Fbm(p.x * 0.014f, p.y * 0.014f, seed));
                float pd = panel(p);
                if (pd < 0f) c = c.Mul(0.9f);                            // the pressed-in face
                c = Bevel(c, b, p, -d, 7f, 0.5f);
                c = Bevel(c, panel, p, Math.Abs(pd), 4f, 0.4f, -1f);   // both sides of its edge slope into it
                // chipped to bare steel along the rim, rust low down and at the edges
                float n = Fbm(p.x * 0.05f, p.y * 0.05f, seed + 3);
                float edge = 1f - Smooth(2f, 16f, -d), low = 1f - Smooth(y - SwHY, y - SwHY + 50f, p.y);
                if (edge > 0.3f && Noise(p.x * 0.09f, p.y * 0.09f, seed + 4) > 0.7f) c = C.Lerp(c, Hex("#9EA39B"), 0.7f);
                float rust = Smooth(0.52f, 0.7f, n) * Math.Max(edge, low) + 0.6f * Smooth(0.8f, 0.86f, Fbm(p.x * 0.1f, p.y * 0.1f, seed + 5));
                c = C.Lerp(c, C.Lerp(Hex("#6B4226"), Hex("#8E5A30"), Noise(p.x * 0.2f, p.y * 0.2f, seed + 6)), 0.8f * Clamp01(rust));
                if (-d < 1.6f) c = C.Lerp(c, Hex("#22302B"), 0.85f);
                return c;
            });
            // its four screws, a rust stain under each
            foreach (var (sx, sy) in new[] { (-1, -1), (1, -1), (-1, 1), (1, 1) })
            {
                float scx = x + sx * (SwHX - 13), scy = y + sy * (SwHY - 13);
                Fill(im, scx - 9, scy - 18, scx + 9, scy + 4, p => RoundBox(p, scx, scy - 7, 4, 10, 4), (p, d) => new C(0.42f, 0.24f, 0.13f, 0.45f * Clamp01(-d / 4f)));
                Screw(im, scx, scy, 6.5f, Hex("#A7A399"), 20f + k * 33f + sx * 40f, cross: true);
            }
            // the jaws: copper clips the arms close into, above (on) and below
            foreach (int s in new[] { -1, 1 })
                foreach (int side in new[] { -1, 1 })
                {
                    float ax = x + side * ArmX, jy = y + s * JawY;
                    foreach (int e in new[] { -1, 1 })
                    {
                        float jx = ax + e * 9f;
                        Sdf jaw = p => RoundBox(p, jx, jy, 3f, 15, 1.5f);
                        Fill(im, jx - 4, jy - 17, jx + 4, jy + 17, jaw, (p, d) => Metal(p, d, jaw, Hex("#B06A3A")));
                    }
                    Sdf foot = p => RoundBox(p, ax, jy - s * 15, 13, 4, 2);
                    Fill(im, ax - 14, jy - s * 15 - 5, ax + 14, jy - s * 15 + 5, foot, (p, d) => Metal(p, d, foot, Hex("#9C5C31")));
                }
            // the pivot brackets the arms swing on
            foreach (int side in new[] { -1, 1 })
            {
                float bx = x + side * (ArmX + 12);
                Sdf br = p => RoundBox(p, bx, y, 12, 17, 3);
                Fill(im, bx - 13, y - 18, bx + 13, y + 18, br, (p, d) => Metal(p, d, br, Hex("#A8653A")));
            }
            // the label strip and the lamp's bezel, above the board
            float lx = x + LabelDX;
            Sdf lab = p => RoundBox(p, lx, LabelY, LabelHX, LabelHY, 3);
            Shadow(im, lx - LabelHX, LabelY - LabelHY - 12, lx + LabelHX + 12, LabelY + LabelHY, p => lab(p - new V(3, -4)), 4f, 0.4f);
            Fill(im, lx - LabelHX, LabelY - LabelHY, lx + LabelHX, LabelY + LabelHY, lab, (p, d) =>
            {
                var c = Hex("#EDE3C8").Mul(0.95f + 0.06f * Fbm(p.x * 0.08f, p.y * 0.08f, 5 + k));
                c = C.Lerp(c, Hex("#C9B58A"), 0.3f * (1f - Smooth(0f, 6f, -d)));   // yellowed edges
                if (-d < 1.3f) c = C.Lerp(c, Hex("#6F6450"), 0.7f);
                return c;
            });
            float bxl = x + LampDX;
            Fill(im, bxl - 16, LabelY - 16, bxl + 16, LabelY + 16, p => Circle(p, bxl, LabelY, 15f), (p, d) =>
            {
                var c = Metal(p, d, q => Circle(q, bxl, LabelY, 15f), Hex("#B7B2A8"));
                if (Circle(p, bxl, LabelY, 11.5f) < 0f) c = Hex("#1E1916");
                return c;
            });
        }

        /// A chevron pointing up: which way a live lever goes.
        public static Img Chevron()
        {
            var im = Img.Centred(72, 44);
            var a = new V(-26, -12); var b = new V(0, 12); var c = new V(26, -12);
            Sdf s = p => Math.Min(Seg(p, a, b), Seg(p, b, c)) - 5.5f;
            Fill(im, -35, -21, 35, 21, s, (p, d) => Hex("#FFD79A"));
            return im;
        }

        /// The lever's moving part, pivot at (0, 0), pointing up (on): two copper arms, a
        /// middle crossbar and blade, the black top bar and the ribbed bakelite handle (Image 4).
        /// FusePuzzle squashes it through the throw (its pivot = PivotY of the picture).
        public static Img Frame()
        {
            var im = new Img(124, FrameH, -62, -14);
            float L = FrameL;
            foreach (int s in new[] { -1, 1 })
            {
                float ax = s * ArmX;
                Sdf arm = p => RoundBox(p, ax, L / 2f - 4, 5.5f, L / 2f + 4, 3);
                Fill(im, ax - 7, -10, ax + 7, L + 2, arm, (p, d) => Copper(p, d, arm));
            }
            Sdf mid = p => RoundBox(p, 0, L * 0.5f, ArmX, 5, 2);
            Fill(im, -ArmX - 2, L * 0.5f - 7, ArmX + 2, L * 0.5f + 7, mid, (p, d) => Copper(p, d, mid));
            Sdf blade = p => RoundBox(p, 0, L * 0.29f, 4.5f, L * 0.21f, 2);
            Fill(im, -6, 0, 6, L * 0.52f, blade, (p, d) => Copper(p, d, blade));
            Sdf top = p => RoundBox(p, 0, L - 6, 52, 8, 3.5f);
            Fill(im, -54, L - 16, 54, L + 4, top, (p, d) => Bakelite(p, d, top, 0f));
            // the handle: tapered, its top rounded, ribbed up its sides
            var hull = new[] { new V(-17, L + 1), new V(17, L + 1), new V(14, L + 34), new V(-14, L + 34) };
            Sdf handle = p => Math.Min(Poly(p, hull), Circle(p, 0, L + 34, 14));
            Fill(im, -19, L, 19, L + 50, handle, (p, d) =>
            {
                float hw = 17f - 3f * Clamp01((p.y - L - 1f) / 33f);
                float u = Clamp(p.x / hw, -1f, 1f);
                var c = Bakelite(p, d, handle, u);
                if (p.y < L + 32f && Math.Abs(Mod(p.x + 30f, 6f) - 3f) < 0.8f && Math.Abs(u) < 0.85f) c = c.Mul(0.55f);   // ribs
                return c;
            });
            return Painted(im, 3).Bleed();
        }

        const int FrameH = (int)FrameL + 64;
        /// The frame's picture: where its pivot sits, 0..1 from the bottom (uGUI pivot).
        public static float FramePivotY => 14f / FrameH;

        /// The pivot bolts, over the frame: round dark heads, a highlight each.
        public static Img PivotBolts()
        {
            var im = Img.Centred(140, 36);
            foreach (int s in new[] { -1, 1 })
            {
                float bx = s * (ArmX + 12);
                Sdf head = p => Circle(p, bx, 0, 12.5f);
                Fill(im, bx - 14, -14, bx + 14, 14, head, (p, d) =>
                {
                    var c = Hex("#373A42");
                    c = Bevel(c, head, p, -d, 6f, 0.6f);
                    if (Circle(p, bx - 4, 4, 3.5f) < 0f) c = C.Lerp(c, Hex("#9EA3AE"), 0.6f);
                    if (-d < 1.4f) c = Hex("#15161A");
                    return c;
                });
            }
            return Painted(im, 4).Bleed();
        }

        /// A fuse carrier on its own (upright, centred) -- the loose one; its shadow is separate.
        public static Img Carrier()
        {
            var im = Img.Centred((int)(CarHX * 2) + 18, (int)(CarHY * 2) + 18);
            DrawCarrier(im, 0, 0, 29, false);
            return Painted(im, 5).Bleed();
        }

        /// A soft dark silhouette of a carrier, for its shadow.
        public static Img CarrierShadow()
        {
            var im = Img.Centred((int)(CarHX * 2) + 48, (int)(CarHY * 2) + 48);
            Shadow(im, -CarHX - 24, -CarHY - 24, CarHX + 24, CarHY + 24, p => RoundBox(p, 0, 0, CarHX, CarHY, 15), 10f, 0.6f);
            return im;
        }

        /// A pilot lamp's lens: a white glass dome (tinted off / on), a glint upper left.
        public static Img Lens()
        {
            var im = Img.Centred(26, 26);
            Fill(im, -12, -12, 12, 12, p => Circle(p, 0, 0, 11.5f), (p, d) =>
            {
                float r = (float)Math.Sqrt(p.x * p.x + p.y * p.y) / 11.5f;
                var c = new C(1f, 1f, 1f).Mul(1f - 0.45f * r * r);
                if (Circle(p, -3.5f, 3.5f, 3f) < 0f) c = new C(1, 1, 1);
                return c;
            });
            return im.Bleed();
        }

        /// A soft round glow (white, alpha falls off): a lamp's bloom, a spark's flash.
        public static Img Glow(int size)
        {
            var im = Img.Centred(size, size);
            float R = size / 2f;
            for (int j = 0; j < size; j++)
                for (int i = 0; i < size; i++)
                {
                    float x = i + 0.5f - R, y = j + 0.5f - R, r = (float)Math.Sqrt(x * x + y * y) / R;
                    int o = (j * size + i) * 4;
                    im.Px[o] = im.Px[o + 1] = im.Px[o + 2] = 1f;
                    im.Px[o + 3] = (float)Math.Exp(-r * r * 5f) * (1f - Smooth(0.8f, 1f, r));
                }
            return im;
        }

        /// A glowing outline round a rounded box (white; FusePuzzle tints it): the highlight of
        /// whatever the gaze can take. Strongest on the edge, fading outward over `glow` px.
        public static Img Rim(float hx, float hy, float r, float glow)
        {
            int w = (int)Math.Ceiling(2 * (hx + glow + 2)), h = (int)Math.Ceiling(2 * (hy + glow + 2));
            var im = Img.Centred(w, h);
            for (int j = 0; j < h; j++)
                for (int i = 0; i < w; i++)
                {
                    var p = new V(im.X0 + i + 0.5f, im.Y0 + j + 0.5f);
                    float d = RoundBox(p, 0, 0, hx, hy, r);
                    float a = d > 0 ? (float)Math.Exp(-d / (glow * 0.32f)) : Smooth(-5f, 0f, d) * 0.9f;
                    if (Math.Abs(d) < 1.5f) a = 1f;
                    int o = (j * w + i) * 4;
                    im.Px[o] = im.Px[o + 1] = im.Px[o + 2] = 1f;
                    im.Px[o + 3] = Clamp01(a);
                }
            return im;
        }

        /// A spark: a white-hot core and six thin rays (amber, by tint).
        public static Img Spark()
        {
            var im = Img.Centred(96, 96);
            for (int j = 0; j < 96; j++)
                for (int i = 0; i < 96; i++)
                {
                    float x = i + 0.5f - 48, y = j + 0.5f - 48, r = (float)Math.Sqrt(x * x + y * y);
                    float ang = (float)Math.Atan2(y, x);
                    float rays = (float)Math.Pow(Math.Abs(Math.Cos(ang * 3f + 0.4f)), 40f) * (1f - Smooth(10f, 46f, r));
                    float core = (float)Math.Exp(-r * r / 60f);
                    int o = (j * 96 + i) * 4;
                    float white = Clamp01(core * 1.2f);
                    im.Px[o] = 1f; im.Px[o + 1] = 0.75f + 0.25f * white; im.Px[o + 2] = 0.4f + 0.6f * white;
                    im.Px[o + 3] = Clamp01(core + rays * 0.9f);
                }
            return im;
        }

        /// A pencilled tick for the instructions' boxes.
        public static Img Tick()
        {
            var im = Img.Centred(36, 36);
            var pts = new[] { new V(-12, 1), new V(-4, -9), new V(13, 13) };
            Fill(im, -18, -18, 18, 18, p => PathDist(p, pts) - 2.6f, (p, d) => Hex("#2F5E2C").Mul(0.9f + 0.2f * Noise(p.x * 0.4f, p.y * 0.4f, 3)));
            return im.Bleed();
        }

        /// The instructions module where the reference has its socket (Image 2): a white
        /// module, four screws, a printed card (FusePuzzle writes the steps) with two tick boxes.
        static void Card(Img im)
        {
            float x = CardX, y = CardY;
            Sdf body = p => RoundBox(p, x, y, CardHX, CardHY, 12);
            Shadow(im, x - CardHX, y - CardHY - 30, x + CardHX + 30, y + CardHY, p => body(p - new V(8, -11)), 12f, 0.55f);
            Fill(im, x - CardHX, y - CardHY, x + CardHX, y + CardHY, body, (p, d) =>
            {
                var c = C.Lerp(Hex("#D6D2C8"), Hex("#E9E5DC"), (p.y - (y - CardHY)) / (2 * CardHY));
                c = C.Lerp(c, Hex("#B4AB97"), 0.22f * Smooth(0.55f, 0.85f, Fbm(p.x * 0.02f, p.y * 0.02f, 71)));
                c = Bevel(c, body, p, -d, 6f, 0.45f);
                if (-d < 1.6f) c = C.Lerp(c, Hex("#6E695F"), 0.8f);
                return c;
            });
            Sdf paper = p => RoundBox(p, x, y, CardHX - 26, CardHY - 26, 3);
            Fill(im, x - CardHX + 20, y - CardHY + 20, x + CardHX - 20, y + CardHY - 20, paper, (p, d) =>
            {
                var c = Hex("#F2EAD3").Mul(0.96f + 0.05f * Fbm(p.x * 0.05f, p.y * 0.05f, 8));
                c = C.Lerp(c, Hex("#D8C49A"), 0.35f * (1f - Smooth(0f, 14f, -d)));     // yellowed toward its edges
                float sh = Smooth(-4f, 4f, RoundBox(p, x + 3, y - 4, CardHX - 26, CardHY - 26, 3));
                c = c.Mul(1f - 0.12f * sh);                                             // set in under the module's lip
                // a printed red border and the rule under the heading
                float border = Math.Abs(RoundBox(p, x, y, CardHX - 32, CardHY - 32, 2));
                if (border < 1.1f) c = C.Lerp(c, Hex("#A8392C"), 0.75f);
                if (Math.Abs(p.y - (HeadY - 21)) < 1.0f && Math.Abs(p.x - x) < CardHX - 50) c = C.Lerp(c, Hex("#4A4036"), 0.6f);
                return c;
            });
            foreach (float sy in new[] { Step1Y, Step2Y })
            {
                Sdf box = p => Math.Abs(RoundBox(p, CheckX, sy, 11, 11, 2)) - 1.1f;
                Crisp(im, CheckX - 14, sy - 14, CheckX + 14, sy + 14);   // printed boxes stay sharp, like the house's prints
                Fill(im, CheckX - 13, sy - 13, CheckX + 13, sy + 13, box, (p, d) => Hex("#3A322A"));
            }
            foreach (var (sx, sy) in new[] { (-1, -1), (1, -1), (-1, 1), (1, 1) })
                Screw(im, x + sx * (CardHX - 13), y + sy * (CardHY - 13), 6.5f, Hex("#C9C5BC"), 45f, cross: true);
        }

        // ------------------------------------------------------------------ materials

        static C Porcelain(V p, float d, Sdf shape, float tone, int seed)
        {
            var c = Hex("#E4DCC8").Mul(tone);
            c = C.Lerp(c, Hex("#A8987A"), 0.25f * Smooth(0.5f, 0.85f, Fbm(p.x * 0.04f, p.y * 0.04f, seed)));
            c = Bevel(c, shape, p, -d, 6f, 0.45f);
            if (-d < 1.6f) c = C.Lerp(c, Hex("#6A6152"), 0.85f);
            return c;
        }

        static C Metal(V p, float d, Sdf shape, C baseCol)
        {
            var c = baseCol.Mul(0.92f + 0.12f * Noise(p.x * 0.3f, p.y * 0.3f, 17));
            c = Bevel(c, shape, p, -d, 4f, 0.6f);
            if (-d < 1.2f) c = C.Lerp(c, new C(0.12f, 0.08f, 0.05f), 0.7f);
            return c;
        }

        /// Aged copper (Image 4's frame): orange-brown, worn bright in places, a hint of verdigris.
        static C Copper(V p, float d, Sdf shape)
        {
            var c = C.Lerp(Hex("#9E5A30"), Hex("#C47A45"), Noise(p.x * 0.12f, p.y * 0.12f, 23));
            c = C.Lerp(c, Hex("#6F8A6A"), 0.18f * Smooth(0.6f, 0.85f, Fbm(p.x * 0.08f, p.y * 0.08f, 24)));
            c = Bevel(c, shape, p, -d, 4f, 0.65f);
            if (-d < 1.2f) c = C.Lerp(c, Hex("#3B1C0C"), 0.75f);
            return c;
        }

        /// Black bakelite: a soft cylinder highlight left of centre (u = -1..1 across it).
        static C Bakelite(V p, float d, Sdf shape, float u)
        {
            var c = Hex("#1B1816");
            float hl = (float)Math.Exp(-(u + 0.4f) * (u + 0.4f) / 0.05f);
            c = C.Lerp(c, Hex("#6E6660"), 0.55f * hl);
            c = Bevel(c, shape, p, -d, 3f, 0.4f);
            if (-d < 1.2f) c = Hex("#0A0908");
            return c;
        }

        /// A round screw head: domed, a slot (or a cross) turned by `deg`.
        static void Screw(Img im, float x, float y, float r, C col, float deg, bool cross = false)
        {
            Sdf head = p => Circle(p, x, y, r);
            Fill(im, x - r - 1, y - r - 1, x + r + 1, y + r + 1, head, (p, d) =>
            {
                var c = Metal(p, d, head, col);
                var q = Rot(p - new V(x, y), deg);
                float slot = RoundBox(q, 0, 0, r * 0.75f, 0.9f, 0.4f);
                if (cross) slot = Math.Min(slot, RoundBox(q, 0, 0, 0.9f, r * 0.75f, 0.4f));
                if (slot < 0f) c = c.Mul(0.4f);
                return c;
            });
        }

        // ------------------------------------------------------------------ numbers

        // 5 x 7 capitals and digits for the moulded ratings, top row first
        static bool On(string s, int col, int row)
        {
            if (row < 0 || row > 6 || col < 0) return false;
            int ch = col / 6, gx = col % 6;
            if (ch >= s.Length || gx > 4) return false;
            string[] g;
            switch (s[ch])
            {
                case '0': g = new[] { ".###.", "#...#", "#..##", "#.#.#", "##..#", "#...#", ".###." }; break;
                case '1': g = new[] { "..#..", ".##..", "..#..", "..#..", "..#..", "..#..", ".###." }; break;
                case '2': g = new[] { ".###.", "#...#", "....#", "...#.", "..#..", ".#...", "#####" }; break;
                case '3': g = new[] { "####.", "....#", "....#", ".###.", "....#", "....#", "####." }; break;
                case '5': g = new[] { "#####", "#....", "####.", "....#", "....#", "#...#", ".###." }; break;
                case 'A': g = new[] { ".###.", "#...#", "#...#", "#####", "#...#", "#...#", "#...#" }; break;
                case 'V': g = new[] { "#...#", "#...#", "#...#", "#...#", "#...#", ".#.#.", "..#.." }; break;
                default: return false;
            }
            return g[row][gx] == '#';
        }
    }
}
