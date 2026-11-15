using UnityEngine;

namespace LastLogin.Build
{
    /// Alder Street's neighbours (instructions P1, P2c): a street with people on it, so the Satos'
    /// is the one dark house. Houses both sides of the street and behind, their windows lit or not,
    /// each with its walk, driveway, mailbox and planting; picket fences and hedges; street trees
    /// and a far belt of trees on the horizon; utility poles with their wires, a second and third
    /// street lamp, a hydrant, bins at the kerb. The Satos' own yard has gone to seed: a weathered
    /// picket fence with its gate left open, long grass, overgrown shrubs.
    ///
    /// Everything is procedural (blockout for art review), under Environment so it's lit as
    /// exterior, and casts no shadows: at dusk the low key light would throw them across the Satos'
    /// house, and this is a lot of geometry for the shadow maps.
    ///
    /// Keep the sun's sector open: it sets at heading 204 from the front walk (Painterly/Sky), its
    /// disc on the horizon, so nothing tall stands behind the house on the chimney side.
    public static class Neighborhood
    {
        struct Spec
        {
            public float x, z, yaw, w, d, wall, setback;
            public bool frontGable, garage, porch, shutters;
            public Color siding, roof, door;
            public int seed;
            public float lit;   // the share of its windows with a light on
            public int fence;   // 0 none, 1 picket, 2 hedge
        }

        static readonly Color White = new Color(0.86f, 0.85f, 0.8f), Cream = new Color(0.86f, 0.78f, 0.6f), Sage = new Color(0.56f, 0.64f, 0.52f),
            Dusty = new Color(0.5f, 0.6f, 0.68f), Brick = new Color(0.62f, 0.34f, 0.28f), Grey = new Color(0.62f, 0.62f, 0.62f), Butter = new Color(0.86f, 0.72f, 0.42f);
        static readonly Color RoofDark = new Color(0.28f, 0.28f, 0.31f), RoofBrown = new Color(0.36f, 0.27f, 0.22f), RoofGreen = new Color(0.27f, 0.33f, 0.29f);
        static readonly Color DoorRed = new Color(0.5f, 0.14f, 0.12f), DoorBlue = new Color(0.16f, 0.24f, 0.4f), DoorGreen = new Color(0.16f, 0.32f, 0.22f), DoorBlack = new Color(0.1f, 0.1f, 0.11f);

        static Material trim, lit, dark, shutter, concrete, brick, picket, leaves, leavesDark, leavesPale, grassTuft, grassGreen;
        static MB flora, fences;

