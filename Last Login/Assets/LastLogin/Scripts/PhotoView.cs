using UnityEngine;
using UnityEngine.UI;
using K = LastLogin.PaintKit;

namespace LastLogin
{
    /// The item viewer for a FramedPhoto (Inventory.ShowPhoto), played with the eyes alone:
    ///  1. Wipe: a thin film of dust lies on the glass -- heavier along the frame, a few specks
    ///     and fibres. Wherever the gaze rests or passes it comes off at once, completely (a round
    ///     brush at the pointer, a soft rim; user: one look at a point clears it -- it used to take
    ///     ~0.4 s and leave faint streaks). Once `wipeEnough` of the
    ///     print is clear (a little, not all of it) the question comes up.
    ///  2. Ask: the question ("Point out your brother"). Resting the gaze on a person for 1.2 s
    ///     points them out; while it rests, the photo begins to go out of focus round them.
    ///     Someone else: Chiro's line for them ("That's me."), then the question again (they
    ///     can't be picked again until the eye has left them).
    ///  3. The right one: Chiro's line ("Ren."), a held beat in which only he stays in focus --
    ///     the rest of the photo soft, a gentle warm vignette round him over the room (user: no
    ///     ring, nothing goes dark; just her eyes on her brother) -- then Done: Inventory puts
    ///     the photo back where it was found.
    /// Picked up again after that: just the photo, its dust as it was left, and PUT BACK.
    /// A click does the same as a full dwell.
    public class PhotoView
    {
        // the brush: 140 px of the picture (user, 2026-11-14: more of the dust at once; it was 80)
        const float AskDwell = 0.8f,   /* was 1.2 (user, 2026-11-14: shorter gaze dwells) */ Grace = 0.25f, BrushR = 140f, LineTime = 1.8f, DoneAfter = 1.9f;
        public const float FrameH = 780f;
        const float FrameY = -35f, LineY = 410f;
        static readonly Color32 Dust = new Color32(0xC9, 0xBF, 0xAE, 255);
        static readonly Color Cream = new Color32(0xF3, 0xE7, 0xC9, 255), Shade = new Color(0.08f, 0.05f, 0.04f, 1f);

        readonly RectTransform root, frame;
        readonly RawImage picture, shadow, soft, dustImg, vignette;
        readonly Text line;
        FramedPhoto photo;
        Texture2D dustTex;
        Color32[] dustPx;
        float[] film;
        int dw, dh, dirtyY0 = int.MaxValue, dirtyY1 = -1;
        enum Step { Look, Wipe, Ask, Answered }
        Step step;
        int hot = -1, blocked = -1, shown = -1;
        float dwell, offTarget, stepT, lineUntil, answeredAt, focus, lineA;
        string message = "";

        // ------------------------------------------------------------------ state

        public bool Wiping => step == Step.Wipe;
        public bool Asking => step == Step.Ask;
        public bool Answered => step == Step.Answered;
        /// The right person has been pointed out and the beat after it has passed: put it back.
        public bool Done => step == Step.Answered && Time.unscaledTime - answeredAt > DoneAfter;
        /// What the line under the title says (the instruction, the question, Chiro's answer).
        public string Line => message;
        /// How much of the print's dust has come off (0..1).
        public float Cleared { get; private set; }
        public bool Hot => step == Step.Ask && hot >= 0;
        public float Dwell01 => Hot ? Mathf.Clamp01(dwell / AskDwell) : 0f;

        // ------------------------------------------------------------------ build

