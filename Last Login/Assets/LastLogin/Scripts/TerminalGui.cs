using UnityEngine;

namespace LastLogin
{
    /// Ren's CRT at the chapter's end, after the user's picture: with Chiro's laptop on the link
    /// the green terminal gives way to a window in colour -- a 90s desktop, teal, a grey window, a
    /// navy title bar -- asking what to do with Ren's files: Copy or Delete, two buttons on the
    /// glass for the gaze (ScreenButton). Copy: "Transfer Files...", pages flying from his folder
    /// ("Ren") to hers ("Laptop"), the blue blocks filling, then "Copy successful." Delete: the
    /// tube collapses to a line and a dot, as an old CRT does switching off, and goes black.
    /// While it shows colour the screen material's tint is white (the text is tinted green).
    public partial class Terminal
    {
        public enum Choice { None, Copy, Delete }

        /// Offer Delete beside Copy (user, 2026-11-11: "remove the delete option for now" -- one
        /// glance gave a visitor the worst ending). Off: Copy alone, in the middle of the window.
        /// Set true to bring Delete back as it was.
        public static bool OfferDelete = false;
        enum Mode { Text, Gui, Off }
        enum Page { Choice, Transfer, Done }

        Mode mode;
        Page page;
        Material screenMat;
        Color32[] gui;
        float pageT, progress, offT, guiDrawn;
        ScreenButton copyKey, deleteKey;
        PlayerController viewer;
        float previewHot = -1f;   // editor snapshots: the Copy button's dwell

        const float CopyTime = 7f, OffTime = 0.6f;
        // the buttons (pixels, top-down) and the glass they're drawn on (the monitor's frame: the
        // tube's face, the texture across it, its left edge toward +x)
        static readonly RectInt CopyRect = new RectInt(120, 232, 110, 36), DeleteRect = new RectInt(282, 232, 110, 36),
            CopyAlone = new RectInt(201, 232, 110, 36);   // Copy with no Delete: centred
        static RectInt CopyAt => OfferDelete ? CopyRect : CopyAlone;
        /// The window's question.
        static string Question => OfferDelete ? "Copy or delete them?" : "Copy them to the laptop?";
        static readonly Vector2 GlassCentre = new Vector2(0f, 0.225f), GlassSize = new Vector2(0.2736f, 0.2312f);
        static readonly Color32 Teal = new Color32(0, 128, 128, 255), Grey = new Color32(192, 192, 192, 255), Navy = new Color32(0, 0, 128, 255),
            White = new Color32(255, 255, 255, 255), Black = new Color32(0, 0, 0, 255), Shade = new Color32(128, 128, 128, 255),
            Folder = new Color32(255, 230, 70, 255), FolderDark = new Color32(150, 120, 0, 255), Hover = new Color32(130, 170, 235, 255);

        public Choice Chosen { get; private set; }
        /// The copy has finished: "Copy successful."
        public bool Copied => page == Page.Done && mode == Mode.Gui;
        /// Deleted: the tube has gone black.
        public bool Dark => mode == Mode.Off && offT >= OffTime;
        public ScreenButton CopyButton { get { EnsureButtons(); return copyKey; } }
        public ScreenButton DeleteButton { get { EnsureButtons(); return deleteKey; } }
        /// What the window says now (tests).
        public string Status => mode == Mode.Off ? "" : page == Page.Choice ? Question : page == Page.Done ? "Copy successful." : $"{(int)(progress * 100f)}% Copying...";

        /// The laptop is on the link: the window asking what to do with Ren's files.
        public void AskTransfer()
        {
            Show();
            if (screenMat) screenMat.SetColor("_EmissionColor", Color.white * 0.85f);   // colour, not the phosphor's green
            mode = Mode.Gui; page = Page.Choice; pageT = 0f; progress = 0f; Chosen = Choice.None;
            EnsureButtons();
            Live(true);
            dirty = true;
        }

