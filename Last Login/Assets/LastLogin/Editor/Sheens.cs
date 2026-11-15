using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace LastLogin.Build
{
    /// Every takeable thing in the world gets its sheen (runtime: Sheen): a child sharing the
    /// item's mesh, every submesh in Painterly/Sheen. Runs after Style (the overlay isn't URP/Lit,
    /// Style leaves it alone) and before the probes bake (it starts off, so no probe sees it).
    /// The material is a saved asset: in a player Shader.Find finds nothing unless a scene
    /// material uses the shader.
    public static class Sheens
    {
        /// A ring `size` metres across round the item's middle, and a very small soft lamp a little
        /// out from it, the room's side (at 0.55, range 1.1 they blew out the whole desk).
        static void AddAccent(Pickup p, Material glow, Vector2 size, float lampLevel, float lampRange)
        {
            var mr0 = p.GetComponent<Renderer>();
            var col = p.GetComponent<Collider>();
            var at = col ? col.bounds.center : mr0.bounds.center;
            var root = new GameObject("Accent");
            root.transform.SetParent(p.transform, false);
            root.transform.position = at;
            var halo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(halo.GetComponent<Collider>());
            halo.name = "Ring";
            halo.transform.SetParent(root.transform, false);
            halo.transform.localPosition = Vector3.zero;
            halo.transform.localScale = new Vector3(size.x, size.y, 1f);
            var mr = halo.GetComponent<MeshRenderer>();
            mr.sharedMaterial = glow;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            mr.enabled = false;
            var lamp = new GameObject("Lamp").AddComponent<Light>();
            lamp.transform.SetParent(root.transform, false);
            lamp.transform.position = at + p.transform.rotation * new Vector3(0f, 0.04f, 0.28f);   // out into the room
            lamp.type = LightType.Point; lamp.range = lampRange; lamp.color = new Color(1f, 0.84f, 0.58f); lamp.shadows = LightShadows.None;
            lamp.intensity = 0f; lamp.enabled = false;
            var a = root.AddComponent<Accent>();
            a.item = p; a.lamp = lamp; a.halo = mr;
            a.ring = 0.3f; a.light = lampLevel;
        }

        public static void Build()
        {
            var mat = new Material(Shader.Find("Painterly/Sheen")) { name = "sheen" };
            AssetDatabase.CreateAsset(mat, $"{Builder.GenDir}/sheen.mat");
            int n = 0;
            void Add(MeshFilter mf)
            {
                GameObjectUtility.SetStaticEditorFlags(mf.gameObject, 0);   // a batched mesh isn't the one the overlay copies
                var go = new GameObject("Sheen");
                go.transform.SetParent(mf.transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                var mr = go.AddComponent<MeshRenderer>();
                var mats = new Material[mf.sharedMesh.subMeshCount];
                for (int i = 0; i < mats.Length; i++) mats[i] = mat;
                mr.sharedMaterials = mats;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                mr.lightProbeUsage = LightProbeUsage.Off;
                mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
                mr.enabled = false;
                var s = go.AddComponent<Sheen>();
                s.overlay = mr;
                s.phase = n * 1.7f;   // the items in a room take turns
                n++;
            }
            foreach (var p in Object.FindObjectsByType<Pickup>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID))
            {
                var mf = p.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;   // the torch: inventory only
                Add(mf);
            }
            // Ren's door, as the walk's task (instructions P12b)
            var ren = GameObject.Find("Ren's door");
            if (ren && ren.GetComponentInChildren<MeshFilter>() is MeshFilter renLeaf && renLeaf.sharedMesh) Add(renLeaf);
            // the fuse box's door invites the eye the same way (instructions P8)
            foreach (var box in Object.FindObjectsByType<FuseBox>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID))
                if (box.door && box.door.GetComponentInChildren<MeshFilter>() is MeshFilter leaf && leaf.sharedMesh) Add(leaf);
            Debug.Log($"[Build] sheen on {n} takeable items");

            // the stronger signifier, on the two small things easiest to miss (instructions P16, P18a)
            var glow = new Material(Shader.Find("Painterly/Glow")) { name = "accent_glow" };
            AssetDatabase.CreateAsset(glow, $"{Builder.GenDir}/accent_glow.mat");
            foreach (var p in Object.FindObjectsByType<Pickup>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID))
                if (p.id == "ren_note" || p.id == "cream_book")
                    AddAccent(p, glow, p.id == "ren_note" ? new Vector2(0.27f, 0.27f) : new Vector2(0.3f, 0.56f), p.id == "ren_note" ? 0.1f : 0.16f, p.id == "ren_note" ? 0.5f : 0.75f);
        }
    }
}
