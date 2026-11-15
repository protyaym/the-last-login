using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LastLogin
{
    /// The credits (user, 2026-11-15: "after outro plays run a credit"): after the closing cutscene,
    /// on black, a slow roll from the bottom of the screen up; the last block stops in the middle,
    /// holds, and fades. Then GuidedTour's end goes on to the title. Silent. Drawn by IMGUI over
    /// everything (as the cutscenes), the operator's Enter / Esc / click skips it (fading out).
    public class Credits : MonoBehaviour
    {
        public static bool Playing => current && !current.done;
        static Credits current;
        public bool Done => done;

        /// Seconds: the fade up, the roll's speed (1080p pixels a second), the hold on the last
        /// block, the fade out (also on a skip). Off for tests and the audio audit (`Skip`).
        public static float FadeIn = 1.2f, Speed = 58f, Hold = 4f, FadeOut = 1.5f;
        public static bool Skip;

        enum Kind { Title, Studio, Heading, Name, Line, Small, Gap }
        // (user's text, 2026-11-15)
        static readonly (Kind k, string text)[] Roll =
        {
            (Kind.Title, "The Last Login"), (Kind.Studio, "Illuminati Games"), (Kind.Gap, ""),
            (Kind.Heading, "Designed by"), (Kind.Name, "Aakash Singh"), (Kind.Name, "Duwarakeswar D S"), (Kind.Name, "Protyay Mukhopadhyay"), (Kind.Name, "Maheedhar Sai K"), (Kind.Gap, ""),
            (Kind.Heading, "For"), (Kind.Line, "DES638 Human-Machine Interaction"), (Kind.Small, "First Semester, Masters in Design"), (Kind.Small, "Department of Design, IIT Kanpur"), (Kind.Gap, ""),
            (Kind.Heading, "Supervised by"), (Kind.Name, "Dr. Gowdham Prabhakar"), (Kind.Small, "In-Charge of HIVE Lab"), (Kind.Small, "(Harmony, Interaction, and Versatile Exploration Lab)"), (Kind.Gap, ""),
            (Kind.Heading, "As part of the"), (Kind.Line, "HMI Horizon '26 Exhibition"), (Kind.Gap, ""),
            (Kind.Heading, "Voice credit"), (Kind.Name, "Oorja Joshi"), (Kind.Gap, ""),
            (Kind.Small, "Peugeot 504 model by 3d_engineer (Sketchfab), CC BY 4.0"),
        };
        /// Where the last block starts (the roll stops when it reaches the middle).
        const int LastBlock = 22;   // "Voice credit"

        float alpha, scroll;
        bool done, skip;
        GUIStyle title, studio, heading, name, line, small;
        float builtFor = -1f;

        public static Credits Play()
        {
            if (Skip || current) return current;
            var go = new GameObject("Credits");
            DontDestroyOnLoad(go);
            current = go.AddComponent<Credits>();
            return current;
        }

        void OnDestroy() { if (current == this) current = null; }

        IEnumerator Start()
        {
            Debug.Log("[Credits] rolling");
            float k() => Screen.height / 1080f;
            // the roll: from just under the screen until the last block's middle is at the screen's
            for (float t = 0f; t < FadeIn && !skip; t += Time.unscaledDeltaTime) { alpha = t / FadeIn; scroll += Speed * k() * Time.unscaledDeltaTime; yield return null; }
            alpha = 1f;
            while (!skip && LastBlockY() > Screen.height * 0.5f) { scroll += Speed * k() * Time.unscaledDeltaTime; yield return null; }
            for (float t = 0f; t < Hold && !skip; t += Time.unscaledDeltaTime) yield return null;
            float from = alpha;
            for (float t = 0f; t < FadeOut; t += Time.unscaledDeltaTime) { alpha = from * (1f - Mathf.SmoothStep(0f, 1f, t / FadeOut)); yield return null; }
            alpha = 0f;
            done = true;
            Debug.Log("[Credits] done");
            yield return null;
            Destroy(gameObject);
        }

        /// As the operator's Enter: fade out and on.
        public void Next() => skip = true;

        void Update()
        {
            if (done || skip) return;
            var kb = Keyboard.current; var ms = Mouse.current;
            if ((kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame))
                || (ms != null && ms.leftButton.wasPressedThisFrame) || DevPause.NextKey) skip = true;   // (the operator; a visitor just watches)
        }

        void Styles()
        {
            if (Mathf.Approximately(builtFor, Screen.height)) return;
            builtFor = Screen.height;
            float k = Screen.height / 1080f;
            Font serif = null, mono = null;
            try { serif = Font.CreateDynamicFontFromOSFont(new[] { "Georgia", "Times New Roman", "Cambria" }, 40); } catch (System.Exception) { }
            try { mono = Font.CreateDynamicFontFromOSFont(new[] { "Courier New", "Consolas" }, 24); } catch (System.Exception) { }
            GUIStyle S(Font f, int size, FontStyle st, Color c)
            {
                var s = new GUIStyle(GUI.skin.label) { font = f, fontSize = Mathf.RoundToInt(size * k), fontStyle = st, alignment = TextAnchor.MiddleCenter, wordWrap = true, richText = false };
                s.normal.textColor = s.hover.textColor = s.active.textColor = s.focused.textColor = c;
                return s;
            }
            var warm = new Color(0.95f, 0.9f, 0.8f); var dim = new Color(0.72f, 0.66f, 0.58f); var amber = new Color(0.91f, 0.63f, 0.29f);
            title = S(serif, 64, FontStyle.Normal, warm);
            studio = S(mono, 26, FontStyle.Normal, amber);
            heading = S(mono, 24, FontStyle.Normal, dim);
            name = S(serif, 42, FontStyle.Normal, warm);
            line = S(serif, 36, FontStyle.Normal, warm);
            small = S(serif, 28, FontStyle.Italic, dim);
        }

        float Height(Kind kind, float k)
        {
            switch (kind)
            {
                case Kind.Title: return 96 * k;
                case Kind.Studio: return 50 * k;
                case Kind.Heading: return 52 * k;
                case Kind.Name: return 62 * k;
                case Kind.Line: return 56 * k;
                case Kind.Small: return 44 * k;
                default: return 110 * k;
            }
        }

        // the top of the roll: starts just under the screen and rises
        float Top => Screen.height - scroll;

        float LastBlockY()
        {
            float k = Screen.height / 1080f, y = Top, start = 0f, end = 0f;
            for (int i = 0; i < Roll.Length; i++)
            {
                if (i == LastBlock) start = y;
                y += Height(Roll[i].k, k);
                if (i == LastBlock + 1) end = y;
            }
            return (start + end) / 2f;
        }

        void OnGUI()
        {
            GUI.depth = -1001;   // over the cutscenes' black and every HUD
            var was = GUI.color;
            GUI.color = Color.black;
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            Styles();
            float k = Screen.height / 1080f, y = Top, w = Mathf.Min(Screen.width * 0.9f, 1400f * k), x = (Screen.width - w) / 2f;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            for (int i = 0; i < Roll.Length; i++)
            {
                var (kind, text) = Roll[i];
                float h = Height(kind, k);
                if (kind != Kind.Gap && y + h > 0 && y < Screen.height)
                {
                    var st = kind == Kind.Title ? title : kind == Kind.Studio ? studio : kind == Kind.Heading ? heading : kind == Kind.Name ? name : kind == Kind.Line ? line : small;
                    string shown = kind == Kind.Heading || kind == Kind.Studio ? Spaced(text.ToUpperInvariant()) : text;
                    GUI.Label(new Rect(x, y, w, h), shown, st);
                }
                y += h;
            }
            GUI.color = was;
        }

        // small caps headings, letter-spaced like the case file's typed labels
        static string Spaced(string s) => string.Join(" ", s.ToCharArray()).Replace("   ", "     ");
    }
}