        public static void Build(Transform g)
        {
            trim = MatLib.Tint("ext_trim", new Color(0.9f, 0.88f, 0.83f), "nb");
            lit = MatLib.Emissive("nb_window_lit", new Color(1f, 0.82f, 0.55f), new Color(1.7f, 1.1f, 0.48f));
            dark = MatLib.Solid("nb_window_dark", new Color(0.09f, 0.1f, 0.14f), 0.85f);
            shutter = MatLib.Solid("nb_shutter", new Color(0.13f, 0.16f, 0.17f), 0.25f);
            concrete = MatLib.Get("ext_concrete");
            brick = MatLib.Get("ext_brick");
            picket = MatLib.Tint("ext_trim", new Color(0.84f, 0.83f, 0.78f), "picket");
            leaves = MatLib.Get("mat_leaves");
            leavesDark = MatLib.Tint("mat_leaves", new Color(0.62f, 0.68f, 0.6f), "dark");
            leavesPale = MatLib.Tint("mat_leaves", new Color(1.1f, 1.05f, 0.72f), "pale");
            grassTuft = MatLib.Tint("ext_grass", new Color(1.5f, 1.35f, 0.75f), "tuft");
            grassGreen = MatLib.Tint("ext_grass", new Color(1.05f, 1.15f, 0.7f), "tuft_green");
            flora = new MB(); fences = new MB();

            // the far sidewalk (the Satos' side is Env's)
            var walk = new MB();
            walk.BoxMin(new Vector3(-70f, 0f, 23.65f), new Vector3(70f, 0.06f, 25.05f), MatLib.Get("ext_sidewalk"));
            Builder.Obj(walk, "Far sidewalk", g, true, false);

            int i = 0;
            // across the street, behind the taxi: fronts to -z
            foreach (var h in new[]
            {
                House(-46, 37, 180, 10.5f, 8, 5.2f, 8.5f, false, true, false, true, White, RoofDark, DoorBlack, 0.3f, 1),
                House(-26, 37.5f, 180, 11, 8.5f, 2.9f, 8.5f, true, true, true, false, Sage, RoofBrown, DoorRed, 0.6f, 2),
                House(-6, 38, 180, 12, 9, 5.2f, 9, false, true, true, true, Cream, RoofDark, DoorGreen, 0.7f, 1),
                House(14, 37, 180, 10, 8, 2.9f, 8.5f, false, true, true, true, Dusty, RoofDark, DoorRed, 0.5f, 0),
                House(34, 37.5f, 180, 11, 8.5f, 5.2f, 8.5f, true, false, true, false, Brick, RoofBrown, DoorBlack, 0.4f, 2),
                House(54, 37, 180, 10.5f, 8, 2.9f, 8.5f, false, true, false, true, Butter, RoofGreen, DoorBlue, 0.5f, 1),
                // the Satos' side of the street: fronts to +z, set back like theirs
                House(-27, 0, 0, 11, 8.5f, 5.2f, 9.2f, false, true, true, true, Grey, RoofDark, DoorRed, 0.5f, 2),
                House(-46, 0, 0, 10, 8, 2.9f, 9.3f, true, false, true, false, Cream, RoofBrown, DoorGreen, 0.6f, 1),
                House(-65, 0, 0, 11, 8.5f, 5.2f, 9.2f, false, true, false, true, Dusty, RoofDark, DoorBlack, 0.3f, 0),
                House(28, 0, 0, 12, 9, 2.9f, 9, false, true, true, true, White, RoofGreen, DoorBlue, 0.6f, 1),
                House(47, 0, 0, 10.5f, 8, 5.2f, 9.3f, true, true, false, false, Sage, RoofDark, DoorRed, 0.4f, 2),
                House(66, 0, 0, 11, 8.5f, 2.9f, 9.2f, false, false, true, true, Brick, RoofBrown, DoorBlack, 0.5f, 0),
                // behind, on the next street: their backs to the Satos' yard. None on the sun's sector
                House(8, -33, 180, 11, 8.5f, 5.2f, 8, false, true, false, true, Cream, RoofBrown, DoorRed, 0.3f, 0),
                House(29, -33, 180, 10, 8, 2.9f, 8, true, true, true, false, Grey, RoofDark, DoorGreen, 0.4f, 0),
                House(50, -33, 180, 11, 8.5f, 5.2f, 8, false, false, true, true, Dusty, RoofGreen, DoorBlue, 0.4f, 0),
                House(-52, -33, 180, 11, 8.5f, 5.2f, 8, false, true, false, true, Sage, RoofDark, DoorBlack, 0.3f, 0),
                House(-68, -33, 180, 10, 8, 2.9f, 8, true, false, true, false, White, RoofBrown, DoorRed, 0.4f, 0),
            })
            {
                var s = h; s.seed = 100 + i++;
                MakeHouse(g, s);
            }

            SatoYard();
            Swing(g);
            StreetTrees(g);
            FarTrees(g);
            Street(g);

            Builder.Obj(flora, "Neighbourhood planting", g, false, false);
            Builder.Obj(fences, "Neighbourhood fences", g, false, false);
        }

        static Spec House(float x, float z, float yaw, float w, float d, float wall, float setback, bool frontGable, bool garage, bool porch, bool shutters, Color siding, Color roof, Color door, float litShare, int fence) => new Spec
        {
            x = x, z = z, yaw = yaw, w = w, d = d, wall = wall, setback = setback, frontGable = frontGable, garage = garage, porch = porch,
            shutters = shutters, siding = siding, roof = roof, door = door, lit = litShare, fence = fence,
        };

        // ------------------------------------------------------------------ a house

