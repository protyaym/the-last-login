using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace LastLogin.Build
{
    /// "The Default" art style (260927_Art Style: warm gouache, Painterly/Lit + brush-stroke
    /// filter + warm grade) applied to the house, set at dusk in moderate rain.
    ///
    /// Runs after Lighting.Build: converts every URP/Lit material the scene uses to Painterly/Lit
    /// (window glass to Painterly/RainGlass), builds the painted sky, the dusk key light, the
    /// cool light each window lets in, the mood component and the grade. The URP asset gets the
    /// brush-stroke filter as a renderer feature (ConfigurePipeline, from Builder.ConfigureProject).
    public static class Style
    {
        public const string Dir = "Assets/LastLogin/Painterly";
        const string BrushPath = Dir + "/T_BrushStrokes.png";
        const string FilterMatPath = Dir + "/M_PaintFilter.mat";
        const string FeatureName = "Painterly Paint Filter";
        /// Rendering layer bit for the outside world: the Painterly shader picks the exterior
        /// shadow colours, fog and rain from it, and the dusk key light lights only it.
        public const uint ExteriorLayer = 2u;

        public static Light DuskLight;
        public static PainterlyMood Mood;
        public static readonly List<Light> WindowLights = new List<Light>();
        public static readonly List<Bounds> WindowCuts = new List<Bounds>();
        static Texture2D brush;

        static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

        // ------------------------------------------------------------------ pipeline

        public static void ConfigurePipeline(UniversalRenderPipelineAsset rp)
        {
            var so = new SerializedObject(rp);
            // 64-bit HDR colour: the alpha channel carries the "keep crisp" mask to the filter
            var p = so.FindProperty("m_HDRColorBufferPrecision"); if (p != null) p.intValue = 1; else Debug.LogWarning("no URP prop m_HDRColorBufferPrecision");
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(rp);

            var list = so.FindProperty("m_RendererDataList");
            var data = list != null && list.arraySize > 0 ? list.GetArrayElementAtIndex(0).objectReferenceValue as ScriptableRendererData : null;
            if (data == null) { Debug.LogWarning("[Style] no URP renderer: brush-stroke filter not installed"); return; }

            var filterMat = AssetDatabase.LoadAssetAtPath<Material>(FilterMatPath);
            if (filterMat == null)
            {
                filterMat = new Material(Shader.Find("Painterly/PaintFilter"));
                AssetDatabase.CreateAsset(filterMat, FilterMatPath);
            }
            // The Default's filter settings (01_Style Saves: filter.radius 4, wobble 2, paper 0.05)
            filterMat.SetFloat("_Radius", 4f);
            filterMat.SetFloat("_Wobble", 2f);
            filterMat.SetFloat("_BrushScreenScale", 1.5f);
            filterMat.SetFloat("_PaperStrength", 0.05f);
            filterMat.SetFloat("_PaperScale", 1f);
            filterMat.SetFloat("_Blend", 1f);
            filterMat.SetFloat("_CrispPaint", 0.25f);
            filterMat.SetTexture("_BrushTex", Brush());
            EditorUtility.SetDirty(filterMat);

            FullScreenPassRendererFeature feature = null;
            foreach (var f in data.rendererFeatures)
                if (f is FullScreenPassRendererFeature fs && fs.name == FeatureName) feature = fs;
            if (feature == null)
            {
                feature = ScriptableObject.CreateInstance<FullScreenPassRendererFeature>();
                feature.name = FeatureName;
                var dso = new SerializedObject(data);
                dso.Update();
                var features = dso.FindProperty("m_RendererFeatures");
                var map = dso.FindProperty("m_RendererFeatureMap");
                AssetDatabase.AddObjectToAsset(feature, data);
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out string _, out long localId);
                features.arraySize++;
                features.GetArrayElementAtIndex(features.arraySize - 1).objectReferenceValue = feature;
                if (map != null) { map.arraySize++; map.GetArrayElementAtIndex(map.arraySize - 1).longValue = localId; }
                dso.ApplyModifiedPropertiesWithoutUndo();
            }
            // before transparents: rain, glass and decals land on top of the painted image
            feature.injectionPoint = FullScreenPassRendererFeature.InjectionPoint.BeforeRenderingTransparents;
            feature.fetchColorBuffer = true;
            feature.requirements = ScriptableRenderPassInput.None;
            feature.passMaterial = filterMat;
            feature.passIndex = 0;
            feature.SetActive(true);
            EditorUtility.SetDirty(feature);
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssetIfDirty(data);
        }

        static Texture2D Brush()
        {
            if (brush != null) return brush;
            AssetDatabase.ImportAsset(BrushPath);
            if (AssetImporter.GetAtPath(BrushPath) is TextureImporter ti && (ti.sRGBTexture || ti.textureCompression != TextureImporterCompression.Uncompressed || ti.wrapMode != TextureWrapMode.Repeat))
            {
                ti.sRGBTexture = false;
                ti.wrapMode = TextureWrapMode.Repeat;
                ti.mipmapEnabled = true;
                ti.filterMode = FilterMode.Bilinear;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.alphaSource = TextureImporterAlphaSource.None;
                ti.SaveAndReimport();
            }
            brush = AssetDatabase.LoadAssetAtPath<Texture2D>(BrushPath);
            return brush;
        }

        // ------------------------------------------------------------------ scene

        public static void Build(Transform root)
        {
            brush = null;
            var env = root.Find("Environment");
            var g = Builder.Group("Painterly style", env != null ? env : root);

            // exterior world: the imported model and the street, lawn, trees, lamp, mailbox
            int tagged = 0;
            var exteriorRoots = new List<Transform>();
            var ext = root.Find("Exterior (American House.obj)"); if (ext) exteriorRoots.Add(ext);
            if (env) exteriorRoots.Add(env);
            foreach (var t in exteriorRoots)
                foreach (var r in t.GetComponentsInChildren<Renderer>(true)) { r.renderingLayerMask |= ExteriorLayer; tagged++; }

            // painted sky
            var sky = new Material(Shader.Find("Painterly/Sky")) { name = "PainterlySky" };
            sky.SetTexture("_BrushTex", Brush());
            AssetDatabase.CreateAsset(sky, Builder.GenDir + "/PainterlySky.mat");
            RenderSettings.skybox = sky;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            RenderSettings.reflectionIntensity = 0.35f;

            // dusk key: the last light of an overcast sky from the west, low and lavender. It
            // lights only the outside (rendering layer), so it can't leak through walls into
            // rooms; the windows bring the sky in instead (below).
            var dk = new GameObject("Dusk sky light");
            dk.transform.SetParent(g, false);
            dk.transform.rotation = Quaternion.LookRotation(new Vector3(0.55f, -0.42f, 0.83f));
            DuskLight = dk.AddComponent<Light>();
            DuskLight.type = LightType.Directional;
            DuskLight.color = Hex("#8F98CC");
            DuskLight.intensity = 0.55f;
            DuskLight.shadows = LightShadows.Soft;
            DuskLight.shadowStrength = 1f;
            LightLayers(DuskLight, ExteriorLayer);
            RenderSettings.sun = DuskLight;

            var moodGo = new GameObject("Painterly Mood");
            moodGo.transform.SetParent(g, false);
            Mood = moodGo.AddComponent<PainterlyMood>();
            Mood.sky = sky;
            WindowLights.Clear(); WindowCuts.Clear();
            BuildWindowLights(root, g);
            Mood.windowLights.AddRange(WindowLights);
            Mood.windowCuts.AddRange(WindowCuts);
            RoomLifts(g);
            Mood.Apply(false);

            Volume(g);

            int n = ConvertMaterials(root);
            Debug.Log($"[Style] exterior renderers tagged: {tagged}; materials painted: {n}; window lights: {WindowLights.Count}; window cuts: {string.Join(" ", WindowCuts.Select(c => c.size.ToString("F2")))}");
        }

        /// Per-room readability. Ren's room is where the player hunts for clues: its shadow fill
        /// is raised a little past The Default's own level (interior ambient 0.62 x 1.9 ~ 1.2) so the
        /// darkest corners stay readable with their red-brown tint, and the front dormer (the
        /// deepest pocket, under the eaves) and the carpet get soft shadowless fills on the
        /// house-light circuit.
        static void RoomLifts(Transform g)
        {
            var ren = Interior.Zones.FirstOrDefault(z => z.name == "Ren's room");
            if (ren == null) { Debug.LogWarning("[Style] no Ren's room zone: no lift"); return; }
            foreach (var b in ren.boxes)
                Mood.roomLifts.Add(new PainterlyMood.RoomLift { room = ren.name, box = b, lift = new Color(1.9f, 1.9f, 1.85f), fade = 0.12f });
            // the front dormer is the last box of the zone (Interior: R(-DORMER_X1, -DORMER_X0, KNEE, DORMER_FRONT))
            var dormer = ren.boxes[ren.boxes.Count - 1];
            // low, so it lights the armchair and floor, not the window frame (at 1.4 m it haloed it)
            var fill = Lighting.PointLight(g, "Ren's room fill (front dormer)", new Vector3(dormer.center.x, dormer.min.y + 0.9f, dormer.center.z - 0.3f), new Color(1f, 0.8f, 0.6f), 0.5f, 3.2f, LightShadows.None);
            Lighting.Fixtures.Add(new HouseLights.Fixture { light = fill, intensity = fill.intensity });
            // The Default's floor bounce (#E88E4A): the dark blue carpet under the desk and chair
            // sat in the ceiling light's shadows; a shadowless bounce fills it
            var main = ren.boxes[0];
            ColorUtility.TryParseHtmlString("#E88E4A", out var bounceC);
            var bounce = Lighting.PointLight(g, "Ren's room fill (floor bounce)", new Vector3(main.center.x, main.min.y + 0.8f, main.center.z), bounceC, 0.6f, 4f, LightShadows.None);
            Lighting.Fixtures.Add(new HouseLights.Fixture { light = bounce, intensity = bounce.intensity });
        }

        /// An opaque copy of a print for the UI (inventory icon, item viewer): the generated
        /// prints keep smoothness in alpha, which washed them out on screen.
        public static Texture2D UiImage(string print)
        {
            string src = $"{MatLib.TexDir}/{print}.png", dst = $"{Builder.GenDir}/ui_{print}.png";
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            t.LoadImage(System.IO.File.ReadAllBytes(src));
            var px = t.GetPixels32();
            for (int i = 0; i < px.Length; i++) px[i].a = 255;
            t.SetPixels32(px); t.Apply();
            System.IO.File.WriteAllBytes(dst, t.EncodeToPNG());
            Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(dst);
            if (AssetImporter.GetAtPath(dst) is TextureImporter ti)
            {
                ti.textureType = TextureImporterType.Default; ti.sRGBTexture = true; ti.alphaSource = TextureImporterAlphaSource.None;
                ti.wrapMode = TextureWrapMode.Clamp; ti.mipmapEnabled = true; ti.filterMode = FilterMode.Trilinear;
                ti.textureCompression = TextureImporterCompression.Uncompressed; ti.npotScale = TextureImporterNPOTScale.None;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(dst);
        }

        /// After the player (its torch is a light too): Ren's desk things onto DeskLayer, every
        /// light that lights the default layer lights it too, and his monitor's glow casts no
        /// shadow of them (the monitor's and the lamp's silhouettes over the wall).
        public static void UnshadowDesk()
        {
            string[] names = { "Ren's computer (monitor)", "Ren's computer (case)", "Desk lamp", "Pen mug", "Hint_StickyNote",
                "Clue_Headset", "Soldering iron", "Ren's keyboard", "Ren's mouse", "Chiro's laptop" };
            int n = 0;
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (System.Array.IndexOf(names, t.name) >= 0)
                    foreach (var r in t.GetComponentsInChildren<Renderer>(true)) { r.renderingLayerMask = (r.renderingLayerMask & ~1u) | DeskLayer.Bit; n++; }
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None)) DeskLayer.Lights(l);
            var glow = GameObject.Find("Monitor glow");
            if (glow) DeskLayer.Unshadowed(glow.GetComponent<Light>()); else Debug.LogWarning("[Style] no Monitor glow");
            Debug.Log($"[Style] desk layer: {n} renderers");
        }

        static void LightLayers(Light l, uint mask)
        {
            l.renderingLayerMask = (int)mask;
            var ad = l.GetComponent<UniversalAdditionalLightData>() ?? l.gameObject.AddComponent<UniversalAdditionalLightData>();
            var so = new SerializedObject(ad);
            foreach (var name in new[] { "m_RenderingLayersMask.m_Bits", "m_ShadowRenderingLayersMask.m_Bits" })
            {
                var p = so.FindProperty(name);
                if (p != null) p.uintValue = mask; else Debug.LogWarning("no light prop " + name);
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// One soft spot inside every window of a room: dusk sky spilling onto the sill, the
        /// floor and the nearest walls -- the cool counterpart to each room's warm lamp.
        /// Windows are found by clustering the model's glass; garage and attic glass (outside
        /// every room zone) are skipped. Each room window also gets a cut box: the model's siding
        /// continues behind the panes, so lit rooms could never be seen from the street.
        static void BuildWindowLights(Transform root, Transform g)
        {
            var ext = root.Find("Exterior (American House.obj)");
            var mf = ext ? ext.GetComponent<MeshFilter>() : null;
            var mr = ext ? ext.GetComponent<MeshRenderer>() : null;
            if (mf == null || mr == null) { Debug.LogWarning("[Style] no exterior mesh: no window light"); return; }
            var mesh = mf.sharedMesh;
            int sub = System.Array.FindIndex(mr.sharedMaterials, m => m != null && m.name == "glass_window");
            if (sub < 0) { Debug.LogWarning("[Style] no window glass found"); return; }
            var v = mesh.vertices; var tri = mesh.GetTriangles(sub);

            var cs = new List<Vector3>(); var ns = new List<Vector3>(); var areas = new List<float>(); var tb = new List<Bounds>();
            for (int i = 0; i < tri.Length; i += 3)
            {
                Vector3 a = v[tri[i]], b = v[tri[i + 1]], c = v[tri[i + 2]];
                var cr = Vector3.Cross(b - a, c - a);
                float area = cr.magnitude * 0.5f;
                if (area < 1e-5f) continue;
                var nn = cr.normalized;
                if (Mathf.Abs(nn.y) > 0.3f) continue;
                var ce = (a + b + c) / 3f;
                // keep the outward copy only (each pane also has an inward-facing twin)
                var outward = new Vector3(ce.x, 0, ce.z);
                if (Vector3.Dot(new Vector3(nn.x, 0, nn.z), outward) < 0) nn = -nn;
                var tbb = new Bounds(a, Vector3.zero); tbb.Encapsulate(b); tbb.Encapsulate(c);
                cs.Add(ce); ns.Add(nn); areas.Add(area); tb.Add(tbb);
            }
            // union-find on nearby, parallel panes
            int N = cs.Count; var parent = Enumerable.Range(0, N).ToArray();
            int Find(int x) { while (parent[x] != x) x = parent[x] = parent[parent[x]]; return x; }
            for (int i = 0; i < N; i++)
                for (int j = i + 1; j < N; j++)
                    if ((cs[i] - cs[j]).sqrMagnitude < 0.36f && Vector3.Dot(ns[i], ns[j]) > 0.9f) parent[Find(i)] = Find(j);
            var groups = new Dictionary<int, List<int>>();
            for (int i = 0; i < N; i++) { int r = Find(i); if (!groups.TryGetValue(r, out var l)) groups[r] = l = new List<int>(); l.Add(i); }

            int k = 0;
            foreach (var grp in groups.Values)
            {
                // the panes' real extent (vertices, not triangle centres: those boxes were strips)
                var bb = tb[grp[0]]; float area = 0; Vector3 nsum = Vector3.zero;
                foreach (int i in grp) { bb.Encapsulate(tb[i]); area += areas[i]; nsum += ns[i] * areas[i]; }
                area *= 0.5f;   // front and back copies of each pane were both counted
                if (area < 0.08f) continue;
                var nrm = nsum.normalized;
                var inside = bb.center - nrm * 0.6f;
                var zone = Interior.Zones.FirstOrDefault(z => z.boxes.Any(b => b.Contains(inside)));
                if (zone == null) continue;
                // from 3 cm in front of the pane to 45 cm behind it (the lining sits 15 cm in)
                var cut = new Bounds(bb.center, Vector3.zero);
                foreach (var corner in new[] { bb.min, bb.max })
                {
                    cut.Encapsulate(corner + nrm * 0.03f);
                    cut.Encapsulate(corner - nrm * 0.45f);
                }
                WindowCuts.Add(cut);
                var go = new GameObject($"Window light ({zone.name}) {k++}");
                go.transform.SetParent(g, false);
                go.transform.position = bb.center - nrm * 0.12f + Vector3.up * 0.15f;
                // aimed down at sill and floor: lighting the recess made the window read cool from the street
                go.transform.rotation = Quaternion.LookRotation(-nrm + Vector3.down * 0.8f);
                var l = go.AddComponent<Light>();
                l.type = LightType.Spot;
                l.spotAngle = 130f; l.innerSpotAngle = 50f;
                l.range = 4.2f;
                l.shadows = LightShadows.None;   // soft sky light: no hard shapes
                WindowLights.Add(l);
            }
        }

        // ------------------------------------------------------------------ grade

        /// The Default's grade (Neutral tonemap, lifted warm blacks, creamy highlights, warm bloom,
        /// grain, slight fringing), with the shadow split moved from red-brown to a dusk mauve
        /// that sits between the warm rooms and the blue street. No depth of field: the player's
        /// eyes choose the focus in an eye-tracking game, a fixed focal plane would blur clues.
        static void Volume(Transform g)
        {
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, Builder.GenDir + "/PostFX.asset");
            var tm = profile.Add<Tonemapping>(true); tm.mode.Override(TonemappingMode.Neutral);
            var ca = profile.Add<ColorAdjustments>(true);
            ca.postExposure.Override(0.1f); // +18 (The Default +8): dim dusk views greyed out under grain and lift; gouache dusks stay chromatic
            ca.contrast.Override(8f); ca.saturation.Override(18f);
            ca.colorFilter.Override(Hex("#FFF7EE"));
            var st = profile.Add<SplitToning>(true);
            st.shadows.Override(Hex("#686A8C")); st.highlights.Override(Hex("#DBC285")); st.balance.Override(-15f);
            var lgg = profile.Add<LiftGammaGain>(true);
            lgg.lift.Override(new Vector4(0.97f, 0.93f, 1f, 0.015f));
            lgg.gain.Override(new Vector4(1f, 0.97f, 0.88f, -0.02f));
            var bl = profile.Add<Bloom>(true);
            // The Default's 0.9 bloom veiled every dark dusk view with lamp glow (p5 stuck at ~0.23)
            bl.threshold.Override(0.95f); bl.intensity.Override(0.5f); bl.scatter.Override(0.72f);
            bl.tint.Override(Hex("#FFDBA8")); bl.highQualityFiltering.Override(true);
            var vg = profile.Add<Vignette>(true);
            vg.color.Override(Hex("#1E1424")); vg.intensity.Override(0.3f); vg.smoothness.Override(0.45f);
            var fg = profile.Add<FilmGrain>(true);
            fg.type.Override(FilmGrainLookup.Medium3); fg.intensity.Override(0.25f); fg.response.Override(0.8f);
            var ch = profile.Add<ChromaticAberration>(true); ch.intensity.Override(0.06f);
            foreach (var c in profile.components) AssetDatabase.AddObjectToAsset(c, profile);
            var go = new GameObject("PostProcessing");
            go.transform.SetParent(g, false);
            var vol = go.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = profile;
        }

        // ------------------------------------------------------------------ materials

        // prints that carry words, numbers or faces the player has to read
        static readonly HashSet<string> Legible = new HashSet<string>
        {
            "print_cal_jul92", "print_cal_kitchen", "print_cal_mar91", "print_certificate", "print_clock",
            "print_floppy_dnr", "print_photo_hug", "print_photo_hat", "print_poster_gnr", "print_poster_nirvana", "print_poster_doctorwho", "cab_sign", "print_fuse_plate", "print_ren_placard", "print_floppy_v1", "print_floppy_v2", "print_fridge_note", "print_keyboard",
            "print_kid_drawing", "print_missing_flyer", "print_headset_drawing", "print_newspaper", "print_pcb", "print_photo_back",
            "print_poster_circuit", "print_poster_planets", "print_poster_rocket", "print_schematic",
            "print_screen_boot", "print_sticky", "print_scorch", "print_waterstain", "clockface", "ren_screen",
            "print_dad_statement", "print_repair_log", "print_ren_note", "print_tag_chi", "print_dad_note",
        };

        // rain response, only ever shown on exterior renderers: (wetness, puddles)
        static readonly Dictionary<string, (float wet, float puddle)> Rain = new Dictionary<string, (float, float)>
        {
            { "ext_asphalt", (1f, 1f) }, { "ext_sidewalk", (0.9f, 0.7f) }, { "ext_concrete", (0.8f, 0.35f) },
            { "ext_porch", (0.6f, 0.15f) }, { "ext_shingles", (0.85f, 0f) }, { "ext_siding", (0.45f, 0f) },
            { "ext_trim", (0.5f, 0f) }, { "ext_brick", (0.7f, 0f) }, { "ext_grass", (0.45f, 0f) },
            { "ext_door_red", (0.4f, 0f) }, { "mat_leaves", (0.65f, 0f) }, { "mat_bark", (0.8f, 0f) },
            { "mat_lumber", (0.7f, 0f) }, { "mat_iron", (0.8f, 0f) }, { "mat_shelf_grey", (0.8f, 0f) },
        };

        static float Detail(string b)
        {
            if (b.StartsWith("print_") || b.StartsWith("label_") || b.StartsWith("bookcover")) return 1f;
            if (b.StartsWith("int_paper_")) return 0.5f;     // wallpaper patterns are each room's identity
            // plain paint, ceilings, carpet, cloth: their texture noise turned into busy dabs under
            // the brush filter on near walls; flatter reads more like The Default's gouache
            if (b.StartsWith("int_carpet") || b == "mat_quilt_blue" || b.StartsWith("mat_upholstery") || b == "mat_sheet") return 0.3f;
            if (b.StartsWith("int_paint") || b == "int_ceiling" || b == "int_trim" || b == "mat_curtain") return 0.35f;
            if (b.StartsWith("int_oak") || b.StartsWith("int_paneling") || b == "mat_walnut" || b == "mat_mahogany" || b == "mat_oak" || b == "mat_pine") return 0.7f;
            if (b.StartsWith("ext_siding") || b.StartsWith("ext_shingles") || b.StartsWith("ext_brick")) return 0.7f;
            if (b == "ext_grass" || b == "mat_leaves") return 0.45f;
            return 0.6f;
        }

        static int ConvertMaterials(Transform root)
        {
            var lit = Shader.Find("Painterly/Lit");
            var glass = Shader.Find("Painterly/RainGlass");
            if (lit == null || glass == null) throw new System.Exception("Painterly shaders missing (check the Console for shader errors)");
            var done = new HashSet<Material>();
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
                foreach (var m in r.sharedMaterials)
                    if (m != null && done.Add(m)) Convert(m, lit, glass);
            AssetDatabase.SaveAssets();
            return done.Count;
        }

        static void Convert(Material m, Shader lit, Shader glass)
        {
            if (m.shader == null || m.shader.name != "Universal Render Pipeline/Lit") return;
            string name = m.name;
            int cut = name.IndexOf("__");
            string b = cut > 0 ? name.Substring(0, cut) : name;

            bool transparent = m.GetFloat("_Surface") > 0.5f;
            var baseMap = m.GetTexture("_BaseMap");
            var scale = m.GetTextureScale("_BaseMap"); var offset = m.GetTextureOffset("_BaseMap");
            var baseC = m.GetColor("_BaseColor");
            float smooth = m.GetFloat("_Smoothness"), metal = m.GetFloat("_Metallic"), cull = m.GetFloat("_Cull");
            bool emissive = m.IsKeywordEnabled("_EMISSION");
            var emi = m.GetColor("_EmissionColor"); var emiMap = m.GetTexture("_EmissionMap");
            bool alphaSmooth = m.IsKeywordEnabled("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");

            if (transparent && baseMap == null)
            {
                // glass: rain on the windows and doors to the outside, clean indoors
                m.shader = glass;
                m.shaderKeywords = new string[0];
                // windows: half the grey tint, so lit rooms read warm from the street
                if (b.StartsWith("glass_window") || b.StartsWith("glass_door")) baseC.a *= 0.5f;
                m.SetColor("_BaseColor", baseC);
                m.SetFloat("_Rain", b.StartsWith("glass_window") || b.StartsWith("glass_door") ? 1f : 0f);
                m.SetFloat("_Reflection", b == "visor_smoke" ? 0.3f : 0.6f);
                m.SetTexture("_BrushTex", Brush());
                m.SetFloat("_Cull", cull);
                m.SetOverrideTag("RenderType", "Transparent");
                m.renderQueue = (int)RenderQueue.Transparent;
                EditorUtility.SetDirty(m);
                return;
            }

            m.shader = lit;
            m.shaderKeywords = new string[0];
            m.SetTexture("_BaseMap", baseMap);
            m.SetTextureScale("_BaseMap", scale); m.SetTextureOffset("_BaseMap", offset);
            // Ren's navy carpet (#53657E, his room only) went near-black under the warm lamp
            // (complementary colours) right where the player searches the floor: a dustier,
            // lighter blue keeps his blue room and reads under warm light
            if (b == "int_carpet_blue") baseC *= new Color(1.55f, 1.45f, 1.25f, 1f);
            m.SetColor("_BaseColor", baseC);
            m.SetTexture("_BrushTex", Brush());
            // The Default's material values (01_Style Saves / M_Wall)
            m.SetColor("_ShadowColor", new Color(1f, 0.88f, 0.8f));
            m.SetFloat("_ShadowSaturation", 1.15f);
            m.SetColor("_HighlightColor", new Color(1f, 0.95f, 0.82f));
            m.SetFloat("_AmbientStrength", 1f);
            m.SetFloat("_RampThreshold", 0.22f); m.SetFloat("_RampSoftness", 0.08f);
            m.SetFloat("_HotThreshold", 0.8f); m.SetFloat("_HotStrength", 0.2f);
            m.SetFloat("_LightBands", 4f); m.SetFloat("_BandSoftness", 0.18f);
            m.SetFloat("_BrushScale", 1.2f); m.SetFloat("_BrushStrength", 0.24f); m.SetFloat("_PaintVariation", 0.14f);
            m.SetFloat("_TexDetail", baseMap != null ? Detail(b) : 1f);

            float sheen = metal > 0.5f ? 0.55f : (baseMap == null && smooth > 0.7f ? 0.3f : 0f);
            m.SetFloat("_SheenFromAlpha", 0f);
            if (baseMap != null && alphaSmooth) { sheen = 0.35f; m.SetFloat("_SheenFromAlpha", 1f); }
            float reflect = 0f;
            if (b == "mirror") reflect = 0.85f;
            else if (b == "mirror_old") reflect = 0.72f;
            else if (b == "chrome") { reflect = 0.45f; sheen = 0.7f; }
            m.SetFloat("_Sheen", sheen);
            m.SetFloat("_Reflect", reflect);

            var rain = Rain.TryGetValue(b, out var rv) ? rv : (0.5f, 0f);
            m.SetFloat("_Wetness", rain.Item1);
            m.SetFloat("_Puddles", rain.Item2);
            m.SetFloat("_Crisp", Legible.Contains(b) ? 0.85f : 0f);
            m.SetFloat("_WindowCut", b == "ext_siding" ? 1f : 0f);

            if (emissive)
            {
                m.SetColor("_EmissionColor", emi);
                m.SetTexture("_EmissionMap", emiMap != null ? emiMap : Texture2D.whiteTexture);
            }
            else m.SetColor("_EmissionColor", Color.black);
            m.SetFloat("_Cull", cull);

            if (transparent)
            {
                // alpha decals: labels, the scorch mark, the water stain
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_SrcBlendA", (float)BlendMode.One); m.SetFloat("_DstBlendA", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0f);
                m.SetOverrideTag("RenderType", "Transparent");
                m.renderQueue = (int)RenderQueue.Transparent;
                m.SetShaderPassEnabled("ShadowCaster", false);
                m.SetShaderPassEnabled("DepthOnly", false);
            }
            else
            {
                m.SetFloat("_Surface", 0f);
                m.SetFloat("_SrcBlend", (float)BlendMode.One); m.SetFloat("_DstBlend", (float)BlendMode.Zero);
                m.SetFloat("_SrcBlendA", (float)BlendMode.One); m.SetFloat("_DstBlendA", (float)BlendMode.Zero);
                m.SetFloat("_ZWrite", 1f);
                m.SetOverrideTag("RenderType", "Opaque");
                m.renderQueue = (int)RenderQueue.Geometry;
                m.SetShaderPassEnabled("ShadowCaster", true);
                m.SetShaderPassEnabled("DepthOnly", true);
            }
            EditorUtility.SetDirty(m);
        }
    }
}
