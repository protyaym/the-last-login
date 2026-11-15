using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace LastLogin
{
    /// The player's digital inventory and the item viewer.
    ///
    /// Pick up (PlayerController: E / click, or rest the crosshair on a Pickup for 3 s) -> the
    /// viewer opens: the room dims, the item is shown large and slightly tilted, with two
    /// pixel buttons, KEEP and PUT BACK. KEEP puts a floating icon with the item's name in the
    /// tray at the bottom left; PUT BACK returns it to its place. Clicking an icon (or resting
    /// the cursor on it) opens the viewer again with CLOSE and PUT BACK.
    ///
    /// Every target works the same way as picking up: hover shows it, a click fires at once,
    /// resting on it for dwellSeconds fires it too (the eye-tracking interaction). Hover, click
    /// and dwell are read here from the pointer, not through uGUI events, so they behave the
    /// same with a mouse and a gaze-driven cursor. Targets are big (buttons 280 x 88 px, icons
    /// ~150 px at 1080p, scaled with the screen) and never move on their own.
    ///
    /// The same viewer shows a puzzle (ShowPuzzle: the fuse box): a title over the opened box
    /// (FusePuzzle: plug the fuse back in, switch on each room), no buttons; and a framed photo
    /// (a Pickup with a FramedPhoto: PhotoView -- wipe the dust off its glass, point someone
    /// out, then it goes back where it was found; it's carried up from the table and back to it
    /// on screen, instructions P9). Tasks can add or remove items themselves (Add with a pop as it
    /// arrives, Remove with a shrink as it is used up).
    ///
    /// No HUD (instructions P6b, P6a): the tray isn't always up. It's a strip of the leather of her
    /// bag at the bottom left, shown for a few seconds when something goes into it and whenever the
    /// gaze goes to that corner; over the viewer it steps away.
    public class Inventory : MonoBehaviour
    {
        public static Inventory Instance { get; private set; }
        /// The viewer is up: the player neither moves nor looks, the pointer belongs to the UI.
        public static bool Open => Instance != null && (Instance.viewing != null || Instance.puzzle || Instance.cabling || Instance.photoItem != null || Instance.choosing);
        /// Screen pixels the tray takes on the left (other HUD panels step aside).
        public static float LeftInset => Instance != null && Instance.items.Count > 0 ? Instance.TrayWidthPx : 0f;
        /// The pointer is over an inventory icon (a click there opens it, it doesn't capture the mouse).
        public static bool PointerOverTray => Instance != null && Instance.TrayIndexAt(Instance.Pointer()) >= 0;
        /// Where the UI's pointer is (pixels, origin bottom left) -- the HUD draws the reticle there.
        public Vector2 PointerPosition => Pointer();
        /// The pointer rests on a button or an icon, and its dwell 0..1 (the reticle shrinks with it).
        public bool Hot => hot >= 0 || (puzzle && fuses != null && fuses.Hot) || (cabling && cable.Hot) || (photoItem != null && photoView.Hot);
        public float Dwell01 => hot >= 0 ? Mathf.Clamp01(dwell / Need(hot)) : puzzle && fuses != null ? fuses.Dwell01 : cabling ? cable.Dwell01 : photoItem != null ? photoView.Dwell01 : 0f;
        /// The laptop's cable (Chapter 1's end: ShowCable).
        public CablePuzzle Cable => cable;
        /// The fuse box's task (in the puzzle panel).
        public FusePuzzle Fuses => fuses;
        /// The framed photo's viewer (dust, the question).
        public PhotoView Photo => photoView;
        /// What is open now (the walk's auto-solve finishes whichever it is).
        public bool PuzzleOpen => puzzle;
        public bool CableOpen => cabling;
        public bool PhotoOpen => photoItem != null;
        public bool ItemOpen => viewing != null;
        /// The first button (KEEP / CLOSE) is showing (hidden over the puzzle).
        public bool PrimaryShown => primary != null && primary.Active;

        [Tooltip("Seconds the pointer rests on a tray icon before it fires (same as picking up)")]
        public float dwellSeconds = 2f;
        /// KEEP / CLOSE / PUT BACK answer like the menus' buttons (user, 2026-11-11: "the same way as
        /// Start, Resume"): PauseMenu.DwellSeconds (2/3 s); the tray's icons keep dwellSeconds.
        float Need(int target) => target >= 0 && target < 10 ? PauseMenu.DwellSeconds : dwellSeconds;
        [Tooltip("Off-target slips shorter than this pause the dwell instead of resetting it")]
        public float dwellGrace = 0.25f;

        /// No KEEP / PUT BACK / CLOSE (user, 2026-11-14: "Remove all Put Back and Keep options. after
        /// things are picked, automatically puts back"): the viewer shows the item for `ViewSeconds`
        /// with no buttons, then it goes back where it was found (ItemPutBack). An item that can't
        /// go back (canPutBack off) goes into the tray instead. Enter / Esc (operator) end it early.
        public static bool AutoPutBack = true;
        /// How long a picked-up item stays in the viewer before it's put back, by Pickup.id (the
        /// pages to read get longer); others `ViewSecondsDefault`.
        public static float ViewSeconds(Pickup p)
        {
            switch (p ? p.id : "")
            {
                case "ren_note": return 4.5f;
                case "cream_book": case "headset_drawing": return 6f;
                default: return ViewSecondsDefault;
            }
        }
        public const float ViewSecondsDefault = 5f;
        float autoLeft = -1f;   // (AutoPutBack) seconds left in the viewer; counts only while it runs (not paused)

        public readonly List<Pickup> items = new List<Pickup>();
        /// An item was kept from the viewer (KEEP) / put back where it was found.
        public event System.Action<Pickup> ItemKept, ItemPutBack;
        /// Icons can be selected (the guided walk turns this off while it walks the player).
        public bool trayEnabled = true;
        [Tooltip("The tray's leather patch, one per item (InventoryArt); none: a dark wash")]
        public Texture slotArt;
        [Tooltip("The viewer's pool of warm light behind a picture (InventoryArt)")]
        public Texture poolArt;

        Pickup viewing;
        bool puzzle;
        // a choice between two ways (ShowChoice: the hall, after Dad's note): its buttons are the
        // viewer's two, relabelled, a line under each
        bool choosing;
        System.Action<int> chose;
        Text choiceLineA, choiceLineB;
        // the laptop's cable task up (ShowCable); its solved callback is puzzleSolved's
        bool cabling;
        CablePuzzle cable;
        System.Action puzzleSolved;
        PlayerController player;
        bool fromWorld;
        int openedFrame;
        CursorLockMode prevLock = CursorLockMode.None;
        bool prevVisible = true;

        Canvas canvas;
        RectTransform tray, viewer;
        Text title, trayHeader;
        RawImage titleArt;
        Image viewerDim;
        RawImage pool;
        CanvasGroup trayGroup;
        float revealUntil;
        // a picture comes up from where the thing lay (0 .. 1); a framed photo is carried up from
        // its table and, put back, carried down to it (photoT 0 there .. 1 in her hands)
        float openT = 1f, photoT = 1f;
        bool photoClosing;
        Vector2 carryFrom;
        float carryScale = 0.2f;
        RawImage picture;
        Image pictureShadow;
        // the 3D view (Pickup.inspect3D): the object turning, its square's edges soft into the dim
        RectTransform modelSlot;
        RawImage model;
        RectTransform puzzlePanel;
        FusePuzzle fuses;
        Pickup photoItem;
        PhotoView photoView;
        // tray animations (unscaled time): an item arriving pops in, one used up shrinks away
        readonly Dictionary<Pickup, float> arrived = new Dictionary<Pickup, float>(), leaving = new Dictionary<Pickup, float>();
        Sprite blob;
        Font font;
        PixelButton primary, putBack;
        readonly List<Slot> slots = new List<Slot>();
        // something held up in her hands over the view (the newspaper cutting): Hold, HoldFold
        RectTransform held, foldRoot;
        RawImage heldPic, foldA, foldB;
        Image heldDim, heldShadow;
        readonly List<(Image spot, float at)> wet = new List<(Image, float)>();

        // dwell state: which target the pointer rests on (button 0/1, tray slot 10+i), and for how long
        int hot = -1; float dwell, offTarget;

        const float Ref = 1080f, TrayX = 28f, TrayY = 28f, SlotW = 176f, SlotH = 212f, Icon = 150f;
        const int Px = 4;   // one pixel-art pixel = 4 screen pixels at 1080p
        float TrayWidthPx => (TrayX + SlotW + 16f) * Screen.height / Ref;

        static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }
        static readonly Color Cream = Hex("#F3E7C9"),
            Amber = Hex("#FFB46A"), AmberText = Hex("#E8B27A");
        static readonly Color Wash = new Color(0f, 0f, 0f, 0.42f), WashHot = new Color(0f, 0f, 0f, 0.6f);   // the tray's black wash

        class Slot { public Pickup item; public RectTransform rect; public Graphic back; public RectTransform bar; }

        /// The canvas everything of this kind hangs from (the pause menu too).
        public Transform UiRoot => canvas.transform;
        static readonly Color Cold = new Color(0.84f, 0.84f, 0.84f), Warm = Color.white;   // the leather, hovered
        const float SlotGap = 2f;

        /// A name's lettered picture (Tools/ui_labels.py), or null.
        public static Texture2D TitleArt(string name)
        {
            var sb = new System.Text.StringBuilder();
            foreach (char c in name.ToLowerInvariant())
                if (char.IsLetterOrDigit(c)) sb.Append(c);
                else if (sb.Length > 0 && sb[sb.Length - 1] != '_') sb.Append('_');   // (as Tools/ui_labels.py)
            return Resources.Load<Texture2D>("UiLabels/" + sb.ToString().TrimEnd('_'));
        }

        /// A lettered title on `parent`, centred at `pos`, `width` wide (the art is 8:1); null if
        /// there's no art for it.
        public RawImage TitleImage(string name, Transform parent, Vector2 pos, float width)
        {
            var art = TitleArt(name);
            if (!art) { var t = PlainLabel(name, parent, name, 54); t.rectTransform.anchoredPosition = pos; return null; }
            var r = new GameObject("Title " + name, typeof(RectTransform)).AddComponent<RawImage>();
            r.rectTransform.SetParent(parent, false);
            r.gameObject.layer = 5;
            r.texture = art; r.raycastTarget = false;
            Place(r.rectTransform, pos, new Vector2(width, width / 8f));
            return r;
        }

        /// Plain centred text.
        public Text PlainLabel(string name, Transform parent, string text, int size)
        {
            var t = Label(name, parent, text, size, Cream, FontStyle.Normal, TextAnchor.MiddleCenter);
            Place(t.rectTransform, Vector2.zero, new Vector2(900, size + 20));
            return t;
        }

        void SetTitle(string text)
        {
            title.text = text;
            var art = TitleArt(text);
            titleArt.texture = art;
            titleArt.enabled = art != null;
            title.enabled = art == null;
        }

        void TitleAlpha(float a)
        {
            var c = title.color; c.a = a; title.color = c;
            c = titleArt.color; c.a = a; titleArt.color = c;
        }

        /// Where something in the world is on the viewer (from its centre), and how big a thing
        /// `metres` long looks there compared with `onViewer` units.
        void WorldToViewer(Vector3 world, float metres, float onViewer)
        {
            carryFrom = new Vector2(0f, -600f); carryScale = 0.2f;
            var cam = Camera.main;
            if (!cam || !viewer) return;
            var a = cam.WorldToScreenPoint(world);
            if (a.z <= 0.01f) return;
            var b = cam.WorldToScreenPoint(world + cam.transform.up * metres);
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(viewer, a, null, out var la)) carryFrom = la;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(viewer, b, null, out var lb))
                carryScale = Mathf.Clamp((lb - la).magnitude / Mathf.Max(onViewer, 1f), 0.05f, 0.7f);
        }

        static float Ease(float t) { t = Mathf.Clamp01(t); return t * t * t * (t * (6f * t - 15f) + 10f); }

        void Awake() { Instance = this; dwellSeconds = 1f; }   // the tray's icons: 1 s, was 2 (user, 2026-11-14; over the scene's saved 2)
        void OnDestroy() { if (Instance == this) Instance = null; }
        void Start() { EnsureUI(); }

        // ------------------------------------------------------------------ actions

        /// Taking an item from the world: it leaves its spot and the viewer opens.
        public void PickUp(Pickup p)
        {
            if (p == null || Open) return;
            EnsureUI();
            var at = p.TryGetComponent<Collider>(out var col) ? col.bounds.center : p.transform.position;
            bool isPhoto = p.TryGetComponent<FramedPhoto>(out var photo);
            WorldToViewer(at, isPhoto ? 0.27f : 0.2f, isPhoto ? PhotoView.FrameH : 540f);
            p.gameObject.SetActive(false);
            Sfx.Taken(p);
            if (isPhoto) ShowPhoto(p, photo);
            else Show(p, true);
        }

        /// Looking at a kept item again.
        public void Review(Pickup p)
        {
            if (p == null || viewing != null) return;
            Sfx.Taken(p);   // out of her bag
            Show(p, false);
        }

        /// KEEP (just picked up) or CLOSE (from the tray).
        public void Primary()
        {
            if (choosing) { Choose(0); return; }
            if (puzzle || cabling)
            {
                if (puzzle && fuses != null && !fuses.Done) return;   // solved only by switching every room on
                if (cabling && !cable.Done) return;                      // only by plugging the cable in
                var solved = puzzleSolved; Close(); solved?.Invoke(); return;
            }
            if (photoItem != null) { if (putBack.Active || autoLeft > 0f) PutBack(); return; }   // only once it has been looked at
            if (viewing == null) return;
            if (AutoPutBack && viewing.canPutBack && fromWorld) { PutBack(); return; }   // (nothing is kept: back it goes)
            var p = viewing;
            bool kept = fromWorld && !items.Contains(p);
            if (kept) { items.Add(p); RebuildTray(); revealUntil = Time.unscaledTime + 4f; }
            Sfx.Kept(p);
            Close();
            if (kept) ItemKept?.Invoke(p);
        }

        /// PUT BACK: the item returns to where it was found (and leaves the inventory). It
        /// won't be picked up again by dwelling until the player has looked away from it.
        public void PutBack()
        {
            if (choosing) { Choose(1); return; }
            if (puzzle || cabling) { Close(); return; }   // Esc on a puzzle: closed unsolved
            if (photoItem != null)
            {
                // carried back on screen first (Update), then there again, face down
                if (Application.isPlaying && !photoFinish) { photoClosing = true; return; }
                photoFinish = false;
                // back where it was found, face down on the table (the dust stays as it was left)
                var ph = photoItem;
                ph.needsLookAway = true;
                ph.gameObject.SetActive(true);
                Sfx.PutBack(ph);   // set down on the table
                Close();
                ItemPutBack?.Invoke(ph);
                return;
            }
            if (viewing == null || !viewing.canPutBack) return;
            var p = viewing;
            if (items.Remove(p)) RebuildTray();
            p.needsLookAway = true;
            p.gameObject.SetActive(true);
            Sfx.PutBack(p);
            Close();
            ItemPutBack?.Invoke(p);
        }

        /// An item arrives in the tray without the viewer (the house key, as the house comes
        /// into view): it pops in.
        public void Add(Pickup p)
        {
            if (p == null || items.Contains(p)) return;
            EnsureUI();
            items.Add(p);
            if (Application.isPlaying && Time.timeSinceLevelLoad > 1f) Sfx.Item(p, Sfx.ItemMove.IntoBag);   // (the torch, slipped into her bag; not when the chapter is set up)
            arrived[p] = Time.unscaledTime;
            revealUntil = Time.unscaledTime + 4f;
            RebuildTray();
        }

        /// An item is used up (the key, left in the lock): its icon shrinks away, then it leaves.
        public void Remove(Pickup p)
        {
            if (p == null || !items.Contains(p) || leaving.ContainsKey(p)) return;
            leaving[p] = Time.unscaledTime;
            revealUntil = Mathf.Max(revealUntil, Time.unscaledTime + 1.6f);   // the tray comes up to show it going
        }

        /// Something in her hands that isn't an item (the newspaper cutting on the street, as the
        /// chapter opens), held up over the view without the viewer: nothing freezes, the gaze
        /// stays free. `raise` 0 (down, out of sight) .. 1 (held up to read), eased; `t` the
        /// seconds it has been held: the hands' slight sway, and the rain spotting the paper.
        public void Hold(Texture tex, float raise, float t)
        {
            if (!tex || raise <= 0.001f) { if (held) held.gameObject.SetActive(false); return; }
            EnsureUI();
            if (!held) BuildHeld();
            held.gameObject.SetActive(true);
            heldPic.gameObject.SetActive(true);
            foldRoot.gameObject.SetActive(false);
            heldPic.texture = tex;
            float e = Mathf.SmoothStep(0f, 1f, raise);
            float hgt = 900f, wdt = hgt * tex.width / tex.height;
            var pos = new Vector2(40f + 7f * Mathf.Sin(t * 0.9f), Mathf.Lerp(-1120f, -30f, e) + 5f * Mathf.Sin(t * 1.3f + 1f));
            var rot = Quaternion.Euler(0f, 0f, Mathf.Lerp(-12f, -3f, e) + 0.7f * Mathf.Sin(t * 0.7f + 0.4f));
            Place(heldPic.rectTransform, pos, new Vector2(wdt, hgt));
            heldPic.rectTransform.localRotation = rot;
            Place(heldShadow.rectTransform, pos + new Vector2(16f, -24f), new Vector2(wdt + 50f, hgt + 50f));
            heldShadow.rectTransform.localRotation = rot;
            heldDim.color = new Color(0.03f, 0.02f, 0.04f, 0.45f * e);   // the street steps back while she reads
            foreach (var (spot, at) in wet) spot.color = new Color(0.25f, 0.18f, 0.08f, 0.2f * Mathf.Clamp01((t - at) / 0.3f));
        }

        /// The cutting folds itself away (instructions P3b: no hand in the shot): `k` 0..1 -- across
        /// its old crease, top half over; in half again along the other, right over left; then the
        /// little packet drops out of the frame, and the street comes back. `back` is its reverse
        /// (the paper's other side).
        public void HoldFold(Texture front, Texture back, float k, float t)
        {
            if (!front) return;
            EnsureUI();
            if (!held) BuildHeld();
            held.gameObject.SetActive(true);
            heldPic.gameObject.SetActive(false);
            foldRoot.gameObject.SetActive(true);
            if (!back) back = front;
            float hgt = 900f, wdt = hgt * front.width / front.height;
            float a = Ease(Mathf.InverseLerp(0f, 0.42f, k)), b = Ease(Mathf.InverseLerp(0.42f, 0.78f, k));
            float c = Mathf.InverseLerp(0.78f, 1f, k); c *= c;      // it drops: faster and faster
            float cosA = Mathf.Cos(a * Mathf.PI), cosB = Mathf.Cos(b * Mathf.PI);
            var pos = new Vector2(40f + 7f * Mathf.Sin(t * 0.9f), -30f + 5f * Mathf.Sin(t * 1.3f + 1f));
            pos += new Vector2(-60f * c, -1250f * c);
            foldRoot.anchoredPosition = pos;
            foldRoot.localRotation = Quaternion.Euler(0f, 0f, -3f + 0.7f * Mathf.Sin(t * 0.7f + 0.4f) - 24f * c);
            float w = wdt, h = hgt;
            Vector2 sheetC, sheetS;
            if (k < 0.42f)
            {
                // the lower half stays; the upper turns over about the crease (y 0)
                Piece(foldA, front, new Rect(0f, 0f, 1f, 0.5f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(w, h / 2f), Vector3.one, 1f);
                bool over = cosA < 0f;
                Piece(foldB, over ? back : front, over ? new Rect(0f, 0.5f, 1f, 0.5f) : new Rect(0f, 0.5f, 1f, 0.5f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(w, h / 2f),
                    new Vector3(1f, Mathf.Abs(cosA) < 0.02f ? 0.02f : cosA, 1f), 1f - 0.3f * Mathf.Sin(a * Mathf.PI));
                sheetS = new Vector2(w, h * (0.5f + 0.5f * Mathf.Max(cosA, 0f)));
                sheetC = new Vector2(0f, (h * 0.5f * Mathf.Max(cosA, 0f) - h * 0.5f) * 0.5f);
            }
            else
            {
                // folded once: the back's half, now in half again about the middle (x 0)
                Piece(foldA, back, new Rect(0f, 0f, 0.5f, 0.5f), new Vector2(1f, 1f), Vector2.zero, new Vector2(w / 2f, h / 2f), Vector3.one, 1f);
                bool over = cosB < 0f;
                Piece(foldB, over ? front : back, over ? new Rect(0.5f, 0f, 0.5f, 0.5f) : new Rect(0.5f, 0f, 0.5f, 0.5f), new Vector2(0f, 1f), Vector2.zero, new Vector2(w / 2f, h / 2f),
                    new Vector3(Mathf.Abs(cosB) < 0.02f ? 0.02f : cosB, 1f, 1f), 0.95f - 0.25f * Mathf.Sin(b * Mathf.PI));
                sheetS = new Vector2(w * (0.5f + 0.5f * Mathf.Max(cosB, 0f)), h / 2f);
                sheetC = new Vector2((w * 0.5f * Mathf.Max(cosB, 0f) - w * 0.5f) * 0.5f, -h / 4f);
            }
            var rot = foldRoot.localRotation;
            Place(heldShadow.rectTransform, pos + (Vector2)(rot * sheetC) + new Vector2(16f, -24f), sheetS + new Vector2(50f, 50f));
            heldShadow.rectTransform.localRotation = rot;
            heldDim.color = new Color(0.03f, 0.02f, 0.04f, 0.45f * (1f - Mathf.InverseLerp(0.55f, 0.95f, k)));
        }

        static void Piece(RawImage r, Texture tex, Rect uv, Vector2 pivot, Vector2 pos, Vector2 size, Vector3 scale, float shade)
        {
            var rt = r.rectTransform;
            r.texture = tex; r.uvRect = uv;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = pivot; rt.anchoredPosition = pos; rt.sizeDelta = size; rt.localScale = scale;
            r.color = new Color(shade, shade, shade * 0.98f, 1f);
        }

        void BuildHeld()
        {
            held = new GameObject("Held", typeof(RectTransform)).GetComponent<RectTransform>();
            held.SetParent(canvas.transform, false);
            held.gameObject.layer = 5;
            held.anchorMin = Vector2.zero; held.anchorMax = Vector2.one; held.offsetMin = held.offsetMax = Vector2.zero;
            heldDim = held.gameObject.AddComponent<Image>();
            heldDim.raycastTarget = false;
            heldShadow = Dab("Held shadow", held, new Color(0f, 0f, 0f, 0.55f));
            heldPic = new GameObject("Held picture", typeof(RectTransform)).AddComponent<RawImage>();
            heldPic.rectTransform.SetParent(held, false);
            heldPic.gameObject.layer = 5;
            heldPic.raycastTarget = false;
            // raindrops soaking into the newsprint, one now and then
            var rnd = new System.Random(41);
            for (int i = 0; i < 16; i++)
            {
                var s = Dab("Wet spot", heldPic.rectTransform, Color.clear);
                var at = new Vector2(0.08f + 0.84f * (float)rnd.NextDouble(), 0.06f + 0.88f * (float)rnd.NextDouble());
                s.rectTransform.anchorMin = s.rectTransform.anchorMax = at;
                float d = 12f + 22f * (float)rnd.NextDouble();
                s.rectTransform.sizeDelta = new Vector2(d, d * (0.8f + 0.3f * (float)rnd.NextDouble()));
                wet.Add((s, 1.2f + i * 0.42f + 0.3f * (float)rnd.NextDouble()));
            }
            foldRoot = new GameObject("Held, folding", typeof(RectTransform)).GetComponent<RectTransform>();
            foldRoot.SetParent(held, false);
            foldRoot.gameObject.layer = 5;
            Place(foldRoot, Vector2.zero, new Vector2(10f, 10f));
            RawImage FoldPart(string n)
            {
                var r = new GameObject(n, typeof(RectTransform)).AddComponent<RawImage>();
                r.rectTransform.SetParent(foldRoot, false);
                r.gameObject.layer = 5;
                r.raycastTarget = false;
                return r;
            }
            foldA = FoldPart("Stays"); foldB = FoldPart("Turns over");
            foldRoot.gameObject.SetActive(false);
            held.gameObject.SetActive(false);
        }

        /// Selecting a tray icon: the viewer opens it again.
        public void Select(Pickup p)
        {
            if (p == null) return;
            if (trayEnabled) Review(p);
        }

        /// The icon's slot on screen (pixels, origin bottom left), for pointing at it.
        public UnityEngine.Rect? SlotScreenRect(Pickup p)
        {
            foreach (var s in slots)
            {
                if (s.item != p || !s.rect) continue;
                var c = new Vector3[4];
                s.rect.GetWorldCorners(c);   // an overlay canvas: world = screen pixels
                return UnityEngine.Rect.MinMaxRect(c[0].x, c[0].y, c[2].x, c[2].y);
            }
            return null;
        }

        /// The puzzle overlay (the fuse box): the dimmed room, `title`, and the whole task on the
        /// opened box (FusePuzzle: the loose fuse, a lever per room, its instructions card);
        /// every room switched on solves it (`solved`). Esc closes it unsolved (reset next time).
        public void ShowPuzzle(string heading, System.Action solved)
        {
            if (Open) return;
            EnsureUI();
            puzzle = true; puzzleSolved = solved; viewing = null; fromWorld = false;
            openedFrame = Time.frameCount; hot = -1; dwell = 0;
            SetTitle(heading);
            picture.gameObject.SetActive(false); pictureShadow.gameObject.SetActive(false);
            pool.gameObject.SetActive(false);
            puzzlePanel.gameObject.SetActive(true);
            fuses.Reset();
            title.rectTransform.anchoredPosition = new Vector2(0, 470);   // above the large panel
            primary.SetActive(false);   // no buttons: the last room's lever ends it
            putBack.SetActive(false);
            primary.SetProgress(0); primary.SetHot(false);
            OpenViewer();
        }

        /// Her laptop's cable (CablePuzzle): the dimmed room, `heading`, the laptop's back panel
        /// close up and the cable's plug under it; plugged into the port it fits, `connected`.
        /// Esc closes it unplugged.
        public void ShowCable(string heading, Texture panelArt, Texture plugArt, System.Action connected)
        {
            if (Open) return;
            EnsureUI();
            cabling = true; puzzleSolved = connected; viewing = null; fromWorld = false;
            openedFrame = Time.frameCount; hot = -1; dwell = 0;
            SetTitle(heading);
            title.rectTransform.anchoredPosition = new Vector2(0, 470);
            picture.gameObject.SetActive(false); pictureShadow.gameObject.SetActive(false);
            pool.gameObject.SetActive(false);
            puzzlePanel.gameObject.SetActive(false);
            modelSlot.gameObject.SetActive(false);
            cable.Begin(panelArt, plugArt);
            primary.SetActive(false); putBack.SetActive(false);   // no buttons: the plug going in ends it
            OpenViewer();
        }

        /// A framed photo in her hands (PhotoView): the dimmed room, its name, the photo large and
        /// straight, the line under the title; PUT BACK only once its question has been answered
        /// (the first time, the answer puts it back).
        void ShowPhoto(Pickup p, FramedPhoto photo)
        {
            EnsureUI();
            photoItem = p; viewing = null; puzzle = false; fromWorld = true;
            openedFrame = Time.frameCount; hot = -1; dwell = 0;
            SetTitle(p.displayName);
            title.rectTransform.anchoredPosition = new Vector2(0, 470);
            picture.gameObject.SetActive(false); pictureShadow.gameObject.SetActive(false);
            pool.gameObject.SetActive(poolArt);
            puzzlePanel.gameObject.SetActive(false);
            photoView.Begin(photo);
            photoT = Application.isPlaying ? 0f : 1f; photoClosing = false; photoFinish = false;
            ApplyCarry();
            primary.SetActive(false);
            putBack.SetActive(photo.answered && !AutoPutBack);
            putBack.MoveTo(new Vector2(0, -478));
            putBack.SetProgress(0); putBack.SetHot(false);
            // picked up again after its question: no PUT BACK, it goes back by itself
            autoLeft = AutoPutBack && photo.answered ? CarryUp + ViewSecondsDefault : -1f;
            OpenViewer();
        }

        /// A choice between two ways (the hall, after Dad's note): the dimmed room, `heading`, two
        /// buttons (`a`, `b`: the viewer's own, the menus' dwell and hit area) with a line under each.
        /// Resting the gaze on one, or a click, calls `chosen` with 0 or 1 and closes it. No way out
        /// but a choice (the walk's auto-solve picks for a visitor who doesn't).
        public void ShowChoice(string heading, string a, string lineA, string b, string lineB, System.Action<int> chosen)
            => ShowChoice(heading, a, lineA, null, null, b, lineB, null, null, chosen);

        /// The choice as two cards side by side (user, 2026-11-14: "the choosing screen should be
        /// better between the routes; a time estimate too"): each a dark panel with a painted view
        /// of where it goes (`picA` / `picB`, Resources), its button, its line and how long it takes
        /// (`timeA` / `timeB`). A look anywhere on a card counts as on its button; the card under the
        /// eyes lights its border. (Null pictures or times: left out.)
        public void ShowChoice(string heading, string a, string lineA, Texture picA, string timeA, string b, string lineB, Texture picB, string timeB, System.Action<int> chosen)
        {
            if (Open) return;
            EnsureUI();
            choosing = true; chose = chosen; viewing = null; puzzle = false; fromWorld = false;
            openedFrame = Time.frameCount; hot = -1; dwell = 0;
            SetTitle(heading);
            title.rectTransform.anchoredPosition = new Vector2(0, 372);
            picture.gameObject.SetActive(false); pictureShadow.gameObject.SetActive(false);
            pool.gameObject.SetActive(false);
            puzzlePanel.gameObject.SetActive(false);
            modelSlot.gameObject.SetActive(false);
            if (cards == null) BuildCards();
            var pics = new[] { picA, picB }; var times = new[] { timeA, timeB };
            for (int i = 0; i < 2; i++)
            {
                var c = cards[i];
                c.root.gameObject.SetActive(true);
                c.picture.texture = pics[i];
                c.picture.gameObject.SetActive(pics[i] != null);
                c.picFrame.gameObject.SetActive(pics[i] != null);
                c.time.text = times[i] ?? "";
            }
            float X = CardX;
            primary.SetLabel(a); primary.MoveTo(new Vector2(-X, CardY + ButtonY)); primary.SetActive(true);
            putBack.SetLabel(b); putBack.MoveTo(new Vector2(X, CardY + ButtonY)); putBack.SetActive(true);
            primary.SetProgress(0); putBack.SetProgress(0); primary.SetHot(false); putBack.SetHot(false);
            if (!choiceLineA) { choiceLineA = ChoiceLine("Choice line A"); choiceLineB = ChoiceLine("Choice line B"); }
            choiceLineA.text = lineA; choiceLineA.rectTransform.anchoredPosition = new Vector2(-X, CardY + LineY);
            choiceLineB.text = lineB; choiceLineB.rectTransform.anchoredPosition = new Vector2(X, CardY + LineY);
            choiceLineA.gameObject.SetActive(true); choiceLineB.gameObject.SetActive(true);
            // the buttons and lines over their cards
            primary.BringToFront(); putBack.BringToFront();
            choiceLineA.transform.SetAsLastSibling(); choiceLineB.transform.SetAsLastSibling();
            ShowHot();
            openT = 1f; ApplyOpen();
            OpenViewer();
        }

        // the cards (viewer units at 1080p; they fit a 4:3 screen, 1440 wide)
        const float CardX = 300f, CardY = -10f, CardW = 540f, CardH = 560f, PicY = 130f, PicW = 480f, PicH = 270f, ButtonY = -62f, LineY = -150f, TimeY = -214f;
        class Card { public RectTransform root; public Image back; public Image[] border; public RawImage picture; public Image picFrame; public Text time; }
        Card[] cards;

        void BuildCards()
        {
            cards = new Card[2];
            for (int i = 0; i < 2; i++)
            {
                var c = cards[i] = new Card();
                c.root = new GameObject("Choice card " + i, typeof(RectTransform)).GetComponent<RectTransform>();
                c.root.SetParent(viewer, false);
                c.root.gameObject.layer = 5;
                Place(c.root, new Vector2(i == 0 ? -CardX : CardX, CardY), new Vector2(CardW, CardH));
                c.back = Panel("Back", c.root, Vector2.zero, new Vector2(CardW, CardH), new Color(0.045f, 0.03f, 0.045f, 0.84f));
                const float B = 3f;
                c.border = new[]
                {
                    Panel("Top", c.root, new Vector2(0, CardH / 2f - B / 2f), new Vector2(CardW, B), Color.white),
                    Panel("Bottom", c.root, new Vector2(0, -CardH / 2f + B / 2f), new Vector2(CardW, B), Color.white),
                    Panel("Left", c.root, new Vector2(-CardW / 2f + B / 2f, 0), new Vector2(B, CardH), Color.white),
                    Panel("Right", c.root, new Vector2(CardW / 2f - B / 2f, 0), new Vector2(B, CardH), Color.white),
                };
                c.picFrame = Panel("Picture frame", c.root, new Vector2(0, PicY), new Vector2(PicW + 8f, PicH + 8f), new Color(Cream.r, Cream.g, Cream.b, 0.55f));
                c.picture = new GameObject("Picture", typeof(RectTransform)).AddComponent<RawImage>();
                c.picture.rectTransform.SetParent(c.root, false);
                c.picture.gameObject.layer = 5;
                c.picture.raycastTarget = false;
                Place(c.picture.rectTransform, new Vector2(0, PicY), new Vector2(PicW, PicH));
                c.time = Label("Time", c.root, "", 26, AmberText, FontStyle.Bold, TextAnchor.MiddleCenter);
                Place(c.time.rectTransform, new Vector2(0, TimeY), new Vector2(CardW - 40f, 40f));
                c.root.gameObject.SetActive(false);
            }
        }

        Image Panel(string name, Transform parent, Vector2 at, Vector2 size, Color colour)
        {
            var img = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
            img.rectTransform.SetParent(parent, false);
            img.gameObject.layer = 5;
            img.color = colour; img.raycastTarget = false;
            Place(img.rectTransform, at, size);
            return img;
        }

        /// The choice's card under the pointer (0 left, 1 right), or -1.
        int CardAt(Vector2 p)
        {
            if (cards == null) return -1;
            for (int i = 0; i < 2; i++)
                if (cards[i].root.gameObject.activeSelf && RectTransformUtility.RectangleContainsScreenPoint(cards[i].root, p, null)) return i;
            return -1;
        }

        /// The cards' look: the one under the eyes (or being chosen) brighter, its border amber.
        void ShowCards()
        {
            if (cards == null) return;
            for (int i = 0; i < 2; i++)
            {
                bool on = hot == i;
                float k = on ? Mathf.Clamp01(dwell / Need(i)) : 0f;
                var edge = on ? Color.Lerp(new Color(Amber.r, Amber.g, Amber.b, 0.8f), Amber, k) : new Color(Cream.r, Cream.g, Cream.b, 0.35f);
                foreach (var b in cards[i].border) b.color = edge;
                cards[i].back.color = on ? new Color(0.07f, 0.045f, 0.06f, 0.9f) : new Color(0.045f, 0.03f, 0.045f, 0.84f);
                cards[i].picture.color = on ? Color.white : new Color(0.8f, 0.78f, 0.76f);
            }
        }

        Text ChoiceLine(string name)
        {
            var t = PlainLabel(name, viewer, "", 30);
            t.rectTransform.sizeDelta = new Vector2(500, 90);
            t.fontStyle = FontStyle.Italic;
            t.color = new Color(Cream.r, Cream.g, Cream.b, 0.88f);
            return t;
        }

        /// The choice is up (ShowChoice), and its buttons' centres on screen (0 left, 1 right).
        public bool ChoiceOpen => choosing;

        /// Takes way `i` of the choice up (the walk's auto-solve, tests): as if the gaze had chosen it.
        public void Choose(int i)
        {
            if (!choosing) return;
            var cb = chose;
            Close();
            cb?.Invoke(i == 1 ? 1 : 0);
        }

        void Close()
        {
            if (choosing)
            {
                choosing = false; chose = null;
                putBack.SetLabel("PUT BACK");   // the viewer's own again (Show sets the other's)
                if (choiceLineA) { choiceLineA.gameObject.SetActive(false); choiceLineB.gameObject.SetActive(false); }
                if (cards != null) foreach (var c in cards) c.root.gameObject.SetActive(false);
            }
            if (photoItem != null) photoView.End();
            if (cabling) cable.End();
            viewing = null; puzzle = false; cabling = false; puzzleSolved = null; photoItem = null; hot = -1; dwell = 0; autoLeft = -1f;
            photoClosing = false; photoT = 1f; openT = 1f;
            viewerDim.color = DimColour; TitleAlpha(1f);
            if (modelSlot && modelSlot.gameObject.activeSelf) { modelSlot.gameObject.SetActive(false); InspectStage.Hide(); }
            viewer.gameObject.SetActive(false);
            if (Application.isPlaying) { Cursor.lockState = prevLock; Cursor.visible = prevVisible; }   // gaze mode keeps its hidden cursor
        }

        void Show(Pickup p, bool world)
        {
            EnsureUI();
            viewing = p; puzzle = false; fromWorld = world; openedFrame = Time.frameCount; hot = -1; dwell = 0;
            SetTitle(p.displayName);
            title.rectTransform.anchoredPosition = new Vector2(0, 420);
            // the object itself in 3D, turning (Ren's headset), or its picture, a little askew
            bool in3D = p.inspect3D;
            if (in3D) model.texture = InspectStage.Show(p.gameObject);
            modelSlot.gameObject.SetActive(in3D);
            picture.texture = p.image;
            float size = PictureSize * Mathf.Max(0.5f, p.viewSize);   // (the open book: bigger, its page readable)
            picture.rectTransform.sizeDelta = new Vector2(size, size);
            pictureShadow.rectTransform.sizeDelta = new Vector2(size + 16f, size + 16f);
            picture.gameObject.SetActive(!in3D); pictureShadow.gameObject.SetActive(!in3D && !p.ownShadow);
            pool.gameObject.SetActive(!in3D && poolArt);
            puzzlePanel.gameObject.SetActive(false);
            openT = world && Application.isPlaying ? 0f : 1f;
            ApplyOpen();
            primary.SetLabel(world ? "KEEP" : "CLOSE");
            putBack.MoveTo(new Vector2(170, -350));
            // one button, centred, when the item has nowhere to go back to (the house key)
            primary.MoveTo(new Vector2(p.canPutBack ? -170 : 0, -350));
            putBack.SetActive(p.canPutBack);
            primary.SetActive(true);
            primary.SetProgress(0); putBack.SetProgress(0); primary.SetHot(false); putBack.SetHot(false);
            if (AutoPutBack) { primary.SetActive(false); putBack.SetActive(false); }
            autoLeft = AutoPutBack ? OpenTime + ViewSeconds(p) : -1f;
            OpenViewer();
        }

        void OpenViewer()
        {
            viewer.gameObject.SetActive(true);
            if (Application.isPlaying)
            {
                prevLock = Cursor.lockState; prevVisible = Cursor.visible;
                Cursor.lockState = CursorLockMode.None; Cursor.visible = false;   // the HUD's reticle is the pointer here too
                // start the pointer in the middle of the screen, on neither button
                Mouse.current?.WarpCursorPosition(new Vector2(Screen.width / 2f, Screen.height / 2f));
            }
        }

        // ------------------------------------------------------------------ pointer: hover, click, dwell

        /// The pointer the reticle shows: a captured mouse aims with the crosshair (screen centre);
        /// in the world in gaze mode, the eye pointer (with its gaze assist); otherwise -- the
        /// viewer up, or a free mouse -- the gaze itself (GazeOverride: the Tobii bridge, the
        /// scripted gaze), else the mouse.
        Vector2 Pointer()
        {
            if (Cursor.lockState == CursorLockMode.Locked || !PlayerController.HasGaze) return new Vector2(Screen.width / 2f, Screen.height / 2f);
            if (!player) player = FindAnyObjectByType<PlayerController>();
            if (!Open && player && player.GazeActive) return player.AimScreenPoint;
            return PlayerController.GazePoint;
        }

        /// A button's centre on screen (0 KEEP / CLOSE, 1 PUT BACK), for scripted gazes.
        public Vector2 TargetCentre(int target) => (target == 0 ? primary : putBack).Centre;

        int TrayIndexAt(Vector2 p)
        {
            if (Cursor.lockState == CursorLockMode.Locked) return -1;   // the crosshair can't reach the tray
            if (trayGroup && trayGroup.alpha < 0.6f) return -1;         // it isn't up
            for (int i = 0; i < slots.Count; i++)
                if (slots[i].rect && RectTransformUtility.RectangleContainsScreenPoint(slots[i].rect, p, null)) return i;
            return -1;
        }

        int TargetAt(Vector2 p)
        {
            if (viewing != null || puzzle || cabling || photoItem != null || choosing)
            {
                if (Time.frameCount == openedFrame) return -1;
                if (primary.Contains(p)) return 0;
                if (putBack.Contains(p)) return 1;
                if (choosing) return CardAt(p);   // anywhere on a way's card
                return -1;
            }
            int i = TrayIndexAt(p);
            if (i < 0 || leaving.ContainsKey(slots[i].item)) return -1;
            if (!trayEnabled) return -1;
            return 10 + i;
        }

        void Fire(int target)
        {
            hot = -1; dwell = 0;
            if (target == 0) Primary();
            else if (target == 1) PutBack();
            else if (target >= 10 && target - 10 < slots.Count) Select(slots[target - 10].item);
        }

        void Update()
        {
            if (!canvas || DevPause.Paused) return;   // the viewer runs on unscaled time: frozen by hand
            TickTray();
            if (openT < 1f) { openT = Mathf.Min(1f, openT + Time.unscaledDeltaTime / OpenTime); ApplyOpen(); }
            if (photoItem != null && (photoClosing || photoT < 1f))
            {
                // carried up from the table, or back down to it: nothing takes the gaze meanwhile
                photoT = photoClosing ? Mathf.Max(0f, photoT - Time.unscaledDeltaTime / CarryDown) : Mathf.Min(1f, photoT + Time.unscaledDeltaTime / CarryUp);
                ApplyCarry();
                if (photoClosing && photoT <= 0f) { photoFinish = true; PutBack(); }
                return;
            }
            var kb = Keyboard.current; var ms = Mouse.current;
            if (choosing && Time.frameCount != openedFrame && kb != null)
            {
                // the developer's keys: 1 / 2 (Enter and Esc mean nothing here: neither is a way)
                if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) { Choose(0); return; }
                if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame) { Choose(1); return; }
            }
            else if (Open && Time.frameCount != openedFrame && kb != null)
            {
                if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame) { Primary(); return; }   // (Space is the developer's pause)
                if (kb.backspaceKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame) { if (puzzle || cabling || photoItem != null || (fromWorld && viewing.canPutBack)) PutBack(); else Primary(); return; }
            }
            Animate();
            // (AutoPutBack) its time in the viewer is up: back where it was found
            if (autoLeft > 0f && (viewing != null || photoItem != null) && (autoLeft -= Time.unscaledDeltaTime) <= 0f)
            {
                autoLeft = -1f;
                // from the world: back where it was found; from the tray (or one that can't go back): closed
                if (photoItem != null || (fromWorld && viewing.canPutBack)) PutBack(); else Primary();
                return;
            }

            if (puzzle && fuses != null && Time.frameCount != openedFrame)
            {
                fuses.Tick(Pointer(), ms != null && ms.leftButton.wasPressedThisFrame, Time.unscaledDeltaTime);
                if (fuses.Done) { Primary(); return; }
            }
            if (cabling && Time.frameCount != openedFrame && !PlayerController.GazeLost)   // eyes lost: the plug waits where it is
            {
                cable.Tick(Pointer(), ms != null && ms.leftButton.wasPressedThisFrame, Time.unscaledDeltaTime);
                if (cable.Done) { Primary(); return; }
            }
            if (photoItem != null && Time.frameCount != openedFrame)
            {
                photoView.Tick(Pointer(), ms != null && ms.leftButton.wasPressedThisFrame, Time.unscaledDeltaTime);
                if (photoView.Done) { PutBack(); return; }   // she puts it back
            }
            int t = TargetAt(Pointer());
            if (t >= 0 && ms != null && ms.leftButton.wasPressedThisFrame) { Fire(t); return; }
            if (t >= 0 && t == hot) { dwell += Time.unscaledDeltaTime; offTarget = 0; }
            else if (t >= 0) { hot = t; dwell = 0; offTarget = 0; }
            else if (hot >= 0 && (offTarget += Time.unscaledDeltaTime) > dwellGrace) { hot = -1; dwell = 0; }
            ShowHot();
            if (hot >= 0 && dwell >= Need(hot)) { Sfx.Confirm(); Fire(hot); }   // (a gaze dwell completed: the soft tick)
        }

        const float OpenTime = 0.42f, CarryUp = 0.65f, CarryDown = 0.85f, PictureSize = 540f;
        bool photoFinish;
        static readonly Color DimColour = new Color(0.07f, 0.045f, 0.08f, 0.86f);

        /// The tray comes up for a while when something goes in, and when the gaze goes to its corner.
        /// (User, 2026-11-14: looking left to turn kept bringing it up -- its trigger grew with the
        /// stack, five items reached almost to the top of the CRT, over the edge that turns the view.)
        /// During the walk (`trayEnabled` off: nothing in it can be used) the gaze never brings it up,
        /// only something going in. After it, a small corner opens it -- the bottom slot, at the very
        /// bottom left, whatever the stack's height -- and once up it stays while the gaze is on it.
        void TickTray()
        {
            if (!trayGroup) return;
            bool want = false;
            if (!Open && items.Count > 0 && !PauseMenu.IsOpen)
            {
                float k = Screen.height / Ref;
                var p = Pointer();
                bool gaze = trayEnabled && Cursor.lockState != CursorLockMode.Locked;
                bool corner = p.x < (TrayX + SlotW + 20f) * k && p.y < (TrayY + SlotH) * k;
                bool onTray = p.x < (TrayX + SlotW + 50f) * k && p.y < (TrayY + items.Count * (SlotH + SlotGap) + 50f) * k;
                want = (gaze && (corner || (onTray && trayGroup.alpha > 0.5f))) || Time.unscaledTime < revealUntil || hot >= 10;
            }
            trayGroup.alpha = Mathf.MoveTowards(trayGroup.alpha, want ? 1f : 0f, Time.unscaledDeltaTime / (want ? 0.22f : 0.6f));
        }

        /// A picture rising from where the thing lay.
        void ApplyOpen()
        {
            float e = Ease(openT);
            var at = Vector2.Lerp(carryFrom, new Vector2(0, 50), e);
            float s = Mathf.Lerp(carryScale, 1f, e);
            picture.rectTransform.anchoredPosition = at;
            picture.rectTransform.localScale = Vector3.one * s;
            pictureShadow.rectTransform.anchoredPosition = at + new Vector2(12, -16) * s;
            pictureShadow.rectTransform.localScale = Vector3.one * s;
            var c = DimColour; c.a *= e; viewerDim.color = c;
            TitleAlpha(e);
            pool.color = new Color(1f, 1f, 1f, PoolAlpha * e);
        }

        /// The framed photo between the table and her hands.
        void ApplyCarry()
        {
            float e = Ease(photoT);
            photoView.SetCarry(e, carryFrom, carryScale);
            var c = DimColour; c.a *= e; viewerDim.color = c;
            TitleAlpha(Mathf.InverseLerp(0.5f, 1f, e));
            pool.color = new Color(1f, 1f, 1f, PoolAlpha * e);
        }

        const float PoolAlpha = 0.16f;

        void ShowHot()
        {
            float k = hot >= 0 ? Mathf.Clamp01(dwell / Need(hot)) : 0f;
            if (viewing != null || puzzle || cabling || photoItem != null || choosing)
            {
                primary.SetHot(hot == 0); putBack.SetHot(hot == 1);
                primary.SetProgress(hot == 0 ? k : 0); putBack.SetProgress(hot == 1 ? k : 0);
                if (choosing) ShowCards();
            }
            for (int i = 0; i < slots.Count; i++)
            {
                bool on = hot == 10 + i;
                slots[i].back.color = slotArt ? (on ? Warm : Cold) : (on ? WashHot : Wash);
                slots[i].rect.localScale = Vector3.one * ((on ? 1.05f : 1f) * SlotScale(slots[i].item));
                slots[i].bar.sizeDelta = new Vector2((Icon - 20) * (on ? k : 0), 6);
            }
        }

        /// Arrival: a quick overshoot and settle (0.5 s). Leaving: a shrink (0.35 s).
        float SlotScale(Pickup p)
        {
            float k = 1f;
            if (arrived.TryGetValue(p, out var a))
            {
                float t = (Time.unscaledTime - a) / 0.5f;
                k = t >= 1f ? 1f : t < 0.45f ? Mathf.SmoothStep(0f, 1.14f, t / 0.45f) : Mathf.Lerp(1.14f, 1f, Mathf.SmoothStep(0f, 1f, (t - 0.45f) / 0.55f));
            }
            if (leaving.TryGetValue(p, out var l)) k *= 1f - Mathf.SmoothStep(0f, 1f, (Time.unscaledTime - l) / 0.35f);
            return k;
        }

        /// Ends finished arrivals and takes out items that have shrunk away.
        void Animate()
        {
            if (arrived.Count > 0) foreach (var p in new List<Pickup>(arrived.Keys)) if (Time.unscaledTime - arrived[p] > 0.5f) arrived.Remove(p);
            if (leaving.Count == 0) return;
            bool changed = false;
            foreach (var p in new List<Pickup>(leaving.Keys))
                if (Time.unscaledTime - leaving[p] > 0.35f) { leaving.Remove(p); items.Remove(p); changed = true; }
            if (changed) { hot = -1; dwell = 0; RebuildTray(); }
        }

        /// Editor snapshots: show a target (button 0 / 1) hovered with its dwell part done.
        public void PreviewHover(int target, float progress)
        {
            hot = target; dwell = progress * Need(target);
            ShowHot();
        }

        // ------------------------------------------------------------------ UI

        /// Editor snapshots render the overlay through their own camera.
        public void SetPreviewCamera(Camera cam)
        {
            EnsureUI();
            canvas.renderMode = cam ? RenderMode.ScreenSpaceCamera : RenderMode.ScreenSpaceOverlay;
            canvas.worldCamera = cam;
            canvas.planeDistance = 1f;
        }

        public void DestroyUI()
        {
            if (canvas) { if (Application.isPlaying) Destroy(canvas.gameObject); else DestroyImmediate(canvas.gameObject); }
            canvas = null;
            slots.Clear();
            held = null; wet.Clear();
        }

        public void EnsureUI()
        {
            if (canvas) return;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            blob = Sprite.Create(BlobTexture(), new Rect(0, 0, 256, 256), new Vector2(0.5f, 0.5f));

            var root = new GameObject("Inventory UI", typeof(RectTransform));
            root.layer = 5;
            root.hideFlags = HideFlags.DontSave;
            root.transform.SetParent(transform, false);
            canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, Ref);
            scaler.matchWidthOrHeight = 1f;

            tray = Rect("Tray", root.transform, new Vector2(TrayX, TrayY), new Vector2(SlotW, 10));
            trayGroup = tray.gameObject.AddComponent<CanvasGroup>();
            trayGroup.blocksRaycasts = false; trayGroup.interactable = false;
            trayGroup.alpha = Application.isPlaying ? 0f : 1f;   // (editor snapshots show it)
            trayHeader = Label("Header", tray, "", 18, AmberText, FontStyle.Bold, TextAnchor.LowerCenter);
            BuildViewer(root.transform);
            RebuildTray();
        }

        void BuildViewer(Transform root)
        {
            viewer = new GameObject("Viewer", typeof(RectTransform)).GetComponent<RectTransform>();
            viewer.SetParent(root, false);
            viewer.gameObject.layer = 5;
            viewer.anchorMin = Vector2.zero; viewer.anchorMax = Vector2.one; viewer.offsetMin = viewer.offsetMax = Vector2.zero;
            var dim = viewerDim = viewer.gameObject.AddComponent<Image>();
            // dusk-plum dim. 0.86: UI blends in linear space, where a dark veil reads much
            // weaker than its alpha (0.62 barely dimmed the room)
            dim.color = DimColour;
            dim.raycastTarget = false;

            // a pool of lamplight in the dimmed room, the thing lying in it
            pool = new GameObject("Light pool", typeof(RectTransform)).AddComponent<RawImage>();
            pool.rectTransform.SetParent(viewer, false);
            pool.gameObject.layer = 5;
            pool.texture = poolArt; pool.raycastTarget = false;
            pool.color = new Color(1f, 1f, 1f, PoolAlpha);
            Place(pool.rectTransform, new Vector2(0, 40), new Vector2(1180, 1000));
            pool.gameObject.SetActive(false);

            // no card: the title, the note and the buttons float on the dimmed room. The title is
            // lettered (Tools/ui_labels.py): the Text only if a name has no art
            title = Label("Title", viewer, "", 54, Cream, FontStyle.Bold, TextAnchor.MiddleCenter);
            Place(title.rectTransform, new Vector2(0, 420), new Vector2(900, 74));
            titleArt = new GameObject("Title art", typeof(RectTransform)).AddComponent<RawImage>();
            titleArt.rectTransform.SetParent(title.rectTransform, false);
            titleArt.gameObject.layer = 5;
            titleArt.raycastTarget = false;
            Place(titleArt.rectTransform, Vector2.zero, new Vector2(800, 100));

            // the note lies a little askew -- informal, still easy to read (6 degrees)
            const float Tilt = -6f, Size = PictureSize;
            var shadow = pictureShadow = Dab("Picture shadow", viewer, new Color(0, 0, 0, 0.5f));
            Place(shadow.rectTransform, new Vector2(12, 34), new Vector2(Size + 16, Size + 16));
            shadow.rectTransform.localRotation = Quaternion.Euler(0, 0, Tilt);
            picture = new GameObject("Picture", typeof(RectTransform)).AddComponent<RawImage>();
            picture.rectTransform.SetParent(viewer, false);
            Place(picture.rectTransform, new Vector2(0, 50), new Vector2(Size, Size));
            picture.rectTransform.localRotation = Quaternion.Euler(0, 0, Tilt);
            picture.raycastTarget = false;

            // a 3D item (InspectStage's texture): a square whose edges fade into the dimmed room
            modelSlot = new GameObject("3D view", typeof(RectTransform)).GetComponent<RectTransform>();
            modelSlot.SetParent(viewer, false);
            modelSlot.gameObject.layer = 5;
            Place(modelSlot, new Vector2(0, 36), new Vector2(840, 840));
            modelSlot.SetAsFirstSibling();   // under the title and the buttons
            model = new GameObject("Model", typeof(RectTransform)).AddComponent<RawImage>();
            model.rectTransform.SetParent(modelSlot, false);
            model.gameObject.layer = 5;
            Place(model.rectTransform, Vector2.zero, new Vector2(840, 840));
            model.raycastTarget = false;
            // a soft round fade into the room, no corners (user, 2026-11-14: the render's square
            // showed through RectMask2D's straight-edged softness -- kept only if the shader's missing)
            var fade = Resources.Load<Shader>("UiRadialFade");
            if (fade) model.material = new Material(fade) { name = "UiRadialFade (3D view)" };
            else modelSlot.gameObject.AddComponent<RectMask2D>().softness = new Vector2Int(230, 230);
            // the render's black comes out of the grade lifted (~42, 28, 52 at 1080p) above the
            // dimmed room round it (~28, 18, 30 where it's dark): tinted part way down, and its
            // edges fade over 230 px
            model.color = new Color(0.76f, 0.74f, 0.68f);
            modelSlot.gameObject.SetActive(false);

            // the puzzle's place: the opened fuse box, landscape (1500 x 800 at 1080p: big targets for the eye)
            var panel = new GameObject("Puzzle panel", typeof(RectTransform)).AddComponent<RawImage>();
            panel.rectTransform.SetParent(viewer, false);
            panel.gameObject.layer = 5;
            Place(panel.rectTransform, new Vector2(0, -20), new Vector2(FuseBoxArt.W, FuseBoxArt.H));
            panel.raycastTarget = false;
            puzzlePanel = panel.rectTransform;
            fuses = new FusePuzzle(panel, font);
            puzzlePanel.gameObject.SetActive(false);
            photoView = new PhotoView(viewer, font);
            title.transform.SetAsLastSibling();   // over the photo as it's carried up
            cable = new CablePuzzle(viewer, font);

            primary = new PixelButton(viewer, "KEEP", new Vector2(-170, -350));
            putBack = new PixelButton(viewer, "PUT BACK", new Vector2(170, -350));
            primary.HitArea = putBack.HitArea = PauseMenu.MenuHitArea;   // as the menus' (the 60 px gap between them stays 34)
            viewer.gameObject.SetActive(false);
        }

        void RebuildTray()
        {
            if (!tray) return;
            foreach (var s in slots) if (s.rect) { if (Application.isPlaying) Destroy(s.rect.gameObject); else DestroyImmediate(s.rect.gameObject); }
            slots.Clear();
            for (int i = 0; i < items.Count; i++) slots.Add(MakeSlot(items[i], i));
            trayHeader.gameObject.SetActive(false);
        }

        Slot MakeSlot(Pickup item, int index)
        {
            var slot = Rect("Item " + item.displayName, tray, new Vector2(0, index * (SlotH + SlotGap)), new Vector2(SlotW, SlotH));
            // a patch of the leather of her bag (user: no white card behind the items), the item
            // lying on it with a soft shadow; nothing moves on its own
            Graphic back;
            if (slotArt)
            {
                var leather = new GameObject("Leather", typeof(RectTransform)).AddComponent<RawImage>();
                leather.rectTransform.SetParent(slot, false);
                leather.gameObject.layer = 5;
                leather.texture = slotArt; leather.raycastTarget = false; leather.color = Cold;
                back = leather;
                Corner(leather.rectTransform, new Vector2(SlotW / 2, SlotH / 2), new Vector2(SlotW + 12, SlotH + 2));
            }
            else
            {
                back = Dab("Back", slot, Wash);
                Corner(back.rectTransform, new Vector2(SlotW / 2, SlotH - Icon / 2 - 6), new Vector2(Icon + 10, Icon + 10));
            }
            var sh = Dab("Shadow", slot, new Color(0, 0, 0, 0.22f));
            Corner(sh.rectTransform, new Vector2(SlotW / 2 + 5, SlotH - Icon / 2 - 20), new Vector2(Icon - 18, Icon - 18));
            var icon = new GameObject("Icon", typeof(RectTransform)).AddComponent<RawImage>();
            icon.rectTransform.SetParent(slot, false);
            icon.gameObject.layer = 5;
            Corner(icon.rectTransform, new Vector2(SlotW / 2, SlotH - Icon / 2 - 14), new Vector2(Icon - 22, Icon - 22));
            icon.rectTransform.localRotation = Quaternion.Euler(0, 0, -3f);
            icon.texture = item.image;
            icon.raycastTarget = false;
            var art = TitleArt(item.displayName);
            if (art)
            {
                var name = new GameObject("Name", typeof(RectTransform)).AddComponent<RawImage>();
                name.rectTransform.SetParent(slot, false);
                name.gameObject.layer = 5;
                name.texture = art; name.raycastTarget = false;
                Corner(name.rectTransform, new Vector2(SlotW / 2, 26), new Vector2(SlotW - 18, (SlotW - 18) / 8f));
            }
            else
            {
                var label = Label("Name", slot, item.displayName, 22, Cream, FontStyle.Bold, TextAnchor.UpperCenter);
                Corner(label.rectTransform, new Vector2(SlotW / 2, 26), new Vector2(SlotW, 32));
            }
            // dwell progress: an amber bar growing under the icon
            var bar = new GameObject("Dwell", typeof(RectTransform)).AddComponent<Image>();
            bar.rectTransform.SetParent(slot, false);
            bar.color = Amber; bar.raycastTarget = false;
            bar.rectTransform.anchorMin = bar.rectTransform.anchorMax = Vector2.zero;
            bar.rectTransform.pivot = new Vector2(0, 0.5f);
            bar.rectTransform.anchoredPosition = new Vector2(SlotW / 2 - (Icon - 20) / 2, SlotH - Icon - 18);
            bar.rectTransform.sizeDelta = new Vector2(0, 6);
            return new Slot { item = item, rect = slot, back = back, bar = bar.rectTransform };
        }

        // ------------------------------------------------------------------ helpers

        static RectTransform Rect(string name, Transform parent, Vector2 pos, Vector2 size)
        {
            var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.gameObject.layer = 5;
            rt.anchorMin = rt.anchorMax = Vector2.zero; rt.pivot = Vector2.zero;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            return rt;
        }

        /// Position from the parent's centre.
        static void Place(RectTransform rt, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos; rt.sizeDelta = size;
        }

        /// Position from the parent's bottom-left corner (tray, slots).
        static void Corner(RectTransform rt, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = Vector2.zero; rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos; rt.sizeDelta = size;
        }

        Image Dab(string name, Transform parent, Color c)
        {
            var img = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
            img.rectTransform.SetParent(parent, false);
            img.gameObject.layer = 5;
            img.sprite = blob; img.color = c; img.raycastTarget = false;
            return img;
        }

        Text Label(string name, Transform parent, string text, int size, Color c, FontStyle style, TextAnchor anchor)
        {
            var t = new GameObject(name, typeof(RectTransform)).AddComponent<Text>();
            t.rectTransform.SetParent(parent, false);
            t.gameObject.layer = 5;
            t.font = font; t.text = text; t.fontSize = size; t.color = c; t.fontStyle = style; t.alignment = anchor;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            var s = t.gameObject.AddComponent<Shadow>();
            s.effectColor = new Color(0, 0, 0, 0.75f); s.effectDistance = new Vector2(2, -2);
            return t;
        }

        /// A gouache dab: a rounded shape whose edge wanders like a brush stroke.
        static Texture2D BlobTexture()
        {
            const int S = 256;
            var t = new Texture2D(S, S, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, name = "ui_dab", hideFlags = HideFlags.DontSave };
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float u = (x + 0.5f) / S * 2f - 1f, v = (y + 0.5f) / S * 2f - 1f;
                    float qx = Mathf.Abs(u) - 0.68f, qy = Mathf.Abs(v) - 0.68f;
                    float d = new Vector2(Mathf.Max(qx, 0), Mathf.Max(qy, 0)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0) - 0.22f;
                    float n = (Mathf.PerlinNoise(x * 0.045f, y * 0.045f) - 0.5f) * 0.11f + (Mathf.PerlinNoise(x * 0.14f + 40f, y * 0.14f + 17f) - 0.5f) * 0.05f;
                    float a = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.035f, 0.012f, d + n));
                    float b = 0.9f + 0.1f * Mathf.PerlinNoise(x * 0.02f + 7f, y * 0.09f + 3f);
                    px[y * S + x] = new Color32((byte)(255 * b), (byte)(255 * b), (byte)(255 * b), (byte)(255 * a));
                }
            t.SetPixels32(px);
            t.Apply();
            return t;
        }

        // ------------------------------------------------------------------ pixel button

        /// A pixel-art button (after the reference: stepped corners, white outline on black, a
        /// pale second outline offset underneath, blocky capitals). Three layers, all point
        /// filtered: the frame, an amber dwell fill growing left to right inside it, the letters.
        internal class PixelButton
        {
            const int W = 70, H = 20, Under = 2;   // in pixel-art pixels
            readonly RectTransform rect;
            readonly RawImage frame, letters;
            readonly RectTransform fill;
            readonly Texture2D frameCold, frameHot;
            bool isHot;

            public PixelButton(Transform parent, string label, Vector2 pos)
            {
                rect = new GameObject("Button " + label, typeof(RectTransform)).GetComponent<RectTransform>();
                rect.SetParent(parent, false);
                rect.gameObject.layer = 5;
                Place(rect, pos, new Vector2(W * Px, (H + Under) * Px));
                frameCold = Frame(Color.white, Hex("#F4E3A1"));
                frameHot = Frame(Amber, Hex("#FFDCA8"));
                frame = Layer("Frame", frameCold);
                var f = new GameObject("Dwell", typeof(RectTransform)).AddComponent<Image>();
                f.rectTransform.SetParent(rect, false);
                f.color = new Color(Amber.r, Amber.g, Amber.b, 0.42f); f.raycastTarget = false;
                fill = f.rectTransform;
                fill.anchorMin = fill.anchorMax = Vector2.zero; fill.pivot = Vector2.zero;
                fill.anchoredPosition = new Vector2(2 * Px, (Under + 2) * Px);
                fill.sizeDelta = new Vector2(0, (H - 4) * Px);
                letters = Layer("Letters", null);
                SetLabel(label);
            }

            RawImage Layer(string name, Texture tex)
            {
                var r = new GameObject(name, typeof(RectTransform)).AddComponent<RawImage>();
                r.rectTransform.SetParent(rect, false);
                r.rectTransform.anchorMin = Vector2.zero; r.rectTransform.anchorMax = Vector2.one;
                r.rectTransform.offsetMin = r.rectTransform.offsetMax = Vector2.zero;
                r.texture = tex; r.raycastTarget = false;
                return r;
            }

            /// The hit area as a multiple of the drawn button's area (1: the button; the title's and
            /// the pause menu's are 1.2 -- each side x sqrt 1.2, about the same centre).
            public float HitArea = 1f;

            public bool Contains(Vector2 screen)
            {
                if (!rect || !rect.gameObject.activeInHierarchy) return false;
                if (HitArea <= 1f) return RectTransformUtility.RectangleContainsScreenPoint(rect, screen, null);
                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, screen, null, out var local)) return false;
                var r = rect.rect;
                var half = r.size * (0.5f * Mathf.Sqrt(HitArea));
                return Mathf.Abs(local.x - r.center.x) <= half.x && Mathf.Abs(local.y - r.center.y) <= half.y;
            }
            public Vector2 Centre => RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
            public void SetHot(bool on) { if (on == isHot) return; isHot = on; frame.texture = on ? frameHot : frameCold; }
            public void MoveTo(Vector2 pos) => rect.anchoredPosition = pos;
            public void SetActive(bool on) => rect.gameObject.SetActive(on);
            public void BringToFront() => rect.SetAsLastSibling();
            public bool Active => rect.gameObject.activeSelf;
            public void SetProgress(float k) { fill.sizeDelta = new Vector2(Mathf.Round(k * (W - 4)) * Px, (H - 4) * Px); }   // whole pixels

            public void SetLabel(string label)
            {
                var t = NewTex();
                int tw = label.Length * 6 - 1, x0 = (W - tw) / 2, y0 = Under + (H - 7) / 2;
                for (int i = 0; i < label.Length; i++)
                {
                    if (!Glyphs.TryGetValue(label[i], out var g)) continue;
                    for (int gy = 0; gy < 7; gy++)
                        for (int gx = 0; gx < 5; gx++)
                            if (g[gy][gx] == '#') t.SetPixel(x0 + i * 6 + gx, y0 + 6 - gy, Color.white);
                }
                t.Apply();
                letters.texture = t;
            }

            static Texture2D NewTex()
            {
                var t = new Texture2D(W, H + Under, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
                t.SetPixels32(new Color32[W * (H + Under)]);
                return t;
            }

            /// Inside the stepped-corner rectangle whose bottom row is y0.
            static bool Inside(int x, int y, int y0)
            {
                int ly = y - y0;
                if (x < 0 || x >= W || ly < 0 || ly >= H) return false;
                int dx = Mathf.Min(x, W - 1 - x), dy = Mathf.Min(ly, H - 1 - ly);
                return dx + dy >= 2;   // a stepped corner, like the reference
            }

            static bool Edge(int x, int y, int y0) =>
                Inside(x, y, y0) && (!Inside(x - 1, y, y0) || !Inside(x + 1, y, y0) || !Inside(x, y - 1, y0) || !Inside(x, y + 1, y0));

            static Texture2D Frame(Color line, Color under)
            {
                var t = NewTex();
                var ink = new Color(0.06f, 0.045f, 0.07f, 0.94f);
                for (int y = 0; y < H + Under; y++)
                    for (int x = 0; x < W; x++)
                    {
                        if (Edge(x, y, Under)) t.SetPixel(x, y, line);            // the button
                        else if (Inside(x, y, Under)) t.SetPixel(x, y, ink);
                        else if (Edge(x, y, 0)) t.SetPixel(x, y, under);          // its offset under-line
                    }
                t.Apply();
                return t;
            }

            // 5 x 7 capitals, top row first
            static readonly Dictionary<char, string[]> Glyphs = new Dictionary<char, string[]>
            {
                { 'A', new[] { ".###.", "#...#", "#...#", "#####", "#...#", "#...#", "#...#" } },
                { 'B', new[] { "####.", "#...#", "#...#", "####.", "#...#", "#...#", "####." } },
                { 'C', new[] { ".###.", "#...#", "#....", "#....", "#....", "#...#", ".###." } },
                { 'D', new[] { "####.", "#...#", "#...#", "#...#", "#...#", "#...#", "####." } },
                { 'G', new[] { ".###.", "#...#", "#....", "#.###", "#...#", "#...#", ".###." } },
                { 'Q', new[] { ".###.", "#...#", "#...#", "#...#", "#.#.#", "#..#.", ".##.#" } },
                { 'E', new[] { "#####", "#....", "#....", "####.", "#....", "#....", "#####" } },
                { 'I', new[] { "#####", "..#..", "..#..", "..#..", "..#..", "..#..", "#####" } },
                { 'M', new[] { "#...#", "##.##", "#.#.#", "#.#.#", "#...#", "#...#", "#...#" } },
                { 'N', new[] { "#...#", "##..#", "#.#.#", "#..##", "#...#", "#...#", "#...#" } },
                { 'R', new[] { "####.", "#...#", "#...#", "####.", "#.#..", "#..#.", "#...#" } },
                { 'W', new[] { "#...#", "#...#", "#...#", "#.#.#", "#.#.#", "##.##", "#...#" } },
                { 'K', new[] { "#...#", "#..#.", "#.#..", "##...", "#.#..", "#..#.", "#...#" } },
                { 'L', new[] { "#....", "#....", "#....", "#....", "#....", "#....", "#####" } },
                { 'O', new[] { ".###.", "#...#", "#...#", "#...#", "#...#", "#...#", ".###." } },
                { 'P', new[] { "####.", "#...#", "#...#", "####.", "#....", "#....", "#...." } },
                { 'S', new[] { ".####", "#....", "#....", ".###.", "....#", "....#", "####." } },
                { 'T', new[] { "#####", "..#..", "..#..", "..#..", "..#..", "..#..", "..#.." } },
                { 'U', new[] { "#...#", "#...#", "#...#", "#...#", "#...#", "#...#", ".###." } },
                { ' ', new[] { ".....", ".....", ".....", ".....", ".....", ".....", "....." } },
                { '\'', new[] { "..#..", "..#..", ".#...", ".....", ".....", ".....", "....." } },
                { 'F', new[] { "#####", "#....", "#....", "####.", "#....", "#....", "#...." } },
                { 'H', new[] { "#...#", "#...#", "#...#", "#####", "#...#", "#...#", "#...#" } },
                { 'V', new[] { "#...#", "#...#", "#...#", "#...#", "#...#", ".#.#.", "..#.." } },
                { 'Y', new[] { "#...#", "#...#", ".#.#.", "..#..", "..#..", "..#..", "..#.." } },
                { 'X', new[] { "#...#", "#...#", ".#.#.", "..#..", ".#.#.", "#...#", "#...#" } },   // (EXIT, the end screen)
            };
        }
    }
}
