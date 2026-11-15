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

        public static bool Allowed => allowed ??= Application.isEditor || Debug.isDebugBuild || System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-dev") >= 0;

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
            SceneManager.sceneLoaded -= OnLoaded;
            SceneManager.sceneLoaded += OnLoaded;
        }

        static void OnLoaded(Scene s, LoadSceneMode m) => Resume();
    }
}
