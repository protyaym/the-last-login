using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace LastLogin
{
    /// The player's pause (instructions P6c): Esc (P too, till 2026-12-03). Time and sound stop
    /// (DevPause's freeze) and the room dims under the viewer's pixel buttons, used the same way:
    /// rest the gaze on one (2/3 s) or click it --
    /// **RESUME · SETTINGS · SHORTCUTS · ABOUT · RESTART · EXIT** (user, 2026-12-03).
    /// - SETTINGS: the volume (QUIETER / LOUDER, GameVolume).
    /// - SHORTCUTS: the keys, for a mouse guest and the developer only (DevPause.SeesKeys; a guest with
    ///   the eye tracker needs none): the guest's four; the developer's all of them (`ShortcutColumns`).
    /// - ABOUT: the project (AboutPage), as on the title.
    /// - RESTART: the visit from the top. EXIT: out of the game at once (`ExitGame`).
    /// Esc on a page goes back to the menu; on the menu, resumes.
    /// A page change re-arms the dwell (user, 2026-12-03): the button under the pointer as a page
    /// comes up doesn't count until the pointer has left it -- a rest on Settings' BACK went on into
    /// RESTART under it, and a pointer parked where the menu opened restarted the visit.
    [DefaultExecutionOrder(-100)]
    public class PauseMenu : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }
        public static PauseMenu Instance { get; private set; }
        /// The menu's buttons answer a third of the 2 s they took (user, 2026-11-11), and their hit
        /// area is 1.2x the drawn button's (StartScreen uses the same two).
        public const float DwellSeconds = 2f / 3f, Grace = 0.25f, MenuHitArea = 1.2f;

        RectTransform root, mainPage, settingsPage, shortcutsPage, endPage;
        AboutPage about;
        // (Fire's numbers: 0 resume, 1 settings, 2 restart, 3 settings' back, 4 quieter, 5 louder,
        // 6 / 7 the end's restart / exit, 8 shortcuts, 9 the shortcuts page's back, 10 about,
        // 11 the about page's back, 12 exit)
        Inventory.PixelButton resume, settings, quit, back, quieter, louder, endRestart, endExit, shortcuts, shortcutsBack, aboutButton, exit;
        Text shortcutsLeft, shortcutsRight;
        Image dim;

        /// The end of the visit (user, 2026-11-15: "when the end credit finishes, dont restart again.
        /// give an option of restart and exit"): on black, the title's lettering, RESTART and EXIT,
        /// used as the menu's buttons (gaze 2/3 s or click). It stays until one is chosen. EXIT stops
        /// play in the editor and quits a player build.
        public static bool EndOpen { get; private set; }
        /// The menu or the end screen is up (SimHUD draws the reticle over either).
        public static bool Showing => IsOpen || EndOpen;
        Text volumeLabel;
        readonly Image[] volumeBar = new Image[10];

        void ShowVolume()
        {
            if (!volumeLabel) return;
            int steps = Mathf.RoundToInt(GameVolume.Master / GameVolume.Step);
            volumeLabel.text = steps == 0 ? "Volume: off" : $"Volume: {steps * 10} %";
            for (int i = 0; i < volumeBar.Length; i++)
                volumeBar[i].color = i < steps ? new Color(0.91f, 0.63f, 0.29f, 0.95f) : new Color(1f, 1f, 1f, 0.14f);
        }
        int hot = -1, disarmed = -1;
        float dwell, off;
        CursorLockMode prevLock;
        bool prevVisible;

        /// The pointer rests on a button, and how far along.
        public bool Hot => hot >= 0;
        public float Dwell01 => hot >= 0 ? Mathf.Clamp01(dwell / DwellSeconds) : 0f;
        public bool OnSettings => IsOpen && settingsPage && settingsPage.gameObject.activeSelf;
        public bool OnShortcuts => IsOpen && shortcutsPage && shortcutsPage.gameObject.activeSelf;
        public bool OnAbout => IsOpen && about != null && about.Showing;
        public bool OnMain => IsOpen && mainPage && mainPage.gameObject.activeSelf;
        public Vector2 ResumeCentre => resume.Centre;

        void Awake() { Instance = this; IsOpen = false; EndOpen = false; }
        void OnDestroy() { if (Instance == this) { Instance = null; IsOpen = false; EndOpen = false; } }

        /// The main page's buttons, top down, `Step` apart from `Top` (SHORTCUTS left out for a guest
        /// with the eye tracker: the rest close up); the title above them.
        const float Top = 170f, Step = 108f;

        void Build()
        {
            if (root) return;
            var inv = Inventory.Instance ? Inventory.Instance : GetComponent<Inventory>();
            inv.EnsureUI();
            root = new GameObject("Pause", typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(inv.UiRoot, false);
            root.gameObject.layer = 5;
            root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one; root.offsetMin = root.offsetMax = Vector2.zero;
            dim = root.gameObject.AddComponent<Image>();
            dim.color = new Color(0.07f, 0.045f, 0.08f, 0.88f); dim.raycastTarget = false;
            mainPage = Page("Main");
            inv.TitleImage("Paused", mainPage, new Vector2(0, 330), 860f);
            // six buttons since ABOUT and EXIT (2026-12-03), 108 apart: their 1.2x hit areas (96 tall) don't touch
            resume = new Inventory.PixelButton(mainPage, "RESUME", Vector2.zero);
            settings = new Inventory.PixelButton(mainPage, "SETTINGS", Vector2.zero);
            shortcuts = new Inventory.PixelButton(mainPage, "SHORTCUTS", Vector2.zero);
            aboutButton = new Inventory.PixelButton(mainPage, "ABOUT", Vector2.zero);
            quit = new Inventory.PixelButton(mainPage, "RESTART", Vector2.zero);   // (it was QUIT)
            exit = new Inventory.PixelButton(mainPage, "EXIT", Vector2.zero);
            foreach (var b in new[] { resume, settings, shortcuts, aboutButton, quit, exit }) b.HitArea = MenuHitArea;
            LayOut();
            settingsPage = Page("Settings");
            inv.TitleImage("Settings", settingsPage, new Vector2(0, 250), 860f);
            // the volume (user, 2026-11-15): a bar of ten steps between QUIETER and LOUDER
            volumeLabel = inv.PlainLabel("Volume", settingsPage, "", 34);
            volumeLabel.rectTransform.anchoredPosition = new Vector2(0, 140);
            volumeLabel.rectTransform.sizeDelta = new Vector2(900, 60);
            for (int i = 0; i < 10; i++)
            {
                var seg = new GameObject("Volume step " + (i + 1), typeof(RectTransform)).AddComponent<Image>();
                seg.rectTransform.SetParent(settingsPage, false);
                seg.gameObject.layer = 5;
                seg.rectTransform.sizeDelta = new Vector2(34, 46);
                seg.rectTransform.anchoredPosition = new Vector2(-207 + i * 46, 70);
                seg.raycastTarget = false;
                volumeBar[i] = seg;
            }
            quieter = new Inventory.PixelButton(settingsPage, "QUIETER", new Vector2(-200, -40));
            louder = new Inventory.PixelButton(settingsPage, "LOUDER", new Vector2(200, -40));
            back = new Inventory.PixelButton(settingsPage, "BACK", new Vector2(0, -190));
            back.HitArea = MenuHitArea; quieter.HitArea = MenuHitArea; louder.HitArea = MenuHitArea;
            ShowVolume();
            settingsPage.gameObject.SetActive(false);
            BuildShortcuts(inv);
            about = new AboutPage(inv, root, false);
            endPage = Page("End");
            inv.TitleImage("The Last Login", endPage, new Vector2(0, 230), 980f);
            endRestart = new Inventory.PixelButton(endPage, "RESTART", new Vector2(0, 30));
            endExit = new Inventory.PixelButton(endPage, "EXIT", new Vector2(0, -100));
            endRestart.HitArea = endExit.HitArea = MenuHitArea;
            endPage.gameObject.SetActive(false);
            root.gameObject.SetActive(false);
        }

        /// The main page's buttons in their places; SHORTCUTS only for those who see the keys.
        void LayOut()
        {
            shortcuts.SetActive(DevPause.SeesKeys);
            var on = new List<Inventory.PixelButton> { resume, settings };
            if (shortcuts.Active) on.Add(shortcuts);
            on.Add(aboutButton); on.Add(quit); on.Add(exit);
            for (int i = 0; i < on.Count; i++) on[i].MoveTo(new Vector2(0, Top - i * Step));
        }

        /// The SHORTCUTS page: the title, the keys (ShortcutColumns: one column for a guest, two for
        /// the developer, filled as the page comes up) and BACK.
        void BuildShortcuts(Inventory inv)
        {
            shortcutsPage = Page("Shortcuts");
            inv.TitleImage("Shortcuts", shortcutsPage, new Vector2(0, 440), 860f);   // (no lettered art yet: plain text)
            Text Column(string name)
            {
                var t = inv.PlainLabel(name, shortcutsPage, "", 23);
                t.alignment = TextAnchor.UpperLeft;
                t.supportRichText = true;
                t.lineSpacing = 1.05f;
                return t;
            }
            shortcutsLeft = Column("Shortcuts left");
            shortcutsRight = Column("Shortcuts right");
            shortcutsBack = new Inventory.PixelButton(shortcutsPage, "BACK", AboutPage.BackAt);
            shortcutsBack.HitArea = MenuHitArea;
            shortcutsPage.gameObject.SetActive(false);
        }

        void FillShortcuts()
        {
            var cols = ShortcutColumns(DevPause.Allowed, Application.isEditor);
            if (cols.Length == 1)
            {
                // the guest's four: one column, larger, in the middle
                shortcutsLeft.text = cols[0]; shortcutsLeft.fontSize = 32;
                shortcutsLeft.rectTransform.sizeDelta = new Vector2(1000, 600);
                shortcutsLeft.rectTransform.anchoredPosition = new Vector2(60, 40);
                shortcutsRight.text = "";
                return;
            }
            for (int c = 0; c < 2; c++)
            {
                var t = c == 0 ? shortcutsLeft : shortcutsRight;
                t.text = cols[c]; t.fontSize = 23;
                t.rectTransform.sizeDelta = new Vector2(640, 760);
                t.rectTransform.anchoredPosition = new Vector2(c == 0 ? -330 : 330, -20);
            }
        }

        /// The chapters by number, for the developer (SimHUD.SceneNames: GuidedTour.SceneKeys in words).
        static string[] ChapterNames => SimHUD.SceneNames;

        /// The keys, in words (user, 2026-12-03: "one key leads to only one action"). A guest -- one
        /// column: look, the torch, Enter's skip, the pause. The developer (DevPause.Allowed: the
        /// editor, a development build or -dev, unless played as a guest) -- [0] the guest's keys, the
        /// chapters and the editor's (PlayFullscreen; `editor` only), [1] the developer's and the
        /// eye tracker's. Keep in step with the scripts' Keyboard reads and SimHUD's help box.
        public static string[] ShortcutColumns(bool dev, bool editor)
        {
            static string H(string s) => $"<b><size=26>{s}</size></b>\n";
            static string K(string keys, string what) => $"<color=#E8B27A>{keys}</color>   {what}\n";
            var left = new System.Text.StringBuilder();
            if (dev) left.Append(H("PLAYING"));   // (a guest's page: the four alone, under its title)
            left.Append(K("Move the mouse", "look around: the pointer is your eyes"));
            left.Append(K("F", "torch, once you have it"));
            left.Append(K("Enter", "skip: the logos, a cutscene, a task, an item, the credits"));
            left.Append(K("Esc", "pause"));
            if (!dev) return new[] { left.ToString().TrimEnd('\n') };
            left.Append("\n").Append(H("CHAPTERS"));
            var names = ChapterNames;
            for (int i = 0; i < names.Length; i++) left.Append(K((i + 1).ToString(), names[i]));
            left.Append(K("Backspace", "back to this chapter's start"));
            left.Append("               (again within 3 s: the one before)\n");
            if (editor)
            {
                left.Append("\n").Append(H("EDITOR"));
                left.Append(K("F11", "fullscreen off / on"));
                left.Append(K("Ctrl+P", "stop playing"));
            }
            var right = new System.Text.StringBuilder();
            right.Append(H("DEVELOPER"));
            right.Append(K("Right arrow", "fast forward on / off"));
            right.Append(K("Space", "freeze / unfreeze"));
            right.Append(K("W A S D", "step around at a task (walk, in free roam)"));
            right.Append(K("Shift", "run"));
            right.Append(K("C", "crouch"));
            right.Append(K("Tab", "leave the guided walk (free roam)"));
            right.Append(K("K", "house lights on / off"));
            right.Append(K("N", "day / night"));
            right.Append(K("O", "coordinates overlay"));
            right.Append(K("Y / T", "copy / paste the camera pose"));
            right.Append(K("F1", "help box"));
            right.Append(K("F12", "screenshot"));
            right.Append("\n").Append(H("EYE TRACKER & DISPLAY"));
            right.Append(K("F3", "gaze check (again: cancel)"));
            right.Append(K("F4", "clear the gaze correction"));
            right.Append(K("F5 / F6", "eye calibration on the title: Tobii's / the game's"));
            right.Append(K("F7", "gaze overlay"));
            right.Append(K("F8", "display: Auto, CRT, CRT size, Standard"));
            right.Append(K("F9", "check the calibration"));
            right.Append(K("F10", "eye tracker / mouse"));
            return new[] { left.ToString().TrimEnd('\n'), right.ToString().TrimEnd('\n') };
        }

        /// The end screen (GuidedTour.EndOfVisit, after the credits).
        public void ShowEnd()
        {
            Build();
            if (IsOpen) Resume();
            EndOpen = true;
            hot = -1; dwell = off = 0f;
            dim.color = Color.black;   // the end's black, behind the buttons
            root.gameObject.SetActive(true);
            root.SetAsLastSibling();
            mainPage.gameObject.SetActive(false);
            settingsPage.gameObject.SetActive(false);
            shortcutsPage.gameObject.SetActive(false);
            about.Show(false);
            endPage.gameObject.SetActive(true);
            foreach (var b in new[] { endRestart, endExit }) { b.SetHot(false); b.SetProgress(0f); }
            if (Application.isPlaying)
            {
                Cursor.lockState = CursorLockMode.None; Cursor.visible = false;   // the reticle is the pointer
                Mouse.current?.WarpCursorPosition(new Vector2(Screen.width / 2f, Screen.height * 0.12f));   // on no button
            }
            Disarm();
            Debug.Log("[PauseMenu] the end: RESTART or EXIT");
        }

        /// EXIT: out of the game -- play stops in the editor, a player build quits.
        public static void ExitGame()
        {
            Debug.Log("[PauseMenu] EXIT");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        /// The end screen's buttons, for scripted gazes (tests).
        public Vector2 EndButtonCentre(bool exit) => (exit ? endExit : endRestart).Centre;

        RectTransform Page(string name)
        {
            var p = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            p.SetParent(root, false);
            p.gameObject.layer = 5;
            p.anchorMin = Vector2.zero; p.anchorMax = Vector2.one; p.offsetMin = p.offsetMax = Vector2.zero;
            return p;
        }

        public void Show()
        {
            // (over the item viewer too, since Esc no longer puts back -- 2026-12-03)
            if (IsOpen || EndOpen || DevPause.Paused || StartScreen.Holding || Cutscene.Playing || Credits.Playing) return;
            Build();
            IsOpen = true;
            dim.color = new Color(0.07f, 0.045f, 0.08f, 0.88f);
            endPage.gameObject.SetActive(false);
            hot = -1; dwell = off = 0f;
            root.gameObject.SetActive(true);
            root.SetAsLastSibling();
            LayOut();   // (who sees SHORTCUTS: the tracker may have come or gone)
            if (Application.isPlaying)
            {
                prevLock = Cursor.lockState; prevVisible = Cursor.visible;
                Cursor.lockState = CursorLockMode.None; Cursor.visible = false;   // the reticle is the pointer here too
                // on no button: under EXIT's hit area (its foot ~0.11 of the height); the page's re-arm
                // keeps a pointer still on a button from pressing it anyway
                Mouse.current?.WarpCursorPosition(new Vector2(Screen.width / 2f, Screen.height * 0.06f));
                DevPause.Menu(true);
            }
            ShowPage(PageMain);
        }

        public void Resume()
        {
            if (!IsOpen) return;
            IsOpen = false;
            hot = -1;
            root.gameObject.SetActive(false);
            if (Application.isPlaying)
            {
                DevPause.Menu(false);
                Cursor.lockState = prevLock; Cursor.visible = prevVisible;
            }
        }

        const int PageMain = 0, PageSettings = 1, PageShortcuts = 2, PageAbout = 3;

        /// The menu's pages: PageMain, PageSettings, PageShortcuts or PageAbout.
        void ShowPage(int page)
        {
            mainPage.gameObject.SetActive(page == PageMain);
            settingsPage.gameObject.SetActive(page == PageSettings);
            shortcutsPage.gameObject.SetActive(page == PageShortcuts);
            about.Show(page == PageAbout);
            if (page == PageShortcuts) FillShortcuts();
            hot = -1; dwell = 0f;
            foreach (var b in MenuButtons) if (b != null) { b.SetHot(false); b.SetProgress(0f); }
            ShowVolume();
            Disarm();
        }

        /// The button under the pointer now doesn't count until the pointer has left it.
        void Disarm() => disarmed = Target(PlayerController.GazePoint);

        /// The menu's buttons by Fire's numbers (6 and 7 are the end screen's).
        Inventory.PixelButton[] MenuButtons => new[] { resume, settings, quit, back, quieter, louder, endRestart, endExit, shortcuts, shortcutsBack, aboutButton, about?.Back, exit };

        /// The button (Fire's number) at screen point `p` on the page up now; -1 none.
        int Target(Vector2 p)
        {
            if (EndOpen) return endRestart.Contains(p) ? 6 : endExit.Contains(p) ? 7 : -1;
            if (OnSettings) return back.Contains(p) ? 3 : quieter.Contains(p) ? 4 : louder.Contains(p) ? 5 : -1;
            if (OnShortcuts) return shortcutsBack.Contains(p) ? 9 : -1;
            if (OnAbout) return about.Back.Contains(p) ? 11 : -1;
            if (!IsOpen) return -1;
            return resume.Contains(p) ? 0 : settings.Contains(p) ? 1 : shortcuts.Contains(p) ? 8 : aboutButton.Contains(p) ? 10
                 : quit.Contains(p) ? 2 : exit.Contains(p) ? 12 : -1;
        }

        /// SHORTCUTS and ABOUT, for scripted gazes (tests).
        public Vector2 ShortcutsCentre => shortcuts.Centre;
        public Vector2 AboutCentre => aboutButton.Centre;
        public bool ShortcutsShown => shortcuts != null && shortcuts.Active;

        /// RESTART (it was QUIT; user, 2026-11-11): the visit from the top -- a fresh house and the
        /// title, as for the next visitor. No route kept; the time and sound run again (DevPause
        /// resumes on the reload).
        public void Restart()
        {
            Debug.Log("[PauseMenu] RESTART");
            IsOpen = false; EndOpen = false;
            GuidedTour.ToTitle();
        }

        void Update()
        {
            if (!EndOpen)
            {
                var kb = Keyboard.current;
                if (kb != null && kb.escapeKey.wasPressedThisFrame)
                {
                    if (IsOpen) { if (!OnMain) ShowPage(PageMain); else Resume(); }
                    else Show();
                    return;
                }
                if (!IsOpen) return;
            }
            // (the end screen: Esc doesn't close it, it's the end)
            var ms = Mouse.current;
            int t = Target(PlayerController.GazePoint);
            if (disarmed >= 0 && t != disarmed) disarmed = -1;   // left it: it counts again
            if (t >= 0 && ms != null && ms.leftButton.wasPressedThisFrame) { Fire(t); return; }   // (a click is meant)
            if (t == disarmed) t = -1;
            float dt = Time.unscaledDeltaTime;
            if (t >= 0 && t == hot) { dwell += dt; off = 0f; }
            else if (t >= 0) { hot = t; dwell = 0f; off = 0f; }
            else if (hot >= 0 && (off += dt) > Grace) { hot = -1; dwell = 0f; }
            var buttons = MenuButtons;
            for (int i = 0; i < buttons.Length; i++) if (buttons[i] != null) { buttons[i].SetHot(hot == i); buttons[i].SetProgress(hot == i ? Dwell01 : 0f); }
            if (hot >= 0 && dwell >= DwellSeconds) { Sfx.Confirm(); Fire(hot); }   // (a gaze dwell completed: the soft tick)
        }

        void Fire(int t)
        {
            hot = -1; dwell = 0f;
            if (t == 0) Resume();
            else if (t == 1) ShowPage(PageSettings);
            else if (t == 8) ShowPage(PageShortcuts);
            else if (t == 10) ShowPage(PageAbout);
            else if (t == 2 || t == 6) Restart();
            else if (t == 7 || t == 12) ExitGame();   // EXIT: at once (user, 2026-12-03)
            else if (t == 4 || t == 5)
            {
                // a step at a time; the eyes held on it step again after another dwell
                GameVolume.Master += t == 5 ? GameVolume.Step : -GameVolume.Step;
                ShowVolume();
            }
            else ShowPage(PageMain);   // 3, 9 and 11: BACK
        }

        /// Settings' volume buttons, for scripted gazes (tests).
        public Vector2 VolumeButtonCentre(bool louderOne) => (louderOne ? louder : quieter).Centre;

        /// Editor snapshots.
        public void Preview(bool on)
        {
            Build();
            IsOpen = on;
            root.gameObject.SetActive(on);
            if (on) { root.SetAsLastSibling(); LayOut(); ShowPage(PageMain); }
        }
    }
}
