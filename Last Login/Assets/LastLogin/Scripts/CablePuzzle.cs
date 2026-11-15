using UnityEngine;
using UnityEngine.UI;

namespace LastLogin
{
    /// Chapter 1's last task (ChiroLaptop, Inventory.ShowCable): her laptop's back panel close up,
    /// the ports of a late-90s laptop after the user's reference -- phone, USB, three audio jacks,
    /// serial (9 pins), printer (25 holes), the dock, the PS/2 mouse, the monitor (15 holes),
    /// power -- and the cable's plug, a 9-hole serial plug, lying under it. With the eyes alone:
    /// rest on the plug to take it (it then follows the gaze), rest on a port to push it in. Only
    /// the serial port takes it -- the plug matches its shape; anywhere else, "It doesn't fit."
    /// (and not again until the eye has left that port). Plugged in, a beat, then the panel closes
    /// and the cable runs from her laptop to Ren's PC. The art is drawn at build
    /// (Editor/LaptopArt.cs) where Ports says.
    public class CablePuzzle
    {
        /// The panel (canvas units at 1080p; the art is drawn 1:1), its middle; the plug's.
        public const float PanelW = 1500f, PanelH = 420f, PanelY = 150f, PlugW = 200f, PlugH = 160f;
        public static readonly Vector2 PlugHome = new Vector2(0f, -250f);
        /// Each port: its middle and half size in the panel's art (origin the middle, y up).
        public static readonly (string name, Vector2 at, Vector2 half)[] Ports =
        {
            ("PHONE", new Vector2(-655f, -20f), new Vector2(24f, 22f)),
            ("USB", new Vector2(-560f, -20f), new Vector2(30f, 13f)),
            ("MIC", new Vector2(-470f, 10f), new Vector2(18f, 18f)),
            ("LINE IN", new Vector2(-420f, 10f), new Vector2(18f, 18f)),
            ("PHONES", new Vector2(-370f, 10f), new Vector2(18f, 18f)),
            ("SERIAL", new Vector2(-250f, -50f), new Vector2(62f, 26f)),
            ("PRINTER", new Vector2(-20f, -50f), new Vector2(128f, 26f)),
            ("DOCK", new Vector2(250f, -55f), new Vector2(110f, 30f)),
            ("MOUSE", new Vector2(420f, -20f), new Vector2(24f, 24f)),
            ("MONITOR", new Vector2(545f, -50f), new Vector2(52f, 24f)),
            ("POWER", new Vector2(670f, -20f), new Vector2(36f, 30f)),
        };
        public const int Serial = 5;
        /// Where the plug's shell sits in the plug's art (its middle, from the art's middle).
        public const float ShellY = 38f;
        const int PlugTarget = 100;
        const float PickDwell = 0.8f, PortDwell = 0.9f, Grace = 0.25f, SeatTime = 0.45f, Settle = 0.9f, ShakeTime = 0.4f;
        static readonly Color Amber = new Color(1f, 0.69f, 0.29f), Cream = new Color32(0xF3, 0xE7, 0xC9, 255);

        enum State { Lying, Held, Seating, In }

        readonly RectTransform root;
        readonly RawImage panel, plug, glow, cable;
        readonly Text line;
        State state;
        Vector2 plugPos, seatFrom;
        int hot = -1, refused = -1;
        float dwell, offTarget, seatT, inAt, shakeT = -1f;
        static Texture2D glowTex, cableTex;

        public bool Hot => hot >= 0;
        public float Dwell01 => hot < 0 ? 0f : Mathf.Clamp01(dwell / (hot == PlugTarget ? PickDwell : PortDwell));
        public bool Holding => state == State.Held;
        public bool Connected => state == State.Seating || state == State.In;
        /// Plugged in and settled: the panel can close.
        public bool Done => state == State.In && Time.unscaledTime - inAt > Settle;
        public string Line => line ? line.text : "";

        public CablePuzzle(RectTransform viewer, Font font)
        {
            root = new GameObject("Cable", typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(viewer, false);
            root.gameObject.layer = 5;
            root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one; root.offsetMin = root.offsetMax = Vector2.zero;
            panel = Raw("Back panel", new Vector2(0f, PanelY), new Vector2(PanelW, PanelH));
            glow = Raw("Glow", Vector2.zero, Vector2.one);
            glow.texture = GlowTex();
            cable = Raw("Cable", Vector2.zero, Vector2.one);
            cable.texture = CableTex();
            cable.rectTransform.pivot = new Vector2(0.5f, 1f);   // hangs from the plug
            plug = Raw("Plug", PlugHome, new Vector2(PlugW, PlugH));
            line = new GameObject("Line", typeof(RectTransform)).AddComponent<Text>();
            line.rectTransform.SetParent(root, false);
            line.font = font; line.fontSize = 28; line.alignment = TextAnchor.MiddleCenter; line.color = Cream;
            line.rectTransform.anchorMin = line.rectTransform.anchorMax = line.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            line.rectTransform.anchoredPosition = new Vector2(0f, -100f); line.rectTransform.sizeDelta = new Vector2(1400f, 44f);   // between the panel and the plug (the cable hangs below)
            line.raycastTarget = false;
            var sh = line.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, 0.75f); sh.effectDistance = new Vector2(2, -2);
            root.gameObject.SetActive(false);
        }

