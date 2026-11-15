using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace LastLogin.Build
{
    /// Light leaking out of Ren's door, ajar "just an inch" (runtime: DoorSpill). Chapter 1's
    /// guide on the landing: the one cool colour among the warm hall lamps, pointing at the door.
    public static class Spill
    {
        static readonly Color Phosphor = new Color(0.60f, 0.93f, 0.88f);   // Ren's screen (ren_screen), a touch bluer and greyer

        /// wallX: the landing face of the door's wall; latchZ: the slit between the leaf's latch
        /// edge and the jamb; z0..z1: the doorway; floor: the landing floor.
        public static void Build(Transform parent, Door door, float wallX, float latchZ, float z0, float z1, float floor)
        {
            var root = new GameObject("Ren's door light spill");
            root.transform.SetParent(parent, false);
            var parts = new List<Renderer>();
            var strength = new List<float>();

            // the slit: a thin bright line standing in the gap (soft at the floor), and a faint
            // halo just in front of it that bleeds over the casing
            // (brightest low down, where the desk and the screen are; a neon tube at 1.3 read as
            // a prop, not as light)
            Part(root.transform, "Slit", parts, strength, 0.5f, 0.5f, 0.06f, 1f,
                 Vertical(new Vector3(wallX - 0.004f, floor + 0.01f, latchZ), 0.026f, 1.98f));
            Part(root.transform, "Slit halo", parts, strength, 0.2f, 0.7f, 0.15f, 1f,
                 Vertical(new Vector3(wallX + 0.02f, floor + 0.01f, latchZ), 0.2f, 1.9f));
            // under the door: a low glow on the carpet the length of the leaf, fading out onto
            // the landing
            Part(root.transform, "Under the door", parts, strength, 0.35f, 1.8f, 0.02f, 0.35f,
                 Flat(new Vector3(wallX, floor + 0.012f, (z0 + z1) / 2f), Vector3.right, Vector3.forward, Mathf.Abs(z1 - z0) - 0.04f, Mathf.Abs(z1 - z0) - 0.04f, 0.38f));
            // the wedge across the landing floor from the slit, the narrow end at the door
            // (leading lines point to their apex). A 2 cm slit in a 10 cm wall only passes light
            // within ~11 degrees of square: it runs straight out across the landing.
            var w = Part(root.transform, "Floor wedge", parts, strength, 0.3f, 1.4f, 0.03f, 0.9f,
                 Flat(Vector3.zero, Vector3.forward, Vector3.right, 0.03f, 0.5f, 1.45f));
            w.transform.position = new Vector3(wallX, floor + 0.013f, latchZ + 0.01f);
            w.transform.rotation = Quaternion.LookRotation(new Vector3(1f, 0f, 0.05f).normalized, Vector3.up);

            var spill = root.AddComponent<DoorSpill>();
            spill.door = door;
            spill.parts = parts.ToArray();
            spill.intensity = strength.ToArray();
            spill.wedge = w.transform;
        }

        static GameObject Part(Transform parent, string name, List<Renderer> parts, List<float> strength, float intensity, float fall, float soft, float edge, Mesh mesh)
        {
            var mat = new Material(Shader.Find("Painterly/LightSpill")) { name = "spill_" + name.Replace(" ", "_").ToLowerInvariant() };
            mat.SetColor("_Color", Phosphor);
            intensity *= 1.4f;   // (instructions P12b: more of a pull toward his door)
            mat.SetFloat("_Intensity", intensity);   // the ajar state, so edit-mode snapshots show it
            mat.SetFloat("_Fall", fall);
            mat.SetFloat("_Soft", soft);
            mat.SetFloat("_Edge", edge);
            AssetDatabase.CreateAsset(mat, $"{Builder.GenDir}/{mat.name}.mat");
            mesh.name = "Spill " + name;
            Builder.SaveMesh(mesh);
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            parts.Add(mr);
            strength.Add(intensity);
            return go;
        }

        /// An upright strip in the x = const plane centred on `bottom` (z across, y up):
        /// u across the strip, v up from the floor.
        static Mesh Vertical(Vector3 bottom, float width, float height)
        {
            var m = new Mesh();
            float h = width / 2f;
            m.vertices = new[] { bottom + new Vector3(0, 0, -h), bottom + new Vector3(0, 0, h), bottom + new Vector3(0, height, -h), bottom + new Vector3(0, height, h) };
            m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
            m.triangles = new[] { 0, 2, 1, 1, 2, 3 };
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        /// A flat trapezoid on the floor from `start` along `along`, `across` sideways: width w0 at
        /// the start, w1 at the far end, `length` long. u across, v along. Cut into strips so the
        /// across falloff doesn't kink along the diagonal.
        static Mesh Flat(Vector3 start, Vector3 along, Vector3 across, float w0, float w1, float length)
        {
            const int n = 12;
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int i = 0; i <= n; i++)
            {
                float f = i / (float)n, hw = Mathf.Lerp(w0, w1, f) / 2f;
                var c = start + along * (length * f);
                v.Add(c - across * hw); uv.Add(new Vector2(0, f));
                v.Add(c + across * hw); uv.Add(new Vector2(1, f));
                if (i > 0) { int a = (i - 1) * 2; t.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3 }); }
            }
            var m = new Mesh();
            m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }
    }
}
