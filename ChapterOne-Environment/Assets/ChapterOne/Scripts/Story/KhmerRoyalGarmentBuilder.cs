using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ThatNight.ChapterOne
{
    /// <summary>
    /// Builds real 3D SKINNED Cambodian royal wedding garments at runtime directly onto the
    /// character's existing Bip01 SkinnedMeshRenderer skeleton (using exact bindposes so they
    /// work seamlessly regardless of the character's current animation pose!):
    ///
    /// - YoungBride (matching Reference Photos 8 &amp; 9):
    ///     1. Smooths away Mother's polo shirt collar, chest pockets &amp; rolled sleeve cuffs from a cached body clone
    ///     2. Real 3D Skinned Strapless Golden Satin Bustier + One-Shoulder Diagonal Embroidered Golden Lace Sbai
    ///        (leaving right shoulder &amp; collarbone completely bare!)
    ///     3. Real 3D Skinned Left-Shoulder Golden Cape + Accordion-Pleated Sbai Train down her left flank/back
    ///     4. Real 3D Skinned Royal Gold Waist Belt (Kse Kravat) + Signature Folded Right-Hip Sampot Pleat Fan!
    ///
    /// - RoyalGroom (matching Reference Photo 8):
    ///     1. Smooths down Male_Adult_01's folded shirt collar on a cached body clone
    ///     2. Real 3D Skinned Standing Mandarin Collar (Av Thom) + Long Open-Front Royal Ceremonial Outer Robe
    ///        (Av Krov) with wide antique-gold embroidered lapels &amp; wide ceremonial sleeves
    ///     3. Real 3D Skinned Full-Length Draped Golden Sampot Chong Kben + Center Vertical Front Pleat Panel
    ///        (completely eliminating the knee-shorts + skinny-calves silhouette!)
    ///
    /// - SubGroom ("low fame"):
    ///     Clean 3D Skinned Full-Length Formal Trousers + crisp Mandarin collar (no royal outer coat!).
    /// </summary>
    public static class KhmerRoyalGarmentBuilder
    {
        public const string GarmentTagPrefix = "KhmerRoyalGarment_";

        static Mesh cachedSmoothBrideBodyMesh;
        static Mesh cachedSmoothSubBrideBodyMesh;
        static Mesh cachedSmoothGroomBodyMesh;

        public static void ClearCachedMeshes()
        {
            if (cachedSmoothBrideBodyMesh)    { Object.Destroy(cachedSmoothBrideBodyMesh); cachedSmoothBrideBodyMesh = null; }
            if (cachedSmoothSubBrideBodyMesh) { Object.Destroy(cachedSmoothSubBrideBodyMesh); cachedSmoothSubBrideBodyMesh = null; }
            if (cachedSmoothGroomBodyMesh)    { Object.Destroy(cachedSmoothGroomBodyMesh); cachedSmoothGroomBodyMesh = null; }
        }

        public static void RemoveExistingGarments(Transform characterRoot)
        {
            if (!characterRoot) return;
            var toRemove = new List<GameObject>();
            foreach (var tr in characterRoot.GetComponentsInChildren<Transform>(true))
                if (tr && tr.name.StartsWith(GarmentTagPrefix))
                    toRemove.Add(tr.gameObject);
            foreach (var go in toRemove) Object.Destroy(go);
        }

        /// <summary>
        /// Refines the base character body mesh (cached once per archetype) &amp; attaches real 3D skinned
        /// Cambodian wedding garments matching Reference Photos 8 &amp; 9!
        /// </summary>
        public static void BuildAndAttach(
            GameObject characterRoot,
            SkinnedMeshRenderer baseSmr,
            KhmerCharacterStyle style,
            List<Material> tempMats)
        {
            if (!characterRoot || !baseSmr || !baseSmr.sharedMesh || baseSmr.bones == null || baseSmr.bones.Length < 40)
                return;

            RemoveExistingGarments(characterRoot.transform);

            Transform modelRoot = baseSmr.transform.parent ? baseSmr.transform.parent : characterRoot.transform;
            Matrix4x4 smrToM = modelRoot.worldToLocalMatrix * baseSmr.transform.localToWorldMatrix;
            Matrix4x4 mToSmr = baseSmr.transform.worldToLocalMatrix * modelRoot.localToWorldMatrix;

            if (style == KhmerCharacterStyle.YoungBride)
            {
                if (!cachedSmoothBrideBodyMesh)
                    cachedSmoothBrideBodyMesh = BuildSmoothFemaleBodyMesh(baseSmr.sharedMesh, smrToM, mToSmr, removeCollarAndPockets: true);
                baseSmr.sharedMesh = cachedSmoothBrideBodyMesh;

                var bodyVerts = ExtractModelSpaceVerts(baseSmr.sharedMesh, smrToM);
                var boneMap = BuildBoneIndexMap(baseSmr.bones);
                BuildBrideRoyalSbaiAndBelt(baseSmr, modelRoot, mToSmr, boneMap, bodyVerts, tempMats);
                AttachSkinnedWeddingShoes(baseSmr, smrToM, mToSmr, boneMap, isFemale: true, new Color(0.95f, 0.78f, 0.26f), gloss: 0.82f, metal: 0.65f, tempMats, skinTone: new Color(0.84f, 0.63f, 0.48f));
            }
            else if (style == KhmerCharacterStyle.SubBride)
            {
                if (!cachedSmoothSubBrideBodyMesh)
                    cachedSmoothSubBrideBodyMesh = BuildSmoothFemaleBodyMesh(baseSmr.sharedMesh, smrToM, mToSmr, removeCollarAndPockets: false);
                baseSmr.sharedMesh = cachedSmoothSubBrideBodyMesh;
                var boneMap = BuildBoneIndexMap(baseSmr.bones);
                AttachSkinnedWeddingShoes(baseSmr, smrToM, mToSmr, boneMap, isFemale: true, new Color(0.86f, 0.72f, 0.38f), gloss: 0.68f, metal: 0.42f, tempMats, skinTone: new Color(0.80f, 0.59f, 0.44f));
            }
            else if (style == KhmerCharacterStyle.RoyalGroom || style == KhmerCharacterStyle.SubGroom
                  || style == KhmerCharacterStyle.AcharMaster || style == KhmerCharacterStyle.ElderSuitUncle)
            {
                if (!cachedSmoothGroomBodyMesh)
                    cachedSmoothGroomBodyMesh = BuildSmoothMaleBodyMesh(baseSmr.sharedMesh, smrToM, mToSmr);
                baseSmr.sharedMesh = cachedSmoothGroomBodyMesh;

                var bodyVerts = ExtractModelSpaceVerts(baseSmr.sharedMesh, smrToM);
                var boneMap = BuildBoneIndexMap(baseSmr.bones);
                bool isRoyal = style == KhmerCharacterStyle.RoyalGroom;
                BuildGroomRoyalGarments(baseSmr, modelRoot, smrToM, mToSmr, boneMap, bodyVerts, isRoyal, tempMats, style);
                AttachSkinnedWeddingShoes(baseSmr, smrToM, mToSmr, boneMap, isFemale: false, isRoyal ? new Color(0.06f, 0.05f, 0.045f) : new Color(0.08f, 0.07f, 0.065f), gloss: 0.68f, metal: 0.14f, tempMats);
            }
            else if (style == KhmerCharacterStyle.BuddhistMonk)
            {
                if (!cachedSmoothGroomBodyMesh)
                    cachedSmoothGroomBodyMesh = BuildSmoothMaleBodyMesh(baseSmr.sharedMesh, smrToM, mToSmr);
                baseSmr.sharedMesh = cachedSmoothGroomBodyMesh;

                var bodyVerts = ExtractModelSpaceVerts(baseSmr.sharedMesh, smrToM);
                var boneMap = BuildBoneIndexMap(baseSmr.bones);
                BuildMonkSaffronGarments(baseSmr, smrToM, mToSmr, boneMap, bodyVerts, tempMats);
            }
            else
            {
                // Ensure EVERY single wedding guest (female = Kaeng heels, male = formal oxfords) wears proper wedding shoes!
                bool isFemaleGuest = style == KhmerCharacterStyle.ChildJerngPeanGirl
                                  || style == KhmerCharacterStyle.PkaBearerFemale
                                  || style == KhmerCharacterStyle.GuestFemale1_EmeraldBridesmaid
                                  || style == KhmerCharacterStyle.GuestFemale2_LotusPinkCousin
                                  || style == KhmerCharacterStyle.GuestFemale3_PeacockBobFriend
                                  || style == KhmerCharacterStyle.GuestFemale4_MarigoldAuntKrama
                                  || style == KhmerCharacterStyle.GuestFemale5_PurpleElderAunt;
                var boneMap = BuildBoneIndexMap(baseSmr.bones);
                Color shoeCol = isFemaleGuest ? new Color(0.76f, 0.58f, 0.30f) : new Color(0.08f, 0.07f, 0.065f);
                AttachSkinnedWeddingShoes(baseSmr, smrToM, mToSmr, boneMap, isFemale: isFemaleGuest, shoeCol, gloss: isFemaleGuest ? 0.62f : 0.60f, metal: isFemaleGuest ? 0.32f : 0.10f, tempMats, skinTone: new Color(0.74f, 0.54f, 0.39f));
            }
        }

        /// <summary>
        /// Attaches sculpted 3D skinned Cambodian Kaeng wedding high heels onto MotherNPC during ceremony shots.
        /// </summary>
        public static void AttachWeddingShoesOnly(GameObject characterRoot, bool isFemale, Color shoeColor, List<Material> tempMats)
        {
            if (!characterRoot) return;
            SkinnedMeshRenderer baseSmr = null;
            foreach (var smr in characterRoot.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (smr && smr.sharedMesh && smr.bones != null && smr.bones.Length >= 40)
                {
                    baseSmr = smr;
                    break;
                }
            }
            if (!baseSmr) return;

            Transform modelRoot = baseSmr.transform.parent ? baseSmr.transform.parent : characterRoot.transform;
            Matrix4x4 smrToM = modelRoot.worldToLocalMatrix * baseSmr.transform.localToWorldMatrix;
            Matrix4x4 mToSmr = baseSmr.transform.worldToLocalMatrix * modelRoot.localToWorldMatrix;
            var boneMap = BuildBoneIndexMap(baseSmr.bones);
            AttachSkinnedWeddingShoes(baseSmr, smrToM, mToSmr, boneMap, isFemale, shoeColor, gloss: 0.64f, metal: 0.34f, tempMats, skinTone: new Color(0.62f, 0.41f, 0.28f));
        }

        // =========================================================================
        // 1. BODY MESH REFINEMENT (REMOVE POLO COLLAR / POCKETS / ROLLED SLEEVES)
        // =========================================================================

        static Mesh BuildSmoothFemaleBodyMesh(Mesh srcMesh, Matrix4x4 smrToM, Matrix4x4 mToSmr, bool removeCollarAndPockets)
        {
            var mesh = Object.Instantiate(srcMesh);
            mesh.name = removeCollarAndPockets ? "YoungBrideSmoothBody" : "SubBrideSmoothBody";
            if (!mesh.isReadable) return mesh;
            var verts = mesh.vertices;

            // For YoungBride: surgically remove Mother's separate 3D polo collar flaps, collar stand,
            // chest pockets, and rolled sleeve cuffs/straps from Submesh 0 so her bare shoulders,
            // collarbone & arms are 100% smooth mannequin skin matching Reference Image 3!
            if (removeCollarAndPockets && mesh.subMeshCount >= 1)
            {
                var tris0 = mesh.GetTriangles(0);
                var adj = new List<int>[verts.Length];
                for (int i = 0; i < verts.Length; i++) adj[i] = new List<int>(6);
                var inSub0 = new bool[verts.Length];
                for (int t = 0; t < tris0.Length; t += 3)
                {
                    int a = tris0[t], b = tris0[t + 1], c = tris0[t + 2];
                    inSub0[a] = inSub0[b] = inSub0[c] = true;
                    adj[a].Add(b); adj[a].Add(c);
                    adj[b].Add(a); adj[b].Add(c);
                    adj[c].Add(a); adj[c].Add(b);
                }
                var vis = new bool[verts.Length];
                var stripVert = new bool[verts.Length];
                var q = new Queue<int>();
                var island = new List<int>(200);
                for (int i = 0; i < verts.Length; i++)
                {
                    if (!inSub0[i] || vis[i]) continue;
                    island.Clear();
                    q.Enqueue(i); vis[i] = true;
                    Vector3 bMin = Vector3.one * 99f, bMax = -Vector3.one * 99f;
                    while (q.Count > 0)
                    {
                        int u = q.Dequeue();
                        island.Add(u);
                        Vector3 vp = smrToM.MultiplyPoint3x4(verts[u]);
                        bMin = Vector3.Min(bMin, vp);
                        bMax = Vector3.Max(bMax, vp);
                        var nbrs = adj[u];
                        for (int n = 0; n < nbrs.Count; n++)
                        {
                            int v = nbrs[n];
                            if (!vis[v]) { vis[v] = true; q.Enqueue(v); }
                        }
                    }
                    int cnt = island.Count;
                    float maxAbsX = Mathf.Max(Mathf.Abs(bMin.x), Mathf.Abs(bMax.x));
                    float minAbsX = Mathf.Min(Mathf.Abs(bMin.x), Mathf.Abs(bMax.x));
                    // 1. Polo collar flaps & back collar stand (Islands #24, #25: cnt <= 190, yMax >= 1.44, |x| <= 0.16)
                    bool isPoloCollar = cnt <= 190 && bMax.y >= 1.44f && bMin.y >= 1.24f && maxAbsX <= 0.16f;
                    // 2. Chest pocket flaps & buttons (Islands #16, #17, #30: cnt <= 24, y=[1.29..1.35], zMin >= 0.02)
                    bool isChestPocket = cnt <= 24 && bMin.y >= 1.28f && bMax.y <= 1.355f && bMin.z >= 0.02f && maxAbsX <= 0.16f;
                    // CRITICAL ARM FIX: Do NOT delete the sleeve cuff ring (cnt 26..48)! On Female_Adult_01 that ring
                    // bridges the upper arm to the forearm; deleting it created a hollow black gap through her arm!
                    // Only remove tiny decorative button tabs (cnt <= 14) on the outer sleeve, and smooth the ring below.
                    bool isTinySleeveTab = cnt <= 14 && minAbsX >= 0.25f && maxAbsX <= 0.40f && bMin.y >= 1.18f && bMax.y <= 1.35f;
                    if (isPoloCollar || isChestPocket || isTinySleeveTab)
                        for (int k = 0; k < island.Count; k++) stripVert[island[k]] = true;
                }
                var kept = new List<int>(tris0.Length);
                for (int t = 0; t < tris0.Length; t += 3)
                {
                    int a = tris0[t], b = tris0[t + 1], c = tris0[t + 2];
                    if (stripVert[a] || stripVert[b] || stripVert[c]) continue;
                    kept.Add(a); kept.Add(b); kept.Add(c);
                }
                mesh.SetTriangles(kept, 0);
            }

            Vector3 lShoulder = new(-0.17f, 1.38f, -0.06f), lElbow = new(-0.36f, 1.21f, -0.06f);
            Vector3 rShoulder = new( 0.17f, 1.38f, -0.06f), rElbow = new( 0.36f, 1.21f, -0.06f);

            for (int i = 0; i < verts.Length; i++)
            {
                Vector3 p = smrToM.MultiplyPoint3x4(verts[i]);
                bool mod = false;

                // Smooth out sleeve & cuff cylinder seamlessly into unbroken slender bare arms (Bride) or neat sleeves (SubBride)
                if (p.y > 1.04f && p.y < 1.46f && Mathf.Abs(p.x) > 0.165f && Mathf.Abs(p.x) < 0.43f)
                {
                    bool isLeft = p.x < 0f;
                    Vector3 a = isLeft ? lShoulder : rShoulder;
                    Vector3 b = isLeft ? lElbow : rElbow;
                    Vector3 ab = b - a;
                    float segT = Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude);
                    Vector3 axisPt = a + ab * segT;
                    Vector3 radial = p - axisPt;
                    float r = radial.magnitude;
                    float maxR = removeCollarAndPockets
                        ? Mathf.Lerp(0.044f, 0.033f, segT)
                        : Mathf.Lerp(0.047f, 0.036f, segT);
                    if (r > maxR && r > 1e-4f)
                    {
                        float blend = Mathf.SmoothStep(0.02f, 0.14f, segT) * Mathf.SmoothStep(1.0f, 0.94f, segT);
                        p = axisPt + radial * (Mathf.Lerp(r, maxR, blend * 0.98f) / r);
                        mod = true;
                    }
                }

                // For YoungBride: tuck Mother's untucked loose blouse hem (y = 0.88..1.08) smoothly inward into a
                // slender 21yo hourglass waist so ZERO bare-skin shirt hem ever pokes through her golden Sbai or waist belt!
                if (removeCollarAndPockets && p.y >= 0.88f && p.y <= 1.12f && Mathf.Abs(p.x) < 0.21f)
                {
                    float dz = p.z + 0.014f;
                    float r = Mathf.Sqrt(p.x * p.x + dz * dz);
                    float waistT = Mathf.InverseLerp(0.88f, 1.12f, p.y);
                    float maxWaistR = Mathf.Lerp(0.114f, 0.128f, waistT);
                    if (r > maxWaistR && r > 1e-4f)
                    {
                        float s = Mathf.Lerp(r, maxWaistR, 0.94f) / r;
                        p.x *= s;
                        p.z = dz * s - 0.014f;
                        mod = true;
                    }
                }

                if (mod) verts[i] = mToSmr.MultiplyPoint3x4(p);
            }

            mesh.vertices = verts;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        static Mesh BuildSmoothMaleBodyMesh(Mesh srcMesh, Matrix4x4 smrToM, Matrix4x4 mToSmr)
        {
            var mesh = Object.Instantiate(srcMesh);
            mesh.name = "RoyalGroomSmoothBody";
            if (!mesh.isReadable) return mesh;
            var verts = mesh.vertices;

            for (int i = 0; i < verts.Length; i++)
            {
                Vector3 p = smrToM.MultiplyPoint3x4(verts[i]);
                bool mod = false;

                // Tuck folded T-shirt collar wings cleanly inside our crisp 3D standing Mandarin collar
                if (p.y > 1.40f && p.y < 1.53f && Mathf.Abs(p.x) < 0.14f)
                {
                    float nz = p.z + 0.01f;
                    float r = Mathf.Sqrt(p.x * p.x + nz * nz);
                    float maxR = Mathf.Lerp(0.135f, 0.070f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.40f, 1.52f, p.y)));
                    if (r > maxR && r > 1e-4f)
                    {
                        float s = Mathf.Lerp(r, maxR, 0.75f) / r;
                        p.x *= s;
                        p.z = nz * s - 0.01f;
                        mod = true;
                    }
                }

                // Slightly slim baggy cargo-short pockets (y = 0.52..0.92) so our real 3D skinned Chong Kben drapes cleanly over them!
                if (p.y > 0.50f && p.y < 0.94f && Mathf.Abs(p.x) > 0.04f && Mathf.Abs(p.x) < 0.25f)
                {
                    float sideCx = p.x < 0f ? -0.095f : 0.095f;
                    float dx = p.x - sideCx;
                    float dz = p.z + 0.01f;
                    float r = Mathf.Sqrt(dx * dx + dz * dz);
                    float maxShortR = Mathf.Lerp(0.088f, 0.115f, Mathf.InverseLerp(0.50f, 0.94f, p.y));
                    if (r > maxShortR && r > 1e-4f)
                    {
                        float s = Mathf.Lerp(r, maxShortR, 0.78f) / r;
                        p.x = sideCx + dx * s;
                        p.z = -0.01f + dz * s;
                        mod = true;
                    }
                }

                if (mod) verts[i] = mToSmr.MultiplyPoint3x4(p);
            }

            mesh.vertices = verts;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // =========================================================================
        // 2. REAL 3D SKINNED ROYAL BRIDAL SBAI, SHOULDER CAPE, WAIST BELT & HIP FAN
        // =========================================================================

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

            // --- A. FITTED STRAPLESS GOLDEN SATIN INNER BUSTIER BODICE (y = 1.280 -> 0.892, cleanly underneath Sbai!) ---
            {
                const int rows = 14, segs = 36;
                var pts = new Vector3[rows + 1, segs + 1];
                var bw  = new BoneWeight[rows + 1, segs + 1];
                float[,] radGrid = SampleSmoothTorsoRadii(bodyVerts, rows, segs, 1.280f, 0.892f, centerZ: -0.014f, maxXExtent: 0.148f);

                for (int r = 0; r <= rows; r++)
                {
                    float u = r / (float)rows;
                    float yBase = Mathf.Lerp(1.280f, 0.892f, u);
                    for (int s = 0; s <= segs; s++)
                    {
                        int si = s % segs;
                        float a = si * (Mathf.PI * 2f / segs);
                        float backDip = Mathf.Clamp01(-Mathf.Sin(a) * 0.5f + 0.5f) * 0.014f * (1f - u);
                        float y = yBase - backDip;
                        float rad = radGrid[r, si] + 0.0085f;
                        pts[r, s] = new Vector3(Mathf.Cos(a) * rad, y, Mathf.Sin(a) * rad - 0.014f);
                        bw[r, s] = ComputeSpineWeight(y, bPelvis, bSpine, bSpine1, bSpine2);
                    }
                }
                var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>(); var weights = new List<BoneWeight>();
                AddGridToLists(verts, uvs, tris, weights, pts, bw, rows, segs, 1f, 1f, flipWinding: false, mToSmr);
                AttachSkinnedMesh(GarmentTagPrefix + "BrideBustier", baseSmr, verts, uvs, tris, weights, satinInnerMat);
            }

            // --- B. SILKY-SMOOTH ONE-SHOULDER GOLDEN LACE SBAI: CLOSE-HUGGING LEFT SHOULDER DRAPE + SOFT PLEATED TRAIN ---
            {
                var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>(); var weights = new List<BoneWeight>();

                // B1: Smooth Diagonal Embroidered Golden Lace Bodice sweeping cleanly OUTSIDE chest & bustier (zero skin striping/z-fighting!)
                const int rows = 20, segs = 40;
                var pts = new Vector3[rows + 1, segs + 1];
                var bw  = new BoneWeight[rows + 1, segs + 1];
                float[,] radGrid = SampleSmoothTorsoRadii(bodyVerts, rows, segs, 1.425f, 0.898f, centerZ: -0.014f, maxXExtent: 0.154f);

                for (int r = 0; r <= rows; r++)
                {
                    float u = r / (float)rows;
                    for (int s = 0; s <= segs; s++)
                    {
                        int si = s % segs;
                        float a = si * (Mathf.PI * 2f / segs);
                        float leftFactor = Mathf.SmoothStep(0f, 1f, (-Mathf.Cos(a) + 1f) * 0.5f);
                        float topY = Mathf.Lerp(1.330f, 1.422f, Mathf.SmoothStep(0f, 1f, leftFactor));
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
                float tw = Mathf.SmoothStep(0.58f, 0.84f, t);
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
                float toeWeight = Mathf.SmoothStep(0.54f, 0.82f, t);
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

        static void AttachSkinnedMesh(
            string goName, SkinnedMeshRenderer baseSmr,
            List<Vector3> verts, List<Vector2> uvs, List<int> tris, List<BoneWeight> weights, Material mat)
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
            smr.shadowCastingMode = ShadowCastingMode.On;
            smr.receiveShadows = true;
            smr.updateWhenOffscreen = true;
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

            bool showGroomOuterCoat = preset == CeremonyAttirePreset.AfternoonRoyal_BurgundyGold;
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
