using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace LastLogin.Build
{
    /// Light fixtures (mesh + light) for every room, the porch light, and the monitor glow in
    /// Ren's room (the "glowing light at the top" of the stairs in Chapter 1).
    public static class Lighting
    {
        public static readonly List<HouseLights.Fixture> Fixtures = new List<HouseLights.Fixture>();
        public static Light Sun;
        // Lamp colours per room (The Default's warm bulb #FFB46A family against the dusk outside;
        // each room's colour says something about who lived there).
        static readonly Color Warm = new Color(1f, 0.76f, 0.52f);       // hall, landing: home (The Default bulb family)
        static readonly Color Amber = new Color(1f, 0.71f, 0.45f);      // living / dining: the family room, warmest
        static readonly Color Neutral = new Color(1f, 0.82f, 0.64f);    // den
        static readonly Color Rose = new Color(1f, 0.80f, 0.72f);       // Chiro's room
        static readonly Color Muted = new Color(0.95f, 0.83f, 0.72f);   // parents' room: dimmer, greyer, absence
        static readonly Color Clean = new Color(1f, 0.93f, 0.86f);      // bathroom
        static readonly Color Bulb = new Color(1f, 0.70f, 0.42f);       // basement bare bulbs: deep amber
        static readonly Color Tube = new Color(0.90f, 1f, 0.92f);       // kitchen fluorescent: 90s cool-white over mint tile

        public static void Build(Transform root)
        {
            Fixtures.Clear();
            var g = Builder.Group("Lights", root);
            float GC = Interior.GC, UC = Interior.UC, JO = Interior.JOIST;

            Dome(g, "Hall light", new Vector3(0.70f, GC, 1.7f), 1.5f, 5.5f);
            Pendant(g, "Back hall light", new Vector3(-0.15f, GC, -1.25f), 0.35f, 1.1f, 4.5f);
            Chandelier(g, "Dining chandelier", new Vector3(-2.97f, GC, -1.05f));
            Dome(g, "Living room light", new Vector3(-2.65f, GC, 1.6f), 1.7f, 6.5f, Amber);
            Dome(g, "Den light", new Vector3(2.87f, GC, 1.45f), 1.6f, 6f, Neutral);
            Fluorescent(g, "Kitchen light", new Vector3(2.65f, GC, -1.9f), 1.25f, 1.5f, 6.5f);
            Pendant(g, "Nook pendant", new Vector3(0.58f, GC, -2.68f), 0.6f, 0.9f, 4f);

            Dome(g, "Landing light", new Vector3(-0.1f, UC, -1.0f), 1.3f, 5f);
            // the room the player searches for clues: brighter than the rest upstairs (was 1.25,
            // dimmed for the monitor's glow -- readability of the clues comes first); its dark
            // corners also get a shadow-fill lift and a dormer fill (Style.RoomLifts)
            Dome(g, "Ren's room light", new Vector3(-2.2f, UC, -1.3f), 1.65f, 7.5f);
            Dome(g, "Chiro's room light", new Vector3(2.55f, UC, 0.25f), 1.3f, 5.5f, Rose);
            Dome(g, "Parents' room light", new Vector3(2.1f, UC, -1.8f), 1.2f, 6f, Muted);
            // over the open floor, not the tub: right above the shower rod (z -2.27) the rod and
            // curtain threw huge hard shadows over the walls
            Dome(g, "Bathroom light", new Vector3(0.0f, UC, -1.85f), 1.0f, 4f, Clean);   // small, white tile: dimmer

            Bare(g, "Workshop bulb", new Vector3(-2.3f, JO, 1.8f), 1.6f, 6f);
            Bare(g, "Workshop bulb (rear)", new Vector3(-2.6f, JO, -1.0f), 1.2f, 5f);
            Bare(g, "Stair bulb", new Vector3(-0.5f, 0.55f, 2.9f), 0.9f, 4.5f);
            Bare(g, "Laundry bulb", new Vector3(2.4f, JO, 1.6f), 1.3f, 6f);
            Bare(g, "Storage bulb", new Vector3(2.4f, JO, -2.2f), 1.1f, 5f);
            Fluorescent(g, "Workbench tube", new Vector3(-2.6f, JO, 2.95f), 1.25f, 1.2f, 4.5f, true);

            // porch light: an old bulb on a bad contact, flickers; on the house's power like the rest
            // (dark with the power off in Chapter 1)
            var porch = PointLight(g, "Porch light", new Vector3(0.0f, 2.62f, 4.2f), Bulb, 1.3f, 7f, LightShadows.Soft, true);
            porch.gameObject.AddComponent<LightFlicker>();
            Fixtures.Add(new HouseLights.Fixture { light = porch, intensity = porch.intensity });

            // daylight (disabled at dusk): The Default's low warm sun (#FFD29A, 2.3)
            var sunGo = new GameObject("Sun");
            sunGo.transform.SetParent(g, false);
            sunGo.transform.rotation = Quaternion.Euler(37f, 150f, 0f);
            Sun = sunGo.AddComponent<Light>();
            Sun.type = LightType.Directional;
            Sun.color = new Color(1f, 0.824f, 0.604f);
            Sun.intensity = 2.3f;
            Sun.shadows = LightShadows.Soft;
            Sun.enabled = false;
        }

        public static Light PointLight(Transform g, string name, Vector3 p, Color c, float intensity, float range, LightShadows sh = LightShadows.Soft, bool mediumShadow = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(g, false);
            go.transform.position = p;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = c;
            l.intensity = intensity;
            l.range = range;
            l.shadows = sh;
            l.shadowNearPlane = 0.05f;
            l.shadowBias = 0.02f;
            l.shadowNormalBias = 0.3f;
            SetTier(go, mediumShadow ? UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium : UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierLow);
            return l;
        }

        /// URP refuses the property setter outside play mode; write the serialized field.
        public static void SetTier(GameObject go, int tier)
        {
            var ad = go.GetComponent<UniversalAdditionalLightData>() ?? go.AddComponent<UniversalAdditionalLightData>();
            var so = new UnityEditor.SerializedObject(ad);
            var p = so.FindProperty("m_AdditionalLightsShadowResolutionTier");
            if (p != null) { p.intValue = tier; so.ApplyModifiedPropertiesWithoutUndo(); }
        }

        static void Register(Light l, GameObject glow, Color emission)
        {
            var r = glow != null ? glow.GetComponent<Renderer>() : null;
            Fixtures.Add(new HouseLights.Fixture { light = l, glow = r, glowMaterial = 0, emission = emission, intensity = l.intensity });
        }

        static Material GlowMat(string key, Color emission)
        {
            var m = MatLib.Emissive(key, new Color(1f, 0.97f, 0.9f), emission);
            return m;
        }

        static void Dome(Transform g, string name, Vector3 at, float intensity, float range, Color? color = null)
        {
            var em = new Color(1.1f, 0.95f, 0.75f);
            var glass = GlowMat("fixture_glass_" + name.Replace(" ", "").Replace("'", ""), em);
            var brass = MatLib.Get("mat_brass");
            var mb = new MB();
            mb.Lathe(at + Vector3.down * 0.13f, new[] { new Vector2(0, 0), new Vector2(0.07f, 0.005f), new Vector2(0.14f, 0.04f), new Vector2(0.17f, 0.09f), new Vector2(0.175f, 0.115f) }, glass, 28);
            var body = new MB();
            body.Lathe(at + Vector3.down * 0.02f, new[] { new Vector2(0.185f, 0), new Vector2(0.19f, 0.004f), new Vector2(0.19f, 0.02f), new Vector2(0.0f, 0.02f) }, brass, 28);
            body.Lathe(at + Vector3.down * 0.155f, new[] { new Vector2(0, 0), new Vector2(0.012f, 0), new Vector2(0.008f, 0.03f), new Vector2(0, 0.04f) }, brass, 10);
            var go = Builder.Obj(mb, name + " (glass)", g, false, false);
            go.isStatic = false;
            Builder.Obj(body, name + " (base)", g, false, false);
            var l = PointLight(g, name, at + Vector3.down * 0.22f, color ?? Warm, intensity, range, LightShadows.Soft, true);
            Register(l, go, em);
        }

        static void Pendant(Transform g, string name, Vector3 at, float drop, float intensity, float range)
        {
            var em = new Color(2.6f, 2.1f, 1.4f);
            var glass = GlowMat("fixture_glass_" + name.Replace(" ", "").Replace("'", ""), em);
            var brass = MatLib.Get("mat_brass");
            var mb = new MB();
            Vector3 b = at + Vector3.down * drop;
            mb.Lathe(b + Vector3.down * 0.17f, new[] { new Vector2(0.0f, 0.0f), new Vector2(0.10f, 0.02f), new Vector2(0.13f, 0.07f), new Vector2(0.11f, 0.14f), new Vector2(0.05f, 0.17f), new Vector2(0.0f, 0.17f) }, glass, 24);
            var go = Builder.Obj(mb, name + " (glass)", g, false, false);
            go.isStatic = false;
            var body = new MB();
            body.Tube(new[] { at, b }, 0.004f, MatLib.Get("mat_iron"), 6);
            body.Lathe(b - Vector3.up * 0.02f, new[] { new Vector2(0.05f, 0), new Vector2(0.03f, 0.04f), new Vector2(0, 0.045f) }, brass, 16);
            body.Lathe(at + Vector3.down * 0.02f, new[] { new Vector2(0.06f, 0), new Vector2(0.06f, 0.02f), new Vector2(0, 0.02f) }, brass, 16);
            Builder.Obj(body, name + " (body)", g, false, false);
            var l = PointLight(g, name, b + Vector3.down * 0.12f, Warm, intensity, range);
            Register(l, go, em);
        }

        static void Chandelier(Transform g, string name, Vector3 at)
        {
            var em = new Color(3f, 2.2f, 1.2f);
            var glass = GlowMat("fixture_glass_chandelier", em);
            var brass = MatLib.Get("mat_brass");
            var mb = new MB();
            var body = new MB();
            Vector3 c = at + Vector3.down * 0.62f;
            body.Tube(new[] { at, c + Vector3.up * 0.1f }, 0.008f, brass, 8);
            body.Lathe(c - Vector3.up * 0.05f, new[] { new Vector2(0, 0), new Vector2(0.05f, 0.03f), new Vector2(0.035f, 0.1f), new Vector2(0.02f, 0.16f), new Vector2(0, 0.17f) }, brass, 16);
            body.Lathe(at + Vector3.down * 0.03f, new[] { new Vector2(0.07f, 0), new Vector2(0.05f, 0.03f), new Vector2(0, 0.03f) }, brass, 16);
            for (int i = 0; i < 5; i++)
            {
                float a = i / 5f * Mathf.PI * 2;
                Vector3 dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                Vector3 tip = c + dir * 0.3f + Vector3.up * 0.08f;
                body.Tube(new[] { c, c + dir * 0.15f - Vector3.up * 0.04f, c + dir * 0.28f, tip }, 0.007f, brass, 6);
                body.Lathe(tip, new[] { new Vector2(0.03f, 0), new Vector2(0.035f, 0.02f), new Vector2(0.012f, 0.025f), new Vector2(0.012f, 0.06f), new Vector2(0, 0.06f) }, brass, 12);
                mb.Lathe(tip + Vector3.up * 0.06f, new[] { new Vector2(0, 0), new Vector2(0.018f, 0.01f), new Vector2(0.014f, 0.05f), new Vector2(0, 0.075f) }, glass, 10);
                // small fabric shade
                body.Lathe(tip + Vector3.up * 0.045f, new[] { new Vector2(0.075f, 0), new Vector2(0.045f, 0.1f) }, MatLib.Tint("mat_curtain", new Color(0.95f, 0.9f, 0.78f), "shade", 0.1f), 18, false);
            }
            var go = Builder.Obj(mb, name + " (bulbs)", g, false, false);
            go.isStatic = false;
            Builder.Obj(body, name + " (body)", g, false, false);
            var l = PointLight(g, name, c + Vector3.up * 0.1f, Amber, 1.8f, 6.5f, LightShadows.Soft, true);
            Register(l, go, em);
        }

        static void Fluorescent(Transform g, string name, Vector3 at, float len, float intensity, float range, bool bare = false)
        {
            var em = new Color(2.4f, 2.5f, 2.6f);
            var diff = GlowMat("fixture_tube_" + name.Replace(" ", "").Replace("'", ""), em);
            var mb = new MB();
            var body = new MB();
            var metal = MatLib.Get("mat_almond");
            if (bare)
            {
                body.BoxMin(at + new Vector3(-0.06f, -0.05f, -len / 2), at + new Vector3(0.06f, 0f, len / 2), metal);
                foreach (float dx in new[] { -0.03f, 0.03f })
                {
                    mb.Push(at + new Vector3(dx, -0.07f, -len / 2 + 0.02f), Quaternion.Euler(90, 0, 0));
                    mb.Cyl(Vector3.zero, 0.013f, len - 0.04f, diff, 10);
                    mb.Pop();
                }
                body.Tube(new[] { at + new Vector3(0, 0, len / 2), at + new Vector3(0.2f, 0.05f, len / 2 + 0.4f) }, 0.004f, MatLib.Get("mat_black"), 6);
            }
            else
            {
                body.BoxMin(at + new Vector3(-0.2f, -0.05f, -len / 2), at + new Vector3(0.2f, 0f, len / 2), metal);
                mb.BoxMin(at + new Vector3(-0.19f, -0.09f, -len / 2 + 0.02f), at + new Vector3(0.19f, -0.05f, len / 2 - 0.02f), diff);
            }
            var go = Builder.Obj(mb, name + " (tube)", g, false, false);
            go.isStatic = false;
            Builder.Obj(body, name + " (body)", g, false, false);
            var l = PointLight(g, name, at + Vector3.down * 0.2f, Tube, intensity, range);
            Register(l, go, em);
        }

        static void Bare(Transform g, string name, Vector3 at, float intensity, float range)
        {
            var em = new Color(4f, 3f, 1.6f);
            var glass = GlowMat("fixture_bulb_" + name.Replace(" ", "").Replace("(", "").Replace(")", ""), em);
            var mb = new MB();
            var body = new MB();
            body.Lathe(at + Vector3.down * 0.06f, new[] { new Vector2(0.035f, 0), new Vector2(0.038f, 0.05f), new Vector2(0.05f, 0.055f), new Vector2(0.05f, 0.06f), new Vector2(0, 0.06f) }, MatLib.Get("mat_almond"), 16);
            mb.Lathe(at + Vector3.down * 0.16f, new[] { new Vector2(0, 0), new Vector2(0.025f, 0.01f), new Vector2(0.032f, 0.04f), new Vector2(0.016f, 0.08f), new Vector2(0.014f, 0.1f), new Vector2(0, 0.1f) }, glass, 16);
            // pull chain
            body.Tube(new[] { at + new Vector3(0.03f, -0.06f, 0), at + new Vector3(0.035f, -0.5f, 0) }, 0.0015f, MatLib.Get("mat_brass"), 4);
            var go = Builder.Obj(mb, name + " (bulb)", g, false, false);
            go.isStatic = false;
            Builder.Obj(body, name + " (socket)", g, false, false);
            var l = PointLight(g, name, at + Vector3.down * 0.2f, Bulb, intensity, range);
            Register(l, go, em);
        }
    }
}