        /// Built in its own frame: the ground at y 0, the front toward +z.
        static void MakeHouse(Transform g, Spec s)
        {
            var rng = new System.Random(s.seed);
            var siding = MatLib.Tint("ext_siding", s.siding, "nb" + s.seed);
            var roof = MatLib.Tint("ext_shingles", s.roof, "nb" + s.seed);
            var door = MatLib.Solid("nb_door_" + s.seed, s.door, 0.45f);
            bool twoFloors = s.wall > 4f;
            float w = s.w, d = s.d, wall = s.wall, hw = w / 2, hd = d / 2;
            float front = hd;
            var mb = new MB();

            mb.BoxMin(new Vector3(-hw - 0.03f, 0, -hd - 0.03f), new Vector3(hw + 0.03f, 0.42f, hd + 0.03f), concrete, 8);   // foundation
            mb.BoxMin(new Vector3(-hw, 0.3f, -hd), new Vector3(hw, wall, hd), siding, 8 | 4);

            float rise;
            if (s.frontGable) { rise = w * 0.34f; mb.Push(Vector3.zero, 90f); Gable(mb, d, w, wall, rise, 0.38f, roof, siding); mb.Pop(); }
            else { rise = d * 0.34f; Gable(mb, w, d, wall, rise, 0.38f, roof, siding); }

            // a chimney through the roof, toward one end
            float cx = (rng.NextDouble() < 0.5 ? -1 : 1) * (s.frontGable ? 0f : hw * 0.62f), cz = s.frontGable ? -hd * 0.5f : 0f;
            mb.BoxMin(new Vector3(cx - 0.36f, wall * 0.7f, cz - 0.3f), new Vector3(cx + 0.36f, wall + rise + 0.75f, cz + 0.3f), brick);

            // windows, a share of them with a light on
            bool Lit() => rng.NextDouble() < s.lit;
            float y1 = 1.72f, y2 = 4.05f;
            float side = w * 0.32f;
            Window(mb, new Vector3(-side, y1, front), 0f, 1.25f, 1.45f, Lit(), s.shutters);
            Window(mb, new Vector3(side, y1, front), 0f, 1.25f, 1.45f, Lit(), s.shutters);
            if (twoFloors)
            {
                Window(mb, new Vector3(-side, y2, front), 0f, 1.05f, 1.25f, Lit(), s.shutters);
                Window(mb, new Vector3(0f, y2, front), 0f, 0.8f, 1.1f, Lit(), s.shutters);
                Window(mb, new Vector3(side, y2, front), 0f, 1.05f, 1.25f, Lit(), s.shutters);
            }
            if (s.frontGable) Window(mb, new Vector3(0f, wall + rise * 0.36f, front + 0.01f), 0f, 0.7f, 0.8f, Lit(), false);
            foreach (float sgn in new[] { -1f, 1f })
            {
                float yaw = sgn * 90f;
                foreach (float z in new[] { -d * 0.24f, d * 0.24f })
                {
                    Window(mb, new Vector3(sgn * hw, y1, z), yaw, 1.05f, 1.3f, Lit(), false);
                    if (twoFloors) Window(mb, new Vector3(sgn * hw, y2, z), yaw, 0.95f, 1.15f, Lit(), false);
                }
            }
            foreach (float x in new[] { -side, 0f, side })
            {
                Window(mb, new Vector3(x, y1, -hd), 180f, 1.05f, 1.3f, Lit(), false);
                if (twoFloors) Window(mb, new Vector3(x, y2, -hd), 180f, 0.95f, 1.15f, Lit(), false);
            }

            // the front door, up two steps; a stoop or a little porch; a light by the door if anyone's in
            bool home = rng.NextDouble() < s.lit + 0.2f;
            mb.BoxMin(new Vector3(-0.56f, 0.34f, front), new Vector3(0.56f, 2.62f, front + 0.05f), trim);
            mb.BoxMin(new Vector3(-0.46f, 0.36f, front + 0.05f), new Vector3(0.46f, 2.5f, front + 0.08f), door);
            mb.BoxMin(new Vector3(-1.3f, 0, front), new Vector3(1.3f, 0.32f, front + 1.5f), concrete);
            mb.BoxMin(new Vector3(-0.75f, 0, front + 1.5f), new Vector3(0.75f, 0.16f, front + 1.85f), concrete);
            mb.Sphere(new Vector3(0.82f, 2.1f, front + 0.08f), 0.08f, home ? lit : dark, 8);
            if (s.porch)
            {
                foreach (float x in new[] { -1.2f, 1.2f })
                    mb.BoxMin(new Vector3(x - 0.07f, 0.32f, front + 1.26f), new Vector3(x + 0.07f, 2.72f, front + 1.4f), trim);
                mb.Push(new Vector3(0, 0, front + 0.72f), 90f);
                Gable(mb, 1.6f, 2.9f, 2.72f, 0.72f, 0.1f, roof, trim);
                mb.Pop();
            }

            // the garage on one side (+x, its own), its door to the front
            if (s.garage)
            {
                float gx0 = hw - 0.02f, gx1 = hw + 3.5f, gz0 = hd - 6.4f, gz1 = hd - 0.5f;
                mb.BoxMin(new Vector3(gx0, 0, gz0), new Vector3(gx1, 2.55f, gz1), siding, 8 | 4);
                mb.Push(new Vector3((gx0 + gx1) / 2, 0, (gz0 + gz1) / 2), 90f);
                Gable(mb, gz1 - gz0, gx1 - gx0, 2.55f, 1.05f, 0.25f, roof, siding);
                mb.Pop();
                float mid = (gx0 + gx1) / 2;
                mb.BoxMin(new Vector3(mid - 1.38f, 0.02f, gz1), new Vector3(mid + 1.38f, 2.24f, gz1 + 0.04f), trim);
                for (float y = 0.5f; y < 2.2f; y += 0.48f)
                    mb.BoxMin(new Vector3(mid - 1.3f, y, gz1 + 0.04f), new Vector3(mid + 1.3f, y + 0.03f, gz1 + 0.055f), concrete);
                mb.BoxMin(new Vector3(mid - 1.3f, 0f, gz1), new Vector3(mid + 1.3f, 0.025f, front + s.setback), concrete);   // its drive
            }
            mb.BoxMin(new Vector3(-0.58f, 0f, front + 1.85f), new Vector3(0.58f, 0.03f, front + s.setback), concrete);       // the front walk

            var go = Builder.Obj(mb, "House " + s.seed, g, false, false);
            go.transform.SetPositionAndRotation(new Vector3(s.x, 0f, s.z), Quaternion.Euler(0f, s.yaw, 0f));
            var box = go.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, wall / 2, 0f); box.size = new Vector3(w, wall, d);

