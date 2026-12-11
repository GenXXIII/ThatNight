using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ThatNight.ChapterOne
{
    public static partial class KhmerRoyalGarmentBuilder
    {
        static Mesh BuildSmoothFemaleBodyMesh(Mesh srcMesh, Matrix4x4 smrToM, Matrix4x4 mToSmr, bool removeCollarAndPockets)
        {
            var mesh = Object.Instantiate(srcMesh);
            mesh.name = removeCollarAndPockets ? "YoungBrideSmoothBody" : "SubBrideSmoothBody";
            if (!mesh.isReadable) return mesh;
            var verts = mesh.vertices;

            // Strip Mother's back-of-head ponytail (Submesh 1 Islands #6 & #7: y=[1.398..1.684], z=[-0.236..-0.148])
            // and ponytail opacity cards (Submesh 2 Islands #0..19: z <= -0.10, preserving eyelashes at z > 0!)
            // so ZERO beige/dark ponytail shell ever pokes out behind YoungBride's or SubBride's Khmer bridal updo!
            if (mesh.subMeshCount >= 2)
            {
                var tris1 = mesh.GetTriangles(1);
                var adj1 = new List<int>[verts.Length];
                for (int i = 0; i < verts.Length; i++) adj1[i] = new List<int>(6);
                var inSub1 = new bool[verts.Length];
                for (int t = 0; t < tris1.Length; t += 3)
                {
                    int a = tris1[t], b = tris1[t + 1], c = tris1[t + 2];
                    inSub1[a] = inSub1[b] = inSub1[c] = true;
                    adj1[a].Add(b); adj1[a].Add(c);
                    adj1[b].Add(a); adj1[b].Add(c);
                    adj1[c].Add(a); adj1[c].Add(b);
                }
                var vis1 = new bool[verts.Length];
                var strip1 = new bool[verts.Length];
                var q1 = new Queue<int>();
                var isl1 = new List<int>(128);
                for (int i = 0; i < verts.Length; i++)
                {
                    if (!inSub1[i] || vis1[i]) continue;
                    isl1.Clear();
                    q1.Enqueue(i); vis1[i] = true;
                    Vector3 mn = Vector3.one * 99f, mx = -Vector3.one * 99f;
                    while (q1.Count > 0)
                    {
                        int u = q1.Dequeue();
                        isl1.Add(u);
                        Vector3 vp = smrToM.MultiplyPoint3x4(verts[u]);
                        mn = Vector3.Min(mn, vp);
                        mx = Vector3.Max(mx, vp);
                        foreach (int v in adj1[u]) if (!vis1[v]) { vis1[v] = true; q1.Enqueue(v); }
                    }
                    bool isBackPonytail = isl1.Count <= 220 && mx.z <= -0.130f;
                    if (isBackPonytail)
                        for (int k = 0; k < isl1.Count; k++) strip1[isl1[k]] = true;
                }
                var kept1 = new List<int>(tris1.Length);
                for (int t = 0; t < tris1.Length; t += 3)
                {
                    int a = tris1[t], b = tris1[t + 1], c = tris1[t + 2];
                    if (strip1[a] || strip1[b] || strip1[c]) continue;
                    kept1.Add(a); kept1.Add(b); kept1.Add(c);
                }
                mesh.SetTriangles(kept1, 1);
            }
            if (mesh.subMeshCount >= 3)
            {
                var tris2 = mesh.GetTriangles(2);
                var kept2 = new List<int>(tris2.Length);
                for (int t = 0; t < tris2.Length; t += 3)
                {
                    int a = tris2[t], b = tris2[t + 1], c = tris2[t + 2];
                    Vector3 pa = smrToM.MultiplyPoint3x4(verts[a]);
                    Vector3 pb = smrToM.MultiplyPoint3x4(verts[b]);
                    Vector3 pc = smrToM.MultiplyPoint3x4(verts[c]);
                    // Keep eyelashes (z > 0.0); strip Mother's back-of-head ponytail cards (z < -0.08)!
                    if (pa.z < -0.08f && pb.z < -0.08f && pc.z < -0.08f) continue;
                    kept2.Add(a); kept2.Add(b); kept2.Add(c);
                }
                mesh.SetTriangles(kept2, 2);
            }

            // For YoungBride: surgically remove ONLY separate floating polo T-shirt islands (collar flaps, chest pockets,
            // maroon sleeve roll-up straps #28/#29, rolled sleeve cuffs #18-#23), keep the torso 100% watertight, smooth
            // away the V-neck & pocket indents directly on the body mesh, remap bare upper-torso/arm skin UVs to pure skin,
            // and directly stitch the upper-arm rims to the forearm rims so there is ZERO gap or seam at any elbow angle!
            int torsoIslId = -1, rForeIslId = -1, lForeIslId = -1;
            int[] islandId = null;
            List<int>[] adj0 = null;
            List<int> keptSub0Tris = null;
            if (removeCollarAndPockets && mesh.subMeshCount >= 1)
            {
                var tris0 = mesh.GetTriangles(0);
                adj0 = new List<int>[verts.Length];
                for (int i = 0; i < verts.Length; i++) adj0[i] = new List<int>(6);
                var inSub0 = new bool[verts.Length];
                for (int t = 0; t < tris0.Length; t += 3)
                {
                    int a = tris0[t], b = tris0[t + 1], c = tris0[t + 2];
                    inSub0[a] = inSub0[b] = inSub0[c] = true;
                    adj0[a].Add(b); adj0[a].Add(c);
                    adj0[b].Add(a); adj0[b].Add(c);
                    adj0[c].Add(a); adj0[c].Add(b);
                }
                var vis = new bool[verts.Length];
                var stripVert = new bool[verts.Length];
                islandId = new int[verts.Length];
                for (int i = 0; i < verts.Length; i++) islandId[i] = -1;
                int nextIsl = 0;
                var q = new Queue<int>();
                var island = new List<int>(200);
                for (int i = 0; i < verts.Length; i++)
                {
                    if (!inSub0[i] || vis[i]) continue;
                    int curId = nextIsl++;
                    island.Clear();
                    q.Enqueue(i); vis[i] = true;
                    Vector3 bMin = Vector3.one * 99f, bMax = -Vector3.one * 99f;
                    while (q.Count > 0)
                    {
                        int u = q.Dequeue();
                        island.Add(u);
                        islandId[u] = curId;
                        Vector3 vp = smrToM.MultiplyPoint3x4(verts[u]);
                        bMin = Vector3.Min(bMin, vp);
                        bMax = Vector3.Max(bMax, vp);
                        var nbrs = adj0[u];
                        for (int n = 0; n < nbrs.Count; n++)
                        {
                            int v = nbrs[n];
                            if (!vis[v]) { vis[v] = true; q.Enqueue(v); }
                        }
                    }
                    int cnt = island.Count;
                    float maxAbsX = Mathf.Max(Mathf.Abs(bMin.x), Mathf.Abs(bMax.x));
                    float minAbsX = Mathf.Min(Mathf.Abs(bMin.x), Mathf.Abs(bMax.x));
                    if (cnt >= 350 && bMin.x < -0.25f && bMax.x > 0.25f) torsoIslId = curId;
                    else if (cnt >= 100 && cnt <= 200 && bMin.x > 0.25f && bMax.x < 0.62f) rForeIslId = curId;
                    else if (cnt >= 100 && cnt <= 200 && bMax.x < -0.25f && bMin.x > -0.62f) lForeIslId = curId;

                    // 1. COMPLETELY REMOVE Mother's folded polo T-shirt collar, lapels (#24, #25) AND the disconnected
                    //    sunken V-neck sternum patch (#0) — our sculpted anatomical BrideSmoothSkinMantle replaces the
                    //    entire collarbone & upper chest seamlessly with silky smooth bare skin!
                    bool isPoloCollarFlap = curId != torsoIslId && curId != rForeIslId && curId != lForeIslId
                        && cnt >= 16 && cnt <= 220 && bMin.y >= 1.26f && bMax.y <= 1.52f && maxAbsX <= 0.155f && bMin.z <= -0.02f;
                    bool isSternumVNeckPatch = curId != torsoIslId && curId != rForeIslId && curId != lForeIslId
                        && cnt <= 40 && bMin.y >= 1.26f && bMax.y <= 1.42f && maxAbsX <= 0.065f && bMin.z >= 0.005f;
                    // 2. STRIP the raised chest pocket flaps (#16, #17, #34) — solid torso triangles sit underneath them!
                    bool isChestPocketFlap = cnt <= 24 && bMin.y >= 1.29f && bMax.y <= 1.35f && minAbsX >= 0.055f && maxAbsX <= 0.155f && bMin.z >= 0.015f;
                    // 3. Rolled T-shirt sleeve cuffs (#18-#23) & maroon sleeve roll-up straps (#28-#29, cnt=33)
                    bool isSleeveCuffOrTab = cnt <= 44 && minAbsX >= 0.24f && maxAbsX <= 0.40f && bMin.y >= 1.17f && bMax.y <= 1.34f;
                    if (isPoloCollarFlap || isSternumVNeckPatch || isChestPocketFlap || isSleeveCuffOrTab)
                        for (int k = 0; k < island.Count; k++) stripVert[island[k]] = true;
                }
                keptSub0Tris = new List<int>(tris0.Length + 256);
                for (int t = 0; t < tris0.Length; t += 3)
                {
                    int a = tris0[t], b = tris0[t + 1], c = tris0[t + 2];
                    if (stripVert[a] || stripVert[b] || stripVert[c]) continue;
                    keptSub0Tris.Add(a); keptSub0Tris.Add(b); keptSub0Tris.Add(c);
                }
            }

            Vector3 lShoulder = new(-0.172f, 1.380f, -0.061f), lElbow = new(-0.359f, 1.210f, -0.063f);
            Vector3 rShoulder = new( 0.172f, 1.380f, -0.061f), rElbow = new( 0.359f, 1.210f, -0.063f);
            var uvs = mesh.uv;
            bool hasUvs = uvs != null && uvs.Length == verts.Length;

            for (int i = 0; i < verts.Length; i++)
            {
                Vector3 p = smrToM.MultiplyPoint3x4(verts[i]);
                bool mod = false;

                // Smooth out upper-arm T-shirt sleeve flare cleanly down to match exact forearm radius (~0.038m)!
                if (p.y > 1.04f && p.y < 1.46f && Mathf.Abs(p.x) > 0.160f && Mathf.Abs(p.x) < 0.35f)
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
                        ? Mathf.Lerp(0.043f, 0.038f, segT)
                        : Mathf.Lerp(0.047f, 0.036f, segT);
                    if (r > maxR && r > 1e-4f)
                    {
                        float blend = removeCollarAndPockets
                            ? Mathf.SmoothStep(0.02f, 0.12f, segT)
                            : Mathf.SmoothStep(0.02f, 0.14f, segT) * Mathf.SmoothStep(1.0f, 0.94f, segT);
                        p = axisPt + radial * (Mathf.Lerp(r, maxR, blend * 0.96f) / r);
                        mod = true;
                    }
                }

                // For YoungBride: remap ALL bare upper torso, sternum (#0), collarbone, shoulders & upper arms
                // to pure bare-skin UV (0.50, 0.51), round Mother's boxy T-shirt shoulders, and tuck
                // Mother's chest-pocket bulge & V-neck lip safely inward beneath the smooth Sbai & skin mantle!
                if (removeCollarAndPockets && hasUvs && islandId != null)
                {
                    bool isSternumPatch = islandId[i] >= 0 && islandId[i] != torsoIslId && islandId[i] != rForeIslId && islandId[i] != lForeIslId
                        && p.y >= 1.25f && p.y <= 1.42f && Mathf.Abs(p.x) <= 0.08f && p.z > 0.005f;
                    if ((islandId[i] == torsoIslId && (p.y >= 1.16f || Mathf.Abs(p.x) >= 0.155f)) || isSternumPatch)
                    {
                        uvs[i] = new Vector2(0.50f, 0.51f);

                        // 1. Gently sculpt Mother's angular T-shirt shoulder caps into sleek rounded bare female shoulders (NO flat shelf!)
                        float absX = Mathf.Abs(p.x);
                        if (absX >= 0.115f && absX <= 0.265f && p.y >= 1.30f && p.y <= 1.48f)
                        {
                            float shT = Mathf.Clamp01((absX - 0.115f) / 0.145f);
                            // Smooth parabolic anatomical shoulder-to-deltoid arc (curved, never flat!)
                            float maxShY = 1.432f - 0.082f * (shT * shT * 0.65f + shT * 0.35f);
                            if (p.y > maxShY)
                            {
                                p.y = Mathf.Lerp(p.y, maxShY, 0.85f);
                                mod = true;
                            }
                            if (absX >= 0.148f && absX <= 0.255f && p.y >= 1.31f && p.y <= 1.44f)
                            {
                                float dzSh = p.z + 0.048f;
                                if (Mathf.Abs(dzSh) > 0.044f)
                                {
                                    p.z = -0.048f + Mathf.Sign(dzSh) * Mathf.Lerp(Mathf.Abs(dzSh), 0.044f, 0.78f);
                                    mod = true;
                                }
                            }
                        }

                        // 2. Tuck any remaining chest-pocket ridge (y = 1.22..1.355) inward so ZERO skin ever pokes through the yellow Sbai!
                        if (p.y >= 1.22f && p.y <= 1.355f && absX <= 0.155f && p.z > 0.032f)
                        {
                            p.z -= 0.012f;
                            mod = true;
                        }

                        // 3. Tuck Mother's jagged polo V-neck rim & upper chest (y = 1.31..1.48, |x| <= 0.142) safely inward
                        //    behind our silky-smooth sculpted collarbone & décolletage skin mantle so ZERO V-neck seam ever shows!
                        if (p.y >= 1.305f && p.y <= 1.485f && absX <= 0.145f)
                        {
                            float envY = SmoothRange(1.305f, 1.355f, p.y);
                            float envX = SmoothRange(0.145f, 0.095f, absX);
                            float env = envY * envX;
                            if (env > 0.001f)
                            {
                                float dz = p.z + 0.048f;
                                float r = Mathf.Sqrt(p.x * p.x + dz * dz);
                                if (r > 0.032f)
                                {
                                    float targetR = Mathf.Max(0.028f, r - 0.018f * env);
                                    float s = targetR / r;
                                    p.x *= s;
                                    p.z = dz * s - 0.048f;
                                    p.y -= 0.006f * env;
                                    mod = true;
                                }
                            }
                        }
                    }
                }

                // For YoungBride: tuck Mother's untucked loose blouse hem (y = 0.88..1.12) smoothly inward into a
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

            // For YoungBride: 4 iterations of gentle Laplacian smoothing over the collarbone/V-neck/upper-chest zone
            // melts away Mother's folded V-neck lip & chest pocket indent into silky bare skin with ZERO holes!
            if (removeCollarAndPockets && islandId != null && torsoIslId >= 0 && adj0 != null)
            {
                var posM = new Vector3[verts.Length];
                for (int i = 0; i < verts.Length; i++) posM[i] = smrToM.MultiplyPoint3x4(verts[i]);

                // Identify neck-top seam boundary verts so we keep the head/neck seam 100% locked
                var isBoundary = new bool[verts.Length];
                if (keptSub0Tris != null)
                {
                    var ec = new Dictionary<long, int>(keptSub0Tris.Count);
                    for (int t = 0; t < keptSub0Tris.Count; t += 3)
                    {
                        int a = keptSub0Tris[t], b = keptSub0Tris[t + 1], c = keptSub0Tris[t + 2];
                        void CountE(int u, int v)
                        {
                            long k = u < v ? ((long)u << 32) | (uint)v : ((long)v << 32) | (uint)u;
                            ec[k] = ec.TryGetValue(k, out int cntE) ? cntE + 1 : 1;
                        }
                        CountE(a, b); CountE(b, c); CountE(c, a);
                    }
                    foreach (var kv in ec)
                    {
                        if (kv.Value == 1)
                        {
                            isBoundary[(int)(kv.Key >> 32)] = true;
                            isBoundary[(int)(kv.Key & 0xFFFFFFFFL)] = true;
                        }
                    }
                }

                var nextPos = new Vector3[verts.Length];
                for (int iter = 0; iter < 8; iter++)
                {
                    System.Array.Copy(posM, nextPos, verts.Length);
                    for (int i = 0; i < verts.Length; i++)
                    {
                        // CRITICAL: Always keep ALL open mesh boundary vertices locked so Laplacian smoothing NEVER pulls open gaps!
                        if (islandId[i] != torsoIslId || isBoundary[i]) continue;
                        Vector3 p = posM[i];
                        bool inChestNeck = p.y >= 1.24f && p.y <= 1.466f && Mathf.Abs(p.x) <= 0.215f && p.z >= -0.045f;
                        bool inUpperArm  = p.y >= 1.15f && p.y <= 1.44f && Mathf.Abs(p.x) > 0.165f && Mathf.Abs(p.x) < 0.34f;
                        if (!inChestNeck && !inUpperArm) continue;

                        var nbrs = adj0[i];
                        if (nbrs.Count < 3) continue;
                        Vector3 avg = Vector3.zero;
                        int cntN = 0;
                        for (int n = 0; n < nbrs.Count; n++)
                        {
                            int nb = nbrs[n];
                            if (islandId[nb] != torsoIslId) continue;
                            avg += posM[nb];
                            cntN++;
                        }
                        if (cntN >= 3)
                            nextPos[i] = Vector3.Lerp(p, avg / cntN, inChestNeck ? 0.65f : 0.45f);
                    }
                    System.Array.Copy(nextPos, posM, verts.Length);
                }
                for (int i = 0; i < verts.Length; i++)
                    if (islandId[i] == torsoIslId) verts[i] = mToSmr.MultiplyPoint3x4(posM[i]);
            }

            // For YoungBride: stitch open upper-arm rims (torsoIslId) directly to forearm top rims (rForeIslId / lForeIslId)
            // using shared rim vertices + 1 smooth mid-ring with interpolated BoneWeights and verified outward normals!
            if (removeCollarAndPockets && keptSub0Tris != null && islandId != null && torsoIslId >= 0)
            {
                var vList  = new List<Vector3>(verts);
                var uvList = hasUvs ? new List<Vector2>(uvs) : null;
                var bwArr  = mesh.boneWeights;
                var bwList = (bwArr != null && bwArr.Length == verts.Length) ? new List<BoneWeight>(bwArr) : null;

                var edgeCnt = new Dictionary<long, int>(keptSub0Tris.Count);
                for (int t = 0; t < keptSub0Tris.Count; t += 3)
                {
                    int a = keptSub0Tris[t], b = keptSub0Tris[t + 1], c = keptSub0Tris[t + 2];
                    void AddE(int u, int v)
                    {
                        long k = u < v ? ((long)u << 32) | (uint)v : ((long)v << 32) | (uint)u;
                        edgeCnt[k] = edgeCnt.TryGetValue(k, out int cE) ? cE + 1 : 1;
                    }
                    AddE(a, b); AddE(b, c); AddE(c, a);
                }

                void StitchArmRim(float sideSign, int foreId, Vector3 shoulderM, Vector3 elbowM)
                {
                    if (foreId < 0) return;
                    var upperRim = new List<int>();
                    var foreRim  = new List<int>();
                    var seenU = new HashSet<int>();
                    var seenF = new HashSet<int>();

                    foreach (var kv in edgeCnt)
                    {
                        if (kv.Value != 1) continue;
                        int u = (int)(kv.Key >> 32);
                        int v = (int)(kv.Key & 0xFFFFFFFFL);
                        void TryAdd(int idx)
                        {
                            Vector3 p = smrToM.MultiplyPoint3x4(vList[idx]);
                            if (sideSign * p.x < 0.23f || sideSign * p.x > 0.39f || p.y < 1.15f || p.y > 1.35f) return;
                            if (islandId[idx] == torsoIslId && seenU.Add(idx)) upperRim.Add(idx);
                            else if (islandId[idx] == foreId && seenF.Add(idx)) foreRim.Add(idx);
                        }
                        TryAdd(u); TryAdd(v);
                    }
                    if (upperRim.Count < 4 || foreRim.Count < 4) return;

                    Vector3 axis = (elbowM - shoulderM).normalized;
                    Vector3 refU = Vector3.Cross(axis, Vector3.forward);
                    if (refU.sqrMagnitude < 1e-4f) refU = Vector3.Cross(axis, Vector3.up);
                    refU.Normalize();
                    Vector3 refV = Vector3.Cross(axis, refU).normalized;

                    Vector3 avgU = Vector3.zero, avgF = Vector3.zero;
                    foreach (int idx in upperRim) avgU += smrToM.MultiplyPoint3x4(vList[idx]);
                    avgU /= upperRim.Count;
                    foreach (int idx in foreRim) avgF += smrToM.MultiplyPoint3x4(vList[idx]);
                    avgF /= foreRim.Count;
                    Vector3 midAxis = 0.5f * (avgU + avgF);

                    float AngleOf(int idx, Vector3 ctr)
                    {
                        Vector3 d = smrToM.MultiplyPoint3x4(vList[idx]) - ctr;
                        float ang = Mathf.Atan2(Vector3.Dot(d, refV), Vector3.Dot(d, refU));
                        return ang < 0f ? ang + Mathf.PI * 2f : ang;
                    }
                    upperRim.Sort((a, b) => AngleOf(a, avgU).CompareTo(AngleOf(b, avgU)));
                    foreRim.Sort((a, b) => AngleOf(a, avgF).CompareTo(AngleOf(b, avgF)));

                    // Align foreRim starting index to closest angular match with upperRim[0]
                    float a0 = AngleOf(upperRim[0], avgU);
                    int bestShift = 0; float bestDiff = 999f;
                    for (int k = 0; k < foreRim.Count; k++)
                    {
                        float d = Mathf.Abs(Mathf.DeltaAngle(a0 * Mathf.Rad2Deg, AngleOf(foreRim[k], avgF) * Mathf.Rad2Deg));
                        if (d < bestDiff) { bestDiff = d; bestShift = k; }
                    }
                    if (bestShift > 0)
                    {
                        var shifted = new List<int>(foreRim.Count);
                        for (int k = 0; k < foreRim.Count; k++) shifted.Add(foreRim[(k + bestShift) % foreRim.Count]);
                        foreRim = shifted;
                    }

                    // Create one smooth intermediate ring with blended BoneWeights so elbow flexion stays silky-smooth!
                    int nMid = Mathf.Max(upperRim.Count, foreRim.Count);
                    var midRing = new int[nMid];
                    for (int k = 0; k < nMid; k++)
                    {
                        int iu = upperRim[(k * upperRim.Count) / nMid];
                        int ifo = foreRim[(k * foreRim.Count) / nMid];
                        Vector3 pu = smrToM.MultiplyPoint3x4(vList[iu]);
                        Vector3 pf = smrToM.MultiplyPoint3x4(vList[ifo]);
                        Vector3 pm = 0.5f * (pu + pf);
                        midRing[k] = vList.Count;
                        vList.Add(mToSmr.MultiplyPoint3x4(pm));
                        if (uvList != null) uvList.Add(new Vector2(0.50f, 0.51f));
                        if (bwList != null)
                        {
                            // Blend dominant bone of upper rim with dominant bone of forearm rim 50/50
                            var bwu = bwList[iu];
                            var bwf = bwList[ifo];
                            bwList.Add(bwu.boneIndex0 == bwf.boneIndex0
                                ? MakeWeight1(bwu.boneIndex0)
                                : MakeWeight2(bwu.boneIndex0, 0.5f, bwf.boneIndex0, 0.5f));
                        }
                    }

                    void AddOutwardTri(int a, int b, int c)
                    {
                        if (a == b || b == c || c == a) return;
                        Vector3 pa = smrToM.MultiplyPoint3x4(vList[a]);
                        Vector3 pb = smrToM.MultiplyPoint3x4(vList[b]);
                        Vector3 pc = smrToM.MultiplyPoint3x4(vList[c]);
                        Vector3 fn = Vector3.Cross(pb - pa, pc - pa);
                        Vector3 ctr = (pa + pb + pc) * (1f / 3f);
                        Vector3 outDir = ctr - (midAxis + axis * Vector3.Dot(ctr - midAxis, axis));
                        if (Vector3.Dot(fn, outDir) < 0f) { int tmp = b; b = c; c = tmp; }
                        keptSub0Tris.Add(a); keptSub0Tris.Add(b); keptSub0Tris.Add(c);
                    }

                    void StitchLoops(IList<int> loopA, IList<int> loopB)
                    {
                        int nA = loopA.Count, nB = loopB.Count;
                        int iA = 0, iB = 0;
                        while (iA < nA || iB < nB)
                        {
                            float fracA = (iA + 1) / (float)nA;
                            float fracB = (iB + 1) / (float)nB;
                            int curA = loopA[iA % nA], curB = loopB[iB % nB];
                            if (iA < nA && (iB >= nB || fracA <= fracB))
                            {
                                int nxtA = loopA[(iA + 1) % nA];
                                AddOutwardTri(curA, nxtA, curB);
                                iA++;
                            }
                            else
                            {
                                int nxtB = loopB[(iB + 1) % nB];
                                AddOutwardTri(curA, nxtB, curB);
                                iB++;
                            }
                        }
                    }

                    StitchLoops(upperRim, midRing);
                    StitchLoops(midRing, foreRim);
                }

                StitchArmRim(+1f, rForeIslId, rShoulder, rElbow);
                StitchArmRim(-1f, lForeIslId, lShoulder, lElbow);

                mesh.normals = null;
                mesh.tangents = null;
                mesh.uv2 = null;
                mesh.colors = null;
                mesh.vertices = vList.ToArray();
                if (uvList != null) mesh.uv = uvList.ToArray();
                if (bwList != null) mesh.boneWeights = bwList.ToArray();
                mesh.SetTriangles(keptSub0Tris, 0);
            }
            else
            {
                mesh.vertices = verts;
                if (hasUvs) mesh.uv = uvs;
            }

            mesh.RecalculateNormals();

            // For YoungBride: guarantee smooth outward anatomical normals across the collarbone, neck & upper chest
            // so ZERO folded-inward polo V-neck lip or pocket-slit shadow line can ever render dark!
            if (removeCollarAndPockets && islandId != null && torsoIslId >= 0)
            {
                var finalVerts = mesh.vertices;
                var finalNorms = mesh.normals;
                if (finalNorms != null && finalNorms.Length == finalVerts.Length)
                {
                    for (int i = 0; i < islandId.Length && i < finalNorms.Length; i++)
                    {
                        if (islandId[i] < 0 || islandId[i] == rForeIslId || islandId[i] == lForeIslId) continue;
                        Vector3 p = smrToM.MultiplyPoint3x4(finalVerts[i]);
                        if (p.y >= 1.235f && p.y <= 1.472f && Mathf.Abs(p.x) <= 0.155f && p.z >= -0.035f)
                        {
                            Vector3 nM = smrToM.MultiplyVector(finalNorms[i]).normalized;
                            Vector3 smoothOut = new Vector3(p.x * 1.20f, Mathf.Clamp((p.y - 1.33f) * 1.6f, -0.22f, 0.35f), Mathf.Max(0.02f, p.z + 0.045f)).normalized;
                            float dot = Vector3.Dot(nM, smoothOut);
                            if (dot < 0.88f)
                            {
                                Vector3 fixedM = Vector3.Slerp(nM, smoothOut, Mathf.InverseLerp(0.88f, 0.15f, dot)).normalized;
                                finalNorms[i] = mToSmr.MultiplyVector(fixedM).normalized;
                            }
                        }
                    }
                    mesh.normals = finalNorms;
                }
            }

            mesh.RecalculateTangents();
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

        /// <summary>
        /// Authentic bald Cambodian Theravada Buddhist Monk (Preah Song) body mesh:
        /// removes Submesh 2 (GroomHair, all 490 3D hair triangles) completely while preserving the
        /// watertight facial/cranial topology (smooth shaved cranium dome is fitted in KhmerCharacterStyler!).
        /// </summary>
        static Mesh BuildBaldMonkBodyMesh(Mesh srcMesh, Matrix4x4 smrToM, Matrix4x4 mToSmr)
        {
            var mesh = BuildSmoothMaleBodyMesh(srcMesh, smrToM, mToSmr);
            mesh.name = "BaldBuddhistMonkBody";
            if (!mesh.isReadable) return mesh;
            if (mesh.subMeshCount >= 3)
                mesh.SetTriangles(System.Array.Empty<int>(), 2);
            mesh.RecalculateBounds();
            return mesh;
        }

        // =========================================================================
        // 2. REAL 3D SKINNED ROYAL BRIDAL SBAI, SHOULDER CAPE, WAIST BELT & HIP FAN
        // =========================================================================
    }
}
