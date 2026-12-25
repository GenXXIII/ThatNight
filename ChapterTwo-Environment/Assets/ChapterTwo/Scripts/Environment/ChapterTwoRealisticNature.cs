using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ThatNight.ChapterTwo
{
    /// <summary>
    /// Single-source-of-truth photorealistic 3D nature, terrain, road, mountain ridge, palm,
    /// tropical bush, wild grass tuft, boulder, and tree-stump builders shared identically by
    /// both Edit Mode (ChapterTwoSceneSync) and Play Mode (RootsDirector).
    /// </summary>
    public static class ChapterTwoRealisticNature
    {
        const string PbrRes = "ChapterTwo/RealisticPBR/";

        public static Texture2D LoadPbrTex(string name)
        {
            var t = Resources.Load<Texture2D>(PbrRes + name);
#if UNITY_EDITOR
            if (!t)
            {
                string[] exts = { ".png", ".jpg" };
                foreach (string e in exts)
                {
                    t = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ChapterTwo/Resources/" + PbrRes + name + e);
                    if (t) return t;
                }
            }
#endif
            return t;
        }

        // =========================================================================
        // 1. PHOTOREALISTIC SHARED MATERIALS (IMAGE 1 SOIL, WEDDING BARK, CUTOUTS)
        // =========================================================================

        public static void ConfigureGroundMaterial(Material mat, bool isMountainRidge = false)
        {
            if (!mat) return;
            var vg = Shader.Find("ThatNight/VillageGround");
            if (vg) mat.shader = vg;

            var soilC = LoadPbrTex("RealisticForestSoil_Color");
            var soilN = LoadPbrTex("RealisticForestSoil_Normal");
            var grassC = LoadPbrTex("Ground037_Color");
            var grassN = LoadPbrTex("Ground037_Normal");
            var rockC = LoadPbrTex("RealisticCliffRock_Color");
            var rockN = LoadPbrTex("RealisticCliffRock_Normal");

            if (soilC) mat.SetTexture("_MainTex", soilC);
            if (soilN) mat.SetTexture("_BumpMap", soilN);
            if (grassC) mat.SetTexture("_GrassTex", grassC);
            if (grassN) mat.SetTexture("_GrassBump", grassN);
            if (rockC && mat.HasProperty("_RockTex")) mat.SetTexture("_RockTex", rockC);
            if (rockN && mat.HasProperty("_RockBump")) mat.SetTexture("_RockBump", rockN);

            mat.SetColor("_Color", isMountainRidge ? new Color(0.82f, 0.76f, 0.68f, 1f) : new Color(0.92f, 0.82f, 0.72f, 1f));
            if (mat.HasProperty("_GrassTint"))
                mat.SetColor("_GrassTint", isMountainRidge ? new Color(0.44f, 0.52f, 0.28f, 1f) : new Color(0.54f, 0.60f, 0.30f, 1f));
            if (mat.HasProperty("_DryGrassTint"))
                mat.SetColor("_DryGrassTint", isMountainRidge ? new Color(0.54f, 0.50f, 0.30f, 1f) : new Color(0.68f, 0.58f, 0.32f, 1f));
            if (mat.HasProperty("_TileScale"))
                mat.SetFloat("_TileScale", isMountainRidge ? 0.18f : 0.50f);
            if (mat.HasProperty("_SoilPatchStrength"))
                mat.SetFloat("_SoilPatchStrength", isMountainRidge ? 0.52f : 0.80f);
            if (mat.HasProperty("_RockSlopeStart"))
                mat.SetFloat("_RockSlopeStart", isMountainRidge ? 0.38f : 0.24f);

            mat.enableInstancing = true;
        }

        public static Material CreateGroundMaterial(string matName, bool isMountainRidge = false)
        {
            var sh = Shader.Find("ThatNight/VillageGround") ?? Shader.Find("Standard");
            var mat = new Material(sh) { name = matName };
            ConfigureGroundMaterial(mat, isMountainRidge);
            return mat;
        }

        public static void ConfigureCutoutFoliageMaterial(Material mat, string colorTexName, string normalTexName, Color tint, float wind, float cutoff = 0.36f)
        {
            if (!mat) return;
            var sh = Shader.Find("ThatNight/ForestFoliage");
            if (sh) mat.shader = sh;
            var c = LoadPbrTex(colorTexName);
            var n = LoadPbrTex(normalTexName);
            if (c) mat.SetTexture("_MainTex", c);
            if (n && mat.HasProperty("_BumpMap")) mat.SetTexture("_BumpMap", n);
            if (mat.HasProperty("_BumpScale")) mat.SetFloat("_BumpScale", 0.88f);
            if (mat.HasProperty("_Cutoff")) mat.SetFloat("_Cutoff", cutoff);
            if (mat.HasProperty("_Wind")) mat.SetFloat("_Wind", wind);
            if (mat.HasProperty("_Translucency")) mat.SetFloat("_Translucency", 0.32f);
            mat.color = tint;
            mat.enableInstancing = true;
        }

        public static Material CreateGrassTuftMaterial()
        {
            var sh = Shader.Find("ThatNight/WildGrassBlade") ?? Shader.Find("Standard");
            var m = new Material(sh) { name = "RealisticWildGrass", enableInstancing = true };
            var c = LoadPbrTex("WildGrassBlade_Color");
            var n = LoadPbrTex("WildGrassBlade_Normal");
            if (c) m.SetTexture("_MainTex", c);
            if (n && m.HasProperty("_BumpMap")) m.SetTexture("_BumpMap", n);
            if (m.HasProperty("_BumpScale")) m.SetFloat("_BumpScale", 1.35f);
            m.SetColor("_Color", new Color(0.95f, 0.97f, 0.88f, 1f));
            if (m.HasProperty("_DryTint")) m.SetColor("_DryTint", new Color(0.86f, 0.74f, 0.42f, 1f));
            if (m.HasProperty("_Translucency")) m.SetFloat("_Translucency", 0.34f);
            return m;
        }

        /// <summary>
        /// Builds a hand-hewn, organically weathered, chamfered & slightly crooked single Khmer hardwood post
        /// (for the One-Leg Abandoned Khmer Spirit House — ZERO smooth factory cube/cylinder skin!).
        /// </summary>
        public static Mesh BuildRoughHewnPostMesh(float length, float halfWidth, int seed = 31)
        {
            const int rings = 16;
            const int segs = 12; // 4 chamfered faces -> organic hand-axed timber silhouette
            int stride = segs + 1;
            var verts = new List<Vector3>((rings + 1) * stride);
            var uvs = new List<Vector2>((rings + 1) * stride);
            var tris = new List<int>(rings * segs * 6);

            float sx = seed * 1.47f, sz = seed * 2.83f;
            for (int r = 0; r <= rings; r++)
            {
                float u = r / (float)rings;
                float y = u * length;
                // Subtle natural warp/crook from decades outdoors
                float crookX = (Mathf.PerlinNoise(u * 2.1f + sx, sz) - 0.5f) * 0.028f * Mathf.Sin(u * Mathf.PI);
                float crookZ = (Mathf.PerlinNoise(sx, u * 2.1f + sz) - 0.5f) * 0.028f * Mathf.Sin(u * Mathf.PI);
                // Slight hand-hewn thickening at base rot collar & slight neck narrowing near top
                float taper = Mathf.Lerp(1.12f, 0.94f, u);
                for (int s = 0; s <= segs; s++)
                {
                    float a = (s % segs) * (Mathf.PI * 2f / segs) + Mathf.PI * 0.125f;
                    float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                    // Superellipse (squircle) profile = authentic hand-axed chamfered Cambodian square timber post!
                    float maxC = Mathf.Max(Mathf.Abs(ca), Mathf.Abs(sa));
                    float sqR = Mathf.Lerp(1.0f / Mathf.Max(0.001f, maxC), 1.0f, 0.24f);
                    float grain = 1f + (Mathf.PerlinNoise(ca * 2.5f + sx, u * 6.5f + sz) - 0.5f) * 0.14f;
                    float rx = ca * sqR * halfWidth * taper * grain;
                    float rz = sa * sqR * halfWidth * taper * grain;
                    verts.Add(new Vector3(crookX + rx, y, crookZ + rz));
                    uvs.Add(new Vector2((s / (float)segs) * 1.0f, y * 1.35f));
                }
            }
            for (int r = 0; r < rings; r++)
            for (int s = 0; s < segs; s++)
            {
                int a = r * stride + s;
                int b = (r + 1) * stride + s;
                tris.Add(a); tris.Add(b); tris.Add(b + 1);
                tris.Add(a); tris.Add(b + 1); tris.Add(a + 1);
            }
            var mesh = new Mesh { name = "KhmerRoughHewnPost" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh GetSharedGrassPatchMesh()
        {
#if UNITY_EDITOR
            var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<Mesh>("Assets/ChapterTwo/Meshes/RealisticWildGrassPatch.asset");
            if (asset) return asset;
#endif
            return BuildGrassTuftMesh();
        }

        public static Material GetSharedGrassPatchMaterial()
        {
#if UNITY_EDITOR
            var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/ChapterTwo/Materials/RealisticWildGrass.mat");
            if (asset)
            {
                asset.enableInstancing = true;
                return asset;
            }
#endif
            return CreateGrassTuftMaterial();
        }

        /// <summary>
        /// Loads the ONE single shared normal tree asset (RealisticJungleTree + Forest trunk bark + Mango leaves)
        /// used across Aunt's House, Mountain Ridges, Wedding, Hill Road, Highway, and Horror Forest to minimize CPU work.
        /// </summary>
        public static bool TryGetSharedTreeAsset(Transform fallbackTemplate, out Mesh treeMesh, out Material barkMat, out Material leafMat)
        {
            treeMesh = null;
            barkMat = GetWeddingHardwoodBarkMaterial();
            leafMat = null;
#if UNITY_EDITOR
            treeMesh = UnityEditor.AssetDatabase.LoadAssetAtPath<Mesh>("Assets/ChapterOne/Forest/Meshes/RealisticJungleTree.asset");
            leafMat = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/ChapterOne/Materials/Mango leaves.mat");
#endif
            if ((!treeMesh || !leafMat) && fallbackTemplate)
            {
                var mf = fallbackTemplate.GetComponentInChildren<MeshFilter>(true);
                var mr = fallbackTemplate.GetComponentInChildren<MeshRenderer>(true);
                if (!treeMesh && mf && mf.sharedMesh) treeMesh = mf.sharedMesh;
                if (!leafMat && mr && mr.sharedMaterials != null && mr.sharedMaterials.Length >= 2)
                    leafMat = mr.sharedMaterials[1];
            }
            if (!treeMesh || !leafMat)
            {
                // Runtime fallback: grab the exact shared mesh & materials from any active InstancedForestTrees cell
                var cell = UnityEngine.Object.FindFirstObjectByType<ThatNight.ChapterOne.InstancedForestTrees>(FindObjectsInactive.Include);
                if (cell)
                {
                    if (!treeMesh) treeMesh = cell.treeMesh;
                    if (!barkMat && cell.barkMaterial) barkMat = cell.barkMaterial;
                    if (!leafMat) leafMat = cell.leafMaterial;
                }
            }
            if (barkMat) barkMat.enableInstancing = true;
            if (leafMat) leafMat.enableInstancing = true;
            return treeMesh != null && barkMat != null && leafMat != null;
        }

        /// <summary>
        /// Exact authentic Wedding House (01 HOUSE) ThatNight/WeatheredSurface PBR material palette,
        /// shared identically by Aunt's House, Village Fences, and the real wooden Save Place building!
        /// </summary>
        public struct WeddingHousePalette
        {
            public Material weatheredTeak;
            public Material darkHardwood;
            public Material wornFloorboards;
            public Material oldClayTiles;
            public Material wornAluminum;
            public Material earthenwareGlaze;
            public Material ceremonialBrass;
            public Material reedMat;
            public Material kramaScarf;
            public Material bambooWeave;
        }

        public static WeddingHousePalette LoadWeddingHousePalette(Transform yardHint = null)
        {
            var p = new WeddingHousePalette();

            Material LoadMat(string fileName, string fallbackSceneMatch)
            {
#if UNITY_EDITOR
                var m = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/ChapterOne/Materials/" + fileName);
                if (m)
                {
                    m.enableInstancing = true;
                    return m;
                }
#endif
                if (yardHint)
                {
                    foreach (var r in yardHint.GetComponentsInChildren<Renderer>(true))
                    {
                        var ms = r.sharedMaterials;
                        if (ms == null) continue;
                        for (int i = 0; i < ms.Length; i++)
                            if (ms[i] && ms[i].name.IndexOf(fallbackSceneMatch, StringComparison.OrdinalIgnoreCase) >= 0)
                                return ms[i];
                    }
                }
                foreach (var mAll in Resources.FindObjectsOfTypeAll<Material>())
                    if (mAll && mAll.name.Equals(fallbackSceneMatch, StringComparison.OrdinalIgnoreCase))
                        return mAll;
                return null;
            }

            Material Fallback(Material existing, string name, Color col, string texBase, float gloss, float metal, float bump)
            {
                if (existing) return existing;
                var sh = Shader.Find("ThatNight/WeatheredSurface") ?? Shader.Find("Standard");
                var m = new Material(sh) { name = name, color = col, enableInstancing = true };
                m.SetFloat("_Glossiness", gloss);
                m.SetFloat("_Metallic", metal);
                if (!string.IsNullOrEmpty(texBase))
                {
                    var ct = LoadPbrTex(texBase + "_Color") ?? Resources.Load<Texture2D>("RemasterPBR/" + texBase + "_Color");
                    var nt = LoadPbrTex(texBase + "_Normal") ?? Resources.Load<Texture2D>("RemasterPBR/" + texBase + "_Normal");
                    if (ct) m.SetTexture("_MainTex", ct);
                    if (nt && m.HasProperty("_BumpMap"))
                    {
                        m.SetTexture("_BumpMap", nt);
                        if (m.HasProperty("_BumpScale")) m.SetFloat("_BumpScale", bump);
                        m.EnableKeyword("_NORMALMAP");
                    }
                }
                return m;
            }

            p.weatheredTeak    = Fallback(LoadMat("Weathered teak.mat", "Weathered teak"), "Weathered teak", new Color(0.70f, 0.65f, 0.57f), "Planks037A", 0.14f, 0f, 0.85f);
            p.darkHardwood     = Fallback(LoadMat("Dark hardwood.mat", "Dark hardwood"), "Dark hardwood", new Color(0.38f, 0.33f, 0.26f), "Planks037A", 0.14f, 0f, 0.85f);
            p.wornFloorboards  = Fallback(LoadMat("Worn floorboards.mat", "Worn floorboards"), "Worn floorboards", new Color(0.71f, 0.65f, 0.54f), "WoodFloor051", 0.16f, 0f, 0.78f);
            p.oldClayTiles     = Fallback(LoadMat("Old clay tiles.mat", "Old clay tiles"), "Old clay tiles", new Color(0.47f, 0.41f, 0.34f), "RoofingTiles014B", 0.12f, 0f, 1.15f);
            p.wornAluminum     = Fallback(LoadMat("Worn aluminum.mat", "Worn aluminum"), "Worn aluminum", new Color(0.44f, 0.47f, 0.44f), "Metal033", 0.28f, 0.52f, 0.72f);
            p.earthenwareGlaze = Fallback(LoadMat("Worn earthenware glaze.mat", "Worn earthenware glaze"), "Worn earthenware glaze", new Color(0.39f, 0.26f, 0.14f), "Ground054", 0.22f, 0f, 0.90f);
            p.ceremonialBrass  = Fallback(LoadMat("Old ceremonial brass.mat", "Old ceremonial brass"), "Old ceremonial brass", new Color(0.65f, 0.43f, 0.13f), "Metal033", 0.48f, 0.75f, 0.55f);
            p.reedMat          = Fallback(LoadMat("Faded reed sitting mat.mat", "Faded reed sitting mat"), "Faded reed sitting mat", new Color(0.52f, 0.39f, 0.21f), "Fabric035", 0.08f, 0f, 0.70f);
            p.kramaScarf       = Fallback(LoadMat("Checked Kroma scarf.mat", "Checked Kroma scarf"), "Checked Kroma scarf", new Color(0.75f, 0.28f, 0.25f), "Fabric035", 0.08f, 0f, 0.65f);
            p.bambooWeave      = Fallback(LoadMat("Rolled reed mat weave.mat", "Rolled reed mat weave"), "Rolled reed mat weave", new Color(0.56f, 0.42f, 0.24f), "Fabric035", 0.10f, 0f, 0.70f);
            return p;
        }

        /// <summary>
        /// Lightweight architectural mesh combiner that maps real world-scaled UVs (per meter!) onto every
        /// timber beam, plank wall, clay-tile roof slope, floorboard, gable triangle, and fence rail so
        /// Wedding House PBR materials NEVER stretch smoothly like default Unity cubes!
        /// </summary>
        public sealed class WorldUvBoxBuilder
        {
            readonly List<Vector3> verts = new List<Vector3>(256);
            readonly List<Vector3> norms = new List<Vector3>(256);
            readonly List<Vector2> uvs = new List<Vector2>(256);
            readonly List<Color> cols = new List<Color>(256);
            readonly List<int> tris = new List<int>(384);

            public int VertexCount => verts.Count;

            void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud, Color col)
            {
                int i = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
                norms.Add(n); norms.Add(n); norms.Add(n); norms.Add(n);
                uvs.Add(ua); uvs.Add(ub); uvs.Add(uc); uvs.Add(ud);
                cols.Add(col); cols.Add(col); cols.Add(col); cols.Add(col);
                tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
                tris.Add(i); tris.Add(i + 2); tris.Add(i + 3);
            }

            public void AddBox(Vector3 center, Vector3 size, Vector3 eulerDeg = default, float uvScaleU = 0.62f, float uvScaleV = 0.62f, Color? tint = null)
            {
                Color col = tint ?? Color.white;
                Quaternion rot = Quaternion.Euler(eulerDeg);
                Vector3 hx = Vector3.right * (size.x * 0.5f);
                Vector3 hy = Vector3.up * (size.y * 0.5f);
                Vector3 hz = Vector3.forward * (size.z * 0.5f);

                Vector3 P(Vector3 local) => center + rot * local;
                Vector3 N(Vector3 localN) => (rot * localN).normalized;

                float uX = Mathf.Max(0.08f, size.x * uvScaleU);
                float uY = Mathf.Max(0.08f, size.y * uvScaleV);
                float uZ = Mathf.Max(0.08f, size.z * uvScaleU);
                float uZv = Mathf.Max(0.08f, size.z * uvScaleV);

                // Front (-Z)
                AddQuad(P(-hx - hy - hz), P(-hx + hy - hz), P(hx + hy - hz), P(hx - hy - hz), N(Vector3.back),
                    new Vector2(0, 0), new Vector2(0, uY), new Vector2(uX, uY), new Vector2(uX, 0), col);
                // Back (+Z)
                AddQuad(P(hx - hy + hz), P(hx + hy + hz), P(-hx + hy + hz), P(-hx - hy + hz), N(Vector3.forward),
                    new Vector2(0, 0), new Vector2(0, uY), new Vector2(uX, uY), new Vector2(uX, 0), col);
                // Left (-X)
                AddQuad(P(-hx - hy + hz), P(-hx + hy + hz), P(-hx + hy - hz), P(-hx - hy - hz), N(Vector3.left),
                    new Vector2(0, 0), new Vector2(0, uY), new Vector2(uZ, uY), new Vector2(uZ, 0), col);
                // Right (+X)
                AddQuad(P(hx - hy - hz), P(hx + hy - hz), P(hx + hy + hz), P(hx - hy + hz), N(Vector3.right),
                    new Vector2(0, 0), new Vector2(0, uY), new Vector2(uZ, uY), new Vector2(uZ, 0), col);
                // Top (+Y)
                AddQuad(P(-hx + hy - hz), P(-hx + hy + hz), P(hx + hy + hz), P(hx + hy - hz), N(Vector3.up),
                    new Vector2(0, 0), new Vector2(0, uZv), new Vector2(uX, uZv), new Vector2(uX, 0), col);
                // Bottom (-Y)
                AddQuad(P(-hx - hy + hz), P(-hx - hy - hz), P(hx - hy - hz), P(hx - hy + hz), N(Vector3.down),
                    new Vector2(0, 0), new Vector2(0, uZv), new Vector2(uX, uZv), new Vector2(uX, 0), col);
            }

            public void AddTriangularGable(Vector3 baseCenter, float baseWidth, float height, float thickness, float uvScale = 0.68f, Color? tint = null)
            {
                Color col = tint ?? Color.white;
                float hw = baseWidth * 0.5f;
                float hz = thickness * 0.5f;
                float uW = baseWidth * uvScale;
                float uH = height * uvScale;

                void AddTri(Vector3 a, Vector3 b, Vector3 c, Vector3 n, Vector2 ua, Vector2 ub, Vector2 uc)
                {
                    int i = verts.Count;
                    verts.Add(a); verts.Add(b); verts.Add(c);
                    norms.Add(n); norms.Add(n); norms.Add(n);
                    uvs.Add(ua); uvs.Add(ub); uvs.Add(uc);
                    cols.Add(col); cols.Add(col); cols.Add(col);
                    tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
                }

                Vector3 fl = baseCenter + new Vector3(-hw, 0f, -hz);
                Vector3 fr = baseCenter + new Vector3(hw, 0f, -hz);
                Vector3 ft = baseCenter + new Vector3(0f, height, -hz);
                Vector3 bl = baseCenter + new Vector3(-hw, 0f, hz);
                Vector3 br = baseCenter + new Vector3(hw, 0f, hz);
                Vector3 bt = baseCenter + new Vector3(0f, height, hz);

                // Front (-Z) & Back (+Z) horizontal plank UVs
                AddTri(fl, ft, fr, Vector3.back, new Vector2(0f, 0f), new Vector2(uW * 0.5f, uH), new Vector2(uW, 0f));
                AddTri(br, bt, bl, Vector3.forward, new Vector2(0f, 0f), new Vector2(uW * 0.5f, uH), new Vector2(uW, 0f));

                // Side slopes & underside edge
                float slopeLen = Mathf.Sqrt(hw * hw + height * height) * uvScale;
                Vector3 nL = new Vector3(-height, hw, 0f).normalized;
                Vector3 nR = new Vector3(height, hw, 0f).normalized;
                AddQuad(bl, bt, ft, fl, nL, Vector2.zero, new Vector2(0, slopeLen), new Vector2(thickness * uvScale, slopeLen), new Vector2(thickness * uvScale, 0), col);
                AddQuad(fr, ft, bt, br, nR, Vector2.zero, new Vector2(0, slopeLen), new Vector2(thickness * uvScale, slopeLen), new Vector2(thickness * uvScale, 0), col);
                AddQuad(fl, fr, br, bl, Vector3.down, Vector2.zero, new Vector2(uW, 0), new Vector2(uW, thickness * uvScale), new Vector2(0, thickness * uvScale), col);
            }

            public Mesh ToMesh(string meshName)
            {
                var mesh = new Mesh
                {
                    name = meshName,
                    indexFormat = verts.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16
                };
                mesh.SetVertices(verts);
                mesh.SetNormals(norms);
                mesh.SetUVs(0, uvs);
                mesh.SetColors(cols);
                mesh.SetTriangles(tris, 0);
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                return mesh;
            }
        }

        public static Material CreateTropicalBushMaterial()
        {
            var m = new Material(Shader.Find("ThatNight/ForestFoliage") ?? Shader.Find("Standard")) { name = "RealisticTropicalBush" };
            ConfigureCutoutFoliageMaterial(m, "RealisticTropicalBush_Color", "RealisticTropicalBush_Normal", new Color(0.96f, 1.00f, 0.92f, 1f), 0.042f, 0.36f);
            return m;
        }

        public static Material CreatePalmFrondMaterial()
        {
            var m = new Material(Shader.Find("ThatNight/ForestFoliage") ?? Shader.Find("Standard")) { name = "RealisticPalmFrond" };
            ConfigureCutoutFoliageMaterial(m, "RealisticPalmFrond_Color", "RealisticPalmFrond_Normal", new Color(0.96f, 1.00f, 0.90f, 1f), 0.068f, 0.35f);
            return m;
        }

        public static Material CreatePalmBarkMaterial()
        {
            var m = new Material(Shader.Find("Standard")) { name = "RealisticPalmBark", color = new Color(0.86f, 0.82f, 0.76f, 1f), enableInstancing = true };
            var c = LoadPbrTex("RealisticPalmBark_Color");
            var n = LoadPbrTex("RealisticPalmBark_Normal");
            if (c) m.SetTexture("_MainTex", c);
            if (n)
            {
                m.SetTexture("_BumpMap", n);
                m.SetFloat("_BumpScale", 2.25f);
                m.EnableKeyword("_NORMALMAP");
            }
            m.SetFloat("_Glossiness", 0.07f);
            m.SetFloat("_Metallic", 0f);
            return m;
        }

        public static Material CreateCliffRockMaterial()
        {
            var m = new Material(Shader.Find("Standard")) { name = "RealisticMossyBoulder", color = new Color(0.88f, 0.90f, 0.85f, 1f), enableInstancing = true };
            var c = LoadPbrTex("RealisticCliffRock_Color");
            var n = LoadPbrTex("RealisticCliffRock_Normal");
            if (c) { m.SetTexture("_MainTex", c); m.SetTextureScale("_MainTex", new Vector2(1.6f, 1.6f)); }
            if (n)
            {
                m.SetTexture("_BumpMap", n);
                m.SetTextureScale("_BumpMap", new Vector2(1.6f, 1.6f));
                m.SetFloat("_BumpScale", 1.75f);
                m.EnableKeyword("_NORMALMAP");
            }
            m.SetFloat("_Glossiness", 0.14f);
            m.SetFloat("_Metallic", 0f);
            return m;
        }

        /// <summary>
        /// Loads or builds the exact rough, deeply-furrowed Wedding tree bark material (ThatNight/ForestBark)
        /// so ALL hardwood trees across Aunt's House, Hill Road, Wedding, and Forest share the exact same
        /// gnarled realistic bark look (zero smooth tree bodies!).
        /// </summary>
        public static Material GetWeddingHardwoodBarkMaterial()
        {
#if UNITY_EDITOR
            var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/ChapterOne/Forest/Materials/Forest trunk bark.mat");
            if (asset)
            {
                asset.enableInstancing = true;
                return asset;
            }
#endif
            var sh = Shader.Find("ThatNight/ForestBark") ?? Shader.Find("Standard");
            var m = new Material(sh) { name = "WeddingRoughForestBark", enableInstancing = true };
            var barkC = LoadPbrTex("RealisticTreeBark_Color") ?? Resources.Load<Texture2D>("RemasterPBR/Wood066_Color");
            var barkN = LoadPbrTex("RealisticTreeBark_Normal") ?? Resources.Load<Texture2D>("RemasterPBR/Wood066_Normal");
            if (barkC) m.SetTexture("_MainTex", barkC);
            if (barkN) m.SetTexture("_BumpMap", barkN);
            if (m.HasProperty("_BumpScale")) m.SetFloat("_BumpScale", 2.25f);
            if (m.HasProperty("_MossAmount")) m.SetFloat("_MossAmount", 0.34f);
            if (m.HasProperty("_MossColor")) m.SetColor("_MossColor", new Color(0.14f, 0.22f, 0.11f, 1f));
            m.color = new Color(0.88f, 0.85f, 0.78f, 1f);
            return m;
        }

        // =========================================================================
        // 2. SINGLE SHARED SQUARE 3D WILD GRASS PATCH (20cm TO 40cm TALL, OPAQUE!)
        // =========================================================================

        public static Mesh BuildGrassTuftMesh()
        {
            // ONE single shared 1.50m x 1.50m SQUARE wild forest / natural environment grass patch optimized for 60 FPS!
            // 36 organic wild root-clusters (6x6 jittered) x 5-6 textured 3D blades (~192 blades = ~336 opaque tris —
            // 4x fewer GPU triangles per square meter than 957-tri tiles, while looking EVEN more organic & natural!):
            // - Taller arched 2-segment inner wild forest stems (3 tris) + wider splayed outer blades (1 tri)
            // - Strong internal natural height variation (12cm short tufts -> 28cm medium -> 52cm tall arching stalks)
            // - Every blade slices our 1K WildGrassBlade_Color/_Normal botanical photo texture (veins, speckles & ochre tips!)
            // - Soft irregular feathered perimeter -> ZERO hard square borders, ZERO '+' crosses, ZERO wind animation!
            // - 7x7 = 49 organic root clumps x 5 fuller blades (~441 opaque tris -> lush dense meadow at locked 60 FPS!)
            const int clumpGrid = 7;
            const float patchSpan = 1.52f;
            const float cellStep = patchSpan / clumpGrid;
            const float sink = -0.025f;

            var verts = new List<Vector3>(1050);
            var uvs = new List<Vector2>(1050);
            var cols = new List<Color>(1050);
            var tris = new List<int>(1500);

            var rng = new System.Random(202699);
            float Rnd(float lo, float hi) => lo + (hi - lo) * (float)rng.NextDouble();

            int bladeIdx = 0;
            for (int gz = 0; gz < clumpGrid; gz++)
            {
                for (int gx = 0; gx < clumpGrid; gx++)
                {
                    float clumpX = (gx + 0.5f) * cellStep - patchSpan * 0.5f + Rnd(-0.115f, 0.115f);
                    float clumpZ = (gz + 0.5f) * cellStep - patchSpan * 0.5f + Rnd(-0.115f, 0.115f);
                    float edgeNorm = Mathf.Max(Mathf.Abs(clumpX), Mathf.Abs(clumpZ)) / (patchSpan * 0.5f);

                    // Strong natural uneven clump heights inside every patch (short 12cm, medium 28cm, tall 52cm!)
                    float hRoll = (float)rng.NextDouble();
                    float clumpHMult = (hRoll < 0.28f) ? Rnd(0.46f, 0.74f) : ((hRoll < 0.70f) ? Rnd(0.80f, 1.16f) : Rnd(1.20f, 1.58f));
                    if (edgeNorm > 0.78f) clumpHMult *= Rnd(0.62f, 0.90f);
                    bool dryClump = (rng.NextDouble() < 0.22);
                    int bladesInClump = (edgeNorm > 0.82f) ? 4 : 5;
                    float clumpYawOff = Rnd(0f, 360f);

                    for (int k = 0; k < bladesInClump; k++)
                    {
                        bool innerTall = (k < 2);
                        float angDeg = clumpYawOff + k * (360f / bladesInClump) + Rnd(-26f, 26f);
                        float yaw = angDeg * Mathf.Deg2Rad;
                        Vector3 fwd = new Vector3(Mathf.Cos(yaw), 0f, Mathf.Sin(yaw));
                        Vector3 right = new Vector3(-fwd.z, 0f, fwd.x);

                        float rOff = innerTall ? Rnd(0.010f, 0.042f) : Rnd(0.025f, 0.080f);
                        float bx = clumpX + fwd.x * rOff;
                        float bz = clumpZ + fwd.z * rOff;

                        float visibleH = (innerTall ? Rnd(0.28f, 0.46f) : Rnd(0.16f, 0.32f)) * clumpHMult;
                        float totalH = visibleH - sink;
                        // Fuller realistic blade ribbons (3.6cm .. 6.2cm -> dense lush ground cover with only small soil peeks!)
                        float halfW = innerTall ? Rnd(0.018f, 0.026f) : Rnd(0.022f, 0.032f);

                        float u0 = ((bladeIdx * 0.137f) % 0.86f);
                        float u1 = u0 + 0.115f;
                        float vTop = (dryClump || (bladeIdx % 4 == 0)) ? Rnd(0.92f, 1.00f) : Rnd(0.68f, 0.88f);
                        bladeIdx++;

                        Color bTint = dryClump
                            ? new Color(Rnd(1.02f, 1.16f), Rnd(0.94f, 1.06f), Rnd(0.74f, 0.88f), 1f)
                            : new Color(Rnd(0.84f, 1.08f), Rnd(0.90f, 1.12f), Rnd(0.80f, 1.00f), 1f);
                        if (!innerTall) bTint *= 0.92f;
                        bTint.a = 1f;

                        Vector3 root = new Vector3(bx, sink, bz);
                        int b = verts.Count;

                        if (innerTall)
                        {
                            // Tall hero forest stalk: graceful 2-segment curved blade (5 verts, 3 tris)
                            float bendMid = visibleH * Rnd(0.10f, 0.22f);
                            float bendTip = visibleH * Rnd(0.28f, 0.54f);
                            float tipDroop = visibleH * Rnd(0.04f, 0.12f);
                            float twist = Rnd(-0.016f, 0.016f);
                            Vector3 mid = new Vector3(bx, sink + totalH * 0.56f, bz) + fwd * bendMid + right * (twist * 0.4f);
                            Vector3 tip = new Vector3(bx, Mathf.Max(0.08f, visibleH - tipDroop), bz) + fwd * bendTip + right * twist;

                            verts.Add(root - right * halfW);
                            verts.Add(root + right * halfW);
                            uvs.Add(new Vector2(u0, 0.02f));
                            uvs.Add(new Vector2(u1, 0.02f));
                            cols.Add(bTint); cols.Add(bTint);

                            float midW = halfW * 0.58f;
                            verts.Add(mid - right * midW);
                            verts.Add(mid + right * midW);
                            uvs.Add(new Vector2(u0, vTop * 0.54f));
                            uvs.Add(new Vector2(u1, vTop * 0.54f));
                            cols.Add(bTint); cols.Add(bTint);

                            verts.Add(tip);
                            uvs.Add(new Vector2((u0 + u1) * 0.5f, vTop));
                            cols.Add(bTint);

                            tris.Add(b + 0); tris.Add(b + 2); tris.Add(b + 3);
                            tris.Add(b + 0); tris.Add(b + 3); tris.Add(b + 1);
                            tris.Add(b + 2); tris.Add(b + 4); tris.Add(b + 3);
                        }
                        else
                        {
                            // Outer splayed wild undergrowth blade: ultra-fast 1-triangle pointed blade (3 verts, 1 tri!)
                            float bendTip = visibleH * Rnd(0.42f, 0.78f);
                            float tipDroop = visibleH * Rnd(0.06f, 0.16f);
                            Vector3 tip = new Vector3(bx, Mathf.Max(0.06f, visibleH - tipDroop), bz) + fwd * bendTip;

                            verts.Add(root - right * halfW);
                            verts.Add(root + right * halfW);
                            verts.Add(tip);
                            uvs.Add(new Vector2(u0, 0.02f));
                            uvs.Add(new Vector2(u1, 0.02f));
                            uvs.Add(new Vector2((u0 + u1) * 0.5f, vTop));
                            cols.Add(bTint); cols.Add(bTint); cols.Add(bTint);

                            tris.Add(b + 0); tris.Add(b + 2); tris.Add(b + 1);
                        }
                    }
                }
            }

            var mesh = new Mesh { name = "RealisticWildGrassPatch" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(cols);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        // =========================================================================
        // 3. REMODELED REALISTIC TROPICAL BUSH & FERN (REPLACES IMAGE 2 CARTOON!)
        // =========================================================================

        public static Mesh BuildTropicalBushMesh(bool lushFernStyle = false)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var cols = new List<Color>();
            var tris = new List<int>();

            var rng = new System.Random(lushFernStyle ? 88421 : 44913);
            float Next(float lo, float hi) => lo + (hi - lo) * (float)rng.NextDouble();

            // Multi-layered curved, cupped 3D botanical spray cards radiating outward from the root clump.
            // ZERO flat diamond triangles, ZERO rigid X-planes!
            int cardCount = lushFernStyle ? 7 : 6;
            for (int c = 0; c < cardCount; c++)
            {
                bool inner = c < 2;
                float yaw = (c * (360f / cardCount) + Next(-18f, 18f)) * Mathf.Deg2Rad;
                Vector3 outDir = new Vector3(Mathf.Cos(yaw), 0f, Mathf.Sin(yaw));
                Vector3 sideDir = new Vector3(-outDir.z, 0f, outDir.x);

                float w = (lushFernStyle ? Next(0.95f, 1.38f) : Next(1.15f, 1.55f)) * (inner ? 0.85f : 1.0f);
                float h = (lushFernStyle ? Next(0.75f, 1.15f) : Next(0.95f, 1.42f)) * (inner ? 1.08f : 0.94f);
                float lean = inner ? Next(0.10f, 0.24f) : Next(0.34f, 0.56f);
                float droop = inner ? Next(0.05f, 0.14f) : Next(0.18f, 0.34f);
                float cup = Next(0.09f, 0.17f);
                Vector3 rootPos = outDir * (inner ? 0.05f : Next(0.10f, 0.22f)) + Vector3.down * 0.06f;

                Color tint = new Color(Next(0.86f, 1.08f), Next(0.92f, 1.12f), Next(0.82f, 1.02f), 1f);
                if (inner) tint *= 0.84f;
                tint.a = 1f;

                int baseIdx = verts.Count;
                const int rows = 3; // 4 lengthwise rows
                const int segs = 2; // 3 widthwise columns (left, center spine, right -> natural cupped leaf spray!)
                for (int r = 0; r <= rows; r++)
                {
                    float v = r / (float)rows;
                    float archOut = lean * v * v * h;
                    float y = h * v - droop * Mathf.Pow(v, 2.3f) * h;
                    float rowW = w * Mathf.Lerp(0.76f, 1.08f, Mathf.Sin(v * Mathf.PI * 0.72f));
                    float ao = Mathf.Lerp(0.68f, 1.08f, v);
                    Color vc = new Color(tint.r * ao, tint.g * ao, tint.b * ao, 1f);

                    for (int s = 0; s <= segs; s++)
                    {
                        float u = s / (float)segs; // 0, 0.5, 1
                        float xOff = (u - 0.5f) * rowW;
                        // Cup edges slightly backward & downward for true 3D botanical silhouette
                        float edge = Mathf.Abs(u - 0.5f) * 2f;
                        float zCup = -edge * edge * cup * Mathf.Sin(v * Mathf.PI * 0.85f);
                        float yCup = -edge * edge * 0.06f * v;

                        Vector3 pos = rootPos + outDir * (archOut + zCup) + sideDir * xOff + Vector3.up * (y + yCup);
                        verts.Add(pos);
                        uvs.Add(new Vector2(u, v));
                        cols.Add(vc);
                    }
                }

                int stride = segs + 1;
                for (int r = 0; r < rows; r++)
                {
                    for (int s = 0; s < segs; s++)
                    {
                        int i00 = baseIdx + r * stride + s;
                        int i10 = baseIdx + (r + 1) * stride + s;
                        int i11 = i10 + 1;
                        int i01 = i00 + 1;
                        tris.Add(i00); tris.Add(i10); tris.Add(i11);
                        tris.Add(i00); tris.Add(i11); tris.Add(i01);
                    }
                }
            }

            var mesh = new Mesh { name = lushFernStyle ? "LushFernAndGrass" : "TropicalShrub" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(cols);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        // =========================================================================
        // 4. REMODELED REALISTIC CAMBODIAN PALM TREE (REPLACES IMAGE 5 STICK+PLANKS!)
        // =========================================================================

        public static Mesh BuildSugarPalmMesh()
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var cols = new List<Color>();
            var barkTris = new List<int>();
            var frondTris = new List<int>();

            const float totalH = 11.6f;
            const int trunkRings = 30;
            const int trunkSegs = 12;

            // Graceful natural tropical palm trunk spine with gentle S-curve lean (never a stiff straight pole!)
            Vector3 Spine(float u)
            {
                float y = Mathf.Lerp(-0.55f, totalH, u);
                float bendX = Mathf.Sin(u * 2.15f) * 0.62f + u * u * 0.82f;
                float bendZ = Mathf.Cos(u * 1.85f + 0.4f) * 0.34f - 0.31f + u * 0.24f;
                return new Vector3(bendX, y, bendZ);
            }

            // A. Submesh 0: Sculpted 3D Ringed Palm Trunk + Flared Root Base + Fibrous Crownshaft
            int trunkStart = verts.Count;
            int stride = trunkSegs + 1;
            for (int r = 0; r <= trunkRings; r++)
            {
                float u = r / (float)trunkRings;
                Vector3 c = Spine(u);
                Vector3 nextC = Spine(Mathf.Min(1f, u + 0.02f));
                Vector3 prevC = Spine(Mathf.Max(0f, u - 0.02f));
                Vector3 tangent = (nextC - prevC).normalized;
                Vector3 right = Vector3.Cross(Vector3.forward, tangent).normalized;
                if (right.sqrMagnitude < 0.01f) right = Vector3.right;
                Vector3 fwd = Vector3.Cross(tangent, right).normalized;

                // Root flare at bottom, slender organic taper upward, slight fibrous swell below crown
                float rootFlare = Mathf.Pow(1f - u, 4.2f) * 0.24f;
                float crownSwell = Mathf.Pow(Mathf.Clamp01((u - 0.88f) / 0.12f), 1.6f) * 0.065f;
                float baseR = Mathf.Lerp(0.245f, 0.135f, Mathf.Pow(u, 0.72f)) + rootFlare + crownSwell;

                // Real 3D sculpted horizontal leaf-scar rings along the trunk silhouette!
                float ringPhase = Mathf.Repeat(u * 24f, 1f);
                float ringRidge = (ringPhase < 0.24f ? (ringPhase / 0.24f) : (1f - (ringPhase - 0.24f) / 0.76f));
                float ringAmp = Mathf.Lerp(0.014f, 0.024f, u) * (u > 0.08f && u < 0.94f ? 1f : 0.35f);

                // Darker fibrous base & mossy lower rings -> weathered grey-brown mid -> dark fibrous crownshaft
                Color col = u < 0.15f
                    ? Color.Lerp(new Color(0.55f, 0.56f, 0.48f), new Color(0.84f, 0.82f, 0.78f), u / 0.15f)
                    : (u > 0.90f
                        ? Color.Lerp(new Color(0.84f, 0.82f, 0.78f), new Color(0.52f, 0.45f, 0.36f), (u - 0.90f) / 0.10f)
                        : new Color(0.86f, 0.84f, 0.80f));
                // Darken crevices between rings slightly in vertex AO
                float ringShade = Mathf.Lerp(0.86f, 1.06f, ringRidge);
                col = new Color(col.r * ringShade, col.g * ringShade, col.b * ringShade, 1f);

                for (int s = 0; s <= trunkSegs; s++)
                {
                    float a = (s % trunkSegs) * (Mathf.PI * 2f / trunkSegs);
                    // Organic irregular bark roughness & basal root flutes so it NEVER looks like a cylinder!
                    float rootFlute = Mathf.Sin(a * 6f + 0.5f) * 0.16f * Mathf.Pow(1f - u, 3.2f);
                    float gnarl = Mathf.Sin(a * 3f + u * 19f) * 0.045f + Mathf.Cos(a * 5f - u * 13f) * 0.032f;
                    float rad = baseR * (1f + rootFlute + gnarl) + ringRidge * ringAmp;

                    Vector3 p = c + (right * Mathf.Cos(a) + fwd * Mathf.Sin(a)) * rad;
                    verts.Add(p);
                    uvs.Add(new Vector2((s / (float)trunkSegs) * 2.0f, u * 8.5f));
                    cols.Add(col);
                }
            }

            for (int r = 0; r < trunkRings; r++)
            {
                for (int s = 0; s < trunkSegs; s++)
                {
                    int i00 = trunkStart + r * stride + s;
                    int i10 = trunkStart + (r + 1) * stride + s;
                    int i11 = i10 + 1;
                    int i01 = i00 + 1;
                    barkTris.Add(i00); barkTris.Add(i10); barkTris.Add(i11);
                    barkTris.Add(i00); barkTris.Add(i11); barkTris.Add(i01);
                }
            }

            // Crown heart cap + cluster of 8 sculpted palm fruits / coconuts tucked beneath the crown!
            Vector3 crownCenter = Spine(1f);
            void AddOvoid(Vector3 center, Vector3 radii, Color tint)
            {
                int v0 = verts.Count;
                const int lat = 5, lon = 7;
                for (int y = 0; y <= lat; y++)
                {
                    float v = y / (float)lat;
                    float phi = v * Mathf.PI;
                    for (int x = 0; x <= lon; x++)
                    {
                        float u = x / (float)lon;
                        float theta = u * Mathf.PI * 2f;
                        Vector3 d = new Vector3(Mathf.Sin(phi) * Mathf.Cos(theta), Mathf.Cos(phi), Mathf.Sin(phi) * Mathf.Sin(theta));
                        verts.Add(center + Vector3.Scale(d, radii));
                        uvs.Add(new Vector2(u, v));
                        cols.Add(tint);
                    }
                }
                int st = lon + 1;
                for (int y = 0; y < lat; y++)
                for (int x = 0; x < lon; x++)
                {
                    int a = v0 + y * st + x;
                    int b = v0 + (y + 1) * st + x;
                    barkTris.Add(a); barkTris.Add(b); barkTris.Add(b + 1);
                    barkTris.Add(a); barkTris.Add(b + 1); barkTris.Add(a + 1);
                }
            }

            AddOvoid(crownCenter + Vector3.up * 0.08f, new Vector3(0.24f, 0.28f, 0.24f), new Color(0.42f, 0.34f, 0.24f, 1f));
            for (int n = 0; n < 8; n++)
            {
                float a = n * (Mathf.PI * 2f / 8f) + (n % 2) * 0.22f;
                Vector3 np = crownCenter + new Vector3(Mathf.Cos(a) * 0.24f, -0.22f - (n % 2) * 0.11f, Mathf.Sin(a) * 0.24f);
                Color nutCol = n % 3 == 0 ? new Color(0.32f, 0.36f, 0.18f, 1f) : new Color(0.36f, 0.26f, 0.16f, 1f);
                AddOvoid(np, new Vector3(0.11f, 0.13f, 0.11f), nutCol);
            }

            // B. Submesh 1: 20 Graceful Arched V-Folded Feathery Palm Fronds (3 realistic tiers!)
            var rng = new System.Random(20065);
            float Rnd(float lo, float hi) => lo + (hi - lo) * (float)rng.NextDouble();

            void AddFrond(float yawDeg, float startPitchDeg, float droopDeg, float length, float maxWidth, float rollDeg, Color tint)
            {
                float yaw = yawDeg * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Cos(yaw), 0f, Mathf.Sin(yaw));
                Vector3 right = new Vector3(-dir.z, 0f, dir.x);
                Vector3 origin = crownCenter + dir * 0.10f + Vector3.up * Rnd(-0.08f, 0.16f);

                const int lenSteps = 7;
                const int widthSegs = 2; // Left wing, raised central rachis rib, right wing -> crisp 3D V-fold!
                int fBase = verts.Count;

                Vector3 curPos = origin;
                float pitch = startPitchDeg;
                float stepLen = length / lenSteps;
                float rollRad = rollDeg * Mathf.Deg2Rad;

                for (int i = 0; i <= lenSteps; i++)
                {
                    float t = i / (float)lenSteps;
                    if (i > 0)
                    {
                        // Progressive gravity droop along the frond arch
                        float segPitch = Mathf.Lerp(startPitchDeg, startPitchDeg - droopDeg, Mathf.Pow(t, 1.18f)) * Mathf.Deg2Rad;
                        Vector3 segDir = dir * Mathf.Cos(segPitch) + Vector3.up * Mathf.Sin(segPitch);
                        curPos += segDir * stepLen;
                        pitch = segPitch;
                    }
                    else
                    {
                        pitch = startPitchDeg * Mathf.Deg2Rad;
                    }

                    Vector3 fwd = (dir * Mathf.Cos(pitch) + Vector3.up * Mathf.Sin(pitch)).normalized;
                    Vector3 up = Vector3.Cross(right, fwd).normalized;
                    // Subtle natural wind roll along outer frond
                    float curRoll = rollRad * t;
                    Vector3 wingRight = (right * Mathf.Cos(curRoll) + up * Mathf.Sin(curRoll)).normalized;
                    Vector3 wingUp = Vector3.Cross(wingRight, fwd).normalized;

                    // Full lush frond width profile (matches RealisticPalmFrond_Color texture silhouette!)
                    float halfW = maxWidth * 0.5f * Mathf.Lerp(0.75f, 1.0f, Mathf.Sin(Mathf.Clamp01(t * 1.15f) * Mathf.PI * 0.82f));
                    float vDrop = halfW * 0.34f * Mathf.Sin(t * Mathf.PI * 0.90f); // 3D V-trough leaflet fold!
                    float shade = Mathf.Lerp(0.76f, 1.08f, t);
                    Color vc = new Color(tint.r * shade, tint.g * shade, tint.b * shade, 1f);

                    for (int s = 0; s <= widthSegs; s++)
                    {
                        float u = s / (float)widthSegs; // 0 = left edge, 0.5 = rachis center, 1 = right edge
                        float lat = (u - 0.5f) * 2f;
                        Vector3 pos = curPos + wingRight * (lat * halfW) - wingUp * (Mathf.Abs(lat) * vDrop);
                        verts.Add(pos);
                        uvs.Add(new Vector2(u, t));
                        cols.Add(vc);
                    }
                }

                int fStride = widthSegs + 1;
                for (int i = 0; i < lenSteps; i++)
                {
                    for (int s = 0; s < widthSegs; s++)
                    {
                        int i00 = fBase + i * fStride + s;
                        int i10 = fBase + (i + 1) * fStride + s;
                        int i11 = i10 + 1;
                        int i01 = i00 + 1;
                        frondTris.Add(i00); frondTris.Add(i10); frondTris.Add(i11);
                        frondTris.Add(i00); frondTris.Add(i11); frondTris.Add(i01);
                    }
                }
            }

            // Tier 1: 5 youthful upright-arching crown fronds
            for (int f = 0; f < 5; f++)
                AddFrond(f * 72f + Rnd(-14f, 14f), Rnd(54f, 68f), Rnd(58f, 76f), Rnd(2.45f, 3.05f), Rnd(1.35f, 1.65f), Rnd(-14f, 14f),
                    new Color(0.96f, 1.08f, 0.86f, 1f));

            // Tier 2: 9 primary wide-sweeping arched fronds
            for (int f = 0; f < 9; f++)
                AddFrond(f * 40f + 18f + Rnd(-10f, 10f), Rnd(22f, 38f), Rnd(68f, 92f), Rnd(3.15f, 3.85f), Rnd(1.55f, 1.92f), Rnd(-18f, 18f),
                    new Color(Rnd(0.88f, 1.04f), Rnd(0.96f, 1.08f), Rnd(0.82f, 0.96f), 1f));

            // Tier 3: 6 lower drooping mature fronds (2 gently sun-dried olive-tan for hyper-realistic detail!)
            for (int f = 0; f < 6; f++)
            {
                bool dry = (f == 1 || f == 4);
                Color col = dry ? new Color(0.96f, 0.82f, 0.50f, 1f) : new Color(0.80f, 0.88f, 0.72f, 1f);
                AddFrond(f * 60f + 32f + Rnd(-12f, 12f), Rnd(-4f, 10f), Rnd(54f, 78f), Rnd(2.90f, 3.55f), Rnd(1.48f, 1.82f), Rnd(-22f, 22f), col);
            }

            var mesh = new Mesh
            {
                name = "KhmerSugarPalm",
                indexFormat = verts.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16,
                subMeshCount = 2
            };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(cols);
            mesh.SetTriangles(barkTris, 0);
            mesh.SetTriangles(frondTris, 1);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        // =========================================================================
        // 5. SCULPTED WEATHERED BOULDER & CUT TREE STUMP (IMAGE 1 GROUND DETAILS)
        // =========================================================================

        public static Mesh BuildWeatheredBoulderMesh(int seed = 101)
        {
            const int rings = 10;
            const int segs = 14;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var cols = new List<Color>();
            var tris = new List<int>();

            float sx = seed * 1.73f, sz = seed * 2.41f;
            for (int r = 0; r <= rings; r++)
            {
                float v = r / (float)rings;
                float phi = v * Mathf.PI;
                for (int s = 0; s <= segs; s++)
                {
                    float u = s / (float)segs;
                    float theta = (s % segs) * (Mathf.PI * 2f / segs);
                    Vector3 dir = new Vector3(Mathf.Sin(phi) * Mathf.Cos(theta), Mathf.Cos(phi), Mathf.Sin(phi) * Mathf.Sin(theta));

                    // Sharp craggy fractured rock facets (NOT a smooth blob!)
                    float n1 = Mathf.PerlinNoise(dir.x * 1.6f + sx, dir.z * 1.6f + dir.y * 1.2f + sz);
                    float n2 = Mathf.PerlinNoise(dir.x * 3.8f - sz, dir.y * 3.4f + dir.z * 3.1f + sx);
                    float ridge = 1f - Mathf.Abs(n1 * 2f - 1f);
                    float disp = 0.76f + ridge * 0.34f + (n2 - 0.5f) * 0.22f;

                    Vector3 p = dir * disp;
                    // Flatten bottom slightly so rock sits heavily embedded in soil
                    if (p.y < -0.25f) p.y = Mathf.Lerp(p.y, -0.32f, 0.65f);
                    p.y *= 0.62f;

                    // Subtle moss green on upper facets, dark wet soil shadow near base
                    float moss = Mathf.Clamp01(dir.y * 1.1f - 0.15f) * n2;
                    float ao = Mathf.Lerp(0.58f, 1.04f, Mathf.Clamp01(dir.y * 0.55f + 0.52f));
                    Color col = Color.Lerp(new Color(ao, ao * 0.99f, ao * 0.96f, 1f), new Color(0.56f, 0.66f, 0.40f, 1f), moss * 0.55f);

                    verts.Add(p);
                    uvs.Add(new Vector2(u * 2f, v * 1.5f));
                    cols.Add(col);
                }
            }

            int stride = segs + 1;
            for (int r = 0; r < rings; r++)
            for (int s = 0; s < segs; s++)
            {
                int a = r * stride + s;
                int b = (r + 1) * stride + s;
                // Outward-facing winding (phi runs top->bottom, theta counter-clockwise)
                tris.Add(a); tris.Add(b + 1); tris.Add(b);
                tris.Add(a); tris.Add(a + 1); tris.Add(b + 1);
            }

            var mesh = new Mesh { name = "RealisticWeatheredBoulder" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(cols);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh BuildTreeStumpMesh()
        {
            const int rings = 8;
            const int segs = 12;
            const float h = 0.68f;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var cols = new List<Color>();
            var tris = new List<int>();

            int stride = segs + 1;
            for (int r = 0; r <= rings; r++)
            {
                float v = r / (float)rings;
                float y = Mathf.Lerp(-0.22f, h, v);
                float flare = Mathf.Pow(1f - v, 2.4f) * 0.24f;
                for (int s = 0; s <= segs; s++)
                {
                    float a = (s % segs) * (Mathf.PI * 2f / segs);
                    float flute = Mathf.Sin(a * 5f + 0.3f) * (0.04f + 0.16f * Mathf.Pow(1f - v, 1.8f))
                                + Mathf.Cos(a * 7f - v * 2.1f) * 0.025f;
                    float rad = (0.30f + flare) * (1f + flute);
                    float topJag = v > 0.92f ? (Mathf.Sin(a * 3f) * 0.045f + Mathf.Cos(a * 5f) * 0.025f) : 0f;
                    verts.Add(new Vector3(Mathf.Cos(a) * rad, y + topJag, Mathf.Sin(a) * rad));
                    uvs.Add(new Vector2((s / (float)segs) * 2f, v * 1.2f));
                    cols.Add(Color.Lerp(new Color(0.65f, 0.70f, 0.58f, 1f), new Color(0.92f, 0.88f, 0.80f, 1f), v));
                }
            }
            for (int r = 0; r < rings; r++)
            for (int s = 0; s < segs; s++)
            {
                int a = r * stride + s;
                int b = (r + 1) * stride + s;
                tris.Add(a); tris.Add(b); tris.Add(b + 1);
                tris.Add(a); tris.Add(b + 1); tris.Add(a + 1);
            }
            // Cut heartwood top cap
            int centerIdx = verts.Count;
            verts.Add(new Vector3(0f, h - 0.02f, 0f));
            uvs.Add(new Vector2(0.5f, 0.5f));
            cols.Add(new Color(0.96f, 0.86f, 0.68f, 1f));
            int topRingStart = rings * stride;
            for (int s = 0; s < segs; s++)
            {
                tris.Add(centerIdx);
                tris.Add(topRingStart + s + 1);
                tris.Add(topRingStart + s);
            }

            var mesh = new Mesh { name = "RealisticTreeStump" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(cols);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        // Clean sculpted triangular gable plank wall mesh (replaces stepped cartoon block gable on Aunt's House!)
        public static Mesh BuildTriangularGableMesh(float baseWidth, float height, float thickness)
        {
            float hw = baseWidth * 0.5f;
            float hz = thickness * 0.5f;
            var verts = new Vector3[]
            {
                // Front face (-Z)
                new(-hw, 0f, -hz), new(hw, 0f, -hz), new(0f, height, -hz),
                // Back face (+Z)
                new(hw, 0f, hz), new(-hw, 0f, hz), new(0f, height, hz),
                // Left slope edge
                new(-hw, 0f, hz), new(-hw, 0f, -hz), new(0f, height, -hz), new(0f, height, hz),
                // Right slope edge
                new(hw, 0f, -hz), new(hw, 0f, hz), new(0f, height, hz), new(0f, height, -hz),
                // Bottom face
                new(-hw, 0f, -hz), new(-hw, 0f, hz), new(hw, 0f, hz), new(hw, 0f, -hz)
            };
            var uvs = new Vector2[]
            {
                new(0f, 0f), new(3f, 0f), new(1.5f, 1.5f),
                new(0f, 0f), new(3f, 0f), new(1.5f, 1.5f),
                new(0f, 0f), new(0.2f, 0f), new(0.2f, 2f), new(0f, 2f),
                new(0f, 0f), new(0.2f, 0f), new(0.2f, 2f), new(0f, 2f),
                new(0f, 0f), new(0.2f, 0f), new(3f, 0.2f), new(3f, 0f)
            };
            var tris = new int[]
            {
                0, 2, 1,
                3, 5, 4,
                6, 9, 8, 6, 8, 7,
                10, 13, 12, 10, 12, 11,
                14, 17, 16, 14, 16, 15
            };
            var mesh = new Mesh { name = "KhmerTriangularGable" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        // Sculpted traditional Khmer earthenware rainwater jar (ពាងទឹក) — replaces smooth cartoon mushroom spheres!
        public static Mesh BuildKhmerWaterJarMesh()
        {
            // Authentic bulbous Cambodian clay water jar profile: (radius, height)
            Vector2[] profile =
            {
                new(0.24f, 0.00f), new(0.27f, 0.08f), new(0.35f, 0.24f),
                new(0.41f, 0.44f), new(0.40f, 0.62f), new(0.32f, 0.76f),
                new(0.25f, 0.84f), new(0.29f, 0.88f), new(0.27f, 0.91f),
                new(0.22f, 0.88f), new(0.20f, 0.78f), new(0.01f, 0.74f)
            };
            const int segs = 18;
            int stride = segs + 1;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            for (int r = 0; r < profile.Length; r++)
            {
                float rad = profile[r].x;
                float y = profile[r].y;
                float v = r / (float)(profile.Length - 1);
                for (int s = 0; s <= segs; s++)
                {
                    float a = (s % segs) * (Mathf.PI * 2f / segs);
                    // Subtle hand-thrown potter's irregularity
                    float irreg = 1f + Mathf.Sin(a * 3f + r * 0.7f) * 0.018f;
                    verts.Add(new Vector3(Mathf.Cos(a) * rad * irreg, y, Mathf.Sin(a) * rad * irreg));
                    uvs.Add(new Vector2((s / (float)segs) * 2f, v * 2f));
                }
            }
            for (int r = 0; r < profile.Length - 1; r++)
            for (int s = 0; s < segs; s++)
            {
                int a = r * stride + s;
                int b = (r + 1) * stride + s;
                tris.Add(a); tris.Add(b); tris.Add(b + 1);
                tris.Add(a); tris.Add(b + 1); tris.Add(a + 1);
            }
            var mesh = new Mesh { name = "KhmerEarthenwareWaterJar" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        // Crooked, rough weathered raw-wood sapling post for the scary abandoned rural Spirit Shrine!
        public static Mesh BuildGnarledLogPostMesh(float length, float baseRadius, int seed)
        {
            const int rings = 12;
            const int segs = 9;
            int stride = segs + 1;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            float sx = seed * 1.37f, sz = seed * 2.91f;

            for (int r = 0; r <= rings; r++)
            {
                float u = r / (float)rings;
                float y = u * length;
                float crookX = (Mathf.PerlinNoise(u * 2.2f + sx, sz) - 0.5f) * 0.075f * Mathf.Sin(u * Mathf.PI);
                float crookZ = (Mathf.PerlinNoise(sx, u * 2.2f + sz) - 0.5f) * 0.075f * Mathf.Sin(u * Mathf.PI);
                float rad = Mathf.Lerp(baseRadius * 1.12f, baseRadius * 0.82f, u);
                for (int s = 0; s <= segs; s++)
                {
                    float a = (s % segs) * (Mathf.PI * 2f / segs);
                    float knot = 1f + (Mathf.PerlinNoise(Mathf.Cos(a) * 1.8f + sx, u * 4.5f + sz) - 0.5f) * 0.24f;
                    verts.Add(new Vector3(crookX + Mathf.Cos(a) * rad * knot, y, crookZ + Mathf.Sin(a) * rad * knot));
                    uvs.Add(new Vector2((s / (float)segs) * 1.5f, u * 3.5f));
                }
            }
            for (int r = 0; r < rings; r++)
            for (int s = 0; s < segs; s++)
            {
                int a = r * stride + s;
                int b = (r + 1) * stride + s;
                tris.Add(a); tris.Add(b); tris.Add(b + 1);
                tris.Add(a); tris.Add(b + 1); tris.Add(a + 1);
            }
            var mesh = new Mesh { name = "GnarledShrineLogPost" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        // =========================================================================
        // 6. AUNT'S HOUSE SCULPTED TERRAIN & ORGANIC RURAL DIRT ROAD (REPLACES IMAGE 4 & FLAT CUBES!)
        // =========================================================================

        public static float AuntRoadCenterZ(float x)
        {
            // Keep immediate gate arrival corridor (x in [-28, +10]) straight along z = -5.05 so the car cutscene
            // drives smoothly along the exact wheel tracks, then meander gently & naturally east and west!
            float straightBlend = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Mathf.Abs(x + 8f) - 18f) / 28f));
            float meander = (Mathf.Sin(x * 0.036f + 0.4f) * 1.45f + Mathf.Cos(x * 0.019f) * 0.85f) * straightBlend;
            return -5.05f + meander;
        }

        public static bool IsInsideAuntBuildingOrRoad(float x, float z, float extraMargin = 0f)
        {
            // Aunt's stilt house footprint & front stairs
            if (x > -4.6f - extraMargin && x < 7.0f + extraMargin && z > 4.2f - extraMargin && z < 17.6f + extraMargin)
                return true;
            // Gate bridge & entrance path
            if (x > -2.5f - extraMargin && x < 2.8f + extraMargin && z > -5.5f && z < 6.5f)
                return true;
            // East-west rural dirt road lane
            float rcz = AuntRoadCenterZ(x);
            if (Mathf.Abs(z - rcz) < 3.15f + extraMargin)
                return true;
            // 4 Neighbor stilt houses (fixes Image 5 roof-clipping bug completely!)
            Vector2[] neighbors = { new(-21f, 12f), new(24f, 14f), new(-13f, -25f), new(20f, -24f) };
            for (int i = 0; i < neighbors.Length; i++)
            {
                if (Vector2.Distance(new Vector2(x, z), neighbors[i]) < 7.6f + extraMargin)
                    return true;
            }
            return false;
        }

        static float Smooth01(float edge0, float edge1, float x) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(edge0, edge1, x));

        static float Fbm2(float x, float z)
        {
            float v = 0f;
            v += Mathf.PerlinNoise(x, z) * 0.55f;
            v += Mathf.PerlinNoise(x * 2.17f + 13.4f, z * 2.17f + 7.8f) * 0.30f;
            v += Mathf.PerlinNoise(x * 4.53f + 29.1f, z * 4.53f + 19.6f) * 0.15f;
            return v;
        }

        public static float SampleAuntTerrainHeight(float x, float z)
        {
            float rcz = AuntRoadCenterZ(x);
            float dzRoad = z - rcz;
            float absDz = Mathf.Abs(dzRoad);

            // Subtle realistic twin wheel-track depressions & gentle center crown on the dirt road
            float roadY = 0f;
            if (absDz < 3.6f)
            {
                float crown = Mathf.Exp(-dzRoad * dzRoad * 0.65f) * 0.032f;
                float rutN = Mathf.Exp(-Mathf.Pow(dzRoad - 0.85f, 2f) * 3.8f) * 0.045f;
                float rutS = Mathf.Exp(-Mathf.Pow(dzRoad + 0.85f, 2f) * 3.8f) * 0.045f;
                float micro = (Mathf.PerlinNoise(x * 0.55f + 5f, z * 0.55f + 3f) - 0.5f) * 0.025f;
                roadY = crown - rutN - rutS + micro;
            }

            // Organic recessed drainage swale along north side of road (smoothly bridged at Aunt's driveway x in [-2.2, +2.5])
            float ditchCenter = rcz + 3.25f;
            float dDitch = z - ditchCenter;
            float bridgeClear = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Mathf.Abs(x - 0.15f) - 1.95f) / 1.45f));
            float ditchDip = -Mathf.Exp(-dDitch * dDitch * 1.45f) * 0.24f * bridgeClear;

            // Keep Aunt's house, gate courtyard, walking path & 4 neighbor house pads flat at Y=0
            float yardDist = Mathf.Max(
                Mathf.Max(0f, Mathf.Abs(x - 0.8f) - 11.5f),
                Mathf.Max(0f, Mathf.Abs(z - 8.5f) - 9.8f));
            float flatMask = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(yardDist / 9.5f));
            float roadFlat = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((absDz - 4.0f) / 4.5f));

            Vector2[] neighbors = { new(-21f, 12f), new(24f, 14f), new(-13f, -25f), new(20f, -24f) };
            for (int i = 0; i < neighbors.Length; i++)
            {
                float nd = Vector2.Distance(new Vector2(x, z), neighbors[i]);
                flatMask *= Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((nd - 6.8f) / 5.5f));
            }

            // Natural gentle countryside undulation outside the compound & road
            float roll = (Fbm2(x * 0.028f + 11.2f, z * 0.028f + 4.7f) - 0.46f) * 1.55f
                       + (Mathf.PerlinNoise(x * 0.11f + 3.3f, z * 0.11f + 9.1f) - 0.5f) * 0.26f;

            // Gentle rise toward surrounding foothills beyond r=46m (smoothly stays level along east-west road pass!)
            float rFromCenter = Mathf.Sqrt(x * x + (z + 5f) * (z + 5f));
            float roadPassOpen = Smooth01(6.5f, 22.0f, absDz);
            float hillToe = Mathf.Pow(Mathf.Clamp01((rFromCenter - 48f) / 30f), 1.6f) * 1.8f * roadPassOpen;

            return roadY + ditchDip + (roll * flatMask * roadFlat) + hillToe;
        }

        public static Mesh BuildAuntTerrainAndRoadMesh(
            Vector3 worldOrigin,
            out List<Vector3> grassWorldPos,
            out List<Vector3> grassRotScale,
            out List<Vector3> boulderLocalPos,
            out List<Vector3> boulderRotScale,
            out List<Vector3> stumpLocalPos,
            out List<Vector3> stumpRotScale)
        {
            const int nx = 148;
            const int nz = 148;
            const float halfSpan = 132f;

            // Non-uniform coordinate curve: concentrates high mesh detail (~0.55m) right across
            // the dirt road, drainage ditch, fence & Aunt's yard, stretching smoothly out to ±132m!
            float MapCoord(float t, float focusCenter)
            {
                // t in [-1, 1] -> warped non-linear spacing
                float s = Mathf.Sign(t);
                float a = Mathf.Abs(t);
                float curved = (a * 0.34f + a * a * a * 0.66f) * halfSpan;
                return focusCenter + s * curved;
            }

            int vCount = (nx + 1) * (nz + 1);
            var verts = new Vector3[vCount];
            var uvs = new Vector2[vCount];
            var cols = new Color[vCount];

            for (int iz = 0; iz <= nz; iz++)
            {
                float tz = (iz / (float)nz) * 2f - 1f;
                float z = MapCoord(tz, 1.5f);
                for (int ix = 0; ix <= nx; ix++)
                {
                    float tx = (ix / (float)nx) * 2f - 1f;
                    float x = MapCoord(tx, 0f);
                    float y = SampleAuntTerrainHeight(x, z);

                    int idx = iz * (nx + 1) + ix;
                    verts[idx] = new Vector3(x, y, z);
                    uvs[idx] = new Vector2(x * 0.1f, z * 0.1f);

                    // Compute rich organic vertex-color splatting (R=AO, G=Grass vs Soil, B=Damp, A=Wear)
                    float rcz = AuntRoadCenterZ(x);
                    float dzRoad = z - rcz;
                    float absDz = Mathf.Abs(dzRoad);

                    float edgeNoise = (Fbm2(x * 0.24f + 4.1f, z * 0.24f + 8.3f) - 0.5f) * 1.45f
                                    + (Mathf.PerlinNoise(x * 0.85f, z * 0.85f) - 0.5f) * 0.45f;

                    // 1. Distinct 5.4m-wide rural Cambodian dirt road with rich gritty soil, twin depressed wheel tracks,
                    //    and irregular organic ragged dirt-to-grass shoulders (ZERO hard lines, ZERO green washout!)
                    float roadHalfW = 2.75f + edgeNoise * 0.55f;
                    float roadGrass = Smooth01(roadHalfW - 0.35f, roadHalfW + 1.55f, absDz);
                    // Only very faint sparse gravel/weeds down the exact center crown between tire tracks
                    float centerBerm = Mathf.Exp(-dzRoad * dzRoad * 4.2f) * Mathf.Clamp01((Fbm2(x * 0.45f + 1.7f, z * 0.45f) - 0.56f) * 1.3f);
                    // Twin compacted wheel ruts at dz ≈ ±0.92m -> pure dark earthy compacted laterite dirt!
                    float rutFactor = Mathf.Max(
                        Mathf.Exp(-Mathf.Pow(dzRoad - 0.92f, 2f) * 3.2f),
                        Mathf.Exp(-Mathf.Pow(dzRoad + 0.92f, 2f) * 3.2f));
                    roadGrass = Mathf.Clamp01(Mathf.Max(roadGrass, centerBerm * 0.16f) * (1f - rutFactor * 0.98f));

                    // 2. Organic worn earthy homestead yard & footpath from gate -> front stairs -> under stilts (ZERO red box!)
                    float yardRad = Mathf.Sqrt(Mathf.Pow((x - 0.8f) / 8.8f, 2f) + Mathf.Pow((z - 10.6f) / 7.2f, 2f));
                    float pathRad = Mathf.Sqrt(Mathf.Pow((x - 0.2f) / 2.2f, 2f) + Mathf.Pow((z - 2.6f) / 5.4f, 2f));
                    float yardNoise = (Fbm2(x * 0.18f + 17.2f, z * 0.18f + 3.9f) - 0.5f) * 0.46f;
                    float yardSoilMask = Mathf.Min(
                        Smooth01(0.62f, 1.28f, yardRad + yardNoise),
                        Smooth01(0.55f, 1.25f, pathRad + yardNoise * 0.7f));

                    // Also subtle worn dirt pads under the 4 neighbor stilt houses
                    Vector2[] neighbors = { new(-21f, 12f), new(24f, 14f), new(-13f, -25f), new(20f, -24f) };
                    for (int n = 0; n < neighbors.Length; n++)
                    {
                        float nd = Vector2.Distance(new Vector2(x, z), neighbors[n]);
                        yardSoilMask = Mathf.Min(yardSoilMask, Smooth01(3.8f, 8.2f, nd + edgeNoise * 1.4f));
                    }

                    // 3. Natural patchy meadow soil pockets (Image 1 look: bold exposed earthy soil pockets between lush grass beds!)
                    float meadowPatch = Fbm2(x * 0.13f + 31.5f, z * 0.13f + 12.2f);
                    float baseGrass = Mathf.Lerp(0.18f, 1.0f, Smooth01(0.32f, 0.68f, meadowPatch));
                    float vegG = Mathf.Clamp01(baseGrass * roadGrass * yardSoilMask);

                    // 4. Dampness (recessed drainage swale + realistic damp wheel tracks)
                    float ditchDist = Mathf.Abs(z - (rcz + 3.55f));
                    float bridgeClear = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Mathf.Abs(x - 0.15f) - 1.95f) / 1.45f));
                    float dampB = Mathf.Clamp01(Mathf.Exp(-ditchDist * ditchDist * 1.9f) * 0.80f * bridgeClear + rutFactor * 0.34f);

                    // 5. AO shading (darken inside ditch, wheel ruts, under stilts)
                    float underHouse = (x > -3.6f && x < 5.8f && z > 8.2f && z < 16.0f) ? 0.74f : 1.0f;
                    float aoR = Mathf.Clamp01(underHouse * (1f - dampB * 0.18f) * (1f - rutFactor * 0.16f));

                    // 6. Gravel/worn laterite grit highlight across the entire dirt roadbed & yard paths
                    float wearA = Mathf.Clamp01((1f - roadGrass) * (0.55f + 0.35f * (1f - rutFactor)) + (1f - yardSoilMask) * 0.32f);

                    cols[idx] = new Color(aoR, vegG, dampB, wearA);
                }
            }

            var tris = new int[nx * nz * 6];
            int tIdx = 0;
            for (int iz = 0; iz < nz; iz++)
            for (int ix = 0; ix < nx; ix++)
            {
                int i00 = iz * (nx + 1) + ix;
                int i10 = i00 + 1;
                int i01 = i00 + (nx + 1);
                int i11 = i01 + 1;
                tris[tIdx++] = i00; tris[tIdx++] = i01; tris[tIdx++] = i11;
                tris[tIdx++] = i00; tris[tIdx++] = i11; tris[tIdx++] = i10;
            }

            var mesh = new Mesh
            {
                name = "AuntVillageRealisticTerrain",
                indexFormat = IndexFormat.UInt32
            };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(cols);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();

            // Scatter realistic 3D wild grass tufts, mossy boulders & cut tree stumps (Image 1 realism!)
            grassWorldPos = new List<Vector3>(2200);
            grassRotScale = new List<Vector3>(2200);
            boulderLocalPos = new List<Vector3>(32);
            boulderRotScale = new List<Vector3>(32);
            stumpLocalPos = new List<Vector3>(14);
            stumpRotScale = new List<Vector3>(14);

            var rng = new System.Random(20077);
            float NextR(float lo, float hi) => lo + (hi - lo) * (float)rng.NextDouble();

            // A. Lush natural uneven wild grass carpet (rich coverage with organic feathered brown-soil pockets!)
            //    Uses our ONE single shared wild grass asset with strong natural height variation everywhere:
            //    short 10-20cm wispy grass tapering into Aunt's dirt yard & paths, medium rolling tufts across
            //    the village, and bold 40-65cm tall overgrown wild grass waves across the surrounding hills!
            const float gSpan = 74f;
            const float gStep = 1.38f;
            for (float gx = -gSpan; gx <= gSpan; gx += gStep)
            for (float gz = -gSpan + 2f; gz <= gSpan + 2f; gz += gStep)
            {
                float x = gx + NextR(-0.32f, 0.32f);
                float z = gz + NextR(-0.32f, 0.32f);
                if (x * x + (z - 2f) * (z - 2f) > gSpan * gSpan) continue;

                float rcz = AuntRoadCenterZ(x);
                float absDz = Mathf.Abs(z - rcz);
                if (absDz < 2.80f) continue;
                if (absDz < 3.55f && rng.NextDouble() > 0.50) continue;
                // Keep gate bridge & central front footpath worn brown dirt
                if (Mathf.Abs(x - 0.15f) < 2.20f && z > -4.2f && z < 6.4f) continue;
                // Keep directly under Aunt's stilts & stair landing pure raw brown earth!
                if (x > -4.8f && x < 7.0f && z > 4.6f && z < 17.5f) continue;

                bool underNeighbor = false;
                Vector2[] neighbors = { new(-21f, 12f), new(24f, 14f), new(-13f, -25f), new(20f, -24f) };
                for (int n = 0; n < neighbors.Length; n++)
                    if (Vector2.Distance(new Vector2(x, z), neighbors[n]) < 5.4f) { underNeighbor = true; break; }
                if (underNeighbor) continue;

                // Smooth probabilistic organic density (rich coverage with small natural soil pockets & feathered edges!)
                float density = Fbm2(x * 0.085f + 31.5f, z * 0.085f + 12.2f);
                float yardDist = Vector2.Distance(new Vector2(x, z), new Vector2(0.8f, 10.6f));
                float lowEdge = yardDist < 10.0f ? 0.28f : 0.13f;
                float keepProb = Mathf.SmoothStep(0.10f, 0.98f, Mathf.InverseLerp(lowEdge, lowEdge + 0.25f, density));
                if (rng.NextDouble() > keepProb) continue;

                float y = SampleAuntTerrainHeight(x, z);
                // Dramatic natural uneven height waves: short near dirt yard/road -> rolling wild billows in countryside!
                float heightWave = Fbm2(x * 0.10f + 71.3f, z * 0.10f + 19.8f);
                float edgeTaper = Mathf.Lerp(0.42f, 1.12f, Mathf.InverseLerp(lowEdge, lowEdge + 0.34f, density));
                float distFromVillage = Mathf.Sqrt(x * x + (z - 4f) * (z - 4f));
                float wildFactor = Smooth01(8f, 32f, distFromVillage);
                float hMix = Mathf.Clamp01(heightWave * 0.65f + NextR(0f, 0.35f));
                float shaped = hMix * hMix * (3f - 2f * hMix);

                float sx = Mathf.Lerp(NextR(0.95f, 1.18f), NextR(1.06f, 1.36f), wildFactor);
                float sy = Mathf.Lerp(Mathf.Lerp(0.32f, 0.96f, shaped), Mathf.Lerp(0.42f, 1.74f, shaped), wildFactor) * edgeTaper;
                if (absDz < 4.6f) sy = Mathf.Min(sy, NextR(0.44f, 0.94f));
                float yaw = NextR(0f, 360f);
                grassWorldPos.Add(worldOrigin + new Vector3(x, y, z));
                grassRotScale.Add(new Vector3(yaw, sx, sy));
            }

            // Extra uneven wild grass tufts softly edging road shoulders & fence lines
            for (int i = 0; i < 180; i++)
            {
                float x = NextR(-42f, 42f);
                if (Mathf.Abs(x - 0.15f) < 2.40f) continue;
                float rcz = AuntRoadCenterZ(x);
                float z = (i % 3 == 0) ? (-0.72f + NextR(-0.60f, 0.65f)) : (rcz + (i % 2 == 0 ? 3.30f : -3.30f) + NextR(-0.50f, 0.50f));
                float y = SampleAuntTerrainHeight(x, z);
                grassWorldPos.Add(worldOrigin + new Vector3(x, y, z));
                grassRotScale.Add(new Vector3(NextR(0f, 360f), NextR(0.94f, 1.22f), NextR(0.40f, 1.24f)));
            }

            // B. Sculpted Mossy Weathered Boulders (Image 1 look!) along ditch banks, yard corners & meadow
            for (int i = 0; i < 34; i++)
            {
                float x = NextR(-38f, 38f);
                float z = NextR(-28f, 32f);
                if (IsInsideAuntBuildingOrRoad(x, z, 1.6f)) continue;
                if (Mathf.Abs(x - 0.5f) < 7.5f && z > -2f && z < 16f) continue;
                float y = SampleAuntTerrainHeight(x, z);
                float sXZ = NextR(0.55f, 1.65f);
                float sY = sXZ * NextR(0.55f, 0.92f);
                boulderLocalPos.Add(new Vector3(x, y + sY * 0.14f, z));
                boulderRotScale.Add(new Vector3(NextR(0f, 360f), sXZ, sY));
            }

            // C. Weathered Cut Tree Stumps (Image 1 look!) in grassy meadow clearings (never overlapping boulders!)
            for (int i = 0; i < 12; i++)
            {
                float x = NextR(-32f, 34f);
                float z = NextR(-22f, 26f);
                if (IsInsideAuntBuildingOrRoad(x, z, 2.2f)) continue;
                if (Mathf.Abs(x - 0.5f) < 8.5f && z > -3f && z < 16f) continue;
                bool hitsBoulder = false;
                for (int b = 0; b < boulderLocalPos.Count; b++)
                {
                    float bdx = boulderLocalPos[b].x - x, bdz = boulderLocalPos[b].z - z;
                    if (bdx * bdx + bdz * bdz < 2.6f * 2.6f) { hitsBoulder = true; break; }
                }
                if (hitsBoulder) continue;
                float y = SampleAuntTerrainHeight(x, z);
                stumpLocalPos.Add(new Vector3(x, y, z));
                stumpRotScale.Add(new Vector3(NextR(0f, 360f), NextR(0.80f, 1.35f), NextR(0.75f, 1.25f)));
            }

            return mesh;
        }

        // =========================================================================
        // 7. REMODELED ERODED MOUNTAIN RIDGE RING (REPLACES IMAGE 3 SMOOTH SPHERES!)
        // =========================================================================

        public static Mesh BuildMountainRidgeRingMesh(
            Vector3 worldOrigin,
            float innerRadius,
            float outerRadius,
            int radialSteps,
            int angularSteps,
            int seed,
            out List<Vector3> ridgeTreeWorldPos,
            out List<Vector3> ridgeTreeRotScale)
        {
            int vCount = (radialSteps + 1) * (angularSteps + 1);
            var verts = new Vector3[vCount];
            var uvs = new Vector2[vCount];
            var cols = new Color[vCount];

            float sx = seed * 0.37f, sz = seed * 0.71f;

            // Multi-octave ridged multifractal terrain: sharp craggy mountain ridges, eroded valleys & cliff steps!
            float RidgedNoise(float px, float pz)
            {
                float sum = 0f;
                float amp = 0.55f;
                float freq = 1f;
                float weight = 1f;
                for (int o = 0; o < 4; o++)
                {
                    float n = Mathf.PerlinNoise(px * freq + sx + o * 17.3f, pz * freq + sz + o * 31.7f);
                    float r = 1f - Mathf.Abs(n * 2f - 1f);
                    r = r * r * weight;
                    weight = Mathf.Clamp01(r * 1.8f);
                    sum += r * amp;
                    freq *= 2.15f;
                    amp *= 0.48f;
                }
                return sum;
            }

            float EvalRidgeHeight(float x, float z, float uRad)
            {
                // Wide, natural forested valley saddle along the east-west road (45m wide gentle opening — ZERO canyon slit!)
                float roadCut = Smooth01(12f, 56f, Mathf.Abs(z + 5.05f));
                float roadPass = Mathf.Lerp(0.06f, 1.0f, roadCut);

                // Gradual natural rolling forested mountain range rising over 180m (realistic 14°-26° foothills like Image 1!)
                float rise = Smooth01(0.0f, 0.68f, uRad);
                float fallBack = 1f - Smooth01(0.84f, 1.0f, uRad) * 0.30f;
                float envelope = Mathf.Pow(rise, 1.28f) * fallBack;

                float ridge = RidgedNoise(x * 0.0095f, z * 0.0095f);
                float crag = RidgedNoise(x * 0.024f + 9.2f, z * 0.024f - 4.1f);
                float broadWave = Mathf.PerlinNoise(x * 0.007f - 5.4f, z * 0.007f + 11.8f);
                float rawH = (14f + ridge * 34f + crag * 9.5f + broadWave * 12f) * envelope * roadPass;
                float toe = Smooth01(0f, 0.16f, uRad);
                return Mathf.Lerp(-0.6f, rawH, toe);
            }

            for (int r = 0; r <= radialSteps; r++)
            {
                float uRad = r / (float)radialSteps;
                float rad = Mathf.Lerp(innerRadius, outerRadius, uRad);
                for (int a = 0; a <= angularSteps; a++)
                {
                    float ang = (a % angularSteps) * (Mathf.PI * 2f / angularSteps);
                    float jitter = (Mathf.PerlinNoise(Mathf.Cos(ang) * 2.2f + 5f, Mathf.Sin(ang) * 2.2f + 8f) - 0.5f) * 20f;
                    float curR = rad + jitter * (1f - uRad * 0.35f);
                    float x = Mathf.Cos(ang) * curR;
                    float z = Mathf.Sin(ang) * curR - 5.2f;
                    float y = EvalRidgeHeight(x, z, uRad);

                    int idx = r * (angularSteps + 1) + a;
                    verts[idx] = new Vector3(x, y, z);
                    uvs[idx] = new Vector2(x * 0.03f, z * 0.03f);

                    // Lush forested hill earth + mossy green slopes + subtle weathered rock on highest crests
                    float vegG = Mathf.Clamp01(0.86f - Mathf.Clamp01((y - 26f) / 24f) * 0.38f);
                    float aoR = Mathf.Lerp(0.78f, 1.0f, Mathf.Clamp01(y / 20f));
                    float dampB = Mathf.Clamp01(1f - uRad * 2.2f) * 0.18f;
                    cols[idx] = new Color(aoR, vegG, dampB, 0.10f);
                }
            }

            var tris = new int[radialSteps * angularSteps * 6];
            int tIdx = 0;
            for (int r = 0; r < radialSteps; r++)
            for (int a = 0; a < angularSteps; a++)
            {
                int i00 = r * (angularSteps + 1) + a;
                int i10 = i00 + 1;
                int i01 = i00 + (angularSteps + 1);
                int i11 = i01 + 1;
                // Unity left-handed rule: (i10-i00)=+Z, (i01-i00)=+X -> (+Z)x(+X)=+Y (upward & inward-facing front slope!)
                tris[tIdx++] = i00; tris[tIdx++] = i10; tris[tIdx++] = i11;
                tris[tIdx++] = i00; tris[tIdx++] = i11; tris[tIdx++] = i01;
            }

            var mesh = new Mesh
            {
                name = "RealisticMountainRidgeRing",
                indexFormat = vCount > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16
            };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(cols);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();

            // Scatter 440 real sculpted forest trees across the rolling mountain slopes & ridge crests (Image 1 treeline!)
            ridgeTreeWorldPos = new List<Vector3>(460);
            ridgeTreeRotScale = new List<Vector3>(460);
            var rng = new System.Random(seed + 911);
            float NextR(float lo, float hi) => lo + (hi - lo) * (float)rng.NextDouble();

            for (int i = 0; i < 440; i++)
            {
                float ang = (i / 440f) * Mathf.PI * 2f + NextR(-0.018f, 0.018f);
                float uRad = NextR(0.12f, 0.78f);
                float rad = Mathf.Lerp(innerRadius, outerRadius, uRad);
                float jitter = (Mathf.PerlinNoise(Mathf.Cos(ang) * 2.2f + 5f, Mathf.Sin(ang) * 2.2f + 8f) - 0.5f) * 20f;
                float curR = rad + jitter * (1f - uRad * 0.35f);
                float x = Mathf.Cos(ang) * curR;
                float z = Mathf.Sin(ang) * curR - 5.2f;
                if (Mathf.Abs(z + 5.05f) < 8.5f) continue;

                float y = EvalRidgeHeight(x, z, uRad);
                if (y < 0.8f) continue;
                float scY = NextR(0.42f, 0.82f);
                float scXZ = scY * NextR(0.92f, 1.22f);
                ridgeTreeWorldPos.Add(worldOrigin + new Vector3(x, y - 0.85f, z));
                ridgeTreeRotScale.Add(new Vector3(NextR(0f, 360f), scXZ, scY));
            }

            return mesh;
        }

        /// <summary>
        /// Builds a sculpted realistic ridged hill backdrop strip for HighwayDrive (replaces smooth spheres in Road.cs!).
        /// </summary>
        public static Mesh BuildHighwayRidgeStripMesh(float width, float depth, float maxHeight, int segX, int segZ, int seed)
        {
            var verts = new Vector3[(segX + 1) * (segZ + 1)];
            var uvs = new Vector2[verts.Length];
            var cols = new Color[verts.Length];
            float sx = seed * 0.53f, sz = seed * 0.89f;

            for (int iz = 0; iz <= segZ; iz++)
            {
                float uz = iz / (float)segZ;
                float z = (uz - 0.5f) * depth;
                float envZ = Mathf.Sin(uz * Mathf.PI);
                for (int ix = 0; ix <= segX; ix++)
                {
                    float ux = ix / (float)segX;
                    float x = (ux - 0.5f) * width;
                    float n1 = 1f - Mathf.Abs(Mathf.PerlinNoise(x * 0.016f + sx, z * 0.018f + sz) * 2f - 1f);
                    float n2 = 1f - Mathf.Abs(Mathf.PerlinNoise(x * 0.042f - sz, z * 0.042f + sx) * 2f - 1f);
                    float h = (n1 * n1 * 0.72f + n2 * n2 * 0.28f) * maxHeight * envZ;
                    int idx = iz * (segX + 1) + ix;
                    verts[idx] = new Vector3(x, h - 1.2f, z);
                    uvs[idx] = new Vector2(x * 0.04f, z * 0.04f);
                    cols[idx] = new Color(0.85f, Mathf.Lerp(0.80f, 0.35f, h / Mathf.Max(1f, maxHeight)), 0.15f, 0.1f);
                }
            }

            var tris = new int[segX * segZ * 6];
            int ti = 0;
            for (int iz = 0; iz < segZ; iz++)
            for (int ix = 0; ix < segX; ix++)
            {
                int a = iz * (segX + 1) + ix;
                int b = a + 1;
                int c = a + (segX + 1);
                int d = c + 1;
                tris[ti++] = a; tris[ti++] = c; tris[ti++] = d;
                tris[ti++] = a; tris[ti++] = d; tris[ti++] = b;
            }

            var mesh = new Mesh { name = "RealisticHighwayRidge" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(cols);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
