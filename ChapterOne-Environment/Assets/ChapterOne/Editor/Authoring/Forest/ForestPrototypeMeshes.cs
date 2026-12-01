using UnityEditor;
using UnityEngine;
using Random = UnityEngine.Random;

namespace ThatNight.ChapterOne.Editor
{
    /// <summary>
    /// Procedural foliage & undergrowth prototype meshes (ferns, tropical shrubs, understory saplings)
    /// used by RealisticForestUpgrade for GPU-instanced forest floor density.
    /// </summary>
    static class ForestPrototypeMeshes
    {
        public static Mesh BuildLushFernAndGrass(string assetsRoot)
        {
            var m = new ForestMesh();
            for (int f = 0; f < 7; f++)
            {
                float a = f * (Mathf.PI * 2f / 7f) + Random.Range(-0.22f, 0.22f);
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var side = Vector3.Cross(dir, Vector3.up);
                float len = Random.Range(0.95f, 1.55f);
                float arch = Random.Range(0.55f, 0.90f);
                for (int l = 1; l <= 6; l++)
                {
                    float t = l / 7f;
                    var stem = dir * (t * len) + Vector3.up * (Mathf.Sin(t * 2.4f) * arch + 0.05f);
                    float w = Mathf.Sin(t * Mathf.PI) * len * 0.28f;
                    var tint = Color.Lerp(new Color(0.52f, 0.66f, 0.45f), new Color(1.05f, 1.12f, 0.84f), t);
                    m.Leaf(stem, stem + side * w + dir * 0.14f, dir * 0.075f, tint);
                    m.Leaf(stem, stem - side * w + dir * 0.14f, dir * 0.075f, tint);
                }
            }
            for (int g = 0; g < 12; g++)
            {
                float a = Random.Range(0f, Mathf.PI * 2f);
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var b = d * Random.Range(0.08f, 0.65f);
                var tint = Color.Lerp(new Color(0.56f, 0.66f, 0.36f), new Color(0.84f, 0.88f, 0.56f), Random.value);
                m.Leaf(b, b + d * Random.Range(0.25f, 0.55f) + Vector3.up * Random.Range(0.32f, 0.85f),
                    Vector3.Cross(d, Vector3.up) * 0.032f, tint);
            }
            return SavePrototypeMesh(assetsRoot, "LushFernAndGrass.asset", "Lush fern and forest grass", m);
        }

        public static Mesh BuildTropicalUnderstoryShrub(string assetsRoot)
        {
            var m = new ForestMesh();
            for (int s = 0; s < 9; s++)
            {
                float a = s * (Mathf.PI * 2f / 9f) + Random.Range(-0.25f, 0.25f);
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var side = Vector3.Cross(d, Vector3.up);
                float h = Random.Range(0.95f, 1.95f);
                float reach = Random.Range(0.65f, 1.35f);
                var tip = d * reach + Vector3.up * h;
                var stalkMid = d * (reach * 0.45f) + Vector3.up * (h * 0.62f);
                m.Rod(Vector3.zero, stalkMid, 0.025f, 0.015f, new Color(0.36f, 0.45f, 0.28f), 4);
                var leafTint = Color.Lerp(new Color(0.56f, 0.72f, 0.46f), new Color(0.95f, 1.05f, 0.76f), Random.value);
                m.Leaf(stalkMid, tip, side * Random.Range(0.16f, 0.28f), leafTint);
                m.Leaf(stalkMid + Vector3.up * 0.10f, tip - Vector3.up * 0.14f + side * 0.18f, side * 0.14f, leafTint * 0.92f);
            }
            return SavePrototypeMesh(assetsRoot, "TropicalShrub.asset", "Tropical understory shrub", m);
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
            return SavePrototypeMesh(assetsRoot, "JungleSapling.asset", "Jungle understory sapling", m);
        }

        static Mesh SavePrototypeMesh(string assetsRoot, string fileName, string meshName, ForestMesh builder)
        {
            string path = assetsRoot + "/Meshes/" + fileName;
            var mesh = builder.Create(meshName, Vector3.zero);
            mesh.Optimize();
            MeshUtility.SetMeshCompression(mesh, ModelImporterMeshCompression.Medium);
            if (AssetDatabase.LoadAssetAtPath<Mesh>(path) != null)
                AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            EditorUtility.SetDirty(mesh);
            return mesh;
        }
    }
}
