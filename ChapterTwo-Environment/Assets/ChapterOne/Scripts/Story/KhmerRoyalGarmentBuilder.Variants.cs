using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ThatNight.ChapterOne
{
    public static partial class KhmerRoyalGarmentBuilder
    {
        static void BuildMonkSaffronGarments(
            SkinnedMeshRenderer baseSmr,
            Matrix4x4 smrToM,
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
            int bLThigh = GetBone(boneMap, "Bip01 L Thigh");
            int bRThigh = GetBone(boneMap, "Bip01 R Thigh");
            int bLCalf  = GetBone(boneMap, "Bip01 L Calf");
            int bRCalf  = GetBone(boneMap, "Bip01 R Calf");

            Texture2D saffronTex = Resources.Load<Texture2D>("Characters/Monk_SaffronRobe");
            Material civaraMat   = MakeSilkPbrMat(saffronTex, new Color(1.0f, 0.50f, 0.08f), gloss: 0.22f, metal: 0.0f, tempMats);
            Material sanghatiMat = MakeSilkPbrMat(saffronTex, new Color(0.86f, 0.36f, 0.04f), gloss: 0.20f, metal: 0.0f, tempMats);

            // 1. One-shoulder draped Theravada Buddhist Civara robe (covers left shoulder -> sweeps diagonally under bare right armpit -> full lower robe!)
            var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>(); var weights = new List<BoneWeight>();
            const int rows = 24, segs = 36;
            var pts = new Vector3[rows + 1, segs + 1];
            var bw  = new BoneWeight[rows + 1, segs + 1];
            float[,] radGrid = SampleSmoothTorsoRadii(bodyVerts, rows, segs, 1.48f, 0.24f, centerZ: -0.01f, maxXExtent: 0.22f);

            for (int r = 0; r <= rows; r++)
            {
                float u = r / (float)rows;
                for (int s = 0; s <= segs; s++)
                {
                    int si = s % segs;
                    float a = si * (Mathf.PI * 2f / segs);
                    // Left shoulder (-X, cos(a) ~ -1) sits high at y=1.48; right underarm (+X, cos(a) ~ +1) dips to y=1.24 leaving right shoulder & arm bare!
                    float leftWeight = (-Mathf.Cos(a) + 1f) * 0.5f;
                    float topY = Mathf.Lerp(1.23f, 1.48f, Mathf.SmoothStep(0f, 1f, leftWeight));
                    float y = Mathf.Lerp(topY, 0.22f, u);
                    float lowerFlare = u > 0.42f ? Mathf.Lerp(0.015f, 0.085f, (u - 0.42f) / 0.58f) : 0.015f;
                    float fold = Mathf.Sin(a * 8f + u * 5f) * 0.006f;
                    float rad = Mathf.Max(radGrid[r, si], 0.145f) + lowerFlare + fold;
                    pts[r, s] = new Vector3(Mathf.Cos(a) * rad, y, Mathf.Sin(a) * (rad * 0.86f) - 0.012f);

                    if (y > 0.94f)
                    {
                        if (leftWeight > 0.65f && u < 0.25f)
                            bw[r, s] = MakeWeight2(bSpine2, 0.72f, bLClav, 0.28f);
                        else
                            bw[r, s] = ComputeSpineWeight(y, bPelvis, bSpine, bSpine1, bSpine2);
                    }
                    else
                    {
                        float legT = Mathf.Clamp01((0.94f - y) / 0.68f);
                        float lShare = Mathf.SmoothStep(0f, 1f, (-Mathf.Cos(a) + 1f) * 0.5f);
                        if (legT < 0.55f)
                            bw[r, s] = MakeWeight3(bPelvis, 1f - legT, bLThigh, legT * lShare, bRThigh, legT * (1f - lShare));
                        else
                            bw[r, s] = MakeWeight2(bLCalf, lShare, bRCalf, 1f - lShare);
                    }
                }
            }
            AddGridToLists(verts, uvs, tris, weights, pts, bw, rows, segs, 1.8f, 2.2f, flipWinding: false, mToSmr);

            // 2. Folded Sanghati rectangular cloth over monk's left shoulder (Image 2 signature Theravada detail!)
            const int fRows = 14, fCols = 6;
            var fPts = new Vector3[fRows + 1, fCols + 1];
            var fBw  = new BoneWeight[fRows + 1, fCols + 1];
            for (int r = 0; r <= fRows; r++)
            {
                float t = r / (float)fRows;
                float arc = Mathf.Lerp(-0.46f * Mathf.PI, 0.46f * Mathf.PI, t);
                float y = 1.49f - (1f - Mathf.Cos(arc)) * 0.34f;
                float z = -0.015f - Mathf.Sin(arc) * 0.145f;
                for (int c = 0; c <= fCols; c++)
                {
                    float x = Mathf.Lerp(-0.068f, -0.155f, c / (float)fCols);
                    fPts[r, c] = new Vector3(x, y, z);
                    fBw[r, c] = MakeWeight2(bSpine2, 0.75f, bLClav, 0.25f);
                }
            }
            var sVerts = new List<Vector3>(); var sUvs = new List<Vector2>(); var sTris = new List<int>(); var sWeights = new List<BoneWeight>();
            AddGridToLists(sVerts, sUvs, sTris, sWeights, fPts, fBw, fRows, fCols, 0.6f, 1.2f, flipWinding: true, mToSmr);
            AddOffsetBackGridToLists(sVerts, sUvs, sTris, sWeights, fPts, fBw, 0, fRows, fCols, 0.005f, 0.6f, 1.2f, mToSmr, flipWinding: true);

            AttachSkinnedMesh(GarmentTagPrefix + "MonkCivaraRobe", baseSmr, verts, uvs, tris, weights, civaraMat);
            AttachSkinnedMesh(GarmentTagPrefix + "MonkSanghatiFold", baseSmr, sVerts, sUvs, sTris, sWeights, sanghatiMat);
        }

        /// <summary>
        /// Updates Bride &amp; Groom's ceremony outfits seamlessly across all 9 Khmer ceremonies:
        /// - MorningProcession_GoldMaroon (Event 1): Cream-gold Av Katang + maroon Chong Kben (coat off for brisk walk)
        /// - RingExchange_SilverBlue (Event 2, Image 7): Shimmering silver-slate &amp; sapphire-blue silk
        /// - MonkAndAncestor_WhiteTurquoise (Events 3 &amp; 4, Image 2): Crisp ivory-white lace/shirt + turquoise-blue Chang Kben
        /// - HairCutting_PeachGold (Event 5, Image 1): Soft peach-blush &amp; champagne-gold silk
        /// - AfternoonRoyal_BurgundyGold (Events 6–9, Images 3, 4, 6, 8): Full Royal Maroon-Burgundy &amp; Heavy Gold Brocade + Av Phay Coat!
        /// </summary>
        public static void ApplyCeremonyAttireVariant(
            GameObject brideRoot,
            GameObject groomRoot,
            CeremonyAttirePreset preset,
            List<Material> tempMats)
        {
            Texture2D royalBrideSkirt = Resources.Load<Texture2D>("Characters/Bride_Sampot");
            Texture2D royalGroomPants = Resources.Load<Texture2D>("Characters/Groom_ChongKben");
            Texture2D silverBlueTex   = Resources.Load<Texture2D>("Characters/Ceremony_SilverBlue_Sampot");
            Texture2D turquoiseTex    = Resources.Load<Texture2D>("Characters/Ceremony_Turquoise_Sampot");
            Texture2D peachGoldTex    = Resources.Load<Texture2D>("Characters/Ceremony_PeachGold_Sampot");

            Texture2D targetSkirtTex = preset switch
            {
                CeremonyAttirePreset.RingExchange_SilverBlue        => silverBlueTex ? silverBlueTex : royalBrideSkirt,
                CeremonyAttirePreset.MonkAndAncestor_WhiteTurquoise => turquoiseTex  ? turquoiseTex  : royalBrideSkirt,
                CeremonyAttirePreset.HairCutting_PeachGold          => peachGoldTex  ? peachGoldTex  : royalBrideSkirt,
                _                                                   => royalBrideSkirt
            };
            Texture2D targetGroomPants = preset switch
            {
                CeremonyAttirePreset.RingExchange_SilverBlue        => silverBlueTex ? silverBlueTex : royalGroomPants,
                CeremonyAttirePreset.MonkAndAncestor_WhiteTurquoise => turquoiseTex  ? turquoiseTex  : royalGroomPants,
                CeremonyAttirePreset.HairCutting_PeachGold          => peachGoldTex  ? peachGoldTex  : royalGroomPants,
                _                                                   => royalGroomPants
            };

            Color sbaiTint = preset switch
            {
                CeremonyAttirePreset.RingExchange_SilverBlue        => new Color(0.86f, 0.90f, 0.98f), // Silver-white lace Sbai (Image 7)
                CeremonyAttirePreset.MonkAndAncestor_WhiteTurquoise => new Color(0.24f, 0.72f, 0.92f), // Turquoise sash over white lace (Image 2)
                CeremonyAttirePreset.HairCutting_PeachGold          => new Color(1.00f, 0.84f, 0.72f), // Peach-blush gold Sbai (Image 1)
                _                                                   => Color.white                     // Royal 24k Gold Kbach Sbai (Image 8)
            };
            Color bustierTint = preset switch
            {
                CeremonyAttirePreset.RingExchange_SilverBlue        => new Color(0.88f, 0.91f, 0.96f),
                CeremonyAttirePreset.MonkAndAncestor_WhiteTurquoise => new Color(0.97f, 0.97f, 0.96f), // Crisp white lace bodice (Image 2)
                CeremonyAttirePreset.HairCutting_PeachGold          => new Color(0.98f, 0.78f, 0.64f),
                _                                                   => new Color(0.88f, 0.68f, 0.22f)
            };
            Color liningTint = preset switch
            {
                CeremonyAttirePreset.RingExchange_SilverBlue        => new Color(0.18f, 0.30f, 0.48f),
                CeremonyAttirePreset.MonkAndAncestor_WhiteTurquoise => new Color(0.08f, 0.44f, 0.62f),
                CeremonyAttirePreset.HairCutting_PeachGold          => new Color(0.86f, 0.54f, 0.38f),
                _                                                   => new Color(0.42f, 0.09f, 0.12f)  // Deep burgundy lining (Image 8)
            };

            bool showGroomOuterCoat = preset == CeremonyAttirePreset.AfternoonRoyal_BurgundyGold
                                   || preset == CeremonyAttirePreset.MorningProcession_GoldMaroon;
            Color groomTopTint = preset switch
            {
                CeremonyAttirePreset.RingExchange_SilverBlue        => new Color(0.68f, 0.73f, 0.80f), // Metallic silver-slate Av Katang (Image 7)
                CeremonyAttirePreset.MonkAndAncestor_WhiteTurquoise => new Color(0.97f, 0.97f, 0.96f), // Pure white shirt (Image 2)
                CeremonyAttirePreset.HairCutting_PeachGold          => new Color(0.99f, 0.82f, 0.72f), // Soft peach Av Katang (Image 1)
                _                                                   => Color.white                     // Cream-gold Av Katang (Image 8)
            };
            Color groomBottomTint = preset switch
            {
                CeremonyAttirePreset.RingExchange_SilverBlue        => new Color(0.18f, 0.28f, 0.46f),
                CeremonyAttirePreset.MonkAndAncestor_WhiteTurquoise => new Color(0.08f, 0.46f, 0.64f),
                CeremonyAttirePreset.HairCutting_PeachGold          => new Color(0.88f, 0.62f, 0.42f),
                _                                                   => new Color(0.36f, 0.12f, 0.14f)
            };
            float groomBlend = preset == CeremonyAttirePreset.AfternoonRoyal_BurgundyGold
                            || preset == CeremonyAttirePreset.MorningProcession_GoldMaroon ? 0f : 0.92f;

            if (brideRoot)
            {
                foreach (var smr in brideRoot.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    if (!smr || !smr.sharedMaterial) continue;
                    string n = smr.gameObject.name;
                    if (n.ToLowerInvariant().Contains("sampot") || n == GarmentTagPrefix + "BrideHipPleatFan")
                    {
                        var m = new Material(smr.sharedMaterial) { mainTexture = targetSkirtTex, color = Color.white };
                        tempMats?.Add(m);
                        smr.sharedMaterial = m;
                    }
                    else if (n == GarmentTagPrefix + "BrideRoyalSbai")
                    {
                        var m = new Material(smr.sharedMaterial) { color = sbaiTint };
                        if (preset == CeremonyAttirePreset.MonkAndAncestor_WhiteTurquoise)
                            m.mainTexture = null; // Smooth turquoise silk sash over white lace bodice (Image 2)
                        else
                            m.mainTexture = Resources.Load<Texture2D>("Characters/Bride_RoyalSbaiLace");
                        tempMats?.Add(m);
                        smr.sharedMaterial = m;
                    }
                    else if (n == GarmentTagPrefix + "BrideBustier")
                    {
                        var m = new Material(smr.sharedMaterial) { color = bustierTint };
                        tempMats?.Add(m);
                        smr.sharedMaterial = m;
                    }
                    else if (n == GarmentTagPrefix + "BrideSbaiLining")
                    {
                        var m = new Material(smr.sharedMaterial) { color = liningTint };
                        tempMats?.Add(m);
                        smr.sharedMaterial = m;
                    }
                }
            }

            if (groomRoot)
            {
                foreach (var smr in groomRoot.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    if (!smr) continue;
                    string n = smr.gameObject.name;
                    if (n == GarmentTagPrefix + "GroomRoyalRobe")
                    {
                        smr.gameObject.SetActive(showGroomOuterCoat);
                    }
                    else if (n == GarmentTagPrefix + "GroomChongKben" && smr.sharedMaterial)
                    {
                        var m = new Material(smr.sharedMaterial) { mainTexture = targetGroomPants, color = Color.white };
                        tempMats?.Add(m);
                        smr.sharedMaterial = m;
                    }
                    else if (n == GarmentTagPrefix + "MandarinCollar" && smr.sharedMaterial)
                    {
                        var m = new Material(smr.sharedMaterial)
                        {
                            color = groomBlend > 0.5f ? groomTopTint : new Color(0.95f, 0.84f, 0.52f)
                        };
                        tempMats?.Add(m);
                        smr.sharedMaterial = m;
                    }
                    else if (smr.bones != null && smr.bones.Length >= 40 && smr.sharedMaterials != null && smr.sharedMaterials.Length >= 2)
                    {
                        var mats = (Material[])smr.sharedMaterials.Clone();
                        if (mats[0])
                        {
                            var bodyM = new Material(mats[0]);
                            if (bodyM.HasProperty("_ClothBlend"))
                            {
                                bodyM.SetFloat("_ClothBlend", groomBlend);
                                bodyM.SetColor("_TopColor", groomTopTint);
                                bodyM.SetColor("_BottomColor", groomBottomTint);
                            }
                            tempMats?.Add(bodyM);
                            mats[0] = bodyM;
                            smr.sharedMaterials = mats;
                        }
                    }
                }
            }
        }

        static BoneWeight ComputeSpineWeight(float y, int bPelvis, int bSpine, int bSpine1, int bSpine2)
        {
            if (y <= 0.96f) return MakeWeight2(bPelvis, 0.72f, bSpine, 0.28f);
            if (y <= 1.09f) { float t = (y - 0.96f) / 0.13f; return MakeWeight2(bSpine, 1f - t, bSpine1, t); }
            if (y <= 1.24f) { float t = (y - 1.09f) / 0.15f; return MakeWeight2(bSpine1, 1f - t, bSpine2, t); }
            return MakeWeight1(bSpine2);
        }

        static float SmoothRange(float edge0, float edge1, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(edge0, edge1, x));
        static int GetBone(Dictionary<string, int> map, string name) => map.TryGetValue(name, out int idx) ? idx : 0;
        static BoneWeight MakeWeight1(int b0) => new() { boneIndex0 = b0, weight0 = 1f };
        static BoneWeight MakeWeight2(int b0, float w0, int b1, float w1)
        {
            if (w1 > w0) { (b0, b1) = (b1, b0); (w0, w1) = (w1, w0); }
            float s = w0 + w1; return s <= 1e-5f ? MakeWeight1(b0) : new BoneWeight { boneIndex0 = b0, weight0 = w0 / s, boneIndex1 = b1, weight1 = w1 / s };
        }
        static BoneWeight MakeWeight3(int b0, float w0, int b1, float w1, int b2, float w2)
        {
            if (w1 > w0) { (b0, b1) = (b1, b0); (w0, w1) = (w1, w0); }
            if (w2 > w1) { (b1, b2) = (b2, b1); (w1, w2) = (w2, w1); }
            if (w1 > w0) { (b0, b1) = (b1, b0); (w0, w1) = (w1, w0); }
            float s = w0 + w1 + w2;
            return s <= 1e-5f ? MakeWeight1(b0) : new BoneWeight { boneIndex0 = b0, weight0 = w0 / s, boneIndex1 = b1, weight1 = w1 / s, boneIndex2 = b2, weight2 = w2 / s };
        }
    }
}