        public PhotoView(RectTransform viewer, Font font)
        {
            root = Rect("Photo", viewer);
            root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one; root.offsetMin = root.offsetMax = Vector2.zero;
            shadow = Raw("Photo shadow", root, ShadowTex());
            picture = Raw("Photo picture", root, null);
            frame = picture.rectTransform;
            soft = Raw("Out of focus", frame, null);   // under the dust: the glass stays where it is
            Fit(soft.rectTransform, new Vector4(0f, 0f, 1f, 1f));
            dustImg = Raw("Dust", frame, null);
            // the vignette lies over the room, not on the photo: beside it, never carried with it
            // (user, 2026-11-14: put back, the photo took the whole shaded overlay down with it --
            // it was a child of the carried root, scaled, squashed and tilted as it went)
            vignette = Raw("Vignette", viewer, VignetteTex());
            vignette.rectTransform.SetSiblingIndex(root.GetSiblingIndex() + 1);
            // off until a photo is up: as the viewer's child it showed over every other viewer --
            // a 100 px white square with a soft clear middle in the fuse box puzzle (user, 2026-11-14)
            vignette.color = new Color(Shade.r, Shade.g, Shade.b, 0f);
            vignette.gameObject.SetActive(false);
            line = new GameObject("Line", typeof(RectTransform)).AddComponent<Text>();
            line.rectTransform.SetParent(root, false);
            line.gameObject.layer = 5;
            line.font = font; line.fontSize = 30; line.fontStyle = FontStyle.Bold; line.alignment = TextAnchor.MiddleCenter;
            line.horizontalOverflow = HorizontalWrapMode.Overflow; line.raycastTarget = false;
            var sh = line.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0, 0, 0, 0.75f); sh.effectDistance = new Vector2(2, -2);
            Centre(line.rectTransform, new Vector2(0, LineY), new Vector2(1400, 46));
            root.gameObject.SetActive(false);
        }