        void Pick(Choice c)
        {
            if (Chosen != Choice.None) return;
            Chosen = c;
            Live(false);
            if (c == Choice.Copy) { page = Page.Transfer; pageT = 0f; progress = 0f; }
            else { mode = Mode.Off; offT = 0f; }
            dirty = true;
        }

        void Live(bool on)
        {
            foreach (var b in new[] { copyKey, deleteKey })
            {
                if (!b) continue;
                b.live = on;
                var col = b.GetComponent<BoxCollider>(); if (col) col.enabled = on;
            }
        }

        void EnsureButtons()
        {
            if (copyKey) return;
            copyKey = Button("Ren's computer (Copy)", CopyAt, "Copy", "Ren's files to the laptop", () => Pick(Choice.Copy));
            if (OfferDelete) deleteKey = Button("Ren's computer (Delete)", DeleteRect, "Delete", "Ren's files", () => Pick(Choice.Delete));
            Live(false);
        }

        ScreenButton Button(string name, RectInt r, string verb, string label, System.Action pressed, float margin = 0.012f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            // pixel (top-down) to the glass: u runs toward -x, v down
            float u = (r.x + r.width * 0.5f) / W, v = (r.y + r.height * 0.5f) / H;
            go.transform.localPosition = new Vector3((0.5f - u) * GlassSize.x, GlassCentre.y + (0.5f - v) * GlassSize.y, 0.058f);
            var box = go.AddComponent<BoxCollider>();
            box.size = new Vector3(r.width / (float)W * GlassSize.x + margin, r.height / (float)H * GlassSize.y + margin, 0.02f);
            var b = go.AddComponent<ScreenButton>();
            b.verb = verb; b.label = label; b.pressed = pressed;
            return b;
        }

        /// Each frame while the window shows: the copy runs, the tube switches off.
        void GuiUpdate()
        {
            float dt = Time.deltaTime;
            if (mode == Mode.Off)
            {
                if (offT < OffTime + 0.1f) { offT += dt; dirty = true; }
                return;
            }
            pageT += dt;
            if (page == Page.Transfer)
            {
                // a copy over a serial cable: uneven, a stall or two
                progress = Mathf.Min(1f, progress + dt / CopyTime * (0.35f + 1.3f * Mathf.PerlinNoise(pageT * 1.2f, 0.37f)));
                if (progress >= 1f) { page = Page.Done; pageT = 0f; }
            }
            if (Time.time - guiDrawn > 1f / 30f) dirty = true;   // the pages fly, the hovered button fills
        }

        /// Editor snapshots: the window -- 0 the choice (the Copy button `hot` dwelled), 1 copying at
        /// `prog`, 2 copied -- through the preview's property block (white tint), never the material.
        public void PreviewGui(int which, float prog, float hot)
        {
            mode = Mode.Gui; page = (Page)which; progress = prog; pageT = 1.3f; previewHot = hot;
            PreviewDraw(Color.white * 0.85f);
        }

        // ------------------------------------------------------------------ drawing

        void DrawGui()
        {
            guiDrawn = Time.time;
            if (gui == null) gui = new Color32[W * H];
            if (mode == Mode.Off) { DrawOff(); return; }
            Fill(0, 0, W, H, Teal);
            if (page == Page.Choice) PaintChoice(); else PaintTransfer();
            // the tube: darker toward the corners, scanlines
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float ex = (x - W / 2f) / (W / 2f), ey = (y - H / 2f) / (H / 2f);
                    float k = (1f - 0.3f * (ex * ex + ey * ey)) * (y % 3 == 0 ? 0.8f : 1f);
                    var c = gui[y * W + x];
                    px[(H - 1 - y) * W + x] = new Color32((byte)(c.r * k), (byte)(c.g * k), (byte)(c.b * k), 255);
                }
            tex.SetPixels32(px);
            tex.Apply(false);
            if (glow && baseGlow >= 0f) glow.intensity = baseGlow * 1.05f;
        }

