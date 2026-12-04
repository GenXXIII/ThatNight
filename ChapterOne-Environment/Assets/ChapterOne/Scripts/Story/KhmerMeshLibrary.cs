using System.Collections.Generic;
using UnityEngine;

namespace ThatNight.ChapterOne
{
    /// <summary>
    /// Sculpted procedural 3D Mesh library for Cambodian wedding characters & ceremonial props.
    /// Replaces crude Unity primitives (spheres/cylinders/cubes) with smooth lathe-turned & lofted
    /// organic meshes cached once per session for GPU-instanced rendering across all 80+ characters.
    /// </summary>
    public static class KhmerMeshLibrary
    {
        static readonly Dictionary<string, Mesh> Cache = new();

        public static void ClearCache()
        {
            foreach (var kv in Cache)
                if (kv.Value) Object.Destroy(kv.Value);
            Cache.Clear();
        }

        static Mesh GetOrBuild(string key, System.Func<Mesh> builder)
        {
            if (Cache.TryGetValue(key, out var m) && m) return m;
            m = builder();
            m.name = key;
            m.RecalculateNormals();
            m.RecalculateBounds();
            Cache[key] = m;
            return m;
        }

        // =========================================================================
        // 1. SCULPTED CAMBODIAN HAIRSTYLES & ROYAL KHMER CHADA BRIDAL CROWN
        // =========================================================================

        /// <summary>Smooth contoured organic skull-hugging hair dome tapered cleanly around forehead, temples & nape.</summary>
        public static Mesh SculptedHairCap() => GetOrBuild("Khmer_HairCap", () =>
        {
            return BuildContouredDome(segs: 24, rings: 14, rx: 0.095f, ry: 0.106f, rz: 0.106f, frontLift: 0.048f, backDrop: 0.040f);
        });

        /// <summary>Sculpted spiral-pleated Khmer silk chignon hair bun (tapered teardrop/lotus knot, never a plain ball).</summary>
        public static Mesh SculptedHairBun() => GetOrBuild("Khmer_HairBun", () =>
        {
            Vector2[] profile =
            {
                new(0.000f, -0.042f),
                new(0.038f, -0.036f),
                new(0.056f, -0.014f),
                new(0.058f,  0.012f),
                new(0.046f,  0.036f),
                new(0.024f,  0.052f),
                new(0.000f,  0.058f),
            };
            return BuildLathe(profile, segs: 20, fluteAmp: 0.05f, fluteFreq: 7);
        });