        /// Open on a photo: its dust as it was left (all of it the first time).
        public void Begin(FramedPhoto fp)
        {
            photo = fp;
            root.gameObject.SetActive(true);
            var tex = fp.picture;
            float aspect = tex ? tex.width / (float)tex.height : 0.8f;
            var size = new Vector2(FrameH * aspect, FrameH);
            picture.texture = tex;
            Centre(frame, new Vector2(0, FrameY), size);
            Centre(shadow.rectTransform, new Vector2(10, FrameY - 16), size * 1.1f);
            Fit(dustImg.rectTransform, fp.glass);
            // the dust: half the picture's resolution over the glass
            int w = Mathf.Max(8, Mathf.RoundToInt((tex ? tex.width : 720) * (fp.glass.z - fp.glass.x) / 2f));
            int h = Mathf.Max(8, Mathf.RoundToInt((tex ? tex.height : 884) * (fp.glass.w - fp.glass.y) / 2f));
            if (dustTex == null || dw != w || dh != h)
            {
                dw = w; dh = h;
                if (dustTex) { if (Application.isPlaying) Object.Destroy(dustTex); else Object.DestroyImmediate(dustTex); }
                dustTex = new Texture2D(dw, dh, TextureFormat.RGBA32, false) { name = "photo_dust", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
                dustPx = new Color32[dw * dh];
                Film(dw, dh, out film);
            }
            if (fp.dust == null || fp.dust.Length != dw * dh) { fp.dust = new float[dw * dh]; for (int k = 0; k < fp.dust.Length; k++) fp.dust[k] = 1f; }
            dustImg.texture = dustTex;
            for (int k = 0; k < dustPx.Length; k++) dustPx[k] = Pixel(k);
            dirtyY0 = 0; dirtyY1 = dh - 1;
            step = fp.answered ? Step.Look : Step.Wipe;
            message = step == Step.Wipe ? "Look across the glass to wipe off the dust" : "";
            hot = blocked = shown = -1; dwell = offTarget = stepT = 0f; lineUntil = 0f; focus = 0f; lineA = 0f;
            Cleared = Measure();
            Draw(0f);
        }

        public void End()
        {
            if (rub != null) { rub.Stop(0.3f); rub = null; }
            SetCarry(1f, Vector2.zero, 1f);
            root.gameObject.SetActive(false);
            vignette.gameObject.SetActive(false);
            photo = null;
        }

        float carried = 1f;   // 1 held up, 0 lying on the table: the vignette fades with it

        /// Between the table and her hands (instructions P9; Inventory eases `e`): 0 lying where it
        /// was -- `from` on the viewer, `scale` of its size, seen edge-on as a thing on a table is --
        /// 1 held up. Lifted a little on the way, tilted till it settles.
        public void SetCarry(float e, Vector2 from, float scale)
        {
            float s = Mathf.Lerp(scale, 1f, e), sy = Mathf.Lerp(scale * 0.3f, 1f, e);
            var target = Vector2.Lerp(from - new Vector2(0f, FrameY) * sy, Vector2.zero, e) + Vector2.up * (70f * Mathf.Sin(e * Mathf.PI));
            root.localScale = new Vector3(s, sy, 1f);
            root.anchoredPosition = target;
            root.localRotation = Quaternion.Euler(0f, 0f, (1f - e) * 9f);
            line.enabled = e > 0.98f;
            shadow.enabled = e > 0.02f;
            // the vignette stays where it is on the screen and fades as the room comes back
            carried = e;
            if (photo != null) PlaceVignette(shown >= 0 ? photo.people[shown] : null);
        }

        // ------------------------------------------------------------------ play

        /// One frame: the pointer (screen pixels), a click, unscaled dt.
        public void Tick(Vector2 screen, bool click, float dt)
        {
            if (photo == null) return;
            stepT += dt;
            var uv = Uv(screen, out bool onPicture);
            if (onPicture && step != Step.Look && In(uv, photo.glass)) Wipe(uv, dt);
            Rub(screen, dt, onPicture && step == Step.Wipe && In(uv, photo.glass));
            if (step == Step.Wipe)
            {
                Cleared = Measure();
                if (Cleared >= photo.wipeEnough && stepT > 0.6f) { step = Step.Ask; stepT = 0f; message = photo.question; }
            }
            else if (step == Step.Ask)
            {
                int at = onPicture ? PersonAt(uv) : -1;
                if (blocked >= 0 && at != blocked) blocked = -1;   // the eye has left them
                int t = at == blocked ? -1 : at;
                if (t >= 0 && click) { Choose(t); }
                else
                {
                    if (t >= 0 && t == hot) { dwell += dt; offTarget = 0f; }
                    else if (t >= 0) { hot = t; dwell = dt; offTarget = 0f; }
                    else if (hot >= 0 && (offTarget += dt) > Grace) { hot = -1; dwell = 0f; }
                    if (hot >= 0 && dwell >= AskDwell) Choose(hot);
                }
                if (lineUntil > 0f && Time.unscaledTime > lineUntil && step == Step.Ask) { message = photo.question; lineUntil = 0f; }
            }
            Draw(dt);
        }

        void Choose(int i)
        {
            var p = photo.people[i];
            message = p.line;
            // (no voice: user, 2026-11-15 -- the text-to-speech "That's me." / "Ren." is gone; the line shows)
            if (p.answer)
            {
                step = Step.Answered; answeredAt = Time.unscaledTime; shown = i;
                photo.answered = true;
            }
            else { lineUntil = Time.unscaledTime + LineTime; blocked = i; }
            hot = -1; dwell = 0f; offTarget = 0f;
        }

        // ------------------------------------------------------------------ the rag on the glass

        Sfx.Loop rub;
        Vector2 lastScreen; bool haveLast;

        /// The sound of the dust coming off (the sound pack's glass_wipe): while the gaze sweeps
        /// across the glass, louder the quicker it goes (px/s at 1080p), quiet while it rests.
        void Rub(Vector2 screen, float dt, bool wiping)
        {
            float speed = haveLast && dt > 0f ? (screen - lastScreen).magnitude / dt * (1080f / Mathf.Max(1, Screen.height)) : 0f;
            lastScreen = screen; haveLast = true;
            float want = wiping ? Mathf.Clamp01((speed - 60f) / 900f) * 0.85f : 0f;
            if (rub == null && want > 0f) rub = Sfx.StartLoop("glass_wipe", 0f, 0.1f);
            if (rub == null) return;
            rub.target = want; rub.speed = want > rub.Level ? 9f : 3f;
        }

        int PersonAt(Vector2 uv)
        {
            int best = -1; float bestD = 1f;
            for (int i = 0; i < photo.people.Length; i++)
            {
                var p = photo.people[i];
                var d = new Vector2((uv.x - p.centre.x) / p.radii.x, (uv.y - p.centre.y) / p.radii.y).magnitude;
                if (d < bestD) { bestD = d; best = i; }
            }
            return best;
        }

        /// The gaze's brush: the dust under it comes off at once, all of it (the rim's last fifth
        /// feathered, so the edge of a cleared patch is soft, not cut).
        void Wipe(Vector2 uv, float dt)
        {
            float gx = (uv.x - photo.glass.x) / (photo.glass.z - photo.glass.x) * dw, gy = (uv.y - photo.glass.y) / (photo.glass.w - photo.glass.y) * dh;
            float r = BrushR * dw / ((photo.picture ? photo.picture.width : 720) * (photo.glass.z - photo.glass.x));   // in dust cells
            int i0 = Mathf.Max(0, (int)(gx - r)), i1 = Mathf.Min(dw - 1, (int)(gx + r)), j0 = Mathf.Max(0, (int)(gy - r)), j1 = Mathf.Min(dh - 1, (int)(gy + r));
            var dust = photo.dust;
            for (int j = j0; j <= j1; j++)
                for (int i = i0; i <= i1; i++)
                {
                    float d = Mathf.Sqrt((i + 0.5f - gx) * (i + 0.5f - gx) + (j + 0.5f - gy) * (j + 0.5f - gy)) / r;
                    if (d >= 1f) continue;
                    int k = j * dw + i;
                    float before = dust[k];
                    dust[k] = Mathf.Min(before, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.8f, 1f, d)));
                    if (dust[k] != before) dustPx[k] = Pixel(k);
                }
            if (i1 >= i0 && j1 >= j0) { dirtyY0 = Mathf.Min(dirtyY0, j0); dirtyY1 = Mathf.Max(dirtyY1, j1); }
        }

        Color32 Pixel(int k)
        {
            float a = film[k] * photo.dust[k];   // wiped is clean: no streaks left
            var c = Dust; c.a = (byte)Mathf.RoundToInt(Mathf.Clamp01(a) * 255f);
            return c;
        }

        /// The share of the print's dust that has come off (weighted by how thick it lay).
        float Measure()
        {
            float x0 = (photo.window.x - photo.glass.x) / (photo.glass.z - photo.glass.x), x1 = (photo.window.z - photo.glass.x) / (photo.glass.z - photo.glass.x);
            float y0 = (photo.window.y - photo.glass.y) / (photo.glass.w - photo.glass.y), y1 = (photo.window.w - photo.glass.y) / (photo.glass.w - photo.glass.y);
            int i0 = (int)(x0 * dw), i1 = (int)(x1 * dw), j0 = (int)(y0 * dh), j1 = (int)(y1 * dh);
            double all = 0, left = 0;
            for (int j = j0; j < j1; j++)
                for (int i = i0; i < i1; i++) { int k = j * dw + i; all += film[k]; left += film[k] * photo.dust[k]; }
            return all > 0 ? (float)(1.0 - left / all) : 1f;
        }

        // ------------------------------------------------------------------ drawing

        void Draw(float dt)
        {
            if (dirtyY1 >= dirtyY0)
            {
                dustTex.SetPixels32(dustPx);
                dustTex.Apply(false);
                dirtyY0 = int.MaxValue; dirtyY1 = -1;
            }
            // focus: the photo softens round the one the gaze rests on (a little, growing with the
            // dwell), fully round the one pointed out; a gentle warm vignette round them over the
            // room. Changing person: the old focus fades before the new one comes
            int want = step == Step.Answered ? shown : step == Step.Ask && hot >= 0 ? hot : -1;
            float goal = step == Step.Answered ? 1f : want >= 0 ? 0.2f + 0.45f * Dwell01 : 0f;
            if (want >= 0 && want != shown) { if (focus < 0.04f || shown < 0) shown = want; else goal = 0f; }
            focus = dt <= 0f ? goal : Mathf.Lerp(focus, goal, 1f - Mathf.Exp(-dt / 0.35f));
            var person = shown >= 0 ? photo.people[shown] : null;
            soft.texture = person != null ? person.soft : null;
            soft.color = new Color(1f, 1f, 1f, person != null && person.soft ? focus : 0f);
            PlaceVignette(person);
            lineA = Mathf.MoveTowards(lineA, message == "" ? 0f : 1f, dt / 0.35f);
            if (dt <= 0f) lineA = message == "" ? 0f : 1f;
            line.text = message;
            line.color = new Color(Cream.r, Cream.g, Cream.b, lineA);
        }

        /// The warm vignette round the person in focus, over the room. Placed where they are on the
        /// photo held up (the root's own frame, which lies over the viewer's while it's held) and
        /// kept there while it's carried away: only its strength follows the carry.
        void PlaceVignette(FramedPhoto.Person person)
        {
            if (person != null)
            {
                var at = frame.anchoredPosition + Vector2.Scale(person.centre - Vector2.one * 0.5f, frame.rect.size);
                Centre(vignette.rectTransform, at, Vector2.one * VignetteSize);
            }
            float a = person != null ? 0.42f * focus * carried : 0f;
            vignette.color = new Color(Shade.r, Shade.g, Shade.b, a);
            vignette.gameObject.SetActive(a > 0.001f);
        }

        // ------------------------------------------------------------------ for tests, harnesses, snapshots

        /// On screen (pixels): a point of the picture (0..1), and a person's middle.
        public Vector2 PictureScreen(float u, float v) => RectTransformUtility.WorldToScreenPoint(null, frame.TransformPoint(Vector2.Scale(new Vector2(u - 0.5f, v - 0.5f), frame.rect.size)));
        public Vector2 PersonScreen(int i) => photo == null ? Vector2.zero : PictureScreen(photo.people[i].centre.x, photo.people[i].centre.y);
        public int PersonCount => photo == null ? 0 : photo.people.Length;
        public int AnswerIndex { get { if (photo != null) for (int i = 0; i < photo.people.Length; i++) if (photo.people[i].answer) return i; return -1; } }

        /// Wipes the way the eyes would -- the two of them first, then outward round them, in
        /// a widening spiral -- until `amount` of the print is clear.
        public void WipeAcross(float amount)
        {
            if (photo == null) return;
            var w = photo.window;
            var c = Vector2.zero;
            foreach (var p in photo.people) c += p.centre;
            if (photo.people.Length > 0) c /= photo.people.Length;
            for (int pass = 0; pass < 600 && Measure() < amount; pass++)
            {
                float a = pass * 0.55f, r = 0.012f * Mathf.Sqrt(pass * 6f);
                var uv = c + new Vector2(Mathf.Cos(a) * r * 1.15f, Mathf.Sin(a) * r);
                uv = new Vector2(Mathf.Clamp(uv.x, w.x + 0.04f, w.z - 0.04f), Mathf.Clamp(uv.y, w.y + 0.04f, w.w - 0.04f));
                Wipe(uv, 0.1f);
            }
            Cleared = Measure();
            Draw(0f);
        }

        /// Tests and harnesses: a little of the dust off, the right one pointed out, the beat over.
        public void SolveAll()
        {
            if (photo == null) return;
            if (step == Step.Wipe) WipeAcross(photo.wipeEnough);
            int a = AnswerIndex;
            if (a >= 0) Choose(a);
            answeredAt = Time.unscaledTime - DoneAfter - 0.1f;
            Draw(0f);
        }

        /// Editor snapshots: `wiped` of the print clear; asking, the gaze resting on person
        /// `hover` (-1: none) `dwell01` of the way.
        public void Preview(float wiped, bool ask, int hover, float dwell01)
        {
            if (photo == null) return;
            if (wiped > 0f) WipeAcross(wiped);
            if (ask) { step = Step.Ask; message = photo.question; }
            hot = hover; dwell = hover >= 0 ? dwell01 * AskDwell : 0f;
            shown = hover;
            Draw(0f);
        }

        /// Editor snapshots: the right one pointed out (his name, everything else soft).
        public void PreviewAnswered()
        {
            if (photo == null) return;
            int a = AnswerIndex;
            if (a < 0) return;
            Choose(a);
            Draw(0f);
        }

        // ------------------------------------------------------------------ pictures and helpers

        /// The dust's thickness (thin: the photo shows through).
        static void Film(int w, int h, out float[] film)
        {
            film = new float[w * h];
            for (int j = 0; j < h; j++)
                for (int i = 0; i < w; i++)
                {
                    float u = (i + 0.5f) / w, v = (j + 0.5f) / h;
                    float n = K.Fbm(i * 0.035f, j * 0.035f, 5, 4);
                    float edge = 1f - K.Smooth(0f, 0.1f, Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v)));   // gathered along the frame
                    float f = 0.38f + 0.2f * K.Smooth(0.3f, 0.75f, n) + 0.24f * edge;
                    // specks and the odd fibre
                    int ci = i / 5, cj = j / 5;
                    if (K.Hash(ci, cj, 9) > 0.9f)
                    {
                        float cx = ci * 5 + 2.5f + (K.Hash(ci, cj, 10) - 0.5f) * 3f, cy = cj * 5 + 2.5f + (K.Hash(ci, cj, 11) - 0.5f) * 3f;
                        float rad = 0.6f + 1.1f * K.Hash(ci, cj, 12);
                        if ((new Vector2(i + 0.5f - cx, j + 0.5f - cy)).magnitude < rad) f += 0.3f;
                    }
                    film[j * w + i] = Mathf.Min(f, 0.85f);
                }
        }

        const float VignetteSize = 2600f;   // px at 1080p: from the person out past the screen's corners

        static Texture2D vignetteTex, shadowTex;

        /// Clear round the middle, easing to the edge: a gentle vignette (its strength is the
        /// colour's alpha -- light enough that the room never goes dark).
        static Texture2D VignetteTex()
        {
            if (vignetteTex) return vignetteTex;
            const int S = 256;
            var px = new Color32[S * S];
            for (int j = 0; j < S; j++)
                for (int i = 0; i < S; i++)
                {
                    float r = new Vector2((i + 0.5f) / S - 0.5f, (j + 0.5f) / S - 0.5f).magnitude * 2f;
                    px[j * S + i] = new Color32(255, 255, 255, (byte)(255 * K.Smooth(0.07f, 0.6f, r)));
                }
            return vignetteTex = Tex(S, S, px, "photo_vignette");
        }

        /// A soft red-brown shadow under the frame (never black), drawn with the house's kit.
        static Texture2D ShadowTex()
        {
            if (shadowTex) return shadowTex;
            var im = new K.Img(160, 192, 0, 0);
            K.Shadow(im, 0, 0, 160, 192, p => K.RoundBox(p, 80, 96, 66, 82, 4), 9f, 0.6f);
            var px = new Color32[im.W * im.H];
            for (int k = 0; k < px.Length; k++)
                px[k] = new Color32((byte)(im.Px[k * 4] * 255), (byte)(im.Px[k * 4 + 1] * 255), (byte)(im.Px[k * 4 + 2] * 255), (byte)(Mathf.Clamp01(im.Px[k * 4 + 3]) * 255));
            return shadowTex = Tex(im.W, im.H, px, "photo_shadow");
        }

        static Texture2D Tex(int w, int h, Color32[] px, string name)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
            t.SetPixels32(px); t.Apply(false, true);
            return t;
        }

        Vector2 Uv(Vector2 screen, out bool on)
        {
            on = RectTransformUtility.ScreenPointToLocalPointInRectangle(frame, screen, null, out var local);
            var uv = new Vector2(local.x / frame.rect.width + 0.5f, local.y / frame.rect.height + 0.5f);
            on &= uv.x >= 0f && uv.x <= 1f && uv.y >= 0f && uv.y <= 1f;
            return uv;
        }

        static bool In(Vector2 uv, Vector4 r) => uv.x >= r.x && uv.x <= r.z && uv.y >= r.y && uv.y <= r.w;

        static RectTransform Rect(string name, Transform parent)
        {
            var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.gameObject.layer = 5;
            return rt;
        }

        static RawImage Raw(string name, Transform parent, Texture tex)
        {
            var img = Rect(name, parent).gameObject.AddComponent<RawImage>();
            img.texture = tex; img.raycastTarget = false;
            return img;
        }

        static void Centre(RectTransform rt, Vector2 at, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = at; rt.sizeDelta = size;
        }

        /// Stretched over a part of its parent, 0..1 (x0, y0, x1, y1).
        static void Fit(RectTransform rt, Vector4 r)
        {
            rt.anchorMin = new Vector2(r.x, r.y); rt.anchorMax = new Vector2(r.z, r.w);
            rt.offsetMin = rt.offsetMax = Vector2.zero; rt.pivot = new Vector2(0.5f, 0.5f);
        }
    }
}
