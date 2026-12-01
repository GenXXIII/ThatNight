using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ThatNight.ChapterOne.Editor
{
    /// <summary>
    /// Remodels MotherNPC into a realistic ~52-year-old 2006 rural Cambodian Mother on her daughter's wedding morning:
    /// - Mature warm Cambodian face (sun-kissed skin, subtle forehead/eye/smile age lines, soft natural lips)
    /// - Combed-back jet-black Khmer hair with subtle silver-grey temple streaks &amp; traditional low chignon bun
    ///   (removes the old Western ponytail while keeping natural eyelashes; zero helmet cap over forehead)
    /// - Clean, tailored champagne-ivory Khmer Av Pak brocade silk blouse with smooth 3/4 sleeves &amp; gold trim
    /// - Properly SKINNED royal burgundy &amp; gold Khmer Sampot Hol silk skirt weighted tightly to thighs &amp; calves
    ///   so it drapes smoothly over her lap when SITTING without any thigh clipping!
    /// </summary>
    public static class KhmerMotherBuilder
    {
        const string MeshDir = "Assets/ChapterOne/Gameplay/Meshes/";
        const string MatDir = "Assets/ChapterOne/Gameplay/Materials/";
        const string TexDir = "Assets/ChapterOne/Gameplay/Textures/";

        static readonly string[] GeneratedPartNames =
        {
            "Khmer Mother Sampot Hol",
            "Khmer Mother Shoulder Sash",
            "Khmer Mother Hair Bun",
            "Khmer Mother Bare Feet"
        };

        [MenuItem("THAT NIGHT/Characters/Remodel Mother as Realistic Khmer Mother")]
        public static string RemodelSceneMother()
        {
            var mother = Object.FindFirstObjectByType<MotherNPC>(FindObjectsInactive.Include);
            if (!mother) return "MOTHER_NOT_FOUND";

            Directory.CreateDirectory(MeshDir);
            Directory.CreateDirectory(MatDir);
            Directory.CreateDirectory(TexDir);

            // Clean all previous generated Mother cloth/hair parts (and remove superseded stiff shoulder sash!)
            var toDestroy = new List<GameObject>();
            foreach (var t in mother.GetComponentsInChildren<Transform>(true))
            {
                if (!t) continue;
                for (int i = 0; i < GeneratedPartNames.Length; i++)
                {
                    if (t.name == GeneratedPartNames[i])
                    {
                        toDestroy.Add(t.gameObject);
                        break;
                    }
                }
            }
            foreach (var go in toDestroy) Object.DestroyImmediate(go);

            DeleteAssetIfExists(MeshDir + "MotherKhmerSash.asset");
            DeleteAssetIfExists(MatDir + "MotherKhmerSash.mat");
            DeleteAssetIfExists(TexDir + "MotherKhmerSash_Color.png");

            var baseSmr = FindBaseBodyRenderer(mother.transform);
            if (!baseSmr || !baseSmr.sharedMesh)
                return "MOTHER_NO_BASE_SMR";

            Transform modelRoot = baseSmr.transform.parent ? baseSmr.transform.parent : mother.transform;
            int resetBones = ResetBonesToPrefabRestPose(modelRoot);

            // Build clean barefoot, smooth-sleeved, ponytail-removed human mesh
            var bodyMesh = BuildRefinedMotherBodyMesh(baseSmr, modelRoot);
            baseSmr.sharedMesh = bodyMesh;

            var bodyVertsRoot = CaptureBodyVertsInModelSpace(baseSmr, modelRoot);

            // Generate mature ~55yo Cambodian Mother textures (color + custom wrinkle normal map!)
            GenerateKhmerMotherBodyTextures(baseSmr, bodyVertsRoot, out var bodyTex, out var bodyNormalTex);
            GenerateMatureKhmerMotherHeadTextures(out var headTex, out var headNormalTex);
            var sampotTex = GenerateSampotHolTexture("MotherKhmerSampotHol_Color.png");
            var hairBunTex = GenerateSilverStreakedHairTexture("MotherKhmerHairBun_Color.png");

            var baseMats = BuildBaseMotherMaterials(bodyTex, bodyNormalTex, headTex, headNormalTex);
            baseSmr.sharedMaterials = baseMats;
            baseSmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            baseSmr.receiveShadows = true;
            EditorUtility.SetDirty(baseSmr);

            var fabricNorm = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ChapterOne/Textures/Fabric035/Fabric035_1K-JPG_NormalGL.jpg");
            var sampotMat = BuildSilkMaterial("MotherKhmerSampotHol.mat", sampotTex, fabricNorm,
                Color.white, gloss: 0.22f, bumpScale: 0.45f, tiling: new Vector2(4f, 4f));
            var hairMat = BuildMotherHairMaterial("MotherKhmerHairBun.mat", hairBunTex);

            var bones = baseSmr.bones;
            var boneMap = new Dictionary<string, int>();
            for (int i = 0; i < bones.Length; i++)
                if (bones[i] && !boneMap.ContainsKey(bones[i].name))
                    boneMap[bones[i].name] = i;

            BuildSkinnedSampotHolSkirt(modelRoot, bones, boneMap, bodyVertsRoot, sampotMat);
            BuildSkinnedKhmerHairBun(modelRoot, bones, boneMap, hairMat);
            BuildSkinnedBareKhmerFeet(modelRoot, bones, boneMap);

            modelRoot.localScale = Vector3.one * 0.96f;
            EditorUtility.SetDirty(modelRoot);
            EditorUtility.SetDirty(mother);
            AssetDatabase.SaveAssets();

            return $"KHMER_MOTHER_AGED_AND_FIXED resetBones={resetBones} parts=3 (SampotHol, KhmerChignonBun, BareKhmerFeet)";
        }

        static SkinnedMeshRenderer FindBaseBodyRenderer(Transform root)
        {
            foreach (var smr in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (smr && smr.sharedMesh && smr.bones != null && smr.bones.Length >= 40)
                    return smr;
            return root.GetComponentInChildren<SkinnedMeshRenderer>(true);
        }

        static int ResetBonesToPrefabRestPose(Transform modelRoot)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ChapterOne/Characters/Mother/Female_Adult_01.fbx");
            if (!prefab) return 0;

            var refBones = new Dictionary<string, Transform>();
            foreach (var t in prefab.GetComponentsInChildren<Transform>(true))
                if (t && !refBones.ContainsKey(t.name)) refBones[t.name] = t;

            int reset = 0;
            foreach (var t in modelRoot.GetComponentsInChildren<Transform>(true))
            {
                if (!t || t == modelRoot) continue;
                if (refBones.TryGetValue(t.name, out var src))
                {
                    t.localPosition = src.localPosition;
                    t.localRotation = src.localRotation;
                    t.localScale = src.localScale;
                    EditorUtility.SetDirty(t);
                    reset++;
                }
            }
            return reset;
        }

        static Vector3[] CaptureBodyVertsInModelSpace(SkinnedMeshRenderer smr, Transform modelRoot)
        {
            var verts = smr.sharedMesh.vertices;
            var result = new Vector3[verts.Length];
            for (int i = 0; i < verts.Length; i++)
                result[i] = modelRoot.InverseTransformPoint(smr.transform.TransformPoint(verts[i]));
            return result;
        }

        /// <summary>
        /// Refines Female_Adult_01 mesh for Mother:
        /// - Strips the back Western ponytail triangles from Submesh 2 (keeps front eyelashes intact!)
        /// - Smooths rolled short-sleeve cuff bumps into tailored traditional Khmer Av Pak 3/4 sleeves
        /// - Smooths lower shins & flattens high-heels into natural bare indoor feet
        /// </summary>
        static Mesh BuildRefinedMotherBodyMesh(SkinnedMeshRenderer smr, Transform modelRoot)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ChapterOne/Characters/Mother/Female_Adult_01.fbx");
            var srcMesh = prefab ? prefab.GetComponentInChildren<SkinnedMeshRenderer>(true)?.sharedMesh : smr.sharedMesh;
            if (!srcMesh) srcMesh = smr.sharedMesh;

            var mesh = Object.Instantiate(srcMesh);
            mesh.name = "MotherKhmerHumanBody";

            var verts = mesh.vertices;
            var mToSmr = smr.transform.worldToLocalMatrix * modelRoot.localToWorldMatrix;
            var smrToM = modelRoot.worldToLocalMatrix * smr.transform.localToWorldMatrix;

            Vector3 lShoulder = new(-0.17f, 1.38f, -0.06f), lElbow = new(-0.36f, 1.21f, -0.06f);
            Vector3 rShoulder = new(0.17f, 1.38f, -0.06f), rElbow = new(0.36f, 1.21f, -0.06f);
            Vector3 lKnee = new(-0.10f, 0.50f, -0.03f), lAnkle = new(-0.12f, 0.10f, -0.06f);
            Vector3 rKnee = new(0.10f, 0.50f, -0.03f), rAnkle = new(0.12f, 0.10f, -0.06f);

            for (int i = 0; i < verts.Length; i++)
            {
                Vector3 p = smrToM.MultiplyPoint3x4(verts[i]);
                bool modified = false;

                // 1. Smooth out bulky rolled short-sleeve cuff into neat fitted 3/4 silk blouse sleeve
                if (p.y > 1.06f && p.y < 1.46f && Mathf.Abs(p.x) > 0.18f && Mathf.Abs(p.x) < 0.39f)
                {
                    bool isLeft = p.x < 0f;
                    Vector3 a = isLeft ? lShoulder : rShoulder;
                    Vector3 b = isLeft ? lElbow : rElbow;
                    Vector3 ab = b - a;
                    float segT = Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude);
                    Vector3 axisPt = a + ab * segT;
                    Vector3 radial = p - axisPt;
                    float r = radial.magnitude;
                    float maxSleeveR = Mathf.Lerp(0.049f, 0.038f, segT);
                    if (r > maxSleeveR && r > 1e-4f)
                    {
                        float blend = Mathf.SmoothStep(0.05f, 0.20f, segT) * Mathf.SmoothStep(1.0f, 0.85f, segT);
                        p = axisPt + radial * (Mathf.Lerp(r, maxSleeveR, blend * 0.92f) / r);
                        modified = true;
                    }
                }

                // 2. Slim & flatten rear of upper thighs underneath the skinned Sampot Hol skirt so ZERO cloth/thigh overflows beneath chair seat!
                if (p.y >= 0.48f && p.y <= 0.90f && Mathf.Abs(p.x) < 0.24f)
                {
                    bool isLeft = p.x < 0f;
                    float legCx = isLeft ? -0.095f : 0.095f;
                    float legCz = -0.015f;
                    Vector2 rel = new(p.x - legCx, p.z - legCz);
                    float r = rel.magnitude;
                    if (r > 0.03f)
                    {
                        float slim = 0.90f;
                        p.x = legCx + rel.x * slim;
                        p.z = legCz + rel.y * slim;
                        // Flatten back of thigh so when rotated -74 deg on chair it rests cleanly ON TOP of the wooden seat plank
                        if (p.z < -0.068f) p.z = Mathf.Lerp(p.z, -0.068f, 0.85f);
                        modified = true;
                    }
                }

                // 3. Slim lower shins & flatten shoe heels into neat bare feet indoors
                if (p.y >= 0.075f && p.y <= 0.38f && Mathf.Abs(p.x) < 0.28f)
                {
                    bool isLeft = p.x < 0f;
                    Vector3 a = isLeft ? lKnee : rKnee;
                    Vector3 b = isLeft ? lAnkle : rAnkle;
                    Vector3 ab = b - a;
                    float segT = Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude);
                    Vector3 axisPt = a + ab * segT;
                    Vector3 radial = new(p.x - axisPt.x, 0f, p.z - axisPt.z);
                    float r = radial.magnitude;
                    float maxShinR = Mathf.Lerp(0.055f, 0.036f, segT);
                    if (r > maxShinR && r > 1e-4f)
                    {
                        float targetR = Mathf.Lerp(r, maxShinR, 0.88f);
                        p.x = axisPt.x + radial.x * (targetR / r);
                        p.z = axisPt.z + radial.z * (targetR / r);
                        modified = true;
                    }
                }
                if (p.y < 0.085f)
                {
                    float u = Mathf.Clamp01(1f - p.y / 0.085f);
                    if (p.z < -0.025f && p.y < 0.06f)
                    {
                        float heelPull = Mathf.InverseLerp(-0.025f, -0.095f, p.z);
                        p.z = Mathf.Lerp(p.z, -0.068f, heelPull * 0.45f);
                    }
                    p.y = Mathf.Max(0.002f, p.y * Mathf.Lerp(1f, 0.84f, u * 0.55f));
                    modified = true;
                }

                if (modified) verts[i] = mToSmr.MultiplyPoint3x4(p);
            }

            mesh.vertices = verts;

            // Remove old blocky slip-on shoes & flared pants-cuff rings below y < 0.165m from Submesh 0
            // (replaced cleanly by sculpted skinned 3D bare feet with 5 real 3D toes tucked seamlessly inside the Sampot Hol hem!)
            {
                var origSub0 = mesh.GetTriangles(0);
                var kept0 = new List<int>(origSub0.Length);
                for (int t = 0; t < origSub0.Length; t += 3)
                {
                    Vector3 p0 = smrToM.MultiplyPoint3x4(verts[origSub0[t]]);
                    Vector3 p1 = smrToM.MultiplyPoint3x4(verts[origSub0[t + 1]]);
                    Vector3 p2 = smrToM.MultiplyPoint3x4(verts[origSub0[t + 2]]);
                    float midY = (p0.y + p1.y + p2.y) * (1f / 3f);
                    if (midY >= 0.165f)
                    {
                        kept0.Add(origSub0[t]);
                        kept0.Add(origSub0[t + 1]);
                        kept0.Add(origSub0[t + 2]);
                    }
                }
                mesh.SetTriangles(kept0, 0);
            }

            // Remove old Western hanging ponytail tail from Submesh 1 (protruding behind skull z < -0.125, y < 1.63)
            if (mesh.subMeshCount > 1)
            {
                var origSub1 = mesh.GetTriangles(1);
                var kept1 = new List<int>(origSub1.Length);
                for (int t = 0; t < origSub1.Length; t += 3)
                {
                    Vector3 p0 = smrToM.MultiplyPoint3x4(verts[origSub1[t]]);
                    Vector3 p1 = smrToM.MultiplyPoint3x4(verts[origSub1[t + 1]]);
                    Vector3 p2 = smrToM.MultiplyPoint3x4(verts[origSub1[t + 2]]);
                    Vector3 mid = (p0 + p1 + p2) * (1f / 3f);
                    bool isPonytailTail = mid.z < -0.125f && mid.y < 1.635f;
                    if (!isPonytailTail)
                    {
                        kept1.Add(origSub1[t]);
                        kept1.Add(origSub1[t + 1]);
                        kept1.Add(origSub1[t + 2]);
                    }
                }
                mesh.SetTriangles(kept1, 1);
            }

            // Remove old Western hanging ponytail cards from Submesh 2 while keeping front eyelashes (z >= -0.015)
            if (mesh.subMeshCount > 2)
            {
                var origSub2 = mesh.GetTriangles(2);
                var kept = new List<int>(origSub2.Length);
                for (int t = 0; t < origSub2.Length; t += 3)
                {
                    Vector3 p0 = smrToM.MultiplyPoint3x4(verts[origSub2[t]]);
                    Vector3 p1 = smrToM.MultiplyPoint3x4(verts[origSub2[t + 1]]);
                    Vector3 p2 = smrToM.MultiplyPoint3x4(verts[origSub2[t + 2]]);
                    if ((p0.z + p1.z + p2.z) / 3f >= -0.015f)
                    {
                        kept.Add(origSub2[t]);
                        kept.Add(origSub2[t + 1]);
                        kept.Add(origSub2[t + 2]);
                    }
                }
                mesh.SetTriangles(kept, 2);
            }

            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return SaveMesh(mesh, "MotherKhmerHumanBody.asset");
        }

        // =========================================================================
        // 1. MATURE ~52-YEAR-OLD CAMBODIAN MOTHER TEXTURES
        // =========================================================================

        static void GenerateKhmerMotherBodyTextures(
            SkinnedMeshRenderer smr, Vector3[] vertsRoot,
            out Texture2D bodyColorTex, out Texture2D bodyNormalTex)
        {
            const int size = 1024;
            var pixels = new Color[size * size];
            var bumpHeight = new float[size * size];

            // Load original photo-scanned body texture to preserve realistic forearm/hand/knuckle shading
            var srcBody = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ChapterOne/Characters/Mother/f001_body_color.tga");
            var srcCopy = ReadTextureCopy(srcBody, size, size);
            var srcPx = srcCopy.GetPixels();
            Object.DestroyImmediate(srcCopy);

            // Exact face-matched warm Cambodian mature olive-tan skin base (measured from MotherKhmerHead_Color.png: 0.576, 0.360, 0.233)
            Color warmFaceMatchedSkin = new(0.572f, 0.358f, 0.232f, 1f);
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = warmFaceMatchedSkin;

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
                        int idx = py * size + px;
                        pixels[idx] = EvalMotherBodyColor(p, srcPx[idx], out float hVal);
                        bumpHeight[idx] = hVal;
                    }
                }
            }

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            tex.SetPixels(pixels);
            tex.Apply();
            bodyColorTex = SaveTextureAsset(tex, "MotherKhmerBody_Color.png");

            // Convert body skin/toe/silk height map to a crisp 3D normal map so hands & toes catch real light!
            var normTex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            var nPx = new Color[size * size];
            const float strength = 4.2f;
            for (int y = 0; y < size; y++)
            {
                int ym = Mathf.Max(0, y - 1), yp = Mathf.Min(size - 1, y + 1);
                for (int x = 0; x < size; x++)
                {
                    int xm = Mathf.Max(0, x - 1), xp = Mathf.Min(size - 1, x + 1);
                    float dx = (bumpHeight[y * size + xp] - bumpHeight[y * size + xm]) * strength;
                    float dy = (bumpHeight[yp * size + x] - bumpHeight[ym * size + x]) * strength;
                    Vector3 n = new Vector3(-dx, -dy, 1f).normalized;
                    nPx[y * size + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                }
            }
            normTex.SetPixels(nPx);
            normTex.Apply();
            bodyNormalTex = SaveNormalAsset(normTex, "MotherKhmerBody_Normal.png");
        }

        static Color EvalMotherBodyColor(Vector3 p, Color srcCol, out float heightVal)
        {
            heightVal = 0f;

            // Fine mature 55-year-old skin grain & subtle age mottling matching MotherKhmerHead_Color.png
            float skinGrain = (Mathf.PerlinNoise(p.x * 85f + 2.1f, p.y * 85f + p.z * 65f) - 0.5f) * 0.042f;
            float ageSpot = Mathf.Pow(Mathf.PerlinNoise(p.x * 38f + 7.1f, p.y * 38f + p.z * 32f), 4.0f) * 0.13f;

            float neckDist = Mathf.Sqrt(p.x * p.x * 1.1f + Mathf.Pow(Mathf.Max(0f, p.z - 0.01f), 2f));
            bool isNeckSkin = p.y > 1.350f && neckDist < 0.095f;
            bool isBareForearm = Mathf.Abs(p.x) > 0.365f && p.y > 0.72f;
            bool isBareFoot = p.y < 0.145f;

            // 1. NECK, FOREARMS & HANDS — exact warm Cambodian face skin tone preserving real photo-scanned hand shading!
            if (isNeckSkin || isBareForearm)
            {
                // f001_body_color.tga avg hand RGB (0.877, 0.723, 0.660) -> Mother face cheek RGB (0.576, 0.360, 0.233)
                float lum = srcCol.r * 0.30f + srcCol.g * 0.59f + srcCol.b * 0.11f;
                // Keep real photo-scanned knuckle/finger/wrist shading while clamping away any stray sleeve edge tint
                Color baseRef = lum > 0.25f ? srcCol : new Color(0.877f, 0.723f, 0.660f, 1f);
                Color handSkin = new(
                    Mathf.Clamp01(baseRef.r * 0.515f + skinGrain - ageSpot * 0.45f),
                    Mathf.Clamp01(baseRef.g * 0.405f + skinGrain * 0.85f - ageSpot * 0.52f),
                    Mathf.Clamp01(baseRef.b * 0.300f + skinGrain * 0.72f - ageSpot * 0.58f),
                    1f);

                // Subtle mature hand texture: gentle knuckle & wrist crease darkening + faint dorsal tendons
                if (isBareForearm && Mathf.Abs(p.x) > 0.48f)
                {
                    float fineCrease = Mathf.Sin(Mathf.Abs(p.x) * 190f) * 0.5f + 0.5f;
                    float knuckleZone = Mathf.Exp(-Mathf.Pow((Mathf.Abs(p.x) - 0.535f) / 0.018f, 2f))
                                      + Mathf.Exp(-Mathf.Pow((Mathf.Abs(p.x) - 0.572f) / 0.014f, 2f)) * 0.75f;
                    float creaseShade = knuckleZone * fineCrease * 0.065f;
                    handSkin.r = Mathf.Clamp01(handSkin.r - creaseShade);
                    handSkin.g = Mathf.Clamp01(handSkin.g - creaseShade * 0.85f);
                    handSkin.b = Mathf.Clamp01(handSkin.b - creaseShade * 0.70f);
                    heightVal = skinGrain * 0.55f - knuckleZone * fineCrease * 0.08f;
                }
                else
                {
                    heightVal = skinGrain * 0.45f;
                }
                return handSkin;
            }

            // 2. LOWER ANKLES & BARE FEET — exact face-matched Cambodian skin + 5 realistic sculpted toes & toenails!
            if (isBareFoot)
            {
                // Start from exact Mother face cheek tone (0.576, 0.360, 0.233) with matching mature grain & age mottling
                Color footSkin = new(
                    Mathf.Clamp01(0.576f + skinGrain - ageSpot * 0.48f),
                    Mathf.Clamp01(0.360f + skinGrain * 0.85f - ageSpot * 0.56f),
                    Mathf.Clamp01(0.233f + skinGrain * 0.72f - ageSpot * 0.62f),
                    1f);

                float absX = Mathf.Abs(p.x);
                // Normalized width across foot: 0.0 = inner (big toe side), 1.0 = outer (pinky toe side)
                float footU = Mathf.InverseLerp(0.072f, 0.178f, absX);
                float h = skinGrain * 0.40f;

                // Subtle warm darkening along bottom sole edge & heel
                float soleMask = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.004f, 0.024f, p.y));
                footSkin = Color.Lerp(footSkin, footSkin * 0.74f, soleMask * 0.65f);

                // Subtle dorsal foot tendons leading down the top of the foot toward the toes
                if (p.y > 0.018f && p.z > -0.02f && p.z < 0.085f)
                {
                    float tendonWave = Mathf.Pow(Mathf.Abs(Mathf.Sin(footU * Mathf.PI * 5f)), 4f);
                    float tendonEnv = Mathf.Sin(Mathf.InverseLerp(-0.02f, 0.085f, p.z) * Mathf.PI);
                    h += tendonWave * tendonEnv * 0.045f;
                    footSkin = Color.Lerp(footSkin, footSkin * 1.06f, tendonWave * tendonEnv * 0.35f);
                }

                // Anatomically spaced 5 toes ("finger of leg") across front of foot (z > 0.060m):
                // Toe boundaries in footU: Big [0..0.31], 2nd [0.31..0.49], 3rd [0.49..0.66], 4th [0.66..0.82], Pinky [0.82..1.0]
                if (p.z > 0.056f && p.y < 0.058f)
                {
                    float[] cleftU = { 0.31f, 0.49f, 0.66f, 0.82f };
                    float[] cleftRootZ = { 0.078f, 0.077f, 0.074f, 0.068f };

                    // Deep shadowed clefts between the 5 individual toes (both color shadow & 3D normal groove!)
                    float cleftDepth = 0f;
                    for (int k = 0; k < 4; k++)
                    {
                        float zMask = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(cleftRootZ[k] - 0.006f, cleftRootZ[k] + 0.014f, p.z));
                        float dU = (footU - cleftU[k]) / 0.026f;
                        float groove = Mathf.Exp(-dU * dU) * zMask;
                        if (groove > cleftDepth) cleftDepth = groove;
                    }

                    // Rounded cylindrical highlight along the center of each toe
                    float[] toeCenterU = { 0.165f, 0.400f, 0.575f, 0.740f, 0.900f };
                    float[] toeHalfW   = { 0.125f, 0.080f, 0.075f, 0.070f, 0.075f };
                    float[] toeNailZ   = { 0.110f, 0.109f, 0.104f, 0.097f, 0.088f };
                    float[] toeNailLen = { 0.011f, 0.0085f, 0.008f, 0.0075f, 0.0065f };

                    float toeRidge = 0f;
                    float nailMask = 0f;
                    float cuticleMask = 0f;
                    for (int t = 0; t < 5; t++)
                    {
                        float duNorm = (footU - toeCenterU[t]) / toeHalfW[t];
                        if (Mathf.Abs(duNorm) < 1.0f)
                        {
                            float zStart = t < 4 ? cleftRootZ[Mathf.Min(t, 3)] : 0.066f;
                            float zEnv = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(zStart - 0.006f, zStart + 0.012f, p.z));
                            float arch = Mathf.Sqrt(Mathf.Max(0f, 1f - duNorm * duNorm)) * zEnv;
                            if (arch > toeRidge) toeRidge = arch;

                            // Realistic warm keratin toenail on top surface of each toe (p.y > 0.013)
                            if (p.y > 0.013f)
                            {
                                float nu = duNorm / 0.62f;
                                float nv = (p.z - toeNailZ[t]) / toeNailLen[t];
                                float nDist = nu * nu + nv * nv;
                                if (nDist < 1f)
                                {
                                    float nm = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1f, 0.45f, nDist));
                                    if (nm > nailMask) nailMask = nm;
                                }
                                // Subtle dark cuticle line at the base of the toenail
                                float cut = Mathf.Exp(-Mathf.Pow((p.z - (toeNailZ[t] - toeNailLen[t] * 0.95f)) / 0.0022f, 2f))
                                          * Mathf.Clamp01(1f - nu * nu);
                                if (cut > cuticleMask) cuticleMask = cut;
                            }
                        }
                    }

                    // Apply 3D toe rounding + deep cleft shadow
                    footSkin = Color.Lerp(footSkin, footSkin * 1.07f, toeRidge * 0.45f);
                    footSkin = Color.Lerp(footSkin, new Color(0.18f, 0.10f, 0.06f, 1f), cleftDepth * 0.78f);

                    // Apply warm natural toenails + subtle cuticle line
                    Color nailColor = new(0.68f, 0.51f, 0.39f, 1f);
                    footSkin = Color.Lerp(footSkin, nailColor, nailMask * 0.62f);
                    footSkin = Color.Lerp(footSkin, footSkin * 0.70f, cuticleMask * 0.55f);

                    // Sculpt 3D toe height into normal map so scene lighting models every toe!
                    h += toeRidge * 0.14f - cleftDepth * 0.32f + nailMask * 0.03f - cuticleMask * 0.05f;
                }

                heightVal = h;
                return footSkin;
            }

            // 3. Traditional Khmer Av Pak silk wedding blouse (y >= 0.89m): muted warm cream-beige floral silk + bronze-gold trim
            if (p.y >= 0.89f)
            {
                float brocade = Mathf.Sin(p.x * 92f) * Mathf.Sin(p.y * 92f) * 0.5f + 0.5f;
                float weave = Mathf.PerlinNoise(p.x * 36f, p.y * 36f) * 0.06f;
                Color silkBase = new(0.64f, 0.56f, 0.45f, 1f);
                Color silkLace = new(0.73f, 0.65f, 0.53f, 1f);
                Color col = Color.Lerp(silkBase, silkLace, brocade * 0.48f + weave);

                bool isCollarTrim = p.y > 1.335f && neckDist < 0.112f;
                bool isCuffTrim = Mathf.Abs(p.x) > 0.335f && Mathf.Abs(p.x) <= 0.365f;
                bool isWaistTrim = p.y < 0.925f;
                if (isCollarTrim || isCuffTrim || isWaistTrim)
                    col = Color.Lerp(col, new Color(0.58f, 0.42f, 0.18f, 1f), 0.72f);

                heightVal = brocade * 0.035f;
                return col;
            }

            // 4. Matching royal burgundy & gold Khmer Hol diamond motif on under-skirt legs
            float ang = Mathf.Atan2(p.z, p.x);
            float uAng = (ang / (Mathf.PI * 2f)) + 0.5f;
            float vH = Mathf.InverseLerp(0.89f, 0.145f, p.y);
            return SampleSampotHolPattern(uAng * 2f, vH);
        }

        static Color SampleSampotHolPattern(float u, float v)
        {
            Color deepBurgundy = new(0.30f, 0.065f, 0.105f, 1f);
            Color richCrimson = new(0.43f, 0.10f, 0.15f, 1f);
            Color khmerGold = new(0.76f, 0.57f, 0.22f, 1f);

            float silkWeave = (Mathf.Sin(u * Mathf.PI * 160f) * 0.5f + Mathf.Sin(v * Mathf.PI * 160f) * 0.5f) * 0.05f;
            float du = Mathf.Abs(((u * 14f) % 1f) - 0.5f);
            float dv = Mathf.Abs(((v * 18f) % 1f) - 0.5f);
            float diamond = du + dv;
            bool isMotif = diamond > 0.28f && diamond < 0.36f;

            Color col = Color.Lerp(deepBurgundy, richCrimson, 0.45f + silkWeave * 3f);
            if (isMotif) col = Color.Lerp(col, khmerGold, 0.42f);

            if (v > 0.84f && v < 0.97f)
            {
                float borderBand = Mathf.Sin((v - 0.84f) / 0.13f * Mathf.PI);
                float borderZig = Mathf.Abs(((u * 26f) % 1f) - 0.5f) * 2f;
                float goldAmt = borderBand * (0.45f + 0.55f * (borderZig > 0.45f ? 1f : 0.25f));
                col = Color.Lerp(col, khmerGold, goldAmt * 0.88f);
            }
            if (v < 0.03f)
                col = Color.Lerp(col, khmerGold, 0.65f);

            return col;
        }

        /// <summary>
        /// Ages the head into an unmistakably mature ~55-year-old rural Cambodian mother using EXACT measured facial UVs:
        /// - Forehead = [0.77..0.84], Eyebrows = 0.75, Outer eyes = symX 0.063..0.115 @ v=0.73,
        ///   Nose wings = symX 0.035 @ v=0.66, Mouth corners = symX 0.05 @ v=0.616, Chin = 0.546, Neck = 0.45..0.52.
        /// - Pulls hairline cleanly ABOVE forehead (v > 0.842, NO teenage bangs!) with rich silver-streaked salt-and-pepper hair.
        /// - Generates BOTH albedo shading AND a 3D bump-mapped wrinkle normal map so creases catch warm light realistically!
        /// </summary>
        static void GenerateMatureKhmerMotherHeadTextures(out Texture2D colorTex, out Texture2D normalTex)
        {
            var src = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ChapterOne/Characters/Mother/f001_head_color.tga");
            const int size = 1024;
            var copy = ReadTextureCopy(src, size, size);
            var px = copy.GetPixels();
            var wrinkleHeight = new float[size * size];

            for (int y = 0; y < size; y++)
            {
                float v = y / (float)(size - 1);
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)(size - 1);
                    Color c = px[y * size + x];
                    float symX = Mathf.Abs(u - 0.50f);

                    // Natural combed-back Khmer hairline sweeping smoothly across the temple and curving cleanly around the ear:
                    // - Center forehead (symX <= 0.08): v = 0.840 (clean high forehead, no bangs)
                    // - Outer brow/temple (symX 0.08 -> 0.225): sweeps smoothly down from 0.840 -> 0.652
                    // - Ear arch (symX ~ 0.262): lifts cleanly over the top rim of the ear (+0.045) so ear stays clean skin
                    // - Behind ear / nape (symX > 0.295): drops smoothly behind the ear down to 0.54
                    float tTemple = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.08f, 0.225f, symX));
                    float earArch = Mathf.Exp(-Mathf.Pow((symX - 0.262f) / 0.028f, 2f)) * 0.046f;
                    float tBehindEar = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.29f, 0.345f, symX));
                    float hairlineV = Mathf.Lerp(0.840f, 0.652f, tTemple) + earArch - tBehindEar * 0.115f;
                    // Subtle organic wisp variation along the hairline edge
                    float edgeNoise = (Mathf.PerlinNoise(u * 45f, v * 45f) - 0.5f) * 0.010f;
                    float hairBlend = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(hairlineV - 0.007f + edgeNoise, hairlineV + 0.009f + edgeNoise, v));
                    bool isBottomHairIsland = v < 0.30f && u > 0.63f;

                    if (hairBlend > 0.01f || isBottomHairIsland)
                    {
                        // Dignified 55-year-old Cambodian mother salt-and-pepper hair (noticeable silver-grey temple streaks!)
                        float fine = Mathf.PerlinNoise(u * 140f, v * 28f);
                        float streak = Mathf.PerlinNoise(u * 75f + 3.2f, v * 14f);
                        float templeBoost = Mathf.SmoothStep(0.06f, 0.22f, symX) * 0.45f + 0.55f;
                        float silverAmt = Mathf.Clamp01(Mathf.Pow(streak, 2.2f) * 1.45f * templeBoost + (fine > 0.76f ? 0.35f : 0f));
                        float lum = 0.045f + fine * 0.035f;
                        Color jetBlack = new(lum, lum * 0.96f, lum * 0.94f, 1f);
                        Color silverGrey = new(0.68f, 0.67f, 0.66f, 1f);
                        Color hairCol = Color.Lerp(jetBlack, silverGrey, silverAmt * 0.72f);

                        if (isBottomHairIsland || hairBlend >= 0.99f)
                        {
                            px[y * size + x] = hairCol;
                            wrinkleHeight[y * size + x] = fine * 0.35f;
                            continue;
                        }
                        // Blend seamlessly into our warm mature Cambodian skin tone (zero pale halo along hairline!)
                        Color warmEdgeSkin = new(Mathf.Clamp01(c.r * 0.72f), Mathf.Clamp01(c.g * 0.62f), Mathf.Clamp01(c.b * 0.51f), 1f);
                        px[y * size + x] = Color.Lerp(warmEdgeSkin, hairCol, hairBlend);
                        wrinkleHeight[y * size + x] = fine * 0.35f * hairBlend;
                        continue;
                    }

                    // Eye & mouth UV detail islands (bottom-left)
                    if (v < 0.35f && u < 0.40f)
                    {
                        px[y * size + x] = new Color(c.r * 0.68f, c.g * 0.58f, c.b * 0.50f, 1f);
                        continue;
                    }

                    // Warm sun-weathered rural Cambodian olive-tan mature skin + subtle age mottling
                    float skinGrain = (Mathf.PerlinNoise(u * 75f, v * 75f) - 0.5f) * 0.045f;
                    float ageSpot = Mathf.Pow(Mathf.PerlinNoise(u * 32f + 7.1f, v * 32f + 1.9f), 4.0f) * 0.14f;
                    Color skin = new(
                        Mathf.Clamp01(c.r * 0.72f + skinGrain - ageSpot * 0.5f),
                        Mathf.Clamp01(c.g * 0.62f + skinGrain * 0.9f - ageSpot * 0.6f),
                        Mathf.Clamp01(c.b * 0.51f + skinGrain * 0.8f - ageSpot * 0.7f),
                        1f);

                    // --- CLEAR, ANATOMICALLY EXACT 55-YEAR-OLD WRINKLES (COLOR + 3D BUMP HEIGHT) ---
                    float wDepth = 0f;
                    float wShade = 0f;

                    // 1) Horizontal forehead creases (v in [0.772..0.835], symX < 0.14)
                    if (v > 0.768f && v < 0.838f && symX < 0.145f)
                    {
                        float mask = Mathf.Cos(symX / 0.145f * Mathf.PI * 0.5f);
                        float arch = symX * symX * 0.85f; // gentle natural forehead curve
                        float f1 = Mathf.Exp(-Mathf.Pow((v - (0.784f - arch)) / 0.0038f, 2f));
                        float f2 = Mathf.Exp(-Mathf.Pow((v - (0.802f - arch)) / 0.0038f, 2f));
                        float f3 = Mathf.Exp(-Mathf.Pow((v - (0.819f - arch)) / 0.0034f, 2f));
                        float fh = (f1 * 0.42f + f2 * 0.38f + f3 * 0.28f) * mask;
                        wDepth += fh;
                        wShade += fh * 0.85f;
                    }

                    // 2) Glabella ("11" vertical worry lines between eyebrows: symX ~ 0.014, v in [0.742..0.775])
                    if (v > 0.740f && v < 0.776f && symX < 0.032f)
                    {
                        float gEnv = Mathf.Sin(Mathf.InverseLerp(0.740f, 0.776f, v) * Mathf.PI);
                        float gLine = Mathf.Exp(-Mathf.Pow((symX - 0.013f) / 0.0038f, 2f)) * gEnv;
                        wDepth += gLine * 0.45f;
                        wShade += gLine * 0.38f;
                    }

                    // 3) Under-eye hollows & mature lower eyelid bags (v in [0.680..0.718], symX in [0.025..0.105])
                    float eyeBag = Mathf.Exp(-Mathf.Pow((symX - 0.062f) / 0.038f, 2f)) * Mathf.Exp(-Mathf.Pow((v - 0.696f) / 0.011f, 2f));
                    wDepth += eyeBag * 0.40f;
                    wShade += eyeBag * 0.34f;

                    // 4) Crow's feet radiating from outer eye corners (symX in [0.082..0.155], v in [0.695..0.752])
                    if (symX > 0.080f && symX < 0.160f && v > 0.692f && v < 0.755f)
                    {
                        float dx = symX - 0.082f;
                        float cfMask = Mathf.Sin(Mathf.InverseLerp(0.080f, 0.160f, symX) * Mathf.PI);
                        float c1 = Mathf.Exp(-Mathf.Pow((v - (0.728f + dx * 0.24f)) / 0.0034f, 2f));
                        float c2 = Mathf.Exp(-Mathf.Pow((v - (0.722f - dx * 0.04f)) / 0.0034f, 2f));
                        float c3 = Mathf.Exp(-Mathf.Pow((v - (0.715f - dx * 0.32f)) / 0.0034f, 2f));
                        float cf = (c1 + c2 + c3) * 0.38f * cfMask;
                        wDepth += cf;
                        wShade += cf * 0.85f;
                    }

                    // 5) Prominent warm nasolabial smile/laugh folds (nose wing symX=0.032, v=0.665 -> past mouth corner symX=0.068, v=0.585)
                    if (v > 0.578f && v < 0.672f && symX > 0.022f && symX < 0.095f)
                    {
                        float foldU = Mathf.InverseLerp(0.668f, 0.582f, v);
                        float targetX = Mathf.Lerp(0.032f, 0.066f, Mathf.Pow(foldU, 0.85f));
                        float nLine = Mathf.Exp(-Mathf.Pow((symX - targetX) / 0.0068f, 2f)) * Mathf.Sin(foldU * Mathf.PI);
                        wDepth += nLine * 0.72f;
                        wShade += nLine * 0.44f;
                    }

                    // 6) Subtle marionette folds below mouth corners (symX ~ 0.048, v in [0.545..0.605])
                    if (v > 0.542f && v < 0.608f && symX > 0.030f && symX < 0.072f)
                    {
                        float mU = Mathf.InverseLerp(0.606f, 0.544f, v);
                        float mLine = Mathf.Exp(-Mathf.Pow((symX - Mathf.Lerp(0.046f, 0.052f, mU)) / 0.0055f, 2f)) * Mathf.Sin(mU * Mathf.PI);
                        wDepth += mLine * 0.42f;
                        wShade += mLine * 0.28f;
                    }

                    // 7) Mature horizontal neck creases (v in [0.43..0.52])
                    if (v > 0.42f && v < 0.525f && symX < 0.16f)
                    {
                        float nMask = Mathf.Cos(symX / 0.16f * Mathf.PI * 0.5f);
                        float nl1 = Mathf.Exp(-Mathf.Pow((v - 0.502f) / 0.0045f, 2f));
                        float nl2 = Mathf.Exp(-Mathf.Pow((v - 0.470f) / 0.0045f, 2f));
                        float nl3 = Mathf.Exp(-Mathf.Pow((v - 0.440f) / 0.0045f, 2f));
                        float nk = (nl1 + nl2 + nl3) * 0.30f * nMask;
                        wDepth += nk;
                        wShade += nk * 0.65f;
                    }

                    // Soften youthful bright pink lips into muted natural mature tone
                    if (symX < 0.052f && v > 0.605f && v < 0.648f)
                    {
                        float lipFactor = Mathf.Clamp01((c.r - c.g) * 3.5f);
                        skin = Color.Lerp(skin, new Color(skin.r * 0.80f, skin.g * 0.78f, skin.b * 0.76f, 1f), lipFactor * 0.55f);
                    }

                    Color creaseTint = new(0.28f, 0.18f, 0.12f, 1f);
                    px[y * size + x] = Color.Lerp(skin, creaseTint, Mathf.Clamp01(wShade * 0.78f));
                    wrinkleHeight[y * size + x] = -Mathf.Clamp01(wDepth * 0.85f) + skinGrain * 2.5f;
                }
            }

            copy.SetPixels(px);
            copy.Apply();
            colorTex = SaveTextureAsset(copy, "MotherKhmerHead_Color.png");

            // Bake a real tangent-space wrinkle normal map blended onto f001_head_normal.tga!
            var baseNormSrc = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ChapterOne/Characters/Mother/f001_head_normal.tga");
            var normCopy = ReadTextureCopy(baseNormSrc, size, size);
            var nPx = normCopy.GetPixels();
            const float strength = 4.2f;

            for (int y = 0; y < size; y++)
            {
                int yp = Mathf.Max(0, y - 1), yn = Mathf.Min(size - 1, y + 1);
                for (int x = 0; x < size; x++)
                {
                    int xp = Mathf.Max(0, x - 1), xn = Mathf.Min(size - 1, x + 1);
                    float dx = (wrinkleHeight[y * size + xn] - wrinkleHeight[y * size + xp]) * strength;
                    float dy = (wrinkleHeight[yn * size + x] - wrinkleHeight[yp * size + x]) * strength;

                    Color bn = nPx[y * size + x];
                    Vector3 n = new Vector3((bn.r * 2f - 1f) - dx, (bn.g * 2f - 1f) - dy, Mathf.Max(0.25f, bn.b * 2f - 1f)).normalized;
                    nPx[y * size + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                }
            }
            normCopy.SetPixels(nPx);
            normCopy.Apply();
            normalTex = SaveNormalAsset(normCopy, "MotherKhmerHead_Normal.png");
        }

        static Texture2D SaveNormalAsset(Texture2D tex, string fileName)
        {
            string path = TexDir + fileName;
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            if (AssetImporter.GetAtPath(path) is TextureImporter ti)
            {
                ti.textureType = TextureImporterType.NormalMap;
                ti.wrapMode = TextureWrapMode.Repeat;
                ti.mipmapEnabled = true;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Texture2D GenerateSampotHolTexture(string fileName)
        {
            const int size = 512;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            var px = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                float v = y / (float)(size - 1);
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)(size - 1);
                    px[y * size + x] = SampleSampotHolPattern(u, v);
                }
            }

            tex.SetPixels(px);
            tex.Apply();
            return SaveTextureAsset(tex, fileName);
        }

        static Texture2D GenerateSilverStreakedHairTexture(string fileName)
        {
            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            var px = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                float v = y / (float)(size - 1);
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)(size - 1);
                    float strand = Mathf.PerlinNoise(u * 90f, v * 12f);
                    float silver = Mathf.Pow(Mathf.PerlinNoise(u * 55f + 2.3f, v * 8f), 3.4f);
                    float baseL = 0.042f + strand * 0.045f;
                    Color dark = new(baseL, baseL * 0.96f, baseL * 0.94f, 1f);
                    Color grey = new(0.54f, 0.53f, 0.52f, 1f);
                    px[y * size + x] = Color.Lerp(dark, grey, Mathf.Clamp01(silver * 0.90f));
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return SaveTextureAsset(tex, fileName);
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

        static Texture2D SaveTextureAsset(Texture2D tex, string fileName)
        {
            string path = TexDir + fileName;
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            if (AssetImporter.GetAtPath(path) is TextureImporter ti)
            {
                ti.textureType = TextureImporterType.Default;
                ti.wrapMode = TextureWrapMode.Repeat;
                ti.mipmapEnabled = true;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // =========================================================================
        // 2. MATERIALS
        // =========================================================================

        static Material[] BuildBaseMotherMaterials(Texture2D bodyTex, Texture2D bodyNorm, Texture2D headTex, Texture2D headNorm)
        {
            const string srcDir = "Assets/ChapterOne/Characters/Mother/";
            var hairOpacity = AssetDatabase.LoadAssetAtPath<Texture2D>(srcDir + "f001_opacity_color.tga");
            var std = Shader.Find("Standard");

            var bodyMat = LoadOrCreateMat("MotherKhmerBody.mat", std);
            bodyMat.SetFloat("_Mode", 0f);
            bodyMat.DisableKeyword("_ALPHATEST_ON");
            bodyMat.DisableKeyword("_ALPHABLEND_ON");
            bodyMat.renderQueue = -1;
            bodyMat.SetTexture("_MainTex", bodyTex);
            if (bodyNorm)
            {
                bodyMat.SetTexture("_BumpMap", bodyNorm);
                bodyMat.EnableKeyword("_NORMALMAP");
                bodyMat.SetFloat("_BumpScale", 0.90f);
            }
            else
            {
                bodyMat.SetTexture("_BumpMap", null);
                bodyMat.DisableKeyword("_NORMALMAP");
            }
            bodyMat.color = Color.white;
            bodyMat.SetFloat("_Glossiness", 0.12f);
            bodyMat.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(bodyMat);

            var headMat = LoadOrCreateMat("MotherKhmerHead.mat", std);
            headMat.SetFloat("_Mode", 0f);
            headMat.DisableKeyword("_ALPHATEST_ON");
            headMat.DisableKeyword("_ALPHABLEND_ON");
            headMat.renderQueue = -1;
            headMat.SetTexture("_MainTex", headTex);
            if (headNorm) { headMat.SetTexture("_BumpMap", headNorm); headMat.EnableKeyword("_NORMALMAP"); headMat.SetFloat("_BumpScale", 1.25f); }
            headMat.color = Color.white;
            headMat.SetFloat("_Glossiness", 0.12f);
            headMat.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(headMat);

            var hairMat = LoadOrCreateMat("MotherKhmerBaseHair.mat", std);
            hairMat.SetFloat("_Mode", 1f);
            hairMat.EnableKeyword("_ALPHATEST_ON");
            hairMat.DisableKeyword("_ALPHABLEND_ON");
            hairMat.renderQueue = 2450;
            hairMat.SetTexture("_MainTex", hairOpacity);
            hairMat.color = new Color(0.05f, 0.045f, 0.045f, 1f);
            hairMat.SetFloat("_Cutoff", 0.42f);
            hairMat.SetFloat("_Glossiness", 0.14f);
            hairMat.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(hairMat);

            return new[] { bodyMat, headMat, hairMat };
        }

        static Material BuildSilkMaterial(string fileName, Texture2D albedo, Texture2D normalMap, Color tint, float gloss, float bumpScale, Vector2 tiling)
        {
            var mat = LoadOrCreateMat(fileName, Shader.Find("Standard"));
            mat.SetFloat("_Mode", 0f);
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.DisableKeyword("_ALPHABLEND_ON");
            mat.renderQueue = -1;
            mat.SetTexture("_MainTex", albedo);
            if (normalMap)
            {
                mat.SetTexture("_BumpMap", normalMap);
                mat.SetTextureScale("_BumpMap", tiling);
                mat.EnableKeyword("_NORMALMAP");
                mat.SetFloat("_BumpScale", bumpScale);
            }
            mat.color = tint;
            mat.SetFloat("_Glossiness", gloss);
            mat.SetFloat("_Metallic", 0.06f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Material BuildMotherHairMaterial(string fileName, Texture2D hairTex)
        {
            var mat = LoadOrCreateMat(fileName, Shader.Find("Standard"));
            mat.SetFloat("_Mode", 0f);
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.DisableKeyword("_ALPHABLEND_ON");
            mat.renderQueue = -1;
            mat.SetTexture("_MainTex", hairTex);
            mat.color = Color.white;
            mat.SetFloat("_Glossiness", 0.22f);
            mat.SetFloat("_Metallic", 0f);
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
        // 3. SKINNED KHMER SAMPOT HOL SILK SKIRT (ZERO THIGH CLIPPING WHEN SEATED!)
        // =========================================================================

        static void BuildSkinnedSampotHolSkirt(
            Transform modelRoot, Transform[] bones, Dictionary<string, int> boneMap,
            Vector3[] bodyVerts, Material mat)
        {
            const int rows = 24, segs = 40;
            var pts = new Vector3[rows + 1, segs + 1];
            var bw = new BoneWeight[rows + 1, segs + 1];

            int bPelvis = GetBone(boneMap, "Bip01 Pelvis");
            int bSpine = GetBone(boneMap, "Bip01 Spine");
            int bLThigh = GetBone(boneMap, "Bip01 L Thigh");
            int bRThigh = GetBone(boneMap, "Bip01 R Thigh");
            int bLCalf = GetBone(boneMap, "Bip01 L Calf");
            int bRCalf = GetBone(boneMap, "Bip01 R Calf");

            for (int r = 0; r <= rows; r++)
            {
                float u = r / (float)rows;
                float y = Mathf.Lerp(0.935f, 0.145f, u);

                // Slim, authentic traditional Cambodian Sampot Hol column wrap tailored closely to Mother's real body
                // (real body halfX: 0.155-0.171m, frontZ: +0.110 at waist -> +0.044 at knees -> +0.005 at shins)
                // so the silk drapes naturally over her seated lap & shins with ZERO balloon/wind puff!
                float hipCurve = Mathf.Sin(Mathf.Clamp01(u * 3.0f) * Mathf.PI) * 0.014f;
                float rx = Mathf.Lerp(0.160f, 0.174f, Mathf.SmoothStep(0f, 1f, u)) + hipCurve;

                // Front depth follows real leg front closely: waist +0.106 (tucked cleanly under blouse) -> knee +0.074 -> straight drape +0.056
                float frontZ;
                if (y >= 0.50f)
                {
                    float tThigh = Mathf.InverseLerp(0.935f, 0.50f, y);
                    frontZ = Mathf.Lerp(0.106f, 0.074f, Mathf.SmoothStep(0f, 1f, tThigh));
                }
                else
                {
                    float tShin = Mathf.InverseLerp(0.50f, 0.145f, y);
                    frontZ = Mathf.Lerp(0.074f, 0.056f, Mathf.SmoothStep(0f, 1f, tShin));
                }

                // Rear depth stays tight under seated thighs (ZERO under-chair overflow) and cleanly covers calves behind shins
                float backZ = (y >= 0.50f)
                    ? Mathf.Lerp(0.142f, 0.095f, Mathf.InverseLerp(0.935f, 0.50f, y))
                    : Mathf.Lerp(0.095f, 0.138f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.50f, 0.28f, y)));

                for (int s = 0; s <= segs; s++)
                {
                    int si = s % segs;
                    float a = si * (Mathf.PI * 2f / segs);
                    float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                    // Subtle vertical woven silk folds (kept very fine so it looks like real silk, never puffy)
                    float pleat = 1f + 0.007f * Mathf.Sin(a * 12f) * u;

                    float px = ca * rx * pleat;
                    float pz;
                    if (sa >= 0f)
                    {
                        // Flatter lap profile across the two thighs/knees (no inflated dome!)
                        // plus a soft natural fabric dip right between the left & right thighs/knees
                        float flatFront = Mathf.Pow(sa, 0.78f);
                        float centerMask = Mathf.Exp(-(ca * ca) / 0.14f);
                        float legZone = Mathf.Sin(Mathf.InverseLerp(0.92f, 0.22f, y) * Mathf.PI);
                        float lapDip = centerMask * legZone * 0.013f;
                        pz = flatFront * frontZ * pleat - lapDip;
                    }
                    else if (y > 0.52f && y < 0.91f)
                    {
                        // Flatten back of seated thighs strictly to z >= -0.070m (stays cleanly ABOVE the wooden chair plank!)
                        float rawZ = sa * backZ * pleat;
                        float flatZ = Mathf.Max(-0.070f, rawZ * 0.56f);
                        float zoneMask = Mathf.Sin(Mathf.InverseLerp(0.52f, 0.91f, y) * Mathf.PI);
                        pz = Mathf.Lerp(rawZ, flatZ, zoneMask);
                    }
                    else
                    {
                        pz = sa * backZ * pleat;
                    }
                    pts[r, s] = new Vector3(px, y, pz);

                    // EXACT SITTING SKINNING (using proper InverseLerp -> 0..1!):
                    // - Waist (y >= 0.90): Pelvis + Spine
                    // - Upper thigh (y = 0.56..0.90): front follows Thigh smoothly across lap;
                    //   upper-rear (sa < -0.15, y > 0.72) stays snugly anchored to Pelvis so nothing dips under chair plank!
                    // - Lower knee & calves (y < 0.56): transitions crisply to 100% Calf by y = 0.46 so lower skirt hangs STRAIGHT DOWN with shins!
                    float leftRatio = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.09f, -0.09f, px));
                    if (y >= 0.90f)
                    {
                        float sw = Mathf.InverseLerp(0.90f, 0.94f, y) * 0.25f;
                        bw[r, s] = MakeWeight2(bPelvis, 1f - sw, bSpine, sw);
                    }
                    else if (y >= 0.55f)
                    {
                        float thighW;
                        if (sa < -0.15f)
                        {
                            // Back of skirt behind hips: keep upper rear anchored to Pelvis above chair seat,
                            // blending cleanly into Thigh only closer to the back of the knee (y < 0.72)
                            thighW = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.76f, 0.56f, y));
                        }
                        else
                        {
                            // Front & sides: follow Thigh rapidly across the lap (0.90 -> 0.80)
                            thighW = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.90f, 0.80f, y));
                            if (sa > 0.15f) thighW = Mathf.Clamp01(thighW + 0.12f);
                        }
                        float pelW = 1f - thighW;
                        bw[r, s] = MakeWeight3(bPelvis, pelW, bLThigh, thighW * leftRatio, bRThigh, thighW * (1f - leftRatio));
                    }
                    else
                    {
                        // Crisp knee transition: 0% calf at y=0.55 -> 100% calf at y<=0.45 so lower skirt hangs straight down around shins!
                        float calfW = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 0.45f, y));
                        int th = leftRatio >= 0.5f ? bLThigh : bRThigh;
                        int cf = leftRatio >= 0.5f ? bLCalf : bRCalf;
                        int oppCf = leftRatio >= 0.5f ? bRCalf : bLCalf;
                        float centerBlend = 1f - Mathf.Abs(leftRatio * 2f - 1f);
                        bw[r, s] = MakeWeight3(th, 1f - calfW, cf, calfW * (1f - centerBlend * 0.45f), oppCf, calfW * centerBlend * 0.45f);
                    }
                }
            }

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            var weights = new List<BoneWeight>();
            AddCleanOuterGrid(verts, uvs, tris, weights, pts, bw, rows, segs, uScale: 2f, vScale: 1f, flipWinding: false);
            AddSeparateOffsetBackGrid(verts, uvs, tris, weights, pts, bw, rows - 3, rows, segs, offsetDist: -0.003f, uScale: 2f, vScale: 1f);
            CreateSkinnedPart("Khmer Mother Sampot Hol", "MotherKhmerSampotHol.asset", modelRoot, bones, verts, uvs, tris, weights, mat);
        }

        // =========================================================================
        // 4. SKINNED TRADITIONAL KHMER CHIGNON BUN (NO HELMET CAP ON FOREHEAD!)
        // =========================================================================

        static void BuildSkinnedKhmerHairBun(
            Transform modelRoot, Transform[] bones, Dictionary<string, int> boneMap, Material mat)
        {
            int bHead = GetBone(boneMap, "Bip01 Head");
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            var weights = new List<BoneWeight>();

            // Traditional neat rounded Khmer low chignon bun tucked cleanly at the back of Mother's head
            // (Her own realistic head scalp mesh + silver-streaked black hairline frames her forehead naturally — zero helmet!)
            Vector3 bunCenter = new(0f, 1.592f, -0.140f);
            const int bunRows = 12, bunSegs = 22;
            var bunPts = new Vector3[bunRows + 1, bunSegs + 1];
            var bunW = new BoneWeight[bunRows + 1, bunSegs + 1];
            for (int r = 0; r <= bunRows; r++)
            {
                float phi = (r / (float)bunRows) * Mathf.PI;
                for (int s = 0; s <= bunSegs; s++)
                {
                    float a = (s % bunSegs) * (Mathf.PI * 2f / bunSegs);
                    // Slightly sculpted twisted chignon contour
                    float twist = 1f + 0.04f * Mathf.Sin(a * 4f + phi * 3f);
                    bunPts[r, s] = bunCenter + new Vector3(
                        Mathf.Sin(phi) * Mathf.Cos(a) * 0.062f * twist,
                        Mathf.Cos(phi) * 0.054f * twist,
                        Mathf.Sin(phi) * Mathf.Sin(a) * 0.046f * twist);
                    bunW[r, s] = MakeWeight1(bHead);
                }
            }
            AddCleanOuterGrid(verts, uvs, tris, weights, bunPts, bunW, bunRows, bunSegs, 1f, 1f, false);

            CreateSkinnedPart("Khmer Mother Hair Bun", "MotherKhmerHairBun.asset", modelRoot, bones, verts, uvs, tris, weights, mat);
        }

        // =========================================================================
        // 4B. SEAMLESS ANATOMICAL LOWER LEG, ANKLE & BARE CAMBODIAN FEET (1 CONTINUOUS MESH!)
        // =========================================================================

        static void BuildSkinnedBareKhmerFeet(Transform modelRoot, Transform[] bones, Dictionary<string, int> boneMap)
        {
            GenerateBareFeetTextures(out var feetTex, out var feetNorm);
            var feetMat = LoadOrCreateMat("MotherKhmerBareFeet.mat", Shader.Find("Standard"));
            feetMat.SetFloat("_Mode", 0f);
            feetMat.DisableKeyword("_ALPHATEST_ON");
            feetMat.DisableKeyword("_ALPHABLEND_ON");
            feetMat.renderQueue = -1;
            feetMat.SetTexture("_MainTex", feetTex);
            if (feetNorm)
            {
                feetMat.SetTexture("_BumpMap", feetNorm);
                feetMat.EnableKeyword("_NORMALMAP");
                feetMat.SetFloat("_BumpScale", 0.35f);
            }
            feetMat.color = Color.white;
            feetMat.SetFloat("_Glossiness", 0.11f);
            feetMat.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(feetMat);

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            var weights = new List<BoneWeight>();

            // Build BOTH Left (side=-1) and Right (side=+1) seamless anatomical lower legs + bare feet
            for (int fIdx = 0; fIdx < 2; fIdx++)
            {
                float side = fIdx == 0 ? -1f : 1f;
                int bCalf = GetBone(boneMap, fIdx == 0 ? "Bip01 L Calf" : "Bip01 R Calf");
                int bFoot = GetBone(boneMap, fIdx == 0 ? "Bip01 L Foot" : "Bip01 R Foot");
                int bToe = GetBone(boneMap, fIdx == 0 ? "Bip01 L Toe0" : "Bip01 R Toe0");

                Vector3 anklePos = new(side * 0.1184f, 0.0997f, -0.0625f);
                Vector3 ballPos = new(side * 0.1520f, 0.0024f, 0.0687f);
                Vector3 footDir = new Vector3(ballPos.x - anklePos.x, 0f, ballPos.z - anklePos.z).normalized;
                Vector3 footRight = Vector3.Cross(Vector3.up, footDir).normalized; // Strictly RH positive for outward normals
                Vector3 footOrigin = new(anklePos.x, 0f, anklePos.z);

                // --- PART 1: SINGLE CONTINUOUS SEAMLESS LOFT from Mid-Calf -> Achilles & Ankle Bones -> Heel -> Arch & Instep -> Forefoot Ball! ---
                // Zero separate ankle cylinder! Every vertex shares welded smooth normals around the entire 90-deg ankle bend.
                const int legRows = 28, legSegs = 24;
                var pts = new Vector3[legRows + 1, legSegs + 1];
                var bw = new BoneWeight[legRows + 1, legSegs + 1];

                for (int r = 0; r <= legRows; r++)
                {
                    float t = r / (float)legRows; // 0.0 = mid-calf (y=0.205), 0.42 = ankle bend, 1.0 = forefoot ball (fwd=+0.132)

                    // Smoothly sweeping centerline & rotating ring orientation (pitch 0 -> 90 deg)
                    float pitchRad;
                    Vector3 center;
                    float rLat, rFront, rBack;

                    if (t <= 0.34f)
                    {
                        // Lower ankle shaft tucked cleanly inside the Sampot Hol hem (zero poke-through behind skirt!)
                        float u = t / 0.34f;
                        float y = Mathf.Lerp(0.162f, 0.080f, u);
                        float fwd = Mathf.Lerp(-0.002f, 0.002f, u);
                        pitchRad = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.22f, 0.34f, t)) * (16f * Mathf.Deg2Rad);
                        center = footOrigin + footDir * fwd + Vector3.up * y;
                        rLat = Mathf.Lerp(0.034f, 0.029f, Mathf.SmoothStep(0f, 1f, u));
                        rFront = Mathf.Lerp(0.036f, 0.034f, Mathf.SmoothStep(0f, 1f, u));
                        rBack = Mathf.Lerp(0.035f, 0.034f, Mathf.SmoothStep(0f, 1f, u));
                    }
                    else if (t <= 0.62f)
                    {
                        // Seamless curved ankle-to-heel-to-instep bend (ZERO step seam!)
                        float u = (t - 0.34f) / 0.28f;
                        float s = Mathf.SmoothStep(0f, 1f, u);
                        pitchRad = Mathf.Lerp(16f, 90f, s) * Mathf.Deg2Rad;

                        float fwd = Mathf.Lerp(0.002f, 0.046f, Mathf.Pow(u, 1.15f));
                        float y = Mathf.Lerp(0.080f, 0.024f, Mathf.Pow(u, 0.82f));
                        center = footOrigin + footDir * fwd + Vector3.up * y;

                        rLat = Mathf.Lerp(0.029f, 0.031f, s) + Mathf.Sin(u * Mathf.PI) * 0.003f;
                        rFront = Mathf.Lerp(0.034f, 0.029f, s) - Mathf.Sin(u * Mathf.PI) * 0.0035f;
                        rBack = Mathf.Lerp(0.034f, 0.023f, s) + Mathf.Sin(Mathf.Clamp01(u * 1.4f) * Mathf.PI) * 0.014f;
                    }
                    else
                    {
                        // Midfoot arch -> smoothly sloping dorsal instep -> flush transition into all 5 toe roots (zero overhang lip!)
                        float u = (t - 0.62f) / 0.38f;
                        pitchRad = 90f * Mathf.Deg2Rad;
                        float fwd = Mathf.Lerp(0.046f, 0.125f, u);
                        float frontClose = u > 0.86f ? Mathf.Sqrt(Mathf.Max(0.08f, 1f - Mathf.Pow((u - 0.86f) / 0.14f, 2f))) : 1f;
                        float y = Mathf.Lerp(0.024f, 0.0085f, Mathf.Pow(u, 0.88f));
                        float latShift = side * Mathf.Lerp(0f, 0.0015f, u);
                        center = footOrigin + footDir * fwd + footRight * latShift + Vector3.up * y;

                        rLat = Mathf.Lerp(0.031f, 0.0385f, Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, u * 1.10f))) * frontClose;
                        rFront = Mathf.Lerp(0.029f, 0.0082f, Mathf.Pow(u, 0.72f)) * frontClose;
                        rBack = Mathf.Lerp(0.023f, 0.0072f, u) * frontClose;
                    }

                    // Local ring basis: R = footRight, F = front/dorsal axis rotating from +footDir -> +Up
                    Vector3 fAxis = footDir * Mathf.Cos(pitchRad) + Vector3.up * Mathf.Sin(pitchRad);

                    // Smooth bone weights: Calf above ankle -> Foot across ankle/midfoot -> Toe0 blend at very front ball
                    BoneWeight ringW;
                    if (t < 0.42f)
                    {
                        float fw = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.16f, 0.40f, t));
                        ringW = MakeWeight2(bCalf, 1f - fw, bFoot, fw);
                    }
                    else
                    {
                        float tw = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.84f, 1.00f, t)) * 0.45f;
                        ringW = MakeWeight2(bFoot, 1f - tw, bToe, tw);
                    }

                    for (int c = 0; c <= legSegs; c++)
                    {
                        float a = (c % legSegs) * (Mathf.PI * 2f / legSegs);
                        float ca = Mathf.Cos(a);
                        float sa = Mathf.Sin(a);

                        float rF = sa >= 0f ? rFront : rBack;
                        float localLat = ca * rLat;
                        float localF = sa * rF;

                        // Anatomical Achilles tendon pinch behind slim ankle (t in [0.18..0.44], back side sa < -0.2)
                        if (t > 0.16f && t < 0.46f && sa < -0.15f)
                        {
                            float achMask = Mathf.Sin(Mathf.InverseLerp(0.16f, 0.46f, t) * Mathf.PI) * Mathf.Clamp01((-sa - 0.15f) / 0.85f);
                            localLat *= (1f - achMask * 0.22f);
                        }

                        // Subtle organic medial (inner) & lateral (outer) ankle bone bumps (malleoli)
                        if (t > 0.28f && t < 0.50f && Mathf.Abs(ca) > 0.65f)
                        {
                            bool isInner = (ca * side) < 0f;
                            float peakT = isInner ? 0.36f : 0.40f;
                            float bump = Mathf.Exp(-Mathf.Pow((t - peakT) / 0.045f, 2f)) * Mathf.Clamp01((Mathf.Abs(ca) - 0.65f) / 0.35f);
                            localLat += Mathf.Sign(ca) * bump * 0.0038f;
                        }

                        Vector3 pos = center + footRight * localLat + fAxis * localF;

                        // Curve the forefoot smoothly along the natural diagonal human metatarsal line
                        // AND slope the dorsal height down gently toward the outer pinky toe so ZERO dark lip overhangs toes 3-5!
                        if (t > 0.62f)
                        {
                            float uFore = (t - 0.62f) / 0.38f;
                            float outerSide = Mathf.Clamp01(ca * side); // 0 on inner big-toe side -> 1 on outer pinky side
                            float diagPull = outerSide * 0.026f * Mathf.SmoothStep(0f, 1f, uFore);
                            pos -= footDir * diagPull;
                            float pinkyRound = outerSide * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.62f, 1.00f, uFore));
                            pos -= footRight * (side * pinkyRound * 0.009f);
                            // Smooth dorsal height slope matching big toe -> pinky toe height cleanly
                            if (sa > 0f)
                                pos.y -= outerSide * sa * Mathf.SmoothStep(0f, 1f, uFore) * 0.0055f;
                        }

                        // Ground the heel & sole flat on the wooden floor (y >= 0.0015m) with a natural subtle medial arch lift
                        if (t > 0.42f)
                        {
                            float innerArch = Mathf.Clamp01(-ca * side) * Mathf.Clamp01(-sa)
                                            * Mathf.Sin(Mathf.InverseLerp(0.56f, 0.88f, t) * Mathf.PI);
                            float floorY = 0.0015f + innerArch * 0.0065f;
                            if (pos.y < floorY) pos.y = floorY;
                        }

                        pts[r, c] = pos;
                        bw[r, c] = ringW;
                    }
                }
                AddCleanOuterGrid(verts, uvs, tris, weights, pts, bw, legRows, legSegs, uScale: 0.62f, vScale: 0.90f, flipWinding: false);

                // --- PART 2: CLOSELY-NESTLED, ORGANICALLY BLENDED 5 REAL HUMAN TOES (NO TOY GAPS, SUBTLE NATURAL NAILS!) ---
                // Adjacent toes touch snugly side-by-side and emerge smoothly from inside the rounded forefoot ball!
                float[] toeLatOut  = { -0.0272f, -0.0102f,  0.0034f,  0.0158f,  0.0270f };
                float[] toeStartF  = {  0.118f,   0.121f,   0.119f,   0.114f,   0.106f  };
                float[] toeLen     = {  0.045f,   0.040f,   0.035f,   0.029f,   0.023f  };
                float[] toeRx      = {  0.0110f,  0.0074f,  0.0068f,  0.0063f,  0.0057f };
                float[] toeRy      = {  0.0086f,  0.0068f,  0.0064f,  0.0060f,  0.0054f };

                for (int tIdx = 0; tIdx < 5; tIdx++)
                {
                    const int tRows = 8, tSegs = 12;
                    var tPts = new Vector3[tRows + 1, tSegs + 1];
                    var tBw = new BoneWeight[tRows + 1, tSegs + 1];

                    float latCenter = side * toeLatOut[tIdx];
                    float s0 = toeStartF[tIdx];
                    float len = toeLen[tIdx];
                    float rx0 = toeRx[tIdx];
                    float ry0 = toeRy[tIdx];

                    for (int r = 0; r <= tRows; r++)
                    {
                        float u = r / (float)tRows;
                        float fwd = s0 + u * len;
                        // Slightly wider blended base merging organically into forefoot + smooth rounded human toe tip
                        float baseFlare = u < 0.25f ? Mathf.Lerp(1.18f, 1.0f, u / 0.25f) : 1.0f;
                        float tipCap = u > 0.70f ? Mathf.Sqrt(Mathf.Max(0.01f, 1f - Mathf.Pow((u - 0.70f) / 0.30f, 2f))) : 1f;
                        float rx = rx0 * baseFlare * tipCap;
                        float ry = ry0 * (u < 0.25f ? Mathf.Lerp(1.12f, 1.0f, u / 0.25f) : 1f) * tipCap;
                        // Gentle inward anatomical curve on outer toes (3rd, 4th, pinky)
                        float curveIn = (tIdx >= 2 ? -side * (tIdx - 1) * 0.0014f * u * u : 0f);
                        float cy = Mathf.Max(ry + 0.001f, 0.0015f + ry0 * Mathf.Lerp(1.04f, 0.90f, u));
                        float toeBoneW = Mathf.SmoothStep(0.30f, 1f, u);
                        BoneWeight bwT = MakeWeight2(bFoot, 1f - toeBoneW, bToe, toeBoneW);

                        for (int c = 0; c <= tSegs; c++)
                        {
                            float a = (c % tSegs) * (Mathf.PI * 2f / tSegs);
                            float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                            float py = Mathf.Max(0.0015f, cy + sa * ry);
                            tPts[r, c] = footOrigin + footDir * fwd + footRight * (latCenter + curveIn + ca * rx) + Vector3.up * py;
                            tBw[r, c] = bwT;
                        }
                    }
                    AddCleanOuterGrid(verts, uvs, tris, weights, tPts, tBw, tRows, tSegs, uScale: 0.62f, vScale: 0.85f, flipWinding: false);

                    // --- SUBTLE, FLUSH, NATURAL SKIN-BLENDED TOENAIL on each toe tip (low-contrast, realistic!) ---
                    const int nRows = 4, nCols = 6;
                    var nPts = new Vector3[nRows + 1, nCols + 1];
                    var nBw = new BoneWeight[nRows + 1, nCols + 1];
                    float nailStart = s0 + len * 0.60f;
                    float nailEnd = s0 + len * 0.91f;
                    float nailHalfW = rx0 * 0.56f;
                    float curveInNail = (tIdx >= 2 ? -side * (tIdx - 1) * 0.0011f : 0f);
                    BoneWeight bwNail = MakeWeight1(bToe);

                    for (int r = 0; r <= nRows; r++)
                    {
                        float nv = r / (float)nRows;
                        float fwd = Mathf.Lerp(nailStart, nailEnd, nv);
                        float tipRound = Mathf.Sin(Mathf.Clamp01((1f - nv) * 3.5f + 0.15f) * Mathf.PI * 0.5f);
                        float wCur = nailHalfW * tipRound;
                        float topBase = 0.0015f + ry0 * Mathf.Lerp(1.88f, 1.66f, nv);
                        for (int c = 0; c <= nCols; c++)
                        {
                            float nu = (c / (float)nCols) * 2f - 1f;
                            float archY = Mathf.Sqrt(Mathf.Max(0f, 1f - nu * nu * 0.65f)) * (ry0 * 0.12f);
                            float py = topBase + archY + 0.0004f;
                            nPts[r, c] = footOrigin + footDir * fwd + footRight * (latCenter + curveInNail + nu * wCur) + Vector3.up * py;
                            nBw[r, c] = bwNail;
                        }
                    }
                    int nBase = verts.Count;
                    for (int r = 0; r <= nRows; r++)
                        for (int c = 0; c <= nCols; c++)
                        {
                            verts.Add(nPts[r, c]);
                            uvs.Add(new Vector2(Mathf.Lerp(0.78f, 0.96f, c / (float)nCols), Mathf.Lerp(0.10f, 0.90f, r / (float)nRows)));
                            weights.Add(nBw[r, c]);
                        }
                    int nStride = nCols + 1;
                    for (int r = 0; r < nRows; r++)
                        for (int c = 0; c < nCols; c++)
                        {
                            int i00 = nBase + r * nStride + c, i10 = i00 + nStride, i11 = i10 + 1, i01 = i00 + 1;
                            tris.Add(i00); tris.Add(i10); tris.Add(i11);
                            tris.Add(i00); tris.Add(i11); tris.Add(i01);
                        }
                }
            }

            CreateSkinnedPart("Khmer Mother Bare Feet", "MotherKhmerBareFeet.asset", modelRoot, bones, verts, uvs, tris, weights, feetMat);
        }

        static void GenerateBareFeetTextures(out Texture2D colorTex, out Texture2D normalTex)
        {
            const int size = 512;
            var px = new Color[size * size];
            var hMap = new float[size * size];

            for (int y = 0; y < size; y++)
            {
                float v = y / (float)(size - 1);
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)(size - 1);
                    int idx = y * size + x;
                    // Smooth, clean natural mature skin grain (NO dark pinpoint speckle dots!)
                    float broad = (Mathf.PerlinNoise(u * 8f + 2.1f, v * 8f + 3.4f) - 0.5f) * 0.032f;
                    float fine = (Mathf.PerlinNoise(u * 65f + 1.3f, v * 65f + 4.7f) - 0.5f) * 0.020f;

                    if (u >= 0.74f)
                    {
                        // Very subtle, natural bare-skin-blended aged toenail (NOT bright chalky white!)
                        float cuticle = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.06f, 0.24f, v));
                        Color nail = new(
                            Mathf.Clamp01(0.495f + fine * 0.5f - cuticle * 0.09f),
                            Mathf.Clamp01(0.345f + fine * 0.4f - cuticle * 0.07f),
                            Mathf.Clamp01(0.242f + fine * 0.3f - cuticle * 0.06f),
                            1f);
                        px[idx] = nail;
                        hMap[idx] = -cuticle * 0.08f;
                    }
                    else
                    {
                        // Exact face/hand-matched warm weathered Cambodian olive-tan skin!
                        Color skin = new(
                            Mathf.Clamp01(0.452f + broad + fine),
                            Mathf.Clamp01(0.295f + (broad + fine) * 0.85f),
                            Mathf.Clamp01(0.200f + (broad + fine) * 0.72f),
                            1f);
                        px[idx] = skin;
                        hMap[idx] = fine * 0.45f;
                    }
                }
            }

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            tex.SetPixels(px);
            tex.Apply();
            colorTex = SaveTextureAsset(tex, "MotherKhmerBareFeet_Color.png");

            var nTex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            var nPx = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                int ym = Mathf.Max(0, y - 1), yp = Mathf.Min(size - 1, y + 1);
                for (int x = 0; x < size; x++)
                {
                    int xm = Mathf.Max(0, x - 1), xp = Mathf.Min(size - 1, x + 1);
                    float dx = (hMap[y * size + xp] - hMap[y * size + xm]) * 1.8f;
                    float dy = (hMap[yp * size + x] - hMap[ym * size + x]) * 1.8f;
                    Vector3 n = new Vector3(-dx, -dy, 1f).normalized;
                    nPx[y * size + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                }
            }
            nTex.SetPixels(nPx);
            nTex.Apply();
            normalTex = SaveNormalAsset(nTex, "MotherKhmerBareFeet_Normal.png");
        }

        // =========================================================================
        // 5. CLEAN SEPARATE-SURFACE MESH & SKINNING HELPERS
        // =========================================================================

        static void AddCleanOuterGrid(
            List<Vector3> verts, List<Vector2> uvs, List<int> tris, List<BoneWeight> weights,
            Vector3[,] pts, BoneWeight[,] bw, int rows, int cols, float uScale, float vScale, bool flipWinding)
        {
            int baseIdx = verts.Count;
            for (int r = 0; r <= rows; r++)
            {
                float v = (r / (float)rows) * vScale;
                for (int c = 0; c <= cols; c++)
                {
                    verts.Add(pts[r, c]);
                    uvs.Add(new Vector2((c / (float)cols) * uScale, v));
                    weights.Add(bw[r, c]);
                }
            }
            int stride = cols + 1;
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < cols; c++)
                {
                    int i00 = baseIdx + r * stride + c, i10 = i00 + stride, i11 = i10 + 1, i01 = i00 + 1;
                    if (!flipWinding) { tris.Add(i00); tris.Add(i01); tris.Add(i11); tris.Add(i00); tris.Add(i11); tris.Add(i10); }
                    else { tris.Add(i00); tris.Add(i11); tris.Add(i01); tris.Add(i00); tris.Add(i10); tris.Add(i11); }
                }
        }

        static void AddSeparateOffsetBackGrid(
            List<Vector3> verts, List<Vector2> uvs, List<int> tris, List<BoneWeight> weights,
            Vector3[,] pts, BoneWeight[,] bw, int rowStart, int rowEnd, int cols, float offsetDist, float uScale, float vScale)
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
                    Vector3 nrm = Vector3.Cross(pts[r, cn] - pts[r, cp], pts[rn, c] - pts[rp, c]);
                    nrm = nrm.sqrMagnitude > 1e-10f ? nrm.normalized : Vector3.forward;
                    verts.Add(pts[r, c] + nrm * offsetDist);
                    uvs.Add(new Vector2((c / (float)cols) * uScale, v));
                    weights.Add(bw[r, c]);
                }
            }
            int stride = cols + 1;
            for (int r = 0; r < subRows; r++)
                for (int c = 0; c < cols; c++)
                {
                    int i00 = baseIdx + r * stride + c, i10 = i00 + stride, i11 = i10 + 1, i01 = i00 + 1;
                    tris.Add(i00); tris.Add(i11); tris.Add(i01);
                    tris.Add(i00); tris.Add(i10); tris.Add(i11);
                }
        }

        static int GetBone(Dictionary<string, int> map, string name) => map.TryGetValue(name, out int idx) ? idx : 0;
        static BoneWeight MakeWeight1(int b0) => new() { boneIndex0 = b0, weight0 = 1f };
        static BoneWeight MakeWeight2(int b0, float w0, int b1, float w1)
        {
            if (w1 > w0) { (b0, b1) = (b1, b0); (w0, w1) = (w1, w0); }
            float s = w0 + w1; return s <= 1e-5f ? MakeWeight1(b0) : new BoneWeight { boneIndex0 = b0, weight0 = w0 / s, boneIndex1 = b1, weight1 = w1 / s };
        }
        static BoneWeight MakeWeight3(int b0, float w0, int b1, float w1, int b2, float w2)
        {
            // Sort strictly descending so Unity's BoneWeight validation (weight0 + weight1 > 0) always passes with 0 warnings
            if (w1 > w0) { (b0, b1) = (b1, b0); (w0, w1) = (w1, w0); }
            if (w2 > w1) { (b1, b2) = (b2, b1); (w1, w2) = (w2, w1); }
            if (w1 > w0) { (b0, b1) = (b1, b0); (w0, w1) = (w1, w0); }
            float s = w0 + w1 + w2;
            return s <= 1e-5f ? MakeWeight1(b0) : new BoneWeight { boneIndex0 = b0, weight0 = w0 / s, boneIndex1 = b1, weight1 = w1 / s, boneIndex2 = b2, weight2 = w2 / s };
        }

        static void CreateSkinnedPart(
            string goName, string meshFile, Transform modelRoot, Transform[] bones,
            List<Vector3> verts, List<Vector2> uvs, List<int> tris, List<BoneWeight> weights, Material mat)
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
            mesh.SetVertices(verts); mesh.SetUVs(0, uvs); mesh.SetTriangles(tris, 0);
            mesh.boneWeights = weights.ToArray(); mesh.bindposes = bindposes;
            mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
            mesh = SaveMesh(mesh, meshFile);

            var smr = go.AddComponent<SkinnedMeshRenderer>();
            smr.sharedMesh = mesh; smr.bones = bones;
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
            if (AssetDatabase.LoadAssetAtPath<Mesh>(path) != null) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(m, path);
            EditorUtility.SetDirty(m);
            return m;
        }

        static void DeleteAssetIfExists(string path)
        {
            if (AssetDatabase.LoadAssetAtPath<Object>(path) != null) AssetDatabase.DeleteAsset(path);
        }
    }
}