            Yard(s, rng);
        }

        /// A gabled roof, its ridge along local x, walls `span` apart, with the gable-end triangles.
        static void Gable(MB mb, float length, float span, float wall, float rise, float over, Material roof, Material ends)
        {
            float hl = length / 2, hs = span / 2, slope = rise / hs;
            float yEave = wall - over * slope, xO = hl + over * 0.8f, zO = hs + over;
            var a = new Vector3(-xO, yEave, zO); var b = new Vector3(xO, yEave, zO);
            var r0 = new Vector3(-xO, wall + rise, 0f); var r1 = new Vector3(xO, wall + rise, 0f);
            var a2 = new Vector3(-xO, yEave, -zO); var b2 = new Vector3(xO, yEave, -zO);
            var nFront = new Vector3(0f, hs, rise); var nBack = new Vector3(0f, hs, -rise);
            mb.Quad(roof, a, b, r1, r0, nFront, Vector3.right);
            mb.Quad(roof, a2, r0, r1, b2, nBack, Vector3.right);
            mb.Quad(trim, a, r0, r1, b, -nFront, Vector3.right);        // the undersides, at the eaves
            mb.Quad(trim, a2, b2, r1, r0, -nBack, Vector3.right);
            foreach (float sgn in new[] { -1f, 1f })
            {
                var n = new Vector3(sgn, 0f, 0f);
                mb.Poly(ends, new[] { new Vector3(sgn * hl, wall, -hs), new Vector3(sgn * hl, wall, hs), new Vector3(sgn * hl, wall + rise, 0f) }, n, Vector3.forward);
            }
        }

        /// A window on a wall: `p` on the wall's face, turned `yaw` so its local +z is outward.
        static void Window(MB mb, Vector3 p, float yaw, float w, float h, bool on, bool shutters)
        {
            mb.Push(p, yaw);
            mb.Box(new Vector3(0, 0, 0.025f), new Vector3(w + 0.16f, h + 0.16f, 0.05f), trim);
            mb.Box(new Vector3(0, 0, 0.055f), new Vector3(w, h, 0.012f), on ? lit : dark);
            mb.Box(new Vector3(0, 0, 0.066f), new Vector3(0.04f, h, 0.012f), trim);
            mb.Box(new Vector3(0, 0, 0.066f), new Vector3(w, 0.04f, 0.012f), trim);
            mb.Box(new Vector3(0, -h / 2 - 0.1f, 0.06f), new Vector3(w + 0.26f, 0.05f, 0.12f), trim);
            if (shutters)
                foreach (float s in new[] { -1f, 1f })
                    mb.Box(new Vector3(s * (w / 2 + 0.24f), 0, 0.03f), new Vector3(0.3f, h + 0.1f, 0.03f), shutter);
            mb.Pop();
        }

        // ------------------------------------------------------------------ plants

