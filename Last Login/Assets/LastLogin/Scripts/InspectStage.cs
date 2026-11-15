using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace LastLogin
{
    /// The item viewer's 3D view (Pickup.inspect3D -- Ren's headset): instead of a flat picture,
    /// the object itself, turning slowly under studio light, rendered into a texture the viewer
    /// shows. A copy of its meshes stands on a little stage far under the house; its own key, fill
    /// and rim lights reach only the stage's rendering layer, and its camera sees only the stage's
    /// layer -- nothing of the house in it, nothing of it in the house. The camera has the house's
    /// renderer, so the brush filter and the grade paint it like the rest of the game.
    /// The key is the stage's sun: Painterly/Lit's point-lamp loop lit nothing here (the house's
    /// dark ghost, while URP/Lit took the same lamps), its main-light ramp does -- so while this
    /// camera renders, RenderSettings.sun is the key (masked to the stage's layer), then the
    /// house's dusk light again.
    public class InspectStage : MonoBehaviour
    {
        static InspectStage stage;
        public const int Layer = 30;                       // the camera's culling layer
        public const uint RenderLayer = 1u << 5;           // the stage lights' rendering layer
        static readonly Vector3 Place = new Vector3(0f, -200f, 0f);
        const float TurnSpeed = 16f;                       // degrees a second

        Camera cam;
        Light key;
        Light houseSun;
        Transform turn;
        // behind it, a soft pool of warm grey light (a black object reads against it), fading to
        // the backdrop colour at its edge
        MeshRenderer pool;
        Texture2D poolTex;
        RenderTexture rt;
        float yaw;

        /// The texture of `source` turning (its meshes copied; its back toward the camera first).
        public static RenderTexture Show(GameObject source)
        {
            if (!stage)
            {
                var go = new GameObject("Inspect stage");
                go.transform.position = Place;
                stage = go.AddComponent<InspectStage>();
                stage.Build();
            }
            stage.Load(source);
            stage.gameObject.SetActive(true);
            return stage.rt;
        }

        public static void Hide()
        {
            if (!stage) return;
            if (Application.isPlaying) Destroy(stage.gameObject); else DestroyImmediate(stage.gameObject);
            stage = null;
        }

        /// Editor snapshots: turned to `yaw`, drawn now (edit mode doesn't render cameras by itself).
        public static void RenderNow(float yaw = 0f)
        {
            if (!stage || !stage.cam) return;
            stage.yaw = yaw; stage.turn.localRotation = Quaternion.Euler(0f, yaw, 0f);
            stage.cam.Render();
            stage.cam.Render();   // second pass, as Snap: the first one's lighting hadn't settled
        }

        void Build()
        {
            rt = new RenderTexture(1024, 1024, 24, RenderTextureFormat.ARGB32) { name = "inspect", antiAliasing = 1 };
            var cg = new GameObject("Inspect camera");
            cg.transform.SetParent(transform, false);
            cam = cg.AddComponent<Camera>();
            cam.cullingMask = 1 << Layer;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.03f, 0.02f, 0.035f);   // after the grade, near the viewer's dusk-plum dim
            cam.fieldOfView = 28f; cam.nearClipPlane = 0.03f; cam.farClipPlane = 10f;
            cam.allowHDR = true; cam.allowMSAA = false;
            cam.targetTexture = rt;
            var data = cg.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.renderShadows = false;
            // studio light: a warm key from the upper left of the camera (the stage's sun), a cool
            // fill from the right and a rim behind (point lamps, short reach, for the gloss)
            var kg = new GameObject("Key");
            kg.transform.SetParent(transform, false);
            kg.transform.rotation = Quaternion.Euler(38f, 32f, 0f);   // from the camera's upper left
            key = kg.AddComponent<Light>();
            key.type = LightType.Directional; key.color = new Color(1f, 0.92f, 0.82f); key.intensity = 1.7f;
            key.shadows = LightShadows.None;
            key.renderingLayerMask = (int)RenderLayer;
            Lamp("Fill", new Vector3(0.85f, 0.15f, -0.5f), new Color(0.62f, 0.7f, 0.95f), 1.1f);
            Lamp("Rim", new Vector3(0.25f, 0.65f, 0.9f), new Color(0.9f, 0.92f, 1f), 3.5f);
            RenderPipelineManager.beginCameraRendering += Begin;
            RenderPipelineManager.endCameraRendering += End;
            turn = new GameObject("Turn").transform;
            turn.SetParent(transform, false);
        }

        void Lamp(string name, Vector3 at, Color c, float intensity)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = at;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.range = 3f; l.color = c; l.intensity = intensity;
            l.shadows = LightShadows.None;
            l.renderingLayerMask = (int)RenderLayer;
        }

        void Begin(ScriptableRenderContext ctx, Camera c)
        {
            if (c != cam) return;
            houseSun = RenderSettings.sun;
            RenderSettings.sun = key;
        }

        void End(ScriptableRenderContext ctx, Camera c)
        {
            if (c != cam) return;
            RenderSettings.sun = houseSun;
        }

        void Load(GameObject source)
        {
            for (int i = turn.childCount - 1; i >= 0; i--)
            {
                var ch = turn.GetChild(i).gameObject;
                if (Application.isPlaying) Destroy(ch); else DestroyImmediate(ch);
            }
            Pool(source);
            // the meshes, where they sit in the object (not the sheen's overlay)
            var holder = new GameObject("Model").transform;
            holder.SetParent(turn, false);
            var root = source.transform;
            var bounds = new Bounds();
            bool any = false;
            foreach (var mf in source.GetComponentsInChildren<MeshFilter>(true))
            {
                var mr = mf.GetComponent<MeshRenderer>();
                if (!mr || !mf.sharedMesh || mf.GetComponentInParent<Sheen>(true)) continue;
                var go = new GameObject(mf.name) { layer = Layer };
                go.transform.SetParent(holder, false);
                var m = root.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                go.transform.localPosition = m.GetColumn(3);
                go.transform.localRotation = m.rotation;
                go.transform.localScale = m.lossyScale;
                go.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterials = Glossed(mr.sharedMaterials);
                r.renderingLayerMask = 1u | RenderLayer;   // the default bit too: the renderer draws only defined layers
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                var b = mf.sharedMesh.bounds;
                foreach (var corner in Corners(b))
                {
                    var p = m.MultiplyPoint3x4(corner);
                    if (!any) { bounds = new Bounds(p, Vector3.zero); any = true; } else bounds.Encapsulate(p);
                }
            }
            // turn about its middle; the camera a little above, far enough to hold all of it
            holder.localPosition = -bounds.center;
            float radius = Mathf.Max(0.05f, bounds.extents.magnitude);
            float dist = radius / Mathf.Sin(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * 1.1f;   // the slot's edges fade: room round it
            // from behind and a little above (the headset: its boards); a flat thing lying down (Dad's
            // coiled cable) from well above, or it's seen edge on
            float flat = bounds.size.y / Mathf.Max(0.001f, Mathf.Max(bounds.size.x, bounds.size.z));
            var dir = Quaternion.Euler(flat < 0.3f ? 50f : 16f, 0f, 0f) * Vector3.back;
            cam.transform.localPosition = dir * dist;
            cam.transform.LookAt(transform.position);
            // the pool: a disc square to the camera, well behind the object, filling the view
            if (pool)
            {
                float back = dist * 0.9f;
                pool.transform.position = transform.position + cam.transform.forward * back;
                pool.transform.rotation = cam.transform.rotation;
                float h = 2f * (dist + back) * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
                pool.transform.localScale = new Vector3(h, h, 1f);
            }
            yaw = 0f;
            turn.localRotation = Quaternion.identity;
        }

        readonly System.Collections.Generic.Dictionary<Material, Material> glossed = new System.Collections.Generic.Dictionary<Material, Material>();

        /// The copy's materials: a near-black one (the helmet's shell) gets a little lift and its
        /// full painted sheen, so the studio light draws its gloss -- black on black read as a
        /// flat disc. The rest as they are.
        Material[] Glossed(Material[] mats)
        {
            var o = new Material[mats.Length];
            for (int i = 0; i < mats.Length; i++)
            {
                var m = mats[i];
                o[i] = m;
                if (!m || !m.shader || m.shader.name != "Painterly/Lit" || !m.HasProperty("_BaseColor")) continue;
                var c = m.GetColor("_BaseColor");
                if (c.r * 0.2126f + c.g * 0.7152f + c.b * 0.0722f > 0.08f || m.GetTexture("_BaseMap")) continue;
                if (!glossed.TryGetValue(m, out var g))
                {
                    g = new Material(m) { name = m.name + " (inspect)" };
                    g.SetColor("_BaseColor", new Color(0.11f, 0.11f, 0.125f, c.a));
                    if (g.HasProperty("_Sheen")) g.SetFloat("_Sheen", 0.42f);   // (0.65 painted a pale patch on the shell)
                    if (g.HasProperty("_SheenFromAlpha")) g.SetFloat("_SheenFromAlpha", 0f);
                    glossed[m] = g;
                }
                o[i] = g;
            }
            return o;
        }

        /// The backdrop's pool (once): the object's own painted material, black, glowing through
        /// a radial gradient -- a material the player build already has.
        void Pool(GameObject source)
        {
            if (pool) return;
            Material like = null;
            foreach (var r in source.GetComponentsInChildren<MeshRenderer>(true))
                foreach (var m in r.sharedMaterials)
                    if (!like && m && m.shader && m.shader.name == "Painterly/Lit") like = m;
            if (!like) return;
            const int N = 256;
            poolTex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "inspect pool" };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float dx = (x + 0.5f) / N - 0.5f, dy = (y + 0.5f) / N - 0.47f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy) / 0.5f;
                    // broad and soft, no rim (user, 2026-11-14: "more diffused" -- it fell to nothing
                    // over its last third, a disc's edge round the object); the viewer's round fade
                    // (UiRadialFade) takes the rest out into the room
                    byte v = (byte)(255f * 0.9f * Mathf.Exp(-d * d * 1.8f) * (1f - LastLogin.PaintKit.Smooth(0.55f, 1f, d)));
                    px[y * N + x] = new Color32(v, v, v, 255);
                }
            poolTex.SetPixels32(px); poolTex.Apply();
            var mat = new Material(like) { name = "inspect pool" };
            mat.SetColor("_BaseColor", Color.black);
            mat.SetTexture("_BaseMap", Texture2D.whiteTexture);
            mat.SetColor("_EmissionColor", new Color(0.9f, 0.74f, 0.72f));
            mat.SetTexture("_EmissionMap", poolTex);
            mat.SetFloat("_Crisp", 1f);
            var go = new GameObject("Pool") { layer = Layer };
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            pool = go.AddComponent<MeshRenderer>();
            pool.sharedMaterial = mat;
            pool.renderingLayerMask = 1u | RenderLayer;
            pool.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        static Vector3[] Corners(Bounds b)
        {
            var c = new Vector3[8];
            for (int i = 0; i < 8; i++)
                c[i] = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
            return c;
        }

        void Update()
        {
            if (DevPause.Paused) return;
            // a slow, steady turn: the boards first, then round past the visor
            yaw += TurnSpeed * Time.unscaledDeltaTime;
            turn.localRotation = Quaternion.Euler(0f, yaw, 0f);
        }

        void OnDestroy()
        {
            RenderPipelineManager.beginCameraRendering -= Begin;
            RenderPipelineManager.endCameraRendering -= End;
            foreach (var g in glossed.Values) if (g) { if (Application.isPlaying) Destroy(g); else DestroyImmediate(g); }
            if (poolTex) { if (Application.isPlaying) Destroy(poolTex); else DestroyImmediate(poolTex); }
            if (rt) { rt.Release(); if (Application.isPlaying) Destroy(rt); else DestroyImmediate(rt); }
        }
    }
}
