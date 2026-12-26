using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ThatNight.ChapterOne
{
    public static partial class KhmerRoyalGarmentBuilder
    {
        static void BuildBrideRoyalSbaiAndBelt(
            SkinnedMeshRenderer baseSmr,
            Transform modelRoot,
            Matrix4x4 mToSmr,
            Dictionary<string, int> boneMap,
            Vector3[] bodyVerts,
            List<Material> tempMats)
        {
            int bPelvis = GetBone(boneMap, "Bip01 Pelvis");
            int bSpine  = GetBone(boneMap, "Bip01 Spine");
            int bSpine1 = GetBone(boneMap, "Bip01 Spine1");
            int bSpine2 = GetBone(boneMap, "Bip01 Spine2");
            int bNeck   = GetBone(boneMap, "Bip01 Neck");
            int bLClav  = GetBone(boneMap, "Bip01 L Clavicle");
            int bRClav  = GetBone(boneMap, "Bip01 R Clavicle");
            int bRThigh = GetBone(boneMap, "Bip01 R Thigh");

            Texture2D sbaiTex    = Resources.Load<Texture2D>("Characters/Bride_RoyalSbaiLace");
            Texture2D sbaiBump   = Resources.Load<Texture2D>("Characters/Bride_RoyalSbaiLace_Normal");
            Texture2D sampotTex  = Resources.Load<Texture2D>("Characters/Bride_Sampot");
            Texture2D sampotBump = Resources.Load<Texture2D>("Characters/Bride_Sampot_Normal");

            Material sbaiMat = MakeSilkPbrMat(sbaiTex, Color.white, gloss: 0.56f, metal: 0.34f, tempMats, sbaiBump, bumpScale: 0.90f);
            Material burgundyLiningMat = MakeSilkPbrMat(null, new Color(0.42f, 0.09f, 0.12f), gloss: 0.44f, metal: 0.08f, tempMats);
            Material satinInnerMat = MakeSilkPbrMat(null, new Color(0.88f, 0.68f, 0.22f), gloss: 0.56f, metal: 0.28f, tempMats);
            Material goldBeltMat = MakeSilkPbrMat(null, new Color(0.96f, 0.79f, 0.24f), gloss: 0.85f, metal: 0.80f, tempMats);
            Material fanMat = MakeSilkPbrMat(sampotTex, Color.white, gloss: 0.48f, metal: 0.20f, tempMats, sampotBump, bumpScale: 0.72f);

            // --- 0. SILKY-SMOOTH ANATOMICAL NECK-ROOT, COLLARBONE & UPPER-CHEST SKIN SURFACE ---
            // Analytical smooth feminine décolletage & collarbone dome measured directly to Submesh 1's real neck base
            // (y = 1.462, center z = -0.062) flaring smoothly across the collarbones & upper chest (y = 1.33..1.44)
            // and tapering strictly INSIDE the yellow Sbai bodice below y = 1.33 so ZERO skin ever pokes through the Sbai,
            // while completely covering Mother's tucked polo V-neck rim with silky-smooth bare skin & zero pinholes!
            {
                Material skinMat = (baseSmr.sharedMaterials != null && baseSmr.sharedMaterials.Length > 0 && baseSmr.sharedMaterials[0])
                    ? baseSmr.sharedMaterials[0]
                    : MakeSilkPbrMat(null, new Color(0.84f, 0.63f, 0.48f), gloss: 0.24f, metal: 0.0f, tempMats);

                const int mRows = 18, mSegs = 40;
                var mPts = new Vector3[mRows + 1, mSegs + 1];
                var mBw  = new BoneWeight[mRows + 1, mSegs + 1];

                // Measure real Submesh 1 neck center & radii at y = 1.445..1.472 for sub-mm flush neck blend
                float nMinX = -0.044f, nMaxX = 0.044f, nMinZ = -0.104f, nMaxZ = -0.016f;
                int nHits = 0;
                float tMinX = 99f, tMaxX = -99f, tMinZ = 99f, tMaxZ = -99f;
                for (int vi = 0; vi < bodyVerts.Length; vi++)
                {
                    Vector3 v = bodyVerts[vi];
                    if (v.y >= 1.448f && v.y <= 1.474f && Mathf.Abs(v.x) <= 0.068f && v.z >= -0.115f && v.z <= 0.015f)
                    {
                        tMinX = Mathf.Min(tMinX, v.x); tMaxX = Mathf.Max(tMaxX, v.x);
                        tMinZ = Mathf.Min(tMinZ, v.z); tMaxZ = Mathf.Max(tMaxZ, v.z);
                        nHits++;
                    }
                }
                if (nHits >= 12)
                {
                    nMinX = tMinX; nMaxX = tMaxX; nMinZ = tMinZ; nMaxZ = tMaxZ;
                }
                float neckRx = Mathf.Clamp((nMaxX - nMinX) * 0.5f - 0.006f, 0.034f, 0.048f);
                float neckRz = Mathf.Clamp((nMaxZ - nMinZ) * 0.5f - 0.008f, 0.032f, 0.044f);
                float neckCz = (nMinZ + nMaxZ) * 0.5f - 0.004f;

                for (int r = 0; r <= mRows; r++)
                {
                    float u = r / (float)mRows; // 0 = tucked invisibly behind real throat (1.452), 1 = tucked strictly inside yellow Sbai (1.285)
                    float yBase = Mathf.Lerp(1.452f, 1.285f, u);

                    // Smooth anatomical flare below real neck base -> silky collarbones -> early snug tuck inside the raised yellow Sbai!
                    float flareX = SmoothRange(0.05f, 0.44f, u);
                    float flareZ = SmoothRange(0.14f, 0.54f, u);
                    float lowerTuck = SmoothRange(0.42f, 0.84f, u);

                    float rx = Mathf.Lerp(neckRx, 0.140f, flareX) - lowerTuck * 0.030f;
                    float frontZ = Mathf.Lerp(neckCz + neckRz, 0.062f, flareZ) - lowerTuck * 0.026f;
                    float backZ  = Mathf.Lerp(neckCz - neckRz, -0.104f, SmoothRange(0.04f, 0.45f, u)) + lowerTuck * 0.014f;

                    for (int s = 0; s <= mSegs; s++)
                    {
                        int si = s % mSegs;
                        float ang = si * (Mathf.PI * 2f / mSegs);
                        float ca = Mathf.Cos(ang);
                        float sa = Mathf.Sin(ang);

                        float x = ca * rx;
                        float zCenter = 0.5f * (frontZ + backZ);
                        float rz = 0.5f * (frontZ - backZ);
                        // Silky convex feminine collarbone & upper-chest curve (zero V-neck crease!)
                        float frontCurve = sa > 0f ? Mathf.Pow(sa, 0.92f) : -Mathf.Pow(-sa, 0.95f);
                        float z = zCenter + frontCurve * rz;

                        // Smooth anatomical trapezius-to-shoulder slope: gentle drop out onto bare right shoulder
                        float sideSlope = (ca * ca) * Mathf.Lerp(0.002f, 0.028f, flareX) * (1f - lowerTuck);
                        float frontDip = Mathf.Clamp01(sa) * Mathf.Lerp(0.012f, 0.002f, flareZ) * (1f - lowerTuck);
                        float y = yBase - sideSlope - frontDip;

                        mPts[r, s] = new Vector3(x, y, z);

                        // Smooth skeletal weights: real neck blend at top, smooth clavicle follow on outer trapezius, Spine2 on chest
                        float neckW = SmoothRange(0.22f, 0.0f, u) * 0.65f;
                        float clavEnv = SmoothRange(0.45f, 0.96f, Mathf.Abs(ca)) * SmoothRange(0.06f, 0.32f, u) * (1f - lowerTuck) * 0.35f;
                        if (neckW > 0.02f && bNeck > 0)
                            mBw[r, s] = MakeWeight2(bSpine2, 1f - neckW, bNeck, neckW);
                        else if (clavEnv > 0.02f && (ca < 0f ? bLClav : bRClav) > 0)
                            mBw[r, s] = MakeWeight2(bSpine2, 1f - clavEnv, ca < 0f ? bLClav : bRClav, clavEnv);
                        else
                            mBw[r, s] = MakeWeight1(bSpine2);
                    }
                }

                var mVerts = new List<Vector3>();
                var mUvs   = new List<Vector2>();
                var mTris  = new List<int>();
                var mWeights = new List<BoneWeight>();
                AddGridToLists(mVerts, mUvs, mTris, mWeights, mPts, mBw, mRows, mSegs, 1f, 1f, flipWinding: false, mToSmr);
                for (int i = 0; i < mUvs.Count; i++) mUvs[i] = new Vector2(0.50f, 0.51f);
                AttachSkinnedMesh(GarmentTagPrefix + "BrideSmoothSkinMantle", baseSmr, mVerts, mUvs, mTris, mWeights, skinMat);
            }

            // --- A. FITTED STRAPLESS GOLDEN SATIN INNER BUSTIER BODICE (y = 1.300 -> 0.892, tucked cleanly inside raised Sbai!) ---
            {
                const int rows = 14, segs = 36;
                var pts = new Vector3[rows + 1, segs + 1];
                var bw  = new BoneWeight[rows + 1, segs + 1];
                float[,] radGrid = SampleSmoothTorsoRadii(bodyVerts, rows, segs, 1.300f, 0.892f, centerZ: -0.014f, maxXExtent: 0.146f);

                for (int r = 0; r <= rows; r++)
                {
                    float u = r / (float)rows;
                    float yBase = Mathf.Lerp(1.300f, 0.892f, u);
                    for (int s = 0; s <= segs; s++)
                    {
                        int si = s % segs;
                        float a = si * (Mathf.PI * 2f / segs);
                        float backDip = Mathf.Clamp01(-Mathf.Sin(a) * 0.5f + 0.5f) * 0.014f * (1f - u);
                        float y = yBase - backDip;
                        float rad = radGrid[r, si] + 0.0035f;
                        pts[r, s] = new Vector3(Mathf.Cos(a) * rad, y, Mathf.Sin(a) * rad - 0.014f);
                        bw[r, s] = ComputeSpineWeight(y, bPelvis, bSpine, bSpine1, bSpine2);
                    }
                }
                var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>(); var weights = new List<BoneWeight>();
                AddGridToLists(verts, uvs, tris, weights, pts, bw, rows, segs, 1f, 1f, flipWinding: false, mToSmr);
                AttachSkinnedMesh(GarmentTagPrefix + "BrideBustier", baseSmr, verts, uvs, tris, weights, satinInnerMat);

                // The low inner lining normally sits under the wedding sash. Give the dawn wrap
                // its own closed neckline so lifting an arm cannot expose the cut edges of the model.
                var silk = MakeSilkPbrMat(null, new Color(.60f, .31f, .33f), .22f, .02f, tempMats);
                for (int row = 0; row <= rows; ++row)
                {
                    float v = row / (float)rows;
                    float flare = SmoothRange(0f, .13f, v);
                    for (int col = 0; col <= segs; ++col)
                    {
                        float a = col % segs * (2f * Mathf.PI / segs);
                        float x = Mathf.Cos(a), front = Mathf.Sin(a);
                        float y = Mathf.Lerp(1.448f - .009f * Mathf.Max(0, front), .895f, v);
                        float width = Mathf.Lerp(.065f, .173f, flare) - .032f * SmoothRange(.42f, .90f, v);
                        float depth = Mathf.Lerp(.070f, .167f, flare) - .030f * SmoothRange(.44f, .95f, v);
                        float fold = .003f * Mathf.Sin(v * 26f + x * 2f) + .002f * Mathf.Cos(a * 13f) * flare;
                        pts[row, col] = new Vector3((width + fold) * x, y, (depth + fold) * front + Mathf.Lerp(-.049f, -.014f, flare));
                        bw[row, col] = ComputeSpineWeight(y, bPelvis, bSpine, bSpine1, bSpine2);
                    }
                }
                verts.Clear(); uvs.Clear(); tris.Clear(); weights.Clear();
                AddGridToLists(verts, uvs, tris, weights, pts, bw, rows, segs, 1f, 1f, false, mToSmr);
                AddOffsetBackGridToLists(verts, uvs, tris, weights, pts, bw, 0, rows, segs, -.002f, 1f, 1f, mToSmr);
                var wrap = AttachSkinnedMesh(GarmentTagPrefix + "SleepWrap", baseSmr, verts, uvs, tris, weights, silk);
                wrap.enabled = false;
            }

            // --- B. SILKY-SMOOTH ONE-SHOULDER GOLDEN LACE SBAI: CLOSE-HUGGING LEFT SHOULDER DRAPE + SOFT PLEATED TRAIN ---
            {
                var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>(); var weights = new List<BoneWeight>();

                // B1: Smooth Diagonal Embroidered Golden Lace Bodice lifted gracefully higher across chest (zero skin striping/z-fighting!)
                const int rows = 20, segs = 40;
                var pts = new Vector3[rows + 1, segs + 1];
                var bw  = new BoneWeight[rows + 1, segs + 1];
                float[,] radGrid = SampleSmoothTorsoRadii(bodyVerts, rows, segs, 1.438f, 0.898f, centerZ: -0.014f, maxXExtent: 0.154f);

                for (int r = 0; r <= rows; r++)
                {
                    float u = r / (float)rows;
                    for (int s = 0; s <= segs; s++)
                    {
                        int si = s % segs;
                        float a = si * (Mathf.PI * 2f / segs);
                        float leftFactor = Mathf.SmoothStep(0f, 1f, (-Mathf.Cos(a) + 1f) * 0.5f);
                        float frontLift = Mathf.Clamp01(Mathf.Sin(a)) * 0.008f;
                        float topY = Mathf.Lerp(1.364f, 1.434f, Mathf.SmoothStep(0f, 1f, leftFactor)) + frontLift;
                        float botY = 0.898f;
                        float y = Mathf.Lerp(topY, botY, u);

                        // Always stay comfortably OUTSIDE bare chest & inner bustier (minimum +15mm) so ZERO skin pokes through!
                        float fold = Mathf.Sin(u * Mathf.PI * 4f + a * 1.5f) * 0.0020f * Mathf.Sin(u * Mathf.PI);
                        float rad = radGrid[r, si] + 0.0175f + fold;
                        float px = Mathf.Clamp(Mathf.Cos(a) * rad, -0.154f, 0.154f);
                        float pz = Mathf.Sin(a) * rad - 0.014f;
                        pts[r, s] = new Vector3(px, y, pz);

                        if (leftFactor > 0.65f && u < 0.28f)
                            bw[r, s] = MakeWeight2(bSpine2, 0.72f, bLClav, 0.28f);
                        else
                            bw[r, s] = ComputeSpineWeight(y, bPelvis, bSpine, bSpine1, bSpine2);
                    }
                }
                AddGridToLists(verts, uvs, tris, weights, pts, bw, rows, segs, 1.6f, 1f, flipWinding: false, mToSmr);
                AddOffsetBackGridToLists(verts, uvs, tris, weights, pts, bw, 0, rows, segs, -0.003f, 1.6f, 1f, mToSmr);

                // B2: SILKY-SMOOTH BODY-HUGGING LEFT-SHOULDER DRAPE STRAP
                // Samples actual top-of-shoulder skin surface from bodyVerts + multi-pass Laplacian smoothing + soft rounded edges!
                const int sRows = 22, sCols = 14;
                var sPts = new Vector3[sRows + 1, sCols + 1];
                var sBw  = new BoneWeight[sRows + 1, sCols + 1];

                // Measure real shoulder crest heights across cu [0..1] from actual body mesh vertices
                float[] measuredCrestY = new float[sCols + 1];
                for (int c = 0; c <= sCols; c++)
                {
                    float cu = c / (float)sCols;
                    float xTarget = Mathf.Lerp(-0.072f, -0.146f, cu);
                    float bestY = 0f;
                    for (int vi = 0; vi < bodyVerts.Length; vi++)
                    {
                        Vector3 bv = bodyVerts[vi];
                        if (bv.y < 1.34f || bv.y > 1.50f) continue;
                        if (Mathf.Abs(bv.x - xTarget) > 0.022f) continue;
                        if (bv.z < -0.10f || bv.z > 0.04f) continue;
                        if (bv.y > bestY) bestY = bv.y;
                    }
                    // Natural anatomical slope from inner trapezius (~1.448) smoothly down onto outer deltoid (~1.404)
                    float fallbackY = Mathf.Lerp(1.448f, 1.404f, cu * cu * 0.55f + cu * 0.45f);
                    measuredCrestY[c] = bestY > 1.36f ? Mathf.Min(bestY, fallbackY + 0.008f) : fallbackY;
                }
                // 3-pass smoothing across shoulder width for zero bumps
                for (int pass = 0; pass < 3; pass++)
                {
                    var tmpY = (float[])measuredCrestY.Clone();
                    for (int c = 1; c < sCols; c++)
                        tmpY[c] = measuredCrestY[c - 1] * 0.25f + measuredCrestY[c] * 0.50f + measuredCrestY[c + 1] * 0.25f;
                    measuredCrestY = tmpY;
                }

                for (int r = 0; r <= sRows; r++)
                {
                    float t = r / (float)sRows; // 0 = front chest tuck, 0.48 = exact rounded shoulder top, 1 = back shoulder blend
                    // Smooth elliptical front-over-top-to-back shoulder arc (no flat box slab!)
                    float arcAng = Mathf.Lerp(-0.42f * Mathf.PI, 0.44f * Mathf.PI, t);
                    float cosArc = Mathf.Cos(arcAng); // 1 at shoulder crest, ~0.22 at front/back blends
                    float sinArc = Mathf.Sin(arcAng); // -0.97 front, +0.98 back
                    // Gently taper strap slightly narrower at exact shoulder crest so it hugs gracefully
                    float widthEnv = Mathf.Lerp(1.0f, 0.88f, cosArc);

                    for (int c = 0; c <= sCols; c++)
                    {
                        float cu = c / (float)sCols;
                        float cuCentered = (cu - 0.5f) * widthEnv + 0.5f;
                        float x = Mathf.Lerp(-0.072f, -0.146f, cuCentered);
                        // Soft rounded cross-section tucking side edges 4mm closer to skin (eliminates boxy rim!)
                        float edgeRoll = Mathf.Sin(cu * Mathf.PI);
                        float skinClearance = 0.0045f + 0.0045f * edgeRoll;

                        float crestY = measuredCrestY[c];
                        float frontBackDrop = Mathf.Lerp(0.068f, 0.056f, cuCentered);
                        float y = crestY - (1f - cosArc) * frontBackDrop + skinClearance * cosArc;

                        // Smooth front-to-back contour hugging chest (+0.078) over shoulder (-0.025) to upper back (-0.116)
                        float zCenter = -0.022f - sinArc * 0.094f;
                        float z = zCenter - (1f - edgeRoll) * 0.005f * Mathf.Sign(sinArc);

                        sPts[r, c] = new Vector3(x, y, z);
                        sBw[r, c] = MakeWeight2(bSpine2, Mathf.Lerp(0.80f, 0.58f, cuCentered), bLClav, Mathf.Lerp(0.20f, 0.42f, cuCentered));
                    }
                }
                AddGridToLists(verts, uvs, tris, weights, sPts, sBw, sRows, sCols, 0.85f, 0.85f, flipWinding: true, mToSmr);
                AddOffsetBackGridToLists(verts, uvs, tris, weights, sPts, sBw, 0, sRows, sCols, 0.003f, 0.85f, 0.85f, mToSmr, flipWinding: true);

                // B3: Silky Flowing Sbai Train emerging FLAT from the back edge of B2 (zero sawtooth spikes on shoulder!),
                //     then developing soft vertical silk waves smoothly below the shoulder blade!
                const int pRows = 28, pCols = 14;
                var pPts = new Vector3[pRows + 1, pCols + 1];
                var pBw  = new BoneWeight[pRows + 1, pCols + 1];
                for (int r = 0; r <= pRows; r++)
                {
                    float t = r / (float)pRows;
                    float y = Mathf.Lerp(1.388f, 0.30f, t);
                    float centerX = Mathf.Lerp(-0.109f, -0.172f, t) - Mathf.Sin(t * Mathf.PI) * 0.010f;
                    float centerZ = Mathf.Lerp(-0.114f, -0.185f, t);
                    float widthX  = Mathf.Lerp(0.074f, 0.165f, Mathf.SmoothStep(0f, 1f, t));
                    float widthZ  = Mathf.Lerp(0.028f, 0.095f, Mathf.SmoothStep(0f, 1f, t));
                    // Zero pleats at the shoulder seam (t < 0.12) -> smooth vertical silk drape waves below!
                    float waveEnv = Mathf.SmoothStep(0.10f, 0.38f, t) * Mathf.SmoothStep(1.0f, 0.90f, t);

                    for (int c = 0; c <= pCols; c++)
                    {
                        float cu = (c / (float)pCols) - 0.5f;
                        float smoothSilkWave = Mathf.Sin(cu * Mathf.PI * 6f) * 0.0075f * waveEnv;
                        float x = centerX - cu * widthX;
                        float z = centerZ + cu * widthZ + smoothSilkWave;
                        pPts[r, c] = new Vector3(x, y, z);
                        if (t < 0.24f)
                            pBw[r, c] = MakeWeight2(bSpine2, 0.72f, bLClav, 0.28f);
                        else if (t < 0.56f)
                            pBw[r, c] = MakeWeight2(bSpine1, 0.55f, bSpine, 0.45f);
                        else
                            pBw[r, c] = MakeWeight1(bPelvis);
                    }
                }
                AddGridToLists(verts, uvs, tris, weights, pPts, pBw, pRows, pCols, 0.9f, 2.4f, flipWinding: false, mToSmr);
                AttachSkinnedMesh(GarmentTagPrefix + "BrideRoyalSbai", baseSmr, verts, uvs, tris, weights, sbaiMat);

                // Image 8 Signature Detail: Rich Burgundy Silk Inner Lining peeking cleanly beneath her left-shoulder Sbai train!
                var lVerts = new List<Vector3>(); var lUvs = new List<Vector2>(); var lTris = new List<int>(); var lWeights = new List<BoneWeight>();
                AddOffsetBackGridToLists(lVerts, lUvs, lTris, lWeights, pPts, pBw, 0, pRows, pCols, -0.005f, 0.9f, 2.4f, mToSmr);
                AttachSkinnedMesh(GarmentTagPrefix + "BrideSbaiLining", baseSmr, lVerts, lUvs, lTris, lWeights, burgundyLiningMat);
            }

            // --- C. SLEEK FITTED GOLDEN KHMER WAIST BELT (KSE KRAVAT — SNUG IMAGE-3 FIT!) ---
            {
                const int rows = 5, segs = 36;
                var pts = new Vector3[rows + 1, segs + 1];
                var bw  = new BoneWeight[rows + 1, segs + 1];
                float[,] radGrid = SampleSmoothTorsoRadii(bodyVerts, rows, segs, 0.954f, 0.896f, centerZ: -0.014f, maxXExtent: 0.165f);

                for (int r = 0; r <= rows; r++)
                {
                    float u = r / (float)rows;
                    float y = Mathf.Lerp(0.954f, 0.896f, u);
                    float crown = Mathf.Sin(u * Mathf.PI) * 0.005f;
                    for (int s = 0; s <= segs; s++)
                    {
                        int si = s % segs;
                        float a = si * (Mathf.PI * 2f / segs);
                        float emboss = Mathf.Sin(a * 24f) * 0.0018f;
                        float rad = radGrid[r, si] + 0.012f + crown + emboss;
                        pts[r, s] = new Vector3(Mathf.Cos(a) * rad, y, Mathf.Sin(a) * rad - 0.014f);
                        bw[r, s] = MakeWeight2(bPelvis, 0.72f, bSpine, 0.28f);
                    }
                }
                var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>(); var weights = new List<BoneWeight>();
                AddGridToLists(verts, uvs, tris, weights, pts, bw, rows, segs, 4f, 1f, flipWinding: false, mToSmr);
                AttachSkinnedMesh(GarmentTagPrefix + "BrideGoldBelt", baseSmr, verts, uvs, tris, weights, goldBeltMat);
            }

            // --- D. SIGNATURE IMAGE-3 7-TIER FOLDED GOLDEN SAMPOT RIGHT-HIP PLEAT FAN ---
            {
                const int rows = 16, cols = 6;
                var pts = new Vector3[rows + 1, cols + 1];
                var bw  = new BoneWeight[rows + 1, cols + 1];
                for (int r = 0; r <= rows; r++)
                {
                    float t = r / (float)rows;
                    float y = Mathf.Lerp(0.948f, 0.680f, t);
                    float zig = (r % 2 == 0 ? 1f : -1f) * 0.013f;
                    float fanW = Mathf.Lerp(0.072f, 0.105f, t);
                    for (int c = 0; c <= cols; c++)
                    {
                        float cu = (c / (float)cols) - 0.5f;
                        float x = 0.095f + cu * fanW + t * 0.016f;
                        float z = 0.122f - Mathf.Abs(cu) * 0.020f + zig * 0.65f;
                        pts[r, c] = new Vector3(x, y, z);
                        bw[r, c] = t < 0.45f ? MakeWeight1(bPelvis) : MakeWeight2(bPelvis, 0.55f, bRThigh, 0.45f);
                    }
                }
                var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>(); var weights = new List<BoneWeight>();
                AddGridToLists(verts, uvs, tris, weights, pts, bw, rows, cols, 0.6f, 1.2f, flipWinding: false, mToSmr);
                AddOffsetBackGridToLists(verts, uvs, tris, weights, pts, bw, 0, rows, cols, -0.004f, 0.6f, 1.2f, mToSmr);
                AttachSkinnedMesh(GarmentTagPrefix + "BrideHipPleatFan", baseSmr, verts, uvs, tris, weights, fanMat);
            }
        }

        // =========================================================================
        // 3. REAL 3D SKINNED ROYAL GROOM AV KROV COAT + FULL-LENGTH CHONG KBEN (PHOTO 8!)
        // =========================================================================

        static void BuildGroomRoyalGarments(
            SkinnedMeshRenderer baseSmr,
            Transform modelRoot,
            Matrix4x4 smrToM,
            Matrix4x4 mToSmr,
            Dictionary<string, int> boneMap,
            Vector3[] bodyVerts,
            bool isRoyalGroom,
            List<Material> tempMats,
            KhmerCharacterStyle style = KhmerCharacterStyle.RoyalGroom)
        {
            int bPelvis = GetBone(boneMap, "Bip01 Pelvis");
            int bSpine  = GetBone(boneMap, "Bip01 Spine");
            int bSpine1 = GetBone(boneMap, "Bip01 Spine1");
            int bSpine2 = GetBone(boneMap, "Bip01 Spine2");
            int bNeck   = GetBone(boneMap, "Bip01 Neck");
            int bLClav  = GetBone(boneMap, "Bip01 L Clavicle");
            int bRClav  = GetBone(boneMap, "Bip01 R Clavicle");
            int bLUpper = GetBone(boneMap, "Bip01 L UpperArm");
            int bRUpper = GetBone(boneMap, "Bip01 R UpperArm");
            int bLFore  = GetBone(boneMap, "Bip01 L Forearm");
            int bRFore  = GetBone(boneMap, "Bip01 R Forearm");
            int bLHand  = GetBone(boneMap, "Bip01 L Hand");
            int bRHand  = GetBone(boneMap, "Bip01 R Hand");
            int bLThigh = GetBone(boneMap, "Bip01 L Thigh");
            int bRThigh = GetBone(boneMap, "Bip01 R Thigh");
            int bLCalf  = GetBone(boneMap, "Bip01 L Calf");
            int bRCalf  = GetBone(boneMap, "Bip01 R Calf");
            int bLFoot  = GetBone(boneMap, "Bip01 L Foot");
            int bRFoot  = GetBone(boneMap, "Bip01 R Foot");

            var bindposes = baseSmr.sharedMesh.bindposes;
            Vector3 BoneRestModelPos(int idx)
            {
                if (idx < 0 || idx >= bindposes.Length) return Vector3.zero;
                Vector3 smrPos = bindposes[idx].inverse.MultiplyPoint3x4(Vector3.zero);
                return smrToM.MultiplyPoint3x4(smrPos);
            }

            // --- A. FULL-LENGTH SKINNED SAMPOT CHONG KBEN (GROOM / ACHAR) OR FORMAL SUIT TROUSERS ---
            bool useChongKben = isRoyalGroom || style == KhmerCharacterStyle.AcharMaster;
            Texture2D pantsTex = Resources.Load<Texture2D>(useChongKben ? "Characters/Groom_ChongKben" : "Characters/SubGroom_Trousers");
            Texture2D pantsBump = useChongKben ? Resources.Load<Texture2D>("Characters/Groom_ChongKben_Normal") : null;
            Color pantsTint = style == KhmerCharacterStyle.ElderSuitUncle
                ? new Color(0.18f, 0.18f, 0.21f)
                : (style == KhmerCharacterStyle.AcharMaster ? new Color(0.85f, 0.82f, 0.78f) : Color.white);
            Material pantsMat = MakeSilkPbrMat(pantsTex, pantsTint, gloss: useChongKben ? 0.44f : 0.22f, metal: useChongKben ? 0.16f : 0.03f, tempMats, pantsBump, bumpScale: 0.70f);
            {
                var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>(); var weights = new List<BoneWeight>();

                Vector3 lHip = BoneRestModelPos(bLThigh), lKnee = BoneRestModelPos(bLCalf), lAnk = BoneRestModelPos(bLFoot);
                Vector3 rHip = BoneRestModelPos(bRThigh), rKnee = BoneRestModelPos(bRCalf), rAnk = BoneRestModelPos(bRFoot);

                BuildSkinnedTrouserLeg(verts, uvs, tris, weights, lHip, lKnee, lAnk, isRoyalGroom, bPelvis, bLThigh, bLCalf, mToSmr);
                BuildSkinnedTrouserLeg(verts, uvs, tris, weights, rHip, rKnee, rAnk, isRoyalGroom, bPelvis, bRThigh, bRCalf, mToSmr);

                // Seamless pelvis/hip waistband wrap connecting both legs smoothly underneath the jacket hem (zero waist gap!)
                {
                    const int wRows = 6, wSegs = 28;
                    var wPts = new Vector3[wRows + 1, wSegs + 1];
                    var wBw  = new BoneWeight[wRows + 1, wSegs + 1];
                    float wTop = Mathf.Max(lHip.y, rHip.y) + 0.085f;
                    float wBot = Mathf.Min(lHip.y, rHip.y) - 0.045f;
                    float wCz  = 0.5f * (lHip.z + rHip.z);
                    for (int r = 0; r <= wRows; r++)
                    {
                        float t = r / (float)wRows;
                        float y = Mathf.Lerp(wTop, wBot, t);
                        float rx = isRoyalGroom ? Mathf.Lerp(0.168f, 0.194f, t) : Mathf.Lerp(0.162f, 0.184f, t);
                        float rz = isRoyalGroom ? Mathf.Lerp(0.128f, 0.146f, t) : Mathf.Lerp(0.124f, 0.138f, t);
                        for (int s = 0; s <= wSegs; s++)
                        {
                            int si = s % wSegs;
                            float a = si * (Mathf.PI * 2f / wSegs);
                            wPts[r, s] = new Vector3(Mathf.Cos(a) * rx, y, wCz + Mathf.Sin(a) * rz);
                            wBw[r, s] = MakeWeight1(bPelvis);
                        }
                    }
                    AddGridToLists(verts, uvs, tris, weights, wPts, wBw, wRows, wSegs, 1.8f, 0.25f, flipWinding: false, mToSmr);
                }

                // Royal Groom: signature Khmer Sampot Chong Kben center pleated front drape hanging neatly between legs (Photo 8!)
                if (isRoyalGroom)
                {
                    const int dRows = 16, dCols = 8;
                    var dPts = new Vector3[dRows + 1, dCols + 1];
                    var dBw  = new BoneWeight[dRows + 1, dCols + 1];
                    float waistY = Mathf.Max(lHip.y, rHip.y) + 0.055f;
                    float hemY   = Mathf.Min(lAnk.y, rAnk.y) + 0.06f;
                    for (int r = 0; r <= dRows; r++)
                    {
                        float t = r / (float)dRows;
                        float y = Mathf.Lerp(waistY, hemY, t);
                        float w = Mathf.Lerp(0.088f, 0.062f, t);
                        float zFront = Mathf.Lerp(0.118f, 0.072f, t);
                        for (int c = 0; c <= dCols; c++)
                        {
                            float cu = (c / (float)dCols) - 0.5f;
                            float pleat = Mathf.Sin(cu * Mathf.PI * 6f) * 0.008f;
                            dPts[r, c] = new Vector3(cu * w, y, zFront + pleat);
                            if (t < 0.22f)
                                dBw[r, c] = MakeWeight1(bPelvis);
                            else if (t < 0.65f)
                                dBw[r, c] = MakeWeight3(bPelvis, 0.24f, bLThigh, 0.38f, bRThigh, 0.38f);
                            else
                                dBw[r, c] = MakeWeight2(bLCalf, 0.50f, bRCalf, 0.50f);
                        }
                    }
                    AddGridToLists(verts, uvs, tris, weights, dPts, dBw, dRows, dCols, 0.6f, 1.5f, flipWinding: false, mToSmr);
                    AddOffsetBackGridToLists(verts, uvs, tris, weights, dPts, dBw, 0, dRows, dCols, -0.004f, 0.6f, 1.5f, mToSmr);
                }

                AttachSkinnedMesh(GarmentTagPrefix + (isRoyalGroom ? "GroomChongKben" : "SubGroomTrousers"), baseSmr, verts, uvs, tris, weights, pantsMat);
            }

            // --- B. TAILORED 3D MANDARIN COLLAR (AV THOM) WITH SILK TEXTURE & SMOOTH NECK-SPINE SKINNING ---
            if (style != KhmerCharacterStyle.ElderSuitUncle)
            {
                Color collarCol = isRoyalGroom
                    ? new Color(0.94f, 0.84f, 0.56f)
                    : (style == KhmerCharacterStyle.AcharMaster ? new Color(0.95f, 0.94f, 0.91f) : new Color(0.88f, 0.84f, 0.72f));
                Texture2D colTex = isRoyalGroom ? Resources.Load<Texture2D>("Characters/Groom_RoyalRobe") : Resources.Load<Texture2D>("RemasterPBR/Fabric035_Color");
                Texture2D colNorm = isRoyalGroom ? Resources.Load<Texture2D>("Characters/Groom_RoyalRobe_Normal") : Resources.Load<Texture2D>("RemasterPBR/Fabric035_Normal");
                Material collarMat = MakeSilkPbrMat(colTex, collarCol, gloss: 0.36f, metal: isRoyalGroom ? 0.16f : 0.04f, tempMats, colNorm, bumpScale: 0.55f);
                Vector3 neckRef = BoneRestModelPos(bNeck);
                const int cRows = 6, cSegs = 24;
                var cPts = new Vector3[cRows + 1, cSegs + 1];
                var cBw  = new BoneWeight[cRows + 1, cSegs + 1];
                for (int r = 0; r <= cRows; r++)
                {
                    float t = r / (float)cRows; // 0 = upper collar rim, 1 = collar base meeting shoulders
                    float y = Mathf.Lerp(neckRef.y + 0.028f, neckRef.y - 0.036f, t);
                    float rx = Mathf.Lerp(0.070f, 0.094f, t);
                    float rz = Mathf.Lerp(0.074f, 0.094f, t);
                    float neckW = Mathf.Lerp(0.58f, 0.08f, t);
                    for (int s = 0; s <= cSegs; s++)
                    {
                        float a = (s / (float)cSegs) * Mathf.PI * 2f;
                        cPts[r, s] = new Vector3(Mathf.Cos(a) * rx, y, neckRef.z + Mathf.Sin(a) * rz);
                        cBw[r, s] = bNeck >= 0 ? MakeWeight2(bNeck, neckW, bSpine2, 1f - neckW) : MakeWeight1(bSpine2);
                    }
                }
                var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>(); var weights = new List<BoneWeight>();
                AddGridToLists(verts, uvs, tris, weights, cPts, cBw, cRows, cSegs, 1f, 0.35f, flipWinding: false, mToSmr, uMin: 0.25f, uMax: 0.75f);
                AddOffsetBackGridToLists(verts, uvs, tris, weights, cPts, cBw, 0, cRows, cSegs, -0.004f, 1f, 0.35f, mToSmr, flipWinding: false, uMin: 0.25f, uMax: 0.75f);
                AttachSkinnedMesh(GarmentTagPrefix + "MandarinCollar", baseSmr, verts, uvs, tris, weights, collarMat);
            }

            if (!isRoyalGroom) return;

            // --- C. LONG OPEN-FRONT ROYAL GOLDEN CEREMONIAL OUTER ROBE (AV PHAY — EXACT PHOTO 8!) ---
            Texture2D robeTex  = Resources.Load<Texture2D>("Characters/Groom_RoyalRobe");
            Texture2D robeBump = Resources.Load<Texture2D>("Characters/Groom_RoyalRobe_Normal");
            Material robeMat = MakeSilkPbrMat(robeTex, Color.white, gloss: 0.52f, metal: 0.28f, tempMats, robeBump, bumpScale: 0.85f);
            {
                var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>(); var weights = new List<BoneWeight>();

                Vector3 lSh = BoneRestModelPos(bLUpper), lEl = BoneRestModelPos(bLFore), lWr = BoneRestModelPos(bLHand);
                Vector3 rSh = BoneRestModelPos(bRUpper), rEl = BoneRestModelPos(bRFore), rWr = BoneRestModelPos(bRHand);
                Vector3 lHip = BoneRestModelPos(bLThigh), rHip = BoneRestModelPos(bRThigh);

                // C1: Long Open-Front Ceremonial Coat Shell wrapping from right front lapel -> around back -> to left front lapel!
                // Leaves a crisp ~13cm vertical center front opening showing Groom's golden buttoned Av Katang inner jacket & royal necklace!
                const int rows = 26, segs = 32;
                var pts = new Vector3[rows + 1, segs + 1];
                var bw  = new BoneWeight[rows + 1, segs + 1];
                float topY = Mathf.Max(lSh.y, rSh.y) + 0.048f;
                float waistY = Mathf.Max(lHip.y, rHip.y) + 0.04f;
                float hemY = waistY - 0.51f; // Regal mid-shin length matching Reference Image 8!

                for (int r = 0; r <= rows; r++)
                {
                    float u = r / (float)rows;
                    float y = Mathf.Lerp(topY, hemY, u);
                    // Tailored smooth shoulder slope from Mandarin collar (u=0..0.11) -> natural royal chest -> flowing knee robe!
                    float shoulderSlope = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u / 0.11f));
                    float rx = u < 0.11f
                        ? Mathf.Lerp(0.145f, 0.204f, shoulderSlope)
                        : (u < 0.45f
                            ? Mathf.Lerp(0.204f, 0.188f, (u - 0.11f) / 0.34f)
                            : Mathf.Lerp(0.188f, 0.230f, (u - 0.45f) / 0.55f));
                    float rz = u < 0.11f
                        ? Mathf.Lerp(0.128f, 0.168f, shoulderSlope)
                        : (u < 0.45f
                            ? Mathf.Lerp(0.168f, 0.166f, (u - 0.11f) / 0.34f)
                            : Mathf.Lerp(0.166f, 0.190f, (u - 0.45f) / 0.55f));

                    // Open front gap angles (0 = +X right, PI/2 = +Z front center, PI = -X left, 3PI/2 = -Z back):
                    float halfGapDeg = Mathf.Lerp(21f, 27f, u);
                    float startAng = (90f - halfGapDeg) * Mathf.Deg2Rad;
                    float endAng   = (-270f + halfGapDeg) * Mathf.Deg2Rad;

                    for (int s = 0; s <= segs; s++)
                    {
                        float su = s / (float)segs;
                        float a = Mathf.Lerp(startAng, endAng, su);
                        float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                        float drapeWave = Mathf.Sin(su * Mathf.PI * 10f) * 0.005f * u;
                        float lapelLift = (su < 0.10f || su > 0.90f) ? 0.007f : 0f;
                        // Extra subtle back shoulder-blade clearance so upper back NEVER pokes through during Sompeah!
                        float backPad = sa < 0f ? (-sa * 0.018f) : 0f;
                        float px = ca * (rx + drapeWave + lapelLift);
                        float pz = sa * (rz + drapeWave + lapelLift + backPad) - 0.015f;
                        pts[r, s] = new Vector3(px, y, pz);

                        if (y >= waistY)
                        {
                            if (u < 0.30f && Mathf.Abs(px) > 0.11f)
                                bw[r, s] = MakeWeight2(bSpine2, 0.76f, px < 0f ? bLClav : bRClav, 0.24f);
                            else
                                bw[r, s] = ComputeSpineWeight(y, bPelvis, bSpine, bSpine1, bSpine2);
                        }
                        else
                        {
                            float legT = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(waistY, hemY, y));
                            float leftRatio = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.08f, -0.08f, px));
                            bw[r, s] = MakeWeight3(bPelvis, 1f - legT * 0.72f, bLThigh, legT * 0.72f * leftRatio, bRThigh, legT * 0.72f * (1f - leftRatio));
                        }
                    }
                }
                AddGridToLists(verts, uvs, tris, weights, pts, bw, rows, segs, 1f, 1f, flipWinding: true, mToSmr);
                AddOffsetBackGridToLists(verts, uvs, tris, weights, pts, bw, 0, rows, segs, 0.004f, 1f, 1f, mToSmr, flipWinding: true);

                // C2: Wide Ornate Ceremonial Robe Sleeves (Left & Right) covering Male_Adult_01's tight sleeves (Photo 8!)
                BuildSkinnedRobeSleeve(verts, uvs, tris, weights, lSh, lEl, lWr, bLClav, bLUpper, bLFore, mToSmr);
                BuildSkinnedRobeSleeve(verts, uvs, tris, weights, rSh, rEl, rWr, bRClav, bRUpper, bRFore, mToSmr);

                AttachSkinnedMesh(GarmentTagPrefix + "GroomRoyalRobe", baseSmr, verts, uvs, tris, weights, robeMat);
            }
        }

        static void BuildSkinnedTrouserLeg(
            List<Vector3> verts, List<Vector2> uvs, List<int> tris, List<BoneWeight> weights,
            Vector3 hip, Vector3 knee, Vector3 ankle, bool isRoyalChongKben,
            int bPelvis, int bThigh, int bCalf, Matrix4x4 mToSmr)
        {
            const int rows = 18, segs = 22;
            var pts = new Vector3[rows + 1, segs + 1];
            var bw  = new BoneWeight[rows + 1, segs + 1];

            for (int r = 0; r <= rows; r++)
            {
                float t = r / (float)rows;
                Vector3 center;
                float rad;
                if (t < 0.52f)
                {
                    float u = t / 0.52f;
                    center = Vector3.Lerp(hip + Vector3.up * 0.05f, knee, u);
                    rad = isRoyalChongKben ? Mathf.Lerp(0.130f, 0.106f, u) : Mathf.Lerp(0.118f, 0.092f, u);
                }
                else
                {
                    float u = (t - 0.52f) / 0.48f;
                    center = Vector3.Lerp(knee, ankle + Vector3.up * 0.04f, u);
                    rad = isRoyalChongKben ? Mathf.Lerp(0.106f, 0.082f, u) : Mathf.Lerp(0.092f, 0.070f, u);
                }

                for (int s = 0; s <= segs; s++)
                {
                    int si = s % segs;
                    float a = si * (Mathf.PI * 2f / segs);
                    float fold = 1f + (isRoyalChongKben ? 0.032f : 0.014f) * Mathf.Sin(a * 6f + t * 3f);
                    pts[r, s] = center + new Vector3(Mathf.Cos(a) * rad * fold, 0f, Mathf.Sin(a) * rad * fold);

                    if (t < 0.14f)
                        bw[r, s] = MakeWeight2(bPelvis, 1f - t / 0.14f, bThigh, t / 0.14f);
                    else if (t < 0.46f)
                        bw[r, s] = MakeWeight1(bThigh);
                    else if (t < 0.58f)
                    {
                        float cw = Mathf.SmoothStep(0f, 1f, (t - 0.46f) / 0.12f);
                        bw[r, s] = MakeWeight2(bThigh, 1f - cw, bCalf, cw);
                    }
                    else
                        bw[r, s] = MakeWeight1(bCalf);
                }
            }
            AddGridToLists(verts, uvs, tris, weights, pts, bw, rows, segs, 1.4f, 1.4f, flipWinding: false, mToSmr);
        }

        static void BuildSkinnedRobeSleeve(
            List<Vector3> verts, List<Vector2> uvs, List<int> tris, List<BoneWeight> weights,
            Vector3 shoulder, Vector3 elbow, Vector3 wrist,
            int bClav, int bUpper, int bFore, Matrix4x4 mToSmr)
        {
            const int rows = 14, segs = 18;
            var pts = new Vector3[rows + 1, segs + 1];
            var bw  = new BoneWeight[rows + 1, segs + 1];

            Vector3 dir1 = (elbow - shoulder).normalized;
            Vector3 dir2 = (wrist - elbow).normalized;
            // End sleeve neatly ~3cm above wrist bone so hands stay 100% free & clean!
            Vector3 cuffEnd = Vector3.Lerp(elbow, wrist, 0.86f);

            for (int r = 0; r <= rows; r++)
            {
                float t = r / (float)rows;
                Vector3 center, axis;
                float rad;
                if (t < 0.52f)
                {
                    float u = t / 0.52f;
                    center = Vector3.Lerp(shoulder - dir1 * 0.008f, elbow, u);
                    axis = dir1;
                    // Smooth rounded shoulder cap bridging seamlessly into coat without boxy spikes!
                    float dome = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u / 0.22f));
                    rad = Mathf.Lerp(0.068f, Mathf.Lerp(0.082f, 0.072f, u), dome);
                }
                else
                {
                    float u = (t - 0.52f) / 0.48f;
                    center = Vector3.Lerp(elbow, cuffEnd, u);
                    axis = Vector3.Slerp(dir1, dir2, Mathf.Clamp01(u * 2f)).normalized;
                    // Graceful royal ceremonial bell-cuff flare (Photo 8!)
                    rad = Mathf.Lerp(0.072f, 0.080f, u);
                }

                Vector3 refUp = Mathf.Abs(Vector3.Dot(axis, Vector3.up)) > 0.9f ? Vector3.forward : Vector3.up;
                Vector3 perp1 = Vector3.Cross(axis, refUp).normalized;
                Vector3 perp2 = Vector3.Cross(axis, perp1).normalized;

                for (int s = 0; s <= segs; s++)
                {
                    int si = s % segs;
                    float a = si * (Mathf.PI * 2f / segs);
                    pts[r, s] = center + (perp1 * Mathf.Cos(a) + perp2 * Mathf.Sin(a)) * rad;

                    if (t < 0.14f)
                        bw[r, s] = MakeWeight2(bClav, 1f - t / 0.14f, bUpper, t / 0.14f);
                    else if (t < 0.46f)
                        bw[r, s] = MakeWeight1(bUpper);
                    else if (t < 0.58f)
                    {
                        float fw = Mathf.SmoothStep(0f, 1f, (t - 0.46f) / 0.12f);
                        bw[r, s] = MakeWeight2(bUpper, 1f - fw, bFore, fw);
                    }
                    else
                        bw[r, s] = MakeWeight1(bFore);
                }
            }
            // Sample pure golden silk body (u = 0.22..0.78) so vertical lapels never streak along sleeves,
            // while v = 1 -> 0 maps the ornate embroidered bottom border cleanly around each ceremonial bell cuff!
            AddGridToLists(verts, uvs, tris, weights, pts, bw, rows, segs, 1.0f, 1.0f, flipWinding: false, mToSmr, uMin: 0.22f, uMax: 0.78f);
            AddOffsetBackGridToLists(verts, uvs, tris, weights, pts, bw, rows - 2, rows, segs, -0.004f, 1.0f, 1.0f, mToSmr, flipWinding: false, uMin: 0.22f, uMax: 0.78f);
        }

        // =========================================================================
        // 3B. SCULPTED 3D SKINNED TRADITIONAL CAMBODIAN WEDDING SHOES (ALL CAST!)
        // =========================================================================
    }
}
