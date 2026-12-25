using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Random = UnityEngine.Random;

namespace ThatNight.ChapterOne.Editor
{
    /// <summary>
    /// Procedural foliage & undergrowth prototype meshes (photorealistic alpha-cutout curved ferns,
    /// tropical shrubs, and slender understory saplings) shared across Horror Forest,
    /// Hill Road, Wedding Compound, and Aunt's House. Zero flat diamond cartoon triangles!
    /// </summary>
    static class ForestPrototypeMeshes
    {
        public static Mesh BuildLushFernAndGrass(string assetsRoot)
        {
            var mesh = BuildCurvedBotanicalBushMesh(lushFernStyle: true);
            return SaveReadyMesh(assetsRoot, "LushFernAndGrass.asset", "Lush fern and forest grass", mesh);
        }

        public static Mesh BuildTropicalUnderstoryShrub(string assetsRoot)
        {
            var mesh = BuildCurvedBotanicalBushMesh(lushFernStyle: false);
            return SaveReadyMesh(assetsRoot, "TropicalShrub.asset", "Tropical understory shrub", mesh);
        }

        public static Mesh BuildCurvedBotanicalBushMesh(bool lushFernStyle)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var cols = new List<Color>();
            var tris = new List<int>();

            var rng = new System.Random(lushFernStyle ? 88421 : 44913);
            float Next(float lo, float hi) => lo + (hi - lo) * (float)rng.NextDouble();

            int cardCount = lushFernStyle ? 7 : 6;
            for (int c = 0; c < cardCount; c++)
            {
                bool inner = c < 2;
                float yaw = (c * (360f / cardCount) + Next(-18f, 18f)) * Mathf.Deg2Rad;
                Vector3 outDir = new Vector3(Mathf.Cos(yaw), 0f, Mathf.Sin(yaw));
                Vector3 sideDir = new Vector3(-outDir.z, 0f, outDir.x);

                float w = (lushFernStyle ? Next(0.95f, 1.38f) : Next(1.15f, 1.55f)) * (inner ? 0.85f : 1.0f);
                float h = (lushFernStyle ? Next(0.75f, 1.15f) : Next(0.95f, 1.42f)) * (inner ? 1.08f : 0.94f);
                float lean = inner ? Next(0.10f, 0.24f) : Next(0.34f, 0.56f);
                float droop = inner ? Next(0.05f, 0.14f) : Next(0.18f, 0.34f);
                float cup = Next(0.09f, 0.17f);
                Vector3 rootPos = outDir * (inner ? 0.05f : Next(0.10f, 0.22f)) + Vector3.down * 0.06f;

                Color tint = new Color(Next(0.86f, 1.08f), Next(0.92f, 1.12f), Next(0.82f, 1.02f), 1f);
                if (inner) tint *= 0.84f;
                tint.a = 1f;

                int baseIdx = verts.Count;
                const int rows = 3;
                const int segs = 2;
                for (int r = 0; r <= rows; r++)
                {
                    float v = r / (float)rows;
                    float archOut = lean * v * v * h;
                    float y = h * v - droop * Mathf.Pow(v, 2.3f) * h;
                    float rowW = w * Mathf.Lerp(0.76f, 1.08f, Mathf.Sin(v * Mathf.PI * 0.72f));
                    float ao = Mathf.Lerp(0.68f, 1.08f, v);
                    Color vc = new Color(tint.r * ao, tint.g * ao, tint.b * ao, 1f);

                    for (int s = 0; s <= segs; s++)
                    {
                        float u = s / (float)segs;
                        float xOff = (u - 0.5f) * rowW;
                        float edge = Mathf.Abs(u - 0.5f) * 2f;
                        float zCup = -edge * edge * cup * Mathf.Sin(v * Mathf.PI * 0.85f);
                        float yCup = -edge * edge * 0.06f * v;

                        verts.Add(rootPos + outDir * (archOut + zCup) + sideDir * xOff + Vector3.up * (y + yCup));
                        uvs.Add(new Vector2(u, v));
                        cols.Add(vc);
                    }
                }

                int stride = segs + 1;
                for (int r = 0; r < rows; r++)
                for (int s = 0; s < segs; s++)
                {
                    int i00 = baseIdx + r * stride + s;
                    int i10 = baseIdx + (r + 1) * stride + s;
                    int i11 = i10 + 1;
                    int i01 = i00 + 1;
                    tris.Add(i00); tris.Add(i10); tris.Add(i11);
                    tris.Add(i00); tris.Add(i11); tris.Add(i01);
                }
            }

            var mesh = new Mesh { name = lushFernStyle ? "LushFernAndGrass" : "TropicalShrub" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(cols);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh BuildSlenderSapling(string assetsRoot)
        {
            var m = new ForestMesh();
            Vector3 p0 = Vector3.zero;
            Vector3 p1 = new(Random.Range(-0.18f, 0.18f), 1.9f, Random.Range(-0.18f, 0.18f));
            Vector3 p2 = p1 + new Vector3(Random.Range(-0.28f, 0.28f), 2.1f, Random.Range(-0.28f, 0.28f));
            Vector3 p3 = p2 + new Vector3(Random.Range(-0.35f, 0.35f), 1.8f, Random.Range(-0.35f, 0.35f));
            m.Rod(p0, p1, 0.14f, 0.10f, Color.white, 6);
            m.Rod(p1, p2, 0.10f, 0.07f, Color.white, 6);
            m.Rod(p2, p3, 0.07f, 0.03f, Color.white, 5);
            for (int r = 0; r < 4; r++)
            {
                float ra = r * Mathf.PI * 0.5f + Random.Range(-0.3f, 0.3f);
                m.Rod(Vector3.up * 0.42f, new Vector3(Mathf.Cos(ra) * 0.58f, -0.05f, Mathf.Sin(ra) * 0.58f), 0.07f, 0.02f, new Color(0.75f, 0.80f, 0.70f), 4);
            }
            for (int b = 0; b < 3; b++)
            {
                float ba = b * 2.1f + 0.4f;
                Vector3 orig = b == 0 ? p1 : p2;
                m.Rod(orig, orig + new Vector3(Mathf.Cos(ba) * 1.4f, 0.85f, Mathf.Sin(ba) * 1.4f), 0.045f, 0.015f, Color.white, 4);
            }
            return SaveReadyMesh(assetsRoot, "JungleSapling.asset", "Jungle understory sapling", m.Create("Jungle understory sapling", Vector3.zero));
        }

        static Mesh SaveReadyMesh(string assetsRoot, string fileName, string meshName, Mesh mesh)
        {
            string path = assetsRoot + "/Meshes/" + fileName;
            mesh.name = meshName;
            mesh.Optimize();
            MeshUtility.SetMeshCompression(mesh, ModelImporterMeshCompression.Medium);
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                EditorUtility.CopySerialized(mesh, existing);
                existing.name = meshName;
                EditorUtility.SetDirty(existing);
                Object.DestroyImmediate(mesh);
                return existing;
            }
            AssetDatabase.CreateAsset(mesh, path);
            EditorUtility.SetDirty(mesh);
            return mesh;
        }
    }
}
