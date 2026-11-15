using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using A = LastLogin.FuseBoxArt;

namespace LastLogin
{
    /// The fuse box's task, played with the eyes alone, on the opened box (Inventory's puzzle
    /// panel, 1012 x 850 at 1080p; the pictures are FuseBoxArt's -- the user's references: a
    /// consumer unit's parts, old porcelain fuses, knife switches on steel plates -- painted
    /// like the house).
    /// Two steps:
    ///  1. The fuse: one of the three porcelain fuses has been pulled and lies in the bottom of
    ///     its tray, its holder bare. Resting the gaze on the fuse (or on the empty holder)
    ///     pushes it back in -- a spark at the contacts.
    ///  2. The rooms: a knife switch per room below (HALL, STAIRS, UPSTAIRS, KITCHEN),
    ///     dead while the fuse is out; resting on one throws it up and lights its pilot lamp.
    /// Every room on: the power comes back (Done, a beat after the last lever lands). The
    /// instructions card under the meter ticks the steps off. A click does the same as a full dwell.
    ///
    /// Eye-tracker sizing (px at 1080p): the fuse's zone takes in the lying fuse (200 x 160)
    /// and its holder (140 x 220); each lever 224 x 308 (plate and label); dwells 0.8 s (the
    /// fuse) and 0.7 s (a lever), 0.25 s slips forgiven. Whatever can be used glows amber (a
    /// slow pulse); the glow brightens with the dwell.
    public class FusePuzzle
    {
        public static readonly string[] Rooms = { "HALL", "STAIRS", "UPSTAIRS", "KITCHEN" };
        const int N = 4;
        const float FuseDwell = 0.8f, LeverDwell = 0.7f, Grace = 0.25f;
        const float PlugTime = 0.5f, ThrowTime = 0.32f, Settle = 0.8f, SparkTime = 0.3f;
        const int MeterStart = 8;   // the red drum's digit before any room is on
        static readonly Color Amber = Hex("#FFB04A"), LampOff = Hex("#4A2418"), Ink = Hex("#2A2520");
        static readonly Color Faded = Hex("#6F6557"), Heading = Hex("#9A3326");

        readonly RawImage panel;
        readonly RectTransform rect;
        RawImage fuse, fuseShadow, fuseRim, holderRim, spark, tick1, tick2;
        readonly RawImage[] leverRims = new RawImage[N], frames = new RawImage[N], bolts = new RawImage[N], lenses = new RawImage[N], blooms = new RawImage[N];
        Text step1, step2, redDrum;

        bool fuseIn;
        float plug = -1f;                                   // 0..1 through the push, -1 not started
        readonly bool[] on = new bool[N];
        readonly float[] swing = new float[N];              // a lever: -1 down (off) .. +1 up (on)
        readonly float[] thrown = new float[N];             // seconds into its throw, -1 not thrown
        readonly float[] lit = new float[N];                // seconds since its lamp lit, -1 dark
        float allOnAt = -1f, sparkT = -1f;
        int shownCount = -1;
        int hot = -1;
        float dwell, offTarget;

        // ------------------------------------------------------------------ state

        public bool FuseIn => fuseIn;
        public bool RoomOn(int room) => on[room];
        public bool AllRoomsOn { get { for (int r = 0; r < N; r++) if (!on[r]) return false; return true; } }
        /// Every lever is up and has settled: the power comes back.
        public bool Done => allOnAt >= 0f && Time.unscaledTime - allOnAt > Settle;
        public bool Hot => hot >= 0;
        public float Dwell01 => hot < 0 ? 0f : Mathf.Clamp01(dwell / DwellFor(hot));

        // targets: 0 the fuse (lying in the tray, or its empty holder), 10..13 the room levers
        static float DwellFor(int t) => t == 0 ? FuseDwell : LeverDwell;
        static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

        // ------------------------------------------------------------------ build

