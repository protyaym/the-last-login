using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace LastLogin
{
    /// The player's pause (instructions P6c): Esc or P -- not over the item viewer, where Esc already
    /// means put back. Time and sound stop (DevPause's freeze) and the room dims under RESUME, SETTINGS
    /// and QUIT, the viewer's pixel buttons, used the same way: rest the gaze on one (2 s) or click.
    /// SETTINGS has the volume (QUIETER / LOUDER, GameVolume). Runs before the inventory, so an Esc that closes a viewer doesn't
    /// also open this.
    [DefaultExecutionOrder(-100)]
    public class PauseMenu : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }
        public static PauseMenu Instance { get; private set; }
        /// The menu's buttons answer a third of the 2 s they took (user, 2026-11-11), and their hit
        /// area is 1.2x the drawn button's (StartScreen uses the same two).
        public const float DwellSeconds = 2f / 3f, Grace = 0.25f, MenuHitArea = 1.2f;

        RectTransform root, mainPage, settingsPage, endPage;
        Inventory.PixelButton resume, settings, quit, back, quieter, louder, endRestart, endExit;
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
        int hot = -1;
        float dwell, off;
        CursorLockMode prevLock;
        bool prevVisible;

        /// The pointer rests on a button, and how far along.
        public bool Hot => hot >= 0;
        public float Dwell01 => hot >= 0 ? Mathf.Clamp01(dwell / DwellSeconds) : 0f;
        public bool OnSettings => IsOpen && settingsPage && settingsPage.gameObject.activeSelf;
        public Vector2 ResumeCentre => resume.Centre;

        void Awake() { Instance = this; IsOpen = false; EndOpen = false; }
        void OnDestroy() { if (Instance == this) { Instance = null; IsOpen = false; EndOpen = false; } }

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
            inv.TitleImage("Paused", mainPage, new Vector2(0, 250), 860f);
            resume = new Inventory.PixelButton(mainPage, "RESUME", new Vector2(0, 80));
            settings = new Inventory.PixelButton(mainPage, "SETTINGS", new Vector2(0, -50));
            quit = new Inventory.PixelButton(mainPage, "RESTART", new Vector2(0, -180));   // (it was QUIT)
            foreach (var b in new[] { resume, settings, quit }) b.HitArea = MenuHitArea;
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
            endPage = Page("End");
            inv.TitleImage("The Last Login", endPage, new Vector2(0, 230), 980f);
            endRestart = new Inventory.PixelButton(endPage, "RESTART", new Vector2(0, 30));
            endExit = new Inventory.PixelButton(endPage, "EXIT", new Vector2(0, -100));
            endRestart.HitArea = endExit.HitArea = MenuHitArea;
            endPage.gameObject.SetActive(false);
            root.gameObject.SetActive(false);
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
            endPage.gameObject.SetActive(true);
            foreach (var b in new[] { endRestart, endExit }) { b.SetHot(false); b.SetProgress(0f); }
            if (Application.isPlaying)
            {
                Cursor.lockState = CursorLockMode.None; Cursor.visible = false;   // the reticle is the pointer
                Mouse.current?.WarpCursorPosition(new Vector2(Screen.width / 2f, Screen.height * 0.12f));   // on no button
            }
            Debug.Log("[PauseMenu] the end: RESTART or EXIT");
        }

        void EndUpdate()
        {
            var ms = Mouse.current;
            var p = PlayerController.GazePoint;
            int t = endRestart.Contains(p) ? 6 : endExit.Contains(p) ? 7 : -1;
            float dt = Time.unscaledDeltaTime;
            if (t >= 0 && ms != null && ms.leftButton.wasPressedThisFrame) { Fire(t); return; }
            if (t >= 0 && t == hot) { dwell += dt; off = 0f; }
            else if (t >= 0) { hot = t; dwell = 0f; off = 0f; }
            else if (hot >= 0 && (off += dt) > Grace) { hot = -1; dwell = 0f; }
            endRestart.SetHot(hot == 6); endRestart.SetProgress(hot == 6 ? Dwell01 : 0f);
            endExit.SetHot(hot == 7); endExit.SetProgress(hot == 7 ? Dwell01 : 0f);
            if (hot >= 0 && dwell >= DwellSeconds) { Sfx.Confirm(); Fire(hot); }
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
            if (IsOpen || EndOpen || Inventory.Open || DevPause.Paused || StartScreen.Holding || Cutscene.Playing || Credits.Playing) return;   // (Esc skips a cutscene / the credits)
            Build();
            IsOpen = true;
            dim.color = new Color(0.07f, 0.045f, 0.08f, 0.88f);
            endPage.gameObject.SetActive(false);
            hot = -1; dwell = off = 0f;
            root.gameObject.SetActive(true);
            root.SetAsLastSibling();
            ShowPage(false);
            if (Application.isPlaying)
            {
                prevLock = Cursor.lockState; prevVisible = Cursor.visible;
                Cursor.lockState = CursorLockMode.None; Cursor.visible = false;   // the reticle is the pointer here too
                Mouse.current?.WarpCursorPosition(new Vector2(Screen.width / 2f, Screen.height * 0.3f));   // on no button
                DevPause.Menu(true);
            }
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

        void ShowPage(bool onSettings)
        {
            mainPage.gameObject.SetActive(!onSettings);
            settingsPage.gameObject.SetActive(onSettings);
            hot = -1; dwell = 0f;
            foreach (var b in new[] { resume, settings, quit, back, quieter, louder }) { b.SetHot(false); b.SetProgress(0f); }
            ShowVolume();
        }

        /// RESTART (it was QUIT; user, 2026-11-11): the visit from the top -- a fresh house and the
        /// title, as for the next visitor. No route kept; the time and sound run again (DevPause
        /// resumes on the reload).
        public void Restart()
        {
            IsOpen = false; EndOpen = false;
            GuidedTour.ToTitle();
        }

        void Update()
        {
            if (EndOpen) { EndUpdate(); return; }   // (Esc / P don't close it: it's the end)
            var kb = Keyboard.current;
            if (kb != null)
            {
                bool key = kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame;
                if (key && IsOpen) { if (OnSettings) ShowPage(false); else Resume(); return; }
                if (key && !Inventory.Open) { Show(); return; }
            }
            if (!IsOpen) return;

            var ms = Mouse.current;
            var p = PlayerController.GazePoint;
            int t = OnSettings ? (back.Contains(p) ? 3 : quieter.Contains(p) ? 4 : louder.Contains(p) ? 5 : -1) : resume.Contains(p) ? 0 : settings.Contains(p) ? 1 : quit.Contains(p) ? 2 : -1;
            float dt = Time.unscaledDeltaTime;
            if (t >= 0 && ms != null && ms.leftButton.wasPressedThisFrame) { Fire(t); return; }
            if (t >= 0 && t == hot) { dwell += dt; off = 0f; }
            else if (t >= 0) { hot = t; dwell = 0f; off = 0f; }
            else if (hot >= 0 && (off += dt) > Grace) { hot = -1; dwell = 0f; }
            var buttons = new[] { resume, settings, quit, back, quieter, louder };
            for (int i = 0; i < buttons.Length; i++) { buttons[i].SetHot(hot == i); buttons[i].SetProgress(hot == i ? Dwell01 : 0f); }
            if (hot >= 0 && dwell >= DwellSeconds) { Sfx.Confirm(); Fire(hot); }   // (a gaze dwell completed: the soft tick)
        }

        void Fire(int t)
        {
            hot = -1; dwell = 0f;
            if (t == 0) Resume();
            else if (t == 1) ShowPage(true);
            else if (t == 2 || t == 6) Restart();
            else if (t == 7) ExitGame();
            else if (t == 4 || t == 5)
            {
                // a step at a time; the eyes held on it step again after another dwell
                GameVolume.Master += t == 5 ? GameVolume.Step : -GameVolume.Step;
                ShowVolume();
            }
            else ShowPage(false);
        }

        /// Settings' volume buttons, for scripted gazes (tests).
        public Vector2 VolumeButtonCentre(bool louderOne) => (louderOne ? louder : quieter).Centre;

        /// Editor snapshots.
        public void Preview(bool on)
        {
            Build();
            IsOpen = on;
            root.gameObject.SetActive(on);
            if (on) { root.SetAsLastSibling(); ShowPage(false); }
        }
    }
}