        /// A shrub: a few small masses grown together (one big blob read as a boulder).
        static void Bush(MB mb, Vector3 ground, float s, Material m, int seed)
        {
            var r = new System.Random(seed);
            float R(float a, float b) => a + (float)r.NextDouble() * (b - a);
            int n = s > 0.8f ? 6 : 4;
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n * Mathf.PI * 2f + R(-0.4f, 0.4f), rad = s * R(0.25f, 0.62f), sub = s * R(0.42f, 0.62f);
                Env.Blob(mb, ground + new Vector3(Mathf.Cos(a) * rad, sub * 0.75f + s * R(0f, 0.5f), Mathf.Sin(a) * rad), new Vector3(sub, sub * 0.9f, sub), m, seed * 3 + i, 12, 8);
            }
        }

        /// Long grass: a tuft of thin blades, leaning every way (seen from both sides).
        static void Tuft(MB mb, Vector3 c, float h, Material m, System.Random r)
        {
            float R(float a, float b) => a + (float)r.NextDouble() * (b - a);
            int n = 7 + r.Next(6);
            for (int i = 0; i < n; i++)
            {
                float a = R(0f, Mathf.PI * 2f), rad = R(0f, 0.16f), bh = h * R(0.55f, 1.15f), w = R(0.03f, 0.055f);
                var at = c + new Vector3(Mathf.Cos(a) * rad, 0f, Mathf.Sin(a) * rad);
                var side = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a)) * w;
                var tip = at + new Vector3(Mathf.Cos(a) * bh * R(0.1f, 0.5f), bh, Mathf.Sin(a) * bh * R(0.1f, 0.5f));
                mb.Tri(m, at - side, at + side, tip, Vector2.zero, Vector2.right, Vector2.up);
                mb.Tri(m, at + side, at - side, tip, Vector2.zero, Vector2.right, Vector2.up);
            }
        }

        // ------------------------------------------------------------------ yards

        static void Yard(Spec s, System.Random rng)
        {
            var rot = Quaternion.Euler(0f, s.yaw, 0f);
            var at = new Vector3(s.x, 0f, s.z);
            Vector3 W(float x, float y, float z) => at + rot * new Vector3(x, y, z);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            float hw = s.w / 2, hd = s.d / 2;

            var blooms = new[] { MatLib.Solid("nb_bloom_pink", new Color(0.78f, 0.42f, 0.5f), 0.2f), MatLib.Solid("nb_bloom_blue", new Color(0.42f, 0.5f, 0.78f), 0.2f), MatLib.Solid("nb_bloom_white", new Color(0.86f, 0.84f, 0.76f), 0.2f), null };
            var bloom = blooms[rng.Next(blooms.Length)];
            // foundation planting, either side of the steps
            foreach (float sgn in new[] { -1f, 1f })
                for (float x = 1.7f; x < hw - 0.2f; x += R(0.75f, 1.05f))
                {
                    if (s.garage && sgn > 0f && x > hw) break;
                    float size = R(0.42f, 0.6f);
                    Env.Blob(flora, W(sgn * x, size * 0.8f, hd + 0.5f), new Vector3(size, size * 1.1f, size * 0.85f), rng.NextDouble() < 0.3 ? leavesPale : leavesDark, s.seed + (int)(x * 13), 12, 8);
                    // and on some, the heads of hydrangeas or roses: a little colour in the grey
                    if (bloom != null)
                        for (int f = 0; f < 3; f++)
                            flora.Sphere(W(sgn * (x + R(-0.3f, 0.3f)), size * R(1.2f, 1.75f), hd + 0.5f + R(0f, 0.5f)), R(0.07f, 0.11f), bloom, 6);
                }
            // a corner of flowers or a young shrub on the lawn
            for (int k = 0; k < 3; k++)
            {
                float x = R(-hw, hw) + (k == 0 ? 0f : R(-2f, 2f)), z = hd + R(3.2f, s.setback - 1.6f);
                if (Mathf.Abs(x) < 1.1f) x += 2.4f * Mathf.Sign(x + 0.01f);
                Bush(flora, W(x, 0f, z), R(0.55f, 1.05f), leaves, s.seed * 3 + k);
            }
            // along the front of the lot, at the sidewalk: a picket fence, a hedge, or open lawn
            float line = hd + s.setback - 0.35f, half = 9f;
            float gx = s.garage ? hw + 1.74f : 99f;                     // the drive's centre
            if (s.fence == 1)
            {
                Picket(fences, W(-half, 0f, line), W(-0.85f, 0f, line), picket, 0.95f, null);
                float end = s.garage ? gx - 1.5f : half;
                Picket(fences, W(0.85f, 0f, line), W(end, 0f, line), picket, 0.95f, null);
                if (s.garage && gx + 1.5f < half) Picket(fences, W(gx + 1.5f, 0f, line), W(half, 0f, line), picket, 0.95f, null);
            }
            else if (s.fence == 2)
            {
                void Hedge(float x0, float x1)
                {
                    for (float x = x0; x < x1; x += 0.95f)
                        Env.Blob(flora, W(x + 0.47f, 0.55f, line), new Vector3(0.68f, 0.72f, 0.5f), leavesDark, s.seed + (int)(x * 7 + 500), 12, 8);
                }
                Hedge(-half, -1.5f);
                Hedge(1.0f, s.garage ? gx - 2f : half);
                if (s.garage && gx + 1.6f < half) Hedge(gx + 1.6f, half);
            }
            // bins out for the morning, here and there
            if (s.seed % 3 == 0)
            {
                var bin = MatLib.Solid("nb_bin", new Color(0.2f, 0.23f, 0.22f), 0.35f);
                foreach (float dx in new[] { 0f, 0.62f })
                {
                    fences.Lathe(W(1.5f + dx, 0.06f, hd + s.setback + 0.9f), new[] { new Vector2(0.22f, 0f), new Vector2(0.27f, 0.84f), new Vector2(0.28f, 0.88f), new Vector2(0.03f, 0.95f) }, bin, 10);
                }
            }
        }

        /// A run of pickets from a to b on two rails; `gaps`: the chance a picket has gone.
        static void Picket(MB mb, Vector3 a, Vector3 b, Material m, float height, System.Random gaps)
        {
            Vector3 d = b - a; float L = d.magnitude;
            if (L < 0.2f) return;
            d /= L;
            var rot = Quaternion.LookRotation(Vector3.Cross(d, Vector3.up), Vector3.up);
            mb.Push(a + d * L * 0.5f, rot);
            foreach (float y in new[] { height * 0.32f, height * 0.78f })
                mb.Box(new Vector3(0, y, -0.02f), new Vector3(L, 0.07f, 0.025f), m);
            int n = Mathf.CeilToInt(L / 0.17f);
            for (int i = 0; i < n; i++)
            {
                if (gaps != null && gaps.NextDouble() < 0.07) continue;
                float x = -L / 2 + (i + 0.5f) * L / n, h = height + (gaps != null ? (float)gaps.NextDouble() * 0.05f - 0.03f : 0f);
                mb.Box(new Vector3(x, h / 2, 0f), new Vector3(0.085f, h, 0.018f), m);
                mb.Push(new Vector3(x, h, 0f), Quaternion.identity);
                mb.Poly(m, new[] { new Vector3(-0.0425f, 0f, 0.009f), new Vector3(0.0425f, 0f, 0.009f), new Vector3(0f, 0.05f, 0.009f) }, Vector3.forward, Vector3.left);
                mb.Pop();
            }
            for (float t = 0; t <= L + 0.01f; t += 2.4f)
                mb.Box(new Vector3(-L / 2 + t, height * 0.56f, -0.02f), new Vector3(0.09f, height * 1.12f, 0.09f), m);
            mb.Pop();
        }

        /// The Satos' yard, six and more years untended: a weathered picket fence along the sidewalk
        /// with its gate standing open, long grass in tufts, shrubs grown out of shape.
        static void SatoYard()
        {
            var rng = new System.Random(1992);
            var old = MatLib.Tint("mat_lumber", new Color(0.72f, 0.72f, 0.68f), "sato_picket", 0.08f);
            const float Z = 12.85f;
            Picket(fences, new Vector3(-12.5f, 0, Z), new Vector3(-0.85f, 0, Z), old, 0.92f, rng);
            Picket(fences, new Vector3(0.85f, 0, Z), new Vector3(6.55f, 0, Z), old, 0.92f, rng);
            Picket(fences, new Vector3(9.85f, 0, Z), new Vector3(12.5f, 0, Z), old, 0.92f, rng);
            Picket(fences, new Vector3(-12.5f, 0, Z), new Vector3(-12.5f, 0, -1f), old, 0.92f, rng);
            Picket(fences, new Vector3(12.5f, 0, Z), new Vector3(12.5f, 0, -1f), old, 0.92f, rng);
            // the gate, left open onto the lawn
            foreach (float x in new[] { -0.85f, 0.85f })
                fences.Box(new Vector3(x, 0.58f, Z), new Vector3(0.11f, 1.16f, 0.11f), old);
            var hinge = new Vector3(0.85f, 0f, Z);
            Picket(fences, hinge + new Vector3(0f, 0f, -0.08f), hinge + new Vector3(0.36f, 0f, -0.08f - 0.72f), old, 0.9f, rng);

            // the corners where the runs meet the back yard's privacy fence
            Picket(fences, new Vector3(-12.5f, 0, -1f), new Vector3(-12f, 0, -1f), old, 0.92f, rng);
            Picket(fences, new Vector3(10f, 0, -1f), new Vector3(12.5f, 0, -1f), old, 0.92f, rng);

            // long grass and weeds on the lawn: never on the walk, the drive or the porch
            bool Clear(float x, float z) => (Mathf.Abs(x) > 0.85f || z < 4.5f) && !(x > 6.75f && x < 9.65f) && !(Mathf.Abs(x) < 5.6f && z < 5.2f)
                && new Vector2(x - SwingAt.x, z - SwingAt.z).magnitude > 1.7f;
            float U(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            // (user, 2026-11-11: "make grass in the lawn denser" -- 420 tufts left bare ground
            // between them; now 1000, and a short layer under them)
            for (int i = 0; i < 1000; i++)
            {
                float x = U(-12.3f, 12.3f), z = U(4.1f, 12.7f);
                if (!Clear(x, z)) continue;
                Tuft(flora, new Vector3(x, 0f, z), U(0.32f, 0.72f), i % 3 == 0 ? grassGreen : grassTuft, rng);
            }
            // the short grass between the tufts: the ground under them no longer shows bare
            for (int i = 0; i < 900; i++)
            {
                float x = U(-12.3f, 12.3f), z = U(4.1f, 12.7f);
                if (!Clear(x, z)) continue;
                Tuft(flora, new Vector3(x, 0f, z), U(0.14f, 0.3f), i % 2 == 0 ? grassGreen : grassTuft, rng);
            }
            // thicker along the fence and the walk, where no mower went
            for (float x = -12.2f; x < 12.3f; x += 0.28f)
                if (Clear(x, 12.6f)) Tuft(flora, new Vector3(x + U(-0.12f, 0.12f), 0f, U(12.45f, 12.75f)), U(0.5f, 0.85f), grassTuft, rng);
            for (float z = 5.6f; z < 12.8f; z += 0.32f)
                foreach (float sgn in new[] { -1f, 1f })
                    Tuft(flora, new Vector3(sgn * U(0.72f, 0.95f), 0f, z + U(-0.15f, 0.15f)), U(0.22f, 0.42f), grassGreen, rng);
            // overgrown along the fence: shrubs that have run together
            foreach (var (x, z, sz) in new[] { (-11.6f, 11.8f, 1.15f), (-10.2f, 12.1f, 0.9f), (-11.8f, 9.6f, 1.25f), (-11.7f, 6.8f, 1.05f), (11.5f, 11.7f, 1.1f), (10.5f, 12.1f, 0.75f), (11.7f, 8.8f, 1.2f), (-6.4f, 12.25f, 0.45f), (4.2f, 12.15f, 0.55f) })
                Bush(flora, new Vector3(x, 0f, z), sz, leavesDark, (int)(Mathf.Abs(x) * 31 + z * 7 + 2000));
        }

        /// The swing on the tree in their front yard (instructions P4; procedural, for art review):
        /// a limb out from the trunk toward the walk, two ropes, a plank. GuidedTour looks at it right
        /// after the clipping folds away; SwingSway moves it.
        static readonly Vector3 SwingTree = new Vector3(-8.5f, 0f, 8.5f), SwingLimb = new Vector3(-0.434f, 0f, 0.9f);   // Env.Landscape's tree
        static Vector3 SwingAt => SwingTree + SwingLimb * 1.25f;

        static void Swing(Transform g)
        {
            // the limb runs across the view from the front walk (toward it, the swing hid against
            // the trunk, edge-on)
            Vector3 trunk = SwingTree, d = SwingLimb;
            var limb = new MB();
            limb.Tube(new[] { trunk + Vector3.up * 3.1f, trunk + Vector3.up * 3.42f + d * 0.8f, trunk + Vector3.up * 3.62f + d * 1.7f, trunk + Vector3.up * 3.72f + d * 2.3f }, 0.08f, MatLib.Get("mat_bark"), 8);
            Builder.Obj(limb, "Swing limb", g, false, false);

            const float Drop = 2.98f, HalfSpan = 0.27f;
            var rope = MatLib.Tint("ext_trim", new Color(0.9f, 0.84f, 0.7f), "rope");
            var plank = MatLib.Solid("swing_seat", new Color(1f, 0.97f, 0.86f), 0.2f);   // once painted white: it has to read against the dark shrubs
            var mb = new MB();
            foreach (float s in new[] { -1f, 1f })
            {
                mb.Tube(new[] { new Vector3(s * HalfSpan, 0.05f, 0f), new Vector3(s * HalfSpan, -Drop, 0f) }, 0.024f, rope, 6);
                mb.Tube(new[] { new Vector3(s * (HalfSpan - 0.015f), 0.09f, -0.07f), new Vector3(s * (HalfSpan - 0.015f), 0.09f, 0.07f) }, 0.03f, rope, 6);   // the knot round the limb
            }
            mb.Bevel(new Vector3(0f, -Drop - 0.02f, 0f), new Vector3(0.76f, 0.06f, 0.28f), 0.012f, plank);
            var swing = Builder.Obj(mb, "Swing", g, false, false);
            UnityEditor.GameObjectUtility.SetStaticEditorFlags(swing, 0);               // it moves
            swing.transform.SetPositionAndRotation(trunk + Vector3.up * 3.52f + d * 1.25f, Quaternion.FromToRotation(Vector3.right, d));
            swing.AddComponent<SwingSway>();
            // the patch worn bare under it, years ago, the grass not quite back
            var bare = new MB();
            bare.Push(SwingAt, Quaternion.LookRotation(d));
            bare.Lathe(Vector3.zero, new[] { new Vector2(1.25f, 0f), new Vector2(1.2f, 0.012f), new Vector2(0f, 0.012f) }, MatLib.Tint("ext_concrete", new Color(0.35f, 0.22f, 0.14f), "mulch", 0.05f), 14);
            bare.Pop();
            Builder.Obj(bare, "Worn patch", g, false, false);
        }

        // ------------------------------------------------------------------ the street

        static void StreetTrees(Transform g)
        {
            int seed = 40;
            // on the far verge and the lawns: broken up, so the street isn't a row of lollipops
            foreach (var (x, z, h) in new[]
            {
                (-37f, 27.4f, 8.2f), (-17f, 28f, 7f), (-1.5f, 27.6f, 7.6f), (24f, 28.2f, 8.4f), (44f, 27.5f, 7.2f), (63f, 27.8f, 8f),
                (-54f, 44f, 9f), (-16f, 45f, 8.6f), (24f, 45f, 9.2f), (44f, 44.5f, 8f),
                (-36f, 8.5f, 7.6f), (-55f, 9f, 8.4f), (-19f, 10f, 6.6f), (19f, 9.6f, 7f), (38f, 9f, 8.2f), (57f, 9.4f, 7.2f),
                (-36f, -9f, 8.4f), (-56f, -11f, 8f), (20f, -12f, 8.6f), (40f, -11f, 7.8f), (62f, -12f, 8.6f),
            })
                Env.Tree(g, new Vector3(x, 0f, z), h, seed++, false);
        }

        /// A belt of trees on the far edge of everything, against the sky; a gap for the sun.
        static void FarTrees(Transform g)
        {
            var rng = new System.Random(7);
            var mb = new MB();
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            // many small crowns, not a few big ones (those read as hills or boulders)
            void Row(float x0, float x1, float z0, float z1, int seed)
            {
                int n = Mathf.CeilToInt(new Vector2(x1 - x0, z1 - z0).magnitude / 3.4f);
                for (int i = 0; i < n; i++)
                {
                    float t = (i + R(0.1f, 0.9f)) / n, c = R(2.2f, 3.6f), y = R(4.2f, 8f);
                    var at = new Vector3(Mathf.Lerp(x0, x1, t) + R(-2.5f, 2.5f), 0f, Mathf.Lerp(z0, z1, t) + R(-2.5f, 2.5f));
                    Env.Blob(mb, at + Vector3.up * y, new Vector3(c * 1.1f, c, c * 1.1f), leavesDark, seed + i, 10, 6);
                    Env.Blob(mb, at + new Vector3(R(-2f, 2f), y - c * 0.9f, R(-2f, 2f)), new Vector3(c, c * 0.9f, c), leavesDark, seed + i + 500, 10, 6);
                }
            }
            Row(-69f, 69f, 62f, 62f, 3000);                 // beyond the houses across the street
            Row(-8f, 69f, -60f, -60f, 3100);                // behind, garage side (the sun sets past its other end)
            Row(68f, 68f, -58f, 60f, 3300);                 // and the two ends of the world
            Row(-68f, -68f, -42f, 60f, 3400);
            Builder.Obj(mb, "Far trees", g, false, false);
        }

        static void Street(Transform g)
        {
            // two more street lamps across the way, their arms over the road
            Env.StreetLamp(g, new Vector3(-29f, 0f, 25.35f), false);
            Env.StreetLamp(g, new Vector3(22f, 0f, 25.35f), false);

            // utility poles down the far side, three wires from crossarm to crossarm, sagging
            var wood = MatLib.Tint("mat_lumber", new Color(0.4f, 0.34f, 0.3f), "pole", 0.05f);
            var wire = MatLib.Solid("nb_wire", new Color(0.05f, 0.05f, 0.06f), 0.2f);
            var mb = new MB();
            float[] xs = { -66f, -38f, -9.5f, 18.5f, 46f, 69f };
            const float Z = 25.6f, H = 8.4f;
            foreach (float x in xs)
            {
                mb.Cyl(new Vector3(x, 0f, Z), 0.14f, H, wood, 8, true, 0.1f);
                mb.Box(new Vector3(x, H - 0.45f, Z), new Vector3(1.9f, 0.1f, 0.1f), wood);
            }
            mb.Cyl(new Vector3(18.5f - 0.32f, H - 2.2f, Z), 0.22f, 0.8f, MatLib.Solid("nb_transformer", new Color(0.32f, 0.34f, 0.34f), 0.3f), 10);
            for (int i = 0; i + 1 < xs.Length; i++)
                foreach (float off in new[] { -0.82f, 0f, 0.82f })
                {
                    var path = new Vector3[9];
                    for (int k = 0; k < 9; k++)
                    {
                        float t = k / 8f;
                        path[k] = new Vector3(Mathf.Lerp(xs[i], xs[i + 1], t) , H - 0.38f - 0.55f * 4f * t * (1f - t), Z + 0f) + Vector3.right * off;
                    }
                    mb.Tube(path, 0.016f, wire, 4, false);
                }
            Builder.Obj(mb, "Utility poles", g, false, false);

            // a hydrant on the far kerb; the neighbours' mailboxes along the road
            var iron = MatLib.Solid("nb_hydrant", new Color(0.5f, 0.17f, 0.12f), 0.4f);
            var hy = new MB();
            var p = new Vector3(-3.2f, 0.06f, 24.0f);
            hy.Cyl(p, 0.14f, 0.1f, iron, 10);
            hy.Cyl(p + Vector3.up * 0.1f, 0.095f, 0.5f, iron, 10);
            hy.Sphere(p + Vector3.up * 0.62f, 0.11f, iron, 8);
            hy.Push(p + Vector3.up * 0.42f, Quaternion.Euler(0f, 0f, 90f));
            hy.Cyl(new Vector3(0f, -0.16f, 0f), 0.05f, 0.32f, iron, 8);
            hy.Pop();
            Builder.Obj(hy, "Hydrant", g, false, false);
            foreach (float x in new[] { -46f, -24f, -3.6f, 16f, 34f, 54f }) Env.Mailbox(g, new Vector3(x + 1.6f, 0f, 25.6f), false);
            foreach (float x in new[] { -46f, -27f, 28f, 47f }) Env.Mailbox(g, new Vector3(x + 1.6f, 0f, 13.2f), false);
        }
    }
}
