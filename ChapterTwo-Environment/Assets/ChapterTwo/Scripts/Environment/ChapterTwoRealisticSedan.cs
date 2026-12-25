using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ThatNight.ChapterTwo
{
    /// <summary>
    /// Sculpted, realistic late-1990s/2000s Cambodian investigator sedan (Toyota Camry / Corolla silhouette)
    /// built with contoured automotive sheet-metal panels, carved circular wheel arches with flared fender lips,
    /// weathered dusty metallic PBR paint (RealCarPaint.shader — ZERO smooth cartoon box skin!),
    /// fluted crystal glass headlights & multi-element taillights, right-side-up front & rear Khmer license plates,
    /// aerodynamic side mirrors, exhaust pipe, outward-facing curved cabin glass (clear driver view),
    /// and 4 sculpted 3D rounded tires + 5-twin-spoke alloy rims with brake rotors.
    /// Preserves all cutscene anchors: Steering, Charm, Car_DashboardCluster, Dipped beam lights, and 4 spinning Wheels.
    /// </summary>
    public static class ChapterTwoRealisticSedan
    {
        public const string MarkerName = "RealisticSedan_V6";

        static readonly HashSet<string> LegacyExteriorNames = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase)
        {
            "Chassis", "Bonnet", "Grille", "Boot", "Roof",
            "A pillar", "C pillar", "B pillar", "Door", "Trim",
            "Mirror", "Glass", "Rear lights", "Lamp",
            "Road trim", "Tinted cabin glass"
        };

        sealed class CarMeshBuilder
        {
            public readonly List<Vector3> verts = new List<Vector3>(1024);
            public readonly List<Vector2> uvs = new List<Vector2>(1024);
            public readonly List<Color> cols = new List<Color>(1024);
            public readonly List<int> tris = new List<int>(2048);

            static Color CarCol(Vector3 p, float ao = 1f, float extraDust = 0f)
            {
                // Realistic lower-rocker & wheel-well road-dust gradient (keeps upper hood/roof/bumpers true dark petrol steel!)
                float hDust = Mathf.Clamp01(1f - Mathf.InverseLerp(0.24f, 0.54f, p.y));
                float archF = Mathf.Exp(-Mathf.Pow((p.z - 1.37f) / 0.48f, 2f)) * Mathf.Clamp01(1f - Mathf.InverseLerp(0.24f, 0.62f, p.y));
                float archR = Mathf.Exp(-Mathf.Pow((p.z + 1.37f) / 0.48f, 2f)) * Mathf.Clamp01(1f - Mathf.InverseLerp(0.24f, 0.62f, p.y));
                float rearKick = p.z < -1.75f ? Mathf.Clamp01(1f - Mathf.InverseLerp(0.25f, 0.56f, p.y)) * 0.32f : 0f;
                float dust = Mathf.Clamp01(hDust * 0.68f + (archF + archR) * 0.38f + rearKick + extraDust);
                return new Color(Mathf.Clamp01(ao), dust, 0.5f, 1f);
            }

            static Vector2 BoxUv(Vector3 p, Vector3 n, float scale = 0.85f)
            {
                Vector3 an = new Vector3(Mathf.Abs(n.x), Mathf.Abs(n.y), Mathf.Abs(n.z));
                if (an.y >= an.x && an.y >= an.z) return new Vector2(p.x * scale, p.z * scale);
                if (an.x >= an.z) return new Vector2(p.z * scale, p.y * scale);
                return new Vector2(p.x * scale, p.y * scale);
            }

            public void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float ao = 1f, float extraDust = 0f, bool autoUv = true, Vector2? uvA = null, Vector2? uvB = null, Vector2? uvC = null, Vector2? uvD = null)
            {
                int i = verts.Count;
                Vector3 n = Vector3.Cross(b - a, c - a);
                if (n.sqrMagnitude < 1e-8f) n = Vector3.up;
                else n.Normalize();

                verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
                if (autoUv)
                {
                    uvs.Add(BoxUv(a, n)); uvs.Add(BoxUv(b, n)); uvs.Add(BoxUv(c, n)); uvs.Add(BoxUv(d, n));
                }
                else
                {
                    uvs.Add(uvA ?? new Vector2(0, 0));
                    uvs.Add(uvB ?? new Vector2(1, 0));
                    uvs.Add(uvC ?? new Vector2(1, 1));
                    uvs.Add(uvD ?? new Vector2(0, 1));
                }
                cols.Add(CarCol(a, ao, extraDust));
                cols.Add(CarCol(b, ao, extraDust));
                cols.Add(CarCol(c, ao, extraDust));
                cols.Add(CarCol(d, ao, extraDust));
                tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
                tris.Add(i); tris.Add(i + 2); tris.Add(i + 3);
            }

            public void AddQuadOriented(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 desiredOut, float ao = 1f, float extraDust = 0f)
            {
                Vector3 n = Vector3.Cross(b - a, c - a);
                if (Vector3.Dot(n, desiredOut) >= 0f) AddQuad(a, b, c, d, ao, extraDust);
                else AddQuad(a, d, c, b, ao, extraDust);
            }

            public void AddTriOriented(Vector3 a, Vector3 b, Vector3 c, Vector3 desiredOut, float ao = 1f, float extraDust = 0f)
            {
                Vector3 n = Vector3.Cross(b - a, c - a);
                if (Vector3.Dot(n, desiredOut) < 0f) { var tmp = b; b = c; c = tmp; n = -n; }
                n = n.sqrMagnitude > 1e-8f ? n.normalized : Vector3.up;
                int i = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c);
                uvs.Add(BoxUv(a, n)); uvs.Add(BoxUv(b, n)); uvs.Add(BoxUv(c, n));
                cols.Add(CarCol(a, ao, extraDust));
                cols.Add(CarCol(b, ao, extraDust));
                cols.Add(CarCol(c, ao, extraDust));
                tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
            }

            public void AddBeveledBox(Vector3 center, Vector3 size, Vector3 euler, float bevel = 0.025f, float ao = 1f, float extraDust = 0f)
            {
                Quaternion q = Quaternion.Euler(euler);
                Vector3 h = size * 0.5f;
                float bx = Mathf.Min(bevel, h.x * 0.35f);
                float by = Mathf.Min(bevel, h.y * 0.35f);
                float bz = Mathf.Min(bevel, h.z * 0.35f);

                // Clean chamfered 6-face automotive block (zero razor-sharp toy corners!)
                Vector3 P(float x, float y, float z) => center + q * new Vector3(x, y, z);

                // Front (+Z) & Back (-Z) with slight edge taper
                AddQuadOriented(P(-h.x + bx, -h.y + by, h.z), P(h.x - bx, -h.y + by, h.z), P(h.x - bx, h.y - by, h.z), P(-h.x + bx, h.y - by, h.z), q * Vector3.forward, ao, extraDust);
                AddQuadOriented(P(-h.x + bx, -h.y + by, -h.z), P(h.x - bx, -h.y + by, -h.z), P(h.x - bx, h.y - by, -h.z), P(-h.x + bx, h.y - by, -h.z), q * Vector3.back, ao, extraDust);
                // Top (+Y) & Bottom (-Y)
                AddQuadOriented(P(-h.x + bx, h.y, -h.z + bz), P(h.x - bx, h.y, -h.z + bz), P(h.x - bx, h.y, h.z - bz), P(-h.x + bx, h.y, h.z - bz), q * Vector3.up, ao, extraDust);
                AddQuadOriented(P(-h.x + bx, -h.y, -h.z + bz), P(h.x - bx, -h.y, -h.z + bz), P(h.x - bx, -h.y, h.z - bz), P(-h.x + bx, -h.y, h.z - bz), q * Vector3.down, ao * 0.65f, extraDust + 0.25f);
                // Right (+X) & Left (-X)
                AddQuadOriented(P(h.x, -h.y + by, -h.z + bz), P(h.x, -h.y + by, h.z - bz), P(h.x, h.y - by, h.z - bz), P(h.x, h.y - by, -h.z + bz), q * Vector3.right, ao, extraDust);
                AddQuadOriented(P(-h.x, -h.y + by, -h.z + bz), P(-h.x, -h.y + by, h.z - bz), P(-h.x, h.y - by, h.z - bz), P(-h.x, h.y - by, -h.z + bz), q * Vector3.left, ao, extraDust);

                // Connect bevel strips seamlessly around all 12 edges
                // Top-Front, Top-Back, Bottom-Front, Bottom-Back
                AddQuadOriented(P(-h.x + bx, h.y - by, h.z), P(h.x - bx, h.y - by, h.z), P(h.x - bx, h.y, h.z - bz), P(-h.x + bx, h.y, h.z - bz), q * (Vector3.up + Vector3.forward), ao, extraDust);
                AddQuadOriented(P(-h.x + bx, h.y - by, -h.z), P(h.x - bx, h.y - by, -h.z), P(h.x - bx, h.y, -h.z + bz), P(-h.x + bx, h.y, -h.z + bz), q * (Vector3.up + Vector3.back), ao, extraDust);
                AddQuadOriented(P(-h.x + bx, -h.y + by, h.z), P(h.x - bx, -h.y + by, h.z), P(h.x - bx, -h.y, h.z - bz), P(-h.x + bx, -h.y, h.z - bz), q * (Vector3.down + Vector3.forward), ao * 0.82f, extraDust + 0.15f);
                AddQuadOriented(P(-h.x + bx, -h.y + by, -h.z), P(h.x - bx, -h.y + by, -h.z), P(h.x - bx, -h.y, -h.z + bz), P(-h.x + bx, -h.y, -h.z + bz), q * (Vector3.down + Vector3.back), ao * 0.82f, extraDust + 0.15f);
                // Top-Right, Top-Left, Bottom-Right, Bottom-Left
                AddQuadOriented(P(h.x - bx, h.y, -h.z + bz), P(h.x - bx, h.y, h.z - bz), P(h.x, h.y - by, h.z - bz), P(h.x, h.y - by, -h.z + bz), q * (Vector3.up + Vector3.right), ao, extraDust);
                AddQuadOriented(P(-h.x + bx, h.y, -h.z + bz), P(-h.x + bx, h.y, h.z - bz), P(-h.x, h.y - by, h.z - bz), P(-h.x, h.y - by, -h.z + bz), q * (Vector3.up + Vector3.left), ao, extraDust);
                AddQuadOriented(P(h.x - bx, -h.y, -h.z + bz), P(h.x - bx, -h.y, h.z - bz), P(h.x, -h.y + by, h.z - bz), P(h.x, -h.y + by, -h.z + bz), q * (Vector3.down + Vector3.right), ao * 0.82f, extraDust + 0.15f);
                AddQuadOriented(P(-h.x + bx, -h.y, -h.z + bz), P(-h.x + bx, -h.y, h.z - bz), P(-h.x, -h.y + by, h.z - bz), P(-h.x, -h.y + by, -h.z + bz), q * (Vector3.down + Vector3.left), ao * 0.82f, extraDust + 0.15f);
                // Vertical 4 corner chamfers
                AddQuadOriented(P(h.x - bx, -h.y + by, h.z), P(h.x, -h.y + by, h.z - bz), P(h.x, h.y - by, h.z - bz), P(h.x - bx, h.y - by, h.z), q * (Vector3.right + Vector3.forward), ao, extraDust);
                AddQuadOriented(P(-h.x + bx, -h.y + by, h.z), P(-h.x, -h.y + by, h.z - bz), P(-h.x, h.y - by, h.z - bz), P(-h.x + bx, h.y - by, h.z), q * (Vector3.left + Vector3.forward), ao, extraDust);
                AddQuadOriented(P(h.x - bx, -h.y + by, -h.z), P(h.x, -h.y + by, -h.z + bz), P(h.x, h.y - by, -h.z + bz), P(h.x - bx, h.y - by, -h.z), q * (Vector3.right + Vector3.back), ao, extraDust);
                AddQuadOriented(P(-h.x + bx, -h.y + by, -h.z), P(-h.x, -h.y + by, -h.z + bz), P(-h.x, h.y - by, -h.z + bz), P(-h.x + bx, h.y - by, -h.z), q * (Vector3.left + Vector3.back), ao, extraDust);

                // Cap all 8 beveled corner triangles so every box (especially side mirrors!) is 100% watertight
                foreach (int sx in new[] { -1, 1 })
                foreach (int sy in new[] { -1, 1 })
                foreach (int sz in new[] { -1, 1 })
                {
                    Vector3 cX = P(sx * h.x, sy * (h.y - by), sz * (h.z - bz));
                    Vector3 cY = P(sx * (h.x - bx), sy * h.y, sz * (h.z - bz));
                    Vector3 cZ = P(sx * (h.x - bx), sy * (h.y - by), sz * h.z);
                    AddTriOriented(cX, cY, cZ, q * new Vector3(sx, sy, sz), ao, extraDust);
                }
            }

            public void AddLoft(Vector3[,] grid, Vector3 outHint, float ao = 1f, float extraDust = 0f, bool smooth = true)
            {
                int rows = grid.GetLength(0);
                int colsCount = grid.GetLength(1);
                if (rows < 2 || colsCount < 2) return;

                // Determine consistent winding from center quad against outHint, then share vertices across the loft
                // so RecalculateNormals() creates true smooth curved automotive sheet metal (ZERO flat faceted shading!)
                int mr = rows / 2, mc = colsCount / 2;
                if (mr >= rows - 1) mr = rows - 2;
                if (mc >= colsCount - 1) mc = colsCount - 2;
                Vector3 sampleN = Vector3.Cross(grid[mr + 1, mc] - grid[mr, mc], grid[mr + 1, mc + 1] - grid[mr, mc]);
                bool flip = Vector3.Dot(sampleN, outHint) < 0f;
                Vector3 uvN = outHint.sqrMagnitude > 1e-6f ? outHint.normalized : Vector3.up;

                int baseIdx = verts.Count;
                for (int r = 0; r < rows; r++)
                for (int c = 0; c < colsCount; c++)
                {
                    Vector3 p = grid[r, c];
                    verts.Add(p);
                    uvs.Add(BoxUv(p, uvN));
                    cols.Add(CarCol(p, ao, extraDust));
                }

                for (int r = 0; r < rows - 1; r++)
                for (int c = 0; c < colsCount - 1; c++)
                {
                    int i00 = baseIdx + r * colsCount + c;
                    int i10 = baseIdx + (r + 1) * colsCount + c;
                    int i11 = i10 + 1;
                    int i01 = i00 + 1;
                    if (!flip)
                    {
                        tris.Add(i00); tris.Add(i10); tris.Add(i11);
                        tris.Add(i00); tris.Add(i11); tris.Add(i01);
                    }
                    else
                    {
                        tris.Add(i00); tris.Add(i01); tris.Add(i11);
                        tris.Add(i00); tris.Add(i11); tris.Add(i10);
                    }
                }
            }

            public void AddTube(Vector3 a, Vector3 b, float radA, float radB, int segs = 10, float ao = 1f, float extraDust = 0f, bool capEnds = false)
            {
                Vector3 axis = b - a;
                if (axis.sqrMagnitude < 1e-6f) return;
                Vector3 fwd = axis.normalized;
                Vector3 right = Vector3.Cross(Mathf.Abs(fwd.y) < 0.9f ? Vector3.up : Vector3.right, fwd).normalized;
                Vector3 up = Vector3.Cross(fwd, right).normalized;

                var ringA = new Vector3[segs + 1];
                var ringB = new Vector3[segs + 1];
                for (int s = 0; s <= segs; s++)
                {
                    float ang = (s % segs) * Mathf.PI * 2f / segs;
                    Vector3 d = right * Mathf.Cos(ang) + up * Mathf.Sin(ang);
                    ringA[s] = a + d * radA;
                    ringB[s] = b + d * radB;
                }
                for (int s = 0; s < segs; s++)
                {
                    Vector3 midOut = ((ringA[s] + ringA[s + 1] + ringB[s] + ringB[s + 1]) * 0.25f) - (a + b) * 0.5f;
                    AddQuadOriented(ringA[s], ringB[s], ringB[s + 1], ringA[s + 1], midOut, ao, extraDust);
                }
                if (capEnds)
                {
                    for (int s = 0; s < segs; s++)
                    {
                        AddTriOriented(a, ringA[s + 1], ringA[s], -fwd, ao * 0.7f, extraDust);
                        AddTriOriented(b, ringB[s], ringB[s + 1], fwd, ao * 0.85f, extraDust);
                    }
                }
            }

            public Mesh ToMesh(string name)
            {
                var m = new Mesh { name = name };
                if (verts.Count > 65000) m.indexFormat = IndexFormat.UInt32;
                m.SetVertices(verts);
                m.SetUVs(0, uvs);
                m.SetColors(cols);
                m.SetTriangles(tris, 0);
                m.RecalculateNormals();
                m.RecalculateTangents();
                m.RecalculateBounds();
                return m;
            }
        }

        // Smooth curved sedan width & height profile along Z (-2.12m rear bumper -> +2.14m front bumper)
        static float BodyHalfWidth(float z, float yNorm)
        {
            // Full body width ~0.91m at mid-body, gracefully tapered at front nose and rear bumper corners
            float noseTaper = z > 1.50f ? Mathf.Pow((z - 1.50f) / 0.64f, 1.85f) * 0.13f : 0f;
            float tailTaper = z < -1.55f ? Mathf.Pow((-1.55f - z) / 0.58f, 1.85f) * 0.11f : 0f;
            float baseW = 0.905f - noseTaper - tailTaper;
            // Realistic automotive lower-rocker pinch + bulging mid-door belly + subtle shoulder tumblehome!
            float belly = Mathf.Sin(yNorm * Mathf.PI) * 0.042f;
            float rockerPinch = yNorm < 0.22f ? (1f - yNorm / 0.22f) * 0.055f : 0f;
            float shoulderTuck = yNorm > 0.78f ? ((yNorm - 0.78f) / 0.22f) * 0.055f : 0f;
            return baseW + belly - rockerPinch - shoulderTuck;
        }

        static float BeltlineY(float z)
        {
            if (z >= 0.90f)
            {
                // Smoothly sloped Camry/Corolla hood line dropping toward front nose grille
                float u = Mathf.Clamp01((z - 0.90f) / 1.22f);
                return Mathf.Lerp(0.955f, 0.745f, Mathf.Pow(u, 1.22f));
            }
            if (z <= -1.35f)
            {
                // Slight graceful rear trunk deck taper
                float u = Mathf.Clamp01((-1.35f - z) / 0.76f);
                return Mathf.Lerp(0.975f, 0.885f, Mathf.Pow(u, 1.15f));
            }
            // Gently rising wedge beltline along cabin doors (-1.35 .. +0.90)
            float t = Mathf.InverseLerp(0.90f, -1.35f, z);
            return Mathf.Lerp(0.955f, 0.975f, t);
        }

        public static void BuildOrUpgrade(Transform sedan, List<Material> runtimeMats = null)
        {
            if (!sedan) return;
            if (sedan.Find(MarkerName)) return;

            // 1. Cleanly remove/disable old boxy exterior cubes & old Road trim (preserve Steering, Charm, Dash, Lights, Wheels!)
            var toDestroy = new List<GameObject>();
            for (int i = 0; i < sedan.childCount; i++)
            {
                var c = sedan.GetChild(i);
                if (!c) continue;
                if (c.name == "RealisticSedanBody" || c.name.StartsWith("RealisticSedan_"))
                {
                    toDestroy.Add(c.gameObject);
                    continue;
                }
                if (LegacyExteriorNames.Contains(c.name))
                    c.gameObject.SetActive(false);
            }
            foreach (var oldGo in toDestroy)
            {
                oldGo.SetActive(false);
                if (Application.isPlaying) Object.Destroy(oldGo);
                else Object.DestroyImmediate(oldGo);
            }

            // 2. Build photorealistic weathered automotive PBR materials (ZERO smooth plastic skin!)
            var paintTex = ChapterTwoRealisticNature.LoadPbrTex("RealCarPaint_Color");
            var paintNrm = ChapterTwoRealisticNature.LoadPbrTex("RealCarPaint_Normal");
            var dustTex  = ChapterTwoRealisticNature.LoadPbrTex("RealisticDirtRoad_Color") ?? ChapterTwoRealisticNature.LoadPbrTex("RealisticSoil_Color");
            var dustNrm  = ChapterTwoRealisticNature.LoadPbrTex("RealisticDirtRoad_Normal") ?? ChapterTwoRealisticNature.LoadPbrTex("RealisticSoil_Normal");
            var metalTex = ChapterTwoRealisticNature.LoadPbrTex("Metal033_Color");
            var metalNrm = ChapterTwoRealisticNature.LoadPbrTex("Metal033_Normal");
            var grilleTex = ChapterTwoRealisticNature.LoadPbrTex("CarGrilleMesh_Color");
            var grilleNrm = ChapterTwoRealisticNature.LoadPbrTex("CarGrilleMesh_Normal");
            var tireTex  = ChapterTwoRealisticNature.LoadPbrTex("RealCarTire_Color") ?? ChapterTwoRealisticNature.LoadPbrTex("TireRubberTread_Color");
            var tireNrm  = ChapterTwoRealisticNature.LoadPbrTex("RealCarTire_Normal") ?? ChapterTwoRealisticNature.LoadPbrTex("TireRubberTread_Normal");
            var lensTex  = ChapterTwoRealisticNature.LoadPbrTex("RealCarLens_Color");
            var lensNrm  = ChapterTwoRealisticNature.LoadPbrTex("RealCarLens_Normal");
            var glassTex = ChapterTwoRealisticNature.LoadPbrTex("TintedCarGlass_Color");
            var glassNrm = ChapterTwoRealisticNature.LoadPbrTex("TintedCarGlass_Normal");
            var plateTex = Resources.Load<Texture2D>("ChapterTwo/Textures/Car_KhmerPlate");

            Material Track(Material m)
            {
                m.enableInstancing = true;
                if (Application.isPlaying && runtimeMats != null) runtimeMats.Add(m);
                return m;
            }

            var paintSh = Resources.Load<Shader>("ChapterTwo/RealCarPaint") ?? Shader.Find("ThatNight/RealCarPaint") ?? Shader.Find("Standard");
            var paintMat = Track(new Material(paintSh) { name = "RealCar_WeatheredBodyPaint" });
            paintMat.SetColor("_Color", new Color(0.72f, 0.82f, 0.90f, 1f));
            if (paintTex) paintMat.SetTexture("_MainTex", paintTex);
            if (paintNrm && paintMat.HasProperty("_BumpMap")) { paintMat.SetTexture("_BumpMap", paintNrm); paintMat.EnableKeyword("_NORMALMAP"); }
            if (paintMat.HasProperty("_BumpScale")) paintMat.SetFloat("_BumpScale", 0.18f);
            if (dustTex && paintMat.HasProperty("_DustTex")) paintMat.SetTexture("_DustTex", dustTex);
            if (dustNrm && paintMat.HasProperty("_DustBump")) paintMat.SetTexture("_DustBump", dustNrm);
            if (paintMat.HasProperty("_DustTint")) paintMat.SetColor("_DustTint", new Color(0.50f, 0.33f, 0.21f, 1f));
            if (paintMat.HasProperty("_DustAmount")) paintMat.SetFloat("_DustAmount", 0.44f);
            if (paintMat.HasProperty("_Metallic")) paintMat.SetFloat("_Metallic", 0.52f);
            if (paintMat.HasProperty("_Glossiness")) paintMat.SetFloat("_Glossiness", 0.54f);

            var fabTex = Resources.Load<Texture2D>("RemasterPBR/Fabric035_Color");
            var fabNrm = Resources.Load<Texture2D>("RemasterPBR/Fabric035_Normal");

            var trimMat = Track(new Material(Shader.Find("Standard")) { name = "RealCar_DarkRubberTrim", color = new Color(0.11f, 0.115f, 0.125f) });
            if (fabTex) { trimMat.mainTexture = fabTex; trimMat.mainTextureScale = new Vector2(4f, 4f); }
            if (fabNrm) { trimMat.SetTexture("_BumpMap", fabNrm); trimMat.SetFloat("_BumpScale", 0.28f); trimMat.EnableKeyword("_NORMALMAP"); }
            trimMat.SetFloat("_Metallic", 0.04f);
            trimMat.SetFloat("_Glossiness", 0.16f);

            var cabinMat = Track(new Material(Shader.Find("Standard")) { name = "RealCar_CabinInterior", color = new Color(0.17f, 0.18f, 0.20f) });
            if (fabTex) { cabinMat.mainTexture = fabTex; cabinMat.mainTextureScale = new Vector2(4f, 4f); }
            if (fabNrm) { cabinMat.SetTexture("_BumpMap", fabNrm); cabinMat.SetFloat("_BumpScale", 0.36f); cabinMat.EnableKeyword("_NORMALMAP"); }
            cabinMat.SetFloat("_Metallic", 0.02f);
            cabinMat.SetFloat("_Glossiness", 0.14f);

            var grilleMat = Track(new Material(Shader.Find("Standard")) { name = "RealCar_RadiatorGrille", color = new Color(0.24f, 0.25f, 0.27f) });
            if (grilleTex) { grilleMat.mainTexture = grilleTex; grilleMat.mainTextureScale = new Vector2(3.5f, 2.2f); }
            if (grilleNrm) { grilleMat.SetTexture("_BumpMap", grilleNrm); grilleMat.SetFloat("_BumpScale", 1.25f); grilleMat.EnableKeyword("_NORMALMAP"); }
            grilleMat.SetFloat("_Metallic", 0.42f);
            grilleMat.SetFloat("_Glossiness", 0.34f);

            var chromeMat = Track(new Material(Shader.Find("Standard")) { name = "RealCar_WeatheredChrome", color = new Color(0.76f, 0.78f, 0.80f) });
            if (metalTex) { chromeMat.mainTexture = metalTex; chromeMat.mainTextureScale = new Vector2(2f, 2f); }
            if (metalNrm) { chromeMat.SetTexture("_BumpMap", metalNrm); chromeMat.SetFloat("_BumpScale", 0.45f); chromeMat.EnableKeyword("_NORMALMAP"); }
            chromeMat.SetFloat("_Metallic", 0.82f);
            chromeMat.SetFloat("_Glossiness", 0.62f);

            var headLensMat = Track(new Material(Shader.Find("Standard")) { name = "RealCar_HeadlightLens", color = new Color(0.95f, 0.92f, 0.82f) });
            if (lensTex) headLensMat.mainTexture = lensTex;
            if (lensNrm) { headLensMat.SetTexture("_BumpMap", lensNrm); headLensMat.SetFloat("_BumpScale", 1.35f); headLensMat.EnableKeyword("_NORMALMAP"); }
            headLensMat.SetFloat("_Metallic", 0.22f);
            headLensMat.SetFloat("_Glossiness", 0.76f);
            headLensMat.EnableKeyword("_EMISSION");
            headLensMat.SetColor("_EmissionColor", new Color(1.0f, 0.88f, 0.62f) * 0.88f);

            var amberLensMat = Track(new Material(Shader.Find("Standard")) { name = "RealCar_AmberTurnLens", color = new Color(0.92f, 0.48f, 0.08f) });
            if (lensTex) amberLensMat.mainTexture = lensTex;
            if (lensNrm) { amberLensMat.SetTexture("_BumpMap", lensNrm); amberLensMat.SetFloat("_BumpScale", 1.25f); amberLensMat.EnableKeyword("_NORMALMAP"); }
            amberLensMat.SetFloat("_Metallic", 0.12f);
            amberLensMat.SetFloat("_Glossiness", 0.72f);
            amberLensMat.EnableKeyword("_EMISSION");
            amberLensMat.SetColor("_EmissionColor", new Color(0.85f, 0.36f, 0.04f) * 0.22f);

            var tailLensMat = Track(new Material(Shader.Find("Standard")) { name = "RealCar_TaillightRubyLens", color = new Color(0.68f, 0.08f, 0.06f) });
            if (lensTex) tailLensMat.mainTexture = lensTex;
            if (lensNrm) { tailLensMat.SetTexture("_BumpMap", lensNrm); tailLensMat.SetFloat("_BumpScale", 1.35f); tailLensMat.EnableKeyword("_NORMALMAP"); }
            tailLensMat.SetFloat("_Metallic", 0.14f);
            tailLensMat.SetFloat("_Glossiness", 0.74f);
            tailLensMat.EnableKeyword("_EMISSION");
            tailLensMat.SetColor("_EmissionColor", new Color(0.82f, 0.09f, 0.04f) * 0.62f);

            var glassMat = Track(new Material(Shader.Find("Standard")) { name = "RealCar_TintedDustGlass", color = new Color(0.11f, 0.16f, 0.20f) });
            if (glassTex) { glassMat.mainTexture = glassTex; glassMat.mainTextureScale = new Vector2(2f, 2f); }
            if (glassNrm) { glassMat.SetTexture("_BumpMap", glassNrm); glassMat.SetFloat("_BumpScale", 0.22f); glassMat.EnableKeyword("_NORMALMAP"); }
            glassMat.SetFloat("_Metallic", 0.34f);
            glassMat.SetFloat("_Glossiness", 0.68f);

            var plateMat = Track(new Material(Shader.Find("Standard")) { name = "RealCar_KhmerPlate", color = new Color(0.92f, 0.90f, 0.86f) });
            if (plateTex) plateMat.mainTexture = plateTex;
            plateMat.SetFloat("_Metallic", 0.15f);
            plateMat.SetFloat("_Glossiness", 0.28f);

            var tireMat = Track(new Material(Shader.Find("Standard")) { name = "RealCar_DustyTireRubber", color = Color.white });
            if (tireTex) tireMat.mainTexture = tireTex;
            if (tireNrm) { tireMat.SetTexture("_BumpMap", tireNrm); tireMat.SetFloat("_BumpScale", 1.55f); tireMat.EnableKeyword("_NORMALMAP"); }
            tireMat.SetFloat("_Metallic", 0.0f);
            tireMat.SetFloat("_Glossiness", 0.10f);

            // 3. Sculpt all exterior body assemblies into clean batched meshes!
            var bodyRoot = new GameObject("RealisticSedanBody").transform;
            bodyRoot.SetParent(sedan, false);
            var marker = new GameObject(MarkerName);
            marker.transform.SetParent(sedan, false);

            var bPaint  = new CarMeshBuilder();
            var bTrim   = new CarMeshBuilder();
            var bCabin  = new CarMeshBuilder();
            var bGrille = new CarMeshBuilder();
            var bChrome = new CarMeshBuilder();
            var bHead   = new CarMeshBuilder();
            var bAmber  = new CarMeshBuilder();
            var bTail   = new CarMeshBuilder();
            var bGlass  = new CarMeshBuilder();
            var bPlate  = new CarMeshBuilder();

            BuildContouredHoodAndTrunk(bPaint);
            BuildSculptedSidesWithWheelArches(bPaint, bTrim);
            BuildCurvedGreenhouseAndPillars(bPaint, bTrim, bGlass);
            BuildCabinInterior(bCabin, bTrim, bChrome);
            BuildFrontAndRearFascias(bPaint, bTrim, bGrille, bChrome, bHead, bAmber, bTail, bPlate);
            BuildExteriorHardware(bPaint, bTrim, bChrome);

            void Emit(string name, CarMeshBuilder b, Material mat)
            {
                if (b.verts.Count == 0) return;
                var go = new GameObject(name);
                go.transform.SetParent(bodyRoot, false);
                go.AddComponent<MeshFilter>().sharedMesh = b.ToMesh(name);
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
                mr.lightProbeUsage = LightProbeUsage.Off;
            }

            Emit("Sedan_PaintedBody",     bPaint,  paintMat);
            Emit("Sedan_DarkRubberTrim",  bTrim,   trimMat);
            Emit("Sedan_CabinInterior",   bCabin,  cabinMat);
            Emit("Sedan_RadiatorGrille",  bGrille, grilleMat);
            Emit("Sedan_ChromeHardware",  bChrome, chromeMat);
            Emit("Sedan_HeadlightLenses", bHead,   headLensMat);
            Emit("Sedan_TurnSignalLens",  bAmber,  amberLensMat);
            Emit("Sedan_TaillightLenses", bTail,   tailLensMat);
            Emit("Sedan_CurvedGlass",     bGlass,  glassMat);
            Emit("Sedan_LicensePlates",   bPlate,  plateMat);

            // 4. Replace flat cylinder wheels with ONE shared sculpted 3D toroidal tire + 5-twin-spoke alloy wheel mesh!
            Mesh wheelMesh = BuildSculptedWheelMesh();
            var wheelMats = new[] { tireMat, chromeMat, trimMat };
            for (int i = 0; i < sedan.childCount; i++)
            {
                var w = sedan.GetChild(i);
                if (!w || w.name != "Wheel") continue;
                for (int c = w.childCount - 1; c >= 0; c--)
                {
                    var oldChild = w.GetChild(c).gameObject;
                    oldChild.SetActive(false);
                    if (Application.isPlaying) Object.Destroy(oldChild);
                    else Object.DestroyImmediate(oldChild);
                }
                bool isLeft = w.localPosition.x < 0f;
                var wmGo = new GameObject("SculptedWheelMesh");
                wmGo.transform.SetParent(w, false);
                wmGo.transform.localPosition = Vector3.zero;
                // Mesh outer face points toward +X -> flip 180 deg around Y on left side so alloy spokes face outward!
                wmGo.transform.localEulerAngles = new Vector3(0f, isLeft ? 180f : 0f, 0f);
                wmGo.AddComponent<MeshFilter>().sharedMesh = wheelMesh;
                var mr = wmGo.AddComponent<MeshRenderer>();
                mr.sharedMaterials = wheelMats;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
                mr.lightProbeUsage = LightProbeUsage.Off;
            }
        }

        static void BuildContouredHoodAndTrunk(CarMeshBuilder bPaint)
        {
            // A. Contoured Hood (Bonnet): gentle arched dome + subtle center power bulge + rounded nose curve!
            float[] hoodZ = { 0.88f, 1.06f, 1.28f, 1.54f, 1.78f, 1.98f, 2.09f };
            float[] xFrac = { -1.0f, -0.84f, -0.52f, -0.22f, 0f, 0.22f, 0.52f, 0.84f, 1.0f };
            var hGrid = new Vector3[hoodZ.Length, xFrac.Length];
            for (int rz = 0; rz < hoodZ.Length; rz++)
            {
                float z = hoodZ[rz];
                float hw = BodyHalfWidth(z, 0.96f);
                float baseY = BeltlineY(z);
                float noseDrop = rz == hoodZ.Length - 1 ? -0.045f : (rz == hoodZ.Length - 2 ? -0.014f : 0f);
                for (int cx = 0; cx < xFrac.Length; cx++)
                {
                    float xf = xFrac[cx];
                    float ax = Mathf.Abs(xf);
                    // Crown arch across hood width + subtle twin hood character ribs at |xf|=0.52
                    // Outer edges (|xf|=1.0) sit flush on BeltlineY(z) so zero slit opens along the fender seam!
                    float arch = (1f - ax * ax) * 0.058f;
                    float rib = Mathf.Exp(-Mathf.Pow((ax - 0.48f) / 0.14f, 2f)) * 0.012f;
                    hGrid[rz, cx] = new Vector3(xf * hw, baseY + arch + rib + noseDrop, z);
                }
            }
            bPaint.AddLoft(hGrid, Vector3.up, 1.0f, 0f);

            // B. Contoured Trunk Decklid (Boot): softly crowned rear deck tapering cleanly down into rear fascia
            float[] bootZ = { -1.36f, -1.56f, -1.78f, -1.97f, -2.07f };
            var tGrid = new Vector3[bootZ.Length, xFrac.Length];
            for (int rz = 0; rz < bootZ.Length; rz++)
            {
                float z = bootZ[rz];
                float hw = BodyHalfWidth(z, 0.96f);
                float baseY = BeltlineY(z);
                float lipKick = rz == bootZ.Length - 2 ? 0.010f : (rz == bootZ.Length - 1 ? -0.032f : 0f);
                for (int cx = 0; cx < xFrac.Length; cx++)
                {
                    float xf = xFrac[cx];
                    float ax = Mathf.Abs(xf);
                    float arch = (1f - ax * ax) * 0.045f;
                    tGrid[rz, cx] = new Vector3(xf * hw, baseY + arch + lipKick, z);
                }
            }
            bPaint.AddLoft(tGrid, Vector3.up, 1.0f, 0.06f);
        }

        static void BuildSculptedSidesWithWheelArches(CarMeshBuilder bPaint, CarMeshBuilder bTrim)
        {
            // Sculpt BOTH left (-1) and right (+1) body sides with:
            // - Contoured lower rocker + bulging door belly + sharp beltline shoulder crease
            // - TRUE circular carved wheel arches at z = +1.37 (front) and z = -1.37 (rear) with flared fender lips
            // - Recessed dark wheel-well inner tubs behind all 4 tires (ZERO wheel clipping!)
            const float wheelY = 0.325f;
            const float archR = 0.395f;
            const float sillY = 0.245f;

            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 outDir = Vector3.right * side;

                // Helper: smooth side panel strip between zA and zB (where there is NO wheel cutout)
                void AddSideStrip(float[] zs, float yBot, bool includeTopRoll)
                {
                    float[] yFracs = { 0f, 0.22f, 0.50f, 0.78f, 1.0f };
                    var grid = new Vector3[zs.Length, yFracs.Length];
                    for (int iz = 0; iz < zs.Length; iz++)
                    {
                        float z = zs[iz];
                        float topY = BeltlineY(z);
                        for (int iy = 0; iy < yFracs.Length; iy++)
                        {
                            float yf = yFracs[iy];
                            float y = Mathf.Lerp(yBot, topY, yf);
                            float x = BodyHalfWidth(z, yf) * side;
                            grid[iz, iy] = new Vector3(x, y, z);
                        }
                    }
                    bPaint.AddLoft(grid, outDir, 1.0f, 0f);
                }

                // 1. Mid-body doors (exact watertight endpoints meeting front & rear wheel arch outer edges!)
                AddSideStrip(new[] { -0.975f, -0.68f, -0.35f, -0.02f, 0.32f, 0.65f, 0.975f }, sillY, true);
                // 2. Front nose side overhang (+1.765 .. +2.09)
                AddSideStrip(new[] { 1.765f, 1.93f, 2.09f }, sillY + 0.03f, true);
                // 3. Rear quarter overhang (-2.07 .. -1.765)
                AddSideStrip(new[] { -2.07f, -1.92f, -1.765f }, sillY + 0.03f, true);

                // 4. Sculpted Wheel Arch Rings + Smoothly Feathered Fender Flares + Dark Inner Wheel-Well Liners!
                foreach (float wz in new[] { -1.37f, 1.37f })
                {
                    const int segs = 14;
                    float wellInnerX = 0.58f * side;
                    // Build smooth lofted fender cheek grid (3 rows: arch lip -> mid cheek -> beltline shoulder)
                    var archGrid = new Vector3[segs + 1, 3];

                    for (int s = 0; s <= segs; s++)
                    {
                        float u = s / (float)segs;
                        float ang = Mathf.Lerp(Mathf.PI, 0f, u);
                        float z = wz + Mathf.Cos(ang) * archR;
                        float yLip = Mathf.Max(sillY, wheelY + Mathf.Sin(ang) * archR);
                        float topY = BeltlineY(z);
                        float yN = Mathf.Clamp01((yLip - sillY) / Mathf.Max(0.1f, topY - sillY));

                        // Smooth sine flare tapers to 0.000 at start & end -> 100% seamless watertight fender transition!
                        float flare = Mathf.Sin(u * Mathf.PI) * 0.024f;
                        float xLip = (BodyHalfWidth(z, yN) + flare) * side;
                        float yMid = Mathf.Lerp(yLip, topY, 0.52f);
                        float xMid = (BodyHalfWidth(z, Mathf.Lerp(yN, 1f, 0.52f)) + flare * 0.45f) * side;
                        float xTop = BodyHalfWidth(z, 1.0f) * side;

                        archGrid[s, 0] = new Vector3(xLip, yLip, z);
                        archGrid[s, 1] = new Vector3(xMid, yMid, z);
                        archGrid[s, 2] = new Vector3(xTop, topY, z);
                    }
                    bPaint.AddLoft(archGrid, outDir, 0.98f, 0.14f);

                    for (int s = 0; s < segs; s++)
                    {
                        Vector3 pLip0 = archGrid[s, 0];
                        Vector3 pLip1 = archGrid[s + 1, 0];
                        Vector3 pIn0 = new Vector3(pLip0.x - 0.045f * side, pLip0.y - 0.008f, pLip0.z);
                        Vector3 pIn1 = new Vector3(pLip1.x - 0.045f * side, pLip1.y - 0.008f, pLip1.z);
                        Vector3 pDeep0 = new Vector3(wellInnerX, pLip0.y + 0.03f, pLip0.z);
                        Vector3 pDeep1 = new Vector3(wellInnerX, pLip1.y + 0.03f, pLip1.z);
                        Vector3 radIn = new Vector3(0f, wheelY - (pLip0.y + pLip1.y) * 0.5f, wz - (pLip0.z + pLip1.z) * 0.5f);

                        bTrim.AddQuadOriented(pLip0, pLip1, pIn1, pIn0, radIn, 0.52f, 0.65f);
                        bTrim.AddQuadOriented(pIn0, pIn1, pDeep1, pDeep0, radIn, 0.28f, 0.85f);
                    }

                    // Close the dark inner vertical wheel-well backwall so you NEVER see daylight through wheel arches!
                    bTrim.AddBeveledBox(new Vector3(wellInnerX, 0.54f, wz), new Vector3(0.05f, 0.56f, 0.80f), Vector3.zero, 0.01f, 0.25f, 0.8f);
                }

                // 5. Underbody dark chassis pan & side rocker skirts sealing bottom cleanly
                bTrim.AddBeveledBox(new Vector3(0.84f * side, sillY - 0.02f, 0f), new Vector3(0.08f, 0.07f, 1.94f), Vector3.zero, 0.015f, 0.45f, 0.85f);
            }

            // Full solid underbody dark chassis floor pan (prevents seeing ground through cabin/engine bay!)
            bTrim.AddBeveledBox(new Vector3(0f, 0.24f, 0.02f), new Vector3(1.56f, 0.08f, 3.85f), Vector3.zero, 0.02f, 0.25f, 0.90f);
        }

        static void BuildCurvedGreenhouseAndPillars(CarMeshBuilder bPaint, CarMeshBuilder bTrim, CarMeshBuilder bGlass)
        {
            // A. Gently Arched Curved Roof Crown (z = -0.96 .. +0.36, y = 1.49 .. 1.56m)
            float[] rZ = { -0.96f, -0.64f, -0.30f, 0.04f, 0.36f };
            float[] xF = { -1.0f, -0.78f, -0.40f, 0f, 0.40f, 0.78f, 1.0f };
            var rGrid = new Vector3[rZ.Length, xF.Length];
            for (int rz = 0; rz < rZ.Length; rz++)
            {
                float z = rZ[rz];
                float zCrown = Mathf.Sin(rz / (float)(rZ.Length - 1) * Mathf.PI) * 0.028f;
                float hw = Mathf.Lerp(0.695f, 0.715f, Mathf.Sin(rz / (float)(rZ.Length - 1) * Mathf.PI));
                for (int cx = 0; cx < xF.Length; cx++)
                {
                    float xf = xF[cx];
                    float arch = (1f - xf * xf) * 0.056f;
                    rGrid[rz, cx] = new Vector3(xf * hw, 1.495f + arch + zCrown, z);
                }
            }
            bPaint.AddLoft(rGrid, Vector3.up, 1.0f, 0f);
            // Inner dark headliner underside so looking up inside cabin looks like real car upholstery
            bTrim.AddLoft(rGrid, Vector3.down, 0.38f, 0f);

            // B. Sleek Swept Automotive A-Pillars, B-Pillars, C-Pillars & Roof Cant Rails (zero pipe look!)
            for (int side = -1; side <= 1; side += 2)
            {
                // Roof side drip rail / header beam (trimmed cleanly flush with front & rear glass headers!)
                bPaint.AddBeveledBox(new Vector3(0.708f * side, 1.495f, -0.30f), new Vector3(0.068f, 0.060f, 1.30f), new Vector3(0f, 0f, -12f * side), 0.016f, 0.95f);
                // Rubber rain gutter trim along roof edges
                bTrim.AddBeveledBox(new Vector3(0.688f * side, 1.522f, -0.30f), new Vector3(0.020f, 0.014f, 1.26f), Vector3.zero, 0.004f, 0.65f);

                // Swept sculpted A-pillar (thin & sleek so driver view stays wide open!)
                Vector3 aBot = new Vector3(0.845f * side, 0.955f, 0.90f);
                Vector3 aTop = new Vector3(0.705f * side, 1.505f, 0.36f);
                bPaint.AddTube(aBot, aTop, 0.042f, 0.036f, 8, 0.95f, 0.05f, true);
                bTrim.AddTube(aBot + Vector3.forward * 0.018f - Vector3.right * side * 0.015f, aTop + Vector3.forward * 0.018f - Vector3.right * side * 0.015f, 0.018f, 0.016f, 6, 0.55f);

                // Flush dark B-pillar (between front & rear doors — classic late-90s sedan blackout B-pillar!)
                Vector3 bBot = new Vector3(0.848f * side, 0.96f, -0.34f);
                Vector3 bTop = new Vector3(0.718f * side, 1.495f, -0.34f);
                bTrim.AddTube(bBot, bTop, 0.054f, 0.048f, 6, 0.68f);

                // Wide sculpted sedan C-pillar (trapezoidal tapered sheet-metal rear pillar!)
                Vector3 cFBot = new Vector3(0.842f * side, 0.97f, -1.16f);
                Vector3 cRBot = new Vector3(0.835f * side, 0.96f, -1.48f);
                Vector3 cFTop = new Vector3(0.705f * side, 1.50f, -0.78f);
                Vector3 cRTop = new Vector3(0.695f * side, 1.50f, -0.96f);
                Vector3 cOut = new Vector3(side * 0.9f, 0.35f, -0.25f);
                bPaint.AddQuadOriented(cFBot, cRBot, cRTop, cFTop, cOut, 0.96f, 0.05f);
                // Rear thickness edge of C-pillar
                Vector3 cRBotIn = new Vector3(0.76f * side, 0.96f, -1.48f);
                Vector3 cRTopIn = new Vector3(0.65f * side, 1.50f, -0.96f);
                bPaint.AddQuadOriented(cRBot, cRBotIn, cRTopIn, cRTop, Vector3.back, 0.85f, 0.08f);
                // Rubber side window sill weatherstrip along bottom of glass
                bTrim.AddBeveledBox(new Vector3(0.855f * side, 0.968f, -0.18f), new Vector3(0.036f, 0.030f, 2.22f), Vector3.zero, 0.008f, 0.55f);

                // Outward-facing flush Side Door Glass (single-sided outward -> 100% invisible from inside cabin!)
                Vector3 gFLB = new Vector3(0.836f * side, 0.965f,  0.86f);
                Vector3 gFLT = new Vector3(0.706f * side, 1.485f,  0.36f);
                Vector3 gMB  = new Vector3(0.838f * side, 0.970f, -0.34f);
                Vector3 gMT  = new Vector3(0.712f * side, 1.490f, -0.34f);
                Vector3 gRLB = new Vector3(0.834f * side, 0.972f, -1.16f);
                Vector3 gRLT = new Vector3(0.704f * side, 1.485f, -0.78f);
                bGlass.AddQuadOriented(gFLB, gMB, gMT, gFLT, Vector3.right * side, 1f);
                bGlass.AddQuadOriented(gMB, gRLB, gRLT, gMT, Vector3.right * side, 1f);
            }

            // C. Curved Outward-Facing Front Windshield & Rear Window (4-column gentle bow -> real car curvature!)
            //    Single-sided outward so driver eye at (-0.374, 1.234, -0.258) sees straight out with ZERO obstruction!
            float[] gX = { -1.0f, -0.55f, 0f, 0.55f, 1.0f };
            var fwGrid = new Vector3[2, gX.Length];
            var rwGrid = new Vector3[2, gX.Length];
            for (int i = 0; i < gX.Length; i++)
            {
                float xf = gX[i];
                float bow = (1f - xf * xf) * 0.055f;
                float archY = (1f - xf * xf) * 0.042f;
                fwGrid[0, i] = new Vector3(xf * 0.82f, 0.965f + archY * 0.5f, 0.89f + bow);
                fwGrid[1, i] = new Vector3(xf * 0.695f, 1.495f + archY, 0.36f + bow * 0.7f);
                rwGrid[0, i] = new Vector3(xf * 0.80f, 0.975f + archY * 0.4f, -1.46f - bow * 0.8f);
                rwGrid[1, i] = new Vector3(xf * 0.69f, 1.495f + archY, -0.95f - bow * 0.6f);
            }
            bGlass.AddLoft(fwGrid, new Vector3(0f, 0.65f, 0.76f), 1f);
            bGlass.AddLoft(rwGrid, new Vector3(0f, 0.65f, -0.76f), 1f);

            // Dark rubber cowl deck at windshield base + twin windshield wipers
            bTrim.AddBeveledBox(new Vector3(0f, 0.955f, 0.91f), new Vector3(1.58f, 0.036f, 0.14f), new Vector3(14f, 0f, 0f), 0.008f, 0.50f);
            bTrim.AddTube(new Vector3(-0.56f, 0.975f, 0.92f), new Vector3(-0.08f, 1.015f, 0.86f), 0.009f, 0.007f, 5, 0.40f);
            bTrim.AddTube(new Vector3( 0.06f, 0.975f, 0.92f), new Vector3( 0.56f, 1.015f, 0.86f), 0.009f, 0.007f, 5, 0.40f);
        }

        /// <summary>
        /// Builds the complete watertight interior cabin shell (left & right door cards, armrests, door handles,
        /// A/B/C-pillar interior trim, mirror corner gussets, lower front firewall, cowl seal, center console,
        /// rear bulkhead/parcel shelf, and roof windshield headers) so looking left, right, down, or back during
        /// the car ride NEVER sees through the car body while keeping 100% clearance inside the exterior paint shell.
        /// </summary>
        static void BuildCabinInterior(CarMeshBuilder bCabin, CarMeshBuilder bTrim, CarMeshBuilder bChrome)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                // 1. Full-length solid interior door & quarter-panel backing wall (|x| = 0.777 .. 0.833 < 0.850 outer body)
                bCabin.AddBeveledBox(new Vector3(0.805f * side, 0.605f, -0.26f), new Vector3(0.056f, 0.725f, 2.44f), Vector3.zero, 0.008f, 0.62f, 0f);
                // Upper inner door sill cap bridging solidly from inner card (0.782) out into exterior weatherstrip (0.854)
                bTrim.AddBeveledBox(new Vector3(0.818f * side, 0.956f, -0.18f), new Vector3(0.072f, 0.038f, 2.24f), Vector3.zero, 0.008f, 0.55f, 0f);
                // Padded upper door shoulder bolster
                bCabin.AddBeveledBox(new Vector3(0.778f * side, 0.875f, -0.24f), new Vector3(0.030f, 0.115f, 2.08f), Vector3.zero, 0.009f, 0.68f, 0f);

                // 2. Authentic front & rear door armrests, lower pockets, and interior chrome latch handles
                bTrim.AddBeveledBox(new Vector3(0.752f * side, 0.665f,  0.08f), new Vector3(0.064f, 0.056f, 0.62f), Vector3.zero, 0.014f, 0.56f, 0f);
                bTrim.AddBeveledBox(new Vector3(0.756f * side, 0.670f, -0.74f), new Vector3(0.056f, 0.052f, 0.46f), Vector3.zero, 0.012f, 0.52f, 0f);
                bTrim.AddBeveledBox(new Vector3(0.768f * side, 0.425f,  0.16f), new Vector3(0.028f, 0.145f, 0.54f), Vector3.zero, 0.008f, 0.44f, 0f);
                // Recessed door release bezel + metallic pull lever
                bTrim.AddBeveledBox(new Vector3(0.774f * side, 0.822f,  0.29f), new Vector3(0.020f, 0.062f, 0.135f), Vector3.zero, 0.006f, 0.40f, 0f);
                bChrome.AddBeveledBox(new Vector3(0.764f * side, 0.822f, 0.29f), new Vector3(0.012f, 0.024f, 0.095f), Vector3.zero, 0.004f, 0.88f, 0f);

                // 3. Mirror-mount front window corner triangle gusset & lower B-pillar inner column
                Vector3 gBotF = new Vector3(0.822f * side, 0.960f, 0.88f);
                Vector3 gBotR = new Vector3(0.822f * side, 0.960f, 0.69f);
                Vector3 gTop  = new Vector3(0.795f * side, 1.115f, 0.74f);
                Vector3 gIn   = Vector3.right * (-side);
                bTrim.AddTriOriented(gBotF, gBotR, gTop, gIn, 0.42f, 0f);
                bTrim.AddTriOriented(gBotF + Vector3.right * (side * 0.025f), gBotR + Vector3.right * (side * 0.025f), gTop + Vector3.right * (side * 0.025f), -gIn, 0.48f, 0f);
                bTrim.AddBeveledBox(new Vector3(0.785f * side, 0.61f, -0.34f), new Vector3(0.048f, 0.72f, 0.125f), Vector3.zero, 0.010f, 0.48f, 0f);

                // 4. Inner A-pillar upholstery trim & solid inner C-pillar face (prevents seeing out through C-pillar!)
                bCabin.AddTube(new Vector3(0.822f * side, 0.945f, 0.89f), new Vector3(0.692f * side, 1.500f, 0.36f), 0.036f, 0.032f, 8, 0.65f, 0f, true);
                Vector3 cFBotIn = new Vector3(0.805f * side, 0.96f, -1.16f);
                Vector3 cRBotIn = new Vector3(0.785f * side, 0.96f, -1.46f);
                Vector3 cFTopIn = new Vector3(0.680f * side, 1.495f, -0.78f);
                Vector3 cRTopIn = new Vector3(0.665f * side, 1.495f, -0.96f);
                Vector3 cInDir = new Vector3(-side * 0.9f, -0.25f, 0.30f);
                bCabin.AddQuadOriented(cFBotIn, cRBotIn, cRTopIn, cFTopIn, cInDir, 0.56f, 0f);
                // Front thickness edge of C-pillar bridging outer & inner faces cleanly
                bTrim.AddQuadOriented(new Vector3(0.842f * side, 0.97f, -1.16f), cFBotIn, cFTopIn, new Vector3(0.705f * side, 1.50f, -0.78f), Vector3.forward, 0.45f, 0f);

                // 5. Inner roof side cant rail sealing upper doorway cleanly against headliner
                bCabin.AddBeveledBox(new Vector3(0.692f * side, 1.490f, -0.30f), new Vector3(0.056f, 0.056f, 1.32f), new Vector3(0f, 0f, -10f * side), 0.012f, 0.58f, 0f);
            }

            // 6. Solid Front Firewall Bulkhead & Cowl Deck Seal (closes every gap below & beside the dashboard!)
            bCabin.AddBeveledBox(new Vector3(0f, 0.59f, 0.90f), new Vector3(1.66f, 0.72f, 0.08f), Vector3.zero, 0.012f, 0.38f, 0f);
            bTrim.AddBeveledBox(new Vector3(0f, 0.940f, 0.85f), new Vector3(1.64f, 0.054f, 0.24f), Vector3.zero, 0.010f, 0.45f, 0f);
            // Lower dash knee bolster under steering column & glovebox
            bCabin.AddBeveledBox(new Vector3(0f, 0.65f, 0.68f), new Vector3(1.64f, 0.11f, 0.36f), Vector3.zero, 0.012f, 0.42f, 0f);

            // 7. Cabin Floor Carpet + Center Transmission Tunnel & Console
            bTrim.AddBeveledBox(new Vector3(0f, 0.285f, -0.22f), new Vector3(1.60f, 0.034f, 2.36f), Vector3.zero, 0.008f, 0.30f, 0f);
            bCabin.AddBeveledBox(new Vector3(0f, 0.43f,  0.02f), new Vector3(0.26f, 0.29f, 1.16f), Vector3.zero, 0.022f, 0.46f, 0f);
            bCabin.AddBeveledBox(new Vector3(0f, 0.57f,  0.54f), new Vector3(0.26f, 0.24f, 0.32f), new Vector3(-24f, 0f, 0f), 0.018f, 0.48f, 0f);

            // 8. Rear Cabin Bulkhead, Rear Bench Seatback & Parcel Shelf (tucked cleanly inside rear glass)
            bCabin.AddBeveledBox(new Vector3(0f, 0.62f, -1.24f), new Vector3(1.56f, 0.72f, 0.16f), new Vector3(-12f, 0f, 0f), 0.024f, 0.46f, 0f);
            bCabin.AddBeveledBox(new Vector3(0f, 0.942f, -1.25f), new Vector3(1.50f, 0.044f, 0.30f), Vector3.zero, 0.008f, 0.48f, 0f);

            // 9. Front & Rear Roof Windshield Headers + Folded Sun Visors (tucked cleanly below outer roof arch!)
            bCabin.AddBeveledBox(new Vector3(0f, 1.466f,  0.37f), new Vector3(1.32f, 0.050f, 0.095f), Vector3.zero, 0.012f, 0.56f, 0f);
            bCabin.AddBeveledBox(new Vector3(0f, 1.466f, -0.92f), new Vector3(1.30f, 0.050f, 0.090f), Vector3.zero, 0.012f, 0.50f, 0f);
            foreach (int side in new[] { -1, 1 })
                bCabin.AddBeveledBox(new Vector3(0.33f * side, 1.448f, 0.39f), new Vector3(0.34f, 0.020f, 0.12f), new Vector3(18f, 0f, 0f), 0.006f, 0.62f, 0f);
        }

        static void BuildFrontAndRearFascias(
            CarMeshBuilder bPaint, CarMeshBuilder bTrim, CarMeshBuilder bGrille, CarMeshBuilder bChrome,
            CarMeshBuilder bHead, CarMeshBuilder bAmber, CarMeshBuilder bTail, CarMeshBuilder bPlate)
        {
            // ==================== FRONT FASCIA (+Z) ====================
            // Solid front fascia backing wall sealing the nose cleanly behind grille & headlights
            bPaint.AddBeveledBox(new Vector3(0f, 0.62f, 2.04f), new Vector3(1.66f, 0.34f, 0.14f), Vector3.zero, 0.035f, 0.90f, 0.18f);

            // Wrap-around sculpted front bumper (weathered dark petrol-slate painted bumper + dusty dark lower valance!)
            bPaint.AddBeveledBox(new Vector3(0f, 0.44f, 2.10f), new Vector3(1.74f, 0.22f, 0.19f), new Vector3(4f, 0f, 0f), 0.048f, 0.92f, 0.12f);
            bTrim.AddBeveledBox(new Vector3(0f, 0.30f, 2.09f), new Vector3(1.68f, 0.095f, 0.17f), Vector3.zero, 0.022f, 0.50f, 0.85f);
            // Black protective bumper rub-strip across front
            bTrim.AddBeveledBox(new Vector3(0f, 0.495f, 2.185f), new Vector3(1.64f, 0.042f, 0.035f), Vector3.zero, 0.010f, 0.58f, 0.55f);

            // Lower bumper wide air-dam intake + recessed fog-lamp pockets
            bGrille.AddBeveledBox(new Vector3(0f, 0.37f, 2.175f), new Vector3(0.92f, 0.105f, 0.04f), Vector3.zero, 0.010f, 0.45f, 0.70f);
            for (int s = -1; s <= 1; s += 2)
            {
                bTrim.AddBeveledBox(new Vector3(s * 0.64f, 0.37f, 2.175f), new Vector3(0.24f, 0.095f, 0.035f), Vector3.zero, 0.012f, 0.42f, 0.72f);
                bHead.AddBeveledBox(new Vector3(s * 0.64f, 0.37f, 2.188f), new Vector3(0.14f, 0.062f, 0.020f), Vector3.zero, 0.008f, 0.95f);
            }

            // Iconic late-90s Cambodian Toyota Camry radiator grille: chrome surround + mesh + center bar + oval badge!
            bChrome.AddBeveledBox(new Vector3(0f, 0.675f, 2.105f), new Vector3(0.84f, 0.165f, 0.048f), new Vector3(-5f, 0f, 0f), 0.016f, 0.92f);
            bGrille.AddBeveledBox(new Vector3(0f, 0.675f, 2.122f), new Vector3(0.76f, 0.125f, 0.035f), new Vector3(-5f, 0f, 0f), 0.008f, 0.55f);
            bChrome.AddBeveledBox(new Vector3(0f, 0.675f, 2.138f), new Vector3(0.74f, 0.022f, 0.022f), Vector3.zero, 0.005f, 0.95f);
            bChrome.AddBeveledBox(new Vector3(0f, 0.675f, 2.148f), new Vector3(0.11f, 0.072f, 0.020f), Vector3.zero, 0.016f, 1.0f);

            // Multi-chamber crystal headlights + wrap-around amber corner turn signals!
            for (int s = -1; s <= 1; s += 2)
            {
                // Recessed chrome reflector housing
                bChrome.AddBeveledBox(new Vector3(s * 0.62f, 0.682f, 2.095f), new Vector3(0.36f, 0.145f, 0.055f), new Vector3(-4f, s * 6f, 0f), 0.016f, 0.96f);
                // Fluted glass main headlamp lens
                bHead.AddBeveledBox(new Vector3(s * 0.595f, 0.682f, 2.118f), new Vector3(0.285f, 0.126f, 0.038f), new Vector3(-4f, s * 6f, 0f), 0.014f, 1.0f);
                // Wrap-around amber corner turn-signal lens
                bAmber.AddBeveledBox(new Vector3(s * 0.785f, 0.680f, 2.065f), new Vector3(0.115f, 0.122f, 0.110f), new Vector3(-3f, s * 16f, 0f), 0.016f, 1.0f);
            }

            // Front Cambodian license plate — RIGHT-SIDE-UP facing +Z!
            bTrim.AddBeveledBox(new Vector3(0f, 0.42f, 2.192f), new Vector3(0.45f, 0.145f, 0.018f), Vector3.zero, 0.006f, 0.55f);
            bPlate.AddQuad(
                new Vector3( 0.21f, 0.355f, 2.203f),
                new Vector3(-0.21f, 0.355f, 2.203f),
                new Vector3(-0.21f, 0.485f, 2.203f),
                new Vector3( 0.21f, 0.485f, 2.203f),
                1f, 0f, autoUv: false,
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f));

            // ==================== REAR FASCIA (-Z) ====================
            // Solid sculpted rear trunk face panel
            bPaint.AddBeveledBox(new Vector3(0f, 0.70f, -2.01f), new Vector3(1.66f, 0.36f, 0.15f), Vector3.zero, 0.035f, 0.92f, 0.28f);
            // Wrap-around contoured rear bumper + lower dark valance + bumper scuff pad
            bPaint.AddBeveledBox(new Vector3(0f, 0.45f, -2.07f), new Vector3(1.74f, 0.23f, 0.19f), new Vector3(-3f, 0f, 0f), 0.048f, 0.92f, 0.16f);
            bTrim.AddBeveledBox(new Vector3(0f, 0.305f, -2.06f), new Vector3(1.68f, 0.095f, 0.17f), Vector3.zero, 0.022f, 0.48f, 0.90f);
            bTrim.AddBeveledBox(new Vector3(0f, 0.515f, -2.155f), new Vector3(1.62f, 0.044f, 0.035f), Vector3.zero, 0.010f, 0.55f, 0.62f);

            // Chrome trunk garnish bar & recessed license plate pocket
            bChrome.AddBeveledBox(new Vector3(0f, 0.815f, -2.088f), new Vector3(0.76f, 0.028f, 0.024f), Vector3.zero, 0.006f, 0.96f);
            bTrim.AddBeveledBox(new Vector3(0f, 0.705f, -2.082f), new Vector3(0.49f, 0.17f, 0.022f), Vector3.zero, 0.008f, 0.42f);

            // Rear Cambodian license plate (2A-4829) — FIXED RIGHT-SIDE-UP facing -Z!!
            // Looking from -Z toward +Z: left is -X, right is +X, bottom is -Y, top is +Y!
            bPlate.AddQuad(
                new Vector3(-0.215f, 0.635f, -2.096f),
                new Vector3(-0.215f, 0.775f, -2.096f),
                new Vector3( 0.215f, 0.775f, -2.096f),
                new Vector3( 0.215f, 0.635f, -2.096f),
                1f, 0f, autoUv: false,
                new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f));

            // Multi-element wrap-around Ruby-Red / Amber / Clear-Reverse Taillights!
            for (int s = -1; s <= 1; s += 2)
            {
                // Dark taillight bezel frame
                bTrim.AddBeveledBox(new Vector3(s * 0.625f, 0.745f, -2.065f), new Vector3(0.42f, 0.165f, 0.052f), new Vector3(3f, -s * 5f, 0f), 0.014f, 0.45f);
                // Main ruby-red upper & lower brake/tail fluted lens
                bTail.AddBeveledBox(new Vector3(s * 0.635f, 0.772f, -2.085f), new Vector3(0.39f, 0.095f, 0.036f), new Vector3(3f, -s * 5f, 0f), 0.012f, 1.0f);
                // Outer amber rear turn indicator band
                bAmber.AddBeveledBox(new Vector3(s * 0.715f, 0.700f, -2.082f), new Vector3(0.21f, 0.048f, 0.036f), new Vector3(3f, -s * 6f, 0f), 0.010f, 1.0f);
                // Inner clear-white reverse lamp lens
                bHead.AddBeveledBox(new Vector3(s * 0.515f, 0.700f, -2.086f), new Vector3(0.15f, 0.048f, 0.034f), new Vector3(3f, -s * 4f, 0f), 0.010f, 0.90f);
            }

            // Real metallic exhaust tailpipe emerging cleanly under right rear bumper!
            bChrome.AddTube(new Vector3(0.56f, 0.255f, -1.78f), new Vector3(0.56f, 0.242f, -2.16f), 0.036f, 0.038f, 10, 0.68f, 0.45f, false);
            bTrim.AddTube(new Vector3(0.56f, 0.244f, -2.10f), new Vector3(0.56f, 0.242f, -2.162f), 0.028f, 0.030f, 8, 0.12f, 0.9f, true);
        }

        static void BuildExteriorHardware(CarMeshBuilder bPaint, CarMeshBuilder bTrim, CarMeshBuilder bChrome)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                // Sculpted aerodynamic side-view mirrors on angled black stalks + flush recessed mirror glass
                bTrim.AddTube(new Vector3(0.84f * side, 0.985f, 0.52f), new Vector3(0.955f * side, 1.045f, 0.46f), 0.024f, 0.020f, 6, 0.55f);
                bPaint.AddBeveledBox(new Vector3(0.985f * side, 1.065f, 0.455f), new Vector3(0.200f, 0.116f, 0.115f), new Vector3(0f, -side * 10f, 0f), 0.032f, 0.95f);
                bChrome.AddBeveledBox(new Vector3(0.985f * side, 1.065f, 0.398f), new Vector3(0.152f, 0.076f, 0.008f), new Vector3(0f, -side * 10f, 0f), 0.003f, 0.90f);

                // Side body lower rubber protective rub-strip + crisp door panel shutline gaps
                bTrim.AddBeveledBox(new Vector3(0.925f * side, 0.565f, -0.02f), new Vector3(0.028f, 0.044f, 1.88f), Vector3.zero, 0.008f, 0.52f, 0.55f);
                // Vertical dark panel gap seams (front fender/door, front/rear door, rear door/quarter)
                foreach (float sz in new[] { 0.86f, -0.34f, -1.04f })
                    bTrim.AddBeveledBox(new Vector3(0.916f * side, 0.68f, sz), new Vector3(0.014f, 0.54f, 0.010f), Vector3.zero, 0.002f, 0.25f);

                // Exterior door pull handles (front & rear doors) with recessed dark finger pockets
                foreach (float hz in new[] { -0.14f, -0.84f })
                {
                    bTrim.AddBeveledBox(new Vector3(0.902f * side, 0.845f, hz), new Vector3(0.024f, 0.046f, 0.165f), Vector3.zero, 0.008f, 0.35f);
                    bChrome.AddBeveledBox(new Vector3(0.924f * side, 0.848f, hz), new Vector3(0.026f, 0.028f, 0.142f), Vector3.zero, 0.008f, 0.96f);
                }

                // Contoured rubber mudflaps behind all 4 wheel arches (classic Cambodian red-dirt road detail!)
                bTrim.AddBeveledBox(new Vector3(0.84f * side, 0.24f,  0.955f), new Vector3(0.20f, 0.21f, 0.024f), new Vector3(8f, 0f, 0f), 0.006f, 0.35f, 0.95f);
                bTrim.AddBeveledBox(new Vector3(0.84f * side, 0.24f, -1.785f), new Vector3(0.20f, 0.21f, 0.024f), new Vector3(10f, 0f, 0f), 0.006f, 0.35f, 0.95f);
            }
        }

        /// <summary>
        /// Builds ONE shared sculpted 3D toroidal tire + recessed 5-twin-spoke metallic alloy wheel + ventilated brake rotor
        /// (3 submeshes: 0 = dusty rubber tire, 1 = metallic alloy rim/spokes/lugs, 2 = dark inner barrel & brake caliper).
        /// Outer face points toward +X; instanced cleanly across all 4 spinning Wheel transforms!
        /// </summary>
        static Mesh BuildSculptedWheelMesh()
        {
            const int radSegs = 24;
            const float outerR = 0.335f;
            const float rimR = 0.212f;
            const float halfW = 0.106f;

            var verts = new List<Vector3>(700);
            var uvs = new List<Vector2>(700);
            var cols = new List<Color>(700);
            var tireTris = new List<int>(1000);
            var rimTris = new List<int>(600);
            var darkTris = new List<int>(400);

            // 1. Submesh 0: Rounded Toroidal Tire Profile (bulged sidewalls + curved shoulder + flat tread contact patch!)
            // Profile (x = across tire width, r = radius from hub, u = texture U across width)
            Vector3[] profile =
            {
                new Vector3(-halfW * 0.86f, rimR,           0.00f),
                new Vector3(-halfW * 1.03f, rimR + 0.055f,  0.14f),
                new Vector3(-halfW * 0.98f, outerR - 0.022f,0.24f),
                new Vector3(-halfW * 0.78f, outerR,         0.32f),
                new Vector3( 0f,            outerR + 0.004f,0.50f),
                new Vector3( halfW * 0.78f, outerR,         0.68f),
                new Vector3( halfW * 0.98f, outerR - 0.022f,0.76f),
                new Vector3( halfW * 1.03f, rimR + 0.055f,  0.86f),
                new Vector3( halfW * 0.86f, rimR,           1.00f)
            };

            int tBase = verts.Count;
            int pLen = profile.Length;
            for (int i = 0; i <= radSegs; i++)
            {
                float v = (i / (float)radSegs) * 2.0f;
                float ang = (i % radSegs) * Mathf.PI * 2f / radSegs;
                float cy = Mathf.Cos(ang), cz = Mathf.Sin(ang);
                for (int p = 0; p < pLen; p++)
                {
                    float x = profile[p].x;
                    float r = profile[p].y;
                    verts.Add(new Vector3(x, cy * r, cz * r));
                    uvs.Add(new Vector2(profile[p].z, v));
                    cols.Add(Color.white);
                }
            }
            for (int i = 0; i < radSegs; i++)
            for (int p = 0; p < pLen - 1; p++)
            {
                int a = tBase + i * pLen + p;
                int b = tBase + (i + 1) * pLen + p;
                // Outward-facing toroidal tire winding (100% solid rubber sidewalls & chunky tread!)
                tireTris.Add(a); tireTris.Add(b + 1); tireTris.Add(a + 1);
                tireTris.Add(a); tireTris.Add(b);     tireTris.Add(b + 1);
            }

            // Helper to emit a small box into a specific submesh list
            void AddPartBox(List<int> targetTris, Vector3 pos, Vector3 size, Quaternion rot)
            {
                Vector3 h = size * 0.5f;
                Vector3[] cs =
                {
                    pos + rot * new Vector3(-h.x, -h.y, -h.z),
                    pos + rot * new Vector3( h.x, -h.y, -h.z),
                    pos + rot * new Vector3( h.x,  h.y, -h.z),
                    pos + rot * new Vector3(-h.x,  h.y, -h.z),
                    pos + rot * new Vector3(-h.x, -h.y,  h.z),
                    pos + rot * new Vector3( h.x, -h.y,  h.z),
                    pos + rot * new Vector3( h.x,  h.y,  h.z),
                    pos + rot * new Vector3(-h.x,  h.y,  h.z)
                };
                int[,] faces =
                {
                    { 0, 3, 2, 1 }, { 4, 5, 6, 7 },
                    { 0, 1, 5, 4 }, { 3, 7, 6, 2 },
                    { 0, 4, 7, 3 }, { 1, 2, 6, 5 }
                };
                for (int f = 0; f < 6; f++)
                {
                    int vb = verts.Count;
                    for (int k = 0; k < 4; k++)
                    {
                        verts.Add(cs[faces[f, k]]);
                        uvs.Add(new Vector2(k == 1 || k == 2 ? 1f : 0f, k >= 2 ? 1f : 0f));
                        cols.Add(Color.white);
                    }
                    targetTris.Add(vb); targetTris.Add(vb + 1); targetTris.Add(vb + 2);
                    targetTris.Add(vb); targetTris.Add(vb + 2); targetTris.Add(vb + 3);
                }
            }

            void AddDiscRing(List<int> targetTris, float x0, float r0, float x1, float r1, bool flip)
            {
                int b0 = verts.Count;
                for (int i = 0; i <= radSegs; i++)
                {
                    float ang = (i % radSegs) * Mathf.PI * 2f / radSegs;
                    float cy = Mathf.Cos(ang), cz = Mathf.Sin(ang);
                    verts.Add(new Vector3(x0, cy * r0, cz * r0));
                    uvs.Add(new Vector2(0.5f + cy * 0.45f, 0.5f + cz * 0.45f));
                    cols.Add(Color.white);
                    verts.Add(new Vector3(x1, cy * r1, cz * r1));
                    uvs.Add(new Vector2(0.5f + cy * 0.35f, 0.5f + cz * 0.35f));
                    cols.Add(Color.white);
                }
                for (int i = 0; i < radSegs; i++)
                {
                    int a = b0 + i * 2;
                    int b = b0 + (i + 1) * 2;
                    if (!flip)
                    {
                        targetTris.Add(a); targetTris.Add(a + 1); targetTris.Add(b + 1);
                        targetTris.Add(a); targetTris.Add(b + 1); targetTris.Add(b);
                    }
                    else
                    {
                        targetTris.Add(a); targetTris.Add(b + 1); targetTris.Add(a + 1);
                        targetTris.Add(a); targetTris.Add(b); targetTris.Add(b + 1);
                    }
                }
            }

            // 2. Submesh 1: Deep-Dish Alloy Rim Lip + Center Hub Cap + 5 Sculpted Twin Alloy Spokes + 5 Lug Nuts!
            AddDiscRing(rimTris, halfW * 0.88f, rimR + 0.008f, halfW * 0.80f, rimR - 0.022f, flip: true);
            AddDiscRing(rimTris, halfW * 0.80f, rimR - 0.022f, halfW * 0.34f, rimR - 0.028f, flip: true);
            // Central recessed hub dish & cap
            AddDiscRing(rimTris, halfW * 0.54f, 0.072f, halfW * 0.62f, 0.036f, flip: true);
            AddDiscRing(rimTris, halfW * 0.62f, 0.036f, halfW * 0.62f, 0.001f, flip: true);
            // Ventilated metallic brake rotor disc visible behind spokes!
            AddDiscRing(rimTris, halfW * 0.10f, 0.148f, halfW * 0.10f, 0.055f, flip: true);

            for (int sp = 0; sp < 5; sp++)
            {
                float baseAng = sp * 72f;
                // Twin sculpted angled alloy spokes curving from hub out to rim lip
                foreach (float off in new[] { -11f, 11f })
                {
                    float a = (baseAng + off) * Mathf.Deg2Rad;
                    Vector3 mid = new Vector3(halfW * 0.64f, Mathf.Cos(a) * 0.126f, Mathf.Sin(a) * 0.126f);
                    Quaternion r = Quaternion.Euler(baseAng + off, 0f, 0f) * Quaternion.Euler(0f, 0f, -14f);
                    AddPartBox(rimTris, mid, new Vector3(0.026f, 0.145f, 0.022f), r);
                }
                // Chrome lug nut tucked around center hub
                float la = (baseAng + 36f) * Mathf.Deg2Rad;
                Vector3 lp = new Vector3(halfW * 0.58f, Mathf.Cos(la) * 0.048f, Mathf.Sin(la) * 0.048f);
                AddPartBox(rimTris, lp, new Vector3(0.022f, 0.015f, 0.015f), Quaternion.Euler(baseAng, 0f, 0f));
            }

            // 3. Submesh 2: Dark inner wheel barrel & solid backplate + brake caliper
            AddDiscRing(darkTris, -halfW * 0.85f, rimR, -halfW * 0.85f, 0.001f, flip: false);
            AddDiscRing(darkTris, halfW * 0.34f, rimR - 0.028f, -halfW * 0.85f, rimR - 0.025f, flip: true);
            AddDiscRing(darkTris, halfW * 0.04f, 0.175f, halfW * 0.04f, 0.001f, flip: true);
            AddPartBox(darkTris, new Vector3(halfW * 0.16f, 0.08f, -0.11f), new Vector3(0.055f, 0.085f, 0.060f), Quaternion.Euler(32f, 0f, 0f));

            var mesh = new Mesh { name = "SedanRealisticWheel" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(cols);
            mesh.subMeshCount = 3;
            mesh.SetTriangles(tireTris, 0);
            mesh.SetTriangles(rimTris, 1);
            mesh.SetTriangles(darkTris, 2);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
