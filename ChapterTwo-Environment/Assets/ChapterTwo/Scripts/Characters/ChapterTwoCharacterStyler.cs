using System.Collections.Generic;
using ThatNight.ChapterOne;
using UnityEngine;

namespace ThatNight.ChapterTwo
{
    public enum ChapterTwoCharStyle
    {
        Protagonist,
        TeamLeader,
        Coworker1_Male,
        Coworker2_Female,
        OfficeStaff_Male,
        OfficeStaff_Female,
        SecurityGuard,
        AuntMother
    }

    /// <summary>
    /// Styles Chapter 2 characters (Protagonist, Team Leader, Coworkers, Office Investigators, Guard)
    /// using the exact same Male_Adult_01 / Female_Adult_01 82-bone Bip01 models and KhmerCharacterCloth shader
    /// as Chapter 1, with dedicated 2006 Investigation Department textures, spectacles, watches, and hairstyles.
    /// </summary>
    public static class ChapterTwoCharacterStyler
    {
        const string AccGroupName = "Ch2StyleAccessories";
        static Shader cachedClothShader;

        public static void ApplyStyle(GameObject root, ChapterTwoCharStyle style, List<Material> trackMats = null)
        {
            if (!root) return;

            // Remove old accessories cleanly
            var old = new List<GameObject>();
            foreach (var tr in root.GetComponentsInChildren<Transform>(true))
                if (tr && tr.name == AccGroupName) old.Add(tr.gameObject);
            foreach (var go in old) Object.Destroy(go);
            KhmerRoyalGarmentBuilder.RemoveExistingGarments(root.transform);

            bool isFemale = style == ChapterTwoCharStyle.Coworker2_Female
                         || style == ChapterTwoCharStyle.OfficeStaff_Female
                         || style == ChapterTwoCharStyle.AuntMother;
            string texKey = style switch
            {
                ChapterTwoCharStyle.Protagonist        => "Protagonist",
                ChapterTwoCharStyle.TeamLeader         => "TeamLeader",
                ChapterTwoCharStyle.Coworker1_Male     => "Coworker1",
                ChapterTwoCharStyle.Coworker2_Female   => "Coworker2",
                ChapterTwoCharStyle.OfficeStaff_Male   => "OfficeStaffM",
                ChapterTwoCharStyle.OfficeStaff_Female => "OfficeStaffF",
                ChapterTwoCharStyle.SecurityGuard      => "OfficeStaffM",
                ChapterTwoCharStyle.AuntMother         => "AuntMother",
                _                                      => "OfficeStaffM"
            };

            root.transform.localScale = style switch
            {
                ChapterTwoCharStyle.Protagonist        => new Vector3(1.01f, 1.02f, 1.01f),
                ChapterTwoCharStyle.TeamLeader         => new Vector3(1.06f, 1.01f, 1.06f),
                ChapterTwoCharStyle.Coworker1_Male     => new Vector3(0.98f, 0.99f, 0.98f),
                ChapterTwoCharStyle.Coworker2_Female   => new Vector3(0.94f, 0.96f, 0.94f),
                ChapterTwoCharStyle.OfficeStaff_Male   => new Vector3(1.00f, 0.98f, 1.00f),
                ChapterTwoCharStyle.OfficeStaff_Female => new Vector3(0.95f, 0.95f, 0.95f),
                ChapterTwoCharStyle.SecurityGuard      => new Vector3(1.04f, 1.00f, 1.04f),
                ChapterTwoCharStyle.AuntMother         => new Vector3(0.96f, 0.96f, 0.96f),
                _                                      => Vector3.one
            };

            Texture2D bodyTex = Resources.Load<Texture2D>($"ChapterTwo/Characters/{texKey}_Body");
            Texture2D headTex = Resources.Load<Texture2D>($"ChapterTwo/Characters/{texKey}_Head");
            Texture2D skirtTex = isFemale ? Resources.Load<Texture2D>($"ChapterTwo/Characters/{texKey}_Skirt") : null;
            Texture2D customHeadNorm = style == ChapterTwoCharStyle.AuntMother ? Resources.Load<Texture2D>("ChapterTwo/Characters/AuntMother_HeadNormal") : null;
            Texture2D customBodyNorm = style == ChapterTwoCharStyle.AuntMother ? Resources.Load<Texture2D>("ChapterTwo/Characters/AuntMother_BodyNormal") : null;
            Texture2D auntHairTex    = style == ChapterTwoCharStyle.AuntMother ? Resources.Load<Texture2D>("ChapterTwo/Characters/AuntMother_HairBun") : null;

            // 1. Apply female/male refined meshes (strips Female_Adult_01 Western blonde ponytail triangles cleanly!)
            foreach (var smr in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (!smr) continue;
                string low = smr.gameObject.name.ToLowerInvariant();
                if (low.Contains("hair bun") || low.Contains("mother hair") || low.Contains("bare feet"))
                {
                    smr.enabled = false;
                    continue;
                }
                if (low.Contains("sampot"))
                {
                    if (skirtTex)
                        smr.sharedMaterial = MakeCharMat(skirtTex, null, clothMode: 2, gloss: 0.22f, bumpScale: 0f, trackMats);
                    continue;
                }
                if (smr.bones != null && smr.bones.Length >= 40)
                {
                    if (isFemale && smr.sharedMesh != null)
                        smr.sharedMesh = style == ChapterTwoCharStyle.AuntMother
                            ? StripFemaleForAuntSampot(smr, root.transform)
                            : StripFemalePonytailSubmesh(smr, root.transform);

                    var mats = smr.sharedMaterials;
                    if (mats != null && mats.Length >= 2)
                    {
                        var newMats = (Material[])mats.Clone();
                        Texture origBodyBump = customBodyNorm ? customBodyNorm : (mats[0] && mats[0].HasProperty("_BumpMap") ? mats[0].GetTexture("_BumpMap") : null);
                        Texture origHeadBump = customHeadNorm ? customHeadNorm : (mats[1] && mats[1].HasProperty("_BumpMap") ? mats[1].GetTexture("_BumpMap") : null);
                        bool keepAgeBump = style == ChapterTwoCharStyle.TeamLeader || style == ChapterTwoCharStyle.AuntMother;

                        if (bodyTex)
                            newMats[0] = MakeCharMat(bodyTex, origBodyBump, clothMode: isFemale ? 0 : 1, gloss: 0.24f, bumpScale: 0.45f, trackMats);
                        if (headTex)
                            newMats[1] = MakeCharMat(headTex, keepAgeBump ? origHeadBump : null, clothMode: 3, gloss: keepAgeBump ? 0.20f : 0.25f, bumpScale: keepAgeBump ? 0.65f : 0f, trackMats);

                        smr.sharedMaterials = newMats;
                    }
                    // Give Aunt a real 3D skinned Cambodian Sampot Hol skirt (never jeans!)
                    if (style == ChapterTwoCharStyle.AuntMother)
                    {
                        Material sampotMat = MakeCharMat(skirtTex, null, clothMode: 2, gloss: 0.18f, bumpScale: 0f, trackMats);
                        if (sampotMat) sampotMat.mainTextureScale = new Vector2(2.4f, 1.0f);
                        AttachAuntSampotSkirt(smr, root.transform, sampotMat);
                    }
                    // Give Aunt Mother modest dark village shoes matching Chapter 1; office characters get formal dress shoes!
                    KhmerRoyalGarmentBuilder.AttachWeddingShoesOnly(
                        root,
                        isFemale: isFemale,
                        shoeColor: style == ChapterTwoCharStyle.AuntMother
                            ? new Color(0.14f, 0.10f, 0.08f)
                            : new Color(0.06f, 0.055f, 0.055f),
                        tempMats: trackMats);
                }
            }

            // Head & body accessories (glasses, watch, tie clip, female modern office hair)
            Transform headBone = FindDeep(root.transform, "Bip01 Head");
            Transform chestBone = FindDeep(root.transform, "Bip01 Spine2");
            Transform lFore = FindDeep(root.transform, "Bip01 L Forearm");

            var jetHair = MakeSolidMat(new Color(0.03f, 0.025f, 0.023f), 0.18f, 0f, trackMats);
            var darkBrown = MakeSolidMat(new Color(0.07f, 0.05f, 0.038f), 0.18f, 0f, trackMats);
            var metalSilver = MakeSolidMat(new Color(0.76f, 0.78f, 0.80f), 0.82f, 0.85f, trackMats);
            var frameDark = MakeSolidMat(new Color(0.07f, 0.07f, 0.08f), 0.65f, 0.45f, trackMats);
            var leatherBlack = MakeSolidMat(new Color(0.08f, 0.07f, 0.06f), 0.35f, 0.05f, trackMats);

            if (headBone)
            {
                var hGroup = new GameObject(AccGroupName);
                hGroup.transform.SetParent(headBone, false);
                hGroup.transform.position = headBone.position;
                hGroup.transform.rotation = root.transform.rotation;

                if (style == ChapterTwoCharStyle.TeamLeader)
                {
                    AddSpectacles(hGroup.transform, frameDark);
                }
                else if (style == ChapterTwoCharStyle.Coworker2_Female)
                {
                    // Sleek chin-length Cambodian office bob haircut
                    AddMesh(hGroup.transform, "OfficeBobCap", new Vector3(0f, 0.080f, -0.004f), new Vector3(1.02f, 1.00f, 1.02f), jetHair, KhmerMeshLibrary.SculptedHairCap());
                    AddMesh(hGroup.transform, "OfficeBobShell", new Vector3(0f, 0.004f, -0.004f), Vector3.one, jetHair, KhmerMeshLibrary.SculptedBobShell());
                }
                else if (style == ChapterTwoCharStyle.OfficeStaff_Female)
                {
                    // Neat office chignon bun
                    AddMesh(hGroup.transform, "OfficeStaffCap", new Vector3(0f, 0.080f, -0.004f), Vector3.one, darkBrown, KhmerMeshLibrary.SculptedHairCap());
                    AddMesh(hGroup.transform, "OfficeStaffBun", new Vector3(0f, 0.036f, -0.116f), new Vector3(0.95f, 0.90f, 0.90f), darkBrown, KhmerMeshLibrary.SculptedHairBun());
                }
                else if (style == ChapterTwoCharStyle.AuntMother)
                {
                    // Traditional combed-back Khmer Mother low chignon bun (matte finish so porch lantern never blows out crown!)
                    var motherBunMat = MakeSolidMat(new Color(0.07f, 0.065f, 0.065f), 0.05f, 0f, trackMats);
                    if (auntHairTex) { motherBunMat.mainTexture = auntHairTex; motherBunMat.color = new Color(0.72f, 0.72f, 0.72f); }
                    AddMesh(hGroup.transform, "MotherKhmerCap", new Vector3(0f, 0.080f, -0.004f), new Vector3(1.01f, 1.00f, 1.01f), motherBunMat, KhmerMeshLibrary.SculptedHairCap());
                    AddMesh(hGroup.transform, "MotherKhmerBun", new Vector3(0f, 0.034f, -0.120f), new Vector3(1.04f, 0.98f, 0.98f), motherBunMat, KhmerMeshLibrary.SculptedHairBun());
                }
            }

            if (chestBone && (style == ChapterTwoCharStyle.TeamLeader || style == ChapterTwoCharStyle.Coworker1_Male || style == ChapterTwoCharStyle.Coworker2_Female))
            {
                var cGroup = new GameObject(AccGroupName);
                cGroup.transform.SetParent(chestBone, false);
                cGroup.transform.position = chestBone.position;
                cGroup.transform.rotation = root.transform.rotation;
                if (style == ChapterTwoCharStyle.TeamLeader || style == ChapterTwoCharStyle.Coworker1_Male)
                    AddPrim(cGroup.transform, "TieClip", new Vector3(0f, 0.02f, 0.130f), new Vector3(0.032f, 0.006f, 0.007f), metalSilver, PrimitiveType.Cube);
                if (style == ChapterTwoCharStyle.Coworker2_Female)
                {
                    // Sleek 2014 office department clip-on ID badge on lapel
                    var badgeWhite = MakeSolidMat(new Color(0.94f, 0.95f, 0.97f), 0.45f, 0.05f, trackMats);
                    var badgeBlue = MakeSolidMat(new Color(0.11f, 0.24f, 0.48f), 0.40f, 0.08f, trackMats);
                    AddPrim(cGroup.transform, "OfficeBadgeCard", new Vector3(-0.072f, 0.012f, 0.118f), new Vector3(0.044f, 0.062f, 0.006f), badgeWhite, PrimitiveType.Cube);
                    AddPrim(cGroup.transform, "OfficeBadgeBar", new Vector3(-0.072f, 0.036f, 0.120f), new Vector3(0.044f, 0.014f, 0.006f), badgeBlue, PrimitiveType.Cube);
                }
            }

            // Sleek office wristwatch on left wrist for modern 2014 office staff
            if (lFore && (style == ChapterTwoCharStyle.Protagonist || style == ChapterTwoCharStyle.TeamLeader || style == ChapterTwoCharStyle.Coworker1_Male || style == ChapterTwoCharStyle.Coworker2_Female))
            {
                var wGroup = new GameObject(AccGroupName);
                wGroup.transform.SetParent(lFore, false);
                wGroup.transform.localPosition = Vector3.zero;
                float s = style == ChapterTwoCharStyle.Coworker2_Female ? 0.82f : 1f;
                var strap = AddPrim(wGroup.transform, "WatchStrap", new Vector3(-0.212f, 0f, 0f), new Vector3(0.016f * s, 0.058f * s, 0.052f * s), leatherBlack, PrimitiveType.Cylinder);
                strap.localRotation = Quaternion.Euler(0f, 0f, 90f);
                AddPrim(wGroup.transform, "WatchDial", new Vector3(-0.212f, 0.026f * s, 0.004f), new Vector3(0.024f * s, 0.009f * s, 0.024f * s), metalSilver, PrimitiveType.Cylinder);
            }
        }

