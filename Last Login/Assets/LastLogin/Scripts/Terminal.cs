using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LastLogin
{
    /// Ren's CRT as a live text screen: at runtime its glass shows a texture drawn here -- a
    /// 5 x 7 pixel font at 3x on a dark tube, a soft phosphor bleed round the letters,
    /// scanlines, darker corners, a blinking block cursor. Grey levels only: the screen
    /// material's emission colour tints it green-cyan (and the material is Legible, so the
    /// brush filter leaves the text crisp). Until something is shown it keeps the build's
    /// standby picture (the tube lit, no signal). The glow light beside it brightens a little
    /// with what's on the screen.
    ///
    /// Chapter 1 (GuidedTour): Boot() when Ren's computer is switched on -- the BIOS lines, then
    /// DOORWAY loading (the house's lights fail during it); Cli() -- DOORWAY's prompt, then
    /// someone types: "REN: Who is this?"; then the talk, a line at a time (Say: they wrap and
    /// scroll like a terminal's, a half-row gap between messages; each after a pause to read the
    /// last -- the player gave an Enter before each of Chiro's, removed: user). Fault() -- the
    /// machine failing partway through (TerminalFailing: a hang, the drive, a brownout, an error).
    public partial class Terminal : MonoBehaviour
    {
        public Renderer screen;
        [Tooltip("The monitor's glow (the light at the top of the stairs)")]
        public Light glow;

        public const int Cols = 26, Rows = 13;
        const int W = 512, H = 384, S = 3, CellW = 6 * S + 1, CellH = 9 * S, X0 = 21, Y0 = 18;

        readonly List<string> lines = new List<string>();
        // a gap above the row (a new message in the talk), and the next Line's
        readonly List<bool> gaps = new List<bool>();
        bool gapNext;
        const int GapPx = 14;   // half a row
        // rows' height in use before it scrolls: the talk keeps clear of the bottom two (Ren's
        // note, put back on the bezel's corner, covers their right end)
        int rowsInUse = Rows;
        const int TalkRowsInUse = 11;
        // the picture's brightness (the failing machine dims it: TerminalFailing)
        float gain = 1f;
        Texture2D tex;
        Color32[] px;
        float[] lum, tmp, row;
        bool dirty, cursor = true, shown;
        float baseGlow = -1f;

        LightType glowType; Vector3 glowPos; Quaternion glowRot; float glowAngle, glowInner, glowRange, glowIntensity;
        bool alone;

        /// The rest of the house has gone dark: the CRT is the only light -- moved in close to its
        /// glass (half a metre out it lit the wall behind the monitor as brightly as the room), so
        /// the bezel, keyboard and desk catch it and the wall round the monitor gets a soft halo
        /// (the desk's things cast no shadow from it: Style.UnshadowDesk).
        public void OnlyLight()
        {
            if (!glow || alone) return;
            alone = true;
            glowType = glow.type; glowPos = glow.transform.position; glowRot = glow.transform.rotation;
            glowAngle = glow.spotAngle; glowInner = glow.innerSpotAngle; glowRange = glow.range; glowIntensity = glow.intensity;
            glow.type = LightType.Point;
            glow.transform.position = ScreenCentre + transform.forward * 0.12f;
            glow.range = 2.6f;
            glow.intensity = glowIntensity * 0.7f;
            if (baseGlow >= 0f) baseGlow = glow.intensity;
        }

        /// Snapshots: the glow as it was.
        public void RestoreLight()
        {
            if (!glow || !alone) return;
            alone = false;
            glow.type = glowType; glow.transform.SetPositionAndRotation(glowPos, glowRot);
            glow.spotAngle = glowAngle; glow.innerSpotAngle = glowInner; glow.range = glowRange; glow.intensity = glowIntensity;
        }

        /// The screen's material (by name) the live text goes on, and its tint (null: as built --
        /// Ren's CRT, phosphor green). LaptopScreen: her laptop's LCD.
        protected virtual string ScreenMaterial => "ren_screen";
        protected virtual Color? ScreenTint => null;
        /// Anything else the screen's material needs for the live text (LaptopScreen: unlit, crisp).
        protected virtual void Dress(Material m) { }
        protected virtual void Dress(MaterialPropertyBlock b) { }

        /// The middle of the glass (the monitor's own frame: the tube's face).
        public Vector3 ScreenCentre => transform.TransformPoint(new Vector3(0f, 0.215f, 0.05f));

        /// Everything on the screen now (tests read it).
        public string Text => string.Join("\n", lines);
        public bool Shown => shown;

        // ------------------------------------------------------------------ scripted screens

        /// The PC is switched on: the BIOS memory count, the drive, DOORWAY typed at the prompt,
        /// and its loading dots -- left running (the tour fails the lights meanwhile).
        public IEnumerator Boot()
        {
            Clear();
            yield return Wait(0.6f);
            Line("BIOS V1.02  (C) 1990");
            yield return Wait(0.5f);
            Line("");
            Line("MEMORY TEST     0K");
            for (int k = 64; k <= 640; k += 64) { Set(lines.Count - 1, $"MEMORY TEST   {k,3}K"); yield return Wait(0.07f); }
            Set(lines.Count - 1, "MEMORY TEST   640K OK");
            yield return Wait(0.3f);
            Line("EXTENDED     3072K OK");
            yield return Wait(0.5f);
            Line("DRIVE C:   120 MB");
            yield return Wait(0.8f);
            Line("");
            yield return Type("C:\\>", "DOORWAY", 9f, false);
            yield return Wait(0.4f);
            Line("LOADING DOORWAY");
            for (int k = 0; k < 10; k++) { yield return Wait(0.47f); Set(lines.Count - 1, "LOADING DOORWAY" + new string('.', k + 1)); }   // (user: 2 s longer)
        }

        /// DOORWAY's prompt in the dark, and then someone at the other end types.
        public IEnumerator Cli()
        {
            Clear();
            yield return Wait(0.5f);
            Line("DOORWAY  V2.0");
            Line("(C) 1992  R. SATO");
            Line("");
            yield return Wait(0.6f);
            Line("CHANNELS   14");
            yield return Wait(0.4f);
            Line("LINK       OPEN");
            Line("");
            yield return Wait(2.2f);   // the cursor, alone
            float said = Voice.Say("ren_who", "REN", "Who is this?", false, out bool voiced);
            yield return Type("REN: ", "Who is this?", 0f, true, 1f, voiced ? said : 0f);
        }

        /// Chiro answers him (she types; he types back from the other end of DOORWAY). `gap` > 0:
        /// that long before the line instead of the reading pause (the silence before "I think
        /// the computer pulled me in").
        public static readonly (bool ren, string text, float gap)[] Talk =
        {
            // (user, 2026-11-14: shorter -- "Ren's Computer Dialogue - Shorter.md"; Chiro's lines are
            // recorded and unchanged. Two of Ren's lines were merged into the one before them: their
            // slots stay, empty and skipped (Skip), so every line keeps its number -- the recordings
            // are named by it, talk_NN / thought_NN)
            (false, "Ren? It's Chiro. Where are you?", 0f),
            (true, "I'm not sure. I was testing my headset. Is it still Sunday?", 0f),
            (true, "", 0f),   // (merged into 1)
            (false, "No, Ren. It's 1999.", 0f),
            (true, "That's not funny. It's only been a few hours.", 0f),
            (false, "You've been gone for seven years.", 0f),
            (true, "Seven years? Chiro, I'm sorry. What happened to me?", 0f),
            (false, "You tell me. What do you remember?", 0f),
            (true, "I put on the headset... and the computer pulled me in.", 0f),   // the machine starts to go as he types it
            (true, "", 0f),   // (merged into 8; the machine fails here)
            (true, "Chiro, the machine's dying.", 0.6f),   // after the surge
            (false, "Can you get out?", 0f),
            (true, "I don't know how. But I could move. Another machine?", 0f),   // (he can't know she has a laptop -- she offers it)
            (false, "Yeah, I know what to do.", 0f),   // one button, no choice (OneButton); the recorded take's words (user, 2026-11-14)
        };

        /// A slot left empty when its line was merged into the one before: skipped wherever the talk plays.
        public static bool Skip(int i) => i >= 0 && i < Talk.Length && Talk[i].text.Length == 0;

        /// The machine fails (Fault) after this many lines (after "... the computer pulled me in").
        public static readonly int SurgeAfter = System.Array.FindIndex(Talk, l => l.text.Contains("computer pulled me in")) + 1;

        /// V2 of the talk (user, 2026-11-11: "Do it" -- reply choices; V1 kept to switch back to):
        /// at these of Chiro's lines the visitor picks what she says, two replies on the screen, a
        /// rest of the eyes on one. Both lead to the same next line from Ren; they change her tone.
        /// The first reply is the V1 line. DRAFT text (the team's to approve). False: V1, every line
        /// types itself. Script of both: the "Ren's PC dialogue, V1 and V2" doc.
        public static bool ReplyChoices = true;
        public static readonly (int at, string other)[] Replies =
        {
            (5, "Ren, I was twelve. I'm nineteen now."),
            (7, "Nobody knows. They stopped looking."),
        };

        /// Chiro's lines that wait for the visitor's one button, no choice (user, 2026-11-14: "there
        /// doesn't need to be an option A and B -- just an action button"): her line alone on the
        /// screen with its SAY pad.
        public static readonly int[] OneButtonAt = { 13 };
        public static bool OneButton(int i) => ReplyChoices && System.Array.IndexOf(OneButtonAt, i) >= 0 && i >= 0 && i < Talk.Length && !Talk[i].ren;

        /// The other reply Chiro could give at line `i` (V2), or null.
        public static string Alternative(int i)
        {
            if (!ReplyChoices || i < 0 || i >= Talk.Length || Talk[i].ren) return null;
            foreach (var r in Replies) if (r.at == i) return r.other;
            return null;
        }

        static string Who(bool ren) => ren ? "REN: " : "CHIRO: ";

        /// Line `i` of the talk, typed (Ren a little slower and more uneven than his sister). Ren's
        /// come after a pause to read the last line, shorter when the same one goes on. `chosen`:
        /// Chiro's other reply, picked on the screen (its voice `talk_NNb`, silent until recorded).
        public IEnumerator Say(int i, System.Action typing = null, float? pause = null, string chosen = null)
        {
            var (ren, text, gap) = Talk[i];
            string id = $"talk_{i:00}";
            if (chosen != null) { text = chosen; id += "b"; }
            rowsInUse = TalkRowsInUse;
            int prev = i - 1; while (prev >= 0 && Skip(prev)) prev--;   // (the line before, past any empty slot)
            string last = prev >= 0 ? Talk[prev].text : "Who is this?";
            bool lastRen = prev < 0 || Talk[prev].ren;
            yield return Wait(pause ?? (gap > 0f ? gap : ren == lastRen ? 0.9f : 1.0f + 0.03f * last.Length));
            gapNext = true;   // a little space above each message
            typing?.Invoke();
            float seconds = Voice.Say(id, ren ? "REN" : "CHIRO", text, false, out bool voiced);   // (the screen is its subtitle)
            // (a key a character as it types: KeySound)
            yield return Type(Who(ren), text, 0f, true, ren ? 0.7f : 0.55f, voiced ? seconds : 0f);
        }

        /// One character typed: Chiro's from his keyboard under her fingers (the space bar for a
        /// space); Ren's muffled and small, from inside the machine (this screen: his CRT or her
        /// laptop). The machine's own typing (the boot's DOORWAY) is silent.
        void KeySound(string prefix, char c)
        {
            if (prefix.StartsWith("CHIRO")) Sfx.Cue(c == ' ' ? "key_space" : "key", 0.75f, 1f, 0.05f);
            else if (prefix.StartsWith("REN")) Sfx.CueAt("key_far", transform.position, 0.8f, 1f, 0.06f, 0.8f, 6f);
        }

        // ------------------------------------------------------------------ Chiro's replies (V2)

        readonly List<ScreenButton> replyKeys = new List<ScreenButton>();
        readonly List<(int r0, int r1)> replyRows = new List<(int, int)>();
        int replyTotal;   // rows the offer takes at the bottom (the replies and the blank row between)
        float replyDrawn, replyArmAt;

        /// The reply picked (0 the first, 1 the second), -1 while the offer is up.
        public int Replied { get; private set; } = -1;
        /// The offer's buttons on the glass -- its SAY pads (the tour's task points at the first).
        public IReadOnlyList<ScreenButton> ReplyButtons => replyKeys;
        /// The pads can be used: the reading time is over.
        public bool RepliesLive { get; private set; }

        // (user, 2026-11-13: "before the player is able to complete reading, the gaze is ... selecting
        // it", reply B unread) The replies are plain text now -- reading them picks nothing -- and
        // each has a SAY pad on its right, the only target, which stays dim and can't be used
        // until there has been time to read both: ReadBase + ReadPerWord a word, at least ReadMin.
        public static float ReadBase = 0.8f, ReadPerWord = 0.26f, ReadMin = 2.5f;
        /// The replies' text keeps to the left (columns 0..ReplyTextCols-1); the pads stand in the
        /// columns from PadCol on, each at least PadRows tall (4 deg and more on a 27-inch screen,
        /// leaned in), a blank row between them.
        const int ReplyTextCols = 17, PadCol = 18, PadRows = 3;

        /// The seconds a visitor needs to read `options` (before the pads go live).
        public static float ReadSeconds(params string[] options)
        {
            int words = 0;
            foreach (var o in options) words += o.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries).Length;
            return Mathf.Max(ReadMin, ReadBase + ReadPerWord * words);
        }

        /// Chiro's turn with a choice: the replies, one under the other with a blank row between,
        /// each with its SAY pad on the glass to the right (a box; under the eyes it fills with the
        /// dwell). The pads go live after ReadSeconds. Picking one takes the offer off the screen;
        /// the tour then types the reply as her line (Say).
        public void OfferReplies(params string[] options)
        {
            ClearReplies();
            Replied = -1;
            RepliesLive = false;
            rowsInUse = TalkRowsInUse;
            var blocks = new List<List<string>>();
            foreach (var o in options)
            {
                var w = Wrap(o, ReplyTextCols - 3);
                while (w.Count < PadRows) w.Add("");   // every pad the same height
                blocks.Add(w);
            }
            int total = 0;
            for (int i = 0; i < blocks.Count; i++) total += blocks[i].Count + (i > 0 ? 1 : 0);
            // room for both, whole: the talk above scrolls off a whole message at a time first, and
            // the replies' own rows (" > ...", indented) are never taken for a message's wrapped
            // tail -- they were (user, 2026-11-14: with Ren's four-row question above, the first
            // reply scrolled away and its SAY pad hung off the top of the screen)
            int need = total * CellH + GapPx;
            while (lines.Count > 0 && Height() + need > rowsInUse * CellH)
            {
                lines.RemoveAt(0); gaps.RemoveAt(0);
                while (lines.Count > 0 && lines[0].StartsWith(" ")) { lines.RemoveAt(0); gaps.RemoveAt(0); }
            }
            gapNext = true;
            keepRows = true;
            for (int i = 0; i < blocks.Count; i++)
            {
                if (i > 0) Add("");
                for (int k = 0; k < blocks[i].Count; k++) Add(blocks[i][k] == "" ? "" : (k == 0 ? " > " : "   ") + blocks[i][k]);
            }
            keepRows = false;
            replyTotal = total;
            Show(); dirty = true;
            // the rows, counted from the end (Add may have scrolled the top away)
            int r = lines.Count - total;
            for (int i = 0; i < blocks.Count; i++)
            {
                if (i > 0) r++;   // the blank row
                int r0 = r, r1 = r + blocks[i].Count - 1;
                replyRows.Add((r0, r1));
                r = r1 + 1;
                int pick = i;
                // the box: a 7 mm margin round the pad (the default 12 mm made neighbours touch)
                var key = Button($"Ren's computer (reply {i + 1})", PadRect(i), "Say", options[i], () => PickReply(pick), 0.007f);
                key.live = false;
                key.GetComponent<Collider>().enabled = false;
                replyKeys.Add(key);
            }
            replyArmAt = Time.time + ReadSeconds(options);
        }

        /// Reply `i`'s SAY pad on the screen (pixels, top-down).
        RectInt PadRect(int i)
        {
            var (r0, r1) = replyRows[i];
            int x0 = X0 + PadCol * CellW - 6, x1 = W - 8;
            int top = RowTop(r0) - 4, bottom = RowTop(r1) + CellH + 1;
            return new RectInt(x0, top, x1 - x0, bottom - top);
        }

        void PickReply(int i)
        {
            if (Replied >= 0 || replyKeys.Count == 0 || !RepliesLive) return;
            Replied = i;
            ClearReplies();
        }

        /// The offer off the screen: its rows and its buttons.
        void ClearReplies()
        {
            foreach (var k in replyKeys) if (k) Destroy(k.gameObject);
            replyKeys.Clear(); replyRows.Clear();
            RepliesLive = false;
            if (replyTotal > 0)
            {
                int n = Mathf.Min(replyTotal, lines.Count);
                lines.RemoveRange(lines.Count - n, n); gaps.RemoveRange(gaps.Count - n, n);
                replyTotal = 0;
                dirty = true;
            }
        }

        /// The reading time over: the pads light up and can be used.
        void ArmReplies()
        {
            if (RepliesLive || replyKeys.Count == 0 || Time.time < replyArmAt) return;
            RepliesLive = true;
            foreach (var k in replyKeys) { if (!k) continue; k.live = true; k.GetComponent<Collider>().enabled = true; }
            dirty = true;
        }

        /// The top of row `r` on the screen (pixels, top-down), as Draw lays the rows out.
        int RowTop(int r)
        {
            int y = Y0;
            for (int k = 1; k <= r && k < gaps.Count; k++) { y += CellH; if (gaps[k]) y += GapPx; }
            return y;
        }

        /// The SAY pads: an outline and its word, dim while the visitor reads; then lit, and the
        /// one under the eyes filling with the dwell.
        void DrawPads()
        {
            if (!viewer) viewer = FindAnyObjectByType<PlayerController>();
            for (int i = 0; i < replyKeys.Count; i++)
            {
                var p = PadRect(i);
                int x = p.x, y = p.y;
                bool hot = RepliesLive && viewer && viewer.Hovered == replyKeys[i];
                float edge = RepliesLive ? 0.75f : 0.2f, fill = RepliesLive ? 0.1f : 0f, word = RepliesLive ? 1f : 0.3f;
                if (fill > 0f) Block(x, y, p.width, p.height, fill);
                if (hot) Block(x, y, Mathf.RoundToInt(p.width * Mathf.Max(0.02f, viewer.Dwell01)), p.height, 0.32f);
                Block(x, y, p.width, S, edge); Block(x, y + p.height - S, p.width, S, edge);
                Block(x, y, S, p.height, edge); Block(x + p.width - S, y, S, p.height, edge);
                const string Say = "> SAY";
                int tx = x + (p.width - Say.Length * CellW) / 2, ty = y + (p.height - 7 * S) / 2;
                for (int c = 0; c < Say.Length; c++) Glyph(Say[c], tx + c * CellW, ty, word);
            }
        }

        // ------------------------------------------------------------------ text

        public void Clear() { ClearReplies(); lines.Clear(); gaps.Clear(); gapNext = false; rowsInUse = Rows; Show(); dirty = true; }
        public void Line(string s) { Add(s); Show(); dirty = true; }

        /// A row at the bottom; the top ones scroll off while the rows (and their gaps) would
        /// stand taller than the rows in use.
        bool keepRows;

        void Add(string s)
        {
            bool gap = gapNext && lines.Count > 0;
            gapNext = false;
            while (lines.Count > 0 && Height() + CellH + (gap ? GapPx : 0) > rowsInUse * CellH) { lines.RemoveAt(0); gaps.RemoveAt(0); }
            // the talk scrolls whole messages: no message's wrapped tail is left at the top
            // (not while the replies are going up: OfferReplies has made room for them whole)
            if (rowsInUse == TalkRowsInUse && !keepRows)
                while (lines.Count > 0 && lines[0].StartsWith(" ")) { lines.RemoveAt(0); gaps.RemoveAt(0); }
            lines.Add(Fit(s)); gaps.Add(gap);
        }

        int Height() { int h = lines.Count * CellH; for (int r = 1; r < gaps.Count; r++) if (gaps[r]) h += GapPx; return h; }
        void Set(int i, string s) { if (i >= 0 && i < lines.Count) { lines[i] = Fit(s); dirty = true; } }

        /// Types `text` after `prefix` on a new line: at `cps` characters a second, or (human)
        /// with a person's rhythm -- uneven, a pause before a word, a longer one before the end
        /// (`pace` scales it: under 1 is quicker). Wrapped at word breaks onto rows indented
        /// under the text.
        public IEnumerator Type(string prefix, string text, float cps, bool human, float pace = 1f, float fit = 0f)
        {
            var rows = Wrap(text, Cols - prefix.Length);
            string pad = new string(' ', prefix.Length);
            int total = 0, typed = 0;
            foreach (var r in rows) total += r.Length;
            // typed in step with its voice (Voice): the rhythm kept, its length fitted to the clip
            // (within reason: a voice much quicker than fingers doesn't make a blur of it)
            float fitK = 1f;
            if (fit > 0f && human)
            {
                var dry = new System.Random(text.Length * 31 + 7);
                float natural = 0f; int n = 0;
                foreach (var r in rows)
                    for (int i = 0; i < r.Length; i++)
                    {
                        n++;
                        natural += (0.11f + (float)dry.NextDouble() * 0.16f) * pace;
                        if (i + 1 < r.Length ? r[i + 1] == ' ' : false) natural += 0.25f * pace;
                        if (n + 1 == total) natural += 0.45f * pace;
                    }
                fitK = Mathf.Clamp(fit / Mathf.Max(natural, 0.01f), 0.45f, 1.6f);
            }
            var rnd = new System.Random(text.Length * 31 + 7);
            for (int s = 0; s < rows.Count; s++)
            {
                string head = s == 0 ? prefix : pad;
                Line(head);
                int at = lines.Count - 1;   // after Line: it may have scrolled
                for (int i = 0; i < rows[s].Length; i++)
                {
                    Set(at, head + rows[s].Substring(0, i + 1));
                    KeySound(prefix, rows[s][i]);
                    typed++;
                    bool wordNext = i + 1 < rows[s].Length ? rows[s][i + 1] == ' ' : s + 1 < rows.Count;
                    float d = human ? (0.11f + (float)rnd.NextDouble() * 0.16f) * pace : 1f / Mathf.Max(cps, 1f);
                    if (human && wordNext) d += 0.25f * pace;
                    if (human && typed + 1 == total) d += 0.45f * pace;
                    yield return Wait(d * fitK);
                }
            }
        }

        /// Word wrap at `width` columns (a word longer than a row is cut).
        static List<string> Wrap(string text, int width)
        {
            var rows = new List<string>();
            string row = "";
            foreach (var word in text.Split(' '))
            {
                if (row.Length == 0) row = word;
                else if (row.Length + 1 + word.Length <= width) row += " " + word;
                else { rows.Add(row); row = word; }
                while (row.Length > width) { rows.Add(row.Substring(0, width)); row = row.Substring(width); }
            }
            rows.Add(row);
            return rows;
        }

        static string Fit(string s) => s.Length > Cols ? s.Substring(0, Cols) : s;
        static IEnumerator Wait(float s) { for (float t = 0; t < s; t += Time.deltaTime) yield return null; }

        // ------------------------------------------------------------------ the screen

        void Alloc()
        {
            if (tex) return;
            tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { name = "ren_terminal", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            px = new Color32[W * H]; lum = new float[W * H]; tmp = new float[W * H]; row = new float[W * H];
        }

        // editor snapshots: the preview's texture goes on the glass through a property block on
        // the renderer, never into the saved material (a preview left open once saved ren_screen
        // with no textures -- the tube glowed white before the PC was on)
        int previewSlot = -1;

        /// Editor snapshots: `text` on the glass (borrowing the shared screen material; EndPreview
        /// puts its standby picture back).
        public void Preview(params string[] text)
        {
            lines.Clear(); gaps.Clear(); rowsInUse = Rows;
            foreach (var t in text) Add(t);
            PreviewDraw();
        }

        /// Editor snapshots: the screen after the first `count` lines of the talk.
        public void PreviewTalk(int count)
        {
            FillTalk(count);
            PreviewDraw();
        }

        /// The talk over (the developer's jump to the laptop): its last screen, live on the glass.
        public void ShowTalkEnd()
        {
            FillTalk(Talk.Length);
            Show();
            dirty = true;
        }

        /// The screen's rows after DOORWAY's prompt and the first `count` lines of the talk.
        void FillTalk(int count)
        {
            lines.Clear(); gaps.Clear(); rowsInUse = Rows;
            foreach (var t in new[] { "DOORWAY  V2.0", "(C) 1992  R. SATO", "", "CHANNELS   14", "LINK       OPEN", "", "REN: Who is this?" }) Add(t);
            rowsInUse = TalkRowsInUse;
            for (int i = 0; i < count && i < Talk.Length; i++)
            {
                if (i == SurgeAfter) { gapNext = true; foreach (var f in FaultLines) Add(f); }
                if (Skip(i)) continue;
                string who = Who(Talk[i].ren), pad = new string(' ', who.Length);
                var w = Wrap(Talk[i].text, Cols - who.Length);
                gapNext = true;
                for (int k = 0; k < w.Count; k++) Add((k == 0 ? who : pad) + w[k]);
            }
        }

        void PreviewDraw(Color? emission = null)
        {
            Alloc();
            cursor = true;
            Draw();
            if (!screen) return;
            var mats = screen.sharedMaterials;
            for (int i = 0; i < mats.Length && previewSlot < 0; i++)
                if (mats[i] && mats[i].name.StartsWith(ScreenMaterial)) previewSlot = i;
            if (previewSlot < 0) return;
            var block = new MaterialPropertyBlock();
            block.SetTexture("_BaseMap", tex);
            block.SetTexture("_EmissionMap", tex);
            if (emission.HasValue || ScreenTint.HasValue) block.SetColor("_EmissionColor", emission ?? ScreenTint.Value);
            Dress(block);
            screen.SetPropertyBlock(block, previewSlot);
        }

        public void EndPreview()
        {
            if (screen && previewSlot >= 0) screen.SetPropertyBlock(null, previewSlot);
            previewSlot = -1; lines.Clear(); gaps.Clear(); rowsInUse = Rows;
            mode = Mode.Text; previewHot = -1f;
        }

        /// Puts the live texture on the glass (from here on the standby picture is gone).
        void Show()
        {
            if (shown) return;
            shown = true;
            Alloc();
            if (screen)
                foreach (var m in screen.materials)
                    if (m.name.StartsWith(ScreenMaterial))
                    {
                        m.SetTexture("_BaseMap", tex); m.SetTexture("_EmissionMap", tex);
                        if (ScreenTint.HasValue) m.SetColor("_EmissionColor", ScreenTint.Value);
                        Dress(m);
                        screenMat = m;   // the window in colour turns its tint white (TerminalGui)
                    }
            if (glow) baseGlow = glow.intensity;
        }

        void Update()
        {
            if (!shown) return;
            TickFailing();
            if (mode != Mode.Text) { GuiUpdate(); if (dirty) { Draw(); dirty = false; } return; }
            bool c = Frozen ? cursor : Mathf.Repeat(Time.time, 1.06f) < 0.53f;   // hung: the cursor stops where it is
            if (c != cursor) { cursor = c; dirty = true; }
            ArmReplies();
            if (replyKeys.Count > 0 && Time.time - replyDrawn > 1f / 30f) { dirty = true; replyDrawn = Time.time; }   // the pad under the eyes fills
            if (dirty) { Draw(); dirty = false; fxDrawn = Time.time; }
            else if (Sickly && Time.time - fxDrawn >= 1f / 30f) { Draw(false); fxDrawn = Time.time; }   // the failing picture moves on its own
        }

        float fxDrawn;
        int litNow;

        void Draw() => Draw(true);

        /// `text`: lay the rows out and blur them again (only when they change); else just the
        /// tube's picture of them -- the failing machine's bar and sags move every frame.
        void Draw(bool text)
        {
            if (mode != Mode.Text) { DrawGui(); return; }
            if (text) Raster();
            Compose();
            if (glow && baseGlow >= 0f) glow.intensity = baseGlow * (0.9f + 0.4f * Mathf.Clamp01(litNow / 400f)) * Brightness;
        }

        // the rows' strokes and their phosphor bleed into lum / tmp
        void Raster()
        {
            System.Array.Clear(lum, 0, lum.Length);
            int lit = 0, rowY = Y0, x0 = X0, lastY = Y0;
            for (int r = 0; r < lines.Count; r++)
            {
                if (r > 0 && gaps[r]) rowY += GapPx;
                for (int i = 0; i < lines[r].Length; i++) lit += Glyph(lines[r][i], x0 + i * CellW, rowY);
                lastY = rowY;
                rowY += CellH;
            }
            // the replies on offer (V2): their SAY pads
            if (replyKeys.Count > 0) DrawPads();
            // the block cursor after the last line's text (not under an offer: the pads stand there)
            if (cursor && replyKeys.Count == 0)
            {
                int col = lines.Count > 0 ? lines[lines.Count - 1].Length : 0;
                if (col < Cols) Block(x0 + col * CellW, lastY, 5 * S, 7 * S, 1f);
            }
            // phosphor bleed: a soft halo round the strokes
            Blur(lum, tmp, 2);
            litNow = lit;
            Strokes();
        }

        int Glyph(char ch, int x, int y, float v = 1f)
        {
            if (!Font.TryGetValue(ch, out var g)) return 0;
            int n = 0;
            for (int r = 0; r < 7; r++)
                for (int c = 0; c < 5; c++)
                    if (g[r][c] == '#') { Block(x + c * S, y + r * S, S, S, v); n++; }
            return n;
        }

        void Block(int x, int y, int w, int h, float v)
        {
            for (int j = Mathf.Max(0, y); j < y + h && j < H; j++)
                for (int i = Mathf.Max(0, x); i < x + w && i < W; i++) lum[j * W + i] = v;
        }

        void Blur(float[] src, float[] dst, int r)
        {
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float s = 0f; int n = 0;
                    for (int k = -r; k <= r; k++) { int xx = x + k; if (xx < 0 || xx >= W) continue; s += src[y * W + xx]; n++; }
                    row[y * W + x] = s / n;
                }
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float s = 0f; int n = 0;
                    for (int k = -r; k <= r; k++) { int yy = y + k; if (yy < 0 || yy >= H) continue; s += row[yy * W + x]; n++; }
                    dst[y * W + x] = s / n;
                }
        }

        // ------------------------------------------------------------------ the font (5 x 7, top row first)

        static readonly Dictionary<char, string[]> Font = new Dictionary<char, string[]>
        {
            { 'A', new[] { ".###.", "#...#", "#...#", "#####", "#...#", "#...#", "#...#" } },
            { 'B', new[] { "####.", "#...#", "#...#", "####.", "#...#", "#...#", "####." } },
            { 'C', new[] { ".###.", "#...#", "#....", "#....", "#....", "#...#", ".###." } },
            { 'D', new[] { "####.", "#...#", "#...#", "#...#", "#...#", "#...#", "####." } },
            { 'E', new[] { "#####", "#....", "#....", "####.", "#....", "#....", "#####" } },
            { 'F', new[] { "#####", "#....", "#....", "####.", "#....", "#....", "#...." } },
            { 'G', new[] { ".###.", "#...#", "#....", "#.###", "#...#", "#...#", ".####" } },
            { 'H', new[] { "#...#", "#...#", "#...#", "#####", "#...#", "#...#", "#...#" } },
            { 'I', new[] { ".###.", "..#..", "..#..", "..#..", "..#..", "..#..", ".###." } },
            { 'J', new[] { "..###", "...#.", "...#.", "...#.", "...#.", "#..#.", ".##.." } },
            { 'K', new[] { "#...#", "#..#.", "#.#..", "##...", "#.#..", "#..#.", "#...#" } },
            { 'L', new[] { "#....", "#....", "#....", "#....", "#....", "#....", "#####" } },
            { 'M', new[] { "#...#", "##.##", "#.#.#", "#.#.#", "#...#", "#...#", "#...#" } },
            { 'N', new[] { "#...#", "#...#", "##..#", "#.#.#", "#..##", "#...#", "#...#" } },
            { 'O', new[] { ".###.", "#...#", "#...#", "#...#", "#...#", "#...#", ".###." } },
            { 'P', new[] { "####.", "#...#", "#...#", "####.", "#....", "#....", "#...." } },
            { 'Q', new[] { ".###.", "#...#", "#...#", "#...#", "#.#.#", "#..#.", ".##.#" } },
            { 'R', new[] { "####.", "#...#", "#...#", "####.", "#.#..", "#..#.", "#...#" } },
            { 'S', new[] { ".####", "#....", "#....", ".###.", "....#", "....#", "####." } },
            { 'T', new[] { "#####", "..#..", "..#..", "..#..", "..#..", "..#..", "..#.." } },
            { 'U', new[] { "#...#", "#...#", "#...#", "#...#", "#...#", "#...#", ".###." } },
            { 'V', new[] { "#...#", "#...#", "#...#", "#...#", "#...#", ".#.#.", "..#.." } },
            { 'W', new[] { "#...#", "#...#", "#...#", "#.#.#", "#.#.#", "#.#.#", ".#.#." } },
            { 'X', new[] { "#...#", "#...#", ".#.#.", "..#..", ".#.#.", "#...#", "#...#" } },
            { 'Y', new[] { "#...#", "#...#", ".#.#.", "..#..", "..#..", "..#..", "..#.." } },
            { 'Z', new[] { "#####", "....#", "...#.", "..#..", ".#...", "#....", "#####" } },
            { 'a', new[] { ".....", ".....", ".###.", "....#", ".####", "#...#", ".####" } },
            { 'b', new[] { "#....", "#....", "#.##.", "##..#", "#...#", "#...#", "####." } },
            { 'c', new[] { ".....", ".....", ".###.", "#....", "#....", "#...#", ".###." } },
            { 'd', new[] { "....#", "....#", ".##.#", "#..##", "#...#", "#...#", ".####" } },
            { 'e', new[] { ".....", ".....", ".###.", "#...#", "#####", "#....", ".###." } },
            { 'f', new[] { "..##.", ".#..#", ".#...", "###..", ".#...", ".#...", ".#..." } },
            { 'g', new[] { ".....", ".####", "#...#", "#...#", ".####", "....#", ".###." } },
            { 'h', new[] { "#....", "#....", "#.##.", "##..#", "#...#", "#...#", "#...#" } },
            { 'i', new[] { "..#..", ".....", ".##..", "..#..", "..#..", "..#..", ".###." } },
            { 'j', new[] { "...#.", ".....", "..##.", "...#.", "...#.", "#..#.", ".##.." } },
            { 'k', new[] { "#....", "#....", "#..#.", "#.#..", "##...", "#.#..", "#..#." } },
            { 'l', new[] { ".##..", "..#..", "..#..", "..#..", "..#..", "..#..", ".###." } },
            { 'm', new[] { ".....", ".....", "##.#.", "#.#.#", "#.#.#", "#...#", "#...#" } },
            { 'n', new[] { ".....", ".....", "#.##.", "##..#", "#...#", "#...#", "#...#" } },
            { 'o', new[] { ".....", ".....", ".###.", "#...#", "#...#", "#...#", ".###." } },
            { 'p', new[] { ".....", ".....", "####.", "#...#", "####.", "#....", "#...." } },
            { 'q', new[] { ".....", ".....", ".##.#", "#..##", ".####", "....#", "....#" } },
            { 'r', new[] { ".....", ".....", "#.##.", "##..#", "#....", "#....", "#...." } },
            { 's', new[] { ".....", ".....", ".###.", "#....", ".###.", "....#", "####." } },
            { 't', new[] { ".#...", ".#...", "###..", ".#...", ".#...", ".#..#", "..##." } },
            { 'u', new[] { ".....", ".....", "#...#", "#...#", "#...#", "#..##", ".##.#" } },
            { 'v', new[] { ".....", ".....", "#...#", "#...#", "#...#", ".#.#.", "..#.." } },
            { 'w', new[] { ".....", ".....", "#...#", "#...#", "#.#.#", "#.#.#", ".#.#." } },
            { 'x', new[] { ".....", ".....", "#...#", ".#.#.", "..#..", ".#.#.", "#...#" } },
            { 'y', new[] { ".....", ".....", "#...#", "#...#", ".####", "....#", ".###." } },
            { 'z', new[] { ".....", ".....", "#####", "...#.", "..#..", ".#...", "#####" } },
            { '0', new[] { ".###.", "#...#", "#..##", "#.#.#", "##..#", "#...#", ".###." } },
            { '1', new[] { "..#..", ".##..", "..#..", "..#..", "..#..", "..#..", ".###." } },
            { '2', new[] { ".###.", "#...#", "....#", "...#.", "..#..", ".#...", "#####" } },
            { '3', new[] { "#####", "...#.", "..#..", "...#.", "....#", "#...#", ".###." } },
            { '4', new[] { "...#.", "..##.", ".#.#.", "#..#.", "#####", "...#.", "...#." } },
            { '5', new[] { "#####", "#....", "####.", "....#", "....#", "#...#", ".###." } },
            { '6', new[] { "..##.", ".#...", "#....", "####.", "#...#", "#...#", ".###." } },
            { '7', new[] { "#####", "....#", "...#.", "..#..", ".#...", ".#...", ".#..." } },
            { '8', new[] { ".###.", "#...#", "#...#", ".###.", "#...#", "#...#", ".###." } },
            { '9', new[] { ".###.", "#...#", "#...#", ".####", "....#", "...#.", ".##.." } },
            { '.', new[] { ".....", ".....", ".....", ".....", ".....", ".##..", ".##.." } },
            { ',', new[] { ".....", ".....", ".....", ".....", ".##..", "..#..", ".#..." } },
            { ':', new[] { ".....", ".##..", ".##..", ".....", ".##..", ".##..", "....." } },
            { '?', new[] { ".###.", "#...#", "....#", "...#.", "..#..", ".....", "..#.." } },
            { '!', new[] { "..#..", "..#..", "..#..", "..#..", "..#..", ".....", "..#.." } },
            { '>', new[] { ".#...", "..#..", "...#.", "....#", "...#.", "..#..", ".#..." } },
            { '<', new[] { "...#.", "..#..", ".#...", "#....", ".#...", "..#..", "...#." } },
            { '-', new[] { ".....", ".....", ".....", "#####", ".....", ".....", "....." } },
            { '%', new[] { "##...", "##..#", "...#.", "..#..", ".#...", "#..##", "...##" } },
            { '_', new[] { ".....", ".....", ".....", ".....", ".....", ".....", "#####" } },
            { '(', new[] { "...#.", "..#..", ".#...", ".#...", ".#...", "..#..", "...#." } },
            { ')', new[] { ".#...", "..#..", "...#.", "...#.", "...#.", "..#..", ".#..." } },
            { '/', new[] { ".....", "....#", "...#.", "..#..", ".#...", "#....", "....." } },
            { '\\', new[] { ".....", "#....", ".#...", "..#..", "...#.", "....#", "....." } },
            { '\'', new[] { ".##..", "..#..", ".#...", ".....", ".....", ".....", "....." } },
            { '=', new[] { ".....", ".....", "#####", ".....", "#####", ".....", "....." } },
        };
    }
}
