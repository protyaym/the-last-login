using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace LastLogin.Build
{
    /// Chapter 1's story objects (the power is off): the house key and Chiro's torch (she
    /// brought it, knowing the house is dark: both only live in the inventory), the hall's
    /// fuse box, whose little door swings open on the puzzle, and the family photo lying face
    /// down on the hall table (picked up once the lights are back). Also their pictures for the
    /// inventory: a brass key and a red torch on a transparent ground with a soft shadow (the
    /// tray's dark dab shows behind them), drawn here from distance fields -- the same family
    /// of shapes as the reticle -- since the print pipeline needs PIL.
    /// Runs before Lighting / Style, so the props' materials become Painterly like the rest.
    public static class Chapter1
    {
        public static Pickup Torch;
        public static FuseBox Box;
        public static Pickup Photo;
        /// The newspaper cutting she looks at on the street (Generated/ui_newspaper_cutting.png).
        public static Texture2D Cutting, CuttingBack;
        /// The cab that brought her, at the curb (it pulls away as the chapter opens).
        public static Transform Cab;
        /// The chapter's end: her bag by Ren's desk, her laptop out of it onto the desk.
        public static ChiroBag Bag;
        public static ChiroLaptop Laptop;

        static Material M(string n) => MatLib.Get(n);

        public static void Build(Transform root)
        {
            var g = Builder.Group("Chapter 1", root);
            Physics.SyncTransforms();
            var torchArt = SaveArt("ui_item_torch", TorchArt);

            // the house key: no place in the world, it is in Chiro's hand
            // Chiro's torch: she brought it (no place in the world either)
            var torchGo = new GameObject("Item_Torch");
            torchGo.transform.SetParent(g, false);
            Torch = torchGo.AddComponent<Pickup>();
            Torch.id = "torch"; Torch.displayName = "Torch"; Torch.image = torchArt; Torch.canPutBack = false;
            Torch.transcript = "Chiro's torch. She brought it, knowing the house would be dark."; Torch.foundAt = "Chiro's bag";
            torchGo.SetActive(false);

            Box = FuseBoxProp(g);
            Photo = FamilyPhoto();
            Cutting = NewspaperCutting();
            // the front door can be closed behind her once she's in (optional; GuidedTour allows it)
            var frontDoor = GameObject.Find("Front door")?.GetComponent<Door>();
            if (frontDoor)
            {
                var closer = frontDoor.gameObject.AddComponent<DoorCloser>();
                closer.door = frontDoor; closer.label = "Front door"; closer.verb = "Close";
            }
            else Debug.LogWarning("[Chapter1] no Front door");
            Cab = BuildCab(root.Find("Environment") ?? g);   // with the street: lit as the exterior (Style)
            ParkedCars(root.Find("Environment") ?? g);
            BuildLaptopEnd(g);
        }

        // ------------------------------------------------------------------ the end: her laptop

        /// Chapter 1's end at Ren's desk: Chiro's bag on the floor at her left as she sits (she sets it
        /// down there first: GuidedTour.BagAside), her laptop -- built where it ends up, on the papers to the right of his
        /// keyboard (the PC's left), turned to her chair -- and the cable from its back along the
        /// desk to the back of his PC. All hidden until the walk needs them (GuidedTour).
        static void BuildLaptopEnd(Transform g)
        {
            var desk = GameObject.Find("Ren's desk")?.transform;
            if (!desk) { Debug.LogWarning("[Chapter1] no Ren's desk: no laptop ending"); return; }
            Vector3 D(float lx, float ly, float lz) => desk.TransformPoint(new Vector3(lx, ly, lz));
            float floorY = desk.position.y;

            // her bag: a brown leather laptop briefcase standing in front of the desk's end, a little leaned, its front to the chair
            var bagGo = Builder.Obj(Briefcase(), "Chiro's bag", g, false, true);
            GameObjectUtility.SetStaticEditorFlags(bagGo, 0);
            bagGo.transform.SetPositionAndRotation(new Vector3(GuidedTour.BagAside.x, floorY, GuidedTour.BagAside.y), Quaternion.Euler(-5f, GuidedTour.BagAsideYaw, 0f));
            var bagBox = bagGo.AddComponent<BoxCollider>();
            bagBox.center = new Vector3(0f, 0.17f, 0f); bagBox.size = new Vector3(0.46f, 0.36f, 0.16f);
            Bag = bagGo.AddComponent<ChiroBag>();
            Bag.label = "Chiro's bag"; Bag.verb = "Open";
            // the flap, on its own hinge at the top of the pocket
            const float BagH = 0.32f, BagT = 0.11f;
            var flapHinge = new GameObject("Flap").transform;
            flapHinge.SetParent(bagGo.transform, false);
            flapHinge.localPosition = new Vector3(0.02f, BagH * 0.65f, BagT / 2f + 0.03f);
            var flapMb = new MB();
            flapMb.Bevel(new Vector3(0f, -BagH * 0.1f, -0.003f), new Vector3(0.42f * 0.78f, BagH * 0.2f, 0.008f), 0.004f, MatLib.Solid("bag_leather", new Color(0.42f, 0.2f, 0.1f), 0.45f));
            flapMb.Box(new Vector3(0f, -BagH * 0.19f, 0.002f), new Vector3(0.03f, 0.018f, 0.004f), M("mat_brass"));   // its clasp
            var flapMesh = Builder.Obj(flapMb, "Flap leaf", flapHinge, false, true);
            GameObjectUtility.SetStaticEditorFlags(flapMesh, 0);
            Bag.flap = flapHinge;
            // the shoulder strap, slack on the floor once it's set down (on her it's up over her shoulder, out of sight)
            var strapMb = new MB();
            {
                const float sw = 0.42f, h = BagH;
                var strapMat = MatLib.Solid("bag_strap", new Color(0.18f, 0.1f, 0.06f), 0.3f);
                strapMb.Tube(new[] { new Vector3(sw / 2 + 0.008f, h * 0.82f, 0f), new Vector3(sw / 2 + 0.06f, h * 0.35f, 0.04f), new Vector3(sw / 2 + 0.16f, 0.012f, 0.14f),
                                new Vector3(0.05f, 0.01f, 0.26f), new Vector3(-sw / 2 - 0.06f, 0.012f, 0.14f), new Vector3(-sw / 2 - 0.02f, h * 0.4f, 0.02f), new Vector3(-sw / 2 - 0.008f, h * 0.82f, 0f) }, 0.006f, strapMat, 6);
            }
            var strapGo = Builder.Obj(strapMb, "Shoulder strap", bagGo.transform, false, true);
            GameObjectUtility.SetStaticEditorFlags(strapGo, 0);
            Bag.strap = strapGo;
            bagGo.SetActive(false);

            // her laptop: a base and a lid on its hinge (the lid opens once it's on the desk)
            var lapGo = new GameObject("Chiro's laptop");
            lapGo.transform.SetParent(g, false);
            var top = D(-0.42f, 0.74f + 0.008f, 0.12f);   // on the papers
            var toChair = new Vector3(-3.24f, top.y, 0.03f) - top;
            lapGo.transform.SetPositionAndRotation(top, Quaternion.LookRotation(new Vector3(toChair.x, 0f, toChair.z)));
            const float W = 0.3f, Dp = 0.24f;
            var baseGo = Builder.Obj(LaptopBase(W, Dp), "Base", lapGo.transform, false, true);
            GameObjectUtility.SetStaticEditorFlags(baseGo, 0);
            baseGo.transform.localPosition = Vector3.zero; baseGo.transform.localRotation = Quaternion.identity;
            var hinge = new GameObject("Lid hinge").transform;
            hinge.SetParent(lapGo.transform, false);
            hinge.localPosition = new Vector3(0f, 0.044f, -Dp / 2f + 0.01f);
            var lidGo = Builder.Obj(LaptopLid(W, Dp), "Lid", hinge, false, true);
            GameObjectUtility.SetStaticEditorFlags(lidGo, 0);
            lidGo.transform.localPosition = Vector3.zero; lidGo.transform.localRotation = Quaternion.identity;
            // its screen: live text (LaptopScreen), and a little cool light off it once it wakes
            var display = lidGo.AddComponent<LaptopScreen>();
            display.screen = lidGo.GetComponent<MeshRenderer>();
            var lcd = new GameObject("Laptop screen glow").AddComponent<Light>();
            lcd.transform.SetParent(lidGo.transform, false);
            lcd.transform.localPosition = new Vector3(0f, -0.09f, 0.11f);
            lcd.type = LightType.Point; lcd.color = new Color(0.72f, 0.82f, 1f); lcd.intensity = 0.5f; lcd.range = 1.3f; lcd.shadows = LightShadows.None;
            lcd.enabled = false;
            display.glow = lcd;
            var lapBox = lapGo.AddComponent<BoxCollider>();
            lapBox.center = new Vector3(0f, 0.1f, -0.05f); lapBox.size = new Vector3(0.32f, 0.22f, 0.27f);
            Laptop = lapGo.AddComponent<ChiroLaptop>();
            Laptop.label = "Chiro's laptop"; Laptop.verb = "Connect";
            Laptop.lid = hinge;
            Laptop.display = display;
            Laptop.panelArt = SaveImg("ui_laptop_ports", LaptopArt.Panel());
            Laptop.plugArt = SaveImg("ui_laptop_plug", LaptopArt.Plug());

            // the cable: out of its back, down onto the desk, round behind to the back of the PC
            var back = lapGo.transform.TransformPoint(new Vector3(0f, 0.02f, -Dp / 2f - 0.005f));
            var away = -lapGo.transform.forward;
            float deskY = top.y - 0.008f + 0.006f;
            var pts = new List<Vector3>
            {
                back,
                back + away * 0.04f + Vector3.down * 0.012f,
                new Vector3(back.x - 0.05f, deskY, back.z + 0.06f),
                new Vector3(-4.08f, deskY, 0.47f),
                new Vector3(-4.14f, deskY, 0.3f),
                new Vector3(-4.16f, deskY + 0.03f, 0.24f),
                new Vector3(-4.19f, deskY + 0.05f, 0.2f),
            };
            var mb = new MB();
            mb.Tube(pts, 0.0035f, MatLib.Solid("cable_grey", new Color(0.55f, 0.55f, 0.53f), 0.35f), 8);
            var cable = Builder.Obj(mb, "Laptop cable", g, false, true);
            Laptop.cable = cable;
            cable.SetActive(false);
            Laptop.SetLid(1f);
            lapGo.SetActive(false);
        }

        /// A brown leather laptop briefcase standing on its base (front +z): the body, a front
        /// pocket under its flap, a brass zip along the top, two handles, the shoulder strap down
        /// its side and lying on the floor beside it.
        static MB Briefcase()
        {
            var leather = MatLib.Solid("bag_leather", new Color(0.42f, 0.2f, 0.1f), 0.45f);
            var pocket = MatLib.Solid("bag_leather_dark", new Color(0.36f, 0.17f, 0.08f), 0.4f);
            var strap = MatLib.Solid("bag_strap", new Color(0.18f, 0.1f, 0.06f), 0.3f);
            var brass = M("mat_brass");
            const float w = 0.42f, h = 0.32f, t = 0.11f;
            var mb = new MB();
            mb.Bevel(new Vector3(0, h / 2, 0), new Vector3(w, h, t), 0.03f, leather);
            mb.Bevel(new Vector3(0.02f, h * 0.36f, t / 2 + 0.012f), new Vector3(w * 0.78f, h * 0.55f, 0.026f), 0.012f, pocket);
            mb.Box(new Vector3(0.02f, h * 0.6f, t / 2 + 0.0255f), new Vector3(w * 0.7f, h * 0.1f, 0.002f), M("mat_black"));          // the pocket's mouth, under the flap
            mb.Box(new Vector3(0, h + 0.001f, 0), new Vector3(w - 0.05f, 0.004f, 0.014f), brass);                                     // the zip
            mb.Box(new Vector3(w / 2 - 0.05f, h + 0.006f, 0.008f), new Vector3(0.018f, 0.008f, 0.01f), brass);                         // its pull
            foreach (float z in new[] { -0.022f, 0.022f })
                mb.Tube(new[] { new Vector3(-0.09f, h - 0.005f, z), new Vector3(-0.06f, h + 0.07f, z), new Vector3(0.06f, h + 0.07f, z), new Vector3(0.09f, h - 0.005f, z) }, 0.008f, strap, 8);
            foreach (float sx in new[] { -1f, 1f }) mb.Cyl(new Vector3(sx * (w / 2 + 0.006f), h * 0.8f, 0f), 0.012f, 0.03f, brass, 10);   // the strap's clips
            return mb;
        }

        /// The laptop's base: a chunky grey late-90s machine (like the user's reference), its
        /// keyboard, the pointing stick, a row of ports along its back.
        static MB LaptopBase(float w, float d)
        {
            var grey = MatLib.Tint("mat_grey_plastic", new Color(0.78f, 0.78f, 0.76f), "laptop_grey", 0.35f);
            var mb = new MB();
            mb.Bevel(new Vector3(0, 0.022f, 0), new Vector3(w, 0.044f, d), 0.006f, grey);
            mb.Push(new Vector3(0, 0.0445f, 0.01f), Quaternion.Euler(-90, 0, 0));
            Props.FitQuad(mb, M("print_keyboard"), Vector3.zero, new Vector2(w * 0.86f, d * 0.42f));
            mb.Pop();
            mb.Box(new Vector3(0, 0.0448f, d * 0.36f), new Vector3(0.06f, 0.001f, 0.035f), M("mat_black"));   // the palm rest's pad
            for (int i = 0; i < 6; i++) mb.Box(new Vector3(-0.11f + i * 0.04f, 0.02f, -d / 2 - 0.001f), new Vector3(0.022f, 0.01f, 0.002f), M("mat_black"));   // ports
            return mb;
        }

        /// The lid in its hinge's frame, shut (lying over the base along +z); its screen underneath.
        static MB LaptopLid(float w, float d)
        {
            var grey = MatLib.Tint("mat_grey_plastic", new Color(0.78f, 0.78f, 0.76f), "laptop_grey", 0.35f);
            var mb = new MB();
            mb.Bevel(new Vector3(0, 0.009f, d / 2 - 0.01f), new Vector3(w, 0.018f, d - 0.02f), 0.005f, grey);
            mb.Push(new Vector3(0, -0.0006f, d / 2 - 0.01f), Quaternion.Euler(90, 0, 0));
            Props.FitQuad(mb, MatLib.Solid("lcd_off", new Color(0.12f, 0.14f, 0.12f), 0.8f), Vector3.zero, new Vector2(w * 0.74f, d * 0.66f));
            mb.Pop();
            return mb;
        }

        // ------------------------------------------------------------------ the opening

        [Serializable] class CutLayout { public int w, h, bottom; public int[] photo; }

        /// The newspaper cutting (NewspaperArt): Tools/cutting.py's type with Ren's photo
        /// (SourceArt/ren_photo.jpg, the user's picture) printed into it, painted.
        /// The cutting alone (its painting, the column's edit, the highlighter), without a rebuild.
        [UnityEditor.MenuItem("The Last Login/Make Newspaper Cutting")]
        public static void MakeNewspaperCutting() => NewspaperCutting();

        static Texture2D NewspaperCutting()
        {
            const string layoutPng = "SourceArt/newspaper_cutting.png", layoutJson = "SourceArt/newspaper_cutting.json", photoJpg = "SourceArt/ren_photo.jpg";
            foreach (var f in new[] { layoutPng, layoutJson, photoJpg })
                if (!System.IO.File.Exists(f)) { Debug.LogWarning("[Chapter1] " + f + " missing: no newspaper cutting (python Tools/cutting.py)"); return null; }
            var lay = JsonUtility.FromJson<CutLayout>(System.IO.File.ReadAllText(layoutJson));
            var img = NewspaperArt.Cutting(LoadImg(layoutPng), LoadImg(photoJpg), lay.photo, lay.bottom);
            // the column under his photo set again (user, 2026-11-12): his age and the date, the
            // light left on as a pull-quote, the paragraph shorter -- the key facts where the eye goes
            NewspaperEdit.Apply(img);
            CuttingBack = SaveImg("ui_newspaper_back", NewspaperArt.Back(img));
            return SaveImg("ui_newspaper_cutting", img);
        }

        /// A picture file as an Img (row 0 at the bottom, like the art's).
        internal static PaintKit.Img LoadImg(string path)
        {
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            t.LoadImage(System.IO.File.ReadAllBytes(path));
            var px = t.GetPixels32();
            var img = new PaintKit.Img(t.width, t.height, 0, 0);
            for (int k = 0; k < px.Length; k++)
            {
                img.Px[k * 4] = px[k].r / 255f; img.Px[k * 4 + 1] = px[k].g / 255f; img.Px[k * 4 + 2] = px[k].b / 255f; img.Px[k * 4 + 3] = px[k].a / 255f;
            }
            UnityEngine.Object.DestroyImmediate(t);
            return img;
        }

        const string CabDir = "Assets/LastLogin/Models/Peugeot504";

        /// The cab that dropped her off (user: this model, made believable as a taxi): a Peugeot 504
        /// ("Peugeot 504" by 3d_engineer, Sketchfab, CC-BY-4.0; Models/Peugeot504/CREDITS.txt) --
        /// Tools/car_convert.py (Blender) made the FBX, Tools/car_taxi.py repainted its Egyptian
        /// red-and-white livery taxi yellow with a US taxi plate. Here: a material per part, the
        /// windows the house's rain glass, headlights and tail lamps lit, a lit TAXI sign on the roof,
        /// at the house-side curb nose toward +x (traffic keeps right). Its kerb-side rear door
        /// stands open as the chapter opens and shuts behind her (TaxiCab); GuidedTour then drives
        /// it away (its wheels turning), and it's gone.
        static Transform BuildCab(Transform parent)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>($"{CabDir}/peugeot_504.fbx");
            if (!model) { Debug.LogWarning("[Chapter1] no cab model: the box cab"); return BoxCab(parent); }
            var cab = new GameObject("Cab");
            cab.transform.SetParent(parent, false);
            var car = Car(model, cab.transform, "", out var b);
            Debug.Log($"[Chapter1] cab {b.size.x:F2} x {b.size.y:F2} x {b.size.z:F2} m");

            // the roof sign: a lit box, TAXI on its front and back
            float roof = b.max.y;
            var mb = new MB();
            var sign = MatLib.Emissive("cab_sign", Color.white, new Color(2.2f, 1.8f, 0.8f), AssetDatabase.LoadAssetAtPath<Texture2D>($"{CabDir}/cab_sign.png"));
            var signCase = MatLib.Emissive("cab_sign_case", new Color(0.95f, 0.85f, 0.5f), new Color(1.6f, 1.3f, 0.6f));
            mb.Box(new Vector3(0, roof + 0.012f, -0.3f), new Vector3(0.5f, 0.024f, 0.24f), M("mat_black"));
            mb.Box(new Vector3(0, roof + 0.115f, -0.3f), new Vector3(0.6f, 0.18f, 0.2f), signCase);
            Props.FitQuad(mb, sign, new Vector3(0, roof + 0.115f, -0.3f + 0.1015f), new Vector2(0.58f, 0.17f));
            mb.Push(new Vector3(0, roof + 0.115f, -0.3f - 0.1015f), Quaternion.Euler(0, 180, 0));
            Props.FitQuad(mb, sign, Vector3.zero, new Vector2(0.58f, 0.17f));
            mb.Pop();
            Builder.Obj(mb, "Cab roof sign", cab.transform, false, true);

            AddCabLights(cab.transform, b.max.z, b.min.z);
            Driver(cab.transform);
            // the door she got out of, and the sound of it (TaxiCab; a placeholder: Tools/sfx_placeholder.py)
            var taxi = cab.AddComponent<TaxiCab>();
            taxi.car = car.transform;
            taxi.door = car.transform.Find("Door_rear_right");
            taxi.doorClose = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/LastLogin/Audio/taxi_door_close.wav");
            if (!taxi.door) Debug.LogWarning("[Chapter1] the cab model has no Door_rear_right");
            if (!taxi.doorClose) Debug.LogWarning("[Chapter1] no taxi_door_close.wav");
            cab.transform.SetPositionAndRotation(new Vector3(-1.3f, 0f, 16.35f), Quaternion.Euler(0f, 90f, 0f));   // just past the front walk
            foreach (var t in cab.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);   // it drives away
            return cab.transform;
        }

        /// The cab's driver (user): a still, black figure in the driving seat -- no face, no detail,
        /// only the shape of someone at the wheel. On the car's left (a US cab), the front seat; in the
        /// cab's frame (nose +z, wheels on y 0), so it drives off with it.
        static void Driver(Transform cab)
        {
            // fitted to the model's driving seat, measured in a section through the car (cab frame):
            // cushion top y ~0.70, its front edge z ~0.46; the backrest leaning back ~17 deg from
            // z -0.19 at the cushion; the steering wheel's hub z ~0.62, y ~0.93; the headlining ~1.45
            var black = MatLib.Solid("driver_black", new Color(0.1f, 0.085f, 0.09f), 0.05f);   // a dark shape, not a black hole: it sinks into the cab's shade
            var mb = new MB();
            const float X = -0.38f, Lean = 17f;
            var hip = new Vector3(X, 0.77f, -0.08f);
            var back = Quaternion.Euler(-Lean, 0f, 0f);   // up along the backrest
            Vector3 Up(float x, float y, float z) => hip + back * new Vector3(x, y, z);
            // the torso against the backrest, a neck, the head clear of the headlining
            mb.Push(hip, back);
            mb.Bevel(new Vector3(0f, 0.22f, 0f), new Vector3(0.38f, 0.46f, 0.21f), 0.07f, black);
            mb.Cyl(new Vector3(0f, 0.44f, 0.01f), 0.05f, 0.07f, black, 10);
            mb.Sphere(new Vector3(0f, 0.57f, 0.02f), 0.092f, black, 14, 1.12f);
            mb.Pop();
            // thighs along the cushion, knees up a little, shins down into the footwell to the pedals
            foreach (float s in new[] { -1f, 1f })
            {
                var knee = new Vector3(X + s * 0.1f, 0.8f, 0.4f);
                mb.Tube(new[] { hip + new Vector3(s * 0.1f, -0.02f, 0.02f), knee }, 0.07f, black, 8);
                mb.Tube(new[] { knee, new Vector3(X + s * 0.12f, 0.3f, 0.62f) }, 0.05f, black, 8);
                mb.Sphere(new Vector3(X + s * 0.12f, 0.27f, 0.68f), 0.05f, black, 8, 0.8f);   // the foot on a pedal
            }
            // the arms: down from the shoulders, elbows bent, hands at ten to two on the rim
            foreach (float s in new[] { -1f, 1f })
            {
                var shoulder = Up(s * 0.19f, 0.4f, 0f);
                var hand = new Vector3(X + s * 0.15f, 1.01f, 0.56f);
                var elbow = new Vector3(X + s * 0.22f, 0.9f, 0.18f);
                mb.Tube(new[] { shoulder, elbow }, 0.045f, black, 8);
                mb.Tube(new[] { elbow, hand }, 0.04f, black, 8);
                mb.Sphere(hand, 0.043f, black, 8);
            }
            var go = Builder.Obj(mb, "Driver", cab, false, true);
            go.transform.localPosition = Vector3.zero; go.transform.localRotation = Quaternion.identity;
        }

        /// A Peugeot 504 under `parent`, nose toward its +z, wheels on its y 0, centred, a material
        /// per part. `paint`: "" the taxi (lit lamps, full-size textures), else the neighbours'
        /// colours (Tools/car_taxi.py), lamps off.
        static GameObject Car(GameObject model, Transform parent, string paint, out Bounds b)
        {
            var car = (GameObject)UnityEngine.Object.Instantiate(model, parent);
            car.name = "Peugeot 504";
            car.transform.localRotation = Quaternion.identity;
            // nose toward +z, whatever the FBX's axis conversion did (measured by its wheels)
            var front = car.transform.Find("Wheels_front"); var rear = car.transform.Find("Wheels_rear");
            if (front && rear)
            {
                var fwd = parent.InverseTransformDirection(front.position - rear.position);
                car.transform.localRotation = Quaternion.Euler(0f, -Mathf.Atan2(fwd.x, fwd.z) * Mathf.Rad2Deg, 0f);
            }
            Bounds Box() { var rs = car.GetComponentsInChildren<Renderer>(); var bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds); return bb; }
            var size = Box().size;
            car.transform.localScale *= 4.49f / Mathf.Max(size.x, size.z);                 // the 504: 4.49 m long
            var box = Box();
            car.transform.position += parent.position - new Vector3(box.center.x, box.min.y, box.center.z);   // wheels on the road, centred
            b = Box();

            string suffix = paint == "" ? "" : "_" + paint;
            Material Paint(string n, float smooth)
            {
                var m = MatLib.Solid(n, Color.white, smooth);
                m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{CabDir}/{n}.png"));
                EditorUtility.SetDirty(m);
                return m;
            }
            Material Part(string n) => n switch
            {
                "glass_window_cab" => MatLib.Glass("glass_window_cab", new Color(0.16f, 0.18f, 0.21f, 0.68f)),   // (0.5 showed the driver as a hard cut-out)
                "cab_headlight" => paint == "" ? MatLib.Emissive("cab_headlight", new Color(1f, 0.95f, 0.8f), new Color(4f, 3.6f, 2.6f)) : MatLib.Solid("cab_lamp_off", new Color(0.5f, 0.52f, 0.5f), 0.75f),
                "cab_taillight" => paint == "" ? MatLib.Emissive("cab_taillight", new Color(0.6f, 0.05f, 0.04f), new Color(3.2f, 0.25f, 0.15f)) : MatLib.Solid("cab_tail_off", new Color(0.26f, 0.04f, 0.04f), 0.6f),
                "cab_body" or "cab_door_front" or "cab_door_back" => Paint(n + suffix, 0.55f),
                _ => Paint(n, 0.3f),
            };
            foreach (var r in car.GetComponentsInChildren<Renderer>())
            {
                var sm = r.sharedMaterials;
                for (int i = 0; i < sm.Length; i++) sm[i] = Part(sm[i] ? sm[i].name : "cab_ext");
                r.sharedMaterials = sm;
            }
            return car;
        }

        /// The neighbours' cars at the kerbs (instructions P2c): the same car at a tenth of the
        /// triangles, family paint. Traffic keeps right; nothing ahead of the cab on its side.
        static void ParkedCars(Transform parent)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>($"{CabDir}/peugeot_504_parked.fbx");
            if (!model) { Debug.LogWarning("[Chapter1] no parked car model"); return; }
            var g = Builder.Group("Parked cars", parent);
            foreach (var (x, z, yaw, paint) in new[] { (1.1f, 22.35f, -90f, "green"), (-20.5f, 22.35f, -90f, "maroon"), (30f, 22.35f, -90f, "blue"), (-11.5f, 16.35f, 90f, "blue") })
            {
                var at = new GameObject("Parked car " + paint).transform;
                at.SetParent(g, false);
                Car(model, at, paint, out _);
                at.SetPositionAndRotation(new Vector3(x, 0f, z), Quaternion.Euler(0f, yaw, 0f));
                var hit = at.gameObject.AddComponent<BoxCollider>();
                hit.center = new Vector3(0f, 0.7f, 0f); hit.size = new Vector3(1.7f, 1.4f, 4.4f);
            }
        }

        // its lights: two headlights down the street, a red glow on the wet road behind it
        static void AddCabLights(Transform cab, float nose, float tailZ)
        {
            foreach (float sx in new[] { -0.6f, 0.6f })
            {
                var hl = new GameObject("Cab headlight").AddComponent<Light>();
                hl.transform.SetParent(cab, false);
                hl.transform.localPosition = new Vector3(sx, 0.7f, nose + 0.1f);
                hl.transform.localRotation = Quaternion.Euler(8f, 0f, 0f);
                hl.type = LightType.Spot; hl.spotAngle = 55f; hl.innerSpotAngle = 25f; hl.range = 22f; hl.intensity = 5f;
                hl.color = new Color(1f, 0.92f, 0.75f); hl.shadows = LightShadows.None;
            }
            // the red on the wet road behind it: a spot just behind the bumper, aimed back and down, so
            // only the road is in its cone -- the car's own back is behind it (user, 2026-11-12: a
            // point light here, 0.8 m behind, washed the bumper, plate and panel red between the
            // lamps; up by the lamps it painted the boot lid)
            var tl = new GameObject("Cab tail glow").AddComponent<Light>();
            tl.transform.SetParent(cab, false);
            tl.transform.localPosition = new Vector3(0f, 0.55f, tailZ - 0.15f);
            tl.transform.localRotation = Quaternion.Euler(52f, 180f, 0f);   // back (-z) and down onto the road
            tl.type = LightType.Spot; tl.spotAngle = 95f; tl.innerSpotAngle = 40f; tl.range = 5f; tl.intensity = 1.6f;
            tl.color = new Color(1f, 0.12f, 0.08f); tl.shadows = LightShadows.None;
        }

        /// The first cab, built from boxes: only if the model is missing.
        static Transform BoxCab(Transform parent)
        {
            var yellow = MatLib.Solid("cab_yellow", new Color(0.86f, 0.64f, 0.16f), 0.55f);
            var glass = MatLib.Solid("cab_glass", new Color(0.05f, 0.06f, 0.08f), 0.85f);
            var chrome = MatLib.Solid("cab_chrome", new Color(0.55f, 0.56f, 0.58f), 0.7f, 0.8f);
            var tyre = MatLib.Solid("cab_tyre", new Color(0.05f, 0.05f, 0.05f), 0.2f);
            var black = M("mat_black");
            var head = MatLib.Emissive("cab_headlight", new Color(1f, 0.95f, 0.8f), new Color(4f, 3.6f, 2.6f));
            var tail = MatLib.Emissive("cab_taillight", new Color(0.6f, 0.05f, 0.04f), new Color(3.2f, 0.25f, 0.15f));
            var sign = MatLib.Emissive("cab_sign", new Color(0.95f, 0.85f, 0.5f), new Color(2.2f, 1.8f, 0.8f));
            var mb = new MB();
            // nose toward local +z
            mb.Bevel(new Vector3(0, 0.57f, 0), new Vector3(1.8f, 0.66f, 5.1f), 0.08f, yellow);           // the body, 0.24 .. 0.9
            mb.Bevel(new Vector3(0, 1.14f, -0.25f), new Vector3(1.58f, 0.5f, 2.3f), 0.1f, glass);         // the greenhouse
            mb.Bevel(new Vector3(0, 1.41f, -0.25f), new Vector3(1.54f, 0.06f, 2.0f), 0.03f, yellow);      // the roof
            foreach (float sx in new[] { -1f, 1f })
            {
                mb.Box(new Vector3(sx * 0.775f, 1.14f, -0.2f), new Vector3(0.05f, 0.5f, 0.12f), yellow);   // B pillar
                mb.Box(new Vector3(sx * 0.905f, 0.62f, 0f), new Vector3(0.012f, 0.07f, 1.9f), black);       // the stripe, between the arches
                mb.Box(new Vector3(sx * 0.6f, 0.7f, 2.56f), new Vector3(0.42f, 0.14f, 0.04f), head);
                mb.Box(new Vector3(sx * 0.64f, 0.72f, -2.56f), new Vector3(0.36f, 0.14f, 0.04f), tail);
                foreach (float wz in new[] { 1.6f, -1.55f })   // the wheel arches: dark openings over the tyres
                    mb.Box(new Vector3(sx * 0.902f, 0.42f, wz), new Vector3(0.012f, 0.36f, 0.84f), black);
            }
            mb.Box(new Vector3(0, 0.42f, 2.6f), new Vector3(1.86f, 0.16f, 0.1f), chrome);
            mb.Box(new Vector3(0, 0.42f, -2.6f), new Vector3(1.86f, 0.16f, 0.1f), chrome);
            mb.Box(new Vector3(0, 1.48f, -0.2f), new Vector3(0.66f, 0.03f, 0.28f), black);
            mb.Box(new Vector3(0, 1.59f, -0.2f), new Vector3(0.62f, 0.2f, 0.24f), sign);                    // TAXI
            foreach (var (x, z) in new[] { (-0.82f, 1.6f), (0.82f, 1.6f), (-0.82f, -1.55f), (0.82f, -1.55f) })
            {
                mb.Push(new Vector3(x + 0.09f * Mathf.Sign(x), 0.33f, z), Quaternion.Euler(0, 0, 90));
                mb.Cyl(Vector3.zero, 0.33f, 0.2f, tyre, 16);   // tucked under the body: only the lower part shows
                mb.Pop();
            }
            var cab = Builder.Obj(mb, "Cab", parent, false, true);
            GameObjectUtility.SetStaticEditorFlags(cab, 0);   // it drives away
            AddCabLights(cab.transform, 2.6f, -2.6f);
            cab.transform.SetPositionAndRotation(new Vector3(-1.3f, 0f, 16.35f), Quaternion.Euler(0f, 90f, 0f));   // just past the front walk
            return cab.transform;
        }

        // ------------------------------------------------------------------ the family photo

        /// The family photo face down on the hall table (FurnishGround.Hall): in the new light
        /// she picks it up, wipes the dust off its glass, points Ren out and puts it back
        /// (FramedPhoto, PhotoView). Its picture is the user's photo, printed, framed and painted
        /// in the house's look (FamilyPhotoArt).
        static Pickup FamilyPhoto()
        {
            var go = GameObject.Find("Clue_FamilyPhoto");
            if (!go) { Debug.LogWarning("[Chapter1] no Clue_FamilyPhoto on the hall table"); return null; }
            GameObjectUtility.SetStaticEditorFlags(go, 0);   // it leaves the table and comes back
            // a hit box round the frame lying flat, standing a little above it
            var hit = go.AddComponent<BoxCollider>();
            hit.center = new Vector3(0f, 0.022f, 0f); hit.size = new Vector3(0.3f, 0.05f, 0.25f);
            var pick = go.AddComponent<Pickup>();
            pick.id = "family_photo"; pick.displayName = "Family Photo";
            pick.transcript = "Ren on his bike on a path through the trees, Chiro on the seat behind him. On the back: Sato family - Lake Alder, summer 1991.";
            pick.foundAt = "Face down on the hall table";
            var photo = go.AddComponent<FramedPhoto>();
            var framed = PhotoPicture();
            photo.picture = framed != null ? SaveImg("ui_family_photo", framed) : null;
            pick.image = photo.picture;
            var gl = FamilyPhotoArt.Glass; photo.glass = new Vector4(gl.x0, gl.y0, gl.x1, gl.y1);
            var wi = FamilyPhotoArt.Window; photo.window = new Vector4(wi.x0, wi.y0, wi.x1, wi.y1);
            photo.question = "Point out your brother";
            photo.people = new FramedPhoto.Person[FamilyPhotoArt.People.Length];
            for (int i = 0; i < photo.people.Length; i++)
            {
                var (u, v, ru, rv) = FamilyPhotoArt.Region(i);
                string who = FamilyPhotoArt.People[i].who;
                photo.people[i] = new FramedPhoto.Person
                {
                    name = who, centre = new Vector2(u, v), radii = new Vector2(ru, rv),
                    answer = who == "Ren", line = who == "Ren" ? "Ren." : "That's me.",
                    soft = framed != null ? SaveImg("ui_family_photo_soft_" + who.ToLowerInvariant(), FamilyPhotoArt.SoftAround(framed, i)) : null,
                };
            }
            return pick;
        }

        /// The user's photo (SourceArt/family_photo.jpg, from Instructions/Photo.jpg) framed and
        /// painted (saved as Generated/ui_family_photo.png).
        static PaintKit.Img PhotoPicture()
        {
            const string src = "SourceArt/family_photo.jpg";
            if (!System.IO.File.Exists(src)) { Debug.LogWarning("[Chapter1] " + src + " missing: the family photo has no picture"); return null; }
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            t.LoadImage(System.IO.File.ReadAllBytes(src));
            var px = t.GetPixels32();   // row 0 at the bottom, like the art's
            var img = new PaintKit.Img(t.width, t.height, 0, 0);
            for (int k = 0; k < px.Length; k++)
            {
                img.Px[k * 4] = px[k].r / 255f; img.Px[k * 4 + 1] = px[k].g / 255f; img.Px[k * 4 + 2] = px[k].b / 255f; img.Px[k * 4 + 3] = 1f;
            }
            UnityEngine.Object.DestroyImmediate(t);
            return FamilyPhotoArt.Framed(img);
        }

        internal static Texture2D SaveImg(string name, PaintKit.Img img)
        {
            var px = new Color32[img.W * img.H];
            for (int k = 0; k < px.Length; k++)
                px[k] = new Color(img.Px[k * 4], img.Px[k * 4 + 1], img.Px[k * 4 + 2], img.Px[k * 4 + 3]);
            var t = new Texture2D(img.W, img.H, TextureFormat.RGBA32, false);
            t.SetPixels32(px); t.Apply();
            string dst = $"{Builder.GenDir}/{name}.png";
            System.IO.File.WriteAllBytes(dst, t.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(dst);
            if (AssetImporter.GetAtPath(dst) is TextureImporter ti)
            {
                ti.textureType = TextureImporterType.Default; ti.sRGBTexture = true; ti.alphaSource = TextureImporterAlphaSource.FromInput; ti.alphaIsTransparency = true;
                ti.wrapMode = TextureWrapMode.Clamp; ti.mipmapEnabled = true; ti.filterMode = FilterMode.Trilinear;
                ti.textureCompression = TextureImporterCompression.Uncompressed; ti.npotScale = TextureImporterNPOTScale.None;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(dst);
        }

        // ------------------------------------------------------------------ the fuse box

        /// A 90s grey steel breaker panel on the hall's stair-side wall (the user's spot: across
        /// the foot of the stair, between it and the front door), its middle 1.55 m up, facing
        /// into the hall: found by turning round from the middle of the hall with the torch. A
        /// conduit runs up from it into the ceiling (the high pocket over the lower flight); a yellow warning sticker
        /// and a little label plate on its door; behind the door, two rows of breakers and a red
        /// main switch.
        static FuseBox FuseBoxProp(Transform g)
        {
            float y = Interior.GF + 1.55f, z = 2.66f, wallX = Interior.HALLX0, ceil = Interior.GC;
            if (Physics.Raycast(new Vector3(0.4f, y, z), Vector3.left, out var hit, 2.5f, ~0, QueryTriggerInteraction.Ignore)) wallX = hit.point.x;
            if (Physics.Raycast(new Vector3(wallX + 0.05f, y, z), Vector3.up, out var up, 2f, ~0, QueryTriggerInteraction.Ignore)) ceil = up.point.y;
            var steel = MatLib.Solid("fuse_steel", new Color(0.55f, 0.56f, 0.55f), 0.45f, 0.55f);
            var steelDoor = MatLib.Solid("fuse_steel_door", new Color(0.2f, 0.42f, 0.36f), 0.42f, 0.15f);   // the tray's green enamel: it stands off the wallpaper
            var face = MatLib.Solid("fuse_face", new Color(0.17f, 0.18f, 0.19f), 0.35f);
            var breaker = MatLib.Solid("fuse_breaker", new Color(0.06f, 0.06f, 0.065f), 0.4f);
            var mainRed = MatLib.Solid("fuse_main", new Color(0.62f, 0.1f, 0.08f), 0.4f);
            var chrome = MatLib.Get("mat_brass");
            var label = MatLib.Solid("fuse_label", new Color(0.9f, 0.86f, 0.74f), 0.25f);
            const float W = 0.34f, H = 0.46f, D = 0.10f, T = 0.012f, FaceZ = 0.045f;

            // the body: a steel tray (back and four sides); recessed inside it, the breaker face
            // the door reveals -- nothing stands proud of the rim, so the shut door covers it all
            var go = Furnish.Put(g, "Fuse box", new Vector3(wallX, y, z), 90f, mb =>
            {
                mb.Box(new Vector3(0, 0, 0.01f), new Vector3(W, H, 0.02f), steel);
                mb.Box(new Vector3(-(W - T) / 2, 0, D / 2), new Vector3(T, H, D), steel);
                mb.Box(new Vector3((W - T) / 2, 0, D / 2), new Vector3(T, H, D), steel);
                mb.Box(new Vector3(0, (H - T) / 2, D / 2), new Vector3(W - 2 * T, T, D), steel);
                mb.Box(new Vector3(0, -(H - T) / 2, D / 2), new Vector3(W - 2 * T, T, D), steel);
                mb.Box(new Vector3(0, 0, FaceZ), new Vector3(W - 2 * T, H - 2 * T, 0.002f), face);
                for (int col = 0; col < 2; col++)
                    for (int row = 0; row < 6; row++)
                        mb.Box(new Vector3(col == 0 ? -0.055f : 0.055f, 0.1f - row * 0.042f, FaceZ + 0.008f), new Vector3(0.07f, 0.026f, 0.014f), breaker);
                mb.Box(new Vector3(0, 0.175f, FaceZ + 0.01f), new Vector3(0.13f, 0.035f, 0.018f), mainRed);   // the main switch
                // conduit up into the ceiling
                mb.Tube(new[] { new Vector3(0.09f, H / 2, 0.035f), new Vector3(0.09f, ceil - y + 0.02f, 0.035f) }, 0.012f, steel, 10);
                mb.Box(new Vector3(0.09f, H / 2 + 0.01f, 0.035f), new Vector3(0.04f, 0.02f, 0.04f), steel);   // its fitting
            }, false);
            var col0 = go.AddComponent<BoxCollider>();
            col0.center = new Vector3(0f, 0f, 0.06f); col0.size = new Vector3(W + 0.04f, H + 0.04f, 0.14f);

            // the door: hinged on the left as you face it, swings out toward you
            var pivot = new GameObject("Fuse box door");
            pivot.transform.SetParent(go.transform, false);
            pivot.transform.localPosition = new Vector3(W / 2 - 0.005f, 0f, D + 0.001f);
            var mbd = new MB();
            const float LW = W - 0.012f, LH = H - 0.012f;
            mbd.Box(new Vector3(-LW / 2, 0, 0.005f), new Vector3(LW, LH, 0.008f), steelDoor);
            // its label, readable by torchlight (instructions P8): the electrical-hazard sign, CAUTION,
            // FUSE BOX (user, 2026-11-14: it was a plain "FUSES" plate -- FuseSignArt), and a cream
            // edge round the door; vent slots under it, as a fuse box's door has
            FuseSignArt.Make();
            Props.FitQuad(mbd, M("print_fuse_plate"), new Vector3(-LW / 2 + 0.008f, 0.066f, 0.0095f), new Vector2(0.16f, 0.16f * FuseSignArt.H / FuseSignArt.W));
            var slot = MatLib.Solid("fuse_vent", new Color(0.035f, 0.035f, 0.04f), 0.2f);
            for (int i = 0; i < 5; i++)
                mbd.Box(new Vector3(-LW / 2 + 0.008f, -0.072f - i * 0.026f, 0.0095f), new Vector3(0.15f, 0.009f, 0.0012f), slot);
            foreach (float e in new[] { -1f, 1f })
            {
                mbd.Box(new Vector3(-LW / 2, e * (LH / 2 - 0.012f), 0.0094f), new Vector3(LW - 0.024f, 0.006f, 0.001f), label);
                mbd.Box(new Vector3(-LW / 2 + e * (LW / 2 - 0.012f), 0, 0.0094f), new Vector3(0.006f, LH - 0.024f, 0.001f), label);
            }
            mbd.Box(new Vector3(-LW + 0.022f, -0.02f, 0.016f), new Vector3(0.02f, 0.085f, 0.02f), chrome);   // a handle you can see
            var leaf = Builder.Obj(mbd, "Fuse box door leaf", pivot.transform, false, true);
            GameObjectUtility.SetStaticEditorFlags(leaf, 0);   // it swings: static batching froze it shut
            leaf.transform.localPosition = Vector3.zero; leaf.transform.localRotation = Quaternion.identity;
            var door = pivot.AddComponent<Door>();
            door.openAngle = 105f; door.seconds = 0.7f; door.label = "Fuse box"; door.locked = true;
            door.Init(0f);

            var box = go.AddComponent<FuseBox>();
            box.label = "Fuse box"; box.verb = "Open"; box.door = door;
            return box;
        }

        // ------------------------------------------------------------------ item pictures

        /// Ren's headset from his desk, for the inventory.
        public static Texture2D HeadsetArt() => SaveArt("ui_item_headset", HeadsetPicture);

        /// Dad's cable (Route B) for the inventory, drawn as the headset's is: the user's references
        /// (SourceArt/serial_cable_ref_coil.png, _plugs.png, 2026-11-12) from above, in the grey of
        /// the cable on Ren's desk -- a 9-pin serial cable in two loose loops with a tie, a moulded
        /// female D plug at each end pointing up (ribbed relief, grey hood with its grip, a steel
        /// plate and thumbscrews, the D face with nine holes). (No tag: user, 2026-11-13.)
        public static Texture2D DadCableArt()
        {
            CableLoops = new Vector2[2][];
            for (int k = 0; k < 2; k++)
            {
                var pts = new Vector2[65];
                float rx = 148f - k * 10f, ry = 108f + k * 10f, rot = -6f + k * 10f;
                var c = new Vector2(-4f + k * 10f, -48f - k * 10f);
                for (int i = 0; i < pts.Length; i++)
                {
                    float a = i / 64f * Mathf.PI * 2f;
                    pts[i] = c + Rot(new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry), rot);
                }
                CableLoops[k] = pts;
            }
            return SaveArt("ui_item_dad_cable", CablePicture);
        }

        static Vector2[][] CableLoops;
        const float CableW = 8f;
        static readonly Vector2 PlugAAt = new Vector2(-72f, 92f), PlugBAt = new Vector2(70f, 96f);
        const float PlugADir = 94f, PlugBDir = 86f;

        static float Polyline(Vector2 p, Vector2[] pts)
        {
            float best = float.MaxValue;
            for (int i = 1; i < pts.Length; i++) best = Mathf.Min(best, Segment(p, pts[i - 1], pts[i]));
            return best;
        }

        // the cable's centre lines: the two loops, the leads up to the plugs
        static float LoopBack(Vector2 p) => Polyline(p, CableLoops[1]);
        static float LoopFront(Vector2 p) => Polyline(p, CableLoops[0]);
        static float LeadA(Vector2 p) => Curve(p, new Vector2(-46f, 58f), new Vector2(-72f, 66f), PlugAAt);
        static float LeadB(Vector2 p) => Curve(p, new Vector2(46f, 52f), new Vector2(70f, 64f), PlugBAt);

        // a plug, in its own frame: x out along it from where the cable enters
        static float PlugShape(Vector2 q) => Mathf.Min(RoundBox(q, new Vector2(56f, 0f), new Vector2(56f, 30f), 8f), RoundBox(q, new Vector2(118f, 0f), new Vector2(14f, 40f), 3f));

        /// Everything's outline (the shadow's shape).
        static float CableShape(Vector2 p) => Mathf.Min(Mathf.Min(Mathf.Min(LoopBack(p), LoopFront(p)), Mathf.Min(LeadA(p), LeadB(p))) - CableW,
                                                        Mathf.Min(PlugShape(Rot(p - PlugAAt, PlugADir)), PlugShape(Rot(p - PlugBAt, PlugBDir))));

        /// A stretch of grey cable, with a soft sheen along its middle.
        static Color CableInk(Color c, float dist)
        {
            if (dist > CableW + 1f) return c;
            c = Ink(c, dist - CableW, Hex("#8E8D88"), Hex("#3F3E3A"), 2.5f);
            float sheen = Mathf.Clamp01(1f - Mathf.Abs(dist - 2.5f) / 2.2f);
            return Color.Lerp(c, Hex("#D2D1CB"), 0.5f * sheen);
        }

        /// A moulded female 9-pin serial plug, drawn in its frame (`q`: x out along the plug).
        static Color SerialPlug(Color c, Vector2 q)
        {
            var hood = Hex("#9C9B95"); var line = Hex("#45443F");
            for (int i = 0; i < 4; i++)
            {
                float rib = RoundBox(q, new Vector2(6f + i * 8f, 0f), new Vector2(3.5f, 12f + i * 1.5f), 2.5f);
                if (rib < 2f) c = Ink(c, rib, Color.Lerp(Hex("#7C7B76"), Hex("#A8A7A1"), Mathf.Clamp01(q.y / 18f) * 0.5f), line, 2f);
            }
            float h = RoundBox(q, new Vector2(70f, 0f), new Vector2(32f, 30f), 8f);
            if (h < 2f)
            {
                c = Ink(c, h, Color.Lerp(hood, Hex("#C4C3BD"), Mathf.Clamp01(q.y / 30f) * 0.6f), line, 2.5f);
                for (int i = 0; i < 6; i++)   // the grip: a ladder of ridges across the hood
                {
                    float g = RoundBox(q, new Vector2(54f + i * 6f, 0f), new Vector2(1.1f, 13f), 1f);
                    c = Over(c, Hex("#6E6D68"), Mathf.Clamp01(0.5f - g) * 0.85f);
                }
            }
            var steel = Hex("#C6C9CF"); var steelLine = Hex("#5A5E66");
            float plate = RoundBox(q, new Vector2(106f, 0f), new Vector2(3.5f, 40f), 1.5f);
            if (plate < 2f) c = Ink(c, plate, steel, steelLine, 2f);
            foreach (float sy in new[] { -1f, 1f })
            {
                float screw = Circle(q, new Vector2(106f, sy * 33f), 5.5f);
                if (screw < 2f) c = Ink(c, screw, Hex("#E2E4E8"), steelLine, 1.8f);
                float post = RoundBox(q, new Vector2(116f, sy * 33f), new Vector2(7f, 2.5f), 1f);   // the screw standing out of the plate
                if (post < 2f) c = Ink(c, post, Hex("#B4B7BE"), steelLine, 1.5f);
            }
            float face = RoundBox(q, new Vector2(120f, 0f), new Vector2(11f, 22f), 4f);
            if (face < 2f)
            {
                c = Ink(c, face, steel, steelLine, 2.5f);
                float inner = RoundBox(q, new Vector2(121f, 0f), new Vector2(7f, 18f), 3f);
                c = Over(c, Hex("#34353A"), Mathf.Clamp01(0.5f - inner));
                for (int col = 0; col < 2; col++)
                    for (int i = 0; i < (col == 0 ? 5 : 4); i++)
                    {
                        float hole = Circle(q, new Vector2(118f + col * 6f, (i - (col == 0 ? 2f : 1.5f)) * 7f), 1.6f);
                        c = Over(c, Hex("#08080A"), Mathf.Clamp01(0.5f - hole));
                    }
            }
            return c;
        }

        static Color CablePicture(Vector2 p)
        {
            var c = Paper(p, CableShape(p - new Vector2(12, -16)));
            c = CableInk(c, LoopBack(p));
            c = CableInk(c, LoopFront(p));
            // the tie round both loops at the left
            {
                var q = Rot(p - new Vector2(-150f, -56f), 6f);
                float tie = RoundBox(q, Vector2.zero, new Vector2(3.5f, 17f), 2f);
                if (tie < 2f) c = Ink(c, tie, Hex("#2E2E30"), Hex("#111113"), 1.5f);
            }
            c = CableInk(c, LeadA(p));
            c = CableInk(c, LeadB(p));
            c = SerialPlug(c, Rot(p - PlugAAt, PlugADir));
            c = SerialPlug(c, Rot(p - PlugBAt, PlugBDir));
            return c;
        }

        const int S = 512;

        /// Draws a picture (per pixel, 2x2 supersampled) and saves it as an opaque UI texture.
        static Texture2D SaveArt(string name, Func<Vector2, Color> paint)
        {
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    Color c = Color.clear;
                    for (int sy = 0; sy < 2; sy++)
                        for (int sx = 0; sx < 2; sx++)
                            c += paint(new Vector2(x + 0.25f + sx * 0.5f - S / 2f, y + 0.25f + sy * 0.5f - S / 2f)) * 0.25f;
                    px[y * S + x] = c;
                }
            var t = new Texture2D(S, S, TextureFormat.RGBA32, false);
            t.SetPixels32(px); t.Apply();
            string dst = $"{Builder.GenDir}/{name}.png";
            System.IO.File.WriteAllBytes(dst, t.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(dst);
            if (AssetImporter.GetAtPath(dst) is TextureImporter ti)
            {
                ti.textureType = TextureImporterType.Default; ti.sRGBTexture = true; ti.alphaSource = TextureImporterAlphaSource.FromInput; ti.alphaIsTransparency = true;
                ti.wrapMode = TextureWrapMode.Clamp; ti.mipmapEnabled = true; ti.filterMode = FilterMode.Trilinear;
                ti.textureCompression = TextureImporterCompression.Uncompressed; ti.npotScale = TextureImporterNPOTScale.None;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(dst);
        }

        static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }
        /// The ground: transparent, with the object's soft shadow (`shadowSdf`: its shape, offset).
        /// (A cream card behind each item read as a white card in the tray -- user.)
        static Color Paper(Vector2 p, float shadowSdf)
        {
            float sh = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(shadowSdf / 22f));
            return new Color(0f, 0f, 0f, sh * 0.45f);
        }

        /// Fill + 3 px outline from a signed distance (px), over `under` (straight alpha).
        static Color Ink(Color under, float d, Color fill, Color line, float lineW = 3f)
        {
            float inside = Mathf.Clamp01(0.5f - d);
            float edge = Mathf.Clamp01(0.5f - (Mathf.Abs(d + lineW * 0.5f) - lineW * 0.5f));   // a band just inside the edge
            var top = Color.Lerp(fill, line, edge); top.a = 1f;
            return Over(under, top, inside);
        }

        /// `top` at coverage `k` over `under`, straight alpha.
        static Color Over(Color under, Color top, float k)
        {
            float a = k + under.a * (1f - k);
            if (a < 1e-5f) return Color.clear;
            var c = (top * k + under * under.a * (1f - k)) / a; c.a = a;
            return c;
        }

        static float Circle(Vector2 p, Vector2 c, float r) => (p - c).magnitude - r;
        static float RoundBox(Vector2 p, Vector2 c, Vector2 half, float round = 0f)
        {
            var q = new Vector2(Mathf.Abs(p.x - c.x), Mathf.Abs(p.y - c.y)) - half + Vector2.one * round;
            return new Vector2(Mathf.Max(q.x, 0), Mathf.Max(q.y, 0)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0) - round;
        }
        static Vector2 Rot(Vector2 p, float deg) { float a = deg * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a); return new Vector2(c * p.x + s * p.y, -s * p.x + c * p.y); }
        static float Segment(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return (p - (a + ab * t)).magnitude;
        }
        /// Distance to a quadratic curve a -> b bent toward `via`, sampled (wires and cables).
        static float Curve(Vector2 p, Vector2 a, Vector2 via, Vector2 b)
        {
            float best = float.MaxValue; Vector2 prev = a;
            for (int i = 1; i <= 24; i++)
            {
                float t = i / 24f;
                var q = (1 - t) * (1 - t) * a + 2 * (1 - t) * t * via + t * t * b;
                best = Mathf.Min(best, Segment(p, prev, q)); prev = q;
            }
            return best;
        }

        /// Ren's headset as the user's reference photo shows it, from behind and a little to the
        /// side: a glossy black ball of a helmet (a soft window reflection upper left, a rim of
        /// light, a white swoosh low down), a blue modem board on the left -- three capacitors,
        /// a metal module with a red label, a SIM holder, a 9-pin plug, its antenna hanging down
        /// -- a green computer board on the right with its chips, pin header and silver ports, a
        /// black cable out of a port, a white ribbon down to a little camera board, and fourteen
        /// thin wires arching over the crown to a small blue sensor board on top.
        static Color HeadsetPicture(Vector2 p)
        {
            var hc = new Vector2(-6f, 4f);
            const float HR = 190f;
            float Shell(Vector2 q) => Mathf.Max(Circle(q, hc, HR), -(q.y + 166f));   // flat along the rim
            float d = Shell(p);
            var c = Paper(p, Shell(p - new Vector2(14, -18)));
            var wireC = Hex("#16161A"); var wireL = Hex("#000000");

            // loose wires hanging off the left, behind the shell
            for (int k = 0; k < 4; k++)
                c = Ink(c, Wire(p, new Vector2(-150, 18 - k * 9), new Vector2(-238, 30 - k * 24), new Vector2(-206 + k * 16, -250), 1.5f), wireC, wireL, 1f);

            // the shell: glossy black, lighter toward the light, a window's reflection, a rim light
            if (d < 1f)
            {
                float u = Mathf.Clamp01(0.5f + Vector2.Dot((p - hc) / HR, new Vector2(-0.6f, 0.8f)) * 0.5f);
                c = Ink(c, d, Color.Lerp(Hex("#0A0B0F"), Hex("#30333D"), u * u), Hex("#040406"), 2.5f);
                if (d < -3f)
                {
                    float win = RoundBox(Rot(p - new Vector2(-74, 98), 30f), Vector2.zero, new Vector2(58, 24), 20);
                    c = Color.Lerp(c, Hex("#C8CED8"), 0.5f * Mathf.Clamp01(0.3f - win / 14f));
                    float rim = Mathf.Clamp01(1f - Mathf.Abs(d + 10f) / 6f) * Mathf.Clamp01((p.y - hc.y + 30f) / 140f);
                    c = Color.Lerp(c, Hex("#8C95A8"), 0.45f * rim);
                    // the swoosh, low on the shell, with a gap or two (no maker's name)
                    var lq = Rot(p - new Vector2(42, -132), -7f);
                    float logo = RoundBox(lq, Vector2.zero, new Vector2(74, 10), 9);
                    if (logo < 0.5f && Mathf.Abs(lq.x + 18f) > 3f && Mathf.Abs(lq.x - 30f) > 3f) c = Color.Lerp(c, Hex("#E6E4DE"), Mathf.Clamp01(0.5f - logo));
                    if (p.y < -156f) c = Color.Lerp(c, Hex("#020203"), 0.8f);   // the rim's lip
                }
            }

            // the antenna, hanging out of the modem's corner, behind the ribbon
            var mc = new Vector2(-92f, -36f);
            var ant = mc + Rot(new Vector2(40, -56), -4f);
            c = Ink(c, RoundBox(p, ant, new Vector2(6, 10), 2), Hex("#C9A04A"), Hex("#6A4E1A"), 1.5f);
            c = Ink(c, Segment(p, ant + new Vector2(2, -12), ant + new Vector2(38, -150)) - 7f, Hex("#1A1A1D"), Hex("#050506"), 2f);

            // the modem board, left
            var mq = Rot(p - mc, 4f);
            float modem = RoundBox(mq, Vector2.zero, new Vector2(66, 58), 3);
            c = Ink(c, RoundBox(mq, new Vector2(-74, 6), new Vector2(13, 24), 3), Hex("#17171A"), Hex("#050506"), 2f);   // the 9-pin plug
            c = Ink(c, modem, Hex("#2B5199"), Hex("#11214C"), 2f);
            if (modem < -2f)
            {
                if (Mathf.Abs(Mathf.Repeat(mq.y, 11f) - 5.5f) < 0.7f && mq.x > 20f) c = Color.Lerp(c, Hex("#5A82C9"), 0.6f);   // traces
                foreach (var cp in new[] { new Vector2(-40, 32), new Vector2(-14, 38), new Vector2(-28, 8) })
                {
                    c = Ink(c, Circle(mq, cp, 13), Hex("#1C1C20"), Hex("#060607"), 2f);
                    c = Ink(c, Circle(mq, cp + new Vector2(-2, 3), 7), Hex("#9DA2AA"), Hex("#4A4E55"), 1.5f);
                }
                c = Ink(c, RoundBox(mq, new Vector2(22, 6), new Vector2(25, 26), 3), Hex("#B8BCC3"), Hex("#53575E"), 2f);   // the module
                c = Ink(c, RoundBox(mq, new Vector2(22, 12), new Vector2(15, 10), 2), Hex("#B42A20"), Hex("#5E120C"), 1.5f);
                c = Ink(c, RoundBox(mq, new Vector2(14, -38), new Vector2(20, 11), 2), Hex("#AEB2B8"), Hex("#53575E"), 1.5f); // the SIM holder
                c = Ink(c, RoundBox(mq, new Vector2(14, -38), new Vector2(12, 5), 1), Hex("#D8B23A"), Hex("#7A6118"), 1f);
            }

            // two more computer boards, high on the flanks (one on the left over the shell's edge,
            // one on the right, turned away and foreshortened)
            foreach (var (bc, half, ang) in new[] { (new Vector2(-118f, 92f), new Vector2(46f, 30f), 28f), (new Vector2(132f, 104f), new Vector2(34f, 30f), -34f) })
            {
                var bq = Rot(p - bc, ang);
                float b2 = RoundBox(bq, Vector2.zero, half, 3);
                c = Ink(c, b2, Hex("#2F8046"), Hex("#123B1F"), 2f);
                if (b2 < -2f)
                {
                    if (Mathf.Abs(Mathf.Repeat(bq.x, 9f) - 4.5f) < 0.7f && bq.y < -10f) c = Color.Lerp(c, Hex("#C9B25A"), 0.55f);   // traces
                    c = Ink(c, RoundBox(bq, new Vector2(-6, 0), new Vector2(half.x * 0.28f, half.x * 0.28f), 2), Hex("#1A1A1C"), Hex("#060607"), 1.5f);
                    c = Ink(c, RoundBox(bq, new Vector2(half.x * 0.45f, 6), new Vector2(7, 7), 1), Hex("#1A1A1C"), Hex("#060607"), 1.2f);
                    c = Ink(c, RoundBox(bq, new Vector2(-4, half.y - 6), new Vector2(half.x - 10, 3.5f), 1), Hex("#141416"), Hex("#060607"), 1f);
                    for (int k = 0; k < 12; k++)
                        if (RoundBox(bq, new Vector2(-half.x + 10 + k * (2f * half.x - 24f) / 11f, half.y - 6), new Vector2(1.4f, 1.4f)) < 0f) c = Hex("#D8B85A");
                }
                c = Ink(c, RoundBox(bq, new Vector2(half.x + 12, 0), new Vector2(13, 10), 2), Hex("#C2C5CA"), Hex("#5A5D62"), 1.5f);   // a port off its end
            }

            // the computer board, right, its ports standing off its end, a cable out of the top one
            var gc = new Vector2(80f, -16f);
            var gq = Rot(p - gc, 4f);
            c = Ink(c, Wire(p, gc + Rot(new Vector2(118, 30), -4f), new Vector2(240, 60), new Vector2(262, -60), 5f), Hex("#1A1A1D"), Hex("#050506"), 2f);
            float board = RoundBox(gq, Vector2.zero, new Vector2(98, 64), 4);
            c = Ink(c, board, Hex("#2F8046"), Hex("#123B1F"), 2f);
            if (board < -2f)
            {
                if (Mathf.Abs(Mathf.Repeat(gq.x, 9f) - 4.5f) < 0.7f && gq.y < -20f) c = Color.Lerp(c, Hex("#C9B25A"), 0.55f);   // traces
                c = Ink(c, RoundBox(gq, new Vector2(-18, 50), new Vector2(64, 5), 1), Hex("#141416"), Hex("#060607"), 1f);    // the header
                for (int k = 0; k < 18; k++)
                    if (RoundBox(gq, new Vector2(-80 + k * 7.2f, 50), new Vector2(1.6f, 1.6f)) < 0f) c = Hex("#D8B85A");
                c = Ink(c, RoundBox(gq, new Vector2(-16, -2), new Vector2(24, 24), 2), Hex("#1A1A1C"), Hex("#060607"), 1.5f); // the big chip
                if (Mathf.Abs(gq.y - gq.x * 0.5f - 6f) < 1.4f && Mathf.Abs(gq.x + 16f) < 20f && Mathf.Abs(gq.y + 2f) < 20f) c = Color.Lerp(c, Color.white, 0.25f);
                c = Ink(c, RoundBox(gq, new Vector2(30, 14), new Vector2(12, 12), 1), Hex("#1A1A1C"), Hex("#060607"), 1.5f);
                c = Ink(c, RoundBox(gq, new Vector2(-62, -40), new Vector2(10, 7), 1), Hex("#C4C7CC"), Hex("#5A5D62"), 1.2f); // a socket
            }
            foreach (var (py, hh) in new[] { (30f, 12f), (2f, 12f), (-32f, 17f) })
            {
                c = Ink(c, RoundBox(gq, new Vector2(102, py), new Vector2(22, hh), 2), Hex("#C2C5CA"), Hex("#5A5D62"), 2f);
                if (RoundBox(gq, new Vector2(108, py), new Vector2(12, hh * 0.35f), 1) < 0f) c = Hex("#1B1B1E");
            }

            // the ribbon, down past the rim to the little camera board
            c = Ink(c, Wire(p, gc + new Vector2(-8, -66), new Vector2(70, -150), new Vector2(46, -206), 9f), Hex("#E6E6E9"), Hex("#93939A"), 1.5f);
            c = Ink(c, RoundBox(p, new Vector2(46, -218), new Vector2(22, 14), 2), Hex("#2F8046"), Hex("#123B1F"), 1.5f);
            c = Ink(c, Circle(p, new Vector2(46, -218), 6), Hex("#121214"), Hex("#000000"), 1.5f);

            // the sensor board on the crown, and fourteen wires arching over the top to it
            var sc = new Vector2(30f, 158f);
            var sq = Rot(p - sc, -8f);
            c = Ink(c, RoundBox(sq, Vector2.zero, new Vector2(32, 18), 2), Hex("#2E5DAA"), Hex("#11244F"), 1.5f);
            for (int k = 0; k < 6; k++)
                if (RoundBox(sq, new Vector2(-20 + k * 8, 10), new Vector2(1.6f, 1.6f)) < 0f) c = Hex("#D8B85A");
            c = Ink(c, RoundBox(sq, new Vector2(10, -4), new Vector2(7, 6), 1), Hex("#18181A"), Hex("#060607"), 1f);
            for (int k = 0; k < 14; k++)
            {
                float t = k / 13f;
                var a = sc + Rot(new Vector2(-24 + 48 * t, 16), 8f);
                var b = mc + Rot(new Vector2(-50 + 40 * t, 56), -4f);
                var via = new Vector2(-150f + 70f * t, 300f - 30f * t + 10f * Mathf.Sin(k * 1.7f));
                c = Ink(c, Wire(p, a, via, b, 1.4f), wireC, wireL, 0.8f);
                if (Wire(p, a, via, b, 0.6f) < -0.2f && p.x < -40f) c = Color.Lerp(c, Hex("#6A6E78"), 0.35f);   // a glint along them
            }
            return c;
        }

        /// A wire (or cable) of half-width `half` along a curve: the signed distance, quick to
        /// say no far from it.
        static float Wire(Vector2 p, Vector2 a, Vector2 via, Vector2 b, float half)
        {
            float pad = half + 3f;
            if (p.x < Mathf.Min(a.x, Mathf.Min(via.x, b.x)) - pad || p.x > Mathf.Max(a.x, Mathf.Max(via.x, b.x)) + pad ||
                p.y < Mathf.Min(a.y, Mathf.Min(via.y, b.y)) - pad || p.y > Mathf.Max(a.y, Mathf.Max(via.y, b.y)) + pad) return 1e4f;
            return Curve(p, a, via, b) - half;
        }

        /// A red 90s torch with a black tail cap and a chrome bezel, its lens catching the light.
        static Color TorchArt(Vector2 p0)
        {
            var p = Rot(p0, 22f);
            Vector2 head0 = new Vector2(78, 0);
            float Shape(Vector2 q)
            {
                float body = RoundBox(q, new Vector2(-50, 0), new Vector2(130, 34), 10);
                float tail = RoundBox(q, new Vector2(-186, 0), new Vector2(14, 31), 6);
                // the head flares from the body to the bezel
                float t = Mathf.Clamp01((q.x - head0.x) / 80f), r = Mathf.Lerp(34f, 58f, t);
                float head = Mathf.Max(Mathf.Abs(q.y) - r, Mathf.Max(head0.x - q.x, q.x - 172f));
                return Mathf.Min(body, Mathf.Min(tail, head));
            }
            float d = Shape(p);
            var c = Paper(p0, Shape(Rot(p0 - new Vector2(10, -14), 22f)));
            var red = Color.Lerp(Hex("#7E2419"), Hex("#C4503F"), Mathf.Clamp01(0.55f + p.y / 90f));
            c = Ink(c, d, red, Hex("#3A1410"));
            if (d < -2f)
            {
                // tail cap, grip rings, the glow ring, the switch
                if (p.x < -170f) c = Color.Lerp(c, Hex("#26221F"), 0.92f);
                for (int i = 0; i < 4; i++) if (Mathf.Abs(p.x - (-140f + i * 28f)) < 5f) c = Color.Lerp(c, Hex("#4A1610"), 0.75f);
                if (Mathf.Abs(p.x - 70f) < 6f) c = Color.Lerp(c, Hex("#CDEFC4"), 0.85f);
                if (RoundBox(p, new Vector2(-10, 33), new Vector2(15, 7), 4) < 0f) c = Hex("#26221F");
                // a highlight stripe along the body
                if (Mathf.Abs(p.y - 18f) < 4f && p.x > -160f && p.x < 60f) c = Color.Lerp(c, Color.white, 0.25f);
            }
            // the bezel and the lens, seen edge-on
            float bezel = RoundBox(p, new Vector2(170, 0), new Vector2(7, 58), 3);
            c = Ink(c, bezel, Hex("#C9CCCF"), Hex("#4C5056"), 2.5f);
            float lens = RoundBox(p, new Vector2(176, 0), new Vector2(3, 50), 2);
            if (lens < 0.5f) c = Color.Lerp(c, Hex("#FFF4CF"), Mathf.Clamp01(0.5f - lens));
            return c;
        }
    }
}