        static Mesh cachedCleanFemaleMesh;
        static Mesh cachedAuntBodyMesh;

        /// <summary>
        /// Strips ponytail and slims lower-body trouser legs so they sit cleanly inside
        /// Aunt's 3D skinned Cambodian Sampot Hol skirt without ever poking through during walking or standing.
        /// </summary>
        static Mesh StripFemaleForAuntSampot(SkinnedMeshRenderer smr, Transform modelRoot)
        {
            if (cachedAuntBodyMesh != null) return cachedAuntBodyMesh;
            var baseClean = StripFemalePonytailSubmesh(smr, modelRoot);
            var mesh = Object.Instantiate(baseClean);
            mesh.name = baseClean.name + "_AuntSampotInner";
            var verts = mesh.vertices;
            Matrix4x4 smrToM = modelRoot.worldToLocalMatrix * smr.transform.localToWorldMatrix;
            Matrix4x4 mToSmr = smr.transform.worldToLocalMatrix * modelRoot.localToWorldMatrix;

            for (int i = 0; i < verts.Length; i++)
            {
                Vector3 p = smrToM.MultiplyPoint3x4(verts[i]);
                if (p.y >= 0.14f && p.y <= 0.90f && Mathf.Abs(p.x) < 0.24f)
                {
                    float blend = Mathf.SmoothStep(0.14f, 0.22f, p.y) * Mathf.SmoothStep(0.90f, 0.84f, p.y);
                    float shrink = Mathf.Lerp(1f, 0.82f, blend);
                    p.x *= shrink;
                    p.z = (p.z + 0.01f) * shrink - 0.01f;
                    verts[i] = mToSmr.MultiplyPoint3x4(p);
                }
            }
            mesh.vertices = verts;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            cachedAuntBodyMesh = mesh;
            return mesh;
        }

