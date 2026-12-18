using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Random = UnityEngine.Random;

namespace ThatNight.ChapterOne.Editor
{
    /// <summary>
    /// Builds and places the Colossal Sacred World Tree, its airy canopy & hanging vines,
    /// organic dark reflective water pool, overhead moonlight rig, and Longvek crying woman.
    /// </summary>
    public static class SacredWorldTreeBuilder
    {
        const string TreeName = "Colossal 20x Sacred World Tree";
        const string RigName = "Sacred Big Tree Moonlit Glade Rig";
        const string AssetsRoot = "Assets/ChapterOne/Forest";

        public static readonly Vector3 TreeBasePos = new(-880f, 20.88f, 1020f);
        public static readonly Vector3 GhostSpot = new(-935f, 20.88f, 952f);
        static readonly Vector3 TreeWorldScale = new(1.15f, 1.65f, 1.15f);

        public static string ApplyAndSave()
        {
            if (EditorApplication.isPlaying)
                throw new InvalidOperationException("Stop Play before rebuilding the Sacred Big Tree.");

            string msg = Apply();
            var scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log(msg);
            return msg;
        }

        public static string Apply()
        {
            GameObject treeGo = null;
            foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (t && t.name == TreeName) { treeGo = t.gameObject; break; }
            }
            if (!treeGo)
                throw new InvalidOperationException($"Could not find '{TreeName}' in the active scene.");

            Directory.CreateDirectory(AssetsRoot + "/Meshes");
            Directory.CreateDirectory(AssetsRoot + "/Materials");

            var prev = Random.state;
            Random.InitState(20261129);
            try
            {
                var canopyAnchors = new List<(Vector3 pos, float radius)>();
                var vineAnchors = new List<Vector3>();
                var barkMesh = SacredWorldTreeMesh.BuildGnarledTree(TreeBasePos, GhostSpot, TreeWorldScale, canopyAnchors, vineAnchors);
                SaveMeshAsset(barkMesh, AssetsRoot + "/Meshes/SacredGnarledBigTree.asset", out var savedTreeMesh);

                treeGo.layer = 0;
                treeGo.transform.position = TreeBasePos;
                treeGo.transform.rotation = Quaternion.identity;
                treeGo.transform.localScale = TreeWorldScale;

                var mf = treeGo.GetComponent<MeshFilter>() ?? treeGo.AddComponent<MeshFilter>();
                mf.sharedMesh = savedTreeMesh;

                var barkMat = EnsureAncientBarkMaterial();
                var mr = treeGo.GetComponent<MeshRenderer>() ?? treeGo.AddComponent<MeshRenderer>();
                if (barkMat) mr.sharedMaterials = new[] { barkMat };
                mr.shadowCastingMode = ShadowCastingMode.On;
                mr.receiveShadows = true;
                EditorUtility.SetDirty(treeGo);

                var oldRig = treeGo.transform.Find(RigName);
                if (oldRig) UnityEngine.Object.DestroyImmediate(oldRig.gameObject);

                var rig = new GameObject(RigName).transform;
                rig.SetParent(treeGo.transform, false);

                var canopyMesh = SacredWorldTreeMesh.BuildCanopyAndVines(canopyAnchors, vineAnchors);
                SaveMeshAsset(canopyMesh, AssetsRoot + "/Meshes/SacredBigTreeVinesAndLeaves.asset", out var savedCanopyMesh);

                var canopyGo = new GameObject("Sacred Tree Hanging Moss & Canopy");
                canopyGo.transform.SetParent(rig, false);
                canopyGo.AddComponent<MeshFilter>().sharedMesh = savedCanopyMesh;
                var canopyMr = canopyGo.AddComponent<MeshRenderer>();
                var foliageMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/ChapterOne/Materials/Mango leaves.mat")
                              ?? AssetDatabase.LoadAssetAtPath<Material>(AssetsRoot + "/Materials/Tropical understory shrub.mat");
                if (foliageMat) canopyMr.sharedMaterial = foliageMat;
                canopyMr.shadowCastingMode = ShadowCastingMode.Off;
                canopyMr.receiveShadows = true;

                BuildMoonlitWaterPool(rig);
                BuildMoonlightClearingRig(rig);

                var oldCol = treeGo.GetComponent<Collider>();
                if (oldCol) UnityEngine.Object.DestroyImmediate(oldCol);
                var cap = treeGo.AddComponent<CapsuleCollider>();
                cap.center = new Vector3(0f, 48f, 0f);
                cap.radius = 28f;
                cap.height = 100f;

                string ghostStatus = ForestNightmareBuilder.UpgradeSceneGhostToRealHuman();
                return $"SACRED_BIG_TREE_CENTERED verts={savedTreeMesh.vertexCount} tris={savedTreeMesh.triangles.Length / 3} canopyTris={savedCanopyMesh.triangles.Length / 3} | {ghostStatus}";
            }
            finally
            {
                Random.state = prev;
            }
        }

