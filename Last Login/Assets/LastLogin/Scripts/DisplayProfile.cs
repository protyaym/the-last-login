using System;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace LastLogin
{
    /// Ways to show the game (user, 2026-11-11 / 13):
    ///  * Standard -- the working setup, the primary one: the screen as it is (1920 x 1080 here),
    ///    the grade as built.
    ///  * CRT -- the exhibition's Samsung CRT on the 4070 PC: 1024 x 768 (4:3), less saturation
    ///    (user: "decreased saturation for CRT"), and the view a little wider, so the 4:3 picture
    ///    keeps more of the walk's 16:9 framings (vertical field of view 68 -> about 73).
    ///  * CRT size -- a preview of the booth on a bigger monitor (user, 2026-11-13: "I want to see
    ///    the problem myself first"): the CRT profile, and the picture shrunk to the booth CRT's
    ///    real size, `crtSizeCm` (measured: 32 x 24 cm), centred. Everything is as small as a
    ///    visitor will see it, and the eye tracker maps onto the smaller picture (TobiiGaze follows
    ///    the picture wherever it is). The monitor's real size comes from Windows (its EDID), or
    ///    from `monitorWidthCm` if set. In the editor the Game view is set to a fixed resolution
    ///    of that many pixels and zoomed to 1:1; in a player the window is.
    ///
    /// Which one: `-crt`, `-crtsize` or `-standard` on the command line wins; else the operator's
    /// choice (F8 cycles Auto -> CRT -> CRT size -> Standard, remembered in PlayerPrefs); else
    /// Auto: CRT when the picture is 4:3 or narrower (a CRT on the PC, or a 1024 x 768 Game view in
    /// the editor), Standard otherwise. Forced CRT in a player build also sets the resolution (a
    /// full-screen window at 1024 x 768); in the editor set the Game view to 1024 x 768 yourself.
    /// The gaze needs nothing: TobiiGaze maps onto whatever the picture is (redo Tobii's display
    /// setup and calibration on the CRT itself). Starts itself, like TobiiGaze.
    [DefaultExecutionOrder(-950)]
    public class DisplayProfile : MonoBehaviour
    {
        public enum Kind { Standard, Crt }
        // (the order is what PlayerPrefs keeps: CrtSize came last)
        public enum Choice { Auto, Crt, Standard, CrtSize }

        public static DisplayProfile Instance { get; private set; }
        /// The profile in use now.
        public static Kind Current { get; private set; }
        /// How it was chosen (the operator's F8, remembered; the command line wins over it).
        public static Choice Chosen { get; private set; }
        /// CRT size: the picture's size in this monitor's pixels, and how it was worked out.
        public static Vector2Int CrtSizePixels { get; private set; }
        public static string CrtSizeNote { get; private set; } = "";

        [Header("CRT")]
        public Vector2Int crtResolution = new Vector2Int(1024, 768);
        [Tooltip("Saturation added to the grade's (+18), -100..100; the CRT's own colour runs strong")]
        public float crtSaturation = -30f;
        [Tooltip("How much of the 16:9 view's width a 4:3 picture keeps: 0 the same height (sides cropped), 1 the same width (a taller view, things smaller)")]
        [Range(0f, 1f)] public float crtWiden = 0.3f;
        [Tooltip("Pictures this narrow or narrower count as the CRT under Auto (4:3 = 1.333). Tight: a docked Game view a little narrower than 16:9 must not get the CRT's view and colour")]
        public float autoAspect = 1.34f;

        [Header("CRT size preview (F8)")]
        [Tooltip("The booth CRT's visible picture, cm (measured 2026-11-13: about 32 x 24, 15 inch)")]
        public Vector2 crtSizeCm = new Vector2(32f, 24f);
        [Tooltip("This monitor's visible width in cm; 0 asks Windows. (HP V27i G5, 27 inch: 59.8)")]
        public float monitorWidthCm = 0f;

        const float BaseFov = 68f, WideAspect = 16f / 9f;
        const string PrefKey = "LastLogin.Display";
        static Choice forced = Choice.Auto;   // from the command line
        Volume volume;
        ColorAdjustments adjust;
        float noteUntil;
        Kind applied = (Kind)(-1);
        float appliedAspect;
        bool sizePending;      // CRT size: enter on the next frame (the picture isn't known in Awake)
        int movePending = -1;  // player: frames until the resized window is centred

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            if (Instance != null) return;
            forced = Choice.Auto;
            foreach (var a in Environment.GetCommandLineArgs())
            {
                if (a == "-crt") forced = Choice.Crt;
                else if (a == "-crtsize") forced = Choice.CrtSize;
                else if (a == "-standard") forced = Choice.Standard;
            }
            var go = new GameObject("Display profile");
            DontDestroyOnLoad(go);
            go.AddComponent<DisplayProfile>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            Chosen = forced != Choice.Auto ? forced : (Choice)Mathf.Clamp(PlayerPrefs.GetInt(PrefKey, 0), 0, 3);
            SceneManager.sceneLoaded += OnLoaded;
            if (Chosen == Choice.Crt) SetCrtResolution();
            else if (Chosen == Choice.CrtSize) sizePending = true;
        }

        void OnDestroy()
        {
            if (Instance != this) return;
            SceneManager.sceneLoaded -= OnLoaded;
#if UNITY_EDITOR
            EditorCrtSize.Leave();   // leaving play mode: the Game view as it was
#endif
            Instance = null;
        }

        void OnLoaded(Scene s, LoadSceneMode m) => applied = (Kind)(-1);   // a new camera: set it again

        /// The operator's F8, by code (tests, tools): this choice, now (not remembered).
        public static void Choose(Choice c)
        {
            var p = Instance;
            if (p == null) return;
            if (Chosen == Choice.CrtSize && c != Choice.CrtSize) p.LeaveCrtSize();
            Chosen = c;
            if (c == Choice.CrtSize) p.sizePending = true;
            p.applied = (Kind)(-1);
        }

        static Choice Next(Choice c) => c == Choice.Auto ? Choice.Crt : c == Choice.Crt ? Choice.CrtSize : c == Choice.CrtSize ? Choice.Standard : Choice.Auto;

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.f8Key.wasPressedThisFrame && DevPause.Allowed)   // (the developer's, user 2026-12-03)
            {
                // the operator: Auto -> CRT -> CRT size -> Standard -> Auto, remembered
                var was = Chosen;
                Chosen = Next(Chosen);
                PlayerPrefs.SetInt(PrefKey, (int)Chosen); PlayerPrefs.Save();
                if (was == Choice.CrtSize) LeaveCrtSize();
                if (Chosen == Choice.Crt) SetCrtResolution();
                else if (Chosen == Choice.CrtSize) sizePending = true;
                else if (Chosen == Choice.Standard) SetNativeResolution();
                noteUntil = Time.unscaledTime + (Chosen == Choice.CrtSize ? 6f : 3f);
                applied = (Kind)(-1);
            }
            if (sizePending) { sizePending = false; EnterCrtSize(); }
            if (Chosen == Choice.CrtSize) KeepCrtSize();

            float aspect = Screen.height > 0 ? Screen.width / (float)Screen.height : WideAspect;
            var want = Chosen == Choice.Crt || Chosen == Choice.CrtSize ? Kind.Crt : Chosen == Choice.Standard ? Kind.Standard
                     : aspect <= autoAspect ? Kind.Crt : Kind.Standard;
            if (want != applied || Mathf.Abs(aspect - appliedAspect) > 0.01f) Apply(want, aspect);
            else if (want == Kind.Crt) Grade(true);   // the inspector's numbers, live
        }

        void Apply(Kind k, float aspect)
        {
            if (k != Current || applied == (Kind)(-1)) Debug.Log($"[Display] {k} profile ({Chosen}; picture {Screen.width}x{Screen.height})");
            Current = k; applied = k; appliedAspect = aspect;
            Grade(k == Kind.Crt);
            var cam = Camera.main;
            if (cam) cam.fieldOfView = Fov(k, aspect);
        }

        /// The player camera's vertical field of view: 68 as built; on the CRT, a 4:3 (or any
        /// narrower than 16:9) picture is widened by crtWiden toward the 16:9 view's width.
        public float Fov(Kind k, float aspect)
        {
            if (k != Kind.Crt || aspect >= WideAspect) return BaseFov;
            float keepWidth = 2f * Mathf.Atan(Mathf.Tan(BaseFov * 0.5f * Mathf.Deg2Rad) * WideAspect / aspect) * Mathf.Rad2Deg;
            return Mathf.Lerp(BaseFov, keepWidth, crtWiden);
        }

        /// The CRT's saturation: a global volume over the scene's grade (its saturation plus
        /// crtSaturation; the rest of the grade untouched). Off for Standard.
        void Grade(bool crt)
        {
            if (!volume)
            {
                var go = new GameObject("CRT grade");
                go.transform.SetParent(transform, false);
                volume = go.AddComponent<Volume>();
                volume.isGlobal = true;
                volume.priority = 100f;
                volume.profile = ScriptableObject.CreateInstance<VolumeProfile>();
                adjust = volume.profile.Add<ColorAdjustments>(true);
            }
            volume.weight = crt ? 1f : 0f;
            adjust.saturation.Override(Mathf.Clamp(SceneSaturation() + crtSaturation, -100f, 100f));
        }

        /// The scene's own grade saturation (Style's PostProcessing volume: +18).
        float SceneSaturation()
        {
            foreach (var v in FindObjectsByType<Volume>(FindObjectsSortMode.None))
                if (v != volume && v.sharedProfile && v.sharedProfile.TryGet<ColorAdjustments>(out var ca) && ca.saturation.overrideState)
                    return ca.saturation.value;
            return 0f;
        }

        void SetCrtResolution()
        {
            if (Application.isEditor) return;   // the Game view's size is the editor's
            Screen.SetResolution(crtResolution.x, crtResolution.y, FullScreenMode.FullScreenWindow);
        }

        void SetNativeResolution()
        {
            if (Application.isEditor) return;
            var d = Screen.mainWindowDisplayInfo;
            if (d.width > 0) Screen.SetResolution(d.width, d.height, FullScreenMode.FullScreenWindow);
        }

        // ------------------------------------------------------------------ CRT size preview

        /// The picture to the booth CRT's size: its centimetres in this monitor's pixels.
        void EnterCrtSize()
        {
            float mmPerPx;
            string how;
            if (!MonitorScale(out mmPerPx, out how)) { mmPerPx = 597.7f / 1920f; how = "assumed a 27-inch 1920-wide monitor"; }
            int w = Mathf.RoundToInt(crtSizeCm.x * 10f / mmPerPx), h = Mathf.RoundToInt(crtSizeCm.y * 10f / mmPerPx);
            CrtSizePixels = new Vector2Int(w, h);
            CrtSizeNote = $"{crtSizeCm.x:0.#} x {crtSizeCm.y:0.#} cm = {w} x {h} px on this monitor ({how}, {mmPerPx:0.000} mm a pixel)";
            Debug.Log("[Display] CRT size: " + CrtSizeNote);
#if UNITY_EDITOR
            EditorCrtSize.Enter(w, h);
#else
            Screen.SetResolution(w, h, FullScreenMode.Windowed);
            movePending = 3;   // centre it once the resize has landed
#endif
        }

        void KeepCrtSize()
        {
#if UNITY_EDITOR
            EditorCrtSize.Keep(CrtSizePixels);
#else
            if (movePending > 0 && --movePending == 0)
            {
                var d = Screen.mainWindowDisplayInfo;
                Screen.MoveMainWindowTo(d, new Vector2Int(Mathf.Max(0, (d.width - CrtSizePixels.x) / 2), Mathf.Max(0, (d.height - CrtSizePixels.y) / 2)));
            }
#endif
        }

        void LeaveCrtSize()
        {
#if UNITY_EDITOR
            EditorCrtSize.Leave();
#endif
        }

        /// This monitor's millimetres a pixel: `monitorWidthCm` if set, else what Windows says of
        /// the monitor the picture is on (its physical width over its width in pixels).
        bool MonitorScale(out float mmPerPx, out string how)
        {
            mmPerPx = 0f; how = "";
            if (!TobiiGaze.PictureOnDesktop(out _, out var mon) || mon.width < 100f) return false;
            if (monitorWidthCm > 0f) { mmPerPx = monitorWidthCm * 10f / mon.width; how = "monitor width set to " + monitorWidthCm + " cm"; return true; }
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            try
            {
                var hm = MonitorFromPoint(new POINT { x = (int)mon.center.x, y = (int)mon.center.y }, 2);
                var info = new MONITORINFOEX { cbSize = Marshal.SizeOf<MONITORINFOEX>() };
                if (!GetMonitorInfoW(hm, ref info)) return false;
                var dc = CreateDCW(info.szDevice, info.szDevice, null, IntPtr.Zero);
                if (dc == IntPtr.Zero) return false;
                int mm = GetDeviceCaps(dc, 4), px = GetDeviceCaps(dc, 118);   // HORZSIZE, DESKTOPHORZRES
                DeleteDC(dc);
                if (px <= 0) px = Mathf.RoundToInt(mon.width);
                if (mm < 200 || mm > 2000) return false;   // no size from the monitor (or a projector)
                mmPerPx = mm / (float)px;
                how = $"Windows: {mm} mm across {px} px";
                return true;
            }
            catch (Exception) { return false; }
#else
            return false;
#endif
        }

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        [StructLayout(LayoutKind.Sequential)] struct POINT { public int x, y; }
        [StructLayout(LayoutKind.Sequential)] struct RECT { public int left, top, right, bottom; }
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct MONITORINFOEX { public int cbSize; public RECT rcMonitor, rcWork; public uint dwFlags; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string szDevice; }
        [DllImport("user32")] static extern IntPtr MonitorFromPoint(POINT pt, uint flags);
        [DllImport("user32", CharSet = CharSet.Unicode)] static extern bool GetMonitorInfoW(IntPtr monitor, ref MONITORINFOEX info);
        [DllImport("gdi32", CharSet = CharSet.Unicode)] static extern IntPtr CreateDCW(string driver, string device, string output, IntPtr init);
        [DllImport("gdi32")] static extern int GetDeviceCaps(IntPtr dc, int index);
        [DllImport("gdi32")] static extern bool DeleteDC(IntPtr dc);