        /// <summary>
        /// Builds and attaches a real 3D skinned Cambodian Sampot Hol tube skirt directly onto
        /// Aunt's Bip01 skeleton using exact bindposes so it drapes and animates naturally while standing or walking.
        /// </summary>
        static void AttachAuntSampotSkirt(SkinnedMeshRenderer baseSmr, Transform modelRoot, Material sampotMat)
        {
            if (!baseSmr || !baseSmr.sharedMesh || baseSmr.bones == null || !sampotMat) return;
            var bones = baseSmr.bones;
            var boneMap = new Dictionary<string, int>(bones.Length);
            for (int i = 0; i < bones.Length; i++)
                if (bones[i] && !boneMap.ContainsKey(bones[i].name)) boneMap[bones[i].name] = i;

            int GetB(string n, int fallback = 0) => boneMap.TryGetValue(n, out int idx) ? idx : fallback;
            int bPelvis = GetB("Bip01 Pelvis", 0);
            int bSpine  = GetB("Bip01 Spine", bPelvis);
            int bLThigh = GetB("Bip01 L Thigh", bPelvis);
            int bRThigh = GetB("Bip01 R Thigh", bPelvis);
            int bLCalf  = GetB("Bip01 L Calf", bLThigh);
            int bRCalf  = GetB("Bip01 R Calf", bRThigh);

            Matrix4x4 mToSmr = baseSmr.transform.worldToLocalMatrix * modelRoot.localToWorldMatrix;

            const int rows = 24, segs = 40;
            var pts = new Vector3[rows + 1, segs + 1];
            var bw  = new BoneWeight[rows + 1, segs + 1];

            for (int r = 0; r <= rows; r++)
            {
                float u = r / (float)rows;
                float y = Mathf.Lerp(0.945f, 0.145f, u);
                float hipCurve = Mathf.Sin(Mathf.Clamp01(u * 2.8f) * Mathf.PI) * 0.018f;
                float rx = Mathf.Lerp(0.168f, 0.192f, Mathf.SmoothStep(0f, 1f, u)) + hipCurve;
                float frontZ = y >= 0.50f
                    ? Mathf.Lerp(0.118f, 0.104f, Mathf.InverseLerp(0.945f, 0.50f, y))
                    : Mathf.Lerp(0.104f, 0.098f, Mathf.InverseLerp(0.50f, 0.145f, y));
                float backZ = y >= 0.50f
                    ? Mathf.Lerp(0.148f, 0.128f, Mathf.InverseLerp(0.945f, 0.50f, y))
                    : Mathf.Lerp(0.128f, 0.144f, Mathf.InverseLerp(0.50f, 0.145f, y));

                for (int s = 0; s <= segs; s++)
                {
                    int si = s % segs;
                    float a = si * (Mathf.PI * 2f / segs);
                    float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                    // Traditional Cambodian wrapped front overlap seam + subtle woven silk drape pleats
                    float pleat = 1f + 0.009f * Mathf.Sin(a * 10f) * u;
                    float wrapOverlap = (sa > 0.45f && ca > 0.02f && ca < 0.35f) ? 0.008f * Mathf.Sin(Mathf.InverseLerp(0.02f, 0.35f, ca) * Mathf.PI) : 0f;
                    float px = ca * rx * pleat;
                    float pz = (sa >= 0f ? sa * frontZ : sa * backZ) * pleat + wrapOverlap - 0.008f;
                    pts[r, s] = new Vector3(px, y, pz);

                    float leftRatio = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.09f, -0.09f, px));
                    if (y >= 0.88f)
                    {
                        float sw = Mathf.InverseLerp(0.88f, 0.945f, y) * 0.25f;
                        bw[r, s] = new BoneWeight { boneIndex0 = bPelvis, weight0 = 1f - sw, boneIndex1 = bSpine, weight1 = sw };
                    }
                    else if (y >= 0.52f)
                    {
                        float thighW = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.88f, 0.58f, y)) * 0.78f;
                        bw[r, s] = new BoneWeight
                        {
                            boneIndex0 = bPelvis, weight0 = 1f - thighW,
                            boneIndex1 = bLThigh, weight1 = thighW * leftRatio,
                            boneIndex2 = bRThigh, weight2 = thighW * (1f - leftRatio)
                        };
                    }
                    else
                    {
                        float calfW = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.52f, 0.36f, y));
                        int th = leftRatio >= 0.5f ? bLThigh : bRThigh;
                        int cf = leftRatio >= 0.5f ? bLCalf : bRCalf;
                        int opp = leftRatio >= 0.5f ? bRCalf : bLCalf;
                        float mid = 1f - Mathf.Abs(leftRatio * 2f - 1f);
                        bw[r, s] = new BoneWeight
                        {
                            boneIndex0 = th, weight0 = 1f - calfW,
                            boneIndex1 = cf, weight1 = calfW * (1f - mid * 0.45f),
                            boneIndex2 = opp, weight2 = calfW * mid * 0.45f
                        };
                    }
                }
            }

            var verts = new List<Vector3>((rows + 1) * (segs + 1) * 2);
            var uvs = new List<Vector2>((rows + 1) * (segs + 1) * 2);
            var tris = new List<int>(rows * segs * 12);
            var weights = new List<BoneWeight>((rows + 1) * (segs + 1) * 2);

            void AddShell(int rStart, int rEnd, float normalOff, bool flip)
            {
                int baseV = verts.Count;
                int countR = rEnd - rStart;
                for (int r = rStart; r <= rEnd; r++)
                {
                    float vCoord = 1f - (r / (float)rows);
                    for (int s = 0; s <= segs; s++)
                    {
                        Vector3 p = pts[r, s];
                        if (Mathf.Abs(normalOff) > 1e-5f)
                        {
                            Vector3 radial = new Vector3(p.x, 0f, p.z).normalized;
                            p += radial * normalOff;
                        }
                        verts.Add(mToSmr.MultiplyPoint3x4(p));
                        uvs.Add(new Vector2(s / (float)segs, vCoord));
                        weights.Add(bw[r, s]);
                    }
                }
                int stride = segs + 1;
                for (int r = 0; r < countR; r++)
                for (int s = 0; s < segs; s++)
                {
                    int i0 = baseV + r * stride + s;
                    int i1 = i0 + 1;
                    int i2 = i0 + stride;
                    int i3 = i2 + 1;
                    if (!flip) { tris.Add(i0); tris.Add(i1); tris.Add(i2); tris.Add(i1); tris.Add(i3); tris.Add(i2); }
                    else       { tris.Add(i0); tris.Add(i2); tris.Add(i1); tris.Add(i1); tris.Add(i2); tris.Add(i3); }
                }
            }

            AddShell(0, rows, 0f, false);
            AddShell(rows - 4, rows, -0.004f, true);

            var skirtMesh = new Mesh { name = "AuntKhmerSampotHol" };
            skirtMesh.SetVertices(verts);
            skirtMesh.SetUVs(0, uvs);
            skirtMesh.SetTriangles(tris, 0);
            skirtMesh.boneWeights = weights.ToArray();
            skirtMesh.bindposes = baseSmr.sharedMesh.bindposes;
            skirtMesh.RecalculateNormals();
            skirtMesh.RecalculateBounds();

            var go = new GameObject(AccGroupName);
            go.transform.SetParent(baseSmr.transform.parent, false);
            go.transform.localPosition = baseSmr.transform.localPosition;
            go.transform.localRotation = baseSmr.transform.localRotation;
            go.transform.localScale = baseSmr.transform.localScale;
            var smr = go.AddComponent<SkinnedMeshRenderer>();
            smr.sharedMesh = skirtMesh;
            smr.bones = bones;
            smr.rootBone = baseSmr.rootBone;
            smr.sharedMaterial = sampotMat;
            smr.updateWhenOffscreen = true;
            smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            smr.receiveShadows = true;
        }

        /// <summary>
        /// Strips BOTH the solid hanging Western ponytail tail (Submesh 1: z &lt; -0.125, y &lt; 1.635)
        /// AND the back blonde ponytail alpha cards (Submesh 2: z &lt; -0.015) from Female_Adult_01
        /// in exact model-root space (verified identical to Chapter 1's KhmerMotherBuilder),
        /// while preserving front eyelashes cleanly!
        /// </summary>
        static Mesh StripFemalePonytailSubmesh(SkinnedMeshRenderer smr, Transform modelRoot)
        {
            if (cachedCleanFemaleMesh != null) return cachedCleanFemaleMesh;
            var src = smr.sharedMesh;
            var mesh = Object.Instantiate(src);
            mesh.name = src.name + "_NoPonytail";
            var verts = mesh.vertices;
            Matrix4x4 smrToM = modelRoot.worldToLocalMatrix * smr.transform.localToWorldMatrix;

            if (mesh.subMeshCount > 1)
            {
                var orig1 = mesh.GetTriangles(1);
                var kept1 = new List<int>(orig1.Length);
                for (int i = 0; i < orig1.Length; i += 3)
                {
                    Vector3 p0 = smrToM.MultiplyPoint3x4(verts[orig1[i]]);
                    Vector3 p1 = smrToM.MultiplyPoint3x4(verts[orig1[i + 1]]);
                    Vector3 p2 = smrToM.MultiplyPoint3x4(verts[orig1[i + 2]]);
                    Vector3 mid = (p0 + p1 + p2) * (1f / 3f);
                    if (!(mid.z < -0.098f && mid.y < 1.645f))
                    {
                        kept1.Add(orig1[i]);
                        kept1.Add(orig1[i + 1]);
                        kept1.Add(orig1[i + 2]);
                    }
                }
                mesh.SetTriangles(kept1, 1);
            }

            if (mesh.subMeshCount > 2)
            {
                var orig2 = mesh.GetTriangles(2);
                var kept2 = new List<int>(orig2.Length);
                for (int i = 0; i < orig2.Length; i += 3)
                {
                    Vector3 p0 = smrToM.MultiplyPoint3x4(verts[orig2[i]]);
                    Vector3 p1 = smrToM.MultiplyPoint3x4(verts[orig2[i + 1]]);
                    Vector3 p2 = smrToM.MultiplyPoint3x4(verts[orig2[i + 2]]);
                    if ((p0.z + p1.z + p2.z) * (1f / 3f) >= -0.015f)
                    {
                        kept2.Add(orig2[i]);
                        kept2.Add(orig2[i + 1]);
                        kept2.Add(orig2[i + 2]);
                    }
                }
                mesh.SetTriangles(kept2, 2);
            }

            cachedCleanFemaleMesh = mesh;
            return mesh;
        }

        static void AddSpectacles(Transform headGroup, Material frameMat)
        {
            // Seated neatly forward on the nose bridge without clipping cheeks!
            var lRim = AddMesh(headGroup, "GlassRimL", new Vector3(-0.033f, 0.092f, 0.116f), new Vector3(1.06f, 1.06f, 1.06f), frameMat, KhmerMeshLibrary.SculptedSpectacleRim());
            lRim.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var rRim = AddMesh(headGroup, "GlassRimR", new Vector3( 0.033f, 0.092f, 0.116f), new Vector3(1.06f, 1.06f, 1.06f), frameMat, KhmerMeshLibrary.SculptedSpectacleRim());
            rRim.localRotation = Quaternion.Euler(90f, 0f, 0f);
            AddPrim(headGroup, "GlassBridge", new Vector3(0f, 0.094f, 0.118f), new Vector3(0.024f, 0.004f, 0.004f), frameMat, PrimitiveType.Cube);
            AddPrim(headGroup, "GlassTempleL", new Vector3(-0.066f, 0.094f, 0.064f), new Vector3(0.004f, 0.004f, 0.105f), frameMat, PrimitiveType.Cube);
            AddPrim(headGroup, "GlassTempleR", new Vector3( 0.066f, 0.094f, 0.064f), new Vector3(0.004f, 0.004f, 0.105f), frameMat, PrimitiveType.Cube);
        }

        static Material MakeCharMat(Texture2D tex, Texture bump, int clothMode, float gloss, float bumpScale, List<Material> track)
        {
            if (!cachedClothShader)
                cachedClothShader = Resources.Load<Shader>("Shaders/KhmerCharacterCloth") ?? Shader.Find("ThatNight/KhmerCharacterCloth");
            var mat = new Material(cachedClothShader ? cachedClothShader : Shader.Find("Standard"))
            {
                mainTexture = tex,
                color = Color.white
            };
            mat.SetFloat("_Glossiness", gloss);
            mat.SetFloat("_Metallic", 0.02f);
            if (bump && mat.HasProperty("_BumpMap"))
            {
                mat.SetTexture("_BumpMap", bump);
                mat.SetFloat("_BumpScale", bumpScale);
                mat.EnableKeyword("_NORMALMAP");
            }
            else if (mat.HasProperty("_BumpScale"))
            {
                mat.SetFloat("_BumpScale", 0f);
            }
            if (cachedClothShader)
            {
                mat.SetFloat("_ClothMode", clothMode);
                mat.SetFloat("_ClothBlend", 0f);
                mat.SetColor("_SkinTone", Color.white);
                mat.SetFloat("_SilkSheen", clothMode == 3 ? 0f : 0.10f);
            }
            mat.enableInstancing = true;
            track?.Add(mat);
            return mat;
        }

        static Material MakeSolidMat(Color c, float gloss, float metal, List<Material> track)
        {
            var m = new Material(Shader.Find("Standard")) { color = c };
            m.SetFloat("_Glossiness", gloss);
            m.SetFloat("_Metallic", metal);
            m.enableInstancing = true;
            track?.Add(m);
            return m;
        }

        static Transform AddMesh(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, Mesh mesh)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go.transform;
        }

        static Transform AddPrim(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, PrimitiveType type)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            var col = go.GetComponent<Collider>();
            if (col) Object.Destroy(col);
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go.transform;
        }

        public static Transform FindDeep(Transform root, string targetName)
        {
            if (!root) return null;
            if (root.name == targetName) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                var found = FindDeep(root.GetChild(i), targetName);
                if (found) return found;
            }
            return null;
        }
    }
}