        public FusePuzzle(RawImage panel, Font font)
        {
            this.panel = panel;
            rect = panel.rectTransform;
            Prepare();
            // the printing on the box: the rooms' labels, the meter's drums, the instructions
            for (int r = 0; r < N; r++)
            {
                roomLabels[r] = Label("Label " + Rooms[r], font, new Vector2(A.SwitchX[r] + A.LabelDX, A.LabelY - 1), new Vector2(A.LabelHX * 2, A.LabelHY * 2), 25, FontStyle.Bold, TextAnchor.MiddleCenter, Ink);
                roomLabels[r].text = Rooms[r];
            }
            string drums = "04172";
            for (int i = 0; i < A.Drums; i++)
            {
                var d = Label("Drum " + i, font, new Vector2(A.DrumX(i), A.DrumY), new Vector2(A.DrumW, 56), 36, FontStyle.Bold, TextAnchor.MiddleCenter, Hex("#EEE7D6"));
                if (i < drums.Length) d.text = drums[i].ToString(); else redDrum = d;
            }
            Label("kWh", font, new Vector2(A.MeterX + 128, A.MeterY - A.MeterHY + 18), new Vector2(80, 24), 16, FontStyle.Bold, TextAnchor.MiddleCenter, Hex("#4A463F")).text = "kWh";
            Label("Heading", font, new Vector2(A.CardX, A.HeadY), new Vector2(300, 32), 23, FontStyle.Bold, TextAnchor.MiddleCenter, Heading).text = "INSTRUCTIONS";
            const float TextL = A.CheckX + 24f, TextR = A.CardX + A.CardHX - 36f;
            var box = new Vector2(TextR - TextL, 32);
            step1 = Label("Step 1", font, new Vector2((TextL + TextR) / 2f, A.Step1Y), box, 20, FontStyle.Bold, TextAnchor.MiddleLeft, Ink);
            step1.text = "Plug the fuse back in";
            step2 = Label("Step 2", font, new Vector2((TextL + TextR) / 2f, A.Step2Y), box, 20, FontStyle.Normal, TextAnchor.MiddleLeft, Faded);
            var note = Label("Note", font, new Vector2(A.CardX, A.NoteY), new Vector2(A.CardHX * 2 - 64, 46), 18, FontStyle.Italic, TextAnchor.MiddleCenter, Hex("#4F463C"));
            note.text = "Rest your eyes on a part to use it.\nA lit lamp means the room is on.";

            // the moving parts, back to front
            holderRim = Piece("Holder glow", Rim(1), new Vector2(A.HolderX[A.Missing], A.HolderY + 2));
            fuseShadow = Piece("Fuse shadow", Tex(ref carrierShadowTex, A.CarrierShadow, "fusebox_fuse_shadow"), Vector2.zero);
            fuseRim = Piece("Fuse glow", Rim(0), Vector2.zero);
            fuse = Piece("Fuse", Tex(ref carrierTex, A.Carrier, "fusebox_fuse"), Vector2.zero);
            for (int r = 0; r < N; r++)
            {
                var at = new Vector2(A.SwitchX[r], A.SwitchY);
                leverRims[r] = Piece("Lever glow " + r, Rim(2), at);
                frames[r] = Piece("Lever " + r, Tex(ref frameTex, A.Frame, "fusebox_lever"), at);
                frames[r].rectTransform.pivot = new Vector2(0.5f, A.FramePivotY);
                bolts[r] = Piece("Pivot " + r, Tex(ref boltsTex, A.PivotBolts, "fusebox_pivot"), at);
                bolts[r].color = Shade(at);
                var lamp = new Vector2(A.SwitchX[r] + A.LampDX, A.LabelY);
                lenses[r] = Piece("Lamp " + r, Tex(ref lensTex, A.Lens, "fusebox_lens"), lamp);
                blooms[r] = Piece("Lamp glow " + r, Tex(ref glowTex, () => A.Glow(96), "fusebox_glow"), lamp);
            }
            // each lever says what it is now and which way it goes (instructions P8): ON and OFF
            // stamped on the plate, the true one lit; chevrons climbing the plate while it's live
            for (int r = 0; r < N; r++)
            {
                stateOn[r] = Label("On " + r, font, new Vector2(A.SwitchX[r] - 62f, A.SwitchY + 96f), new Vector2(64, 30), 24, FontStyle.Bold, TextAnchor.MiddleCenter, Ink);
                stateOn[r].text = "ON";
                stateOff[r] = Label("Off " + r, font, new Vector2(A.SwitchX[r] - 58f, A.SwitchY - 96f), new Vector2(72, 30), 24, FontStyle.Bold, TextAnchor.MiddleCenter, Ink);
                stateOff[r].text = "OFF";
                chevronA[r] = Piece("Chevron " + r, Tex(ref chevronTex, A.Chevron, "fusebox_chevron"), new Vector2(A.SwitchX[r], A.SwitchY + 36f));
                chevronB[r] = Piece("Chevron high " + r, chevronTex, new Vector2(A.SwitchX[r], A.SwitchY + 72f));
            }
            spark = Piece("Spark", Tex(ref sparkTex, A.Spark, "fusebox_spark"), Vector2.zero);
            tick1 = Piece("Tick 1", Tex(ref tickTex, A.Tick, "fusebox_tick"), new Vector2(A.CheckX + 2, A.Step1Y + 3));
            tick2 = Piece("Tick 2", tickTex, new Vector2(A.CheckX + 2, A.Step2Y + 3));
            Clear();   // the box's picture comes with the first round (Reset): it may still be drawing
        }

