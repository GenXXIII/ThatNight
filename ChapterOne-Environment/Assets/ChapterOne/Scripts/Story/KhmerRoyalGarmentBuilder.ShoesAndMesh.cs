using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ThatNight.ChapterOne
{
    public static partial class KhmerRoyalGarmentBuilder
    {
        static void AttachSkinnedWeddingShoes(
            SkinnedMeshRenderer baseSmr,
            Matrix4x4 smrToM,
            Matrix4x4 mToSmr,
            Dictionary<string, int> boneMap,
            bool isFemale,
            Color shoeColor,
            float gloss,
            float metal,
            List<Material> tempMats,
            Color? skinTone = null)
        {
            if (!baseSmr || !baseSmr.sharedMesh || baseSmr.sharedMesh.bindposes == null) return;
            int bLFoot = GetBone(boneMap, "Bip01 L Foot");
            int bRFoot = GetBone(boneMap, "Bip01 R Foot");
            int bLToe  = GetBone(boneMap, "Bip01 L Toe0");
            int bRToe  = GetBone(boneMap, "Bip01 R Toe0");

            var bindposes = baseSmr.sharedMesh.bindposes;
            Vector3 RestPos(int idx)
            {
                if (idx < 0 || idx >= bindposes.Length) return Vector3.zero;
                return smrToM.MultiplyPoint3x4(bindposes[idx].inverse.MultiplyPoint3x4(Vector3.zero));
            }

            Vector3 lFoot = RestPos(bLFoot);
            Vector3 rFoot = RestPos(bRFoot);
            Vector3 lToe  = RestPos(bLToe);
            Vector3 rToe  = RestPos(bRToe);

            var shoeVerts = new List<Vector3>(640);
            var shoeUvs   = new List<Vector2>(640);
            var shoeTris  = new List<int>(1800);
            var shoeWeights = new List<BoneWeight>(640);

            if (isFemale)
            {
                // Authentic Cambodian Sbaek Cheung Kaeng (open-top bridal high-heel pump + slender 5.6cm heel post + delicate ankle strap + smooth arched skin instep!)
                var skinVerts = new List<Vector3>(360);
                var skinUvs   = new List<Vector2>(360);
                var skinTris  = new List<int>(900);
                var skinWeights = new List<BoneWeight>(360);

                BuildFemaleKaengHeelShoe(shoeVerts, shoeUvs, shoeTris, shoeWeights, skinVerts, skinUvs, skinTris, skinWeights, lFoot, lToe, bLFoot, bLToe, mToSmr);
                BuildFemaleKaengHeelShoe(shoeVerts, shoeUvs, shoeTris, shoeWeights, skinVerts, skinUvs, skinTris, skinWeights, rFoot, rToe, bRFoot, bRToe, mToSmr);

                var shoeMat = MakeSilkPbrMat(null, shoeColor, gloss, metal, tempMats);
                AttachSkinnedMesh(GarmentTagPrefix + "WeddingKaengShoes", baseSmr, shoeVerts, shoeUvs, shoeTris, shoeWeights, shoeMat);

                var skinMat = MakeSilkPbrMat(null, skinTone ?? new Color(0.80f, 0.59f, 0.44f), gloss: 0.22f, metal: 0.0f, tempMats);
                AttachSkinnedMesh(GarmentTagPrefix + "KaengFootInstep", baseSmr, skinVerts, skinUvs, skinTris, skinWeights, skinMat);
            }
            else
            {
                BuildMaleFormalOxford(shoeVerts, shoeUvs, shoeTris, shoeWeights, lFoot, lToe, bLFoot, bLToe, mToSmr);
                BuildMaleFormalOxford(shoeVerts, shoeUvs, shoeTris, shoeWeights, rFoot, rToe, bRFoot, bRToe, mToSmr);

                var mat = MakeSilkPbrMat(null, shoeColor, gloss, metal, tempMats);
                AttachSkinnedMesh(GarmentTagPrefix + "WeddingShoes", baseSmr, shoeVerts, shoeUvs, shoeTris, shoeWeights, mat);
            }
        }

        /// <summary>
        /// Builds a true Cambodian Sbaek Cheung Kaeng (ស្បែកជើងកែង) high-heel wedding shoe:
        /// 1. Thin S-curved arched golden sole/footbed with clear OPEN AIR beneath the mid-arch,
        /// 2. Slender 5.6 cm tapered stiletto/dress heel post ("Kaeng") directly under the heel,
        /// 3. Low pointed/almond bridal toe-cap vamp + sleek back heel counter cup (leaving top instep OPEN!),
        /// 4. Delicate thin golden strap across the upper instep/ankle,
        /// 5. Smooth arched bare-skin foot nested seamlessly inside the open-top Kaeng shoe!
        /// </summary>
        static void BuildFemaleKaengHeelShoe(
            List<Vector3> shoeVerts, List<Vector2> shoeUvs, List<int> shoeTris, List<BoneWeight> shoeWeights,
            List<Vector3> skinVerts, List<Vector2> skinUvs, List<int> skinTris, List<BoneWeight> skinWeights,
            Vector3 anklePos, Vector3 toePos, int bFoot, int bToe, Matrix4x4 mToSmr)
        {
            Vector3 fwd = toePos - anklePos;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward;
            else fwd.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;
            Vector3 origin = new(anklePos.x, 0f, anklePos.z);

            const float heelBack = -0.052f;
            const float toeTip   =  0.198f;
            const float maxHalfW =  0.043f;
            const float floorY   =  0.002f;

            // Helper: exact S-curve sole bottom height at normalized length t [0..1]
            // Elevated 5.5cm at the heel, curving gracefully down an open arch to the grounded forefoot (0.003m)!
            static float SoleBottomY(float t)
            {
                if (t < 0.14f) return 0.055f;
                if (t < 0.62f)
                {
                    float u = (t - 0.14f) / 0.48f;
                    return Mathf.Lerp(0.055f, 0.003f, Mathf.SmoothStep(0f, 1f, u));
                }
                return t > 0.85f ? Mathf.Lerp(0.003f, 0.011f, (t - 0.85f) / 0.15f) : 0.003f;
            }

            static float ShoeWidthAt(float t)
            {
                if (t < 0.16f) return maxHalfW * Mathf.Lerp(0.42f, 0.72f, t / 0.16f);
                if (t < 0.46f) return maxHalfW * Mathf.Lerp(0.72f, 0.66f, (t - 0.16f) / 0.30f); // Slim waist at arch!
                if (t < 0.72f) return maxHalfW * Mathf.Lerp(0.66f, 1.00f, (t - 0.46f) / 0.26f); // Ball of foot
                return maxHalfW * Mathf.Lerp(1.00f, 0.10f, Mathf.Pow((t - 0.72f) / 0.28f, 1.25f)); // Sleek pointed bridal toe!
            }

            BoneWeight WeightAt(float t)
            {
                float tw = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.58f, .84f, t));
                return (tw > 0.02f && bToe > 0) ? MakeWeight2(bFoot, 1f - tw, bToe, tw) : MakeWeight1(bFoot);
            }

            // 1. THIN S-CURVED ARCHED GOLDEN SOLE / FOOTBED (7mm thick — open air cleanly visible under arch!)
            {
                const int lenSegs = 16, ringSegs = 12;
                var pts = new Vector3[lenSegs + 1, ringSegs + 1];
                var bw  = new BoneWeight[lenSegs + 1, ringSegs + 1];
                for (int r = 0; r <= lenSegs; r++)
                {
                    float t = r / (float)lenSegs;
                    float z = Mathf.Lerp(heelBack, toeTip, t);
                    float yBot = SoleBottomY(t);
                    float yTop = yBot + 0.0075f;
                    float yMid = 0.5f * (yBot + yTop);
                    float hh = 0.0038f;
                    float hw = ShoeWidthAt(t);
                    var w = WeightAt(t);
                    Vector3 c = origin + fwd * z;
                    for (int s = 0; s <= ringSegs; s++)
                    {
                        float a = (s % ringSegs) * (Mathf.PI * 2f / ringSegs);
                        pts[r, s] = c + right * (Mathf.Cos(a) * hw) + Vector3.up * (yMid + Mathf.Sin(a) * hh);
                        bw[r, s] = w;
                    }
                }
                AddGridToLists(shoeVerts, shoeUvs, shoeTris, shoeWeights, pts, bw, lenSegs, ringSegs, 1f, 1f, flipWinding: false, mToSmr);
            }

            // 2. SLENDER SCULPTED 5.6 CM CAMBODIAN "KAENG" STILETTO/DRESS HEEL POST
            {
                const int hRows = 6, hSegs = 12;
                var hPts = new Vector3[hRows + 1, hSegs + 1];
                var hBw  = new BoneWeight[hRows + 1, hSegs + 1];
                Vector3 heelTopCenter = origin + fwd * (heelBack + 0.020f);
                for (int r = 0; r <= hRows; r++)
                {
                    float u = r / (float)hRows;
                    float y = Mathf.Lerp(0.058f, floorY, u);
                    // Graceful slight inward stiletto curve + slender tapered post (1.6cm top -> 0.8cm heel tip!)
                    float zCurve = Mathf.Lerp(0f, -0.005f, u * u);
                    float rx = Mathf.Lerp(0.017f, 0.0075f, Mathf.Pow(u, 0.72f));
                    float rz = Mathf.Lerp(0.019f, 0.0085f, Mathf.Pow(u, 0.72f));
                    for (int s = 0; s <= hSegs; s++)
                    {
                        float a = (s % hSegs) * (Mathf.PI * 2f / hSegs);
                        hPts[r, s] = heelTopCenter + right * (Mathf.Cos(a) * rx) + fwd * (zCurve + Mathf.Sin(a) * rz) + Vector3.up * y;
                        hBw[r, s] = MakeWeight1(bFoot);
                    }
                }
                AddGridToLists(shoeVerts, shoeUvs, shoeTris, shoeWeights, hPts, hBw, hRows, hSegs, 0.4f, 0.4f, flipWinding: false, mToSmr);
            }

            // 3. SLEEK POINTED FRONT TOE-CAP VAMP (t = 0.56 .. 1.00 — leaves the top instep OPEN!)
            {
                const int vRows = 8, vSegs = 12;
                var vPts = new Vector3[vRows + 1, vSegs + 1];
                var vBw  = new BoneWeight[vRows + 1, vSegs + 1];
                for (int r = 0; r <= vRows; r++)
                {
                    float vt = r / (float)vRows;
                    float t = Mathf.Lerp(0.56f, 1.00f, vt);
                    float z = Mathf.Lerp(heelBack, toeTip, t);
                    float yBase = SoleBottomY(t) + 0.004f;
                    float archH = Mathf.Lerp(0.036f, 0.010f, Mathf.Pow(vt, 1.15f)) * Mathf.SmoothStep(0f, 0.14f, vt);
                    float hw = ShoeWidthAt(t) * 1.02f;
                    var w = WeightAt(t);
                    Vector3 c = origin + fwd * z;
                    for (int s = 0; s <= vSegs; s++)
                    {
                        // Upper dome arc from right sole edge (0) over top of toes (PI/2) to left sole edge (PI)
                        float a = (s / (float)vSegs) * Mathf.PI;
                        vPts[r, s] = c + right * (Mathf.Cos(a) * hw) + Vector3.up * (yBase + Mathf.Sin(a) * archH);
                        vBw[r, s] = w;
                    }
                }
                AddGridToLists(shoeVerts, shoeUvs, shoeTris, shoeWeights, vPts, vBw, vRows, vSegs, 0.8f, 0.8f, flipWinding: false, mToSmr);
                AddOffsetBackGridToLists(shoeVerts, shoeUvs, shoeTris, shoeWeights, vPts, vBw, 0, vRows, vSegs, -0.0025f, 0.8f, 0.8f, mToSmr);
            }

            // 4. SLEEK LOW BACK HEEL CUP + DELICATE GOLDEN ANKLE/INSTEP STRAP (classic Khmer wedding Kaeng!)
            {
                const int cRows = 5, cSegs = 12;
                var cPts = new Vector3[cRows + 1, cSegs + 1];
                var cBw  = new BoneWeight[cRows + 1, cSegs + 1];
                for (int r = 0; r <= cRows; r++)
                {
                    float u = r / (float)cRows;
                    float y = Mathf.Lerp(0.056f, 0.106f, u);
                    float hw = Mathf.Lerp(0.032f, 0.035f, u);
                    float backZ = Mathf.Lerp(heelBack + 0.002f, heelBack + 0.008f, u);
                    for (int s = 0; s <= cSegs; s++)
                    {
                        // Wrap cleanly around back of heel (-PI*0.85 .. -PI*0.15)
                        float a = Mathf.Lerp(-Mathf.PI * 0.92f, -Mathf.PI * 0.08f, s / (float)cSegs);
                        cPts[r, s] = origin + right * (Mathf.Cos(a) * hw) + fwd * (backZ + 0.028f + Mathf.Sin(a) * 0.030f) + Vector3.up * y;
                        cBw[r, s] = MakeWeight1(bFoot);
                    }
                }
                AddGridToLists(shoeVerts, shoeUvs, shoeTris, shoeWeights, cPts, cBw, cRows, cSegs, 0.5f, 0.5f, flipWinding: false, mToSmr);
                AddOffsetBackGridToLists(shoeVerts, shoeUvs, shoeTris, shoeWeights, cPts, cBw, 0, cRows, cSegs, -0.0025f, 0.5f, 0.5f, mToSmr);

                // Delicate slim golden strap across ankle/upper instep!
                const int stRows = 3, stSegs = 16;
                var stPts = new Vector3[stRows + 1, stSegs + 1];
                var stBw  = new BoneWeight[stRows + 1, stSegs + 1];
                Vector3 strapCenter = new(anklePos.x, 0.102f, anklePos.z + 0.008f);
                for (int r = 0; r <= stRows; r++)
                {
                    float y = strapCenter.y + (r / (float)stRows - 0.5f) * 0.011f;
                    for (int s = 0; s <= stSegs; s++)
                    {
                        float a = (s % stSegs) * (Mathf.PI * 2f / stSegs);
                        stPts[r, s] = new Vector3(strapCenter.x, y, strapCenter.z) + right * (Mathf.Cos(a) * 0.039f) + fwd * (Mathf.Sin(a) * 0.044f);
                        stBw[r, s] = MakeWeight1(bFoot);
                    }
                }
                AddGridToLists(shoeVerts, shoeUvs, shoeTris, shoeWeights, stPts, stBw, stRows, stSegs, 0.6f, 0.2f, flipWinding: false, mToSmr);
            }

            // 5. SMOOTH ARCHED BARE-SKIN FOOT INSTEP NESTED CLEANLY INSIDE THE OPEN-TOP KAENG SHOE!
            //    Bridges seamlessly from lower ankle down across the arched instep right into the pointed toe-cap!
            {
                const int fRows = 12, fSegs = 14;
                var fPts = new Vector3[fRows + 1, fSegs + 1];
                var fBw  = new BoneWeight[fRows + 1, fSegs + 1];
                for (int r = 0; r <= fRows; r++)
                {
                    float u = r / (float)fRows; // 0 = lower shin/ankle (y=0.175), 1 = tucked cleanly inside toe-cap (t=0.72)
                    float t = Mathf.Lerp(0.06f, 0.72f, Mathf.Pow(u, 1.15f));
                    float z = Mathf.Lerp(heelBack + 0.025f, toeTip, t);
                    float ySole = SoleBottomY(t) + 0.008f;
                    float yTop = u < 0.32f
                        ? Mathf.Lerp(0.175f, 0.108f, u / 0.32f) // Seamless lower shin/ankle bridge into Sampot hem!
                        : Mathf.Lerp(0.108f, ySole + 0.025f, (u - 0.32f) / 0.68f); // Graceful sloped bare instep!
                    float yBot = u < 0.24f ? Mathf.Lerp(0.145f, ySole, u / 0.24f) : ySole;
                    float hw = u < 0.28f ? 0.036f : ShoeWidthAt(t) * 0.88f;
                    float yMid = 0.5f * (yBot + yTop);
                    float hh = Mathf.Max(0.006f, 0.5f * (yTop - yBot));
                    var w = WeightAt(t);
                    Vector3 c = origin + fwd * z;
                    for (int s = 0; s <= fSegs; s++)
                    {
                        float a = (s % fSegs) * (Mathf.PI * 2f / fSegs);
                        fPts[r, s] = c + right * (Mathf.Cos(a) * hw) + Vector3.up * (yMid + Mathf.Sin(a) * hh);
                        fBw[r, s] = w;
                    }
                }
                AddGridToLists(skinVerts, skinUvs, skinTris, skinWeights, fPts, fBw, fRows, fSegs, 1f, 1f, flipWinding: false, mToSmr);
            }
        }

        static void BuildMaleFormalOxford(
            List<Vector3> verts, List<Vector2> uvs, List<int> tris, List<BoneWeight> weights,
            Vector3 anklePos, Vector3 toePos, int bFoot, int bToe, Matrix4x4 mToSmr)
        {
            Vector3 fwd = toePos - anklePos;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward;
            else fwd.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;

            const float heelBack = -0.068f;
            const float toeTip   =  0.224f;
            const float maxHalfW =  0.058f;
            const float maxH     =  0.082f;
            const float floorY   =  0.002f;

            const int lenSegs = 12, ringSegs = 14;
            var pts = new Vector3[lenSegs + 1, ringSegs + 1];
            var bw  = new BoneWeight[lenSegs + 1, ringSegs + 1];

            for (int r = 0; r <= lenSegs; r++)
            {
                float t = r / (float)lenSegs;
                float zAlong = Mathf.Lerp(heelBack, toeTip, t);
                float wEnv = t < 0.14f
                    ? Mathf.Lerp(0.46f, 0.88f, t / 0.14f)
                    : (t < 0.68f ? Mathf.Lerp(0.88f, 1.00f, (t - 0.14f) / 0.54f) : Mathf.Lerp(1.00f, 0.18f, Mathf.Pow((t - 0.68f) / 0.32f, 1.35f)));
                float halfW = maxHalfW * wEnv;
                float soleLift = t > 0.82f ? Mathf.Lerp(0f, 0.008f, (t - 0.82f) / 0.18f) : 0f;
                float yBot = floorY + soleLift;
                float hTop = t < 0.22f ? Mathf.Lerp(maxH * 0.82f, maxH, t / 0.22f)
                           : (t < 0.55f ? Mathf.Lerp(maxH, maxH * 0.86f, (t - 0.22f) / 0.33f)
                                        : Mathf.Lerp(maxH * 0.86f, 0.014f, Mathf.Pow((t - 0.55f) / 0.45f, 1.2f)));

                float yMid = 0.5f * (yBot + hTop);
                float halfH = Mathf.Max(0.005f, 0.5f * (hTop - yBot));
                float toeWeight = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.54f, .82f, t));
                BoneWeight w = (toeWeight > 0.02f && bToe > 0) ? MakeWeight2(bFoot, 1f - toeWeight, bToe, toeWeight) : MakeWeight1(bFoot);

                Vector3 baseCenter = new Vector3(anklePos.x, 0f, anklePos.z) + fwd * zAlong;
                for (int s = 0; s <= ringSegs; s++)
                {
                    float a = (s % ringSegs) * (Mathf.PI * 2f / ringSegs);
                    float sa = Mathf.Sin(a);
                    float yOff = sa < 0f ? (-halfH * Mathf.Pow(-sa, 0.45f)) : (halfH * sa);
                    pts[r, s] = baseCenter + right * (Mathf.Cos(a) * halfW) + Vector3.up * Mathf.Max(yBot, yMid + yOff);
                    bw[r, s] = w;
                }
            }
            AddGridToLists(verts, uvs, tris, weights, pts, bw, lenSegs, ringSegs, 1f, 1f, flipWinding: false, mToSmr);
        }

        // =========================================================================
        // 4. SHARED BODY-SAMPLING & SKINNED MESH HELPERS
        // =========================================================================

        static Vector3[] ExtractModelSpaceVerts(Mesh mesh, Matrix4x4 smrToM)
        {
            if (!mesh || !mesh.isReadable) return System.Array.Empty<Vector3>();
            var src = mesh.vertices;
            var res = new Vector3[src.Length];
            for (int i = 0; i < src.Length; i++)
                res[i] = smrToM.MultiplyPoint3x4(src[i]);
            return res;
        }

        static Dictionary<string, int> BuildBoneIndexMap(Transform[] bones)
        {
            var map = new Dictionary<string, int>(bones.Length);
            for (int i = 0; i < bones.Length; i++)
                if (bones[i] && !map.ContainsKey(bones[i].name))
                    map[bones[i].name] = i;
            return map;
        }

        static float[,] SampleSmoothTorsoRadii(Vector3[] bodyVerts, int rows, int segs, float yTop, float yBot, float centerZ, float maxXExtent)
        {
            float[,] radGrid = new float[rows + 1, segs];
            for (int r = 0; r <= rows; r++)
            {
                float u = r / (float)rows;
                float y = Mathf.Lerp(yTop, yBot, u);
                for (int s = 0; s < segs; s++)
                {
                    float a = s * (Mathf.PI * 2f / segs);
                    float sampled = SampleBodyRadius(bodyVerts, y, a, 0f, centerZ, maxXExtent, yBand: 0.048f);
                    float rxF = Mathf.Lerp(0.145f, 0.132f, u);
                    float rzF = Mathf.Lerp(0.122f, 0.108f, u);
                    float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                    float fb = 1f / Mathf.Sqrt((ca * ca) / (rxF * rxF) + (sa * sa) / (rzF * rzF));
                    radGrid[r, s] = sampled > 0.06f ? Mathf.Min(sampled, fb + 0.024f) : fb;
                }
            }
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
            return radGrid;
        }

        static float SampleBodyRadius(Vector3[] bodyVerts, float y, float angleRad, float centerX, float centerZ, float maxXExtent, float yBand)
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
                if (Vector2.Dot(rel / r, dir) > 0.90f && r > bestR) bestR = r;
            }
            return bestR;
        }

        static void AddGridToLists(
            List<Vector3> verts, List<Vector2> uvs, List<int> tris, List<BoneWeight> weights,
            Vector3[,] pts, BoneWeight[,] bw, int rows, int cols, float uScale, float vScale, bool flipWinding, Matrix4x4 mToSmr,
            float uMin = 0f, float uMax = 1f)
        {
            int baseIdx = verts.Count;
            for (int r = 0; r <= rows; r++)
            {
                // Top of garment (r = 0) maps to top of PNG texture (v = 1); bottom hem (r = rows) maps to bottom border (v = 0)!
                float v = (1f - (r / (float)rows)) * vScale;
                for (int c = 0; c <= cols; c++)
                {
                    float u = Mathf.Lerp(uMin, uMax, c / (float)cols) * uScale;
                    verts.Add(mToSmr.MultiplyPoint3x4(pts[r, c]));
                    uvs.Add(new Vector2(u, v));
                    weights.Add(bw[r, c]);
                }
            }
            int stride = cols + 1;
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < cols; c++)
                {
                    int i00 = baseIdx + r * stride + c, i10 = i00 + stride, i11 = i10 + 1, i01 = i00 + 1;
                    if (!flipWinding) { tris.Add(i00); tris.Add(i01); tris.Add(i11); tris.Add(i00); tris.Add(i11); tris.Add(i10); }
                    else              { tris.Add(i00); tris.Add(i11); tris.Add(i01); tris.Add(i00); tris.Add(i10); tris.Add(i11); }
                }
        }

        static void AddOffsetBackGridToLists(
            List<Vector3> verts, List<Vector2> uvs, List<int> tris, List<BoneWeight> weights,
            Vector3[,] pts, BoneWeight[,] bw, int rowStart, int rowEnd, int cols, float offsetDist, float uScale, float vScale, Matrix4x4 mToSmr,
            bool flipWinding = false, float uMin = 0f, float uMax = 1f)
        {
            int totalRows = pts.GetLength(0) - 1;
            int subRows = rowEnd - rowStart;
            int baseIdx = verts.Count;
            for (int r = rowStart; r <= rowEnd; r++)
            {
                int rp = Mathf.Max(0, r - 1), rn = Mathf.Min(totalRows, r + 1);
                float v = (1f - (r / (float)totalRows)) * vScale;
                for (int c = 0; c <= cols; c++)
                {
                    int cp = Mathf.Max(0, c - 1), cn = Mathf.Min(cols, c + 1);
                    Vector3 nrm = Vector3.Cross(pts[r, cn] - pts[r, cp], pts[rn, c] - pts[rp, c]);
                    nrm = nrm.sqrMagnitude > 1e-10f ? nrm.normalized : Vector3.forward;
                    float u = Mathf.Lerp(uMin, uMax, c / (float)cols) * uScale;
                    verts.Add(mToSmr.MultiplyPoint3x4(pts[r, c] + nrm * offsetDist));
                    uvs.Add(new Vector2(u, v));
                    weights.Add(bw[r, c]);
                }
            }
            int stride = cols + 1;
            for (int r = 0; r < subRows; r++)
                for (int c = 0; c < cols; c++)
                {
                    int i00 = baseIdx + r * stride + c, i10 = i00 + stride, i11 = i10 + 1, i01 = i00 + 1;
                    if (!flipWinding) { tris.Add(i00); tris.Add(i11); tris.Add(i01); tris.Add(i00); tris.Add(i10); tris.Add(i11); }
                    else              { tris.Add(i00); tris.Add(i01); tris.Add(i11); tris.Add(i00); tris.Add(i11); tris.Add(i10); }
                }
        }

        static SkinnedMeshRenderer AttachSkinnedMesh(
            string goName, SkinnedMeshRenderer baseSmr,
            List<Vector3> verts, List<Vector2> uvs, List<int> tris, List<BoneWeight> weights, Material mat, bool castShadows = true)
        {
            var go = new GameObject(goName);
            go.transform.SetParent(baseSmr.transform.parent, false);
            go.transform.localPosition = baseSmr.transform.localPosition;
            go.transform.localRotation = baseSmr.transform.localRotation;
            go.transform.localScale    = baseSmr.transform.localScale;

            var mesh = new Mesh { name = goName };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.boneWeights = weights.ToArray();
            mesh.bindposes = baseSmr.sharedMesh.bindposes; // 100% pose-independent exact rest bindposes!
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            var smr = go.AddComponent<SkinnedMeshRenderer>();
            smr.sharedMesh = mesh;
            smr.bones = baseSmr.bones;
            smr.rootBone = baseSmr.rootBone;
            smr.sharedMaterial = mat;
            smr.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            smr.receiveShadows = true;
            smr.updateWhenOffscreen = true;
            smr.forceMatrixRecalculationPerRender = true;
            return smr;
        }

        static Material MakeSilkPbrMat(Texture2D tex, Color color, float gloss, float metal, List<Material> track, Texture2D bump = null, float bumpScale = 0.75f)
        {
            var mat = new Material(Shader.Find("Standard")) { color = color };
            if (tex) mat.mainTexture = tex;
            mat.SetFloat("_Glossiness", gloss);
            mat.SetFloat("_Metallic", metal);
            if (bump)
            {
                mat.SetTexture("_BumpMap", bump);
                mat.SetFloat("_BumpScale", bumpScale);
                mat.EnableKeyword("_NORMALMAP");
            }
            mat.enableInstancing = true;
            track?.Add(mat);
            return mat;
        }

        // =========================================================================
        // 3C. BUDDHIST MONK SAFFRON CIVARA ROBE & MULTI-CEREMONY ATTIRE VARIANTS
        // =========================================================================
    }
}
