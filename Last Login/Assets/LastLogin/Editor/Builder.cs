using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace LastLogin.Build
{
    /// Builds Assets/LastLogin/Scenes/SatoHouse.unity from nothing: materials, the imported
    /// exterior, the interior, props, lights and the player. Menu: The Last Login > Build.
    /// Batch: Unity -batchmode -executeMethod LastLogin.Build.Builder.BuildAll -quit
    public static class Builder
    {
        public const string ScenePath = "Assets/LastLogin/Scenes/SatoHouse.unity";
        public const string GenDir = "Assets/LastLogin/Generated";
        const string MeshAsset = GenDir + "/Meshes.asset";
        static Object meshContainer;
        static int meshCount;

        [MenuItem("The Last Login/Build House Scene")]
        public static void BuildMenu() { BuildScene(); Snapshots(); }

        [MenuItem("The Last Login/Take Snapshots")]
        public static void SnapMenu() { EditorSceneManager.OpenScene(ScenePath); Snapshots(); }

        public static void BuildAll()
        {
            try { BuildScene(); Snapshots(); }
            catch (System.Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        /// Used when launching the editor: -executeMethod LastLogin.Build.Builder.OpenScene
        public static void OpenScene() => EditorSceneManager.OpenScene(ScenePath);

        /// A macOS player, for reviewing the guided walk as played (TourCapture saves its frames):
        /// open -g -n Builds/Mac/TheLastLogin.app --args -tourCapture "$PWD/Snapshots/tour_play"
        ///   -screen-width 1600 -screen-height 900 -screen-fullscreen 0
        public static void BuildMacPlayer() => BuildPlayer("Builds/Mac/TheLastLogin.app", BuildTarget.StandaloneOSX);

        /// A Windows player (same review harness):
        /// Builds\Windows\TheLastLogin.exe -tourCapture "%CD%\Snapshots\tour_play"
        ///   -screen-width 1600 -screen-height 900 -screen-fullscreen 0
        [MenuItem("The Last Login/Build Windows Player")]
        public static void BuildWindowsPlayer() => BuildPlayer("Builds/Windows/TheLastLogin.exe", BuildTarget.StandaloneWindows64);

        static void BuildPlayer(string path, BuildTarget target)
        {
            // the booth (eye calibration, 2026-11-14): runs on while Tobii's own calibration window has
            // the focus; borderless full screen at the monitor's resolution; Alt+Enter to a window and back
            PlayerSettings.runInBackground = true;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultIsNativeResolution = true;
            PlayerSettings.allowFullscreenSwitch = true;
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = path,
                target = target,
                options = BuildOptions.None,
            });
            if (r.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            {
                Debug.LogError($"[Build] player build {r.summary.result}: {r.summary.totalErrors} errors");
                EditorApplication.Exit(1);
            }
        }

        [MenuItem("The Last Login/Two Routes/Build Scene + Route B Snapshots")]
        public static void BuildRoutesMenu() { BuildScene(); RouteSnapshots(); }

        /// Batch: -executeMethod LastLogin.Build.Builder.BuildRoutes (the scene + Route B's shots;
        /// BuildAll takes every house view and Chapter 1's shots as well).
        public static void BuildRoutes()
        {
            try { BuildScene(); RouteSnapshots(); }
            catch (System.Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        /// Route B: its beats from the player's eye (the basement door open from the top of the
        /// stairs on), the choice toward each way, close-ups of the four finds, each in the item
        /// viewer, the inventory. Edit-mode only state, undone afterwards. -> Snapshots/routeb_*.png
        public static void RouteSnapshots()
        {
            var door = GameObject.Find("Basement door")?.GetComponent<Door>();
            float d0 = door ? door.open : 0f;
            float eyeHeight = Object.FindAnyObjectByType<PlayerController>().eyeHeight;
            foreach (var s in GuidedTour.RouteBShots)
            {
                int beat = s.name[2] - '0';   // b_<beat>_...
                if (door) door.SetOpen(beat >= 3 ? 1f : d0);
                var eye = s.feet + Vector3.up * eyeHeight;
                var dir = Quaternion.Euler(-s.pitchUp, s.yaw, 0f) * Vector3.forward;
                Snap.Shot("routeb_" + s.name, eye, eye + dir, 68f);
            }
            if (door) door.SetOpen(d0);
            var breath = GuidedTour.RouteBShots[0].feet + Vector3.up * eyeHeight;
            Snap.Shot("route_choice_A_stairs", breath, new Vector3(-0.6f, 2.3f, 1.2f), 68f);
            Snap.Shot("route_choice_B_hall", breath, new Vector3(0.70f, 1.5f, 0.0f), 68f);
            // the stair rail's end at the upper floor's edge (user, 2026-11-13: it ran into the fascia)
            Snap.Shot("x_stair_rail_end_hall", new Vector3(0.55f, 1.95f, 2.5f), new Vector3(-0.06f, 2.75f, 0.8f), 68f);
            Snap.Shot("x_stair_rail_end_climb", new Vector3(-0.62f, 2.45f, 1.45f), new Vector3(-0.06f, 3.05f, 0.4f), 68f);
            var secrets = new[] { "Secret_RensNote", "Secret_DadStatement", "Secret_RepairLog", "Workshop_NullModemCable" };
            foreach (var n in secrets)
            {
                var go = GameObject.Find(n);
                if (!go) { Debug.LogWarning("[Snap] missing " + n); continue; }
                var c = go.GetComponent<Collider>().bounds.center;
                var from = n == "Workshop_NullModemCable" ? c + new Vector3(0.25f, 0.45f, 0.5f)
                         : n == "Secret_RepairLog" ? c + new Vector3(0.12f, 0.5f, 0.32f)
                         : n == "Secret_RensNote" ? c + new Vector3(-0.15f, -0.08f, -0.55f)
                         : c + new Vector3(0.18f, -0.05f, 0.6f);
                Snap.Shot("routeb_close_" + n, from, c, 45f);
            }
            // the cab from behind (user, 2026-11-12: its tail glow washed the back of the car red)
            Snap.Shot("x_cab_rear", new Vector3(-10.5f, 1.3f, 14.9f), new Vector3(-3.4f, 0.75f, 16.35f), 50f, rain: true);
            Snap.Shot("x_cab_rear_close", new Vector3(-7.2f, 1.2f, 15.6f), new Vector3(-3.5f, 0.7f, 16.35f), 40f, rain: true);
            // the lawn from the sidewalk (denser grass, user 2026-11-11), Ren's Doctor Who poster
            Snap.Shot("x_lawn", new Vector3(-2.5f, 1.3f, 14.4f), new Vector3(1.5f, 0.2f, 7.5f), 68f);
            var who = GameObject.Find("Poster Doctor Who");
            if (who) Snap.Shot("x_poster_doctorwho", who.transform.position + new Vector3(1.6f, -0.3f, -0.35f), who.transform.position + new Vector3(0f, -0.15f, 0f), 60f);
            // Ren's calendar, July 1992 frozen on the 13th (user, 2026-11-14): close, and from his desk
            var cal = GameObject.Find("Hint_CalendarJuly1992");
            if (cal)
            {
                Snap.Shot("x_calendar_ren", cal.transform.position + new Vector3(0.75f, 0.02f, -0.12f), cal.transform.position, 45f);
                Snap.Shot("x_calendar_ren_desk", new Vector3(-2.40f, Interior.UF + 1.3f, -0.80f), cal.transform.position + new Vector3(0f, -0.1f, -0.3f), 68f);
            }
            // Dad's note in the hall (the route is chosen by reading it): from her spot at the hall
            // table (the photo's task), and close
            var dadNote = GameObject.Find("Secret_DadNote");
            if (dadNote)
            {
                var c = dadNote.GetComponent<Collider>().bounds.center;
                var tableEye = new Vector3(0.45f, 0.645f + eyeHeight, 2.6f);
                Snap.Shot("route_dad_note_table", tableEye, tableEye + Quaternion.Euler(17.8f, 139.6f, 0f) * Vector3.forward, 68f);
                Snap.Shot("route_dad_note_close", c + new Vector3(-0.32f, 0.38f, 0.02f), c, 40f);
            }
            var inv = Object.FindAnyObjectByType<Inventory>();
            // the title: START, then the two routes after it
            var title = Object.FindAnyObjectByType<StartScreen>();
            if (title && inv)
            {
                var street = (new Vector3(0f, 1.3f, 12.6f), new Vector3(0f, 2f, 0f));
                title.Preview(false);
                Snap.Shot("ui_title_start", street.Item1, street.Item2, 68f, ui: inv);
                title.Preview(true);
                Snap.Shot("ui_title_routes", street.Item1, street.Item2, 68f, ui: inv);
                title.EndPreview();
            }
            var view = (new Vector3(-2.45f, -1.85f + eyeHeight, -0.55f), new Vector3(-2.6f, -1.0f, -2.0f));
            if (inv)
            {
                foreach (var n in secrets)
                {
                    var p = GameObject.Find(n)?.GetComponent<Pickup>();
                    if (!p) continue;
                    inv.PickUp(p);
                    if (p.inspect3D) InspectStage.RenderNow(25f);   // (Dad's cable: itself in 3D, as Ren's headset)
                    Snap.Shot("routeb_viewer_" + n, view.Item1, view.Item2, 68f, ui: inv);
                    if (p.inspect3D) { InspectStage.RenderNow(150f); Snap.Shot("routeb_viewer_" + n + "_turned", view.Item1, view.Item2, 68f, ui: inv); }
                    inv.Primary();
                }
                var note = dadNote ? dadNote.GetComponent<Pickup>() : null;
                if (note)
                {
                    var tableEye = new Vector3(0.45f, 0.645f + eyeHeight, 2.6f);
                    inv.PickUp(note);
                    Snap.Shot("route_dad_note_viewer", tableEye, tableEye + Quaternion.Euler(17.8f, 139.6f, 0f) * Vector3.forward, 68f, ui: inv);
                    inv.Primary();
                    // the two ways that come up once it's read (GuidedTour.AskRoute), the second rested on
                    inv.ShowChoice(GuidedTour.ChoiceHeading, GuidedTour.ChoiceRen.button, GuidedTour.ChoiceRen.line, GuidedTour.ChoicePicture("ren"), GuidedTour.ChoiceRenTime,
                        GuidedTour.ChoiceBasement.button, GuidedTour.ChoiceBasement.line, GuidedTour.ChoicePicture("basement"), GuidedTour.ChoiceBasementTime, null);

                    Snap.Shot("route_dad_note_choice", tableEye, tableEye + Quaternion.Euler(17.8f, 139.6f, 0f) * Vector3.forward, 68f, ui: inv);
                    inv.PreviewHover(1, 0.55f);
                    Snap.Shot("route_dad_note_choice_hover", tableEye, tableEye + Quaternion.Euler(17.8f, 139.6f, 0f) * Vector3.forward, 68f, ui: inv);
                    inv.Choose(0);
                }
                foreach (var p in inv.items.ToArray()) p.gameObject.SetActive(true);
                inv.items.Clear();
                inv.DestroyUI();
            }
        }

        public static void SnapOnly()
        {
            try { EditorSceneManager.OpenScene(ScenePath); Snapshots(); }
            catch (System.Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        public static void BuildScene()
        {
            AssetDatabase.Refresh();
            MatLib.Reset();
            ConfigureProject();
            if (AssetDatabase.IsValidFolder(GenDir)) AssetDatabase.DeleteAsset(GenDir);
            Directory.CreateDirectory(GenDir);
            AssetDatabase.Refresh();
            meshContainer = null; meshCount = 0;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("SatoHouse").transform;

            Exterior(root);
            Env.Build(root);
            Interior.Build(root);
            Furnish.Build(root);
            Chapter1.Build(root);   // the torch, the fuse box, the house key (before Style: Painterly materials)
            Lighting.Build(root);
            Furnish.RouteBLights(root);   // Route B: Dad's work lamp, the light from the basement
            Style.Build(root);
            Sheens.Build();   // the white streak across every takeable thing
            Player.Build(root);
            Style.UnshadowDesk();   // after the player: its torch

            AssetDatabase.SaveAssets();
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            BakeProbes(root);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log($"[Build] scene saved, {meshCount} meshes");
        }

        /// One box-projected reflection probe per room, baked with the house lights on, so
        /// chrome, mirrors, glass and polished floors reflect their own room.
        static void BakeProbes(Transform root)
        {
            var g = Group("Reflection probes", root);
            foreach (var z in Interior.Zones)
            {
                var b = z.boxes[0];
                foreach (var x in z.boxes) b.Encapsulate(x);
                var go = new GameObject("Probe " + z.name);
                go.transform.SetParent(g, false);
                // capture from the room's spawn (open floor): the box centre can land inside
                // furniture -- the bathroom's sat on the shower curtain and its mirror went black
                go.transform.position = new Vector3(z.spawn.x, b.min.y + 1.4f, z.spawn.z);
                var p = go.AddComponent<ReflectionProbe>();
                p.mode = ReflectionProbeMode.Baked;
                p.boxProjection = true;
                p.size = b.size + new Vector3(0.1f, 0.1f, 0.1f);
                p.center = b.center - go.transform.position;
                p.resolution = 128;
                p.hdr = true;
                p.blendDistance = 0.3f;
                string path = $"{GenDir}/Probe_{z.name.Replace("'", "").Replace(" ", "_").Replace("&", "and")}.exr";
                if (!Lightmapping.BakeReflectionProbe(p, path)) { Debug.LogWarning("probe bake failed: " + z.name); continue; }
                // A Baked probe keeps its cubemap only in lighting data (made by a full lightmap
                // bake), so a reopened scene had none and every mirror showed the night sky.
                // Custom mode references the saved cubemap from the scene itself.
                AssetDatabase.ImportAsset(path);
                if (AssetImporter.GetAtPath(path) is TextureImporter ti && ti.textureShape != TextureImporterShape.TextureCube)
                {
                    ti.textureShape = TextureImporterShape.TextureCube;
                    ti.SaveAndReimport();
                }
                var cube = AssetDatabase.LoadAssetAtPath<Cubemap>(path);
                if (cube) { p.mode = ReflectionProbeMode.Custom; p.customBakedTexture = cube; }
                else Debug.LogWarning("probe cubemap not found: " + path);
            }
        }

        static void ConfigureProject()
        {
            var rp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
            if (rp != null)
            {
                GraphicsSettings.defaultRenderPipeline = rp;
                for (int i = 0; i < QualitySettings.names.Length; i++)
                {
                    QualitySettings.SetQualityLevel(i, false);
                    QualitySettings.renderPipeline = rp;
                }
                rp.supportsHDR = true;
                // no MSAA: the brush-stroke filter repaints every edge anyway, and a full-screen
                // pass before transparents needs a single-sample colour buffer (SMAA stays)
                rp.msaaSampleCount = 1;
                rp.shadowDistance = 45f;
                rp.shadowCascadeCount = 4;
                var so = new SerializedObject(rp);
                void Set(string p, int v) { var sp = so.FindProperty(p); if (sp != null) sp.intValue = v; else Debug.LogWarning("no URP prop " + p); }
                void SetB(string p, bool v) { var sp = so.FindProperty(p); if (sp != null) sp.boolValue = v; else Debug.LogWarning("no URP prop " + p); }
                Set("m_MainLightShadowmapResolution", 4096);
                Set("m_AdditionalLightsShadowmapResolution", 4096);
                SetB("m_AdditionalLightShadowsSupported", true);
                SetB("m_SoftShadowsSupported", true);
                Set("m_AdditionalLightsPerObjectLimit", 8);
                Set("m_AdditionalLightsShadowResolutionTierLow", 256);
                Set("m_AdditionalLightsShadowResolutionTierMedium", 512);
                Set("m_AdditionalLightsShadowResolutionTierHigh", 1024);
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(rp);
                Style.ConfigurePipeline(rp);
            }
            PlayerSettings.productName = "The Last Login";
            PlayerSettings.colorSpace = ColorSpace.Linear;
        }

        // ------------------------------------------------------------------ helpers

        public static void SaveMesh(Mesh mesh)
        {
            meshCount++;
            if (meshContainer == null)
            {
                AssetDatabase.CreateAsset(mesh, MeshAsset);
                meshContainer = mesh;
            }
            else AssetDatabase.AddObjectToAsset(mesh, meshContainer);
        }

        /// A static GameObject from a mesh builder. collide: MeshCollider on it.
        public static GameObject Obj(MB mb, string name, Transform parent, bool collide = false, bool shadows = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            if (mb.Empty) return go;
            var mesh = mb.ToMesh(name, out var mats);
            SaveMesh(mesh);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = mats;
            mr.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            if (collide) go.AddComponent<MeshCollider>().sharedMesh = mesh;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic);
            return go;
        }

        public static Transform Group(string name, Transform parent)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        // ------------------------------------------------------------------ exterior

        static void Exterior(Transform root)
        {
            var r = HouseImport.Load(Path.GetFullPath(Path.Combine(Application.dataPath, "..")));
            Debug.Log($"[Build] exterior parts: {string.Join(", ", r.parts.Keys)}; windows: {r.windows}; door-leaf, flag and window-board triangles removed: {r.removed}; inside-room triangles culled: {r.culled}; rear-roof triangles clipped at the dormer: {r.clipped}");
            // single-sided: HouseImport adds an inward-facing copy of every pane (a culled-off
            // pane is lit with its outward normal from inside and looked darker than outside)
            var glass = MatLib.Glass("glass_window", new Color(0.55f, 0.62f, 0.66f, 0.16f), 0.95f, false);
            var mats = new Dictionary<HouseImport.Part, Material>
            {
                { HouseImport.Part.Siding, MatLib.Get("ext_siding") },
                { HouseImport.Part.Shingles, MatLib.Get("ext_shingles") },
                { HouseImport.Part.Trim, MatLib.Get("ext_trim") },
                { HouseImport.Part.Porch, MatLib.Get("ext_porch") },
                { HouseImport.Part.Foundation, MatLib.Get("ext_concrete") },
                { HouseImport.Part.Brick, MatLib.Get("ext_brick") },
                { HouseImport.Part.GarageDoor, MatLib.Tint("ext_trim", new Color(0.93f, 0.92f, 0.88f), "garage") },
                { HouseImport.Part.Props, MatLib.Tint("ext_trim", new Color(0.28f, 0.36f, 0.30f), "greenpaint") },
                { HouseImport.Part.Glass, glass },
            };
            var mesh = HouseImport.ToMesh(r, mats, out var used);
            SaveMesh(mesh);
            var go = new GameObject("Exterior (American House.obj)");
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = used;
            // collider without the glass (you can't walk through closed windows, but the
            // interior lining already stops you; glass only matters outside)
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ReflectionProbeStatic);
        }

        // ------------------------------------------------------------------ snapshots

        public static readonly List<(string name, Vector3 pos, Vector3 look, float fov)> Views = new List<(string, Vector3, Vector3, float)>
        {
            ("ext_front", new Vector3(-4f, 1.7f, 17f), new Vector3(-1.5f, 2.6f, 0f), 60f),
            ("ext_front_wide", new Vector3(3f, 3.0f, 24f), new Vector3(2f, 2.5f, 0f), 60f),
            ("ext_rear", new Vector3(-6f, 2.0f, -14f), new Vector3(-1f, 2.5f, -2f), 60f),
            ("ext_porch", new Vector3(1.8f, 1.6f, 7.5f), new Vector3(0f, 1.8f, 3.3f), 60f),
        };

        public static void Snapshots()
        {
            SetDay(false);
            foreach (var v in Views) Snap.Shot(v.name, v.pos, v.look, v.fov, rain: true);
            // indoor views without rain: edit-mode Simulate ignores the roof, so it fell indoors
            foreach (var v in Interior.Views) Snap.Shot(v.name, v.pos, v.look, v.fov);
            foreach (var v in Extra) Snap.Shot(v.name, v.pos, v.look, v.fov, rain: v.name == "x_front_door_out" || v.name.StartsWith("x_street"));
            TourShots();
            SetDay(true);
            foreach (var v in Views) Snap.Shot(v.name + "_day", v.pos, v.look, v.fov);
            SetDay(false);
            UiShots();
        }

        /// Chapter 1's scene shots (GuidedTour.Shots) from the player's eye, with the doors as they
        /// stand at that beat: the front door open once inside, Ren's door ajar (its light
        /// leaking) until the doorway beat. Edit-mode only state, undone afterwards.
        static void TourShots()
        {
            var front = GameObject.Find("Front door")?.GetComponent<Door>();
            var ren = GameObject.Find("Ren's door")?.GetComponent<Door>();
            var spill = Object.FindAnyObjectByType<DoorSpill>();
            var lights = Object.FindAnyObjectByType<HouseLights>();
            float eyeHeight = Object.FindAnyObjectByType<PlayerController>().eyeHeight;
            float f0 = front ? front.open : 0f, r0 = ren ? ren.open : 0f;
            var inv = Object.FindAnyObjectByType<Inventory>();
            var tour = Object.FindAnyObjectByType<GuidedTour>();
            foreach (var s in GuidedTour.Shots)
            {
                int beat = s.name[5] - '0';   // tour_<beat>_...
                // open from the key on; it drifts shut behind her once she is in the hall
                if (front) front.SetOpen(beat < 3 ? f0 : s.name == "tour_3_torch_on" ? 1f : 0.35f);   // then left ajar
                if (ren) ren.SetOpen(beat >= 6 ? 1f : r0);
                if (spill) foreach (var r in spill.parts) if (r) r.enabled = beat < 6;   // DoorSpill fades it at runtime
                var eye = s.feet + Vector3.up * eyeHeight;
                var dir = Quaternion.Euler(-s.pitchUp, s.yaw, 0f) * Vector3.forward;
                // the power is off until the fuse box (beats 1-3); in the hall, the torch is on
                if (lights) lights.SetLights(beat >= 4);
                Light torch = null;
                if (beat == 3)
                {
                    torch = new GameObject("SnapTorch").AddComponent<Light>();
                    torch.type = LightType.Spot; torch.spotAngle = 62f; torch.innerSpotAngle = 30f;
                    torch.range = 14f; torch.intensity = 3.2f; torch.color = new Color(1f, 0.93f, 0.8f); torch.shadows = LightShadows.Soft;
                    torch.transform.SetPositionAndRotation(eye + Quaternion.Euler(0, s.yaw, 0) * new Vector3(0.18f, -0.2f, 0.1f), Quaternion.LookRotation(dir));
                }
                // her bag, swung round in front of her, its flap up (P25a)
                var bagS = Object.FindAnyObjectByType<ChiroBag>(FindObjectsInactive.Include);
                bool bagShot = s.name == "tour_0a_bag" && bagS;
                Vector3 bagWas = default; Quaternion bagTurnWas = default; uint bagMask = 0;
                if (bagShot)
                {
                    bagWas = bagS.transform.position; bagTurnWas = bagS.transform.rotation;
                    GuidedTour.CarriedPose(s.feet, s.yaw, 1f, 0f, out var bp0, out var br0);
                    bagS.gameObject.SetActive(true);
                    bagS.transform.SetPositionAndRotation(bp0, br0);
                    bagS.SetFlap(1f);
                    if (bagS.strap) bagS.strap.SetActive(false);
                    foreach (var mr in bagS.GetComponentsInChildren<Renderer>()) { bagMask = mr.renderingLayerMask; mr.renderingLayerMask |= 2u; }
                }
                var cabDoor = Object.FindAnyObjectByType<TaxiCab>();
                if (cabDoor) cabDoor.SetDoor(s.name == "tour_0_taxi" ? 1f : 0f);
                // the newspaper cutting held up in her hands (the opening)
                bool held = s.name == "tour_0b_cutting" && inv && tour && tour.cutting;
                if (held) inv.Hold(tour.cutting, 1f, 2.6f);
                if (held)
                    foreach (var (fold, shot) in new[] { (0.24f, "ui_cutting_fold_1"), (0.34f, "ui_cutting_fold_2"), (0.62f, "ui_cutting_fold_3"), (0.88f, "ui_cutting_fold_4") })
                    {
                        inv.HoldFold(tour.cutting, tour.cuttingBack, fold, 2.6f);
                        Snap.Shot(shot, eye, eye + dir, 68f, rain: true, ui: inv);
                        inv.Hold(tour.cutting, 1f, 2.6f);
                    }
                Snap.Shot(s.name, eye, eye + dir, 68f, rain: beat <= 2, ui: held ? inv : null);
                if (bagShot)
                {
                    bagS.SetFlap(0f);
                    if (bagS.strap) bagS.strap.SetActive(true);
                    foreach (var mr in bagS.GetComponentsInChildren<Renderer>()) mr.renderingLayerMask = bagMask;
                    bagS.transform.SetPositionAndRotation(bagWas, bagTurnWas);
                    bagS.gameObject.SetActive(false);
                }
                if (held) inv.Hold(null, 0f, 0f);
                if (torch) Object.DestroyImmediate(torch.gameObject);
            }
            if (lights) lights.SetLights(true);
            if (front) front.SetOpen(f0);
            if (ren) ren.SetOpen(r0);
            if (spill) foreach (var r in spill.parts) if (r) r.enabled = true;
        }

        /// Ren's note, picked up and kept: the note on the bezel, the viewer with "Keep", and the
        /// icon in the inventory tray. Edit-mode only state, undone afterwards.
        static void UiShots()
        {
            var inv = Object.FindAnyObjectByType<Inventory>();
            var note = GameObject.Find("Hint_StickyNote")?.GetComponent<Pickup>();
            if (inv == null || note == null) { Debug.LogWarning("[Snap] no inventory or note: no UI shots"); return; }
            var desk = (new Vector3(-3.143f, 4.85f, -0.627f), new Vector3(-4.240f, 3.957f, -0.413f));   // the pose of the bug report
            // close-up framed on the note itself, from the room side and a little to the left
            var np = note.transform.position;
            Snap.Shot("ui_note_on_monitor", np + new Vector3(0.62f, 0.12f, -0.28f), np + new Vector3(0f, -0.02f, -0.08f), 45f);
            inv.PickUp(note);
            Snap.Shot("ui_note_viewer", desk.Item1, desk.Item2, 68f, ui: inv);
            inv.PreviewHover(0, 0.6f);   // resting on KEEP, 60 % of the dwell
            Snap.Shot("ui_note_viewer_hover", desk.Item1, desk.Item2, 68f, ui: inv);
            inv.PreviewHover(-1, 0f);
            inv.Primary();
            Snap.Shot("ui_inventory", desk.Item1, desk.Item2, 68f, ui: inv);
            inv.items.Clear();
            note.gameObject.SetActive(true);
            // Ren's headset in the viewer: itself in 3D, turning (InspectStage) -- its boards, then round
            var helmet = GameObject.Find("Clue_Headset")?.GetComponent<Pickup>();
            if (helmet)
            {
                inv.PickUp(helmet);
                InspectStage.RenderNow(0f);
                Snap.Shot("ui_headset_3d", desk.Item1, desk.Item2, 68f, ui: inv);
                InspectStage.RenderNow(130f);
                Snap.Shot("ui_headset_3d_turned", desk.Item1, desk.Item2, 68f, ui: inv);
                inv.PutBack();
                helmet.needsLookAway = false;
            }
            // Chapter 1: the torch in the viewer, and the fuse box's task, over the hall
            var hall = (new Vector3(0.257f, 1.925f, 2.318f), new Vector3(-1.25f, 2.15f, 2.66f));
            Pickup torchItem = null;
            foreach (var p in Object.FindObjectsByType<Pickup>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (p.id == "torch") torchItem = p;
            if (torchItem)
            {
                inv.Add(torchItem);
                Snap.Shot("ui_tray_torch", hall.Item1, hall.Item2, 68f, ui: inv);
                inv.Review(torchItem);
                Snap.Shot("ui_torch_viewer", hall.Item1, hall.Item2, 68f, ui: inv);
                inv.Primary();
                inv.items.Clear();
            }
            // the player's pause menu
            var pause = Object.FindAnyObjectByType<PauseMenu>();
            if (pause)
            {
                pause.Preview(true);
                Snap.Shot("ui_pause", hall.Item1, hall.Item2, 68f, ui: inv);
                pause.Preview(false);
            }
            Pickup bookItem = null;
            foreach (var p in Object.FindObjectsByType<Pickup>(FindObjectsSortMode.None)) if (p.id == "cream_book") bookItem = p;
            if (bookItem)
            {
                var bp = bookItem.GetComponent<Collider>().bounds.center;
                Snap.Shot("ui_book_on_shelf", bp + new Vector3(0.85f, 0.05f, 0.12f), bp, 45f);
                // the accent, as the walk shows it: the book from the user's spot, the note on the monitor
                {
                    var eyeA = new Vector3(-2.665f, 4.53f, -0.649f);
                    var snapCam = new GameObject("AccentCam").AddComponent<Camera>();
                    snapCam.transform.position = eyeA;
                    snapCam.transform.rotation = Quaternion.LookRotation(bp - eyeA);
                    Accent.Preview("cream_book", snapCam);
                    Snap.Shot("x_accent_book", eyeA, bp, 68f);
                    var noteAt = new Vector3(-4f, 4.05f, -0.1f);
                    snapCam.transform.rotation = Quaternion.LookRotation(noteAt - eyeA);
                    Accent.Preview("ren_note", snapCam);
                    Snap.Shot("x_accent_note", eyeA, noteAt, 68f);
                    Accent.Preview(null, null);
                    Object.DestroyImmediate(snapCam.gameObject);
                }
                inv.PickUp(bookItem);
                Snap.Shot("ui_book_viewer", desk.Item1, desk.Item2, 68f, ui: inv);
                inv.PutBack();
                bookItem.needsLookAway = false;
            }
            // the sheen on the takeable things round Ren's desk (the user's pose of the request),
            // the streaks a third and two thirds of the way across; then the two clues' viewers
            var sheenEye = new Vector3(-2.518f, 4.530f, -0.998f);
            var sheenLook = sheenEye + new Vector3(-0.977f, -0.161f, 0.142f);
            Sheen.PreviewAll(0.35f);
            Snap.Shot("ui_sheen_desk", sheenEye, sheenLook, 68f);
            Sheen.PreviewAll(0.65f);
            Snap.Shot("ui_sheen_desk_b", sheenEye, sheenLook, 68f);
            Sheen.PreviewAll(-1f);
            foreach (var p in Object.FindObjectsByType<Pickup>(FindObjectsSortMode.None))
            {
                if (p.id != "headset" && p.id != "headset_drawing") continue;
                inv.PickUp(p);
                Snap.Shot($"ui_{p.id}_viewer", desk.Item1, desk.Item2, 68f, ui: inv);
                inv.PutBack();
                p.needsLookAway = false;
            }
            // the family photo in her hands, from the user's pose by the hall table: the dusty
            // glass, a little of it wiped with the question, the gaze resting on Ren
            Pickup photoItem = null;
            foreach (var p in Object.FindObjectsByType<Pickup>(FindObjectsSortMode.None)) if (p.id == "family_photo") photoItem = p;
            if (photoItem && photoItem.TryGetComponent<FramedPhoto>(out var framed))
            {
                var table = (new Vector3(0.45f, 1.945f, 2.6f), new Vector3(1.157f, 1.553f, 2.227f));
                inv.PickUp(photoItem);
                Snap.Shot("ui_photo_dusty", table.Item1, table.Item2, 68f, ui: inv);
                inv.Photo.Preview(0.42f, true, -1, 0f);
                Snap.Shot("ui_photo_question", table.Item1, table.Item2, 68f, ui: inv);
                inv.Photo.Preview(0f, true, inv.Photo.AnswerIndex, 0.6f);
                Snap.Shot("ui_photo_point_out", table.Item1, table.Item2, 68f, ui: inv);
                inv.Photo.PreviewAnswered();   // Ren pointed out: only he in focus
                Snap.Shot("ui_photo_ren", table.Item1, table.Item2, 68f, ui: inv);
                inv.PutBack();
                photoItem.needsLookAway = false;
                framed.ResetPhoto();
            }
            // the end of the chapter from Ren's chair: his PC booting under the lights, then in the
            // dark (the power failed) only the CRT, DOORWAY's prompt and Ren's question
            var term = Object.FindAnyObjectByType<Terminal>();
            var houseLights = Object.FindAnyObjectByType<HouseLights>();
            var chairT = GameObject.Find("Ren's desk chair")?.transform;
            if (term && houseLights && chairT)
            {
                var (cp, cr) = (chairT.position, chairT.rotation);
                chairT.SetPositionAndRotation(new Vector3(-3.24f, cp.y, 0.03f), Quaternion.Euler(0f, -90f, 0f));
                var seatEye = new Vector3(-3.24f, cp.y + 0.03f + Object.FindAnyObjectByType<PlayerController>().seatedEye, 0.03f);
                term.Preview("BIOS V1.02  (C) 1990", "", "MEMORY TEST   640K OK", "EXTENDED     3072K OK", "DRIVE C:   120 MB", "", "C:\\>DOORWAY", "LOADING DOORWAY...");
                Snap.Shot("x_ren_boot", seatEye, term.ScreenCentre, 68f);
                houseLights.SetLights(false); houseLights.blackout = true; houseLights.Apply();
                term.OnlyLight();
                term.Preview("DOORWAY  V2.0", "(C) 1992  R. SATO", "", "CHANNELS   14", "LINK       OPEN", "", "REN: Who is this?");
                Snap.Shot("x_ren_cli", seatEye, term.ScreenCentre, 68f);
                Snap.Shot("x_ren_cli_room", seatEye + new Vector3(0.9f, 0.3f, -0.4f), term.ScreenCentre, 75f);
                // she answers, leaning in (half the distance: the screen twice as big), mid-talk and at its end
                var leanEye = Vector3.Lerp(seatEye, term.ScreenCentre, 0.5f);
                term.PreviewTalk(6);
                Snap.Shot("x_ren_talk", leanEye, term.ScreenCentre, 68f);
                term.PreviewGlitch(Terminal.SurgeAfter);
                Snap.Shot("x_ren_glitch", leanEye, term.ScreenCentre, 68f);
                term.PreviewTalk(Terminal.Talk.Length);
                Snap.Shot("x_ren_talk_end", leanEye, term.ScreenCentre, 68f);
                // the end: Ren's files -- the choice (resting on Copy), copying, copied
                term.PreviewGui(0, 0f, 0.55f);
                Snap.Shot("x_ren_choice", leanEye, term.ScreenCentre, 68f);
                term.PreviewGui(1, 0.35f, -1f);
                Snap.Shot("x_ren_copying", leanEye, term.ScreenCentre, 68f);
                term.PreviewGui(2, 1f, -1f);
                Snap.Shot("x_ren_copied", leanEye, term.ScreenCentre, 68f);
                term.EndPreview();
                // the end: her bag by the desk, her laptop on it plugged into his PC (from his chair)
                var bagC = Object.FindAnyObjectByType<ChiroBag>(FindObjectsInactive.Include);
                var lapC = Object.FindAnyObjectByType<ChiroLaptop>(FindObjectsInactive.Include);
                if (bagC && lapC)
                {
                    bagC.gameObject.SetActive(true); lapC.gameObject.SetActive(true); lapC.SetLid(1f);
                    // in the dark: her torch, from her right hand at the thing she looks at
                    Light Torch(Vector3 at)
                    {
                        var l = new GameObject("SnapTorch").AddComponent<Light>();
                        l.type = LightType.Spot; l.spotAngle = 62f; l.innerSpotAngle = 30f; l.range = 14f; l.intensity = 3.2f;
                        l.color = new Color(1f, 0.93f, 0.8f); l.shadows = LightShadows.Soft;
                        DeskLayer.Lights(l);
                        var from = seatEye + new Vector3(0f, -0.2f, 0.15f);
                        l.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from));
                        return l;
                    }
                    var bagAt = bagC.transform.position + Vector3.up * 0.15f;
                    var torchC = Torch(bagAt);
                    Snap.Shot("x_ren_bag", seatEye, bagAt, 68f);
                    Object.DestroyImmediate(torchC.gameObject);
                    if (lapC.cable) lapC.cable.SetActive(true);
                    var lapAt = lapC.transform.position + new Vector3(-0.1f, 0.05f, -0.05f);
                    torchC = Torch(lapAt);
                    Snap.Shot("x_ren_laptop", seatEye, lapAt, 68f);
                    Object.DestroyImmediate(torchC.gameObject);
                    // the last line: Ren on her laptop, leaned in to it
                    if (lapC.display)
                    {
                        lapC.display.Preview("C:\\>DIR REN", "", " REN        <DIR>", " 1 DIR, 14 FILES", "", "REN: I am here Chiro,", "     always with you");
                        if (lapC.display.glow) lapC.display.glow.enabled = true;
                        var lcdAt = lapC.display.Middle;
                        var leanLap = Vector3.Lerp(seatEye, lcdAt, 0.5f);
                        Snap.Shot("x_ren_laptop_message", leanLap, lcdAt, 68f);   // the torch off: its screen's own light
                        if (lapC.display.glow) lapC.display.glow.enabled = false;
                        lapC.display.EndPreview();
                    }
                    if (lapC.cable) lapC.cable.SetActive(false);
                    var invC = Object.FindAnyObjectByType<Inventory>();
                    if (invC)
                    {
                        invC.ShowCable("Connect the laptop", lapC.panelArt, lapC.plugArt, null);
                        Snap.Shot("ui_cable_panel", seatEye, lapC.transform.position, 68f, ui: invC);
                        invC.PutBack();
                    }
                    bagC.gameObject.SetActive(false); lapC.gameObject.SetActive(false);
                }
                term.RestoreLight();
                houseLights.SetLights(true);
                chairT.SetPositionAndRotation(cp, cr);
            }
            inv.ShowPuzzle("Fuse Box", null);
            Snap.Shot("ui_fuse_puzzle", hall.Item1, hall.Item2, 68f, ui: inv);
            inv.Fuses.Preview(false, 0, 0, 0.6f);    // resting on the loose fuse, 60 % of the dwell
            Snap.Shot("ui_fuse_puzzle_fuse", hall.Item1, hall.Item2, 68f, ui: inv);
            inv.Fuses.Preview(true, 2, 12, 0.6f);    // the fuse in, two rooms on, resting on the third lever
            Snap.Shot("ui_fuse_puzzle_levers", hall.Item1, hall.Item2, 68f, ui: inv);
            inv.Fuses.Preview(false, 0, -1, 0f);
            inv.PutBack();   // closed unsolved (the last lever would restore the power)
            inv.DestroyUI();
        }

        public static readonly List<(string name, Vector3 pos, Vector3 look, float fov)> Extra = new List<(string, Vector3, Vector3, float)>
        {
            ("x_cab_driver", new Vector3(-0.6f, 1.5f, 18.9f), new Vector3(-1.44f, 1.0f, 16.73f), 50f),
            ("x_cab_driver_front", new Vector3(2.6f, 1.6f, 17.6f), new Vector3(-1.4f, 1.0f, 16.6f), 45f),
            ("x_street_across", new Vector3(-3.75f, 1.36f, 13.55f), new Vector3(6f, 2.6f, 34f), 68f),
            ("x_street_left", new Vector3(0f, 1.34f, 12.6f), new Vector3(-30f, 2.2f, 5f), 68f),
            ("x_street_right", new Vector3(0f, 1.34f, 12.6f), new Vector3(30f, 2.2f, 5f), 68f),
            ("x_street_along", new Vector3(-24f, 1.5f, 19.3f), new Vector3(30f, 2f, 19.3f), 60f),
            ("x_yard_back", new Vector3(-6f, 1.4f, -11f), new Vector3(20f, 3f, -33f), 70f),
            ("x_ren_placard", new Vector3(-0.4f, 4.5f, -1.0f), new Vector3(-1.27f, 4.65f, -1.01f), 50f),
            ("x_ren_crt_side", new Vector3(-3.25f, 4.45f, -0.55f), new Vector3(-4.0f, 4.1f, 0.02f), 55f),
            ("x_ren_desk_close", new Vector3(-3.05f, 4.4f, 0.55f), new Vector3(-3.85f, 3.98f, 0.05f), 60f),
            ("x_ren_mouse", new Vector3(-3.3f, 4.25f, -0.42f), new Vector3(-3.75f, 3.97f, -0.32f), 50f),
            ("x_ren_crt_back", new Vector3(-3.72f, 4.42f, -0.72f), new Vector3(-4.05f, 4.12f, 0.03f), 50f),
            ("x_hall_table", new Vector3(0.4f, 2.05f, 1.1f), new Vector3(1.4f, 1.45f, 2.4f), 60f),
            ("x_fuse_box", new Vector3(0.45f, 2.05f, 2.55f), new Vector3(-1.25f, 2.15f, 2.66f), 55f),
            ("x_torch_on_floor", new Vector3(0.1f, 1.6f, 3.9f), new Vector3(-0.3f, 0.66f, 2.95f), 50f),
            ("x_stairs_top", new Vector3(-0.5f, 4.8f, -1.2f), new Vector3(-0.5f, 2.2f, 2.3f), 70f),
            ("x_ren_wide", new Vector3(-1.25f, 4.85f, -0.9f), new Vector3(-3.6f, 3.9f, 0.4f), 80f),
            ("x_ren_bed", new Vector3(-1.4f, 4.7f, -0.3f), new Vector3(-2.6f, 3.6f, -2.6f), 75f),
            ("x_ren_desk_close", new Vector3(-3.2f, 4.35f, 0.25f), new Vector3(-4.1f, 4.1f, 0.0f), 60f),
            ("x_dining", new Vector3(-1.5f, 2.2f, 0.6f), new Vector3(-3.0f, 1.1f, -1.3f), 70f),
            ("x_den_tv", new Vector3(3.4f, 2.1f, 2.4f), new Vector3(2.25f, 1.0f, -0.2f), 70f),
            ("x_kitchen_counter", new Vector3(1.6f, 2.1f, -1.2f), new Vector3(3.2f, 1.3f, -3.3f), 70f),
            ("x_kitchen_fridge", new Vector3(2.6f, 2.1f, -2.4f), new Vector3(1.5f, 1.4f, -0.6f), 70f),
            ("x_workbench", new Vector3(-2.2f, -0.2f, 1.6f), new Vector3(-2.8f, -0.9f, 3.3f), 70f),
            ("x_workshop_shelves", new Vector3(-2.2f, -0.25f, 0.6f), new Vector3(-4.1f, -0.9f, 1.4f), 75f),
            ("x_laundry", new Vector3(1.2f, -0.25f, 1.6f), new Vector3(4.0f, -1.2f, 0.4f), 75f),
            ("x_bath", new Vector3(0.1f, 4.9f, -1.6f), new Vector3(0.0f, 3.6f, -2.8f), 85f),
            ("x_sidedoor", new Vector3(2.6f, 2.2f, -1.2f), new Vector3(4.3f, 1.4f, -1.2f), 70f),
            ("x_parents", new Vector3(1.0f, 4.85f, -0.8f), new Vector3(2.8f, 3.6f, -2.3f), 80f),
            ("x_front_door_out", new Vector3(-0.01f, 1.65f, 5.19f), new Vector3(-0.12f, 1.69f, 3.26f), 68f),
            ("x_front_door_in", new Vector3(0.45f, 2.05f, 0.9f), new Vector3(0.0f, 1.65f, 3.3f), 70f),
            ("x_front_door_stairs", new Vector3(-0.60f, 2.84f, 2.15f), new Vector3(0.12f, 1.79f, 3.24f), 68f),
            ("x_hall_entry_down", new Vector3(0.38f, 2.28f, 2.19f), new Vector3(-0.01f, 1.12f, 3.06f), 68f),
            ("x_hall_table_down", new Vector3(0.72f, 2.28f, 2.39f), new Vector3(1.30f, 1.74f, 1.78f), 68f),
            ("x_entry_from_door", new Vector3(0.22f, 2.29f, 3.02f), new Vector3(-0.46f, 1.01f, 1.64f), 75f),
            ("x_hall_to_back", new Vector3(0.16f, 2.29f, 3.06f), new Vector3(0.15f, 1.29f, -1.96f), 68f),
            ("x_bath_from_landing", new Vector3(-0.80f, 4.69f, -0.20f), new Vector3(-0.80f, 4.69f, -1.45f), 68f),
            ("x_landing_runner", new Vector3(1.25f, 4.75f, -0.95f), new Vector3(-0.3f, 3.2f, -0.6f), 75f),
            ("x_ren_window", new Vector3(-3.10f, 4.85f, -1.17f), new Vector3(-1.72f, 4.32f, -3.10f), 68f),
            // the clue-search view of Ren's room (player pose, heading 331, pitch -14): desk, cork
            // board, dormer and the armchair corner must all be readable
            ("x_ren_search", new Vector3(-2.593f, 4.85f, -1.604f), new Vector3(-4.240f, 3.978f, 1.361f), 68f),
            ("x_entry_wide", new Vector3(0.9f, 2.3f, 3.0f), new Vector3(-0.4f, 1.2f, 0.6f), 85f),
            // Ren's door ajar from the far end of the landing: the slit, the glow under the door and
            // the cool wedge across the floor (Spill) must read without being a neon prop
            ("x_rens_door_ajar", new Vector3(0.55f, 4.80f, -0.80f), new Vector3(-1.25f, 3.45f, -1.15f), 68f),
        };

        /// Dusk (raining) or day for the snapshots. Same switch as HouseLights, without touching
        /// the fixtures' glow materials (renderer.materials would leak copies in edit mode).
        public static void SetDay(bool day)
        {
            var dusk = GameObject.Find("Dusk sky light")?.GetComponent<Light>();
            var sun = GameObject.Find("Sun")?.GetComponent<Light>();
            if (dusk) dusk.enabled = !day;
            if (sun) sun.enabled = day;
            var mood = Object.FindAnyObjectByType<PainterlyMood>();
            if (mood) mood.Apply(day);
        }
    }
}
