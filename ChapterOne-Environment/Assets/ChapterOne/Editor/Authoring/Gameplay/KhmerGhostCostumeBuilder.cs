using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ThatNight.ChapterOne.Editor
{
    /// <summary>
    /// Builds authentic historical Khmer ghost attire matching the vintage Cambodian reference:
    /// - Smooth bare-skin Khmer body mesh &amp; texture (bare shoulders, arms, lower calves, bare feet)
    /// - Shadowed Chapter-1 head texture (face obscured in darkness)
    /// - Properly SKINNED strapless pleated dark charcoal chest wrap hugging the real torso
    /// - Properly SKINNED traditional Khmer Sampot Chong Kben (knotted waist, cascading center V-folds,
    ///   draped knee-to-mid-calf pantaloons tucked between legs, weathered earthy raw-silk tone)
    /// - Properly SKINNED multi-layered jet-black long hair with dense front veil concealing the face in Chapter 1
    /// </summary>
    static class KhmerGhostCostumeBuilder
    {
        const string MeshDir = "Assets/ChapterOne/Gameplay/Meshes/";
        const string MatDir = "Assets/ChapterOne/Gameplay/Materials/";
        const string TexDir = "Assets/ChapterOne/Gameplay/Textures/";

        static readonly string[] LegacyPartNames =
        {
            "Longvek Sampot Skirt", "Longvek Sbai Shawl", "Longvek Long Hair",
            "Khmer Chest Wrap", "Khmer Sampot Chong Kben", "Khmer Flowing Hair"
        };

        public static string BuildAndAttach(ShadowGhostWoman ghost)
        {
            Directory.CreateDirectory(MeshDir);
            Directory.CreateDirectory(MatDir);
            Directory.CreateDirectory(TexDir);

            var toDestroy = new List<GameObject>();
            foreach (var t in ghost.GetComponentsInChildren<Transform>(true))
            {
                if (!t) continue;
                for (int i = 0; i < LegacyPartNames.Length; i++)
                {
                    if (t.name == LegacyPartNames[i])
                    {
                        toDestroy.Add(t.gameObject);
                        break;
                    }
                }
            }
            foreach (var go in toDestroy) Object.DestroyImmediate(go);

            DeleteAssetIfExists(MeshDir + "LongvekSampot.asset");
            DeleteAssetIfExists(MeshDir + "LongvekSbai.asset");
            DeleteAssetIfExists(MeshDir + "LongvekLongHair.asset");
            DeleteAssetIfExists(MatDir + "LongvekSampot.mat");
            DeleteAssetIfExists(MatDir + "LongvekSbai.mat");
            DeleteAssetIfExists(MatDir + "LongvekHair.mat");

            ghost.CacheBones();

            Transform modelRoot = ghost.modelRoot ? ghost.modelRoot : ghost.transform;
            var baseSmr = FindBaseBodyRenderer(modelRoot);
            if (!baseSmr || !baseSmr.sharedMesh)
                return "NO_BASE_SMR";

            // Build smooth barefoot & sleeveless bare-arm copy of the base human mesh first
            var bareBodyMesh = BuildRefinedBareHumanMesh(baseSmr, modelRoot);
            baseSmr.sharedMesh = bareBodyMesh;

            // Capture refined rest-pose body vertices in modelRoot space (Y-up, Z-front)
            var bodyVertsRoot = CaptureBodyVertsInModelSpace(baseSmr, modelRoot);

            // Generate custom Khmer bare-skin body, shadowed Chapter-1 head, woven cloth & hair-strand textures
            var bodyTex = GenerateKhmerBareSkinBodyTexture(baseSmr, bodyVertsRoot);
            var headTex = GenerateKhmerShadowedHeadTexture();
            var chestTex = GenerateWovenClothTexture("GhostKhmerChestWrap_Color.png",
                new Color(0.28f, 0.28f, 0.31f), new Color(0.16f, 0.16f, 0.19f), horizontalPleats: true);
            var sampotTex = GenerateWovenClothTexture("GhostKhmerSampot_Color.png",
                new Color(0.62f, 0.54f, 0.48f), new Color(0.40f, 0.34f, 0.30f), horizontalPleats: false);
            var hairTex = GenerateHairStrandTexture("GhostKhmerHair_Color.png");

            // Apply Khmer bare-skin + shadowed-face PBR materials (no old shirt/jeans normal map!)
            var baseMats = BuildBaseHumanMaterials(bodyTex, headTex, hairTex);
            baseSmr.sharedMaterials = baseMats;
            baseSmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            baseSmr.receiveShadows = true;
            EditorUtility.SetDirty(baseSmr);

            var fabricNorm = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ChapterOne/Textures/Fabric035/Fabric035_1K-JPG_NormalGL.jpg");
            var chestMat = BuildClothMaterial("GhostKhmerChestWrap.mat", chestTex, fabricNorm,
                new Color(0.84f, 0.85f, 0.90f, 1f), 0.14f, 0.55f, new Vector2(4f, 3f));
            var sampotMat = BuildClothMaterial("GhostKhmerSampot.mat", sampotTex, fabricNorm,
                new Color(0.88f, 0.83f, 0.78f, 1f), 0.12f, 0.60f, new Vector2(4f, 4f));
            var hairMat = BuildHairMaterial("GhostKhmerHair.mat", hairTex);

            var bones = baseSmr.bones;
            var boneIndexMap = new Dictionary<string, int>();
            for (int i = 0; i < bones.Length; i++)
                if (bones[i] && !boneIndexMap.ContainsKey(bones[i].name))
                    boneIndexMap[bones[i].name] = i;

            BuildSkinnedChestWrap(modelRoot, bones, boneIndexMap, bodyVertsRoot, chestMat);
            BuildSkinnedSampotChongKben(modelRoot, bones, boneIndexMap, bodyVertsRoot, sampotMat);
            BuildSkinnedFlowingHair(modelRoot, bones, boneIndexMap, hairMat);

            AssetDatabase.SaveAssets();
            return "khmerSkinnedParts=3 (ChestWrap, SampotChongKben, FaceVeilHair) + refinedBareBody";
        }

        static SkinnedMeshRenderer FindBaseBodyRenderer(Transform modelRoot)
        {
            foreach (var smr in modelRoot.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (smr && smr.sharedMesh && smr.bones != null && smr.bones.Length >= 40)
                    return smr;
            }
            return modelRoot.GetComponentInChildren<SkinnedMeshRenderer>(true);
        }

        static Vector3[] CaptureBodyVertsInModelSpace(SkinnedMeshRenderer smr, Transform modelRoot)
        {
            var mesh = smr.sharedMesh;
            var verts = mesh.vertices;
            var result = new Vector3[verts.Length];
            for (int i = 0; i < verts.Length; i++)
                result[i] = modelRoot.InverseTransformPoint(smr.transform.TransformPoint(verts[i]));
            return result;
        }

        /// <summary>
        /// Clones the original FBX mesh and smoothly reshapes rolled shirt-sleeve cuffs on the upper arms,
        /// loose trouser-cuff bulk on the lower shins/ankles, and shoe heels into natural bare human limbs and bare feet.
        /// </summary>
        static Mesh BuildRefinedBareHumanMesh(SkinnedMeshRenderer smr, Transform modelRoot)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ChapterOne/Characters/Mother/Female_Adult_01.fbx");
            var srcMesh = prefab ? prefab.GetComponentInChildren<SkinnedMeshRenderer>(true)?.sharedMesh : smr.sharedMesh;
            if (!srcMesh) srcMesh = smr.sharedMesh;

            var mesh = Object.Instantiate(srcMesh);
            mesh.name = "GhostKhmerHumanBody";

            var verts = mesh.vertices;
            var mToSmr = smr.transform.worldToLocalMatrix * modelRoot.localToWorldMatrix;
            var smrToM = modelRoot.worldToLocalMatrix * smr.transform.localToWorldMatrix;

            // Known rest-pose limb bone segments in modelRoot space
            Vector3 lShoulder = new(-0.17f, 1.38f, -0.06f), lElbow = new(-0.36f, 1.21f, -0.06f);
            Vector3 rShoulder = new(0.17f, 1.38f, -0.06f), rElbow = new(0.36f, 1.21f, -0.06f);
            Vector3 lKnee = new(-0.10f, 0.50f, -0.03f), lAnkle = new(-0.12f, 0.10f, -0.06f);
            Vector3 rKnee = new(0.10f, 0.50f, -0.03f), rAnkle = new(0.12f, 0.10f, -0.06f);

            for (int i = 0; i < verts.Length; i++)
            {
                Vector3 p = smrToM.MultiplyPoint3x4(verts[i]);
                bool modified = false;

                // 1. Remove rolled short-sleeve cuff bump along upper arms -> smooth slender bare human upper arms
                if (p.y > 1.06f && p.y < 1.46f && Mathf.Abs(p.x) > 0.175f && Mathf.Abs(p.x) < 0.40f)
                {
                    bool isLeft = p.x < 0f;
                    Vector3 a = isLeft ? lShoulder : rShoulder;
                    Vector3 b = isLeft ? lElbow : rElbow;
                    Vector3 ab = b - a;
                    float segT = Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude);
                    Vector3 axisPt = a + ab * segT;
                    Vector3 radial = p - axisPt;
                    float r = radial.magnitude;
                    float maxArmR = Mathf.Lerp(0.043f, 0.032f, segT);
                    if (r > maxArmR && r > 1e-4f)
                    {
                        float blend = Mathf.SmoothStep(0.04f, 0.18f, segT) * Mathf.SmoothStep(1.0f, 0.88f, segT);
                        float targetR = Mathf.Lerp(r, maxArmR, blend * 0.96f);
                        p = axisPt + radial * (targetR / r);
                        modified = true;
                    }
                }

                // 1b. Gently flatten front shirt-placket/collar ridge on bare upper chest (y=1.26..1.42)
                if (p.y > 1.255f && p.y < 1.43f && Mathf.Abs(p.x) < 0.12f && p.z > 0.055f)
                {
                    // Smooth out protruding button placket into clean smooth collarbone/upper chest skin
                    float chestLimitZ = Mathf.Lerp(0.115f, 0.088f, Mathf.InverseLerp(1.255f, 1.43f, p.y));
                    if (p.z > chestLimitZ)
                    {
                        p.z = Mathf.Lerp(p.z, chestLimitZ, 0.85f);
                        modified = true;
                    }
                }

                // 2. Slim baggy jeans lower-leg bulk (y = 0.085..0.38m) -> slender bare human lower calves & ankles
                if (p.y >= 0.075f && p.y <= 0.39f && Mathf.Abs(p.x) < 0.28f)
                {
                    bool isLeft = p.x < 0f;
                    Vector3 a = isLeft ? lKnee : rKnee;
                    Vector3 b = isLeft ? lAnkle : rAnkle;
                    Vector3 ab = b - a;
                    float segT = Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude);
                    Vector3 axisPt = a + ab * segT;
                    Vector3 radial = new Vector3(p.x - axisPt.x, 0f, p.z - axisPt.z);
                    float r = radial.magnitude;
                    // Natural anatomical calf -> ankle taper
                    float maxShinR = Mathf.Lerp(0.056f, 0.036f, segT);
                    if (r > maxShinR && r > 1e-4f)
                    {
                        float targetR = Mathf.Lerp(r, maxShinR, 0.88f);
                        p.x = axisPt.x + radial.x * (targetR / r);
                        p.z = axisPt.z + radial.z * (targetR / r);
                        modified = true;
                    }
                }

                // 3. Flatten shoe heel into barefoot sole resting cleanly on Y = 0
                if (p.y < 0.085f)
                {
                    float u = Mathf.Clamp01(1f - p.y / 0.085f);
                    if (p.z < -0.025f && p.y < 0.06f)
                    {
                        float heelPull = Mathf.InverseLerp(-0.025f, -0.095f, p.z);
                        p.z = Mathf.Lerp(p.z, -0.068f, heelPull * 0.45f);
                    }
                    p.y = Mathf.Max(0.002f, p.y * Mathf.Lerp(1f, 0.82f, u * 0.55f));
                    modified = true;
                }

                if (modified)
                    verts[i] = mToSmr.MultiplyPoint3x4(p);
            }

            mesh.vertices = verts;
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return SaveMesh(mesh, "GhostKhmerHumanBody.asset");
        }

        // =========================================================================
        // 1. CUSTOM BARE-SKIN KHMER BODY & SHADOWED CHAPTER-1 HEAD TEXTURES
        // =========================================================================

        static Texture2D GenerateKhmerBareSkinBodyTexture(SkinnedMeshRenderer smr, Vector3[] vertsRoot)
        {
            const int size = 1024;
            var pixels = new Color[size * size];

            Color baseSkin = new Color(0.54f, 0.46f, 0.40f, 1f);
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = baseSkin;

            var mesh = smr.sharedMesh;
            var uvs = mesh.uv;
            var tris = mesh.GetTriangles(0);

            for (int t = 0; t < tris.Length; t += 3)
            {
                int i0 = tris[t], i1 = tris[t + 1], i2 = tris[t + 2];
                Vector2 uv0 = uvs[i0], uv1 = uvs[i1], uv2 = uvs[i2];
                Vector3 p0 = vertsRoot[i0], p1 = vertsRoot[i1], p2 = vertsRoot[i2];

                int minX = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(uv0.x, Mathf.Min(uv1.x, uv2.x)) * size) - 2, 0, size - 1);
                int maxX = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(uv0.x, Mathf.Max(uv1.x, uv2.x)) * size) + 2, 0, size - 1);
                int minY = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(uv0.y, Mathf.Min(uv1.y, uv2.y)) * size) - 2, 0, size - 1);
                int maxY = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(uv0.y, Mathf.Max(uv1.y, uv2.y)) * size) + 2, 0, size - 1);

                Vector2 a = uv0 * size, b = uv1 * size, c = uv2 * size;
                float denom = (b.y - c.y) * (a.x - c.x) + (c.x - b.x) * (a.y - c.y);
                if (Mathf.Abs(denom) < 1e-5f) continue;
                float invDenom = 1f / denom;

                for (int py = minY; py <= maxY; py++)
                {
                    for (int px = minX; px <= maxX; px++)
                    {
                        float w0 = ((b.y - c.y) * (px - c.x) + (c.x - b.x) * (py - c.y)) * invDenom;
                        float w1 = ((c.y - a.y) * (px - c.x) + (a.x - c.x) * (py - c.y)) * invDenom;
                        float w2 = 1f - w0 - w1;
                        if (w0 < -0.15f || w1 < -0.15f || w2 < -0.15f) continue;

                        Vector3 p = p0 * Mathf.Clamp01(w0) + p1 * Mathf.Clamp01(w1) + p2 * Mathf.Clamp01(w2);
                        pixels[py * size + px] = EvalBodyColor(p);
                    }
                }
            }

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            tex.SetPixels(pixels);
            tex.Apply();
            return SaveTextureAsset(tex, "GhostKhmerBody_Color.png", isNormal: false);
        }

        static Color EvalBodyColor(Vector3 p)
        {
            float n1 = Mathf.PerlinNoise(p.x * 16f + 4.2f, p.y * 16f + p.z * 11f);
            float n2 = Mathf.PerlinNoise(p.x * 42f - 1.7f, p.y * 42f + 2.9f);
            float grain = (n1 - 0.5f) * 0.05f + (n2 - 0.5f) * 0.025f;

            // Natural weathered Khmer olive skin tone under cool moonlight
            Color skin = new Color(
                0.54f + grain,
                0.46f + grain * 0.92f,
                0.40f + grain * 0.85f,
                1f);

            // Subtle anatomical shading at collarbone hollow, elbows, knees, and earthy dirt near bare feet
            float collarbone = 1f - 0.12f * Mathf.Exp(-Mathf.Pow((p.y - 1.37f) / 0.035f, 2f)) * Mathf.Exp(-Mathf.Pow(p.x / 0.08f, 2f));
            float footDust = Mathf.InverseLerp(0.22f, 0.0f, p.y);
            skin *= collarbone;
            skin = Color.Lerp(skin, new Color(0.30f, 0.26f, 0.22f, 1f), footDust * 0.45f);

            bool isArm = Mathf.Abs(p.x) > 0.165f && p.y > 0.72f;
            bool isTorsoChestWrap = !isArm && p.y >= 0.92f && p.y <= 1.255f;
            bool isUnderSampot = !isArm && p.y >= 0.36f && p.y < 0.92f;

            if (isTorsoChestWrap)
                return new Color(0.18f + grain * 0.3f, 0.18f + grain * 0.3f, 0.20f + grain * 0.3f, 1f);
            if (isUnderSampot)
                return new Color(0.34f + grain * 0.3f, 0.29f + grain * 0.3f, 0.26f + grain * 0.3f, 1f);
            return skin;
        }

        static Texture2D GenerateKhmerShadowedHeadTexture()
        {
            var src = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ChapterOne/Characters/Mother/f001_head_color.tga");
            const int size = 1024;
            var copy = ReadTextureCopy(src, size, size);
            var px = copy.GetPixels();

            for (int y = 0; y < size; y++)
            {
                float v = y / (float)(size - 1);
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)(size - 1);
                    Color c = px[y * size + x];

                    bool isTopHair = v > 0.77f || (v > 0.63f && (u < 0.24f || u > 0.76f));
                    bool isBottomHairIsland = v < 0.32f && u > 0.45f;

                    if (isTopHair || isBottomHairIsland)
                    {
                        float strand = 0.025f + c.grayscale * 0.045f;
                        px[y * size + x] = new Color(strand * 0.85f, strand * 0.90f, strand, 1f);
                        continue;
                    }

                    Color khmerSkin = new Color(c.r * 0.64f, c.g * 0.60f, c.b * 0.56f, 1f);

                    // CHAPTER 1 RULE: Keep front face obscured in deep shadow behind her front hair veil
                    float dx = (u - 0.50f) / 0.23f;
                    float dy = (v - 0.61f) / 0.20f;
                    float faceDist = Mathf.Sqrt(dx * dx + dy * dy);
                    float faceShadow = Mathf.SmoothStep(1.18f, 0.32f, faceDist);
                    Color obscured = new Color(0.045f, 0.048f, 0.056f, 1f);
                    px[y * size + x] = Color.Lerp(khmerSkin, obscured, faceShadow * 0.95f);
                }
            }

            copy.SetPixels(px);
            copy.Apply();
            return SaveTextureAsset(copy, "GhostKhmerHead_Color.png", isNormal: false);
        }

        static Texture2D GenerateWovenClothTexture(string fileName, Color lightTone, Color darkTone, bool horizontalPleats)
        {
            const int size = 512;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            var px = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                float v = y / (float)size;
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float warp = Mathf.Sin(u * Mathf.PI * 190f) * 0.5f + 0.5f;
                    float weft = Mathf.Sin(v * Mathf.PI * 170f) * 0.5f + 0.5f;
                    float weave = (warp * 0.5f + weft * 0.5f) * 0.11f;

                    float foldFreq = horizontalPleats ? v * 9f : u * 11f;
                    float folds = Mathf.Sin(foldFreq * Mathf.PI * 2f + Mathf.PerlinNoise(u * 4.5f, v * 4.5f) * 1.8f) * 0.5f + 0.5f;
                    float stain = Mathf.PerlinNoise(u * 4f + 3.1f, v * 4f + 1.7f);
                    float hemWeather = Mathf.SmoothStep(0.72f, 1.0f, v) * 0.26f;

                    float mix = Mathf.Clamp01(0.40f + folds * 0.32f + weave - stain * 0.20f - hemWeather);
                    px[y * size + x] = Color.Lerp(darkTone, lightTone, mix);
                }
            }

            tex.SetPixels(px);
            tex.Apply();
            return SaveTextureAsset(tex, fileName, isNormal: false);
        }

        static Texture2D GenerateHairStrandTexture(string fileName)
        {
            const int size = 512;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            var px = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                // Unity Texture2D y=0 is bottom (UV v=0 -> scalp root), y=size-1 is top (UV v=1 -> hanging tips)
                float v = y / (float)(size - 1);
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)(size - 1);
                    float fine = Mathf.PerlinNoise(u * 110f, v * 5f);
                    float clump = Mathf.PerlinNoise(u * 20f + 3.7f, v * 2.2f);
                    float tipNoise = Mathf.PerlinNoise(u * 14f + 9.2f, 1.3f);

                    // Smooth tapered irregular strand tips on bottom 30% (v approaching 1.0)
                    float tipCutoff = 0.72f + tipNoise * 0.26f;
                    float alpha = 1f;
                    if (v > tipCutoff - 0.10f)
                        alpha = Mathf.Clamp01((tipCutoff - v) / 0.10f);
                    float sideFade = Mathf.Clamp01(Mathf.Min(u, 1f - u) / 0.14f);
                    alpha *= Mathf.Clamp01(sideFade * (0.72f + clump * 0.55f));
                    if (v < 0.22f) alpha = Mathf.Max(alpha, Mathf.Lerp(1f, alpha, v / 0.22f));

                    float shade = 0.022f + fine * 0.036f + clump * 0.020f;
                    px[y * size + x] = new Color(shade * 0.85f, shade * 0.90f, shade * 1.05f, alpha);
                }
            }

            tex.SetPixels(px);
            tex.Apply();
            return SaveTextureAsset(tex, fileName, isNormal: false);
        }

        static Texture2D ReadTextureCopy(Texture2D src, int w, int h)
        {
            var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32);
            if (src) Graphics.Blit(src, rt);
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var copy = new Texture2D(w, h, TextureFormat.RGBA32, false);
            copy.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            copy.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            return copy;
        }

        static Texture2D SaveTextureAsset(Texture2D tex, string fileName, bool isNormal)
        {
            string path = TexDir + fileName;
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            if (AssetImporter.GetAtPath(path) is TextureImporter ti)
            {
                ti.textureType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                ti.alphaIsTransparency = fileName.Contains("Hair");
                ti.wrapMode = TextureWrapMode.Repeat;
                ti.mipmapEnabled = true;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // =========================================================================
        // 2. MATERIALS (CLEAN PBR — ZERO SHIRT NORMAL LINES, ZERO GLOWING CARDBOARD)
        // =========================================================================

        static Material[] BuildBaseHumanMaterials(Texture2D bodyTex, Texture2D headTex, Texture2D hairTex)
        {
            const string srcTexDir = "Assets/ChapterOne/Characters/Mother/";
            var headNorm = AssetDatabase.LoadAssetAtPath<Texture2D>(srcTexDir + "f001_head_normal.tga");
            var std = Shader.Find("Standard");

            var bodyMat = LoadOrCreateMat("GhostRealBody.mat", std);
            bodyMat.SetFloat("_Mode", 0f);
            bodyMat.DisableKeyword("_ALPHATEST_ON");
            bodyMat.DisableKeyword("_ALPHABLEND_ON");
            bodyMat.renderQueue = -1;
            bodyMat.SetTexture("_MainTex", bodyTex);
            // Clear old shirt/jeans normal map so bare shoulders, collarbone, arms & shins look smooth and natural!
            bodyMat.SetTexture("_BumpMap", null);
            bodyMat.DisableKeyword("_NORMALMAP");
            bodyMat.color = new Color(0.88f, 0.88f, 0.90f, 1f);
            bodyMat.SetFloat("_Glossiness", 0.22f);
            bodyMat.SetFloat("_Metallic", 0f);
            bodyMat.EnableKeyword("_EMISSION");
            bodyMat.SetColor("_EmissionColor", new Color(0.018f, 0.020f, 0.024f));
            EditorUtility.SetDirty(bodyMat);

            var headMat = LoadOrCreateMat("GhostRealHead.mat", std);
            headMat.SetFloat("_Mode", 0f);
            headMat.DisableKeyword("_ALPHATEST_ON");
            headMat.DisableKeyword("_ALPHABLEND_ON");
            headMat.renderQueue = -1;
            headMat.SetTexture("_MainTex", headTex);
            if (headNorm) { headMat.SetTexture("_BumpMap", headNorm); headMat.EnableKeyword("_NORMALMAP"); headMat.SetFloat("_BumpScale", 0.55f); }
            headMat.color = new Color(0.84f, 0.84f, 0.88f, 1f);
            headMat.SetFloat("_Glossiness", 0.14f);
            headMat.SetFloat("_Metallic", 0f);
            headMat.DisableKeyword("_EMISSION");
            headMat.SetColor("_EmissionColor", Color.black);
            EditorUtility.SetDirty(headMat);

            var baseHairMat = LoadOrCreateMat("GhostRealHair.mat", std);
            baseHairMat.SetFloat("_Mode", 1f);
            baseHairMat.EnableKeyword("_ALPHATEST_ON");
            baseHairMat.DisableKeyword("_ALPHABLEND_ON");
            baseHairMat.renderQueue = 2450;
            baseHairMat.SetTexture("_MainTex", hairTex);
            baseHairMat.color = new Color(0.04f, 0.045f, 0.055f, 1f);
            baseHairMat.SetFloat("_Cutoff", 0.45f);
            baseHairMat.SetFloat("_Glossiness", 0.10f);
            baseHairMat.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(baseHairMat);

            return new[] { bodyMat, headMat, baseHairMat };
        }

        static Material BuildClothMaterial(string fileName, Texture2D albedo, Texture2D normalMap, Color tint, float gloss, float bumpScale, Vector2 tiling)
        {
            var mat = LoadOrCreateMat(fileName, Shader.Find("Standard"));
            mat.SetFloat("_Mode", 0f);
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.DisableKeyword("_ALPHABLEND_ON");
            mat.renderQueue = -1;
            mat.SetTexture("_MainTex", albedo);
            mat.SetTextureScale("_MainTex", Vector2.one);
            if (normalMap)
            {
                mat.SetTexture("_BumpMap", normalMap);
                mat.SetTextureScale("_BumpMap", tiling);
                mat.EnableKeyword("_NORMALMAP");
                mat.SetFloat("_BumpScale", bumpScale);
            }
            mat.color = tint;
            mat.SetFloat("_Glossiness", gloss);
            mat.SetFloat("_Metallic", 0f);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", new Color(0.014f, 0.016f, 0.020f));
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Material BuildHairMaterial(string fileName, Texture2D hairTex)
        {
            var mat = LoadOrCreateMat(fileName, Shader.Find("Standard"));
            mat.SetFloat("_Mode", 1f);
            mat.EnableKeyword("_ALPHATEST_ON");
            mat.DisableKeyword("_ALPHABLEND_ON");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.renderQueue = 2450;
            mat.SetTexture("_MainTex", hairTex);
            mat.color = new Color(0.90f, 0.92f, 0.98f, 1f);
            mat.SetFloat("_Cutoff", 0.34f);
            mat.SetFloat("_Glossiness", 0.20f);
            mat.SetFloat("_Metallic", 0f);
            mat.DisableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", Color.black);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Material LoadOrCreateMat(string fileName, Shader shader)
        {
            string path = MatDir + fileName;
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
            if (shader && m.shader != shader) m.shader = shader;
            return m;
        }

        // =========================================================================
        // 3. BODY SURFACE SAMPLER
        // =========================================================================

        static float SampleBodyRadius(Vector3[] bodyVerts, float y, float angleRad, float centerX = 0f, float centerZ = 0f, float maxXExtent = 0.16f, float yBand = 0.045f)
        {
            float bestR = 0f;
            Vector2 dir = new(Mathf.Cos(angleRad), Mathf.Sin(angleRad));

            for (int i = 0; i < bodyVerts.Length; i++)
            {
                Vector3 v = bodyVerts[i];
                if (Mathf.Abs(v.y - y) > yBand) continue;
                if (Mathf.Abs(v.x - centerX) > maxXExtent) continue;

                Vector2 rel = new(v.x - centerX, v.z - centerZ);
                float r = rel.magnitude;
                if (r < 0.02f) continue;

                float align = Vector2.Dot(rel / r, dir);
                if (align > 0.90f && r > bestR)
                    bestR = r;
            }
            return bestR;
        }

        // =========================================================================
        // 4. SKINNED KHMER STRAPLESS CHEST WRAP (SNUG UNDER ARMPITS — MATCHING IMAGE 1)
        // =========================================================================

        static void BuildSkinnedChestWrap(
            Transform modelRoot,
            Transform[] bones,
            Dictionary<string, int> boneMap,
            Vector3[] bodyVerts,
            Material mat)
        {
            const int rows = 18, segs = 36;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            var weights = new List<BoneWeight>();

            int bPelvis = GetBone(boneMap, "Bip01 Pelvis");
            int bSpine = GetBone(boneMap, "Bip01 Spine");
            int bSpine1 = GetBone(boneMap, "Bip01 Spine1");
            int bSpine2 = GetBone(boneMap, "Bip01 Spine2");

            float[,] radGrid = new float[rows + 1, segs];
            for (int r = 0; r <= rows; r++)
            {
                float u = r / (float)rows;
                float y = Mathf.Lerp(1.268f, 0.928f, u);
                for (int s = 0; s < segs; s++)
                {
                    float a = s * (Mathf.PI * 2f / segs);
                    // Strictly exclude upper arms (maxXExtent = 0.148m) so there are ZERO wing corners under armpits!
                    float sampled = SampleBodyRadius(bodyVerts, y, a, 0f, -0.008f, maxXExtent: 0.148f, yBand: 0.045f);
                    float rxFallback = Mathf.Lerp(0.142f, 0.130f, u);
                    float rzFallback = Mathf.Lerp(0.122f, 0.108f, u);
                    float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                    float fallback = 1f / Mathf.Sqrt((ca * ca) / (rxFallback * rxFallback) + (sa * sa) / (rzFallback * rzFallback));
                    float rad = sampled > 0.06f ? Mathf.Min(sampled, fallback + 0.022f) : fallback;
                    radGrid[r, s] = rad;
                }
            }

            // Three smoothing passes for silky draped tube-wrap contour
            for (int pass = 0; pass < 3; pass++)
            {
                float[,] tmp = (float[,])radGrid.Clone();
                for (int r = 0; r <= rows; r++)
                    for (int s = 0; s < segs; s++)
                    {
                        int sp = (s + segs - 1) % segs, sn = (s + 1) % segs;
                        int rp = Mathf.Max(0, r - 1), rn = Mathf.Min(rows, r + 1);
                        tmp[r, s] = radGrid[r, s] * 0.40f + (radGrid[r, sp] + radGrid[r, sn]) * 0.20f + (radGrid[rp, s] + radGrid[rn, s]) * 0.10f;
                    }
                radGrid = tmp;
            }

            // Outer shell (clean single-sided outward winding) + rolled inward top hem lip so top edge looks like real thick cloth
            var gridPts = new Vector3[rows + 1, segs + 1];
            var gridW = new BoneWeight[rows + 1, segs + 1];
            for (int r = 0; r <= rows; r++)
            {
                float u = r / (float)rows;
                float yBase = Mathf.Lerp(1.268f, 0.928f, u);
                float gatherWave = Mathf.Sin(u * Mathf.PI * 7f) * 0.004f * Mathf.Sin(u * Mathf.PI);
                // Top hem gently curves snug against skin so no sharp lip sticks out
                float topTuck = r == 0 ? -0.005f : (r == 1 ? 0.002f : 0f);

                for (int s = 0; s <= segs; s++)
                {
                    int si = s % segs;
                    float a = si * (Mathf.PI * 2f / segs);
                    // Slightly lower under armpits/back, straight across front bust just like Image 1
                    float backSideDip = Mathf.Clamp01(-Mathf.Sin(a) * 0.5f + 0.5f) * 0.024f * (1f - u);
                    float y = yBase - backSideDip;

                    float fold = Mathf.Sin(a * 5f + u * 6f) * 0.003f + Mathf.Cos(a * 8f - u * 4f) * 0.0018f;
                    float rad = radGrid[r, si] + 0.012f + topTuck + gatherWave + fold;

                    gridPts[r, s] = new Vector3(Mathf.Cos(a) * rad, y, Mathf.Sin(a) * rad - 0.008f);
                    gridW[r, s] = ComputeSpineWeight(y, bPelvis, bSpine, bSpine1, bSpine2);
                }
            }

            AddCleanOuterGrid(verts, uvs, tris, weights, gridPts, gridW, rows, segs, uScale: 1f, vScale: 1f, flipWinding: false);
            CreateSkinnedPart("Khmer Chest Wrap", "GhostKhmerChestWrap.asset", modelRoot, bones, verts, uvs, tris, weights, mat);
        }

        // =========================================================================
        // 5. SKINNED KHMER SAMPOT CHONG KBEN (AUTHENTIC DRAPED PANTALOONS — IMAGE 1)
        // =========================================================================

        static void BuildSkinnedSampotChongKben(
            Transform modelRoot,
            Transform[] bones,
            Dictionary<string, int> boneMap,
            Vector3[] bodyVerts,
            Material mat)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            var weights = new List<BoneWeight>();

            int bPelvis = GetBone(boneMap, "Bip01 Pelvis");
            int bSpine = GetBone(boneMap, "Bip01 Spine");
            int bLThigh = GetBone(boneMap, "Bip01 L Thigh");
            int bRThigh = GetBone(boneMap, "Bip01 R Thigh");
            int bLCalf = GetBone(boneMap, "Bip01 L Calf");
            int bRCalf = GetBone(boneMap, "Bip01 R Calf");

            BuildWaistbandKnot(verts, uvs, tris, weights, bodyVerts, bPelvis, bSpine);
            BuildChongKbenLeg(verts, uvs, tris, weights, bodyVerts, isLeft: true, bPelvis, bLThigh, bLCalf);
            BuildChongKbenLeg(verts, uvs, tris, weights, bodyVerts, isLeft: false, bPelvis, bRThigh, bRCalf);
            BuildChongKbenCenterDrape(verts, uvs, tris, weights, bPelvis, bLThigh, bRThigh);

            CreateSkinnedPart("Khmer Sampot Chong Kben", "GhostKhmerSampot.asset", modelRoot, bones, verts, uvs, tris, weights, mat);
        }

        static void BuildWaistbandKnot(
            List<Vector3> verts, List<Vector2> uvs, List<int> tris, List<BoneWeight> weights,
            Vector3[] bodyVerts, int bPelvis, int bSpine)
        {
            const int rows = 7, segs = 32;
            var pts = new Vector3[rows + 1, segs + 1];
            var bw = new BoneWeight[rows + 1, segs + 1];

            for (int r = 0; r <= rows; r++)
            {
                float u = r / (float)rows;
                float y = Mathf.Lerp(0.955f, 0.890f, u);
                float bulge = Mathf.Sin(u * Mathf.PI) * 0.008f;

                for (int s = 0; s <= segs; s++)
                {
                    int si = s % segs;
                    float a = si * (Mathf.PI * 2f / segs);
                    float sampled = SampleBodyRadius(bodyVerts, y, a, 0f, -0.005f, maxXExtent: 0.18f, yBand: 0.05f);
                    float baseR = sampled > 0.08f ? sampled : 0.138f;

                    float frontFactor = Mathf.Pow(Mathf.Clamp01(Mathf.Sin(a)), 3f);
                    float knotBump = frontFactor * Mathf.Sin(u * Mathf.PI) * 0.018f;
                    float twist = Mathf.Sin(a * 12f + u * 4.5f) * 0.0028f;
                    float rad = baseR + 0.011f + bulge + knotBump + twist;

                    pts[r, s] = new Vector3(Mathf.Cos(a) * rad, y, Mathf.Sin(a) * rad - 0.005f);
                    float spineW = Mathf.Clamp01((y - 0.92f) / 0.08f) * 0.45f;
                    bw[r, s] = MakeWeight2(bPelvis, 1f - spineW, bSpine, spineW);
                }
            }
            AddCleanOuterGrid(verts, uvs, tris, weights, pts, bw, rows, segs, uScale: 2f, vScale: 0.35f, flipWinding: false);
        }

        static void BuildChongKbenLeg(
            List<Vector3> verts, List<Vector2> uvs, List<int> tris, List<BoneWeight> weights,
            Vector3[] bodyVerts, bool isLeft, int bPelvis, int bThigh, int bCalf)
        {
            const int rows = 18, segs = 28;
            float sideSign = isLeft ? -1f : 1f;
            var pts = new Vector3[rows + 1, segs + 1];
            var bw = new BoneWeight[rows + 1, segs + 1];

            for (int r = 0; r <= rows; r++)
            {
                float u = r / (float)rows;
                float y = Mathf.Lerp(0.932f, 0.355f, u);

                float cx = sideSign * Mathf.Lerp(0.088f, 0.106f, u);
                float cz = Mathf.Lerp(-0.005f, -0.026f, u);

                float balloonCurve = Mathf.Sin(Mathf.Pow(u, 0.78f) * Mathf.PI * 0.92f);
                float rxBase = Mathf.Lerp(0.118f, 0.080f, u) + balloonCurve * 0.046f;
                float rzBase = Mathf.Lerp(0.130f, 0.084f, u) + balloonCurve * 0.052f;

                if (u > 0.80f)
                {
                    float gather = Mathf.SmoothStep(0.80f, 1.0f, u);
                    rxBase = Mathf.Lerp(rxBase, 0.064f, gather * 0.68f);
                    rzBase = Mathf.Lerp(rzBase, 0.068f, gather * 0.68f);
                }

                for (int s = 0; s <= segs; s++)
                {
                    int si = s % segs;
                    float a = si * (Mathf.PI * 2f / segs);
                    float ca = Mathf.Cos(a);
                    float sa = Mathf.Sin(a);

                    float bodyR = SampleBodyRadius(bodyVerts, y, a, cx, cz, maxXExtent: 0.14f, yBand: 0.05f);
                    float pleatWave = 1f
                        + 0.070f * Mathf.Sin(a * 6f + sideSign * u * 3.5f) * Mathf.Sin(u * Mathf.PI * 0.95f)
                        + 0.036f * Mathf.Cos(a * 11f - u * 2.4f) * (0.3f + 0.7f * u);

                    float rx = Mathf.Max(rxBase * pleatWave, bodyR + 0.015f);
                    float rz = Mathf.Max(rzBase * pleatWave, bodyR + 0.015f);

                    float px = cx + ca * rx;
                    if (u < 0.35f)
                    {
                        float hipMerge = 1f - u / 0.35f;
                        if (sideSign * ca < 0f)
                            px = Mathf.Lerp(px, -sideSign * 0.022f, hipMerge * 0.52f);
                    }
                    else
                    {
                        if (isLeft && px > -0.008f) px = -0.008f;
                        if (!isLeft && px < 0.008f) px = 0.008f;
                    }

                    float innerSide = Mathf.Clamp01(-sideSign * ca);
                    float hemDip = innerSide * 0.026f * Mathf.SmoothStep(0.55f, 1.0f, u);

                    pts[r, s] = new Vector3(px, y - hemDip, cz + sa * rz);
                    bw[r, s] = ComputeLegWeight(y, bPelvis, bThigh, bCalf);
                }
            }

            // Outer draped surface + clean inward cuff lining (bottom 4 rows offset 3mm inward, separate vertices!)
            AddCleanOuterGrid(verts, uvs, tris, weights, pts, bw, rows, segs, uScale: 1.4f, vScale: 1.6f, flipWinding: false);
            AddSeparateOffsetBackGrid(verts, uvs, tris, weights, pts, bw, rows - 4, rows, segs, offsetDist: -0.003f, uScale: 1.4f, vScale: 1.6f);
        }

        static void BuildChongKbenCenterDrape(
            List<Vector3> verts, List<Vector2> uvs, List<int> tris, List<BoneWeight> weights,
            int bPelvis, int bLThigh, int bRThigh)
        {
            const int rows = 24, cols = 12;
            var pts = new Vector3[rows + 1, cols + 1];
            var bw = new BoneWeight[rows + 1, cols + 1];

            for (int r = 0; r <= rows; r++)
            {
                float t = r / (float)rows;
                float y, zCenter, halfWidth;

                if (t <= 0.50f)
                {
                    float u = t / 0.50f;
                    y = Mathf.Lerp(0.932f, 0.485f, Mathf.Pow(u, 0.85f));
                    zCenter = Mathf.Lerp(0.145f, 0.112f, u) + Mathf.Sin(u * Mathf.PI) * 0.020f;
                    halfWidth = Mathf.Lerp(0.122f, 0.070f, u);
                }
                else
                {
                    float u = (t - 0.50f) / 0.50f;
                    y = Mathf.Lerp(0.485f, 0.928f, Mathf.Pow(u, 1.08f));
                    zCenter = Mathf.Lerp(0.112f, -0.148f, Mathf.SmoothStep(0f, 1f, u));
                    halfWidth = Mathf.Lerp(0.066f, 0.096f, u);
                }

                for (int c = 0; c <= cols; c++)
                {
                    float cu = (c / (float)cols) * 2f - 1f;
                    float x = cu * halfWidth;

                    float frontScale = t <= 0.50f ? 1f : 0.45f;
                    float pleatZ = (Mathf.Cos(cu * Mathf.PI * 3.5f) * 0.015f + (1f - cu * cu) * 0.014f) * frontScale;
                    float archY = Mathf.Abs(cu) * 0.020f * Mathf.Sin(t * Mathf.PI);

                    float z = zCenter + (t <= 0.50f ? pleatZ : -pleatZ);
                    pts[r, c] = new Vector3(x, y + archY, z);

                    float thighInfluence = Mathf.Clamp01((0.88f - y) / 0.35f) * 0.65f;
                    float pelvisW = 1f - thighInfluence;
                    float leftRatio = Mathf.Clamp01(0.5f - cu * 0.45f);
                    bw[r, c] = MakeWeight3(bPelvis, pelvisW, bLThigh, thighInfluence * leftRatio, bRThigh, thighInfluence * (1f - leftRatio));
                }
            }

            // Clean thick cloth ribbon: front face + separate offset inner face (ZERO z-fighting!)
            AddCleanOuterGrid(verts, uvs, tris, weights, pts, bw, rows, cols, uScale: 1f, vScale: 2.2f, flipWinding: true);
            AddSeparateOffsetBackGrid(verts, uvs, tris, weights, pts, bw, 0, rows, cols, offsetDist: 0.003f, uScale: 1f, vScale: 2.2f, invertBack: true);
        }

        // =========================================================================
        // 6. SKINNED MULTI-LAYERED LONG DARK HAIR + CHAPTER-1 FACE-HIDING VEIL
        // =========================================================================

        static void BuildSkinnedFlowingHair(
            Transform modelRoot,
            Transform[] bones,
            Dictionary<string, int> boneMap,
            Material mat)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            var weights = new List<BoneWeight>();

            int bHead = GetBone(boneMap, "Bip01 Head");
            int bNeck = GetBone(boneMap, "Bip01 Neck");
            int bSpine2 = GetBone(boneMap, "Bip01 Spine2");

            Vector3 headCenter = new(0f, 1.612f, -0.024f);

            // A) Clean single-sided outward jet-black scalp crown cap
            const int capRows = 8, capSegs = 24;
            var capPts = new Vector3[capRows + 1, capSegs + 1];
            var capW = new BoneWeight[capRows + 1, capSegs + 1];
            for (int r = 0; r <= capRows; r++)
            {
                float u = r / (float)capRows;
                float phi = Mathf.Lerp(0.05f, Mathf.PI * 0.58f, u);
                for (int s = 0; s <= capSegs; s++)
                {
                    float a = (s % capSegs) * (Mathf.PI * 2f / capSegs);
                    capPts[r, s] = headCenter + new Vector3(
                        Mathf.Sin(phi) * Mathf.Cos(a) * 0.092f,
                        Mathf.Cos(phi) * 0.116f + 0.012f,
                        Mathf.Sin(phi) * Mathf.Sin(a) * 0.112f);
                    capW[r, s] = MakeWeight1(bHead);
                }
            }
            AddCleanOuterGrid(verts, uvs, tris, weights, capPts, capW, capRows, capSegs, uScale: 1f, vScale: 0.22f, flipWinding: false);

            // B) 32 clean layered long hair locks (front face-veil + side locks + long cascading back hair)
            //    Each lock uses SEPARATE front & back offset vertices -> silky smooth normals, zero black z-fighting!
            const int lockCount = 32;
            const int lockRows = 12, lockCols = 4;

            for (int l = 0; l < lockCount; l++)
            {
                float frac = l / (float)lockCount;
                float angle = frac * Mathf.PI * 2f;
                float sinA = Mathf.Sin(angle); // +1 = front face, -1 = back
                float cosA = Mathf.Cos(angle);

                float seed = Mathf.Sin(l * 12.9898f) * 43758.5453f;
                float rnd = seed - Mathf.Floor(seed);
                float seed2 = Mathf.Sin((l + 19) * 78.233f) * 19341.123f;
                float rnd2 = seed2 - Mathf.Floor(seed2);

                bool isFrontFace = sinA > 0.22f;
                bool isBack = sinA < -0.15f;

                float dropLen = isBack
                    ? Mathf.Lerp(0.48f, 0.64f, rnd)
                    : (isFrontFace ? Mathf.Lerp(0.31f, 0.42f, rnd) : Mathf.Lerp(0.40f, 0.52f, rnd));
                float halfW = isFrontFace ? Mathf.Lerp(0.028f, 0.040f, rnd2) : Mathf.Lerp(0.038f, 0.052f, rnd2);
                // Distinct radial layers prevent overlapping ribbons from z-fighting with each other
                float layerOffset = (l % 3) * 0.007f + 0.004f;

                var lPts = new Vector3[lockRows + 1, lockCols + 1];
                var lW = new BoneWeight[lockRows + 1, lockCols + 1];

                Vector3 tangent = new Vector3(-sinA, 0f, cosA).normalized;
                Vector3 outNorm = new Vector3(cosA, 0f, sinA).normalized;

                for (int r = 0; r <= lockRows; r++)
                {
                    float u = r / (float)lockRows;
                    float startY = headCenter.y + 0.118f - u * dropLen;
                    float radial = u < 0.24f
                        ? Mathf.Lerp(0.030f, 0.108f + layerOffset, Mathf.Sin((u / 0.24f) * Mathf.PI * 0.5f))
                        : Mathf.Lerp(0.108f + layerOffset, (isBack ? 0.168f : (isFrontFace ? 0.132f : 0.148f)) + layerOffset, (u - 0.24f) / 0.76f);

                    float zExtra = isFrontFace ? 0.026f * Mathf.SmoothStep(0.15f, 0.80f, u) : (isBack ? -0.036f * u : 0f);
                    float waveX = Mathf.Sin(u * 4.8f + l * 1.7f) * 0.008f * u;
                    float waveZ = Mathf.Cos(u * 3.9f + l * 2.3f) * 0.006f * u;

                    Vector3 center = new(
                        headCenter.x + cosA * radial * 0.92f + waveX,
                        startY,
                        headCenter.z + sinA * radial * 1.05f + zExtra + waveZ);

                    float widthAtU = halfW * Mathf.Lerp(0.75f, 1.06f, Mathf.Sin(u * Mathf.PI * 0.78f));

                    for (int c = 0; c <= lockCols; c++)
                    {
                        float cu = (c / (float)lockCols) * 2f - 1f;
                        lPts[r, c] = center + tangent * (cu * widthAtU) - outNorm * (cu * cu * 0.007f);
                        lW[r, c] = ComputeHairWeight(startY, isFrontFace, bHead, bNeck, bSpine2);
                    }
                }

                // Clean separate outer and inner surfaces offset by 1.8mm so hair never z-fights or turns blotchy!
                AddCleanOuterGrid(verts, uvs, tris, weights, lPts, lW, lockRows, lockCols, uScale: 1f, vScale: 1f, flipWinding: false);
                AddSeparateOffsetBackGrid(verts, uvs, tris, weights, lPts, lW, 0, lockRows, lockCols, offsetDist: -0.0018f, uScale: 1f, vScale: 1f);
            }

            CreateSkinnedPart("Khmer Flowing Hair", "GhostKhmerHair.asset", modelRoot, bones, verts, uvs, tris, weights, mat);
        }

        // =========================================================================
        // 7. CLEAN SEPARATE-SURFACE MESH BUILDERS (ZERO SHARED OPPOSITE TRIANGLES!)
        // =========================================================================

        static void AddCleanOuterGrid(
            List<Vector3> verts, List<Vector2> uvs, List<int> tris, List<BoneWeight> weights,
            Vector3[,] pts, BoneWeight[,] bw, int rows, int cols,
            float uScale, float vScale, bool flipWinding)
        {
            int baseIdx = verts.Count;
            for (int r = 0; r <= rows; r++)
            {
                float v = (r / (float)rows) * vScale;
                for (int c = 0; c <= cols; c++)
                {
                    float u = (c / (float)cols) * uScale;
                    verts.Add(pts[r, c]);
                    uvs.Add(new Vector2(u, v));
                    weights.Add(bw[r, c]);
                }
            }

            int stride = cols + 1;
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    int i00 = baseIdx + r * stride + c;
                    int i10 = i00 + stride;
                    int i11 = i10 + 1;
                    int i01 = i00 + 1;

                    if (!flipWinding)
                    {
                        tris.Add(i00); tris.Add(i01); tris.Add(i11);
                        tris.Add(i00); tris.Add(i11); tris.Add(i10);
                    }
                    else
                    {
                        tris.Add(i00); tris.Add(i11); tris.Add(i01);
                        tris.Add(i00); tris.Add(i10); tris.Add(i11);
                    }
                }
            }
        }

        /// <summary>
        /// Adds a completely separate back-facing surface offset smoothly along each vertex's estimated surface normal.
        /// Because vertices are NOT shared with the front surface, normals stay 100% smooth and z-fighting is impossible.
        /// </summary>
        static void AddSeparateOffsetBackGrid(
            List<Vector3> verts, List<Vector2> uvs, List<int> tris, List<BoneWeight> weights,
            Vector3[,] pts, BoneWeight[,] bw, int rowStart, int rowEnd, int cols,
            float offsetDist, float uScale, float vScale, bool invertBack = false)
        {
            int totalRows = pts.GetLength(0) - 1;
            int subRows = rowEnd - rowStart;
            int baseIdx = verts.Count;

            for (int r = rowStart; r <= rowEnd; r++)
            {
                int rp = Mathf.Max(0, r - 1), rn = Mathf.Min(totalRows, r + 1);
                float v = (r / (float)totalRows) * vScale;
                for (int c = 0; c <= cols; c++)
                {
                    int cp = Mathf.Max(0, c - 1), cn = Mathf.Min(cols, c + 1);
                    Vector3 dC = pts[r, cn] - pts[r, cp];
                    Vector3 dR = pts[rn, c] - pts[rp, c];
                    Vector3 nrm = Vector3.Cross(dC, dR);
                    nrm = nrm.sqrMagnitude > 1e-10f ? nrm.normalized : Vector3.forward;

                    verts.Add(pts[r, c] + nrm * offsetDist);
                    uvs.Add(new Vector2((c / (float)cols) * uScale, v));
                    weights.Add(bw[r, c]);
                }
            }

            int stride = cols + 1;
            for (int r = 0; r < subRows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    int i00 = baseIdx + r * stride + c;
                    int i10 = i00 + stride;
                    int i11 = i10 + 1;
                    int i01 = i00 + 1;

                    if (!invertBack)
                    {
                        tris.Add(i00); tris.Add(i11); tris.Add(i01);
                        tris.Add(i00); tris.Add(i10); tris.Add(i11);
                    }
                    else
                    {
                        tris.Add(i00); tris.Add(i01); tris.Add(i11);
                        tris.Add(i00); tris.Add(i11); tris.Add(i10);
                    }
                }
            }
        }

        // =========================================================================
        // 8. SKIN WEIGHTING & ASSET SAVING HELPERS
        // =========================================================================

        static int GetBone(Dictionary<string, int> map, string name) => map.TryGetValue(name, out int idx) ? idx : 0;

        static BoneWeight MakeWeight1(int b0) => new() { boneIndex0 = b0, weight0 = 1f };

        static BoneWeight MakeWeight2(int b0, float w0, int b1, float w1)
        {
            float sum = w0 + w1;
            if (sum <= 1e-5f) return MakeWeight1(b0);
            return new BoneWeight { boneIndex0 = b0, weight0 = w0 / sum, boneIndex1 = b1, weight1 = w1 / sum };
        }

        static BoneWeight MakeWeight3(int b0, float w0, int b1, float w1, int b2, float w2)
        {
            float sum = w0 + w1 + w2;
            if (sum <= 1e-5f) return MakeWeight1(b0);
            return new BoneWeight
            {
                boneIndex0 = b0, weight0 = w0 / sum,
                boneIndex1 = b1, weight1 = w1 / sum,
                boneIndex2 = b2, weight2 = w2 / sum
            };
        }

        static BoneWeight ComputeSpineWeight(float y, int pelvis, int spine, int spine1, int spine2)
        {
            if (y <= 0.96f) return MakeWeight2(pelvis, 0.72f, spine, 0.28f);
            if (y <= 1.08f)
            {
                float t = Mathf.InverseLerp(0.96f, 1.08f, y);
                return MakeWeight2(pelvis, (1f - t) * 0.5f, spine, 0.5f + t * 0.5f);
            }
            if (y <= 1.21f)
            {
                float t = Mathf.InverseLerp(1.08f, 1.21f, y);
                return MakeWeight2(spine, 1f - t, spine1, t);
            }
            float t2 = Mathf.InverseLerp(1.21f, 1.30f, y);
            return MakeWeight2(spine1, 1f - t2, spine2, t2);
        }

        static BoneWeight ComputeLegWeight(float y, int pelvis, int thigh, int calf)
        {
            if (y >= 0.84f)
            {
                float t = Mathf.InverseLerp(0.94f, 0.84f, y);
                return MakeWeight2(pelvis, 1f - t * 0.55f, thigh, t * 0.55f);
            }
            if (y >= 0.56f)
            {
                float pW = Mathf.InverseLerp(0.56f, 0.84f, y) * 0.25f;
                return MakeWeight2(thigh, 1f - pW, pelvis, pW);
            }
            float calfW = Mathf.InverseLerp(0.56f, 0.42f, y);
            return MakeWeight2(thigh, 1f - calfW, calf, calfW);
        }

        static BoneWeight ComputeHairWeight(float y, bool isFrontFace, int head, int neck, int spine2)
        {
            if (isFrontFace || y >= 1.48f) return MakeWeight1(head);
            if (y >= 1.36f)
            {
                float t = Mathf.InverseLerp(1.48f, 1.36f, y);
                return MakeWeight2(head, 1f - t * 0.35f, neck, t * 0.35f);
            }
            float s2 = Mathf.InverseLerp(1.36f, 1.12f, y) * 0.55f;
            return MakeWeight3(head, 0.45f * (1f - s2), neck, 0.55f * (1f - s2), spine2, s2);
        }

        static void CreateSkinnedPart(
            string goName,
            string meshFile,
            Transform modelRoot,
            Transform[] bones,
            List<Vector3> verts,
            List<Vector2> uvs,
            List<int> tris,
            List<BoneWeight> weights,
            Material mat)
        {
            var go = new GameObject(goName);
            go.transform.SetParent(modelRoot, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;

            var bindposes = new Matrix4x4[bones.Length];
            Matrix4x4 l2w = go.transform.localToWorldMatrix;
            for (int i = 0; i < bones.Length; i++)
                bindposes[i] = bones[i] ? (bones[i].worldToLocalMatrix * l2w) : Matrix4x4.identity;

            var mesh = new Mesh { name = Path.GetFileNameWithoutExtension(meshFile) };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.boneWeights = weights.ToArray();
            mesh.bindposes = bindposes;
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            mesh = SaveMesh(mesh, meshFile);

            var smr = go.AddComponent<SkinnedMeshRenderer>();
            smr.sharedMesh = mesh;
            smr.bones = bones;
            smr.rootBone = bones.Length > 0 ? bones[0] : modelRoot;
            smr.sharedMaterial = mat;
            smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            smr.receiveShadows = true;
            smr.updateWhenOffscreen = true;
            EditorUtility.SetDirty(smr);
        }

        static Mesh SaveMesh(Mesh m, string fileName)
        {
            string path = MeshDir + fileName;
            if (AssetDatabase.LoadAssetAtPath<Mesh>(path) != null)
                AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(m, path);
            EditorUtility.SetDirty(m);
            return m;
        }

        static void DeleteAssetIfExists(string path)
        {
            if (AssetDatabase.LoadAssetAtPath<Object>(path) != null)
                AssetDatabase.DeleteAsset(path);
        }
    }
}
