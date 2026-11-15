using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace LastLogin.Build
{
    /// The simulator player, HUD, lighting modes, rain and room zones.
    public static class Player
    {
        public static void Build(Transform root)
        {
            var go = new GameObject("Player");
            go.transform.SetParent(root, false);
            go.transform.position = new Vector3(0.3f, 0.05f, 11.5f);
            go.transform.rotation = Quaternion.Euler(0, 180f, 0);
            var cc = go.AddComponent<CharacterController>();
            cc.radius = 0.24f;   // height and centre from PlayerController.standHeight, below
            cc.stepOffset = 0.32f; cc.slopeLimit = 52f; cc.skinWidth = 0.03f; cc.minMoveDistance = 0f;

            var camGo = new GameObject("Camera");
            camGo.transform.SetParent(go.transform, false);
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.03f; cam.farClipPlane = 300f; cam.fieldOfView = 68f;
            var cd = camGo.AddComponent<UniversalAdditionalCameraData>();
            cd.renderPostProcessing = true;
            cd.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            cd.antialiasingQuality = AntialiasingQuality.High;
            camGo.AddComponent<AudioListener>();

            var fl = new GameObject("Flashlight");
            fl.transform.SetParent(camGo.transform, false);
            fl.transform.localPosition = new Vector3(0.18f, -0.2f, 0.1f);
            var torch = fl.AddComponent<Light>();
            torch.type = LightType.Spot;
            torch.spotAngle = 62f; torch.innerSpotAngle = 30f;   // a wider pool (was 48 / 22)
            torch.range = 14f; torch.intensity = 3.2f;
            torch.color = new Color(1f, 0.93f, 0.8f);
            torch.shadows = LightShadows.Soft;
            torch.enabled = false;
            // held in the right hand; its beam follows the reticle with a little lag
            var aim = fl.AddComponent<TorchAim>();

            var pc = go.AddComponent<PlayerController>();
            pc.cam = camGo.transform;
            aim.player = pc;
            camGo.transform.localPosition = new Vector3(0, pc.eyeHeight, 0);
            cc.height = pc.standHeight; cc.center = new Vector3(0, pc.standHeight * 0.5f, 0);

            var sys = new GameObject("Simulator");
            sys.transform.SetParent(root, false);
            var zones = sys.AddComponent<RoomZones>();
            zones.zones.AddRange(Interior.Zones);
            var lights = sys.AddComponent<HouseLights>();
            lights.fixtures.AddRange(Lighting.Fixtures);
            lights.duskLight = Style.DuskLight;
            lights.sun = Lighting.Sun;
            lights.flashlight = torch;
            lights.mood = Style.Mood;
            var rain = new GameObject("Rain");
            rain.transform.SetParent(sys.transform, false);
            var fx = rain.AddComponent<RainFX>();
            fx.follow = go.transform;
            fx.template = RainFX.MakeTemplate();
            if (fx.template) UnityEditor.AssetDatabase.CreateAsset(fx.template, Builder.GenDir + "/rain_particles.mat");
            lights.rain = rain;
            // the inventory reads the pointer itself (hover, click, dwell): no EventSystem needed
            var inv = sys.AddComponent<Inventory>();
            inv.slotArt = Chapter1.SaveImg("ui_inventory_leather", InventoryArt.Slot());
            inv.poolArt = Chapter1.SaveImg("ui_viewer_pool", InventoryArt.Pool());
            sys.AddComponent<PauseMenu>();
            sys.AddComponent<StartScreen>();   // the title before the chapter
            sys.AddComponent<Voice>();
            var slot = sys.AddComponent<CutsceneSlot>();   // "after_copy": empty, TODO(MANUAL: P26b)
            // Chapter 1: the guided walk from the street to Ren's room (Tab skips it)
            var tour = sys.AddComponent<GuidedTour>();
            tour.player = pc;
            tour.frontDoor = GameObject.Find("Front door")?.GetComponent<Door>();
            tour.renDoor = GameObject.Find("Ren's door")?.GetComponent<Door>();
            tour.lights = lights; tour.inventory = inv;
            tour.torch = Chapter1.Torch; tour.fuseBox = Chapter1.Box;
            tour.cutting = Chapter1.Cutting; tour.cuttingBack = Chapter1.CuttingBack; tour.cab = Chapter1.Cab;
            tour.bag = Chapter1.Bag; tour.laptop = Chapter1.Laptop;
            tour.cutscene = slot;
            if (!tour.cutting || !tour.cab) Debug.LogWarning("[Build] guided tour: the newspaper cutting or the cab missing");
            if (Chapter1.Box) Chapter1.Box.lights = lights;
            if (!tour.torch || !tour.fuseBox) Debug.LogWarning("[Build] guided tour: torch or fuse box missing");
            if (!tour.frontDoor || !tour.renDoor) Debug.LogWarning("[Build] guided tour: front door or Ren's door not found");
            // Route B: its door and finds (GuidedTourRouteB.cs; the route is picked on the title)
            tour.basementDoor = GameObject.Find("Basement door")?.GetComponent<Door>();
            tour.renNoteToDad = GameObject.Find("Secret_RensNote")?.GetComponent<Pickup>();
            tour.dadStatement = GameObject.Find("Secret_DadStatement")?.GetComponent<Pickup>();
            tour.dadLog = GameObject.Find("Secret_RepairLog")?.GetComponent<Pickup>();
            tour.dadCable = GameObject.Find("Workshop_NullModemCable")?.GetComponent<Pickup>();
            if (!tour.basementDoor || !tour.renNoteToDad || !tour.dadStatement || !tour.dadLog || !tour.dadCable) Debug.LogWarning("[Build] Route B: the basement door or a find is missing");
            // review harness: inert unless the player is started with -tourCapture (Builder.BuildMacPlayer)
            var cap = sys.AddComponent<TourCapture>();
            cap.tour = tour; cap.player = pc;
            var hud = sys.AddComponent<SimHUD>();
            hud.player = pc; hud.rooms = zones; hud.lights = lights; hud.tour = tour;
            var stage = sys.AddComponent<StageCoords>();
            stage.player = pc; stage.rooms = zones;
        }
    }
}
