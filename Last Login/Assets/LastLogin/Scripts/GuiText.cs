using UnityEngine;

namespace LastLogin
{
    /// On-screen text that doesn't react to the pointer. IMGUI labels have a hover state: with the
    /// pointer (the gaze) over a label, its text took the skin's light hover colour -- the dark
    /// drop-shadow copy lit up beside the text and it read doubled. Every state gets one colour.
    public static class GuiText
    {
        public static GUIStyle Colour(GUIStyle s, Color c)
        {
            s.normal.textColor = s.hover.textColor = s.active.textColor = s.focused.textColor = c;
            s.onNormal.textColor = s.onHover.textColor = s.onActive.textColor = s.onFocused.textColor = c;
            return s;
        }

        /// A label over its drop shadow (offset `off` pixels down-right).
        public static void Shadowed(Rect r, string text, GUIStyle s, Color c, Color shadow, float off = 2f)
        {
            GUI.Label(new Rect(r.x + off, r.y + off, r.width, r.height), text, Colour(s, shadow));
            GUI.Label(r, text, Colour(s, c));
        }
    }
}
