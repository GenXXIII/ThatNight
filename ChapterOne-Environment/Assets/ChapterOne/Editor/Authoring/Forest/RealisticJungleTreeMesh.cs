using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Random = UnityEngine.Random;

namespace ThatNight.ChapterOne.Editor
{
    /// <summary>
    /// Builds ONE shared realistic Cambodian hardwood rainforest tree mesh (2 submeshes: bark + leaves)
    /// featuring a gnarled fluted trunk bole splitting into 3 crooked primary trunk leaders, 7 grounded
    /// buttress roots, multi-tiered branches, and lush double-sided Mango-leaf foliage sprays.
    /// </summary>
    static class RealisticJungleTreeMesh
    {
        public const float UnitTreeHeight = 32f;

        public static Mesh BuildAndSave(string meshPath)
        {
            var barkVerts = new List<Vector3>();
            var barkUvs = new List<Vector2>();
            var barkCols = new List<Color>();
            var barkTris = new List<int>();
            var seamGroups = new List<(int start, int rows, int segs)>();

            void AddSmoothClosedGrid(Vector3[,] grid, float uTile, float vTile, Color botCol, Color topCol)
            {
                int rows = grid.GetLength(0);
                int segs = grid.GetLength(1);
                int baseIdx = barkVerts.Count;
                int stride = segs + 1;
                seamGroups.Add((baseIdx, rows, segs));

                for (int r = 0; r < rows; r++)
                {
                    float v = r / (float)(rows - 1);
                    Color c = Color.Lerp(botCol, topCol, v);
                    for (int s = 0; s <= segs; s++)
                    {
                        int srcS = s % segs;
                        barkVerts.Add(grid[r, srcS]);
                        barkUvs.Add(new Vector2((s / (float)segs) * uTile, v * vTile));
                        barkCols.Add(c);
                    }
                }
                for (int r = 0; r < rows - 1; r++)
                {
                    for (int s = 0; s < segs; s++)
                    {
                        int i00 = baseIdx + r * stride + s;
                        int i10 = baseIdx + (r + 1) * stride + s;
                        int i11 = i10 + 1;
                        int i01 = i00 + 1;
                        barkTris.Add(i00); barkTris.Add(i10); barkTris.Add(i11);
                        barkTris.Add(i00); barkTris.Add(i11); barkTris.Add(i01);
                    }
                }
            }

            void AddTube(List<Vector3> pts, List<float> radii, int sides, Color startCol, Color endCol, float gnarlAmp = 0.09f, float buttressRidge = 1f)
            {
                int count = pts.Count;
                if (count < 2) return;
                var rings = new Vector3[count, sides];

                Vector3 prevFwd = (pts[1] - pts[0]).normalized;
                if (prevFwd.sqrMagnitude < 1e-6f) prevFwd = Vector3.up;
                Vector3 upRef = Mathf.Abs(prevFwd.y) > 0.88f ? Vector3.forward : Vector3.up;
                Vector3 right = Vector3.Cross(prevFwd, upRef).normalized;
                Vector3 up = Vector3.Cross(right, prevFwd).normalized;

                for (int k = 0; k < count; k++)
                {
                    float kt = k / (float)(count - 1);
                    Vector3 fwd = k == 0 ? (pts[1] - pts[0]) : (k == count - 1 ? (pts[k] - pts[k - 1]) : (pts[k + 1] - pts[k - 1]));
                    if (fwd.sqrMagnitude < 1e-6f) fwd = prevFwd;
                    fwd.Normalize();

                    if (k > 0)
                    {
                        Quaternion rot = Quaternion.FromToRotation(prevFwd, fwd);
                        right = (rot * right).normalized;
                        up = Vector3.Cross(right, fwd).normalized;
                        right = Vector3.Cross(fwd, up).normalized;
                        prevFwd = fwd;
                    }

                    Vector3 ringRight = right;
                    Vector3 ringUp = up;
                    if (buttressRidge > 1.01f)
                    {
                        Vector3 worldUpProj = Vector3.up - fwd * Vector3.Dot(Vector3.up, fwd);
                        if (worldUpProj.sqrMagnitude > 0.01f)
                        {
                            ringUp = worldUpProj.normalized;
                            ringRight = Vector3.Cross(fwd, ringUp).normalized;
                        }
                    }

                    float r = radii[k];
                    float ridge = Mathf.Lerp(buttressRidge, 1.0f, Mathf.SmoothStep(0f, 0.48f, kt));
                    for (int s = 0; s < sides; s++)
                    {
                        float a = s * (Mathf.PI * 2f / sides);
                        float gnarl = 1f + gnarlAmp * Mathf.Sin(a * 3f + k * 0.85f);
                        float ca = Mathf.Cos(a);
                        float sa = Mathf.Sin(a);
                        float yMult = sa > 0f ? ridge : Mathf.Lerp(1.05f, 0.78f, kt);
                        rings[k, s] = pts[k] + ringRight * (ca * r * gnarl) + ringUp * (sa * r * gnarl * yMult);
                    }
                }
                AddSmoothClosedGrid(rings, 2f, 4f, startCol, endCol);
            }

            // A. Gnarled Cambodian hardwood trunk bole (height 13.4m, deep -2.4m soil skirt, organic knots & rough vertical flutes)
            const int trunkRings = 16, trunkSegs = 14;
            const float trunkH = 13.4f;
            var trunkGrid = new Vector3[trunkRings + 1, trunkSegs];
            Vector3 TrunkSpine(float u) => new(
                Mathf.Sin(u * 2.6f) * 0.58f + Mathf.Sin(u * 6.5f) * 0.11f + u * 0.34f,
                u * trunkH - 2.4f,
                Mathf.Cos(u * 2.2f - 0.6f) * 0.48f + Mathf.Cos(u * 5.8f) * 0.09f - 0.30f
            );

            for (int r = 0; r <= trunkRings; r++)
            {
                float u = r / (float)trunkRings;
                Vector3 c = TrunkSpine(u);
                float rootFlare = Mathf.Pow(1f - u, 3.0f) * 0.62f;
                float forkSwell = Mathf.Pow(Mathf.Max(0f, u - 0.66f) / 0.34f, 1.5f) * 0.16f;
                // Organic trunk swelling / gnarled bark burls at irregular heights
                float burlSwell = Mathf.Sin(u * 9.5f + 0.7f) * 0.055f + Mathf.Cos(u * 15.2f) * 0.032f;
                float baseRad = Mathf.Lerp(0.88f, 0.56f, Mathf.Pow(u, 0.75f)) + rootFlare + forkSwell + burlSwell;

                for (int s = 0; s < trunkSegs; s++)
                {
                    float a = s * (Mathf.PI * 2f / trunkSegs);
                    // Deep rough vertical bark flutes + irregular gnarled bark knots so the 3D silhouette is never smooth!
                    float flute = Mathf.Sin(a * 7f + u * 0.65f) * (0.075f + 0.19f * Mathf.Pow(1f - u, 1.75f))
                                + Mathf.Cos(a * 5f - u * 2.8f) * 0.068f
                                + Mathf.Sin(a * 3f + u * 7.4f) * 0.055f
                                + Mathf.Cos(a * 9f + u * 11.5f) * 0.028f;
                    float rad = baseRad * (1f + flute);
                    trunkGrid[r, s] = c + new Vector3(Mathf.Cos(a) * rad, 0f, Mathf.Sin(a) * rad);
                }
            }
            AddSmoothClosedGrid(trunkGrid, 3f, 5f, new Color(0.70f, 0.76f, 0.66f), new Color(0.88f, 0.88f, 0.86f));

            // B. 7 Grounded Buttress Roots + Forked Surface Toes
            Vector3 baseCenter = TrunkSpine(0.175f);
            for (int i = 0; i < 7; i++)
            {
                float ang = i * (Mathf.PI * 2f / 7f) + Random.Range(-0.15f, 0.15f);
                Vector2 d2 = new(Mathf.Cos(ang), Mathf.Sin(ang));
                Vector2 p2 = new(-d2.y, d2.x);
                float len = Random.Range(2.85f, 3.95f);
                float startY = Random.Range(1.55f, 2.55f);
                float startR = Random.Range(0.25f, 0.35f);
                float wiggle = Random.Range(-0.48f, 0.48f);

                var rPts = new List<Vector3>();
                var rRad = new List<float>();
                const int rSteps = 8;
                for (int k = 0; k <= rSteps; k++)
                {
                    float t = k / (float)rSteps;
                    float dist = Mathf.Lerp(0.32f, len, Mathf.Pow(t, 0.94f));
                    float side = Mathf.Sin(t * Mathf.PI * 1.9f) * wiggle * Mathf.SmoothStep(0.16f, 0.9f, t);
                    Vector2 xz = new Vector2(baseCenter.x, baseCenter.z) + d2 * dist + p2 * side;

                    float arch = Mathf.Pow(1f - t, 3.8f) * startY;
                    float surface = Mathf.Lerp(0.24f, 0.04f, Mathf.SmoothStep(0.24f, 0.72f, t))
                                  + Mathf.Sin(t * Mathf.PI * 2.2f) * 0.05f * (1f - t);
                    float dip = Mathf.SmoothStep(0.68f, 1.0f, t) * -1.45f;
                    rPts.Add(new Vector3(xz.x, arch + surface + dip, xz.y));
                    rRad.Add(Mathf.Lerp(startR, 0.045f, Mathf.Pow(t, 0.78f)));
                }
                AddTube(rPts, rRad, 7, new Color(0.66f, 0.74f, 0.62f), new Color(0.76f, 0.74f, 0.68f), 0.07f, 1.45f);

                if (i % 2 == 0)
                {
                    Vector3 splitPt = rPts[3];
                    float fAng = ang + (i % 4 == 0 ? 0.52f : -0.52f);
                    Vector2 fd = new(Mathf.Cos(fAng), Mathf.Sin(fAng));
                    Vector2 fp = new(-fd.y, fd.x);
                    float fLen = Random.Range(1.20f, 1.85f);
                    float fWig = Random.Range(-0.24f, 0.24f);
                    var fPts = new List<Vector3>();
                    var fRad = new List<float>();
                    for (int k = 0; k <= 4; k++)
                    {
                        float t = k / 4f;
                        Vector2 xz = new Vector2(splitPt.x, splitPt.z) + fd * (t * fLen) + fp * (Mathf.Sin(t * Mathf.PI * 1.4f) * fWig);
                        float y = Mathf.Lerp(Mathf.Clamp(splitPt.y, 0.12f, 0.28f), -1.15f, Mathf.Pow(t, 0.85f)) + Mathf.Sin(t * Mathf.PI) * 0.06f;
                        fPts.Add(new Vector3(xz.x, y, xz.y));
                        fRad.Add(Mathf.Lerp(rRad[3] * 0.72f, 0.035f, t));
                    }
                    AddTube(fPts, fRad, 5, new Color(0.66f, 0.74f, 0.62f), new Color(0.74f, 0.72f, 0.66f), 0.05f, 1.10f);
                }
            }

            // C. Multi-Tiered Hardwood Forked Crown (3 lower limbs + 3 crooked primary leaders + 6 mid/upper boughs)
            var leafAnchors = new List<(Vector3 pos, float size)>();

            for (int lb = 0; lb < 3; lb++)
            {
                float a = lb * (Mathf.PI * 2f / 3f) + Random.Range(-0.35f, 0.35f) + 0.55f;
                Vector3 orig = TrunkSpine(Random.Range(0.76f, 0.90f));
                Vector3 dir = new(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 perp = new(-dir.z, 0f, dir.x);
                float reach = Random.Range(6.2f, 8.6f);
                float rise = Random.Range(3.2f, 5.2f);
                float crook = Random.Range(-1.3f, 1.3f);

                var pts = new List<Vector3>();
                var rads = new List<float>();
                for (int k = 0; k <= 5; k++)
                {
                    float t = k / 5f;
                    pts.Add(orig + dir * (reach * t) + perp * (Mathf.Sin(t * 3.5f) * crook * t)
                          + Vector3.up * (rise * Mathf.Pow(t, 0.85f) + Mathf.Sin(t * Mathf.PI) * 0.8f));
                    rads.Add(Mathf.Lerp(0.34f, 0.06f, Mathf.Pow(t, 0.8f)));
                }
                AddTube(pts, rads, 5, new Color(0.84f, 0.84f, 0.82f), new Color(0.76f, 0.76f, 0.74f), 0.10f, 1f);
                leafAnchors.Add((pts[3], 3.8f));
                leafAnchors.Add((pts[5], 4.4f));

                Vector3 fOrig = pts[2];
                float fa = a + (lb % 2 == 0 ? 0.65f : -0.65f);
                Vector3 fDir = new Vector3(Mathf.Cos(fa), Random.Range(0.22f, 0.46f), Mathf.Sin(fa)).normalized;
                var fPts = new List<Vector3>();
                var fRad = new List<float>();
                for (int k = 0; k <= 3; k++)
                {
                    float t = k / 3f;
                    fPts.Add(fOrig + fDir * (t * 4.2f) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * 0.45f));
                    fRad.Add(Mathf.Lerp(rads[2] * 0.65f, 0.045f, t));
                }
                AddTube(fPts, fRad, 4, new Color(0.82f, 0.82f, 0.80f), new Color(0.74f, 0.74f, 0.72f), 0.08f, 1f);
                leafAnchors.Add((fPts[3], 3.6f));
            }

            Vector3 forkOrigin = TrunkSpine(0.95f);
            for (int p = 0; p < 3; p++)
            {
                float pa = p * (Mathf.PI * 2f / 3f) + Random.Range(-0.28f, 0.28f);
                Vector3 dir = new(Mathf.Cos(pa), 0f, Mathf.Sin(pa));
                Vector3 perp = new(-dir.z, 0f, dir.x);
                float spread = p == 0 ? Random.Range(3.6f, 5.2f) : Random.Range(5.4f, 8.2f);
                float climb = p == 0 ? Random.Range(15.5f, 17.5f) : Random.Range(12.8f, 15.8f);
                float crook1 = Random.Range(-1.45f, 1.45f);
                float crook2 = Random.Range(-0.95f, 0.95f);
                float rad0 = p == 0 ? 0.46f : Random.Range(0.38f, 0.44f);

                var lPts = new List<Vector3>();
                var lRad = new List<float>();
                const int lSteps = 6;
                for (int k = 0; k <= lSteps; k++)
                {
                    float t = k / (float)lSteps;
                    float outCurve = Mathf.Pow(t, 0.78f) * spread;
                    float swerve = Mathf.Sin(t * 4.2f) * crook1 * t + Mathf.Cos(t * 2.5f) * crook2 * t * (1f - t);
                    float upCurve = climb * Mathf.Pow(t, 0.92f) + Mathf.Sin(t * Mathf.PI) * 0.9f;
                    Vector3 pt = k == 0 ? forkOrigin - Vector3.up * 0.5f : forkOrigin + dir * outCurve + perp * swerve + Vector3.up * upCurve;
                    lPts.Add(pt);
                    lRad.Add(Mathf.Lerp(rad0, 0.085f, Mathf.Pow(t, 0.82f)));
                }
                AddTube(lPts, lRad, 6, new Color(0.86f, 0.86f, 0.84f), new Color(0.76f, 0.76f, 0.74f), 0.11f, 1f);
                leafAnchors.Add((lPts[4], 4.4f));
                leafAnchors.Add((lPts[6], 5.2f));

                for (int sb = 0; sb < 2; sb++)
                {
                    int attachIdx = sb == 0 ? 2 : 4;
                    Vector3 sOrig = lPts[attachIdx];
                    float sa = pa + (sb == 0 ? 0.78f : -0.82f) + Random.Range(-0.22f, 0.22f);
                    Vector3 sDir = new(Mathf.Cos(sa), 0f, Mathf.Sin(sa));
                    Vector3 sPerp = new(-sDir.z, 0f, sDir.x);
                    float sReach = sb == 0 ? Random.Range(4.8f, 6.8f) : Random.Range(3.6f, 5.4f);
                    float sRise = sb == 0 ? Random.Range(2.4f, 4.2f) : Random.Range(2.8f, 4.6f);
                    float sCrook = Random.Range(-0.85f, 0.85f);

                    var sPts = new List<Vector3>();
                    var sRad = new List<float>();
                    for (int k = 0; k <= 4; k++)
                    {
                        float t = k / 4f;
                        sPts.Add(sOrig + sDir * (sReach * t) + sPerp * (Mathf.Sin(t * 3.4f) * sCrook * t)
                               + Vector3.up * (sRise * Mathf.Sin(t * Mathf.PI * 0.65f) + t * 0.9f));
                        sRad.Add(Mathf.Lerp(lRad[attachIdx] * 0.72f, 0.045f, Mathf.Pow(t, 0.8f)));
                    }
                    AddTube(sPts, sRad, 5, new Color(0.84f, 0.84f, 0.82f), new Color(0.74f, 0.74f, 0.72f), 0.09f, 1f);
                    leafAnchors.Add((sPts[2], 3.8f));
                    leafAnchors.Add((sPts[4], 4.5f));
                }
            }

            // D. Submesh 1: Double-Sided Feathery Mango-Leaf Canopy Sprays (separate vertices + spherical canopy normals)
            int leafVertStart = barkVerts.Count;
            var leafTris = new List<int>();
            Vector3 crownCenter = new(0f, 19.5f, 0f);
            foreach (var anchor in leafAnchors)
            {
                int sprays = anchor.size > 4.6f ? 8 : 6;
                for (int s = 0; s < sprays; s++)
                {
                    Vector3 off = Random.insideUnitSphere;
                    off.y *= 0.52f;
                    Vector3 root = anchor.pos + off * (anchor.size * 0.65f);
                    float la = Random.Range(0f, Mathf.PI * 2f);
                    Vector3 d = new Vector3(Mathf.Cos(la), Random.Range(-0.24f, 0.34f), Mathf.Sin(la)).normalized;
                    Vector3 side = Vector3.Cross(d, Vector3.up);
                    if (side.sqrMagnitude < 0.01f) side = Vector3.right;
                    side = side.normalized * Random.Range(1.75f, 2.85f);
                    float len = Random.Range(3.1f, 5.1f);
                    Color col = new(Random.Range(0.82f, 1.08f), Random.Range(0.90f, 1.15f), Random.Range(0.74f, 1.00f));

                    Vector3 a0 = root - d * 0.4f, b0 = root + d * len;
                    Vector3 p0 = a0 - side * 0.38f, p1 = a0 + side * 0.38f, p2 = b0 + side * 0.44f, p3 = b0 - side * 0.44f;

                    int fIdx = barkVerts.Count;
                    barkVerts.Add(p0); barkVerts.Add(p1); barkVerts.Add(p2); barkVerts.Add(p3);
                    barkUvs.Add(new Vector2(0f, 0f)); barkUvs.Add(new Vector2(1f, 0f));
                    barkUvs.Add(new Vector2(1f, 1f)); barkUvs.Add(new Vector2(0f, 1f));
                    barkCols.Add(col); barkCols.Add(col); barkCols.Add(col); barkCols.Add(col);
                    leafTris.Add(fIdx); leafTris.Add(fIdx + 1); leafTris.Add(fIdx + 2);
                    leafTris.Add(fIdx); leafTris.Add(fIdx + 2); leafTris.Add(fIdx + 3);

                    Color underCol = col * 0.84f; underCol.a = 1f;
                    int bIdx = barkVerts.Count;
                    barkVerts.Add(p0); barkVerts.Add(p1); barkVerts.Add(p2); barkVerts.Add(p3);
                    barkUvs.Add(new Vector2(0f, 0f)); barkUvs.Add(new Vector2(1f, 0f));
                    barkUvs.Add(new Vector2(1f, 1f)); barkUvs.Add(new Vector2(0f, 1f));
                    barkCols.Add(underCol); barkCols.Add(underCol); barkCols.Add(underCol); barkCols.Add(underCol);
                    leafTris.Add(bIdx); leafTris.Add(bIdx + 2); leafTris.Add(bIdx + 1);
                    leafTris.Add(bIdx); leafTris.Add(bIdx + 3); leafTris.Add(bIdx + 2);
                }
            }

            var mesh = new Mesh
            {
                name = "RealisticJungleTree",
                indexFormat = barkVerts.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16,
                subMeshCount = 2
            };
            mesh.SetVertices(barkVerts);
            mesh.SetUVs(0, barkUvs);
            mesh.SetColors(barkCols);
            mesh.SetTriangles(barkTris, 0);
            mesh.SetTriangles(leafTris, 1);
            mesh.RecalculateNormals();

            var normals = mesh.normals;
            foreach (var g in seamGroups)
            {
                int stride = g.segs + 1;
                for (int r = 0; r < g.rows; r++)
                {
                    int a = g.start + r * stride, b = a + g.segs;
                    Vector3 avg = (normals[a] + normals[b]).normalized;
                    normals[a] = avg; normals[b] = avg;
                }
            }
            for (int i = leafVertStart; i < normals.Length; i++)
            {
                Vector3 outDir = (barkVerts[i] - crownCenter).normalized;
                normals[i] = (outDir * 0.65f + Vector3.up * 0.65f).normalized;
            }
            mesh.normals = normals;
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            mesh.Optimize();

            if (AssetDatabase.LoadAssetAtPath<Mesh>(meshPath) != null)
                AssetDatabase.DeleteAsset(meshPath);
            AssetDatabase.CreateAsset(mesh, meshPath);
            EditorUtility.SetDirty(mesh);
            return mesh;
        }
    }
}