        RawImage Raw(string name, Vector2 pos, Vector2 size)
        {
            var r = new GameObject(name, typeof(RectTransform)).AddComponent<RawImage>();
            r.rectTransform.SetParent(root, false);
            r.gameObject.layer = 5;
            r.rectTransform.anchorMin = r.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            r.rectTransform.anchoredPosition = pos; r.rectTransform.sizeDelta = size;
            r.raycastTarget = false;
            return r;
        }

        /// A new round: the plug lying under the panel.
        public void Begin(Texture panelArt, Texture plugArt)
        {
            panel.texture = panelArt; plug.texture = plugArt;
            state = State.Lying; plugPos = PlugHome;
            hot = -1; refused = -1; dwell = offTarget = 0f; shakeT = -1f;
            line.text = "Rest your eyes on the plug to take the cable.";
            root.gameObject.SetActive(true);
            Draw();
        }

        public void End() => root.gameObject.SetActive(false);

        /// Tests and the walk test: plugged in and settled.
        public void SolveAll()
        {
            state = State.In; plugPos = SeatPos; inAt = Time.unscaledTime - Settle - 0.01f;
            hot = -1; Draw();
        }

        static Vector2 PortCentre(int i) => new Vector2(0f, PanelY) + Ports[i].at;
        static Vector2 SeatPos => PortCentre(Serial) - new Vector2(0f, ShellY);

        /// Screen points (pixels) of the plug and a port: the scripted gaze and the tests aim there.
        public Vector2 PlugScreen => ToScreen(plugPos + new Vector2(0f, 10f));
        public Vector2 PortScreen(int i) => ToScreen(PortCentre(i));
        Vector2 ToScreen(Vector2 local) => RectTransformUtility.WorldToScreenPoint(null, root.TransformPoint(local));

        // ------------------------------------------------------------------ play

        /// One frame: the pointer (screen pixels), a click, unscaled dt.
        public void Tick(Vector2 screen, bool click, float dt)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, null, out var p);
            int t = -1;
            if (state == State.Lying)
            {
                if (Inside(p, plugPos, new Vector2(PlugW / 2f + 20f, PlugH / 2f + 20f))) t = PlugTarget;
            }
            else if (state == State.Held)
            {
                // the plug follows the eye, its shell just under the gaze
                var want = p - new Vector2(0f, ShellY);
                want.x = Mathf.Clamp(want.x, -PanelW / 2f, PanelW / 2f); want.y = Mathf.Clamp(want.y, -360f, PanelY + 60f);
                plugPos += (want - plugPos) * (1f - Mathf.Exp(-9f * dt));
                for (int i = 0; i < Ports.Length; i++)
                    if (Inside(p, PortCentre(i), Ports[i].half + new Vector2(14f, 14f))) t = i;
                if (t != refused) refused = -1;   // left the port that refused it: it may try again
                else t = -1;
            }
            else if (state == State.Seating)
            {
                seatT += dt;
                plugPos = Vector2.Lerp(seatFrom, SeatPos, Mathf.SmoothStep(0f, 1f, seatT / SeatTime));
                if (seatT >= SeatTime) { state = State.In; inAt = Time.unscaledTime; line.text = "Connected."; Sfx.Cue("plug_insert", 0.95f); }
            }

            // the dwell: short slips forgiven, a click does it at once
            if (t >= 0 && t == hot) { dwell += dt; offTarget = 0f; }
            else if (t >= 0) { hot = t; dwell = 0f; offTarget = 0f; }   // a new target
            else if (hot >= 0 && (offTarget += dt) > Grace) { hot = -1; dwell = 0f; }
            if (click && t >= 0) { hot = t; dwell = 99f; }
            if (hot >= 0 && dwell >= (hot == PlugTarget ? PickDwell : PortDwell)) Use(hot);

