using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace LastLogin.Build
{
    /// Ren's drawing of his headset on the corkboard (Clue_HeadsetDrawing) with its wiring drawn in
    /// (user, 2026-11-14: "add more wiring networks to it"). Tools/prints.py's sheet is kept at
    /// SourceArt/headset_drawing_python.png; at build time (FurnishUpper, before the board is
    /// made; menu The Last Login > Make Headset Drawing) this adds, in the same navy ink:
    ///   - the front view's harness: each electrode's lead in to the amp board, bundled and tied,
    ///     soldered at its pins; the visor's LED leads, dashed
    ///   - the side view's electrodes (E8-E12) and their leads over the crown to the DB-25 at the back
    ///   - across the top, the signal chain as a block diagram: electrodes -> amps -> ADC -> UART
    ///     -> DB-25 -> PC, the bus marked "14"
    /// -> Textures/print_headset_drawing.png (its alpha, the smoothness, kept).
    public static class HeadsetDrawingArt
    {
        const string Src = "SourceArt/headset_drawing_python.png";
        const string Dst = MatLib.TexDir + "/print_headset_drawing.png";
        static readonly Color Ink = new Color32(22, 30, 70, 255);
        static readonly string[] Narrow = { "Arial Narrow", "Arial" };

        [MenuItem("The Last Login/Make Headset Drawing")]
        public static void Make()
        {
            if (!System.IO.File.Exists(Src)) { Debug.LogWarning($"[HeadsetDrawingArt] {Src} is missing: the drawing stays as it is"); return; }
            var px = TextStamp.Load(Src, out int w, out int h);
            var cov = new float[w * h];
            var pen = new RenNoteArt.Pen(cov, w, h, 9202);
            var labels = new List<(string text, int size, Vector2 at, bool centre)>();
            Front(pen, labels);
            Side(pen, labels);
            Chain(pen, labels);
            var runs = new List<(string, int, FontStyle)>();
            foreach (var l in labels) runs.Add((l.text, l.size, FontStyle.Normal));
            using (var ts = new TextStamp(Narrow, runs.ToArray()))
                foreach (var l in labels) ts.Draw(cov, w, h, l.text, l.size, FontStyle.Normal, l.at.x, l.at.y, 1f, 0f, l.centre);
            TextStamp.Ink(px, cov, Ink, 0.9f);
            TextStamp.Save(px, w, h, Dst);
            AssetDatabase.ImportAsset(Dst);
            Debug.Log($"[HeadsetDrawingArt] {Dst}: the wiring drawn in");
        }

        static Vector2 V(float x, float y) => new Vector2(x, y);
        // a drafting pen with a ruler: little wobble, steady width
        static void Line(RenNoteArt.Pen p, Vector2 a, Vector2 b, float wdt = 2.2f) => p.Curve(new[] { a, b }, wdt, 0.12f);
        static void Box(RenNoteArt.Pen p, float x0, float y0, float x1, float y1, float wdt = 2.6f)
        {
            Line(p, V(x0, y0), V(x1, y0), wdt); Line(p, V(x1, y0), V(x1, y1), wdt);
            Line(p, V(x1, y1), V(x0, y1), wdt); Line(p, V(x0, y1), V(x0, y0), wdt);
        }
        static void Arrow(RenNoteArt.Pen p, Vector2 a, Vector2 b)
        {
            Line(p, a, b, 2.2f);
            var d = (b - a).normalized; var s = new Vector2(-d.y, d.x);
            Line(p, b, b - d * 12f + s * 6f, 2.2f); Line(p, b, b - d * 12f - s * 6f, 2.2f);
        }
        static void Solder(RenNoteArt.Pen p, Vector2 at) => p.Dot(at, 3.6f);

        // ------------------------------------------------------------------ front view (prints.py: fx 360, fy 520)

        static void Front(RenNoteArt.Pen p, List<(string, int, Vector2, bool)> labels)
        {
            const float fx = 360f, fy = 520f;
            const float bx0 = 290f, bx1 = 430f, by0 = 320f, by1 = 380f;   // the amp board
            for (int k = 0; k < 7; k++)
            {
                float ang = Mathf.PI + Mathf.PI * (k + 0.5f) / 7f;
                var dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang) * 0.98f);
                var e = V(fx, fy) + dir * 222f;
                var start = e - dir.normalized * 12f;   // off the electrode's ring, inside
                var inner = V(fx, fy) + dir * 186f;
                if (k == 3) { Line(p, start, V(fx, by0)); Solder(p, V(fx, by0)); continue; }   // E4, straight down onto the board
                bool left = k < 3;
                int slot = left ? k : 6 - k;                                 // 0 lowest .. 2 highest
                float pinY = by1 - 12f - slot * 18f;
                var pin = V(left ? bx0 : bx1, pinY);
                var run = V(left ? bx0 - 34f - slot * 9f : bx1 + 34f + slot * 9f, pinY + 6f);
                p.Curve(new[] { start, inner, Vector2.Lerp(inner, run, 0.55f) + V(0f, -10f), run, pin }, 2.0f, 0.25f);
                Solder(p, pin);
            }
            // the ties: the leads bundled either side of the board
            foreach (float x in new[] { bx0 - 22f, bx1 + 22f })
            {
                Line(p, V(x - 4f, by0 + 18f), V(x + 4f, by1 - 2f), 3.2f);
                Line(p, V(x + 3f, by0 + 18f), V(x + 11f, by1 - 2f), 1.6f);
            }
            // the board's power and ground in from the back, and the LEDs' leads down to the visor (dashed)
            Line(p, V(fx + 42f, by0), V(fx + 42f, by0 - 26f)); Line(p, V(fx + 30f, by0 - 26f), V(fx + 54f, by0 - 26f));
            Line(p, V(fx + 34f, by0 - 32f), V(fx + 50f, by0 - 32f)); Line(p, V(fx + 38f, by0 - 38f), V(fx + 46f, by0 - 38f));   // its ground
            foreach (float x in new[] { fx - 30f, fx + 30f })
            {
                var a = V(x, by1); var b = V(x * 1.0f + (x - fx) * 2.2f, fy + 34f);
                for (float u = 0f; u < 1f; u += 0.1f) Line(p, Vector2.Lerp(a, b, u), Vector2.Lerp(a, b, Mathf.Min(1f, u + 0.06f)), 1.6f);
                Solder(p, b);
            }
            labels.Add(("LED x2", 18, V(fx + 104f, fy - 14f), false));
            labels.Add(("14 ch harness", 20, V(fx, fy - 38f), true));
        }

        // ------------------------------------------------------------------ side view (prints.py: sx 880, sy 520)

        static void Side(RenNoteArt.Pen p, List<(string, int, Vector2, bool)> labels)
        {
            const float sx = 880f, sy = 520f, rx = 200f, ry = 220f;
            Vector2 On(float deg, float f) => V(sx + rx * f * Mathf.Cos(deg * Mathf.Deg2Rad), sy + ry * f * Mathf.Sin(deg * Mathf.Deg2Rad));
            float[] at = { 196f, 218f, 242f, 266f, 290f };
            for (int i = 0; i < at.Length; i++)
            {
                var e = On(at[i], 0.955f);
                p.Curve(TextStamp.Arc(e.x, e.y, 11f, 11f, 0f, 380f, 16), 2.6f, 0.2f);   // the electrode, as the front's
                var lab = On(at[i], 1.1f);
                labels.Add(($"E{8 + i}", 19, lab + V(-10f, 6f), false));
                // its lead: in, then back over the crown with the others, down into the DB-25
                float f = 0.8f - i * 0.022f;
                var start = On(at[i], 0.89f);
                var crown = On(300f, f);
                var back = On(322f, f - 0.02f);
                var pin = V(1040f, 408f + i * 10f);
                p.Curve(new[] { start, On(at[i], f), On((at[i] + 300f) / 2f, f), crown, back, pin }, 1.9f, 0.25f);
                Solder(p, pin);
            }
            // a tie where they come together on the crown, and the reference lead to the ear clip
            var t = On(306f, 0.74f);
            Line(p, t + V(-7f, -10f), t + V(9f, 8f), 3.2f);
            var ear = V(sx + 50f, sy + 66f);
            p.Curve(TextStamp.Arc(ear.x, ear.y, 13f, 9f, 0f, 380f, 16), 2.4f, 0.2f);
            p.Curve(new[] { ear + V(10f, -8f), V(sx + 110f, sy + 20f), V(sx + 140f, sy - 40f), V(1040f, 456f) }, 1.8f, 0.3f);
            Solder(p, V(1040f, 456f));
            labels.Add(("REF (ear)", 19, ear + V(-40f, 44f), false));
        }

        // ------------------------------------------------------------------ the signal chain, across the top

        static void Chain(RenNoteArt.Pen p, List<(string, int, Vector2, bool)> labels)
        {
            const float y0 = 76f, y1 = 120f;   // (clear of the pins in the sheet's top corners)
            var boxes = new (float x0, float x1, string name)[]
            {
                (64f, 190f, "E1 - E14"), (250f, 368f, "AMP x3"), (428f, 574f, "ADC 12 bit"),
                (634f, 770f, "UART 9600"), (830f, 940f, "DB-25"), (1000f, 1100f, "PC"),
            };
            for (int i = 0; i < boxes.Length; i++)
            {
                var b = boxes[i];
                Box(p, b.x0, y0, b.x1, y1, 2.4f);
                labels.Add((b.name, 21, V((b.x0 + b.x1) / 2f, (y0 + y1) / 2f + 8f), true));
                if (i + 1 < boxes.Length) Arrow(p, V(b.x1 + 4f, (y0 + y1) / 2f), V(boxes[i + 1].x0 - 4f, (y0 + y1) / 2f));
            }
            // the bus: a slash and its count, as a schematic marks it
            float mx = (190f + 250f) / 2f, my = (y0 + y1) / 2f;
            Line(p, V(mx - 6f, my + 9f), V(mx + 6f, my - 9f), 2.2f);
            labels.Add(("14", 18, V(mx - 8f, my - 13f), false));
            labels.Add(("256 /s", 18, V((574f + 634f) / 2f - 22f, my - 13f), false));
        }
    }
}