        /// A new round: the fuse lying in the tray, every lever down, every lamp dark.
        public void Reset()
        {
            panel.texture = Background();
            Clear();
        }

        void Clear()
        {
            fuseIn = false; plug = -1f;
            for (int r = 0; r < N; r++) { on[r] = false; swing[r] = -1f; thrown[r] = -1f; lit[r] = -1f; }
            allOnAt = -1f; sparkT = -1f;
            hot = -1; dwell = 0f; offTarget = 0f;
            Draw();
        }

        // ------------------------------------------------------------------ play

        /// One frame: the pointer (screen pixels), a click, unscaled dt.
        public void Tick(Vector2 screen, bool click, float dt)
        {
            bool onPanel = RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, screen, null, out var p);
            int t = onPanel && allOnAt < 0f ? TargetAt(p) : -1;
            if (t >= 0 && click) { Fire(t); hot = -1; dwell = 0f; }
            else
            {
                if (t >= 0 && t == hot) { dwell += dt; offTarget = 0f; }
                else if (t >= 0) { hot = t; dwell = dt; offTarget = 0f; }
                else if (hot >= 0 && (offTarget += dt) > Grace) { hot = -1; dwell = 0f; }
                if (hot >= 0 && dwell >= DwellFor(hot)) { Fire(hot); hot = -1; dwell = 0f; }
            }
            Advance(dt);
            Draw();
        }

        int TargetAt(Vector2 p)
        {
            if (!fuseIn)
            {
                if (plug >= 0f) return -1;   // on its way in
                // (not reaching the screen centre, where the viewer puts the mouse on opening)
                bool onFuse = Mathf.Abs(p.x - A.LooseX) < 100f && Mathf.Abs(p.y - A.LooseY) < 80f;
                bool onHolder = Mathf.Abs(p.x - A.HolderX[A.Missing]) < 70f && Mathf.Abs(p.y - A.HolderY) < 110f;
                return onFuse || onHolder ? 0 : -1;
            }
            for (int r = 0; r < N; r++)
                if (!on[r] && Mathf.Abs(p.x - A.SwitchX[r]) < 112f && Mathf.Abs(p.y - (A.SwitchY + 22f)) < A.SwHY + 29f) return 10 + r;   // plate and label
            return -1;
        }

        void Fire(int t)
        {
            if (t == 0) { if (plug < 0f) { plug = 0f; Sfx.Cue("cable_handle", 0.45f, 1.25f); } return; }   // the fuse lifted from the tray
            int r = t - 10;
            if (on[r]) return;
            on[r] = true; thrown[r] = 0f;
        }

