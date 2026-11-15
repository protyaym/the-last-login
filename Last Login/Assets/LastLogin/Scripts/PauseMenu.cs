using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace LastLogin
{
    /// The player's pause (instructions P6c): Esc or P -- not over the item viewer, where Esc already
    /// means put back. Time and sound stop (DevPause's freeze) and the room dims under RESUME, SETTINGS
    /// and QUIT, the viewer's pixel buttons, used the same way: rest the gaze on one (2 s) or click.
    /// SETTINGS is a stub for now. Runs before the inventory, so an Esc that closes a viewer doesn't
    /// also open this.
    [DefaultExecutionOrder(-100)]
    public class PauseMenu : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }
        public static PauseMenu Instance { get; private set; }
        /// The menu's buttons answer a third of the 2 s they took (user, 2026-11-11), and their hit
        /// area is 1.2x the drawn button's (StartScreen uses the same two).
        public const float DwellSeconds = 2f / 3f, Grace = 0.25f, MenuHitArea = 1.2f;

        RectTransform root, mainPage, settingsPage;
        Inventory.PixelButton resume, settings, quit, back;
        int hot = -1;
        float dwell, off;
        CursorLockMode prevLock;
        bool prevVisible;

        /// The pointer rests on a button, and how far along.
        public bool Hot => hot >= 0;
        public float Dwell01 => hot >= 0 ? Mathf.Clamp01(dwell / DwellSeconds) : 0f;
        public bool OnSettings => IsOpen && settingsPage && settingsPage.gameObject.activeSelf;
        public Vector2 ResumeCentre => resume.Centre;

        void Awake() { Instance = this; IsOpen = false; }
        void OnDestroy() { if (Instance == this) { Instance = null; IsOpen = false; } }

        void Build()
        {
            if (root) return;
            var inv = Inventory.Instance ? Inventory.Instance : GetComponent<Inventory>();
            inv.EnsureUI();
            root = new GameObject("Pause", typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(inv.UiRoot, false);
            root.gameObject.layer = 5;
            root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one; root.offsetMin = root.offsetMax = Vector2.zero;
            var dim = root.gameObject.AddComponent<Image>();
            dim.color = new Color(0.07f, 0.045f, 0.08f, 0.88f); dim.raycastTarget = false;
            mainPage = Page("Main");
            inv.TitleImage("Paused", mainPage, new Vector2(0, 250), 860f);
            resume = new Inventory.PixelButton(mainPage, "RESUME", new Vector2(0, 80));
            settings = new Inventory.PixelButton(mainPage, "SETTINGS", new Vector2(0, -50));
            quit = new Inventory.PixelButton(mainPage, "RESTART", new Vector2(0, -180));   // (it was QUIT)
            foreach (var b in new[] { resume, settings, quit }) b.HitArea = MenuHitArea;
            settingsPage = Page("Settings");
            inv.TitleImage("Settings", settingsPage, new Vector2(0, 250), 860f);
            var note = inv.PlainLabel("Note", settingsPage, "Nothing to set yet.", 34);
            note.rectTransform.anchoredPosition = new Vector2(0, 70);
            note.rectTransform.sizeDelta = new Vector2(900, 60);
            back = new Inventory.PixelButton(settingsPage, "BACK", new Vector2(0, -80));
            back.HitArea = MenuHitArea;
            settingsPage.gameObject.SetActive(false);
            root.gameObject.SetActive(false);
        }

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
            if (IsOpen || Inventory.Open || DevPause.Paused || StartScreen.Holding || Cutscene.Playing) return;   // (Esc skips a cutscene)
            Build();
            IsOpen = true;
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
            foreach (var b in new[] { resume, settings, quit, back }) { b.SetHot(false); b.SetProgress(0f); }
        }

        /// RESTART (it was QUIT; user, 2026-11-11): the visit from the top -- a fresh house and the
        /// title, as for the next visitor. No route kept; the time and sound run again (DevPause
        /// resumes on the reload).
        public void Restart()
        {
            IsOpen = false;
            GuidedTour.ToTitle();
        }

        void Update()
        {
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
            int t = OnSettings ? (back.Contains(p) ? 3 : -1) : resume.Contains(p) ? 0 : settings.Contains(p) ? 1 : quit.Contains(p) ? 2 : -1;
            float dt = Time.unscaledDeltaTime;
            if (t >= 0 && ms != null && ms.leftButton.wasPressedThisFrame) { Fire(t); return; }
            if (t >= 0 && t == hot) { dwell += dt; off = 0f; }
            else if (t >= 0) { hot = t; dwell = 0f; off = 0f; }
            else if (hot >= 0 && (off += dt) > Grace) { hot = -1; dwell = 0f; }
            var buttons = new[] { resume, settings, quit, back };
            for (int i = 0; i < buttons.Length; i++) { buttons[i].SetHot(hot == i); buttons[i].SetProgress(hot == i ? Dwell01 : 0f); }
            if (hot >= 0 && dwell >= DwellSeconds) { Sfx.Confirm(); Fire(hot); }   // (a gaze dwell completed: the soft tick)
        }

        void Fire(int t)
        {
            hot = -1; dwell = 0f;
            if (t == 0) Resume();
            else if (t == 1) ShowPage(true);
            else if (t == 2) Restart();
            else ShowPage(false);
        }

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