        static Material EnsureAncientBarkMaterial()
        {
            string matPath = AssetsRoot + "/Materials/SacredAncientBark.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            var barkShader = Shader.Find("ThatNight/ForestBark") ?? Shader.Find("Standard");
            if (!mat) { mat = new Material(barkShader); AssetDatabase.CreateAsset(mat, matPath); }
            if (barkShader && mat.shader != barkShader) mat.shader = barkShader;

            var colorTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ChapterOne/Textures/Wood066/Wood066_1K-JPG_Color.jpg");
            var normTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ChapterOne/Textures/Wood066/Wood066_1K-JPG_NormalGL.jpg");
            var roughTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ChapterOne/Textures/Wood066/Wood066_1K-JPG_Roughness.jpg");

            mat.SetTexture("_MainTex", colorTex);
            if (normTex) mat.SetTexture("_BumpMap", normTex);
            if (roughTex) mat.SetTexture("_RoughnessMap", roughTex);
            if (mat.HasProperty("_BumpScale")) mat.SetFloat("_BumpScale", 1.45f);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", new Color(0.24f, 0.26f, 0.24f, 1f));
            if (mat.HasProperty("_MossColor")) mat.SetColor("_MossColor", new Color(0.08f, 0.16f, 0.09f, 1f));
            if (mat.HasProperty("_MossAmount")) mat.SetFloat("_MossAmount", 0.62f);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static void BuildMoonlitWaterPool(Transform rig)
        {
            string matPath = AssetsRoot + "/Materials/SacredMoonlitWater.mat";
            var waterMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (!waterMat) { waterMat = new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(waterMat, matPath); }
            waterMat.color = new Color(0.012f, 0.028f, 0.042f, 1f);
            waterMat.SetFloat("_Metallic", 0.42f);
            waterMat.SetFloat("_Glossiness", 0.92f);
            var normal = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ChapterOne/Textures/Ground054/Ground054_1K-JPG_NormalGL.jpg");
            if (normal)
            {
                waterMat.SetTexture("_BumpMap", normal);
                waterMat.SetTextureScale("_BumpMap", new Vector2(22f, 22f));
                waterMat.EnableKeyword("_NORMALMAP");
                waterMat.SetFloat("_BumpScale", 0.10f);
            }
            waterMat.enableInstancing = true;
            EditorUtility.SetDirty(waterMat);

            const int spokes = 36, rings = 3;
            var verts = new List<Vector3> { new Vector3(0f, 0.035f, 0f) };
            var uvs = new List<Vector2> { new Vector2(0.5f, 0.5f) };
            var tris = new List<int>();
            for (int r = 1; r <= rings; r++)
            {
                float rf = r / (float)rings;
                float y = r == rings ? -0.14f : Mathf.Lerp(0.035f, 0.02f, rf);
                for (int s = 0; s < spokes; s++)
                {
                    float a = s * (Mathf.PI * 2f / spokes);
                    float organic = 1f + 0.18f * Mathf.Sin(a * 3f + 0.7f) + 0.11f * Mathf.Cos(a * 5f - 1.1f);
                    verts.Add(new Vector3(Mathf.Cos(a) * 28f * rf * organic, y, Mathf.Sin(a) * 16f * rf * organic));
                    uvs.Add(new Vector2(0.5f + Mathf.Cos(a) * rf * 0.5f, 0.5f + Mathf.Sin(a) * rf * 0.5f));
                }
            }
            for (int s = 0; s < spokes; s++) { tris.Add(0); tris.Add(1 + (s + 1) % spokes); tris.Add(1 + s); }
            for (int r = 1; r < rings; r++)
            {
                int b0 = 1 + (r - 1) * spokes, b1 = 1 + r * spokes;
                for (int s = 0; s < spokes; s++)
                {
                    int s1 = (s + 1) % spokes;
                    tris.Add(b0 + s); tris.Add(b0 + s1); tris.Add(b1 + s1);
                    tris.Add(b0 + s); tris.Add(b1 + s1); tris.Add(b1 + s);
                }
            }
            var pondMesh = new Mesh { name = "SacredMoonlitPondMesh" };
            pondMesh.SetVertices(verts); pondMesh.SetUVs(0, uvs); pondMesh.SetTriangles(tris, 0);
            pondMesh.RecalculateNormals(); pondMesh.RecalculateTangents(); pondMesh.RecalculateBounds();
            SaveMeshAsset(pondMesh, AssetsRoot + "/Meshes/SacredMoonlitPond.asset", out var savedPondMesh);

            var pool = new GameObject("Sacred Moonlit Water Mirror");
            pool.transform.SetParent(rig, false);
            pool.transform.position = GhostSpot + new Vector3(44f, 0.02f, -18f);
            pool.transform.localScale = new Vector3(1.4f / TreeWorldScale.x, 1f / TreeWorldScale.y, 1.4f / TreeWorldScale.z);
            pool.AddComponent<MeshFilter>().sharedMesh = savedPondMesh;
            var mr = pool.AddComponent<MeshRenderer>();
            mr.sharedMaterial = waterMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = true;
        }

        static void BuildMoonlightClearingRig(Transform rig)
        {
            var gladeSpotGo = new GameObject("Sacred Tree Moonbeam Overhead");
            gladeSpotGo.transform.SetParent(rig, false);
            gladeSpotGo.transform.position = GhostSpot + new Vector3(24f, 180f, 36f);
            gladeSpotGo.transform.rotation = Quaternion.Euler(82f, 200f, 0f);
            var spot = gladeSpotGo.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.color = new Color(0.46f, 0.70f, 0.90f);
            spot.range = 340f;
            spot.spotAngle = 115f;
            spot.intensity = 1.15f;
            spot.shadows = LightShadows.None;
            spot.renderMode = LightRenderMode.ForcePixel;

            var ghostMoonGo = new GameObject("Sacred Glade Ghost Moonpool");
            ghostMoonGo.transform.SetParent(rig, false);
            ghostMoonGo.transform.position = GhostSpot + new Vector3(-3f, 16f, -5f);
            var ghostLight = ghostMoonGo.AddComponent<Light>();
            ghostLight.type = LightType.Point;
            ghostLight.color = new Color(0.52f, 0.76f, 0.94f);
            ghostLight.range = 46f;
            ghostLight.intensity = 1.15f;
            ghostLight.shadows = LightShadows.None;
        }

        static void SaveMeshAsset(Mesh mesh, string path, out Mesh saved)
        {
            mesh.Optimize();
            if (AssetDatabase.LoadAssetAtPath<Mesh>(path) != null)
                AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            EditorUtility.SetDirty(mesh);
            saved = mesh;
        }
    }
}
