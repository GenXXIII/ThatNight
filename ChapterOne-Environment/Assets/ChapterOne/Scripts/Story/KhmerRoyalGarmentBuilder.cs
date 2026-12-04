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
            }
            else if (style == KhmerCharacterStyle.SubBride)
            {
                if (!cachedSmoothSubBrideBodyMesh)
                    cachedSmoothSubBrideBodyMesh = BuildSmoothFemaleBodyMesh(baseSmr.sharedMesh, smrToM, mToSmr, removeCollarAndPockets: false);
                baseSmr.sharedMesh = cachedSmoothSubBrideBodyMesh;
            }
            else if (style == KhmerCharacterStyle.RoyalGroom || style == KhmerCharacterStyle.SubGroom)
            {
                if (!cachedSmoothGroomBodyMesh)
                    cachedSmoothGroomBodyMesh = BuildSmoothMaleBodyMesh(baseSmr.sharedMesh, smrToM, mToSmr);
                baseSmr.sharedMesh = cachedSmoothGroomBodyMesh;

                var bodyVerts = ExtractModelSpaceVerts(baseSmr.sharedMesh, smrToM);
                var boneMap = BuildBoneIndexMap(baseSmr.bones);
                bool isRoyal = style == KhmerCharacterStyle.RoyalGroom;
                BuildGroomRoyalGarments(baseSmr, modelRoot, smrToM, mToSmr, boneMap, bodyVerts, isRoyal, tempMats);
            }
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
                    // 3. Rolled sleeve cuffs & straps (Islands #18..21, #28, #29: cnt in [26..48], arm zone |x|=[0.24..0.40], y=[1.16..1.35])
                    bool isSleeveCuff = cnt >= 26 && cnt <= 48 && minAbsX >= 0.24f && maxAbsX <= 0.40f && bMin.y >= 1.16f && bMax.y <= 1.35f;
                    if (isPoloCollar || isChestPocket || isSleeveCuff)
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

                // Smooth out sleeve cylinder transition into slender bare arms (Bride) or neat sleeves (SubBride)
                if (p.y > 1.06f && p.y < 1.46f && Mathf.Abs(p.x) > 0.172f && Mathf.Abs(p.x) < 0.40f)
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
                        ? Mathf.Lerp(0.043f, 0.032f, segT)
                        : Mathf.Lerp(0.047f, 0.036f, segT);
                    if (r > maxR && r > 1e-4f)
                    {
                        float blend = Mathf.SmoothStep(0.04f, 0.18f, segT) * Mathf.SmoothStep(1.0f, 0.88f, segT);
                        p = axisPt + radial * (Mathf.Lerp(r, maxR, blend * 0.96f) / r);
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
            int bLClav  = GetBone(boneMap, "Bip01 L Clavicle");
            int bRThigh = GetBone(boneMap, "Bip01 R Thigh");

            Texture2D sbaiTex   = Resources.Load<Texture2D>("Characters/Bride_RoyalSbaiLace");
            Texture2D sampotTex = Resources.Load<Texture2D>("Characters/Bride_Sampot");

            Material sbaiMat = MakeSilkPbrMat(sbaiTex, new Color(1.0f, 0.95f, 0.80f), gloss: 0.48f, metal: 0.24f, tempMats);
            Material satinInnerMat = MakeSilkPbrMat(null, new Color(0.92f, 0.74f, 0.24f), gloss: 0.56f, metal: 0.28f, tempMats);
            Material goldBeltMat = MakeSilkPbrMat(null, new Color(0.95f, 0.77f, 0.22f), gloss: 0.82f, metal: 0.76f, tempMats);
            Material fanMat = MakeSilkPbrMat(sampotTex, new Color(1.0f, 0.96f, 0.86f), gloss: 0.44f, metal: 0.16f, tempMats);

            // --- A. FITTED STRAPLESS GOLDEN SATIN INNER BUSTIER BODICE (y = 1.305 -> 0.892, zero belly gap!) ---
            {
                const int rows = 14, segs = 36;
                var pts = new Vector3[rows + 1, segs + 1];
                var bw  = new BoneWeight[rows + 1, segs + 1];
                float[,] radGrid = SampleSmoothTorsoRadii(bodyVerts, rows, segs, 1.302f, 0.892f, centerZ: -0.014f, maxXExtent: 0.150f);

                for (int r = 0; r <= rows; r++)
                {
                    float u = r / (float)rows;
                    float yBase = Mathf.Lerp(1.302f, 0.892f, u);
                    for (int s = 0; s <= segs; s++)
                    {
                        int si = s % segs;
                        float a = si * (Mathf.PI * 2f / segs);
                        float backDip = Mathf.Clamp01(-Mathf.Sin(a) * 0.5f + 0.5f) * 0.014f * (1f - u);
                        float y = yBase - backDip;
                        float rad = radGrid[r, si] + 0.010f + (r == 0 ? -0.004f : 0f);
                        pts[r, s] = new Vector3(Mathf.Cos(a) * rad, y, Mathf.Sin(a) * rad - 0.014f);
                        bw[r, s] = ComputeSpineWeight(y, bPelvis, bSpine, bSpine1, bSpine2);
                    }
                }
                var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>(); var weights = new List<BoneWeight>();
                AddGridToLists(verts, uvs, tris, weights, pts, bw, rows, segs, 1f, 1f, flipWinding: false, mToSmr);
                AttachSkinnedMesh(GarmentTagPrefix + "BrideBustier", baseSmr, verts, uvs, tris, weights, satinInnerMat);
            }

            // --- B. EXACT IMAGE-3 ONE-SHOULDER GOLDEN LACE SBAI: HIGH ON LEFT SHOULDER CREST (NOT ARM!) + PLEATED TRAIN ---
            {
                var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>(); var weights = new List<BoneWeight>();

                // B1: Diagonal Embroidered Golden Lace Bodice sweeping from RIGHT upper chest (+X, y = 1.338)
                //     cleanly UP across her chest to her LEFT shoulder top (-X, y = 1.466) and ALL THE WAY DOWN into waist belt (y = 0.898)!
                const int rows = 18, segs = 36;
                var pts = new Vector3[rows + 1, segs + 1];
                var bw  = new BoneWeight[rows + 1, segs + 1];
                float[,] radGrid = SampleSmoothTorsoRadii(bodyVerts, rows, segs, 1.445f, 0.898f, centerZ: -0.014f, maxXExtent: 0.158f);

                for (int r = 0; r <= rows; r++)
                {
                    float u = r / (float)rows;
                    for (int s = 0; s <= segs; s++)
                    {
                        int si = s % segs;
                        float a = si * (Mathf.PI * 2f / segs); // 0 = +X (Right), PI/2 = +Z (Front), PI = -X (Left shoulder!), 3PI/2 = -Z (Back)
                        float leftFactor = Mathf.SmoothStep(0f, 1f, (-Mathf.Cos(a) + 1f) * 0.5f); // 1 on LEFT (-X), 0 on RIGHT (+X)
                        // High regal Image-3 diagonal neckline (covers chest cleanly; right shoulder & collarbone remain 100% bare!)
                        float topY = Mathf.Lerp(1.338f, 1.466f, Mathf.Pow(leftFactor, 0.88f));
                        // Tucks cleanly INTO the golden waist belt (y = 0.898 -> ZERO bare belly strip!)
                        float botY = 0.898f;
                        float y = Mathf.Lerp(topY, botY, u);

                        float fold = Mathf.Sin(u * Mathf.PI * 5f + a * 1.5f) * 0.0038f * Mathf.Sin(u * Mathf.PI);
                        float rad = radGrid[r, si] + 0.015f + fold;
                        float px = Mathf.Clamp(Mathf.Cos(a) * rad, -0.158f, 0.156f);
                        float pz = Mathf.Sin(a) * rad - 0.014f;
                        pts[r, s] = new Vector3(px, y, pz);

                        if (leftFactor > 0.68f && u < 0.30f)
                            bw[r, s] = MakeWeight2(bSpine2, 0.68f, bLClav, 0.32f);
                        else
                            bw[r, s] = ComputeSpineWeight(y, bPelvis, bSpine, bSpine1, bSpine2);
                    }
                }
                AddGridToLists(verts, uvs, tris, weights, pts, bw, rows, segs, 1.6f, 1f, flipWinding: false, mToSmr);
                AddOffsetBackGridToLists(verts, uvs, tris, weights, pts, bw, 0, rows, segs, -0.004f, 1.6f, 1f, mToSmr);

                // B2: SMOOTH OVER-THE-LEFT-SHOULDER SADDLE DRAPE (x = -0.068 .. -0.154, hugging the shoulder curve cleanly — ZERO wing spikes!)
                const int sRows = 16, sCols = 10;
                var sPts = new Vector3[sRows + 1, sCols + 1];
                var sBw  = new BoneWeight[sRows + 1, sCols + 1];
                for (int r = 0; r <= sRows; r++)
                {
                    float t = r / (float)sRows; // 0 = front chest blend, 0.48 = exact top of LEFT shoulder crest, 1 = upper back
                    float zCenter = Mathf.Lerp(0.088f, -0.135f, t);
                    float arch = Mathf.Sin(t * Mathf.PI);
                    for (int c = 0; c <= sCols; c++)
                    {
                        float cu = c / (float)sCols; // 0 = inner shoulder beside neck (-0.068), 1 = outer shoulder curve (-0.154)
                        float x = Mathf.Lerp(-0.068f, -0.154f, cu);
                        float crestY = Mathf.Lerp(1.494f, 1.442f, cu * cu * 0.6f + cu * 0.4f);
                        float endY   = Mathf.Lerp(1.425f, 1.382f, cu);
                        float y = Mathf.Lerp(endY, crestY, Mathf.Pow(arch, 0.78f)) + 0.005f;
                        float z = zCenter;
                        sPts[r, c] = new Vector3(x, y, z);
                        sBw[r, c] = MakeWeight2(bSpine2, Mathf.Lerp(0.78f, 0.56f, cu), bLClav, Mathf.Lerp(0.22f, 0.44f, cu));
                    }
                }
                AddGridToLists(verts, uvs, tris, weights, sPts, sBw, sRows, sCols, 0.85f, 0.85f, flipWinding: true, mToSmr);
                AddOffsetBackGridToLists(verts, uvs, tris, weights, sPts, sBw, 0, sRows, sCols, 0.004f, 0.85f, 0.85f, mToSmr, flipWinding: true);

                // B3: Flowing Accordion-Pleated Golden Silk Sbai Train anchored cleanly to the BACK OF HER LEFT SHOULDER CREST!
                const int pRows = 26, pCols = 12;
                var pPts = new Vector3[pRows + 1, pCols + 1];
                var pBw  = new BoneWeight[pRows + 1, pCols + 1];
                for (int r = 0; r <= pRows; r++)
                {
                    float t = r / (float)pRows;
                    float y = Mathf.Lerp(1.448f, 0.28f, t);
                    float centerX = Mathf.Lerp(-0.118f, -0.188f, t) - Mathf.Sin(t * Mathf.PI) * 0.014f;
                    float centerZ = Mathf.Lerp(-0.125f, -0.195f, t);
                    float widthX  = Mathf.Lerp(0.092f, 0.175f, t);
                    float widthZ  = Mathf.Lerp(0.048f, 0.108f, t);
                    float pleatAmp = 0.012f * Mathf.Sin(Mathf.Clamp01(t * 1.15f) * Mathf.PI * 0.88f + 0.12f);
                    float pleatZig = (r % 2 == 0 ? 1f : -1f) * pleatAmp;

                    for (int c = 0; c <= pCols; c++)
                    {
                        float cu = (c / (float)pCols) - 0.5f;
                        float x = centerX - cu * widthX;
                        float z = centerZ + cu * widthZ + pleatZig;
                        pPts[r, c] = new Vector3(x, y, z);
                        if (t < 0.22f)
                            pBw[r, c] = MakeWeight2(bSpine2, 0.70f, bLClav, 0.30f);
                        else if (t < 0.54f)
                            pBw[r, c] = MakeWeight2(bSpine1, 0.55f, bSpine, 0.45f);
                        else
                            pBw[r, c] = MakeWeight1(bPelvis);
                    }
                }
                AddGridToLists(verts, uvs, tris, weights, pPts, pBw, pRows, pCols, 0.9f, 2.4f, flipWinding: false, mToSmr);
                AddOffsetBackGridToLists(verts, uvs, tris, weights, pPts, pBw, 0, pRows, pCols, -0.004f, 0.9f, 2.4f, mToSmr);

                AttachSkinnedMesh(GarmentTagPrefix + "BrideRoyalSbai", baseSmr, verts, uvs, tris, weights, sbaiMat);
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
            List<Material> tempMats)
        {
            int bPelvis = GetBone(boneMap, "Bip01 Pelvis");
            int bSpine  = GetBone(boneMap, "Bip01 Spine");
            int bSpine1 = GetBone(boneMap, "Bip01 Spine1");
            int bSpine2 = GetBone(boneMap, "Bip01 Spine2");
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

            // --- A. FULL-LENGTH SKINNED SAMPOT CHONG KBEN (GROOM) / FORMAL TROUSERS (SUB-GROOM) ---
            // Completely eliminates the knee-shorts + skinny-calves silhouette!
            Texture2D pantsTex = Resources.Load<Texture2D>(isRoyalGroom ? "Characters/Groom_ChongKben" : "Characters/SubGroom_Trousers");
            Material pantsMat = MakeSilkPbrMat(pantsTex, Color.white, gloss: isRoyalGroom ? 0.42f : 0.24f, metal: isRoyalGroom ? 0.14f : 0.03f, tempMats);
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

            // --- B. CRISP 3D STANDING MANDARIN COLLAR (AV THOM) FOR BOTH ROYAL GROOM & SUB-GROOM ---
            {
                Texture2D collarTex = isRoyalGroom ? Resources.Load<Texture2D>("Characters/Groom_RoyalRobe") : null;
                Material collarMat = MakeSilkPbrMat(collarTex, isRoyalGroom ? new Color(1.0f, 0.96f, 0.84f) : new Color(0.90f, 0.86f, 0.74f), gloss: 0.42f, metal: isRoyalGroom ? 0.20f : 0.04f, tempMats);
                Vector3 neckRef = BoneRestModelPos(GetBone(boneMap, "Bip01 Neck"));
                const int cRows = 5, cSegs = 24;
                var cPts = new Vector3[cRows + 1, cSegs + 1];
                var cBw  = new BoneWeight[cRows + 1, cSegs + 1];
                for (int r = 0; r <= cRows; r++)
                {
                    // Sweep TOP -> BOTTOM so outward normals point cleanly outward (never backface-culled!)
                    float t = r / (float)cRows;
                    float y = Mathf.Lerp(neckRef.y + 0.038f, neckRef.y - 0.032f, t);
                    float rx = Mathf.Lerp(0.073f, 0.090f, t);
                    float rz = Mathf.Lerp(0.077f, 0.090f, t);
                    for (int s = 0; s <= cSegs; s++)
                    {
                        float a = (s / (float)cSegs) * Mathf.PI * 2f;
                        cPts[r, s] = new Vector3(Mathf.Cos(a) * rx, y, neckRef.z + Mathf.Sin(a) * rz);
                        cBw[r, s] = MakeWeight1(bSpine2);
                    }
                }
                var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>(); var weights = new List<BoneWeight>();
                AddGridToLists(verts, uvs, tris, weights, cPts, cBw, cRows, cSegs, 1f, 0.4f, flipWinding: false, mToSmr, uMin: 0.25f, uMax: 0.75f);
                AddOffsetBackGridToLists(verts, uvs, tris, weights, cPts, cBw, 0, cRows, cSegs, -0.004f, 1f, 0.4f, mToSmr, flipWinding: false, uMin: 0.25f, uMax: 0.75f);
                AttachSkinnedMesh(GarmentTagPrefix + "MandarinCollar", baseSmr, verts, uvs, tris, weights, collarMat);
            }

            if (!isRoyalGroom) return;

            // --- C. LONG OPEN-FRONT ROYAL GOLDEN CEREMONIAL OUTER ROBE (AV KROV — EXACT PHOTO 8!) ---
            Texture2D robeTex = Resources.Load<Texture2D>("Characters/Groom_RoyalRobe");
            Material robeMat = MakeSilkPbrMat(robeTex, new Color(1.0f, 0.96f, 0.86f), gloss: 0.46f, metal: 0.22f, tempMats);
            {
                var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>(); var weights = new List<BoneWeight>();

                Vector3 lSh = BoneRestModelPos(bLUpper), lEl = BoneRestModelPos(bLFore), lWr = BoneRestModelPos(bLHand);
                Vector3 rSh = BoneRestModelPos(bRUpper), rEl = BoneRestModelPos(bRFore), rWr = BoneRestModelPos(bRHand);
                Vector3 lHip = BoneRestModelPos(bLThigh), rHip = BoneRestModelPos(bRThigh);

                // C1: Long Open-Front Ceremonial Coat Shell wrapping from right front lapel -> around back -> to left front lapel!
                // Leaves a crisp ~13cm vertical center front opening showing Groom's golden buttoned Av Thom inner jacket & royal necklace!
                const int rows = 26, segs = 32;
                var pts = new Vector3[rows + 1, segs + 1];
                var bw  = new BoneWeight[rows + 1, segs + 1];
                float topY = Mathf.Max(lSh.y, rSh.y) + 0.048f;
                float waistY = Mathf.Max(lHip.y, rHip.y) + 0.04f;
                float hemY = waistY - 0.44f; // Flows past knees just like Photo 8!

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

        static Material MakeSilkPbrMat(Texture2D tex, Color color, float gloss, float metal, List<Material> track)
        {
            var mat = new Material(Shader.Find("Standard")) { color = color };
            if (tex) mat.mainTexture = tex;
            mat.SetFloat("_Glossiness", gloss);
            mat.SetFloat("_Metallic", metal);
            mat.enableInstancing = true;
            track?.Add(mat);
            return mat;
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
