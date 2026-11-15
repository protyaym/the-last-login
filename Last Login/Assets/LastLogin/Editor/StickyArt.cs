using UnityEditor;
using UnityEngine;
using K = LastLogin.PaintKit;

namespace LastLogin.Build
{
    /// Ren's sticky note on his monitor (Hint_StickyNote, the first clue), drawn in C# at build time
    /// (FurnishUpper, before the note is made; menu The Last Login > Make Ren's Sticky Note) over
    /// Textures/print_sticky.png -- Tools/prints.py's sticky_note() made it before, with PIL, which
    /// this PC doesn't have. User, 2026-11-14: it should say it's a page of a BOOK ("Page number 47,
    /// Theory of Digitization" didn't), and be bigger (FurnishUpper: 10 cm, was 7.6). Yellow paper
    /// with its gummed strip, Ren's hand (Ink Free) in blue ballpoint, the book's title underlined
    /// as a title is by hand. DRAFT words: `Lines`.
    public static class StickyArt
    {
        public const string Dst = MatLib.TexDir + "/print_sticky.png";
        public static readonly string[] Lines = { "Page 47", "of the book", "Theory of", "Digitization" };
        public const string Transcript = "Page 47 of the book Theory of Digitization.";
        static readonly Color Ink = new Color32(25, 35, 120, 255);   // his blue ballpoint (prints.py's)
        const float Smooth = 0.2f;                                   // a print's smoothness rides in its alpha

        /// The pictures of the 2026-11-14 fixes alone, to look at without a rebuild:
        ///   Unity.exe -batchmode -projectPath . -executeMethod LastLogin.Build.StickyArt.MakeAllArt -quit
        public static void MakeAllArt()
        {
            Make(); BookPageArt.Make(); BookFoldArt.Make(); FuseSignArt.Make(); Chapter1.MakeNewspaperCutting();
            HeadsetDrawingArt.Make();
        }

        [MenuItem("The Last Login/Make Ren's Sticky Note")]
        public static void Make()
        {
            const int W = 512, H = 512;
            var px = new Color[W * H];
            var paper = new Color(250 / 255f, 234 / 255f, 110 / 255f);
            var strip = new Color(238 / 255f, 220 / 255f, 96 / 255f);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float n = K.Fbm(x * 0.012f, y * 0.012f, 31, 4);
                    var c = (y < 72 ? strip : paper) * (0.95f + 0.08f * n);
                    // a little darker toward the edges, and where the strip's glue ends
                    float ex = Mathf.Abs(x / (float)W - 0.5f) * 2f, ey = Mathf.Abs(y / (float)H - 0.5f) * 2f;
                    c *= 1f - 0.05f * LastLogin.PaintKit.Smooth(0.85f, 1f, Mathf.Max(ex, ey)) - 0.03f * Mathf.Exp(-Mathf.Pow((y - 72f) / 2f, 2f));
                    c.a = Smooth;
                    px[y * W + x] = c;
                }

            var cov = new float[W * H];
            int[] sizes = { 82, 62, 66, 66 };
            float[] xs = { 34f, 44f, 40f, 34f }, bases = { 172f, 262f, 360f, 452f }, tilts = { -0.025f, -0.018f, -0.03f, -0.022f };
            var runs = new (string, int, FontStyle)[Lines.Length];
            for (int i = 0; i < Lines.Length; i++) runs[i] = (Lines[i], sizes[i], FontStyle.Normal);
            var ends = new float[Lines.Length];
            using (var ts = new TextStamp(TextStamp.Hand, runs))
                for (int i = 0; i < Lines.Length; i++)
                {
                    // gone over once more a hair to the right: a ballpoint pressed hard
                    ts.Draw(cov, W, H, Lines[i], sizes[i], FontStyle.Normal, xs[i] + 1.2f, bases[i] + 0.6f, 1f, tilts[i]);
                    ends[i] = ts.Draw(cov, W, H, Lines[i], sizes[i], FontStyle.Normal, xs[i], bases[i], 1f, tilts[i]);
                }
            // the title underlined, each line of it
            var pen = new RenNoteArt.Pen(cov, W, H, 4711);
            for (int i = 2; i < 4; i++)
            {
                float drop = (ends[i] - xs[i]) * tilts[i];
                TextStamp.Underline(pen, xs[i] - 4f, ends[i] + 6f, bases[i] + 14f, drop + 2f, 4.2f);
            }
            TextStamp.Ink(px, cov, Ink, 0.95f);
            TextStamp.Save(px, W, H, Dst);
            AssetDatabase.ImportAsset(Dst);
            Debug.Log($"[StickyArt] {Dst}: \"{string.Join(" / ", Lines)}\"");
        }
    }
}
