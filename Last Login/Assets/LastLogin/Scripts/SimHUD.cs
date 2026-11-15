using UnityEngine;
using UnityEngine.InputSystem;

namespace LastLogin
{
    /// The aim's reticle and prompt. The rest of what was a HUD -- room names, the controls, the
    /// teleports -- is the developer's now (instructions P6b): H, in the editor or a dev build only.
    public class SimHUD : MonoBehaviour
    {
        public PlayerController player;
        public RoomZones rooms;
        public HouseLights lights;
        public GuidedTour tour;
        bool help, helpDuringTour;
        string room = "", shown = "";
        float roomT;
        GUIStyle big, small, box;

        // GuidedTour.SceneKeys, in words
        static readonly string[] SceneNames = { "Street: out of the cab", "Into the house: the fuse box", "The basement (Route B)", "Ren's door",
                                                "Ren's computer: switch it on", "Her laptop: copy the files", "The credits" };

        static readonly Key[] Digits ={ Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9, Key.Digit0 };

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.spaceKey.wasPressedThisFrame) DevPause.Toggle();   // editor / dev builds only
            // the developer's L: straight to the chapter's end (her bag and laptop), the talk skipped
            if (kb.lKey.wasPressedThisFrame && DevPause.Allowed && tour) { GuidedTour.JumpToLaptop(); return; }
            bool touring = tour && tour.Running;
            if (DevPause.Allowed && (kb.f1Key.wasPressedThisFrame || kb.hKey.wasPressedThisFrame)) { if (touring) helpDuringTour = !helpDuringTour; else help = !help; }
            if (lights)
            {
                if (kb.kKey.wasPressedThisFrame) lights.SetLights(!lights.lightsOn);   // K: L is the developer's jump
                if (kb.nKey.wasPressedThisFrame) lights.SetDay(!lights.day);
                // during the guided walk the torch has to be picked up first
                bool hasTorch = !(tour && tour.Running) || (Inventory.Instance && Inventory.Instance.items.Exists(i => i && i.id == lights.torchItem));
                if (kb.fKey.wasPressedThisFrame && hasTorch) lights.SetTorch(!lights.torch);
            }
            // the developer's 1-7 (user, 2026-11-15; they were the room keys): straight to a scene of the
            // chapter, every stage before it done, in a fresh house (GuidedTour.SceneKeys)
            if (tour && DevPause.Allowed && !PauseMenu.IsOpen)
                for (int i = 0; i < GuidedTour.SceneKeys.Length; i++)
                    if (kb[Digits[i]].wasPressedThisFrame) { GuidedTour.JumpToScene(GuidedTour.SceneKeys[i]); return; }
            if (rooms)
            {
                var zn = rooms.Find(player.transform.position + Vector3.up * 0.5f);
                var p = player.transform.position;
                bool outside = Mathf.Abs(p.x) > 4.45f || Mathf.Abs(p.z) > 3.55f;
                string n = zn != null ? zn.name : outside ? "Alder Street" : "";
                if (n != room) { room = n; roomT = Time.time; if (n != "") shown = n; }
            }
        }

        void Styles()
        {
            if (big != null) return;
            big = new GUIStyle(GUI.skin.label) { fontSize = 30, alignment = TextAnchor.UpperCenter, fontStyle = FontStyle.Normal };
            GuiText.Colour(big, new Color(0.92f, 0.9f, 0.84f));   // no hover state (the text doubled)
            small = new GUIStyle(GUI.skin.label) { fontSize = 15, alignment = TextAnchor.UpperLeft, richText = true };
            GuiText.Colour(small, new Color(0.9f, 0.9f, 0.88f));
            box = new GUIStyle(GUI.skin.box);
        }

        void OnGUI()
        {
            Styles();
            float w = Screen.width, h = Screen.height;
            if (TobiiGaze.Checking) return;   // the gaze check (GazeCheck) has the screen
            if (LogoIntro.Playing) return;   // the logos before the title: nothing over them
            if (Cutscene.Playing || Credits.Playing) return;    // the opening and closing cutscenes: nothing over them either
            if (GuidedTour.Ending && !PauseMenu.Showing) return;   // the visit's end: black, no reticle (till its RESTART / EXIT)
            if (StartScreen.Holding && StartScreen.Instance)
            {
                // the title: only the reticle, at the gaze, shrinking with START's dwell
                var gp = PlayerController.GazePoint;
                Reticle.Draw(new Vector2(gp.x, h - gp.y), h / 1080f, StartScreen.Instance.Hot, StartScreen.Instance.Dwell01);
                // (no line about the eye tracker on the title -- user, 2026-11-14: the visitor needn't
                // read the tracker's state; the operator has it in the H box, TobiiGaze.Describe)
                return;
            }
            if (PauseMenu.Showing && PauseMenu.Instance)
            {
                // the pause menu (or the end screen): only the reticle, at the gaze
                var g = PlayerController.GazePoint;
                Reticle.Draw(new Vector2(g.x, h - g.y), h / 1080f, PauseMenu.Instance.Hot, PauseMenu.Instance.Dwell01);
                return;
            }
            if (DevPause.Paused)
            {
                var st = new GUIStyle(big) { fontSize = Mathf.RoundToInt(26 * h / 1080f), fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperRight };
                GuiText.Shadowed(new Rect(w - 420, 18, 400, 40), "PAUSED", st, new Color(1f, 0.85f, 0.62f), new Color(0, 0, 0, 0.7f));
            }
            // the developer's → / Shift+→ (GuidedTour.DevSkipKeys): say what happened, top right
            string dev = tour && tour.FastForwarding ? $"FAST FORWARD {GuidedTour.FastForwardScale:0}x"
                       : Time.unscaledTime - GuidedTour.SkippedAt < 1.5f ? "TASK SKIPPED" : null;
            if (dev != null && !DevPause.Paused)
            {
                var st = new GUIStyle(big) { fontSize = Mathf.RoundToInt(26 * h / 1080f), fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperRight };
                GuiText.Shadowed(new Rect(w - 420, 18, 400, 40), dev, st, new Color(1f, 0.85f, 0.62f), new Color(0, 0, 0, 0.7f));
            }
            if (Inventory.Open)
            {
                // the item viewer: only the reticle (IMGUI draws over the viewer), at the UI's
                // pointer, shrinking with KEEP's / PUT BACK's dwell
                var inv = Inventory.Instance;
                var p = inv.PointerPosition;
                Reticle.Draw(new Vector2(p.x, h - p.y), h / 1080f, inv.Hot, inv.Dwell01);
                return;
            }
            // the aim: the eye pointer in gaze mode, the screen centre with the mouse captured --
            // the reticle (Reticle): a white circle, shrinking over the dwell inside its ghost
            float k = h / 1080f;
            var aim = player ? player.AimScreenPoint : new Vector2(w / 2, h / 2);
            var ax = new Vector2(aim.x, h - aim.y);   // GUI space, origin top left
            var target = player ? player.Hovered : null;   // held through short slips, like the dwell
            var pick = target as Pickup;
            var door = target as Door;
            var openDoor = player && !player.driven && target == null ? player.LookedAtDoor(out _) : null;   // open doors close with E / click only
            var inv0 = Inventory.Instance;   // an item / door, or a tray icon
            if (PlayerController.GazeLost && player && player.GazeActive) { target = null; pick = null; door = null; openDoor = null; }   // eyes lost: no reticle
            else if (target) Reticle.Draw(ax, k, true, player.Dwell01);
            else Reticle.Draw(ax, k, inv0 && inv0.Hot, inv0 ? inv0.Dwell01 : 0f);
            float R = Reticle.Reach(k);
            if (target)
            {
                // what the dwell will do
                var usable = target as Usable;
                string verb = pick ? "Pick Up" : usable ? usable.verb : "Open";
                var st = new GUIStyle(big) { fontSize = Mathf.RoundToInt(30 * k), fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperCenter };
                var r = new Rect(ax.x - 200 * k, ax.y + R + 6 * k, 400 * k, 40 * k);
                GuiText.Shadowed(r, verb, st, new Color(1f, 0.85f, 0.62f), new Color(0, 0, 0, 0.7f));
                var nm = new GUIStyle(small) { alignment = TextAnchor.UpperCenter, fontSize = Mathf.RoundToInt(18 * k) };
                string what = pick ? pick.displayName : usable ? usable.label : door.label;
                GUI.Label(new Rect(r.x, r.yMax, r.width, 26 * k), what, nm);   // no key names for the visitor (T06; E is in the help box)
            }
            else if (openDoor && (tour && tour.Running ? helpDuringTour : help))   // a key hint: the developer's, with the help box
            {
                var st = new GUIStyle(small) { alignment = TextAnchor.UpperCenter };
                GUI.Label(new Rect(ax.x - 150, ax.y + R + 4 * k, 300, 24), "E  close", st);
            }
            // room title, fades after a few seconds
            float a = Mathf.Clamp01(1f - (Time.time - roomT - 3f) / 1.5f);
            if ((tour && tour.Running ? helpDuringTour : help) && shown != "" && a > 0)
            {
                GUI.color = new Color(1, 1, 1, a);
                GUI.Label(new Rect(0, 40, w, 50), shown, big);
                GUI.color = Color.white;
            }
            if (tour && tour.Running ? helpDuringTour : help)   // the guided walk starts clean; H shows it
            {
                string t = "<b>THE LAST LOGIN — Sato house</b>\n" +
                           (player && player.gazeMode ? "Gaze: rest near an edge to turn   Esc / P menu\nG mouse look\n"
                                                      : "Click: capture mouse   Esc / P menu\nG gaze look\n") +
                           TobiiGaze.Describe() + "   Shift+G tracker / mouse\n" +
                           "V gaze check (Esc cancels)   Shift+V undo it\n" +
                           DisplayProfile.Describe() + "\n" +
                           "WASD move   Shift hurry   C crouch\n" +
                           "E / click: doors, pick up   Look 2 s: open, pick up\nLook at the bottom left: the tray\n" +
                           "Tab skip the guided walk\n" +
                           $"K lights ({(lights && lights.lightsOn ? "on" : "off")})   N {(lights && lights.day ? "day" : "dusk, rain")}   F flashlight\n" +
                           (DevPause.Allowed ? "Space freeze   L skip to the laptop (dev)\nRight arrow: skip the task / on to the next\nShift+Right: fast forward (again: stop)\n" : "") +"O coords   Y copy   T go to copied   F12 shot\n" +
                           "H hide this\n";
                if (DevPause.Allowed)
                {
                    t += "\n<b>Jump to</b> (a fresh house, the chapter up to there)\n";
                    for (int i = 0; i < SceneNames.Length; i++) t += $"{i + 1}  {SceneNames[i]}\n";
                }
                GUI.Box(new Rect(14, 14, 400, 20 + 19 * (DevPause.Allowed ? 19 + SceneNames.Length : 14)), GUIContent.none, box);
                GUI.Label(new Rect(26, 22, 390, 620), t, small);
            }
        }

    }
}