#endif

#if UNITY_EDITOR
        /// The Game view at the CRT's size: a fixed resolution of that many pixels ("Booth CRT"),
        /// zoomed until the picture on the screen is that many device pixels wide (1:1), centred by
        /// the Game view itself. Its size and zoom before are put back on leaving. By the editor's
        /// internals (reflection; their names checked in 6000.6).
        static class EditorCrtSize
        {
            const System.Reflection.BindingFlags Any = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static |
                                                      System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
            static Type gvType, sizesType, groupType, sizeType, sizeKind;
            static bool active, warned;
            static int prevIndex = -1, fixes, enteredAt;
            static float prevZoom = -1f;
            static string label = "";

            static bool Types()
            {
                if (gvType != null) return true;
                var asm = typeof(UnityEditor.EditorWindow).Assembly;
                gvType = asm.GetType("UnityEditor.GameView");
                sizesType = asm.GetType("UnityEditor.GameViewSizes");
                groupType = asm.GetType("UnityEditor.GameViewSizeGroup");
                sizeType = asm.GetType("UnityEditor.GameViewSize");
                sizeKind = asm.GetType("UnityEditor.GameViewSizeType");
                return gvType != null && sizesType != null && groupType != null && sizeType != null && sizeKind != null;
            }

            static UnityEditor.EditorWindow View()
            {
                var main = typeof(UnityEditor.EditorWindow).Assembly.GetType("UnityEditor.PlayModeView")?.GetMethod("GetMainPlayModeView", Any);
                var w = main?.Invoke(null, null) as UnityEditor.EditorWindow;
                if (w != null && gvType.IsInstanceOfType(w)) return w;
                var all = Resources.FindObjectsOfTypeAll(gvType);
                return all.Length > 0 ? all[0] as UnityEditor.EditorWindow : null;
            }

            static object Group()
            {
                var sizes = typeof(UnityEditor.ScriptableSingleton<>).MakeGenericType(sizesType).GetProperty("instance", Any).GetValue(null);
                var kind = sizesType.GetProperty("currentGroupType", Any).GetValue(sizes);
                return sizesType.GetMethod("GetGroup", Any).Invoke(sizes, new[] { kind });
            }

            static float Zoom(UnityEditor.EditorWindow gv) => ((Vector2)gvType.GetProperty("zoomAreaScale", Any).GetValue(gv)).x;
            static void SnapZoom(UnityEditor.EditorWindow gv, float z) => gvType.GetMethod("SnapZoom", Any).Invoke(gv, new object[] { z });

            public static void Enter(int w, int h)
            {
                try
                {
                    if (!Types()) { Debug.LogWarning("[Display] CRT size: this editor's Game view is not as expected; set the Game view to " + w + " x " + h + " yourself"); return; }
                    var gv = View();
                    if (gv == null) return;
                    var group = Group();
                    label = $"Booth CRT ({w}x{h})";
                    // the size, once: found by its name, else added to the Game view's list
                    int n = (int)groupType.GetMethod("GetTotalCount", Any).Invoke(group, null), index = -1;
                    for (int i = 0; i < n && index < 0; i++)
                    {
                        var s = groupType.GetMethod("GetGameViewSize", Any).Invoke(group, new object[] { i });
                        if ((string)sizeType.GetProperty("baseText", Any)?.GetValue(s) == label) index = i;
                    }
                    if (index < 0)
                    {
                        var size = Activator.CreateInstance(sizeType, Enum.ToObject(sizeKind, 1), w, h, label);   // FixedResolution
                        groupType.GetMethod("AddCustomSize", Any).Invoke(group, new[] { size });
                        index = (int)groupType.GetMethod("GetTotalCount", Any).Invoke(group, null) - 1;
                    }
                    if (!active)
                    {
                        prevIndex = (int)gvType.GetProperty("selectedSizeIndex", Any).GetValue(gv);
                        prevZoom = Zoom(gv);
                    }
                    gvType.GetMethod("SizeSelectionCallback", Any).Invoke(gv, new object[] { index, null });
                    active = true; warned = false; fixes = 0; enteredAt = Time.frameCount;
                    // a Game view smaller than the picture can't show it whole at 1:1
                    float ppp = UnityEditor.EditorGUIUtility.pixelsPerPoint;
                    if (gv.position.width * ppp < w || gv.position.height * ppp < h + 40)
                        Debug.LogWarning($"[Display] CRT size: the Game view ({gv.position.width * ppp:0} x {gv.position.height * ppp:0} px) is smaller than the picture ({w} x {h}); maximise it (Shift+Space)");
                }
                catch (Exception e) { Debug.LogWarning("[Display] CRT size: could not set the Game view (" + e.Message + "); set it to " + w + " x " + h + " yourself"); }
            }

            /// Each frame: the zoom that makes the picture that many device pixels wide.
            public static void Keep(Vector2Int px)
            {
                if (!active || px.x <= 0) return;
                try
                {
                    var gv = View();
                    if (gv == null || Time.frameCount < enteredAt + 2) return;   // the size hasn't landed yet
                    if (!TobiiGaze.PictureOnDesktop(out var pic, out _) || pic.width < 10f) return;
                    float ratio = px.x / pic.width;
                    if (Mathf.Abs(ratio - 1f) < 0.004f) return;
                    if (++fixes > 30)
                    {
                        if (!warned) { warned = true; Debug.LogWarning($"[Display] CRT size: the Game view won't zoom to 1:1 (the picture is {pic.width:0} px wide, wanted {px.x}); make the Game view bigger"); }
                        return;
                    }
                    SnapZoom(gv, Zoom(gv) * ratio);
                }
                catch (Exception) { }
            }

            public static void Leave()
            {
                if (!active) return;
                active = false;
                try
                {
                    var gv = View();
                    if (gv == null || prevIndex < 0) return;
                    gvType.GetMethod("SizeSelectionCallback", Any).Invoke(gv, new object[] { prevIndex, null });
                    if (prevZoom > 0f) SnapZoom(gv, prevZoom);
                }
                catch (Exception) { }
            }
        }
#endif

        /// One line for the developer's help box.
        public static string Describe() => $"Display: {Current} ({Chosen})   F8 Auto / CRT / CRT size / Standard"
            + (Chosen == Choice.CrtSize ? "\n" + CrtSizeNote : "");

        void OnGUI()
        {
            if (Time.unscaledTime > noteUntil) return;
            GUI.depth = -900;
            float k = Screen.height / 1080f;
            if (Chosen == Choice.CrtSize) k = Mathf.Max(k, 0.9f);   // readable on the small picture
            var st = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(26 * k), alignment = TextAnchor.UpperCenter, fontStyle = FontStyle.Bold, wordWrap = true };
            string text = Chosen == Choice.CrtSize
                ? $"Display: CRT size\n{crtSizeCm.x:0.#} x {crtSizeCm.y:0.#} cm, as in the booth: a ruler across the picture should read {crtSizeCm.x:0.#} cm"
                : $"Display: {Chosen}  ({Current}, {Screen.width} x {Screen.height})";
            GuiText.Shadowed(new Rect(20 * k, 24 * k, Screen.width - 40 * k, 160 * k), text, st, new Color(1f, 0.85f, 0.62f), new Color(0, 0, 0, 0.8f));
        }
    }
}
