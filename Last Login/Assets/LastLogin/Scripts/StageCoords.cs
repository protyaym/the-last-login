using System;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LastLogin
{
    /// Staging overlay: exact eye / feet position, heading and pitch, what the crosshair hits,
    /// a heading tape and an axis gizmo, so any screenshot of the game window says where it
    /// was taken from. Axes are Unity world metres: +x garage side, +y up, +z street.
    /// Heading 0 = looking at the street (+z), 90 = garage (+x), 180 = rear, 270 = chimney.
    /// O show / hide (P is the dev pause).  Y copy the pose (also as a Builder snapshot line).  T go to a copied pose.
    /// F12 save a screenshot + pose to Snapshots/stage.
    public class StageCoords : MonoBehaviour
    {
        public PlayerController player;
        public RoomZones rooms;
        public bool show;   // the developer's: off to start with (instructions P6b: no HUD)

        Camera cam;
        GUIStyle mono, tape, axis;
        string toast = "";
        int toastFrame;
        float toastT;
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        // what the overlay shows this frame
        Vector3 feet, eye, fwd, aim;
        float heading, pitch, aimDist, ground = float.NaN;
        string aimName = "", room = "";
        bool hasAim;

        /// The builder puts this on the Simulator object; for a scene built before it existed,
        /// attach it at play so the overlay never depends on a rebuild.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (FindAnyObjectByType<StageCoords>()) return;
            var pc = FindAnyObjectByType<PlayerController>();
            if (!pc) return;
            var hud = FindAnyObjectByType<SimHUD>();
            var s = (hud ? hud.gameObject : pc.gameObject).AddComponent<StageCoords>();
            s.player = pc;
            s.rooms = FindAnyObjectByType<RoomZones>();
        }

        void Update()
        {
            if (!player) return;
            if (!cam) cam = player.cam ? player.cam.GetComponent<Camera>() : Camera.main;
            Measure();
            var kb = Keyboard.current;
            if (kb == null) return;
            if (DevPause.Allowed && kb.oKey.wasPressedThisFrame) show = !show;
            if (!DevPause.Allowed) return;   // Y, T and F12 are the developer's too (user, 2026-12-03)
            if (kb.yKey.wasPressedThisFrame) { GUIUtility.systemCopyBuffer = Pose(); Toast("Pose copied to clipboard"); }
            if (kb.tKey.wasPressedThisFrame) Paste();
            if (kb.f12Key.wasPressedThisFrame) Shot();
        }

        void Measure()
        {
            var c = player.cam;
            feet = player.transform.position;
            eye = c.position;
            fwd = c.forward;
            heading = Mathf.Repeat(Mathf.Atan2(fwd.x, fwd.z) * Mathf.Rad2Deg, 360f);
            pitch = Mathf.Asin(Mathf.Clamp(fwd.y, -1f, 1f)) * Mathf.Rad2Deg;   // + up
            hasAim = player.Aim(out var hit, 150f);
            if (hasAim)
            {
                aim = hit.point; aimDist = hit.distance;
                var t = hit.collider.transform;
                aimName = t.parent ? t.parent.name + "/" + t.name : t.name;
            }
            ground = Physics.Raycast(feet + Vector3.up * 0.2f, Vector3.down, out var g, 3f, ~0, QueryTriggerInteraction.Ignore) ? g.point.y : float.NaN;
            var z = rooms ? rooms.Find(feet + Vector3.up * 0.5f) : null;
            room = z != null ? z.name : Mathf.Abs(feet.x) > 4.45f || Mathf.Abs(feet.z) > 3.55f ? "Outside" : "—";
        }

        static string Level(float y) => y < -0.6f ? "basement" : y < 2.0f ? "ground floor" : "upper floor";

        public static string Dir(float h)
        {
            string[] n = { "street", "street / garage", "garage", "rear / garage", "rear", "rear / chimney", "chimney", "street / chimney" };
            return n[Mathf.RoundToInt(Mathf.Repeat(h, 360f) / 45f) % 8];
        }

        static string F(float v) => v.ToString("0.000", Inv);
        static string V(Vector3 v) => $"({F(v.x)}, {F(v.y)}, {F(v.z)})";
        static string VF(Vector3 v) => $"new Vector3({v.x.ToString("0.00", Inv)}f, {v.y.ToString("0.00", Inv)}f, {v.z.ToString("0.00", Inv)}f)";

        /// The pose as text: readable, parseable by T (feet / yaw / pitch), and a line that can be
        /// pasted into Builder.Extra to make it a rebuild snapshot.
        string Pose()
        {
            Vector3 look = hasAim ? aim : eye + fwd * 3f;
            float fov = cam ? cam.fieldOfView : 68f;
            string slug = Regex.Replace(room.ToLowerInvariant(), "[^a-z0-9]+", "_").Trim('_');
            return $"# Sato house — {room}, {Level(feet.y)} — {DateTime.Now:yyyy-MM-dd HH:mm:ss}\n" +
                   $"feet {V(feet)}  yaw {heading.ToString("0.0", Inv)}  pitch {pitch.ToString("0.0", Inv)}\n" +
                   $"eye  {V(eye)}  looking {Dir(heading)}  fov {fov.ToString("0", Inv)}\n" +
                   (hasAim ? $"aim  {V(aim)}  {aimDist.ToString("0.00", Inv)} m  {aimName}\n" : "aim  (nothing within 150 m)\n") +
                   $"(\"x_{(slug == "" ? "stage" : slug)}\", {VF(eye)}, {VF(look)}, {fov.ToString("0", Inv)}f),\n";
        }

        void Paste()
        {
            string s = GUIUtility.systemCopyBuffer ?? "";
            const string num = @"(-?\d+(?:\.\d+)?)";
            var p = Regex.Match(s, $@"feet\s*\(\s*{num}\s*,\s*{num}\s*,\s*{num}\s*\)");
            if (!p.Success) { Toast("Clipboard has no  feet (x, y, z)  pose"); return; }
            float P(Match m, int i) => float.Parse(m.Groups[i].Value, Inv);
            var y = Regex.Match(s, $@"yaw\s+{num}");
            var pi = Regex.Match(s, $@"pitch\s+{num}");
            var pos = new Vector3(P(p, 1), P(p, 2), P(p, 3));
            player.Teleport(pos, y.Success ? P(y, 1) : player.Yaw, pi.Success ? P(pi, 1) : 0f);
            Toast("Moved to " + V(pos));
        }

        void Shot()
        {
            string root = Application.isEditor ? Path.Combine(Application.dataPath, "..", "Snapshots") : Application.persistentDataPath;
            string dir = Path.GetFullPath(Path.Combine(root, "stage"));
            Directory.CreateDirectory(dir);
            string name = $"stage_{DateTime.Now:yyyyMMdd_HHmmss}";
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, name + ".png"));
            File.AppendAllText(Path.Combine(dir, "poses.txt"), $"[{name}.png]\n{Pose()}\n");
            Toast($"Saved Snapshots/stage/{name}.png");
        }

        // shown from two frames later, so it isn't burned into the screenshot being taken
        void Toast(string s) { toast = s; toastFrame = Time.frameCount + 2; toastT = Time.unscaledTime; }

        void Styles()
        {
            if (mono != null) return;
            var font = Font.CreateDynamicFontFromOSFont(new[] { "Menlo", "Consolas", "Courier New" }, 15);
            mono = new GUIStyle(GUI.skin.label) { font = font, fontSize = 15, richText = true, alignment = TextAnchor.UpperLeft, wordWrap = false };
            GuiText.Colour(mono, new Color(0.92f, 0.92f, 0.88f));   // no hover state (the text doubled)
            tape = new GUIStyle(mono) { fontSize = 12, alignment = TextAnchor.UpperCenter };
            axis = new GUIStyle(mono) { fontSize = 13, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        }

        static readonly Color Bg = new Color(0, 0, 0, 0.55f);
        static readonly Color XCol = new Color(1f, 0.38f, 0.33f), YCol = new Color(0.45f, 0.9f, 0.4f), ZCol = new Color(0.4f, 0.65f, 1f);

        static void Fill(Rect r, Color c) { var o = GUI.color; GUI.color = c; GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = o; }

        static void Line(Vector2 a, Vector2 b, Color c, float w)
        {
            var d = b - a;
            if (d.sqrMagnitude < 0.25f) return;
            var m = GUI.matrix;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, a);
            Fill(new Rect(a.x, a.y - w / 2, d.magnitude, w), c);
            GUI.matrix = m;
        }

        void OnGUI()
        {
            if (Inventory.Open || PauseMenu.IsOpen) return;   // IMGUI would draw over the item viewer
            if (!player) return;
            Styles();
            if (show)
            {
                Readout();
                Tape();
                Gizmo();
            }
            if (toast != "" && Time.frameCount >= toastFrame && Time.unscaledTime - toastT < 3f)
            {
                var st = new GUIStyle(mono) { alignment = TextAnchor.MiddleCenter };
                Fill(new Rect(Screen.width / 2f - 260, Screen.height * 0.72f, 520, 30), Bg);
                GUI.Label(new Rect(Screen.width / 2f - 260, Screen.height * 0.72f, 520, 30), toast, st);
            }
        }

        void Readout()
        {
            string x = "<color=#ff6154>", y = "<color=#73e666>", z = "<color=#66a6ff>", e = "</color>", d = "<color=#9a9a94>";
            string P3(Vector3 v) => FormattableString.Invariant($"{x}x {v.x,8:0.000}{e}  {y}y {v.y,7:0.000}{e}  {z}z {v.z,8:0.000}{e}");
            string over = float.IsNaN(ground) ? "" : FormattableString.Invariant($"  {d}+{(eye.y - ground):0.00} m over floor{e}");
            string aimLine = hasAim
                ? FormattableString.Invariant($"{d}aim {e} {P3(aim)}  {aimDist:0.00} m\n{d}     {aimName}{e}\n")
                : $"{d}aim  —{e}\n\n";
            string t =
                $"<b>{room}</b>  {d}{Level(feet.y)}{e}\n" +
                $"{d}eye {e} {P3(eye)}{over}\n" +
                $"{d}feet{e} {P3(feet)}\n" +
                FormattableString.Invariant($"{d}look{e} heading <b>{heading,5:0.0}°</b> {d}({Dir(heading)}){e}   pitch <b>{pitch,5:0.0}°</b>\n") +
                FormattableString.Invariant($"{d}fwd {e} ({fwd.x,6:0.000}, {fwd.y,6:0.000}, {fwd.z,6:0.000})\n") +
                aimLine +
                $"{d}O hide  Y copy pose  T go to copied  F12 screenshot{e}";
            float w = Mathf.Max(560f, mono.CalcSize(new GUIContent(Regex.Replace(t, "<.*?>", ""))).x + 28f), h = 8 * 19 + 18;
            var r = new Rect(14 + Inventory.LeftInset, Screen.height - h - 14, w, h);   // beside the inventory tray
            Fill(r, Bg);
            GUI.Label(new Rect(r.x + 12, r.y + 8, w - 16, h), t, mono);
        }

        void Tape()
        {
            float W = Mathf.Min(620f, Screen.width - 40f), cx = Screen.width / 2f, top = 6f, H = 30f, span = 120f, ppd = W / span;
            Fill(new Rect(cx - W / 2, top, W, H), Bg);
            for (int deg = Mathf.CeilToInt((heading - span / 2) / 5f) * 5; deg <= heading + span / 2; deg += 5)
            {
                float px = cx + (deg - heading) * ppd;
                int a = (int)Mathf.Repeat(deg, 360f);
                bool major = a % 45 == 0, mid = a % 15 == 0;
                Fill(new Rect(px - 0.5f, top, 1.5f, major ? 12 : mid ? 8 : 4), new Color(1, 1, 1, major ? 0.9f : 0.5f));
                if (major || mid)
                {
                    string lab = a switch { 0 => "STREET +Z", 90 => "GARAGE +X", 180 => "REAR −Z", 270 => "CHIMNEY −X", _ => a.ToString() };
                    tape.normal.textColor = a == 0 || a == 180 ? ZCol : a == 90 || a == 270 ? XCol : new Color(0.85f, 0.85f, 0.8f);
                    GUI.Label(new Rect(px - 50, top + 12, 100, 18), lab, tape);
                }
            }
            Fill(new Rect(cx - 1, top - 2, 2.5f, H + 6), new Color(1f, 0.85f, 0.4f));
            tape.normal.textColor = new Color(1f, 0.85f, 0.4f);
            GUI.Label(new Rect(cx - 60, top + H + 2, 120, 18), heading.ToString("0.0", Inv) + "°", tape);
        }

        void Gizmo()
        {
            if (!cam) return;
            float R = 52f;
            var c = new Vector2(Screen.width - R - 34, Screen.height - R - 34);
            Fill(new Rect(c.x - R - 22, c.y - R - 22, 2 * R + 44, 2 * R + 44), Bg);
            var axes = new[] { (Vector3.right, XCol, "X"), (Vector3.up, YCol, "Y"), (Vector3.forward, ZCol, "Z") };
            // draw the axis pointing away from the camera first, so the near ones sit on top
            Array.Sort(axes, (p, q) => cam.transform.InverseTransformDirection(q.Item1).z.CompareTo(cam.transform.InverseTransformDirection(p.Item1).z));
            foreach (var (dir, col, lab) in axes)
            {
                var l = cam.transform.InverseTransformDirection(dir);
                var tip = c + new Vector2(l.x, -l.y) * R;
                var cc = l.z > 0.05f ? col * 0.65f : col;   // pointing into the screen: dimmer
                cc.a = 1f;
                Line(c, tip, cc, 3f);
                axis.normal.textColor = cc;
                GUI.Label(new Rect(tip.x - 12 + l.x * 10, tip.y - 10 - l.y * 10, 24, 20), lab, axis);
            }
            Fill(new Rect(c.x - 2.5f, c.y - 2.5f, 5, 5), Color.white);
        }
    }
}