            if (shakeT >= 0f) { shakeT += dt; if (shakeT > ShakeTime) shakeT = -1f; }
            Draw();
        }

        void Use(int t)
        {
            hot = -1; dwell = 0f;
            if (t == PlugTarget) { state = State.Held; line.text = "Now the port it fits."; Sfx.Cue("cable_handle", 0.8f, 1f, 0.05f); }
            else if (t == Serial) { state = State.Seating; seatT = 0f; seatFrom = plugPos; line.text = ""; }
            else { refused = t; shakeT = 0f; line.text = "It doesn't fit."; Sfx.Cue("plug_bump", 0.85f, 1f, 0.05f); }   // the plug knocks on the wrong port
        }

        static bool Inside(Vector2 p, Vector2 c, Vector2 half) => Mathf.Abs(p.x - c.x) <= half.x && Mathf.Abs(p.y - c.y) <= half.y;

        /// Side room kept free of the panel (canvas units, each side).
        const float FitMargin = 80f;

        /// The whole panel fits the picture (user, 2026-11-14: on the booth's 4:3 CRT the canvas is
        /// 1440 wide at 1080 high and the 1500-wide panel ran off both sides, very close up): the
        /// layout is scaled down to fit the width with a margin, never up (1:1 on 16:9). The line
        /// keeps its type size. Every target scales with it (the tests and the scripted gaze go
        /// through PlugScreen / PortScreen, the pointer through the root's transform).
        float Fit()
        {
            float w = root.rect.width;
            float s = w > 1f ? Mathf.Clamp((w - 2f * FitMargin) / PanelW, 0.4f, 1f) : 1f;
            if (!Mathf.Approximately(root.localScale.x, s))
            {
                root.localScale = new Vector3(s, s, 1f);
                line.rectTransform.localScale = new Vector3(1f / s, 1f / s, 1f);
                line.rectTransform.sizeDelta = new Vector2(1400f * s, 44f);
            }
            return s;
        }

        void Draw()
        {
            float fit = Fit();
            float shake = shakeT >= 0f ? Mathf.Sin(shakeT * 70f) * 9f * (1f - shakeT / ShakeTime) : 0f;
            var at = plugPos + new Vector2(shake, 0f);
            plug.rectTransform.anchoredPosition = at;
            // the cable: from the plug's strain relief down off the bottom of the screen
            var from = at - new Vector2(0f, PlugH * 0.42f);
            var to = new Vector2(at.x * 0.4f, -Mathf.Max(root.rect.height, 1080f) * 0.5f / fit - 100f);   // past the picture's bottom, however it's scaled
            var d = to - from;
            cable.rectTransform.anchoredPosition = from;
            cable.rectTransform.sizeDelta = new Vector2(26f, d.magnitude);
            cable.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.x, -d.y) * Mathf.Rad2Deg);
            // what can be used glows: the plug lying there pulses; the port or plug the eye is on
            // brightens with the dwell
            if (hot >= 0 || state == State.Lying)
            {
                var c = hot == PlugTarget || (hot < 0 && state == State.Lying) ? at : PortCentre(hot);
                var half = hot >= 0 && hot != PlugTarget ? Ports[hot].half : new Vector2(PlugW / 2f, PlugH / 2f);
                glow.rectTransform.anchoredPosition = c;
                glow.rectTransform.sizeDelta = (half + new Vector2(30f, 30f)) * 2f;
                float pulse = 0.25f + 0.15f * Mathf.Sin(Time.unscaledTime * 4f);
                glow.color = new Color(Amber.r, Amber.g, Amber.b, hot >= 0 ? 0.35f + 0.55f * Dwell01 : pulse);
                glow.enabled = true;
            }
            else glow.enabled = false;
        }

        /// A soft rounded ring (stretched to a target's size).
        static Texture2D GlowTex()
        {
            if (glowTex) return glowTex;
            const int N = 128;
            glowTex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "cable_glow", hideFlags = HideFlags.DontSave };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float u = Mathf.Abs((x + 0.5f) / N * 2f - 1f), v = Mathf.Abs((y + 0.5f) / N * 2f - 1f);
                    float d = Mathf.Max(u, v);   // a square ring, soft both sides
                    float a = Mathf.Exp(-Mathf.Pow((d - 0.8f) / 0.09f, 2f));
                    px[y * N + x] = new Color32(255, 255, 255, (byte)(255 * a));
                }
            glowTex.SetPixels32(px); glowTex.Apply();
            return glowTex;
        }

        /// The cable: grey, rounded across, a highlight along it.
        static Texture2D CableTex()
        {
            if (cableTex) return cableTex;
            const int N = 32;
            cableTex = new Texture2D(N, 4, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "cable", hideFlags = HideFlags.DontSave };
            var px = new Color32[N * 4];
            for (int x = 0; x < N; x++)
            {
                float u = (x + 0.5f) / N * 2f - 1f;
                float a = Mathf.Clamp01((1f - Mathf.Abs(u)) * 6f);
                float shade = 0.42f + 0.3f * Mathf.Exp(-Mathf.Pow((u + 0.35f) / 0.2f, 2f)) - 0.18f * Mathf.Abs(u);
                byte g = (byte)(255 * Mathf.Clamp01(shade));
                for (int y = 0; y < 4; y++) px[y * N + x] = new Color32(g, g, (byte)(g * 0.97f), (byte)(255 * a));
            }
            cableTex.SetPixels32(px); cableTex.Apply();
            return cableTex;
        }
    }
}
