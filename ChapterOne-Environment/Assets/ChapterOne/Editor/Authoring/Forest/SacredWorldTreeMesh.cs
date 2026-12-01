using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Random = UnityEngine.Random;

namespace ThatNight.ChapterOne.Editor
{
    /// <summary>
    /// Procedural mesh generators for the Colossal Sacred World Tree (deeply fluted gnarled trunk,
    /// 26 writhing buttress roots + skeletal claw spurs, 14 crooked limbs, hanging vines, and airy leaf canopy).
    /// </summary>
    static class SacredWorldTreeMesh
    {
        public static Mesh BuildGnarledTree(Vector3 treeBasePos, Vector3 ghostSpot, Vector3 treeWorldScale,
            List<(Vector3 pos, float radius)> canopyAnchors, List<Vector3> vineAnchors)
        {
            var m = new MeshBuilder();

            const int rings = 30, segs = 44;
            const float height = 92f;
            var ringVerts = new Vector3[rings + 1, segs];

            for (int r = 0; r <= rings; r++)
            {
                float u = r / (float)rings;
                float y = u * height - 2.5f;
                float baseFlare = Mathf.Pow(1f - u, 2.55f) * 18.5f;
                float crownSpread = Mathf.Pow(Mathf.Max(0f, u - 0.65f) / 0.35f, 1.8f) * 9.5f;
                float coreRadius = Mathf.Lerp(14.5f, 10.5f, u) + baseFlare + crownSpread;

                float leanX = Mathf.Sin(u * 2.2f) * 2.0f;
                float leanZ = Mathf.Cos(u * 1.8f) * 1.5f;

                for (int s = 0; s < segs; s++)
                {
                    float a = s * (Mathf.PI * 2f / segs);
                    float twist = u * 1.1f;
                    float rib = Mathf.Sin(a * 11f + twist) * (0.16f + 0.18f * (1f - u))
                              + Mathf.Cos(a * 19f - twist * 1.4f) * 0.055f
                              + Mathf.Sin(u * 12f + a * 6f) * 0.04f;
                    float rad = coreRadius * (1f + rib);
                    ringVerts[r, s] = new Vector3(leanX + Mathf.Cos(a) * rad, y, leanZ + Mathf.Sin(a) * rad);
                }
            }

            m.AddSmoothClosedGrid(ringVerts, 12f, 10f, new Color(0.24f, 0.32f, 0.22f), new Color(0.42f, 0.44f, 0.42f));

            // 26 writhing buttress roots + skeletal claw spurs framing the ghost's clearing bay
            Vector2 ghostLocalXZ = new((ghostSpot.x - treeBasePos.x) / treeWorldScale.x, (ghostSpot.z - treeBasePos.z) / treeWorldScale.z);
            Vector2 ghostDir2 = ghostLocalXZ.normalized;
            for (int i = 0; i < 26; i++)
            {
                float baseAngle = i * (Mathf.PI * 2f / 26f) + Random.Range(-0.07f, 0.07f);
                Vector2 dir2 = new(Mathf.Cos(baseAngle), Mathf.Sin(baseAngle));

                float alignGhost = Vector2.Dot(dir2, ghostDir2);
                if (alignGhost > 0.965f) continue;
                bool framingGhost = alignGhost > 0.84f;
                float length = framingGhost ? Random.Range(42f, 54f) : Random.Range(64f, 104f);
                float startY = Random.Range(20f, 40f);
                float startR = Random.Range(4.0f, 6.6f);

                var pts = new List<Vector3>();
                var radii = new List<float>();
                const int steps = 13;
                float wigglePhase = Random.Range(0f, 6.28f);
                float wiggleAmp = framingGhost ? Random.Range(2.5f, 4.5f) : Random.Range(5.0f, 11.5f);
                float humpFreq = Random.Range(2.4f, 3.8f);
                float humpAmp = Random.Range(2.2f, 5.2f);
                Vector2 perp2 = new(-dir2.y, dir2.x);
                float awaySign = framingGhost ? Mathf.Sign(Vector2.Dot(perp2, ghostDir2)) * -1f : 0f;

                for (int k = 0; k <= steps; k++)
                {
                    float t = k / (float)steps;
                    float dist = Mathf.Lerp(11f, length, t);
                    float sideOff = Mathf.Sin(t * Mathf.PI * 2.4f + wigglePhase) * wiggleAmp * Mathf.Sin(t * Mathf.PI)
                                  + awaySign * Mathf.Sin(t * Mathf.PI) * 6.5f;
                    Vector2 p2 = dir2 * dist + perp2 * sideOff;

                    float trunkDrop = Mathf.Pow(1f - t, 2.25f) * startY;
                    float serpentHump = Mathf.Abs(Mathf.Sin(t * Mathf.PI * humpFreq + wigglePhase * 0.4f)) * humpAmp * (1f - t * 0.45f);
                    float archY = trunkDrop + serpentHump - 0.35f;
                    if (k == steps) archY = (i % 3 == 0 && !framingGhost) ? Random.Range(2.2f, 4.8f) : -1.6f;
                    pts.Add(new Vector3(p2.x, archY, p2.y));
                    float knob = 1f + 0.18f * Mathf.Sin(t * 14f + i);
                    radii.Add(Mathf.Lerp(startR, 0.35f, Mathf.Pow(t, 0.72f)) * knob);
                }
                m.AddTube(pts, radii, 8, new Color(0.20f, 0.25f, 0.19f), new Color(0.26f, 0.26f, 0.24f));

                for (int fork = 0; fork < 3; fork++)
                {
                    int splitIdx = fork == 0 ? 4 : (fork == 1 ? 7 : 10);
                    Vector3 origin = pts[splitIdx];
                    float forkSign = (fork % 2 == 0) ? 1f : -1f;
                    float forkAng = baseAngle + forkSign * Random.Range(0.38f, 0.88f);
                    Vector2 fDir = new(Mathf.Cos(forkAng), Mathf.Sin(forkAng));
                    if (Vector2.Distance(new Vector2(origin.x, origin.z) + fDir * 16f, ghostLocalXZ) < 12f) continue;

                    bool clawSpur = fork == 2 && i % 2 == 0;
                    float fLen = clawSpur ? Random.Range(10f, 18f) : Random.Range(18f, 34f);
                    var fPts = new List<Vector3>();
                    var fRad = new List<float>();
                    for (int k = 0; k <= 6; k++)
                    {
                        float t = k / 6f;
                        Vector2 p2 = new Vector2(origin.x, origin.z)
                                   + fDir * (t * fLen)
                                   + new Vector2(-fDir.y, fDir.x) * (Mathf.Sin(t * 5.2f + fork) * 2.4f);
                        float fy = clawSpur
                            ? Mathf.Lerp(Mathf.Max(0.2f, origin.y), Random.Range(3.5f, 7.2f), Mathf.Pow(t, 1.3f))
                            : Mathf.Lerp(origin.y, -1.1f, Mathf.Pow(t, 0.72f)) + Mathf.Sin(t * Mathf.PI * 2f) * 1.4f;
                        fPts.Add(new Vector3(p2.x, fy, p2.y));
                        fRad.Add(Mathf.Lerp(radii[splitIdx] * 0.62f, clawSpur ? 0.14f : 0.22f, t));
                    }
                    m.AddTube(fPts, fRad, 6, new Color(0.18f, 0.24f, 0.18f), new Color(0.24f, 0.24f, 0.22f));
                }
            }

            // 14 gigantic crooked spreading limbs + twisted sub-branches
            for (int b = 0; b < 14; b++)
            {
                float a = b * (Mathf.PI * 2f / 14f) + Random.Range(-0.18f, 0.18f);
                bool majorWide = b % 2 == 0;
                float startY = majorWide ? Random.Range(68f, 84f) : Random.Range(76f, 92f);
                float reach = majorWide ? Random.Range(76f, 112f) : Random.Range(54f, 82f);
                float rise = majorWide ? Random.Range(38f, 66f) : Random.Range(58f, 92f);
                float baseR = majorWide ? Random.Range(5.2f, 7.2f) : Random.Range(3.8f, 5.4f);

                Vector3 dir = new(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 perp = new(-dir.z, 0f, dir.x);
                var bPts = new List<Vector3>();
                var bRad = new List<float>();
                const int seg = 9;
                float crookSeed = Random.Range(0f, 6.28f);

                for (int k = 0; k <= seg; k++)
                {
                    float t = k / (float)seg;
                    float crookSide = Mathf.Sin(t * 5.2f + crookSeed) * 8.5f * t;
                    float crookUp = Mathf.Sin(t * 4.1f + crookSeed * 0.7f) * 6.0f * Mathf.Sin(t * Mathf.PI);
                    float y = startY + rise * Mathf.Pow(t, 0.85f) + crookUp;
                    bPts.Add(dir * (11f + reach * t) + perp * crookSide + Vector3.up * y);
                    bRad.Add(Mathf.Lerp(baseR, 0.55f, Mathf.Pow(t, 0.78f)));
                }
                m.AddTube(bPts, bRad, 7, new Color(0.38f, 0.40f, 0.38f), new Color(0.32f, 0.34f, 0.34f));

                vineAnchors.Add(bPts[4]);
                vineAnchors.Add(bPts[6]);
                vineAnchors.Add(bPts[8]);
                canopyAnchors.Add((bPts[6], 20f));
                canopyAnchors.Add((bPts[8], 26f));
                canopyAnchors.Add((bPts[9], 28f));

                for (int sub = 0; sub < 3; sub++)
                {
                    int idx = 3 + sub * 2;
                    Vector3 orig = bPts[idx];
                    float subA = a + (sub % 2 == 0 ? 1f : -1f) * Random.Range(0.45f, 0.95f);
                    Vector3 sDir = new Vector3(Mathf.Cos(subA), Random.Range(0.22f, 0.65f), Mathf.Sin(subA)).normalized;
                    float sLen = Random.Range(26f, 48f);
                    var sPts = new List<Vector3>();
                    var sRad = new List<float>();
                    for (int k = 0; k <= 5; k++)
                    {
                        float t = k / 5f;
                        Vector3 wobble = new(Mathf.Sin(t * 6f + sub) * 3.2f, Mathf.Cos(t * 5f + b) * 2.8f, Mathf.Sin(t * 5f - sub) * 3.2f);
                        sPts.Add(orig + sDir * (t * sLen) + wobble * t);
                        sRad.Add(Mathf.Lerp(bRad[idx] * 0.62f, 0.25f, t));
                    }
                    m.AddTube(sPts, sRad, 5, new Color(0.34f, 0.36f, 0.34f), new Color(0.28f, 0.30f, 0.30f));
                    canopyAnchors.Add((sPts[3], 18f));
                    canopyAnchors.Add((sPts[5], 24f));
                    vineAnchors.Add(sPts[3]);
                }
            }

            canopyAnchors.Add((new Vector3(0f, 152f, 0f), 46f));
            for (int c = 0; c < 10; c++)
            {
                float a = c * (Mathf.PI * 2f / 10f);
                canopyAnchors.Add((new Vector3(Mathf.Cos(a) * 42f, Random.Range(136f, 160f), Mathf.Sin(a) * 42f), 32f));
            }

            return m.ToMesh("SacredGnarledBigTree");
        }

        public static Mesh BuildCanopyAndVines(List<(Vector3 pos, float radius)> canopyAnchors, List<Vector3> vineAnchors)
        {
            var fm = new ForestMesh();

            foreach (var vPos in vineAnchors)
            {
                if (vPos.y > 142f) continue;
                for (int v = 0; v < 2; v++)
                {
                    Vector3 top = vPos + new Vector3(Random.Range(-5f, 5f), Random.Range(-2f, 1f), Random.Range(-5f, 5f));
                    Vector3 bot = top + new Vector3(Random.Range(-1.2f, 1.2f), -Random.Range(22f, 48f), Random.Range(-1.2f, 1.2f));
                    float ang = Random.Range(0f, Mathf.PI);
                    Vector3 side = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * Random.Range(0.55f, 1.15f);
                    fm.Leaf(top, bot, side, new Color(0.14f, 0.24f, 0.14f));
                    fm.Leaf(top, bot, -side, new Color(0.12f, 0.20f, 0.12f));
                }
            }

            foreach (var anchor in canopyAnchors)
            {
                if (new Vector2(anchor.pos.x, anchor.pos.z).magnitude < 34f && anchor.pos.y < 148f) continue;
                int sprays = Mathf.Clamp(Mathf.RoundToInt(anchor.radius * 0.24f), 4, 8);
                for (int s = 0; s < sprays; s++)
                {
                    Vector3 off = Random.insideUnitSphere;
                    off.y *= 0.42f;
                    Vector3 root = anchor.pos + off * (anchor.radius * 0.65f);
                    float shade = Random.Range(0.75f, 1.12f);
                    Color leafCol = new(0.14f * shade, 0.26f * shade, 0.13f * shade);

                    float la = Random.Range(0f, Mathf.PI * 2f);
                    Vector3 d = new Vector3(Mathf.Cos(la), Random.Range(-0.20f, 0.40f), Mathf.Sin(la)).normalized;
                    Vector3 side = Vector3.Cross(d, Vector3.up);
                    if (side.sqrMagnitude < 0.01f) side = Vector3.right;
                    side = side.normalized * Random.Range(4.0f, 7.2f);
                    float len = Random.Range(9f, 16f);
                    fm.Leaf(root - d * 1.5f, root + d * len, side, leafCol);
                    fm.Leaf(root - d * 1.5f, root + d * len, -side, leafCol * 0.85f);
                }
            }

            return fm.Create("SacredBigTreeVinesAndLeaves", Vector3.zero);
        }

        sealed class MeshBuilder
        {
            readonly List<Vector3> verts = new();
            readonly List<Vector2> uvs = new();
            readonly List<Color> cols = new();
            readonly List<int> tris = new();
            readonly List<(int seamStart, int rows, int segs)> seamGroups = new();

            public void AddSmoothClosedGrid(Vector3[,] grid, float uTile, float vTile, Color botCol, Color topCol)
            {
                int rows = grid.GetLength(0), segs = grid.GetLength(1);
                int baseIdx = verts.Count, stride = segs + 1;
                seamGroups.Add((baseIdx, rows, segs));

                for (int r = 0; r < rows; r++)
                {
                    float v = r / (float)(rows - 1);
                    Color c = Color.Lerp(botCol, topCol, Mathf.Clamp01(v * 2.0f));
                    for (int s = 0; s <= segs; s++)
                    {
                        verts.Add(grid[r, s % segs]);
                        uvs.Add(new Vector2((s / (float)segs) * uTile, v * vTile));
                        cols.Add(c);
                    }
                }
                for (int r = 0; r < rows - 1; r++)
                    for (int s = 0; s < segs; s++)
                    {
                        int i00 = baseIdx + r * stride + s, i10 = i00 + stride, i11 = i10 + 1, i01 = i00 + 1;
                        tris.Add(i00); tris.Add(i10); tris.Add(i11);
                        tris.Add(i00); tris.Add(i11); tris.Add(i01);
                    }
            }

            public void AddTube(List<Vector3> pts, List<float> radii, int sides, Color startCol, Color endCol)
            {
                int count = pts.Count;
                if (count < 2) return;
                var rings = new Vector3[count, sides];
                for (int k = 0; k < count; k++)
                {
                    Vector3 fwd = k == 0 ? (pts[1] - pts[0]) : (k == count - 1 ? (pts[k] - pts[k - 1]) : (pts[k + 1] - pts[k - 1]));
                    if (fwd.sqrMagnitude < 1e-6f) fwd = Vector3.up;
                    fwd.Normalize();
                    Vector3 right = Vector3.Cross(fwd, Mathf.Abs(fwd.y) > 0.92f ? Vector3.forward : Vector3.up).normalized;
                    Vector3 up = Vector3.Cross(right, fwd).normalized;
                    float r = radii[k];
                    for (int s = 0; s < sides; s++)
                    {
                        float a = s * (Mathf.PI * 2f / sides);
                        float gnarl = 1f + 0.14f * Mathf.Sin(a * 3f + k * 1.1f);
                        rings[k, s] = pts[k] + (right * Mathf.Cos(a) + up * Mathf.Sin(a)) * (r * gnarl);
                    }
                }
                AddSmoothClosedGrid(rings, 2.5f, 5.5f, startCol, endCol);
            }

            public Mesh ToMesh(string name)
            {
                var mesh = new Mesh { name = name, indexFormat = verts.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                mesh.SetVertices(verts); mesh.SetUVs(0, uvs); mesh.SetColors(cols); mesh.SetTriangles(tris, 0);
                mesh.RecalculateNormals();

                var normals = mesh.normals;
                foreach (var g in seamGroups)
                {
                    int stride = g.segs + 1;
                    for (int r = 0; r < g.rows; r++)
                    {
                        int a = g.seamStart + r * stride, b = a + g.segs;
                        Vector3 avg = (normals[a] + normals[b]).normalized;
                        normals[a] = avg; normals[b] = avg;
                    }
                }
                mesh.normals = normals;
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
