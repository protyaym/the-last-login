using UnityEditor;

namespace LastLogin.Build
{
    /// Menu **The Last Login > Play as Guest** (user, 2026-12-03): the editor plays as a guest would --
    /// no developer keys, only the guest's shortcuts (DevPause.Guest) -- so the game can be shown from
    /// Unity. Off: the editor is the developer, as ever. This machine's EditorPrefs; read when play
    /// starts (DevPause) and applied at once when ticked during play. The tests set it off for themselves.
    public static class PlayAsGuest
    {
        const string MenuPath = "The Last Login/Play as Guest";

        public static bool Enabled
        {
            get => EditorPrefs.GetBool(DevPause.GuestPref, false);
            set => EditorPrefs.SetBool(DevPause.GuestPref, value);
        }

        [MenuItem(MenuPath, false, 3001)]
        static void Toggle()
        {
            Enabled = !Enabled;
            if (EditorApplication.isPlaying) DevPause.Guest = Enabled;
        }

        [MenuItem(MenuPath, true)]
        static bool ToggleCheck() { Menu.SetChecked(MenuPath, Enabled); return true; }
    }
}
