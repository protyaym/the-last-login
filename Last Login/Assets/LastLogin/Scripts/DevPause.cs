using UnityEngine;
using UnityEngine.SceneManagement;

namespace LastLogin
{
    /// The freeze behind both pauses: time stops (the walk, the doors, the rain, the dwell), sound
    /// pauses, and looking, walking and the item viewer stop taking input. The developer's (Space,
    /// SimHUD; it was P) only in the editor, a development build, or a build started with -dev; the
    /// player's is PauseMenu (Esc), which calls Menu.
    public static class DevPause
    {
        public static bool Paused { get; private set; }
        /// Frozen by the player's pause menu, not the developer's key.
        public static bool ByMenu { get; private set; }
        static float scale = 1f;
        static bool? allowed;

        /// The developer: the editor, a development build or a build started with -dev -- unless the
        /// game is played as a guest (`Guest`).
        public static bool Allowed => !Guest && (allowed ??= Application.isEditor || Debug.isDebugBuild || HasArg("-dev"));

        /// Played as a guest where the developer's keys would work (user, 2026-12-03: three kinds of
        /// player -- a guest with the eye tracker, a guest with the mouse, the developer): the menu
        /// The Last Login > Play as Guest in the editor (EditorPrefs `GuestPref`), -guest in a build.
        public static bool Guest;
        public const string GuestPref = "LastLogin.PlayAsGuest";

        /// A guest playing with the mouse (no eye tracker running): the mouse pointer stands in for the eyes.
        public static bool MouseGuest => !Allowed && !TobiiGaze.Active;
        /// The keys are shown -- the pause menu's SHORTCUTS, "Press Enter to skip": a mouse guest and the
        /// developer; a guest with the eye tracker needs none.
        public static bool SeesKeys => Allowed || !TobiiGaze.Active;

        static bool HasArg(string a) => System.Array.IndexOf(System.Environment.GetCommandLineArgs(), a) >= 0;

        public static void Toggle()
        {
            if (ByMenu) return;
            if (Paused) Resume();
            else if (Allowed) Freeze();
        }

        public static void Menu(bool on)
        {
            if (on && !Paused) { Freeze(); ByMenu = true; }
            else if (!on && ByMenu) Resume();
        }

        static void Freeze()
        {
            scale = Time.timeScale;
            Time.timeScale = 0f;
            AudioListener.pause = true;
            Paused = true;
        }

        /// The running speed (the developer's fast forward): now, or when the pause ends.
        public static void SetScale(float s)
        {
            if (Paused) scale = s;
            else Time.timeScale = s;
        }

        public static void Resume()
        {
            if (!Paused) return;
            Time.timeScale = scale;
            AudioListener.pause = false;
            Paused = false; ByMenu = false;
        }

        // a reload (the room keys) starts running again
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Init()
        {
            Paused = false; ByMenu = false; allowed = null;
#if UNITY_EDITOR
            Guest = UnityEditor.EditorPrefs.GetBool(GuestPref, false);
#else
            Guest = HasArg("-guest");
#endif
            Time.timeScale = 1f;   // (no domain reload: a fast forward left running mustn't carry over)
            SceneManager.sceneLoaded -= OnLoaded;
            SceneManager.sceneLoaded += OnLoaded;
        }

        static void OnLoaded(Scene s, LoadSceneMode m) => Resume();
    }

    /// Enter, the one key that skips (user, 2026-12-03: "Enter will be used to skip everything"): the
    /// logos, the title's START, a cutscene, a task (done as the auto-solve does it), an item on
    /// screen, the credits. One press does one of them: the first to `Take` it has it. Nothing at
    /// "Where now?" (a choice, not a skip), in the pause menu or on the end screen.
    public static class SkipKey
    {
        static int taken = -1;

        /// Enter (or the keypad's) went down this frame.
        public static bool Down
        {
            get
            {
                var kb = UnityEngine.InputSystem.Keyboard.current;
                return kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame);
            }
        }

        /// Enter this frame, not yet taken and no menu up: it's yours now.
        public static bool Take()
        {
            if (!Down || taken == Time.frameCount || PauseMenu.Showing) return false;
            taken = Time.frameCount;
            return true;
        }
    }
}
