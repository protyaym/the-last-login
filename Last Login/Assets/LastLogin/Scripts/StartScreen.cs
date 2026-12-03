using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace LastLogin
{
    /// The title before the chapter (user: a start button, selectable with the eye tracker): black, the
    /// game's name in the Gazette's lettering, and START -- the viewer's pixel button, used the same way:
    /// rest the gaze on it (2 s, the button filling) or click it, or Enter. The rain is already falling
    /// behind the black. GuidedTour waits (`Holding`) and then fades in on the street as before.
    ///
    /// The two routes (user: "after start give 2 further options - A and B"): START gives way to
    /// ROUTE A ("Ren's trail": up to his room) and ROUTE B ("What Dad knew": down to the basement),
    /// chosen the same way (a 2 s rest, a click, or the A / B or 1 / 2 keys). The pick goes to
    /// GuidedTour.PresetRoute and the walk takes that path when she has caught her breath in the hall.
    /// The two buttons stand either side of where START was, so a gaze still resting there picks
    /// neither. Skipped by the developer's room keys and L (GuidedTour.Pending) and by tests (`Skip`):
    /// then the route is PresetRoute as it stands (Route A unless set).
    ///
    /// Since 2026-11-11 (user: "the route decision should be taken in the hall") START alone begins
    /// the chapter and the route is chosen in the hall, by Dad's note beside the family photo
    /// (GuidedTour.Choose). `RouteOnTitle` brings the two route buttons back as they were.
    ///
    /// Since 2026-11-14 the opening cutscene (Cutscene.Opening) plays between START and the street:
    /// prepared once START is up, played over the title's black when it has faded; the title holds
    /// (and the chapter waits) until it's done.
    ///
    /// ABOUT under START (user, 2026-12-03): the project's page (AboutPage) over the title, BACK (or
    /// Esc) to the title. Enter is START, and only START.
    public class StartScreen : MonoBehaviour
    {
        public static StartScreen Instance { get; private set; }
        /// Tests and harnesses: no title, the chapter starts at once.
        public static bool Skip;
        /// ROUTE A / ROUTE B after START (the earlier way); off: START begins, the hall chooses.
        public static bool RouteOnTitle = false;
        /// The chapter is waiting for START and a route.
        public static bool Holding => Instance && Instance.showing;

        /// A third of the 2 s it took (user, 2026-11-11), the hit area 1.2x the button (PauseMenu's).
        public const float DwellSeconds = PauseMenu.DwellSeconds, Grace = 0.25f;

        RectTransform root;
        Inventory.PixelButton start, routeA, routeB, aboutButton;
        AboutPage about;
        int disarmed = -1;   // the button under the pointer as a page came up: not counted till it leaves
        Image black;
        Text hint, captionA, captionB;
        bool showing;
        int shownFrame;
        int target = -1;   // the button the gaze rests on (index into the buttons up now)
        float hot = -1f, off, fadeOut = -1f;
        GameObject lettering;      // the title's own name (none when the game's logo is the title)
        LogoIntro logos;           // the logos before it; the game's, settled, is the title
        Cutscene opening;          // the opening cutscene, prepared once START is up, played after it
        bool openingStarted, openingAsked;
        /// The opening cutscene is playing (START pressed, the street not yet up).
        public bool InOpening => openingStarted && opening && !opening.Done;
        float reveal = 1f;         // START and its line coming up under the logo, 0..1
        /// How far START, the routes and the lines sit lower under the logo (its foot is ~0.12 of
        /// the screen's height below the middle; START a little clear of it) than under the lettering.
        public const float UnderLogo = 165f;

        public bool Hot => hot >= 0f;
        public float Dwell01 => hot >= 0f ? Mathf.Clamp01(hot / DwellSeconds) : 0f;
        public Vector2 StartCentre => start.Centre;
        public Vector2 RouteACentre => routeA.Centre;
        public Vector2 RouteBCentre => routeB.Centre;
        public Vector2 AboutCentre => aboutButton.Centre;
        public Vector2 AboutBackCentre => about.Back.Centre;
        /// The ABOUT page is up over the title.
        public bool AboutShowing => about != null && about.Showing;
        /// START was pressed: the two routes are up.
        public bool ChoosingRoute { get; private set; }

        void Awake()
        {
            Instance = this;
            showing = Application.isPlaying && !Skip && !GuidedTour.Pending;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        void Start()
        {
            if (!showing) return;
            Build();
            // the eye calibration first, when there's a tracker (GazeCalibration, user 2026-11-14: the
            // street's lights before the logos): the logos and START wait for it
            if (GazeCalibration.Busy) { logosPending = true; reveal = 0f; Alpha(0f); }
            else StartLogos();
            shownFrame = Time.frameCount;
            Cursor.lockState = CursorLockMode.None; Cursor.visible = false;   // the reticle is the pointer here too
            Mouse.current?.WarpCursorPosition(new Vector2(Screen.width / 2f, Screen.height * 0.18f));   // off the button
        }

        bool logosPending, calibrating;
        Text whisper;
        float whisperA, whisperTo;

        /// A quiet line under the street while the eye calibration runs ("" hides it), faded.
        public void Whisper(string text, float alpha)
        {
            if (!whisper) return;
            if (!string.IsNullOrEmpty(text)) whisper.text = text;
            whisperTo = string.IsNullOrEmpty(text) ? 0f : alpha;
        }

        void TickWhisper()
        {
            if (!whisper) return;
            whisperA = Mathf.MoveTowards(whisperA, whisperTo, Time.unscaledDeltaTime / 0.5f);
            var c = whisper.color; c.a = whisperA; whisper.color = c;
        }

        void StartLogos()
        {
            // the logos first, the way a tube TV comes on (LogoIntro); the game's logo, settled, is
            // then the title: START comes up under it (user, 2026-11-13: "replace the screen with
            // the logo, put the start button there")
            // no eye tracker plugged in (the runtime looked and found none): straight into the first logo
            LogoIntro.Direct = !TobiiGaze.Disabled && TobiiGaze.Simulated == null && !TobiiGaze.Active && TobiiGaze.NoDevice;
            if (LogoIntro.Run(root))
            {
                logos = LogoIntro.Instance;
                lettering.SetActive(false);
                start.MoveTo(new Vector2(0, -110 - UnderLogo));
                aboutButton.MoveTo(new Vector2(0, -110 - AboutBelow - UnderLogo));
                routeA.MoveTo(new Vector2(-250, -110 - UnderLogo)); routeB.MoveTo(new Vector2(250, -110 - UnderLogo));
                captionA.rectTransform.anchoredPosition = new Vector2(-250, -225 - UnderLogo);
                captionB.rectTransform.anchoredPosition = new Vector2(250, -225 - UnderLogo);
                hint.rectTransform.anchoredPosition = new Vector2(0, HintAt - UnderLogo);
                reveal = 0f; Alpha(0f);
            }
        }

        void Build()
        {
            var inv = Inventory.Instance ? Inventory.Instance : GetComponent<Inventory>();
            inv.EnsureUI();
            root = new GameObject("Title", typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(inv.UiRoot, false);
            root.gameObject.layer = 5;
            root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one; root.offsetMin = root.offsetMax = Vector2.zero;
            black = root.gameObject.AddComponent<Image>();
            black.color = Color.black; black.raycastTarget = false;
            int before = root.childCount;
            inv.TitleImage("The Last Login", root, new Vector2(0, 150), 1200f);
            lettering = root.GetChild(before).gameObject;
            start = new Inventory.PixelButton(root, "START", new Vector2(0, -110));
            aboutButton = new Inventory.PixelButton(root, "ABOUT", new Vector2(0, -110 - AboutBelow));
            aboutButton.HitArea = PauseMenu.MenuHitArea;
            // the two routes, hidden till START
            routeA = new Inventory.PixelButton(root, "ROUTE A", new Vector2(-250, -110));
            routeB = new Inventory.PixelButton(root, "ROUTE B", new Vector2(250, -110));
            captionA = Caption(inv, "Caption A", "Ren's trail\nup to his room", new Vector2(-250, -225));
            captionB = Caption(inv, "Caption B", "What Dad knew\ndown to the basement", new Vector2(250, -225));
            foreach (var b in new[] { start, routeA, routeB }) b.HitArea = PauseMenu.MenuHitArea;
            routeA.SetActive(false); routeB.SetActive(false);
            captionA.gameObject.SetActive(false); captionB.gameObject.SetActive(false);
            hint = inv.PlainLabel("Hint", root, "rest your eyes on one", 26);   // (on it: START alone)
            hint.rectTransform.anchoredPosition = new Vector2(0, HintAt);
            hint.fontStyle = FontStyle.Italic;
            hint.color = new Color(0.86f, 0.82f, 0.74f, 0.55f);
            // a quiet line while the street's lights come on (GazeCalibration): only if the eyes need guiding
            whisper = inv.PlainLabel("Whisper", root, "", 28);
            whisper.rectTransform.anchoredPosition = new Vector2(0, -330);
            whisper.rectTransform.sizeDelta = new Vector2(1400, 60);
            whisper.fontStyle = FontStyle.Italic;
            whisper.color = new Color(0.9f, 0.86f, 0.78f, 0f);
            about = new AboutPage(inv, root, true);   // (on its own black: the logo is under it)
            root.SetAsLastSibling();
        }

        /// ABOUT sits a pause menu's step (108) under START, the hint under both.
        const float AboutBelow = 108f, HintAt = -305f;

        /// ABOUT's page up (true) or the title back (false); the pointer's button re-armed.
        void ShowAbout(bool on)
        {
            about.Show(on);
            target = -1; hot = -1f;
            foreach (var b in new[] { start, aboutButton, about.Back }) { b.SetHot(false); b.SetProgress(0f); }
            disarmed = ButtonAt(PlayerController.GazePoint);
            shownFrame = Time.frameCount;   // not this frame's click or key
        }

        /// The buttons up now: ABOUT's BACK; the two routes; or START and ABOUT.
        Inventory.PixelButton[] Buttons => AboutShowing ? new[] { about.Back } : ChoosingRoute ? new[] { routeA, routeB } : new[] { start, aboutButton };

        int ButtonAt(Vector2 p)
        {
            var buttons = Buttons;
            for (int i = 0; i < buttons.Length; i++) if (buttons[i].Contains(p)) return i;
            return -1;
        }

        Text Caption(Inventory inv, string name, string text, Vector2 pos)
        {
            var t = inv.PlainLabel(name, root, text, 26);
            t.rectTransform.anchoredPosition = pos;
            t.rectTransform.sizeDelta = new Vector2(420, 80);
            t.color = new Color(0.93f, 0.88f, 0.78f, 0.85f);
            return t;
        }

        /// START: the two routes come up in its place.
        public void Begin()
        {
            if (!showing || fadeOut >= 0f || ChoosingRoute) return;
            if (!RouteOnTitle)
            {
                // START is all: the title fades and the chapter begins; the hall will choose the route
                GuidedTour.PresetRoute = null;
                fadeOut = 0f;
                target = -1; hot = -1f;
                start.SetHot(false); start.SetProgress(0f);
                return;
            }
            ChoosingRoute = true;
            target = -1; hot = -1f;
            start.SetActive(false); aboutButton.SetActive(false);
            routeA.SetActive(true); routeB.SetActive(true);
            captionA.gameObject.SetActive(true); captionB.gameObject.SetActive(true);
            hint.text = "choose a path: rest your eyes on one";
            hint.rectTransform.anchoredPosition = new Vector2(0, -330 - (logos ? UnderLogo : 0f));
            shownFrame = Time.frameCount;   // not this frame's click or key
        }

        /// A route: the title fades away and the chapter begins; the walk will take this route.
        public void ChooseRoute(string route)
        {
            if (!showing || fadeOut >= 0f || !ChoosingRoute) return;
            GuidedTour.PresetRoute = route == "B" ? "B" : "A";
            fadeOut = 0f;
            target = -1; hot = -1f;
            foreach (var b in new[] { routeA, routeB }) { b.SetHot(false); b.SetProgress(0f); }
        }

        void Update()
        {
            if (!showing) return;
            if (fadeOut >= 0f)
            {
                // the title goes; the opening cutscene plays over its black (Cutscene, user
                // 2026-11-14: "the opening cutscene is right after start game"); then the chapter's
                // own black (GuidedTour's fade) takes over underneath and opens on the street
                fadeOut += Time.unscaledDeltaTime;
                float a = 1f - Mathf.Clamp01(fadeOut / 0.6f);
                Alpha(a);
                if (logos) logos.Fade(a);   // the logo goes with it
                if (fadeOut <= 0.6f) return;
                if (!openingStarted)
                {
                    openingStarted = true;
                    if (!openingAsked) { openingAsked = true; opening = Cutscene.Prepare(Cutscene.Opening); }
                    if (opening) opening.Play(true);
                }
                if (opening && !opening.Done) return;   // the chapter waits under it
                showing = false; root.gameObject.SetActive(false);
                return;
            }
            TickWhisper();
            // the eye calibration's street: the title's black is its veil, nothing of the title shows
            // (the bulbs are on their own canvas over it); then the logos, as they always came
            if (GazeCalibration.Busy)
            {
                calibrating = true;
                black.color = new Color(0f, 0f, 0f, GazeCalibration.Veil);
                Alpha(0f);
                if (logos && logos.TryGetComponent<CanvasGroup>(out var lg)) lg.alpha = 0f;   // (F6 again on the title)
                shownFrame = Time.frameCount;
                return;
            }
            if (calibrating)
            {
                calibrating = false;
                black.color = Color.black;
                if (logos && logos.TryGetComponent<CanvasGroup>(out var lg)) lg.alpha = 1f;
                reveal = 0f;
                if (logosPending) { logosPending = false; StartLogos(); }
                shownFrame = Time.frameCount;
                return;
            }
            if (Time.frameCount == shownFrame || PauseMenu.IsOpen) return;
            if (LogoIntro.Playing) { shownFrame = Time.frameCount; return; }   // the logos first; then not the frame they end on
            if (reveal < 1f)
            {
                // START and its line come up under the settled logo; usable once they're up
                reveal = Mathf.Min(1f, reveal + Time.unscaledDeltaTime / RevealSeconds);
                Alpha(Mathf.SmoothStep(0f, 1f, reveal));
                shownFrame = Time.frameCount;
                return;
            }
            // START is up: the opening cutscene gets ready behind it, to start at once when pressed
            // (not during the logos: their sound is kept in step with their picture)
            if (!openingAsked) { openingAsked = true; opening = Cutscene.Prepare(Cutscene.Opening); }
            var kb = Keyboard.current; var ms = Mouse.current;
            var buttons = Buttons;
            if (kb != null)
            {
                if (AboutShowing && kb.escapeKey.wasPressedThisFrame) { ShowAbout(false); return; }   // (as the pause menu's pages)
                if (!ChoosingRoute && !AboutShowing && SkipKey.Take()) { Begin(); return; }   // Enter: START
                if (ChoosingRoute && (kb.aKey.wasPressedThisFrame || kb.digit1Key.wasPressedThisFrame)) { ChooseRoute("A"); return; }
                if (ChoosingRoute && (kb.bKey.wasPressedThisFrame || kb.digit2Key.wasPressedThisFrame)) { ChooseRoute("B"); return; }
            }
            int on = ButtonAt(PlayerController.GazePoint);
            if (disarmed >= 0 && on != disarmed) disarmed = -1;   // left it: it counts again
            if (on >= 0 && ms != null && ms.leftButton.wasPressedThisFrame) { Press(on); return; }   // (a click is meant)
            if (on == disarmed) on = -1;
            float dt = Time.unscaledDeltaTime;
            if (on >= 0 && on == target) { hot = Mathf.Max(hot, 0f) + dt; off = 0f; }
            else if (on >= 0) { target = on; hot = dt; off = 0f; }   // onto another button: its own count
            else if (hot >= 0f && (off += dt) > Grace) { hot = -1f; target = -1; }
            for (int i = 0; i < buttons.Length; i++)
            {
                buttons[i].SetHot(hot >= 0f && target == i);
                buttons[i].SetProgress(target == i ? Dwell01 : 0f);
            }
            if (hot >= DwellSeconds && target >= 0) { Sfx.Confirm(); Press(target); }   // (a gaze dwell completed: the soft tick)
        }

        /// Seconds START takes to come up under the logo.
        public static float RevealSeconds = 0.9f;
        /// START is up under the logo (or the lettering) and can be used.
        public bool Ready => showing && fadeOut < 0f && reveal >= 1f && !LogoIntro.Playing;

        readonly System.Collections.Generic.Dictionary<Graphic, float> baseAlpha = new System.Collections.Generic.Dictionary<Graphic, float>();

        // the title's own things at `a` of their alpha (not its black, not the logos under them)
        void Alpha(float a)
        {
            foreach (var g in root.GetComponentsInChildren<Graphic>(true))
            {
                if (g == black || g == whisper || (logos && g.transform.IsChildOf(logos.transform))) continue;
                if (!baseAlpha.TryGetValue(g, out float full)) baseAlpha[g] = full = g.color.a;   // (each as it was drawn)
                var c = g.color;
                c.a = a * full;
                g.color = c;
            }
        }

        /// Editor snapshots (Builder.RouteSnapshots): the title built as it stands -- START, or the
        /// two routes after it. EndPreview takes it away again.
        public void Preview(bool routes)
        {
            EndPreview();
            Build();
            showing = true;
            if (routes) { bool keep = RouteOnTitle; RouteOnTitle = true; Begin(); RouteOnTitle = keep; }
        }

        public void EndPreview()
        {
            if (root) DestroyImmediate(root.gameObject);
            root = null; showing = false; ChoosingRoute = false; target = -1; hot = -1f; fadeOut = -1f; baseAlpha.Clear();
        }

        void Press(int i)
        {
            if (AboutShowing) ShowAbout(false);   // BACK
            else if (!ChoosingRoute) { if (i == 0) Begin(); else ShowAbout(true); }
            else ChooseRoute(i == 0 ? "A" : "B");
        }
    }
}