        void Advance(float dt)
        {
            if (plug >= 0f && !fuseIn)
            {
                plug = Mathf.Min(1f, plug + dt / PlugTime);
                if (plug >= 1f) { fuseIn = true; Sfx.Cue("fuse_insert", 0.9f); Sfx.Cue("spark", 0.4f, 1.1f, 0.05f); Sparks(new Vector2(A.HolderX[A.Missing], A.HolderY - A.CarHY + 4f)); }
            }
            for (int r = 0; r < N; r++)
            {
                if (thrown[r] >= 0f && swing[r] < 1f)
                {
                    thrown[r] += dt;
                    float k = Mathf.Clamp01(thrown[r] / ThrowTime);
                    swing[r] = Mathf.Lerp(-1f, 1f, k * k * (3f - 2f * k));
                    if (k >= 1f) { swing[r] = 1f; lit[r] = 0f; Sfx.Cue("breaker_on", 0.9f, 1f, 0.03f); Sfx.Cue("spark", 0.3f, 1.15f, 0.05f); Sfx.CueLater("meter_tick", 0.18f, 0.8f); Sparks(new Vector2(A.SwitchX[r] - A.ArmX, A.SwitchY + 70f)); }
                }
                else if (lit[r] >= 0f) lit[r] += dt;
            }
            if (allOnAt < 0f && AllRoomsOn)
            {
                bool settled = true;
                for (int r = 0; r < N; r++) settled &= swing[r] >= 1f;
                if (settled) allOnAt = Time.unscaledTime;
            }
            if (sparkT >= 0f) { sparkT += dt; if (sparkT > SparkTime) sparkT = -1f; }
        }

        void Sparks(Vector2 at)
        {
            sparkT = 0f;
            spark.rectTransform.anchoredPosition = at;
            spark.rectTransform.localRotation = Quaternion.Euler(0, 0, Random.Range(0f, 60f));
        }

        /// Tests and harnesses: the fuse in, every room on, settled.
        public void SolveAll()
        {
            fuseIn = true; plug = 1f;
            for (int r = 0; r < N; r++) { on[r] = true; swing[r] = 1f; thrown[r] = ThrowTime; lit[r] = 1f; }
            allOnAt = Time.unscaledTime - Settle - 0.1f;
            hot = -1; dwell = 0f;
            Draw();
        }

        /// Editor snapshots: the fuse in or out, the first `rooms` levers up, the gaze resting
        /// on `target` (0 the fuse, 10 + r a lever, -1 none) `dwell01` of the way.
        public void Preview(bool fuseInPlace, int rooms, int target, float dwell01)
        {
            Reset();
            if (fuseInPlace) { fuseIn = true; plug = 1f; }
            for (int r = 0; r < rooms && r < N; r++) { on[r] = true; swing[r] = 1f; thrown[r] = ThrowTime; lit[r] = 1f; }
            hot = target; dwell = target >= 0 ? dwell01 * DwellFor(target) : 0f;
            Draw();
        }