        /// Switching off: the picture squashes to a bright line, the line to a dot, then black.
        void DrawOff()
        {
            float t = offT;
            float half = Mathf.Max(1f, H / 2f * (1f - t / 0.3f));
            float lineHalf = W / 2f * Mathf.Clamp01(1f - (t - 0.3f) / 0.25f);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float dy = y - H / 2f, dx = x - W / 2f;
                    byte b = 0;
                    if (t < 0.3f && Mathf.Abs(dy) < half) b = (byte)(255 * Mathf.Lerp(0.55f, 1f, t / 0.3f));
                    else if (t >= 0.3f && t < 0.55f && Mathf.Abs(dy) < 1.5f && Mathf.Abs(dx) < lineHalf) b = 255;
                    px[(H - 1 - y) * W + x] = new Color32(b, b, b, 255);
                }
            tex.SetPixels32(px);
            tex.Apply(false);
            if (t >= OffTime)
            {
                if (screenMat) screenMat.SetColor("_EmissionColor", Color.black);
                if (glow) glow.enabled = false;
            }
            else if (glow && baseGlow >= 0f) glow.intensity = baseGlow * (1f - t / OffTime);
        }

        void PaintChoice()
        {
            Window(96, 104, 320, 184, "DOORWAY");
            Write("Laptop found on COM1.", 110, 140, 2, Black);
            Write("Ren's files: C:\\DOORWAY", 110, 162, 2, Black);
            Write(Question, 110, 192, 2, Black);
            if (!viewer) viewer = FindAnyObjectByType<PlayerController>();
            float Hot(ScreenButton b) => viewer && b && viewer.Hovered == b ? Mathf.Max(0.02f, viewer.Dwell01) : 0f;
            ButtonFace(CopyAt, "Copy", previewHot >= 0f ? previewHot : Hot(copyKey));
            if (OfferDelete) ButtonFace(DeleteRect, "Delete", Hot(deleteKey));
        }

        void PaintTransfer()
        {
            Window(106, 92, 300, 204, "Transfer Files...");
            Write("Destination:", 116, 124, 2, Black);
            Write("LAPTOP:\\REN", 116, 144, 2, Black);
            // the progress bar: sunken, white inside, navy blocks
            Fill(116, 166, 280, 20, Shade); Fill(117, 167, 279, 19, White); Fill(118, 168, 276, 16, White);
            Fill(116, 166, 280, 1, Shade); Fill(116, 166, 1, 20, Shade); Fill(116, 185, 280, 1, White); Fill(395, 166, 1, 20, White);
            int blocks = Mathf.FloorToInt(progress * 22f);
            for (int i = 0; i < blocks; i++) Fill(120 + i * 12 + i / 2, 169, 10, 14, Navy);
            Write(Status, 116, 194, 2, Navy);
            FolderIcon(150, 222); Centred("Ren", 172, 262, Black);
            FolderIcon(318, 222); Centred("Laptop", 340, 262, Black);
            if (page == Page.Done && pageT > 0.4f)
            {
                // the pop-up: "Copy successful." with its info mark and an OK
                Window(126, 140, 260, 118, "Transfer");
                Disc(156, 192, 14, new Color32(0, 0, 220, 255));
                Fill(154, 182, 4, 4, White); Fill(154, 188, 4, 12, White);   // the i
                Write("Copy successful.", 180, 186, 2, Black);
                Raised(226, 220, 60, 26);
                Centred("OK", 256, 226, Black);
            }
            if (page == Page.Transfer)
                for (int k = 0; k < 3; k++)
                {
                    float ph = Mathf.Repeat(pageT * 0.85f + k / 3f, 1f);
                    int x = Mathf.RoundToInt(Mathf.Lerp(176f, 336f, ph)), y = Mathf.RoundToInt(240f - Mathf.Sin(Mathf.PI * ph) * 18f);   // a low arc between the folders, clear of the text
                    PageIcon(x - 7, y - 9);
                }
        }

        // ------------------------------------------------------------------ a 90s desktop, by hand

        void Fill(int x, int y, int w, int h, Color32 c)
        {
            for (int j = Mathf.Max(0, y); j < Mathf.Min(H, y + h); j++)
                for (int i = Mathf.Max(0, x); i < Mathf.Min(W, x + w); i++) gui[j * W + i] = c;
        }

        /// A raised 3D edge: white top and left, grey then black bottom and right.
        void Raised(int x, int y, int w, int h)
        {
            Fill(x, y, w, h, Grey);
            Fill(x, y, w, 1, White); Fill(x, y, 1, h, White);
            Fill(x, y + h - 1, w, 1, Black); Fill(x + w - 1, y, 1, h, Black);
            Fill(x + 1, y + h - 2, w - 2, 1, Shade); Fill(x + w - 2, y + 1, 1, h - 2, Shade);
        }

        void Window(int x, int y, int w, int h, string title)
        {
            Fill(x + 4, y + 4, w, h, new Color32(0, 70, 70, 255));   // its shadow on the desktop
            Raised(x, y, w, h);
            Fill(x + 3, y + 3, w - 6, 20, Navy);
            Write(title, x + 8, y + 7, 2, White);
            // the title bar's buttons: minimise, maximise, close
            for (int i = 0; i < 3; i++)
            {
                int bx = x + w - 3 - 18 * (3 - i), by = y + 6;
                Raised(bx, by, 16, 14);
                if (i == 0) Fill(bx + 4, by + 9, 7, 2, Black);
                else if (i == 1) { Fill(bx + 4, by + 3, 8, 8, Black); Fill(bx + 5, by + 5, 6, 5, Grey); }
                else for (int d = 0; d < 7; d++) { Fill(bx + 4 + d, by + 3 + d, 2, 1, Black); Fill(bx + 10 - d, by + 3 + d, 2, 1, Black); }
            }
        }

        void ButtonFace(RectInt r, string label, float hot)
        {
            Raised(r.x, r.y, r.width, r.height);
            if (hot > 0f)
            {
                Fill(r.x + 3, r.y + 3, Mathf.RoundToInt((r.width - 6) * hot), r.height - 6, Hover);   // fills with the gaze's dwell
                for (int i = r.x + 5; i < r.x + r.width - 5; i += 2) { Fill(i, r.y + 5, 1, 1, Black); Fill(i, r.y + r.height - 6, 1, 1, Black); }   // the focus dots
            }
            Centred(label, r.x + r.width / 2, r.y + r.height / 2 - 7, Black);
        }

        void Disc(int cx, int cy, int r, Color32 c)
        {
            for (int j = -r; j <= r; j++)
                for (int i = -r; i <= r; i++)
                    if (i * i + j * j <= r * r) Fill(cx + i, cy + j, 1, 1, c);
        }

        void FolderIcon(int x, int y)
        {
            Fill(x, y, 18, 7, FolderDark); Fill(x + 1, y + 1, 16, 6, Folder);                    // the tab
            Fill(x, y + 5, 44, 30, FolderDark); Fill(x + 1, y + 6, 42, 28, Folder);
            Fill(x + 1, y + 6, 42, 3, new Color32(255, 245, 160, 255));                          // its lip
        }

        void PageIcon(int x, int y)
        {
            Fill(x, y, 14, 18, Black); Fill(x + 1, y + 1, 12, 16, White);
            Fill(x + 9, y, 5, 5, Teal); Fill(x + 9, y + 4, 5, 1, Black); Fill(x + 9, y, 1, 5, Black);   // the folded corner
            for (int l = 0; l < 3; l++) Fill(x + 3, y + 7 + l * 3, 7, 1, Shade);
        }

        void Centred(string s, int cx, int y, Color32 c) => Write(s, cx - (s.Length * 12 - 2) / 2, y, 2, c);

        /// The 5 x 7 font, in colour, at `scale`.
        void Write(string s, int x, int y, int scale, Color32 c)
        {
            for (int n = 0; n < s.Length; n++)
            {
                if (!Font.TryGetValue(s[n], out var g)) continue;
                int gx = x + n * 6 * scale;
                for (int r = 0; r < 7; r++)
                    for (int col = 0; col < 5; col++)
                        if (g[r][col] == '#') Fill(gx + col * scale, y + r * scale, scale, scale, c);
            }
        }
    }
}
