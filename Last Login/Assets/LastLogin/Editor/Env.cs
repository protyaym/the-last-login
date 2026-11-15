using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace LastLogin.Build
{
    /// Alder Street: lawn, driveway, front walk, sidewalk, street, a sodium street lamp, the
    /// mailbox and the neighbours (Neighborhood). Sky, light, fog and post-processing are the art style's (Style.cs).
    public static class Env
    {
        public static void Build(Transform root)
        {
            var g = Builder.Group("Environment", root);
            var grass = MatLib.Get("ext_grass");
            var conc = MatLib.Get("ext_sidewalk");
            var asph = MatLib.Get("ext_asphalt");
            var curb = MatLib.Get("ext_concrete");

            // lawn with a hole under the house (the basement lives there)
            var mb = new MB();
            const float E = 70f;
            float hx0 = -4.42f, hx1 = 4.42f, hz0 = -3.50f, hz1 = 3.51f;
            void G(float x0, float x1, float z0, float z1) => mb.Face(grass, Vector3.zero, Vector3.right, Vector3.forward, x0, x1, z0, z1);
            // raise the lawn 1 mm so the model's foundation meets it cleanly
            mb.Push(new Vector3(0, 0.0f, 0));
            G(-E, E, hz1, 13.4f); G(-E, E, -E, hz0); G(-E, hx0, hz0, hz1); G(hx1, E, hz0, hz1);
            G(-E, E, 23.5f, E);
            mb.Pop();
            Builder.Obj(mb, "Lawn", g, true, false);

            // paths (slightly raised slabs)
            mb = new MB();
            mb.BoxMin(new Vector3(-E, 0.0f, 13.4f), new Vector3(E, 0.06f, 15.0f), conc);           // sidewalk
            mb.BoxMin(new Vector3(-0.65f, 0.0f, 5.55f), new Vector3(0.65f, 0.035f, 13.4f), conc);  // front walk
            mb.BoxMin(new Vector3(6.85f, 0.0f, 0.95f), new Vector3(9.55f, 0.03f, 13.4f), conc);   // driveway
            mb.BoxMin(new Vector3(6.85f, 0.0f, 13.4f), new Vector3(9.55f, 0.03f, 15.0f), conc);
            Builder.Obj(mb, "Paths", g, true, false);

            mb = new MB();
            mb.BoxMin(new Vector3(-E, -0.02f, 15.15f), new Vector3(E, 0.0f, 23.5f), asph);
            mb.BoxMin(new Vector3(-E, 0.0f, 15.0f), new Vector3(E, 0.14f, 15.15f), curb);
            mb.BoxMin(new Vector3(-E, 0.0f, 23.5f), new Vector3(E, 0.14f, 23.65f), curb);
            // faded centre line dashes
            var paint = MatLib.Tint("ext_concrete", new Color(0.85f, 0.75f, 0.35f), "roadpaint");
            for (float x = -E; x < E; x += 6f) mb.BoxMin(new Vector3(x, 0.0f, 19.25f), new Vector3(x + 3f, 0.004f, 19.37f), paint);
            Builder.Obj(mb, "Street", g, true, false);

            StreetLamp(g, new Vector3(-7.5f, 0, 14.6f));
            Landscape(Builder.Group("Landscaping", g));
            Mailbox(g, new Vector3(1.3f, 0, 13.2f));
            Neighborhood.Build(Builder.Group("Neighbourhood", g));

            // sky, dusk light, shadow colours, fog and grade: Style.Build (The Default, at dusk)
        }

        // ------------------------------------------------------------------ landscaping

        /// A lumpy foliage mass: a sphere grid pushed in and out by layered noise.
        public static void Blob(MB mb, Vector3 c, Vector3 r, Material m, int seed, int nu = 22, int nv = 14)
        {
            var P = new Vector3[nu + 1, nv + 1]; var T = new Vector2[nu + 1, nv + 1];
            float o = seed * 7.13f;
            for (int i = 0; i <= nu; i++)
                for (int j = 0; j <= nv; j++)
                {
                    float a = i / (float)nu * Mathf.PI * 2, b = Mathf.Lerp(-Mathf.PI / 2, Mathf.PI / 2, j / (float)nv);
                    Vector3 d = new Vector3(Mathf.Cos(b) * Mathf.Cos(a), Mathf.Sin(b), Mathf.Cos(b) * Mathf.Sin(a));
                    float n = Mathf.PerlinNoise(d.x * 1.7f + o, d.z * 1.7f + d.y * 0.9f + o) * 0.35f + Mathf.PerlinNoise(d.x * 4.1f + o, d.y * 4.1f - d.z + o) * 0.15f;
                    if (i == nu) n = Mathf.PerlinNoise(1.7f + o, 0.9f * d.y + o) * 0.35f + Mathf.PerlinNoise(4.1f + o, 4.1f * d.y + o) * 0.15f;
                    Vector3 p = Vector3.Scale(d, r) * (0.82f + n);
                    P[i, j] = c + p;
                    T[i, j] = new Vector2(a * 0.6f * Mathf.Max(r.x, r.z), b * r.y);
                }
            // seam: copy the first column so the surface closes
            for (int j = 0; j <= nv; j++) P[nu, j] = P[0, j];
            mb.Grid(m, P, T, true);
        }

        internal static void Tree(Transform g, Vector3 p, float h, int seed, bool solid = true)
        {
            var bark = MatLib.Get("mat_bark");
            var leaves = MatLib.Get("mat_leaves");
            var rng = new System.Random(seed);
            var mb = new MB();
            mb.Lathe(p, new[] { new Vector2(0.28f, 0), new Vector2(0.2f, 0.25f), new Vector2(0.16f, h * 0.45f), new Vector2(0.1f, h * 0.7f), new Vector2(0.0f, h * 0.72f) }, bark, 14);
            var canopy = new List<Vector3>();
            for (int i = 0; i < 6; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2, y0 = h * (0.35f + 0.08f * i);
                Vector3 s = p + Vector3.up * y0;
                Vector3 e = s + new Vector3(Mathf.Cos(a), 0.9f + (float)rng.NextDouble() * 0.5f, Mathf.Sin(a)) * (1.2f + (float)rng.NextDouble());
                mb.Tube(new[] { s, Vector3.Lerp(s, e, 0.5f) + Vector3.up * 0.15f, e }, 0.07f - i * 0.006f, bark, 8);
                canopy.Add(e);
            }
            Builder.Obj(mb, "Tree trunk", g, solid, solid);   // (the neighbours' trees cast no shadow: Neighborhood)
            var fm = new MB();
            int nu = solid ? 22 : 12, nv = solid ? 14 : 8;   // the neighbours': fewer triangles
            Blob(fm, p + Vector3.up * h * 0.8f, new Vector3(2.4f, 1.9f, 2.4f), leaves, seed, nu, nv);
            for (int i = 0; i < canopy.Count; i++)
                Blob(fm, canopy[i] + Vector3.up * 0.3f, new Vector3(1.3f, 1.0f, 1.3f) * (0.8f + (float)rng.NextDouble() * 0.4f), leaves, seed * 10 + i, nu, nv);
            Builder.Obj(fm, "Tree canopy", g, false, solid);
        }

        static void Landscape(Transform g)
        {
            Tree(g, new Vector3(-8.5f, 0, 8.5f), 7.5f, 3);
            Tree(g, new Vector3(5.2f, 0, 9.8f), 6.5f, 5);
            Tree(g, new Vector3(-6.5f, 0, -10.5f), 8f, 7);
            Tree(g, new Vector3(12.5f, 0, -6f), 7f, 9);
            // foundation shrubs along the front and the side
            var leaves = MatLib.Get("mat_leaves");
            var mb = new MB();
            int k = 0;
            foreach (var x in new[] { -4.1f, -3.4f, -2.7f, -2.0f, 2.0f, 2.7f, 3.4f, 4.1f })
                Blob(mb, new Vector3(x, 0.35f, 3.95f), new Vector3(0.42f, 0.45f, 0.38f), leaves, 20 + k++);
            foreach (var z in new[] { 2.8f, 1.9f })
                Blob(mb, new Vector3(-4.85f, 0.35f, z), new Vector3(0.38f, 0.42f, 0.42f), leaves, 20 + k++);
            Builder.Obj(mb, "Shrubs", g, false);
            // mulch bed under the shrubs
            var mulch = MatLib.Tint("ext_concrete", new Color(0.35f, 0.22f, 0.14f), "mulch", 0.05f);
            var bed = new MB();
            bed.BoxMin(new Vector3(-4.45f, 0, 3.5f), new Vector3(-1.55f, 0.02f, 4.4f), mulch);
            bed.BoxMin(new Vector3(1.55f, 0, 3.5f), new Vector3(4.45f, 0.02f, 4.4f), mulch);
            Builder.Obj(bed, "Planting beds", g, false, false);
            // wooden privacy fence around the back yard
            var wood = MatLib.Tint("mat_lumber", new Color(0.7f, 0.68f, 0.62f), "fence", 0.08f);
            var f = new MB();
            void Run(Vector3 a, Vector3 b)
            {
                Vector3 d = b - a; float L = d.magnitude; d /= L;
                int n = Mathf.CeilToInt(L / 0.15f);
                for (int i = 0; i < n; i++)
                {
                    Vector3 c = a + d * (i + 0.5f) * L / n;
                    f.Push(c, Quaternion.LookRotation(Vector3.Cross(d, Vector3.up)));
                    f.Box(new Vector3(0, 0.9f + (i % 2) * 0.01f, 0), new Vector3(0.14f, 1.8f, 0.02f), wood);
                    f.Pop();
                }
                for (float t = 0; t <= L; t += 2.4f)
                {
                    Vector3 c = a + d * t;
                    f.Box(c + new Vector3(0, 0.95f, 0) - Vector3.Cross(d, Vector3.up) * 0.05f, new Vector3(0.09f, 1.9f, 0.09f), wood);
                }
            }
            Run(new Vector3(-12f, 0, -14f), new Vector3(10f, 0, -14f));
            Run(new Vector3(-12f, 0, -14f), new Vector3(-12f, 0, -1f));
            Run(new Vector3(10f, 0, -14f), new Vector3(10f, 0, -1f));
            Builder.Obj(f, "Fence", g, true);
        }

        internal static void StreetLamp(Transform g, Vector3 p, bool shadows = true)
        {
            var iron = MatLib.Get("mat_iron");
            var mb = new MB();
            mb.Cyl(p, 0.11f, 0.35f, iron, 16);
            mb.Cyl(p + Vector3.up * 0.35f, 0.07f, 5.6f, iron, 16, true, 0.05f);
            mb.Push(p + new Vector3(0, 5.9f, 0));
            mb.Tube(new[] { new Vector3(0, 0, 0), new Vector3(0, 0.25f, -0.2f), new Vector3(0, 0.3f, -0.9f), new Vector3(0, 0.28f, -1.5f) }, 0.035f, iron, 8);
            mb.Bevel(new Vector3(0, 0.22f, -1.6f), new Vector3(0.36f, 0.14f, 0.55f), 0.03f, iron);
            mb.Pop();
            Builder.Obj(mb, "StreetLamp", g, shadows, shadows);
            var lens = new MB();
            lens.Box(p + new Vector3(0, 6.08f, -1.6f), new Vector3(0.3f, 0.02f, 0.46f), MatLib.Emissive("sodium_lens", new Color(1f, 0.7f, 0.35f), new Color(6f, 3.2f, 1.1f)));
            Builder.Obj(lens, "StreetLamp_Lens", g, false, false);
            var lg = new GameObject("StreetLamp_Light");
            lg.transform.SetParent(g, false);
            lg.transform.position = p + new Vector3(0, 6.0f, -1.6f);
            lg.transform.rotation = Quaternion.Euler(90, 0, 0);
            var l = lg.AddComponent<Light>();
            l.type = LightType.Spot;
            l.spotAngle = 120f; l.innerSpotAngle = 60f;
            l.range = 18f; l.intensity = 9f;
            l.color = new Color(1f, 0.62f, 0.3f);
            l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
        }

        internal static void Mailbox(Transform g, Vector3 p, bool solid = true)
        {
            var wood = MatLib.Get("mat_lumber");
            var metal = MatLib.Tint("mat_shelf_grey", new Color(0.35f, 0.38f, 0.42f), "mailbox");
            var flag = MatLib.Solid("mailbox_flag", new Color(0.55f, 0.08f, 0.06f), 0.4f);
            var mb = new MB();
            mb.Box(p + new Vector3(0, 0.55f, 0), new Vector3(0.09f, 1.1f, 0.09f), wood);
            mb.Box(p + new Vector3(0, 1.12f, 0.05f), new Vector3(0.14f, 0.04f, 0.5f), wood);
            mb.Push(p + new Vector3(0, 1.14f, 0.05f), Quaternion.Euler(90, 0, 0));
            // tunnel shape: box body + half cylinder top
            mb.Pop();
            mb.Box(p + new Vector3(0, 1.22f, 0.05f), new Vector3(0.17f, 0.16f, 0.46f), metal);
            mb.Push(p + new Vector3(0, 1.30f, 0.05f - 0.23f), Quaternion.Euler(90, 0, 0));
            mb.Lathe(Vector3.zero, new[] { new Vector2(0.085f, 0), new Vector2(0.085f, 0.46f) }, metal, 20, false);
            mb.Pop();
            mb.Box(p + new Vector3(0.095f, 1.28f, 0.1f), new Vector3(0.01f, 0.2f, 0.035f), flag);
            Builder.Obj(mb, "Mailbox", g, solid, solid);
        }
    }
}