        /// <summary>Graceful curved flowing long hair sheet cascading smoothly down the upper back.</summary>
        public static Mesh SculptedFlowingHairBack() => GetOrBuild("Khmer_FlowingHairBack", () =>
        {
            var mesh = new Mesh();
            const int rows = 12, cols = 14;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            for (int r = 0; r <= rows; r++)
            {
                float v = r / (float)rows;
                float y = Mathf.Lerp(0.06f, -0.34f, v);
                // Smooth outward curve over shoulders then gentle inward taper at tips
                float zBase = -0.086f - Mathf.Sin(v * Mathf.PI * 0.85f) * 0.038f - v * 0.012f;
                float width = Mathf.Lerp(0.105f, 0.068f, Mathf.Pow(v, 1.3f)) * (1f + Mathf.Sin(v * Mathf.PI) * 0.18f);
                float thickness = Mathf.Lerp(0.032f, 0.008f, v);

                for (int c = 0; c <= cols; c++)
                {
                    float u = c / (float)cols;
                    float ang = (u - 0.5f) * Mathf.PI * 1.15f;
                    float x = Mathf.Sin(ang) * width;
                    float z = zBase + (Mathf.Cos(ang) - 1f) * 0.042f - Mathf.Cos(u * Mathf.PI * 6f) * 0.003f;
                    verts.Add(new Vector3(x, y, z));
                    uvs.Add(new Vector2(u, v));
                }
                // Back-thickness shell vertices for solid volume from side angles
                for (int c = 0; c <= cols; c++)
                {
                    float u = c / (float)cols;
                    float ang = (u - 0.5f) * Mathf.PI * 1.15f;
                    float x = Mathf.Sin(ang) * width * 0.94f;
                    float z = zBase + (Mathf.Cos(ang) - 1f) * 0.042f + thickness;
                    verts.Add(new Vector3(x, y, z));
                    uvs.Add(new Vector2(u, v));
                }
            }

            int stride = (cols + 1) * 2;
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    // Outer shell (facing outward -Z)
                    int a = r * stride + c;
                    int b = a + 1;
                    int d = (r + 1) * stride + c;
                    int e = d + 1;
                    tris.Add(a); tris.Add(b); tris.Add(d);
                    tris.Add(b); tris.Add(e); tris.Add(d);
                    // Inner shell (facing +Z)
                    int ia = a + (cols + 1);
                    int ib = ia + 1;
                    int id = d + (cols + 1);
                    int ie = id + 1;
                    tris.Add(ia); tris.Add(id); tris.Add(ib);
                    tris.Add(ib); tris.Add(id); tris.Add(ie);
                }
            }
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            return mesh;
        });

        /// <summary>Sleek curved chin-length Cambodian bob shell hugging the sides & back of the head naturally.</summary>
        public static Mesh SculptedBobShell() => GetOrBuild("Khmer_BobShell", () =>
        {
            var mesh = new Mesh();
            const int rows = 10, cols = 20;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            for (int r = 0; r <= rows; r++)
            {
                float v = r / (float)rows;
                float y = Mathf.Lerp(0.085f, -0.095f, v);
                // Slight inward chin curve at the bottom
                float radScale = 1f + Mathf.Sin(v * Mathf.PI) * 0.12f - v * 0.08f;
                for (int c = 0; c <= cols; c++)
                {
                    float u = c / (float)cols;
                    // Wrap 250 degrees around back and sides (leaving face 100% open!)
                    float ang = Mathf.Lerp(55f, 305f, u) * Mathf.Deg2Rad;
                    float x = Mathf.Sin(ang) * 0.104f * radScale;
                    float z = Mathf.Cos(ang) * 0.108f * radScale - 0.012f;
                    verts.Add(new Vector3(x, y, z));
                    uvs.Add(new Vector2(u, v));
                }
            }
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    int a = r * (cols + 1) + c;
                    int b = a + 1;
                    int d = (r + 1) * (cols + 1) + c;
                    int e = d + 1;
                    tris.Add(a); tris.Add(b); tris.Add(d);
                    tris.Add(b); tris.Add(e); tris.Add(d);
                    tris.Add(a); tris.Add(d); tris.Add(b);
                    tris.Add(b); tris.Add(d); tris.Add(e);
                }
            }
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            return mesh;
        });

        /// <summary>Refined sculpted Angkorian gold Kbach curved hair ornament framing the Bride's high chignon (matches Photo 1!).</summary>
        public static Mesh SculptedKhmerHairCrescent() => GetOrBuild("Khmer_HairCrescent", () =>
        {
            var mesh = new Mesh();
            const int segs = 14;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            const float thick = 0.0045f;

            for (int side = 0; side < 2; side++)
            {
                int baseIdx = verts.Count;
                float zOff = side == 0 ? thick : -thick;
                for (int i = 0; i <= segs; i++)
                {
                    float t = i / (float)segs;
                    // Graceful curved Angkorian flame-leaf rising smoothly from ear/bun base up into pointed golden peak!
                    float ang = Mathf.Lerp(-12f, 68f, t) * Mathf.Deg2Rad;
                    float r = Mathf.Lerp(0.058f, 0.098f, Mathf.Pow(t, 0.75f));
                    float w = Mathf.Sin(t * Mathf.PI) * 0.024f * (1f - t * 0.35f) + (1f - t) * 0.008f;
                    float cx = Mathf.Cos(ang) * r;
                    float cy = Mathf.Sin(ang) * r;
                    float nx = -Mathf.Sin(ang);
                    float ny =  Mathf.Cos(ang);
                    verts.Add(new Vector3(cx - nx * w * 0.45f, cy - ny * w * 0.45f, zOff));
                    verts.Add(new Vector3(cx + nx * w,         cy + ny * w,         zOff));
                    uvs.Add(new Vector2(0f, t));
                    uvs.Add(new Vector2(1f, t));
                }
                for (int i = 0; i < segs; i++)
                {
                    int a = baseIdx + i * 2, b = a + 1, c = a + 2, d = a + 3;
                    if (side == 0) { tris.Add(a); tris.Add(c); tris.Add(b); tris.Add(b); tris.Add(c); tris.Add(d); }
                    else           { tris.Add(a); tris.Add(b); tris.Add(c); tris.Add(b); tris.Add(d); tris.Add(c); }
                }
            }
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            return mesh;
        });

        /// <summary>Accordion-pleated royal golden silk Sbai drape hanging gracefully down Bride's left side/back (matches Photos 1 & 2!).</summary>
        public static Mesh SculptedPleatedSbaiDrape() => GetOrBuild("Khmer_PleatedSbaiDrape", () =>
        {
            var mesh = new Mesh();
            const int pleats = 24;
            const float halfW = 0.092f;
            const float thick = 0.003f;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            for (int side = 0; side < 2; side++)
            {
                int baseIdx = verts.Count;
                float nSign = side == 0 ? 1f : -1f;
                for (int i = 0; i <= pleats; i++)
                {
                    float t = i / (float)pleats;
                    // Smooth drape from left shoulder (-0.125, +0.195, -0.015) cascading gracefully down left side/back (-0.195, -0.68, -0.145)
                    float pleatZig = (i % 2 == 0 ? 1f : -1f) * 0.011f * Mathf.Sin(t * Mathf.PI * 0.9f + 0.2f);
                    float x = Mathf.Lerp(-0.125f, -0.195f, t) - Mathf.Sin(t * Mathf.PI) * 0.016f;
                    float y = Mathf.Lerp( 0.195f, -0.680f, t);
                    float z = Mathf.Lerp(-0.015f, -0.145f, t) + pleatZig;
                    float w = halfW * Mathf.Lerp(0.76f, 1.18f, t);

                    Vector3 leftEdge  = new(x - 0.025f, y, z - w * 0.55f + nSign * thick);
                    Vector3 rightEdge = new(x + 0.025f, y, z + w * 0.55f + nSign * thick);
                    verts.Add(leftEdge);
                    verts.Add(rightEdge);
                    uvs.Add(new Vector2(0f, t));
                    uvs.Add(new Vector2(1f, t));
                }
                for (int i = 0; i < pleats; i++)
                {
                    int a = baseIdx + i * 2, b = a + 1, c = a + 2, d = a + 3;
                    if (side == 0) { tris.Add(a); tris.Add(b); tris.Add(c); tris.Add(b); tris.Add(d); tris.Add(c); }
                    else           { tris.Add(a); tris.Add(c); tris.Add(b); tris.Add(b); tris.Add(c); tris.Add(d); }
                }
            }
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            return mesh;
        });

        /// <summary>Ornate sculpted curved Golden Ceremonial Khmer Sword (Dav / Preah Khan) in filigree scabbard (matches Photo 1!).</summary>
        public static Mesh SculptedKhmerDavScabbard() => GetOrBuild("Khmer_DavScabbard", () =>
        {
            var mesh = new Mesh();
            const int rings = 18, segs = 14;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            for (int r = 0; r <= rings; r++)
            {
                float t = r / (float)rings; // 0 = throat below crossguard, 1 = curved golden scabbard tip!
                float y = -t * 0.58f;
                // Authentic gentle Khmer Dav curvature forward/downward
                float curveZ = t * t * 0.085f;
                float rx = Mathf.Lerp(0.015f, 0.003f, Mathf.Pow(t, 1.1f));
                float rz = Mathf.Lerp(0.026f, 0.004f, Mathf.Pow(t, 1.15f));
                // Ornate embossed rings at collar, mid-band, and finial chape
                if (t < 0.08f || (t > 0.44f && t < 0.50f) || t > 0.88f)
                {
                    rx *= 1.18f;
                    rz *= 1.15f;
                }
                for (int s = 0; s <= segs; s++)
                {
                    float u = s / (float)segs;
                    float ang = u * Mathf.PI * 2f;
                    verts.Add(new Vector3(Mathf.Cos(ang) * rx, y, curveZ + Mathf.Sin(ang) * rz));
                    uvs.Add(new Vector2(u, t));
                }
            }
            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < segs; s++)
                {
                    int a = r * (segs + 1) + s, b = a + 1, c = (r + 1) * (segs + 1) + s, d = c + 1;
                    tris.Add(a); tris.Add(b); tris.Add(c);
                    tris.Add(b); tris.Add(d); tris.Add(c);
                }
            }
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            return mesh;
        });

        /// <summary>Lathe-turned ornate Golden Ceremonial Khmer Sword (Dav) hilt & lotus pommel.</summary>
        public static Mesh SculptedKhmerDavHilt() => GetOrBuild("Khmer_DavHilt", () =>
        {
            Vector2[] profile =
            {
                new(0.000f,  0.000f),
                new(0.052f,  0.004f), // Angkorian flared cross-guard collar
                new(0.056f,  0.014f),
                new(0.020f,  0.024f),
                new(0.016f,  0.068f), // Slender hand grip
                new(0.019f,  0.115f),
                new(0.028f,  0.138f), // Lotus pommel swell
                new(0.014f,  0.162f),
                new(0.000f,  0.184f), // Sharp lotus finial
            };
            return BuildLathe(profile, segs: 18, fluteAmp: 0.06f, fluteFreq: 8);
        });

        /// <summary>Delicate multi-petal Jasmine blossom garland ring (replaces ugly white cylinders on buns).</summary>
        public static Mesh SculptedJasmineGarland() => GetOrBuild("Khmer_JasmineGarland", () =>
        {
            return BuildTorus(majorR: 0.064f, minorR: 0.011f, majorSegs: 28, minorSegs: 10, petalRipple: 0.28f, petalCount: 14);
        });

        /// <summary>Sculpted curved Khmer bridal waist belt (oval torus hugging waist naturally).</summary>
        public static Mesh SculptedWaistBelt() => GetOrBuild("Khmer_WaistBelt", () =>
        {
            return BuildTorus(majorR: 0.132f, minorR: 0.014f, majorSegs: 28, minorSegs: 10, petalRipple: 0.04f, petalCount: 8, scaleZ: 0.80f);
        });

        // =========================================================================
        // 2. SCULPTED CEREMONIAL KHMER PROPS (LATHE-TURNED BOWLS, TRAYS & VASES)
        // =========================================================================

        /// <summary>Lathe-turned ornate golden Khmer Jerng Pean lotus pedestal bowl.</summary>
        public static Mesh SculptedJerngPeanBowl() => GetOrBuild("Khmer_JerngPeanBowl", () =>
        {
            Vector2[] profile =
            {
                new(0.000f, -0.140f),
                new(0.105f, -0.140f), // Flared base foot
                new(0.095f, -0.122f),
                new(0.042f, -0.095f), // Slender pedestal stem
                new(0.052f, -0.068f), // Central lotus bead
                new(0.036f, -0.042f),
                new(0.068f, -0.018f), // Lower bowl swell
                new(0.155f,  0.018f), // Graceful lotus bowl flare
                new(0.195f,  0.048f), // Scalloped golden rim
                new(0.184f,  0.056f),
                new(0.145f,  0.022f), // Inner basin
                new(0.000f,  0.012f),
            };
            return BuildLathe(profile, segs: 28, fluteAmp: 0.035f, fluteFreq: 14);
        });

        /// <summary>Lathe-turned golden Khmer ceremonial offering tray with raised scalloped rim for realistic hand grip.</summary>
        public static Mesh SculptedOfferingTray() => GetOrBuild("Khmer_OfferingTray", () =>
        {
            Vector2[] profile =
            {
                new(0.000f, -0.045f),
                new(0.075f, -0.045f), // Subtle pedestal foot
                new(0.058f, -0.022f),
                new(0.150f, -0.012f), // Underside bevel (where fingers curl!)
                new(0.198f,  0.006f), // Raised golden outer rim
                new(0.205f,  0.024f), // Lip edge
                new(0.192f,  0.028f),
                new(0.172f,  0.006f), // Inner platter surface
                new(0.000f,  0.004f),
            };
            return BuildLathe(profile, segs: 28, fluteAmp: 0.02f, fluteFreq: 16);
        });

        /// <summary>Multi-tiered folded banana-leaf Cambodian Baisey ceremonial cone.</summary>
        public static Mesh SculptedBaiseySpire() => GetOrBuild("Khmer_BaiseySpire", () =>
        {
            Vector2[] profile =
            {
                new(0.115f, 0.000f),
                new(0.122f, 0.028f), // Tier 1 banana-leaf fold
                new(0.095f, 0.056f),
                new(0.102f, 0.078f), // Tier 2 fold
                new(0.074f, 0.118f),
                new(0.078f, 0.136f), // Tier 3 fold
                new(0.046f, 0.184f),
                new(0.022f, 0.232f),
                new(0.000f, 0.268f), // Tip
            };
            return BuildLathe(profile, segs: 16, fluteAmp: 0.09f, fluteFreq: 8);
        });

        /// <summary>Turned brass Khmer Pka Sla ceremonial flower holder vase.</summary>
        public static Mesh SculptedPkaVase() => GetOrBuild("Khmer_PkaVase", () =>
        {
            Vector2[] profile =
            {
                new(0.000f, -0.180f),
                new(0.062f, -0.180f),
                new(0.030f, -0.140f),
                new(0.024f, -0.040f), // Slender hand-grip stem
                new(0.042f,  0.040f), // Collar swell
                new(0.032f,  0.110f),
                new(0.088f,  0.175f), // Flared brass flower cup
                new(0.095f,  0.205f),
                new(0.078f,  0.205f),
                new(0.000f,  0.145f),
            };
            return BuildLathe(profile, segs: 22, fluteAmp: 0.03f, fluteFreq: 10);
        });

        /// <summary>Thin hollow classic round eyeglass rim torus (zero solid black plugs!).</summary>
        public static Mesh SculptedSpectacleRim() => GetOrBuild("Khmer_SpectacleRim", () =>
        {
            return BuildTorus(majorR: 0.0185f, minorR: 0.0024f, majorSegs: 20, minorSegs: 8, petalRipple: 0f, petalCount: 1);
        });

        /// <summary>Graceful curved 3D golden silk Sbai ribbon with separated front/back normals (zero dark normal striping!).</summary>
        public static Mesh SculptedSbaiRibbon() => GetOrBuild("Khmer_SbaiRibbon", () =>
        {
            var mesh = new Mesh();
            const int segs = 16;
            const float halfW = 0.048f;
            const float thick = 0.003f;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            // Build top silk surface (indices 0 .. (segs+1)*2 - 1)
            for (int i = 0; i <= segs; i++)
            {
                float t = i / (float)segs;
                float x = Mathf.Lerp(-0.045f, 0.020f, t) + Mathf.Sin(t * Mathf.PI) * 0.012f;
                float y = Mathf.Lerp(0.19f, -0.05f, t) - Mathf.Sin(t * Mathf.PI) * 0.042f;
                float z = Mathf.Lerp(-0.08f, -0.58f, t);
                float twist = Mathf.Lerp(-0.12f, 0.06f, t);
                Vector3 right = new(Mathf.Cos(twist) * halfW, Mathf.Sin(twist) * halfW, 0f);
                verts.Add(new Vector3(x, y + thick, z) - right);
                verts.Add(new Vector3(x, y + thick, z) + right);
                uvs.Add(new Vector2(0f, t));
                uvs.Add(new Vector2(1f, t));
            }
            int backBase = verts.Count;
            // Separate bottom silk vertices so RecalculateNormals produces clean opposing top/bottom normals!
            for (int i = 0; i <= segs; i++)
            {
                float t = i / (float)segs;
                float x = Mathf.Lerp(-0.045f, 0.020f, t) + Mathf.Sin(t * Mathf.PI) * 0.012f;
                float y = Mathf.Lerp(0.19f, -0.05f, t) - Mathf.Sin(t * Mathf.PI) * 0.042f;
                float z = Mathf.Lerp(-0.08f, -0.58f, t);
                float twist = Mathf.Lerp(-0.12f, 0.06f, t);
                Vector3 right = new(Mathf.Cos(twist) * halfW, Mathf.Sin(twist) * halfW, 0f);
                verts.Add(new Vector3(x, y - thick, z) - right);
                verts.Add(new Vector3(x, y - thick, z) + right);
                uvs.Add(new Vector2(0f, t));
                uvs.Add(new Vector2(1f, t));
            }
            for (int i = 0; i < segs; i++)
            {
                int a = i * 2, b = a + 1, c = a + 2, d = a + 3;
                tris.Add(a); tris.Add(b); tris.Add(c);
                tris.Add(b); tris.Add(d); tris.Add(c);
                int ba = backBase + a, bb = backBase + b, bc = backBase + c, bd = backBase + d;
                tris.Add(ba); tris.Add(bc); tris.Add(bb);
                tris.Add(bb); tris.Add(bc); tris.Add(bd);
            }
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            return mesh;
        });

        /// <summary>Delicate curved oval Pka Sla blossom petal mesh with separated front/back normals so petals glow cleanly from both sides!</summary>
        public static Mesh SculptedFlowerPetal() => GetOrBuild("Khmer_FlowerPetal", () =>
        {
            var mesh = new Mesh();
            const int segs = 12;
            const float thick = 0.002f;
            var verts = new List<Vector3>((segs + 2) * 2);
            var uvs = new List<Vector2>((segs + 2) * 2);
            var tris = new List<int>(segs * 6);

            for (int side = 0; side < 2; side++)
            {
                int baseIdx = verts.Count;
                float nSign = side == 0 ? 1f : -1f;
                verts.Add(new Vector3(0f, 0f, 0.008f + nSign * thick));
                uvs.Add(new Vector2(0.5f, 0.5f));
                for (int i = 0; i <= segs; i++)
                {
                    float a = (i / (float)segs) * Mathf.PI * 2f;
                    float rx = 0.50f * (1f + 0.18f * Mathf.Cos(a));
                    float ry = 0.34f;
                    verts.Add(new Vector3(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry, -0.005f * Mathf.Abs(Mathf.Cos(a)) + nSign * thick));
                    uvs.Add(new Vector2(0.5f + Mathf.Cos(a) * 0.5f, 0.5f + Mathf.Sin(a) * 0.5f));
                }
                for (int i = 1; i <= segs; i++)
                {
                    if (side == 0) { tris.Add(baseIdx); tris.Add(baseIdx + i);     tris.Add(baseIdx + i + 1); }
                    else           { tris.Add(baseIdx); tris.Add(baseIdx + i + 1); tris.Add(baseIdx + i);     }
                }
            }
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            return mesh;
        });

        // =========================================================================
        // CORE PROCEDURAL MESH GENERATORS
        // =========================================================================

        static Mesh BuildLathe(Vector2[] profile, int segs, float fluteAmp = 0f, int fluteFreq = 8)
        {
            var mesh = new Mesh();
            int rings = profile.Length;
            var verts = new List<Vector3>(rings * (segs + 1));
            var uvs = new List<Vector2>(rings * (segs + 1));
            var tris = new List<int>((rings - 1) * segs * 6);

            for (int r = 0; r < rings; r++)
            {
                float radBase = profile[r].x;
                float y = profile[r].y;
                float v = r / (float)Mathf.Max(1, rings - 1);
                for (int s = 0; s <= segs; s++)
                {
                    float u = s / (float)segs;
                    float ang = u * Mathf.PI * 2f;
                    float flute = 1f + fluteAmp * Mathf.Sin(ang * fluteFreq);
                    float rad = radBase * flute;
                    verts.Add(new Vector3(Mathf.Cos(ang) * rad, y, Mathf.Sin(ang) * rad));
                    uvs.Add(new Vector2(u, v));
                }
            }
            for (int r = 0; r < rings - 1; r++)
            {
                for (int s = 0; s < segs; s++)
                {
                    int a = r * (segs + 1) + s;
                    int b = a + 1;
                    int c = (r + 1) * (segs + 1) + s;
                    int d = c + 1;
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(b); tris.Add(c); tris.Add(d);
                }
            }
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            return mesh;
        }

        static Mesh BuildTorus(float majorR, float minorR, int majorSegs, int minorSegs, float petalRipple = 0f, int petalCount = 12, float scaleZ = 1f)
        {
            var mesh = new Mesh();
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            for (int i = 0; i <= majorSegs; i++)
            {
                float u = i / (float)majorSegs;
                float phi = u * Mathf.PI * 2f;
                float ripple = 1f + petalRipple * Mathf.Sin(phi * petalCount);
                Vector3 center = new(Mathf.Cos(phi) * majorR, 0f, Mathf.Sin(phi) * majorR * scaleZ);
                Vector3 radDir = new(Mathf.Cos(phi), 0f, Mathf.Sin(phi) * scaleZ);
                radDir.Normalize();

                for (int j = 0; j <= minorSegs; j++)
                {
                    float v = j / (float)minorSegs;
                    float theta = v * Mathf.PI * 2f;
                    float mr = minorR * ripple;
                    Vector3 pos = center + radDir * (Mathf.Cos(theta) * mr) + Vector3.up * (Mathf.Sin(theta) * mr);
                    verts.Add(pos);
                    uvs.Add(new Vector2(u, v));
                }
            }
            for (int i = 0; i < majorSegs; i++)
            {
                for (int j = 0; j < minorSegs; j++)
                {
                    int a = i * (minorSegs + 1) + j;
                    int b = a + 1;
                    int c = (i + 1) * (minorSegs + 1) + j;
                    int d = c + 1;
                    tris.Add(a); tris.Add(b); tris.Add(c);
                    tris.Add(b); tris.Add(d); tris.Add(c);
                }
            }
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            return mesh;
        }

        static Mesh BuildContouredDome(int segs, int rings, float rx, float ry, float rz, float frontLift, float backDrop, float partSweep = 0f)
        {
            var mesh = new Mesh();
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            for (int r = 0; r <= rings; r++)
            {
                float v = r / (float)rings;
                // From crown top (0) down to hairline skirt (1)
                float polar = v * Mathf.PI * 0.62f;
                float sinP = Mathf.Sin(polar);
                float cosP = Mathf.Cos(polar);

                for (int s = 0; s <= segs; s++)
                {
                    float u = s / (float)segs;
                    float azim = u * Mathf.PI * 2f; // 0 = +Z (forehead), PI = -Z (nape)
                    float frontFactor = Mathf.Clamp01(Mathf.Cos(azim));   // 1 at forehead
                    float backFactor  = Mathf.Clamp01(-Mathf.Cos(azim));  // 1 at nape

                    float x = Mathf.Sin(azim) * sinP * rx;
                    float z = Mathf.Cos(azim) * sinP * rz - 0.012f;
                    float y = cosP * ry + frontFactor * frontLift * v - backFactor * backDrop * v;
                    // Subtle swept male side-part volume
                    if (partSweep > 0.001f)
                        y += Mathf.Clamp01(Mathf.Sin(azim + 0.6f)) * (1f - v * 0.6f) * partSweep;

                    verts.Add(new Vector3(x, y, z));
                    uvs.Add(new Vector2(u, v));
                }
            }
            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < segs; s++)
                {
                    int a = r * (segs + 1) + s;
                    int b = a + 1;
                    int c = (r + 1) * (segs + 1) + s;
                    int d = c + 1;
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(b); tris.Add(c); tris.Add(d);
                }
            }
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            return mesh;
        }
    }
}