        /// On screen (pixels), for scripted gazes: the lying fuse, its empty holder, a room's lever.
        public Vector2 FuseScreen => ScreenAt(new Vector2(A.LooseX, A.LooseY));
        public Vector2 HolderScreen => ScreenAt(new Vector2(A.HolderX[A.Missing], A.HolderY));
        public Vector2 LeverScreen(int room) => ScreenAt(new Vector2(A.SwitchX[room], A.SwitchY));
        Vector2 ScreenAt(Vector2 local) => RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(local));

        // ------------------------------------------------------------------ drawing

        void Draw()
        {
            float time = Time.unscaledTime, pulse = 0.5f + 0.5f * Mathf.Sin(time * 3.2f);
            float k = Dwell01;
            // the fuse: lying in the tray; lifted, turned upright and pushed home; seated
            Vector2 loose = new Vector2(A.LooseX, A.LooseY), home = new Vector2(A.HolderX[A.Missing], A.HolderY);
            float e = fuseIn ? 1f : plug < 0f ? 0f : 1f - (1f - plug) * (1f - plug) * (1f - plug);
            float lift = Mathf.Sin(Mathf.PI * e);
            var at = Vector2.Lerp(loose, home, e);
            float turn = Mathf.Lerp(A.LooseRot, 0f, Mathf.Clamp01(e * 1.35f));
            Place(fuse, at, turn, 1f + 0.12f * lift);
            fuse.color = Shade(at);
            Place(fuseRim, at, turn, 1f + 0.12f * lift);
            Place(fuseShadow, at + new Vector2(6f + 12f * lift, -8f - 16f * lift), turn, 1f + 0.2f * lift);
            fuseShadow.color = new Color(1f, 1f, 1f, 1f - 0.4f * lift);
            bool fuseLive = !fuseIn && plug < 0f;
            float fuseGlow = !fuseLive ? 0f : hot == 0 ? 0.55f + 0.45f * k : 0.2f + 0.2f * pulse;
            fuseRim.color = WithAlpha(Amber, fuseGlow);
            holderRim.color = WithAlpha(Amber, fuseGlow * 0.8f);

            // the levers: dead until the fuse is in, then each glows until it is thrown
            int count = 0;
            for (int r = 0; r < N; r++)
            {
                if (on[r]) count++;
                bool live = fuseIn && !on[r];
                bool hovered = hot == 10 + r;
                float glow = !live ? 0f : hovered ? 0.7f + 0.3f * k : 0.2f + 0.16f * pulse;
                leverRims[r].color = WithAlpha(Amber, glow);
                leverRims[r].rectTransform.localScale = Vector3.one * (hovered ? 1.03f : 1f);
                float reach = Reach(swing[r]);
                float meet = hovered ? 1f + 0.05f + 0.05f * k : 1f;                                            // it comes to meet the eye
                frames[r].rectTransform.localScale = new Vector3((1f + 0.1f * (1f - Mathf.Abs(reach))) * meet, reach * meet, 1f);   // nearer mid-throw
                roomLabels[r].color = hovered ? HotInk : Ink;
                bool isOn = swing[r] >= 1f;
                stateOn[r].color = isOn ? OnLit : Faint;
                stateOff[r].color = isOn ? Faint : live || !fuseIn ? OffLit : Faint;
                // climbing: the lower chevron then the upper, brighter under the gaze
                float climb = Mathf.Repeat(time * 1.1f, 1f), arrows = live ? (hovered ? 0.95f : 0.55f) : 0f;
                chevronA[r].color = WithAlpha(Color.white, arrows * Mathf.Clamp01(1f - Mathf.Abs(climb - 0.3f) * 2.4f));
                chevronB[r].color = WithAlpha(Color.white, arrows * Mathf.Clamp01(1f - Mathf.Abs(climb - 0.7f) * 2.4f));
                frames[r].color = Shade(new Vector2(A.SwitchX[r], A.SwitchY));
                // the pilot lamp catches with a flicker
                bool bright = lit[r] >= 0f && !(lit[r] > 0.05f && lit[r] < 0.11f);
                lenses[r].color = bright ? Amber : LampOff;
                blooms[r].color = WithAlpha(Amber, bright ? 0.7f + 0.05f * Mathf.Sin(time * 9f + r) : 0f);
            }
            if (count != shownCount)
            {
                shownCount = count;
                redDrum.text = ((MeterStart + count) % 10).ToString();
                step2.text = $"Switch on each room  {count}/{N}";
            }

            float s = sparkT < 0f ? 0f : sparkT / SparkTime;
            spark.color = WithAlpha(Color.white, sparkT < 0f ? 0f : 1f - s * s);
            spark.rectTransform.localScale = Vector3.one * (0.45f + 0.8f * s);

            // the instructions: the step in hand dark and bold, done ones ticked and faded
            bool all = count == N;
            tick1.enabled = fuseIn; tick2.enabled = all;
            Style(step1, fuseIn ? Faded : Ink, !fuseIn);
            Style(step2, all ? Faded : fuseIn ? Ink : Faded, fuseIn && !all);
        }

        static void Style(Text t, Color c, bool current)
        {
            t.color = c;
            t.fontStyle = current ? FontStyle.Bold : FontStyle.Normal;
        }

        static void Place(RawImage img, Vector2 at, float deg, float scale)
        {
            img.rectTransform.anchoredPosition = at;
            img.rectTransform.localRotation = Quaternion.Euler(0, 0, deg);
            img.rectTransform.localScale = Vector3.one * scale;
        }

        /// A lever's throw t (-1 down .. +1 up) as its on-screen reach: an eased swing toward the
        /// viewer and away (sin of the throw angle), never quite flat.
        static float Reach(float t)
        {
            float r = Mathf.Sin(Mathf.Clamp(t, -1f, 1f) * Mathf.PI / 2f);
            return Mathf.Abs(r) < 0.08f ? (r < 0 ? -0.08f : 0.08f) : r;
        }

        /// The torch's light at a moving piece (the background has it baked in).
        static Color Shade(Vector2 at) { var v = A.Torch(at.x, at.y); return new Color(v.r, v.g, v.b, 1f); }
        static Color WithAlpha(Color c, float a) { c.a = a; return c; }

        // ------------------------------------------------------------------ pictures

        // drawn once per session, shared by every puzzle panel (edit-mode snapshots rebuild the UI)
        static Texture2D bgTex, carrierTex, carrierShadowTex, frameTex, boltsTex, lensTex, glowTex, sparkTex, tickTex, chevronTex;
        readonly Text[] roomLabels = new Text[N], stateOn = new Text[N], stateOff = new Text[N];
        readonly RawImage[] chevronA = new RawImage[N], chevronB = new RawImage[N];
        static readonly Color HotInk = new Color(0.55f, 0.17f, 0.05f), OnLit = new Color(0.55f, 1f, 0.62f), OffLit = new Color(0.98f, 0.5f, 0.36f), Faint = new Color(1f, 1f, 1f, 0.2f);
        static readonly Texture2D[] rimTex = new Texture2D[3];
        static Task<byte[]> bgJob;

        /// Starts drawing the box on a worker thread (the art makes no Unity calls), so the scene's
        /// first frame doesn't wait for it; the first puzzle shown takes it (or waits for it).
        public static void Prepare()
        {
            if (bgTex == null && bgJob == null) bgJob = Task.Run(() => Bytes(A.Background()));
        }

        static Texture2D Background()
        {
            if (bgTex) return bgTex;
            if (bgJob == null) Prepare();
            bgTex = NewTex(A.W, A.H, "fusebox_background");
            bgTex.LoadRawTextureData(bgJob.Result);
            bgTex.Apply(false, true);
            bgJob = null;
            return bgTex;
        }

        Texture2D Rim(int which)
        {
            if (rimTex[which]) return rimTex[which];
            var img = which == 0 ? A.Rim(A.CarHX, A.CarHY, 15, 16) : which == 1 ? A.Rim(36, 68, 8, 14) : A.Rim(A.SwHX, A.SwHY, 7, 18);
            return rimTex[which] = Make(img, "fusebox_glow_" + which);
        }

        static Texture2D Tex(ref Texture2D cache, System.Func<PaintKit.Img> draw, string name)
        {
            if (!cache) cache = Make(draw(), name);
            return cache;
        }

        static Texture2D Make(PaintKit.Img img, string name)
        {
            var t = NewTex(img.W, img.H, name);
            t.LoadRawTextureData(Bytes(img));
            t.Apply(false, true);
            return t;
        }

        static Texture2D NewTex(int w, int h, string name) =>
            new Texture2D(w, h, TextureFormat.RGBA32, false) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };

        /// RGBA32 bytes, row 0 at the bottom (the art's order is the texture's).
        static byte[] Bytes(PaintKit.Img img)
        {
            var b = new byte[img.W * img.H * 4];
            for (int k = 0; k < b.Length; k++)
            {
                float v = img.Px[k];
                b[k] = (byte)(v <= 0f ? 0 : v >= 1f ? 255 : (int)(v * 255f + 0.5f));
            }
            return b;
        }

        RawImage Piece(string name, Texture tex, Vector2 at)
        {
            var img = new GameObject(name, typeof(RectTransform)).AddComponent<RawImage>();
            img.rectTransform.SetParent(rect, false);
            img.gameObject.layer = 5;
            img.texture = tex; img.raycastTarget = false;
            img.rectTransform.anchorMin = img.rectTransform.anchorMax = img.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            img.rectTransform.sizeDelta = tex ? new Vector2(tex.width, tex.height) : Vector2.zero;
            img.rectTransform.anchoredPosition = at;
            return img;
        }

        Text Label(string name, Font font, Vector2 at, Vector2 box, int size, FontStyle style, TextAnchor anchor, Color c)
        {
            var t = new GameObject(name, typeof(RectTransform)).AddComponent<Text>();
            t.rectTransform.SetParent(rect, false);
            t.gameObject.layer = 5;
            t.font = font; t.fontSize = size; t.fontStyle = style; t.alignment = anchor; t.color = c;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            t.rectTransform.anchorMin = t.rectTransform.anchorMax = t.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            t.rectTransform.anchoredPosition = at; t.rectTransform.sizeDelta = box;
            return t;
        }
    }
}
